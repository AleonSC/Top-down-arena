using System;
using System.Linq;
using Arena;

// The F1 dock's SKIP TO BOSS (Game.DevSkipToBoss, Core/DevTools.cs): a Campaign jumps to the break before its next boss with everyone
// levelled up to what they'd typically have, and the fight waits for the picks and then for the team at the boss gate.
static partial class Program
{
    static void SkipToBossTest(float dt)
    {
        bool keepGates = Game.GatesOn;
        Game.LongRunDefault = true;
        Game.GatesOn = true;
        try
        {
            int port = nextPort++;
            var host = HostAs(new Session { AutoStart = 2, StartWave = 1 }, port, false, "Host", Role.Tank);
            var client = JoinAs(port, false, "Friend", Role.Dps);
            var s = new[] { host, client };
            WaitForGame(host, client, dt);
            var g = host.Game; var c = client.Game;
            g.DevSetGod(1, true); g.DevSetGod(2, true);
            // Every pick: the first card, by whoever has one up.
            Action pick = () => { foreach (var x in s) if (x.Game.Me != null && x.Game.Me.Offer != null) x.Game.PickUpgrade(0); };
            Func<Game, string> levels = x => string.Join("/", x.Players.Values.OrderBy(p => p.Id).Select(p => p.Level));

            // Mid-fight on wave 1, with a level-up already won: the Warden is next.
            Run(s, dt, 60f, () => g.State == MatchState.Fighting && g.Enemies.Count > 0, pick);
            Run(s, dt, 0.5f);
            g.DevLevelUp(1);
            int want = Game.TypicalBossLevel(5);
            Check(g.DevNextBoss == 5 && g.State == MatchState.Fighting && g.Players[1].Offer == null && g.Players[1].PendingPicks > 0, "mid-fight on wave 1 the next boss is the one after wave 10 (track wave 5)");
            c.DevSkipToBoss();
            Run(s, dt, 0.2f);
            Check(g.Wave == 1 && c.Wave == 1, "only the host can skip");
            int had = g.Players[1].Level;
            g.DevSkipToBoss();
            int owed = g.Players[1].PendingPicks;
            Run(s, dt, 0.5f);
            Console.WriteLine("  skipped: shown wave {0} (client {1}), {2}, boss next {3}/{4}, levels {5} (client {6}), picks owed {7}, milestones {8}", g.ShownWave, c.ShownWave, g.State, g.BossNext, c.BossNext,
                levels(g), levels(c), owed, g.Players[1].PendingMilestones);
            Check(g.ShownWave == 10 && c.ShownWave == 10 && g.State == MatchState.Intermission && g.BossNext && c.BossNext && g.Enemies.Count == 0, "the skip lands on the break after wave 10, the Warden next, on every screen");
            Check(g.Players.Values.All(p => p.Level == want) && c.Players.Values.All(p => p.Level == want), "everyone is at the typical level for the Warden (" + want + ")");
            Check(owed >= want - 1 && had == 2 && g.Players.Values.All(p => p.Offer != null) && c.Me.Offer != null, "every level's pick is offered, the one won in the fight included");

            // The wave waits: for the picks, then for the team (the wave box, the boss gate).
            Run(s, dt, 8f);
            Check(g.State == MatchState.Intermission && !g.GateUp, "the fight waits while anyone is still picking");
            Run(s, dt, 60f, () => !g.AnyonePicking(), pick);
            Run(s, dt, 6f);
            Console.WriteLine("  picked: {0} and {1} cards; state {2}, gate {3}/{4}, report for wave {5}/{6}", g.Players[1].Taken.Count, g.Players[2].Taken.Count, g.State, g.GateUp, c.GateUp, g.WaveReport?.Wave, c.WaveReport?.Wave);
            Check(g.Players.Values.All(p => p.Taken.Count >= want - 1) && g.State == MatchState.Intermission && g.GateUp && c.GateUp && g.WaveReport.Wave == 5 && c.WaveReport.Wave == 5,
                "after the picks the usual break before a boss is up: the wave box and the boss gate, no countdown");
            g.SetMyReady(true); c.SetMyReady(true);
            Run(s, dt, 15f, () => g.State == MatchState.Fighting);
            Run(s, dt, 1f);
            Check(g.State == MatchState.Fighting && g.BossSlot && Find(client, EnemyType.Warden) != null, "Start from everyone and the Warden comes");

            // Out of the boss fight: the next boss is the one after it, and nobody is left behind in the boss's arena.
            Check(g.DevNextBoss == 10, "while a boss is fought the skip goes to the next one");
            int before = g.Players[2].Level;
            g.DevSkipToBoss();
            Run(s, dt, 0.1f);
            Check(!g.GateUp, "the gate waits for the beam back out of the boss's arena");
            Run(s, dt, 60f, () => !g.AnyonePicking(), pick);
            Run(s, dt, 5f);
            Console.WriteLine("  again: shown wave {0}, next {1}, levels {2} (were {3}), gate {4}, arena up {5}", g.ShownWave, g.BossAt(g.Wave), levels(g), before, g.GateUp, g.BossArenaUp);
            Check(g.ShownWave == 20 && g.BossNext && g.BossAt(g.Wave) == EnemyType.HiveQueen && Find(host, EnemyType.Warden) == null && g.Players.Values.All(p => p.Level == Game.TypicalBossLevel(10)) && g.GateUp && !g.BossArenaUp
                && g.Players.Values.All(p => p.Pos.CloserThan(g.GatePos, 3000f)), "a skip out of the fight lands before the Hive Queen, back in the hub");

            // In that break it moves on again; the levels are a floor, never taken away; after the last boss there's none.
            g.Players[1].Level = 60;
            g.DevSkipToBoss();
            Check(g.Wave == 15 && g.Players[1].Level == 60 && g.Players[2].Level == Game.TypicalBossLevel(15), "in the break before a boss it goes to the one after, and never lowers a level");
            for (int i = 0; i < 12; i++) g.DevSkipToBoss();
            Check(g.Wave == Game.MaxWave && g.BossNext && g.DevNextBoss == 0, "it stops at the last boss");
            host.Leave(""); client.Leave("");
        }
        finally
        {
            Game.LongRunDefault = false;
            Game.GatesOn = keepGates;
        }
    }

    // SKIP WAVE in a fight where someone has levelled up: the pick is offered, so the jump doesn't hang on it.
    static void JumpWithPickTest(float dt)
    {
        var host = HostAs(new Session { AutoStart = 1, StartWave = 1 }, nextPort++, false, "Solo", Role.Dps);
        host.StartMatch();
        var s = new[] { host };
        var g = host.Game;
        g.DevSetGod(1, true);
        Action pick = () => { if (g.Me.Offer != null) g.PickUpgrade(0); };
        Run(s, dt, 60f, () => g.State == MatchState.Fighting, pick);
        g.DevLevelUp(1);
        typeof(Game).GetMethod("PlacePortal", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(g, new object[] { ChallengeKind.KillRush, RoomPhase.Locked });
        g.DevJumpToWave(3);
        Check(g.Me.Offer != null, "a jump out of a fight offers the picks won in it");
        Check(g.ChallengePhase == RoomPhase.None, "the skipped wave's locked Data Gate goes");
        Run(s, dt, 15f, () => g.State == MatchState.Fighting && g.Wave == 3, pick);
        Check(g.State == MatchState.Fighting && g.Wave == 3, "...and the wave starts once they're taken");
        host.Leave("");
    }
}
