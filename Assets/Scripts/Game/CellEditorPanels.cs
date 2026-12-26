using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Cell Editor's CELLS tab around the canvas (owner Dec 2 rework, Docs/Mockups/cell-editor-rework.html): the layout list (grouped
    /// Open / Room-like / Mine, thumbnails, search, NEW / DUPLICATE / DELETE), the tool tiles (BUILD, ROLLED SLOTS, SET; icon and hotkey
    /// each), the inspector (the selected thing's exact numbers, or the tool's options), THIS LAYOUT (name, middle chest), the action keys
    /// (UNDO / REDO / CLEAR / REVERT, TEST / SAVE / FOLDER), the canvas bar (TURN, MIRROR X / Y, problems) and layer chips, and the keys.
    public partial class ArenaApp
    {
        /// What is selected on the canvas (`cedSelKind`, its index `cedSelIdx`).
        enum CedThing { None, Wall, SetTrap, Pit, Chest, Spawn, Shifter, Floor, LowWall }

        /// The layers the chips over the canvas show or hide (a hidden layer is neither drawn nor clicked).
        enum CedLayer { Walls, Traps, Pits, Chests, Enemies, Lanes }
        static readonly string[] CedLayerNames = { "WALLS", "TRAPS", "PITS", "CHESTS", "ENEMIES", "LANES" };

        CedThing cedSelKind;
        int cedSelIdx = -1;
        int cedHidden;                              // hidden layers (bit per CedLayer)
        bool cedHollow;                             // the WALL tool draws a HOLLOW box: four walls round the drag (CellLayoutEdits.HollowBox)
        bool cedThin;                               // the WALL tool draws thin walls: the cell's outer wall thickness (25), on the 25 grid
        bool cedShiftDraw;                          // the WALL tool draws shifting walls (`CellLayout.Shifters`, ShiftWallPanel.cs)
        int cedShiftMove = -1;                      // a shifting wall being dragged (its index), grabbed at cedSetGrab from cedSetOrig
        bool cedShiftHandle;                        // ...or its slide's end handle
        bool cedShiftFloor;                         // ...a moving floor's (`CellLayout.Floors`), not a shifting wall's
        bool cedFloorDraw;                          // the PIT tool draws moving floors (`CellLayout.Floors`, Docs/MovingFloors.md)
        static readonly string[] CedFloorKindNames = { "PLATFORM", "RETRACTING", "CRUMBLING" };
        bool cedListDrag, cedListReveal = true;     // the cell list's scrollbar thumb held (cedListGrab: where on it); the shown cell's row wanted in view
        float cedListGrab;
        Rect cedListTrack;                          // where the list's scrollbar was last drawn
        bool cedMirrorX, cedMirrorY;                // new things are also placed mirrored left-right / top-bottom
        readonly List<CellLayout> cedRedo = new List<CellLayout>();
        string cedSearch = "";
        int cedFilter;  // the list's chips (`CellFilters`, shared with the room picker)

        /// The cell filters the CELLS list and the ROOMS tab's picker share: ALL, MINE (`CellLayout.Made`), UNUSED (in none of your rooms).
        static readonly string[] CellFilters = { "ALL", "MINE", "UNUSED" };
        static bool CellFilterKeeps(int f, CellLayout l, bool inRooms) => f == 0 || (f == 1 && l.Made) || (f == 2 && !inRooms);

        /// The filter chips in `row`; true when one was clicked (`filter` is then it).
        bool DrawCellFilterChips(Rect row, ref int filter)
        {
            var chips = DkStack.Cells(row, CellFilters.Length, 2f);
            bool hit = false;
            for (int f = 0; f < chips.Length; f++)
            {
                bool hot = chips[f].Contains(Event.current.mousePosition);
                DkTag(chips[f], CellFilters[f], filter == f ? CrtStyle.Gold : hot ? Color.white : CrtStyle.Desc, 8, filter == f);
                if (Ui.HitArea(chips[f])) { filter = f; hit = true; }
            }
            return hit;
        }
        int cedListScroll;
        int cedProbFocus;                           // the problem the toolbar chip points at (cycled by clicking it)
        string cedNumId = "", cedNumText = "";      // the number field being typed in, and its text

        bool CedShow(CedLayer layer) => (cedHidden & (1 << (int)layer)) == 0;

        /// The tools as tiles: tool, name, hotkey, colour.
        struct CedTile { public CellTool Tool; public string Name; public KeyCode Key; public Color Ink; }
        static CedTile Tile(CellTool t, string n, KeyCode k, Color c) => new CedTile { Tool = t, Name = n, Key = k, Ink = c };
        static readonly CedTile[] CedBuildTiles = { Tile(CellTool.Wall, "WALL", KeyCode.Alpha1, CrtStyle.Gold),
            Tile(CellTool.LowWall, "LOW WALL", KeyCode.Alpha3, CrtStyle.Head), Tile(CellTool.Pit, "PIT", KeyCode.Alpha2, CrtStyle.Neutral),
            Tile(CellTool.Select, "SELECT", KeyCode.V, CrtStyle.Neutral),
            Tile(CellTool.Stamp, "STAMP", KeyCode.B, CrtStyle.Neutral), Tile(CellTool.Node, "NODE", KeyCode.N, CrtStyle.Good) };
        static readonly CedTile[] CedSetTiles = { Tile(CellTool.Spikes, "SPIKES", KeyCode.Q, CrtStyle.TrapRed), Tile(CellTool.Slow, "SLOW", KeyCode.W, CrtStyle.TrapViolet),
            Tile(CellTool.Trapdoor, "TRAPDOOR", KeyCode.G, CrtStyle.Ink), Tile(CellTool.Turret, "TURRET", KeyCode.E, CrtStyle.TrapRed), Tile(CellTool.Laser, "LASER", KeyCode.R, CrtStyle.TrapRed),
            Tile(CellTool.Odds, "TRAP ODDS", KeyCode.U, CrtStyle.Warn), Tile(CellTool.Chest, "CHEST", KeyCode.T, CrtStyle.Gold), Tile(CellTool.Enemy, "ENEMY", KeyCode.Y, CrtStyle.Head) };

        static string CedKeyName(KeyCode k) => k >= KeyCode.Alpha0 && k <= KeyCode.Alpha9 ? ((int)(k - KeyCode.Alpha0)).ToString() : k.ToString();

        /// Every drag and pick let go (a new layout, tab or undo).
        void CedResetDrag()
        {
            cedDragging = false; cedWallIdx = -1; cedCorner = -1; cedPlating = false; cedSetMove = -1; cedPitMove = -1; cedLowing = false; cedLowMove = -1;
            cedLasering = false; cedObjMove = -1; cedShiftMove = -1; cedShiftHandle = false; cedShiftFloor = false;
            cedBoxes.Clear(); cedBoxing = false; cedGroupMove = false;  // (CellEditorSpeed.cs)
            cedPending = null; cedPanning = false;
            cedSelKind = CedThing.None; cedSelIdx = -1;
            cedNumId = "";
            cedWireRow = null; cedWireFrom = -1;  // (WIRE's pick: another layout, tab or undo)
        }

        void CedSelect(CedThing kind, int idx)
        {
            cedSelKind = idx >= 0 ? kind : CedThing.None;
            cedSelIdx = idx;
            cedNumId = "";
        }

        /// The selected wall's index (its corners can be dragged), or -1.
        int CedSelWall => cedSelKind == CedThing.Wall ? cedSelIdx : -1;

        /// The array a selection kind lives in (Spawns aside: they are structs).
        static int[][] CedArray(CellLayout l, CedThing k) => k == CedThing.Wall ? l.Walls : k == CedThing.SetTrap ? l.SetTraps : k == CedThing.Pit ? l.Pits : k == CedThing.Chest ? l.Chests
            : k == CedThing.Shifter ? (l.Shifters ?? (l.Shifters = new int[0][])) : k == CedThing.Floor ? (l.Floors ?? (l.Floors = new int[0][]))
            : k == CedThing.LowWall ? (l.LowWalls ?? (l.LowWalls = new int[0][])) : null;

        static void CedSetArray(CellLayout l, CedThing k, int[][] a)
        {
            switch (k)
            {
                case CedThing.Wall: l.Walls = a; break;
                case CedThing.SetTrap: l.SetTraps = a; break;
                case CedThing.Pit: l.Pits = a; break;
                case CedThing.Chest: l.Chests = a; break;
                case CedThing.Shifter: l.Shifters = a; break;
                case CedThing.Floor: l.Floors = a; break;
                case CedThing.LowWall: l.LowWalls = a; break;
            }
        }

        static int CedCount(CellLayout l, CedThing k) => k == CedThing.Spawn ? l.Spawns.Length : k == CedThing.None ? 0 : CedArray(l, k).Length;

        static bool CedSame(int[] a, int[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
                if (a[i] != b[i]) return false;
            return true;
        }

        /// MIRROR: the item just added (the last of its kind) is copied across the cell as the mirror switches ask (`CedMirrored`, the
        /// same mirror as paste and stamps), skipping a copy that lands on one already there. Returns how many copies went in.
        int CedMirrorLast(CellLayout l, CedThing k)
        {
            if (!cedMirrorX && !cedMirrorY)
                return 0;
            var piece = CellGen.Empty();
            var a = k == CedThing.Spawn ? null : CedArray(l, k);
            if (k == CedThing.Spawn) piece.Spawns = new[] { l.Spawns[l.Spawns.Length - 1] };
            else CedSetArray(piece, k, new[] { a[a.Length - 1] });
            var images = CedMirrored(piece);
            int added = 0;
            if (k == CedThing.Spawn)
            {
                var list = new List<SetSpawn>(l.Spawns);
                foreach (var m in images.Spawns)
                    if (!list.Exists(s => s.X == m.X && s.Y == m.Y)) { list.Add(m); added++; }
                l.Spawns = list.ToArray();
                return added;
            }
            var all = new List<int[]>(a);
            foreach (var m in CedArray(images, k))
                if (!all.Exists(x => CedSame(x, m))) { all.Add(m); added++; }
            CedSetArray(l, k, all.ToArray());
            return added;
        }

        /// Put a new item in (pushing undo first is the caller's), mirror it, and select it. Returns its index (its MIRROR copies go after it).
        int CedAddThing(CellLayout l, CedThing k, int[] item)
        {
            var a = CedArray(l, k);
            CedSetArray(l, k, CedAdd(a, item));
            int idx = a.Length;
            CedMirrorLast(l, k);
            CedSelect(k, idx);
            return idx;
        }

        void CedAddSpawn(CellLayout l, SetSpawn s)
        {
            var list = new List<SetSpawn>(l.Spawns) { s };
            l.Spawns = list.ToArray();
            int idx = l.Spawns.Length - 1;
            CedMirrorLast(l, CedThing.Spawn);
            CedSelect(CedThing.Spawn, idx);
        }

        void CedUndo()
        {
            CedCommitGrab();
            if (cedDeleted != null && !cedWholeOn)
            {
                CedUndoDelete();
                return;
            }
            if (cedUndo.Count == 0)
                return;
            cedRedo.Add(CellLayoutEdits.Clone(CedLayout()));
            CedReplace(cedUndo[cedUndo.Count - 1]);
            cedUndo.RemoveAt(cedUndo.Count - 1);
            CedSelect(CedThing.None, -1);
        }

        void CedRedoStep()
        {
            CedCommitGrab();
            if (cedRedo.Count == 0)
                return;
            cedUndo.Add(CellLayoutEdits.Clone(CedLayout()));
            CedReplace(cedRedo[cedRedo.Count - 1]);
            cedRedo.RemoveAt(cedRedo.Count - 1);
            CedSelect(CedThing.None, -1);
        }

        /// Keys on the CELLS tab (not while typing in a field): tool hotkeys, Ctrl+Z / Y undo and redo, Ctrl+S save (copy, paste,
        /// duplicate, delete and the arrows work on the pick or the one selected thing: `CedSpeedKeys`).
        void CedKeys(CellLayout l)
        {
            var e = Event.current;
            if (e.type != EventType.KeyDown || GUIUtility.keyboardControl != 0)
                return;
            bool ctrl = e.control || e.command;
            var k = e.keyCode;
            if (CedEscTaken(e)) { e.Use(); return; }  // (Escape went through the screen: ArenaSelect.cs)
            if (k == KeyCode.Escape && CedDragOn) { CedCancelDrag(); e.Use(); return; }
            if (k == KeyCode.Home) { cedZoom = 1f; cedPan = Vector2.zero; e.Use(); return; }  // (the whole canvas again)
            if (CedSpeedKeys(l, e)) { e.Use(); return; }  // (picks, copy / paste, stamps: CellEditorSpeed.cs)
            if (ctrl && k == KeyCode.Z) { if (e.shift) CedRedoStep(); else CedUndo(); e.Use(); return; }
            if (ctrl && k == KeyCode.Y) { CedRedoStep(); e.Use(); return; }
            if (ctrl && k == KeyCode.S) { CedSave(); e.Use(); return; }
            if (ctrl)
                return;
            if (k == KeyCode.H) { cedHollow = !cedHollow; cedTool = CellTool.Wall; e.Use(); return; }  // (H: the WALL tool's SOLID / HOLLOW)
            foreach (var group in new[] { CedBuildTiles, CedSetTiles, CedWireTiles })
                foreach (var t in group)
                    if (t.Key == k)
                    {
                        if (!CedToolLocked(t.Tool))
                            cedTool = t.Tool;
                        e.Use();
                        return;
                    }
        }

        // --- The layout list -----------------------------------------------------------------------------------------------

        /// A layout's thumbnail: its walls and pits in a small square.
        static void CedThumb(Rect r, CellLayout l)
        {
            Ui.Fill(r, new Color(0.02f, 0.04f, 0.09f, 1f));
            float k = r.width / CellLayouts.Cell;
            foreach (var p in l.Pits)
                if (p.Length == 4)
                    Ui.Fill(new Rect(r.x + p[0] * k, r.y + p[1] * k, Mathf.Max(1f, p[2] * k), Mathf.Max(1f, p[3] * k)), new Color(0f, 0f, 0f, 1f));
            foreach (var w in l.Walls)
                Ui.Fill(new Rect(r.x + w[0] * k, r.y + w[1] * k, Mathf.Max(1f, w[2] * k), Mathf.Max(1f, w[3] * k)), CrtStyle.Ink.WithAlpha(0.85f));
            foreach (var w in l.LowWalls ?? new int[0][])  // (low walls: thinner and dimmer)
                Ui.Fill(new Rect(r.x + w[0] * k, r.y + w[1] * k, Mathf.Max(1f, w[2] * k), Mathf.Max(1f, w[3] * k)), CrtStyle.Ink.WithAlpha(0.45f));
            foreach (var w in l.Shifters ?? new int[0][])  // (shifting walls: their base box, in gold)
                Ui.Fill(new Rect(r.x + w[0] * k, r.y + w[1] * k, Mathf.Max(1f, w[2] * k), Mathf.Max(1f, w[3] * k)), CrtStyle.Gold.WithAlpha(0.7f));
            CrtKit.Frame(r, 1f, CrtStyle.Ink.WithAlpha(0.35f));
        }

        /// Each cell's own UNDO / REDO (by name), kept while you work on another (owner Dec 5 audit).
        readonly Dictionary<string, List<CellLayout>[]> cedHistory = new Dictionary<string, List<CellLayout>[]>();

        /// The open cell's UNDO / REDO put by (not in whole-room mode: its history is the drawing's).
        void CedStashHistory()
        {
            if (cedWholeOn || cedIndex < 0 || cedIndex >= CellLayouts.All.Length) return;
            cedHistory[CellLayouts.All[cedIndex].Name] = new[] { new List<CellLayout>(cedUndo), new List<CellLayout>(cedRedo) };
        }

        /// The open cell's UNDO / REDO back (none: empty).
        void CedLoadHistory()
        {
            cedUndo.Clear();
            cedRedo.Clear();
            if (cedIndex >= 0 && cedIndex < CellLayouts.All.Length && cedHistory.TryGetValue(CellLayouts.All[cedIndex].Name, out var h))
            {
                cedUndo.AddRange(h[0]);
                cedRedo.AddRange(h[1]);
            }
        }

        void CedPickLayout(int index, bool stash = true)
        {
            rdFromRoom = false;  // (another cell picked: no longer from a room's slot; RdEditCell sets it again)
            if (stash && !cedWholeOn) CedStashHistory();
            cedDeleted = null;  // (UNDO only brings a deleted cell back straight after)
            cedWholeOn = false;
            cedIndex = index;
            cedZoom = 1f;  // (another cell: the whole of it)
            cedPan = Vector2.zero;
            cedDeleteArm = -1;
            CedLoadHistory();
            CedResetDrag();
            GUIUtility.keyboardControl = 0;  // (out of the search field: the keys work again)
        }

        readonly Dictionary<string, int> cedUsed = new Dictionary<string, int>();
        int cedUsedGen = -1;

        /// How many of your rooms use each cell, by name: counted again only after a click or key (`CedGen`), not on every GUI event.
        Dictionary<string, int> CedUsedInRooms()
        {
            int gen = CedGen();
            if (gen == cedUsedGen)
                return cedUsed;
            cedUsedGen = gen;
            cedUsed.Clear();
            var names = new HashSet<string>();
            foreach (var d in RoomDesigns.All)
            {
                names.Clear();
                if (d.Sets) { foreach (var st in d.SetList) foreach (var p in st.Cells) names.Add(p.Cell); }
                else foreach (var sl in d.Slots) foreach (var p in sl) names.Add(p.Cell);
                foreach (var n in names)
                    cedUsed[n] = cedUsed.TryGetValue(n, out int u) ? u + 1 : 1;
            }
            return cedUsed;
        }

        void DrawCedList(Rect area)
        {
            var search = new Rect(area.x, area.y, area.width, 24f);
            cedSearch = DkField(search, cedSearch, 30, 11);
            if (cedSearch.Length == 0)
                Ui.Label(new Rect(search.x + 8f, search.y, search.width - 8f, search.height), "Search layouts...", 11, CrtStyle.Muted, TextAnchor.MiddleLeft);
            var newKey = new Rect(area.x, area.yMax - 24f, area.width, 24f);  // (+ NEW: a menu of the ways to start a cell)
            cedShapeAt = newKey;
            var whole = newKey;
            var chipRow = new Rect(area.x, search.yMax + 3f, area.width, 16f);
            if (DrawCellFilterChips(chipRow, ref cedFilter))
                cedListScroll = 0;
            var list = new Rect(area.x, chipRow.yMax + 4f, area.width, whole.y - chipRow.yMax - 8f);

            // the rows: headers and layouts, filtered by the search
            var rows = new List<int>();  // >= 0 a built-in layout, -1 - i your template i, -100 - g a header (0 open, 1 room-like, 2 mine)
            string q = cedSearch.Trim().ToLowerInvariant();
            var used = CedUsedInRooms();  // (how many of your rooms use each cell)
            Func<CellLayout, bool> Match = c => (q.Length == 0 || c.Name.ToLowerInvariant().Contains(q)) && CellFilterKeeps(cedFilter, c, used.ContainsKey(c.Name));
            foreach (int g in new[] { 2, 0, 1 })  // (MINE first: the cells you made, `CellLayout.Made`; then open, room-like)
            {
                var items = new List<int>();
                for (int i = 0; i < CellLayouts.All.Length; i++)
                    if ((CellLayouts.All[i].Made ? 2 : CellLayouts.RoomLike(i) ? 1 : 0) == g && Match(CellLayouts.All[i]))
                        items.Add(i);
                if (items.Count == 0) continue;
                rows.Add(-100 - g);
                rows.AddRange(items);
            }
            const float rowH = 34f, headH = 16f;
            float total = 0f;
            foreach (var r in rows) total += (r <= -100 ? headH : rowH) + 1f;
            if (list.Contains(Event.current.mousePosition) && Event.current.type == EventType.ScrollWheel)
            {
                cedListScroll += Event.current.delta.y > 0f ? 2 : -2;
                Event.current.Use();
            }
            int maxFirst = 0;
            for (float rest = total; maxFirst < rows.Count && rest > list.height; maxFirst++)
                rest -= (rows[maxFirst] <= -100 ? headH : rowH) + 1f;
            if (cedListReveal)  // (the cell shown on opening, or picked from elsewhere: its row in view)
            {
                cedListReveal = false;
                int at = rows.IndexOf(cedIndex);
                if (at >= 0 && (at < cedListScroll || at > cedListScroll + (int)(list.height / (rowH + 1f)) - 2))
                    cedListScroll = at - 1;
            }
            if (maxFirst > 0)  // the scrollbar: a thumb to drag, or a click on its track
            {
                var track = new Rect(list.xMax - 6f, list.y, 6f, list.height);
                cedListTrack = track;
                list.width -= 10f;
                var ev = Event.current;
                float thumbH = Mathf.Max(24f, track.height * Mathf.Min(1f, list.height / total));
                var grab = new Rect(track.x - 4f, track.y, track.width + 8f, track.height);
                if (ev.type == EventType.MouseDown && ev.button == 0 && grab.Contains(ev.mousePosition) && GUI.enabled && cedPop == CedPop.None)
                {
                    cedListDrag = true;
                    var thumbNow = new Rect(track.x, track.y + (track.height - thumbH) * cedListScroll / maxFirst, track.width, thumbH);
                    cedListGrab = thumbNow.Contains(new Vector2(thumbNow.center.x, ev.mousePosition.y)) ? ev.mousePosition.y - thumbNow.y : thumbH / 2f;  // (on the track: the thumb's middle jumps there)
                }
                if (cedListDrag && (ev.type == EventType.MouseDown || ev.type == EventType.MouseDrag || ev.type == EventType.MouseUp))
                {
                    cedListScroll = Mathf.RoundToInt(Mathf.Clamp01((ev.mousePosition.y - cedListGrab - track.y) / Mathf.Max(1f, track.height - thumbH)) * maxFirst);
                    if (ev.type == EventType.MouseUp)
                        cedListDrag = false;
                    ev.Use();
                }
                cedListScroll = Mathf.Clamp(cedListScroll, 0, maxFirst);
                var thumb = new Rect(track.x, track.y + (track.height - thumbH) * cedListScroll / maxFirst, track.width, thumbH);
                bool hot = cedListDrag || grab.Contains(ev.mousePosition);
                Ui.Fill(track, CrtStyle.Ink.WithAlpha(0.10f));
                Ui.Fill(thumb, (hot ? CrtStyle.Gold : CrtStyle.Ink).WithAlpha(hot ? 0.9f : 0.45f));
            }
            else
                cedListDrag = false;
            cedListScroll = Mathf.Clamp(cedListScroll, 0, maxFirst);
            float y = list.y;
            string[] heads = { "OPEN", "ROOM-LIKE", "MINE" };
            int[] counts = { 0, 0, 0 };
            for (int i = 0; i < CellLayouts.All.Length; i++)
                counts[CellLayouts.All[i].Made ? 2 : CellLayouts.RoomLike(i) ? 1 : 0]++;
            for (int ri = cedListScroll; ri < rows.Count; ri++)
            {
                int r = rows[ri];
                float h = r <= -100 ? headH : rowH;
                if (y + h > list.yMax)
                {
                    Ui.Label(new Rect(list.x, list.yMax - 12f, list.width, 12f), (rows.Count - ri) + " more", 8, CrtStyle.Muted, TextAnchor.MiddleRight);
                    break;
                }
                var row = new Rect(list.x, y, list.width, h);
                y += h + 1f;
                if (r <= -100)
                {
                    int g = -100 - r;
                    Ui.Label(new Rect(row.x + 2f, row.y + 2f, row.width, h - 2f), heads[g], 9, CrtStyle.Head, TextAnchor.MiddleLeft, true);
                    Ui.Label(new Rect(row.x, row.y + 2f, row.width - 4f, h - 2f), counts[g].ToString(), 9, CrtStyle.Muted, TextAnchor.MiddleRight);
                    continue;
                }
                int idx = r;
                bool mine = CellLayouts.All[idx].Made, fresh = CellLayoutEdits.IsNew(idx);
                var lay = cedWork != null && idx < cedWork.Length && cedWork[idx] != null ? cedWork[idx] : CellLayouts.All[idx];
                bool on = cedIndex == idx;
                bool edited = CedDirty(idx) || (!fresh && CellLayoutEdits.IsEdited(idx));
                if (DkTintKey(row, "", edited ? CrtStyle.Gold : mine ? CrtStyle.Head : (Color?)null, on, 10) && !on)
                    CedPickLayout(idx);
                CedThumb(new Rect(row.x + 3f, row.y + 2f, h - 4f, h - 4f), lay);
                Ui.Label(new Rect(row.x + h + 4f, row.y + 2f, row.width - h - 50f, 16f), lay.Name, 10, on ? Color.white : mine ? CrtStyle.Head : CrtStyle.Desc, TextAnchor.MiddleLeft, true);
                int nSets = lay.Sets?.Length ?? 0, nRooms = used.TryGetValue(lay.Name, out int ur) ? ur : 0;
                Ui.Label(new Rect(row.x + h + 4f, row.y + 17f, row.width - h - 8f, 14f), (nRooms > 0 ? "in " + nRooms + " room" + (nRooms == 1 ? "" : "s") : "in no room")
                    + (nSets > 0 ? " · " + nSets + " set" + (nSets == 1 ? "" : "s") : ""), 8, CrtStyle.Muted, TextAnchor.MiddleLeft);
                float tagY = row.y + 10f;  // (beside the name: rooms and sets are on the line under it)
                if (fresh) DkTag(DkTagAt(row.xMax - 4f, tagY, "NEW", 8, 12f), "NEW", CrtStyle.Head, 8);  // (not saved yet)
                else if (edited) DkTag(DkTagAt(row.xMax - 4f, tagY, "EDITED", 8, 12f), "EDITED", CrtStyle.Gold, 8);
                if (CedHasProblems(lay))
                    DkTag(DkTagAt(row.xMax - 4f, row.y + 24f, "!", 8, 12f), "!", CrtStyle.Danger, 8);  // (SAVE skips it)
            }

            DrawCedPopKey(newKey, CedPop.New, "+  NEW", CrtStyle.Head, new List<CedItem>
            {
                Item("BLANK CELL", () => CedNewCell(CellGen.Empty("Cell"), "A blank cell in the pile (MINE), ready for any room. SAVE keeps it.")),
                Item("COPY OF THIS CELL", CedAsNew, "this one stays as saved"),
                Item("WHOLE ROOM...", () => cedPop = CedPop.Shape, "a shape as one canvas"),
                Item("IMPORT DRAFTS", CedImportDrafts, "Docs/CellDrafts"),
            }, true, 250f, "START A CELL");
        }

        /// COPY OF THIS CELL: this cell as you have it now, a new cell; this one left as saved.
        void CedAsNew()
        {
            var c = CellLayoutEdits.Clone(CedLayout());
            string from = CellLayouts.All[cedIndex].Name;
            if (cedWork != null && cedIndex < cedWork.Length) cedWork[cedIndex] = null;  // (the original keeps what's saved)
            c.Name = from;
            CedNewCell(c, "Kept as a new cell; " + from + " is left as saved.");
        }

        int cedDeleteArm = -1;          // DELETE CELL pressed once on this cell (a second press deletes)
        CellLayout cedDeleted, cedDeletedWork;  // the cell DELETE CELL just took (as in the pile, and your unsaved copy): UNDO brings it back
        List<CellLayout>[] cedDeletedHistory;

        /// DELETE CELL: a new cell of yours goes (a saved one is in the code: only a new one goes from here), on a second press; UNDO
        /// brings it back (rooms name cells, so theirs come back with it).
        void CedDeleteNew()
        {
            string nm = CellLayouts.All[cedIndex].Name;
            if (!CellLayoutEdits.IsNew(cedIndex))
                return;
            int inRooms = RoomDesigns.UsedIn(nm).Count;
            if (cedDeleteArm != cedIndex)
            {
                cedDeleteArm = cedIndex;
                cedNote = "DELETE CELL again to delete " + nm + (inRooms > 0 ? ": it's in " + inRooms + " room" + (inRooms == 1 ? "" : "s") + ", whose slots will show a problem" : "") + ". UNDO brings it back.";
                return;
            }
            cedDeleteArm = -1;
            cedDeleted = CellLayouts.All[cedIndex];
            cedDeletedWork = cedWork != null && cedIndex < cedWork.Length ? cedWork[cedIndex] : null;
            cedDeletedHistory = new[] { new List<CellLayout>(cedUndo), new List<CellLayout>(cedRedo) };
            cedHistory.Remove(nm);
            CellLayouts.Remove(cedIndex);
            if (cedWork != null && cedIndex < cedWork.Length) { var w = new List<CellLayout>(cedWork); w.RemoveAt(cedIndex); cedWork = w.ToArray(); }
            var keep = cedDeleted;  // (the pick clears it: set again after)
            CedPickLayout(Mathf.Max(0, cedIndex - 1), false);
            cedDeleted = keep;
            cedNote = nm + " is gone" + (inRooms > 0 ? " (it was in " + inRooms + " rooms: their slots show a problem)" : "") + ". UNDO brings it back.";
        }

        /// UNDO after DELETE CELL: the cell back in the pile (same name) with your unsaved changes and its history, opened.
        void CedUndoDelete()
        {
            var l = cedDeleted;
            cedDeleted = null;
            CedStashHistory();
            int i = CellLayoutEdits.AddNew(l, l.Name);
            CedLayout();  // (working copies sized)
            if (cedDeletedWork != null) cedWork[i] = cedDeletedWork;
            cedHistory[CellLayouts.All[i].Name] = cedDeletedHistory ?? new[] { new List<CellLayout>(), new List<CellLayout>() };
            CedPickLayout(i, false);
            cedNote = CellLayouts.All[i].Name + " is back.";
        }

        /// A new cell of yours at the end of the pile, opened in the editor.
        int CedNewCell(CellLayout l, string note)
        {
            bool fromRoom = rdFromRoom;
            int i = CellLayoutEdits.AddNew(l, l.Name);
            CedPickLayout(i);
            cedNote = CellLayouts.All[i].Name + ": " + note;
            if (fromRoom)  // (opened from a room's slot: the new cell takes that slot)
                RdPutInSlot(CellLayouts.All[i].Name);
            return i;
        }

        // --- The tools ---------------------------------------------------------------------------------------------------

        /// A tool's little picture on its tile, drawn in the middle of `r`, as the canvas draws the thing.
        static void CedToolIcon(Rect r, CellTool t, Color c)
        {
            if (CedWireIcon(r, t))
                return;  // (CellEditorWiring.cs)
            float cx = r.center.x, cy = r.center.y;
            Func<float, float, float, float, Rect> B = (x, y, w, h) => new Rect(cx + x, cy + y, w, h);
            switch (t)
            {
                case CellTool.Wall:
                    Ui.Fill(B(-9f, -4f, 18f, 8f), CrtStyle.Ink.WithAlpha(0.55f)); CrtKit.Frame(B(-9f, -4f, 18f, 8f), 1f, CrtStyle.Ink); break;
                case CellTool.LowWall:  // half as thick, a rail down its middle
                    Ui.Fill(B(-9f, -2.5f, 18f, 5f), CrtStyle.Ink.WithAlpha(0.25f)); CrtKit.Frame(B(-9f, -2.5f, 18f, 5f), 1f, CrtStyle.Ink.WithAlpha(0.8f));
                    for (int i = 0; i < 3; i++) Ui.Fill(B(-7f + i * 5f, -0.5f, 4f, 1f), CrtStyle.Head); break;
                case CellTool.Pit:
                    Ui.Fill(B(-7f, -7f, 14f, 14f), Color.black); CrtKit.Frame(B(-7f, -7f, 14f, 14f), 1f, CrtStyle.Ink.WithAlpha(0.6f)); break;
                case CellTool.Stamp:
                    Ui.Fill(B(-8f, -6f, 6f, 6f), CrtStyle.Ink.WithAlpha(0.55f)); Ui.Fill(B(2f, -6f, 6f, 6f), CrtStyle.Ink.WithAlpha(0.55f));
                    Ui.Fill(B(-8f, 2f, 16f, 5f), CrtStyle.Ink.WithAlpha(0.55f)); CrtKit.Frame(B(-10f, -8f, 20f, 17f), 1f, CrtStyle.Head); break;
                case CellTool.Select:
                    CrtKit.Dashed(B(-8f, -6f, 16f, 12f), 1f, c); Ui.Fill(B(4f, 2f, 5f, 5f), c); break;
                case CellTool.Node:  // a ring with a plus (the shrine or relic's spot)
                    Ui.Dot(B(-8f, -8f, 16f, 16f), CrtStyle.Good, true); Ui.Fill(B(-4f, -1f, 8f, 2f), CrtStyle.Good); Ui.Fill(B(-1f, -4f, 2f, 8f), CrtStyle.Good); break;
                case CellTool.Spikes:
                    Ui.Fill(B(-8f, -6f, 16f, 12f), CrtStyle.TrapRed.WithAlpha(0.2f)); CrtKit.Frame(B(-8f, -6f, 16f, 12f), 1f, CrtStyle.TrapRed);
                    for (int i = 0; i < 3; i++) Ui.Dot(B(-6f + i * 5f, -1.5f, 3f, 3f), CrtStyle.TrapRed); break;
                case CellTool.Odds:
                    Ui.Fill(B(-8f, -6f, 16f, 12f), CrtStyle.Warn.WithAlpha(0.15f)); CrtKit.Dashed(B(-8f, -6f, 16f, 12f), 1f, CrtStyle.Warn);
                    Ui.Label(B(-8f, -7f, 16f, 14f), "?", 10, CrtStyle.Warn, TextAnchor.MiddleCenter, true); break;
                case CellTool.Slow:
                    Ui.Fill(B(-8f, -6f, 16f, 12f), CrtStyle.TrapViolet.WithAlpha(0.2f)); CrtKit.Frame(B(-8f, -6f, 16f, 12f), 1f, CrtStyle.TrapViolet);
                    Ui.Fill(B(-0.5f, -6f, 1f, 12f), CrtStyle.TrapViolet); Ui.Fill(B(-8f, -0.5f, 16f, 1f), CrtStyle.TrapViolet); break;
                case CellTool.Trapdoor:  // two leaves, a seam and hinges (TrapdoorLook.cs)
                    Ui.Fill(B(-8f, -7f, 16f, 14f), CrtStyle.Ink.WithAlpha(0.12f)); CrtKit.Frame(B(-8f, -7f, 16f, 14f), 1f, CrtStyle.Ink);
                    Ui.Fill(B(-0.5f, -7f, 1f, 14f), CrtStyle.Ink); Ui.Fill(B(-9.5f, -4f, 2f, 3f), CrtStyle.Ink); Ui.Fill(B(7.5f, 1f, 2f, 3f), CrtStyle.Ink); break;
                case CellTool.Turret:
                    Ui.Fill(B(-9f, -8f, 18f, 3f), CrtStyle.Ink.WithAlpha(0.55f)); Ui.Fill(B(-1.5f, -5f, 3f, 7f), CrtStyle.TrapRed);
                    Ui.Dot(B(-5f, -2f, 10f, 10f), CrtStyle.TrapRed, true); break;
                case CellTool.Laser:
                    Ui.Fill(B(-8f, -0.75f, 16f, 1.5f), new Color(1f, 0.92f, 0.94f)); Ui.Dot(B(-11f, -3f, 6f, 6f), CrtStyle.TrapRed); Ui.Dot(B(5f, -3f, 6f, 6f), CrtStyle.TrapRed); break;
                case CellTool.Chest:
                    Ui.Fill(B(-8f, -5f, 16f, 11f), CrtStyle.Gold.WithAlpha(0.3f)); CrtKit.Frame(B(-8f, -5f, 16f, 11f), 1f, CrtStyle.Gold); Ui.Fill(B(-8f, -1f, 16f, 1.5f), CrtStyle.Gold); break;
                case CellTool.Enemy:
                    Ui.Dot(B(-6f, -6f, 12f, 12f), new Color(0.05f, 0.06f, 0.1f)); Ui.Dot(B(-6f, -6f, 12f, 12f), CrtStyle.Head, true); break;
            }
        }

        float DrawCedTileRow(float x, float y, float w, float h, CedTile[] tiles, int from, int n)
        {
            var cells = DkStack.Cells(new Rect(x, y, w, h), n, 4f);
            for (int i = 0; i < n; i++)
            {
                var t = tiles[from + i];
                bool was = GUI.enabled;
                GUI.enabled = was && !CedToolLocked(t.Tool);  // (a tier variant: no walls, pits or stamps)
                if (DrawToolTile(cells[i], cedTool == t.Tool, t.Ink, t.Name, t.Key, r => CedToolIcon(r, t.Tool, t.Ink)) && GUI.enabled)
                    cedTool = t.Tool;
                GUI.enabled = was;
            }
            return y + h;
        }

        static void CedSection(Rect r, string title, string hint = "")
        {
            Ui.Label(r, title, 9, CrtStyle.Head, TextAnchor.MiddleLeft, true);
            if (hint.Length > 0)
                Ui.Label(r, hint, 8, CrtStyle.Muted, TextAnchor.MiddleRight);
        }

        /// The tool tiles; returns the y under them.
        float DrawCedTools(Rect col)
        {
            float y = col.y;
            CedSection(new Rect(col.x, y, col.width, 12f), "BUILD", CedShapeLocked ? "BASE's on a tier variant" : "");
            y = DrawCedTileRow(col.x, y + 13f, col.width, 36f, CedBuildTiles, 0, CedBuildTiles.Length) + 4f;
            CedSection(new Rect(col.x, y, col.width, 12f), "PLACE", "exactly this (TRAP ODDS rolls)");
            y = DrawCedTileRow(col.x, y + 13f, col.width, 36f, CedSetTiles, 0, 4) + 4f;
            y = DrawCedTileRow(col.x, y, col.width, 36f, CedSetTiles, 4, 4) + 4f;
            CedSection(new Rect(col.x, y, col.width, 12f), "SECURITY · WIRING", "plates and levers open doors");
            y = DrawCedTileRow(col.x, y + 13f, col.width, 36f, CedWireTiles, 0, CedWireTiles.Length);  // (CellEditorWiring.cs)
            return y;
        }

        // --- The inspector -------------------------------------------------------------------------------------------------

        /// A number field: typing changes the value as soon as it reads as a number (kept in min..max); undo is pushed once per field.
        int CedNum(Rect r, string id, int value, int min, int max)
        {
            string name = "ced:" + id;
            bool typing = cedNumId == id && GUI.GetNameOfFocusedControl() == name;
            GUI.SetNextControlName(name);
            string s = DkField(r, typing ? cedNumText : value.ToString(), 4, 11);
            if (GUI.GetNameOfFocusedControl() != name)
                return value;
            if (cedNumId != id)
            {
                cedNumId = id;
                CedPush();
            }
            cedNumText = s;
            return int.TryParse(s, out int v) ? Mathf.Clamp(v, min, max) : value;
        }

        /// A label and up to two number fields on one inspector row.
        int[] CedNumRow(Rect row, string label, string id, string[] names, int[] values, int[] mins, int[] maxs)
        {
            Ui.Label(new Rect(row.x, row.y, 50f, row.height), label, 9, CrtStyle.Desc, TextAnchor.MiddleLeft, true);
            float x = row.x + 52f, w = (row.xMax - x - 4f * (values.Length - 1)) / values.Length;
            var outv = (int[])values.Clone();
            for (int i = 0; i < values.Length; i++)
            {
                var f = new Rect(x + i * (w + 4f), row.y, w, row.height);
                Ui.Label(new Rect(f.x + 4f, f.y, 14f, f.height), names[i], 8, CrtStyle.Muted, TextAnchor.MiddleLeft);
                outv[i] = CedNum(new Rect(f.x + 14f, f.y, f.width - 14f, f.height), id + names[i] + cedSelKind + cedSelIdx, values[i], mins[i], maxs[i]);
            }
            return outv;
        }

        /// "< name >" on an inspector row; returns the step (-1, 0, 1). The mouse wheel over the name steps too.
        /// NOTHING (owner Dec 4): the % chance each enemy or a chest is left out as the room is built, in `CedNothingStep`s.
        int CedNothingRow(Rect row, int nothing) => Mathf.Clamp(nothing + CedNothingStep * CedStepRow(row, "NOTHING", CedNothingName(nothing), nothing > 0 ? CrtStyle.Warn : CrtStyle.Ink), 0, CedNothingMax);

        int CedStepRow(Rect row, string label, string value, Color ink)
        {
            Ui.Label(new Rect(row.x, row.y, 50f, row.height), label, 9, CrtStyle.Desc, TextAnchor.MiddleLeft, true);
            var prev = new Rect(row.x + 52f, row.y, 22f, row.height);
            var next = new Rect(row.xMax - 22f, row.y, 22f, row.height);
            int step = 0;
            if (DkTinyKey(prev, "<", false, 11, CrtStyle.Head)) step = -1;
            if (DkTinyKey(next, ">", false, 11, CrtStyle.Head)) step = 1;
            var mid = new Rect(prev.xMax + 2f, row.y, next.x - prev.xMax - 4f, row.height);
            if (mid.Contains(Event.current.mousePosition) && Event.current.type == EventType.ScrollWheel)
            {
                step = Event.current.delta.y > 0f ? 1 : -1;
                Event.current.Use();
            }
            Ui.Label(mid, value, 10, ink, TextAnchor.MiddleCenter, true);
            return step;
        }

        /// Two choice keys on a row (THICK / THIN, beat A / B); returns the one lit after a click.
        int CedPairRow(Rect row, string label, string a, string b, int on, Color ink) => CedChoiceRow(row, label, new[] { a, b }, on, ink);

        /// Choice keys on a row (PIECE / NODE / RELIC / SHRINE); returns the one lit after a click.
        int CedChoiceRow(Rect row, string label, string[] keys, int on, Color ink)
        {
            Ui.Label(new Rect(row.x, row.y, 50f, row.height), label, 9, CrtStyle.Desc, TextAnchor.MiddleLeft, true);
            var cells = DkStack.Cells(new Rect(row.x + 52f, row.y, row.width - 52f, row.height), keys.Length, 4f);
            for (int i = 0; i < keys.Length; i++)
                if (DkToolKey(cells[i], keys[i], on == i, 10, ink.Equals(CrtStyle.Danger), ink.Equals(CrtStyle.Danger) ? (Color?)null : ink)) on = i;
            return on;
        }

        static string CedThingName(CellLayout l, CedThing k, int i)
        {
            switch (k)
            {
                case CedThing.Wall: return "WALL";
                case CedThing.Shifter: return "SHIFTING WALL";
                case CedThing.Floor: return "MOVING FLOOR";
                case CedThing.Pit: return "PIT";
                case CedThing.LowWall: return "LOW WALL";
                case CedThing.Chest: return "CHEST";
                case CedThing.Spawn: return "ENEMY SPOT";
                case CedThing.SetTrap:
                    int t = l.SetTraps[i][0];
                    if (CedWireName(t) != null)
                        return CedWireName(t);
                    return t == CellLayout.TrapOdds ? "TRAP ODDS (" + (100 - CedOddsSum(l.SetTraps[i])) + "% EMPTY)" : t == (int)TrapKind.Laser ? "LASER" : t == (int)TrapKind.Turret ? "TURRET" : t == (int)TrapKind.Slow ? "SLOW FIELD" : t == (int)TrapKind.Trapdoor ? "TRAPDOOR" : "SPIKE PLATE";
            }
            return "";
        }

        /// What the tool does, for the inspector when nothing is selected and the tool has no options.
        static string CedToolHint(CellTool t)
        {
            if (CedWireHint(t) != null)
                return CedWireHint(t);
            switch (t)
            {
                case CellTool.LowWall: return "Drag out a waist-high wall, 1 to 4 squares long: it stops shots, but anyone right behind it shoots over, and Dodge vaults it. Shift draws one over a low wall.";
                case CellTool.Pit: return "Drag out a pit over whole floor squares. Shift draws one over a pit.";
                case CellTool.Node: return "Click to set the NODE spot: where a node room's shrine or relic stands (one per cell, keep clear floor round it). Set the room's JOB to NODE, RELIC or SHRINE on the ROOMS tab.";
                case CellTool.Select: return "Click anything to select it, drag to move it. Nothing is placed.";
                case CellTool.Spikes: return "Drag out a spike plate; click one to switch its beat A / B.";
                case CellTool.Slow: return "Drag out a slow field over whole floor squares.";
                case CellTool.Trapdoor: return "Drag out a trapdoor over whole floor squares (2 x 2 is the usual size): it drops a player into the trapdoor room.";
                case CellTool.Turret: return "Click near a wall: the turret sits in it, facing out.";
            }
            return "";
        }

        void DrawCedInspector(Rect box, CellLayout l)
        {
            DkSub(box);
            if (cedSelKind != CedThing.None && (cedSelIdx < 0 || cedSelIdx >= CedCount(l, cedSelKind)))
                CedSelect(CedThing.None, -1);
            var inner = new Rect(box.x + 6f, box.y + 4f, box.width - 12f, box.height - 8f);
            const float rh = 20f, gap = 3f;
            Func<int, Rect> Row = i => new Rect(inner.x, inner.y + 16f + i * (rh + gap), inner.width, rh);
            if (cedSelKind == CedThing.None && DrawCedSpeedOptions(inner, Row, l))
                return;
            if (cedSelKind == CedThing.None)
            {
                CedSection(new Rect(inner.x, inner.y, inner.width, 12f), "TOOL OPTIONS", "nothing selected");
                if (cedTool == CellTool.Wall)
                {
                    cedThin = CedPairRow(Row(0), "WALL", "THICK 50", "THIN 25", cedThin ? 1 : 0, CrtStyle.Gold) == 1;
                    cedShiftDraw = CedPairRow(Row(1), "KIND", "STILL", "SHIFTING", cedShiftDraw ? 1 : 0, CrtStyle.Gold) == 1;
                    cedHollow = CedPairRow(Row(2), "SHAPE", "SOLID", "HOLLOW", cedHollow ? 1 : 0, CrtStyle.Gold) == 1;
                    Ui.Label(Row(3), cedHollow ? "Hollow: drag a box, get the four walls round it (H)." : cedShiftDraw ? "A shifting wall: select it to give it SLIDE, SPIN or MORPH." : cedThin ? "Thin: the cell's outer wall thickness, on the 25 grid." : "Drag to draw. Shift draws a new wall over one.", 9, CrtStyle.Muted, TextAnchor.MiddleLeft, false, true);
                }
                else if (cedTool == CellTool.Pit)
                {
                    cedFloorDraw = CedPairRow(Row(0), "DRAW", "PIT", "MOVING FLOOR", cedFloorDraw ? 1 : 0, CrtStyle.Gold) == 1;
                    Ui.Label(Row(1), cedFloorDraw ? "Drag a floor right over a pit: select it for its KIND and SLIDE, SPIN or MORPH." : CedToolHint(cedTool), 9, CrtStyle.Muted, TextAnchor.MiddleLeft, false, true);
                }
                else if (cedTool == CellTool.Laser)
                {
                    int n = CedLaserMoves.Length;
                    cedLaserMove = ((cedLaserMove + CedStepRow(Row(0), "MOTION", CedLaserMoveNames[cedLaserMove], CrtStyle.TrapRed)) % n + n) % n;
                    Ui.Label(Row(1), "Drag a beam from one end to the other.", 9, CrtStyle.Muted, TextAnchor.MiddleLeft);
                }
                else if (cedTool == CellTool.Odds)
                {
                    CedOddsRows(Row, 0, cedOdds, 0);
                }
                else if (cedTool == CellTool.Chest)
                {
                    int n = CedChestCodes.Length, code = CedChestCodes[cedChestKind];
                    cedChestKind = ((cedChestKind + CedStepRow(Row(0), "KIND", CedChestName(code), CedChestInk(code))) % n + n) % n;
                    cedNothing = CedNothingRow(Row(1), cedNothing);
                    Ui.Label(Row(2), code == CellLayout.ChestRandom ? "A kind rolled by rarity as the room is built." : "Click to place a chest anywhere.", 9, CrtStyle.Muted, TextAnchor.MiddleLeft, false, true);
                }
                else if (cedTool == CellTool.Enemy)
                {
                    int n = CedEnemyKinds;
                    var shown = CedSpawnOf(0, 0);
                    cedEnemy = ((cedEnemy + CedStepRow(Row(0), "KIND", CedSpawnKind(shown), CedSpawnColor(shown))) % n + n) % n;
                    cedEnemyCount = Mathf.Clamp(cedEnemyCount + CedStepRow(Row(1), "COUNT", "x" + cedEnemyCount, CrtStyle.Ink), 1, 8);
                    cedEnemyWake = Mathf.Clamp(cedEnemyWake + CedWakeStep * CedStepRow(Row(2), "ASLEEP", CedWakeName(cedEnemyWake), cedEnemyWake > 0 ? CrtStyle.Gold : CrtStyle.Ink), 0, CedWakeMax);
                    cedNothing = CedNothingRow(Row(3), cedNothing);
                    Ui.Label(Row(4), cedEnemyWake > 0 ? "Click to place. They sleep until a player enters the ring or one is hit." : shown.Random ? "Each one a random enemy of the faction as the room is built." : shown.Basic ? "The faction's " + FactionRoles.Blurb(shown.Role) + " as the room is built." : "Click to place. They sleep until seen.", 9, CrtStyle.Muted, TextAnchor.MiddleLeft, false, true);
                }
                else
                    Ui.Label(new Rect(inner.x, inner.y + 16f, inner.width, 44f), CedToolHint(cedTool), 10, CrtStyle.Muted, TextAnchor.UpperLeft, false, true);
                return;
            }

            var head = new Rect(inner.x, inner.y, inner.width, 14f);
            CedSection(head, "SELECTED: " + CedThingName(l, cedSelKind, cedSelIdx));
            if (DkKey(new Rect(head.xMax - 60f, head.y - 2f, 60f, 16f), "DELETE", false, FxCalm, size: 9, minSize: 8, danger: true, rawSize: true))
            {
                CedDeletePiece(l);
                return;
            }
            int[] v;
            if (cedSelKind == CedThing.Spawn)
            {
                var s = l.Spawns[cedSelIdx];
                int ei = CedEnemyIndexOf(s), n = CedEnemyKinds;
                int st = CedStepRow(Row(0), "KIND", CedSpawnKind(s), CedSpawnColor(s));
                int dc = CedStepRow(Row(1), "COUNT", "x" + s.Count, CrtStyle.Ink);
                int dw = CedStepRow(Row(2), "ASLEEP", CedWakeName(s.Wake), s.Wake > 0 ? CrtStyle.Gold : CrtStyle.Ink);
                int nn = CedNothingRow(Row(3), s.Nothing);
                if (st != 0 || dc != 0 || dw != 0 || nn != s.Nothing)
                {
                    CedPush();
                    cedEnemy = ((ei + st) % n + n) % n;
                    cedEnemyCount = Mathf.Clamp(s.Count + dc, 1, 8);
                    cedEnemyWake = Mathf.Clamp(s.Wake + CedWakeStep * dw, 0, CedWakeMax);
                    cedNothing = nn;
                    s = CedSpawnOf(s.X, s.Y);
                    l.Spawns[cedSelIdx] = s;
                }
                v = CedNumRow(Row(4), "SPOT", "p", new[] { "x", "y" }, new[] { s.X, s.Y }, new[] { 0, 0 }, new[] { CedFW, CedFH });
                if (v[0] != s.X || v[1] != s.Y)
                    l.Spawns[cedSelIdx] = s.At(v[0], v[1]);
                return;
            }
            var it = CedArray(l, cedSelKind)[cedSelIdx];
            switch (cedSelKind)
            {
                case CedThing.Wall:
                    v = CedNumRow(Row(0), "SPOT", "p", new[] { "x", "y" }, new[] { it[0], it[1] }, new[] { 0, 0 }, new[] { CedFW - it[2], CedFH - it[3] });
                    it[0] = v[0]; it[1] = v[1];
                    v = CedNumRow(Row(1), "SIZE", "s", new[] { "w", "h" }, new[] { it[2], it[3] }, new[] { 25, 25 }, new[] { CedFW - it[0], CedFH - it[1] });
                    it[2] = v[0]; it[3] = v[1];
                    var hint = Row(2);
                    Ui.Label(new Rect(hint.x, hint.y, hint.width - 96f, hint.height), "Drag a corner to resize.", 9, CrtStyle.Muted, TextAnchor.MiddleLeft, false, true);
                    if (DkToolKey(new Rect(hint.xMax - 92f, hint.y, 92f, hint.height), "MAKE SHIFTING", false, 8, false, CrtStyle.Gold))
                    {
                        CedPush();  // (the same box as a shifting wall: still until a switch goes on)
                        l.Walls = CedRemove(l.Walls, cedSelIdx);
                        CedAddThing(l, CedThing.Shifter, ShiftingWalls.Row(it[0], it[1], it[2], it[3]));
                        cedNote = "A shifting wall now: switch on SLIDE, SPIN or MORPH below.";
                    }
                    break;
                case CedThing.Shifter:
                {
                    var spot = Row(0);
                    if (DkToolKey(new Rect(spot.xMax - 74f, spot.y, 74f, spot.height), "TO WALL", false, 8, false, CrtStyle.Gold))
                    {
                        CedPush();  // (back to a plain wall: its base box, no motion)
                        l.Shifters = CedRemove(l.Shifters, cedSelIdx);
                        CedAddThing(l, CedThing.Wall, new[] { it[0], it[1], it[2], it[3] });
                        break;
                    }
                    v = CedNumRow(new Rect(spot.x, spot.y, spot.width - 78f, spot.height), "SPOT", "p", new[] { "x", "y" }, new[] { it[0], it[1] }, new[] { 0, 0 }, new[] { CedFW - it[2], CedFH - it[3] });
                    it[0] = v[0]; it[1] = v[1];
                    var nrow = DrawShiftPanel(Row, 1, it, "ced" + cedIndex + ":" + cedSelIdx, CedPush, CedFW, CedFH);
                    if (nrow != it)
                        l.Shifters[cedSelIdx] = nrow;
                    break;
                }
                case CedThing.Floor:
                {
                    var spot = Row(0);
                    var kind = FloorRows.KindOf(it);
                    if (DkToolKey(new Rect(spot.xMax - 92f, spot.y, 92f, spot.height), CedFloorKindNames[(int)kind], false, 8, false, kind == FloorKind.Crumbling ? CrtStyle.Warn : kind == FloorKind.Retracting ? CrtStyle.Danger : CrtStyle.Gold))
                    {
                        CedPush();  // (the next kind: PLATFORM, RETRACTING, CRUMBLING)
                        it[FloorRows.Kind] = ((int)kind + 1) % 3;
                    }
                    var motion = FloorRows.Motion(it);
                    v = CedNumRow(new Rect(spot.x, spot.y, spot.width - 96f, spot.height), "SPOT", "p", new[] { "x", "y" }, new[] { motion[0], motion[1] }, new[] { 0, 0 }, new[] { CedFW - motion[2], CedFH - motion[3] });
                    motion[0] = v[0]; motion[1] = v[1];
                    var nm = DrawShiftPanel(Row, 1, motion, "cedf" + cedIndex + ":" + cedSelIdx, CedPush, CedFW, CedFH);
                    var joined = FloorRows.Join(it[FloorRows.Kind], nm);
                    if (!System.Linq.Enumerable.SequenceEqual(joined, it))  // (only when something changed: the row stays the same array otherwise)
                        l.Floors[cedSelIdx] = joined;
                    break;
                }
                case CedThing.LowWall:
                {
                    bool tall = it[3] > it[2];
                    v = CedNumRow(Row(0), "SPOT", "p", new[] { "x", "y" }, new[] { it[0], it[1] }, new[] { 0, 0 }, new[] { CedFW - it[2], CedFH - it[3] });
                    it[0] = v[0]; it[1] = v[1];
                    var lr = Row(1);
                    int len = Mathf.Max(it[2], it[3]), room = tall ? CedFH - it[1] : CedFW - it[0];
                    int now = Mathf.Clamp(len + CellSnap * CedStepRow(new Rect(lr.x, lr.y, lr.width - 78f, lr.height), "LENGTH", (len / (float)CellWallSnap).ToString("0.#") + (len == CellWallSnap ? " SQUARE" : " SQUARES"), CrtStyle.Head), CellWallSnap, Mathf.Min(Game.LowWallLongest, room));
                    bool turn = DkToolKey(new Rect(lr.xMax - 74f, lr.y, 74f, lr.height), "TURN", false, 8, false, CrtStyle.Gold);
                    if (now != len || turn)
                    {
                        CedPush();
                        it[tall ? 3 : 2] = now;
                        if (turn)  // (about its middle)
                            l.LowWalls[cedSelIdx] = CedLowTurn(it);
                    }
                    break;
                }
                case CedThing.Pit:
                    v = CedNumRow(Row(0), "SPOT", "p", new[] { "x", "y" }, new[] { it[0], it[1] }, new[] { 0, 0 }, new[] { CedFW, CedFH });
                    it[0] = v[0]; it[1] = v[1];
                    if (it.Length == 3)
                        it[2] = CedNumRow(Row(1), "RADIUS", "r", new[] { "r" }, new[] { it[2] }, new[] { 25 }, new[] { 300 })[0];
                    else
                    {
                        v = CedNumRow(Row(1), "SIZE", "s", new[] { "w", "h" }, new[] { it[2], it[3] }, new[] { 50, 50 }, new[] { CedFW, CedFH });
                        it[2] = v[0]; it[3] = v[1];
                    }
                    break;
                case CedThing.Chest:
                {
                    int ci = Mathf.Max(0, Array.IndexOf(CedChestCodes, it[0])), n = CedChestCodes.Length, was = CellLayouts.ChestNothing(it);
                    int st = CedStepRow(Row(0), "KIND", CedChestName(it[0]), CedChestInk(it[0]));
                    int nn = CedNothingRow(Row(1), was);
                    if (st != 0 || nn != was)
                    {
                        CedPush();
                        cedChestKind = ((ci + st) % n + n) % n;
                        cedNothing = nn;
                        it = CedChestOf(it[1], it[2]);  // (a new row: its length follows NOTHING)
                        l.Chests[cedSelIdx] = it;
                    }
                    v = CedNumRow(Row(2), "SPOT", "p", new[] { "x", "y" }, new[] { it[1], it[2] }, new[] { 0, 0 }, new[] { CedFW, CedFH });
                    it[1] = v[0]; it[2] = v[1];
                    break;
                }
                case CedThing.SetTrap:
                    if (CedWireInspector(l, it, Row))
                        break;  // (a camera, pressure plate or door: CellEditorWiring.cs)
                    if (it[0] == (int)TrapKind.Laser)
                    {
                        v = CedNumRow(Row(0), "END A", "a", new[] { "x", "y" }, new[] { it[1], it[2] }, new[] { 0, 0 }, new[] { CedFW, CedFH });
                        it[1] = v[0]; it[2] = v[1];
                        v = CedNumRow(Row(1), "END B", "b", new[] { "x", "y" }, new[] { it[3], it[4] }, new[] { 0, 0 }, new[] { CedFW, CedFH });
                        it[3] = v[0]; it[4] = v[1];
                        int mi = 0;
                        for (int q = 0; q < CedLaserMoves.Length; q++)
                            if ((it.Length > 7 ? it[6] : 0) == CedLaserMoves[q][0] && (it.Length > 7 ? it[7] : 0) == CedLaserMoves[q][1]) mi = q;
                        int st = CedStepRow(Row(2), "MOTION", CedLaserMoveNames[mi], CrtStyle.TrapRed);
                        if (st != 0)
                        {
                            CedPush();
                            int n = CedLaserMoves.Length;
                            cedLaserMove = ((mi + st) % n + n) % n;
                            CedArray(l, CedThing.SetTrap)[cedSelIdx] = it = CedLaserOf(it[1], it[2], it[3], it[4], it[5]);
                        }
                        int b = CedPairRow(Row(3), "BEAT", "A", "B", it[5], CrtStyle.TrapRed);
                        if (b != it[5]) { CedPush(); it[5] = b; }
                    }
                    else if (it[0] == CellLayout.TrapOdds)
                    {
                        v = CedNumRow(Row(0), "SPOT", "p", new[] { "x", "y" }, new[] { it[1], it[2] }, new[] { 0, 0 }, new[] { CedFW, CedFH });
                        it[1] = v[0]; it[2] = v[1];
                        v = CedNumRow(Row(1), "SIZE", "s", new[] { "w", "h" }, new[] { it[3], it[4] }, new[] { 50, 50 }, new[] { CedFW, CedFH });
                        it[3] = v[0]; it[4] = v[1];
                        if (it.Length < 9)
                            CedArray(l, CedThing.SetTrap)[cedSelIdx] = it = new[] { it[0], it[1], it[2], it[3], it[4], it[5], 0, 0, 0 };
                        CedOddsRows(Row, 2, it, 6, true, false);  // (one row: spikes / slow / pit by colour; the header shows what's empty, a click on the square flips its beat)
                        Ui.Label(Row(3), "Spikes, slow, turret. Click it to flip its beat (" + (it[5] == 0 ? "A)." : "B)."), 9, CrtStyle.Muted, TextAnchor.MiddleLeft);
                    }
                    else if (it[0] == (int)TrapKind.Turret)
                    {
                        v = CedNumRow(Row(0), "SPOT", "p", new[] { "x", "y" }, new[] { it[1], it[2] }, new[] { 0, 0 }, new[] { CedFW, CedFH });
                        it[1] = v[0]; it[2] = v[1];
                        Ui.Label(Row(1), "It sits in the wall straight out from here.", 9, CrtStyle.Muted, TextAnchor.MiddleLeft);
                    }
                    else
                    {
                        v = CedNumRow(Row(0), "SPOT", "p", new[] { "x", "y" }, new[] { it[1], it[2] }, new[] { 0, 0 }, new[] { CedFW, CedFH });
                        it[1] = v[0]; it[2] = v[1];
                        v = CedNumRow(Row(1), "SIZE", "s", new[] { "w", "h" }, new[] { it[3], it[4] }, new[] { 50, 50 }, new[] { CedFW, CedFH });
                        it[3] = v[0]; it[4] = v[1];
                        if (it[0] == (int)TrapKind.Spike)
                        {
                            int b = CedPairRow(Row(2), "BEAT", "A", "B", it[5], CrtStyle.TrapRed);
                            if (b != it[5]) { CedPush(); it[5] = b; }
                        }
                    }
                    break;
            }
        }

        static int CedOddsSum(int[] t) => (t.Length > 6 ? t[6] : 0) + (t.Length > 7 ? t[7] : 0) + (t.Length > 8 ? t[8] : 0);
        static readonly string[] CedOddsNames = { "SPIKES", "SLOW", "PIT" };
        static readonly Color[] CedOddsInks = { CrtStyle.TrapRed, CrtStyle.TrapViolet, CrtStyle.Gold };

        /// A trap square's odds as four rows from `first`: spike, slow, pit (each steps by 10, the three stay at most 100 together) and what is
        /// left, empty. `odds[at..at+2]` change in place; `undo` pushes an undo step before a change (a selected square).
        void CedOddsRows(Func<int, Rect> Row, int first, int[] odds, int at, bool undo = false, bool emptyRow = true)
        {
            var one = Row(first);
            float seg = (one.width - 52f) / 3f;
            if (!emptyRow)  // (compact: the three on one ODDS row, for a selected square)
                Ui.Label(new Rect(one.x, one.y, 50f, one.height), "ODDS", 9, CrtStyle.Desc, TextAnchor.MiddleLeft, true);
            for (int k = 0; k < 3; k++)
            {
                int st = 0;
                if (emptyRow)
                    st = CedStepRow(Row(first + k), CedOddsNames[k], odds[at + k] + "%", CedOddsInks[k]);
                else
                {
                    var r0 = new Rect(one.x + 52f + k * seg, one.y, seg - 3f, one.height);
                    if (DkTinyKey(new Rect(r0.x, r0.y, 16f, r0.height), "<", false, 11, CrtStyle.Head)) st = -1;
                    if (DkTinyKey(new Rect(r0.xMax - 16f, r0.y, 16f, r0.height), ">", false, 11, CrtStyle.Head)) st = 1;
                    Ui.Label(new Rect(r0.x + 16f, r0.y, r0.width - 32f, r0.height), odds[at + k] + "%", 9, CedOddsInks[k], TextAnchor.MiddleCenter, true);
                }
                if (st == 0)
                    continue;
                int others = odds[at] + odds[at + 1] + odds[at + 2] - odds[at + k];
                int nv = Mathf.Clamp(odds[at + k] + st * 10, 0, Mathf.Max(0, 100 - others));
                if (nv == odds[at + k])
                    continue;
                if (undo)
                    CedPush();
                odds[at + k] = nv;
            }
            int empty = 100 - odds[at] - odds[at + 1] - odds[at + 2];
            if (!emptyRow)
                return;
            var r = Row(first + 3);
            Ui.Label(new Rect(r.x, r.y, 70f, r.height), "EMPTY", 9, CrtStyle.Muted, TextAnchor.MiddleLeft, true);
            Ui.Label(new Rect(r.x + 52f, r.y, 40f, r.height), empty + "%", 10, empty < 0 ? CrtStyle.Danger : CrtStyle.Ink, TextAnchor.MiddleLeft, true);
            Ui.Label(new Rect(r.x + 92f, r.y, r.width - 92f, r.height), "drag out a square: each room rolls it", 9, CrtStyle.Muted, TextAnchor.MiddleLeft);
        }

        /// A content set tag's colour (Docs/CellContentSets.md): a tier's as the mystery doors show it (MysteryTierColor), Combat red, Loot gold;
        /// a set with several tags takes its first tier's, else Combat's, else Loot's.
        static Color CedSetInk(SetTag t) => (t & SetTag.Tier1) != 0 ? MysteryTierColor(MysteryTier.I) : (t & SetTag.Tier2) != 0 ? MysteryTierColor(MysteryTier.II)
            : (t & SetTag.Tier3) != 0 ? MysteryTierColor(MysteryTier.III) : (t & SetTag.Combat) != 0 ? CrtStyle.Danger : (t & SetTag.Loot) != 0 ? CrtStyle.Gold : CrtStyle.Ink;

        /// TAGS, on two rows (owner Dec 5: readable in Unity): PIECES (PLAIN COMBAT LOOT, for placed pieces) and TIERS (I II III, mystery
        /// rooms). A set keeps at least one.
        void DrawCedTagRow(Rect r, CellSet set)
        {
            for (int row = 0; row < 2; row++)
            {
                var rr = new Rect(r.x, r.y + row * 23f, r.width, r.height);
                Ui.Label(new Rect(rr.x, rr.y, 50f, rr.height), row == 0 ? "PIECES" : "TIERS", 9, CrtStyle.Desc, TextAnchor.MiddleLeft, true);
                var keys = DkStack.Cells(new Rect(rr.x + 52f, rr.y, rr.width - 52f, rr.height), 3, 3f);
                for (int k = 0; k < 3; k++)
                {
                    int i = row * 3 + k;
                    var tag = CellSets.Tags[i];
                    bool on = (set.Tag & tag) != 0;
                    if (DkTinyKey(keys[k], CellSets.TagNames[i].Replace("TIER ", ""), on, 9, on ? CedSetInk(tag) : CrtStyle.Dim) && (!on || set.Tag != tag))
                    {
                        CedPush();
                        set.Tag ^= tag;
                        cedNote = "This set's tags: " + CellSets.TagName(set.Tag) + ". " + ((set.Tag & SetTag.Loot) != 0 && (set.Tag & (SetTag.Plain | SetTag.Combat)) != 0
                            ? "A set tagged LOOT with COMBAT (or PLAIN) is the whole room for a Combat + Loot (or Loot) piece." : "Click a tag to add or remove it.");
                    }
                }
            }
        }

        /// THIS LAYOUT: its name (your templates can be renamed) and its content sets.
        void DrawCedLayoutBox(Rect box, CellLayout l)
        {
            DkSub(box);
            var inner = new Rect(box.x + 6f, box.y + 4f, box.width - 12f, box.height - 8f);
            int inRooms = RoomDesigns.UsedIn(CellLayouts.All[cedIndex].Name).Count;
            bool fresh = CellLayoutEdits.IsNew(cedIndex);
            string who = fresh ? "yours, new" : CellLayouts.All[cedIndex].Made ? "yours" : "built in";
            CedSection(new Rect(inner.x, inner.y, inner.width, 12f), "THIS LAYOUT", who + (inRooms > 0 ? " · in " + inRooms + " room" + (inRooms == 1 ? "" : "s") : " · in no room"));
            var nameRow = new Rect(inner.x, inner.y + 16f, inner.width, 20f);
            Ui.Label(new Rect(nameRow.x, nameRow.y, 50f, 20f), "NAME", 9, CrtStyle.Desc, TextAnchor.MiddleLeft, true);
            var nf = new Rect(nameRow.x + 52f, nameRow.y, nameRow.width - 52f, 20f);
            if (fresh)  // (a new cell of yours, not in the code yet: its name can change; your rooms follow it)
            {
                string nn = DkField(nf, l.Name, 28, 11).Replace("\t", " ").Replace("\"", "'");
                if (nn != l.Name && nn.Trim().Length > 0 && !Array.Exists(CellLayouts.All, m => m.Name == nn))
                    CedRenameNew(cedIndex, nn);
            }
            else
                Ui.Label(nf, l.Name, 11, CrtStyle.Ink, TextAnchor.MiddleLeft, true);
            DrawCedSetRow(new Rect(inner.x, nameRow.yMax + 3f, inner.width, 20f), l);
            var row3 = new Rect(inner.x, nameRow.yMax + 26f, inner.width, 20f);
            var row4 = new Rect(inner.x, row3.yMax + 26f, inner.width, 20f);  // (under TAGS' two rows)
            if (l.ActiveSet >= 0 && l.ActiveSet < l.Sets.Length)
            {
                var shown = l.Sets[l.ActiveSet];
                if (!string.IsNullOrEmpty(shown.Room))  // (a room's tier variant: edited from its room, Docs/RoomTiers.md)
                {
                    Ui.Label(row3, "ROOM " + shown.Room.ToUpperInvariant() + " · " + CellSets.TagName(shown.Tag) + " · VARIANT " + shown.Variant, 9, CedSetInk(shown.Tag), TextAnchor.MiddleLeft, true);
                    Ui.Label(row4, "a room's tier variant: edit it on the ROOMS tab (its tier, EDIT)", 8, CrtStyle.Muted, TextAnchor.MiddleLeft);
                }
                else
                {
                    DrawCedTagRow(row3, shown);
                    DrawCedSetWeightRow(row4, l);
                }
            }
            else
                Ui.Label(row3, l.Sets.Length == 0 ? "BASE: the only contents. + makes a set (other traps, enemies, loot on the same walls)."
                    : "BASE: what a room uses when none of the sets fits it.", 8, CrtStyle.Muted, TextAnchor.UpperLeft, false, true);
        }

        /// The shown set's WEIGHT (its share among the cell's sets of its tags; 0: kept, never rolled) and DELETE SET.
        void DrawCedSetWeightRow(Rect r, CellLayout l)
        {
            int on = l.ActiveSet;
            var set = l.Sets[on];
            Ui.Label(new Rect(r.x, r.y, 50f, r.height), "WEIGHT", 9, CrtStyle.Desc, TextAnchor.MiddleLeft, true);
            int w = Mathf.Min(5, RdWeight(new Rect(r.x + 52f, r.y, 78f, r.height), set.Weight));
            if (w != set.Weight)
            {
                CedPush();
                set.Weight = w;
            }
            Ui.Label(new Rect(r.x + 134f, r.y, r.width - 200f, r.height), w == 0 ? "never rolls" : "", 8, CrtStyle.Muted, TextAnchor.MiddleLeft);
            if (DkTinyKey(new Rect(r.xMax - 64f, r.y, 64f, r.height), "DELETE", false, 9, CrtStyle.Danger, true))
            {
                CedPush();
                CellSets.Show(l, -1);
                var list = new List<CellSet>(l.Sets);
                list.RemoveAt(on);
                l.Sets = list.ToArray();
                CedSelect(CedThing.None, -1);
                cedNote = "Set " + (on + 1) + " deleted (UNDO brings it back). The canvas shows the BASE.";
            }
        }

        /// SET (Docs/CellContentSets.md), one row: a chip for the BASE and one per set (its number, in its tags' colour; a room's tier variant
        /// in its tier's colour, dim: edited on the ROOMS tab), a click shows that one on the canvas (the walls are the same for all), and +
        /// (a new set copied from the canvas). The shown set's TAGS, WEIGHT and DELETE SET are on the rows under it.
        void DrawCedSetRow(Rect r, CellLayout l)
        {
            int n = l.Sets.Length, on = l.ActiveSet;
            Ui.Label(new Rect(r.x, r.y, 30f, r.height), "SET", 9, CrtStyle.Desc, TextAnchor.MiddleLeft, true);
            var add = new Rect(r.xMax - 26f, r.y, 26f, r.height);
            float x0 = r.x + 32f, room = add.x - 3f - x0;
            const float baseW = 46f, chipW = 26f, g = 2f;
            int fit = Mathf.Max(1, (int)((room - baseW - g) / (chipW + g)));
            int first = n <= fit ? 0 : Mathf.Clamp(on - fit / 2, 0, n - fit);
            int to = int.MinValue;
            if (DkTinyKey(new Rect(x0, r.y, baseW, r.height), "BASE", on < 0 || on >= n, 10, CrtStyle.Head) && on >= 0 && on < n)
                to = -1;
            float x = x0 + baseW + g;
            for (int i = first; i < n && i < first + fit; i++)
            {
                var st = l.Sets[i];
                bool roomSet = !string.IsNullOrEmpty(st.Room);
                var ink = CedSetInk(st.Tag);
                if (DkTinyKey(new Rect(x, r.y, chipW, r.height), (i + 1).ToString(), i == on, 10, roomSet && i != on ? ink.WithAlpha(0.5f) : ink) && i != on)
                    to = i;
                x += chipW + g;
            }
            if (n > fit)
                Ui.Label(new Rect(x, r.y, add.x - x, r.height), first + fit < n ? "›" : "", 10, CrtStyle.Muted, TextAnchor.MiddleLeft, true);
            if (to != int.MinValue)
            {
                CellSets.Show(l, to);
                CedSelect(CedThing.None, -1);
                cedNote = to < 0 ? "Editing the BASE contents: rooms use them when no set fits. The walls are shared by every set."
                    : !string.IsNullOrEmpty(l.Sets[to].Room) ? "Set " + (to + 1) + " is room " + l.Sets[to].Room + "'s tier variant: best edited on the ROOMS tab, where the whole room shows."
                    : "Editing set " + (to + 1) + " (" + CellSets.TagName(l.Sets[to].Tag) + "): traps, enemies and loot you place now belong to it. The walls are shared.";
            }
            bool was = GUI.enabled;
            GUI.enabled = was && n < CellSets.MaxSets;
            if (DkTinyKey(add, "+", false, 12, CrtStyle.Head))
            {
                CedPush();
                bool set = on >= 0 && on < n && string.IsNullOrEmpty(l.Sets[on].Room);
                var t = set ? l.Sets[on].Tag : SetTag.Plain;
                var c = CellSets.Of(l, t);
                l.Sets = new List<CellSet>(l.Sets) { c }.ToArray();  // (a copy of what the canvas shows)
                CellSets.Show(l, l.Sets.Length - 1);
                cedNote = "Set " + l.Sets.Length + ": a new " + CellSets.TagName(t) + " set, copied from the canvas. TAGS sets what it's for (several at once), WEIGHT its share. SAVE keeps it.";
            }
            GUI.enabled = was;
        }

        /// A new cell's name changed: the pile, the working copy, the cells kept out of the roll and your rooms' picks follow it.
        void CedRenameNew(int i, string nn)
        {
            string old = CellLayouts.All[i].Name;
            CellLayouts.All[i].Name = nn;
            if (cedHistory.TryGetValue(old, out var hist)) { cedHistory.Remove(old); cedHistory[nn] = hist; }
            if (cedWork != null && i < cedWork.Length && cedWork[i] != null) cedWork[i].Name = nn;
            foreach (var d in RoomDesigns.All)
            {
                foreach (var sl in d.Slots)
                    for (int k = 0; k < sl.Count; k++) if (sl[k].Cell == old) sl[k] = new RoomPick(nn, sl[k].Weight, sl[k].Rot);
                foreach (var st in d.SetList)
                    for (int k = 0; k < st.Cells.Count; k++) if (st.Cells[k].Cell == old) st.Cells[k] = new RoomPick(nn, st.Cells[k].Weight, st.Cells[k].Rot);
            }
            if (rdFromCell == old) rdFromCell = nn;
            CellLayouts.ForgetTurned();
        }

        /// REVERT: the cell back to its last save (UNDO takes it back again).
        void CedRevert()
        {
            CedPush();
            CedReplace(CellLayoutEdits.Clone(CellLayouts.All[cedIndex]));
            cedNote = "Back to the last save.";
            CedSelect(CedThing.None, -1);
        }

        /// The action bar: UNDO / REDO / MORE (REVERT, CLEAR, COPY CODE, FOLDER, DELETE CELL), then TEST / SAVE.
        void DrawCedActions(Rect area, CellLayout l)
        {
            bool anyDirty = cedTested;
            for (int i = 0; i < cedWork.Length; i++)
                anyDirty |= CedDirty(i);
            DrawCedActionBar(area, cedUndo.Count > 0 || cedDeleted != null, CedUndo, cedRedo.Count > 0, CedRedoStep, cedRot > 0 ? "TEST " + cedRot * 90 + "°" : "TEST", true, CedTestCell,
                "SAVE", anyDirty, CedSave, new List<CedItem>
                {
                    Item("REVERT", CedRevert, "to the last save"),
                    Item("COPY CODE", () =>
                    {
                        // (the layout as you have it now, as its exact code entry: paste it to Claude to put in the game verbatim)
                        GUIUtility.systemCopyBuffer = LayoutFold.CopyText(l);
                        cedNote = "Copied " + l.Name + "'s code (" + CellGen.Count(l) + " things) to the clipboard: paste it to Claude to put in the game as is.";
                    }, "for Claude"),
                    FolderItem(),
                    Item("CLEAR CANVAS", () =>
                    {
                        CedPush();
                        l.Walls = new int[0][];
                        l.SetTraps = new int[0][]; l.Pits = new int[0][]; l.Chests = new int[0][]; l.Spawns = new SetSpawn[0];
                        l.Shifters = new int[0][]; l.Floors = new int[0][]; l.LowWalls = new int[0][];  // (shifting walls, moving floors and low walls too)
                        CedSelect(CedThing.None, -1);
                    }, "", true),
                    Item(cedDeleteArm == cedIndex ? "DELETE CELL: SURE?" : "DELETE CELL", CedDeleteNew, CellLayoutEdits.IsNew(cedIndex) ? (cedDeleteArm == cedIndex ? "press again" : "not saved yet") : "saved cells stay", true, !CellLayoutEdits.IsNew(cedIndex)),
                });
        }

        // --- The canvas bar -------------------------------------------------------------------------------------------------

        /// The canvas bar, one row: TURN, MIRROR X / Y, VIEW (the layers, each with how many it holds), the problems chip, and ROLL /
        /// REMIX (a whole room: its shape).
        void DrawCedCanvasBar(Rect bar, CellLayout l, List<CellProblem> problems)
        {
            var turn = new Rect(bar.x, bar.y, 66f, bar.height);
            bool wasOn = GUI.enabled;
            GUI.enabled = wasOn && !cedWholeOn;  // (a whole room is drawn as the room lies)
            if (DkKey(turn, "TURN " + (cedWholeOn ? 0 : cedRot * 90) + "°", cedRot > 0 && !cedWholeOn, 9))
                cedRot = (cedRot + 1) & 3;
            GUI.enabled = wasOn;
            var mx = new Rect(turn.xMax + 4f, bar.y, 68f, bar.height);
            var my = new Rect(mx.xMax + 4f, bar.y, 68f, bar.height);
            if (DkTintKey(mx, "MIRROR X", CrtStyle.Gold, cedMirrorX, 9)) cedMirrorX = !cedMirrorX;
            if (DkTintKey(my, "MIRROR Y", CrtStyle.Gold, cedMirrorY, 9)) cedMirrorY = !cedMirrorY;
            var view = new Rect(my.xMax + 4f, bar.y, 64f, bar.height);
            int[] counts = { l.Walls.Length + (l.LowWalls ?? new int[0][]).Length, l.SetTraps.Length, l.Pits.Length, l.Chests.Length, l.Spawns.Length, -1 };
            var layers = new List<CedItem>();
            for (int i = 0; i < CedLayerNames.Length; i++)
            {
                int bit = 1 << i;
                layers.Add(new CedItem { Name = CedLayerNames[i], Hint = ((cedHidden & bit) == 0 ? "" : "hidden  ") + (counts[i] >= 0 ? counts[i].ToString() : ""), On = (cedHidden & bit) == 0, Stay = true, Do = () => cedHidden ^= bit });
            }
            int hidden = 0;
            for (int i = 0; i < CedLayerNames.Length; i++) if ((cedHidden & (1 << i)) != 0) hidden++;
            DrawCedPopKey(view, CedPop.View, hidden > 0 ? "VIEW " + (CedLayerNames.Length - hidden) + "/" + CedLayerNames.Length : "VIEW", hidden > 0 ? CrtStyle.Warn : (Color?)null, layers, false, 150f, "LAYERS");
            var pr = cedWholeOn ? DrawCedWholeBarKeys(new Rect(view.xMax + 6f, bar.y, bar.xMax - view.xMax - 6f, bar.height))
                : DrawCedGenKeys(new Rect(view.xMax + 6f, bar.y, bar.xMax - view.xMax - 6f, bar.height), l);
            if (problems.Count == 0)
                Ui.Label(pr, "OK", 9, CrtStyle.Head.WithAlpha(0.7f), TextAnchor.MiddleCenter, true);
            else
            {
                cedProbFocus %= problems.Count;
                string t = "! " + problems.Count;  // (which one is shown, and its text: the note under THIS LAYOUT; a click shows the next)
                if (DkDangerKey(pr, t, true, 10))
                    cedProbFocus = (cedProbFocus + 1) % problems.Count;
            }
        }
    }
}
