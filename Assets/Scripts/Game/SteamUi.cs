using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Steam in the app (SteamLine.cs): every frame's tick (the status friends see, letting them in, joining whoever's invitation you
    /// accepted) and the lobby's INVITE list, which takes the party cards' place while it's open. Preview: STEAM=1|off shot.sh x lobby.
    public partial class ArenaApp
    {
        bool steamOpen;       // the invite list is up (host, in the lobby)
        int steamPage;
        List<SteamFriend> steamFriends = new List<SteamFriend>();
        float steamListAt;
        readonly Dictionary<ulong, float> steamInvited = new Dictionary<ulong, float>();  // when each was last invited
        SteamFriend steamHost;  // the friend whose game you last joined (Id 0: none), for REJOIN
        const float SteamInviteShown = 10f;  // "INVITED" shows this long, then you can ask again
        const int SteamRows = 5;

        void TickSteam()
        {
            SteamLine.Step(steamOpen || session.Screen == AppScreen.Menu && menuJoinOpen);
            if (session.IsHost && session.Screen != AppScreen.Menu && !lab.Active)
                SteamLine.OpenRoom(session.HasRoom, session.AcceptWire);
            else
                SteamLine.CloseRoom();
            SteamLine.Say(lab.Active ? new Presence { Mood = "Winning", Text = "Boss Lab" } : Presence.Of(session));
            if (steamOpen && (!session.IsHost || session.Screen != AppScreen.Lobby || session.Lobby.Count >= Session.MaxPlayers))
                steamOpen = false;
            // An invitation waits while you pick a profile, or while a screen that borrows the session is up.
            if (SteamLine.Asked && !whoOpen && !profTr && !deskLoad && !deskEject && !lab.Active && !pacOpen && !LobbyLeaving)
                JoinSteam(SteamLine.TakeAsked());
        }

        void JoinSteam(SteamFriend f)
        {
            if (steamHost.Id == f.Id && !session.IsHost && (session.Connecting || session.Screen != AppScreen.Menu))
                return;  // (already there, or on the way)
            pauseMenuOpen = false;
            if (session.Screen == AppScreen.Game)
                game.Stop("quit");  // (its recording is saved, as when the game closes)
            session.Leave("");
            SaveMenuFields();
            ApplyDefaultFavorite();
            SetBay(BayPage.Join);  // the menu's Join page says how it's going, and why if it fails
            steamHost = f;
            var wire = SteamLine.Call(f.Id);
            if (wire == null)
                session.Status = "Steam couldn't connect to " + f.Name + ". Is Steam still running?";
            else
                session.JoinFriend(wire, f.Name, nameText, joinRole, weaponChoice, abilityChoice, kitChoice, Defs.MakeWild(wildSecond), ultChoice);
        }

        void OpenSteamInvite()
        {
            steamOpen = true;
            steamPage = 0;
            steamListAt = 0f;
        }

        /// The invite list, in the party cards' place: your online friends, those with the game open first; click one to invite them.
        void DrawSteamInvite(Rect r)
        {
            bool calm = fxReduced;
            if (Time.unscaledTime >= steamListAt && Event.current.type == EventType.Repaint)
            {
                steamListAt = Time.unscaledTime + 2f;
                if (SteamLine.Up)
                    steamFriends = SteamLine.Friends();
            }
            LobbyKit.Panel(r, false, false);
            CrtKit.Frame(r, 1f, CrtStyle.Ink.WithAlpha(0.6f));
            float x = r.x + 12f, w = r.width - 24f, y = r.y + 8f;
            LobbyKit.Heading(x, y, w - 34f, "Invite Steam friends", null, calm);
            if (DkKey(new Rect(r.xMax - 34f, r.y + 8f, 24f, 22f), "x", false, calm, size: 13, minSize: 9))
                steamOpen = false;
            y += 36f;
            if (!SteamLine.Up && !steamPreview)
            {
                Ui.Label(new Rect(x, y + 16f, w, 24f), "Steam isn't running.", 16, CrtStyle.Warn, TextAnchor.MiddleCenter, true);
                Ui.Label(new Rect(x, y + 46f, w, 54f), "Start it and your friends show up here.\nWithout Steam: the ! key up there has your addresses.", 12, CrtStyle.Dim, TextAnchor.UpperCenter, false, true);
                return;
            }
            Ui.Label(new Rect(x, y, w, 16f), "They need the game open, then accept in Steam's chat.", 12, CrtStyle.Dim, TextAnchor.MiddleLeft, true);
            y += 22f;
            if (steamFriends.Count == 0)
                Ui.Label(new Rect(x, y + 20f, w, 24f), "None of your Steam friends are online.", 14, CrtStyle.Warn, TextAnchor.MiddleCenter, true);
            int pages = Mathf.Max(1, (steamFriends.Count + SteamRows - 1) / SteamRows);
            steamPage = Mathf.Clamp(steamPage, 0, pages - 1);
            for (int i = 0; i < SteamRows && steamPage * SteamRows + i < steamFriends.Count; i++, y += 32f)
            {
                var f = steamFriends[steamPage * SteamRows + i];
                float at;
                bool sent = steamInvited.TryGetValue(f.Id, out at) && Time.unscaledTime - at < SteamInviteShown;
                var row = new Rect(x, y, w, 29f);
                Ui.Fill(row, CrtStyle.Ink.WithAlpha(f.Playing ? 0.07f : 0.03f));
                Ui.Fill(new Rect(row.x, row.y, 2f, row.height), (f.Playing ? CrtStyle.Gold : CrtStyle.Ink).WithAlpha(f.Playing ? 0.9f : 0.3f));
                float nameW = w - 100f - (f.Playing ? 66f : 0f);
                DrawOneLine(new Rect(row.x + 10f, row.y, nameW, row.height), f.Name, 14, 10, f.Playing ? CrtStyle.BrightText : CrtStyle.Text, false);
                if (f.Playing)
                    Ui.Label(new Rect(row.xMax - 156f, row.y, 60f, row.height), "IN GAME", 10, CrtStyle.Gold, TextAnchor.MiddleRight, true);
                if (DkKey(new Rect(row.xMax - 90f, row.y + 3f, 86f, 24f), sent ? "INVITED" : "INVITE", sent, calm, size: 12, minSize: 9) && !sent && SteamLine.Invite(f.Id))
                    steamInvited[f.Id] = Time.unscaledTime;
            }
            if (pages < 2)
                return;
            float fy = r.yMax - 32f;
            if (DkKey(new Rect(x, fy, 60f, 24f), "<", false, calm, size: 13))
                steamPage = (steamPage + pages - 1) % pages;
            if (DkKey(new Rect(x + w - 60f, fy, 60f, 24f), ">", false, calm, size: 13))
                steamPage = (steamPage + 1) % pages;
            Ui.Label(new Rect(x + 60f, fy, w - 120f, 24f), (steamPage + 1) + " / " + pages, 12, CrtStyle.Dim, TextAnchor.MiddleCenter, true);
        }

#pragma warning disable 0649  // (only Tools/Preview sets it: a made-up friends list, with no Steam)
        bool steamPreview;
#pragma warning restore 0649
    }
}
