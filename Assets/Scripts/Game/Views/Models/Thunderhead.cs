using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Lightning Rod in the 3D view, the Thunderhead (rules: Core/Abilities/Elementalist/LightningRod.cs; what was picked: Docs/LightningRodRework.md).
    ///   - The cast: what's in the floor runs in to you, three copper rods (Blender's `ThunderRod`) break out of it, and the sky strikes you.
    ///   - While the charge is up the rods circle you under a turning thundercloud, which grows with each bolt.
    ///   - A hit on you (FxKind.RodBolt): its light jumps to the rod on that side and climbs it into the cloud, and the cloud strikes the shooter; then
    ///     the arcs on from there (FxKind.RodArc, in Lightning Rod's own blue: Static Bubble's stay LightningRodLook.cs's).
    ///   - The end: the rods sink back into the floor and the cloud tears apart.
    /// Each player's cast (`ThdOf`) keeps its own clock from Player.RodT and the effects sent. Drawn by `ThdFloor` (under everyone), `ThdThings` (the rods) and
    /// `ThdDraw` (from KtTrails, both passes); the pose is SpellClips.cs's. From above, without the model or with Visual effects off: LightningRodLook.cs
    /// (with them off the rods still stand).
    public partial class ArenaApp
    {
        const float ThdLag = 0.05f, ThdUp = 0.32f;                            // s: from the hit to the bolt out of the cloud; the cast to the sky's strike
        const float ThdRing = 42f, ThdUnit = 1.12f, ThdTall = 82f, ThdHigh = 158f;  // px: where the rods stand, a unit of theirs, their crown's height, the cloud's
        const float ThdTears = 1.35f, ThdKeeps = 2.3f;                         // s: the cloud's end; how long a strike's burn is remembered
        const int ThdRich = 5;                                                 // the newest strikes at once drawn in full: the rest without forks and sparks
        static readonly Rgba ThdDark = new Rgba(0.10f, 0.12f, 0.20f), ThdPale = new Rgba(0.55f, 0.66f, 0.88f);

        sealed class ThdHit { public float At, R; public V2 To, Dir; public int Rod, Seed; public readonly List<V2> Arcs = new List<V2>(); }

        sealed class ThdCast
        {
            public float Now, On, Off = Never, Left, Grown, Shook = -9f;  // on its own clock: this frame, the cast, the end; the charge left; how far the cloud has grown
            public V2 From, Pos, Cloud;                                   // where it was cast; its middle now; the cloud, which trails after you
            public V2 Lean;                                               // the rods lean back as you run
            public int Bolts;
            public readonly List<ThdHit> Hits = new List<ThdHit>();
            public const float Never = 1e9f;
            public float Age => Now - On;
            public float Gone => Now - Off;
        }
        readonly Dictionary<int, ThdCast> thdCasts = new Dictionary<int, ThdCast>();
        readonly HashSet<Effect> thdSeen = new HashSet<Effect>();

        /// Drawn this way: the 3D view, with its model.
        bool ThdMade => (pvView || pvProject) && !pvEye && AbMade("ThunderRod");

        /// One of its effects that it draws itself: the cast's ring, the bolts, the arcs.
        bool ThdFx(Effect fx) => fxOn && ThdMade && SameRgb(fx.Color, Game.RodBlue);

        float ThdCalm => fxReduced ? 0.5f : 1f;

        // --- What goes on --------------------------------------------------------------------------------------------------------

        /// A player's cast, run on to this frame; null: none.
        ThdCast ThdOf(Player p)
        {
            int key = unchecked(p.Id + pwSalt);
            float now = fxOn || PwLone ? KtClock : game.AnimT;
            bool on = p.RodT > 0f && !p.Downed, seen = thdCasts.TryGetValue(key, out var c);
            if (seen && c.Now == now)
                return c;
            if (!seen || now - c.Now > 0.5f || now < c.Now || on && (p.RodT > c.Left + 0.5f || c.Off < ThdCast.Never))  // (new, or cast again)
            {
                if (!on)
                {
                    thdCasts.Remove(key);
                    return null;
                }
                float age = (p.RodT > Game.RodTime ? Game.RodTimeMastered : Game.RodTime) - p.RodT;
                c = thdCasts[key] = new ThdCast { Now = now, On = now - age, From = p.Disp, Pos = p.Disp, Cloud = p.Disp };
            }
            float dt = Mathf.Min(0.1f, now - c.Now);
            bool mine = p.Id == game.MyId && pwSalt == 0 && !FxCalm;
            if (mine && c.Age < ThdUp && now - c.On >= ThdUp)
                OrbBlow(0.05f, 12f);
            c.Now = now;
            c.Left = p.RodT;
            if (!on && c.Off == ThdCast.Never)
                c.Off = now;
            if (c.Gone > ThdKeeps)
            {
                thdCasts.Remove(key);
                return null;
            }
            V2 step = p.Disp - c.Pos;
            c.Pos = p.Disp;
            if (step.Length > 90f)  // (a blink, or round the edge)
                c.Cloud = p.Disp;
            else if (dt > 0f)
                c.Lean = V2.Lerp(c.Lean, step / dt * 0.04f, 1f - Mathf.Exp(-8f * dt));
            c.Cloud = V2.Lerp(c.Cloud, p.Disp, 1f - Mathf.Exp(-7f * dt));
            c.Hits.RemoveAll(h => now - h.At > ThdKeeps);
            if (fxOn)
                ThdNews(p, c, mine);
            c.Grown = Mathf.Lerp(c.Grown, Mathf.Clamp01(c.Bolts / 16f), 1f - Mathf.Exp(-4f * dt));
            return c;
        }

        /// The bolts called since the last frame, and where each went on to.
        void ThdNews(Player p, ThdCast c, bool mine)
        {
            foreach (var fx in FxOf(FxKind.RodBolt))
            {
                if (fx.T > 0.2f || (int)fx.Pos2.X != p.Id || !thdSeen.Add(fx))
                    continue;
                V2 d = fx.Pos - p.Disp;
                var h = new ThdHit { At = c.Now - fx.T, To = fx.Pos, Dir = d.Length > 1f ? d.Normalized() : V2.FromAngle(p.Aim), R = Mathf.Clamp(fx.Radius, 10f, 40f), Seed = c.Bolts * 37 + 11 };
                float best = -9f;
                for (int k = 0; k < 3; k++)
                {
                    float near = V2.FromAngle(ThdAng(c, k)).Dot(h.Dir);
                    if (near > best)
                    {
                        best = near;
                        h.Rod = k;
                    }
                }
                c.Bolts++;
                c.Hits.Add(h);
                if (mine && c.Now - c.Shook > 0.12f)
                {
                    c.Shook = c.Now;
                    OrbBlow(0f, 2.4f);
                }
            }
            foreach (var fx in FxOf(FxKind.RodArc))
            {
                if (fx.T > 0.2f || !SameRgb(fx.Color, Game.RodBlue) || thdSeen.Contains(fx))
                    continue;
                for (int i = c.Hits.Count - 1; i >= 0; i--)
                    if (c.Hits[i].To.CloserThan(fx.Pos, 2f))
                    {
                        thdSeen.Add(fx);
                        c.Hits[i].Arcs.Add(fx.Pos2);
                        break;
                    }
            }
            if (thdSeen.Count > 200)
                thdSeen.RemoveWhere(fx => !game.Effects.Contains(fx));
        }

        void ClearThunderheads()
        {
            thdCasts.Clear();
            thdSeen.Clear();
        }

        // --- The rods --------------------------------------------------------------------------------------------------------------

        static float ThdAng(ThdCast c, int k) => 0.5f + k * MathX.Tau / 3f + 0.75f * Mathf.Max(0f, c.Age - 0.3f);

        /// How high rod k's point is: under the floor, up with a spring, and back down.
        static float ThdRise(ThdCast c, int k)
        {
            float a = c.Age - 0.15f - 0.035f * k;
            if (a <= 0f)
                return -99f;
            float z = Mathf.Lerp(-96f, 5f, VbSpring(a / 0.17f)) + 1.6f * Mathf.Sin(c.Now * 2.3f + k * 2f) * ZpL(a, 0.3f, 0.6f), o = c.Gone - 0.06f * k;
            return o <= 0f ? z : Mathf.Lerp(z + 9f * Mathf.Sin(Mathf.Min(1f, o / 0.16f) * MathX.Pi), -99f, Mathf.Pow(ZpL(o, 0.12f, 0.4f), 2f));
        }

        static V2 ThdFoot(ThdCast c, int k) => c.Pos + V2.FromAngle(ThdAng(c, k)) * ThdRing;
        static Vector3 ThdTip(ThdCast c, int k) => Zp3(ThdFoot(c, k) + V2.FromAngle(ThdAng(c, k)) * 9f - c.Lean, ThdRise(c, k) + ThdTall);

        /// Lit: as it comes up, and as a hit's light climbs it.
        static float ThdLit(ThdCast c, int k)
        {
            float hot = 1f - ZpL(c.Age, 0.34f, 0.75f);
            foreach (var h in c.Hits)
                if (h.Rod == k)
                    hot = Mathf.Max(hot, 1f - ZpL(c.Now - h.At, 0.02f, 0.3f));
            return hot;
        }

        /// WorldRenderer: the rods, standing.
        void ThdThings()
        {
            if (!ThdMade || !Pv3D)
                return;
            foreach (var p in game.Players.Values)
            {
                var c = ThdOf(p);
                if (c == null)
                    continue;
                for (int k = 0; k < 3; k++)
                    ThdRod(p, c, k);
            }
        }

        void ThdRod(Player p, ThdCast c, int k)
        {
            float up = ThdRise(c, k);
            if (up < -94f)
                return;
            float ang = ThdAng(c, k), hot = ThdLit(c, k) * ThdCalm, t = c.Now;
            V2 at = ThdFoot(c, k), back = V2.FromAngle(-ang);  // (the lean in the rod's own frame)
            float ahead = -(c.Lean.X * back.X - c.Lean.Y * back.Y), side = -(c.Lean.X * back.Y + c.Lean.Y * back.X);
            int mode = pvMode;
            PvFloor();
            if (MsThingBegin(FormThings + p.Id * 16 + 11 + k, at, ang, ThdUnit, ZpCyan, 98f, (int)(t * 60f) & 0xfffff, 1f, 0.35f * hot, up))
            {
                if (BmAb("ThunderRod"))
                {
                    var b = BmBone.Root.Turn(Vector3.zero, 0.13f + ahead / ThdTall, 0f, 0.05f * Mathf.Sin(t * 1.7f + k) - side / ThdTall);
                    bmHot = ZpCyan.WithAlpha(0.55f * hot);
                    BmHang("rod", b);
                    bmHot = default(Rgba);
                    var o = b;
                    o.O = b.At(V3(0f, 0f, 64.5f));
                    BmHang("orb", o, 0f, 0.8f + 0.9f * hot + 0.1f * Mathf.Sin(t * 21f + k));
                }
                MsThingEnd();
            }
            FormDone(at, mode);
        }

        // --- The floor -------------------------------------------------------------------------------------------------------------

        /// Under everyone: its light, the burns, the rods' shadows.
        void ThdFloor()
        {
            if (!fxOn || !ThdMade || !Pv3D)
                return;
            foreach (var p in game.Players.Values)
            {
                var c = ThdOf(p);
                if (c == null)
                    continue;
                float flash = 0f, on = ZpS(c.Age, 0.1f, 0.5f) * (1f - ZpL(c.Gone, 0f, 0.5f));
                foreach (var h in c.Hits)
                    flash = Mathf.Max(flash, 1f - (c.Now - h.At) / 0.25f);
                flash *= ThdCalm;
                ZpLit(c.Pos, 150f + 40f * flash, ZpBlue, (0.26f + 0.3f * flash) * on);
                ZpLit(c.Pos, 70f, ZpCyan, (0.3f + 0.3f * flash) * on);
                ZpBurn(c.From, 86f, c.Age - ThdUp, 7, 10);
                foreach (var h in c.Hits)
                {
                    float a = c.Now - h.At - ThdLag;
                    if (a < 0f)
                        continue;
                    ZpBurn(h.To, 30f + h.R * 0.5f, a, h.Seed, 6);
                    ZpLit(h.To, 130f, ZpCyan, 0.6f * ThdCalm * (1f - ZpL(a, 0f, 0.3f)));
                    for (int i = 0; i < h.Arcs.Count; i++)
                        ZpBurn(h.Arcs[i], 20f, (a - 0.09f) * 1.3f, h.Seed + 9 + i, 4);
                }
                for (int k = 0; k < 3; k++)
                    if (ThdRise(c, k) > -60f)
                        Circle(ThdFoot(c, k), 7f, new Rgba(0f, 0f, 0.02f, 0.35f), 16);
            }
        }

        // --- The lightning and the cloud ----------------------------------------------------------------------------------------------

        /// KtTrails, both passes.
        void ThdDraw(bool glow)
        {
            if (!fxOn || !ThdMade || thdCasts.Count == 0)
                return;
            zpG = glow;
            foreach (var p in game.Players.Values)
            {
                var c = ThdOf(p);
                if (c == null)
                    continue;
                ThdRaise(c);
                ThdCloud(c);
                int newest = c.Hits.Count - 1;
                for (int i = newest; i >= 0 && c.Now - c.Hits[i].At < 0.7f; i--)
                {
                    var h = c.Hits[i];
                    float a = c.Now - h.At;
                    bool rich = newest - i < ThdRich;
                    if (rich)
                    {
                        ThdTaken(c, h, a);
                        ThdClimb(c, h, a);
                    }
                    ThdStrike(c, h, a - ThdLag, rich);
                }
                ThdCrackle(p, c);
            }
        }

        Vector3 ThdCloudAt(ThdCast c) => Zp3(c.Cloud + new V2(0f, -4f), ThdHigh + 4f * Mathf.Sin(c.Now * 1.3f) + 60f * Mathf.Pow(ZpL(c.Gone, 0.2f, 1.6f), 2f));
        /// Where a bolt leaves the cloud, going that way.
        Vector3 ThdMouth(ThdCast c, V2 dir) => ThdCloudAt(c) + new Vector3(dir.X * 58f, dir.Y * 58f, -12f);

        /// The cast: the floor's charge running in, the sky's answer, the floor each rod breaks through (and goes back into).
        void ThdRaise(ThdCast c)
        {
            float a = c.Age;
            if (a < 0.3f)
            {
                EfBegin(c.Pos, 30f);
                for (int i = 0; i < 9; i++)
                {
                    float u = Mathf.Repeat(ZpH(i) + a * 3.4f, 1f), r = 110f * (1f - u) + 14f;
                    V2 d = V2.FromAngle(i * MathX.Tau / 9f + 0.5f * u);
                    ZpBolt(Zp3(c.Pos + d * (r + 44f * (1f - u) + 8f), 2f), Zp3(c.Pos + d * r, 3f), 2f, ZpL(a, 0f, 0.08f) * Mathf.Sin(MathX.Pi * u), ZpSeed(i, 20f), 9f, 1, 5f);
                }
                EfEnd();
            }
            ZpPillar(c.From, a - ThdUp + 0.02f, 0.34f, fxReduced ? 9f : 15f, 3, 520f);
            ZpBurst(c.From, 96f, a - ThdUp + 0.02f, 5, 0.5f);
            if (zpG)
                return;
            for (int k = 0; k < 3; k++)
            {
                ThdGrit(c.From + V2.FromAngle(0.5f + k * MathX.Tau / 3f) * ThdRing, a - 0.16f - 0.035f * k, 30 + k);
                ThdGrit(ThdFoot(c, k), c.Gone - 0.3f - 0.06f * k, 40 + k);
            }
        }

        void ThdGrit(V2 at, float a, int seed)
        {
            const float Life = 0.7f;
            if (a < 0f || a > Life)
                return;
            float f = 1f - a / Life;
            EfBegin(at, 4f);
            for (int i = 0; i < 5; i++)
                EfPuff(at + V2.FromAngle(i * 1.26f + seed) * (6f + 20f * ZpOut(a, 0f, 0.5f)), 5f + 14f * (1f - f), 7f + 9f * (1f - f), ZpDust.WithAlpha(0.4f * f));
            for (int i = 0; i < 9; i++)
            {
                float z = (90f + 130f * ZpH(seed + i + 7)) * a - 400f * a * a;
                if (z > 0f)
                    EfShard(Zp3(at + V2.FromAngle(i * 2.4f + seed) * (4f + (30f + 50f * ZpH(seed + i)) * a), z), 3f + 2.5f * ZpH(seed + i + 3), a * 9f + i, new Rgba(0.34f, 0.37f, 0.45f));
            }
            EfEnd();
        }

        /// Small arcs jumping on you while you're charged; they stutter over the last second.
        void ThdCrackle(Player p, ThdCast c)
        {
            float on = ZpS(c.Age, 0.3f, 0.5f) * (1f - ZpL(c.Gone, 0f, 0.3f));
            if (on <= 0f || LaunchHides(p) || p.RodT > 0f && p.RodT < 1f && Mathf.Sin(c.Now * 40f) > 0.3f)
                return;
            EfBegin(c.Pos, 24f);
            for (int i = 0; i < 4; i++)
            {
                uint s = ZpSeed(i + 410 + p.Id * 31, 18f);
                float an = Rand01(ref s) * MathX.Tau, z = 8f + 36f * Rand01(ref s);
                Vector3 a = Zp3(c.Pos + V2.FromAngle(an) * 9f, z), b = Zp3(c.Pos + V2.FromAngle(an + 0.9f) * (17f + 9f * Rand01(ref s)), z + 14f * Rand01(ref s) - 6f);
                ZpBolt(a, b, 1.3f, on, s, 5f, 0, 0f, 0.2f);
            }
            EfEnd();
        }

        /// A hit: it bursts on you, and its light jumps to the rod on that side.
        void ThdTaken(ThdCast c, ThdHit h, float a)
        {
            const float Life = 0.22f;
            if (a > Life)
                return;
            float f = 1f - a / Life;
            Vector3 at = Zp3(c.Pos + h.Dir * 15f, 26f);
            EfBegin(c.Pos, 24f);
            ZpLight(at, 20f * f, ZpCyan, 0.45f * f * ThdCalm);
            if (!zpG)
            {
                if (a < 0.06f)
                    EfBall(ZpXY(at), at.z, 4.5f * (1f - a / 0.08f), ZpWhite, 12);
                for (int i = 0; i < 7; i++)
                {
                    float an = i * 0.9f + h.Seed;
                    var w = new Vector3(Mathf.Cos(an), -0.6f * Mathf.Sin(an), 0.8f * Mathf.Sin(an));  // (in the plane that faces the camera)
                    EfStick(at + w * (6f + 18f * (1f - f)), at + w * (12f + 24f * (1f - f)), 2.6f * f, 0.3f, ZpWhite, ZpCyan.WithAlpha(0.2f));
                }
            }
            ZpHoop(at, 8f + 22f * (1f - f), h.Dir.Angle + 1.57f, 1.45f, 2.4f * f, ZpCyan.WithAlpha(f), 18);
            if (a < 0.16f)
                ZpBolt(at, Zp3(ThdFoot(c, h.Rod), 20f), 4.2f * (1f - a / 0.18f), 1f, ZpSeed(h.Seed, 30f), 9f, 1, 0f, 1f);
            EfEnd();
        }

        /// The light climbing the rod in coils, out of its crown and into the cloud.
        void ThdClimb(ThdCast c, ThdHit h, float a)
        {
            const float Life = 0.26f;
            if (a > Life)
                return;
            float f = 1f - a / Life;
            V2 foot = ThdFoot(c, h.Rod);
            Vector3 tip = ThdTip(c, h.Rod);
            EfBegin(foot, 40f);
            for (int i = 0; i < 4; i++)
            {
                float u = Mathf.Repeat(a * 9f + i * 0.25f, 1f);
                ZpHoop(Vector3.Lerp(Zp3(foot, 12f), tip, u), 7f + 3f * u, a * 30f, 0.15f, 2f * f, (zpG ? ZpBlue : ZpCyan).WithAlpha(f), 14);
            }
            ZpLight(tip, 24f * f + 6f, ZpCyan, 0.9f * f * ThdCalm);
            ZpBolt(tip, ThdMouth(c, h.Dir * 0.5f), 5.5f * f, 1f, ZpSeed(h.Seed + 1, 30f), 8f, 2, 0f, 1f);
            EfEnd();
        }

        /// The cloud's answer: down onto the shooter, `a` s after it left, then on to the ones near it.
        void ThdStrike(ThdCast c, ThdHit h, float a, bool rich)
        {
            const float Life = 0.3f;
            if (a < 0f)
                return;
            if (a < Life)
            {
                float f = 1f - a / Life, flick = 0.78f + 0.22f * EfNoise((int)(a * 60f) + h.Seed);
                Vector3 from = ThdMouth(c, h.Dir), to = Zp3(h.To, 14f);
                EfBegin(h.To, 40f);
                ZpBolt(from, to, 7.5f * f * flick, 1f, ZpSeed(h.Seed + 3, 24f), 20f, rich ? 3 : 0, 0f, 1f);
                if (rich)
                    ZpBolt(from, to, 3f * f, f, ZpSeed(h.Seed + 5, 30f), 40f, 2, 0f, 1f);
                EfEnd();
            }
            ThdLand(h.To, 44f + h.R, a, h.Seed, h.R, rich);
            for (int i = 0; i < h.Arcs.Count; i++)
            {
                float b = a - 0.07f - 0.03f * i;
                if (b < 0f || b > Life)
                    continue;
                float f = 1f - b / Life;
                EfBegin(h.Arcs[i], 30f);
                ZpBolt(Zp3(h.To, 24f), Zp3(h.Arcs[i], 22f), 4f * f, f, ZpSeed(h.Seed + 50 + i), -1f, rich ? 2 : 0, 16f, 0.9f);
                EfEnd();
                ThdLand(h.Arcs[i], 32f, b, h.Seed + 60 + i, 11f, rich);
            }
        }

        /// Where a bolt lands: a flash, a wave, arcs run out over the floor and round whoever it struck, sparks.
        void ThdLand(V2 at, float R, float a, int seed, float body, bool rich)
        {
            const float Life = 0.42f;
            if (a > Life)
                return;
            float k = a / Life, f = 1f - k, e = ZpOut(k, 0f, 0.8f);
            EfBegin(at, 8f);
            ZpLight(Zp3(at, 20f), R * 1.3f, ZpBlue, 0.42f * f * f * ThdCalm);
            ZpLight(Zp3(at, 20f), R * 0.7f, ZpCyan, 0.4f * f * f * ThdCalm);
            EfWave(at, R * 1.1f * e, 22f * f + 1f, (zpG ? ZpBlue : ZpCyan).WithAlpha(0.7f * f), 36);
            if (!zpG)
            {
                EfWave(at, R * 1.04f * e, 8f * f + 0.6f, ZpWhite.WithAlpha(0.95f * f), 36);
                if (a < 0.1f && !fxReduced)
                    EfBall(at, 20f, body * 1.35f * (1f - a / 0.13f), ZpWhite, 16);
            }
            for (int i = 0; i < (rich ? 6 : 3); i++)
            {
                V2 d = V2.FromAngle(i * MathX.Tau / 6f + 0.7f * EfNoise(seed + i));
                float r = R * (0.15f + 0.6f * e);
                ZpBolt(Zp3(at + d * r, 3f + 10f * f), Zp3(at + d * (r + R * 0.5f * f), 2f), 1.9f * f, f, ZpSeed(seed + i), -1f, 0, 4f);
            }
            for (int i = 0; i < 4 && rich; i++)
            {
                float an = i * 1.57f + a * 24f;
                ZpBolt(Zp3(at + V2.FromAngle(an) * body, 4f + 9f * i), Zp3(at + V2.FromAngle(an + 2f) * body * 1.1f, 16f + 9f * i), 1.7f * f, f, ZpSeed(seed + i + 20), 6f, 0);
            }
            for (int i = 0; i < 16 && rich && !zpG; i++)
            {
                V2 d = V2.FromAngle(i * 2.4f + seed);
                float v = R * (1.2f + 2.4f * ZpH(seed + i + 11)), up = 120f + 220f * ZpH(seed + i + 23);
                if (6f + up * a - 420f * a * a > 0f)
                    EfStick(ZpThrown(at, d, R, v, up, a), ZpThrown(at, d, R, v, up, Mathf.Max(0f, a - 0.05f)), 2.8f, 0.3f, ZpWhite, ZpCyan.WithAlpha(0.3f));
            }
            EfEnd();
        }

        // --- The cloud -------------------------------------------------------------------------------------------------------------

        struct ThdBand { public int N; public float R, Z, Size, Pale; }
        /// From the outside in: the wisps drawn out round it, its skirt, its rim, its crown (its eye stays open).
        static readonly ThdBand[] ThdBands =
        {
            new ThdBand { N = 28, R = 1.15f, Z = -2f, Size = 15f, Pale = 0.24f },
            new ThdBand { N = 15, R = 0.80f, Z = -11f, Size = 18f, Pale = 0.02f },
            new ThdBand { N = 18, R = 1.05f, Z = 2f, Size = 21f, Pale = 0.16f },
            new ThdBand { N = 10, R = 0.62f, Z = 15f, Size = 16f, Pale = 0.30f },
        };

        void ThdCloud(ThdCast c)
        {
            float grow = ZpOut(c.Age, 0.34f, 0.95f), torn = ZpL(c.Gone, 0.15f, ThdTears), al = grow * (1f - torn);
            if (al <= 0.01f)
                return;
            Vector3 mid = ThdCloudAt(c);
            float R = (60f + 16f * c.Grown) * grow * (1f + 0.9f * torn);
            EfBegin(ZpXY(mid), mid.z);
            if (zpG)
                ThdCloudGlow(c, mid, R, al);
            else
            {
                ThdLookBehind(mid, R * 1.9f);
                for (int band = 0; band < ThdBands.Length; band++)
                    ThdPuffs(c, mid, R, al, grow, torn, band);
            }
            for (int i = 0; i < 4; i++)  // what flickers inside it
            {
                uint s = ZpSeed(600 + i, 11f);
                if (Rand01(ref s) > 0.6f)
                    continue;
                float an = Rand01(ref s) * MathX.Tau, r = R * (0.5f + 0.6f * Rand01(ref s));
                Vector3 a = mid + new Vector3(Mathf.Cos(an) * r, Mathf.Sin(an) * r, 12f), b = mid + new Vector3(Mathf.Cos(an + 0.9f) * r * 1.1f, Mathf.Sin(an + 0.9f) * r * 1.1f, 8f * Rand01(ref s));
                ZpBolt(a, b, 1.9f, al, s, 9f, 1, 0f, 0.3f);
            }
            for (int k = 0; k < 3 && c.Gone < 0f; k++)  // the rods' crowns, to the cloud and to each other
            {
                uint s = ZpSeed(620 + k, 16f), q = ZpSeed(640 + k, 14f);
                Vector3 tip = ThdTip(c, k);
                V2 d = V2.FromAngle(ThdAng(c, k));
                if (Rand01(ref s) < 0.62f)
                    ZpBolt(tip, mid + new Vector3(d.X * R * 0.6f, d.Y * R * 0.6f, -14f), 1.7f, 0.9f * al, s, 9f, 1, 0f, 0.8f);
                if (Rand01(ref q) < 0.5f)
                    ZpBolt(tip, ThdTip(c, (k + 1) % 3), 1.3f, 0.8f * al, q, 13f, 0, 8f);
            }
            EfEnd();
        }

        const float ThdSeen = 34f;  // px: how far round what's behind the cloud it thins
        readonly List<Vector2> thdBehind = new List<Vector2>();

        /// Who and what is behind the cloud on the screen, in px round its middle: it thins in front of the enemies, your friends and the shots, so none of them is hidden.
        void ThdLookBehind(Vector3 mid, float reach)
        {
            thdBehind.Clear();
            Vector3 m = EfCam(mid);
            foreach (var e in game.Enemies.Values)
                ThdBehind(e.Disp, 14f, m, reach);
            foreach (var p in game.Players.Values)
                ThdBehind(p.Disp, 20f, m, reach);
            foreach (var b in game.Bullets.Values)
                if (Defs.IsEnemyShot(b.Kind))
                    ThdBehind(b.Pos, 14f, m, reach);
        }

        void ThdBehind(V2 at, float z, Vector3 mid, float reach)
        {
            if (thdBehind.Count >= 40)
                return;
            Vector2 d = ThdOnScreen(EfCam(new Vector3(at.X, at.Y, z)), mid);
            if (d.x * d.x + d.y * d.y < reach * reach)
                thdBehind.Add(d);
        }

        static Vector2 ThdOnScreen(Vector3 cam, Vector3 mid)
        {
            float k = mid.z / cam.z;
            return new Vector2(cam.x * k - mid.x, cam.y * k - mid.y);
        }

        /// How much of a puff is left in front of them.
        float ThdVeil(Vector3 at, float size, Vector3 mid)
        {
            if (thdBehind.Count == 0)
                return 1f;
            Vector2 q = ThdOnScreen(EfCam(at), mid);
            float near = 1e9f;
            foreach (var d in thdBehind)
                near = Mathf.Min(near, (d.x - q.x) * (d.x - q.x) + (d.y - q.y) * (d.y - q.y));
            return Mathf.Lerp(0.16f, 1f, ZpS(Mathf.Sqrt(near), size * 0.5f, size + ThdSeen));
        }

        void ThdCloudGlow(ThdCast c, Vector3 mid, float R, float al)
        {
            ZpLight(mid - new Vector3(0f, 0f, 16f), R * 1.5f, ZpBlue, 0.20f * al * (1f + 0.4f * EfNoise((int)(c.Now * 14f)) * ThdCalm));
            ZpLight(mid, R * 0.7f, ZpCyan, 0.16f * al);
            for (int i = c.Hits.Count - 1, n = 0; i >= 0 && n < ThdRich; i--, n++)
            {
                var h = c.Hits[i];
                float f = (1f - ZpL(c.Now - h.At, 0.03f, 0.34f)) * al * ThdCalm;
                if (f <= 0f)
                    continue;
                ZpLight(mid + new Vector3(h.Dir.X, h.Dir.Y, 0f) * (R * 0.75f), 38f, ZpCyan, 0.34f * f);
                ZpLight(mid, R * 1.4f, ZpBlue, 0.2f * f);
            }
        }

        void ThdPuffs(ThdCast c, Vector3 mid, float R, float al, float grow, float torn, int band)
        {
            var b = ThdBands[band];
            bool wisp = band == 0;
            float turn = 0.85f * c.Now, now = c.Now;
            Vector3 cam = EfCam(mid);
            for (int i = 0; i < b.N; i++)
            {
                float s = ZpH(i * 3 + band * 41), arm = wisp ? i % 7 / 7f : 0f;  // (the wisps: four arms of seven)
                V2 d = V2.FromAngle(wisp ? i / 7 * MathX.Tau / 4f - arm * 1.5f + turn * 1.15f : i * MathX.Tau / b.N + turn * (1.1f - 0.12f * band) + 0.3f * s);
                float lit = (1f - ZpL(c.Age, 0.34f, 0.7f)) * ThdCalm;
                foreach (var h in c.Hits)
                    lit = Mathf.Max(lit, (1f - ZpL(now - h.At, 0.04f, 0.32f)) * Mathf.Clamp01(0.35f + 0.75f * d.Dot(h.Dir)) * ThdCalm);
                if (!fxReduced && EfNoise((int)(now * 9f) * 7 + i * 3 + band * 11) > 0.86f)
                    lit = Mathf.Max(lit, 0.5f);
                float size = b.Size * (0.8f + 0.45f * s) * (wisp ? 1.15f - 0.75f * arm : 1f + 0.18f * c.Grown) * (0.5f + 0.5f * grow) * (1f - 0.3f * torn), a = (wisp ? 0.5f : 0.7f) * al;
                V2 at = ZpXY(mid) + d * (R * (b.R + (wisp ? 0.75f * arm : 0.14f * (s - 0.5f))));
                float z = mid.z + b.Z + 3f * Mathf.Sin(now * 1.9f + i);
                a *= ThdVeil(new Vector3(at.X, at.Y, z), size, cam);
                Rgba col = ThdDark.Mix(ThdPale, b.Pale + 0.08f * s).Mix(ZpWhite.Mix(ZpCyan, 0.35f), 0.72f * lit);
                EfPuff(at, z, size, col.WithAlpha(a));
                EfPuff(at + new V2(-0.22f, -0.1f) * size, z + 0.42f * size, size * 0.62f, col.Mix(ThdPale, 0.34f).WithAlpha(a * 0.62f));  // (lit from above)
                if (band > 1)
                    EfPuff(at + new V2(-0.3f, -0.12f) * size, z + 0.62f * size, size * 0.34f, col.Mix(ZpWhite, 0.3f).WithAlpha(a * 0.45f));
            }
        }
    }
}
