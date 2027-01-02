using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// A player's arms kept out of its own body (HeroBlender.cs draws them).
    public partial class ArenaApp
    {
        // The torso from the hips up (hero_kit.py's torso()): each slice's height, its middle ahead, half as deep and half as wide
        static readonly float[] HaZ = { 13f, 18.5f, 21f, 24.4f, 28f, 31.2f, 33.2f, 34.8f, 36.6f };
        static readonly float[] HaMid = { 0f, 0f, 0.2f, 0.5f, 0.7f, 0.2f, 0f, 0.1f, 0.3f };
        static readonly float[] HaDeep = { 5.6f, 5.9f, 6f, 6.7f, 7f, 6f, 4.7f, 3.4f, 2.9f };
        static readonly float[] HaWide = { 7.2f, 7.3f, 7.6f, 9f, 9.9f, 9.6f, 7.2f, 4.2f, 3.1f };
        const float HaHead = 5.2f, HaHeadZ = 42f;

        /// How far a ball of `r` at `p` (the figure's frame) is inside the body or the head, and the way out.
        internal static float HaInside(WpBody b, Vector3 p, float r, out Vector3 way)
        {
            Vector3 d = p - b.Hips.O, f = p - b.Head.At(new Vector3(0.3f, 0f, HaHeadZ));
            float x = Vector3.Dot(d, b.Hips.X), y = Vector3.Dot(d, b.Hips.Y), z = Vector3.Dot(d, b.Hips.Z) - 18.5f, w = HaSoft((z + 0.5f) / 13f);
            float c = Mathf.Cos(b.Lean * w), s = Mathf.Sin(b.Lean * w), ahead = x * c - z * s, up = z * c + x * s + 18.5f;
            float best = HaHead + r - f.magnitude;
            way = f.normalized;
            if (up > HaZ[0] && up < HaZ[HaZ.Length - 1])
            {
                int i = 1;
                while (up > HaZ[i])
                    i++;
                float k = (up - HaZ[i - 1]) / (HaZ[i] - HaZ[i - 1]), from = ahead - Mathf.Lerp(HaMid[i - 1], HaMid[i], k);
                float deep = Mathf.Lerp(HaDeep[i - 1], HaDeep[i], k) + r, wide = Mathf.Lerp(HaWide[i - 1], HaWide[i], k) * b.Wide + r;
                float e = Mathf.Sqrt(from * from / (deep * deep) + y * y / (wide * wide)), far = Mathf.Sqrt(from * from + y * y), into = e < 0.01f ? deep : far * (1f / e - 1f);
                if (into > best)
                {
                    best = into;
                    Vector3 o = e < 0.01f ? Vector3.right : new Vector3(from / (deep * deep), y / (wide * wide), 0f).normalized;
                    way = b.Hips.X * (o.x * c) + b.Hips.Y * o.y - b.Hips.Z * (o.x * s);
                }
            }
            return best;
        }

        /// Which way hands that hold something pointing along `rod` leave the body (x ahead of the hips, y to their right): ahead, but to the side for what trails behind,
        /// so the blade goes past the body and not through it.
        static Vector3 HaWay(WpBody b, Vector3 hand, Vector3 rod)
        {
            float x = Vector3.Dot(rod, b.Hips.X), y = Vector3.Dot(rod, b.Hips.Y), behind = Mathf.Clamp01(-1.6f * x);
            if (behind <= 0f)
                return Vector3.right;
            float side = Mathf.Abs(y) > 0.25f ? Mathf.Sign(y) : Vector3.Dot(hand - b.Hips.O, b.Hips.Y) < 0f ? -1f : 1f;
            return Vector3.Lerp(Vector3.right, new Vector3(Mathf.Abs(y), -side * x, 0f).normalized, behind).normalized;
        }

        /// How a hand at `p` has to move to be outside the body: out from the far side of it, `way` (HaWay), so one that crosses the chest goes round its front.
        static Vector3 HaOut(WpBody b, Vector3 p, float r, Vector3 way)
        {
            Vector3 d = p - b.Hips.O, f = p - b.Head.At(new Vector3(0.3f, 0f, HaHeadZ)), go = Vector3.zero;
            float x = Vector3.Dot(d, b.Hips.X), y = Vector3.Dot(d, b.Hips.Y), z = Vector3.Dot(d, b.Hips.Z) - 18.5f, w = HaSoft((z + 0.5f) / 13f);
            float c = Mathf.Cos(b.Lean * w), s = Mathf.Sin(b.Lean * w), ahead = x * c - z * s, up = z * c + x * s + 18.5f, on = Mathf.Clamp01((up - 11f) / 4f);
            if (on > 0f && up < HaZ[HaZ.Length - 1])
            {
                int i = 1;
                while (up > HaZ[i])
                    i++;
                float k = Mathf.Clamp01((up - HaZ[i - 1]) / (HaZ[i] - HaZ[i - 1])), deep = Mathf.Lerp(HaDeep[i - 1], HaDeep[i], k) + r, wide = Mathf.Lerp(HaWide[i - 1], HaWide[i], k) * b.Wide + r;
                float u = (ahead - Mathf.Lerp(HaMid[i - 1], HaMid[i], k)) / deep, v = y / wide;
                if (u * u + v * v < 1f)
                {
                    const float back = 0.9f;
                    float du = u + back * way.x, dv = v + back * way.y, a = Mathf.Max(1e-4f, du * du + dv * dv), h = back * (way.x * du + way.y * dv), t = (h + Mathf.Sqrt(h * h + a * (1f - back * back))) / a - 1f;
                    go = (b.Hips.X * (du * deep * c) + b.Hips.Y * (dv * wide) - b.Hips.Z * (du * deep * s)) * (t * on);
                }
            }
            float far = f.magnitude;
            return far < HaHead + r && far > 0.1f ? go + f * ((HaHead + r) / far - 1f) : go;
        }

        const float HaFist = 2.4f;  // a fist's own half thickness

        /// The same for the whole hand of arm `s`, closed at `at` round `rod`: its fist, its wrist, and the arm behind it, which no elbow gets round the chest
        /// when the hand is too close to it on the far side.
        static Vector3 HaHand(WpBody b, int s, Vector3 at, Vector3 rod)
        {
            Vector3 sh = s > 0 ? b.R : b.L, wrist = HaWrist(s, sh, at, rod, b.Thick, out _);
            Vector3 way = HaWay(b, at, rod);
            Vector3 go = HaOut(b, at, HaFist, way), more = HaOut(b, wrist, HaFist, way);
            if (more.sqrMagnitude > go.sqrMagnitude)
                go = more;
            float far = (wrist - sh).magnitude, bow = 1.8f * Mathf.Sqrt(Mathf.Max(0f, 144f - far * far * 0.25f));  // (how far its elbow is off the line between: twice that, a share of the way along)
            for (float u = 0.35f; u < 0.7f; u += 0.15f)
            {
                more = HaOut(b, Vector3.Lerp(sh, wrist, u), HaFist, way);
                float deep = more.magnitude, over = deep - bow * Mathf.Min(u, 1f - u);
                if (over > 0f && (more *= over / (deep * u)).sqrMagnitude > go.sqrMagnitude)
                    go = more;
            }
            return Vector3.ClampMagnitude(go, 14f);
        }

        float haSlip;  // how far a hand may slide along what both hold, to be in reach (KmSet.Slip)

        /// How a hand at `at` has to move to be no further from its shoulder than its arm is long, once it has slid up to `slip` along what it holds.
        static Vector3 HaNear(WpBody b, int s, Vector3 at, Vector3 rod, float slip) => -KmOut(s > 0 ? b.R : b.L, at, rod, slip);

        /// Both hands out of the body from where `goR` and `goL` have them already, `both`: on one thing, so they move as one.
        void HaMove(WpBody b, bool both, bool r, bool l, Vector3 right, Vector3 left, Vector3 rodR, Vector3 rodL, ref Vector3 goR, ref Vector3 goL)
        {
            if (both)
                goR = goL = (goR + goL) * 0.5f;
            for (int n = 0; n < 6; n++)
            {
                Vector3 moreR = r ? HaHand(b, 1, right + goR, rodR) : Vector3.zero, moreL = l ? HaHand(b, -1, left + goL, rodL) : Vector3.zero;
                if (both)
                    moreR = moreL = moreR.sqrMagnitude > moreL.sqrMagnitude ? moreR : moreL;
                if (moreR.sqrMagnitude + moreL.sqrMagnitude < 0.01f)
                    break;
                goR += moreR; goL += moreL;
                Vector3 backR = r ? HaNear(b, 1, right + goR, rodR, both ? haSlip : 0f) : Vector3.zero, backL = l ? HaNear(b, -1, left + goL, rodL, both ? haSlip : 0f) : Vector3.zero;
                if (both)
                    backR = backL = backR + backL;
                goR += backR; goL += backL;
            }
        }

        const float HaIn = 0.02f, HaOff = 0.14f;  // s: how quickly the hands go out of the body, and how slowly back to their pose

        /// This frame's move of both hands (WpBody.GoR, GoL), `hold` 0-1 how far both are on one thing: there in a few frames and let go of slowly, so hands that go round
        /// and round through the body (a staff spun) go round ahead of it, not in and out. `rest`: see HaSettle.
        void HaEase(WpBody b, float hold, bool r, bool l, Vector3 right, Vector3 left, Vector3 rodR, Vector3 rodL, bool rest = false)
        {
            if (msGhost != 0 || b.Gone == DrawnFrame)
                return;
            float dt = Mathf.Min(0.05f, Time.deltaTime), keep = Mathf.Exp(-dt / HaOff), share = 1f - Mathf.Exp(-dt / HaIn);
            if (DrawnFrame - b.Gone > 3)
            {
                keep = 0f; share = 1f;  // (not seen just now: there at once)
            }
            b.Gone = DrawnFrame;
            Vector3 wasR = b.GoR * keep, wasL = b.GoL * keep, goR = wasR, goL = wasL, oneR = wasR, oneL = wasL;
            if (hold < 1f)
                HaSettle(b, false, r, l, right, left, rodR, rodL, rest, ref goR, ref goL);
            if (hold > 0f)
                HaSettle(b, true, r, l, right, left, rodR, rodL, rest, ref oneR, ref oneL);
            b.GoR = Vector3.Lerp(b.GoR, Vector3.Lerp(goR, oneR, hold), share); b.GoL = Vector3.Lerp(b.GoL, Vector3.Lerp(goL, oneL, hold), share);
        }

        /// HaMove from where they have come back to (`goR`, `goL`): if that is in the body again and where they were a frame ago isn't, they stay there. Else a pose whose
        /// arms rest against the body comes back and is thrown out again, over and over: the twitch the Air Cannon had.
        /// Only for what is held still (`rest`: a gun); a swing goes on past the body.
        void HaSettle(WpBody b, bool both, bool r, bool l, Vector3 right, Vector3 left, Vector3 rodR, Vector3 rodL, bool rest, ref Vector3 goR, ref Vector3 goL)
        {
            Vector3 fromR = both ? (goR + goL) * 0.5f : goR, fromL = both ? fromR : goL;
            HaMove(b, both, r, l, right, left, rodR, rodL, ref goR, ref goL);
            if (!rest || (goR - fromR).sqrMagnitude + (goL - fromL).sqrMagnitude < 0.0025f)
                return;
            Vector3 wasR = both ? (b.GoR + b.GoL) * 0.5f : b.GoR, wasL = both ? wasR : b.GoL, stayR = wasR, stayL = wasL;
            HaMove(b, both, r, l, right, left, rodR, rodL, ref stayR, ref stayL);
            if ((stayR - wasR).sqrMagnitude + (stayL - wasL).sqrMagnitude < 0.01f)
            {
                goR = wasR; goL = wasL;
            }
        }

        /// The same for a figure with its own arms (BmHero): what they hold follows in HaClear.
        void HaFree(WpBody b, bool on, ref Vector3 rh, ref Vector3 lh)
        {
            b.Free = on;
            if (!on)
                return;
            HaEase(b, 0f, true, true, rh, lh, heroRodR, heroRodL);
            b.HeldR = rh; b.HeldL = lh;
            rh += b.GoR; lh += b.GoL;
        }

        /// The same for a gun's own figure, before it's built (so by the body as it was a frame ago): heroRodR, heroRodL what its hands close round, `hold` 0-1 how far
        /// both are on the one gun.
        void HaGun(WpBody b, float hold, ref Vector3 rh, ref Vector3 lh)
        {
            if (b.R.sqrMagnitude < 1f || DrawnFrame - b.Frame > 3)
                return;
            HaEase(b, hold, true, true, rh, lh, heroRodR, heroRodL, true);
            rh += b.GoR; lh += b.GoL;
        }

        /// Where the wrist of a hand closed at `at` round `rod` is; `across`: the way its fist points, the arm's, square to what it holds.
        static Vector3 HaWrist(int s, Vector3 sh, Vector3 at, Vector3 rod, float thick, out Vector3 across)
        {
            Vector3 d = (at - sh).normalized;
            across = d - rod * Vector3.Dot(d, rod) + new Vector3(0f, -s * 0.18f, -0.18f);
            across = (across - rod * Vector3.Dot(across, rod)).normalized;
            return at - (across * 0.75f + d * 0.25f).normalized * (3.3f * thick);
        }

        // --- The parts waiting in WpFlush, as it has placed them -----------------------------------------------------------------

        struct HaPart { public WpItem W; public Vector3 At, X; public float Alpha; }
        readonly List<HaPart> haParts = new List<HaPart>();

        /// The hands out of the body, each with what it holds; both on one weapon: all of it together.
        void HaClear(WpBody b)
        {
            int r = -1, l = -1;
            for (int i = 0; i < haParts.Count; i++)
                if (haParts[i].W.Arm != 0)
                {
                    if (haParts[i].W.Arm > 0) r = i; else l = i;
                }
            bool own = r < 0 && l < 0;  // (the figure's own arms: HaFree has moved them)
            if (own && !b.Free)
                return;
            Vector3 right = own ? b.HeldR : r < 0 ? Vector3.zero : haParts[r].At, left = own ? b.HeldL : l < 0 ? Vector3.zero : haParts[l].At;
            bool both = false;
            if (r >= 0 && l >= 0)
                foreach (var q in haParts)
                    both |= q.W.Arm == 0 && !FlowChain(q.W.G.Name) && HaFar(q, right) < 4f && HaFar(q, left) < 4f;
            haSlip = KmOn(wpP) ? KmSetOf(wpP).Slip : 6f;
            if (!own)
                HaEase(b, both ? 1f : 0f, r >= 0, l >= 0, right, left, r < 0 ? Vector3.right : haParts[r].X, l < 0 ? Vector3.right : haParts[l].X);
            else
                r = l = 0;
            Vector3 goR = b.GoR, goL = b.GoL;
            if (goR.sqrMagnitude + goL.sqrMagnitude < 0.0001f)
                return;
            for (int i = 0; i < haParts.Count; i++)
            {
                var q = haParts[i];
                float w = q.W.Arm > 0 || l < 0 ? 0f : q.W.Arm < 0 || r < 0 ? 1f : 0.5f;
                if (q.W.Arm == 0 && !both && r >= 0 && l >= 0)
                {
                    float fromR = FlowChain(q.W.G.Name) ? (q.At - right).magnitude : HaFar(q, right), fromL = FlowChain(q.W.G.Name) ? (q.At - left).magnitude : HaFar(q, left);
                    w = FlowChain(q.W.G.Name) ? fromR / Mathf.Max(0.1f, fromR + fromL) : fromL < fromR ? 1f : 0f;
                }
                q.At += Vector3.Lerp(goR, goL, w);
                if (q.W.Arm != 0 && both)
                    q.At = WpReach(q.W.Arm > 0 ? b.R : b.L, q.At, q.X);
                haParts[i] = q;
            }
        }

        /// How far a hand is from the line a part lies along.
        static float HaFar(HaPart q, Vector3 hand)
        {
            Vector3 d = hand - q.At;
            return (d - q.X * Vector3.Dot(d, q.X)).magnitude;
        }

        /// An arm's elbow as it was last drawn (WpBody.Bent): which way it pointed, for which wrist.
        internal sealed class HaBent { public Vector3 Way, Wrist; public int Frame = -99; }

        const int HaWays = 24;           // the places round its circle an elbow is tried in
        const float HaTurn = 16f;        // rad a second: the quickest an elbow goes round (2.5 times that out of the body)
        static readonly float[] haIn = new float[HaWays];

        /// Which way the elbow of arm `s` points, between `sh` and `wrist` (each half `half` long): toward `bend`, or as near to it as keeps the arm out of the body,
        /// and never round in one frame (a hand that crosses the line `bend` lies on would flip it).
        Vector3 HaElbow(int s, WpBody b, Vector3 sh, Vector3 wrist, float half, Vector3 bend, bool keep)
        {
            Vector3 d = wrist - sh, mid = (sh + wrist) * 0.5f;
            float far = Mathf.Max(0.1f, d.magnitude), reach = Mathf.Sqrt(Mathf.Max(0f, half * half - far * far * 0.25f));
            Vector3 dir = d / far, x = bend - dir * Vector3.Dot(bend, dir);
            if (reach < 0.3f)
                return bend;  // (straight)
            var was = b.Bent[s > 0 ? 1 : 0];
            bool on = keep && DrawnFrame - was.Frame <= 3;
            if (on && was.Frame == DrawnFrame && (was.Wrist - wrist).sqrMagnitude < 0.3f)
                return was.Way;
            x = x.sqrMagnitude > 1e-4f ? x.normalized : Vector3.Cross(dir, Vector3.right).normalized;
            Vector3 y = Vector3.Cross(dir, x), last = was.Way - dir * Vector3.Dot(was.Way, dir);
            on &= was.Frame != DrawnFrame && last.sqrMagnitude > 0.01f;
            float from = on ? Mathf.Atan2(Vector3.Dot(last, y), Vector3.Dot(last, x)) : 0f, best = float.MaxValue;
            int to = 0;
            const float step = MathX.Tau / HaWays;
            for (int i = 0; i < HaWays; i++)
            {
                float a = i * step, c = Mathf.Cos(a);
                haIn[i] = HaArmIn(b, sh, mid + (x * c + y * Mathf.Sin(a)) * reach, wrist);
                float cost = haIn[i] + 1.5f * (1f - c) + (on ? 0.5f * (1f - Mathf.Cos(a - from)) : 0f);
                if (cost < best)
                {
                    best = cost; to = i;
                }
            }
            // between the places tried: the low point of the three round it
            float l = HaCost(to - 1, x, y, from, on), m = HaCost(to, x, y, from, on), r = HaCost(to + 1, x, y, from, on), curve = l - 2f * m + r;
            float at = (to + (curve > 1e-4f ? Mathf.Clamp(0.5f * (l - r) / curve, -0.5f, 0.5f) : 0f)) * step;
            if (on)
            {
                float by = MathX.WrapPi(at - from), most = HaTurn * Mathf.Min(0.05f, Time.deltaTime) * (1f + 1.5f * Mathf.Clamp01(haIn[(Mathf.RoundToInt(from / step) + HaWays) % HaWays] * 0.05f));
                if (Mathf.Abs(by) > 1.2f && HaPast(from, by, step) > HaPast(from, by - Mathf.Sign(by) * MathX.Tau, step) + 1f)
                    by -= Mathf.Sign(by) * MathX.Tau;  // (the other way round: not through the body)
                at = from + Mathf.Clamp(by, -most, most);
            }
            Vector3 way = x * Mathf.Cos(at) + y * Mathf.Sin(at);
            if (keep && was.Frame != DrawnFrame)
            {
                was.Way = way; was.Wrist = wrist; was.Frame = DrawnFrame;
            }
            return way;
        }

        static float HaCost(int i, Vector3 x, Vector3 y, float from, bool on)
        {
            float a = i * (MathX.Tau / HaWays);
            return haIn[(i + HaWays) % HaWays] + 1.5f * (1f - Mathf.Cos(a)) + (on ? 0.5f * (1f - Mathf.Cos(a - from)) : 0f);
        }

        /// How deep the elbow goes on the way from `from` round by `by`.
        static float HaPast(float from, float by, float step)
        {
            int n = Mathf.CeilToInt(Mathf.Abs(by) / step);
            float worst = 0f;
            for (int i = 0; i <= n; i++)
                worst = Mathf.Max(worst, haIn[((Mathf.RoundToInt((from + by * i / n) / step) % HaWays) + HaWays) % HaWays]);
            return worst;
        }

        /// How much of an arm is in the body: squares of its depth here and there along it (the shoulder's own end is meant to be).
        static float HaArmIn(WpBody b, Vector3 sh, Vector3 elbow, Vector3 wrist)
        {
            float upper = Mathf.Max(0f, HaInside(b, Vector3.Lerp(sh, elbow, 0.6f), 1f, out _)), at = Mathf.Max(0f, HaInside(b, elbow, 3f, out _));
            float near = Mathf.Max(0f, HaInside(b, Vector3.Lerp(elbow, wrist, 0.35f), 2.8f, out _)), far = Mathf.Max(0f, HaInside(b, Vector3.Lerp(elbow, wrist, 0.7f), 2.6f, out _));
            return upper * upper + at * at + near * near + far * far;
        }

        static float HaSoft(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }
    }
}
