using UnityEngine;

namespace Arena
{
    /// The Storm Herald's faction, the Squall, made in Blender (Docs/BlenderModels.md; Tools/Blender/squall.py, drawn by BlenderModel.cs) in the
    /// 3D view, in place of the figures built in code (SculptedSquall.cs), with the same sizes, reach and tells: a gunner's vane leans to its
    /// wind's side, a Grounder's shield lights a cell for every shot it grounds, a Pylon's globe swells and its claws open as it fires. F1,
    /// World: Blender Squall switches between the two.
    public partial class ArenaApp
    {
        static bool squallBlenderRead, squallBlender;

        internal static bool SquallBlender
        {
            get
            {
                if (!squallBlenderRead)
                {
                    squallBlenderRead = true;
                    squallBlender = PlayerPrefs.GetInt("squall_blender", 1) != 0;
                }
                return squallBlender;
            }
            set
            {
                squallBlenderRead = true;
                squallBlender = value;
                PlayerPrefs.SetInt("squall_blender", value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        /// The model to pose next; false: none, or switched off (the figure built in code then).
        bool BmSquall(string name)
        {
            bmM = SquallBlender ? BmModel.Get(name) : null;
            if (bmM == null)
                return false;
            bmLv = BossLevel >= 0 ? BossLevel : BmLevel;
            bmTint = Rgba.White; bmHot = default(Rgba); bmRoot = BmBone.Root;
            return true;
        }

        /// A crew member on its legs: its hips (`hip` high, its feet `gap` apart) and its chest over them, leaning by `lean` (nod, turn, tip) and
        /// into its walk, its coat swinging. Where its chest is.
        BmBone BmCrew(Enemy e, float t, float hip, float gap, Vector3 lean, float stride = 9f, bool coat = true)
        {
            MsWalk(e, out float swing, out float amt, out V2 mv);
            float bob = Mathf.Abs(swing) * amt * 1.3f, breath = 0.25f * Mathf.Sin(t * 2.1f + e.Id * 1.3f);
            var hips = BmBone.Root.Turn(V3(0f, 0f, hip), 0.3f * lean.x, 0.4f * lean.y + 0.07f * swing * amt, 0.4f * lean.z + 0.04f * swing * amt, V3(0f, 0f, bob));
            var chest = hips.Turn(V3(0f, 0f, hip + 4f), 0.7f * lean.x + 0.05f * mv.X * amt, 0.6f * lean.y - 0.13f * swing * amt, 0.6f * lean.z - 0.04f * swing * amt, V3(0f, 0f, breath));
            for (int s = -1; s <= 1; s += 2)
            {
                float k = swing * s * stride * amt, high = Mathf.Max(0f, Mathf.Cos(swing * 1.57f)) * (s * swing > 0f ? 3f : 0f) * amt;
                Vector3 foot = V3(mv.X * k, s * gap * 1.15f + mv.Y * k, 4f + high);
                foot = BmLimb("thigh", "shin", 7.5f, 7.5f, hips.At(V3(0f, s * gap, hip - 0.5f)), foot, V3(1f, 0.15f * s, 0f), out _);
                BmHang("boot", BmAt(foot, 0.07f * high, 0.13f * s));
            }
            BmHang("hips", hips);
            if (coat)
                BmCloth("skirt", hips, V3(0f, 0f, hip + 1f), V3(-3f * mv.X, -3f * mv.Y + 1.4f * swing, 0f) * amt, 0.2f + 0.5f * amt, t + e.Id, 1f + 0.05f * amt * Mathf.Abs(swing), 0.7f);
            BmHang("chest", chest);
            return chest;
        }

        /// An arm from the shoulder `sh` (`s`: 1 the left, -1 the right), its glove shut round a rod at `at` that runs along `rod`.
        void BmGrip(BmBone chest, int s, Vector3 sh, Vector3 at, Vector3 rod, float bias = 0.4f)
        {
            Vector3 from = chest.At(V3(sh.x, s * sh.y, sh.z)), to = BmSleeve("sleeve", from, at - (at - from).normalized * 3.2f, V3(-0.5f, s * 0.8f, -0.8f), out Vector3 end);
            BmFist("glove", to, end, rod, s, bias);
        }

        /// The Squall Gunner: its cannon in both hands, the turbine in its throat whirling up and lighting as it winds up; the vane on its back
        /// leans to the side its wind blows from.
        bool BmSquallGunner(Enemy e, float t)
        {
            if (!BmSquall("SquallGunner"))
                return false;
            MsWalk(e, out float swing, out float amt, out _);
            CultEaseFor(e, t, 9f);
            float wind = CultEase(0, V3(e.Winding ? 1f : 0f, 0f, 0f)).x, w = e.Winding ? 0.5f + 0.5f * Mathf.Sin(t * 18f) : 0f, side = e.Strafe >= 0f ? 1f : -1f;
            var chest = BmCrew(e, t, 18f, 5.4f, V3(0.05f + 0.07f * wind, -0.16f, 0f));
            BmHang("helm", chest.Turn(V3(0.4f, 0f, 36f), -0.03f - 0.05f * wind, 0.14f + 0.05f * Mathf.Sin(t * 0.8f + e.Id)), 0.3f);
            for (int s = -1; s <= 1; s += 2)
            {
                var pad = chest.Turn(Vector3.zero, 0f, 0f, 0f, V3(-0.2f, s * 11.6f, 32.2f));
                BmHang("pad", s > 0 ? pad : pad.Mirror(), 0.8f);
            }
            float va = MathX.Pi + side * 0.55f + 0.3f * Mathf.Sin(t * 5f + e.Id);
            BmBone mast = chest.Turn(Vector3.zero, 0f, 0f, 0f, V3(-11.4f, 0f, 52.6f));
            BmHang("vane", mast.Turn(Vector3.zero, 0.04f * Mathf.Sin(t * 7f + e.Id), va));
            BmHang("cups", mast.Turn(Vector3.zero, 0f, side * (t * 5f + e.Id), 0f, V3(0f, 0f, 4.4f)));

            var gun = BmAt(V3(12f - 1.2f * wind, 4f, 24f + Mathf.Abs(swing) * amt * 1.3f + 0.3f * Mathf.Sin(t * 2.1f + e.Id) + 0.25f * wind * Mathf.Sin(t * 61f)), -0.03f, 0.02f * swing * amt);
            BmHang("cannon", gun);
            bmHot = SqWind.Mix(Rgba.White, 0.5f).WithAlpha(0.5f * w);
            BmHang("fan", gun.Turn(Vector3.zero, 0f, 0f, side * (t * 4f + CultSpin(e, 38f * wind)), V3(18.4f, 0f, 0f)), 0.4f);
            bmHot = default(Rgba);
            BmGrip(chest, 1, V3(0f, 10.6f, 31f), gun.At(V3(-4.9f, 0f, -6f)), gun.Way(V3(0.2f, 0f, 1f)));
            BmGrip(chest, -1, V3(0f, 10.6f, 31f), gun.At(V3(9f, 0f, -5.8f)), gun.Way(V3(0f, 0f, 1f)));
            Vector3 mouth = gun.At(V3(22.4f + 1.5f * w, 0f, 0f));
            m3Bias = 2f;
            MsGlow(mouth.x, mouth.y, mouth.z, 1.4f + 2.2f * w, 3f + 4f * w, 3f + 4f * w, SqBlue.Mix(Rgba.White, 0.2f + 0.6f * w).WithAlpha(0.35f + 0.6f * wind));
            MsGlow(mouth.x + 1f, mouth.y, mouth.z, 3f + 4f * w, 7.4f + 3f * w, 7.4f + 3f * w, SqBlue.WithAlpha(0.13f + 0.17f * wind));
            m3Bias = 0f;
            return true;
        }

        static readonly float[] GrounderCells = { 0.115f, 0.275f, 0.435f, 0.585f, 0.815f, 1.0f };  // (as squall.py's CELLS: how far round the shield)

        /// The Grounder: braced behind its shield, a cell of it lit for every shot it has drunk; nearly full, its rods crackle.
        bool BmGrounder(Enemy e, float t)
        {
            if (!BmSquall("Grounder"))
                return false;
            MsWalk(e, out float swing, out float amt, out _);
            float charge = Mathf.Clamp01(e.Phase / (float)Game.GrounderFull), bob = Mathf.Abs(swing) * amt;
            bool full = charge > 0.6f;
            var chest = BmCrew(e, t, 17f, 6.6f, V3(0.08f, 0f, 0f), 7f, false);
            bmHot = Rgba.White.WithAlpha(0.6f * charge);
            BmHang("helm", chest.Turn(V3(0.4f, 0f, 37f), 0.02f, 0.08f * Mathf.Sin(t * 0.7f + e.Id)), 0.3f);
            bmHot = default(Rgba);
            for (int s = -1; s <= 1; s += 2)
            {
                var pad = chest.Turn(Vector3.zero, 0f, 0f, 0f, V3(-0.4f, s * 13.4f, 33.4f));
                BmHang("pad", s > 0 ? pad : pad.Mirror(), 0.8f);
            }
            var shield = BmBone.Root.Turn(V3(20f, 0f, 7f), 0.02f * swing * amt, 0.02f * swing * amt, 0.025f * swing * amt, V3(0f, 0f, 0.8f * bob));
            BmHang("shield", shield);
            for (int s = -1; s <= 1; s += 2)
                BmGrip(chest, s, V3(0f, 12f, 31.5f), shield.At(V3(19f, s * 11f, 24.6f)), shield.Z);
            for (int k = 0; k < Mathf.Min(e.Phase, 12); k++)
            {
                float a = (k < 6 ? -1f : 1f) * GrounderCells[k < 6 ? 5 - k : k - 6], beat = full ? 0.35f + 0.35f * Mathf.Sin(t * 19f + k * 1.7f) : 0f;
                Vector3 way = V3(Mathf.Cos(a), Mathf.Sin(a), 0.097f);
                bmHot = Rgba.White.WithAlpha(beat);
                BmHang("cell", BmBone.Along(shield.At(V3(-8.05f, 0f, 22.6f) + V3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 36.4f), shield.Way(way), shield.Z));
            }
            bmHot = default(Rgba);
            int seed = (int)(t * 16f) + e.Id;
            for (int k = -1; k <= 1; k++)  // the light on the rods, an arc from one to the next
            {
                Vector3 tip = shield.At(GrounderTip(k * 0.7f));
                bool hot = full && Mathf.Sin(t * 30f + k) > 0f;
                float g = hot ? 3.4f : 2f;
                m3Bias = 1f;
                MsGlow(tip.x, tip.y, tip.z, g, g, g, (hot ? Rgba.White : SqBlue).WithAlpha(hot ? 1f : 0.15f + 0.6f * charge));
                if (charge > 0f)
                    MsGlow(tip.x, tip.y, tip.z, 2.4f * g, 2.4f * g, 2.4f * g, SqBlue.WithAlpha(0.08f + 0.2f * charge));
                if (full && k < 1 && (seed + k) % 3 != 0)
                    MsArcing(tip, shield.At(GrounderTip(k * 0.7f + 0.7f)), 0.7f, StormWhite, seed + k * 5, 5);
                m3Bias = 0f;
            }
            return true;
        }

        static Vector3 GrounderTip(float a) => V3(-8.05f, 0f, 38.2f) + MsRound(a, 33.05f, 0f) + V3(Mathf.Cos(a) * 3f, Mathf.Sin(a) * 3f, 15f).normalized * 13.8f;

        /// The Lineman: its prod levelled in both hands, jabbed forward as it winds up, sparks leaping the fork.
        bool BmLineman(Enemy e, float t)
        {
            if (!BmSquall("Lineman"))
                return false;
            MsWalk(e, out float swing, out float amt, out _);
            CultEaseFor(e, t, 10f);
            bool spark = e.Winding || Mathf.Sin(t * 13f + e.Id) > 0.75f;
            float wind = CultEase(0, V3(e.Winding ? 1f : 0f, 0f, 0f)).x, bob = Mathf.Abs(swing) * amt * 1.3f, shake = 0.4f * wind * Mathf.Sin(t * 57f);
            var chest = BmCrew(e, t, 18f, 5.6f, V3(0.05f + 0.06f * wind, 0.20f, 0f));
            BmHang("head", chest.Turn(V3(0.4f, 0f, 35.4f), -0.02f, -0.18f + 0.05f * Mathf.Sin(t * 0.9f + e.Id)), 0.3f);
            for (int s = -1; s <= 1; s += 2)
            {
                var pad = chest.Turn(Vector3.zero, 0f, 0f, 0f, V3(-0.2f, s * 11.2f, 31.8f));
                BmHang("pad", s > 0 ? pad : pad.Mirror(), 0.8f);
            }
            Vector3 butt = V3(9f, 9f + shake, 23f + bob + 0.3f * Mathf.Sin(t * 2.1f + e.Id)), tip = V3(43f, 7.5f + 0.6f * swing * amt, 27f + bob);
            var prod = BmBone.Along(butt, tip - butt, Vector3.forward);
            BmHang("prod", prod);
            BmGrip(chest, 1, V3(0f, 10.4f, 31f), prod.At(V3(0f, 0f, 0f)), prod.X);
            BmGrip(chest, -1, V3(0f, 10.4f, 31f), prod.At(V3(10.2f, 0f, 0f)), prod.X);
            int seed = (int)(t * 18f) + e.Id;
            float g = spark ? 3.6f + 0.8f * Mathf.Sin(t * 50f) : 1.5f;
            Vector3 gap = prod.At(V3(41.6f, 0f, 0f));
            m3Bias = 1f;
            MsGlow(gap.x, gap.y, gap.z, g, g, g, spark ? Rgba.White : SqBlue);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 ball = chest.At(V3(-11f, s * 4.4f, 42.4f));
                MsGlow(ball.x, ball.y, ball.z, 2.6f, 2.6f, 2.6f, (spark ? Rgba.White : SqBlue).WithAlpha(spark ? 0.8f : 0.45f));
                if (spark)
                    MsArcing(prod.At(V3(42.2f, s * 2.3f, 0f)), prod.At(V3(42.2f + 7f * (HHash(seed + s) - 0.2f), s * (5f + 5f * HHash(seed + 3 * s)), 9f * (HHash(seed + 7 * s) - 0.4f))), 0.6f, StormWhite, seed + s, 4);
            }
            if (spark)
            {
                MsGlow(gap.x, gap.y, gap.z, g * 2f, g * 2f, g * 2f, SqBlue.WithAlpha(0.35f));
                MsArcing(chest.At(V3(-11f, 4.4f, 42.4f)), chest.At(V3(-11f, -4.4f, 42.4f)), 0.7f, StormWhite, seed, 5);
            }
            m3Bias = 0f;
            return true;
        }

        /// The Pylon: walking on three piston legs, squatting on them once planted; its globe flickers, then swells as its claws open and its
        /// windings burn.
        bool BmPylon(Enemy e, float t)
        {
            if (!BmSquall("Pylon"))
                return false;
            MsWalk(e, out float swing, out float amt, out V2 mv);
            CultEaseFor(e, t, 9f);
            bool hot = e.Phase == Game.PylonFiring, warm = e.Phase == Game.PylonFlicker;
            Vector3 to = CultEase(0, V3(hot ? 1f : warm ? 0.45f : 0f, e.Phase == Game.PylonWalking ? 0f : 1f, 0f));
            float open = to.x, down = to.y, buzz = warm ? (Mathf.Sin(t * 60f + e.Id) > 0f ? 1f : 0f) : 0f, b = Mathf.Abs(swing) * amt - 1.6f * down + 0.35f * (1f - down) * Mathf.Sin(t * 2f + e.Id);
            var body = BmBone.Root.Turn(V3(0f, 0f, 15f), 0.05f * mv.X * amt, 0f, -0.05f * mv.Y * amt + 0.04f * swing * amt, V3(0f, 0f, b));
            for (int k = 0; k < 3; k++)
            {
                float a = MathX.Tau * k / 3f, s = swing * (k - 1) * amt * 5f;
                Vector3 way = MsRound(a, 1f, 0f), foot = MsRound(a, 17f + 1.2f * down, 2.4f) + V3(mv.X * s, mv.Y * s, Mathf.Max(0f, s) * 0.6f);
                BmLimb("upper", "lower", 10.5f, 10.8f, body.At(MsRound(a, 9.6f, 14.6f)), foot, way * 0.8f + Vector3.forward, out _);
                BmHang("foot", BmBone.Along(foot, way, Vector3.forward), 0.3f);
            }
            BmHang("tower", body);
            if (warm || hot)
            {
                bmHot = Rgba.White.WithAlpha(hot ? 0.6f + 0.4f * Mathf.Sin(t * 40f) : 0f);
                if (hot || buzz > 0f)
                    BmHang("coils", body, 0.3f);
                bmHot = default(Rgba);
            }
            float g = hot ? 9f + 0.7f * Mathf.Sin(t * 40f) : warm ? 7.2f + buzz : 6.4f;
            Vector3 c = body.At(V3(0f, 0f, 54.4f + 1.4f * open));
            for (int k = 0; k < 3; k++)
            {
                float a = MathX.Tau * k / 3f + 0.5f;
                BmHang("claw", body.Turn(Vector3.zero, 0f, a, 0f, MsRound(a, 4.6f, 47.2f)).Turn(Vector3.zero, 0.10f + 0.42f * open));
            }
            if (hot || warm)
                MsGlow(c.x, c.y, c.z, g * 1.8f, g * 1.8f, g * 1.8f, SqBlue.WithAlpha(hot ? 0.35f : 0.2f));
            bmHot = Rgba.White.WithAlpha(hot ? 0.85f : 0.5f * buzz);
            BmHang("globe", BmAt(c), 0f, g / 6.4f);
            int jump = (int)(t * 11f) + e.Id;
            BmHang("plasma", BmAt(c, 0.7f * Mathf.Sin(jump * 1.7f), jump * 2.1f), 0f, g / 6.4f);
            bmHot = default(Rgba);
            return true;
        }

        static readonly float[] DevilHigh = { 2.6f, 8.2f, 14.6f, 21.6f, 29.4f, 38f };  // (as squall.py's WHORLS)

        /// How far aside the funnel is at the height `z`: writhing, its foot leading as it goes, its head trailing.
        static Vector3 DevilSway(float z, float t, V2 mv)
        {
            float u = z / 40f, w = 2.4f * u * (1.2f - 0.4f * u);
            return V3(w * Mathf.Sin(t * 5f - z * 0.13f) + mv.X * (2f - 5f * u), w * Mathf.Cos(t * 4.3f - z * 0.13f) + mv.Y * (2f - 5f * u), 0f);
        }

        /// The Dust Devil: its whorls spinning each at its own speed as the funnel writhes, dust round its foot, stones flying in it.
        bool BmDustDevil(Enemy e, float t)
        {
            if (!BmSquall("DustDevil"))
                return false;
            MsWalk(e, out _, out float amt, out V2 mv);
            float w = t + e.Id;
            mv *= amt;
            for (int k = 0; k < DevilHigh.Length; k++)
            {
                float z = DevilHigh[k];
                Vector3 at = DevilSway(z, w, mv), up = DevilSway(z + 6f, w, mv) - DevilSway(z - 6f, w, mv) + V3(0f, 0f, 12f);
                float a = -t * (12f - 1.1f * k) - k * 1.9f - e.Id;
                BmHang("whorl" + k, BmBone.Along(at + V3(0f, 0f, z), V3(Mathf.Cos(a), Mathf.Sin(a), 0f) - up.normalized * Vector3.Dot(V3(Mathf.Cos(a), Mathf.Sin(a), 0f), up.normalized), up), 0f, 1f + 0.035f * Mathf.Sin(t * 9f + k * 2f));
            }
            Vector3 mouth = DevilSway(38f, w, mv), lie = DevilSway(44f, w, mv) - DevilSway(32f, w, mv) + V3(0f, 0f, 12f);
            BmHang("throat", BmBone.Along(mouth + V3(0f, 0f, 38f), V3(1f, 0f, 0f), lie).Turn(Vector3.zero, 0f, -t * 8f - e.Id), 0f);
            Vector3 mid = DevilSway(22f, w, mv);
            BmHang("funnel", BmBone.Root.Turn(Vector3.zero, 0.6f * mid.x / 22f, 0f, -0.6f * mid.y / 22f), -1f);
            BmHang("dust", BmBone.Root.Turn(Vector3.zero, 0f, -t * 5f - e.Id, 0f, DevilSway(1f, w, mv)), 0f, 1f + 0.06f * Mathf.Sin(t * 7f + e.Id));
            for (int k = 0; k < (bmLv < 2 ? 7 : 4); k++)  // dust and grit caught up in it
            {
                float a = -t * (6f + k % 3) - k * 1.7f - e.Id, z = 5f + k * 5f;
                Vector3 p = MsRound(a, 9f + z * 0.47f, z) + DevilSway(z, w, mv);
                BmHang("grit", BmAt(p, t * 5f + k, t * 3f + k * 2f, t * 4f), 0f, 0.75f + 0.12f * (k % 4));
            }
            for (int k = 0; k < (bmLv < 2 ? 3 : 2); k++)
            {
                float z = 14f + 13f * k;
                BmHang("wisp", BmAt(DevilSway(z, w, mv) + V3(0f, 0f, z + Mathf.Sin(t * 3f + k * 2f)), 0.08f, -t * (7f - k) + k * 2.2f), 0f, 13f + z * 0.33f);
            }
            BmHang("face", BmAt(DevilSway(30f, w, mv), 0f, 0.06f * Mathf.Sin(t * 1.1f + e.Id)), 6f);
            return true;
        }

        /// The Thunderhead: heaving as it drifts, a bolt flickering under it; before its row it lights up from within, veins of lightning on it.
        bool BmThunderhead(Enemy e, float t)
        {
            if (!BmSquall("Thunderhead"))
                return false;
            MsWalk(e, out _, out float amt, out V2 mv);
            bool flash = e.Phase == 1;
            float fl = flash ? 0.6f + 0.4f * Mathf.Sin(t * 26f + e.Id) : 0f, white = mWhite, breath = Mathf.Sin(t * 1.3f + e.Id);
            Vector3 c = V3(0f, 0f, 32f + 1.4f * breath);
            var on = BmAt(c, 0.05f * mv.X * amt + 0.02f * Mathf.Sin(t * 0.9f + e.Id), 0.03f * Mathf.Sin(t * 0.7f + e.Id), -0.05f * mv.Y * amt + 0.02f * Mathf.Cos(t * 1.1f + e.Id));
            int seed = (int)(t * 14f) + e.Id;
            for (int k = 0; k < (flash ? 3 : 1); k++)
            {
                Vector3 p = MsRound(k * 2.1f + 0.6f + (flash ? seed * 1.3f : 0f), 8f, c.z - 7f);
                bmHot = Rgba.White.WithAlpha(flash ? 0.8f : 0f);
                BmHang((seed + k) % 3 == 0 ? "bolt0" : (seed + k) % 3 == 1 ? "bolt1" : "bolt2", BmAt(p, 0f, seed * 2.4f + k), 0f, (p.z - 1f) / 22f);
            }
            bmHot = default(Rgba);
            mWhite = Mathf.Max(white, 0.12f * fl);
            bmTint = new Rgba(1f + 0.75f * fl, 1f + 0.8f * fl, 1f + 0.85f * fl);
            BmHang("cloud", on, 0f, 1f + 0.012f * breath);
            BmHang("crown", on.Turn(Vector3.zero, 0f, 0f, 0f, V3(0f, 0f, 0.7f * Mathf.Sin(t * 1.3f + e.Id - 0.9f))), 0f, 1f + 0.018f * Mathf.Sin(t * 1.7f + e.Id));
            mWhite = white; bmTint = Rgba.White;
            if (flash)
                BmHang("veins", on, 0.6f, 1.02f);
            else if (MathX.Fmod(t * 0.9f + e.Id * 0.37f, 1f) < 0.09f)  // (now and then one grumbles in it)
                BmHang("veins", on, 0.6f, 1.01f);
            bmHot = Rgba.White.WithAlpha(flash ? 1f : 0f);
            BmHang("eyes", on, 1f);
            bmHot = default(Rgba);
            return true;
        }

        /// The Stormcaller: leaning on its staff; winding up, it lifts it and its open hand, and a small storm gathers over the fork and strikes it.
        bool BmStormcaller(Enemy e, float t)
        {
            if (!BmSquall("Stormcaller"))
                return false;
            MsWalk(e, out float swing, out float amt, out _);
            CultEaseFor(e, t, 10f);
            float up = CultEase(0, V3(e.Winding ? 1f : 0f, 0f, 0f)).x, glow = e.Winding ? 0.6f + 0.4f * Mathf.Sin(t * 20f) : 0f, bob = Mathf.Abs(swing) * amt * 1.3f;
            BmCaller(e, t, V3(0.06f - 0.12f * up, 0.08f, 0f), out var chest);
            BmHang("hood", chest.Turn(V3(0f, 0f, 35.5f), 0.03f - 0.10f * up, -0.06f + 0.05f * Mathf.Sin(t * 0.9f + e.Id)), 0.8f);
            Vector3 grip = V3(13f, 11f, 28f + bob + 7.2f * up + 0.35f * Mathf.Sin(t * 1.9f + e.Id)), rod = V3(0.146f, 0.03f * swing * amt, 0.989f);
            var staff = new BmBone { O = grip, X = Vector3.Cross(Vector3.up, rod).normalized, Z = rod.normalized };
            staff.Y = Vector3.Cross(staff.Z, staff.X);
            BmHang("staff", staff);
            CultGrip(1, chest.At(V3(0f, 9.4f, 30.8f)), grip, rod, 0.4f, "hand");
            Vector3 off = Vector3.Lerp(V3(11f, -9f, 24f + bob), V3(14f, -12f, 37f + bob + 0.6f * Mathf.Sin(t * 14f)), up);
            CultReach(-1, chest.At(V3(0f, -9.4f, 30.8f)), off, CultSwing(V3(0.9f, 0.25f, -0.25f), V3(0.80f, -0.15f, 0.60f), up), CultSwing(V3(0.3f, -0.4f, 1f), V3(-0.6f, -0.2f, 0.8f), up), out _);
            Vector3 lamp = staff.At(V3(0f, 0f, 32.8f)), sky = staff.At(V3(0f, 0f, 27f)) + V3(0f, 0f, 19f);
            float g = 2.7f + 1.5f * glow;
            m3Bias = 1f;
            MsGlow(lamp.x, lamp.y, lamp.z, g * 2.6f, g * 2.6f, g * 2.6f, SqAmber.WithAlpha(0.2f + 0.25f * glow));
            m3Bias = 0f;
            bmHot = Rgba.White.WithAlpha(0.7f * glow);
            BmHang("light", BmAt(lamp, 0.4f * (int)(t * 12f), 1.3f * (int)(t * 12f)), 0.5f, g);
            bmHot = default(Rgba);
            if (up > 0.05f)
            {
                BmHang("cloud", BmAt(sky, 0f, t * 1.6f), 0f, up * (1f + 0.04f * glow));
                int seed = (int)(t * 16f) + e.Id;
                if (e.Winding && seed % 4 != 0)
                    MsArcing(sky - V3(0f, 0f, 2f), lamp + V3(0f, 0f, 2f), 1f, SqAmber.Mix(Rgba.White, 0.5f), seed, 5);
            }
            return true;
        }

        /// A robed one of the storm's standing: its hips and chest leaning into its walk, its robe and mantle hung on them.
        void BmCaller(Enemy e, float t, Vector3 lean, out BmBone chest)
        {
            MsWalk(e, out float swing, out float amt, out V2 mv);
            float bob = Mathf.Abs(swing) * amt * 1.3f, breath = 0.25f * Mathf.Sin(t * 1.9f + e.Id * 1.3f);
            Vector3 trail = V3(-mv.X, -mv.Y, 0f) * (5f * amt) + V3(0f, swing * amt * 2.2f, 0f);
            var hips = bmRoot.Turn(V3(0f, 0f, 20f), lean.x * 0.4f + 0.1f * mv.X * amt, lean.y * 0.4f, 0.05f * (swing - mv.Y) * amt, V3(0f, 0f, bob));
            chest = hips.Turn(V3(0f, 0f, 24f), lean.x * 0.6f, lean.y * 0.6f, 0f, V3(0f, 0f, breath));
            BmCloth("robe", hips, V3(0f, 0f, 26f), trail, 0.5f + amt, t + e.Id, 1f, 0.85f);
            BmCloth("mantle", chest, V3(0f, 0f, 33f), trail * 0.25f, 0.25f + 0.3f * amt, t + e.Id, 1f, 0.3f, 0f, 1.2f);
        }

        /// Ball Lightning: its heart turning in a thin shell, bolts jumping about it; blinking white at the end.
        bool BmBallLightning(Enemy e, float t)
        {
            if (!BmSquall("BallLightning"))
                return false;
            Vector3 c = V3(0f, 0f, 30f + Mathf.Sin(t * 2.6f + e.Id) * 2f);
            bool dying = e.T > Game.BallLife - 0.7f && Mathf.Sin(t * 40f) > 0f;
            float beat = Mathf.Sin(t * 13f + e.Id);
            MsGlow(c.x, c.y, c.z, 22f + beat, 22f + beat, 22f + beat, (dying ? Rgba.White : StormBlue).WithAlpha(0.22f));
            bmHot = Rgba.White.WithAlpha(dying ? 1f : 0f);
            BmHang("core", BmAt(c, 0.5f, t * 3f, t * 4f), 0f, 1f + 0.05f * beat);
            BmHang("shell", BmAt(c, -0.4f, -t * 2.2f, -t * 1.4f), 0.3f, 1f + 0.03f * beat);
            int seed = (int)(t * 20f) + e.Id;
            for (int k = 0; k < 2; k++)
            {
                int which = (seed + k * 5) % 3;
                BmHang(which == 0 ? "arcs0" : which == 1 ? "arcs1" : "arcs2", BmAt(c, HHash(seed + k * 7) * 6f, HHash(seed + k * 11) * 6f, HHash(seed + k * 13) * 6f), 0.5f, 0.98f + 0.08f * k);
            }
            for (int k = 0; k < 4; k++)
            {
                float a = HHash(seed + k * 17) * MathX.Tau, z = 1.6f * HHash(seed + k * 19) - 0.8f;
                BmHang("spike", BmBone.Along(c, MsRound(a, Mathf.Sqrt(1f - z * z), z), Vector3.forward), 0f, 1f, 0.8f + 0.45f * HHash(seed + k * 23));
            }
            bmHot = default(Rgba);
            return true;
        }
    }
}
