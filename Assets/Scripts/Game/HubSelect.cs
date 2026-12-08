using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The ARENAS tab's SELECT tool on a Hunt Hub plan (`DrawHubCanvas`, HubEditorUi.cs), as the core's and arenas' plans have it
    /// (ArenaSelect.cs): a click or a dragged box picks walls, crates, pillars and shifting walls (Shift adds), a drag moves the pick
    /// a floor square at a time, Delete, the arrows, Ctrl+C / X / V / D / A work on it; a white ring shows what a click would pick
    /// up; a grab that moves nothing adds no UNDO step; Escape cancels a drag, then lets the pick go.
    public partial class ArenaApp
    {
        readonly List<int> hubPick = new List<int>();  // the picked parts (`HubKey`: its kind and its index)
        bool hubBoxing;                                 // a pick box being dragged, hubBoxFrom to hubBoxTo (hub px)
        Vector2 hubBoxFrom, hubBoxTo;
        bool hubGroupMove;                              // the pick being dragged from hubGroupGrab, as the plan was in hubGroupOrig
        Vector2 hubGroupGrab;
        HubLayoutData hubGroupOrig;
        HubLayoutData hubPending;                       // the plan as a grab began: an UNDO step once the grab changed something
        HubLayoutData hubClip;                          // Ctrl+C: the copied parts
        Vector2 hubMouse = new Vector2(Game.Width / 2f, Game.Height / 2f);  // the mouse on the plan, hub px (Ctrl+V pastes there)

        Rect hubCanvasOn;                               // where the hub's plan was last drawn (screen), for the input check
        Rect HubCanvasOn => hubCanvasOn;
        Rect CedListTrack => cedListTrack;

        const string HubPickHelp = " picked. Drag to move, Ctrl+C copy, Ctrl+X cut, Ctrl+D duplicate, Delete.";

        static int HubKey(int kind, int idx) => kind << 16 | idx;
        static int HubKind(int key) => key >> 16;
        static int HubIdx(int key) => key & 0xffff;
        static int HubCount(HubLayoutData d, int kind) => kind == 0 ? d.Boxes.Length : kind == 1 ? d.Crates.Length : kind == 2 ? d.Pillars.Length : d.Shifters.Length;

        /// A part's box: x, y, w, h (a shifting wall's is its base box).
        static float[] HubPartBox(HubLayoutData d, int kind, int idx)
        {
            if (kind == 0) return d.Boxes[idx];
            if (kind == 1) return new[] { d.Crates[idx][0] - HubCrate / 2f, d.Crates[idx][1] - HubCrate / 2f, HubCrate, HubCrate };
            if (kind == 2) { var p = d.Pillars[idx]; return new[] { p[0] - p[2], p[1] - p[2], p[2] * 2f, p[2] * 2f }; }
            var s = d.Shifters[idx];
            return new float[] { s[ShiftingWalls.X], s[ShiftingWalls.Y], s[ShiftingWalls.W], s[ShiftingWalls.H] };
        }

        /// A part put (dx, dy) from where it is in `from` (the plan as the move began).
        static void HubPartMove(HubLayoutData d, HubLayoutData from, int kind, int idx, float dx, float dy)
        {
            if (kind == 3)
            {
                d.Shifters[idx][ShiftingWalls.X] = from.Shifters[idx][ShiftingWalls.X] + (int)dx;
                d.Shifters[idx][ShiftingWalls.Y] = from.Shifters[idx][ShiftingWalls.Y] + (int)dy;
                return;
            }
            float[] to = kind == 0 ? d.Boxes[idx] : kind == 1 ? d.Crates[idx] : d.Pillars[idx], was = kind == 0 ? from.Boxes[idx] : kind == 1 ? from.Crates[idx] : from.Pillars[idx];
            to[0] = was[0] + dx;
            to[1] = was[1] + dy;
        }

        /// The picked parts' bounds: x0, y0, x1, y1.
        static float[] HubPickBounds(HubLayoutData d, List<int> pick)
        {
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            foreach (int key in pick)
            {
                var b = HubPartBox(d, HubKind(key), HubIdx(key));
                x0 = Mathf.Min(x0, b[0]); y0 = Mathf.Min(y0, b[1]); x1 = Mathf.Max(x1, b[0] + b[2]); y1 = Mathf.Max(y1, b[1] + b[3]);
            }
            return new[] { x0, y0, x1, y1 };
        }

        /// (dx, dy) cut down so the pick (bounds `b`) stays on the hub's floor, still whole squares.
        static void HubClampMove(float[] b, ref int dx, ref int dy)
        {
            while (dx < 0 && b[0] + dx < 0f) dx += HubSnap;
            while (dx > 0 && b[2] + dx > Game.Width) dx -= HubSnap;
            while (dy < 0 && b[1] + dy < 0f) dy += HubSnap;
            while (dy > 0 && b[3] + dy > Game.Height) dy -= HubSnap;
        }

        static List<int> HubAllKeys(HubLayoutData d)
        {
            var all = new List<int>();
            for (int kind = 0; kind < 4; kind++)
                for (int i = 0; i < HubCount(d, kind); i++)
                    all.Add(HubKey(kind, i));
            return all;
        }

        void HubTrimPick(HubLayoutData d) => hubPick.RemoveAll(key => HubIdx(key) >= HubCount(d, HubKind(key)));

        /// A drag in progress on the hub's plan.
        bool HubDragOn => hubDragging || hubMoveKind >= 0 || hubShiftHandle || hubBoxing || hubGroupMove;

        void HubClearPick()
        {
            hubPick.Clear();
            hubBoxing = false;
            hubGroupMove = false;
        }

        /// A grab starts: UNDO gets a step only if it changes the plan (`HubCommitGrab`, on mouse up).
        void HubGrab()
        {
            HubCommitGrab();
            hubPending = HubLayoutEdits.Clone(HubData());
        }

        void HubCommitGrab()
        {
            if (hubPending == null)
                return;
            var was = hubPending;
            hubPending = null;
            if (was.Id != hubId || HubLayoutEdits.Line(was) == HubLayoutEdits.Line(HubData()))
                return;
            var now = HubData();
            hubWork[(int)hubId] = was;  // (the step is the plan as it was)
            HubPush();
            hubWork[(int)hubId] = now;
        }

        /// Escape mid-drag: the drag is dropped, parts being moved go back.
        void HubCancelDrag()
        {
            if (hubPending != null && hubPending.Id == hubId)
                hubWork[(int)hubId] = hubPending;
            else if ((hubMoveKind >= 0 || hubShiftHandle) && hubUndo.Count > 0)  // (the other tools' grabs push their step as they start)
            {
                hubWork[(int)hubId] = hubUndo[hubUndo.Count - 1];
                hubUndo.RemoveAt(hubUndo.Count - 1);
            }
            hubPending = null;
            hubDragging = false; hubMoveKind = -1; hubShiftHandle = false; hubBoxing = false; hubGroupMove = false;
            hubNote = "Drag cancelled.";
        }

        /// SELECT's mouse on the hub's plan, before the tools' own; true when it took the event.
        bool HubSelMouse(HubLayoutData d, float lx, float ly, bool over)
        {
            var e = Event.current;
            if (e.type == EventType.MouseDown && over && GUI.enabled && e.button == 0)
            {
                bool hit = HubPartAt(d, lx, ly, out int kind, out int idx);
                int key = HubKey(kind, idx);
                if (hit && e.shift)
                {
                    if (!hubPick.Remove(key)) hubPick.Add(key);  // Shift: in or out of the pick
                    return true;
                }
                if (hit)
                {
                    if (!hubPick.Contains(key))
                    {
                        hubPick.Clear();
                        hubPick.Add(key);
                    }
                    HubGrab();  // the pick follows the mouse, a square at a time
                    hubGroupMove = true;
                    hubGroupGrab = new Vector2(lx, ly);
                    hubGroupOrig = HubLayoutEdits.Clone(d);
                    return true;
                }
                if (!e.shift)
                    hubPick.Clear();
                hubBoxing = true;  // empty floor: a box picks everything it touches
                hubBoxFrom = hubBoxTo = new Vector2(lx, ly);
                return true;
            }
            if (hubBoxing && (e.type == EventType.MouseDrag || e.type == EventType.MouseUp))
            {
                hubBoxTo = new Vector2(Mathf.Clamp(lx, 0f, Game.Width), Mathf.Clamp(ly, 0f, Game.Height));
                if (e.type == EventType.MouseUp)
                {
                    hubBoxing = false;
                    float x0 = Mathf.Min(hubBoxFrom.x, hubBoxTo.x), x1 = Mathf.Max(hubBoxFrom.x, hubBoxTo.x), y0 = Mathf.Min(hubBoxFrom.y, hubBoxTo.y), y1 = Mathf.Max(hubBoxFrom.y, hubBoxTo.y);
                    if (x1 - x0 > HubSnap / 4f || y1 - y0 > HubSnap / 4f)
                        foreach (int key in HubAllKeys(d))
                        {
                            var b = HubPartBox(d, HubKind(key), HubIdx(key));
                            if (!hubPick.Contains(key) && b[0] < x1 && b[0] + b[2] > x0 && b[1] < y1 && b[1] + b[3] > y0)
                                hubPick.Add(key);
                        }
                    if (hubPick.Count > 0)
                        hubNote = hubPick.Count + HubPickHelp;
                }
                return true;
            }
            if (hubGroupMove && (e.type == EventType.MouseDrag || e.type == EventType.MouseUp))
            {
                int dx = Mathf.RoundToInt((lx - hubGroupGrab.x) / HubSnap) * HubSnap, dy = Mathf.RoundToInt((ly - hubGroupGrab.y) / HubSnap) * HubSnap;
                HubTrimPick(d);
                if (hubGroupOrig != null && HubAllKeys(hubGroupOrig).Count == HubAllKeys(d).Count)
                {
                    HubClampMove(HubPickBounds(hubGroupOrig, hubPick), ref dx, ref dy);
                    foreach (int key in hubPick)
                        HubPartMove(d, hubGroupOrig, HubKind(key), HubIdx(key), dx, dy);
                }
                if (e.type == EventType.MouseUp)
                {
                    hubGroupMove = false;
                    HubCommitGrab();
                }
                return true;
            }
            return false;
        }

        /// The pick's keys on a hub plan; true when one was taken.
        bool HubSelKeys(Event e)
        {
            bool ctrl = e.control || e.command;
            var k = e.keyCode;
            var d = HubData();
            HubTrimPick(d);
            if (k == KeyCode.Escape)
            {
                if (HubDragOn) { HubCancelDrag(); return true; }
                if (hubPick.Count > 0) { HubClearPick(); return true; }
                return false;
            }
            if (ctrl && k == KeyCode.A)
            {
                ArSetTool(CoreTool.Select);
                hubPick.Clear();
                hubPick.AddRange(HubAllKeys(d));
                hubNote = hubPick.Count == 0 ? "Nothing to pick." : hubPick.Count + HubPickHelp;
                return true;
            }
            if (ctrl && k == KeyCode.V)
            {
                if (hubClip == null) return true;
                var b = HubPickBounds(hubClip, HubAllKeys(hubClip));
                int dx = Mathf.RoundToInt((hubMouse.x - (b[0] + b[2]) / 2f) / HubSnap) * HubSnap, dy = Mathf.RoundToInt((hubMouse.y - (b[1] + b[3]) / 2f) / HubSnap) * HubSnap;
                HubAddCopies(d, hubClip, dx, dy, "Pasted");
                return true;
            }
            if (hubPick.Count == 0)
                return false;
            if (ctrl && (k == KeyCode.C || k == KeyCode.X))
            {
                hubClip = HubPicked(d);
                hubNote = (k == KeyCode.X ? "Cut " : "Copied ") + hubPick.Count + " parts. Ctrl+V pastes at the mouse.";
                if (k == KeyCode.X) HubDeletePick(d);
                return true;
            }
            if (ctrl && k == KeyCode.D)
            {
                bool right = HubPickBounds(d, hubPick)[2] + HubSnap <= Game.Width;
                HubAddCopies(d, HubPicked(d), right ? HubSnap : 0, right ? 0 : HubSnap, "Duplicated");
                return true;
            }
            if (ctrl)
                return false;
            if (k == KeyCode.Delete || k == KeyCode.Backspace) { HubDeletePick(d); return true; }
            int nx = k == KeyCode.LeftArrow ? -1 : k == KeyCode.RightArrow ? 1 : 0, ny = k == KeyCode.UpArrow ? -1 : k == KeyCode.DownArrow ? 1 : 0;
            if (nx != 0 || ny != 0)
            {
                int dx = nx * HubSnap, dy = ny * HubSnap;
                HubClampMove(HubPickBounds(d, hubPick), ref dx, ref dy);
                if (dx != 0 || dy != 0)
                {
                    HubPush();
                    var from = HubLayoutEdits.Clone(d);
                    foreach (int key in hubPick)
                        HubPartMove(d, from, HubKind(key), HubIdx(key), dx, dy);
                }
                return true;
            }
            return false;
        }

        /// The picked parts alone, as a plan of their own (copies).
        HubLayoutData HubPicked(HubLayoutData d)
        {
            var c = HubLayoutEdits.Clone(d);
            Func<int, int, bool> In = (kind, i) => hubPick.Contains(HubKey(kind, i));
            c.Boxes = HubKeep(c.Boxes, i => In(0, i));
            c.Crates = HubKeep(c.Crates, i => In(1, i));
            c.Pillars = HubKeep(c.Pillars, i => In(2, i));
            c.Shifters = HubKeep(c.Shifters, i => In(3, i));
            return c;
        }

        static T[] HubKeep<T>(T[] a, Func<int, bool> keep)
        {
            var r = new List<T>();
            for (int i = 0; i < a.Length; i++)
                if (keep(i)) r.Add(a[i]);
            return r.ToArray();
        }

        void HubDeletePick(HubLayoutData d)
        {
            HubPush();
            Func<int, int, bool> Out = (kind, i) => !hubPick.Contains(HubKey(kind, i));
            d.Boxes = HubKeep(d.Boxes, i => Out(0, i));
            d.Crates = HubKeep(d.Crates, i => Out(1, i));
            d.Pillars = HubKeep(d.Pillars, i => Out(2, i));
            d.Shifters = HubKeep(d.Shifters, i => Out(3, i));
            HubClearPick();
            hubShiftSel = -1;
        }

        /// Copies of `src`'s parts moved by (dx, dy) (kept on the floor) go on the plan and become the pick, with SELECT on.
        void HubAddCopies(HubLayoutData d, HubLayoutData src, int dx, int dy, string what)
        {
            var keys = HubAllKeys(src);
            if (keys.Count == 0)
                return;
            HubClampMove(HubPickBounds(src, keys), ref dx, ref dy);
            HubPush();
            var c = HubLayoutEdits.Clone(src);
            foreach (int key in keys)
                HubPartMove(c, src, HubKind(key), HubIdx(key), dx, dy);
            hubPick.Clear();
            for (int kind = 0; kind < 4; kind++)
                for (int i = 0; i < HubCount(c, kind); i++)
                    hubPick.Add(HubKey(kind, HubCount(d, kind) + i));
            foreach (var b in c.Boxes) d.Boxes = HubAdd(d.Boxes, b);
            foreach (var b in c.Crates) d.Crates = HubAdd(d.Crates, b);
            foreach (var b in c.Pillars) d.Pillars = HubAdd(d.Pillars, b);
            foreach (var b in c.Shifters) d.Shifters = HubAdd(d.Shifters, b);
            ArSetTool(CoreTool.Select);
            hubNote = what + " " + keys.Count + " part" + (keys.Count == 1 ? "" : "s") + " (SELECT is on to move " + (keys.Count == 1 ? "it" : "them") + "). Ctrl+Z undoes.";
        }

        /// The pick ringed in gold, the box being dragged, and the white ring round what a click would pick up or erase.
        void HubDrawPick(Func<float, float, float, float, Rect> At, HubLayoutData d, float lx, float ly, bool over, bool shift)
        {
            HubTrimPick(d);
            foreach (int key in hubPick)
            {
                var b = HubPartBox(d, HubKind(key), HubIdx(key));
                CrtKit.Frame(At(b[0] - 4f, b[1] - 4f, b[2] + 8f, b[3] + 8f), 2f, CrtStyle.Gold);
            }
            if (hubBoxing)
            {
                var r = At(Mathf.Min(hubBoxFrom.x, hubBoxTo.x), Mathf.Min(hubBoxFrom.y, hubBoxTo.y), Mathf.Abs(hubBoxTo.x - hubBoxFrom.x), Mathf.Abs(hubBoxTo.y - hubBoxFrom.y));
                Ui.Fill(r, CrtStyle.Gold.WithAlpha(0.08f));
                CrtKit.Dashed(r, 1f, CrtStyle.Gold);
            }
            if (!over || HubDragOn || !GUI.enabled || cedPop != CedPop.None || !HubPartAt(d, lx, ly, out int kind, out int idx))
                return;
            bool erase = hubTool == HubTool.Erase;
            bool grabs = hubTool == HubTool.Select || erase || kind == 1 || kind == 2 || (!shift && (kind == 0 ? hubTool == HubTool.Wall : hubTool == HubTool.Shift));
            if (!grabs)
                return;
            var hb = HubPartBox(d, kind, idx);
            CrtKit.Frame(At(hb[0] - 2f, hb[1] - 2f, hb[2] + 4f, hb[3] + 4f), 1f, (erase ? CrtStyle.Danger : Color.white).WithAlpha(0.85f));
        }
    }
}
