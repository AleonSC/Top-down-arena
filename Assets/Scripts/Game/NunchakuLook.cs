using UnityEngine;
using System.Collections.Generic;

namespace Arena
{
    /// The Nunchaku, held and swung (Docs/NunchakuRework.md; when its hits land: Core/NunchakuMotion.cs; where both chucks are: NunchakuArms.cs). The Ninja's
    /// model leaves its arms out with it; this draws both arms and a black lacquered chuck with crimson bands in each hand, its chain and its swinging stick,
    /// which trails the handle (the whip):
    ///   - at rest in the stance you're in: the Storm's, a stick up in each fist; the Windmill's, a wheel spinning at each side;
    ///   - each step (FxKind.NunStep, Radius = id * 100 + code) from its age, going on from wherever they were (NunEase);
    ///   - over the head, four diamonds for the chain in the Storm, and in the Windmill a tick for each shot deflected (DrawNunPips).
    /// What the moves throw up: NunchakuFxLook.cs. The body: Views/Models/NinjaMoves.cs.
    public partial class ArenaApp
    {
        static readonly Rgba NunLacquer = new Rgba(0.1f, 0.08f, 0.09f), NunBand = new Rgba(1f, 0.3f, 0.37f), NunCap = new Rgba(0.81f, 0.84f, 0.87f),
            NunChain = new Rgba(0.64f, 0.67f, 0.71f), NunInk = new Rgba(0.03f, 0.03f, 0.04f), NunSleeve = new Rgba(0.13f, 0.13f, 0.18f), NunWrap = new Rgba(0.78f, 0.6f, 0.4f);
        const float NunEase = 0.1f, NunStickW = 4.6f, NunStickLen = 23f, NunLag = 0.045f;  // (the stick in the figure's units; how far the loose one trails the held one, s)

        /// Both chucks as last drawn, and what the next frame goes on from.
        sealed class NunView
        {
            public Effect Step, Cut; public float CutAt;     // the step it's in; the one a switch or the parry cut short, and when
            public int Stance = -1;
            public float Set = -9f, Seen = -9f, Aim, AimOff;
            public readonly NunArm[] Last = new NunArm[2], Off = new NunArm[2];
            public readonly List<Vector2>[] Turned = { new List<Vector2>(), new List<Vector2>() };  // each handle's angle lately (when, degrees)
            public readonly float[] Fast = new float[2];     // how far the loose stick is flung out, not hanging
            // the wheels (NunGuardLook): their middles and the two ways their plane goes (world), how wide, how much they spin as one
            public readonly Vector3[] Hub = new Vector3[2], AxisA = new Vector3[2], AxisB = new Vector3[2];
            public readonly float[] Rim = new float[2], Wheel = new float[2];
            public readonly List<NunCut>[] Path = { new List<NunCut>(), new List<NunCut>() };  // each loose stick's wake
            public int Spun;                                 // the frame it was last drawn
        }
        readonly Dictionary<int, NunView> nunViews = new Dictionary<int, NunView>();

        static Rgba NunCol(int stance) => stance == 0 ? Game.NunCrimson : Game.NunWind;
        static int NunCodeOf(Effect fx) => Mathf.RoundToInt(fx.Radius) % 100;

        /// This player's newest step effect, or null.
        Effect NunFxOf(int id)
        {
            Effect best = null;
            foreach (var fx in FxOf(FxKind.NunStep))
                if (fx.Kind == FxKind.NunStep && fx.T < fx.Dur && Mathf.RoundToInt(fx.Radius) / 100 == id && (best == null || fx.T < best.T))
                    best = fx;
            return best;
        }

        NunView NunViewOf(Player p)
        {
            int key = unchecked(p.Id + pwSalt);
            if (!nunViews.TryGetValue(key, out var v))
                nunViews[key] = v = new NunView();
            return v;
        }

        /// The handle's angle `s` seconds ago.
        static float NunAgo(List<Vector2> was, float now, float s)
        {
            float at = now - s;
            for (int i = was.Count - 1; i > 0; i--)
                if (was[i - 1].x <= at)
                    return Mathf.Lerp(was[i - 1].y, was[i].y, (at - was[i - 1].x) / Mathf.Max(0.0001f, was[i].x - was[i - 1].x));
            return was[0].y;
        }

        /// The chucks in hand, from the player loop: the step playing, or the stance's rest.
        void DrawNunIdle(Player p, float t)
        {
            if (p.Weapon.Id != WeaponId.Nunchaku || p.Downed)
                return;
            var v = NunViewOf(p);
            float now = KtClock, dt = Mathf.Clamp(now - v.Seen, 0f, 0.05f);
            bool fresh = v.Stance < 0 || now < v.Seen || now - v.Seen > 0.5f;
            var fx = PwLone ? null : NunFxOf(p.Id);
            int stance = p.NunStance, code = fx != null ? NunCodeOf(fx) : 0;
            var step = fx != null ? NunchakuMotion.StepOf(code) : null;
            if (step != null && fx.T < step.Dur && v.Cut != fx && (NunchakuMotion.StanceOf(code) != stance || p.Parrying))
            {
                v.Cut = fx; v.CutAt = fx.T;  // (what it hadn't done yet never comes: NunStopAt)
            }
            if (step != null && (fx.T >= step.Dur || v.Cut == fx))
                step = null;
            var playing = step != null ? fx : null;
            float aim = step != null ? (fx.Pos2 - fx.Pos).Angle : p.Aim;

            // going on from wherever they were
            bool begins = fresh || playing != v.Step || stance != v.Stance;
            for (int h = 0; h < 2; h++)
            {
                var to = step != null ? NunArms.ByCode(code).Of(h, fx.T) : NunArms.Rest(stance, h, now);
                if (begins)
                {
                    var off = fresh ? default(NunArm) : v.Last[h].Plus(to, -1f);
                    off.A -= 360f * Mathf.Round(off.A / 360f);
                    if (fresh)
                        v.Turned[h].Clear();
                    for (int i = 0; i < v.Turned[h].Count; i++)
                        v.Turned[h][i] += new Vector2(0f, to.A + off.A - v.Last[h].A);
                    v.Off[h] = off;
                }
                v.Last[h] = to;
            }
            if (begins)
            {
                v.AimOff = fresh ? 0f : MathX.WrapPi(v.Aim - aim);
                v.Set = now; v.Step = playing; v.Stance = stance;
            }
            float left = 1f - KtSoft((now - v.Set) / NunEase);
            for (int h = 0; h < 2; h++)
            {
                v.Last[h] = v.Last[h].Plus(v.Off[h], left);
                var was = v.Turned[h];
                if (was.Count == 0 || now > was[was.Count - 1].x)
                    was.Add(new Vector2(now, v.Last[h].A));
                while (was.Count > 30)
                    was.RemoveAt(0);
            }
            v.Aim = aim + v.AimOff * left;
            v.Seen = now;
            NunHands(p, v, step != null && NunArms.Linked(code, fx.T), now, dt);
            DrawNunPips(p, t);
        }

        readonly List<Vector3> nunLinks = new List<Vector3>();  // a chuck from its handle's end on: chain's end, stick's tip, ...

        /// Both arms and both chucks (in the 3D view as parts of the figure's, else flat), from the hands in `v`. `link`: hooked end to end, all on the right's chain.
        void NunHands(Player p, NunView v, bool link, float now, float dt)
        {
            float u = p.Def.BodyR / 18f * MsHeroU;
            V2 f = V2.FromAngle(v.Aim), sd = new V2(-f.Y, f.X);
            bool solid = WpPose(p.Disp, 1f, "NunStick");
            float sink = 0f;  // how much lower the body's pose holds it all
            if (solid && njBodies.TryGetValue(unchecked(p.Id + pwSalt), out var body))
                sink = 0.75f * body.K.Now[KtCrouch] - body.K.Now[TmCut] - body.K.Now[KtUp];
            for (int h = 0; h < 2; h++)
            {
                float side = h == 0 ? 1f : -1f;
                var m = v.Last[h];
                float lag = m.A - NunAgo(v.Turned[h], now, NunLag), fast = Mathf.Max(KtSoft((Mathf.Abs(lag) - 6f) / 14f), m.Stiff);
                v.Fast[h] += (fast - v.Fast[h]) * (1f - Mathf.Exp(-dt * (fast > v.Fast[h] ? 60f : 11f)));
                Vector3 hand = new Vector3(m.X, side * m.Y, m.Z), rod = m.Way(side, m.A), end = hand + rod * NunStickLen;
                Vector3 loose = Vector3.Lerp(new Vector3(0.12f, 0.1f * side, -1f).normalized, m.Way(side, m.A - lag * 1.15f * (1f - m.Stiff)), v.Fast[h]).normalized;
                NunWheel(p, v, h, m, hand, lag, link, f, sd, u, dt);
                nunLinks.Clear();
                if (h == 0 || !link)
                {
                    Vector3 from = end;
                    for (int i = 0; i < (link ? 3 : 1); i++)
                    {
                        Vector3 way = !link ? loose : m.Way(side, m.A - (m.A - NunAgo(v.Turned[h], now, 0.03f + 0.03f * i)) * 1.1f);
                        float low = 3f + sink, long_ = m.Chain + NunStickLen;
                        if (from.z + way.z * long_ < low)
                            way.z = Mathf.Min(0f, (low - from.z) / long_);  // (over the floor, never in it)
                        way = way.normalized;
                        nunLinks.Add(from + way * m.Chain);
                        nunLinks.Add(from = from + way * long_);
                    }
                }
                if (solid)
                    NunSolid(p, h, hand, rod, end, f, sd, u);
                else
                    NunFlat(p, h, hand, end, f, sd, u);
            }
            if (!solid)
                return;
            wpZ = wpSlope = 0f;
            WpDone();
        }

        static V2 NunAt(V2 o, V2 f, V2 sd, float u, Vector3 v) => o + (f * v.x + sd * v.y) * u;

        /// One hand's as parts of the figure. The last loose stick is marked by its stretch (1.0001 the right's, 1.0002 the left's): NunSee follows it.
        void NunSolid(Player p, int h, Vector3 hand, Vector3 rod, Vector3 end, V2 f, V2 sd, float u)
        {
            V2 o = p.Disp;
            if (nunLinks.Count > 0)
            {
                NunPart(NunAt(o, f, sd, u, end), end.z * u, -rod, f, sd, u, 1f);
                Vector3 from = end;
                for (int i = 0; i < nunLinks.Count; i += 2)
                {
                    Vector3 to = nunLinks[i], tip = nunLinks[i + 1];
                    wpZ = (from.z - MsHeldZ) * u;
                    WpChain(NunAt(o, f, sd, u, from), NunAt(o, f, sd, u, to), 0f, 3.6f, 0.52f, "ChainLink", (to.z - from.z) * u);
                    NunPart(NunAt(o, f, sd, u, to), to.z * u, (tip - to).normalized, f, sd, u, i + 2 < nunLinks.Count ? 1f : h == 0 ? 1.0001f : 1.0002f);
                    from = tip;
                }
            }
            wpZ = (hand.z - MsHeldZ) * u; wpSlope = rod.z;
            WpArm(h == 0 ? 1 : -1, NunAt(o, f, sd, u, hand), f * rod.x + sd * rod.y);
            wpSlope = 0f;
        }

        void NunPart(V2 at, float z, Vector3 way, V2 f, V2 sd, float u, float stretch)
        {
            wpZ = z - MsHeldZ * u; wpSlope = way.z;
            WpAdd("NunStick", at, f * way.x + sd * way.y, 1f, stretch);
            wpSlope = 0f;
        }

        /// One hand's from above: its shadow, the arm, the chuck and the wrapped fist.
        void NunFlat(Player p, int h, Vector3 hand3, Vector3 end3, V2 f, V2 sd, float u)
        {
            V2 o = p.Disp, hand = NunAt(o, f, sd, u, hand3), end = NunAt(o, f, sd, u, end3), sh = new V2(3f, 5f), from = end;
            V2 shoulder = o + V2.FromAngle(f.Angle + (h == 0 ? 1.45f : -1.45f)) * 10.5f, d = hand - shoulder, n = d.IsZero ? new V2(0f, 1f) : d.Normalized().Orthogonal();
            Rgba shc = new Rgba(0f, 0f, 0f, 0.26f);
            bool sticks = nunLinks.Count > 0;
            if (sticks)
            {
                Line(hand + sh, end + sh, NunStickW, shc);
                for (int i = 0; i < nunLinks.Count; i += 2)
                    Line(NunAt(o, f, sd, u, nunLinks[i]) + sh, NunAt(o, f, sd, u, nunLinks[i + 1]) + sh, NunStickW, shc);
            }
            if (n.X * (shoulder.X - o.X) + n.Y * (shoulder.Y - o.Y) < 0f)
                n = n * -1f;
            V2 elbow = (shoulder + hand) * 0.5f + n * Mathf.Max(0f, 6f - d.Length * 0.2f);
            Line(shoulder, elbow, 7.4f, NunInk);
            Line(elbow, hand, 7.4f, NunInk);
            Line(shoulder, elbow, 5f, NunSleeve);
            Line(elbow, hand, 5f, NunSleeve);
            Circle(shoulder, 5.2f, NunInk, 12);
            Circle(shoulder, 4.2f, NunSleeve.Mix(NunBand, 0.12f), 12);
            if (sticks)
            {
                NunStick(hand - (end - hand).Normalized() * 3f, end, 1f);
                for (int i = 0; i < nunLinks.Count; i += 2)
                {
                    V2 to = NunAt(o, f, sd, u, nunLinks[i]), tip = NunAt(o, f, sd, u, nunLinks[i + 1]);
                    for (int k = 0; k <= 3; k++)
                    {
                        V2 at = from + (to - from) * (k / 3f);
                        Circle(at, 1.9f, NunInk, 8);
                        Circle(at, 1.3f, NunChain, 8);
                    }
                    NunStick(to, tip, 1f);
                    from = tip;
                }
            }
            Circle(hand, 4.6f, NunInk, 12);
            Circle(hand, 3.5f, NunWrap, 12);
            Line(hand - new V2(2.4f, 0.8f), hand + new V2(2.4f, -0.8f), 0.8f, new Rgba(0.45f, 0.32f, 0.2f, 0.8f));  // the wrap's turns
        }

        /// A stick from `a` to `b`: black lacquer, steel caps at both ends, a crimson band inside each, a thin highlight.
        void NunStick(V2 a, V2 b, float alpha)
        {
            V2 d = b - a;
            float n = d.Length;
            if (n < 0.01f)
                return;
            V2 u = d * (1f / n), side = u.Orthogonal();
            Line(a, b, NunStickW + 1.8f, NunInk.WithAlpha(alpha));
            Line(a, b, NunStickW, NunLacquer.WithAlpha(alpha));
            Line(a + u * 0.8f, a + u * 3.5f, NunStickW + 0.4f, NunCap.WithAlpha(alpha));
            Line(b - u * 3.5f, b - u * 0.8f, NunStickW + 0.4f, NunCap.WithAlpha(alpha));
            Line(a + u * 5.5f, a + u * 7.8f, NunStickW + 0.2f, NunBand.WithAlpha(alpha));
            Line(b - u * 7.8f, b - u * 5.5f, NunStickW + 0.2f, NunBand.WithAlpha(alpha));
            Line(a + side * (NunStickW * 0.22f) + u * 4f, b + side * (NunStickW * 0.22f) - u * 4f, 0.8f, new Rgba(1f, 1f, 1f, 0.2f * alpha));
        }

        /// The hits from above, for the flat view: each one's lane, sweep or ring for a moment as it lands.
        void DrawNunStepFx(Effect fx)
        {
            int code = NunCodeOf(fx);
            var s = NunchakuMotion.StepOf(code);
            if (Ef3D || s == null || !game.Players.TryGetValue(Mathf.RoundToInt(fx.Radius) / 100, out var p))
                return;
            V2 f = (fx.Pos2 - fx.Pos).Normalized();
            float far = (fx.Pos2 - fx.Pos).Length / p.Weapon.Reach;
            foreach (var h in s.Hits)
            {
                float a = (fx.T - h.At + 0.03f) / 0.2f;
                if (a < 0f || a > 1f)
                    continue;
                Rgba c = NunCol(NunchakuMotion.StanceOf(code)).WithAlpha(0.7f * (1f - a));
                if (h.K == NunchakuMotion.Kind.Line)
                    Line(p.Disp + f * 30f, p.Disp + f * (h.Reach * far), h.Wide * 0.5f * (1f - a), c);
                else if (h.K == NunchakuMotion.Kind.Ring || h.Wide >= 360f)
                    Ring(p.Disp + f * h.Ahead, h.Reach * far * (0.5f + 0.5f * NodOut(a)), 5f * (1f - a) + 1f, c);
                else
                    for (int i = -6; i < 6; i++)
                    {
                        float w = h.Wide * 0.5f * Mathf.Deg2Rad / 6f, r = h.Reach * far * (0.5f + 0.5f * NodOut(a));
                        Line(p.Disp + V2.FromAngle(f.Angle + i * w) * r, p.Disp + V2.FromAngle(f.Angle + (i + 1) * w) * r, 5f * (1f - a) + 1f, c);
                    }
            }
        }

        void DrawNunSwatFx(Effect fx)
        {
            float a = fx.T / fx.Dur;
            if (!Ef3D)
                Ring(fx.Pos, 6f + 14f * a, 3f * (1f - a), Game.NunWind.WithAlpha(1f - a));
        }

        /// Over the head: in the Storm four diamonds for the chain (the fourth, the Thunderclap, glows when it's next); in the Windmill a tick for
        /// each shot deflected, thrown back out on the way to the Storm, and the chain's diamonds small under them.
        void DrawNunPips(Player p, float t)
        {
            V2 c = p.Disp + new V2(0f, -p.Def.BodyR - 16f);
            bool mill = p.NunStance == 1;
            Rgba col = NunCol(p.NunStance);
            if (mill)
            {
                for (int i = 0; i < Game.NunSwatCap; i++)
                {
                    V2 at = c + new V2((i - (Game.NunSwatCap - 1) / 2f) * 6f, 0f);
                    Rgba tick = i < p.NunSwats ? col : new Rgba(1f, 1f, 1f, 0.15f);
                    if (Ef3D)  // (Views/Models/Indicators.cs)
                    {
                        IndOver(p, at, 2.4f, default, 0f, tick);
                        continue;
                    }
                    Line(at - new V2(0f, 3.5f), at + new V2(0f, 3.5f), 3.2f, new Rgba(0f, 0f, 0f, 0.55f));
                    Line(at - new V2(0f, 2.8f), at + new V2(0f, 2.8f), 2f, tick);
                }
                c += new V2(0f, 8f);
            }
            int step = Game.NunStepOf(p.Combo);
            if (step == 0)
                return;
            for (int i = 0; i < NunchakuMotion.Steps; i++)
            {
                float sc = mill ? 0.65f : 1f, r = (i == 3 ? 3.8f : 3f) * sc;
                Rgba pip = i < step ? col : i == 3 && step == 3 ? col.Mix(Rgba.White, 0.4f).WithAlpha(0.6f + 0.4f * Mathf.Sin(t * 14f)) : new Rgba(1f, 1f, 1f, 0.15f);
                IndOver(p, c + new V2((i - 1.5f) * 9f * sc, 0f), r, new Rgba(0f, 0f, 0f, 0.55f), r + 1f, pip);
            }
        }
    }
}
