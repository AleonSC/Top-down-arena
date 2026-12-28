using System;
using UnityEngine;

namespace Arena
{
    /// The lobby: the mode card, the party with each player's character drawn live, and your loadout with a
    /// big preview of your character.
    public partial class ArenaApp
    {
        
        int lobbyTab;              // 0 = your loadout (its own key), 1 = unused (was the Practice Range), 2 = modifiers, 3 = difficulty, 4 = boss hunt, 5 = perks (from the loadout), 6 = the retired Hangout room, 12 = Practice (HangoutUi.cs)
        bool connInfoOpen;         // the "!" popup by the title: hosting/port and the invite addresses
        readonly Player previewPlayer = new Player { Id = -100 };

        // The hero card's live mini-arena (Showcase.cs): the real game, offline, using your weapon on target
        // dummies; it casts the ability or ultimate you last clicked (`detailSel`) until you click something else. Hovering shows nothing.
        // The window's stage, its four loops and its keys: ShowcaseDeck.cs.
        bool showcaseZoomDrag;
        float showcaseZoom = 1f;   // the stage's zoom (0.5 out .. 2 in), set by the gear menu's slider or the mouse wheel over the stage
        bool showcaseIdle;         // the gear menu's Stand still: the character stands still
        bool showcaseAlt;          // ALT picked in the strip (off: MAIN): the weapon's Alt on the stage
        bool showcaseHasAlt;       // (the weapon has an Alt to show)
        bool showcaseMute;         // the gear menu's Sound switch, off
        float showcaseHue = -1f;   // the preview light's hue (0..1; -1: the role's colour), from the gear menu's LIGHT strip (kept in PlayerPrefs)
        bool showcaseHueLoaded, showcaseHueDrag;  // (read from PlayerPrefs; its strip being dragged)
        float showcaseSeen;        // when the hero card last drew it (it's stopped once nobody looks)

        void DrawLobby()
        {
            GUI.BeginGroup(new Rect(0f, 0f, W, H));  // (the group stays so DrawLobby's click handling is unchanged)
            TickLobbyWash();
            var oldAccent = CrtStyle.Accent;
            CrtStyle.Accent = LobbyAccent();  // a grey screen in one colour (ModeScreenUi.cs)
            float washWas = LobbyKit.WashAlpha;
            LobbyKit.WashAlpha = LobbyBoxAlpha;  // the boxes are see-through, the background showing behind (DeskGridLobby.cs)
            try
            {
                if (ModeBlinking)
                    DrawModeBlink();  // just left the Game Mode screen: the CRT blink (ModeBlink.cs)
                else
                    DrawLobbyContent();
            }
            finally
            {
                CrtStyle.Accent = oldAccent;
                LobbyKit.WashAlpha = washWas;
                GUI.EndGroup();
            }
        }

        /// The lobby wears the shown role's colour (the bot's while the host is choosing its loadout), easing to a new role over about
        /// 0.7 s (LobbyKit.WashTo): its keys and text, on a grey screen (LobbyAccent).
        void TickLobbyWash()
        {
            if (session == null)
                return;
            LobbyEntry washFor;
            session.Lobby.TryGetValue(session.MyId, out washFor);
            var washBot = session.IsHost ? partyBots.Find(editBotId) : null;
            LobbyEntry washBotEntry;
            if (washBot != null && session.Lobby.TryGetValue(washBot.Id, out washBotEntry))
                washFor = washBotEntry;
            if (washFor != null)
                LobbyKit.WashTo((Defs.Get(washFor.Role).Color).ToColor(), fxReduced);
        }

        int lastLobbyMode = -1;  // the mode last drawn (a change opens that mode's tab)

        void DrawLobbyContent()
        {
            float t = Time.unscaledTime;
            TickReadyShock();  // LobbyFx.cs
            bool calm = fxReduced;
            lockedTipOn = false;
            LobbyEntry me;
            session.Lobby.TryGetValue(session.MyId, out me);
            bool onModeScreen = IsModeTab(lobbyTab);  // (before the checks below close a page the mode no longer has)
            // A mode change keeps the open tab (the Loadout stays up) unless it was the old mode's own.
            bool hunt = session.HuntMode;
            if (!hunt && lobbyTab == 4)
                lobbyTab = 0;
            bool quick = session.QuickMode;
            if (!quick && lobbyTab == QuickTab)
                lobbyTab = 0;
            bool survival = session.SurvivalMode;
            if (!survival && lobbyTab == SurvivalTab)
                lobbyTab = 0;
            bool campaign = session.Mode == GameMode.Campaign && session.Resume == null;
            if (!campaign && lobbyTab == CampaignTab)
                lobbyTab = 0;
            bool training = session.TrainingMode;
            if (!training && lobbyTab == TrainingTab)
                lobbyTab = 0;
            bool cellEd = session.PlayMode == GameMode.CellEditor;
            if (!cellEd && lobbyTab == CellEdTab)
                lobbyTab = 0;
            // On the Game Mode screen (ModeScreenUi.cs), turning the carousel shows the new mode's page; in the lobby a mode change
            // (the host's, seen by a guest) leaves the open tab alone.
            int modeNow = hunt ? 2 : survival ? 3 : quick ? 0 : training ? 5 : cellEd ? 6 : 1;
            if (lastLobbyMode != modeNow)
            {
                if (onModeScreen && session.Resume == null)
                    lobbyTab = ModeTabNow();
                lastLobbyMode = modeNow;
            }
            if (session.Resume != null && IsModeTab(lobbyTab))
                lobbyTab = 0;  // a saved run being resumed has no mode to pick
            var infoButton = LobbyInfoKey;  // the connection key: hidden until the mouse is over it (or its popup is open)
            var infoPanel = ConnInfoRect(infoButton);
            if (connInfoOpen && Event.current.type == EventType.MouseDown && !infoButton.Contains(Event.current.mousePosition))
            {
                // The popup is drawn last, so eat clicks on it before the keys under it see them; a click outside closes it.
                if (!infoPanel.Contains(Event.current.mousePosition))
                    connInfoOpen = false;
                Event.current.Use();
            }

            if (ascOpen >= 0 && OnModeScreen)
                ascOpen = -1;  // (not drawn on the Game Mode screen: its old buttons mustn't take clicks there)
            if (ascOpen >= 0 && Event.current.type == EventType.MouseDown && Event.current.button == 0)
            {
                if (ascBuyRect.Contains(Event.current.mousePosition))
                    Profile.Current.BuyVariant(ascWeapon);  // the Buy button keeps the window open
                else if (ascEquipRects[0].Contains(Event.current.mousePosition))
                    ascEquipPick = ascEquipTo[0];  // the Equip buttons too: that weapon variant on or off (applied where the loadout is drawn)
                else if (ascEquipRects[1].Contains(Event.current.mousePosition))
                    ascEquipPick = ascEquipTo[1];
                else
                    ascOpen = -1;  // the variants window closes on any other click (and the click goes no further)
                Event.current.Use();
            }

            // The Game Mode screen takes the whole lobby while it's open (the party and connection carry on behind it).
            if (OnModeScreen)
            {
                TipClear();
                DrawModeScreen(t);
                DrawTip(true);
                if (connInfoOpen)
                    connInfoOpen = false;
                return;
            }

            if (CrtStyle.Accent is Color headAcc && Event.current.type == EventType.Repaint)  // a grey screen: the header's splash of the role's colour
            {
                Ui.RadialGlow(new Rect(-260f, -110f, 980f, 220f), headAcc.WithAlpha(0.3f));
                Ui.RadialGlow(new Rect(W * 0.5f - 200f, -100f, 1000f, 200f), headAcc.WithAlpha(0.2f));
            }

            // --- Left column, top: Back, LOBBY_ and the "!" key (Leaving, Settings and the Field guide are in the Esc menu, MenuDrawer.cs),
            // then the mode keys (a choice for the whole lobby, so they sit with the party).
            if (DkKey(LobbyBackKey, "", false, calm, PixelArt.Get("ui_back"), size: 22, accent: Color.Lerp(CrtStyle.Ink, CrtStyle.Danger, 0.55f)))  // a slight red: it leaves the lobby
                StartLobbyLeave();  // LobbyEnter.cs
            DrawLobbyTitle(LobbyTitleRect, 1f, calm, t);
            bool infoShown = connInfoOpen || (GUI.enabled && infoButton.Contains(Event.current.mousePosition));
            if (infoShown && DkKey(infoButton, "!", connInfoOpen, calm, size: 22))
                connInfoOpen = !connInfoOpen;
            var modeR = LobbyModeRect;
            TipClear();  // the mode keys' hover tips (below) and a rank badge's title (RankUi.cs)
            if (session.Resume != null)
                DrawResumeBanner(modeR, t);  // continuing a saved run (SavesUi.cs)
            else
                DrawModeCard(modeR, t);  // the mode, and CHANGE to the Game Mode screen (ModeScreenUi.cs)

            // --- Left: the party, under the mode keys.
            const float lx = PartyX, lw = PartyW;
            LobbyKit.Spaced(LobbyPartyLabel, "PARTY (" + session.Lobby.Count + "/" + Session.MaxPlayers + ")", 11, CrtStyle.Head, TextAnchor.MiddleLeft, 1.56f);  // small teal caps, like the other headings
            float y = PartyTop;
            int slot = 0;
            if (steamOpen)  // the Steam invite list in the cards' place (SteamUi.cs)
            {
                DrawSteamInvite(new Rect(lx, y, lw, PartyCardH + (PartySlotH + PartyGap) * (Session.MaxPlayers - 1)));
                y += PartyCardH + (PartySlotH + PartyGap) * (Session.MaxPlayers - 1) + PartyGap;
            }
            else foreach (var e in session.Lobby.Values)
            {
                float ch = slot == 0 ? PartyCardH : PartySlotH;  // the first card is a little taller (the mockup's 84 and 80)
                var cardR = new Rect(lx, y, lw, ch);
                DrawPartyCard(cardR, e, t, slot++);
                DrawReadyShock(cardR, e);  // LobbyFx.cs
                LobbyGlowBox(cardR);
                y += ch + PartyGap;
            }
            for (; slot < Session.MaxPlayers && !steamOpen; slot++)
            {
                DrawOpenSlot(new Rect(lx, y, lw, PartySlotH), slot, t);
                LobbyGlowBox(new Rect(lx, y, lw, PartySlotH));
                y += PartySlotH + PartyGap;
            }
            if (session.Status.Length > 0)
                Ui.Label(new Rect(lx, y - 4f, lw, LobbySetupY - 6f - (y - 4f)), session.Status, 12, CrtStyle.Warn, TextAnchor.LowerLeft, false, true);

            // --- Right: the tab keys, then your loadout.
            var body = LobbyBodyRect;
            TickPracticeSwap();  // HangoutUi.cs: a swap to or from Practice glitches
            if (PracticeFxOn)
                DrawPracticeSwap(me, body, t, tab => DrawLobbyBody(tab, me, body, t));  // HangoutUi.cs
            else
                DrawLobbyBody(lobbyTab, me, body, t);

            // The tab row, drawn over the big screen's top edge so the lit tab opens into it (folder tabs, LobbyKit.FolderTab).
            bool onLoadout = lobbyTab == 0;
            if (session.Resume == null)
                DrawFavoritesKey(LobbySavedKey, calm);  // the Saved loadouts star (FavoritesUi.cs), left of the Loadout tab
            LobbyGlowBox(LobbyLoadoutKey);
            DrawTabGroups();
            if (LobbyKit.FolderTab(LobbyLoadoutKey, session.Resume != null ? "SEATS" : "LOADOUT", onLoadout && !favOpen, joinR: session.Resume == null))
            {
                lobbyTab = 0;  // the fixed Loadout tab (LobbyLayout.cs)
                CloseFavorites();  // (also closes the Saved loadouts drawer)
            }
            DrawLobbyTabs();  // Perks, Difficulty, Modifiers and Practice (LobbyLayout.cs)
            DrawLobbyActions(me);
            LobbyGlowBox(LobbyBackKey);
            LobbyGlowBox(LobbyLoadoutKey);
            if (session.Resume == null)
                LobbyGlowBox(LobbySavedKey);
            LobbyGlowBox(LobbyBodyRect);
            DrawLobbyProxGlow();  // the frames near the cursor light up (LobbyFx.cs), under the tips
            DrawLockedTip();  // on top of the loadout
            DrawTip(true);
            NotePart("lobby.title", LobbyTitleRect);  // (the UI Editor's handles: UiTuneDraw.cs)
            NotePart("lobby.mode", LobbyModeRect);
            NotePart("lobby.body", LobbyBodyRect);
            NotePart("lobby.tabs", new Rect(LobbySavedKey.x, LobbyTabY, LobbyModsKey.xMax - LobbySavedKey.x, LobbyTabH));
            DrawUiLayer("lobby");  // the elements built on the lobby in the UI Editor
            if (connInfoOpen)
                DrawConnInfo(infoPanel);
        }

        // The screen's layout (every box round the edges, and the bands the entrances cut it into) is in LobbyLayout.cs.

        /// The lobby's title: a small letter-spaced label (16 px, .3 em) with a faint rule trailing off to the right (the mockup's slim header,
        /// Docs/Mockups/crt-lobby-headers.html option 2). `a` fades it (the entrance).
        void DrawLobbyTitle(Rect r, float a, bool calm, float t)
        {
            var ink = (CrtStyle.Accent ?? CrtStyle.TitleInk).WithAlpha(a);  // (a grey screen: its colour)
            const int size = 16;
            const float sp = 4.8f;
            float tw = LobbyKit.SpacedWidth("LOBBY", size, sp);
            LobbyKit.Spaced(new Rect(r.x, r.y, tw + 10f, r.height), "LOBBY", size, ink, TextAnchor.MiddleLeft, sp);
            float x0 = r.x + tw + 16f, x1 = PartyX + PartyW - 50f;  // the rule runs on to the connection key's place, fading out
            const int steps = 14;
            for (int i = 0; i < steps && x1 > x0; i++)
                Ui.Fill(new Rect(x0 + (x1 - x0) * i / steps, Mathf.Round(r.center.y), (x1 - x0) / steps + 1f, 1f), CrtStyle.Ink.WithAlpha(0.5f * (1f - i / (float)steps) * a));
        }

        string HostName()
        {
            LobbyEntry host;
            return session.Lobby.TryGetValue(1, out host) ? host.Name : "the host";
        }

        // The mode carousel's turn: modeTurn is the mode on top (unwrapped, mode = modeTurn mod 4), modeTurnPos eases toward it.
        // Modes: 0 Quick Play (QuickPlay.cs), 1 Campaign, 2 Boss Hunt, 3 Survival (Survival.cs).
        int modeTurn;
        float modeTurnPos;
        bool modeTurnSet;
        int[] modeOrder = new int[0];
        float[] modeDist = new float[0];

        static string ModeTitle(int i) => ModeDef.For((GameMode)i).Name.ToUpperInvariant();
        static string ModeSub(int i) => ModeDef.For((GameMode)i).Blurb;
        static Color? ModeAccent(int i) => i == 0 ? CrtStyle.Gold : i == 2 ? new Color(1f, 0.62f, 0.58f) : i == 3 ? new Color(0.55f, 0.95f, 0.6f)
            : i == (int)GameMode.Training ? TrainColor : i == (int)GameMode.CellEditor ? CellEdColor : (Color?)null;

        /// The carousel's modes, in its order round the ring (the Hangout is hidden; the Cell Editor mode only in dev builds: CellEditorModeUi.cs).
        static readonly GameMode[] ModeCarouselPlay = { GameMode.Quick, GameMode.Campaign, GameMode.Hunt, GameMode.Survival, GameMode.Training };
        static readonly GameMode[] ModeCarouselDev = { GameMode.Quick, GameMode.Campaign, GameMode.Hunt, GameMode.Survival, GameMode.Training, GameMode.CellEditor };
        static GameMode[] ModeCarousel => LayoutEditorsOn ? ModeCarouselDev : ModeCarouselPlay;

        /// The mode carousel: the mode in play big in the middle with its line under it, the other
        /// two smaller and faded either side, and arrows at the ends. Arrows, the mouse wheel or a click on a side mode turn it;
        /// only the host can.
        void DrawModeSwitch(Rect r, float t)
        {
            int n = ModeCarousel.Length;
            bool calm = fxReduced, host = session.IsHost;
            var ev = Event.current;
            int mode = System.Array.IndexOf(ModeCarousel, session.Mode);  // the carousel's slot (ModeCarousel order)
            if (mode < 0)
                mode = 1;
            int d0 = ((mode - modeTurn) % n + n) % n;  // follow the session the short way round (the host's turn, or someone else's)
            if (!modeTurnSet)
            {
                modeTurn = mode;
                modeTurnPos = mode;
                modeTurnSet = true;
            }
            else if (d0 != 0)
                modeTurn += d0 > n / 2 ? d0 - n : d0;
            if (ev.type == EventType.Repaint)
            {
                modeTurnPos += (modeTurn - modeTurnPos) * (calm ? 1f : 1f - Mathf.Exp(-Time.unscaledDeltaTime * 12f));
                if (Mathf.Abs(modeTurn - modeTurnPos) < 0.004f)
                    modeTurnPos = modeTurn;
            }
            int turnTo = int.MinValue;  // a turn asked for this frame (unwrapped)
            if (host && ev.type == EventType.ScrollWheel && GUI.enabled && r.Contains(ev.mousePosition))
            {
                turnTo = modeTurn + (ev.delta.y > 0f ? 1 : -1);
                ev.Use();
            }

            const float arrowW = 22f, gap = 6f;
            float ix = r.x + arrowW + gap, iw = r.width - 2f * (arrowW + gap);
            float bigW = Mathf.Round(iw * 0.44f), smallW = Mathf.Floor((iw - bigW - 2f * gap) / 2f);
            float step = (bigW + smallW) / 2f + gap, cx = ix + iw / 2f;
            float oldAlpha = Ui.Alpha;
            // Draw the far ones first so the middle one is on top while they slide.
            if (modeOrder.Length != n)
            {
                modeOrder = new int[n];  // (reused: this runs every OnGUI event)
                modeDist = new float[n];
            }
            var order = modeOrder;
            var dist = modeDist;
            for (int i = 0; i < n; i++)
            {
                float d = ((i - modeTurnPos) % n + n) % n;
                if (d > n / 2f)
                    d -= n;  // -1.5 .. 1.5, the mode on top at 0
                dist[i] = d;
                order[i] = i;
            }
            for (int i = 1; i < n; i++)  // farthest first (an insertion sort: five keys, no delegate)
                for (int j = i; j > 0 && Mathf.Abs(dist[order[j]]) > Mathf.Abs(dist[order[j - 1]]); j--)
                {
                    int tmp = order[j];
                    order[j] = order[j - 1];
                    order[j - 1] = tmp;
                }
            foreach (int i in order)
            {
                float d = dist[i], ad = Mathf.Abs(d);
                float a = ad <= 1f ? 1f - 0.45f * ad : 0.55f * Mathf.Clamp01((1.5f - ad) / 0.5f);  // fades out round the back
                if (a <= 0.01f)
                    continue;
                float k = Mathf.Clamp01(ad);
                float w = Mathf.Lerp(bigW, smallW, k), h = Mathf.Lerp(r.height, r.height - 16f, k);
                var kr = new Rect(Mathf.Round(cx + d * step - w / 2f), Mathf.Round(r.center.y - h / 2f), Mathf.Round(w), Mathf.Round(h));
                bool top = i == mode && ad < 0.5f;
                Ui.Alpha = oldAlpha * a;
                int gm = (int)ModeCarousel[i];
                bool click = DkKey(kr, ModeTitle(gm), top, calm, size: ad < 0.5f ? 15 : 12, minSize: 9, enabled: host && ad < 1.2f,
                    accent: ModeAccent(gm));
                if (top)  // a neon tube round the mode in play, fading as it slides off the middle
                    Ui.NeonRim(kr, ModeAccent(gm) ?? CrtStyle.Ink, 1f - ad * 2f);
                Ui.Alpha = oldAlpha;
                if (click && i != mode)
                    turnTo = modeTurn + (d > 0f ? 1 : -1);
            }
            // The arrows at the ends.
            for (int side = -1; side <= 1; side += 2)
            {
                var ab = new Rect(side < 0 ? r.x : r.xMax - arrowW, r.center.y - 14f, arrowW, 28f);
                bool click = DkKey(ab, "", false, calm, enabled: host);
                Chevron(ab.center, side, host ? CrtKit.SoftText(CrtStyle.Ink, GUI.enabled && ab.Contains(ev.mousePosition)) : CrtStyle.Dim.WithAlpha(0.5f));
                if (click)
                    turnTo = modeTurn + side;
            }
            if (turnTo != int.MinValue && host)
            {
                int m = ((turnTo % n) + n) % n;
                modeTurn = turnTo;
                if (m != mode)
                    session.SetMode(ModeCarousel[m]);
            }
        }

        /// The big screen for one tab: the loadout, a tab's page, or the Practice room (HangoutUi.cs).
        void DrawLobbyBody(int tab, LobbyEntry me, Rect body, float t)
        {
            if (tab == 2)
                DrawModifiers(body, t);
            else if (tab == 3)
                DrawDifficulty(body, t);  // DifficultyUi.cs
            else if (tab == PerkTab)
                DrawPerks(body, t);  // PerksUi.cs
            else if (tab == PracticeTab)
                DrawPractice(body, t);  // HangoutUi.cs
            else if (session.Resume != null)
                DrawResumeSeats(body, t);  // SavesUi.cs
            else if (me != null)
            {
                var editing = session.IsHost ? partyBots.Find(editBotId) : null;
                LobbyEntry shown;
                if (editing != null && session.Lobby.TryGetValue(editing.Id, out shown))
                    DrawLoadout(shown, body, t, editing);  // the host choosing a bot's loadout
                else
                {
                    editBotId = -1;
                    DrawLoadout(me, body, t);
                }
            }
        }

        /// The tab row after Loadout: Perks (equipped / slots; not on a resumed run's seats), Difficulty and Modifiers (with the count
        /// set), and Practice alone at the right end. A second click on an open tab goes back to the loadout.
        int modsTabFor = -1, perksTabFor = -1;
        string modsTabName, perksTabName;

        void DrawLobbyTabs()
        {
            int mods = Modifiers.Count(session.Modifiers);
            if (mods != modsTabFor)
            {
                modsTabFor = mods;  // (the label is made when the count changes, not every event)
                modsTabName = mods > 0 ? "MODIFIERS  (" + mods + ")" : "MODIFIERS";
            }
            var prof = session.Game.Profile;
            int perkKey = Perks.Equipped(prof).Count * 100 + Perks.Slots(prof);
            if (perkKey != perksTabFor)
            {
                perksTabFor = perkKey;
                perksTabName = "PERKS  " + (perkKey / 100) + "/" + (perkKey % 100);
            }
            for (int k = 0; k < 4; k++)
            {
                if (k == 0 && session.Resume != null)
                    continue;  // (a resumed run keeps the perks it was saved with)
                var rect = k == 0 ? LobbyPerksKey : k == 1 ? LobbyDiffKey : k == 2 ? LobbyModsKey : LobbyPracticeKey;
                int tab = k == 0 ? PerkTab : k == 1 ? 3 : k == 2 ? 2 : PracticeTab;
                bool on = lobbyTab == tab;
                LobbyGlowBox(rect);
                bool pj = k < 3;
                if (LobbyKit.FolderTab(rect, k == 0 ? perksTabName : k == 1 ? "DIFFICULTY" : k == 2 ? modsTabName : "PRACTICE", on, joinL: pj && k != 1, joinR: pj && k == 1))
                {
                    if (k == 3 && !on)  // Practice: the party's shared room in this window (Session.StartHangout, HangoutUi.cs)
                    {
                        OpenPractice();
                        continue;
                    }
                    lobbyTab = on ? 0 : tab;
                    CloseFavorites();
                }
            }
        }

        /// A caption over each tab group (YOUR BUILD, RUN RULES, WARM UP) with a bracket line across it, lit while one of its tabs is open.
        void DrawTabGroups()
        {
            if (Event.current.type != EventType.Repaint)
                return;
            var col = LobbyKit.RoleCol;
            for (int g = 0; g < 3; g++)
            {
                var a = g == 0 ? LobbyLoadoutKey : g == 1 ? LobbyDiffKey : LobbyPracticeKey;
                var b = g == 0 ? (session.Resume != null ? LobbyLoadoutKey : LobbyPerksKey) : g == 1 ? LobbyModsKey : LobbyPracticeKey;
                bool lit = g == 0 ? (lobbyTab == 0 || lobbyTab == PerkTab) : g == 1 ? (lobbyTab == 2 || lobbyTab == 3) : lobbyTab == PracticeTab;
                string cap = g == 0 ? "YOUR BUILD" : g == 1 ? "RUN RULES" : "WARM UP";
                var cr = new Rect(a.x, a.y - 17f, b.xMax - a.x, 12f);
                var tc = lit ? col : CrtStyle.Ink.WithAlpha(0.45f);
                var lc = tc.WithAlpha(lit ? 0.5f : 0.18f);
                LobbyKit.Spaced(new Rect(cr.x + 6f, cr.y, cr.width, cr.height), cap, 10, tc, TextAnchor.MiddleLeft, 1.6f);
                float tw = cap.Length * 8.2f + 14f;  // (about the spaced caption's width)
                Ui.Fill(new Rect(cr.x, cr.center.y, 4f, 1f), lc);                    // the bracket: a tick, the caption, the line on
                Ui.Fill(new Rect(cr.x + tw, cr.center.y, cr.width - tw, 1f), lc);
                Ui.Fill(new Rect(cr.x, cr.center.y, 1f, 7f), lc);                    // and its ends turning down to the tabs
                Ui.Fill(new Rect(cr.xMax - 1f, cr.center.y, 1f, 7f), lc);
            }
        }

        /// The Loadout's preview window (the live mini-arena on the hero card).
        static Rect ShowcaseRect(Rect body)
        {
            return new Rect(body.x + 16f, body.y + PreviewTop, 300f, PreviewEnd - PreviewTop);  // its top level with the Role heading's letters
        }

        // --- Party ----------------------------------------------------------------

        readonly PartyBots partyBots = new PartyBots();  // bots in the open slots (PartyBots.cs)
        string botNameText = "";  // the name being typed for the chosen bot
        int botNameFor = -1;

        /// A lobby opening from the menu starts with its windows shut and no typed bot name (bot ids restart at 2 each host).
        void ResetLobbyUi()
        {
            ascOpen = -1;
            ascEquipPick = -1;
            ascBuyRect = ascEquipRects[0] = ascEquipRects[1] = default(Rect);
            connInfoOpen = steamOpen = false;
            showcaseMenuOpen = showcaseHueDrag = false;
            showcasePaused = showcaseSlow = false;
            botNameFor = -1;
            botNameText = "";
            detailSel = 0;
            detailSecond = false;
            wildPickOpen = wildPickFor = -1;
            vgEditOpen = false;
            modeTurnSet = false;
            inspectId = -1;
        }

        /// Esc in the lobby: shut its topmost small window, if one is open (true), before the lobby menu.
        bool CloseLobbyPopup()
        {
            if (ascOpen >= 0) { ascOpen = -1; return true; }
            if (connInfoOpen) { connInfoOpen = false; return true; }
            if (steamOpen) { steamOpen = false; return true; }
            if (showcaseMenuOpen) { showcaseMenuOpen = showcaseHueDrag = false; return true; }
            return false;
        }
        int editBotId = -1;  // the bot whose loadout the host is choosing (click its card); -1 = your own

        /// A player's card on the screen: today's card art (the role's rim or their earned frame, the synthwave or chosen background,
        /// the live portrait, the Host / You / Ready tags) framed on the phosphor screen.
        void DrawPartyCard(Rect r, LobbyEntry e, float t, int slot)
        {
            var botSeat = session.IsHost ? partyBots.Find(e.Id) : null;
            var color = (Defs.Get(e.Role).Color).ToColor();
            bool mine = e.Id == session.MyId;
            if (e.Frame > 0)  // a frame they've earned (Rank.cs): a lit rim in its colour, in place of the role's
            {
                DrawFrameCard(r, e.Frame, t, true, e.CardBg);  // FrameLooks.cs
            }
            else
            {
                DkBox(r, color, mine ? 0.85f : 0.3f);
                DrawCardBackground(r, e.CardBg, t);  // CardBackgrounds.cs
            }
            // Portrait: their character, aiming around.
            float fs = r.height >= PartyCardH ? 64f : 62f;
            var face = new Rect(r.x + 8f, r.y + (r.height - fs) / 2f, fs, fs);
            Ui.Pill(face, (color * 0.25f).WithAlpha(0.9f));
            if (BeginUiGl())
            {
                if (PwOn)
                    UiClip(face);  // (a long blade ends at the portrait's edge)
                UiModelAt(new V2(face.center.x, face.center.y), 0.76f);
                DrawPreviewPlayer(e.Role, e.Kit, e.Weapon, t + slot * 1.7f);
                EndUiGl();
            }
            var rankRect = new Rect(face.xMax - 17f, face.yMax - 17f, 24f, 24f);
            RankLook.Draw(rankRect, e.Rank);
            RankBadgeTip(rankRect, e.Rank, mine);
            float tx = r.x + 84f;
            // The tags sit at the top right (10 px caps); work out where they start so the name stops short of them.
            const float tagH = 16f, tagPad = 14f;
            float youW = Ui.TextWidth("YOU", 10, true) - 6f + tagPad, hostW = Ui.TextWidth("HOST", 10, true) - 6f + tagPad;
            float bx = r.xMax - 9f;
            if (botSeat != null)
                bx -= 118f;  // the bot's keys (below)
            float badgesLeft = bx;
            if (mine)
                badgesLeft -= youW + 6f;
            if (e.Id == 1)
                badgesLeft -= hostW + 6f;
            DrawNameLine(new Rect(tx, r.y + 6f, badgesLeft - 4f - tx, 24f), e.Name, 18, 12, e.NameFx, t);  // (the name effect, if they have one: NameEffects.cs)
            float gx = r.xMax - 9f;
            if (mine)
            {
                gx -= youW;
                DkTag(new Rect(gx, r.y + 9f, youW, tagH), "YOU", CrtStyle.TagYou, CrtStyle.PaleText, null);
                gx -= 6f;
            }
            if (e.Id == 1)
            {
                gx -= hostW;
                DkTag(new Rect(gx, r.y + 9f, hostW, tagH), "HOST", CrtStyle.TagHost, CrtStyle.TagHostText, null);
            }
            DrawOneLine(new Rect(tx, r.y + 30f, r.xMax - tx - 9f - e.PerkIds.Length * 19f, 20f), Defs.KitName(e.Kit) + " " + Defs.Get(e.Role).Name, 14, 10, Color.Lerp(color, Color.white, 0.15f), true);
            DrawOneLine(new Rect(tx, r.y + 52f, r.xMax - tx - 84f, 16f),
                Defs.Weapon(e.Role, e.Kit, e.Weapon).Name + "  ·  " + Upgrades.Ability(Upgrades.FirstAbility(e.Role, e.Kit, e.Ability)).Name, 12, 9, CrtStyle.CardSub, false);
            DrawSeatPerks(r, e);  // their perks (PerksUi.cs)
            if (session.IsHost && (botSeat != null || mine))  // click a card to choose that player's loadout: yours, or a bot's
            {
                bool picked = botSeat != null ? editBotId == e.Id : editBotId < 0;
                if (picked && partyBots.Bots.Count > 0)
                    Ui.Rim(r, CrtStyle.Gold, 0.9f);
                float room = botSeat != null ? 118f : 0f;
                if (Ui.HitArea(new Rect(tx, r.y, r.width - (tx - r.x) - 9f - room, r.height)))
                    editBotId = botSeat != null ? e.Id : -1;
                PartyCardClick(new Rect(r.x, r.y, tx - r.x, r.height), e, Rank.TierColor(e.Rank).ToColor(), t);  // the portrait: your profile / their holo card (PlayerInspect.cs)
            }
            else
                PartyCardClick(r, e, Rank.TierColor(e.Rank).ToColor(), t);  // the whole card (a remote player's, or a non-host's own)
            if (botSeat != null)
                DrawBotButtons(r, botSeat);
            // READY / NOT READY, bottom right.
            string rt = e.Ready ? "READY" : "NOT READY";
            float rw = Ui.TextWidth(rt, 10, true) - 6f + tagPad;
            var ready = new Rect(r.xMax - 9f - rw, r.yMax - 7f - tagH, rw, tagH);
            if (e.Ready)
                Ui.Pill(new Rect(ready.x - 3f, ready.y - 3f, ready.width + 6f, ready.height + 6f), CrtStyle.ReadyGlow.WithAlpha(0.18f + (fxReduced ? 0f : 0.1f * Mathf.Sin(t * 4f))));
            DkTag(ready, rt, e.Ready ? CrtStyle.TagReady : CrtStyle.TagWait.WithAlpha(0.75f), e.Ready ? CrtStyle.TagReadyText : CrtStyle.TagWaitText,
                e.Ready ? CrtStyle.TagReadyRim : CrtStyle.TagWaitRim);
        }

        /// A bot's keys on its party card (the host's): its style and skill (click to change), a new random loadout, and remove.
        void DrawBotButtons(Rect r, PartyBots.PartyBot bot)
        {
            bool calm = fxReduced;
            float x = r.xMax - 9f - 22f;
            if (DkKey(new Rect(x, r.y + 8f, 22f, 20f), "x", false, calm, size: 13, minSize: 9, danger: true))
            {
                if (editBotId == bot.Id)
                    editBotId = -1;
                partyBots.Remove(bot);
                return;
            }
            x -= 38f;
            if (DkKey(new Rect(x, r.y + 8f, 34f, 20f), "MIX", false, calm, size: 11, minSize: 8))
                partyBots.Shuffle(bot);  // a new random loadout
            x -= 62f;
            if (DkKey(new Rect(x, r.y + 8f, 58f, 20f), bot.Skill.ToString().ToUpper(), false, calm, size: 11, minSize: 8))
                partyBots.SetSkill(bot, bot.Skill == BotSkill.Casual ? BotSkill.Good : bot.Skill == BotSkill.Good ? BotSkill.Expert : BotSkill.Casual);
            x -= 74f;
            var style = bot.S.Game.BotStyle;  // how it plays (BotPersonality.cs): click for the next
            if (DkKey(new Rect(x, r.y + 8f, 70f, 20f), style.ToString().ToUpper(), false, calm, size: 11, minSize: 7))
                partyBots.SetStyle(bot, (BotStyle)(((int)style + 1) % 4));
        }

        /// An empty seat: a dashed frame, "OPEN SLOT" and the host's keys: "+ INVITE" (Steam friends, SteamUi.cs) and, while there is room, "+ ADD A BOT".
        void DrawOpenSlot(Rect r, int slot, float t)
        {
            bool calm = fxReduced;
            Ui.Fill(r, CrtStyle.Ink.WithAlpha(0.015f));
            CrtKit.Dashed(r, 1f, CrtStyle.Ink.WithAlpha(0.2f));  // faded: an empty seat should sit back
            bool canAdd = partyBots.CanAdd(session);
            LobbyKit.Spaced(new Rect(r.x, r.y + (session.IsHost ? 8f : 0f), r.width, session.IsHost ? 26f : r.height), "OPEN SLOT", 14, CrtStyle.Dim.WithAlpha(0.5f), TextAnchor.MiddleCenter, 1.7f);
            if (session.IsHost && DkKey(new Rect(canAdd ? r.center.x - 155f : r.center.x - 75f, r.y + 40f, 150f, 30f), "+ INVITE", false, calm, size: 13, minSize: 10))
                OpenSteamInvite();
            if (canAdd && DkKey(new Rect(r.center.x + 5f, r.y + 40f, 150f, 30f), "+ ADD A BOT", false, calm, size: 13, minSize: 10))
                partyBots.Add(session);  // a bot takes the slot and plays with you
        }

        /// The invite's internet lines: what the router said about forwarding the port (Core/PortMap.cs).
        static void InternetLines(int port, out string main, out string note, out Color col)
        {
            note = PortMap.Note;
            col = CrtStyle.Dim;
            switch (PortMap.State)
            {
                case PortMap.Stage.Working:
                    main = "Internet: asking your router to open port " + port + "...";
                    break;
                case PortMap.Stage.Open:
                    string ip = PortMap.ExternalIp;
                    main = ip != null ? "Internet: " + ip + "  (port " + port + " opened on your router)" : "Internet: port " + port + " opened on your router";
                    col = CrtStyle.Gold;
                    break;
                case PortMap.Stage.Failed:
                    main = "Internet: forward port " + port + " (TCP) to this PC";
                    note = (note != null ? note + " " : "") + "Or use Tailscale.";
                    col = CrtStyle.Danger;
                    break;
                default:
                    main = "Internet: not checked";
                    break;
            }
        }

        string[] InviteAddresses()
        {
            if (inviteSplit == null || !ReferenceEquals(inviteSplitOf, addressList))  // (split again only when the list changes)
            {
                inviteSplitOf = addressList;
                inviteSplit = (addressList ?? "").Split(InviteSep, StringSplitOptions.RemoveEmptyEntries);
            }
            return inviteSplit;
        }
        static readonly string[] InviteSep = { ", " };
        string[] inviteSplit;
        string inviteSplitOf;

        static float AddressWidth(string addr) => 18f + addr.Length * 9f;

        /// Where the "!" popup goes: just under its key, as tall as its contents.
        Rect ConnInfoRect(Rect button)
        {
            const float w = PartyW, pad = 14f;
            float h = pad + 34f + 24f;
            if (session.IsHost)
            {
                int rows = 1;
                float bx = 0f;
                foreach (var addr in InviteAddresses())
                {
                    if (bx > 0f && bx + AddressWidth(addr) > w - 2f * pad)
                    {
                        bx = 0f;
                        rows++;
                    }
                    bx += AddressWidth(addr) + 6f;
                }
                h += 24f + rows * 32f + 20f + 44f;  // (+ the internet lines: InternetLines)
            }
            else
                h += 22f;
            return new Rect(PartyX, button.yMax + 8f, w, h + pad);
        }

        /// The "!" popup: who's hosting and on which port, and the addresses friends join with.
        void DrawConnInfo(Rect r)
        {
            bool calm = fxReduced;
            Ui.Fill(r, CrtStyle.Bg.WithAlpha(0.98f));  // solid backing over the party
            LobbyKit.Panel(r, false, false);
            CrtKit.Frame(r, 2f, CrtStyle.Ink);
            float x = r.x + 14f, w = r.width - 28f, y = r.y + 12f;
            LobbyKit.Heading(x, y, w, session.IsHost ? "Invite friends" : "Connection", null, calm);
            y += 38f;
            Ui.Label(new Rect(x, y, w, 20f), session.IsHost ? "You're hosting  ·  port " + session.Port : "Connected to " + HostName(), 14, CrtStyle.BrightText, TextAnchor.MiddleLeft, true);
            y += 24f;
            if (session.IsHost)
            {
                Ui.Label(new Rect(x, y, w, 20f), "They join with port " + session.Port + " and one of:", 13, CrtStyle.Dim, TextAnchor.MiddleLeft, true);
                y += 26f;
                float bx = x;
                foreach (var addr in InviteAddresses())
                {
                    float bw = AddressWidth(addr);
                    if (bx > x && bx + bw > x + w)
                    {
                        bx = x;
                        y += 32f;
                    }
                    var tag = new Rect(bx, y, bw, 26f);
                    bool ts = addr.StartsWith("100.");  // a Tailscale address: lit
                    Ui.Fill(tag, ts ? CrtStyle.Ink.WithAlpha(0.95f) : CrtStyle.Ink.WithAlpha(0.08f));
                    CrtKit.Frame(tag, 1f, CrtStyle.Ink);
                    Ui.Label(tag, addr, 13, ts ? CrtStyle.Bg : CrtStyle.Ink, TextAnchor.MiddleCenter, true);
                    bx += bw + 6f;
                }
                y += 32f;
                Ui.Label(new Rect(x, y, w, 16f), "Filled = Tailscale address", 12, CrtStyle.Dim, TextAnchor.MiddleLeft, true);
                y += 24f;
                string main, note;
                Color col;
                InternetLines(session.Port, out main, out note, out col);
                Ui.Label(new Rect(x, y, w, 18f), main, 13, col, TextAnchor.MiddleLeft, true);
                if (note != null)
                    Ui.Label(new Rect(x, y + 20f, w, 16f), note, 11, CrtStyle.Dim, TextAnchor.MiddleLeft, true);
            }
            else
                Ui.Label(new Rect(x, y, w, 20f), "Connected. Pick your loadout and press Ready.", 14, CrtStyle.Ink, TextAnchor.MiddleLeft, true);
        }

        // --- Loadout --------------------------------------------------------------

        /// A player's character for a menu preview (the party cards), aiming around.
        /// Call between BeginUiGl and EndUiGl, after UiModelAt.
        void DrawPreviewPlayer(Role role, Kit kit, int weapon, float t)
        {
            if (PwOn && !pvProject)  // (standing up: Views/ThreeD/PreviewFigures.cs)
            {
                PwPlayer(role, kit, weapon, t);
                return;
            }
            var p = previewPlayer;
            p.Role = role;
            p.Def = Defs.Get(role);
            p.Kit = kit;
            p.Weapon = Defs.Weapon(role, kit, weapon);
            p.Hp = p.MaxHp = 1f;
            p.Disp = p.Pos = V2.Zero;
            p.Aim = -0.5f + 0.9f * Mathf.Sin(t * 0.7f);
            DrawPlayer(p, t, true);
        }

        static readonly string[] RoleIcons = { "role_tank", "role_healer", "role_dps", "role_dps" };  // (Wildcard borrows the DPS icon for now)  // PixelArt.cs

        int ascOpen = -1;
        Rect ascBuyRect;   // the variants window's Buy button this frame (empty when none)
        readonly Rect[] ascEquipRects = new Rect[2];  // its Equip buttons this frame, one per tier that is a variant weapon (empty when none)
        readonly int[] ascEquipTo = new int[2];       // the weapon pick each Equip button would set
        int ascEquipPick = -1;                        // a click waiting to be applied
        string ascWeapon;  // the weapon whose variants window is open   // the weapon slot whose ascension window is open (-1 = closed; any click closes it)
        int detailSel;      // what the detail box shows: 0 = weapon, 1 = ability, 2 = ultimate, DetailRole, DetailClass (whichever was clicked last)

        /// The ability the detail box and the preview show: a Wildcard's second when that was clicked last, else the first.
        int ShownAbility(LobbyEntry me) => me.Role == Role.Wildcard && detailSecond ? Defs.WildSecond(me.Wild) : me.Ability;

        /// The big loadout screen (Docs/Mockups/lobby-declutter.html). Left: the live preview filling the column, the role / class
        /// title and the glowing stat bars. Right: Role, Class, Weapon (each with its ascension button), Ability and Ultimate keys,
        /// then one detail box for whichever weapon, ability or ultimate was clicked last.
        void DrawLoadout(LobbyEntry me, Rect r, float t, PartyBots.PartyBot bot = null)
        {
            Session tgt = bot != null ? bot.S : session;  // whose loadout the keys change: yours, or a bot's (its own session asks the host)
            bool self = bot == null;
            bool calm = fxReduced;
            LobbyKit.Panel(r);  // (the role wash)
            var roleColor = (Defs.Get(me.Role).Color).ToColor();

            // Left column: the live mini-arena (your weapon on target dummies; it casts an ability while you hover one).
            float lx = r.x + 16f;
            const float lw = 300f;
            var view = ShowcaseRect(r);
            if (CrtStyle.Greyed && Event.current.type == EventType.Repaint)  // a grey screen: the role's colour glows softly from behind the preview
            {
                float gw = view.width * 0.85f, gh = view.height * 0.75f;
                Ui.RadialGlow(new Rect(view.center.x - gw, view.center.y - gh, gw * 2f, gh * 2f), LobbyKit.RoleCol.WithAlpha(0.3f));
            }
            DrawShowcase(me, view, roleColor);
            DrawPreviewRunner(view, roleColor, t);
            DrawLoadoutSeparator(view.x, r.x + 334f + 454f, r.y + SeparatorY, roleColor, t);  // across the loadout, over the bottom boxes (LobbyFx.cs)  // the neon dot running round the frame (LobbyFx.cs)
            if (!self)
            {
                // The bot's name: type to rename it (up to 16 letters), under the stage's caption.
                var nameBox = new Rect(view.x + 70f, view.y + 46f, view.width - 78f, 22f);
                Ui.Fill(new Rect(view.x + 4f, view.y + 46f, view.width - 8f, 22f), new Color(0f, 0f, 0f, 0.6f));
                Ui.Label(new Rect(view.x + 6f, view.y + 46f, 62f, 22f), "BOT NAME", 11, CrtStyle.Gold, TextAnchor.MiddleLeft, true);
                Ui.Fill(nameBox, new Color(1f, 1f, 1f, 0.08f));
                if (botNameFor != bot.Id)
                {
                    botNameFor = bot.Id;
                    botNameText = bot.Name;
                }
                botNameText = Ui.BareField(new Rect(nameBox.x + 4f, nameBox.y, nameBox.width - 8f, nameBox.height), botNameText, 16, 14);
                if (botNameText.Trim().Length > 0 && Session.CleanName(botNameText) != bot.Name)
                    partyBots.Rename(session, bot, botNameText);  // (the box keeps what you typed, spaces and all)
            }
            DrawShowcaseKeys(me, view, roleColor);  // (outside DrawShowcase: that draws on Repaint only, and the keys need the mouse; ShowcaseDeck.cs)
            // The role / class title (look B: the role small over the class), then the stats.
            DrawRoleClassTitle(new Rect(lx, r.y + BottomTop, lw, 58f), me, roleColor, calm);
            int hp = (int)(Defs.Get(me.Role).Hp * Defs.KitHpMult(me.Kit));
            var wdef = Defs.Weapon(me.Role, me.Kit, me.Weapon);
            previewPlayer.Role = me.Role;  // (set here too: the party cards' live models set it, but they can be paused)
            previewPlayer.Def = Defs.Get(me.Role);
            previewPlayer.Kit = me.Kit;
            previewPlayer.Weapon = wdef;
            float reach = game.WeaponRange(previewPlayer);
            float sy = r.y + BottomTop + 64f, sStep = Mathf.Max(26f, (r.yMax - 16f - 22f - sy) / 3f);  // the four bars spread down: the last ends level with the detail box's bottom, clear of the window edge
            float shield = Game.StartShield(me.Role, me.Kit);
            if (shield > 0f)  // the Tank's Ironhide and the Knight's Chainmail (Ironhide.cs) as a steel segment on the end of the health
                LobbyKit.StatBar(new Rect(lx, sy, lw, 22f), "Health", hp + " + " + (int)shield, Mathf.Clamp01(hp / 340f), CrtStyle.StatHealth, calm,
                    shield / 340f, CrtStyle.Steel);
            else
                LobbyKit.StatBar(new Rect(lx, sy, lw, 22f), "Health", hp + " HP", Mathf.Clamp01(hp / 340f), CrtStyle.StatHealth, calm);
            float speed = Defs.Get(me.Role).Speed * Defs.KitSpeedMult(me.Kit);
            LobbyKit.StatBar(new Rect(lx, sy + sStep, lw, 22f), "Speed", Mathf.RoundToInt(speed).ToString(), Mathf.Clamp01(speed / 300f), CrtStyle.StatSpeed, calm);
            LobbyKit.StatBar(new Rect(lx, sy + 2f * sStep, lw, 22f), wdef.Melee ? "Reach" : "Range", Mathf.RoundToInt(reach) + " px", Mathf.Clamp01(reach / 1100f), CrtStyle.StatRange, calm);
            // The weapon's damage a second with no upgrades (measured in the sim: Defs.WeaponDps), against the strongest weapon.
            float dps = Defs.WeaponDps(wdef.Id);
            LobbyKit.StatBar(new Rect(lx, sy + 3f * sStep, lw, 22f), "Damage", dps > 0f ? Mathf.RoundToInt(dps) + " / s" : Mathf.RoundToInt(wdef.Damage) + (wdef.Melee ? " a swing" : " a hit"),
                dps > 0f ? Mathf.Clamp01(dps / MaxWeaponDps) : Mathf.Clamp01(wdef.Damage / 80f), CrtStyle.StatDamage, calm);
            var ult = Upgrades.Ability(me.UltId);  // the one picked on the Ultimate row

            // Right column: role, class, weapon and ability, the ultimate, then one detail box.
            float x = r.x + 334f, w = 454f, y = r.y + LoadoutTop;
            vgEditable = self && session.Resume == null;
            if (!vgEditable || wdef.Id != WeaponId.Vowguard)
                vgEditOpen = false;
            if (vgEditOpen)
            {
                DrawVgEditor(new Rect(x - 12f, r.y + 6f, w + 24f, r.height - 12f), calm);  // the Vowguard's chain editor (VowguardUi.cs)
                return;
            }
            if (self && favOpen && session.Resume == null)
            {
                DrawFavorites(me, new Rect(x - 12f, r.y + 6f, w + 24f, r.height - 12f), calm);  // the Saved loadouts drawer (FavoritesUi.cs)
                return;
            }
            if (me.Role != Role.Wildcard || wildPickFor != me.Id)  // (a different card's loadout, a bot's: the window closes)
                wildPickOpen = -1;
            wildPickFor = me.Id;
            if (wildPickOpen >= 0)
            {
                DrawWildPickWindow(me, tgt, self, new Rect(x - 12f, r.y + 6f, w + 24f, r.height - 12f), calm);  // the Wildcard's pick window (WildcardGearUi.cs)
                return;
            }
            const float gap = 6f;
            float quarter = (w - gap * 3f) / 4f;  // roles: 4 in a row
            LobbyKit.Heading(x, y, w, "Role", null, calm, 15);
            // Every row shows a few locked slots for content still to come (hover one: "Coming soon").
            int roleSlots = Mathf.Max(RoleSlots, Defs.Roles.Length);
            for (int i = 0; i < roleSlots; i++)
            {
                var b = new Rect(x + i * (quarter + gap), y + CarKeyY, quarter, CarKeyH);
                if (i >= Defs.Roles.Length)
                {
                    LockedSlot(b);
                    continue;
                }
                if ((Role)i == Role.Wildcard && !WildcardOpen)
                {
                    LockedSlot(b, WildcardLockText);  // the role can't be picked until it's unlocked
                    continue;
                }
                if (DkKey(b, Defs.Roles[i].Name.ToUpperInvariant(), (int)me.Role == i, calm, PixelArt.Get(RoleIcons[i]), colorIcon: true, size: 17, minSize: 11, accent: (Defs.Roles[i].Color).ToColor()))
                {
                    tgt.RequestRole((Role)i);
                    detailSel = DetailRole;
                    if (self)
                    {
                        hostRole = (Role)i;
                        joinRole = (Role)i;
                        weaponChoice = 0;
                        abilityChoice = 0;
                        ultChoice = 0;
                        wildSecond = 1;
                        wildPickOpen = -1;
                        detailSecond = false;
                    }
                }
            }
            y += RoleRowStep;
            float ultY;
            int from, to;
            if (me.Role == Role.Wildcard)
            {
                ultY = r.y + LoadoutTop + RoleRowStep + (LoadoutRows - 2f) * CarRowStep;  // (the Ultimate row where the others have it)
                DrawWildSlots(me, x, y, w, ultY + CarKeyY + CarKeyH);  // the four slot cards, over the Ultimate row too (WildcardGearUi.cs)
            }
            else
            {
                // Each of Class, Weapon, Ability is one long row that slides sideways (LoadoutCarousel.cs).
                LobbyKit.Heading(x, y, w, "Class", null, calm, 15);
                int classSlots = Mathf.Max(ClassSlots, Defs.KitCount);
                BeginCarousel(CarClass, new Rect(x, y + CarKeyY, w, CarKeyH), classSlots, ClassesInView, (int)me.Kit, out from, out to);
                for (int j = from; j <= to; j++)
                {
                    int i = CarIndex(j);
                    var b = CarItem(j);
                    if (i >= Defs.KitCount)
                    {
                        LockedSlot(b, null, true);
                        continue;
                    }
                    if (!KitOpen((Kit)i))
                    {
                        LockedSlot(b, EngineerLockText, true);  // a locked class: its card shows the padlock until it's unlocked
                        continue;
                    }
                    if (Defs.KitLocked(me.Role, (Kit)i))
                    {
                        LockedSlot(b, Defs.KitName((Kit)i) + ": DPS only for now", true);  // a class still being built (the Engineer)
                        continue;
                    }
                    if (DkKey(b, Defs.KitName((Kit)i).ToUpperInvariant(), me.Kit == (Kit)i, calm, PixelArt.Get(Classes.Get((Kit)i).Icon), stack: true, colorIcon: true, size: 13, minSize: 9))
                    {
                        tgt.RequestKit((Kit)i);
                        detailSel = DetailClass;
                        if (self)
                        {
                            kitChoice = (Kit)i;
                            weaponChoice = 0;
                            abilityChoice = 0;
                            ultChoice = 0;
                        }
                    }
                }
                EndCarousel();
                y += CarRowStep;

                // Weapons: each key gives its right part to the variants (ascension) button.
                LobbyKit.Heading(x, y, w, "Weapon", null, calm, 15);
                int weaponCount = Defs.WeaponCount(me.Role, me.Kit), weaponSlots = Mathf.Max(WeaponSlots, weaponCount);
                int weaponOn = -1;
                for (int i = 0; i < weaponCount; i++)
                    if (weaponOn < 0 && WeaponKeyOn(me, i))
                        weaponOn = i;
                BeginCarousel(CarWeapon, new Rect(x, y + CarKeyY, w, CarKeyH), weaponSlots, KeysInView, weaponOn, out from, out to, CarScrolls[CarWeapon]);
                for (int j = from; j <= to; j++)
                {
                    int i = CarIndex(j);
                    var b = CarItem(j);
                    if (i >= weaponCount || Defs.WeaponGap(me.Role, me.Kit, i))  // (the 4th key is a weapon where the class has a fourth: the Knight DPS's Arc Knuckles; a class still being built has locked keys)
                    {
                        LockedSlot(b, null, true);
                        continue;
                    }
                    var main = new Rect(b.x, b.y, Mathf.Round(b.width * 0.8f), b.height);  // (most of the key for the name: FLAMETHROWER is one long word)
                    if (DkKey(main, (Defs.Weapon(me.Role, me.Kit, i).KeyLabel ?? Defs.Weapon(me.Role, me.Kit, i).Name).ToUpperInvariant(), WeaponKeyOn(me, i), calm, size: 14, minSize: 7))
                    {
                        tgt.RequestWeapon(i);
                        if (self)
                            weaponChoice = i;
                        detailSel = 0;
                    }
                    if (AscensionKey(new Rect(main.xMax - 2f, b.y, b.xMax - (main.xMax - 2f), b.height), Defs.Weapon(me.Role, me.Kit, i).Name, WeaponKeyOn(me, i), calm))
                        ascOpen = i;
                    if (WeaponKeyOn(me, i) && PlayingRow(me) == 0)
                        LiveKeyMark(main, roleColor, t, calm);  // (the name's part, not the ascension button)
                }
                EndCarousel();
                y += CarRowStep;

                LobbyKit.Heading(x, y, w, "Ability", null, calm, 15);
                int abilitySlots = Mathf.Max(AbilitySlots, Upgrades.FirstAbilityChoices);
                BeginCarousel(CarAbility, new Rect(x, y + CarKeyY, w, CarKeyH), abilitySlots, KeysInView, me.Ability, out from, out to, CarScrolls[CarAbility]);
                for (int j = from; j <= to; j++)
                {
                    int i = CarIndex(j);
                    var b = CarItem(j);
                    if (i >= Upgrades.AbilityLimit(me.Role, me.Kit) || Upgrades.AbilityGap(me.Role, me.Kit, i))
                    {
                        LockedSlot(b, null, true);
                        continue;
                    }
                    if (DkKey(b, Upgrades.Ability(Upgrades.FirstAbility(me.Role, me.Kit, i)).Name.ToUpperInvariant(), me.Ability == i, calm, size: 14, minSize: 9))
                    {
                        tgt.RequestAbility(i);
                        if (self)
                            abilityChoice = i;
                        detailSel = 1;
                        detailSecond = false;
                    }
                    if (me.Ability == i && PlayingRow(me) == 1)
                        LiveKeyMark(b, roleColor, t, calm);
                }
                EndCarousel();
                y += CarRowStep;
                ultY = y;
            }

            // The ultimate: key 0 is the role and class's default one, keys 1-3 the others it has (the Tank Soldier's Juggernaut Suit on
            // key 1), locked while empty. Click one to pick it (inverse video, like the weapon and ability keys) and watch it in the preview.
            if (me.Role != Role.Wildcard)  // (a Wildcard picks its ultimate on its slot cards)
            {
                LobbyKit.Heading(x, ultY, w, "Ultimate", null, calm, 15);
                int ultOn = me.Ult < Upgrades.UltKeys ? me.Ult : -1;
                BeginCarousel(CarUlt, new Rect(x, ultY + CarKeyY, w, CarKeyH), Upgrades.UltKeys, KeysInView, ultOn, out from, out to, CarScrolls[CarUlt]);
                for (int j = from; j <= to; j++)
                {
                    int i = CarIndex(j);
                    var b = CarItem(j);
                    var id = i == 0 ? Upgrades.Ultimate(me.Role, me.UltKit) : Upgrades.AltUltimate(me.Role, me.Kit, i);
                    if (id == AbilityId.None)
                    {
                        LockedSlot(b, null, true);
                        continue;
                    }
                    if (DkKey(b, Upgrades.Ability(id).Name.ToUpperInvariant(), me.Ult == i, calm, size: 15, minSize: 9))
                    {
                        if (me.Ult != i)
                            tgt.RequestUlt(i);
                        if (self)
                            ultChoice = i;
                        detailSel = 2;  // (the preview then casts it until you click something else)
                    }
                    if (me.Ult == i && PlayingRow(me) == 2)
                        LiveKeyMark(b, roleColor, t, calm);
                }
                EndCarousel();
            }

            float dy = r.y + BottomTop + 3f;  // level with the class title's letters
            var ability = Upgrades.Ability(Upgrades.FirstAbility(me.Role, me.Kit, ShownAbility(me)));
            DrawDetailBox(new Rect(x, dy, w, r.yMax - 12f - dy), me, wdef, ability, ult);

            if (ascEquipPick >= 0)
            {
                tgt.RequestWeapon(ascEquipPick);  // the Variants window's Equip button: the weapon's variant (or back to the weapon)
                if (self)
                    weaponChoice = ascEquipPick;
                detailSel = 0;
                ascEquipPick = -1;
            }
            if (ascOpen >= 0)
            {
                lockedTipOn = false;  // (the keys under the window must not show their tips)
                DrawAscensionWindow(r, Defs.Weapon(me.Role, me.Kit, ascOpen), me, calm);
            }
        }

        /// The role and class under the preview, look B of the mockup: the role small in its colour with a fading rule, the class
        /// name big under it, a short glowing rule below. A Wildcard has no class: its name is the big line.
        void DrawRoleClassTitle(Rect r, LobbyEntry me, Color roleColor, bool calm)
        {
            string role = Defs.Get(me.Role).Name.ToUpperInvariant();
            bool wild = me.Role == Role.Wildcard;
            string eyebrow = wild ? "ROLE" : role + "  ·  CLASS";
            string name = wild ? role : Defs.KitName(me.Kit).ToUpperInvariant();
            var rc = Color.Lerp(roleColor, Color.white, 0.2f);
            float ew = Ui.TextWidth(eyebrow, 12, true);
            Ui.Label(new Rect(r.x, r.y, ew + 6f, 16f), eyebrow, 12, rc, TextAnchor.MiddleLeft, true);
            float rx = r.x + ew + 12f, rw = Mathf.Max(0f, r.xMax - rx);
            const int steps = 24;
            for (int i = 0; i < steps; i++)  // a rule that fades out to the right
                Ui.Fill(new Rect(rx + rw * i / steps, r.y + 8f, rw / steps + 1f, 1f), roleColor.WithAlpha(0.7f * (1f - i / (float)steps)));
            LobbyKit.Fit(new Rect(r.x, r.y + 14f, r.width, 36f), name, 22, 14, Color.white, TextAnchor.MiddleLeft, calm);
            float ry = r.y + 52f;
            if (!calm)
                Ui.Fill(new Rect(r.x, ry - 2f, 76f, 7f), roleColor.WithAlpha(0.18f));
            for (int i = 0; i < 6; i++)  // a short rule in the role colour, fading out
                Ui.Fill(new Rect(r.x + i * 12f, ry, 12f, 3f), roleColor.WithAlpha(1f - i * 0.16f));
        }

        /// The ascension button on the right quarter of a weapon key: a rank mark over "0/3". True on a click (it opens the ascension window).
        /// Weapon key `i` is lit when it is the picked weapon, or when its variant weapon is (the Twin Rifle while the Twin Rifle Auto is out).
        bool WeaponKeyOn(LobbyEntry me, int i)
        {
            if (me.Weapon == i)
                return true;
            return Variants.IsVariantOf(Defs.Weapon(me.Role, me.Kit, i).Id, Defs.Weapon(me.Role, me.Kit, me.Weapon).Id);
        }

        bool AscensionKey(Rect r, string weapon, bool on, bool calm)
        {
            bool hover = GUI.enabled && r.Contains(Event.current.mousePosition);
            var c = CrtStyle.Ink;
            CrtKit.SoftBox(r, c, on, hover, false);
            Color ic = hover ? CrtKit.SoftText(c, true) : on ? CrtStyle.Gold : c.WithAlpha(0.85f);
            float cx = Mathf.Round(r.center.x), top = r.y + 5f;
            for (int n = 0; n < 3; n++)  // three stacked chevrons
                for (int k = 0; k < 3; k++)
                {
                    float py = top + n * 3f + k * 2f;
                    Ui.Fill(new Rect(cx - 2f * (k + 1), py, 2f, 2f), ic);
                    Ui.Fill(new Rect(cx + 2f * k, py, 2f, 2f), ic);
                }
            Ui.Label(new Rect(r.x, r.y + 18f, r.width, r.height - 20f), Profile.Current.VariantTier(weapon) + "/" + AscensionsPerWeapon, 10, ic, TextAnchor.MiddleCenter, true);
            if (hover)
            {
                lockedTip = r;
                lockedTipOn = true;
                lockedTipText = "Variants  " + Profile.Current.VariantTier(weapon) + "/" + AscensionsPerWeapon;
            }
            return Ui.HitArea(r);
        }

        /// The variants window over the loadout panel: the weapon's name, its two variant tiers (bought or locked) and a Buy button for the
        /// next one, paid in Cores. Any other click closes it (DrawLobby).
        void DrawAscensionWindow(Rect r, WeaponDef baseDef, LobbyEntry me, bool calm)
        {
            string weapon = baseDef.Name;
            bool hasVariant = Variants.VariantOf(baseDef.Id) != null && Variants.WeaponVariantsUnlocked;  // a weapon with variant weapons shows them as its tiers (unlocked for now, Variants.WeaponVariantsUnlocked)
            var activeId = Defs.Weapon(me.Role, me.Kit, me.Weapon).Id;
            var prof = Profile.Current;
            int owned = prof.VariantTier(weapon), cost = Variants.Cost(owned);
            if (hasVariant)
                cost = -1;  // (both tiers are variant weapons, unlocked for now: nothing to buy)
            ascWeapon = weapon;
            Ui.Fill(r, CrtStyle.Bg.WithAlpha(0.86f));
            float ww = r.width * 0.78f, wh = hasVariant ? 312f : 280f;
            var win = new Rect(r.center.x - ww / 2f, r.center.y - wh / 2f, ww, wh);
            Ui.Fill(win, CrtStyle.Bg.WithAlpha(1f));
            Ui.Fill(win, CrtStyle.Ink.WithAlpha(0.05f));
            CrtKit.Frame(win, 2f, CrtStyle.Ink);
            float px = win.x + 18f;
            Ui.Label(new Rect(px, win.y + 10f, 300f, 16f), "WEAPON VARIANTS", 11, CrtStyle.Gold, TextAnchor.MiddleLeft, true);
            Ui.Label(new Rect(win.xMax - 218f, win.y + 10f, 200f, 16f), "CORES  " + prof.Cores, 11, CrtStyle.Gold, TextAnchor.MiddleRight, true);
            LobbyKit.Fit(new Rect(px, win.y + 26f, win.width - 36f, 40f), weapon.ToUpperInvariant(), 32, 16, Color.white, TextAnchor.MiddleLeft, calm);
            Ui.Label(new Rect(px, win.y + 68f, 300f, 18f), "VARIANTS " + (hasVariant ? AscensionsPerWeapon : owned) + " / " + AscensionsPerWeapon + " UNLOCKED", 12, CrtStyle.Dim, TextAnchor.MiddleLeft, true);
            ascEquipRects[0] = ascEquipRects[1] = default;
            float tw = (win.width - 36f - 10f * (AscensionsPerWeapon - 1)) / AscensionsPerWeapon;
            var dim = CrtStyle.Dim;
            for (int i = 0; i < AscensionsPerWeapon; i++)
            {
                var vid = hasVariant ? Variants.VariantOf(baseDef.Id, i) : null;
                bool isVariant = vid != null;
                WeaponDef variant = isVariant ? Defs.WeaponOf(vid.Value) : null;
                bool variantOn = isVariant && activeId == vid.Value;
                bool got = i < owned || isVariant;
                var col = got ? CrtStyle.Gold : dim;
                var c = new Rect(px + i * (tw + 10f), win.y + 96f, tw, hasVariant ? 144f : 112f);
                Ui.Fill(c, col.WithAlpha(0.03f));
                if (got) CrtKit.Frame(c, 2f, col); else CrtKit.Dashed(c, 2f, dim.WithAlpha(0.7f));
                Ui.Label(new Rect(c.x + 10f, c.y + 6f, c.width - 20f, 34f), Numerals[i], 28, col, TextAnchor.MiddleLeft, true);
                if (isVariant)
                {
                    Ui.Label(new Rect(c.x + 36f, c.y + 6f, c.width - 46f, 34f), variant.Name.ToUpperInvariant(), 13, variantOn ? Color.white : col, TextAnchor.MiddleLeft, true);
                    Ui.Label(new Rect(c.x + 10f, c.y + 44f, c.width - 20f, 16f), variantOn ? "EQUIPPED" : "UNLOCKED", 11, col, TextAnchor.MiddleLeft, true);
                    Ui.Label(new Rect(c.x + 10f, c.y + 62f, c.width - 20f, 46f), Variants.Blurb(vid.Value), 12, CrtStyle.Dim, TextAnchor.UpperLeft, false, true);
                    var eq = new Rect(c.x + 10f, c.yMax - 28f, c.width - 20f, 22f);
                    bool hv = eq.Contains(Event.current.mousePosition);
                    var ec = CrtStyle.Gold;
                    CrtKit.SoftBox(eq, ec, variantOn, hv, false);
                    Ui.Label(eq, variantOn ? "USE " + baseDef.Name.ToUpperInvariant() : "EQUIP", 11, CrtKit.SoftText(ec, hv), TextAnchor.MiddleCenter, true);
                    ascEquipRects[i] = eq;
                    ascEquipTo[i] = variantOn ? Defs.PickOf(me.Role, me.Kit, baseDef.Id) : Defs.PickOf(me.Role, me.Kit, vid.Value);  // (the variants sit after the fourth weapon: picks 4 and 5 for the Soldier DPS)
                    continue;
                }
                if (got)
                    Ui.Label(new Rect(c.x + 10f, c.y + 44f, c.width - 20f, 16f), "UNLOCKED", 11, col, TextAnchor.MiddleLeft, true);
                else
                {
                    float lw2 = Ui.TextWidth("LOCKED", 11, true) - 6f;
                    Ui.Icon(new Rect(c.x + 10f, c.y + 44f, 12f, 12f), PixelArt.Get("ui_lock"), new Color(1f, 1f, 1f, 0.5f));
                    Ui.Label(new Rect(c.x + 26f, c.y + 42f, lw2 + 14f, 16f), "LOCKED", 11, dim, TextAnchor.MiddleLeft, true);
                }
                Ui.Label(new Rect(c.x + 10f, c.y + 62f, c.width - 20f, 44f), "Effect coming soon", 12, dim, TextAnchor.UpperLeft, false, true);
            }
            ascBuyRect = default;
            if (cost >= 0)
            {
                bool afford = prof.Cores >= cost;
                var buy = new Rect(win.center.x - 90f, win.yMax - 58f, 180f, 24f);
                var bc = afford ? CrtStyle.Gold : dim;
                bool hover = buy.Contains(Event.current.mousePosition);
                CrtKit.SoftBox(buy, bc, afford, hover && afford, false);
                Ui.Label(buy, "UNLOCK " + Numerals[owned] + "  -  " + cost + " CORES", 11, afford ? CrtKit.SoftText(bc, hover) : dim, TextAnchor.MiddleCenter, true);
                if (afford) ascBuyRect = buy;
            }
            Ui.Label(new Rect(win.x, win.yMax - 26f, win.width, 18f), "CLICK ANYWHERE ELSE TO CLOSE", 10, CrtStyle.Dim, TextAnchor.MiddleCenter, true);
        }

        /// One detail box for whichever role, class, weapon, ability or ultimate was clicked last: the kind and name on the left, the
        /// number tiles on the right, a rule, then the description (and what mastering it adds, for an ability or ultimate).
        void DrawDetailBox(Rect r, LobbyEntry me, WeaponDef wdef, AbilityDef ability, AbilityDef ult)
        {
            if (r.height < 90f)
                return;
            bool calm = fxReduced;
            Ui.Fill(r, CrtStyle.Ink.WithAlpha(0.04f));
            CrtKit.Frame(r, 1f, CrtStyle.Ink.WithAlpha(0.35f));
            var inner = new Rect(r.x + 14f, r.y + 8f, r.width - 28f, r.height - 16f);
            bool rolePage = detailSel == DetailRole, classPage = detailSel == DetailClass && me.Role != Role.Wildcard;
            if (detailSel == DetailClass && !classPage)
                rolePage = true;  // (a Wildcard has no class: its role)
            var roleDef = Defs.Get(me.Role);
            string kind = rolePage ? "ROLE" : classPage ? "CLASS" : detailSel == 1 ? "ABILITY" : detailSel == 2 ? "ULTIMATE" : "WEAPON";
            string name = rolePage ? roleDef.Name : classPage ? Defs.KitName(me.Kit) : detailSel == 1 ? ability.Name : detailSel == 2 ? ult.Name : wdef.Name;
            var tiles = new System.Collections.Generic.List<string[]>();
            if (rolePage || classPage)
            {
                float hpMult = classPage ? Defs.KitHpMult(me.Kit) : 1f, spMult = classPage ? Defs.KitSpeedMult(me.Kit) : 1f;
                tiles.Add(new[] { Mathf.RoundToInt(roleDef.Hp * hpMult).ToString(), "HEALTH" });
                float shield = Game.StartShield(me.Role, classPage ? me.Kit : Kit.Soldier);
                if (shield > 0f)
                    tiles.Add(new[] { ((int)shield).ToString(), "SHIELD" });  // Ironhide, plus the Knight's Chainmail on its class page (Ironhide.cs)
                tiles.Add(new[] { Mathf.RoundToInt(roleDef.Speed * spMult).ToString(), "SPEED" });
            }
            else if (detailSel == 0)
            {
                if (wdef.Companion != MinionKind.None && wdef.CompanionCount > 0)
                    tiles.Add(new[] { wdef.CompanionCount.ToString(), "COMPANIONS" });
                if (wdef.Damage > 0f)
                    tiles.Add(new[] { Mathf.RoundToInt(wdef.Damage).ToString(), wdef.Melee ? "PER SWING" : "PER HIT" });
                if (wdef.FireInterval > 0f)
                    tiles.Add(new[] { (1f / wdef.FireInterval).ToString(wdef.FireInterval >= 0.5f ? "0.0" : "0"), wdef.Melee ? "SWINGS / S" : "SHOTS / S" });
            }
            else
            {
                var a = detailSel == 1 ? ability : ult;
                tiles.Add(new[] { a.Cooldown.ToString("0.#") + " s", detailSel == 2 ? "TO CHARGE" : "COOLDOWN" });
                if (a.ExtraCharges > 0)
                    tiles.Add(new[] { (1 + a.ExtraCharges).ToString(), "CHARGES" });
                if (a.HealthCost > 0f)
                    tiles.Add(new[] { Mathf.RoundToInt(a.HealthCost * 100f) + "%", a.CostsCurrent ? "OF CURRENT HP" : "OF MAX HP" });
            }
            float tileW = 92f, tw = tiles.Count * tileW + Mathf.Max(0, tiles.Count - 1) * 6f;
            SpecTiles(new Rect(inner.xMax - tw, inner.y, tw, 38f), tiles, calm);
            var head = new Rect(inner.x, inner.y, inner.width - tw - 12f, 40f);
            SpecHeader(head, kind, name, calm);
            if (detailSel == 0 && wdef.Id == WeaponId.Vowguard && vgEditable)
                DrawVgEditKey(new Rect(head.xMax - 120f, inner.y + 4f, 120f, 30f), calm);  // opens the chain editor (VowguardUi.cs)
            Ui.Fill(new Rect(inner.x, inner.y + 46f, inner.width, 1f), CrtStyle.Ink.WithAlpha(0.25f));
            var body = new Rect(inner.x, inner.y + 54f, inner.width, inner.height - 54f);
            var text = CrtStyle.SpecText;
            if (rolePage || classPage)
                FitText(body, rolePage ? roleDef.Desc : KitBlurb(me.Kit), 13, text);
            else if (detailSel == 0)
                FitText(body, KeyText.Fill(wdef.Desc), 13, text);
            else
                DrawDescAndMastery(body, KeyText.Fill(detailSel == 1 ? ability.Desc : ult.Desc), detailSel == 1 ? ability.Id : ult.Id, 13, text);
        }

        // How many slots each loadout row shows; the ones past the real content are locked ("Coming soon").
        const int RoleSlots = 4, ClassSlots = 8, WeaponSlots = 4, AbilitySlots = 4;

        string lockedTipText = "Coming soon";
        const string WildcardLockText = "Win a run as a Tank, a Healer and a DPS to unlock";
#pragma warning disable 0429  // (while a ForTesting switch is true, the rest of its || is unreachable)
        const bool WildcardUnlockedForTesting = true;  // TODO: set false on release so the Profile.WildcardUnlocked requirement applies
        bool WildcardOpen => WildcardUnlockedForTesting || game.Profile == null || game.Profile.WildcardUnlocked;
        const bool EngineerUnlockedForTesting = true;  // the owner's call (Nov 18): open by default for now; set false so Profile.EngineerUnlocked (win a run) applies
        bool EngineerOpen => EngineerUnlockedForTesting || game.Profile == null || game.Profile.EngineerUnlocked;
#pragma warning restore 0429
        /// A class this profile hasn't unlocked yet (the Engineer: win a run).
        bool KitOpen(Kit k) => k != Kit.Engineer || EngineerOpen;
        const string EngineerLockText = "Engineer: win a run to unlock";

        Rect lockedTip;          // the locked slot under the mouse, if any (its tooltip is drawn last, on top)
        bool lockedTipOn;

        /// A slot for content still to come: dim, dashed, the real padlock and "LOCKED". Hovering shows "Coming soon" (or `tip`).
        void LockedSlot(Rect r, string tip = null, bool stack = false)
        {
            if (LobbyKit.Locked(r, fxReduced, stack || r.width < 100f))
            {
                lockedTip = r;
                lockedTipOn = true;
                lockedTipText = tip ?? "Coming soon";
            }
        }

        bool detailSecond;  // the detail box and the preview show the Wildcard ability (the last ability clicked was the 2nd)

        /// A Wildcard slot's name: 0 the weapon, 1 the 1st ability, 2 the second, 3 the ultimate.
        static string ChipName(LobbyEntry me, int i, int second) =>
            i == 0 ? Defs.Weapon(Role.Wildcard, Kit.Soldier, me.Weapon).Name
            : i == 3 ? Upgrades.Ability(me.UltId).Name : Upgrades.Ability(Upgrades.FirstAbility(Role.Wildcard, Kit.Soldier, i == 1 ? me.Ability : second)).Name;

        /// The row whose picked key the preview is playing: 0 the weapon (also on the role and class pages), 1 the ability, 2 the ultimate.
        int PlayingRow(LobbyEntry me) => detailSel == 1 || detailSel == 2 ? detailSel : 0;

        /// A small pixel play triangle pointing right, h px tall, its left edge at x.
        static void PlayTriangle(float x, float cy, float h, Color c)
        {
            for (int k = 0; k < h / 2f; k++)
            {
                float half = h / 2f - k;
                Ui.Fill(new Rect(x + k, Mathf.Round(cy - half), 1f, half * 2f), c);
            }
        }

        /// The "now playing" mark on the key the preview is showing: a play triangle by the name and a playhead sweeping
        /// along the key's bottom edge, in the role's colour (calm: the bar stands full).
        void LiveKeyMark(Rect b, Color c, float t, bool calm)
        {
            if (Event.current.type != EventType.Repaint)
                return;
            var track = new Rect(b.x + 2f, b.yMax - 4f, b.width - 4f, 2f);
            Ui.Fill(track, c.WithAlpha(0.3f));
            float head = track.x + track.width * (calm ? 1f : (t / 1.8f) % 1f);
            const int segs = 16;
            for (int k = 0; k < segs; k++)  // the trail behind the head, fading
            {
                float sl = Mathf.Max(track.x, head - (k + 1) * 3f), sr = Mathf.Min(head - k * 3f, track.xMax);
                if (sr <= sl)
                    break;
                Ui.Fill(new Rect(sl, track.y, sr - sl, track.height), c.WithAlpha(1f - k / (float)segs));
            }
            Ui.Fill(new Rect(head - 1f, track.y - 1f, 2f, 4f), Color.Lerp(c, Color.white, 0.6f));
            PlayTriangle(b.x + 6f, b.center.y, 8f, c.WithAlpha(0.9f));
        }

        /// A small pixel chevron pointing left (dir -1) or right (1), centred on c.
        static void Chevron(Vector2 c, int dir, Color col)
        {
            for (int i = 0; i < 5; i++)
            {
                float off = (2 - Mathf.Abs(i - 2)) * 2f * dir;
                Ui.Fill(new Rect(Mathf.Round(c.x + off - 1f), Mathf.Round(c.y - 5f + i * 2f), 2f, 2f), col);
            }
        }

        /// The small "1" / "2" tag on a Wildcard ability key: which ability slot it's in.
        static void SlotBadge(Rect r, int slot, Color c)
        {
            Ui.Fill(r, c);
            Ui.Label(r, slot.ToString(), 9, CrtStyle.SlotBadgeInk, TextAnchor.MiddleCenter, true);
        }

        /// A dark card with a dashed rim: the look of everything locked (the Perks tab's empty slots).
        static void DashedCard(Rect r)
        {
            Ui.Pill(r, CrtStyle.LockedCard.WithAlpha(0.85f));
            var dash = new Color(1f, 1f, 1f, 0.14f);
            for (float dx = r.x + 6f; dx < r.xMax - 6f; dx += 8f)
            {
                float len = Mathf.Min(4f, r.xMax - 6f - dx);
                Ui.Fill(new Rect(dx, r.y, len, 1f), dash);
                Ui.Fill(new Rect(dx, r.yMax - 1f, len, 1f), dash);
            }
            for (float dy = r.y + 6f; dy < r.yMax - 6f; dy += 8f)
            {
                float len = Mathf.Min(4f, r.yMax - 6f - dy);
                Ui.Fill(new Rect(r.x, dy, 1f, len), dash);
                Ui.Fill(new Rect(r.xMax - 1f, dy, 1f, len), dash);
            }
        }

        const int AscensionsPerWeapon = Variants.Tiers;
        static readonly string[] Numerals = { "I", "II", "III", "IV", "V" };

        /// The "Coming soon" tooltip over the hovered locked slot (call after everything else is drawn).
        void DrawLockedTip()
        {
            if (!lockedTipOn)
                return;
            string text = lockedTipText;
            if (holoTips)
            {
                DrawHoloChip(lockedTip, text);
                return;
            }
            float w = Ui.TextWidth(text, 14, true) + 22f, h = 30f;
            var tip = new Rect(lockedTip.center.x - w / 2f, lockedTip.y - h - 6f, w, h);
            if (tip.y < 4f)
                tip.y = lockedTip.yMax + 6f;
            tip.x = Mathf.Clamp(tip.x, 4f, W - w - 4f);
            Ui.Fill(tip, CrtStyle.Bg.WithAlpha(0.98f));
            Ui.Fill(tip, CrtStyle.Ink.WithAlpha(0.09f));
            CrtKit.Frame(tip, 1f, CrtStyle.Ink.WithAlpha(0.75f));
            CrtUi.Text(tip, text, 14, CrtStyle.Ink, TextAnchor.MiddleCenter, true, fxReduced);
        }

        /// An ability's description with what mastering it (level 5) adds under it in gold, both always shown in r: when
        /// they don't fit, the text gets smaller (down to 9), then the description is shortened with "…" (the mastery
        /// line comes first: it's the part people look for). centre: centred, without the star (upgrade cards).
        void DrawDescAndMastery(Rect r, string desc, AbilityId id, int size, Color descColor, bool centre = false)
        {
            var align = centre ? TextAnchor.UpperCenter : TextAnchor.UpperLeft;
            string cap = Game.Capstone(id);
            GUI.BeginGroup(r);
            if (string.IsNullOrEmpty(cap))
            {
                Ui.Label(new Rect(0f, 0f, r.width, Ui.TextHeight(desc, size, r.width)), desc, size, descColor, align, false, true);
                GUI.EndGroup();
                return;
            }
            string mastery = "Mastered (mastery 5): " + cap, descFull = desc;
            float starW = centre ? 0f : 14f;
            int s = size, ms = Mathf.Max(9, size - 1);
            float dh = Ui.TextHeight(desc, s, r.width), mh = Ui.TextHeight(mastery, ms, r.width - starW);
            while (dh + 3f + mh > r.height && s > 9)
            {
                s--;
                ms = Mathf.Max(9, s - 1);
                dh = Ui.TextHeight(desc, s, r.width);
                mh = Ui.TextHeight(mastery, ms, r.width - starW);
            }
            if (dh + 3f + mh > r.height)
            {
                desc = Shorten(desc, s, r.width, r.height - 3f - mh);
                float line = Ui.TextHeight("A", ms, 999f);  // one line, as the label measures it (with its padding)
                if (desc.Length == 0 && r.height >= 2f * line - 6f)
                {
                    // Very tight: a line each, both cut short, rather than losing the description altogether.
                    mastery = Shorten(mastery, ms, r.width - starW, line);
                    mh = line;
                    desc = Shorten(descFull, s, r.width, Mathf.Max(line, r.height - mh));
                    if (desc.Length > 0)
                        dh = Ui.TextHeight(desc, s, r.width);
                }
                dh = desc.Length > 0 ? Ui.TextHeight(desc, s, r.width) : 0f;
            }
            if (desc.Length > 0)
                Ui.Label(new Rect(0f, 0f, r.width, dh), desc, s, descColor, align, false, true);
            float my = desc.Length > 0 ? Mathf.Min(dh + 3f, r.height - mh) : 0f;
            if (!centre)
                Ui.Icon(new Rect(0f, my + 1f, 10f, 10f), PixelArt.Get("ui_star"), CrtStyle.Gold);
            Ui.Label(new Rect(starW, my, r.width - starW, mh), mastery, ms, CrtStyle.MasteryGold, align, false, true);
            GUI.EndGroup();
        }

        /// One line of text that always stays inside r: smaller text first (down to minSize), then cut short with "…".
        /// A name on one line: smaller text first, then cut short, like DrawOneLine, drawn in their name effect.
        void DrawNameLine(Rect r, string text, int size, int minSize, int fx, float t)
        {
            int s = size;
            while (s > minSize && Ui.TextWidth(text, s, true) > r.width)
                s--;
            if (Ui.TextWidth(text, s, true) > r.width)
            {
                int n = text.Length;
                while (n > 1 && Ui.TextWidth(text.Substring(0, n).TrimEnd() + "…", s, true) > r.width)
                    n--;
                text = text.Substring(0, n).TrimEnd() + "…";
            }
            DrawName(r, text, s, fx, t, Color.white);
        }

        static void DrawOneLine(Rect r, string text, int size, int minSize, Color color, bool bold)
        {
            int s = size;
            while (s > minSize && Ui.TextWidth(text, s, bold) > r.width)
                s--;
            if (Ui.TextWidth(text, s, bold) > r.width)
            {
                int n = text.Length;
                while (n > 1 && Ui.TextWidth(text.Substring(0, n).TrimEnd() + "…", s, bold) > r.width)
                    n--;
                text = text.Substring(0, n).TrimEnd() + "…";
            }
            Ui.Label(r, text, s, color, TextAnchor.MiddleLeft, bold);
        }

        /// Wrapped text that always stays inside r: smaller text first (down to 10), then cut short with "…".
        void FitText(Rect r, string text, int size, Color color)
        {
            int s = size;
            while (s > 10 && Ui.TextHeight(text, s, r.width) > r.height)
                s--;
            if (Ui.TextHeight(text, s, r.width) > r.height)
                text = Shorten(text, s, r.width, r.height);
            GUI.BeginGroup(r);
            Ui.Label(new Rect(0f, 0f, r.width, r.height), text, s, color, TextAnchor.UpperLeft, false, true);
            GUI.EndGroup();
        }

        /// The text cut at a word and ended with "…" so it fits in height h (empty if not even a line does).
        /// Shorten's answers, kept since the same texts are measured every repaint (cleared when it grows past 256).
        static readonly System.Collections.Generic.Dictionary<ShortenKey, string> shortened = new System.Collections.Generic.Dictionary<ShortenKey, string>();

        struct ShortenKey : IEquatable<ShortenKey>
        {
            public string Text; public int Size; public float W, H;
            public bool Equals(ShortenKey o) => Size == o.Size && W == o.W && H == o.H && Text == o.Text;
            public override bool Equals(object o) => o is ShortenKey && Equals((ShortenKey)o);
            public override int GetHashCode() => ((Text.GetHashCode() * 31 + Size) * 31 + W.GetHashCode()) * 31 + H.GetHashCode();
        }

        static string Shorten(string text, int size, float width, float h)
        {
            var key = new ShortenKey { Text = text, Size = size, W = width, H = h };
            string got;
            if (shortened.TryGetValue(key, out got))
                return got;
            if (shortened.Count >= 256)
                shortened.Clear();
            return shortened[key] = ShortenNow(text, size, width, h);
        }

        static string ShortenNow(string text, int size, float width, float h)
        {
            var words = text.Split(' ');
            for (int n = words.Length - 1; n > 0; n--)
            {
                string t = string.Join(" ", words, 0, n).TrimEnd(',', '.', ';', ':') + "…";
                if (Ui.TextHeight(t, size, width) <= h)
                    return t;
            }
            return "";
        }

        void SpecHeader(Rect col, string eyebrow, string name, bool calm)
        {
            Ui.Label(new Rect(col.x, col.y - 1f, col.width, 16f), eyebrow, 13, CrtStyle.Dim, TextAnchor.MiddleLeft, true);
            LobbyKit.Fit(new Rect(col.x, col.y + 12f, col.width, 28f), name, 20, 13, Color.white, TextAnchor.MiddleLeft, calm);
        }

        /// A row of number tiles, a gold value over a small caption, sharing the row's width.
        static void SpecTiles(Rect row, System.Collections.Generic.List<string[]> tiles, bool calm)
        {
            if (tiles.Count == 0)
                return;
            float tw = (row.width - 6f * (tiles.Count - 1)) / tiles.Count;
            for (int i = 0; i < tiles.Count; i++)
                LobbyKit.Tile(new Rect(row.x + i * (tw + 6f), row.y, tw, row.height), tiles[i][0], tiles[i][1], calm);
        }

        void PickShowcaseFire(bool alt)
        {
            showcaseAlt = alt;
            if (detailSel == 1 || detailSel == 2)
                detailSel = 0;  // off the ability or ultimate: the weapon's page, and the preview back on the weapon
        }

        /// The live mini-arena on the hero card: your loadout in action on the stage (the loop picked in the strip under it), the
        /// strip's four loops drawn as schematics (ShowcaseDeck.cs).
        void DrawShowcase(LobbyEntry me, Rect view, Color roleColor)
        {
            if (uiGlBlocked && !pieceGlOn)
                return;  // (pieceGlOn: the lobby's entrance fades the preview in with the loadout)
            // the lobby sliding away as a run launches: no live preview (it would start up again) (LaunchIntro.cs)
            int shown = ShownAbility(me);
            showcaseHasAlt = ShowcaseAlt.Has(Defs.Weapon(me.Role, me.Kit, me.Weapon).Id);
            deckStage = DeckSlotFor(detailSel);  // what you last clicked (a weapon, an ability or the ultimate) is on the stage (the role and class pages: the weapon)
            int pw = me.Weapon, pu = me.Ult;
            if (me.Role == Role.Wildcard && wildPickOpen >= 0 && wildHoverSlot >= 0)  // the Wildcard's pick window: play the hovered option (WildcardPicksMockup.cs)
            {
                if (wildHoverSlot == 0) { pw = wildHoverVal; deckStage = DeckMain; }
                else if (wildHoverSlot == 3) { pu = wildHoverVal; deckStage = DeckUlt; }
                else { shown = wildHoverVal; deckStage = DeckAbility; }
                showcaseHasAlt = ShowcaseAlt.Has(Defs.Weapon(me.Role, me.Kit, pw).Id);
                if (deckStage == DeckMain && showcaseAlt && showcaseHasAlt)
                    deckStage = DeckAlt;
            }
            ShowDeck(me, pw, shown, pu);
            showcaseSeen = Time.unscaledTime;
            var glow = ShowcaseGlow(roleColor);
            DrawDeckThumbs(view, glow);
            if (showcase == null)
                return;
            var whole = view;
            view = DeckStage(view);
            if (!BeginUiGl())
                return;
            var rc = roleColor.ToRgba(1f);
            var sg = showcase.Game;
            var shot = ShowcaseShot(view);
            UiClip(view);
            if (PwOn)  // (through the 3D view's camera: Views/ThreeD/PreviewPane.cs)
                PwShow("showcase", shot, view, () => DrawShowcaseScene(sg, shot, view, glow.ToRgba(1f), rc));
            else
            {
                UiModelAt(shot.On - shot.At * shot.Zoom, shot.Zoom);
                DrawShowcaseScene(sg, shot, view, glow.ToRgba(1f), rc);
            }
            UiModelAt(V2.Zero, 1f);
            UiClip(view);
            // A thin frame in the role's colour round the whole window, and a fainter line between the stage and the strip.
            UiNoClip();
            var edge = rc.WithAlpha(0.45f);
            Line(new V2(whole.x, whole.y), new V2(whole.xMax, whole.y), 1.5f, edge);
            Line(new V2(whole.x, whole.yMax), new V2(whole.xMax, whole.yMax), 1.5f, edge);
            Line(new V2(whole.x, whole.y), new V2(whole.x, whole.yMax), 1.5f, edge);
            Line(new V2(whole.xMax, whole.y), new V2(whole.xMax, whole.yMax), 1.5f, edge);
            Line(new V2(view.x, view.yMax), new V2(view.xMax, view.yMax), 1f, rc.WithAlpha(0.3f));
            EndUiGl();
            if (fxOn && fxNumbers)
                DrawJuiceNumbers(new Rect(view.x, view.y + 40f, view.width, view.height - 72f), shot);  // the run's damage numbers off the dummies (Juice.cs), clear of the caption and the keys
        }

        /// How the stage is framed: from where you stand to the furthest dummy; in 3D on its turntable, at each turn as close as that fits
        /// (the way you face runs up the tall window, or across it). Between BeginUiGl and EndUiGl.
        PwShot ShowcaseShot(Rect view)
        {
            float far = showcase.Extent;
            var shot = new PwShot { At = Showcase.Home + new V2(0f, -far / 2f), On = new V2(view.center.x, view.center.y) };
            if (PwOn)
            {
                shot.Tilt = PwTiltStage;
                shot.Up = 22f;
                shot = PwOnTable(shot, "showcase", 0, view);
                float tilt = PwTiltStage * Mathf.Deg2Rad, up = far * Mathf.Abs(Mathf.Cos(shot.Turn)), across = far * Mathf.Abs(Mathf.Sin(shot.Turn));
                float high = (view.height - 56f) / ((up + 50f) * Mathf.Cos(tilt) + 60f * Mathf.Sin(tilt));  // (clear of the caption and the keys)
                shot.Zoom = Mathf.Min(1.6f, Mathf.Min(high, view.width / (across + 90f))) * showcaseZoom;
            }
            else
                shot.Zoom = Mathf.Min(1.1f, view.height / (far + 120f)) * showcaseZoom;  // (the stage is shorter than the old window: framed a little tighter)
            return shot;
        }

        /// The stage itself: its floor and the little fight on it (`sg`), as a run draws them.
        void DrawShowcaseScene(Game sg, PwShot shot, Rect view, Rgba glow, Rgba rc)
        {
            DrawShowcaseFloor(shot.At, view, shot.Zoom, glow);
            Circle(Showcase.Home, 46f, rc.WithAlpha(0.08f), 32);  // where you stand
            var real = game;
            game = sg;  // the drawing code reads `game`
            bool muffle = false, hush = false;
            if (sounds != null)
            {
                muffle = sounds.Muffle;
                hush = sounds.Hush;
                sounds.Muffle = true;  // sounds the look code plays while drawing the preview come out muffled (the MUTE key: not at all)
                sounds.Hush = showcaseMute;
            }
            try
            {
                // Visual effects (Juice.cs) follow the preview while the lobby is up: the new shot looks, trails,
                // sparks, bullet endings and hit flashes, and the glow pass (melee energy, bullet and blast glows), all
                // clipped to the window (soft gradients too: ClippedVTri).
                bool fx = fxOn;  // (the preview only shows in the lobby, so no match is drawn alongside it)
                if (fx)
                {
                    if (!showcasePaused || juiceGame != sg)
                        UpdateJuice();  // (PAUSE holds the effects and damage numbers still too)
                    DrawJuiceFloor();
                }
                else if (!showcasePaused)
                    TickWalks();
                if (!showcasePaused)
                    StepFlameStreamLook();  // the stream weapons' chains on this stage (FlameStreamLook.cs)
                DrawArenaContents(sg.AnimT);
                if (fx)
                    DrawJuiceParts();
                DrawArenaOver(sg.AnimT);  // the Deployable Turret, the Attack Helicopter... (WorldRenderer.cs)
                if (fx)
                    AddGlow();  // the added light, as in the arena (Juice.cs)
                DrawPlayerOverlays(sg.AnimT, V2.Zero, false);  // each weapon's pips, meters and charges, as in a run (WorldRenderer.cs; no aim line: the preview aims itself)
            }
            finally
            {
                game = real;
                if (sounds != null)
                {
                    sounds.Muffle = muffle;
                    sounds.Hush = hush;
                }
            }
        }

        /// The preview window's floor: dark, no grid (3D: a faint one, so it reads as a floor), a soft pool of light round where you stand in `glow`
        /// (the role's colour, or the hue picked with the wheel key: ShowcaseGlow).
        void DrawShowcaseFloor(V2 focus, Rect view, float zoom, Rgba glow)
        {
            float hw = view.width / 2f / zoom + 64f, hh = view.height / 2f / zoom + 64f;
            if (Pv3D)
            {
                hh = hh / Mathf.Cos(PwTiltStage * Mathf.Deg2Rad) * 1.4f;  // (a tipped camera sees further up the floor)
                float c = Mathf.Abs(Mathf.Cos(camAng)), s = Mathf.Abs(Mathf.Sin(camAng)), w = hw;
                hw = w * c + hh * s;  // (turned: the box round it)
                hh = w * s + hh * c;
            }
            FillRect(focus.X - hw, focus.Y - hh, hw * 2f, hh * 2f, CrtStyle.ShowcaseFloor.ToRgba(0.95f));
            if (Pv3D)
                PwFloorGrid(focus, hw, hh, glow);
            FanGradient(Showcase.Home, 300f, glow.WithAlpha(0.24f), glow.WithAlpha(0f), 48);
            FanGradient(Showcase.Home, 130f, new Rgba(1f, 1f, 1f, 0.05f), new Rgba(1f, 1f, 1f, 0f), 32);
        }

        /// The preview's light: the role's colour until a hue is picked (showcaseHue >= 0, kept in PlayerPrefs).
        Color ShowcaseGlow(Color roleColor)
        {
            if (!showcaseHueLoaded)
            {
                showcaseHue = PlayerPrefs.GetFloat("showcase_hue", -1f);
                showcaseHueLoaded = true;
            }
            return showcaseHue < 0f ? roleColor : Color.HSVToRGB(showcaseHue, 0.7f, 1f);
        }

        void SetShowcaseHue(float h)
        {
            showcaseHue = h;
            PlayerPrefs.SetFloat("showcase_hue", h);
        }

        /// The wheel key's face: twelve hue dots round a ring, the picked colour in the middle.
        void DrawHueWheel(Rect r, Color now)
        {
            var c = r.center;
            const float R = 5.5f, D = 2.6f;
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * Mathf.PI * 2f;
                var at = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * R;
                Ui.Fill(new Rect(at.x - D / 2f, at.y - D / 2f, D, D), Color.HSVToRGB(i / 12f, 0.75f, 1f));
            }
            Ui.Fill(new Rect(c.x - 2f, c.y - 2f, 4f, 4f), now);
        }

        /// The gear menu's LIGHT row: a rainbow strip to drag along and a ROLE key (back to the role's colour). box: on its own dark panel.
        void DrawHuePanel(Rect panel, Color roleColor, bool box = true)
        {
            var e = Event.current;
            if (box)
            {
                Ui.Fill(panel, new Color(0f, 0f, 0f, 0.75f));
                Ui.RectEdge(panel, 1f, CrtStyle.Ink.WithAlpha(0.45f));
            }
            var strip = new Rect(panel.x + 8f, panel.y + 8f, panel.width - 66f, panel.height - 16f);
            const int Segs = 36;
            for (int i = 0; i < Segs; i++)
                Ui.Fill(new Rect(strip.x + strip.width * i / Segs, strip.y + 3f, strip.width / Segs + 0.5f, strip.height - 6f), Color.HSVToRGB((i + 0.5f) / Segs, 0.7f, 1f));
            if (e.type == EventType.MouseDown && e.button == 0 && strip.Contains(e.mousePosition))
                showcaseHueDrag = true;
            if (e.type == EventType.MouseUp)
                showcaseHueDrag = false;
            if (showcaseHueDrag && (e.type == EventType.MouseDown || e.type == EventType.MouseDrag))
            {
                SetShowcaseHue(Mathf.Clamp01((e.mousePosition.x - strip.x) / strip.width));
                e.Use();
            }
            if (showcaseHue >= 0f)  // the thumb: a white frame round the picked colour
            {
                float tx = strip.x + strip.width * showcaseHue;
                var th = new Rect(tx - 3f, strip.y, 6f, strip.height);
                Ui.Fill(th, Color.HSVToRGB(showcaseHue, 0.7f, 1f));
                Ui.RectEdge(th, 1.5f, Color.white);
            }
            var roleKey = new Rect(panel.xMax - 52f, panel.y + 6f, 44f, panel.height - 12f);
            if (DkTintKey(roleKey, "ROLE", roleColor, showcaseHue < 0f, 10))
                SetShowcaseHue(-1f);
        }

        /// The loadout preview runs only while the hero card is on screen.
        void ShowcaseFixedStep(float dt)
        {
            bool warming = session.Screen == AppScreen.Lobby && OnModeScreen && !LobbyLeaving;
            if (warming && !ShowcaseHeldBack)
                WarmShowcase();  // built while the Game Mode screen is up, so the lobby doesn't build a whole Game on its first frame
            if (session.Screen != AppScreen.Lobby || Time.unscaledTime - showcaseSeen > 0.5f)
            {
                StopDeck();
                return;
            }
            StepDeck(dt, warming);  // (its sounds play muffled, as if heard through the preview window's glass)
        }

        /// The Game Mode screen: start your loadout's preview now (not drawn) and keep it alive, so the lobby opens onto a ready one
        /// (one loop a frame, the stage's first: ShowDeck).
        void WarmShowcase()
        {
            LobbyEntry me;
            if (!session.Lobby.TryGetValue(session.MyId, out me))
                return;
            showcaseHasAlt = ShowcaseAlt.Has(Defs.Weapon(me.Role, me.Kit, me.Weapon).Id);
            ShowDeck(me, me.Weapon, ShownAbility(me), me.Ult);
            showcaseSeen = Time.unscaledTime;
        }

        static float maxWeaponDps;
        static float MaxWeaponDps
        {
            get
            {
                if (maxWeaponDps <= 0f)
                    foreach (var w in Defs.Weapons)
                        maxWeaponDps = Mathf.Max(maxWeaponDps, Defs.WeaponDps(w.Id));
                return Mathf.Max(1f, maxWeaponDps);
            }
        }

        // --- Actions under the party -------------------------------------------------

        readonly float[] lobbyActHover = new float[2];  // Ready, Start (DlHover)

        /// Ready and Start, the two big keys at the bottom of the party column (a guest's Ready takes the Start slot). Ready is lit
        /// once you are ready; Start is dim and dashed until everyone is.
        void DrawLobbyActions(LobbyEntry me)
        {
            const float lx = PartyX, lw = PartyW;
            bool host = session.IsHost, calm = fxReduced;
            bool ready = me != null && me.Ready;
            var readyRect = host ? new Rect(lx, LobbyReadyY, lw, LobbyReadyH) : new Rect(lx, LobbyStartY, lw, LobbyStartH);
            // The main menu's program keys (DeskMenu.cs), inside their slant: Ready green and lit once you are, Start gold once
            // everyone is and dim until then.
            if (DlProgramKey(lobbyActHover, 0, new Rect(readyRect.x + 14f, readyRect.y, readyRect.width - 28f, readyRect.height), 13, ready ? "READY!" : "READY?",
                    ready ? "Click again to change your loadout" : "Click once your loadout is set", null, ready ? CrtStyle.Good : (Color?)null, ready ? 1f : 0f, 1f, true))
                session.RequestReady(!ready);
            int waiting = 0;  // other players who aren't ready yet
            foreach (var e in session.Lobby.Values)
                if (!e.Ready && e.Id != session.MyId)
                    waiting++;
            // Only with other players: who you're waiting on, or that everyone's ready.
            string note = session.Lobby.Count < 2 ? ""
                : waiting > 0 ? "Waiting for " + waiting + " player" + (waiting == 1 ? "" : "s") + " to ready up"
                : !ready ? "" : host ? "Everyone's ready" : "Everyone's ready: waiting for the host to start";
            if (note.Length > 0)
                CrtUi.Text(new Rect(lx, readyRect.y - 30f, lw, 24f), note, 14, waiting == 0 ? CrtStyle.Ink : CrtStyle.Dim, TextAnchor.MiddleCenter, true, calm);
            if (host)
            {
                bool startOn = session.AllReady && (!session.HuntMode || (session.LobbyHunt != null)) && !session.TrainingMode;  // (a locked hunt can't start; Training starts from its page)
                if (DlProgramKey(lobbyActHover, 1, new Rect(lx + 14f, LobbyStartY, lw - 28f, LobbyStartH), 0, "START",
                        startOn ? "Everyone's ready: start the run" : session.TrainingMode ? "Training starts from its page" : "Waits for everyone to ready up",
                        null, startOn ? CrtStyle.Gold : CrtStyle.Dim, startOn ? 0.35f : 0f, 1f, startOn))
                    session.StartMatch();
            }
        }
    }
}
