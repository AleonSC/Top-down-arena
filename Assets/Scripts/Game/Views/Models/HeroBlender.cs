using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The players made in Blender (Docs/BlenderModels.md, "The heroes"; Tools/Blender/heroes.py: a model a class, its three roles in it) in the
    /// 3D view, in place of the figures built in code (SculptedPlayers.cs), with their hands in the same places. F1, World: Blender heroes switches
    /// between the two. Every class has the same groups (hero_kit.py), so one pose does for all: BmHero.
    public partial class ArenaApp
    {
        static bool heroBlenderRead, heroBlender;

        internal static bool HeroBlender
        {
            get
            {
                if (!heroBlenderRead)
                {
                    heroBlenderRead = true;
                    heroBlender = PlayerPrefs.GetInt("hero_blender", 1) != 0;
                }
                return heroBlender;
            }
            set
            {
                heroBlenderRead = true;
                heroBlender = value;
                PlayerPrefs.SetInt("hero_blender", value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        static readonly string[] HeroNames = System.Array.ConvertAll(System.Enum.GetNames(typeof(Kit)), k => "Hero" + k);
        static readonly float[] HeroWide = { 1.2f, 1f, 0.94f };  // a role's build (hero_kit.py's WD)

        /// The class's model; null: none, or switched off (its figure built in code then).
        static BmModel HeroOf(Kit kit) => HeroBlender ? BmModel.Get(HeroNames[(int)kit]) : null;

        // Which way each hand's thumb points while this figure is drawn (along what it holds, away from its butt)
        Vector3 heroRodR = Vector3.right, heroRodL = Vector3.right, heroElbowR;  // (and which way its right elbow points; zero: down and out)
        float heroBrace;  // 0-1: braced behind a drawn bow (hips low and back over the rear foot, chest up, the jaw to the string)
        const float FloatTip = 2.4f;
        float heroTwist = float.NaN;  // how far the chest is turned; NaN: by what its hands do

        /// The whole figure posed, in model units (MsHero's); false: none made in Blender.
        bool BmHero(Player p, int role, Vector3 rh, Vector3 lh, bool arms, bool pads, float t)
        {
            var m = HeroOf(p.Kit);
            if (m == null)
                return false;
            bool plate = arms && BkHands(p, ref rh, ref lh);  // (on the Bulwark Barrier, BulwarkMoves.cs)
            bmM = m; bmLv = BmLevel;
            bmTint = Rgba.White; bmHot = default(Rgba); bmRoot = BmBone.Root;
            var cg = CgOf(p);  // (an ability anyone can hold: the whole torso goes with its gesture; SharedCasts.cs)
            if (cg != null)
                bmRoot = CgRoot(cg);
            bmRoot = MtBody(p, bmRoot);  // (rocked by what's on its shoulder: MountMoves.cs)
            var g = HeroGroups[role];
            Rgba RC = p.Def.Color;
            float wd = HeroWide[role], thick = role == 0 ? 1.14f : 1f;
            bool robed = m.Has(g.Skirt), floats = Floats(p);  // (floating, not walking: Footsteps.cs)

            // how it stands: leaning into its run, turned a little by what its hands do
            var walk = drawingStatue ? null : WalkOf(p);  // (its feet, where they are on the floor: Footsteps.cs; a statue stands: PossessLook.cs)
            float swing = 0f, amt = 0f, legs = 0f, rise = 0f, tip = floats ? FloatTip : 1f;  // (tip: how much further it leans the way it goes)
            V2 mv = new V2(1f, 0f);
            if (walk != null)
            {
                swing = walk.Swing; amt = Mathf.Clamp01(walk.Pace * HeroUnit(p) / FeelWalkRef); legs = walk.Legs;
                rise = Mathf.Lerp(1f, 2.7f, walk.Run) * walk.Rise - 0.7f * walk.Going;  // (up between two steps, down onto each foot)
                V2 dir = V2.FromAngle(walk.Heading);
                mv = new V2(dir.Dot(mDir), dir.Dot(mSide));
            }
            float bob = rise * (robed ? 0.7f : 1f), breath = 0.3f * Mathf.Sin(t * 2.2f + p.Id), turned = legs * 0.35f;  // (turned: how much of its legs' turn its hips take)
            var body = WpBodyOf(p.Id);
            float twist = arms ? Mathf.Clamp((lh.x - rh.x) * 0.018f, -0.3f, 0.3f) : HeroSwing(body), lean = 0.03f + 0.10f * tip * mv.X * amt;
            if (!float.IsNaN(heroTwist))
                twist = heroTwist;
            bob -= BowCrouch * heroBrace; lean -= 0.05f * heroBrace;
            var cm = CmOf(p);  // (an Elementalist casting: SpellMoves.cs; over its walk, not in place of it)
            float cmBend = 0f, cmSide = 0f, cmUp = 0f, cmFeet = 0f;
            if (cm != null)
            {
                twist = cm.Now[KtTwist] * Mathf.Deg2Rad; cmBend = cm.Now[KtLean] * Mathf.Deg2Rad; cmSide = cm.Now[KtSide] * Mathf.Deg2Rad; cmUp = cm.Now[CmHead] * Mathf.Deg2Rad;
                lean += 0.6f * cmBend; bob -= cm.Now[KtCrouch]; cmFeet = cm.Step * (1f - amt);
            }
            if (sdOn)
            {
                bob = bob * sdPose.Bob - sdPose.Crouch; lean = lean * (0.4f + 0.6f * sdPose.Sway) + sdPose.Lean;  // (SoldierPose3D.cs)
            }
            float step = SwingLunge(p, out int stepOn) * (1f - 0.6f * amt);  // (into a swing: a foot forward, the hips low behind it, the chest over it; Bodies.cs)
            lean += 0.2f * step; bob -= 1.8f * step;
            float tuck = DodgeTuck(p);  // (rolling, flipping or bounding: DodgeLook.cs)
            lean += 0.75f * tuck; bob -= 2f * tuck;
            V2 pull = FlailPull(p);  // (leaning back against a swung heart: HeartFlailLook.cs)
            float pullOn = pull.Dot(mDir), pullSide = pull.Dot(mSide);
            lean -= 0.34f * pullOn; bob -= 1.6f * pull.Length;
            var hips = bmRoot.Turn(V3(0f, 0f, 17.5f), 0.04f * tip * mv.X * amt + 0.05f * step + 0.4f * cmBend, twist * (0.35f + 0.25f * step) + 0.10f * swing * amt + turned, -0.06f * tip * mv.Y * amt + 0.16f * pullSide - cmSide, V3(3.6f * step - 1.8f * pullOn - 1.3f * heroBrace, -1.8f * pullSide, bob));
            var chest = hips.Turn(V3(0f, 0f, 18.5f), lean, twist * 0.65f - 0.14f * swing * amt - turned, 0.2f * pullSide, V3(0f, 0f, breath));
            var head = chest.Turn(V3(0f, 0f, 36f), -lean * 0.8f - 0.3f * cmBend - cmUp, -twist, 0.04f * mv.Y * amt + 0.13f * heroBrace + 0.7f * cmSide);
            if (sdOn)
            {
                var q = sdPose;
                hips = bmRoot.Turn(V3(0f, 0f, 17.5f), 0.35f * lean, twist * 0.35f + 0.10f * swing * amt + turned, -0.06f * tip * mv.Y * amt, V3(-q.Back, 0f, bob));
                chest = hips.Turn(V3(0f, 0f, 18.5f), lean, twist * 0.65f - (0.10f + 0.14f * q.Sway) * swing * amt - turned, 0f, V3(0f, 0f, breath));
                head = chest.Turn(V3(0f, 0f, 36f), -lean * 1.2f + q.Nod, -twist + q.Look + 0.14f * q.Sway * swing * amt, -q.Tilt, q.Head);
            }
            var kt = KtOf(p);  // (the Katana's moves: KatanaMoves.cs)
            float ktLegs = kt == null || !kt.Stepped ? 0f : kt.LegsOn * (1f - Mathf.Clamp01((KtClock - kt.At - kt.Legs) / 0.12f));
            if (kt != null && kt.Walks)
                ktLegs *= 1f - 0.85f * amt;  // (its feet keep walking)
            if (kt != null)
                ktLegs = Mathf.Max(ktLegs, kt.Stand * (1f - 0.85f * amt));  // (a cast: KnightCasts.cs)
            if (kt != null)
            {
                float bend = kt.Now[KtLean] * Mathf.Deg2Rad, turn = kt.Now[KtTwist] * Mathf.Deg2Rad, loose = kt.Loose, sway = loose * swing * amt;
                float look = kt.Heads ? kt.Now[TmBlade] * Mathf.Deg2Rad : 0f, up = kt.Heads ? kt.Now[TmBlade + 1] * Mathf.Deg2Rad : 0f;
                lean = 0.5f * bend + (0.05f + 0.05f * loose) * mv.X * amt;
                hips = bmRoot.Turn(V3(0f, 0f, 17.5f), 0.5f * bend + 0.04f * loose * mv.X * amt, 0.7f * turn + 0.10f * sway + loose * turned, -kt.Now[KtSide] * Mathf.Deg2Rad - 0.06f * loose * mv.Y * amt, V3(0f, 0f, bob * (1f - ktLegs) - kt.Now[KtCrouch]));
                chest = hips.Turn(V3(0f, 0f, 18.5f), lean, 0.3f * turn - 0.14f * sway - loose * turned, 0f, V3(0f, 0f, breath));
                head = chest.Turn(V3(0f, 0f, 36f), -bend * 0.75f - up, -turn * 0.85f + look, kt.Now[KtSide] * 0.7f * Mathf.Deg2Rad);
                kt.Head = head;
            }

            // legs
            RobeLegs(thick);
            for (int s = -1; s <= 1; s += 2)
            {
                float gap = (robed ? 4.2f : 5.2f) * wd, toes = s * WalkMotion.Splay, heel = 0f;
                Vector3 foot = V3(-0.4f, s * gap * 1.12f, 3.7f);
                if (floats)
                {
                    float back = s > 0 ? 0f : 1f;  // (they hang, toes down, the left one a little behind; gliding, both trail)
                    foot = V3(-1.5f - 3f * back - 6f * mv.X * amt + 0.5f * Mathf.Sin(t * 1.3f + p.Id + back), s * gap * 0.75f - 5f * mv.Y * amt, 4.6f + 1.6f * back + 1.2f * amt);
                    heel = 0.65f + 0.2f * back + 0.3f * amt * Mathf.Max(0f, mv.X);
                }
                else if (walk != null)
                {
                    int i = s > 0 ? 1 : 0;
                    V2 at = (p.Disp - mO + walk.Foot[i]) / mU;
                    toes = MathX.WrapPi(walk.Toes[i] - mDir.Angle); heel = walk.Heel[i] * (1f - tuck) * (robed ? 0.55f : 1f);  // (a robe is walked in, not kicked up)
                    float ball = heel > 0f ? 4f : -2f;  // (rolling over the ball of the foot, or its heel)
                    foot = V3(at.Dot(mDir) + ball * (1f - Mathf.Cos(heel)) * Mathf.Cos(toes), at.Dot(mSide) + ball * (1f - Mathf.Cos(heel)) * Mathf.Sin(toes),
                        3.7f + walk.Up[i] * (robed ? 0.32f : 1f) + ball * Mathf.Sin(heel));
                }
                foot += V3((s == stepOn ? 9f : -5f) * step, s * 1.1f * step, 0f) + V3(5.5f - 1.5f * s, 0f, 8.5f) * tuck;
                if (kt != null)
                {
                    foot = Vector3.Lerp(foot, KtV(kt.Now, s > 0 ? KtFootR : KtFootL) + V3(0f, 0f, 3.7f), ktLegs);
                    toes = Mathf.Lerp(toes, s * (WalkMotion.Splay - 1.2f * kt.Knees), ktLegs); heel *= 1f - ktLegs;
                }
                else if (cmFeet > 0f)
                {
                    foot = Vector3.Lerp(foot, KtV(cm.Now, s > 0 ? KtFootR : KtFootL) + V3(0f, 0f, 3.7f), cmFeet);
                    toes = Mathf.Lerp(toes, s * WalkMotion.Splay, cmFeet); heel *= 1f - cmFeet;
                }
                if (sdOn && scFeet > 0f)  // (Slamfire's and Skeet's: ScatterMoves.cs; the Grenade Launcher's: NadeMoves.cs)
                {
                    foot = Vector3.Lerp(foot, (s > 0 ? scFootR : scFootL) + V3(0f, 0f, 3.7f), scFeet * (1f - amt)); heel *= 1f - scFeet * (1f - amt);
                }
                if (sdOn && sdMoveNow != null && sdPose.Feet > 0f)  // (a cast's own stance: SoldierCasts.cs)
                {
                    bool back = s > 0 != sdMirror;
                    float to = sdPose.Feet * (1f - amt), kneel = back ? sdMoveNow.HeelR : 0f;
                    Vector3 stand = back ? sdMoveNow.FootR : sdMoveNow.FootL;
                    foot = Vector3.Lerp(foot, V3(stand.x + 4f * (1f - Mathf.Cos(kneel)), sdMirror ? -stand.y : stand.y, 3.7f + 2.2f * Mathf.Sin(kneel)), to) + V3(0f, 0f, 6f * to * (1f - to));
                    toes = Mathf.Lerp(toes, s * (back ? 0.1f + sdMoveNow.ToesR : 0.1f), to); heel = Mathf.Lerp(heel, kneel, to);
                }
                if (cg != null && !floats)
                    foot += KtV(cg.Now, s > 0 ? KtFootR : KtFootL) * (1f - amt);
                foot += MtStep(p, s) * (1f - 0.7f * amt);
                float under = legs - turned, bend = legs + (0.16f + (kt == null ? 0f : kt.Knees)) * s;  // (its hips and knees go with its feet)
                Vector3 hip = hips.At(V3(-Mathf.Sin(under) * s * gap * 0.86f, Mathf.Cos(under) * s * gap * 0.86f, 16.8f)), ahead = V3(Mathf.Cos(bend), Mathf.Sin(bend), 0f), behind = V3(-Mathf.Cos(legs), -Mathf.Sin(legs), 0f);
                Vector3 knee = BmKnee(hip, foot, 7.3f, 7.3f, ahead);
                if (robed)
                    BmHang("shin", HeroSide(BmBone.Along(foot + (knee - foot).normalized * 7.4f, foot - knee, behind), s));
                else
                {
                    BmHang("thigh", HeroSide(BmBone.Along(hip, knee - hip, behind), s), 0f, thick, (knee - hip).magnitude / 7.3f / thick);
                    BmHang("shin", HeroSide(BmBone.Along(knee, foot - knee, behind), s), 0.2f, thick, (foot - knee).magnitude / 7.3f / thick);
                }
                Vector3 point = V3(Mathf.Cos(toes) * Mathf.Cos(heel), Mathf.Sin(toes) * Mathf.Cos(heel), -Mathf.Sin(heel)), up = V3(Mathf.Cos(toes) * Mathf.Sin(heel), Mathf.Sin(toes) * Mathf.Sin(heel), Mathf.Cos(heel));
                BmHang("foot", HeroSide(BmBone.Along(foot, point, up), s), 0.1f, thick);
                if (robed)
                    RobeLeg(knee, foot, point, up);
            }

            // the body and what it wears
            Vector3 trail = V3(-mv.X, -mv.Y, 0f) * ((floats ? 9f : 6f) * amt) + V3(0f, swing * amt * 2f, 0f);
            HeroBody("body", hips, lean, breath, wd);
            HeroBody(g.Gear, hips, lean, breath);
            if (p.Weapon != null && p.Weapon.Id == WeaponId.MendersBow)
                HeroBody("quiver", hips, lean, breath);
            if (HeroTrim(g.Trim, RC))
            {
                HeroBody(g.Trim, hips, lean, breath);
                bmTint = Rgba.White;
            }
            if (robed)
            {
                BmRobe(g.Skirt, g.SkirtT, RC, hips, V3(0f, 0f, 20f), trail * 0.8f + V3(-1.5f * amt, 0f, 0f), 0.5f + 0.7f * amt, t + p.Id);  // (round its legs: RobeLegs.cs)
                IaSkirt(p);  // (Ice Armor's, over it: IceArmorLook.cs)
            }
            if (m.Has(g.Cape))
            {
                Vector3 fly = trail * 1.3f + V3(-1f, 0f, 3.5f * amt * Mathf.Max(0f, mv.X));
                BmCloth(g.Cape, chest, V3(0f, 0f, 33f), fly, 0.6f + 1.2f * amt, t + p.Id, 1f, 0.8f, 0f, 1f);
                if (HeroTrim(g.CapeT, RC))
                {
                    BmCloth(g.CapeT, chest, V3(0f, 0f, 33f), fly, 0.6f + 1.2f * amt, t + p.Id, 1f, 0.8f, 0f, 1.3f);
                    bmTint = Rgba.White;
                }
            }

            // the shoulders, the arms to its hands (kept for a weapon that brings its own arms: WeaponBlender.cs)
            body.R = chest.At(V3(0f, 10.4f * wd, 31.5f)); body.L = chest.At(V3(0f, -10.4f * wd, 31.5f));
            body.At = mO; body.Thick = thick; body.Aim = mDir.Angle; body.Alpha = mAlpha; body.White = mWhite; body.Frame = DrawnFrame;
            body.Hips = hips; body.Head = head; body.Lean = lean; body.Wide = wd;
            pvJoin = p.Id + 1 + msGhost * 100000;
            HaFree(body, arms && !plate && figFree, ref rh, ref lh);  // (out of its own body: HeroArms.cs)
            CmPalms(p);  // (its hands open: SpellMoves.cs)
            WpFists(p);
            for (int s = 1; s >= -1; s -= 2)
            {
                Vector3 sh = chest.At(V3(0f, s * 10.4f * wd, 31.5f)), h = s > 0 ? rh : lh;
                float shrug = arms ? Mathf.Clamp((h.z - sh.z + 6f) / 14f, 0f, 1f) : 0f;
                if (plate)
                    h = WpReach(sh, h, (h - sh).normalized);
                if (arms)
                    BmHeroArm(s, body, h, s > 0 ? heroRodR : heroRodL);
                if (!pads)
                    continue;
                var pad = HeroSide(chest.Turn(V3(0f, s * 6f * wd, 33f), 0f, 0f, -s * 0.4f * shrug, V3(0f, 0f, 1.4f * shrug)), s);
                BmHang(g.Pad, pad, 0.6f);
                if (HeroTrim(g.PadT, RC))
                {
                    BmHang(g.PadT, pad, 0.6f);
                    bmTint = Rgba.White;
                }
            }

            IaWear(p, hips, chest, head, robed);  // (Ice Armor: IceArmorLook.cs)
            MtMachine(p, chest);  // (a Calling's shoulder mount: MountMoves.cs)
            if (arms)
                NjFingers(p, rh, lh);  // (a hand sign: NinjaMoves.cs)

            // the head, and what streams off it and the shoulders
            BmHang(g.Head, head, 0.2f);
            if (HeroTrim(g.HeadT, RC))
            {
                BmHang(g.HeadT, head, 0.2f);
                bmTint = Rgba.White;
            }
            BmStream(g.Stream, head, trail * 0.8f, 1f + 0.8f * amt, t + p.Id);
            if (HeroTrim(g.StreamT, RC))
            {
                BmStream(g.StreamT, head, trail * 0.8f, 1f + 0.8f * amt, t + p.Id);
                bmTint = Rgba.White;
            }
            BmStream(g.Scarf, chest, trail * 1.4f, 1.6f + amt, t + p.Id);
            if (HeroTrim(g.ScarfT, RC))
            {
                BmStream(g.ScarfT, chest, trail * 1.4f, 1.6f + amt, t + p.Id);
                bmTint = Rgba.White;
            }
            Vector3 brow = V3(0f, 0f, 47f);
            heroHalo = head.At(brow) - brow - V3(0f, 0f, bob + breath);  // (stooping, it goes with the head)
            MsHeroAura(p, p.Kit, role, bob + breath, t);
            heroHalo = Vector3.zero;
            return true;
        }

        WpBody WpBodyOf(int id)
        {
            if (!wpBodies.TryGetValue(id, out var b))
                wpBodies[id] = b = new WpBody();
            return b;
        }

        /// How far the chest turns after hands that swing a weapon of their own: where they were a frame ago.
        float HeroSwing(WpBody b)
        {
            if (DrawnFrame - b.Hands > 2)
                return 0f;
            Vector3 mid = (b.HandR + b.HandL) * 0.5f;
            return Mathf.Clamp((b.HandL.x - b.HandR.x) * 0.014f + 0.6f * Mathf.Atan2(mid.y, Mathf.Max(6f, mid.x + 6f)), -0.95f, 0.95f);
        }

        /// Its fists again, over a weapon that lies flat in them.
        bool BmHeroFists(Player p, Vector3 rh, Vector3 lh)
        {
            var m = HeroOf(p.Kit);
            if (m == null)
                return false;
            bmM = m; bmLv = BmLevel;
            bmTint = Rgba.White; bmHot = default(Rgba);
            var b = WpBodyOf(p.Id);
            CmPalms(p);
            WpFists(p);
            if (b.Free)
            {
                rh += b.GoR; lh += b.GoL;
            }
            BmHeroArm(1, b, rh, heroRodR, true);
            BmHeroArm(-1, b, lh, heroRodL, true);
            return true;
        }

        /// The names of a role's own groups.
        sealed class HeroGroup
        {
            public readonly string Gear, Trim, Head, HeadT, Pad, PadT, Skirt, SkirtT, Cape, CapeT, Stream, StreamT, Scarf, ScarfT;
            public HeroGroup(int r)
            {
                Gear = "gear" + r; Trim = "trim" + r; Head = "head" + r; HeadT = "headT" + r; Pad = "pad" + r; PadT = "padT" + r; Skirt = "skirt" + r; SkirtT = "skirtT" + r;
                Cape = "cape" + r; CapeT = "capeT" + r; Stream = "stream" + r; StreamT = "streamT" + r; Scarf = "scarf" + r; ScarfT = "scarfT" + r;
            }
        }
        static readonly HeroGroup[] HeroGroups = { new HeroGroup(0), new HeroGroup(1), new HeroGroup(2) };

        /// What is modelled for its right (+y), on its left.
        static BmBone HeroSide(BmBone b, int s) => s > 0 ? b : b.Mirror();

        /// Whether the class has that trim (white in its file); what's drawn next is in the role's colour.
        bool HeroTrim(string group, Rgba col)
        {
            if (!bmM.Has(group))
                return false;
            bmTint = col;
            return true;
        }

        /// A part of the torso: on the hips, bent forward from the waist by its weight, `wide` times as wide as it was made.
        void HeroBody(string group, BmBone hips, float lean, float breath, float wide = 1f)
        {
            if (!bmM.Has(group))
                return;
            bmO = hips.At(V3(0f, 0f, breath * 0.5f)); bmX = hips.X; bmY = hips.Y * wide; bmZ = hips.Z;
            bmBend = lean; bmBendX = 0f; bmBendZ = 18.5f;
            bmScale = 1f; bmWarp = null;
            BmDraw(bmM.Part(group, bmLv), 1f, 0f);
        }

        /// (Tools/Preview/ShotArms.cs: each arm as it is drawn: its side, the body, its shoulder, elbow and wrist, and where its hand is closed round what runs which way.)
        internal static System.Action<int, WpBody, Vector3, Vector3, Vector3, Vector3, Vector3> BmArmed;

        /// An arm from its shoulder to a hand closed at `at` round something that runs along `rod` (or open there: heroOpenR, heroOpenL): `s` 1 its right, -1 its left.
        void BmHeroArm(int s, WpBody b, Vector3 at, Vector3 rod, bool fistOnly = false)
        {
            float thick = b.Thick;
            Vector3 sh = s > 0 ? b.R : b.L, d = at - sh;
            if (d.magnitude > 28f)
                at = sh + d.normalized * 28f;
            d = d.normalized;
            Vector3 wrist = HaWrist(s, sh, at, rod, thick, out Vector3 across);
            float open = s > 0 ? heroOpenR : heroOpenL;
            bool palm = open > -0.5f && bmM.Has("palm");  // (an open hand: SpellMoves.cs)
            Vector3 back = Vector3.zero;
            if (palm)
            {
                CmOpen(open, d, s, out across, out back);
                wrist = at - (across * 0.75f + d * 0.25f).normalized * (3.3f * thick);
            }
            Vector3 bend = s > 0 && heroElbowR.sqrMagnitude > 0.01f ? heroElbowR : V3(-0.7f, s * 0.55f, -0.9f);
            float far = Mathf.Max(0.1f, (wrist - sh).magnitude), stretch = Mathf.Max(1f, far / 23.9f), half = 12f * stretch;
            if (!fistOnly)
                bend = HaElbow(s, b, sh, wrist, half, bend, msGhost == 0);
            Vector3 joint = BmKnee(sh, wrist, half, half, bend), up = (joint - sh).normalized, end = (wrist - joint).normalized;
            if (!fistOnly)
            {
                if (BmArmed != null && msGhost == 0)
                    BmArmed(s, b, sh, joint, wrist, at, rod);
                Vector3 fold = up * Vector3.Dot(end, up) - end;  // (away from the forearm: the elbow's side)
                BmPlace(sh, up, fold.sqrMagnitude > 0.01f ? fold.normalized : (bend - up * Vector3.Dot(bend, up)).normalized);
                if (s < 0)
                    bmY = -bmY;
                bmBend = Mathf.Acos(Mathf.Clamp(Vector3.Dot(up, end), -1f, 1f));
                bmBendX = 12f; bmBendZ = 0f; bmScale = thick;
                IaArm(s);
                BmDraw(bmM.Part("arm", bmLv), stretch / thick, 0f);
            }
            if (palm)
                BmHang("palm", HeroSide(BmBone.Along(at, across, Vector3.Cross(across, back) * s), s), 0.4f, thick);
            else
                BmHang(BmFist(bmM.Part("fist", bmLv), s > 0 ? heroWideR : heroWideL), HeroSide(BmBone.Along(at, across, rod), s), 0.4f, thick);
        }

        float heroWideR, heroWideL;  // how much wider than made the next arms' fists close (its units): round a thick grip (WpFists, ReadyStance.cs)
        readonly Dictionary<BmPart, BmPart[]> bmFists = new Dictionary<BmPart, BmPart[]>();

        /// The fist closed round something `wide` thicker than it was made for, in tenths: each corner that much further from the middle of the grip.
        BmPart BmFist(BmPart fist, float wide)
        {
            int k = Mathf.Clamp(Mathf.RoundToInt(wide * 10f), 0, 15);
            if (k == 0)
                return fist;
            if (!bmFists.TryGetValue(fist, out var made))
                bmFists[fist] = made = new BmPart[16];
            return made[k] ?? (made[k] = fist.Moved(v =>
            {
                float r = Mathf.Sqrt(v.x * v.x + v.y * v.y), to = r < 0.01f ? 1f : (r + k * 0.1f) / r;
                return new Vector3(v.x * to, v.y * to, v.z);
            }));
        }

        // A streamer hung on a bone: what BmStreamAt needs of it
        BmBone bmsOn;
        Vector3 bmsPull;
        float bmsWave, bmsT;
        System.Func<Vector3, float, Vector3> bmsWarp;

        /// Ribbons, a plume, a scarf: fast at one end, waving the more the further along, trailing by `pull`. Nothing when there is none.
        void BmStream(string group, BmBone on, Vector3 pull, float wave, float t, float bias = 0f)
        {
            if (!bmM.Has(group))
                return;
            bmsOn = on; bmsPull = pull; bmsWave = wave; bmsT = t;
            if (bmsWarp == null)
                bmsWarp = BmStreamAt;
            BmPlace(Vector3.zero, Vector3.right, Vector3.forward);
            bmWarp = bmsWarp;
            BmDraw(bmM.Part(group, bmLv), 1f, bias);
        }

        Vector3 BmStreamAt(Vector3 p, float w)
        {
            float side = p.y > 0f ? 0f : 1.7f;
            p.y += Mathf.Sin(bmsT * 6f - w * 4.5f + side) * bmsWave * 2f * w;
            p.z += Mathf.Sin(bmsT * 5f - w * 4f + side * 2f) * bmsWave * w;
            Vector3 v = bmsOn.At(p) + bmsPull * (w * w);
            v.z = Mathf.Max(0.6f, v.z);
            return v;
        }
    }
}
