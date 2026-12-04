using UnityEngine;

namespace Arena
{
    /// The Game Mode screen: the mode carousel and the mode's own page (Quick Play, Campaign, Boss Hunt,
    /// Survival, Training) on a full screen of their own, so they never share the big screen with the loadout. It's a view inside the lobby
    /// (the party, readiness and connection stay as they are): the host lands on it when a lobby opens, CHANGE on the lobby's mode
    /// card comes back to it (VIEW for guests), and TO THE LOBBY (or Back and Esc, except on the screen New run opened, where they leave to the main menu) go back to the lobby. Open while `lobbyTab` is one of
    /// the mode tabs (IsModeTab). Preview: `LOBBYTAB=8 shot.sh x lobby` (Quick Play; 4 Boss Hunt with HUNT=1).
    public partial class ArenaApp
    {
        /// The mode screen's pages (the old lobby tabs of each mode).
        static bool IsModeTab(int tab) => tab == 4 || tab == QuickTab || tab == SurvivalTab || tab == CampaignTab || tab == TrainingTab || tab == CellEdTab;

        /// The page the session's mode opens on.
        int ModeTabNow()
        {
            if (session.HuntMode) return 4;
            if (session.SurvivalMode) return SurvivalTab;
            if (session.QuickMode) return QuickTab;
            if (session.TrainingMode) return TrainingTab;
            if (session.PlayMode == GameMode.CellEditor) return CellEdTab;
            return CampaignTab;
        }

        /// True while the lobby shows the mode screen.
        bool OnModeScreen => session.Resume == null && IsModeTab(lobbyTab);

        /// The lobby's grey screen colour (CrtStyle.Accent), so the CRT colour setting never reaches it: on the Game Mode screen the mode's
        /// (its header, keys, text, lines and corners), in the lobby the shown role's, eased as it changes (LobbyKit.WashTo).
        Color? LobbyAccent()
        {
            if (session == null)
                return null;
            return OnModeScreen ? ModeColor() : LobbyKit.WashCol;
        }

        /// The session's mode in its page's colour.
        Color ModeColor() => ModeColor(session.Mode);

        /// A mode in its Game Mode page's colour (the in-run screens use the run's: BreakLook.cs).
        static Color ModeColor(GameMode mode)
        {
            switch (mode)
            {
                case GameMode.Quick: return QuickColor;  // each page's own colour (QuickPlayUi.cs, CampaignUi.cs, ...)
                case GameMode.Hunt: return HuntColor;
                case GameMode.Survival: return SurvivalColor;
                case GameMode.Training: return TrainColor;
                case GameMode.CellEditor: return CellEdColor;
                default: return CampaignColor;
            }
        }

        /// The lobby's mode card (left column, where the carousel was): the mode's name in its colour, its line, and CHANGE (the host)
        /// or VIEW (a guest), which opens the mode screen.
        void DrawModeCard(Rect r, float t)
        {
            bool calm = fxReduced;
            int m = (int)session.Mode;
            Color acc = ModeColor();  // (the mode's colour, whatever the role's)
            DkSub(r, acc.WithAlpha(0.07f));
            CrtKit.Frame(r, 1f, acc.WithAlpha(0.55f));
            Ui.Fill(new Rect(r.x, r.y, 3f, r.height), acc);
            const float keyW = 104f;
            float tw = r.width - keyW - 30f;
            LobbyKit.Spaced(new Rect(r.x + 14f, r.y + 5f, 80f, 12f), "MODE", 9, acc.WithAlpha(0.6f), TextAnchor.MiddleLeft, 1.3f);
            LobbyKit.Fit(new Rect(r.x + 14f, r.y + 15f, tw, 22f), ModeTitle(m), 18, 12, acc, TextAnchor.MiddleLeft, calm);
            Ui.Label(new Rect(r.x + 14f, r.y + 35f, tw, 14f), LobbyKit.Truncate(ModeSub(m).ToUpperInvariant(), 9, tw), 9, acc.WithAlpha(0.6f), TextAnchor.MiddleLeft, true);
            var key = new Rect(r.xMax - keyW - 10f, r.y + 12f, keyW, 28f);
            LobbyGlowBox(key);
            if (DkKey(key, session.IsHost ? "CHANGE" : "VIEW", false, calm, size: 13, minSize: 10, accent: acc))
            {
                lobbyTab = ModeTabNow();
                modeScreenFirst = false;  // opened from the lobby: Back returns to it
                CloseFavorites();
            }
        }

        /// GAME MODE, where the lobby's title sits (the menu's entrance flies VECTOR SECTOR: ARENA into it, LobbyEnter.cs). `a` fades it.
        void DrawModeScreenTitle(Rect r, float a) =>
            LobbyKit.Spaced(new Rect(r.x, r.y, 300f, r.height), "GAME MODE", 16, (CrtStyle.Accent ?? CrtStyle.TitleInk).WithAlpha(a), TextAnchor.MiddleLeft, 4.8f);

        /// The mode screen itself (drawn by DrawLobbyContent in place of the lobby).
        static readonly int MockBg = int.Parse(System.Environment.GetEnvironmentVariable("MODEBG") ?? "0");
        void DrawModeScreen(float t)
        {
            bool calm = fxReduced;
            int m = (int)session.Mode;
            Color acc = CrtStyle.Accent ?? ModeAccent(m) ?? CrtStyle.Ink;
            if (MockBg > 0)  // MOCKUP (not for commit)
                DrawSynthScene(t, Event.current.type == EventType.Repaint, MockBg == 2 ? acc : new Color(0.32f, 0.78f, 1f), CrtStyle.Ink);
            // The header's splash of the mode's colour: a soft glow from the top and a faint rule under it.
            if (Event.current.type == EventType.Repaint)
            {
                Ui.RadialGlow(new Rect(W * 0.5f - 600f, -130f, 1200f, 260f), acc.WithAlpha(0.38f));
                Ui.RadialGlow(new Rect(-200f, -60f, 520f, 150f), acc.WithAlpha(0.14f));
                Ui.RadialGlow(new Rect(W - 320f, -60f, 520f, 150f), acc.WithAlpha(0.14f));
                float ry = ModePageTop - 12f;
                for (int i = 0; i < 12; i++)  // the rule fades out toward both ends
                {
                    float k = 1f - Mathf.Abs(i - 5.5f) / 6f;
                    Ui.Fill(new Rect(PartyX + (W - 2f * PartyX) * i / 12f, ry, (W - 2f * PartyX) / 12f + 1f, 1f), acc.WithAlpha(0.35f * k));
                }
            }
            // Header: Back (to the main menu on the screen New run opened, else to the lobby), the title, the carousel in the middle.
            var back = new Rect(PartyX, LobbyHeadY, LobbyHeadKey, LobbyHeadKey);
            LobbyGlowBox(back);
            if (DkKey(back, "", false, calm, PixelArt.Get("ui_back"), size: 22))
                ModeScreenBack();  // (ModeBlink.cs)
            DrawModeScreenTitle(LobbyTitleRect, 1f);
            DrawModeSwitch(new Rect(W / 2f - 260f, 24f, 520f, 52f), t);
            // Back to the lobby at the right end, with who's in it (the lobby is still open behind this).
            int ready = 0;
            foreach (var e in session.Lobby.Values)
                if (e.Ready)
                    ready++;
            var go = new Rect(W - PartyX - 280f, LobbyHeadY - 4f, 280f, 48f);
            if (session.TrainingMode)
                DrawTrainingStartKey(go);  // Training starts a drill here instead (TrainingUi.cs)
            else
            {
                LobbyGlowBox(go);
                if (DkKey(go, "TO THE LOBBY  >", true, calm, size: 18, minSize: 13, accent: acc,
                        sub: "PARTY " + session.Lobby.Count + "/" + Session.MaxPlayers + "  ·  " + ready + " READY"))
                    LeaveModeScreen();
            }

            // The mode's page.
            var page = new Rect(PartyX, ModePageTop, W - 2f * PartyX, ModePageBottom - ModePageTop);
            if (lobbyTab == TrainingTab && session.TrainingMode)
                DrawTrainingTab(page, t);  // TrainingUi.cs
            else if (lobbyTab == 4 && session.HuntMode)
                DrawHuntPicker(page, t);  // HuntUi.cs
            else if (lobbyTab == QuickTab && session.QuickMode)
                DrawQuickPlayTab(page, t);  // QuickPlayUi.cs
            else if (lobbyTab == CampaignTab)
                DrawCampaignTab(page, t);  // CampaignUi.cs
            else if (lobbyTab == SurvivalTab && session.SurvivalMode)
                DrawSurvivalTab(page, t);  // SurvivalUi.cs
            else if (lobbyTab == CellEdTab && session.PlayMode == GameMode.CellEditor)
                DrawCellEdTab(page, t);  // CellEditorModeUi.cs
            LobbyGlowBox(page);

        }
    }
}
