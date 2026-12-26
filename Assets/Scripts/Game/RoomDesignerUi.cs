using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Arena
{
    /// The Cell Editor's ROOMS tab (Docs/CellDesigner.md, Docs/RoomTiers.md, Docs/Mockups/room-designer.html): hand-made rooms (RoomDesigns.cs)
    /// per piece shape. Left: the shapes (how many LIVE rooms; none: bare floor) and the shape's rooms; middle: ROLL BY, the TIER tabs
    /// (RoomTiersUi.cs), the room as drawn, slots A-D, SLOTS (each slot's pool, a strip of next rolls) or SETS (whole sets of cells); right:
    /// the slot's pool or the set's cell, THIS ROOM (name, COPY CODE, weight, turns, draft / live), the tier variant's box, TEST and SAVE
    /// (RoomDesigns.txt, folded into the code in the editor).
    public partial class ArenaApp
    {
        int rdShape = (int)PieceShape.TriI, rdRoom = -1, rdSlot, rdSet, rdSeed = 1, rdPickScroll, rdRoomScroll;
        bool rdPicking;  // SLOTS: the pool shows the cell list to add from
        int rdPickFilter;  // the picker's chips (`CellFilters`, shared with the CELLS list)
        string rdPickSearch = "";
        bool rdFromRoom;   // the CELLS tab was opened from this room's slot (EDIT CELL): AS NEW / NEW put the new cell in that slot
        string rdFromCell;
        string rdNote = "", rdSaved;
        /// An undo step: the rooms, and the cells a tier variant edit changed (by name, as they were: variants live on the cells).
        sealed class RdSnap { public string Rooms; public readonly Dictionary<string, CellLayout> Cells = new Dictionary<string, CellLayout>(); }
        readonly List<RdSnap> rdUndo = new List<RdSnap>();

        static string RoomEditPath => Application.isEditor
            ? Path.GetFullPath(Path.Combine(Application.dataPath, "..", RoomDesigns.FileName))
            : Path.Combine(Application.persistentDataPath, RoomDesigns.FileName);

        void LoadRoomDesigns()
        {
            try { RoomDesigns.Load(RoomEditPath); }
            catch (Exception e) { Debug.Log("Couldn't read " + RoomEditPath + ": " + e.Message); }
            rdSaved = RoomDesigns.Text();
        }

        bool RdDirty => RoomDesigns.Text() != (rdSaved ?? (rdSaved = RoomDesigns.Text()));

        void RdPush()
        {
            rdUndo.Add(new RdSnap { Rooms = RoomDesigns.Text() });
            if (rdUndo.Count > 60)
                rdUndo.RemoveAt(0);
        }

        /// SAVE: the rooms, the shapes' shares and the cells kept out of the roll to RoomDesigns.txt (and into the code in the Unity editor).
        void RdSave()
        {
            if (game.CellEdOn && !session.IsHost)
            {
                rdNote = "Only the host saves in the Cell Editor mode: your edits are already in everyone's game.";
                return;
            }
            foreach (var d in RoomDesigns.All)
                if (d.Live && RoomDesigns.Problems(d).Count > 0)
                {
                    rdNote = "Not saved: " + d.Name + " is LIVE but " + RoomDesigns.Problems(d)[0] + ". Fix it or set it to DRAFT.";
                    return;
                }
            try
            {
                RoomDesigns.Save(RoomEditPath);
                rdSaved = RoomDesigns.Text();
                rdNote = "Saved " + RoomDesigns.All.Count + " room" + (RoomDesigns.All.Count == 1 ? "" : "s") + " to " + (FoldIntoCode(LayoutFold.RoomCode, RoomEditPath, LayoutFold.Rooms, n => { }) ?? RoomDesigns.FileName) + ".";
            }
            catch (Exception e)
            {
                rdNote = "Couldn't write the file: " + e.Message;
            }
        }

        RoomDesign RdRoom => rdRoom >= 0 && rdRoom < RoomDesigns.All.Count && (int)RoomDesigns.All[rdRoom].Shape == rdShape ? RoomDesigns.All[rdRoom] : null;

        List<int> RdRoomsOf(int shape)
        {
            var l = new List<int>();
            for (int i = 0; i < RoomDesigns.All.Count; i++)
                if ((int)RoomDesigns.All[i].Shape == shape)
                    l.Add(i);
            return l;
        }

        string RdNewName(string stem)
        {
            for (int n = 1; ; n++)
            {
                string name = stem + " " + n;
                if (!RoomDesigns.All.Exists(d => d.Name == name))
                    return name;
            }
        }

        // --- Drawing helpers -------------------------------------------------------------------------------------------

        /// A cell as placed (its turn and mirror): pits, walls and slots in a square.
        void RdDrawCell(Rect r, CellLayouts.CellPlan plan, bool slots)
        {
            Ui.Fill(r, CrtStyle.PanelShade.WithAlpha(1f));
            var t = CellLayouts.TurnedOf(plan);
            float k = r.width / CellLayouts.Cell;
            foreach (var p in t.Pits)
            {
                if (p.Length == 4)
                    Ui.Fill(new Rect(r.x + p[0] * k, r.y + p[1] * k, Mathf.Max(1f, p[2] * k), Mathf.Max(1f, p[3] * k)), Color.black);
                else
                    Ui.Dot(new Rect(r.x + (p[0] - p[2]) * k, r.y + (p[1] - p[2]) * k, p[2] * 2f * k, p[2] * 2f * k), Color.black);
            }
            foreach (var w in t.Walls)
                Ui.Fill(new Rect(r.x + w[0] * k, r.y + w[1] * k, Mathf.Max(1f, w[2] * k), Mathf.Max(1f, w[3] * k)), CrtStyle.Ink.WithAlpha(0.7f));
            foreach (var w in t.LowWalls)
                Ui.Fill(new Rect(r.x + w[0] * k, r.y + w[1] * k, Mathf.Max(1f, w[2] * k), Mathf.Max(1f, w[3] * k)), CrtStyle.Ink.WithAlpha(0.35f));
            foreach (var w in t.Shifters)  // (shifting walls: playing their motion on the big room; the base box in gold on a list icon)
                if (slots)
                    DrawShiftOnCanvas((x, y) => new Vector2(r.x + x * k, r.y + y * k), w, false, 0.8f);
                else
                    Ui.Fill(new Rect(r.x + w[0] * k, r.y + w[1] * k, Mathf.Max(1f, w[2] * k), Mathf.Max(1f, w[3] * k)), CrtStyle.Gold.WithAlpha(0.7f));
            if (!slots)
                return;
            float d = Mathf.Max(3f, 18f * k);
            foreach (var s in t.SetTraps)
                Ui.Fill(new Rect(r.x + s[1] * k - d / 2f, r.y + s[2] * k - d / 2f, d, d), CrtStyle.TrapRed.WithAlpha(0.8f));
            float cw = Mathf.Max(5f, 40f * k), ch = Mathf.Max(4f, 28f * k);  // (chests and enemy spots: what a tier variant changes)
            foreach (var c in t.Chests)
            {
                var b = new Rect(r.x + c[1] * k - cw / 2f, r.y + c[2] * k - ch / 2f, cw, ch);
                Ui.Fill(b, CedChestInk(c[0]).WithAlpha(0.35f));
                CrtKit.Frame(b, 1f, CedChestInk(c[0]));
            }
            float sd = Mathf.Max(5f, 30f * k);
            foreach (var s in t.Spawns)
            {
                var b = new Rect(r.x + s.X * k - sd / 2f, r.y + s.Y * k - sd / 2f, sd, sd);
                Ui.Dot(b, CedSpawnColor(s).WithAlpha(0.35f));
                Ui.Dot(b, CedSpawnColor(s), true);
                if (sd >= 12f && s.Count > 1)
                    Ui.Label(b, s.Count.ToString(), 8, Color.white, TextAnchor.MiddleCenter, true);
            }
        }

        static void RdShapeIcon(Rect r, PieceShape shape, Color c)
        {
            var cells = Expansion.PieceShapeBase(shape);
            var size = Expansion.PieceShapeSize(cells);
            float u = Mathf.Floor(Mathf.Min(r.width / Mathf.Max(2, size[0]), r.height / Mathf.Max(2, size[1])));
            float ox = r.x + (r.width - u * size[0]) / 2f, oy = r.y + (r.height - u * size[1]) / 2f;
            foreach (var cl in cells)
            {
                var q = new Rect(ox + cl[0] * u + 1f, oy + cl[1] * u + 1f, u - 2f, u - 2f);
                Ui.Fill(q, c.WithAlpha(0.25f));
                CrtKit.Frame(q, 1f, c.WithAlpha(0.9f));
            }
        }

        /// The room as drawn, in `area`: each slot's cell (plans keyed by the shape's base cells), the outer wall, open seams; returns the slot under a click (-1).
        int RdDrawRoom(Rect area, PieceShape shape, Dictionary<long, CellLayouts.CellPlan> plans, int selected, float maxCell, bool labels)
        {
            var cells = Expansion.PieceShapeBase(shape);
            var size = Expansion.PieceShapeSize(cells);
            float cs = Mathf.Floor(Mathf.Min(Mathf.Min(area.width / size[0], area.height / size[1]), maxCell));
            var o = new Vector2(area.x + (area.width - cs * size[0]) / 2f, area.y + (area.height - cs * size[1]) / 2f);
            var occupied = new HashSet<long>();
            foreach (var c in cells)
                occupied.Add(CellLayouts.CellKey(c[0], c[1]));
            int clicked = -1;
            var e = Event.current;
            for (int i = 0; i < cells.Length; i++)
            {
                var r = new Rect(o.x + cells[i][0] * cs, o.y + cells[i][1] * cs, cs, cs);
                CellLayouts.CellPlan plan;
                if (plans != null && plans.TryGetValue(CellLayouts.CellKey(cells[i][0], cells[i][1]), out plan) && plan.Layout >= 0)
                    RdDrawCell(r, plan, labels);
                else
                {
                    Ui.Fill(r, CrtStyle.PanelShade.WithAlpha(1f));
                    if (labels)
                        Ui.Label(r, "EMPTY", 10, CrtStyle.Danger.WithAlpha(0.8f), TextAnchor.MiddleCenter, true);
                }
                CrtKit.Frame(r, 1f, CrtStyle.Head.WithAlpha(0.18f));
                if (!labels)
                    continue;
                bool sel = i == selected;
                var tag = new Rect(r.x + 5f, r.y + 5f, 18f, 16f);
                DkTag(tag, RoomDesigns.SlotName(i), sel ? CrtStyle.Gold : CrtStyle.Head, 11, sel);
                if (plans != null && plans.TryGetValue(CellLayouts.CellKey(cells[i][0], cells[i][1]), out plan) && plan.Layout >= 0)
                    Ui.Label(new Rect(tag.xMax + 4f, r.y + 4f, r.width - 30f, 16f), CellLayouts.All[plan.Layout].Name + (plan.Rot > 0 ? " " + plan.Rot * 90 + "°" : ""), 9, CrtStyle.Desc, TextAnchor.MiddleLeft, true);
                if (sel)
                    CrtKit.Frame(new Rect(r.x + 2f, r.y + 2f, r.width - 4f, r.height - 4f), 2f, CrtStyle.Gold);
                else if (r.Contains(e.mousePosition))
                    Ui.Fill(r, CrtStyle.Gold.WithAlpha(0.06f));
                if (e.type == EventType.MouseDown && e.button == 0 && r.Contains(e.mousePosition))
                {
                    clicked = i;
                    e.Use();
                }
            }
            int[][] dirs = { new[] { 0, -1 }, new[] { 1, 0 }, new[] { 0, 1 }, new[] { -1, 0 } };
            foreach (var c in cells)
                for (int d = 0; d < 4; d++)
                {
                    if (occupied.Contains(CellLayouts.CellKey(c[0] + dirs[d][0], c[1] + dirs[d][1])))
                        continue;
                    float x = o.x + c[0] * cs, y = o.y + c[1] * cs;
                    Rect line = d == 0 ? new Rect(x, y - 1f, cs, 2f) : d == 2 ? new Rect(x, y + cs - 1f, cs, 2f) : d == 3 ? new Rect(x - 1f, y, 2f, cs) : new Rect(x + cs - 1f, y, 2f, cs);
                    Ui.Fill(line, CrtStyle.Ink);
                }
            return clicked;
        }

        static RoomDesigns.Fit RdPlain(PieceShape shape)
        {
            var b = Expansion.PieceShapeBase(shape);
            return new RoomDesigns.Fit { Shape = shape, Cells = b };
        }

        /// The room as drawn with one roll (seed), or a SETS room's chosen set.
        static Dictionary<long, CellLayouts.CellPlan> RdPlans(RoomDesign d, int seed, int set)
        {
            var fit = RdPlain(d.Shape);
            var plans = new Dictionary<long, CellLayouts.CellPlan>();
            if (d.Sets)
            {
                if (set < 0 || set >= d.SetList.Count)
                    return plans;
                var s = d.SetList[set];
                for (int i = 0; i < fit.Cells.Length && i < s.Cells.Count; i++)
                    plans[CellLayouts.CellKey(fit.Cells[i][0], fit.Cells[i][1])] = new CellLayouts.CellPlan { Layout = CellLayouts.IndexOf(s.Cells[i].Cell), Rot = Math.Max(0, s.Cells[i].Rot) };
                return plans;
            }
            var rng = new DetRandom(seed * 7919 + 17);
            var picks = RoomDesigns.PickCells(d, rng);
            for (int i = 0; i < fit.Cells.Length && i < picks.Count; i++)
            {
                int r = picks[i].Rot == RoomPick.Any ? rng.Int(4) : picks[i].Rot;
                plans[CellLayouts.CellKey(fit.Cells[i][0], fit.Cells[i][1])] = new CellLayouts.CellPlan { Layout = CellLayouts.IndexOf(picks[i].Cell), Rot = r };
            }
            return plans;
        }

        static readonly string[] RdTurnNames = { "ANY", "0°", "90°", "180°", "270°" };

        /// A row of turn chips (ANY, 0-270, or no ANY); returns the new turn.
        int RdTurnRow(Rect row, int rot, bool any)
        {
            int first = any ? 0 : 1;
            var cells = DkStack.Cells(row, 5 - first, 2f);
            for (int i = first; i < 5; i++)
            {
                int v = i == 0 ? RoomPick.Any : i - 1;
                if (DkToolKey(cells[i - first], RdTurnNames[i], rot == v, 8, false, CrtStyle.Gold))
                    rot = v;
            }
            return rot;
        }

        /// A weight stepper (< n >) in `r`; returns the new weight (0-9).
        int RdWeight(Rect r, int w)
        {
            var c = DkStack.Cells(r, 3, 2f);
            if (DkTinyKey(c[0], "<", false, 11, CrtStyle.Head)) w = Mathf.Max(0, w - 1);
            Ui.Label(c[1], w.ToString(), 11, CrtStyle.Gold, TextAnchor.MiddleCenter, true);
            if (DkTinyKey(c[2], ">", false, 11, CrtStyle.Head)) w = Mathf.Min(9, w + 1);
            return w;
        }

        // --- The tab ---------------------------------------------------------------------------------------------------

        void DrawCedRooms(Rect body)
        {
            const float leftW = 196f, midW = 440f;
            var left = new Rect(body.x, body.y, leftW, body.height);
            var mid = new Rect(left.xMax + 12f, body.y, midW, body.height);
            var right = new Rect(mid.xMax + 12f, body.y, body.xMax - mid.xMax - 12f, body.height);
            if (rdSaved == null)
                rdSaved = RoomDesigns.Text();
            var room = RdRoom;
            if (room == null)
            {
                var mine = RdRoomsOf(rdShape);
                rdRoom = mine.Count > 0 ? mine[0] : -1;
                room = RdRoom;
            }
            if (room != null)
            {
                room.Fit();
                rdSlot = Mathf.Clamp(rdSlot, 0, room.SlotCount - 1);
                rdSet = Mathf.Clamp(rdSet, 0, room.SetList.Count - 1);
            }
            DrawRdLeft(left);
            room = RdRoom;
            DrawRdMiddle(mid, room);
            DrawRdRight(right, room);
        }

        void DrawRdLeft(Rect col)
        {
            CedSection(new Rect(col.x, col.y, col.width, 14f), "SHAPES", "rooms · yours");
            float y = col.y + 16f;
            for (int s = 0; s < RoomDesigns.Shapes; s++)
            {
                var row = new Rect(col.x, y, col.width, 24f);
                y += 26f;
                var shape = (PieceShape)s;
                var rooms = RdRoomsOf(s);
                int live = rooms.FindAll(i => RoomDesigns.Usable(RoomDesigns.All[i])).Count;
                bool on = s == rdShape;
                if (DkTintKey(row, "", on ? CrtStyle.Gold : (Color?)null, on, 10) && !on)
                {
                    rdShape = s;
                    rdRoom = -1;
                    rdSlot = 0;
                    rdSet = 0;
                    rdPicking = false;
                    rdRoomScroll = 0;
                }
                RdShapeIcon(new Rect(row.x + 3f, row.y + 2f, 20f, 20f), shape, on ? CrtStyle.Gold : CrtStyle.Head);
                Ui.Label(new Rect(row.x + 28f, row.y, 90f, 16f), Expansion.PieceShapeName(shape), 10, on ? Color.white : CrtStyle.Desc, TextAnchor.MiddleLeft, true);
                DkBar(new Rect(row.x + 28f, row.y + 17f, 84f, 3f), live > 0 ? 1f : 0f, CrtStyle.Gold);
                string tag = rooms.Count == 0 ? "BARE" : live == 0 ? rooms.Count + " DRAFT" : live + " LIVE";
                Color tc = rooms.Count == 0 ? CrtStyle.Muted : live == 0 ? CrtStyle.Danger : CrtStyle.Gold;
                DkTag(DkTagAt(row.xMax - 4f, row.center.y, tag, 8, 14f), tag, tc, 8);
            }

            // this shape's rooms
            y += 4f;
            var ids = RdRoomsOf(rdShape);
            CedSection(new Rect(col.x, y, col.width, 14f), Expansion.PieceShapeName((PieceShape)rdShape).ToUpperInvariant() + " ROOMS", ids.Count + " made");
            y += 16f;
            var keyTop = DkStack.Cells(new Rect(col.x, col.yMax - 52f, col.width, 24f), 2, 4f);  // (NEW / DRAW NEW over DUPLICATE / DELETE)
            var keyLow = DkStack.Cells(new Rect(col.x, col.yMax - 24f, col.width, 24f), 2, 4f);
            var keys = new[] { keyTop[0], keyTop[1], keyLow[0], keyLow[1] };
            var list = new Rect(col.x, y, col.width, keys[0].y - y - 4f);
            const float rowH = 30f;
            int fit = Mathf.Max(1, (int)((list.height + 2f) / (rowH + 2f)));
            if (list.Contains(Event.current.mousePosition) && Event.current.type == EventType.ScrollWheel)
            {
                rdRoomScroll += Event.current.delta.y > 0f ? 1 : -1;
                Event.current.Use();
            }
            rdRoomScroll = Mathf.Clamp(rdRoomScroll, 0, Mathf.Max(0, ids.Count - fit));
            if (ids.Count == 0)
                Ui.Label(new Rect(list.x + 4f, list.y + 2f, list.width - 8f, 44f), "None yet: rooms of this shape are bare floor. NEW starts one.", 10, CrtStyle.Muted, TextAnchor.UpperLeft, false, true);
            for (int n = rdRoomScroll; n < ids.Count && n < rdRoomScroll + fit; n++)
            {
                int i = ids[n];
                var d = RoomDesigns.All[i];
                var row = new Rect(list.x, list.y + (n - rdRoomScroll) * (rowH + 2f), list.width, rowH);
                bool on = i == rdRoom;
                bool bad = RoomDesigns.Problems(d).Count > 0;
                if (DkTintKey(row, "", on ? CrtStyle.Gold : (Color?)null, on, 10) && !on)
                {
                    rdRoom = i;
                    rdSlot = 0;
                    rdSet = 0;
                    rdPicking = false;
                    GUIUtility.keyboardControl = 0;
                }
                RdDrawRoom(new Rect(row.x + 3f, row.y + 3f, 24f, 24f), d.Shape, RdPlans(d, rdSeed, 0), -1, 12f, false);
                Ui.Label(new Rect(row.x + 32f, row.y + 1f, row.width - 80f, 16f), d.Name, 10, on ? Color.white : CrtStyle.Desc, TextAnchor.MiddleLeft, true);
                Ui.Label(new Rect(row.x + 32f, row.y + 15f, row.width - 80f, 13f), "weight " + d.Weight + " · " + (d.Sets ? d.SetList.Count + " sets" : "slots") + (d.Turns ? " · turns" : ""), 8, CrtStyle.Muted, TextAnchor.MiddleLeft);
                string tag = bad ? "!" : d.Live ? "LIVE" : "DRAFT";
                DkTag(DkTagAt(row.xMax - 4f, row.center.y, tag, 8, 14f), tag, bad ? CrtStyle.Danger : d.Live ? CrtStyle.Gold : CrtStyle.Muted, 8);
            }
            if (ids.Count > fit)
                Ui.Label(new Rect(list.x, list.yMax - 10f, list.width, 10f), "scroll: " + ids.Count + " rooms", 8, CrtStyle.Muted, TextAnchor.MiddleRight);

            if (DkTintKey(keys[0], "NEW", CrtStyle.Head, false, 10))
            {
                RdPush();
                RoomDesigns.All.Add(RoomDesign.New(RdNewName(Expansion.PieceShapeName((PieceShape)rdShape)), (PieceShape)rdShape));
                rdRoom = RoomDesigns.All.Count - 1;
                rdSlot = 0;
                rdSet = 0;
                rdPicking = true;
                rdNote = "A new DRAFT room: pick a cell for every slot, then set it LIVE.";
            }
            if (DkTintKey(keys[1], "DRAW NEW", CrtStyle.Head, false, 10))
                CedOpenWhole((PieceShape)rdShape, null, 0);  // (a blank canvas of this shape, saved as a new room's set: RoomWholeUi.cs)
            var cur = RdRoom;
            bool was = GUI.enabled;
            GUI.enabled = was && cur != null;
            if (DkTintKey(keys[2], "DUPLICATE", CrtStyle.Head, false, 10) && cur != null)
            {
                RdPush();
                var c = cur.Clone();
                c.Name = RdNewName(cur.Name);
                c.Live = false;
                RoomDesigns.All.Add(c);
                rdRoom = RoomDesigns.All.Count - 1;
                rdNote = "Copied into " + c.Name + " (a DRAFT).";
            }
            if (DkDangerKey(keys[3], "DELETE", false, 10) && cur != null)
            {
                RdPush();
                RdApplyCells(RoomDesigns.EditVariant(cur, 0, -1), false);  // (its tier variants go from its cells too; UNDO puts them back)
                RoomDesigns.All.RemoveAt(rdRoom);
                rdNote = cur.Name + " deleted (UNDO brings it back; SAVE keeps it gone).";
                rdRoom = -1;
            }
            GUI.enabled = was;
        }

        void DrawRdMiddle(Rect col, RoomDesign room)
        {
            var bar = new Rect(col.x, col.y, col.width, 24f);
            if (room == null)
            {
                DkSub(new Rect(col.x, col.y + 30f, col.width, 140f));
                Ui.Label(new Rect(col.x + 16f, col.y + 46f, col.width - 32f, 110f),
                    "Every room on the grid is one of your rooms: placed pieces, mystery and surprise rooms. A shape with none is bare floor.\n\nNEW makes a room for this shape: pick a cell for every slot (SLOTS: a pool per slot, SETS: whole sets of cells) and set it LIVE. Its TIER tabs (I-III) hold its mystery-room variants.",
                    11, CrtStyle.Desc, TextAnchor.UpperLeft, false, true);
                if (DkTintKey(new Rect(col.x + 16f, col.y + 178f, 200f, 26f), "DRAW NEW ROOM", CrtStyle.Gold, false, 11))
                    CedOpenWhole((PieceShape)rdShape, null, 0);  // (a blank shape drawn as one: RoomWholeUi.cs)
                return;
            }
            Ui.Label(new Rect(bar.x, bar.y, 52f, 24f), "ROLL BY", 9, CrtStyle.Desc, TextAnchor.MiddleLeft, true);
            var mode = DkStack.Cells(new Rect(bar.x + 54f, bar.y, 130f, 24f), 2, 2f);
            if (DkToolKey(mode[0], "SLOTS", !room.Sets, 10, false, CrtStyle.Gold) && room.Sets) { RdPush(); room.Sets = false; rdPicking = false; }
            if (DkToolKey(mode[1], "SETS", room.Sets, 10, false, CrtStyle.Gold) && !room.Sets) { RdPush(); room.Sets = true; rdPicking = false; }
            if (!room.Sets && DkTintKey(new Rect(mode[1].xMax + 8f, bar.y, 70f, 24f), "ROLL", CrtStyle.Gold, false, 11))
                rdSeed++;
            var problems = RoomDesigns.Problems(room);
            Ui.Label(new Rect(bar.x, bar.y, bar.width, 24f), problems.Count == 0 ? "NO PROBLEMS" : "! " + problems[0].ToUpperInvariant(), 9,
                problems.Count == 0 ? CrtStyle.Gold : CrtStyle.Danger, TextAnchor.MiddleRight, true);

            DrawRdTierRow(new Rect(col.x, bar.yMax + 4f, col.width, 22f), room);  // (BASE / I / II / III and the tier's variants: RoomTiersUi.cs)
            float roomH = room.Sets ? 210f : 274f;
            var canvas = new Rect(col.x, bar.yMax + 32f, col.width, roomH);
            Ui.Fill(canvas, CrtStyle.Bg.WithAlpha(0.6f));
            CrtKit.Frame(canvas, 1f, rdTier == 0 ? CrtStyle.Ink.WithAlpha(0.2f) : RdTierInk(rdTier).WithAlpha(0.6f));
            if (rdTier == 0)
            {
                if (DkTintKey(new Rect(canvas.xMax - 118f, canvas.y + 6f, 112f, 22f), "EDIT AS ONE", CrtStyle.Gold, false, 10))
                    CedOpenWhole(room.Shape, room, rdSet);  // (this set, or each slot's first cell, put together to draw on as one: RoomWholeUi.cs)
            }
            else
                DrawRdVariantKeys(canvas, room);  // (EDIT / + NEW / DUPLICATE: RoomTiersUi.cs)
            int hit = RdDrawRoom(new Rect(canvas.x + 8f, canvas.y + 32f, canvas.width - 16f, canvas.height - 40f), room.Shape, RdTiered(room, RdPlans(room, rdSeed, rdSet)), rdSlot, 260f, true);
            if (hit >= 0)
                rdSlot = hit;

            float y = canvas.yMax + 8f;
            if (!room.Sets)
            {
                CedSection(new Rect(col.x, y, col.width, 14f), "NEXT ROLLS", rdTier == 0 ? "what this room can come out as (as drawn)" : "at tier " + RdTierName(rdTier) + ": a variant by weight");
                y += 16f;
                var strip = DkStack.Cells(new Rect(col.x, y, col.width, 70f), 6, 6f);
                for (int i = 0; i < strip.Length; i++)
                {
                    Ui.Fill(strip[i], CrtStyle.Bg.WithAlpha(0.6f));
                    var plans = RdRollTier(room, RdPlans(room, rdSeed + 1 + i, 0), rdSeed + 1 + i, out int v);
                    RdDrawRoom(new Rect(strip[i].x + 3f, strip[i].y + 3f, strip[i].width - 6f, strip[i].height - 6f), room.Shape, plans, -1, 40f, false);
                    CrtKit.Frame(strip[i], 1f, v > 0 && v == rdVariant ? RdTierInk(rdTier).WithAlpha(0.8f) : CrtStyle.Ink.WithAlpha(0.25f));
                    if (rdTier > 0)
                        Ui.Label(new Rect(strip[i].x + 3f, strip[i].y + 1f, strip[i].width - 6f, 12f), v > 0 ? "V" + v : "BASE", 8, RdTierInk(rdTier), TextAnchor.UpperLeft, true);
                }
                y += 76f;
            }
            else
            {
                CedSection(new Rect(col.x, y, col.width, 14f), "SETS", "one whole set rolls, by weight");
                y += 16f;
                float rowH = 40f;
                var addKey = new Rect(col.x, col.yMax - 24f, col.width, 24f);
                int fitRows = Mathf.Max(1, (int)((addKey.y - y - 4f) / (rowH + 3f)));
                int total = 0;
                foreach (var s in room.SetList) total += s.Weight;
                int first = Mathf.Clamp(rdSet - fitRows + 1, 0, Mathf.Max(0, room.SetList.Count - fitRows));
                for (int si = first; si < room.SetList.Count && si < first + fitRows; si++)
                {
                    var s = room.SetList[si];
                    var row = new Rect(col.x, y, col.width, rowH);
                    y += rowH + 3f;
                    bool on = si == rdSet;
                    if (DkTintKey(row, "", on ? CrtStyle.Gold : (Color?)null, on, 10) && !on)
                        rdSet = si;
                    Ui.Label(new Rect(row.x + 6f, row.y, 44f, rowH), "SET " + (si + 1), 10, on ? CrtStyle.Gold : CrtStyle.Desc, TextAnchor.MiddleLeft, true);
                    for (int c = 0; c < s.Cells.Count; c++)
                    {
                        var tr = new Rect(row.x + 52f + c * 36f, row.y + 4f, 32f, 32f);
                        int li = CellLayouts.IndexOf(s.Cells[c].Cell);
                        if (li >= 0)
                            RdDrawCell(tr, new CellLayouts.CellPlan { Layout = li, Rot = Math.Max(0, s.Cells[c].Rot) }, false);
                        else
                        {
                            Ui.Fill(tr, CrtStyle.Danger.WithAlpha(0.12f));
                            Ui.Label(tr, "?", 12, CrtStyle.Danger, TextAnchor.MiddleCenter, true);
                        }
                        CrtKit.Frame(tr, on && c == rdSlot ? 2f : 1f, on && c == rdSlot ? CrtStyle.Gold : CrtStyle.Ink.WithAlpha(0.3f));
                        if (Event.current.type == EventType.MouseDown && Event.current.button == 0 && tr.Contains(Event.current.mousePosition))
                        {
                            rdSet = si;
                            rdSlot = c;
                            Event.current.Use();
                        }
                    }
                    var wr = new Rect(row.xMax - 118f, row.y + 9f, 66f, 22f);
                    int nw = RdWeight(wr, s.Weight);
                    if (nw != s.Weight) { RdPush(); s.Weight = nw; }
                    Ui.Label(new Rect(row.xMax - 52f, row.y, 30f, rowH), total > 0 ? Mathf.RoundToInt(100f * s.Weight / total) + "%" : "-", 10, CrtStyle.Gold, TextAnchor.MiddleRight, true);
                    if (room.SetList.Count > 1 && DkDangerKey(new Rect(row.xMax - 20f, row.y + 10f, 16f, 20f), "x", false, 9))
                    {
                        RdPush();
                        room.SetList.RemoveAt(si);
                        rdSet = Mathf.Clamp(rdSet, 0, room.SetList.Count - 1);
                        break;
                    }
                }
                if (room.SetList.Count > fitRows)
                    Ui.Label(new Rect(col.x, addKey.y - 12f, col.width, 10f), room.SetList.Count + " sets: pick one to scroll", 8, CrtStyle.Muted, TextAnchor.MiddleRight);
                var ak = DkStack.Cells(addKey, 2, 4f);
                if (DkTintKey(ak[0], "+ NEW SET", CrtStyle.Head, false, 10))
                {
                    RdPush();
                    var ns = new RoomSet();
                    for (int i = 0; i < room.SlotCount; i++) ns.Cells.Add(new RoomPick("", 1, 0));
                    room.SetList.Add(ns);
                    rdSet = room.SetList.Count - 1;
                    rdSlot = 0;
                }
                if (DkTintKey(ak[1], "COPY SET", CrtStyle.Head, false, 10))
                {
                    RdPush();
                    var src = room.SetList[rdSet];
                    room.SetList.Insert(rdSet + 1, new RoomSet { Weight = src.Weight, Cells = new List<RoomPick>(src.Cells) });
                    rdSet++;
                }
            }
        }

        void DrawRdRight(Rect col, RoomDesign room)
        {
            var act1 = new Rect(col.x, col.yMax - 58f, col.width, 58f);  // (the action bar, CellEditorShell.cs)
            float y = col.y;
            if (room != null)
            {
                string slot = RoomDesigns.SlotName(rdSlot);
                if (room.Sets)
                {
                    var s = room.SetList[rdSet];
                    CedSection(new Rect(col.x, y, col.width, 14f), "SET " + (rdSet + 1) + " · SLOT " + slot, "click a cell");
                    y += 16f;
                    var cur = s.Cells[rdSlot];
                    int pick = DrawRdPicker(new Rect(col.x, y, col.width, 168f), new HashSet<string> { cur.Cell });
                    if (pick >= 0) { RdPush(); s.Cells[rdSlot] = new RoomPick(CellLayouts.All[pick].Name, 1, Math.Max(0, cur.Rot)); }
                    y += 172f;
                    Ui.Label(new Rect(col.x, y, 40f, 18f), "TURN", 9, CrtStyle.Desc, TextAnchor.MiddleLeft, true);
                    var edit = new Rect(col.xMax - 70f, y, 70f, 18f);
                    bool en0 = GUI.enabled;
                    GUI.enabled = en0 && CellLayouts.IndexOf(cur.Cell) >= 0;
                    if (DkKey(edit, "EDIT CELL", false, 9) && CellLayouts.IndexOf(cur.Cell) >= 0)
                        RdEditCell(cur.Cell);
                    GUI.enabled = en0;
                    int nr = RdTurnRow(new Rect(col.x + 42f, y, col.width - 42f - 74f, 18f), Math.Max(0, cur.Rot), false);
                    if (nr != cur.Rot) { RdPush(); s.Cells[rdSlot] = new RoomPick(cur.Cell, 1, nr); }
                    y += 24f;
                }
                else
                {
                    var pool = room.Slots[rdSlot];
                    CedSection(new Rect(col.x, y, col.width, 14f), "SLOT " + slot + " · POOL", rdPicking ? "click: in / out of the pool" : "one rolls each time");
                    y += 16f;
                    var area = new Rect(col.x, y, col.width, 168f);
                    if (rdPicking)
                    {
                        var inPool = new HashSet<string>();
                        foreach (var p in pool) inPool.Add(p.Cell);
                        int pick = DrawRdPicker(area, inPool);
                        if (pick >= 0)
                        {
                            RdPush();  // (a pile cell in or out of this slot's pool)
                            string name = CellLayouts.All[pick].Name;
                            int at = pool.FindIndex(p => p.Cell == name);
                            if (at >= 0) pool.RemoveAt(at);
                            else pool.Add(new RoomPick(name, 1, RoomPick.Any));
                        }
                    }
                    else
                        DrawRdPool(area, pool);
                    y += 172f;
                    var pk = DkStack.Cells(new Rect(col.x, y, col.width, 22f), 2, 4f);
                    if (DkTintKey(pk[0], rdPicking ? "DONE" : "+ PICK CELLS", CrtStyle.Head, rdPicking, 10))
                        rdPicking = !rdPicking;
                    bool was = GUI.enabled;
                    GUI.enabled = was && pool.Count > 0;
                    if (DkKey(pk[1], "EDIT CELL", false, 10) && pool.Count > 0)
                        RdEditCell(pool[Mathf.Clamp(rdPickScroll, 0, pool.Count - 1)].Cell);
                    GUI.enabled = was;
                    y += 26f;
                }

                // THIS ROOM
                bool one = room.Shape == PieceShape.Mono;  // (a one-cell room can be a node room: Docs/NodeRooms.md; or a buff room, and a two-cell one a mini-boss room: Docs/BuffRooms.md)
                bool buff = room.Node && room.NodeFor >= RoomDesign.AnyBuff && one;
                var box = new Rect(col.x, y, col.width, buff ? 148f : one || room.Shape == PieceShape.Domino ? 123f : 102f);
                DkSub(box);
                var inner = new Rect(box.x + 6f, box.y + 4f, box.width - 12f, box.height - 8f);
                CedSection(new Rect(inner.x, inner.y, inner.width, 12f), "THIS ROOM", room.Live ? "rolls" : "never rolls");
                float ry = inner.y + 15f;
                Ui.Label(new Rect(inner.x, ry, 50f, 18f), "NAME", 9, CrtStyle.Desc, TextAnchor.MiddleLeft, true);
                string nn = DkField(new Rect(inner.x + 52f, ry, inner.width - 52f - 84f, 18f), room.Name, 28, 10);
                if (nn != room.Name && nn.Trim().Length > 0 && !RoomDesigns.All.Exists(d => d != room && d.Name == nn))
                {
                    string was = room.Name;
                    RdPush();
                    room.Name = nn;
                    RdRenamed(room, was);  // (its tier variants on the cells follow it)
                }
                if (DkTintKey(new Rect(inner.xMax - 80f, ry, 80f, 18f), "COPY CODE", CrtStyle.Head, false, 9))
                    RdCopyCode(room);
                ry += 21f;
                Ui.Label(new Rect(inner.x, ry, 50f, 18f), "WEIGHT", 9, CrtStyle.Desc, TextAnchor.MiddleLeft, true);
                int w = RdWeight(new Rect(inner.x + 52f, ry, 66f, 18f), room.Weight);
                if (w != room.Weight) { RdPush(); room.Weight = w; }
                int shapeTotal = 0;
                foreach (int i in RdRoomsOf(rdShape)) if (RoomDesigns.Usable(RoomDesigns.All[i])) shapeTotal += RoomDesigns.All[i].Weight;
                if (room.Live && shapeTotal > 0)
                    Ui.Label(new Rect(inner.x + 122f, ry, inner.width - 122f, 18f), Mathf.RoundToInt(100f * room.Weight / shapeTotal) + "% of yours", 8, CrtStyle.Muted, TextAnchor.MiddleLeft);
                ry += 21f;
                int turns = CedPairRow(new Rect(inner.x, ry, inner.width, 18f), "TURNS", "AS DRAWN", "TURN+MIRROR", room.Turns ? 1 : 0, CrtStyle.Gold);
                if ((turns == 1) != room.Turns) { RdPush(); room.Turns = turns == 1; }
                ry += 21f;
                int live = CedPairRow(new Rect(inner.x, ry, inner.width, 18f), "STATUS", "DRAFT", "LIVE", room.Live ? 1 : 0, CrtStyle.Gold);
                if ((live == 1) != room.Live)
                {
                    RdPush();
                    room.Live = live == 1;
                    if (room.Live && RoomDesigns.Problems(room).Count > 0)
                        rdNote = "LIVE, but it won't roll until " + RoomDesigns.Problems(room)[0] + " is fixed.";
                }
                if (one)
                {
                    ry += 21f;
                    int was = !room.Node ? 0 : buff ? 4 : room.NodeFor == (byte)(NodeKind.Relic + 1) ? 2 : room.NodeFor == (byte)(NodeKind.Shrine + 1) ? 3 : 1;
                    int job = CedChoiceRow(new Rect(inner.x, ry, inner.width, 18f), "JOB", RdJobs, was, CrtStyle.Good);
                    if (job != was)
                    {
                        RdPush();
                        room.Node = job > 0;
                        room.NodeFor = (byte)(job == 4 ? RoomDesign.AnyBuff : job == 2 ? (int)NodeKind.Relic + 1 : job == 3 ? (int)NodeKind.Shrine + 1 : 0);
                        if (room.Node)
                            rdNote = (job == 1 ? "A node room: only relic and shrine rooms roll it" : job == 2 ? "Only relic rooms roll it" : job == 3 ? "Only shrine rooms roll it" : "Only buff rooms roll it: every one, or pick one below")
                                + ". Set its cell's NODE spot in the Cell Editor" + (job == 4 ? ": the machine stands there." : ".");
                    }
                    if (buff)
                        DrawRdBuffJobs(new Rect(inner.x + 52f, ry + 21f, inner.width - 52f, 22f), room);
                }
                else if (room.Shape == PieceShape.Domino)
                {
                    ry += 21f;
                    int was = room.ForMiniBoss ? 1 : 0;
                    int job = CedPairRow(new Rect(inner.x, ry, inner.width, 18f), "JOB", "PIECE", "MINI-BOSS", was, CrtStyle.Good);
                    if (job != was)
                    {
                        RdPush();
                        room.Node = job > 0;
                        room.NodeFor = job > 0 ? RoomDesign.JobOf(PieceCard.MiniBossRoom) : (byte)0;
                        rdNote = job > 0 ? "Only mini-boss rooms roll it. Keep the middle clear: the mini-boss wakes there." : "";
                    }
                }
                y = DrawRdVariantBox(col, box.yMax + 6f, room);
            }

            if (rdNote.Length > 0)
                Ui.Label(new Rect(col.x, y, col.width, act1.y - y - 4f), rdNote, 9, CrtStyle.Head, TextAnchor.UpperLeft, false, true);

            DrawCedActionBar(act1, rdUndo.Count > 0, RdUndoStep, false, null, "TEST", room != null, () => RdTest(room), "SAVE", RdDirty || rdCellsTouched, RdSaveAll, new List<CedItem>
            {
                Item("REVERT", () =>
                {
                    RdPush();
                    RoomDesigns.Parse(rdSaved);
                    rdNote = "Back to the last save.";
                }, "to the last save"),
                FolderItem(),
            });
        }

        static readonly string[] RdJobs = { "PIECE", "NODE", "RELIC", "SHRINE", "BUFF" };

        /// Which buff room a BUFF design is for: ANY, or one of them by its picture.
        void DrawRdBuffJobs(Rect row, RoomDesign room)
        {
            int n = 1;
            foreach (var d in RoomCards.All)
                n += d.Buff != BuffRoomId.None ? 1 : 0;
            var cells = DkStack.Cells(row, n, 3f);
            int at = 0, pick = -1;
            string name = room.JobCard == PieceCard.None ? "Any" : RoomCards.Of(room.JobCard).Name;  // (the one under the mouse, else the picked one)
            if (DkToolKey(cells[at++], "ANY", room.NodeFor == RoomDesign.AnyBuff, 8, false, CrtStyle.Good))
                pick = RoomDesign.AnyBuff;
            foreach (var d in RoomCards.All)
            {
                if (d.Buff == BuffRoomId.None)
                    continue;
                var c = cells[at++];
                byte job = RoomDesign.JobOf(d.Card);
                if (DkToolKey(c, "", room.NodeFor == job, 8, false, d.Ink.ToColor()))
                    pick = job;
                Ui.Icon(new Rect(c.center.x - 8f, c.center.y - 8f, 16f, 16f), PixelArt.Get(PixelArt.RoomKey(d.Card)), room.NodeFor == job || c.Contains(Event.current.mousePosition) ? 1f : 0.6f);
                if (c.Contains(Event.current.mousePosition))
                    name = d.Name;
            }
            Ui.Label(new Rect(row.x - 52f, row.y, 50f, row.height), name.ToUpperInvariant(), 8, CrtStyle.Good, TextAnchor.MiddleLeft, true, true);
            if (pick < 0 || pick == room.NodeFor)
                return;
            RdPush();
            room.NodeFor = (byte)pick;
            rdNote = room.JobCard == PieceCard.None ? "Every buff room can roll it." : "Only a " + RoomCards.Of(room.JobCard).Name + " rolls it.";
        }

        /// The pool of a slot: each cell's thumbnail, name, weight, chance and turn; x removes it.
        void DrawRdPool(Rect area, List<RoomPick> pool)
        {
            if (pool.Count == 0)
            {
                Ui.Label(new Rect(area.x + 4f, area.y + 4f, area.width - 8f, 40f), "No cell yet: + PICK CELLS from the pile.", 10, CrtStyle.Danger, TextAnchor.UpperLeft, false, true);
                return;
            }
            int total = 0;
            foreach (var p in pool) total += p.Weight;
            const float rowH = 40f;
            int fit = (int)(area.height / (rowH + 2f));
            if (area.Contains(Event.current.mousePosition) && Event.current.type == EventType.ScrollWheel)
            {
                rdPickScroll += Event.current.delta.y > 0f ? 1 : -1;
                Event.current.Use();
            }
            rdPickScroll = Mathf.Clamp(rdPickScroll, 0, Mathf.Max(0, pool.Count - fit));
            for (int n = rdPickScroll; n < pool.Count && n < rdPickScroll + fit; n++)
            {
                var p = pool[n];
                var row = new Rect(area.x, area.y + (n - rdPickScroll) * (rowH + 2f), area.width, rowH);
                Ui.Fill(row, CrtStyle.PanelShade.WithAlpha(0.8f));
                CrtKit.Frame(row, 1f, CrtStyle.Ink.WithAlpha(0.2f));
                int li = CellLayouts.IndexOf(p.Cell);
                var th = new Rect(row.x + 3f, row.y + 3f, 34f, 34f);
                if (li >= 0)
                {
                    RdDrawCell(th, new CellLayouts.CellPlan { Layout = li, Rot = Math.Max(0, p.Rot) }, false);
                    if (th.Contains(Event.current.mousePosition))
                        CrtKit.Frame(th, 1.5f, CrtStyle.Gold);
                    if (Ui.HitArea(th))
                    {
                        RdEditCell(p.Cell);  // (the thumbnail opens the cell: edit it, or AS NEW keeps your change as a new cell in this slot)
                        break;
                    }
                }
                else
                    Ui.Label(th, "?", 12, CrtStyle.Danger, TextAnchor.MiddleCenter, true);
                Ui.Label(new Rect(row.x + 42f, row.y + 1f, row.width - 120f, 16f), p.Cell, 10, li >= 0 ? Color.white : CrtStyle.Danger, TextAnchor.MiddleLeft, true);
                int nr = RdTurnRow(new Rect(row.x + 42f, row.y + 19f, row.width - 120f, 17f), p.Rot, true);
                int nw = RdWeight(new Rect(row.xMax - 74f, row.y + 2f, 54f, 18f), p.Weight);
                Ui.Label(new Rect(row.xMax - 74f, row.y + 21f, 54f, 16f), total > 0 ? Mathf.RoundToInt(100f * p.Weight / total) + "%" : "-", 10, CrtStyle.Gold, TextAnchor.MiddleCenter, true);
                if (nr != p.Rot || nw != p.Weight)
                {
                    RdPush();
                    pool[n] = new RoomPick(p.Cell, nw, nr);
                }
                if (DkDangerKey(new Rect(row.xMax - 18f, row.y + 10f, 15f, 20f), "x", false, 9))
                {
                    RdPush();
                    pool.RemoveAt(n);
                    break;
                }
            }
            if (pool.Count > fit)
                Ui.Label(new Rect(area.x, area.yMax - 8f, area.width, 10f), "scroll: " + pool.Count + " cells", 8, CrtStyle.Muted, TextAnchor.MiddleRight);
        }

        /// The pile of cells to pick from, as thumbnails (5 a row, the wheel scrolls), with a search and ALL / MINE / UNUSED chips; the cells
        /// in `chosen` (the slot's pool, or the set's cell) framed gold with a tick. Returns the clicked layout (-1).
        int DrawRdPicker(Rect area, HashSet<string> chosen)
        {
            var e = Event.current;
            var search = new Rect(area.x, area.y, area.width * 0.42f, 18f);
            rdPickSearch = DkField(search, rdPickSearch, 24, 10);
            if (rdPickSearch.Length == 0)
                Ui.Label(new Rect(search.x + 6f, search.y, search.width - 6f, search.height), "Search...", 10, CrtStyle.Muted, TextAnchor.MiddleLeft);
            if (DrawCellFilterChips(new Rect(search.xMax + 4f, area.y + 1f, area.xMax - search.xMax - 4f, 16f), ref rdPickFilter))
                rdPickScroll = 0;
            string q = rdPickSearch.Trim().ToLowerInvariant();
            var used = new HashSet<string>();
            foreach (var d in RoomDesigns.All)
            {
                foreach (var sl in d.Slots) foreach (var p in sl) used.Add(p.Cell);
                foreach (var st in d.SetList) foreach (var p in st.Cells) used.Add(p.Cell);
            }
            var list = new List<int>();
            for (int i = 0; i < CellLayouts.All.Length; i++)
            {
                var l = CellLayouts.All[i];
                if (q.Length > 0 && !l.Name.ToLowerInvariant().Contains(q)) continue;
                if (!CellFilterKeeps(rdPickFilter, l, used.Contains(l.Name))) continue;
                list.Add(i);
            }
            var grid = new Rect(area.x, area.y + 22f, area.width, area.height - 22f);
            const int cols = 5;
            float cs = Mathf.Floor((grid.width - (cols - 1) * 3f) / cols);
            int rows = Mathf.Max(1, (int)((grid.height - 12f + 3f) / (cs + 3f)));
            int n = list.Count;
            int maxFirst = Mathf.Max(0, (n + cols - 1) / cols - rows);
            if (grid.Contains(e.mousePosition) && e.type == EventType.ScrollWheel)
            {
                rdPickScroll += e.delta.y > 0f ? 1 : -1;
                e.Use();
            }
            rdPickScroll = Mathf.Clamp(rdPickScroll, 0, maxFirst);
            int clicked = -1;
            string hover = null;
            if (n == 0)
                Ui.Label(new Rect(grid.x + 4f, grid.y + 4f, grid.width - 8f, 30f), rdPickFilter == 1 ? "None of yours yet: NEW, ROLL or AS NEW in the CELLS tab." : "No cell matches.", 10, CrtStyle.Muted, TextAnchor.UpperLeft, false, true);
            for (int j = rdPickScroll * cols; j < n && j < (rdPickScroll + rows) * cols; j++)
            {
                int i = list[j], k = j - rdPickScroll * cols;
                var r = new Rect(grid.x + (k % cols) * (cs + 3f), grid.y + (k / cols) * (cs + 3f), cs, cs);
                RdDrawCell(r, new CellLayouts.CellPlan { Layout = i }, false);
                string name = CellLayouts.All[i].Name;
                bool on = chosen != null && chosen.Contains(name);
                bool over = r.Contains(e.mousePosition);
                if (CellLayouts.All[i].Made)  // (yours: a corner mark)
                    Ui.Fill(new Rect(r.x + 2f, r.y + 2f, 6f, 6f), CrtStyle.Head);
                if (on)
                {
                    Ui.Fill(r, CrtStyle.Gold.WithAlpha(0.12f));
                    Ui.Dot(new Rect(r.xMax - 11f, r.y + 3f, 8f, 8f), CrtStyle.Gold);  // (in the pool)
                }
                CrtKit.Frame(r, on ? 2f : 1f, on ? CrtStyle.Gold : over ? Color.white : CrtStyle.Ink.WithAlpha(0.3f));
                if (over)
                    hover = name + (CellLayouts.All[i].Made ? "  (yours)" : "") + (on ? "  · click to take out" : "");
                if (over && e.type == EventType.MouseDown && e.button == 0)
                {
                    clicked = i;
                    e.Use();
                }
            }
            Ui.Label(new Rect(grid.x, grid.y + rows * (cs + 3f), grid.width, 12f), hover ?? (maxFirst > 0 ? n + " cells · scroll for more" : n + " cells"), 9, hover != null ? Color.white : CrtStyle.Muted, TextAnchor.MiddleLeft, true);
            return clicked;
        }

        /// EDIT CELL: open a cell in the CELLS tab.
        void RdEditCell(string name)
        {
            int li = CellLayouts.IndexOf(name);
            if (li < 0)
                return;
            CedPickLayout(li);
            cedRot = 0;
            cedTab = 0;
            rdFromRoom = rdRoom >= 0 && rdRoom < RoomDesigns.All.Count;
            rdFromCell = name;
            cedNote = rdFromRoom ? "From " + RoomDesigns.All[rdRoom].Name + ", slot " + RoomDesigns.SlotName(rdSlot) + ": AS NEW keeps your change as a new cell and puts it in that slot." : "";
        }

        /// The new cell `name` in place of the one EDIT CELL opened, in the room's slot it was opened from.
        void RdPutInSlot(string name)
        {
            if (rdRoom < 0 || rdRoom >= RoomDesigns.All.Count)
                return;
            var room = RoomDesigns.All[rdRoom];
            RdPush();
            if (room.Sets)
            {
                if (rdSet < room.SetList.Count && rdSlot < room.SetList[rdSet].Cells.Count)
                {
                    var c = room.SetList[rdSet].Cells[rdSlot];
                    room.SetList[rdSet].Cells[rdSlot] = new RoomPick(name, c.Weight, Math.Max(0, c.Rot));
                }
            }
            else if (rdSlot < room.Slots.Count)
            {
                var pool = room.Slots[rdSlot];
                int at = pool.FindIndex(p => p.Cell == rdFromCell);
                if (at >= 0) pool[at] = new RoomPick(name, pool[at].Weight, pool[at].Rot);
                else pool.Add(new RoomPick(name, 1, RoomPick.Any));
            }
            cedNote += " It's in " + room.Name + ", slot " + RoomDesigns.SlotName(rdSlot) + ".";
            rdFromCell = name;
        }

        /// TEST: build the room in your run, as drawn, with a fresh roll.
        void RdTest(RoomDesign room)
        {
            CedApplyAll();
            var orients = Expansion.PieceShapeOrients(room.Shape);
            var plain = Expansion.PieceShapeBase(room.Shape);
            int orient = 0;
            for (int i = 0; i < orients.Count; i++)
                if (RoomDesigns.FitsOf(orients[i]).Exists(f => !f.Mirror && f.Turn == 0))
                {
                    orient = i;
                    break;
                }
            var fit = RoomDesigns.FitsOf(orients[orient]).Find(f => !f.Mirror && f.Turn == 0);
            if (fit.Cells == null)
                fit = new RoomDesigns.Fit { Shape = room.Shape, Cells = plain };
            Dictionary<long, CellLayouts.CellPlan> plans;
            if (room.Sets)
            {
                plans = new Dictionary<long, CellLayouts.CellPlan>();
                var s = room.SetList[rdSet];
                for (int i = 0; i < fit.Cells.Length; i++)
                    plans[CellLayouts.CellKey(fit.Cells[i][0], fit.Cells[i][1])] = new CellLayouts.CellPlan { Layout = Math.Max(0, CellLayouts.IndexOf(s.Cells[i].Cell)), Rot = Math.Max(0, s.Cells[i].Rot) };
            }
            else
                plans = RoomDesigns.Build(room, fit, 0, 0, new DetRandom(rdSeed * 7919 + 17));
            var arr = new CellLayouts.CellPlan[orients[orient].Length];
            for (int i = 0; i < arr.Length; i++)
                plans.TryGetValue(CellLayouts.CellKey(orients[orient][i][0], orients[orient][i][1]), out arr[i]);
            string why = game.DevTestCells(room.Shape, orient, arr, room.Node && room.NodeFor == RoomDesign.AnyBuff ? PieceCard.Foundry : room.JobCard);
            if (why.Length > 0)
                rdNote = why;
            else
                cellEditorOpen = false;
        }
    }
}
