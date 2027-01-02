using System.Linq;
using System;
using System.IO;
using System.Collections.Generic;
using System.Threading;
using Arena;

// The game's test suite: real Sessions (host and friends over localhost TCP, driven by bots) and offline games,
// checking that everything works and stays in sync. The tests live in Tests/, one file per system; this file has
// the shared helpers and the table of suites.
//   run.sh [wave] [seconds] [suite]      e.g. run.sh 1 30 (core), run.sh 1 30 features, run.sh 1 30 all
//   run.sh list                          every suite and report
// Random rolls are repeatable: each test seeds the games it makes (Game.SeedForTests); set SEED=random for fresh
// rolls, or SEED=<n> to try another fixed set.
static partial class Program
{
    static int failures;
    /// A Hemomancer's flat damage bonus (Blood Price, Hemomancer.cs): Hemomancer damage checks expect it on top.
    static readonly float Might = 1f + Game.BloodMight;

    static void Check(bool ok, string what)
    {
        Console.WriteLine((ok ? "PASS " : "FAIL ") + what);
        if (!ok)
            failures++;
    }

    /// The first enemy type (in EnemyType order) whose def matches, for a test that needs "a heavy", "a boss", ...
    /// without naming one, so it still works as enemies are added. HeavyFoe: the first heavy that isn't a boss.
    static EnemyType FirstEnemy(Func<EnemyDef, bool> match)
    {
        for (int i = 0; i < Defs.Enemies.Length; i++)
            if (Defs.Enemies[i] != null && match(Defs.Enemies[i])) return (EnemyType)i;
        throw new InvalidOperationException("no enemy type matches");
    }
    static EnemyType HeavyFoe(bool moving = false) => FirstEnemy(d => d.Heavy && !d.IsBoss && (!moving || d.Speed > 0f));

    static readonly List<Sfx> clientHeard = new List<Sfx>();  // every sound the client games played

    static void Step(Session s, float dt)
    {
        s.Poll();
        if (!domesAllowed && s.IsHost && !teamHosts.Contains(s))  // a bot's Fortress would wall off the boss and make everyone untouchable in tests that count on being hit
            foreach (var q in s.Game.Players.Values)
            {
                q.DomeT = 0f;
                var ult = q.Slots[Upgrades.UltSlot];
                if (ult.Id == AbilityId.Fortress)
                {
                    ult.Charges = 0;
                    ult.Timer = 99f;
                }
            }
        if (!barriersAllowed && s.IsHost && !s.Game.Bot)  // a Barrier the Tank Soldier's bot cast before a test took over would hold its dummies off
            foreach (var q in s.Game.Players.Values)
                q.BarrierT = 0f;
        s.Game.FixedStep(dt, new PlayerInput { AimAt = aimOverride ?? new V2(640, 360) });
        s.Game.Update(dt);
        if (s.IsHost)
            foreach (var cue in s.Game.Sounds)
                if (cue.Sfx == Sfx.Pickup || cue.Sfx == Sfx.PickupBig)
                    pickups++;
        if (!s.IsHost && s.Game.Orbs.Count > 0)
            clientSawOrbs = true;
        if (!s.IsHost)
            clientHeard.AddRange(s.Game.Sounds.Select(c => c.Sfx));
        s.Game.Sounds.Clear();
    }

    static int pickups;

    static V2? aimOverride;  // where every player's input aims, when a test needs a facing (null: the usual point)
    static bool clientSawOrbs;

    static int nextPort = Environment.GetEnvironmentVariable("PORTBASE") != null ? int.Parse(Environment.GetEnvironmentVariable("PORTBASE")) : 7810;  // PORTBASE=n: parallel runs (BalanceGrid) each take their own ports

    // Shared setup for host + friend tests over localhost.
    // HostAs: host a run on `port` with `s` (pass `new Session { AutoStart = 2, StartWave = 3 }` etc.).
    static Session HostAs(Session s, int port, bool bot, string name, Role role, int weapon = 0, int ability = 0, Kit kit = Kit.Soldier)
    {
        if (bot)
            s.Game.Bot = true;
        if (!s.Host(port, name, role, weapon, ability, kit))
            Console.WriteLine("  HOST FAILED on port " + port + ": " + s.Status + " (another SimTest run using the same ports? give it PORTBASE=n)");
        s.Diff.Set(DiffKnob.Campaign, 0f);  // (the tests expect the usual random waves; CampaignTest turns it on itself)
        return s;
    }

    // JoinAs: a friend joining the host on `port`.
    static Session JoinAs(int port, bool bot, string name, Role? role, int weapon = 0, int ability = 0, Kit kit = Kit.Soldier)
    {
        var s = new Session();
        if (bot)
            s.Game.Bot = true;
        s.Join("127.0.0.1", port, name, role, weapon, ability, kit);
        return s;
    }

    // Step both games until the client is in the run (at most 300 steps).
    static void WaitForGame(Session host, Session client, float dt)
    {
        for (int i = 0; i < 300 && client.Screen != AppScreen.Game; i++) { Step(host, dt); Step(client, dt); Nap(2); }
    }

    // Step both sessions until Practice is up on the client (it plays behind the lobby: the screen stays the lobby).
    static void WaitForPractice(Session host, Session client, float dt)
    {
        for (int i = 0; i < 300 && !client.Game.Practicing; i++) { Step(host, dt); Step(client, dt); Nap(2); }
    }

    // Poll both sessions until the client is in the lobby (at most 300 polls).
    static void WaitForLobby(Session host, Session client)
    {
        for (int i = 0; i < 300 && client.Screen != AppScreen.Lobby; i++) { host.Poll(); client.Poll(); Nap(2); }
    }

    // Finish every push still sliding (Knock.cs: pushes travel over Game.KnockTime), for checks made right after one.
    static void SettleKnocks(Game g)
    {
        var tick = typeof(Game).GetMethod("TickKnock", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        foreach (var e in g.Enemies.Values)
            tick.Invoke(g, new object[] { e, 1f });
    }

    // Poll both sessions `times` times, letting messages cross.
    static void PollBoth(Session host, Session client, int times = 40)
    {
        for (int i = 0; i < times; i++) { host.Poll(); client.Poll(); Nap(2); }
    }

    // Start a match at a given wave with two buffed players (the old test bots) for a test that places them itself.
    // Tests that let the players play use the test team (StartTeam, Tests/Team.cs); these move to it in Docs/TestTeam.md steps 3-4.
    static Session[] StartScripted(float dt, int wave, int damageStacks, Action<Session> setup = null)
    {
        int port = nextPort++;
        var host = new Session { AutoStart = 2, StartWave = wave % 5 == 0 ? -wave : wave };  // (a multiple of 5 starts at its boss)
        host.Game.Bot = true;
        host.Game.BotRerolls = false;
        host.Host(port, "Host", Role.Tank, 0);
        host.Diff.Set(DiffKnob.Campaign, 0f);  // (the usual random waves; CampaignTest turns it on itself)
        host.Diff.Set(DiffKnob.EnemySpeed, 1f);  // (the fights are time-limited; keep their pace independent of the default speed preset)
        setup?.Invoke(host);  // (e.g. another mechanics tier: BossStagesTest)
        var client = new Session();
        client.Game.Bot = true;
        client.Game.BotRerolls = false;
        client.Join("127.0.0.1", port, "Friend", Role.Dps, 0);
        WaitForGame(host, client, dt);
        Func<string, int> U = name => Array.FindIndex(Upgrades.All, u => u.Name == name);
        foreach (int id in new[] { 1, 2 })
        {
            for (int k = 0; k < 20; k++) host.Game.GrantUpgrade(id, U("Fortitude"));
            for (int k = 0; k < 10; k++) host.Game.GrantUpgrade(id, U("Regeneration"));
            for (int k = 0; k < damageStacks; k++) host.Game.GrantUpgrade(id, U("Hollow Points"));
            // (Repeat copies diminish now, Upgrades.CopyStrength: the test buff sets the stats those copies used to give.)
            Action<string, float> set = (field, v) => host.Game.DevSetStat(id, Array.FindIndex(Game.StatFields, f => f.Name == field), v);
            set("BonusHp", 20 * 40f);
            set("Regen", 10 * 3f);
            if (damageStacks > 0) set("DmgMult", 1f + 0.2f * damageStacks);
        }
        return new[] { host, client };
    }

    /// Wait a moment: over real TCP (SIMTEST_TCP=1) a real sleep, for the network; over loopback (which delivers on the next
    /// Poll) the session's test clock moves on instead (Session.TestClock: the emotes' pauses read it).
    static double napClock;
    static void Nap(int ms) { if (NetPeer.Loopback) napClock += ms / 1000.0; else Thread.Sleep(ms); }

    static bool barriersAllowed;  // only tests that drive a Barrier themselves keep one standing once bots are off
    static bool domesAllowed;  // only the dome test leaves Fortress's dome standing
    static void Run(Session[] s, float dt, float seconds, Func<bool> stop = null, Action each = null)
    {
        for (int i = 0; i < seconds * 60; i++)
        {
            foreach (var x in s)
                Step(x, dt);
            if (i % 2 == 0)
                Nap(1);
            if (each != null)
                each();
            if (stop != null && stop())
                break;
        }
        for (int k = 0; s.Length > 1 && k < 5; k++) { Nap(2); s[1].Poll(); }
    }

    static int Ghosts(Session[] s)
    {
        int ghosts = 0;
        foreach (var b in s[1].Game.Bullets.Values)
            if (IsGhost(s, b))
                ghosts++;
        return ghosts;
    }

    /// How far a client's copy of a shot can honestly trail the host's, in ticks. Each game flies its own copy, and nobody
    /// is told when one leaves the arena or runs out of life. The copies drift a little: a slow zone (the Bubble) follows a
    /// player who's a step elsewhere on the other screen, a perfect parry's slowdown starts a tick later, and the measured
    /// (real time) ping moves new shots on. 132 late copies over 8 wave 30 fights at pings of 0-50 ms: 127 went after one
    /// tick, the last after 3.
    const int GhostTrail = 4;

    /// A client bullet the host doesn't have, unless the client is about to drop it itself (GhostTrail): it leaves the
    /// arena (MoveBullets' edge, 40 px out on an open arena) or runs out of life, which the host has already seen. One that
    /// flies on in the arena was stopped on the host without a word to the client: a real ghost.
    static bool IsGhost(Session[] s, Bullet b)
    {
        if (s[0].Game.Bullets.ContainsKey(b.Id) || b.Life <= Dt * GhostTrail)
            return false;
        var g = s[1].Game;
        float m = g.Walled ? 0f : 40f;
        V2 n = b.Pos, v = b.Vel, lo = g.ArenaMin, hi = g.ArenaMax;
        for (int i = 0; i < GhostTrail; i++)
        {
            v = v.Rotated(b.AngVel * Dt);
            n += v * Dt;
            if (n.X < lo.X - m || n.Y < lo.Y - m || n.X > hi.X + m || n.Y > hi.Y + m)
                return false;
        }
        return true;
    }

    static bool BossAlive(Session s)
    {
        foreach (var e in s.Game.Enemies.Values)
            if (e.Def.IsBoss)
                return true;
        return false;
    }

    /// Tests that empty the spawn queue to get a quiet arena empty the squads waiting to come in too (Variety.cs).
    static void ClearSquads(Game g) =>
        ((List<SquadDef>)typeof(Game).GetField("squadQueue", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(g)).Clear();

    static Enemy Find(Session s, EnemyType t)
    {
        foreach (var e in s.Game.Enemies.Values)
            if (e.Type == t)
                return e;
        return null;
    }

    // --- Suites -------------------------------------------------------------------------------------

    const float Dt = 1f / 60f;

    class Suite
    {
        public string Name, What;
        public bool Report;              // a balance report or debug tool: prints numbers, has no pass/fail
        public Action<string[]> Run;     // gets the whole command line (wave, seconds, suite, extras)
    }

    /// The random rolls a test named `name` starts from (SEED=random or SEED=<salt> change them).
    static void SeedAs(string name)
    {
        string mode = Environment.GetEnvironmentVariable("SEED");
        if (mode == "random")
            Game.SeedForTests(Environment.TickCount);
        else
        {
            int salt;
            int.TryParse(mode, out salt);
            uint h = 2166136261u;
            foreach (char c in name)
                h = (h ^ c) * 16777619u;
            Game.SeedForTests((int)(h & 0x7fffffff) ^ salt);
        }
    }

    /// Run one test with its own repeatable random rolls (the seed comes from the test's name).
    static void Seeded(string name, Action test)
    {
        SeedAs(name);
        Game.PropsByDefault = false;  // props only where a test asks for them (the core match, the props test)
        Game.LayoutsByDefault = false;  // floor plans too (the layouts test)
        Game.ChallengesByDefault = false;  // challenge rooms too (the challenges test)
        Game.LongRunDefault = false;  // the 50-wave track (the longrun suite turns the 100-wave Campaign on)
        Session.QuickDefault = false;  // hosts open on the Campaign (Quick Play has its own suite, quick)
        var watch = System.Diagnostics.Stopwatch.StartNew();
        test();
        if (Environment.GetEnvironmentVariable("TIMES") == "1")  // TIMES=1 run.sh ...: how long each test took
            Console.WriteLine("  [time] {0}: {1:0.0} s", name, watch.Elapsed.TotalSeconds);
    }

    static Suite Test(string name, string what, params Action[] tests)
    {
        // ONLY=n run.sh ...: just the suite's n-th test (from 0), with the same seed it gets in a full run.
        return new Suite { Name = name, What = what, Run = args =>
        {
            string only = Environment.GetEnvironmentVariable("ONLY");
            for (int i = 0; i < tests.Length; i++)
                if (string.IsNullOrEmpty(only) || only == i.ToString())
                    Seeded(name + "#" + i, tests[i]);
        } };
    }

    static Suite Report(string name, string what, Action<string[]> run) => new Suite { Name = name, What = what, Report = true, Run = run };

    static int Arg(string[] args, int i, int fallback) => args.Length > i ? int.Parse(args[i]) : fallback;

    // The feature suite, in its long-standing order.
    static readonly Action[] FeatureTests =
    {
        () => { } /* (was the generated music) */, () => ParryTest(Dt), () => { } /* (was the session recording) */, () => ParryUpgradeTest(Dt), () => AimTest(Dt), () => SpinnerTest(Dt), () => ShielderTest(Dt), () => DevToolsTest(Dt),
        () => MasteryTest(Dt), () => BudgetHomingTest(Dt), () => BossLabTest(Dt), () => SingularityTest(Dt), () => ColossusTest(Dt), () => LichTest(Dt), () => KnightTest(Dt), () => BearTotemTest(Dt),
        () => WardenTest(Dt), () => QueenTest(Dt), () => ReapersTest(Dt), () => BossSoundTest(Dt), () => WeaponExtraTest(Dt), () => AirCannonTest(Dt), () => QuarterstaffTest(Dt), () => TankKnightTest(Dt), () => KeybindTest(Dt), () => RevolverReloadTest(Dt), () => BowTest(Dt),
        () => MoreModifiersTest(Dt), () => DuelistTest(Dt), () => HealerSoloTest(Dt), () => WeaponRangeTest(Dt), () => FrostLanceTest(Dt), () => WeaponSoundsTest(Dt), () => ShowcaseTest(Dt), () => ClassAbilityTest(Dt), () => NinjaTest(Dt),
        () => HemomancerTest(Dt), () => BloodLashTest(Dt), () => BloodBlastTest(Dt), () => { } /* (was the text editor) */, () => VeinBeamTest(Dt), () => WardenLootTest(Dt), () => LeechThresherTest(Dt), () => F1BotTest(Dt), () => FlamethrowerTest(Dt), () => HealerKitTest(Dt), () => RadiantOrbTest(Dt), () => StormHammerTest(Dt), () => GolemStaffTest(Dt), () => BoneGuardTest(Dt), () => LiveChainTest(Dt), () => SanguineOrbTest(Dt), () => FireballArcTest(Dt), () => ScatterFlakBloodTest(Dt), () => TwinSmgTest(Dt), () => PrismWolfRailTest(Dt), () => MissilesRiotBladesTest(Dt), () => FiveMoreTest(Dt), () => FourMoreTest(Dt), () => LightbringerTest(Dt), () => LanceTest(Dt), () => HealerFiveTest(Dt), () => LastFourTest(Dt), () => HealerWardsTest(Dt), () => HeraldTest(Dt), () => DevourerTest(Dt), () => EclipseTest(Dt), () => VarietyTest(Dt), () => SavesTest(Dt), () => ProfileTest(Dt), DiagTest, () => UpgradeFixesTest(Dt), () => QueenLootTest(Dt), () => ReaperLootTest(Dt), () => BossPowerTest(Dt), () => EnemyNumbersTest(Dt), () => DifficultyTest(Dt), () => RuleModifiersTest(Dt), () => ReadabilityTest(Dt), () => RunStatsLiveTest(Dt), () => WaveReadyTest(Dt), () => PropsTest(Dt), () => ChallengesTest(Dt), ClassCompletenessTest, () => ApproachesTest(Dt), CampaignTest, () => HuntTest(Dt), () => PerksTest(Dt), () => RiotGearTest(Dt), () => ContrabandTest(Dt), () => ZombieTest(Dt), () => ClearGhostsTest(Dt), () => HealingRainTest(Dt), () => GustGateTest(Dt), () => LumenWardTest(Dt), () => FireflyRootTest(Dt), () => NimbusTest(Dt), () => SpiritChalkTest(Dt), () => TsunamiTest(Dt), () => ChargedTest(Dt), () => SteamTest(Dt), () => WindTest(Dt), () => ChillTest(Dt), () => ElementGunsTest(Dt), () => HolyCrossTest(Dt), () => CavalryTest(Dt), () => WarhornVolleyTest(Dt), () => TwinBlowbackTest(Dt), () => AirstrikeTest(Dt), JukeboxTest, CustomMusicTest, ProjectClipsTest, () => DomeTest(Dt), () => AlphaCallTest(Dt), () => WolfPackTest(Dt), () => AegisTest(Dt), () => GolemWallTest(Dt), () => SanctumTest(Dt), () => HydraTest(Dt), () => BurrowerTest(Dt), () => WorldTreeTest(Dt), () => { PartyBotsTest(Dt); PartyBotShelterTest(Dt); PartyBotCampaignTest(Dt); }, () => BotTeamplayTest(Dt), () => BotParryTest(Dt), () => BotAltTest(Dt), () => BotPicksTest(Dt), () => BotShopTest(Dt), () => DodgeTest(Dt), () => HarvestTest(Dt), () => TitanTest(Dt), () => RainTest(Dt), () => TitheTest(Dt), () => RodTest(Dt), () => FloodTest(Dt), () => BloodbathTest(Dt), () => JuggernautTest(Dt), () => IceArmorTest(Dt), () => StoneColossusTest(Dt), () => BloodGolemTest(Dt), () => SpiritAvatarTest(Dt), () => VortexTest(Dt), () => BloodFreezeTest(Dt), () => ForcePactTest(Dt), () => QuarterstaffStacksTest(Dt), () => StormHammerSlamTest(Dt), () => MomentumTest(Dt),
        () => PhalanxTest(Dt), () => PoisonDartTest(Dt), () => LagChartTest(Dt), () => BossSlotTest(Dt), () => TankAltTest(Dt), () => { } /* (was the Dev Arena) */, () => { } /* (was the session sources) */, () => AuditFixesTest(Dt), () => FavoritesTest(Dt), () => GadgetTest(Dt), () => CauterizeTest(Dt), () => EngineerTest(Dt), () => PickupsTest(Dt), () => { } /* (was remote chests) */, () => ShowcaseAltsTest(Dt), () => DevSpawnerTest(Dt), () => NetAuditFixesTest(Dt),  // (new tests go last: each test's seed comes from its place, so inserting one reseeds every test after it)
    };

    static void RunFeatures()
    {
        for (int i = 0; i < FeatureTests.Length; i++)
            Seeded("features#" + i, FeatureTests[i]);
    }

    static void RunCore(string[] args) => Seeded("core", () => CoreMatchTest(Arg(args, 0, 1), Arg(args, 1, 60)));

    static readonly Suite[] Suites =
    {
        new Suite { Name = "core", What = "the core match over the in-memory network (SIMTEST_TCP=1: real TCP; sync, joining, restarts) and the core sweeps; the default", Run = RunCore },
        new Suite { Name = "features", What = "every feature test (parry, aim, classes, bosses, paths...); run with core before committing", Run = args => RunFeatures() },
        new Suite { Name = "all", What = "core, then features", Run = args => { RunCore(args); RunFeatures(); } },
        // Single systems.
        Test("audit", "Nov 2026 audit fixes: slows end on time, piercing shots hit overlapping enemies once, boss coins carry all their gold, Stop clears per-run lists, bad client input and resent dodges are ignored, cut-short run saves are refused", () => AuditFixesTest(Dt)),
        Test("showcasealts", "the lobby preview presses every weapon's Alt (ShowcaseAlt.cs): a run with it shows something a run without never does", () => ShowcaseAltsTest(Dt)),
        Test("contentfuzz", "fake content for every class and role (Content.Fuzz: a 4th weapon and 1st ability wherever there is room, an ultimate on a free key), then the tests that read content counts or pick classes", ContentFuzzCheck,
            CheckAbilityRegistry, () => ClassAbilityTest(Dt), () => WildcardTest(Dt), () => ArcKnucklesTest(Dt), () => FloodTest(Dt), () => GaleWallTest(Dt),
            () => WaterWardTest(Dt), () => StampedeTest(Dt), () => FlashFireTest(Dt), () => RodTest(Dt), () => JuggernautTest(Dt), () => PhalanxTest(Dt),
            () => BloodbathTest(Dt), () => BloodGolemTest(Dt), () => StoneColossusTest(Dt), () => VortexTest(Dt), () => BloodBoilTest(Dt), () => BallistaTest(Dt),
            () => LivingBoltTest(Dt), () => RockGlovesTest(Dt), () => HeartbeatTest(Dt), () => StaticBubbleTest(Dt), () => HoneyRaidTest(Dt), () => ArmorDropTest(Dt), () => OrbitalLaserTest(Dt)),
        Test("classes", "every class is complete: name, blurb, icon, look, weapons that fire, abilities that cast (run first when adding a class)", ClassCompletenessTest),
        Test("approaches", "boss approaches: the themed share, waves built with it, the Riot Shield (bash, knockback, shield), the Gas Grenadier, the Warden's pair", () => ApproachesTest(Dt)),
        Test("campaign", "the campaign buildup: every wave themed, the last boss fading out, an older pool, the next boss building up", CampaignTest),
        Test("parry", "the parry and its upgrades", () => ParryTest(Dt), () => ParryUpgradeTest(Dt)),
        Test("golemwall", "Golem Wall: three big golems, no timer, worn by every shot, broken at zero, replaced by a recast", () => GolemWallTest(Dt)),
        Test("aegis", "Aeroaegis: the vortex goes to the player nearest the cursor, enemies stay out", () => AegisTest(Dt)),
        Test("sanctum", "Sanctum: seven healing pulses, the last bigger, each ally healed as the ring reaches them", () => SanctumTest(Dt)),
        Test("alphacall", "Alpha Call: Blood Scent stacks build, lunge at 5, replicate, and clear", () => AlphaCallTest(Dt)),
        Test("wolfpack", "Wolf Whistle pack: grows with kills to 5, soaks 10% of your damage", () => WolfPackTest(Dt)),
        Test("wolfwhistle", "the Wolf Whistle: marks swept on or stacked, a leap for each, nobody else bitten, Barrage and Multishot, a fallen pack; Moon Howl: the stun, the hunt, its cooldown", () => WolfWhistleTest(Dt)),
        Test("dome", "Fortress's dome: enemies and their shots stay out, player shots cross", () => DomeTest(Dt)),
        Test("barrierpush", "the Tank Soldier's Barrier: enemies are thrown out and held out", () => BarrierPushTest(Dt)),
        Test("movingshields", "every shield that moves with its owner stops the shots it is walked at", () => MovingShieldsTest(Dt)),
        Test("bulldoze", "the Tank Soldier's Bulldoze: three charges, a press each, each hitting whoever it gets to", () => BulldozeTest(Dt)),
        Test("payback", "the Tank Soldier's Barrier: the shots it stops heat it, and it goes off", () => PaybackTest(Dt)),
        Test("roar", "the Tank Soldier's Roar: everyone goes for you, then the iron lion burns shots and enemies down its cone", () => RoarTest(Dt)),
        Test("aim", "aim precision, weapon range, the Frost Lance", () => AimTest(Dt), () => WeaponRangeTest(Dt), () => FrostLanceTest(Dt)),
        Test("abilityshots", "an ability's shots play their own sound (shotSfx), on the host and on clients, never the weapon's", () => AbilityShotSoundsTest(Dt)),
        Test("weaponsounds", "the Air Cannon's blast and Chain Light's links and blasts make their own sounds", () => WeaponSoundsTest(Dt)),
        Test("extra", "extra projectiles upgrade every weapon its own way", () => WeaponExtraTest(Dt)),
        Test("storm", "the Storm Hammer", () => StormHammerTest(Dt)),
        Test("stormslam", "the Storm Hammer's Alt slam", () => StormHammerSlamTest(Dt)),
        Test("golem", "the Golem Staff's boulder", () => GolemStaffTest(Dt)),
        Test("boneguard", "the Bone Guard's combo, skeletons and Colossus", () => BoneGuardTest(Dt)),
        Test("livechain", "Live Chain, Chain Light's Fire (ChainLight.cs): locks on, grows to 5 links, a hurt ally first, burns harder the longer it is, heals, goes off when let go", () => LiveChainTest(Dt)),
        Test("leech", "Leech Tendrils (LeechTendrils.cs, SwallowWhole.cs): seizing three, the two slams and the drive, latched heavies, dropped by a stun; the great leech swallowing a crowd, its heal, the cannonball", () => { LeechThresherTest(Dt); LeechSwallowTest(Dt); }),
        Test("sanguine", "the Sanguine Orb (SanguineOrb.cs, CrimsonMaw.cs): the serve, return and spike, its reserve and coats of blood, the Crimson Maw", () => { SanguineOrbTest(Dt); CrimsonMawTest(Dt); }),
        Test("fireball", "the Fireball and Arc Lightning", () => FireballArcTest(Dt)),
        Test("scatterflak", "the Scattergun, Flak Cannon and the Needle Swarm's bleed", () => ScatterFlakBloodTest(Dt)),
        Test("twinsmg", "the Twin Rifle (rounds meeting on the enemy, One-Two's string and reload)", () => TwinSmgTest(Dt)),
        Test("prismwolfrail", "the Prism Beam, Wolf Whistle and Railgun", () => PrismWolfRailTest(Dt)),
        Test("missilesriot", "Ice Shards, the Riot Repeater's bouncing rubber balls and Twin Blades", () => MissilesRiotBladesTest(Dt)),
        Test("bosspowertest", "bosses get more health for a party far above a typical build", () => BossPowerTest(Dt)),
        Test("reaperloot", "the Twin Reapers' legendaries: Twin Scythes, Final Reap, Scythe Throw", () => ReaperLootTest(Dt)),
        Test("colossusloot", "the Colossus's legendaries: Stone Sentinel, Meteor Call, Fault Line", () => ColossusLootTest(Dt)),
        Test("duelistloot", "the Duelist's legendaries: Masquerade, Salute, Hanging Blades", () => DuelistLootTest(Dt)),
        Test("lichloot", "the Lich's legendaries: Wailing Spirits, Bone Prison, Grave Hands", () => LichLootTest(Dt)),
        Test("heraldloot", "the Storm Herald's legendaries: Storm Orb, Rod Cage, Calm Eye", () => HeraldLootTest(Dt)),
        Test("devourerloot", "the Devourer's legendaries: Tunnel Worm, Swallow, Jaws", () => DevourerLootTest(Dt)),
        Test("eclipseloot", "the Eclipse's legendaries: Echo, Totality, Corona", () => EclipseLootTest(Dt)),
        Test("queenloot", "the Hive Queen's legendaries: Hive Drones, Royal Dive, Bomber Escort", () => QueenLootTest(Dt)),
        Test("buffrooms", "buff rooms (Docs/BuffRooms.md): the room cards, copies that stack in full, 12 cells a map, the guards and the turn-on, what each room does, loot, mini-boss, relic and shrine rooms, scrapping a card, saves and a kept room; the Cell Editor's designs kept for one room", () => RoomCardsTest(), () => RoomJobsTest(), () => BuffRoomsGameTest(Dt), () => LootRoomCardsTest(Dt)),
        Test("captain", "the Riot Captain: its shield, the charge into a wall, the whistle, its attacks, its room over the network; its room turns up on a cycle's fifth wave", () => RiotCaptainTest(Dt), () => MiniRoomWaveTest(Dt)),
        Test("guardbat", "a riot Guard bats a Rioter down the lane it showed: it hurts, misses, is let go of and shielded as it should", () => GuardBatTest(Dt)),
        Test("guardswing", "the riot Guard's string: forehand, backhand, smash, stuck; only when you're close, each blow in its zone, stopped by a shield", () => GuardSwingTest(Dt)),
        Test("thugpunch", "the Thug plants and winds up a short punch when you're close; it lands in its wedge and a sidestep dodges it", () => ThugPunchTest(Dt)),
        Test("thugtoss", "the Thug calls a Rioter over, lifts him and throws him at a ring that follows you then stops; hurt it enough, or counter it, and it drops him", () => ThugTossTest(Dt)),
        Test("thugrush", "the Thug's charge bowls Rioters aside unhurt; into a wall it's dazed, takes more and loses its plates", () => ThugRushTest(Dt)),
        Test("thugcharge", "the Thug plants, armoured, and charges along a line that follows you then locks; a step aside dodges it and the one more it gets; a 15 s cooldown with a fading speed boost", () => ThugChargeTest(Dt)),
        Test("guardrally", "a Rioter near a Guard runs faster than one alone", () => GuardRallyTest(Dt)),
        Test("riotercrowd", "Rioters touching you slow your walk, compounding: barely with one, a lot with a pile", () => RioterCrowdTest(Dt)),
        Test("rioterbottle", "from wave 6 some Rioters carry one bottle and throw it at a player 110-300 px away", () => RioterBottleTest(Dt)),
        Test("security", "the Security Guard walks while it locks on, keeps its strafe side and aims straight at you", () => SecurityTest(Dt)),
        Test("reapercult", "the Twin Reapers' cult: Bound Wraiths' tether and revive, Scythe Wraith's reap, Lamplighter, Mourner", () => ReaperCultTest(Dt)),
        Test("turnkey", "the Warden faction's retired Turnkey: nothing spawns it; its running, traps, Cell Doors and their Rioters", () => TurnkeyTest(Dt)),
        Test("hitfx", "hit feedback: fire alone doesn't flash an enemy, steady fire softens the flash, Explosive Rounds' blasts are thinned", () => HitFxTest(Dt)),
        Test("upgradefix", "Velocity Rounds land airbursts at the cursor; Incendiary Rounds add up", () => UpgradeFixesTest(Dt)),
        Test("fivemore", "Acupuncture Needles, Greatsword, Kunai and Wisp Lantern", () => FiveMoreTest(Dt)),
        Test("fourmore", "the Treant Rod", () => FourMoreTest(Dt)),
        Test("lightbringer", "the Lightbringer: Dawn, Mercy, Halo, Noon, their shafts, ring and column, the light gauge, a Radiant Noon and Searing Dawn", () => LightbringerTest(Dt)),
        Test("bulwark", "the Bulwark Barrier: the half guard, Stab, Spike, Vault, the Shield Throw from enemy to enemy, the parry reset, the Brace soaking shots and melee into Ram, Repulse and the shots it sends back", () => BulwarkTest(Dt)),
        Test("lance", "the Lance: Jab, Second Jab, Wide Sweep, Breaching Thrust, Impact and Hook & Haul", () => LanceTest(Dt)),
        Test("healerfive", "Censer, Spirit Fan, Ofuda, Sprite Staff and Totem Staff", () => HealerFiveTest(Dt)),
        Test("grapple", "the Grapple card: a light enemy yanked in and stunned, a heavy one or a wall reels you (untouchable), a miss does nothing, a client's press", () => GrappleTest(Dt)),
        Test("maelstrom", "the Maelstrom card: shots bend in and circle you (up to 8, red shots not), flung along your aim as you let go, the client sees them", () => MaelstromTest(Dt)),
        Test("botmoveswaps", "smart bots with the move swap cards: Phase Shift under walls of shots, Grapple a light enemy, Bubble under fire, Maelstrom catches and flings", () => BotMoveSwapsTest(Dt)),
        Test("moveswaps", "Move swap cards: Phase Shift (ghost, no dash, half speed, no shooting, cooldown, client) and Bubble (dome slows shots, soaks 60, no perfect parry, full speed); the pool rules", () => MoveSwapsTest(Dt)),
        Test("gustgate", "Gust Gate: crossing the ring boosts speed 80% for 3 s, enemies inside pushed out, ends on time, mastered wider", () => GustGateTest(Dt)),
        Test("healingrain", "Healing Rain: heals allies inside, slows enemies, ends on time, mastered lasts 10 s", () => HealingRainTest(Dt)),
        Test("lumenward", "Lumen Ward: a cone of light that follows your aim, heals inside and burns bullets in it or touching it", () => LumenWardTest(Dt)),
        Test("wards", "Spirit Ward and Healing Mist", () => HealerWardsTest(Dt)),
        Test("lastfour", "Gore Mortar and Transfusion Darts", () => LastFourTest(Dt)),
        Test("katana", "the Katana: the quick slashes and the parry that starts them again, Engetsu, the Momentum Burst and its caltrops, the dash", () => KatanaTest(Dt)),
        Test("aircannon", "the Air Cannon", () => AirCannonTest(Dt)),
        Test("quarterstaff", "the Quarterstaff", () => { QuarterstaffTest(Dt); QuarterstaffStacksTest(Dt); }),
        Test("greatsword", "the Greatsword's eight-step chain, Runaway, and Skewer and Hurl: who stays on the blade, the throw, the crash, what drops them", () => GreatswordTest(Dt)),
        Test("knuckles", "the Arc Knuckles: Sky Breaker, the Chain Fist at every step of it, a heavy one, the Haymaker, the resets, the Counter Hammer", () => ArcKnucklesTest(Dt)),
        Test("tankknight", "the Warhammer's Slam", () => TankKnightTest(Dt)),
        Test("shuriken", "the Shuriken: Skipping Stars, the third throw's two, and riding the Great Star along a drawn route", () => ShurikenTest(Dt)),
        Test("rapier", "the Rapier: the Point and Edge chains, Passata and Riposte between them, Tempo, skewered shots, the cooldowns", () => RapierTest(Dt)),
        Test("halberd", "the Halberd: the Reaper's and the Pike's chains, Hook and Whirl between them, Ground Rend, the cooldowns", () => HalberdTest(Dt)),
        Test("revolver", "the Revolver's trigger: clicks alternate fire and hammer pull", () => RevolverReloadTest(Dt)),
        Test("bow", "the Mender's Bow", () => BowTest(Dt)),
        Test("bear", "the Bear Totem", () => BearTotemTest(Dt)),
        Test("budget", "the enemy bullet budget and Homing Rounds", () => BudgetHomingTest(Dt)),
        Test("keys", "2nd–4th abilities on 2nd, 3rd or 4th", () => KeybindTest(Dt)),
        Test("mastery", "ability mastery", () => MasteryTest(Dt)),
        Test("classcards", "class ability cards", () => ClassAbilityTest(Dt)),
        Test("milestone", "milestone upgrades: the pool, every 10 levels, the Milestone Compass", () => MilestoneTest(Dt)),
        Test("mods", "weapon mods and boss rerolls", () => WeaponModTest(Dt), () => BossRerollScenario(Dt)),
        Test("offers", "every card offer reads the weapon: weapon-only mods, legendaries and milestone cards", () => OfferWeaponTest(Dt)),
        Test("cardfilters", "class (Kit) and weapon-list cards: who is offered them, the Wildcard's classes", () => CardFilterTest()),
        Test("classcardlists", "each class's own upgrade card list: only its cards, all offered, unique names", () => ClassCardListsTest()),
        Test("abilitycards", "the Rare cards for the Elementalist and Summoner 1st abilities and the Pill Mortar (Docs/UpgradePools.md step 5)", () => AbilityCardsTest(Dt)),
        Test("cardids", "card ids over the network: 2 bytes, ids past 255 and empty offer slots", () => CardIdWireTest(Dt)),
        Test("ultimates", "every ultimate over the network", () => UltimateSweep(Dt)),
        Test("showcase", "the lobby's loadout preview", () => ShowcaseTest(Dt)),
        Test("showcaseabilities", "the loadout preview shows what every ability and ultimate does (ShowcaseAbility.cs): each hurts the dummies, heals or is listed as one that only guards; the Blood Golem walks at them; a rooted player stops dead", () => ShowcaseAbilitiesTest(Dt)),
        Test("showcasefight", "the loadout preview's dummies fight (Showcase.cs): Grunts on their spots that face you, wind up and fire three-shot spreads in turn; IDLE holds their fire; faster volleys for the Lightning Rod and Juggernaut Suit demos", () => ShowcaseFightTest(Dt)),
        Test("knight", "the Knight", () => KnightTest(Dt)),
        Test("twinblades", "the Twin Blades: each step's shove", () => TwinBladesTest(Dt)),
        Test("knightdps", "the DPS Knight's Gauntlet and Bladed Dive, and the Tank Knight's Drawbridge", () => KnightDpsTest(Dt)),
        Test("caltroprun", "Caltrop Run, the DPS Knight's 3rd choice: the 20% sprint, a caltrop per 34 px moved (none standing), 16 at most, landing behind you, the bite (12, bleed, 40% slow; heavies 20%; once per enemy), breaking after two, gone after 6 s, the cooldown waiting, the other screen, Barbed Iron and mastery", () => CaltropRunTest(Dt)),
        Test("basicfaction", "the basic faction: the eight plain enemies left, Quick Play's build-up for a boss with no faction, nothing retired in any wave", BasicFactionTest),
        Test("court", "the Duelist's faction (all four steps): the Fencer's hop, the Blade Dancer's blades, the Parrier's parries, the Second's daggers, the Marshal's circle, the Gallant's salute, the Harlequin's crossing, the Mummer's copies, the Ring of Honour, the ten lessons", () => CourtTest(Dt)),
        Test("quarry", "the Colossus's faction, step 1: Rubble, the Quarryman and the Stomper's push ring", () => QuarryTest(Dt)),
        Test("larder", "the Devourer's faction: all eight Larder enemies and their tricks, the Feast, the Long Campaign's ten lessons", () => LarderTest(Dt)),
        Test("hive", "the Hive Queen's faction: eight enemies that play like the Warden's, honey instead of gas, the venom dart, and the chart in waves 11-20", () => HiveTest(Dt)),
        Test("infall", "the Singularity's faction, steps 1-3: all eight enemies (the Graviton's well, the Collapsar's implosion, the Lens's face, the White Dwarf's pulse), waves 16-19", () => InfallTest(Dt)),
        Test("penumbral", "the Eclipse's faction (all four steps): Ember sparks, the Corona Priest's gap, the Heliograph's lane, the Moonward's moon, the Gnomon's shadow, the Dusk Lobber's pool, the Sickle's crescent, the Nova's fuse, Last Light, the lessons, waves 46-49", () => PenumbralTest(Dt)),
        Test("squall", "the Storm Herald's faction: all eight (the Dust Devil's shove, the Gunner's curve, strikes, the Grounder's clap, the Pylon arc, the Lineman's mark, the Thunderhead's row, a wave's Ball Lightning), the Storm front set piece and the lessons, waves 36-39", () => SquallTest(Dt)),
        Test("aitrace", "the enemy behaviour refactor's safety net (Docs/EnemyBehaviours.md): every non-boss enemy alone against a god-mode host for 12 s, each frame hashed and compared with Golden/aitrace.txt (AITRACE=update rewrites it)", () => AiTraceTest()),
        Test("spawndump", "the spawner refactor's safety net: the first waves of a few modes played headless, every arrival compared with Golden/spawndump.txt (WAVEDUMP=update rewrites it)", () => SpawnDumpTest()),
        Test("wavedump", "the refactor safety net: every mode's waves built on fixed seeds, compared with Golden/wavedump.txt (WAVEDUMP=update rewrites it)", () => WaveDumpTest()),
        Test("bossslot", "the boss between waves: it follows every fifth regular wave and keeps its number; paths, saves and the Lab start", () => BossSlotTest(Dt)),
        Test("phalanx", "Bone Phalanx (the Tank Summoner's second ultimate) and the lobby's Ultimate pick", () => PhalanxTest(Dt)),
        Test("ninja", "the Ninja", () => NinjaTest(Dt)),
        Test("blood", "the Hemomancer", () => VeinBeamTest(Dt), () => LeechThresherTest(Dt), () => HemomancerTest(Dt)),
        Test("bloodblast", "the Blood Blast: the five-step chain, its health costs, blood stacks and the kill heal, the Crimson Tide ridden", () => BloodBlastTest(Dt)),
        Test("bloodlash", "the Blood Lash: Flay, Viper, Crossfang, Undertow, Spine Splitter, the blood chains and Thousand Lashes", () => BloodLashTest(Dt)),
        Test("melee", "early melee rushers", () => MeleeTest(Dt)),
        Test("snapshot", "run snapshots (F6 / F7): a loaded snapshot puts the run back and plays on tick for tick", () => RunSnapshotTest(Dt)),
        Test("brute", "Brute enrage", () => BruteEnrageTest()),
        Test("trickle", "Campaign handover: fade and trickle", () => TrickleTest()),
        Test("meleesounds", "melee rushers' sounds: quieter with distance, distinct deaths that merge", () => MeleeSoundsTest(Dt)),
        Test("late", "waves 11-13: new enemies and elites", () => LateGameEnemies(Dt)),
        Test("mpready", "multiplayer readiness: joining by ip:port and IPv6, the router's port forward, full and host-closed messages, a pause let go by a leaver, rejoining a run (also on a silent link), a guest's Force Pact refund and Telekinetic Crush", () => MultiplayerReadyTest(Dt)),
        Test("netsmooth", "a guest's enemies between snapshots: smooth over a jittery link (no rubber banding), close to the host's", () => NetSmoothTest(Dt)),
        Test("netaudit", "network fixes from the late Nov 2026 audit: 255+ zones, shots keep their look through a pause, a leaver vanishes on every screen", () => NetAuditFixesTest(Dt)),
        Test("steamwire", "playing over a Steam-like wire (join, big messages, full, broken) and the mode and wave Steam friends see", () => SteamWireTest(Dt)),
        Test("decaudit", "fixes from the Dec 2 2026 audit: a hospital packing up keeps the fog in place, a retry keeps an away seat and no doubled Cores or rerolls, a new run forgets breaches and turret wrecks, old saves' retired vendors", () => DecAuditFixesTest(Dt)),
        Test("spinner", "Spinners", () => SpinnerTest(Dt)),
        Test("shielder", "Shielders' shields wearing down", () => ShielderTest(Dt)),
        Test("warden", "the Warden", () => WardenTest(Dt)),
        Test("redvolley", "every boss's red aimed shots warn with a red lane first (RedVolley.cs)", () => RedVolleyTest(Dt)),
        Test("downedby", "what downed a player reaches every game (Msg.DownedBy)", () => DownedByTest(Dt)),
        Test("auditbalance", "the build-card slot, fire-rate cards on held weapons, the halfway reroll, the Healer mending wounds", () => AuditBalanceTest(Dt)),
        Test("bossrules", "boss numbers by mechanics tier (BossRules.cs): summons, escorts, rest pace", () => BossRulesTest(Dt)),
        Test("protocol", "the protocol guard (ProtocolGuard.cs): the wire read/write lines match Golden/protocol.txt for this ProtocolVersion, the version has its history line, Session.IdsHash tells builds with different ids or cards apart (PROTOCOL=update rewrites it)", () => ProtocolGuardTest()),
        Test("everyenemy", "every enemy type, bosses too, through one life over the network (EveryEnemy.cs): spawns, shows on the friend's screen, takes a hit both see, dies and is gone", () => EveryEnemyTest(Dt)),
        Test("lists", "every entry of the smaller lists (ListEntries.cs): each run modifier, path, Boss Hunt and challenge room is complete and plays over the network", () => ListEntriesTest(Dt)),
        Test("stages", "boss stage tables (BossStages.cs): Normal as balanced, Easy without the last stands, fights following their tier", () => BossStagesTest(Dt)),
        Test("holdingcell", "the Warden's net and Holding Cells: guards, the padlock, abilities, the fight pausing, next door, downed inside", () => HoldingCellTest(Dt)),
        Test("botdodge", "smart bots dodge walls of shots and sprint to cross the arena, without overusing either", () => BotDodgeTest(Dt)),
        Test("botgate", "smart bots walk through the Warden's gates' doors", () => BotWardenGateTest(Dt)),
        Test("wardenloot", "the Warden's legendaries: Stun Gun, Warden's Guard and Searchlight", () => WardenLootTest(Dt)),
        Test("flame", "the Flamethrower", () => FlamethrowerTest(Dt)),
        Test("burstsmg", "the Burst SMG: Stitch's three bursts, the lift and the orb, its steps; Mag Dump's grab, magazine, boot and misses, and riding a boss", () => { BurstSmgTest(Dt); MagRideTest(Dt); }),
        Test("cling", "a carrying move on somebody too heavy: the Greatsword wrenched out of them, the Lance hauling you to them (Cling.cs)", () => ClingTest(Dt)),
        Test("rockback", "a push meeting a boss or a Heavy: they rock back where they stand (RockBack.cs); every ability and ultimate that pushes", () => { RockBackTest(Dt); RockCastsTest(Dt); }),
        Test("radiant", "the Radiant Orb: Keep It Up's serve, backhand and spike, presses kept, bounces, healing, the parry", () => RadiantOrbTest(Dt)),
        Test("spiritfan", "the Spirit Fan: Updraft's draw, lift and downburst, presses kept, the parry; the Great Fan: the throw, the turned shots, healing", () => { SpiritFanTest(Dt); GreatFanTest(Dt); }),
        Test("pact", "The Tank Summoner Force Pact ability", () => ForcePactTest(Dt)),
        Test("hydra", "The Summoner DPS Hydra ability", () => HydraTest(Dt)),
        Test("burrower", "Earthquake: a slam, then a Burrower that tunnels through the pack biting each enemy once", () => BurrowerTest(Dt)),
        Test("titan", "Titan: a colossus that rises, winds up and slams, blocks bullets, then crumbles", () => TitanTest(Dt)),
        Test("worldtree", "World Tree: a 100 px tree for 15 s that sends healing butterflies to each ally", () => WorldTreeTest(Dt)),
        Test("healerkit", "Soul Lantern", () => HealerKitTest(Dt)),
        Test("mendpulse", "Mend Pulse: the heartbeat line, one beat each as it passes, its close, reviving, mastered, Greater Mending", () => MendPulseTest(Dt)),
        Test("pillmortar", "the Pill Mortar: its pills (the downed, the hurt, then enemies), the giant one, mastered, Field Surgeon", () => PillMortarTest(Dt)),
        Test("queen", "the Hive Queen", () => QueenTest(Dt)),
        Test("reapers", "the Twin Reapers", () => ReapersTest(Dt)),
        Test("duelist", "the Duelist's three phases and last stand", () => DuelistTest(Dt)),
        Test("lich", "the Lich's three phases and last stand", () => LichTest(Dt)),
        Test("singularity", "the Singularity's three phases and last stand", () => SingularityTest(Dt), () => SingularityCageTest(Dt)),
        Test("herald", "the Storm Herald's three phases and last stand", () => HeraldTest(Dt)),
        Test("eclipse", "the Eclipse's five phases and Totality", () => EclipseTest(Dt)),
        Test("variety", "elite traits and squads", () => VarietyTest(Dt)),
        Test("devourer", "the Devourer's three phases and last meal", () => DevourerTest(Dt)),
        Test("recentruns", "Records > Recent runs: the run's curve, its file, the profile's run log, the breakdowns (by source, enemy, what hurt you, where)", () => RecentRunsTest(Dt), () => RunBreakdownTest(Dt)),
        Test("pacman", "the Pac-Man maze game: maze, steering, tunnel, dots and pellets, the four role ghosts, lives, levels, the ghost house, co-op", () => PacmanTest(Dt)),
        Test("bossarenas", "boss arenas (Docs/BossArenas.md): one per boss, grown per side and drawn in the Cell Editor; the beam-in lands the team in its boss's arena, synced, and beams them back after", () => BossArenasTest(Dt)),
        Test("corelayouts", "core layouts (Docs/Mockups/core-layouts.html): ten floor plans for the Grid core, door lanes and the gate floor clear, one a run, a new one each Campaign map, synced and saved", () => CoreLayoutsTest(Dt)),
        Test("corridorcrowd", "a pack squeezing into a narrow corridor, a crate at your back, heads straight at you and comes up to you", () => CorridorCrowdTest(Dt)),
        Test("guardsteer", "Rioters and veteran Guards chasing you round the hand-made rooms reach you; a Guard flanks only with you in sight (WardenFaction.cs GuardFlank)", () => GuardSteerTest(Dt)),
        Test("channelsteer", "a Rioter pack comes into a half-square (36 px) channel after you: corners hug tight gaps, slim walkers take narrow lines (Layouts.cs TightPad, LayoutRules.cs NarrowR); packs come through a door as narrow at two heights (EnemySpacing.cs GapFirst)", () => ChannelSteerTest(Dt)),
        Test("cratesteer", "enemies walk round the core plans' walls and crates together and reach you, none stuck at a crate or corner", () => CrateSteerTest(Dt)),
        Test("cratedoor", "slim enemies thread the slots of a crate block in front of a door (the Core plan's top door) and reach you", () => CrateDoorTest(Dt)),
        Test("floorgrid", "the 50 px floor grid: the arena floor plans, cell layouts and pit variants, rolled room cover, the Survival room and the Wall Kick panels all sit on it", () => FloorGridTest()),
        Test("wiring", "wiring and placed cameras: door rows turn and mirror, cameras, plates and doors are no traps, the editor's problems, a built cell's plate, door and camera on both machines, the door shut until a player is on its plate, open everywhere, held for someone in its way, shut again", () => WiringTest(Dt)),
        Test("devcells", "Dev Kit DELETE CELL: a cell cut from its box, a line cut in two rooms, a one-cell room off with the rooms after it moved down, every map left sound, host only, players put on floor, the client in step", () => DevCellsTest(Dt)),
        Test("mapreset", "the Campaign map resets after each boss: kits kept, half the spent vectors back, saved", () => MapResetTest(Dt)),
        Test("longrun", "the 100-wave Campaign: two legs a track wave, the boss after every tenth, half XP, saves and continuing, the party's level at the first boss", () => LongRunTest(Dt), () => LongRunPaceTest(Dt)),
        Test("wardenball", "the Warden's iron ball: one each as every phase starts, the snap and a dodge, the slow walk, the chain, shot apart, who is let go, bots", () => WardenBallTest(Dt)),
        Test("wardencage", "the Warden's cage drop (the shadow, the cage, getting out, bots) and his baton charge baited into a wall", () => WardenCageTest(Dt)),
        Test("wardennet", "the Warden's net: its shadow, walking out in time or too late, thrown ahead of a runner, a dodge, no stun under it, two at once, bots", () => WardenNetTest(Dt)),
        Test("wardenbeat", "the Warden's countdown to his next volley, which his moves are timed by: right at any fire rate, the same on a client", () => WardenBeatTest(Dt)),
        Test("queenbeat", "the Hive Queen's countdown to her next volley and which side her bombers take, which her moves are timed by: right at any fire rate, the same on a client", () => QueenBeatTest(Dt)),
        Test("reaperbeat", "each Twin Reaper's countdown to its next volley and which way the spiral's streams leave, which their moves are timed by: right at any fire rate, the same on a client", () => ReaperBeatTest(Dt)),
        Test("singbeat", "the Singularity's countdown to its next volley and which way its spirals' streams leave, which its moves are timed by: right at any fire rate, the same on a client", () => SingBeatTest(Dt)),
        Test("colbeat", "the Colossus's countdown to its next blow (a ring, a boulder, a fissure, a row of rocks, a meteor), which its moves are timed by: right while it's slowed too, the same on a client", () => ColBeatTest(Dt)),
        Test("duelbeat", "the Duelist's countdown to his next volley, whether it's a thrust or a fan, who of the Masquerade's four fires, which way his spiral's streams leave and what his guard turns aside, which his moves are timed by: right at any fire rate, the same on a client", () => DuelBeatTest(Dt)),
        Test("lichbeat", "the Lich's countdown to its next volley (a fan, a ring, a blink, the hands, the storm's next shot, the Final Rite's next ring), which way its storm's streams leave and its soul beam will swing, and when its dead rise, which its moves are timed by: right at any fire rate, the same on a client", () => LichBeatTest(Dt)),
        Test("heraldbeat", "the Storm Herald's countdowns to its next shots (a breather's or the last stand's three, a thunderclap, a crosswind) and to its next strikes (its lightning, rods, arcs, balls, rows, front and cages), which its moves are timed by: right at any fire rate, the same on a client", () => HeraldBeatTest(Dt)),
        Test("devourbeat", "the Devourer's countdowns to its next shots (its spiral's, the last meal's, its hungry rings, its vomit) and to its next lunges, lobs and jaws, when it breathes in and dives, and which way its spiral's streams leave, which its moves are timed by: right at any fire rate, the same on a client", () => DevourBeatTest(Dt)),
        Test("eclipsebeat", "the Eclipse's countdowns to its next shots, flares, rings of shadow, strikes and breathers' volleys, when it flashes, its beams go live and its disk comes out, and which way its spirals' streams leave, which its moves are timed by: right at any fire rate, the same on a client", () => EclipseBeatTest(Dt)),
        Test("wardencycle", "the Campaign's Warden cycle: one lesson a wave (Rioters, guards, shields, gas, tasers, squads, the Riot line) (one guaranteed star enemy each)", () => WardenCycleTest(Dt)),
        Test("checkpoints", "checkpoints and lives: a boss leaves a checkpoint, a wipe with a life left retries from it (score cut), Play again or no lives end the run", () => CheckpointsTest(Dt)),
        Test("variants", "enemy variants: the Rioter's Ball and Chain spawns in its place, slower, and the client sees it", () => EnemyVariantsTest(Dt)),
        Test("coredrops", "weapon variants: what runs and hunts pay in Cores, the glowing Core Carrier", () => CoreDropsTest(Dt)),
        Test("jukebox", "the music player: stepping through your tracks, the music folder and its WAV decoder, clips from the Unity project, the Music Pack's boss slots, music by file name", JukeboxTest, AutoTracksTest, MusicBossTest, MusicNamesTest, CustomMusicTest, ProjectClipsTest),
        Test("saves", "saved runs (continuing them, in co-op) and the profile; recovered save and file failures reach the log (Diag.cs)", () => SavesTest(Dt), () => ProfileTest(Dt), DiagTest),
        Test("favorites", "saved favourite loadouts: slots, names, the profile's fav lines, loading one over the network, perks", () => FavoritesTest(Dt)),
        Test("colossus", "the Colossus's three phases, stomp rings, plates and last stand", () => ColossusTest(Dt)),
        Test("bosssound", "boss sound cues", () => BossSoundTest(Dt)),
        Test("bossentrances", "each boss's entrance: alone, unhurt, at its own length, the same on a client", () => BossEntrancesTest(Dt)),
        Test("bosses", "every late boss's mechanics, victory and endless", () => BossMechanics(Dt)),
        Test("latewaves", "waves 25-50: each late boss beaten, victory and endless", () => LateWaves(Dt)),
        Test("exploit", "parking a blocker on a boss", () => ExploitTest(Dt)),
        Test("nimbus", "the Nimbus (Nimbus.cs): its cloud, rain, strikes and the Eye of the Storm", () => NimbusTest(Dt)),
        Test("spiritchalk", "the Spirit Chalk (SpiritChalk.cs): the crane, the fox, the tiger and their timing; Whale Breach (throws them up, lands on them, healing rain); its cards and the bot", () => SpiritChalkTest(Dt)),
        Test("tsunami", "Tsunami: the wave, wet, the slow, lightning arcing to every wet enemy, wearing off, the mastered return", () => TsunamiTest(Dt)),
        Test("charged", "Charged: lightning charges, charged enemies conduct, wet and charged ones short out", () => ChargedTest(Dt)),
        Test("steam", "Steam: wet and burning turns to steam, the cloud scalds and jams, refreshes, ends", () => SteamTest(Dt)),
        Test("elementstatus", "Brittle and Dazzled (the Elementalist's earth and light), Flame Wall burning, Healing Rain wet, Vortex wind", () => ElementStatusTest(Dt)),
        Test("wind", "Wind reactions: Wind Chill on wet enemies, Fan the Flames on burning ones, once a second", () => WindTest(Dt)),
        Test("chill", "Slowed vs Chilled: plain slows never freeze, ice slows and chills, the third freezes and lifts the slows", () => ChillTest(Dt)),
        Test("elementguns", "The Flamethrower's variants: the Water Gun splashes wet, the Gale Gun slices and slows", () => ElementGunsTest(Dt)),
        Test("holycross", "Consecrate's Holy Cross: it grows as it flies, heals and hastens allies, hurts, slows and knocks back enemies, hits each once, the mastered fan", () => HolyCrossTest(Dt)),
        Test("engineer", "the Engineer: one robot weapon a role (the forges gone), Drag Pylon (slows, one at a time, 320 px reach) and Breach (the blast; a room behind the Expanding arena's wall)", () => EngineerTest(Dt)),
        Test("arcanist", "the Arcanist: Dancing Blades (launch, dance, recall), Runic Array, Telekinetic Crush, Kinetic Field; Orbit Shards (cut, Shard Guard), Kinetic Grasp (hold, throw), Grand Sigil (rim freeze, release); Glyph Stylus heals, Arcane Tether, Sanctum Sigil", () => ArcanistTest(Dt)),
        Test("engbots", "the Engineer's robot weapons: a click summons the role's robot (sent at the enemy clicked), it shoots and draws enemies, rebuilt-able after 8 s; the Vector Blade's swipe, the Iron Fist's shove, the Stasis Gun's held field; the Medic Bot heals", () => EngineerBotsTest(Dt)),
        Test("cover", "Deployable Cover: a row of seven plates from the middle out, throwing whoever stands there; pressed again it marches on, twice, for nothing; shots wear the plate they hit; plates left out at walls and crates; two rows; a guest's; folding at wave end; mastery and its card", () => DeployableCoverTest(Dt)),
        Test("covercharge", "boss charges into Deployable Cover: the Warden, Colossus, Duelist, Devourer and a Twin Reaper all stop at the plates, ringing them and rocking back, and run on with none there", () => CoverChargeTest(Dt)),
        Test("aimpick", "The aim pick: a placed or targeted ability's key brings up a ghost, the click casts it at the cursor, the key again, right click or Esc cancel with nothing spent, the setting off casts at once, Aeroaegis picks the player under the cursor", () => AimPickTest(Dt)),
        Test("vest", "Tactical Vest: the DPS Soldier's 4th choice, 3 random gadgets popped onto a 50-90 px ring, yours to grab and use like any gadget, the rest fizzling after 12 s, replicated, mastered (4, no fizzle)", () => TacticalVestTest(Dt)),
        Test("decoy", "Decoy Dummy: the Healer Soldier's 4th choice, three charges, put down in front of you with a hop back, up after 0.46 s, regular enemies within 240 px run to it and hold their fire (not heavy ones, bosses), blows and shots wear it, it bonks back, three at most, deflating, replicated, mastered, Double-Ply", () => DecoyDummyTest(Dt)),
        Test("perfectdodge", "Perfect dodge: a dodge started up to 0.12 s before a shot or a leap lands gives the dodge back and takes 2 s off the ultimate, once, for the host and a guest", () => PerfectDodgeTest(Dt)),
        Test("parryopen", "a perfect parry leaves the attacker open: 1.5x damage for 2 s, a boss at most once every 6 s", () => ParryOpenTest(Dt)),
        Test("counterhit", "Counter hits: a fresh hit on an enemy winding up cancels the attack and deals 20% of its health on top; every wind-up it covers", () => CounterHitTest(Dt)),
        Test("flow", "Flow: kills and good timing fill it, a hit halves it, it multiplies score up to x4 and adds rank XP", () => FlowTest(Dt)),
        Test("bossgrades", "Boss grades: each player's S to C or Flawless by health lost, in the wave report, the run stats, the save and the profile", () => BossGradesTest(Dt)),
        Test("graze", "Graze: an enemy shot skimming past a player (within 16 px of the hit circle) counts once and takes 0.3 s off their ultimate; far misses, hits, invulnerability and a second shot in the 0.2 s gap don't; a client's own game takes it off (Msg.Graze)", () => GrazeTest(Dt)),
        Test("sanctumglass", "Sanctum Glass: the Healer Knight's 4th choice; the pane turns enemy shots (red aimed too) into motes that heal the most hurt player, your shots pass, cap 120 then it shatters, Rose Window, mastered, replicated, going down", () => SanctumGlassTest(Dt)),
        Test("galewall", "Gale Wall: the Elementalist DPS's 4th choice; the lens catches enemy shots as charges (cap 40), a second press or the timer unleashes a cone of 40 + 6 per charge, mastered, replicated, going down", () => GaleWallTest(Dt)),
        Test("waterward", "Water Ward: the Healer Elementalist's 4th choice; 2 drops a cast fall then circle (max 10, no cast at 10), even spacing, splash (12 + wet 52 px), burst on a shot (wet 72 px, not red shots), mastered, replicated, going down", () => WaterWardTest(Dt)),
        Test("harvest", "Crimson Harvest: rips 20 and the blood of every enemy into a ball, a 5 s hold, a second press throws it for a blast that scales with the blood", () => HarvestTest(Dt)),
        Test("bloodfreeze", "Blood Freeze: 25% health, a charge then a 260 px wave that freezes every enemy it reaches for 5 s (bosses 3 s), no damage, allies untouched, Hungry Earth, mastered +25% damage", () => BloodFreezeTest(Dt)),
        Test("flood", "Flood, the Tank Elementalist's 4th choice: the 4th lobby key (only that class, clamped elsewhere), the blow 0.3 s after the press, its jets (10 damage, thrown up 0.6 s and 60 px back, each once, heavies stay), a 190 px pool for 6 s, 40/20% slow, wet while in and 3 s after, lightning arcs, draining does nothing, Deluge and High Tide", () => FloodTest(Dt)),
        Test("deployturret", "Deployable Turret, the DPS Soldier's 4th choice: the 4th lobby key, a drop that roots you, no rounds while unfolding or without Fire, a lane that pierces 2, the spool-up, the overheat and the 160 px blast, folding quietly when you go down, mastery (14 s, pierce 4)", () => DeployTurretTest(Dt)),
        Test("cannoncall", "Cannon Call, the DPS Knight's 4th choice: the 4th lobby key, the 420 px mark, one effect a ball on both screens, 70 in the core and 35 to the edge after the fall, the shove and stun, half the cooldown back for 3 kills, mastery (three balls) and Siege Powder", () => CannonCallTest(Dt)),
        Test("thornbloom", "Thorn Bloom, the DPS Hemomancer's 4th choice: the 4th lobby key, the 12% cost, twelve needles on both screens landing on arrival (45 and a bleed stack, the first enemy only), the tendril chain (30, 20% less a jump, 3 jumps, never the same enemy twice), mastery (5 jumps) and Thornwork", () => ThornBloomTest(Dt)),
        Test("chakra", "Chakra Reserves, the Healer Ninja's 4th choice: the 4th lobby key, the heal (40 + 15% missing), the Chakra Surge (faster moving and attacks, both screens), the teammate's cooldowns refreshed on their own game but not the ultimate, nobody in reach (half on you, no refresh), going down ending it, Deep Reserves and mastery", () => ChakraReservesTest(Dt)),
        Test("mendingweb", "Mending Web, the Healer Summoner's 1st choice: the wall snap and pair rules, the two-click pick over the network (cancel, nothing spent), the web on both screens after the spider's build, its heal, slow and poison, 3 a caster, bots", () => MendingWebTest(Dt)),
        Test("octopus", "Octopus Familiar, the Healer Summoner's 4th choice: the 4th lobby key, the pick (press, click a player, the key again cancels), the octopus on that player on both screens, 8 slaps at once in reach (16 and a heal), its health (shots, the ink burst), its 60 s, one per caster, Three Hearts and mastery", () => OctopusFamiliarTest(Dt)),
        Test("fieldtraining", "Field Training, the Soldier's class passive: 4 cards a level-up offer (5 at most with Wide Choice), a free reroll each wave up to 3 held, on both screens; not for other classes or a Wildcard", () => FieldTrainingTest(Dt)),
        Test("callings", "Callings: the cards and pool rules (one a run, its cards after it, the capstone after both, Summoners only), the level-5 guarantee and role weighting; the spider, fairy and demon on both screens, Spider Queen, Hellfire", () => CallingsTest(Dt)),
        Test("soldiercallings", "Soldier Callings: 9 Callings, 3 a role (each role only its own), the guarantee; Replace (Siege Cannon, Railspike), second slot (Nano Sprayer, swapped from the client), the mounts (Flak Mount, Lifeline Tether, Shoulder Minigun) on both screens", () => SoldierCallingsTest(Dt)),
        Test("bamboo", "Bamboo Grove, the Tank Ninja's 4th choice: the 4th lobby key, the wind-up, the wave reaching near before far (40 and a stun, heavy enemies less), the bleed once the stun ends, nothing past the radius, the fence holding enemies out and stopping shots, mastery (6 s fence) and Rhizome", () => BambooGroveTest(Dt)),
        Test("siegebell", "Siege Bell, the Tank Knight's 4th choice: the 4th lobby key, the sound, braced (rooted, 25% less damage) while it rings, tolls 1 and 2 (8 and a flinch within 120 px), the shockwave reaching near before far (20, a shove, a 2.5 s stun, heavy enemies less), nothing past 260 px, mastery (3.5 s, shots erased) and Great Bell", () => SiegeBellTest(Dt)),
        Test("clotcrystals", "Clot Crystals, the Healer Hemomancer's 4th choice: the 4th lobby key, 15% health, three crystals round you, none eating while they rise, a shudder and a jerk eating a shot in reach (its damage off the crystal, you untouched), shots out of reach left alone, one crystal a shot, a worn crystal shattering, the other screen seeing the hit, the 12 s melt giving back 10%, mastery (4), Hard Clot", () => ClotCrystalsTest(Dt)),
        Test("bloodtotem", "Blood Totem, the Tank Hemomancer's 4th choice: the 4th lobby key, 6% health, a totem at the cursor (at most 420 px out), its hands holding everyone within 180 px once risen (40% speed), no stacking, both screens agreeing, 3 at most (a 4th bursts the oldest), 14 s, mastery drain, Bloodroot", () => BloodTotemTest(Dt)),
        Test("flashfire", "Flash Fire, the DPS Elementalist's third ultimate (key 2): the kindle, the ring reaching near before far (100, slowed 40%, heavy enemies less), nothing past the radius, the ground hurting 25 a second for 8 s, going out and leaving what is in it burning, mastery (11 s) and Backdraft", () => FlashFireTest(Dt)),
        Test("stampede", "Stampede, the Tank Summoner's 4th choice: the 4th lobby key (that class only), a 7-beast line charging 320 px, trample 20 once (heavies hurt, not shoved), the shove, the wall slam (+15, stun), the herd fading on every screen, Thundering Herd, the mastered herd charging back", () => StampedeTest(Dt)),
        Test("claymore", "Claymore, the DPS Soldier's 3rd choice: the 3rd lobby key, two charges, the mine at the cursor (220 px reach) facing away, the arming, the trigger cone, the wide blast (140, less with distance, nothing behind), the shove, three at most, Shaped Charge and mastery (a second blast)", () => ClaymoreTest(Dt)),
        Test("senbon", "Senbon Seekers, the DPS Ninja's 4th choice: the 4th lobby key, three needles a cast up to 9 (nothing at 9), no timer, launching only within 200 px, the hit (20 and a poison stack, used up), two per enemy at most, poison to 5 stacks, flying back when its enemy dies, other screens, going down, Hidden Needles, mastery (12)", () => SenbonTest(Dt)),
        Test("landshark", "Land Shark, the DPS Summoner's 4th choice: the 4th lobby key, the puddle at the cursor (420 px reach), the bite (120 once and a stun, heavies too), only what is in the puddle, the drain, Great White and mastery", () => LandSharkTest(Dt)),
        Test("rod", "Lightning Rod and the lobby's ultimate choice: the pick reaching the run and saves, 80% cut, taunt, a bolt per hit with 2 arcs, the per-enemy cap, wet arcs, ends on time or on going down", () => RodTest(Dt)),
        Test("stonecolossus", "Stone Colossus: key 2 of the Tank Elementalist's Ultimate row, the rise, 70% cut, taunt, stomps, the slam, the crumble's boulders, ending on time or going down, mastered and Bedrock", () => StoneColossusTest(Dt)),
        Test("ritual", "Blood Ritual: key 3 of the DPS Hemomancer's Ultimate row, the sigil at the cursor clamped to 320 px, 15% paid over the inscribe, the open sigil slowing, a burst of 8 then 4 a second (24 out, 40 in all), both screens, claws bleeding and taunting (not bosses), swatted imps popping, the close healing 1% an imp, broken by going down, the imps going with the sigil, mastered", () => BloodRitualTest(Dt)),
        Test("bloodgolem", "Blood Golem: key 2 of the Tank Hemomancer's Ultimate row, the gather (stacks torn off, the rest paid), coats soaking and shedding, Golem Fist and the Slam, Hurl Clot, kills growing a coat, the collapse, ending, mastered", () => BloodGolemTest(Dt)),
        Test("vortex", "Vortex: key 3 of the Tank Elementalist's Ultimate row, the wind-up, swirl and pull, the fringe, heavies, 45 a second, shots swept away, the fling, going down, mastered", () => VortexTest(Dt)),
        Test("ravager", "Blood Ravager: key 1 of the DPS Hemomancer's Ultimate row, the cast (9 s, 1.8x speed, the weapon away), a click lashing the free leg nearest an enemy in reach, up to 3 at once on different enemies, the walk's stomps and the ram, a client's click, ending on time and going down, mastered", () => BloodRavagerTest(Dt)),
        Test("ballista", "Ballista: key 1 of the DPS Knight's Ultimate row, the drop and landing slam, a teammate mounting and leaving over the wire, one rider at a time, the seat, bolts on Fire every 0.9 s through two in line (off-line untouched, knocked along, enemy shots knocked down), 30% of the rider's hits on it, breaking after the last bolt, folding away, mastered and Windlass", () => BallistaTest(Dt)),
        Test("boil", "Blood Boil: key 2 of the DPS Hemomancer's Ultimate row, the cast (10 s), the 7% a second drain and its 5% floor, speed, fire rate and damage growing as health falls, back to normal at the end with the health kept, pressing again, going down, mastered, the client", () => BloodBoilTest(Dt)),
        Test("rockgloves", "Rock Gloves: key 3 of the DPS Elementalist's Ultimate row, the gather, held jabs along the fist's path, the rate, the Haymaker every 8th, the weapon away, the client's view, the shards, going down, mastered, Granite Knuckles, the bot's rule", () => RockGlovesTest(Dt)),
        Test("excalibur", "Excalibur: key 3 of the DPS Knight's Ultimate row, the draw and the lake flung out, the Heave, the Spin and the Chop (who each hits, the shots they cut, the sword stuck), starting over, the weapon away, the client's view, the Round Table, going down, mastered, the bot's rule", () => ExcaliburTest(Dt)),
        Test("livingbolt", "Living Bolt: key 1 of the DPS Elementalist's Ultimate row, the channel, dashes that shock and leave residue, the lockout, the weapon away, a client's dash, the discharge, going down, mastered", () => LivingBoltTest(Dt)),
        Test("heartbeat", "Heartbeat: key 1 of the Healer Hemomancer's Ultimate row; three beats each paying 8% of max health down to 15%, each wave hitting an enemy in reach once (not past 320 px), a wave's kill always dropping a blood orb, the end on time and going down, mastered, the client", () => HeartbeatTest(Dt)),
        Test("garden", "Blood Garden: key 3 of the Healer Hemomancer's Ultimate row; 30% of current health for 12 seeds 60-260 px out (16 mastered), the saplings rooting, enemies in an aura slowed 40% and siphoned 12 HP/s, the bulb bursting at 60 into a blood orb anyone can drink (25 HP), withering after 12 s, the client, the bot", () => BloodGardenTest(Dt)),
        Test("swarmheart", "Heart of the Swarm: key 2 of the Healer Hemomancer's Ultimate row; a heart at the cursor that follows it, six beats every 1.5 s, each healing allies within 300 px 8% (11% mastered) and pulling enemies in reach 70 px (not heavy ones), no cost, the end on time and going down, the client", () => HeartOfTheSwarmTest(Dt)),
        Test("conduitweb", "Conduit Web: key 3 of the Healer Elementalist's Ultimate row; the circuit (every enemy in reach, three arms from the hand, each joining the closest point in it), the field bursting out, enemies wired, hurt, held stunned and shocked harder the longer they're wired, walking in, bosses not stunned, teammates healed, the stun after it ends, going down, mastered, the bot, the client's view", () => ConduitWebTest(Dt)),
        Test("eyeofcalm", "Eye of Calm: key 2 of the Healer Elementalist's Ultimate row; the spin-up, allies in the eye healing, enemies put out of the eye and drifting round the wall, slowed and hurt, heavies, shots swept and red ones only in the eye, your speed, the final gust, going down, mastered, the client's view", () => EyeOfCalmTest(Dt)),
        Test("blizzard", "Blizzard (Blizzard.cs): on the key, the breath that turns with you, the front running down the lane, its edges, 25 a second, light enemies carried off and frozen, heavies only hurt, the arena's edge, the melt, mastered, Whiteout; a guest sees the same lane", () => BlizzardTest(Dt)),
        Test("flamewall", "Flame Wall (FlameWall.cs): goes with your aim until it tears, when it stands, the shots it burns up and the ones it lets out, what crossing it does, its end, Inferno, mastered, the arena's edge; burning ground", () => FlameWallTest(Dt)),
        Test("meteor", "Meteor (Meteor.cs): the key held grows it over the cursor and drags the light ones in, at half speed; let go it drops, a tap and a full one; heavies stay put, light ones are thrown; going down, holding too long and a guest's key; the bot; mastered", () => MeteorTest(Dt)),
        Test("staticbubble", "Static Bubble: key 1 of the Healer Elementalist's Ultimate row; enemies put out, shoved, hurt and feeding it (heavies too), shots eaten, allies inside safe, the growth, the full burst and Static Rush for those in it, the smaller pop on time, going down, mastered, the client's view", () => StaticBubbleTest(Dt)),
        Test("astral", "Astral Projection: key 1 of the Healer Ninja's Ultimate row; the body can't be hurt, can't move and enemies drop it, the host healed and sped up, the spirit's lean and astral bolts (the weapon away), right click switching round the team, a host going down, riding your own body alone, the end, mastered and Astral Bond", () => AstralProjectionTest(Dt)),
        Test("arcdps", "Sigil of Ruin and Phase Step: the DPS Arcanist's 1st-ability keys 2 and 3; the mark storing 40% of hits and bursting on time or on death (half around it), the client seeing it, nothing in reach; the blink, its rune's delayed blast and shove, two charges; the Arcanist's Rare cards (Deep Mark, Unstable Rune, Crushing Will, Heavy Knot, Soul Anchor; Deep Possession in possess)", () => ArcanistDpsTest(Dt)),
        Test("riftgrimoire", "the DPS Arcanist's Rift Orb (lob, land, pull, grind, Alt collapse, two at once, fizzle, heavies slowed) and Grimoire (Bolt pierce, Chain arc jumps, Nova shove, page turns, Alt hold at 60%)", () => RiftGrimoireTest(Dt)),
        Test("possess", "Possess: the Healer Arcanist's 1st-ability key 2; taking over the enemy at the cursor, the statue, moving it, its attack and Soul Siphon, hits redirected, enemies dropping you, letting go (hollowed), the time running out, nobody in reach", () => PossessTest(Dt)),
        Test("cranes", "Hundred Paper Cranes: key 2 of the DPS Ninja's Ultimate row; the ring that follows you, none leaving in the gather, one every 0.03 s after, the healthiest first then spread out, 10 a crane, waiting with no enemy in reach, re-picking when the enemy dies, the end, going down, mastered (130), Thousand Folds, the client's view, the bot", () => HundredPaperCranesTest(Dt)),
        Test("onimask", "Oni Mask: key 3 of the DPS Ninja's Ultimate row; 10 s of +30% speed, +40% damage on your hits, +50% max health; kills adding 0.5 s (elites 2 s) up to 25 s; the end, going down, mastered, the client's view, the bot", () => OniMaskTest(Dt)),
        Test("pressurepoint", "Pressure Point Press: key 2 of the Healer Ninja's Ultimate row; the Mark, a blink to each marked enemy pressing it (30, a 2 s stun, poison), each press healing the most hurt teammate, heavies slowed, the Seal, mastered, Hundred Meridians, the bot", () => PressurePointPressTest(Dt)),
        Test("clonemedics", "Shadow Clone Medics: key 3 of the Healer Ninja's Ultimate row; a clone on every player for 10 s with 120 + 6 a wave health, on every screen; its heal; it steps into shots aimed at its player (red too), not at others; broken with its fade heal; recast, time, between waves, mastered", () => ShadowCloneMedicsTest(Dt)),
        Test("shadowgong", "Five Shadow Gong: key 3 of the Tank Ninja's Ultimate row, the gong and the strike, enemies in reach stunned (not heavies), 5 shadows x 3 cuts on the 15 nearest landing at once on the sheathe (120, heavies 60), a client seeing it, spare cuts going round fewer enemies, the smoke slowing moves and shots 40%, the wave ending it, mastered (4 cuts each), Temple Bronze, the bot", () => FiveShadowGongTest(Dt)),
        Test("sacrifice", "Sacrificial Ritual: key 3 of the Tank Hemomancer's Ultimate row, the rite (rooted, unhurt), the death (1 HP, the body left), the spirit (40% faster, unseen, unhurt, shots through), the scythe (40, 150° to 70 px, the weapon away), kills storing 10% (a boss 5), the return to the body, 1 HP with none, the cap, ending in the rite, mastered, the bot", () => SacrificialRitualTest(Dt)),
        Test("spiritavatar", "Spirit Avatar: key 2 of the Tank Ninja's Ultimate row, the rise, 60% cut, taunt, shots swallowed, the Moon Cleave (wind-up, 200° sweep, 80, stun, push, heavies half, bosses unpushed), the release, going down, mastered and Kami Vessel", () => SpiritAvatarTest(Dt)),
        Test("icearmor", "Ice Armor: 80 damage soaked before health for 6 s, a close attacker chilled and a shooter not, ending on time, used up and on going down, the mastered burst near you only, fading out on other screens", () => IceArmorTest(Dt)),
        Test("juggernaut", "the Juggernaut Suit and the lobby's Ultimate row: the pick reaching everyone and clamped, armour before health, a flak shard per bullet, the slow and taunt, ending on time, armour 0, going down and between waves, saved runs", () => JuggernautTest(Dt)),
        Test("saferoom", "the Safe Room: the Healer Engineer's ultimate placed like the Field Hospital (the pick, a Safe Room cell on every game, a minute through the wave's end, the eject, gone with a map reset, the tent outside a Grid run), its heal and 30% cut (45% mastered) over the whole cell, 3 Medkits that go with it if left, no gate", () => SafeRoomTest(Dt)),
        Test("hospital", "the Field Hospital: the Healer Soldier's key 1, the pick's free and taken door spots, the cell opened as a room on every game, its shrine (once each, 25% past max), orbs that stay inside and come back, the gate keeping enemies and shots out, nothing built off it, a full minute through the wave's end, gone with a map reset, everyone put out and the room taken off with parents kept, the tent outside a Grid run", () => FieldHospitalTest(Dt)),
        Test("supplydrop", "the Supply Drop: the Healer Soldier's key 2, the flare at the cursor clamped to 520 px, nothing for 1.5 s, then the landing's damage and stagger within 90 px only, the open zone speeding movement, fire and cooldowns (not the ultimate) for everyone inside on every screen, health packs every 2 s (4 at most), the buff ending on stepping out and the zone after 12 s", () => SupplyDropTest(Dt)),
        Test("armordrop", "the Armor Drop: the Tank Soldier's key 3, the flare at the cursor clamped to 520 px, nothing for 1.6 s, then the landing's damage and stagger within 110 px only, 3 vests (4 mastered) 70-110 px out on every screen, a vest setting armor to 50 (no stacking), armor before health and after the Juggernaut Suit's, no regeneration, a refill, the crate folding once the vests are taken or after 20 s", () => ArmorDropTest(Dt)),
        Test("rocketdrop", "Rocket Drop: the DPS Soldier's key 3, the pod at the cursor clamped to 220 px, nothing for 1.1 s, then the slam (120 within 90 px), only its owner taking the launcher, 85% speed, rockets every 0.6 s in place of the weapon bursting on the first enemy or the cursor (150 falling to 60 at 190 px), the fire pool, every screen, 10 s, mastered 13 s and bomblets, down drops it", () => RocketDropTest(Dt)),
        Test("rescuehounds", "Rescue Hounds: the Healer Soldier's key 3, six dogs coming in on every screen, one a grunt (pinned, not moving, bitten to death) and two a brute, a boss bitten but never held, 50 health to a hurt teammate from one dog, a downed one dragged over by their own game and stood up at half, going on while you're down, the howl and off on time, mastered eight for 15 s", () => RescueHoundsTest(Dt)),
        Test("banners", "the Knight banner ultimates: Aegis Standard (Tank key 3: an 80-point shield inside that soaks hits, waits 1.5 s, regenerates and fades outside), Pilgrim's Standard (Healer key 1: 4% a second inside), War Standard (DPS key 2: 40% faster, 25% harder, both screens), pressing again lifts it and starts the cooldown, going down lifts it, 60 s at most", () => KnightBannersTest(Dt)),
        Test("helicopter", "the Attack Helicopter: the DPS Soldier's key 1, the pick reaching the run, a fly-in with no fire, then one target at a time nearest you within 560 px at 20 rounds of 8, the next once it dies, twin guns on two targets mastered, the other screen sees it, ends on time, going down and between waves", () => HelicopterTest(Dt)),
        Test("literaltank", "A Literal Tank: the Tank Soldier's key 2, the pick reaching the run, 400 armour before health, 75% speed, abilities locked, a shell every 0.9 s (75 on a hit, 45 round it, a burst at the cursor), small enemies crushed and heavies shoved, the wreck blowing up on time, mastered 550, ending on armour 0, going down and between waves", () => LiteralTankTest(Dt)),
        Test("trojanhorse", "Trojan Horse: the Tank Knight's key 1, the pick reaching the run, the roll at 90 px/s shoving enemies aside and parking at the edge, climbing in (Interact and Msg.HorseBoard), unhurt and abilities locked inside, an arrow every 0.35 s for 16, everyone in: enemies go for the horse and wear it, shots stopping on it, breaking (thrown out, untouchable), Sally Forth on time (+25% damage, enemies shoved), the cooldown waiting, mastered 40% health, ending between waves", () => TrojanHorseTest(Dt)),
        Test("ironarmadillo", "Iron Armadillo: the Tank Summoner's key 2, the pick reaching the run, the curl (rooted), rolling toward the cursor with speed building, no damage taken, abilities locked, hits by speed that fling enemies and stun Heavies, shots ricocheting off the shell, a fast wall hit bashing, the uncurl slam on time, mastered 13 s, ending quietly on going down and between waves", () => IronArmadilloTest(Dt)),
        Test("dogma", "Dragon's Dogma: the Tank Ninja's key 1, the pick reaching the run, regular enemies devoured whole, heavies bitten for 150 once per 1.2 s, shots swallowed, home and ended with its body drained, 7 s and 3% heals mastered, ends on going down and between waves", () => DogmaTest(Dt)),
        Test("tithe", "Vein Tithe: an artery to every enemy on screen, held for 15 s, a per-enemy health drain, a slow, 40% less damage, and the burst as the heart is crushed", () => TitheTest(Dt)),
        Test("bloodbath", "Bloodbath and the lobby's ultimate pick: 15% cost, a 170 px pool for 10 s, 50/35/20% slow, a bleed only while in it, 25% back with no extra 3%, 20% guard, Blood Price, ends on time or between waves (not on going down), the pick reaching the run", () => BloodbathTest(Dt)),
        Test("rain", "Sanguine Rain: a 1.8 s siphon costing 12%, rings that heal every ally 3% a tick for 10 s, the healer's 3% drain, cancel by pressing again, the 15% floor", () => RainTest(Dt)),
        Test("slamfire", "the Scattergun: Slamfire's six blasts, each sooner, the sixth throwing them back, and Skeet's grenade shot over their heads", () => SlamfireTest(Dt)),
        Test("tankalts", "the Tank Soldier's Alt fires: Skeet (three grenades, tossed up, a burst that stuns), Fire for Effect (three shells up, down at the cursor; a stun stops it), Beanbag (loaded, throws who it hits into the others, slides you back)", () => TankAltTest(Dt)),
        Test("blowback", "the Twin Rifle's Blowback: hits load two, the blast, the throw back and the rounds on the way, a stun ends it", () => TwinBlowbackTest(Dt)),
        Test("grenadelauncher", "the Grenade Launcher: Fire skips a grenade to the cursor (three touches, the last throws light enemies up), six to a drum then a reload; Alt, Danger Close: six up and down round the cursor, a 9 s cooldown; the Smoke Bomb gadget's cloud jams a regular enemy and slows it, a mini-boss is only slowed; the other screen sees it", () => GrenadeLauncherTest(Dt)),
        Test("pistolwhip", "the Revolver's Alt Pistol Whip stuns the pack in front then cools down; holding Fire loads Fan the Hammer a round at a time, letting go fans them, the parry drops a load", () => PistolWhipTest(Dt)),
        Test("railgun", "the Railgun: hold to charge a beam (tap to full, perfect), pierce, the ricochet off the edge, heat from every shot seen by the other screen, Heat Dump's cone burns, shoves and empties the meter", () => RailgunTest(Dt)),
        Test("needles", "Acupuncture Needles: the Pincushion (two throws, a leap of five shared out, the palm thrust that drives every needle out; a parry drops a move; needles in a hurt teammate heal, seen on the other screen) and the Straw Doll (binds those near the cursor, three stabs and a nail on all of them, heavies hurt but not held, heals the most hurt, a parry drops it, a client's works)", () => NeedlesTest(Dt)),
        Test("ofuda", "Ofuda: Fire's Paper Serpent flies out after its wind-up and keeps to its reach, coils round an enemy and hits it every tick, heals allies beside it, stops small shots at a charm each, falls apart when let go, all seen on the other screen; Alt's Torii Gate burns enemy shots, makes your shots and the serpent hit harder, and heals and speeds up whoever walks through, once", () => OfudaTest(Dt)),
        Test("hivecenser", "the Hive Censer: held Fire pours insects from the cursor that settle into swarms (up to four, 9 s each, 900 kept), a swarm wraps an enemy for damage scaled by its size and a slow, shells teammates in chitin that soaks hits and wears off, Alt sends every swarm to the cursor (6 s cooldown)", () => HiveCenserTest(Dt)),
        Test("flamestream", "The Flamethrower and its variants as held streams: the stream runs to the cursor all the way round you (360) and hits what it touches, a tap sends one wave, Alt breaks it into a ball that follows the cursor and bursts on release or when worn out, then the weapon relights; the Water Gun's tip splashes, the Gale Gun's fan is wide", () => FlameStreamTest(Dt)),
        Test("staticshock", "Static Shock: the held cone wires up to six enemies into a circuit and shocks them harder the longer they stay, a teammate in it gets Overcharge (faster moving, firing and shots for 10 s, seen by the other screen); Alt's Arc Cannon rolls through enemies and teammates and bursts at the cursor with a stun, 5 s cooldown", () => StaticShockTest(Dt)),
        Test("twinpistols", "the Twin Pistols: Juggler (six rounds from the hand while the other gun is in the air, then both; up there it shoots whoever is close), Downpour (a leap over them, 24 rounds straight down, light ones thrown up, 8 s), the other screen sees them", () => TwinPistolsTest(Dt)),
        Test("doublebarrel", "the Double Barrel: left then right barrel, 9 pellets each that pierce, two shells then a break-open reload, damage falls off with range, the other screen sees the reload, Fire pressed on the snap loads shells that burn (a guest's too), Alt is one cone that throws, slides you back and cools down", () => DoubleBarrelTest(Dt)),
        Test("arclock", "Arc Lightning's lock-on chain: holding tags the enemy in the cone nearest the cursor, then each the one nearest the last tagged, up to ten, tags stick outside the cone, letting go chains through them in order for 16 + 4 a tag and a stun, nothing tagged fizzles; Forked Volley hits the three nearest the cursor, then cools down", () => ArcLockTest(Dt)),
        Test("honeybee", "the Honeybee Staff: a click sends two bees from the cursor, each stings the nearest enemy once and dies (or fizzles), off your honey they turn golden (half as much again, a splash, a puddle), the cap, held Alt sprays honey puddles that slow and drain the meter, an enemy dying in honey bursts into free bees, the other screen sees it, Bigger Hive", () => HoneybeeTest(Dt)),
        Test("icespin", "Ice Shards' Shard Spin: held Alt spins the orbit as a contact ring that cuts and chills what touches it, the shards stay, the guest sees it, letting go ends it", () => IceShardSpinTest(Dt)),
        Test("dragonfang", "the Dragon Fang Kunai: Quick Draw (a throw every 0.3 s, two out, kept clicks, fast launch with your run), one bite with no cards and Dragon's Hunger to 12, 12 bites each 10% harder, a lone target bitten again off the edges, the last bite bursts, the mark, +2 bites an extra projectile", () => DragonFangTest(Dt)),
        Test("stonespear", "the Stonespear: Fire slams (wind-up, damage round you, six spears up), then throws the risen spear nearest the cursor (pierces one), Alt sends the rest curving in on the enemy nearest the cursor, the next slam waits, the other screen sees the spears and the lock, Tectonic adds a spear a side", () => StonespearTest(Dt)),
        Test("bloodbrawler", "the Blood Brawler: Fire near an enemy lands the seven-move string (costs, shove, airborne, bleed, pull, heal), it sticks to the mark and carries on when it dies, starts over, nothing fires without a target; Alt, the Puppet Flail: grabs, swings it into the others, slams it where you aim, hammers a heavy one; Puppeteer", () => BloodBrawlerTest(Dt)),
        Test("implosion", "the Implosion: three presses hook three moons out of one enemy (22 each), which cut who they pass once (12), start over on another, hold then go; the fourth holds it, pulls the others in, lands them (18 each) and blasts (90, 55 round it, thrown up); Alt's Dead Weight lifts a circle and brings it down (90, then 40), 9 s cooldown", () => ImplosionTest(Dt)),
        Test("needleswarm", "the Needle Swarm: full and free when it comes out, siphoned for health (not under 15%), shots break needles on the ring, held Fire sends the flock to the cursor to cut everything on each pass (Murmuration), home when let go, weaker when thin, Alt's Iron Maiden holds, pierces twice and cools down, the other screen, putting it away", () => NeedleSwarmTest(Dt)),
        Test("embolus", "the Embolus Spears: Crosscast out and back (42 a pass, 12% health given back on the catch), Clot Rain (30, then a 90 burst that heals), Pinwheel all round you, the chain held and left, a parry, a wall, extra projectiles, the Great Embolus (100, 130, 10 s), Burst Vessels, putting them away", () => EmbolusTest(Dt)),
        Test("vowguard", "the Vowguard: chains packed, saved and sent to both screens, each stance plays its own chain in order, Faith lit by Valor links and spent by finishers, the chain window, Alt and Sanctuary's slower walk and front guard, Rally Tap, the ward, the dome, Cover Ally, the parry starts both over", () => VowguardTest(Dt)),
        Test("launch", "launching (Core/Launch.cs): heavy moves throw enemies up, stunned and taking +25%, both screens agree, Heavies and bosses stay down, bots turn to them; a shove into a wall inside the arena hurts like its edge", () => LaunchTest(Dt)),
        Test("warhammer", "Hammer and Nail (the Sweep trips, the Upswing throws up, the Slam drives them down), the parry, aftershocks, and Batter Up's ball going through the rest", () => WarhammerTest(Dt)),
        Test("bostaff", "the Bo Staff: River's and Mountain's four moves land and go round with no timer, Alt switches stance with the Pole Kick or the Floodgate (5 s each way, a plain switch in between) and both keep their place, the Whirlpool's pull, the Water Wheel batting shots back, where the Floodgate takes you and who it carries, what a switch or the parry cuts off never lands, the other screen sees and hears it, Iron Bo", () => BoStaffTest(Dt)),
        Test("nodachi", "the Nodachi: Arashi's four moves land and go round with no timer, Alt switches stance with Ebb or Surge (5 s each way, a plain switch in between) and both stances keep their place, Mamori's slower walk and its cone blocking shots, Suriage batting them back, Issen's late cut, armoured Storm wind-ups, launches and stuns, the parry starts both over, the other screen sees it, Tamahagane", () => NodachiTest(Dt)),
        Test("nunchaku", "the Nunchaku's two stances: Storm's chain (Double Snap, Coil, Drumroll, Thunderclap) and the Windmill's (Buzzsaw, Gate, Crosswind, Long Link) land what NunchakuMotion.cs says; the wheels send shots back standing and through every step but Long Link's slam; Alt is the Rotor in and Hammerfall out, which throws every counted shot out again; the parry, Iron Links, an extra wave", () => NunchakuTest(Dt)),
        Test("frostlance", "the Frost Lance: the four-step chain plants crystals and the Shatterquake bursts them, chill freezes, bursts shatter, the parry breaks a step and keeps the chain, the Rime Counter, Winterfall freezes, shatters and cuts its way home", () => FrostLanceTest(Dt)),
        Test("twintessen", "Twin Tessen: the Paper Crane (the Great Unfurl cuts ahead and brushes an ally, the Silk Whirl draws in, the Lotus throws up, ten cranes come down, the Great Crane turns shots and goes far), petals, Tailwind, Breeze on both screens, a pause or the parry starts it over; the Swallow Dance goes past four and home unhurt, the fans shut on all near, its cooldown; a full Breeze: two more; Divine Wind", () => TwinTessenTest(Dt)),
        Test("heartflail", "Heart Flail: a press winds up and swings through the enemy ahead (bleed, shove, a quicker beat, blood drops healing the hurt ally), every third click smashes over shields, the chain catches enemies too close and yanks them in (never a boss), held spins all round and heals the ally near you each beat, 180 beats make a Cardiac Burst, Alt throws the heart (harder out of a spin) where it roots and heals, Alt again ruptures it; Pacemaker", () => HeartFlailTest(Dt)),
        Test("heartflailrig", "Heart Flail physics: no runaway speeds or stretching chain over a minute of wild input, catches at every angle, glances off bosses, stops at walls, slips free when stuck, its cost", () => HeartFlailRigTest(Dt)),
        Test("meleeweight", "the weight of a melee hit (Core/MeleeHit.cs): each plain melee weapon's hits send it to your own screen and others', sized to the move not your upgrades, none on a miss; and every weapon with an Alt describes it", () => { MeleeWeightTest(Dt); AltTextTest(); }),
        Test("windclash", "Wind Clash: Gust's chain (Twin Palms, Scythe Kick, Updraft, Point Blank) and Whirl's (Drag Wind, Wind Wheel, Twister, Downburst) in order, what each hits and does; Tailwind leaves a crowd round you, Thunderclap a stunned knot ahead and bursts shots; cooldowns, a plain change, the parry, a boss; the other screen; Gale Force", () => WindClashTest(Dt)),
        Test("bumbleremote", "Bumble Remote: the Bumble Bot follows the cursor within its leash, you never shoot, it shoots the enemy near it on its own and twice as fast with Fire held, enemies still come for you, Alt dives into a Swarm Burst (blast, shove, bees, cooldown); the other screen sees it", () => BumbleRemoteTest(Dt)),
        Test("soldierelementalts", "the late Alts (LateAlts.cs): Radiant Orb Supernova, Chain Light Chain Wheel", () => SoldierElementAltsTest(Dt)),
        Test("summoneralts", "the late Alts (LateAlts.cs): Golem Staff Rally, Sprite Staff Bloom", () => SummonerAltsTest(Dt)),
        Test("wisplantern", "the Wisp Lantern: Flick, Cross, Haunt twice and Tear out, Fire held, the chain starting over, a wisp going on from a dead enemy, the parry, more wisps; Lock-Up thrown, holding and burning who's in it, blowing open, its cooldown", () => { WispLanternTest(Dt); LockUpTest(Dt); }),
        Test("impcaller", "the Imp Caller: Clingers (throw, bite, stagger, snap) and the Ring Dance", () => ImpCallerTest(Dt)),
        Test("treantrod", "the Treant Rod (TreantRod.cs): Root Lash, Bramble Sweep, Treant's Fist; Uproot (tears loose, walks, punches) and planting again (leap, roots, healing)", () => TreantRodTest(Dt)),
        Test("goremortar", "the Gore Mortar (GoreMortar.cs, RedLeap.cs): Three Shells (the Glob, the Bone, the Heart), its chain, range and cost, the Red Leap", () => { GoreMortarTest(Dt); RedLeapTest(Dt); }),
        Test("thirstydarts", "Transfusion Darts: Thirsty Darts (two pairs, a run-up of five shared out, the tear, the ring diving back down; a third into the most hurt; a parry drops a move) and Full Draw (the dash and stab, drinking from everyone round it, the cone, the heal; a parry or a dodge, a client's works)", () => ThirstyDartsTest(Dt)),
        Test("veintether", "Vein Tether: Heartline (a beat every 5 ticks on the same enemy, +25% a step, the burst as it moves off) and the Lamprey Alt (a line swallowed, three gulps, 35 health poured over the most hurt ally)", () => HeartlineTest(Dt), () => LampreyTest(Dt)),
        Test("ninjaengineeralts", "the late Alts (LateAlts.cs): Iron Fist Ram, Stasis Gun Triage, Vector Blade Overdrive", () => NinjaEngineerAltsTest(Dt)),
        Test("wyvernstaff", "Wyvern Staff: the Wyvern hovers over you; its gale slows, shoves and slows enemy shots; Fire held breathes fire for as long as the Cinder lasts (15 to start) and the Wyvern drifts back slowly; Alt dives and slams (damage, stun, cleared shots, Cinder back, cooldown); the other screen sees it; Stormwing", () => WyvernStaffTest(Dt)),
        Test("twinauto", "the Twin Rifle Auto: each gun picks the nearest enemy on its side and fires untouched, Alt locks both on the enemy by the cursor (crossfire) until it dies or Alt is pressed again", () => TwinAutoTest(Dt)),
        Test("ballcharge", "the Fireball, Waterball and Earthball: tap to spam, hold to charge a bigger ball (the same size on every screen), a full Fireball bursts; Alt aims and lobs a ball that bursts where it lands: burning, shoving (water) or stunning (earth)", () => BallChargeTest(Dt)),
        Test("elementballs", "the Fireball's variants: the Waterball rolls through and soaks (no burn), the Earthball stops on the first enemy, stuns it (less on heavies) and its rubble hurts the one beside it", () => ElementBallsTest(Dt)),
        Test("outofammo", "Out of Ammo: no shots, the five-move knife chain on a close enemy, one swat per rifle, Alt's spin cuts and swats everything then cools down", () => OutOfAmmoTest(Dt)),
        Test("cauterize", "Cauterize: fire on a bleeding enemy lands the bleed left at once, times 1.25, split bleeder/burner credit, ends the bleed, the look, a 1 s gap", () => CauterizeTest(Dt)),
        Test("poisondart", "Poison Dart: the dart at the enemy nearest the cursor, the poison, the spread on death and the chain, mastered, Virulence", () => PoisonDartTest(Dt)),
        Test("airstrike", "Airstrike: a carpet of bombs across the aim, wall to wall, the burning lane, the mastered second wall, Bigger Boom", () => AirstrikeTest(Dt)),
        Test("volley", "Warhorn Volley: the DPS Knight's key 1 ultimate; burning arrows sweep the lane once per enemy (120, burn 20/s for 5 s, pinned 40% for 3 s), knock ordinary shots down, mastered wider and longer fire", () => WarhornVolleyTest(Dt)),
        Test("sleepycat", "Sleepy Cat: the Healer Summoner's key 3 ultimate; a cat runs after the cursor for 5 s, a click meows and marks enemies in 95 px (4 meows), then it naps: marked enemies sleep 10 s (bosses 3 s), hits don't wake them, its purr heals allies within 140 px 15/s, mastered 5 meows and 120 px", () => SleepyCatTest(Dt)),
        Test("domain", "My Domain: the Tank Arcanist's key 1 ultimate; a 300 px circle round you for 6 s where enemies (bosses at 0.25) and their shots stop, hits on held enemies stored and landing x1.25 as it ends or they are pushed out, frozen shots crumbling, mastered 8 s and x1.5", () => MyDomainTest(Dt)),
        Test("oracle", "Tortoise Oracle: the Healer Summoner's key 2 ultimate; a 240 px circle at the cursor for 10 s, enemies inside at half time (bosses 0.75), enemy shots at half speed, allies inside healed, firing and recharging twice as fast, mastered 300 px", () => TortoiseOracleTest(Dt)),
        Test("honeyraid", "Honey Raid: the Healer Summoner's key 1 ultimate; the bee coming in from behind, drips on the way, the 40 splash, a 240 px pool slowing 55/35/20%, burning 12/s and healing allies 10/s, setting to stick grunts (not bosses), mastered 300 px", () => HoneyRaidTest(Dt)),
        Test("tusker", "Tidal Tusker: the Tank Summoner's key 3 ultimate; the rise, following behind you, the hose (40 a second, wet, the first enemy in line, nothing out of reach, grunts pushed, heavies not), the client seeing it, the taunt (not bosses), shots stopped, the stomp when broken or on time or when you go down, mastered two streams, Deep Trunk", () => TidalTuskerTest(Dt)),
        Test("mammoth", "Mammoth Fall: the DPS Summoner's key 2 ultimate; the ring following the aim within 520 px, the client seeing it, the slam (120 under it, 25 and a 1.5 s stun in 200 px, heavies not shoved), the rampage charging and trampling enemies near the crater, the end on time, going down while it forms, mastered, Ice Age", () => MammothFallTest(Dt)),
        Test("broodqueen", "Brood Queen: the DPS Summoner's key 3 ultimate; the drop at the cursor within 360 px, the client seeing her, the landing (40 in 70 px and a web), her hunt, venom bites and taunt, the broodlings spread onto other enemies (at most 8), the web spit slowing a pack, the climb away on time, going down while she drops, mastered, Hatchery", () => BroodQueenTest(Dt)),
        Test("rodent", "Rodent Minigun: the DPS Summoner's key 1 ultimate; the portal's timeline (about 207 rodents), the weapon away, 75% speed, the barrel dragging at 240°/s, the mix of mice, rats and hamsters, the rat's shove, no weapon mods, Plague Rats, going down, mastered", () => RodentMinigunTest(Dt)),
        Test("forbidden", "Forbidden Path: the DPS Ninja's key 1 ultimate; the shed, the lock-on, Fire held running all five stages (Pounce, Rake, Spiral's pull, Rend, Gate and the brands bursting), the weapon away, the drain, a kill's heal, the client's view, the end, going down, mastered, Forbidden Hunger", () => ForbiddenPathTest(Dt)),
        Test("lancerain", "Holy Lance Rain: the Healer Knight's key 2 ultimate; 24 spears over 3 s in a 340 px circle that follows the knight; a landing hurts 30, stuns (not bosses) and shoves within 55 px; glows heal 5 HP/s, not stacking, then stop; mastered 32 spears and 6 s glows", () => HolyLanceRainTest(Dt)),
        Test("chalice", "Chalice of Life: the Healer Knight's key 3 ultimate; drops 140 px toward the cursor for 12 s; one sip each clears wounds, fills health, adds 20 past max and a 40 shield for 4 s; downed players can't drink; gone once all drank; mastered 60 for 6 s", () => ChaliceOfLifeTest(Dt)),
        Test("orbital", "Orbital Laser: the DPS Soldier's key 2 ultimate; nothing hit in the 1.9 s lock-on, then every regular and heavy enemy in 260 px killed, bosses lose 20% once, shots erased, allies safe; the scorch burns 25/s and slows 30% for 4 s, then the arena mends for 6 s; mastered 340 px and the beam ploughs 200 px on", () => OrbitalLaserTest(Dt)),
        Test("cavalry", "Cavalry Call: two lancers (four mastered) ride the aim, hit each enemy once, shove, slow and hurt, Heavy ones barely move, the 20% guard", () => CavalryTest(Dt)),
        Test("fireflyroot", "the Sprite Staff's firefly hops and the Treant Rod's root lash", () => FireflyRootTest(Dt)),
        Test("healcircles", "who the healing aura shows on: hurt allies in a Healer's aura and the healing zones, on every screen", () => HealingCirclesTest(Dt)),
        Test("healersolo", "Healers alone: aura self-heal, overheal shields, Martyr's ward, Phoenix, Adrenaline Shot", () => HealerSoloTest(Dt)),
        Test("ironhide", "the Tank role passive Ironhide: shield before health, the wait and refill, breaking, downed, snapshot, Tanks only; the Healer aura's falloff", () => IronhideTest(Dt)),
        Test("momentum", "the DPS role passive Momentum: kill stacks, speed and fire rate, ageing, downed, snapshot, DPS only", () => MomentumTest(Dt)),
        Test("adrenaline", "the Adrenaline Shot: everyone near, speed, fire rate, damage cut, expiry, Long Dose, capstone", () => AdrenalineTest(Dt)),
        Test("difficulty", "difficulty presets and Custom: lobby, sync, saves, and what each number changes", () => DifficultyTest(Dt)),
        Test("readable", "regular waves: shooters take turns, a wind-up, bullet shapes, thinner rings", () => ReadabilityTest(Dt)),
        Test("rulemods", "Hunted, Death Throes and Second Wind", () => RuleModifiersTest(Dt)),
        Test("runmods", "Head Start, Practiced, Bloodlust, Tiny Arena and Nightfall", () => MoreModifiersTest(Dt)),
        Test("paths", "divergent paths", () => PathsTest(Dt), () => PathHazardsTest(Dt), () => PathTwistsTest(Dt), () => PathArenaRulesTest(Dt)),
        Test("bazaar", "the Bazaar", () => BazaarTest(Dt)),
        Test("props", "the arena's props: crates as cover, barrels, the treasure chest and its items", () => PropsTest(Dt)),
        Test("timed", "timed waves: enemies arrive over a window (ramp, plateau, taper) and the wave clears when all are dead", () => TimedWavesTest(Dt)),
        Test("spawnrules", "fair spawns: the safe distance, squad sizes and warning, the alive cap's party share, surge fronts", () => SpawnRulesTest(Dt)),
        Test("portals", "spawn gates, portals and surges: singles one at a time through scattered gates, portals sealing one cancels the rest, the surge rhythm", () => SpawnPortalsTest(Dt)),
        Test("layouts", "arena layouts: the six floor plans, the first one down before wave 1, walls and pillars, edge gates, enemy gates, steering round walls, the walls by cell (SolidGrid)", () => LayoutsTest(Dt), () => SolidGridTest(), () => OpeningLayoutTest(Dt)),
        Test("expand", "the Expanding arena: seeded room offers, no overlaps, connected maps, open doors, the size cap", () => ExpansionTest(), () => ExpandingGameTest(Dt), () => ExpandingEconomyTest(Dt), () => ExpandingFeaturesTest(Dt), () => ExpandingVectorsTest(Dt), () => ExpandingGatekeeperTest(Dt), () => WithRoomKits(() => ExpandingKitsTest(Dt)), () => RoomKitsRetiredTest(Dt), () => ExpandingBreachesTest(Dt), () => ExpandingLinksTest(Dt), () => ExpandingGatesTest(Dt), () => ExpandingSurpriseTest(), () => ExpandingSurpriseGameTest(Dt), () => ExpandingBreachEventTest(Dt), () => ExpandingStayInRoomsTest(Dt), () => ExpandingNodeCentreTest(), () => ExpandingVectorChestTest(Dt), () => ChestKindsTest(Dt)),
        Test("spacing", "enemy spacing: a clump eases apart, spreads round the player, a pack splits between players", () => EnemySpacingTest(Dt)),
        Test("stayin", "enemies stay inside the rooms", () => ExpandingStayInRoomsTest(Dt)),
        Test("roomfog", "room fog (Docs/FogOfWar.md; off in the game, on here): new rooms start unseen, the line-of-sight cone explores and shows them for everyone, saves, bots scout; placed enemies sleep", () => RoomFogTest(), () => WithRoomFog(() => RoomFogGameTest(Dt)), () => WithRoomFog(() => RoomFogBotTest(Dt)), () => WithRoomFog(() => DormantGroupsTest(Dt)), () => NoRoomFogTest(Dt), () => DormantTurnsTest(Dt), () => DormantBreakTest(Dt), () => AsleepSpawnsTest(Dt)),
        Test("uiedits", "the UI Editor (Docs/UiEditor.md): tunables and your own elements round-trip through UiEdits.txt, live values and show rules, undo", () => UiEditsTest()),
        Test("cleanslate", "the clean slate (Docs/CleanSlate.md): no cell layouts and bare core plans as the game ships (rooms are bare floor, a run builds pieces), a cell you make joins the roll; the retired ones kept in Retired/", () => CleanSlateTest(Dt)),
        Test("cellsets", "cell content sets (Docs/CellContentSets.md, CellSets.cs): the Cell Editor's set swap, sets picked by a mystery tier or a piece's modifiers, the room's bits on the wire, a Loot set's chest spot", () => CellSetsTest(Dt)),
        Test("celllayouts", "cell layouts (Docs/Mockups/cell-layouts.html): hand-made walls per grid cell, open door lanes and middle, set traps built as placed, the same on every build", () => { CellLayoutsTest(); LayoutFoldTest(); }),
        Test("roomdesigns", "hand-made rooms (RoomDesigns.cs, Docs/CellDesigner.md): SLOTS and SETS rooms read back, turn and mirror with the piece, every room of a shape with a LIVE room is one, none: bare floor, fold into the code", () => RoomDesignsTest()),
        Test("roomtiers", "room tiers (Docs/RoomTiers.md): a room's tier I-III variants on its cells, one for the whole room, mystery and surprise rooms roll your rooms, saved, copied, renamed, deleted", () => RoomTiersTest()),
        Test("roomwhole", "whole rooms (RoomWhole.cs, Docs/CellDesigner.md \"Whole rooms\"): a shape drawn as one is cut into a cell per slot and put back the same, the seams are open floor in the problem check, walls, pits, slow fields and spike plates cut at a seam join over the gutter", () => RoomWholeTest()),
        Test("cellgen", "the Cell Editor speed-ups (CellGen.cs, Docs/CellDesigner.md steps 2-4): picks move, turn and flip exactly, stamps keep, ROLL and REMIX give only problem-free layouts from a seed, text drafts read and write back, your cells join the pile and fold into the code", () => CellGenTest()),
        Test("routebuild", "a grown map's corner graph built a slice a tick while steering keeps to the last map, the same as a one-go build; an unchanged map's plan made anew reuses it", () => RouteBuildTest(Dt)),
        Test("trapdoors", "trapdoors (Trapdoors.cs): set in a cell layout; step on one, drop into the trapdoor room, its corner portal brings you back up beside it", () => TrapdoorsTest(Dt)),
        Test("lowwalls", "low walls (LowWalls.cs): stop straight shots not fired from right behind; a Dodge vaults one, a Grunt climbs it, a Heavy smashes it till the next wave", () => LowWallsTest(Dt)),
        Test("pits", "pits (Pits.cs): a layout's set pits in the world; an enemy shoved in dies, a player climbs out with 15% less health", () => PitsTest(Dt)),
        Test("bridges", "bridges over pits (Bridges.cs, Docs/MovingFloors.md): a pack finds its way over a still floor across a pit from wherever you stand, nobody crowded off it; over a crumbling one too, but not once it shakes or is gone", () => BridgesTest(Dt)),
        Test("ferries", "enemies ride floors that move (Ferries.cs, Docs/MovingFloors.md): a pack crosses a pit on a sliding, turning and morphing platform and over a retracting floor, nobody falling; onto the platform you ride; a floor that never touches ground is left alone", () => FerriesTest(Dt)),
        Test("botferries", "bots ride floors that move (Ferries.cs, Docs/MovingFloors.md): over a pit on a sliding, turning and morphing platform and a retracting floor, both ways, without a fall; off a platform they're on; not onto one too quick for them or one that never touches ground", () => { FerriesTest(Dt, true); FerriesTest(Dt, true, true); }),
        Test("movingfloors", "moving floors over a void (Docs/MovingFloors.md, MovingFloors.cs): platforms carry riders (slide, spin), the void is a pit no floor covers, enemies ride one that moves but never walk onto one that never touches ground, and cross one that stands still, a retracting floor drops you, a crumbling floor shakes, goes and comes back; the Grid core's and boss arenas' floor pieces", () => { MovingFloorsTest(Dt); MovingFloorsArenaTest(Dt); }),
        Test("shiftwalls", "shifting walls (Docs/ShiftingWalls.md, ShiftingWalls.cs): SLIDE / SPIN / MORPH poses from the traps' clock, the 8-corner push-out, turned and mirrored cells, the saved line and code, built with the rooms, shoving, the pinned rule, shots and sight", () => ShiftWallsTest(Dt)),
        Test("celledmode", "the Cell Editor mode (CellEditorMode.cs, CellShowcase.cs): a blank canvas, rooms spawned / removed / cleared by the host, held between waves, THIS ROOM and WARP find each", () => CellEditorModeTest(Dt)),
        Test("buildsync", "live build sync in the Cell Editor mode (BuildSync.cs, BuildCursors.cs): cells, rooms and plans edited on any machine reach every other (a guest takes the host's things first, the host's order wins, bad edits refused, the canvas's rooms go by id), pointers too; quiet duel rooms shift with the map", () => BuildSyncTest(Dt)),
        Test("layouttest", "the Cell Editor's hub edits and TEST LAYOUT (HubLayoutEdits.cs, LayoutTest.cs): a hub plan's walls and crates change and revert, a tested piece is built with the layouts asked for", () => LayoutTestTest(Dt)),
        Test("shoppedestals", "the pedestal shop (ShopPedestals.cs): two doors, pedestals on the other walls, nothing built or linked through them, no cover", () => ShopPedestalsTest()),
        Test("gridrooms", "grid rooms (Docs/GridRooms.md): the core, door spots on the lattice, nodes and chests at a cell's middle; pieces, cards and mini-boss rooms", () => GridRoomsTest(), () => GridRoomsGameTest(Dt), () => PieceShapesTest(), () => PieceCardsTest(), () => GridMiniTest(), () => WithBigGifts(() => GridSurpriseTest()), () => PieceShapesGameTest(Dt), () => StartPickOpeningTest(Dt)),
        Test("lighting", "dynamic lighting's shadows (Core/LightCast.cs): walls and bodies stop a light, sharp corners, a light's own body ignored, casters out of reach skipped", () => LightingTest()),
        Test("turrethits", "room turrets take every weapon's hits through a hidden stand-in enemy (RoomTurretStandIn.cs): every weapon wears one down; pinned, no heals, no wave, wrecked on both screens", () => TurretHitsTest(Dt)),
        Test("turret", "the Black Market's Turret (MapTurret.cs): placed from the stash, it shoots enemies in range for 5 waves, 3 each", () => MapTurretTest(Dt)),
        Test("armsdealer", "the Arms Dealer and the Medic (Docs/ArmsDealer.md): service rooms selling every weapon mod for gold, priced by your stacks, and heals and revives; a boss's pick of 5 room cards and kits", () => ArmsDealerTest(Dt), () => WithRoomKits(() => BossCardsTest(Dt))),
        Test("devrooms", "the F1 dock's room tools (Core/DevRooms.cs): piece cards straight into a hand (only Grid cards, a full hand refuses, CLEAR HAND), FORCE OPEN: mystery doors free, arriving rooms now, duels ended with whoever is inside staying put", () => DevRoomsTest(Dt)),
        Test("mysterydoor", "mystery doors (Docs/MysteryDoors.md): sealed doors rolled on the outer wall, paid to open any time, one save per player, the rest expire", () => MysteryDoorsTest(Dt), () => WithDoorTiers(() => MysteryContentsTest(Dt)), () => WithDoorTiers(() => StockedRoomsTest(Dt)), () => MysteryBotsTest(Dt)),
        Test("onecell", "one-cell rooms (Docs/OneCellRooms.md): one kind of mystery door at one price, a red one now and then, always one cell with a chest; gift rooms one cell", () => OneCellRulesTest(), () => OneCellNewRoomsTest(), () => OneCellDoorsTest(Dt)),
        Test("factionrelics", "faction relics: 20 over 10 bosses, node relic, stats, saves", () => FactionRelicsTest(Dt)),
        Test("arriving", "arriving rooms (Core/ArrivingRooms.cs): a piece placed in the break is sealed till the wave starts, then bursts open and its sleepers wake (not before a boss)", () => ArrivingRoomsTest(Dt)),
        Test("oneway", "One-way pieces (Docs/PieceMods.md): all doors but one one way (in or out), the first both ways; players and enemies held, routes the open way", () => OneWayDoorsTest(Dt)),
        Test("noderooms", "node rooms (Docs/NodeRooms.md): a shrine or relic waits in a sealed one-cell room, any side opens it, its NODE spot, your node rooms", () => NodeRoomsTest(), () => NodeRoomsGameTest(Dt)),
        Test("shrines", "health shrines (the only node: one use each, health past max) and room chests (pieces and mystery rooms roll one by rarity, vendors never)", () => ShrinesTest(Dt)),
        Test("chests", "chest kinds (Props.cs ChestKind): the node roll, each kind's reward, the kind in the snapshot", () => ChestKindsTest(Dt)),
        Test("genericchest", "the Generic chest (GenericChest.cs): its loot table, one drop of their own per player, relic and room kit items, Contraband's rare cards", () => GenericChestTest(Dt)),
        Test("challenges", "challenge rooms: a locked Data Gate every five waves, its countdown, the pocket arena and late joins, the five challenges, the altar's \"?\" prize cards, failing safely", () => ChallengesTest(Dt)),
        Test("bossgate", "the boss gate (BossGate.cs): opens before the boss, holds the wave until everyone stands in it, bots walk in", () => BossGateTest(Dt)),
        Test("restart", "a new run keeps nothing from the last one: every list in Game is emptied, your own cooldowns are ready, no enemy steps out of an old gate in the countdown", () => RestartTest(Dt)),
        Test("quick", "Quick Play (QuickPlay.cs): the default mode, ten faction waves, a random boss after wave 10, its records, endless", () => QuickPlayTest(Dt), () => QuickBuildTest(Dt), () => TutorialTest(Dt), () => QuickBossHpReport()),
        Test("enemyramp", "new enemies come one at a time: Quick Play's and the Campaign's first ten waves, and the enemies placed rooms hold", () => EnemyRampTest()),
        Test("setpieces", "the boss faction's set piece comes when it should, for every boss: a Quick Play's fifth and tenth wave of each ten, a hunt's Elite nodes, step 10 and step 19", () => QuickSetPieceTest(), () => HuntSetPieceTest()),
        Test("bossschedule", "boss schedules (BossSchedule.cs): the Campaign's and a hunt's match the old formulas, BossesBefore, OldNames", () => BossScheduleTest()),
        Test("huntmap", "the hunt map (HuntMap.cs): rows and lanes, links that never cross, node types, walking and restoring it; played over the network: the lobby switch, the vote, Elite waves", () => HuntMapTest(), () => HuntMapNetTest(Dt)),
        Test("huntsave", "a Boss Hunt saves once, at its step-10 checkpoint; Continue picks it up there (HuntMapGame.cs, SaveData.cs): the text, the lobby, the resumed map and build, the save going when the hunt ends", () => { }, () => HuntSaveTest(Dt)),
        Test("recycle", "enemy recycling (Recycling.cs): a straggler far from every player comes back in near the party", () => RecyclingTest(Dt)),
        Test("survival", "Survival (Survival.cs): the pressure curve, faction phases, the cap, squads, Elites, the same seed gives the same run", () => SurvivalTest(), () => SurvivalNetTest(Dt), () => SurvivalModsTest(Dt)),
        Test("bossperks", "every boss's two perks (BossPerks.cs, BossPerks2.cs): the first from its hunt, the second from a win on Hard or Nightmare, each effect played in co-op", () => BossPerksTest(Dt), () => BossPerks2Test(Dt)),
        Test("huntsall", "every boss's Boss Hunt (Hunts.cs): one per boss with its unlock and faction miniboss, every boss at the hunt's strength (HuntBossHp), the late bosses' hunts played", () => HuntsAllTest(Dt)),
        Test("hunts", "Boss Hunts: locked until the boss is beaten, the hunt's waves, winning it, its records", () => HuntTest(Dt)),
        Test("wiki", "the in-game wiki: an entry with text for every class, weapon, ability, card, perk and enemy; search; references both ways", WikiTest),
        Test("perks", "perks: unlock rules, slots, equipping (one per boss), the profile line; Riot Gear: block, grace, 30 s recharge, burns go through; Contraband: rare-or-better Upgrade chest items and Generic chest cards", () => PerksTest(Dt), () => RiotGearTest(Dt), () => ContrabandTest(Dt)),
        Test("rank", "the account rank: the curve, XP for a run, modifier multiplier, profile, lobby sharing, a run ending", () => RankTest(Dt)),
        Test("pickups", "per-player pickups: each player's own coins, orbs and Magnets, taken only by them, the owner on both screens", () => PickupsTest(Dt)),
        Test("errorlog", "the F1 dock's error log: repeats fold with a count, newest kept, unseen errors, copied text", ErrorLogTest),
        Test("spawners", "the F1 dock's enemy spawners: placed, spawning on a timer up to the cap, seen by a client, removed", () => DevSpawnerTest(Dt)),
        Test("gadgets", "gadgets: the Magnet picked up, switched on (pulls every coin), thrown and caught over the network, used up, dropped when downed", () => GadgetTest(Dt)),
        Test("pings", "pings: tap/wheel marks, host pause and cap, Focus following an enemy, lapsing", () => PingTest(Dt)),
        Test("foequery", "the shared attack queries (FoeQuery.cs): circle, strip, cone and every foe match the plain loops", () => FoeQueryTest()),
        Test("pvp", "PvP in the Hangout (Pvp.cs): attacks hurt other players at PvpDamage, never yourself; every weapon and ability works on a player", () => PvpTest(Dt)),
        Test("training", "Training (Training.cs): the drills, their medals and best times, the lobby mode that never starts a run from START", () => TrainingTest(Dt)),
        Test("hangoutmode", "the Hangout mode (HangoutGame.cs): opened by a client, held between waves, dummies, real weapon, no XP, back to lobby", () => HangoutModeTest(Dt)),
        Test("zombies", "Zombie Infection: melee hordes, the cap, the dead rising", () => ZombieTest(Dt)),
        Test("scratch", "V2 distance tests without the square root, the bullet table, and the reusable lists", ScratchTest),
        Test("refdoc", "Docs/Reference.md (weapon, ability and enemy tables) matches the definitions (run.sh 1 1 refdocwrite)", RefDocTest),
        Test("clearghosts", "a shot fired in the tick enemy bullets are cleared doesn't linger on the client", () => ClearGhostsTest(Dt)),
        Test("three", "three players", () => ThreePlayerTest(Dt)),
        Test("wrap", "wrapping round the arena's edges", () => WrapTest(Dt)),
        Test("ready", "ready-up in the lobby", () => ReadyTest(Dt)),
        Test("dev", "the F1 dev tools", () => DevToolsTest(Dt)),
        Test("skipboss", "F1's SKIP TO BOSS in a Campaign: the break before the next boss, everyone at its typical level, the picks and the boss gate hold the fight", () => SkipToBossTest(Dt), () => JumpWithPickTest(Dt)),
        Test("runstats", "the Run stats screen's live numbers reach every player", () => RunStatsLiveTest(Dt)),
        Test("waveready", "the between-waves summary, awards, Ready and Auto-ready", () => WaveReadyTest(Dt)),
        Test("wavekinds", "a recipe wave shows at most 6 distinct enemy types (8 from wave 25)", () => WaveKindsTest()),
        Test("landmarks", "the Shade's blink and the Mortar's bomb mark where they land", () => LandingMarksTest()),
        Test("newenemies", "the new-enemy chips: which types a fight brings for the first time (checked against real Campaign builds) and a note for each", () => NewEnemiesTest()),
        Test("enemynumbers", "every weapon has a damage a second, spawn health at your wave, the fire-rate ramp", () => EnemyNumbersTest(Dt)),
        Test("labtest", "the Boss Lab", () => BossLabTest(Dt)),
        Test("team", "the test team (Docs/TestTeam.md): three Soldier bots with the chosen loadouts, no perks or buffs, that play a wave", () => TeamSetupTest(Dt)),
        Test("labwatch", "the Unity Boss Lab: any seat watched or taken over, the bots' debug record, graphs and heatmaps", () => LabWatchTest(Dt)),
        Test("botbosses", "the smart bot's boss reads (the Duelist's lunge and guard, the Lich's prisons, leading the Dual Reaper over a hole), its stance rules and when it spends its ultimate", () => BotBossReadsTest(Dt)),
        Test("botroles", "the smart bot's team roles: focus fire, a Tank between the target and its team, one bot revives, callouts in the chat", () => BotRolesTest(Dt)),
        Test("autocam", "the auto camera: in when calm, out so a fight fits the screen, a boss and you both on it, no pumping, the wheel takes over", () => AutoCamTest(Dt)),
        Test("camera", "the Security Camera: planted in a corner, sweeps, locks on, the alarm calls four, rests, shot down in six hits calls two and leaves a wreck", () => SecurityCameraTest(Dt)),
        Test("botweapon", "the smart bot's parry and weapon Alts", () => BotParryTest(Dt), () => BotAltTest(Dt), () => BotKatanaTest(Dt)),
        Test("pickheld", "level-up cards held while an awake enemy is near between waves (Game.PickHeld)", () => PickHeldTest(Dt)),
        Test("botpicks", "the bots' level-up picks and shopping", () => BotPicksTest(Dt), () => BotShopTest(Dt)),
        Test("botteam", "the smart bot's team play: Roar, Last Stand, Mark, healing orbs and zones", () => BotTeamplayTest(Dt)),
        Test("partybots", "bots in the lobby's open slots", () => { PartyBotsTest(Dt); PartyBotShelterTest(Dt); PartyBotCampaignTest(Dt); }),
        Test("wildcard", "Wildcard: DPS gear from any class, a Wildcard ability on a chosen key, the damage and cooldown price, the unlock", () => WildcardTest(Dt)),
        Test("walk", "walking figures (WalkMotion): a planted foot never slides, the feet take turns, stops, turns on the spot, dashes, uneven frames", () => WalkMotionTest(Dt)),
        Test("lag", "the lag chart: LagStats (stalls, p95, 1% low, freeze, summary) and pings shared over the network", () => LagChartTest(Dt)),
        Test("perf", "the performance report (F3): frame times, 1% low, hitches, GCs, the verdict, marks, the HTML page, and a real run's load", () => PerfReportTest(Dt)),
        Test("cardkinds", "card kinds and sources (Docs/CardKinds.md): weapon mods vs player upgrades, and which offers each may come from", () => CardKindsTest(Dt)),
        Test("weaponmods", "weapon mods per weapon kind: card text and stats for shot, area, cone and melee weapons, per-weapon overrides, mods that do nothing aren't offered", () => WeaponModsTest(Dt)),
        Test("stacking", "power stacking: diminishing returns on unlimited cards, wounds (a share of each hit no heal brings back, carried across waves up to a cap)", () => StackingTest(Dt)),
        Test("dodge", "Dodge: the tiny dash with invulnerability (host and client), its cooldown, the step back, the hold-to-sprint", () => DodgeTest(Dt)),
        Test("f1bot", "F1 \"Bot plays for you\" (the smart bot) through waves and the Bazaar", () => F1BotTest(Dt)),
        // Reports and debug tools (no pass/fail).
        Report("cellsets-report", "what a cell holds for each room job (Docs/CellContentSets.md): how often a content set is taken, and sleepers, enemies, traps, loot and chests per cell", args => CellSetsReport()),
        Report("chartcheck", "the Campaign's shown waves 1-20 next to the chart in Docs/Approaches.md", args => ChartCheckReport()),
        Report("teambosses", "the test team (Docs/TestTeam.md) against every boss: outcome, fight time, boss health left, downs, damage taken", args => TeamBossesReport(Dt)),
        Report("ttk", "boss time-to-kill over a full run (run.sh 1 1 ttk [last wave])", args => BossTtk(Dt, Arg(args, 3, 50))),
        Report("lab", "Boss Lab batch (run.sh 1 1 lab <wave> <skill 1-3> <runs> <seat> [seat] [seat])",
            args => LabRun(int.Parse(args[3]), (BotSkill)int.Parse(args[4]), int.Parse(args[5]), args.Skip(6).ToArray())),
        Report("botbench", "the bot benchmark: smart bots fight every boss with fixed seeds, one table and a SCORE line to compare bot changes (run.sh 1 1 botbench [runs] [wave] [skill 1-3] [trio | mix | seats])", args => BotBenchReport(args)),
        Report("botalts", "the weapons whose Alt the smart bot never presses (WeaponDef.BotAlt null)", args => BotAltsReport()),
        Report("botweapons", "how well bots play each weapon: its boss damage a second in a Warden fight next to its measured damage a second (run.sh 1 1 botweapons [runs] [only=<name>])", args => BotWeaponsReport(args)),
        Report("quickfights", "Quick Play boss fights with bots: every boss after waves 10/20/30, its fight length (run.sh 1 1 quickfights [runs] [waves] [skill] [seats])", args => QuickFightsReport(args)),
        Report("levels", "the level a party has as each Campaign boss arrives, next to SKIP TO BOSS's (Game.TypicalBossLevel) and the Boss Lab's; all ten take minutes (run.sh 1 1 levels [players 1-3] [bosses] [first seed])", args => LevelReport(Dt, Arg(args, 3, 2), Arg(args, 4, 10), Arg(args, 5, 1))),
        Report("wardenbal", "the Warden's Campaign waves 1-10 with a duo of Good bots: each wave's length, damage taken, downs and top damage sources (run.sh 1 1 wardenbal [runs] [first seed])", args => WardenBalanceReport(Dt, Arg(args, 3, 3), Arg(args, 4, 1))),
        Report("arenabal", "the Expanding arena vs Classic: a duo of Good bots, each regular wave's length, damage taken, threats in view (run.sh 1 1 arenabal [last wave] [seed])", args => ArenaBalanceReport(Dt, Arg(args, 3, 20), Arg(args, 4, 1))),
        Report("vecbal", "the Expanding arena's vector economy: a duo of Good bots on Classic vs Expanding, each round's vectors, proposals and rooms built (run.sh 1 1 vecbal [last wave] [seed])", args => VectorBalanceReport(Dt, Arg(args, 3, 25), Arg(args, 4, 1), Arg(args, 5, 0) == 1)),
        Report("buffbal", "what a buff room is worth: the wave sizes and each stack in a table, or a duo of Good bots on maps with copies of it on (run.sh 1 1 buffbal [wave] [seeds] [Foundry:3,Plain:3,None:0])", args => BuffBalanceReport(Dt, Arg(args, 3, 7), Arg(args, 4, 3), args.Length > 5 ? args[5] : "")),
        Report("rooms", "a duo of Good bots plays with challenge rooms on: how each room went (run.sh 1 1 rooms [last wave] [seed])", args => RoomsReport(Dt, Arg(args, 3, 30), Arg(args, 4, 1))),
        Report("huntbal", "the hunt map's balance: a duo of Good bots plays the same maps on a safe, an Elite and a random route (run.sh 1 1 huntbal [maps] [first seed] [bot skill 1-3] [routes, e.g. safe,elite,random,plain])", args => HuntMapBalanceReport(Dt, Arg(args, 3, 4), Arg(args, 4, 1), (BotSkill)Arg(args, 5, 2), args.Length > 6 ? args[6] : null)),
        Report("survbal", "Survival's balance: bots play Survival to the end or a cap: time survived, phase, level (run.sh 1 1 survbal [runs] [first seed] [bot skill 1-3] [players 1-3] [cap minutes])", args => SurvivalBalanceReport(Dt, Arg(args, 3, 4), Arg(args, 4, 1), (BotSkill)Arg(args, 5, 2), Arg(args, 6, 1), Arg(args, 7, 20))),
        Report("refdocwrite", "rewrite Docs/Reference.md from the definitions", args => RefDocReport(true)),
        Report("wavemix", "what a regular wave is made of: shooters, melee and support, wave by wave", args => WaveMixReport()),
        Report("survperf", "Survival frame cost: two kept-alive bots, clock started late (run.sh 1 1 survperf [seconds] [start min])", args => SurvivalPerfReport(Dt, Arg(args, 3, 60), Arg(args, 4, 12))),
        Report("simcost", "frame cost of a heavy wave: Quick Play from a breach wave with a boss's approach (run.sh 1 1 simcost [seconds] [boss] [wave])", args => PerfReport(Dt, Arg(args, 3, 60), args.Length > 4 ? args[4] : "ReaperOfDusk", Arg(args, 5, 7))),
        Report("breachcrowd", "a breach wave's crowd as played: timed spawning, the Warden's approach, one breach, bots fighting (run.sh 1 1 breachcrowd [seconds] [wave])", args => BreachCrowdReport(Dt, Arg(args, 3, 90), Arg(args, 4, 3))),
        Report("bulletcount", "enemy bullets on screen through a wave", args => BulletCountReport(Dt)),
        Report("grid", "the balance grid: every role, class and weapon vs each listed boss (run.sh 1 1 grid <waves> [runs] [roles DTH] [skill] [classes]; Tools/BalanceGrid/grid.sh draws it)", args => BalanceGrid(args)),
        Report("dps", "every weapon's damage per second", args => WeaponDpsReport(Dt)),
        Report("weapondps", "every weapon's damage a second as the lobby shows it; \"write\" saves Defs.WeaponDps's table, \"only=<WeaponId>\" measures one weapon", args => MeasuredWeaponDps(Dt, args.Contains("write"), (args.FirstOrDefault(a => a.StartsWith("only=")) ?? "").Replace("only=", ""))),
        Report("weaponaudit", "each weapon on one enemy, a boss, a pack and a crowd, with Fire alone and with its Alt; kit=<0-7>, only=<WeaponId>", args => WeaponAuditReport(Dt, int.Parse((args.FirstOrDefault(a => a.StartsWith("kit=")) ?? "kit=-1").Substring(4)), (args.FirstOrDefault(a => a.StartsWith("only=")) ?? "").Replace("only=", ""))),
        Report("upgradecov", "which weapon upgrades each weapon ignores", args => UpgradeCoverageReport(Dt)),
        Report("bosspower", "a typical build's power at each boss wave, and the boss health a strong build would bring", args => BossPowerReport(Dt)),
        Report("balance", "what one pick and a full stack of each damage upgrade is worth: boss, pack, spread wave", args => UpgradeBalanceReport(Dt)),
        Report("ultdps", "the damage each DPS ultimate adds against one big target", args => UltimateDpsReport(Dt)),
        Report("laserdebug", "the Singularity's lasers, step by step", args => LaserDebug()),
    };

    // The pass/fail suites that neither `core` nor `features` runs are worked out from this file by
    // Tools/SimTest/ci_coverage.py (`--extras`): every Test(...) whose tests aren't all in FeatureTests. CI runs them in
    // its own job (extras.sh), so a new suite needs no list: declaring it with Test(...) is enough.
    static int Main(string[] args)
    {
        if (Environment.GetEnvironmentVariable("CONTENTFUZZ") == "1" || (args.Length > 2 && args[2] == "contentfuzz"))
            Content.Fuzz();  // fake content for every class and role (Content.cs), before anything reads the tables
        LoadRetired();  // the retired cell layouts and core plans as test data (Tests/RetiredFixtures.cs, Docs/CleanSlate.md)
        NetPeer.PeerTimeout = 1e9;  // the games here are stepped slower than real time: a 30 s silence isn't a dropped link
        Game.SnapAckSkip = false;  // tests step the host alone and poll a guest when they look: that isn't a slow link (MultiplayerReady turns it on)
        Game.IronhideOff = true;  // tests read a Tank's health loss exactly; IronhideTest turns it on (Ironhide.cs)
        NetPeer.Loopback = Environment.GetEnvironmentVariable("SIMTEST_TCP") == null;  // hosts and joins meet in memory: every message is there on the next Poll, however busy the machine (SIMTEST_TCP=1: real localhost TCP)
        if (NetPeer.Loopback)
            Session.TestClock = () => napClock;
        string name = args.Length > 2 ? args[2] : args.Length == 1 && args[0] == "list" ? "list" : "core";
        if (name == "music")
            name = "features";  // its old name (it began as the music test)
        if (name == "list")
        {
            foreach (var s in Suites)
                Console.WriteLine("  {0,-12} {1}{2}", s.Name, s.Report ? "(report) " : "", s.What);
            return 0;
        }
        TimedWaves.Enabled = name == "timed";
        Game.GatesOn = name == "bossgate";  // (the boss gate waits for players to walk in; only its own suite plays it)  // (the other suites' waves are short; the timed suite turns them on)
        var suite = Suites.FirstOrDefault(s => s.Name == name);
        if (suite == null)
        {
            Console.WriteLine("No suite called \"" + name + "\". Try: run.sh list");
            return 2;
        }
        suite.Run(args);
        if (suite.Report)
            return 0;
        Console.WriteLine(failures == 0 ? "ALL PASSED" : failures + " FAILED");
        return failures == 0 ? 0 : 1;
    }
}
