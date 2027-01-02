using System;
using System.Collections.Generic;

namespace Arena
{
    /// Layout tests for the Cell Editor (TEST LAYOUT): build a piece or a hub floor plan in the run you are in and stand you in it. Dev only (host, solo).
    public partial class Game
    {
        /// Host, in a Grid run: build this piece free at the first spot it fits, its cells' plans fixed to `plans` (one per cell of the orientation, in `Expansion.PieceShapeOrients` order),
        /// and put the host's player in its middle (its cells' placed enemies asleep, as any piece's). `card`: the named room it is for (RoomDesign.JobCard): built as that
        /// room, its guards or node in it. Returns "" or why not.
        public string DevTestCells(PieceShape shape, int orient, CellLayouts.CellPlan[] plans, PieceCard card = PieceCard.None)
        {
            if (!IsHost || State == MatchState.Idle || !ExpandingOn || Me == null || !Expanded.Exists(Expansion.IsGridCore))
                return "Start a Grid run first (Quick Play or the Campaign), then open the editor from F1.";
            var cells = Expansion.PieceShapeOrients(shape)[orient];
            Placement? at = null;
            foreach (var pl in Expansion.PlacementsFor(Expanded, shape))
                if (pl.Orient == orient)
                {
                    at = pl;
                    break;
                }
            if (!at.HasValue)
                return "No spot for that shape and turn on this map (it may be full).";
            var spot = at.Value;
            string why;
            var made = Expansion.PieceShapeRooms(Expanded, shape, orient, spot.X, spot.Y, out why);
            if (made == null)
                return "The piece didn't fit (" + why + ").";
            for (int i = 0; i < cells.Length; i++)
            {
                int cx, cy;
                CellLayouts.CellOf(spot.X + 1 + cells[i][0] * Expansion.GridCell, spot.Y + 1 + cells[i][1] * Expansion.GridCell, out cx, out cy);
                CellLayouts.ForcePlan(cx, cy, plans[i]);
            }
            DevUsed("tested a cell layout");
            var named = RoomCards.Of(card);
            for (int i = 0; i < made.Count; i++)
            {
                var q = made[i];
                q.Owner = MyId;
                made[i] = named != null ? AsNamed(q, named) : q;
            }
            if (named != null && named.Kind == Arena.RoomKind.Node)
                AddNodeOf(made[0], named.Node);
            ApplyBuilt(MyId, made[0], made.GetRange(1, made.Count - 1));
            roundBuilt++;
            devAllRoles = true;  // (the layout as drawn, whatever the wave: SetSpawnPick)
            if (named != null && named.Guarded)
                PlantGuards(Expanded.FindIndex(q => q.X == made[0].X && q.Y == made[0].Y), -1, true);  // (a card's guarded room: BuffRooms.cs)
            else
            {
                PlantSetSpawns(made);  // (the enemies its cells place: DormantGroups.cs)
                PlaceSetChests(made, "test piece");  // (a layout's set chest: RoomChests.cs)
            }
            devAllRoles = false;
            PlantSetCameras(made);  // (its cameras: SecurityCamera.cs)
            BroadcastExpansion();
            Me.Pos = spot.Mid;
            DoLog("dev: layout test piece at " + spot.X + "," + spot.Y);
            return "";
        }

        /// Host: put a hub floor plan down now (its crates too) and stand the host's player in the middle of the hub.
        public string DevTestHub(LayoutId id)
        {
            if (!IsHost || State == MatchState.Idle || Me == null)
                return "Start a run first, then open the editor from F1.";
            DevUsed("tested a hub layout");
            DevSetLayout(id);
            PlaceLayoutCrates();
            expWorld = null;
            Me.Pos = new V2(Width / 2f, Height / 2f);
            DoLog("dev: hub layout test " + id);
            return "";
        }

        /// Host, in a Grid run: put this core floor plan down now (its crates too) and stand the host's player in the middle of the core.
        public string DevTestCore(CoreLayoutId id)
        {
            if (!IsHost || State == MatchState.Idle || !ExpandingOn || Me == null || !Expanded.Exists(Expansion.IsGridCore))
                return "Start a Grid run first (Quick Play or the Campaign), then open the editor from F1.";
            DevUsed("tested a core layout");
            CoreLayout = id;
            expWorld = null;
            layoutFresh = true;
            LayoutAge = 0f;
            PlaceLayoutCrates();
            BroadcastExpansion();
            Me.Pos = new V2(Expansion.GridX0 + CoreLayouts.WorldW / 2f, Expansion.GridY0 + CoreLayouts.WorldH / 2f);
            DoLog("dev: core layout test " + CoreLayouts.Name(id));
            return "";
        }
    
        /// What the Cell Editor's THIS ROOM loads: the room you stand in (`DevRoomHere`).
        public enum DevRoomKind { None, Cell, Core, Hub }

        public struct DevRoomSpot
        {
            public DevRoomKind Kind;
            public CellLayouts.CellPlan Plan;  // Cell: the plan the game gave this lattice cell
            public PieceShape Shape;           // Cell: the piece it belongs to (HasPiece; the ROOMS tab opens its shape)
            public int Orient, X, Y;           // (its turn and the lattice cell of its top-left corner)
            public bool HasPiece;
            public string Surprise;            // a surprise room's name ("Ring", "Long Hall", ...; mystery door rooms too), or ""
            public CoreLayoutId Core;
            public LayoutId Hub;
            public string Why;                 // Kind None: why not
        }

        /// The room your player stands in, for the Cell Editor: a grid piece's cell (its plan and piece), the Grid core (its floor plan) or the hub (its floor plan). Any machine, reads only.
        public DevRoomSpot DevRoomHere() => DevRoomAt(Me != null ? Me.Pos : V2.Zero);

        /// The room at a world point (the Cell Editor mode's build view picks a cell with the mouse: CellEditorBuildUi.cs).
        public DevRoomSpot DevRoomAt(V2 at)
        {
            var r = new DevRoomSpot { Why = "", Surprise = "" };
            if (State == MatchState.Idle || Me == null)
            {
                r.Why = "Start a run first, then open the editor from F1.";
                return r;
            }
            if (!ExpandingOn || (!Expanded.Exists(Expansion.IsGridCore) && !CellEdOn))  // (the Cell Editor mode's canvas has no core rooms)
            {
                r.Kind = DevRoomKind.Hub;
                r.Hub = Layout;
                return r;
            }
            int idx = -1;
            for (int i = 0; i < Expanded.Count && idx < 0; i++)
            {
                var q = Expanded[i];
                if (at.X >= q.X && at.X <= q.X1 && at.Y >= q.Y && at.Y <= q.Y1)
                    idx = i;
            }
            bool inHub = at.X >= 0f && at.X <= Width && at.Y >= 0f && at.Y <= Height;  // (area 0: the core's middle)
            if ((idx < 0 && inHub) || (idx >= 0 && Expansion.IsGridCore(Expanded[idx])))
            {
                r.Kind = DevRoomKind.Core;
                r.Core = CoreLayout;
                return r;
            }
            if (idx < 0)
            {
                r.Why = "You're not inside a room.";
                return r;
            }
            if (!CellLayouts.OnLattice(Expanded[idx]))
            {
                r.Why = "This room is off the grid: it has no cell layout.";
                return r;
            }
            CellLayouts.CellOf(at.X, at.Y, out int cx, out int cy);
            if (!CellLayouts.Plans(Expanded).TryGetValue(CellLayouts.CellKey(cx, cy), out r.Plan))
            {
                r.Why = "This cell has no layout.";
                return r;
            }
            r.Kind = DevRoomKind.Cell;
            r.Surprise = Expanded[idx].Surprise > 0 ? Expansion.SurpriseName((SurpriseShape)(Expanded[idx].Surprise - 1)) : "";

            // the piece: its lattice cells, matched against every shape's turns
            var cells = new List<int[]>();
            foreach (int gi in Expansion.GroupOf(Expanded, idx))
                if (CellLayouts.OnLattice(Expanded[gi]))
                    foreach (var o in CellLayouts.CellOrigins(Expanded[gi]))
                    {
                        CellLayouts.CellOf(o.X + 1, o.Y + 1, out int ox, out int oy);
                        cells.Add(new[] { ox, oy });
                    }
            int mx = int.MaxValue, my = int.MaxValue;
            foreach (var c in cells) { mx = Math.Min(mx, c[0]); my = Math.Min(my, c[1]); }
            var key = new HashSet<long>();
            foreach (var c in cells)
                key.Add(CellLayouts.CellKey(c[0] - mx, c[1] - my));
            foreach (PieceShape s in Enum.GetValues(typeof(PieceShape)))
            {
                var orients = Expansion.PieceShapeOrients(s);
                for (int o = 0; o < orients.Count && !r.HasPiece; o++)
                {
                    if (orients[o].Length != key.Count)
                        continue;
                    bool same = true;
                    foreach (var c in orients[o])
                        same &= key.Contains(CellLayouts.CellKey(c[0], c[1]));
                    if (same)
                    {
                        r.HasPiece = true;
                        r.Shape = s;
                        r.Orient = o;
                        r.X = mx;
                        r.Y = my;
                    }
                }
                if (r.HasPiece)
                    break;
            }
            return r;
        }
}
}
