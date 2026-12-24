using UnityEngine;

namespace Arena
{
    /// The last of the bosses as sculpted figures in the 3D view (Docs/Models3D.md; the kit: Sculpt.cs), posed from the same state as their
    /// top-down looks:
    ///   Lich  a skull in a hood, its cloak shed for the Wraith in the Final Rite; the Phylactery (LichBodyLook.cs)
    ///   Duelist  the Maestro, his mask, cape and rapier; his decoys (DuelistBodyLook.cs)
    ///   Singularity  a lensed black hole, its shards and wells (SingularityLook.cs)
    ///   Eclipse  a sun, the moon crossing it a step each phase (EclipseLook.cs)     Gatekeeper  a bronze vault door on legs (ChallengeLook.cs)
    public partial class ArenaApp
    {
        // ---- the Lich ----

        /// Into the Final Rite: how far the cloak has shed (0-1, more once it's gone). Remembers the phase it last saw.
        float LichShed(Enemy e, float t)
        {
            int stage = e.Lich == null ? 0 : (int)e.Lich.Stage;
            if (stage == (int)LichStage.LastStand && lichSeenStage == (int)LichStage.Undeath && lichSeenId == e.Id)
                lichShedAt = t;
            lichSeenStage = stage;
            lichSeenId = e.Id;
            return lichShedForce >= 0f ? lichShedForce : (t - lichShedAt) / ShedLen;
        }

        void MsLich(Enemy e, Rgba col, float t)
        {
            int stage = e.Lich == null ? 0 : (int)e.Lich.Stage;
            float shed = LichShed(e, t);
            Rgba glow = LichStageCol(e).WithAlpha(1f);
            if (BmLich(e, stage, shed, glow, t))  // (LichBlender.cs)
                return;
            if (stage != (int)LichStage.LastStand)
            {
                MsSorcerer(e, stage, glow, 0f, t);
                return;
            }
            if (shed >= 0f && shed < LichSplit)
            {
                MsSorcerer(e, 3, glow, shed / LichSplit, t);
                return;
            }
            MsLichWraith(e, stage, glow, t);
            if (shed < 0f || shed >= 1f)
                return;
            // the cloak's shards, the pauldrons and the staff flying off it
            float v = (shed - LichSplit) / (1f - LichSplit), fly = 1f - (1f - v) * (1f - v) * (1f - v), fade = 1f - v;
            for (int i = 0; i < 16; i++)
            {
                float a = MathX.Tau * i / 16f + 0.2f, z = 8f + 26f * TH(i * 3.1f), sp = v * (i % 2 == 0 ? 7f : -6f) + i;
                Vector3 c = MsRound(a, 11f + (22f + 6f * (i * 7 % 5)) * fly, z + 14f * fly - 16f * v * v), u = V3(Mathf.Cos(sp), Mathf.Sin(sp), 0.4f), w = V3(-Mathf.Sin(sp) * 0.5f, Mathf.Cos(sp) * 0.5f, 0.9f);
                float s = 5f * (1f - 0.4f * v);
                MsE(c + u * s, c + w * (s * 0.7f)); MsE(c - w * (s * 0.8f), c - u * s);
                MsSheet((i % 3 == 0 ? LGoldEmber : LRobeHi).WithAlpha(fade));
            }
            for (int s = -1; s <= 1; s += 2)
                MsGlow(0f, s * (12f + 42f * fly), 34f + 10f * fly - 20f * v * v, 5f * (1f - 0.4f * v), 5f * (1f - 0.4f * v), 5f * (1f - 0.4f * v), BoneCol.WithAlpha(fade));
        }

        /// A skull looking along the part's x, `s` its size: sockets, burning eyes, teeth, cheekbones.
        void MsLichSkull(Vector3 at, float pitch, float s, Rgba glow, float t)
        {
            float fl = 0.85f + 0.15f * Mathf.Sin(t * 9f);
            Rgba dark = BoneCol.Mix(LSocket, 0.35f);
            msGloss = 0.4f;
            MsPart(at, pitch);
            MsBlob(0f, 0f, 1.6f * s, 6.2f * s, 5.8f * s, 5.8f * s, BoneCol);
            MsBox(3f * s, 0f, -3f * s, 3f * s, 3.7f * s, 2.4f * s, 1.2f * s, BoneCol);
            m3Bias = 1f;
            for (int q = -1; q <= 1; q += 2)
            {
                MsBlob(4.2f * s, q * 3.6f * s, -0.8f * s, 1.8f * s, 1.5f * s, 1f * s, BoneCol);                                   // cheekbones
                MsBlob(5.2f * s, q * 2.5f * s, 1.2f * s, 1.4f * s, 1.9f * s, 1.8f * s, LSocket);
            }
            m3Bias = 2f;
            MsBlob(6f * s, 0f, -1.2f * s, 0.5f * s, 0.8f * s, 1f * s, LSocket);
            for (int i = -2; i <= 2 && msSeg >= 0.6f; i++)
                MsLimb(V3(6.1f, i * 1.3f, -3f) * s, V3(6f, i * 1.3f, -5f) * s, 0.35f * s, 0.3f * s, dark, 4);
            for (int q = -1; q <= 1; q += 2)
            {
                MsGlow(6.4f * s, q * 2.5f * s, 1.2f * s, 0.8f * s, 1f * s, 1f * s, Rgba.White.Mix(glow, 0.35f));
                MsGlow(6.4f * s, q * 2.5f * s, 1.2f * s, 1.6f * s, 2.6f * s * fl, 2.6f * s * fl, glow.WithAlpha(0.4f));
            }
            m3Bias = 0f;
            MsWhole();
        }

        /// Phases 1 to 3: the Hooded Sorcerer. `strain` 0-1: shaking apart as the cloak is about to shed.
        void MsSorcerer(Enemy e, int stage, Rgba glow, float strain, float t)
        {
            MsWalk(e, out float swing, out float amt, out V2 mv);
            float b = 4f + Mathf.Sin(t * 2.2f) * 1.6f;
            Vector3 shake = V3(Mathf.Sin(t * 61f), Mathf.Cos(t * 53f), 0f) * (1.7f * strain * strain);
            Rgba robe = LRobe.Mix(LRobeHi, 0.6f).Mix(glow, 0.06f), wood = LWood.Mix(Rgba.White, 0.08f);
            msFo = shake;
            MsReaperCloak(b, 1.5f, 4f + amt * 6f, robe, glow.Mix(robe, 0.35f), 1.05f, 0, t);
            m3Bias = 2f;
            for (int k = 0; k <= stage; k++)                                          // the soul runes on its back, one more a phase
            {
                Vector3 c = V3(-13.5f - 1.4f * (k % 2), (k - stage / 2f) * 6.4f, 21f - 3f * (k % 2) + b);
                for (int i = 0; i < 6; i++)
                    MsVein(c + MsArcYZ(i * 1.047f, 2.2f), c + MsArcYZ((i + 1) * 1.047f, 2.2f), 0.6f, glow);
                MsVein(c + V3(0f, 0f, 3.2f), c - V3(0f, 0f, 3.2f), 0.6f, glow);
            }
            if (strain > 0f)                                                          // rose light splitting it open
                for (int i = 0; i < 9; i++)
                {
                    float a = MathX.Tau * i / 9f + 0.4f;
                    MsVein(MsRound(a, 9.4f, 30f + b), MsRound(a + 0.2f, 13f, 18f + b), 0.4f + 1.4f * strain, Rgba.White.Mix(glow, 0.3f));
                    MsVein(MsRound(a + 0.2f, 13f, 18f + b), MsRound(a, 16f, 6f + b), 0.4f + 1.2f * strain, Rgba.White.Mix(glow, 0.3f));
                }
            m3Bias = 0f;
            MsO(0f, 27f + b, 9.4f, 13.4f); MsO(0f, 32.5f + b, 7.8f, 11.4f); MsO(0.5f, 37f + b, 4.6f, 5.8f);
            m3Bias = 0.8f; MsLathe(robe.Mix(Rgba.White, 0.04f), 18, 0, 0.1f); m3Bias = 0f;
            MsGem(V3(10f, 0f, 30f + b), 1.9f, 3f, glow, 0.7f);                                  // the clasp
            for (int s = -1; s <= 1; s += 2)                                             // the bone pauldrons, three spikes each
            {
                msGloss = 0.4f;
                MsBlob(0f, s * 12.4f, 33.6f + b, 6.4f, 5.6f, 5f, BoneCol.Mix(LRobe, 0.12f));
                for (int k = -1; k <= 1; k++)
                {
                    Vector3 d = V3(k * 0.6f, s * 0.75f, 0.75f - 0.2f * Mathf.Abs(k)).normalized;
                    MsSpike(V3(0f, s * 12.4f, 33.6f + b) + d * 3.6f, V3(0f, s * 12.4f, 33.6f + b) + d * 12f, 1.9f, BoneCol, 6);
                }
            }
            // the staff in its right hand, a soul in the claw of its head; the left hand raised, a flame on its palm
            Vector3 hand = V3(12f, 15f, 27f + b), top = V3(15f, 16f, 57f + b), left = V3(14f, -14f, 33f + b), cast = V3(0f, 0f, Mathf.Sin(t * 2.6f) * 1.4f);
            left += cast;
            msGloss = 0.12f;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 h = s > 0 ? hand : left;
                MsArm(V3(0f, s * 10.6f, 31.5f + b), h - V3(3f, 0f, 0f), V3(-0.3f, s * 0.8f, -0.6f), 23f, 3.4f, 4.2f, 5.2f, robe, robe);
                MsClaw(h, s > 0 ? V3(0.4f, -0.3f, 0.2f) : V3(0.5f, 0f, 0.85f).normalized, BoneCol);
            }
            MsLimb(V3(10f, 14.4f, 2f), top, 1.4f, 1.6f, wood, 7);
            for (int k = 0; k < 4; k++)
            {
                float a = k * 1.571f + 0.5f;
                MsLimb(top, top + MsRound(a, 4.4f, 4f), 1f, 0.9f, BoneCol, 5);
                MsSpike(top + MsRound(a, 4.4f, 4f), top + MsRound(a, 1.8f, 10.4f), 0.9f, BoneCol, 5);
            }
            MsGlow(top.x, top.y, top.z + 4.6f, 3f, 3f, 3f, Rgba.White.Mix(glow, 0.5f));
            MsGlow(top.x, top.y, top.z + 4.6f, 7f, 7f, 7f, glow.WithAlpha(0.3f));
            float fl = 1f + 0.15f * Mathf.Sin(t * 13f);
            Vector3 fp = left + V3(3.4f, 0f, 6f);
            MsGlow(fp.x, fp.y, fp.z, 2.6f, 2.6f, 2.8f, glow);
            MsSpike(fp, fp + V3(-1f, Mathf.Sin(t * 9f), 8f * fl), 2.4f, glow, 7);
            m3Bias = 2f;
            MsGlow(fp.x + 0.8f, fp.y, fp.z, 1.3f, 1.3f, 1.6f, Rgba.White);
            m3Bias = 0f;
            // the hood, the skull in it, a circlet of bone spikes round the back
            msGloss = 0.12f;
            Vector3 hd = V3(1.6f, 0f, 43f + b);
            MsPart(hd + shake, 0.14f);
            MsBlob(-1.6f, 0f, 0.6f, 8.4f, 8f, 9f, robe);
            MsSpike(V3(-5f, 0f, 3.6f), V3(-15f, 0f, 3f), 5.4f, robe, 9);
            m3Bias = 1f;
            for (int i = 0; i < 10; i++)
            {
                float a = -0.75f + i * 0.465f, c = a + 0.465f;
                MsLimb(V3(4.4f, Mathf.Cos(a) * 6.8f, Mathf.Sin(a) * 7.8f), V3(4.4f, Mathf.Cos(c) * 6.8f, Mathf.Sin(c) * 7.8f), 1f, 1f, glow.Mix(robe, 0.45f), 5);
            }
            m3Bias = 0f;
            msGloss = 0.4f;
            for (int k = -3; k <= 3; k++)
            {
                Vector3 d = V3(-Mathf.Cos(k * 0.42f) * 0.5f, Mathf.Sin(k * 0.42f) * 0.75f, 0.8f).normalized;
                MsSpike(V3(-1.6f, 0f, 0.6f) + d * 7.6f, V3(-1.6f, 0f, 0.6f) + d * (k == 0 ? 18f : 15f - Mathf.Abs(k)), 1.8f, BoneCol, 6);
            }
            MsWhole();
            m3Bias = 1.5f;
            MsLichSkull(hd + shake + V3(3f, 0f, -0.6f), 0.14f, 0.86f, glow, t);
            for (int k = 0; k < 3 + stage; k++)                                           // the souls circling it
            {
                float a = t * 1.6f + MathX.Tau * k / (3 + stage);
                Vector3 m = MsRound(a, 30f, 22f + b + 5f * Mathf.Sin(t * 2f + k * 1.9f));
                MsGlow(m.x, m.y, m.z, 1.4f, 1.4f, 1.4f, Rgba.White.Mix(glow, 0.2f));
                MsGlow(m.x, m.y, m.z, 3.2f, 3.2f, 3.2f, glow.WithAlpha(0.4f));
                Vector3 bk = MsRound(a + 0.22f, 30f, m.z);
                MsGlow(bk.x, bk.y, bk.z, 1.6f, 1.6f, 1.6f, glow.WithAlpha(0.35f));
            }
        }

        /// The Final Rite: the Wraith, an open ribcage round its beating soul gem in a see-through shroud, long clawed arms.
        void MsLichWraith(Enemy e, int stage, Rgba glow, float t)
        {
            MsWalk(e, out float swing, out float amt, out V2 mv);
            float b = 9f + Mathf.Sin(t * 2.4f) * 2f, beat = 1f + 0.18f * Mathf.Max(0f, Mathf.Sin(t * (4f + 2f * stage)));
            Rgba shroud = new Rgba(0.1f, 0.16f, 0.15f).Mix(glow, 0.3f);
            msGloss = 0.3f;
            for (int k = -3; k <= 3; k++)                                                  // the tatters trailing under and behind it
            {
                for (int i = 0; i <= 6; i++)
                {
                    float u = i / 6f, w = 2.6f * (1f - u * 0.9f), y = k * (3f + 1.4f * u) + Mathf.Sin(t * 5f - i * 0.9f + k * 1.7f) * 2.2f * u, x = -4f - u * (12f + amt * 8f + 2f * (3 - Mathf.Abs(k)));
                    float z = Mathf.Lerp(30f, Mathf.Abs(k) % 2 == 0 ? 0f : 5f, Mathf.Sqrt(u)) + b * (1f - 0.4f * u);
                    MsE(V3(x, y - w, z), V3(x, y + w, z));
                }
                MsSheet(shroud.Mix(glow, k % 2 == 0 ? 0f : 0.14f).WithAlpha(0.82f));
            }
            MsGlow(-1f, 0f, 24f + b, 9.4f, 11.4f, 12f, shroud.WithAlpha(0.4f));
            // the spine and the ribs round the gem
            msGloss = 0.4f;
            MsLimb(V3(-3f, 0f, 8f + b), V3(-3f, 0f, 38f + b), 1.6f, 1.6f, BoneCol, 6);
            for (int i = 0; i < 6 && msSeg >= 0.6f; i++)
                MsBlob(-3.6f, 0f, 10f + i * 5f + b, 2f, 2.3f, 1.5f, BoneCol);
            for (int k = 0; k < 4; k++)
                for (int s = -1; s <= 1; s += 2)
                {
                    float z = 32f - k * 4.8f + b, w = 9.4f - k * 1f, d = 8f - k * 0.7f;
                    Vector3 p0 = V3(-3f, s * 1f, z), p1 = V3(-1f, s * w, z - 0.8f), p2 = V3(d * 0.7f, s * w * 0.8f, z - 2.4f), p3 = V3(d, s * 1.8f, z - 3.4f);
                    MsLimb(p0, p1, 1.1f, 1.2f, BoneCol, 6);
                    MsLimb(p1, p2, 1.2f, 1.1f, BoneCol, 6);
                    MsLimb(p2, p3, 1.1f, 0.7f, BoneCol, 6);
                }
            MsGem(V3(1.6f, 0f, 24f + b), 3.4f * beat, 5.4f * beat, Rgba.White.Mix(glow, 0.5f), 0.9f);
            MsGlow(1.6f, 0f, 24f + b, 8f * beat, 8f * beat, 9f * beat, glow.WithAlpha(0.3f));
            MsLimb(V3(-1f, -13f, 34.6f + b), V3(-1f, 13f, 34.6f + b), 1.7f, 1.7f, BoneCol, 6);    // the collarbones
            for (int s = -1; s <= 1; s += 2)                                                // the long arms
            {
                float reach = Mathf.Sin(t * 2.4f + s * 1.3f) * 2.4f;
                Vector3 sh = V3(0f, s * 13.4f, 34f + b), el = V3(11f + reach, s * 20f, 24f + b), wr = V3(25f + reach, s * 14f, 27f + b);
                MsBlob(sh.x, sh.y, sh.z, 3f, 3f, 3f, BoneCol);
                MsLimb(sh, el, 1.8f, 1.4f, BoneCol, 6);
                MsBlob(el.x, el.y, el.z, 2f, 2f, 2f, BoneCol);
                MsLimb(el, wr, 1.5f, 1.2f, BoneCol, 6);
                for (int k = -1; k <= 2; k++)                                             // its claws
                {
                    Vector3 j = wr + V3(5f, k * 2.4f - s * 1f, 1.6f), tip = j + V3(4.6f, -s * 1f + k * 0.6f, -4.4f);
                    MsLimb(wr, j, 1f, 0.9f, BoneCol, 5);
                    MsSpike(j, tip, 0.9f, BoneCol, 5);
                }
            }
            // the skull, a wisp of a hood over it
            MsBlob(-1.6f, 0f, 45f + b, 7.6f, 7.6f, 8.6f, shroud);
            MsSpike(V3(-5f, 0f, 49f + b), V3(-19f, Mathf.Sin(t * 4f) * 2f, 47f + b), 5f, shroud, 9);
            m3Bias = 1.5f;
            MsLichSkull(V3(3f, 0f, 43.6f + b), 0.2f, 1f, glow, t);
            for (int k = 0; k < stage * 3; k++)                                              // embers of soul fire streaming off it
            {
                float ph = MathX.Fmod(t * 0.9f + k * 0.37f, 1f), s = 1.9f * (1f - ph);
                MsGlow(-8f - ph * 26f, Mathf.Sin(k * 2.3f) * 13f + Mathf.Sin(t * 3f + k) * 2f, 10f + 26f * TH(k * 1.7f) + ph * 12f, s, s, s, glow);
            }
        }

        /// A Phylactery: a glass soul jar in bronze bands, a soul wheeling inside, a little skull for a stopper; it cracks as it's hurt.
        void MsPhylactery(Enemy e, Rgba col, float t)
        {
            float hp = e.MaxHp > 0f ? e.Hp / e.MaxHp : 1f, z = 18f;
            Rgba glow = SoulCol;
            msGloss = 0.9f;
            MsO(0f, 0.4f, 12f, 12f); MsO(0f, 3f, 12.6f, 12.6f); MsO(0f, 5f, 7f, 7f); MsLathe(LBronze, 14);
            for (int k = 0; k < 3; k++)
            {
                Vector3 m = MsRound(t * 2.6f + k * MathX.Tau / 3f, 6.4f, z + 3f * Mathf.Sin(t * 1.7f + k * 2f));
                MsGlow(m.x, m.y, m.z, 2.6f, 2.6f, 2.6f, Rgba.White.Mix(glow, 0.4f));
                MsGlow(m.x, m.y, m.z, 5f, 5f, 5f, glow.WithAlpha(0.35f));
            }
            MsGlow(0f, 0f, z, 13.4f, 13.4f, 13.4f, glow.WithAlpha(0.22f + 0.06f * Mathf.Sin(t * 5f + e.Id)));
            for (int k = 0; k < 4; k++)                                                        // the bands holding it
                for (int i = 0; i < 5; i++)
                {
                    float a = -1.35f + i * 0.54f, c = a + 0.54f, r = k * 1.571f + 0.785f;
                    MsLimb(MsRound(r, Mathf.Cos(a) * 13.6f, z + Mathf.Sin(a) * 13.6f), MsRound(r, Mathf.Cos(c) * 13.6f, z + Mathf.Sin(c) * 13.6f), 1.2f, 1.2f, LBronze, 6);
                }
            MsO(0f, z + 11.6f, 6.4f, 6.4f); MsO(0f, z + 13.4f, 6.8f, 6.8f); MsO(0f, z + 16f, 5f, 5f); MsLathe(LBronze, 12);
            m3Bias = 3f;
            for (int k = 0; k < 3 && hp < 0.67f; k++)
            {
                if (k > 0 && hp >= 0.34f)
                    break;
                float a = k * 2.1f;
                MsVein(MsRound(a, 13.2f, z - 2f), MsRound(a + 0.35f, 12.4f, z + 4f), 0.8f, Rgba.White);
                MsVein(MsRound(a + 0.35f, 12.4f, z + 4f), MsRound(a + 0.1f, 10f, z + 9f), 0.7f, Rgba.White);
                MsVein(MsRound(a + 0.35f, 12.4f, z + 4f), MsRound(a + 0.75f, 12.8f, z + 2f), 0.6f, Rgba.White);
            }
            m3Bias = 0f;
            MsLichSkull(V3(0f, 0f, z + 20f), 0.1f, 0.86f, glow, t);
        }

        // ---- the Duelist ----

        /// Its silhouettes, circles and flashes on the floor, and a decoy's entrance (DuelistBodyLook.cs).
        void MsMaestroTells(Enemy e, V2 pos, float r, float t)
        {
            if (e.Type == EnemyType.Decoy)
            {
                DrawDecoyEntrance(e, pos, r, t);
                return;
            }
            var m = MaestroPoseOf(e, t);
            if (m.Carve > 0f)
            {
                float span = MathX.Tau * m.Carve;
                Arc(pos, r * 2.6f, 10f, DuelCrimson.WithAlpha(0.18f), 48, e.Facing, span);
                Arc(pos, r * 2.6f, 2.5f, DuelCrimson.WithAlpha(0.9f), 48, e.Facing, span);
            }
            if (m.Last)
            {
                Circle(pos, r + 14f + 3f * Mathf.Sin(t * 5f), DuelCrimson.WithAlpha(0.16f + 0.06f * Mathf.Sin(t * 5f)), 28);
                float k = m.LastSince / 0.7f;
                if (k < 1f)
                    Arc(pos, r + 10f + 140f * k, 14f * (1f - k) + 2f, DuelCrimson.WithAlpha(0.8f * (1f - k)), 40);
            }
            if (m.Flash > 0f)
                Circle(pos, r + 6f + 30f * (1f - m.Flash), DuelCrimson.WithAlpha(0.35f * m.Flash), 28);
        }

        /// The Duelist, the Maestro (and his decoys, the same to look at): a slim dark coat, gold epaulettes, a crimson cape hemmed in gold, a
        /// white mask and a long rapier.
        void MsMaestro(Enemy e, Rgba col, float t)
        {
            var m = MaestroPoseOf(e, t);
            var d = e.Duel;
            if (e.Type == EnemyType.Decoy && decoySeen.TryGetValue(e.Id, out var seen) && t - seen.At < DecoyEntry)
            {
                float solid = Mathf.Clamp01((t - seen.At - 0.35f) / 0.25f);
                if (solid <= 0f)                                                              // only a flickering shape yet
                {
                    MsShape(Vector3.zero, 0.3f + 0.3f * Mathf.Sin(t * 40f));
                    return;
                }
                mAlpha *= 0.4f + 0.6f * solid;
            }
            if (BmDuelist(e, m, t))  // (DuelistBlender.cs)
                return;
            bool stagger = d != null && d.StaggerT > 0f, warn = d != null && d.Dash != DuelDash.None && d.DashWarn > 0f, dash = d != null && d.Dash != DuelDash.None && d.DashWarn <= 0f;
            Rgba coat = DuelDark.Mix(Rgba.White, 0.05f), deep = DuelDark.Mix(MsBoot, 0.4f), rim = m.Worn ? DuelCrimson : DuelSteel, skin = new Rgba(0.2f, 0.16f, 0.24f);
            float b = MsLegs(e, 20f, 5f, 2.8f, deep, deep, MsBoot, 11f), lean = 0.8f * m.Bow + (stagger ? 0.35f : dash ? 0.5f : warn ? -0.22f : 0.05f);
            msGloss = 0.15f;
            for (int s = -1; s <= 1; s += 2)                                                    // the coat's long tails
            {
                float fl = Mathf.Sin(t * 5f + s) * 0.8f + (dash ? 8f : 0f);
                for (int i = 0; i < 6; i++)
                {
                    float a = s * (0.9f + i * 0.43f);
                    MsE(V3(Mathf.Cos(a) * 6.6f, Mathf.Sin(a) * 8.2f, 21f + b), V3(Mathf.Cos(a) * 9.4f - fl * i * 0.24f, Mathf.Sin(a) * 11f, 6f + (5 - i) * 1.4f + b));
                }
                MsSheet(coat);
            }
            MsPart(V3(0f, 0f, 18f + b), lean);
            MsO(0f, 0f, 6.2f, 7.8f); MsO(0f, 4f, 5.4f, 6.8f); MsO(0.6f, 11f, 7f, 10f); MsO(0f, 16f, 5.4f, 8.6f); MsO(0f, 19f, 2.6f, 3.2f);
            MsLathe(coat, 16);
            m3Bias = 1f;
            MsO(0f, 3.4f, 6.1f, 7.5f); MsO(0f, 5.2f, 6.1f, 7.5f); MsLathe(DuelCrimson, 16);               // the sash
            MsBox(6.4f, 0f, 10.6f, 0.9f, 2.6f, 5.4f, 0.6f, deep);
            m3Bias = 2f;
            for (int i = 0; i < 3 && msSeg >= 0.6f; i++)                                        // frogging across the chest
            {
                MsLimb(V3(7.4f, -4f + 0.5f * i, 14.4f - i * 3f), V3(7.4f, 4f - 0.5f * i, 14.4f - i * 3f), 0.6f, 0.6f, DuelGold, 5);
                MsBlob(7.7f, 0f, 14.4f - i * 3f, 0.7f, 0.9f, 0.9f, DuelGold);
            }
            m3Bias = 0f;
            for (int s = -1; s <= 1; s += 2)
            {
                msGloss = 1f;
                MsBlob(0f, s * 10.4f, 16.4f, 4.4f, 4f, 2f, DuelGold);
                for (int i = -2; i <= 2 && msSeg >= 0.6f; i++)
                    MsLimb(V3(i * 1.6f, s * 13.6f, 16f), V3(i * 1.7f, s * 14.8f, 12.4f), 0.7f, 0.6f, DuelGold.Mix(MsBoot, 0.15f), 5);
            }
            msGloss = 0.15f;
            for (int s = -1; s <= 1; s += 2)                                                     // the high collar
            {
                for (int i = 0; i < 5; i++)
                {
                    float a = s * (1f + i * 0.5f);
                    MsE(V3(Mathf.Cos(a) * 4f - 0.6f, Mathf.Sin(a) * 4.4f, 17f), V3(Mathf.Cos(a) * 6.4f - 1.6f, Mathf.Sin(a) * 7f, 22f + i * 0.8f));
                }
                MsSheet(DuelCrimson);
            }
            float off = m.Last ? Mathf.Clamp01(m.LastSince / 0.9f) : 0f;
            if (off < 1f)                                                                         // the cape, thrown off for the last stand
            {
                float cl = m.CapeLen / 1.35f, cw = m.CapeWidth / 0.85f, sw = Mathf.Sin(t * 4.5f + e.Id) * 1.6f + (dash ? 12f : 0f) + 26f * off;
                for (int s = -1; s <= 1; s += 2)
                    for (int pass = 0; pass < 2; pass++)
                    {
                        for (int i = 0; i <= 6; i++)
                        {
                            float u = i / 6f, y = s * u, rag = m.Worn ? (i % 2 == 0 ? 6f : 0f) : 0f, fold = (i % 2 == 0 ? 0f : 1.6f) + Mathf.Sin(t * 4.5f + y * 2.2f + e.Id) * 1.2f;
                            Vector3 hi = V3(-4f - 1.6f * (1f - u * u) - 20f * off, y * 9f * cw, 17.4f + 6f * off), lo = V3(-11f * cl - fold - sw + 3f * u * u, y * 16f * cw, -13f + rag + (dash ? 7f : 0f) + 14f * off);
                            if (pass == 0)
                                MsE(hi, lo);
                            else
                                MsE(Vector3.Lerp(lo, hi, 0.05f), lo);
                        }
                        MsSheet((pass == 0 ? DuelCrimson : DuelGold).WithAlpha(1f - off), pass, pass == 0);
                    }
            }
            // the head: slicked hair, the mask
            Vector3 neck = MsAt(V3(0.4f, 0f, 24.6f));
            float nod = lean * 0.7f;
            MsWhole();
            MsPart(neck, nod);
            msGloss = 0.8f;
            MsBlob(-0.6f, 0f, 0.4f, 6f, 5.8f, 7f, new Rgba(0.09f, 0.08f, 0.12f));
            MsSpike(V3(-4f, 0f, 1f), V3(-9f, 0f, -6f), 3f, new Rgba(0.09f, 0.08f, 0.12f), 7);                // his tied-back hair
            msGloss = 0.3f;
            m3Bias = 0.6f;
            MsBlob(1.6f, 0f, -1f, 4.4f, 4.6f, 5.6f, skin);
            m3Bias = 2f;
            for (int s = -1; s <= 1; s += 2)
                if (m.MaskOff > 0f || m.Last && s > 0 && m.LastSince > 0.2f)
                {
                    Rgba eye = m.Last ? DuelCrimson : DuelViolet;
                    MsGlow(5.6f, s * 2f, 0.4f, 0.8f, 1.2f, 0.8f, eye);
                    MsGlow(5.6f, s * 2f, 0.4f, 1.6f, 2.8f, 2.2f, eye.WithAlpha(0.35f));
                }
            Vector3 mc = V3(2.4f + 4f * m.MaskOff, 11f * m.MaskOff, -0.4f + 2f * m.MaskOff);
            m3Bias = 3f;
            msGloss = 1f;
            bool half = m.Last;
            float fall = half ? Mathf.Clamp01((m.LastSince - 0.2f) / 0.9f) : 0f;
            for (int s = -1; s <= 1; s += 2)
            {
                if (half && s > 0)
                {
                    if (fall < 1f)                                                              // its sword side breaking away
                        MsBlob(mc.x + 2f, 2.4f + 12f * fall, mc.z - 24f * fall * fall, 3.6f, 2.6f, 6f, DuelMask);
                    continue;
                }
                MsBlob(mc.x, mc.y + s * 1.6f, mc.z, 4.6f, half ? 2.5f : 3.7f, 6.4f, DuelMask);
            }
            m3Bias = 5f;
            for (int s = -1; s <= 1; s += 2)
                if (!(half && s > 0))
                {
                    MsBlob(mc + V3(4.3f, s * 2.1f, 1f), Vector3.right, V3(0f, 1f, s * 0.3f).normalized, V3(0f, -s * 0.3f, 1f).normalized, 0.6f, 1.5f, 0.6f, DuelInk.WithAlpha(1f), false);
                    MsVein(mc + V3(4.5f, s * 0.8f, 2.4f), mc + V3(3.4f, s * 3.8f, 4.2f), 0.6f, DuelGold);           // gold over the brow
                    MsVein(mc + V3(3.4f, s * 3.8f, 4.2f), mc + V3(1.8f, s * 5f, 1f), 0.5f, DuelGold);
                }
            if (!half)
                MsVein(mc + V3(4.4f, -0.9f, -3.4f), mc + V3(4.4f, 0.9f, -3.4f), 0.35f, DuelInk.WithAlpha(1f));
            if (m.Worn)                                                                         // the crack down it
            {
                MsVein(mc + V3(3.4f, 0.4f, 5.4f), mc + V3(4.8f, -0.6f, 2.8f), 0.5f, DuelInk.WithAlpha(1f));
                MsVein(mc + V3(4.8f, -0.6f, 2.8f), mc + V3(5f, 0.5f, 0f), 0.5f, DuelInk.WithAlpha(1f));
                MsVein(mc + V3(5f, 0.5f, 0f), mc + V3(4.6f, -0.3f, -3.6f), 0.45f, DuelInk.WithAlpha(1f));
            }
            m3Bias = 0f;
            Vector3 lifted = MsAt(mc + V3(0f, 4.4f, -1f));
            MsWhole();
            // the arms: the rapier in his right, the left behind him, out for a bow, or lifting the mask aside
            float ba = m.Face - m.BladeAng;
            Vector3 sr = V3(1f + 14f * Mathf.Sin(lean), 9.6f, 18f + 15f * Mathf.Cos(lean) + b), sl = V3(sr.x, -9.6f, sr.z);
            Vector3 hr = m.Up ? V3(11f, 5f, 33f + b) : dash ? V3(24f, 7f, 29f + b) : warn ? V3(1f, 9f, 33f + b) : MsRound(ba * 0.6f, 15f, 25f + b) + V3(0f, 6f, 0f);
            Vector3 hl = m.MaskOff > 0.05f ? Vector3.Lerp(V3(4f, -14f, 20f + b), lifted, m.MaskOff) : m.Bow > 0.05f ? V3(-2f, -20f, 30f + b) : dash || warn ? V3(-13f, -12f, 36f + b) : V3(-6f, -9f, 21f + b);
            float raise = m.Up ? 1.5f : m.Last && !dash ? -0.05f : dash ? 0f : warn ? 0.1f : 0.12f;
            Vector3 dir = V3(Mathf.Cos(ba) * Mathf.Cos(raise), Mathf.Sin(ba) * Mathf.Cos(raise), Mathf.Sin(raise));
            if (m.Up)
                dir = V3(0.1f, 0f, 1f).normalized;
            msGloss = 0.15f;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 h = s > 0 ? hr : hl, sh = s > 0 ? sr : sl;
                MsArm(sh, h, V3(-0.4f, s, -0.4f), 21f, 3.1f, 2.7f, 2.4f, coat, coat);
                m3Bias = 1f;
                MsLimb(Vector3.Lerp(sh, h, 0.84f), h, 2.7f, 3f, DuelCrimson, 7);
                m3Bias = 1.5f;
                MsBlob(h.x, h.y, h.z, 2.4f, 2.4f, 2.4f, DuelWhite);
                m3Bias = 0f;
            }
            MsSword(hr, dir, 52f, 3.2f, m.Last ? 0.95f : 0.75f);
            Vector3 q = Vector3.Cross(dir, V3(0f, 0f, 1f));
            q = q.sqrMagnitude < 0.05f ? V3(0f, 1f, 0f) : q.normalized;
            MsLimb(hr + dir * 3f - q * 6f, hr + dir * 3f + q * 6f, 0.9f, 0.9f, DuelGold, 6);                     // the long guard and its pommel
            MsBlob(hr.x - dir.x * 5f, hr.y - dir.y * 5f, hr.z - dir.z * 5f, 1.5f, 1.5f, 1.5f, DuelGold);
            Vector3 tip = hr + dir * 52f;
            if (m.Last)
                MsLimb(hr + dir * 6f, tip, 2.4f, 1.8f, DuelCrimson.WithAlpha(0.3f + 0.12f * Mathf.Sin(t * 6f)), 7);
            float tw = 0.9f + 0.5f * Mathf.Sin(t * 9f);
            MsGlow(tip.x, tip.y, tip.z, tw, tw, tw, Rgba.White);
            if (warn || dash)
                MsGlow(tip.x, tip.y, tip.z, 3f, 3f, 3f, rim.WithAlpha(0.5f));
            MsDuelGhosts(m, t);
        }

        /// The Masquerade's silhouettes round him.
        void MsDuelGhosts(MaestroPose m, float t)
        {
            for (int k = 0; k < 3 && m.Ghosts > 0f; k++)
                MsShape(MsRound(MathX.Pi + (k - 1) * 1.9f, 50f + 14f * m.Ghosts, 0f), m.Ghosts * (0.3f + 0.25f * Mathf.Sin(t * 22f + k * 2.1f)));
        }

        /// A violet shape of the Duelist at `at`: a cape's outline and a mask, `a` how strongly it shows.
        void MsShape(Vector3 at, float a)
        {
            Rgba v = DuelViolet.WithAlpha(Mathf.Clamp01(a));
            msFo = at;
            MsO(0f, 2f, 11f, 13f); MsO(0f, 18f, 7f, 9f); MsO(0f, 30f, 7f, 10f); MsO(0f, 36f, 3f, 4f);
            MsLathe(v, 12, 0, 0f, 0f, 0f, false);
            MsGlow(0f, 0f, 42f, 6f, 5.6f, 6.6f, v);
            MsGlow(3f, 0f, 42f, 4.4f, 4.6f, 6f, DuelMask.WithAlpha(Mathf.Clamp01(a * 1.4f)));
            msFo = Vector3.zero;
        }

        // ---- the Singularity ----

        /// Which way the camera lies from a body point `c`: `right` and `up` across the screen, `to` toward it.
        void MsScreen(Vector3 c, out Vector3 right, out Vector3 up, out Vector3 to)
        {
            Vector3 w = pvCam - MsW(c);
            to = new Vector3(w.x * mDir.X + w.y * mDir.Y, w.x * mSide.X + w.y * mSide.Y, w.z).normalized;
            right = Vector3.Cross(to, Vector3.forward).normalized;
            if (new V2(right.x, 0f).X * mDir.X + right.y * mSide.X < 0f)                          // (the world's x runs right across the screen)
                right = -right;
            up = Vector3.Cross(right, to).normalized;
            if (up.z < 0f)
                up = -up;
        }

        /// A lensed black hole of radius `R` at `c`: a black ball, the photon ring round it, its disc of light and the far half of it bent up
        /// over the top; `clumps` hot clumps ride the disc.
        void MsLensed(Vector3 c, float R, int heat, float spin, float tilt, int clumps)
        {
            MsScreen(c, out Vector3 right, out Vector3 up, out Vector3 to);
            Rgba mid = SingHeatCol(heat), hot = SingHot;
            float outR = R * (heat == 0 ? 2f : heat == 1 ? 2.35f : 2.15f);
            Vector3 u = right * Mathf.Cos(tilt) - up * Mathf.Sin(tilt), v = (to * 0.94f + (up * Mathf.Cos(tilt) + right * Mathf.Sin(tilt)) * -0.34f).normalized;
            MsGlow(c.x, c.y, c.z, R * 0.96f, R * 0.96f, R * 0.96f, new Rgba(0.01f, 0f, 0.03f));
            for (int q = 0; q < 4; q++)                                                            // the disc, brightest where it turns toward you
            {
                float a0 = q * 1.571f, l = 1f - 0.3f * (1f + Mathf.Cos(a0 + 0.785f - spin));
                MsBand(c, u, v, R * 1.1f, R * 1.42f, hot.WithAlpha(0.35f + 0.65f * l), a0, 1.6f);
                MsBand(c, u, v, R * 1.4f, R * 1.72f, hot.Mix(mid, 0.6f).WithAlpha(0.2f + 0.6f * l), a0, 1.6f);
                MsBand(c, u, v, R * 1.7f, outR, mid.WithAlpha(0.1f + 0.35f * l), a0, 1.6f);
            }
            Vector3 near = c + to * (R * 0.2f);
            m3Bias = 1f;
            for (int q = 0; q < 2; q++)
            {
                MsBand(near, right, up, R * 0.93f, R * 1.02f, hot, q * MathX.Pi, MathX.Pi);           // the photon ring
                MsBand(near, right, up, R * 1.05f, R * 1.1f, mid.WithAlpha(0.6f), q * MathX.Pi, MathX.Pi);
            }
            m3Bias = -1f;
            Vector3 u2 = right * Mathf.Cos(tilt) - up * Mathf.Sin(tilt), v2 = up * Mathf.Cos(tilt) + right * Mathf.Sin(tilt);
            MsBand(c, u2, v2, R * 1.08f, R * 1.3f, hot.WithAlpha(0.7f), 0.15f, MathX.Pi - 0.3f);         // the far half, bent up over the top
            MsBand(c, u2, v2, R * 1.28f, R * 1.48f, mid.WithAlpha(0.45f), 0.3f, MathX.Pi - 0.6f);
            m3Bias = 0f;
            for (int k = 0; k < clumps; k++)
            {
                float a = spin * 1.6f + k * MathX.Tau / clumps * 0.9f, rr = R * (1.24f + 0.13f * (k % 3)), s = R * 0.09f;
                Vector3 p = c + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * rr;
                MsGlow(p.x, p.y, p.z, s, s, s, Rgba.White.Mix(hot, 0.4f));
            }
        }

        void MsSingularity(Enemy e, Rgba col, float t)
        {
            if (BmSingularity(e, t))  // (OmenBlender.cs)
                return;
            int heat = SingHeat(e);
            Vector3 c = V3(0f, 0f, 27f + Mathf.Sin(t * 1.3f) * 1.4f);
            float spin = t * (e.Phase == Game.SingPull ? 2.2f : 0.7f);
            MsGlow(c.x, c.y, c.z, 30f, 30f, 30f, SingHeatCol(heat).WithAlpha(0.1f + 0.03f * heat));
            MsLensed(c, 19f, heat, spin, 0.35f * Mathf.Sin(t * 0.25f) - 0.25f, 7);
            for (int k = 0; k < 5; k++)                                                                // rocks falling round it
            {
                float a = t * (0.5f + 0.08f * k) + k * 1.3f, rr = 34f + 4f * (k % 3), s = 1.8f + 0.7f * (k % 2);
                MsRock(MsRound(a, rr, c.z + 9f * Mathf.Sin(a + k)), s, s, s, k + 2, new Rgba(0.3f, 0.25f, 0.38f), 5);
            }
            if (heat == 2)                                                                              // torn: a streamer pulled off the band
                for (int k = 0; k < 10; k++)
                {
                    Vector3 p = MsRound(t * 1.3f + k * 0.18f, 42f + k * 2.2f, c.z);
                    MsGlow(p.x, p.y, p.z, 2.6f - k * 0.2f, 2.6f - k * 0.2f, 2.6f - k * 0.2f, SingRed.WithAlpha(0.8f - k * 0.06f));
                }
        }

        /// A shard of the Split, a Gravity Well or a Cage Well: a small one, its disc tilted its own way.
        void MsSingSmall(Enemy e, Rgba col, float t)
        {
            bool shard = e.Type == EnemyType.SingularityShard, cage = e.Type == EnemyType.CageWell;
            int heat = !shard ? SingHeatNow() : game.Enemies.TryGetValue(e.ParentId, out var core) ? SingHeat(core) : 2;
            float spin = t * (shard ? 1.8f : cage ? 2.6f : 1.4f) + e.Id, tilt = shard ? e.Ang * 1.1f + 0.4f * Mathf.Sin(t * 0.6f + e.Id) : e.Id * 1.3f + 0.3f * Mathf.Sin(t * 0.5f + e.Id);
            Vector3 c = V3(0f, 0f, 26f + Mathf.Sin(t * 2f + e.Id) * 1.4f);
            MsGlow(c.x, c.y, c.z, 27f, 27f, 27f, SingHeatCol(heat).WithAlpha(0.1f));
            MsLensed(c, 17f, heat, spin, tilt, cage ? 2 : 3);
        }

        // ---- the Eclipse ----

        /// The Eclipse: a bright sun with red prominences looping off it, and the moon a step further across its face each phase, covering it at
        /// Totality but for a burning ring and the diamond on its far edge.
        void MsEclipse(Enemy e, Rgba col, float t)
        {
            if (BmEclipse(e, t))  // (OmenBlender.cs)
                return;
            var s = e.Eclipse;
            int stage = EclipseStageOf(e);
            float swell = EclipseSwell(e), cover = Mathf.Clamp01(stage / 5f), R = 20f * (1f + 0.08f * swell);
            Vector3 c = V3(0f, 0f, 30f + Mathf.Sin(t * 1.1f) * 1.2f);
            Rgba tint = stage == 2 ? UmbraViolet : stage >= 5 ? TotalityRed : SunWhite, body = stage >= 5 ? new Rgba(1f, 0.55f, 0.45f) : SunGold;
            MsScreen(c, out Vector3 right, out Vector3 up, out Vector3 to);
            m3Bias = -6f;
            for (int k = 0; k < 12; k++)                                                               // the corona's streamers
            {
                float a = MathX.Tau * k / 12f + t * 0.06f + CoronaHash(k) * 0.4f, len = R * (0.45f + 0.75f * CoronaHash(k + 7)) * (1f + 0.12f * Mathf.Sin(t * 1.4f + k * 2.1f)) * (1f + 0.6f * swell) * (0.8f + 0.12f * stage);
                Vector3 d = right * Mathf.Cos(a) + up * Mathf.Sin(a);
                MsSpike(c + d * (R * 0.8f), c + d * (R + len), R * 0.3f, tint.WithAlpha(0.3f), 6);
                MsSpike(c + d * (R * 0.8f), c + d * (R + len * 0.7f), R * 0.15f, tint.WithAlpha(0.55f), 5);
            }
            MsGlow(c.x, c.y, c.z, R * 1.3f, R * 1.3f, R * 1.3f, body.WithAlpha(0.22f + 0.2f * swell));
            m3Bias = 0f;
            MsGlow(c.x, c.y, c.z, R, R, R, body);
            m3Bias = 1f;
            Vector3 face = c + to * (R * 0.42f);
            MsGlow(face.x, face.y, face.z, R * 0.82f, R * 0.82f, R * 0.82f, SunWhite);
            for (int k = 0; k < 3 + stage; k++)                                                        // prominences looping off the rim
            {
                float a = MathX.Tau * CoronaHash(k + 30) + t * 0.1f, lr = 3f + 3f * CoronaHash(k + 40) + Mathf.Sin(t * 3f + k);
                Vector3 d = right * Mathf.Cos(a) + up * Mathf.Sin(a), q = up * Mathf.Cos(a) - right * Mathf.Sin(a), at = c + d * (R * 1.0f);
                for (int i = 0; i < 6; i++)
                {
                    float b0 = -1.571f + i * 0.5236f, b1 = b0 + 0.5236f;
                    MsLimb(at + (d * Mathf.Cos(b0) + q * Mathf.Sin(b0)) * lr, at + (d * Mathf.Cos(b1) + q * Mathf.Sin(b1)) * lr, 0.9f, 0.9f, new Rgba(1f, 0.3f, 0.25f), 5);
                }
            }
            // the moon, nearer you than the sun
            float away = R * 2.05f * (1f - cover) * (1f - cover * 0.15f);
            Vector3 moon = c + to * (R * 1.15f) + (right * EclipseCoverDir.X - up * EclipseCoverDir.Y) * away;
            float mr = R * 0.93f;
            m3Bias = 6f;
            msGloss = 0.2f;
            MsBlob(moon.x, moon.y, moon.z, mr, mr, mr, new Rgba(0.09f, 0.09f, 0.13f));
            m3Bias = 7f;
            for (int k = 0; k < 5 && msSeg >= 0.6f; k++)                                                   // its craters
            {
                float a = k * 2.2f + 0.7f, rr = mr * (0.3f + 0.13f * k);
                Vector3 n = ((right * Mathf.Cos(a) + up * Mathf.Sin(a)) * rr + to * Mathf.Sqrt(Mathf.Max(0f, mr * mr - rr * rr))) / mr, x = Vector3.Cross(n, up).normalized;
                MsBlob(moon + n * (mr - 0.3f), n, x, Vector3.Cross(n, x), 0.6f, mr * 0.13f, mr * 0.13f, new Rgba(0.05f, 0.05f, 0.08f));
            }
            MsDiamond(c, R, stage, cover, swell, t);
            m3Bias = 0f;
        }

        /// The ring of fire round the moon once it's over halfway across, and the diamond on its far edge.
        void MsDiamond(Vector3 c, float R, int stage, float cover, float swell, float t)
        {
            if (cover <= 0.5f)
                return;
            MsScreen(c, out Vector3 right, out Vector3 up, out Vector3 to);
            Rgba fire = (stage >= 5 ? TotalityRed : SunWhite).Mix(Rgba.White, 0.25f);
            for (int q = 0; q < 2; q++)
                MsBand(c + to * (R * 0.4f), right, up, R * 0.98f, R * 1.07f, fire.WithAlpha(0.5f + 0.5f * cover), q * MathX.Pi, MathX.Pi);
            m3Bias = 10f;
            Vector3 bead = c + to * (R * 0.5f) - (right * EclipseCoverDir.X - up * EclipseCoverDir.Y) * (R * 1.02f);
            float bl = (stage >= 5 ? 13f : 9f) * (1f + 0.25f * Mathf.Sin(t * 7f)) + swell * 14f;
            MsGlow(bead.x, bead.y, bead.z, 3f, 3f, 3f, Rgba.White);
            MsGlow(bead.x, bead.y, bead.z, 8f, 8f, 8f, SunWhite.WithAlpha(0.3f));
            for (int k = 0; k < 4; k++)
                MsSpike(bead, bead + (k < 2 ? right : up) * ((k & 1) == 0 ? bl : -bl), 1.1f, SunWhite, 5);
        }

        // ---- the Gatekeeper ----

        /// Its charge's line on the floor, and the glow it stands in.
        void MsGateTells(Enemy e, V2 pos, float r, float t)
        {
            bool enraged = e.MaxHp > 0f && e.Hp < e.MaxHp * 0.5f;
            GlowDisc(pos, r * 2.2f, enraged ? new Rgba(1f, 0.35f, 0.2f) : e.Def.Color, enraged ? 0.35f : 0.18f);
            if (e.Phase != 1)
                return;
            V2 end = pos + V2.FromAngle(e.Facing) * (Game.GateDash * Game.GateDashTime + r);
            Line(pos, end, 10f, new Rgba(1f, 0.3f, 0.2f, 0.18f + 0.06f * Mathf.Sin(t * 30f)));
            Line(pos, end, 2f, new Rgba(1f, 0.4f, 0.3f, 0.8f));
        }

        /// The Gatekeeper: a vault door on legs, eight-sided and riveted, a burning keyhole for an eye, its gate's bars turning round it.
        /// It leans back before its charge, then runs you down door first.
        void MsGatekeeper(Enemy e, Rgba col, float t)
        {
            bool enraged = e.MaxHp > 0f && e.Hp < e.MaxHp * 0.5f, wind = e.Phase == 1, dash = e.Phase == 2;
            Rgba bronze = new Rgba(0.62f, 0.43f, 0.25f), dark = bronze.Darkened(0.4f), brass = new Rgba(0.9f, 0.74f, 0.45f), iron = new Rgba(0.2f, 0.17f, 0.17f), glow = enraged ? new Rgba(1f, 0.3f, 0.2f) : e.Def.Color;
            float b = MsLegs(e, 15f, 8f, 5f, dark, bronze, iron, 8f), lean = wind ? -0.3f : dash ? 0.4f : 0f;
            msGloss = 0.8f;
            // the door: its z looks out of the front
            MsPart(V3(-2f, 0f, 29f + b), 1.571f + lean);
            float turn = MathX.Pi / 8f;
            MsO(0f, -7f, 15f, 15f); MsO(0f, -5f, 18.6f, 18.6f); MsO(0f, 5f, 18.6f, 18.6f); MsO(0f, 7f, 17f, 17f); MsLathe(bronze, 0, 8, 0f, turn);
            m3Bias = 1f;
            MsO(0f, 6f, 14.4f, 14.4f); MsO(0f, 8.6f, 13.6f, 13.6f); MsLathe(dark, 0, 8, 0f, turn);
            m3Bias = 2f;
            for (int i = 0; i < 8; i++)
            {
                Vector3 p = MsRound(i * 0.785f, 15.6f, 7.4f), q = MsRound(i * 0.785f + turn, 13f, 9f);
                MsBlob(p.x, p.y, p.z, 1.3f, 1.3f, 1f, brass);                                                // rivets
                if (i % 2 == 0)
                    MsLimb(MsRound(i * 0.785f + turn, 8f, 9f), q, 1.1f, 1.1f, bronze, 6);                       // the bolts holding it shut
            }
            // the keyhole eye
            m3Bias = 3f;
            MsO(0f, 8.4f, 7.4f, 7.4f); MsO(0f, 10.6f, 6.6f, 6.6f); MsLathe(brass, 14);
            m3Bias = 5f;
            MsBlob(0f, 0f, 10.4f, 5.8f, 5.8f, 0.8f, iron);
            m3Bias = 7f;
            float pulse = 1f + 0.08f * Mathf.Sin(t * 4f);
            MsGlow(-0.6f, 0f, 11.2f, 3.9f * pulse, 3.9f * pulse, 0.6f, glow);
            m3Bias = 9f;
            MsGlow(-1f, 0f, 12f, 1.6f, 1.6f, 0.4f, iron);
            MsLimb(V3(-0.6f, 0f, 12f), V3(4f, 0f, 12f), 0.7f, 1.5f, iron, 6);
            m3Bias = 0f;
            Vector3 mid = MsAt(Vector3.zero);
            MsWhole();
            MsGlow(mid.x + 11f, mid.y, mid.z, 5f, 8f, 8f, glow.WithAlpha(0.22f));
            for (int s = -1; s <= 1; s += 2)                                                                  // its arms: chained iron fists
            {
                Vector3 sh = mid + V3(-1f, s * 18.4f, 4f), h = dash ? mid + V3(18f, s * 14f, -6f) : wind ? mid + V3(-10f, s * 23f, -6f) : mid + V3(9f, s * 23f, -11f + Mathf.Sin(t * 2f + s));
                MsBlob(sh.x, sh.y, sh.z, 5f, 4.4f, 5f, bronze);
                MsArm(sh, h, V3(-0.3f, s, -0.4f), 22f, 3.4f, 3.2f, 3.4f, dark, iron);
                MsBox(h.x, h.y, h.z, 4.4f, 4f, 4.2f, 1.4f, bronze);
                m3Bias = 1f;
                MsBox(h.x + 3.6f, h.y, h.z, 1.4f, 3.4f, 2.6f, 0.6f, brass);
                m3Bias = 0f;
            }
            // the gate's bars, turning round it
            float spin = -t * (enraged ? 1.2f : 0.5f), rr = 29f;
            for (int i = 0; i < 8; i++)
            {
                float a = MathX.Tau * i / 8f + spin;
                Vector3 lo = MsRound(a, rr, 3f), hi = MsRound(a, rr, 25f + b);
                MsLimb(lo, hi, 1f, 1f, glow.Mix(iron, 0.25f), 6);
                MsSpike(hi, hi + V3(0f, 0f, 5f), 1.7f, glow, 5);
                MsLimb(MsRound(a, rr, 7f), MsRound(a + 0.785f, rr, 7f), 0.7f, 0.7f, glow.Mix(iron, 0.4f), 5);
                MsLimb(MsRound(a, rr, 21f + b), MsRound(a + 0.785f, rr, 21f + b), 0.7f, 0.7f, glow.Mix(iron, 0.4f), 5);
            }
            for (int k = 1; k <= 3 && dash; k++)                                                                 // where it just was
                MsGlow(-k * 15f, 0f, 27f, 5f, 17f - 2f * k, 17f - 2f * k, glow.WithAlpha(0.3f / k));
        }
    }
}
