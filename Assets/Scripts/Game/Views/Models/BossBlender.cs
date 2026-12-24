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
            int lv = BmLevel;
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
            bmTint = Rgba.White; bmHot = default(Rgba); bmRoot = BmBone.Root;
            return bmM;
        }

        /// A part of a figure turned about a joint: takes a place in the model, as it stands, to where the pose has it.
        struct BmBone
        {
            public Vector3 O, X, Y, Z;

            public static readonly BmBone Root = new BmBone { X = Vector3.right, Y = Vector3.up, Z = Vector3.forward };

            public Vector3 At(Vector3 p) => O + X * p.x + Y * p.y + Z * p.z;
            public Vector3 Way(Vector3 d) => X * d.x + Y * d.y + Z * d.z;

            /// Its other side: what is modelled on the left, on the right.
            public BmBone Mirror() => new BmBone { O = O, X = X, Y = -Y, Z = Z };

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

        /// A group of the boss's, hung on `b`; `sx`: stretched along its x.
        void BmHang(string group, BmBone b, float bias = 0f, float scale = 1f, float sx = 1f)
        {
            bmO = b.O; bmX = b.X; bmY = b.Y; bmZ = b.Z;
            bmBend = 0f; bmScale = scale; bmWarp = null;
            BmDraw(bmM.Part(group, bmLv), sx, bias);
        }

        /// A limb of two pieces, `a` and `b` long as modelled (`a1`: how far to its end, a hand's middle), from `from` to `to`, its joint
        /// toward `bend` (each piece's z): stretched no more than a tenth. Where its end is; `end`: which way its far half runs.
        Vector3 BmLimb(string upper, string lower, float a, float a1, Vector3 from, Vector3 to, Vector3 bend, out Vector3 end, float bias = 0f)
        {
            Vector3 d = to - from;
            float far = d.magnitude, most = (a + a1) * 1.1f;
            if (far > most)
                to = from + d * (most / far);
            Vector3 joint = BmKnee(from, to, a, a1, bend);
            float s0 = (joint - from).magnitude / a, s1 = (to - joint).magnitude / a1;
            end = (to - joint).normalized;
            BmHang(upper, BmBone.Along(from, joint - from, bend), bias, 1f, s0);
            BmHang(lower, BmBone.Along(joint, end, bend), bias, 1f, s1);
            return to;
        }

        /// As near `to` as an arm `len` long gets from `from` (stretched no more than a tenth).
        static Vector3 BmReach(Vector3 from, Vector3 to, float len)
        {
            float far = (to - from).magnitude;
            return far > len * 1.1f ? from + (to - from) * (len * 1.1f / far) : to;
        }

        /// Which way along the arena's floor `d` is, in the figure's frame.
        Vector3 BmToward(V2 d)
        {
            var v = V3(d.X * mDir.X + d.Y * mDir.Y, d.X * mSide.X + d.Y * mSide.Y, 0f);
            return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.right;
        }

        /// An arm in a sleeve, one piece `len` long at rest that bends at its middle by its weight, from `from` to `to`, its elbow toward
        /// `bend`, stretched no more than a tenth. Where its wrist is; `end`: which way its far half runs.
        Vector3 BmSleeve(string group, Vector3 from, Vector3 to, Vector3 bend, out Vector3 end, float len = 24f, float bias = 0f)
        {
            to = BmReach(from, to, len);
            float half = len * 0.5f, stretch = Mathf.Max(1f, (to - from).magnitude / (len * 0.998f));
            Vector3 joint = BmKnee(from, to, half * stretch, half * stretch, bend), up = (joint - from).normalized;
            end = (to - joint).normalized;
            BmPlace(from, up, bend);
            bmBend = Mathf.Acos(Mathf.Clamp(Vector3.Dot(up, end), -1f, 1f));
            bmBendX = half; bmBendZ = 0f;
            BmDraw(bmM.Part(group, bmLv), stretch, bias);
            return to;
        }

        /// A hand closed round a rod: the group's wrist at `at`, its arm coming along `end`; `s` its side (1 left, -1 right).
        void BmFist(string group, Vector3 at, Vector3 end, Vector3 rod, int s, float bias = 0f) => BmHang(group, BmBone.Along(at, end, Vector3.Cross(end, rod) * -s), bias);

        // What a pose goes to, reached smoothly, so one gesture flows into the next: a boss's own places by its key
        class BmFlow
        {
            public float T;
            public readonly Vector3[] V = new Vector3[10];
        }

        readonly System.Collections.Generic.Dictionary<int, BmFlow> bmFlows = new System.Collections.Generic.Dictionary<int, BmFlow>();
        BmFlow bmFlow;
        float bmFlowK, bmFlowDt;

        /// Before BmEase: whose pose it is, and how fast it goes (a second's share, about 1 / `rate` s to get there).
        void BmEaseFor(int key, float t, float rate)
        {
            if (!bmFlows.TryGetValue(key, out bmFlow))
            {
                if (bmFlows.Count > 24)
                    bmFlows.Clear();
                bmFlows[key] = bmFlow = new BmFlow { T = -99f };
            }
            bmFlowDt = t - bmFlow.T;
            bmFlowK = bmFlowDt < 0f || bmFlowDt > 0.4f ? 1f : 1f - Mathf.Exp(-rate * bmFlowDt);  // (unseen for a while: there at once)
            bmFlow.T = t;
        }

        Vector3 BmEase(int i, Vector3 to) => bmFlow.V[i] = Vector3.Lerp(bmFlow.V[i], to, bmFlowK);

        /// -1 to 1, an attack every `every` seconds, `since` the last (below 0: before the first): drawn back, struck through in `quick`, and back.
        static float BmStrike(float since, float every, float quick = 0.16f)
        {
            if (since < 0f)
                return -TEase(1f + since / Mathf.Min(0.6f, every));
            float c = since % every;
            return c < quick ? -1f + 2f * TEase(c / quick) : 1f - 2f * TEase((c - quick) / (every * 0.8f - quick));
        }

        // A cloth hung on a bone, the further down its weight says the looser: what BmClothAt needs of it
        BmBone bmRoot = BmBone.Root, bmcOn;  // (bmRoot: the whole figure turned, for one that spins)
        Vector3 bmcPull, bmcDrift;
        float bmcWave, bmcT, bmcWide, bmcHang, bmcRag;
        System.Func<Vector3, float, Vector3> bmcWarp;

        /// A group of cloth hung on `on` at `top`: its loose end hangs on down however that turns (as far as `hang`), trails by `pull`,
        /// ripples `wave` far, `wide` times as wide; `rag`: its hem torn up that far.
        void BmCloth(string group, BmBone on, Vector3 top, Vector3 pull, float wave, float t, float wide = 1f, float hang = 0.8f, float rag = 0f, float bias = 0f)
        {
            bmcOn = on; bmcPull = bmRoot.Way(pull); bmcDrift = on.At(top) - bmRoot.At(top);
            bmcWave = wave; bmcT = t; bmcWide = wide; bmcHang = hang; bmcRag = rag;
            if (bmcWarp == null)
                bmcWarp = BmClothAt;
            BmPlace(Vector3.zero, Vector3.right, Vector3.forward);
            bmWarp = bmcWarp;
            BmDraw(bmM.Part(group, bmLv), 1f, bias);
        }

        Vector3 BmClothAt(Vector3 p, float w)
        {
            if (w <= 0f)
                return bmcOn.At(p);
            p.y *= 1f + (bmcWide - 1f) * w;
            if (bmcRag > 0f)
                p.z += bmcRag * w * w * w * w * Mathf.Abs(Mathf.Sin(p.y * 0.7f + p.x * 0.4f) + 0.4f * Mathf.Sin(p.y * 1.9f));
            float ripple = Mathf.Sin(bmcT * 4.5f - w * 4f + p.y * 0.28f) * bmcWave * w, far = Mathf.Pow(w, 1.5f);
            p.x += ripple; p.y += ripple * 0.35f;
            Vector3 v = Vector3.Lerp(bmcOn.At(p), bmRoot.At(p) + bmcDrift, Mathf.Sqrt(w) * bmcHang) + bmcPull * far;
            v.z = Mathf.Max(0.5f, v.z);
            return v;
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
