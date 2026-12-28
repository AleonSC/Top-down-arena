using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Frost Lance's look (Core/FrostLance.cs has the rules; its Alt Winterfall is in WinterfallLook.cs):
    ///   - the lance itself (a frozen haft, a hex guard, a faceted crystal head) in the model's hands (FlHandPose, from
    ///     CharacterModels.cs). Its pose comes from the newest FxKind.FrostStep of its owner (FlStepPose, from the effect's age), or
    ///     from Winterfall's throw and catch; whenever the source changes (a new step, a step ending, a parry breaking it) the drawn
    ///     pose blends from where the lance was (FlBlendIn / FlBlendOut), so the chain flows: each step already starts about where
    ///     the one before ended.
    ///   - each step (DrawFrostStepFx): the frost crescents of Shiver Crescent and Backhand Rime, Crystal Row's crack running out,
    ///     the Shatterquake's rune, the lines to its crystals and the ring; flung shards are worked out from the age (hash-seeded),
    ///     so every screen draws the same.
    ///   - the planted crystals (ZoneKind.FrostCrystal, DrawFrostGarden), standing till the quake or their time is up.
    ///   - FxKind.FrostBurst (a freeze, a shatter, the quake's stamp, a crystal's burst), FxKind.FrostBreak (a parry breaking the
    ///     lance), the chill pips under enemies (DrawFrostChill), the chain pips and the Rime Counter's glow under the player, and
    ///     the additive glow (DrawFrostLanceGlow, from Juice.cs DrawGlowPass).
    public partial class ArenaApp
    {
        static readonly Rgba FlDeep = new Rgba(0.1f, 0.35f, 0.55f), FlMid = new Rgba(0.37f, 0.78f, 0.95f), FlTip = new Rgba(0.94f, 0.98f, 1f),
            FlEdge = new Rgba(0.024f, 0.1f, 0.17f, 0.9f), FlIce = new Rgba(0.56f, 0.89f, 1f), FlRim = new Rgba(0.84f, 0.96f, 1f),
            FlHaft = new Rgba(0.31f, 0.52f, 0.66f), FlGold = new Rgba(1f, 0.81f, 0.48f);
        const float FlLen = 112f, FlSide = 4f, FlBlendIn = 0.08f, FlBlendOut = 0.24f;

        struct FlPose { public float A, Bx, Len, Ext, Glow, Z, Up; }  // (Z px over the hands' height, Up its rise along it: the 3D view)

        class FlState
        {
            public object Src;
            public bool Idle = true;
            public FlPose From, Last;
            public float BlendAt = -9f, BlendDur = 0.1f;
            public int Frame = -1;
            public FlPose Now;
        }
        readonly Dictionary<int, FlState> flStates = new Dictionary<int, FlState>();

        static float FlSeg(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
        static float FlEo(float t) { t = Mathf.Clamp01(t); return 1f - (1f - t) * (1f - t) * (1f - t); }
        static float FlEio(float t) { t = Mathf.Clamp01(t); return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f; }
        static int FlOwner(Effect fx) => Mathf.RoundToInt(fx.Pos2.Y) / 8;
        static int FlStepOf(Effect fx) => Mathf.RoundToInt(fx.Pos2.Y) % 8;
        static float FlAge(Effect fx) => fx.T + (fx.Color.A < 0.75f ? Game.FlWind[FlStepOf(fx) % Game.FlSteps] : 0f);

        /// The lance's pose `c` into a step, its angle relative to the step's aim.
        static FlPose FlStepPose(int step, float c)
        {
            var m = new FlPose { Bx = -4f, Len = 1f, Glow = 0.6f };
            switch (step)
            {
                case 0:  // Shiver Crescent: sweep left to right, then hold out on the right (Backhand starts there)
                    m.A = Mathf.Lerp(-1.45f, 1.4f, FlEio(FlSeg(c, 0f, 0.18f)));
                    m.Ext = 52f * (1f - FlSeg(c, 0.18f, 0.32f)) * FlSeg(c, 0f, 0.04f);
                    break;
                case 1:  // Backhand Rime: back across, ending out on the left (the Waltz winds from there)
                    m.A = Mathf.Lerp(1.42f, -1.55f, FlEio(FlSeg(c, 0f, 0.17f)));
                    m.Ext = 48f * (1f - FlSeg(c, 0.17f, 0.3f));
                    break;
                case 2:  // Crystal Row: drawn back, the point driven into the floor ahead, held, drawn out
                {
                    float stab = FlEo(FlSeg(c, 0.05f, 0.12f)) * (1f - FlEio(FlSeg(c, 0.36f, 0.6f)));
                    m.A = Mathf.Lerp(-1.2f, 0f, FlEo(FlSeg(c, 0f, 0.07f)));
                    m.Bx = Mathf.Lerp(-22f, 20f, stab);
                    m.Len = 1f - 0.15f * stab;
                    m.Z = Mathf.Lerp(8f, 2f, stab);
                    m.Up = -0.45f * stab;
                    m.Ext = 40f * stab * (1f - FlSeg(c, 0.14f, 0.3f));
                    m.Glow = 0.6f + 0.6f * stab;
                    break;
                }
                default:  // Shatterquake: turned point up, lifted, its butt stamped down, held while the ring runs
                {
                    float up = FlEo(FlSeg(c, 0f, 0.13f)), down = FlSeg(c, 0.19f, 0.25f), lift = FlEio(FlSeg(c, 0.6f, 0.93f));
                    down *= down;
                    m.A = 0.1f + 0.18f * lift;
                    m.Bx = Mathf.Lerp(Mathf.Lerp(4f, 15f, up), -18f, lift);
                    m.Up = Mathf.Lerp(2.6f * up, 0f, lift);
                    m.Z = Mathf.Lerp(Mathf.Lerp(20f * up, -19f, down), 0f, lift);
                    m.Glow = 0.6f + 1.4f * up * (1f - lift);
                    break;
                }
            }
            return m;
        }

        FlPose FlIdlePose(Player p, float t) => new FlPose { A = p.Aim + 0.28f + 0.02f * Mathf.Sin(t * 2.4f), Bx = -18f, Len = 1f, Glow = 0.35f };

        static float FlAngleLerp(float a, float b, float k) => a + (Mathf.Repeat(b - a + MathX.Pi, MathX.Tau) - MathX.Pi) * k;

        /// The newest step or break effect of player `id` (null: none playing).
        Effect FlNewest(int id)
        {
            Effect best = null;
            foreach (var fx in game.Effects)
            {
                bool mine = fx.Kind == FxKind.FrostStep ? FlOwner(fx) == id : fx.Kind == FxKind.FrostBreak && Mathf.RoundToInt(fx.Pos2.Y) == id;
                if (mine && fx.T < fx.Dur && (best == null || fx.T < best.T))
                    best = fx;
            }
            return best;
        }

        /// This frame's lance pose for `p` (world angle), with the blending between sources.
        FlPose FlPoseOf(Player p, float t)
        {
            FlState st;
            if (!flStates.TryGetValue(p.Id, out st))
                flStates[p.Id] = st = new FlState();
            if (st.Frame == Time.frameCount)
                return st.Now;
            st.Frame = Time.frameCount;
            var src = FlNewest(p.Id);
            FlPose target;
            bool idle = true;
            object key = src;
            if (src != null && src.Kind == FxKind.FrostStep && FlAge(src) < Game.FlDur[FlStepOf(src) % Game.FlSteps])
            {
                target = FlStepPose(FlStepOf(src) % Game.FlSteps, FlAge(src));
                target.A += src.Pos2.X;
                idle = false;
            }
            else if (WfPose(p, t, out target, ref key))
                idle = false;  // hurling it, or catching it (WinterfallLook.cs)
            else
            {
                target = FlIdlePose(p, t);
                if (src != null && src.Kind == FxKind.FrostBreak)
                    target.Len = FlEo(FlSeg(src.T, 0.12f, 0.4f));  // a new lance grows back after the parry broke it
            }
            if (key != st.Src || idle != st.Idle)
            {
                st.From = st.BlendAt > -9f ? st.Last : target;
                st.BlendAt = t;
                st.BlendDur = idle ? FlBlendOut : FlBlendIn;
                if (src != null && src.Kind == FxKind.FrostBreak || key == (object)p)
                    st.BlendDur = 0.01f;
                st.Src = key;
                st.Idle = idle;
            }
            float u = Mathf.Clamp01((t - st.BlendAt) / st.BlendDur);
            u = u * u * (3f - 2f * u);
            var m = new FlPose
            {
                A = FlAngleLerp(st.From.A, target.A, u), Bx = Mathf.Lerp(st.From.Bx, target.Bx, u), Len = Mathf.Lerp(st.From.Len, target.Len, u),
                Ext = Mathf.Lerp(st.From.Ext, target.Ext, u), Glow = Mathf.Lerp(st.From.Glow, target.Glow, u), Z = Mathf.Lerp(st.From.Z, target.Z, u), Up = Mathf.Lerp(st.From.Up, target.Up, u),
            };
            if (u >= 1f)
                m = target;
            st.Last = m;
            st.Now = m;
            return m;
        }

        /// The model's hands on the lance's shaft (model frame: x along the aim, y to the right).
        void FlHandPose(Player p, ref float rhx, ref float rhy, ref float lhx, ref float lhy)
        {
            var m = FlPoseOf(p, Time.time);
            float ra = m.A - p.Aim, c = Mathf.Cos(ra), s = Mathf.Sin(ra);
            float xr = m.Bx + 30f * m.Len, xl = m.Bx + 13f * m.Len;
            rhx = xr * c - FlSide * s; rhy = xr * s + FlSide * c;
            lhx = xl * c - FlSide * s; lhy = xl * s + FlSide * c;
        }

        /// From the player loop: the lance held (over the model's arms), the gloves on it, the chain pips.
        void DrawFrostLanceHeld(Player p, float t)
        {
            if (p.Weapon.Id != WeaponId.FrostLance || p.Downed)
                return;
            var m = FlPoseOf(p, t);
            V2 d = V2.FromAngle(m.A), n = d.Orthogonal(), o = p.Disp + n * FlSide;
            if (WpPose(p.Disp, 1f, "FrostLance", p))  // (the 3D view: Views/Models/WeaponBlender.cs)
            {
                float flat = 1f / Mathf.Sqrt(1f + m.Up * m.Up);  // (how much of its length lies along the floor)
                wpZ = m.Z; wpSlope = m.Up;
                WpAdd("FrostLance", o + d * m.Bx, d, 1f, m.Len);
                if (m.Ext > 2f)
                {
                    float at = (FlLen * m.Len - 12f) * flat;
                    wpZ = m.Z + at * m.Up;
                    WpAdd("FrostTip", o + d * (m.Bx + at), d, 1f, (m.Ext + 12f) / 100f);
                }
                float len = Mathf.Max(m.Len, 0.5f), hr = 30f * len * flat, hl = 13f * len * flat;  // (a new one growing: the hands wait on it)
                wpZ = m.Z + hl * m.Up;
                WpArm(1, o + d * (m.Bx + hl), d);
                wpZ = m.Z + hr * m.Up;
                WpArm(-1, o + d * (m.Bx + hr), d);
                wpRest = flStates[p.Id].Idle && FlNewest(p.Id) == null ? 0 : -1;
                WpDone();
                wpRest = -1;
                CmFreeArm(p);  // (casting with its left hand: Views/Models/SpellMoves.cs)
                DrawFlPips(p, t);
                return;
            }
            FlLance(o, d, m.Bx, FlLen * m.Len, m.Ext, 1f, t);
            foreach (float x in new[] { m.Bx + 13f * m.Len, m.Bx + 30f * m.Len })
            {
                V2 h = o + d * x;
                Circle(h, 5f, FlEdge, 12);
                Circle(h, 4.2f, new Rgba(0.62f, 0.72f, 0.8f), 12);
                Circle(h - new V2(1.1f, 1.4f), 1.3f, new Rgba(1f, 1f, 1f, 0.45f), 6);
            }
            DrawFlPips(p, t);
        }

        // --- pieces ---------------------------------------------------------------------------------------------

        /// A faceted ice crystal from x0 to x1 along `d` from `o`: deep blue at its root, white at its point, a lit upper half,
        /// a dark outline and a bright ridge.
        void FlCrystal(V2 o, V2 d, float x0, float x1, float w, float a)
        {
            float L = x1 - x0;
            if (L < 1f || a <= 0.01f)
                return;
            V2 n = d.Orthogonal();
            V2 p0 = o + d * x0, p3 = o + d * x1, m1 = o + d * (x0 + L * 0.16f), m2 = o + d * (x0 + L * 0.68f);
            V2 p1 = m1 + n * w, p2 = m2 + n * (w * 0.72f), p4 = m2 - n * (w * 0.72f), p5 = m1 - n * w;
            Rgba c0 = FlDeep.WithAlpha(a), c1 = FlDeep.Mix(FlMid, 0.4f).WithAlpha(a), c2 = FlMid.Mix(FlTip, 0.35f).WithAlpha(a), c3 = FlTip.WithAlpha(a);
            // outline first, a hair bigger
            V2 q0 = p0 - d * 1.2f, q3 = p3 + d * 1.6f, q1 = p1 + n * 1.2f, q2 = p2 + n * 1.2f, q4 = p4 - n * 1.2f, q5 = p5 - n * 1.2f;
            Rgba e = FlEdge.WithAlpha(FlEdge.A * a);
            VTri(q0, e, q1, e, q5, e); VTri(q1, e, q2, e, q4, e); VTri(q1, e, q4, e, q5, e); VTri(q2, e, q3, e, q4, e);
            VTri(p0, c0, p1, c1, p5, c1); VTri(p1, c1, p2, c2, p4, c2); VTri(p1, c1, p4, c2, p5, c1); VTri(p2, c2, p3, c3, p4, c2);
            Rgba hi = new Rgba(0.88f, 0.98f, 1f, 0.32f * a);
            SetColor(hi);
            Tri(p0, p1, m1); Tri(m1, p1, p2); Tri(m1, p2, m2); Tri(m2, p2, p3);
            Line(o + d * (x0 + L * 0.06f), p3 - d * 1.5f, 1f, new Rgba(1f, 1f, 1f, 0.8f * a));
        }

        /// The lance: haft from bx along `d` (len long in all), banded with frost, a crystal pommel, a hex guard, the crystal
        /// head, and `ext` px of frost sleeve shooting past its point.
        void FlLance(V2 o, V2 d, float bx, float len, float ext, float a, float t)
        {
            if (len < 4f || a <= 0.01f)
                return;
            V2 n = d.Orthogonal();
            float sh = len * 0.42f;
            V2 b = o + d * bx, g = o + d * (bx + sh);
            Line(b + n * 2f + new V2(2f, 3f), g + new V2(2f, 3f) + d * (len - sh), 4f, new Rgba(0f, 0.03f, 0.06f, 0.28f * a));  // shadow
            Line(b, g, 6.5f, FlEdge.WithAlpha(a));
            Line(b, g, 3.4f, FlHaft.WithAlpha(a));
            Line(b - n * 0.9f, g - n * 0.9f, 1f, new Rgba(0.8f, 0.95f, 1f, 0.65f * a));
            for (int i = 1; i < 4; i++)
            {
                V2 m = o + d * (bx + sh * i / 4f);
                Line(m - n * 2.4f, m + d * 3f + n * 2.4f, 1f, new Rgba(0.7f, 0.92f, 1f, 0.5f * a));
            }
            FlDiamond(b - d * 2f, d, 5f, 3.6f, new Rgba(0.75f, 0.94f, 1f, a), a);
            // the hex guard
            V2 g0 = g - d * 2f, g1 = g + d * 4f + n * 8.5f, g2 = g + d * 10f + n * 3f, g3 = g + d * 7f, g4 = g + d * 10f - n * 3f, g5 = g + d * 4f - n * 8.5f;
            SetColor(FlEdge.WithAlpha(a));
            Tri(g0 - d, g1 + n, g3); Tri(g1 + n, g2 + d, g3); Tri(g0 - d, g3, g5 - n); Tri(g5 - n, g3, g4 + d);
            SetColor(new Rgba(0.78f, 0.95f, 1f, a));
            Tri(g0, g1, g3); Tri(g1, g2, g3); Tri(g0, g3, g5); Tri(g5, g3, g4);
            FlCrystal(o, d, bx + sh + 5f, bx + len, 6.4f, a);
            if (ext > 2f)
                FlCrystal(o, d, bx + len - 12f, bx + len + ext, 5f, a * Mathf.Clamp01(ext / 20f) * 0.95f);
        }

        void FlDiamond(V2 c, V2 d, float l, float w, Rgba col, float a)
        {
            V2 n = d.Orthogonal();
            SetColor(FlEdge.WithAlpha(a));
            Tri(c - d * (l + 1f), c + n * (w + 1f), c + d * (l + 1f)); Tri(c - d * (l + 1f), c - n * (w + 1f), c + d * (l + 1f));
            SetColor(col);
            Tri(c - d * l, c + n * w, c + d * l); Tri(c - d * l, c - n * w, c + d * l);
        }

        /// A soft ellipse (shadows), along `ax`.
        void FlEllipse(V2 c, float rx, float ry, float ang, Rgba col)
        {
            V2.Axes(ang, out V2 ax, out V2 ay);
            SetColor(col);
            const int N = 14;
            for (int i = 0; i < N; i++)
            {
                float a0 = MathX.Tau * i / N, a1 = MathX.Tau * (i + 1) / N;
                Tri(c, c + ax * (Mathf.Cos(a0) * rx) + ay * (Mathf.Sin(a0) * ry), c + ax * (Mathf.Cos(a1) * rx) + ay * (Mathf.Sin(a1) * ry));
            }
        }

        /// A frost band between radii r0 and r1 round `c`, swept from a0 to a1: brightest and thickest at its leading edge, with
        /// a white rim and two thinner inner rims.
        void FlFrostArc(V2 c, float r0, float r1, float a0, float a1, float al)
        {
            if (al <= 0.01f || Mathf.Abs(a1 - a0) < 0.02f)
                return;
            if (pvMode == PvAir)  // (3D: a slanting cut in the air with frost falling under it, Views/Models/EffectsAir.cs)
            {
                float from = Mathf.Abs(a1 - a0) > 4f ? a1 - Mathf.Sign(a1 - a0) * 4f : a0, z0 = EfHand + 15f, z1 = EfHand - 7f;
                EfSweep(c, r0, r1, from, a1, z0, z1, FlIce.WithAlpha(al * 0.6f), FlRim.WithAlpha(al), 6f, 28);
                EfSweep(c, Mathf.Lerp(r0, r1, 0.35f), r1 * 0.86f, a0 + (a1 - a0) * 0.35f, a1, z0 + 5f, z1 + 6f, FlMid.WithAlpha(al * 0.35f), FlIce.WithAlpha(al * 0.6f), 2.5f, 20);
                EfDown();
                for (int i = 0; i < 16; i++)  // its frost on the floor under it
                {
                    float u0 = i / 16f, u1 = (i + 1) / 16f;
                    V2 d0 = V2.FromAngle(a0 + (a1 - a0) * u0), d1 = V2.FromAngle(a0 + (a1 - a0) * u1);
                    VQuad(c + d0 * r1, FlIce.WithAlpha(al * 0.22f * u0), c + d1 * r1, FlIce.WithAlpha(al * 0.22f * u1), c + d1 * (r1 * 0.72f), FlIce.WithAlpha(0f), c + d0 * (r1 * 0.72f), FlIce.WithAlpha(0f));
                }
                EfUp();
                return;
            }
            const int N = 30;
            for (int i = 0; i < N; i++)
            {
                float u0 = i / (float)N, u1 = (i + 1) / (float)N, b0 = Mathf.Lerp(a0, a1, u0), b1 = Mathf.Lerp(a0, a1, u1);
                float ri0 = Mathf.Lerp(r1 - 5f, r0, u0 * u0), ri1 = Mathf.Lerp(r1 - 5f, r0, u1 * u1);
                V2 d0 = V2.FromAngle(b0), d1 = V2.FromAngle(b1);
                Rgba co0 = FlIce.WithAlpha(al * 0.42f * u0 * u0), co1 = FlIce.WithAlpha(al * 0.42f * u1 * u1);
                Rgba ci0 = FlIce.WithAlpha(al * 0.12f * u0 * u0), ci1 = FlIce.WithAlpha(al * 0.12f * u1 * u1);
                VQuad(c + d0 * r1, co0, c + d1 * r1, co1, c + d1 * ri1, ci1, c + d0 * ri0, ci0);
            }
            float span = a1 - a0, s30 = a0 + span * 0.3f, s55 = a0 + span * 0.55f, s75 = a0 + span * 0.75f;
            Arc(c, r1, 2.6f, FlRim.WithAlpha(al * 0.95f), 26, s30, a1 - s30);
            Arc(c, r1 - 8f, 1.3f, FlIce.WithAlpha(al * 0.6f), 20, s55, a1 - s55);
            Arc(c, Mathf.Lerp(r0, r1, 0.55f), 1f, FlIce.WithAlpha(al * 0.35f), 14, s75, a1 - s75);
        }

        /// A cluster of crystals bursting up from the floor, seen from above.
        void FlSpike(V2 at, float h, float ang, float a, int seed)
        {
            if (h <= 0.5f || a <= 0.01f || EfIceSpike(at, h * 1.55f, ang, a, seed, FlDeep, FlMid))  // (3D: crystals standing on the floor, Views/Models/EffectsIce.cs)
                return;
            FlEllipse(at + new V2(3f, 4f), h * 0.6f, h * 0.32f, ang, new Rgba(0f, 0.03f, 0.06f, 0.35f * a));
            float s1 = 0.75f + (seed % 3) * 0.08f, s2 = -0.68f - (seed % 5) * 0.05f;
            FlCrystal(at, V2.FromAngle(ang + s1), -h * 0.11f, h * 0.6f, h * 0.144f + 1.5f, a);
            FlCrystal(at, V2.FromAngle(ang + s2), -h * 0.09f, h * 0.52f, h * 0.125f + 1.5f, a);
            FlCrystal(at, V2.FromAngle(ang), -h * 0.18f, h, h * 0.24f + 1.5f, a);
        }

        /// Rime on the floor: a pale patch with a few cracks (none under the Avalanche Slam).
        void FlRime(V2 c, float r, float a, float seed, bool cracks = true)
        {
            if (a <= 0.01f)
                return;
            EfDown();
            FanGradient(c, r, new Rgba(0.8f, 0.95f, 1f, 0.26f * a), new Rgba(0.47f, 0.78f, 0.94f, 0f), 16);
            float cs = Mathf.Min(r, 50f) * 0.28f;
            for (int i = 0; i < 6 && cracks; i++)
            {
                float an = seed + i * 1.05f;
                V2 p = c;
                for (int j = 0; j < 3; j++)
                {
                    float aa = an + Mathf.Sin(seed * 7f + i * 3f + j) * 0.5f;
                    V2 q = p + V2.FromAngle(aa) * cs;
                    Line(p, q, 1f, new Rgba(0.86f, 0.97f, 1f, 0.3f * a));
                    p = q;
                }
            }
            EfUp();
        }

        /// Shards flung from `at`: n of them, each leaving at its own angle and speed and slowing, spinning, fading.
        void FlShards(V2 at, float age, int n, float speed, float seed, float size, float dir = 0f, float spread = MathX.Tau)
        {
            if (age < 0f || fxReduced && n > 6)
                n = fxReduced ? Mathf.Min(n, 6) : n;
            if (age < 0f)
                return;
            for (int k = 0; k < n; k++)
            {
                float life = 0.35f + 0.5f * WcHash(seed + k * 1.7f);
                if (age > life)
                    continue;
                float a = dir + (WcHash(seed + k * 2.9f) - 0.5f) * spread, v = speed * (0.35f + 0.65f * WcHash(seed + k * 4.1f));
                float dist = v / 3.2f * (1f - Mathf.Exp(-3.2f * age)), f = 1f - age / life, s = size * (0.5f + 0.75f * WcHash(seed + k * 5.3f));
                V2 p = at + V2.FromAngle(a) * dist;
                if (pvMode == PvAir)  // (3D: thrown up, turning, and down again)
                {
                    EfShard(EfV(p, EfArcUp(age / life, 14f, 14f + 40f * WcHash(seed + k * 7.9f))), s * 1.1f, WcHash(seed + k) * MathX.Tau + age * 14f * (WcHash(seed + k * 6.1f) - 0.5f), FlMid.Mix(FlTip, 0.5f).WithAlpha(Mathf.Min(1f, f * 1.8f)));
                    continue;
                }
                FlDiamond(p, V2.FromAngle(WcHash(seed + k) * MathX.Tau + age * 12f * (WcHash(seed + k * 6.1f) - 0.5f)), s, s * 0.42f,
                    (age / life < 0.3f ? new Rgba(1f, 1f, 1f) : new Rgba(0.75f, 0.94f, 1f)).WithAlpha(f), f * 0.6f);
            }
        }

        void FlRune(V2 c, float r, float a, float rot)
        {
            if (a <= 0.01f)
                return;
            EfDown();
            Arc(c, r, 1.5f, FlIce.WithAlpha(a), 40);
            Arc(c, r * 0.8f, 1.5f, FlIce.WithAlpha(a), 36);
            for (int i = 0; i < 6; i++)
            {
                V2.Axes(rot + i * MathX.Tau / 6f, out V2 d, out V2 n);
                Line(c + d * (r * 0.15f), c + d * (r * 0.78f), 1.4f, FlIce.WithAlpha(a));
                V2 b1 = c + d * (r * 0.42f), b2 = c + d * (r * 0.6f);
                Line(b1, b1 + d * (r * 0.16f) + n * (r * 0.13f), 1.2f, FlIce.WithAlpha(a)); Line(b1, b1 + d * (r * 0.16f) - n * (r * 0.13f), 1.2f, FlIce.WithAlpha(a));
                Line(b2, b2 + d * (r * 0.1f) + n * (r * 0.08f), 1.2f, FlIce.WithAlpha(a)); Line(b2, b2 + d * (r * 0.1f) - n * (r * 0.08f), 1.2f, FlIce.WithAlpha(a));
                Circle(c + d * (r * 0.9f), 2.2f, FlRim.WithAlpha(a), 8);
            }
            EfUp();
            if (pvMode == PvAir)  // (3D: ice standing up at its points)
                for (int i = 0; i < 6; i++)
                    EfIceSpike(c + V2.FromAngle(rot + i * MathX.Tau / 6f) * (r * 0.9f), r * 0.26f * Mathf.Min(1f, a * 1.6f), rot + i * MathX.Tau / 6f, Mathf.Min(1f, a * 1.6f), i, FlDeep, FlMid);
        }

        // --- the effects ----------------------------------------------------------------------------------------

        /// One chain step from its effect's age.
        void DrawFrostStepFx(Effect fx)
        {
            int id = FlOwner(fx), step = FlStepOf(fx) % Game.FlSteps;
            float c = FlAge(fx), aim = fx.Pos2.X, s = fx.Radius;
            Player owner;
            game.Players.TryGetValue(id, out owner);
            // A parry broke this step: its ground marks stay, its sweep stops.
            bool broken = false;
            foreach (var o in FxOf(FxKind.FrostBreak))
                if (o.Kind == FxKind.FrostBreak && Mathf.RoundToInt(o.Pos2.Y) == id && o.T < fx.T)
                    broken = true;
            V2 body = owner != null && c < 0.5f ? owner.Disp : fx.Pos, g = fx.Pos, dir = V2.FromAngle(aim);
            float seed = fx.Pos.X * 0.37f + fx.Pos.Y * 0.71f + step;
            switch (step)
            {
                case 0:
                {
                    if (broken && c > 0.12f)
                        break;
                    float a = Mathf.Lerp(-1.45f, 1.4f, FlEio(FlSeg(c, 0f, 0.18f)));
                    FlFrostArc(body, 26f * s, FlArcOuter(0, s), aim - 1.45f, aim + a, 1f - FlSeg(c, 0.2f, 0.52f));
                    FlSweepShards(body, aim, -1.45f, 1.4f, c, 0.18f, s, seed, 1f);
                    break;
                }
                case 1:
                {
                    float a = Mathf.Lerp(1.42f, -1.55f, FlEio(FlSeg(c, 0f, 0.17f)));
                    if (c > 0.1f)
                        for (int i = 0; i < 9; i++)
                        {
                            float b = -1.35f + i * 0.33f, rr = (110f + 40f * WcHash(seed + i)) * s;
                            FlRime(g + V2.FromAngle(aim + b) * rr, (18f + 10f * WcHash(seed + i * 3f)) * s, Mathf.Clamp01((c - 0.1f) / 0.08f) * (1f - FlSeg(c, 1.6f, 2.4f)), seed + i);
                        }
                    if (broken && c > 0.12f)
                        break;
                    float fa = 1f - FlSeg(c, 0.2f, 0.54f);
                    FlFrostArc(body, 30f * s, FlArcOuter(1, s), aim + 1.42f, aim + a, fa);
                    FlFrostArc(body, 26f * s, FlArcOuter(1, s) * 0.82f, aim + 1.42f, aim + Mathf.Lerp(1.42f, a, 0.92f), fa * 0.6f);
                    FlSweepShards(body, aim, 1.42f, -1.55f, c, 0.17f, s, seed, -1f);
                    break;
                }
                case 2:
                {
                    if (!(broken && c < 0.1f))
                        DrawCrystalRow(g, dir, c - 0.09f, s, seed);
                    break;
                }
                default:
                {
                    if (broken && c < 0.25f)
                        break;
                    DrawShatterquake(id, g, c, seed);
                    break;
                }
            }
        }

        /// Crystal Row: a crack of frost runs out along the aim, ice bursting up beside it.
        void DrawCrystalRow(V2 o, V2 d, float c, float s, float seed)
        {
            if (c < 0f)
                return;
            float reach = Game.FlRowX1 * s, run = FlEo(c / 0.12f) * reach, from = Game.FlRowX0 * s, fade = 1f - FlSeg(c, 0.3f, 0.6f), w = Game.FlRowW * s;
            V2 n = d.Orthogonal();
            EfDown();
            VQuad(o + d * from - n * 6f, FlIce.WithAlpha(0.1f * fade), o + d * from + n * 6f, FlIce.WithAlpha(0.1f * fade), o + d * run + n * (w * 0.75f), FlRim.WithAlpha(0.45f * fade), o + d * run - n * (w * 0.75f), FlRim.WithAlpha(0.45f * fade));
            V2 was = o + d * from;
            for (int i = 1; i <= 11; i++)  // the crack
            {
                float x = from + (reach - from) * i / 11f;
                if (x > run)
                    break;
                V2 at = o + d * x + n * (9f * s * EfNoise((int)seed + i * 3));
                Line(was, at, 3.2f, Rgba.White.WithAlpha(0.85f * fade));
                was = at;
            }
            EfUp();
            float jet = 1f - FlSeg(c, 0.1f, 0.24f);
            if (jet > 0f && Ef3D)  // the frost jet off the point
            {
                EfCrystal(EfV(o + d * 60f, 12f), EfV(o + d * run, 16f), 11f * jet, FlDeep.Mix(FlMid, 0.5f).WithAlpha(jet), FlMid.Mix(FlTip, 0.4f).WithAlpha(jet), 0.75f, 0.25f);
                for (int i = 0; i < 2; i++)
                    WfHoop(EfV(o + d * (run * (0.55f + 0.25f * i)), 16f), new Vector3(d.X, d.Y, 0f), 14f + 90f * c, 3f * jet, FlRim.WithAlpha(0.9f * jet));
            }
            for (int i = 0; i < 14; i++)
            {
                float x = 0.22f + 0.055f * i, k = TombBack(FlSeg(c, x * 0.12f, x * 0.12f + 0.1f)) * (1f - FlSeg(c, 0.34f + 0.01f * i, 0.46f + 0.01f * i));
                float side = i % 2 == 0 ? 1f : -1f;
                if (k > 0f)
                    FlSpike(o + d * (reach * x) + n * (side * w * (0.45f + 0.35f * WcHash(seed + i))), (9f + 12f * x) * s * k, d.Angle + side * 0.8f, 1f, i);
            }
            for (int i = 0; i < 5; i++)
                FlShards(o + d * (reach * (0.3f + 0.16f * i)), c - 0.03f * i, 4, 190f, seed + i * 11f, 4f, d.Angle, 2.4f);
        }

        /// Shatterquake, `c` into it: the rune and the lines waking the crystals, then the ring running out (the bursts are their own effects).
        void DrawShatterquake(int id, V2 o, float c, float seed)
        {
            float wake = FlEo(FlSeg(c, 0.02f, 0.22f)), gone = 1f - FlSeg(c, 0.3f, 0.62f), run = Mathf.Max(0f, c - 0.25f) * Game.FlQuakeSpeed, a = 1f - run / 460f;
            FlRune(o, 52f * wake, wake * gone * 0.9f, c * 1.2f);
            EfDown();
            foreach (var z in game.Zones.Values)
                if (z.Kind == ZoneKind.FrostCrystal && z.Owner == id)
                {
                    V2 to = z.Pos - o;
                    Line(o + to * Mathf.Clamp01(run / Mathf.Max(1f, to.Length)), o + to * wake, 2.4f, FlRim.WithAlpha(0.6f * wake));
                }
            if (run > 0f && a > 0f)
            {
                FanGradient(o, run, FlIce.WithAlpha(0f), FlRim.WithAlpha(0.22f * a), 48);
                Arc(o, run, 5f * a + 1f, Rgba.White.WithAlpha(a), 64);
                Arc(o, run * 0.82f, 2f, FlIce.WithAlpha(0.7f * a), 56);
            }
            EfUp();
            if (run > 0f && a > 0f)
                EfWave(o, run, 34f * a + 6f, FlRim.WithAlpha(0.85f * a), 56);
            FlShards(o, c - 0.25f, 18, 300f, seed + 5f, 5f);
        }

        /// The crystals planted (ZoneKind.FrostCrystal): breaking out of the floor, standing, trembling and lit as the quake is wound up,
        /// sinking back when their time is up. From DrawArenaOver.
        void DrawFrostGarden(float t)
        {
            foreach (var z in game.Zones.Values)
            {
                if (z.Kind != ZoneKind.FrostCrystal)
                    continue;
                float age = z.Duration - z.T, up = TombBack(FlSeg(age, 0f, 0.17f)) * FlEo(z.T / 0.35f), size = z.Radius / Game.FlBurstR, lit = 0f;
                var src = FlNewest(z.Owner);
                if (src != null && src.Kind == FxKind.FrostStep && FlStepOf(src) == 3 && FlAge(src) < 0.75f)
                    lit = FlSeg(FlAge(src), 0.02f, 0.22f);
                int seed = z.Id % 97;
                float ang = z.Pos.X * 0.13f + z.Pos.Y * 0.07f, shake = 1f + 0.1f * lit * Mathf.Sin(t * 62f + seed);
                EfBegin(z.Pos);
                FlRime(z.Pos, 34f * size, Mathf.Clamp01(age / 0.1f) * Mathf.Clamp01(z.T / 0.35f), seed);
                FlSpike(z.Pos, (27f + 6f * (seed % 3)) * size * up * shake, ang, 1f, seed);
                if (age < 0.7f)
                    FlShards(z.Pos, age, 5, 130f, seed * 3f, 3.6f);
                EfEnd();
                if (lit > 0f && Ef3D)
                    EfPuff(z.Pos, 20f, 24f * size, FlRim.WithAlpha(0.5f * lit));
            }
        }

        static float FlArcOuter(int step, float s) => (step == 0 ? Game.FlArcR : Game.FlBackR) * s;

        /// Glittering shards shed tangentially off the lance's tip as it sweeps.
        void FlSweepShards(V2 c, float aim, float a0, float a1, float age, float sweepT, float s, float seed, float sense)
        {
            for (int k = 0; k < 16; k++)
            {
                float born = WcHash(seed + k * 1.3f) * sweepT, tau = age - born;
                if (tau < 0f || tau > 0.6f)
                    continue;
                float a = aim + Mathf.Lerp(a0, a1, FlEio(born / sweepT)), r = (100f + 75f * WcHash(seed + k * 2.2f)) * s;
                FlShards(c + V2.FromAngle(a) * r, tau, 1, 170f, seed + k * 7.7f, 3f, a + sense * MathX.Pi / 2f, 0.9f);
            }
        }

        /// A freeze (Radius 0) or a shatter (1) on an enemy, Winterfall landing (2) and bursting (3), the quake's stamp (4), a crystal bursting (5).
        void DrawFrostBurstFx(Effect fx)
        {
            int kind = Mathf.RoundToInt(fx.Radius);
            float c = fx.T, seed = fx.Pos.X * 0.53f + fx.Pos.Y * 0.29f;
            if (kind == 0)
            {
                FlRime(fx.Pos, 32f, Mathf.Clamp01(c / 0.08f) * (1f - FlSeg(c, 1.6f, 2.4f)), seed);
                float k = FlSeg(c, 0f, 0.3f);
                if (k < 1f)
                    Arc(fx.Pos, 14f + k * 24f, 2f, FlRim.WithAlpha(1f - k), 28);
                FlShards(fx.Pos, c, 10, 140f, seed, 3f);
            }
            else if (kind == 2 || kind == 3)
                DrawWinterfallBlast(fx.Pos, fx.Pos2.X, c, kind == 3, seed);  // WinterfallLook.cs
            else if (kind == 4)
                FlBloom(fx.Pos, 54f, c, seed, 8);
            else if (kind == 5)
                FlBloom(fx.Pos, fx.Pos2.X, c, seed, 16);
            else if (kind == 1)
            {
                FlRime(fx.Pos, 40f, Mathf.Clamp01(c / 0.05f) * (1f - FlSeg(c, 0.5f, 0.9f)), seed);
                float k = FlSeg(c, 0f, 0.4f);
                if (k < 1f)
                {
                    Arc(fx.Pos, 14f + k * 60f, 3f, new Rgba(1f, 1f, 1f, 1f - k), 32);
                    Arc(fx.Pos, 10f + k * 40f, 1.5f, FlIce.WithAlpha((1f - k) * 0.7f), 28);
                }
                FlShards(fx.Pos, c, 26, 380f, seed, 6f);
                if (fx.Color.R > fx.Color.B)
                    ElStones(fx.Pos, c, seed);  // a brittle one (Brittle.cs): its stone crust too
            }
        }

        /// A parry breaking the lance: shards burst off along where it was.
        void DrawFrostBreakFx(Effect fx)
        {
            float aim = fx.Pos2.X, seed = fx.Pos.X * 0.41f + fx.Pos.Y * 0.67f;
            Player owner;
            V2 o = game.Players.TryGetValue(Mathf.RoundToInt(fx.Pos2.Y), out owner) ? owner.Disp : fx.Pos;
            for (int i = 0; i < 9; i++)
                FlShards(o + V2.FromAngle(aim) * (20f + i * 12f), fx.T, 2, 170f, seed + i * 5f, 3.5f);
            float k = FlSeg(fx.T, 0f, 0.3f);
            if (k < 1f)
                Arc(o + V2.FromAngle(aim) * 60f, 10f + k * 30f, 2f, FlRim.WithAlpha(1f - k), 24);
        }

        /// Ice bursting on the floor, `c` s ago: a flash, two rings standing up, long splinters bursting outward, shards.
        void FlBloom(V2 at, float R, float c, float seed, int shards)
        {
            if (c < 0f)
                return;
            float k = FlSeg(c, 0f, 0.34f), e = FlEo(k), f = 1f - FlSeg(c, 0f, 0.8f), w = 1f - k;
            EfDown();
            FanGradient(at, R, new Rgba(0.85f, 0.97f, 1f, 0.5f * f), new Rgba(0.5f, 0.8f, 1f, 0.05f * f), 32);
            if (w > 0f)
                Arc(at, R * e, 4f * w + 1f, FlRim.WithAlpha(w), 48);
            EfUp();
            if (w > 0f && Ef3D)
            {
                EfWave(at, R * e, 34f * w + 6f, FlRim.WithAlpha(0.8f * w), 44);
                EfWave(at, R * 0.6f * e, 52f * w, FlIce.WithAlpha(0.55f * w), 36);
                for (int i = 0; i < 7; i++)
                {
                    V2 d = V2.FromAngle(i * MathX.Tau / 7f + WcHash(seed + i) * 0.7f);
                    float rise = 0.5f + 0.7f * WcHash(seed + i * 3f), r0 = R * 0.75f * e, len = 24f * w + 4f;
                    EfCrystal(EfV(at + d * (r0 * 0.7f), 8f + r0 * rise * 0.7f), EfV(at + d * (r0 * 0.7f + len), 8f + (r0 * 0.7f + len) * rise), 5f * w, FlMid.WithAlpha(w), FlTip.WithAlpha(w), 0.4f, 0.2f);
                }
            }
            FlShards(at, c, shards, R * 3.4f, seed * 3f, 5.5f);
            if (c < 0.15f && Ef3D)
                EfPuff(at, 18f, R * 0.4f * (0.6f + c * 4f), new Rgba(0.95f, 1f, 1f, 0.85f * (1f - c / 0.15f)));
        }

        /// Chill pips under an enemy (not when it's frozen: the ice block says that).
        void DrawFrostChill(Enemy e, V2 pos, float r)
        {
            if (e.FrostChill == 0 || e.Frozen)
                return;
            Circle(pos, r, FlIce.WithAlpha(0.14f * e.FrostChill), 18);
            for (int i = 0; i < Game.FlFreezeAt; i++)
                FlDiamond(pos + new V2(-10f + i * 10f, r + 9f), new V2(1f, 0f), 4f, 3f,
                    i < e.FrostChill ? FlIce : new Rgba(0.16f, 0.27f, 0.35f, 0.9f), 1f);
        }

        /// The chain's progress under the player (lit to the step just played while the chain is live), and the Rime Counter.
        void DrawFlPips(Player p, float t)
        {
            Effect last = null;
            foreach (var fx in FxOf(FxKind.FrostStep))
                if (fx.Kind == FxKind.FrostStep && FlOwner(fx) == p.Id && (last == null || fx.T < last.T))
                    last = fx;
            int lit = last != null && last.T < Game.FlGap[FlStepOf(last) % Game.FlSteps] + Game.FlComboReset ? FlStepOf(last) % Game.FlSteps + 1 : 0;
            if (lit >= Game.FlSteps && last.T > Game.FlDur[Game.FlSteps - 1])
                lit = 0;
            if (lit > 0 || p.FlRime)
                for (int i = 0; i < Game.FlSteps; i++)
                {
                    V2 at = p.Disp + new V2((i - (Game.FlSteps - 1) / 2f) * 11f, p.Def.BodyR + 16f);
                    Rgba col = i < lit ? (i == Game.FlSteps - 1 ? FlGold : FlIce) : new Rgba(0.12f, 0.22f, 0.29f, 0.9f);
                    if (Ef3D)
                        IndGem(at, i < lit ? 4.4f : 3.6f, i < lit ? col : FlIce.WithAlpha(0.17f), 10f);  // (a stone: Views/Models/Indicators.cs)
                    else
                        FlDiamond(at, new V2(1f, 0f), 4.4f, 3.4f, col, 1f);
                }
            if (p.FlRime && Ef3D)
                IndRing(p.Disp, p.Def.BodyR + 6f + Mathf.Sin(t * 12f), 2f, default(Rgba), 2f, FlGold.WithAlpha(0.6f + 0.3f * Mathf.Sin(t * 12f)), 1f, 32);
            else if (p.FlRime)
                Arc(p.Disp, p.Def.BodyR + 6f + Mathf.Sin(t * 12f), 2f, FlGold.WithAlpha(0.6f + 0.3f * Mathf.Sin(t * 12f)), 32);
        }

        /// The additive glow: the lance's head, the sweeps' tips, the stab's and the stamp's flashes, freezes, bursts, Winterfall.
        void DrawFrostLanceGlow()
        {
            float t = Time.time;
            foreach (var p in game.Players.Values)
                if (p.Weapon.Id == WeaponId.FrostLance && !p.Downed && !LaunchHides(p))
                {
                    var m = FlPoseOf(p, t);
                    V2 d = V2.FromAngle(m.A), o = p.Disp + d.Orthogonal() * FlSide;
                    GlowDisc(o + d * (m.Bx + FlLen * m.Len - 9f + m.Ext), 26f + m.Ext * 0.3f, FlIce, 0.3f * m.Glow);
                    if (p.FlRime)
                        GlowDisc(p.Disp, 44f, FlGold, 0.35f + 0.15f * Mathf.Sin(t * 12f));
                }
            foreach (var fx in game.Effects)
            {
                if (fx.Kind == FxKind.FrostStep)
                {
                    int step = FlStepOf(fx) % Game.FlSteps;
                    float c = FlAge(fx), s = fx.Radius;
                    V2 dir = V2.FromAngle(fx.Pos2.X);
                    if (step == 2 && c > 0.09f && c < 0.4f)
                        GlowDisc(fx.Pos + dir * (Game.FlRowX1 * 0.55f * s), 110f * s, FlIce, 0.4f * (1f - FlSeg(c, 0.09f, 0.4f)));
                    else if (step == 3 && c > 0.02f && c < 0.6f)
                        GlowDisc(fx.Pos, 80f, FlRim, 0.6f * FlSeg(c, 0.02f, 0.24f) * (1f - FlSeg(c, 0.25f, 0.6f)));
                }
                else if (fx.Kind == FxKind.FrostBurst)
                {
                    int kind = Mathf.RoundToInt(fx.Radius);
                    if (kind == 1 && fx.T < 0.4f)
                        GlowDisc(fx.Pos, 48f, FlRim, 0.7f * (1f - fx.T / 0.4f));
                    else if (kind == 0 && fx.T < 0.4f)
                        GlowDisc(fx.Pos, 34f, FlIce, 0.6f * (1f - fx.T / 0.4f));
                    else if ((kind == 2 || kind == 3) && fx.T < 0.5f)
                        GlowDisc(fx.Pos, fx.Pos2.X * 1.9f, FlRim, 0.7f * (1f - fx.T / 0.5f));
                    else if (kind == 5 && fx.T < 0.3f)
                        GlowDisc(fx.Pos, fx.Pos2.X * 1.1f, FlRim, 0.6f * (1f - fx.T / 0.3f));
                }
            }
            DrawWinterfallGlow();  // WinterfallLook.cs
        }
    }
}
