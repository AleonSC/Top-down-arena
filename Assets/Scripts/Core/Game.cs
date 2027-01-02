using System;
using System.Collections.Generic;
using System.IO;

namespace Arena
{
    /// The match. The host simulates enemies, bullets, damage, XP and waves; every
    /// peer moves its own player locally and renders the shared state.
    ///
    /// Network traffic:
    ///   client -> host  Input (every tick: position/aim/firing), Ability, Pick
    ///   host -> all     Spawn / Remove (bullets fly deterministically, so only
    ///                   spawns and hits are sent), Snapshot (20 Hz: players,
    ///                   enemies, turrets and wave state), Upgrades (a player's
    ///                   picks, after each pick), Fx, ClearEnemyBullets
    ///
    /// This file: the match's state, the frame loop and the host's tick. In Match/: GameStart.cs (start, end, leaving), PlayerPicks.cs
    /// (stats, slots, XP, card offers), LocalControl.cs (your own player each tick), PlayerTick.cs (the host's tick of every player).
    /// An older comment that says "Game.cs" may mean one of those.
    public partial class Game
    {
        public const float Width = 1600f, Height = 900f;
        public static readonly V2 ArenaMid = new V2(Width / 2f, Height / 2f);  // the arena's centre

        const int SnapshotEvery = 3;  // ticks
        float shoveT;
        V2 shoveDir;

        readonly Session session;
        readonly Random rng = NewRng();

        // Tests (Tools/SimTest) can make every game's random rolls repeatable: SeedForTests gives each game
        // made after it a seed drawn from one sequence. The real game never calls it, so it stays random.
        static Random testSeeds;
        static int sideRoot, sideCount;

        public static void SeedForTests(int seed)
        {
            testSeeds = new Random(seed);
            sideRoot = seed;
            sideCount = 0;
        }

        static Random NewRng() => testSeeds != null ? new Random(testSeeds.Next()) : new Random();

        /// A Random for rolls kept off a game's rng (asking that would shift every other random choice of the run):
        /// the Expanding map's seed, the Warden's orbs, the party bots' picks. Fresh in the real game; under
        /// SeedForTests the n-th one made is the same every run, from its own sequence so no game's seed moves.
        public static Random NewSideRandom()
        {
            if (testSeeds == null)
                return new Random();
            uint h = (uint)sideRoot * 2654435761u ^ (uint)(++sideCount) * 40503u;
            h ^= h >> 15; h *= 2246822519u; h ^= h >> 13;
            return new Random((int)(h & 0x7fffffff));
        }

        readonly Random sideRng = NewSideRandom();  // this game's side rolls (NewSideRandom)

        public bool Running;
        public MatchState State = MatchState.Idle;
        public int Wave, Remaining, Score;
        public float StateTimer;

        public readonly PlayerMap Players = new PlayerMap();  // in id order (PlayerMap.cs: a foreach makes no garbage)
        public readonly Dictionary<int, Enemy> Enemies = new Dictionary<int, Enemy>();
        public readonly Dictionary<int, Bullet> Bullets = new Dictionary<int, Bullet>();
        public readonly Dictionary<int, Minion> Minions = new Dictionary<int, Minion>();
        public readonly Dictionary<int, Orb> Orbs = new Dictionary<int, Orb>();
        public readonly Dictionary<int, Zone> Zones = new Dictionary<int, Zone>();
        public readonly List<Effect> Effects = new List<Effect>();
        public readonly List<SoundCue> Sounds = new List<SoundCue>();  // drained by the front end each frame

        public float DashT, AnimT;
        float dashSpeed = DashSpeed, dashWait;  // (dashWait: still saluting, the dash to come)
        public V2 DashDir = new V2(1f, 0f);
        readonly bool[] abilityWasDown = new bool[Upgrades.SlotCount];
        bool awaitingPick;  // client sent a pick; ignore offers until the host confirms it
        int rerollsAtRequest = -1;  // client sent a reroll; block picks until new cards arrive

        public bool RerollPending => rerollsAtRequest >= 0;

        public bool Bot;  // drive the local player automatically (testing)
        V2 iceVel;        // your walking velocity: eased (WalkStartTime/WalkStopTime/WalkCoastTime), and sliding on the Frozen Lake path (Paths.cs)
        public bool HoldParry;  // keep the parry up (testing)

        /// Round trip to the host in milliseconds (0 when you're the host), measured four times a second (Game.PingEvery).
        public float PingMs;
        readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
        float pingT;

        /// The direction of your most recent shot, as the host fired it (the aim test checks it).
        public int LastShotId;
        public float LastShotAngle;
        long lastShotTicks;

        /// Keep the shot from the newest volley that's closest to where you're aiming (spreads fire several).
        void NoteShot(Bullet b)
        {
            var me = Me;
            if (me == null)
                return;
            float off = Math.Abs(MathX.WrapPi(b.Vel.Angle - me.Aim));
            float prevOff = Math.Abs(MathX.WrapPi(LastShotAngle - me.Aim));
            bool newVolley = clock.ElapsedTicks - lastShotTicks > System.Diagnostics.Stopwatch.Frequency / 25;
            if (newVolley || off < prevOff)
            {
                LastShotId = b.Id;
                LastShotAngle = b.Vel.Angle;
            }
            lastShotTicks = clock.ElapsedTicks;
        }

        public Action<Player, float, string> DamageEvent;  // host: every hit a player takes (Boss Lab)
        public bool BotRerolls = true;
        int botRerolledAt = -1;
        public Action<string> Log;
        float botT;

        // Previous values, to raise sounds when things change.
        MatchState lastState;
        readonly Dictionary<int, bool> lastDowned = new Dictionary<int, bool>();
        readonly Dictionary<int, int> lastLevel = new Dictionary<int, int>();
        float lastMyHp;

        // Host-only simulation state.
        int nextBulletId = 1, nextEnemyId = 1, nextMinionId = 1, nextOrbId = 1, nextZoneId = 1, tick;
        readonly List<EnemyType> spawnQueue = new List<EnemyType>();
        float spawnTimer;
        // Bullets spawned this tick, recorded as they were at spawn time (the host
        // moves them once before the batch is sent).
        readonly List<Bullet> pendingSpawns = new List<Bullet>();
        readonly List<int> pendingRemoved = new List<int>();

        public Game(Session session)
        {
            this.session = session;
        }

        public int MyId => session.MyId;
        bool IsHost => session.IsHost;

        public Player Me
        {
            get
            {
                Player p;
                Players.TryGetValue(MyId, out p);
                return p;
            }
        }


        float Rand(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        float RandAngle() => Rand(0f, MathX.Tau);           // a random heading
        V2 RandDir() => V2.FromAngle(Rand(0f, MathX.Tau));  // a random unit direction

        // --- Frame loop --------------------------------------------------------

        /// Fixed-rate simulation step (60 Hz).
        /// Your position before the last tick. The game ticks 60 times a second but the screen draws faster, so drawing you
        /// at the tick's position steps you forward in jumps while the camera eases smoothly: you rock back and forth on the
        /// screen (worst in a sprint). The app draws you between the two ticks instead (InterpolateMe, owner Dec 2).
        public V2 MeTickFrom;

        /// Once a frame, after Update (which puts your Disp back on your Pos) and before drawing: your shown position `frac` of the way from the last tick's start to its end
        /// (a jump, a teleport or a respawn snaps). Your game's own; nothing reads it but the look and the camera.
        public void InterpolateMe(float frac)
        {
            TickFrac = frac >= 0f && frac <= 1f ? frac : 1f;
            var me = Me;
            if (me == null || !Running || Paused || me.Downed)
                return;
            if (!(frac >= 0f && frac <= 1f))
                frac = 1f;  // (no tick timing yet, or a stalled frame: the tick's end)
            V2 step = me.Pos - MeTickFrom;
            me.Disp = step.LengthSq > MeSnapDist * MeSnapDist ? me.Pos : MeTickFrom + step * frac;
        }

        /// This frame's place between the last two ticks (0-1; 1 when nothing says): what draws ticked motion eases by it (HeartFlailLook.cs).
        public float TickFrac { get; private set; } = 1f;

        const float MeSnapDist = 60f;  // a tick's move this long is a jump, not a walk (a sprint moves about 10 px a tick, a Dodge 15)

        public void FixedStep(float dt, PlayerInput input)
        {
            TickLag(dt);  // the lag chart (LagNet.cs)
            if (!Running)
                return;
            if (Paused)
            {
                // Frozen: the host keeps sending snapshots so clients stay up to date.
                if (IsHost && ++tick % SnapshotEvery == 0)
                    SendSnapshot();
                return;
            }
            if (BreachWarnOn)
                input = new PlayerInput { AimAt = input.AimAt };  // the breach warning: everyone stands still while the cameras tour (Breaches.cs)
            if (Me != null)
                MeTickFrom = Me.Pos;  // (where you were before this tick: the screen draws you between the two, InterpolateMe)
            LocalControl(dt, input);
            TickTutorial(dt, input);  // the first-run tutorial's prompts (Tutorial.cs)
            if (Bot)
                botTouched = true;  // the bot played: this run doesn't count for your profile (RunSaves.cs)
            if (!IsHost && (pingT -= dt) <= 0f)
            {
                pingT = PingEvery;
                var pw = Proto.Begin(Msg.Ping);
                pw.Write(clock.ElapsedTicks);
                pw.Write((ushort)Math.Min(65535f, Math.Max(0f, (float)Math.Round(PingMs))));  // for the host to share (LagNet.cs)
                session.SendToHost(Proto.End(pw));
            }
            NoteBuffRooms();  // BuffRooms.cs
            NoteDuelBetweenWaves();  // GatekeeperRoom.cs (every game: enemies and kits fight in a duel between waves, or with woken sleepers)
            StaleEnemyIndex();  // EnemyIndex.cs: regather the enemies by type this tick
            StepRouteBuild();  // LayoutRules.cs: a new map's corner graph, a slice a tick
            SyncShiftClock();  // ShiftingWalls.cs: sight asks the world's shifting walls at the traps' clock
            TickWiring(dt);    // Wiring.cs: pressure plates power their wires, wired doors swing
            TickBuildSync(dt);    // BuildSync.cs: the Cell Editor mode's live edits
            TickBuildCursors(dt); // BuildCursors.cs: everyone's pointer in the Cell Editor mode
            if (IsHost)
            {
                hostClock += dt;  // (every host tick, whatever the state: Dodge.cs times clients' dodges by it)
                if (State == MatchState.Fighting || State == MatchState.Intermission)
                    RunTime += dt;
                HostTick(dt);
            }
            else
            {
                MoveBullets(dt * WorldRate);  // (a perfect parry slows every shot on every screen: Parry.cs)
                if (worldSlowSoon)
                    StartWorldSlow();
                worldSlowSoon = false;
                TickHeartFlailLook(dt);  // HeartFlail.cs
                tick++;
                if (tick % 120 == 0 && Log != null)  // (no formatting when nothing reads it)
                    DoLog(string.Format("wave {0} state {1} enemies {2} bullets {3} hp {4}", Wave, State, Enemies.Count, Bullets.Count, HpSummary()));
            }
            WorldSlowT = Math.Max(0f, WorldSlowT - dt);  // Parry.cs
            AgePatches(dt);  // Paths.cs (every game, so the floors look the same everywhere)
            TickLayout(dt);  // LayoutRules.cs (every game: a joiner's walls fade in off this clock, or they stay invisible)
            TickRunTimeline(dt);  // RunTimeline.cs (every game: the Recent runs graphs)
            TickArenaRules(dt);
            foreach (var e in Enemies.Values)
                if (e.Type == EnemyType.Thug)
                    HoldUp(e);  // the Rioter it's lifting (ThugToss.cs), before anyone falls
            foreach (var e in Enemies.Values)
            {
                // Heat: full after about 0.4 s of steady hits, gone about 0.5 s after they stop (drawing only).
                e.FlashHeat = e.Flash > 0f ? Math.Min(1f, e.FlashHeat + dt * FlashHeatUp) : Math.Max(0f, e.FlashHeat - dt * FlashHeatDown);
                e.Flash = Math.Max(0f, e.Flash - dt);
                TickAir(e, dt * WorldRate);  // Launch.cs
                TickTossed(e);  // ThugToss.cs
            }
            foreach (var p in Players.Values)
            {
                p.Flash = Math.Max(0f, p.Flash - dt);
                p.LevelFlash = Math.Max(0f, p.LevelFlash - dt);
            }
        }

        /// Per-frame visual update: smoothing, effects and sound cues.
        public void Update(float dt)
        {
            if (!Running)
                return;
            AnimT += dt;
            TickShopNotices(dt);
            TickExpansion(dt);     // a bot player's vote (ExpansionGame.cs)
            TickHuntMapView(dt);   // the hunt map's vote timer on a client, a bot's vote (HuntMapGame.cs)
            TickKeepsakeView(dt);  // the keepsake vote's timer on a client, a bot's vote (MapReset.cs)
            TickGates(dt);         // the shutter gates' clocks (Gates.cs)
            UpdatePropView(dt);    // crates, barrels, chests and their items (Props.cs)
            UpdateHiveView(dt);    // HiveCenser.cs: the swarms and pour points easing on screen
            UpdateWardenView(dt);  // Warden.cs
            UpdateHoldingCellView(dt);  // HoldingCell.cs
            UpdateDrillView(dt);   // DrillGame.cs: a client's drill clocks and walls, and its own finish
            UpdateSingView(dt);    // Singularity.cs
            UpdateHeraldView(dt);  // Herald.cs
            UpdateEclipseView(dt); // Eclipse.cs
            UpdateDevourView(dt);  // Devourer.cs
            UpdateDogmaView(dt);   // DragonsDogma.cs: the dragon's trail on screen
            if (IsHost)
                LetGoOfSwallowed();  // Devourer.cs
            UpdateDuelView(dt);    // Duelist.cs
            UpdateLichView(dt);    // Lich.cs
            UpdateColossusView(dt);  // Colossus.cs
            UpdateStompRings(dt);    // Stompers' rings (QuarryFaction.cs)
            UpdateCourt(dt);         // Parriers' parried shots (CourtFaction.cs)
            UpdateQueenView(dt);   // Queen.cs
            UpdateReaperView(dt);  // Reapers.cs
            StepLightDisplay(dt);  // Searchlights (Stun.cs)
            StepFtBallDisplay(dt);     // stream weapons' balls (FlameStream.cs)
            foreach (var p in Players.Values)
                p.StunT = Math.Max(0f, p.StunT - dt);
            foreach (var p in Players.Values)
            {
                p.WarpT = Math.Max(0f, p.WarpT - dt);  // (BossBeam.cs)
                p.PvpSlowT = Math.Max(0f, p.PvpSlowT - dt);  // (Pvp.cs)
            }
            float k = 1f - (float)Math.Exp(-18.0 * dt);
            foreach (var p in Players.Values)
                // Snap instead of sliding across the screen when the player wraps around an edge.
                p.Disp = p.Id == MyId || Math.Abs(p.Disp.X - p.Pos.X) > Width / 2f || Math.Abs(p.Disp.Y - p.Pos.Y) > Height / 2f
                    ? p.Pos : V2.Lerp(p.Disp, p.Pos, k);
            if (!IsHost)
                NetSmoothEnemies(dt);  // a guest: each enemy between the snapshots either side of its render clock (NetSmooth.cs)
            foreach (var e in Enemies.Values)
            {
                if (IsHost)
                    e.Disp = e.Disp.FartherThan(e.Pos, 600f) ? e.Pos : V2.Lerp(e.Disp, e.Pos, k);  // (a jump through a Rooms portal: snap, don't slide)
                if (IsSwordsman(e.Type) || IsSecurity(e.Type) || IsInfall(e.Type) || IsPenumbral(e.Type) || IsSquall(e.Type))  // (the Security Guard's, the Infall's and the Court's looks are timed the same way)
                {
                    if (e.Phase != e.SeenPhase)
                    {
                        e.SeenPhase = e.Phase;
                        e.SeenT = 0f;
                    }
                    else
                        e.SeenT += dt;  // clients only get PhaseT every snapshot, so the swing is timed from here
                }
            }
            PsPinDisp();  // a possessed enemy is drawn where its player stands (Possess.cs)
            if (!Paused)  // (silent while paused: the bite and step timers would keep firing)
                UpdateMeleeSounds(dt);  // the melee rushers' cues, quieter with distance (MeleeSounds.cs)
            foreach (var o in Orbs.Values)
                o.Disp = IsHost ? o.Pos : V2.Lerp(o.Disp, o.Pos, k);
            foreach (var c in Coins.Values)
                c.Disp = IsHost ? c.Pos : V2.Lerp(c.Disp, c.Pos, k);
            foreach (var g in Gadgets.Values)
                g.Disp = IsHost || g.Flying ? g.Pos : V2.Lerp(g.Disp, g.Pos, k);
            foreach (var m in Minions.Values)
                m.Disp = IsHost ? m.Pos : V2.Lerp(m.Disp, m.Pos, k);
            BreachAge += dt;
            // One compacting pass that keeps the order (RemoveAt shifted the list once per expiry). Effects are not
            // pooled: the looks keep references across frames and test them with Effects.Contains.
            int keep = 0;
            for (int i = 0; i < Effects.Count; i++)
            {
                var fx = Effects[i];
                fx.T += dt;
                if (fx.T < fx.Dur)
                    Effects[keep++] = fx;
            }
            if (keep < Effects.Count)
                Effects.RemoveRange(keep, Effects.Count - keep);

            if (State != lastState)
            {
                if (State == MatchState.Fighting)
                {
                    Sounds.Add(Sfx.WaveStart);
                    BreachAge = 0f;  // this wave's breaches open (Breaches.cs)
                }
                else if (State == MatchState.Intermission && lastState == MatchState.Fighting)
                    Sounds.Add(Sfx.WaveClear);
                else if (State == MatchState.GameOver)
                    Sounds.Add(Sfx.GameOver);
                else if (State == MatchState.Victory)
                    Sounds.Add(Sfx.Victory);
                lastState = State;
            }
            foreach (var p in Players.Values)
            {
                bool wasDown;
                if (lastDowned.TryGetValue(p.Id, out wasDown) && wasDown != p.Downed)
                    Sounds.Add(p.Downed ? Sfx.Downed : Sfx.Revive);
                lastDowned[p.Id] = p.Downed;
                int lvl;
                if (lastLevel.TryGetValue(p.Id, out lvl) && p.Level > lvl)
                {
                    p.LevelFlash = 1.5f;
                    if (p.Id == MyId)
                        Sounds.Add(Sfx.LevelUp);
                }
                lastLevel[p.Id] = p.Level;
            }
            var me = Me;
            if (me != null)
            {
                if (me.Hp < lastMyHp - 0.5f && !me.Downed)
                    Sounds.Add(Sfx.Hurt);
                lastMyHp = me.Hp;
            }
        }

        // --- Host simulation ---------------------------------------------------

        void HostTick(float dt)
        {
            tickDt = dt;
            TickLiveStats(dt);  // RunStats.cs
            TickPlayers(dt);
            TickKnights(dt);  // Knight.cs
            TickDives(dt);    // Royal Dive landings (RoyalDive.cs)
            TickScytheClock(dt);  // Twin Scythes' cut timers (ReaperLoot.cs)
            foreach (var tick in Classes.TickHooks)  // each class's KitDef.Tick: TickNinjas (Ninja.cs), TickHemomancers (Hemomancer.cs)
                tick(this, dt);
            TickTsunami(dt);  // Tsunami.cs: waves rolling out
            TickHolyCross(dt);  // Consecrate.cs: Holy Crosses flying
            TickCavalry(dt);    // CavalryCall.cs: lancers riding
            TickVolleys(dt);    // WarhornVolley.cs: the arrows' front crossing the field
            TickCannons(dt);    // CannonCall.cs: the iron balls dropping on their marks
            TickOrbitals(dt);   // OrbitalLaser.cs: the beam's kills and the scorch
            TickChalices(dt);  // ChaliceOfLife.cs: players drinking from the Healer Knight's chalice
            TickLanceRain(dt);  // HolyLanceRain.cs: the spears falling, landing and their glows healing
            TickAirstrikes(dt);  // Airstrike.cs: jets bombing their lanes, the lanes burning
            TickIceArmor(dt);   // IceArmor.cs: its time, and the burst as it ends
            TickJugg(dt);       // JuggernautSuit.cs: the suit's time, and taking it off
            TickTanks(dt);      // LiteralTank.cs: the tank's time, running enemies over, getting out
            TickRocketLaunchers(dt);  // RocketDrop.cs: the launcher's time, dropping the tube
            TickFoamSprayers(dt);  // HazardFoam.cs: the sprayer's time and tank, taking it off
            TickSoldierCallings(dt);  // SoldierCallings.cs: the shoulder mounts, Defib revives
            TickHorseRiders(dt);  // TrojanHorse.cs: riders of a horse that's gone, Sally Forth's time
            TickArmadillo(dt);  // IronArmadillo.cs: the ball's time, its speed and hits, the uncurl slam
            TickColossus(dt);   // StoneColossus.cs: the golem's time, feet, slams and crumbling boulders
            TickGolem(dt);      // BloodGolem.cs: the gather, the golem's swings, shedding, clots and collapse
            TickSacrifice(dt);  // SacrificialRitual.cs: the rite, the death, the spirit's clock and the return
            TickSpirit(dt);     // SpiritAvatar.cs: the spirit's time, Moon Cleaves and swallowed shots
            TickGaleWalls(dt);  // GaleWall.cs: lenses run down and unleash
            TickSanctumGlass(dt);  // SanctumGlass.cs: panes run down and shatter, motes land and heal
            TickWaterWards(dt);    // WaterWard.cs: the drops circle, land, spread and splash
            TickHarvest(dt);    // CrimsonHarvest.cs: blood torn out, the ball held and thrown
            TickBloodFreeze(dt);  // BloodFreeze.cs: the shockwave freezing what it reaches
            TickShockwaves(dt);   // Shockwave.cs: the Shockwave ability's wave running out
            TickNovas(dt);        // Starburst.cs: its spins
            TickTasers(dt);       // CardMoves.cs: the Stun Gun's switch
            TickRoars(dt);   // Roar.cs: the Tank Soldier's breath drawn, then the Iron Lion's waves
            TickShocks(dt);   // StormHammer.cs: electrified enemies
            TickIonTrails(dt);  // Railgun.cs: its charged paths
            string tickSrc = CreditTo("weapon");  // (these are the weapons' own systems: the session recording credits them)
            TickShardSpin(dt);  // IceShards.cs: Ice Shards' Alt, the orbit spun into a contact ring
            TickOrbiters(dt);  // IceShards.cs: shards launching
            TickTwinBlades(dt);  // TwinBlades.cs: the chain forgetting its place, Twin Fang's sabres flying
            TickLightbringer(dt);  // Lightbringer.cs: Mercy's wards fading, Searing Dawns bursting
            TickVowguard(dt);  // Vowguard.cs: steps, timed heals, thrown shields, walls of light
            TickHalberd(dt);  // Halberd.cs: the switch's cooldowns, Ground Rend's blow, Hook's pull
            TickAmmoKicks(dt);  // OutOfAmmo.cs: who the Boot or a Beanbag sent flying bowls others over
            TickBulwark(dt);  // BulwarkBarrier.cs: the Brace held or dropped, Repulse, Ram draining, thrown shields
            TickLance(dt);  // Lance.cs: Hook & Haul's cooldown and hooks landing
            TickGrapple(dt);  // the Grapple card's hooks landing (Grapple.cs)
            TickCenser(dt);      // Censer.cs: the chain forgetting its place, heals and incense coming due, Lifelines
            TickKatanaLater(dt);  // Katana.cs: the Katana's timed cuts, the Momentum Burst, the caltrops
            TickHammerThrows(dt);   // StormHammer.cs: throws leaving the hand, striking and coming back
            TickEmbolusRuns(dt);    // EmbolusSpears.cs: spears leaving the hands, striking, bursting and coming back
            TickHammerSlams(dt);    // StormHammer.cs: slams landing, their shockwaves and bolts
            TickStaff(dt);      // Quarterstaff.cs: the chain forgetting its place, Gathering Light draining
            TickScatter(dt);    // MendersBow.cs: the Mender's Bow's Alt cooling down
            TickBowWind(dt);    // MendersBow.cs: Focus arrows' wind shoving what they pass
            TickBallistaBolts(dt);  // Ballista.cs: its bolts knocking what they pass and the shots in their path
            dmgSrc = tickSrc;
            TickAirCannon(dt);  // AirCannon.cs: the Undertow pulling and draining its meter
            TickTwinRifle(dt);  // TwinBlowback.cs: Blowback's blast and rounds; all of it reset with the rifle put away
            TickBothBarrels(dt);  // BothBarrels.cs: the Double Barrel's Alt going off and cooling down; the gun reset when put away
            TickTankAlts(dt);   // TankAlts.cs: Shock Grenades, Land Mines
            TickFlakCannon(dt);  // FlakCannon.cs: Fire for Effect
            TickBeanbags(dt);   // RiotRepeater.cs
            TickMagDumps(dt);   // MagDump.cs
            TickWinterfall(dt);  // Winterfall.cs: the Frost Lance hurled, landing, coming home
            TickBallLobs(dt);   // BallLob.cs: lobbed Fireballs, Waterballs and Earthballs landing
            TickGrenades(dt);  // GrenadeLauncher.cs: skipping grenades, Danger Close, smoke clouds; the launcher refills when put away
            TickWindClashes(dt);  // WindClash.cs: Wind Clash's blows on their way, the switch's cooldowns
            TickArcBalls(dt);   // StaticShock.cs: Arc Cannon balls and bursts
            TickTessenRuns(dt);  // TwinTessen.cs: petals landing, the silks, the cranes and the great crane
            TickHeartDrops(dt);  // HeartFlail.cs: the Heart Flail's blood drops landing
            TickHive(dt);       // HiveCenser.cs: the Hive Censer's insects settling, swarms hunting and wrapping, chitin
            TickBloodBlast(dt);  // BloodBlast.cs: Blood Blast's returning blood
            TickTide(dt);       // BloodBlast.cs: Crimson Tides gathering and rolling out
            TickBearClaws(dt);  // BearTotem.cs: the Bear Totem's chain, the Bear Rush's guard and cooldown
            TickGoreMortar(dt);  // GoreMortar.cs: the Gore Mortar's shells loading, flying and landing
            TickLateAlts(dt);   // LateAlts.cs: the Alts of the weapons that had none
            TickFrostStrikes(dt);  // FrostLance.cs: the Frost Lance's chain, crystals and chill
            TickGreat(dt);      // Greatsword.cs: the chain forgetting its place, who's on the blade
            TickArcKnuckles(dt);  // ArcKnuckles.cs, ArcKnucklesChain.cs: the Chain Fist, coming down out of the air
            TickVines(dt);    // TreantRod.cs: its vine
            TickHealerKit(dt);   // KitWeapons.cs: Torii Gates, seeded enemies
            TickNimbus(dt);      // Nimbus.cs: rain under each cloud heals allies in it
            TickChalk(dt);       // SpiritChalk.cs: the Spirit Chalk's drawings on their way
            TickLarderHost(dt);     // LarderFaction.cs: loose bile pools, morsels stepped on with no Devourer about
            TickWardenFaction(dt);  // WardenFaction.cs: tear gas with no Warden about, the Riot Shields' bash grace
            TickHoldingCells(dt);   // HoldingCell.cs: the Warden's net and cells
            TickPenumbral(dt);      // Penumbral.cs: Dusk Lobbers' pools drain
            TickReaperFaction(dt);  // ReaperFaction.cs: the Bound Wraiths' tethers, the Scythe Wraiths' reaps
            TickWaves(dt);
            TickPaths(dt);    // Paths.cs: hazard floors
            if (!SurvFrozen)  // (Survival holds the whole world while someone picks a card: no moves, no contact hits: SurvivalGame.cs)
            {
                TickEnemies(dt * WorldRate);  // (slowed for a moment by a perfect parry: Parry.cs)
                TickRedVolleys(dt * WorldRate);  // RedVolley.cs: bosses' warned red volleys leaving (after the bosses' turns moved on)
                if (!ArenaHeld)  // (the fight paused round a Holding Cell: HoldingCell.cs)
                    TickRecycling(dt * WorldRate);  // stragglers far from everyone come back in near the party (Recycling.cs)
            }
            KeepOutOfDomes();  // Fortress's dome (Fortress.cs)
            KeepOutOfAegis(dt);  // Aeroaegis's vortex (Aeroaegis.cs)
            KeepOutOfBarriers();  // the Tank Soldier's Barrier (Barrier.cs)
            TickRockGloves(dt);  // Rock Gloves: its clock, the punches' swing and the crumble (RockGloves.cs)
            TickExcalibur(dt);  // Excalibur: its clock, the lake, the swings and the Round Table (Excalibur.cs)
            TickLivingBolt(dt);  // Living Bolt: its clock, the slam and the small balls (LivingBolt.cs)
            TickRavager(dt);  // Blood Ravager: its clock, the legs' walk and stomps, the ram and the lashes (BloodRavager.cs)
            TickBoil(dt);  // Blood Boil: its clock and the drain (BloodBoil.cs)
            TickOniMask(dt);  // Oni Mask: its time running out (OniMask.cs)
            TickCranes(dt);  // Hundred Paper Cranes: the ring's clock and the cranes peeling off it (HundredPaperCranes.cs)
            TickForbiddenPath(dt);  // Forbidden Path: the beast's clock, drain, lock-on and combo stages (ForbiddenPath.cs)
            TickPressurePoint(dt);  // Pressure Point Press: the presses and the Seal on each cast's clock (PressurePointPress.cs)
            TickShadowGong(dt);  // Five Shadow Gong: the strike, shadows, cuts, sheathe and smoke on each cast's clock (FiveShadowGong.cs)
            TickPossess(dt);  // Possess: the clock, the enemy pinned to you, the end (Possess.cs)
            TickAstral(dt);  // Astral Projection: the spirit's clock, its host, lean and heal (AstralProjection.cs)
            TickRodentMinigun(dt);  // Rodent Minigun: the portal's clock, its turn after the aim and the rodents it spits (RodentMinigun.cs)
            TickHeartbeat(dt);  // Heartbeat: its clock, the beats' health and the waves' hits (Heartbeat.cs)
            TickSwarmHeart(dt);  // Heart of the Swarm: its clock, the heart after the cursor, the beats' heals and pulls (HeartOfTheSwarm.cs)
            TickStaticBubble(dt);  // Static Bubble: its clock, growth, enemies put out, shots eaten, the burst (StaticBubble.cs)
            TickConduitWeb(dt);  // Conduit Web: its clock, the circuit, the stun, the shocks and the heal (ConduitWeb.cs)
            TickEye(dt);  // Eye of Calm: its clock, the heal, the wall, the shots and the gust (EyeOfCalm.cs)
            TickVortex(dt);  // the Vortex ultimate: its clock, swirl, damage, swept shots and fling (Vortex.cs)
            KeepOutOfShell(dt);  // Blood Shell (BloodShell.cs)
            KeepOffBridges(dt);    // the Drawbridge (Drawbridge.cs)
            TickBloodWalls(dt);  // Blood Wall (BloodWall.cs): keeps enemies off, throws back those that get close
            TickFlameWalls();  // Flame Wall (FlameWall.cs): burns whoever touches it
            KeepOffCovers();  // Deployable Cover (DeployableCover.cs): enemies can't walk through its plates
            KeepOffFoam(dt);  // Hazard Foam (HazardFoam.cs): enemies can't walk through it; they chew it, bosses plough through
            KeepOffGroveFences();  // Bamboo Grove's fence (BambooGrove.cs): enemies stay outside it
            KeepOffPhalanx();    // the Bone Phalanx's shields (BonePhalanx.cs)
            TickMinions(dt);
            TickMapTurrets(dt);  // MapTurret.cs: the Black Market's turrets shoot
            TickRoomTraps(dt);  // RoomTraps.cs: a room's spike plates and turrets
            TickShiftWalls(dt);  // ShiftingWalls.cs: shoved enemies and the pinned rule
            TickCrumbles();  // MovingFloors.cs: a crumbling floor stepped on starts to go
            TickSearchlights(dt);  // Stun.cs
            TickOrbs(dt);
            TickCoins(dt);  // Coins.cs
            TickGadgets(dt);  // Gadgets.cs
            TickDevSpawners(dt);  // DevSpawners.cs: the F1 dock's enemy spawners
            TickProps(dt);    // Props.cs: fuses, smashed health barrels, opened chests, breaks
            MoveBullets(dt * WorldRate);
            Collide();
            foreach (var p in Players.Values)
                p.ShotsWas = p.Pos;  // (Enters: Combat.cs)
            foreach (var m in Minions.Values)
                m.ShotsWas = m.Pos;
            FirePendingClaps();  // Squall.cs: Grounders' Thunderclaps charged by this tick's hits
            SendBounces();    // Relics.cs: shots that bounced off a wall this tick
            TickRods(dt);     // LightningRod.cs: the charge running down, and the bolts this tick's hits called
            TickHelis(dt);    // AttackHelicopter.cs: the gunship's targets and rounds
            TickDogmas(dt);   // DragonsDogma.cs: the dragon's flight and bites
            CheckGameOver();

            if (!session.HasPeers)
            {
                pendingSpawns.Clear();  // playing alone: nobody to tell (no message built)
                pendingRemoved.Clear();
            }
            if (pendingSpawns.Count > 0)
            {
                var w = Proto.Begin(Msg.Spawn);
                w.Write(pendingSpawns.Count);
                foreach (var b in pendingSpawns)
                {
                    w.Write(b.Id);
                    w.Write(b.Kind);
                    w.Write(b.Owner);
                    w.Write(b.Pos);
                    w.Write(b.Vel);
                    w.Write(b.AngVel);
                    w.Write(b.Life);
                    bool ball = IsBallShot(b.Kind);
                    w.Write((byte)((b.FromBoss ? 1 : 0) | (b.Homing > 0f ? 2 : 0) | ((int)b.Look << 2) | (ball ? 16 : 0) | (b.SoundOverride.HasValue ? 64 : 0) | (b.Full ? 128 : 0)));
                    if (b.Homing > 0f)
                        w.Write(b.Homing);
                    if (ball)
                        w.Write((byte)Math.Round(b.Charge * 255f));  // its size (BallCharge.cs)
                    if (b.SoundOverride.HasValue)
                        w.Write((ushort)b.SoundOverride.Value);  // an ability's shot: its own sound, not the weapon's (Combat.cs ShotSound)
                }
                session.Broadcast(Proto.End(w));
                pendingSpawns.Clear();
            }
            if (pendingRemoved.Count > 0)
            {
                var w = Proto.Begin(Msg.Remove);
                w.Write(pendingRemoved.Count);
                foreach (int id in pendingRemoved)
                    w.Write(id);
                session.Broadcast(Proto.End(w));
                pendingRemoved.Clear();
            }
            tick++;
            if (tick % SnapshotEvery == 0)
            {
                SendSnapshot();
                SendSteer();
            }
            if (tick % 120 == 0 && Log != null)  // (no formatting when nothing reads it)
                DoLog(string.Format("wave {0} state {1} enemies {2} bullets {3} score {4} hp {5}", Wave, State, Enemies.Count, Bullets.Count, Score, HpSummary()));
        }

        // --- Helpers -----------------------------------------------------------

        /// HP/s a Healer's aura gives an ally standing at `at`: AuraHealNear next to them, AuraHealRim at the rim,
        /// 0 outside (x the Sanctuary multiplier).
        public static float AuraHealAt(Player healer, V2 at)
        {
            float r = healer.AuraRange, d = (at - healer.Pos).Length;
            if (d >= r)
                return 0f;
            return (AuraHealNear + (AuraHealRim - AuraHealNear) * d / r) * healer.Stats.AuraHealMult;
        }

        public bool IsSpawning(Enemy e) => IsHost ? e.SpawnT > 0f : e.Spawning;

        void AddFx(FxKind kind, V2 pos, Rgba color, float radius, float dur)
        {
            Effects.Add(new Effect { Kind = kind, Pos = pos, Color = color, Radius = radius, Dur = dur });
        }

        public string HpSummary()
        {
            var parts = new List<string>();
            foreach (var p in Players.Values)
                parts.Add(p.Role + ":" + (int)p.Hp + (p.Downed ? "(down)" : "") + "/L" + p.Level);
            return string.Join(" ", parts);
        }

        void DoLog(string msg)
        {
            if (Log != null)
                Log("[" + (IsHost ? "host" : "client") + "] " + msg);
        }
    }
}
