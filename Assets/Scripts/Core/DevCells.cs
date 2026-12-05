using System;
using System.Collections.Generic;

namespace Arena
{
    /// Dev Kit DELETE CELL (F1 > WORLD): the host clicks a built cell and it comes off the map. The box holding it is cut round the
    /// cell, what's left of its room regrouped (a room cut in two becomes two rooms), each part joined to a room it touches, and the
    /// map goes out as usual (Msg.ExpandState: no wire change).
    public static partial class Expansion
    {
        /// The list index of the built box holding `at` (-1: none; the hub is not a box).
        public static int BoxAt(IList<ExpansionRoom> rooms, V2 at)
        {
            for (int i = rooms.Count - 1; i >= 0; i--)
            {
                var r = rooms[i];
                if (at.X >= r.X && at.X < r.X1 && at.Y >= r.Y && at.Y < r.Y1)
                    return i;
            }
            return -1;
        }

        /// The cell of box `i` holding `at` (a box of whole cells; any other box is one piece: the whole box).
        public static void CellOf(IList<ExpansionRoom> rooms, int i, V2 at, out int x, out int y, out int w, out int h)
        {
            var r = rooms[i];
            if (r.W % GridCell != 0 || r.H % GridCell != 0)
            {
                x = r.X; y = r.Y; w = r.W; h = r.H;
                return;
            }
            x = r.X + Math.Max(0, Math.Min(r.W / GridCell - 1, (int)Math.Floor((at.X - r.X) / GridCell))) * GridCell;
            y = r.Y + Math.Max(0, Math.Min(r.H / GridCell - 1, (int)Math.Floor((at.Y - r.Y) / GridCell))) * GridCell;
            w = GridCell;
            h = GridCell;
        }

        /// Cut the cell under `at` out of the map. Its room's boxes are rebuilt from what's left: each touching part one room (head
        /// joined to a room it shares a door's width with, its legs open onto each other), in the room's old list slots, extra boxes
        /// at the end. `removed`: the list index that went (every later room moved down one), or -1. False: nothing there.
        public static bool CutCell(List<ExpansionRoom> rooms, V2 at, out int removed)
        {
            removed = -1;
            int i = BoxAt(rooms, at);
            if (i < 0)
                return false;
            CellOf(rooms, i, at, out int cx, out int cy, out int cw, out int ch);
            var group = GroupOf(rooms, i);
            group.Sort();
            int oldHeadParent = rooms[HeadOf(rooms, i)].Parent;

            // What's left: every other box as it was, the cut box as up to four strips round the cell.
            var left = new List<ExpansionRoom>();
            foreach (int g in group)
            {
                var r = rooms[g];
                if (g != i) { left.Add(r); continue; }
                if (cx > r.X) left.Add(WithBox(r, r.X, r.Y, cx - r.X, r.H));
                if (cx + cw < r.X1) left.Add(WithBox(r, cx + cw, r.Y, r.X1 - cx - cw, r.H));
                if (cy > r.Y) left.Add(WithBox(r, cx, r.Y, cw, cy - r.Y));
                if (cy + ch < r.Y1) left.Add(WithBox(r, cx, cy + ch, cw, r.Y1 - cy - ch));
            }

            // The slots they go in: the group's own, then new ones at the end; one slot spare when the cell was a box of its own.
            var slots = new List<int>(group);
            while (slots.Count < left.Count)
                slots.Add(rooms.Count + slots.Count - group.Count);
            var areaOf = new Dictionary<int, int>();  // index into `left` -> its area (slot + 1)
            for (int k = 0; k < left.Count; k++)
                areaOf[k] = slots[k] + 1;

            // Each touching part a room: its head the box with the most wall on a room outside (the old parent first), the rest
            // reached box by box from it.
            var done = new bool[left.Count];
            for (int k0 = 0; k0 < left.Count; k0++)
            {
                if (done[k0])
                    continue;
                var part = Reach(left, k0, null);
                foreach (int k in part)
                    done[k] = true;
                int head = k0, outside = -1, best = 0;
                foreach (int k in part)
                    for (int a = 0; a <= rooms.Count; a++)
                    {
                        if (a > 0 && group.Contains(a - 1))
                            continue;
                        BoxOf(rooms, a, out int bx0, out int by0, out int bx1, out int by1);
                        int run = SharedRun(left[k].X, left[k].Y, left[k].X1, left[k].Y1, bx0, by0, bx1, by1);
                        if (run >= MinDoorRun && (run > best || a == oldHeadParent && run >= best))
                        {
                            best = run; head = k; outside = a;
                        }
                    }
                var from = new Dictionary<int, int>();
                var order = Reach(left, head, from);
                for (int n = 0; n < order.Count; n++)
                {
                    int k = order[n];
                    var r = left[k];
                    r.Parent = n == 0 ? (outside >= 0 ? outside : Math.Max(0, oldHeadParent)) : areaOf[from[k]];
                    r.Piece = n == 0 ? (byte)0 : (byte)Math.Min(255, PieceBase + n);
                    left[k] = r;
                }
            }

            // Outside rooms joined to the old room: to a part they touch, else where the old room hung.
            var oldAreas = new HashSet<int>();
            foreach (int g in group)
                oldAreas.Add(g + 1);
            for (int k = 0; k < left.Count; k++)
            {
                if (slots[k] < rooms.Count) rooms[slots[k]] = left[k];
                else rooms.Add(left[k]);
            }
            int spare = left.Count < group.Count ? group[group.Count - 1] : -1;
            for (int j = 0; j < rooms.Count; j++)
            {
                if (group.Contains(j) || j >= rooms.Count - Math.Max(0, left.Count - group.Count))
                    continue;
                var r = rooms[j];
                if (!oldAreas.Contains(r.Parent))
                    continue;
                int to = -1;
                for (int k = 0; k < left.Count && to < 0; k++)
                    if (Touch(r, left[k]) >= MinDoorRun)
                        to = areaOf[k];
                r.Parent = to >= 0 ? to : Math.Max(0, oldHeadParent);
                rooms[j] = r;
            }

            // The spare slot goes; every area after it moves down one.
            if (spare >= 0)
            {
                rooms.RemoveAt(spare);
                int area = spare + 1;
                for (int j = 0; j < rooms.Count; j++)
                {
                    var q = rooms[j];
                    if (q.Parent > area) q.Parent--;
                    else if (q.Parent == area) q.Parent = 0;
                    rooms[j] = q;
                }
                removed = spare;
            }
            return true;
        }

        static ExpansionRoom WithBox(ExpansionRoom r, int x, int y, int w, int h)
        {
            r.X = x; r.Y = y; r.W = w; r.H = h;
            return r;
        }

        static int Touch(ExpansionRoom a, ExpansionRoom b) => SharedRun(a.X, a.Y, a.X1, a.Y1, b.X, b.Y, b.X1, b.Y1);

        /// The boxes of `left` reached from `k0` through shared walls, in the order reached (`from`: each one's box it came from).
        static List<int> Reach(List<ExpansionRoom> left, int k0, Dictionary<int, int> from)
        {
            var part = new List<int> { k0 };
            for (int q = 0; q < part.Count; q++)
                for (int o = 0; o < left.Count; o++)
                    if (part.IndexOf(o) < 0 && Touch(left[part[q]], left[o]) > 0)
                    {
                        part.Add(o);
                        if (from != null) from[o] = part[q];
                    }
            return part;
        }
    }

    public partial class Game
    {
        /// Host: cut the built cell under `at` off the map (Dev Kit DELETE CELL). Whoever stands in it steps onto the nearest floor
        /// left; enemies, coins and props in it go with it.
        public bool DevDeleteCellAt(V2 at)
        {
            if (!IsHost || !ExpandingOn)
                return false;
            int i = Expansion.BoxAt(Expanded, at);
            if (i < 0)
                return false;
            Expansion.CellOf(Expanded, i, at, out int cx, out int cy, out int cw, out int ch);
            var before = Expansion.GroupOf(Expanded, i);
            if (!Expansion.CutCell(Expanded, at, out int removed))
                return false;
            RoomRemovedAt(removed);
            foreach (int g in before)  // (its boxes changed shape: their explored cells start over)
                if (g < fogCells.Length && g != removed)
                    fogCells[g] = null;
            expWorld = null;
            var gone = new List<int>();
            Func<V2, bool> inCell = p => p.X >= cx && p.X < cx + cw && p.Y >= cy && p.Y < cy + ch;
            foreach (var e in Enemies.Values)
                if (inCell(e.Pos)) gone.Add(e.Id);
            foreach (int id in gone) Enemies.Remove(id);
            gone.Clear();
            foreach (var c in Coins.Values)
                if (inCell(c.Pos)) gone.Add(c.Id);
            foreach (int id in gone) Coins.Remove(id);
            gone.Clear();
            foreach (var p in Props.Values)
                if (inCell(p.Pos)) gone.Add(p.Id);
            foreach (int id in gone) Props.Remove(id);
            var w = CurrentWorld;
            foreach (var p in Players.Values)
                if (inCell(p.Pos))
                    MovePlayer(p, PushOutOfProps(NearestFloor(w, p.Pos, p.Def.BodyR + 30f), p.Def.BodyR));
            BroadcastFx(FxKind.Ring, new V2(cx + cw / 2f, cy + ch / 2f), new Rgba(1f, 0.35f, 0.3f), cw * 0.6f, 0.5f, Sfx.Pick);
            DoLog("dev: cell at " + cx + "," + cy + " deleted");
            BroadcastExpansion();
            return true;
        }

        /// The nearest point of the world's floor to `p`, `pad` in from the area's edge (the hub's middle when there's none).
        static V2 NearestFloor(World w, V2 p, float pad)
        {
            V2 best = new V2(Width / 2f, Height / 2f);
            float bestD = float.MaxValue;
            foreach (var a in w.Areas)
            {
                if (a.Max.X - a.Min.X < 2f * pad || a.Max.Y - a.Min.Y < 2f * pad)
                    continue;
                var q = p.Clamp(a.Min + new V2(pad, pad), a.Max - new V2(pad, pad));
                float d = (q - p).LengthSq;
                if (d < bestD) { bestD = d; best = q; }
            }
            return best;
        }
    }
}
