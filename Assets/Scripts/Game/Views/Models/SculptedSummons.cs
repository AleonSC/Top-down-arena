using UnityEngine;

namespace Arena
{
    /// More minions as sculpted figures (SculptedMinions.cs): the golems, the skeletons and the Bone Colossus, the Engineer's robots, the
    /// ninja's clones, and those that wear an enemy's figure (the Warden's Guard, a Thrall, the Masked Double).
    public partial class ArenaApp
    {
        readonly Player msDouble = new Player();  // (what a clone copies)

        void MsSummon(Minion m, Enemy e, float t)
        {
            switch (m.Kind)
            {
                case MinionKind.Golem: case MinionKind.Titan: MsTitan(m, e, t); break;
                case MinionKind.StoneSentinel:
                {
                    float w = Mathf.Sin(Mathf.Clamp01(m.Wind) * Mathf.PI * 0.5f);
                    MsGolem(e, Stone, V3(7f + w * 4f, 23f, 15f + w * 16f), V3(7f + w * 4f, -23f, 15f + w * 16f), w * 0.8f, t);
                    break;
                }
                case MinionKind.SkeletonGuard:
                    if (Game.IsColossus(m)) MsBoneColossus(m, t);
                    else MsSkeleton(m, t);
                    break;
                case MinionKind.AssaultBot: case MinionKind.TankBot: case MinionKind.MedicBot: MsBot(m, e, t); break;
                case MinionKind.WardenGuard: case MinionKind.Thrall: case MinionKind.MaskedDouble: MsLookOf(e.Type)?.Draw(e, e.Def.Color, t); break;
                case MinionKind.ShadowClone: MsCopy(m, 2, InkEcho.Darkened(0.35f), 0.62f, t); break;
                case MinionKind.ShadowCloneWall: MsCopy(m, 2, CwCyan.Mix(CwBody, 0.45f), 0.7f, t); break;
                case MinionKind.CloneMedic: MsCopy(m, 1, ScmRobe.Mix(Game.ScmJade, 0.2f), 0.45f, t); break;
                case MinionKind.WailingSpirit: MsWailer(m, t); break;
                case MinionKind.Echo: MsLittleEclipse(m, t); break;
                default: MsFamiliar(m, e, t); break;  // SculptedFamiliars.cs
            }
        }

        /// A titan of runestone: the quarry's golem in slate with cold light in its cracks, its fists rising and coming down on `Wind`.
        void MsTitan(Minion m, Enemy e, float t)
        {
            MsWalk(e, out float swing, out float amt, out V2 mv);
            StLife(MnOf(m, t), m.Id, t);  // (its breath, its look, a blow taken: AbilityStones.cs)
            MsTitanBody(swing, amt, mv, m.Wind);
            StLife(null, 0, t);
        }

        /// (the Stone Colossus too: SculptedForms.cs) `w`: the slam, wound up to 0.5 and down by 0.62.
        void MsTitanBody(float swing, float amt, V2 mv, float w)
        {
            if (BmTitanBody(swing, amt, mv, w))  // (its Blender model: AbilityStones.cs)
                return;
            float k = swing * amt * 7f, up = w <= 0f ? 0f : w < 0.5f ? TEase(w / 0.5f) : Mathf.Clamp01(1f - (w - 0.5f) / 0.12f), slam = w >= 0.5f ? Mathf.Clamp01((w - 0.5f) / 0.12f) * Mathf.Clamp01((1f - w) / 0.3f) : 0f;
            Vector3 rest = V3(8f, 23f, 15f), high = V3(4f, 13f, 60f), low = V3(28f, 10f, 5f);
            Vector3 h = Vector3.Lerp(Vector3.Lerp(rest, high, up), low, slam), r = h + V3(-k * (1f - up), 0f, 0f), l = V3(h.x + k * (1f - up), -h.y, h.z);
            MsGolemBody(swing, amt, mv, TitanBase.Mix(TitanLite, 0.35f), r, l, 0f, TitanGlow);
            m3Bias = 3f;
            for (int s = -1; s <= 1; s += 2)                                                                                       // a rune on each fist and shoulder
            {
                Vector3 f = s > 0 ? r : l;
                MsVein(f + V3(5.6f, -2.4f, 3f), f + V3(6.4f, 2.4f, -1f), 0.45f, TitanGlow); MsVein(f + V3(6.4f, 2.4f, 3f), f + V3(6.6f, 0f, -3f), 0.4f, TitanGlow);
                MsVein(V3(4f, s * 15f, 43.4f), V3(-4f, s * 20f, 42f), 0.45f, TitanGlow);
            }
            m3Bias = 0f;
        }

        // --- Bones ------------------------------------------------------------------------------------------------------

        /// A skeleton of about 30 tall: ribs round a soul spark, a scapula for a buckler, a rib for a blade that slashes across on `Wind`.
        void MsSkeleton(Minion m, float t)
        {
            var v = SkelViewOf(m, t);
            float st = Mathf.Sin(v.Phase), run = v.Run, w = m.Wind, b = Mathf.Abs(st) * run * 0.8f;
            int trim = m.Id % 3;
            msGloss = 0.25f;
            for (int s = -1; s <= 1; s += 2)
            {
                float k = st * s * 4.4f * run;
                Vector3 hip = V3(-1f, s * 2.2f, 11.4f + b), foot = V3(k, s * 2.8f, 0.9f + Mathf.Max(0f, k) * 0.3f), knee = Vector3.Lerp(hip, foot, 0.5f) + V3(1.4f, 0f, 0f);
                MsLimb(hip, knee, 0.9f, 0.7f, OssuBone, 6); MsLimb(knee, foot, 0.75f, 0.6f, OssuBone2, 6);
                MsBlob(knee.x, knee.y, knee.z, 1.1f, 1.1f, 1.1f, OssuBone); MsBlob(foot.x + 1.2f, foot.y, 0.8f, 2.2f, 1.1f, 0.8f, OssuBone2);
            }
            MsBlob(-1f, 0f, 12f + b, 2f, 3.4f, 1.6f, OssuBone2);
            for (int k = 0; k < 5; k++)
                MsBlob(-1f + k * 0.12f, 0f, 13.6f + k * 1.9f + b, 1f, 1f, 0.9f, OssuBone);
            MsGlow(0.8f, 0f, 18.6f + b, 1.5f, 1.5f, 1.5f, OssuSoulHot);
            for (int k = 0; k < 4; k++)
                for (int s = -1; s <= 1; s += 2)
                {
                    float z = 21.6f - k * 1.8f + b, o = 4.4f - k * 0.4f;
                    MsLimb(V3(-0.8f, 0f, z), V3(0f, s * o, z - 0.4f), 0.55f, 0.55f, OssuBone, 5); MsLimb(V3(0f, s * o, z - 0.4f), V3(3.2f, s * o * 0.45f, z - 1f), 0.55f, 0.45f, OssuBone, 5);
                }
            MsLimb(V3(0f, -5.4f, 23f + b), V3(0f, 5.4f, 23f + b), 0.8f, 0.8f, OssuBone, 6);
            Vector3 lh = V3(6f, -6.4f - st * 0.6f * run, 16f + b);
            MsArm(V3(0f, -5.4f, 23f + b), lh, V3(-0.5f, -0.6f, -0.6f), 11f, 0.8f, 0.7f, 0.8f, OssuBone, OssuBone2);
            m3Bias = 1f;
            MsPart(lh + V3(1.6f, -0.6f, 0f), 0f, -0.25f);
            MsBlob(0f, 0f, 0f, 0.9f, 4.2f, 5.4f, OssuBone2); m3Bias = 2f; MsLimb(V3(0.8f, 0f, 4f), V3(0.8f, 0f, -4f), 0.7f, 0.5f, OssuBone, 5);
            MsWhole();
            m3Bias = 0f;
            float a = w > 0f ? Mathf.Lerp(1.4f, -1.2f, ClubEase(Mathf.Clamp01(w / 0.55f))) : 0.35f + st * 0.04f;
            Vector3 d = V3(Mathf.Cos(a), Mathf.Sin(a), w > 0f ? 0.05f : 0.55f).normalized, h = V3(3f + Mathf.Cos(a) * 5.5f, 5.4f + Mathf.Sin(a) * 3.5f, 17f + b);
            MsArm(V3(0f, 5.4f, 23f + b), h, V3(-0.4f, 0.7f, -0.6f), 11f, 0.8f, 0.7f, 0.8f, OssuBone, OssuBone2);
            MsLimb(h - d * 1.6f, h + d * 1.8f, 0.9f, 1f, OssuRust, 6);
            MsLimb(h + d * 1.8f, h + d * 9f, 1.3f, 1.1f, OssuBone, 6); MsSpike(h + d * 9f, h + d * 16f + V3(0f, 0f, 0.8f), 1.1f, OssuBone, 6);
            MsPart(V3(1f, 0f, 28f + b), 0.08f);
            MsSkullOf(1f, trim == 1, t);
            MsWhole();
            if (trim == 2)                                                                                                          // a tattered hood trailing behind
                for (int s = -1; s <= 1; s += 2)
                {
                    MsE(V3(2.6f, 0f, 33.4f + b), V3(3f, s * 4.6f, 28f + b)); MsE(V3(-2f, 0f, 33f + b), V3(-1.4f, s * 5f, 25f + b)); MsE(V3(-5f, 0f, 28f + b), V3(-3.6f, s * 5f, 21f + b)); MsE(V3(-7.4f - st * run, 0f, 18f + b), V3(-6.4f - st * run, s * 3.4f, 13f + b));
                    MsSheet(OssuCloth);
                }
        }

        /// A skull at the part's place, looking along x: sockets with soul fire in them, a jaw of teeth; `iron` a rusted half-helm.
        void MsSkullOf(float s, bool iron, float t)
        {
            MsBlob(-0.4f * s, 0f, 0.8f * s, 4.4f * s, 4f * s, 4f * s, OssuBone);
            MsBlob(2.2f * s, 0f, -2.6f * s, 2.4f * s, 2.6f * s, 1.5f * s, OssuBone2);
            m3Bias += 1.4f;
            for (int k = -1; k <= 1; k += 2)
            {
                MsBlob(3f * s, k * 1.6f * s, 0.4f * s, 1.1f * s, 1.25f * s, 1.3f * s, OssuSock);
                m3Bias += 1f; MsGlow(3.9f * s, k * 1.6f * s, 0.4f * s, 0.55f * s, 0.75f * s, 0.75f * s, OssuSoulHot); m3Bias -= 1f;
            }
            for (int k = -1; k <= 1; k++)
                MsBox(4f * s, k * 1.1f * s, -1.8f * s, 0.4f * s, 0.42f * s, 0.7f * s, 0.15f * s, OssuTooth);
            if (iron)
            {
                MsBlob(-0.8f * s, 0f, 2.4f * s, 4.6f * s, 4.4f * s, 3.2f * s, OssuIron);
                MsLimb(V3(2.6f * s, -3.4f * s, 2f * s), V3(2.6f * s, 3.4f * s, 2f * s), 0.7f * s, 0.7f * s, OssuRust, 5);
            }
            m3Bias -= 1.4f;
        }

        /// The Bone Colossus: a hunched giant of bones, a soul burning in its ribs, skulls for shoulders, a horned skull; its right fist slams.
        void MsBoneColossus(Minion m, float t)
        {
            var v = SkelViewOf(m, t);
            float st = Mathf.Sin(v.Phase * 0.7f), run = v.Run, w = m.Wind, b = Mathf.Abs(st) * run * 1.6f, pulse = Mathf.Sin(t * 5f);
            const float windFrac = Game.ColossusWind / (Game.ColossusWind + Game.ColossusFollow);
            msGloss = 0.2f;
            for (int s = -1; s <= 1; s += 2)
            {
                float k = st * s * 7f * run;
                Vector3 hip = V3(-8f, s * 7f, 22f + b), foot = V3(-3f + k, s * 10f, 2f + Mathf.Max(0f, k) * 0.4f), knee = Vector3.Lerp(hip, foot, 0.5f) + V3(4f, s * 1.5f, 1f);
                MsLimb(hip, knee, 3.4f, 2.6f, OssuBone, 8); MsLimb(knee, foot, 2.8f, 2.4f, OssuBone2, 8);
                MsBlob(knee.x, knee.y, knee.z, 3.6f, 3.6f, 3.6f, OssuBone); MsBlob(foot.x + 3f, foot.y, 2f, 6f, 3.8f, 2.2f, OssuBone2);
            }
            MsBlob(-8f, 0f, 23f + b, 5f, 9f, 5f, OssuBone3);
            for (int i = 0; i < 6; i++)                                                                                                          // the spine, and plates down it
            {
                Vector3 p = V3(-9f + i * 1.7f, 0f, 27f + i * 4.6f + b);
                MsBlob(p.x, 0f, p.z, 2.8f, 2.8f, 2.6f, OssuBone);
                MsSpike(p + V3(-1f, 0f, 0f), p + V3(-8.4f, 0f, 3f), 1.8f, OssuBone2, 6);
            }
            float tail = Mathf.Sin(t * 2.6f + m.Id) * 5f;
            MsLimb(V3(-11f, 0f, 21f + b), V3(-22f, tail * 0.4f, 14f + b), 3f, 2.2f, OssuBone2, 7); MsSpike(V3(-22f, tail * 0.4f, 14f + b), V3(-34f, tail, 9f), 2.4f, OssuBone, 7);
            MsGlow(2f, 0f, 41f + b, 5.4f + pulse * 0.6f, 5.4f + pulse * 0.6f, 6f + pulse * 0.6f, OssuSoulHot);
            MsGlow(2f, 0f, 41f + b, 9.6f, 9.6f, 10f, OssuSoul.WithAlpha(0.28f + 0.06f * pulse));
            for (int i = 0; i < 5; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    float z = 51f - i * 4.4f + b, o = 14f - i * 1.1f;
                    MsLimb(V3(-3f - i, 0f, z), V3(-1f, s * o, z - 1f), 1.6f, 1.6f, OssuBone, 6); MsLimb(V3(-1f, s * o, z - 1f), V3(11f - i, s * o * 0.62f, z - 2.4f), 1.6f, 1.4f, OssuBone, 6); MsSpike(V3(11f - i, s * o * 0.62f, z - 2.4f), V3(13.6f - i, s * o * 0.1f, z - 3f), 1.4f, OssuBone, 6);
                }
            for (int s = -1; s <= 1; s += 2)
            {
                float lift = 0f, slam = 0f;
                if (s > 0 && w > 0f)
                {
                    lift = w < windFrac ? ClubEase(w / windFrac) : 1f - ClubEase(Mathf.Clamp01((w - windFrac) / 0.12f));
                    slam = w < windFrac ? 0f : ClubEase(Mathf.Clamp01((w - windFrac) / 0.12f));
                }
                Vector3 sh = V3(0f, s * 17f, 52f + b), h = V3(15f + s * st * 3f * run, s * 21f, 19f + b);
                h = Vector3.Lerp(Vector3.Lerp(h, V3(6f, 20f, 72f), lift), V3(35f, 15f, 6f), slam);
                MsArm(sh, h, V3(-0.6f, s * 0.9f, 0f), 40f, 3.4f, 3f, 3f, OssuBone2, OssuBone);
                MsBlob(h.x, h.y, h.z, 7f, 6.6f, 6.4f, OssuBone);
                for (int j = -1; j <= 1; j++)
                    MsBlob(h.x + 5.6f, h.y + j * 3.8f, h.z + 1f, 2.6f, 2f, 2.4f, OssuBone2);
                MsPart(sh + V3(1.5f, s * 1f, 2.6f), 0.1f, s * 0.3f);                                                                            // a skull on its shoulder
                MsSkullOf(1.8f, false, t);
                MsWhole();
            }
            MsPart(V3(9f, 0f, 60f + b), 0.16f);
            MsSkullOf(2.2f, false, t);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 h0 = V3(-1f, s * 7f, 5f), h1 = V3(-3f, s * 16f, 9f);
                MsLimb(h0, h1, 3f, 2.4f, OssuBone2, 8); MsSpike(h1, V3(4f, s * 21f, 18f), 2.4f, OssuBone, 8);
            }
            MsWhole();
        }

        // --- Robots -----------------------------------------------------------------------------------------------------

        /// One of the Engineer's robots: steel plates on jointed legs, a domed head with a visor, its role's gun; `Wind` past 2 as it's being built.
        void MsBot(Minion m, Enemy e, float t)
        {
            int role = BotRole(m.Kind);
            Rgba c = m.Def.Color, shell = EngSteel.Mix(MWhite, 0.15f), iron = EngIron;
            float build = m.Wind >= 2f ? MathX.Clamp01(m.Wind - 2f) : 1f, recoil = m.Wind < 2f ? m.Wind : 0f, wd = role == 0 ? 1.25f : role == 1 ? 1f : 0.95f;
            MsWalk(e, out float swing, out float amt, out V2 mv);
            msGloss = 0.9f;
            float b = MsStride(swing, amt, mv, 17f, 6.4f * wd, 3.2f * wd, iron, shell, iron);
            for (int s = -1; s <= 1; s += 2)
            {
                m3Bias = 1f; MsBlob(3.4f, s * 6.4f * wd, 10f, 2.6f, 3f, 3f, c); m3Bias = 0f;
            }
            if (build < 0.35f)
                return;
            MsBox(0f, 0f, 17f + b, 5.6f, 7.6f * wd, 3f, 1.4f, iron);
            MsPart(V3(0f, 0f, 27f + b), 0.06f);
            MsBox(0f, 0f, 0f, 8f, 10.4f * wd, 7.4f, 3f, shell);
            m3Bias = 1f;
            MsBox(7.6f, 0f, 1f, 1.2f, 7f * wd, 4.4f, 0.8f, iron);
            m3Bias = 2f;
            MsGlow(8.8f, 0f, 1f, 0.8f, 2.6f, 2.6f, c.Mix(Rgba.White, 0.3f + 0.2f * Mathf.Sin(t * 5f + m.Id)));                      // its core
            for (int s = -1; s <= 1; s += 2)
                MsVein(V3(4f, s * 10.6f * wd, 4f), V3(4f, s * 10.6f * wd, -4f), 0.7f, c);
            m3Bias = 0f;
            MsBox(-9f, 0f, 1f, 3f, 6.4f * wd, 5.6f, 1.2f, iron);
            if (role == 1)
            {
                m3Bias = 1.5f; MsBox(-12.2f, 0f, 1f, 0.5f, 4f, 1.3f, 0.2f, MWhite); MsBox(-12.2f, 0f, 1f, 0.5f, 1.3f, 4f, 0.2f, MWhite); m3Bias = 0f;
            }
            else
                for (int s = -1; s <= 1; s += 2)
                    MsLimb(V3(-9f, s * 4f, 5f), V3(-10f, s * 4f, 10f), 1.6f, 1.3f, EngSteel, 7);                                            // exhausts
            MsWhole();
            if (build < 0.7f)
                return;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 sh = V3(0f, s * 12.6f * wd, 31f + b), h = s > 0 ? V3(13f - recoil * 4f, 9f, 23f + b) : V3(17f - recoil * 4f, -2f, 23f + b);
                if (role == 0)
                    h = V3(13f - recoil * 5f, s * 13f, 22f + b);
                MsBlob(sh.x, sh.y, sh.z, 5f, 4.6f, 4.8f, role == 0 ? c : shell);
                MsArm(sh, h, V3(-0.5f, s * 0.8f, -0.6f), 22f, 2.8f, 2.4f, 2.6f, iron, shell);
                MsBlob(h.x, h.y, h.z, 3f, 3f, 3f, iron);
                if (role != 0)
                    continue;
                MsPart(h + V3(6f, s * 2f, 1f), 0f, -s * 0.2f);                                                                             // the Tank Bot's shields
                MsBox(0f, 0f, 0f, 1.6f, 6.6f, 10f, 1.4f, shell);
                m3Bias = 1.5f; MsBox(1.6f, 0f, 0f, 0.5f, 4.4f, 7f, 0.4f, iron); MsBox(2.2f, 0f, 0f, 0.4f, 1f, 5.4f, 0.3f, c); m3Bias = 0f;
                MsWhole();
            }
            if (role != 0)
            {
                Vector3 g = V3(15f - recoil * 4f, 4f, 24.6f + b);
                MsBox(g.x, g.y, g.z, 7f, 2.8f, 3f, 0.9f, iron);
                MsLimb(g + V3(6f, 0f, 0.6f), g + V3(16f, 0f, 0.6f), 1.8f, 1.6f, EngSteel, 9);
                m3Bias = 1f; MsBox(g.x, g.y, g.z + 3f, 4.6f, 1f, 0.6f, 0.2f, c); m3Bias = 0f;
                MsGlow(g.x + 16.4f, g.y, g.z + 0.6f, 1.2f + recoil * 2f, 1.5f + recoil * 1.5f, 1.5f + recoil * 1.5f, c.Mix(Rgba.White, 0.35f));
            }
            MsPart(V3(1f, 0f, 40f + b), 0.05f);
            MsLimb(V3(0f, 0f, -6f), V3(0f, 0f, -3f), 3f, 3f, iron, 9);
            MsO(0f, -4f, 6f, 6.4f); MsO(0.4f, 0f, 7.4f, 7.4f); MsO(0f, 4f, 6f, 6.2f); MsO(-0.4f, 6.6f, 2.6f, 2.6f); MsLathe(shell, 16);
            m3Bias = 1.6f;
            MsBlob(3.4f, 0f, 0.8f, 4.6f, 5.8f, 2.6f, MsGun);
            m3Bias = 3f;
            MsGlow(6.4f, 0f, 0.9f, 1.8f, 4f, 0.9f, EngCyan);
            m3Bias = 1.6f;
            MsLimb(V3(4.4f, 0f, 5.4f), V3(-5.6f, 0f, 5.4f), 1f, 1f, c, 6);
            for (int s = -1; s <= 1; s += 2)
                MsBlob(-0.4f, s * 7f, 0f, 2.4f, 1.2f, 2.4f, iron);
            m3Bias = 0f;
            MsLimb(V3(-2f, -6f, 4f), V3(-3f, -7f, 12f), 0.5f, 0.4f, EngSteel, 5); MsGlow(-3f, -7f, 12.6f, 1f, 1f, 1f, c);
            MsWhole();
        }

        // --- Spirits and doubles ------------------------------------------------------------------------------------------

        /// A copy of a ninja in one colour.
        void MsCopy(Minion m, int role, Rgba tint, float how, float t)
        {
            var p = msDouble;
            p.Id = -1000 - m.Id;  // (no walk of its own)
            p.Kit = Kit.Ninja;
            p.Role = (Role)role;
            p.Def = Defs.Get(p.Role);
            p.MaxHp = p.Hp = 1f;
            mTintCol = tint; mTintA = how;
            float sw = Mathf.Sin(t * 3f + m.Id * 1.7f);
            MsHero(p, role, m.Kind == MinionKind.ShadowClone ? V3(16f, 9f, 25f) : V3(9f, 9f, 24f + sw), V3(9f, -9f, 24f - sw), true, true, t + m.Id);
            if (m.Kind == MinionKind.ShadowClone)
            {
                mTintA = 0f;
                msGloss = 0.9f;
                MsLimb(V3(14f, 9f, 24f), V3(20f, 9f, 27f), 0.9f, 0.9f, InkEcho.Darkened(0.5f), 6); MsSpike(V3(20f, 9f, 27f), V3(42f, 7f, 36f), 1.4f, InkEcho.Mix(Rgba.White, 0.4f), 5);
            }
        }

        /// A wailing spirit: a skull in cold fire, a ragged tail of it behind, longer in a dive.
        void MsWailer(Minion m, float t)
        {
            bool dive = m.Wind > 0.5f;
            Rgba glow = m.Def.Color, pale = glow.Mix(Rgba.White, 0.45f);
            float z = 22f + Mathf.Sin(t * 3f + m.Id) * 2f, len = dive ? 30f : 18f;
            msGloss = 0.1f;
            for (int k = -2; k <= 2; k++)
            {
                float a = k * 0.5f, w = Mathf.Sin(t * 10f + k * 1.9f + m.Id) * 3f;
                Vector3 p = V3(-3f, Mathf.Sin(a) * 6f, z + Mathf.Cos(a) * 3f - 1f), q = p + V3(-len * 0.5f, w * 0.5f, 1f);
                MsLimb(p, q, 3.6f, 2.6f, glow.WithAlpha(0.75f), 6); MsSpike(q, q + V3(-len * (0.7f - Mathf.Abs(k) * 0.12f), w, dive ? 0f : 3f), 2.6f, glow.WithAlpha(0.6f), 6);
            }
            MsLichSkull(V3(2f, 0f, z), dive ? 0f : 0.15f, 1.05f, pale, t);
            MsWhole();
        }

        /// The Echo: the Eclipse in little, a black disc in a turning crown of gold.
        void MsLittleEclipse(Minion m, float t)
        {
            float z = 26f + Mathf.Sin(t * 2f + m.Id) * 2f, w = Mathf.Clamp01(m.Wind);
            Vector3 c = V3(0f, 0f, z);
            MsScreen(c, out Vector3 right, out Vector3 up, out Vector3 to);
            for (int k = 0; k < 12; k++)
            {
                float a = k * MathX.Tau / 12f + t * 0.7f, len = (k % 2 == 0 ? 9f : 5f) * (1f + 0.25f * Mathf.Sin(t * 5f + k) + w * 0.5f);
                Vector3 d = right * Mathf.Cos(a) + up * Mathf.Sin(a);
                MsSpike(c + d * 8.6f - to * 2f, c + d * (10f + len) - to * 2f, 1.7f, k % 2 == 0 ? SunGold : SunGold.Mix(new Rgba(1f, 0.5f, 0.2f), 0.5f), 5);
            }
            msGloss = 0.6f;
            MsBlob(0f, 0f, z, 9f, 9f, 9f, new Rgba(0.07f, 0.05f, 0.08f));
            m3Bias = 3f;
            MsBand(c + to * 4f, right, up, 8.2f, 9.6f, SunGold.Mix(Rgba.White, 0.3f));
            m3Bias = 0f;
        }
    }
}
