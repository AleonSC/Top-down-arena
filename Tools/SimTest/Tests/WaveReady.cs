using System;
using System.Linq;
using Arena;

// The between-waves ready system and the wave's numbers and awards (Core/WaveReady.cs).
static partial class Program
{
    static void WaveReadyTest(float dt)
    {
        var s = StartTeam(dt, 3);
        var g = s[0].Game;
        var c = s[1].Game;
        var h = s[2].Game;  // (the test team's Healer does what the client does, so "the other player" is both of them)
        Run(s, dt, 15, () => g.State == MatchState.Fighting);
        // Pretend the host did the work this wave: more kills and damage than the client.
        g.Players[1].Run.Kills += 10; g.Players[1].Run.DamageDealt += 500f;
        g.Players[2].Run.Kills += 3; g.Players[2].Run.DamageDealt += 100f;
        g.Players[1].Run.VectorsGot += 30; g.Players[1].Run.EliteKills += 2; g.Players[1].Level += 1;  // (the report's spoils: vectors earned, elites, a level)
        g.Players[1].Run.Br.Dealt[(int)DealtSrc.Ability] += 250f;
        g.Players[1].Run.Br.Taken.TryGetValue("Test Spike", out float spike);
        g.Players[1].Run.Br.Taken["Test Spike"] = spike + 5000f;  // (more than anything real: it tops Hurt most by)
        Run(s, dt, 60, () => g.State == MatchState.Intermission, () => { foreach (var e in g.Enemies.Values) e.Hp = 0f; });
        Check(g.State == MatchState.Intermission, "the wave is cleared");
        Run(s, dt, 0.5f);
        var rep = g.WaveReport;
        Check(rep != null && rep.Wave == g.Wave && rep.Lines.Count == 3, "the host has the wave's summary: " + (rep == null ? "none" : rep.Lines.Count + " lines"));
        var l1 = rep.For(1); var l2 = rep.For(2);
        Check(l1.Kills >= 10 && l1.Damage >= 500f && l2.Kills >= 3, "each player's kills and damage are this wave's: " + l1.Kills + "/" + l2.Kills);
        Check((l1.Awards & WaveAward.MostKills) != 0 && (l1.Awards & WaveAward.MostDamage) != 0 && (l2.Awards & (WaveAward.MostKills | WaveAward.MostDamage)) == 0,
            "the player with the most kills and damage gets those awards, and the other doesn't");
        Check(c.WaveReport != null && c.WaveReport.Wave == rep.Wave && c.WaveReport.For(1).Awards == l1.Awards, "the client gets the same summary and awards");
        Check(l1.Vectors >= 30 && l1.Elites == 2 && l1.Levels >= 1, "the host's line has this wave's vectors, elites and levels: " + l1.Vectors + "/" + l1.Elites + "/" + l1.Levels);
        int byType = rep.Kinds.Sum(k => k.Count);
        bool sorted = true;
        for (int i = 1; i < rep.Kinds.Count; i++)
            sorted &= rep.Kinds[i - 1].Count >= rep.Kinds[i].Count;
        Check(sorted && byType <= rep.Lines.Sum(l => l.Kills), "the kills by type are most first and no more than the kills: " + byType + " in " + rep.Kinds.Count + " types");
        var cl = c.WaveReport.For(1);
        Check(cl.Vectors == l1.Vectors && cl.Elites == l1.Elites && cl.Levels == l1.Levels && c.WaveReport.Chests == rep.Chests && c.WaveReport.Kinds.Count == rep.Kinds.Count,
            "the client gets the same vectors, elites, levels, chests and kills by type");
        Check(l1.Dealt[(int)DealtSrc.Ability] >= 250f && l1.HurtBy.Count > 0 && l1.HurtBy[0].Key == "Test Spike" && Math.Abs(l1.HurtBy[0].Value - 5000f) < 600f && l1.HurtBy.Count <= WaveLine.HurtKept,
            "the line has this wave's damage by source and what hurt most, most first: " + (l1.HurtBy.Count > 0 ? l1.HurtBy[0].Key : "none"));
        Check(cl.Dealt.SequenceEqual(l1.Dealt) && cl.HurtBy.Count == l1.HurtBy.Count && cl.HurtBy[0].Key == l1.HurtBy[0].Key, "the client gets the same damage by source and Hurt most by");
        Check(!g.Players[1].Ready && !g.Players[2].Ready, "nobody is ready as a break begins");

        // Everyone on auto-ready (the default): the break runs on its usual countdown.
        Run(s, dt, 15, () => g.State == MatchState.Fighting, () => { foreach (var p in g.Players.Values) p.PendingPicks = 0; });
        Check(g.State == MatchState.Fighting, "with everyone on auto-ready the next wave starts by itself");

        // Switch to manual: the next break waits.
        g.SetMyAutoReady(false); c.SetMyAutoReady(false); h.SetMyAutoReady(false);
        Run(s, dt, 0.5f);
        Check(!g.Players[1].AutoReady && !g.Players[2].AutoReady && !c.Players[1].AutoReady && !c.Players[2].AutoReady, "Auto-ready off reaches the host and the other player");
        Run(s, dt, 60, () => g.State == MatchState.Intermission, () => { foreach (var e in g.Enemies.Values) e.Hp = 0f; });
        Run(s, dt, 15, () => !g.AnyonePicking());
        float t0 = g.StateTimer;
        Run(s, dt, 6f);
        Check(g.State == MatchState.Intermission && Math.Abs(g.StateTimer - t0) < 0.01f, "nobody ready: the break waits (timer still {0:0.0})".Replace("{0:0.0}", g.StateTimer.ToString("0.0")));
        // Status chips (Docs/RoundFlow.md step 2): the client says its build window is open, the host works out the chip and sends it back.
        c.SetMyBreakUi(Game.BreakUiBuild); g.SetMyBreakUi(Game.BreakUiOut);
        Run(s, dt, 0.5f);
        Check(g.Players[2].Break == BreakStatus.Building && c.Players[2].Break == BreakStatus.Building, "a client's open build window shows as Building on both screens: " + g.Players[2].Break + "/" + c.Players[2].Break);
        Check(g.Players[1].Break == BreakStatus.Looting && c.Players[1].Break == BreakStatus.Looting, "the host out in the arena shows as Looting: " + c.Players[1].Break);
        c.SetMyBreakUi(Game.BreakUiShop);
        Run(s, dt, 0.5f);
        Check(c.Players[2].Break == BreakStatus.Shopping, "the shop screen shows as Shopping");
        g.Players[2].PendingPicks = 1;
        Check(g.StatusOf(g.Players[2]) == BreakStatus.Picking, "picks still to make show as Picking, ahead of the rest");
        g.Players[2].PendingPicks = 0;
        g.SetMyReady(true);
        Run(s, dt, 0.5f);
        Check(g.Players[1].Ready && c.Players[1].Ready, "the host's Ready reaches the client");
        Check(c.Players[1].Break == BreakStatus.Ready, "Ready shows as Ready, whatever the screen shows");
        Run(s, dt, 6f);
        Check(g.State == MatchState.Intermission, "one of two ready: still waiting");
        Check(g.CoopClockOn && c.CoopClockOn && g.StateTimer < Game.CoopBreakLimit - 5f && g.StateTimer > 0f,
            "one of two ready: the co-op break clock runs on both screens (" + g.StateTimer.ToString("0.0") + " s of " + Game.CoopBreakLimit + " left)");
        c.SetMyReady(true); h.SetMyReady(true);
        Run(s, dt, 0.5f);
        Check(g.AllReady() && g.State == MatchState.Intermission, "both ready: the short countdown runs");
        Run(s, dt, Game.ReadyCountdown + 1.5f, () => g.State == MatchState.Fighting);
        Check(g.State == MatchState.Fighting, "the next wave starts within the ready countdown");
        Check(!g.Players[1].Ready || g.Wave > rep.Wave, "(a new wave is on)");

        // Ready can be taken back while the others wait.
        Run(s, dt, 60, () => g.State == MatchState.Intermission, () => { foreach (var e in g.Enemies.Values) e.Hp = 0f; });
        Run(s, dt, 15, () => !g.AnyonePicking());
        g.SetMyReady(true); Run(s, dt, 0.3f);
        g.SetMyReady(false); Run(s, dt, 0.3f);
        Check(!g.Players[1].Ready && !c.Players[1].Ready, "Ready can be undone");
        // One on auto-ready counts as ready.
        c.SetMyAutoReady(true); h.SetMyAutoReady(true); g.SetMyReady(true);
        Run(s, dt, Game.ReadyCountdown + 1.5f, () => g.State == MatchState.Fighting);
        Check(g.State == MatchState.Fighting, "one on auto-ready and the other pressing Ready starts the wave");
        // The co-op break clock: one ready, the other never is; the wave starts anyway after CoopBreakLimit.
        c.SetMyAutoReady(false); h.SetMyAutoReady(false);
        Run(s, dt, 60, () => g.State == MatchState.Intermission, () => { foreach (var e in g.Enemies.Values) e.Hp = 0f; });
        Run(s, dt, 15, () => !g.AnyonePicking());
        g.SetMyReady(true);
        float waited = 0f;
        Run(s, dt, Game.CoopBreakLimit + 3f, () => g.State == MatchState.Fighting, () => waited += dt);
        Console.WriteLine("  co-op break clock: the wave started after {0:0.0} s with one of two ready", waited);
        Check(g.State == MatchState.Fighting && waited > Game.CoopBreakLimit - 2f, "one of two ready: the wave starts by itself after " + Game.CoopBreakLimit + " s");
        // The clock holds while someone not yet ready has the build map open, and runs again once they close it.
        Run(s, dt, 60, () => g.State == MatchState.Intermission, () => { foreach (var e in g.Enemies.Values) e.Hp = 0f; });
        Run(s, dt, 15, () => !g.AnyonePicking());
        g.SetMyReady(true);
        c.SetMyBreakUi(Game.BreakUiBuild);
        Run(s, dt, 1f);
        float held = g.StateTimer;
        Run(s, dt, 10f);
        Check(g.State == MatchState.Intermission && c.Players[2].Break == BreakStatus.Building && c.AnyoneBuilding() && Math.Abs(g.StateTimer - held) < 0.01f,
            "someone building: the break's clock holds (" + held.ToString("0.0") + " -> " + g.StateTimer.ToString("0.0") + " s)");
        c.SetMyBreakUi(Game.BreakUiBox);
        Run(s, dt, 3f);
        Check(g.StateTimer < held - 2f, "the build map closed: the clock runs again (" + g.StateTimer.ToString("0.0") + " s)");
        // The hold has a cap: building the whole break still starts the wave after BuildHoldMax more.
        c.SetMyBreakUi(Game.BreakUiBuild);
        float waitedB = 0f;
        Run(s, dt, Game.CoopBreakLimit + Game.BuildHoldMax + 3f, () => g.State == MatchState.Fighting, () => waitedB += dt);
        Check(g.State == MatchState.Fighting && waitedB > Game.BuildHoldMax - 12f, "the hold's cap: the wave starts after " + waitedB.ToString("0") + " s more");
        s[0].Leave(""); s[1].Leave("");
    }
}
