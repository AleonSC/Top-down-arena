using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Arena
{
    /// The Cell Editor's speed-ups (Docs/CellDesigner.md steps 2-4; the logic is Core/CellGen.cs): SELECT drags a box to pick many
    /// things (Shift adds a box), which then move, nudge, delete, copy (Ctrl+C), paste at the mouse (Ctrl+V) and duplicate (Ctrl+D)
    /// together; STAMP drops a kept piece (R turns it, F flips it); ROLL / REMIX in the canvas bar; IMPORT reads Docs/CellDrafts.
    public partial class ArenaApp
    {
        readonly List<int[]> cedBoxes = new List<int[]>();   // the picked areas {x0, y0, x1, y1}, the layout's own frame
        bool cedBoxing, cedGroupMove;
        Vector2 cedBoxFrom, cedBoxTo, cedGroupGrab, cedMouse = new Vector2(300f, 300f);
        CellLayout cedGroupOrig;                            // the layout as the group move started
        List<int[]> cedGroupBoxes;
        static CellLayout cedClip;                          // Ctrl+C: kept while the game runs
        int cedStamp, cedStampTurn, cedRollSeed = 1, cedRemixSeed = 1, cedDensity = 1;
        bool cedStampFlip, cedRoomLike, cedRollPits = true;
        string cedStampName = "My stamp";
        static readonly string[] CedDensityNames = { "OPEN", "MEDIUM", "DENSE" };

        static string CellStampPath => Application.isEditor
            ? Path.GetFullPath(Path.Combine(Application.dataPath, "..", CellGen.StampFile))
            : Path.Combine(Application.persistentDataPath, CellGen.StampFile);

        static string CellDraftsPath => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Docs", "CellDrafts"));

        bool cedStampsLoaded;
        void CedStampsReady()
        {
            if (cedStampsLoaded) return;
            cedStampsLoaded = true;
            try { CellGen.LoadStamps(CellStampPath); }
            catch (Exception e) { Debug.Log("Couldn't read " + CellStampPath + ": " + e.Message); CellGen.LoadStamps(null); }
        }

        /// What the boxes pick out of `l` (the rest in `keep`).
        CellLayout CedPicked(CellLayout l, out CellLayout keep)
        {
            var piece = CellGen.Empty();
            keep = l;
            foreach (var b in cedBoxes)
                piece = CellGen.Merge(piece, CellGen.Pick(keep, b[0], b[1], b[2], b[3], out keep));
            return piece;
        }

        /// The pick as a piece, the rest in `keep`: the boxes' things, or else the one selected thing (a pick of one), so copy, duplicate,
        /// delete and the arrows have one way for both. Null when nothing is picked.
        CellLayout CedPiece(CellLayout l, out CellLayout keep)
        {
            keep = l;
            if (cedBoxes.Count > 0)
                return CedPicked(l, out keep);
            var k = cedSelKind;
            if (k == CedThing.None || cedSelIdx < 0 || cedSelIdx >= CedCount(l, k))
                return null;
            var piece = CellGen.Empty();
            keep = CellLayoutEdits.Clone(l);
            if (k == CedThing.Spawn)
            {
                piece.Spawns = new[] { l.Spawns[cedSelIdx] };
                var list = new List<SetSpawn>(keep.Spawns);
                list.RemoveAt(cedSelIdx);
                keep.Spawns = list.ToArray();
            }
            else
            {
                CedSetArray(piece, k, new[] { (int[])CedArray(l, k)[cedSelIdx].Clone() });
                CedSetArray(keep, k, CedRemove(CedArray(keep, k), cedSelIdx));
            }
            return piece;
        }

        /// After a change to a pick of one: the thing is the last of its kind now (`CellGen.Merge` adds the piece at the end).
        void CedReselect(CedThing k) { if (cedBoxes.Count == 0 && k != CedThing.None) CedSelect(k, CedCount(CedLayout(), k) - 1); }

        /// A grid step for the piece: a square (half with THIN on) when it has walls, pits or plates, else half a square.
        int CedStepOf(CellLayout p)
        {
            bool boxes = p.Walls.Length > 0 || p.Pits.Length > 0 || Array.Exists(p.SetTraps, t => t[0] != (int)TrapKind.Laser && t[0] != (int)TrapKind.Turret);
            return boxes && !cedThin ? CellWallSnap : CellThinWall;
        }

        /// Delete (or the inspector's DELETE): the pick or the selected thing goes.
        void CedDeletePiece(CellLayout l)
        {
            var piece = CedPiece(l, out var keep);
            if (piece == null) return;
            CedPush();
            CedTakeTwins(piece, null, ref keep);  // (MIRROR on: its twins go too)
            CedSet(l, keep);
            cedBoxes.Clear();
            CedSelect(CedThing.None, -1);
        }

        /// The arrows: the pick or the selected thing a grid step along the screen (in the cell's own frame, whatever TURN shows).
        void CedNudgePiece(CellLayout l, int sx, int sy)
        {
            var piece = CedPiece(l, out _);
            if (piece == null) return;
            for (int i = 0; i < (cedWholeOn ? 0 : (4 - cedRot) % 4); i++) { int nx = -sy, ny = sx; sx = nx; sy = ny; }  // (TURN turns the view: undo it)
            int g = CedStepOf(piece);
            var kind = cedSelKind;
            CedPush();
            CedShiftPiece(l, sx * g, sy * g, false);
            CedReselect(kind);
        }

        /// The piece moved (or, with `copy`, a copy of it added) by (dx, dy), kept inside the cell; the boxes follow it.
        void CedShiftPiece(CellLayout l, int dx, int dy, bool copy)
        {
            var piece = CedPiece(l, out var keep);
            var b = CellGen.Bounds(piece);
            dx = Mathf.Clamp(dx, -b[0], CedFW - b[2]);
            dy = Mathf.Clamp(dy, -b[1], CedFH - b[3]);
            var shifted = CellGen.Shift(piece, dx, dy);
            var twins = copy ? null : CedTakeTwins(piece, shifted, ref keep);  // (MIRROR on: its twins move the mirrored way, CellEditorMirror.cs)
            CedSet(l, CellGen.Merge(twins == null ? (copy ? l : keep) : CellGen.Merge(keep, twins), shifted));
            var moved = cedBoxes.ConvertAll(x => new[] { x[0] + dx, x[1] + dy, x[2] + dx, x[3] + dy });
            cedBoxes.Clear();
            cedBoxes.AddRange(moved);
        }

        int CedPickedCount(CellLayout l) => cedBoxes.Count == 0 ? 0 : CellGen.Count(CedPicked(l, out _));

        void CedClearBoxes() { cedBoxes.Clear(); cedBoxing = false; cedGroupMove = false; }

        /// Puts a changed layout in place, keeping its name and content sets (unless the change moved them too: a TURN or MIRROR, CellGen.Map).
        void CedSet(CellLayout l, CellLayout next)
        {
            next.Name = l.Name;
            if ((next.Sets?.Length ?? 0) != (l.Sets?.Length ?? 0))
            {
                next.Sets = l.Sets;
                next.ActiveSet = l.ActiveSet;
            }
            CedReplace(next);
        }

        /// The piece and its mirror images (MIRROR X / Y on), for paste and stamps.
        CellLayout CedMirrored(CellLayout piece)
        {
            int W = CedFW, H = CedFH;  // (about the frame's middle: a whole room's too)
            var all = piece;
            if (cedMirrorX) all = CellGen.Merge(all, CellGen.Map(piece, (x, y) => new[] { W - x, y }, true));
            if (cedMirrorY) all = CellGen.Merge(all, CellGen.Map(piece, (x, y) => new[] { x, H - y }, true));
            if (cedMirrorX && cedMirrorY) all = CellGen.Merge(all, CellGen.Map(piece, (x, y) => new[] { W - x, H - y }, false));
            return all;
        }

        /// Drops a piece at (x, y): undoable, then picked (the SELECT tool keeps working on it).
        void CedDrop(CellLayout l, CellLayout piece, int turn, bool flip, float x, float y, string what)
        {
            if (piece == null || CellGen.Count(piece) == 0) return;
            var placed = CedMirrored(CellGen.Placed(piece, turn, flip, x, y, CedFW, CedFH));
            CedPush();
            CedSet(l, CellGen.Merge(l, placed));
            cedBoxes.Clear();
            var b = CellGen.Bounds(placed);
            cedBoxes.Add(new[] { b[0], b[1], b[2], b[3] });
            cedNote = what + ": " + CellGen.Count(placed) + " things. Ctrl+Z undoes.";
        }

        /// The canvas mouse for the speed-ups, before the editor's own handling; true when it took the event.
        bool CedSpeedMouse(CellLayout l, float lx, float ly, bool over)
        {
            var e = Event.current;
            if (over) cedMouse = new Vector2(lx, ly);
            bool select = cedTool == CellTool.Select;
            if (e.type == EventType.MouseDown && over && GUI.enabled && e.button == 0)
            {
                if (cedTool == CellTool.Stamp)
                {
                    CedStampsReady();
                    if (CellGen.Stamps.Count > 0)
                        CedDrop(l, CellGen.Stamps[cedStamp % CellGen.Stamps.Count], cedStampTurn, cedStampFlip, lx, ly, CellGen.Stamps[cedStamp % CellGen.Stamps.Count].Name);
                    return true;
                }
                if (select && !e.shift && cedBoxes.Exists(b => lx >= b[0] && lx <= b[2] && ly >= b[1] && ly <= b[3]))
                {
                    CedPushGrab();  // grab the whole pick: it follows the mouse square by square
                    cedGroupMove = true;
                    cedGroupGrab = new Vector2(lx, ly);
                    cedGroupOrig = CellLayoutEdits.Clone(l);
                    cedGroupBoxes = cedBoxes.ConvertAll(b => (int[])b.Clone());
                    return true;
                }
                if (select && e.shift)
                {
                    cedBoxing = true;  // Shift: another box, added to the pick (even over a thing)
                    cedBoxFrom = cedBoxTo = new Vector2(lx, ly);
                    return true;
                }
                if (cedBoxes.Count > 0) cedBoxes.Clear();
                return false;
            }
            if (cedBoxing && (e.type == EventType.MouseDrag || e.type == EventType.MouseUp))
            {
                cedBoxTo = new Vector2(Mathf.Clamp(lx, 0f, CedFW), Mathf.Clamp(ly, 0f, CedFH));
                if (e.type == EventType.MouseUp)
                {
                    cedBoxing = false;
                    if (!e.shift) cedBoxes.Clear();
                    if (Mathf.Abs(cedBoxTo.x - cedBoxFrom.x) > 8f || Mathf.Abs(cedBoxTo.y - cedBoxFrom.y) > 8f)
                        cedBoxes.Add(new[] { (int)Mathf.Min(cedBoxFrom.x, cedBoxTo.x), (int)Mathf.Min(cedBoxFrom.y, cedBoxTo.y), (int)Mathf.Max(cedBoxFrom.x, cedBoxTo.x), (int)Mathf.Max(cedBoxFrom.y, cedBoxTo.y) });
                    int n = CedPickedCount(l);
                    if (n == 0) cedBoxes.Clear();
                    else { CedSelect(CedThing.None, -1); cedNote = n + " picked. Drag to move, Ctrl+C copy, Ctrl+D duplicate, Delete."; }
                }
                return true;
            }
            if (cedGroupMove && (e.type == EventType.MouseDrag || e.type == EventType.MouseUp))
            {
                int g = cedThin ? CellThinWall : CellWallSnap;
                int dx = Mathf.RoundToInt((lx - cedGroupGrab.x) / g) * g, dy = Mathf.RoundToInt((ly - cedGroupGrab.y) / g) * g;
                CedMoveGroup(cedGroupOrig, cedGroupBoxes, dx, dy);
                if (e.type == EventType.MouseUp) cedGroupMove = false;
                return true;
            }
            return false;
        }

        /// The pick (as the boxes were on `from`) moved by (dx, dy), kept inside the cell.
        void CedMoveGroup(CellLayout from, List<int[]> boxes, int dx, int dy)
        {
            cedBoxes.Clear();
            cedBoxes.AddRange(boxes);
            var piece = CedPicked(from, out var keep);
            var b = CellGen.Bounds(piece);
            dx = Mathf.Clamp(dx, -b[0], CedFW - b[2]);
            dy = Mathf.Clamp(dy, -b[1], CedFH - b[3]);
            var shifted = CellGen.Shift(piece, dx, dy);
            var twins = CedTakeTwins(piece, shifted, ref keep);
            CedSet(from, CellGen.Merge(twins == null ? keep : CellGen.Merge(keep, twins), shifted));
            cedBoxes.Clear();
            foreach (var x in boxes) cedBoxes.Add(new[] { x[0] + dx, x[1] + dy, x[2] + dx, x[3] + dy });
        }

        /// Keys for the speed-ups (before the editor's own); true when one was taken.
        bool CedSpeedKeys(CellLayout l, Event e)
        {
            bool ctrl = e.control || e.command;
            var k = e.keyCode;
            if (ctrl && k == KeyCode.C)
            {
                var piece = CedPiece(l, out _);
                if (piece != null) { cedClip = CellGen.AsStamp(piece, "Clip"); cedNote = "Copied " + CellGen.Count(cedClip) + " things. Ctrl+V pastes at the mouse."; }
                else cedNote = "Select a thing or drag a box with SELECT first.";
                return true;
            }
            if (ctrl && k == KeyCode.X)
            {
                var piece = CedPiece(l, out _);
                if (piece != null)
                {
                    cedClip = CellGen.AsStamp(piece, "Clip");
                    CedDeletePiece(l);
                    cedNote = "Cut " + CellGen.Count(cedClip) + " things. Ctrl+V pastes at the mouse.";
                }
                else cedNote = "Select a thing or drag a box with SELECT first.";
                return true;
            }
            if (ctrl && k == KeyCode.A)
            {
                cedTool = CellTool.Select;  // everything on the canvas, as one pick
                CedSelect(CedThing.None, -1);
                cedBoxes.Clear();
                cedBoxes.Add(new[] { 0, 0, CedFW, CedFH });
                int n = CedPickedCount(l);
                if (n == 0) cedBoxes.Clear();
                cedNote = n == 0 ? "Nothing to pick." : n + " picked. Drag to move, Ctrl+C copy, Ctrl+X cut, Ctrl+D duplicate, Delete.";
                return true;
            }
            if (ctrl && k == KeyCode.V)
            {
                if (cedClip != null) { CedDrop(l, cedClip, 0, false, cedMouse.x, cedMouse.y, "Pasted (SELECT is on to move it)"); cedTool = CellTool.Select; }
                return true;
            }
            if (cedTool == CellTool.Stamp && !ctrl && (k == KeyCode.R || k == KeyCode.F))
            {
                if (k == KeyCode.R) cedStampTurn = (cedStampTurn + 1) & 3; else cedStampFlip = !cedStampFlip;
                return true;
            }
            if (CedPiece(l, out _) == null)
                return false;
            if (ctrl && k == KeyCode.D) { CedDuplicatePiece(l); return true; }
            if (ctrl) return false;
            if (k == KeyCode.Delete || k == KeyCode.Backspace) { CedDeletePiece(l); return true; }
            if (k == KeyCode.Escape) { cedBoxes.Clear(); CedSelect(CedThing.None, -1); return true; }
            int nx = k == KeyCode.LeftArrow ? -1 : k == KeyCode.RightArrow ? 1 : 0, ny = k == KeyCode.UpArrow ? -1 : k == KeyCode.DownArrow ? 1 : 0;
            if (nx != 0 || ny != 0) { CedNudgePiece(l, nx, ny); return true; }
            return false;
        }

        /// Ctrl+D (or DUPLICATE): a copy of the pick or the selected thing a step to the right (down at the right edge), picked instead.
        void CedDuplicatePiece(CellLayout l)
        {
            var piece = CedPiece(l, out _);
            if (piece == null) return;
            var b = CellGen.Bounds(piece);
            int g = CedStepOf(piece);
            bool right = b[2] + g <= CedFW;
            var kind = cedSelKind;
            CedPush();
            CedShiftPiece(l, right ? g : 0, right ? 0 : g, true);
            CedReselect(kind);
        }

        /// The picked boxes (dashed gold) with each picked thing ringed, the box being dragged, and a STAMP's ghost under the mouse.
        void CedDrawSpeed(Func<float, float, float, float, Rect> At, Func<float, float, float, Rect> Spot, CellLayout l, bool over)
        {
            if (cedBoxes.Count > 0)
            {
                var piece = CedPicked(l, out _);
                CedGhost(At, Spot, piece, CrtStyle.Gold, 0.35f);
                foreach (var b in cedBoxes)
                    CedDashed(At(b[0], b[1], b[2] - b[0], b[3] - b[1]), CrtStyle.Gold);
            }
            if (cedBoxing)
            {
                float x0 = Mathf.Min(cedBoxFrom.x, cedBoxTo.x), y0 = Mathf.Min(cedBoxFrom.y, cedBoxTo.y);
                var r = At(x0, y0, Mathf.Abs(cedBoxTo.x - cedBoxFrom.x), Mathf.Abs(cedBoxTo.y - cedBoxFrom.y));
                Ui.Fill(r, CrtStyle.Gold.WithAlpha(0.08f));
                CedDashed(r, CrtStyle.Gold);
            }
            if (cedTool == CellTool.Stamp && over)
            {
                CedStampsReady();
                if (CellGen.Stamps.Count > 0)
                    CedGhost(At, Spot, CedMirrored(CellGen.Placed(CellGen.Stamps[cedStamp % CellGen.Stamps.Count], cedStampTurn, cedStampFlip, cedMouse.x, cedMouse.y, CedFW, CedFH)), CrtStyle.Head, 0.5f);
            }
        }

        static void CedDashed(Rect r, Color c)
        {
            for (float x = r.x; x < r.xMax; x += 8f) { float w = Mathf.Min(4f, r.xMax - x); Ui.Fill(new Rect(x, r.y, w, 1.5f), c); Ui.Fill(new Rect(x, r.yMax - 1.5f, w, 1.5f), c); }
            for (float y = r.y; y < r.yMax; y += 8f) { float h = Mathf.Min(4f, r.yMax - y); Ui.Fill(new Rect(r.x, y, 1.5f, h), c); Ui.Fill(new Rect(r.xMax - 1.5f, y, 1.5f, h), c); }
        }

        /// A piece drawn see-through in one colour (walls, pits and plates filled, spots as dots).
        static void CedGhost(Func<float, float, float, float, Rect> At, Func<float, float, float, Rect> Spot, CellLayout p, Color c, float a)
        {
            foreach (var w in p.Walls) { var r = At(w[0], w[1], w[2], w[3]); Ui.Fill(r, c.WithAlpha(a)); CrtKit.Frame(r, 1.5f, c); }
            foreach (var w in p.LowWalls ?? new int[0][]) { var r = At(w[0], w[1], w[2], w[3]); Ui.Fill(r, c.WithAlpha(a * 0.5f)); CrtKit.Frame(r, 1f, c); }
            foreach (var t in p.Pits)
                if (t.Length == 3) Ui.Dot(Spot(t[0], t[1], t[2]), c.WithAlpha(a), true);
                else CrtKit.Frame(At(t[0], t[1], t[2], t[3]), 1.5f, c.WithAlpha(0.8f));
            foreach (var t in p.SetTraps)
                if (t[0] == (int)TrapKind.Laser) { Ui.Dot(Spot(t[1], t[2], 10f), c, true); Ui.Dot(Spot(t[3], t[4], 10f), c, true); }
                else if (t[0] == (int)TrapKind.Turret) Ui.Dot(Spot(t[1], t[2], 14f), c, true);
                else CrtKit.Frame(At(t[1], t[2], t[3], t[4]), 1.5f, c.WithAlpha(0.8f));
            foreach (var s in p.Chests) CrtKit.Frame(At(s[1] - 23, s[2] - 17, 46, 34), 1.5f, c);
            foreach (var s in p.Spawns) Ui.Dot(Spot(s.X, s.Y, 19f), c, true);
        }

        /// TOOL OPTIONS for SELECT (the pick, or ROLL's knobs) and STAMP; true when it drew.
        bool DrawCedSpeedOptions(Rect inner, Func<int, Rect> Row, CellLayout l)
        {
            if (cedTool == CellTool.Select && cedBoxes.Count > 0)
            {
                var piece = CedPicked(l, out var keep);
                CedSection(new Rect(inner.x, inner.y, inner.width, 12f), "PICKED", CellGen.Count(piece) + " things");
                var k0 = DkStack.Cells(Row(0), 3, 4f);
                if (DkKey(k0[0], "COPY", false, 10)) { cedClip = CellGen.AsStamp(piece, "Clip"); cedNote = "Copied. Ctrl+V pastes at the mouse."; }
                if (DkKey(k0[1], "DUPLICATE", false, 10)) CedDuplicatePiece(l);
                if (DkDangerKey(k0[2], "DELETE", false, 10)) { CedDeletePiece(l); return true; }
                var r1 = Row(1);
                cedStampName = DkField(new Rect(r1.x, r1.y, r1.width * 0.6f - 2f, r1.height), cedStampName, 24, 10);
                if (DkTintKey(new Rect(r1.x + r1.width * 0.6f + 2f, r1.y, r1.width * 0.4f - 2f, r1.height), "SAVE STAMP", CrtStyle.Head, false, 10))
                    CedSaveStamp(piece);
                Ui.Label(new Rect(inner.x, Row(2).y, inner.width, 40f), "Drag inside to move, arrows nudge. Shift+drag adds a box. Esc lets go.", 9, CrtStyle.Muted, TextAnchor.UpperLeft, false, true);
                return true;
            }
            if (cedTool == CellTool.Select)
            {
                CedSection(new Rect(inner.x, inner.y, inner.width, 12f), "TOOL OPTIONS", "drag a box to pick many");
                Ui.Label(new Rect(inner.x, Row(0).y, inner.width, 60f), "Click a thing to select it, or drag a box to pick many. Ctrl+C / Ctrl+D / Delete / the arrows work on either.", 9, CrtStyle.Muted, TextAnchor.UpperLeft, false, true);
                return true;
            }
            if (cedTool == CellTool.Stamp)
            {
                CedStampsReady();
                int n = CellGen.Stamps.Count;
                CedSection(new Rect(inner.x, inner.y, inner.width, 12f), "STAMPS", n + " kept");
                if (n == 0) return true;
                cedStamp = ((cedStamp + CedStepRow(Row(0), "STAMP", CellGen.Stamps[cedStamp % n].Name.ToUpperInvariant(), CrtStyle.Head)) % n + n) % n;
                var r1 = Row(1);
                var k1 = DkStack.Cells(new Rect(r1.x + 52f, r1.y, r1.width - 52f, r1.height), 2, 4f);
                Ui.Label(new Rect(r1.x, r1.y, 50f, r1.height), "R / F", 9, CrtStyle.Desc, TextAnchor.MiddleLeft, true);
                if (DkKey(k1[0], "TURN " + cedStampTurn * 90 + "°", cedStampTurn > 0, 10)) cedStampTurn = (cedStampTurn + 1) & 3;
                if (DkKey(k1[1], "FLIP", cedStampFlip, 10)) cedStampFlip = !cedStampFlip;
                var thumb = new Rect(inner.xMax - 44f, Row(2).y, 44f, 44f);
                CedThumbPiece(thumb, CellGen.Stamps[cedStamp % n]);
                Ui.Label(new Rect(inner.x, Row(2).y, inner.width - 50f, 44f), "Click to drop it (MIRROR X / Y copy it too). Save a stamp from a SELECT pick.", 9, CrtStyle.Muted, TextAnchor.UpperLeft, false, true);
                return true;
            }
            return false;
        }

        /// A piece's thumbnail, fitted to its own bounds.
        static void CedThumbPiece(Rect r, CellLayout p)
        {
            Ui.Fill(r, new Color(0.02f, 0.04f, 0.09f, 1f));
            var b = CellGen.Bounds(p);
            float span = Mathf.Max(100f, Mathf.Max(b[2] - b[0], b[3] - b[1])), k = (r.width - 6f) / span;
            float ox = r.x + 3f - b[0] * k, oy = r.y + 3f - b[1] * k;
            CedGhost((x, y, w, h) => new Rect(ox + x * k, oy + y * k, Mathf.Max(1f, w * k), Mathf.Max(1f, h * k)),
                (x, y, rad) => new Rect(ox + (x - rad) * k, oy + (y - rad) * k, 2f * rad * k, 2f * rad * k), p, CrtStyle.Ink, 0.6f);
            CrtKit.Frame(r, 1f, CrtStyle.Ink.WithAlpha(0.35f));
        }

        void CedSaveStamp(CellLayout piece)
        {
            CedStampsReady();
            string name = cedStampName.Trim().Length > 0 ? cedStampName.Trim() : "My stamp";
            if (Array.Exists(CellGen.BuiltInStamps(), s => s.Name == name)) name += " 2";
            CellGen.Stamps.RemoveAll(s => s.Name == name);
            CellGen.Stamps.Add(CellGen.AsStamp(piece, name));
            try { CellGen.SaveStamps(CellStampPath); cedNote = "Stamp \"" + name + "\" saved to " + CellGen.StampFile + " (the STAMP tool, B)."; }
            catch (Exception e) { cedNote = "Couldn't save the stamp: " + e.Message; }
            cedStamp = CellGen.Stamps.Count - 1;
        }

        Rect cedRollPop;    // ...where they open, over the canvas (the canvas leaves the mouse there alone)
        int cedFreshRoll = -1;  // the pile cell ROLL just made, untouched since: ROLL again rolls it over instead of piling up more

        /// ROLL: a new cell in the pile (owner Dec 3: rolls never overwrite a cell), or the last roll rolled over if it's untouched.
        void CedRoll(CellLayout l, int seed)
        {
            var next = CellGen.Roll(seed, cedDensity, cedRoomLike, cedRollPits);
            if (next == null) { cedNote = "Seed " + seed + " found nothing clean; ROLL again."; return; }
            CedClearBoxes();
            CedSelect(CedThing.None, -1);
            string how = "seed " + seed + " (" + CedDensityNames[cedDensity] + (cedRoomLike ? ", ROOM-LIKE" : "") + (cedRollPits ? ", PITS" : "") + ")";
            if (cedFreshRoll == cedIndex && cedFreshRoll < CellLayouts.All.Length && CellLayoutEdits.IsNew(cedIndex) && !CedDirty(cedIndex))
            {
                CellLayoutEdits.Set(cedIndex, next);  // (the untouched last roll: rolled over, no new cell)
                cedNote = CellLayouts.All[cedIndex].Name + " rolled again: " + how + ". Edit it to keep it; ROLL again for another.";
                return;
            }
            next.Name = "Rolled";
            cedFreshRoll = CedNewCell(next, "rolled " + how + ", a new cell in the pile. ROLL again rolls it over until you edit it.");
        }

        /// ROLL's settings, open under its arrow key (drawn last, over the canvas): how the next ROLL rolls, and from which seed.
        void DrawCedRollPop(CellLayout l)
        {
            if (!cedRollOpen) return;
            var p = cedRollPop;
            Ui.Fill(p, CrtStyle.Bg);
            DkPanel(p);
            var inner = new Rect(p.x + 8f, p.y + 6f, p.width - 16f, p.height - 12f);
            Func<int, Rect> Row = i => new Rect(inner.x, inner.y + 16f + i * 25f, inner.width, 21f);
            CedSection(new Rect(inner.x, inner.y, inner.width, 12f), "ROLL", "a new cell in the pile");
            cedDensity = Mathf.Clamp(cedDensity + CedStepRow(Row(0), "DENSITY", CedDensityNames[cedDensity], CrtStyle.Ink), 0, 2);
            cedRoomLike = CedPairRow(Row(1), "STYLE", "OPEN", "ROOM-LIKE", cedRoomLike ? 1 : 0, CrtStyle.Gold) == 1;
            cedRollPits = CedPairRow(Row(2), "PITS", "ON", "OFF", cedRollPits ? 0 : 1, CrtStyle.Gold) == 0;
            var r3 = Row(3);
            Ui.Label(new Rect(r3.x, r3.y, 50f, r3.height), "SEED", 9, CrtStyle.Desc, TextAnchor.MiddleLeft, true);
            cedRollSeed = CedNum(new Rect(r3.x + 52f, r3.y, r3.width - 52f, r3.height), "seed", cedRollSeed, 0, 999999);
        }

        /// ROLL and REMIX keys at the right of the canvas bar; returns the bar's room left for the problems chip.
        Rect DrawCedGenKeys(Rect pr, CellLayout l)
        {
            var remix = new Rect(pr.xMax - 54f, pr.y, 54f, pr.height);
            var more = new Rect(remix.x - 22f, pr.y, 18f, pr.height);
            var roll = new Rect(more.x - 46f, pr.y, 44f, pr.height);
            if (DkTintKey(roll, "ROLL", CrtStyle.Head, false, 10))
                CedRoll(l, cedRollSeed++);
            if (DkTintKey(more, "", CrtStyle.Head, cedRollOpen, 10))
                cedRollOpen = !cedRollOpen;
            CedArrow(more, cedRollOpen, cedRollOpen ? Color.white : CrtStyle.Head);
            cedRollPop = new Rect(remix.xMax - 236f, pr.yMax + 4f, 236f, 124f);
            if (cedRollOpen)
                cedPopRect = cedRollPop;
            if (DkTintKey(remix, "REMIX", CrtStyle.Head, false, 10))
            {
                var next = CellGen.Remix(l, ++cedRemixSeed);
                if (next == null) cedNote = "REMIX found no clean change (a layout needs a wall).";
                else
                {
                    CedClearBoxes();
                    next.Name = CellLayouts.All[cedIndex].Name + " remix";
                    CedNewCell(next, "a remix (seed " + cedRemixSeed + ", " + CellGen.SymOf(l) + " symmetry kept) as a new cell; the original is untouched.");
                }
            }
            return new Rect(pr.x, pr.y, roll.x - 4f - pr.x, pr.height);
        }

        /// IMPORT: every draft in Docs/CellDrafts/*.txt the pile doesn't have yet becomes a cell of yours.
        void CedImportDrafts()
        {
            if (!Directory.Exists(CellDraftsPath)) { cedNote = "No drafts: put 12 x 12 text drafts in Docs/CellDrafts/*.txt."; return; }
            int added = 0, files = 0, flagged = 0, first = -1;
            foreach (var f in Directory.GetFiles(CellDraftsPath, "*.txt"))
            {
                files++;
                foreach (var d in CellGen.ParseDrafts(File.ReadAllText(f)))
                {
                    if (Array.Exists(CellLayouts.All, m => m.Name == d.Name)) continue;
                    int i = CellLayoutEdits.AddNew(d, d.Name);
                    if (first < 0) first = i;
                    added++;
                    if (CellLayoutEdits.ProblemsAt(d).Count > 0) flagged++;
                }
            }
            if (first >= 0) CedPickLayout(first);
            cedNote = added == 0 ? "Nothing new in " + files + " draft files." : "Imported " + added + " drafts into the pile (MINE)" + (flagged > 0 ? "; " + flagged + " have problems to fix before SAVE" : "") + ". Every room's picker has them.";
        }

        /// A contact sheet of cells (Tools/CellEdits/sheet.sh): each on its own small canvas, drawn as the editor draws it, problems
        /// ringed and counted under its name.
        void DrawCedSheet(Rect area, List<CellLayout> cells)
        {
            int n = Mathf.Max(1, cells.Count);
            int cols = Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt(n * area.width / area.height)));
            int rows = Mathf.CeilToInt(n / (float)cols);
            float cw = area.width / cols, ch = area.height / rows, side = Mathf.Min(cw - 12f, ch - 30f);
            int rot = cedRot;
            cedRot = 0;
            for (int i = 0; i < cells.Count; i++)
            {
                var l = cells[i];
                float x = area.x + (i % cols) * cw + (cw - side) / 2f, y = area.y + (i / cols) * ch + 4f;
                var problems = CellLayoutEdits.ProblemsAt(l);
                Ui.Label(new Rect(x, y, side, 16f), l.Name.ToUpperInvariant(), 11, CrtStyle.Head, TextAnchor.MiddleLeft, true);
                string pt = problems.Count == 0 ? "OK" : "! " + problems.Count + (problems.Count == 1 ? " PROBLEM" : " PROBLEMS");
                Ui.Label(new Rect(x, y, side, 16f), pt, 9, problems.Count == 0 ? CrtStyle.Head.WithAlpha(0.6f) : CrtStyle.Danger, TextAnchor.MiddleRight, true);
                DrawCedCanvas(new Rect(x, y + 20f, side, side), l, problems);
            }
            cedRot = rot;
        }
    }
}
