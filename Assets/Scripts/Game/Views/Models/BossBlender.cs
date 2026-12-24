using UnityEngine;

namespace Arena
{
    /// The bosses made in Blender (Docs/BlenderModels.md; Tools/Blender/), in the 3D view. Those with their poses stand in for the figures
    /// built in code (F1, World: Blender bosses, on by default); the rest are models to look at, standing as they were modelled
    /// (F1, World: those still unposed, off by default). Here: the switches, and the joints a pose turns its groups about.
    public partial class ArenaApp
    {
        static bool bossBlenderRead, bossBlender, bossUnposed;

        static void BossBlenderRead()
        {
            if (bossBlenderRead)
                return;
            bossBlenderRead = true;
            bossBlender = PlayerPrefs.GetInt("boss_posed", 1) != 0;
            bossUnposed = PlayerPrefs.GetInt("boss_blender", 0) != 0;
        }

        /// The bosses with their poses.
        internal static bool BossBlender
        {
            get { BossBlenderRead(); return bossBlender; }
            set
            {
                BossBlenderRead();
                bossBlender = value;
                PlayerPrefs.SetInt("boss_posed", value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        /// The bosses still without.
        internal static bool BossUnposed
        {
            get { BossBlenderRead(); return bossUnposed; }
            set
            {
                BossBlenderRead();
                bossUnposed = value;
                PlayerPrefs.SetInt("boss_blender", value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        internal static float BossTurn = float.NaN;  // (previews: their facing, whatever the figure's own)
        internal static int BossLevel = -1;          // (previews: their fineness, whatever their size)

        /// The boss's model in place of its figure, all its groups as modelled; false: none, or switched off. `facing`: it was modelled as
        /// you see it (x toward you, z up the screen), `lift` its middle's height.
        bool BmStand(string name, float lift = 0f, bool facing = false)
        {
            var m = BossUnposed ? BmModel.Get(name) : null;
            if (m == null)
                return false;
            if (!facing)
                BmTurnTo();
            int lv = BossLevel >= 0 ? BossLevel : BmLevel;
            Vector3 at = V3(0f, 0f, lift), up = Vector3.forward, to = Vector3.right;
            if (facing)
                MsScreen(at, out _, out up, out to);
            foreach (string g in m.Groups)
            {
                BmPlace(at, to, up);
                BmDraw(m.Part(g, lv));
            }
            return true;
        }

        void BmTurnTo()
        {
            if (float.IsNaN(BossTurn))
                return;
            float hand = mDir.X * mSide.Y - mDir.Y * mSide.X;
            mDir = V2.FromAngle(Mathf.PI / 2f + BossTurn);
            mSide = new V2(-mDir.Y, mDir.X) * hand;
        }

        // --- Joints ---

        BmModel bmM;  // the boss being drawn and its fineness
        int bmLv;

        /// The boss's model to pose, or null: none, or switched off (its figure built in code then).
        BmModel BmBoss(string name)
        {
            bmM = BossBlender ? BmModel.Get(name) : null;
            if (bmM == null)
                return null;
            BmTurnTo();
            bmLv = BossLevel >= 0 ? BossLevel : BmLevel;
            bmTint = Rgba.White; bmHot = default(Rgba);
            return bmM;
        }

        /// A part of a figure turned about a joint: takes a place in the model, as it stands, to where the pose has it.
        struct BmBone
        {
            public Vector3 O, X, Y, Z;

            public static readonly BmBone Root = new BmBone { X = Vector3.right, Y = Vector3.up, Z = Vector3.forward };

            public Vector3 At(Vector3 p) => O + X * p.x + Y * p.y + Z * p.z;
            public Vector3 Way(Vector3 d) => X * d.x + Y * d.y + Z * d.z;

            /// What hangs on this at `joint`: nodded forward by `pitch`, turned to its left by `yaw`, tipped to its right by `roll`, moved by `by`.
            public BmBone Turn(Vector3 joint, float pitch, float yaw = 0f, float roll = 0f, Vector3 by = default(Vector3))
            {
                float cp = Mathf.Cos(pitch), sp = Mathf.Sin(pitch), cy = Mathf.Cos(yaw), sy = Mathf.Sin(yaw), cr = Mathf.Cos(roll), sr = Mathf.Sin(roll);
                Vector3 x = new Vector3(cy * cp, sy * cp, -sp), y = new Vector3(-sy * cr + cy * sp * sr, cy * cr + sy * sp * sr, cp * sr), z = new Vector3(sy * sr + cy * sp * cr, -cy * sr + sy * sp * cr, cp * cr);
                var b = new BmBone { X = Way(x), Y = Way(y), Z = Way(z) };
                b.O = At(joint + by) - (b.X * joint.x + b.Y * joint.y + b.Z * joint.z);
                return b;
            }

            /// A frame of its own at `at` (a limb's piece, modelled from its joint): x along `x`, z near `z`.
            public static BmBone Along(Vector3 at, Vector3 x, Vector3 z)
            {
                var b = new BmBone { O = at, X = x.normalized };
                b.Y = Vector3.Cross(z, b.X);
                if (b.Y.sqrMagnitude < 1e-5f)
                    b.Y = Vector3.Cross(Mathf.Abs(b.X.z) < 0.9f ? Vector3.forward : Vector3.right, b.X);
                b.Y = b.Y.normalized;
                b.Z = Vector3.Cross(b.X, b.Y);
                return b;
            }
        }

        /// A group of the boss's, hung on `b`.
        void BmHang(string group, BmBone b, float bias = 0f, float scale = 1f)
        {
            bmO = b.O; bmX = b.X; bmY = b.Y; bmZ = b.Z;
            bmBend = 0f; bmScale = scale; bmWarp = null;
            BmDraw(bmM.Part(group, bmLv), 1f, bias);
        }

        /// The joint between two bones `a` and `b` long from `from` to `to`, toward `bend`; too far to reach: both stretched.
        static Vector3 BmKnee(Vector3 from, Vector3 to, float a, float b, Vector3 bend)
        {
            Vector3 d = to - from;
            float dist = Mathf.Max(0.1f, d.magnitude);
            Vector3 dir = d / dist;
            if (dist >= a + b)
                return from + dir * (dist * a / (a + b));
            float l = Mathf.Max(dist, Mathf.Abs(a - b) + 0.01f), along = (l * l + a * a - b * b) / (2f * l);
            return from + dir * along + (bend - dir * Vector3.Dot(bend, dir)).normalized * Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
        }
    }
}
