using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Cell Editor's WHOLE ROOM mode (owner Dec 3, Docs/CellDesigner.md "Whole rooms"): a piece shape's cells drawn as one canvas
    /// with every tool (the CELLS tab's canvas, its frame the shape's cell box: `CedFW` / `CedFH`). Opened blank from the CELLS list's
    /// WHOLE ROOM (a shape picker) or from a room on the ROOMS tab (EDIT AS ONE: its set put together, `RoomWhole.Compose`). SAVE TO ROOM
    /// cuts it into a cell per slot (`RoomWhole.Split`: yours, rooms only, each knowing its open seams) that go in as one SET of the room,
    /// then saves the cells and rooms as SAVE does; TEST builds the room in your run.
    public partial class ArenaApp
    {
        bool cedWholeOn;                // drawing a whole room
        PieceShape cedWholeShape;
        CellLayout cedWhole;            // the drawing, in the shape's frame (600 a cell)
        string cedWholeRoom;            // the room it goes into (null: a new room on SAVE)
        int cedWholeSet = -1;           // ...and which of its sets (-1: a new set)
        string cedWholeName = "";
        string cedWholeSaved = "";      // the drawing as opened or last saved (UNSAVED check)
        CellLayout cedWholeOpened;      // a drawing not in a room yet (rolled cells drawn as one): as opened, for REVERT
        bool cedWholeBack;              // BACK pressed once with unsaved changes
        int cedWholeTier, cedWholeVariant;  // a room's tier variant being drawn (Docs/RoomTiers.md: contents only), else 0
        string cedWholeBaseShape = "";  // ...and BASE's walls and pits, which it may not change
        CellLayout cedWholeBase;        // ...BASE as a whole drawing (SHOW BASE draws its contents faint; its walls and pits are put back)
        bool cedWholeGhost = true;      // SHOW BASE
        int cedWholeFromTab = -1;       // the tab it was opened from (BACK goes there)

        /// A tier variant is drawn: contents only, the walls and pits are BASE's.
        bool CedShapeLocked => cedWholeOn && cedWholeTier > 0;

        /// Tools a tier variant can't use (walls, pits, stamps).
        bool CedToolLocked(CellTool t) => CedShapeLocked && (t == CellTool.Wall || t == CellTool.LowWall || t == CellTool.Pit || t == CellTool.Stamp || t == CellTool.Node);

        /// A tier variant's walls, pits and shifting walls put back to BASE's if anything (a group move, a paste) changed them.
        void CedKeepBaseShape()
        {
            if (!CedShapeLocked || cedWholeBase == null || cedWhole == null || CedShapeKey(cedWhole) == cedWholeBaseShape)
                return;
            var b = CellLayoutEdits.Clone(cedWholeBase);
            cedWhole.Walls = b.Walls;
            cedWhole.Pits = b.Pits;
            cedWhole.Shifters = b.Shifters;
            cedWhole.LowWalls = b.LowWalls;
            cedNote = "Walls and pits are BASE's on a tier variant: draw them on BASE (EDIT AS ONE on the ROOMS tab's BASE).";
        }
        Rect cedShapeAt;

        /// The canvas frame: one cell (600 x 600) or the whole room's cell box.
        int CedFW { get { if (!cedWholeOn) return CellLayouts.Cell; RoomWhole.Frame(cedWholeShape, out int w, out _); return w; } }
        int CedFH { get { if (!cedWholeOn) return CellLayouts.Cell; RoomWhole.Frame(cedWholeShape, out _, out int h); return h; } }

        /// The cells on the canvas: {x, y, seams, slot} each (one cell: its own seams; a whole room: each slot's cell).
        List<int[]> CedFrameCells()
        {
            var r = new List<int[]>();
            if (!cedWholeOn)
            {
                r.Add(new[] { 0, 0, CedLayout().Seams, 0 });
                return r;
            }
            int n = Expansion.PieceShapeCells(cedWholeShape);
            for (int i = 0; i < n; i++)
            {
                var o = RoomWhole.Origin(cedWholeShape, i);
                r.Add(new[] { o[0], o[1], RoomWhole.SeamsOf(cedWholeShape, i), i });
            }
            return r;
        }

        /// A cell's middle chest: the layout's own, or a whole room's slot's.

        /// The frame's squares that aren't the room's (an L's empty corner): dark, hatched, OFF THE ROOM.
        void CedDrawOffCells(Func<float, float, float, float, Rect> At)
        {
            const int C = CellLayouts.Cell;
            for (int y = 0; y < CedFH; y += C)
                for (int x = 0; x < CedFW; x += C)
                {
                    if (RoomWhole.SlotAt(cedWholeShape, x + C / 2, y + C / 2) >= 0)
                        continue;
                    var r = At(x, y, C, C);
                    Ui.Fill(r, new Color(0f, 0f, 0f, 0.55f));
                    for (int d = 50; d < 2 * C; d += 50)  // (diagonal hatching, as dashes)
                        for (int u = 0; u < d; u += 10)
                        {
                            int hx = x + u, hy = y + d - u;
                            if (hx < x + C - 3 && hy < y + C - 3 && hy > y)
                                Ui.Fill(At(hx, hy, 3, 3), CrtStyle.Ink.WithAlpha(0.08f));
                        }
                    Ui.Label(r, "OFF THE ROOM", 10, CrtStyle.Muted, TextAnchor.MiddleCenter, true);
                }
        }

        /// The canvas in `area`, sized to the room's shape (whole pixels a square's worth, centred).
        Rect CedWholeCanvasRect(Rect area)
        {
            float k = Mathf.Min(area.width / CedFW, area.height / CedFH);
            float w = Mathf.Floor(CedFW * k), h = Mathf.Floor(CedFH * k);
            return new Rect(Mathf.Floor(area.x + (area.width - w) / 2f), area.y, w, h);
        }

        string CedWholeKey() => CellLayoutEdits.Line(cedWhole);

        bool CedWholeDirty
        {
            get
            {
                if (!cedWholeOn)
                    return false;
                long key = CedCheckKey();  // (the whole room written out is long: once per click, key or edit, not every GUI event)
                if (key < 0 || key != cedWholeDirtyKey || cedWholeDirtyOf != cedWhole || !ReferenceEquals(cedWholeDirtySaved, cedWholeSaved))
                {
                    cedWholeDirtyNow = CedWholeKey() != cedWholeSaved;
                    cedWholeDirtyKey = key;
                    cedWholeDirtyOf = cedWhole;
                    cedWholeDirtySaved = cedWholeSaved;
                }
                return cedWholeDirtyNow;
            }
        }

        bool cedWholeDirtyNow;
        long cedWholeDirtyKey = -1L;
        CellLayout cedWholeDirtyOf;
        string cedWholeDirtySaved;

        /// Opens a whole room to draw: a room's set put together (SLOTS: each slot's first cell), or blank for a new room of `shape`; with a
        /// `tier` (1-3), the room's variant `variant` of it, its contents to change (walls and pits stay BASE's: RoomTiersUi.cs).
        void CedOpenWhole(PieceShape shape, RoomDesign room, int set, int tier = 0, int variant = 0)
        {
            if (!cedWholeOn)
            {
                cedWholeFromTab = cedTab;
                CedStashHistory();  // (the open cell's UNDO kept for when the room closes)
            }
            cedWholeTier = room != null ? tier : 0;
            cedWholeVariant = room != null && tier > 0 ? variant : 0;
            cedWholeShape = shape;
            cedWholeRoom = room?.Name;
            cedWholeSet = room == null ? 0 : room.Sets ? set : -1;
            cedWholeName = room?.Name ?? RdNewName(Expansion.PieceShapeName(shape));
            cedWholeOpened = null;  // (CedWholeInPlace keeps its rolled cells here)
            if (room != null)
            {
                var picks = RoomDesigns.Shown(room, room.Sets ? set : 0);
                cedWhole = RoomWhole.Compose(shape, picks, RoomDesigns.ShownSets(room, picks, cedWholeTier, cedWholeVariant));
                cedWholeBaseShape = CedShapeKey(cedWhole);
                cedWholeBase = RoomWhole.Compose(shape, picks);
            }
            else
            {
                cedWhole = RoomWhole.Blank();
                cedWholeBase = null;
            }

            cedWhole.Name = cedWholeName;
            cedWholeOn = true;
            if (CedToolLocked(cedTool))
                cedTool = CellTool.Chest;  // (a tier variant: contents only)
            cedWholeSaved = CedWholeKey();
            cedWholeBack = false;
            cedShapePop = false;
            cedTab = 0;
            cedUndo.Clear();
            cedRedo.Clear();
            CedResetDrag();
            CedClearBoxes();
            CedSelect(CedThing.None, -1);
            GUIUtility.keyboardControl = 0;
            cedNote = room == null ? "A blank " + Expansion.PieceShapeName(shape) + ". SAVE TO ROOM makes it a room."
                : cedWholeTier > 0 ? room.Name + ", tier " + RdTierName(cedWholeTier) + " variant " + cedWholeVariant + ": change its chests, loot, enemies and traps (walls and pits are BASE's)."
                : room.Sets ? room.Name + ", set " + (set + 1) + "."
                : room.Name + " (SLOTS): SAVE adds it as a SET.";
        }

        /// A drawing's walls and pits (what a tier variant may not change).
        static string CedShapeKey(CellLayout l)
        {
            var b = new System.Text.StringBuilder();
            foreach (var w in l.Walls ?? new int[0][]) b.Append(string.Join(",", w)).Append(';');
            b.Append('|');
            foreach (var p in l.Pits ?? new int[0][]) b.Append(string.Join(",", p)).Append(';');
            b.Append('|');
            foreach (var s in l.Shifters ?? new int[0][]) b.Append(string.Join(",", s)).Append(';');
            b.Append('|');
            foreach (var w in l.LowWalls ?? new int[0][]) b.Append(string.Join(",", w)).Append(';');
            return b.ToString();
        }

        /// A tier variant's drawing into its room's cells (not the files): each cell's contents as that variant's set. Null (and `why`) if
        /// the walls or pits changed (BASE's alone) or the drawing has problems.
        RoomDesign CedWholeCommitTier(out string why)
        {
            var room = RoomDesigns.All.Find(d => d.Name == cedWholeRoom && d.Shape == cedWholeShape);
            if (room == null)
            {
                why = "Not saved: the room is gone.";
                return null;
            }
            if (CedShapeKey(cedWhole) != cedWholeBaseShape)
            {
                why = "Not saved: a tier variant keeps BASE's walls and pits. REVERT them (draw walls and pits on BASE: EDIT AS ONE with the BASE tab).";
                return null;
            }
            var problems = RoomWhole.Problems(cedWholeShape, cedWhole);
            if (problems.Count > 0)
            {
                why = "Not saved: " + problems[0].Text + ". Fix it first (the red rings).";
                return null;
            }
            var shown = RoomDesigns.Shown(room, room.Sets ? Mathf.Max(0, cedWholeSet) : 0);
            var parts = RoomWhole.Split(cedWholeShape, cedWhole, shown.ConvertAll(p => p.Cell));
            var had = RoomDesigns.Variants(room, cedWholeTier).Find(v => v[0] == cedWholeVariant);
            RdApplyCells(RoomDesigns.PutVariant(room, shown, parts, cedWholeTier, cedWholeVariant, had != null ? had[1] : 1));
            cedWholeSaved = CedWholeKey();
            rdShape = (int)cedWholeShape;
            rdRoom = RoomDesigns.All.IndexOf(room);
            rdTier = cedWholeTier;
            rdVariant = cedWholeVariant;
            why = "";
            return room;
        }

        void CedCloseWhole()
        {
            cedWholeOn = false;
            if (cedWholeFromTab >= 0)
                cedTab = cedWholeFromTab;  // (back where it was opened from: the ROOMS tab, or CELLS)
            cedWholeFromTab = -1;
            cedWholeBase = null;
            cedWholeTier = 0;
            cedWholeVariant = 0;
            cedWholeBack = false;
            CedLoadHistory();  // (the cell's own UNDO back)
            CedResetDrag();
            CedClearBoxes();
            CedSelect(CedThing.None, -1);
        }

        /// How many room slots (or set slots) name this cell.
        static int CedUses(string cell)
        {
            int n = 0;
            foreach (var d in RoomDesigns.All)
            {
                foreach (var s in d.SetList) foreach (var p in s.Cells) if (p.Cell == cell) n++;
                foreach (var s in d.Slots) foreach (var p in s) if (p.Cell == cell) n++;
            }
            return n;
        }

        /// The drawing into the game (not the files): its cells cut and put in the pile (a cell of this set that's yours and used nowhere
        /// else is drawn over; else a new one), the room's set pointing at them. Null (and `why`) if the drawing has problems.
        RoomDesign CedWholeCommit(out string why)
        {
            if (cedWholeTier > 0)
                return CedWholeCommitTier(out why);
            var problems = RoomWhole.Problems(cedWholeShape, cedWhole);
            if (problems.Count > 0)
            {
                why = "Not saved: " + problems[0].Text + ". Fix it first (the red rings).";
                return null;
            }
            RdPush();
            string nm = cedWholeName.Replace("\t", " ").Replace("|", "/").Replace(";", ",").Replace("@", "a").Trim();
            var room = cedWholeRoom == null ? null : RoomDesigns.All.Find(d => d.Name == cedWholeRoom && d.Shape == cedWholeShape);
            if (room == null)
            {
                if (nm.Length == 0 || RoomDesigns.All.Exists(d => d.Name == nm)) nm = RdNewName(nm.Length > 0 ? nm : Expansion.PieceShapeName(cedWholeShape));
                room = RoomDesign.New(nm, cedWholeShape);
                room.Sets = true;
                RoomDesigns.All.Add(room);
                cedWholeSet = 0;
            }
            else if (nm.Length > 0 && nm != room.Name && !RoomDesigns.All.Exists(d => d.Name == nm))
                room.Name = nm;
            room.Fit();
            if (!room.Sets)
            {
                room.Sets = true;
                cedWholeSet = -1;
            }
            if (cedWholeSet < 0 || cedWholeSet >= room.SetList.Count)
            {
                bool blank = room.SetList.Count == 1 && room.SetList[0].Cells.TrueForAll(p => p.Cell.Length == 0);
                if (!blank)
                    room.SetList.Add(new RoomSet());
                room.Fit();
                cedWholeSet = room.SetList.Count - 1;
            }
            var set = room.SetList[cedWholeSet];
            int n = room.SlotCount;
            var names = new string[n];
            var reuse = new bool[n];
            for (int i = 0; i < n; i++)
            {
                string old = set.Cells[i].Cell;
                int oi = CellLayouts.IndexOf(old);
                reuse[i] = oi >= 0 && CellLayouts.All[oi].Made && CedUses(old) == 1;
                names[i] = old;
            }
            var parts = RoomWhole.Split(cedWholeShape, cedWhole, names);
            CedLayout();  // (the working copies sized to the pile)
            for (int i = 0; i < n; i++)
            {
                if (reuse[i])
                {
                    int at = CellLayouts.IndexOf(names[i]);
                    parts[i].Sets = CellLayouts.All[at].Sets;  // (a redrawn cell keeps its content sets: Docs/CellContentSets.md)
                    CellLayoutEdits.Set(at, parts[i]);
                    if (at < cedWork.Length) cedWork[at] = null;  // (the pile has it now)
                    cedTested = true;
                }
                else
                {
                    string stem = room.Name + " " + (cedWholeSet > 0 ? (cedWholeSet + 1).ToString() : "") + RoomDesigns.SlotName(i);
                    int at = CellLayoutEdits.AddNew(parts[i], stem);
                    names[i] = CellLayouts.All[at].Name;
                }
                set.Cells[i] = new RoomPick(names[i], 1, 0);
            }
            CellLayouts.ForgetTurned();
            cedWholeRoom = room.Name;
            cedWholeName = room.Name;
            cedWhole.Name = room.Name;
            cedWholeSaved = CedWholeKey();
            rdShape = (int)cedWholeShape;
            rdRoom = RoomDesigns.All.IndexOf(room);
            rdSet = cedWholeSet;
            why = "";
            return room;
        }

        /// SAVE TO ROOM (and Ctrl+S): the drawing into its room, then the cells and rooms saved as SAVE does.
        void CedWholeSave()
        {
            var room = CedWholeCommit(out string why);
            if (room == null)
            {
                cedNote = why;
                return;
            }
            if (game.CellEdOn && !session.IsHost)
            {
                cedNote = "In " + room.Name + " for everyone now (the host's SAVE writes it to the files).";
                return;
            }
            CedSaveCells();
            if (cedWholeTier > 0)
            {
                if (!cedNote.StartsWith("Not saved") && !cedNote.StartsWith("Couldn't"))
                {
                    rdCellsTouched = false;
                    cedNote = "Saved " + room.Name + "'s tier " + RdTierName(cedWholeTier) + " variant " + cedWholeVariant + " on its " + RoomDesigns.CellsOf(room).Count + " cells."
                        + (room.Live ? "" : " It's a DRAFT: set it LIVE on the ROOMS tab.");
                }
                return;
            }
            var set = room.SetList[cedWholeSet];
            if (!cedNote.StartsWith("Not saved") && !cedNote.StartsWith("Couldn't"))
                cedNote = "Saved " + room.Name + ": set " + (cedWholeSet + 1) + " is its " + set.Cells.Count + " cells (" + string.Join(", ", set.Cells.ConvertAll(p => p.Cell).ToArray()) + ")."
                    + (room.Live ? "" : " It's a DRAFT: set it LIVE on the ROOMS tab.");
        }

        /// TEST: the drawing into its room (not the files) and the room built in your run, as drawn.
        void CedWholeTest()
        {
            var room = CedWholeCommit(out string why);
            if (room == null)
            {
                cedNote = why;
                return;
            }
            RdTest(room);
            if (rdNote.Length > 0 && cellEditorOpen)
                cedNote = rdNote;
        }

        /// COPY CODE: the drawing into its room (not the files, as TEST does), then the room's line and all its cells to the clipboard.
        void CedWholeCopy()
        {
            var room = CedWholeCommit(out string why);
            if (room == null)
            {
                cedNote = why.Replace("Not saved", "Not copied");
                return;
            }
            RdCopyCode(room);
            cedNote = rdNote;
        }

        /// THIS ROOM, in place of THIS LAYOUT: the room's name.
        void DrawCedWholeBox(Rect box, CellLayout l)
        {
            if (cedWholeTier > 0)
            {
                DrawCedWholeTierBox(box);
                return;
            }
            DkSub(box);
            var inner = new Rect(box.x + 6f, box.y + 4f, box.width - 12f, box.height - 8f);
            int n = Expansion.PieceShapeCells(cedWholeShape);
            CedSection(new Rect(inner.x, inner.y, inner.width, 12f), "THIS ROOM", Expansion.PieceShapeName(cedWholeShape).ToLowerInvariant() + " · " + n + " cells"
                + (cedWholeTier > 0 ? " · tier " + RdTierName(cedWholeTier) + " variant " + cedWholeVariant : cedWholeRoom == null ? " · new" : cedWholeSet >= 0 ? " · set " + (cedWholeSet + 1) : " · new set"));
            var nameRow = new Rect(inner.x, inner.y + 16f, inner.width, 20f);
            Ui.Label(new Rect(nameRow.x, nameRow.y, 50f, 20f), "NAME", 9, CrtStyle.Desc, TextAnchor.MiddleLeft, true);
            cedWholeName = DkField(new Rect(nameRow.x + 52f, nameRow.y, nameRow.width - 52f, 20f), cedWholeName, 28, 11);
        }

        /// THIS ROOM on a tier variant: the room's name (renamed on the ROOMS tab), the tiers and their variants to switch to (your changes go
        /// with you: SAVE TO ROOM or the ROOMS tab's SAVE writes them), + / DUPLICATE, the variant's WEIGHT and SHOW BASE.
        void DrawCedWholeTierBox(Rect box)
        {
            DkSub(box);
            var inner = new Rect(box.x + 6f, box.y + 4f, box.width - 12f, box.height - 8f);
            var room = RoomDesigns.All.Find(d => d.Name == cedWholeRoom && d.Shape == cedWholeShape);
            CedSection(new Rect(inner.x, inner.y, inner.width, 12f), "THIS ROOM · " + (cedWholeRoom ?? "").ToUpperInvariant(), "contents only");
            if (room == null)
                return;
            float ry = inner.y + 16f;
            var tabs = DkStack.Cells(new Rect(inner.x, ry, inner.width, 20f), 4, 2f);
            for (int t = 0; t <= RoomDesigns.Tiers; t++)
            {
                int n = t == 0 ? 0 : RoomDesigns.Variants(room, t).Count;
                if (DkTinyKey(tabs[t], RdTierName(t) + (n > 0 ? " ·" + n : ""), cedWholeTier == t, 10, RdTierInk(t)) && cedWholeTier != t)
                {
                    if (t == 0) { CedWholeSwitch(room, 0, 0); return; }
                    var vs = RoomDesigns.Variants(room, t);
                    if (vs.Count == 0) cedNote = "Tier " + RdTierName(t) + " has no variants yet: + below makes one (pick the tier on the ROOMS tab).";
                    else { CedWholeSwitch(room, t, vs[0][0]); return; }
                }
            }
            ry += 24f;
            var list = RoomDesigns.Variants(room, cedWholeTier);
            float x = inner.x;
            foreach (var v in list)
            {
                var k = new Rect(x, ry, 24f, 20f);
                if (k.xMax > inner.xMax - 120f) break;
                bool bad = RoomDesigns.VariantProblems(room, cedWholeTier, v[0]).Count > 0;
                if (DkTinyKey(k, (bad ? "!" : "") + v[0], cedWholeVariant == v[0], 10, bad ? CrtStyle.Danger : RdTierInk(cedWholeTier)) && cedWholeVariant != v[0])
                {
                    CedWholeSwitch(room, cedWholeTier, v[0]);
                    return;
                }
                x = k.xMax + 2f;
            }
            if (DkTinyKey(new Rect(x, ry, 24f, 20f), "+", false, 12, RdTierInk(cedWholeTier)) && CedWholeKeep())
            {
                rdTier = cedWholeTier;
                RdNewVariant(room);
                return;
            }
            if (DkTintKey(new Rect(inner.xMax - 90f, ry, 90f, 20f), "DUPLICATE", RdTierInk(cedWholeTier), false, 9) && CedWholeKeep())
            {
                rdTier = cedWholeTier;
                rdVariant = cedWholeVariant;
                RdDuplicateVariant(room);
                return;
            }
            ry += 24f;
            var me = list.Find(v => v[0] == cedWholeVariant);
            if (me != null)
            {
                Ui.Label(new Rect(inner.x, ry, 50f, 20f), "WEIGHT", 9, CrtStyle.Desc, TextAnchor.MiddleLeft, true);
                int w = RdWeight(new Rect(inner.x + 52f, ry + 1f, 66f, 18f), me[1]);
                if (w != me[1])
                    RdApplyCells(RoomDesigns.EditVariant(room, cedWholeTier, cedWholeVariant, w));
            }
            if (DkToolKey(new Rect(inner.xMax - 90f, ry, 90f, 20f), "SHOW BASE", cedWholeGhost, 9, false, CrtStyle.Head))
                cedWholeGhost = !cedWholeGhost;
        }

        /// The drawing kept in its room (not the files) before switching away; false (and why in the note) if it can't be.
        bool CedWholeKeep()
        {
            if (!CedWholeDirty)
                return true;
            if (CedWholeCommitTier(out string why) != null)
                return true;
            cedNote = why;
            return false;
        }

        /// To another tier variant of the room (tier 0: back to the ROOMS tab on BASE), keeping this one's changes in the room.
        void CedWholeSwitch(RoomDesign room, int tier, int v)
        {
            if (!CedWholeKeep())
                return;
            bool kept = rdCellsTouched;
            if (tier == 0)
            {
                CedCloseWhole();
                rdTier = 0;
                rdVariant = 0;
                rdNote = kept ? "Your variant changes are kept: SAVE writes them." : "";
                return;
            }
            rdTier = tier;
            rdVariant = v;
            CedOpenWhole(room.Shape, room, Mathf.Max(0, cedWholeSet), tier, v);
            if (kept) cedNote += " (Your last variant's changes are kept: SAVE TO ROOM or SAVE writes them.)";
        }

        /// REVERT in whole mode: the room as saved (a drawing not in a room yet: its cells as opened, and its name), one UNDO step.
        void CedWholeRevert()
        {
            CedPush();
            var room = cedWholeRoom == null ? null : RoomDesigns.All.Find(d => d.Name == cedWholeRoom);
            if (room == null && cedWholeOpened != null)  // (not a room yet: back to the cells as opened, its name too)
            {
                CedReplace(CellLayoutEdits.Clone(cedWholeOpened));
                cedWholeName = cedWholeOpened.Name;
                CedResetDrag();
                CedClearBoxes();
                cedNote = "Back to the rolled cells as opened (UNDO takes it back again).";
                return;
            }
            var undo = new List<CellLayout>(cedUndo);
            CedOpenWhole(cedWholeShape, room, Mathf.Max(0, cedWholeSet), cedWholeTier, cedWholeVariant);
            cedUndo.AddRange(undo);
            cedNote = "Back to the room as saved (UNDO takes it back again).";
        }

        /// The action bar in whole mode: UNDO / REDO / MORE (REVERT, CLEAR, COPY CODE), then TEST / SAVE TO ROOM / BACK.
        void DrawCedWholeActions(Rect area, CellLayout l)
        {
            bool dirty = CedWholeDirty;
            DrawCedActionBar(area, cedUndo.Count > 0, CedUndo, cedRedo.Count > 0, CedRedoStep, "TEST", true, CedWholeTest, "SAVE TO ROOM", dirty, CedWholeSave,
                new List<CedItem>
                {
                    Item("REVERT", CedWholeRevert, "to the room as saved"),
                    Item("CLEAR CANVAS", () =>
                    {
                        CedPush();
                        CedReplace(RoomWhole.Blank(l.Name));
                        CedClearBoxes();
                        CedSelect(CedThing.None, -1);
                    }, "", true),
                    Item("COPY CODE", CedWholeCopy, "the whole room, for Claude"),
                },
                cedWholeBack ? "SURE?" : "BACK", cedWholeBack, () =>
                {
                    if (dirty && !cedWholeBack)
                    {
                        cedWholeBack = true;
                        cedNote = "Unsaved changes: BACK again drops them (SAVE TO ROOM keeps them).";
                    }
                    else
                    {
                        CedCloseWhole();
                        cedNote = "";
                    }
                });
        }

        /// The canvas bar's right side in whole mode: the shape and its cells; returns what's left for the problems chip.
        Rect DrawCedWholeBarKeys(Rect pr)
        {
            var tag = new Rect(pr.x, pr.y, 150f, pr.height);
            RdShapeIcon(new Rect(tag.x, tag.y + 2f, 20f, 20f), cedWholeShape, CrtStyle.Gold);
            Ui.Label(new Rect(tag.x + 24f, tag.y, tag.width - 24f, tag.height), cedWholeTier > 0 ? "TIER " + RdTierName(cedWholeTier) + " · VARIANT " + cedWholeVariant
                : "WHOLE " + Expansion.PieceShapeName(cedWholeShape).ToUpperInvariant(), 10, cedWholeTier > 0 ? RdTierInk(cedWholeTier) : CrtStyle.Gold, TextAnchor.MiddleLeft, true);
            return new Rect(tag.xMax + 4f, pr.y, pr.xMax - tag.xMax - 4f, pr.height);
        }

        /// WHOLE ROOM's shape picker (by the CELLS list's key): the nine shapes; a click opens that shape blank.
        void DrawCedShapePop()
        {
            if (!cedShapePop || cedWholeOn)
                return;
            const float tile = 66f, gap = 4f;
            var r = new Rect(cedShapeAt.xMax + 10f, cedShapeAt.yMax - (3 * (tile + gap) + 26f), 3 * (tile + gap) + 8f, 3 * (tile + gap) + 26f);
            cedPopRect = r;
            Ui.Fill(r, CrtStyle.PanelShade.WithAlpha(1f));  // (opaque: the canvas stays out of view under it)
            DkSub(r);
            Ui.Label(new Rect(r.x + 6f, r.y + 3f, r.width - 12f, 16f), "DRAW A WHOLE ROOM", 9, CrtStyle.Gold, TextAnchor.MiddleLeft, true);
            for (int s = 0; s < RoomDesigns.Shapes; s++)
            {
                var t = new Rect(r.x + 6f + (s % 3) * (tile + gap), r.y + 22f + (s / 3) * (tile + gap), tile, tile);
                var shape = (PieceShape)s;
                if (DkTintKey(t, "", CrtStyle.Head, false, 9))
                {
                    CedOpenWhole(shape, null, 0);
                    return;
                }
                RdShapeIcon(new Rect(t.x + 10f, t.y + 6f, t.width - 20f, t.height - 26f), shape, CrtStyle.Head);
                Ui.Label(new Rect(t.x, t.yMax - 18f, t.width, 14f), Expansion.PieceShapeName(shape), 9, CrtStyle.Desc, TextAnchor.MiddleCenter, true);
            }
            var e = Event.current;
            if (e.type == EventType.MouseDown && !r.Contains(e.mousePosition) && !cedShapeAt.Contains(e.mousePosition))
                cedShapePop = false;  // (a click anywhere else shuts it)
        }
    }
}
