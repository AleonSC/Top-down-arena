using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// Cell content sets (Core/CellSets.cs, Docs/CellContentSets.md): the Cell Editor's swap, the picks by a piece's modifiers, the wire.
static partial class Program
{
    static void CellSetsTest(float dt)
    {
        // The editor's swap: showing a set puts its contents in the fields and the base in the set; the saved line never changes.
        int kb = CellLayouts.IndexOf("Kill Box");
        var l = CellLayoutEdits.Clone(CellLayouts.All[kb]);
        string line = CellLayoutEdits.Line(l);
        CellSets.Show(l, 0);
        Check(l.ActiveSet == 0 && l.SetTraps.Length == 2 && l.Sets[0].SetTraps.Length == 0 && CellLayoutEdits.Line(l) == line, "showing a set swaps its contents onto the canvas; the saved line stays the same");
        var copy = CellLayoutEdits.Clone(l);
        CellSets.Show(l, -1);
        Check(l.ActiveSet == -1 && l.SetTraps.Length == 0 && CellLayoutEdits.Line(l) == line && copy.ActiveSet == 0 && CellLayoutEdits.Line(copy) == line, "back to the base, and a copy (an UNDO step) keeps its own view");
        var m = CellLayouts.Mirrored(CellLayouts.All[kb]);
        Check(m.Sets.Length == 1 && m.Sets[0].SetTraps[1][1] == CellLayouts.Cell - (250 + 100), "a mirrored layout mirrors its sets too");
        var turned = CellGen.Map(CellLayouts.All[kb], (x, y) => new[] { CellLayouts.Cell - y, x }, false);
        Check(turned.Sets.Length == 1 && turned.Sets[0].SetTraps[1][1] == CellLayouts.Cell - (450 + 50) && turned.Sets[0].SetTraps[1][2] == 250 && turned.Sets[0].SetTraps[1][3] == 50,
            "a turned layout turns its sets too (Kill Box's spike plate: (x, y) to (600 - y, x), its sides swapped)");

        // An old line from the Cell Editor artifact (its EXPORT FILE, with the retired slots) reads: its walls, enemies and set, the slots read past
        // and saved as empty fields in their old places (Docs/CleanSlate.md step 3).
        string web = "Open Plaza\t50,50,50,50;500,500,50,50\t130,130;470,470\t300,150,0;300,450,0;160,300,0;440,300,0\t470,130\t\t\t\t\t\t\t\t\t\t\tCombat/1/130,130;470,470;300,120/300,150,0;300,450,0;160,300,0;440,300,0/470,130///Basic:300,120,3/";
        var fromWeb = CellLayoutEdits.FromLine(web.Split('\t'), 0);
        string webNow = "Open Plaza\t50,50,50,50;500,500,50,50\t\t\t\t\t\t\t\t\t\t\t\t\t\tCombat/1//////Basic:300,120,3/";
        Check(fromWeb.Sets.Length == 1 && fromWeb.Sets[0].Tag == SetTag.Combat && fromWeb.Sets[0].Spawns.Length == 1 && fromWeb.Walls.Length == 2 && CellLayoutEdits.Line(fromWeb) == webNow
            && CellLayoutEdits.Line(CellLayoutEdits.FromLine(webNow.Split('\t'), 0)) == webNow, "an old line the Cell Editor artifact exported reads (its slots read past) and saves with the slot fields empty (" + CellLayoutEdits.Line(fromWeb) + ")");

        // Picks: a plain piece takes a Plain set, a Combat piece a Combat set, a Loot piece a Loot set's chests (and a Plain set's rest).
        var saved = CellLayouts.All.Select(CellLayoutEdits.Clone).ToArray();
        try
        {
            for (int i = 0; i < CellLayouts.All.Length; i++)
                CellLayouts.All[i].Sets = new[]
                {
                    new CellSet { Tag = SetTag.Plain, Spawns = new[] { SetSpawn.BasicAt(150, 150, 3) } },
                    new CellSet { Tag = SetTag.Combat, SetTraps = new[] { new[] { (int)TrapKind.Slow, 100, 250, 50, 50, 0 } } },
                    new CellSet { Tag = SetTag.Loot, Chests = new[] { new[] { (int)ChestKind.Gold + 1, 150, 450 } } },
                    new CellSet { Tag = SetTag.Tier2, Weight = 0 },
                };
            CellLayouts.ForgetTurned();
            Func<byte, CellLayouts.CellPlan> planOf = bits =>
            {
                var one = new List<ExpansionRoom> { new ExpansionRoom { X = Expansion.GridX0 + 3 * Expansion.GridCell, Y = Expansion.GridY0 + 5 * Expansion.GridCell, W = Expansion.GridCell, H = Expansion.GridCell, Sets = bits } };
                return CellLayouts.Plans(one).Values.First();
            };
            var plain = planOf(0); var combat = planOf(CellSets.RoomCombat); var loot = planOf(CellSets.RoomLoot); var both = planOf(CellSets.RoomCombat | CellSets.RoomLoot);
            Check(plain.Set == 1 && plain.LootSet == 0 && combat.Set == 2 && combat.LootSet == 0 && loot.Set == 1 && loot.LootSet == 3 && both.Set == 2 && both.LootSet == 3,
                "a piece's modifiers pick its sets (plain " + plain.Set + ", combat " + combat.Set + ", loot " + loot.Set + "+" + loot.LootSet + ", both " + both.Set + "+" + both.LootSet + ")");
            var bothLayout = CellLayouts.LayoutOf(both);
            Check(bothLayout.SetTraps.Length == 1 && bothLayout.Chests.Length == 1 && bothLayout.Spawns.Length == 0, "Combat + Loot: the Combat set's traps and enemies, the Loot set's chests");
            // A mixed set (owner Dec 4): tagged Combat + Loot, it's the whole room for a Combat + Loot piece, and never a Combat-only or Loot-only one's.
            for (int i = 0; i < CellLayouts.All.Length; i++)
                CellLayouts.All[i].Sets = CellLayouts.All[i].Sets.Concat(new[] { new CellSet { Tag = SetTag.Combat | SetTag.Loot, Spawns = new[] { SetSpawn.BasicAt(450, 150, 3), SetSpawn.BasicAt(150, 450, 3) } } }).ToArray();
            CellLayouts.ForgetTurned();
            var mixBoth = planOf(CellSets.RoomCombat | CellSets.RoomLoot); var mixCombat = planOf(CellSets.RoomCombat); var mixLoot = planOf(CellSets.RoomLoot);
            Check(mixBoth.Set == 5 && mixBoth.LootSet == 0 && mixCombat.Set == 2 && mixLoot.Set == 1 && mixLoot.LootSet == 3,
                "a Combat + Loot set is a Combat + Loot piece's whole room, never a Combat or Loot piece's (both " + mixBoth.Set + "+" + mixBoth.LootSet + ", combat " + mixCombat.Set + ", loot " + mixLoot.Set + "+" + mixLoot.LootSet + ")");
            var mixLine = CellLayoutEdits.Line(CellLayouts.All[0]);
            var mixBack = CellLayoutEdits.FromLine(mixLine.Split('\t'), 0);
            Check(mixLine.Contains("Combat+Loot/1/") && mixBack.Sets[4].Tag == (SetTag.Combat | SetTag.Loot) && CellLayoutEdits.Line(mixBack) == mixLine
                && LayoutFold.CellEntry(mixLine.Split('\t')).Contains("Tag = SetTag.Combat | SetTag.Loot"), "a mixed set's tags save as Combat+Loot, read back, and fold as SetTag.Combat | SetTag.Loot");
            Check(CellSets.ParseTag("Tier3", out var oldTag) && oldTag == SetTag.Tier3 && CellSets.TagName(SetTag.Combat | SetTag.Tier3, true) == "C+III", "an old single tag still reads; several show short (C+III)");
            for (int i = 0; i < CellLayouts.All.Length; i++)
                CellLayouts.All[i].Sets = CellLayouts.All[i].Sets.Take(4).ToArray();
            CellLayouts.ForgetTurned();
            var tierTwo = new List<ExpansionRoom> { new ExpansionRoom { X = Expansion.GridX0, Y = Expansion.GridY0 + 4 * Expansion.GridCell, W = Expansion.GridCell, H = Expansion.GridCell, Tier = 2 } };
            Check(CellLayouts.Plans(tierTwo).Values.All(p => p.Set == 0), "a set of weight 0 never rolls: a tier II room with only that keeps the base contents");

            // In a game: a Combat + Loot card's room carries its bits to the friend, both build the Combat set's trap, and the Loot set's spot holds the card's chest.
            int port = nextPort++;
            var host = HostAs(new Session { AutoStart = 2, StartWave = 6 }, port, false, "Host", Role.Tank);
            var client = JoinAs(port, false, "Friend", Role.Dps);
            var s = new[] { host, client };
            WaitForGame(host, client, dt);
            var g = host.Game; var cg = client.Game;
            Action noPicks = () => { foreach (var p in g.Players.Values) { p.PendingPicks = p.PendingLegendary = p.PendingMods = p.PendingCards = 0; p.LegendaryQueue.Clear(); p.Offer = null; } };
            Run(s, dt, 20f, () => g.State == MatchState.Fighting && g.Wave == 6, noPicks);
            foreach (var gg in new[] { g, cg })
            {
                gg.Diff.Set(DiffKnob.ArenaExpanding, 1f);
                gg.Expanded.Clear(); gg.Nodes.Clear(); gg.ExpandOpen = true;
            }
            Run(s, dt, 0.6f, () => cg.Expanded.Count == CoreBoxes, noPicks);
            int mods = PieceMods.Combat.Set(PieceMods.Loot.Set(0, (int)ChestKind.Relic + 1), 1);
            g.Players[g.MyId].Hand[0] = (int)Expansion.MakePieceCardMods(PieceShape.Mono, mods);
            var opt = Expansion.PlacementsFor(g.Expanded, PieceShape.Mono).First();
            int nodes = g.Nodes.Count;
            g.PlayPieceCard(0, opt.Orient, opt.X, opt.Y);
            Run(s, dt, 1f, () => cg.Expanded.Count == CoreBoxes + 1, noPicks);
            var built = g.Expanded[CoreBoxes];
            Check(built.Sets == (CellSets.RoomCombat | CellSets.RoomLoot) && cg.Expanded.Count == CoreBoxes + 1 && cg.Expanded[CoreBoxes].Sets == built.Sets, "the piece's room carries its Combat and Loot bits, on the friend's screen too");
            int slowHost = RoomTraps.For(g.Expanded).Count(t => t.Kind == TrapKind.Slow), slowFriend = RoomTraps.For(cg.Expanded).Count(t => t.Kind == TrapKind.Slow);
            Check(slowHost == 1 && slowFriend == 1, "both games build the Combat set's slow field (" + slowHost + ", " + slowFriend + ")");
            var mid = new V2(built.X + Expansion.GridCell / 2, built.Y + Expansion.GridCell / 2);
            var relic = g.Nodes.Skip(nodes).Where(nd => nd.Kind == NodeKind.Chest && nd.Rule == (int)ChestKind.Relic + 1).ToList();
            Check(relic.Count == 1 && new V2(relic[0].X, relic[0].Y).DistanceTo(mid) > 50f, "the Loot card's Relic chest stands at the Loot set's spot, not the cell's middle (" + relic.Count + ")");
        }
        finally
        {
            for (int i = 0; i < saved.Length; i++)
                CellLayouts.All[i] = saved[i];
            CellLayouts.ForgetTurned();
        }
    }

    /// Report (run.sh 1 1 cellsets-report): what a cell holds for each room job (Docs/CellContentSets.md step 4), averaged over one-cell rooms
    /// across the lattice: how often a hand-made set is taken, and per cell the set enemies, set traps and set chests. Mystery tiers without a
    /// set keep the base contents.
    static void CellSetsReport()
    {
        var jobs = new (string name, byte tier, byte sets)[]
        {
            ("plain piece", 0, 0), ("Combat piece", 0, CellSets.RoomCombat), ("Loot piece", 0, CellSets.RoomLoot), ("Combat + Loot", 0, CellSets.RoomCombat | CellSets.RoomLoot),
            ("mystery tier I", 1, 0), ("mystery tier II", 2, 0), ("mystery tier III", 3, 0),
        };
        Console.WriteLine("  job                cells  with set    enemies  settraps  chests");
        foreach (var j in jobs)
        {
            int n = 0, withSet = 0;
            double en = 0, st = 0, ch = 0;
            for (int cx = -10; cx < 10; cx++)
                for (int cy = -10; cy < 10; cy++)
                {
                    var one = new List<ExpansionRoom> { new ExpansionRoom { X = Expansion.GridX0 + cx * Expansion.GridCell, Y = Expansion.GridY0 + cy * Expansion.GridCell, W = Expansion.GridCell, H = Expansion.GridCell, Tier = j.tier, Sets = j.sets } };
                    foreach (var plan in CellLayouts.Plans(one).Values)
                    {
                        n++;
                        if (plan.Set > 0 || plan.LootSet > 0) withSet++;
                        var l = CellLayouts.LayoutOf(plan);
                        en += l.Spawns.Sum(x => x.Count); st += l.SetTraps.Length;
                        ch += l.Chests.Length;
                    }
                }
            Console.WriteLine(string.Format("  {0,-17} {1,6} {2,8:0}%   {3,8:0.0} {4,9:0.0} {5,7:0.0}", j.name, n, 100.0 * withSet / Math.Max(1, n), en / n, st / n, ch / n));
        }
        int tagged = CellLayouts.All.Count(x => x.Sets.Length > 0);
        Console.WriteLine("  " + tagged + " of " + CellLayouts.All.Length + " layouts have sets: " + string.Join(", ", CellLayouts.All.Where(x => x.Sets.Length > 0).Select(x => x.Name + " (" + string.Join("/", x.Sets.Select(t => CellSets.TagName(t.Tag))) + ")")));
    }
}
