using UnityEngine;

namespace Arena
{
    /// The Colossus's faction, the Quarry, as sculpted figures in the 3D view (Docs/Models3D.md; the kit: Sculpt.cs): the crew in dusty
    /// overalls and hard hats, living rock veined with magma, and its two priests. Drawn when their Blender models (QuarryBlender.cs) are off.
    ///   Quarryman  a pickaxe          Slab Bearer  a stone slab before it      Driller  goggles and a jackhammer
    ///   Rubble  a rolling rock        Stomper  a golem, one foot rising        Rock Hurler  a golem with a boulder overhead
    ///   Geomancer  a crystal staff    Cinder Priest  a molten core in its hands
    public partial class ArenaApp
    {
        /// The Quarryman: a broad digger in dusty overalls and a hi-vis vest, a beard, a hard hat with its lamp lit, a pickaxe on
        /// its shoulder that comes down across its front when you're close.
        void MsQuarryman(Enemy e, Rgba col, float t)
        {
            if (BmQuarryman(e, t))  // (made in Blender: QuarryBlender.cs)
                return;
            Rgba cloth = col, dark = col.Mix(MsBoot, 0.45f), skin = new Rgba(0.83f, 0.62f, 0.47f);
            float b = MsLegs(e, 17f, 7f, 4.2f, dark, dark, MsLeather, 8f);
            float near = HiveNearestPlayer(e.Disp), swing = near < e.Radius * 3.2f ? 0.5f + 0.5f * Mathf.Sin(t * 9f) : 0f;
            MsCrew(cloth, b);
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
            MsCrewHead(b, true, false);
        }

        /// A digger's body: overalls in `cloth`, a hi-vis vest with its bright band, the tool belt.
        void MsCrew(Rgba cloth, float b)
        {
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
        }

        /// A digger's head: a beard, a hard hat (its lamp lit), goggles.
        void MsCrewHead(float b, bool lamp, bool goggles)
        {
            Rgba skin = new Rgba(0.83f, 0.62f, 0.47f), beard = new Rgba(0.42f, 0.25f, 0.14f);
            MsPart(V3(2f, 0f, 40f + b), 0f);
            MsBlob(0f, 0f, 0f, 6.4f, 6.4f, 6.4f, skin);
            m3Bias = 1.5f;
            MsBlob(3f, 0f, -3.6f, 4.8f, 5.8f, 4.8f, beard);
            MsBlob(6.6f, 0f, -0.4f, 1.6f, 1.5f, 1.4f, skin.Mix(new Rgba(0.9f, 0.4f, 0.3f), 0.3f));
            if (goggles)
            {
                MsBox(4.8f, 0f, 1.6f, 1.6f, 5.6f, 1.9f, 0.7f, MsBoot);
                m3Bias = 2.2f;
                for (int s = -1; s <= 1; s += 2)
                    MsGlow(6.4f, s * 2.6f, 1.6f, 0.9f, 1.9f, 1.5f, new Rgba(0.62f, 0.9f, 1f));
            }
            else
                for (int s = -1; s <= 1; s += 2)
                    MsBlob(5.9f, s * 2.5f, 1.2f, 0.7f, 0.9f, 0.9f, new Rgba(0.08f, 0.06f, 0.06f));
            m3Bias = 0f;
            msGloss = 0.7f;
            MsO(1f, 2.6f, 10f, 8.8f); MsO(1f, 3.6f, 10f, 8.8f); MsO(0f, 4f, 7.7f, 7.7f); MsO(0f, 7f, 6.9f, 6.9f); MsO(-0.3f, 9.4f, 4.4f, 4.4f); MsO(-0.3f, 10.2f, 1.6f, 1.6f);
            MsLathe(QuarryHat, 16);
            m3Bias = 1.5f;
            MsLimb(V3(5f, 0f, 8f), V3(-5.6f, 0f, 8f), 1.2f, 1.2f, QuarryHat.Mix(QuarryHatDark, 0.4f), 6);  // its ridge
            if (lamp)
            {
                MsBox(7.4f, 0f, 6.4f, 1.6f, 2.4f, 2.2f, 0.6f, MsGun);
                m3Bias = 3f;
                MsGlow(9f, 0f, 6.4f, 0.9f, 1.8f, 1.7f, new Rgba(1f, 0.97f, 0.78f));
            }
            m3Bias = 0f;
            MsWhole();
        }

        /// The Slab Bearer: a digger behind a slab of stone held upright; it flashes before the bash and is held low after. Broken, it's gone.
        void MsSlabBearer(Enemy e, Rgba col, float t)
        {
            if (BmSlabBearer(e, t))  // (made in Blender: QuarryBlender.cs)
                return;
            int crack = Game.RiotCrack(e);
            byte st = Game.RiotState(e);
            bool broken = crack >= Game.RiotCracked, low = st == Game.RiotLow, push = st == Game.RiotLunging;
            Rgba dark = col.Mix(MsBoot, 0.45f), skin = new Rgba(0.83f, 0.62f, 0.47f);
            float b = MsLegs(e, 17f, 7f, 4.2f, dark, dark, MsLeather, 8f);
            MsCrew(col, b);
            float x = push ? 34f : 26.5f, z = low ? 14f : 24f;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 hand = broken ? V3(4f, s * 17f, 15f + b) : V3(x - 5f, s * 13f, z + 3f);
                MsArm(V3(0f, s * 13f, 30f + b), hand, V3(-0.4f, s * 1f, -0.5f), 23f, 4.4f, 3.7f, 3.2f, col, skin);
                MsBlob(hand.x, hand.y, hand.z, 3.4f, 3.4f, 3.2f, MsLeather);
            }
            MsCrewHead(b, false, false);
            if (broken)
                return;
            float flash = st == Game.RiotWinding ? (Mathf.Sin(t * 50f) > 0f ? 0.8f : 0.25f) : 0f;
            Rgba stone = new Rgba(0.6f, 0.51f, 0.42f).Mix(Rgba.White, flash), ink = new Rgba(0.16f, 0.12f, 0.09f);
            MsPart(V3(x, 0f, z), low ? 0.45f : 0f);
            msGloss = 0.1f;
            MsBox(0f, 0f, 0f, 4f, 28f, 17f, 2.6f, stone);
            MsBox(1f, -17f, 13f, 4.2f, 8f, 5.6f, 1.6f, stone.Mix(Rgba.White, 0.1f));   // a chipped upper corner, a strap across
            m3Bias = 3f;
            for (int k = 0; k < crack; k++)
            {
                float y = -15f + 15f * k;
                MsVein(V3(4.2f, y, 13f), V3(4.2f, y + 5f, 3f), 0.8f, ink);
                MsVein(V3(4.2f, y + 5f, 3f), V3(4.2f, y - 1f, -5f), 0.8f, ink);
                MsVein(V3(4.2f, y - 1f, -5f), V3(4.2f, y + 4f, -13f), 0.8f, ink);
            }
            m3Bias = 0f;
            MsWhole();
        }

        /// The Driller: a digger in goggles behind a jackhammer levelled at you, its bit chattering as it winds up and drills.
        void MsDriller(Enemy e, Rgba col, float t)
        {
            if (BmDriller(e, t))  // (made in Blender: QuarryBlender.cs)
                return;
            bool busy = e.Phase == 1 || e.Phase == 2;
            float jit = busy ? Mathf.Sin(t * 70f) * 1f : 0f;
            Rgba dark = col.Mix(MsBoot, 0.45f), skin = new Rgba(0.83f, 0.62f, 0.47f), body = new Rgba(0.93f, 0.62f, 0.16f);
            float b = MsLegs(e, 17f, 7f, 4.2f, dark, dark, MsLeather, 8f);
            MsCrew(col, b);
            float z = 21f + b;
            MsPart(V3(16f + jit * 0.6f, 3f + jit, z), 0.12f);
            msGloss = 0.6f;
            MsLimb(V3(2f, 0f, 0f), V3(22f, 0f, 0f), 5f, 4.4f, body, 10);      // the barrel, its collar, the exhaust
            MsLimb(V3(21f, 0f, 0f), V3(29f, 0f, 0f), 3.4f, 2.6f, MsGun, 10);
            MsBox(9f, 0f, 5f, 5f, 2f, 1.4f, 0.6f, MsGun);
            MsLimb(V3(14f, -4f, 1f), V3(8f, -8f, 5f), 1.5f, 1.7f, MsSteel, 7);
            MsLimb(V3(1f, -8f, 1f), V3(1f, 8f, 1f), 1.5f, 1.5f, MsGun, 7);    // the handles
            msGloss = 1f;
            MsLimb(V3(29f, 0f, 0f), V3(36f, 0f, 0f), 2f, 1.8f, MsSteel, 7);
            MsSpike(V3(36f, 0f, 0f), V3(44f, 0f, 0f), 2.6f, busy ? QuarryVein.Mix(Rgba.White, 0.4f) : MsSteel, 6);
            Vector3 hr = MsAt(V3(1f, 8f, 1f)), hl = MsAt(V3(1f, -8f, 1f));
            MsWhole();
            msGloss = 0.1f;
            MsArm(V3(0f, 13f, 30f + b), hr, V3(-0.6f, 1f, -0.3f), 23f, 4.4f, 3.7f, 3.2f, col, skin);
            MsArm(V3(0f, -13f, 30f + b), hl, V3(-0.6f, -1f, -0.3f), 23f, 4.4f, 3.7f, 3.2f, col, skin);
            MsBlob(hr.x, hr.y, hr.z, 3.2f, 3.2f, 3.2f, MsLeather);
            MsBlob(hl.x, hl.y, hl.z, 3.2f, 3.2f, 3.2f, MsLeather);
            MsCrewHead(b, false, true);
        }

        /// A rock: a rough many-faced lump, its corners pushed in and out from `seed`.
        void MsRock(Vector3 c, float rx, float ry, float rz, int seed, Rgba col, int full = 8)
        {
            int n = Mathf.Clamp(MsN(full), 6, 10);
            const int rings = 5;
            for (int k = 0; k < rings; k++)
            {
                float v = -Mathf.PI / 2f + Mathf.PI * k / (rings - 1), cv = Mathf.Cos(v), sv = Mathf.Sin(v);
                bool pole = k == 0 || k == rings - 1;
                for (int j = 0; j < n; j++)
                {
                    float a = MathX.Tau * (j + 0.5f * (k & 1)) / n, g = pole ? 0.9f : 0.84f + 0.3f * OrbHash(seed * 13 + j * 7 + k * 31);
                    Vector3 d = pole ? V3(0f, 0f, sv) : V3(Mathf.Cos(a) * cv, Mathf.Sin(a) * cv, sv);
                    msP[k * n + j] = MsW(c + V3(d.x * rx * g, d.y * ry * g, d.z * rz * g));
                    msN[k * n + j] = MsDir(V3(d.x / rx, d.y / ry, d.z / rz).normalized);
                }
            }
            MsSkin(rings, n, col, c, true, true);
        }

        static readonly Rgba MsStone = new Rgba(0.29f, 0.24f, 0.2f);

        /// Rubble: a chunk of the quarry that rolls at you, magma in its cracks, two gold eyes that never leave you.
        void MsRubble(Enemy e, Rgba col, float t)
        {
            if (BmRubble(e, t))  // (made in Blender: QuarryBlender.cs)
                return;
            float roll = (e.Disp.X + e.Disp.Y * 0.7f) / e.Radius, hop = Mathf.Abs(Mathf.Sin(roll * 1.5f)) * 1.5f;
            msGloss = 0.05f;
            MsPart(V3(0f, 0f, 19f + hop), roll);
            MsRock(Vector3.zero, 21f, 21f, 20f, e.Id % 4 + 1, col.Mix(MsStone, 0.3f), 9);
            for (int k = 0; k < 3; k++)                                       // smaller lumps stuck to it
            {
                float a = k * 2.1f + 0.5f;
                MsRock(V3(Mathf.Cos(a) * 17f, (k - 1) * 7f, Mathf.Sin(a) * 16f), 6.5f, 6.5f, 6f, k + 5, col.Mix(MsStone, 0.15f), 6);
            }
            m3Bias = 2f;
            for (int k = 0; k < 4; k++)                                       // the cracks, all round it
            {
                float a = k * 1.571f;
                Vector3 d = V3(Mathf.Cos(a), 0f, Mathf.Sin(a)), q = V3(-Mathf.Sin(a), 0f, Mathf.Cos(a));
                MsVein(d * 20.4f + V3(0f, -7f, 0f), d * 20.6f + V3(0f, 0f, 0f) + q * 4f, 1f, QuarryVein);
                MsVein(d * 20.6f + q * 4f, d * 19.6f + V3(0f, 8f, 0f) - q * 2f, 1f, QuarryVein);
            }
            m3Bias = 6f;
            MsWhole();
            for (int s = -1; s <= 1; s += 2)
            {
                MsBlob(17.5f, s * 6.5f, 25f + hop, 3f, 3.8f, 3.2f, MsStone.Mix(MsBoot, 0.5f));
                m3Bias = 8f; MsGlow(20f, s * 6.5f, 25f + hop, 1.4f, 2.4f, 1.8f, QuarryGold); m3Bias = 6f;
            }
            m3Bias = 0f;
        }

        /// A golem of quarry stone: boulders for a body, slabs on its shoulders, an ember slit for eyes. `lift`: its left foot rising (0-1), the
        /// magma in it hotter. Its fists go where they're told.
        void MsGolem(Enemy e, Rgba col, Vector3 right, Vector3 left, float lift, float t, Rgba light = default(Rgba))
        {
            MsWalk(e, out float swing, out float amt, out V2 mv);
            MsGolemBody(swing, amt, mv, col, right, left, lift, light);
        }

        void MsGolemBody(float swing, float amt, V2 mv, Rgba col, Vector3 right, Vector3 left, float lift, Rgba light)
        {
            Rgba stone = col.Mix(MsStone, 0.25f), deep = col.Mix(MsStone, 0.65f), pale = col.Mix(Rgba.White, 0.08f), vein = light.A > 0f ? light : QuarryVein.Mix(new Rgba(1f, 0.9f, 0.6f), lift).WithAlpha(1f);  // (`light`: a minion golem's own glow)
            float b = Mathf.Abs(swing) * amt * 1.5f + lift * 3f;
            msGloss = 0.05f;
            msFlat = true;
            for (int s = -1; s <= 1; s += 2)
            {
                float k = swing * s * 7f * amt, up = s < 0 ? lift : 0f;
                Vector3 foot = V3(mv.X * k + up * 9f, s * 10.5f + mv.Y * k, 5f + Mathf.Max(0f, k) * 0.4f + up * 13f);
                MsLimb(V3(0f, s * 8.5f, 19f + b), foot + V3(0f, 0f, 3f), 5f, 5.6f, deep, 6);
                MsRock(foot + V3(1.5f, 0f, 0f), 8f * (1f + up * 0.25f), 7f * (1f + up * 0.25f), 5.6f, s + 9, stone);
            }
            MsRock(V3(-1f, 0f, 20f + b), 9f, 11.5f, 6f, 11, deep);
            MsPart(V3(0f, 0f, 30f + b), 0.15f);
            MsRock(Vector3.zero, 13f, 17f, 12.5f, 7, stone, 9);
            m3Bias = 3f;
            MsVein(V3(12.6f, -7f, 4f), V3(13.4f, -1f, -2f), 0.9f + lift * 0.6f, vein);
            MsVein(V3(13.4f, -1f, -2f), V3(12f, 6f, 2f), 0.9f + lift * 0.6f, vein);
            MsVein(V3(13.4f, -1f, -2f), V3(11.4f, 1f, -8f), 0.9f + lift * 0.6f, vein);
            m3Bias = 0f;
            for (int s = -1; s <= 1; s += 2)
            {
                MsPart(V3(-1f, s * 17f, 38f + b), 0.1f, 0f, s * 0.3f);
                MsBox(0f, 0f, 0f, 8.6f, 6.6f, 4.6f, 1.8f, pale);              // the shoulder slabs
                MsRock(V3(-3f, 0f, 5f), 5f, 4.4f, 3.4f, s + 21, deep, 6);
            }
            MsWhole();
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 h = s > 0 ? right : left;
                h.z += b;
                MsArm(V3(0f, s * 18f, 35f + b), h, V3(-0.6f, s * 1f, 0f), 27f, 5f, 5.6f, 6f, deep, stone);
                MsRock(h, 7f, 6.6f, 6.4f, s + 31, stone);
            }
            MsPart(V3(10f, 0f, 43f + b), 0.15f);
            MsRock(Vector3.zero, 7.4f, 7.6f, 6.6f, 17, stone);
            m3Bias = 1.6f;
            MsBox(4.4f, 0f, 3.2f, 3.4f, 7f, 1.6f, 0.8f, deep);                // the brow over the slit
            m3Bias = 3f;
            MsGlow(7f, 0f, 0.6f, 0.9f, 4.4f, 1.1f, (light.A > 0f ? light : new Rgba(1f, 0.7f, 0.28f)).Mix(Rgba.White, lift * 0.4f));
            m3Bias = 0f;
            msFlat = false;
            MsWhole();
        }

        void MsStomper(Enemy e, Rgba col, float t)
        {
            if (BmStomper(e, t))  // (made in Blender: QuarryBlender.cs)
                return;
            MsWalk(e, out float swing, out float amt, out V2 mv);
            float lift = Game.StomperLift(e), k = swing * amt * 6f;
            MsGolem(e, col, V3(7f - k + lift * 4f, 23f + lift * 3f, 15f + lift * 14f), V3(7f + k - lift * 6f, -23f - lift * 3f, 15f + lift * 14f), lift, t);
        }

        void MsRockHurler(Enemy e, Rgba col, float t)
        {
            if (BmRockHurler(e, t))  // (made in Blender: QuarryBlender.cs)
                return;
            float back = 0f;
            bool hold = true;
            if (GasLobOf(e, out float age, out float throwAt, out float flight))
            {
                back = age < throwAt ? Mathf.Clamp01(age / Mathf.Max(0.01f, throwAt)) : 0f;
                hold = age < throwAt || (age - throwAt) / Mathf.Max(0.01f, flight) > 0.55f;  // a new boulder once the last has landed
            }
            Vector3 hand = hold ? Vector3.Lerp(V3(7f, -21f, 42f), V3(-13f, -17f, 50f), back) : V3(24f, -12f, 24f);
            MsGolem(e, col, V3(8f, 22f, 16f), hand, 0f, t);
            if (!hold)
                return;
            msGloss = 0.05f;
            MsPart(hand + V3(0f, 0f, 14f), back * 0.5f * t);
            MsRock(Vector3.zero, 13f, 13f, 12f, 5, new Rgba(0.6f, 0.52f, 0.43f), 9);
            MsWhole();
        }

        /// The Geomancer: a hooded robe, crystals grown from its shoulders, a crystal staff that lights up as it charges.
        void MsGeomancer(Enemy e, Rgba col, float t)
        {
            if (BmGeomancer(e, t))  // (made in Blender: QuarryBlender.cs)
                return;
            float glow = e.Winding ? 0.6f + 0.4f * Mathf.Sin(t * 18f) : 0f;
            Rgba robe = col.Mix(MsBoot, 0.3f), deep = col.Mix(MsBoot, 0.65f), amber = new Rgba(0.83f, 0.6f, 0.29f).Mix(new Rgba(1f, 0.93f, 0.7f), glow);
            float b = MsRobe(e, robe, deep, amber, t), lean = e.Winding ? 0.5f : 0.12f;
            msGloss = 0.9f;
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 3; k++)
                    MsSpike(V3(-1f - k * 2f, s * (7f + k * 2.4f), 32f + b), V3(-3f - k * 3f, s * (10f + k * 5f), 46f + b - k * 4f), 2.4f - k * 0.3f, amber, 5);
            Vector3 hand = e.Winding ? V3(16f, 9f, 30f + b) : V3(12f, 12f, 27f + b);
            MsPart(hand, lean);
            msGloss = 0.2f;
            MsLimb(V3(0f, 0f, -25f), V3(0f, 0f, 21f), 1.4f, 1.6f, QuarryHaft, 7);
            for (int k = 0; k < 3; k++)                                       // the claw that holds the crystal
            {
                Vector3 o = V3(Mathf.Cos(k * 2.09f), Mathf.Sin(k * 2.09f), 0f);
                MsArm(V3(0f, 0f, 19f), V3(o.x * 2f, o.y * 2f, 30f), o, 14f, 1f, 0.9f, 0.4f, QuarryHaft, QuarryHaft);
            }
            msGloss = 1f;
            MsGem(V3(0f, 0f, 27f), 3.6f, 6.4f, amber, glow);
            MsWhole();
            MsSleeves(hand, e.Winding ? V3(17f, -11f, 33f + b) : V3(10f, -8f, 24f + b), robe, new Rgba(0.6f, 0.45f, 0.35f), b);
            MsHood(robe, amber, amber.Mix(Rgba.White, 0.4f), b);
        }

        /// A gem standing on its point: six sides, a halo round it as it lights up.
        void MsGem(Vector3 c, float r, float h, Rgba col, float glow)
        {
            MsO(c.x, c.z - h, 0.2f, 0.2f); MsO(c.x, c.z - h * 0.2f, r, r); MsO(c.x, c.z + h * 0.35f, r * 0.9f, r * 0.9f); MsO(c.x, c.z + h, 0.2f, 0.2f);
            MsLathe(col, 0, 6, 0f, 0f, 0f, glow < 0.3f);
            if (glow > 0f)
                MsGlow(c.x, c.y, c.z, r * (1.6f + glow), r * (1.6f + glow), h * 1.5f, col.WithAlpha(0.3f * glow));
        }

        /// The Cinder Priest: a charred robe with a burning hem, a molten core between its hands that swells as it charges.
        void MsCinderPriest(Enemy e, Rgba col, float t)
        {
            if (BmCinderPriest(e, t))  // (made in Blender: QuarryBlender.cs)
                return;
            float ch = e.Winding ? 0.5f + 0.5f * Mathf.Sin(t * 14f) : 0f, flick = 0.5f + 0.5f * Mathf.Sin(t * 7f + e.Id);
            Rgba robe = col.Mix(new Rgba(0.1f, 0.08f, 0.08f), 0.4f), deep = col.Mix(new Rgba(0.08f, 0.06f, 0.06f), 0.7f), ember = QuarryVein.Mix(new Rgba(1f, 0.8f, 0.4f), 0.35f * flick);
            float b = MsRobe(e, robe, deep, ember, t), cr = 4.4f + 4f * ch;
            m3Bias = 2f;
            for (int k = -1; k <= 1; k++)                                     // cracks of ember up the cloth
                MsVein(V3(11f - Mathf.Abs(k) * 2f, k * 5.6f, 4f), V3(8.6f - Mathf.Abs(k) * 1f, k * 4f, 13f + b), 0.6f, ember);
            m3Bias = 0f;
            for (int k = -1; k <= 1; k++)                                     // coals smoking on its shoulders
                MsSpike(V3(-4f, k * 6f, 35f + b), V3(-8f, k * 8f, 43f + b + flick * 2f), 2.4f, k == 0 ? ember : deep, 5);
            Vector3 core = V3(19f, 0f, 27f + b);
            MsSleeves(core + V3(-2f, cr + 2f, -1.5f), core + V3(-2f, -cr - 2f, -1.5f), robe, new Rgba(0.24f, 0.18f, 0.15f), b);
            MsGlow(core.x, core.y, core.z, cr * 1.9f, cr * 1.9f, cr * 1.9f, new Rgba(1f, 0.45f, 0.15f, 0.2f + 0.2f * ch));
            MsGlow(core.x, core.y, core.z, cr, cr, cr, ch > 0.85f ? new Rgba(1f, 0.95f, 0.8f) : new Rgba(1f, 0.6f, 0.29f));
            MsHood(robe, ember, new Rgba(1f, 0.75f, 0.35f), b);
        }

        /// On the floor: the Quarryman's lamp beam ahead of it, the light that circles a Geomancer as it charges.
        void MsQuarryTells(Enemy e, V2 pos, float r, float t)
        {
            V2.Axes(e.Facing, out V2 f, out V2 s);
            if (e.Type == EnemyType.Quarryman)
            {
                SetColor(new Rgba(1f, 0.94f, 0.67f, 0.09f));
                Tri(pos + f * r * 0.8f, pos + f * r * 7f - s * r * 2.2f, pos + f * r * 7f + s * r * 2.2f);
            }
            else if (e.Winding)
                Arc(pos, r + 9f, 1.4f, new Rgba(1f, 0.75f, 0.35f, 0.6f * (0.6f + 0.4f * Mathf.Sin(t * 18f))), 24, t * 2f, MathX.Pi * 1.6f);
        }
    }
}
