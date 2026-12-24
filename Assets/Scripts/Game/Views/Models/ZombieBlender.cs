using UnityEngine;

namespace Arena
{
    /// The Lich's horde made in Blender (Docs/BlenderModels.md; Tools/Blender/zombies.py, drawn by BlenderModel.cs) in the 3D view, in place of
    /// the figures built in code (SculptedZombies.cs), with the same sizes, reach and tells: Zombie Infection's seven and his Grave Caller.
    /// F1, World: Blender zombies switches between the two.
    public partial class ArenaApp
    {
        static bool zombieBlenderRead, zombieBlender;

        internal static bool ZombieBlender
        {
            get
            {
                if (!zombieBlenderRead)
                {
                    zombieBlenderRead = true;
                    zombieBlender = PlayerPrefs.GetInt("zombie_blender", 1) != 0;
                }
                return zombieBlender;
            }
            set
            {
                zombieBlenderRead = true;
                zombieBlender = value;
                PlayerPrefs.SetInt("zombie_blender", value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        /// The zombie's model in place of its figure; false: none, or switched off.
        bool BmZombie(Enemy e, float t)
        {
            bmM = ZombieBlender ? BmModel.Get(e.Type.ToString()) : null;
            if (bmM == null)
                return false;
            bmLv = BossLevel >= 0 ? BossLevel : BmLevel;
            bmTint = Rgba.White; bmHot = default(Rgba); bmRoot = BmBone.Root;
            switch (e.Type)
            {
                case EnemyType.Shambler: BmShambler(e, t); break;
                case EnemyType.Runner: BmRunner(e, t); break;
                case EnemyType.Spitter: BmSpitter(e, t); break;
                case EnemyType.Crawler: BmCrawler(e, t); break;
                case EnemyType.Bloater: BmBloater(e, t); break;
                case EnemyType.Shrieker: BmShrieker(e, t); break;
                case EnemyType.Mender: BmMender(e, t); break;
                case EnemyType.GraveCaller: BmGraveCaller(e, t); break;
            }
            return true;
        }

        static readonly Vector3 ZombieHinge = new Vector3(0.4f, 0f, -2.2f);  // a jaw's, in its head

        /// Two legs walking, each one piece `len` long bent at its knee: hips `gap` to a side at `hip`; `drag`: how little the right foot
        /// leaves the ground; `ankles`: how high they stand. How far the body bobs with the step.
        float ZombieLegs(Enemy e, float hip, float gap, float stride, float len, string left, string right, string footL, string footR, float drag = 0f, float ankles = 4f)
        {
            MsWalk(e, out float swing, out float amt, out V2 mv);
            float on = msSteps.TryGetValue(e.Id, out var step) ? Mathf.Cos(step.Way * MathX.Tau / 42f) : 0f, bob = Mathf.Abs(swing) * amt * 1.3f;
            for (int s = -1; s <= 1; s += 2)
            {
                float k = swing * s * stride * amt, up = Mathf.Max(0f, on * s) * amt * (s < 0 ? 1f - drag : 1f), toe = 0.28f * up * stride / 7f + 0.35f * Mathf.Max(0f, -k * mv.X / stride);
                Vector3 ankle = BmSleeve(s > 0 ? left : right, V3(-1f, s * gap * 0.8f, hip + bob), V3(mv.X * k - 0.6f, s * gap * 1.15f + mv.Y * k, ankles + 3.4f * up + 1.2f * toe), V3(1f, 0.14f * s, 0f), out _, len);
                var b = BmBone.Root.Turn(Vector3.zero, toe, s * (0.16f + (s < 0 ? 0.35f * drag : 0f)), 0f, ankle);
                BmHang(s > 0 ? footL : footR, s > 0 ? b : b.Mirror());
            }
            return bob;
        }

        /// An arm, one piece `len` long, from the shoulder `sh` to its wrist at `at`, its elbow toward `bend`; its hand pointing along `way`,
        /// its back to `back` (`s` 1 left, -1 right). Where its wrist is.
        Vector3 ZombieArm(string arm, int s, Vector3 sh, Vector3 at, Vector3 bend, float len, Vector3 way, Vector3 back, string hand = "hand", float big = 1f)
        {
            Vector3 line = (at - sh).normalized;  // (its elbow square to its reach: an arm folded tight bends the wrong way otherwise)
            Vector3 to = BmSleeve(arm, sh, at, bend - line * Vector3.Dot(bend, line), out Vector3 end, len);
            var b = BmBone.Along(to + end * 0.4f, way, back);
            BmHang(hand, s > 0 ? b.Mirror() : b, 0f, big);
            return to;
        }

        /// A group modelled along its x, bent down by `bend` past `at` along it by its weight (a rag, a root).
        void ZombieBend(string group, BmBone b, float bend, float at, float scale = 1f, float sx = 1f)
        {
            bmO = b.O; bmX = b.X; bmY = b.Y; bmZ = b.Z;
            bmBend = bend; bmBendX = at; bmBendZ = 0f; bmScale = scale; bmWarp = null;
            BmDraw(bmM.Part(group, bmLv), sx);
            bmBend = 0f; bmScale = 1f;
        }

        /// A head on its neck at `at` and its jaw, hung `gape` open.
        BmBone ZombieHead(Vector3 at, float pitch, float yaw, float roll, float gape)
        {
            var head = bmRoot.Turn(Vector3.zero, pitch, yaw, roll, at);
            BmHang("head", head);
            BmHang("jaw", head.Turn(ZombieHinge, gape));
            return head;
        }

        /// The Shambler: stooped and swaying, its arms out ahead, one higher; a foot dragged, its head lolling, its jaw working.
        void BmShambler(Enemy e, float t)
        {
            float sway = Mathf.Sin(t * 1.7f + e.Id * 1.3f), k = 0.7f + 0.06f * ((e.Id * 7) % 5);
            if ((e.Phase & Zombies.PhCalled) != 0)
                bmHot = SoulEye.Mix(Game.CallerSoul, 0.45f).WithAlpha(1f);
            float b = ZombieLegs(e, 17f, 5.4f, 7f, 15f, "leg", "legTorn", "boot", "foot", 0.8f);
            BmHang("hips", bmRoot.Turn(V3(0f, 0f, 17f), 0.08f, 0f, sway * 0.04f, V3(0f, 0f, b)));
            var torso = bmRoot.Turn(Vector3.zero, 0.42f, 0.05f * sway, sway * 0.08f, V3(-1f, 0f, 18f + b));
            BmHang("torso", torso);
            for (int s = -1; s <= 1; s += 2)
            {
                float grope = Mathf.Sin(t * 2.3f + e.Id + s * 1.1f);
                ZombieArm(s > 0 ? "arm" : "armEaten", s, torso.At(V3(0f, s * 9.2f, 15f)), V3(22.5f * k + (s > 0 ? 3f : -2f), s * 8.5f, 27.5f + b + sway * s * 2.5f + s * 3f), V3(0f, s * 0.6f, -1f), 22f, V3(1f, -0.08f * s, -0.05f + 0.16f * grope), V3(0.1f, 0.25f * s, 1f));
            }
            ZombieHead(torso.At(V3(2.4f, 0f, 21f)) + V3(3f, 0f, 4.6f), -0.22f, 0.10f * sway, 0.24f + sway * 0.1f, 0.10f + 0.10f * Mathf.Sin(t * 2.9f + e.Id));
        }

        /// The Runner: flat out, bent into its sprint, its long hands flung out behind it, the rags of its hood streaming.
        void BmRunner(Enemy e, float t)
        {
            MsWalk(e, out float swing, out float amt, out V2 mv);
            float tw = Mathf.Sin(t * 16f + e.Id), pant = Mathf.Sin(t * 7f + e.Id), lean = 0.55f + 0.25f * amt;
            float b = ZombieLegs(e, 18f, 4f, 15f, 16f, "leg", "leg", "foot", "foot", 0f, 3.5f);
            BmHang("hips", bmRoot.Turn(V3(0f, 0f, 18f), 0.2f + 0.2f * amt, 0.12f * swing * amt, 0f, V3(0f, 0f, b)));
            var torso = bmRoot.Turn(Vector3.zero, lean, 0.12f * swing * amt, 0f, V3(-1f, 0f, 19f + b + 0.2f * pant));
            BmHang("torso", torso);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 at = V3(Mathf.Lerp(10f, -9f, amt) - swing * s * 4f, s * (10f + tw * 0.8f), 24f + b + 4f * amt);
                ZombieArm("arm", s, torso.At(V3(0f, s * 6.8f, 14.4f)), at, V3(-0.5f, s * 1f, -0.5f + 1.1f * amt), 21f, V3(Mathf.Lerp(0.9f, -0.8f, amt), s * 0.25f, -0.35f + 0.1f * tw), V3(0.35f, s * 0.5f, 0.9f));
            }
            var head = ZombieHead(torso.At(V3(1.2f, 0f, 19f)) + V3(4f, 0f, 2.6f), -0.28f, 0f, tw * 0.05f, 0.30f + 0.08f * pant);
            float fly = Mathf.Sin(t * 11f + e.Id);
            ZombieBend("tail", BmBone.Along(head.At(V3(-9.6f, 0f, 4.2f)), V3(-1f, 0.18f * fly, Mathf.Lerp(-1.1f, 0.05f, amt)), Vector3.forward), 0.5f * Mathf.Sin(t * 11f + e.Id - 1.2f) + 0.2f, 4f, 1f, 0.8f + 0.35f * amt);
        }

        /// The Spitter: hunched over its throat sac, acid stirring in it; spitting, the sac swells, its head rears and its jaw splits wide.
        void BmSpitter(Enemy e, float t)
        {
            CultEaseFor(e, t, 12f);
            float spit = CultEase(0, V3((e.Phase & Zombies.PhAct) != 0 ? 1f : 0f, 0f, 0f)).x, breath = Mathf.Sin(t * 4f + e.Id), shake = spit * 0.3f * Mathf.Sin(t * 47f);
            float b = ZombieLegs(e, 16f, 6f, 7f, 14f, "leg", "leg", "foot", "foot", 0f, 4.2f);
            BmHang("hips", bmRoot.Turn(V3(0f, 0f, 16f), 0.1f, 0f, 0f, V3(0f, 0f, b)));
            var torso = bmRoot.Turn(Vector3.zero, 0.55f - 0.14f * spit, 0f, 0.03f * breath, V3(-2f, 0f, 16f + b));
            BmHang("torso", torso);
            for (int s = -1; s <= 1; s += 2)
                ZombieArm("arm", s, torso.At(V3(0f, s * 10.2f, 15.6f)), V3(12f - 5f * spit, s * (14f + 2.5f * spit), 12f + b + 3f * spit + 0.6f * breath), V3(-0.4f, s * 1f, 0.1f), 23f, V3(0.75f, s * 0.12f, -0.6f + 0.2f * spit), V3(0.7f, s * 0.35f, 0.7f));
            var head = bmRoot.Turn(Vector3.zero, -0.30f - 0.28f * spit, 0.05f * Mathf.Sin(t * 1.3f + e.Id), 0f, torso.At(V3(1f, 0f, 21.4f)) + V3(4f - 1.5f * spit + shake, 0f, 3.6f + 1f * spit));
            BmHang("head", head);
            float split = 0.05f + 0.05f * breath + 0.42f * spit;
            for (int s = -1; s <= 1; s += 2)
            {
                var jaw = head.Turn(V3(0.4f, s * 4.2f, -2.4f), 0.10f + 0.12f * spit, s * split);
                BmHang("jaw", s > 0 ? jaw : jaw.Mirror());
            }
            bmHot = Rgba.White.WithAlpha(0.35f * spit);
            float full = Mathf.Lerp(1f + 0.05f * breath, 1.32f, spit);
            BmHang("sac", head.Turn(Vector3.zero, 0.2f, 0f, 0f, V3(3.4f, 0f, -7.4f - 1.2f * spit)), 0f, full);
            bmHot = default(Rgba);
            float fall = Mathf.Repeat(t * 0.9f + e.Id * 0.37f, 1f);
            if ((e.Phase & Zombies.PhAct) != 0)
                BmHang("glob", head.Turn(Vector3.zero, 0f, 0f, t * 9f, V3(12.5f, 0f, -2.6f)), 0f, 0.95f + 0.08f * Mathf.Sin(t * 31f));
            else
                BmHang("drip", BmBone.Root.Turn(Vector3.zero, 0f, 0f, 0f, head.At(V3(9.6f, 1.2f, -5f)) - V3(0f, 0f, 14f * fall * fall)), 0f, Mathf.Min(1f, fall * 5f));
        }

        /// The Crawler: half a body hauled along on its hands, its back laid open, its roots writhing after it; it rears up to hold you.
        void BmCrawler(Enemy e, float t)
        {
            MsWalk(e, out float swing, out float amt, out V2 mv);
            CultEaseFor(e, t, 12f);
            float grab = CultEase(0, V3((e.Phase & Zombies.PhGrab) != 0 ? 1f : 0f, 0f, 0f)).x, breath = Mathf.Sin(t * 3f + e.Id);
            for (int k = -2; k <= 2; k++)
            {
                float w = t * (3f + 2f * amt) + k * 1.3f + e.Id, side = k * 0.30f;
                Vector3 way = V3(-1f, side + 0.16f * Mathf.Sin(w), -0.13f);
                ZombieBend(k % 2 == 0 ? "root" : "rootThin", BmBone.Along(V3(-9f, k * 2.5f, 5.4f - 0.3f * Mathf.Abs(k)), way, V3(0f, k < 0 ? -1f : 1f, 0.25f)), 0.25f + 0.55f * Mathf.Sin(w - 1.1f), 11f, 1f - 0.05f * Mathf.Abs(k), 1f - 0.10f * Mathf.Abs(k));
            }
            var torso = bmRoot.Turn(Vector3.zero, Mathf.Lerp(0.95f + 0.05f * breath, 0.6f, grab), 0.10f * swing * amt, -0.06f * swing * amt, V3(-10f, 0f, 6f));
            BmHang("torso", torso);
            for (int s = -1; s <= 1; s += 2)
            {
                float k = swing * s * amt, lift = Mathf.Max(0f, k);
                Vector3 at = Vector3.Lerp(V3(18.5f + 7f * k, s * 14.5f, 3.4f + lift * 5f), V3(22.5f, s * 9f, 22f + 2f * Mathf.Sin(t * 9f + s)), grab);
                ZombieArm("arm", s, torso.At(V3(0f, s * 9.2f, 15.6f)), at, V3(-0.2f, s * 1f, 0.8f), 25f, V3(1f, Mathf.Lerp(-0.18f, -0.35f, grab) * s, Mathf.Lerp(0.12f - 0.5f * lift, 0.25f, grab)), V3(-0.1f, 0.12f * s, 1f));
            }
            ZombieHead(torso.At(V3(1.6f, 0f, 22f)) + V3(3.6f, 0f, 2.4f), -0.34f + 0.05f * breath, 0.10f * Mathf.Sin(t * 1.4f + e.Id), 0.15f * breath, 0.22f + 0.10f * breath + 0.2f * grab * Mathf.Abs(Mathf.Sin(t * 8f)));
        }

        /// The Bloater: its belly swelling and sinking, the boils on it pulsing, its small limbs held off it, waddling.
        void BmBloater(Enemy e, float t)
        {
            MsWalk(e, out float swing, out float amt, out V2 mv);
            float b = ZombieLegs(e, 13f, 7f, 5f, 10f, "leg", "leg", "foot", "foot", 0f, 5.2f), beat = Mathf.Sin(t * 2.6f + e.Id), k = 1f + 0.06f * beat, roll = 0.07f * swing * amt;
            BmHang("hips", bmRoot.Turn(V3(0f, 0f, 13f), 0f, 0f, roll, V3(0f, 0f, b)));
            var belly = bmRoot.Turn(Vector3.zero, -0.03f + 0.04f * amt, 0f, roll, V3(0f, 0f, 24f + b));
            BmHang("belly", belly, 0f, k);
            bmHot = Rgba.White.WithAlpha(0.22f + 0.22f * Mathf.Sin(t * 5f + e.Id));
            BmHang("boils", belly, 0f, k);
            bmHot = default(Rgba);
            for (int s = -1; s <= 1; s += 2)
                ZombieArm("arm", s, belly.At(V3(1f, s * 13.6f, 9f) * k), V3(14f, s * 20.5f, 25f + b + beat * s), V3(0f, s * 1f, -0.4f), 21f, V3(0.9f, -0.10f * s, -0.35f + 0.12f * beat), V3(0.35f, s * 0.35f, 0.9f));
            ZombieHead(belly.At(V3(6.6f, 0f, 17.4f) * k), -0.30f, 0f, 0.1f * Mathf.Sin(t * 1.7f + e.Id), 0.12f + 0.06f * beat);
        }

        /// The Shrieker: adrift, its head to one side, its hands hanging limp; screaming, its arms fly out, its head back, its jaw down to its chest.
        void BmShrieker(Enemy e, float t)
        {
            MsWalk(e, out float swing, out float amt, out V2 mv);
            CultEaseFor(e, t, 14f);
            float cry = CultEase(0, V3((e.Phase & Zombies.PhAct) != 0 ? 1f : 0f, 0f, 0f)).x, shake = cry * Mathf.Sin(t * 60f) * 0.5f;
            float b = 2f + Mathf.Sin(t * 2.2f + e.Id) * 1.4f, sway = Mathf.Sin(t * 1.3f + e.Id);
            Vector3 trail = V3(-mv.X, -mv.Y, 0f) * (7f * amt) + V3(-1f, 1.2f * sway, 0f);
            var hips = bmRoot.Turn(V3(0f, 0f, 22f), 0.05f + 0.12f * mv.X * amt - 0.08f * cry, 0f, 0.03f * sway, V3(0f, 0f, b));
            var chest = hips.Turn(V3(0f, 0f, 24f), 0.08f - 0.22f * cry, 0.04f * sway, 0.02f * sway);
            BmCloth("gown", hips, V3(0f, 0f, 23f), trail, 0.9f + 1.4f * cry, t + e.Id, 1f + 0.12f * cry, 0.85f);
            BmHang("chest", chest);
            for (int s = -1; s <= 1; s += 2)
            {
                float limp = 0.12f * Mathf.Sin(t * 1.9f + s + e.Id);
                Vector3 at = Vector3.Lerp(V3(12.5f, s * 7f, 23f + b + 6f * limp), V3(4f, s * 23.5f, 40f + b + shake), cry);
                ZombieArm("arm", s, chest.At(V3(0f, s * 6f, 31.4f)), at, Vector3.Lerp(V3(-0.5f, s * 0.45f, -0.9f), V3(-0.3f, s * 0.6f, -0.7f), cry), 24f, Vector3.Lerp(V3(0.62f, 0.05f * s, -0.85f + limp), V3(0.35f, s * 0.75f, 0.55f), cry), Vector3.Lerp(V3(0.85f, 0.2f * s, 0.6f), V3(-0.75f, 0.1f * s, 0.6f), cry));
            }
            var head = ZombieHead(chest.At(V3(0.8f, 0f, 37f)) + V3(1.4f - 1.5f * cry, 0f, 5.2f), -0.16f - 0.38f * cry, shake * 0.1f, (0.20f + 0.10f * sway) * (1f - cry), 0.14f + 0.05f * sway + 0.62f * cry);
            if (cry > 0.05f)
                BmHang("throat", head, 0f, 0.3f + 0.7f * cry);
            BmCloth("locks", head, V3(-3f, 0f, 3f), trail * 0.9f + V3(-5f, 0f, 3f) * cry, 0.7f + 1.5f * cry, t + e.Id, 1f + 0.45f * cry, 0.75f);
        }

        /// The Mender: shuffling on its rounds, its hands held out before it; healing, they lift, a light in each.
        void BmMender(Enemy e, float t)
        {
            MsWalk(e, out float swing, out float amt, out V2 mv);
            CultEaseFor(e, t, 10f);
            float heal = CultEase(0, V3((e.Phase & Zombies.PhAct) != 0 ? 1f : 0f, 0f, 0f)).x, pulse = 0.5f + 0.5f * Mathf.Sin(t * 4f + e.Id), sway = Mathf.Sin(t * 1.6f + e.Id);
            float b = ZombieLegs(e, 16f, 5f, 7f, 14f, "leg", "leg", "foot", "foot", 0.4f);
            var hips = bmRoot.Turn(V3(0f, 0f, 16f), 0.06f, 0.05f * swing * amt, 0.03f * sway, V3(0f, 0f, b));
            var chest = hips.Turn(V3(0f, 0f, 21f), 0.08f - 0.14f * heal, -0.08f * swing * amt, 0.03f * sway);
            BmCloth("gown", hips, V3(0f, 0f, 22f), V3(-mv.X, -mv.Y, 0f) * (3f * amt) + V3(0f, swing * amt * 1.6f, 0f), 0.35f + 0.5f * amt, t + e.Id, 1f, 0.7f);
            bmHot = Rgba.White.WithAlpha(Mathf.Lerp(0.25f * pulse, 0.55f, heal));
            BmHang("chest", chest);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 at = Vector3.Lerp(V3(14f, s * 6.5f, 25f + b + 0.8f * sway * s), V3(12.5f, s * 12f, 35f + b + pulse), heal);
                Vector3 to = ZombieArm("arm", s, chest.At(V3(0f, s * 8.6f, 31f)), at, V3(-0.3f, s * 1f, -0.6f), 23f, Vector3.Lerp(V3(1f, -0.15f * s, -0.18f), V3(0.8f, 0.05f * s, 0.55f), heal), Vector3.Lerp(V3(0.1f, 0.3f * s, 1f), V3(-0.5f, 0.75f * s, -0.4f), heal));
                if (heal > 0.05f)
                    BmHang("glow", BmBone.Root.Turn(Vector3.zero, 0f, t * 2f * s, 0f, to + V3(5f, 0f, 5.4f)), 0f, heal * (0.82f + 0.16f * pulse));
            }
            ZombieHead(chest.At(V3(1.2f, 0f, 37.2f)) + V3(1.6f, 0f, 4.8f), -0.24f - 0.08f * heal, 0.08f * sway, 0.12f * sway, 0.06f + 0.04f * pulse);
            bmHot = default(Rgba);
        }

        /// The Grave Caller: bent under the cross on its back, a soul lantern held out; calling, both hands are thrown up, a soul burning over each.
        void BmGraveCaller(Enemy e, float t)
        {
            CultEaseFor(e, t, 11f);
            float call = CultEase(0, V3((e.Phase & Zombies.PhAct) != 0 ? 1f : 0f, 0f, 0f)).x, beat = Mathf.Sin(t * 14f) * call;
            MsWalk(e, out float swing, out float amt, out V2 mv);
            CultBody(e, t, V3(0.16f - 0.26f * call, 0f, 0f), out var chest, 0.7f + 0.9f * call, true, false);
            BmHang("cross", chest);
            BmHang("chains", chest, 1.2f);
            BmHang("collar", chest, 1.2f);
            float bob = Mathf.Abs(swing) * amt * 1.3f;
            Vector3 lamp = V3(15f, 9.5f, 27f + bob + 0.6f * Mathf.Sin(t * 1.9f + e.Id));
            if (call < 0.5f)
            {
                CultGrip(1, chest.At(V3(0f, 9.4f, 30.5f)), Vector3.Lerp(lamp, V3(9f, 16f, 40f), call), V3(0f, 1f, 0f));
                BmHang("lantern", BmBone.Along(Vector3.Lerp(lamp, V3(9f, 16f, 40f), call) - V3(0f, 0f, 1.2f), V3(1f, 0.10f * Mathf.Sin(t * 2.3f + e.Id), 0f), V3(0.10f * Mathf.Sin(t * 3f + e.Id) - 0.2f * mv.X * amt, 0.08f * Mathf.Sin(t * 2.2f) - 0.2f * mv.Y * amt, 1f)), 0.6f);
            }
            for (int s = call < 0.5f ? -1 : 1; s >= -1; s -= 2)
            {
                Vector3 at = Vector3.Lerp(V3(11f, -9f, 24f + bob), V3(7f, s * 17.5f, 44f + beat * 0.5f * s), call);
                Vector3 to = CultReach(s, chest.At(V3(0f, s * 9.4f, 30.5f)), at, Vector3.Lerp(V3(0.9f, 0.35f, -0.35f), V3(0.35f, 0.15f * s, 0.9f), call), Vector3.Lerp(V3(0.3f, -0.2f, 1f), V3(-0.9f, 0.1f * s, 0.35f), call), out _);
                if (call > 0.3f)
                    BmHang("soul", BmBone.Root.Turn(Vector3.zero, 0f, t * 3f * s, 0f, to + V3(3f, 0f, 6.5f)), 0.6f, call * (1f + 0.08f * Mathf.Sin(t * 14f + s)));
            }
            CultHood(chest, -0.04f - 0.12f * call, 0.10f * Mathf.Sin(t * 0.9f + e.Id) * (1f - call), 0.8f, false);
        }
    }
}
