using System;
using System.Collections.Generic;

namespace Arena
{
    /// A shifting wall's base shape (Docs/ShiftingWalls.md): all three are one 8-corner box with cut corners, so any morphs into any other.
    public enum ShiftShape : byte { Rect, Octagon, Diamond }

    /// How a shifting wall's move eases: LINEAR, SMOOTH (slow in and out), SNAP (fast off, settling in).
    public enum ShiftEase : byte { Linear, Smooth, Snap }

    /// A shape's half sizes and its cut corners (the chamfer, along each side).
    public struct ShiftForm
    {
        public float HW, HH, Ch;
        public static ShiftForm Lerp(ShiftForm a, ShiftForm b, float f) => new ShiftForm { HW = MathX.Lerp(a.HW, b.HW, f), HH = MathX.Lerp(a.HH, b.HH, f), Ch = MathX.Lerp(a.Ch, b.Ch, f) };
    }

    /// Where a shifting wall is at one moment: its middle, its turn (radians, clockwise on screen), its shape; whether it is moving now,
    /// how long until its next move (0 while moving) and which beat it is in.
    public struct ShiftPose
    {
        public V2 Mid;
        public float Rot;
        public ShiftForm Form;
        public bool Moving;
        public float Wait;
        public int Beat;
    }

    /// One shifting wall in the world (Docs/ShiftingWalls.md): a base shape plus any mix of SLIDE (to the other end of its track each
    /// beat), SPIN (one STEP about its middle) and MORPH (into its next stop), on one beat (PAUSE, then MOVE). Its pose is a pure function
    /// of `Game.TrapClock`, so every machine sees the same wall with nothing sent. Kept apart from `Solid`: the static walls, their grids
    /// and the steering corner graph never see it.
    public sealed class ShiftWall
    {
        public V2 Mid;              // the track's middle (the base pose's middle with no slide)
        public ShiftShape Shape;
        public float W, H;          // the base shape's size (world px)
        public float Move = 1f, Pause = 1f, Offset;  // seconds
        public ShiftEase Ease = ShiftEase.Smooth;
        public int SlideDir;        // 0 none, 1 across, 2 up-down
        public float SlideDist;     // the track runs this far either side of Mid (signed: which end it starts at)
        public float SpinStep;      // degrees a beat (0 none; minus turns the other way)
        public ShiftShape[] Stops = new ShiftShape[0];  // MORPH: up to 4 more shapes, then back to the base
        public float[] StopW = new float[0], StopH = new float[0];

        /// How far from Mid any pose can reach (a cheap first test).
        public float Reach;

        /// A wired door (Wiring.cs, Docs/Wiring.md): a leaf on a hinge whose pose comes from how far open it is, not the clock.
        /// `DoorChannel` its wire (-1: none, it stays shut; 0: not a door); `DoorOpen` 0 shut to 1 open, eased by each game
        /// (`Game.TickWiring`); `DoorHeld` how long it stays open after its wire goes off.
        public int DoorChannel;
        public V2 Hinge;
        public float DoorAng, DoorLen, DoorThick, DoorOpen, DoorHeld;
        public int DoorSwing = 1;
        public bool IsDoor => DoorChannel != 0;

        /// The door `open` of the way open: the leaf turned about its hinge.
        public ShiftPose DoorPose(float open)
        {
            float rot = DoorAng + DoorSwing * MathX.Clamp01(open) * Wiring.SwingAngle;
            return new ShiftPose
            {
                Mid = Hinge + V2.FromAngle(rot) * (DoorLen / 2f), Rot = rot,
                Form = new ShiftForm { HW = DoorLen / 2f, HH = DoorThick / 2f }, Wait = 1e9f,
                Moving = open > 0.001f && open < 0.999f,
            };
        }

        public bool Slides => SlideDir != 0 && SlideDist != 0f;
        public bool Spins => SpinStep != 0f;
        public bool Morphs => Stops.Length > 0;
        /// A wall with no property switched on stands still.
        public bool Moves => Slides || Spins || Morphs;

        /// The beat's length.
        public float Beat => Math.Max(0.05f, Move + Pause);

        public void Finish()
        {
            float far = Half(Form(Shape, W, H));
            for (int i = 0; i < Stops.Length; i++)
                far = Math.Max(far, Half(Form(Stops[i], StopW[i], StopH[i])));
            Reach = far + (Slides ? Math.Abs(SlideDist) : 0f);
        }

        static float Half(ShiftForm f) => (float)Math.Sqrt(f.HW * f.HW + f.HH * f.HH);

        /// A shape's form at W x H (OCTAGON: corners cut 0.586 of the shorter half, a near-regular octagon; DIAMOND: 1.1 times the size,
        /// cut all the way, so its sides still meet the box's).
        public static ShiftForm Form(ShiftShape shape, float w, float h)
        {
            float hw = w / 2f, hh = h / 2f, m = Math.Min(hw, hh);
            switch (shape)
            {
                case ShiftShape.Octagon: return new ShiftForm { HW = hw, HH = hh, Ch = m * 0.586f };
                case ShiftShape.Diamond: return new ShiftForm { HW = hw * 1.1f, HH = hh * 1.1f, Ch = m * 1.1f };
                default: return new ShiftForm { HW = hw, HH = hh, Ch = 0f };
            }
        }

        public static float Eased(ShiftEase e, float u)
        {
            u = MathX.Clamp01(u);
            switch (e)
            {
                case ShiftEase.Linear: return u;
                case ShiftEase.Snap: return 1f - (1f - u) * (1f - u) * (1f - u);
                default: return u * u * (3f - 2f * u);
            }
        }

        /// The form of morph stop k (0 the base), cycling.
        ShiftForm FormOf(int k)
        {
            int n = Stops.Length + 1;
            k = ((k % n) + n) % n;
            return k == 0 ? Form(Shape, W, H) : Form(Stops[k - 1], StopW[k - 1], StopH[k - 1]);
        }

        /// The pose f of the way through beat `beat` (beat k goes from stop k to stop k + 1).
        public ShiftPose At(int beat, float f)
        {
            var p = new ShiftPose { Mid = Mid, Beat = beat };
            if (Slides)
            {
                float a = (beat & 1) == 0 ? -1f : 1f;
                float s = MathX.Lerp(a, -a, f) * SlideDist;
                p.Mid = SlideDir == 1 ? new V2(Mid.X + s, Mid.Y) : new V2(Mid.X, Mid.Y + s);
            }
            if (Spins)
                p.Rot = (float)(((beat % 720) + f) * SpinStep * Math.PI / 180.0);  // (a whole number of turns every 720 beats of any step: keeps the angle small)
            p.Form = Morphs ? ShiftForm.Lerp(FormOf(beat), FormOf(beat + 1), f) : Form(Shape, W, H);
            return p;
        }

        /// The pose at this clock: each beat is PAUSE, then MOVE; OFFSET staggers walls that share a timing.
        public ShiftPose PoseAt(float clock)
        {
            if (IsDoor)
                return DoorPose(DoorOpen);
            if (!Moves)
            {
                var still = At(0, 0f);
                still.Wait = 1e9f;
                return still;
            }
            double seg = Beat, loc = Math.Max(0.0, (double)clock + Offset);
            int beat = (int)Math.Floor(loc / seg);
            float u = (float)(loc - beat * seg);
            bool moving = u >= Pause;
            float f = moving ? Eased(Ease, Move > 0f ? (u - Pause) / Move : 1f) : 0f;
            var p = At(beat, f);
            p.Moving = moving;
            p.Wait = moving ? 0f : Pause - u;
            return p;
        }

        /// The pose the wall moves to next (the end of the coming or current move): the GHOST outline.
        public ShiftPose NextPose(float clock)
        {
            if (IsDoor)
                return DoorPose(DoorOpen);
            var now = PoseAt(clock);
            return At(now.Beat + 1, 0f);
        }

        /// Is the GHOST up: the last `ShiftingWalls.GhostLead` s of a pause.
        public bool GhostOn(float clock)
        {
            if (!Moves)
                return false;
            var p = PoseAt(clock);
            return !p.Moving && p.Wait <= ShiftingWalls.GhostLead;
        }

        float polyClock = float.NaN, polyOpen = -1f;
        readonly V2[] poly = new V2[8];
        bool polyMoving;

        /// The 8 corners at this clock (kept until the clock moves on; don't hold on to the array).
        public V2[] CornersAt(float clock)
        {
            if (clock != polyClock || IsDoor && DoorOpen != polyOpen)
            {
                polyOpen = DoorOpen;
                var p = PoseAt(clock);
                ShiftingWalls.Corners(p, poly);
                polyMoving = p.Moving;
                polyClock = clock;
            }
            return poly;
        }

        /// Moving now (after `CornersAt` for the same clock: the cached pose's).
        public bool MovingAt(float clock)
        {
            CornersAt(clock);
            return polyMoving;
        }

        /// Could something of radius r at p touch the wall in any pose?
        public bool Near(V2 p, float r) => p.CloserThan(Mid, Reach + r + 1f);
    }

    /// Shifting walls (Docs/ShiftingWalls.md): the rows in the cell and core plans, the world list built from the rooms (`For`), and the
    /// 8-corner maths (`Corners`, `PushOut`, `Inside`, `SegBlocks`).
    public static class ShiftingWalls
    {
        /// The pinned rule: a moving wall that pins a player or enemy against another wall deals this and pops them to free floor.
        public const float PinDamage = 15f;
        /// The GHOST: the dashed gold outline of the next pose shows this long before each move.
        public const float GhostLead = 0.6f;
        /// Up to this many MORPH stops after the base.
        public const int MaxStops = 4;

        /// A row (`CellLayout.Shifters`; a core piece of kind `CoreLayouts.Shifter` is the same after its kind): the base box x, y, w, h (its
        /// top-left corner and size, like a wall; the track's middle is the box's), shape (a `ShiftShape`), move, pause (ms), ease (a
        /// `ShiftEase`), offset (ms), slide dir (0 none, 1 across, 2 up-down), slide distance (either side of the middle, signed), spin step
        /// (degrees a beat, 0 none), then the MORPH stops as shape, w, h triples.
        public const int X = 0, Y = 1, W = 2, H = 3, Shape = 4, MoveMs = 5, PauseMs = 6, Ease = 7, OffsetMs = 8, SlideDir = 9, SlideDist = 10, Spin = 11, Stops = 12;
        public const int RowLen = 12;

        /// A new still wall's row.
        public static int[] Row(int x, int y, int w, int h, ShiftShape shape = ShiftShape.Rect)
            => new[] { x, y, w, h, (int)shape, 1000, 1000, (int)ShiftEase.Smooth, 0, 0, 0, 0 };

        /// The MORPH stops in a row.
        public static int StopCount(int[] row) => Math.Max(0, Math.Min(MaxStops, (row.Length - RowLen) / 3));

        /// Is a row a good length (12, plus 3 a stop)?
        public static bool RowOk(int[] row) => row != null && row.Length >= RowLen && (row.Length - RowLen) % 3 == 0 && StopCount(row) * 3 + RowLen == row.Length;

        /// Does the row move at all (any property switched on)?
        public static bool RowMoves(int[] row) => (row[SlideDir] != 0 && row[SlideDist] != 0) || row[Spin] != 0 || StopCount(row) > 0;

        /// A row as a wall in the world: `toWorld` takes a frame point to the world, `scale` frame px to world px.
        public static ShiftWall Of(int[] row, Func<float, float, V2> toWorld, float scale)
        {
            int n = StopCount(row);
            var s = new ShiftWall
            {
                Mid = toWorld(row[X] + row[W] / 2f, row[Y] + row[H] / 2f),
                Shape = (ShiftShape)Math.Min(2, Math.Max(0, row[Shape])),
                W = row[W] * scale, H = row[H] * scale,
                Move = Math.Max(0.05f, row[MoveMs] / 1000f), Pause = Math.Max(0f, row[PauseMs] / 1000f), Offset = row[OffsetMs] / 1000f,
                Ease = (ShiftEase)Math.Min(2, Math.Max(0, row[Ease])),
                SlideDir = row[SlideDir] == 1 || row[SlideDir] == 2 ? row[SlideDir] : 0, SlideDist = row[SlideDist] * scale,
                SpinStep = row[Spin],
                Stops = new ShiftShape[n], StopW = new float[n], StopH = new float[n],
            };
            for (int i = 0; i < n; i++)
            {
                int at = Stops + i * 3;
                s.Stops[i] = (ShiftShape)Math.Min(2, Math.Max(0, row[at]));
                s.StopW[i] = row[at + 1] * scale;
                s.StopH[i] = row[at + 2] * scale;
            }
            s.Finish();
            return s;
        }

        /// A row in the design frame itself (the Cell Editor's canvas: frame px).
        public static ShiftWall InFrame(int[] row) => Of(row, (x, y) => new V2(x, y), 1f);

        /// A row turned k quarter turns clockwise in a frame `size` wide ((x, y) to (size - y, x)): the box turns, an across slide goes
        /// up-down and an up-down one across the other way, the stops' sizes swap; a spin stays as it is.
        public static int[] Turned(int[] row, int k, int size)
        {
            var r = (int[])row.Clone();
            for (int t = 0; t < (k & 3); t++)
            {
                int x = r[X], y = r[Y], w = r[W], h = r[H];
                r[X] = size - (y + h); r[Y] = x; r[W] = h; r[H] = w;
                if (r[SlideDir] == 1) r[SlideDir] = 2;
                else if (r[SlideDir] == 2) { r[SlideDir] = 1; r[SlideDist] = -r[SlideDist]; }
                for (int i = 0; i < StopCount(r); i++)
                {
                    int at = Stops + i * 3, sw = r[at + 1];
                    r[at + 1] = r[at + 2];
                    r[at + 2] = sw;
                }
            }
            return r;
        }

        /// A row flipped left to right in a frame `size` wide: an across slide and a spin go the other way.
        public static int[] Mirrored(int[] row, int size)
        {
            var r = (int[])row.Clone();
            r[X] = size - (row[X] + row[W]);
            if (r[SlideDir] == 1) r[SlideDist] = -r[SlideDist];
            r[Spin] = -r[Spin];
            return r;
        }

        /// A row whose box was already mapped (`boxed`), with its slide, spin and stops following the map `f` (a move, quarter turn or
        /// flip of the frame, CellGen.Map): an axis the map turns onto the other one swaps across / up-down (the sign as the map takes
        /// it) and the stops' sizes; `flip` (a mirror) turns the spin the other way.
        public static int[] MapRow(int[] boxed, Func<int, int, int[]> f, bool flip)
        {
            var r = (int[])boxed.Clone();
            var o = f(0, 0);
            var ax = f(100, 0);
            int ex = ax[0] - o[0], ey = ax[1] - o[1];
            bool swap = Math.Abs(ey) > Math.Abs(ex);  // (the x axis goes up-down)
            if (r[SlideDir] != 0)
            {
                var along = r[SlideDir] == 1 ? ax : f(0, 100);
                int dx = along[0] - o[0], dy = along[1] - o[1];
                bool across = Math.Abs(dx) >= Math.Abs(dy);
                r[SlideDir] = across ? 1 : 2;
                r[SlideDist] = Signed(r[SlideDist], across ? dx : dy);
            }
            if (flip)
                r[Spin] = -r[Spin];
            if (swap)
                for (int i = 0; i < StopCount(r); i++)
                {
                    int at = Stops + i * 3, sw = r[at + 1];
                    r[at + 1] = r[at + 2];
                    r[at + 2] = sw;
                }
            return r;
        }

        static int Signed(int dist, int axis) => axis < 0 ? -dist : dist;

        /// The world's shifting walls (built with the world: `Expansion.Build`): every grid cell's rows (`CellLayout.Shifters`, turned
        /// and mirrored with the cell) and the core plan's.
        public static void AddCell(List<ShiftWall> to, ExpansionRoom r, Dictionary<long, CellLayouts.CellPlan> plans)
        {
            foreach (var o in CellLayouts.CellOrigins(r))
            {
                CellLayouts.CellOf(o.X + 1, o.Y + 1, out int cx, out int cy);
                if (!CellLayouts.TryPlan(plans, cx, cy, out var plan))
                    continue;
                var t = CellLayouts.TurnedOf(plan);
                if (t.Shifters == null)
                    continue;
                foreach (var row in t.Shifters)
                    if (RowOk(row))
                        to.Add(Of(row, (x, y) => CellLayouts.ToWorld(o, x, y), CellLayouts.Scale));
            }
        }

        public static void AddCore(List<ShiftWall> to, CoreLayoutId id)
        {
            foreach (var p in CoreLayouts.Expanded(id))
                if (p[0] == CoreLayouts.Shifter)
                {
                    var row = CoreLayouts.ShifterRow(p);
                    if (RowOk(row))
                        to.Add(Of(row, CoreLayouts.ToWorld, CoreLayouts.FrameToWorld));
                }
        }

        /// The poses a wall passes through (the Cell Editor's checks): two rounds of every stop, each move in steps.
        public static List<V2[]> Sweep(ShiftWall s)
        {
            var list = new List<V2[]>();
            int beats = s.Moves ? 2 * (s.Stops.Length + 1) * (s.Spins ? Math.Max(1, (int)Math.Ceiling(360f / Math.Abs(s.SpinStep))) : 1) : 1;
            beats = Math.Min(beats, 32);
            for (int b = 0; b < beats; b++)
                for (int k = 0; k < (s.Moves ? 4 : 1); k++)
                    list.Add(Corners(s.At(b, k / 4f)));
            return list;
        }

        /// The box round every pose a row sweeps through, in its frame: x0, y0, x1, y1 (the Grid Core's and boss arenas' checks).
        public static int[] SweepBox(int[] row)
        {
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            foreach (var q in Sweep(InFrame(row)))
                foreach (var c in q)
                {
                    x0 = Math.Min(x0, c.X); y0 = Math.Min(y0, c.Y); x1 = Math.Max(x1, c.X); y1 = Math.Max(y1, c.Y);
                }
            return new[] { (int)Math.Floor(x0), (int)Math.Floor(y0), (int)Math.Ceiling(x1), (int)Math.Ceiling(y1) };
        }

        /// What a cell's shifting wall sweeps over that it shouldn't (null: fine): a door lane, or out of the cell (`l`: the cell it's in).
        public static string SweepProblem(int[] row, CellLayout l)
        {
            var s = InFrame(row);
            int C = CellLayouts.Cell;
            foreach (var q in Sweep(s))
            {
                foreach (var p in q)
                    if (p.X < -1f || p.Y < -1f || p.X > C + 1f || p.Y > C + 1f)
                        return "swings out of the cell";
                foreach (var lane in new[] { new V2(300f, 25f), new V2(300f, 575f), new V2(25f, 300f), new V2(575f, 300f) })
                    if (Inside(q, lane, 40f))
                        return "sweeps over a door lane";
            }
            return null;
        }

        // --- The 8-corner maths ----------------------------------------------------------------------

        /// A pose's 8 corners, clockwise on screen from the top edge's left end.
        public static void Corners(ShiftPose p, V2[] into)
        {
            float hw = p.Form.HW, hh = p.Form.HH, c = Math.Max(0f, Math.Min(p.Form.Ch, Math.Min(hw, hh)));
            float co = (float)Math.Cos(p.Rot), si = (float)Math.Sin(p.Rot);
            Put(into, 0, -hw + c, -hh, p, co, si);
            Put(into, 1, hw - c, -hh, p, co, si);
            Put(into, 2, hw, -hh + c, p, co, si);
            Put(into, 3, hw, hh - c, p, co, si);
            Put(into, 4, hw - c, hh, p, co, si);
            Put(into, 5, -hw + c, hh, p, co, si);
            Put(into, 6, -hw, hh - c, p, co, si);
            Put(into, 7, -hw, -hh + c, p, co, si);
        }

        public static V2[] Corners(ShiftPose p)
        {
            var a = new V2[8];
            Corners(p, a);
            return a;
        }

        static void Put(V2[] into, int i, float x, float y, ShiftPose p, float co, float si)
            => into[i] = new V2(p.Mid.X + x * co - y * si, p.Mid.Y + x * si + y * co);

        /// Is p inside the polygon (clockwise or not; a convex one)?
        public static bool Contains(V2[] q, V2 p)
        {
            int sign = 0;
            for (int i = 0; i < q.Length; i++)
            {
                V2 a = q[i], b = q[(i + 1) % q.Length];
                float ex = b.X - a.X, ey = b.Y - a.Y;
                if (ex * ex + ey * ey < 1e-6f)
                    continue;
                float cr = ex * (p.Y - a.Y) - ey * (p.X - a.X);
                int s = cr > 0f ? 1 : cr < 0f ? -1 : 0;
                if (s == 0)
                    continue;
                if (sign == 0)
                    sign = s;
                else if (s != sign)
                    return false;
            }
            return true;
        }

        /// The nearest point of the polygon's edge to p.
        public static V2 NearestEdge(V2[] q, V2 p)
        {
            float best = float.MaxValue;
            V2 at = p;
            for (int i = 0; i < q.Length; i++)
            {
                V2 a = q[i], b = q[(i + 1) % q.Length];
                float ex = b.X - a.X, ey = b.Y - a.Y, l2 = ex * ex + ey * ey;
                float u = l2 < 1e-6f ? 0f : MathX.Clamp01(((p.X - a.X) * ex + (p.Y - a.Y) * ey) / l2);
                var c = new V2(a.X + ex * u, a.Y + ey * u);
                float d = c.DistanceSq(p);
                if (d < best) { best = d; at = c; }
            }
            return at;
        }

        /// How deep a circle of radius r at p is in the polygon (0: clear; more than r: its middle is inside).
        public static float Depth(V2[] q, V2 p, float r)
        {
            var e = NearestEdge(q, p);
            float d = e.DistanceTo(p);
            if (Contains(q, p))
                return d + r;
            return d < r ? r - d : 0f;
        }

        /// Does a circle of radius r at p touch the polygon?
        public static bool Inside(V2[] q, V2 p, float r) => Depth(q, p, r) > 0f;

        /// A circle of radius r at p moved just out of the polygon (the mockup's `push`: out through the nearest edge).
        public static V2 PushOut(V2[] q, V2 p, float r)
        {
            var e = NearestEdge(q, p);
            float d = e.DistanceTo(p);
            if (Contains(q, p))
            {
                if (d < 1e-3f)
                {
                    V2 mid = Middle(q), out1 = e - mid;
                    return e + (out1.LengthSq > 1e-6f ? out1.Normalized() : new V2(1f, 0f)) * r;
                }
                return p + (e - p) / d * (d + r);
            }
            if (d < r)
                return d > 1e-3f ? e + (p - e) / d * r : p;
            return p;
        }

        public static V2 Middle(V2[] q)
        {
            V2 s = V2.Zero;
            for (int i = 0; i < q.Length; i++)
                s += q[i];
            return s / q.Length;
        }

        /// Does the segment a-b cross the polygon (or start or end in it)?
        public static bool SegBlocks(V2[] q, V2 a, V2 b)
        {
            if (Contains(q, a) || Contains(q, b))
                return true;
            for (int i = 0; i < q.Length; i++)
                if (Cross(a, b, q[i], q[(i + 1) % q.Length]))
                    return true;
            return false;
        }

        static bool Cross(V2 a, V2 b, V2 c, V2 d)
        {
            float d1 = Side(c, d, a), d2 = Side(c, d, b), d3 = Side(a, b, c), d4 = Side(a, b, d);
            return ((d1 > 0f && d2 < 0f) || (d1 < 0f && d2 > 0f)) && ((d3 > 0f && d4 < 0f) || (d3 < 0f && d4 > 0f));
        }

        static float Side(V2 a, V2 b, V2 p) => (b.X - a.X) * (p.Y - a.Y) - (b.Y - a.Y) * (p.X - a.X);

        /// Does any wall at this clock stand between a and b (sight: `RoomFog.Blocked`)?
        public static bool Blocks(ShiftWall[] walls, float clock, V2 a, V2 b)
        {
            for (int i = 0; i < walls.Length; i++)
            {
                var s = walls[i];
                if (s.Mid.DistanceToSegment(a, b) > s.Reach + 1f)
                    continue;
                if (SegBlocks(s.CornersAt(clock), a, b))
                    return true;
            }
            return false;
        }
    }

    public sealed partial class World
    {
        /// The shifting walls (Docs/ShiftingWalls.md, `ShiftingWalls.AddCell`/`AddCore`), built with the world; their clock
        /// (`Game.TrapClock`), set every tick by `Game.SyncShiftClock`, is what sight (`RoomFog.Blocked`) asks them at.
        public ShiftWall[] Shifts = new ShiftWall[0];
        public float ShiftClock;
        /// The floor plan's shifting walls standing in this world now (a boss arena's or the hub plan's: `Game.PlanShiftsNow`), set every
        /// tick by `Game.SyncShiftClock` with the clock, for sight.
        public ShiftWall[] PlanShifts = new ShiftWall[0];
    }

    public partial class LayoutDef
    {
        /// A hub plan's shifting walls (the Hunt Hub tab, HubLayoutEdits.cs): rows as `CellLayout.Shifters`, in hub px.
        public int[][] Shifters = new int[0][];
        ShiftWall[] shiftWalls;
        int[][] shiftWallsOf;

        /// The plan's shifting walls in the world (the hub's px are the world's), built once per list.
        public ShiftWall[] ShiftWalls
        {
            get
            {
                if (shiftWalls == null || shiftWallsOf != Shifters)
                {
                    var list = new List<ShiftWall>();
                    foreach (var row in Shifters ?? new int[0][])
                        if (ShiftingWalls.RowOk(row))
                            list.Add(ShiftingWalls.InFrame(row));
                    shiftWalls = list.ToArray();
                    shiftWallsOf = Shifters;
                }
                return shiftWalls;
            }
        }
    }

    public partial class Game
    {
        static readonly ShiftWall[] noShifts = new ShiftWall[0];

        /// The floor plan's shifting walls standing now: a boss arena's while it is up (BossArenaGame.cs), else the hub plan's
        /// (the Hunt Hub tab) while it stands in the hub (as `ActiveLayout` has it: not under a Grid run's core plan).
        public ShiftWall[] PlanShiftsNow
        {
            get
            {
                if (DrillOn && Training.Drills[Drill].Key == "wallkick")
                    return noShifts;
                if (BossArenaOn)
                    return ArenaPlan.Shifts;
                if (Layout == LayoutId.Open || !ModeRules.Extras || ShowcaseMode)
                    return noShifts;
                if (RoomsOn)
                {
                    var w = CurrentWorld;
                    if (w == null || w.GridCore)
                        return noShifts;
                }
                return Layouts.Get(Layout).ShiftWalls;
            }
        }

        ShiftWall[] shiftJoinA, shiftJoinB, shiftJoined;

        /// The shifting walls that count now: a Grid run's built rooms and core plan, plus the floor plan's (`PlanShiftsNow`: a boss
        /// arena's, or the hub plan's).
        public ShiftWall[] ShiftWallsNow
        {
            get
            {
                var plan = PlanShiftsNow;
                ShiftWall[] built = noShifts;
                if (ExpandingOn && RoomsOn)
                {
                    var w = CurrentWorld;
                    if (w != null)
                        built = w.Shifts;
                }
                if (plan.Length == 0)
                    return built;
                if (built.Length == 0)
                    return plan;
                if (shiftJoinA != built || shiftJoinB != plan)
                {
                    shiftJoined = new ShiftWall[built.Length + plan.Length];
                    built.CopyTo(shiftJoined, 0);
                    plan.CopyTo(shiftJoined, built.Length);
                    shiftJoinA = built;
                    shiftJoinB = plan;
                }
                return shiftJoined;
            }
        }

        /// Every game, every tick: the world's shifting walls keep the traps' clock, and the floor plan's walls standing now go with
        /// them (for sight, which asks the world).
        void SyncShiftClock()
        {
            var w = CurrentWorld;
            if (w == null)
                return;
            w.PlanShifts = PlanShiftsNow;
            if (w.Shifts.Length > 0 || w.PlanShifts.Length > 0)
                w.ShiftClock = TrapClock;
        }

        /// Moves something of radius r out of every shifting wall (from PushOutOfSolids, before the static walls: a wall that moves
        /// into you shoves you; a static one behind you shoves you back, and the pinned rule takes over: `TickShiftWalls`).
        V2 PushOutOfShiftWalls(V2 pos, float r)
        {
            var walls = ShiftWallsNow;
            if (walls.Length == 0)
                return pos;
            float t = TrapClock;
            for (int i = 0; i < walls.Length; i++)
                if (walls[i].Near(pos, r))
                    pos = ShiftingWalls.PushOut(walls[i].CornersAt(t), pos, r);
            return pos;
        }

        /// Is something of radius r at pos in a shifting wall (only moving ones with `movingOnly`)?
        public bool InShiftWall(V2 pos, float r, bool movingOnly = false)
        {
            var walls = ShiftWallsNow;
            float t = TrapClock;
            for (int i = 0; i < walls.Length; i++)
                if (walls[i].Near(pos, r) && ShiftingWalls.Inside(walls[i].CornersAt(t), pos, r) && (!movingOnly || walls[i].MovingAt(t)))
                    return true;
            return false;
        }

        readonly V2[] shiftBotSoon = new V2[8];

        /// Bots (BotBrain's step scoring, Docs/ShiftingWalls.md step 5): a step into where a moving wall is now or will be in 0.4 s
        /// is danger, so a bot keeps out of its sweep and doesn't get pinned.
        public float ShiftDanger(V2 p, float hitR)
        {
            var walls = ShiftWallsNow;
            float t = TrapClock;
            for (int i = 0; i < walls.Length; i++)
            {
                var w = walls[i];
                if (!w.Moves || !w.Near(p, hitR + 40f))
                    continue;
                if (ShiftingWalls.Inside(w.CornersAt(t), p, hitR))
                    return 3f;
                ShiftingWalls.Corners(w.PoseAt(t + 0.4f), shiftBotSoon);
                if (ShiftingWalls.Inside(shiftBotSoon, p, hitR + 10f))
                    return 2f;
            }
            return 0f;
        }

        /// Shifting walls stop every shot, as the static walls do (from SolidStops: sparks on the wall).
        bool ShiftWallStops(Bullet b)
        {
            var walls = ShiftWallsNow;
            if (walls.Length == 0)
                return false;
            float t = TrapClock;
            for (int i = 0; i < walls.Length; i++)
                if (walls[i].Near(b.Pos, b.Radius) && ShiftingWalls.Inside(walls[i].CornersAt(t), b.Pos, b.Radius))
                {
                    AddFx(FxKind.Ring, b.Pos, Defs.BulletColor(b.Kind), 7f, 0.18f);  // a spark on the wall
                    return true;
                }
            return false;
        }

        readonly Dictionary<int, float> shiftPinCd = new Dictionary<int, float>();
        readonly List<int> shiftPinKeys = new List<int>();

        /// How many times the pinned rule fired this run (tests).
        public int ShiftPins;

        /// Host, every tick: a still enemy is shoved by a moving wall too; anyone a moving wall pins against another wall (still in it after
        /// every push) takes `ShiftingWalls.PinDamage` and pops to the nearest free floor (players by `MovePlayer`, so their screens follow).
        void TickShiftWalls(float dt)
        {
            if (!IsHost)
                return;
            if (shiftPinCd.Count > 0)
            {
                shiftPinKeys.Clear();
                shiftPinKeys.AddRange(shiftPinCd.Keys);
                foreach (int k in shiftPinKeys)
                    if ((shiftPinCd[k] -= dt) <= 0f)
                        shiftPinCd.Remove(k);
            }
            var walls = ShiftWallsNow;
            if (walls.Length == 0 || !LayoutOn)
                return;
            foreach (var p in Players.Values)
            {
                float r = p.Def.HitR + PropPad;
                if (!InShiftWall(p.Pos, r * 0.5f, true))
                    continue;
                V2 kept = PushOutOfSolids(p.Pos, r);
                if (!InShiftWall(kept, r * 0.5f, true))
                    continue;  // (the push frees them: the walker's own move does it on its machine)
                if (shiftPinCd.ContainsKey(p.Id))
                    continue;
                shiftPinCd[p.Id] = 0.5f;
                ShiftPins++;
                if (Hittable(p))
                    Damage(p, ShiftingWalls.PinDamage, "Shifting wall");
                MovePlayer(p, ShiftPopSpot(kept, r));
            }
            foreach (var e in Enemies.Values)
            {
                if (e.Def.IsBoss || IsSpawning(e) || e.Hp <= 0f)
                    continue;
                float r = e.Radius * 0.8f;
                bool near = false;
                for (int i = 0; i < walls.Length && !near; i++)
                    near = walls[i].Near(e.Pos, r);
                if (!near || !InShiftWall(e.Pos, r))
                    continue;
                e.Pos = PushOutOfSolids(e.Pos, r);  // (a still or sleeping enemy is shoved too: their walk only pushes while they move)
                if (!InShiftWall(e.Pos, r * 0.5f, true))
                    continue;
                int key = e.Id | (1 << 30);
                if (shiftPinCd.ContainsKey(key))
                    continue;
                shiftPinCd[key] = 0.5f;
                ShiftPins++;
                e.Pos = ShiftPopSpot(e.Pos, r);
                HurtEnemy(e, ShiftingWalls.PinDamage, 0);
            }
        }

        /// The nearest free floor to `from` for a body of radius r: inside a room, clear of every wall, shifting wall (now and in its next
        /// pose) and pit. Rings outward, 16 px apart; `from` itself if nothing is found.
        V2 ShiftPopSpot(V2 from, float r)
        {
            var w = CurrentWorld;
            var walls = ShiftWallsNow;
            float t = TrapClock;
            for (int ring = 1; ring <= 24; ring++)
            {
                float rad = ring * 16f;
                int n = 8 + ring * 2;
                for (int k = 0; k < n; k++)
                {
                    float a = (k + 0.5f * (ring & 1)) * MathX.Tau / n;
                    V2 at = from + V2.FromAngle(a) * rad;
                    if (w != null && w != World.Single && !w.Areas[w.AreaAt(at)].Contains(at, -r))
                        continue;
                    if (PushOutOfSolids(at, r).FartherThan(at, 0.5f) || PitAt(at, r) >= 0)
                        continue;
                    bool clear = true;
                    for (int i = 0; i < walls.Length && clear; i++)
                        if (walls[i].Near(at, r + 8f))
                            clear = !ShiftingWalls.Inside(walls[i].CornersAt(t), at, r + 8f) && !ShiftingWalls.Inside(ShiftingWalls.Corners(walls[i].NextPose(t)), at, r + 8f);
                    if (clear)
                        return at;
                }
            }
            return from;
        }
    }
}
