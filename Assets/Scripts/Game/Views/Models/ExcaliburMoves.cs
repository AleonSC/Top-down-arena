using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Excalibur in the 3D view (rules: Core/Excalibur.cs; the time ring and the flat view: ExcaliburLook.cs). While it's out the Knight's weapon is put away and
    /// KnightMoves.cs poses it by ExkSet instead, whichever weapon it is: both hands on the sword, the whole body behind it.
    ///   - ExkBody: this screen's own clocks, kept in step with the replicated ExcAge, ExcT and ExcSwing (which come in steps on a guest's).
    ///   - DrawExkHeld: the sword in its hands, or stuck in the floor while the Chop has the knight in the air (ExkTurn holds which way it faces until it lands).
    ///   - The water: a pool in the floor (ExkPool), an arm out of it (ExkArm), the lake flung out (ExkFlood). It hands the sword over at the start and comes for it at the end.
    ///   - FxKind.Excalibur: the flood, a hit, the Chop, the Round Table's twelve and the taking, from ExkFloor (under everyone), ExkThings (the swords nobody holds) and ExkDraw (KtTrails).
    public partial class ArenaApp
    {
        // At the ready: across the body, its point up and to its left
        const string ExkH0 = "11 6 27", ExkB0 = "-30 40", ExkR0 = "-9 9 0", ExkL0 = "9 -7 0";

        static readonly KmSet ExkSet = new KmSet(
            "!h 0 " + ExkH0 + "|b 0 " + ExkB0 + "|c 0 6|n 0 10|w 0 8|R 0 " + ExkR0 + "|L 0 " + ExkL0,
            // 1 the draw: up to the arm, the sword out of its hand (ExcGrab), wound up and all the way round (ExcFloodAt)
            "!h 0 9 0 23,.3 6 0 30,.5 14 0 34,.68 23 0 37,.76 20 0 44,.86 10 0 54,.96 2 6 52,1.08 -4 14 30,1.14 12 10 27,1.2 23 0 25,1.46 24 0 25,1.6 20 -8 27,2.2 " + ExkH0
                + "|b 0 90 0,.44 90 0,.68 0 88,.86 0 90,.96 50 70,1.08 118 14,1.16 50 2,1.24 0 0,1.46 -10 0,1.6 -60 16,2.2 " + ExkB0 + "|E 0 90,.88 90,1.06 0"
                + "|y 0 0,1.02 0,1.12 34,1.46 -360,2.4 -360|w 0 0,.4 0,.68 10,.96 6,1.08 40,1.2 6,1.46 -20,1.65 -20,2.2 8|c 0 3,.3 5,.5 3,.68 5,.86 0,1.08 10,1.46 9,1.8 6,2.2 6"
                + "|n 0 4,.2 12,.36 -8,.5 6,.68 20,.86 -6,1.08 8,1.3 14,1.6 14,2.2 10"
                + "|R 0 " + ExkR0 + ",.5 -9 9 0,.58 2 9 5,.66 -8 9 0,1.1 -10 10 0,1.2 0 12 4,1.28 10 10 0,1.36 0 11 4,1.46 -9 10 0,2.2 " + ExkR0
                + "|L 0 " + ExkL0 + ",.44 6 -7 0,.54 16 -7 5,.62 12 -8 0,1.14 11 -8 0,1.26 -4 -10 3,1.34 -10 -8 0,1.42 2 -9 3,1.52 10 -8 0,2.2 " + ExkL0 + "|e 1.1 0,1.13 1,1.45 1,1.52 0",
            // 2 the three swings, one into the next: dragged and heaved round (0), its weight spinning the knight (0.86), overhead and down (1.24, in the floor at 1.86)
            "!h 0 " + ExkH0 + ",.12 -8 8 24,.2 -13 7 21,.62 -13 7 21,.7 0 15 23,.77 20 6 26,.84 16 -11 28,.9 20 -4 27,1.24 22 0 28,1.36 12 0 44,1.5 -4 0 57,1.74 -7 0 56,1.8 16 0 46,1.86 25 0 20,1.96 24 0 22,2.1 22 0 24,2.24 23 0 20,2.6 20 2 22,2.95 " + ExkH0
                + "|b 0 " + ExkB0 + ",.05 60 40,.12 140 10,.2 170 -8,.62 172 -8,.7 104 -6,.77 10 0,.84 -72 10,.9 -30 8,1.24 0 6,1.36 0 50,1.5 0 112,1.6 0 124,1.74 0 118,1.8 0 46,1.86 0 -7,2.24 0 -6,2.6 0 -2,2.95 " + ExkB0
                + "|E 0 0,1.24 0,1.4 90,2.6 90,2.85 0|y 0 0,.2 26,.62 30,.7 34,.77 0,.84 -46,1.24 -406,1.36 -372,1.5 -360,3 -360|p 1.8 0,1.86 4,1.92 26,2.02 62,2.1 58,2.22 6,2.3 0|u 0 0,1.84 0,1.94 13,2.03 24,2.12 20,2.23 0"
                + "|w 0 8,.2 36,.62 40,.7 36,.77 -4,.84 -30,1.24 -10,1.4 0,2.9 8|c 0 6,.2 9,.62 11,.74 12,.84 9,1.24 9,1.5 2,1.6 5,1.7 1,1.86 15,1.94 2,2.14 0,2.25 14,2.6 9,2.95 6"
                + "|n 0 10,.12 20,.2 38,.62 44,.74 24,.84 10,1.24 -10,1.5 -26,1.62 -34,1.74 -30,1.86 44,1.96 16,2.1 10,2.25 32,2.6 16,2.95 10|s .84 0,.95 9,1.1 -9,1.24 0,1.5 0,1.58 7,1.66 -7,1.74 0"
                + "|R 0 " + ExkR0 + ",.1 -12 9 0,.18 2 8 7,.26 12 8 0,.34 -12 8 0,.42 0 8 7,.5 13 8 0,.58 -10 8 0,.68 -8 10 0,.78 -9 10 0,.9 6 11 6,1 12 9 0,1.1 -4 11 6,1.2 -10 10 0,1.5 -8 9 0,1.56 -18 9 4,1.62 -20 9 0,1.76 -12 9 0,1.86 -13 9 0,1.95 -10 6 0,2.1 -9 8 0,2.24 -12 10 0,2.9 " + ExkR0
                + "|L 0 " + ExkL0 + ",.1 12 -8 0,.18 -11 -8 0,.26 0 -8 7,.34 12 -8 0,.42 -12 -8 0,.5 0 -8 7,.6 14 -8 0,.8 12 -8 0,.92 -10 -9 0,1 0 -11 6,1.12 12 -8 0,1.24 11 -8 0,1.52 8 -8 0,1.62 4 -8 5,1.7 -6 -8 0,1.78 6 -8 5,1.86 15 -9 0,1.95 -6 -6 0,2.1 -7 -7 0,2.24 13 -9 0,2.9 " + ExkL0
                + "|e .64 0,.67 1,1.24 1,1.32 0,1.76 0,1.78 1,1.86 1,1.92 0",
            // 3 the end: held up to the light, round with the twelve (ExcRingTurn), and driven in (ExcPlantAt); let go of at ExcLetGo, for the lake
            "!h 0 " + ExkH0 + ",.16 6 0 50,.26 0 0 60,.98 0 0 60,1.1 -4 12 34,1.2 0 14 27,1.3 22 0 25,1.72 23 0 25,1.86 12 0 46,1.92 14 0 42,1.98 20 0 36,2.24 20 0 36,2.34 11 0 28,3 11 0 28"
                + "|b 0 " + ExkB0 + ",.16 -8 70,.26 0 90,.98 0 90,1.1 80 50,1.2 116 6,1.3 10 0,1.72 0 0,1.86 0 70,1.92 0 40,1.98 0 -84,2.24 0 -84,2.34 90 0|E 0 0,.2 90,1 90,1.16 0,1.72 0,1.94 90"
                + "|y 0 0,1.1 10,1.2 36,1.72 -360,2.75 -360|w 0 8,.26 0,1.1 24,1.2 38,1.34 0,2.65 8|c 0 6,.14 10,.26 -2,.98 0,1.2 10,1.72 9,1.86 0,1.98 12,2.2 11,2.34 4|n 0 10,.14 18,.26 -14,.98 -12,1.2 10,1.72 12,1.86 -12,1.98 24,2.2 20,2.34 2"
                + "|u .16 0,.22 5,.28 0,1.82 0,1.9 12,1.98 0|R 0 " + ExkR0 + ",1.2 -10 10 0,1.32 4 11 5,1.44 12 9 0,1.56 0 11 5,1.7 -10 10 0,2.65 " + ExkR0
                + "|L 0 " + ExkL0 + ",1.24 11 -8 0,1.38 -6 -11 4,1.5 -11 -9 0,1.62 4 -10 4,1.74 11 -8 0,2.65 " + ExkL0 + "|e 1.2 0,1.24 1,1.7 1,1.78 0")
            { Guards = 0, Wide = 130f, Light = new Rgba(1f, 0.95f, 0.78f), Deep = new Rgba(0.85f, 0.55f, 0.16f), Rare = Game.ExcGold };

        static readonly float[] ExkStarts = { 0f, 0.86f, 1.24f };  // where in clip 2 each swing begins
        const float ExkDrawEnds = 2.2f;                            // its last of the draw is back to the ready, unless Fire is held

        static readonly Rgba ExkHoly = new Rgba(1f, 0.96f, 0.8f), ExkAqua = new Rgba(0.32f, 0.78f, 1f), ExkFoam = new Rgba(0.86f, 0.97f, 1f), ExkDeep = new Rgba(0.03f, 0.16f, 0.3f);

        sealed class ExkBody
        {
            public float Clock = -99f, Age, End = -1f, T = -1f;  // when last ticked; s since the cast, into the end and into the swing (-1: neither)
            public int No, Landed;                               // the swing's number; how many of the twelve have shaken your screen
            public readonly object Drawn = new object(), Ended = new object(), Rests = new object();
            public object Combo = new object();                  // (a new one each time the three begin again)
            public V2 Pool, Stuck; public float PoolAim, StuckAim;  // where it took the sword, and where the sword is in the floor
            public bool Took, InFloor;
            public readonly List<Vector3> Trail = new List<Vector3>();  // where the point has been dragged: x, y and when
        }
        readonly Dictionary<int, ExkBody> exkBodies = new Dictionary<int, ExkBody>();

        /// Its body, its hands and the sword are these moves'.
        bool ExkOn(Player p) => p != null && fxOn && In3D && WpReady && !PwLone && p.Kit == Kit.Knight && p.Weapon != null && Game.ExcOn(p) && AbMade("Excalibur");

        /// Its pose is a body of its own, so its weapon's is as it was left.
        int ExkKey(Player p) => unchecked(p.Id + pwSalt + 50021);

        ExkBody ExkOf(Player p)
        {
            int key = unchecked(p.Id + pwSalt);
            if (!exkBodies.TryGetValue(key, out var b))
                exkBodies[key] = b = new ExkBody();
            if (b.Clock != KtClock)
                ExkTick(p, b);
            return b;
        }

        /// This screen's clock: on by `dt`, drawn towards what the host last said, or there at once if it's far off.
        static float ExkClock(float mine, float said, float dt)
        {
            mine += dt;
            return mine < 0f || Mathf.Abs(said - mine) > 0.12f ? said : mine + (said - mine) * 0.1f;
        }

        void ExkTick(Player p, ExkBody b)
        {
            float now = KtClock, dt = Mathf.Clamp(now - b.Clock, 0f, 0.1f);
            if (now - b.Clock > 0.5f || now < b.Clock || p.ExcAge < b.Age - 0.5f)  // (a new cast)
            {
                b.Age = p.ExcAge; b.End = b.T = -1f; b.No = 0; b.Landed = 0; b.Took = b.InFloor = false;
                b.Trail.Clear();
            }
            b.Clock = now;
            b.Age = ExkClock(b.Age, p.ExcAge, dt);
            if (!b.Took)
            {
                b.PoolAim = p.Aim;
                b.Pool = p.Disp + V2.FromAngle(p.Aim) * (50f - 26f * ExcEase((b.Age - 0.46f) / 0.22f));
                b.Took = b.Age >= Game.ExcGrab;
            }
            if (Game.ExcEnding(p))
            {
                float said = Game.ExcEnd - p.ExcT;
                b.End = b.End < 0f ? said : ExkClock(b.End, said, dt);
                b.T = -1f;
            }
            else
            {
                int no = Game.ExcSwingNo(p);
                float said = Game.ExcSwingAge(p);
                if (no != b.No)
                {
                    b.No = no; b.T = said;
                    if (Game.ExcSwingOf(no) == 0)
                        b.Combo = new object();
                }
                else
                    b.T = said < 0f ? -1f : Mathf.Min(ExkClock(b.T < 0f ? said - dt : b.T, said, dt), Game.ExcSwingTime[Game.ExcSwingOf(no)]);
            }
            bool chopped = b.T >= Game.ExcChopAt && Game.ExcSwingOf(b.No) == 2, inFloor = chopped || b.End >= Game.ExcPlantAt;
            if (inFloor && !b.InFloor)
            {
                b.Stuck = p.Disp; b.StuckAim = p.Aim;
            }
            b.InFloor = inFloor;
            if (p.Id == game.MyId)  // (the twelve coming down, on your own screen)
                for (; b.Landed < Game.ExcRingN && b.End >= Game.ExcRingAt + Game.ExcRingEvery * b.Landed; b.Landed++)
                    Rattle(3f);
        }

        /// Its hands are empty: before it takes the sword, up in the air over it, and once the lake is to have it.
        static bool ExkBare(ExkBody b) => b.Age < Game.ExcGrab || ExkHung(b) || b.End >= Game.ExcLetGo;
        static bool ExkHung(ExkBody b) => Game.ExcSwingOf(b.No) == 2 && b.T >= Game.ExcChopAt + 0.02f && b.T < Game.ExcStuckTo;

        /// Being driven into the floor at the end (the drawing cuts off what is under it).
        bool ExkPlants(Player p) { float e = ExkOf(p).End; return e >= Game.ExcPlantAt - 0.03f && e < Game.ExcLetGo; }

        /// DrawPlayerWrapped: how far to turn it back to face its sword while that is in the floor.
        float ExkTurn(Player p)
        {
            if (!ExkOn(p))
                return 0f;
            var b = ExkOf(p);
            return !b.InFloor ? 0f : MathX.WrapPi(b.StuckAim - p.Aim) * (b.End >= 0f ? 1f : 1f - ExcEase((b.T - Game.ExcStuckTo) / 0.14f));
        }

        /// KmMoveOf: what's playing.
        void ExkMove(Player p, ref KmMove o)
        {
            var b = ExkOf(p);
            if (b.End >= 0f)
            {
                o.Clip = 3; o.T = b.End; o.By = b.Ended; o.Into = 0.12f;
            }
            else if (b.T >= 0f)
            {
                o.Clip = 2; o.T = ExkStarts[Game.ExcSwingOf(b.No)] + b.T; o.By = b.Combo; o.Into = 0.12f;
            }
            else if (b.No == 0 && b.Age < ExkDrawEnds)
            {
                o.Clip = 1; o.T = b.Age; o.By = b.Drawn;
            }
            else
            {
                o.By = b.Rests; o.Into = 0.25f;
            }
        }

        // --- The sword ----------------------------------------------------------------------------------------------------------------

        static WpGroup exkHilt, exkBlade;
        const float ExkGrip = 11f, ExkRoot = 28f;  // (its model: the grip's middle from its end, and where the blade begins)

        /// DrawExcaliburOver: in the hands, flat ahead (the clip has the rest); the one in the floor under it.
        void DrawExkHeld(Player p)
        {
            var b = ExkOf(p);
            if (ExkHung(b))
                ExkSword(ExkPut(b.Stuck, b.StuckAim, 15f, 2f, 22f), ExkWay(b.StuckAim, 0.992f, 0f, -0.115f), ExkWay(b.StuckAim, 0f, 1f, 0f), 1f, -99f, 1f, 0f);
            PvReliefWeapon(p);
            if (!WpPose(p.Disp, 1f, "Warhammer", p))  // (any part of a Knight's: only whether there are any)
                return;
            if (exkHilt == null)
            {
                var m = BmModel.Get("Excalibur");
                exkHilt = new WpGroup { M = m, Name = "hilt" }; exkBlade = new WpGroup { M = m, Name = "blade" };
            }
            bool bare = ExkBare(b);
            float size = 1f, apart = b.Age < Game.ExcGrab ? Mathf.Lerp(11f, 4.5f, ExcEase((b.Age - 0.5f) / 0.18f)) : b.End >= Game.ExcLetGo ? 7f : 4.5f;
            if (ExkPlants(p))  // (no more of the blade than shows over the floor)
            {
                var k = KmOf(p);
                float down = -Mathf.Sin(k.Held[KtBlade + 1] * Mathf.Deg2Rad), z = (k.Held[2] + k.K.Now[KtUp]) * MsHeroU;
                if (down > 0.2f)
                    size = Mathf.Clamp(((z - 5f) / down + ExkGrip - ExkRoot) / (Game.ExcSwordLen - ExkRoot), 0.03f, 1f);
            }
            V2 dir = V2.FromAngle(p.Aim), o = dir * 14f;
            Vector3 x = new Vector3(dir.X, dir.Y, 0f), at = new Vector3(o.X, o.Y, 0f) - x * ExkGrip;
            wpItems.Add(new WpItem { G = exkHilt, At = at, X = x, A = 1f, Px = bare ? 0.001f : 1f, Sx = 1f, Tint = Rgba.White });
            if (!bare)
                wpItems.Add(new WpItem { G = exkBlade, At = at + x * (ExkRoot * (1f - size)), X = x, A = 1f, Px = 1f, Sx = size, Tint = Rgba.White, Hot = new Rgba(1f, 0.97f, 0.8f, 0.12f) });
            WpArms(p.Disp + dir * (14f + apart), p.Disp + dir * (14f - apart), dir);
            WpDone();
        }

        /// From a spot on the floor and a way it faces: so far ahead, to its right and up.
        static Vector3 ExkPut(V2 o, float aim, float ahead, float right, float up)
        {
            Vector3 d = ExkWay(aim, ahead, right, up);
            return new Vector3(o.X + d.x, o.Y + d.y, d.z);
        }
        static Vector3 ExkWay(float aim, float ahead, float right, float up)
        {
            float c = Mathf.Cos(aim), s = Mathf.Sin(aim);
            return new Vector3(ahead * c - right * s, ahead * s + right * c, up);
        }

        /// A sword nobody holds: its grip's end, the way it points, the way its flat faces. Nothing of it under `cut` px. `light` over 0: made of light.
        void ExkSword(Vector3 at, Vector3 way, Vector3 flat, float size, float cut, float alpha, float light)
        {
            way = way.normalized;
            float shows = size;
            if (cut > -90f && way.z < -0.05f)
            {
                if (at.z + 24f * size * way.z < cut - 12f)
                    return;  // (all of it under)
                shows = Mathf.Min(size, ((at.z - cut) / -way.z - ExkRoot * size) / (Game.ExcSwordLen - ExkRoot));
            }
            PvFloor();
            if (!MsThingBegin(KwId(), new V2(at.x, at.y), 0f, 1f, Game.ExcGold, 195f, Time.frameCount, alpha, 0.45f * light, at.z))
                return;
            if (BmAb("Excalibur"))
            {
                var on = BmBone.Along(Vector3.zero, new Vector3(way.x, -way.y, way.z), new Vector3(flat.x, -flat.y, flat.z));  // (the model's y is to its left)
                bmHot = new Rgba(1f, 0.93f, 0.62f, light);
                BmHang("hilt", on, 0f, size);
                if (shows > 0.02f)
                {
                    on.O += on.X * (ExkRoot * (size - shows));
                    BmHang("blade", on, 0f, size, shows / size);
                }
                bmHot = default(Rgba);
            }
            MsThingEnd();
        }

        // --- What its effects leave where -----------------------------------------------------------------------------------------------

        static int ExkCode(Effect fx) => Mathf.RoundToInt(fx.Radius) % 10;
        static int ExkSeed(Effect fx) => (int)Mathf.Abs(fx.Pos.X * 7f + fx.Pos.Y * 13f) % 9973;

        /// The lake's arm, from what it does with the sword: up it comes with it (`z` 0: all the way), and back under.
        static float ExkArmZ(float age) =>
            Mathf.Lerp(-150f, 0f, KnUp((age - 0.12f) / 0.34f)) + 2.5f * Mathf.Sin(age * 9f) - 170f * ExcEase((age - 1f) / 0.24f);

        // The taking, s since the sword was driven in: the pool opens, the arm comes up behind the sword, has it by the grip, and goes down with it
        const float ExkOpens = 0.1f, ExkRises = 0.3f, ExkHas = 0.62f, ExkSinks = 0.8f, ExkGone = 1.3f, ExkShuts = 1.7f;
        static float ExkSunk(float t) { float u = Mathf.Clamp01((t - ExkSinks) / (ExkGone - ExkSinks)); return 74f * u * u; }
        static float ExkReach(float t) => Mathf.Lerp(-60f, 0f, KnUp((t - ExkRises) / (ExkHas - ExkRises))) - ExkSunk(t);

        /// DrawArenaContents, under the enemies: the pools, the cut the dragged point leaves, the craters and the split.
        void ExkFloor()
        {
            if (!fxOn || !In3D)
                return;
            foreach (var p in game.Players.Values)
            {
                if (!ExkOn(p))
                    continue;
                var b = ExkOf(p);
                ExkPool(b.Pool, 54f * ExcEase((b.Age - 0.02f) / 0.28f) * (1f - ExcEase((b.Age - 1.2f) / 0.3f)));
                ExkGash(p, b);
            }
            foreach (var fx in FxOf(FxKind.Excalibur))
            {
                int code = ExkCode(fx), seed = ExkSeed(fx);
                if (ExkChop(code))
                {
                    float r = ExkCraterOf(fx), aim = (fx.Pos2 - fx.Pos).Angle, cool = Mathf.Clamp01(1f - (fx.T - 0.7f) / 1f);
                    ExkCrater(fx.Pos2, r, 1f, fx.T, seed);
                    for (int i = -1; i <= 1; i++)
                        ExkCrack(fx.Pos2 + V2.FromAngle(aim + MathX.Pi / 2f) * (i * 5f), aim + 0.05f * i, r * (1f + Game.ExcSplit / Game.ExcCraterR) * (i == 0 ? 1f : 0.82f) * Mathf.Clamp01(fx.T / 0.26f), i == 0 ? 10f : 5f, seed + 77 + i, fx.T, cool);
                }
                else if (code == Game.ExcFxRing)
                    for (int i = 0; i < Game.ExcRingN; i++)
                    {
                        float a = fx.T - Game.ExcRingAt - Game.ExcRingEvery * i;
                        if (a >= 0f)
                            ExkCrater(ExkLands(fx, i), 30f, 0.62f, a, seed + i * 31);
                    }
                else if (code == Game.ExcFxTake)
                {
                    ExkCrater(ExkPlanted(fx), 92f, 1f, fx.T, seed);
                    ExkPool(ExkPlanted(fx), 50f * ExcEase((fx.T - ExkOpens) / 0.3f) * (1f - ExcEase((fx.T - ExkGone - 0.05f) / (ExkShuts - ExkGone - 0.05f))));
                }
            }
        }

        static float ExkCraterOf(Effect fx) => Game.ExcCraterR * Game.ExcBig(ExkCode(fx) == Game.ExcFxBigChop);
        static bool ExkChop(int code) => code == Game.ExcFxChop || code == Game.ExcFxBigChop;
        static V2 ExkLands(Effect fx, int i) => fx.Pos + V2.FromAngle((fx.Pos2 - fx.Pos).Angle + Game.ExcRingAngle(i)) * Game.ExcRingR;
        static V2 ExkPlanted(Effect fx) => fx.Pos + (fx.Pos2 - fx.Pos).Normalized() * 22f;

        void ExkCrater(V2 c, float r, float pw, float a, int seed)
        {
            HammerCrater(c, r, pw, a);
            HkCracks(c, r, pw, a, seed);
            HammerDustPuffs(r, c, pw, a, seed);
            DrawHammerChips(pw, c, a, seed);
        }

        void ExkCrack(V2 at, float way, float len, float wide, int seed, float a, float cool)
        {
            const int n = 12;
            V2 was = at;
            for (int k = 1; k <= n && cool > 0f; k++)
            {
                V2 q = at + V2.FromAngle(way + 0.16f * EfNoise(seed + k)) * (len * k / n);
                float w = wide * (1f - 0.75f * k / n);
                Line(was, q, w, new Rgba(0.02f, 0.02f, 0.03f, 0.88f * cool));
                if (a < 0.6f)
                    Line(was, q, w * 0.4f, Game.ExcGold.WithAlpha(1f - a / 0.6f));
                was = q;
            }
        }

        /// It drags its point behind it before the Heave.
        static bool ExkDrags(ExkBody b) => b.T >= 0.2f && b.T < 0.66f && Game.ExcSwingOf(b.No) == 0;

        void ExkGash(Player p, ExkBody b)
        {
            if (ExkDrags(b) && kmBodies.TryGetValue(ExkKey(p), out var k) && k.Tip.z < 12f && (b.Trail.Count == 0 || b.Trail[b.Trail.Count - 1].z < KtClock))
                b.Trail.Add(new Vector3(k.Tip.x, k.Tip.y, KtClock));
            while (b.Trail.Count > 0 && KtClock - b.Trail[0].z > 1.6f)
                b.Trail.RemoveAt(0);
            for (int i = 1; i < b.Trail.Count; i++)
            {
                Vector3 q = b.Trail[i - 1], r = b.Trail[i];
                if (r.z - q.z > 0.15f || new Vector2(r.x - q.x, r.y - q.y).magnitude > 90f)
                    continue;  // (another time, or across the arena's edge)
                float a = 1f - Mathf.Clamp01((KtClock - r.z) / 1.6f);
                Line(new V2(q.x, q.y), new V2(r.x, r.y), 7f, new Rgba(0.02f, 0.02f, 0.03f, 0.9f * a));
                Line(new V2(q.x, q.y), new V2(r.x, r.y), 2.8f, Game.ExcGold.WithAlpha(a * a));
            }
        }

        /// A dark pool in the floor, rings running out from its middle.
        void ExkPool(V2 c, float r)
        {
            if (r < 2f)
                return;
            Circle(c, r + 2.5f, ExkAqua.WithAlpha(0.5f), 48);
            Circle(c, r, ExkDeep.WithAlpha(0.96f), 48);
            Circle(c, r * 0.72f, ExkDeep.Mix(ExkAqua, 0.16f).WithAlpha(0.8f), 40);
            for (int i = 0; i < 3; i++)
            {
                float f = Mathf.Repeat(game.AnimT * 0.9f + i / 3f, 1f);
                Arc(c, r * (0.15f + 0.82f * f), 2.4f * (1f - f) + 0.6f, ExkFoam.WithAlpha(0.75f * (1f - f)), 40);
            }
            GlowDisc(c, r * 1.8f, ExkAqua, 0.24f);
        }

        /// Its effect, with everyone's (WorldEffects.cs): the swords nobody holds.
        void ExkThings(Effect fx)
        {
            int code = ExkCode(fx);
            if (code == Game.ExcFxDraw)
            {
                if (game.Players.TryGetValue(ExkOwner(fx), out var p) && ExkOn(p))
                {
                    var b = ExkOf(p);
                    if (b.Age >= 0.12f && b.Age < Game.ExcGrab)
                        ExkSword(new Vector3(b.Pool.X, b.Pool.Y, 27f + ExkArmZ(b.Age) + 52f * (1f - ExcEase((b.Age - 0.12f) / 0.34f))),
                            new Vector3(0.05f * Mathf.Sin(b.Age * 7f), 0.06f * Mathf.Sin(b.Age * 5f), 1f), new Vector3(0f, 1f, 0f), 1f, -99f, 1f, 0f);
                }
            }
            else if (code == Game.ExcFxRing)
            {
                for (int i = 0; i < Game.ExcRingN; i++)
                    if (ExkGhost(fx, i, fx.T, out var at, out var way, out var flat, out float a))
                        ExkSword(at, way, flat, 0.82f, 3f, 0.82f * a, 0.55f);
            }
            else if (code == Game.ExcFxTake && fx.T < ExkGone && !(game.Players.TryGetValue(ExkOwner(fx), out var by) && ExkOn(by) && ExkOf(by).End >= 0f && !ExkBare(ExkOf(by))))
            {
                float aim = (fx.Pos2 - fx.Pos).Angle;
                ExkSword(ExkPut(fx.Pos, aim, 20f, 0f, 47f - ExkSunk(fx.T)), ExkWay(aim, 0.05f, 0f, -0.999f), ExkWay(aim, 0f, 1f, 0f), 1f, 4f, 1f, 0f);
            }
        }
        static int ExkOwner(Effect fx) => Mathf.FloorToInt(fx.Radius / 10f + 0.001f);

        /// One of the twelve, `t` s into the end: down out of the sky, round once leaning into it, laid over to point out, and gone.
        bool ExkGhost(Effect fx, int i, float t, out Vector3 at, out Vector3 way, out Vector3 flat, out float alpha)
        {
            float land = Game.ExcRingAt + Game.ExcRingEvery * i, tip = ExcEase((t - Game.ExcRingStop - 0.02f) / (Game.ExcRingGo - Game.ExcRingStop - 0.05f));
            V2 d = V2.FromAngle((fx.Pos2 - fx.Pos).Angle + Game.ExcRingAngle(i) + Game.ExcRingTurned(t)), c = fx.Pos + d * (Game.ExcRingOut(t) - 60f * tip);
            float up = t < land ? Mathf.Lerp(620f, 116f, (t - land + 0.2f) / 0.2f) : Mathf.Lerp(116f + 14f * ExcEase((t - Game.ExcRingTurn + 0.05f) / 0.15f), 32f, tip);
            float over = tip * 1.5f, lean = 0.32f * ExcEase((t - Game.ExcRingTurn) / 0.12f) * (1f - ExcEase((t - Game.ExcRingStop) / 0.08f));
            at = new Vector3(c.X, c.Y, up);
            way = new Vector3(d.X * Mathf.Sin(over) - d.Y * lean, d.Y * Mathf.Sin(over) + d.X * lean, -Mathf.Cos(over));
            flat = tip > 0.5f ? new Vector3(0f, 0f, 1f) : new Vector3(d.X, d.Y, 0f);
            alpha = 1f - Mathf.Clamp01((Game.ExcRingOut(t) - Game.ExcRingR - Game.ExcRingFar + 150f) / 150f);
            return t >= land - 0.2f && alpha > 0.03f;
        }

        // --- In the air (KtTrails; `glow`: the additive pass) ----------------------------------------------------------------------------

        void ExkDraw(bool glow)
        {
            foreach (var p in game.Players.Values)
            {
                if (!ExkOn(p))
                    continue;
                var b = ExkOf(p);
                if (b.Age < 1.5f)
                {
                    float wave = b.Age > Game.ExcGrab + 0.04f ? 0.5f * Mathf.Sin((b.Age - Game.ExcGrab) * 25f) * ExcEase((b.Age - 0.74f) / 0.06f) : 0f;
                    ExkArm(b.Pool, ExkArmZ(b.Age), new V2(44f * Mathf.Sin(wave * 0.5f), 0f), b.Age > Game.ExcGrab, glow);
                }
                if (kmBodies.TryGetValue(ExkKey(p), out var k) && k.Seen && !ExkBare(b))
                {
                    ExkShine(k.In, k.Tip, glow, 1f, 3);
                    if (ExkDrags(b))
                        ExkScrape(new V2(k.Tip.x, k.Tip.y), (k.Tip - k.In), glow);
                }
                if (b.End >= 0f)
                    ExkBeam(p.Disp, Mathf.Clamp01((b.End - 0.24f) / 0.07f) * (1f - Mathf.Clamp01((b.End - 0.6f) / 0.25f)), glow);
            }
            foreach (var fx in FxOf(FxKind.Excalibur))
            {
                int code = ExkCode(fx), seed = ExkSeed(fx);
                if (code == Game.ExcFxFlood)
                    ExkFlood(fx.Pos, fx.T, glow);
                else if (code == Game.ExcFxHit && fx.T < fx.Dur)
                {
                    oaCol = Game.ExcGold;
                    EfBegin(fx.Pos, 24f);
                    OaHit(new Vector3(fx.Pos.X, fx.Pos.Y, 24f), (fx.Pos2 - fx.Pos).Angle, 1.1f, fx.T, seed, glow);
                    EfEnd();
                }
                else if (ExkChop(code))
                    ExkChopped(fx, seed, glow);
                else if (code == Game.ExcFxRing)
                    ExkTable(fx, seed, glow);
                else if (code == Game.ExcFxTake)
                    ExkTaken(fx, seed, glow);
            }
        }

        void ExkStruck(V2 c, float r, float k, float a, int seed, bool glow)
        {
            if (a < 0f || a > 1.4f)
                return;
            EfBegin(c, 6f);
            HkSlam(c, r, k, a, seed, glow);
            EfEnd();
        }

        /// The Chop: the floor struck, and bursting up all along the split.
        void ExkChopped(Effect fx, int seed, bool glow)
        {
            float r = ExkCraterOf(fx), line = r * Game.ExcSplit / Game.ExcCraterR;
            ExkStruck(fx.Pos2, r, 1f, fx.T, seed, glow);
            V2 x = (fx.Pos2 - fx.Pos).Normalized(), y = new V2(-x.Y, x.X);
            EfBegin(fx.Pos2, 6f);
            for (int i = 0; i < 9; i++)
            {
                float along = r * 0.4f + (line + r * 0.5f) * i / 8f, b = fx.T - 0.26f * along / (line + r), v = Mathf.Clamp01(b / 0.4f);
                if (b < 0f)
                    continue;
                V2 q = fx.Pos2 + x * along + y * (7f * EfNoise(seed + i * 3));
                if (glow)
                {
                    if (v < 1f)
                        EfPuff(q, 12f, 26f, Game.ExcGold.WithAlpha(0.5f * (1f - v)));
                    continue;
                }
                if (v < 1f)
                {
                    EfPuff(q, 8f + 22f * v, 9f + 15f * v, HkDust.WithAlpha(0.36f * (1f - v)));
                    for (int j = 0; j < 3; j++)
                    {
                        float ahead = 0.35f + 0.3f * EfNoise(seed + i * 5 + j), out_ = (j - 1) * 0.45f + 0.2f * EfNoise(seed + i + j * 9);
                        Vector3 d = new Vector3(x.X * ahead + y.X * out_, x.Y * ahead + y.Y * out_, 1f).normalized, o = new Vector3(q.X, q.Y, 2f);
                        EfBar(o + d * (8f + 34f * KnUp(v)), o + d * (22f + 48f * KnUp(v)), 4f * (1f - v), 0.4f, new Rgba(1f, 0.95f, 0.84f, 1f - v), Game.ExcGold.WithAlpha(1f - v));
                    }
                }
                for (int j = -1; j <= 1; j += 2)
                    ExkRock(q + x * (10f * b) + y * (j * (6f + 60f * b)), (210f * b - 430f * b * b) * (0.85f + 0.25f * EfNoise(seed + i * 13 + j)), 5.5f, seed + i * 7 + j);
            }
            EfEnd();
        }

        void ExkRock(V2 at, float z, float size, int seed)
        {
            if (z < 0f)
                return;
            EfUp(z + 3f);
            EfRock(at, size, seed, HkDark, HkStone, HkLite, Game.ExcGold.WithAlpha(0.35f), 1f);
            EfUp();
        }

        /// The twelve: the floor struck by each, the light off them and what they leave behind them in the air.
        void ExkTable(Effect fx, int seed, bool glow)
        {
            for (int i = 0; i < Game.ExcRingN; i++)
            {
                ExkStruck(ExkLands(fx, i), 30f, 0.65f, fx.T - Game.ExcRingAt - Game.ExcRingEvery * i, seed + i * 31, glow);
                if (!ExkGhost(fx, i, fx.T, out var a, out var x, out _, out float k))
                    continue;
                x = x.normalized;
                ExkShine(a + x * 24f, a + x * (Game.ExcSwordLen * 0.82f), glow, 0.55f * k, i * 31);
                if (!ExkGhost(fx, i, fx.T - 0.04f, out var was, out _, out _, out _))
                    continue;
                Vector3 v = a - was, mid = a + x * 70f;
                if (v.magnitude < 6f)
                    continue;
                mid.z = Mathf.Max(mid.z, 6f);
                EfBegin(new V2(a.x, a.y), Mathf.Max(4f, a.z));
                if (glow)
                    EfBar(mid, mid - v * 1.6f, 16f, 2f, Game.ExcGold.WithAlpha(0.4f * k), Game.ExcGold.WithAlpha(0f));
                else
                    EfBar(mid, mid - v * 1.8f, 9f, 1f, ExkHoly.WithAlpha(0.5f * k), Game.ExcGold.WithAlpha(0f));
                EfEnd();
            }
        }

        /// The sword driven in, and the lake come for it.
        void ExkTaken(Effect fx, int seed, bool glow)
        {
            V2 c = ExkPlanted(fx);
            float t = fx.T;
            ExkStruck(c, 92f, 1f, t, seed, glow);
            if (t > ExkOpens && t < ExkOpens + 0.5f)  // the water welling up round it
                ExkSplash(c, 46f, (t - ExkOpens) / 0.5f, seed, glow);
            if (t > ExkRises && t < ExkGone + 0.1f)
                ExkArm(c + new V2(20f, 1f), ExkReach(t), new V2(-12f, 0f), false, glow, 5f);  // (from beside it, its fingers round the grip)
            if (t > ExkGone && t < ExkGone + 0.45f)  // and shut over it
                ExkSplash(c, 30f, (t - ExkGone) / 0.45f, seed + 5, glow);
        }

        /// A crown of water thrown up round `c`, `u` 0-1 through it.
        void ExkSplash(V2 c, float r, float u, int seed, bool glow)
        {
            float up = Mathf.Sin(MathX.Pi * u), fade = 1f - u * u;
            EfBegin(c, 12f);
            EfWave(c, r * (0.5f + 0.5f * KnUp(u)), 22f * up + 1f, ExkAqua.Mix(ExkFoam, 0.4f).WithAlpha((glow ? 0.14f : 0.6f) * fade), 40);
            if (!glow)
                for (int i = 0; i < 22; i++)
                {
                    float g = i * 2.4f, v = 0.75f + 0.35f * EfNoise(seed + i * 3);
                    EfBall(c + V2.FromAngle(g) * (r * (0.45f + 0.75f * u * v)), 2f + 44f * v * up, 2.6f * (1f - 0.6f * u), ExkFoam.WithAlpha(0.9f * fade), 6);
                }
            EfEnd();
        }

        /// The arm: a sleeve of water, a slim forearm, and a hand round the grip, `z` up (0: all of it), its hand `bend` off its foot; `open`: waving, else its fingers `round` px round what it holds.
        void ExkArm(V2 c, float z, V2 bend, bool open, bool glow, float round = 0f)
        {
            if (z < -48f)
                return;
            float t = game.AnimT;
            System.Func<float, Vector3> on = h =>
            {
                float k = Mathf.Clamp01((h + 10f) / 48f);
                return new Vector3(c.X + bend.X * k * k, c.Y + bend.Y * k * k, h + z);
            };
            Vector3 fist = on(38f), wrist = on(30f);
            EfBegin(c, 20f);
            if (glow)
            {
                if (fist.z > 0f)
                    EfPuff(new V2(fist.x, fist.y), Mathf.Max(3f, fist.z - 12f), 26f, ExkAqua.WithAlpha(0.35f));
                EfEnd();
                return;
            }
            Rgba skin = ExkAqua.Mix(ExkFoam, 0.55f);
            for (int i = 0; i < 13; i++)
            {
                float h = -6f + 3f * i;
                Vector3 q = on(h);
                if (q.z >= 1f)
                    EfBall(new V2(q.x, q.y), q.z, Mathf.Lerp(7.2f, 4.2f, i / 12f) + 0.35f * Mathf.Sin(h * 0.7f - t * 14f), ExkAqua.Mix(ExkFoam, 0.32f + 0.02f * i).WithAlpha(0.94f), 14);
            }
            for (int i = 0; i < 9; i++)  // the sleeve, falling back
            {
                float a = i * MathX.Tau / 9f + t * 1.6f;
                Vector3 q = on(8f + 2f * Mathf.Sin(a * 2f + t * 8f)), r = on(-4f);
                if (q.z >= 2f)
                    EfBar(new Vector3(q.x + 7.4f * Mathf.Cos(a), q.y + 7.4f * Mathf.Sin(a), q.z), new Vector3(r.x + 12f * Mathf.Cos(a), r.y + 12f * Mathf.Sin(a), Mathf.Max(1f, r.z)), 4f, 6f, ExkFoam.WithAlpha(0.8f), ExkAqua.WithAlpha(0.25f));
            }
            if (fist.z > 2f)
            {
                Vector3 up = (fist - wrist).normalized, side = new Vector3(up.z, 0f, -up.x);
                EfBall(new V2(fist.x, fist.y), fist.z, 5.8f, skin, 14);
                if (open)
                    for (int i = -2; i <= 2; i++)
                    {
                        Vector3 d = (up + side * (0.3f * i)).normalized, a = fist + d * 4f;
                        EfStick(a, a + d * (i == -2 ? 7f : 11.5f - Mathf.Abs(i) * 1.2f), 3.4f, 2.4f, skin, ExkFoam);
                    }
                else
                    for (int i = 0; i < 4; i++)
                    {
                        Vector3 q = fist + new Vector3(0f, 0f, 4.4f - 2.9f * i);
                        EfBall(new V2(q.x - 2.6f - round, q.y + 3.6f), q.z, 2.5f, skin.Mix(ExkFoam, 0.4f), 9);
                    }
            }
            for (int i = 0; i < 10; i++)  // drops running down it
            {
                Vector3 q = on(30f - 34f * Mathf.Repeat(t * 1.4f + i * 0.31f, 1f));
                if (q.z > 1f)
                    EfBall(new V2(q.x + 7f * EfNoise(i * 3), q.y + 8f * EfNoise(i * 5)), q.z, 1.7f, ExkFoam.WithAlpha(0.9f), 6);
            }
            for (int i = 0; i < 12; i++)
                EfPuff(c + V2.FromAngle(i * MathX.Tau / 12f + t) * 11f, 3f + 3f * Mathf.Sin(t * 11f + i * 2f), 5.5f, ExkFoam.WithAlpha(0.4f));
            EfEnd();
        }

        /// The lake flung round and out, `a` s on.
        void ExkFlood(V2 c, float a, bool glow)
        {
            if (a > 0.85f)
                return;
            float u = Mathf.Clamp01(a * Game.ExcFloodSpeed / (Game.ExcFloodR - Game.ExcFloodFrom)), r = Mathf.Lerp(Game.ExcFloodFrom, Game.ExcFloodR, u), fade = 1f - Mathf.Clamp01((a - 0.34f) / 0.4f);
            float h = 44f * Mathf.Sin(MathX.Pi * (0.18f + 0.8f * u)) + 6f;
            EfBegin(c, 14f);
            for (int i = 0; i < 4; i++)
                if (r - 13f * i > 10f)
                    EfWave(c, r - 13f * i, h * (1f - 0.2f * i), (i == 0 ? ExkFoam : ExkAqua.Mix(ExkDeep, 0.12f * i)).WithAlpha((glow ? 0.14f : 0.72f - 0.13f * i) * fade), 56, 0f, MathX.Tau, 0.5f);
            for (int i = 0; i < 64 && !glow; i++)
            {
                float curl = h * (0.85f + 0.22f * EfNoise(i * 3 + (int)(game.AnimT * 14f)));
                V2 d = V2.FromAngle(i * MathX.Tau / 64f + 0.05f * EfNoise(i)), p = c + d * (r + curl * 0.42f);
                EfPuff(p, curl, 6.5f + 2.5f * EfNoise(i * 5), ExkFoam.WithAlpha(0.85f * fade));
                if (i % 2 != 0)
                    continue;
                float v = Mathf.Repeat(game.AnimT * 2.6f + i * 0.37f, 1f);
                EfBall(p + d * (24f * v), Mathf.Max(1f, curl + 22f * v - 46f * v * v), 2.4f * (1f - 0.5f * v), ExkFoam.WithAlpha(fade), 6);
            }
            EfEnd();
        }

        /// Out of the sky, onto the blade held up to it.
        void ExkBeam(V2 c, float k, bool glow)
        {
            if (k <= 0.01f)
                return;
            float t = game.AnimT, q = 40f * (0.8f + 0.2f * k) * (1f + 0.06f * Mathf.Sin(t * 40f));
            EfBegin(c, 60f);
            if (glow)
            {
                EfPillar(c, q * 3.4f, 900f, Game.ExcGold.WithAlpha(0.3f * k), 0.9f);
                EfPuff(c, 40f, 70f, Game.ExcGold.WithAlpha(0.3f * k));
            }
            else
            {
                EfPillar(c, q * 1.5f, 900f, Game.ExcGold.WithAlpha(0.34f * k), 0.9f);
                EfPillar(c, q * 0.7f, 900f, ExkHoly.WithAlpha(0.6f * k), 0.9f);
                for (int i = 0; i < 14; i++)
                {
                    float f = Mathf.Repeat(t * 0.9f + i * 0.37f, 1f);
                    V2 p = c + V2.FromAngle(i * 2.4f + f * 3f) * (q * (0.5f + 0.5f * EfNoise(i * 3)));
                    EfBar(new Vector3(p.X, p.Y, 12f + 190f * f), new Vector3(p.X, p.Y, 26f + 190f * f), 1.8f, 0.5f, ExkHoly.WithAlpha(0.8f * k * Mathf.Sin(MathX.Pi * f)), Game.ExcGold.WithAlpha(0f));
                }
            }
            EfEnd();
        }

        /// The light off a blade, and what falls from it.
        void ExkShine(Vector3 a, Vector3 b, bool glow, float k, int seed)
        {
            float len = (b - a).magnitude;
            if (len < 20f)
                return;
            EfBegin(new V2((a.x + b.x) * 0.5f, (a.y + b.y) * 0.5f), Mathf.Max(1f, (a.z + b.z) * 0.5f));
            if (glow)
            {
                int n = Mathf.Clamp((int)(len / 34f), 2, 14);
                for (int i = 0; i <= n; i++)
                {
                    Vector3 q = Vector3.Lerp(a, b, (i + 0.4f) / (n + 0.8f));
                    if (q.z > 0f)
                        EfPuff(new V2(q.x, q.y), q.z, 24f + len * 0.02f, Game.ExcGold.WithAlpha(0.2f * k));
                }
            }
            else
                for (int i = 0; i < 8; i++)
                {
                    float f = Mathf.Repeat(game.AnimT * 1.3f + i * 0.31f + seed * 0.13f, 1f);
                    Vector3 q = Vector3.Lerp(a, b, 0.15f + 0.85f * Mathf.Repeat(i * 0.618f + 0.2f * EfNoise(seed + i), 1f));
                    q.z -= 22f * f;
                    if (q.z > 1f)
                        EfBall(new V2(q.x + 8f * EfNoise(seed + i * 5) * f, q.y + 8f * EfNoise(seed + i * 7) * f), q.z, 1.7f * (1f - 0.6f * f), ExkHoly.WithAlpha(0.9f * k * Mathf.Sin(MathX.Pi * f)), 6);
                }
            EfEnd();
        }

        /// Sparks and dust off the point it drags, `blade` the way that points.
        void ExkScrape(V2 c, Vector3 blade, bool glow)
        {
            float t = game.AnimT, way = Mathf.Atan2(blade.y, blade.x);
            EfBegin(c, 5f);
            if (glow)
                EfPuff(c, 6f, 24f, Game.ExcGold.WithAlpha(0.7f));
            else
            {
                for (int i = 0; i < 16; i++)
                {
                    float f = Mathf.Repeat(t * 4.2f + i * 0.383f, 1f), z = 2f + (60f + 40f * EfNoise(i * 7)) * f - 90f * f * f;
                    V2 d = V2.FromAngle(way + 0.7f * EfNoise(i * 3)), p = c + d * (70f * f);
                    if (z > 0f)
                        EfBar(new Vector3(p.X, p.Y, z), new Vector3(p.X - d.X * 12f, p.Y - d.Y * 12f, Mathf.Max(0.5f, z - 5f)), 2.4f * (1f - f), 0.4f, ExkHoly.WithAlpha(1f - f * 0.5f), Game.ExcGold.WithAlpha(0f));
                }
                for (int i = 0; i < 7; i++)
                {
                    float f = Mathf.Repeat(t * 1.9f + i * 0.29f, 1f);
                    EfPuff(c + V2.FromAngle(way) * (14f - 6f * f) + V2.FromAngle(way + MathX.Pi / 2f) * (9f * EfNoise(i * 5)), 3f + 16f * f, 6f + 12f * f, HkDust.WithAlpha(0.34f * (1f - f)));
                }
            }
            EfEnd();
        }

        /// ClipEffect: how your own lands, by its clips' numbers.
        void ExkFeel(Effect fx)
        {
            if (ExkOwner(fx) != game.MyId)
                return;
            switch (ExkCode(fx))
            {
                case Game.ExcFxFlood: ClipBlow(0.06f, 9f); break;
                case Game.ExcFxHit: ClipBlow(0.02f, 2.4f); break;
                case Game.ExcFxChop: case Game.ExcFxBigChop: ClipBlow(0.14f, 16f); break;
                case Game.ExcFxTake: ClipBlow(0.12f, 13f); break;
            }
        }
    }
}
