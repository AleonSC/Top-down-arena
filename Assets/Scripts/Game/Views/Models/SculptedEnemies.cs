using UnityEngine;

namespace Arena
{
    /// Enemies as sculpted figures in the 3D view (Docs/Models3D.md), built with the kit in Sculpt.cs: one for each body type so
    /// far, the samples for the owner's pick: the Grunt (trooper), Brute (hulk), Acolyte (robe), Fencer (duelist), Hornet
    /// (insect), Quarryman (worker) and Shambler (zombie). Each walks, winds up and strikes from the same state as its
    /// top-down look, and its weapon reaches exactly as far. Top-down and first person are never touched.
    /// In units of r / MsUnits: x along its facing, y to its right, z up; a person stands about 50 tall.
    public partial class ArenaApp
    {
        const float MsUnits = 23f;
        bool msOn = true;  // (false: the enemies as before; the preview's SCULPT=-1)

        static Vector3 V3(float x, float y, float z) => new Vector3(x, y, z);

        /// Whether `e` has a sculpted figure in this view.
        bool PvSculpted(Enemy e)
        {
            if (!msOn || !Pv3D)
                return false;
            switch (e.Type)
            {
                case EnemyType.Grunt: case EnemyType.Brute: case EnemyType.Acolyte: case EnemyType.Fencer:
                case EnemyType.Hornet: case EnemyType.Quarryman: case EnemyType.Shambler:
                    return true;
            }
            return false;
        }

        /// The figure in place of the enemy's drawing; false: none for it. What's drawn next lies on its head.
        bool PvSculptModel(Enemy e, V2 pos, float r, Rgba col, float t)
        {
            if (!PvSculpted(e) || !PvModelBegin(pos))
                return false;
            Rgba edge = (Game.IsReaperCult(e.Type) ? CultTint(e) : e.Def.Color).Mix(Rgba.White, 0.15f).WithAlpha(1f);
            float wide = r * 5f;
            if (PvOffScreen(pos.X - wide, pos.Y - wide, 0f, pos.X + wide, pos.Y + wide, r * 3f))
            {
                PvModelEnd();
                return true;
            }
            MsBegin(pos, e.Facing, r / MsUnits, edge);
            mWhite = e.Flash > 0f || JuiceFlash(e) ? 0.7f * HitFlashMix(e) : 0f;
            mAlpha = col.A;  // (spawning: a ghost of itself)
            col = col.WithAlpha(1f);
            float top = e.Type == EnemyType.Hornet ? 40f : e.Type == EnemyType.Brute || e.Type == EnemyType.Shambler ? 46f : 52f;
            if (!MsAgain(e.Id, e.Facing, e.Phase))
            {
                switch (e.Type)
                {
                    case EnemyType.Grunt: MsGrunt(e, col, t); break;
                    case EnemyType.Brute: MsBrute(e, col, t); break;
                    case EnemyType.Acolyte: MsAcolyte(e, col, t); break;
                    case EnemyType.Fencer: MsFencer(e, col, t); break;
                    case EnemyType.Hornet: MsHornet(e, col, t); break;
                    case EnemyType.Quarryman: MsQuarryman(e, col, t); break;
                    case EnemyType.Shambler: MsShambler(e, col, t); break;
                }
                MsEnd(e.Id, e.Facing, e.Phase);
            }
            PvModelEnd();
            pvMode = 3;
            pvLift = top * mU;
            pvTopShift = V2.Zero;
            pvEnemyLid = true;
            return true;
        }

        /// Two legs walking, knees bending forward: hips `gap` apart at height `hip`; how far the body bobs with the step.
        float MsLegs(Enemy e, float hip, float gap, float thick, Rgba thigh, Rgba shin, Rgba boot, float stride = 9f)
        {
            M3Walk(e.Id, out float swing, out float amt, out V2 mv);
            for (int s = -1; s <= 1; s += 2)
            {
                float k = swing * s * stride * amt, up = Mathf.Max(0f, -swing * s) * 0f + Mathf.Max(0f, Mathf.Cos(swing * 1.57f)) * (s * swing > 0f ? 3f : 0f) * amt;
                Vector3 foot = V3(mv.X * k, s * gap * 1.15f + mv.Y * k, 4f + up), knee = V3(1f, 0.12f * s, 0f);
                MsArm(V3(0f, s * gap * 0.8f, hip), foot, knee, hip - 3f, thick * 1.15f, thick * 0.85f, thick * 0.75f, thigh, shin);
                MsBlob(foot.x + 2f, foot.y, foot.z - 1.2f, thick * 1.75f, thick * 1.05f, thick * 0.8f, boot);
            }
            return Mathf.Abs(swing) * amt * 1.3f;
        }

        static readonly Rgba MsSuit = new Rgba(0.17f, 0.18f, 0.24f), MsBoot = new Rgba(0.12f, 0.12f, 0.15f), MsSteel = new Rgba(0.62f, 0.66f, 0.74f),
            MsGun = new Rgba(0.2f, 0.22f, 0.28f), MsLeather = new Rgba(0.34f, 0.22f, 0.14f);

        /// The Grunt: a foot soldier in red plate over a dark suit, its helmet the red triangle it is from above, a lit visor, a blaster.
        void MsGrunt(Enemy e, Rgba col, float t)
        {
            Rgba dark = col.Mix(MsBoot, 0.5f), lit = col.Mix(Rgba.White, 0.25f);
            float b = MsLegs(e, 18f, 6f, 3.4f, MsSuit, dark, MsBoot);
            msGloss = 0.1f;
            MsO(0f, 15f + b, 6.5f, 8f); MsO(0f, 19f + b, 6f, 7.5f); MsO(0.5f, 27f + b, 7.5f, 10.5f); MsO(0f, 32f + b, 5.5f, 8.5f); MsO(0f, 35f + b, 3f, 4f);
            MsLathe(MsSuit);
            msGloss = 0.6f;
            MsPart(V3(5.2f, 0f, 27f + b), -0.18f);
            MsBox(0f, 0f, 0f, 3.2f, 8.6f, 5.4f, 1.8f, col);              // the chest plate
            MsBox(2.6f, 0f, -0.5f, 1.2f, 2f, 3.2f, 0.7f, lit);            // its keel
            MsWhole();
            MsBox(0f, 0f, 18.5f + b, 7.2f, 8.8f, 1.6f, 0.8f, MsBoot);     // the belt
            MsBox(-7.6f, 0f, 27f + b, 2.8f, 6f, 6f, 1.2f, dark);          // the power pack
            MsLimb(V3(-9.5f, 3.4f, 24f + b), V3(-9.5f, 3.4f, 33f + b), 1.5f, 1.5f, MsGun);
            MsLimb(V3(-9.5f, -3.4f, 24f + b), V3(-9.5f, -3.4f, 33f + b), 1.5f, 1.5f, MsGun);
            // both hands on the blaster
            Vector3 grip = V3(9f, 5.5f, 22.5f + b), fore = V3(17f, 2.5f, 23f + b);
            msGloss = 0.15f;
            MsArm(V3(0f, 10.8f, 30.5f + b), grip, V3(-0.4f, 1f, -0.5f), 19f, 2.9f, 2.6f, 2.3f, MsSuit, MsSuit);
            MsArm(V3(0f, -10.8f, 30.5f + b), fore, V3(-0.2f, -1f, -0.6f), 25f, 2.9f, 2.6f, 2.3f, MsSuit, MsSuit);
            msGloss = 0.6f;
            for (int s = -1; s <= 1; s += 2)
            {
                MsPart(V3(0f, s * 11.6f, 32f + b), 0f, 0f, -s * 0.35f);
                MsBlob(0f, 0f, 0f, 5.4f, 4.6f, 3.9f, col);                // the shoulder plates
                MsWhole();
            }
            MsPart(V3(13f, 4f, 23.5f + b), 0f, -0.06f);
            MsBox(0f, 0f, 0f, 7f, 1.9f, 2.6f, 0.7f, MsGun);
            MsBox(-8f, 0f, -0.6f, 3f, 1.5f, 2f, 0.6f, dark);
            MsBox(1f, 0f, 3f, 3f, 0.9f, 0.9f, 0.4f, MsSteel);
            MsLimb(V3(6f, 0f, 0.4f), V3(14f, 0f, 0.4f), 1.4f, 1.4f, MsSteel);
            MsGlow(15.5f, 0f, 0.4f, 1.3f, 1.3f, 1.3f, new Rgba(1f, 0.72f, 0.4f));
            MsWhole();
            // the helmet: a rounded three-cornered dome, a point ahead
            float z = 35f + b;
            MsBlob(0f, 0f, z + 2f, 5.4f, 5.4f, 5f, MsSuit);
            msTri = 0.26f;
            MsO(0.6f, z + 0.5f, 7.6f, 7.6f); MsO(0.8f, z + 3.6f, 8.8f, 8.8f); MsO(0.6f, z + 7.4f, 9f, 9f); MsO(-0.2f, z + 11f, 7.4f, 7.4f); MsO(-1f, z + 13.4f, 4.4f, 4.4f); MsO(-1.4f, z + 14.2f, 1.4f, 1.4f);
            MsLathe(col, 18);
            m3Bias = 1.5f;
            MsO(0.7f, z + 0.1f, 8f, 8f); MsO(0.8f, z + 1.7f, 8.6f, 8.6f);
            MsLathe(dark, 18);                                            // its rim
            m3Bias = 1.5f;
            MsO(1.3f, z + 4.4f, 8.9f, 8.5f); MsO(1.4f, z + 5.4f, 9.1f, 8.7f); MsO(1.3f, z + 6.4f, 9f, 8.6f);
            MsLathe(new Rgba(1f, 0.93f, 0.66f), 18, 0, 0f, 0f, 1.25f, false);  // the visor, lit, round its front
            msTri = 0f;
            m3Bias = 2f;
            MsPart(V3(-0.6f, 0f, z + 13.4f), 0f);
            MsSpike(V3(3f, 0f, -1.6f), V3(-11f, 0f, 3.6f), 1.9f, lit);    // the crest
            MsWhole();
            m3Bias = 0f;
        }

        /// The Brute: a hulk leaning on its fists, horned, spines down its back, its eyes and veins hotter as its rage grows.
        void MsBrute(Enemy e, Rgba col, float t)
        {
            M3Walk(e.Id, out float swing, out float amt, out V2 mv);
            float rage = Game.BruteRage(e), breath = Mathf.Sin(t * (2.2f + 3f * rage) + e.Id) * 0.6f;
            Rgba hide = col, belly = col.Mix(new Rgba(1f, 0.86f, 0.72f), 0.35f), dark = col.Mix(new Rgba(0.16f, 0.07f, 0.07f), 0.6f),
                bone = new Rgba(0.93f, 0.86f, 0.72f), hot = new Rgba(1f, 0.75f, 0.25f).Mix(new Rgba(1f, 0.3f, 0.12f), rage);
            MsLegs(e, 15f, 7.5f, 4.8f, dark, hide, dark, 7f);
            msGloss = 0.18f;
            MsBlob(-2f, 0f, 16f, 9f, 11f, 6.5f, dark);                       // the hips, in hide shorts
            MsPart(V3(0f, 0f, 25f + breath), 0.5f);
            MsBlob(0f, 0f, 2f, 11f, 15.5f + breath * 0.4f, 11.5f, hide);      // the barrel of its body
            MsBlob(6.5f, 0f, -2f, 6.5f, 10f, 8.5f, belly);
            MsBlob(-3f, 0f, 9f, 9.5f, 14f, 8f, hide);                       // the hump
            for (int k = 0; k < 4; k++)                                       // spines
                MsSpike(V3(-8f - k * 0.8f, 0f, 14f - k * 6f), V3(-17f - k * 0.5f, 0f, 19f - k * 7f), 2.8f - k * 0.3f, bone);
            MsWhole();
            for (int s = -1; s <= 1; s += 2)
            {
                float k = -swing * s * 6f * amt;
                Vector3 sh = V3(3f, s * 16f, 32f + breath), fist = V3(13f + k + mv.X * 2f, s * 17.5f, 7.5f + Mathf.Max(0f, k) * 0.6f);
                MsBlob(sh.x, sh.y, sh.z, 7.8f, 7.2f, 7.4f, hide);
                MsArm(sh, fist, V3(-0.5f, s * 1f, 0f), 29f, 5.6f, 5.8f, 6.6f, hide, hide);
                MsBlob(fist.x + 1f, fist.y, fist.z - 1f, 7.4f, 6.8f, 6.6f, belly);
                for (int q = 0; q < 3; q++)                                   // knuckles
                    MsBlob(fist.x + 6.6f, fist.y + (q - 1) * 4f, fist.z + 1.4f, 2.4f, 2f, 2.4f, hide);
                MsSpike(V3(sh.x - 1f, sh.y + s * 3f, sh.z + 5f), V3(sh.x - 3f, sh.y + s * 10f, sh.z + 13f), 2.6f, bone);
                MsLimb(V3(8.8f, s * 17.6f, 14f), V3(9.6f, s * 17.6f, 17f), 6.6f, 6.6f, dark);  // the wrist wraps
            }
            // the head, thrust ahead between its shoulders
            MsPart(V3(14f, 0f, 34f + breath), 0.1f);
            MsBlob(0f, 0f, 0f, 7f, 6.8f, 6.6f, hide);
            MsBlob(4f, 0f, -3.8f, 5f, 5.6f, 3.6f, belly);                     // the jaw
            m3Bias = 2f;
            MsBlob(4.6f, 0f, 2.9f, 3f, 5.4f, 1.5f, hide.Mix(dark, 0.55f));      // the brow
            for (int s = -1; s <= 1; s += 2)
            {
                MsGlow(6.6f, s * 2.7f, 0.7f, 1f, 1.4f, 0.9f, hot);
                MsSpike(V3(7f, s * 3.4f, -3.4f), V3(9f, s * 4f, 1.6f), 1.1f, bone, 5);  // tusks
            }
            m3Bias = 0f;
            for (int s = -1; s <= 1; s += 2)
            {
                MsLimb(V3(-1f, s * 4.5f, 4f), V3(-0.5f, s * 10f, 6.5f), 2.4f, 2f, bone);
                MsSpike(V3(-0.5f, s * 10f, 6.5f), V3(5f, s * 13f, 13f), 2f, bone);
            }
            MsWhole();
        }

        /// The Acolyte: a cultist in a long robe, a deep hood with two lights in it, a sickle on a haft swung across its cone.
        void MsAcolyte(Enemy e, Rgba col, float t)
        {
            M3Walk(e.Id, out float swing, out float amt, out V2 mv);
            Rgba robe = col.Mix(MsBoot, 0.38f), deep = col.Mix(MsBoot, 0.72f), trim = col.Mix(Rgba.White, 0.3f), bone = CultBone;
            float b = Mathf.Abs(swing) * amt, sway = swing * amt * 1.6f, back = -amt * 3f;
            msGloss = 0.08f;
            MsO(back - 1f + mv.X * sway, 0.5f, 13f, 13.5f); MsO(back * 0.7f, 6f, 11f, 11.5f); MsO(0f, 14f + b, 8.6f, 9.6f); MsO(0f, 20f + b, 7f, 8f);
            MsO(0.5f, 28f + b, 7.6f, 10.8f); MsO(0f, 33f + b, 5.4f, 7.6f); MsO(0f, 35f + b, 3f, 4f);
            MsLathe(robe, 20, 0, 0.09f, t * 0.3f * amt);
            MsO(back - 1f + mv.X * sway, 0.2f, 13.4f, 13.9f); MsO(back - 0.7f + mv.X * sway, 2.4f, 12.8f, 13.2f);
            m3Bias = 1f; MsLathe(trim, 20, 0, 0.09f, t * 0.3f * amt); m3Bias = 0f;  // the hem
            MsO(0f, 19f + b, 7.7f, 8.8f); MsO(0f, 21.5f + b, 7.7f, 8.8f);
            m3Bias = 1f; MsLathe(MsLeather); m3Bias = 0f;                    // the rope belt
            MsLimb(V3(7.4f, -3f, 19f + b), V3(8.6f, -3.6f, 9f + b), 1f, 0.8f, MsLeather);
            MsBox(6.6f, 0f, 27f + b, 1.6f, 2.6f, 6.5f, 0.6f, deep);          // the stole
            // the shoulder cape
            MsO(0f, 27.5f + b, 9.6f, 14f); MsO(0f, 32.5f + b, 7.6f, 11f); MsO(0.5f, 36f + b, 4.4f, 5.4f);
            m3Bias = 0.6f; MsLathe(deep, 18, 0, 0.05f); m3Bias = 0f;
            // the sickle: its haft out along the swing, the blade's tip on the cone's rim
            float rel = SwordRel(e), reach = Game.SwordReachOf(e.Type) / mU, inner = Game.SwordInnerOf(e.Type) / mU, hz = 24f + b;
            Vector3 d = V3(Mathf.Cos(rel), Mathf.Sin(rel), 0f), q = V3(-Mathf.Sin(rel), Mathf.Cos(rel), 0f), hand = d * Mathf.Min(inner, 17f) + V3(0f, 0f, hz);
            MsArm(V3(0f, 10f, 30f + b), hand, V3(-0.3f, 0.7f, -0.7f), 24f, 3.6f, 4.2f, 5f, robe, robe);  // wide sleeves
            MsArm(V3(0f, -10f, 30f + b), d * 8f + V3(0f, 0f, hz - 1f), V3(-0.3f, -0.8f, -0.6f), 22f, 3.6f, 4.2f, 5f, robe, robe);
            MsBlob(hand.x, hand.y, hand.z, 2.6f, 2.6f, 2.6f, bone);
            Vector3 head = d * (reach - 15f / mU) + V3(0f, 0f, hz + 2f);
            MsLimb(d * 4f + V3(0f, 0f, hz - 1f), head, 1.4f, 1.3f, MsLeather);
            MsBlob(head.x, head.y, head.z, 2.4f, 2.4f, 2.4f, trim);
            msGloss = 1f;
            const int bn = 7;
            float br = 15f / mU;
            Vector3 cc = head - q * br;
            for (int k = 0; k <= bn; k++)                                     // the crescent, thinning to its point
            {
                float an = 1.65f - k * 2.7f / bn, w = 4.2f * Mathf.Sin(Mathf.PI * (0.25f + 0.74f * k / bn)) + 0.1f;
                Vector3 o = d * Mathf.Cos(an) + q * Mathf.Sin(an);
                MsE(cc + o * (br + w * 0.3f), cc + o * (br - w * 0.7f) + V3(0f, 0f, 1.6f));
            }
            MsSheet(bone.Mix(Rgba.White, 0.3f));
            // the hood and what's in it
            msGloss = 0.08f;
            MsPart(V3(1f, 0f, 41f + b), 0.12f);
            MsBlob(0f, 0f, 0f, 7.6f, 7f, 8f, robe);
            MsSpike(V3(-3f, 0f, 4f), V3(-13f, 0f, 6.5f), 5.6f, robe, 10);     // its peak, fallen back
            m3Bias = 1f;
            MsBlob(4.4f, 0f, -0.6f, 4f, 5.2f, 6f, trim);                      // the hood's lip
            m3Bias = 2f;
            MsBlob(6f, 0f, -0.8f, 3.2f, 4.2f, 5f, new Rgba(0.05f, 0.03f, 0.07f));
            m3Bias = 3f;
            for (int s = -1; s <= 1; s += 2)
                MsGlow(8.9f, s * 1.9f, 0.4f, 0.8f, 1.3f, 0.9f, new Rgba(1f, 0.95f, 0.8f));
            m3Bias = 0f;
            MsWhole();
        }

        /// The Fencer: a masked duelist in a dark tailcoat piped in pale blue, a plumed hat, a half cape, the foil drawn back
        /// to wind up and thrust straight down the line as it leaps.
        void MsFencer(Enemy e, Rgba col, float t)
        {
            M3Walk(e.Id, out float swing, out float amt, out V2 mv);
            Rgba coat = new Rgba(0.17f, 0.19f, 0.3f), hose = new Rgba(0.78f, 0.8f, 0.9f), pipe = col;
            bool wind = e.Phase == 1, leap = e.Phase == 2;
            float b = MsLegs(e, 19f, 4.6f, 2.5f, hose, hose, MsBoot, 10f), lean = leap ? 0.5f : wind ? -0.2f : 0.05f;
            msGloss = 0.12f;
            for (int s = -1; s <= 1; s += 2)                                  // the coat's tails
            {
                float fl = Mathf.Sin(t * 5f + s) * (0.6f + amt) + amt * 5f + (leap ? 6f : 0f);
                MsE(V3(-3f, s * 0.6f, 21f + b), V3(-2f, s * 7f, 21f + b));
                MsE(V3(-7f - fl * 0.5f, s * 1.2f, 13f + b), V3(-5f - fl * 0.4f, s * 8.4f, 14f + b));
                MsE(V3(-10f - fl, s * 3.4f, 5f + fl * 0.5f), V3(-8.5f - fl, s * 6f, 6f + fl * 0.5f));
                MsSheet(coat);
            }
            MsPart(V3(0f, 0f, 17f + b), lean);
            MsO(0f, 0f, 5.4f, 6.8f); MsO(0f, 4f, 4.8f, 6f); MsO(0.6f, 11f, 6f, 8.6f); MsO(0f, 15.5f, 4.4f, 6.8f); MsO(0f, 18f, 2.4f, 3f);
            MsLathe(coat);
            m3Bias = 1f;
            MsBox(5.6f, 0f, 9.5f, 0.9f, 1f, 6.5f, 0.4f, pipe);                // the row of buttons
            MsBlob(4.4f, 0f, 16.5f, 2.6f, 3.4f, 2.4f, Rgba.White);            // the cravat
            MsO(0f, 3.4f, 5.5f, 6.7f); MsO(0f, 5f, 5.5f, 6.7f); MsLathe(CourtGold);
            m3Bias = 0f;
            float cw = Mathf.Sin(t * 4f + e.Id) * 1.2f + amt * 5f;           // the half cape off its left shoulder
            MsE(V3(3f, -7.5f, 16.5f), V3(-4f, -2f, 17.5f)); MsE(V3(2f, -11.5f, 11f), V3(-7f, -5f, 11f)); MsE(V3(-1f - cw, -13.5f, 2f), V3(-10f - cw, -6f, 3f));
            MsE(V3(-3f - cw * 1.6f, -14f, -7f), V3(-12f - cw * 1.6f, -6.5f, -6f));
            MsSheet(new Rgba(0.6f, 0.13f, 0.25f), 0.5f);
            // the sword arm and the foil
            float ang = leap ? 0f : wind ? 0.6f : 0.25f, len = 1.6f * MsUnits;
            Vector3 hand = leap ? V3(17f, 5f, 13f) : wind ? V3(-2f, 14f, 15f) : V3(12f, 9f, 9f), sh = V3(0f, 8f, 14f);
            MsArm(sh, hand, V3(-0.2f, 1f, -0.5f), 18.5f, 2.7f, 2.3f, 2f, coat, coat);
            MsBlob(hand.x, hand.y, hand.z, 2.2f, 2.2f, 2.2f, Rgba.White);
            MsArm(V3(0f, -8f, 14f), leap ? V3(-12f, -11f, 17f) : V3(-6f, -10f, 5.5f), V3(-0.6f, -1f, 0f), 18.5f, 2.7f, 2.3f, 2f, coat, coat);
            Vector3 fd = V3(Mathf.Cos(ang), Mathf.Sin(ang) * 0.6f, Mathf.Sin(lean) + (wind ? 0.25f : 0f)).normalized;
            msGloss = 1f;
            MsBlob(hand + fd * 2.6f, fd, V3(-fd.y, fd.x, 0f).normalized, Vector3.forward, 0.9f, 3.4f, 3.4f, CourtGold);
            MsLimb(hand + fd * 3f, hand + fd * (len * 0.7f), 0.75f, 0.6f, new Rgba(0.95f, 0.96f, 1f), 6);
            MsSpike(hand + fd * (len * 0.7f), hand + fd * len, 0.6f, new Rgba(0.95f, 0.96f, 1f), 5);
            // the head: a white mask under a wide brimmed hat, its plume
            msGloss = 0.3f;
            MsPart(MsAt(V3(1f, 0f, 22.5f)), 0f);
            MsBlob(0f, 0f, 0f, 5f, 5f, 5.8f, new Rgba(0.12f, 0.12f, 0.17f));
            m3Bias = 1.5f;
            MsBlob(1.8f, 0f, -0.4f, 4.2f, 4.5f, 5.3f, CourtMask);
            m3Bias = 3.5f;
            for (int s = -1; s <= 1; s += 2)
                MsBlob(V3(5.4f, s * 2f, 0.3f), Vector3.right, V3(0f, 1f, 0.25f * s), Vector3.forward, 0.8f, 1.4f, 0.8f, new Rgba(0.04f, 0.04f, 0.07f), false);
            MsSpike(V3(5.4f, 0f, -0.6f), V3(8.6f, 0f, -2.2f), 1f, CourtMask, 5);  // its beak
            m3Bias = 0f;
            msGloss = 0.1f;
            MsO(-0.5f, 3.2f, 10.5f, 9.5f); MsO(-0.5f, 4.2f, 10.8f, 9.8f); MsO(-0.8f, 4.8f, 5.6f, 5.4f); MsO(-1.2f, 9f, 4.6f, 4.6f); MsO(-1.4f, 9.8f, 2.6f, 2.6f);
            MsLathe(coat);
            MsO(-0.8f, 4.9f, 5.8f, 5.6f); MsO(-0.9f, 6.3f, 5.5f, 5.3f);
            m3Bias = 1f; MsLathe(pipe); m3Bias = 0f;
            MsLimb(V3(-1f, 5.4f, 6f), V3(-7f, 7f, 10f), 1.6f, 2.2f, pipe);
            MsSpike(V3(-7f, 7f, 10f), V3(-16f, 6f, 7f - amt * 2f), 2.3f, pipe);
            MsWhole();
        }

        /// The Hornet: a flying insect, its banded abdomen curled under, the glossy thorax, big eyes, six dangling legs and the
        /// lance it charges with; four wings blurring.
        void MsHornet(Enemy e, Rgba col, float t)
        {
            var o = HiveSpecOf(e.Type);
            float bob = Mathf.Sin(t * 5f + e.Id) * 1.5f, flap = Mathf.Sin(t * o.Flap + e.Id);
            Rgba shell = new Rgba(0.13f, 0.09f, 0.1f), hot = col, lit = col.Mix(new Rgba(1f, 0.85f, 0.45f), 0.45f);
            MsPart(V3(0f, 0f, 27f + bob), 0.12f);
            msGloss = 0.8f;
            MsBlob(0f, 0f, 0f, 8.6f, 7f, 7f, hot);                            // the thorax and its dark saddle
            m3Bias = 1f; MsBlob(-1f, 0f, 2f, 6.6f, 4.6f, 5.8f, shell); m3Bias = 0f;
            for (int k = 0; k < 6; k++)                                       // the abdomen: bands, curling down to the sting
            {
                float u = k / 5f, x = -10f - k * 4.4f + u * u * 2f, z = 1f - u * u * 9f, w = 7.6f * Mathf.Sin(Mathf.PI * (0.3f + 0.62f * u));
                MsBlob(x, 0f, z, 3.9f, w, w * 0.95f, k % 2 == 0 ? hot : shell);
            }
            MsSpike(V3(-31f, 0f, -9f), V3(-36f, 0f, -16f), 1.6f, shell);
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 3; k++)
                {
                    float x = 5f - k * 5f;
                    MsArm(V3(x, s * 4.5f, -4f), V3(x - 5f + k * -1.5f, s * 10f, -15f + Mathf.Sin(t * 6f + k) * 0.8f), V3(0.6f, s * 1f, 0.7f), 17f, 1.1f, 0.9f, 0.6f, shell, shell);
                }
            // the head: eyes, feelers, mandibles, the lance
            MsBlob(11.5f, 0f, -0.5f, 5f, 5.6f, 5.2f, hot);
            for (int s = -1; s <= 1; s += 2)
            {
                m3Bias = 1f; MsBlob(13f, s * 4f, 1.2f, 3f, 2.4f, 3.4f, new Rgba(0.09f, 0.05f, 0.08f)); m3Bias = 2f;
                MsGlow(14.6f, s * 4.7f, 2.8f, 0.7f, 0.7f, 0.9f, lit); m3Bias = 0f;
                MsArm(V3(13f, s * 1.8f, 4f), V3(20f, s * 7f, 9f), V3(-0.3f, 0f, 1f), 12f, 0.7f, 0.6f, 0.5f, shell, shell);
                MsSpike(V3(15f, s * 2.6f, -2.6f), V3(20f, s * 0.8f, -4f), 1.3f, shell, 5);
            }
            msGloss = 1f;
            float reach = (12f + 8f) * MsUnits / 12f;
            MsLimb(V3(14f, 0f, -1.6f), V3(20f, 0f, -1.8f), 2f, 1.6f, shell);
            MsSpike(V3(20f, 0f, -1.8f), V3(reach, 0f, -2f), 1.7f, new Rgba(1f, 0.97f, 0.88f));
            // the wings: two pairs, their veins in the hot colour
            msGloss = 0.6f;
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 2; k++)
                {
                    float lift = flap * (k == 0 ? 7f : -5f), len = k == 0 ? 25f : 17f, x0 = 1f - k * 4f, sweep = k == 0 ? -9f : -14f;
                    var pane = new Rgba(1f, 0.93f, 0.85f, 0.42f);
                    for (int q = 0; q <= 5; q++)
                    {
                        float u = q / 5f, wd = (k == 0 ? 4.6f : 3.8f) * Mathf.Sin(Mathf.PI * (0.12f + 0.84f * u)), x = x0 + sweep * u * u, y = s * (3f + len * u), z = 6f + (lift + 6f) * u;
                        MsE(V3(x + wd * 0.7f, y, z), V3(x - wd, y, z - 0.5f));
                    }
                    MsSheet(pane, 3f, false);
                    m3Bias = 4f;
                    MsLimb(V3(x0 + 0.8f, s * 3f, 6f), V3(x0 + sweep * 0.6f + 2.2f, s * (3f + len * 0.8f), 6f + (lift + 6f) * 0.8f), 0.7f, 0.35f, hot, 5);
                    m3Bias = 0f;
                }
            MsWhole();
        }

        /// The Quarryman: a broad digger in dusty overalls and a hi-vis vest, a beard, a hard hat with its lamp lit, a pickaxe on
        /// its shoulder that comes down across its front when you're close.
        void MsQuarryman(Enemy e, Rgba col, float t)
        {
            Rgba cloth = col, dark = col.Mix(MsBoot, 0.45f), skin = new Rgba(0.83f, 0.62f, 0.47f), beard = new Rgba(0.42f, 0.25f, 0.14f);
            float b = MsLegs(e, 17f, 7f, 4.2f, dark, dark, MsLeather, 8f);
            float near = HiveNearestPlayer(e.Disp), swing = near < e.Radius * 3.2f ? 0.5f + 0.5f * Mathf.Sin(t * 9f) : 0f;
            msGloss = 0.08f;
            MsO(0f, 13f + b, 8f, 10.5f); MsO(1f, 19f + b, 10f, 13f); MsO(1f, 26f + b, 9.6f, 13.6f); MsO(0f, 32f + b, 7.4f, 11f); MsO(0f, 35f + b, 4f, 5.5f);
            MsLathe(cloth, 16);
            m3Bias = 1f;
            MsO(1f, 17.4f + b, 10.3f, 13.2f); MsO(1f, 20f + b, 10.7f, 13.7f); MsLathe(MsLeather, 16);  // the tool belt
            MsBox(11.4f, 0f, 18.8f + b, 0.9f, 2.4f, 1.9f, 0.5f, CourtGold);
            msGloss = 0.3f;
            MsO(1f, 24f + b, 10.3f, 14.1f); MsO(1f, 26f + b, 10.2f, 14.2f); MsLathe(new Rgba(0.98f, 0.95f, 0.75f), 16);  // the bright band
            for (int s = -1; s <= 1; s += 2)
            {
                MsPart(V3(1f, s * 7f, 29f + b), 0f);
                MsLimb(V3(8.6f, 0f, -8f), V3(7.4f, 0f, 2f), 1.8f, 1.8f, QuarryVest, 6);
                MsLimb(V3(7.4f, 0f, 2f), V3(-1f, 0f, 5.6f), 1.8f, 1.8f, QuarryVest, 6);
                MsLimb(V3(-1f, 0f, 5.6f), V3(-9f, 0f, -1f), 1.8f, 1.8f, QuarryVest, 6);
                MsWhole();
            }
            m3Bias = 0f;
            msGloss = 0.1f;
            MsBox(2f, -13.6f, 16f + b, 3f, 2.2f, 3.6f, 0.9f, MsLeather);       // a pouch on its hip
            // the pickaxe, held in both hands
            float ha = Mathf.Lerp(0.15f, -1.9f, swing), hz = Mathf.Lerp(30f, 20f, swing) + b, rise = Mathf.Lerp(0.55f, -0.15f, swing);
            Vector3 d = V3(Mathf.Cos(ha) * Mathf.Cos(rise), Mathf.Sin(ha) * Mathf.Cos(rise), Mathf.Sin(rise)), q = V3(-Mathf.Sin(ha), Mathf.Cos(ha), 0f), up = Vector3.Cross(d, q);
            Vector3 grip = V3(11f, 11f - swing * 5f, hz - 7f), head = grip + d * (1.2f * MsUnits), tail = grip - d * 8f;
            MsLimb(tail, head + d * 1.5f, 1.4f, 1.6f, QuarryHaft);
            msGloss = 0.9f;
            MsBox(head, d, q, up, V3(2f, 3f, 2.4f), 0.7f, QuarrySteel);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 mid = head + q * (s * 7f) - d * 1f;
                MsLimb(head + q * (s * 2f), mid, 1.9f, 1.6f, QuarrySteel, 6);
                MsSpike(mid, head + q * (s * 15f) - d * 5f, 1.6f, QuarrySteel, 6);
            }
            msGloss = 0.1f;
            Vector3 second = tail + d * 3f;
            MsArm(V3(0f, 13f, 30f + b), grip, V3(-0.4f, 1f, -0.5f), 21f, 4.4f, 3.7f, 3.2f, cloth, skin);
            MsArm(V3(0f, -13f, 30f + b), second, V3(-0.2f, -1f, -0.7f), 25f, 4.4f, 3.7f, 3.2f, cloth, skin);
            MsBlob(grip.x, grip.y, grip.z, 3.4f, 3.4f, 3.2f, MsLeather);
            MsBlob(second.x, second.y, second.z, 3.4f, 3.4f, 3.2f, MsLeather);
            // the head
            MsPart(V3(2f, 0f, 40f + b), 0f);
            MsBlob(0f, 0f, 0f, 6.4f, 6.4f, 6.4f, skin);
            m3Bias = 1.5f;
            MsBlob(3f, 0f, -3.6f, 4.8f, 5.8f, 4.8f, beard);
            MsBlob(6.6f, 0f, -0.4f, 1.6f, 1.5f, 1.4f, skin.Mix(new Rgba(0.9f, 0.4f, 0.3f), 0.3f));
            for (int s = -1; s <= 1; s += 2)
                MsBlob(5.9f, s * 2.5f, 1.2f, 0.7f, 0.9f, 0.9f, new Rgba(0.08f, 0.06f, 0.06f));
            m3Bias = 0f;
            msGloss = 0.7f;
            MsO(1f, 2.6f, 10f, 8.8f); MsO(1f, 3.6f, 10f, 8.8f); MsO(0f, 4f, 7.7f, 7.7f); MsO(0f, 7f, 6.9f, 6.9f); MsO(-0.3f, 9.4f, 4.4f, 4.4f); MsO(-0.3f, 10.2f, 1.6f, 1.6f);
            MsLathe(QuarryHat, 16);
            m3Bias = 1.5f;
            MsLimb(V3(5f, 0f, 8f), V3(-5.6f, 0f, 8f), 1.2f, 1.2f, QuarryHat.Mix(QuarryHatDark, 0.4f), 6);  // its ridge
            MsBox(7.4f, 0f, 6.4f, 1.6f, 2.4f, 2.2f, 0.6f, MsGun);
            m3Bias = 3f;
            MsGlow(9f, 0f, 6.4f, 0.9f, 1.8f, 1.7f, new Rgba(1f, 0.97f, 0.78f));
            m3Bias = 0f;
            MsWhole();
        }

        /// The Shambler: one of the infected, stooped, dragging a foot, its arms out ahead: green flesh through a torn shirt, bared
        /// ribs, a slack jaw, lit eyes and spore caps grown from its back.
        void MsShambler(Enemy e, Rgba col, float t)
        {
            float sway = Mathf.Sin(t * 1.7f + e.Id * 1.3f), k = 0.7f + 0.06f * ((e.Id * 7) % 5);
            bool soul = (e.Phase & Zombies.PhCalled) != 0;
            Rgba flesh = col.Mix(new Rgba(0.55f, 0.6f, 0.45f), 0.25f), dark = col.Mix(new Rgba(0.07f, 0.12f, 0.08f), 0.65f),
                shirt = new Rgba(0.42f, 0.37f, 0.42f).Mix(col, 0.12f), jeans = new Rgba(0.22f, 0.26f, 0.36f), bone = new Rgba(0.88f, 0.86f, 0.72f),
                eye = soul ? SoulEye : new Rgba(0.92f, 1f, 0.5f);
            float b = MsLegs(e, 17f, 5.4f, 3f, jeans, flesh, dark, 7f);
            msGloss = 0.15f;
            MsBlob(-1f, 0f, 17f, 6f, 7.6f, 4.6f, jeans);
            MsPart(V3(-1f, 0f, 18f + b), 0.42f, 0f, sway * 0.08f);
            MsO(0f, 0f, 5.4f, 7f); MsO(0f, 5f, 5.4f, 7f); MsO(0.6f, 12f, 7f, 10f); MsO(0f, 17f, 5f, 8f); MsO(0f, 19.5f, 2.6f, 3.4f);
            MsLathe(shirt, 14, 0, 0.05f);
            m3Bias = 1.2f;
            MsBlob(4.6f, 2.5f, 8.5f, 2.9f, 4f, 5f, dark);                    // the wound, and the ribs across it
            m3Bias = 2.4f;
            for (int q = 0; q < 3; q++)
                MsLimb(V3(7f, -0.8f, 6f + q * 2.7f), V3(6f, 5.6f, 6.6f + q * 2.7f), 0.75f, 0.55f, bone, 5);
            m3Bias = 0f;
            MsLimb(V3(-6f, 4f, 13f), V3(-9f, 5f, 17f), 1.4f, 1.1f, bone.Mix(col, 0.4f));   // the spore caps
            MsBlob(-9.6f, 5.2f, 18f, 4f, 4f, 2.6f, col.Mix(Rgba.White, 0.15f));
            MsLimb(V3(-6f, -2f, 14f), V3(-9f, -3f, 19f), 1.4f, 1.1f, bone.Mix(col, 0.4f));
            MsBlob(-9.6f, -3.2f, 20.4f, 5f, 5f, 3.2f, col.Mix(Rgba.White, 0.15f));
            m3Bias = 1.5f;
            MsGlow(-11f, -4.5f, 22.4f, 1.2f, 1.2f, 0.9f, eye); MsGlow(-8.6f, -1f, 23f, 0.9f, 0.9f, 0.7f, eye); MsGlow(-10.4f, 6.4f, 20f, 0.9f, 0.9f, 0.7f, eye);
            m3Bias = 0f;
            Vector3 shR = MsAt(V3(0f, 9.6f, 15f)), shL = MsAt(V3(0f, -9.6f, 15f)), neck = MsAt(V3(2f, 0f, 20f));
            MsWhole();
            for (int s = -1; s <= 1; s += 2)                                  // the reaching arms, one higher
            {
                Vector3 sh = s > 0 ? shR : shL, hand = V3(24f * k + (s > 0 ? 3f : -2f), s * 8.5f, 27f + b + sway * s * 2.5f + (s > 0 ? 3f : -3f));
                MsLimb(sh, sh + (hand - sh) * 0.3f, 3.7f, 3.3f, shirt);       // what's left of the sleeve
                MsArm(sh, hand, V3(0f, s * 0.6f, -1f), 22f, 2.7f, 2.3f, 1.9f, flesh, flesh);
                MsBlob(hand.x + 1.4f, hand.y, hand.z, 2.7f, 2.3f, 1.6f, flesh);
                for (int q = -1; q <= 1; q++)
                    MsSpike(hand + V3(2.6f, q * 1.5f, 0f), hand + V3(6.8f, q * 2.6f, -2.6f), 0.95f, flesh, 5);
            }
            MsPart(neck + V3(2f, 0f, 5f), 0.15f, 0f, 0.28f + sway * 0.1f);    // the head, lolling
            MsBlob(0f, 0f, 0f, 6f, 5.6f, 6.2f, flesh);
            MsBlob(3f, 0f, -4.2f, 4f, 4.2f, 2.6f, flesh.Mix(dark, 0.3f));      // the jaw, slack
            m3Bias = 1.5f;
            MsBlob(4.4f, 0f, -2.6f, 2.2f, 3.2f, 1.7f, new Rgba(0.09f, 0.05f, 0.06f));
            for (int s = -1; s <= 1; s += 2)
            {
                MsBlob(4.7f, s * 2.4f, 0.9f, 1.7f, 1.8f, 1.8f, dark);
                m3Bias = 2f; MsGlow(6f, s * 2.4f, 1f, 0.8f, 1.1f, 1.1f, eye); m3Bias = 1.5f;
            }
            MsBlob(-2f, 0f, 2.4f, 5.2f, 5.4f, 4.6f, new Rgba(0.2f, 0.19f, 0.16f));  // the matted hair
            m3Bias = 0f;
            MsWhole();
        }
    }
}
