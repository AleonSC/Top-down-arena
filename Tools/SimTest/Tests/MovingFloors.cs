using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// Moving floors over a void (Core/MovingFloors.cs; Docs/MovingFloors.md): platforms carry, a retracting floor drops you, the void
// is a pit no floor covers, enemies ride one that moves, but don't walk onto it where it never touches ground (one that stands still is a bridge: Bridges.cs).
static partial class Program
{
    static void MovingFloorsTest(float dt)
    {
        // The maths: a slide carries a rider by the slide; a spin turns it about the middle, keeping its distance.
        var slide = new MovingFloor(FloorKind.Platform, new ShiftWall { Mid = new V2(500f, 500f), Shape = ShiftShape.Rect, W = 120f, H = 120f, SlideDir = 1, SlideDist = 100f, Move = 1f, Pause = 0f, Ease = ShiftEase.Linear });
        V2 a0 = slide.Motion.PoseAt(0.2f).Mid, a1 = slide.Motion.PoseAt(0.5f).Mid;
        V2 rider = a0 + new V2(10f, 20f);
        Check(slide.Carry(rider, 0.2f, 0.5f).CloserThan(a1 + new V2(10f, 20f), 0.01f), "a sliding platform carries its rider by the slide");
        var spin = new MovingFloor(FloorKind.Platform, new ShiftWall { Mid = new V2(0f, 0f), Shape = ShiftShape.Octagon, W = 200f, H = 200f, SpinStep = 90f, Move = 1f, Pause = 0f, Ease = ShiftEase.Linear });
        V2 r1 = spin.Carry(new V2(50f, 0f), 0f, 1f);
        Check(Math.Abs(r1.Length - 50f) < 0.1f && r1.CloserThan(new V2(0f, 50f), 0.5f), "a spinning platform turns its rider about its middle (" + r1.X.ToString("0") + ", " + r1.Y.ToString("0") + ")");
        Check(slide.Holds(0.2f, a0) && !slide.Holds(0.2f, a0 + new V2(70f, 0f)) && !slide.Holds(0.2f, a0 + new V2(55f, 0f), 10f), "on the floor: inside its shape, padded in from the edge");

        // The cell data (step 4): saved as the line's 15th field and read back (an old line has none), written as code, turned and
        // mirrored with the cell (kind kept), carried by the Cell Editor's pick / turn / flip / paste, flagged off a pit, built into the world.
        {
            var motion = new[] { 100, 150, 100, 50, 0, 1200, 1000, (int)ShiftEase.Smooth, 0, 2, 100, 0 };
            var frow = FloorRows.Join((int)FloorKind.Retracting, motion);
            var saved = CellLayoutEdits.Original(0);
            var edit = CellLayoutEdits.Clone(saved);
            edit.Pits = new[] { new[] { 100, 100, 100, 300 } };
            edit.Floors = new[] { (int[])frow.Clone(), FloorRows.Row(125, 350, 50, 50, FloorKind.Crumbling) };
            edit.Sets = new CellSet[0];  // (no content sets: the field counted is the line's last)
            string line = CellLayoutEdits.Line(edit);
            var back = CellLayoutEdits.FromFields(line.Split('\t'), 0);
            var old = CellLayoutEdits.FromFields(CellLayoutEdits.Line(saved).Split('\t'), 0);
            string entry = LayoutFold.CellEntry(line.Split('\t'));
            Check(line.Split('\t').Length == 15 && back.Floors.Length == 2 && back.Floors[0].SequenceEqual(frow) && FloorRows.KindOf(back.Floors[1]) == FloorKind.Crumbling
                && old.Floors.Length == 0 && entry.Contains("Floors = new[] { Floor(1, 100, 150, 100, 50,"),
                "moving floors are saved as the line's 15th field, read back (an old line has none) and written as code");
            CellLayoutEdits.Set(0, edit);
            var t1 = CellLayouts.TurnedOf(new CellLayouts.CellPlan { Layout = 0, Rot = 1 });
            var tm = CellLayouts.TurnedOf(new CellLayouts.CellPlan { Layout = 0, Rot = 0, Mirror = true });
            Check(t1.Floors.Length == 2 && FloorRows.Motion(t1.Floors[0]).SequenceEqual(ShiftingWalls.Turned(motion, 1, 600)) && t1.Floors[0][0] == (int)FloorKind.Retracting
                && FloorRows.Motion(tm.Floors[0]).SequenceEqual(ShiftingWalls.Mirrored(motion, 600)), "a turned or mirrored cell carries its moving floors, kind and motion");
            bool flagged = CellLayoutEdits.ProblemsAt(edit).Exists(p => p.Text.Contains("moving floor"));
            var off = CellLayoutEdits.Clone(edit); off.Floors = new[] { FloorRows.Row(400, 400, 50, 50) };
            Check(!flagged && CellLayoutEdits.ProblemsAt(off).Exists(p => p.Text.Contains("moving floor is not over a pit")), "the Cell Editor flags a moving floor that isn't over a pit");
            var piece = CellGen.Empty(); piece.Floors = new[] { (int[])frow.Clone() };
            var turned = CellGen.Turn(piece, 1, 600, 600);
            var flipped = CellGen.Flip(piece, 600);
            var picked = CellGen.Pick(CellGen.Merge(CellGen.Empty(), piece), 0, 0, 600, 600, out var rest);
            Check(FloorRows.Motion(turned.Floors[0]).SequenceEqual(ShiftingWalls.Turned(motion, 1, 600)) && FloorRows.Motion(flipped.Floors[0]).SequenceEqual(ShiftingWalls.Mirrored(motion, 600))
                && turned.Floors[0][0] == (int)FloorKind.Retracting && picked.Floors.Length == 1 && rest.Floors.Length == 0 && CellGen.Count(piece) == 1,
                "the Cell Editor's pick, turn, flip and paste carry moving floors");
            try
            {
                var rooms = new List<ExpansionRoom>(Expansion.GridCore());
                var mono = Expansion.PlacementsFor(rooms, PieceShape.Mono).First(); rooms.Add(mono.Rooms[0]);
                CellLayouts.CellOf(mono.Rooms[0].X + 1, mono.Rooms[0].Y + 1, out int fcx, out int fcy);
                CellLayouts.ForcePlan(fcx, fcy, new CellLayouts.CellPlan { Layout = 0 });
                var w = Expansion.Build(rooms, Expansion.GridCoreCuts());
                var cell = mono.Rooms[0];
                Check(w.Floors.Length == 2 && w.Floors.All(f => f.Motion.Mid.X > cell.X && f.Motion.Mid.X < cell.X1 && f.Motion.Mid.Y > cell.Y && f.Motion.Mid.Y < cell.Y1)
                    && w.Floors.Count(f => f.Kind == FloorKind.Retracting) == 1 && w.Floors.Count(f => f.Kind == FloorKind.Crumbling) == 1,
                    "a built cell's moving floors are in the world, in the cell, with their kinds (" + w.Floors.Length + ")");
            }
            finally { CellLayoutEdits.Revert(0); CellLayouts.ClearForced(); }
        }

        // In play: a two-pit cell's first pit with a platform sliding along it.
        int before = CellLayouts.All.Length;
        int chasm = AddPitCell("Chasm test");
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 6 }, port, false, "Host", Role.Tank);
        var client = JoinAs(port, false, "Friend", Role.Dps);
        var s = new[] { host, client };
        try
        {
            WaitForGame(host, client, dt);
            var g = host.Game; var cg = client.Game;
            var keep = new HashSet<int>();
            Action calm = () =>
            {
                foreach (var p in g.Players.Values) { p.PendingPicks = p.PendingLegendary = p.PendingMods = p.PendingCards = 0; p.LegendaryQueue.Clear(); p.Offer = null; }
                foreach (var id in g.Enemies.Keys.Where(k => !keep.Contains(k)).ToList()) g.Enemies.Remove(id);
                foreach (var id in g.Bullets.Values.Where(b => Defs.IsEnemyShot(b.Kind)).Select(b => b.Id).ToList()) g.Bullets.Remove(id);
            };
            Run(s, dt, 20f, () => g.State == MatchState.Fighting && g.Wave == 6, calm);
            foreach (var gg in new[] { g, cg }) { gg.Diff.Set(DiffKnob.ArenaExpanding, 1f); gg.Expanded.Clear(); gg.Nodes.Clear(); gg.ExpandOpen = true; }
            Run(s, dt, 0.6f, () => cg.Expanded.Count == CoreBoxes, calm);
            var me = g.Players[1];
            me.Hand[0] = (int)Expansion.MakePieceCard(PieceShape.Mono);
            var spot = Expansion.PlacementsFor(g.Expanded, PieceShape.Mono).First();
            ForceCells(spot.Rooms[0], chasm);
            g.PlayPieceCard(0, spot.Orient, spot.X, spot.Y);
            Run(s, dt, 1f, () => g.Expanded.Count == CoreBoxes + 1 && cg.Expanded.Count == CoreBoxes + 1, calm);
            for (int i = 0; i < g.Expanded.Count; i++) { var r = g.Expanded[i]; r.Unseen = false; g.Expanded[i] = r; }
            Run(s, dt, 0.3f, null, calm);
            var pits = g.ActivePits;
            Check(pits.Length == 2, "the built two-pit cell has its pits (" + pits.Length + ")");
            if (pits.Length != 2)
                return;
            var pit = pits[0];
            bool tall = pit.HH > pit.HW;
            float along = Math.Max(pit.HW, pit.HH), half = Math.Min(pit.HW, pit.HH);
            V2 across = tall ? new V2(1f, 0f) : new V2(0f, 1f);
            // (moving: narrower than the pit, so it never touches ground; still: a bridge across it)
            Func<FloorKind, bool, MovingFloor> make = (kind, moves) => new MovingFloor(kind, new ShiftWall
            {
                Mid = pit.Pos, Shape = ShiftShape.Rect,
                W = tall ? half * 2f + (moves ? -30f : 40f) : 90f, H = tall ? 90f : half * 2f + (moves ? -30f : 40f),
                SlideDir = moves ? (tall ? 2 : 1) : 0, SlideDist = Math.Max(20f, along - 70f), Move = 1.2f, Pause = 0.4f,
            });
            Action<MovingFloor> place = f => { foreach (var gg in new[] { g, cg }) gg.CurrentWorld.Floors = new[] { f }; };
            g.DevSetGod(1, true); g.DevSetGod(2, true);

            // the void
            var plat = make(FloorKind.Platform, true);
            place(plat);
            V2 mid = plat.Motion.PoseAt(g.TrapClock).Mid;
            Check(g.PitAt(mid) >= 0 && g.VoidAt(mid) < 0 && g.FloorAt(mid) == 0, "over a pit, a floor covers the void");
            V2 axis = tall ? new V2(0f, 1f) : new V2(1f, 0f), off = (mid - pit.Pos).Dot(axis) > 0f ? pit.Pos - axis * (along - 10f) : pit.Pos + axis * (along - 10f);
            Check(g.VoidAt(off) >= 0, "past the floor, the pit is still void");

            // a player rides it (their own game moves them)
            int falls = g.PlayerFalls;
            cg.Me.Pos = cg.ActiveFloors[0].Motion.PoseAt(cg.TrapClock).Mid;
            V2 start = cg.Me.Pos;
            bool fell = false; float farthest = 0f;
            Run(s, dt, 3f, null, () => { calm(); fell |= cg.PitFallT > 0f; farthest = Math.Max(farthest, (cg.Me.Pos - start).Length); });
            V2 platNow = cg.ActiveFloors[0].Motion.PoseAt(cg.TrapClock).Mid;
            Check(!fell && g.PlayerFalls == falls, "a player standing on a platform never falls");
            Check(farthest > 40f && cg.Me.Pos.CloserThan(platNow, 12f), "and rides it: still on its middle after 3 s (" + (cg.Me.Pos - platNow).Length.ToString("0") + " px off, went " + farthest.ToString("0") + " px)");

            // an enemy shoved onto it rides it too, and keeps to it
            var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
            foreach (var p in g.Players.Values) p.Pos = pit.Pos + across * (half + 120f);
            cg.Me.Pos = pit.Pos + across * (half + 120f);
            var e = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, plat.Motion.PoseAt(g.TrapClock).Mid, 0f, 0, false });
            keep.Add(e.Id); e.T = 5f; e.SpawnT = 0f;
            int pk = g.PitKills;
            Run(s, dt, 3f, null, () => { calm(); foreach (var p in g.Players.Values) p.Pos = pit.Pos + across * (half + 120f); cg.Me.Pos = pit.Pos + across * (half + 120f); });
            Check(g.Enemies.ContainsKey(e.Id) && g.PitKills == pk && plat.Holds(g.TrapClock, e.Pos), "an enemy on a platform rides it and keeps to it (" + (e.Pos - plat.Motion.PoseAt(g.TrapClock).Mid).Length.ToString("0") + " px from its middle)");
            g.Enemies.Remove(e.Id);

            // walking: never onto one that moves without touching ground (one that does: Ferries.cs), over one that stands still (a bridge: Bridges.cs)
            foreach (bool moves in new[] { true, false })
            {
                place(make(FloorKind.Platform, moves));
                var w2 = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Rioter, pit.Pos - across * (half + 40f), 0f, 0, false });
                keep.Add(w2.Id); w2.T = 5f; w2.SpawnT = 0f;
                bool onIt = false;
                Run(s, dt, 3f, null, () => { calm(); foreach (var p in g.Players.Values) p.Pos = pit.Pos + across * (half + 80f); cg.Me.Pos = pit.Pos + across * (half + 80f); onIt |= g.Enemies.ContainsKey(w2.Id) && g.PitAt(w2.Pos) >= 0; });
                Check(onIt == !moves && g.Enemies.ContainsKey(w2.Id), moves ? "an enemy never walks onto a moving floor that never touches ground" : "an enemy walks over a floor that stands still");
                g.Enemies.Remove(w2.Id);
            }

            // a retracting floor slides out from under you: you fall
            var ret = make(FloorKind.Retracting, true);
            place(ret);
            cg.Me.Pos = cg.ActiveFloors[0].Motion.PoseAt(cg.TrapClock).Mid;
            falls = g.PlayerFalls;
            bool dropped = false;
            Run(s, dt, 3f, () => dropped, () => { calm(); dropped |= cg.PitFallT > 0f; });
            Run(s, dt, 0.3f, null, calm);
            Check(dropped && g.PlayerFalls == falls + 1, "a retracting floor carries no one: it slides out from under you and you fall");

            // a crumbling floor: stepped on, it shakes (still ground), then goes (you fall), then comes back; on every machine
            Run(s, dt, Game.PitDrop + 0.3f, null, calm);
            var cr = make(FloorKind.Crumbling, false);
            cr.Motion.W = tall ? half * 2f - 30f : 90f; cr.Motion.H = tall ? 90f : half * 2f - 30f; cr.Motion.Finish();  // (touching no ground)
            place(cr);
            Check(g.FloorAt(pit.Pos) == 0 && !g.FloorShaking(0) && !g.FloorGone(0), "a crumbling floor starts whole");
            int crumbles = g.Crumbles;
            falls = g.PlayerFalls;
            cg.Me.Pos = pit.Pos;
            bool shookOnClient = false, fellEarly = false;
            Run(s, dt, Game.CrumbleShake - 0.15f, null, () => { calm(); shookOnClient |= cg.FloorShaking(0); fellEarly |= cg.PitFallT > 0f; });
            Check(g.Crumbles == crumbles + 1 && shookOnClient && !fellEarly, "stepped on, it shakes on every machine, and holds you while it shakes");
            dropped = false;
            Run(s, dt, 0.6f, () => dropped, () => { calm(); dropped |= cg.PitFallT > 0f; });
            Run(s, dt, 0.3f, null, calm);
            Check(dropped && g.PlayerFalls == falls + 1 && g.FloorGone(0) && cg.FloorGone(0) && g.VoidAt(pit.Pos) >= 0, "then it crumbles away and you fall");
            foreach (var p in g.Players.Values) p.Pos = pit.Pos + across * (half + 120f);
            cg.Me.Pos = pit.Pos + across * (half + 120f);
            Run(s, dt, Game.CrumbleGone, null, () => { calm(); foreach (var p in g.Players.Values) p.Pos = pit.Pos + across * (half + 120f); cg.Me.Pos = pit.Pos + across * (half + 120f); });
            Check(!g.FloorGone(0) && !cg.FloorGone(0) && g.FloorAt(pit.Pos) == 0 && cg.FloorAt(pit.Pos) == 0, "and comes back a while later");

            // an enemy shoved onto it goes down with it
            var ce = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, pit.Pos, 0f, 0, false });
            keep.Add(ce.Id); ce.T = 5f; ce.SpawnT = 0f;
            pk = g.PitKills;
            Run(s, dt, Game.CrumbleShake + 0.4f, null, () => { calm(); foreach (var p in g.Players.Values) p.Pos = pit.Pos + across * (half + 120f); cg.Me.Pos = pit.Pos + across * (half + 120f); });
            Check(!g.Enemies.ContainsKey(ce.Id) && g.PitKills == pk + 1, "an enemy on a crumbling floor falls with it");

            // a second crumbling floor (not the first in the list) crumbles on its own
            Run(s, dt, Game.CrumbleGone + 0.5f, null, () => { calm(); foreach (var p in g.Players.Values) p.Pos = pit.Pos + across * (half + 120f); cg.Me.Pos = pit.Pos + across * (half + 120f); });
            var pit2 = pits[1];
            var cr2 = new MovingFloor(FloorKind.Crumbling, new ShiftWall { Mid = pit2.Pos, Shape = ShiftShape.Rect, W = cr.Motion.W, H = cr.Motion.H });
            foreach (var gg in new[] { g, cg }) gg.CurrentWorld.Floors = new[] { cr, cr2 };
            crumbles = g.Crumbles; falls = g.PlayerFalls;
            cg.Me.Pos = pit2.Pos;
            dropped = false;
            Run(s, dt, Game.CrumbleShake + 0.8f, null, () => { calm(); dropped |= cg.PitFallT > 0f; });
            Check(g.Crumbles == crumbles + 1 && dropped && g.PlayerFalls == falls + 1 && g.FloorGone(1) && !g.FloorGone(0), "a second crumbling floor crumbles under you too, the first left whole");
        }
        finally
        {
            CellLayouts.ClearForced();
            while (CellLayouts.All.Length > before)
                CellLayouts.Remove(CellLayouts.All.Length - 1);
            CellLayouts.ForgetTurned();
            host.Leave(""); client.Leave("");
        }
    }

    /// A core piece floor (kind 11): the Grid core's and a boss arena's, their problem checks, and an arena's floor in play.
    static void MovingFloorsArenaTest(float dt)
    {
        Func<int, int, int, int, FloorKind, int[]> piece = (x, y, w, h, k) => new[] { CoreLayouts.Floor }.Concat(FloorRows.Row(x, y, w, h, k)).ToArray();

        // --- The Grid core: a piece of kind 11 is a moving floor in the world; the check wants it over a pit
        {
            var core = CoreLayouts.All[0];
            var keep = core.Pieces;
            var fl = piece(500, 500, 100, 100, FloorKind.Crumbling);
            core.Pieces = keep.Concat(new[] { fl }).ToArray();
            var list = new List<MovingFloor>();
            FloorRows.AddCore(list, core.Id);
            core.Pieces = keep;
            Check(list.Count == 1 && list[0].Kind == FloorKind.Crumbling && list[0].Motion.Mid.DistanceTo(CoreLayouts.ToWorld(550, 550)) < 0.01f,
                "a core plan's floor piece (kind 11) stands in the world at its place, with its kind");
            var box = CoreLayouts.BoxOf(fl);
            Check(box.SequenceEqual(new[] { 500, 500, 600, 600 }), "a floor piece's box is its floor's");
            var pit = new[] { CoreLayouts.Pit, 400, 400, 300, 300 };
            var adrift = CoreLayoutEdits.Problems(core, keep.Concat(new[] { fl }).ToArray());
            var over = CoreLayoutEdits.Problems(core, keep.Concat(new[] { pit, fl }).ToArray());
            Check(adrift.Any(t => t.Contains("moving floors not over a pit")) && !over.Any(t => t.Contains("moving floors")),
                "the Grid Core check flags a floor not over a pit, and not one over a pit");
        }

        // --- Boss arenas: built into the plan; the check counts its sweep and wants a pit under it
        int ai = 0;
        var arenaPit = new[] { CoreLayouts.Pit, -700, 200, 400, 400 };     // (world -350..-150, 100..300)
        var arenaFloor = piece(-600, 300, 200, 200, FloorKind.Platform);  // (world -300..-200, 150..250)
        {
            var a = BossArenaEdits.CopyOf(BossArenas.All[ai]);
            a.Left = 400;
            a.Pieces = new[] { arenaPit, arenaFloor };
            var plan = BossArenas.Plan(a);
            Check(plan.Floors.Length == 1 && plan.Floors[0].Motion.Mid.DistanceTo(new V2(-250f, 200f)) < 0.5f && Math.Abs(plan.Floors[0].Motion.W - 100f) < 0.5f,
                "boss arenas: a floor piece is built into the arena's plan, mapped like its walls");
            var slid = (int[])arenaFloor.Clone();
            slid[2 + ShiftingWalls.SlideDir] = 1; slid[2 + ShiftingWalls.SlideDist] = -400;  // (its track out past the left side)
            bool clean = BossArenas.Problems(a, new[] { arenaPit, arenaFloor }).Count == 0;
            var p1 = BossArenas.Problems(a, new[] { arenaFloor });
            var p2 = BossArenas.Problems(a, new[] { arenaPit, slid });
            Check(clean && p1.Any(t => t.Contains("not over a pit")) && p2.Any(t => t.Contains("leave the arena")),
                "boss arenas: the check flags a floor not over a pit, or sliding out of the arena");
        }

        // --- In play: the arena's floor holds you over its pit while the arena is up (host and client), gone after
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 1 }, port, false, "Host", Role.Dps);
        var client = JoinAs(port, false, "Friend", Role.Tank);
        var s = new[] { host, client };
        try
        {
            WaitForGame(host, client, dt);
            var g = host.Game; var cg = client.Game;
            g.DevSetGod(1, true); g.DevSetGod(2, true);
            Run(s, dt, 20f, () => g.State == MatchState.Fighting);
            ai = g.ArenaIndexNow();
            var a = BossArenaEdits.CopyOf(BossArenas.All[ai]);
            a.Left = 400;
            a.Pieces = new[] { arenaPit, arenaFloor };
            BossArenaEdits.Set(ai, a);
            string why = g.DevTestBossArena(ai);
            Run(s, dt, 3f, () => g.BossArenaUp && cg.BossArenaUp);
            Run(s, dt, 0.1f);
            var mid = new V2(-250f, 200f);
            Check(why == "" && g.ActiveFloors.Length == 1 && cg.ActiveFloors.Length == 1 && g.VoidAt(mid) < 0 && g.VoidAt(new V2(-330f, 120f)) >= 0,
                "boss arenas: the arena's floor covers its pit's void while it is up, on the client too (" + g.ActiveFloors.Length + " / " + cg.ActiveFloors.Length + (why.Length > 0 ? ", " + why : "") + ")");
            int falls = g.PlayerFalls;
            bool fell = false;
            Action hold = () => { g.Enemies.Clear(); g.Bullets.Clear(); cg.Me.Pos = mid; };
            Run(s, dt, 1.5f, null, () => { hold(); fell |= cg.PitFallT > 0f; });
            Check(!fell && g.PlayerFalls == falls, "boss arenas: standing on the arena's floor, you never fall");
            typeof(Game).GetMethod("EndBossArena", flags).Invoke(g, null);
            Run(s, dt, 2f, () => !cg.BossArenaUp);
            Run(s, dt, 0.1f);
            Check(!g.BossArenaUp && g.ActiveFloors.Length == 0 && cg.ActiveFloors.Length == 0, "boss arenas: once the arena goes, its floors go with it");
        }
        finally
        {
            BossArenaEdits.Revert(ai);
            host.Leave(""); client.Leave("");
        }
    }
}
