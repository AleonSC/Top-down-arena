using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Arena;

// The retired layouts as test data (Docs/CleanSlate.md): the game ships with no cell layouts and bare core plans, so the suites that
// test how layouts work (rooms, traps, sets, the Cell Editor's lines and folding) load the retired ones from Retired/ first.
// `BareSlate` runs a check on the game as it ships (no cells, bare core).
static partial class Program
{
    static CellLayout[] retiredCells;
    static int[][][] retiredCore;

    /// Retired/ in the repository (walking up from the working folder).
    static string RetiredDir()
    {
        for (var d = new DirectoryInfo(Directory.GetCurrentDirectory()); d != null; d = d.Parent)
            if (Directory.Exists(Path.Combine(d.FullName, "Retired")) && Directory.Exists(Path.Combine(d.FullName, "Assets")))
                return Path.Combine(d.FullName, "Retired");
        throw new DirectoryNotFoundException("Retired/ not found above " + Directory.GetCurrentDirectory());
    }

    /// Puts the retired cell layouts in `CellLayouts.All` and the retired core plans in `CoreLayouts.All` (before anything snapshots them).
    static void LoadRetired()
    {
        string dir = RetiredDir();
        var cells = new List<CellLayout>();
        foreach (var raw in File.ReadAllLines(Path.Combine(dir, "CellLayouts.txt")))
            if (raw.Length > 0 && !raw.StartsWith("#"))
                cells.Add(CellLayoutEdits.FromLine(raw.Split('\t'), 0));
        retiredCells = cells.ToArray();
        CellLayouts.All = (CellLayout[])retiredCells.Clone();
        CellLayouts.OldRoll = true;  // (the retired roll, so the suites can test how cells work: Docs/RoomTiers.md)
        CellLayouts.ForgetTurned();
        var core = new Dictionary<string, int[][]>();
        foreach (var raw in File.ReadAllLines(Path.Combine(dir, "CoreLayouts.txt")))
        {
            var f = raw.Split('\t');
            if (raw.StartsWith("#") || f.Length != 2)
                continue;
            var pieces = new List<int[]>();
            foreach (var item in f[1].Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
                pieces.Add(Array.ConvertAll(item.Split(','), int.Parse));
            core[f[0]] = pieces.ToArray();
        }
        retiredCore = new int[CoreLayouts.All.Length][][];
        for (int i = 0; i < CoreLayouts.All.Length; i++)
        {
            retiredCore[i] = core.TryGetValue(CoreLayouts.All[i].Name, out var p) ? p : new int[0][];
            CoreLayouts.All[i].Pieces = retiredCore[i];
        }
    }

    /// Runs `check` with one cell in the roll, a bare one with a placed group of three (the faction's basic enemy) in its middle, so every
    /// grid cell built holds sleepers (a room's only enemies come from its cells' ENEMY spots since Dec 4, Docs/CleanSlate.md).
    /// Forces layout `li` on every cell of room `r` (undo with CellLayouts.ClearForced).
    static void ForceCells(ExpansionRoom r, int li)
    {
        foreach (var o in CellLayouts.CellOrigins(r)) { CellLayouts.CellOf(o.X + 1, o.Y + 1, out int cx, out int cy); CellLayouts.ForcePlan(cx, cy, new CellLayouts.CellPlan { Layout = li }); }
    }

    /// A cell with set pits (as the retired Chasm: two bars across the cell), added to CellLayouts.All; returns its index.
    static int AddPitCell(string name, params int[][] pits)
    {
        var l = CellGen.Empty(name);
        l.Pits = pits.Length > 0 ? pits : new[] { new[] { 150, 150, 300, 50 }, new[] { 150, 400, 300, 50 } };
        return CellLayouts.Add(l);
    }

    static void WithPlacedEnemies(Action check)
    {
        var cells = CellLayouts.All;
        try
        {
            var l = CellGen.Empty("Placed enemies");
            l.Spawns = new[] { SetSpawn.BasicAt(300, 300, 3) };
            CellLayouts.All = new[] { l };
            CellLayouts.ForgetTurned();
            check();
        }
        finally
        {
            CellLayouts.All = cells;
            CellLayouts.ForgetTurned();
        }
    }

    /// Runs `check` on the game as it ships: no cell layouts, bare core plans, no old roll; then the retired ones are back.
    static void BareSlate(Action check)
    {
        var cells = CellLayouts.All;
        bool oldRoll = CellLayouts.OldRoll;
        var core = Array.ConvertAll(CoreLayouts.All, c => c.Pieces);
        try
        {
            CellLayouts.All = new CellLayout[0];
            CellLayouts.OldRoll = false;
            foreach (var c in CoreLayouts.All)
                c.Pieces = new int[0][];
            CellLayouts.ForgetTurned();
            check();
        }
        finally
        {
            CellLayouts.All = cells;
            CellLayouts.OldRoll = oldRoll;
            for (int i = 0; i < core.Length; i++)
                CoreLayouts.All[i].Pieces = core[i];
            CellLayouts.ForgetTurned();
        }
    }
}

static partial class Program
{
    /// The clean slate (Docs/CleanSlate.md): with no cell layouts a grid room is bare floor inside its walls, the core plans are bare,
    /// and a run still builds pieces; a cell you make joins the roll once it's in it.
    static void CleanSlateTest(float dt)
    {
        Check(retiredCells.Length == 22 && retiredCore.Length == CoreLayouts.All.Length && Array.TrueForAll(retiredCore, p => p.Length > 0),
            "the retired 22 cell layouts and every core plan are kept in Retired/ (" + retiredCells.Length + ")");
        BareSlate(() =>
        {
            var rooms = new List<ExpansionRoom>();
            for (int i = 0; i < 6; i++)
                rooms.Add(new ExpansionRoom { X = Expansion.GridX0 + i * 2 * Expansion.GridCell, Y = Expansion.GridY0 + 3 * Expansion.GridCell, W = Expansion.GridCell * (1 + i % 2), H = Expansion.GridCell, Tier = (byte)(i % 4), Sets = (byte)(i % 3) });
            Check(CellLayouts.Plans(rooms).Count == 0, "with no cells, no grid cell gets a layout: bare floor");
            var walls = new List<Solid>();
            foreach (var r in rooms)
                CellLayouts.AddWalls(walls, r, CellLayouts.Plans(rooms));
            Check(walls.Count == 0, "and no walls inside the rooms (" + walls.Count + ")");

            // A cell of yours in no room: the rooms stay bare (the old roll is retired, Docs/RoomTiers.md); with the old roll (the suites'), every lone cell takes it.
            int mine = CellLayoutEdits.AddNew(CellLayoutEdits.Clone(retiredCells[0]), "Mine");
            CellLayouts.ForgetTurned();
            Check(CellLayouts.Plans(rooms).Count == 0, "a new cell in no room leaves the rooms bare: no old roll");
            CellLayouts.OldRoll = true;
            var plans = CellLayouts.Plans(rooms);
            CellLayouts.OldRoll = false;
            Check(plans.Count > 0 && plans.Values.All(p => p.Layout == mine), "with the old roll (the suites') a cell is taken by every grid cell (" + plans.Count + ")");

            // A run on the bare slate: the host places pieces and the friend sees them, no layouts anywhere.
            int port = nextPort++;
            var host = HostAs(new Session { AutoStart = 2, StartWave = 6 }, port, false, "Host", Role.Tank);
            var client = JoinAs(port, false, "Friend", Role.Dps);
            var s = new[] { host, client };
            CellLayouts.All = new CellLayout[0];
            CellLayouts.ForgetTurned();
            WaitForGame(host, client, dt);
            var g = host.Game; var cg = client.Game;
            Action noPicks = () => { foreach (var p in g.Players.Values) { p.PendingPicks = p.PendingLegendary = p.PendingMods = p.PendingCards = 0; p.LegendaryQueue.Clear(); p.Offer = null; } };
            Run(s, dt, 20f, () => g.State == MatchState.Fighting && g.Wave == 6, noPicks);
            foreach (var gg in new[] { g, cg }) { gg.Diff.Set(DiffKnob.ArenaExpanding, 1f); gg.Expanded.Clear(); gg.Nodes.Clear(); gg.ExpandOpen = true; }
            Run(s, dt, 0.6f, () => cg.Expanded.Count == 2, noPicks);
            g.Players[g.MyId].Hand[0] = (int)Expansion.MakePieceCard(PieceShape.Mono);
            var spot = Expansion.PlacementsFor(g.Expanded, PieceShape.Mono).First();
            g.PlayPieceCard(0, spot.Orient, spot.X, spot.Y);
            Run(s, dt, 1f, () => cg.Expanded.Count == 3, noPicks);
            Check(g.Expanded.Count == 3 && cg.Expanded.Count == 3 && g.State == MatchState.Fighting, "a run on the bare slate builds a piece on both machines");
        });
    }
}
