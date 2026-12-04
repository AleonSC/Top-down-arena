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
        enum CedThing { None, Wall, Sleeper, Trap, Loot, SetTrap, Pit, Chest, Spawn, Shifter, Floor }

        /// The layers the chips over the canvas show or hide (a hidden layer is neither drawn nor clicked).
        enum CedLayer { Walls, Slots, Traps, Pits, Chests, Enemies, Lanes }
        static readonly string[] CedLayerNames = { "WALLS", "SLOTS", "TRAPS", "PITS", "CHESTS", "ENEMIES", "LANES" };

        CedThing cedSelKind;
        int cedSelIdx = -1;
        int cedHidden;                              // hidden layers (bit per CedLayer)
        bool cedThin;                               // the WALL tool draws thin walls: the cell's outer wall thickness (25), on the 25 grid
        bool cedShiftDraw;                          // the WALL tool draws shifting walls (`CellLayout.Shifters`, ShiftWallPanel.cs)
        int cedShiftMove = -1;                      // a shifting wall being dragged (its index), grabbed at cedSetGrab from cedSetOrig
        bool cedShiftHandle;                        // ...or its slide's end handle
        bool cedShiftFloor;                         // ...a moving floor's (`CellLayout.Floors`), not a shifting wall's
        bool cedFloorDraw;                          // the PIT tool draws moving floors (`CellLayout.Floors`, Docs/MovingFloors.md)
        static readonly string[] CedFloorKindNames = { "PLATFORM", "RETRACTING", "CRUMBLING" };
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
        static readonly CedTile[] CedBuildTiles = { Tile(CellTool.Wall, "WALL", KeyCode.Alpha1, CrtStyle.Gold), Tile(CellTool.Pit, "PIT", KeyCode.Alpha2, CrtStyle.Neutral),
            Tile(CellTool.Select, "SELECT", KeyCode.V, CrtStyle.Neutral),
            Tile(CellTool.Stamp, "STAMP", KeyCode.B, CrtStyle.Neutral) };
        static readonly CedTile[] CedSlotTiles = { Tile(CellTool.Sleeper, "SLEEPER", KeyCode.Alpha4, CrtStyle.Head), Tile(CellTool.Trap, "TRAP SLOT", KeyCode.Alpha5, CrtStyle.Head),
            Tile(CellTool.WallTrap, "WALL SLOT", KeyCode.Alpha6, CrtStyle.Head), Tile(CellTool.Loot, "LOOT", KeyCode.Alpha7, CrtStyle.Head),
            Tile(CellTool.Odds, "TRAP ODDS", KeyCode.U, CrtStyle.Warn) };
        static readonly CedTile[] CedSetTiles = { Tile(CellTool.Spikes, "SPIKES", KeyCode.Q, CrtStyle.TrapRed), Tile(CellTool.Slow, "SLOW", KeyCode.W, CrtStyle.TrapViolet),
            Tile(CellTool.Trapdoor, "TRAPDOOR", KeyCode.G, CrtStyle.Ink), Tile(CellTool.Turret, "TURRET", KeyCode.E, CrtStyle.TrapRed), Tile(CellTool.Laser, "LASER", KeyCode.R, CrtStyle.TrapRed),
            Tile(CellTool.Chest, "CHEST", KeyCode.T, CrtStyle.Gold), Tile(CellTool.Enemy, "ENEMY", KeyCode.Y, CrtStyle.Head) };

        static string CedKeyName(KeyCode k) => k >= KeyCode.Alpha0 && k <= KeyCode.Alpha9 ? ((int)(k - KeyCode.Alpha0)).ToString() : k.ToString();

        /// Every drag and pick let go (a new layout, tab or undo).
        void CedResetDrag()
        {
            cedDragging = false; cedMoveSet = -1; cedWallIdx = -1; cedCorner = -1; cedPlating = false; cedSetMove = -1; cedPitMove = -1;
            cedLasering = false; cedObjMove = -1; cedShiftMove = -1; cedShiftHandle = false; cedShiftFloor = false;
            cedBoxes.Clear(); cedBoxing = false; cedGroupMove = false;  // (CellEditorSpeed.cs)
            cedSelKind = CedThing.None; cedSelIdx = -1;
            cedNumId = "";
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
        static int[][] CedArray(CellLayout l, CedThing k) => k == CedThing.Wall ? l.Walls : k == CedThing.Sleeper ? l.Sleepers : k == CedThing.Trap ? l.Traps
            : k == CedThing.Loot ? l.Loot : k == CedThing.SetTrap ? l.SetTraps : k == CedThing.Pit ? l.Pits : k == CedThing.Chest ? l.Chests
            : k == CedThing.Shifter ? (l.Shifters ?? (l.Shifters = new int[0][])) : k == CedThing.Floor ? (l.Floors ?? (l.Floors = new int[0][])) : null;

        static void CedSetArray(CellLayout l, CedThing k, int[][] a)
        {
            switch (k)
            {
                case CedThing.Wall: l.Walls = a; break;
                case CedThing.Sleeper: l.Sleepers = a; break;
                case CedThing.Trap: l.Traps = a; break;
                case CedThing.Loot: l.Loot = a; break;
                case CedThing.SetTrap: l.SetTraps = a; break;
                case CedThing.Pit: l.Pits = a; break;
                case CedThing.Chest: l.Chests = a; break;
                case CedThing.Shifter: l.Shifters = a; break;
                case CedThing.Floor: l.Floors = a; break;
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

        /// Put a new item in (pushing undo first is the caller's), mirror it, and select it.
        void CedAddThing(CellLayout l, CedThing k, int[] item)
        {
            var a = CedArray(l, k);
            CedSetArray(l, k, CedAdd(a, item));
            int idx = a.Length;
            CedMirrorLast(l, k);
            CedSelect(k, idx);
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
            if (cedUndo.Count == 0)
                return;
            cedRedo.Add(CellLayoutEdits.Clone(CedLayout()));
            CedReplace(cedUndo[cedUndo.Count - 1]);
            cedUndo.RemoveAt(cedUndo.Count - 1);
            CedSelect(CedThing.None, -1);
        }

        void CedRedoStep()
        {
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
            if (CedSpeedKeys(l, e)) { e.Use(); return; }  // (picks, copy / paste, stamps: CellEditorSpeed.cs)
            if (ctrl && k == KeyCode.Z) { if (e.shift) CedRedoStep(); else CedUndo(); e.Use(); return; }
            if (ctrl && k == KeyCode.Y) { CedRedoStep(); e.Use(); return; }
            if (ctrl && k == KeyCode.S) { CedSave(); e.Use(); return; }
            if (ctrl)
                return;
            foreach (var group in new[] { CedBuildTiles, CedSlotTiles, CedSetTiles })
                foreach (var t in group)
                    if (t.Key == k)
                    {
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
            foreach (var w in l.Shifters ?? new int[0][])  // (shifting walls: their base box, in gold)
                Ui.Fill(new Rect(r.x + w[0] * k, r.y + w[1] * k, Mathf.Max(1f, w[2] * k), Mathf.Max(1f, w[3] * k)), CrtStyle.Gold.WithAlpha(0.7f));
            CrtKit.Frame(r, 1f, CrtStyle.Ink.WithAlpha(0.35f));
        }

        void CedPickLayout(int index)
        {
            rdFromRoom = false;  // (another cell picked: no longer from a room's slot; RdEditCell sets it again)
            cedWholeOn = false;
            cedIndex = index;
            cedUndo.Clear();
            cedRedo.Clear();
            CedResetDrag();
            GUIUtility.keyboardControl = 0;  // (out of the search field: the keys work again)
        }

        void DrawCedList(Rect area)
        {
            var search = new Rect(area.x, area.y, area.width, 24f);
            cedSearch = DkField(search, cedSearch, 30, 11);
            if (cedSearch.Length == 0)
                Ui.Label(new Rect(search.x + 8f, search.y, search.width - 8f, search.height), "Search layouts...", 11, CrtStyle.Muted, TextAnchor.MiddleLeft);
            var keys = new Rect[4];  // (two rows: NEW, AS NEW over DELETE, IMPORT)
            var kr1 = DkStack.Cells(new Rect(area.x, area.yMax - 50f, area.width, 23f), 2, 4f);
            var kr2 = DkStack.Cells(new Rect(area.x, area.yMax - 24f, area.width, 23f), 2, 4f);
            keys[0] = kr1[0]; keys[1] = kr1[1]; keys[2] = kr2[0]; keys[3] = kr2[1];
            var whole = new Rect(area.x, area.yMax - 76f, area.width, 23f);  // (WHOLE ROOM: a blank room shape to draw as one, RoomWholeUi.cs)
            if (DkTintKey(whole, "WHOLE ROOM", CrtStyle.Gold, cedShapePop, 10))
                cedShapePop = !cedShapePop;
            cedShapeAt = whole;
            var chipRow = new Rect(area.x, search.yMax + 3f, area.width, 16f);
            if (DrawCellFilterChips(chipRow, ref cedFilter))
                cedListScroll = 0;
            var list = new Rect(area.x, chipRow.yMax + 4f, area.width, whole.y - chipRow.yMax - 8f);

            // the rows: headers and layouts, filtered by the search
            var rows = new List<int>();  // >= 0 a built-in layout, -1 - i your template i, -100 - g a header (0 open, 1 room-like, 2 mine)
            string q = cedSearch.Trim().ToLowerInvariant();
            var used = new Dictionary<string, int>();  // (how many of your rooms use each cell)
            foreach (var d in RoomDesigns.All)
            {
                var names = new HashSet<string>();
                foreach (var sl in d.Slots) foreach (var p in sl) names.Add(p.Cell);
                if (d.Sets) { names.Clear(); foreach (var st in d.SetList) foreach (var p in st.Cells) names.Add(p.Cell); }
                foreach (var n in names)
                    used[n] = used.TryGetValue(n, out int u) ? u + 1 : 1;
            }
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
            const float rowH = 20f, headH = 16f;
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
                    Ui.Label(new Rect(list.x, list.yMax - 12f, list.width, 12f), "scroll for " + (rows.Count - ri) + " more", 8, CrtStyle.Muted, TextAnchor.MiddleRight);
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
                Ui.Label(new Rect(row.x + h + 4f, row.y, row.width - h - 50f, h), lay.Name, 10, on ? Color.white : mine ? CrtStyle.Head : CrtStyle.Desc, TextAnchor.MiddleLeft, true);
                if (fresh) DkTag(DkTagAt(row.xMax - 4f, row.center.y, "NEW", 8, 12f), "NEW", CrtStyle.Head, 8);  // (not saved yet)
                else if (edited) DkTag(DkTagAt(row.xMax - 4f, row.center.y, "EDITED", 8, 12f), "EDITED", CrtStyle.Gold, 8);
                else if (used.ContainsKey(lay.Name))
                {
                    string ut = "IN " + used[lay.Name];
                    DkTag(DkTagAt(row.xMax - 4f, row.center.y, ut, 8, 12f), ut, CrtStyle.Head, 8);
                }
                else if (!mine && RoomDesigns.NoRoll.Contains(lay.Name))
                    DkTag(DkTagAt(row.xMax - 4f, row.center.y, "ROOMS", 8, 12f), "ROOMS", CrtStyle.Gold, 8);
                else if ((lay.Sets?.Length ?? 0) > 0)  // (its content sets: Docs/CellContentSets.md)
                {
                    string tt = lay.Sets.Length + (lay.Sets.Length == 1 ? " SET" : " SETS");
                    DkTag(DkTagAt(row.xMax - 4f, row.center.y, tt, 8, 12f), tt, CrtStyle.Gold, 8);
                }
            }

            if (DkTintKey(keys[3], "IMPORT", CrtStyle.Head, false, 10))
                CedImportDrafts();  // (Docs/CellDrafts/*.txt: CellEditorSpeed.cs)

            // NEW (a blank cell), AS NEW (this cell as you have it now, a new cell; this one left as saved), DELETE (a new cell of
            // yours goes; a saved one is marked for deletion), IMPORT (text drafts): every one a cell of the pile, in any room's picker
            if (DkTintKey(keys[0], "NEW", CrtStyle.Head, false, 10))
                CedNewCell(CellGen.Empty("Cell"), "A blank cell in the pile (MINE), ready for any room. SAVE keeps it.");
            if (DkTintKey(keys[1], "AS NEW", CrtStyle.Head, false, 10))
            {
                var c = CellLayoutEdits.Clone(CedLayout());
                string from = CellLayouts.All[cedIndex].Name;
                if (cedWork != null && cedIndex < cedWork.Length) cedWork[cedIndex] = null;  // (the original keeps what's saved)
                c.Name = from;
                CedNewCell(c, "Kept as a new cell; " + from + " is left as saved.");
            }
            string nm = CellLayouts.All[cedIndex].Name;
            if (CellLayoutEdits.IsNew(cedIndex))
            {
                if (DkDangerKey(keys[2], "DELETE", false, 10))
                {
                    int inRooms = RoomDesigns.UsedIn(nm).Count;
                    CellLayouts.Remove(cedIndex);
                    RoomDesigns.NoRoll.Remove(nm);
                    if (cedWork != null && cedIndex < cedWork.Length) { var w = new List<CellLayout>(cedWork); w.RemoveAt(cedIndex); cedWork = w.ToArray(); }
                    CedPickLayout(Mathf.Max(0, cedIndex - 1));
                    cedNote = nm + " is gone" + (inRooms > 0 ? " (it was in " + inRooms + " rooms: their slots show a problem)." : ".");
                }
            }
            else
            {
                bool was = GUI.enabled;
                GUI.enabled = false;  // (a saved cell is in the code: only a new one goes from here)
                DkDangerKey(keys[2], "DELETE", false, 10);
                GUI.enabled = was;
            }
        }

        /// A new cell of yours at the end of the pile, kept out of the old roll (for your rooms), opened in the editor.
        int CedNewCell(CellLayout l, string note)
        {
            bool fromRoom = rdFromRoom;
            int i = CellLayoutEdits.AddNew(l, l.Name);
            RoomDesigns.NoRoll.Add(CellLayouts.All[i].Name);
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
            float cx = r.center.x, cy = r.center.y;
            Func<float, float, float, float, Rect> B = (x, y, w, h) => new Rect(cx + x, cy + y, w, h);
            switch (t)
            {
                case CellTool.Wall:
                    Ui.Fill(B(-9f, -4f, 18f, 8f), CrtStyle.Ink.WithAlpha(0.55f)); CrtKit.Frame(B(-9f, -4f, 18f, 8f), 1f, CrtStyle.Ink); break;
                case CellTool.Pit:
                    Ui.Fill(B(-7f, -7f, 14f, 14f), Color.black); CrtKit.Frame(B(-7f, -7f, 14f, 14f), 1f, CrtStyle.Ink.WithAlpha(0.6f)); break;
                case CellTool.Stamp:
                    Ui.Fill(B(-8f, -6f, 6f, 6f), CrtStyle.Ink.WithAlpha(0.55f)); Ui.Fill(B(2f, -6f, 6f, 6f), CrtStyle.Ink.WithAlpha(0.55f));
                    Ui.Fill(B(-8f, 2f, 16f, 5f), CrtStyle.Ink.WithAlpha(0.55f)); CrtKit.Frame(B(-10f, -8f, 20f, 17f), 1f, CrtStyle.Head); break;
                case CellTool.Select:
                    CrtKit.Dashed(B(-8f, -6f, 16f, 12f), 1f, c); Ui.Fill(B(4f, 2f, 5f, 5f), c); break;
                case CellTool.Sleeper:
                    Ui.Dot(B(-5f, -5f, 10f, 10f), CrtStyle.Head); break;
                case CellTool.Trap:
                    Ui.Dot(B(-4f, -4f, 8f, 8f), CrtStyle.Danger); break;
                case CellTool.WallTrap:
                    Ui.Dot(B(-4f, -4f, 8f, 8f), CrtStyle.Danger); Ui.Dot(B(-7f, -7f, 14f, 14f), CrtStyle.Danger, true); break;
                case CellTool.Loot:
                    Ui.Dot(B(-4f, -4f, 8f, 8f), CrtStyle.Gold); break;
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
                var r = cells[i];
                bool on = cedTool == t.Tool;
                if (DkTintKey(r, "", t.Ink.Equals(CrtStyle.Neutral) ? (Color?)null : t.Ink, on, 10))
                    cedTool = t.Tool;
                CedToolIcon(new Rect(r.x, r.y + 2f, r.width, r.height * 0.55f), t.Tool, t.Ink);
                Ui.Label(new Rect(r.x, r.y + r.height * 0.55f, r.width, r.height * 0.45f - 2f), t.Name, 8, on ? Color.white : CrtKit.SoftText(t.Ink, false), TextAnchor.MiddleCenter, true);
                Ui.Label(new Rect(r.x, r.y + 1f, r.width - 3f, 10f), CedKeyName(t.Key), 7, CrtStyle.Muted, TextAnchor.UpperRight);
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
            CedSection(new Rect(col.x, y, col.width, 12f), "BUILD");
            y = DrawCedTileRow(col.x, y + 13f, col.width, 36f, CedBuildTiles, 0, CedBuildTiles.Length) + 4f;
            CedSection(new Rect(col.x, y, col.width, 12f), "ROLLED SLOTS", "the game rolls what goes here");
            y = DrawCedTileRow(col.x, y + 13f, col.width, 36f, CedSlotTiles, 0, 5) + 4f;
            CedSection(new Rect(col.x, y, col.width, 12f), "SET", "exactly this, no roll");
            y = DrawCedTileRow(col.x, y + 13f, col.width, 32f, CedSetTiles, 0, 4) + 3f;
            y = DrawCedTileRow(col.x, y, col.width, 32f, CedSetTiles, 4, 3);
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
        int CedStepRow(Rect row, string label, string value, Color ink)
        {
            Ui.Label(new Rect(row.x, row.y, 50f, row.height), label, 9, CrtStyle.Desc, TextAnchor.MiddleLeft, true);
            var prev = new Rect(row.x + 52f, row.y, 22f, row.height);
            var next = new Rect(row.xMax - 22f, row.y, 22f, row.height);
            int step = 0;
            if (DkKey(prev, "<", false, 10)) step = -1;
            if (DkKey(next, ">", false, 10)) step = 1;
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
        int CedPairRow(Rect row, string label, string a, string b, int on, Color ink)
        {
            Ui.Label(new Rect(row.x, row.y, 50f, row.height), label, 9, CrtStyle.Desc, TextAnchor.MiddleLeft, true);
            var cells = DkStack.Cells(new Rect(row.x + 52f, row.y, row.width - 52f, row.height), 2, 4f);
            if (DkToolKey(cells[0], a, on == 0, 10, ink.Equals(CrtStyle.Danger), ink.Equals(CrtStyle.Danger) ? (Color?)null : ink)) on = 0;
            if (DkToolKey(cells[1], b, on == 1, 10, ink.Equals(CrtStyle.Danger), ink.Equals(CrtStyle.Danger) ? (Color?)null : ink)) on = 1;
            return on;
        }

        static string CedThingName(CellLayout l, CedThing k, int i)
        {
            switch (k)
            {
                case CedThing.Wall: return "WALL";
                case CedThing.Shifter: return "SHIFTING WALL";
                case CedThing.Floor: return "MOVING FLOOR";
                case CedThing.Sleeper: return "SLEEPER SPOT";
                case CedThing.Trap: return l.Traps[i][2] == 1 ? "WALL SLOT" : "TRAP SLOT";
                case CedThing.Loot: return "LOOT SPOT";
                case CedThing.Pit: return "PIT";
                case CedThing.Chest: return "CHEST";
                case CedThing.Spawn: return "ENEMY SPOT";
                case CedThing.SetTrap:
                    int t = l.SetTraps[i][0];
                    return t == CellLayout.TrapOdds ? "TRAP ODDS (" + (100 - CedOddsSum(l.SetTraps[i])) + "% EMPTY)" : t == (int)TrapKind.Laser ? "LASER" : t == (int)TrapKind.Turret ? "TURRET" : t == (int)TrapKind.Slow ? "SLOW FIELD" : t == (int)TrapKind.Trapdoor ? "TRAPDOOR" : "SPIKE PLATE";
            }
            return "";
        }

        /// What the tool does, for the inspector when nothing is selected and the tool has no options.
        static string CedToolHint(CellTool t)
        {
            switch (t)
            {
                case CellTool.Pit: return "Drag out a pit over whole floor squares.";
                case CellTool.Select: return "Click anything to select it, drag to move it. Nothing is placed.";
                case CellTool.Sleeper: return "Click a spot where a sleeping group may stand (rolled per room).";
                case CellTool.Trap: return "Click a spot where a trap may roll (spikes, slow, a turret).";
                case CellTool.WallTrap: return "A trap slot against a wall: a turret is likelier there.";
                case CellTool.Loot: return "Click a spot where a bonus loot stash may lie.";
                case CellTool.Spikes: return "Drag out a spike plate; click one to switch its beat A / B.";
                case CellTool.Slow: return "Drag out a slow field over whole floor squares.";
                case CellTool.Trapdoor: return "Drag out a trapdoor over whole floor squares (2 x 2 is the rolled size): it drops a player into the trapdoor room.";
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
                    Ui.Label(Row(2), cedShiftDraw ? "A shifting wall: select it to give it SLIDE, SPIN or MORPH." : cedThin ? "Thin: the cell's outer wall thickness, on the 25 grid." : "Drag to draw. Shift draws a new wall over one.", 9, CrtStyle.Muted, TextAnchor.MiddleLeft, false, true);
                }
                else if (cedTool == CellTool.Pit)
                {
                    cedFloorDraw = CedPairRow(Row(0), "DRAW", "PIT", "MOVING FLOOR", cedFloorDraw ? 1 : 0, CrtStyle.Gold) == 1;
                    Ui.Label(Row(1), cedFloorDraw ? "Drag a floor over a pit: select it for its KIND and SLIDE, SPIN or MORPH." : CedToolHint(cedTool), 9, CrtStyle.Muted, TextAnchor.MiddleLeft, false, true);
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
                    int n = CedChestKinds.Length;
                    var kk = CedChestKinds[cedChestKind];
                    cedChestKind = ((cedChestKind + CedStepRow(Row(0), "KIND", CedChestName((int)kk + 1), ChestInkOf(kk).ToColor())) % n + n) % n;
                    Ui.Label(Row(1), "Click to place a chest anywhere.", 9, CrtStyle.Muted, TextAnchor.MiddleLeft);
                }
                else if (cedTool == CellTool.Enemy)
                {
                    int n = CedEnemyKinds;
                    var shown = CedSpawnOf(0, 0);
                    cedEnemy = ((cedEnemy + CedStepRow(Row(0), "KIND", CedSpawnKind(shown), CedSpawnColor(shown))) % n + n) % n;
                    cedEnemyCount = Mathf.Clamp(cedEnemyCount + CedStepRow(Row(1), "COUNT", "x" + cedEnemyCount, CrtStyle.Ink), 1, 8);
                    Ui.Label(Row(2), shown.Basic ? "The faction's " + FactionRoles.Blurb(shown.Role) + " as the room is built." : "Click to place. They sleep until seen.", 9, CrtStyle.Muted, TextAnchor.MiddleLeft, false, true);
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
                if (st != 0 || dc != 0)
                {
                    CedPush();
                    cedEnemy = ((ei + st) % n + n) % n;
                    cedEnemyCount = Mathf.Clamp(s.Count + dc, 1, 8);
                    s = CedSpawnOf(s.X, s.Y);
                    l.Spawns[cedSelIdx] = s;
                }
                v = CedNumRow(Row(2), "SPOT", "p", new[] { "x", "y" }, new[] { s.X, s.Y }, new[] { 0, 0 }, new[] { CedFW, CedFH });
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
                case CedThing.Sleeper:
                case CedThing.Loot:
                case CedThing.Trap:
                    v = CedNumRow(Row(0), "SPOT", "p", new[] { "x", "y" }, new[] { it[0], it[1] }, new[] { 0, 0 }, new[] { CedFW, CedFH });
                    it[0] = v[0]; it[1] = v[1];
                    if (cedSelKind == CedThing.Trap)
                    {
                        int w = CedPairRow(Row(1), "AGAINST", "OPEN FLOOR", "A WALL", it[2], CrtStyle.Danger);
                        if (w != it[2]) { CedPush(); it[2] = w; }
                    }
                    break;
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
                    int ci = Mathf.Max(0, Array.IndexOf(CedChestKinds, (ChestKind)(it[0] - 1))), n = CedChestKinds.Length;
                    int st = CedStepRow(Row(0), "KIND", CedChestName(it[0]), ChestInkOf((ChestKind)(it[0] - 1)).ToColor());
                    if (st != 0)
                    {
                        CedPush();
                        cedChestKind = ((ci + st) % n + n) % n;
                        it[0] = (int)CedChestKinds[cedChestKind] + 1;
                    }
                    v = CedNumRow(Row(1), "SPOT", "p", new[] { "x", "y" }, new[] { it[1], it[2] }, new[] { 0, 0 }, new[] { CedFW, CedFH });
                    it[1] = v[0]; it[2] = v[1];
                    break;
                }
                case CedThing.SetTrap:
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
                        CedOddsRows(Row, 2, it, 6, true, false);  // (one row: spikes / slow / turret by colour; the header shows what's empty, a click on the square flips its beat)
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
        static readonly string[] CedOddsNames = { "SPIKES", "SLOW", "TURRET" };
        static readonly Color[] CedOddsInks = { CrtStyle.TrapRed, CrtStyle.TrapViolet, CrtStyle.Steel };

        /// A trap square's odds as four rows from `first`: spike, slow, turret (each steps by 10, the three stay at most 100 together) and what is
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
                    if (DkKey(new Rect(r0.x, r0.y, 16f, r0.height), "<", false, 9)) st = -1;
                    if (DkKey(new Rect(r0.xMax - 16f, r0.y, 16f, r0.height), ">", false, 9)) st = 1;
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

        /// TAGS (in place of ROLL while a set is shown): one toggle chip per tag, PLAIN COMBAT LOOT for placed pieces, I II III for mystery
        /// tiers. A set keeps at least one.
        void DrawCedTagRow(Rect r, CellSet set)
        {
            Ui.Label(new Rect(r.x, r.y, 50f, r.height), "TAGS", 9, CrtStyle.Desc, TextAnchor.MiddleLeft, true);
            float x = r.x + 52f, g = 2f, gap = 6f, wide = r.xMax - x - gap - 5f * g;
            float[] w = { 0.21f, 0.25f, 0.18f, 0.1f, 0.12f, 0.14f };
            string[] text = { "PLAIN", "COMBAT", "LOOT", "I", "II", "III" };
            for (int i = 0; i < CellSets.Tags.Length; i++)
            {
                if (i == 3)
                    x += gap;
                var key = new Rect(x, r.y, wide * w[i], r.height);
                x = key.xMax + g;
                var tag = CellSets.Tags[i];
                bool on = (set.Tag & tag) != 0;
                if (DkToolKey(key, text[i], on, 8, false, on ? CedSetInk(tag) : CrtStyle.Dim) && (!on || set.Tag != tag))
                {
                    CedPush();
                    set.Tag ^= tag;
                    cedNote = "This set's tags: " + CellSets.TagName(set.Tag) + ". " + ((set.Tag & SetTag.Loot) != 0 && (set.Tag & (SetTag.Plain | SetTag.Combat)) != 0
                        ? "A set tagged LOOT with COMBAT (or PLAIN) is the whole room for a Combat + Loot (or Loot) piece." : "Click a tag to add or remove it.");
                }
            }
        }

        /// THIS LAYOUT: its name (your templates can be renamed), the middle chest and its content sets.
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
            var copy = new Rect(nameRow.xMax - 92f, nameRow.y, 92f, 20f);
            var nf = new Rect(nameRow.x + 52f, nameRow.y, copy.x - 4f - nameRow.x - 52f, 20f);
            if (DkTintKey(copy, "COPY CODE", CrtStyle.Head, false, 9))
            {
                // (the layout as you have it now, as its exact code entry: paste it to Claude to put in the game verbatim)
                GUIUtility.systemCopyBuffer = LayoutFold.CopyText(l, RoomDesigns.NoRoll.Contains(CellLayouts.All[cedIndex].Name));
                cedNote = "Copied " + l.Name + "'s code (" + CellGen.Count(l) + " things) to the clipboard: paste it to Claude to put in the game as is.";
            }
            if (fresh)  // (a new cell of yours, not in the code yet: its name can change; your rooms follow it)
            {
                string nn = DkField(nf, l.Name, 28, 11).Replace("\t", " ").Replace("\"", "'");
                if (nn != l.Name && nn.Trim().Length > 0 && !Array.Exists(CellLayouts.All, m => m.Name == nn))
                    CedRenameNew(cedIndex, nn);
            }
            else
                Ui.Label(nf, l.Name, 11, CrtStyle.Ink, TextAnchor.MiddleLeft, true);
            int ci = Mathf.Max(0, Array.IndexOf(CedChestChoices, l.Chest));
            int st = CedStepRow(new Rect(inner.x, nameRow.yMax + 3f, inner.width, 20f), "MIDDLE", CedChestName(l.Chest) + (l.Chest > 0 ? " CHEST" : ""),
                l.Chest > 0 ? ChestInkOf((ChestKind)(l.Chest - 1)).ToColor() : CrtStyle.Muted);
            if (st != 0)
            {
                CedPush();
                l.Chest = CedChestChoices[((ci + st) % CedChestChoices.Length + CedChestChoices.Length) % CedChestChoices.Length];
            }
            DrawCedSetRow(new Rect(inner.x, nameRow.yMax + 26f, inner.width, 20f), l);
            if (l.ActiveSet >= 0 && l.ActiveSet < l.Sets.Length)
                DrawCedTagRow(new Rect(inner.x, nameRow.yMax + 49f, inner.width, 20f), l.Sets[l.ActiveSet]);
            else
            {
                // ROLL: in the old roll, or kept for your hand-made rooms only (RoomDesigns.NoRoll; saved with the rooms)
                string name = CellLayouts.All[cedIndex].Name;
                bool out_ = RoomDesigns.NoRoll.Contains(name);
                int pick = CedPairRow(new Rect(inner.x, nameRow.yMax + 49f, inner.width, 20f), "ROLL", "YES", "ROOMS ONLY", out_ ? 1 : 0, CrtStyle.Gold);
                if ((pick == 1) != out_)
                {
                    RdPush();
                    if (pick == 1) RoomDesigns.NoRoll.Add(name);
                    else RoomDesigns.NoRoll.Remove(name);
                    cedNote = pick == 1 ? name + " is kept for your rooms: the old roll won't give it. SAVE keeps that." : name + " is back in the old roll.";
                }
            }
        }

        /// SET (Docs/CellContentSets.md), one row: which contents the canvas edits (< >: the BASE or one of the cell's sets; the walls are the
        /// same for all), the set's tags (set on the TAGS row below: PLAIN / COMBAT / LOOT for placed pieces, TIER I-III for mystery rooms), its
        /// weight (W: 0 kept but never rolled, to 5), + (a new set copied from the canvas) and - (delete the set shown).
        void DrawCedSetRow(Rect r, CellLayout l)
        {
            int n = l.Sets.Length, on = l.ActiveSet;
            bool set = on >= 0 && on < n;
            Ui.Label(new Rect(r.x, r.y, 50f, r.height), set ? "SET " + (on + 1) + "/" + n : n > 0 ? "SETS " + n : "SET", 9, CrtStyle.Desc, TextAnchor.MiddleLeft, true);
            float x = r.x + 52f, k = 18f, g = 3f;
            var prev = new Rect(x, r.y, k, r.height);
            var del = new Rect(r.xMax - k, r.y, k, r.height);
            var add = new Rect(del.x - g - k, r.y, k, r.height);
            var w = new Rect(add.x - g - 26f, r.y, 26f, r.height);
            var next = new Rect(w.x - g - k, r.y, k, r.height);
            var tag = new Rect(prev.xMax + g, r.y, next.x - prev.xMax - 2f * g, r.height);
            bool was = GUI.enabled;
            GUI.enabled = was && n > 0;
            int step = DkKey(prev, "<", false, 10) ? -1 : DkKey(next, ">", false, 10) ? 1 : 0;
            if (step != 0)
            {
                int to = ((on + 1 + step) % (n + 1) + n + 1) % (n + 1) - 1;  // (-1: the base)
                CellSets.Show(l, to);
                CedSelect(CedThing.None, -1);
                cedNote = to < 0 ? "Editing the BASE contents: rooms use them when no set fits. The walls are shared by every set."
                    : "Editing set " + (to + 1) + " (" + CellSets.TagName(l.Sets[to].Tag) + "): traps, enemies and loot you place now belong to it. The walls are shared.";
                on = l.ActiveSet;
                set = on >= 0 && on < n;
            }
            GUI.enabled = was;
            if (set)
            {
                Ui.Label(tag, CellSets.TagName(l.Sets[on].Tag, true), 9, CedSetInk(l.Sets[on].Tag), TextAnchor.MiddleCenter, true);
                if (DkKey(w, "W" + l.Sets[on].Weight, false, 9))
                {
                    CedPush();
                    l.Sets[on].Weight = (l.Sets[on].Weight + 1) % 6;  // (0 to 5; 0: kept, never rolled)
                }
            }
            else
            {
                Ui.Label(tag, "BASE", 9, CrtStyle.Muted, TextAnchor.MiddleCenter, true);
                GUI.enabled = false;
                DkKey(w, "W", false, 9);
                GUI.enabled = was;
            }
            GUI.enabled = was && n < CellSets.MaxSets;
            if (DkTintKey(add, "+", CrtStyle.Head, false, 10))
            {
                CedPush();
                var t = set ? l.Sets[on].Tag : SetTag.Plain;
                l.Sets = new List<CellSet>(l.Sets) { CellSets.Of(l, t) }.ToArray();  // (a copy of what the canvas shows)
                CellSets.Show(l, l.Sets.Length - 1);
                cedNote = "A new " + CellSets.TagName(t) + " set, copied from the canvas. TAGS below sets what it's for (several at once); W is its weight. SAVE keeps it.";
            }
            GUI.enabled = was && set;
            if (DkDangerKey(del, "-", false, 10))
            {
                CedPush();
                CellSets.Show(l, -1);
                var list = new List<CellSet>(l.Sets);
                list.RemoveAt(on);
                l.Sets = list.ToArray();
                CedSelect(CedThing.None, -1);
                cedNote = "Set " + (on + 1) + " deleted (UNDO brings it back). The canvas shows the BASE.";
            }
            GUI.enabled = was;
        }

        /// A new cell's name changed: the pile, the working copy, the cells kept out of the roll and your rooms' picks follow it.
        void CedRenameNew(int i, string nn)
        {
            string old = CellLayouts.All[i].Name;
            CellLayouts.All[i].Name = nn;
            if (cedWork != null && i < cedWork.Length && cedWork[i] != null) cedWork[i].Name = nn;
            if (RoomDesigns.NoRoll.Remove(old)) RoomDesigns.NoRoll.Add(nn);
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

        /// UNDO / REDO / CLEAR / REVERT, then TEST / SAVE / FOLDER. `revertKey` is where REVERT is (its list is handled by DrawCedCells).
        void DrawCedActions(Rect r1, Rect r2, CellLayout l)
        {
            var a = DkStack.Cells(r1, 4, 4f);
            bool was = GUI.enabled;
            GUI.enabled = was && cedUndo.Count > 0;
            if (DkKey(a[0], "UNDO", false, 10)) CedUndo();
            GUI.enabled = was && cedRedo.Count > 0;
            if (DkKey(a[1], "REDO", false, 10)) CedRedoStep();
            GUI.enabled = was;
            if (DkDangerKey(a[2], "CLEAR", false, 10))
            {
                CedPush();
                l.Walls = new int[0][]; l.Sleepers = new int[0][]; l.Traps = new int[0][]; l.Loot = new int[0][];
                l.SetTraps = new int[0][]; l.Pits = new int[0][]; l.Chest = 0; l.Chests = new int[0][]; l.Spawns = new SetSpawn[0];
                CedSelect(CedThing.None, -1);
            }
            if (DkKey(a[3], "REVERT", false, 10))
                CedRevert();
            bool anyDirty = cedTested;
            for (int i = 0; i < cedWork.Length; i++)
                anyDirty |= CedDirty(i);
            float tw = 74f, fw = 56f;
            var test = new Rect(r2.x, r2.y, tw, r2.height);
            var save = new Rect(test.xMax + 4f, r2.y, r2.width - tw - fw - 8f, r2.height);
            if (DkTintKey(test, cedRot > 0 ? "TEST " + cedRot * 90 + "°" : "TEST", CrtStyle.Head, false, 12))
                CedTestCell();
            if (DkTintKey(save, anyDirty ? "SAVE *" : "SAVE", CrtStyle.Gold, anyDirty, 14))
                CedSave();
            LayoutFolderKey(new Rect(save.xMax + 4f, r2.y, fw, r2.height));
        }

        // --- The canvas bar -------------------------------------------------------------------------------------------------

        /// TURN, MIRROR X / Y and the problems chip over the canvas, the layer chips under them (each with how many it holds).
        void DrawCedCanvasBar(Rect bar, Rect layers, CellLayout l, List<CellProblem> problems)
        {
            var turn = new Rect(bar.x, bar.y, 74f, bar.height);
            bool wasOn = GUI.enabled;
            GUI.enabled = wasOn && !cedWholeOn;  // (a whole room is drawn as the room lies)
            if (DkKey(turn, "TURN " + (cedWholeOn ? 0 : cedRot * 90) + "°", cedRot > 0 && !cedWholeOn, 10))
                cedRot = (cedRot + 1) & 3;
            GUI.enabled = wasOn;
            var mx = new Rect(turn.xMax + 4f, bar.y, 76f, bar.height);
            var my = new Rect(mx.xMax + 4f, bar.y, 76f, bar.height);
            if (DkTintKey(mx, "MIRROR X", CrtStyle.Gold, cedMirrorX, 10)) cedMirrorX = !cedMirrorX;
            if (DkTintKey(my, "MIRROR Y", CrtStyle.Gold, cedMirrorY, 10)) cedMirrorY = !cedMirrorY;
            var pr = cedWholeOn ? DrawCedWholeBarKeys(new Rect(my.xMax + 8f, bar.y, bar.xMax - my.xMax - 8f, bar.height))
                : DrawCedGenKeys(new Rect(my.xMax + 8f, bar.y, bar.xMax - my.xMax - 8f, bar.height), l);
            if (problems.Count == 0)
                Ui.Label(pr, "NO PROBLEMS", 9, CrtStyle.Head.WithAlpha(0.7f), TextAnchor.MiddleRight, true);
            else
            {
                cedProbFocus %= problems.Count;
                string t = "! " + problems.Count + (problems.Count == 1 ? " PROBLEM" : " PROBLEMS") + (problems.Count > 1 ? "  (" + (cedProbFocus + 1) + "/" + problems.Count + ")" : "");
                if (DkDangerKey(pr, t, true, 10))
                    cedProbFocus = (cedProbFocus + 1) % problems.Count;
            }
            int middles = 0;
            foreach (var cb in CedFrameCells()) if (CedMiddleOf(l, cb[3]) != 0) middles++;
            int[] counts = { l.Walls.Length, l.Sleepers.Length + l.Traps.Length + l.Loot.Length, l.SetTraps.Length, l.Pits.Length, l.Chests.Length + middles, l.Spawns.Length, -1 };
            var chips = DkStack.Cells(layers, CedLayerNames.Length, 3f);
            for (int i = 0; i < chips.Length; i++)
            {
                bool shown = (cedHidden & (1 << i)) == 0;
                if (DkKey(chips[i], CedLayerNames[i] + (counts[i] >= 0 ? " " + counts[i] : ""), shown, FxCalm, size: 9, minSize: 7, rawSize: true))
                    cedHidden ^= 1 << i;
                if (!shown)
                    Ui.Fill(new Rect(chips[i].x + 4f, chips[i].center.y, chips[i].width - 8f, 1f), CrtStyle.Muted);  // (struck through)
            }
        }
    }
}
