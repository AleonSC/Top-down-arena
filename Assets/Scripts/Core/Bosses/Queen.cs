using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Hive Queen's phase of the fight, by her health: Swarm, Honeycomb, Frenzy, then a last stand.
    public enum QueenStage : byte { Swarm, Honeycomb, Frenzy, LastStand }

    /// What she's doing right now. Each phase loops through its turns, one mechanic at a time, with a short
    /// breather (Rest) between them.
    public enum QueenTurn : byte { Rest, Drones, Bombers, Fan, Rings, Eggs, Cells, Spray, Cloud, Dive, Barrage, LastStand }

    /// A hex cell of the Honeycomb's floor that's sealing: it glows for CellWarn, then seals (hurting whoever is
    /// inside), then fades.
    public class QueenCell
    {
        public ushort Index;
        public float T;
        public bool Hit;  // host: has it sealed yet
    }

    /// Everything about the Hive Queen's fight that her body doesn't already carry. The host runs it; clients get it
    /// in the snapshot (WriteQueen / ReadQueen) to draw the cells, the swarm cloud and the dive.
    public class QueenState : BossFight<QueenStage, QueenTurn>  // TransT: > 0 changing phase (can't be hurt), counting down
    {
        public QueenState() { Step = 0; }
        public float Aux;                // the nectar spray's sweep, 0..1 across its 140 degrees; in the last stand, which way the spiral's first arm points
        public int FlingSide = -1;       // which side her next bombers go out on (1: to the right of the way to you), for her moves (QueenMoves.cs)
        public readonly List<QueenCell> Cells = new List<QueenCell>();
        public bool CloudOn, CloudHome;  // the swarm cloud, and whether it's flying back to her
        public V2 Cloud, CloudDisp;
        public V2 Shadow;                // the royal dive: where she'll land
        public float DiveT;              // seconds into the current dive
        public int Dives;                // dives done this turn

        // Host only.
        public int Wave, Globs, FlankSide = 1;
        public float WaveT, SprayDir = 1f, BombT;
        public V2 DiveFrom;
        public bool Landed;
        public readonly HashSet<int> Royal = new HashSet<int>();    // her shield drones from this Drones turn
        public readonly HashSet<int> Homing = new HashSet<int>();   // ...flying back into her to heal her
        public readonly Dictionary<int, V2> LastPos = new Dictionary<int, V2>(), Vel = new Dictionary<int, V2>();
    }

    public partial class Game
    {
        // Health at which each phase starts (the same as the Warden's).
        const float HoneycombAt = 0.65f, FrenzyAt = 0.3f, QueenLastStandAt = 0.1f;
        public const float QueenTransTime = 2f;
        // Swarm: drones (shield), bombers, fan, rings.
        const float QueenSwarmHp = 3f;      // her drones have 3x normal shard health
        const int QueenSwarmCap = 8;
        const float DroneHeal = 0.02f;      // a drone that makes it back into her heals her this much
        const float BomberBlast = 60f, BomberDamage = 22f;
        // Swarm's bombers come at you from the side: out to a flank point FlankOut px beside you (left and right in turn),
        // swooping round (FlankTurn rad/s), then they lock onto where you are (a target marker) and dive in at FlankDive x speed.
        public const float FlankOut = 300f, FlankTurn = 4.5f, FlankDiveTurn = 7f, FlankDive = 1.15f, FlankArrive = 70f, FlankMaxOut = 3f;  // turns in after FlankMaxOut s whatever
        // Honeycomb: eggs, sealing cells, nectar spray.
        const int EggCount = 4, DronesPerEgg = 2;
        public const float EggFlight = 0.6f;
        const float EggHatch = 6f;
        public const float HiveCell = 70f;  // the hex cells' size (centre to corner)
        public const float CellWarn = 0.9f, CellLife = 1.4f;
        public const float CellEvery = 1.5f;
        const float CellDamage = 18f, CellShare = 0.26f;
        const float SprayEvery = 0.1f, SpraySpeed = 230f, SpraySweep = 1.1f;
        public const float HoneyRadius = 40f, HoneySlow = 0.55f;
        const float HoneyLife = 3f;
        // Frenzy: the swarm cloud, the royal dive, the bomber barrage.
        public const int BeeCount = 36;
        public const float BeeRadius = 5f;
        const float CloudSpeed = 170f, CloudHomeSpeed = 320f, CloudTime = 6f, BeeDamage = 8f;
        public const float DiveRadius = 110f;
        public const float DiveLand = 1.3f;
        public const float DiveTime = 2f;
        const float DiveTrack = 0.5f, DiveDamage = 25f;
        public const int Dives = 3;
        // Her guns: seconds between volleys, and before a turn's first (Swarm's bombers, fan and rings; Frenzy's barrage; the last stand's spiral and bombers).
        const float QueenShotsAt = 0.6f, BombersEvery = 0.9f, QueenFanEvery = 0.9f, QueenRingEvery = 1.6f, BarrageEvery = 0.9f, SwirlEvery = 0.09f, SwirlTurn = 0.21f, LastBombsEvery = 2f, LastStandFly = 300f;

        static readonly QueenTurn[][] QueenTurns =
        {
            new[] { QueenTurn.Drones, QueenTurn.Rest, QueenTurn.Bombers, QueenTurn.Rest, QueenTurn.Fan, QueenTurn.Rest, QueenTurn.Rings, QueenTurn.Rest },
            new[] { QueenTurn.Eggs, QueenTurn.Rest, QueenTurn.Cells, QueenTurn.Rest, QueenTurn.Spray, QueenTurn.Rest },
            new[] { QueenTurn.Cloud, QueenTurn.Rest, QueenTurn.Dive, QueenTurn.Rest, QueenTurn.Barrage, QueenTurn.Rest },
            new[] { QueenTurn.LastStand },
        };
        static readonly float[][] QueenTimes =
        {
            new[] { 10f, 1f, 4.5f, 1f, 5f, 1f, 5f, 1f },          // drones end early once they're all dead
            new[] { EggFlight + EggHatch, 1f, 6f, 1f, 5f, 2f },   // eggs hatch as their turn ends
            new[] { CloudTime, 1f, Dives * DiveTime, 1f, 4.5f, 1f },  // the cloud's turn waits for it to fly home
            new[] { 999f },
        };

        /// The Honeycomb's floor in the hub: flat-topped hex cells covering its box (the same on every game).
        public static readonly V2[] HubHiveCells = MakeHiveCells(V2.Zero, new V2(Width, Height));
        V2[] hiveCells = HubHiveCells;
        V2 hiveLo = V2.Zero, hiveHi = new V2(Width, Height);

        /// The Honeycomb's floor now: hex cells covering the boss's box (BossLo..BossHi: a stretched arena's, else the hub's), on the
        /// hub's grid; every machine knows the box, so a cell's index (QueenCell.Index, sent) means the same cell everywhere.
        public V2[] HiveCells
        {
            get
            {
                V2 lo = BossLo, hi = BossHi;
                if (lo.X != hiveLo.X || lo.Y != hiveLo.Y || hi.X != hiveHi.X || hi.Y != hiveHi.Y)
                {
                    hiveCells = lo.X == 0f && lo.Y == 0f && hi.X == Width && hi.Y == Height ? HubHiveCells : MakeHiveCells(lo, hi);
                    hiveLo = lo;
                    hiveHi = hi;
                }
                return hiveCells;
            }
        }

        /// The hex cells (centres) on the hub's grid inside the box lo..hi, column by column.
        static V2[] MakeHiveCells(V2 lo, V2 hi)
        {
            var list = new List<V2>();
            float h = HiveCell * (float)Math.Sqrt(3.0);
            for (int col = (int)Math.Ceiling(lo.X / (HiveCell * 1.5f)); col * HiveCell * 1.5f <= hi.X; col++)
                for (int row = (int)Math.Floor(lo.Y / h) - 1; row * h <= hi.Y + h / 2f; row++)
                {
                    var c = new V2(col * HiveCell * 1.5f, row * h + ((col & 1) == 1 ? h / 2f : 0f));
                    if (c.X >= lo.X && c.Y >= lo.Y && c.Y <= hi.Y)
                        list.Add(c);
                }
            return list.ToArray();
        }

        /// Is `p` inside the hex cell centred on `c`?
        public static bool InHexCell(V2 c, V2 p, float r = HiveCell)
        {
            float dx = Math.Abs(p.X - c.X), dy = Math.Abs(p.Y - c.Y), h = r * (float)Math.Sqrt(3.0) / 2f;
            return dy <= h && dx * h + dy * r / 2f <= r * h;
        }

        int HiveCellAt(V2 p)
        {
            var cells = HiveCells;
            int best = 0;
            float bd = float.MaxValue;
            for (int i = 0; i < cells.Length; i++)
            {
                float d = cells[i].DistanceSq(p);
                if (d < bd)
                {
                    bd = d;
                    best = i;
                }
            }
            return best;
        }

        QueenState QueenOf(Enemy e) => e.Queen ?? (e.Queen = new QueenState { Turn = QueenTurn.Rest, Step = -1 });  // QueenSpecial starts her first turn

        /// The Hive Queen in play, if any.
        public Enemy TheQueen()
        {
            foreach (var e in Enemies.Values)
                if (e.Type == EnemyType.HiveQueen)
                    return e;
            return null;
        }

        /// How high she is in a dive: 0 on the ground, 1 at the top.
        public static float QueenAir(QueenState q)
        {
            if (q == null || q.Turn != QueenTurn.Dive || q.Dives >= Dives)
                return 0f;
            float t = q.DiveT;
            return t < 0.3f ? t / 0.3f : t < 1.1f ? 1f : Math.Max(0f, 1f - (t - 1.1f) / 0.2f);
        }

        /// How full her egg sac is, 0..1 (the Brood Mother's look): it swells through the breather before her Eggs turn
        /// (or the phase change into the Honeycomb, whose first turn is Eggs), then squeezes empty as she lays them.
        public static float QueenSwell(QueenState q)
        {
            if (q == null)
                return 0f;
            if (q.TransT > 0f)
                return q.TransTo == QueenStage.Honeycomb ? Math.Max(0f, 1f - q.TransT / QueenTransTime) : 0f;
            if (q.Turn == QueenTurn.Eggs)
                return Math.Max(0f, 1f - q.TurnT / EggFlight);
            var turns = QueenTurns[(int)q.Stage];
            if (q.Turn != QueenTurn.Rest || q.Step < 0 || turns[(q.Step + 1) % turns.Length] != QueenTurn.Eggs)
                return 0f;
            float len = QueenTimes[(int)q.Stage][q.Step % turns.Length];
            return Math.Min(1f, q.TurnT / Math.Max(0.1f, len));
        }

        bool QueenImmune(Enemy e) => e.Type == EnemyType.HiveQueen && e.Queen != null && (e.Queen.TransT > 0f || QueenAir(e.Queen) > 0.5f);

        /// In the air in a dive: she doesn't touch anyone.
        public static bool QueenAirborne(Enemy e) => e.Type == EnemyType.HiveQueen && QueenAir(e.Queen) > 0.2f;

        /// A bee of the swarm cloud: where it is, from the cloud's centre and the turn's clock (the same on every game).
        public static V2 BeePos(int i, V2 center, float t, bool home)
        {
            float a = Hash01(i) * MathX.Tau, r = 12f + 58f * Hash01(i + 100), w = (1.5f + 2f * Hash01(i + 200)) * (i % 2 == 0 ? 1f : -1f);
            float k = home ? 0.5f : 1f, ang = a + w * t;
            return center + new V2((float)Math.Cos(ang) * r, (float)Math.Sin(ang * 1.3f) * r * 0.8f) * k;
        }

        static float Hash01(int n)
        {
            double s = Math.Sin(n * 12.9898 + 78.233) * 43758.5453;
            return (float)(s - Math.Floor(s));
        }

        /// Standing in a honey puddle, a Spitter's acid or a Bloater's spores slows you (your own game moves you); the
        /// strongest one counts.
        float HoneySlowAt(V2 pos)
        {
            float slow = 1f;
            foreach (var pt in Patches.Values)
            {
                if (!pt.Active || pt.Pos.FartherOrAt(pos, pt.Radius))
                    continue;
                if (pt.Kind == PatchKind.Honey)
                    slow = Math.Min(slow, HoneySlow);
                else if (pt.Kind == PatchKind.Acid)
                    slow = Math.Min(slow, Zombies.AcidSlow);  // Zombies.cs
                else if (pt.Kind == PatchKind.Spores)
                    slow = Math.Min(slow, Zombies.SporeSlow);
                else if (pt.Kind == PatchKind.Slick)
                    slow = Math.Min(slow, SlickSlow);  // a Turnkey's mop slick (Turnkey.cs)
            }
            return Math.Min(slow, TrapSlowAt(pos));  // a room's slow field (RoomTraps.cs)
        }

        // --- Moving ---------------------------------------------------------------------------------

        /// Where she flies. She holds still for the sealing cells and the nectar spray (a stream fired on the
        /// move smears), and the dive moves her itself.
        V2 QueenMove(Enemy e, V2 tpos, ref float speed)
        {
            var q = QueenOf(e);
            if (q.TransT > 0f || q.Turn == QueenTurn.LastStand)
            {
                V2 to = q.TransT > 0f ? new V2(Width / 2f, q.TransTo >= QueenStage.Frenzy ? 400f : 150f) : ArenaMid;
                speed = q.TransT > 0f ? 380f : LastStandFly;
                return e.Pos.FartherThan(to, 6f) ? (to - e.Pos).Normalized() : V2.Zero;
            }
            if (q.Turn == QueenTurn.Cells || q.Turn == QueenTurn.Spray || q.Turn == QueenTurn.Dive)
                return V2.Zero;
            V2 goal;
            if (q.Stage == QueenStage.Swarm)  // sways along the top of the arena
                goal = new V2(Width / 2f + (float)Math.Sin(e.T * 0.5f) * Width * 0.3f, 150f + (float)Math.Sin(e.T * 0.8f) * 40f);
            else if (q.Stage == QueenStage.Honeycomb)  // a narrower sway near the top middle
                goal = new V2(Width / 2f + (float)Math.Sin(e.T * 0.5f) * Width * 0.18f, 150f + (float)Math.Sin(e.T * 0.8f) * 30f);
            else  // Frenzy: down in the arena, drifting toward her target
                goal = new V2(Width / 2f + (tpos.X - Width / 2f) * 0.4f, 360f + (float)Math.Sin(e.T * 0.7f) * 60f);
            return (goal - e.Pos) / 60f;
        }

        /// Her drones fly back into her when their turn runs out.
        bool DroneGoingHome(Enemy e)
        {
            if (e.Type != EnemyType.Shard)
                return false;
            var queen = TheQueen();
            return queen != null && queen.Queen != null && queen.Queen.Homing.Contains(e.Id);
        }

        V2 DroneHomeMove(Enemy e, ref float speed)
        {
            var queen = TheQueen();
            speed = 260f;
            return queen == null ? V2.Zero : (queen.Pos - e.Pos).Normalized();
        }

        // --- The fight (host) -----------------------------------------------------------------------

        void QueenSpecial(Enemy e, V2 tpos, float dt)
        {
            var q = QueenOf(e);
            if (q.Step < 0)
                NextQueenTurn(e, q);  // her first turn: the drones
            float frac = e.MaxHp > 0f ? e.Hp / e.MaxHp : 1f;
            TrackPlayerSpeeds(q, dt);
            TickQueenCells(q, dt);
            TickHomingDrones(e, q);

            if (q.TransT > 0f)
            {
                q.TransT -= dt;
                if (q.TransT <= 0f)
                {
                    q.TransT = 0f;
                    EnterQueenStage(e, q.TransTo);
                    StageStartBurst(e, q.Stage == QueenStage.Frenzy ? new Rgba(1f, 0.38f, 0.22f) : new Rgba(1f, 0.67f, 0.15f));
                }
                e.Phase = 0;
                return;
            }
            BossStage to;  // her stage table (BossStages.cs)
            if (NextStage(e.Type, (byte)q.Stage, frac, out to) && (to.Stage != (byte)QueenStage.LastStand || q.Turn != QueenTurn.Dive))
            {
                if (to.How == StageEntry.Instant)
                    EnterQueenStage(e, (QueenStage)to.Stage);  // straight away (the Last Stand: a dive finishes first)
                else
                {
                    StartQueenTransition(e, (QueenStage)to.Stage);
                    return;
                }
            }

            q.TurnT += dt;
            switch (q.Turn)
            {
                case QueenTurn.Drones:
                    q.Royal.RemoveWhere(id => !Enemies.ContainsKey(id));
                    if (q.TurnT > 1f && q.Royal.Count == 0)
                        q.TurnT = q.TurnLen;  // all dead: move on
                    break;
                case QueenTurn.Cells:
                    q.WaveT -= dt;
                    if (q.WaveT <= 0f && q.Wave < 4)
                    {
                        q.WaveT = CellEvery;
                        q.Wave++;
                        MarkHiveCells(q);
                    }
                    break;
                case QueenTurn.Spray:
                    if (q.TurnT >= 0.5f && q.TurnT - dt < 0.5f)
                        BroadcastSound(Sfx.BossSplat);  // the honey starts flowing
                    // One stream sweeping 140 degrees back and forth below her.
                    q.Aux += q.SprayDir * SpraySweep * dt;
                    if (q.Aux > 1f || q.Aux < 0f)
                    {
                        q.SprayDir = -q.SprayDir;
                        q.Aux = MathX.Clamp01(q.Aux);
                    }
                    break;
                case QueenTurn.Cloud:
                    TickCloud(e, q, dt);
                    break;
                case QueenTurn.Dive:
                    TickDive(e, q, dt);
                    break;
                case QueenTurn.LastStand:
                    q.BombT -= dt;
                    break;
            }
            e.Phase = (byte)(q.Turn == QueenTurn.Drones && q.Royal.Count > 0 ? 1 : 0);  // shielded while her drones live

            bool over = q.TurnT >= q.TurnLen;
            if (q.Turn == QueenTurn.Cloud)
                over = !q.CloudOn;
            if (q.Turn == QueenTurn.Dive)
                over = q.Dives >= Dives;
            if (q.Stage != QueenStage.LastStand && over)
                NextQueenTurn(e, q);
        }

        void EnterQueenStage(Enemy e, QueenStage stage)
        {
            var q = QueenOf(e);
            q.Stage = stage;
            q.Step = -1;
            if (stage == QueenStage.LastStand)
            {
                q.CloudOn = false;
                BroadcastSound(Sfx.BossGong);  // her last stand
            }
            NextQueenTurn(e, q);
            DoLog("the Hive Queen: " + stage);
        }

        void StartQueenTransition(Enemy e, QueenStage to)
        {
            var q = QueenOf(e);
            q.TransT = QueenTransTime;
            q.TransTo = to;
            q.Cells.Clear();
            q.CloudOn = false;
            q.Royal.Clear();
            q.Homing.Clear();
            ClearQueenAdds(e);
            HostClearEnemyBullets();  // (and the honey)
            BroadcastFx(FxKind.Ring, e.Pos, to == QueenStage.Frenzy ? new Rgba(1f, 0.4f, 0.25f) : new Rgba(1f, 0.7f, 0.2f), 900f, 0.8f, Sfx.BossChime);
            DoLog("the Hive Queen: changing to " + to);
        }

        /// Her drones, eggs and bombers go when the phase changes (or she dies).
        void ClearQueenAdds(Enemy queen)
        {
            var ids = new List<int>();
            foreach (var o in Enemies.Values)
                if (o.Type == EnemyType.HiveEgg || o.Type == EnemyType.HiveBomber || (o.Type == EnemyType.Shard && o.ParentId == queen.Id))
                    ids.Add(o.Id);
            foreach (int id in ids)
                Enemies.Remove(id);
        }

        void NextQueenTurn(Enemy e, QueenState q)
        {
            if (q.Turn == QueenTurn.Drones)
            {
                // Whatever's left of her shield flies back into her.
                foreach (int id in q.Royal)
                    if (Enemies.ContainsKey(id))
                        q.Homing.Add(id);
                q.Royal.Clear();
            }
            if (q.Turn == QueenTurn.Eggs)
                HatchEggs(e);
            q.NextTurn(this, QueenTurns, QueenTimes);
            q.Wave = 0;
            q.WaveT = 0f;
            q.Dives = 0;
            q.DiveT = 0f;
            e.FireT = QueenShotsAt;  // a beat before each turn starts firing
            switch (q.Turn)
            {
                case QueenTurn.Drones:
                {
                    int swarm = 0;
                    foreach (var o in Enemies.Values)
                        if (o.ParentId == e.Id && o.Type == EnemyType.Shard)
                            swarm++;
                    int n = Math.Max(0, Math.Min(QueenSwarmCap + BossRulesNow.ExtraAdds - swarm, BossAdds(3 + AlivePlayers())));  // (the tier's summons: BossRules.cs)
                    for (int i = 0; i < n; i++)
                        q.Royal.Add(SpawnDrone(e, e.Pos + V2.FromAngle(e.T + MathX.Tau * i / n) * 70f).Id);
                    BroadcastFx(FxKind.Ring, e.Pos, e.Def.Color, 90f, 0.5f, Sfx.BossBuzz);
                    break;
                }
                case QueenTurn.Eggs:
                    LayEggs(e);
                    break;
                case QueenTurn.Spray:
                    q.Aux = 0f;
                    q.SprayDir = 1f;
                    break;
                case QueenTurn.Cloud:
                    q.CloudOn = true;
                    q.CloudHome = false;
                    q.Cloud = q.CloudDisp = e.Pos + new V2(0f, 60f);
                    BroadcastSound(Sfx.BossBuzz);  // the swarm let loose
                    break;
                case QueenTurn.Dive:
                    StartDive(e, q);
                    break;
                case QueenTurn.LastStand:
                    q.BombT = 1f;
                    break;
            }
        }

        Enemy SpawnDrone(Enemy queen, V2 at)
        {
            var drone = SpawnEnemyAt(EnemyType.Shard, ClampToArena(at, 20f), 0.5f, queen.Id);
            drone.MaxHp *= QueenSwarmHp;
            drone.Hp = drone.MaxHp;
            return drone;
        }

        /// Her guns, per turn (EnemyFire calls this when its timer runs out).
        void QueenFire(Enemy e, V2 tpos)
        {
            var q = QueenOf(e);
            float aim = (tpos - e.Pos).Angle;
            if (q.TransT > 0f)
            {
                e.FireT = 0.2f;
                return;
            }
            switch (q.Turn)
            {
                case QueenTurn.Bombers:  // one explosive drone per player, swooping round to come at them from the side
                    e.FireT = BombersEvery;
                    BroadcastSound(Sfx.BossBuzz);
                    q.FlankSide = -q.FlankSide;
                    foreach (var p in Players.Values)
                        if (!p.Downed)
                            LaunchFlanker(e, p, q.FlankSide);
                    break;
                case QueenTurn.Fan:  // aimed fan, with gaps wide enough to slip through even up close
                    e.FireT = QueenFanEvery;
                    for (int i = 0; i < 5; i++)
                        WarnedShot(e, aim + (i - 2) * 0.22f, 200f, Defs.PierceShot);
                    break;
                case QueenTurn.Rings:
                    e.FireT = QueenRingEvery;
                    e.Ang += 0.15f;
                    EnemyRing(e, 20, e.Ang, 100f, Defs.BigShot);
                    break;
                case QueenTurn.Spray:  // honey globs; every third leaves a sticky puddle where it lands
                {
                    e.FireT = SprayEvery;
                    if (q.TurnT < 0.5f)
                        break;
                    float a = (20f + 140f * q.Aux) * MathX.Pi / 180f, land = Rand(250f, 600f);
                    V2 dir = V2.FromAngle(a), from = e.Pos + dir * e.Radius;
                    float life = land / SpraySpeed;
                    SpawnBullet(Defs.HoneyShot, from, dir * SpraySpeed, 0f, life, Defs.BulletDamage(Defs.HoneyShot), 0, true).Source = e.Type;
                    if (++q.Globs % 3 == 0)
                    {
                        V2 at = from + dir * land;
                        if (at.X > BossLo.X && at.X < BossHi.X && at.Y > BossLo.Y && at.Y < BossHi.Y)
                            SpawnPatchAt(PatchKind.Honey, at, life, life + HoneyLife, HoneyRadius, HoneyRadius);
                    }
                    break;
                }
                case QueenTurn.Barrage:  // two per player: where you are, and where you're heading
                    e.FireT = BarrageEvery;
                    BroadcastSound(Sfx.BossBuzz);
                    foreach (var p in Players.Values)
                    {
                        if (p.Downed)
                            continue;
                        V2 vel;
                        q.Vel.TryGetValue(p.Id, out vel);
                        LaunchBomber(e, p.Pos);
                        LaunchBomber(e, ClampToArena(p.Pos + vel * 0.84f, 30f));
                    }
                    break;
                case QueenTurn.LastStand:  // in the middle: a three-armed spiral, and a bomber at everyone every 2 s
                    e.FireT = SwirlEvery;
                    if (e.Pos.FartherThan(ArenaMid, 8f))
                        break;
                    e.Ang += SwirlTurn;
                    EnemyRing(e, 3, e.Ang, 150f, Defs.SmallShot);
                    if (q.BombT <= 0f)
                    {
                        q.BombT = LastBombsEvery;
                        BroadcastSound(Sfx.BossBuzz);
                        foreach (var p in Players.Values)
                            if (!p.Downed)
                                LaunchBomber(e, p.Pos);
                    }
                    break;
                default:  // drones, eggs, cells, the cloud, the dive and breathers: no guns
                    e.FireT = 0.1f;
                    break;
            }
        }

        /// The turn before (-1) or after (+1) this one in its phase's round.
        public static QueenTurn QueenTurnBeside(QueenState q, int by) => q.Beside(QueenTurns, by);

        /// Every host tick: when her next volley leaves, whatever her fire rate (`pace`: seconds of FireT a second), in the breather before a turn
        /// too, for her moves (QueenMoves.cs); her last stand's volleys are its bombers.
        void QueenBeat(Enemy e, float pace)
        {
            var q = e.Queen;
            if (q == null || pace <= 0f)
                return;
            bool rest = q.Turn == QueenTurn.Rest;
            var turn = q.TransT > 0f || q.Step < 0 ? QueenTurn.Rest : rest ? QueenTurnBeside(q, 1) : q.Turn;
            float every = turn == QueenTurn.Bombers ? BombersEvery : turn == QueenTurn.Fan ? QueenFanEvery : turn == QueenTurn.Rings ? QueenRingEvery : turn == QueenTurn.Barrage ? BarrageEvery : 0f;
            float left = (rest ? QueenShotsAt : Math.Max(0f, e.FireT)) / pace;
            q.ShotEvery = every / pace;
            if (turn == QueenTurn.Fan)
            {
                float warned = rest ? -1f : WarnedLeft(e);
                left = warned >= 0f ? warned : left + RedWarnTime;
            }
            else if (turn == QueenTurn.Bombers)
            {
                float side = -q.FlankSide;
                var p = PlayerOrNull(e.TargetId);
                if (p != null)
                    FlankPoint(e, p, ref side);
                q.FlingSide = side < 0f ? -1 : 1;
            }
            else if (turn == QueenTurn.LastStand)  // they go with the spiral's first shots once their own time is up and she's in the middle
            {
                q.ShotEvery = every = LastBombsEvery;
                q.Aux = e.Ang + SwirlTurn * Math.Min(1f, Math.Max(0f, 1f - e.FireT / SwirlEvery));
                float bombs = Math.Max(q.BombT, (e.Pos.DistanceTo(ArenaMid) - 8f) / LastStandFly), step = SwirlEvery / pace;
                left += Math.Max(0f, (float)Math.Ceiling((bombs - left) / step)) * step;
            }
            q.ShotIn = every <= 0f ? 0f : left + (rest ? Math.Max(0f, q.TurnLen - q.TurnT) : 0f);
        }

        void TrackPlayerSpeeds(QueenState q, float dt)
        {
            if (dt <= 0f)
                return;
            foreach (var p in Players.Values)
            {
                V2 last, vel;
                if (q.LastPos.TryGetValue(p.Id, out last))
                {
                    q.Vel.TryGetValue(p.Id, out vel);
                    V2 now = (p.Pos - last) / dt;
                    if (now.Length > 600f)
                        now = V2.Zero;  // a teleport or wrap, not running
                    q.Vel[p.Id] = V2.Lerp(vel, now, Math.Min(1f, dt * 6f));
                }
                q.LastPos[p.Id] = p.Pos;
            }
        }

        /// Drones that make it back into her heal her.
        readonly List<int> dronesHome = new List<int>();  // (scratch)

        void TickHomingDrones(Enemy e, QueenState q)
        {
            if (q.Homing.Count == 0)
                return;
            var done = dronesHome;
            done.Clear();
            foreach (int id in q.Homing)
            {
                Enemy d;
                if (!Enemies.TryGetValue(id, out d))
                {
                    done.Add(id);
                    continue;
                }
                // Touching her, give or take: enemies are kept from overlapping, which can hold a drone right at her edge.
                if (d.Pos.CloserThan(e.Pos, e.Radius + d.Radius + 6f))
                {
                    e.Hp = Math.Min(e.MaxHp, e.Hp + e.MaxHp * DroneHeal);
                    BroadcastFx(FxKind.Ring, e.Pos, new Rgba(0.55f, 1f, 0.55f), e.Radius + 30f, 0.5f, Sfx.Pick);
                    Enemies.Remove(id);
                    done.Add(id);
                }
            }
            foreach (int id in done)
                q.Homing.Remove(id);
        }

        // --- Honeycomb: eggs and sealing cells ------------------------------------------------------

        void LayEggs(Enemy e)
        {
            var spots = new List<V2>();
            int eggs = BossAdds(EggCount);  // (the tier's summons: BossRules.cs)
            for (int k = 0; k < 60 && spots.Count < eggs; k++)
            {
                var s = new V2(Rand(BossLo.X + 180f, BossHi.X - 180f), Rand(BossLo.Y + 300f, BossHi.Y - 120f));
                bool clear = true;
                foreach (var o in spots)
                    clear &= o.FartherThan(s, 330f);
                if (clear)
                    spots.Add(s);
            }
            foreach (var s in spots)
            {
                SpawnEnemyAt(EnemyType.HiveEgg, s, EggFlight, e.Id);
                BroadcastFx(FxKind.Target, s, Defs.Get(EnemyType.HiveEgg).Color, 24f, EggFlight, Sfx.Throw);
            }
        }

        /// The eggs nobody broke hatch into drones as their turn ends.
        void HatchEggs(Enemy queen)
        {
            var eggs = new List<Enemy>();
            foreach (var o in Enemies.Values)
                if (o.Type == EnemyType.HiveEgg)
                    eggs.Add(o);
            foreach (var egg in eggs)
            {
                Enemies.Remove(egg.Id);
                for (int i = 0; i < DronesPerEgg; i++)
                    SpawnDrone(queen, egg.Pos + V2.FromAngle(MathX.Tau * i / DronesPerEgg) * 16f);
                BroadcastFx(FxKind.Ring, egg.Pos, new Rgba(0.8f, 1f, 0.55f), 50f, 0.5f, Sfx.BossSplat);
            }
        }

        /// Swarm's bomber: it heads out to one side (Phase 1) for a flank point beside its target, then (Phase 2) locks
        /// onto where they stand and dives in from the side, so shooting at the Queen doesn't catch it on the way.
        void LaunchFlanker(Enemy queen, Player p, float side)
        {
            V2 flank = FlankPoint(queen, p, ref side), u = (p.Pos - queen.Pos).Normalized();
            float heading = (u.IsZero ? new V2(0f, 1f) : u).Angle + side * 1.2f;  // out to that side first
            var b = SpawnEnemyAt(EnemyType.HiveBomber, queen.Pos + V2.FromAngle(heading) * (queen.Radius + 8f), 0.15f, queen.Id);
            b.Phase = 1;
            b.Waypoint = flank;
            b.Facing = heading;
            b.TargetId = p.Id;
            b.RetargetT = 99f;  // it keeps to the player it was sent at (unless they go down)
        }

        static readonly float[] FlankTries = { 90f, 75f, 105f, 60f, 120f };

        /// The flank point: FlankOut from the player, square to their side of the Queen (90 degrees round from her); near an edge it tries 75, 105, 60
        /// and 120 degrees, then the other side (`side` turns over), before settling for the nearest that fits.
        V2 FlankPoint(Enemy queen, Player p, ref float side)
        {
            V2 u = (p.Pos - queen.Pos).Normalized();
            if (u.IsZero)
                u = new V2(0f, 1f);
            for (int k = 1; k >= -1; k -= 2)
                foreach (float deg in FlankTries)
                {
                    V2 at = p.Pos + (-u).Rotated(k * side * deg * MathX.Pi / 180f) * FlankOut;
                    if (ClampToArena(at, 40f).DistanceTo(at) < 1f)
                    {
                        side *= k;
                        return at;
                    }
                }
            return ClampToArena(p.Pos + u.Orthogonal() * (side * FlankOut), 40f);
        }

        /// A flanking bomber's flight (EnemyAI's movement): it steers at a limited turn rate, so it swoops round.
        V2 FlankerMove(Enemy b, float dt)
        {
            V2 to = b.Waypoint - b.Pos;
            float want = to.Angle, turn = (b.Phase == 1 ? FlankTurn : FlankDiveTurn) * dt;
            float diff = MathX.WrapPi(want - b.Facing);
            b.Facing = to.Length < 40f ? want : b.Facing + Math.Max(-turn, Math.Min(turn, diff));
            return V2.FromAngle(b.Facing);
        }

        /// A flanker at its flank point turns in: it locks onto where its target stands now.
        void FlankerTurnIn(Enemy b)
        {
            Player p;
            if (!Players.TryGetValue(b.TargetId, out p) || p.Downed)
            {
                p = null;
                foreach (var o in Players.Values)
                    if (!o.Downed && (p == null || o.Pos.CloserThan(b.Pos, p.Pos.DistanceTo(b.Pos))))
                        p = o;
            }
            b.Phase = 2;
            b.Waypoint = p != null ? p.Pos : b.Pos + V2.FromAngle(b.Facing) * 200f;
            float flight = Math.Max(0.2f, b.Waypoint.DistanceTo(b.Pos) / (b.Def.Speed * FlankDive));
            BroadcastFx(FxKind.Target, b.Waypoint, b.Def.Color, BomberBlast, flight, Sfx.BossBuzz);
        }

        /// About a quarter of the cells start glowing; your own cell often does, and one cell next to each player is
        /// always left safe, so there's somewhere to step.
        void MarkHiveCells(QueenState q)
        {
            var HiveCells = this.HiveCells;  // (the arena's, once)
            float top = BossLo.Y + 40f;
            var keep = new HashSet<int>();
            var mine = new HashSet<int>();
            foreach (var p in Players.Values)
            {
                if (p.Downed)
                    continue;
                int c = HiveCellAt(p.Pos);
                mine.Add(c);
                var near = new List<int>();
                for (int i = 0; i < HiveCells.Length; i++)
                    if (i != c && HiveCells[i].CloserThan(HiveCells[c], HiveCell * 1.9f))
                        near.Add(i);
                if (near.Count > 0)
                    keep.Add(near[rng.Next(near.Count)]);
            }
            for (int i = 0; i < HiveCells.Length; i++)
            {
                if (keep.Contains(i) || HiveCells[i].Y < top)
                    continue;
                if (rng.NextDouble() < CellShare || (mine.Contains(i) && rng.NextDouble() < 0.7))
                    q.Cells.Add(new QueenCell { Index = (ushort)i });
            }
            BroadcastSound(Sfx.BossLaserWarn);  // the cells start glowing
        }

        /// Every game moves the cells' clocks; the host seals them and hurts whoever is inside.
        void TickQueenCells(QueenState q, float dt)
        {
            bool sealedAny = false;
            foreach (var c in q.Cells)
            {
                c.T += dt;
                if (!IsHost || c.Hit || c.T < CellWarn)
                    continue;
                c.Hit = true;
                sealedAny = true;
                foreach (var p in Players.Values)
                    if (Hittable(p) && InHexCell(HiveCells[c.Index], p.Pos, HiveCell - 4f))
                        Damage(p, CellDamage, "Hive Queen (cells)");
            }
            if (sealedAny)
                BroadcastSound(Sfx.BossCage);  // a wave of cells seals (host only: clients' cells are already Hit)
            q.Cells.RemoveAll(c => c.T >= CellLife);
        }

        // --- Frenzy: the swarm cloud and the royal dive ---------------------------------------------

        void TickCloud(Enemy e, QueenState q, float dt)
        {
            if (!q.CloudOn)
                return;
            if (q.TurnT >= CloudTime)
                q.CloudHome = true;
            V2 goal = e.Pos;
            if (!q.CloudHome)
            {
                Player nearest = NearestPlayer(q.Cloud);
                if (nearest == null)
                    q.CloudHome = true;
                else
                    goal = nearest.Pos;
            }
            q.Cloud += (goal - q.Cloud).LimitLength((q.CloudHome ? CloudHomeSpeed : CloudSpeed) * dt);
            if (q.CloudHome)
            {
                if (q.Cloud.CloserThan(e.Pos, 30f))
                    q.CloudOn = false;
                return;
            }
            for (int i = 0; i < BeeCount; i++)
            {
                V2 b = BeePos(i, q.Cloud, q.TurnT, false);
                foreach (var p in Players.Values)
                    if (Hittable(p) && p.Pos.CloserThan(b, BeeRadius + p.Def.HitR))
                        Damage(p, BeeDamage, "Hive Queen (swarm)");
            }
        }

        void StartDive(Enemy e, QueenState q)
        {
            q.DiveT = 0f;
            q.Landed = false;
            q.DiveFrom = e.Pos;
            var t = PlayerOrNull(e.TargetId);
            q.Shadow = t != null && !t.Downed ? t.Pos : e.Pos;
            BroadcastSound(Sfx.BossWhoosh);  // up she goes
        }

        /// Her shadow follows her target for a moment, then stays put; she flies up, comes down on it, hurts whoever
        /// is under it and throws out a ring of orbs. Three times.
        void TickDive(Enemy e, QueenState q, float dt)
        {
            if (q.Dives >= Dives)
                return;
            q.DiveT += dt;
            var t = PlayerOrNull(e.TargetId);
            if (q.DiveT < DiveTrack && t != null && !t.Downed)
                q.Shadow = ClampToArena(q.Shadow + (t.Pos - q.Shadow) * Math.Min(1f, dt * 8f), e.Radius);
            if (q.DiveT >= 0.3f && q.DiveT < DiveLand)
                e.Pos = V2.Lerp(q.DiveFrom, q.Shadow, MathX.Clamp01((q.DiveT - 0.3f) / 0.9f));
            if (q.DiveT >= DiveLand && !q.Landed)
            {
                q.Landed = true;
                e.Pos = q.Shadow;
                foreach (var p in Players.Values)
                    if (Hittable(p) && p.Pos.CloserThan(e.Pos, DiveRadius + p.Def.HitR))
                        Damage(p, DiveDamage, "Hive Queen (dive)");
                e.Ang += 0.17f;
                EnemyRing(e, 18, e.Ang, 110f, Defs.BigShot);
                BroadcastFx(FxKind.Ring, e.Pos, new Rgba(1f, 0.45f, 0.25f), DiveRadius + 60f, 0.45f, Sfx.BossSlam);
            }
            if (q.DiveT >= DiveTime)
            {
                q.Dives++;
                if (q.Dives < Dives)
                    StartDive(e, q);
            }
        }

        // --- Replication ----------------------------------------------------------------------------

        void SyncQueen(NetSync s, Enemy e)
        {
            bool has = e.Queen != null;
            s.Bool(ref has);
            if (!has)
                return;
            var q = e.Queen ?? (e.Queen = new QueenState());
            int stage = (int)q.Stage, turn = (int)q.Turn, transTo = (int)q.TransTo, dives = q.Dives;
            bool wasOn = q.CloudOn;
            s.Byte(ref stage);
            s.Byte(ref turn);
            s.Float(ref q.TurnT);
            s.Float(ref q.TransT);
            s.Byte(ref transTo);
            s.Float(ref q.Aux);
            s.Bool(ref q.CloudOn);
            s.Bool(ref q.CloudHome);
            s.Vec(ref q.Cloud);
            s.Vec(ref q.Shadow);
            s.Float(ref q.DiveT);
            s.Byte(ref dives);
            q.SyncBeat(s);  // (BossFight.cs; and for the Brood Mother's swell before her eggs: QueenSwell)
            s.SByte(ref q.FlingSide);
            if (s.Reading)
            {
                q.Stage = (QueenStage)stage;
                q.Turn = (QueenTurn)turn;
                q.TransTo = (QueenStage)transTo;
                q.Dives = dives;
                if (q.CloudOn && !wasOn)
                    q.CloudDisp = q.Cloud;  // just let loose: don't slide in from where it was
            }
            int n = q.Cells.Count;
            s.Short(ref n);
            if (s.Reading)
            {
                q.Cells.Clear();
                for (int i = 0; i < n; i++)
                    q.Cells.Add(new QueenCell { Hit = true });
            }
            foreach (var c in q.Cells)
            {
                int idx = c.Index;
                s.Short(ref idx);
                s.Float(ref c.T);
                c.Index = (ushort)Math.Max(0, Math.Min(HiveCells.Length - 1, idx));
            }
        }

        /// Every game, each frame: smooth the swarm cloud and (on clients) run the clocks between snapshots.
        void UpdateQueenView(float dt)
        {
            var e = TheQueen();
            if (e == null || e.Queen == null)
                return;
            var q = e.Queen;
            if (!IsHost)
            {
                q.TurnT += dt;
                if (q.Turn == QueenTurn.Dive && q.Dives < Dives)
                    q.DiveT += dt;
                TickQueenCells(q, dt);
                q.CountDown(dt);
                if (q.Turn == QueenTurn.LastStand)
                    q.Aux += SwirlTurn / SwirlEvery * dt;
            }
            q.CloudDisp = V2.Lerp(q.CloudDisp, q.Cloud, 1f - (float)Math.Exp(-14.0 * dt));
        }
    }
}
