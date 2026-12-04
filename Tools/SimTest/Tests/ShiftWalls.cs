using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// Shifting walls (Docs/ShiftingWalls.md, Core/ShiftingWalls.cs): walls with SLIDE / SPIN / MORPH on one beat, posed from the traps' clock.
static partial class Program
{
    static ShiftWall ShiftOf(params int[] row) => ShiftingWalls.InFrame(row);

    static bool ShNear(float a, float b, float tol = 0.05f) => Math.Abs(a - b) < tol;

    /// Do two corner sets match as sets (each corner of a has one in b within tol)?
    static bool SameCorners(V2[] a, V2[] b, float tol = 0.2f) => a.All(p => b.Any(q => q.DistanceTo(p) < tol)) && b.All(p => a.Any(q => q.DistanceTo(p) < tol));

    static void ShiftWallsTest(float dt)
    {
        // --- Pose maths (the mockup's at / pose): a beat is PAUSE then MOVE, every property one step
        // a slider: 100 x 20 at (100, 100), across, 50 either side; move 1 s, pause 1 s, LINEAR
        var slide = ShiftOf(100, 100, 100, 20, 0, 1000, 1000, (int)ShiftEase.Linear, 0, 1, 50, 0);
        Check(ShNear(slide.PoseAt(0f).Mid.X, 100f) && ShNear(slide.PoseAt(0.9f).Mid.X, 100f) && ShNear(slide.PoseAt(1.5f).Mid.X, 150f) && ShNear(slide.PoseAt(2f).Mid.X, 200f)
            && ShNear(slide.PoseAt(3.5f).Mid.X, 150f) && ShNear(slide.PoseAt(4f).Mid.X, 100f) && ShNear(slide.PoseAt(1.5f).Mid.Y, 110f)
            && !slide.PoseAt(0.5f).Moving && slide.PoseAt(1.5f).Moving && ShNear(slide.PoseAt(0.25f).Wait, 0.75f),
            "SLIDE: rests at one end of its track through the pause, moves to the other end, and back the next beat");
        // a spinner: 90 degrees a beat, SMOOTH
        var spin = ShiftOf(0, 0, 100, 20, 0, 1000, 1000, (int)ShiftEase.Smooth, 0, 0, 0, 90);
        float deg = 180f / (float)Math.PI;
        Check(ShNear(spin.PoseAt(0.5f).Rot * deg, 0f) && ShNear(spin.PoseAt(1.5f).Rot * deg, 45f, 0.1f) && ShNear(spin.PoseAt(2f).Rot * deg, 90f, 0.1f) && ShNear(spin.PoseAt(4.2f).Rot * deg, 180f, 0.1f)
            && ShNear(spin.PoseAt(1.25f).Rot * deg, 90f * 0.15625f, 0.1f),
            "SPIN: one STEP a beat about its middle, SMOOTH easing in and out");
        // a morpher: a 100 x 20 bar, then a 60 x 60 octagon, then back
        var morph = ShiftOf(0, 0, 100, 20, 0, 1000, 1000, (int)ShiftEase.Linear, 0, 0, 0, 0, (int)ShiftShape.Octagon, 60, 60);
        var m0 = morph.PoseAt(0.5f).Form; var m1 = morph.PoseAt(2.5f).Form; var mh = morph.PoseAt(1.5f).Form; var m2 = morph.PoseAt(4.5f).Form;
        Check(ShNear(m0.HW, 50f) && ShNear(m0.HH, 10f) && ShNear(m0.Ch, 0f) && ShNear(m1.HW, 30f) && ShNear(m1.HH, 30f) && ShNear(m1.Ch, 30f * 0.586f) && ShNear(mh.HW, 40f) && ShNear(m2.HW, 50f) && ShNear(m2.Ch, 0f),
            "MORPH: changes into its next stop each beat (an OCTAGON's corners cut 0.586 of the shorter half), then back to the base");
        var dia = ShiftWall.Form(ShiftShape.Diamond, 50, 50);
        Check(ShNear(dia.HW, 27.5f) && ShNear(dia.Ch, 27.5f), "a DIAMOND is 1.1 times its size, cut all the way");
        // OFFSET, EASE, GHOST
        var late = ShiftOf(100, 100, 100, 20, 0, 1000, 1000, (int)ShiftEase.Linear, 500, 1, 50, 0);
        Check(ShNear(late.PoseAt(1f).Mid.X, slide.PoseAt(1.5f).Mid.X) && ShNear(ShiftWall.Eased(ShiftEase.Snap, 0.5f), 0.875f) && ShNear(ShiftWall.Eased(ShiftEase.Smooth, 0.5f), 0.5f)
            && ShNear(ShiftWall.Eased(ShiftEase.Linear, 0.3f), 0.3f),
            "OFFSET staggers a wall's beat; LINEAR, SMOOTH and SNAP ease the move");
        Check(slide.GhostOn(0.5f) && !slide.GhostOn(0.3f) && !slide.GhostOn(1.5f) && ShNear(slide.NextPose(0.5f).Mid.X, 200f) && !ShiftOf(0, 0, 50, 50, 0, 1000, 1000, 1, 0, 0, 0, 0).GhostOn(0.5f),
            "the GHOST shows the next pose for the last 0.6 s of each pause (never on a still wall)");

        // --- The 8-corner maths: inside, push-out, sight lines
        var box = ShiftingWalls.Corners(ShiftOf(0, 0, 100, 40, 0, 1000, 1000, 1, 0, 0, 0, 0).PoseAt(0f));  // (middle 50, 20)
        var pushed = ShiftingWalls.PushOut(box, new V2(50f, 30f), 10f);
        var grazing = ShiftingWalls.PushOut(box, new V2(50f, 45f), 10f);
        var diamond = ShiftingWalls.Corners(ShiftOf(0, 0, 100, 100, (int)ShiftShape.Diamond, 1000, 1000, 1, 0, 0, 0, 0).PoseAt(0f));
        Check(ShiftingWalls.Contains(box, new V2(50f, 20f)) && ShNear(pushed.Y, 50f) && ShNear(pushed.X, 50f) && ShNear(grazing.Y, 50f) && ShiftingWalls.PushOut(box, new V2(50f, 80f), 10f).Y == 80f
            && ShiftingWalls.Contains(diamond, new V2(50f, 50f)) && !ShiftingWalls.Contains(diamond, new V2(2f, 2f)) && ShiftingWalls.Contains(diamond, new V2(50f, -3f)),
            "a body inside a wall is pushed out through the nearest edge; a DIAMOND's cut corners are open floor");
        Check(ShiftingWalls.SegBlocks(box, new V2(-50f, 20f), new V2(150f, 20f)) && !ShiftingWalls.SegBlocks(box, new V2(-50f, 60f), new V2(150f, 60f)) && ShiftingWalls.SegBlocks(box, new V2(50f, 20f), new V2(50f, 200f)),
            "a line through a wall is blocked, one past it isn't");

        // --- Turned and mirrored cells: the turned row's every pose is the first one turned about the cell's middle
        var row = new[] { 100, 60, 120, 20, (int)ShiftShape.Rect, 700, 900, (int)ShiftEase.Snap, 300, 2, 40, 45, (int)ShiftShape.Diamond, 50, 80 };
        bool turnOk = true, mirOk = true;
        foreach (float t in new[] { 0f, 0.5f, 1.1f, 1.4f, 2.0f, 3.3f, 5.7f })
        {
            var a = ShiftingWalls.Corners(ShiftingWalls.InFrame(row).PoseAt(t));
            for (int k = 1; k < 4; k++)
            {
                var b = ShiftingWalls.Corners(ShiftingWalls.InFrame(ShiftingWalls.Turned(row, k, 600)).PoseAt(t));
                var want = a.Select(p => { for (int i = 0; i < k; i++) p = new V2(600f - p.Y, p.X); return p; }).ToArray();
                turnOk &= SameCorners(b, want);
            }
            var mb = ShiftingWalls.Corners(ShiftingWalls.InFrame(ShiftingWalls.Mirrored(row, 600)).PoseAt(t));
            mirOk &= SameCorners(mb, a.Select(p => new V2(600f - p.X, p.Y)).ToArray());
        }
        Check(turnOk && mirOk, "a turned or mirrored cell's shifting wall moves as the cell's turn or mirror image of it (slide, spin and morph)");

        // --- The data: the CellLayoutEdits.txt line, an old line, the code entry, the turned copies
        {
            var saved = CellLayoutEdits.Original(0);
            var edit = CellLayoutEdits.Clone(saved);
            edit.Shifters = new[] { (int[])row.Clone(), ShiftingWalls.Row(400, 200, 50, 50, ShiftShape.Octagon) };
            edit.Sets = new CellSet[0];  // (no content sets: the field counted is the line's last)
            string line = CellLayoutEdits.Line(edit);
            var back = CellLayoutEdits.FromFields(line.Split('\t'), 0);
            var old = CellLayoutEdits.FromFields(CellLayoutEdits.Line(saved).Split('\t'), 0);
            string entry = LayoutFold.CellEntry(line.Split('\t'));
            Check(line.Split('\t').Length == 14 && back.Shifters.Length == 2 && back.Shifters[0].SequenceEqual(row) && back.Shifters[1].Length == ShiftingWalls.RowLen
                && old.Shifters.Length == 0 && entry.Contains("Shifters = new[] { Shift(100, 60, 120, 20, 0, 700, 900, 2, 300, 2, 40, 45, 2, 50, 80), Shift(400, 200, 50, 50, 1,")
                && LayoutFold.CopyText(edit, false).Contains("Shift(100, 60"),
                "shifting walls are saved as the line's 14th field (after Seams), read back (an old line has none) and written as code (SAVE and COPY CODE)");
            CellLayoutEdits.Set(0, edit);
            var t1 = CellLayouts.TurnedOf(new CellLayouts.CellPlan { Layout = 0, Rot = 1 });
            var tm = CellLayouts.TurnedOf(new CellLayouts.CellPlan { Layout = 0, Rot = 0, Mirror = true });
            Check(t1.Shifters.Length == 2 && t1.Shifters[0].SequenceEqual(ShiftingWalls.Turned(row, 1, 600)) && tm.Shifters[0].SequenceEqual(ShiftingWalls.Mirrored(row, 600)),
                "the turned and mirrored copies of a cell carry its shifting walls");
            CellLayoutEdits.Revert(0);
        }

        // --- The Cell Editor: copy / paste / stamps carry shifting walls (CellGen), and the problem check flags a bad sweep
        {
            var piece = CellGen.Empty();
            piece.Shifters = new[] { (int[])row.Clone() };
            var turned = CellGen.Turn(piece, 1, 600, 600);
            var flipped = CellGen.Flip(piece, 600);
            var merged = CellGen.Merge(CellGen.Empty(), piece);
            var picked = CellGen.Pick(merged, 0, 0, 600, 600, out var rest);
            Check(turned.Shifters[0].SequenceEqual(ShiftingWalls.Turned(row, 1, 600)) && flipped.Shifters[0].SequenceEqual(ShiftingWalls.Mirrored(row, 600))
                && merged.Shifters.Length == 1 && picked.Shifters.Length == 1 && rest.Shifters.Length == 0 && CellGen.Count(piece) == 1,
                "the Cell Editor's pick, turn, flip and paste carry shifting walls with their motion");
            var open = CellLayoutEdits.Clone(CellLayoutEdits.Original(0));
            open.Shifters = new[] { new[] { 200, 50, 50, 25, 0, 1000, 1000, 1, 0, 0, 0, 0 } };
            bool fine = ShiftingWalls.SweepProblem(open.Shifters[0], open) == null;
            open.Shifters = new[] { new[] { 125, 25, 50, 25, 0, 1000, 1000, 1, 0, 1, 125, 0 } };  // (slides across the top door lane)
            string lane = ShiftingWalls.SweepProblem(open.Shifters[0], open);
            Check(fine && lane != null && lane.Contains("door lane") && CellLayoutEdits.ProblemsAt(open).Exists(p => p.Text.Contains("shifting wall")),
                "the Cell Editor flags a shifting wall that sweeps over a door lane (" + lane + ")");
        }

        // --- The core: a piece of kind 10 is a shifting wall in the world
        {
            var core = CoreLayouts.All[0];
            var keep = core.Pieces;
            core.Pieces = keep.Concat(new[] { new[] { CoreLayouts.Shifter, 500, 500, 100, 100, 0, 1000, 1000, 1, 0, 1, 50, 0 } }).ToArray();
            var list = new List<ShiftWall>();
            ShiftingWalls.AddCore(list, core.Id);
            core.Pieces = keep;
            Check(list.Count == 1 && list[0].Mid.DistanceTo(CoreLayouts.ToWorld(550, 550)) < 0.01f && ShNear(list[0].W, 100f * CoreLayouts.FrameToWorld) && ShNear(list[0].SlideDist, 50f * CoreLayouts.FrameToWorld),
                "a core plan's shifting wall piece (kind 10) stands in the world at its place and size");
        }

        // --- In a run: built with the rooms, pushes, pins, stops shots, blocks sight
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 1 }, port, false, "Host", Role.Dps, 0, 0);
        var g = host.Game;
        host.StartMatch();
        for (int f = 0; f < 60 * 8 && g.State != MatchState.Fighting; f++) Step(host, dt);
        g.Bot = false;
        g.Diff.Set(DiffKnob.ArenaExpanding, 1f); g.Expanded.Clear(); g.Nodes.Clear(); g.ExpandOpen = true;
        for (int f = 0; f < 60 * 3 && g.Expanded.Count != 4; f++) Step(host, dt);
        var me = g.Me;
        {
            var edit = CellLayoutEdits.Clone(CellLayoutEdits.Original(0));
            edit.Shifters = new[] { ShiftingWalls.Row(250, 150, 100, 50) };  // (a still block, the cell's upper middle)
            CellLayoutEdits.Set(0, edit);
            string why = g.DevTestCells(PieceShape.Domino, 0, new[] { new CellLayouts.CellPlan { Layout = 0 }, new CellLayouts.CellPlan { Layout = 0 } });
            var last = g.Expanded[g.Expanded.Count - 1];
            for (int f = 0; f < 3; f++) Step(host, dt);
            var walls = g.ShiftWallsNow;
            var want = CellLayouts.ToWorld(new V2(last.X, last.Y), 300f, 175f);
            Check(why == "" && walls.Length >= 2 && walls.Any(s => s.Mid.DistanceTo(want) < 1f && ShNear(s.W, 100f * CellLayouts.Scale)),
                "a built cell's shifting walls are in the world, at their place in the cell (" + why + ", " + walls.Length + " walls)");
            CellLayoutEdits.Revert(0);
            CellLayouts.ClearForced();
        }
        var w = g.CurrentWorld;
        var keepShifts = w.Shifts;
        var area = w.Areas[w.AreaAt(me.Pos)];
        float y0 = area.Min.Y + 260f;
        float clock = g.TrapClock;
        Func<float, float, float, float, ShiftWall> make = (mx, my, ww, hh) => new ShiftWall { Mid = new V2(mx, my), W = ww, H = hh, Move = 0.5f, Pause = 0.5f, Ease = ShiftEase.Linear };
        Action<ShiftWall, float> startAtRight = (s, wait) =>  // (beat 1: resting at the +SlideDist end, `wait` s before it moves back)
        {
            s.Offset = 1f * s.Beat + (s.Pause - wait) - g.TrapClock;
            s.Finish();
        };

        // a slider sweeps over a player standing in the open: shoved, not pinned
        {
            var s = make(area.Min.X + 420f, y0, 60f, 160f);
            s.SlideDir = 1; s.SlideDist = 120f;
            startAtRight(s, 0.1f);
            w.Shifts = new[] { s };
            var stand = new V2(area.Min.X + 420f, y0);
            me.Pos = stand; me.Hp = me.MaxHp; me.InvulnT = 0f;
            g.Enemies.Clear(); g.Bullets.Clear();
            int pins = g.ShiftPins;
            for (int f = 0; f < 50; f++) Step(host, dt);
            bool clear = !ShiftingWalls.Inside(s.CornersAt(g.TrapClock), me.Pos, me.Def.HitR * 0.5f);
            Check(me.Pos.X < stand.X - 40f && clear && g.ShiftPins == pins,
                "a moving wall shoves a player out of its way (x " + stand.X.ToString("0") + " to " + me.Pos.X.ToString("0") + ", clear " + clear + ")");
        }

        // a slider runs into the room's wall with a player in between: pinned, 15 damage, popped to free floor
        {
            var s = make(area.Min.X + 130f, y0, 60f, 160f);
            s.SlideDir = 1; s.SlideDist = 125f;  // (its far end's face goes 25 px into the wall)
            startAtRight(s, 0.1f);
            w.Shifts = new[] { s };
            var stand = new V2(area.Min.X + me.Def.HitR + 6f, y0);
            me.Pos = stand; me.Hp = me.MaxHp; me.InvulnT = 0f;
            g.Enemies.Clear(); g.Bullets.Clear();
            int pins = g.ShiftPins;
            float hp = me.Hp;
            for (int f = 0; f < 50; f++) Step(host, dt);
            bool clear = !ShiftingWalls.Inside(s.CornersAt(g.TrapClock), me.Pos, me.Def.HitR * 0.5f);
            Check(g.ShiftPins == pins + 1 && me.Hp < hp && hp - me.Hp <= ShiftingWalls.PinDamage * 2f && clear && area.Contains(me.Pos),
                "a wall that pins a player against another wall deals " + ShiftingWalls.PinDamage + ", scaled like any hit (took " + (hp - me.Hp).ToString("0.#") + ") and pops them to free floor");
        }

        // the same for an enemy
        {
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
            var s = make(area.Min.X + 130f, y0, 60f, 160f);
            s.SlideDir = 1; s.SlideDist = 125f;
            startAtRight(s, 0.1f);
            w.Shifts = new[] { s };
            me.Pos = new V2(area.Max.X - 100f, area.Max.Y - 100f);
            var e = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, new V2(area.Min.X + 22f, y0), 0f, 0, false });
            e.SpawnT = 0f; e.Dormant = true; e.Speed = 0f; e.Hp = e.MaxHp = 500f;
            int pins = g.ShiftPins;
            for (int f = 0; f < 50; f++) Step(host, dt);
            Check(g.ShiftPins > pins && e.Hp < 500f && !ShiftingWalls.Inside(s.CornersAt(g.TrapClock), e.Pos, e.Radius * 0.4f),
                "enemies are pinned and popped by the same rule (" + (500f - e.Hp).ToString("0.#") + " damage)");
            g.Enemies.Remove(e.Id);
        }

        // shots stop on a shifting wall; it blocks sight
        {
            var s = make(area.Min.X + 400f, y0, 80f, 80f);
            s.Finish();
            w.Shifts = new[] { s };
            me.Pos = new V2(area.Max.X - 100f, area.Max.Y - 100f);
            int shot = 97301;
            g.Bullets[shot] = new Bullet { Id = shot, Kind = Defs.SmallShot, Pos = new V2(area.Min.X + 250f, y0), Radius = 4f, Life = 5f, Vel = new V2(300f, 0f), Dmg = 1f };
            for (int f = 0; f < 60; f++) Step(host, dt);
            bool stopped = !g.Bullets.ContainsKey(shot);
            V2 a = new V2(area.Min.X + 300f, y0), b = new V2(area.Min.X + 500f, y0), c = new V2(area.Min.X + 300f, y0 + 120f), d = new V2(area.Min.X + 500f, y0 + 120f);
            bool sight = RoomFog.Blocked(w, a, b) && !RoomFog.Blocked(w, c, d) && !g.TurretSees(a, b);
            w.Shifts = new ShiftWall[0];
            bool open = !RoomFog.Blocked(w, a, b);
            Check(stopped && sight && open, "a shifting wall stops shots and blocks sight (fog, turrets) where it stands now");
        }

        // bots: a moving wall's place now and in 0.4 s is danger to a step; a still one isn't
        {
            var s = make(area.Min.X + 400f, y0, 60f, 60f);
            s.SlideDir = 1; s.SlideDist = 100f;
            s.Finish();
            var still = make(area.Min.X + 400f, y0 + 300f, 60f, 60f);
            still.Finish();
            w.Shifts = new[] { s, still };
            V2 at = s.PoseAt(g.TrapClock).Mid;
            bool danger = g.ShiftDanger(at, 12f) > 0f && g.ShiftDanger(new V2(at.X, at.Y + 200f), 12f) == 0f && g.ShiftDanger(still.PoseAt(g.TrapClock).Mid, 12f) == 0f;
            w.Shifts = new ShiftWall[0];
            Check(danger, "bots count a moving wall's sweep (now and 0.4 s on) as danger, a still wall not");
        }
        w.Shifts = keepShifts;
        ShiftWallGapsTest(dt);
    }

    /// The gaps closed (Docs/ShiftingWalls.md): boss arenas' shifting walls in game, whole rooms cut and put back with them, hub plans'.
    static void ShiftWallGapsTest(float dt)
    {
        // --- Whole rooms: SAVE TO ROOM cuts shifting walls into the cell holding their base box's middle, cell-local; putting back returns them
        int before = CellLayouts.All.Length;
        try
        {
            var slider = new[] { 750, 100, 100, 50, 0, 800, 900, 1, 0, 1, 60, 0 };
            var spinner = new[] { 250, 350, 100, 40, 1, 1000, 1000, 1, 0, 0, 0, 90, (int)ShiftShape.Diamond, 80, 80 };
            var whole = RoomWhole.Blank();
            whole.Shifters = new[] { (int[])slider.Clone(), (int[])spinner.Clone() };
            var cells = RoomWhole.Split(PieceShape.Domino, whole, new int[2], new[] { "Shift whole A", "Shift whole B" });
            var localSlider = (int[])slider.Clone();
            localSlider[0] -= 600;
            Check(cells[0].Shifters.Length == 1 && cells[0].Shifters[0].SequenceEqual(spinner) && cells[1].Shifters.Length == 1 && cells[1].Shifters[0].SequenceEqual(localSlider),
                "whole rooms: SAVE TO ROOM puts each shifting wall in the cell holding its base box's middle, its row made cell-local (x " + cells[1].Shifters[0][0] + ")");
            CellLayouts.Add(cells[0]); CellLayouts.Add(cells[1]);
            var back = RoomWhole.Compose(PieceShape.Domino, new[] { new RoomPick(cells[0].Name, 1, 0), new RoomPick(cells[1].Name, 1, 0) }, out int[] mids);
            var turned = RoomWhole.Compose(PieceShape.Domino, new[] { new RoomPick(cells[0].Name, 1, 0), new RoomPick(cells[1].Name, 1, 1) }, out _);
            var wantTurned = ShiftingWalls.Turned(localSlider, 1, 600);
            wantTurned[0] += 600;
            Check(back.Shifters.Length == 2 && back.Shifters.Any(r => r.SequenceEqual(slider)) && back.Shifters.Any(r => r.SequenceEqual(spinner))
                && turned.Shifters.Any(r => r.SequenceEqual(wantTurned)),
                "whole rooms: opening the set brings its cells' shifting walls back onto the canvas where they were drawn (a turned slot's turned)");
            var off = RoomWhole.Blank();
            off.Shifters = new[] { new[] { -100, -100, 50, 50, 0, 1000, 1000, 1, 0, 0, 0, 0 } };
            Check(RoomWhole.Problems(PieceShape.Domino, off, new int[2]).Any(p => p.Text.Contains("shifting wall")), "whole rooms: a shifting wall off the room's cells is flagged");
        }
        finally
        {
            while (CellLayouts.All.Length > before)
                CellLayouts.Remove(CellLayouts.All.Length - 1);
            CellLayouts.ForgetTurned();
        }

        // --- Boss arenas: the problem check counts a shifting wall's whole sweep
        int ai = 0;
        {
            var a = BossArenaEdits.CopyOf(BossArenas.All[ai]);
            a.Left = 400;
            var inside = new[] { CoreLayouts.Shifter, -500, 400, 200, 200, 0, 1000, 1000, 1, 0, 0, 0, 0 };
            var outSweep = new[] { CoreLayouts.Shifter, -700, 1000, 100, 100, 0, 1000, 1000, 1, 0, 1, -200, 0 };  // (its base inside, its track out past the left side)
            var overMiddle = new[] { CoreLayouts.Shifter, 1300, 900, 100, 100, 0, 1000, 1000, 1, 0, 1, 300, 0 };  // (slides over the boss's spot)
            bool clean = BossArenas.Problems(a, new[] { inside }).Count == 0;
            var p1 = BossArenas.Problems(a, new[] { inside, outSweep });
            var p2 = BossArenas.Problems(a, new[] { inside, overMiddle });
            Check(clean && p1.Any(p => p.Contains("leave the arena")) && p2.Any(p => p.Contains("boss's spot")),
                "boss arenas: the problem check counts a shifting wall's whole sweep (out of the box, over the boss's spot)");
        }

        // --- Boss arenas in game: a shifting wall drawn in the arena stands while it is up (host and client), shoves, stops shots, blocks sight; gone after
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 1 }, port, false, "Host", Role.Dps);
        var client = JoinAs(port, false, "Friend", Role.Tank);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game; var cg = client.Game;
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        Run(s, dt, 20f, () => g.State == MatchState.Fighting);
        ai = g.ArenaIndexNow();  // (the arena every machine works out from the wave: a client puts up the coming boss's)
        {
            var a = BossArenaEdits.CopyOf(BossArenas.All[ai]);
            a.Left = 400;
            a.Pieces = new[] { new[] { CoreLayouts.Shifter, -500, 400, 200, 200, 0, 1000, 1000, 1, 0, 0, 0, 0 } };  // (a still block in the left margin: world -250..-150, 200..300)
            BossArenaEdits.Set(ai, a);
            string why = g.DevTestBossArena(ai);
            Run(s, dt, 3f, () => g.BossArenaUp && cg.BossArenaUp);
            Run(s, dt, 0.1f);
            var mid = new V2(-200f, 250f);
            var walls = g.ShiftWallsNow;
            var cwalls = cg.ShiftWallsNow;
            V2 pushed = g.PushOutOfSolids(mid, 14f);
            bool shoved = walls.Length == 1 && !ShiftingWalls.Inside(walls[0].CornersAt(g.TrapClock), pushed, 13f);
            Check(why == "" && g.BossArenaUp && walls.Length == 1 && walls[0].Mid.DistanceTo(mid) < 0.5f && ShNear(walls[0].W, 100f) && cwalls.Length == 1 && cwalls[0].Mid.DistanceTo(mid) < 0.5f && shoved,
                "boss arenas: a shifting wall drawn in the arena stands in the world while it is up, mapped like its walls, on the client too; it shoves a body out (" + walls.Length + " on the host, " + cwalls.Length + " on the client" + (why.Length > 0 ? ", " + why : "") + ")");
            g.Enemies.Clear(); g.Bullets.Clear();
            foreach (var p in g.Players.Values) p.Pos = p.Disp = new V2(800f, 700f);
            int hit = 97401, miss = 97402;
            g.Bullets[hit] = new Bullet { Id = hit, Kind = Defs.SmallShot, Pos = new V2(-350f, 250f), Radius = 4f, Life = 5f, Vel = new V2(300f, 0f), Dmg = 1f };
            g.Bullets[miss] = new Bullet { Id = miss, Kind = Defs.SmallShot, Pos = new V2(-350f, 450f), Radius = 4f, Life = 5f, Vel = new V2(300f, 0f), Dmg = 1f };
            for (int f = 0; f < 30; f++) Step(host, dt);
            bool stopped = !g.Bullets.ContainsKey(hit) && g.Bullets.ContainsKey(miss);
            bool sight = RoomFog.Blocked(g.CurrentWorld, new V2(-350f, 250f), new V2(-60f, 250f)) && !RoomFog.Blocked(g.CurrentWorld, new V2(-350f, 450f), new V2(-60f, 450f))
                && !g.TurretSees(new V2(-350f, 250f), new V2(-60f, 250f));
            Check(stopped && sight, "boss arenas: the arena's shifting wall stops shots and blocks sight (stopped " + stopped + ", sight " + sight + ")");
            typeof(Game).GetMethod("EndBossArena", flags).Invoke(g, null);
            Run(s, dt, 2f, () => !cg.BossArenaUp);
            Run(s, dt, 0.1f);
            Check(!g.BossArenaUp && g.ShiftWallsNow.Length == 0 && cg.ShiftWallsNow.Length == 0 && g.PushOutOfSolids(mid, 14f).DistanceTo(mid) < 0.01f
                && !RoomFog.Blocked(g.CurrentWorld, new V2(-350f, 250f), new V2(-60f, 250f)),
                "boss arenas: once the arena goes, its shifting walls go with it (host and client)");
            BossArenaEdits.Revert(ai);
        }

        // --- Hub plans: the saved line's fifth field, an old line, the fold, and the wall built while the plan stands
        {
            var id = HubLayoutEdits.Ids().First();
            string name = Layouts.Get(id).Name;
            var d = HubLayoutEdits.Current(id);
            int boxes = d.Boxes.Length;
            var row = new[] { 700, 100, 100, 50, 0, 1000, 1000, 1, 0, 1, 100, 0 };
            d.Shifters = new[] { (int[])row.Clone(), ShiftingWalls.Row(300, 600, 50, 100, ShiftShape.Octagon) };
            string line = HubLayoutEdits.Line(d);
            var old = HubLayoutEdits.Line(HubLayoutEdits.Original(id));
            int n = HubLayoutEdits.Parse(line);
            var now = HubLayoutEdits.Current(id);
            var built = Layouts.Get(id).ShiftWalls;
            string code = "        public const string Data = \"\";";
            var folded = new List<string>();
            string next = LayoutFold.Hubs(code, line + "\n", out string rest, folded);
            Check(line.Split('\t').Length == 5 && old.Split('\t').Length == 4 && n == 1 && now.Shifters.Length == 2 && now.Shifters[0].SequenceEqual(row) && now.Boxes.Length == boxes
                && built.Length == 2 && built[0].Mid.DistanceTo(new V2(750f, 125f)) < 0.01f && ShNear(built[0].SlideDist, 100f)
                && folded.SequenceEqual(new[] { name }) && rest.Length == 0 && next.Contains("700,100,100,50,0,1000,1000,1,0,1,100,0;"),
                "hub plans: shifting walls are saved as the line's fifth field, read back and folded into the code (an old line has four)");
            HubLayoutEdits.Parse(old);
            Check(HubLayoutEdits.Current(id).Shifters.Length == 0 && Layouts.Get(id).ShiftWalls.Length == 0, "hub plans: an old line (four fields) loads with no shifting walls");
            HubLayoutEdits.Parse(line);
            string why = g.DevTestHub(id);
            Run(s, dt, 0.2f);
            var walls = g.ShiftWallsNow;
            V2 at = walls.Length > 0 ? walls[0].PoseAt(g.TrapClock).Mid : V2.Zero;
            V2 pushed = g.PushOutOfSolids(at, 14f);
            Check(why == "" && g.Layout == id && walls.Length == 2 && cg.ShiftWallsNow.Length == 2 && walls[0].Mid.DistanceTo(new V2(750f, 125f)) < 0.01f
                && !ShiftingWalls.Inside(walls[0].CornersAt(g.TrapClock), pushed, 13f),
                "hub plans: a hub plan's shifting walls stand in the hub while it is the floor plan (host and client) and shove (" + walls.Length + " walls)");
            HubLayoutEdits.Revert(id);
            Check(Layouts.Get(id).ShiftWalls.Length == 0, "hub plans: BACK TO CODE takes them off again");
        }
    }
}
