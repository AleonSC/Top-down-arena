using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Storm Herald's phase of the fight, by its health: three phases, then a last stand.
    public enum HeraldStage : byte { Gathering, Gale, Supercell, LastStand }

    /// What it's doing now. Each phase loops its turns, one attack at a time, with breathers (Rest) between.
    public enum HeraldTurn : byte { Rest, Strikes, Rods, Thunderclap, Crosswind, BallLightning, Downburst, StormFront, StrikeRain, RodCage, Eye }

    /// A lightning rod: falls for `Fall` seconds (a marked spot), then stands until the turn ends.
    public class HeraldRod { public V2 Pos; public float Fall; }

    /// An arc between two rods: flickers for ArcWarn seconds (T counts up), then fires for ArcLive.
    public class HeraldArc { public int A, B; public float T, Warn; }

    /// Everything about the Storm Herald's fight its body doesn't carry. The host runs it; clients get it in the
    /// snapshot (SyncHerald) to draw the rods, arcs, wind, the Conductor and the spokes, and to push their own player
    /// and bend their bullets with the wind.
    public class HeraldState : BossFight<HeraldStage, HeraldTurn>  // TransT: > 0 changing phase (can't be hurt), counting down
    {
        public int Wind;             // the Gale's wind: -1 west, +1 east, 0 still
        public float Spin;           // the last stand's spokes
        public int CondId;           // the Supercell's Conductor (a player id, 0 for none) and seconds left on the mark
        public float CondT;
        public readonly List<HeraldRod> Rods = new List<HeraldRod>();
        public readonly List<HeraldArc> Arcs = new List<HeraldArc>();

        // Its moves in the 3D view are timed by these too (HeraldBeat; HeraldMoves.cs), with BossFight's ShotIn and ShotEvery and the clock of its strikes, rods and balls (ActT).
        public int FrontSide = -1;   // the storm front: 1 rolling from the left wall to the right, -1 back

        // Host only.
        public int FrontStep, FrontGap, CageOpen, CondNext;
        public float CondWait, BoomT;  // BoomT: > 0, counting down to the thunder of strikes it marked
    }

    /// The Storm Herald (wave 40): a fight in three phases by its health, like the Warden's, then a last stand.
    ///   Gathering Storm (100-65%): it drifts along the top; Strikes (as before), Lightning rods (arcs between rods
    ///     around you), Thunderclap (rings with two gaps). Its piercing volley in the breathers.
    ///   Gale (65-30%): the wind blows across the arena all phase, turning round each turn: it pushes players and
    ///     bends every bullet. Crosswind (volleys aimed upwind), Ball lightning (slow orbs that arc to each other),
    ///     Downburst (rows of big strikes at your height).
    ///   Supercell (30-10%): the Conductor (one player at a time carries a charge that jumps to allies near them),
    ///     Storm front (a sweeping wall of strikes with a gap), Strike rain, Rod cage (rods ringed round you, one open
    ///     side).
    ///   Last stand (below 10%): in the middle, four lightning spokes turning, strikes on everyone, its volley.
    /// Built from the mockup in Docs/Mockups/storm-herald-3-phase.html. Drawn in HeraldLook.cs.
    public partial class Game
    {
        const float HeraldGaleAt = 0.65f, HeraldSupercellAt = 0.3f, HeraldLastAt = 0.1f, HeraldVolleyEvery = 1f, HeraldClapEvery = 1.5f, HeraldCrossEvery = 0.8f;
        public const float HeraldTransTime = 2f, HeraldFirst = 0.3f;  // (into a turn, before its first attack)
        public const float StrikeRadius = 70f, StrikeWarn = 1.1f, RowWarn = 0.8f, RowStep = 0.25f, HeraldFrontWarn = 0.7f, RainWarn = 0.9f, HeraldCageTwo = 3.5f;  // (the downburst's row: the first of its six, and each after it)
        public const float RodFall = 1f, ArcWarn = 0.6f, CageArcWarn = 0.5f, ArcLive = 0.25f, RodArcWidth = 16f;
        public const float WindPush = 70f, WindDrift = 60f, BallWind = 40f, BallSpeed = 80f, BallLife = 6f, BallArcRange = 200f, BallArcWidth = 12f;
        public const float ConductorRadius = 180f, ConductorTime = 3f;
        const float ConductorEvery = 8f, ConductorFirst = 3f;
        public const float SpokeLength = 700f, SpokeWidth = 18f, SpokeSpin = 20f * MathX.Pi / 180f;
        const float CageRadius = 240f;

        static readonly HeraldTurn[][] HeraldTurns =
        {
            new[] { HeraldTurn.Strikes, HeraldTurn.Rest, HeraldTurn.Rods, HeraldTurn.Rest, HeraldTurn.Thunderclap, HeraldTurn.Rest },
            new[] { HeraldTurn.Crosswind, HeraldTurn.Rest, HeraldTurn.BallLightning, HeraldTurn.Rest, HeraldTurn.Downburst, HeraldTurn.Rest },
            new[] { HeraldTurn.StormFront, HeraldTurn.Rest, HeraldTurn.StrikeRain, HeraldTurn.Rest, HeraldTurn.RodCage, HeraldTurn.Rest },
            new[] { HeraldTurn.Eye },
        };
        static readonly float[][] HeraldTimes =
        {
            new[] { 6f, 1f, 7f, 1f, 5f, 1.5f },
            new[] { 6f, 1f, 7f, 1f, 6f, 1.5f },
            new[] { 7f, 1f, 6f, 1f, 7f, 1.5f },
            new[] { 999f },
        };

        /// Seconds between a turn's attacks, in its own time (0: this one's shots go by its fire rate, or there are none).
        public static float HeraldEvery(HeraldTurn turn)
        {
            switch (turn)
            {
                case HeraldTurn.Strikes: return 1.8f;
                case HeraldTurn.Rods: return 1.4f;
                case HeraldTurn.BallLightning: return 3.5f;
                case HeraldTurn.Downburst: case HeraldTurn.Eye: return 2f;
                case HeraldTurn.StormFront: return 0.5f;
                case HeraldTurn.StrikeRain: return 0.6f;
                case HeraldTurn.RodCage: return 1.2f;
                default: return 0f;
            }
        }

        /// The turn before (-1) or after (+1) the one it's in, round its phase's list.
        public static HeraldTurn HeraldTurnBeside(HeraldState s, int by) => s.Beside(HeraldTurns, by);

        /// Every host tick: when its next volley leaves, for its moves (HeraldMoves.cs): the breathers' and the last stand's three shots, a thunderclap, the crosswind's
        /// next five (once their lanes have shown). `pace`: seconds of FireT a second. The rest go by its own clock (ActT).
        void HeraldBeat(Enemy e, float pace)
        {
            var s = e.Herald;
            if (s == null)
                return;
            s.ShotIn = s.ShotEvery = 0f;
            float every = s.TransT > 0f || s.Step < 0 ? 0f : s.Turn == HeraldTurn.Rest || s.Turn == HeraldTurn.Eye ? HeraldVolleyEvery
                : s.Turn == HeraldTurn.Thunderclap ? HeraldClapEvery : s.Turn == HeraldTurn.Crosswind ? HeraldCrossEvery : 0f;
            if (every <= 0f || pace <= 0f)
                return;
            bool clap = s.Turn == HeraldTurn.Thunderclap;
            float warned = clap ? -1f : WarnedLeft(e);
            s.ShotIn = warned >= 0f ? warned : Math.Max(0f, e.FireT) / pace + (clap ? 0f : RedWarnTime);
            s.ShotEvery = every / pace;
        }

        HeraldState HeraldOf(Enemy e) => BossOf<HeraldState>(e);

        public static bool HeraldImmune(Enemy e) => e.Type == EnemyType.StormHerald && e.Herald != null && e.Herald.TransT > 0f;

        /// Arcs, spokes and the Conductor's discharge: a little more each wave (30 at wave 40).
        float ArcDamage => 18f;  // the difficulty's per-wave damage growth scales it (Difficulty.cs)

        /// The Gale's wind as a velocity (px/s across the arena) at full strength `strength`, or zero.
        public V2 HeraldWind(float strength)
        {
            foreach (var e in Enemies.Values)
                if (e.Type == EnemyType.StormHerald && e.Herald != null && e.Herald.Wind != 0 && e.Herald.TransT <= 0f && e.Hp > 0f)
                    return new V2(e.Herald.Wind * strength, 0f);
            return V2.Zero;
        }

        /// Where the herald wants to be: drifting along the top as it always has, in the middle for the last stand.
        V2 HeraldGoal(Enemy e)
        {
            if (e.Herald != null && e.Herald.Stage == HeraldStage.LastStand)
                return ArenaMid;
            return new V2(Width / 2f + (float)Math.Sin(e.T * 0.45f) * Width * 0.3f, 150f + (float)Math.Sin(e.T * 0.7f) * 50f);
        }

        void HeraldSpecial(Enemy e, V2 tpos, float dt)
        {
            var s = HeraldOf(e);
            if (s.Step < 0)
                EnterHeraldStage(e, HeraldStage.Gathering);
            float frac = e.MaxHp > 0f ? e.Hp / e.MaxHp : 1f;

            if (s.TransT > 0f)
            {
                s.TransT -= dt;
                if (s.TransT <= 0f)
                {
                    s.TransT = 0f;
                    EnterHeraldStage(e, s.TransTo);
                    StageStartBurst(e, HeraldColor(s.Stage));
                }
                return;
            }
            BossStage to;  // its stage table (BossStages.cs)
            if (NextStage(e.Type, (byte)s.Stage, frac, out to))
            {
                if (to.How != StageEntry.Instant) { StartHeraldTransition(e, (HeraldStage)to.Stage); return; }
                EnterHeraldStage(e, (HeraldStage)to.Stage);  // straight away, as the others' last stands do
            }

            s.TurnT += dt;
            if (s.BoomT > 0f)
            {
                s.BoomT -= dt;
                if (s.BoomT <= 0f)
                    BroadcastSound(Sfx.BossThunder);  // the marked strikes land
            }
            if (s.Stage == HeraldStage.LastStand)
                s.Spin += SpokeSpin * dt;
            TickRodsAndArcs(s, dt);
            if (s.Stage == HeraldStage.Supercell)
                TickConductor(e, s, dt);

            Player target = BossTarget(e);
            V2 at = target != null ? target.Pos : tpos;

            s.ActT -= dt;
            if (s.ActT <= 0f)
                switch (s.Turn)
                {
                    case HeraldTurn.Strikes:
                        s.ActT = HeraldEvery(s.Turn);
                        StrikeEveryone(StrikeRadius, StrikeWarn);
                        for (int i = 0; i < 2; i++)
                            AddHazard(RandomInArena(80f), StrikeRadius, StrikeWarn);
                        BroadcastSound(Sfx.BossLaserWarn);
                        s.BoomT = StrikeWarn;
                        break;
                    case HeraldTurn.Rods:
                        s.ActT = HeraldEvery(s.Turn);
                        if (s.Fired == 0)
                        {
                            s.Rods.Clear();
                            s.Arcs.Clear();
                            AddRod(s, at + new V2(-300f, Rand(-60f, 60f)));
                            AddRod(s, at + new V2(300f, Rand(-60f, 60f)));
                            AddRod(s, at + new V2(Rand(-60f, 60f), -230f));
                            AddRod(s, at + new V2(Rand(-60f, 60f), 230f));
                            BroadcastSound(Sfx.BossLaserWarn);  // the rods' spots marked
                        }
                        else
                        {
                            int pair = s.Fired % 3;  // one pair, the other, then both
                            if (pair != 1) AddArc(s, 0, 1, ArcWarn);
                            if (pair != 0) AddArc(s, 2, 3, ArcWarn);
                            BroadcastSound(Sfx.BossLaserWarn);  // the arcs flicker
                        }
                        s.Fired++;
                        break;
                    case HeraldTurn.BallLightning:
                        s.ActT = HeraldEvery(s.Turn);
                        for (int k = 0; k < 3; k++)
                        {
                            var b = SpawnEnemyAt(EnemyType.BallLightning, ClampToArena(e.Pos + new V2((k - 1) * 260f, 70f), 20f), 0.3f, e.Id);
                            BroadcastFx(FxKind.Ring, b.Pos, b.Def.Color, 40f, 0.3f, Sfx.None);
                        }
                        BroadcastSound(Sfx.BossBuzz);  // the orbs crackle into being
                        break;
                    case HeraldTurn.Downburst:
                    {
                        s.ActT = HeraldEvery(s.Turn);
                        int from = s.Wind > 0 ? 0 : 5;
                        V2 lo = BossLo, hi = BossHi;
                        float y = Math.Max(lo.Y + 60f, Math.Min(hi.Y - 60f, at.Y)), step = (hi.X - lo.X - 300f) / 5f;  // (260 in the hub)
                        for (int i = 0; i < 6; i++)
                            AddHazard(new V2(lo.X + 150f + i * step, y), 110f, RowWarn + RowStep * Math.Abs(i - from));
                        BroadcastSound(Sfx.BossLaserWarn);
                        s.BoomT = RowWarn;  // the first of the row
                        break;
                    }
                    case HeraldTurn.StormFront:
                    {
                        s.ActT = HeraldEvery(s.Turn);
                        V2 lo = BossLo, hi = BossHi;
                        float x = s.FrontSide > 0 ? lo.X + 70f + s.FrontStep * 110f : hi.X - 70f - s.FrontStep * 110f;
                        if (s.FrontStep == 0)
                        {
                            BroadcastSound(Sfx.BossRumble);  // the front rolls in
                            s.BoomT = HeraldFrontWarn;
                        }
                        if (x > lo.X + 30f && x < hi.X - 30f)
                        {
                            for (int i = 0; i < 7; i++)
                                if (i != s.FrontGap && i != s.FrontGap + 1)
                                    AddHazard(new V2(x, 70f + i * 127f), 65f, HeraldFrontWarn);
                            s.FrontGap = Math.Max(0, Math.Min(5, s.FrontGap + (rng.NextDouble() < 0.5 ? -1 : 1)));
                        }
                        s.FrontStep++;
                        break;
                    }
                    case HeraldTurn.StrikeRain:
                    {
                        s.ActT = HeraldEvery(s.Turn);
                        if (s.Fired++ == 0)  // the first volley of the rain
                        {
                            BroadcastSound(Sfx.BossLaserWarn);
                            s.BoomT = RainWarn;
                        }
                        for (int i = 0; i < 3; i++)
                            AddHazard(RandomInArena(80f), 50f, RainWarn);
                        var alive = AlivePlayersList();
                        if (alive.Count > 0)
                            AddHazard(alive[rng.Next(alive.Count)].Pos, 50f, RainWarn);
                        break;
                    }
                    case HeraldTurn.RodCage:
                        if (s.Fired == 0 || (s.Fired == 1 && s.TurnT >= HeraldCageTwo))
                        {
                            s.Fired++;
                            s.ActT = RodFall;
                            s.Rods.Clear();
                            s.Arcs.Clear();
                            s.CageOpen = rng.Next(6);
                            for (int k = 0; k < 6; k++)
                                AddRod(s, at + V2.FromAngle(MathX.Tau * k / 6f + Rand(-0.1f, 0.1f)) * CageRadius);
                            BroadcastSound(Sfx.BossLaserWarn);  // the rods' spots marked
                        }
                        else
                        {
                            s.ActT = HeraldEvery(s.Turn);
                            for (int k = 0; k < 6; k++)
                                if (k != s.CageOpen)
                                    AddArc(s, k, (k + 1) % 6, CageArcWarn);
                            BroadcastSound(Sfx.BossCage);  // the cage closes
                        }
                        break;
                    case HeraldTurn.Eye:
                        s.ActT = HeraldEvery(s.Turn);
                        StrikeEveryone(StrikeRadius, StrikeWarn);
                        BroadcastSound(Sfx.BossLaserWarn);
                        s.BoomT = StrikeWarn;
                        break;
                    default:
                        s.ActT = 0.1f;
                        break;
                }
            if (s.Stage != HeraldStage.LastStand && s.TurnT >= s.TurnLen)
                NextHeraldTurn(e, s);
        }

        static Rgba HeraldColor(HeraldStage stage) => stage == HeraldStage.Gale ? new Rgba(0.5f, 0.7f, 1f)
            : stage == HeraldStage.Supercell ? new Rgba(0.66f, 0.55f, 1f) : stage == HeraldStage.LastStand ? new Rgba(0.83f, 0.55f, 1f) : new Rgba(0.56f, 0.82f, 1f);

        void StrikeEveryone(float radius, float warn)
        {
            foreach (var p in Players.Values)
                if (!p.Downed)
                    AddHazard(p.Pos, radius, warn);
        }

        void AddRod(HeraldState s, V2 pos) => s.Rods.Add(new HeraldRod { Pos = ClampToArena(pos, 40f), Fall = RodFall });

        static void AddArc(HeraldState s, int a, int b, float warn)
        {
            if (a < s.Rods.Count && b < s.Rods.Count)
                s.Arcs.Add(new HeraldArc { A = a, B = b, Warn = warn });
        }

        public static bool ArcLiveNow(HeraldArc a) => a.T >= a.Warn && a.T < a.Warn + ArcLive;

        /// Host: rods land, arcs flicker then fire (hurting anyone on the line once as they fire), and spent arcs go.
        void TickRodsAndArcs(HeraldState s, float dt)
        {
            foreach (var r in s.Rods)
                if (r.Fall > 0f)
                {
                    r.Fall -= dt;
                    if (r.Fall <= 0f)
                        BroadcastFx(FxKind.Ring, r.Pos, new Rgba(0.56f, 0.82f, 1f), 40f, 0.3f, Sfx.Clang);  // a rod lands
                }
            foreach (var a in s.Arcs)
            {
                bool was = ArcLiveNow(a);
                a.T += dt;
                if (!was && ArcLiveNow(a))
                {
                    V2 pa = s.Rods[a.A].Pos, pb = s.Rods[a.B].Pos;
                    BroadcastFx(FxKind.Bolt, pa, pb, new Rgba(0.8f, 0.92f, 1f), 0f, ArcLive, Sfx.SpellZap);
                    foreach (var p in Players.Values)
                        if (Hittable(p) && p.Pos.DistanceToSegment(pa, pb) < RodArcWidth / 2f + p.Def.HitR)
                            Damage(p, ArcDamage, "Storm Herald (lightning rods)");
                }
            }
            s.Arcs.RemoveAll(a => a.T >= a.Warn + ArcLive);
        }

        /// The Supercell's Conductor: one player at a time (taking turns) is marked for 3 s; when it runs out, lightning
        /// jumps from them to every ally inside the ring (hurting both ends), and 10 small shots burst out from them.
        /// Alone, or with everyone clear, it only grounds into the shots.
        void TickConductor(Enemy e, HeraldState s, float dt)
        {
            if (s.CondId != 0)
            {
                s.CondT -= dt;
                Player c;
                if (!Players.TryGetValue(s.CondId, out c) || c.Downed)
                {
                    s.CondId = 0;
                    s.CondWait = 1f;
                    return;
                }
                if (s.CondT > 0f)
                    return;
                var col = new Rgba(0.83f, 0.6f, 1f);
                bool jumped = false;
                foreach (var q in Players.Values)
                    if (q != c && !q.Downed && q.Pos.CloserThan(c.Pos, ConductorRadius))
                    {
                        jumped = true;
                        BroadcastFx(FxKind.Bolt, c.Pos, q.Pos, col, 0f, 0.3f, Sfx.None);
                        if (q.InvulnT <= 0f)
                            Damage(q, ArcDamage, "Storm Herald (Conductor)");
                    }
                BroadcastFx(FxKind.Bolt, new V2(c.Pos.X + Rand(-60f, 60f), -20f), c.Pos, col, 0f, 0.3f, Sfx.BossThunder);
                BroadcastFx(FxKind.Ring, c.Pos, col, ConductorRadius, 0.4f, Sfx.None);
                if (jumped && c.InvulnT <= 0f)  // the charge only hurts its carrier when it finds someone to jump to
                    Damage(c, ArcDamage, "Storm Herald (Conductor)");
                for (int i = 0; i < 10; i++)
                {
                    V2 dir = V2.FromAngle(MathX.Tau * i / 10f);
                    SpawnBullet(Defs.SmallShot, c.Pos + dir * 24f, dir * 150f, 0f, 8f, Defs.BulletDamage(Defs.SmallShot), 0, true).Source = e.Type;
                }
                s.CondId = 0;
                s.CondWait = ConductorEvery - ConductorTime;
                return;
            }
            s.CondWait -= dt;
            if (s.CondWait > 0f)
                return;
            // The next player in turn.
            var alive = AlivePlayersList();
            if (alive.Count == 0)
                return;
            alive.Sort((a, b) => a.Id.CompareTo(b.Id));
            var next = alive[s.CondNext % alive.Count];
            s.CondNext++;
            s.CondId = next.Id;
            s.CondT = ConductorTime;
            BroadcastFx(FxKind.Ring, next.Pos, new Rgba(0.83f, 0.6f, 1f), ConductorRadius, 0.5f, Sfx.BossLaserWarn);  // the charge locks on
        }

        /// Host, every tick while the herald is up: ball lightning drifts and arcs, and the spokes hurt.
        void TickHerald(float dt)
        {
            Enemy herald = null;
            foreach (var e in Enemies.Values)
                if (e.Type == EnemyType.StormHerald && !IsSpawning(e) && e.Hp > 0f)
                    herald = e;
            // Ball lightning: drifts at the nearest player on the wind, pops after 6 s.
            var balls = enemyLists.Rent();
            foreach (var b in Enemies.Values)
                if (b.Type == EnemyType.BallLightning && !IsSpawning(b) && b.Hp > 0f)
                    balls.Add(b);
            V2 wind = HeraldWind(BallWind);
            foreach (var b in balls)
            {
                // Slows and freezes hold it like any enemy (a Glacial Tomb stops it; its timer still runs).
                float hold = b.FrozenT > 0f ? 0f : b.SlowT > 0f ? b.SlowMult : 1f;
                Player near = NearestPlayer(b.Pos);
                if (near != null)
                    b.Pos += (near.Pos - b.Pos).Normalized() * BallSpeed * hold * dt;
                b.Pos = ClampToArena(b.Pos + wind * hold * dt, b.Radius);
                if (b.T >= BallLife + 0.3f)
                {
                    bool boss = HeraldBall(b);  // (a wave's Ball Lightning: its shots are its own, Squall.cs)
                    for (int i = 0; i < 8; i++)
                    {
                        V2 dir = V2.FromAngle(MathX.Tau * i / 8f + b.Id);
                        SpawnBullet(Defs.SmallShot, b.Pos + dir * b.Radius, dir * 140f, 0f, 8f, Defs.BulletDamage(Defs.SmallShot), 0, boss).Source = boss ? EnemyType.StormHerald : EnemyType.BallLightning;
                    }
                    BroadcastFx(FxKind.Ring, b.Pos, b.Def.Color, 50f, 0.3f, Sfx.SpellZap);
                    b.Hp = 0f;
                    Enemies.Remove(b.Id);  // it pops (no kill, no reward)
                }
            }
            balls.RemoveAll(b => b.Hp <= 0f);
            for (int i = 0; i < balls.Count; i++)
                for (int j = i + 1; j < balls.Count; j++)
                {
                    V2 a = balls[i].Pos, c = balls[j].Pos;
                    if (a.FartherOrAt(c, BallArcRange))
                        continue;
                    foreach (var p in Players.Values)
                        if (Hittable(p) && p.Pos.DistanceToSegment(a, c) < BallArcWidth / 2f + p.Def.HitR)
                            Damage(p, 20f, HeraldBall(balls[i]) ? "Storm Herald (ball lightning)" : "Ball Lightning (arc)");
                }
            enemyLists.Return(balls);
            if (herald == null || herald.Herald == null)
                return;
            // The last stand's spokes.
            var s = herald.Herald;
            if (s.Stage == HeraldStage.LastStand && s.TransT <= 0f)
                foreach (var p in Players.Values)
                {
                    if (!Hittable(p))
                        continue;
                    for (int k = 0; k < 4; k++)
                    {
                        V2 tip = herald.Pos + V2.FromAngle(s.Spin + k * MathX.Pi / 2f) * SpokeLength;
                        if (p.Pos.DistanceToSegment(herald.Pos, tip) < SpokeWidth / 2f + p.Def.HitR)
                        {
                            Damage(p, ArcDamage, "Storm Herald (eye of the storm)");
                            break;
                        }
                    }
                }
        }

        void EnterHeraldStage(Enemy e, HeraldStage stage)
        {
            var s = HeraldOf(e);
            s.Stage = stage;
            s.Step = -1;
            s.Wind = stage == HeraldStage.Gale ? -1 : 0;  // the first turn turns it round to blow east
            s.CondId = 0;
            s.CondWait = ConductorFirst;
            s.Rods.Clear();
            s.Arcs.Clear();
            s.BoomT = 0f;
            if (stage == HeraldStage.LastStand)
            {
                ClearBallLightning();
                BroadcastSound(Sfx.BossWarp);  // the eye forms
            }
            NextHeraldTurn(e, s);
            DoLog("the Storm Herald: " + stage);
        }

        void StartHeraldTransition(Enemy e, HeraldStage to)
        {
            var s = HeraldOf(e);
            s.TransT = HeraldTransTime;
            s.TransTo = to;
            s.Wind = 0;
            s.CondId = 0;
            s.BoomT = 0f;  // its marked strikes are gone
            s.Rods.Clear();
            s.Arcs.Clear();
            ClearBallLightning();
            Hazards.Clear();
            HostClearEnemyBullets();
            BroadcastFx(FxKind.Ring, e.Pos, HeraldColor(to), 900f, 0.8f, Sfx.BossChime);
            DoLog("the Storm Herald: changing to " + to);
        }

        void NextHeraldTurn(Enemy e, HeraldState s)
        {
            s.NextTurn(this, HeraldTurns, HeraldTimes);
            s.ActT = HeraldFirst;
            s.Fired = 0;
            s.Rods.Clear();
            s.Arcs.Clear();
            if (s.Stage == HeraldStage.Gale && s.Turn != HeraldTurn.Rest)
            {
                s.Wind = s.Wind > 0 ? -1 : 1;  // the wind turns round with each attack
                BroadcastSound(Sfx.BossWhoosh);  // a gust as it turns
            }
            if (s.Turn == HeraldTurn.StormFront)
            {
                s.FrontSide = -s.FrontSide;
                s.FrontStep = 0;
                s.FrontGap = 1 + rng.Next(4);
            }
            e.FireT = HeraldFirst;
        }

        void ClearBallLightning() => RemoveAll(EnemyType.BallLightning);

        /// A Ball Lightning the Herald made (not a wave's, Squall.cs).
        bool HeraldBall(Enemy b)
        {
            Enemy p;
            return b.ParentId != 0 && Enemies.TryGetValue(b.ParentId, out p) && p.Type == EnemyType.StormHerald;
        }

        void HeraldFire(Enemy e, V2 tpos, float aim)
        {
            var s = HeraldOf(e);
            if (s.TransT > 0f)
            {
                e.FireT = 0.2f;
                return;
            }
            switch (s.Turn)
            {
                case HeraldTurn.Rest:
                case HeraldTurn.Eye:  // its old volley: 3 piercing shots
                    e.FireT = HeraldVolleyEvery;
                    for (int i = -1; i <= 1; i++)
                        WarnedShot(e, aim + i * 0.15f, 330f, Defs.PierceShot);
                    break;
                case HeraldTurn.Thunderclap:  // rings of 36 with two gaps, each turned 25 degrees
                {
                    e.FireT = HeraldClapEvery;
                    e.Ang += 25f * MathX.Pi / 180f;
                    const int n = 36;
                    const float step = MathX.Tau / n;
                    EnemyRing(e, n, e.Ang + step * 0.5f, 160f, Defs.SmallShot, e.Ang, 2f * step, twin: true);  // (the gaps at its heading and behind)
                    BroadcastFx(FxKind.Ring, e.Pos, new Rgba(0.56f, 0.82f, 1f), 160f, 0.4f, Sfx.BossThunder);
                    break;
                }
                case HeraldTurn.Crosswind:  // 5 piercing shots aimed upwind, so the wind carries them onto you
                {
                    e.FireT = HeraldCrossEvery;
                    float flight = tpos.DistanceTo(e.Pos) / 260f;
                    V2 at = tpos - HeraldWind(WindDrift) * flight;
                    float a = (at - e.Pos).Angle;
                    for (int i = -2; i <= 2; i++)
                        WarnedShot(e, a + i * 0.12f, 260f, Defs.PierceShot);
                    break;
                }
                default:  // its strikes, rods and the rest come from HeraldSpecial
                    e.FireT = 0.2f;
                    break;
            }
        }

        void SyncHerald(NetSync s, Enemy e)
        {
            bool has = e.Herald != null;
            s.Bool(ref has);
            if (!has)
                return;
            var q = e.Herald ?? (e.Herald = new HeraldState { Step = 0 });
            int stage = (int)q.Stage, turn = (int)q.Turn, transTo = (int)q.TransTo, wind = q.Wind + 1;
            s.Byte(ref stage);
            s.Byte(ref turn);
            s.Byte(ref transTo);
            s.Byte(ref wind);
            s.Float(ref q.TurnT);
            s.Float(ref q.TransT);
            s.Float(ref q.Spin);
            s.Int(ref q.CondId);
            s.Float(ref q.CondT);
            int rods = q.Rods.Count;
            s.Byte(ref rods);
            if (s.Reading)
            {
                q.Rods.Clear();
                for (int i = 0; i < rods; i++)
                    q.Rods.Add(new HeraldRod());
            }
            foreach (var r in q.Rods)
            {
                s.Vec(ref r.Pos);
                s.Float(ref r.Fall);
            }
            int arcs = q.Arcs.Count;
            s.Byte(ref arcs);
            if (s.Reading)
            {
                q.Arcs.Clear();
                for (int i = 0; i < arcs; i++)
                    q.Arcs.Add(new HeraldArc());
            }
            foreach (var a in q.Arcs)
            {
                s.Byte(ref a.A);
                s.Byte(ref a.B);
                s.Float(ref a.T);
                s.Float(ref a.Warn);
            }
            if (s.Reading)
            {
                q.Stage = (HeraldStage)stage;
                q.Turn = (HeraldTurn)turn;
                q.TransTo = (HeraldStage)transTo;
                q.Wind = wind - 1;
            }
            // What its moves are timed by (HeraldBeat).
            q.SyncBeat(s);
            s.Float(ref q.ActT);
            bool right = q.FrontSide > 0;
            s.Bool(ref right);
            q.FrontSide = right ? 1 : -1;
        }

        /// Clients, each frame: the clocks run between snapshots (the turn, rods falling, arcs, the Conductor, the spokes).
        void UpdateHeraldView(float dt)
        {
            if (IsHost)
                return;
            foreach (var e in Enemies.Values)
                if (e.Type == EnemyType.StormHerald && e.Herald != null)
                {
                    var s = e.Herald;
                    s.TurnT += dt;
                    s.TransT = Math.Max(0f, s.TransT - dt);
                    s.CountDown(dt);
                    BossFight.CountDown(ref s.ActT, HeraldEvery(s.Turn), dt);
                    if (s.CondId != 0)
                        s.CondT = Math.Max(0f, s.CondT - dt);
                    if (s.Stage == HeraldStage.LastStand && s.TransT <= 0f)
                        s.Spin += SpokeSpin * dt;
                    foreach (var r in s.Rods)
                        r.Fall = Math.Max(0f, r.Fall - dt);
                    foreach (var a in s.Arcs)
                        a.T += dt;
                }
        }
    }
}
