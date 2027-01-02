using System.Collections.Generic;

namespace Arena
{
    /// The F1 dock's room tools (Game/DevRoomsUi.cs): put any piece card straight into a player's hand, and FORCE OPEN the Expanding
    /// map's shut rooms (mystery doors opened free, arriving rooms unsealed now, mini-boss duels ended with the door open). Host only, in
    /// an Expanding run; each marks the run as a dev run.
    public partial class Game
    {
        /// Every card the dock offers: each shape (its modifiers set by the dock) and each service card.
        public static readonly PieceShape[] DevCardShapes =
            { PieceShape.Mono, PieceShape.Domino, PieceShape.TriI, PieceShape.TriL, PieceShape.TetI, PieceShape.TetO, PieceShape.TetT, PieceShape.TetS, PieceShape.TetL };

        /// Dev: this card goes into the player's hand (false when it's full, the run isn't Expanding or the card isn't one a Grid run plays).
        public bool DevGiveCard(int id, PieceCard card)
        {
            Player p;
            if (!IsHost || State == MatchState.Idle || !ExpandingOn || !Expansion.IsGridPieceCard(card) || !Players.TryGetValue(id, out p)
                || HandCount(p) >= Expansion.HandMax)
                return false;
            if (!GiveCard(p, card, "dev"))
                return false;
            BroadcastFx(FxKind.Ring, p.Pos, Rgba.Gold, 70f, 0.4f, Sfx.Pick);
            DevUsed(p.Name + ": given a " + Expansion.CardName(card) + " card");
            SendSnapshot();
            return true;
        }

        /// Dev: empty this player's hand.
        public bool DevClearHand(int id)
        {
            Player p;
            if (!IsHost || State == MatchState.Idle || !Players.TryGetValue(id, out p) || HandCount(p) == 0)
                return false;
            for (int i = 0; i < p.Hand.Length; i++)
                p.Hand[i] = (int)PieceCard.None;
            DevUsed(p.Name + ": hand emptied");
            SendSnapshot();
            return true;
        }

        /// How many mini-boss duels are on now (their rooms locked; every game).
        public int DevDuelsOn()
        {
            int n = 0;
            if (ExpandingOn && RoomsOn)
                for (int i = 1; i < CurrentWorld.Areas.Length; i++)
                    if (DuelBoss(i) != null)
                        n++;
            return n;
        }

        /// How many rooms are still sealed till the wave starts (every game).
        public int DevArrivingCount()
        {
            int n = 0;
            foreach (var q in Expanded)
                if (q.Arriving)
                    n++;
            return n;
        }

        /// Dev: open every mystery door for free, as this player (its room rolled as usual; owned by them). Opened in the break the rooms
        /// arrive sealed like a bought one, so FORCE OPEN unseals them after. Returns how many opened.
        public int DevOpenMysteryDoors(int id)
        {
            Player p;
            if (!IsHost || State == MatchState.Idle || !ExpandingOn || !Players.TryGetValue(id, out p))
                return 0;
            int opened = 0;
            while (MysteryDoors.Count > 0)
            {
                int before = MysteryDoors.Count;
                if (OpenMysteryDoor(p, 0, true))
                    opened++;
                if (MysteryDoors.Count >= before)
                    break;  // (refused and still there: mid-wave with the rooms down)
            }
            if (opened > 0)
            {
                DevUsed(p.Name + ": forced open " + opened + " mystery door" + (opened == 1 ? "" : "s"));
                SendSnapshot();
            }
            return opened;
        }

        /// Dev: unseal every arriving room now. In the break their sleepers stay asleep (they wake when seen); in a wave they come out.
        public int DevOpenArriving()
        {
            if (!IsHost || State == MatchState.Idle || !ExpandingOn)
                return 0;
            int n = DevArrivingCount();
            if (n == 0)
                return 0;
            OpenArrivingRooms(State != MatchState.Fighting);
            DevUsed("forced open " + n + " arriving room" + (n == 1 ? "" : "s"));
            SendSnapshot();
            return n;
        }

        /// Dev: end every mini-boss duel now: the mini-boss and its men go and the door opens; whoever is inside stays put, and the room
        /// wakes no new mini-boss till they have all left it.
        public int DevEndDuels()
        {
            if (!IsHost || State == MatchState.Idle)
                return 0;
            int n = DevDuelsOn();
            if (n == 0)
                return 0;
            for (int i = 1; i < CurrentWorld.Areas.Length; i++)
                if (DuelBoss(i) != null)
                    devQuietDuels.Add(i);
            CloseDuels(false);
            foreach (var e in new List<Enemy>(Enemies.Values))  // (a duel woken without the host's note, e.g. an old save's: its mini-boss too)
                if (FactionMinis.Duels(e.Type) && e.Hp > 0f && IsDuelRoom(CurrentWorld.AreaAt(e.Pos)))
                    Enemies.Remove(e.Id);
            DevUsed("forced open " + n + " duel room" + (n == 1 ? "" : "s"));
            SendSnapshot();
            return n;
        }

        /// Host: duel rooms forced open with someone inside, which wake no mini-boss again till everyone has left them.
        readonly HashSet<int> devQuietDuels = new HashSet<int>();

        /// Room `i` came off the map (FieldHospital.cs RoomRemovedAt): its area goes and the later areas move down one (area 0 is the hub).
        void DevQuietRoomRemoved(int i)
        {
            if (devQuietDuels.Count == 0)
                return;
            int gone = i + 1;
            var kept = new List<int>();
            foreach (int a in devQuietDuels)
                if (a != gone)
                    kept.Add(a > gone ? a - 1 : a);
            devQuietDuels.Clear();
            foreach (int a in kept)
                devQuietDuels.Add(a);
        }

        /// How many duel rooms are kept quiet after a forced open (tests).
        public int DevQuietDuelCount => devQuietDuels.Count;

        /// Host, from TickDuelRooms: is this duel room still quiet after a forced open (someone still inside)? Clears it once empty.
        bool DevQuietDuel(int area)
        {
            if (!devQuietDuels.Contains(area))
                return false;
            var a = CurrentWorld.Areas[area];
            foreach (var p in Players.Values)
                if (a.Contains(p.Pos))
                    return true;
            devQuietDuels.Remove(area);
            return false;
        }

        /// Dev: FORCE OPEN: every mystery door, then every sealed room (the doors' own included), then every duel. Returns how many in all.
        public int DevForceOpen(int id) => DevOpenMysteryDoors(id) + DevOpenArriving() + DevEndDuels();
    }
}
