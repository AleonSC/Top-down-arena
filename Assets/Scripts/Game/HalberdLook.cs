using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Knight's Halberd, held and swung, and Ground Rend's crack (Docs/HalberdRework.md; the rules: Core/Halberd.cs). Drawing only.
    ///   - With Visual effects on the halberd is drawn in both hands (DrawHalberdIdle, from the player loop: the model leaves its stick out). On a figure
    ///     it's laid flat ahead and the stance's clips do the rest (Views/Models/HalberdMoves.cs: the body, the wake, the floor and the hits); otherwise the
    ///     same poses (HalberdMotion) seen from above, with a short trail.
    ///   - Off, a move is a plain arc or bar (DrawHalberdStepFx).
    ///   - Ground Rend: each segment (FxKind.HalberdRend) glows hotter until its delay, then rock shards burst up along it with debris, dust and a flash, and the
    ///     scar fades.
    public partial class ArenaApp
    {
        static readonly Rgba HalberdSteelHi = new Rgba(0.82f, 0.85f, 0.9f), HalberdSteelLo = new Rgba(0.43f, 0.48f, 0.57f), HalberdEdge = new Rgba(1f, 0.81f, 0.59f),
            HalberdOrange = new Rgba(1f, 0.67f, 0.36f), HalberdHot = new Rgba(1f, 0.93f, 0.78f), HalberdWood = new Rgba(0.18f, 0.14f, 0.09f),
            HalberdLeather = new Rgba(0.36f, 0.25f, 0.16f), HalberdBrass = new Rgba(0.72f, 0.59f, 0.35f), HalberdDust = new Rgba(0.69f, 0.59f, 0.47f);

        // The axe blade's outline in the head's own frame (u out along the pole, v across it, in px): sampled once.
        static readonly float[] BladeU = BladeOutline(true), BladeV = BladeOutline(false);
        static float[] BladeOutline(bool u)
        {
            var pts = new List<float>();
            for (int i = 0; i <= 6; i++)  // the edge's belly: a curve from the spike's root out to the point
            {
                float t = i / 6f, m = 1f - t;
                pts.Add(u ? m * m * m * -13f + 3f * m * m * t * -13f + 3f * m * t * t * -20f + t * t * t * -31f
                          : m * m * m * 3f + 3f * m * m * t * 15f + 3f * m * t * t * 26f + t * t * t * 27.5f);
            }
            for (int i = 1; i <= 5; i++)  // back along the beard to the socket
            {
                float t = i / 5f, m = 1f - t;
                pts.Add(u ? m * m * -31f + 2f * m * t * -52f + t * t * -59f : m * m * 27.5f + 2f * m * t * 25f + t * t * 10f);
            }
            pts.Add(u ? -57f : 3f);
            return pts.ToArray();
        }

        // the head's frame while one is drawn: HP(u, v) is a point on it (the roll squeezes v: edge-on halfway through a turn)
        V2 hTip, hDir, hSide;
        float hSc, hCr;
        V2 HP(float u, float v) => hTip + hDir * (u * hSc) + hSide * (v * hSc * hCr);

        static int HbMoveOf(Effect fx) => Mathf.RoundToInt(fx.Radius) % 100;
        static int HbOwnerOf(Effect fx) => Mathf.RoundToInt(fx.Radius) / 100;

        /// How far into its own line a move is (s: HalberdMotion's times, at any fire rate), and past its end on real time.
        static float HbShown(Effect fx, HalberdMotion.Move m) => StepShown(fx, m.Len, Game.HbFxTail);

        static float StepShown(Effect fx, float len, float tail)
        {
            float dur = Mathf.Max(0.05f, fx.Dur - tail);
            return fx.T < dur ? fx.T / dur * len : len + fx.T - dur;
        }

        /// `p`'s newest move of a kind (HalberdStep, RapierStep: Radius = id * 100 + the move), null none.
        Effect StepNewest(Player p, FxKind kind)
        {
            Effect best = null;
            foreach (var fx in FxOf(kind))
                if (fx.Kind == kind && fx.T < fx.Dur && HbOwnerOf(fx) == p.Id && (best == null || fx.T <= best.T))
                    best = fx;
            return best;
        }

        /// The move `p` is in (or has just been in), its newest; null: none, or the parry or a plain change of stance took it back.
        Effect HbPlaying(Player p, out HalberdMotion.Move move)
        {
            var best = StepNewest(p, FxKind.HalberdStep);
            move = best == null ? null : HalberdMotion.Of(HbMoveOf(best));
            if (move == null || p.Parrying || move.To != p.HbStance && best.T > 0.12f)  // (a guest may see the move before the stance, or after)
                return null;
            return best;
        }

        struct HbPose { public float A, Out, Roll, Lift; }

        /// The halberd from above, `s` into a move (or at rest): its bearing off the aim, how far out its head is (px at the base reach), its roll and height.
        static HbPose HbPoseAt(HalberdMotion.Move m, float s, int stance)
        {
            var rest = HalberdMotion.Rest[stance];
            var o = new HbPose { A = rest.Bearing(0f), Out = rest.Out(0f), Roll = rest.At('E', 0, 0f, 0f), Lift = 0.5f };
            if (m == null)
                return o;
            float back = Mathf.Clamp01((s - m.Len) / 0.3f);
            back = back * back * (3f - 2f * back);
            float roll = m.At('E', 0, s, o.Roll), up = Mathf.Clamp01(m.At('b', 1, s, 0f) / 90f + 0.3f);
            o.A = m.Bearing(s) + MathX.WrapPi(o.A - m.Bearing(s)) * back;
            o.Out = Mathf.Lerp(m.Out(s), o.Out, back); o.Lift = Mathf.Lerp(up, o.Lift, back);
            o.Roll = Mathf.Lerp(roll, o.Roll + 360f * Mathf.Round((roll - o.Roll) / 360f), back);
            return o;
        }

        /// The Halberd in its hands, at the ready or swung: drawn over the body, in place of the model's own stick.
        void DrawHalberdIdle(Player p, float t)
        {
            if (p.Weapon.Id != WeaponId.Halberd || !fxOn)
                return;
            float far = game.HalberdFar(p), reach = HalberdMotion.BaseReach * far;
            if (KmOn(p) && WpPose(p.Disp, 1f, "HalberdHead", p))  // flat ahead, both hands on it: the clip has the rest (HalberdMoves.cs)
            {
                V2 dir = V2.FromAngle(p.Aim), tip = p.Disp + dir * reach;
                float pole = HalberdMotion.Pole * far;
                WpAdd("HalberdHead", tip, dir);
                WpAdd("HalberdShaft", tip - dir * pole, dir, 1f, (pole - 24f) / 166f);
                WpArms(p.Disp + dir * 15f, p.Disp + dir * 41f, dir);
                WpDone();
                return;
            }
            var fx = HbPlaying(p, out var m);
            float s = fx == null ? 0f : HbShown(fx, m), aim = p.Aim;
            if (fx == null)
                m = null;
            if (m != null && m.Cuts.Length > 0)  // a short trail behind the head while it cuts
            {
                const int n = 12;
                var was = HbPoseAt(m, s, p.HbStance);
                for (int i = 1; i <= n; i++)
                {
                    float at = s - 0.1f * i / n;
                    var q = HbPoseAt(m, at, p.HbStance);
                    bool cutting = false;
                    foreach (var c in m.Cuts)
                        cutting |= at >= c.From && at <= c.To;
                    if (cutting)
                    {
                        V2 a = V2.FromAngle(aim + was.A), b = V2.FromAngle(aim + q.A), o = p.Disp;
                        float k = Sq(1f - (i - 1f) / n), ra = was.Out * far, rb = q.Out * far;
                        VTri(o + a * ra, HalberdOrange.WithAlpha(0.34f * k), o + b * rb, HalberdOrange.WithAlpha(0.3f * k), o + b * (rb - 60f), HalberdOrange.WithAlpha(0f));
                        VTri(o + a * ra, HalberdOrange.WithAlpha(0.34f * k), o + b * (rb - 60f), HalberdOrange.WithAlpha(0f), o + a * (ra - 60f), HalberdOrange.WithAlpha(0f));
                        Line(o + a * ra, o + b * rb, 2.4f, new Rgba(1f, 0.94f, 0.86f, 0.85f * k));
                    }
                    was = q;
                }
            }
            DrawHalberd(p.Disp, aim, HbPoseAt(m, s, p.HbStance), far, p.Def.Color, 1f);
        }

        /// A move with Visual effects off: a plain arc for a cut, a bar for a strike. On, its player's halberd is the look.
        void DrawHalberdStepFx(Effect fx, bool light)
        {
            var m = HalberdMotion.Of(HbMoveOf(fx));
            if (fxOn || light || m == null)
                return;
            game.Players.TryGetValue(HbOwnerOf(fx), out var owner);
            V2 o = owner != null ? owner.Disp : fx.Pos;
            float s = HbShown(fx, m), aim = (fx.Pos2 - fx.Pos).Angle, far = (fx.Pos2 - fx.Pos).Length / HalberdMotion.BaseReach;
            foreach (var c in m.Cuts)
            {
                float f = (s - c.To) / 0.15f;
                if (s < c.From || f >= 1f)
                    continue;
                float a = m.Bearing(c.From), b = m.Bearing(Mathf.Min(s, c.To)), al = 1f - Mathf.Clamp01(f), from = aim + Mathf.Max(Mathf.Min(a, b), b > a ? b - MathX.Tau : Mathf.Min(a, b)), turn = Mathf.Min(MathX.Tau, Mathf.Abs(b - a)), r = c.Reach * far;
                Arc(o, r * 0.78f, r * 0.4f, Game.HbGlow.WithAlpha(0.28f * al), 24, from, turn);
                Arc(o, r, 3f, Rgba.White.WithAlpha(0.9f * al), 24, from, turn);
            }
            float at = m.Strike != null ? m.Strike.At : HalberdMotion.RendBlowAt, k = (s - at) / 0.18f;
            if (m.Strike == null && m.Id != HbMove.GroundRend || k < 0f || k >= 1f)
                return;
            V2 tip = o + V2.FromAngle(aim) * ((m.Strike != null ? m.Strike.Reach : Game.RendBlowReach) * far);
            Line(o, tip, 2f * (m.Strike != null ? m.Strike.Half : Game.RendBlowHalfW) * (1f - k), Game.HbGlow.WithAlpha(0.3f * (1f - k)));
            Line(o, tip, 2.5f, Rgba.White.WithAlpha(0.9f * (1f - k)));
        }

        /// A short fissure branching off the crack between a and b.
        void RendFissure(V2 a, V2 b, uint r, float heat)
        {
            V2 d = (b - a).Normalized();
            float side = Rand01(ref r) < 0.5f ? -1f : 1f, l = 8f + 10f * Rand01(ref r);
            V2 from = a + (b - a) * (0.3f + 0.4f * Rand01(ref r)), to = from + V2.FromAngle(d.Angle + side * (0.7f + 0.5f * Rand01(ref r))) * l;
            Line(from, to, 3f, new Rgba(0.07f, 0.05f, 0.04f, 0.7f));
            Line(from, to, 1.2f, HalberdOrange.WithAlpha(0.6f * heat));
        }

        /// One segment of a Ground Rend erupting (FxKind.HalberdRend: Pos to Pos2, Radius the owner plus the segment's delay):
        /// the crack glowing hotter until its delay, then rock shards bursting up along it with debris, dust and a flash
        /// (`light`: the glow pass), then the scar fading. With Visual effects off, a line that flashes white as it erupts.
        void DrawHalberdRendFx(Effect fx, bool light)
        {
            float delay = fx.Radius - Mathf.Floor(fx.Radius + 0.0001f), c = fx.T, q = c - delay;
            if (c >= fx.Dur)
                return;
            V2 a = fx.Pos, b = fx.Pos2, d = (b - a).Normalized(), n = new V2(-d.Y, d.X);
            float len = a.DistanceTo(b), scar = q <= Game.RendBurst ? 1f : 1f - (q - Game.RendBurst) / Game.RendScar;
            if (!fxOn)
            {
                if (light)
                    return;
                Line(a, b, 2f, (q < 0f ? Game.HbSpark : q < 0.15f ? Rgba.White : Game.HbSpark).WithAlpha(0.8f * Mathf.Clamp01(scar)));
                return;
            }
            uint r = (uint)(a.X * 13f + a.Y * 7f + b.X * 3f);
            float heat = q < 0f ? Mathf.Clamp01(c / Mathf.Max(0.05f, delay)) : Mathf.Max(0f, 1f - q / 0.3f);
            if (light)
            {
                if (q < 0f)
                    Line(a, b, 6f + 8f * heat, HalberdOrange.WithAlpha(0.12f + 0.22f * heat));
                else if (q < 0.16f)
                {
                    float u = q / 0.16f;
                    Line(a, b, 2f * Game.RendHalfW * (1f - 0.4f * u), HalberdOrange.WithAlpha(0.4f * (1f - u)));
                    GlowDisc(a + d * (len * 0.5f), 26f, HalberdHot, 0.6f * (1f - u));
                }
                return;
            }
            // the crack: jagged in the middle, its ends exact so the segments join
            V2 mid1 = a + d * (len * 0.33f) + n * ((Rand01(ref r) - 0.5f) * 7f), mid2 = a + d * (len * 0.66f) + n * ((Rand01(ref r) - 0.5f) * 7f);
            float w = q < 0f ? 5f : 5f + 3f * Mathf.Clamp01(q / 0.1f);
            Rgba glow = HalberdOrange.WithAlpha(Mathf.Clamp01(q < 0f ? 0.1f + 0.15f * heat : 0.25f * scar * scar));
            Line(a, mid1, 12f, glow); Line(mid1, mid2, 12f, glow); Line(mid2, b, 12f, glow);
            Rgba dark = new Rgba(0.07f, 0.05f, 0.04f, 0.8f * scar);
            Line(a, mid1, w, dark); Line(mid1, mid2, w, dark); Line(mid2, b, w, dark);
            Rgba ember = (q < 0f && heat > 0.8f ? HalberdHot : HalberdOrange).WithAlpha(Mathf.Clamp01(q < 0f ? 0.45f + 0.55f * heat : 0.9f * scar * scar));
            Line(a, mid1, 2.2f, ember); Line(mid1, mid2, 2.2f, ember); Line(mid2, b, 2.2f, ember);
            if (((int)(a.X * 0.37f + a.Y * 0.53f) & 3) == 0)
                RendFissure(a, b, r, Mathf.Clamp01(q < 0f ? heat : scar));
            if (q < 0f)
                return;
            if (q < Game.RendBurst)
            {
                float u = q / Game.RendBurst;
                for (int i = 0; i < 2; i++)  // rock shards jutting up out of the crack, then sinking back
                {
                    float at = (0.25f + 0.5f * Rand01(ref r)) * len, side = i == 0 ? 1f : -1f, hgt = (16f + 14f * Rand01(ref r)) * (q < 0.06f ? q / 0.06f : 1f - Mathf.Pow(Mathf.Clamp01((q - 0.2f) / 0.3f), 2f));
                    float bw = 6f + 4f * Rand01(ref r), lean = (Rand01(ref r) - 0.5f) * 10f;
                    V2 baseP = a + d * at, l0 = baseP - d * bw, r0 = baseP + d * bw, top = baseP + n * (side * hgt) + d * lean;
                    if (hgt <= 0.5f)
                        continue;
                    if (EfCrystal(EfV(baseP, -2f), EfV(baseP + n * (side * hgt * 0.35f) + d * lean, hgt * 1.5f), bw * 0.7f, new Rgba(0.3f, 0.25f, 0.2f), new Rgba(0.55f, 0.48f, 0.4f), 0.35f, 1f, 0.6f))
                        continue;
                    VTri(l0, new Rgba(0.42f, 0.36f, 0.3f), top, new Rgba(0.62f, 0.55f, 0.47f), baseP, new Rgba(0.5f, 0.43f, 0.36f));
                    VTri(baseP, new Rgba(0.3f, 0.25f, 0.2f), top, new Rgba(0.45f, 0.39f, 0.32f), r0, new Rgba(0.26f, 0.21f, 0.17f));
                    Line(baseP, top, 1.2f, HalberdOrange.WithAlpha(0.6f * (1f - u)));
                }
                for (int i = 0; i < 5; i++)  // debris thrown out to the sides, falling back
                {
                    float at = Rand01(ref r) * len, side = Rand01(ref r) < 0.5f ? -1f : 1f, sp = 60f + 120f * Rand01(ref r), up = 90f + 80f * Rand01(ref r);
                    float high = up * q - 420f * q * q;
                    V2 pos = a + d * at + n * (side * sp * q) + new V2(0f, Ef3D ? 0f : -high);
                    if (Ef3D)
                        EfUp(Mathf.Max(1f, 3f + high * 1.4f));
                    Circle(pos, 1.6f + 1.6f * Rand01(ref r), new Rgba(0.35f, 0.29f, 0.24f, 1f - u), 6);
                }
                if (Ef3D)
                    EfUp(9f);
                for (int i = 0; i < 2; i++)  // dust rolling out either side
                {
                    float at = Rand01(ref r) * len, side = i == 0 ? 1f : -1f;
                    Circle(a + d * at + n * (side * (8f + 50f * u)), 5f + 14f * u, HalberdDust.WithAlpha(0.3f * (1f - u) * (1f - u)), 10);
                }
            }
        }

        /// The Halberd itself at a pose, from above: its shadow on the floor, arms and gloves, the pole and its axe head.
        void DrawHalberd(V2 o, float aim, HbPose m, float far, Rgba armCol, float alpha)
        {
            float a = aim + m.A, tw = 0.3f * MathX.WrapPi(m.A), tipR = m.Out * far, sc = 1f + 0.2f * m.Lift, pole = Mathf.Max(60f, HalberdMotion.Pole * far * Mathf.Clamp(m.Out / 150f, 0.5f, 1f));
            V2 dir = V2.FromAngle(a), side = new V2(-dir.Y, dir.X);
            for (int pass = 0; pass < 2; pass++)  // 0: its shadow on the floor, 1: the weapon
            {
                bool sh = pass == 0;
                V2 off = sh ? new V2(5f * m.Lift + 2f, 7f * m.Lift + 3f) : new V2(0f, 0f);
                hTip = o + dir * tipR + off; hDir = dir; hSide = side; hSc = sc; hCr = Mathf.Cos(m.Roll * Mathf.Deg2Rad);
                V2 but = hTip - dir * pole;
                Rgba shc = new Rgba(0f, 0f, 0f, 0.26f * alpha);
                if (!sh)
                    DrawHalberdArms(o, aim, a, tw, armCol, alpha);
                Line(but, hTip - dir * 24f, 6.2f * sc, sh ? shc : HalberdWood.WithAlpha(alpha));
                if (sh)
                    Circle(but, 4.4f * sc, shc, 10);
                else
                {
                    Line(but, hTip - dir * 24f, 3.6f * sc, MeleeHandle.WithAlpha(alpha));
                    for (int g = 0; g < 2; g++)  // the grips, where the hands are
                    {
                        float gd = g == 0 ? 16f : 40f;
                        Line(o + dir * (gd - 10f), o + dir * (gd + 10f), 7.4f * sc, new Rgba(0.14f, 0.09f, 0.06f, alpha));
                        Line(o + dir * (gd - 10f), o + dir * (gd + 10f), 4.8f * sc, HalberdLeather.WithAlpha(alpha));
                    }
                    Circle(but, 4.4f * sc, new Rgba(0.1f, 0.13f, 0.17f, alpha), 10);
                    Circle(but, 3.4f * sc, new Rgba(0.6f, 0.65f, 0.72f, alpha), 10);
                }
                DrawHalberdHead(sh, alpha, shc);
            }
            DrawHalberdHands(o, dir, alpha);
        }

        void DrawHalberdHead(bool sh, float alpha, Rgba shc)
        {
            Rgba hi = HalberdSteelHi.WithAlpha(alpha), lo = HalberdSteelLo.WithAlpha(alpha), outl = new Rgba(0.03f, 0.05f, 0.07f, 0.85f * alpha);
            if (sh)
            {
                hi = lo = outl = shc;
            }
            // langets up the shaft, the spike, the fluke on the far side
            SetColor(sh ? shc : new Rgba(0.49f, 0.53f, 0.6f, alpha));
            Quad(HP(-62f, -1.8f), HP(-14f, -1.8f), HP(-14f, 1.8f), HP(-62f, 1.8f));
            SetColor(lo);
            Tri(HP(-27f, -2.5f), HP(-41f, -18f), HP(-51f, -3f));
            SetColor(hi);
            Tri(HP(1.5f, 0f), HP(-17f, -4f), HP(-17f, 4f));
            // the axe blade: a dark rim, the steel, a lighter middle
            float cu = -35f, cv = 9f;
            V2 c0 = HP(cu, cv);
            if (!sh)
                for (int i = 0; i < BladeU.Length; i++)
                {
                    int j = (i + 1) % BladeU.Length;
                    SetColor(outl);
                    Tri(c0, HP(cu + (BladeU[i] - cu) * 1.07f, cv + (BladeV[i] - cv) * 1.07f), HP(cu + (BladeU[j] - cu) * 1.07f, cv + (BladeV[j] - cv) * 1.07f));
                }
            for (int i = 0; i < BladeU.Length; i++)
            {
                int j = (i + 1) % BladeU.Length;
                SetColor(lo);
                Tri(c0, HP(BladeU[i], BladeV[i]), HP(BladeU[j], BladeV[j]));
            }
            if (!sh)
            {
                for (int i = 0; i < BladeU.Length; i++)  // the lit middle, toward the spike
                {
                    int j = (i + 1) % BladeU.Length;
                    SetColor(hi);
                    V2 m0 = HP(cu + 8f + (BladeU[i] - cu) * 0.55f, cv + (BladeV[i] - cv) * 0.55f), m1 = HP(cu + 8f + (BladeU[j] - cu) * 0.55f, cv + (BladeV[j] - cv) * 0.55f);
                    Tri(HP(cu + 8f, cv), m0, m1);
                }
                for (int i = 1; i < 11; i++)  // the cutting edge, hot
                    Line(HP(BladeU[i - 1] * 0.98f - 0.3f, BladeV[i - 1] - 0.8f), HP(BladeU[i] * 0.98f - 0.3f, BladeV[i] - 0.8f), 1.7f * hSc, HalberdEdge.WithAlpha(0.95f * alpha));
            }
            SetColor(sh ? shc : HalberdBrass.WithAlpha(alpha));  // the socket's brass band
            Quad(HP(-63f, -4.8f), HP(-51f, -4.8f), HP(-51f, 4.8f), HP(-63f, 4.8f));
        }

        /// Both arms, from a pauldron on each shoulder (turned with the swing) out to the gloves on the pole.
        void DrawHalberdArms(V2 o, float aim, float a, float tw, Rgba armCol, float alpha)
        {
            V2 dir = V2.FromAngle(a);
            Rgba armc = armCol.A > 0f ? armCol : new Rgba(0.29f, 0.66f, 0.61f);
            for (int k = 0; k < 2; k++)
            {
                V2 s = o + HalberdRot(new V2(2f, k == 0 ? -11.5f : 11.5f), aim + tw), hand = o + dir * (k == 0 ? 40f : 16f);
                V2 d = hand - s, n = new V2(-d.Y, d.X).Normalized();
                V2 sOff = s - o;
                if (n.X * sOff.X + n.Y * sOff.Y < 0f)
                    n = n * -1f;
                V2 elbow = (s + hand) * 0.5f + n * 6f;
                Line(s, elbow, 8.2f, new Rgba(0.05f, 0.18f, 0.17f, alpha));
                Line(elbow, hand, 8.2f, new Rgba(0.05f, 0.18f, 0.17f, alpha));
                Line(s, elbow, 5.6f, armc.WithAlpha(alpha));
                Line(elbow, hand, 5.6f, armc.WithAlpha(alpha));
                Circle(s, 7.2f, new Rgba(0.05f, 0.18f, 0.17f, alpha), 12);
                Circle(s, 6f, new Rgba(0.66f, 0.72f, 0.8f, alpha), 12);
                Circle(s - new V2(0.8f, 1.2f), 2.6f, new Rgba(0.84f, 0.88f, 0.93f, alpha), 8);
            }
        }

        void DrawHalberdHands(V2 o, V2 dir, float alpha)
        {
            for (int k = 0; k < 2; k++)
            {
                V2 h = o + dir * (k == 0 ? 40f : 16f);
                float r = k == 0 ? 6f : 5.4f;
                Circle(h, r + 1.3f, new Rgba(0.16f, 0.11f, 0.06f, alpha), 14);
                Circle(h, r, new Rgba(0.72f, 0.56f, 0.34f, alpha), 14);
                Circle(h - new V2(1.4f, 1.8f), 1.8f, new Rgba(1f, 0.93f, 0.78f, 0.45f * alpha), 8);
            }
        }

        static V2 HalberdRot(V2 p, float a)
        {
            float c = Mathf.Cos(a), s = Mathf.Sin(a);
            return new V2(p.X * c - p.Y * s, p.X * s + p.Y * c);
        }
    }
}
