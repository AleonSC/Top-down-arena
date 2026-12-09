using System;
using UnityEngine;

namespace Arena
{
    /// The Cell Editor's SECURITY · WIRING tiles (Docs/Wiring.md, owner Dec 5): CAMERA (a Security Camera on a wall, its sweep),
    /// PLATE (a pressure plate: a trigger), LEVER (a floor switch flipped with Interact: a trigger), DOOR (a wall on a hinge: a target) and WIRE (click a plate, then the doors it opens; again
    /// to cut). Rows in `CellLayout.SetTraps` (Core/Wiring.cs); drawn here on the canvas with each wire in its own colour.
    public partial class ArenaApp
    {
        int cedCamSweep = 3;    // the CAMERA tool's sweep for a new camera (index into Wiring.CameraSweeps: 45 degrees)
        int cedDoorSwing = 1;   // the DOOR tool's swing for a new door (+1 clockwise)
        int cedWireFrom = -1;   // WIRE: the plate or lever picked (its SetTraps index), -1 none
        int[] cedWireRow;       // ...and its row: an erase before it moves the index, an UNDO or another cell drops the pick

        static readonly CedTile[] CedWireTiles = { Tile(CellTool.Camera, "CAMERA", KeyCode.K, CrtStyle.Gold), Tile(CellTool.Plate, "PLATE", KeyCode.O, CrtStyle.Head),
            Tile(CellTool.Lever, "LEVER", KeyCode.L, CrtStyle.Head), Tile(CellTool.Door, "DOOR", KeyCode.I, CrtStyle.Ink), Tile(CellTool.Wire, "WIRE", KeyCode.P, CrtStyle.Head) };

        /// A wire's colour (by its channel): cyan, amber, green, magenta, then round again.
        static Color WireInk(int ch)
        {
            switch (((ch - 1) % 5 + 5) % 5)
            {
                case 0: return CrtStyle.WireCyan;
                case 1: return CrtStyle.WireAmber;
                case 2: return CrtStyle.WireGreen;
                case 3: return CrtStyle.WireMagenta;
                default: return CrtStyle.WireViolet;
            }
        }

        /// WIRE picks the plate or lever at `i` of `l` (-1: none).
        void CedWirePickAt(CellLayout l, int i)
        {
            cedWireRow = i >= 0 && i < l.SetTraps.Length ? l.SetTraps[i] : null;
            cedWireFrom = cedWireRow != null ? i : -1;
        }

        /// The picked plate or lever's index in `l` now (-1: none, or it was erased, undone or is another cell's).
        int CedWirePick(CellLayout l)
        {
            if (cedWireRow == null)
                return cedWireFrom = -1;
            if (cedWireFrom < 0 || cedWireFrom >= l.SetTraps.Length || l.SetTraps[cedWireFrom] != cedWireRow)
                cedWireFrom = Array.IndexOf(l.SetTraps, cedWireRow);
            if (cedWireFrom < 0 || !Wiring.IsTrigger(cedWireRow[0]))
                cedWireRow = null;
            return cedWireRow == null ? cedWireFrom = -1 : cedWireFrom;
        }

        static string CamSweepName(int deg) => deg <= 0 ? "DEFAULT ±43°" : "±" + deg + "°";

        /// WIRE: a click on a plate or lever picks it; a click on a door then joins it to the plate's wire (or cuts it, if it was on it).
        void CedWireClick(CellLayout l, int setAt)
        {
            var row = setAt >= 0 && setAt < l.SetTraps.Length ? l.SetTraps[setAt] : null;
            if (row == null || !Wiring.Wireable(row[0]))
            {
                CedWirePickAt(l, -1);
                cedNote = "WIRE: click a pressure plate or lever, then each door it opens.";
                return;
            }
            if (Wiring.IsTrigger(row[0]))
            {
                CedWirePickAt(l, setAt);
                CedSelect(CedThing.SetTrap, setAt);
                int ch0 = Wiring.ChannelOf(row);
                cedNote = (row[0] == (int)TrapKind.Lever ? "Lever" : "Plate") + " picked" + (ch0 > 0 ? " (wire " + ch0 + ")" : "") + ": now click the doors it opens (a wired one again cuts it).";
                return;
            }
            int from = CedWirePick(l);
            if (from < 0)
            {
                cedNote = "Pick a pressure plate or lever first, then click the door.";
                return;
            }
            var src = l.SetTraps[from];
            int ch = Wiring.ChannelOf(src);
            if (ch == 0 && Wiring.FreeChannel(l.SetTraps) == 0)
            {
                cedNote = "All " + Wiring.MaxChannel + " wires of this cell are in use.";  // (refused before the UNDO step: nothing changed)
                return;
            }
            CedPush();
            if (ch == 0)
                src[5] = ch = Wiring.FreeChannel(l.SetTraps);
            if (Wiring.ChannelOf(row) == ch)
            {
                row[5] = 0;
                cedNote = "Wire " + ch + " cut: that door stays shut.";
            }
            else
            {
                row[5] = ch;
                cedNote = "Wire " + ch + (src[0] == (int)TrapKind.Lever ? ": the door opens while the lever is on." : ": the door opens while someone stands on the plate.");
            }
        }

        /// A camera, plate, lever or door on the canvas (false: not one of them).
        bool CedDrawWired(Func<float, float, float, float, Rect> At, Func<float, float, float, Rect> Spot, CellLayout l, int[] t, float a)
        {
            if (t[0] == (int)TrapKind.Lever)
            {
                int ch = Wiring.ChannelOf(t);
                var ink = ch > 0 ? WireInk(ch) : CrtStyle.Muted;
                Ui.Dot(Spot(t[1], t[2], 13f), CrtStyle.WirePin.WithAlpha(0.95f * a));  // (the base)
                Ui.Dot(Spot(t[1], t[2], 13f), ink.WithAlpha(a), true);
                for (float d = 0f; d <= 15f; d += 2f)  // (the handle, thrown to the left: off)
                    Ui.Dot(Spot(t[1] - d * 0.5f, t[2] - d * 0.87f, 2.2f), CrtStyle.LeverHandle.WithAlpha(a));
                Ui.Dot(Spot(t[1] - 7.5f, t[2] - 13f, 4.5f), ink.WithAlpha(a));  // (its knob)
                Ui.Dot(Spot(t[1], t[2], 3f), ink.WithAlpha(a));
                var s = Spot(t[1], t[2], 0f);
                Ui.Label(new Rect(s.x + 14f, s.y - 7f, 80f, 14f), ch > 0 ? "LEVER " + ch : "LEVER", 9, ch > 0 ? ink.WithAlpha(a) : CrtStyle.Warn.WithAlpha(a), TextAnchor.UpperLeft, true);
                return true;
            }
            if (t[0] == (int)TrapKind.Camera)
            {
                CedDrawCamera(Spot, l, t, a);
                return true;
            }
            if (t[0] == (int)TrapKind.Plate)
            {
                int ch = Wiring.ChannelOf(t);
                var ink = ch > 0 ? WireInk(ch) : CrtStyle.Muted;
                var r = At(t[1], t[2], t[3], t[4]);
                Ui.Fill(r, ink.WithAlpha(0.1f * a));
                var inner = At(t[1] + 6f, t[2] + 6f, t[3] - 12f, t[4] - 12f);
                Ui.Fill(inner, CrtStyle.PlateWell.WithAlpha(0.85f * a));
                CrtKit.Frame(inner, 1f, ink.WithAlpha(0.55f * a));
                CrtKit.Frame(r, 1.5f, ink.WithAlpha(a));
                Ui.Label(new Rect(r.x + 3f, r.y + 1f, r.width - 6f, 14f), ch > 0 ? "PLATE " + ch : "PLATE", 9, ink.WithAlpha(a), TextAnchor.UpperLeft, true);
                return true;
            }
            if (t[0] == (int)TrapKind.Door)
            {
                int ch = Wiring.ChannelOf(t), sw = Wiring.SwingOf(t);
                var ink = ch > 0 ? WireInk(ch) : CrtStyle.Ink;
                var h = new Vector2(t[1], t[2]);
                var tip = new Vector2(t[3], t[4]);
                float len = (tip - h).magnitude, ang = Mathf.Atan2(tip.y - h.y, tip.x - h.x);
                for (float k = 0.15f; k < 1f; k += 0.15f)  // (the swing: a dotted quarter circle the tip runs along, and the leaf open, faint)
                {
                    float an = ang + sw * k * Mathf.PI / 2f;
                    Ui.Dot(Spot(h.x + Mathf.Cos(an) * len, h.y + Mathf.Sin(an) * len, 1.6f), ink.WithAlpha(0.45f * a));
                }
                var open = h + new Vector2(Mathf.Cos(ang + sw * Mathf.PI / 2f), Mathf.Sin(ang + sw * Mathf.PI / 2f)) * len;
                for (float d = 0f; d <= len; d += 8f)
                {
                    var q = h + (open - h) * (len > 0f ? d / len : 0f);
                    Ui.Dot(Spot(q.x, q.y, 2f), ink.WithAlpha(0.25f * a));
                }
                for (float d = 0f; d <= len; d += 3f)  // (the leaf, shut: a solid bar)
                {
                    var q = h + (tip - h) * (len > 0f ? d / len : 0f);
                    Ui.Fill(Spot(q.x, q.y, Wiring.DoorThick * 0.5f), CrtStyle.DoorLeaf.WithAlpha(a));
                }
                for (float d = 0f; d <= len; d += 3f)
                {
                    var q = h + (tip - h) * (len > 0f ? d / len : 0f);
                    Ui.Fill(Spot(q.x, q.y, 1.2f), ink.WithAlpha(0.9f * a));
                }
                Ui.Dot(Spot(h.x, h.y, 7f), CrtStyle.WirePin.WithAlpha(a));  // (the hinge pin)
                Ui.Dot(Spot(h.x, h.y, 7f), ink.WithAlpha(a), true);
                Ui.Dot(Spot(h.x, h.y, 2.5f), ink.WithAlpha(a));
                var mid = Spot((h.x + tip.x) / 2f, (h.y + tip.y) / 2f, 0f);
                Ui.Label(new Rect(mid.x + 8f, mid.y - 18f, 80f, 14f), ch > 0 ? "DOOR " + ch : "DOOR ?", 9, ch > 0 ? ink.WithAlpha(a) : CrtStyle.Warn.WithAlpha(a), TextAnchor.UpperLeft, true);
                return true;
            }
            return false;
        }

        /// A camera: its mount on the wall it hangs on, the light straight out and the reach of its sweep (no wall: a red ring and "?").
        void CedDrawCamera(Func<float, float, float, Rect> Spot, CellLayout l, int[] t, float a)
        {
            var gold = CrtStyle.Gold;
            if (!RoomTraps.SnapInCell(l.Walls, t[1], t[2], out V2 at, out V2 face))
            {
                Ui.Dot(Spot(t[1], t[2], 12f), CrtStyle.Danger.WithAlpha(a), true);
                Ui.Label(Spot(t[1], t[2], 12f), "?", 11, CrtStyle.Danger.WithAlpha(a), TextAnchor.MiddleCenter, true);
                return;
            }
            float reach = Game.CamReach / CellLayouts.Scale, half = Game.CamHalf;
            float sweep = t.Length > 5 && t[5] > 0 ? t[5] * Mathf.Deg2Rad : Game.CamSweepHalf;
            float ang = Mathf.Atan2(face.Y, face.X);
            V2 c = at + face * (Game.CamOffWall / CellLayouts.Scale);
            for (float u = -sweep - half; u <= sweep + half + 0.001f; u += 4f / reach)  // (how far the light can turn: the sweep's rim)
                Ui.Dot(Spot(c.X + Mathf.Cos(ang + u) * reach, c.Y + Mathf.Sin(ang + u) * reach, 1.3f), gold.WithAlpha(0.4f * a));
            for (int sd = -1; sd <= 1; sd += 2)  // (both edges of the sweep)
                for (float d = 18f, side = sd * (sweep + half); d < reach; d += 9f)
                    Ui.Dot(Spot(c.X + Mathf.Cos(ang + side) * d, c.Y + Mathf.Sin(ang + side) * d, 1.1f), gold.WithAlpha(0.3f * a));
            for (float d = 16f; d < reach; d += 7f)  // (the light straight out)
                for (float u = -half; u <= half; u += 0.15f)
                    Ui.Dot(Spot(c.X + Mathf.Cos(ang + u) * d, c.Y + Mathf.Sin(ang + u) * d, 1.4f), gold.WithAlpha(0.16f * a));
            Ui.Dot(Spot(c.X, c.Y, 11f), CrtStyle.CameraDome.WithAlpha(a));  // (the dome)
            Ui.Dot(Spot(c.X, c.Y, 11f), gold.WithAlpha(a), true);
            Ui.Dot(Spot(c.X + face.X * 4f, c.Y + face.Y * 4f, 4f), gold.WithAlpha(a));
            var s = Spot(c.X, c.Y, 0f);
            Ui.Label(new Rect(s.x + 12f, s.y - 7f, 90f, 14f), "CAM " + CamSweepName(t.Length > 5 ? t[5] : 0), 9, gold.WithAlpha(a), TextAnchor.UpperLeft, true);
        }

        /// The wires: a dotted line in the wire's colour from each plate to each door on it; the plate WIRE has picked ringed.
        void CedDrawWires(Func<float, float, float, Rect> Spot, CellLayout l)
        {
            var rows = l.SetTraps;
            for (int i = 0; i < rows.Length; i++)
            {
                if (!Wiring.IsTarget(rows[i][0]) || Wiring.ChannelOf(rows[i]) == 0)
                    continue;
                int ch = Wiring.ChannelOf(rows[i]);
                var to = CedRowMid(rows[i]);
                for (int j = 0; j < rows.Length; j++)
                    if (Wiring.IsTrigger(rows[j][0]) && Wiring.ChannelOf(rows[j]) == ch)
                        CedDottedLine(Spot, CedRowMid(rows[j]), to, WireInk(ch), 0.8f);
            }
            int from = cedTool == CellTool.Wire ? CedWirePick(l) : -1;
            if (from >= 0)
            {
                var m = CedRowMid(rows[from]);
                Ui.Dot(Spot(m.x, m.y, 16f), CrtStyle.Head, true);
            }
        }

        static Vector2 CedRowMid(int[] t) => Wiring.TwoPoint(t[0]) ? new Vector2((t[1] + t[3]) / 2f, (t[2] + t[4]) / 2f) : new Vector2(t[1] + t[3] / 2f, t[2] + t[4] / 2f);

        static void CedDottedLine(Func<float, float, float, Rect> Spot, Vector2 a, Vector2 b, Color c, float alpha)
        {
            float len = (b - a).magnitude;
            for (float d = 0f; d <= len; d += 6f)
            {
                var q = a + (b - a) * (len > 0f ? d / len : 0f);
                Ui.Dot(Spot(q.x, q.y, 1.8f), c.WithAlpha(alpha));
            }
            Ui.Dot(Spot(b.x, b.y, 4f), c.WithAlpha(alpha));
        }

        /// The tools' little pictures (CedToolIcon's).
        static bool CedWireIcon(Rect r, CellTool t)
        {
            float cx = r.center.x, cy = r.center.y;
            Func<float, float, float, float, Rect> B = (x, y, w, h) => new Rect(cx + x, cy + y, w, h);
            switch (t)
            {
                case CellTool.Camera:
                    Ui.Fill(B(-9f, -8f, 18f, 3f), CrtStyle.Ink.WithAlpha(0.55f));
                    Ui.Dot(B(-5f, -5f, 10f, 10f), CrtStyle.Gold, true); Ui.Dot(B(-2f, 0f, 4f, 4f), CrtStyle.Gold);
                    Ui.Fill(B(-6f, 6f, 12f, 1.5f), CrtStyle.Gold.WithAlpha(0.5f)); return true;
                case CellTool.Plate:
                    Ui.Fill(B(-8f, -6f, 16f, 12f), CrtStyle.Head.WithAlpha(0.15f)); CrtKit.Frame(B(-8f, -6f, 16f, 12f), 1f, CrtStyle.Head);
                    CrtKit.Frame(B(-5f, -3f, 10f, 6f), 1f, CrtStyle.Head.WithAlpha(0.6f)); return true;
                case CellTool.Lever:
                    Ui.Fill(B(-7f, 4f, 14f, 4f), CrtStyle.Head.WithAlpha(0.6f));
                    for (int i = 0; i < 5; i++) Ui.Dot(B(-1f + i * 1.6f, 3f - i * 2.4f, 2f, 2f), CrtStyle.Ink);
                    Ui.Dot(B(5f, -10f, 5f, 5f), CrtStyle.Head); return true;
                case CellTool.Door:
                    Ui.Fill(B(-8f, 4f, 14f, 3f), CrtStyle.Ink); Ui.Dot(B(-10f, 3f, 5f, 5f), CrtStyle.Ink);
                    for (int i = 1; i < 5; i++) { float an = -i * Mathf.PI / 10f; Ui.Dot(B(-8f + Mathf.Cos(an) * 14f - 1f, 5f + Mathf.Sin(an) * 14f - 1f, 2f, 2f), CrtStyle.Ink.WithAlpha(0.6f)); }
                    return true;
                case CellTool.Wire:
                    CrtKit.Frame(B(-10f, 2f, 6f, 5f), 1f, CrtStyle.Head); Ui.Fill(B(5f, -7f, 4f, 9f), CrtStyle.Head);
                    for (int i = 0; i < 5; i++) Ui.Dot(B(-5f + i * 2.4f, 1f - i * 1.8f, 1.6f, 1.6f), CrtStyle.Head); return true;
            }
            return false;
        }

        static string CedWireHint(CellTool t)
        {
            switch (t)
            {
                case CellTool.Camera: return "Click near a wall: a security camera hangs on it, looking straight out. Click one to change its sweep.";
                case CellTool.Plate: return "Drag out a pressure plate over whole floor squares, then WIRE it to doors.";
                case CellTool.Door: return "Drag from the hinge to the tip: a wall that swings open. Click one to flip its swing.";
                case CellTool.Lever: return "Click to place a lever on the floor: a player flips it with Interact; it stays on until flipped back. WIRE it to doors.";
                case CellTool.Wire: return "Click a plate or lever, then each door it opens. A wired door again cuts the wire.";
            }
            return null;
        }

        static string CedWireName(int kind) =>
            kind == (int)TrapKind.Camera ? "SECURITY CAMERA" : kind == (int)TrapKind.Plate ? "PRESSURE PLATE" : kind == (int)TrapKind.Door ? "DOOR" : kind == (int)TrapKind.Lever ? "LEVER" : null;

        /// A plate or lever's inspector line: its wire and how many doors are on it, then `how` (no wire: a hint, in warning colour).
        static void CedWireDoorsLabel(Rect r, CellLayout l, int[] it, string how)
        {
            int ch = Wiring.ChannelOf(it), doors = 0;
            foreach (var row in l.SetTraps)
                if (Wiring.IsTarget(row[0]) && ch > 0 && Wiring.ChannelOf(row) == ch)
                    doors++;
            Ui.Label(r, ch > 0 ? "Wire " + ch + ": " + doors + " door" + (doors == 1 ? "" : "s") + ". " + how : "No wire yet: WIRE it to a door.", 9, ch > 0 ? WireInk(ch) : CrtStyle.Warn, TextAnchor.MiddleLeft);
        }

        /// The inspector for a camera, plate, lever or door (false: not one).
        bool CedWireInspector(CellLayout l, int[] it, Func<int, Rect> Row)
        {
            if (it[0] == (int)TrapKind.Lever)
            {
                var v = CedNumRow(Row(0), "SPOT", "p", new[] { "x", "y" }, new[] { it[1], it[2] }, new[] { 0, 0 }, new[] { CedFW, CedFH });
                it[1] = v[0]; it[2] = v[1];
                CedWireDoorsLabel(Row(1), l, it, "Interact flips it on or off.");
                return true;
            }
            if (it[0] == (int)TrapKind.Camera)
            {
                var v = CedNumRow(Row(0), "SPOT", "p", new[] { "x", "y" }, new[] { it[1], it[2] }, new[] { 0, 0 }, new[] { CedFW, CedFH });
                it[1] = v[0]; it[2] = v[1];
                int si = Mathf.Max(0, Array.IndexOf(Wiring.CameraSweeps, it.Length > 5 ? it[5] : 0));
                int st = CedStepRow(Row(1), "SWEEP", CamSweepName(Wiring.CameraSweeps[si]), CrtStyle.Gold);
                if (st != 0)
                {
                    CedPush();
                    int n = Wiring.CameraSweeps.Length;
                    cedCamSweep = ((si + st) % n + n) % n;
                    it[5] = Wiring.CameraSweeps[cedCamSweep];
                }
                Ui.Label(Row(2), "It hangs on the wall straight out from here. Shoot it six times.", 9, CrtStyle.Muted, TextAnchor.MiddleLeft);
                return true;
            }
            if (it[0] == (int)TrapKind.Door)
            {
                var v = CedNumRow(Row(0), "HINGE", "a", new[] { "x", "y" }, new[] { it[1], it[2] }, new[] { 0, 0 }, new[] { CedFW, CedFH });
                it[1] = v[0]; it[2] = v[1];
                v = CedNumRow(Row(1), "TIP", "b", new[] { "x", "y" }, new[] { it[3], it[4] }, new[] { 0, 0 }, new[] { CedFW, CedFH });
                it[3] = v[0]; it[4] = v[1];
                int sw = Wiring.SwingOf(it) > 0 ? 0 : 1;
                int nsw = CedPairRow(Row(2), "SWING", "CLOCKWISE", "ANTI", sw, CrtStyle.Ink);
                if (nsw != sw) { CedPush(); it[6] = nsw == 0 ? 1 : -1; cedDoorSwing = it[6]; }
                int ch = Wiring.ChannelOf(it);
                Ui.Label(Row(3), ch > 0 ? "On wire " + ch + ": open while its plate is pressed or lever on." : "No wire yet: WIRE a plate or lever to it.", 9, ch > 0 ? WireInk(ch) : CrtStyle.Warn, TextAnchor.MiddleLeft);
                return true;
            }
            if (it[0] == (int)TrapKind.Plate)
            {
                var v = CedNumRow(Row(0), "SPOT", "p", new[] { "x", "y" }, new[] { it[1], it[2] }, new[] { 0, 0 }, new[] { CedFW, CedFH });
                it[1] = v[0]; it[2] = v[1];
                v = CedNumRow(Row(1), "SIZE", "s", new[] { "w", "h" }, new[] { it[3], it[4] }, new[] { 50, 50 }, new[] { CedFW, CedFH });
                it[3] = v[0]; it[4] = v[1];
                CedWireDoorsLabel(Row(2), l, it, "A player on it powers it.");
                return true;
            }
            return false;
        }
    }
}
