using UnityEngine;

namespace Arena
{
    /// The Twin Reapers' cult as sculpted figures in the 3D view (Docs/Models3D.md; the kit: Sculpt.cs), each in its sworn side's
    /// colour, Dusk pink or Dawn blue. The Acolyte is in SculptedEnemies.cs; the tethers and guide lines stay ReaperCultLook.cs's.
    /// Drawn when their Blender models (CultBlender.cs, `BmCult`) are off.
    ///   Wisp  a flame with a face        Bound Wraith  a ghost in a ring of chain    Scythe Wraith  a ghost and its scythe
    ///   Lamplighter  a lantern on a crook  Mourner  a veiled lady, two veils round her  Gravedigger  a hulk with a shovel   Shade  smoke
    public partial class ArenaApp
    {
        /// A flame standing at `c`: `R` wide, `H` tall, licking back from where it goes; a hot heart, two dark eyes.
        void MsFlame(Vector3 c, float R, float H, Rgba col, Rgba heart, float t, int seed)
        {
            float w = Mathf.Sin(t * 9f + seed), w2 = Mathf.Sin(t * 13f + seed * 2f);
            msGloss = 0.2f;
            MsGlow(c.x, c.y, c.z, R * 1.7f, R * 1.7f, H * 0.75f, col.WithAlpha(0.14f));
            MsBlob(c.x, c.y, c.z - H * 0.12f, R, R, R * 1.02f, col);
            MsSpike(c + V3(-R * 0.1f, 0f, H * 0.02f), c + V3(-R * (0.75f + 0.1f * w), w * R * 0.2f, H * 0.68f), R * 0.86f, col, 10);  // its tongues
            for (int k = 0; k < 4; k++)
            {
                float a = 1.1f + k * 1.36f, h = H * (0.3f + 0.12f * Mathf.Sin(t * 11f + k * 2f + seed));
                Vector3 o = MsRound(a, R * 0.62f, 0f);
                MsSpike(c + o + V3(0f, 0f, -H * 0.02f), c + o * 1.35f + V3(-R * 0.45f, 0f, h), R * 0.42f, col.Mix(heart, 0.2f), 6);
            }
            m3Bias = 1.5f;
            MsGlow(c.x + R * 0.42f, c.y, c.z - H * 0.1f, R * 0.68f, R * 0.74f, R * (0.74f + 0.05f * w2), heart);
            m3Bias = 3f;
            for (int s = -1; s <= 1; s += 2)
                MsGlow(c.x + R * 1.06f, c.y + s * R * 0.3f, c.z - H * 0.04f, R * 0.1f, R * 0.14f, R * 0.24f, new Rgba(0.16f, 0.05f, 0.08f));
            m3Bias = 0f;
        }

        void MsWisp(Enemy e, Rgba col, float t)
        {
            if (BmCult(e, t))
                return;
            float z = 24f + Mathf.Sin(t * 4f + e.Id) * 2f;
            MsFlame(V3(0f, 0f, z), 16f, 40f, col, CultBone, t, e.Id);
            for (int k = 1; k <= 3; k++)                                       // embers behind it
                MsGlow(-16f - k * 8f, Mathf.Sin(t * 14f + k + e.Id) * 4f, z - 4f + k * 2f, 5f - k, 5f - k, 5f - k, col.WithAlpha(0.7f));
        }

        /// A ghost's shroud, afloat: shoulders in a torn cape, its body wasting to a tail that streams behind. How high it hovers.
        float MsShroud(Enemy e, Rgba robe, Rgba deep, float t, float wide = 1f)
        {
            MsWalk(e, out float swing, out float amt, out V2 mv);
            float b = 3f + Mathf.Sin(t * 2.6f + e.Id) * 1.6f, sway = Mathf.Sin(t * 3.4f + e.Id) * 1.4f, drag = -4f - amt * 7f;
            msGloss = 0.1f;
            MsLimb(V3(0f, 0f, 21f + b), V3(drag * 0.5f, sway * 0.6f, 11f + b), 7.4f * wide, 5f * wide, robe, 12);  // the tail
            MsLimb(V3(drag * 0.5f, sway * 0.6f, 11.5f + b), V3(drag * 1.4f, sway * 1.6f, 4f + b), 5f * wide, 2.6f, robe, 10);
            MsSpike(V3(drag * 1.4f, sway * 1.6f, 4.5f + b), V3(drag * 2.6f, sway * 3f, 0.5f + b), 2.6f, robe, 8);
            for (int k = 0; k < 6; k++)                                         // rags hanging off it
            {
                float a = 0.5f + k * MathX.Tau / 6f, h = 8f + 3f * Mathf.Sin(k * 2.3f);
                Vector3 o = MsRound(a, 7.4f * wide, 20f + b);
                MsSpike(o, V3(o.x * 1.1f + drag * 0.9f, o.y * 1.15f + sway, h + b), 3f * wide, k % 2 == 0 ? robe : deep, 6);
            }
            MsO(0f, 18f + b, 7.6f * wide, 8.6f * wide); MsO(0.5f, 27f + b, 7.8f * wide, 11f * wide); MsO(0f, 33f + b, 5.6f * wide, 8f * wide); MsO(0f, 35.5f + b, 3f, 4f);
            MsLathe(robe, 16, 0, 0.05f);
            MsO(0f, 27f + b, 10f * wide, 14.4f * wide); MsO(0f, 32.5f + b, 7.8f * wide, 11.4f * wide); MsO(0.5f, 36f + b, 4.4f, 5.6f);
            m3Bias = 0.6f; MsLathe(deep, 16, 0, 0.12f); m3Bias = 0f;            // the torn cape
            return b;
        }

        /// A ghost's bony hand at `h`, three claws along `d`.
        void MsClaw(Vector3 h, Vector3 d, Rgba bone)
        {
            Vector3 q = Vector3.Cross(Vector3.forward, d).normalized;
            MsBlob(h.x, h.y, h.z, 2.3f, 2.3f, 2f, bone);
            for (int k = -1; k <= 1; k++)
                MsSpike(h + q * (k * 1.5f), h + d * 6f + q * (k * 3f) - V3(0f, 0f, 1.6f), 0.9f, bone, 5);
        }

        /// The Bound Wraith: a ghost reaching for you, a ring of chain turning round it; channelling, both hands raised to its partner.
        void MsBoundWraith(Enemy e, Rgba col, float t)
        {
            if (BmCult(e, t))
                return;
            bool channel = e.Phase == Game.BoundChanneling;
            Rgba robe = col.Mix(MsBoot, 0.42f), deep = col.Mix(MsBoot, 0.72f);
            float b = MsShroud(e, robe, deep, t), reach = Mathf.Sin(t * 3f + e.Id) * 2f;
            Vector3 r = channel ? V3(12f, 13f, 45f + b) : V3(19f + reach, 8f, 27f + b), l = channel ? V3(12f, -13f, 45f + b) : V3(19f - reach, -8f, 27f + b);
            MsSleeves(r, l, robe, CultBone, b);
            Vector3 d = channel ? V3(0.3f, 0f, 0.95f) : V3(1f, 0f, 0f);
            MsClaw(r, d, CultBone);
            MsClaw(l, d, CultBone);
            msGloss = 1f;
            const int links = 10;
            for (int k = 0; k < links; k++)                                     // the chain
            {
                float a = t * 1.5f + k * MathX.Tau / links;
                Vector3 at = MsRound(a, 19f, 19f + b + Mathf.Sin(a * 2f + t) * 1.5f);
                MsBlob(at, MsRound(a + MathX.Pi / 2f, 1f, 0f), MsRound(a, 1f, 0f), Vector3.forward, 5f, k % 2 == 0 ? 1.1f : 2.2f, k % 2 == 0 ? 2.2f : 1.1f, k % 2 == 0 ? MsSteel : col.Mix(Rgba.White, 0.4f));
            }
            MsHood(robe, deep, col.Mix(Rgba.White, 0.55f), b);
        }

        /// The Scythe Wraith: a taller ghost, its scythe across its front; drawn back over its shoulder as it marks you, swept as it reaps.
        void MsScytheWraith(Enemy e, Rgba col, float t)
        {
            if (BmCult(e, t))
                return;
            Rgba robe = col.Mix(MsBoot, 0.48f), deep = col.Mix(MsBoot, 0.76f);
            float b = MsShroud(e, robe, deep, t, 1.08f);
            bool mark = e.Phase == 1, reap = e.Phase == 2;
            float a = mark ? 1.9f : reap ? -0.9f : 0.75f, tilt = mark ? 0.7f : reap ? 0f : 0.55f;
            Vector3 d = V3(Mathf.Cos(a) * Mathf.Cos(tilt), Mathf.Sin(a) * Mathf.Cos(tilt), Mathf.Sin(tilt)), q = MsRound(a - MathX.Pi / 2f, 1f, 0f);
            Vector3 grip = MsRound(a * 0.55f, 13f, 27f + b), head = grip + d * 25f, tail = grip - d * 20f;
            if (tail.z < 3f)
                tail.z = 3f;
            MsSleeves(grip + d * 6f, grip - d * 7f, robe, CultBone, b);
            MsLimb(tail, head, 1.3f, 1.5f, new Rgba(0.36f, 0.24f, 0.16f), 7);
            MsBlob(head.x, head.y, head.z, 2.6f, 2.6f, 2.6f, col.Mix(Rgba.White, 0.3f));
            msGloss = 1f;
            Vector3 o = reap ? -d : Vector3.Cross(q, d);                        // (which way the blade hangs)
            if (!reap && o.z > 0f)
                o = -o;
            for (int k = 0; k <= 8; k++)                                        // the blade: a long hook thinning to its point
            {
                float u = k / 8f, w = 7.5f * (1f - u) * (1f - u * 0.3f) + 0.1f;
                Vector3 at = head + q * (u * 33f) + o * (u * u * 15f - 1f);
                MsE(at, at + o * w);
            }
            MsSheet(reap ? Rgba.White : CultBone);
            MsHood(robe, deep, col.Mix(Rgba.White, 0.55f), b);
        }

        /// The Lamplighter: a robed cultist, a gold lantern hung before it from a crook; it flares as it winds up.
        void MsLamplighter(Enemy e, Rgba col, float t)
        {
            if (BmCult(e, t))
                return;
            float glow = e.Winding ? 1f : 0.3f + 0.08f * Mathf.Sin(t * 5f + e.Id);
            Rgba robe = col.Mix(MsBoot, 0.38f), deep = col.Mix(MsBoot, 0.7f), iron = CultGold.Mix(MsBoot, 0.55f);
            float b = MsRobe(e, robe, deep, CultGold.Mix(col, 0.35f), t);
            Vector3 hand = V3(12f, 11f, 28f + b), top = V3(17f, 9f, 56f + b), hook = V3(28f, 1f, 54f + b);
            MsSleeves(hand, V3(12f, -9f, 23f + b), robe, CultBone, b);
            MsLimb(V3(10f, 12f, 1f), top, 1.4f, 1.4f, MsLeather, 7);
            MsLimb(top, V3(23f, 5f, 59f + b), 1.4f, 1.2f, MsLeather, 7);
            MsLimb(V3(23f, 5f, 59f + b), hook, 1.2f, 0.9f, MsLeather, 7);
            MsLimb(hook, hook - V3(0f, 0f, 7f), 0.5f, 0.5f, iron, 5);
            Vector3 l = hook - V3(0f, 0f, 15f);
            msGloss = 1f;
            MsGlow(l.x, l.y, l.z, 9f + 9f * glow, 9f + 9f * glow, 9f + 9f * glow, CultGold.WithAlpha(0.12f + 0.2f * glow));
            MsGlow(l.x, l.y, l.z, 3.6f, 3.6f, 4.8f, CultGold.Mix(Rgba.White, 0.25f + glow * 0.6f));
            for (int k = 0; k < 4; k++)
                MsLimb(l + MsRound(0.785f + k * MathX.Pi / 2f, 5f, -5f), l + MsRound(0.785f + k * MathX.Pi / 2f, 4.4f, 5f), 0.8f, 0.8f, iron, 5);
            MsO(l.x, l.z + 4.6f, 6.4f, 6.4f); MsO(l.x, l.z + 9f, 0.6f, 0.6f);
            MsLatheAt(l.y, iron, 4);
            MsO(l.x, l.z - 6.6f, 5.6f, 5.6f); MsO(l.x, l.z - 4.8f, 5.6f, 5.6f);
            MsLatheAt(l.y, iron, 4);
            MsHood(robe, CultGold.Mix(col, 0.35f), new Rgba(1f, 0.9f, 0.6f), b);
        }

        /// A lathe `y` to the side of the figure's middle.
        void MsLatheAt(float y, Rgba col, int sides)
        {
            Vector3 keep = msFo;
            msFo += msFy * y;
            MsLathe(col, 0, sides);
            msFo = keep;
        }

        /// The Mourner: a tall lady under a long veil, her face pale with tears; a Dusk and a Dawn veil turn round her, wider as she weeps.
        void MsMourner(Enemy e, Rgba col, float t)
        {
            if (BmCult(e, t))
                return;
            bool weep = e.Phase == 1;
            float spread = weep ? 1f : 0.4f;
            Rgba robe = col.Mix(MsBoot, 0.5f), deep = col.Mix(MsBoot, 0.74f), veil = col.Mix(Rgba.White, 0.35f);
            float b = MsRobe(e, robe, deep, col.Mix(Rgba.White, 0.3f), t);
            MsSleeves(weep ? V3(11f, 4.5f, 37f + b) : V3(12f, 4f, 24f + b), weep ? V3(11f, -4.5f, 37f + b) : V3(12f, -4f, 24f + b), robe, CultBone, b);
            float z = 41f + b;
            MsPart(V3(1f, 0f, z), weep ? 0.3f : 0.12f);                          // her face, two streaks down it
            MsBlob(1.6f, 0f, 0f, 5.2f, 5.2f, 6.4f, CultBone);
            m3Bias = 2f;
            for (int s = -1; s <= 1; s += 2)
            {
                MsGlow(6.3f, s * 2f, 1.2f, 0.7f, 1.2f, 0.7f, deep);
                MsVein(V3(6.6f, s * 2f, 0.6f), V3(5.6f, s * 2.2f, -4.6f), 0.55f, col.Mix(Rgba.White, 0.2f));
            }
            m3Bias = 0f;
            MsBlob(-1.6f, 0f, 1.6f, 6f, 6.6f, 7f, veil);
            for (int s = -1; s <= 1; s += 2)                                     // the veil, from her brow to her waist
            {
                for (int k = 0; k < 6; k++)
                {
                    float u = k / 5f;
                    MsE(V3(3.4f - u * 5f, s * (4.6f + u * 5.4f), 6f - u * 24f), V3(-7f - u * 7f, s * (1f + u * 2f), 6f - u * 29f));
                }
                MsSheet(veil, 0.5f);
            }
            MsWhole();
            for (int v = 0; v < 2; v++)                                         // the two veils round her
            {
                float from = v == 0 ? t * 1.5f : -t * 1.5f + MathX.Pi, wide = 1.4f + spread, R = 17f + 9f * spread, zz = v == 0 ? 25f : 17f;
                for (int k = 0; k < 11; k++)
                {
                    float u = k / 10f, a = from + u * wide, h = (3f + 3f * spread) * Mathf.Sin(MathX.Pi * (0.12f + 0.8f * u)), w = zz + Mathf.Sin(a * 3f + t * 2f) * 1.6f;
                    MsE(MsRound(a, R, w - h), MsRound(a, R + 1.4f, w + h));
                }
                MsSheet((v == 0 ? CultDusk : CultDawn).Mix(Rgba.White, 0.15f));
            }
        }

        /// The Gravedigger: a stooped hulk in a long coat and a wide hat, a shovel over its shoulder, a lantern at its belt.
        void MsGravedigger(Enemy e, Rgba col, float t)
        {
            if (BmCult(e, t))
                return;
            Rgba coat = col.Mix(MsBoot, 0.58f), dark = col.Mix(MsBoot, 0.8f), skin = CultBone.Mix(CultEarth, 0.5f);
            float b = MsLegs(e, 16f, 6.5f, 4.2f, dark, dark, MsLeather, 8f);
            msGloss = 0.1f;
            MsO(-0.5f, 9f + b, 12f, 14f); MsO(0f, 17f + b, 10f, 12f); MsO(1f, 25f + b, 10f, 14.4f); MsO(0.5f, 31f + b, 8.4f, 12.4f); MsO(2f, 35f + b, 4f, 6f);
            MsLathe(coat, 16, 0, 0.04f);
            m3Bias = 1f;
            MsO(0f, 17f + b, 10.8f, 12.8f); MsO(0f, 19.4f + b, 10.8f, 12.8f); MsLathe(MsLeather, 16);
            m3Bias = 0f;
            MsBlob(-4f, 0f, 31f + b, 8f, 12f, 6f, coat);                         // the stoop of its back
            for (int s = -1; s <= 1; s += 2)
                MsBlob(0f, s * 13f, 31f + b, 5.8f, 5.2f, 5f, dark);
            // the shovel, over its right shoulder
            Vector3 d = V3(-0.5f, 0.2f, 0.84f).normalized, hand = V3(11f, 13f, 22f + b), tip = hand + d * 34f;
            MsArm(V3(1f, 14f, 30f + b), hand, V3(-0.2f, 1f, -0.6f), 21f, 4.4f, 3.8f, 3.2f, coat, coat);
            MsBlob(hand.x, hand.y, hand.z, 3.2f, 3.2f, 3f, skin);
            MsLimb(hand - d * 13f, tip, 1.5f, 1.5f, new Rgba(0.42f, 0.3f, 0.2f), 7);
            Vector3 q = Vector3.Cross(d, V3(1f, 0f, 0f)).normalized, n = Vector3.Cross(d, q);
            msGloss = 0.9f;
            MsBox(tip + d * 6f, d, q, n, V3(6.6f, 5.4f, 0.9f), 0.8f, CultEarth);
            MsSpike(tip + d * 11f, tip + d * 18f, 4.6f, CultEarth, 6);
            msGloss = 0.1f;
            // its left hand a fist, a lantern on the belt
            Vector3 left = V3(6f, -17f, 13f + b);
            MsArm(V3(1f, -14f, 30f + b), left, V3(-0.4f, -1f, 0f), 21f, 4.4f, 3.8f, 3.2f, coat, coat);
            MsBlob(left.x, left.y, left.z, 3.4f, 3.4f, 3.2f, skin);
            m3Bias = 1f;
            MsBox(10.5f, -6f, 13f + b, 2.2f, 2.2f, 3.2f, 0.7f, MsGun);
            MsGlow(12.6f, -6f, 13f + b, 0.7f, 1.5f, 2.2f, col.Mix(Rgba.White, 0.5f));
            m3Bias = 0f;
            // the head: a pale jaw under the hat's brim
            MsPart(V3(6f, 0f, 38f + b), 0.2f);
            MsBlob(0f, 0f, 0f, 6f, 6f, 6.4f, skin);
            m3Bias = 1.5f;
            MsBlob(2f, 0f, 1.6f, 4.8f, 5.4f, 2f, new Rgba(0.15f, 0.08f, 0.1f));   // the dirt across its eyes
            m3Bias = 3f;
            for (int s = -1; s <= 1; s += 2)
                MsGlow(6.6f, s * 2f, 1.5f, 0.7f, 1f, 0.8f, col.Mix(Rgba.White, 0.45f));
            m3Bias = 0f;
            MsO(0f, 3.6f, 13f, 12.4f); MsO(0f, 4.6f, 13f, 12.4f); MsO(-0.5f, 5f, 7.2f, 7.2f); MsO(-0.5f, 10f, 6.4f, 6.4f); MsO(-0.5f, 11.4f, 4f, 4f);
            MsLathe(dark, 16);
            m3Bias = 1f;
            MsO(-0.5f, 5f, 7.6f, 7.6f); MsO(-0.5f, 6.8f, 7.4f, 7.4f); MsLathe(col, 16);  // the band
            m3Bias = 0f;
            MsWhole();
        }

        /// The Shade: a hooded thing of smoke, long claws, puffs of it rising off its back.
        void MsShade(Enemy e, Rgba col, float t)
        {
            if (BmCult(e, t))
                return;
            Rgba robe = col.Mix(MsBoot, 0.68f), deep = col.Mix(MsBoot, 0.86f);
            float b = MsShroud(e, robe, deep, t), w = Mathf.Sin(t * 2.2f + e.Id) * 2f;
            Vector3 r = V3(15f + w, 14f, 22f + b), l = V3(15f - w, -14f, 22f + b);
            MsSleeves(r, l, robe, deep, b);
            MsClaw(r, V3(0.9f, 0.2f, -0.35f).normalized, col.Mix(Rgba.White, 0.3f));
            MsClaw(l, V3(0.9f, -0.2f, -0.35f).normalized, col.Mix(Rgba.White, 0.3f));
            for (int k = 0; k < 5; k++)
            {
                float u = MathX.Fmod(t * 0.5f + k * 0.2f + e.Id * 0.13f, 1f), s = 4f + 5f * u;
                MsGlow(-7f - 14f * u, Mathf.Sin(k * 2.1f + t) * 8f, 30f + b + u * 26f, s, s, s, col.WithAlpha(0.35f * (1f - u)));
            }
            MsHood(robe, deep, col.Mix(Rgba.White, 0.6f), b);
        }

        /// On the floor: the reach of a Scythe Wraith's reap, both ways.
        void MsCultTells(Enemy e, V2 pos, float r, float t)
        {
            if (e.Type != EnemyType.ScytheWraith || e.Phase != 2)
                return;
            for (int s = -1; s <= 1; s += 2)
                Arc(pos, r + Game.ScytheReap, 8f, CultBone.WithAlpha(0.3f), 20, e.Facing + s * MathX.Pi / 2f - 1f, 2f);
        }
    }
}
