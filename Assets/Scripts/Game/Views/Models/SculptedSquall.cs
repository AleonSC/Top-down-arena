using UnityEngine;

namespace Arena
{
    /// The Storm Herald's faction, the Squall, as sculpted figures in the 3D view (Docs/Models3D.md; the kit: Sculpt.cs): storm crews in dark
    /// slickers with copper gear, and weather that walks. Its lines and marks stay SquallLook.cs's.
    ///   Dust Devil  a whirl of wind      Squall Gunner  a wind cannon, a vane on its back    Grounder  a copper shield with three rods
    ///   Pylon  a coil tower on three legs    Lineman  a coil pack and a forked prod    Thunderhead  a storm cloud    Stormcaller  a staff under a cloud
    public partial class ArenaApp
    {
        static readonly Rgba MsCopper = new Rgba(0.86f, 0.55f, 0.3f), MsSlicker = new Rgba(0.17f, 0.23f, 0.31f), MsPlate = new Rgba(0.42f, 0.5f, 0.6f);

        /// A crew body on its legs: a belted coat in `cloth`, a chest plate and pads in `plate`. (Legs apart: MsLegs.)
        void MsTorso(Rgba cloth, Rgba plate, Rgba trim, float b, float broad = 1f)
        {
            msGloss = 0.15f;
            MsO(0f, 11f + b, 8.4f * broad, 10.4f * broad); MsO(0f, 18f + b, 7f * broad, 8.8f * broad); MsO(0.5f, 26f + b, 8.4f * broad, 11.4f * broad); MsO(0f, 32f + b, 6.2f * broad, 9.2f * broad); MsO(0f, 35f + b, 3.2f, 4.4f);
            MsLathe(cloth, 16);
            m3Bias = 1f;
            MsO(0f, 17f + b, 7.9f * broad, 9.7f * broad); MsO(0f, 19.4f + b, 7.9f * broad, 9.7f * broad); MsLathe(trim, 16);
            m3Bias = 0f;
            msGloss = 0.6f;
            MsPart(V3(5.6f * broad, 0f, 27f + b), -0.16f);
            MsBox(0f, 0f, 0f, 3.2f, 8.4f * broad, 5f, 1.8f, plate);
            MsWhole();
            for (int s = -1; s <= 1; s += 2)
                MsBlob(0f, s * 11.8f * broad, 32f + b, 5f, 4.6f, 3.8f, plate);
        }

        /// Both arms from a crew body to its hands, gloved.
        void MsHands(Vector3 right, Vector3 left, Rgba cloth, Rgba glove, float b, float broad = 1f)
        {
            msGloss = 0.15f;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 h = s > 0 ? right : left;
                MsArm(V3(0f, s * 11f * broad, 30.5f + b), h, V3(-0.4f, s * 1f, -0.5f), 21f, 3.2f, 2.8f, 2.5f, cloth, cloth);
                MsBlob(h.x, h.y, h.z, 2.8f, 2.8f, 2.7f, glove);
            }
        }

        /// A round helmet with a lit visor across it, a ridge over the top.
        void MsHelm(Rgba shell, Rgba visor, Rgba trim, float b, float x = 1f)
        {
            MsPart(V3(x, 0f, 40.5f + b), 0.05f);
            msGloss = 0.8f;
            MsBlob(0f, 0f, 0f, 7f, 6.8f, 7.2f, shell);
            m3Bias = 1.4f;
            MsBlob(3f, 0f, -3.6f, 4.8f, 5f, 3.2f, shell.Mix(MsBoot, 0.4f));      // the chin guard
            m3Bias = 2.4f;
            MsGlow(4.6f, 0f, 0.7f, 3.2f, 5.2f, 1.7f, visor);
            m3Bias = 1f;
            for (int k = 0; k < 4; k++)
                MsLimb(MsArcXZ(0.5f + k * 0.62f, 7.4f), MsArcXZ(1.12f + k * 0.62f, 7.4f), 1.2f, 1.2f, trim, 6);
            m3Bias = 0f;
            MsWhole();
        }

        static Vector3 MsArcXZ(float a, float r) => new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);

        /// The Dust Devil: ribbons of wind winding up a funnel, dust flying round it, two lit eyes in the middle.
        void MsDustDevil(Enemy e, Rgba col, float t)
        {
            if (BmDustDevil(e, t))
                return;  // (made in Blender: SquallBlender.cs)
            MsWalk(e, out float swing, out float amt, out V2 mv);
            Rgba wind = SqWind.Mix(col, 0.4f), pale = SqWind.Mix(Rgba.White, 0.4f);
            float wob = Mathf.Sin(t * 5f + e.Id) * 1.5f;
            MsO(0f, 1f, 2f, 2f); MsO(wob * 0.3f, 12f, 6f, 6f); MsO(-wob * 0.5f, 26f, 11f, 11f); MsO(wob, 40f, 17f, 17f);
            MsLathe(wind.WithAlpha(0.28f), 16, 0, 0f, 0f, 0f, false);
            for (int k = 0; k < 4; k++)
            {
                float spin = t * 8f + e.Id + k * 1.571f;
                for (int i = 0; i < 11; i++)
                {
                    float u = i / 10f, h = 2f + u * 40f, R = 3f + 17f * Mathf.Pow(u, 1.15f), a = spin + u * 4.4f, w = 4.4f * Mathf.Sin(Mathf.PI * (0.08f + 0.84f * u));
                    MsE(MsRound(a, R, h - w * 0.5f), MsRound(a, R * 1.06f, h + w * 0.7f));
                }
                MsSheet(k % 2 == 0 ? wind : pale);
            }
            for (int k = 0; k < 7; k++)                                         // dust and grit caught up in it
            {
                float a = t * (6f + k % 3) + k * 1.7f + e.Id, z = 5f + k * 5f;
                Vector3 p = MsRound(a, 8f + z * 0.45f, z);
                MsBlob(p.x, p.y, p.z, 1.7f, 1.7f, 1.5f, SqDust);
            }
            m3Bias = 5f;
            for (int s = -1; s <= 1; s += 2)
                MsGlow(13f, s * 4.6f, 30f, 1.2f, 2.2f, 2.8f, Rgba.White);
            m3Bias = 0f;
        }

        /// The Squall Gunner: a trooper in a slicker, a wide-mouthed wind cannon in both hands, a weather vane swaying on its back.
        void MsSquallGunner(Enemy e, Rgba col, float t)
        {
            if (BmSquallGunner(e, t))
                return;  // (made in Blender: SquallBlender.cs)
            float w = e.Winding ? 0.5f + 0.5f * Mathf.Sin(t * 18f) : 0f, side = e.Strafe >= 0f ? 1f : -1f;
            float b = MsLegs(e, 18f, 5.6f, 3.2f, MsSlicker, MsSlicker.Mix(MsBoot, 0.4f), MsBoot);
            MsTorso(MsSlicker, col.Mix(MsPlate, 0.5f), MsCopper, b);
            // the vane: a post, an arrow and a tail leaning to its wind's side
            float va = MathX.Pi + side * 0.55f + 0.3f * Mathf.Sin(t * 5f + e.Id);
            Vector3 top = V3(-8f, 0f, 52f + b), vd = MsRound(va, 1f, 0f);
            MsBox(-8.4f, 0f, 27f + b, 2.4f, 5f, 6f, 1f, MsGun);
            MsLimb(V3(-8f, 0f, 30f + b), top, 0.9f, 0.8f, MsCopper, 6);
            msGloss = 0.9f;
            MsLimb(top - vd * 8f, top + vd * 9f, 0.8f, 0.8f, MsCopper, 6);
            MsSpike(top - vd * 7f, top - vd * 14f, 2.4f, MsCopper, 5);
            MsE(top + vd * 7f + V3(0f, 0f, 1f), top + vd * 7f - V3(0f, 0f, 1f)); MsE(top + vd * 17f + V3(0f, 0f, 6f), top + vd * 17f - V3(0f, 0f, 6f));
            MsSheet(SqWind);
            // the cannon
            MsPart(V3(12f, 4f, 24f + b), -0.03f);
            msGloss = 0.7f;
            MsLimb(V3(-6f, 0f, 0f), V3(12f, 0f, 0f), 4f, 4f, MsGun, 12);
            MsLimb(V3(11f, 0f, 0f), V3(23f, 0f, 0f), 3.8f, 6.4f, col.Mix(MsPlate, 0.35f), 12);  // the horn
            for (int k = 0; k < 3; k++)
                MsLimb(V3(-2f + k * 5f, 0f, 0f), V3(0f + k * 5f, 0f, 0f), 4.7f, 4.7f, MsCopper, 12);
            m3Bias = 2f;
            MsGlow(25.4f + w * 2f, 0f, 0f, 2f + 2f * w, 5f + 3f * w, 5f + 3f * w, SqBlue.Mix(Rgba.White, 0.2f + 0.6f * w));
            m3Bias = 0f;
            MsBox(-2f, 0f, 6f, 5f, 1.2f, 1.6f, 0.6f, MsGun);
            Vector3 hr = MsAt(V3(-4f, 3f, -4f)), hl = MsAt(V3(9f, -4f, -3f));
            MsWhole();
            MsHands(hr, hl, MsSlicker, MsBoot, b);
            MsHelm(col.Mix(MsPlate, 0.55f).Mix(MsBoot, 0.2f), SqBlue.Mix(Rgba.White, 0.4f), MsCopper, b);
        }

        /// The Grounder: a heavy behind a curved copper shield, three lightning rods on its rim; the charge it has drunk fills across it.
        void MsGrounder(Enemy e, Rgba col, float t)
        {
            if (BmGrounder(e, t))
                return;  // (made in Blender: SquallBlender.cs)
            float charge = Mathf.Clamp01(e.Phase / (float)Game.GrounderFull), u = MsUnits;
            Rgba cloth = new Rgba(0.2f, 0.21f, 0.27f);
            float b = MsLegs(e, 17f, 6.6f, 4f, cloth, cloth.Mix(MsBoot, 0.4f), MsBoot, 7f), cx = -0.35f * u, R = 1.55f * u;
            MsTorso(cloth, MsPlate.Mix(MsBoot, 0.25f), MsCopper, b, 1.08f);
            MsHands(V3(18f, 11f, 25f + b), V3(18f, -11f, 25f + b), cloth, MsBoot, b, 1.08f);
            MsHelm(MsPlate.Mix(MsBoot, 0.3f), SqBlue.Mix(Rgba.White, 0.3f + 0.5f * charge), MsCopper, b);
            msGloss = 1f;
            const int n = 10;
            for (int k = 0; k <= n; k++)                                         // the shield
            {
                float a = Mathf.Lerp(-Game.GrounderArc, Game.GrounderArc, k / (float)n);
                MsE(V3(cx, 0f, 0f) + MsRound(a, R + 1f, 7f + b), V3(cx, 0f, 0f) + MsRound(a, R - 2f, 38f + b));
            }
            float over = MsFront() ? 7f : 0f;                                      // (from the front it hides the gloves behind it)
            MsSheet(MsCopper, over);
            m3Bias = over + 1f;
            for (int e2 = 0; e2 < 2; e2++)                                       // its two rolled edges
            {
                float z = e2 == 0 ? 7f : 38f, rr = e2 == 0 ? R + 1f : R - 2f;
                for (int k = 0; k < 6; k++)
                {
                    float a = Mathf.Lerp(-Game.GrounderArc, Game.GrounderArc, k / 6f), a2 = Mathf.Lerp(-Game.GrounderArc, Game.GrounderArc, (k + 1) / 6f);
                    MsLimb(V3(cx, 0f, 0f) + MsRound(a, rr, z + b), V3(cx, 0f, 0f) + MsRound(a2, rr, z + b), 1.6f, 1.6f, MsCopper.Mix(MsBoot, 0.35f), 6);
                }
            }
            m3Bias = over + 3f;
            if (charge > 0f)
            {
                int m = Mathf.Clamp(Mathf.CeilToInt(n * charge), 2, n);
                for (int k = 0; k <= m; k++)
                {
                    float a = Mathf.Lerp(-Game.GrounderArc, Mathf.Lerp(-Game.GrounderArc, Game.GrounderArc, charge), k / (float)m), j = (k & 1) * 3f;
                    MsE(V3(cx, 0f, 0f) + MsRound(a, R + 1.4f, 20f + b + j), V3(cx, 0f, 0f) + MsRound(a, R + 1.2f, 24f + b + j));
                }
                MsSheet(SqBlue.Mix(Rgba.White, 0.25f), 0f, false);
            }
            m3Bias = 0f;
            for (int k = -1; k <= 1; k++)                                         // the rods
            {
                Vector3 foot = V3(cx, 0f, 0f) + MsRound(k * 0.7f, R - 2f, 37f + b), tip = V3(cx, 0f, 0f) + MsRound(k * 0.7f, R + 1f, 52f + b);
                MsLimb(foot, tip, 1.3f, 1f, MsCopper, 6);
                bool hot = charge > 0.6f && Mathf.Sin(t * 30f + k) > 0f;
                MsGlow(tip.x, tip.y, tip.z + 1f, hot ? 3.4f : 2.2f, hot ? 3.4f : 2.2f, hot ? 3.4f : 2.2f, hot ? Rgba.White : MsCopper.Mix(SqBlue, charge));
            }
        }

        /// The Pylon: a coil tower on three legs, copper rings up it, a globe on top that glows, flickers and fires.
        void MsPylon(Enemy e, Rgba col, float t)
        {
            if (BmPylon(e, t))
                return;  // (made in Blender: SquallBlender.cs)
            MsWalk(e, out float swing, out float amt, out V2 mv);
            bool hot = e.Phase == Game.PylonFiring, warm = e.Phase == Game.PylonFlicker;
            Rgba steel = new Rgba(0.3f, 0.36f, 0.46f), dark = new Rgba(0.16f, 0.2f, 0.27f);
            float b = Mathf.Abs(swing) * amt;
            for (int k = 0; k < 3; k++)
            {
                float a = MathX.Tau * k / 3f, s = swing * (k - 1) * amt * 5f;
                Vector3 foot = MsRound(a, 17f, 2.4f) + V3(mv.X * s, mv.Y * s, Mathf.Max(0f, s) * 0.6f);
                MsArm(MsRound(a, 6f, 15f + b), foot, MsRound(a, 1f, 0.9f), 21f, 2.8f, 2.4f, 1.8f, steel, dark);
                MsBlob(foot.x, foot.y, foot.z, 3.6f, 3.6f, 2f, MsBoot);
            }
            msGloss = 0.7f;
            MsO(0f, 11f + b, 7f, 7f); MsO(0f, 15f + b, 10f, 10f); MsO(0f, 20f + b, 9f, 9f); MsO(0f, 42f + b, 5f, 5f); MsO(0f, 45f + b, 6.4f, 6.4f); MsO(0f, 47f + b, 6.4f, 6.4f);
            MsLathe(steel, 0, 6);
            for (int k = 0; k < 4; k++)
            {
                float z = 23f + k * 5f + b, R = 9.8f - k * 0.9f;
                MsO(0f, z, R, R); MsO(0f, z + 1.2f, R + 1.4f, R + 1.4f); MsO(0f, z + 2.4f, R, R);
                MsLathe(hot ? MsCopper.Mix(Rgba.White, 0.4f) : MsCopper, 14);
            }
            float g = hot ? 9f + Mathf.Sin(t * 40f) : warm ? 7.4f + (Mathf.Sin(t * 60f + e.Id) > 0f ? 1f : 0f) : 6.4f;
            if (hot || warm)
                MsGlow(0f, 0f, 53f + b, g * 1.8f, g * 1.8f, g * 1.8f, SqBlue.WithAlpha(hot ? 0.35f : 0.2f));
            MsGlow(0f, 0f, 53f + b, g, g, g, hot ? Rgba.White : SqBlue.Mix(Rgba.White, warm ? 0.6f : 0.15f));
            for (int k = 0; k < 3; k++)                                          // the claw that holds it
            {
                float a = MathX.Tau * k / 3f + 0.5f;
                MsArm(MsRound(a, 5f, 46f + b), MsRound(a, 4.4f, 60f + b), MsRound(a, 1f, 0f), 18f, 1.3f, 1.1f, 0.6f, steel, steel);
            }
        }

        /// The Lineman: a worker in a hard hat, a coil pack humming on its back, a long forked prod that sparks.
        void MsLineman(Enemy e, Rgba col, float t)
        {
            if (BmLineman(e, t))
                return;  // (made in Blender: SquallBlender.cs)
            bool spark = e.Winding || Mathf.Sin(t * 13f + e.Id) > 0.75f;
            Rgba cloth = new Rgba(0.2f, 0.27f, 0.38f), stripe = SqBlue.Mix(Rgba.White, 0.35f);
            float b = MsLegs(e, 18f, 6f, 3.5f, cloth, cloth, MsLeather);
            MsTorso(cloth, cloth.Mix(col, 0.35f), MsLeather, b);
            msGloss = 0.3f;
            m3Bias = 1.6f;
            MsBox(8.9f, 0f, 27f + b, 0.7f, 8.6f, 0.9f, 0.4f, stripe);              // hi-vis across its chest
            m3Bias = 0f;
            msGloss = 0.8f;
            MsBox(-10f, 0f, 27f + b, 3.4f, 8f, 9f, 1.2f, MsGun);                   // the pack, its two coils
            for (int s = -1; s <= 1; s += 2)
            {
                MsLimb(V3(-11f, s * 4.4f, 20f + b), V3(-11f, s * 4.4f, 40f + b), 2.2f, 2.2f, MsGun, 8);
                for (int k = 0; k < 4; k++)
                    MsLimb(V3(-11f, s * 4.4f, 22f + k * 4.4f + b), V3(-11f, s * 4.4f, 23.6f + k * 4.4f + b), 3.8f, 3.8f, MsCopper, 10);
                MsGlow(-11f, s * 4.4f, 42f + b, 2f, 2f, 2f, spark ? Rgba.White : SqBlue);
            }
            Vector3 hr = V3(9f, 9f, 23f + b), tip = V3(43f, 7.5f, 27f + b), d = (tip - hr).normalized;
            MsLimb(hr - d * 9f, tip, 1.5f, 1.3f, MsSteel, 7);
            MsLimb(hr + d * 13f, hr + d * 17f, 2.4f, 2.4f, MsCopper, 8);
            for (int s = -1; s <= 1; s += 2)
                MsArm(tip, tip + d * 8f + V3(0f, s * 2f, 0f), V3(0f, s, 0f), 10f, 1.1f, 1f, 0.7f, MsCopper, MsCopper);
            float g = spark ? 4.6f + Mathf.Sin(t * 50f) : 1.8f;
            MsGlow(tip.x + 7f, tip.y, tip.z, g, g, g, spark ? Rgba.White : SqBlue);
            if (spark)
                MsGlow(tip.x + 7f, tip.y, tip.z, g * 2f, g * 2f, g * 2f, SqBlue.WithAlpha(0.35f));
            MsHands(hr, hr + d * 10f, cloth, MsLeather, b);
            // the head: goggles under a hard hat
            Rgba skin = new Rgba(0.72f, 0.54f, 0.42f), hat = col.Mix(Rgba.White, 0.35f);
            MsPart(V3(1.5f, 0f, 40f + b), 0.04f);
            msGloss = 0.2f;
            MsBlob(0f, 0f, 0f, 5.8f, 5.8f, 6.4f, skin);
            m3Bias = 1.5f;
            MsBox(4.4f, 0f, 0.8f, 1.6f, 5.2f, 1.9f, 0.7f, MsBoot);
            m3Bias = 2.4f;
            for (int s = -1; s <= 1; s += 2)
                MsGlow(6f, s * 2.4f, 0.8f, 0.8f, 1.7f, 1.4f, SqBlue.Mix(Rgba.White, 0.4f));
            m3Bias = 0f;
            msGloss = 0.8f;
            MsO(1f, 3f, 9f, 8f); MsO(1f, 4f, 9f, 8f); MsO(0f, 4.2f, 7f, 7f); MsO(0f, 7.4f, 6.2f, 6.2f); MsO(0f, 9.6f, 3.6f, 3.6f); MsO(0f, 10.2f, 1f, 1f);
            MsLathe(hat, 16);
            MsWhole();
        }

        /// The Thunderhead: a storm cloud, afloat, scowling; it goes light and bolts leap under it while its row is coming.
        void MsThunderhead(Enemy e, Rgba col, float t)
        {
            if (BmThunderhead(e, t))
                return;  // (made in Blender: SquallBlender.cs)
            bool flash = e.Phase == 1;
            float fl = flash ? 0.6f + 0.4f * Mathf.Sin(t * 26f + e.Id) : 0f, z = 32f + Mathf.Sin(t * 1.3f + e.Id) * 1.4f;
            Rgba dark = new Rgba(0.2f, 0.24f, 0.33f).Mix(new Rgba(0.5f, 0.6f, 0.76f), fl), top = new Rgba(0.42f, 0.49f, 0.62f).Mix(new Rgba(0.75f, 0.84f, 1f), fl);
            msGloss = 0f;
            for (int k = 0; k < 7; k++)                                          // the belly, then the tops
            {
                float a = k * MathX.Tau / 7f + 0.2f, bob = Mathf.Sin(t * 1.3f + k * 1.4f) * 0.8f;
                Vector3 p = MsRound(a, 13.5f, z + bob);
                MsBlob(p.x, p.y * 1.15f, p.z, 10.5f, 11f, 8.4f + (k % 2) * 1.4f, k % 2 == 0 ? dark : dark.Mix(top, 0.35f));
            }
            MsBlob(0f, 0f, z - 2f, 15f, 17f, 8f, dark);
            for (int k = 0; k < 4; k++)
            {
                float a = k * MathX.Tau / 4f + 0.9f, bob = Mathf.Sin(t * 1.1f + k * 2f) * 0.8f;
                Vector3 p = MsRound(a, 7.5f, z + 9f + bob);
                MsBlob(p.x, p.y, p.z, 9.4f, 9.8f, 8f, top.Mix(dark, 0.2f * (k % 3)));
            }
            m3Bias = 6f;
            for (int s = -1; s <= 1; s += 2)                                     // its scowl
            {
                MsPart(V3(22.6f, s * 5.4f, z + 3f), 0f, 0f, -s * 0.35f);
                MsGlow(0f, 0f, 0f, 1.6f, 3.4f, 1.5f, flash ? Rgba.White : SqBlue.Mix(Rgba.White, 0.35f));
                MsWhole();
            }
            m3Bias = 0f;
            int bolts = flash ? 3 : 1, seed = (int)(t * 14f) + e.Id;
            for (int k = 0; k < bolts; k++)
            {
                Vector3 p = MsRound(k * 2.1f + 0.6f + (flash ? seed * 1.3f : 0f), 8f, z - 7f);
                for (int j = 0; j < 3; j++)
                {
                    Vector3 q = V3(p.x + (OrbHash(seed + j * 7 + k * 13) - 0.5f) * 9f, p.y + (OrbHash(seed + j * 5 + k * 17) - 0.5f) * 9f, p.z - 7.4f);
                    if (j < 2)
                        MsLimb(p, q, 1.5f - j * 0.3f, 1.2f - j * 0.3f, flash ? Rgba.White : SqBlue, 5);
                    else
                        MsSpike(p, q, 1f, flash ? Rgba.White : SqBlue, 5);
                    p = q;
                }
            }
        }

        /// The Stormcaller: a hooded robe, a staff it lifts as it winds up, amber lightning at its tip under a little cloud.
        void MsStormcaller(Enemy e, Rgba col, float t)
        {
            if (BmStormcaller(e, t))
                return;  // (made in Blender: SquallBlender.cs)
            float glow = e.Winding ? 0.6f + 0.4f * Mathf.Sin(t * 20f) : 0f, up = e.Winding ? 9f : 0f;
            Rgba robe = new Rgba(0.2f, 0.25f, 0.37f).Mix(col, 0.18f), deep = new Rgba(0.13f, 0.15f, 0.23f), trim = SqAmber.Mix(col, 0.3f);
            float b = MsRobe(e, robe, deep, trim, t);
            Vector3 hand = V3(13f, 11f, 28f + b + up * 0.8f), tip = hand + V3(4f, 0f, 27f);
            msGloss = 0.4f;
            MsLimb(hand - V3(3.6f, 0f, 24f), tip, 1.4f, 1.5f, new Rgba(0.72f, 0.61f, 0.42f).Mix(MsLeather, 0.4f), 7);
            for (int s = -1; s <= 1; s += 2)                                     // the fork at its head
                MsArm(tip, tip + V3(0f, s * 2.6f, 10f), V3(0f, s, 0f), 13f, 1.3f, 1.2f, 0.6f, MsCopper, MsCopper);
            float g = 3f + 2.4f * glow;
            MsGlow(tip.x, tip.y, tip.z + 6f, g * 2f, g * 2f, g * 2f, SqAmber.WithAlpha(0.2f + 0.25f * glow));
            MsGlow(tip.x, tip.y, tip.z + 6f, g, g, g, SqAmber.Mix(Rgba.White, 0.3f + 0.6f * glow));
            if (e.Winding)
                for (int k = 0; k < 4; k++)
                {
                    Vector3 p = tip + MsRound(t * 3f + k * 1.571f, 6f, 17f);
                    MsBlob(p.x, p.y, p.z, 6f, 6f, 4.4f, SqCloud);
                }
            MsSleeves(hand, e.Winding ? V3(14f, -12f, 36f + b) : V3(11f, -9f, 24f + b), robe, new Rgba(0.6f, 0.62f, 0.7f), b);
            MsHood(robe, trim, SqAmber.Mix(Rgba.White, 0.4f), b);
        }
    }
}
