using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Quarterstaff, held and swung (Docs/Mockups/quarterstaff-combo.html, the Beacon look; the motion is
    /// Core/QuarterstaffMotion.cs, which the host also times the hits from). Drawing only, with Visual effects on. The Knight's
    /// model leaves its arms out with the staff; this draws, for each player who has it:
    ///   - the staff in both gloved hands (DrawQuarterstaff, from the player loop): an iron shaft with a leather grip, steel bands
    ///     and a spike behind, and the lantern: a steel cage round a crystal that Radiance lights from cold steel to white gold.
    ///     Each step (FxKind.StaffStep, Radius = id * 10 + step) plays from its age, blended in from wherever the staff was;
    ///     fast swings leave faint after-images and a tapered ribbon of light behind the lantern;
    ///   - the Lantern Slam: light spiralling into the lantern as it goes overhead, a ring on the floor where it will land, then
    ///     the impact: a flash and star of rays, a shockwave pushing a ring of dust out, stone chips thrown up and bouncing, and
    ///     branching fissures of molten light that cool from white to gold to ember and leave a dark scar (DrawStaffFloor);
    ///   - the Lighthouse (FxKind.StaffBeam): the staff swung up and planted, a ring of runes under your feet, and the beam
    ///     itself in the glow pass (DrawStaffGlow): a wide haze, the cone, a white core, drifting god rays, dust motes caught in
    ///     the light, a flare at the lantern, sparks where it burns enemies and green light on allies it heals;
    ///   - Radiance as five diamonds behind you that fill one by one (DrawStaffPips), pulsing when full.
    /// Everything is worked out from the effects' ages (no particles of its own), so a frame looks the same on every screen and
    /// in Tools/Preview.
    public partial class ArenaApp
    {
        static readonly Rgba StaffIron = new Rgba(0.29f, 0.32f, 0.38f), StaffIronDark = new Rgba(0.07f, 0.08f, 0.11f), StaffSteel = new Rgba(0.6f, 0.64f, 0.72f),
            StaffGold = new Rgba(1f, 0.83f, 0.42f), StaffGlove = new Rgba(0.49f, 0.35f, 0.18f), StaffGloveEdge = new Rgba(0.24f, 0.16f, 0.07f),
            StaffHot = new Rgba(1f, 0.97f, 0.86f), StaffAmber = new Rgba(1f, 0.55f, 0.18f), StaffEmber = new Rgba(0.6f, 0.17f, 0.05f),
            StaffScar = new Rgba(0.07f, 0.055f, 0.04f), StaffHealCol = new Rgba(0.55f, 0.96f, 0.67f), StaffDust = new Rgba(0.76f, 0.71f, 0.6f),
            StaffStone = new Rgba(0.36f, 0.34f, 0.32f), StaffStoneLit = new Rgba(0.66f, 0.63f, 0.58f), StaffLeather = new Rgba(0.36f, 0.22f, 0.11f),
            StaffCold = new Rgba(0.42f, 0.46f, 0.55f);
        public const float StaffLength = QuarterstaffMotion.Length;  // the shaft's length, rear tip to the lantern

        class StaffRig
        {
            public Effect Fx;                       // the move drawn last frame
            public QuarterstaffMotion.Pose Last, From;
            public float LastAim, FromAim;
            public float BeamAim;
            public Effect BeamFx;
            public int Frame = -1;
        }

        readonly Dictionary<int, StaffRig> staffRigs = new Dictionary<int, StaffRig>();
        readonly Dictionary<Effect, V2> staffImpacts = new Dictionary<Effect, V2>();   // where each Slam landed (the player may have walked on)
        readonly List<Effect> staffGone = new List<Effect>();

        static float SEase(float k) { k = Mathf.Clamp01(k); float m = 1f - k; return 1f - m * m * m; }
        static float SSmooth(float k) { k = Mathf.Clamp01(k); return k * k * (3f - 2f * k); }

        /// Molten light cooling: 1 white hot, then gold, amber, a dull ember, 0 dark.
        static Rgba StaffHeat(float h)
        {
            if (h > 0.75f) return StaffGold.Mix(StaffHot, (h - 0.75f) / 0.25f);
            if (h > 0.4f) return StaffAmber.Mix(StaffGold, (h - 0.4f) / 0.35f);
            return StaffEmber.Mix(StaffAmber, h / 0.4f);
        }

        /// This player's latest staff move playing now (a step or the Lighthouse), or null at rest.
        Effect StaffFxOf(int id, out bool beam)
        {
            Effect best = null;
            beam = false;
            foreach (var fx in game.Effects)
            {
                if (fx.T >= fx.Dur || fx.Kind != FxKind.StaffStep && fx.Kind != FxKind.StaffBeam)
                    continue;
                int owner = fx.Kind == FxKind.StaffBeam ? Mathf.RoundToInt(fx.Radius) : Mathf.RoundToInt(fx.Radius) / 10;
                if (owner != id)
                    continue;
                if (fx.Kind == FxKind.StaffStep && Mathf.RoundToInt(fx.Radius) % 10 == 3 && fx.T > StaffStepDur(3) + QuarterstaffMotion.Recover)
                    continue;  // a Slam's lingering scar, done moving the staff
                if (best == null || fx.T < best.T)
                {
                    best = fx;
                    beam = fx.Kind == FxKind.StaffBeam;
                }
            }
            return best;
        }

        static float StaffStepDur(int step) => QuarterstaffMotion.Steps[Mathf.Clamp(step, 1, 3) - 1].Dur;
        static float StaffLandAt(int step) { var d = QuarterstaffMotion.Steps[Mathf.Clamp(step, 1, 3) - 1]; return d.Dur * d.Land; }

        /// The Lighthouse's beam angle for its owner: it turns after their aim no faster than the host lets it.
        float StaffBeamAimOf(Player p, Effect fx)
        {
            StaffRig rig;
            if (!staffRigs.TryGetValue(p.Id, out rig))
                staffRigs[p.Id] = rig = new StaffRig();
            if (rig.BeamFx != fx)
            {
                rig.BeamFx = fx;
                rig.BeamAim = (fx.Pos2 - fx.Pos).Angle;
            }
            if (rig.Frame != Time.frameCount)
            {
                rig.Frame = Time.frameCount;
                if (fx.T > Game.LhPlant && fx.T < Game.LhPlant + Game.LhTime)
                {
                    float diff = MathX.WrapPi(p.Aim - rig.BeamAim), turn = Game.LhTurn * Mathf.Clamp(Time.deltaTime, 0f, 0.05f);
                    rig.BeamAim += Mathf.Clamp(diff, -turn, turn);
                }
            }
            return rig.BeamAim;
        }

        /// The Quarterstaff held, swung or planted, for one player (from the player loop, after the body).
        void DrawQuarterstaff(Player p, float t)
        {
            if (!fxOn || p.Weapon.Id != WeaponId.Quarterstaff || p.Downed)
                return;
            StaffRig rig;
            if (!staffRigs.TryGetValue(p.Id, out rig))
                staffRigs[p.Id] = rig = new StaffRig { Last = QuarterstaffMotion.Ready, LastAim = p.Aim };
            bool beam;
            var fx = StaffFxOf(p.Id, out beam);
            V2 o = p.Disp;
            float reach = p.Weapon.Reach, aim = p.Aim, c = 0f, upright = 0f, bright = 0f;
            int step = 0;
            QuarterstaffMotion.Pose m;
            QuarterstaffMotion.Step s = null;
            if (fx != null && !beam)
            {
                step = Mathf.Clamp(Mathf.RoundToInt(fx.Radius) % 10, 1, 3);
                s = QuarterstaffMotion.Steps[step - 1];
                c = fx.T;
                aim = TwinAimOf(fx, p, s.Dur, QuarterstaffMotion.Recover);
                reach = (fx.Pos2 - fx.Pos).Length - (step == 2 ? Game.StaffReturnReach : 0f);
                m = QuarterstaffMotion.At(s, c);
                if (step == 3)
                {
                    float land = StaffLandAt(3);
                    bright = c < land ? SSmooth(c / land) : Mathf.Max(0f, 1f - (c - land) / 0.35f);
                }
            }
            else if (fx != null)
            {
                c = fx.T;
                aim = StaffBeamAimOf(p, fx);
                m = QuarterstaffMotion.BeamAt(c, Game.LhPlant, Game.LhTime, Game.LhRecover);
                upright = m.Lift;
                bright = c < Game.LhPlant + Game.LhTime ? SSmooth(c / Game.LhPlant) : 1f - SSmooth((c - Game.LhPlant - Game.LhTime) / Game.LhRecover);
            }
            else
            {
                m = QuarterstaffMotion.Ready;
                m.Ha += 0.05f * Mathf.Sin(t * 1.9f + p.Id);  // breathing
                m.Hr += 1.6f * Mathf.Sin(t * 1.3f + p.Id * 2f);
            }
            // A new move starts from wherever the staff was, not from its own first key; at rest the staff eases after your aim.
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
                m = QuarterstaffMotion.Mix(from, m, blend);
            }
            rig.Last = m;
            rig.LastAim = aim;

            float lit = Game.RadianceFrac(p);
            Rgba armc = p.Def.Color;
            // after-images while the lantern moves fast, then the trail, then the staff
            if (s != null && step < 3)
            {
                float k = c / s.Dur;
                if (k > s.Hot0 && k < s.Hot1 + 0.08f)
                {
                    DrawStaffTrail(o, aim, s, c, reach);
                    for (int g = 2; g >= 1; g--)
                    {
                        var mg = QuarterstaffMotion.At(s, c - g * 0.022f);
                        DrawStaffGhost(o, aim, mg, reach, 0.16f / g);
                    }
                }
            }
            if (step == 3)
                DrawSlamWindup(p, fx, o, aim, c);
            wpRest = fx == null ? 0 : -1;
            DrawStaffModel(o, aim, m, reach, upright, lit, bright, armc, t, p.Id);
            wpRest = -1;
        }

        /// Where the lantern sits for a pose: on the floor, raised by Lift toward the camera (up the screen and a little bigger).
        static V2 StaffLantern(V2 o, float aim, QuarterstaffMotion.Pose m, float reach, out V2 floor)
        {
            floor = QuarterstaffMotion.Head(o, aim, m, reach);
            return floor + new V2(0f, -16f * m.Lift);
        }

        /// The staff, its lantern, the gloves and the arms to the shoulders.
        void DrawStaffModel(V2 o, float aim, QuarterstaffMotion.Pose m, float reach, float upright, float lit, float bright, Rgba armc, float t, int seed)
        {
            V2 floor, head = StaffLantern(o, aim, m, reach, out floor);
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
                float shine = Mathf.Max(lit * 0.75f, bright), rise = 0.5f * lift, far = (floor - o).Length;
                Vector3 top = new Vector3(floor.X, floor.Y, (far - rearAt) * rise), foot = top - new Vector3(dir.X, dir.Y, rise).normalized * StaffLength;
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
        /// (0 cold steel blue, 1 white gold); `bright` is a flare over it (the Slam, the Lighthouse).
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
        void DrawStaffGhost(V2 o, float aim, QuarterstaffMotion.Pose m, float reach, float a)
        {
            V2 floor, head = StaffLantern(o, aim, m, reach, out floor);
            V2 dir = (head - o).Normalized();
            Line(head - dir * StaffLength * (1f - 0.42f * m.Lift), head, 5f, StaffSteel.WithAlpha(a));
            Circle(head, 8f, StaffGold.WithAlpha(a * 1.2f), 10);
        }

        /// The ribbon of light the lantern leaves while a sweep can hit: a fading sheet toward the body, a tapered gold band
        /// along the lantern's path and a white-hot core, sampled back along the motion so it curves with it.
        void DrawStaffTrail(V2 o, float aim, QuarterstaffMotion.Step s, float c, float reach)
        {
            const int N = 18;
            const float Back = 0.012f;
            float fade = 1f - Mathf.Clamp01((c / s.Dur - s.Hot1) / 0.08f);
            V2 pTip = default(V2), pIn = default(V2);
            bool have = false;
            for (int i = 0; i <= N; i++)
            {
                float ci = c - i * Back, k = ci / s.Dur;
                if (ci < 0f || k < s.Hot0 - 0.05f)
                    break;
                V2 floor, tip = StaffLantern(o, aim, QuarterstaffMotion.At(s, ci), reach, out floor), inner = o + (tip - o) * 0.42f;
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
                if (ci < s.Dur * s.Hot0)
                    break;
                V2 floor, at = StaffLantern(o, aim, QuarterstaffMotion.At(s, ci), reach, out floor);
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
        void DrawSlamWindup(Player p, Effect fx, V2 o, float aim, float c)
        {
            float land = StaffLandAt(3);
            if (c >= land)
                return;
            float k = c / land;
            V2 at = o + V2.FromAngle(aim) * Game.StaffSlamAt;
            float R = game.SlamRadiusOf(p), a = SSmooth((k - 0.15f) / 0.6f);
            if (a > 0f)
            {
                // the telegraph: a soft ring closing to the real size, ticks turning round it
                float r = R * (0.7f + 0.3f * SEase(k));
                Arc(at, r, 2.2f, StaffGold.WithAlpha(0.5f * a), 48);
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
            var m = QuarterstaffMotion.At(QuarterstaffMotion.Steps[2], c);
            V2 floor, head = StaffLantern(o, aim, m, p.Weapon.Reach, out floor);
            for (int i = 0; i < 10; i++)
            {
                float u = Mathf.Repeat(k * 1.6f + i * 0.1f, 1f), ang = i * 2.39f + k * 7f;
                V2 mo = head + V2.FromAngle(ang + u * 2.2f) * (46f * (1f - u));
                float al = Mathf.Sin(u * MathX.Pi) * SSmooth(k / 0.3f);
                GlowDisc(mo, 6f, StaffGold, 0.55f * al);
                Circle(mo, 1.2f, StaffHot.WithAlpha(al), 6);
            }
        }

        // --- the floor: the Slam's mark and the Lighthouse's runes -------------------------------------------------------

        /// Under the bodies (from DrawArenaContents): each Slam's fissures, scar, dust and chips; each Lighthouse's ring of
        /// runes; a ring under your feet when Radiance is full.
        void DrawStaffFloor(float t)
        {
            if (!fxOn)
                return;
            staffGone.Clear();
            foreach (var kv in staffImpacts)
                if (kv.Key.T >= kv.Key.Dur || !game.Effects.Contains(kv.Key))
                    staffGone.Add(kv.Key);
            foreach (var g in staffGone)
                staffImpacts.Remove(g);
            foreach (var fx in game.Effects)
            {
                if (fx.T >= fx.Dur)
                    continue;
                if (fx.Kind == FxKind.StaffStep && Mathf.RoundToInt(fx.Radius) % 10 == 3)
                {
                    float age = fx.T - StaffLandAt(3);
                    if (age < 0f)
                        continue;
                    Player owner;
                    game.Players.TryGetValue(Mathf.RoundToInt(fx.Radius) / 10, out owner);
                    V2 at;
                    if (!staffImpacts.TryGetValue(fx, out at))
                    {
                        V2 from = owner != null ? owner.Disp : fx.Pos;
                        at = from + (fx.Pos2 - fx.Pos).Normalized() * Game.StaffSlamAt;
                        staffImpacts[fx] = at;
                    }
                    float R = owner != null ? game.SlamRadiusOf(owner) : Game.StaffSlamRadius;
                    DrawSlamFloor(at, R, age, (uint)(Mathf.RoundToInt(fx.Pos.X * 13f + fx.Pos.Y * 7f) + fx.GetHashCode()));
                }
                else if (fx.Kind == FxKind.StaffBeam)
                {
                    Player owner;
                    if (game.Players.TryGetValue(Mathf.RoundToInt(fx.Radius), out owner))
                        DrawBeamRunes(owner.Disp, fx.T, t);
                }
            }
            foreach (var p in game.Players.Values)
                if (p.Weapon.Id == WeaponId.Quarterstaff && !p.Downed && p.Radiance >= Game.RadianceMax && !p.StaffBeam)
                {
                    float pulse = 0.5f + 0.5f * Mathf.Sin(t * 4f);
                    Arc(p.Disp, 26f + 3f * pulse, 1.6f, StaffGold.WithAlpha(0.35f + 0.25f * pulse), 36);
                    GradDisc(p.Disp, 30f, StaffGold.WithAlpha(0.08f), StaffGold.WithAlpha(0f), 20);
                }
        }

        /// One Slam's mark `age` seconds after it landed: the scar and crater, the fissures, chips of stone and the dust ring.
        void DrawSlamFloor(V2 c, float R, float age, uint seed)
        {
            float fade = 1f - Mathf.Clamp01((age - (Game.StaffSlamLinger - 0.5f)) / 0.5f);
            if (fade <= 0f)
                return;
            float heat = 1f - Mathf.Clamp01((age - 0.06f) / 1.05f), grow = SEase(age / 0.14f);
            // the scar and the crater's rim of rubble
            GradDisc(c, R * 0.42f, StaffScar.WithAlpha(0.55f * fade), StaffScar.WithAlpha(0f), 24);
            GradDisc(c, R * 0.2f, StaffScar.WithAlpha(0.7f * fade), StaffScar.WithAlpha(0.2f * fade), 16);
            uint r = seed;
            for (int i = 0; i < 12; i++)
            {
                float ang = i * MathX.Tau / 12f + Rand01(ref r) * 0.4f, d = R * (0.17f + 0.1f * Rand01(ref r)), sz = 2.4f + 2.6f * Rand01(ref r);
                DrawStaffChip(c + V2.FromAngle(ang) * d, sz, Rand01(ref r) * MathX.Tau, fade, 0f);
            }
            // the fissures: branching cracks of light, tapered, growing out fast and cooling slowly
            r = seed * 2654435761u + 1u;
            for (int i = 0; i < 9; i++)
            {
                float ang = i * MathX.Tau / 9f + (Rand01(ref r) - 0.5f) * 0.5f, len = R * (0.6f + 0.42f * Rand01(ref r)), w0 = 5.5f + 2.5f * Rand01(ref r);
                bool branch = Rand01(ref r) < 0.65f;
                float bSide = Rand01(ref r) < 0.5f ? -1f : 1f, bAng = 0.45f + 0.4f * Rand01(ref r);
                DrawFissure(c + V2.FromAngle(ang) * R * 0.1f, ang, len * grow, w0, 6, ref r, heat, fade, branch ? 2 : -1, bSide * bAng);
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

        readonly List<V2> fissurePts = new List<V2>();
        readonly List<float> fissureW = new List<float>();

        /// One fissure from `a` along `ang`: `n` jittered segments, a dark tapered gash with a seam of cooling light down it
        /// (the whole gash first, then the whole seam, so the joints don't show). Branch >= 0: a smaller crack splits off at
        /// that segment, `bAng` off the line.
        void DrawFissure(V2 a, float ang, float len, float w0, int n, ref uint r, float heat, float fade, int branch, float bAng)
        {
            if (len < 2f)
                return;
            float seg = len / n;
            int start = fissurePts.Count;
            fissurePts.Add(a);
            fissureW.Add(w0);
            V2 prev = a, branchAt = a;
            float branchAng = ang, branchW = 0f;
            for (int j = 0; j < n; j++)
            {
                ang += (Rand01(ref r) - 0.5f) * 0.6f;
                prev = prev + V2.FromAngle(ang) * seg;
                fissurePts.Add(prev);
                fissureW.Add(w0 * (1f - (j + 1f) / n));
                if (j == branch)
                {
                    branchAt = prev;
                    branchAng = ang + bAng;
                    branchW = w0 * (1f - (j + 1f) / n) * 0.75f;
                }
            }
            int end = fissurePts.Count;
            for (int j = start; j + 1 < end; j++)
                StaffGash(fissurePts[j], fissurePts[j + 1], fissureW[j] + 2.6f, fissureW[j + 1] + 2.2f, StaffScar.WithAlpha(0.75f * fade));
            for (int j = start; j + 1 < end; j++)
            {
                float u = (float)(j - start) / n;
                Rgba col = heat > 0.01f ? StaffHeat(heat * (1f - 0.35f * u)).WithAlpha(Mathf.Min(1f, 1.3f * heat) * fade) : new Rgba(0.02f, 0.015f, 0.01f, 0.8f * fade);
                StaffGash(fissurePts[j], fissurePts[j + 1], fissureW[j] * (heat > 0.01f ? 0.55f : 0.4f), fissureW[j + 1] * (heat > 0.01f ? 0.55f : 0.4f), col);
            }
            fissurePts.RemoveRange(start, end - start);
            fissureW.RemoveRange(start, end - start);
            if (branch >= 0)
            {
                uint rb = r * 747796405u + 1u;
                DrawFissure(branchAt, branchAng, len * 0.42f, branchW, 3, ref rb, heat * 0.85f, fade, -1, 0f);
            }
        }

        /// A tapered strip from a (half-width wa) to b (wb), its ends rounded off so the joints don't show.
        void StaffGash(V2 a, V2 b, float wa, float wb, Rgba col)
        {
            V2 d = b - a;
            if (d.IsZero)
                return;
            V2 n = d.Normalized().Orthogonal();
            wa *= 0.5f; wb *= 0.5f;
            VTri(a + n * wa, col, b + n * wb, col, b - n * wb, col);
            VTri(a + n * wa, col, b - n * wb, col, a - n * wa, col);
            if (wa > 0.8f)
                Circle(a, wa, col, 8);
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

        /// The Lighthouse's ring of runes under its owner: two rings, ticks, and three diamonds turning, fading in with the plant.
        void DrawBeamRunes(V2 o, float c, float t)
        {
            float a = SSmooth(c / Game.LhPlant) * (1f - SSmooth((c - Game.LhPlant - Game.LhTime) / Game.LhRecover));
            if (a <= 0f)
                return;
            GradDisc(o, 46f, StaffGold.WithAlpha(0.14f * a), StaffGold.WithAlpha(0f), 28);
            Arc(o, 34f, 1.8f, StaffGold.WithAlpha(0.6f * a), 40);
            Arc(o, 42f, 1.2f, StaffGold.WithAlpha(0.35f * a), 44);
            for (int i = 0; i < 16; i++)
            {
                V2 d = V2.FromAngle(i * MathX.Tau / 16f - t * 0.6f);
                Line(o + d * 35.5f, o + d * (i % 4 == 0 ? 41f : 38.5f), i % 4 == 0 ? 2f : 1.2f, StaffGold.WithAlpha(0.6f * a));
            }
            for (int i = 0; i < 3; i++)
            {
                V2 at = o + V2.FromAngle(t * 1.1f + i * MathX.Tau / 3f) * 38f;
                Polygon(at, 4.2f, 4, t * 1.1f + i * MathX.Tau / 3f, StaffIronDark.WithAlpha(0.8f * a));
                Polygon(at, 3f, 4, t * 1.1f + i * MathX.Tau / 3f, StaffHot.WithAlpha(0.9f * a));
            }
        }

        // --- the glow pass: the Slam's light and the Lighthouse's beam -----------------------------------------------------

        /// Everything of the Quarterstaff that glows, from DrawGlowPass (Juice.cs).
        void DrawStaffGlow()
        {
            foreach (var fx in game.Effects)
            {
                if (fx.T >= fx.Dur)
                    continue;
                if (fx.Kind == FxKind.StaffStep && Mathf.RoundToInt(fx.Radius) % 10 == 3)
                {
                    float age = fx.T - StaffLandAt(3);
                    V2 at;
                    if (age < 0f || !staffImpacts.TryGetValue(fx, out at))
                        continue;
                    Player owner;
                    game.Players.TryGetValue(Mathf.RoundToInt(fx.Radius) / 10, out owner);
                    float R = owner != null ? game.SlamRadiusOf(owner) : Game.StaffSlamRadius;
                    DrawSlamLight(at, R, age, owner != null ? owner.Disp : fx.Pos, (uint)fx.GetHashCode());
                }
                else if (fx.Kind == FxKind.StaffBeam)
                {
                    Player owner;
                    if (game.Players.TryGetValue(Mathf.RoundToInt(fx.Radius), out owner) && !owner.Downed)
                        DrawBeamLight(owner, fx);
                }
            }
        }

        /// The Slam's light: the flash and its star of rays, the shockwave's bright band, the fissures' glow, the heal pulse.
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

        /// The Lighthouse's beam: haze, cone, core, god rays, motes in the light, the flare at the lantern, and the light on
        /// whatever stands in it.
        void DrawBeamLight(Player p, Effect fx)
        {
            float c = fx.T, on = c - Game.LhPlant, t = Time.time;
            if (on < 0f)
            {
                // the lantern catching as the staff goes up
                var mp = QuarterstaffMotion.BeamAt(c, Game.LhPlant, Game.LhTime, Game.LhRecover);
                V2 fl, hd = StaffLantern(p.Disp, StaffBeamAimOf(p, fx), mp, p.Weapon.Reach, out fl);
                GlowDisc(hd, 40f * SSmooth(c / Game.LhPlant), StaffGold, 0.6f);
                return;
            }
            float end = Game.LhTime;
            float env = SEase(on / 0.12f) * (1f - SSmooth((on - end + 0.15f) / 0.3f));
            if (env <= 0.005f)
                return;
            float aim = StaffBeamAimOf(p, fx), L = Game.LhLength * SEase(on / 0.14f);
            var m = QuarterstaffMotion.BeamAt(c, Game.LhPlant, Game.LhTime, Game.LhRecover);
            V2 floor, head = StaffLantern(p.Disp, aim, m, p.Weapon.Reach, out floor);
            V2 dir = V2.FromAngle(aim), side = dir.Orthogonal();
            float tanH = Mathf.Tan(Game.LhHalf), flick = 0.94f + 0.06f * Mathf.Sin(t * 23f) * Mathf.Sin(t * 9.1f + 1f);
            System.Func<float, float> half = d => Game.LhNear + d * tanH;
            // the cone in three widths: haze, body, core; each soft at its edges and fading along its length
            StaffCone(head, dir, side, L, d => half(d) * 1.7f, StaffGold, 0.1f * env * flick, 0.2f);
            StaffCone(head, dir, side, L, half, StaffGold, 0.34f * env * flick, 0.45f);
            StaffCone(head, dir, side, L * 0.96f, d => 3.5f + d * tanH * 0.32f, StaffHot, 0.75f * env * flick, 0.7f);
            // god rays drifting across it
            for (int i = 0; i < 7; i++)
            {
                float off = Mathf.Sin(t * (0.5f + i * 0.13f) + i * 1.9f) * 0.8f, len = L * (0.55f + 0.4f * Mathf.Abs(Mathf.Sin(i * 2.3f + t * 0.4f)));
                V2 rd = V2.FromAngle(aim + off * Game.LhHalf);
                float a = (0.18f + 0.14f * Mathf.Sin(t * 2.1f + i * 1.3f)) * env;
                SoftLineFade(head, head + rd * len, 7f + 5f * (i % 3), StaffHot.WithAlpha(a), StaffGold.WithAlpha(0f));
            }
            // dust motes caught in the light, carried slowly outward
            for (int i = 0; i < 30; i++)
            {
                float hs = Mathf.Repeat(Mathf.Sin(i * 12.9898f) * 43758.5453f, 1f), hs2 = Mathf.Repeat(Mathf.Sin(i * 78.233f) * 12543.12f, 1f);
                float d = Mathf.Repeat(hs + t * (0.04f + 0.05f * hs2), 1f) * L;
                float across = (hs2 - 0.5f) * 1.7f * half(d) + Mathf.Sin(t * 1.3f + i) * 3f;
                V2 at = head + dir * d + side * across;
                float tw = 0.5f + 0.5f * Mathf.Sin(t * (3f + hs * 4f) + i), a = env * tw * (1f - d / Mathf.Max(1f, L)) * Mathf.Clamp01(d / 30f);
                GlowDisc(at, 4f + 3f * hs2, StaffHot, 0.55f * a);
            }
            // the far end: the light pooling where it gives out
            GlowDisc(head + dir * L * 0.92f, half(L) * 0.9f, StaffGold, 0.16f * env);
            // the flare at the lantern: a glow, a cross of spikes turning slowly, a streak across the beam
            GlowDisc(head, 46f, StaffGold, 0.6f * env * flick);
            GlowDisc(head, 16f, StaffHot, 0.95f * env);
            for (int i = 0; i < 4; i++)
            {
                V2 sd = V2.FromAngle(t * 0.5f + i * MathX.Pi / 2f);
                float sl = (i % 2 == 0 ? 34f : 22f) * env;
                SoftLineFade(head, head + sd * sl, 4f, StaffHot.WithAlpha(0.8f * env), StaffHot.WithAlpha(0f));
            }
            SoftLineFade(head, head + side * 60f * env, 3f, StaffHot.WithAlpha(0.45f * env), StaffGold.WithAlpha(0f));
            SoftLineFade(head, head - side * 60f * env, 3f, StaffHot.WithAlpha(0.45f * env), StaffGold.WithAlpha(0f));
            // what stands in it: enemies burn, allies glow green
            foreach (var e in game.Enemies.Values)
            {
                float along;
                if (e.Hp <= 0f || !Game.InLighthouse(p.Pos, aim, e.Pos, e.Radius, out along) || along > L)
                    continue;
                float pulse = 0.6f + 0.4f * Mathf.Sin(t * 18f + e.Id);
                GlowDisc(e.Pos, e.Radius * 2.2f, StaffAmber, 0.45f * env * pulse);
                GlowDisc(e.Pos - dir * e.Radius * 0.6f, e.Radius * 0.9f, StaffHot, 0.6f * env);
                for (int k = 0; k < 3; k++)
                {
                    float u = Mathf.Repeat(t * 2.2f + k / 3f + e.Id * 0.37f, 1f);
                    V2 sp = e.Pos + V2.FromAngle(aim + MathX.Pi + (k - 1) * 0.9f + Mathf.Sin(e.Id + k) * 0.3f) * (e.Radius + 14f * u) + new V2(0f, -10f * u);
                    GlowDisc(sp, 4f, StaffAmber, 0.8f * (1f - u) * env);
                }
            }
            foreach (var q in game.Players.Values)
            {
                float along;
                if (q.Id == p.Id || q.Downed || !Game.InLighthouse(p.Pos, aim, q.Pos, q.Def.BodyR, out along) || along > L)
                    continue;
                GlowDisc(q.Disp, 34f, StaffHealCol, 0.4f * env);
                for (int k = 0; k < 4; k++)
                {
                    float u = Mathf.Repeat(t * 0.9f + k * 0.25f + q.Id * 0.2f, 1f);
                    V2 at = q.Disp + new V2(Mathf.Sin(k * 2.1f + t) * 12f, -8f - 26f * u);
                    float a = Mathf.Sin(u * MathX.Pi) * env;
                    GlowDisc(at, 6f, StaffHealCol, 0.6f * a);
                    Line(at - new V2(2.5f, 0f), at + new V2(2.5f, 0f), 1.4f, StaffHealCol.WithAlpha(a));
                    Line(at - new V2(0f, 2.5f), at + new V2(0f, 2.5f), 1.4f, StaffHealCol.WithAlpha(a));
                }
            }
        }

        /// A cone of light from `o` along `dir`, `L` long, half as wide as `half(distance)`: brightest down its middle and near
        /// the lantern, clear at its sides and fading toward its end (`keep` of the brightness is left at the far end).
        void StaffCone(V2 o, V2 dir, V2 side, float L, System.Func<float, float> half, Rgba col, float a, float keep)
        {
            const int N = 14;
            Rgba z = col.WithAlpha(0f);
            for (int i = 0; i < N; i++)
            {
                float d0 = L * i / N, d1 = L * (i + 1) / N;
                float f0 = Mathf.Lerp(1f, keep, (float)i / N) * (1f - Mathf.Pow((float)i / N, 6f)), f1 = Mathf.Lerp(1f, keep, (i + 1f) / N) * (1f - Mathf.Pow((i + 1f) / N, 6f));
                V2 c0 = o + dir * d0, c1 = o + dir * d1;
                float h0 = half(d0), h1 = half(d1);
                Rgba m0 = col.WithAlpha(a * f0), m1 = col.WithAlpha(a * f1), q0 = col.WithAlpha(a * f0 * 0.45f), q1 = col.WithAlpha(a * f1 * 0.45f);
                // middle to half way out (bright), half way out to the edge (soft), both sides
                for (int sgn = -1; sgn <= 1; sgn += 2)
                {
                    V2 i0 = c0 + side * (sgn * h0 * 0.5f), i1 = c1 + side * (sgn * h1 * 0.5f), e0 = c0 + side * (sgn * h0), e1 = c1 + side * (sgn * h1);
                    VTri(c0, m0, c1, m1, i1, q1);
                    VTri(c0, m0, i1, q1, i0, q0);
                    VTri(i0, q0, i1, q1, e1, z);
                    VTri(i0, q0, e1, z, e0, z);
                }
            }
        }

        // --- Radiance ---------------------------------------------------------------------------------------------------

        /// Five diamonds behind you, each a fifth of the gauge, filling from the middle out; all five pulse when it's full.
        void DrawStaffPips(Player p)
        {
            if (!fxOn || p.Downed || p.Radiance == 0 && !p.StaffBeam)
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
                Polygon(c, 5.6f, 4, 0f, StaffIronDark.WithAlpha(0.85f));
                Polygon(c, 4.4f, 4, 0f, new Rgba(1f, 1f, 1f, 0.12f));
                if (fill > 0f)
                    Polygon(c, 4.4f * Mathf.Sqrt(fill), 4, 0f, (full ? StaffGold.Mix(StaffHot, pulse) : StaffGold).WithAlpha(0.6f + 0.4f * fill));
            }
        }
    }
}
