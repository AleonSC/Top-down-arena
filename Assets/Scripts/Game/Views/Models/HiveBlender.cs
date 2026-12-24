using UnityEngine;

namespace Arena
{
    /// The Hive Queen's faction made in Blender (Docs/BlenderModels.md; Tools/Blender/hive.py, drawn by BlenderModel.cs) in the 3D view, in place
    /// of the bees built in code (MsInsect, SculptedHive.cs), with the same reach: a lance ends where its shot starts, the comb plate stands
    /// where it blocks. F1, World: Blender Hive bees switches between the two. The Queen's own Drones, Bombers and Eggs: QueenKinBlender.cs.
    public partial class ArenaApp
    {
        static bool hiveBlenderRead, hiveBlender;

        internal static bool HiveBlender
        {
            get
            {
                if (!hiveBlenderRead)
                {
                    hiveBlenderRead = true;
                    hiveBlender = PlayerPrefs.GetInt("hive_blender", 1) != 0;
                }
                return hiveBlender;
            }
            set
            {
                hiveBlenderRead = true;
                hiveBlender = value;
                PlayerPrefs.SetInt("hive_blender", value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        /// Where a bee's parts hang on its thorax, its middle at 0 (as in hive.py), and how it holds itself.
        sealed class BeeRig
        {
            public float Z = 27f, Pitch = -0.22f, Nod = 0.3f;  // its thorax's height, its nose up (-), its head down again (+)
            public float Bob = 1.5f, Beat = 0.5f, Sweep = 0.42f;  // how far it rises and falls, its wings beat, they lie back
            public Vector3 Neck = new Vector3(5.5f, 0f, 0.5f), Wing = new Vector3(0f, 4.2f, 5.6f), Hind = new Vector3(-3.4f, 4f, 5f);
        }

        static BeeRig[] beeRigs;

        static BeeRig BeeRigOf(EnemyType type)
        {
            if (beeRigs == null)
            {
                beeRigs = new BeeRig[Defs.Enemies.Length];
                beeRigs[(int)EnemyType.Worker] = new BeeRig();
                beeRigs[(int)EnemyType.Soldier] = new BeeRig { Pitch = -0.18f, Bob = 1.1f };
                beeRigs[(int)EnemyType.CombShield] = new BeeRig { Pitch = -0.1f, Nod = 0.12f, Bob = 1.1f, Neck = V3(5.6f, 0f, 0.6f) };
                beeRigs[(int)EnemyType.HoneyLobber] = new BeeRig { Z = 17f, Pitch = -0.05f, Nod = 0.1f, Bob = 0.5f, Beat = 0.12f, Sweep = 1.05f, Neck = V3(4.8f, 0f, 0.6f), Wing = V3(-1f, 3.6f, 5.4f), Hind = V3(-3f, 3.4f, 5f) };
                beeRigs[(int)EnemyType.Stinger] = new BeeRig { Pitch = -0.08f, Nod = 0.14f, Neck = V3(4.6f, 0f, 0.4f), Wing = V3(0.6f, 4.4f, 4.6f), Hind = V3(-3f, 4f, 4.2f) };
                beeRigs[(int)EnemyType.Needler] = new BeeRig { Pitch = -0.06f, Nod = 0.1f, Bob = 1.2f, Neck = V3(4.6f, 0f, 0.2f), Wing = V3(0.6f, 3.6f, 4.8f), Hind = V3(-3f, 3.4f, 4.4f) };
                beeRigs[(int)EnemyType.Bumble] = new BeeRig { Z = 26f, Pitch = -0.16f, Nod = 0.26f, Bob = 2f, Beat = 0.62f, Neck = V3(8f, 0f, 0f), Wing = V3(-1.4f, 6.6f, 8.6f), Hind = V3(-5.4f, 6.2f, 7.6f) };
                beeRigs[(int)EnemyType.Hornet] = new BeeRig { Pitch = -0.1f, Nod = 0.18f, Neck = V3(5.4f, 0f, 0.4f), Wing = V3(0f, 4.4f, 5.6f), Hind = V3(-3.8f, 4f, 5f) };
            }
            return beeRigs[(int)type];
        }

        readonly float[] beeSpare = new float[BeeEased];
        const int BeeEased = 4;
        float[] beePose;  // this bee's eased numbers (kept with its steps), and how far they go toward the new ones this time
        float beeK, beeDt;

        void BeeEaseBegin(Enemy e, float t)
        {
            beePose = beeSpare; beeK = 1f; beeDt = 0f;
            if (!msSteps.TryGetValue(e.Id, out var s))
                return;
            float dt = beeDt = t - s.PoseT;
            beeK = s.Pose != null && dt >= 0f && dt < 0.35f ? 1f - Mathf.Exp(-dt * 13f) : 1f;
            if (s.Pose == null || s.Pose.Length != BeeEased)
                s.Pose = new float[BeeEased];
            beePose = s.Pose;
            s.PoseT = t;
        }

        float BeeEase(int i, float to) => beePose[i] = Mathf.Lerp(beePose[i], to, beeK);

        /// The bee's model in place of its figure; false: none, or switched off.
        bool BmBee(Enemy e, float t)
        {
            var g = BeeRigOf(e.Type);
            var m = HiveBlender && g != null ? BmModel.Get(e.Type.ToString()) : null;
            if (m == null)
                return false;
            int lv = BmLevel;
            var o = HiveSpecOf(e.Type);
            float unit = MsUnits * 1.45f / ((2f * o.AbdX + o.Th * 1.5f + 1.5f * o.Head) * 0.5f), tip = (o.Th * 0.95f + o.Head * 1.5f + o.Lance) * unit;  // (as in MsInsect: figure units to one of the spec's, a lance's end)
            BeeEaseBegin(e, t);
            MsWalk(e, out float swing, out float fly, out V2 mv);
            float ahead = fly * mv.X, aside = fly * mv.Y;
            // each one's own state: how far through its wind-up, its strike
            byte riot = e.Type == EnemyType.CombShield ? Game.RiotState(e) : (byte)0;
            bool broken = e.Type == EnemyType.CombShield && Game.RiotCrack(e) >= Game.RiotCracked;
            float wind = 0f, strike = 0f, glow = 0f;
            switch (e.Type)
            {
                case EnemyType.Soldier: wind = BeeEase(0, Game.SoldierCharging(e) ? 1f : 0f); break;
                case EnemyType.CombShield: wind = Mathf.Max(0f, LungeWindT(e, t)); strike = riot == Game.RiotLunging ? 1f : 0f; break;
                case EnemyType.Hornet: wind = Mathf.Max(0f, LungeWindT(e, t)); strike = BeeEase(0, e.Phase == 2 ? 1f : 0f); break;
                case EnemyType.Stinger: wind = !e.Winding ? 0f : aimSince.TryGetValue(e.Id, out float since) ? MathX.Clamp01((t - since) / Game.WindUpOf(e.Type)) : 1f; break;
                case EnemyType.Needler: wind = BeeEase(0, e.Winding ? 1f : 0f); strike = e.Phase > 0 && e.Phase < Game.SecurityMag ? Mathf.Clamp01(1f - e.SeenT * 5f) : 0f; break;
                case EnemyType.Bumble: wind = BeeEase(0, HiveNearestPlayer(e.Disp) < e.Radius * 3.6f ? 1f : 0f); break;
                case EnemyType.HoneyLobber:
                    if (GasLobOf(e, out float age, out float throwAt, out float flight))
                    {
                        glow = age < throwAt ? 0.2f + 0.8f * Mathf.Clamp01(age / Mathf.Max(0.01f, throwAt)) : Mathf.Max(0f, 1f - (age - throwAt) / Mathf.Max(0.01f, flight) * 2f);
                        wind = age < throwAt ? Mathf.SmoothStep(0f, 1f, age / Mathf.Max(0.01f, throwAt)) : 0f;
                        strike = age < throwAt ? 0f : Mathf.Max(0f, 1f - (age - throwAt) * 2.6f);
                    }
                    break;
            }

            // the body: nose up as it hovers, down as it flies ahead, leaning into a strafe
            float pitch = g.Pitch + 0.26f * ahead, nod = g.Nod - 0.2f * ahead, roll = 0.3f * aside, z = g.Z + Mathf.Sin(t * 5f + e.Id) * g.Bob, x0 = 0f;
            float curl = 0.05f * Mathf.Sin(t * 3.1f + e.Id * 1.7f), trail = 0.1f + 0.5f * Mathf.Max(0f, ahead);
            switch (e.Type)
            {
                case EnemyType.Soldier: pitch += 0.2f * wind; nod += 0.1f * wind; trail += 0.3f * wind; break;                                     // charging: head down, legs back
                case EnemyType.CombShield:
                    x0 = 5f - 6f * wind + 9f * strike; pitch += 0.18f * strike - 0.1f * wind;
                    if (broken) { roll += 0.22f * Mathf.Sin(t * (riot == Game.RiotStaggered ? 9f : 4f)); nod += riot == Game.RiotStaggered ? 0.3f : 0f; }
                    break;
                case EnemyType.HoneyLobber: pitch += 0.22f * wind - 0.16f * strike; z -= 3f * wind; break;                                         // crouched under its belly
                case EnemyType.Stinger: pitch += 0.1f * wind; curl -= 0.75f * wind; trail -= 0.35f * wind; z += 1.5f * wind; break;                 // drawn up over its lance, tail tucked
                case EnemyType.Needler: nod += 0.04f * wind; x0 = -4f * strike; pitch -= 0.12f * strike; trail += 0.2f * wind; break;
                case EnemyType.Bumble: pitch -= 0.14f * wind; roll += 0.12f * swing * fly; break;
                case EnemyType.Hornet: x0 = -5f * wind + 3f * strike; pitch += 0.26f * strike - 0.16f * wind; curl += 0.2f * strike - 0.3f * wind; trail += 0.8f * strike; break;
            }
            BmBeeBody(m, g, lv, e.Id, V3(x0, 0f, z), pitch, nod, roll, curl, trail, wind > 0f || strike > 0f ? 0.02f : 0.1f, e.Type != EnemyType.HoneyLobber, t, out Vector3 hx, out Vector3 hy, out Vector3 hz);
            Vector3 mouth = MsAt(g.Neck + hx * 10.6f - hz * 2f);
            switch (e.Type)
            {
                case EnemyType.Soldier: BmBeeArmour(m, lv, e, g, hx, hy, hz, wind, t); break;
                case EnemyType.HoneyLobber: BmHoneyPot(m, lv, o, V3(x0, 0f, z), pitch, swing, fly, mv, wind, strike, glow, t); break;
                case EnemyType.Needler: BmNeedleFan(m, lv, e); break;
                case EnemyType.Bumble: BmBeeFists(m, lv, z, swing * fly, wind, t + e.Id); break;
            }
            BmWings(m, g, lv, Mathf.Sin((t + e.Id) * o.Flap), e.Type == EnemyType.Hornet ? strike : 0f);
            Vector3 shR = MsAt(V3(4f, 6f, -2.5f)), shL = MsAt(V3(4f, -6f, -2.5f));
            MsWhole();
            switch (e.Type)
            {
                case EnemyType.CombShield: BmCombPlate(m, lv, e, unit / o.S * 0.66f, shR, shL, wind, t); break;
                case EnemyType.Stinger: BmBeeLance(m, lv, mouth, tip - 3f * wind, 45f); BmVenom(tip - 3f * wind, mouth.z, wind, e.Id, t); break;
                case EnemyType.Needler:
                    BmBeeLance(m, lv, mouth, tip - 6f * strike, 53f);
                    if (strike > 0.5f)
                        MsGlow(tip, 0f, mouth.z, 5f * strike, 4f * strike, 4f * strike, o.Tip.WithAlpha(0.5f));
                    else if (e.Winding)
                        MsGlow(tip, 0f, mouth.z, 2f + Mathf.Sin(t * 40f) * 0.6f, 2f, 2f, o.Tip);
                    break;
                case EnemyType.Hornet: BmJoust(m, lv, V3(tip - 38f - 9f * wind + 5f * strike, 0f, z - 9f + 2f * wind), shR, shL, wind, t); break;
            }
            return true;
        }

        /// A bee's body, head and hanging legs, its thorax at `at`; the parts after it are placed in the thorax's frame. `curl`: its abdomen up (+),
        /// `trail`: its legs back, `look`: how far its head turns about; `hx`, `hy`, `hz`: the head's frame.
        void BmBeeBody(BmModel m, BeeRig g, int lv, int id, Vector3 at, float pitch, float nod, float roll, float curl, float trail, float look, bool legs, float t, out Vector3 hx, out Vector3 hy, out Vector3 hz)
        {
            MsPart(at, pitch, 0f, roll);
            BmRest(Vector3.zero);
            bmBend = curl; bmBendX = -4f;
            BmDraw(m.Part("body", lv));
            look *= Mathf.Sin(t * 1.3f + id * 2.1f);
            BmPlace(g.Neck, V3(Mathf.Cos(nod) * Mathf.Cos(look), Mathf.Sin(look), -Mathf.Sin(nod)), V3(0f, 0f, 1f));
            hx = bmX; hy = bmY; hz = bmZ;
            BmDraw(m.Part("head", lv), 1f, 0.5f);
            for (int s = -1; legs && s <= 1; s += 2)
            {
                BmSide(Vector3.zero, Vector3.right, Vector3.forward, s);
                bmBend = trail + 0.07f * Mathf.Sin(t * 6f + s + id); bmBendZ = -4f;
                BmDraw(m.Part("legs", lv));
            }
        }

        /// The next group as BmPlace puts it on its right side (`s` 1), or its mirror image on its left (-1).
        void BmSide(Vector3 at, Vector3 x, Vector3 z, int s)
        {
            BmPlace(V3(at.x, at.y * s, at.z), V3(x.x, x.y * s, x.z), V3(z.x, z.y * s, z.z));
            if (s < 0)
                bmY = -bmY;
        }

        /// Its four wings at that point of their beat, swept back as it lunges.
        void BmWings(BmModel m, BeeRig g, int lv, float beat, float back)
        {
            for (int s = -1; s <= 1; s += 2)
                for (int n = 1; n >= 0; n--)
                {
                    float up = 0.3f + g.Beat * (n == 0 ? beat : -0.7f * beat), sweep = g.Sweep + 0.43f * n + 0.5f * back, c = Mathf.Cos(up);
                    BmSide(n == 0 ? g.Wing : g.Hind, V3(-Mathf.Sin(sweep) * c, Mathf.Cos(sweep) * c, Mathf.Sin(up)), V3(0f, 0f, -1f), s);
                    BmDraw(m.Part(n == 0 ? "wing" : "hind", lv), 1f, 1f);
                }
        }

        /// The Soldier's jaws, snapping near you, and its armour: as it charges (`c`) the shoulder plates swing in ahead of it, the visor drops.
        void BmBeeArmour(BmModel m, int lv, Enemy e, BeeRig g, Vector3 hx, Vector3 hy, Vector3 hz, float c, float t)
        {
            float near = HiveNearestPlayer(e.Disp), jaw = near < e.Radius * 3.4f ? 0.5f + 0.5f * Mathf.Sin(t * 28f) : 0.2f + 0.5f * Mathf.Clamp01(1f - near / 240f), white = mWhite;
            float a = 0.25f + 0.55f * jaw, v = 0.95f * (1f - c), y = 0.45f * c, big = 1f + 0.16f * c;
            for (int s = -1; s <= 1; s += 2)
            {
                BmPlace(g.Neck + hx * 9.6f + hy * (3.4f * s) - hz * 3.6f, hx * Mathf.Cos(a) + hy * (s * Mathf.Sin(a)), hz);
                if (s < 0)
                    bmY = -bmY;
                BmDraw(m.Part("jaw", lv), 1f, 0.6f);
            }
            mWhite = Mathf.Max(white, (0.16f + 0.1f * Mathf.Sin(t * 14f)) * c);
            BmPlace(g.Neck + hx * 5f + hz * 0.2f, hx * Mathf.Cos(v) + hz * Mathf.Sin(v), hz * Mathf.Cos(v) - hx * Mathf.Sin(v));
            BmDraw(m.Part("visor", lv), 1f, 1f);
            for (int s = -1; s <= 1; s += 2)
            {
                BmSide(V3(-0.6f + 7.6f * c, 7.4f - 0.6f * c, 0.6f + 0.6f * c), V3(Mathf.Cos(y), -Mathf.Sin(y), 0.12f * (1f - c)), V3(0f, 0.22f * (1f - c), 1f), s);
                bmScale = big;
                BmDraw(m.Part("plate", lv), 1f, 0.8f);
            }
            mWhite = white;
        }

        readonly Vector3[] beeHip = new Vector3[6];

        /// The Honey Lobber's six legs, stepping in threes, and its glass belly: swung up over its back as it winds up, swelling and lit, then
        /// flung forward. In the body's own frame, which stands at `at`, its nose down by `pitch`.
        void BmHoneyPot(BmModel m, int lv, HiveSpec o, Vector3 at, float pitch, float swing, float fly, V2 mv, float wind, float strike, float glow, float t)
        {
            float a = 0.24f + 1.0f * wind + 1.45f * strike + 0.05f * Mathf.Sin(t * 2.4f), up = Mathf.Clamp01(a - 0.24f), tint = mTintA;
            var was = mTintCol;
            mTintCol = o.GlowCol; mTintA = Mathf.Max(tint, 0.45f * glow);
            BmPlace(V3(-9f + 2f * up, 0f, 1.6f + 4f * up), V3(Mathf.Cos(a), 0f, -Mathf.Sin(a)), V3(Mathf.Sin(a), 0f, Mathf.Cos(a)));
            bmScale = 1f + 0.13f * glow + 0.015f * Mathf.Sin(t * 5f);
            Vector3 spout = bmO - bmX * (35f * bmScale);
            BmDraw(m.Part("sac", lv));
            mTintCol = was; mTintA = tint;
            if (glow > 0.3f)
                MsGlow(spout.x, spout.y, spout.z, 3.4f * glow, 3.4f * glow, 3.4f * glow, o.GlowCol.WithAlpha(0.7f));
            for (int i = 0; i < 6; i++)
                beeHip[i] = MsAt(V3(3.6f - 3.7f * (i / 2), (i / 2 == 1 ? 5.8f : 5.2f) * (i % 2 == 0 ? 1f : -1f), i / 2 == 1 ? -2.4f : -2f));
            Vector3 fo = msFo, fx = msFx, fy = msFy, fz = msFz;
            MsWhole();
            for (int i = 0; i < 6; i++)
            {
                int n = i / 2, s = i % 2 == 0 ? 1 : -1, turn = (n + i) % 2 == 0 ? 1 : -1;
                float k = swing * turn * 7f * fly, lift = Mathf.Max(0f, Mathf.Cos(swing * 1.57f)) * (turn * swing > 0f ? 4f : 0f) * fly, wide = 1f + 0.1f * wind;
                Vector3 foot = V3((12.5f - 12.5f * n) * wide + mv.X * k, s * (n == 1 ? 21f : 17f) * wide + mv.Y * k, 0.8f + lift);
                BmArm(m.Part("leg", lv), beeHip[i], foot, V3(0f, 0.35f * s, 1f), out _);
            }
            msFo = fo; msFx = fx; msFy = fy; msFz = fz;
        }

        /// The Needler's rounds left, fanned on its back; as it reloads they slide up one by one.
        void BmNeedleFan(BmModel m, int lv, Enemy e)
        {
            float load = e.Phase == 0 ? Mathf.Clamp01(e.SeenT / Game.SecurityReload) * Game.SecurityMag : e.Phase;
            Vector3 u = V3(-0.62f, 0f, 0.78f);
            for (int i = 0; i < Game.SecurityMag; i++)
            {
                float a = (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * 0.29f, h = Mathf.Clamp01(load - i);
                if (h <= 0f)
                    break;
                Vector3 d = u * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a);
                BmPlace(V3(-3.6f, 0f, 6f) + Vector3.up * (Mathf.Sin(a) * 2f) + d * (12f * h - 12f), d, Vector3.right);
                BmDraw(m.Part("needle", lv), 1f, 0.8f);
            }
        }

        /// The Bumble's fists: swinging as it lumbers on, up and pounding by turns when it is on you (`near`).
        void BmBeeFists(BmModel m, int lv, float z, float step, float near, float t)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                float pound = Mathf.Max(0f, Mathf.Sin(t * 9f + (s > 0 ? 0f : Mathf.PI))) * near;
                Vector3 hand = V3(17f + 4.5f * s * step + 8f * pound, s * (14.5f - 4f * near), -9f + 1.2f * Mathf.Sin(t * 2.6f + s) + 7f * near - 4f * pound);
                BmArm(m.Part("arm", lv), V3(4.6f, s * 9f, -2.5f), hand, V3(-0.35f, s, 0.1f), out Vector3 end, 0.8f);
                BmPlace(hand + end * 1.5f, end, Vector3.forward);
                if (s < 0)
                    bmY = -bmY;
                BmDraw(m.Part("fist", lv), 1f, 0.6f);
            }
        }

        /// A lance from its mouth to `tip` ahead, level; it was modelled `long` long.
        void BmBeeLance(BmModel m, int lv, Vector3 mouth, float tip, float length)
        {
            BmRest(V3(mouth.x, 0f, mouth.z));
            BmDraw(m.Part("lance", lv), (tip - mouth.x) / length, 0.4f);
        }

        /// The Stinger's lance crackling as it charges.
        void BmVenom(float tip, float z, float k, int id, float t)
        {
            if (k <= 0f)
                return;
            var lime = Hex(0xc8ff3d);
            float r = 2f + 4f * k + Mathf.Sin(t * 40f) * 0.5f;
            MsGlow(tip, 0f, z, r * 1.7f, r * 1.7f, r * 1.7f, lime.WithAlpha(0.28f));
            MsGlow(tip, 0f, z, r * 0.6f, r * 0.6f, r * 0.6f, lime.Mix(Rgba.White, 0.6f));
            int seed = (int)(t * 26f) + id;
            for (int i = 0; i < 3; i++)
            {
                float a = seed * 1.7f + i * 2.1f, x = tip - 4f - HHash(seed + i) * 26f * k;
                MsArcing(V3(tip, 0f, z), V3(x, Mathf.Cos(a) * 5f, z + Mathf.Sin(a) * 5f), 0.5f, i == 0 ? Rgba.White : lime, seed + i * 11, 4);
            }
        }

        /// The Hornet's lance under its two forelegs, `at` its grip.
        void BmJoust(BmModel m, int lv, Vector3 at, Vector3 shR, Vector3 shL, float wind, float t)
        {
            float shake = wind > 0.7f ? 0.5f * Mathf.Sin(t * 60f) * (wind - 0.7f) / 0.3f : 0f;
            BmRest(at + V3(0f, shake, 0f));
            BmDraw(m.Part("lance", lv));
            BmArm(m.Part("arm", lv), shR, at + V3(-0.6f, 1.6f, 0f), V3(-0.2f, 1f, 0.1f), out _, 0.72f);
            BmArm(m.Part("arm", lv), shL, at + V3(-4.4f, -1.6f, 0f), V3(-0.2f, -1f, 0.1f), out _, 0.72f);
            if (wind > 0.45f)  // a glint running up it once it's cocked
            {
                float k = (wind - 0.45f) / 0.55f;
                MsGlow(at.x + 6f + 32f * k, 0f, at.z + 1f, 1.2f + 1.8f * k, 1.2f + 1.8f * k, 1.2f + 1.8f * k, Rgba.White);
            }
        }

        /// The Comb Shield's plate, standing where MsCombPlate has it: seven cells bowed round it, lost and cracked as in DrawCombPlate
        /// (HiveLook.cs), and the two arms behind it. `w`: figure units to one of the mockup's.
        void BmCombPlate(BmModel m, int lv, Enemy e, float w, Vector3 shR, Vector3 shL, float wind, float t)
        {
            byte st = Game.RiotState(e), crack = Game.RiotCrack(e);
            bool gone = crack >= Game.RiotCracked, low = st == Game.RiotLow, flash = st == Game.RiotWinding && Mathf.Floor(t * 14f) % 2f == 0f || st == Game.RiotLunging;
            float k = BeeEase(1, low ? 1f : 0f), shake = wind > 0.6f ? 0.7f * Mathf.Sin(t * 55f) : 0f;
            Vector3 mid = V3((30f + (st == Game.RiotLunging ? 14f : 0f)) * w - 6f * wind, 14f * w * k + shake, 26f - 11f * k);
            var arm = m.Part("arm", lv);
            for (int s = -1; s <= 1; s += 2)
            {
                float flail = Mathf.Sin(t * 11f + s * 1.3f);
                Vector3 hand = gone ? V3(21f + 3f * flail, s * (17f + 4f * flail), 34f + 7f * Mathf.Sin(t * 13f + s * 2f)) : mid + V3(-4f, s * 5f, -2f);
                BmArm(arm, s > 0 ? shR : shL, hand, V3(-0.2f, s, -0.5f), out _, 0.92f);
            }
            if (gone)
                return;
            float yaw = 0.35f * k, white = mWhite, R = 8f * w * 1.74f;
            Vector3 fx = V3(Mathf.Cos(yaw), Mathf.Sin(yaw), 0f), fy = V3(-Mathf.Sin(yaw), Mathf.Cos(yaw), 0f), fz = Vector3.forward;
            int lost = Mathf.Min(7, crack * 2);
            mWhite = flash ? Mathf.Max(white, 0.55f) : white;
            for (int cell = 0; cell < 7; cell++)
            {
                int rank = System.Array.IndexOf(CombLoss, cell);
                if (rank < lost)
                    continue;
                float an = Mathf.PI / 6f + (cell - 1) * Mathf.PI / 3f, bow = cell > 0 ? 0.2f : 0f;
                Vector3 off = fy * Mathf.Sin(an) - fz * Mathf.Cos(an);
                BmPlace(mid + (cell > 0 ? off * R - fx * (R * 0.1f) : Vector3.zero), fx * Mathf.Cos(bow) + off * Mathf.Sin(bow), fz);
                BmDraw(m.Part(crack > 0 && rank == lost ? "cracked" : cell == 0 ? "crest" : "cell", lv));
            }
            mWhite = white;
        }
    }
}
