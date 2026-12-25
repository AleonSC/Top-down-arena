using UnityEngine;

namespace Arena
{
    /// The Hive Queen's own, made in Blender like the rest of the Hive (HiveBlender.cs, whose switch they share; Tools/Blender/hive.py) in the
    /// 3D view: her Hive Drones (the Shards in her fight), her Hive Bombers and her Hive Eggs, and the drones and bombers that fly for you
    /// (QueenLoot.cs). They stand in for MsBeelet, MsBomber and MsEgg.
    public partial class ArenaApp
    {
        static readonly BeeRig droneRig = new BeeRig { Pitch = -0.2f, Bob = 1.7f, Neck = V3(5.4f, 0f, 0.4f), Wing = V3(0.4f, 4.6f, 5.4f), Hind = V3(-3.2f, 4.2f, 4.8f) };
        static readonly BeeRig bomberRig = new BeeRig { Pitch = -0.16f, Nod = 0.22f, Bob = 1.3f, Beat = 0.56f, Sweep = 0.36f, Neck = V3(5.4f, 0f, 0.5f), Wing = V3(0.2f, 4.4f, 5.6f), Hind = V3(-3.4f, 4f, 5f) };

        /// Whether it's one of the Queen's drones: any Shard in her fight. (Who sent it isn't in the snapshots.)
        bool IsHiveDrone(Enemy e) => e.Type == EnemyType.Shard && HiveBlender && game.TheQueen() != null;

        /// Her drone, its tail lamp alight while the swarm shields her.
        void MsHiveDrone(Enemy e, Rgba col, float t)
        {
            var q = game.TheQueen();
            if (!BmDrone("HiveDrone", e, false, q != null && q.Phase == 1, t))
                MsBeelet(col, BeeStripe, 2.6f, e.Id, t);
        }

        /// How fast it flies: 0 hovering or circling, 1 at a dash.
        float BmDash(Enemy e) => msSteps.TryGetValue(e.Id, out var s) ? Mathf.Clamp01((s.Speed - 170f) / 160f) : 0f;

        /// A drone; `dazed`: knocked silly, its lamp out. False: no model, or switched off.
        bool BmDrone(string model, Enemy e, bool dazed, bool shielding, float t)
        {
            var m = HiveBlender ? BmModel.Get(model) : null;
            if (m == null)
                return false;
            int lv = BmLevel;
            var g = droneRig;
            BeeEaseBegin(e, t);
            MsWalk(e, out _, out float fly, out V2 mv);
            float dash = BeeEase(0, BmDash(e)), wind = BeeEase(1, e.Winding ? 1f : 0f), daze = BeeEase(2, dazed ? 1f : 0f), ahead = fly * mv.X, beat = 0.5f + 0.5f * Mathf.Sin(t * 5f + e.Id);
            float pitch = g.Pitch + 0.2f * ahead + 0.24f * dash - 0.1f * wind + 0.4f * daze, nod = g.Nod - 0.16f * ahead - 0.2f * dash + 0.08f * wind + 0.3f * daze;
            float roll = 0.32f * fly * mv.Y + 0.3f * daze * Mathf.Sin(t * 4f + e.Id), z = g.Z + g.Bob * Mathf.Sin(t * 5f + e.Id) - 10f * daze;
            float curl = 0.05f * Mathf.Sin(t * 3.1f + e.Id * 1.7f) + 0.16f * dash - 0.2f * wind;
            if (daze > 0.01f)
                bmTint = Rgba.White.Mix(new Rgba(0.5f, 0.45f, 0.55f), daze);
            BmBeeBody(m, g, lv, e.Id, V3(-2.5f * wind, 0f, z), pitch, nod, roll, curl, 0.1f + 0.5f * Mathf.Max(0f, ahead) + 0.4f * dash - 0.3f * daze, dash > 0.5f ? 0.02f : 0.1f, true, t, out _, out _, out _);
            BmWings(m, g, lv, Mathf.Sin((t + e.Id) * (dazed ? 18f : 60f)) * (1f - 0.5f * daze), 0.5f * dash);
            bmTint = Rgba.White;
            if (shielding || wind > 0f)
            {
                float a = shielding ? 0.25f + 0.2f * beat : 0f, r = shielding ? 8.5f + 2f * beat : 0f;
                Vector3 lamp = V3(-31.5f, 0f, -3f);
                if (a > 0f)
                    MsGlow(lamp.x, lamp.y, lamp.z, r, r, r, new Rgba(0.8f, 1f, 0.46f, a));
                if (wind > 0.3f)  // its shot gathering at its spitter
                {
                    Vector3 lip = g.Neck + V3(14.5f, 0f, -6f);
                    m3Bias = 3f; MsGlow(lip.x, lip.y, lip.z, 2.6f * wind, 2.6f * wind, 2.6f * wind, new Rgba(0.92f, 1f, 0.7f)); m3Bias = 0f;
                }
            }
            MsWhole();
            return true;
        }

        /// A bomber; `dive`: locked on and diving in, red hot. `fuse`: how fast its spark beats. False: no model, or switched off.
        bool BmBomber(Enemy e, bool dive, float fuse, float t)
        {
            var m = HiveBlender ? BmModel.Get("HiveBomber") : null;
            if (m == null)
                return false;
            int lv = BmLevel;
            var g = bomberRig;
            BeeEaseBegin(e, t);
            float rate = beeDt > 0f && beeDt < 0.35f && beePose[3] != 0f ? Mathf.Clamp(MathX.WrapPi(e.Facing - beePose[2]) / beeDt / 4f, -1f, 1f) : 0f;
            beePose[2] = e.Facing; beePose[3] = 1f;
            float down = BeeEase(0, dive ? 1f : 0f), bank = BeeEase(1, rate), dash = Mathf.Max(down, BmDash(e)), pulse = 0.5f + 0.5f * Mathf.Sin(t * fuse + e.Id);
            float pitch = g.Pitch + 0.2f * dash + 0.2f * down, nod = g.Nod - 0.16f * dash - 0.14f * down, z = g.Z + g.Bob * Mathf.Sin(t * 6f + e.Id) * (1f - down), tint = mTintA, unit = mU;
            if (QnSlung(e, t, out Vector3 slung, out float size))  // (flung off the tip of her sac: QueenMoves.cs)
            {
                mAlpha = 1f; mU *= size;
                pitch -= 0.9f * (1f - size) / 0.55f;
            }
            var was = mTintCol;
            if (down > 0f)
            {
                mTintCol = new Rgba(1f, 0.2f, 0.06f); mTintA = Mathf.Max(tint, (0.1f + 0.26f * pulse) * down);
            }
            BmBeeBody(m, g, lv, e.Id, slung + V3(0f, 0f, z), pitch, nod, 0.75f * bank, 0f, 0.35f + 0.6f * dash, dash > 0.5f ? 0.02f : 0.12f, true, t, out _, out _, out _);
            // its bomb, hanging from the ring at its waist: it trails level as it flies, swings out as it turns
            float hang = 0.40f - 0.26f * dash - 0.1f * down + 0.05f * Mathf.Sin(t * 4.3f + e.Id), aside = -0.25f * bank;
            BmPlace(V3(-8.6f, 0f, -0.2f), V3(Mathf.Cos(hang), aside, Mathf.Sin(hang)), Vector3.forward);
            Vector3 spark = bmO - bmX * 33.8f + bmZ * 2.7f;
            BmDraw(m.Part("bomb", lv));
            mTintCol = was; mTintA = tint;
            // its scarf, streaming back over it
            float wave = t * (9f + 9f * dash) + e.Id;
            BmPlace(V3(-2.4f, 1.2f, 7.4f), V3(1f, 0.16f * Mathf.Sin(wave * 0.6f), -0.34f + 0.3f * dash), Vector3.forward);
            bmBend = -0.1f + 0.34f * Mathf.Sin(wave); bmBendX = -2f;
            BmDraw(m.Part("scarf", lv), 0.8f + 0.25f * dash, 1.5f);
            BmWings(m, g, lv, Mathf.Sin((t + e.Id) * (64f + 20f * down)), 0.9f * down);
            // its fuse, alight
            Rgba hot = new Rgba(1f, 0.72f, 0.25f).Mix(new Rgba(1f, 0.25f, 0.1f), down);
            float r = 1.8f + 1.5f * pulse + down;
            m3Bias = 2f; MsGlow(spark.x, spark.y, spark.z, r, r, r, hot.Mix(Rgba.White, 0.55f)); m3Bias = 0f;
            MsGlow(spark.x, spark.y, spark.z, r * 2.4f, r * 2.4f, r * 2.4f, hot.WithAlpha(0.3f));
            if (lv < 2)
                for (int i = 0; i < 4; i++)  // sparks off it
                {
                    int n = (int)(t * 14f + i * 0.25f) * 4 + i + e.Id;
                    float k = (t * 14f + i * 0.25f) % 1f, a = HHash(n) * MathX.Tau;
                    MsArcing(spark, spark + V3(-3f - 7f * HHash(n + 9), Mathf.Cos(a) * 6f, Mathf.Sin(a) * 6f) * (0.4f + 0.6f * k), 0.45f * (1.2f - k), hot.Mix(Rgba.White, 0.4f), n, 2);
                }
            mU = unit;
            MsWhole();
            return true;
        }

        /// How far an egg she's laying is on its way, 0..1 (1: landed).
        float EggFlown(Enemy e)
        {
            var q = game.TheQueen()?.Queen;
            return q != null && q.TransT <= 0f && q.Turn == QueenTurn.Eggs && game.IsSpawning(e) ? Mathf.Clamp01(q.TurnT / Game.EggFlight) : 1f;
        }

        /// Whether her eggs fly in as models (DrawEggFlights).
        bool EggsAreModels => MsFigures && HiveBlender && BmModel.Get("HiveEgg") != null;

        /// Which way an egg lies: its grub seen from the side, some looking left and some right.
        static float EggFacing(Enemy e) => 0.45f * Mathf.Sin(e.Id * 2.4f) + (e.Id % 2 == 0 ? MathX.Pi : 0f);

        /// An egg: it tumbles in from her and settles in its cup; the grub in it stirs, quicker as its time runs out; the shell cracks as it's
        /// shot and before it hatches, when the whole of it shakes and its crown works loose. False: no model, or switched off.
        bool BmEgg(Enemy e, float t)
        {
            var m = HiveBlender ? BmModel.Get("HiveEgg") : null;
            if (m == null)
                return false;
            int lv = BmLevel;
            float left = MsEggLeft(), flown = EggFlown(e), soon = Mathf.Clamp01(1f - left / 0.25f), whole = e.MaxHp > 0f ? Mathf.Clamp01(e.Hp / e.MaxHp) : 1f;
            float beat = 0.5f + 0.5f * Mathf.Sin(t * (soon > 0f ? 13f : 3f) + e.Id), shake = soon > 0f ? (0.035f + 0.05f * soon) * Mathf.Sin(t * 31f + e.Id) : 0f, land = 1f, size = 1f;
            Vector3 at = Vector3.zero;
            float tilt = shake, lean = 0.6f * shake * Mathf.Sin(t * 7f);
            if (flown < 1f)
            {
                V2 from = queenTip - e.Disp;
                float back = 1f - flown;
                mAlpha = 1f;  // (it's there already: no ghost of itself)
                size = 0.6f + 0.4f * flown;
                tilt = -5.2f * back;
                at = V3((from.X * mDir.X + from.Y * mDir.Y) / mU * back, (from.X * mSide.X + from.Y * mSide.Y) / mU * back, 90f / mU * Mathf.Sin(Mathf.PI * flown) + (queenTipHigh > 0f ? queenTipHigh / mU - 25f * size : 30f) * back);
                at += V3(-Mathf.Sin(tilt), 0f, 1f - Mathf.Cos(tilt)) * (25f * size);  // (round its middle)
            }
            else
            {
                var q = game.TheQueen()?.Queen;
                land = q != null && q.Turn == QueenTurn.Eggs ? Mathf.Clamp01((q.TurnT - Game.EggFlight) / 0.3f) : 1f;
                BmRest(Vector3.zero);
                bmScale = 0.4f + 0.6f * Mathf.Sin(land * Mathf.PI * 0.62f) / 0.93f;
                BmDraw(m.Part("cup", lv));
            }
            MsPart(at, tilt, 0f, lean);
            bmTint = Rgba.White.Mix(new Rgba(1.35f, 1.25f, 1.3f), beat);  // (its light, coming and going)
            float breath = 1f + 0.035f * beat;
            BmPlace(V3(0f, 0f, 25f * size * (1f - breath)), Vector3.right, Vector3.forward);
            if (Mathf.Abs(MathX.WrapPi(EggFacing(e))) > 1.57f)
                bmY = -bmY;  // (the other way about: its mirror image, turned to you as well)
            bmScale = size * breath;
            bmBend = (0.1f + 0.25f * soon) * Mathf.Sin(t * (2.2f + 14f * soon) + e.Id); bmBendX = 0f; bmBendZ = 25f;
            BmDraw(m.Part("grub", lv));
            bmTint = Rgba.White;
            BmRest(Vector3.zero);
            bmScale = size;
            BmDraw(m.Part("shell", lv), 1f, 14f);
            BmPlace(V3(0f, 0f, 3.5f * soon * (0.6f + 0.4f * Mathf.Sin(t * 23f))), V3(1f, 0f, 1.2f * shake), Vector3.forward);
            bmScale = size;
            BmDraw(m.Part("crown", lv), 1f, 16f);
            int cracks = Mathf.Max(left < 0.4f ? Mathf.Min(5, 1 + (int)((0.4f - left) / 0.07f)) : 0, Mathf.CeilToInt((1f - whole) * 5f - 0.25f));
            if (cracks > 0 && flown >= 1f)
            {
                MsScreen(V3(0f, 0f, 25f), out _, out _, out Vector3 to);
                float a0 = Mathf.Atan2(to.y, to.x) + 0.35f;
                for (int k = 0; k < cracks; k++)
                {
                    float a = a0 + (k % 2 == 0 ? 1f : -1f) * ((k + 1) / 2) * 1.05f;
                    BmPlace(Vector3.zero, V3(Mathf.Cos(a), Mathf.Sin(a), 0f), Vector3.forward);
                    BmDraw(m.Part("crack", lv), 1f, 16f);
                }
            }
            MsWhole();
            return true;
        }
    }
}
