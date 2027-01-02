using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace Arena
{
    /// Rejoining a run in progress: a guest whose link drops keeps their seat. The host moves their character out of the
    /// run (Game.Away, their lobby entry in Session.AwayEntries) and, when a Hello with the same name comes in, gives the
    /// new connection the old player id (NetPeer.Rebind) so every owner, slot and list keyed by it is theirs again, puts the
    /// character back beside a teammate, and sends the whole match (Msg.Rejoin: RunSnapshot.Capture's bytes). The guest's
    /// game loads it (RunSnapshot.Restore), keeping its own machine-local fields (RejoinKeeps), and plays on as a client.
    /// A same-name Hello while the old link is still open but silent (died quietly, not timed out yet) counts as a rejoin too.
    /// Saves keep away seats (RunSaves.cs SaveRun), so a run saved while someone is away still has them. Test suite `rejoin`.
    public partial class Session
    {
        /// Host: the lobby entries of players who dropped out of the run in progress, by player id (their seat waits).
        public readonly Dictionary<int, LobbyEntry> AwayEntries = new Dictionary<int, LobbyEntry>();

        /// Host: a link this quiet whose name says Hello again is taken as dead (its owner is reconnecting).
        public const double QuietGone = 3.0;

        /// Host: a connection closed (or timed out). In a run its player's seat is held for them (Game.Away).
        void PeerGone(int peer)
        {
            LobbyEntry e;
            if (Game.InRun && Game.Players.ContainsKey(peer) && Lobby.TryGetValue(peer, out e))
                AwayEntries[peer] = e;
            Lobby.Remove(peer);
            ForgetPeer(peer);  // (a new connection can get this id again: it mustn't inherit the old one's ping or cooldowns)
            Game.OnPeerLeft(peer);
            BroadcastLobby();
        }

        /// Host, a Hello during a run: if `name` has a seat waiting (or is in the run on a link gone quiet), the new
        /// connection takes it back and gets the whole match. False: no seat for that name (the Hello is turned away).
        bool TryRejoin(int peer, string name)
        {
            int seat = Game.AwaySeat(name);
            if (seat < 0)
            {
                foreach (var p in Game.Players.Values)
                    if (p.Id != MyId && p.Id != peer && string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase) && Net.SilentFor(p.Id) >= QuietGone)
                    {
                        seat = p.Id;
                        break;
                    }
                if (seat < 0)
                    return false;
                PeerGone(seat);  // its old link died quietly (Rebind below hangs it up)
                if (Game.AwaySeat(name) != seat)
                    return false;
            }
            if (!Net.Rebind(peer, seat))
                return false;
            ForgetPeer(peer);
            LobbyEntry e;
            if (!AwayEntries.TryGetValue(seat, out e))
            {
                var p = Game.Away[seat];
                e = new LobbyEntry { Name = p.Name, Role = p.Role, Kit = p.Kit, Ult = p.UltPick };
            }
            AwayEntries.Remove(seat);
            e.Id = seat;
            e.Ready = true;
            Lobby[seat] = e;
            Net.Greet(seat);  // (NetPeer: no more join timeout)
            Game.HostRejoin(seat);
            var w = Proto.Begin(Msg.Welcome);
            w.Write(seat);
            Net.Send(seat, Proto.End(w));
            BroadcastLobby();
            var data = RunSnapshot.Capture(Game, "rejoin");
            var j = Proto.Begin(Msg.Rejoin);
            j.Write(data.Length);
            j.Write(data);
            Net.Send(seat, Proto.End(j));
            return true;
        }

        /// A client: the host put us back in the run we dropped out of.
        void ClientRejoin(BinaryReader r)
        {
            int n = r.ReadInt32();
            if (n < 0)
                throw new InvalidDataException("bad rejoin length");
            var data = r.ReadBytes(n);
            if (data.Length != n)
                throw new EndOfStreamException();
            ApplyMatchSetup();
            string err = Game.ReadRejoin(data);
            if (err != null)
            {
                Leave("Couldn't take your place back in the run: " + err);
                return;
            }
            Resume = null;
        }
    }

    public partial class Game
    {
        /// Players who dropped out of the run in progress, by id; their seat waits for them to join again. The host holds
        /// them (HoldSeat); a client sets them aside when the snapshots stop naming them and takes them back when they do
        /// again (GameNet.cs SetAsideUnseen / TakeBack), so every guest sees a rejoined teammate, not just the host.
        public readonly Dictionary<int, Player> Away = new Dictionary<int, Player>();

        /// Host, a checkpoint retry: the lobby entries (with their seats) of players away at the wipe. HostStart starts them
        /// in the run and puts them straight back in Away, so their seat stays theirs and they can rejoin (Session.RetryRun).
        internal readonly List<LobbyEntry> RetryAway = new List<LobbyEntry>();

        /// Host: the away seat of the player with this name, or -1.
        public int AwaySeat(string name)
        {
            foreach (var kv in Away)
                if (string.Equals(kv.Value.Name, name, StringComparison.OrdinalIgnoreCase))
                    return kv.Key;
            return -1;
        }

        /// Everyone with a seat in the run: the players in it, then those away (a save keeps both).
        IEnumerable<Player> SeatedPlayers()
        {
            foreach (var p in Players.Values)
                yield return p;
            foreach (var p in Away.Values)
                yield return p;
        }

        /// Host (OnPeerLeft): a player's link dropped mid-run: keep their character to give back.
        void HoldSeat(int id)
        {
            Player p;
            if (IsHost && InRun && Players.TryGetValue(id, out p))
                Away[id] = p;
        }

        /// Host: an away player is back: their character returns beside a teammate still standing.
        internal void HostRejoin(int id)
        {
            Player p;
            if (!Away.TryGetValue(id, out p))
                return;
            Away.Remove(id);
            foreach (var q in Players.Values)
                if (!q.Downed)
                {
                    p.Pos = ClampToArena(q.Pos + new V2(50f, 0f), 20f);
                    break;
                }
            p.Disp = p.Pos;
            Players[id] = p;
            lastDowned[id] = p.Downed;
            lastLevel[id] = p.Level;
            ForgetSentCoins();  // (the next snapshot carries every coin)
        }

        /// A client: load the match the host sent (Msg.Rejoin) and play on in it. Null when it worked, else what went wrong.
        internal string ReadRejoin(byte[] data)
        {
            Stop();
            string notes;
            string err = RunSnapshot.Restore(this, data, out notes, RejoinKeeps);
            if (err != null)
                return err;
            Away.Clear();  // (the host's list, in the match we just loaded)
            if (!HangoutOn)
                session.Screen = AppScreen.Game;
            DoLog("rejoined the run with " + Players.Count + " player(s)" + (notes.Length > 0 ? " (" + notes + ")" : ""));
            return null;
        }

        /// Fields a rejoining guest keeps from its own fresh game instead of the host's: what's local to each machine (its
        /// own cooldown mirrors, what it has already shown, bots, keys held, toasts, the lag chart, the tutorial, the profile).
        static bool RejoinKeeps(FieldInfo f)
        {
            string n = f.Name;
            if (n.StartsWith("bot", StringComparison.OrdinalIgnoreCase) || n.StartsWith("lag", StringComparison.OrdinalIgnoreCase))
                return true;
            if (n.EndsWith("LocalCd") || n.EndsWith("Seen") || n.EndsWith("Sent") || n.EndsWith("Toasts"))
                return true;
            if (f.FieldType == typeof(Profile) || f.FieldType == typeof(Tutorial))
                return true;
            switch (n)
            {
                case "abilityWasDown":
                case "heldScratch":
                case "steerKeys":
                case "horsePressT":
                case "blastPresses":
                case "lastMyHp":
                case "metSlot":
                case "metT":
                case "trapClockOffset":
                    return true;
            }
            return false;
        }
    }
}
