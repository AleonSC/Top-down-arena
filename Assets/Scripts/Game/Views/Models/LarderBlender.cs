using UnityEngine;

namespace Arena
{
    /// The Devourer's faction, the Larder, made in Blender (Docs/BlenderModels.md; Tools/Blender/larder.py, drawn by BlenderModel.cs) in the 3D
    /// view, in place of the figures built in code (SculptedLarder.cs), with the same sizes, reach and tells: jaws part as wide, a cleaver
    /// ends where it cuts, a side of meat covers as much. F1, World: Blender Larder switches between the two.
    public partial class ArenaApp
    {
        static bool larderBlenderRead, larderBlender;

        internal static bool LarderBlender
        {
            get
            {
                if (!larderBlenderRead)
                {
                    larderBlenderRead = true;
                    larderBlender = PlayerPrefs.GetInt("larder_blender", 1) != 0;
                }
                return larderBlender;
            }
            set
            {
                larderBlenderRead = true;
                larderBlender = value;
                PlayerPrefs.SetInt("larder_blender", value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        /// The model in place of its figure; false: none, or switched off (the figure built in code then).
        bool BmLarder(Enemy e, float t)
        {
            bmM = LarderBlender ? BmModel.Get(e.Type.ToString()) : null;
            if (bmM == null)
                return false;
            bmLv = BmLevel;
            bmTint = Rgba.White; bmHot = default(Rgba); bmRoot = BmBone.Root;
            switch (e.Type)
            {
                case EnemyType.Gnawling: BmGnawling(e, t); break;
                case EnemyType.Gulper: BmGulper(e, t); break;
                case EnemyType.BileSpitter: BmBileSpitter(e, t); break;
                case EnemyType.Gutworm: BmGutworm(e, t); break;
                case EnemyType.Butcher: BmButcher(e, t); break;
                case EnemyType.CarcassBearer: BmCarcassBearer(e, t); break;
                case EnemyType.HookThrower: BmHookThrower(e, t); break;
                case EnemyType.MawPriest: BmMawPriest(e, t); break;
                case EnemyType.Morsel: BmMorsel(e, t); break;
                default: return false;
            }
            return true;
        }

        // --- The brood ---

        const float LarderRest = 0.55f, LarderLeg = 11f;  // (how far open its jaws are as they were made, how long a leg: REST and LEG in larder.py)

        /// A brood's head, `size` times as big as it was made (`R` across its half), its middle at `c`, its lips parted `open` (0-1) as MsMouth's.
        /// Where its hinge is, turned with its upper jaw.
        BmBone BmJaws(Vector3 c, float R, float open, float size = 1f, float nod = 0f)
        {
            float up = 0.1f + open * 0.5f + nod, down = 0.08f + open * 0.42f - nod;
            var b = new BmBone { O = c - V3(0.55f * R, 0f, 0f), X = V3(Mathf.Cos(up), 0f, Mathf.Sin(up)), Y = Vector3.up, Z = V3(-Mathf.Sin(up), 0f, Mathf.Cos(up)) };
            bmO = b.O; bmX = b.X; bmY = b.Y; bmZ = b.Z;
            bmScale = size; bmWarp = null;
            bmBend = up + down - LarderRest; bmBendX = bmBendZ = 0f;
            BmDraw(bmM.Part("head", bmLv));
            bmBend = 0f;
            return b;
        }

        /// Its four stubs, scurrying as MsStubs has them: `x`, `y` how far out they stand.
        void BmStubs(Enemy e, float x, float y, float hip, float under = 0.8f)
        {
            MsWalk(e, out float swing, out float amt, out V2 mv);
            for (int f = -1; f <= 1; f += 2)
                for (int s = -1; s <= 1; s += 2)
                {
                    float k = swing * s * f * 5f * amt;
                    Vector3 foot = V3(f * x + mv.X * k, s * y + mv.Y * k, 3f + Mathf.Max(0f, k) * 0.5f), from = V3(f * x * under, s * y * under, hip), way = foot - from;
                    BmHang("leg", BmBone.Along(from, way, V3(f, s * 0.8f, 0.4f)), 0f, 1f, way.magnitude / LarderLeg);
                    BmHang("foot", BmBone.Root.Turn(Vector3.zero, 0.3f * Mathf.Max(0f, k) / 5f, f > 0 ? s * 0.35f : s * 0.75f, 0f, foot));
                }
        }

        /// The Gnawling: chomping as it runs; fed, a third bigger, bloodied and full.
        void BmGnawling(Enemy e, float t)
        {
            bool fed = e.LarderStage == Game.GnawFed;
            float R = fed ? 23f : 17.5f, size = R / 17.5f, open = 0.5f + 0.5f * Mathf.Sin(t * (fed ? 12f : 16f) + e.Id);
            if (fed)
                bmTint = new Rgba(0.92f, 0.77f, 0.79f);
            BmStubs(e, 9f, 10.5f, 10f, 0.86f);
            var c = V3(2f, 0f, 11f + R * 0.6f);
            BmJaws(c, R, open, size);
            BmHang("tail", BmBone.Root.Turn(Vector3.zero, 0f, 0.35f * Mathf.Sin(t * 9f + e.Id), 0f, V3(c.x - R, 0f, c.z - 0.25f * R)), 0f, size);
        }

        /// The Gulper: its cheeks fill as it winds up, then it gapes and breathes in, its throat burning.
        void BmGulper(Enemy e, float t)
        {
            float wind = Game.LarderWind(e), breath = Mathf.Sin(t * 2.2f + e.Id);
            bool breathing = e.LarderStage == Game.LarderActing;
            BmStubs(e, 11f, 15f, 12f, 0.75f);
            float fat = 1f + 0.10f * wind + 0.012f * breath;
            BmHang("belly", new BmBone { O = V3(-7f, 0f, 17f), X = V3(fat, 0f, 0f), Y = V3(0f, fat * (1f + 0.04f * wind), 0f), Z = V3(0f, 0f, fat) });
            var c = V3(3f, 0f, 24f);
            bmHot = breathing ? new Rgba(1f, 0.40f + 0.20f * Mathf.Sin(t * 23f), 0.22f) : default(Rgba);  // (its gullet: the only light in it)
            BmJaws(c, 21f, breathing ? 1f + 0.08f * Mathf.Sin(t * 30f) : 0.14f * (1f - wind) + 0.02f * breath);
            bmHot = default(Rgba);
            float puff = breathing ? 0f : wind;
            if (puff > 0.02f)
                for (int s = -1; s <= 1; s += 2)
                    BmHang("cheek", new BmBone { O = c + V3(2f, s * 15f, 0f), X = Vector3.right, Y = V3(0f, s * (0.46f + 0.54f * puff), 0f), Z = V3(0f, 0f, 0.63f + 0.37f * puff) }, -1f);
        }

        /// The Bile Spitter: its sac swells as it winds up and empties as it throws, bubbles climbing in it.
        void BmBileSpitter(Enemy e, float t)
        {
            float swell = 0f;
            if (GasLobOf(e, out float age, out float throwAt, out float flight))
                swell = age < throwAt ? Mathf.Clamp01(age / Mathf.Max(0.01f, throwAt)) : Mathf.Clamp01(1f - (age - throwAt) / 0.25f);
            BmStubs(e, 9f, 12f, 12f, 0.75f);
            BmHang("belly", BmBone.Root.Turn(Vector3.zero, 0f, 0f, 0f, V3(-4f, 0f, 18f)));
            float R = 13f * (1f + 0.3f * swell) + Mathf.Sin(t * 3f + e.Id) * 0.4f, slosh = 0.05f * Mathf.Sin(t * 2.6f + e.Id);
            Vector3 sac = V3(-13f, 0f, 27f + R * 0.55f);
            var on = BmBone.Root.Turn(Vector3.zero, -0.12f + slosh, 0f, 0.7f * slosh, sac);
            BmHang("sac", on, 0f, R / 13f);
            for (int k = 0; k < 3; k++)
            {
                float u = MathX.Fmod(t * (0.55f + 0.5f * swell) + k * 0.333f + e.Id * 0.17f, 1f), a = k * 2.3f + Mathf.Floor(t * (0.55f + 0.5f * swell) + k * 0.333f + e.Id * 0.17f) * 1.7f, z = -0.1f + 0.86f * u, r = Mathf.Sqrt(1f - z * z) * 0.93f;
                BmHang("bubble", new BmBone { O = on.At(V3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z) * R), X = Vector3.right, Y = Vector3.up, Z = Vector3.forward }, 0f, (0.6f + 1.5f * u) * (u > 0.93f ? 1.35f : 1f));
            }
            BmJaws(V3(6f, 0f, 23f), 15.5f, 0.15f + 0.7f * swell);
        }

        const float LarderSeg = 10.2f;  // (how long each of the Gutworm's rings is: SEG in larder.py)
        float bmgT, bmgWave;
        System.Func<Vector3, float, Vector3> bmgWarp;

        /// How high its body's middle lies, `k` rings behind its head.
        static float GutHigh(float k) => k < 1f ? Mathf.Lerp(21f, 16f, k) : Mathf.Max(14.5f - 1.75f * k, 19f - 3f * k);

        Vector3 BmGutAt(Vector3 p, float w)
        {
            float k = Mathf.Max(0f, -p.x / LarderSeg), wide = (2f + k) * Mathf.Min(1f, k), a = bmgT * 9f - k * 0.75f + bmgWave;
            float slope = (wide * -0.75f * Mathf.Cos(a) + (k < 1f ? 2f + 2f * k : 1f) * Mathf.Sin(a)) / LarderSeg, rise = (GutHigh(k + 0.1f) - GutHigh(k)) * 10f / LarderSeg;
            float s = 1f / Mathf.Sqrt(1f + slope * slope), c = 1f / Mathf.Sqrt(1f + rise * rise);
            Vector3 at = V3(-4f + (p.x > 0f ? p.x : -k * LarderSeg), wide * Mathf.Sin(a), GutHigh(k));
            return at + V3(slope * s, s, 0f) * p.y + V3(rise * c, 0f, c) * p.z;
        }

        /// The Gutworm: its body wriggling out behind its mouth.
        void BmGutworm(Enemy e, float t)
        {
            bmgT = t; bmgWave = e.Id;
            if (bmgWarp == null)
                bmgWarp = BmGutAt;
            BmPlace(Vector3.zero, Vector3.right, Vector3.forward);
            bmWarp = bmgWarp;
            BmDraw(bmM.Part("body", bmLv));
            bmWarp = null;
            BmJaws(V3(3f, 0f, 21f + Mathf.Sin(t * 5f + e.Id)), 17f, 0.4f + 0.4f * Mathf.Sin(t * 10f + e.Id));
        }

        // --- The butchers (their sleeves and hands as the cult's: CultBlender.cs) ---

        /// One standing: its hips and chest leaning into its walk, its robe, apron and cape hung on them, its hood nodded `nod` and turned
        /// `look`; `onRobe`: how the maw in its robe moves. How far it bobs.
        float BmApron(Enemy e, float t, Vector3 lean, out BmBone chest, float nod = 0f, float look = 0f, System.Func<Vector3, float, Vector3> onRobe = null, float wave = 0.55f)
        {
            MsWalk(e, out float swing, out float amt, out V2 mv);
            float b = Mathf.Abs(swing) * amt, breath = 0.3f * Mathf.Sin(t * 1.9f + e.Id * 1.3f);
            Vector3 trail = V3(-mv.X, -mv.Y, 0f) * (4f * amt) + V3(0f, swing * amt * 2.4f, 0f);
            var hips = bmRoot.Turn(V3(0f, 0f, 20f), lean.x * 0.4f + 0.09f * mv.X * amt, lean.y * 0.4f, lean.z * 0.5f - 0.05f * mv.Y * amt + 0.06f * swing * amt, V3(0f, 0f, b));
            chest = hips.Turn(V3(0f, 0f, 24f), lean.x * 0.6f, lean.y * 0.6f, lean.z * 0.5f, V3(0f, 0f, breath));
            BmCloth("robe", hips, V3(0f, 0f, 26f), trail, wave + amt, t + e.Id, 1f, 0.85f);
            if (onRobe != null)
            {
                bmWarp = onRobe;
                BmDraw(bmM.Part("maw", bmLv), 1f, 0.4f);
            }
            BmCloth("mantle", chest, V3(0f, 0f, 33f), trail * 0.25f, 0.25f + 0.3f * amt, t + e.Id, 1f, 0.3f, 0f, 1.2f);
            BmHang("hood", chest.Turn(V3(0f, 0f, 35.5f), nod + 0.03f * Mathf.Sin(t * 1.3f + e.Id), look), 0.8f);
            return b;
        }

        /// The Butcher: its cleaver raised back over the wind-up, swept across its front in the chop, its body turning with it.
        void BmButcher(Enemy e, float t)
        {
            float wind = Game.LarderWind(e), chop = e.LarderStage == Game.LarderActing ? 1f - Mathf.Clamp01(e.LarderT / Game.ChopFlash) : -1f;
            float a = chop >= 0f ? 1.4f - chop * 2.8f : 0.75f + wind * 0.9f, rise = chop >= 0f ? 0f : 0.35f + wind * 0.75f, turn = chop >= 0f ? 0.45f - 0.95f * chop : 0.40f * wind;
            CultEaseFor(e, t, chop >= 0f || wind > 0f ? 60f : 9f);
            Vector3 lean = CultEase(3, V3(chop >= 0f ? 0.20f : 0.04f - 0.12f * wind, turn, 0f));
            float b = BmApron(e, t, lean, out var chest, chop >= 0f ? 0.1f : -0.06f * wind, -0.5f * lean.y);
            Vector3 q = V3(-Mathf.Sin(a), Mathf.Cos(a), 0f), d = V3(Mathf.Cos(a) * Mathf.Cos(rise), Mathf.Sin(a) * Mathf.Cos(rise), Mathf.Sin(rise));
            Vector3 hand = CultEase(0, MsRound(a, 17f, 25f + (chop >= 0f ? 0f : wind * 13f))) + V3(0f, 0f, b);
            d = CultEase(1, d).normalized;
            Vector3 back = CultEase(2, chop >= 0f ? q : Vector3.Cross(d, q));  // (chopping, its edge leads)
            CultGrip(1, chest.At(V3(0f, 9.5f, 30.5f)), hand, d);
            CultReach(-1, chest.At(V3(0f, -9.5f, 30.5f)), V3(13f, -9f, 20f + b), V3(0.75f, 0.4f, -0.5f), V3(0.5f, -0.4f, 0.8f), out _);
            BmHang("cleaver", BmBone.Along(hand, d, back), 0.4f);
        }

        /// The Carcass Bearer: its side of meat held before it, torn as it wears; flashing before the bash, held low after. Broken, it's gone.
        void BmCarcassBearer(Enemy e, float t)
        {
            int crack = Game.RiotCrack(e);
            byte st = Game.RiotState(e);
            bool broken = crack >= Game.RiotCracked, low = st == Game.RiotLow, push = st == Game.RiotLunging, wind = st == Game.RiotWinding;
            CultEaseFor(e, t, push ? 40f : 12f);
            Vector3 lean = CultEase(1, V3(push ? 0.30f : low ? 0.22f : wind ? -0.10f : 0.06f, 0f, 0f)), hold = CultEase(0, V3(push ? 34f : wind ? 24f : 26f, low ? 0.45f : 0f, low ? 14f : 23f));
            float b = BmApron(e, t, lean, out var chest, broken ? 0.12f : -0.02f);
            for (int s = -1; s <= 1; s += 2)
                if (broken)
                    CultReach(s, chest.At(V3(0f, s * 10f, 30f)), V3(8f, s * 12f, 16f + b), V3(0.6f, s * -0.2f, -0.7f), V3(0.6f, s * 0.4f, 0.6f), out _);
                else
                    CultReach(s, chest.At(V3(0f, s * 10f, 30f)), V3(hold.x - 9f, s * 12f, hold.z + 2f), V3(0.75f, s * 0.35f, 0.55f), V3(-0.55f, 0f, 0.8f), out _);
            if (broken)
                return;
            float flash = wind ? (Mathf.Sin(t * 50f) > 0f ? 1f : 0.3f) : 0f;
            bmTint = new Rgba(1f + flash, 1f + 1.25f * flash, 1f + 1.2f * flash);
            var slab = BmBone.Root.Turn(Vector3.zero, -hold.y, 0f, 0.02f * Mathf.Sin(t * 1.9f + e.Id), V3(hold.x, 0f, hold.z));
            BmHang("meat", slab);
            for (int k = 0; k < Mathf.Min(3, crack); k++)
                BmHang("tear" + k, slab);
            bmTint = Rgba.White;
        }

        /// The Hook Thrower: a meat hook swung round on its chain while it waits; its hand empty, thrust out, while the hook is.
        void BmHookThrower(Enemy e, float t)
        {
            bool swinging = e.Phase == 0;
            float a = t * (5f + (e.PhaseT < 1f ? 6f : 0f)) + e.Id;
            if (e.Phase == 4)  // open after a miss
            {
                float k = 1.35f + 0.25f * Mathf.Sin(t * 16f);
                bmTint = new Rgba(k, k, k);
            }
            CultEaseFor(e, t, swinging ? 9f : 22f);
            Vector3 lean = CultEase(1, swinging ? V3(0.03f + 0.03f * Mathf.Cos(a), 0.12f + 0.05f * Mathf.Sin(a), 0f) : V3(0.24f, -0.25f, 0f));
            float b = BmApron(e, t, lean, out var chest, 0f, -0.6f * lean.y);
            Vector3 hand = CultEase(0, swinging ? V3(8f, 15f, 40f) : V3(17f, 7f, 28f)) + V3(0f, 0f, b);
            Vector3 d = MsRound(a, 1f, 0f), q = MsRound(a + MathX.Pi / 2f, 1f, 0f);
            CultGrip(1, chest.At(V3(0f, 9.5f, 30.5f)), hand + (swinging ? d * 0.8f : Vector3.zero), swinging ? V3(0f, 0.15f, 1f) : V3(0.9f, 0f, 0.4f));
            CultReach(-1, chest.At(V3(0f, -9.5f, 30.5f)), V3(12f, -10f, 21f + b), V3(0.75f, 0.4f, -0.5f), V3(0.5f, -0.4f, 0.8f), out _);
            if (!swinging)
                return;
            Vector3 end = hand + d * 27f + V3(0f, 0f, 3f), along = end - hand;
            for (int k = 0; k < 6; k++)
                BmHang("link", BmBone.Along(hand + along * ((k + 0.35f) / 6f), along, k % 2 == 0 ? Vector3.forward : q), 0f, 0.92f);
            var hook = BmBone.Along(end, d, Vector3.forward);
            BmHang("hook", Vector3.Dot(hook.Y, q) < 0f ? hook.Mirror() : hook);
        }

        float bmpGape;
        System.Func<Vector3, float, Vector3> bmpWarp;

        /// Its maw on its robe as that hangs, its lips parted.
        Vector3 BmMawInRobe(Vector3 p, float w)
        {
            p.y += (p.y < 0f ? -1f : 1f) * w * bmpGape;
            return BmClothAt(p, Mathf.Clamp01((27f - p.z) / 26f));
        }

        /// The Maw Priest: the maw in its robe chewing, wide and burning as it charges, its hands lifted.
        void BmMawPriest(Enemy e, float t)
        {
            float ch = e.Winding ? 0.5f + 0.5f * Mathf.Sin(t * 14f) : 0f, gape = 0.35f + 0.65f * ch;
            CultEaseFor(e, t, 12f);
            Vector3 lean = CultEase(1, e.Winding ? V3(-0.10f, 0f, 0f) : V3(0.04f, 0f, 0f));
            bmpGape = 2.6f * (gape - 0.35f) + (e.Winding ? 0f : 0.35f * Mathf.Sin(t * 2.4f + e.Id));
            if (bmpWarp == null)
                bmpWarp = BmMawInRobe;
            bmHot = new Rgba(1f, 0.42f, 0.34f, 0.72f * ch);
            float b = BmApron(e, t, lean, out var chest, e.Winding ? -0.16f : 0.02f, 0.06f * Mathf.Sin(t * 0.8f + e.Id), bmpWarp);
            bmHot = default(Rgba);
            BmHang("ruff", chest, 1.4f);
            Vector3 at = CultEase(0, e.Winding ? V3(11f, 17f, 40f) : V3(9f, 12f, 23f));
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 way = e.Winding ? V3(0.30f, s * 0.25f, 0.95f) : V3(0.85f, s * -0.25f, -0.25f), to = BmSleeve("sleeve", chest.At(V3(0f, s * 9.5f, 30.5f)), V3(at.x, s * at.y, at.z + b), V3(-0.5f, s * 0.9f, -0.7f), out _, 24f, -1.2f);
                CultHand("open", s, to + way * (e.Winding ? 3f : -0.4f), way, e.Winding ? V3(-1f, 0f, 0.3f) : V3(0.2f, s * 0.35f, 0.9f));
            }
        }

        /// A Morsel: a joint on its bone, bobbing, turning a little.
        void BmMorsel(Enemy e, float t) => BmHang("meat", BmBone.Root.Turn(Vector3.zero, -0.35f, 0.10f * Mathf.Sin(t * 2.1f + e.Id), 0.12f * Mathf.Sin(t * 2.7f + e.Id), V3(-3f, 0f, 18f + 1.4f * Mathf.Sin(t * 5f + e.Id))));
    }
}
