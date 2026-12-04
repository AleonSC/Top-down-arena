using System;
using UnityEngine;

namespace Arena
{
    /// The shifting walls in the editors (Docs/ShiftingWalls.md step 3-4): the motion panel the Cell Editor's wall inspector and the Grid
    /// Core tab share (`DrawShiftPanel`: SHAPE, SIZE, SLIDE, SPIN, MORPH and its stops, BEAT, EASE and OFFSET over a `ShiftingWalls` row),
    /// and the wall on an editor canvas, playing its motion (`DrawShiftOnCanvas`: the pose now, the GHOST of the next one, the slide's
    /// track and its end handle when selected). Preview `CELLED=0 CEDSHIFT=1 [CEDSHIFTAT=<s>] shot.sh x celled`.
    public partial class ArenaApp
    {
        /// The editors' clock for the walls' motion (previews pin it: CEDSHIFTAT).
        public static float? ShiftEdClockPin;
        static float ShiftEdClock => ShiftEdClockPin ?? Time.unscaledTime;

        static readonly string[] ShiftShapeNames = { "RECT", "OCTAGON", "DIAMOND" };
        static readonly string[] ShiftEaseNames = { "LINEAR", "SMOOTH", "SNAP" };
        static readonly int[] ShiftSpinSteps = { 0, 45, 90, 180, 360 };

        /// How many rows `DrawShiftPanel` takes.
        public const int ShiftPanelRows = 8;

        int shiftStop;                              // the MORPH stop the panel edits (0-based)
        string shiftNumId = "", shiftNumText = "";  // the panel's number field being typed in

        /// A number field for the panel: as `CedNum`, its undo step through `push`.
        int ShiftNum(Rect r, string id, int value, int min, int max, Action push)
        {
            string name = "shift:" + id;
            bool typing = shiftNumId == id && GUI.GetNameOfFocusedControl() == name;
            GUI.SetNextControlName(name);
            string s = DkField(r, typing ? shiftNumText : value.ToString(), 5, 11);
            if (GUI.GetNameOfFocusedControl() != name)
                return value;
            if (shiftNumId != id)
            {
                shiftNumId = id;
                push();
            }
            shiftNumText = s;
            return int.TryParse(s, out int v) ? Mathf.Clamp(v, min, max) : value;
        }

        static void ShiftLabel(Rect row, string text) => Ui.Label(new Rect(row.x, row.y, 50f, row.height), text, 9, CrtStyle.Desc, TextAnchor.MiddleLeft, true);

        /// A row of choice keys from x0 to x1; returns the one clicked (-1: none).
        int ShiftKeys(Rect row, float x0, float x1, string[] names, int on, Color ink, int size = 9)
        {
            float w = (x1 - x0 - 3f * (names.Length - 1)) / names.Length;
            int hit = -1;
            for (int i = 0; i < names.Length; i++)
                if (DkToolKey(new Rect(x0 + i * (w + 3f), row.y, w, row.height), names[i], i == on, size, false, ink))
                    hit = i;
            return hit;
        }

        /// A small named number field from x0 to x1 ("w", "ms" ...).
        int ShiftField(Rect row, float x0, float x1, string name, string id, int value, int min, int max, Action push)
        {
            Ui.Label(new Rect(x0, row.y, 18f, row.height), name, 8, CrtStyle.Muted, TextAnchor.MiddleLeft);
            return ShiftNum(new Rect(x0 + 16f, row.y, x1 - x0 - 16f, row.height), id, value, min, max, push);
        }

        /// The motion panel over a shifting wall row, rows `first`.. `first + ShiftPanelRows - 1`; `maxSize` caps W and H, `maxDist` the slide.
        /// Returns the row (a new array when MORPH stops were added or taken off); `push` makes an undo step before a change.
        int[] DrawShiftPanel(Func<int, Rect> Row, int first, int[] row, string id, Action push, int maxSize, int maxDist)
        {
            const int X = ShiftingWalls.X, W = ShiftingWalls.W, H = ShiftingWalls.H;
            var gold = CrtStyle.Gold;
            // SHAPE
            var r = Row(first);
            ShiftLabel(r, "SHAPE");
            int k = ShiftKeys(r, r.x + 52f, r.xMax, ShiftShapeNames, row[ShiftingWalls.Shape], gold);
            if (k >= 0 && k != row[ShiftingWalls.Shape]) { push(); row[ShiftingWalls.Shape] = k; }
            // SIZE
            r = Row(first + 1);
            ShiftLabel(r, "SIZE");
            float mid = r.x + 52f + (r.width - 52f) / 2f;
            int nw = ShiftField(r, r.x + 52f, mid - 3f, "w", id + "w", row[W], 10, maxSize, push);
            int nh = ShiftField(r, mid, r.xMax, "h", id + "h", row[H], 10, maxSize, push);
            if (nw != row[W] || nh != row[H])
            {
                row[X] += (row[W] - nw) / 2;  // (it grows about its middle: the track and the turn stay put)
                row[ShiftingWalls.Y] += (row[H] - nh) / 2;
                row[W] = nw;
                row[H] = nh;
            }
            // SLIDE
            r = Row(first + 2);
            ShiftLabel(r, "SLIDE");
            float keysEnd = r.x + 52f + (r.width - 52f) * 0.7f;
            k = ShiftKeys(r, r.x + 52f, keysEnd, new[] { "OFF", "ACROSS", "UP-DN" }, row[ShiftingWalls.SlideDir], gold, 8);
            if (k >= 0 && k != row[ShiftingWalls.SlideDir])
            {
                push();
                row[ShiftingWalls.SlideDir] = k;
                if (k != 0 && row[ShiftingWalls.SlideDist] == 0)
                    row[ShiftingWalls.SlideDist] = Mathf.Min(100, maxDist);
            }
            if (row[ShiftingWalls.SlideDir] != 0)
                row[ShiftingWalls.SlideDist] = ShiftField(r, keysEnd + 4f, r.xMax, "±", id + "d", row[ShiftingWalls.SlideDist], -maxDist, maxDist, push);
            // SPIN
            r = Row(first + 3);
            ShiftLabel(r, "SPIN");
            int spin = row[ShiftingWalls.Spin], on = Array.IndexOf(ShiftSpinSteps, Mathf.Abs(spin));
            float spinEnd = r.xMax - 40f;
            k = ShiftKeys(r, r.x + 52f, spinEnd, new[] { "OFF", "45", "90", "180", "360" }, on, gold, 8);
            if (k >= 0 && k != on) { push(); row[ShiftingWalls.Spin] = ShiftSpinSteps[k] * (spin < 0 ? -1 : 1); }
            if (row[ShiftingWalls.Spin] != 0 && DkToolKey(new Rect(spinEnd + 3f, r.y, 37f, r.height), spin < 0 ? "CCW" : "CW", false, 8, false, gold))
            {
                push();
                row[ShiftingWalls.Spin] = -row[ShiftingWalls.Spin];
            }
            // MORPH: the stops, + / -, which one the STOP row edits
            r = Row(first + 4);
            ShiftLabel(r, "MORPH");
            int n = ShiftingWalls.StopCount(row);
            bool was = GUI.enabled;
            GUI.enabled = was && n > 0;
            if (DkToolKey(new Rect(r.x + 52f, r.y, 22f, r.height), "-", false, 10, false, gold))
            {
                push();
                var less = new int[row.Length - 3];
                int cut = ShiftingWalls.Stops + Mathf.Clamp(shiftStop, 0, n - 1) * 3;
                Array.Copy(row, 0, less, 0, cut);
                Array.Copy(row, cut + 3, less, cut, row.Length - cut - 3);
                row = less;
                n--;
            }
            GUI.enabled = was && n < ShiftingWalls.MaxStops;
            if (DkToolKey(new Rect(r.x + 76f, r.y, 22f, r.height), "+", false, 10, false, gold))
            {
                push();
                var more = new int[row.Length + 3];
                Array.Copy(row, more, row.Length);
                int side = Mathf.Max(row[W], row[H]);
                more[row.Length] = (row[ShiftingWalls.Shape] + 1) % 3;  // (a new stop: the next shape, square on the longer side)
                more[row.Length + 1] = side;
                more[row.Length + 2] = side;
                row = more;
                shiftStop = n;
                n++;
            }
            GUI.enabled = was;
            shiftStop = Mathf.Clamp(shiftStop, 0, Mathf.Max(0, n - 1));
            if (n == 0)
                Ui.Label(new Rect(r.x + 104f, r.y, r.xMax - r.x - 104f, r.height), "off: + adds a shape to change into", 8, CrtStyle.Muted, TextAnchor.MiddleLeft);
            else
            {
                var names = new string[n];
                for (int i = 0; i < n; i++)
                    names[i] = (i + 1).ToString();
                k = ShiftKeys(r, r.x + 104f, r.xMax, names, shiftStop, gold, 9);
                if (k >= 0)
                    shiftStop = k;
            }
            // STOP n: its shape and size
            r = Row(first + 5);
            if (n > 0)
            {
                int at = ShiftingWalls.Stops + shiftStop * 3;
                ShiftLabel(r, "STOP " + (shiftStop + 1));
                float shapeEnd = r.x + 52f + (r.width - 52f) * 0.42f;
                k = ShiftKeys(r, r.x + 52f, shapeEnd, new[] { "R", "O", "D" }, row[at], gold, 9);
                if (k >= 0 && k != row[at]) { push(); row[at] = k; }
                float m2 = shapeEnd + 4f + (r.xMax - shapeEnd - 4f) / 2f;
                row[at + 1] = ShiftField(r, shapeEnd + 4f, m2 - 3f, "w", id + "s" + shiftStop + "w", row[at + 1], 10, maxSize, push);
                row[at + 2] = ShiftField(r, m2, r.xMax, "h", id + "s" + shiftStop + "h", row[at + 2], 10, maxSize, push);
            }
            else
                Ui.Label(r, "Each beat: a PAUSE, then every switch takes one step.", 8, CrtStyle.Muted, TextAnchor.MiddleLeft, false, true);
            // BEAT: MOVE and PAUSE (ms)
            r = Row(first + 6);
            ShiftLabel(r, "BEAT ms");
            mid = r.x + 52f + (r.width - 52f) / 2f;
            row[ShiftingWalls.MoveMs] = ShiftField(r, r.x + 52f, mid - 3f, "mv", id + "mv", row[ShiftingWalls.MoveMs], 50, 20000, push);
            row[ShiftingWalls.PauseMs] = ShiftField(r, mid, r.xMax, "ps", id + "ps", row[ShiftingWalls.PauseMs], 0, 20000, push);
            // EASE and OFFSET (ms)
            r = Row(first + 7);
            ShiftLabel(r, "EASE");
            float easeEnd = r.x + 52f + (r.width - 52f) * 0.74f;
            k = ShiftKeys(r, r.x + 52f, easeEnd, ShiftEaseNames, row[ShiftingWalls.Ease], gold, 8);
            if (k >= 0 && k != row[ShiftingWalls.Ease]) { push(); row[ShiftingWalls.Ease] = k; }
            row[ShiftingWalls.OffsetMs] = ShiftField(r, easeEnd + 4f, r.xMax, "+", id + "of", row[ShiftingWalls.OffsetMs], 0, 20000, push);
            return row;
        }

        /// A short tag for a row's motion: "SLIDE · SPIN", "STILL OCTAGON" ...
        static string ShiftTag(int[] row)
        {
            var parts = new System.Collections.Generic.List<string>();
            if (row[ShiftingWalls.SlideDir] != 0 && row[ShiftingWalls.SlideDist] != 0) parts.Add("SLIDE");
            if (row[ShiftingWalls.Spin] != 0) parts.Add("SPIN");
            if (ShiftingWalls.StopCount(row) > 0) parts.Add("MORPH");
            return parts.Count == 0 ? "STILL " + ShiftShapeNames[Mathf.Clamp(row[ShiftingWalls.Shape], 0, 2)] : string.Join(" · ", parts.ToArray());
        }

        // --- On a canvas ------------------------------------------------------------------------------------------------------

        readonly Vector2[] shiftPts = new Vector2[8];

        /// A shifting wall row on an editor canvas (`toScreen` takes a frame point to the screen): the pose now at the editors' clock,
        /// filled like the canvas's walls; the GHOST of the next pose in the last 0.6 s of a pause; selected, a gold outline, its track
        /// and the slide's end handle. `floor`: a moving floor's motion (Docs/MovingFloors.md), drawn as floor, not wall: a faint hologram
        /// tint and an edge in its kind's colour (gold PLATFORM, red RETRACTING, amber CRUMBLING), dashed.
        void DrawShiftOnCanvas(Func<float, float, Vector2> toScreen, int[] row, bool selected, float strength, FloorKind? floor = null)
        {
            if (!ShiftingWalls.RowOk(row))
                return;
            var s = ShiftingWalls.InFrame(row);
            float clock = ShiftEdClock;
            if (selected && s.Slides)  // (the track: its middle line from end to end, the handle at the + end)
            {
                V2 a = s.At(0, 0f).Mid, b = s.At(1, 0f).Mid;
                ShiftDots(toScreen(a.X, a.Y), toScreen(b.X, b.Y), CrtStyle.Gold.WithAlpha(0.45f * strength), 2f, 4f, 3f);
                var h = ShiftHandle(row);
                var hp = toScreen(h.X, h.Y);
                Ui.Dot(new Rect(hp.x - 6f, hp.y - 6f, 12f, 12f), CrtStyle.Gold.WithAlpha(strength));
                Ui.Dot(new Rect(hp.x - 9f, hp.y - 9f, 18f, 18f), CrtStyle.Gold.WithAlpha(0.6f * strength), true);
            }
            ShiftScreen(toScreen, s.CornersAt(clock));
            if (floor.HasValue)
            {
                var edge = floor == FloorKind.Retracting ? CrtStyle.Danger : floor == FloorKind.Crumbling ? CrtStyle.Warn : CrtStyle.Gold;
                UiPolyFill(shiftPts, CrtStyle.Ink.WithAlpha(0.22f * strength));
                UiPolyEdge(shiftPts, edge.WithAlpha(strength), selected ? 2.5f : 1.5f, selected ? 0f : 6f, 4f);
            }
            else
            {
                UiPolyFill(shiftPts, CrtStyle.Ink.WithAlpha(0.55f * strength));
                UiPolyEdge(shiftPts, selected ? CrtStyle.Gold.WithAlpha(strength) : CrtStyle.Ink.WithAlpha(strength), selected ? 2f : 1f, 0f, 0f);
            }
            if (s.GhostOn(clock))
            {
                var p = s.PoseAt(clock);
                ShiftScreen(toScreen, ShiftingWalls.Corners(s.NextPose(clock)));
                float g = 1f - p.Wait / ShiftingWalls.GhostLead;
                UiPolyEdge(shiftPts, CrtStyle.Gold.WithAlpha((0.35f + 0.55f * g) * strength), 2f, 7f, 5f);
            }
        }

        void ShiftScreen(Func<float, float, Vector2> toScreen, V2[] q)
        {
            for (int i = 0; i < 8; i++)
                shiftPts[i] = toScreen(q[i].X, q[i].Y);
        }

        /// The slide's end handle in the row's frame: the + end of its track.
        static V2 ShiftHandle(int[] row)
        {
            float mx = row[ShiftingWalls.X] + row[ShiftingWalls.W] / 2f, my = row[ShiftingWalls.Y] + row[ShiftingWalls.H] / 2f, d = row[ShiftingWalls.SlideDist];
            return row[ShiftingWalls.SlideDir] == 1 ? new V2(mx + d, my) : new V2(mx, my + d);
        }

        /// Is a frame point on a row: on its pose now, or on its base box?
        static bool ShiftHit(int[] row, float x, float y)
        {
            if (!ShiftingWalls.RowOk(row))
                return false;
            if (x >= row[0] && x <= row[0] + row[2] && y >= row[1] && y <= row[1] + row[3])
                return true;
            return ShiftingWalls.Contains(ShiftingWalls.InFrame(row).CornersAt(ShiftEdClock), new V2(x, y));
        }

        /// The slide's distance with its handle dragged to frame point (x, y), snapped to `snap`.
        static int ShiftDragDist(int[] row, float x, float y, int snap, int max)
        {
            float mx = row[ShiftingWalls.X] + row[ShiftingWalls.W] / 2f, my = row[ShiftingWalls.Y] + row[ShiftingWalls.H] / 2f;
            float d = row[ShiftingWalls.SlideDir] == 1 ? x - mx : y - my;
            return Mathf.Clamp(Mathf.RoundToInt(d / snap) * snap, -max, max);
        }

        /// A convex polygon filled on the UI with 1.5 px rows.
        static void UiPolyFill(Vector2[] q, Color c)
        {
            float y0 = float.MaxValue, y1 = float.MinValue;
            foreach (var p in q) { y0 = Mathf.Min(y0, p.y); y1 = Mathf.Max(y1, p.y); }
            const float step = 1.5f;
            for (float y = y0; y < y1; y += step)
            {
                float lo = float.MaxValue, hi = float.MinValue, yy = y + step * 0.5f;
                for (int i = 0; i < q.Length; i++)
                {
                    Vector2 a = q[i], b = q[(i + 1) % q.Length];
                    if ((a.y <= yy && b.y > yy) || (b.y <= yy && a.y > yy))
                    {
                        float x = a.x + (yy - a.y) / (b.y - a.y) * (b.x - a.x);
                        lo = Mathf.Min(lo, x);
                        hi = Mathf.Max(hi, x);
                    }
                }
                if (hi > lo)
                    Ui.Fill(new Rect(lo, y, hi - lo, Mathf.Min(step, y1 - y)), c);
            }
        }

        /// A polygon's edge on the UI as small squares: solid (dash 0) or dashed.
        static void UiPolyEdge(Vector2[] q, Color c, float width, float dash, float gap)
        {
            for (int i = 0; i < q.Length; i++)
                ShiftDots(q[i], q[(i + 1) % q.Length], c, width, dash, gap);
        }

        static void ShiftDots(Vector2 a, Vector2 b, Color c, float width, float dash, float gap)
        {
            float len = (b - a).magnitude;
            if (len < 0.5f)
                return;
            float step = Mathf.Max(0.75f, width * 0.6f);
            for (float d = 0f; d <= len; d += step)
            {
                if (dash > 0f && d % (dash + gap) > dash)
                    continue;
                var p = a + (b - a) * (d / len);
                Ui.Fill(new Rect(p.x - width * 0.5f, p.y - width * 0.5f, width, width), c);
            }
        }
    }
}
