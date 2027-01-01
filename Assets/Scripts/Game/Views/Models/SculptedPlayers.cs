using UnityEngine;

namespace Arena
{
    /// The players as sculpted figures in the 3D view (Docs/Models3D.md step 5; the kit: Sculpt.cs), an edge in their role's colour:
    /// a body, legs that walk, arms to wherever the weapon's own pose puts its hands, and the class's head, all from one place (MsHero):
    ///   the Soldier and the Engineer   with their solid guns, sorted in with the body (Soldier3D.cs, Engineer3D.cs)
    ///   the other classes, and the Engineer's robot tools   round their weapon's raised drawing (ClassFigure.cs): the body goes first, or
    ///                                                last when it's facing away from the camera and hides what it holds
    /// The role shows in the build, the shoulders, the healer's stole and halo and the trim. First person keeps the older solids.
    /// Preview: `MODELSHEET=players[:Knight/Tank,Ninja/Dps/2]` (ShotModels.cs).
    public partial class ArenaApp
    {
        const float MsHeroU = 1.04f;   // a figure's unit in the model's (about 50 tall: 52 of the body's 18-unit radius)
        const float MsHeldZ = 24.5f;   // how high the hands hold a weapon, in the model's units

        bool PvHeroes => msOn && Pv3D;

        /// Start sculpting in the frame already set (mO, mDir, mSide, mAlpha, mWhite), `u` a unit. Then the solids, then MsEnd.
        void MsBeginHere(float u, Rgba edge)
        {
            float a = mAlpha, w = mWhite, ta = mTintA;
            V2 d = mDir, s = mSide;
            MsBegin(mO, 0f, u, edge);
            mDir = d; mSide = s; mAlpha = a; mWhite = w; mTintA = ta;
        }

        /// Whether the figure about to be built stands wholly outside the view (its weapon's reach kept): not built at all.
        bool MsHeroOff(V2 at, float r) => PvOffScreen(at.X - r * 5f, at.Y - r * 5f, 0f, at.X + r * 5f, at.Y + r * 5f, r * 4f);

        /// A key of its own for a player's kept triangles.
        int MsHeroKey(int id, int part) => MsHeroIds - id * 8 - part - msGhost * 600000;
        int msGhost;  // which of a player's fading copies is being drawn, 0 themselves (MoveFeel.cs): each is a figure of its own
        const int MsHeroIds = -100000;  // (theirs are this and under)

        /// MsAgain for a player's body: drawn as it was built a frame ago, it still tells its weapon where it stands now (WpFlush, WeaponBlender.cs).
        bool MsHeroAgain(int id, float aim, int pose)
        {
            if (!MsAgain(MsHeroKey(id, 0), aim, pose))
                return false;
            if (wpBodies.TryGetValue(id, out var b))
            {
                b.At = mO; b.Frame = DrawnFrame;
            }
            return true;
        }

        /// Its hands' places as a phase: moved, it's built again at once (MsAgain).
        static int MsHeroPose(Vector3 r, Vector3 l, bool arms) =>
            !arms ? -1 : Mathf.RoundToInt(r.x) + 64 * (Mathf.RoundToInt(r.y) + 64 * (Mathf.RoundToInt(l.x) + 64 * Mathf.RoundToInt(l.y)));

        static Rgba MsHeroEdge(Rgba role) => role.Mix(Rgba.White, 0.3f).WithAlpha(1f);

        /// The whole figure in model units (its hands `rh`, `lh` in them too, if it has its own arms). `tool`: its own weapon is held some other way.
        void MsHero(Player p, int role, Vector3 rh, Vector3 lh, bool arms, bool pads, float t)
        {
            if (BmHero(p, role, rh, lh, arms, pads, t))  // (made in Blender: HeroBlender.cs)
                return;
            var kit = p.Kit;
            ModelPal K = ModelPals[(int)kit];
            Rgba RC = p.Def.Color, metal = K.Base.Mix(MsSteel, 0.35f);
            float wd = role == 0 ? 1.2f : role == 1 ? 1f : 0.94f;
            M3Walk(p.Id, out float swing, out float amt, out V2 mv);
            float b, breath = Mathf.Sin(t * 2.2f + p.Id) * 0.35f;
            Rgba sleeve = K.Sleeve, cuff = K.Sleeve, hand = K.Glove;
            float cuffR = 2.5f;
            switch (kit)
            {
                case Kit.Soldier:
                    b = MsHeroLegs(swing, amt, mv, wd, K.Sleeve, K.Sleeve.Mix(K.Dark, 0.4f), new Rgba(0.15f, 0.16f, 0.14f), true) + breath;
                    MsSoldierBody(p, role, K, RC, wd, b);
                    break;
                case Kit.Engineer:
                    b = MsHeroLegs(swing, amt, mv, wd, K.Base, K.Dark, new Rgba(0.27f, 0.19f, 0.13f), true) + breath;
                    MsEngineerBody(K, wd, b);
                    break;
                case Kit.Knight:
                    b = MsHeroLegs(swing, amt, mv, wd, K.Dark, metal, metal.Darkened(0.25f), true) + breath;
                    MsKnightBody(role, K, RC, wd, b, amt, t);
                    cuff = metal;
                    cuffR = 3f;
                    break;
                case Kit.Ninja:
                    b = MsHeroLegs(swing, amt, mv, wd * 0.9f, K.Base, K.Dark, K.Dark, false) + breath;
                    MsNinjaBody(role, K, RC, wd, b, amt, t);
                    cuff = new Rgba(0.36f, 0.36f, 0.44f);
                    break;
                default:
                    b = MsHeroLegs(swing, amt, mv, wd * 0.8f, K.Dark, K.Dark, K.Dark.Mix(MsBoot, 0.5f), false) * 0.6f + breath;
                    MsRobedBody(kit, role, K, RC, wd, b, swing, amt, t);
                    cuffR = 3.8f;
                    break;
            }
            MsHeroRole(kit, role, K, RC, wd, b, pads);
            if (arms)
            {
                msGloss = kit == Kit.Knight ? 0.9f : 0.12f;
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 sh = V3(0f, s * 10.4f * wd, 31.5f + b), h = s > 0 ? rh : lh, d = h - sh;
                    if (d.magnitude > 27f)
                        h = sh + d.normalized * 27f;
                    float len = Mathf.Max(19.5f, d.magnitude + 0.6f), th = 2.7f * (role == 0 ? 1.18f : 1f);
                    MsArm(sh, h, V3(-0.7f, s * 0.55f, -0.9f), Mathf.Min(len, 27.5f), th * 1.1f, th, cuffR, sleeve, cuff);
                    m3Bias = 0.8f;
                    MsHeroFist(h, d.normalized, hand);
                    m3Bias = 0f;
                }
            }
            MsHeroHead(p, kit, role, K, RC, b, t);
        }

        /// An Engineer holding one of its robot tools (EngineerBotLook.cs): the figure, its hands where the tool's drawing has them.
        bool PvEngineerFigure(Player p, float r, float t, int tool, float fire, float alpha)
        {
            if (!PvHeroes || !pvProject || pvMode != 1)
                return false;
            int role = Mathf.Min((int)p.Role, 2);
            float ry = ModelBuild[role][1], punch = Mathf.Min(1f, fire / 0.6f);
            EngFrame(p.Disp, p.Aim, r, t, alpha, p.Flash > 0f ? 0.85f : 0f);
            if (!PvModelBegin(mO))
                return false;
            figOn = figMs = true;
            figP = p; figRole = role; figT = t;
            if (tool == 1) PvFigureArms(true, 7f + 12f * punch, 4f - 3f * punch, 9f, -ry * 0.55f);
            else if (tool == 2) PvFigureArms(true, 11f, 4.5f, 19f, 1.5f);
            else if (tool == 4) PvFigureArms(true, 11f, 3.5f, 11f, -3.5f);
            else PvFigureArms(true, 12f, 6f, 8f, -ry * 0.6f);
            DrawEngineerTool(ModelPals[(int)Kit.Engineer], tool, ry, t, fire);
            PvFigureHead(ModelBuild[role]);
            PvFigureEnd();
            return true;
        }

        void MsHeroFist(Vector3 h, Vector3 d, Rgba hand)
        {
            msGloss = 0.2f;
            MsBlob(h.x + d.x, h.y + d.y, h.z + d.z, 2.9f, 2.7f, 2.7f, hand);
        }

        /// Its legs (MsStride), knee guards if it has them; how far the body bobs.
        float MsHeroLegs(float swing, float amt, V2 mv, float wd, Rgba thigh, Rgba shin, Rgba boot, bool guards)
        {
            float b = MsStride(swing, amt, mv, 17.5f, 5.6f * wd, 3.3f * wd, thigh, shin, boot);
            for (int s = -1; s <= 1 && guards && msSeg >= 0.8f; s += 2)
            {
                float k = swing * s * 9f * amt;
                m3Bias = 1f;
                MsBlob(3.4f + mv.X * k * 0.5f, s * 5.5f * wd + mv.Y * k * 0.5f, 11.4f, 2f, 2.7f, 2.8f, boot);
                m3Bias = 0f;
            }
            return b;
        }

        /// A torso of cloth: hips to neck, `wd` wide.
        void MsHeroTorso(Rgba col, float wd, float b)
        {
            MsO(0f, 14.5f + b, 6f, 7.6f * wd); MsO(0f, 19f + b, 5.8f, 7.2f * wd); MsO(0.5f, 26.5f + b, 7f, 9.8f * wd); MsO(0f, 31.5f + b, 5.6f, 8.8f * wd); MsO(0f, 34.6f + b, 2.8f, 3.6f);
            MsLathe(col, 16);
        }

        void MsSoldierBody(Player p, int role, ModelPal K, Rgba RC, float wd, float b)
        {
            Rgba plate = K.Dark.Mix(Rgba.White, 0.05f), strap = K.Dark.Mix(MsBoot, 0.4f), pouch = K.Sleeve.Mix(Rgba.White, 0.06f);
            msGloss = 0.08f;
            MsHeroTorso(K.Base, wd, b);
            m3Bias = 0.6f;
            MsO(0f, 16.6f + b, 6.7f, 8.3f * wd); MsO(0f, 18.8f + b, 6.7f, 8.2f * wd); MsLathe(strap, 16);              // the belt
            MsBox(6.8f, 0f, 17.7f + b, 0.7f, 1.8f, 1.4f, 0.4f, MsSteel);
            m3Bias = 1f;
            msGloss = 0.35f;
            MsPart(V3(6f, 0f, 26f + b), -0.12f);                                                                 // the plate carrier
            MsBox(0f, 0f, 0f, role == 0 ? 2.8f : 2.1f, 7.4f * wd, 5.6f, 1.4f, plate);
            m3Bias = 2f;
            MsBox(role == 0 ? 2.9f : 2.2f, 0f, 3f, 0.4f, (role == 0 ? 6f : 3f) * wd, 0.9f, 0.3f, RC);
            m3Bias = 1.6f;
            int pouches = role == 2 ? 3 : 2;
            for (int i = 0; i < pouches; i++)
                MsBox(2.4f, (i - (pouches - 1) * 0.5f) * 4.6f, -3f, 1.3f, 1.9f, 2.4f, 0.6f, pouch);
            MsWhole();
            for (int s = -1; s <= 1; s += 2)                                                                     // its shoulder straps
                MsLimb(V3(5.4f, s * 5f * wd, 31.4f + b), V3(-5f, s * 5f * wd, 32.4f + b), 1.4f, 1.4f, plate, 6);
            m3Bias = 0f;
            // the pack
            float k = role == 0 ? 1.2f : role == 1 ? 1f : 0.82f;
            MsBox(-9.6f, 0f, 25f + b, 3.8f * k, 7f * k, 7.4f * k, 1.6f, role == 0 ? K.Dark : K.Base);
            MsBox(-13.6f * (0.72f + 0.28f * k), 0f, 21.6f + b, 1.4f, 5f * k, 3f * k, 0.9f, pouch);
            m3Bias = 1f;
            if (role == 1)
            {
                MsBox(-13.6f, 0f, 28f + b, 0.5f, 3.6f, 1.2f, 0.2f, MWhite); MsBox(-13.6f, 0f, 28f + b, 0.5f, 1.2f, 3.6f, 0.2f, MWhite);
            }
            else
                MsBox(-9.6f - 4.1f * k, 0f, 28.5f + b, 0.5f, 1.1f, 3f, 0.3f, RC);
            m3Bias = 0f;
            if (role == 0)                                                                                          // a bedroll on top
                MsLimb(V3(-9.6f, -6.6f, 36f + b), V3(-9.6f, 6.6f, 36f + b), 2.8f, 2.8f, K.Sleeve, 9);
            if (p.Weapon != null && p.Weapon.Id == WeaponId.MendersBow)
            {
                MsLimb(V3(-14f, 4.6f, 18f + b), V3(-15.6f, 8.6f, 38f + b), 2.6f, 3f, MWood, 9);
                for (int i = 0; i < 3; i++)
                    MsLimb(V3(-15.8f + i, 7.8f + i, 39f + b), V3(-16.2f + i, 8.4f + i, 45f + b), 0.7f, 0.9f, i == 1 ? Hx(0x9dffcf) : MWhite, 5);
            }
        }

        void MsEngineerBody(ModelPal K, float wd, float b)
        {
            var P = EngPals[0];
            Rgba tape = Hx(0xdfe6ee);
            msGloss = 0.08f;
            MsHeroTorso(K.Base, wd, b);
            m3Bias = 0.7f;                                                                                       // the safety vest, open at the front
            MsO(0f, 18.4f + b, 6.5f, 7.9f * wd); MsO(0.5f, 26.4f + b, 7.7f, 10.4f * wd); MsO(0f, 31.8f + b, 6.1f, 9.2f * wd); MsO(0f, 33.6f + b, 4f, 5.4f * wd);
            MsLathe(P.Accent, 16);
            m3Bias = 1.4f;
            MsBox(7.4f, 0f, 24.5f + b, 1.1f, 1.7f, 6.4f, 0.5f, K.Base);
            m3Bias = 1.8f;
            MsO(0.2f, 20.6f + b, 7f, 8.7f * wd); MsO(0.3f, 22.2f + b, 7.3f, 9.2f * wd); MsLathe(tape, 16);               // silver tape round it
            for (int s = -1; s <= 1; s += 2)
                MsLimb(V3(7.8f, s * 4.6f * wd, 22f + b), V3(4.4f, s * 5f * wd, 32.6f + b), 0.9f, 0.9f, tape, 5);
            m3Bias = 0.6f;
            MsO(0f, 15.4f + b, 6.9f, 8.3f * wd); MsO(0f, 17.8f + b, 6.9f, 8.2f * wd); MsLathe(MsLeather, 16);              // the tool belt
            MsBox(2f, 9.2f * wd, 14.6f + b, 2.6f, 1.5f, 3f, 0.7f, MsLeather); MsBox(2f, -9.2f * wd, 14.6f + b, 2.6f, 1.5f, 3f, 0.7f, MsLeather);
            MsLimb(V3(2.4f, -9.6f * wd, 17f + b), V3(2.8f, -10f * wd, 21.6f + b), 0.8f, 0.8f, EngSteel, 5);                // a wrench in it
            m3Bias = 0f;
            msGloss = 0.4f;                                                                                      // the tool pack and its spool of cyan cable
            MsBox(-9.8f, 0f, 24f + b, 3.6f, 6.6f, 7f, 1.4f, K.Dark);
            MsPart(V3(-13.6f, 0f, 25f + b), -1.571f);
            MsO(0f, -1f, 5.6f, 5.6f); MsO(0f, 0f, 5.6f, 5.6f); MsLathe(EngIron, 14);
            m3Bias = 1f;
            MsO(0f, 0f, 4.6f, 4.6f); MsO(0f, 1.6f, 4.6f, 4.6f); MsLathe(EngCyan, 14, 0, 0f, 0f, 0f, false);
            m3Bias = 2f;
            MsO(0f, 1.4f, 2f, 2f); MsO(0f, 2.6f, 1.8f, 1.8f); MsLathe(EngSteel, 10);
            m3Bias = 0f;
            MsWhole();
        }

        void MsKnightBody(int role, ModelPal K, Rgba RC, float wd, float b, float amt, float t)
        {
            Rgba steel = K.Base.Mix(Rgba.White, 0.08f), dark = K.Dark, trim = role == 1 ? MGold : RC.Mix(MsSteel, 0.15f), cape = role == 0 ? Hx(0x2c4f99) : role == 1 ? Hx(0xf1efe6) : Hx(0xa8222e);
            MsCape(cape, role == 1 ? MGold : cape.Mix(Rgba.White, 0.35f), wd, b, 4f, 0f, amt, t);
            msGloss = 1f;
            MsO(0f, 13f + b, 7.6f, 9f * wd); MsO(0f, 17f + b, 6.2f, 7.4f * wd); MsO(0f, 19f + b, 5.8f, 7f * wd); MsLathe(dark, 16);              // the fauld
            m3Bias = 0.6f;
            MsO(0.2f, 19f + b, 6.4f, 7.6f * wd); MsO(1.4f, 26.5f + b, 8.2f, 10.2f * wd); MsO(0.4f, 31.6f + b, 6.4f, 9f * wd); MsO(0f, 34f + b, 4f, 4.8f); MsLathe(steel, 18);
            m3Bias = 1.6f;
            MsLimb(V3(8.6f, 0f, 20.4f + b), V3(10f, 0f, 29f + b), 0.8f, 0.6f, steel.Mix(Rgba.White, 0.4f), 5);                 // the ridge down its breastplate
            MsO(0.2f, 18.4f + b, 6.9f, 8.1f * wd); MsO(0.2f, 20f + b, 6.9f, 8.1f * wd); MsLathe(trim, 16);
            MsO(0f, 32.8f + b, 4.8f, 5.8f); MsO(0f, 35.6f + b, 5f, 5.8f); MsLathe(trim, 14);                                  // the gorget
            m3Bias = 0f;
            for (int s = -1; s <= 1; s += 2)                                                                        // tassets over the thighs
            {
                MsPart(V3(4.6f, s * 5.4f * wd, 13.4f + b), -0.3f, 0f, -s * 0.12f);
                MsBox(0f, 0f, 0f, 1f, 3.6f * wd, 4.4f, 0.8f, steel);
                MsWhole();
            }
        }

        void MsNinjaBody(int role, ModelPal K, Rgba RC, float wd, float b, float amt, float t)
        {
            Rgba wrap = K.Base.Mix(Rgba.White, 0.08f), plate = K.Dark.Mix(MsSteel, 0.3f);
            msGloss = 0.1f;
            MsO(0f, 14.5f + b, 5.4f, 6.8f * wd); MsO(0f, 19f + b, 4.9f, 6f * wd); MsO(0.5f, 27f + b, 6.2f, 9f * wd); MsO(0f, 31.8f + b, 5f, 8f * wd); MsO(0f, 34.6f + b, 2.8f, 3.4f); MsLathe(K.Base, 16);
            m3Bias = 1f;
            for (int s = -1; s <= 1; s += 2)                                                                         // the jacket crossed over its chest
                MsLimb(V3(4.8f, s * 6f * wd, 31.6f + b), V3(6.6f, -s * 2.4f, 21f + b), 1.5f, 1.2f, s > 0 ? wrap : wrap.Darkened(0.2f), 6);
            m3Bias = 1.6f;
            MsO(0f, 17f + b, 5.8f, 7f * wd); MsO(0f, 20.4f + b, 5.7f, 6.9f * wd); MsLathe(RC, 16);                          // the sash and its knot
            m3Bias = 2.4f;
            MsBlob(6f, -3f, 18.6f + b, 1.4f, 1.8f, 1.6f, RC);
            m3Bias = 1f;
            MsLimb(V3(6f, -3.4f, 17.6f + b), V3(6.6f + amt * -3f, -5f, 9.6f + b), 1.1f, 1.4f, RC, 5);
            MsLimb(V3(6f, -2.6f, 17.6f + b), V3(6f + amt * -3f, -2f, 8.6f + b), 1f, 1.3f, RC.Darkened(0.15f), 5);
            m3Bias = 0f;
            if (role == 0)
            {
                msGloss = 0.8f;
                m3Bias = 1.2f;
                for (int k = 0; k < 3; k++)
                    MsBox(6.4f - k * 0.5f, 0f, 29.6f + b - k * 3.4f, 0.8f, (6.4f - k * 0.8f) * wd, 1.5f, 0.5f, plate);           // lacquered plates
                m3Bias = 0f;
            }
            for (int k = 0; k < 2; k++)                                                                                // the scarf, two ends streaming
            {
                for (int i = 0; i <= 7; i++)
                {
                    float f = i / 7f, y = (k == 0 ? -3f : 3f) * (1f + f * 0.6f) + Mathf.Sin(t * 8f + i * 0.9f + k) * 3.4f * f, x = -5f - f * (17f + 4f * k) - amt * 4f * f, z = 35.5f + b - f * (13f - 7f * amt) + Mathf.Sin(t * 6f + i * 0.8f + k * 2f) * 1.6f * f, w = 2.3f - 1.2f * f;
                    MsE(V3(x, y, z - w), V3(x, y, z + w));
                }
                MsSheet(k == 0 ? RC : RC.Darkened(0.18f));
            }
            m3Bias = 0.6f;
            MsO(0f, 32.4f + b, 5.2f, 6.2f); MsO(0.4f, 35f + b, 6f, 6.6f); MsO(0f, 37.6f + b, 4.8f, 5f); MsLathe(RC, 14, 0, 0.12f);
            m3Bias = 0f;
        }

        /// The Elementalist's robe and capelet, the Summoner's robe and mantle of leaves, the Hemomancer's tattered cloak, the Arcanist's starred mantle.
        void MsRobedBody(Kit kit, int role, ModelPal K, Rgba RC, float wd, float b, float swing, float amt, float t)
        {
            Rgba hem = kit == Kit.Elementalist ? RC : kit == Kit.Summoner ? Hx(0x8fdc98) : kit == Kit.Arcanist ? MGold : new Rgba(0.88f, 0.12f, 0.23f);
            float sw = swing * amt * 1.6f;
            msGloss = 0.08f;
            MsO(-1f - amt * 2.4f, 3.4f, 11.4f, 11.6f * wd); MsO(-0.6f - amt * 1.2f, 9f + b, 9.6f, 10f * wd); MsO(0f, 18f + b, 6.4f, 7.6f * wd); MsO(0.4f, 26.5f + b, 6.8f, 9.4f * wd); MsO(0f, 31.6f + b, 5.4f, 8.4f * wd); MsO(0f, 34.6f + b, 2.8f, 3.4f);
            MsLathe(K.Base, 18, 0, 0.09f, 0.1f * sw);
            m3Bias = 0.8f;
            MsO(-1f - amt * 2.4f, 3f, 11.7f, 11.9f * wd); MsO(-0.9f - amt * 2f, 5f, 11.2f, 11.4f * wd); MsLathe(hem, 18, 0, 0.09f, 0.1f * sw);             // the hem
            m3Bias = 1f;
            MsO(0f, 17.4f + b, 6.8f, 8f * wd); MsO(0f, 19.6f + b, 6.8f, 7.9f * wd); MsLathe(K.Dark, 16);                                       // the belt
            MsGem(V3(7f, 0f, 18.5f + b), 1.5f, 1.9f, hem, 0.5f);
            m3Bias = 1.2f;
            MsLimb(V3(7.4f, 0f, 16.6f + b), V3(10f + sw, sw, 5f), 1.4f, 2f, K.Dark.Mix(K.Base, 0.4f), 6);                                       // a panel down its front
            m3Bias = 0f;
            switch (kit)
            {
                case Kit.Elementalist:
                    MsO(-0.4f, 26f + b, 8.6f, 12f * wd); MsO(-0.2f, 30f + b, 7.4f, 10.8f * wd); MsO(0f, 34.4f + b, 4f, 5f); m3Bias = 1f; MsLathe(K.Base.Mix(Rgba.White, 0.08f), 18, 0, 0.12f);
                    m3Bias = 1.8f;
                    MsO(-0.4f, 25.6f + b, 8.9f, 12.3f * wd); MsO(-0.4f, 26.8f + b, 8.7f, 12f * wd); MsLathe(RC, 18, 0, 0.12f);
                    m3Bias = 0f;
                    MsCape(K.Dark.Mix(K.Base, 0.5f), RC, wd, b, 2f, 0f, amt, t);
                    break;
                case Kit.Summoner:
                    for (int ring = 0; ring < 2; ring++)
                        for (int i = 0; i < 9 && (ring == 0 || msSeg >= 0.6f); i++)
                        {
                            float a = MathX.Tau * (i + ring * 0.5f) / 9f, f = Mathf.Sin(t * 2f + i) * 0.05f;
                            Vector3 o = V3(Mathf.Cos(a), Mathf.Sin(a) * 1.25f * wd, 0f), d = (o + V3(0f, 0f, -0.75f + f)).normalized, x = Vector3.Cross(Vector3.forward, o).normalized;
                            Vector3 c = o * (ring == 0 ? 8.4f : 6.2f) + V3(0f, 0f, (ring == 0 ? 28.4f : 32f) + b);
                            m3Bias = 1f + ring;
                            MsBlob(c, d, x, Vector3.Cross(d, x), 5.4f, 2.6f, 0.9f, (i + ring) % 2 == 0 ? Hx(0x52965c) : K.Base.Mix(Rgba.White, 0.05f));
                        }
                    m3Bias = 0f;
                    break;
                case Kit.Arcanist:
                    MsCape(K.Base.Mix(K.Dark, 0.3f), MGold, wd, b, 5f, 0f, amt, t);
                    m3Bias = 1f;
                    MsO(-0.2f, 28f + b, 8f, 11.4f * wd); MsO(-0.2f, 31.6f + b, 6.8f, 9.8f * wd); MsO(0f, 35f + b, 4.4f, 5.4f); MsLathe(K.Sleeve, 18, 0, 0.06f);
                    m3Bias = 2f;
                    MsO(-0.2f, 27.6f + b, 8.3f, 11.7f * wd); MsO(-0.2f, 28.8f + b, 8.1f, 11.4f * wd); MsLathe(MGold, 18, 0, 0.06f);
                    m3Bias = 0f;
                    break;
                default:
                    MsCape(K.Dark.Mix(K.Base, 0.35f), hem, wd, b, 4f, 6f, amt, t);
                    m3Bias = 1f;
                    MsO(-0.4f, 28f + b, 7.8f, 11f * wd); MsO(0f, 32f + b, 6.4f, 9.4f * wd); MsO(0.2f, 37f + b, 5.6f, 6.6f); MsLathe(K.Dark, 14, 0, 0.14f);          // a high ragged collar
                    m3Bias = 0f;
                    for (int s = -1; s <= 1; s += 2)
                        MsVein(V3(7.4f, s * 1.4f, 24f + b), V3(6.4f, s * 5.6f * wd, 29f + b), 0.6f, hem);
                    break;
            }
        }

        /// A cape off the shoulders, billowing as it runs: `back` how far it hangs out, `rag` how ragged its foot is.
        void MsCape(Rgba col, Rgba hem, float wd, float b, float back, float rag, float amt, float t)
        {
            msGloss = 0.1f;
            for (int s = -1; s <= 1; s += 2)
                for (int pass = 0; pass < 2; pass++)
                {
                    for (int i = 0; i <= 5; i++)
                    {
                        float u = i / 5f, y = s * u, w = Mathf.Sin(t * 4.5f + y * 2.4f) * (0.8f + 1.4f * amt);
                        Vector3 hi = V3(-5f - 1.4f * (1f - u * u), y * 9.4f * wd, 33f + b - u * 1.4f);
                        Vector3 lo = V3(-9.5f - back - (i % 2 == 0 ? 0f : 1.6f) - w - amt * 9f + 3.4f * u * u, y * 13f * wd, 4f + (i % 2 == 0 ? rag : 0f) + amt * 6f);
                        if (pass == 0)
                            MsE(hi, lo);
                        else
                            MsE(Vector3.Lerp(lo, hi, 0.06f), lo);
                    }
                    MsSheet(pass == 0 ? col : hem, pass, pass == 0);
                }
        }

        /// The role's own trim: the Tank's plated shoulders, the healer's white stole, the DPS's light shoulders and strap.
        void MsHeroRole(Kit kit, int role, ModelPal K, Rgba RC, float wd, float b, bool pads)
        {
            bool steel = kit == Kit.Knight, cloth = kit != Kit.Knight && kit != Kit.Soldier && kit != Kit.Engineer;
            Rgba plate = steel ? K.Base.Mix(Rgba.White, 0.1f) : cloth ? K.Dark.Mix(MsSteel, 0.25f) : K.Dark.Mix(Rgba.White, 0.08f);
            for (int s = -1; s <= 1 && pads; s += 2)
            {
                msGloss = steel ? 1f : 0.5f;
                if (role == 0)
                {
                    MsPart(V3(0f, s * 11.6f * wd, 32.6f + b), 0f, 0f, -s * 0.4f);
                    MsBlob(0f, 0f, -0.8f, 6.8f, 5.6f, 3.6f, RC);                                                           // its rim
                    m3Bias = 1f;
                    MsBlob(0f, s * -0.3f, 0.9f, 6f, 4.9f, 4f, plate);
                    m3Bias = 0f;
                    MsBlob(0f, s * 1.6f, -4.4f, 4.8f, 4f, 3f, plate.Darkened(0.2f));                                     // a second plate under it
                    MsWhole();
                }
                else if (role == 1)
                {
                    MsPart(V3(0f, s * 10.8f * wd, 32.4f + b), 0f, 0f, -s * 0.4f);
                    MsBlob(0f, 0f, 0f, 4.6f, 4f, 3.2f, steel ? plate : K.Base.Mix(Rgba.White, 0.12f));
                    m3Bias = 1f;
                    MsBlob(0f, 0f, 2.2f, 2.4f, 2.2f, 1.4f, RC);
                    m3Bias = 0f;
                    MsWhole();
                }
                else
                {
                    MsPart(V3(0f, s * 10.8f * wd, 32.2f + b), 0f, 0f, -s * 0.5f);
                    MsBlob(0f, 0f, 0f, 4.4f, 3.8f, 3f, plate);
                    m3Bias = 1f;
                    MsSpike(V3(3f, 0f, 1.4f), V3(-7f, 0f, 3.8f), 1.6f, RC);
                    m3Bias = 0f;
                    MsWhole();
                }
            }
            msGloss = 0.1f;
            m3Bias = 2.6f;
            if (role == 1)                                                                                            // the stole, a green cross at each end
                for (int s = -1; s <= 1; s += 2)
                {
                    MsE(V3(-3f, s * 2.4f, 35.6f + b), V3(-2.4f, s * 6.4f, 34.6f + b)); MsE(V3(3.4f, s * 2.4f, 35f + b), V3(3f, s * 6.2f, 33.8f + b)); MsE(V3(8.2f, s * 2f, 30f + b), V3(7.6f, s * 5.6f, 30f + b)); MsE(V3(9.8f, s * 1.8f, 24f + b), V3(9f, s * 5.4f, 24f + b)); MsE(V3(9.6f, s * 1.9f, 15f + b), V3(8.8f, s * 5.2f, 15f + b));
                    MsSheet(Hx(0xf4fff6));
                    m3Bias = 3.6f;
                    MsBox(9.8f, s * 3.6f, 18f + b, 0.3f, 1.4f, 0.5f, 0.1f, RC); MsBox(9.8f, s * 3.6f, 18f + b, 0.3f, 0.5f, 1.4f, 0.1f, RC);
                    m3Bias = 2.6f;
                }
            else if (role == 2 && kit != Kit.Soldier && kit != Kit.Engineer)                                             // a strap across its chest
                for (int k = 0; k < 3; k++)
                    MsLimb(MsStrap(k / 3f, wd, b), MsStrap((k + 1) / 3f, wd, b), 1.1f, 1.1f, RC, 5);
            m3Bias = 0f;
        }

        static Vector3 MsStrap(float u, float wd, float b) => new Vector3(3.6f + 5.4f * Mathf.Sin(u * 2.2f + 0.3f), (7.4f - 13f * u) * wd, 33.4f - 13f * u + b);

        /// The class's head, by role.
        void MsHeroHead(Player p, Kit kit, int role, ModelPal K, Rgba RC, float b, float t)
        {
            float z = 40.5f + b, w = Mathf.Sin(t * 3f) * 1.2f;
            Rgba shade = new Rgba(0.05f, 0.04f, 0.08f);
            switch (kit)
            {
                case Kit.Soldier:                                                                                  // a helmet, its dark visor lit by a slit
                    msGloss = 0.35f;
                    MsPart(V3(1f, 0f, z), 0.04f);
                    MsBlob(0f, 0f, -1.4f, 6f, 5.8f, 6.2f, K.Dark);
                    m3Bias = 1f;
                    MsO(-0.2f, 0.4f, 7.5f, 7.3f); MsO(-0.2f, 3.4f, 7.3f, 7f); MsO(-0.4f, 6f, 5.6f, 5.4f); MsO(-0.5f, 7.6f, 2.4f, 2.4f); MsLathe(K.Base, 16);
                    m3Bias = 2f;
                    MsO(0.2f, 0f, 8.1f, 7.7f); MsO(0.1f, 1.4f, 7.9f, 7.6f); MsLathe(K.Dark, 16);                          // its brim
                    msGloss = 1f;
                    m3Bias = 1.6f;
                    MsBlob(3.2f, 0f, -1.6f, 3.9f, 5f, 2.7f, Hx(0x10161c));
                    m3Bias = 3f;
                    if (role == 2)
                        for (int s = -1; s <= 1; s += 2)
                        {
                            MsBlob(6.2f, s * 2.3f, -1.4f, 1.6f, 2f, 2f, MsGun);
                            MsGlow(7.3f, s * 2.3f, -1.4f, 0.9f, 1.4f, 1.4f, Hx(0x7bd0ff));
                        }
                    else
                        MsGlow(5.6f, 0f, -1.3f, 1.8f, 3.6f, 0.75f, Hx(0x7bd0ff));
                    m3Bias = 2f;
                    for (int s = -1; s <= 1; s += 2)
                        MsBlob(-0.4f, s * 6.6f, -1.8f, 2.6f, 1.4f, 2.8f, role == 0 ? RC : MsGun);                        // ear guards
                    if (role == 0)
                        MsLimb(V3(5.6f, 0f, 5.4f), V3(-6.2f, 0f, 5.8f), 1f, 1f, RC, 6);
                    if (role == 1)
                    {
                        MsBox(-0.4f, 0f, 7.6f, 3f, 1f, 0.5f, 0.2f, MWhite); MsBox(-0.4f, 0f, 7.6f, 1f, 3f, 0.5f, 0.2f, MWhite);
                        MsBox(6.8f, 0f, 3.6f, 0.5f, 1.8f, 0.6f, 0.2f, MWhite); MsBox(6.8f, 0f, 3.6f, 0.5f, 0.6f, 1.8f, 0.2f, MWhite);
                    }
                    m3Bias = 0f;
                    for (int s = -1; s <= 1 && role == 2; s += 2)
                    {
                        MsLimb(V3(-7f, s * 2.4f, 1f), V3(-13f - w, s * 3.8f, -2f), 0.9f, 0.9f, RC, 5);
                        MsLimb(V3(-13f - w, s * 3.8f, -2f), V3(-19f - w * 1.6f, s * 4.8f, -7f), 0.9f, 0.6f, RC, 5);
                    }
                    break;
                case Kit.Engineer:                                                                                   // a face under a yellow hard hat with a headlamp
                {
                    var P = EngPals[0];
                    Rgba skin = Hx(0xd9a27a);
                    msGloss = 0.15f;
                    MsPart(V3(1f, 0f, z), 0.04f);
                    MsBlob(0f, 0f, -1f, 6f, 5.6f, 6.4f, skin);
                    MsBlob(5.8f, 0f, -1.4f, 1.3f, 1.1f, 1.3f, skin.Mix(new Rgba(1f, 0.5f, 0.4f), 0.2f));
                    m3Bias = 1f;
                    MsBlob(1.6f, 0f, -4.6f, 4.4f, 4.8f, 2.8f, Hx(0x4a3222));                                          // a beard
                    m3Bias = 2f;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        MsBlob(4.9f, s * 2.3f, 0f, 1.5f, 1.9f, 1.8f, MsGun);                                           // goggles
                        MsGlow(6f, s * 2.3f, 0f, 0.8f, 1.3f, 1.2f, EngCyan);
                    }
                    msGloss = 0.8f;
                    m3Bias = 1.6f;
                    MsO(0.8f, 2.2f, 9.4f, 8.6f); MsO(0.7f, 3.2f, 9f, 8.2f); MsLathe(P.HatDark, 18);
                    m3Bias = 2.2f;
                    MsO(-0.2f, 3f, 7.6f, 7.2f); MsO(-0.2f, 6f, 7f, 6.6f); MsO(-0.3f, 8.6f, 4.8f, 4.6f); MsO(-0.4f, 9.8f, 1.8f, 1.8f); MsLathe(P.Hat, 18);
                    m3Bias = 3f;
                    MsLimb(V3(5.6f, 0f, 7.2f), V3(-6.4f, 0f, 7.2f), 0.6f, 0.6f, P.HatDark, 6);
                    MsLimb(V3(4f, 0f, 9f), V3(-5f, 0f, 9f), 1.1f, 1.1f, RC, 6);
                    MsBlob(7.6f, 0f, 5.4f, 1.7f, 2.1f, 2.1f, MsGun);
                    m3Bias = 4f;
                    MsGlow(8.8f, 0f, 5.4f, 1f, 1.5f, 1.5f, Hx(0xfff4c2));
                    MsGlow(9.4f, 0f, 5.4f, 2.6f, 3f, 3f, Hx(0xfff4c2, 0.25f));
                    m3Bias = 0f;
                    break;
                }
                case Kit.Elementalist:                                                                              // a wide pointed hat over a face lost in its shadow
                {
                    Rgba gem = role == 0 ? Hx(0xff8a3a) : role == 1 ? Hx(0xffe9a0) : Hx(0xbfe9ff), hat = K.Base.Mix(Rgba.White, 0.05f);
                    float br = role == 0 ? 14f : 13f;
                    msGloss = 0.08f;
                    MsPart(V3(0.6f, 0f, z), 0.06f);
                    MsBlob(0f, 0f, -1.6f, 6f, 5.8f, 6.2f, shade);
                    m3Bias = 1.5f;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        MsGlow(5.6f, s * 2.2f, -1.6f, 0.9f, 1.4f, 1.2f, gem);
                        MsGlow(5.6f, s * 2.2f, -1.6f, 1.6f, 2.6f, 2.3f, gem.WithAlpha(0.3f));
                    }
                    m3Bias = 1f;
                    MsO(0f, 1.6f, br * 0.94f, br * 0.94f); MsO(0f, 2.2f, br, br); MsO(0f, 3.2f, br * 0.6f, br * 0.6f); MsLathe(hat, 20);
                    m3Bias = 2f;
                    MsO(0f, 2.8f, 7.6f, 7.4f); MsO(-0.6f, 8f, 5.8f, 5.6f); MsO(-2.4f, 13f, 3.6f, 3.4f); MsO(-5.4f, 17f + w * 0.4f, 1.8f, 1.8f); MsO(-9f, 18.6f + w, 0.4f, 0.4f); MsLathe(hat, 16);
                    m3Bias = 3f;
                    MsO(0f, 3f, 7.9f, 7.7f); MsO(-0.2f, 5.2f, 7.2f, 7f); MsLathe(RC, 16);
                    MsGem(V3(7.8f, 0f, 4.8f), 1.9f, 2.6f, gem, 0.8f);
                    m3Bias = 0f;
                    break;
                }
                case Kit.Knight:                                                                                      // a great helm: a dark cross to see through, a crest and a plume
                {
                    Rgba steel = K.Base.Mix(Rgba.White, 0.12f), plume = role == 0 ? Hx(0x7fa6ff) : role == 1 ? Hx(0xfffbe8) : Hx(0xff5a66);
                    msGloss = 1f;
                    MsPart(V3(1f, 0f, z), 0.04f);
                    MsO(0f, -5.4f, 5.4f, 5.4f); MsO(0.3f, -2f, 7f, 6.6f); MsO(0.2f, 2.4f, 7.2f, 6.8f); MsO(-0.2f, 5.8f, 5.8f, 5.4f); MsO(-0.4f, 7.8f, 2.6f, 2.6f); MsLathe(steel, 16);
                    m3Bias = 2f;
                    MsO(0.4f, 0.3f, 7.4f, 7f); MsO(0.4f, 1.7f, 7.5f, 7.1f); MsLathe(shade, 16, 0, 0f, 0f, 1.05f, false);                // the eye slit
                    MsGlow(7.3f, 0f, -2.2f, 0.4f, 0.5f, 2.6f, shade);
                    m3Bias = 3.4f;
                    for (int s = -1; s <= 1; s += 2)
                        MsGlow(7f, s * 2.3f, 1f, 0.7f, 1.1f, 0.6f, plume.Mix(Rgba.White, 0.3f));
                    m3Bias = 2.4f;
                    MsLimb(V3(6.8f, 0f, 3.8f), V3(-6.4f, 0f, 5.4f), 0.9f, 0.9f, role == 1 ? MGold : RC, 6);
                    if (role == 0)
                        for (int s = -1; s <= 1; s += 2)
                        {
                            MsSpike(V3(0f, s * 6f, 3.4f), V3(1.6f, s * 12.4f, 6.4f), 2f, MBone, 8);
                            MsSpike(V3(1.4f, s * 11.4f, 5.9f), V3(3f, s * 13f, 11.6f), 1.3f, MBone, 7);
                        }
                    if (role == 1)
                    {
                        MsO(0f, 3f, 7.5f, 7.1f); MsO(0f, 4.4f, 7.2f, 6.8f); MsLathe(MGold, 16);
                        m3Bias = 2.8f;
                        MsO(-0.2f, 4.2f, 6.7f, 6.3f); MsO(-0.2f, 6f, 5.6f, 5.2f); MsO(-0.4f, 7.9f, 2.6f, 2.6f); MsLathe(steel, 16);
                    }
                    if (role == 2)
                        MsSpike(V3(6f, 0f, -1.8f), V3(11f, 0f, -2.6f), 2.8f, steel, 8);                                                  // a pointed visor
                    m3Bias = 1f;
                    msGloss = 0.1f;
                    Vector3 at = V3(-2f, 0f, 8f);
                    for (int i = 0; i < 5; i++)                                                                                        // the plume
                    {
                        float f = (i + 1) / 5f;
                        Vector3 n = V3(-2f - f * 15f, Mathf.Sin(t * 6f + i) * 2.4f * f, 8f + 5f * Mathf.Sin(f * 2.4f) - 9f * f * f);
                        MsLimb(at, n, 2.4f - 0.2f * i, 2.3f - 0.32f * i, plume, 7);
                        at = n;
                    }
                    m3Bias = 0f;
                    break;
                }
                case Kit.Ninja:                                                                                       // a wrapped head, a lit eye slit, the headband's tails
                {
                    msGloss = 0.1f;
                    MsPart(V3(1f, 0f, z), 0.06f);
                    MsBlob(0f, 0f, 0f, 7f, 6.6f, 7.4f, K.Base);
                    m3Bias = 1f;
                    MsBlob(1.6f, 0f, -2.8f, 5.6f, 5.6f, 4f, K.Dark);                                                      // the mask
                    m3Bias = 1.6f;
                    MsBlob(3.4f, 0f, 0.6f, 3.6f, 5.2f, 1.8f, Hx(0xd9a27a).Mix(shade, 0.35f));
                    m3Bias = 3f;
                    for (int s = -1; s <= 1; s += 2)
                        MsBlob(V3(6.6f, s * 2.2f, 0.5f), Vector3.right, V3(0f, 1f, s * 0.3f).normalized, V3(0f, -s * 0.3f, 1f).normalized, 0.6f, 1.5f, 0.7f, MWhite, false);
                    m3Bias = 2f;
                    MsO(0f, 2f, 7.5f, 7.1f); MsO(0f, 5f, 6.7f, 6.4f); MsLathe(RC, 16);
                    m3Bias = 2.8f;
                    MsO(0f, 4.6f, 6.4f, 6.1f); MsO(-0.2f, 6.4f, 5f, 4.8f); MsO(-0.4f, 7.6f, 2.4f, 2.4f); MsLathe(K.Base, 14);              // (the wrap over it)
                    msGloss = 0.9f;
                    m3Bias = 3f;
                    if (role < 2)
                        MsBox(6.8f, 0f, 3.6f, 0.8f, role == 0 ? 3.8f : 2.8f, 1.6f, 0.5f, role == 0 ? Hx(0x8795ab) : Hx(0xfff0cf));
                    msGloss = 0.1f;
                    m3Bias = 0f;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Vector3 k0 = V3(-7f, 0f, 3.4f), k1 = V3(-12f, s * 1.6f + Mathf.Sin(t * 6f + s) * 1.4f, 2f), k2 = V3(-18f, s * 2.8f + Mathf.Sin(t * 6f + s - 0.9f) * 2.6f, -1f);
                        MsLimb(k0, k1, 1.1f, 1.2f, RC, 5); MsLimb(k1, k2, 1.2f, 0.7f, RC, 5);
                    }
                    if (role == 2)
                    {
                        MsLimb(V3(-3f, 0f, 6.6f), V3(-9f, 0f, 9.6f), 1.8f, 1.6f, K.Dark, 6); MsSpike(V3(-9f, 0f, 9.6f), V3(-17f - w, 0f, 5f), 1.8f, K.Dark, 6);   // a topknot
                    }
                    break;
                }
                case Kit.Summoner:
                case Kit.Arcanist:
                default:                                                                                                  // a deep hood, its eyes lit
                {
                    bool leaf = kit == Kit.Summoner, arc = kit == Kit.Arcanist;
                    Rgba trim = leaf ? Hx(0x8fdc98) : arc ? MGold : Hx(0xe0203a), eyes = leaf ? Hx(0xc8ffd0) : arc ? ArcanistLookViolet.Mix(Rgba.White, 0.25f) : Hx(0xffd0d6);
                    MsHood(K.Base.Mix(Rgba.White, 0.04f), trim, eyes, b);
                    MsPart(V3(1f, 0f, 41f + b), 0.12f);
                    m3Bias = 2f;
                    if (leaf)
                    {
                        for (int s = -1; s <= 1 && role == 0; s += 2)                                                       // antlers
                        {
                            Vector3 q0 = V3(-1f, s * 4.6f, 5.6f), q1 = V3(-3f, s * 10.4f, 11f), q2 = V3(-2f, s * 11.6f, 17.6f);
                            MsLimb(q0, q1, 1.3f, 1.1f, MBone, 6); MsSpike(q1, q2, 1.1f, MBone, 6); MsSpike(q1, V3(2f, s * 14f, 13.4f), 0.9f, MBone, 5); MsSpike(Vector3.Lerp(q0, q1, 0.5f), V3(3f, s * 8f, 13f), 0.9f, MBone, 5);
                        }
                        for (int s = -1; s <= 1 && role != 0; s += 2)                                                       // a leaf over each ear
                            MsBlob(V3(-1f, s * 6.6f, 3.6f), V3(-0.8f, s * 0.35f, 0.5f).normalized, Vector3.Cross(V3(-0.8f, s * 0.35f, 0.5f).normalized, V3(0f, s, 0f)).normalized, V3(0f, 1f, 0f), 4.6f, 2f, 0.8f, role == 1 ? Hx(0xffe9a0) : RC);
                    }
                    else if (arc)
                    {
                        MsO(0f, 1.8f, 8f, 7.5f); MsO(-0.2f, 3.2f, 7.8f, 7.3f); MsLathe(MGold, 16);                                  // the circlet and its stone
                        m3Bias = 2.8f;
                        MsO(-0.2f, 3f, 7.3f, 6.8f); MsO(-0.4f, 5.6f, 5.8f, 5.4f); MsO(-0.6f, 8.2f, 2.8f, 2.6f); MsLathe(K.Base.Mix(Rgba.White, 0.04f), 16);
                        MsGem(V3(8.4f, 0f, 3.4f), 1.6f, 2.4f, role == 0 ? RC : ArcanistLookViolet, 0.8f);
                        for (int s = -1; s <= 1 && role == 0; s += 2)
                            MsSpike(V3(0f, s * 7f, 2.6f), V3(-3f, s * 9.6f, 10f), 1.8f, MGold, 6);
                    }
                    else
                    {
                        MsGem(V3(7.6f, 0f, 5.4f), 1.7f, 2.6f, Hx(0xc4122e), 0.6f);
                        for (int i = -3; i <= 3 && role == 0; i++)                                                            // a crown of bone
                        {
                            Vector3 d = V3(-Mathf.Cos(i * 0.42f) * 0.75f, Mathf.Sin(i * 0.42f), 0.75f).normalized;
                            MsSpike(d * 6.8f, d * 13f, 1.5f, MBone, 6);
                        }
                        for (int s = -1; s <= 1 && role != 0; s += 2)
                            MsSpike(V3(0f, s * 6f, 4f), V3(-4f, s * 8f, 11f), 1.6f, role == 1 ? MBone : Hx(0xe0203a), 6);
                    }
                    m3Bias = 0f;
                    break;
                }
            }
            MsHeroAura(p, kit, role, b, t);
        }

        Vector3 heroHalo;  // how far a move has taken the head, and the halo over it (HeroBlender.cs)

        /// What floats round it: motes, runes or drops of blood circling, and a healer's halo.
        void MsHeroAura(Player p, Kit kit, int role, float b, float t)
        {
            MsWhole();
            if (kit == Kit.Summoner || kit == Kit.Arcanist || kit == Kit.Hemomancer)
            {
                bool leaf = kit == Kit.Summoner, arc = kit == Kit.Arcanist;
                Rgba trim = leaf ? Hx(0x8fdc98) : arc ? MGold : Hx(0xe0203a);
                float miss = p.MaxHp > 0f ? MathX.Clamp01(1f - p.Hp / p.MaxHp) : 0f;
                for (int k = 0; k < 3; k++)                                                                                 // motes, runes or drops of blood circling
                {
                    float a = t * (leaf ? 2f : arc ? 1.4f : 1.6f) + MathX.Tau * k / 3f - Mathf.Atan2(mDir.Y, mDir.X);
                    Vector3 m = MsRound(a, 21f, 26f + b + 3f * Mathf.Sin(t * 2f + k * 2f));
                    if (leaf)
                    {
                        MsGlow(m.x, m.y, m.z, 1.4f, 1.4f, 1.4f, Rgba.White.Mix(trim, 0.4f)); MsGlow(m.x, m.y, m.z, 2.8f, 2.8f, 2.8f, trim.WithAlpha(0.35f));
                    }
                    else if (arc)
                    {
                        float sp = t * 2f + k;
                        Vector3 x = V3(Mathf.Cos(sp), Mathf.Sin(sp), 0f), y = V3(0f, 0f, 1f);
                        for (int q = 0; q < 4; q++)
                            MsVein(m + (x * Mathf.Cos(q * 1.571f) + y * Mathf.Sin(q * 1.571f)) * 2.6f, m + (x * Mathf.Cos(q * 1.571f + 1.571f) + y * Mathf.Sin(q * 1.571f + 1.571f)) * 2.6f, 0.5f, MGold);
                        MsGlow(m.x, m.y, m.z, 0.9f, 0.9f, 0.9f, ArcanistLookViolet);
                    }
                    else
                    {
                        Rgba drop = BloodRed.Mix(Rgba.White, 0.3f * miss);
                        MsBlob(m.x, m.y, m.z, 1.7f, 1.7f, 1.9f, drop); MsSpike(m + V3(0f, 0f, 0.8f), m + V3(0f, 0f, 5f), 1.4f, drop, 7);
                    }
                }
            }
            if (role == 1)                                                                                                    // the healer's halo
            {
                m3Bias = 3f;
                float hz = (kit == Kit.Elementalist ? 62f : kit == Kit.Arcanist && HeroBlender ? 58.5f : kit == Kit.Knight ? 55f : 53.5f) + b + Mathf.Sin(t * 2f) * 0.6f;
                for (int q = 0; q < 2; q++)
                    MsBand(V3(-1f, 0f, hz) + heroHalo, Vector3.right, Vector3.up, 6f, 7.7f, new Rgba(0.45f, 1f, 0.62f), q * MathX.Pi, MathX.Pi);
                m3Bias = 0f;
            }
        }
    }
}
