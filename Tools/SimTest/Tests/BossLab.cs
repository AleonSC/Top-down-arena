using System.Linq;
using System;
using System.IO;
using System.Collections.Generic;
using System.Threading;
using Arena;

// The Boss Lab: its bot fights from the command line, and its test.
static partial class Program
{
    /// A seat's class on the lab's command line: the old letters (S = Soldier, M = Elementalist, U = Summoner, K = Knight,
    /// N = Ninja, B = Hemomancer), or the start of any class's name ("Hemo", "knight"). Anything else is a Soldier.
    static Kit LabKit(string s)
    {
        switch (s)
        {
            case "M": return Kit.Elementalist;
            case "U": return Kit.Summoner;
            case "K": return Kit.Knight;
            case "N": return Kit.Ninja;
            case "B": return Kit.Hemomancer;
        }
        var k = Classes.All.FirstOrDefault(c => s.Length > 1 && c.Name.StartsWith(s, StringComparison.OrdinalIgnoreCase));
        return k != null ? k.Id : Kit.Soldier;
    }

    /// One Boss Lab fight to the end (seats as on the lab's command line). The caller reads the lab, then calls Stop.
    /// quickBoss: a Quick Play fight against that boss after wave `wave` (QuickPlay.cs), with Quick Play's boss health.
    static BossLab LabFight(int wave, BotSkill skill, string[] seats, int seed, EnemyType? quickBoss = null)
    {
        float dt = 1f / 60f;
        var lab = new BossLab { Wave = wave, Skill = skill, PlayerCount = seats.Length, Seed = seed, Quick = quickBoss.HasValue, QuickBoss = quickBoss ?? EnemyType.Warden };
        for (int i = 0; i < seats.Length; i++)
        {
            var parts = seats[i].Split('/');
            lab.Seats[i].Role = parts[0] == "T" ? Role.Tank : parts[0] == "H" ? Role.Healer : Role.Dps;
            lab.Seats[i].Kit = parts.Length > 1 ? LabKit(parts[1]) : Kit.Soldier;
            lab.Seats[i].Weapon = parts.Length > 2 ? int.Parse(parts[2]) : 0;
        }
        var host = new Session();
        lab.Start(host, nextPort++);
        for (int i = 0; i < 300 && !(host.Game.Running && host.Game.Players.Count >= seats.Length); i++)
        {
            Step(host, dt); lab.StepClients(dt); lab.UpdateClients(dt);
            Nap(2);
        }
        int frames = 0;
        if (Environment.GetEnvironmentVariable("LABLOG") != null)  // LABLOG=1: the host's log, timed in seconds from the fight's start
            host.Game.Log = m => Console.WriteLine("     {0,6:0.0}s  {1}", frames / 60f, m);
        while (lab.Outcome == LabOutcome.Running && frames < (BossLab.TimeLimit + 30f) * 60)
        {
            Step(host, dt); lab.StepClients(dt); lab.UpdateClients(dt); lab.Watch(dt);
            frames++;
        }
        if (Environment.GetEnvironmentVariable("LABLOG") != null)
            Console.WriteLine("     {0,6:0.0}s  fight over: {1}", frames / 60f, lab.Outcome);
        return lab;
    }

    // Boss Lab from the command line: run.sh 1 1 lab <wave> <skill 1-3> <runs> <seat> [seat] [seat]
    // A seat is role/class/weapon, e.g. T/S/0 (Tank Soldier, first weapon), H/M/1, D/U/2 (U = summoner; a class name works too: D/Hemo/0).
    public static List<LabOutcome> LabRun(int wave, BotSkill skill, int runs, string[] seats, bool quiet = false)
    {
        var outcomes = new List<LabOutcome>();
        float timeSum = 0f, hpSum = 0f;
        int downs = 0;
        var sources = new Dictionary<string, float>();
        for (int run = 0; run < runs; run++)
        {
            var lab = LabFight(wave, skill, seats, 1000 + run);
            outcomes.Add(lab.Outcome);
            timeSum += lab.FightTime;
            hpSum += lab.BossHpFrac;
            foreach (var st in lab.Stats.Values)
            {
                downs += st.Downs;
                foreach (var kv in st.TakenFrom)
                {
                    float had; sources.TryGetValue(kv.Key, out had); sources[kv.Key] = had + kv.Value;
                }
            }
            if (!quiet)
            {
                Console.WriteLine("  run {0}: {1} vs {2} in {3:0}s, boss HP left {4:0}%, peak enemy bullets {5}, team boss DPS {6:0}", run + 1, lab.Outcome, lab.BossName, lab.FightTime, lab.BossHpFrac * 100f, lab.PeakBullets, lab.TeamBossDps);
                foreach (var st in lab.Stats.Values)
                    Console.WriteLine("     {0}: boss dmg {1:0}, taken {2:0}, healed {3:0}, downs {4}, abilities used {5}", st.Name, st.BossDamage, st.DamageTaken, st.Healing, st.Downs, st.Abilities);
            }
            lab.Stop();
        }
        Console.WriteLine("  wave {0} {1} [{2}] x{3}: won {4}, lost {5}, timed out {6}; avg fight {7:0}s, avg boss HP left {8:0}%, downs/run {9:0.0}",
            wave, skill, string.Join(" ", seats), runs, outcomes.Count(o => o == LabOutcome.Won), outcomes.Count(o => o == LabOutcome.Lost), outcomes.Count(o => o == LabOutcome.TimedOut),
            timeSum / runs, hpSum / runs * 100f, (float)downs / runs);
        Console.WriteLine("     damage taken from: " + string.Join(", ", sources.OrderByDescending(kv => kv.Value).Take(6).Select(kv => kv.Key + " " + (int)(kv.Value / runs))));
        return outcomes;
    }

    // The level a party has as each Campaign boss arrives (the F1 dock's SKIP TO BOSS goes by it: Game.TypicalBossLevel): Good bots
    // build and pick, every enemy dies as it spawns, so it's the level of a team that kills everything. run.sh 1 1 levels [players 1-3] [bosses] [first seed]
    static void LevelReport(float dt, int players, int bosses, int seed)
    {
        bool keepLong = Game.LongRunDefault, keepQuick = Session.QuickDefault;
        Game.LongRunDefault = true;    // the Campaign's 100 waves (a report doesn't get a test's defaults: Program.Seeded)...
        Session.QuickDefault = false;  // ...and not Quick Play, a new profile's default mode
        Game.SeedForTests(seed);
        int port = nextPort++;
        var host = new Session { AutoStart = players, StartWave = 1 };
        host.Host(port, "A", Role.Tank, 0);
        host.Diff.Set(DiffKnob.Campaign, 1f);
        var all = new List<Session> { host };
        for (int i = 1; i < players; i++)
        {
            var c = new Session();
            c.Join("127.0.0.1", port, "Friend " + i, i == 1 ? Role.Dps : Role.Healer, 0);
            all.Add(c);
        }
        if (players == 1)
            host.StartMatch();
        for (int i = 0; i < 300 && !all.All(x => x.Screen == AppScreen.Game); i++)
            foreach (var x in all) Step(x, dt);
        var g = host.Game;
        foreach (var x in all) { x.Game.BotLevel = BotSkill.Good; x.Game.BotRerolls = false; }
        bool keepTimed = TimedWaves.Enabled, wasBoss = false;
        TimedWaves.Enabled = false;  // (nobody has to fight them: the whole wave comes at once)
        int seen = 0;
        float idle = 0f, rest = 0f;
        for (int f = 0; f < 60 * 60 * 200 && g.State != MatchState.GameOver && g.State != MatchState.Victory && seen < bosses; f++)
        {
            rest = g.State == MatchState.Intermission ? rest + dt : 0f;
            bool bots = rest > 0f && (rest < 2f || g.AnyonePicking());  // (they only pick and build, then ready up: bots walking a big map are most of a step's cost)
            foreach (var x in all)
            {
                x.Game.Bot = bots;
                if (rest > 0f && !bots && x.Game.Me != null && !x.Game.Me.Ready)
                    x.Game.SetMyReady(true);
                Step(x, dt);
            }
            foreach (var p in g.Players.Values) p.DevGod = true;
            bool boss = g.State == MatchState.Fighting && g.BossSlot;
            if (boss && !wasBoss)
            {
                seen++;
                Console.WriteLine("  {0} player(s), seed {1}: {2,-13} after wave {3,3}: level {4}  (SKIP TO BOSS {5}, Boss Lab {6}), rooms {7}", players, seed, Defs.Get(g.BossAt(g.Wave)).Name, g.ShownWave,
                    string.Join("/", g.Players.Values.Select(p => p.Level)), Game.TypicalBossLevel(g.Wave), 1 + BossLab.TypicalPicks(g.Wave), g.Expanded.Count);
            }
            wasBoss = boss;
            g.DevKillAll(1);
            idle = g.State == MatchState.Fighting && g.Foes() == 0 ? idle + dt : 0f;
            if (idle > 5f)  // (an unopened chest holds the wave: take it away, as ArenaBalance does)
            {
                foreach (var pr in g.Props.Values.Where(pr => pr.Kind == PropKind.Chest).ToList()) g.Props.Remove(pr.Id);
                g.Loots.Clear();
                idle = 0f;
            }
        }
        if (seen < bosses)
            Console.WriteLine("  {0} player(s), seed {1}: stopped at {2}, wave {3}", players, seed, g.State, g.ShownWave);
        foreach (var x in all) x.Leave("");
        TimedWaves.Enabled = keepTimed;
        Game.LongRunDefault = keepLong;
        Session.QuickDefault = keepQuick;
    }

    // Boss Lab: a party of smart bots fights the Warden, and the lab keeps score.
    static void BossLabTest(float dt)
    {
        // Five fights (owner, Nov 2026): one fight is a coin flip any game change can turn (Good bots win about 4 in 6), and 2 of 3
        // still failed about 1 run in 4. At least 2 wins in 5 fails about 1 run in 20 at that rate, and nearly always when the bots really got worse.
        var good = LabRun(5, BotSkill.Good, 5, new[] { "T/S/0", "H/M/1" }, true);
        int won = good.Count(o => o == LabOutcome.Won);
        Check(won >= 2, "Boss Lab: Good bots (Elementalist Healer + Soldier Tank) beat the Warden at least 2 times in 5 (" + won + ")");
        var lab = new BossLab { Wave = 15, Skill = BotSkill.Casual, PlayerCount = 3, Seed = 7 };
        lab.Seats[2].Kit = Kit.Summoner;
        var host = new Session();
        lab.Start(host, nextPort++);
        for (int i = 0; i < 300 && !(host.Game.Running && host.Game.Players.Count >= 3); i++) { Step(host, dt); lab.StepClients(dt); lab.UpdateClients(dt); Nap(2); }
        for (int f = 0; f < 60 * 12; f++) { Step(host, dt); lab.StepClients(dt); lab.UpdateClients(dt); lab.Watch(dt); }
        var p3 = host.Game.Players.Values.FirstOrDefault(p => p.Kit == Kit.Summoner);
        Console.WriteLine("  lab: {0} players, boss {1}, fight {2:0.0}s, boss hp {3:0}%, picks each {4}, summoner {5}",
            host.Game.Players.Count, lab.BossName, lab.FightTime, lab.BossHpFrac * 100f, string.Join("/", host.Game.Players.Values.Select(p => p.Taken.Count)), p3 != null ? p3.Weapon.Name : "-");
        Check(host.Game.Players.Count == 3 && lab.BossName == "Twin Reapers" && lab.FightTime > 3f && lab.Stats.Count == 3, "Boss Lab sets up the chosen boss and party and keeps score");
        Check(host.Game.Players.Values.All(p => p.Taken.Count >= BossLab.TypicalPicks(15) + 4), "lab players get the typical upgrades, legendaries and mods for the wave");
        Check(lab.Clients.All(c => c.Game.BotLevel == BotSkill.Casual) && host.Game.BotLevel == BotSkill.Casual, "every lab seat is played by a bot of the chosen skill");
        lab.Stop();
        Check(host.Screen == AppScreen.Menu && lab.Clients.Count == 0, "stopping the lab closes every seat");

        // Three Soldier DPS on the Twin Rifle (owner, Dec 2026: two of three fought with a Calling's Rocket Pod): no seat is
        // given a Calling that replaces its weapon or adds one to swap to, whatever the seed.
        for (int seed = 1; seed <= 6; seed++)
        {
            var dps = new BossLab { Wave = 25, Skill = BotSkill.Casual, PlayerCount = 3, Seed = seed };
            foreach (var seat in dps.Seats) seat.Role = Role.Dps;
            var h = new Session();
            dps.Start(h, nextPort++);
            for (int i = 0; i < 300 && !(h.Game.Running && h.Game.Players.Count >= 3 && dps.FightTime > 0f); i++) { Step(h, dt); dps.StepClients(dt); dps.UpdateClients(dt); dps.Watch(dt); Nap(2); }
            bool kept = h.Game.Players.Count == 3 && h.Game.Players.Values.All(p => p.Weapon.Id == WeaponId.TwinRifle && Game.WayOf(Game.CallingNow(p)) != Game.CallingWay.Replace && !Game.HasSecondSlot(p));
            dps.Stop();
            if (!kept || seed == 6)
            {
                Check(kept, "Boss Lab: every seat fights with the weapon picked in the setup (3 Twin Rifles, seed " + seed + ")");
                break;
            }
        }
    }

    // F1 "Bot plays for you" drives the Boss Lab's smart bot (BotSkill.Good): it fights through waves, picks its
    // level-up cards and finishes shopping in the Bazaar by itself.
    static void F1BotTest(float dt)
    {
        var cleared = typeof(Game).GetMethod("WaveCleared", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 1, StartWave = 1 }, port, false, "Bot", Role.Dps);
        var g = host.Game;
        g.Bot = true; g.BotLevel = BotSkill.Good;
        host.StartMatch();
        g.DevSetGod(1, true);  // god mode only stops it dying; it still has to clear the waves
        var me = g.Players[1];
        for (int f = 0; f < 60 * 150 && g.Wave < 4; f++) Step(host, dt);
        Console.WriteLine("  F1 bot: wave {0}, {1} cards taken, {2} picks pending, score {3}", g.Wave, me.Taken.Count, me.PendingPicks, g.Score);
        Check(g.Wave >= 4 && me.Taken.Count > 0 && g.Score > 0, "the F1 smart bot clears waves and picks its level-up cards");

        g.CurrentPath = PathId.Bazaar; g.PathFrom = 6; g.PathTo = 9; g.Wave = 9; g.BossSlot = false;
        for (int f = 0; f < 60 * 20 && !(g.State == MatchState.Fighting && g.Enemies.Count > 0); f++) Step(host, dt);
        foreach (var e in g.Enemies.Values) e.Hp = 0f;
        me.Vectors = 300;
        int taken = me.Taken.Count;
        cleared.Invoke(g, null);
        bool opened = false;
        for (int f = 0; f < 60 * 15 && !(opened && g.State == MatchState.Fighting); f++) { Step(host, dt); opened |= g.ShopOpen; }
        Check(opened && g.State == MatchState.Fighting && !g.ShopOpen && me.Taken.Count > taken, "the F1 smart bot shops in the Bazaar, finishes, and the run carries on");
        host.Leave("");
    }

    // Quick Play's boss fights, measured (Docs/QuickPlay.md): every boss after waves 10, 20 and 30 against bots with a
    // typical build for that wave, with Quick Play's boss health (aimed at about two minutes).
    // run.sh 1 1 quickfights [runs] [waves, e.g. 10,20,30] [skill 1-3] [seat] [seat] [seat]   (default: 2 runs, 10,20,30, Good, T/S/0 D/S/0)
    static void QuickFightsReport(string[] args)
    {
        int runs = args.Length > 3 ? int.Parse(args[3]) : 2;
        var waves = (args.Length > 4 ? args[4] : "10,20,30").Split(',').Select(int.Parse).ToArray();
        var skill = args.Length > 5 ? (BotSkill)int.Parse(args[5]) : BotSkill.Good;
        var seats = args.Length > 6 ? args.Skip(6).ToArray() : new[] { "T/S/0", "D/S/0" };
        Console.WriteLine("  Quick Play boss fights: {0} [{1}], {2} run(s) each; target ~{3:0} s", skill, string.Join(" ", seats), runs, QuickPlay.FightSeconds);
        Console.WriteLine("  {0,-16} {1,5} {2,9} {3,9} {4,8} {5,8} {6,7}", "boss", "after", "won/runs", "avg fight", "HP left", "downs", "HP");
        foreach (var boss in Defs.Bosses)
            foreach (int wave in waves)
            {
                int won = 0, downs = 0;
                float time = 0f, left = 0f, hp = 0f;
                for (int run = 0; run < runs; run++)
                {
                    var lab = LabFight(wave, skill, seats, 2000 + run * 7 + wave, boss);
                    if (lab.Outcome == LabOutcome.Won) won++;
                    time += lab.FightTime;
                    left += lab.BossHpFrac;
                    foreach (var st in lab.Stats.Values) downs += st.Downs;
                    hp = Math.Max(hp, lab.BossMaxHp);
                    lab.Stop();
                }
                Console.WriteLine("  {0,-16} {1,5} {2,9} {3,8:0}s {4,7:0}% {5,8:0.0} {6,7:0}", Defs.Get(boss).Name, wave, won + "/" + runs, time / runs, left / runs * 100f, (float)downs / runs, hp);
            }
    }
}
