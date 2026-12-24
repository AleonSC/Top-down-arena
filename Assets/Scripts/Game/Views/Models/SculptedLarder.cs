using UnityEngine;

namespace Arena
{
    /// The Devourer's faction, the Larder, as sculpted figures in the 3D view (Docs/Models3D.md; the kit: Sculpt.cs): eyeless brood that
    /// are mostly mouth, and butchers in stained aprons and bone masks. They wind up and strike as in LarderLook.cs.
    ///   Gnawling  a mouth on four stubs    Gulper  a great one, cheeks swelling      Bile Spitter  a bile sac on its back
    ///   Gutworm  a mouth on a long body    Butcher  a cleaver                       Carcass Bearer  a side of meat before it
    ///   Hook Thrower  a hook on a chain    Maw Priest  a collar of teeth, a maw in its robe
    /// Drawn when their Blender models (LarderBlender.cs, `BmLarder`) are off.
    public partial class ArenaApp
    {
        static Vector3 MsRound(float a, float r, float z) => new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);

        /// A brood's head at `c`: two fleshy lips hinged at the back, parted `open` (0-1), bone teeth all round both, dark between;
        /// `cheeks` puffs its sides (0 none).
        void MsMouth(Vector3 c, float R, float open, Rgba col, float cheeks, int teeth = 4)
        {
            Rgba raw = col.Mix(LarderBlood, 0.45f), pale = col.Mix(Rgba.White, 0.35f);
            Vector3 hinge = c - V3(0.55f * R, 0f, 0f);
            float up = 0.1f + open * 0.5f, down = 0.08f + open * 0.42f;
            msGloss = 0.5f;
            MsBlob(c.x - 0.1f * R, c.y, c.z, 0.8f * R, 0.82f * R, 0.5f * R, LarderMaw);
            MsPart(hinge, down);                                              // the lower lip
            MsBlob(0.55f * R, 0f, -0.34f * R, 0.98f * R, 0.94f * R, 0.44f * R, raw);
            MsBlob(0.8f * R, 0f, -0.02f * R, 0.55f * R, 0.4f * R, 0.12f * R, LarderBlood);  // the tongue
            for (int k = -teeth; k <= teeth; k++)
            {
                float a = k * 1.3f / teeth;
                Vector3 at = V3(0.55f * R + Mathf.Cos(a) * 0.88f * R, Mathf.Sin(a) * 0.86f * R, -0.14f * R);
                MsSpike(at, at + V3(0.05f * R, 0f, 0.3f * R), 0.085f * R, LarderBone, 5);
            }
            MsPart(hinge, -up);                                               // the upper lip and the back of its head
            MsBlob(0.5f * R, 0f, 0.36f * R, 1.02f * R, R, 0.6f * R, col);
            for (int k = -teeth; k <= teeth; k++)
            {
                float a = (k + 0.5f) * 1.3f / teeth;
                if (k == teeth)
                    break;
                Vector3 at = V3(0.5f * R + Mathf.Cos(a) * 0.94f * R, Mathf.Sin(a) * 0.92f * R, 0.12f * R);
                MsSpike(at, at + V3(0.05f * R, 0f, -0.34f * R), 0.095f * R, LarderBone, 5);
            }
            m3Bias = 1f;
            MsBlob(0.25f * R, 0.42f * R, 0.8f * R, 0.17f * R, 0.17f * R, 0.13f * R, pale);   // pustules
            MsBlob(0.55f * R, -0.3f * R, 0.87f * R, 0.12f * R, 0.12f * R, 0.1f * R, pale);
            MsBlob(-0.05f * R, -0.5f * R, 0.66f * R, 0.2f * R, 0.2f * R, 0.16f * R, pale);
            m3Bias = 0f;
            MsWhole();
            if (cheeks > 0.02f)
                for (int s = -1; s <= 1; s += 2)
                    MsBlob(c.x + 0.1f * R, c.y + s * 0.72f * R, c.z, 0.62f * R, (0.3f + 0.35f * cheeks) * R, (0.42f + 0.25f * cheeks) * R, pale);
        }

        /// Four stubby feet under a brood body, scurrying: `x`, `y` how far out they stand.
        void MsStubs(Enemy e, float x, float y, float hip, float thick, Rgba col)
        {
            MsWalk(e, out float swing, out float amt, out V2 mv);
            for (int f = -1; f <= 1; f += 2)
                for (int s = -1; s <= 1; s += 2)
                {
                    float k = swing * s * f * 5f * amt;
                    Vector3 foot = V3(f * x + mv.X * k, s * y + mv.Y * k, 3f + Mathf.Max(0f, k) * 0.5f);
                    MsLimb(V3(f * x * 0.7f, s * y * 0.7f, hip), foot, thick, thick * 0.85f, col, 7);
                    MsBlob(foot.x + 1.5f, foot.y, foot.z - 0.6f, thick * 1.35f, thick * 1.1f, thick * 0.6f, col.Mix(MsBoot, 0.3f));
                }
        }

        /// The Gnawling: a mouth that runs at you, chomping; fed, a third bigger and darker.
        void MsGnawling(Enemy e, Rgba col, float t)
        {
            if (BmLarder(e, t))
                return;
            bool fed = e.LarderStage == Game.GnawFed;
            Rgba c = fed ? col.Mix(LarderBlood, 0.3f) : col;
            float R = fed ? 23f : 17.5f;
            MsStubs(e, 9f, 10.5f, 13f, 3.4f, c.Mix(LarderBlood, 0.4f));
            if (fed)
                MsBlob(-6f, 0f, 16f, 17f, 19f, 13f, c);                       // its full belly
            MsMouth(V3(2f, 0f, 11f + R * 0.6f), R, 0.5f + 0.5f * Mathf.Sin(t * (fed ? 12f : 16f) + e.Id), c, 0f);
        }

        /// The Gulper: a great squat one; its cheeks swell as it winds up, then it gapes and breathes in.
        void MsGulper(Enemy e, Rgba col, float t)
        {
            if (BmLarder(e, t))
                return;
            float wind = Game.LarderWind(e);
            bool breathing = e.LarderStage == Game.LarderActing;
            Rgba deep = col.Mix(LarderBlood, 0.4f);
            MsStubs(e, 11f, 15f, 12f, 4.8f, deep);
            msGloss = 0.4f;
            MsBlob(-7f, 0f, 17f, 17f, 19f + wind * 3f, 14f + wind * 2f, deep);  // the belly behind
            for (int k = 0; k < 3; k++)                                        // folds of fat down its back
                MsBlob(-14f - k * 2.4f, 0f, 24f - k * 6f, 6f, 12f + k * 2f, 4f, col);
            MsMouth(V3(3f, 0f, 24f), 21f, breathing ? 1f + 0.08f * Mathf.Sin(t * 30f) : 0.14f * (1f - wind), col, breathing ? 0f : wind, 5);
        }

        /// The Bile Spitter: a brood with a sac of green bile on its back that swells as it winds up and empties as it throws.
        void MsBileSpitter(Enemy e, Rgba col, float t)
        {
            if (BmLarder(e, t))
                return;
            float swell = 0f;
            if (GasLobOf(e, out float age, out float throwAt, out float flight))
                swell = age < throwAt ? Mathf.Clamp01(age / Mathf.Max(0.01f, throwAt)) : Mathf.Clamp01(1f - (age - throwAt) / 0.25f);
            Rgba deep = col.Mix(LarderBlood, 0.4f), bile = Game.BileColor.Mix(new Rgba(0.36f, 0.5f, 0.11f), 0.35f), hot = new Rgba(0.91f, 1f, 0.6f);
            MsStubs(e, 9f, 12f, 13f, 4f, deep);
            MsBlob(-4f, 0f, 18f, 14f, 15f, 12f, deep);
            float R = 13f * (1f + 0.3f * swell) + Mathf.Sin(t * 3f + e.Id) * 0.4f;
            msGloss = 1f;
            Vector3 sac = V3(-13f, 0f, 27f + R * 0.55f);
            MsBlob(sac.x, sac.y, sac.z, R, R * 1.05f, R, bile);
            m3Bias = 2f;
            for (int k = 0; k < 4; k++)                                        // bubbles in it
            {
                float a = k * 1.7f + 0.4f;
                MsGlow(sac.x + Mathf.Cos(a) * R * 0.72f, sac.y + Mathf.Sin(a) * R * 0.72f, sac.z + R * (0.62f - 0.1f * k), R * 0.17f, R * 0.17f, R * 0.17f, hot);
            }
            m3Bias = 1f;
            for (int s = -1; s <= 1; s += 2)                                   // the flesh that holds it
                MsArm(V3(-4f, s * 9f, 24f), V3(-16f, s * R * 0.95f, sac.z - 1f), V3(0f, s, 0.3f), 19f, 3f, 2.2f, 1f, deep, deep);
            m3Bias = 0f;
            MsMouth(V3(6f, 0f, 23f), 15.5f, 0.15f + 0.7f * swell, col, swell * 0.6f);
        }

        /// The Gutworm: a mouth on a long ringed body that trails behind it, wriggling.
        void MsGutworm(Enemy e, Rgba col, float t)
        {
            if (BmLarder(e, t))
                return;
            Rgba deep = col.Mix(new Rgba(0.35f, 0.12f, 0.17f), 0.3f), band = col.Mix(LarderBlood, 0.5f);
            msGloss = 0.45f;
            Vector3 last = V3(-4f, 0f, 21f);
            for (int k = 1; k <= 6; k++)
            {
                float R = 14.5f - k * 1.75f;
                Vector3 at = V3(-4f - k * 10.2f, Mathf.Sin(t * 9f - k * 0.75f + e.Id) * (2f + k), Mathf.Max(R, 19f - k * 3f));
                MsBlob(at.x, at.y, at.z, R * 0.95f, R, R, k % 2 == 0 ? col : deep);
                Vector3 m = (at + last) * 0.5f;
                MsBlob(m.x, m.y, m.z, 2.2f, R * 1.06f, R * 1.04f, band);        // the rings between
                last = at;
            }
            MsSpike(last, last + V3(-9f, 0f, -1f), 3f, LarderBone, 6);          // its sting
            MsMouth(V3(3f, 0f, 21f + Mathf.Sin(t * 5f + e.Id) * 1f), 17f, 0.4f + 0.4f * Mathf.Sin(t * 10f + e.Id), col, 0f);
        }

        /// A butcher's body: a dark robe, a stained apron down its front, a hood over a bone mask; how far it bobs with the step.
        float MsLarderRobe(Enemy e, Rgba col, float t)
        {
            float b = MsRobe(e, col, LarderHood, LarderBlood.Mix(col, 0.3f), t, false);
            for (int k = 0; k < 6; k++)                                        // the apron
            {
                float z = 32f - k * 5.6f, x = k < 2 ? 9.6f : 8.4f + (k - 1) * 1.2f, w = 5f + k * 0.8f;
                MsE(V3(x, -w, z + b), V3(x, w, z + b));
            }
            MsSheet(LarderApron, 2f);
            m3Bias = 3.6f;
            MsGlow(11.4f, 2.6f, 13f + b, 1f, 3.2f, 4f, LarderBlood);
            MsGlow(12.8f, -2.6f, 7f + b, 1f, 2.2f, 2.4f, LarderBlood);
            MsGlow(10f, -1.8f, 21f + b, 0.8f, 1.6f, 2.6f, LarderBlood);
            m3Bias = 0f;
            return b;
        }

        /// The hood and the bone mask in it, two holes for eyes and a stitched grin.
        void MsBoneMask(Rgba hood, float b)
        {
            MsHood(hood, hood.Mix(Rgba.White, 0.12f), LarderMaw, b);
            MsPart(V3(1f, 0f, 41f + b), 0.12f);
            msGloss = 0.5f;
            m3Bias = 3.4f;
            MsBlob(6.6f, 0f, -1f, 3f, 4.4f, 5.6f, LarderBone);
            m3Bias = 4.2f;
            for (int s = -1; s <= 1; s += 2)
                MsGlow(9.2f, s * 1.8f, 0.6f, 0.8f, 1.2f, 1.5f, LarderMaw);
            MsGlow(9.1f, 0f, -3.4f, 0.7f, 2.2f, 0.5f, LarderMaw);
            m3Bias = 0f;
            MsWhole();
        }

        /// The Butcher: its cleaver out in its right hand, raised back over the wind-up, swept across the front in the chop.
        void MsButcher(Enemy e, Rgba col, float t)
        {
            if (BmLarder(e, t))
                return;
            float wind = Game.LarderWind(e), chop = e.LarderStage == Game.LarderActing ? 1f - Mathf.Clamp01(e.LarderT / Game.ChopFlash) : -1f;
            float b = MsLarderRobe(e, col, t);
            float a = chop >= 0f ? 1.4f - chop * 2.8f : 0.75f + wind * 0.9f, rise = chop >= 0f ? 0f : 0.35f + wind * 0.75f;
            Vector3 hand = MsRound(a, 17f, 25f + b + (chop >= 0f ? 0f : wind * 13f)), d = V3(Mathf.Cos(a) * Mathf.Cos(rise), Mathf.Sin(a) * Mathf.Cos(rise), Mathf.Sin(rise));
            Vector3 q = V3(-Mathf.Sin(a), Mathf.Cos(a), 0f), up = Vector3.Cross(d, q);
            Vector3 edge = chop >= 0f ? -q : -up, flat = chop >= 0f ? up : q;   // (chopping, the edge leads)
            MsSleeves(hand, V3(14f, -8f, 21f + b), col, new Rgba(0.75f, 0.55f, 0.48f), b);
            MsLimb(hand - d * 4f, hand + d * 8f, 1.6f, 1.6f, MsLeather, 7);
            msGloss = 1f;
            Vector3 mid = hand + d * 17f + edge * 3.4f;
            MsBox(mid, d, edge, flat, V3(10f, 7.4f, 0.9f), 0.5f, LarderSteel);
            m3Bias = 1f;
            MsBox(mid + edge * 6.6f, d, edge, flat, V3(10.2f, 1.6f, 0.5f), 0.3f, Rgba.White);        // the ground edge
            MsBox(mid + d * 6f + edge * 2f, d, edge, flat, V3(3f, 3.6f, 1.2f), 0.4f, LarderBlood);
            m3Bias = 0f;
            MsBoneMask(LarderHood, b);
        }

        /// The Carcass Bearer: a side of meat held before it on its ribs, tearing as it wears; it flashes before the bash and is held low
        /// after. Broken, it's gone.
        void MsCarcassBearer(Enemy e, Rgba col, float t)
        {
            if (BmLarder(e, t))
                return;
            int crack = Game.RiotCrack(e);
            byte st = Game.RiotState(e);
            bool broken = crack >= Game.RiotCracked, low = st == Game.RiotLow, push = st == Game.RiotLunging;
            float b = MsLarderRobe(e, col, t), x = push ? 34f : 26f, z = low ? 14f : 23f;
            MsSleeves(broken ? V3(9f, 12f, 17f + b) : V3(x - 5f, 12f, z + 3f), broken ? V3(9f, -12f, 17f + b) : V3(x - 5f, -12f, z + 3f), col, new Rgba(0.75f, 0.55f, 0.48f), b);
            MsBoneMask(LarderHood, b);
            if (broken)
                return;
            float flash = st == Game.RiotWinding ? (Mathf.Sin(t * 50f) > 0f ? 0.8f : 0.25f) : 0f;
            Rgba meat = new Rgba(0.78f, 0.28f, 0.34f).Mix(Rgba.White, flash), fat = new Rgba(1f, 0.9f, 0.84f), bone = LarderBone;
            MsPart(V3(x, 0f, z), low ? 0.45f : 0f);
            msGloss = 0.7f;
            MsBlob(0f, 6f, 1f, 5.4f, 20f, 15.5f, meat);                         // the haunch and the flank
            MsBlob(0f, -13f, -1f, 4.8f, 16f, 12.5f, meat);
            MsLimb(V3(0f, 22f, 2f), V3(0f, 34f, 5f), 3f, 2.4f, bone, 8);        // the leg bone, its knuckle
            MsBlob(0f, 35f, 6.6f, 3f, 2.8f, 2.8f, bone);
            MsBlob(0f, 35.4f, 2.8f, 2.8f, 2.6f, 2.6f, bone);
            MsLimb(V3(0f, -27f, -2f), V3(0f, -32f, -3f), 2.6f, 2.8f, bone, 8);
            m3Bias = 3f;
            for (int k = 0; k < 5; k++)                                         // ribs across it
            {
                float y = -21f + k * 6.4f, h = 9f - Mathf.Abs(k - 2) * 1.4f;
                MsArm(V3(3f, y, h), V3(3.4f, y + 2f, -h), V3(1f, 0f, 0f), h * 2.2f, 1.2f, 1.3f, 0.8f, bone, bone);
            }
            MsVein(V3(5f, 11f, 9f), V3(5f, 17f, -2f), 0.9f, fat);
            MsVein(V3(4.6f, 17f, 9f), V3(3.8f, 21f, 1f), 0.9f, fat);
            m3Bias = 4f;
            for (int k = 0; k < crack; k++)                                     // the tears
                MsVein(V3(5.4f, 15f - 14f * k, 12f), V3(5.4f, 9f - 14f * k, -9f), 1.3f, LarderMaw);
            m3Bias = 0f;
            MsWhole();
        }

        /// The Hook Thrower: a meat hook swung round on a chain while it waits; its hands empty while the hook is out.
        void MsHookThrower(Enemy e, Rgba col, float t)
        {
            if (BmLarder(e, t))
                return;
            var body = e.Phase == 4 ? col.Mix(Rgba.White, 0.3f + 0.25f * Mathf.Sin(t * 16f)) : col;  // open after a miss
            float b = MsLarderRobe(e, body, t);
            bool swinging = e.Phase == 0;
            Vector3 hand = swinging ? V3(8f, 15f, 40f + b) : V3(17f, 7f, 28f + b);
            MsSleeves(hand, V3(13f, -9f, 22f + b), body, new Rgba(0.75f, 0.55f, 0.48f), b);
            for (int k = 0; k < 4; k++)                                         // the spare chain over its shoulder
            {
                float a = -0.9f + k * 0.62f;
                MsBlob(V3(7.4f - Mathf.Abs(k - 1.5f), a * 9f, 33f - k * 4f + b), Vector3.right, Vector3.up, Vector3.forward, 2f, 1.9f, 2.6f, MsSteel);
            }
            if (swinging)
            {
                float a = t * (5f + (e.PhaseT < 1f ? 6f : 0f)) + e.Id;
                Vector3 d = MsRound(a, 1f, 0f), q = MsRound(a + MathX.Pi / 2f, 1f, 0f), end = hand + d * 27f + V3(0f, 0f, 3f);
                msGloss = 1f;
                for (int k = 1; k < 7; k++)                                     // its links
                {
                    Vector3 p = Vector3.Lerp(hand, end, k / 7f);
                    MsBlob(p, d, q, Vector3.forward, 2.1f, k % 2 == 0 ? 1.4f : 0.7f, k % 2 == 0 ? 0.7f : 1.4f, MsSteel);
                }
                MsMeatHook(end, d, q);
            }
            MsBoneMask(LarderHood, b);
        }

        /// A steel hook at `p`, its shank along `d`, curling back round to `q`.
        void MsMeatHook(Vector3 p, Vector3 d, Vector3 q)
        {
            msGloss = 1f;
            Vector3 c = p + d * 7f + q * 5f, last = p;
            for (int k = 0; k <= 5; k++)
            {
                float a = -1.57f + k * 0.78f;
                Vector3 at = c + d * (Mathf.Cos(a) * 5f) + q * (Mathf.Sin(a) * 5f);
                if (k < 5)
                    MsLimb(last, at, 1.7f, 1.6f, LarderSteel, 6);
                else
                    MsSpike(last, at - d * 3f, 1.6f, LarderSteel, 6);
                last = at;
            }
        }

        /// The Maw Priest: a dark red robe parted by a standing maw, a collar of teeth, its hands lifted as it charges.
        void MsMawPriest(Enemy e, Rgba col, float t)
        {
            if (BmLarder(e, t))
                return;
            float ch = e.Winding ? 0.5f + 0.5f * Mathf.Sin(t * 14f) : 0f, gape = 0.35f + 0.65f * ch;
            Rgba flesh = new Rgba(0.86f, 0.4f, 0.46f), hot = new Rgba(1f, 0.35f, 0.42f);
            float b = MsRobe(e, col, col.Mix(MsBoot, 0.45f), flesh, t, false);
            m3Bias = 2f;
            MsBlob(9f, 0f, 16f + b, 3.4f, 4f + gape * 2.6f, 11.5f, flesh);       // the maw's lips
            m3Bias = 3f;
            MsGlow(10.6f, 0f, 16f + b, 2.4f, 2f + gape * 2.4f, 9.4f, LarderMaw.Mix(hot, ch * 0.6f));
            m3Bias = 4f;
            for (int k = 0; k < 5; k++)
                for (int s = -1; s <= 1; s += 2)
                {
                    float v = (k - 2) / 2.6f, w = (2.4f + gape * 2.6f) * Mathf.Sqrt(1f - v * v);
                    MsSpike(V3(12.2f, s * (w + 0.8f), 16f + v * 9.4f + b), V3(13.4f, s * w * 0.25f, 16f + v * 8.6f + b), 1f, LarderBone, 5);
                }
            m3Bias = 0f;
            for (int k = 0; k < 9; k++)                                         // the collar
            {
                float a = 0.55f + k * (MathX.Tau - 1.1f) / 8f;
                MsSpike(MsRound(a, 7f, 33f + b), MsRound(a, 15f, 43f + b), 1.9f, LarderBone, 5);
            }
            MsSleeves(e.Winding ? V3(15f, 15f, 38f + b) : V3(12f, 12f, 25f + b), e.Winding ? V3(15f, -15f, 38f + b) : V3(12f, -12f, 25f + b), col, LarderBone, b);
            MsBoneMask(col.Mix(MsBoot, 0.3f), b);
        }
    }
}
