using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The ARENAS tab's SELECT tool, layers and view on the core's and a boss arena's canvas (`DrawCoreCanvas`, CoreEditorUi.cs),
    /// as the CELLS tab has them: a click or a dragged box picks pieces (Shift adds), a drag moves the pick, Delete, the arrows,
    /// Ctrl+C / X / V / D / A work on it; VIEW hides layers; the wheel zooms the core's canvas and the middle button pans it; a white
    /// ring shows what a click would pick up; a grab that moves nothing adds no UNDO step; Escape cancels a drag. The hub's plan
    /// has its own SELECT (HubSelect.cs).
    public partial class ArenaApp
    {
        readonly List<int> corePick = new List<int>();   // the picked pieces (indices in the plan's pieces)
        bool coreBoxing;                                  // a pick box being dragged, coreBoxFrom to coreBoxTo (frame units)
        Vector2 coreBoxFrom, coreBoxTo;
        bool coreGroupMove;                               // the pick being dragged from coreGroupGrab, as the pieces were in coreGroupOrig
        Vector2 coreGroupGrab;
        int[][] coreGroupOrig;
        int[][] corePending;                              // the pieces as a grab began: an UNDO step once the grab changed something
        int[][] coreClip;                                 // Ctrl+C: the copied pieces
        bool coreClipArena;                               // ...from a boss arena (its units aren't the core's: pasted only into one)
        Vector2 coreMouse;                                // the mouse on the canvas, frame units (Ctrl+V pastes there)
        int coreHidden;                                   // the hidden layers (bits of CoreLayer)
        float coreZoom = 1f;                              // the core canvas's zoom and its view's corner (frame units, from the area's)
        Vector2 corePan, corePanGrab, corePanFrom;
        bool corePanning;
        Rect coreCanvasOn;                                // where the plan's canvas was last drawn (screen), and its px per frame unit unzoomed
        float coreCanvasK;

        /// Where the canvases were last drawn, for the input check (Tools/Preview/cedcheck.sh turns frame points into clicks).
        Rect CedCanvasOn => cedCanvasOn;
        Rect CoreCanvasOn => coreCanvasOn;
        float CoreCanvasK => coreCanvasK;

        enum CoreLayer { Walls, Props, Traps, Pits, Chests, Enemies }
        static readonly string[] CoreLayerNames = { "WALLS", "PILLARS + CRATES", "TRAPS", "PITS + FLOORS", "CHESTS", "ENEMIES" };

        static CoreLayer CoreLayerOf(int[] p) => p[0] == CoreLayouts.Wall || p[0] == CoreLayouts.Shifter ? CoreLayer.Walls
            : p[0] == CoreLayouts.Pillar || p[0] == CoreLayouts.Crate || p[0] == CoreLayouts.Heavy ? CoreLayer.Props
            : p[0] == CoreLayouts.Trap ? CoreLayer.Traps
            : p[0] == CoreLayouts.Chest ? CoreLayer.Chests
            : p[0] == CoreLayouts.Enemy ? CoreLayer.Enemies : CoreLayer.Pits;

        bool CoreShown(int[] p) => (coreHidden & (1 << (int)CoreLayerOf(p))) == 0;

        /// A drag in progress on the core's or an arena's canvas.
        bool CoreDragOn => coreDragging || coreMoveIdx >= 0 || coreShiftHandle || coreBoxing || coreGroupMove || corePanning;

        /// A grab starts: UNDO gets a step only if it changes the plan (`CoreCommitGrab`, on mouse up).
        void CoreGrab(int[][] pieces)
        {
            CoreCommitGrab();
            corePending = CoreLayoutEdits.CopyOf(pieces);
        }

        void CoreCommitGrab()
        {
            if (corePending == null)
                return;
            var was = corePending;
            corePending = null;
            var now = CorePieces();
            if (CoreLayoutEdits.Line("", was) == CoreLayoutEdits.Line("", now))
                return;
            CoreSetPieces(was);  // (the step is the plan as it was)
            CorePush();
            CoreSetPieces(now);
        }

        /// Escape mid-drag: the drag is dropped, a piece being moved goes back.
        void CoreCancelDrag()
        {
            if (corePending != null)
            {
                CoreSetPieces(corePending);
                corePending = null;
            }
            coreDragging = false; coreMoveIdx = -1; coreShiftHandle = false; coreBoxing = false; coreGroupMove = false; corePanning = false;
            ArNote = "Drag cancelled.";
        }

        void CoreClearPick()
        {
            corePick.Clear();
            coreBoxing = false;
            coreGroupMove = false;
        }

        /// The picked pieces' bounds: x0, y0, x1, y1.
        float[] CorePickBounds(int[][] pieces, List<int> pick)
        {
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            foreach (int i in pick)
            {
                var b = CoreBox(pieces[i]);
                x0 = Mathf.Min(x0, b[0]); y0 = Mathf.Min(y0, b[1]); x1 = Mathf.Max(x1, b[0] + b[2]); y1 = Mathf.Max(y1, b[1] + b[3]);
            }
            return new[] { x0, y0, x1, y1 };
        }

        /// The step a pick moves by: a square, half with THIN on (walls stay on their grid, crates on their squares' middles).
        int CorePickStep => coreThin ? CoreSnap / 2 : CoreSnap;

        /// (dx, dy) cut down so the pick (bounds `b`) stays inside the area, still a whole number of steps.
        void CoreClampMove(float[] b, Rect area, ref int dx, ref int dy)
        {
            int g = CorePickStep;
            while (dx < 0 && b[0] + dx < area.x) dx += g;
            while (dx > 0 && b[2] + dx > area.xMax) dx -= g;
            while (dy < 0 && b[1] + dy < area.y) dy += g;
            while (dy > 0 && b[3] + dy > area.yMax) dy -= g;
        }

        /// SELECT's mouse on the canvas, before the tools' own; true when it took the event.
        bool CoreSelMouse(int[][] pieces, float lx, float ly, bool over, Rect area)
        {
            var e = Event.current;
            int g = CorePickStep;
            if (e.type == EventType.MouseDown && over && GUI.enabled && e.button == 0)
            {
                int hit = CorePieceAt(pieces, lx, ly, coreHidden);
                if (hit >= 0 && e.shift)
                {
                    if (!corePick.Remove(hit)) corePick.Add(hit);  // Shift: in or out of the pick
                    return true;
                }
                if (hit >= 0)
                {
                    if (!corePick.Contains(hit))
                    {
                        corePick.Clear();
                        corePick.Add(hit);
                    }
                    CoreGrab(pieces);  // the pick follows the mouse, a step at a time
                    coreGroupMove = true;
                    coreGroupGrab = new Vector2(lx, ly);
                    coreGroupOrig = CoreLayoutEdits.CopyOf(pieces);
                    return true;
                }
                if (!e.shift)
                    corePick.Clear();
                coreBoxing = true;  // empty floor: a box picks everything it touches
                coreBoxFrom = coreBoxTo = new Vector2(lx, ly);
                return true;
            }
            if (coreBoxing && (e.type == EventType.MouseDrag || e.type == EventType.MouseUp))
            {
                coreBoxTo = new Vector2(Mathf.Clamp(lx, area.x, area.xMax), Mathf.Clamp(ly, area.y, area.yMax));
                if (e.type == EventType.MouseUp)
                {
                    coreBoxing = false;
                    float x0 = Mathf.Min(coreBoxFrom.x, coreBoxTo.x), x1 = Mathf.Max(coreBoxFrom.x, coreBoxTo.x), y0 = Mathf.Min(coreBoxFrom.y, coreBoxTo.y), y1 = Mathf.Max(coreBoxFrom.y, coreBoxTo.y);
                    if (x1 - x0 > g / 4f || y1 - y0 > g / 4f)
                        for (int i = 0; i < pieces.Length; i++)
                        {
                            var b = CoreBox(pieces[i]);
                            if (CoreShown(pieces[i]) && !corePick.Contains(i) && b[0] < x1 && b[0] + b[2] > x0 && b[1] < y1 && b[1] + b[3] > y0)
                                corePick.Add(i);
                        }
                    if (corePick.Count > 0)
                        ArNote = corePick.Count + " picked. Drag to move, Ctrl+C copy, Ctrl+X cut, Ctrl+D duplicate, Delete.";
                }
                return true;
            }
            if (coreGroupMove && (e.type == EventType.MouseDrag || e.type == EventType.MouseUp))
            {
                int dx = Mathf.RoundToInt((lx - coreGroupGrab.x) / g) * g, dy = Mathf.RoundToInt((ly - coreGroupGrab.y) / g) * g;
                if (coreGroupOrig != null && coreGroupOrig.Length == pieces.Length)
                {
                    CoreClampMove(CorePickBounds(coreGroupOrig, corePick), area, ref dx, ref dy);
                    foreach (int i in corePick)
                        CoreMovePiece(pieces[i], coreGroupOrig[i], dx, dy, area);
                }
                if (e.type == EventType.MouseUp)
                    coreGroupMove = false;
                return true;
            }
            return false;
        }

        /// The pick's keys on the ARENAS tab (the core's and arenas' plans); true when one was taken.
        bool CoreSelKeys(Event e)
        {
            bool ctrl = e.control || e.command;
            var k = e.keyCode;
            var pieces = CorePieces();
            var area = coreDrawArea;
            corePick.RemoveAll(i => i < 0 || i >= pieces.Length);
            if (k == KeyCode.Escape)
            {
                if (CoreDragOn) { CoreCancelDrag(); return true; }
                if (corePick.Count > 0) { CoreClearPick(); return true; }
                return false;
            }
            if (k == KeyCode.Home && !ctrl) { coreZoom = 1f; corePan = Vector2.zero; return true; }
            if (ctrl && k == KeyCode.A)
            {
                ArSetTool(CoreTool.Select);
                corePick.Clear();
                for (int i = 0; i < pieces.Length; i++)
                    if (CoreShown(pieces[i])) corePick.Add(i);
                ArNote = corePick.Count == 0 ? "Nothing to pick." : corePick.Count + " picked. Drag to move, Ctrl+C copy, Ctrl+X cut, Ctrl+D duplicate, Delete.";
                return true;
            }
            if (ctrl && k == KeyCode.V)
            {
                if (coreClip == null || coreClip.Length == 0) return true;
                if (coreClipArena != coreOnArena)
                {
                    ArNote = "That was copied from " + (coreClipArena ? "a boss arena" : "a core plan") + ": its squares are a different size, so it pastes only into one.";
                    return true;
                }
                var all = new List<int>();
                for (int i = 0; i < coreClip.Length; i++) all.Add(i);
                var b = CorePickBounds(coreClip, all);
                int g = CorePickStep;
                int dx = Mathf.RoundToInt((coreMouse.x - (b[0] + b[2]) / 2f) / g) * g, dy = Mathf.RoundToInt((coreMouse.y - (b[1] + b[3]) / 2f) / g) * g;
                CoreAddCopies(pieces, coreClip, dx, dy, area, "Pasted");
                return true;
            }
            if (corePick.Count == 0)
                return false;
            if (ctrl && (k == KeyCode.C || k == KeyCode.X))
            {
                coreClip = corePick.ConvertAll(i => (int[])pieces[i].Clone()).ToArray();
                coreClipArena = coreOnArena;
                ArNote = (k == KeyCode.X ? "Cut " : "Copied ") + coreClip.Length + " pieces. Ctrl+V pastes at the mouse.";
                if (k == KeyCode.X) CoreDeletePick(pieces);
                return true;
            }
            if (ctrl && k == KeyCode.D)
            {
                var b = CorePickBounds(pieces, corePick);
                int g = CorePickStep;
                bool right = b[2] + g <= area.xMax;
                CoreAddCopies(pieces, corePick.ConvertAll(i => (int[])pieces[i].Clone()).ToArray(), right ? g : 0, right ? 0 : g, area, "Duplicated");
                return true;
            }
            if (ctrl)
                return false;
            if (k == KeyCode.Delete || k == KeyCode.Backspace) { CoreDeletePick(pieces); return true; }
            int nx = k == KeyCode.LeftArrow ? -1 : k == KeyCode.RightArrow ? 1 : 0, ny = k == KeyCode.UpArrow ? -1 : k == KeyCode.DownArrow ? 1 : 0;
            if (nx != 0 || ny != 0)
            {
                int dx = nx * CorePickStep, dy = ny * CorePickStep;
                CoreClampMove(CorePickBounds(pieces, corePick), area, ref dx, ref dy);
                if (dx != 0 || dy != 0)
                {
                    CorePush();
                    foreach (int i in corePick)
                        CoreMovePiece(pieces[i], (int[])pieces[i].Clone(), dx, dy, area);
                }
                return true;
            }
            return false;
        }

        void CoreDeletePick(int[][] pieces)
        {
            CorePush();
            var keep = new List<int[]>();
            for (int i = 0; i < pieces.Length; i++)
                if (!corePick.Contains(i)) keep.Add(pieces[i]);
            CoreSetPieces(keep.ToArray());
            CoreClearPick();
            coreEnemySel = -1;
            coreShiftSel = -1;
        }

        /// Copies of `src` moved by (dx, dy) (kept inside the area) go on the plan and become the pick, with SELECT on.
        void CoreAddCopies(int[][] pieces, int[][] src, int dx, int dy, Rect area, string what)
        {
            var all = new List<int>();
            for (int i = 0; i < src.Length; i++) all.Add(i);
            CoreClampMove(CorePickBounds(src, all), area, ref dx, ref dy);
            CorePush();
            var l = new List<int[]>(pieces);
            corePick.Clear();
            foreach (var p in src)
            {
                var c = (int[])p.Clone();
                CoreMovePiece(c, p, dx, dy, area);
                corePick.Add(l.Count);
                l.Add(c);
            }
            CoreSetPieces(l.ToArray());
            ArSetTool(CoreTool.Select);
            ArNote = what + " " + src.Length + " piece" + (src.Length == 1 ? "" : "s") + " (SELECT is on to move " + (src.Length == 1 ? "it" : "them") + "). Ctrl+Z undoes.";
        }

        /// The pick ringed in gold, the box being dragged, and the white ring round what a click would pick up.
        void CoreDrawPick(Func<float, float, float, float, Rect> At, int[][] pieces, float lx, float ly, bool over, bool shift)
        {
            corePick.RemoveAll(i => i < 0 || i >= pieces.Length);
            foreach (int i in corePick)
            {
                var b = CoreBox(pieces[i]);
                CrtKit.Frame(At(b[0] - 4f, b[1] - 4f, b[2] + 8f, b[3] + 8f), 2f, CrtStyle.Gold);
            }
            if (coreBoxing)
            {
                var r = At(Mathf.Min(coreBoxFrom.x, coreBoxTo.x), Mathf.Min(coreBoxFrom.y, coreBoxTo.y), Mathf.Abs(coreBoxTo.x - coreBoxFrom.x), Mathf.Abs(coreBoxTo.y - coreBoxFrom.y));
                Ui.Fill(r, CrtStyle.Gold.WithAlpha(0.08f));
                CrtKit.Dashed(r, 1f, CrtStyle.Gold);
            }
            if (!over || CoreDragOn || !GUI.enabled || cedPop != CedPop.None)
                return;
            int hit = CorePieceAt(pieces, lx, ly, coreHidden);
            if (hit < 0)
                return;
            bool erase = coreTool == CoreTool.Erase;
            bool grabs = coreTool == CoreTool.Select || erase || !CoreArea(pieces[hit]) || (CoreToolOf(pieces[hit]) == coreTool && !shift);
            if (!grabs)
                return;
            var hb = CoreBox(pieces[hit]);
            CrtKit.Frame(At(hb[0] - 2f, hb[1] - 2f, hb[2] + 4f, hb[3] + 4f), 1f, (erase ? CrtStyle.Danger : Color.white).WithAlpha(0.85f));
        }

        /// VIEW on the ARENAS bar: the core's and arenas' layers, each with how many pieces it holds.
        void DrawArViewKey(Rect key)
        {
            var pieces = CorePieces();
            int[] counts = new int[CoreLayerNames.Length];
            foreach (var p in pieces) counts[(int)CoreLayerOf(p)]++;
            var layers = new List<CedItem>();
            int hidden = 0;
            for (int i = 0; i < CoreLayerNames.Length; i++)
            {
                int bit = 1 << i;
                if ((coreHidden & bit) != 0) hidden++;
                layers.Add(new CedItem { Name = CoreLayerNames[i], Hint = ((coreHidden & bit) == 0 ? "" : "hidden  ") + counts[i], On = (coreHidden & bit) == 0, Stay = true, Do = () => { coreHidden ^= bit; CoreClearPick(); } });
            }
            DrawCedPopKey(key, CedPop.View, hidden > 0 ? "VIEW " + (CoreLayerNames.Length - hidden) + "/" + CoreLayerNames.Length : "VIEW", hidden > 0 ? CrtStyle.Warn : (Color?)null, layers, false, 190f, "LAYERS");
        }

        int cedEscFrame = -9;  // the frame `CedEsc` took Escape: the same press, coming as a key event after it, does nothing more

        /// The Escape key event of a press `CedEsc` already took (one press is one step back).
        bool CedEscTaken(Event e) => e.keyCode == KeyCode.Escape && Time.frameCount - cedEscFrame <= 1;

        int arDirtyGen = -1;
        bool arDirty;

        /// Any hub plan, core plan or boss arena changed since its save (SAVE lit): asked once per cache generation (`CedGen`), not on
        /// every GUI event.
        bool ArAnyDirty()
        {
            int gen = CedGen();
            if (gen != arDirtyGen)
            {
                arDirtyGen = gen;
                arDirty = HubAnyDirty || CoreAnyDirty || ArenaAnyDirty;
            }
            return arDirty;
        }

        /// Escape in the Cell Editor (the screen's `OnEsc`): an open popover shuts, a drag is cancelled, a pick is let go; only then
        /// does Escape close the editor.
        bool CedEsc()
        {
            cedEscFrame = Time.frameCount;
            if (cedPop != CedPop.None)
            {
                cedPop = CedPop.None;
                return true;
            }
            if (cedTab == 0)
            {
                if (CedDragOn) { CedCancelDrag(); return true; }
                if (cedBoxes.Count > 0 || cedSelKind != CedThing.None) { cedBoxes.Clear(); CedSelect(CedThing.None, -1); return true; }
            }
            else if (cedTab == 2 && arKind == 0)
            {
                if (HubDragOn) { HubCancelDrag(); return true; }
                if (hubPick.Count > 0) { HubClearPick(); return true; }
            }
            else if (cedTab == 2 && arKind != 0 && !ArNoCore)
            {
                bool was = coreOnArena;
                coreOnArena = arKind == 2;
                try
                {
                    if (CoreDragOn) { CoreCancelDrag(); return true; }
                    if (corePick.Count > 0) { CoreClearPick(); return true; }
                }
                finally { coreOnArena = was; }
            }
            return false;
        }
    }
}
