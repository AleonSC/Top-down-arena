using UnityEngine;

namespace Arena
{
    /// The basic faction as sculpted figures in the 3D view (Docs/Models3D.md; the kit: Sculpt.cs); the Grunt and the Brute are in
    /// SculptedEnemies.cs.
    ///   Sniper  a cloaked marksman, a long rifle     Spinner  a hovering turret ringed with barrels    Mortar  a walker with a great tube
    ///   Shielder  a heavy behind a curved shield     Lunger  a hound that coils and leaps              Swarmer  a ball that's mostly mouth
    public partial class ArenaApp
    {
        /// The Sniper: a lean marksman in a hooded cape, one lit eye, a rifle longer than it is; levelled as it takes aim.
        void MsSniper(Enemy e, Rgba col, float t)
        {
            if (BmSniper(e, t))
                return;  // (made in Blender: BasicBlender.cs)
            bool aim = e.Winding;
            Rgba cloth = new Rgba(0.21f, 0.2f, 0.2f), cape = col.Mix(MsBoot, 0.42f), trim = col;
            float b = MsLegs(e, 20f, 4.8f, 2.7f, cloth, cloth, MsBoot, 10f);
            msGloss = 0.1f;
            MsO(0f, 16f + b, 5.6f, 7f); MsO(0f, 21f + b, 5f, 6.4f); MsO(0.5f, 29f + b, 6.2f, 8.8f); MsO(0f, 34f + b, 4.6f, 7f); MsO(0f, 36.5f + b, 2.6f, 3.6f);
            MsLathe(cloth, 14);
            m3Bias = 1f;
            for (int k = 0; k < 3; k++)                                         // rounds slung across its chest
                MsLimb(V3(6.6f, -4f + k * 4f, 31f - k * 3.4f + b), V3(7.2f, -4f + k * 4f, 27.4f - k * 3.4f + b), 1.1f, 1.1f, CourtGold, 6);
            m3Bias = 0f;
            for (int k = 0; k < 9; k++)                                         // the cape, round its back
            {
                float a = 1.25f + k * (MathX.Tau - 2.5f) / 8f, sway = Mathf.Sin(t * 3f + k) * 0.8f;
                MsE(MsRound(a, 7.6f, 35f + b), MsRound(a, 12f + sway, 9f + b + (k % 2) * 3f));
            }
            MsSheet(cape);
            Vector3 grip = aim ? V3(11f, 5f, 31f + b) : V3(10f, 7f, 23f + b), d = V3(1f, aim ? -0.03f : -0.12f, aim ? -0.04f : 0.18f).normalized;
            Vector3 q = Vector3.Cross(Vector3.forward, d).normalized, up = Vector3.Cross(d, q);
            msGloss = 0.8f;
            MsBox(grip + d * 3f, d, q, up, V3(9f, 1.6f, 2.4f), 0.7f, MsGun);
            MsBox(grip - d * 9f - up * 1f, d, q, up, V3(5f, 1.3f, 2.6f), 0.7f, trim.Mix(MsBoot, 0.35f));
            MsLimb(grip + d * 11f + up * 0.6f, grip + d * 38f + up * 0.6f, 1.2f, 1f, MsSteel, 7);
            MsLimb(grip + d * 36f + up * 0.6f, grip + d * 41f + up * 0.6f, 1.8f, 1.8f, MsGun, 7);
            MsLimb(grip - d * 1f + up * 4.4f, grip + d * 8f + up * 4.4f, 1.6f, 1.9f, MsGun, 8);       // the scope
            Vector3 lens = grip + d * 10f + up * 4.4f, muzzle = grip + d * 43f + up * 0.6f;
            MsGlow(lens.x, lens.y, lens.z, 1.6f, 1.6f, 1.6f, col.Mix(Rgba.White, 0.5f));
            if (aim)
            {
                float g = 2f + Mathf.Sin(t * 30f) * 0.6f;
                MsGlow(muzzle.x, muzzle.y, muzzle.z, g, g, g, col.Mix(Rgba.White, 0.5f));
            }
            MsHands(grip - d * 2f, grip + d * 14f - up * 1.4f, cloth, MsBoot, b, 0.82f);
            MsHood(cape, trim, col.Mix(Rgba.White, 0.55f), b + 1f);
        }

        /// The Spinner: a turret afloat, six barrels round it, spun up and glowing while it sprays.
        void MsSpinner(Enemy e, Rgba col, float t)
        {
            if (BmSpinner(e, t))
                return;  // (made in Blender: BasicBlender.cs)
            bool burst = e.Phase == 1;
            float spin = t * (burst ? 7f : 1.5f) + e.Id - e.Facing, z = 23f + Mathf.Sin(t * 2f + e.Id) * 1.3f, heat = burst ? 0.5f + 0.5f * Mathf.Sin(t * 20f) : 0f;
            Rgba dark = col.Mix(MsBoot, 0.65f), hot = new Rgba(1f, 0.85f, 0.5f);
            MsGlow(0f, 0f, z - 11f, 7f, 7f, 4f, hot.WithAlpha(0.7f));             // the jet that holds it up
            msGloss = 0.7f;
            MsO(0f, z - 12f, 6f, 6f); MsO(0f, z - 8f, 11f, 11f); MsO(0f, z - 3f, 17f, 17f); MsO(0f, z + 3f, 17f, 17f); MsO(0f, z + 8f, 13f, 13f); MsO(0f, z + 10f, 8f, 8f);
            MsLathe(dark, 0, 12, 0f, spin);
            m3Bias = 1f;
            MsO(0f, z - 1.6f, 18f, 18f); MsO(0f, z + 1.6f, 18f, 18f);
            MsLathe(col.Mix(hot, heat * 0.6f), 0, 12, 0f, spin);
            m3Bias = 0f;
            MsBlob(0f, 0f, z + 10f, 9f, 9f, 6.4f, col);
            m3Bias = 3f;
            MsBlob(6.6f, 0f, z + 12f, 3.6f, 6f, 3f, MsBoot);
            m3Bias = 5f;
            MsGlow(8.6f, 0f, z + 12.6f, 2.2f, 4f, 1.7f, burst ? Rgba.White : hot);   // its eye keeps on you
            m3Bias = 0f;
            for (int k = 0; k < 6; k++)
            {
                float a = spin + k * MathX.Tau / 6f;
                Vector3 d = MsRound(a, 1f, 0f), c = V3(0f, 0f, z);
                MsLimb(c + d * 15f, c + d * 23f, 3f, 2.7f, MsGun, 7);
                MsLimb(c + d * 22f, c + d * 26f, 3.4f, 3.4f, dark, 7);
                Vector3 m = c + d * 27.6f;
                float g = burst ? 2.8f + heat : 1.7f;
                MsGlow(m.x, m.y, m.z, g, g, g, burst ? hot : col.Mix(Rgba.White, 0.2f));
            }
        }

        /// The Mortar: a squat walker on four iron legs, a great tube on its back tipped up at the sky; the shell in it glows as it winds up.
        void MsMortar(Enemy e, Rgba col, float t)
        {
            if (BmMortar(e, t))
                return;  // (made in Blender: BasicBlender.cs)
            float glow = e.Winding ? 0.5f + 0.5f * Mathf.Sin(t * 18f) : 0f;
            MsWalk(e, out float swing, out float amt, out V2 mv);
            Rgba plate = col.Mix(MsBoot, 0.3f), dark = col.Mix(MsBoot, 0.7f), hot = new Rgba(1f, 0.8f, 0.4f);
            float b = Mathf.Abs(swing) * amt - glow;
            for (int f = -1; f <= 1; f += 2)
                for (int s = -1; s <= 1; s += 2)
                {
                    float k = swing * s * f * 5f * amt;
                    Vector3 foot = V3(f * 16f + mv.X * k, s * 17f + mv.Y * k, 2.6f + Mathf.Max(0f, k) * 0.7f);
                    msGloss = 0.5f;
                    MsArm(V3(f * 7f, s * 9f, 16f + b), foot, V3(f * 0.5f, s * 0.6f, 1f), 24f, 3.4f, 2.8f, 2.2f, plate, dark);
                    MsBlob(foot.x, foot.y, foot.z, 4.6f, 4.6f, 2.4f, dark);
                }
            MsBox(0f, 0f, 17f + b, 13f, 11.5f, 5.6f, 2.4f, plate);
            MsBox(12.6f, 0f, 18f + b, 2.6f, 7.4f, 3.6f, 1.2f, dark);
            m3Bias = 2f;
            for (int s = -1; s <= 1; s += 2)
                MsGlow(15.2f, s * 3.6f, 18.6f + b, 0.9f, 1.8f, 1.2f, col.Mix(Rgba.White, 0.5f));
            m3Bias = 0f;
            MsLimb(V3(-3f, -10f, 25f + b), V3(-3f, 10f, 25f + b), 4f, 4f, dark, 10);   // the trunnion
            Vector3 d = V3(0.5f, 0f, 0.87f), at = V3(-6f, 0f, 21f + b - glow * 1.5f);
            msGloss = 0.7f;
            MsLimb(at, at + d * 25f, 8f, 7.4f, plate, 12);
            for (int k = 0; k < 2; k++)
                MsLimb(at + d * (6f + k * 9f), at + d * (8f + k * 9f), 9f, 9f, dark, 12);
            MsLimb(at + d * 23f, at + d * 28f, 8.8f, 8.8f, col, 12);
            Vector3 m = at + d * 36.4f;
            m3Bias = 3f;
            MsBlob(m, Vector3.Cross(Vector3.up, d), Vector3.up, d, 6f, 6f, 1f, hot.Mix(MsBoot, 0.6f * (1f - glow)), false);
            m3Bias = 0f;
            if (glow > 0f)
                MsGlow(m.x, m.y, m.z, 9f + 3f * glow, 9f + 3f * glow, 9f + 3f * glow, hot.WithAlpha(0.3f * glow));
            for (int s = -1; s <= 1; s += 2)                                     // two shells racked at its side
                MsLimb(V3(-7f, s * 13f, 16f + b), V3(-7f, s * 13f, 23f + b), 2.8f, 2.4f, CourtGold, 8);
        }

        /// The Shielder: a heavy trooper behind a curved shield of blue steel that dims and cracks as it wears, then is gone.
        void MsShielder(Enemy e, Rgba col, float t)
        {
            if (BmShielder(e, t))
                return;  // (made in Blender: BasicBlender.cs)
            bool broken = e.Phase >= Game.ShieldBroken;
            float b = MsLegs(e, 17f, 6.6f, 4.2f, MsSuit, MsPlate.Mix(MsBoot, 0.3f), MsBoot, 7f);
            Rgba plate = col.Mix(MsPlate, 0.5f), dark = MsSuit;
            MsTorso(dark, plate, MsBoot, b, 1.1f);
            MsHands(broken ? V3(13f, 13f, 21f + b) : V3(16f, 11f, 25f + b), broken ? V3(13f, -13f, 21f + b) : V3(16f, -11f, 25f + b), dark, plate, b, 1.1f);
            MsHelm(plate, new Rgba(0.7f, 0.88f, 1f), col, b);
            if (broken)
                return;
            float R = (e.Radius + 7f) / mU;
            Rgba steel = new Rgba(0.62f, 0.78f, 1f).Mix(new Rgba(0.25f, 0.3f, 0.42f), 0.18f * e.Phase);
            msGloss = 1f;
            for (int k = 0; k <= 10; k++)
            {
                float a = Mathf.Lerp(-1.13f, 1.13f, k / 10f);
                MsE(MsRound(a, R + 1f, 6f + b), MsRound(a, R - 1f, 40f + b));
            }
            float over = MsFront() ? 7f : 0f;                                      // (from the front it hides the gloves behind it)
            MsSheet(steel, over);
            for (int k = 0; k < 6; k++)                                          // the lit band across it
            {
                float a = -0.6f + k * 0.24f;
                MsE(MsRound(a, R + 1.2f, 28f + b), MsRound(a, R + 1f, 32f + b));
            }
            MsSheet(new Rgba(0.85f, 0.95f, 1f), over + 3f, false);
            m3Bias = over + 3f;
            for (int k = 0; k < e.Phase * 2; k++)                                // its cracks
            {
                float a = -1.13f + 2.26f * (0.12f + 0.76f * (((e.Id * 37 + k * 61) % 97) / 96f)), h = 14f + (k * 7) % 18;
                MsVein(MsRound(a, R + 1f, h + 8f + b), MsRound(a + 0.08f, R + 1f, h + b), 0.8f, new Rgba(0.1f, 0.13f, 0.25f));
                MsVein(MsRound(a + 0.08f, R + 1f, h + b), MsRound(a - 0.03f, R + 1f, h - 8f + b), 0.8f, new Rgba(0.1f, 0.13f, 0.25f));
            }
            m3Bias = 0f;
        }

        /// The Lunger: a lean hound in armoured hide; it coils back on its haunches as it winds up, and stretches out in the leap.
        void MsLunger(Enemy e, Rgba col, float t)
        {
            if (BmLunger(e, t))
                return;  // (made in Blender: BasicBlender.cs)
            float w = Mathf.Max(0f, LungeWindT(e, t)), leap = e.Phase == 2 ? 1f : 0f;
            MsWalk(e, out float swing, out float amt, out V2 mv);
            Rgba hide = col, dark = col.Mix(MsBoot, 0.62f), bone = new Rgba(0.96f, 0.9f, 0.86f), eye = new Rgba(1f, 0.95f, 0.6f);
            float z = 19f - 4f * w + 5f * leap, pitch = -0.22f * w + 0.06f * leap;
            for (int f = -1; f <= 1; f += 2)
                for (int s = -1; s <= 1; s += 2)
                {
                    float k = leap > 0f ? f * 9f : swing * f * (s > 0 ? 1f : 0.7f) * 9f * amt;
                    Vector3 hip = V3(f * 13f - 3f * w, s * 6f, z - (f > 0 ? 0f : 3f * w)), foot = V3(f * 14f + mv.X * k - (leap > 0f ? 0f : 4f * w), s * 7.4f + mv.Y * k, 2.6f + (leap > 0f ? 9f : Mathf.Max(0f, k) * 0.45f));
                    MsArm(hip, foot, V3(f > 0 ? -0.6f : 0.9f, 0f, 0.2f), z + 2f, 4f, 2.8f, 1.9f, hide.Mix(MsBoot, 0.35f), dark);
                    MsBlob(foot.x + 1.8f, foot.y, foot.z - 0.6f, 3.6f, 2.6f, 1.8f, dark);
                    for (int c = -1; c <= 1; c++)
                        MsSpike(V3(foot.x + 4f, foot.y + c * 1.6f, foot.z - 1f), V3(foot.x + 7.6f, foot.y + c * 1.9f, foot.z - 1.8f), 0.8f, bone, 5);
                }
            msGloss = 0.4f;
            MsPart(V3(-1f - 3f * w, 0f, z + 2f), pitch);
            MsBlob(8f, 0f, 1f, 11f, 7.4f, 8.4f, hide);                             // chest, waist, haunches
            MsBlob(-2f, 0f, 1f, 11f, 6.4f, 6.4f, dark);
            MsBlob(-12f, 0f, 0f, 8.6f, 7.8f, 7.4f, hide);
            for (int k = 0; k < 6; k++)                                          // the spines, raised as it coils
                MsSpike(V3(12f - k * 5f, 0f, 8f - Mathf.Abs(k - 1.4f) * 0.7f), V3(7f - k * 5.6f, 0f, 14.5f + 4f * w - Mathf.Abs(k - 1.4f) * 1.4f), 2.2f, bone, 5);
            MsArm(V3(-19f, 0f, 1f), V3(-33f, Mathf.Sin(t * 7f + e.Id) * 5f, 8f + 5f * w), V3(0f, 0f, -1f), 20f, 2.4f, 1.8f, 0.6f, dark, dark);  // the tail
            Vector3 neck = MsAt(V3(17f, 0f, 5f));
            MsWhole();
            float gape = Mathf.Max(0.25f + 0.1f * Mathf.Sin(t * 8f), Mathf.Max(w * 0.6f, leap));
            Vector3 head = neck + V3(9f - 4f * w, 0f, 5f - 3f * w);
            MsLimb(neck - V3(5f, 0f, 1f), head, 6f, 5f, hide, 10);
            MsPart(head, 0.12f - 0.25f * gape);
            MsBlob(0f, 0f, 1f, 6.4f, 5.8f, 5.2f, hide);
            MsBlob(7f, 0f, 0.4f, 6.4f, 3.8f, 2.8f, hide);                          // the muzzle
            for (int s = -1; s <= 1; s += 2)
            {
                MsSpike(V3(-1f, s * 3.6f, 4f), V3(-8f, s * 6.4f, 10f), 2.2f, dark, 5);   // ears laid back
                for (int k = 0; k < 3; k++)
                    MsSpike(V3(11.6f - k * 2.6f, s * (1.8f + k * 0.6f), -1.6f), V3(11.8f - k * 2.6f, s * (1.8f + k * 0.6f), -4.8f), 0.8f, bone, 5);
                m3Bias = 2f;
                MsGlow(4.6f, s * 3.8f, 3f, 1.7f, 1f, 1f, eye);
                m3Bias = 0f;
            }
            MsPart(head + V3(0f, 0f, -2f), 0.25f + 0.55f * gape);
            MsBlob(6f, 0f, -1.4f, 6.4f, 3.2f, 1.6f, dark);                          // the jaw
            MsWhole();
        }

        /// The Swarmer: a white ball that's mostly mouth, on two quick feet; it gapes wider as it closes on you.
        void MsSwarmer(Enemy e, Rgba col, float t)
        {
            if (BmSwarmer(e, t))
                return;  // (made in Blender: BasicBlender.cs)
            float near = MathX.Clamp01(1f - HiveNearestPlayer(e.Disp) / 120f), chew = 0.5f + 0.5f * Mathf.Sin(t * 11f + e.Id * 1.7f), open = 0.25f + 0.75f * chew * (0.5f + 0.5f * near);
            Rgba grey = new Rgba(0.6f, 0.62f, 0.7f);
            MsLegs(e, 9f, 7f, 3f, grey, grey, MsBoot, 8f);
            Vector3 c = V3(0f, 0f, 21f);
            const float R = 18f;
            Vector3 hinge = c - V3(0.5f * R, 0f, 0f);
            msGloss = 0.8f;
            MsBlob(c.x - 1f, c.y, c.z, 0.84f * R, 0.86f * R, 0.6f * R, new Rgba(0.32f, 0.04f, 0.1f));
            for (int j = -1; j <= 1; j += 2)                                       // two half shells, a saw of teeth on each
            {
                MsPart(hinge, j > 0 ? -(0.05f + open * 0.55f) : 0.05f + open * 0.4f);
                MsBlob(0.5f * R, 0f, j * 0.36f * R, R, 0.98f * R, 0.6f * R, j > 0 ? col : col.Mix(grey, 0.35f));
                for (int k = -4; k <= 4; k++)
                {
                    float a = (k + (j > 0 ? 0.5f : 0f)) * 0.33f;
                    if (j > 0 && k == 4)
                        break;
                    Vector3 at = V3(0.5f * R + Mathf.Cos(a) * 0.92f * R, Mathf.Sin(a) * 0.9f * R, j * 0.16f * R);
                    MsSpike(at, at - V3(0f, 0f, j * 0.3f * R), 0.13f * R, Rgba.White, 5);
                }
            }
            MsWhole();
        }
    }
}
