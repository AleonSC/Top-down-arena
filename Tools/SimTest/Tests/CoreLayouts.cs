using System.IO;
using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// Core layouts (Core/CoreLayouts.cs): ten hand-made floor plans for a Grid run's core, one a run, a new one each Campaign map.
static partial class Program
{
    static void CoreLayoutsTest(float dt)
    {
        const int W = CoreLayouts.W, H = CoreLayouts.H;
        var doors = new List<int[]>();  // each door spot's lane: x0, y0, x1, y1 in the core's frame
        foreach (int x in new[] { W / 4, W * 3 / 4 })
        {
            doors.Add(new[] { x - CoreLayouts.LaneHalf, 0, x + CoreLayouts.LaneHalf, CoreLayouts.LaneDeep });
            doors.Add(new[] { x - CoreLayouts.LaneHalf, H - CoreLayouts.LaneDeep, x + CoreLayouts.LaneHalf, H });
        }
        doors.Add(new[] { 0, H / 2 - CoreLayouts.LaneHalf, CoreLayouts.LaneDeep, H / 2 + CoreLayouts.LaneHalf });
        doors.Add(new[] { W - CoreLayouts.LaneDeep, H / 2 - CoreLayouts.LaneHalf, W, H / 2 + CoreLayouts.LaneHalf });
        Func<int[], int[]> boxOf = CoreLayouts.BoxOf;
        ShippedCoreTest(boxOf);
        if (shippedCore.Length > 0) ShippedCorePlayTest(dt);

        // Every layout: inside the core, off the door lanes and the gate's floor, and every open spot reachable from the middle.
        int bad = 0;
        var names = new HashSet<string>();
        foreach (var l in CoreLayouts.All)
        {
            names.Add(l.Name);
            var pieces = CoreLayouts.Expanded(l.Id);
            foreach (var p in pieces)
            {
                var b = boxOf(p);
                string why = null;
                if (b[0] < 0 || b[1] < 0 || b[2] > W || b[3] > H) why = "leaves the core";
                else if (!CoreLayouts.Blocks(p)) { }  // (a sleeper, loot, chest or trap may stand in a lane)
                else if (doors.Any(d => b[0] < d[2] && b[2] > d[0] && b[1] < d[3] && b[3] > d[1])) why = "is in a door lane";
                else
                {
                    float nx = Math.Max(b[0], Math.Min(W / 2, b[2])), ny = Math.Max(b[1], Math.Min(H / 2, b[3]));
                    if (Math.Sqrt((nx - W / 2) * (nx - W / 2) + (ny - H / 2) * (ny - H / 2)) < CoreLayouts.GateClear) why = "is on the gate's floor";
                }
                if (why != null) { bad++; Console.WriteLine("  " + l.Name + ": a piece at " + p[1] + "," + p[2] + " " + why); }
            }
            var solid = pieces.Where(p => p[0] < 2).ToList();  // two walls or pillars either touch or leave room to walk between (a narrow slot snags bots and enemies)
            for (int i = 0; i < solid.Count; i++)
                for (int j = i + 1; j < solid.Count; j++)
                {
                    float gap = Gap(solid[i], solid[j], boxOf);
                    if (gap > 0.5f && gap < 50f) { bad++; Console.WriteLine("  " + l.Name + ": a " + (int)gap + " px slot between pieces at " + solid[i][1] + "," + solid[i][2] + " and " + solid[j][1] + "," + solid[j][2]); }
                }
            int open, reached;
            Flood(pieces.Where(CoreLayouts.Blocks).ToList(), boxOf, out open, out reached);
            if (reached < open) { bad++; Console.WriteLine("  " + l.Name + ": " + (open - reached) + " of " + open + " open spots are walled off"); }
            if (pieces.Count < 40) { bad++; Console.WriteLine("  " + l.Name + ": only " + pieces.Count + " pieces"); }
        }
        Check(CoreLayouts.All.Length == 10 && names.Count == 10 && CoreLayouts.All.Select((l, i) => (int)l.Id == i).All(x => x) && bad == 0,
            "ten core layouts of 40+ pieces each: inside the core, the 6 door lanes and the gate's floor clear, no slot too narrow to walk, no walled-off pocket (" + bad + " bad)");

        // On the core's own grid (CoreLayouts.Sq squares, the cells' size in the world): wall edges on grid lines, crates one to a square on its middle.
        {
            const int T = CoreLayouts.Sq;
            int off = 0, twice = 0;
            foreach (var l in CoreLayouts.All)
            {
                var seen = new HashSet<string>();
                foreach (var p in CoreLayouts.Expanded(l.Id).Where(q => q[0] <= CoreLayouts.Heavy))  // (the other things: anywhere on the frame)
                {
                    bool on = p[0] == 0 ? p[1] % T == 0 && p[2] % T == 0 && p[3] % T == 0 && p[4] % T == 0
                        : p[0] == 1 ? (p[3] * 2) % T == 0 && ((p[3] * 2 / T) % 2 == 1 ? (p[1] - T / 2) % T == 0 && (p[2] - T / 2) % T == 0 : p[1] % T == 0 && p[2] % T == 0)
                        : (p[1] - T / 2) % T == 0 && (p[2] - T / 2) % T == 0;
                    if (!on) { off++; Console.WriteLine("  " + l.Name + ": off the grid at " + p[1] + "," + p[2]); }
                    if (p[0] >= 2 && !seen.Add(p[1] + "," + p[2])) twice++;
                }
            }
            Check(Expansion.GridX0 % RoomTraps.Tile == 0 && Expansion.GridY0 % RoomTraps.Tile == 0 && off == 0 && twice == 0,
                "every core plan is on the floor grid: wall edges on its lines, crates on square middles, one a square (" + off + " off, " + twice + " doubled)");
        }

        // Whole rooms (owner Dec 2): an edit file from before then (a quarter, or a half for Shattered Plaza and Trenches) loads unfolded.
        {
            var mirrored = CoreLayouts.Unfold("Colonnade", new[] { new[] { 0, 100, 100, 100, 200 } }).Select(p => string.Join(",", p)).OrderBy(x => x).ToArray();
            var turned = CoreLayouts.Unfold("Trenches", new[] { new[] { 2, 150, 250 } }).Select(p => string.Join(",", p)).OrderBy(x => x).ToArray();
            int ti = Array.FindIndex(CoreLayouts.All, l => l.Name == "Trenches");
            var keep = CoreLayoutEdits.CopyOf(CoreLayouts.All[ti].Pieces);
            CoreLayoutEdits.Parse("Trenches\t2,150,250");
            int oldFile = CoreLayouts.All[ti].Pieces.Length;
            CoreLayoutEdits.Parse(CoreLayoutEdits.Whole + "\nTrenches\t2,150,250");
            int newFile = CoreLayouts.All[ti].Pieces.Length;
            // (a file drawn for the 2 x 2 core: nothing loads from it, and a copy is kept beside it before a SAVE writes over it)
            string dir2 = Path.Combine(Path.GetTempPath(), "core2x2-" + System.Diagnostics.Process.GetCurrentProcess().Id), file2 = Path.Combine(dir2, CoreLayoutEdits.FileName);
            string text2 = CoreLayoutEdits.Whole + "\n" + CoreLayoutEdits.Square + "\nTrenches\t2,150,250;2,250,250\nMine\t2,150,1850\n";
            Directory.CreateDirectory(dir2);
            File.WriteAllText(file2, text2);
            int plans0 = CoreLayouts.All.Length;
            bool squareKept = CoreLayoutEdits.Load(file2) == 0 && CoreLayouts.All[ti].Pieces.Length == 1 && CoreLayouts.All.Length == plans0;
            CoreLayoutEdits.Save(file2);
            squareKept &= File.ReadAllText(Path.Combine(dir2, CoreLayoutEdits.SquareName)) == text2 && !File.ReadAllText(file2).Contains(CoreLayoutEdits.Square);
            string code2 = "new CoreLayout { Name = \"Trenches\",\n    Pieces = new[] { P(2, 1, 1) } },\n";
            squareKept &= LayoutFold.Cores(code2, text2, out string rest0, new List<string>()) == code2 && rest0.Contains("Trenches") && rest0.Contains("Mine");
            Directory.Delete(dir2, true);
            CoreLayoutEdits.Set(ti, keep);
            Check(string.Join(" ", mirrored) == "0,100,100,100,200 0,100,900,100,200 0,2200,100,100,200 0,2200,900,100,200"
                  && string.Join(" ", turned) == "2,150,250 2,2250,950" && oldFile == 2 && newFile == 1 && squareKept,
                "core plans are whole rooms: an old quarter edit unfolds four ways, an old turned half two, a new file loads as drawn, one from the 2 x 2 core is left out and a copy kept (" + squareKept + ")");
        }

        // The world: a layout's walls and pillars stand in the core in place of its rooms' random cover, the same on every build.
        var core = Expansion.GridCore();
        var plain = Expansion.Build(core, Expansion.GridCoreCuts());
        var w1 = Expansion.Build(core, Expansion.GridCoreCuts(), null, null, CoreLayouts.IdOf("Reactor"));
        var w2 = Expansion.Build(core, Expansion.GridCoreCuts(), null, null, CoreLayouts.IdOf("Reactor"));
        int solids = CoreLayouts.Expanded(CoreLayouts.IdOf("Reactor")).Count(p => p[0] < 2);
        Check(w1.Core == CoreLayouts.IdOf("Reactor") && plain.Core == CoreLayoutId.None && w1.Cover.Length == solids && w2.Cover.Length == solids
              && w1.Cover.Where((c, i) => c.Pos.DistanceTo(w2.Cover[i].Pos) > 0.01f).Count() == 0,
            "the core's cover is its layout's " + solids + " walls and pillars, none of the random cover (" + plain.Cover.Length + " without)");
        var lay = w1.With(HubCross);
        Check(lay.Crates.Length == CoreLayouts.Crates(CoreLayouts.IdOf("Reactor")).Length && lay.Crates.Length > 0 && lay.Solids.Length == w1.Cover.Length + w1.Walls().Count()
              && lay.Name.StartsWith("Reactor"), "in the hub the core's plan takes the place of the boss cycle's: its crates, none of the plan's walls (" + lay.Crates.Length + " crates)");
        var notGrid = Expansion.Build(new List<ExpansionRoom>(), null, null, null, CoreLayouts.IdOf("Reactor"));
        Check(notGrid.Core == CoreLayoutId.None && notGrid.Cover.Length == 0, "no core, no core layout");

        // The Grid Core editor's other things (owner Dec 3): pits in the world, set traps in the world's units, spots and chests where put;
        // they keep the plan's crates and walls as they were, and only pits count against the door lanes.
        {
            int ci = (int)CoreLayouts.IdOf("Reactor");
            var keep = CoreLayoutEdits.CopyOf(CoreLayouts.All[ci].Pieces);
            int crates0 = CoreLayouts.Crates(CoreLayouts.IdOf("Reactor")).Length;
            var extra = new List<int[]>(keep)
            {
                new[] { CoreLayouts.Pit, 400, 400, 200, 100 }, new[] { CoreLayouts.RoundPit, 2050, 300, 50 },
                new[] { CoreLayouts.Chest, 450, 950, (int)ChestKind.Upgrade + 1 },
                new[] { CoreLayouts.Trap, (int)TrapKind.Spike, 600, 300, 200, 100, 1 }, new[] { CoreLayouts.Trap, (int)TrapKind.Turret, 650, 150, 0, 0, 0 },
                new[] { CoreLayouts.Trap, (int)TrapKind.Laser, 1500, 300, 1500, 900, 0, CellLayout.LaserSweep, 200 },
            };
            CoreLayoutEdits.Set(ci, extra.ToArray());
            var wx = Expansion.Build(core, Expansion.GridCoreCuts(), null, null, CoreLayouts.IdOf("Reactor"));
            var traps = CoreLayouts.Traps(CoreLayouts.IdOf("Reactor"));
            var spike = traps.FirstOrDefault(t => t.Kind == TrapKind.Spike);
            var laser = traps.FirstOrDefault(t => t.Kind == TrapKind.Laser);
            V2 plate = CoreLayouts.ToWorld(700, 350);
            bool trapsOk = traps.Count == 3 && spike.Pos.DistanceTo(plate) < 0.5f && Math.Abs(spike.HalfX - 100 * CoreLayouts.FrameToWorld) < 0.5f && spike.Phase == 1
                           && laser.Motion == CellLayout.LaserSweep && Math.Abs(laser.Amount - 200 * CoreLayouts.FrameToWorld) < 1f && laser.To.DistanceTo(CoreLayouts.ToWorld(1500, 900)) < 0.5f;
            bool spotsOk = CoreLayouts.Chests(CoreLayouts.IdOf("Reactor")).Single().Value == (int)ChestKind.Upgrade + 1;
            bool same = CoreLayouts.Crates(CoreLayouts.IdOf("Reactor")).Length == crates0 && wx.Cover.Length == solids && wx.Pits.Length == 2;
            var inLane = new List<int[]>(extra) { new[] { CoreLayouts.Pit, 500, 0, 200, 100 }, new[] { CoreLayouts.Chest, 600, 50, 1 } };
            var lanes = CoreLayoutEdits.Problems(CoreLayouts.All[ci], inLane.ToArray());
            Func<int[][], int> inLanes = ps => CoreLayoutEdits.Problems(CoreLayouts.All[ci], ps).Where(x => x.Contains("in a door lane")).Sum(x => int.Parse(x.Split(' ')[0]));  // (the lifted plan may stand in the square core's side lanes already)
            bool problemsOk = inLanes(extra.ToArray()) == inLanes(keep) && lanes.Count == 1 && inLanes(inLane.ToArray()) == inLanes(keep) + 1;
            string text = CoreLayoutEdits.Line("Reactor", extra.ToArray());
            CoreLayoutEdits.Parse(CoreLayoutEdits.Whole + "\n" + text);
            bool roundTrip = CoreLayoutEdits.Line("Reactor", CoreLayouts.All[ci].Pieces) == text;
            // (an old line's sleeper and loot spots, retired Dec 4, are dropped as it loads)
            CoreLayoutEdits.Parse(CoreLayoutEdits.Whole + "\n" + CoreLayoutEdits.Line("Reactor", extra.Concat(new[] { new[] { CoreLayouts.RetiredSleeper, 450, 250 }, new[] { CoreLayouts.RetiredLoot, 1950, 950 } }).ToArray()));
            roundTrip &= CoreLayoutEdits.Line("Reactor", CoreLayouts.All[ci].Pieces) == text;
            CoreLayoutEdits.Set(ci, keep);
            Check(trapsOk && spotsOk && same && problemsOk && roundTrip,
                "a core plan's set traps, pits and chests reach the world as placed; crates and walls unchanged; only pits count against a door lane; the file keeps them, an old line's sleeper and loot spots dropped ("
                + traps.Count + " traps, " + wx.Pits.Length + " pits)");
        }

        // Picking: the Campaign's ten maps see all ten, never the same twice running.
        {
            var rng = new Random(5);
            int used = 0;
            var last = CoreLayoutId.None;
            var seen = new List<CoreLayoutId>();
            bool repeat = false;
            for (int i = 0; i < 30; i++)
            {
                var id = CoreLayouts.Pick(rng, ref used, last);
                repeat |= id == last;
                seen.Add(id);
                last = id;
            }
            Check(seen.Take(10).Distinct().Count() == 10 && seen.Skip(10).Take(10).Distinct().Count() == 10 && !repeat, "ten picks are all ten layouts, then all ten again, never one twice running");
        }

        // Saves keep the layout and the ones used; an older save has none (a fresh pick on Continue).
        var made = new RunSave { Id = "c1", Wave = 12, LongRun = true, HasExpansion = true, ExpandSeed = 77, FloatCycle = 2, MapNumber = 3, CoreLayout = CoreLayouts.IdOf("Trenches"), CoreLayoutsUsed = 0x105 };
        made.Seats.Add(new SeatSave { Name = "A", Vectors = 30 });
        var back = RunSave.Parse(made.ToText(), "c1");
        var old = RunSave.Parse(made.ToText().Replace("expand 77 2 3 0 8 261", "expand 77 2 3 0"), "c0");
        Check(back != null && back.CoreLayout == CoreLayouts.IdOf("Trenches") && back.CoreLayoutsUsed == 0x105 && old != null && old.CoreLayout == CoreLayoutId.None,
            "a save keeps the core layout and the ones used; an older save has none");

        // Your own plans (owner Dec 4): NEW adds one at the end with a free name, a new one renames and deletes, its line saves and loads
        // (a name the code doesn't have comes back as a plan of yours), and SAVE folds it into CoreLayouts.cs as a new entry.
        {
            int n0 = CoreLayouts.All.Length;
            int a1 = CoreLayoutEdits.AddNew("Core"), a2 = CoreLayoutEdits.AddNew("Core");
            bool added = a1 == n0 && a2 == n0 + 1 && CoreLayouts.All[a1].Name == "Core" && CoreLayouts.All[a2].Name == "Core 2" && CoreLayoutEdits.IsNew(a2)
                && !CoreLayoutEdits.IsNew(0) && CoreLayouts.All[a2].Id == (CoreLayoutId)a2 && CoreLayouts.Name((CoreLayoutId)a2) == "Core 2";
            bool renamed = CoreLayoutEdits.Rename(a2, "My Ring") && CoreLayouts.All[a2].Name == "My Ring" && !CoreLayoutEdits.Rename(a2, "Reactor") && !CoreLayoutEdits.Rename(0, "Other");
            CoreLayoutEdits.Set(a2, new[] { new[] { CoreLayouts.Crate, 450, 250 }, new[] { CoreLayouts.Wall, 100, 100, 200, 100 } });
            string file = CoreLayoutEdits.Serialize();
            bool saved = file.Contains("My Ring\t2,450,250;0,100,100,200,100") && file.Contains("Core\t");
            CoreLayouts.Remove(a2); CoreLayouts.Remove(a1);
            bool gone = CoreLayouts.All.Length == n0 && CoreLayouts.IdOf("My Ring") == CoreLayoutId.None;
            CoreLayoutEdits.Parse(file);
            var back2 = CoreLayouts.IdOf("My Ring");
            bool loaded = back2 != CoreLayoutId.None && CoreLayoutEdits.IsNew((int)back2) && CoreLayouts.Expanded(back2).Count == 2;
            string code = File.ReadAllText(Path.Combine(RetiredDir(), "..", LayoutFold.CoreCode));
            var foldedNames = new List<string>();
            string folded = LayoutFold.Cores(code, CoreLayoutEdits.Whole + "\nMy Ring\t2,450,250;0,100,100,200,100", out string rest2, foldedNames);
            string again = LayoutFold.Cores(folded, CoreLayoutEdits.Whole + "\nMy Ring\t2,450,250", out string rest3, new List<string>());
            bool foldOk = rest2 == "" && foldedNames.Contains("My Ring") && folded.Contains("new CoreLayout { Name = \"My Ring\", Blurb = \"\",") && folded.Contains("P(2, 450, 250), P(0, 100, 100, 200, 100)")
                && rest3 == "" && again.Contains("P(2, 450, 250) }") && !again.Contains("P(0, 100, 100, 200, 100)")
                && System.Text.RegularExpressions.Regex.Matches(again, "Name = \"My Ring\"").Count == 1;
            while (CoreLayouts.All.Length > n0) CoreLayouts.Remove(CoreLayouts.All.Length - 1);
            Check(added && renamed && saved && gone && loaded && foldOk, "a plan of yours: NEW (free names), rename, save, load and fold into the code as a new entry (" + added + " " + renamed + " " + saved + " " + gone + " " + loaded + " " + foldOk + ")");
            var rng0 = new Random(1); int used0 = 0;
            BareSlate(() => Check(CoreLayouts.Pick(rng0, ref used0, CoreLayoutId.None) == CoreLayoutId.None
                && Expansion.Build(Expansion.GridCore(), Expansion.GridCoreCuts(), null, null, CoreLayoutId.None).Cover.Length == 0,
                "with no plans a run's core has none (None) and is bare floor"));
            var bunker = Layouts.Get(HubBunker);  // (a retired hub plan with walls, loaded before BareSlate takes them out)
            var bareCore = Expansion.Build(Expansion.GridCore(), Expansion.GridCoreCuts(), null, null, CoreLayoutId.None);
            var bunkerLay = bareCore.With(HubBunker);
            BareSlate(() =>
            {
                var bare = bareCore;
                var hubPlan = bunker;
                var bareLay = bunkerLay;
                Check(bare.GridCore && bareLay.Solids.Length == bare.Cover.Length + bare.Walls().Count() && bareLay.Crates.Length == 0 && !bareLay.HasHold
                    && hubPlan.Solids.Any(x => !x.Edge) && !Expansion.Build(new List<ExpansionRoom>()).GridCore,
                    "a bare core (no plans) keeps the boss cycle's hub plan out of the Grid run: no plan walls or crates");
            });
        }

        // A game: the host picks one at the start and the client gets it; a new pick reaches the client too.
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2 }, port, false, "Host", Role.Tank);
        var client = JoinAs(port, false, "Friend", Role.Dps);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game; var cg = client.Game;
        typeof(Game).GetMethod("BroadcastExpansion", flags).Invoke(g, null);
        Run(s, dt, 1f, () => cg.CoreLayout == g.CoreLayout);
        Check(g.CoreLayout != CoreLayoutId.None && cg.CoreLayout == g.CoreLayout, "a run starts with a core layout (" + CoreLayouts.Name(g.CoreLayout) + "), the same on the client");
        var first = g.CoreLayout;
        typeof(Game).GetMethod("PickCoreLayout", flags).Invoke(g, null);
        typeof(Game).GetMethod("BroadcastExpansion", flags).Invoke(g, null);
        Run(s, dt, 1f, () => cg.CoreLayout == g.CoreLayout);
        g.Expanded.Clear(); g.Expanded.AddRange(Expansion.GridCore()); g.Openings.Clear(); g.Openings.AddRange(Expansion.GridCoreCuts());
        typeof(Game).GetField("expWorld", flags).SetValue(g, null);
        Check(g.CoreLayout != first && cg.CoreLayout == g.CoreLayout && g.ExpansionWorld.Core == g.CoreLayout,
            "a new pick (" + CoreLayouts.Name(g.CoreLayout) + ") is never the last one, reaches the client and builds into the core");

        // As the plan's crates go down the host puts its chests (once a map) and its enemy pieces, asleep (owner Dec 4: the Core Editor's ENEMY,
        // an ASLEEP one with its radius in the world).
        {
            var role = CoreLayouts.EnemyPiece(SetSpawn.RoleAt(FactionRole.Guard, 500, 300, 2));
            var asleepP = CoreLayouts.EnemyPiece(new SetSpawn(EnemyType.TaserGuard, 1900, 900, 3).WithWake(400));
            bool pieceBack = CoreLayouts.EnemyOf(role, out var rs) && rs.Basic && rs.Role == FactionRole.Guard && rs.Count == 2 && rs.Wake == 0
                && CoreLayouts.EnemyOf(asleepP, out var ts) && !ts.Basic && ts.Type == EnemyType.TaserGuard && ts.Count == 3 && ts.Wake == 400 && ts.X == 1900
                && asleepP[3] >= CoreLayouts.EnemyCode0 && !CoreLayouts.EnemyOf(new[] { CoreLayouts.Enemy, 1, 1, CoreLayouts.EnemyCode0 + 7, 1, 0 }, out _);
            var line = CoreLayoutEdits.Line("Test", new[] { role, asleepP });
            Check(pieceBack && line.Contains(string.Join(",", asleepP)), "a core enemy piece keeps its kind (a faction role, or an enemy by a stable name code), count and ASLEEP radius, and saves");

            int pi = (int)g.CoreLayout;
            var keepP = CoreLayoutEdits.CopyOf(CoreLayouts.All[pi].Pieces);
            CoreLayoutEdits.Set(pi, new List<int[]>(keepP) { new[] { CoreLayouts.Chest, 450, 950, (int)ChestKind.Upgrade + 1 }, role, asleepP }.ToArray());
            g.Diff.Set(DiffKnob.ArenaExpanding, 1f);  // (a Grid run: ExpandingOn)
            var extras = typeof(Game).GetMethod("PlaceCoreExtras", flags);
            var before = new HashSet<int>(g.Enemies.Keys);
            int chests0 = g.Nodes.Count(n => n.Kind == NodeKind.Chest);
            int wave0 = g.Wave;
            g.Wave = 4;  // (Guards met by then: a faction spot's Guard is a Rioter until they have come, SetSpawnPick)
            extras.Invoke(g, new object[] { g.CoreLayout });
            var guardType = g.FactionRoleType(FactionRole.Guard);
            g.Wave = wave0;
            var mine = g.Enemies.Values.Where(e => !before.Contains(e.Id)).ToList();
            extras.Invoke(g, new object[] { g.CoreLayout });
            int chests = g.Nodes.Count(n => n.Kind == NodeKind.Chest) - chests0;
            CoreLayoutEdits.Set(pi, keepP);
            var sleepers = mine.Where(e => e.WakeReach > 0f).ToList();
            float want = 400f * CoreLayouts.FrameToWorld;
            Check(chests == 1 && mine.Count == 5 && mine.All(e => e.Dormant) && sleepers.Count == 3 && sleepers.All(e => e.Type == EnemyType.TaserGuard && Math.Abs(e.WakeReach - want) < 1f)
                && mine.Count(e => e.WakeReach <= 0f && e.Type == guardType) == 2,
                "the core plan's chest stands once a map as its crates go down; its enemy pieces sleep there, the ASLEEP one with its radius ("
                + chests + " chest, " + mine.Count + " enemies, " + sleepers.Count + " asleep, reach " + (sleepers.Count > 0 ? sleepers[0].WakeReach : 0f) + " / " + want + ")");
        }
    }

    /// The core and the plans the game ships (none since Dec 30, the core is bare; yours join as you save them): 2 x 1 cells with 6 door spots; each
    /// plan inside it, no slot too narrow to walk, no walled-off pocket (crates may stand before a door on purpose, as in the owner's own plans).
    static void ShippedCoreTest(Func<int[], int[]> boxOf)
    {
        var lanes = CoreLayoutEdits.DoorLanes();
        Check(CoreLayouts.WorldW == 1800 && CoreLayouts.WorldH == 900 && lanes.Count == 6 && CoreLayouts.ToWorld(CoreLayouts.W / 2, CoreLayouts.H / 2).CloserThan(Game.ArenaMid, 1f)
              && Expansion.GridCore().All(Expansion.IsGridCore) && CoreLayouts.InnerMin.CloserThan(Expansion.CoreMin, 30f) && CoreLayouts.InnerMax.CloserThan(Expansion.CoreMax, 30f),
            "the core is 2 x 1 cells round the arena's middle, with 6 door spots (" + lanes.Count + ")");
        var plans = new List<CoreLayout>(shippedCore);
        var bad = new List<string>();
        foreach (var l in plans)
        {
            var solid = l.Pieces.Where(p => p[0] < 2).ToList();
            for (int i = 0; i < solid.Count; i++)
                for (int j = i + 1; j < solid.Count; j++)
                {
                    float gap = Gap(solid[i], solid[j], boxOf);
                    if (gap > 0.5f && gap < 50f) bad.Add(l.Name + ": a slot of " + (int)gap + " at " + solid[i][1] + "," + solid[i][2]);
                }
            Flood(l.Pieces.Where(CoreLayouts.Blocks).ToList(), boxOf, out int open, out int reached);
            if (reached < open) bad.Add(l.Name + ": " + (open - reached) + " of " + open + " open spots are walled off");
            var all = CoreLayouts.All;
            CoreLayouts.All = new[] { l };
            foreach (var p in CoreLayoutEdits.Problems(l, l.Pieces))
                if (p.Contains("leave the core"))
                    bad.Add(l.Name + ": " + p);
            CoreLayouts.All = all;
        }
        Check(plans.Select(l => l.Name).Distinct().Count() == plans.Count && bad.Count == 0, plans.Count + " shipped core plans: inside the core, no narrow slot, no walled-off pocket (" + string.Join("; ", bad) + ")");
    }

    /// Every shipped plan played: a pack let in all round the core walks to you in its middle, and nobody ends up in a wall or a pit.
    static void ShippedCorePlayTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawnEnemyAt = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var spawnQueue = typeof(Game).GetField("spawnQueue", flags);
        var squadQueue = typeof(Game).GetField("squadQueue", flags);
        var host = HostAs(new Session { AutoStart = 1 }, nextPort++, false, "Host", Role.Tank, 0, 0);
        var g = host.Game;
        host.StartMatch();
        for (int f = 0; f < 60 * 8 && g.State != MatchState.Fighting; f++) Step(host, dt);
        g.Bot = false;
        g.Diff.Set(DiffKnob.ArenaExpanding, 1f); g.Expanded.Clear(); g.Nodes.Clear(); g.ExpandOpen = true;
        for (int f = 0; f < 60 * 3; f++) Step(host, dt);  // (the core goes up)
        g.DevSetGod(g.MyId, true);
        var keep = CoreLayouts.All;
        var bad = new List<string>();
        int came = 0, sent = 0;
        try
        {
            CoreLayouts.All = shippedCore;
            foreach (var l in CoreLayouts.All)
            {
                string why = g.DevTestCore(l.Id);
                if (why != "") { bad.Add(l.Name + ": " + why); continue; }
                foreach (var e in g.Enemies.Values) e.Hp = 0f;
                Step(host, dt);
                var d = g.ActiveLayout;
                V2 at = Game.ArenaMid, lo = CoreLayouts.InnerMin, hi = CoreLayouts.InnerMax;
                Func<V2, float, bool> free = (q, pad) => d.Solids.All(x => !Layouts.Inside(x, q, pad)) && g.ActivePits.All(x => !Layouts.Inside(x, q, pad)) && g.Props.Values.All(p => !Game.PropCovers(p, q, pad));
                if (g.CurrentWorld.Core != l.Id || l.Pieces.Any(p => p[0] == CoreLayouts.Pit || p[0] == CoreLayouts.RoundPit) != g.ActivePits.Length > 0) bad.Add(l.Name + ": not the plan on the floor");
                if (!free(at, 30f)) bad.Add(l.Name + ": the middle isn't clear");
                var pack = new List<Enemy>();
                for (int side = 0; side < 4; side++)
                    for (int k = 1, n = 0; k < 24 && n < 5; k += 2)  // (five a side, spread along the wall)
                    {
                        float a = k / 24f;
                        var from = side < 2 ? new V2(lo.X + (hi.X - lo.X) * a, side == 0 ? lo.Y + 45f : hi.Y - 45f) : new V2(side == 2 ? lo.X + 45f : hi.X - 45f, lo.Y + (hi.Y - lo.Y) * a);
                        if (!free(from, 24f)) continue;
                        var w = (Enemy)spawnEnemyAt.Invoke(g, new object[] { EnemyType.Rioter, from, 0f, 0, false });
                        w.SpawnT = 0f; w.Hp = w.MaxHp = 99999f;
                        pack.Add(w); n++;
                    }
                var near = new HashSet<Enemy>();
                for (int f = 0; f < 60 * 25 && near.Count < pack.Count; f++)
                {
                    g.Me.Pos = at;
                    ((System.Collections.IList)spawnQueue.GetValue(g)).Clear(); ((System.Collections.IList)squadQueue.GetValue(g)).Clear();
                    Step(host, dt);
                    foreach (var e in pack)
                        if (e.Pos.CloserThan(at, 200f)) near.Add(e);
                }
                foreach (var e in pack)
                    if (!g.Enemies.ContainsKey(e.Id) || d.Solids.Any(x => Layouts.Inside(x, e.Pos, -4f)) || g.ActivePits.Any(x => Layouts.Inside(x, e.Pos, -4f)))
                        bad.Add(l.Name + ": one ended up in a wall or a pit at " + (int)e.Pos.X + "," + (int)e.Pos.Y);
                came += near.Count; sent += pack.Count;
                if (pack.Count < 12 || near.Count < pack.Count)
                    bad.Add(l.Name + ": " + near.Count + " of " + pack.Count + " got to the middle (left: " + string.Join(" ", pack.Where(e => !near.Contains(e)).Select(e => (int)e.Pos.X + "," + (int)e.Pos.Y)) + ")");
            }
        }
        finally { CoreLayouts.All = keep; }
        host.Leave("");
        Check(bad.Count == 0, "every shipped core plan plays: a pack from all four walls reaches the middle, none in a wall or a pit (" + came + " of " + sent + "; " + string.Join("; ", bad.Take(8)) + ")");
    }

    static float Gap(int[] a, int[] b, Func<int[], int[]> boxOf)
    {
        if (a[0] == 1 && b[0] == 1)
            return (float)Math.Sqrt((a[1] - b[1]) * (a[1] - b[1]) + (a[2] - b[2]) * (a[2] - b[2])) - a[3] - b[3];
        if (b[0] == 1) { var t = a; a = b; b = t; }
        var B = boxOf(b);
        if (a[0] == 1)
        {
            float nx = Math.Max(B[0], Math.Min(a[1], B[2])), ny = Math.Max(B[1], Math.Min(a[2], B[3]));
            return (float)Math.Sqrt((nx - a[1]) * (nx - a[1]) + (ny - a[2]) * (ny - a[2])) - a[3];
        }
        var A = boxOf(a);
        float dx = Math.Max(0, Math.Max(A[0] - B[2], B[0] - A[2])), dy = Math.Max(0, Math.Max(A[1] - B[3], B[1] - A[3]));
        return dx == 0 && dy == 0 ? -1f : (float)Math.Sqrt(dx * dx + dy * dy);
    }


    /// Flood the core's floor on a 25 unit grid for a body 18 px round, from the middle; counts the open spots and those reached.
    static void Flood(List<int[]> pieces, Func<int[], int[]> boxOf, out int open, out int reached)
    {
        const int step = 25, body = 25, cw = CoreLayouts.W / step, ch = CoreLayouts.H / step;  // (an 18 px body in the frame's units)
        var free = new bool[cw, ch];
        open = 0;
        for (int i = 0; i < cw; i++)
            for (int j = 0; j < ch; j++)
            {
                float x = i * step + step / 2f, y = j * step + step / 2f;
                bool ok = x > body && y > body && x < CoreLayouts.W - body && y < CoreLayouts.H - body;
                foreach (var p in pieces)
                {
                    if (!ok) break;
                    if (p[0] == 1) ok = Math.Sqrt((x - p[1]) * (x - p[1]) + (y - p[2]) * (y - p[2])) > p[3] + body;
                    else { var b = boxOf(p); float dx = Math.Max(0f, Math.Max(b[0] - x, x - b[2])), dy = Math.Max(0f, Math.Max(b[1] - y, y - b[3])); ok = dx * dx + dy * dy > body * body; }  // (a round body: it slips past two corners set 50 apart both ways)
                }
                free[i, j] = ok;
                if (ok) open++;
            }
        var seen = new bool[cw, ch];
        var q = new Queue<int>();
        q.Enqueue(cw / 2 * ch + ch / 2); seen[cw / 2, ch / 2] = true;
        reached = 0;
        while (q.Count > 0)
        {
            int k = q.Dequeue(), ci = k / ch, cj = k % ch;
            reached++;
            foreach (var d in new[] { new[] { 1, 0 }, new[] { -1, 0 }, new[] { 0, 1 }, new[] { 0, -1 }, new[] { 1, 1 }, new[] { 1, -1 }, new[] { -1, 1 }, new[] { -1, -1 } })  // (a slanted step is 35 units, too short to jump a wall two bodies wide)
            {
                int ni = ci + d[0], nj = cj + d[1];
                if (ni < 0 || nj < 0 || ni >= cw || nj >= ch || seen[ni, nj] || !free[ni, nj]) continue;
                seen[ni, nj] = true;
                q.Enqueue(ni * ch + nj);
            }
        }
    }
}
