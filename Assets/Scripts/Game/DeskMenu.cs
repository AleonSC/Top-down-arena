using UnityEngine;

namespace Arena
{
    /// The digital main menu of the 3D desk (Docs/DeskMenu3D.md): what the monitor's glass shows once a disk is in and the camera
    /// has zoomed in, filling the screen. It wears the lobby's CRT (LobbyCrt.cs: the dark blue screen behind, scanlines, glass and
    /// bezel over it) and the loadout's widgets (DevKit.cs: boxes, keys, headings): the title; PROGRAMS down the left (PLAY, JOIN
    /// GAME, WIKI, SETTINGS; 1-4 on the keyboard) with QUIT at the foot; the page each opens in the box in the middle (the bay's own
    /// pages: the saved runs, Join, the Wiki, Settings; MenuMachine.cs DrawBayScreen); your profile card on the right (click it for
    /// your profile), and the drive with EJECT DISK (Delete), which plays the disk's way back out to Who's playing? (DeskScene.cs).
    public partial class ArenaApp
    {
        static Rect DeskMenuKey(int i) => i == 0 ? new Rect(48f, 288f, 344f, 64f) : new Rect(48f, 288f + 14f + i * 62f, 344f, 50f);
        static readonly Rect DeskQuitKey = new Rect(48f, 614f, 344f, 50f);
        static readonly Rect DeskProfileCard = new Rect(886f, 288f, 346f, 132f);
        static readonly Rect DeskEjectKey = new Rect(886f, 476f, 346f, 50f);
        bool deskMenuNoModels;  // drawn clipped (New run's wipe, LobbyCrt.cs): the profile card's figure stays out

        /// A menu key (or its number on the keyboard): the page it opens, or back off it.
        void DeskMenuPick(BayPage p)
        {
            switch (p)
            {
                case BayPage.Play:
                    MenuSound(Sfx.MenuPlay);
                    if (PacSkin)
                        OpenPacman();  // a Pac profile's Play is the Pac-Man game (PacmanUi.cs)
                    else if (menuPlayOpen)
                        PlayPickerBack();
                    else
                        OpenPlayPicker();
                    break;
                case BayPage.Join:
                    MenuSound(Sfx.MenuKey);
                    SetBay(menuJoinOpen ? BayPage.None : BayPage.Join);
                    break;
                case BayPage.Wiki:
                    MenuSound(Sfx.MenuKey);
                    ToggleMenuWiki();
                    break;
                case BayPage.Settings:
                    MenuSound(Sfx.MenuKey);
                    ToggleMenuSettings();
                    break;
            }
        }

        /// A heading over a column, as the loadout's (ROLE, CLASS...): small phosphor capitals and a line running on from them.
        void DeskHeading(float x, float y, float w, string text)
        {
            DkTitle(new Rect(x, y, w, 16f), text, 11);
            float tw = Ui.TextWidth(text, 11, true) + 10f;
            Ui.Fill(new Rect(x + tw, y + 8f, w - tw, 1f), CrtStyle.Ink.WithAlpha(0.3f));
        }

        /// The whole menu (live: it takes clicks; drawn only on the glass while the camera zooms in or out, and under the moves
        /// into the lobby).
        void DrawDeskMenu(bool live)
        {
            float t = Time.unscaledTime;
            var oldAccent = CrtStyle.Accent;
            CrtStyle.Accent = null;  // the blue CRT, as the lobby's New run boot is
            try
            {
                if (!DrawDeskLook(live, t))  // a new look to choose from (DeskMenuLooks.cs)
                    DrawDeskMenuNow(live, t);
            }
            finally { CrtStyle.Accent = oldAccent; }
        }

        void DrawDeskMenuNow(bool live, float t)
        {
            if (Event.current.type == EventType.Repaint)
                DrawLobbyCrtBackNow(1f);  // the screen behind (LobbyCrt.cs)
            // the title, in phosphor, with the drive's line under it
            DkTitle(new Rect(0f, 96f, W, 70f), CrtTitleText, 54, null, TextAnchor.MiddleCenter);
            string name = Profile.Current.Name.Length > 0 ? Profile.Current.Name.ToUpperInvariant() : "DISK";
            Ui.Label(new Rect(0f, 170f, W, 20f), "DRIVE A:  " + name + "  ·  MAIN MENU", 12, CrtStyle.Ink.WithAlpha(0.6f), TextAnchor.MiddleCenter, true);

            // PROGRAMS: the keys down the left, QUIT at the foot
            DeskHeading(48f, 262f, 344f, "PROGRAMS");
            string[] names = { "PLAY", "JOIN GAME", "WIKI", "SETTINGS" };
            BayPage[] pages = { BayPage.Play, BayPage.Join, BayPage.Wiki, BayPage.Settings };
            for (int i = 0; i < names.Length; i++)
            {
                var r = DeskMenuKey(i);
                bool hit = DkKey(r, names[i], i == 0 ? CrtStyle.Gold : Ui.Neutral, bayPage == pages[i], i == 0 ? 22 : 16);
                Ui.Label(new Rect(r.xMax - 30f, r.y + 4f, 24f, 14f), (i + 1).ToString(), 10, CrtStyle.Ink.WithAlpha(0.5f), TextAnchor.MiddleRight, true);
                if (hit && live)
                    DeskMenuPick(pages[i]);
            }
            if (DkKey(DeskQuitKey, "QUIT", CrtStyle.Danger, false, 15) && live)
                QuitWithSound();  // MenuHolo.cs: the tube switching off, then quit

            // the page in the middle: the bay's pages, in a loadout box
            DeskHeading(BayRect.x, 262f, BayRect.width, "SCREEN");
            DkPanel(BayRect);
            if (bayPage != BayPage.None)
            {
                bayShown = bayPage;
                bayK = 1f;
                DrawBayScreen(t, live);
            }
            else
            {
                bayK = 0f;
                bayShown = BayPage.None;
                var c = BayRect;
                DkTitle(new Rect(c.x, c.y + c.height / 2f - 40f, c.width, 30f), "SELECT A PROGRAM", 20, null, TextAnchor.MiddleCenter);
                bool blink = Mathf.FloorToInt(t * 1.6f) % 2 == 0;
                Ui.Label(new Rect(c.x, c.y + c.height / 2f, c.width, 22f), "1 PLAY  ·  2 JOIN GAME  ·  3 WIKI  ·  4 SETTINGS" + (blink ? " _" : "  "), 12, CrtStyle.Ink.WithAlpha(0.7f), TextAnchor.MiddleCenter, true);
            }

            // PROFILE: your card, as the lobby's party cards; DRIVE A: the disk and its eject key
            DeskHeading(DeskProfileCard.x, 262f, DeskProfileCard.width, "PROFILE");
            DrawDeskProfileCard(live, t);
            DeskHeading(DeskEjectKey.x, 450f, DeskEjectKey.width, "DRIVE A");
            if (DkKey(DeskEjectKey, "EJECT DISK", DriveAmber, false, 15) && live && EjectAvailable)
                StartProfEject();
            Ui.Label(new Rect(DeskEjectKey.x, DeskEjectKey.yMax + 8f, DeskEjectKey.width, 18f), name + " READY  ·  DEL", 11, LampGreen, TextAnchor.MiddleCenter, true);
            DrawMenuSecondary(t, live);

            if (Event.current.type == EventType.Repaint)
                DrawLobbyCrtGlassNow(t, 1f);  // scanlines, glass and bezel over it all (LobbyCrt.cs)
        }

        /// Your profile as a lobby party card: the figure, your name, rank and title, the XP to the next rank. Click it for your Profile.
        void DrawDeskProfileCard(bool live, float t)
        {
            var r = DeskProfileCard;
            var p = Profile.Current;
            bool hover = live && r.Contains(Event.current.mousePosition);
            DkPanel(r);
            if (hover)
                Ui.Fill(r, CrtStyle.Ink.WithAlpha(0.06f));
            var face = new Rect(r.x + 14f, r.y + 16f, 64f, 64f);
            DkSub(face);
            if (!deskMenuNoModels && BeginUiGl())  // (not while clipped by a move's wipe: GL ignores the clip)
            {
                UiModelAt(new V2(face.center.x, face.center.y), 0.8f);
                DrawGenericPlayer(t);  // RankUi.cs
                EndUiGl();
            }
            string name = nameText.Length > 0 ? nameText : p.Name;
            int size = 22;
            while (size > 12 && Ui.TextWidth(name, size, true) + 6f > r.width - 110f)
                size--;
            Ui.Label(new Rect(r.x + 92f, r.y + 18f, r.width - 104f, 28f), name, size, CrtStyle.Body, TextAnchor.MiddleLeft, true);
            Ui.Label(new Rect(r.x + 92f, r.y + 46f, r.width - 104f, 18f), Rank.Title(p.RankNow).ToUpperInvariant() + "  ·  RANK " + p.RankNow, 12, CrtStyle.Ink, TextAnchor.MiddleLeft, true);
            var bar = new Rect(r.x + 92f, r.y + 72f, r.width - 110f, 6f);
            DkSub(bar);
            Ui.Fill(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(Rank.Of(p.Xp).Fraction), bar.height), CrtStyle.Ink);
            Ui.Label(new Rect(r.x + 14f, r.yMax - 30f, r.width - 28f, 18f), "YOUR PROFILE  ›", 11, CrtStyle.Ink.WithAlpha(hover ? 1f : 0.6f), TextAnchor.MiddleRight, true);
            if (live && Ui.HitArea(r))
                OpenProfile();
        }
    }
}
