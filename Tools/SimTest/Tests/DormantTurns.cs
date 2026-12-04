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
        Run(s, dt, 0.6f, () => cg.Expanded.Count == 2, noPicks);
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
        Check(g.Expanded.Count >= 4, "two rooms built (" + g.Expanded.Count + " boxes)");
        var before = new HashSet<int>(g.Enemies.Keys);
        var keepCells = CellLayouts.All;
        Func<SetSpawn[], CellLayout> cellOf = sp => { var l = CellGen.Empty("Dormant turns"); l.Spawns = sp; return l; };
        CellLayouts.All = new[] { cellOf(new[] { new SetSpawn(EnemyType.GasGrenadier, 300, 300, 3) }) };
        CellLayouts.ForgetTurned();
        g.PlantSetSpawns(g.Expanded.Skip(2).Take(1).ToList());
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
        var room = g.Expanded[2];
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
}
