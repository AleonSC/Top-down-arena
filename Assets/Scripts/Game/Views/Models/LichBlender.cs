using UnityEngine;

namespace Arena
{
    /// The Lich made in Blender (Docs/BlenderModels.md; Tools/Blender/lich.py) in the 3D view, in place of the figure built in code (MsLich,
    /// SculptedOmens.cs): the dead king in his cloak, a gesture for each turn of his fight, then the Wraith he sheds it for. His lights take
    /// the phase's colour. He plays the moves animated in Blender (LichMoves.cs); without their file he's posed in code here.
    public partial class ArenaApp
    {
        bool BmLich(Enemy e, int stage, float shed, Rgba glow, float t)
        {
            if (BmBoss("Lich") == null)
                return false;
            bmHot = stage == 0 ? default(Rgba) : glow.WithAlpha(0.9f);
            bool cloaked = stage != (int)LichStage.LastStand || shed >= 0f && shed < LichSplit;
            float strain = stage != (int)LichStage.LastStand ? 0f : shed / LichSplit;
            if (cloaked && LiMoves)
                LiSorcerer(e, stage, glow, strain, t);
            else if (cloaked)
                BmSorcerer(e, stage, glow, strain, t);
            else
            {
                if (LiMoves)
                    LiWraith(e, stage, glow, t);
                else
                    BmWraith(e, stage, glow, t);
                if (shed >= 0f && shed < 1f)
                    BmLichBurst((shed - LichSplit) / (1f - LichSplit), t);
            }
            return true;
        }

        void BmSorcerer(Enemy e, int stage, Rgba glow, float strain, float t)
        {
            var d = e.Lich;
            var turn = d != null ? d.Turn : LichTurn.Rest;
            bool shift = d != null && d.TransT > 0f || strain > 0f, open = d != null && !shift && d.Window > 0f, sweep = d != null && !shift && d.SweepOn > 0;
            float tt = d != null ? d.TurnT : 0f, breath = Mathf.Sin(t * 2.2f), fade = d != null && d.FadeT > 0f ? 1f - Mathf.Clamp01(d.FadeT / 0.5f) : 0f;
            MsWalk(e, out _, out float amt, out V2 mv);
            Vector3 shake = V3(Mathf.Sin(t * 61f), Mathf.Cos(t * 53f), 0f) * (strain > 0f ? 1.7f * strain * strain : shift ? 0.5f : 0f);
            bmRoot = BmBone.Root.Turn(Vector3.zero, 0f, fade * fade * MathX.Tau, 0f, shake + V3(0f, 0f, 1.2f + 1.4f * breath));  // (he whirls away as he blinks)

            // at rest he drifts, staff upright, a flame on his palm; then a gesture for each turn
            float lean = 0.04f + 0.10f * mv.X * amt, twist = 0f, roll = -0.08f * mv.Y * amt, nod = 0.03f * breath, look = 0f, jaw = 0.10f + 0.05f * Mathf.Sin(t * 3.1f), wave = 0.8f, flare = 1f, fire = 1f;
            Vector3 R = V3(9f, -16.6f, 27f + 0.5f * breath), L = V3(10.5f, 15.5f, 34.5f + Mathf.Sin(t * 2.6f)), staff = V3(0.05f, -0.06f, 1f), palm = V3(0.5f, 0.3f, 0.75f), palmUp = V3(-0.7f, 0f, 0.5f);
            bool fist = false;
            if (shift || turn == LichTurn.Spirits || turn == LichTurn.Storm && !open)  // wide open, howling
            {
                float k = shift ? 1f : TEase(tt / 0.4f), q = Mathf.Sin(t * 5f);
                lean = Mathf.Lerp(lean, -0.20f, k); nod = -0.30f * k; jaw = Mathf.Lerp(jaw, 0.55f + 0.06f * Mathf.Sin(t * 27f), k); wave = 2f; flare = 1f + 0.2f * k;
                R = Vector3.Lerp(R, V3(3f, -24f, 38f + q), k); L = Vector3.Lerp(L, V3(3f, 23f, 42f - q), k); palm = V3(0.3f, 0.6f, 0.7f);
            }
            else if (sweep)  // the staff levelled down the beam
            {
                Vector3 a = BmToward(V2.FromAngle(d.SweepA));
                float x = a.x, y = a.y;
                twist = Mathf.Clamp(Mathf.Atan2(y, x), -1.5f, 1.5f) * 0.6f + 0.25f; look = twist * 0.4f - 0.2f; lean = 0.14f; jaw = 0.35f; nod = -0.10f;
                staff = V3(x, y, 0.06f); R = V3(x * 9f + y * 5f, y * 9f - x * 5f, 29f) + shake; L = R + staff * 12f; fist = true; fire = 0f;
            }
            else if (open)  // his phylacteries broken: bowed over the staff, a hand to his chest
            {
                lean = 0.34f + 0.03f * Mathf.Sin(t * 3.4f); nod = 0.24f; jaw = 0.32f; roll = 0.06f * Mathf.Sin(t * 1.7f); fire = 0f; wave = 0.4f;
                R = V3(16f, -13f, 30f); staff = V3(0.14f, 0.04f, 1f); L = V3(14.5f, 5f, 28f); palm = V3(-0.35f, -0.8f, 0.35f); palmUp = V3(-0.9f, 0.3f, 0f);
            }
            else if (turn == LichTurn.Fans)  // the soul thrown from his palm
            {
                float k = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(tt * 4f)), 2f);
                twist = -0.28f * k; lean += 0.12f * k; jaw = 0.2f + 0.2f * k; L = Vector3.Lerp(L, V3(21f, 8f, 33f), k); palm = Vector3.Lerp(palm, V3(0.8f, -0.1f, 0.6f), k); fire = 1f + 0.5f * k;
            }
            else if (turn == LichTurn.Rings)  // the staff raised and struck on the floor
            {
                float k = Mathf.Max(0f, Mathf.Sin(tt * 4f));
                R.z += 9f * k; lean += 0.10f - 0.22f * k; nod -= 0.15f * k; L = V3(6f, 21f, 33f + 4f * k); jaw = 0.15f + 0.2f * k;
            }
            else if (turn == LichTurn.Raise || turn == LichTurn.Hands)  // up, out of the ground
            {
                float k = TEase(tt / 0.5f), q = 1.2f * Mathf.Sin(t * 19f) * k;
                lean -= 0.10f * k; nod = -0.22f * k; jaw = 0.12f + 0.25f * k; wave = 1.6f;
                L = Vector3.Lerp(V3(14f, 15f, 24f), V3(8f, 20f, 52f + q), k); R = Vector3.Lerp(R, V3(7f, -20f, 40f), k); palm = V3(0.5f, 0.1f, 0.8f);
            }
            else if (turn == LichTurn.Prison)  // a fist closed on them
            {
                float k = TEase(tt / 0.5f);
                twist = -0.18f * k; jaw = 0.25f; fist = k > 0.6f; fire = 1f - k; L = Vector3.Lerp(L, V3(18f, 9f, 38f) + V3(Mathf.Sin(t * 41f), Mathf.Cos(t * 37f), 0f) * 0.4f, k); palm = V3(0.5f, -0.1f, 0.85f);
            }
            BmEaseFor(e.Id * 4, t, sweep ? 24f : 14f);
            R = BmEase(0, R); L = BmEase(1, L); staff = BmEase(2, staff); palm = BmEase(3, palm); palmUp = BmEase(4, palmUp);
            Vector3 body = BmEase(5, V3(lean, twist, roll)), face = BmEase(6, V3(nod, look, jaw));
            lean = body.x; twist = body.y; roll = body.z; nod = face.x; look = face.y; jaw = face.z;
            var hips = bmRoot.Turn(V3(0f, 0f, 24f), lean * 0.4f, twist * 0.4f, roll * 0.5f);
            var chest = hips.Turn(V3(0f, 0f, 26f), lean * 0.6f, twist * 0.6f, roll * 0.5f);
            var head = chest.Turn(V3(0.6f, 0f, 43f), nod - lean * 0.4f, look, 0f);
            Vector3 trail = V3(-mv.X, -mv.Y, 0f) * (9f * amt);
            BmCloth("robe", hips, V3(0f, 0f, 28f), trail, wave, t, flare + 0.25f * fade, 0.8f);
            BmHang("chest", chest);
            BmCloth("mantle", chest, V3(0f, 0f, 40f), trail * 0.25f, wave * 0.4f, t, 1f, 0.35f, 0f, 0.3f);

            // his arms: the staff, the open hand
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 sh = chest.At(V3(0f, s * 13.2f, 38.5f)), to = bmRoot.At(s < 0 ? R : L), bend = bmRoot.Way(V3(-0.6f, s * 0.7f, -1f));
                to = BmSleeve("sleeve", sh, to, bend, out Vector3 end);
                float lift = Mathf.Clamp01((to.z - sh.z + 6f) / 16f);
                BmHang(s < 0 ? "padR" : "padL", chest.Turn(V3(0f, s * 8f, 41f), 0f, 0f, s * 0.35f * lift, V3(0f, 0f, 0.8f * lift)), 0.6f);
                if (s < 0 || fist)
                {
                    Vector3 rod = s < 0 || sweep ? bmRoot.Way(staff).normalized : bmRoot.Way(V3(0f, -1f, 0.2f));
                    BmFist("grip", to, end, rod, s, 0.4f);
                    if (s < 0)
                        BmHang("staff", BmBone.Along(to + end * 3.6f, Vector3.Cross(Mathf.Abs(rod.z) > 0.8f ? bmRoot.Y : Vector3.forward, rod), rod), 0.3f);
                    continue;
                }
                Vector3 x = bmRoot.Way(palm).normalized;
                BmHang("open", BmBone.Along(to, x, -bmRoot.Way(palmUp)), 0.4f);
                if (fire > 0.05f)
                    BmHang("flame", BmBone.Along(to + x * 5.5f + V3(0f, 0f, 1.6f), V3(1f, 0.1f * Mathf.Sin(t * 7f), 0.1f * Mathf.Sin(t * 9f)), V3(0.12f * Mathf.Sin(t * 8f), 0.12f * Mathf.Sin(t * 11f), 1f)), 0.8f, fire * (0.95f + 0.08f * Mathf.Sin(t * 13f)));
            }

            BmHang("hood", head, 0.3f);
            BmHang("crown", head, 0.5f);
            Rgba hot = bmHot;
            if (open)
                bmHot = LSocket.WithAlpha(0.55f + 0.3f * Mathf.Sin(t * 9f));  // (their light guttering)
            BmHang("skull", head, 0.5f);
            BmHang("jaw", head.Turn(V3(4.2f, 0f, 47.1f), jaw), 0.4f);
            bmHot = hot;

            BmSouls(3 + stage, open ? 34f : 30f, open ? 0.8f : 1.6f, t);
            if (strain > 0f)
                BmLichSplits(strain, glow, shake);
        }

        /// Rose light splitting his cloak open.
        void BmLichSplits(float strain, Rgba glow, Vector3 shake)
        {
            for (int i = 0; i < 9; i++)
            {
                float a = MathX.Tau * i / 9f + 0.4f;
                MsVein(MsRound(a, 10f, 31f) + shake, MsRound(a + 0.2f, 14f, 18f) + shake, 0.4f + 1.4f * strain, Rgba.White.Mix(glow, 0.3f));
                MsVein(MsRound(a + 0.2f, 14f, 18f) + shake, MsRound(a, 17.5f, 5f) + shake, 0.4f + 1.2f * strain, Rgba.White.Mix(glow, 0.3f));
            }
        }

        /// The souls circling him, a fineness down: `n` of them, `r` out.
        void BmSouls(int n, float r, float speed, float t)
        {
            int lv = bmLv;
            bmLv = Mathf.Min(2, lv + 1);
            if (bmHot.A > 0f)
                bmTint = new Rgba(bmHot.R / 0.5f, bmHot.G, bmHot.B / 0.75f);
            for (int k = 0; k < n; k++)
            {
                float a = t * speed + MathX.Tau * k / n, up = Mathf.Cos(t * 2f + k * 1.9f);
                BmHang("soul", BmBone.Along(MsRound(a, r, 21f + 6f * Mathf.Sin(t * 2f + k * 1.9f)), V3(-Mathf.Sin(a), Mathf.Cos(a), 0.25f * up), V3(-0.3f * Mathf.Cos(a), -0.3f * Mathf.Sin(a), 1f)));
            }
            bmLv = lv;
            bmTint = Rgba.White;
        }

        /// The Final Rite: ribs open round his beating soul, the torn shroud streaming, long clawed arms.
        void BmWraith(Enemy e, int stage, Rgba glow, float t)
        {
            MsWalk(e, out _, out float amt, out V2 mv);
            float beat = Mathf.Max(0f, Mathf.Sin(t * (4f + 2f * stage))), sway = Mathf.Sin(t * 1.9f), howl = Mathf.Max(0f, Mathf.Sin(t * 1.3f));
            bmRoot = BmBone.Root.Turn(Vector3.zero, 0f, 0f, 0f, V3(0f, 0f, 5f + 2f * Mathf.Sin(t * 2.4f)));
            var chest = bmRoot.Turn(V3(0f, 0f, 14f), 0.16f + 0.05f * Mathf.Sin(t * 2.4f), 0.10f * sway, 0.05f * sway);
            var head = chest.Turn(V3(0.6f, 0f, 43f), -0.10f - 0.20f * howl, -0.12f * sway, 0.10f * Mathf.Sin(t * 1.4f));
            BmCloth("shroud", chest, V3(-2f, 0f, 42f), V3(-3f - mv.X * 12f * amt, -mv.Y * 12f * amt, 0f), 2.4f, t, 1f, 0.7f);
            BmHang("cage", chest);
            Vector3 g = chest.At(V3(4.6f, 0f, 28.5f));
            BmHang("gem", BmBone.Along(g, V3(Mathf.Cos(t), Mathf.Sin(t), 0f), Vector3.forward), 0f, 0.9f + 0.22f * beat);
            for (int s = -1; s <= 1; s += 2)
            {
                float reach = Mathf.Sin(t * 2.4f + s * 1.3f), curl = Mathf.Sin(t * 3.7f + s);
                Vector3 to = BmLimb("wupper", "wfore", 13f, 14.5f, chest.At(V3(0f, s * 13.5f, 38.5f)), bmRoot.At(V3(19f + 3f * reach, s * (16f - reach), 29f + 2f * curl)), V3(-0.3f, s, -0.4f), out Vector3 end);
                BmHang(s < 0 ? "clawR" : "clawL", BmBone.Along(to, end + V3(0.5f, -s * 0.1f, 0.25f + 0.2f * curl), V3(0.3f, s * 0.35f, 1f)), 0.3f);
            }
            BmHang("skull", head, 0.5f);
            BmHang("jaw", head.Turn(V3(4.2f, 0f, 47.1f), 0.18f + 0.35f * howl), 0.4f);
            BmHang("crown", head.Turn(V3(1f, 0f, 55f), 0.05f * sway, 0.5f * Mathf.Sin(t * 0.8f), 0.08f, V3(-0.6f, 0f, -3.4f + 0.4f * Mathf.Sin(t * 2.4f + 1f))), 0.5f);  // (loose on the bare skull, turning)
            for (int k = 0; k < stage * 3; k++)  // embers of soul fire streaming off him
            {
                float ph = MathX.Fmod(t * 0.9f + k * 0.37f, 1f), s = 1.9f * (1f - ph);
                MsGlow(-8f - ph * 26f, Mathf.Sin(k * 2.3f) * 13f + Mathf.Sin(t * 3f + k) * 2f, 10f + 26f * TH(k * 1.7f) + ph * 12f, s, s, s, glow);
            }
        }

        /// What flies off him as he sheds the cloak, `v` 0-1 through it: robe, mantle and hood torn away, pauldrons and staff spinning.
        void BmLichBurst(float v, float t)
        {
            float fly = 1f - (1f - v) * (1f - v) * (1f - v), drop = 30f * v * v, a = mAlpha;
            mAlpha *= (1f - v) * (1f - v);
            bmRoot = BmBone.Root;
            BmCloth("robe", BmBone.Root.Turn(V3(0f, 0f, 20f), 0f, 1.5f * fly, 0f, V3(0f, 0f, 6f * fly)), V3(0f, 0f, 28f), V3(0f, 0f, 14f * fly), 3f, t * 2f, 1f + 0.9f * fly, 0f, 16f * fly);
            BmCloth("mantle", BmBone.Root.Turn(V3(0f, 0f, 38f), -0.6f * fly, -1.2f * fly, 0f, V3(-22f * fly, 0f, 12f * fly - drop * 0.4f)), V3(0f, 0f, 40f), V3(0f, 0f, 10f * fly), 3f, t * 2f, 1f + 0.6f * fly, 0f, 8f * fly);
            BmHang("hood", BmBone.Root.Turn(V3(0f, 0f, 48f), -2.4f * fly, 0.6f * fly, 0f, V3(-26f, -6f, 16f) * fly - V3(0f, 0f, drop)));
            for (int s = -1; s <= 1; s += 2)
                BmHang(s < 0 ? "padR" : "padL", BmBone.Root.Turn(V3(0f, s * 13f, 42f), 1.5f * fly, 0f, s * 3.5f * fly, V3(4f, s * 34f, 12f) * fly - V3(0f, 0f, drop)));
            BmHang("staff", BmBone.Root.Turn(Vector3.zero, 2.6f * fly, 0f, 1.2f * fly, V3(12f + 26f * fly, -17f - 24f * fly, 28f + 14f * fly - drop)));
            mAlpha = a;
        }
    }
}
