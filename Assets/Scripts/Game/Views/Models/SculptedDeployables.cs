using UnityEngine;

namespace Arena
{
    /// Deployables and placed abilities sculpted in the 3D view (Docs/Models3D.md step 6; the kit: Sculpt.cs): the ones whose look from
    /// above says too little about their shape. Each look calls its model in place of the part that stands (`if (MsThings) MsX(...)`);
    /// its rings, washes and tells stay on the floor. The rest are their own drawings with sculpted parts (Turned.cs).
    ///   made      the Trojan Horse, Deployable Cover, Decoy Dummy, Claymore, Caltrop, Rod Cage's rod
    ///   grown     the World Tree, Blood Garden's saplings, the Blood Wall, Bone Prison's ribs, Grave Hands, Cave-In's pillar, the Gust Gate's wind
    /// The living ones are in SculptedHerd.cs.
    public partial class ArenaApp
    {
        const int MsThingIds = 1800000000;  // (theirs, for the kept triangles: + the zone's id, or 32 a zone for the ones of many figures)

        bool MsThings => msOn && Pv3D;

        /// Start a thing's model at `at`, `z` off the floor; true: build it, then MsThingEnd (else it was drawn as last built, or can't be seen). `floor`: it lies on the floor, under every body.
        bool MsThingBegin(int id, V2 at, float face, float unit, Rgba edge, float tall, int pose = 0, float alpha = 1f, float white = 0f, float z = 0f, bool floor = false)
        {
            float wide = unit * tall * 1.6f;
            if (alpha < 0.03f || unit < 0.03f || PvOffScreen(at.X - wide, at.Y - wide, 0f, at.X + wide, at.Y + wide, wide + z) || !PvModelBegin(at))
                return false;
            if (floor)
                PvGroupAt(float.MaxValue);
            MsBegin(at, face, unit, edge, tall);
            mAlpha = alpha; mWhite = white; m3Rise = z;
            msThing = MsThingIds + id; msThingFace = face; msThingPose = pose;
            if (!MsAgain(msThing, face, pose))
                return true;
            MsThingDone();
            return false;
        }
        int msThing, msThingPose;
        float msThingFace;

        void MsThingEnd()
        {
            MsEnd(msThing, msThingFace, msThingPose);
            MsThingDone();
        }

        void MsThingDone()
        {
            m3Rise = 0f; m3Bias = 0f;
            mAlpha = 1f; mWhite = 0f; mTintA = 0f;
            PvModelEnd();
            PvFloor();
        }

        /// What's drawn next (a thing's bars) stands over it, facing you; then PvFloor.
        void MsThingBars(V2 at, float lift)
        {
            if (Pv3D)
                PvStandSprite(at, 0f, lift);
        }

        // --- Made -----------------------------------------------------------------------------------------------------------

        /// The Trojan Horse on its cart: a planked barrel in iron bands, an arched neck with a crest, its wheels turning.
        void MsHorse(Zone z, float k, float bob, float flash, bool litL, bool litR, float t)
        {
            if (!MsThingBegin(z.Id, z.Pos, z.Aim, k, game.HorseHunted(z) ? HorseHunt : HorseGoldC, 90f, 0, 1f, flash))
                return;
            if (BmAb("TrojanHorse"))  // (from Blender: AbilityRelics.cs)
            {
                AbHorse(z, bob, litL, litR, t);
                MsThingEnd();
                return;
            }
            Rgba wood = HorseWoodC, dark = HorseWoodDark, light = HorseWoodLight;
            float roll = z.Marched / 9f, sway = Mathf.Sin(t * 3f) * 3f, b = bob;
            msGloss = 0.2f;
            MsBox(-5f, 0f, 13f, 42f, 20f, 2.6f, 1f, dark);                                                    // the cart's bed
            for (int s = -1; s <= 1; s += 2)
            {
                MsBox(-5f, s * 19f, 16.5f, 42f, 2f, 1.6f, 0.6f, light);
                for (int w = 0; w < 2; w++)
                {
                    float x = w == 0 ? -31f : 23f;
                    Vector3 c = V3(x, s * 25f, 10f);
                    MsLimb(c - V3(0f, s * 4f, 0f), c + V3(0f, s * 3.4f, 0f), 2.6f, 2.4f, HorseIron, 7);
                    MsHoop2(c, Vector3.up, 9f, 1.9f, dark, 12);                                               // the rim, then its spokes
                    for (int i = 0; i < 3; i++)
                    {
                        Vector3 o = V3(Mathf.Cos(roll + i * MathX.Pi / 3f), 0f, -Mathf.Sin(roll + i * MathX.Pi / 3f)) * 8.4f;
                        MsLimb(c - o, c + o, 1.1f, 1.1f, light, 5);
                    }
                }
                for (int w = 0; w < 2; w++)                                                                   // four posts for legs, braced
                {
                    float x = w == 0 ? -30f : 18f;
                    MsLimb(V3(x, s * 11f, 14f), V3(x + (w == 0 ? 4f : -3f), s * 10f, 38f + b), 3.4f, 5f, wood, 8);
                    MsBlob(x, s * 11f, 16f, 4.6f, 4.2f, 2.8f, HorseIron);
                }
            }
            for (int i = -3; i <= 3; i++)                                                                     // the barrel: staves round it
            {
                float a = i * 0.52f + MathX.Pi / 2f, a2 = -a;
                Rgba c = i % 2 == 0 ? wood : wood.Mix(light, 0.35f);
                MsStave(a, 48f + b, c);
                if (i > -3 && i < 3)
                    MsStave(a2, 48f + b, dark);
            }
            for (int e = -1; e <= 1; e += 2)
                MsBlob(-6f + e * 33f, 0f, 48f + b, 12f, 15f, 15f, e > 0 ? wood : dark);
            m3Bias = 1.5f;
            for (int i = -1; i <= 1; i++)
                MsHoop(V3(-6f + i * 21f, 0f, 48f + b), i == 0 ? 19.6f : 18.4f, 1.5f, HorseIron, 14);
            for (int s = -1; s <= 1; s += 2)
                for (int i = -1; i <= 1; i++)                                                                 // the slits
                {
                    bool lit = s > 0 ? litR : litL;
                    Vector3 c = V3(-6f + i * 13f, s * 18.8f, 50f + b);
                    MsBox(c.x, c.y, c.z, 4.6f, 1.2f, 2.4f, 0.4f, HorseIron);
                    m3Bias = 3f; MsGlow(c.x, c.y + s * 0.9f, c.z, 3.2f, 0.7f, 1f, lit ? HorseGoldC : HorseSlitDark); m3Bias = 1.5f;
                }
            m3Bias = 0f;
            Vector3 n0 = V3(20f, 0f, 54f + b), n1 = V3(33f, 0f, 70f + b), n2 = V3(42f, 0f, 84f + b);          // the neck, its crest, the head
            MsLimb(n0, n1, 11f, 8.4f, wood, 11); MsLimb(n1, n2, 8.4f, 6.6f, wood.Mix(light, 0.2f), 10);
            for (int i = 0; i < 6; i++)
            {
                Vector3 p = i < 3 ? Vector3.Lerp(n0, n1, i / 3f) : Vector3.Lerp(n1, n2, (i - 3) / 2.4f);
                MsBox(p.x - 8.4f + i * 0.4f, 0f, p.z + 6f - i * 0.2f, 2.4f, 1.8f, 4.6f, 0.7f, HorseIron);
            }
            MsPart(n2 + V3(3f, 0f, 1f), 0.45f);
            MsBlob(2f, 0f, 0f, 9f, 6.4f, 7f, wood);
            MsLimb(V3(6f, 0f, -0.6f), V3(20f, 0f, -1.6f), 5.6f, 4.4f, wood.Mix(light, 0.25f), 10);
            MsBlob(22f, 0f, -1.8f, 4.6f, 4.8f, 4.2f, dark);
            for (int s = -1; s <= 1; s += 2)
            {
                MsSpike(V3(-2f, s * 3.4f, 5f), V3(-3f, s * 5.4f, 14f), 2.6f, light, 6);
                m3Bias = 1f;
                MsBlob(6f, s * 5f, 2.4f, 2.4f, 1.6f, 2.2f, HorseIron); MsGlow(6.8f, s * 6f, 2.6f, 1.2f, 0.8f, 1.2f, HorseGoldC);
                MsGlow(25.6f, s * 2f, -0.8f, 0.9f, 0.9f, 0.9f, HorseSlitDark);
                m3Bias = 0f;
            }
            MsWhole();
            m3Bias = 1f; MsHoop2(n2 + V3(12f, 0f, -4f), V3(0.9f, 0f, -0.44f), 6.2f, 0.9f, HorseGoldC, 10); m3Bias = 0f;  // the bridle
            Vector3 t0 = V3(-43f, 0f, 52f + b), t1 = V3(-54f, sway * 0.6f, 44f + b), t2 = V3(-56f, sway, 28f + b);
            MsLimb(t0, t1, 3f, 3.6f, dark, 7); MsLimb(t1, t2, 3.6f, 1.2f, dark, 7);
            MsThingEnd();
        }

        /// One stave of the horse's barrel, at angle `a` round it.
        void MsStave(float a, float z, Rgba c)
        {
            float y = Mathf.Cos(a), u = Mathf.Sin(a);
            Vector3 o = V3(0f, y, u);
            int k = 0;
            for (int i = 0; i <= 4; i++)  // (bowed: widest in the middle)
            {
                float q = (i - 2) / 2f;
                MsRing(ref k, 7, V3(-6f + q * 33f, 0f, z) + o * (14.6f - 3.6f * q * q), o, V3(0f, -u, y), 4.9f - 0.7f * q * q, Vector3.right * Mathf.Sign(q), i % 4 == 0 ? 0.3f : 0f);
            }
            MsSkin(k, 7, c, V3(-6f, 0f, z) + o * 14f);
        }

        void MsHoop(Vector3 c, float r, float w, Rgba col, int n) => MsHoop2(c, Vector3.right, r, w, col, n);

        /// A ring round `ax` at c.
        void MsHoop2(Vector3 c, Vector3 ax, float r, float w, Rgba col, int n)
        {
            ax = ax.normalized;
            Vector3 u = Vector3.Cross(ax, Mathf.Abs(ax.z) > 0.9f ? Vector3.right : Vector3.forward).normalized, v = Vector3.Cross(ax, u);
            const int step = 3;  // (in arcs, each sorted by its own middle, so what it goes round stands between its near and far sides)
            for (int i = 0; i < n; i += step)
            {
                int m = Mathf.Min(step, n - i), k = 0;
                for (int j = 0; j <= m; j++)
                {
                    float a = (i + j) * MathX.Tau / n;
                    Vector3 o = u * Mathf.Cos(a) + v * Mathf.Sin(a);
                    MsRing(ref k, 5, c + o * r, o, ax, w, ax, 0f);
                }
                float am = (i + m * 0.5f) * MathX.Tau / n;
                MsSkin(k, 5, col, c + (u * Mathf.Cos(am) + v * Mathf.Sin(am)) * r);
            }
        }

        /// The Deployable Cover: a front plate folded out of ribbed panels, two arms back round you, struts and a lit strip inside.
        void MsCover(Zone z, float wall, float arm, float dmg, float flash, float led, float jit)
        {
            if (wall <= 0.01f || !MsThingBegin(z.Id, z.Pos + V2.FromAngle(z.Aim) * jit, z.Aim, 1f, CoverLed, 60f, (int)(wall * 40f) + (int)(arm * 40f) * 64 + (int)(dmg * 20f) * 4096 + (led > 0.5f ? 1 << 20 : 0), 1f, flash))
                return;
            if (BmAb("Cover"))
            {
                AbCover(z, wall, arm, dmg, led);
                MsThingEnd();
                return;
            }
            float th = Game.CoverThick, half = Game.CoverHalf * Mathf.Min(1.05f, wall), h = 30f;
            Rgba top = CoverTop.Mix(CoverWorn, dmg), dark = CoverSide, hz = dmg > 0.5f ? CoverHazard.Mix(CoverWorn, 0.45f) : CoverHazard;
            msGloss = 0.6f * (1f - dmg);
            const int panels = 4;
            for (int i = 0; i < panels; i++)
            {
                float w = half / panels, y = -half + w * (2 * i + 1), lean = i == 1 && dmg > 0.6f ? 1.6f : 0f, high = h - (i == 2 && dmg > 0.35f ? 5f : 0f) - (i == 0 && dmg > 0.7f ? 8f : 0f);
                MsBox(-lean, y, high * 0.5f, th * 0.62f, w - 0.7f, high * 0.5f, 1.4f, top);
                m3Bias = 1f;
                MsBox(th * 0.62f - lean, y, high * 0.62f, 1.2f, w - 3f, high * 0.2f, 0.8f, top.Mix(MWhite, 0.14f));
                MsBox(th * 0.62f - lean, y, high * 0.2f, 1.4f, w - 0.9f, 3.2f, 0.6f, dark);
                m3Bias = 2f;
                for (int q = -1; q <= 1; q += 2)                                                              // the hazard band
                    MsVein(V3(th * 0.62f + 1.6f - lean, y + q * w * 0.45f - 2f, high * 0.2f - 2.4f), V3(th * 0.62f + 1.6f - lean, y + q * w * 0.45f + 2f, high * 0.2f + 2.4f), 1.4f, hz);
                m3Bias = 0f;
                MsBox(-lean, y, high + 0.4f, th * 0.72f, w - 0.7f, 1.3f, 0.6f, dark);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                float len = Game.CoverArm * Mathf.Clamp01(arm) * 0.5f, y = s * (Game.CoverHalf - Game.CoverArmW * 0.5f) * Mathf.Min(1f, wall);
                if (len > 1f)
                {
                    MsBox(-len, y, h * 0.42f, len, Game.CoverArmW * 0.32f, h * 0.42f, 1.3f, top);
                    MsBox(-len, y, h * 0.84f + 0.6f, len, Game.CoverArmW * 0.42f, 1.2f, 0.5f, dark);
                    MsBlob(-len * 2f + 3f, y, 1.4f, 4.6f, 4.6f, 1.8f, dark);
                }
                MsLimb(V3(0f, y, 0f), V3(0f, y, h + 2f), 3f, 2.6f, dark, 9); MsBlob(0f, y, h + 2.6f, 2.8f, 2.8f, 2.2f, hz);
                MsLimb(V3(-2f, s * half * 0.45f, h * 0.7f), V3(-15f * Mathf.Clamp01(arm), s * half * 0.45f, 1f), 1.4f, 1.4f, dark, 6);
            }
            if (led > 0f)
            {
                m3Bias = 2f; msPlain = true;
                MsGlow(-th * 0.7f, 0f, h * 0.75f, 0.9f, half * 0.7f, 1f, CoverLed.Mix(dark, 1f - led));
                msPlain = false; m3Bias = 0f;
            }
            for (int k = 0; k < Mathf.FloorToInt(dmg * 7f); k++)                                              // cracks
            {
                float y = -34f + CoverHash(z.Id * 40 + k) * 68f, z0 = 4f + CoverHash(z.Id * 40 + k * 7) * 16f, x = th * 0.62f + 2f;
                m3Bias = 3f;
                MsVein(V3(x, y, z0), V3(x, y + 3f, z0 + 5f), 0.7f, new Rgba(0.08f, 0.09f, 0.1f)); MsVein(V3(x, y + 3f, z0 + 5f), V3(x, y - 1f, z0 + 10f), 0.6f, new Rgba(0.08f, 0.09f, 0.1f));
                m3Bias = 0f;
            }
            MsThingEnd();
        }

        /// The Decoy Dummy: a blow-up medic in a helmet, facing you, grinning.
        void MsDecoy(Zone z, float s, float sx, float sy, float sway)
        {
            V2 cam = new V2(pvCam.x - z.Pos.X, pvCam.y - z.Pos.Y);
            if (!MsThingBegin(z.Id, z.Pos, cam.Angle, Mathf.Max(0.05f, s), DecoyVinyl.Mix(MWhite, 0.3f), 46f))
                return;
            if (BmAb("DecoyDummy"))  // (from Blender: AbilityRelics.cs)
            {
                AbDecoy(sx, sy, sway);
                MsThingEnd();
                return;
            }
            Rgba skin = DecoyVinyl, dark = DecoyVinylDark;
            float lean = sway * 3f;
            msGloss = 1f;
            MsBlob(0f, 0f, 3f, 13f * sx, 14f * sx, 4f, dark);
            MsBlob(0f, 0f, 15f * sy, 12.5f * sx, 14f * sx, 14f * sy, skin);
            for (int q = -1; q <= 1; q += 2)
            {
                MsBlob(V3(2f, q * 16f * sx, 20f * sy), Vector3.right, V3(0f, 0.8f, q * 0.6f), V3(0f, -q * 0.6f, 0.8f), 5f, 8.4f, 5f, skin.Mix(dark, 0.25f));
                MsBlob(6f, q * 6.4f, 3.4f, 7f, 5f, 4f, dark);
            }
            m3Bias = 6f;
            MsBox(12f * sx, 0f, 17f * sy, 1f, 2f, 5.4f, 0.6f, DecoyCross); MsBox(12f * sx, 0f, 17f * sy, 1f, 5.4f, 2f, 0.6f, DecoyCross);
            m3Bias = 1f;
            MsLimb(V3(8f, 11.4f * sx, 12f), V3(9.6f, 13.6f * sx, 12f), 1.4f, 1.8f, dark, 7);                   // the valve
            float hz = 35f * sy;
            MsBlob(0f, lean, hz, 9f, 9.4f, 9.2f, skin);
            MsPart(V3(0f, lean, hz), -0.3f);                                                                   // (looking up at you)
            m3Bias = 4f;
            for (int q = -1; q <= 1; q += 2)
                MsGlow(8.6f, q * 3.3f, -0.4f, 1f, 1.4f, 2f, DecoyFace);
            for (int i = -2; i < 2; i++)                                                                       // the grin
                MsVein(V3(8.6f - Mathf.Abs(i) * 0.3f, i * 1.9f, -5.2f + i * i * 0.55f), V3(8.6f - Mathf.Abs(i + 1) * 0.3f, (i + 1) * 1.9f, -5.2f + (i + 1) * (i + 1) * 0.55f), 0.65f, DecoyFace);
            m3Bias = 2f;
            MsBlob(-2.4f, 0f, 5.4f, 9.6f, 10.6f, 6.4f, DecoyHelmet);
            MsHoop2(V3(-2f, 0f, 4.4f), V3(-0.16f, 0f, 1f), 10f, 1.1f, DecoyHelmet.Mix(MWhite, 0.2f), 14);
            m3Bias = 4f;
            MsBox(6.8f, 0f, 7.6f, 0.7f, 0.9f, 2.4f, 0.3f, DecoyCross); MsBox(6.8f, 0f, 7.6f, 0.7f, 2.4f, 0.9f, 0.3f, DecoyCross);
            MsWhole();
            MsThingEnd();
        }

        /// The Claymore: a bowed plate on scissor legs, its sight on top, its lamp lit.
        void MsClaymore(Zone z, bool lit, bool spare, float drop)
        {
            if (!MsThingBegin(z.Id, z.Pos, z.Aim, 0.7f + 0.3f * drop, lit ? ClayRed : ClayEdge, 26f, (lit ? 1 : 0) + (spare ? 2 : 0) + (int)(drop * 8f) * 4))
                return;
            if (BmAb("Claymore"))
            {
                AbClaymore(lit, spare);
                MsThingEnd();
                return;
            }
            msGloss = 0.35f;
            for (int i = 0; i < 6; i++)
            {
                float u = (i - 2.5f) / 2.5f, a = u * 0.55f, x = (1f - u * u) * 4f;
                Vector3 f = V3(Mathf.Cos(a), Mathf.Sin(a), 0f), s = V3(-f.y, f.x, 0f);
                MsBox(V3(x, u * 13.4f, 10f), f, s, Vector3.forward, V3(2.2f, 3f, 5.6f), 0.9f, i % 2 == 0 ? ClayPlate : ClayPlate.Mix(ClayEdge, 0.2f));
                m3Bias = 1f; MsBox(V3(x, u * 13.4f, 10f) + f * 2f, f, s, Vector3.forward, V3(0.6f, 2f, 1.2f), 0.3f, ClayEdge); m3Bias = 0f;
            }
            for (int s = -1; s <= 1; s += 2)
            {
                MsLimb(V3(0f, s * 9f, 7f), V3(-7f, s * 12f, 0.6f), 0.9f, 0.8f, ClayLeg, 5); MsLimb(V3(0f, s * 9f, 7f), V3(6f, s * 11f, 0.6f), 0.9f, 0.8f, ClayLeg, 5);
                MsLimb(V3(3f, s * 6f, 15f), V3(3f, s * 6f, 18.4f), 1.1f, 1.3f, ClayLeg, 6);
            }
            MsBox(3.4f, 0f, 16.8f, 2.2f, 1.6f, 1.4f, 0.4f, ClayLeg);                                          // the sight
            m3Bias = 3f;
            msPlain = lit; MsBlob(V3(6.4f, 0f, 12.6f), Vector3.right, Vector3.up, Vector3.forward, 1.5f, 1.9f, 1.9f, lit ? ClayRed : new Rgba(0.35f, 0.1f, 0.1f), !lit); msPlain = false;
            if (spare)
                MsGlow(5.4f, 6f, 12.6f, 1.2f, 1.4f, 1.4f, ClayGold);
            MsThingEnd();
        }

        /// A caltrop: four spikes from one heart, one always up.
        void MsCaltrop(Zone z, V2 ground, float hop, float spin, float fade, bool bent)
        {
            if (!MsThingBegin(z.Id, ground, spin, 1f, CaltropRim, 16f, bent ? 1 : 0, fade, 0f, hop))
                return;
            if (BmAb("Caltrop"))  // (from Blender: AbilityRelics.cs)
            {
                AbCaltrop(bent);
                MsThingEnd();
                return;
            }
            msGloss = 1f;
            Vector3 c = V3(0f, 0f, 3.6f);
            MsBlob(0f, 0f, 3.6f, 2f, 2f, 2f, CaltropIron);
            for (int i = 0; i < 3; i++)
            {
                float a = i * MathX.Tau / 3f;
                MsSpike(c, V3(Mathf.Cos(a) * 8.6f, Mathf.Sin(a) * 8.6f, 0.4f), 1.7f, CaltropIron.Mix(CaltropRim, 0.35f), 6);
            }
            MsSpike(c, V3(bent ? 3.6f : 0f, 0f, bent ? 9f : 12.6f), 1.8f, CaltropRim, 6);
            if (bent)
                MsBlob(3.4f, 0f, 8.8f, 1.1f, 1.1f, 1.4f, CaltropBlood);
            MsThingEnd();
        }

        /// Rod Cage's rod: a finned mast on a foot of four claws, coils up it, its orb alight.
        void MsStormRod(Zone z, float drop, float fade, float t)
        {
            bool made = AbMade("StormRod");  // (its light moves: posed afresh each frame)
            if (!MsThingBegin(z.Id, z.Pos, 0.6f, 1f, StormBlue, 44f, made ? FormPose(t) : 0, fade, 0f, (1f - drop) * 40f))
                return;
            if (made && BmAb("StormRod"))
            {
                AbStormRod(z, t);
                MsThingEnd();
                return;
            }
            Rgba steel = new Rgba(0.34f, 0.41f, 0.53f), dark = new Rgba(0.18f, 0.22f, 0.3f);
            msGloss = 0.8f;
            for (int i = 0; i < 4; i++)
            {
                float a = i * MathX.Tau / 4f;
                Vector3 o = V3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                MsLimb(o * 2f + V3(0f, 0f, 7f), o * 8f + V3(0f, 0f, 4.4f), 1.6f, 1.4f, dark, 6); MsSpike(o * 8f + V3(0f, 0f, 4.6f), o * 11f, 1.5f, steel, 6);
            }
            MsO(0f, 0f, 5.4f, 5.4f); MsO(0f, 3f, 5f, 5f); MsO(0f, 7f, 3f, 3f); MsO(0f, 30f, 1.8f, 1.8f);
            MsLathe(steel, 10);
            m3Bias = 0.6f;
            for (int i = 0; i < 4; i++)
                MsHoop2(V3(0f, 0f, 11f + i * 5f), Vector3.forward, 4.4f - i * 0.4f, 0.8f, i % 2 == 0 ? StormBlue.Mix(dark, 0.3f) : dark, 10);
            for (int i = 0; i < 3; i++)                                                                       // the prongs that hold the orb
            {
                float a = i * MathX.Tau / 3f;
                Vector3 o = V3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                MsLimb(V3(0f, 0f, 29f), o * 6.4f + V3(0f, 0f, 33f), 1f, 0.9f, steel, 5); MsSpike(o * 6.4f + V3(0f, 0f, 33f), o * 5f + V3(0f, 0f, 42f), 1f, steel, 5);
            }
            m3Bias = 1f;
            float r = 4.8f + 0.7f * Mathf.Sin(t * 12f + z.Pos.X);
            MsGlow(0f, 0f, 37f, r, r, r, StormWhite);
            MsThingEnd();
        }

        // --- Grown ----------------------------------------------------------------------------------------------------------

        /// The World Tree: buttress roots, a twisted trunk with light in its grain, boughs under a crown of leaves, gold blooms.
        void MsWorldTree(Zone z, float sc, float a, float t)
        {
            if (!MsThingBegin(z.Id, z.Pos, 0.3f, sc, TreeGlow, 110f, (int)(sc * 30f), a))
                return;
            if (BmAb("WorldTree"))
            {
                AbWorldTree(t);  // (AbilityWilds.cs)
                MsThingEnd();
                return;
            }
            msGloss = 0.1f;
            Rgba bark = TreeRoot, deep = TreeRoot.Darkened(0.3f);
            for (int i = 0; i < 9; i++)
            {
                float g = MathX.Tau * i / 9f + 0.3f, len = 30f + (i * 37 % 17), g2 = g + 0.35f;
                Vector3 r0 = V3(Mathf.Cos(g) * 6f, Mathf.Sin(g) * 6f, 13f), r1 = V3(Mathf.Cos(g + 0.15f) * len * 0.5f, Mathf.Sin(g + 0.15f) * len * 0.5f, 4f), r2 = V3(Mathf.Cos(g2) * len, Mathf.Sin(g2) * len, -0.6f);
                MsLimb(r0, r1, 4.6f, 3.2f, i % 2 == 0 ? bark : deep, 7); MsLimb(r1, r2, 3.2f, 1f, i % 2 == 0 ? bark : deep, 7);
            }
            MsO(0f, 0f, 12f, 12f); MsO(0f, 8f, 8.6f, 9f); MsO(1f, 24f, 6.6f, 6.4f); MsO(-0.6f, 42f, 6.4f, 6.8f); MsO(0f, 52f, 8f, 8f);
            MsLathe(bark, 12, 0, 0.16f);
            m3Bias = 1.2f;
            for (int i = 0; i < 5; i++)                                                                       // the light in its grain
            {
                float g = i * MathX.Tau / 5f + 0.4f;
                Vector3 p = V3(Mathf.Cos(g) * 10f, Mathf.Sin(g) * 10f, 5f);
                for (int s = 1; s <= 3; s++)
                {
                    float gg = g + s * 0.32f, r = s == 1 ? 7.8f : 6.7f;
                    Vector3 q = V3(Mathf.Cos(gg) * r + (s == 2 ? 1f : 0f), Mathf.Sin(gg) * r, 5f + s * 12f);
                    MsVein(p, q, 0.7f, TreeGlow);
                    p = q;
                }
            }
            m3Bias = 0f;
            for (int i = 0; i < 6; i++)
            {
                float g = i * MathX.Tau / 6f + 0.2f;
                MsLimb(V3(0f, 0f, 44f), V3(Mathf.Cos(g) * 24f, Mathf.Sin(g) * 24f, 62f), 4.4f, 2.4f, deep, 7);
            }
            for (int layer = 0; layer < 3; layer++)                                                           // the crown: three tiers of leaf balls
            {
                int n = layer == 0 ? 9 : layer == 1 ? 7 : 4;
                float ring = layer == 0 ? 33f : layer == 1 ? 21f : 9f, h = 60f + layer * 15f, rad = layer == 0 ? 16f : layer == 1 ? 15f : 13f;
                Rgba leaf = layer == 0 ? TreeLo : layer == 1 ? TreeMid : TreeHi;
                for (int i = 0; i < n; i++)
                {
                    float g = MathX.Tau * i / n + layer * 0.4f, sw = Mathf.Sin(t * 0.8f + i + layer) * 1.4f, rr = rad + (i % 3) * 1.8f;
                    MsBlob(Mathf.Cos(g) * ring + sw, Mathf.Sin(g) * ring, h + (i % 2) * 4f, rr, rr, rr * 0.8f, i % 2 == 0 ? leaf : leaf.Mix(layer == 2 ? MWhite : TreeHi, 0.14f));
                    if (layer < 2)
                        MsBlob(Mathf.Cos(g + 0.2f) * ring * 1.16f + sw, Mathf.Sin(g + 0.2f) * ring * 1.16f, h + 9f, rr * 0.55f, rr * 0.55f, rr * 0.45f, leaf.Mix(TreeHi, 0.35f));
                }
            }
            MsBlob(0f, 0f, 100f, 14f, 14f, 11f, TreeHi.Mix(MWhite, 0.16f));
            m3Bias = 9f;
            for (int i = 0; i < 22; i++)                                                                      // blooms on it
            {
                float g = i * 2.399f, up = 0.12f + 0.85f * i / 22f, tw = 0.6f + 0.4f * Mathf.Sin(t * 2.2f + i * 1.7f), r = Mathf.Sqrt(Mathf.Max(0f, 1f - up * up)) * 50f;
                MsGlow(Mathf.Cos(g) * r, Mathf.Sin(g) * r, 62f + up * 46f, 1.6f + tw, 1.6f + tw, 1.4f + tw, TreeBloom);
            }
            MsThingEnd();
        }

        /// A Blood Garden sapling: a thorned stem, two leaves, a glass bulb the blood rises in.
        void MsSapling(Zone z, float k, float fill, float fade, float t)
        {
            bool full = fill > 0.85f;
            if (!MsThingBegin(z.Id, z.Pos, z.Id * 0.7f, k, full ? Rgba.Gold : Game.BgRed.Mix(MWhite, 0.25f), 34f, (int)(fill * 24f), fade))
                return;
            if (BmAb("BloodSapling"))  // (AbilityStones.cs)
            {
                BmSapling(z, fill, t);
                MsThingEnd();
                return;
            }
            msGloss = 0.3f;
            Vector3 p0 = V3(0f, 0f, 0f), p1 = V3(-2.6f, 1f, 9f), p2 = V3(0f, 0f, 17f);
            for (int i = 0; i < 4; i++)
            {
                float a = i * MathX.Tau / 4f;
                MsLimb(V3(0f, 0f, 2.4f), V3(Mathf.Cos(a) * 6f, Mathf.Sin(a) * 6f, 0f), 1.3f, 0.5f, BgStem, 5);
            }
            MsLimb(p0, p1, 1.9f, 1.5f, BgStem, 7); MsLimb(p1, p2, 1.5f, 1.8f, BgStem, 7);
            MsSpike(p1, p1 + V3(-3.4f, 2f, 1.6f), 0.8f, BgStem.Mix(MWhite, 0.2f), 5); MsSpike(p1 + V3(1f, 0f, 4f), p1 + V3(4f, -2f, 6f), 0.8f, BgStem.Mix(MWhite, 0.2f), 5);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 r = p1 + V3(0f, s * 0.6f, 0f);
                MsE(r, r); MsE(r + V3(-2.6f, s * 4f, 3f), r + V3(2.6f, s * 4f, 2f)); MsE(r + V3(-2.4f, s * 7.6f, 2.6f), r + V3(2f, s * 7.6f, 1.8f)); MsE(r + V3(0f, s * 11f, 0f), r + V3(0f, s * 11f, 0f));
                MsSheet(BgLeaf);
            }
            for (int i = 0; i < 5; i++)                                                                       // the cup it sits in
            {
                float a = i * MathX.Tau / 5f;
                MsSpike(p2, p2 + V3(Mathf.Cos(a) * 7f, Mathf.Sin(a) * 7f, 5.6f), 1.8f, BgLeaf, 5);
            }
            float br = 7.6f + 1.8f * fill + (full ? 0.5f * Mathf.Sin(t * 20f) : 0f), cz = 17f + br;
            msGloss = 1f;
            MsBlob(0f, 0f, cz, br, br, br * 1.05f, BgDeep.Mix(full ? BgFull : Game.BgRed, 0.15f + 0.85f * fill));
            m3Bias = 3f;
            if (fill > 0.04f && fill < 0.96f)                                                                 // how high the blood stands
                MsHoop2(V3(0f, 0f, cz - br + 2f * br * fill), Vector3.forward, Mathf.Sqrt(Mathf.Max(0.5f, br * br - (2f * br * fill - br) * (2f * br * fill - br))) + 0.2f, 0.55f, BgWet, 12);
            MsSpike(V3(0f, 0f, cz + br * 0.9f), V3(1.4f, 0f, cz + br * 1.5f), 1.4f, BgLeaf, 5);
            MsThingEnd();
        }

        /// One stretch of the Blood Wall, a to b: three veins plaited one over another into a wall, thorns out of it.
        void MsBloodWall(Zone z, V2 a, V2 b, V2 n, float k, float grow, float dark, float alpha, float beat)
        {
            V2 d = b - a;
            bool end = d.LengthSq < 1f;
            if (!MsThingBegin(z.Id, b, end ? 0f : d.Angle, 1f, VeinHigh.Mix(PulsePink, 0.35f * (1f - dark)), 46f, 0, alpha))
                return;
            float len = end ? 0f : d.Length, sd = end || n.Dot(V2.FromAngle(d.Angle + MathX.Pi / 2f)) > 0f ? 1f : -1f;
            if (BmAb("BloodWall"))  // (AbilityStones.cs)
            {
                BmBloodWall(z, len, end, sd, k, grow, dark, beat);
                MsThingEnd();
                return;
            }
            msGloss = 0.8f * (1f - dark);
            int n0 = end ? 1 : 4;
            for (int s = 0; s < 3; s++)
            {
                Rgba c = (s == 0 ? VeinHigh : s == 1 ? VeinLow : VeinLow.Mix(VeinUnder, 0.35f)).Mix(WallAsh, dark * 0.85f).Mix(PulsePink, 0.6f * beat);
                Vector3 last = default(Vector3);
                for (int i = 0; i <= n0; i++)
                {
                    float u = end ? 1f : (float)i / n0, q = (k - 1f + u) * BraidStep * 1.4f + s * MathX.Tau / 3f;
                    Vector3 p = V3(-len * (1f - u), sd * Mathf.Sin(q) * 4.4f, (12f + 7.4f * Mathf.Cos(q)) * grow);
                    if (i > 0)
                        MsLimb(last, p, 4.6f * grow, 4.6f * grow, c, 8);
                    else if (end)
                        MsBlob(p, Vector3.right, Vector3.up, Vector3.forward, 5f * grow, 5f * grow, 5f * grow, c);
                    last = p;
                }
            }
            if (Mathf.RoundToInt(k) % 3 == 0)
            {
                Rgba th = ThornRed.Mix(MWhite, 0.18f).Mix(WallAsh, dark);
                float tl = (9f + 6f * SprayHash(z.Id * 0.37f)) * grow, s = (Mathf.RoundToInt(k) / 3) % 2 == 0 ? -sd : sd;
                MsSpike(V3(0f, s * 5f, 14f), V3(2f, s * (6f + tl), 20f), 2.6f * grow, th, 6); MsSpike(V3(-3f, -s * 2f, 20f), V3(-1f, -s * 4f, 21f + tl * 0.8f), 2.2f * grow, th, 6);
            }
            MsThingEnd();
        }

        /// Cave-In's pillar: stacked, broken rock, chipped away as it wears.
        void MsCaveIn(Zone z, float drop)
        {
            float hp = Mathf.Clamp01(z.GuardFrac), R = z.Radius;
            if (!MsThingBegin(z.Id, z.Pos, z.Aim, 1f, z.T < 0.6f ? new Rgba(1f, 0.86f, 0.7f) : Stone.Mix(MWhite, 0.2f), 70f, (int)(hp * 6f) + (z.T < 0.6f ? 8 : 0), 1f, 0f, (1f - drop) * 60f))
                return;
            if (BmAb("CaveIn"))  // (AbilityStones.cs)
            {
                BmCaveIn(z, drop);
                MsThingEnd();
                return;
            }
            Rgba rock = new Rgba(0.43f, 0.35f, 0.27f), pale = new Rgba(0.56f, 0.46f, 0.35f);
            msGloss = 0.05f; msFlat = true;
            MsO(0f, 0f, R * 1.08f, R * 1.04f); MsO(0f, 12f, R * 0.94f, R); MsLathe(rock, 0, 7);
            MsO(1f, 12f, R * 0.96f, R * 0.9f); MsO(-1f, 30f, R * 0.84f, R * 0.88f); MsLathe(rock.Mix(pale, 0.4f), 0, 7, 0f, 0.35f);
            MsO(-1f, 30f, R * 0.9f, R * 0.84f); MsO(1f, 46f, R * 0.8f, R * 0.78f); MsO(1.4f, 52f, R * (0.45f + 0.2f * hp), R * 0.5f); MsLathe(pale, 0, 7, 0f, 0.8f);
            for (int i = 0; i < 7; i++)                                                                       // rubble round its foot
            {
                float a = i * 0.9f + z.Id, s = 3f + (i % 3) * 1.6f;
                MsPart(V3(Mathf.Cos(a) * (R + 4f), Mathf.Sin(a) * (R + 4f), s * 0.6f), a, a * 2f, 0.4f);
                MsO(0f, -s, s * 0.8f, s); MsO(0f, 0f, s * 1.1f, s * 0.9f); MsO(0f, s * 0.8f, s * 0.5f, s * 0.6f); MsLathe(i % 2 == 0 ? rock : pale, 0, 5);
                MsWhole();
            }
            msFlat = false;
            for (int i = 0; i < (hp < 0.6f ? 6 : 2); i++)                                                     // its cracks
            {
                float a = i * 1.05f, r = R * 0.97f;
                m3Bias = 3f;
                Vector3 p = V3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 6f + i * 3f), q = V3(Mathf.Cos(a + 0.18f) * r * 0.95f, Mathf.Sin(a + 0.18f) * r * 0.95f, 18f + i * 3f), w = V3(Mathf.Cos(a - 0.05f) * r * 0.9f, Mathf.Sin(a - 0.05f) * r * 0.9f, 30f + i * 2f);
                MsVein(p, q, 0.9f, new Rgba(0.15f, 0.1f, 0.07f)); MsVein(q, w, 0.8f, new Rgba(0.15f, 0.1f, 0.07f));
                m3Bias = 0f;
            }
            MsThingEnd();
        }

        /// A headstone, `u` 1 for a grave's (18 half wide), its rune lit by `heat`, over the point `at`; `lean` in radians.
        void MsHeadstone(int id, V2 at, float u, float lean, Rgba glow, float heat, float alpha, float rise)
        {
            V2 cam = new V2(0f, 1f);  // (they stand square to the arena, facing down the screen)
            bool made = AbMade("Headstone");  // (Blender's is cut off at the floor as it rises)
            if (!MsThingBegin(id, at, cam.Angle, u, glow.Mix(LStoneHi, 0.4f), 50f, (int)(heat * 12f) + (int)(rise * 12f) * 16, alpha, 0f, made ? -0.001f : 0f))
                return;
            if (made && BmAb("Headstone"))
            {
                AbHeadstone(lean, glow, heat, rise);
                MsThingEnd();
                return;
            }
            msGloss = 0.1f;
            MsBox(0f, 0f, 2.6f * rise, 6f, 21f, 2.8f, 1f, LStone.Darkened(0.25f));
            MsPart(V3(0f, 0f, -34f * (1f - rise)), 0f, 0f, lean);
            MsBox(0f, 0f, 17f, 3.8f, 16f, 14f, 1.4f, LStone);
            for (int i = 0; i < 7; i++)                                                                       // the rounded top, a corner chipped off
            {
                float a = MathX.Pi * (i + 0.5f) / 7f;
                if (i != 0)
                    MsBox(V3(0f, Mathf.Cos(a) * 8f, 31f + Mathf.Sin(a) * 8f), Vector3.right, V3(0f, -Mathf.Sin(a), Mathf.Cos(a)), V3(0f, Mathf.Cos(a), Mathf.Sin(a)), V3(3.8f, 4f, 8.2f), 0.9f, i % 2 == 0 ? LStone : LStone.Mix(LStoneHi, 0.14f));
            }
            m3Bias = 3f;
            Rgba rune = LSocket.Mix(glow, 0.15f + 0.85f * heat);
            MsHoop2(V3(4.2f, 0f, 27f), Vector3.right, 6f, 0.9f, rune, 12);
            MsVein(V3(4.4f, 0f, 9f), V3(4.4f, 0f, 37f), 0.9f, rune); MsVein(V3(4.4f, -6f, 27f), V3(4.4f, 6f, 27f), 0.9f, rune);
            MsVein(V3(4.2f, 9f, 17f), V3(4.2f, 5f, 11f), 0.6f, LSocket); MsVein(V3(4.2f, 5f, 11f), V3(4.2f, 8f, 5f), 0.6f, LSocket);
            MsWhole(); m3Bias = 1f;
            for (int i = 0; i < 5; i++)
                MsBlob(5f, -14f + i * 7f, 4.6f * rise, 2.6f, 3.6f, 1.8f, new Rgba(0.2f, 0.32f, 0.2f));        // moss
            MsThingEnd();
        }

        /// Grave Hands: the heaped earth, bony fingers clawing up out of it.
        void MsGraveHands(Zone z, float a, float pulse, float reach, float t)
        {
            bool made = AbMade("GraveHands");  // (Blender's arms are cut off at the floor)
            if (!MsThingBegin(z.Id * 2, z.Pos + new V2(0f, 4f), MathX.Pi / 2f, 1f, SoulCol, 24f, (int)(reach * 8f), a, 0f, made ? -0.001f : 0f))
                return;
            if (made && BmAb("GraveHands"))
            {
                AbGraveHands(pulse, reach, t);
                MsThingEnd();
                return;
            }
            msGloss = 0.05f;
            MsBlob(0f, 0f, 0f, 9f, 15f, 5f, LSoil); MsBlob(-1f, 2f, 1.6f, 6f, 9f, 4.4f, LSoilHi);
            for (int i = 0; i < 6; i++)
                MsBlob(7f - (i % 2) * 14f, -12f + i * 5f, 1f, 2.2f, 2.4f, 1.8f, i % 2 == 0 ? LSoil : LSoilHi);
            m3Bias = 2f;
            for (int h = -1; h <= 1; h += 2)
                for (int k = -1; k <= 1; k++)
                {
                    float up = (5f + 5f * reach) * (1.2f - 0.25f * Mathf.Abs(k)), w = Mathf.Sin(t * 4f + k + h) * 0.6f;
                    Vector3 f0 = V3(4f, h * 7f + k * 2f, 1f), f1 = V3(5f, h * 7f + k * 2.8f, up), f2 = V3(8f + w, h * 7f + k * 2.6f, up + 2.4f);
                    MsLimb(f0, f1, 0.9f, 0.8f, BoneCol, 5); MsLimb(f1, f2, 0.8f, 0.4f, BoneCol, 5); MsBlob(f1.x, f1.y, f1.z, 1.2f, 1.2f, 1.2f, BoneCol);
                }
            MsVein(V3(6f, -7f, 4.4f), V3(5f, 0f, 6f), 0.6f, SoulCol); MsVein(V3(5f, 0f, 6f), V3(7f, 7f, 4f), 0.6f, SoulCol);
            MsThingEnd();
        }

        /// One bone of a prison: a rib out of a clod of earth, curving up and in over the ring; `post`: a skull on it.
        void MsPrisonBone(int id, V2 at, V2 dir, float k, float bend, bool post, float spent, float charge, float t)
        {
            if (!MsThingBegin(id, at, (dir * -1f).Angle, 1f, SpiritCol, 44f, (int)(k * 16f) + (int)(spent * 8f) * 32, 1f - 0.45f * spent))
                return;
            if (BmAb("PrisonRib"))
            {
                AbPrisonBone(k, bend, post, spent, charge, t);
                MsThingEnd();
                return;
            }
            Rgba b = BoneCol.Mix(new Rgba(0.45f, 0.45f, 0.42f), 0.55f * spent);
            float h = (post ? 46f : 38f) * k;
            msGloss = 0.05f;
            MsBlob(-2f, 0f, 0f, 7f + 2f * k, 8f + 2f * k, 3.6f, LSoil); MsBlob(2f, 4f, 1f, 3.4f, 3.6f, 3f, LSoilHi); MsBlob(1f, -5f, 1f, 3f, 3f, 2.6f, LSoilHi);
            msGloss = 0.3f;
            Vector3 p0 = V3(-1f, 0f, 1f), p1 = V3(-2f, bend * 0.4f, h * 0.45f), p2 = V3(5f * k, bend * 0.8f, h * 0.82f), p3 = V3(15f * k, bend, h);
            MsBlob(p0.x, p0.y, 3f, 5f, 5.4f, 3.6f, b);
            MsLimb(p0, p1, 4.2f, 3.4f, b, 8); MsLimb(p1, p2, 3.4f, 2.6f, b, 8);
            if (post)
            {
                MsPart(p2 + V3(2f, 0f, 6f), 0.2f); MsSkullOf(1.5f, false, t); MsWhole();
            }
            else
            {
                MsSpike(p2, p3, 2.6f, b, 7);
                m3Bias = 2f; MsGlow(p3.x, p3.y, p3.z, 1f + 1.4f * charge, 1f + 1.4f * charge, 1f + 1.4f * charge, SpiritCol.Mix(MWhite, 0.4f));
            }
            MsThingEnd();
        }

        /// The Gust Gate's wind: ribbons climbing round its rim.
        void MsGust(Zone z, float r, float a, float age)
        {
            if (!PvModelBegin(z.Pos))
                return;
            const int n = 5, steps = 16;
            for (int i = 0; i < n; i++)
            {
                float g0 = -age * 3.4f + i * MathX.Tau / n;
                for (int s = 0; s < steps; s++)
                {
                    float u0 = (float)s / steps, u1 = (s + 1f) / steps, g = g0 + u0 * 1.9f, h = g0 + u1 * 1.9f, w0 = 5.5f * Mathf.Sin(u0 * MathX.Pi), w1 = 5.5f * Mathf.Sin(u1 * MathX.Pi);
                    V2 p = z.Pos + V2.FromAngle(g) * (r * (1f - 0.1f * u0)), q = z.Pos + V2.FromAngle(h) * (r * (1f - 0.1f * u1));
                    float z0 = 5f + 46f * u0, z1 = 5f + 46f * u1;
                    SetColor((s % 4 == 0 ? GustPale : GustMint).WithAlpha((0.2f + 0.5f * u0) * (1f - u0 * u0) * a * 1.4f));
                    Vector3 a0 = new Vector3(p.X, p.Y, z0), b0 = new Vector3(p.X, p.Y, z0 + w0), a1 = new Vector3(q.X, q.Y, z1), b1 = new Vector3(q.X, q.Y, z1 + w1);
                    PvModelTri(a0, a1, b1); PvModelTri(a0, b1, b0);
                }
            }
            PvModelEnd();
            PvFloor();
        }
    }
}
