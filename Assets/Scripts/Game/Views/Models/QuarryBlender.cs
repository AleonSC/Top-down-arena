using UnityEngine;

namespace Arena
{
    /// The Colossus's faction, the Quarry, made in Blender (Docs/BlenderModels.md; Tools/Blender/quarry.py, drawn by BlenderModel.cs) in the 3D
    /// view, in place of the figures built in code (SculptedQuarry.cs), with the same sizes, reach and tells: a pickaxe comes down across its
    /// cone, a Slab Bearer's slab breaks as it cracks, a Stomper's foot rises and burns before it lands. F1, World: Blender Quarry switches
    /// between the two.
    public partial class ArenaApp
    {
        static bool quarryBlenderRead, quarryBlender;

        internal static bool QuarryBlender
        {
            get
            {
                if (!quarryBlenderRead)
                {
                    quarryBlenderRead = true;
                    quarryBlender = PlayerPrefs.GetInt("quarry_blender", 1) != 0;
                }
                return quarryBlender;
            }
            set
            {
                quarryBlenderRead = true;
                quarryBlender = value;
                PlayerPrefs.SetInt("quarry_blender", value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        /// The model to pose next; false: none, or switched off (the figure built in code then).
        bool BmQuarry(string name)
        {
            bmM = QuarryBlender ? BmModel.Get(name) : null;
            if (bmM == null)
                return false;
            bmLv = BossLevel >= 0 ? BossLevel : BmLevel;
            bmTint = Rgba.White; bmHot = default(Rgba); bmRoot = BmBone.Root;
            return true;
        }

        static readonly Rgba QuarryWhiteHot = new Rgba(1f, 0.82f, 0.38f);  // what its magma heats up to

        // --- Living stone -----------------------------------------------------------------------------------------------

        /// Rubble: one of three split boulders, rolling the way it goes, its eyes riding ahead of it and never leaving you.
        bool BmRubble(Enemy e, float t)
        {
            if (!BmQuarry("Rubble"))
                return false;
            float roll = (e.Disp.X + e.Disp.Y * 0.7f) / e.Radius, hop = Mathf.Abs(Mathf.Sin(roll * 1.5f)) * 1.5f, beat = Mathf.Sin(t * 5f + e.Id);
            Vector3 c = V3(0f, 0f, 19.6f + hop);
            bmHot = QuarryWhiteHot.WithAlpha(0.12f + 0.10f * beat);
            BmHang(e.Id % 3 == 0 ? "rock0" : e.Id % 3 == 1 ? "rock1" : "rock2", BmAt(c, roll, 0.35f * Mathf.Sin(e.Id * 2.4f)));
            bmHot = default(Rgba);
            BmHang("eyes", BmAt(c, 0.05f * Mathf.Sin(roll * 3f), 0.06f * Mathf.Sin(t * 1.3f + e.Id)), 4f);
            return true;
        }

        /// A golem's trunk, legs and head: `lean`: pitch, yaw and roll of its chest; `lift`: how high its stamping foot is; `sink`: how far its
        /// weight drops. Where its chest is.
        BmBone BmGolem(Enemy e, float t, Vector3 lean, float lift, float sink, bool stamps, Vector3 nod, float wide = 1f)
        {
            MsWalk(e, out float swing, out float amt, out V2 mv);
            float bob = Mathf.Abs(swing) * amt * 1.6f + lift * 2.4f - sink, breath = Mathf.Sin(t * 1.6f + e.Id);
            var hips = bmRoot.Turn(V3(0f, 0f, 19f), 0.35f * lean.x, 0.35f * lean.y + 0.07f * swing * amt, 0.05f * swing * amt + 0.5f * lean.z, V3(0f, 0.8f * lift, bob));
            var chest = hips.Turn(V3(0f, 0f, 22f), 0.65f * lean.x + 0.05f * mv.X * amt, 0.65f * lean.y - 0.13f * swing * amt, 0.5f * lean.z - 0.05f * swing * amt, V3(0f, 0f, 0.3f * breath));
            for (int s = -1; s <= 1; s += 2)
            {
                float k = swing * s * 7f * amt, up = s < 0 ? lift : 0f, high = Mathf.Max(0f, Mathf.Cos(swing * 1.57f)) * (s * swing > 0f ? 3.5f : 0f) * amt;
                Vector3 foot = V3(mv.X * k + up * 9f, s * 10.5f * wide + mv.Y * k, 5f + high + up * 13f);
                foot = BmLimb("thigh", "shin", 7.5f, 7.5f, hips.At(V3(0f, s * 8.2f * wide, 18f)), foot, V3(1f, 0.25f * s, 0f), out _);
                bool hot = stamps && s < 0;
                if (hot)
                    bmHot = QuarryWhiteHot.WithAlpha(0.85f * Mathf.Max(lift, 0.6f * Mathf.Clamp01(sink / 3f)));
                BmHang(hot ? "stomp" : "foot", BmAt(foot, 0.05f * high - 0.28f * up, 0.12f * s), 0.3f, 1f + 0.12f * up);
                bmHot = default(Rgba);
            }
            BmHang("hips", hips);
            bmHot = QuarryWhiteHot.WithAlpha(0.10f + 0.08f * breath + 0.75f * lift);
            BmHang("chest", chest);
            bmHot = QuarryWhiteHot.WithAlpha(0.5f * lift);
            BmHang("head", chest.Turn(Vector3.zero, nod.x - 0.6f * lean.x + 0.02f * breath, nod.y - 0.5f * lean.y + 0.05f * Mathf.Sin(t * 0.7f + e.Id), nod.z, V3(9.4f, 0f, 41.6f)), 0.6f);
            bmHot = default(Rgba);
            return chest;
        }

        /// A golem's arm from its shoulder, its fist to `to`; `upper`, `fore`: which of its arms. Where its end is, and `end`, which way it runs.
        Vector3 BmGolemArm(string upper, string fore, BmBone chest, Vector3 shoulder, Vector3 to, Vector3 bend, out Vector3 end) => BmLimb(upper, fore, 13f, 13f, chest.At(shoulder), to, bend, out end);

        /// The Stomper: its foot rises, the magma in it whiter and whiter, its fists with it; then all its weight comes down on it.
        bool BmStomper(Enemy e, float t)
        {
            if (!BmQuarry("Stomper"))
                return false;
            MsWalk(e, out float swing, out float amt, out _);
            float lift = Game.StomperLift(e), k = swing * amt * 6f, high = TEase(lift);
            float slam = e.Stomp != null && e.Stomp.Warn <= 0f ? Mathf.Clamp01(1f - (e.Stomp.Radius - e.Radius - 6f) / 110f) : 0f;  // (the ring it sent out: 0 once it's well away)
            float shake = lift > 0.55f ? (lift - 0.55f) * 1.2f * Mathf.Sin(t * 55f) : 0f;
            var chest = BmGolem(e, t, V3(0.04f - 0.16f * high + 0.30f * slam, -0.10f * high + 0.10f * slam, 0.10f * high), high, 3f * slam, true, V3(0.05f - 0.10f * high + 0.1f * slam, 0f, 0f));
            bmHot = QuarryWhiteHot.WithAlpha(0.6f * high);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 to = Vector3.Lerp(s > 0 ? V3(8f - k, 23f, 15.5f) : V3(8f + k, -23f, 15.5f), s > 0 ? V3(9f, 27f, 33f + shake) : V3(1f, -27f, 35f + shake), high);
                to = Vector3.Lerp(to, s > 0 ? V3(16f, 17f, 11f) : V3(9f, -24f, 13f), slam);
                BmGolemArm("upper", "fore", chest, V3(0f, s * 17.6f, 35.5f), to, V3(-0.7f, s * 0.9f, 0.1f), out _);
            }
            bmHot = default(Rgba);
            return true;
        }

        /// The Rock Hurler: a boulder on its great hand, drawn back and hurled over the top; then it takes the next off its back.
        bool BmRockHurler(Enemy e, float t)
        {
            if (!BmQuarry("RockHurler"))
                return false;
            MsWalk(e, out float swing, out float amt, out _);
            Vector3 rest = V3(10f, -22f, 42f), drawn = V3(-13f, -17f, 48f), hand = rest;
            float back = 0f, big = 1f, thrown = 0f, taken = 0f;
            bool hold = true;
            if (GasLobOf(e, out float age, out float throwAt, out float flight))
            {
                float u = (age - throwAt) / Mathf.Max(0.01f, flight);
                if (u < 0f)
                {
                    back = TEase(Mathf.Clamp01(age / Mathf.Max(0.01f, throwAt)));
                    hand = Vector3.Lerp(rest, drawn, back) + V3(0f, 0f, 4f * Mathf.Sin(back * 3.1416f));
                }
                else
                {
                    hold = u > 0.55f;  // (a new boulder once the last has landed)
                    float swung = TEase(Mathf.Clamp01((age - throwAt) / 0.16f)), reach = TEase(Mathf.Clamp01((u - 0.25f) / 0.28f)), up = TEase(Mathf.Clamp01((u - 0.55f) / 0.35f));
                    Vector3 pack = V3(-12f, -8f, 47f);
                    hand = Vector3.Lerp(drawn, V3(25f, -10f, 23f), swung) + V3(6f, 0f, 17f) * Mathf.Sin(swung * 3.1416f);
                    hand = Vector3.Lerp(hand, pack, reach) + V3(-2f, -10f, 6f) * Mathf.Sin(reach * 3.1416f);
                    hand = Vector3.Lerp(hand, rest, up) + V3(0f, -6f, 5f) * Mathf.Sin(up * 3.1416f);
                    thrown = swung * (1f - reach); taken = u > 0.5f ? 1f : 0f; big = Mathf.Lerp(0.52f, 1f, up);
                }
            }
            var chest = BmGolem(e, t, V3(0.06f - 0.22f * back + 0.34f * thrown, -0.28f * back + 0.42f * thrown, 0.05f - 0.06f * back), 0f, 2f * thrown + back, false, V3(0.02f + 0.05f * back, 0.12f * back - 0.2f * thrown, 0f), 0.95f);
            for (int k = 0; k < 3; k++)  // the load on its back
                if (k > 0 || taken < 0.5f)
                    BmHang("spare", chest.Turn(Vector3.zero, 0.6f * k, 1.1f + k * 2f, 0f, k == 0 ? V3(-12.6f, -0.6f, 47.6f) : V3(-13.4f, k == 1 ? -5.2f : 5.4f, 40.6f)), 0f, k == 2 ? 0.94f : 1f);
            BmGolemArm("upper", "fore", chest, V3(0f, 15f, 35f), V3(9f - swing * amt * 5f - 5f * thrown + 6f * back, 21.5f, 15f + 6f * back), V3(-0.7f, 0.9f, 0.1f), out _);
            if (hold)
                hand += V3(0f, 0f, 0.5f * Mathf.Sin(t * 1.6f + e.Id) + 0.8f * Mathf.Abs(swing) * amt);
            Vector3 to = BmGolemArm("hurl", "hurlfore", chest, V3(-0.4f, -16f, 38f), hand, V3(-0.25f, -0.75f, -0.65f), out Vector3 end);
            Vector3 palm = hold || back > 0f ? V3(0.12f, 0f, 1f) : end * 0.2f + V3(-0.3f, 0f, 1f) * (1f - thrown) + V3(0.4f, 0.2f, -0.9f) * thrown;
            var cup = BmBone.Along(to, V3(1f, 0f, 0f) + end * 0.6f, palm);
            if (hold)  // (flat under what it carries)
                cup = BmAt(to + V3(-2.4f, 0f, 1.6f), 0f, 0.35f * back);
            BmHang("cup", cup, 0.3f);
            if (hold)
                BmHang("boulder", BmAt(cup.At(V3(2.8f, 0f, 2.6f + 12.2f * big)), 0.25f * back, 0.5f + e.Id, 0.2f), 0f, big);
            return true;
        }

        // --- What it leaves lying about ---------------------------------------------------------------------------------

        const int QuarryThings = 40000000;  // (theirs, past the zones' ids: + 4 a boulder's thrower or a patch, + which)

        /// Whether its stones are models too: the boulder in the air, the pile it leaves, the slab dropped for cover (QuarryLook.cs).
        bool QuarryThing(string name) => MsThings && QuarryBlender && BmModel.Get(name) != null;

        /// Rock Hurler `e`'s boulder in the air over `at`, `u` of the way (0-1), as big as in its hand. False: none (the flat one then).
        bool BmHurledBoulder(Enemy e, V2 at, float up, float u)
        {
            if (!QuarryThing("RockHurler"))
                return false;
            float unit = e.Radius / MsUnits;
            if (!MsThingBegin(QuarryThings + e.Id * 4, at, e.Facing, unit, Game.HurlerColor, 26f, 0, 1f, 0f, Mathf.Lerp(40f, 9f, u) * unit + up))
                return true;
            BmQuarry("RockHurler");
            bmHot = QuarryWhiteHot.WithAlpha(0.5f * u);
            BmHang("boulder", BmAt(Vector3.zero, u * 8f, 0.5f + e.Id, 0.2f));
            bmHot = default(Rgba);
            MsThingEnd();
            return true;
        }

        /// A rubble pile thrown up by a boulder, or a slab that a Slab Bearer dropped, `a` solid. False: none (the flat ones then).
        bool BmQuarryPatch(PathPatch pt, float a)
        {
            bool slab = pt.Kind == PatchKind.Slab;
            string name = slab ? "SlabBearer" : "RockHurler";
            if (!QuarryThing(name))
                return false;
            float grow = TEase(Mathf.Clamp01((pt.Age - (slab ? 0f : pt.Warn)) / 0.14f)), unit = slab ? Game.SlabCoverHalfL / 28f : pt.R0 * (0.35f + 0.65f * grow) / MsUnits;
            if (!MsThingBegin(QuarryThings + pt.Id * 4 + (slab ? 1 : 2), pt.Pos, slab ? pt.R1 : pt.Id * 1.7f, unit, Game.HurlerColor, 34f, 0, a, 0f, slab ? 12f * (1f - grow) : 0f))
                return true;
            BmQuarry(name);
            BmHang(slab ? "fallen" : "pile", BmBone.Root);
            MsThingEnd();
            return true;
        }

        // --- The crew ---------------------------------------------------------------------------------------------------

        /// A digger from the waist down and its head: `lean`: pitch, yaw and roll of its chest; `nod`: how far it looks down. Where its chest is.
        BmBone BmCrew(Enemy e, float t, Vector3 lean, float nod, float sink = 0f)
        {
            MsWalk(e, out float swing, out float amt, out V2 mv);
            float bob = Mathf.Abs(swing) * amt * 1.5f - sink, breath = Mathf.Sin(t * 2.1f + e.Id * 1.3f);
            var hips = bmRoot.Turn(V3(0f, 0f, 17f), 0.35f * lean.x, 0.3f * lean.y + 0.08f * swing * amt, 0.4f * lean.z + 0.04f * swing * amt, V3(0f, 0f, bob));
            var chest = hips.Turn(V3(0f, 0f, 20f), 0.65f * lean.x + 0.07f * mv.X * amt, 0.7f * lean.y - 0.14f * swing * amt, 0.6f * lean.z - 0.05f * swing * amt, V3(0f, 0f, 0.25f * breath));
            for (int s = -1; s <= 1; s += 2)
            {
                float k = swing * s * 7.5f * amt, high = Mathf.Max(0f, Mathf.Cos(swing * 1.57f)) * (s * swing > 0f ? 3.2f : 0f) * amt;
                Vector3 foot = V3(mv.X * k, s * 7.2f + mv.Y * k, 4f + high);
                foot = BmLimb("thigh", "shin", 6.8f, 6.8f, hips.At(V3(0f, s * 6f, 15.6f)), foot, V3(1f, 0.22f * s, 0f), out _);
                BmHang("boot", BmAt(foot, 0.07f * high - 0.03f * k * mv.X, 0.16f * s));
            }
            BmHang("hips", hips);
            BmHang("chest", chest);
            BmHang("head", chest.Turn(Vector3.zero, nod - 0.24f - 0.7f * lean.x + 0.02f * breath, -0.6f * lean.y + 0.05f * Mathf.Sin(t * 0.9f + e.Id), -0.5f * lean.z, V3(2.4f, 0f, 41.4f)), 0.5f);
            return chest;
        }

        /// A digger's arm on side `s` (-1, 1), its gloved fist shut round a rod that runs along `rod` at `grip`. Where it got to.
        Vector3 BmCrewArm(BmBone chest, int s, Vector3 grip, Vector3 rod, Vector3 bend)
        {
            grip = BmLimb("upper", "fore", 10.5f, 14.5f, chest.At(V3(-0.2f, s * 13.2f, 30.4f)), grip, bend, out Vector3 end);
            BmFist("fist", grip - end * 4f, end, rod, s, 0.4f);
            return grip;
        }

        /// The Quarryman: its pick held ready before it; close to you, it comes down across its front, over and over.
        bool BmQuarryman(Enemy e, float t)
        {
            if (!BmQuarry("Quarryman"))
                return false;
            CultEaseFor(e, t, 16f);
            float swing = CultEase(0, V3(HiveNearestPlayer(e.Disp) < e.Radius * 3.2f ? 0.5f + 0.5f * Mathf.Sin(t * 9f) : 0f, 0f, 0f)).x;
            float ha = Mathf.Lerp(0.15f, -1.9f, swing), hz = Mathf.Lerp(30f, 20f, swing), rise = Mathf.Lerp(0.55f, -0.15f, swing);
            var chest = BmCrew(e, t, V3(0.05f + 0.20f * swing, 0.16f - 0.60f * swing, 0.05f * swing), 0.04f, 1.2f * swing);
            Vector3 d = V3(Mathf.Cos(ha) * Mathf.Cos(rise), Mathf.Sin(ha) * Mathf.Cos(rise), Mathf.Sin(rise)), q = V3(-Mathf.Sin(ha), Mathf.Cos(ha), 0f), grip = V3(11.5f, 11f - swing * 5f, hz - 7f + 0.4f * Mathf.Sin(t * 2.1f + e.Id * 1.3f));
            BmHang("pick", new BmBone { O = grip, X = d, Y = q, Z = Vector3.Cross(d, q) });
            BmCrewArm(chest, 1, grip + d * 1.5f, d, V3(-0.4f, 1f, -0.5f));
            BmCrewArm(chest, -1, grip - d * 5.5f, d, V3(-0.2f, -1f, -0.7f));
            return true;
        }

        /// The Slab Bearer: its stone before it, fewer and fewer of it whole; flashing before the bash, thrust out in it, held low after.
        bool BmSlabBearer(Enemy e, float t)
        {
            if (!BmQuarry("SlabBearer"))
                return false;
            int crack = Game.RiotCrack(e);
            byte st = Game.RiotState(e);
            bool broken = crack >= Game.RiotCracked;
            CultEaseFor(e, t, 18f);
            Vector3 way = CultEase(0, V3(st == Game.RiotLunging ? 1f : 0f, st == Game.RiotLow ? 1f : 0f, st == Game.RiotWinding ? 1f : 0f)), hurt = CultEase(1, V3(broken ? 1f : 0f, st == Game.RiotStaggered ? 1f : 0f, 0f));
            float push = way.x, low = way.y, wind = way.z, reel = hurt.y;
            var chest = BmCrew(e, t, V3(0.04f + 0.22f * push - 0.14f * wind + 0.16f * low - 0.25f * reel, reel * 0.25f * Mathf.Sin(t * 9f), reel * 0.12f * Mathf.Sin(t * 7f)), 0.02f - 0.05f * low, 1f * push + 1.5f * low);
            if (broken)
            {
                for (int s = -1; s <= 1; s += 2)  // empty-handed: fists up, or thrown wide as it reels
                    BmCrewArm(chest, s, Vector3.Lerp(V3(12f, s * 11f, 24f + 1.2f * Mathf.Sin(t * 5f + s)), V3(2f, s * 25f, 33f + 3f * Mathf.Sin(t * 11f + s)), reel), V3(0.2f, s * 0.5f, 1f), V3(-0.5f, s * 1f, -0.6f));
                return true;
            }
            var slab = BmAt(V3(26.5f + 7.5f * push - 3f * wind, 0f, 24f - 10f * low), 0.45f * low - 0.10f * wind + 0.06f * push, 0f, 0.015f * Mathf.Sin(t * 2.1f + e.Id));
            float white = mWhite;
            mWhite = Mathf.Max(white, st == Game.RiotWinding ? Mathf.Sin(t * 50f) > 0f ? 0.8f : 0.25f : 0f);
            BmHang(crack <= 0 ? "slab0" : crack == 1 ? "slab1" : crack == 2 ? "slab2" : "slab3", slab);
            mWhite = white;
            for (int s = -1; s <= 1; s += 2)
                BmCrewArm(chest, s, slab.At(V3(-6.4f, s * 13f, 0f)), slab.Z, V3(-0.4f, s * 1f, -0.5f));
            return true;
        }

        /// The Driller: its jackhammer levelled at you, the bit turning; white-hot and shaking it to the boots as it winds up and leaps.
        bool BmDriller(Enemy e, float t)
        {
            if (!BmQuarry("Driller"))
                return false;
            bool busy = e.Phase == 1 || e.Phase == 2;
            CultEaseFor(e, t, 12f);
            Vector3 way = CultEase(0, V3(e.Phase == 1 ? 1f : 0f, e.Phase == 2 ? 1f : 0f, busy ? 1f : 0f));
            float jit = way.z * Mathf.Sin(t * 70f), leap = way.y, wind = way.x;
            var chest = BmCrew(e, t, V3(0.06f - 0.12f * wind + 0.34f * leap + 0.015f * jit, 0.10f - 0.10f * leap, 0f), 0.03f, 1.5f * wind);
            var drill = BmAt(V3(16f + jit * 0.6f - 2f * wind + 3f * leap, 3f + jit, 21f - 0.6f * wind), 0.12f - 0.05f * leap);
            BmHang("drill", drill, 0f, 1f + 0.006f * jit);
            var turning = drill.Turn(Vector3.zero, 0f, 0f, t * (busy ? 31f : 2.4f));
            bmHot = QuarryWhiteHot.WithAlpha(0.45f + 0.4f * Mathf.Sin(t * 33f));
            BmHang(busy ? "hotbit" : "bit", turning);
            bmHot = default(Rgba);
            if (busy)
            {
                Vector3 tip = drill.At(V3(40f, 0f, 0f));
                float g = 8f + 1.5f * jit;
                MsGlow(tip.x, tip.y, tip.z, g, g * 0.7f, g * 0.7f, QuarryVein.WithAlpha(0.22f));
            }
            BmSleeve("hose", chest.At(V3(-11.4f, -8.6f, 20.4f)), drill.At(V3(3.4f, -2.2f, -4.6f)), V3(0.1f, -0.9f, -0.7f), out _, 38f, -0.5f);
            for (int s = -1; s <= 1; s += 2)
                BmCrewArm(chest, s, drill.At(V3(1f, s * 8.2f, 1f)), drill.Y, V3(-0.6f, s * 1f, -0.3f));
            return true;
        }

        // --- Its priests ------------------------------------------------------------------------------------------------

        /// A priest's open hand on side `s`: its wrist, which way its fingers and its palm look.
        void BmPriestPalm(int s, Vector3 wrist, Vector3 fingers, Vector3 palm)
        {
            var hand = BmBone.Along(V3(wrist.x, wrist.y * s, wrist.z), V3(fingers.x, fingers.y * s, fingers.z), V3(palm.x, palm.y * s, palm.z));
            BmHang("palm", s > 0 ? hand : BmOther(hand), 0.5f);
        }

        /// The Geomancer: leaning on its staff; charging, it lifts it, splinters of amber wheeling round the crystal, and drives it into the ground.
        bool BmGeomancer(Enemy e, float t)
        {
            if (!BmQuarry("Geomancer"))
                return false;
            MsWalk(e, out float swing, out float amt, out _);
            float wind = CultWind(e, t), up = TEase(Mathf.Clamp01(wind / 0.6f)) * (1f - TEase(Mathf.Clamp01((wind - 0.88f) / 0.12f))), glow = e.Winding ? 0.35f + 0.65f * wind : 0f, flick = e.Winding ? 0.5f + 0.5f * Mathf.Sin(t * 18f) : 0f;
            CultEaseFor(e, t, 14f);
            Vector3 way = CultEase(0, V3(up, e.Winding ? 1f : 0f, glow));
            up = way.x; float busy = way.y; glow = way.z;
            bmHot = QuarryWhiteHot.WithAlpha(glow * (0.35f + 0.35f * flick));
            var chest = BmPilgrim(e, 0.05f - 0.10f * up + 0.10f * busy * (1f - up), 0.04f - 0.10f * up, t);
            var staff = BmAt(V3(Mathf.Lerp(11f, 15f, busy), Mathf.Lerp(16.5f, 14.5f, busy), 27.4f + 9f * up + 0.5f * Mathf.Abs(swing) * amt), 0.10f - 0.28f * up + 0.10f * busy, 0f, -0.07f);
            bmHot = QuarryWhiteHot.WithAlpha(glow * (0.55f + 0.35f * flick));
            BmHang("staff", staff);
            Vector3 gem = staff.At(V3(0f, 0f, 27f));
            for (int k = 0; k < 3 && glow > 0.05f; k++)
            {
                float a = t * 7f + k * MathX.Tau / 3f;
                BmHang("shard", BmAt(gem + MsRound(a, 8.4f, 1.6f * Mathf.Sin(t * 5f + k * 2f)), 0.5f, a, t * 3f), 1f, glow);
            }
            bmHot = default(Rgba);
            float halo = 9f + 5f * glow + 1.2f * flick;
            MsGlow(gem.x, gem.y, gem.z, halo, halo, halo, new Rgba(1f, 0.74f, 0.32f, 0.10f + 0.20f * glow));

            Vector3 sh = chest.At(V3(0f, 9f, 31.5f)), grip = staff.O, reach = (grip - sh).normalized;  // one hand shut round the staff
            Vector3 to = BmSleeve("sleeve", sh, grip - reach * 3.6f, V3(-0.5f, 0.9f, -0.7f), out Vector3 end);
            BmFist("grip", to, (reach + end * 0.4f).normalized, staff.Z, 1, 0.5f);
            Vector3 wrist = Vector3.Lerp(V3(13f, -10f, 23.5f), V3(17f, -12.5f, 33f), busy) + V3(0f, 0f, 0.5f * Mathf.Sin(t * 1.9f + e.Id) + 0.5f * busy * Mathf.Sin(t * 41f));  // the other calling the crack up
            wrist = BmSleeve("sleeve", chest.At(V3(0f, -9f, 31.5f)), wrist, V3(-0.5f, -0.9f, -0.7f), out _);
            BmPriestPalm(-1, wrist, Vector3.Lerp(V3(1f, 0.25f, 0.05f), V3(0.8f, 0f, 0.55f), busy), Vector3.Lerp(V3(0f, 0.4f, 1f), V3(-0.5f, 0.2f, 1f), busy));
            return true;
        }

        /// The Cinder Priest: the molten core between its hands, crusted over; charging, it swells and its crust breaks open on the light in it.
        bool BmCinderPriest(Enemy e, float t)
        {
            if (!BmQuarry("CinderPriest"))
                return false;
            MsWalk(e, out float swing, out float amt, out _);
            float ch = e.Winding ? 0.5f + 0.5f * Mathf.Sin(t * 14f) : 0f, flick = 0.5f + 0.5f * Mathf.Sin(t * 7f + e.Id);
            CultEaseFor(e, t, 16f);
            Vector3 way = CultEase(0, V3(ch, e.Winding ? 1f : 0f, CultWind(e, t)));
            ch = way.x; float busy = way.y, wind = way.z, R = 4.4f + 4f * ch;
            Vector3 core = V3(19.5f, 0f, 27f + 0.5f * Mathf.Sin(t * 2.3f + e.Id) + 0.5f * Mathf.Abs(swing) * amt);
            MsGlow(core.x, core.y, core.z, R * 1.95f, R * 1.95f, R * 1.95f, new Rgba(1f, 0.45f, 0.15f, 0.16f + 0.18f * ch));
            bmHot = QuarryWhiteHot.WithAlpha(0.18f * flick + 0.45f * busy * (0.4f + 0.6f * ch));
            var chest = BmPilgrim(e, 0.05f + 0.07f * busy, 0.05f - 0.12f * busy, t);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 fingers = V3(0.80f, -0.10f * s, 0.45f - 0.2f * ch), wrist = V3(core.x - 5.4f, (R + 3.4f) * s, core.z - 3.2f + 0.35f * busy * Mathf.Sin(t * 47f + s));
                wrist = BmSleeve("sleeve", chest.At(V3(0f, s * 9f, 31.5f)), wrist, V3(-0.5f, s * 0.8f, -0.8f), out _);
                BmPriestPalm(s, wrist, fingers, V3(core.x, 0f, core.z) - wrist - fingers * 3.4f);
            }
            float k0 = R / 4.4f;
            bmHot = new Rgba(1f, 0.92f, 0.62f, 0.10f + 0.75f * ch * ch);
            BmHang("core", BmAt(core, t * 0.9f, t * 0.6f), 1f, k0);
            bmHot = QuarryWhiteHot.WithAlpha(0.5f * ch);
            var turning = BmAt(core, 0.3f * Mathf.Sin(t * 0.8f), t * 1.1f, 0.25f);
            for (int k = 0; k < 9; k++)  // its crust: shut, or drifting apart
            {
                float a = k * 2.4f, v = -0.8f + 1.6f * (k + 0.5f) / 9f, h = Mathf.Sqrt(1f - v * v);
                Vector3 d = turning.Way(V3(Mathf.Cos(a) * h, Mathf.Sin(a) * h, v));
                BmHang("crust", BmBone.Along(core + d * (R + 1.5f * ch), d, turning.Way(V3(-Mathf.Sin(a), Mathf.Cos(a), 0.4f))), 1.4f, 0.95f + 0.25f * ch);
            }
            bmHot = QuarryWhiteHot.WithAlpha(0.6f * flick);
            for (int k = 0; k < 5; k++)  // sparks going up off the core and its coals
            {
                float u = MathX.Fmod(t * (0.55f + 0.5f * busy) + k * 0.283f + e.Id * 0.37f, 1f), a = k * 2.4f + u * 3f, big = Mathf.Sin(u * 3.1416f);
                Vector3 from = k < 3 ? core : chest.At(V3(-9f, (k == 3 ? -6f : 6f), 44f));
                if (big > 0.15f)
                    BmHang("ember", BmAt(from + MsRound(a, k < 3 ? R * 0.9f + 1.5f * u : 1.5f, (k < 3 ? R * 0.4f : 0f) + (8f + 6f * wind) * u), 0.4f, a), 2f, big);
            }
            bmHot = default(Rgba);
            return true;
        }
    }
}
