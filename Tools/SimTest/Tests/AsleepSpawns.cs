using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// Asleep placed enemies (owner Dec 4, SetSpawn.Wake, Core/DormantGroups.cs TickDormant): a spawn set ASLEEP saves, loads and folds its wake
// radius, sleeps on when its room is seen, and wakes (its whole group) when a player comes within the radius or one is hit.
static partial class Program
{
    static void AsleepSpawnsTest(float dt)
    {
        var lay = CellGen.Empty("Asleep");
        lay.Spawns = new[] { new SetSpawn(EnemyType.TaserGuard, 300, 300, 3).WithWake(150), SetSpawn.BasicAt(100, 100, 2) };
        string line = CellLayoutEdits.Line(lay);
        var back = CellLayoutEdits.SplitSpawns(line.Split('\t')[8]);
        string entry = LayoutFold.CellEntry(line.Split('\t'));
        Check(line.Contains("TaserGuard:300,300,3,150") && line.Contains("Basic:100,100,2") && !line.Contains("Basic:100,100,2,")
            && back.Length == 2 && back[0].Wake == 150 && back[1].Wake == 0 && back[0].At(1, 2).Wake == 150 && back[0].WithCount(5).Wake == 150
            && entry.Contains("S(EnemyType.TaserGuard, 300, 300, 3, 150)") && entry.Contains("SBasic(100, 100, 2)"),
            "an asleep spawn saves, loads and folds its wake radius (a plain one keeps 3 numbers)");

        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 6 }, port, false, "Host", Role.Tank);
        var client = JoinAs(port, false, "Friend", Role.Dps);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game; var cg = client.Game;
        Action noPicks = () => { foreach (var p in g.Players.Values) { p.PendingPicks = p.PendingLegendary = p.PendingMods = p.PendingCards = 0; p.LegendaryQueue.Clear(); p.Offer = null; p.InvulnT = 1f; } };
        Run(s, dt, 20f, () => g.State == MatchState.Fighting && g.Wave == 6, noPicks);
        foreach (var gg in new[] { g, cg }) { gg.Diff.Set(DiffKnob.ArenaExpanding, 1f); gg.Expanded.Clear(); gg.Nodes.Clear(); gg.ExpandOpen = true; }
        Run(s, dt, 0.6f, () => cg.Expanded.Count == CoreBoxes, noPicks);
        g.Players[2].Hand[0] = (int)Expansion.MakePieceCardMods(PieceShape.Mono, 0);
        var opt = Expansion.PlacementsFor(g.Expanded, PieceShape.Mono).First();
        cg.PlayPieceCard(0, opt.Orient, opt.X, opt.Y);
        Run(s, dt, 1f, () => cg.Expanded.Count > CoreBoxes, noPicks);
        var room = g.Expanded[CoreBoxes];
        var before = new HashSet<int>(g.Enemies.Keys);
        var keep = CellLayouts.All;
        CellLayouts.All = new[] { lay };
        CellLayouts.ForgetTurned();
        g.PlantSetSpawns(new List<ExpansionRoom> { room });
        CellLayouts.All = keep;
        CellLayouts.ForgetTurned();
        var mine = g.Enemies.Values.Where(e => !before.Contains(e.Id)).ToList();
        var asleep = mine.Where(e => e.WakeReach > 0f).ToList();
        var plain = mine.Where(e => e.WakeReach <= 0f).ToList();
        float reach = 150 * CellLayouts.Scale;
        Check(asleep.Count == 3 && plain.Count == 2 && mine.All(e => e.Dormant) && asleep.All(e => Math.Abs(e.WakeReach - reach) < 0.01f && e.WakeGroup == asleep[0].WakeGroup),
            "the room plants 3 asleep (radius " + reach + ") and 2 plain sleepers (" + asleep.Count + ", " + plain.Count + ")");
        var at = asleep[0].Pos;
        foreach (var e in mine) { e.Hp = e.MaxHp = 1e6f; }
        Func<float, Action> holdAt = off => () =>
        {
            noPicks();
            foreach (var p in g.Players.Values) { p.Hp = p.MaxHp; p.Downed = false; p.Pos = at + new V2(off, 0f); }
            foreach (var e in asleep) if (e.Dormant) e.Pos = at;
        };
        // (a look at a plain sleeper from close, as far from the asleep ones as it goes: that wakes the plain ones only)
        var look = Enumerable.Range(0, 16).Select(k => plain[0].Pos + V2.FromAngle(k * MathX.Tau / 16f) * 150f)
            .Where(q => !RoomFog.Blocked(g.CurrentWorld, q, plain[0].Pos)).OrderByDescending(q => q.DistanceTo(at)).First();
        Run(s, dt, 1.5f, null, () => { holdAt(0f)(); foreach (var p in g.Players.Values) p.Pos = look; });
        Check(look.DistanceTo(at) > reach && plain.All(e => !e.Dormant) && asleep.All(e => e.Dormant), "looked at from close the plain sleepers wake but the asleep ones sleep on outside their radius (" + plain.Count(e => !e.Dormant) + " woke, " + asleep.Count(e => e.Dormant) + " asleep)");
        var hurt = typeof(Game).GetMethod("HurtEnemy", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        hurt.Invoke(g, new object[] { asleep[1], 1f, g.Players.Keys.First() });
        Check(asleep.All(e => !e.Dormant), "a hit on one wakes its whole asleep group, outside the radius too");
        foreach (var e in asleep) e.Dormant = true;
        Run(s, dt, 1f, () => asleep.All(e => !e.Dormant), holdAt(reach * 0.5f));
        Check(asleep.All(e => !e.Dormant), "a player inside the radius wakes the whole asleep group");
        client.Leave(""); host.Leave("");
    }
}
