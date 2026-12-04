using System.Collections.Generic;

namespace Arena
{
    /// The Cell Editor mode (`GameMode.CellEditor`; dev builds only, the lobby's mode carousel offers it there): a Grid run whose map is
    /// every cell layout, piece shape and hand-made room laid out apart on one big floor (CellShowcase.cs), held between waves for good
    /// like the Hangout. Nothing spawns, nobody is hurt or levels up, nothing is saved or recorded. Walk out of the core through its
    /// open walls and into any room; the Cell Editor's THIS ROOM (`DevRoomHere`, LayoutTest.cs) opens the one you stand in, and the map
    /// is built again from the edited layouts as the editor closes (`CellEdRebuild`).
    public partial class Game
    {
        /// This run is the Cell Editor mode (the flag on `Msg.Start`, so every machine agrees).
        public bool CellEdOn;

        /// Host: the `Msg.Start` about to go out opens the Cell Editor mode (the lobby's mode).
        bool CellEdStart => session.PlayMode == GameMode.CellEditor && ResumeFrom == null && DrillStart < 0 && !HangoutStart;

        /// The rooms on the map, placed (labels: CellEditorModeUi.cs).
        public List<CellShowcase.Entry> CellEdEntries = new List<CellShowcase.Entry>();

        /// Host and clients, as the Start is read: take the mode's own setup over from the lobby's (no hunt), and build the map.
        void CellEdRead(bool on)
        {
            CellEdOn = on;
            CellEdEntries.Clear();
            if (!on)
                return;
            Hunt = null;
            HuntMapOn = false;
            BuildCellShowcase();
        }

        /// Every machine: the core and every showcase room, their cells' plans fixed, all in sight, the walls up.
        void BuildCellShowcase()
        {
            CellLayouts.ClearForced();
            CellEdEntries = CellShowcase.Plan();
            Expanded.Clear();
            Expanded.AddRange(CellShowcase.Rooms(CellEdEntries));
            Openings.Clear();
            Openings.AddRange(Expansion.GridCoreCuts());
            Links.Clear();
            Nodes.Clear();
            CellShowcase.Force(CellEdEntries);
            SettleRoomFog();  // (every room starts seen: RoomFog.cs)
            expWorld = null;
            LayoutAge = 0f;
            RoomsUp = true;
        }

        /// The map built again from the layouts as they are now (the Cell Editor's edits, new cells and rooms). Host: everyone gets the
        /// new room list; a guest's own edits stay on its own screen.
        public void CellEdRebuild()
        {
            if (!CellEdOn || !Running)
                return;
            BuildCellShowcase();
            if (IsHost)
                BroadcastExpansion();
            DoLog("cell editor: map rebuilt (" + CellEdEntries.Count + " rooms)");
        }

        /// Warp your player to a room on the map (`entry` in `CellEdEntries`; -1: the core): the middle of its first cell, kept clear
        /// by every layout. Your own game moves you (players move themselves); the host tells everyone.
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
