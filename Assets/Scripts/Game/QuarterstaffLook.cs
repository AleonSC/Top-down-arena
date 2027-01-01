using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Quarterstaff in its hands (Docs/QuarterstaffRework.md): drawing only, with Visual effects on. The moves are
    /// Core/QuarterstaffMotion.cs's lines, which the host also times the hits from; in the 3D view the figure plays them and
    /// Views/Models/StaffMoves.cs has their light. Here:
    ///   - the staff (DrawQuarterstaff, from the player loop, in place of the model's own): an iron shaft with a leather grip, steel
    ///     bands and a spike behind, and the lantern: a steel cage round a crystal that Radiance lights from cold steel to white gold;
    ///   - from straight above (Top-down), the same lines as one turn and reach (StaffPoseAt), with a ribbon of light behind the
    ///     lantern, the Lantern Slam's ring, scar and flash, and Gathering Light's threads as plain lines;
    ///   - what each move leaves on the floor (DrawStaffFloor), and a ring under your feet when Radiance is full;
    ///   - Radiance as five diamonds behind you that fill one by one (DrawStaffPips), pulsing when full.
    /// Everything is worked out from the effects' ages, so a frame looks the same on every screen and in Tools/Preview.
    public partial class ArenaApp
    {
        static readonly Rgba StaffIron = new Rgba(0.29f, 0.32f, 0.38f), StaffIronDark = new Rgba(0.07f, 0.08f, 0.11f), StaffSteel = new Rgba(0.6f, 0.64f, 0.72f),
            StaffGold = new Rgba(1f, 0.83f, 0.42f), StaffGlove = new Rgba(0.49f, 0.35f, 0.18f), StaffGloveEdge = new Rgba(0.24f, 0.16f, 0.07f),
            StaffHot = new Rgba(1f, 0.97f, 0.86f), StaffAmber = new Rgba(1f, 0.55f, 0.18f), StaffEmber = new Rgba(0.6f, 0.17f, 0.05f),
            StaffScar = new Rgba(0.07f, 0.055f, 0.04f), StaffHealCol = new Rgba(0.55f, 0.96f, 0.67f), StaffDust = new Rgba(0.76f, 0.71f, 0.6f),
            StaffStone = new Rgba(0.36f, 0.34f, 0.32f), StaffStoneLit = new Rgba(0.66f, 0.63f, 0.58f), StaffLeather = new Rgba(0.36f, 0.22f, 0.11f),
            StaffCold = new Rgba(0.42f, 0.46f, 0.55f);
        public const float StaffLength = QuarterstaffMotion.Length;  // the shaft's length, rear tip to the lantern

        /// The staff from above: the lantern's bearing off the aim, how far out it is (px at the base reach), how high it's raised (0 to 1), the body's turn.
        struct StaffPose { public float Ha, Hr, Lift, Tw; }

        class StaffRig
        {
            public Effect Fx;                       // the move drawn last frame
            public StaffPose Last, From;
            public float LastAim, FromAim;
        }

        readonly Dictionary<int, StaffRig> staffRigs = new Dictionary<int, StaffRig>();
        static float SEase(float k) { k = Mathf.Clamp01(k); float m = 1f - k; return 1f - m * m * m; }
        static float SSmooth(float k) { k = Mathf.Clamp01(k); return k * k * (3f - 2f * k); }

        /// Molten light cooling: 1 white hot, then gold, amber, a dull ember, 0 dark.
        static Rgba StaffHeat(float h)
        {
            if (h > 0.75f) return StaffGold.Mix(StaffHot, (h - 0.75f) / 0.25f);
            if (h > 0.4f) return StaffAmber.Mix(StaffGold, (h - 0.4f) / 0.35f);
            return StaffEmber.Mix(StaffAmber, h / 0.4f);
        }

        static int StaffOwnerOf(Effect fx) => fx.Kind == FxKind.StaffGather ? Mathf.RoundToInt(fx.Radius) : Mathf.RoundToInt(fx.Radius) / 10;
        static int StaffMoveOf(Effect fx) => fx.Kind == FxKind.StaffGather ? QuarterstaffMotion.Gather : Mathf.RoundToInt(fx.Radius) % 10;
        static float StaffTailOf(Effect fx) => fx.Kind == FxKind.StaffStep && StaffMoveOf(fx) == QuarterstaffMotion.Slam ? Game.StaffSlamLinger : Game.StaffFxTail;

        /// How far into its own line a move is (s: QuarterstaffMotion's times, at any fire rate), and past its end on real time.
        static float StaffShown(Effect fx, QuarterstaffMotion.Move m) => StepShown(fx, m.Len, StaffTailOf(fx));

        /// The effect's age when `at` (s of the move) comes.
        static float StaffAgeAt(Effect fx, QuarterstaffMotion.Move m, float at) => at / m.Len * Mathf.Max(0.05f, fx.Dur - StaffTailOf(fx));

        /// The move `p` is in (or has just been in), its newest; null: none, or the parry or a stun took it back.
        Effect StaffPlaying(Player p, out QuarterstaffMotion.Move move)
        {
            Effect best = null;
            foreach (var fx in FxOf(FxKind.StaffStep))
                if (fx.Kind == FxKind.StaffStep && fx.T < fx.Dur && StaffOwnerOf(fx) == p.Id && (best == null || fx.T <= best.T))
                    best = fx;
            foreach (var fx in FxOf(FxKind.StaffGather))
                if (fx.Kind == FxKind.StaffGather && fx.T < fx.Dur && StaffOwnerOf(fx) == p.Id && (best == null || fx.T <= best.T))
                    best = fx;
            move = best == null ? null : QuarterstaffMotion.Of(StaffMoveOf(best));
            if (move == null || p.Parrying || best.Kind == FxKind.StaffGather && !p.StaffGather && best.T > 0.15f && best.T < Game.GatherBurst)
                return null;
            return best;
        }

        /// The staff from above, `t` into a move (null: at rest), and back to the ready once it's over.
        static StaffPose StaffPoseAt(QuarterstaffMotion.Move m, float t)
        {
            var r = QuarterstaffMotion.Rest;
            var rest = new StaffPose { Ha = r.Bearing(0f), Hr = r.Out(0f), Lift = 0.13f, Tw = r.At('y', 0, 0f, 0f) * Mathf.Deg2Rad };
            if (m == null)
                return rest;
            var o = new StaffPose { Ha = m.Bearing(t), Hr = m.Out(t), Lift = Mathf.Clamp01(m.At('b', 1, t, 0f) / 90f), Tw = m.At('y', 0, t, 0f) * Mathf.Deg2Rad };
            return StaffMix(o, rest, SSmooth((t - m.Len) / 0.3f));
        }

        static StaffPose StaffMix(StaffPose a, StaffPose b, float k) => new StaffPose
        {
            Ha = a.Ha + MathX.WrapPi(b.Ha - a.Ha) * k, Hr = Mathf.Lerp(a.Hr, b.Hr, k), Lift = Mathf.Lerp(a.Lift, b.Lift, k), Tw = a.Tw + MathX.WrapPi(b.Tw - a.Tw) * k
        };

        /// How brightly the lantern burns for its move (0 to 1), over what Radiance gives it.
        static float StaffFlareOf(Effect fx, QuarterstaffMotion.Move m)
        {
            if (fx == null)
                return 0f;
            float t = StaffShown(fx, m), at = fx.Kind == FxKind.StaffGather ? Game.GatherBurst : m.Land > 0f ? m.Land : m.CutTo;
            return (m.Land > 0f || fx.Kind == FxKind.StaffGather ? 1f : 0.5f) * (t < at ? SSmooth(t / at) : Mathf.Max(0f, 1f - (t - at) / 0.35f));
        }

        /// The Quarterstaff held or swung, for one player (from the player loop, after the body).
        void DrawQuarterstaff(Player p, float t)
        {
            if (!fxOn || p.Weapon.Id != WeaponId.Quarterstaff || p.Downed)
                return;
            var fx = StaffPlaying(p, out var s);
            float far = Game.StaffFar(p), aim = p.Aim, lit = Game.RadianceFrac(p), bright = StaffFlareOf(fx, s);
            V2 o = p.Disp;
            if (KmOn(p) && WpPose(o, 1f, "Quarterstaff", p))  // flat ahead, both hands on it: the clip has the rest (Views/Models/StaffMoves.cs)
            {
                float shine = Mathf.Max(lit * 0.75f, bright), len = StaffLength * far;
                V2 ahead = V2.FromAngle(aim), foot = o - ahead * 50f, top = foot + ahead * len;
                WpAdd("Quarterstaff", foot, ahead, 1f, (len - 9f) / 149f);
                wpHot = StaffCold.Mix(StaffHot, Mathf.Clamp01(0.3f + 0.7f * shine)).WithAlpha(1f);
                WpAdd("StaffLantern", top, ahead, 1.05f);
                WpAdd("StaffFlame", top, ahead, 0.95f + 0.35f * shine);
                wpHot = default(Rgba);
                WpArms(o + ahead * 14f, o + ahead * 42f, ahead);
                WpDone();
                return;
            }
            StaffRig rig;
            if (!staffRigs.TryGetValue(p.Id, out rig))
                staffRigs[p.Id] = rig = new StaffRig { Last = StaffPoseAt(null, 0f), LastAim = p.Aim };
            float c = fx == null ? 0f : StaffShown(fx, s), upright = fx != null && fx.Kind == FxKind.StaffGather ? SSmooth(c / Game.GatherFrom) * (1f - SSmooth((c - Game.GatherBurst) / 0.3f)) : 0f;
            var m = StaffPoseAt(fx == null ? null : s, c);
            if (fx == null)
            {
                m.Ha += 0.05f * Mathf.Sin(t * 1.9f + p.Id);  // breathing
                m.Hr += 1.6f * Mathf.Sin(t * 1.3f + p.Id * 2f);
            }
            // A new move starts from wherever the staff was; at rest the staff eases after your aim.
            if (fx != rig.Fx)
            {
                rig.Fx = fx;
                rig.From = rig.Last;
                rig.FromAim = rig.LastAim;
            }
            float blend = fx == null ? 1f - Mathf.Exp(-14f * Mathf.Clamp(Time.deltaTime, 0f, 0.05f)) : SEase(fx.T / 0.09f);
            if (blend < 1f)
            {
                var from = fx == null ? rig.Last : rig.From;
                float fromAim = fx == null ? rig.LastAim : rig.FromAim;
                aim = fromAim + MathX.WrapPi(aim - fromAim) * blend;
                m = StaffMix(from, m, blend);
            }
            rig.Last = m;
            rig.LastAim = aim;
            // after-images while the lantern moves fast, then the trail, then the staff
            if (fx != null && s.CutTo > 0f && !KmWakes(p) && c > s.CutFrom && c < s.CutTo + 0.05f)  // (its real path instead: Views/Models/KnightMoves.cs)
            {
                DrawStaffTrail(o, aim, s, c, far);
                for (int g = 2; g >= 1; g--)
                    DrawStaffGhost(o, aim, StaffPoseAt(s, c - g * 0.022f), far, 0.16f / g);
            }
            if (fx != null && s.Land > 0f && !Pv3D)
                DrawSlamWindup(p, s, o, aim, c, far);
            wpRest = fx == null ? 0 : -1;
            DrawStaffModel(o, aim, m, far, upright, lit, bright, p.Def.Color, t, p.Id);
            wpRest = -1;
        }

        /// Where the lantern sits for a pose: on the floor, raised by Lift toward the camera (up the screen and a little bigger).
        static V2 StaffLantern(V2 o, float aim, StaffPose m, float far, out V2 floor)
        {
            floor = o + V2.FromAngle(aim + m.Ha) * (m.Hr * far);
            return floor + new V2(0f, -16f * m.Lift);
        }

        /// The staff, its lantern, the gloves and the arms to the shoulders.
        void DrawStaffModel(V2 o, float aim, StaffPose m, float far, float upright, float lit, float bright, Rgba armc, float t, int seed)
        {
            V2 floor, head = StaffLantern(o, aim, m, far, out floor);
            V2 to = head - o;
            V2 dir = to.IsZero ? V2.FromAngle(aim) : to.Normalized(), side = dir.Orthogonal();
            float dist = to.Length, lift = m.Lift;
            float len = Mathf.Lerp(StaffLength * (1f - 0.42f * lift), 30f, upright);
            V2 rear = head - dir * len;
            float rearAt = Mathf.Lerp(12f, 6f, lift), leadAt = Mathf.Min(dist - 12f, Mathf.Lerp(44f, 28f, lift));
            V2 rearHand = o + dir * rearAt + side * (2f * lift), leadHand = o + dir * Mathf.Max(rearAt + 8f, leadAt);
            if (upright > 0.01f)
            {
                rearHand = V2.Lerp(rearHand, head + new V2(-4f, 9f), upright);
                leadHand = V2.Lerp(leadHand, head + new V2(5f, 5f), upright);
            }
            if (WpPose(o, 1f, "Quarterstaff"))  // (the 3D view: Views/Models/WeaponBlender.cs)
            {
                // its two ends: through the rear hand, rising with the lift; planted, upright over its foot
                float shine = Mathf.Max(lit * 0.75f, bright), rise = 0.5f * lift, outw = (floor - o).Length;
                Vector3 top = new Vector3(floor.X, floor.Y, (outw - rearAt) * rise), foot = top - new Vector3(dir.X, dir.Y, rise).normalized * StaffLength;
                if (upright > 0.01f)
                {
                    top = Vector3.Lerp(top, new Vector3(floor.X, floor.Y, 52f), upright);
                    foot = Vector3.Lerp(foot, new Vector3(floor.X, floor.Y, -MsHeldZ), upright);
                }
                Vector3 along = (top - foot).normalized;
                V2 flat = new V2(along.x, along.y);
                wpSlope = along.z; wpZ = foot.z;
                WpAdd("Quarterstaff", new V2(foot.x, foot.y), flat, 1f, ((top - foot).magnitude - 9f) / 149f);
                wpZ = top.z; wpHot = StaffCold.Mix(StaffHot, Mathf.Clamp01(shine + 0.15f)).WithAlpha(1f);
                WpAdd("StaffLantern", new V2(top.x, top.y), flat, 1.05f);
                WpAdd("StaffFlame", new V2(top.x, top.y), flat, 0.9f + 0.35f * shine);
                wpZ = 0f;
                WpArms(rearHand, leadHand, flat);
                WpDone();
                if (shine > 0.02f)
                    GlowDisc(head, 16f + 26f * shine, StaffGold, 0.22f + 0.4f * shine);
                return;
            }
            float sc = 1f + 0.32f * lift;
            // shadows on the floor: the shaft and the lantern, further off the more it's raised
            V2 sh = new V2(4f, 6f) + new V2(6f, 10f) * lift;
            Line(rear + new V2(4f, 6f), floor + sh, 5f, new Rgba(0f, 0f, 0f, 0.2f - 0.08f * lift));
            Circle(floor + sh, 9f * sc, new Rgba(0f, 0f, 0f, 0.26f - 0.1f * lift), 12);

            // arms from the shoulders (turned with the twist) to the hands
            float body = aim + m.Tw;
            for (int k = 0; k < 2; k++)
            {
                V2 sPt = o + V2.FromAngle(body + (k == 0 ? 1.45f : -1.45f)) * 12f, hand = k == 0 ? rearHand : leadHand;
                V2 d = hand - sPt, n = d.IsZero ? new V2(0f, 1f) : d.Normalized().Orthogonal();
                if (n.X * (sPt.X - o.X) + n.Y * (sPt.Y - o.Y) < 0f)
                    n = n * -1f;
                V2 elbow = (sPt + hand) * 0.5f + n * Mathf.Max(0f, 8f - d.Length * 0.18f);
                Line(sPt, elbow, 8f, StaffIronDark);
                Line(elbow, hand, 8f, StaffIronDark);
                Line(sPt, elbow, 5.4f, armc);
                Line(elbow, hand, 5.4f, armc);
                Circle(sPt, 6.9f, StaffIronDark, 12);
                Circle(sPt, 5.7f, StaffGold.Mix(new Rgba(0.8f, 0.62f, 0.25f), 0.4f), 12);
                Circle(sPt - new V2(0.9f, 1.3f), 2.2f, new Rgba(1f, 0.95f, 0.75f, 0.9f), 8);
            }

            // the shaft: outline, iron, a steel glint down one side, a leather grip between the hands, bands, the spike
            V2 neck = head - dir * 9f * sc;
            Line(rear, neck, 7.6f, StaffIronDark);
            Line(rear, neck, 5.4f, StaffIron);
            Line(rear + side * 1.3f, neck + side * 1.3f, 1.3f, StaffSteel.WithAlpha(0.75f));
            Line(rear - side * 1.6f, neck - side * 1.6f, 1f, new Rgba(0.04f, 0.05f, 0.07f, 0.5f));
            if (upright < 0.5f)
            {
                V2 g0 = rearHand - dir * 6f, g1 = leadHand + dir * 6f;
                float gl = (g1 - g0).Length;
                int wraps = Mathf.Max(2, Mathf.RoundToInt(gl / 5f));
                for (int i = 0; i < wraps; i++)
                {
                    V2 a = g0 + dir * (gl * i / wraps), b = a + dir * (gl / wraps * 0.62f);
                    Line(a + side * 2.9f, b - side * 2.9f, 2.4f, StaffLeather);
                }
                for (int i = 0; i < 3; i++)
                {
                    V2 band = head - dir * (24f + 40f * i) * (len / StaffLength) * sc;
                    if ((band - head).Length > len - 6f)
                        continue;
                    Line(band - dir * 1.8f, band + dir * 1.8f, 9.2f, StaffIronDark);
                    Line(band - dir * 1.4f, band + dir * 1.4f, 8f, StaffSteel);
                    Line(band - dir * 1.4f + side * 2.4f, band + dir * 1.4f + side * 2.4f, 1.6f, new Rgba(0.92f, 0.95f, 1f, 0.8f));
                }
                SetColor(StaffIronDark);
                Tri(rear - dir * 12f, rear + side * 4.4f, rear - side * 4.4f);
                SetColor(new Rgba(0.74f, 0.78f, 0.85f));
                Tri(rear - dir * 10f, rear + side * 3.2f, rear - side * 3.2f);
                SetColor(new Rgba(0.95f, 0.97f, 1f, 0.7f));
                Tri(rear - dir * 9f, rear + side * 2.6f, rear);
            }

            DrawStaffLantern(head, aim + m.Ha, sc, lit, bright, t, seed);

            // gloves over the shaft
            for (int k = 0; k < 2; k++)
            {
                V2 h = k == 0 ? rearHand : leadHand;
                Circle(h, 6f, StaffGloveEdge, 12);
                Circle(h, 4.8f, StaffGlove, 12);
                Circle(h - new V2(1.3f, 1.6f), 1.6f, new Rgba(1f, 0.9f, 0.7f, 0.5f), 6);
            }
        }

        /// The lantern: a halo, the steel cage (outline, a lit rim, four bars), the crystal and its flame. `lit` is Radiance
        /// (0 cold steel blue, 1 white gold); `bright` is a flare over it (the Slam, Gathering Light).
        void DrawStaffLantern(V2 head, float ang, float sc, float lit, float bright, float t, int seed)
        {
            float glow = Mathf.Max(lit * 0.75f, bright), flick = 0.9f + 0.1f * Mathf.Sin(t * 17f + seed * 3.1f) * Mathf.Sin(t * 7.3f + seed);
            Rgba crystal = glow <= 0.02f ? StaffCold : lit >= 1f || bright > 0.6f ? StaffGold.Mix(StaffHot, Mathf.Max(bright, 0.5f + 0.5f * Mathf.Sin(t * 5f))) : StaffCold.Mix(StaffGold, Mathf.Min(1f, glow * 1.6f));
            if (glow > 0.02f)
            {
                GlowDisc(head, (16f + 26f * glow) * sc, StaffGold, (0.22f + 0.45f * glow) * flick);
                GlowDisc(head, (7f + 7f * glow) * sc, StaffHot, 0.35f * glow * flick);
            }
            Polygon(head, 11.6f * sc, 6, ang + 0.52f, StaffIronDark);
            Polygon(head, 10.4f * sc, 6, ang + 0.52f, StaffSteel);
            Polygon(head, 8.4f * sc, 6, ang + 0.52f, new Rgba(0.05f, 0.06f, 0.09f));
            if (glow > 0.02f)
                GradDisc(head, 8f * sc, StaffGold.WithAlpha(0.55f * glow * flick), StaffGold.WithAlpha(0.05f * glow), 12);
            // the cage's bars, and the light catching the top rim
            for (int i = 0; i < 6; i += 2)
            {
                V2 a = head + V2.FromAngle(ang + 0.52f + i * MathX.Tau / 6f) * 10.2f * sc;
                Line(a, head + (a - head) * 0.45f, 1.5f, StaffSteel.WithAlpha(0.9f));
            }
            Arc(head, 10.4f * sc, 1.4f, new Rgba(0.93f, 0.96f, 1f, 0.75f), 8, ang - 2.6f, 1.6f);
            Polygon(head, (5.8f + 1.4f * glow) * sc, 4, ang, crystal.WithAlpha(0.65f + 0.35f * Mathf.Max(glow, 0.2f)));
            Polygon(head, 2.6f * sc, 4, ang, (glow > 0.3f ? StaffHot : new Rgba(0.75f, 0.8f, 0.9f)).WithAlpha(0.5f + 0.5f * glow));
            if (lit >= 1f)  // full: motes drift up off the lantern
                for (int i = 0; i < 4; i++)
                {
                    float u = Mathf.Repeat(t * 0.7f + i * 0.25f + seed * 0.13f, 1f);
                    V2 at = head + new V2(Mathf.Sin(t * 2f + i * 1.7f) * 7f, -6f - 22f * u);
                    float a = Mathf.Sin(u * MathX.Pi);
                    GlowDisc(at, 5f, StaffGold, 0.5f * a);
                    Circle(at, 1.1f, StaffHot.WithAlpha(a), 6);
                }
        }

        /// A faint after-image of the staff a moment back in a fast swing.
        void DrawStaffGhost(V2 o, float aim, StaffPose m, float far, float a)
        {
            V2 floor, head = StaffLantern(o, aim, m, far, out floor);
            V2 dir = (head - o).Normalized();
            Line(head - dir * StaffLength * (1f - 0.42f * m.Lift), head, 5f, StaffSteel.WithAlpha(a));
            Circle(head, 8f, StaffGold.WithAlpha(a * 1.2f), 10);
        }

        /// The ribbon of light the lantern leaves while a sweep can hit: a fading sheet toward the body, a tapered gold band
        /// along the lantern's path and a white-hot core, sampled back along the motion so it curves with it.
        void DrawStaffTrail(V2 o, float aim, QuarterstaffMotion.Move s, float c, float far)
        {
            const int N = 18;
            const float Back = 0.012f;
            float fade = 1f - Mathf.Clamp01((c - s.CutTo) / 0.05f);
            V2 pTip = default(V2), pIn = default(V2);
            bool have = false;
            for (int i = 0; i <= N; i++)
            {
                float ci = c - i * Back;
                if (ci < s.CutFrom - 0.02f)
                    break;
                V2 floor, tip = StaffLantern(o, aim, StaffPoseAt(s, ci), far, out floor), inner = o + (tip - o) * 0.42f;
                if (have)
                {
                    float a0 = 1f - (i - 1f) / N, a1 = 1f - (float)i / N;
                    a0 *= a0 * fade; a1 *= a1 * fade;
                    VTri(pTip, StaffGold.WithAlpha(0.26f * a0), tip, StaffGold.WithAlpha(0.26f * a1), inner, StaffGold.WithAlpha(0f));
                    VTri(pTip, StaffGold.WithAlpha(0.26f * a0), inner, StaffGold.WithAlpha(0f), pIn, StaffGold.WithAlpha(0f));
                    Ribbon(pTip, tip, 11f * a0 + 1f, 11f * a1 + 1f, StaffGold.WithAlpha(0.55f * a0), StaffGold.WithAlpha(0.55f * a1));
                    Ribbon(pTip, tip, 3f * a0 + 0.6f, 3f * a1 + 0.6f, StaffHot.WithAlpha(0.95f * a0), StaffHot.WithAlpha(0.95f * a1));
                }
                pTip = tip; pIn = inner; have = true;
            }
            // a few sparks shed off the lantern, drifting outward behind it
            uint r = (uint)(Mathf.RoundToInt(o.X) * 7 + 13);
            for (int i = 0; i < 6; i++)
            {
                float back = (i + 1) * 0.03f, ci = c - back;
                if (ci < s.CutFrom)
                    break;
                V2 floor, at = StaffLantern(o, aim, StaffPoseAt(s, ci), far, out floor);
                V2 outw = (at - o).Normalized();
                at = at + outw * (40f * back + Rand01(ref r) * 6f) + outw.Orthogonal() * ((Rand01(ref r) - 0.5f) * 10f);
                float a = (1f - back / 0.2f) * fade;
                if (a <= 0f)
                    continue;
                GlowDisc(at, 6f, StaffGold, 0.6f * a);
                Circle(at, 1.3f, StaffHot.WithAlpha(a), 6);
            }
        }

        /// The Lantern Slam before it lands: light spiralling into the lantern, and the ring on the floor where it will come down.
        void DrawSlamWindup(Player p, QuarterstaffMotion.Move s, V2 o, float aim, float c, float far)
        {
            if (c >= s.Land)
                return;
            float k = c / s.Land;
            V2 at = o + V2.FromAngle(aim) * (Game.StaffSlamAt * far);
            float R = game.SlamRadiusOf(p), a = SSmooth((k - 0.15f) / 0.6f);
            if (a > 0f)
            {
                // the telegraph: a soft ring closing to the real size, ticks turning round it
                float r = R * (0.7f + 0.3f * SEase(k));
                IndRim(at, r, 2.2f, StaffGold.WithAlpha(0.5f * a), 48, 6f);
                Arc(at, r - 5f, 6f, StaffGold.WithAlpha(0.08f * a), 48);
                for (int i = 0; i < 12; i++)
                {
                    float ang = i * MathX.Tau / 12f + c * 1.6f;
                    V2 d = V2.FromAngle(ang);
                    Line(at + d * (r - 7f), at + d * (r + 3f), 2f, StaffGold.WithAlpha(0.55f * a));
                }
                GradDisc(at, r, StaffGold.WithAlpha(0.06f * a), StaffGold.WithAlpha(0f), 28);
            }
            // light gathering into the lantern
            V2 floor, head = StaffLantern(o, aim, StaffPoseAt(s, c), far, out floor);
            for (int i = 0; i < 10; i++)
            {
                float u = Mathf.Repeat(k * 1.6f + i * 0.1f, 1f), ang = i * 2.39f + k * 7f;
                V2 mo = head + V2.FromAngle(ang + u * 2.2f) * (46f * (1f - u));
                float al = Mathf.Sin(u * MathX.Pi) * SSmooth(k / 0.3f);
                GlowDisc(mo, 6f, StaffGold, 0.55f * al);
                Circle(mo, 1.2f, StaffHot.WithAlpha(al), 6);
            }
        }

        // --- the floor -----------------------------------------------------------------------------------------------------

        /// Under the bodies (from DrawArenaContents): the circle Halo draws, each Slam's mark, how far Gathering Light reaches; a ring under your feet when Radiance is full.
        void DrawStaffFloor(float t)
        {
            QlStep();  // (Views/Models/StaffMoves.cs: where each move has got to)
            if (!fxOn)
                return;
            foreach (var kv in qlMarks)
            {
                var fx = kv.Key;
                var f = kv.Value;
                if (f.RingT >= 0f)
                    QlCircle(f.Ring, f.RingR, f.From, f.Turn, f.ShutT < 0f ? -1f : fx.T - f.ShutT);
                if (f.BlowT >= 0f && Pv3D)
                    LbCracks(f.Blow, f.BlowR, fx.T - f.BlowT);  // (LightbringerFxLook.cs)
                else if (f.BlowT >= 0f)
                    DrawSlamFloor(f.Blow, f.BlowR, fx.T - f.BlowT, (uint)LbSeed(f.Blow));
                if (fx.Kind == FxKind.StaffGather && f.Reach > 0.01f)
                    Arc(f.Ring, Game.GatherReach, 2f, StaffGold.WithAlpha(0.28f * f.Reach), 64);
            }
            foreach (var p in game.Players.Values)
                if (p.Weapon.Id == WeaponId.Quarterstaff && !p.Downed && p.Radiance >= Game.RadianceMax && !p.StaffGather)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(t * 4f);
                    Arc(p.Disp, 26f + 3f * pulse, 1.6f, StaffGold.WithAlpha(0.35f + 0.25f * pulse), 36);
                    GradDisc(p.Disp, 30f, StaffGold.WithAlpha(0.08f), StaffGold.WithAlpha(0f), 20);
                }
        }

        /// One Slam's mark `age` seconds after it landed: the scar and crater, chips of stone and the dust ring.
        void DrawSlamFloor(V2 c, float R, float age, uint seed)
        {
            float fade = 1f - Mathf.Clamp01((age - (Game.StaffSlamLinger - 0.5f)) / 0.5f);
            if (fade <= 0f)
                return;
            float heat = 1f - Mathf.Clamp01((age - 0.06f) / 1.05f);
            // the scar and the crater's rim of rubble
            GradDisc(c, R * 0.42f, StaffScar.WithAlpha(0.55f * fade), StaffScar.WithAlpha(0f), 24);
            GradDisc(c, R * 0.2f, StaffScar.WithAlpha(0.7f * fade), StaffScar.WithAlpha(0.2f * fade), 16);
            uint r = seed;
            for (int i = 0; i < 12; i++)
            {
                float ang = i * MathX.Tau / 12f + Rand01(ref r) * 0.4f, d = R * (0.17f + 0.1f * Rand01(ref r)), sz = 2.4f + 2.6f * Rand01(ref r);
                DrawStaffChip(c + V2.FromAngle(ang) * d, sz, Rand01(ref r) * MathX.Tau, fade, 0f);
            }
            // chips of stone thrown up, landing and bouncing once
            r = seed * 40503u + 7u;
            for (int i = 0; i < 14; i++)
            {
                float ang = Rand01(ref r) * MathX.Tau, sp = 150f + 140f * Rand01(ref r), vz = 170f + 120f * Rand01(ref r), sz = 2.6f + 3f * Rand01(ref r);
                float rot = Rand01(ref r) * MathX.Tau, spin = (Rand01(ref r) - 0.5f) * 18f;
                float land1 = vz / 450f, z, tt = age;
                if (tt < land1)
                    z = vz * tt - 225f * tt * tt;
                else
                {
                    float t2 = tt - land1, vz2 = vz * 0.28f, land2 = vz2 / 450f;
                    z = t2 < land2 ? vz2 * t2 - 225f * t2 * t2 : 0f;
                }
                float dist = sp * (1f - Mathf.Exp(-2.4f * age)) / 2.4f;
                V2 at = c + V2.FromAngle(ang) * (R * 0.15f + dist);
                float a = fade * (1f - Mathf.Clamp01((age - 1f) / 0.5f));
                if (a <= 0f)
                    continue;
                GradDisc(at + new V2(2f, 3f), sz * (1.3f - Mathf.Min(0.5f, z / 120f)), new Rgba(0f, 0f, 0f, 0.3f * a), new Rgba(0f, 0f, 0f, 0f), 8);
                DrawStaffChip(at + new V2(0f, -z * 0.6f), sz, rot + spin * Mathf.Min(age, land1 * 1.5f), a, i % 4 == 0 ? heat : 0f);
            }
            // the dust ring pushed out by the shockwave
            r = seed * 69069u + 3u;
            for (int i = 0; i < 16; i++)
            {
                float ang = i * MathX.Tau / 16f + (Rand01(ref r) - 0.5f) * 0.3f, reachMul = 1.05f + 0.35f * Rand01(ref r), u = Mathf.Clamp01(age / (0.75f + 0.3f * Rand01(ref r)));
                if (u >= 1f)
                    continue;
                V2 at = c + V2.FromAngle(ang) * (R * (0.55f + (reachMul - 0.55f) * SEase(u)));
                float rad = 9f + 20f * SEase(u), a = 0.3f * Mathf.Pow(1f - u, 1.4f) * SSmooth(age / 0.05f);
                GradDisc(at, rad, StaffDust.WithAlpha(a), StaffDust.WithAlpha(0f), 12);
            }
        }

        /// A chip of stone: an irregular five-sided piece, dark underneath, lit on its top face, glowing while still hot.
        void DrawStaffChip(V2 at, float size, float rot, float a, float heat)
        {
            if (a <= 0.01f)
                return;
            V2 p0 = at + V2.FromAngle(rot) * size, p1 = at + V2.FromAngle(rot + 1.3f) * size * 0.8f, p2 = at + V2.FromAngle(rot + 2.5f) * size * 0.95f,
               p3 = at + V2.FromAngle(rot + 3.7f) * size * 0.7f, p4 = at + V2.FromAngle(rot + 5f) * size * 0.9f;
            Rgba dark = StaffScar.WithAlpha(0.9f * a), body = (heat > 0.2f ? StaffStone.Mix(StaffHeat(heat), heat * 0.8f) : StaffStone).WithAlpha(a), lit = StaffStoneLit.WithAlpha(a);
            V2 o = at + new V2(0.6f, 0.9f);
            VTri(o, dark, p0 + new V2(0.8f, 1f), dark, p2 + new V2(0.8f, 1f), dark);
            VTri(o, dark, p2 + new V2(0.8f, 1f), dark, p4 + new V2(0.8f, 1f), dark);
            VTri(at, body, p0, body, p1, body);
            VTri(at, body, p1, body, p2, body);
            VTri(at, body, p2, body, p3, body);
            VTri(at, body, p3, body, p4, body);
            VTri(at, body, p4, body, p0, body);
            VTri(at, lit, p2, lit, p3, lit.WithAlpha(a * 0.4f));
        }

        // --- the glow pass, from above: the Slam's light and Gathering Light's threads (the 3D view's: Views/Models/StaffMoves.cs) ----------

        void DrawStaffGlow()
        {
            if (Pv3D || !fxOn)
                return;
            foreach (var kv in qlMarks)
            {
                var fx = kv.Key;
                var f = kv.Value;
                Player p;
                if (!game.Players.TryGetValue(StaffOwnerOf(fx), out p))
                    continue;
                if (f.BlowT >= 0f)
                    DrawSlamLight(f.Blow, f.BlowR, fx.T - f.BlowT, p.Disp, (uint)LbSeed(f.Blow));
                if (fx.Kind != FxKind.StaffGather)
                    continue;
                foreach (var e in game.Enemies.Values)
                    if (f.Foes.TryGetValue(e.Id, out float k))
                        SoftLineFade(p.Disp, e.Disp, 4f, StaffHot.WithAlpha(0.8f * k), StaffGold.WithAlpha(0.5f * k));
                foreach (var q in game.Players.Values)
                    if (f.Friends.TryGetValue(q.Id, out float k))
                        SoftLineFade(p.Disp, q.Disp, 7f, StaffHot.WithAlpha(0.8f * k), StaffGold.WithAlpha(0.6f * k));
                float age = fx.T - Game.GatherBurst;
                if (f.BurstT >= 0f && age < 0.34f)
                    StaffBand(p.Disp, Game.GatherReach * SEase(age / 0.34f) * 0.8f, Game.GatherReach * SEase(age / 0.34f), StaffGold, 0.7f * (1f - age / 0.34f));
            }
        }

        /// The Slam's light: the flash and its star of rays, the shockwave's bright band, the scar's glow, the heal pulse.
        void DrawSlamLight(V2 c, float R, float age, V2 owner, uint seed)
        {
            if (age < 0.22f)
            {
                float f = 1f - age / 0.22f;
                GlowDisc(c, R * 1.15f, StaffGold, 0.75f * f * f);
                GlowDisc(c, R * 0.45f, StaffHot, 0.9f * f);
                uint r = seed;
                for (int i = 0; i < 10; i++)
                {
                    float ang = i * MathX.Tau / 10f + Rand01(ref r) * 0.3f, len = R * (1.1f + 0.6f * Rand01(ref r)) * (0.5f + 0.5f * SEase(age / 0.06f));
                    SoftLineFade(c, c + V2.FromAngle(ang) * len, 12f * f + 2f, StaffHot.WithAlpha(0.8f * f), StaffGold.WithAlpha(0f));
                }
            }
            float u = age / 0.34f;
            if (u < 1f)
            {
                float rr = R * (0.25f + 0.9f * SEase(u)), a = Mathf.Pow(1f - u, 1.5f);
                StaffBand(c, rr * 0.78f, rr, StaffGold, 0.7f * a);
                Arc(c, rr * 0.97f, 2f, StaffHot.WithAlpha(0.85f * a), 56);
            }
            float u2 = (age - 0.07f) / 0.3f;
            if (u2 > 0f && u2 < 1f)
                Arc(c, R * (0.3f + 0.75f * SEase(u2)), 1.4f + 3f * (1f - u2), StaffHot.WithAlpha(0.5f * (1f - u2)), 48);
            float heat = 1f - Mathf.Clamp01((age - 0.06f) / 1.05f);
            if (heat > 0f)
                GlowDisc(c, R * (0.3f + 0.3f * heat), StaffHeat(heat), 0.5f * heat);
            // the heal going out round the staff's owner
            float hu = age / 0.55f;
            if (hu < 1f)
                StaffBand(owner, Game.StaffHealRange * SEase(hu) * 0.9f, Game.StaffHealRange * SEase(hu), StaffHealCol, 0.35f * (1f - hu));
        }

        /// A soft ring from r0 to r1, brightest in the middle, clear at both edges.
        void StaffBand(V2 c, float r0, float r1, Rgba col, float a)
        {
            if (a <= 0.01f || r1 <= r0)
                return;
            float rm = (r0 + r1) * 0.5f;
            int n = Mathf.Clamp(Mathf.RoundToInt(r1 * 0.35f), 24, 72);
            Rgba z = col.WithAlpha(0f), mid = col.WithAlpha(a);
            for (int i = 0; i < n; i++)
            {
                V2 d0 = V2.FromAngle(MathX.Tau * i / n), d1 = V2.FromAngle(MathX.Tau * (i + 1) / n);
                VTri(c + d0 * r0, z, c + d1 * r0, z, c + d1 * rm, mid);
                VTri(c + d0 * r0, z, c + d1 * rm, mid, c + d0 * rm, mid);
                VTri(c + d0 * rm, mid, c + d1 * rm, mid, c + d1 * r1, z);
                VTri(c + d0 * rm, mid, c + d1 * r1, z, c + d0 * r1, z);
            }
        }

        /// A step or Gathering Light with Visual effects off: a plain arc for a cut, a ring for a blow. On, its player's staff is the look.
        void DrawStaffPlain(Effect fx)
        {
            var m = QuarterstaffMotion.Of(StaffMoveOf(fx));
            if (fxOn || m == null)
                return;
            game.Players.TryGetValue(StaffOwnerOf(fx), out var p);
            V2 o = p != null ? p.Disp : fx.Pos;
            float s = StaffShown(fx, m), aim = p != null ? p.Aim : (fx.Pos2 - fx.Pos).Angle, far = p != null ? Game.StaffFar(p) : 1f;
            bool gather = fx.Kind == FxKind.StaffGather;
            if (gather && p != null && !p.StaffGather && fx.T > 0.15f && fx.T < Game.GatherBurst)
                return;
            if (m.CutTo > 0f)
            {
                float f = (s - m.CutTo) / 0.15f;
                if (s < m.CutFrom || f >= 1f)
                    return;
                float a = m.Bearing(m.CutFrom), b = m.Bearing(Mathf.Min(s, m.CutTo)), al = 1f - Mathf.Clamp01(f), turn = Mathf.Min(MathX.Tau, Mathf.Abs(b - a));
                float r = (m == QuarterstaffMotion.Of(QuarterstaffMotion.Halo) && p != null ? game.HaloRadiusOf(p) : QuarterstaffMotion.BaseReach) * far;
                Arc(o, r * 0.8f, r * 0.36f, StaffGold.WithAlpha(0.26f * al), 28, aim + Mathf.Min(a, b), turn);
                Arc(o, r, 3f, StaffHot.WithAlpha(0.9f * al), 28, aim + Mathf.Min(a, b), turn);
                return;
            }
            float at = gather ? Game.GatherBurst : m.Land, k = (s - at) / 0.3f, big = gather ? Game.GatherReach : p != null ? game.SlamRadiusOf(p) : Game.StaffSlamRadius;
            V2 c = gather ? o : o + V2.FromAngle(aim) * (Game.StaffSlamAt * far);
            if (k < 0f && (!gather || s > Game.GatherFrom))
                Arc(c, big, 2f, StaffGold.WithAlpha(0.45f), 48);
            else if (k >= 0f && k < 1f)
                Arc(c, big * (0.4f + 0.6f * SEase(k)), 7f * (1f - k) + 1f, StaffHot.WithAlpha(0.9f * (1f - k)), 48);
        }

        // --- Radiance ---------------------------------------------------------------------------------------------------

        /// Five diamonds behind you, each a fifth of the gauge, filling from the middle out; all five pulse when it's full.
        void DrawStaffPips(Player p)
        {
            if (!fxOn || p.Downed || p.Radiance == 0)
                return;
            float frac = Game.RadianceFrac(p), t = Time.unscaledTime, pulse = 0.5f + 0.5f * Mathf.Sin(t * 6f);
            bool full = frac >= 1f;
            for (int d = 0; d < 5; d++)
            {
                float da = p.Aim + MathX.Pi + (d - 2f) * 0.32f;
                V2 c = p.Disp + V2.FromAngle(da) * 30f;
                float fill = Mathf.Clamp01(frac * 5f - d);
                if (full)
                    GlowDisc(c, 11f, StaffGold, 0.35f + 0.25f * pulse);
                if (Ef3D)  // (a stone, bigger as it fills)
                {
                    IndGem(c, fill > 0f ? 4.8f * (0.5f + 0.5f * Mathf.Sqrt(fill)) : 4.4f, fill > 0f ? (full ? StaffGold.Mix(StaffHot, pulse) : StaffGold).WithAlpha(0.6f + 0.4f * fill) : new Rgba(1f, 1f, 1f, 0.14f));
                    continue;
                }
                Polygon(c, 5.6f, 4, 0f, StaffIronDark.WithAlpha(0.85f));
                Polygon(c, 4.4f, 4, 0f, new Rgba(1f, 1f, 1f, 0.12f));
                if (fill > 0f)
                    Polygon(c, 4.4f * Mathf.Sqrt(fill), 4, 0f, (full ? StaffGold.Mix(StaffHot, pulse) : StaffGold).WithAlpha(0.6f + 0.4f * fill));
            }
        }
    }
}
