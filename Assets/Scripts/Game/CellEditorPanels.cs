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
        enum CedThing { None, Wall, Sleeper, Trap, Loot, SetTrap, Pit, Chest, Spawn }

        /// The layers the chips over the canvas show or hide (a hidden layer is neither drawn nor clicked).
        enum CedLayer { Walls, Slots, Traps, Pits, Chests, Enemies, Lanes }
        static readonly string[] CedLayerNames = { "WALLS", "SLOTS", "TRAPS", "PITS", "CHESTS", "ENEMIES", "LANES" };

        CedThing cedSelKind;
        int cedSelIdx = -1;
        int cedHidden;                              // hidden layers (bit per CedLayer)
        bool cedThin;                               // the WALL tool draws thin walls: the cell's outer wall thickness (25), on the 25 grid
        bool cedMirrorX, cedMirrorY;                // new things are also placed mirrored left-right / top-bottom
        readonly List<CellLayout> cedRedo = new List<CellLayout>();
        string cedSearch = "";
        int cedFilter;  // the list's filter: 0 all, 1 unused (in none of your rooms), 2 in the roll only (no room yet), 3 kept for your rooms (RoomDesigns.NoRoll)
        static readonly string[] CedFilterNames = { "ALL", "UNUSED", "RNG", "ROOMS" };
        int cedListScroll;
        bool cedRevertOpen;
        int cedProbFocus;                           // the problem the toolbar chip points at (cycled by clicking it)
        string cedNumId = "", cedNumText = "";      // the number field being typed in, and its text

        bool CedShow(CedLayer layer) => (cedHidden & (1 << (int)layer)) == 0;

        /// The tools as tiles: tool, name, hotkey, colour.
        struct CedTile { public CellTool Tool; public string Name; public KeyCode Key; public Color Ink; }
        static CedTile Tile(CellTool t, string n, KeyCode k, Color c) => new CedTile { Tool = t, Name = n, Key = k, Ink = c };
        static readonly CedTile[] CedBuildTiles = { Tile(CellTool.Wall, "WALL", KeyCode.Alpha1, CrtStyle.Gold), Tile(CellTool.Pit, "PIT", KeyCode.Alpha2, CrtStyle.Neutral),
            Tile(CellTool.RoundPit, "ROUND PIT", KeyCode.Alpha3, CrtStyle.Neutral), Tile(CellTool.Select, "SELECT", KeyCode.V, CrtStyle.Neutral),
            Tile(CellTool.Stamp, "STAMP", KeyCode.B, CrtStyle.Neutral) };
        static readonly CedTile[] CedSlotTiles = { Tile(CellTool.Sleeper, "SLEEPER", KeyCode.Alpha4, CrtStyle.Head), Tile(CellTool.Trap, "TRAP SLOT", KeyCode.Alpha5, CrtStyle.Head),
            Tile(CellTool.WallTrap, "WALL SLOT", KeyCode.Alpha6, CrtStyle.Head), Tile(CellTool.Loot, "LOOT", KeyCode.Alpha7, CrtStyle.Head),
            Tile(CellTool.Odds, "TRAP ODDS", KeyCode.U, CrtStyle.Warn) };
        static readonly CedTile[] CedSetTiles = { Tile(CellTool.Spikes, "SPIKES", KeyCode.Q, CrtStyle.TrapRed), Tile(CellTool.Slow, "SLOW", KeyCode.W, CrtStyle.TrapViolet),
            Tile(CellTool.Turret, "TURRET", KeyCode.E, CrtStyle.TrapRed), Tile(CellTool.Laser, "LASER", KeyCode.R, CrtStyle.TrapRed),
            Tile(CellTool.Chest, "CHEST", KeyCode.T, CrtStyle.Gold), Tile(CellTool.Enemy, "ENEMY", KeyCode.Y, CrtStyle.Head) };

        static string CedKeyName(KeyCode k) => k >= KeyCode.Alpha0 && k <= KeyCode.Alpha9 ? ((int)(k - KeyCode.Alpha0)).ToString() : k.ToString();

        /// Every drag and pick let go (a new layout, tab or undo).
        void CedResetDrag()
        {
            cedDragging = false; cedMoveSet = -1; cedWallIdx = -1; cedCorner = -1; cedPlating = false; cedSetMove = -1; cedPitMove = -1;
            cedLasering = false; cedRounding = false; cedObjMove = -1;
            cedBoxes.Clear(); cedBoxing = false; cedGroupMove = false;  // (CellEditorSpeed.cs)
            cedSelKind = CedThing.None; cedSelIdx = -1;
            cedRevertOpen = false;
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
            : k == CedThing.Loot ? l.Loot : k == CedThing.SetTrap ? l.SetTraps : k == CedThing.Pit ? l.Pits : k == CedThing.Chest ? l.Chests : null;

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
            }
        }

        static int CedCount(CellLayout l, CedThing k) => k == CedThing.Spawn ? l.Spawns.Length : k == CedThing.None ? 0 : CedArray(l, k).Length;

        /// Where an item's x, y are (chests and set traps start with their kind).
        static int CedXAt(CedThing k) => k == CedThing.SetTrap || k == CedThing.Chest ? 1 : 0;

        /// An item moved by (dx, dy) (a laser's both ends), kept in the cell.
        static int[] CedOffset(CedThing k, int[] item, int dx, int dy)
        {
            var c = (int[])item.Clone();
            int xi = CedXAt(k);
            int w = 0, h = 0;
            if (k == CedThing.Wall || (k == CedThing.Pit && c.Length == 4)) { w = c[2]; h = c[3]; }
            else if (k == CedThing.SetTrap && c[0] != (int)TrapKind.Laser && c[0] != (int)TrapKind.Turret) { w = c[3]; h = c[4]; }
            if (k == CedThing.SetTrap && c[0] == (int)TrapKind.Laser)
            {
                int minX = Mathf.Min(c[1], c[3]), maxX = Mathf.Max(c[1], c[3]), minY = Mathf.Min(c[2], c[4]), maxY = Mathf.Max(c[2], c[4]);
                dx = Mathf.Clamp(dx, -minX, CellLayouts.Cell - maxX);
                dy = Mathf.Clamp(dy, -minY, CellLayouts.Cell - maxY);
                c[1] += dx; c[3] += dx; c[2] += dy; c[4] += dy;
                return c;
            }
            int r = k == CedThing.Pit && c.Length == 3 ? c[2] : 0;
            c[xi] = Mathf.Clamp(c[xi] + dx, r, CellLayouts.Cell - w - r);
            c[xi + 1] = Mathf.Clamp(c[xi + 1] + dy, r, CellLayouts.Cell - h - r);
            return c;
        }

        /// An item mirrored left-right (fx) and/or top-bottom (fy) across the cell's middle (a moving laser turns the other way).
        static int[] CedFlip(CedThing k, int[] item, bool fx, bool fy)
        {
            var c = (int[])item.Clone();
            const int C = CellLayouts.Cell;
            Func<int, int, int> F = (v, size) => C - v - size;
            if (k == CedThing.SetTrap && c[0] == (int)TrapKind.Laser)
            {
                if (fx) { c[1] = C - c[1]; c[3] = C - c[3]; }
                if (fy) { c[2] = C - c[2]; c[4] = C - c[4]; }
                if (c.Length > 7 && c[6] != CellLayout.LaserStill && fx != fy)
                    c[7] = -c[7];  // (one mirror flips its handedness)
                return c;
            }
            int xi = CedXAt(k);
            int w = 0, h = 0;
            if (k == CedThing.Wall || (k == CedThing.Pit && c.Length == 4)) { w = c[2]; h = c[3]; }
            else if (k == CedThing.SetTrap && c[0] != (int)TrapKind.Turret) { w = c[3]; h = c[4]; }
            if (fx) c[xi] = F(c[xi], w);
            if (fy) c[xi + 1] = F(c[xi + 1], h);
            return c;
        }

        static bool CedSame(int[] a, int[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
                if (a[i] != b[i]) return false;
            return true;
        }

        /// MIRROR: the item just added (the last of its kind) is copied across the cell as the mirror switches ask, skipping a copy that
        /// lands on itself. Returns how many copies went in.
        int CedMirrorLast(CellLayout l, CedThing k)
        {
            if (!cedMirrorX && !cedMirrorY)
                return 0;
            var flips = new List<bool[]>();
            if (cedMirrorX) flips.Add(new[] { true, false });
            if (cedMirrorY) flips.Add(new[] { false, true });
            if (cedMirrorX && cedMirrorY) flips.Add(new[] { true, true });
            int added = 0;
            if (k == CedThing.Spawn)
            {
                var s0 = l.Spawns[l.Spawns.Length - 1];
                var list = new List<SetSpawn>(l.Spawns);
                foreach (var f in flips)
                {
                    var m = s0.At(f[0] ? CellLayouts.Cell - s0.X : s0.X, f[1] ? CellLayouts.Cell - s0.Y : s0.Y);
                    if (!list.Exists(s => s.X == m.X && s.Y == m.Y)) { list.Add(m); added++; }
                }
                l.Spawns = list.ToArray();
                return added;
            }
            var a = CedArray(l, k);
            var src = a[a.Length - 1];
            var all = new List<int[]>(a);
            foreach (var f in flips)
            {
                var m = CedFlip(k, src, f[0], f[1]);
                if (!all.Exists(x => CedSame(x, m))) { all.Add(m); added++; }
            }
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

        void CedDeleteSel(CellLayout l)
        {
            if (cedSelKind == CedThing.None || cedSelIdx < 0 || cedSelIdx >= CedCount(l, cedSelKind))
                return;
            CedPush();
            if (cedSelKind == CedThing.Spawn)
            {
                var list = new List<SetSpawn>(l.Spawns);
                list.RemoveAt(cedSelIdx);
                l.Spawns = list.ToArray();
            }
            else
                CedSetArray(l, cedSelKind, CedRemove(CedArray(l, cedSelKind), cedSelIdx));
            CedSelect(CedThing.None, -1);
        }

        /// Ctrl+D: a copy of the selected thing a step along (right, or down at the edge), selected.
        void CedDuplicateSel(CellLayout l)
        {
            if (cedSelKind == CedThing.None || cedSelIdx < 0 || cedSelIdx >= CedCount(l, cedSelKind))
                return;
            CedPush();
            int step = cedSelKind == CedThing.Wall || cedSelKind == CedThing.SetTrap || cedSelKind == CedThing.Pit ? 50 : 25;
            if (cedSelKind == CedThing.Spawn)
            {
                var s = l.Spawns[cedSelIdx];
                var c = s.At(s.X + step <= CellLayouts.Cell - 25 ? s.X + step : s.X, s.X + step <= CellLayouts.Cell - 25 ? s.Y : Mathf.Min(CellLayouts.Cell - 25, s.Y + step));
                var list = new List<SetSpawn>(l.Spawns) { c };
                l.Spawns = list.ToArray();
                CedSelect(CedThing.Spawn, l.Spawns.Length - 1);
                return;
            }
            var it = CedArray(l, cedSelKind)[cedSelIdx];
            var copy = CedOffset(cedSelKind, it, step, 0);
            if (CedSame(copy, it))
                copy = CedOffset(cedSelKind, it, 0, step);
            CedSetArray(l, cedSelKind, CedAdd(CedArray(l, cedSelKind), copy));
            CedSelect(cedSelKind, CedArray(l, cedSelKind).Length - 1);
        }

        /// The arrow keys: the selected thing a grid step along (in the cell's own frame, whatever TURN shows).
        void CedNudgeSel(CellLayout l, int sx, int sy)
        {
            if (cedSelKind == CedThing.None || cedSelIdx < 0 || cedSelIdx >= CedCount(l, cedSelKind))
                return;
            // the screen step back into the cell's frame (TURN turns the view): undo the turn
            for (int i = 0; i < (4 - cedRot) % 4; i++) { int nx = -sy, ny = sx; sx = nx; sy = ny; }
            int step = cedSelKind == CedThing.Wall ? (cedThin ? 25 : 50) : cedSelKind == CedThing.Pit || (cedSelKind == CedThing.SetTrap && CedArray(l, CedThing.SetTrap)[cedSelIdx][0] != (int)TrapKind.Laser
                && CedArray(l, CedThing.SetTrap)[cedSelIdx][0] != (int)TrapKind.Turret) ? (int)RoomTraps.Tile : CellSnap;
            CedPush();
            if (cedSelKind == CedThing.Spawn)
            {
                var s = l.Spawns[cedSelIdx];
                l.Spawns[cedSelIdx] = s.At(Mathf.Clamp(s.X + sx * step, 0, CellLayouts.Cell), Mathf.Clamp(s.Y + sy * step, 0, CellLayouts.Cell));
                return;
            }
            var a = CedArray(l, cedSelKind);
            a[cedSelIdx] = CedOffset(cedSelKind, a[cedSelIdx], sx * step, sy * step);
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

        /// Keys on the CELLS tab (not while typing in a field): tool hotkeys, Ctrl+Z / Y undo and redo, Ctrl+S save, Ctrl+D duplicate,
        /// Delete removes the selected thing, the arrows nudge it, Escape lets it go.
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
            if (ctrl && k == KeyCode.D) { CedDuplicateSel(l); e.Use(); return; }
            if (ctrl)
                return;
            if (k == KeyCode.Delete || k == KeyCode.Backspace) { CedDeleteSel(l); e.Use(); return; }
            int nx = k == KeyCode.LeftArrow ? -1 : k == KeyCode.RightArrow ? 1 : 0, ny = k == KeyCode.UpArrow ? -1 : k == KeyCode.DownArrow ? 1 : 0;
            if (nx != 0 || ny != 0) { CedNudgeSel(l, nx, ny); e.Use(); return; }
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
            CrtKit.Frame(r, 1f, CrtStyle.Ink.WithAlpha(0.35f));
        }

        void CedPickLayout(int index, int mine)
        {
            rdFromRoom = false;  // (another cell picked: no longer from a room's slot; RdEditCell sets it again)
            cedIndex = index;
            cedMine = mine;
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
            var chips = new Rect[4];
            chips[0] = new Rect(area.x, search.yMax + 3f, 30f, 16f);
            var rest3 = DkStack.Cells(new Rect(chips[0].xMax + 2f, chips[0].y, area.xMax - chips[0].xMax - 2f, 16f), 3, 2f);
            Array.Copy(rest3, 0, chips, 1, 3);
            for (int f = 0; f < 4; f++)
            {
                bool hot = chips[f].Contains(Event.current.mousePosition);
                DkTag(chips[f], CedFilterNames[f], cedFilter == f ? CrtStyle.Gold : hot ? Color.white : CrtStyle.Desc, 8, cedFilter == f);
                if (Ui.HitArea(chips[f]))
                {
                    cedFilter = f;
                    cedListScroll = 0;
                }
            }
            var list = new Rect(area.x, chips[0].yMax + 4f, area.width, keys[0].y - chips[0].yMax - 8f);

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
            Func<string, bool> Match = n => (q.Length == 0 || n.ToLowerInvariant().Contains(q)) && (cedFilter == 0
                || (cedFilter == 1 && !used.ContainsKey(n)) || (cedFilter == 2 && !used.ContainsKey(n) && !RoomDesigns.NoRoll.Contains(n))
                || (cedFilter == 3 && RoomDesigns.NoRoll.Contains(n)));
            foreach (int g in new[] { 2, 0, 1 })  // (MINE first: the cells you made, `CellLayout.Made`; then open, room-like)
            {
                var items = new List<int>();
                for (int i = 0; i < CellLayouts.All.Length; i++)
                    if ((CellLayouts.All[i].Made ? 2 : CellLayouts.RoomLike(i) ? 1 : 0) == g && Match(CellLayouts.All[i].Name))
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
                bool marked = CellTemplateRequests.Deletes.Contains(CellLayouts.All[idx].Name);
                if (DkTintKey(row, "", edited ? CrtStyle.Gold : mine ? CrtStyle.Head : (Color?)null, on, 10) && !on)
                    CedPickLayout(idx, -1);
                CedThumb(new Rect(row.x + 3f, row.y + 2f, h - 4f, h - 4f), lay);
                Ui.Label(new Rect(row.x + h + 4f, row.y, row.width - h - 50f, h), lay.Name, 10, on ? Color.white : mine ? CrtStyle.Head : CrtStyle.Desc, TextAnchor.MiddleLeft, true);
                if (marked) DkTag(DkTagAt(row.xMax - 4f, row.center.y, "DELETE", 8, 12f), "DELETE", CrtStyle.Danger, 8);
                else if (fresh) DkTag(DkTagAt(row.xMax - 4f, row.center.y, "NEW", 8, 12f), "NEW", CrtStyle.Head, 8);  // (not saved yet)
                else if (edited) DkTag(DkTagAt(row.xMax - 4f, row.center.y, "EDITED", 8, 12f), "EDITED", CrtStyle.Gold, 8);
                else if (used.ContainsKey(lay.Name))
                {
                    string ut = "IN " + used[lay.Name];
                    DkTag(DkTagAt(row.xMax - 4f, row.center.y, ut, 8, 12f), ut, CrtStyle.Head, 8);
                }
                else if (!mine && RoomDesigns.NoRoll.Contains(lay.Name))
                    DkTag(DkTagAt(row.xMax - 4f, row.center.y, "ROOMS", 8, 12f), "ROOMS", CrtStyle.Gold, 8);
                else if (lay.Tier > 0)  // (a mystery door tier's layout: TIER I / II / III)
                {
                    string tt = CedTierNames[Mathf.Clamp(lay.Tier, 0, 3)];
                    DkTag(DkTagAt(row.xMax - 4f, row.center.y, tt, 8, 12f), tt, CedTierInk(lay.Tier), 8);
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
                c.Tier = 0;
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
                    CedPickLayout(Mathf.Max(0, cedIndex - 1), -1);
                    cedNote = nm + " is gone" + (inRooms > 0 ? " (it was in " + inRooms + " rooms: their slots show a problem)." : ".");
                }
            }
            else
            {
                bool marked = CellTemplateRequests.Deletes.Contains(nm);
                if (DkDangerKey(keys[2], marked ? "UNDELETE" : "DELETE", marked, 10))
                {
                    if (marked) CellTemplateRequests.Deletes.Remove(nm); else CellTemplateRequests.Deletes.Add(nm);
                    cedNote = marked ? nm + " is kept." : nm + " is marked for me to delete (SAVE sends it).";
                }
            }
        }

        /// A new cell of yours at the end of the pile, kept out of the old roll (for your rooms), opened in the editor.
        int CedNewCell(CellLayout l, string note)
        {
            bool fromRoom = rdFromRoom;
            int i = CellLayoutEdits.AddNew(l, l.Name);
            RoomDesigns.NoRoll.Add(CellLayouts.All[i].Name);
            CedPickLayout(i, -1);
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
                case CellTool.RoundPit:
                    Ui.Dot(B(-7f, -7f, 14f, 14f), Color.black); Ui.Dot(B(-7f, -7f, 14f, 14f), CrtStyle.Ink.WithAlpha(0.6f), true); break;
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
            y = DrawCedTileRow(col.x, y + 13f, col.width, 36f, CedBuildTiles, 0, 5) + 4f;
            CedSection(new Rect(col.x, y, col.width, 12f), "ROLLED SLOTS", "the game rolls what goes here");
            y = DrawCedTileRow(col.x, y + 13f, col.width, 36f, CedSlotTiles, 0, 5) + 4f;
            CedSection(new Rect(col.x, y, col.width, 12f), "SET", "exactly this, no roll");
            y = DrawCedTileRow(col.x, y + 13f, col.width, 32f, CedSetTiles, 0, 3) + 3f;
            y = DrawCedTileRow(col.x, y, col.width, 32f, CedSetTiles, 3, 3);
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
                case CedThing.Sleeper: return "SLEEPER SPOT";
                case CedThing.Trap: return l.Traps[i][2] == 1 ? "WALL SLOT" : "TRAP SLOT";
                case CedThing.Loot: return "LOOT SPOT";
                case CedThing.Pit: return l.Pits[i].Length == 3 ? "ROUND PIT" : "PIT";
                case CedThing.Chest: return "CHEST";
                case CedThing.Spawn: return "ENEMY SPOT";
                case CedThing.SetTrap:
                    int t = l.SetTraps[i][0];
                    return t == CellLayout.TrapOdds ? "TRAP ODDS (" + (100 - CedOddsSum(l.SetTraps[i])) + "% EMPTY)" : t == (int)TrapKind.Laser ? "LASER" : t == (int)TrapKind.Turret ? "TURRET" : t == (int)TrapKind.Slow ? "SLOW FIELD" : "SPIKE PLATE";
            }
            return "";
        }

        /// What the tool does, for the inspector when nothing is selected and the tool has no options.
        static string CedToolHint(CellTool t)
        {
            switch (t)
            {
                case CellTool.Pit: return "Drag out a pit over whole floor squares.";
                case CellTool.RoundPit: return "Drag from the pit's middle out to its edge.";
                case CellTool.Select: return "Click anything to select it, drag to move it. Nothing is placed.";
                case CellTool.Sleeper: return "Click a spot where a sleeping group may stand (rolled per room).";
                case CellTool.Trap: return "Click a spot where a trap may roll (spikes, slow, a turret).";
                case CellTool.WallTrap: return "A trap slot against a wall: a turret is likelier there.";
                case CellTool.Loot: return "Click a spot where a bonus loot stash may lie.";
                case CellTool.Spikes: return "Drag out a spike plate; click one to switch its beat A / B.";
                case CellTool.Slow: return "Drag out a slow field over whole floor squares.";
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
            const int C = CellLayouts.Cell;
            if (cedSelKind == CedThing.None && DrawCedSpeedOptions(inner, Row, l))
                return;
            if (cedSelKind == CedThing.None)
            {
                CedSection(new Rect(inner.x, inner.y, inner.width, 12f), "TOOL OPTIONS", "nothing selected");
                if (cedTool == CellTool.Wall)
                {
                    cedThin = CedPairRow(Row(0), "WALL", "THICK 50", "THIN 25", cedThin ? 1 : 0, CrtStyle.Gold) == 1;
                    Ui.Label(Row(1), cedThin ? "Thin: the cell's outer wall thickness, on the 25 grid." : "Drag to draw. Shift draws a new wall over one.", 9, CrtStyle.Muted, TextAnchor.MiddleLeft, false, true);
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
                    int n = CedEnemies.Length + 1;
                    var shown = CedSpawnOf(0, 0);
                    cedEnemy = ((cedEnemy + CedStepRow(Row(0), "KIND", shown.Basic ? "BASIC (FACTION)" : CedSpawnName(shown), CedSpawnColor(shown))) % n + n) % n;
                    cedEnemyCount = Mathf.Clamp(cedEnemyCount + CedStepRow(Row(1), "COUNT", "x" + cedEnemyCount, CrtStyle.Ink), 1, 8);
                    Ui.Label(Row(2), cedEnemy == 0 ? "Basic: the faction's basic enemy as the room is built." : "Click to place. They sleep until seen.", 9, CrtStyle.Muted, TextAnchor.MiddleLeft, false, true);
                }
                else
                    Ui.Label(new Rect(inner.x, inner.y + 16f, inner.width, 44f), CedToolHint(cedTool), 10, CrtStyle.Muted, TextAnchor.UpperLeft, false, true);
                return;
            }

            var head = new Rect(inner.x, inner.y, inner.width, 14f);
            CedSection(head, "SELECTED: " + CedThingName(l, cedSelKind, cedSelIdx));
            if (DkKey(new Rect(head.xMax - 60f, head.y - 2f, 60f, 16f), "DELETE", false, FxCalm, size: 9, minSize: 8, danger: true, rawSize: true))
            {
                CedDeleteSel(l);
                return;
            }
            int[] v;
            if (cedSelKind == CedThing.Spawn)
            {
                var s = l.Spawns[cedSelIdx];
                int ei = CedEnemyIndexOf(s), n = CedEnemies.Length + 1;
                int st = CedStepRow(Row(0), "KIND", s.Basic ? "BASIC (FACTION)" : CedSpawnName(s), CedSpawnColor(s));
                int dc = CedStepRow(Row(1), "COUNT", "x" + s.Count, CrtStyle.Ink);
                if (st != 0 || dc != 0)
                {
                    CedPush();
                    cedEnemy = ((ei + st) % n + n) % n;
                    cedEnemyCount = Mathf.Clamp(s.Count + dc, 1, 8);
                    s = CedSpawnOf(s.X, s.Y);
                    l.Spawns[cedSelIdx] = s;
                }
                v = CedNumRow(Row(2), "SPOT", "p", new[] { "x", "y" }, new[] { s.X, s.Y }, new[] { 0, 0 }, new[] { C, C });
                if (v[0] != s.X || v[1] != s.Y)
                    l.Spawns[cedSelIdx] = s.At(v[0], v[1]);
                return;
            }
            var it = CedArray(l, cedSelKind)[cedSelIdx];
            switch (cedSelKind)
            {
                case CedThing.Wall:
                    v = CedNumRow(Row(0), "SPOT", "p", new[] { "x", "y" }, new[] { it[0], it[1] }, new[] { 0, 0 }, new[] { C - it[2], C - it[3] });
                    it[0] = v[0]; it[1] = v[1];
                    v = CedNumRow(Row(1), "SIZE", "s", new[] { "w", "h" }, new[] { it[2], it[3] }, new[] { 25, 25 }, new[] { C - it[0], C - it[1] });
                    it[2] = v[0]; it[3] = v[1];
                    Ui.Label(Row(2), "Drag a corner to resize. 25 = the outer wall's thickness.", 9, CrtStyle.Muted, TextAnchor.MiddleLeft, false, true);
                    break;
                case CedThing.Sleeper:
                case CedThing.Loot:
                case CedThing.Trap:
                    v = CedNumRow(Row(0), "SPOT", "p", new[] { "x", "y" }, new[] { it[0], it[1] }, new[] { 0, 0 }, new[] { C, C });
                    it[0] = v[0]; it[1] = v[1];
                    if (cedSelKind == CedThing.Trap)
                    {
                        int w = CedPairRow(Row(1), "AGAINST", "OPEN FLOOR", "A WALL", it[2], CrtStyle.Danger);
                        if (w != it[2]) { CedPush(); it[2] = w; }
                    }
                    break;
                case CedThing.Pit:
                    v = CedNumRow(Row(0), "SPOT", "p", new[] { "x", "y" }, new[] { it[0], it[1] }, new[] { 0, 0 }, new[] { C, C });
                    it[0] = v[0]; it[1] = v[1];
                    if (it.Length == 3)
                        it[2] = CedNumRow(Row(1), "RADIUS", "r", new[] { "r" }, new[] { it[2] }, new[] { 25 }, new[] { 300 })[0];
                    else
                    {
                        v = CedNumRow(Row(1), "SIZE", "s", new[] { "w", "h" }, new[] { it[2], it[3] }, new[] { 50, 50 }, new[] { C, C });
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
                    v = CedNumRow(Row(1), "SPOT", "p", new[] { "x", "y" }, new[] { it[1], it[2] }, new[] { 0, 0 }, new[] { C, C });
                    it[1] = v[0]; it[2] = v[1];
                    break;
                }
                case CedThing.SetTrap:
                    if (it[0] == (int)TrapKind.Laser)
                    {
                        v = CedNumRow(Row(0), "END A", "a", new[] { "x", "y" }, new[] { it[1], it[2] }, new[] { 0, 0 }, new[] { C, C });
                        it[1] = v[0]; it[2] = v[1];
                        v = CedNumRow(Row(1), "END B", "b", new[] { "x", "y" }, new[] { it[3], it[4] }, new[] { 0, 0 }, new[] { C, C });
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
                        v = CedNumRow(Row(0), "SPOT", "p", new[] { "x", "y" }, new[] { it[1], it[2] }, new[] { 0, 0 }, new[] { C, C });
                        it[1] = v[0]; it[2] = v[1];
                        v = CedNumRow(Row(1), "SIZE", "s", new[] { "w", "h" }, new[] { it[3], it[4] }, new[] { 50, 50 }, new[] { C, C });
                        it[3] = v[0]; it[4] = v[1];
                        if (it.Length < 9)
                            CedArray(l, CedThing.SetTrap)[cedSelIdx] = it = new[] { it[0], it[1], it[2], it[3], it[4], it[5], 0, 0, 0 };
                        CedOddsRows(Row, 2, it, 6, true, false);  // (one row: spikes / slow / turret by colour; the header shows what's empty, a click on the square flips its beat)
                        Ui.Label(Row(3), "Spikes, slow, turret. Click it to flip its beat (" + (it[5] == 0 ? "A)." : "B)."), 9, CrtStyle.Muted, TextAnchor.MiddleLeft);
                    }
                    else if (it[0] == (int)TrapKind.Turret)
                    {
                        v = CedNumRow(Row(0), "SPOT", "p", new[] { "x", "y" }, new[] { it[1], it[2] }, new[] { 0, 0 }, new[] { C, C });
                        it[1] = v[0]; it[2] = v[1];
                        Ui.Label(Row(1), "It sits in the wall straight out from here.", 9, CrtStyle.Muted, TextAnchor.MiddleLeft);
                    }
                    else
                    {
                        v = CedNumRow(Row(0), "SPOT", "p", new[] { "x", "y" }, new[] { it[1], it[2] }, new[] { 0, 0 }, new[] { C, C });
                        it[1] = v[0]; it[2] = v[1];
                        v = CedNumRow(Row(1), "SIZE", "s", new[] { "w", "h" }, new[] { it[3], it[4] }, new[] { 50, 50 }, new[] { C, C });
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

        static readonly string[] CedTierNames = { "ANY ROOM", "TIER I", "TIER II", "TIER III" };

        /// A mystery door tier's colour (CellLayout.Tier: 0 any, else a MysteryTier + 1), as the doors show it (MysteryTierColor).
        static Color CedTierInk(int tier) => tier >= 1 && tier <= 3 ? MysteryTierColor((MysteryTier)(tier - 1)) : CrtStyle.Muted;

        /// THIS LAYOUT: its name (your templates can be renamed), the middle chest and its mystery door tier.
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
            int ci = Mathf.Max(0, Array.IndexOf(CedChestChoices, l.Chest));
            int st = CedStepRow(new Rect(inner.x, nameRow.yMax + 3f, inner.width, 20f), "MIDDLE", CedChestName(l.Chest) + (l.Chest > 0 ? " CHEST" : ""),
                l.Chest > 0 ? ChestInkOf((ChestKind)(l.Chest - 1)).ToColor() : CrtStyle.Muted);
            if (st != 0)
            {
                CedPush();
                l.Chest = CedChestChoices[((ci + st) % CedChestChoices.Length + CedChestChoices.Length) % CedChestChoices.Length];
            }
            int tierStep = CedStepRow(new Rect(inner.x, nameRow.yMax + 26f, inner.width, 20f), "TIER", CedTierNames[Mathf.Clamp(l.Tier, 0, 3)], CedTierInk(l.Tier));
            if (tierStep != 0)
            {
                CedPush();
                l.Tier = ((l.Tier + tierStep) % CedTierNames.Length + CedTierNames.Length) % CedTierNames.Length;  // (a tiered layout: only that tier's mystery rooms take it, CellLayouts.TierPlan)
            }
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

        static readonly string[] CedRevertItems = { "TO LAST SAVE", "TO THE CODE" };

        /// REVERT's list: wider than its key, opening upward over the right column.
        static Rect CedRevertField(Rect key) => new Rect(key.xMax - 150f, key.y, 150f, key.height);

        void CedRevert(int how)
        {
            CedPush();
            if (how == 0)
            {
                CedReplace(cedMine >= 0 ? new CellLayout { Name = "", Walls = new int[0][], Sleepers = new int[0][], Traps = new int[0][], Loot = new int[0][], Pits = new int[0][] } : CellLayoutEdits.Clone(CellLayouts.All[cedIndex]));
                cedNote = "Back to the last save.";
            }
            else
            {
                CedReplace(CellLayoutEdits.Original(cedIndex));
                cedNote = "The code's layout (SAVE to keep it).";
            }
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
            if (DkKey(a[3], "REVERT", cedRevertOpen, 10))
                cedRevertOpen = !cedRevertOpen;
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
            if (DkKey(turn, "TURN " + cedRot * 90 + "°", cedRot > 0, 10))
                cedRot = (cedRot + 1) & 3;
            var mx = new Rect(turn.xMax + 4f, bar.y, 76f, bar.height);
            var my = new Rect(mx.xMax + 4f, bar.y, 76f, bar.height);
            if (DkTintKey(mx, "MIRROR X", CrtStyle.Gold, cedMirrorX, 10)) cedMirrorX = !cedMirrorX;
            if (DkTintKey(my, "MIRROR Y", CrtStyle.Gold, cedMirrorY, 10)) cedMirrorY = !cedMirrorY;
            var pr = DrawCedGenKeys(new Rect(my.xMax + 8f, bar.y, bar.xMax - my.xMax - 8f, bar.height), l);
            if (problems.Count == 0)
                Ui.Label(pr, "NO PROBLEMS", 9, CrtStyle.Head.WithAlpha(0.7f), TextAnchor.MiddleRight, true);
            else
            {
                cedProbFocus %= problems.Count;
                string t = "! " + problems.Count + (problems.Count == 1 ? " PROBLEM" : " PROBLEMS") + (problems.Count > 1 ? "  (" + (cedProbFocus + 1) + "/" + problems.Count + ")" : "");
                if (DkDangerKey(pr, t, true, 10))
                    cedProbFocus = (cedProbFocus + 1) % problems.Count;
            }
            int[] counts = { l.Walls.Length, l.Sleepers.Length + l.Traps.Length + l.Loot.Length, l.SetTraps.Length, l.Pits.Length, l.Chests.Length + (l.Chest != 0 ? 1 : 0), l.Spawns.Length, -1 };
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
