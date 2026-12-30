using System;
using System.Collections.Generic;

namespace Arena
{
    /// Excalibur: the DPS Knight's fourth ultimate (lobby key 3 of the Ultimate row; Warhorn Volley stays the default). Its rework: Docs/ExcaliburRework.md.
    ///   - The draw, Lady of the Lake (ExcDraw s): a pool opens ahead of you and an arm of water holds the sword up. You take it (ExcGrab), and your first turn
    ///     with it (ExcFloodAt) flings the lake out: ExcFloodDamage to everything it reaches within ExcFloodR, pushed ExcFloodPush back.
    ///   - Too Heavy (ExcTime s): your weapon is put away and Fire, while held, heaves the sword about, one swing into the next:
    ///       1 the Heave: dragged behind you, then round in front from your right to your left.
    ///       2 the Spin: its weight takes you all the way round.
    ///       3 the Chop: up overhead and down. A crater ExcCraterAt ahead (ExcCraterR) and the floor split ExcSplit further. It sticks, and lifts you off your feet.
    ///     Each hits an enemy once; let go of Fire for ExcChain s and it starts over. The first two cut the small enemy shots the blade meets, the Chop every one in its crater.
    ///   - The end, Round Table (ExcEnd s, after the ExcTime; a swing under way is finished first): the sword is held up and twelve of light come down round where you
    ///     stand (ExcRingLand each), go round once with your swing (ExcRingRound) and fly outward (ExcRingFly). You drive the sword into the floor, and the
    ///     lake comes up and takes it back (only drawn: you have your weapon again). Going down, the wave ending or the slot changing ends it at once.
    /// Pushes and launches skip heavies and bosses. All damage scales by your damage. Mastered: ExcTimeMastered s, and the crater and its split ExcMasterReach bigger.
    /// Replicated: Player.ExcT (time left, the draw and the end included; 0 = off), ExcAge (seconds since the cast) and ExcSwing (the swing's number plus how far
    /// through it is, 0..1). The rest is FxKind.Excalibur (ExcFx*). Drawn by Game/ExcaliburLook.cs and Game/Views/Models/ExcaliburMoves.cs.
    public partial class Game
    {
        public const float ExcDraw = 1.45f, ExcTime = 10f, ExcTimeMastered = 13f, ExcEnd = 2.3f;
        public const float ExcGrab = 0.68f, ExcFloodAt = 1.2f, ExcFloodDamage = 60f, ExcFloodFrom = 40f, ExcFloodR = 220f, ExcFloodSpeed = 420f, ExcFloodPush = 90f, ExcFloodAir = 0.42f;
        public const float ExcDrawMove = 0.5f, ExcMove = 0.9f, ExcChopMove = 0.5f;
        /// The swings: how long each is (s), when it cuts, and what it does.
        public const int ExcSwings = 3;
        public static readonly float[] ExcSwingTime = { 0.86f, 0.38f, 1.16f }, ExcSwingDamage = { 200f, 260f, 650f };
        public const float ExcHeaveFrom = 0.7f, ExcHeaveTo = 0.84f, ExcHeaveArc = 200f, ExcSpinTo = 0.34f, ExcReach = 210f, ExcHeavePush = 18f, ExcSpinPush = 26f;
        public const float ExcChopDown = 0.5f, ExcChopAt = 0.62f, ExcStuckTo = 1f, ExcCraterAt = 126f, ExcCraterR = 122f, ExcSplit = 130f, ExcSplitHalf = 26f, ExcChopPush = 58f, ExcChopAir = 0.6f;
        public const float ExcChain = 0.5f, ExcMasterReach = 0.3f;
        /// The Round Table: when (s into the end) the first sword lands and how far apart they do, when they go round, when they leave; and the sword driven in.
        public const int ExcRingN = 12;
        public const float ExcRingAt = 0.44f, ExcRingEvery = 0.045f, ExcRingTurn = 1.2f, ExcRingHit = 1.32f, ExcRingStop = 1.72f, ExcRingGo = 1.92f, ExcPlantAt = 1.98f, ExcLetGo = 2.24f;
        public const float ExcRingR = 158f, ExcRingLandR = 32f, ExcRingRoundR = 190f, ExcRingSpeed = 1500f, ExcRingFar = 500f, ExcRingHalf = 24f, ExcEndMove = 0.5f, ExcFlyPush = 92f;
        public const float ExcRingLand = 60f, ExcRingRound = 180f, ExcRingFly = 120f;
        public const float ExcFloodFx = 0.9f, ExcChopFx = 2.6f, ExcRingFx = 2.4f, ExcTakeFx = 1.8f, ExcHitFx = 0.6f;
        public const float ExcSwordLen = 190f;  // the look: the blade's length, hilt to tip
        /// FxKind.Excalibur's Radius: what it is, plus 10 for each of its player's id. Pos2: a point along the way it faces (a Chop's: its crater's middle).
        public const int ExcFxDraw = 1, ExcFxFlood = 2, ExcFxHit = 3, ExcFxChop = 4, ExcFxRing = 5, ExcFxTake = 6, ExcFxBigChop = 7;
        public static readonly Rgba ExcGold = new Rgba(1f, 0.8f, 0.35f), ExcHoly = new Rgba(1f, 0.95f, 0.77f), ExcGem = new Rgba(0.35f, 0.82f, 1f);

        /// Excalibur's entry: key 3 of the DPS Knight's Ultimate row. Upgrades.Abilities gathers it.
        internal static readonly AbilityDef[] ExcaliburUltimates =
        {
            new AbilityDef
            {
                Id = AbilityId.Excalibur, Kit = Kit.Knight, Role = Role.Dps, Choice = AbilityDef.Ult, UltKey = 3,
                Name = "Excalibur", Cooldown = 70f,
                Desc = "The Lady of the Lake hands you a sword too heavy to swing. For 10 s Fire heaves it round, spins you and chops the floor open. Twelve more join in at the end.",
                Capstone = "Lasts 13 s, and the chop's crater and split are 30% bigger.",
                Bot = b => b.HaveTarget && b.TargetD < 260f,
            },
        };

        /// The lake flung out, or the twelve swords: on the floor where it began, and finished whatever becomes of its player.
        class ExcLake { public int Owner; public V2 At; public float R; public readonly HashSet<int> Hit = new HashSet<int>(); }
        class ExcTable { public int Owner, Landed; public V2 At; public float Aim, T; public bool Round; public readonly HashSet<int> Hit = new HashSet<int>(); }

        readonly List<ExcLake> excLakes = new List<ExcLake>();
        readonly List<ExcTable> excTables = new List<ExcTable>();
        readonly List<int> excCut = new List<int>();

        /// The sword is out (the draw and the end included).
        public static bool ExcOn(Player p) => p.ExcT > 0f && !p.Downed;
        /// The Round Table: its last ExcEnd s.
        public static bool ExcEnding(Player p) => ExcOn(p) && p.ExcT <= ExcEnd && p.ExcAge >= ExcDraw;
        /// Between the two: Fire swings.
        public static bool ExcReady(Player p) => ExcOn(p) && p.ExcAge >= ExcDraw && p.ExcT > ExcEnd;
        /// The swing's number (from 1; 0 before the first) from the replicated ExcSwing.
        public static int ExcSwingNo(Player p) => (int)Math.Floor(p.ExcSwing);
        /// Which swing that is: 0 the Heave, 1 the Spin, 2 the Chop.
        public static int ExcSwingOf(int no) => (Math.Max(1, no) - 1) % ExcSwings;
        /// How far into its swing it is (s); -1: none under way.
        public static float ExcSwingAge(Player p)
        {
            int no = ExcSwingNo(p);
            float k = p.ExcSwing - no;
            return no < 1 || k <= 0f ? -1f : k * ExcSwingTime[ExcSwingOf(no)];
        }
        /// Your speed share (Player.Speed): slowed while drawing and raising it, held where you are while it's stuck in the floor.
        public static float ExcSpeed(Player p)
        {
            if (p.ExcT <= 0f)
                return 1f;
            if (p.ExcAge < ExcDraw)
                return ExcDrawMove;
            if (p.ExcT <= ExcEnd)
                return ExcEnd - p.ExcT >= ExcRingGo ? 0f : ExcEndMove;
            float t = ExcSwingAge(p);
            return t < 0f || ExcSwingOf(ExcSwingNo(p)) != 2 ? ExcMove : t >= ExcChopDown && t < ExcStuckTo ? 0f : ExcChopMove;
        }
        /// The size of the Chop's crater and split.
        public static float ExcBig(bool mastered) => mastered ? 1f + ExcMasterReach : 1f;
        /// Where sword `i` of the twelve stands, from the way you faced.
        public static float ExcRingAngle(int i) => (i * 30f - 75f) * MathX.Pi / 180f;
        /// How far round (rad) the twelve have gone, and how far out each is, `t` s into the end.
        public static float ExcRingTurned(float t) => -3.6f * ExcSoft((t - ExcRingTurn) / (ExcRingStop + 0.06f - ExcRingTurn));
        public static float ExcRingOut(float t) =>
            ExcRingR - 26f * ExcSoft((t - ExcRingTurn) / 0.2f) + 26f * ExcSoft((t - ExcRingStop) / 0.12f) + ExcRingSpeed * Math.Max(0f, t - ExcRingGo);
        static float ExcSoft(float u) { u = Math.Max(0f, Math.Min(1f, u)); return u * u * (3f - 2f * u); }

        void ExcFx(Player p, int code, V2 at, V2 to, float dur, Sfx sound) => BroadcastFx(FxKind.Excalibur, at, to, ExcGold, p.Id * 10 + code, dur, sound);

        void CastExcalibur(Player p, bool mastered)
        {
            p.ExcT = ExcDraw + (mastered ? ExcTimeMastered : ExcTime) + ExcEnd;
            p.ExcAge = 0f;
            p.ExcSwing = 0f;
            p.ExcStep = 0;
            p.ExcRest = 0f;
            p.ExcSwingT = -1f;
            p.ExcMastered = mastered;
            p.ExcUp = true;
            p.ExcTabled = p.ExcPlanted = false;
            p.UltT = p.ExcT;
            ExcFx(p, ExcFxDraw, p.Pos, p.Pos + V2.FromAngle(p.Aim), ExcDraw, Sfx.ExcaliburDraw);
        }

        /// It's over: your weapon is back in your hands.
        void EndExcalibur(Player p)
        {
            if (!p.ExcUp)
                return;
            p.ExcUp = false;
            p.ExcT = 0f;
            p.ExcSwingT = -1f;
            p.ExcSwing = 0f;
            if (p.Slots[Upgrades.UltSlot].Id == AbilityId.Excalibur)
                p.UltT = 0f;
        }

        /// Host, every tick: the clock, the draw's flood, the swing, the end; then the lakes and the tables.
        void TickExcalibur(float dt)
        {
            foreach (var p in Players.Values)
            {
                if (!p.ExcUp)
                    continue;
                if (p.Slots[Upgrades.UltSlot].Id != AbilityId.Excalibur || p.Downed || !AbilitiesRun)
                {
                    EndExcalibur(p);
                    continue;
                }
                float was = p.ExcAge;
                p.ExcAge += dt;
                p.ExcT -= dt;
                if (was < ExcFloodAt && p.ExcAge >= ExcFloodAt)
                {
                    excLakes.Add(new ExcLake { Owner = p.Id, At = p.Pos, R = ExcFloodFrom });
                    ExcFx(p, ExcFxFlood, p.Pos, p.Pos + V2.FromAngle(p.Aim), ExcFloodFx, Sfx.ExcaliburFlood);
                }
                TickExcSwing(p, dt);
                if (p.ExcT <= ExcEnd && p.ExcSwingT >= 0f)
                    p.ExcT = ExcEnd + 0.001f;  // (the swing under way first)
                if (p.ExcT <= ExcEnd)
                    TickExcEnd(p);
                p.UltT = Math.Max(0f, p.ExcT);
                if (p.ExcT <= 0f)
                    EndExcalibur(p);
            }
            TickExcLakes(dt);
            TickExcTables(dt);
        }

        // --- Fire ---------------------------------------------------------------------------------------------------------------------

        bool ExcMay(Player p) => ExcReady(p) && p.Firing && !p.ParryActive && p.StunT <= 0f && State != MatchState.GameOver;

        /// TickPlayers' fire branch while the sword is out: Fire heaves it (the weapon is put away).
        void ExcaliburTrigger(Player p)
        {
            if (p.ExcSwingT < 0f && ExcMay(p))
                ExcSwingOff(p, 0f);
        }

        /// The next swing, `into` s in already.
        void ExcSwingOff(Player p, float into)
        {
            if (p.ExcRest > ExcChain)
                p.ExcStep += (ExcSwings - p.ExcStep % ExcSwings) % ExcSwings;  // (left alone: from the Heave again)
            p.ExcStep++;
            p.ExcSwingT = into;
            p.ExcRest = 0f;
            p.ExcStruck.Clear();
            p.ExcSwing = p.ExcStep + 0.001f;
            p.ExcSwung[ExcSwingOf(p.ExcStep)]++;
            BroadcastSound(ExcSwingOf(p.ExcStep) == 2 ? Sfx.ExcaliburRaise : Sfx.ExcaliburSwing);
        }

        void TickExcSwing(Player p, float dt)
        {
            if (p.ExcSwingT < 0f)
            {
                p.ExcRest += dt;
                p.ExcSwing = p.ExcStep;
                return;
            }
            int swing = ExcSwingOf(p.ExcStep);
            float was = p.ExcSwingT, t = p.ExcSwingT = was + dt, all = ExcSwingTime[swing];
            if (swing == 0 && t >= ExcHeaveFrom && was < ExcHeaveTo)
                ExcSweep(p, 0, (was - ExcHeaveFrom) / (ExcHeaveTo - ExcHeaveFrom), (t - ExcHeaveFrom) / (ExcHeaveTo - ExcHeaveFrom));
            else if (swing == 1 && was < ExcSpinTo)
                ExcSweep(p, 1, was / ExcSpinTo, t / ExcSpinTo);
            else if (swing == 2 && was < ExcChopAt && t >= ExcChopAt)
                ExcChop(p);
            if (t < all)
                p.ExcSwing = p.ExcStep + Math.Max(0.001f, Math.Min(0.999f, t / all));
            else if (ExcMay(p))
                ExcSwingOff(p, t - all);
            else
            {
                p.ExcSwingT = -1f;
                p.ExcSwing = p.ExcStep;
            }
        }

        /// How far through swing 0 or 1 its blade meets what stands at `off` (rad, to your right) from your aim; over 1: never.
        static float ExcMeets(int swing, float off, float slack)
        {
            const float deg = 180f / MathX.Pi;
            if (swing == 0)
            {
                float half = ExcHeaveArc * 0.5f, g = off * deg;
                return Math.Abs(g) > half + slack * deg ? 9f : Math.Max(0f, Math.Min(1f, (half - g) / ExcHeaveArc));
            }
            float from = 20f - off * deg;
            return (from - 360f * (float)Math.Floor(from / 360f)) / 360f;
        }

        /// The blade goes from `k0` to `k1` of the way round: who it passes, and their small shots.
        void ExcSweep(Player p, int swing, float k0, float k1)
        {
            float dmg = ExcSwingDamage[swing] * p.Stats.DmgMult;
            foreach (var e in AllFoes(by: p.Id))
            {
                float d = e.Pos.DistanceTo(p.Pos);
                if (d - e.Radius > ExcReach || p.ExcStruck.Contains(e.Id) || ExcMeets(swing, MathX.WrapPi((e.Pos - p.Pos).Angle - p.Aim), BodySlack(d, e.Radius)) > k1)
                    continue;
                p.ExcStruck.Add(e.Id);
                V2 outward = AwayFrom(e.Pos, p.Pos, V2.FromAngle(p.Aim)), along = new V2(outward.Y, -outward.X), way = (outward * 0.55f + along * 0.8f).Normalized();
                ExcStrike(p, e, dmg, way, swing == 0 ? ExcHeavePush : ExcSpinPush, 0.2f, p.ExcStruck.Count <= 6);
            }
            excCut.Clear();
            foreach (var b in Bullets.Values)
            {
                if (!Defs.IsEnemyShot(b.Kind) || Defs.Unblockable(b.Kind) || b.Radius > 8f || b.Pos.DistanceTo(p.Pos) - b.Radius > ExcReach)
                    continue;
                float k = ExcMeets(swing, MathX.WrapPi((b.Pos - p.Pos).Angle - p.Aim), 0f);
                if (k <= k1 && k >= k0 - 0.1f)
                    excCut.Add(b.Id);
            }
            ExcCutShots(p);
        }

        /// One enemy struck: its damage, a push (not a heavy's) and up in the air for `air` s (`again`: even one only just down); `seen`: its spark on every screen.
        void ExcStrike(Player p, Enemy e, float dmg, V2 way, float push, float air, bool seen, bool again = false)
        {
            if (seen)
                ExcFx(p, ExcFxHit, e.Pos - way * (e.Radius * 0.6f), e.Pos + way * 20f, ExcHitFx, Sfx.None);
            if (!Heavy(e))
                KnockEnemy(e, way * push);
            p.ExcHits++;
            HurtEnemy(e, dmg, p.Id);
            if (air > 0f)
                Launch(e, air, again);
        }

        void ExcCutShots(Player p)
        {
            foreach (int id in excCut)
            {
                AddFx(FxKind.Spark, Bullets[id].Pos, ExcHoly, 8f, 0.2f);
                KillBullet(id);
                p.ExcCuts++;
            }
        }

        /// It comes down: the crater, and the floor split on ahead.
        void ExcChop(Player p)
        {
            float big = ExcBig(p.ExcMastered), r = ExcCraterR * big, far = r + ExcSplit * big, dmg = ExcSwingDamage[2] * p.Stats.DmgMult;
            V2 dir = V2.FromAngle(p.Aim), side = dir.Orthogonal(), at = p.Pos + dir * ExcCraterAt;
            Func<V2, float, bool> within = (q, size) =>
            {
                V2 d = q - at;
                float x = d.Dot(dir);
                return d.Length - size <= r || x > 0f && x - size <= far && Math.Abs(d.Dot(side)) - size <= ExcSplitHalf * big;
            };
            int n = 0;
            foreach (var e in AllFoes(by: p.Id))
                if (within(e.Pos, e.Radius))
                    ExcStrike(p, e, dmg, AwayFrom(e.Pos, at, dir), ExcChopPush * (1f - 0.45f * Math.Min(1f, e.Pos.DistanceTo(at) / r)), ExcChopAir, n++ < 6, again: true);
            excCut.Clear();
            foreach (var b in Bullets.Values)
                if (Defs.IsEnemyShot(b.Kind) && within(b.Pos, b.Radius))
                    excCut.Add(b.Id);
            ExcCutShots(p);
            ExcFx(p, p.ExcMastered ? ExcFxBigChop : ExcFxChop, p.Pos, at, ExcChopFx, Sfx.ExcaliburChop);
        }

        // --- The lake and the Round Table ---------------------------------------------------------------------------------------------

        void TickExcLakes(float dt)
        {
            for (int i = excLakes.Count - 1; i >= 0; i--)
            {
                var w = excLakes[i];
                var p = PlayerOrNull(w.Owner);
                w.R = Math.Min(ExcFloodR, w.R + ExcFloodSpeed * dt);
                if (p != null)
                    foreach (var e in AllFoes(by: p.Id))
                    {
                        if (e.Pos.DistanceTo(w.At) - e.Radius > w.R || !w.Hit.Add(e.Id))
                            continue;
                        ExcStrike(p, e, ExcFloodDamage * p.Stats.DmgMult, AwayFrom(e.Pos, w.At, V2.FromAngle(p.Aim)), ExcFloodPush, ExcFloodAir, false);
                    }
                if (p == null || w.R >= ExcFloodR)
                    excLakes.RemoveAt(i);
            }
        }

        /// The end: the twelve called down where you stand, then the sword driven into the floor.
        void TickExcEnd(Player p)
        {
            V2 dir = V2.FromAngle(p.Aim);
            if (!p.ExcTabled)
            {
                p.ExcTabled = true;
                excTables.Add(new ExcTable { Owner = p.Id, At = p.Pos, Aim = p.Aim });
                ExcFx(p, ExcFxRing, p.Pos, p.Pos + dir, ExcRingFx, Sfx.ExcaliburTable);
            }
            if (!p.ExcPlanted && ExcEnd - p.ExcT >= ExcPlantAt)
            {
                p.ExcPlanted = true;
                ExcFx(p, ExcFxTake, p.Pos, p.Pos + dir, ExcTakeFx, Sfx.ExcaliburTake);
            }
        }

        void TickExcTables(float dt)
        {
            for (int i = excTables.Count - 1; i >= 0; i--)
            {
                var w = excTables[i];
                var p = PlayerOrNull(w.Owner);
                if (p == null)
                {
                    excTables.RemoveAt(i);
                    continue;
                }
                w.T += dt;
                float dmg = p.Stats.DmgMult;
                for (; w.Landed < ExcRingN && w.T >= ExcRingAt + ExcRingEvery * w.Landed; w.Landed++)
                {
                    V2 at = w.At + V2.FromAngle(w.Aim + ExcRingAngle(w.Landed)) * ExcRingR;
                    foreach (var e in AllFoes(by: p.Id))
                        if (e.Pos.CloserThan(at, ExcRingLandR + e.Radius))
                            ExcStrike(p, e, ExcRingLand * dmg, AwayFrom(e.Pos, at, V2.FromAngle(w.Aim)), 0f, 0f, true);
                    BroadcastSound(Sfx.ExcaliburLand);
                }
                if (!w.Round && w.T >= ExcRingHit)
                {
                    w.Round = true;
                    int n = 0;
                    foreach (var e in AllFoes(by: p.Id))
                    {
                        if (!e.Pos.CloserThan(w.At, ExcRingRoundR + e.Radius))
                            continue;
                        V2 d = AwayFrom(e.Pos, w.At, V2.FromAngle(w.Aim));
                        ExcStrike(p, e, ExcRingRound * dmg, new V2(d.Y, -d.X), 40f, 0.34f, n++ < 8);
                    }
                    excCut.Clear();
                    foreach (var b in Bullets.Values)
                        if (Defs.IsEnemyShot(b.Kind) && !Defs.Unblockable(b.Kind) && b.Radius <= 8f && b.Pos.CloserThan(w.At, ExcRingRoundR))
                            excCut.Add(b.Id);
                    ExcCutShots(p);
                }
                if (w.T >= ExcRingGo)
                {
                    float r = ExcRingOut(w.T), turned = w.Aim + ExcRingTurned(w.T);
                    foreach (var e in AllFoes(by: p.Id))
                    {
                        V2 d = e.Pos - w.At;
                        float l = d.Length;
                        if (l - e.Radius > r || w.Hit.Contains(e.Id))
                            continue;
                        bool met = l - e.Radius <= ExcRingRoundR;  // (all of them close in; further out, those in one's way)
                        for (int k = 0; k < ExcRingN && !met; k++)
                        {
                            V2 way = V2.FromAngle(turned + ExcRingAngle(k));
                            met = d.Dot(way) > 0f && Math.Abs(d.Dot(way.Orthogonal())) <= ExcRingHalf + e.Radius;
                        }
                        if (!met)
                            continue;
                        w.Hit.Add(e.Id);
                        ExcStrike(p, e, ExcRingFly * dmg, AwayFrom(e.Pos, w.At, V2.FromAngle(w.Aim)), ExcFlyPush, 0.5f, w.Hit.Count <= 8);
                    }
                    if (r >= ExcRingR + ExcRingFar)
                        excTables.RemoveAt(i);
                }
            }
        }

        // --- Network: the player's Excalibur fields (SyncPlayer) ---

        void SyncExcalibur(NetSync s, Player p)
        {
            s.Float(ref p.ExcT);  // Excalibur
            if (p.ExcT > 0f)
            {
                s.Float(ref p.ExcAge);
                s.Float(ref p.ExcSwing);
            }
        }
    }
}
