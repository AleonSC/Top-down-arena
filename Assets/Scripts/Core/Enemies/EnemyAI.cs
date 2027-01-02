using System;
using System.Collections.Generic;

namespace Arena
{
    /// Enemy waves, spawning, movement, attack patterns and boss mechanics (host only).
    public partial class Game
    {
        // A different boss every 5 waves up to the final one at 50; endless mode then cycles through them.
        internal static readonly EnemyType[] BossCycle =  // the Campaign's order (BossSchedule.cs)
        {
            EnemyType.Warden, EnemyType.HiveQueen, EnemyType.ReaperOfDusk, EnemyType.Singularity, EnemyType.Colossus,
            EnemyType.Duelist, EnemyType.Lich, EnemyType.StormHerald, EnemyType.Devourer, EnemyType.Eclipse,
        };

        const float ShieldHalfAngle = 1.13f;  // Shielder blocks shots within ~65 degrees of where it faces
        // A Shielder's shield holds this share of its health; blocked hits wear it down, and it crumbles by itself
        // at ShieldDecay of its strength a second, cracking as it goes (Phase 1-3), until it shatters (Phase 4).
        const float ShieldShare = 0.6f, ShieldDecay = 0.03f;
        public const byte ShieldBroken = 4;
        const float TwinReviveTime = 10f;  // (was 6: Normal bots kept missing the window and timed out, Nov 30 balance audit)
        const float TwinReviveHp = 0.6f;       // a revived Reaper comes back with this much health
        const float SoulBondGap = 0.1f;        // the more-hurt Reaper turns immune once it's this far behind...
        const float SoulBondRelease = 0.03f;   // ...until the other one is brought back within this
        const float SingularityPull = 150f;
        const float SpinnerCycle = 3.3f, SpinnerBurst = 1.3f;  // Spinner: spray for 1.3 s out of every 3.3 s
        const float CrossPlant = 3f, CrossDash = 1f;  // the Warden's cross: each plant, dash 1 s to a new spot, then fire for 2 s


        // Replicated to clients in the snapshot.
        public V2 PullCenter;      // The Singularity's gravity well
        public float PullStrength; // px/s toward PullCenter; 0 when inactive
        public float TwinReviveT;  // countdown before a fallen Twin Reaper revives; 0 when inactive

        // Host-only twin revive bookkeeping.
        EnemyType deadTwinType;
        V2 deadTwinPos;
        float deadTwinMaxHp;
        bool twinPending, bossRewarded;

        public static bool IsTwin(EnemyType t) => t == EnemyType.ReaperOfDusk || t == EnemyType.ReaperOfDawn;

        /// Soul Bond: this Twin Reaper is immune (it's too far below its twin's health).
        public static bool SoulBound(Enemy e) => IsTwin(e.Type) && e.Phase == 2;

        public Enemy OtherTwin(Enemy e)
        {
            foreach (var o in Enemies.Values)
                if (IsTwin(o.Type) && o.Id != e.Id && o.Hp > 0f && !IsSpawning(o))
                    return o;
            return null;
        }

        public const float TetherWidth = 8f;

        void ResetBossState()
        {
            PullStrength = 0f;
            TwinReviveT = 0f;
            twinPending = false;
            Reapers = null;
        }

        // --- Waves -------------------------------------------------------------

        /// Enemy health for the party size: solo 85% (the difficulty's Solo enemy health), two players 100%, three
        /// players 120% (bosses 150%, since there are no extra bosses to share the load).
        float PartyHpScale(bool boss) => PartyHpScale(boss, Players.Count);

        float PartyHpScale(bool boss, int n)
        {
            if (n <= 1) return D(DiffKnob.SoloHp);
            if (n == 2) return 1f;
            return boss ? 1.5f : 1.2f;
        }

        /// How much of a regular wave is melee: all of wave 1, none from wave 13 on.
        public static float MeleeShare(int wave) => Math.Max(0f, Math.Min(1f, (13f - wave) / 12f));

        /// The enemy types a regular wave can draw from: new ones join as the waves go up (also the between-waves box's "next wave" list).
        public static List<EnemyType> WavePool(int n)
        {
            var pool = new List<EnemyType> { EnemyType.Grunt };
            if (n >= 3) pool.Add(EnemyType.Sniper);
            if (n >= 4) pool.Add(EnemyType.Spinner);
            if (n >= 8) pool.Add(EnemyType.Mortar);
            if (n >= 9) pool.Add(EnemyType.Shielder);
            return pool;
        }

        /// A wave is built by phases, each filling the plan and the queues (WavePlan.cs). The order matters: the rolls are drawn in it.
        void BuildWave(int n)
        {
            spawnQueue.Clear();
            squadQueue.Clear();
            stragglers = 0;
            bossRewarded = false;
            ResetFight();  // BossGrades.cs
            plan = new WavePlan(n);
            if (StageBoss())
                return;  // a boss wave: the boss and its escort, nothing else
            StageSize();
            if (StageZombies())
                return;  // Zombie Infection: a horde instead (Zombies.cs)
            StageApproach();
            if (!StagePath() && !StageRecipe())
                StageLegacy();
            MixApproach();  // the boss faction's enemies go in among the rest
        }

        WavePlan plan;  // the wave being built (BuildWave)

        /// Phase 1: a boss wave's own queue (true: the wave is done).
        bool StageBoss()
        {
            int n = plan.N;
            if (!(Bosses.Slotted ? BossSlot : IsBossWave(n)))
                return false;
            spawnQueue.AddRange(BossWaves.Queue(BossAt(n), n, EscortMult));  // (a hunt's boss on its last wave; Hunts.cs)
            return true;
        }

        /// Phase 2: how many picks the wave has and what it picks from.
        void StageSize()
        {
            int n = plan.N;
            plan.Pool = WavePool(n);  // the types that can join the mix on this wave
            int count = WaveNumbers.Picks(n);  // (the first waves get a little extra so the opening isn't too quiet)
            if (LayoutOn && Layout != LayoutId.Open)  // (the Rooms world alone doesn't count: Rooms.cs)
                count = (int)Math.Round(count * LayoutEnemyMult);  // a floor plan's walls and gates make the crowd easier to read: more of them (Balance.cs)
            count = (int)Math.Round(count * ExpansionScale);  // the Expanding arena: more of them, however much is built (ExpansionGame.cs)
            count = (int)Math.Round(count * BuffRooms.Up(BuffRooms.TreasuryCrowd, BuffCount(BuffRoomId.Treasury)));  // each Treasury's downside (BuffRooms.cs)
            OweMintElites();  // each Mint's downside
            if (Players.Count >= 3)
                count = (int)(count * WaveNumbers.ThirdPlayerShare);  // a third player: a quarter more enemies
            count = Math.Max(1, (int)Math.Round(count * D(DiffKnob.EnemyCount)));  // the difficulty's enemy count
            if (Rules.CountMult != 1f)
                count = Math.Max(1, (int)Math.Round(count * Rules.CountMult));  // the mode's own count (a Boss Hunt's: WaveNumbers.cs)
            plan.Count = count;
        }

        /// Phase 3: Zombie Infection builds the whole wave itself (true: done).
        bool StageZombies() => BuildZombieWave(plan.N, plan.Count);

        /// Phase 4: the boss's faction takes its share first (Approaches.cs).
        void StageApproach()
        {
            int n = plan.N;
            // The first waves are melee rushers; shooters take over a little more each wave until
            // the melee are gone by wave 13.
            var melee = plan.Melee = new List<EnemyType> { EnemyType.Swarmer };  // the first waves: packs of plain Swarmers
            if (n >= 3) melee.Add(EnemyType.Brute);
            if (n >= 5) melee.Add(EnemyType.Lunger);
            // A recipe wave shows at most KindCap(n) distinct types, the boss factions' enemies included (WaveRecipe.cs): the
            // factions may bring in all but the headliners' places, then the recipe fills up to the cap.
            plan.KindCap = n >= RecipeFrom ? KindCap(n) : 99;
            plan.ApproachKindCap = n >= RecipeFrom ? plan.KindCap - HeadlinerCount(n) : 99;
            int count = plan.Count;
            BuildApproach(n, ref count);
            plan.Count = count;
        }

        /// Phase 5a: a path's own mix (Paths.cs; true: done).
        bool StagePath()
        {
            int count = plan.Count;
            bool done = BuildPathWave(plan.N, ref count, plan.Pool, plan.Melee);
            plan.Count = count;
            return done;
        }

        /// Phase 5b: the late recipe from wave 13 (WaveRecipe.cs): headliners, half the wave as squads, then singles to each job's share.
        bool StageRecipe()
        {
            int n = plan.N;
            if (n < RecipeFrom)
                return false;
            PickHeadliners(n);
            BuildRecipeSingles(n, plan.Count, BuildSquads(n, plan.Count));
            return true;
        }

        /// Phase 5c: waves 1-12: about 70% squads (Variety.cs), the rest singles, melee rushers first and shooters taking over.
        void StageLegacy()
        {
            int n = plan.N, count = plan.Count;
            count -= BuildSquads(n, count);
            float meleeShare = MeleeShare(n);
            for (int i = 0; i < count; i++)
            {
                if (rng.NextDouble() < meleeShare)
                {
                    var type = plan.Melee[rng.Next(plan.Melee.Count)];
                    spawnQueue.Add(type);
                    if (type == EnemyType.Swarmer)
                    {
                        spawnQueue.Add(type);  // swarmers come in packs of four
                        spawnQueue.Add(type);
                        spawnQueue.Add(type);
                    }
                }
                else
                    spawnQueue.Add(plan.Pool[rng.Next(plan.Pool.Count)]);
            }
        }

        void SpawnEnemy(EnemyType type)
        {
            var d = Defs.Get(type);
            V2 pos;
            int home = -1;
            V2? breach = d.IsBoss ? null : BreachSpot(d.Radius);  // the Expanding arena: through one of the wave's breaches (Breaches.cs)
            if (breach.HasValue)
                pos = breach.Value;
            else
                pos = SpawnSpot(d.Radius, !d.IsBoss, out home);
            // Bosses appear where BossWaves says (the spot drawn above is thrown away, so the rolls that follow stay as they were).
            var bossAt = BossWaves.SpawnPoint(type, Width, Height);
            if (bossAt.HasValue)
                pos = bossAt.Value;

            // From wave 12, regular enemies can show up as tougher elites.
            bool elite = RollElite(d);
            if (huntMiniBossDue && type == HuntMiniboss)
            {
                huntMiniBossDue = false;  // the long hunt's step 10: the faction's miniboss, a huge elite of its wall type (the Warden's Riot Shield; HuntMapGame.cs)
                huntMiniBossNow = true;
                elite = true;
            }
            spawnHome = home;
            // Bosses take longer to appear, so you can step out of the middle: each its own entrance, which holds it and the
            // escort behind it (BossEntrances.cs, Game/BossShow.cs).
            SpawnEnemyAt(type, pos, EntranceTime(type), 0, elite);
            HoldEscort(type);
            spawnHome = -1;
        }

        /// Where a regular enemy (or a spawn portal: SpawnPortals.cs) comes in: anywhere in the walled world away from you,
        /// through a layout's enemy gate, or a random spot along an edge of the open arena.
        V2 SpawnSpot(float radius, bool mapRules, out int home)
        {
            home = -1;
            float m = radius + 30f;
            V2 lo = ArenaMin + new V2(m, m), hi = ArenaMax - new V2(m, m);  // along the edges (Narrow Pass: its walls)
            if (RoomsOn && mapRules)
                return RoomsRandomSpot(radius);  // anywhere on the map, away from you (Rooms.cs)
            if (LayoutOn && mapRules)
                return SafeSpot(() => LayoutSpawn(m));  // through an enemy gate, or an edge the layout allows (LayoutRules.cs), never on top of a player (SpawnRules.cs)
            if (!mapRules)
                return EdgeSpot(lo, hi);  // (a boss: BossWaves sets its spot, this one is thrown away)
            return SafeSpot(() => EdgeSpot(lo, hi));
        }

        /// A random spot along one of the open arena's edges.
        V2 EdgeSpot(V2 lo, V2 hi)
        {
            switch (rng.Next(4))
            {
                case 0: return new V2(Rand(lo.X, hi.X), lo.Y);
                case 1: return new V2(Rand(lo.X, hi.X), hi.Y);
                case 2: return new V2(lo.X, Rand(lo.Y, hi.Y));
                default: return new V2(hi.X, Rand(lo.Y, hi.Y));
            }
        }

        /// The Field guide's Bestiary shows it too.
        /// asCampaign: the wave is a Campaign wave even in a long hunt (a hunt boss's own wave, HuntBossHp).
        public float SpawnHp(EnemyType type, int wave, bool asCampaign = false)
        {
            var d = Defs.Get(type);
            if (!asCampaign)
                wave = StrengthWave(wave);  // (a long hunt's steps count half a wave each: Hunts.cs)
            if (type == EnemyType.Gatekeeper || type == EnemyType.Shadow || FactionMinis.Is(type))  // a challenge or mini-boss room's: a share of a boss's (Challenges.cs)
                return BossEquivalentHp(wave) * (type == EnemyType.Shadow ? Challenges.ShadowShare : Challenges.MiniBossShare);
            float hp = d.Hp * (1f + 0.15f * (wave - 1) + (d.IsBoss ? 0f : LateWaveHp * Math.Max(0, wave - LateWaveFrom))) * PartyHpScale(d.IsBoss);
            if (d.IsBoss)
                hp *= BossHpMult(type) * BossHpBonus;  // Balance.cs
            // Players' damage multiplies as upgrades stack, so late bosses need more than linear scaling.
            if (d.IsBoss)
                hp *= LateBossBoost(wave);
            if (Has(RunMod.ToughCrowd))
                hp *= Modifiers.ToughCrowdHp;
            if (!d.IsBoss && d.Hp > 1f && wave == 1 && !SurvivalOn)  // (not the one-hit kinds: a Mummer's copies)
                hp *= WaveNumbers.FirstWaveHp;  // wave 1's enemies last a little longer (WaveNumbers.cs)
            if (!d.IsBoss && d.Hp > 1f)
                hp *= BuffRooms.Up(BuffRooms.AcademyHp, BuffCount(BuffRoomId.Academy));  // each Academy's downside (BuffRooms.cs)
            hp *= D(DiffKnob.EnemyHp) * (d.IsBoss ? D(DiffKnob.BossHp) : 1f);  // the run's difficulty (Difficulty.cs)
            return hp;
        }

        /// Regular enemies past wave 25 (the Campaign's shown wave 50) gain this much more health a wave on top (x1.3 by wave 50):
        /// every other pressure knob has stopped growing by then, and players' damage keeps climbing (Dec 2 2026 audit).
        public const int LateWaveFrom = 25;
        public const float LateWaveHp = 0.1f;

        /// Late bosses' extra health: +10% a wave after wave 20 (x1.5 at 25, x4 at 50).
        public static float LateBossBoost(int wave) => wave > LateBossWave ? 1f + LateBossScaling * (wave - LateBossWave) : 1f;

        /// How much faster enemies fire on a wave: 5% a wave, up to half as fast again (wave 11 on; it was twice as fast by wave 21
        /// before the Dec 2026 skill pass: Docs/SkillRewards.md).
        public static float WaveFireRate(int wave) => Math.Min(FireRateTop, 1f + 0.05f * (wave - 1));
        public const float FireRateTop = 1.5f;

        /// A spawn point that falls outside every room of the map (a squad's line or pincer laid out along the world's box, which has holes
        /// in it when the map isn't a rectangle) moves to the nearest room, inside its walls.
        V2 SnapIntoRooms(V2 pos, float r)
        {
            if (!RoomsOn || InCellZone(pos) || InPocket(pos))  // (a Holding Cell's guards stay in it: HoldingCell.cs; a challenge's enemies in the pocket arena, Challenges.cs)
                return pos;
            var areas = CurrentWorld.Areas;
            foreach (var a in areas)
                if (!a.Sealed && a.Contains(pos, -r))
                    return pos;
            int best = -1;
            float bestD = float.MaxValue;
            for (int i = 0; i < areas.Length; i++)
            {
                if (areas[i].Sealed)
                    continue;
                float m = r + 20f;
                V2 c = pos.Clamp(areas[i].Min + new V2(m, m), areas[i].Max - new V2(m, m));
                float dd = c.DistanceTo(pos);
                if (dd < bestD) { bestD = dd; best = i; }
            }
            if (best < 0)
                return pos;
            float mm = r + 20f;
            return PushOutOfSolids(pos.Clamp(areas[best].Min + new V2(mm, mm), areas[best].Max - new V2(mm, mm)), r);
        }

        /// Host: an enemy comes into the arena: its stats (NewEnemy), then its place and first timers (PlaceEnemy).
        Enemy SpawnEnemyAt(EnemyType type, V2 pos, float spawnT, int parent, bool elite = false)
        {
            var d = Defs.Get(type);
            pos = SnapIntoRooms(pos, d.Radius);
            var e = NewEnemy(type, d, pos, parent, elite);
            PlaceEnemy(e, pos, spawnT, parent);
            Enemies[e.Id] = e;
            if (type == EnemyType.BoundWraith)
                PairBound(e, spawnT, parent, elite);  // they come in pairs (ReaperFaction.cs)
            PairPylon(e, spawnT, parent, elite);  // so do Pylons (Squall.cs)
            return e;
        }

        /// An enemy's stats at spawn: health for the wave, party and run, speed, path and elite changes, a boss's strength, traits, shield.
        Enemy NewEnemy(EnemyType type, EnemyDef d, V2 pos, int parent, bool elite)
        {
            var e = new Enemy { Id = nextEnemyId++, Type = type, Def = d, Radius = d.Radius, Speed = d.Speed, Score = d.Score, ParentId = parent, Elite = elite };
            e.MaxHp = SpawnHp(type, Wave);
            if (Has(RunMod.SwiftFoes))
                e.Speed *= Modifiers.SwiftFoesSpeed;
            e.Speed *= D(DiffKnob.EnemySpeed);
            ApplyPathToEnemy(e, pos, ref elite);  // Paths.cs
            e.Elite = elite;
            if (elite)
            {
                e.MaxHp *= 2.5f;
                e.Radius *= EliteSize;
            }
            if (huntMiniBossNow && type == HuntMiniboss)
            {
                huntMiniBossNow = false;
                e.MaxHp *= HuntMiniBossHp;
                e.Radius *= HuntMiniBossSize;
                e.HuntMiniBoss = true;
            }
            RollVariant(e, parent);  // EnemyVariants.cs
            if (type == EnemyType.Rioter && ShownWave < BottleFromWave)
                e.Phase = 2;  // no bottle yet (RiotBrains.cs; every mode's from the second wave the player sees)
            if (d.IsBoss)
                ScaleBoss(e);
            if (type == EnemyType.Colossus)
                e.Radius = ColRadius(e);  // (its whole size from the start of its entrance, as the clients have it)
            e.Hp = e.MaxHp;
            if (d.IsBoss && HuntRoute != null && HuntRoute.Clues > 0)
                e.Hp = e.MaxHp * HuntRoute.ClueHpScale;  // a hunt map's boss clues: each health clue starts the fight with the boss hurt (Docs/HuntMap.md)
            if (elite)
                RollTraits(e);  // Variety.cs
            else if (parent == 0)
                RollCoreCarrier(e);  // CoreDrops.cs
            if (!elite)
                RollMutations(e, parent);  // Variety.cs
            var brain = BrainOf(type);
            if (brain != null && brain.Guard != null)
                brain.Guard.Setup(this, e);  // a shield bearer's shield (ShieldBrains.cs)
            return e;
        }

        /// A boss's health: a party far above a typical build meets a tougher boss (BuildPower.cs). Late bosses already get more
        /// health for the same reason (LateBossScaling), so the bigger of the two counts, not both together.
        void ScaleBoss(Enemy e)
        {
            if (Quick || Hunt != null)
            {
                // Quick Play: about a two-minute fight at any wave (QuickPlay.cs); a Boss Hunt: the same rule at the hunt's
                // strength (HuntBossHp). Plus the strong-build boost.
                e.MaxHp = Hunt != null ? HuntBossHp(e.Type) : QuickBossHp(e.Type, Wave);
                e.PowerScale = BossPowerScale();
                e.MaxHp *= e.PowerScale;
            }
            else
            {
                float late = LateBossBoost(Wave);
                e.PowerScale = Math.Max(late, BossPowerScale());
                e.MaxHp *= e.PowerScale / late;
            }
        }

        /// An enemy's place and first timers: its home room, where it stands, when it appears, its first rolls.
        void PlaceEnemy(Enemy e, V2 pos, float spawnT, int parent)
        {
            Enemy parentE;
            if (parent != 0 && Enemies.TryGetValue(parent, out parentE))
            {
                e.Home = parentE.Home;  // (a child: its parent's room)
            }
            else
                e.Home = spawnHome;
            e.Pos = ClampToArena(pos, e.Radius);
            e.Disp = e.Pos;
            e.Waypoint = e.Pos;
            e.SpawnT = spawnT;
            e.FireT = Rand(0.3f, 1.2f);
            e.PhaseT = Rand(1f, 3f);
            if (IsSecurity(e.Type))
                e.Phase = SecurityMag;  // a full magazine (SecurityGuard.cs)
            e.Strafe = rng.NextDouble() < 0.5 ? 1f : -1f;
            e.Ang = RandAngle();
        }

        readonly List<int> pickAlive = new List<int>(), pickTanks = new List<int>();  // (PickTarget runs per enemy, every tick when everyone is down)

        int PickTarget() => PickTargetFor(null);

        /// The player e goes for (null: anyone's pick, no pack split).
        int PickTargetFor(Enemy e)
        {
            var alive = pickAlive;
            var tanks = pickTanks;
            alive.Clear();
            tanks.Clear();
            foreach (var p in Players.Values)
                if (!p.Downed && !Jailed(p) && !Riding(p) && (p.TauntT > 0f || JuggOn(p) || p.RodT > 0f || ColOn(p) || SpOn(p) || GolOn(p)))
                    return p.Id;  // Roar (or the Juggernaut Suit, or a Lightning Rod's charge): everyone goes for the tank
            Player hunted;
            if (Has(RunMod.Hunted) && Players.TryGetValue(HuntedId, out hunted) && !hunted.Downed && hunted.VanishT <= 0f && !Jailed(hunted))
                return hunted.Id;  // Hunted: everyone goes for the quarry (Modifiers.cs)
            foreach (var p in Players.Values)
            {
                if (p.Downed || p.VanishT > 0f || ApOn(p) || PsOn(p) || SacSpirit(p) || Jailed(p) || Riding(p))  // (ApOn: Astral Projection's body is ignored, AstralProjection.cs); a vanished Ninja can't be picked out (Ninja.cs); nor someone in a Holding Cell
                    continue;
                alive.Add(p.Id);
                if (p.Role == Role.Tank)
                    tanks.Add(p.Id);
            }
            if (alive.Count == 0)
                foreach (var p in Players.Values)
                    if (!p.Downed && !Jailed(p) && !Riding(p) && !PsOn(p))  // (Possess: never, Possess.cs; everyone up in a Trojan Horse: nobody to pick, they go for the horse: HorseTarget)
                        alive.Add(p.Id);  // everyone has vanished: they search where they last saw them
            if (alive.Count == 0)
                return 0;
            if (tanks.Count > 0 && rng.NextDouble() < 0.7)
                return tanks[rng.Next(tanks.Count)];
            return SplitPick(e, alive);  // a pack splits between players (EnemySpacing.cs)
        }

        // --- Per-tick behaviour ------------------------------------------------

        // --- Bullet budget ---------------------------------------------------------------
        // A cap on enemy bullets on screen, so later waves get harder through tougher enemies rather than
        // a wall of bullets. Regular enemies hold their fire while the screen is over budget, bursts shrink (BurstShots) and Embers
        // leave gaps in their trails (Penumbral.cs); bosses always
        // fire, and while one is up the others only get a share (the difficulty's Adds' fire in boss fights), so the boss's patterns stay readable.

        int enemyShots;  // enemy bullets in flight, counted each tick (and as they're fired)

        // 40 + 3 a wave, up to 65 (wave 9 on), 20% more for each extra player. (Up to 85 before the Dec 2026 skill pass: late waves
        // get harder through what a shot costs you, not how many there are: Docs/SkillRewards.md.)
        const float BudgetBase = 40f, BudgetPerWave = 3f, BudgetMax = 65f, BudgetPerPlayer = 0.2f;

        public int ShotBudget => (int)(Math.Min(BudgetMax, BudgetBase + BudgetPerWave * Wave) * (1f + BudgetPerPlayer * (Players.Count - 1)) * D(DiffKnob.BulletBudget));

        int RegularShotBudget()
        {
            foreach (var e in Enemies.Values)
                if (e.Def.IsBoss)
                    return (int)(ShotBudget * D(DiffKnob.BossBullets));  // Normal: 60%
            return ShotBudget;
        }

        /// How many of a burst's n shots go off (a Mortar bomb's, a Volatile elite's, a Death Throes one): what the budget has
        /// room for, but never under a quarter, so its warning still means something.
        int BurstShots(int n) => Math.Max((n + 3) / 4, Math.Min(n, RegularShotBudget() - enemyShots));

        void CountEnemyShots()
        {
            enemyShots = 0;
            foreach (var b in Bullets.Values)
                if (Defs.IsEnemyShot(b.Kind))
                    enemyShots++;
        }

        // Reused every tick by TickEnemies: the enemies to move (a copy, since some spawn others) and to keep apart.
        readonly List<Enemy> tickEnemies = new List<Enemy>();
        readonly List<Enemy> separateEnemies = new List<Enemy>();

        /// Is boss (or mini-boss) e in a telegraphed charge or lunge right now? Only then does its body hurt heroes:
        /// the Warden's baton charge, the Colossus's Charge, the Duelist's dashes, the Devourer's lunges, the Gatekeeper's charge.
        bool BossDashing(Enemy e)
        {
            switch (e.Type)
            {
                case EnemyType.Warden: return e.Warden != null && e.Warden.Turn == WardenTurn.Charge && e.Warden.ChargeLeft > 0f && e.Warden.TurnT >= ChargeWarn;
                case EnemyType.Colossus: return e.Colossus != null && e.Colossus.ChargeLeft > 0f && e.Colossus.ChargeWarn <= 0f;
                case EnemyType.Duelist: return e.Duel != null && e.Duel.Dash != DuelDash.None && e.Duel.DashWarn <= 0f;
                case EnemyType.Devourer: return e.Devour != null && e.Devour.Lunging && e.Devour.LungeWarn <= 0f;
                case EnemyType.Gatekeeper: return e.Phase == 2;
                default: return false;
            }
        }

        void TickEnemies(float dt)
        {
            float rate = WaveFireRate(Wave) * D(DiffKnob.FireRate);
            PullStrength = 0f;
            propPlansLeft = PropPlansPerTick;  // route searches round crates this tick (PropRoute.cs)
            CountEnemyShots();
            NotePulls(dt);  // moved since the last tick by a pull or shove: no spacing for a moment (EnemySpacing.cs)
            PrepareVariety();  // squads and Commanders (Variety.cs)
            PrepareAccretion();  // the Accretion rings' bands (Infall.cs)
            AssignShooterTurns(dt);  // only so many regular shooters at once (Readability.cs)
            tickEnemies.Clear();
            tickEnemies.AddRange(Enemies.Values);
            bool arenaHeld = ArenaHeld;  // everyone's in a Holding Cell: the arena holds still (HoldingCell.cs)
            foreach (var e in tickEnemies)  // copy: some enemies spawn others
            {
                if (!StillIn(e))
                    continue;  // removed earlier this tick (a boss's adds cleared, Rioters reaching the Warden, ...)
                if (arenaHeld && !InCellZone(e.Pos))
                    continue;
                actingEnemy = e;  // its shots are stamped with it (Lightning Rod; LightningRod.cs)
                e.T += dt;
                TickKnock(e, dt);  // a push sliding (Knock.cs)
                if (PitEnemy(e, dt))
                    continue;  // shoved into a pit: gone (Pits.cs)
                e.MarkT = Math.Max(0f, e.MarkT - dt);
                e.ImpTauntT = Math.Max(0f, e.ImpTauntT - dt);  // a Blood Ritual imp's taunt (BloodRitual.cs)
                TickSlow(e, dt);
                if ((e.WadeT = Math.Max(0f, e.WadeT - dt)) <= 0f)
                    e.WadeMult = 1f;
                TickWet(e, dt);  // Tsunami.cs: soaked enemies are slowed
                TickCharged(e, dt);  // Charged.cs
                TickBurn(e, dt);
                TickSteam(e, dt);  // Steam.cs: wet and burning at once turns to steam
                TickWind(e, dt);   // Wind.cs
                TickChill(e, dt);  // Chill.cs
                TickBleed(e, dt);  // KitWeapons.cs
                TickCage(e, dt);  // KitWeapons.cs
                TickPoison(e, dt);  // Ninja.cs
                TickNeedlesIn(e, dt);  // AcupunctureNeedles.cs
                TickVenom(e, dt);   // Poison Dart (PoisonDart.cs)
                TickDaze(e, dt);    // Daze.cs
                TickOpen(e, dt);    // PerfectDodge.cs
                e.ClungT = Math.Max(0f, e.ClungT - dt);  // ImpCaller.cs
                e.CounterGapT = Math.Max(0f, e.CounterGapT - dt);  // CounterHits.cs
                TickCatNap(e, dt);  // a Sleepy Cat's sleep (SleepyCat.cs)
                TickBrittle(e, dt);  // Brittle.cs: frozen and brittle at once shatters
                TickDazzle(e, dt);   // Dazzled.cs
                foreach (var tick in Classes.EnemyHooks)  // each class's KitDef.TickEnemy
                    tick(this, e, dt);
                if (!StillIn(e))
                    continue;  // removed by a class hook this tick
                e.Suppress = Math.Max(0f, e.Suppress - SuppressFade * dt);
                e.FsgSmokeT = Math.Max(0f, e.FsgSmokeT - dt);  // a Five Shadow Gong cloud's slow wears off out of it (FiveShadowGong.cs)
                e.SmokeT = Math.Max(0f, e.SmokeT - dt);  // a smoke cloud's jam wears off out of it (GrenadeLauncher.cs)
                KeepOutOfDuel(e);  // GatekeeperRoom.cs
                if (e.SpawnT > 0f)
                {
                    e.SpawnT -= dt;
                    continue;
                }
                if (e.Dormant)
                    continue;  // asleep in an unseen room: still until the room is seen or it is hit (DormantGroups.cs)
                if (DevFreeze)
                    continue;  // F1 dev tool: frozen in place, no moving or shooting (DevTools.cs)
                if (!ShowcaseMode && Quiet && dummyIds.Contains(e.Id) || DrillOn)  // (the Hangout's spawners' enemies fight: HangoutSpawners.cs; so do the loadout preview's dummies, on their spots: Showcase.cs)
                {
                    if (e.FrozenT > 0f)  // (still thaws: a Glacial Tomb's ice must end)
                    {
                        e.FrozenT -= dt;
                        e.SlowT = Math.Max(e.SlowT, e.FrozenT);
                    }
                    continue;  // the Hangout's target dummies and a drill's stand still and never shoot
                }
                if (e.Type == EnemyType.Rioter && TickBatted(e, dt * OracleEnemyTime(e) * DomainEnemyTime(e)))
                    continue;  // in a Guard's hands, or flying off its stick (GuardBat.cs)
                if (e.FrozenT > 0f)  // Glacial Tomb: frozen solid, no moving or shooting
                {
                    e.FrozenT -= dt;
                    e.SlowT = Math.Max(e.SlowT, e.FrozenT);
                    continue;
                }
                if (e.GraspT > 0f)  // held by Leech Tendrils (Hemomancer.cs)
                {
                    e.GraspT -= dt;
                    continue;
                }
                if (e.CageT > 0f)  // caged by Bone Guard darts (Minions.cs): no moving or shooting
                    continue;
                if (e.PsBy != 0)
                    continue;  // possessed: its player moves it and attacks with it (Possess.cs)
                if (e.Type == EnemyType.SpawnPortal)
                    continue;  // a spawn portal stands still and never hurts (TickPortals: SpawnPortals.cs)
                float edt = dt * OracleEnemyTime(e) * DomainEnemyTime(e);  // a Tortoise Oracle's circle: half time inside (TortoiseOracle.cs); My Domain: none (MyDomain.cs)
                e.RetargetT -= edt;
                Player target;
                Players.TryGetValue(e.TargetId, out target);
                int inCell = HoldingCells.Count > 0 ? CellSlotAt(e.Pos, CellZone) : -1;
                if (inCell >= 0)
                {
                    var cell = CellInSlot(inCell);  // a Holding Cell's guards go for its prisoner, and nobody else (HoldingCell.cs)
                    e.TargetId = cell != null ? cell.PlayerId : 0;
                    Players.TryGetValue(e.TargetId, out target);
                }
                else if (e.RetargetT <= 0f || target == null || target.Downed || ApAway(target) || PsOn(target) || Riding(target) || (HoldingCells.Count > 0 || InRoom) && Jailed(target))
                {
                    e.TargetId = PickTargetFor(e);
                    e.RetargetT = 3f;
                    Players.TryGetValue(e.TargetId, out target);
                }
                V2 tpos = target != null ? target.Pos : psAny ? PsWander(e) : ArenaMid;  // (Possess: nobody to go for, they wander: Possess.cs)
                tpos = SacTarget(target, tpos);  // the blood spirit can't be seen: they go for its body (SacrificialRitual.cs)
                tpos = NinjaTarget(e, target, tpos);  // Shadow Clones draw them off; Vanish loses them (Ninja.cs)
                tpos = RobotTarget(e, tpos);  // an Engineer's robot draws in enemies near it (Engineer.cs)
                tpos = DecoyTarget(e, tpos);  // a Decoy Dummy has enemies near it running to it (DecoyDummy.cs)
                tpos = MaskTarget(e, tpos);  // a Masquerade double draws in regular enemies near it (DuelistLoot.cs)
                tpos = ClungTarget(e, tpos);  // an Imp Caller's imp on its back: it staggers about (ImpCaller.cs)
                tpos = ImpTarget(e, tpos);  // a Blood Ritual imp that clawed it draws it off (BloodRitual.cs)
                tpos = TuskerTarget(e, tpos);  // a Tidal Tusker's elephant draws in regular enemies near it (TidalTusker.cs)
                tpos = HorseTarget(e, target, tpos);  // everyone up is in a Trojan Horse: they go for it (TrojanHorse.cs)
                tpos = RoomTarget(e, tpos);
                tpos = GnawlingTarget(e, tpos);  // a Gnawling smells a morsel (LarderFaction.cs)  // a challenge room: the crystal, or the zone (Challenges.cs)
                bool held = RoomsLeash(e, ref tpos);  // a Gatekeeper room's mini-boss keeps to its room (Rooms.cs)
                if (e.Type != EnemyType.Singularity && e.Type != EnemyType.Devourer && !(e.Type == EnemyType.Gatekeeper && e.Phase != 0))  // (the Gatekeeper's charge keeps its line)  // their Facing is the lasers' sweep, or the Devourer's mouth (Devourer.cs)
                    Face(e, tpos, edt);
                if (!ShowcaseMode)  // (the loadout preview's dummies keep to their spots: TickDummies, Showcase.cs)
                {
                    V2 stepFrom = e.Pos;
                    MoveEnemy(e, tpos, edt);
                    KeepEnemyOffPits(e, stepFrom);  // walking never takes it into a pit (Pits.cs)
                    LowWallEnemy(e, stepFrom, edt);  // it climbs a low wall, or smashes it (LowWalls.cs)
                    RoomsKeepHome(e);  // a mini-boss can't charge out of its locked room (Rooms.cs)
                }
                // (Battle: woken sleepers in a wave's break are a fight too, BreakFoes in GatekeeperRoom.cs)
                if (Battle && (e.DazeT > 0f || e.SmokeT > 0f || e.Lured || ShowcaseMode && ShowcaseIdle))
                {
                    // Dazed (Daze.cs), jammed in smoke (GrenadeLauncher.cs), busy with a Decoy Dummy or told to stand still (the preview's IDLE): no attacking, and a wind-up starts over after it.
                    float rateDazed = rate * TraitFireMult(e) * (IsTwin(e.Type) && e.Phase == 1 ? 1.7f : 1f) * (Has(RunMod.Frenzy) ? Modifiers.FrenzyFire : 1f) * (1f - e.Suppress);
                    e.FireT = Math.Max(e.FireT, WindUpOf(e.Type) * rateDazed + 0.05f);
                    e.Winding = false;
                    e.GasLocked = false;
                }
                else if (Battle)
                {
                    Special(e, tpos, edt);
                    if (e.Def.IsBoss)
                        BossCues(e);  // BossSounds.cs
                    float mult = rate * TraitFireMult(e) * (IsTwin(e.Type) && e.Phase == 1 ? 1.7f : 1f) * (Has(RunMod.Frenzy) ? Modifiers.FrenzyFire : 1f);
                    bool guardFar = IsSecurity(e.Type) && e.Phase > 0 && e.Pos.FartherThan(tpos, SecurityEngage);  // too far to shoot: no countdown (SecurityGuard.cs)
                    if (guardFar)
                        e.FireT = Math.Max(e.FireT, SecurityEvery);  // it opens fire a full gap after it gets close, not at once
                    else
                        e.FireT -= edt * mult * (1f - e.Suppress) * (e.FsgSmokeT > 0f ? 1f - FsgSmokeSlow : 1f);  // the Riot Repeater's suppression (RiotRepeater.cs); Five Shadow Gong's smoke (FiveShadowGong.cs)
                    // A regular shooter glows just before it fires (Readability.cs); one that never shoots (a Pylon, a Decoy) doesn't.
                    float rateNow = mult * (1f - e.Suppress);
                    if (e.Type == EnemyType.Warden || e.Type == EnemyType.HiveQueen || e.Type == EnemyType.Singularity || e.Type == EnemyType.Colossus || e.Type == EnemyType.Duelist || e.Type == EnemyType.Lich || e.Type == EnemyType.StormHerald || e.Type == EnemyType.Devourer || e.Type == EnemyType.Eclipse || IsTwin(e.Type))  // (what their animated moves are timed by: Warden.cs, Queen.cs, Singularity.cs, Duelist.cs, Colossus.cs, Lich.cs, Herald.cs, Devourer.cs, Eclipse.cs, Reapers.cs)
                    {
                        float pace = rateNow * (e.FsgSmokeT > 0f ? 1f - FsgSmokeSlow : 1f) * edt / dt;
                        if (e.Type == EnemyType.Warden)
                            WardenBeat(e, pace);
                        else if (e.Type == EnemyType.HiveQueen)
                            QueenBeat(e, pace);
                        else if (e.Type == EnemyType.Singularity)
                            SingBeat(e, pace, edt / dt, dt);
                        else if (e.Type == EnemyType.Colossus)
                            ColBeat(e, edt / dt);
                        else if (e.Type == EnemyType.Duelist)
                            DuelBeat(e, pace, edt / dt);
                        else if (e.Type == EnemyType.Lich)
                            LichBeat(e, pace, edt / dt, dt);
                        else if (e.Type == EnemyType.StormHerald)
                            HeraldBeat(e, pace);
                        else if (e.Type == EnemyType.Devourer)
                            DevourBeat(e, pace, edt / dt);
                        else if (e.Type == EnemyType.Eclipse)
                            EclipseBeat(e, pace, edt / dt);
                        else
                            ReaperBeat(e, pace);
                    }
                    var fb = BrainOf(e.Type);
                    e.Winding = !(fb != null && fb.Fire is HoldFire) && (IsSecurity(e.Type) ? e.Phase > 0 : TakesTurns(e) && (HasTurn(e))) && rateNow > 0f && e.FireT / rateNow <= WindUpOf(e.Type) && e.FireT > -0.5f;
                    if (fb != null && fb.Fire != null)
                        fb.Fire.Wind(this, e, tpos, rateNow);  // a lobber locks its lob when the wind-up starts (LobBrains.cs)
                    if ((held || target == null && psAny) && e.FireT <= 0f)
                        e.FireT = Rand(0.2f, 0.4f);  // nobody in its room: nothing to shoot at
                    if (e.FireT <= 0f)
                    {
                        if (!HasTurn(e))
                            e.FireT = Rand(0.2f, 0.4f);  // not its turn: hold fire and reposition (Readability.cs)
                        else if (!e.Def.IsBoss && !Challenges.Own(e.Type) && !Zombies.Is(e.Type) && enemyShots >= RegularShotBudget())
                            e.FireT = Rand(0.2f, 0.4f);  // the screen is full: hold this volley and try again shortly
                        else if (e.Hp > 0f || e.Def.IsBoss)  // (killed by a burn, poison or bleed this tick: no last volley; a boss at 0 is changing phase)
                            EnemyFire(e, tpos);
                    }
                }
                if (ShowcaseMode)
                    continue;  // (a melee weapon's dummies stand close: they shoot, but don't bump)
                if (e.Hp <= 0f || e.Type == EnemyType.HiveBomber || e.Type == EnemyType.HiveEgg || e.Type == EnemyType.ReaperPillar || QueenAirborne(e)
                    || e.Type == EnemyType.Morsel || IsPlanted(e.Type) || DevourUnder(e) || GutwormUnder(e) || e.DazeT > 0f || Airborne(e) || HeldUp(e) || ThugOut(e) || GuardStuck(e)
                    || e.Type == EnemyType.SmallWell || e.Type == EnemyType.Implosion || e.Type == EnemyType.MummerCopy)
                    continue;  // blew up this tick, explodes instead of bumping, an egg, the Hive Queen up in a dive, a morsel, the Devourer underground, dazed (Daze.cs), up in the air (Launch.cs), over a Thug's head or a Thug seeing stars (ThugToss.cs), a Guard with its stick in the floor
                // Heavies hurt to stand in; bosses only hurt guards (below) (the difficulty's per-wave damage growth scales all of these).
                var cb = BrainOf(e.Type);
                float brainContact = cb != null && cb.Move != null ? cb.Move.Contact(this, e) : -1f;  // a lunger's leap (Brain.cs)
                float contact = e.Def.IsBoss ? 25f
                    : brainContact >= 0f ? brainContact  // a lunger's leap (their brains)
                    : e.Def.Contact > 0f ? e.Def.Contact * BruteDamageMult(e) : ContactDamage;
                GuardContact(e, contact);  // Warden's Guards in the way get hurt too (Stun.cs)
                if (!e.Def.IsBoss && !e.Def.Mini)
                {
                    DecoyContact(e, contact);  // a Decoy Dummy in the way gets beaten (DecoyDummy.cs)
                    TuskerContact(e, contact);  // a Tidal Tusker's elephant in the way gets bitten (TidalTusker.cs)
                }
                if (!e.Def.IsBoss)
                    HorseContact(e, contact);  // a Trojan Horse in the way gets bitten (TrojanHorse.cs)
                if ((e.Def.IsBoss || e.Def.Mini) && !BossDashing(e))
                    continue;
                if (ThugRushing(e))
                    continue;  // a Thug's charge hits by itself (ThugBash, ThugPunch.cs)  // bosses' and mini-bosses' bodies don't hurt heroes, so melee can stand close; only their telegraphed charges do (a boss still shoves you out: Game.cs)
                bool strikes = brainContact >= 0f || e.Def.IsBoss || e.Def.Mini;  // a leap or a charge, not just a bump
                foreach (var p in Players.Values)
                {
                    if (strikes && !p.Downed)
                        DodgedStrike(p, e.Pos, e.Radius + p.Def.HitR);  // PerfectDodge.cs
                    if (!Hittable(p) || p.SwallowT > 0f || p.MeleeGraceT > 0f || p.StarRiding && !e.Def.IsBoss || p.MagGrab == e.Id || p.Skewered.Contains(e.Id))
                        continue;  // (the one a Mag Dump has hold of; riding the Great Star they're cut and thrown aside: GreatStar.cs)
                    if ((p.ParryActive || p.BbBrace) && p.Pos.CloserThan(e.Pos, e.Radius + p.Def.BodyR + ParryReachOf(p)) && ParryContact(p, e, contact))
                        continue;
                    if (p.Pos.CloserThan(e.Pos, e.Radius + p.Def.HitR))
                    {
                        if (e.Def.IsBoss)
                        {
                            // A charging boss hurts once and shoves you out (the shove happens on your own game).
                            if (p.BossContactT > 0f)
                                continue;
                            p.BossContactT = BossContactEvery;
                        }
                        Damage(p, contact, HitBy(e.Def, "contact"));
                        if (CutsOnHit(e.Type) && lastTaken > 0f)
                            BleedCut(p);  // the Shiv's blade (and its kin's) cuts: a short bleed (WardenFaction.cs)
                        if (p.Relic == RelicId.Thorns)
                            HurtEnemy(e, Relics.ThornsDmg * p.Stats.DmgMult, p.Id);  // the Thorns relic (Relics.cs)
                        RodTouched(p, e);  // a charged Lightning Rod calls a bolt on it (LightningRod.cs)
                        DevilTouched(p, e);  // a Dust Devil shoves you (Squall.cs)
                    }
                }
            }

            actingEnemy = null;
            TickHazards(dt);
            TickReapers(dt);  // the Twin Reapers' phases, turns and tether (Reapers.cs)
            TickSingularityHazards(dt);
            TickHerald(dt);  // the Storm Herald's ball lightning and spokes (Herald.cs)
            TickStormFronts(dt);  // the Storm front set piece's wall of strikes (Squall.cs)
            TickPortals(dt);  // spawn portals opening, letting their bursts out and closing (SpawnPortals.cs)
            TickVariety(dt);  // embers, Volatile bursts, Mirrored shots, bubbles growing back (Variety.cs)

            // A fallen Twin Reaper comes back unless its twin dies before the timer runs out.
            if (twinPending && ReapersJoined)
            {
                twinPending = false;  // they fused: nothing left to revive (Reapers.cs)
                TwinReviveT = 0f;
            }
            if (twinPending)
            {
                TwinReviveT = Math.Max(0f, TwinReviveT - dt);
                if (TwinReviveT <= 0f)
                {
                    twinPending = false;
                    var twin = SpawnEnemyAt(deadTwinType, deadTwinPos, TwinReviveSpawn, 0);
                    twin.MaxHp = deadTwinMaxHp;
                    twin.Hp = deadTwinMaxHp * TwinReviveHp;
                    foreach (var other in Enemies.Values)
                        if (IsTwin(other.Type))
                            other.Phase = 0;
                    BroadcastFx(FxKind.Ring, deadTwinPos, twin.Def.Color, 120f, 0.6f, Sfx.Ability);
                    DoLog(twin.Def.Name + " revived");
                }
            }

            // Keep enemies from stacking on top of each other.
            var list = separateEnemies;
            list.Clear();
            foreach (var e in Enemies.Values)
            {
                e.SpaceV = e.SpreadV = V2.Zero;
                if (!HeldUp(e) && e.TossBy == 0)
                    list.Add(e);  // (over a Thug's head, or on his way out of its hands: he pushes nobody, ThugToss.cs)
            }
            for (int i = 0; i < list.Count; i++)
            {
                for (int j = i + 1; j < list.Count; j++)
                {
                    Enemy a = list[i], b = list[j];
                    V2 d = b.Pos - a.Pos;
                    float minD = a.Radius + b.Radius, l2 = d.LengthSq;
                    if (l2 < minD * minD && a.ThugHeld != b.Id && b.ThugHeld != a.Id)  // (squared first: no square root for the pairs far apart; a Thug and the Rioter in its hands stay close)
                    {
                        float l = (float)Math.Sqrt(l2);
                        V2 dir = l > 0.001f ? d / l : V2.FromAngle((a.Id * 7 + b.Id * 13) * 0.618f);  // on the very same spot (both clamped into one corner): split them a set way
                        // Bosses don't get shoved around by small fry.
                        float wa = Heavy(a) ? 0f : (Heavy(b) ? 1f : 0.5f);
                        float wb = Heavy(b) ? 0f : (Heavy(a) ? 1f : 0.5f);
                        int first = Heavy(a) || Heavy(b) ? 0 : GapFirst(a, b);  // at a narrow door one goes first (EnemySpacing.cs)
                        if (first != 0)
                        {
                            wa = first > 0 ? 0f : 1f;
                            wb = 1f - wa;
                        }
                        V2 push = dir * (minD - l);
                        a.Pos = CrowdStep(a, a.Pos - push * wa);  // (never over a pit's edge: Pits.cs)
                        b.Pos = CrowdStep(b, b.Pos + push * wb);
                        d = b.Pos - a.Pos;
                        l2 = d.LengthSq;
                    }
                    SpacePair(a, b, d, l2);  // personal space and the spread round the player (EnemySpacing.cs)
                }
            }
            KeepEnemiesInRooms();
            NoteSpaceAt();
        }

        /// The Rooms and Expanding arenas: an enemy that ends a tick outside every room (crowding, a shove or a blink took it
        /// through a wall) goes back to its last spot inside one; one that never had a spot snaps to the nearest room.
        void KeepEnemiesInRooms()
        {
            if (!RoomsOn)
                return;
            var areas = CurrentWorld.Areas;
            foreach (var e in Enemies.Values)
            {
                bool inside = false;
                foreach (var a in areas)
                    if (!a.Sealed && a.Contains(e.Pos))
                    {
                        inside = true;
                        break;
                    }
                if (inside)
                {
                    e.RoomAt = e.Pos;
                    e.HasRoomAt = true;
                    continue;
                }
                e.Pos = e.HasRoomAt ? e.RoomAt : SnapIntoRooms(e.Pos, e.Radius);
                e.KnockLeft = V2.Zero;  // (a push still sliding would only carry it back out)
            }
        }

        const float FaceNear = 3f;  // px

        void Face(Enemy e, V2 tpos, float dt)
        {
            float want = (tpos - e.Pos).Angle, near = Math.Max(FaceNear, e.Speed * dt);
            if (!e.Def.IsBoss && (tpos - e.Pos).LengthSq < near * near)
                return;  // on top of its target: the way it came, not a new way each step
            if (LarderFaceLocked(e) || GuardFaceLocked(e))
                return;  // a Butcher's chop, a Gulper's cone (LarderFaction.cs), a Guard's smash (GuardSwing.cs)
            if (DuelGuarding(e))
                return;  // the Duelist's guard turns slowly, by itself (DuelistSpecial, Duelist.cs)
            var brain = BrainOf(e.Type);
            if (brain != null && brain.Move != null && brain.Move.Turn(this, e, want, tpos, dt))
                return;  // its own turning, e.g. a shield bearer's (Brain.cs)
            e.Facing = want;
        }

        /// A hit the shield stopped (or time) wears it down; it cracks in three steps, then shatters.
        void WearShield(Enemy e, float amount)
        {
            var brain = BrainOf(e.Type);
            if (brain != null && brain.Guard != null)
            {
                brain.Guard.Wear(this, e, amount);  // a shield bearer's (ShieldBrains.cs)
                return;
            }
            if (e.Type == EnemyType.Warden && e.Warden != null)
            {
                WearWardenShield(e, amount);  // the Warden's riot shield (Warden.cs)
                return;
            }
            if (e.Type == EnemyType.Duelist)
            {
                DuelParried(e);  // his guard doesn't wear: he parries (Duelist.cs)
                return;
            }
        }

        /// Shielders block shots from the front; the Hive Queen is immune while her swarm protects her.
        bool BlocksShot(Enemy e, V2 from)
        {
            if (ReaperImmune(e))
                return true;  // the Twin Reapers changing phase (Reapers.cs)
            if (SingImmune(e))
                return true;  // the Singularity changing phase, or split into its shards (Singularity.cs)
            if (HeraldImmune(e))
                return true;  // the Storm Herald changing phase (Herald.cs)
            if (EclipseImmune(e))
                return true;  // the Eclipse changing phase (Eclipse.cs)
            if (LarderBlocks(e, from))
                return true;  // a Gutworm underground; a Maw Priest notes which side the hit came from (LarderFaction.cs)
            if (DevourBlocks(e, from))
                return true;  // the Devourer changing phase or underground; otherwise it notes which side the hit came from (Devourer.cs)
            if (DuelImmune(e) || e.Type == EnemyType.Duelist && DuelGuardBlocks(e, from))
                return true;  // the Duelist changing phase, or its guard from the front (Duelist.cs)
            if (ColossusImmune(e))
                return true;  // the Colossus changing phase (Colossus.cs)
            if (e.Type == EnemyType.HiveQueen && (e.Phase == 1 || QueenImmune(e)))
                return true;  // shielded by her drones, changing phase, or up in a dive (Queen.cs)
            if (e.Type == EnemyType.Warden && (WardenImmune(e) || WardenShieldBlocks(e, from)))
                return true;  // changing phase, or behind its riot shield (Warden.cs)
            if (SoulBound(e))
                return true;  // the more-hurt Twin Reaper, until the other catches up
            if (LichImmune(e))
                return true;  // its phylacteries stand, it's blinking between graves, or it's changing phase (Lich.cs)
            var brain = BrainOf(e.Type);
            if (brain != null && brain.Guard != null)
                return brain.Guard.Blocks(this, e, from);  // Brain.cs
            return false;
        }

        int AlivePlayers()
        {
            int n = 0;
            foreach (var p in Players.Values)
                if (!p.Downed)
                    n++;
            return n;
        }

        /// An explosive drone that flies straight to `at` (where its target was when it launched).
        void LaunchBomber(Enemy queen, V2 at)
        {
            V2 dir = (at - queen.Pos).Normalized();
            var b = SpawnEnemyAt(EnemyType.HiveBomber, queen.Pos + dir * (queen.Radius + 8f), 0.15f, queen.Id);
            b.Waypoint = at;
            b.Facing = dir.Angle;
            float flight = 0.15f + Math.Max(0f, at.DistanceTo(b.Pos) - 12f) / b.Speed;
            BroadcastFx(FxKind.Target, at, b.Def.Color, BomberBlast, flight, Sfx.None);
        }

        void BomberExplode(Enemy e)
        {
            foreach (var p in Players.Values)
            {
                if (!Hittable(p) || p.Pos.FartherThan(e.Pos, BomberBlast + p.Def.HitR))
                    continue;
                if ((p.ParryActive || p.BbBrace) && ParryContact(p, e, BomberDamage))
                    continue;  // a raised guard facing the blast takes it
                Damage(p, BomberDamage, e.Def.Name);
            }
            BroadcastFx(FxKind.Boom, e.Pos, e.Def.Color, BomberBlast, 0.35f, Sfx.Explode);
            e.LastHitBy = 0;  // no kill credit for blowing itself up
            e.Hp = 0f;
        }

        static V2 KeepDistance(V2 dir, float dist, float want)
        {
            if (dist > want + 40f) return dir;
            if (dist < want - 40f) return -dir;
            return V2.Zero;
        }

        void MoveEnemy(Enemy e, V2 tpos, float dt)
        {
            V2 start = e.Pos;
            e.Ferrying = e.FerryRun = false;  // (LayoutDir sets them: Ferries.cs)
            V2 to = tpos - e.Pos;
            float dist = to.Length;
            V2 dir = dist > 0.01f ? to / dist : V2.Zero;
            V2 straight = dir;
            if (dist > 0.01f && !e.Def.IsBoss && LayoutOn)
                dir = LayoutDir(e, tpos, dir);  // round a wall that's in the way (LayoutRules.cs)
            if (IsHost && dist > 0.01f && !e.Def.IsBoss && Props.Count > 0)
                dir = PropDir(e, dir, PropReach(e, dir, straight, dist));  // round crates and barrels if there's a way; shove them if not (Props.cs)
            SpreadStrafe(e, dir);  // a shooter strafes away from the ones beside it, round its player (EnemySpacing.cs)
            V2 v = V2.Zero;
            float speed = e.Speed * BruteSpeedMult(e), walk = speed;  // Brutes enrage as they are shot (BruteEnrage.cs)
            var brain = BrainOf(e.Type);
            if (brain != null && brain.Move != null)
                v = brain.Move.Move(this, e, tpos, dir, dist, dt, ref speed);  // Brain.cs
            else
            {
                switch (e.Type)
                {
                    case EnemyType.Warden:
                        v = WardenMove(e, tpos, ref speed);  // Warden.cs
                        break;
                    case EnemyType.HiveQueen:
                        v = QueenMove(e, tpos, ref speed);  // Queen.cs
                        break;
                    case EnemyType.ReaperOfDusk:
                    case EnemyType.ReaperOfDawn:
                        v = ReaperMove(e, tpos, ref speed);  // Reapers.cs
                        break;
                    case EnemyType.DualReaper:
                        v = DualMove(e, tpos, ref speed);  // Reapers.cs
                        break;
                }
                if (IsLateGame(e.Type))
                    v = LateMove(e, tpos, dir, dist, dt, ref speed);
            }
            bool lured = e.Lured && speed <= 1.5f * walk && !ThugRushing(e);  // (one in mid-leap finishes it first)
            bool charging = speed > 1.5f * walk || ThugRushing(e);  // a dash or a leap: it carries on past you
            if (RoomsOn && !e.Def.IsBoss && !e.Def.Melee && e.Home < 0 && dist > 0.01f && (SegBlocked(ActiveLayout, e.Pos, tpos, 4f) || LowWallCuts(e.Pos, tpos)))
                v = dir;  // the Rooms map: a shooter with a wall between it and you comes round (steered) instead of holding its distance behind the wall
            V2 squadV = SquadMove(e, tpos, dir, v);  // squads keep together (Variety.cs)
            v = squadV.X == v.X && squadV.Y == v.Y ? SpaceMove(e, v) : squadV;  // personal space, unless a squad is placing it (EnemySpacing.cs)
            if (lured)
            {
                v = dir;  // straight at the Decoy Dummy, whatever distance it keeps from a player (DecoyDummy.cs)
                speed = Math.Max(speed, walk) * DecoyRush;
            }
            if (e.Type == EnemyType.Worker)
                speed *= WorkerPackSpeed(e);  // a crowd of Workers runs faster (HiveBees.cs)
            if (HasTrait(e, EliteTrait.Hasted))
                speed *= HasteMult;
            // A Security Guard keeps its side on its own timer (SecurityGuard.cs); Debris keeps its spiral's side, a Pulsar its sweep's
            // (Infall.cs) (the roll still happens, keeping the RNG sequence).
            if (rng.NextDouble() < dt * 0.3 && StrafeFree(e) && !SpreadSteers(e))  // (a shooter spreading out keeps its side: EnemySpacing.cs)
                e.Strafe = -e.Strafe;
            if (StomperPlanted(e))
                speed = 0f;  // a Stomper stands still while its foot is up (QuarryFaction.cs)
            if (DancerBusy(e) || GallantBusy(e) || HarlequinBusy(e) || MummerMasked(e) || e.Type == EnemyType.MummerCopy)
                speed = 0f;  // (a Mummer and its copies are carried round you while masked)  // a Blade Dancer's lunge moves it itself (CourtFaction.cs)
            if (LarderPlanted(e))
                speed = 0f;  // a Butcher chopping, a Gulper breathing in (LarderFaction.cs)
            speed *= GuardPace(e, tpos);  // a Guard at its string, or at arm's length (GuardSwing.cs)
            if (ThugRushing(e))
            {
                v = V2.FromAngle(e.Facing);  // a Thug's charge (ThugPunch.cs)
                speed = ThugChargeSpeed;
            }
            else
                speed *= ThugRushMult(e);  // just after one
            if (speed > 0f && speed < BridgeRun && (e.FerryRun || OnCrumbling(e.Pos)))
                speed = BridgeRun;  // it runs over a crumbling or retracting bridge, before it goes (Bridges.cs, Ferries.cs)
            if (e.SlowT > 0f && !Heavy(e))
                speed *= e.SlowMult;
            else if (e.WadeT > 0f)
                speed *= e.WadeMult;  // Heavy enemies and bosses ignore the usual slow, but not a Bloodbath (Bloodbath.cs)
            if (e.FoamT > 0f)
                speed *= FoamEnemySlow;  // pressed against Hazard Foam (HazardFoam.cs)
            V2 step = v.LimitLength(1f) * speed * dt;
            // Walking at its spot (a zombie weaves a little), it stops there: stepping past it, it would turn round and come back, every tick, on top of you.
            if (!e.Def.IsBoss && !charging && dist > 0.01f && step.LengthSq > dist * dist && step.Dot(straight) > 0.85f * step.Length)
                step = to;
            e.Pos += step;
            e.Pos = ClampToArena(e.Pos, e.Radius);
            if (IsHost && Props.Count > 0 && !e.Def.IsBoss)
                ShoveProps(e.Pos, e.Radius * 0.8f, PushEnemy, dt, 0f, V2.Zero);  // they shove crates and barrels, very slowly (Props.cs)
            if (LayoutOn && !e.Def.IsBoss)
                e.Pos = OneWayStep(start, e.Pos, e.Radius * 0.8f);  // a One-way piece's doors hold them too (OneWayDoors.cs)
            if ((Props.Count > 0 || LayoutOn) && !e.Def.IsBoss)
                e.Pos = PushOutOfProps(e.Pos, e.Radius * 0.8f);  // they walk round crates and barrels (Props.cs)
        }

        /// Behaviour that isn't just "shoot when the timer runs out".
        void Special(Enemy e, V2 tpos, float dt)
        {
            if (IsLateGame(e.Type) && BrainOf(e.Type) == null)
            {
                LateSpecial(e, tpos, dt);  // the late bosses (late-game enemies have brains: LateGame.cs)
                return;
            }
            var brain = BrainOf(e.Type);
            if (brain != null && brain.Special != null)
                brain.Special.Tick(this, e, tpos, dt);  // Brain.cs
            else switch (e.Type)
            {
                case EnemyType.Warden:
                    WardenSpecial(e, tpos, dt);  // Warden.cs: its phases, turns, searchlight, gates and riot
                    break;
                case EnemyType.ReaperOfDusk:
                case EnemyType.ReaperOfDawn:
                {
                    // Soul Bond: whichever Reaper is clearly more hurt is immune until you even them out (Twilight only).
                    var other = OtherTwin(e);
                    if (other == null || e.Phase == 1 || (Reapers != null && Reapers.Stage != ReaperStage.Twilight))
                        break;
                    float gap = other.Hp / other.MaxHp - e.Hp / e.MaxHp;
                    if (e.Phase == 0 && gap > SoulBondGap)
                        e.Phase = 2;
                    else if (e.Phase == 2 && gap < SoulBondRelease)
                        e.Phase = 0;
                    break;
                }
                case EnemyType.HiveQueen:
                    QueenSpecial(e, tpos, dt);  // Queen.cs: her phases and turns
                    break;
                case EnemyType.Singularity:
                    SingularitySpecial(e, dt);  // Singularity.cs
                    break;
            }
        }

        void EnemyFire(Enemy e, V2 tpos)
        {
            float aim = (tpos - e.Pos).Angle;
            var brain = BrainOf(e.Type);
            if (brain != null && brain.Fire != null)
            {
                brain.Fire.Fire(this, e, tpos, aim);  // Brain.cs (first: a challenge room's enemy fires its own way before the melee rule)
                return;
            }
            if (IsLateGame(e.Type) && BrainOf(e.Type) == null)
            {
                LateFire(e, tpos, aim);  // the late bosses
                return;
            }
            if (e.Def.Melee)
            {
                e.FireT = 99f;  // melee enemies don't shoot
                return;
            }
            switch (e.Type)
            {
                case EnemyType.Warden:
                    WardenFire(e, tpos);  // Warden.cs
                    break;
                case EnemyType.HiveQueen:
                    QueenFire(e, tpos);  // Queen.cs
                    break;
                case EnemyType.ReaperOfDusk:
                case EnemyType.ReaperOfDawn:
                    ReaperFire(e, tpos);  // Reapers.cs
                    break;
                case EnemyType.DualReaper:
                    e.FireT = 0.2f;  // its lasers and scythes are timed by the fight (Reapers.cs)
                    break;
                case EnemyType.Singularity:
                    SingularityFire(e, aim);  // Singularity.cs
                    break;
            }
        }

        void EnemyShot(Enemy e, float ang, float speed, byte kind, float angVel = 0f)
        {
            V2 dir = V2.FromAngle(ang);
            var b = SpawnBullet(kind, e.Pos + dir * e.Radius, dir * speed, angVel, 8f, Defs.BulletDamage(kind), 0, e.Def.IsBoss);
            b.Source = e.Type;
            b.Shooter = e.Id;  // (the Juggernaut Suit's flak finds its way back by this)
            b.Look = b.Sent.Look = LookFor(e, ang, angVel);  // a dart, a crescent or round (Readability.cs)
            NoteVolley(e, b);  // a ring or a spray stays round all the way round
        }

        /// A ring of n evenly spaced shots, the first at `offset` (the enemy-side Combat.SpawnRing), fired in order.
        void EnemyRing(Enemy e, int n, float offset, float speed, byte kind, float angVel = 0f)
        {
            for (int i = 0; i < n; i++)
                EnemyShot(e, offset + MathX.Tau * i / n, speed, kind, angVel);
        }

        /// The same ring with a gap: no shot within `gapHalf` of `gapAt` (and of the opposite side too, with `twin`).
        void EnemyRing(Enemy e, int n, float offset, float speed, byte kind, float gapAt, float gapHalf, bool twin = false)
        {
            for (int i = 0; i < n; i++)
            {
                float a = offset + MathX.Tau * i / n;
                if (MathX.AngleWithin(a, gapAt, gapHalf) || twin && MathX.AngleWithin(a, gapAt + MathX.Pi, gapHalf))
                    continue;
                EnemyShot(e, a, speed, kind);
            }
        }

        /// n directions, each a streak of `layers` shots, `speedStep` faster one after another (a nested ring).
        void EnemyRingLayers(Enemy e, int n, float offset, float speed, float speedStep, int layers, byte kind)
        {
            for (int i = 0; i < n; i++)
                for (int k = 0; k < layers; k++)
                    EnemyShot(e, offset + MathX.Tau * i / n, speed + k * speedStep, kind);
        }

        /// Death side effects. Returns true when this kill earns the boss rewards
        /// (rerolls and the big orb drop).
        bool OnEnemyKilled(Enemy e)
        {
            if (InRoom)
                RoomKilled(e);  // the kill rush's count, a shadow gone (Challenges.cs)
            VarietyKilled(e);  // Volatile, Splitting (Variety.cs)
            ReaperCultKilled(e);  // a Bound Wraith's partner channels it back (ReaperFaction.cs)
            if (e.Type == EnemyType.Warden)
            {
                ClearRioters();  // the riot's over (Warden.cs)
                ClearGuards();
                ClearWardenShields(e);  // WardenFaction.cs
            }
            if (e.Type == EnemyType.HiveQueen)
                ClearQueenAdds(e);
            if (e.Type == EnemyType.Collapsar)
                CollapsarDied(e);  // a short pull, then a ring (Infall.cs)
            if (e.Type == EnemyType.ReaperPillar)
                PillarFell(e);  // leaves a hole (Reapers.cs)
            if (e.Type == EnemyType.DualReaper)
                ClearPillars();  // her eggs, bombers and drones go with her (Queen.cs)
            if (e.Type == EnemyType.Singularity)
                foreach (var o in Enemies.Values)
                    if (o.Type == EnemyType.GravityWell || o.Type == EnemyType.CageWell || o.Type == EnemyType.SingularityShard)
                        o.Hp = 0f;  // its wells and shards collapse with it
            if (e.Type == EnemyType.StormHerald)
                foreach (var o in Enemies.Values)
                    if (o.Type == EnemyType.BallLightning)
                        o.Hp = 0f;  // the storm breaks
            if (e.Type == EnemyType.Devourer)
            {
                ReleaseSwallowed(e);  // whoever's inside comes out (Devourer.cs)
                foreach (var o in Enemies.Values)
                    if (o.Type == EnemyType.Morsel)
                        o.Hp = 0f;
            }
            if (!e.Def.IsBoss)
                return false;

            if (IsTwin(e.Type))
            {
                Enemy other = null;
                foreach (var o in Enemies.Values)
                    if (IsTwin(o.Type) && o.Id != e.Id && o.Hp > 0f)
                        other = o;
                if (other != null && !ReapersJoined)
                {
                    // The survivor enrages; kill it before the timer runs out or this one comes back.
                    other.Phase = 1;
                    twinPending = true;
                    TwinReviveT = TwinReviveTime;
                    deadTwinType = e.Type;
                    deadTwinPos = e.Pos;
                    deadTwinMaxHp = e.MaxHp;
                    DoLog(e.Def.Name + " fell; " + other.Def.Name + " enrages");
                    return false;
                }
                twinPending = false;
                TwinReviveT = 0f;
            }
            if (bossRewarded)
                return false;
            bossRewarded = true;
            var bossKey = IsReaper(e.Type) ? EnemyType.ReaperOfDusk : e.Type;
            foreach (var p in Players.Values)
            {
                p.Rerolls += BossRerolls + p.Stats.BossRerolls;  // (Reroll Cache adds to it)
                p.LegendaryQueue.Add(bossKey);  // picked at the end of the wave
                p.PendingLegendary = p.LegendaryQueue.Count;
                if (BossCardPicks)
                    p.PendingCards++;           // then a card pick (BossCards.cs; mods are sold at the Arms Dealer)
                else if (Upgrades.ModOffer(OfferFor(p)) != null)
                    p.PendingMods++;            // then a weapon mod, if any comes from bosses (none today: the Arms Dealer and chests, Docs/CardKinds.md)
            }
            DoLog(e.Def.Name + " defeated: everyone gets " + BossRerolls + "+ rerolls");
            return true;
        }
    }
}
