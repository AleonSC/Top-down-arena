using System.Collections.Generic;

namespace Arena
{
    /// The Cell Editor mode (`GameMode.CellEditor`; dev builds only, the lobby's mode carousel offers it there): a Grid run on a blank
    /// canvas (owner Dec 5): one big open floor with no rooms and no core walls, where the host spawns any room of the catalog
    /// (`CellShowcase.Catalog`: every cell layout and content set, piece shape and hand-made room) on the lattice (`CellEdSpawn`), removes
    /// one (`CellEdRemoveAt`) or clears them all (`CellEdClear`). Held between waves for good like the Hangout: no enemies, nobody is hurt
    /// or levels up, nothing is saved or recorded. The Cell Editor's THIS ROOM (`DevRoomHere`, LayoutTest.cs) opens the room you stand
    /// in, and the rooms are built again from the edited layouts as the editor closes (`CellEdRebuild`). The rooms on the canvas go out
    /// at the end of `Msg.ExpandState` (`WriteCellEdRooms`), so a guest or joiner builds the same ones.
    public partial class Game
    {
        /// This run is the Cell Editor mode (the flag on `Msg.Start`, so every machine agrees).
        public bool CellEdOn;

        /// Host: the `Msg.Start` about to go out opens the Cell Editor mode (the lobby's mode).
        bool CellEdStart => session.PlayMode == GameMode.CellEditor && ResumeFrom == null && DrillStart < 0 && !HangoutStart;

        /// The rooms on the canvas, placed (labels: CellEditorModeUi.cs).
        public List<CellShowcase.Entry> CellEdEntries = new List<CellShowcase.Entry>();

        /// Guest: the canvas's rooms as the host last sent them (catalog id, lattice cell), placed again from this machine's catalog each
        /// time it changes, so a room whose cell or room only reaches this machine later still shows up (`Msg.BuildAll`).
        List<CellShowcase.Entry> cellEdWire;

        /// Host and clients, as the Start is read: take the mode's own setup over from the lobby's (no hunt), and build the map.
        void CellEdRead(bool on)
        {
            CellEdOn = on;
            CellEdEntries.Clear();
            cellEdWire = null;
            if (!on)
                return;
            Hunt = null;
            HuntMapOn = false;
            BuildCellEdMap();
        }

        /// Every machine: the canvas's rooms (none at the start), their cells' plans fixed from the catalog as it is now (a room whose
        /// catalog entry is gone is dropped), all in sight, the walls up.
        void BuildCellEdMap()
        {
            CellLayouts.ClearForced();
            CellEdEntries = CellEdPlaced(CellShowcase.Catalog());
            Expanded.Clear();
            Expanded.AddRange(CellShowcase.Rooms(CellEdEntries));
            Openings.Clear();
            Links.Clear();
            Nodes.Clear();
            CellShowcase.Force(CellEdEntries);
            SettleRoomFog();  // (every room starts seen: RoomFog.cs)
            expWorld = null;
            LayoutAge = 0f;
            RoomsUp = true;
        }

        /// The canvas built again from the layouts as they are now (the Cell Editor's edits, new cells and rooms). Host: everyone gets the
        /// new room list; a guest's own edits stay on its own screen.
        public void CellEdRebuild()
        {
            if (!CellEdOn || !Running)
                return;
            BuildCellEdMap();
            if (IsHost)
                BroadcastExpansion();
            DoLog("cell editor: map rebuilt (" + CellEdEntries.Count + " rooms)");
        }

        /// Host (solo too): spawn catalog entry `pick` (`CellShowcase.Catalog`) with its top-left at lattice cell `x`, `y`, if it fits
        /// there (`CellShowcase.Fits`: on the canvas, off the start pad, over no other room). Players standing where it lands step out.
        public bool CellEdSpawn(int pick, int x, int y)
        {
            if (!CellEdOn || !Running || !IsHost)
                return false;
            var cat = CellShowcase.Catalog();
            if (pick < 0 || pick >= cat.Count || !CellShowcase.Fits(CellEdEntries, cat[pick].Cells, x, y, -1))
                return false;
            CellEdEntries.Add(CellShowcase.Place(cat[pick], pick, x, y));
            CellEdChanged();
            DoLog("cell editor: spawned " + cat[pick].Name + " (" + cat[pick].Note + ") at " + x + "," + y);
            return true;
        }

        /// Host: take away the room whose cell holds this point; false if none does.
        public bool CellEdRemoveAt(V2 p)
        {
            if (!CellEdOn || !Running || !IsHost)
                return false;
            int i = CellShowcase.CellAt(CellEdEntries, p);
            if (i < 0)
                return false;
            DoLog("cell editor: removed " + CellEdEntries[i].Name);
            CellEdEntries.RemoveAt(i);
            CellEdChanged();
            return true;
        }

        /// Host: every room off the canvas.
        public void CellEdClear()
        {
            if (!CellEdOn || !Running || !IsHost || CellEdEntries.Count == 0)
                return;
            CellEdEntries.Clear();
            CellEdChanged();
            DoLog("cell editor: canvas cleared");
        }

        /// Host: the rooms changed: build the map, move anyone left inside a wall, tell everyone.
        void CellEdChanged()
        {
            BuildCellEdMap();
            foreach (var pl in Players.Values)
            {
                var to = PushOutOfProps(pl.Pos, pl.Def.BodyR);
                if (to.X != pl.Pos.X || to.Y != pl.Pos.Y)
                    MovePlayer(pl, to);
            }
            BroadcastExpansion();
        }

        /// The canvas's rooms placed from the catalog as it is now: the host's own list, a guest's from the host's last word.
        List<CellShowcase.Entry> CellEdPlaced(List<CellShowcase.Entry> cat)
        {
            if (IsHost || cellEdWire == null)
                return CellShowcase.Refresh(CellEdEntries, cat);
            var list = new List<CellShowcase.Entry>();
            foreach (var e in cellEdWire)
            {
                int at = CellShowcase.IndexOf(cat, e.Id);
                if (at >= 0)  // (one this machine lacks yet waits for it)
                    list.Add(CellShowcase.Place(cat[at], at, e.X, e.Y));
            }
            return list;
        }

        /// Host -> all, at the end of `Msg.ExpandState` in the mode: the canvas's rooms, each its catalog id (by name, so a catalog
        /// that differs on a guest still finds the same one) and lattice cell.
        void WriteCellEdRooms(System.IO.BinaryWriter w)
        {
            if (!CellEdOn)
                return;
            w.Write((ushort)CellEdEntries.Count);
            foreach (var e in CellEdEntries)
            {
                w.Write(e.Id); w.Write((short)e.X); w.Write((short)e.Y);
            }
        }

        void ReadCellEdRooms(System.IO.BinaryReader r)
        {
            if (!CellEdOn)
                return;
            var wire = new List<CellShowcase.Entry>();
            int n = r.ReadUInt16();
            for (int i = 0; i < n; i++)
            {
                string id = r.ReadString();
                int x = r.ReadInt16(), y = r.ReadInt16();
                wire.Add(new CellShowcase.Entry { Id = id, X = x, Y = y });
            }
            if (IsHost)
                return;
            cellEdWire = wire;
            CellLayouts.ClearForced();
            CellEdEntries = CellEdPlaced(CellShowcase.Catalog());
            CellShowcase.Force(CellEdEntries);
            expWorld = null;
        }

        /// Warp your player to a room on the canvas (`entry` in `CellEdEntries`; -1: the start pad): the middle of its first cell, kept
        /// clear by every layout. Your own game moves you (players move themselves); the host tells everyone.
        public void CellEdWarp(int entry)
        {
            var me = Me;
            if (!CellEdOn || !Running || me == null || entry >= CellEdEntries.Count)
                return;
            V2 to = new V2(Width / 2f, Height / 2f + 140f);
            if (entry >= 0)
            {
                var e = CellEdEntries[entry];
                to = new V2(e.X0 + e.Cells[0][0] * Expansion.GridCell + Expansion.GridCell / 2f, e.Y0 + e.Cells[0][1] * Expansion.GridCell + Expansion.GridCell / 2f);
            }
            to = PushOutOfProps(to, me.Def.BodyR);
            if (IsHost)
                MovePlayer(me, to);
            else
            {
                me.Pos = to;
                me.Disp = to;
            }
            Sounds.Add(Sfx.Blink);
        }

        /// Instead of waves: the between-waves state held for good, nobody hurt, nothing to pick, no enemies.
        void TickCellEd(float dt)
        {
            State = MatchState.Intermission;
            StateTimer = HangoutHold;
            Remaining = 0;
            HoldControls = false;  // (no countdown to wait for)
            ExpandOpen = false;
            foreach (var p in Players.Values)
            {
                p.Hp = p.MaxHp;
                p.Downed = false;
                p.InvulnT = System.Math.Max(p.InvulnT, 0.5f);  // (a room's traps can't hurt you here)
            }
            if (!IsHost)
                return;
            Orbs.Clear();
            foreach (var p in Players.Values)
            {
                p.Offer = null;
                p.PendingPicks = 0;
            }
        }
    }
}
