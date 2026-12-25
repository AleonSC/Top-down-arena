using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// Sleeping room groups (placed enemies, Core/DormantGroups.cs PlantSetSpawns) never take a shooter turn (Readability.cs TakesTurns): a woken room's Gas Grenadiers
// keep throwing while a far room is full of sleeping shooters.
static partial class Program
{
    static void DormantTurnsTest(float dt)
    {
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
        var friend = g.Players[2];
        for (int k = 0; k < 2; k++)  // two plain dominoes: a near room and a far one
        {
            friend.Hand[0] = (int)Expansion.MakePieceCardMods(PieceShape.Domino, 0);
            int n0 = g.Expanded.Count;
            var opts = Expansion.PlacementsFor(g.Expanded, PieceShape.Domino);
            var a = k == 0 ? opts.First() : opts.Last();
            cg.PlayPieceCard(0, a.Orient, a.X, a.Y);
            Run(s, dt, 1f, () => cg.Expanded.Count > n0, noPicks);
        }
        Check(g.Expanded.Count >= CoreBoxes + 2, "two rooms built (" + g.Expanded.Count + " boxes)");
        var before = new HashSet<int>(g.Enemies.Keys);
        var keepCells = CellLayouts.All;
        Func<SetSpawn[], CellLayout> cellOf = sp => { var l = CellGen.Empty("Dormant turns"); l.Spawns = sp; return l; };
        CellLayouts.All = new[] { cellOf(new[] { new SetSpawn(EnemyType.GasGrenadier, 300, 300, 3) }) };
        CellLayouts.ForgetTurned();
        g.PlantSetSpawns(g.Expanded.Skip(CoreBoxes).Take(1).ToList());
        var awake = g.Enemies.Values.Where(e => !before.Contains(e.Id)).ToList();
        before = new HashSet<int>(g.Enemies.Keys);
        var far = g.Expanded.Skip(g.Expanded.Count - 1).ToList();
        CellLayouts.All = new[] { cellOf(new[] { new SetSpawn(EnemyType.TaserGuard, 200, 300, 6), new SetSpawn(EnemyType.GasGrenadier, 400, 300, 6) }) };
        CellLayouts.ForgetTurned();
        g.PlantSetSpawns(far);
        CellLayouts.All = keepCells;
        CellLayouts.ForgetTurned();
        var asleep = g.Enemies.Values.Where(e => !before.Contains(e.Id)).ToList();
        Check(awake.Count >= 3 && asleep.Count > 2 * g.ShooterLimit, "a near room of grenadiers and a far room of sleeping shooters (" + awake.Count + ", " + asleep.Count + " over a limit of " + g.ShooterLimit + ")");
        foreach (var e in awake) e.Dormant = false;
        var room = g.Expanded[CoreBoxes];
        var mid = new V2((room.X + room.X1) / 2f, (room.Y + room.Y1) / 2f);
        var throws = new Dictionary<int, int>(); var last = new Dictionary<int, float>();
        bool sleeperTurn = false;
        Run(s, dt, 10f, null, () =>
        {
            noPicks();
            foreach (var p in g.Players.Values) { p.Hp = p.MaxHp; p.Downed = false; p.Pos = mid + new V2(200f, 0f); }
            foreach (var e in awake)
            {
                if (e.FireT > 3.5f && (!last.ContainsKey(e.Id) || last[e.Id] < 3.5f))  // a throw resets FireT to GrenadierEvery (3.6 s)
                    throws[e.Id] = (throws.ContainsKey(e.Id) ? throws[e.Id] : 0) + 1;
                last[e.Id] = e.FireT;
            }
            if (asleep.Any(e => e.Dormant && e.ShootT > 0f)) sleeperTurn = true;
        });
        Check(!sleeperTurn, "a sleeping enemy never holds a shooter turn");
        int total = throws.Values.Sum();
        Check(total >= awake.Count && awake.All(e => e.Hp <= 0f || throws.ContainsKey(e.Id)), "every woken grenadier throws at you (" + total + " throws from " + awake.Count + " in 10 s)");
        client.Leave(""); host.Leave("");
    }

    // Sleepers woken in a wave's break fight there (EnemyAI.cs `fights`, Docs/FogOfWar.md): a Shiv leaps and a Taser Guard fires (owner Dec 5: they only circled).
    static void DormantBreakTest(float dt)
    {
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
        var friend = g.Players[2];
        friend.Hand[0] = (int)Expansion.MakePieceCardMods(PieceShape.Domino, 0);
        int n0 = g.Expanded.Count;
        var a = Expansion.PlacementsFor(g.Expanded, PieceShape.Domino).First();
        cg.PlayPieceCard(0, a.Orient, a.X, a.Y);
        Run(s, dt, 1f, () => cg.Expanded.Count > n0, noPicks);
        var before = new HashSet<int>(g.Enemies.Keys);
        var keepCells = CellLayouts.All;
        var cell = CellGen.Empty("Dormant break");
        cell.Spawns = new[] { new SetSpawn(EnemyType.Shiv, 300, 300, 2), new SetSpawn(EnemyType.TaserGuard, 300, 300, 2) };
        CellLayouts.All = new[] { cell };
        CellLayouts.ForgetTurned();
        g.PlantSetSpawns(g.Expanded.Skip(n0).Take(1).ToList());
        CellLayouts.All = keepCells;
        CellLayouts.ForgetTurned();
        var group = g.Enemies.Values.Where(e => !before.Contains(e.Id)).ToList();
        Check(group.Count >= 4 && group.All(e => e.Dormant), "sleeping groups of Shivs and Taser Guards (" + group.Count + ")");
        Run(s, dt, 120f, () => g.State == MatchState.Intermission, () =>
        {
            noPicks();
            foreach (var id in g.Enemies.Values.Where(e => !e.Dormant).Select(e => e.Id).ToList())
                g.Enemies.Remove(id);  // the wave is beaten as it comes in: only the sleepers are left
        });
        Check(g.State == MatchState.Intermission && !g.BreakFoes && !g.Battle, "the wave clears with the sleepers left, no fight while they sleep (" + g.State + ")");
        foreach (var e in group) e.Dormant = false;  // a player walks in: they wake in the break
        var mid = group[0].Pos;  // (a cell's group: its Shivs and Taser Guards round one spot)
        var spawnMinion = typeof(Game).GetMethod("SpawnMinion", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var turret = (Minion)spawnMinion.Invoke(g, new object[] { MinionKind.Turret, g.Players[1], mid + new V2(110f, 0f), 30f, false });  // a summon of yours in the break
        bool leapt = false; int shots = 0, turretShots = 0; float turretLast = turret.Cd; var last = new Dictionary<int, float>();
        Run(s, dt, 8f, null, () =>
        {
            noPicks();
            g.StateTimer = 30f;  // (the break holds)
            foreach (var p in g.Players.Values) { p.Hp = p.MaxHp; p.Downed = false; p.Pos = mid + new V2(150f, 0f); }
            foreach (var e in group)
            {
                if (e.Type == EnemyType.Shiv && e.Phase == 2) leapt = true;
                if (e.Type == EnemyType.TaserGuard && last.ContainsKey(e.Id) && e.FireT > last[e.Id] + 0.5f) shots++;  // a shot resets FireT
                last[e.Id] = e.FireT;
            }
            if (turret.Cd > turretLast + 0.1f) turretShots++;  // a shot resets its Cd
            turretLast = turret.Cd;
        });
        Check(g.State == MatchState.Intermission && g.BreakFoes && g.Battle, "still the break, and a fight (BreakFoes)");
        Check(turretShots > 0, "your summoned turret fights back in the break (" + turretShots + " shots)");
        Check(leapt, "a woken Shiv leaps at you in the break");
        Check(shots > 0, "a woken Taser Guard fires in the break (" + shots + " shots)");
        client.Leave(""); host.Leave("");
    }
}
