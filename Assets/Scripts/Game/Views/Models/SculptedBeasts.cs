using UnityEngine;

namespace Arena
{
    /// The three great beasts among the bosses as sculpted figures in the 3D view (Docs/Models3D.md; the kit: Sculpt.cs), posed for every move
    /// from the same state as their top-down looks:
    ///   Colossus  a stone giant, its plates, lava and boulder (ColossusBodyLook.cs)     Hive Queen  the Brood Mother and her egg sac (QueenBodyLook.cs)
    ///   Devourer  a ridged worm, a disc of teeth for a face (DevourerBodyLook.cs)
    public partial class ArenaApp
    {
        /// Which way the Colossus stands: along its charge, else as it faces.
        float ColFacing(Enemy e, float t) => CoMoves ? CoMotionOf(e, t).Face : e.Colossus != null && (e.Colossus.ChargeLeft > 0f || e.Colossus.ChargeWarn > 0f) ? e.Colossus.ChargeDir : e.Facing;

        /// The Colossus: a sandstone giant on two stub legs, fists like boulders; four slabs bolted on till Crumbling, charred with lava seams from
        /// the Molten Core, on its knees for the Last Stand.
        void MsColossus(Enemy e, Rgba col, float t)
        {
            if (BmColossus(e, t))  // (the one made in Blender: ColossusBlender.cs)
                return;
            const float k = MsUnits / ColUnit;
            var c = e.Colossus;
            var st = c != null ? c.Stage : ColStage.Awakening;
            bool stagger = c != null && c.Stagger, kneel = st == ColStage.LastStand || stagger, molten = st >= ColStage.MoltenCore;
            bool charging = c != null && c.ChargeLeft > 0f, bracing = c != null && c.ChargeWarn > 0f && !charging;
            bool dazed = c != null && (c.DazeT > 0f || stagger), roaring = c != null && c.TransT > 0f, holds = c != null && c.HoldT > 0f;
            var ring = c != null ? ColFreshRing(c, e) : null;
            var thrown = c != null && !charging ? ColFreshThrow(c, e) : null;
            float wk = kneel || dazed || roaring ? 0f : Mathf.Sin(t * (charging ? 12f : 3f)), brace = bracing ? TEase(1f - c.ChargeWarn / Game.ColChargeWarn) : 0f;
            float glow = molten ? 0.75f + 0.25f * Mathf.Sin(t * 5f) : 0f, lean = charging ? 5f : -3f * brace;
            float z = (kneel ? 21f : 31f) - (charging ? 4f : 0f) + Mathf.Abs(wk) * 1f;
            Vector3 shake = roaring || bracing ? V3(Mathf.Sin(t * 53f), Mathf.Cos(t * 47f), 0f) * (roaring ? 0.9f : 0.5f) : Vector3.zero;
            Rgba stone = molten ? new Rgba(0.42f, 0.31f, 0.26f) : SandBase, lite = molten ? new Rgba(0.56f, 0.43f, 0.35f) : SandLite, dark = molten ? new Rgba(0.24f, 0.17f, 0.14f) : new Rgba(0.5f, 0.38f, 0.27f);
            Rgba lava = LavaHot.Mix(LavaCore, 0.35f + 0.4f * glow);
            msGloss = 0.05f;
            msFlat = true;
            // legs: standing, or folded under it
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 foot = kneel ? V3(-13f, s * 12f, 5f) : V3(-1f + wk * s * 5f, s * 11f, 5f + Mathf.Max(0f, wk * s) * 3f);
                MsRock(foot, 8.4f, 7.4f, 5.6f, 11 + s, dark, 8);
                MsRock(kneel ? V3(1f, s * 12f, 7f) : Vector3.Lerp(foot, V3(0f, s * 9f, z - 12f), 0.55f), 7f, 6.6f, 7.4f, 14 + s, stone, 8);
            }
            MsRock(V3(-1f, 0f, z - 11f), 11f, 13f, 8f, 18, dark, 9);                  // hips, belly and the great back
            Vector3 chest = V3(-1f + lean, 0f, z) + shake;
            MsRock(chest, 14.5f, 18f, 14f, 31, stone, 10);
            MsRock(chest + V3(-4f, 0f, 8f), 11.5f, 14f, 8f, 35, lite, 9);
            // the arms
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 rest = kneel && !stagger ? V3(20f, s * 15f, 8f) : V3(9f + wk * s * 3f, s * 27f, 13f), at = rest;
                float slam = 0f;
                if (holds && s == c.HoldSide)
                    at = Vector3.Lerp(rest, V3(14f * k, s * 56f * k, z + 24f), TEase((Game.ColHoldTime - c.HoldT) / 0.35f));
                else if (ring != null && ring.Warn > 0f)
                    at = Vector3.Lerp(rest, V3(4f, s * 17f, z + 32f), TEase(1f - ring.Warn / Game.RingWarn));
                else if (ring != null)
                {
                    slam = 1f - (ring.Radius - e.Radius - 6f) / ColSlamShow;
                    at = V3(19f, s * 15f, 8f);
                }
                else if (charging)
                    at = V3(26f, s * 11f, 22f);
                else if (bracing)
                    at = Vector3.Lerp(rest, V3(-10f, s * 29f, 20f), brace);
                else if (dazed)
                    at = V3(4f + Mathf.Sin(t * 3f + s) * 1.6f, s * 29f, 9f);
                else if (roaring)
                    at = V3(-1f, s * 33f, z + 21f);
                else if (thrown != null && (Mathf.Sin((thrown.Pos - thrown.From).Angle - e.Facing) <= 0f) == (s == 1))
                {
                    float q = thrown.T / 0.3f, rel = e.Facing - (thrown.Pos - thrown.From).Angle;
                    at = Vector3.Lerp(V3(Mathf.Cos(rel) * 32f, Mathf.Sin(rel) * 32f, 38f), rest, q);
                }
                Vector3 sh = chest + V3(1f, s * 17f, 7f), fist = at + shake, mid = Vector3.Lerp(sh, fist, 0.5f) + V3(-3f, s * 4f, 0f);
                MsRock(sh, 9f, 8.4f, 9f, 32 + s, lite, 8);
                MsLimb(sh, mid, 5.4f, 5f, dark, 7);
                MsLimb(mid, fist, 5f, 6f, dark, 7);
                MsRock(mid, 6.6f, 6.4f, 7f, 41 + s, stone, 8);
                MsRock(fist, 9.4f, 8.8f, 8.6f, 21 + s, molten ? stone.Mix(LavaHot, 0.18f * glow) : lite, 9);
                m3Bias = 3f;
                for (int q = -1; q <= 1; q++)                                      // knuckles
                    MsRock(fist + V3(7f, q * 4.4f, 1.6f), 2.9f, 2.5f, 3f, 50 + q, molten ? lava : stone, 6);
                m3Bias = 2f;
                if (molten)
                {
                    MsVein(sh + V3(7f, s * 2f, 4f), sh + V3(8f, s * 1f, -5f), 1.1f, lava);
                    MsVein(mid + V3(6f, 0f, 3f), mid + V3(6f, s * 2f, -4f), 0.9f, lava);
                }
                m3Bias = 0f;
                if (slam > 0f || kneel && !stagger)                                  // the floor cracked round it
                    MsColCracks(at, s, slam > 0f ? slam : 0.8f, molten ? lava : SandDark);
                if (st == ColStage.Awakening)                                         // the pauldron, or its socket once it's torn off
                    MsColPlate(e, c, s < 0 ? 0 : 1, sh + V3(-1f, s * 3f, 8f), 0f, -s * 0.35f, stagger, t);
                else
                    MsRock(sh + V3(-1f, s * 3f, 8f), 3.4f, 3.4f, 1.6f, 70, new Rgba(0.2f, 0.14f, 0.1f), 6);
            }
            if (st == ColStage.Awakening)
                for (int s = -1; s <= 1; s += 2)
                    MsColPlate(e, c, s < 0 ? 2 : 3, chest + V3(-13f, s * 7f, 8f), -0.9f, 0f, stagger, t);
            // fractures, then lava and the core in its chest
            m3Bias = 3f;
            if (st >= ColStage.Crumbling)
            {
                Rgba seam = molten ? lava : new Rgba(0.2f, 0.14f, 0.1f);
                for (int q = 0; q < 6; q++)
                {
                    float a = q * 1.05f + 0.4f;
                    Vector3 d = V3(0f, Mathf.Cos(a), Mathf.Sin(a));
                    MsVein(chest + V3(14.6f, 0f, 0f) + d * 4f, chest + V3(13.6f, 0f, 0f) + d * 9f, molten ? 1.3f : 1f, seam);
                    MsVein(chest + V3(13.6f, 0f, 0f) + d * 9f, chest + V3(9.6f, 0f, 0f) + MsArcYZ(a + 0.25f, 14.4f), molten ? 1.1f : 0.8f, seam);
                }
                if (molten)
                {
                    float cr = (st == ColStage.LastStand ? 5.8f : 4.4f) + 0.8f * Mathf.Sin(t * 6f);
                    Vector3 at = chest + V3(13f, 0f, 0f);
                    MsGlow(at.x, at.y, at.z, cr, cr, cr, LavaCore);
                    MsGlow(at.x, at.y, at.z, cr * 2f, cr * 2f, cr * 2f, LavaHot.WithAlpha(0.28f));
                }
            }
            m3Bias = 0f;
            // the head, sunk between the shoulders: bowed on its knees, lolling when dazed
            float nod = kneel ? 0.5f : roaring ? -0.35f : charging ? 0.35f : 0.1f;
            Vector3 head = chest + V3(kneel ? 12f : 11f, dazed ? Mathf.Sin(t * 4f) * 2.6f : 0f, kneel ? 9f : 13f);
            MsPart(head, nod, dazed ? Mathf.Sin(t * 4f) * 0.25f : 0f);
            MsRock(V3(0f, 0f, 0f), 7.4f, 7.2f, 7f, 41, lite, 9);
            MsRock(V3(3.4f, 0f, -5f), 5.4f, 5.6f, 3.2f, 43, dark, 7);                 // the jaw
            m3Bias = 1.5f;
            MsBox(6f, 0f, 3f, 2.4f, 6.4f, 1.6f, 0.8f, stone);                           // the brow
            m3Bias = 3f;
            Rgba eye = molten || roaring || bracing ? LavaCore : new Rgba(1f, 0.92f, 0.72f);
            for (int s = -1; s <= 1; s += 2)
            {
                MsBlob(6.6f, s * 2.9f, 0.4f, 1.2f, 1.9f, 1.5f, SandDark);
                if (!dazed)
                {
                    float g = roaring ? 1.8f : 1.2f;
                    MsGlow(7.4f, s * 2.9f, 0.4f, 0.8f, g, g, eye);
                }
            }
            m3Bias = 0f;
            MsWhole();
            if (dazed)
                MsColDaze(head, t);
            if (holds)                                                                 // the boulder over its fist, shaking before the throw
            {
                float held = Game.ColHoldTime - c.HoldT, grow = TEase(held / 0.35f), R = ColBoulderSize / mU * (0.5f + 0.5f * grow);
                Vector3 at = V3(14f * k + (held > 0.7f ? Mathf.Sin(t * 50f) * 0.7f : 0f), c.HoldSide * 56f * k, Mathf.Lerp(13f, z + 26f, grow) + R * 0.86f);
                MsRock(at, R, R, R * 0.92f, 57, BoulderLite.Mix(new Rgba(1f, 0.32f, 0.36f), held > 0.7f ? 0.25f + 0.25f * Mathf.Sin(t * 24f) : 0.1f), 11);
            }
            if (st == ColStage.Crumbling && !roaring)                                   // chips breaking off it all through Crumbling
                MsColChips(t, lite);
            msFlat = false;
        }

        /// The floor cracked round a fist on it.
        void MsColCracks(Vector3 fist, int s, float far, Rgba col)
        {
            for (int q = 0; q < 5; q++)
            {
                float a = q * 1.25f + s;
                Vector3 o = V3(fist.x, fist.y, 0.8f);
                MsVein(o + MsRound(a, 7f, 0f), o + MsRound(a + 0.2f, 7f + 9f * far, 0f), 1f, col);
            }
        }

        void MsColDaze(Vector3 head, float t)
        {
            for (int q = 0; q < 3; q++)
            {
                Vector3 p = head + MsRound(t * 5f + q * 2.1f, 11f, 10f);
                MsGlow(p.x, p.y, p.z, 1.9f, 1.9f, 1.9f, new Rgba(1f, 0.85f, 0.35f));
            }
        }

        void MsColChips(float t, Rgba col)
        {
            for (int q = 0; q < 16; q++)
            {
                float run = t * 0.75f + TH(q * 7.3f), ph = run - Mathf.Floor(run), cyc = Mathf.Floor(run), a = TH(q * 3.7f + cyc * 1.3f) * MathX.Tau;
                Vector3 p = MsRound(a, 16f + 24f * TEase(ph), Mathf.Max(1.4f, 12f + 28f * TH(q + cyc * 2.1f) + 14f * ph - 60f * ph * ph));
                float s = (1f + 1.6f * TH(q * 2.3f + cyc)) * (1f - 0.6f * ph);
                MsRock(p, s, s, s, q, col, 5);
            }
        }

        /// Whether its plate `i` (as ColPlateSpot) is still on it, and how loose: rattling when it staggers, more and more as it changes to Crumbling.
        bool MsColPlateOn(Enemy e, ColossusState c, int i, bool rattle, out float loose)
        {
            float crumble = ColCrumbleT(c);
            loose = rattle ? 0.5f : 0f;
            if (crumble < 0f)
                return true;
            float launch = ColPlateLaunch(ColPlateFor(e.Disp, e.Facing, e.Radius / ColUnit)[i]);  // (then in the air: DrawColossusPlatesFlying)
            loose = Mathf.Clamp01((crumble - 0.2f) / (launch - 0.2f));
            return crumble <= launch;
        }

        static Vector3 MsArcYZ(float a, float r) => new Vector3(0f, Mathf.Cos(a) * r, Mathf.Sin(a) * r);

        /// One of its four bolted plates (`i` as ColPlateSpot): rattling when it staggers, shaking loose as it changes to Crumbling, then gone.
        void MsColPlate(Enemy e, ColossusState c, int i, Vector3 at, float pitch, float roll, bool rattle, float t)
        {
            if (!MsColPlateOn(e, c, i, rattle, out float shake))
            {
                MsRock(at, 3.4f, 3.4f, 1.6f, 70, new Rgba(0.2f, 0.14f, 0.1f), 6);
                return;
            }
            Vector3 jig = V3(Mathf.Sin(t * 61f + i * 2f), Mathf.Cos(t * 57f + i * 3f), 0f) * shake;
            m3Bias = 4f;
            MsPart(at + jig, pitch + Mathf.Sin(t * 40f + i) * 0.1f * shake, 0f, roll);
            MsBox(0f, 0f, 0f, i < 2 ? 8f : 7f, i < 2 ? 7f : 6.4f, 2.2f, 1f, new Rgba(0.6f, 0.49f, 0.38f));
            MsBox(0f, 0f, 1.4f, i < 2 ? 5.6f : 4.8f, i < 2 ? 4.8f : 4.4f, 1.8f, 0.6f, PlateEdge);
            m3Bias = 6f;
            for (int q = 0; q < 4; q++)                                                 // bolts
                MsBlob((q & 1) == 0 ? -6.4f : 6.4f, (q & 2) == 0 ? -5.2f : 5.2f, 2.4f, 1f, 1f, 0.9f, new Rgba(0.3f, 0.23f, 0.17f));
            MsWhole();
            m3Bias = 0f;
        }

        /// The Hive Queen, the Brood Mother: a small crowned head and thorax on six legs, dragging a see-through sac of eggs. Honeycomb: a wax
        /// lattice round it. Frenzy: red, the eggs boiling, her wings torn. Last Stand: shrunken, cracked, leaking honey. Up on her wings in a dive.
        void MsQueen(Enemy e, Rgba col0, float t)
        {
            if (BmQueen(e, t))  // (QueenBlender.cs)
                return;
            const float k = MsUnits * 1.45f / 50f, tx = 29f * k;                          // (her top-down drawing's units; where her thorax is)
            var q = e.Queen;
            int stage = q == null ? 0 : (int)q.Stage;
            bool frz = stage >= (int)QueenStage.Frenzy, last = stage == (int)QueenStage.LastStand, boil = stage == (int)QueenStage.Frenzy;
            float air = q != null ? Game.QueenAir(q) : 0f, swell = Game.QueenSwell(q), squash = QueenSquash(q), up = air * 40f;
            bool laying = swell > 0f && q != null && q.TransT <= 0f && q.Turn == QueenTurn.Eggs;
            Rgba shell = frz ? QFrenzy.Mix(MsBoot, 0.12f) : QAmber.Mix(MsBoot, 0.1f), dark = shell.Mix(new Rgba(0.2f, 0.09f, 0.03f), 0.6f), gold = frz ? QOrange : QGold;
            float pulse = 1f + (0.045f + 0.035f * swell) * Mathf.Sin(t * (boil ? 7f : 2.6f + 9f * swell * swell));
            float rx = 34f * k * pulse * (1f + 0.22f * swell) * (1f - 0.2f * air) * (1f - 0.2f * squash), ry = (last ? 18f : 25f) * k * pulse * (1f + 0.3f * swell) * (1f - 0.22f * air) * (1f + 0.32f * squash);
            float rz = ry * 0.86f * (1f - 0.55f * squash), ax = tx - 5.5f * k - rx + 2f * k, zs = rz + 1.5f + up, zt = 21f - 7f * squash + up, legIn = 1f - 0.65f * air + 0.45f * Mathf.Max(0f, squash);
            MsWalk(e, out float swing, out float amt, out V2 mv);
            msGloss = 0.6f;
            for (int s = -1; s <= 1; s += 2)                                              // the legs, tucked up in the air
                for (int n = 0; n < 3; n++)
                {
                    float lx = tx + (n - 1) * 5f, step = Mathf.Sin(t * 5f + n * 2f + s) * (0.6f + 2f * amt);
                    Vector3 hip = V3(lx, s * 4.6f, zt - 2f), foot = V3(lx + ((n - 1) * 11f + step) * legIn + 5f * air, s * (8f + 15f * legIn), air > 0.05f ? zt - 13f : 1.4f + Mathf.Max(0f, step) * 0.6f);
                    MsArm(hip, foot, V3(0f, s * 0.5f, 1f), 32f, 2f, 1.7f, 0.8f, shell, dark);
                }
            // the sac: eggs inside, a clear skin over them, its ribs
            int eggs = last ? 2 : laying && swell < 0.5f ? 3 : 9;
            msGloss = 0.8f;
            for (int i = 0; i < eggs; i++)
            {
                float ea = i * 2.4f + 0.4f, er = i == 0 ? 0f : 0.35f + 0.35f * QRnd(i), jit = boil ? Mathf.Sin(t * 22f + i) * 0.8f : Mathf.Sin(t * 2f + i) * 0.4f, s = 4.2f * (1f + 0.2f * swell);
                Vector3 at = V3(ax + Mathf.Cos(ea) * rx * er * 0.9f + jit, Mathf.Sin(ea) * ry * er * 0.85f, zs + (QRnd(i + 20) - 0.35f) * rz * 0.9f);
                MsBlob(at.x, at.y, at.z, s * 1.25f, s, s, HiveWax.Mix(frz ? QRed : QHoney, 0.12f + 0.3f * swell));
                m3Bias = 2f;
                MsGlow(at.x, at.y, at.z + s * 0.6f, s * 0.5f, s * 0.4f, s * 0.55f, frz ? QRed : QHoney);
                m3Bias = 0f;
            }
            MsGlow(ax, 0f, zs, rx, ry, rz, (frz ? QRed : QHoney).WithAlpha(0.3f + 0.2f * swell));
            msGloss = 1f;
            Rgba rib = shell.Mix(HiveWhite, 0.35f * swell);
            for (int i = 1; i <= 4; i++)
            {
                float u = 1f - i * 0.42f, h = Mathf.Sqrt(Mathf.Max(0f, 1f - u * u));
                const int n = 14;
                for (int j = 0; j < n; j++)
                {
                    float a = MathX.Tau * j / n, b = MathX.Tau * (j + 1) / n;
                    MsLimb(V3(ax + u * rx, Mathf.Cos(a) * ry * h, zs + Mathf.Sin(a) * rz * h), V3(ax + u * rx, Mathf.Cos(b) * ry * h, zs + Mathf.Sin(b) * rz * h), 1f, 1f, rib, 5);
                }
            }
            MsBlob(ax - rx * 0.9f, 0f, zs, 4.4f, 4.6f, 4.4f, shell);                       // its tip, and the ovipositor
            MsSpike(V3(ax - rx, 0f, zs), V3(ax - rx - 6.5f - 3f * swell, 0f, zs - 2f), 3f, dark, 7);
            queenTip = e.Disp + V2.FromAngle(QueenFacing(e, e.Disp)) * ((ax - rx - 6f) * mU);
            if (laying)
            {
                float p = 1f - swell;
                MsGlow(ax - rx - 6f, 0f, zs - 2f, 4f + 4f * swell, 4f + 4f * swell, 4f + 4f * swell, QHoney.WithAlpha(0.4f * swell));
                for (int i = 0; i < 4; i++)
                    MsGlow(ax - rx - 8f - p * 20f, (i - 1.5f) * 4f * p, Mathf.Max(1f, zs - 2f - 12f * p * p), 1.8f - p, 1.8f - p, 1.8f - p, QHoney);
            }
            if (stage == (int)QueenStage.Honeycomb)                                        // the wax lattice over the top of it
                for (int gx = -2; gx <= 2; gx++)
                    for (int gy = -2; gy <= 2; gy++)
                    {
                        float cx = gx * 9f, cy = gy * 9.6f + ((gx & 1) != 0 ? 4.8f : 0f), w = 1f - cx * cx / (rx * rx) - cy * cy / (ry * ry);
                        if (w <= 0.12f)
                            continue;
                        for (int j = 0; j < 6; j++)
                            MsLimb(MsOnSac(ax, zs, rx, ry, rz, cx, cy, j), MsOnSac(ax, zs, rx, ry, rz, cx, cy, j + 1), 0.8f, 0.8f, HiveWax, 5);
                    }
            if (last)
            {
                m3Bias = 3f;
                MsVein(V3(ax + rx * 0.3f, -ry * 0.55f, zs + rz * 0.78f), V3(ax - rx * 0.1f, 0f, zs + rz), 1f, QDark);
                MsVein(V3(ax - rx * 0.1f, 0f, zs + rz), V3(ax - rx * 0.4f, ry * 0.4f, zs + rz * 0.82f), 0.9f, QDark);
                m3Bias = 0f;
                for (int i = 0; i < 6; i++)
                {
                    float p = MathX.Fmod(t * 0.5f + i / 6f, 1f);
                    MsGlow(ax - rx - p * 17f - i, Mathf.Sin(i * 2.1f) * 4f, Mathf.Max(1f, zs - 6f - 20f * p), 2f - p, 2f - p, 1.6f - p * 0.6f, QHoney.WithAlpha(1f - 0.6f * p));
                }
            }
            // her wings: stubby, torn from the Frenzy on; long and beating hard in a dive
            float beat = Mathf.Sin(t * (air > 0f ? 80f : 52f)), wl = Mathf.Lerp(24f, 42f, air), ww = Mathf.Lerp(7f, 11f, air), back = Mathf.Lerp(0.95f, 0.35f, air);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 root = V3(tx - 1f, s * 4f, zt + 5f), d = V3(-Mathf.Cos(1.57f - back) * 0.8f, s * Mathf.Cos(back), 0.25f + 0.25f * beat * (0.4f + 0.6f * air)).normalized;
                for (int i = 0; i <= 8; i++)
                {
                    float u = i / 8f, w = Mathf.Sin(Mathf.PI * (0.1f + 0.87f * u)) * ww;
                    if (frz && (i == 4 || i == 6))
                        w *= 0.35f;
                    Vector3 p = root + d * (wl * u);
                    MsE(p + V3(w * 0.35f, 0f, 1f), p - V3(w, 0f, 0f));
                }
                MsSheet(HiveWax.WithAlpha(0.45f), 3f, false);
                m3Bias = 4f;
                MsLimb(root, root + d * (wl * 0.95f), 1f, 0.4f, gold, 5);
                m3Bias = 0f;
            }
            // thorax, wax gem, head
            msGloss = 0.6f;
            MsBlob(tx, 0f, zt, 7.6f, 7.4f, 7.2f, shell);
            for (int i = 0; i < 9; i++)                                                    // a ruff of fur
            {
                float a = 0.35f + i * 0.31f;
                MsSpike(V3(tx + 4f, Mathf.Cos(a) * 5f, zt + Mathf.Sin(a) * 5f), V3(tx + 2f, Mathf.Cos(a) * 10.4f, zt + Mathf.Sin(a) * 10.4f), 2.2f, HiveWax.Mix(shell, 0.3f), 5);
            }
            if (!last)
                MsGem(V3(tx - 4f, 0f, zt + 7f), 2.4f, 3f, frz ? QRed : HiveWax, 0.6f + 0.3f * Mathf.Sin(t * 3f));
            Vector3 hd = V3(tx + 11f, 0f, zt + 3f);
            MsPart(hd, 0.12f);
            MsBlob(0f, 0f, 0f, 6.6f, 6.2f, 6f, shell);
            m3Bias = 1.6f;
            float flick = Mathf.Sin(t * 3f) * 1.4f;
            for (int s = -1; s <= 1; s += 2)
            {
                msGloss = 1f;
                MsBlob(V3(2.6f, s * 3.9f, 1.4f), V3(0.8f, s * 0.6f, 0f), V3(-s * 0.6f, 0.8f, 0f), Vector3.forward, 2.2f, 3f, 3f, QDark);
                MsGlow(4f, s * 4.9f, 2.6f, 0.8f, 0.8f, 0.8f, frz ? QRed : HiveWhite);
                MsArm(V3(4.4f, s * 2f, 4f), V3(17f, s * (9f + flick), 10f + flick), V3(0f, 0f, 1f), 17f, 0.9f, 0.7f, 0.5f, dark, dark);
                MsBlob(17f, s * (9f + flick), 10f + flick, 1.2f, 1.2f, 1.2f, gold);
                MsLimb(V3(4.6f, s * 2.4f, -3f), V3(9f, s * 3.6f, -4.4f), 1.4f, 1.1f, dark, 6);
                MsSpike(V3(9f, s * 3.6f, -4.4f), V3(11.4f, s * 0.7f, -4.6f), 1.1f, dark, 5);
            }
            m3Bias = 0f;
            msGloss = 1f;
            MsO(-1f, 4f, 5.2f, 5f); MsO(-1f, 5.8f, 5.4f, 5.2f); MsLathe(gold, 14);              // the crown
            for (int i = 0; i < 7; i++)
            {
                float a = i * MathX.Tau / 7f;
                Vector3 o = V3(-1f + Mathf.Cos(a) * 4.8f, Mathf.Sin(a) * 4.6f, 5.4f);
                MsSpike(o, o + V3(Mathf.Cos(a) * 1.6f, Mathf.Sin(a) * 1.6f, i == 0 ? 8.4f : 6f), 1.7f, gold, 5);
            }
            MsWhole();
            if (boil)                                                                      // embers rising off her
                for (int i = 0; i < 14; i++)
                {
                    float p = MathX.Fmod(t * 0.6f + QRnd(i), 1f), a = QRnd(i + 9) * MathX.Tau, rr = 30f * (0.3f + 0.7f * QRnd(i + 3));
                    MsGlow(Mathf.Cos(a) * rr, Mathf.Sin(a) * rr, 12f + p * 44f, 1f, 1f, 1f, QOrange.WithAlpha(1f - p * 0.7f));
                }
        }

        /// The corner `j` of a wax cell round (cx, cy), laid on her sac.
        static Vector3 MsOnSac(float ax, float zs, float rx, float ry, float rz, float cx, float cy, int j)
        {
            float a = j * MathX.Tau / 6f, x = cx + Mathf.Cos(a) * 4.7f, y = cy + Mathf.Sin(a) * 4.7f;
            return new Vector3(ax + x, y, zs + rz * Mathf.Sqrt(Mathf.Max(0f, 1f - x * x / (rx * rx) - y * y / (ry * ry))) + 0.4f);
        }

        /// The Devourer: a ridged worm rearing its head, a round disc of grinding tooth rings for a face, its tail swaying behind. It gapes to feed;
        /// who it swallowed shows in its throat. Gorging swells it with bile, Ravenous splits its skin, the Last Stand burns in the cracks.
        void MsDevourer(Enemy e, Rgba col, float t)
        {
            if (BmDevourer(e, t))  // (DevourerBlender.cs)
                return;
            var s = e.Devour;
            int stage = s == null ? 0 : (int)(s.TransT > 0f ? s.TransTo : s.Stage);
            bool wide = e.Phase == 1 || s != null && (s.InhaleT > 0f || s.Stage == DevourStage.Ravenous || s.Turn == DevourTurn.Vomit || s.Lunging && s.LungeWarn <= 0f);
            bool full = s != null && s.SwallowId != 0;
            float open = full ? 0.25f : wide ? 1f : 0.3f + 0.06f * Mathf.Sin(t * 2.5f), burn = stage == 3 ? 0.6f + 0.4f * Mathf.Sin(t * 7f) : 0.6f;
            Rgba flesh = DevourFlesh(stage), dark = flesh.Mix(new Rgba(0.2f, 0.03f, 0.07f), 0.45f), crack = new Rgba(1f, 0.3f + 0.25f * burn, 0.25f);
            float R = 19f * (stage == 1 ? 1.08f : 1f), breath = Mathf.Sin(t * 2.5f) * 0.4f, z = R + 4f;
            msGloss = 0.75f;
            for (int i = 4; i >= 0; i--)                                                    // the tail: ridged rings, tapering to a point
            {
                float sr = R * (0.88f - 0.16f * i), x = -R * (0.75f + 0.5f * i), y = Mathf.Sin(t * 3f - i * 0.9f) * 1.9f * (i + 1);
                MsBlob(x, y, sr * 0.92f, sr * 0.72f, sr, sr * 0.92f, i % 2 == 0 ? dark : flesh);
                MsBlob(x + sr * 0.4f, y, sr * 0.94f, sr * 0.2f, sr * 1.05f, sr * 0.97f, flesh.Mix(Rgba.White, 0.12f));
                if (stage >= 2 && i < 4)
                    MsVein(V3(x - sr * 0.3f, y - sr * 0.2f, sr * 1.8f), V3(x + sr * 0.3f, y + sr * 0.15f, sr * 1.86f), 1f, crack);
            }
            MsSpike(V3(-R * 2.9f, Mathf.Sin(t * 3f - 3.6f) * 9.5f, 3.6f), V3(-R * 3.7f, Mathf.Sin(t * 3f - 4.5f) * 12f, 5f), 3.6f, dark, 7);
            MsBlob(0f, 0f, z, R, R * 1.02f, R + breath, flesh);
            for (int i = 0; i < 3; i++)                                                      // muscle bands over its back
            {
                float u = -0.2f - 0.26f * i, h = Mathf.Sqrt(1f - u * u);
                for (int j = 0; j < 9; j++)
                {
                    float a = 0.2f + j * 0.304f, b = a + 0.304f;
                    MsLimb(V3(u * R, Mathf.Cos(a) * R * h, z + Mathf.Sin(a) * R * h), V3(u * R, Mathf.Cos(b) * R * h, z + Mathf.Sin(b) * R * h), 1.5f, 1.5f, dark, 5);
                }
            }
            m3Bias = 2f;
            for (int sd = -1; sd <= 1; sd += 2)                                               // gill pores down each side
                for (int i = 0; i < 6; i++)
                {
                    float a = 1.05f + 0.24f * i;
                    MsBlob(Mathf.Cos(a) * R * 0.98f, sd * Mathf.Sin(a) * R, z + 1f, 1.6f, 1.2f, 2.4f, LarderInk);
                }
            if (stage >= 2)
                for (int i = 0; i < 5; i++)                                                  // the split skin
                {
                    float a = 0.4f + i * 0.58f;
                    Vector3 p0 = V3(-R * 0.1f, Mathf.Cos(a) * R, z + Mathf.Sin(a) * R), p1 = V3(-R * 0.45f, Mathf.Cos(a + 0.2f) * R * 0.91f, z + Mathf.Sin(a + 0.2f) * R * 0.91f), p2 = V3(-R * 0.8f, Mathf.Cos(a) * R * 0.62f, z + Mathf.Sin(a) * R * 0.62f);
                    MsVein(p0, p1, 1.3f, crack);
                    MsVein(p1, p2, 1f, crack);
                }
            m3Bias = 0f;
            // its face: a flared lip, then rings of teeth grinding in turn down to the throat; the part's z looks out of the mouth
            float dr = R * (0.72f + 0.2f * open), tr = dr * (0.25f + 0.17f * open);
            MsPart(V3(R * 0.5f, 0f, z + R * 0.22f), 1.571f - 0.5f + 0.12f * open);
            MsO(0f, -2f, R * 0.8f, R * 0.84f); MsO(0f, 6f, dr * 0.86f, dr * 0.88f); MsO(0f, 12f, dr, dr); MsO(0f, 14.6f, dr * 1.03f, dr * 1.03f); MsO(0f, 15.6f, dr * 0.93f, dr * 0.93f);
            MsLathe(flesh, 20);
            if (Vector3.Dot(MsDir(V3(0f, 0f, 1f)), msEye) > 0f)                                 // (from behind there's only the lip)
            {
                m3Bias = 6f;
                for (int i = 0; i < 16; i++)
                {
                    Vector3 p = MsRound(i * MathX.Tau / 16f, dr * 0.98f, 14.6f);
                    MsBlob(p.x, p.y, p.z, 1.9f, 1.9f, 1.7f, DvLip);
                }
                MsBlob(0f, 0f, 14f, dr * 0.9f, dr * 0.9f, 1.8f, DvGum);
                m3Bias = 8f;
                MsBlob(0f, 0f, 14.6f, dr * 0.62f, dr * 0.62f, 1.6f, DvGum.Mix(DvThroat, 0.55f));
                m3Bias = 10f;
                MsGlow(0f, 0f, 15.4f, tr, tr, 1.4f, DvThroat);
                m3Bias = 12f;
                if (stage >= 2)
                    MsGlow(0f, 0f, 16f, tr * 0.62f, tr * 0.62f, 1.4f, new Rgba(1f, 0.5f, 0.28f).WithAlpha(burn));
                if (full && game.Players.TryGetValue(s.SwallowId, out var eaten))
                    MsGlow(0f, 0f, 16f, tr * 0.8f, tr * 0.8f, 2.6f, eaten.Def.Color.WithAlpha(0.7f + 0.3f * Mathf.Sin(t * 8f)));
                MsTeethRing(dr * 0.86f, 15f, 16, dr * 0.27f, t * 0.35f);
                MsTeethRing(dr * 0.6f, 15.6f, 11, dr * 0.23f, -t * 0.55f);
                if (stage >= 2)
                    MsTeethRing(tr * 1.02f, 16f, 8, dr * 0.15f, t * 0.9f);
                m3Bias = 0f;
            }
            Vector3 lip = MsAt(V3(dr * 0.8f, 0f, 15f));
            MsWhole();
            if (stage == 1)                                                                     // bile running from it
                for (int i = 0; i < 5; i++)
                {
                    float u = MathX.Fmod(t * 0.8f + i * 0.2f, 1f);
                    MsGlow(lip.x + 2f, lip.y + (i - 2f) * 4f, Mathf.Max(1f, lip.z * (1f - u)), 1.5f, 1.5f, 2.6f - u, BileGreen.WithAlpha(1f - 0.4f * u));
                }
        }

        /// A ring of teeth in the part's x-y plane at height z, leaning in and out of the mouth.
        void MsTeethRing(float rr, float z, int n, float len, float rot)
        {
            msGloss = 0.9f;
            for (int i = 0; i < n; i++)
            {
                float a = rot + MathX.Tau * i / n;
                MsSpike(MsRound(a, rr, z - 0.6f), MsRound(a, rr - len * 0.75f, z + len * 0.6f), len * 0.32f, HiveWhite, 5);
            }
        }
    }
}
