using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Steamworks;
using UnityEngine;

namespace Arena
{
    /// A friend on Steam who can be invited.
    public struct SteamFriend
    {
        public ulong Id;
        public string Name;
        public bool Playing;  // they have this game open (or, on Valve's test app, another game on it)
    }

    /// Playing with Steam friends (from the 1v1 Arena): who's online, inviting them, the line to them (a NetWire, NetPeer does the rest) and the
    /// status they see. Steam finds the way between two machines, directly or over Valve's relays: no address, no port to forward.
    /// Without Steam running everything here does nothing and the rest of the game works as ever. Main thread only.
    public static class SteamLine
    {
        /// Valve's free test app, Spacewar: for trying things out, not for releasing a game. The game's own id goes here (and in steam_appid.txt).
        const uint App = 480;

        const string JoinWord = "+vectorsector ";  // starts our invitations: the test app is shared with other games
        const float TryEvery = 3f;
        const int SendRate = 1024 * 1024;  // bytes a second: Steam keeps to this, and doesn't measure what a link can take

        static bool up, broken;  // broken: the library is missing or doesn't fit, no use in trying again
        static float tryAt;
        static readonly Dictionary<uint, Wire> wires = new Dictionary<uint, Wire>();
        static readonly List<IDisposable> listening = new List<IDisposable>();
        static HSteamListenSocket door = HSteamListenSocket.Invalid;
        static Action<NetWire> letIn;
        static SteamFriend? asked;
        static float hungUpAt = -99f;

        /// Steam is running and knows us.
        public static bool Up => up;

        /// Every frame. wanted: the player is looking at something that needs Steam, so keep trying if it wasn't running.
        public static void Step(bool wanted)
        {
            if (!up && !broken && (tryAt == 0f || wanted && Time.unscaledTime >= tryAt))
                Begin();
            if (up)
                SteamAPI.RunCallbacks();
        }

        static void Begin()
        {
            tryAt = Time.unscaledTime + TryEvery;
            try
            {
                // What a game that Steam didn't start itself goes by.
                Environment.SetEnvironmentVariable("SteamAppId", App.ToString());
                Environment.SetEnvironmentVariable("SteamGameId", App.ToString());
                string why;
                if (SteamAPI.InitEx(out why) != ESteamAPIInitResult.k_ESteamAPIInitResult_OK)
                    return;
                up = true;
                listening.Add(Callback<SteamNetConnectionStatusChangedCallback_t>.Create(Changed));
                listening.Add(Callback<GameRichPresenceJoinRequested_t>.Create(e => Ask(e.m_rgchConnect)));
                // Straight to a friend's machine where that works (it shows them our address, as any direct link does), else over Valve's relays.
                Set(ESteamNetworkingConfigValue.k_ESteamNetworkingConfig_P2P_Transport_ICE_Enable, Constants.k_nSteamNetworkingConfig_P2P_Transport_ICE_Enable_All);
                Set(ESteamNetworkingConfigValue.k_ESteamNetworkingConfig_SendRateMax, SendRate);
                Set(ESteamNetworkingConfigValue.k_ESteamNetworkingConfig_SendRateMin, SendRate);
                SteamNetworkingUtils.InitRelayNetworkAccess();  // takes a few seconds, so not only when somebody joins
            }
            catch (Exception e)
            {
                Debug.LogWarning("Arena: no playing over Steam: " + e.Message);
                Stop();
                broken = true;
            }
        }

        static void Set(ESteamNetworkingConfigValue what, int value)
        {
            var pinned = GCHandle.Alloc(value, GCHandleType.Pinned);
            try
            {
                SteamNetworkingUtils.SetConfigValue(what, ESteamNetworkingConfigScope.k_ESteamNetworkingConfig_Global, IntPtr.Zero,
                    ESteamNetworkingConfigDataType.k_ESteamNetworkingConfig_Int32, pinned.AddrOfPinnedObject());
            }
            finally
            {
                pinned.Free();
            }
        }

        /// When the game closes (in the editor: every time Play ends), after the session has left.
        public static void Stop()
        {
            if (up)
            {
                CloseRoom();
                if (Time.unscaledTime - hungUpAt < 1f)
                    System.Threading.Thread.Sleep(150);  // (a Goodbye just sent still gets out)
                foreach (var l in listening)
                    l.Dispose();
                up = false;  // from here on the wires count as gone
                SteamAPI.Shutdown();
            }
            up = broken = false;
            listening.Clear();
            wires.Clear();
            asked = null;
            shownText = shownMood = shownConnect = null;
            tryAt = 0f;
        }

        // --- Friends ------------------------------------------------------------------------------------------------------------

        /// Those online, the ones with the game open first.
        public static List<SteamFriend> Friends()
        {
            var all = new List<SteamFriend>();
            if (!up)
                return all;
            for (int i = 0, n = SteamFriends.GetFriendCount(EFriendFlags.k_EFriendFlagImmediate); i < n; i++)
            {
                var id = SteamFriends.GetFriendByIndex(i, EFriendFlags.k_EFriendFlagImmediate);
                if (SteamFriends.GetFriendPersonaState(id) == EPersonaState.k_EPersonaStateOffline)
                    continue;
                FriendGameInfo_t playing;
                all.Add(new SteamFriend { Id = id.m_SteamID, Name = SteamFriends.GetFriendPersonaName(id),
                    Playing = SteamFriends.GetFriendGamePlayed(id, out playing) && playing.m_gameID.AppID().m_AppId == App });
            }
            all.Sort((a, b) => a.Playing != b.Playing ? (a.Playing ? -1 : 1) : string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
            return all;
        }

        static bool IsFriend(CSteamID id) => SteamFriends.HasFriend(id, EFriendFlags.k_EFriendFlagImmediate);

        /// Invite them to our lobby. False if Steam couldn't send it.
        public static bool Invite(ulong friend) => up && SteamFriends.InviteUserToGame(new CSteamID(friend), JoinWord + SteamUser.GetSteamID().m_SteamID);

        /// An invitation was accepted, or Join Game pressed in Steam's friends list: whose game. Kept until TakeAsked.
        public static bool Asked => asked != null;

        public static SteamFriend TakeAsked()
        {
            var a = asked ?? default(SteamFriend);
            asked = null;
            return a;
        }

        static void Ask(string words)
        {
            ulong owner;
            if (words == null || !words.StartsWith(JoinWord, StringComparison.Ordinal) || !ulong.TryParse(words.Substring(JoinWord.Length).Trim(), out owner))
                return;
            var id = new CSteamID(owner);
            if (id != SteamUser.GetSteamID() && IsFriend(id))
                asked = new SteamFriend { Id = owner, Name = SteamFriends.GetFriendPersonaName(id) };
        }

        // --- Hosting ------------------------------------------------------------------------------------------------------------

        static string shownConnect;

        /// Every frame while hosting: friends (and only they) may come in. room: there's a seat, so Steam offers them Join Game.
        public static void OpenRoom(bool room, Action<NetWire> letIn)
        {
            if (!up)
                return;
            SteamLine.letIn = letIn;
            if (door == HSteamListenSocket.Invalid)
                door = SteamNetworkingSockets.CreateListenSocketP2P(0, 0, null);
            ShowConnect(room ? JoinWord + SteamUser.GetSteamID().m_SteamID : null);
        }

        public static void CloseRoom()
        {
            letIn = null;
            if (!up)
                return;
            if (door != HSteamListenSocket.Invalid)
                SteamNetworkingSockets.CloseListenSocket(door);
            door = HSteamListenSocket.Invalid;
            ShowConnect(null);
        }

        static void ShowConnect(string words)
        {
            if (words != shownConnect && SteamFriends.SetRichPresence("connect", words))
                shownConnect = words;
        }

        // --- The status friends see ---------------------------------------------------------------------------------------------

        static string shownText, shownMood;

        /// Every frame: the mode and wave (Core/Presence.cs). "status" is what friends read in View Game Info. The friends list itself only shows
        /// texts uploaded for the app, so on the test app the line borrows Spacewar's own ("Winning: %score%"), with ours as its score.
        /// With an app id of our own: upload a token "#Playing" "%text%" and set steam_display to it instead.
        public static void Say(Presence p)
        {
            if (!up || p.Full == shownText && p.Mood == shownMood)
                return;
            shownText = p.Full;
            shownMood = p.Mood;
            SteamFriends.SetRichPresence("status", p.Full);
            SteamFriends.SetRichPresence("gamestatus", p.Mood);
            SteamFriends.SetRichPresence("score", p.Text);
            SteamFriends.SetRichPresence("steam_display", p.Text != null ? "#StatusWithScore" : "#StatusWithoutScore");
        }

        // --- The wires ----------------------------------------------------------------------------------------------------------

        /// Start connecting to a friend who is hosting. Null if Steam can't.
        public static NetWire Call(ulong friend)
        {
            if (!up)
                return null;
            var who = new SteamNetworkingIdentity();
            who.SetSteamID(new CSteamID(friend));
            var number = SteamNetworkingSockets.ConnectP2P(ref who, 0, 0, null);
            return number == HSteamNetConnection.Invalid ? null : wires[number.m_HSteamNetConnection] = new Wire(number);
        }

        /// Steam tells how a connection is getting on (from RunCallbacks).
        static void Changed(SteamNetConnectionStatusChangedCallback_t e)
        {
            Wire wire;
            wires.TryGetValue(e.m_hConn.m_HSteamNetConnection, out wire);
            switch (e.m_info.m_eState)
            {
                case ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_Connecting:
                    if (wire != null || e.m_info.m_hListenSocket == HSteamListenSocket.Invalid)
                        return;  // (it's us who are calling)
                    if (letIn == null || !IsFriend(e.m_info.m_identityRemote.GetSteamID()) || SteamNetworkingSockets.AcceptConnection(e.m_hConn) != EResult.k_EResultOK)
                        SteamNetworkingSockets.CloseConnection(e.m_hConn, 0, null, false);
                    else
                        wires[e.m_hConn.m_HSteamNetConnection] = new Wire(e.m_hConn) { Guest = true };
                    break;
                case ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_Connected:
                    if (wire == null || wire.Now != NetWire.Stage.Connecting)
                        return;
                    wire.Now = NetWire.Stage.Open;
                    if (!wire.Guest)
                        return;
                    if (letIn != null)
                        letIn(wire);
                    else
                        wire.Close();  // (we stopped hosting meanwhile)
                    break;
                case ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_ClosedByPeer:
                case ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_ProblemDetectedLocally:
                    if (wire == null)
                        return;
                    bool nobodyHasIt = wire.Guest && wire.Now == NetWire.Stage.Connecting;
                    wire.Now = NetWire.Stage.Gone;  // whoever has it reads the rest, then closes it
                    if (nobodyHasIt)
                        wire.Close();
                    break;
            }
        }

        /// One of Steam's connections.
        sealed class Wire : NetWire
        {
            readonly HSteamNetConnection number;
            public Stage Now = Stage.Connecting;
            public bool Guest;  // they called us
            bool closed;
            readonly IntPtr[] next = new IntPtr[1];

            public Wire(HSteamNetConnection number)
            {
                this.number = number;
            }

            bool Live => up && !closed;

            public override Stage State => Live ? Now : Stage.Gone;

            public override int UnderWay
            {
                get
                {
                    var s = new SteamNetConnectionRealTimeStatus_t();
                    var lane = new SteamNetConnectionRealTimeLaneStatus_t();
                    return Live && SteamNetworkingSockets.GetConnectionRealTimeStatus(number, ref s, 0, ref lane) == EResult.k_EResultOK
                        ? s.m_cbPendingReliable + s.m_cbSentUnackedReliable : 0;
                }
            }

            public override bool Put(byte[] data, int count)
            {
                if (!Live)
                    return false;
                var pinned = GCHandle.Alloc(data, GCHandleType.Pinned);
                try
                {
                    long id;
                    return SteamNetworkingSockets.SendMessageToConnection(number, pinned.AddrOfPinnedObject(), (uint)count,
                        Constants.k_nSteamNetworkingSend_ReliableNoNagle, out id) == EResult.k_EResultOK;
                }
                finally
                {
                    pinned.Free();
                }
            }

            public override byte[] Take()
            {
                if (!Live || SteamNetworkingSockets.ReceiveMessagesOnConnection(number, next, 1) != 1)
                    return null;
                var message = SteamNetworkingMessage_t.FromIntPtr(next[0]);
                var data = new byte[message.m_cbSize];
                Marshal.Copy(message.m_pData, data, 0, data.Length);
                SteamNetworkingMessage_t.Release(next[0]);
                return data;
            }

            public override void Close()
            {
                if (!Live)
                    return;
                closed = true;
                hungUpAt = Time.unscaledTime;
                wires.Remove(number.m_HSteamNetConnection);
                SteamNetworkingSockets.CloseConnection(number, 0, null, true);  // true: what we've sent still arrives
            }
        }
    }
}
