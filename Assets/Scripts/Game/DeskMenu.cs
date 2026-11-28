using UnityEngine;

namespace Arena
{
    /// The digital main menu of the 3D desk (Docs/DeskMenu3D.md): what the monitor's glass shows once a disk is in and the camera
    /// has zoomed in, filling the screen. The title on its CRT glass at the top; PLAY, JOIN GAME, WIKI, SETTINGS and QUIT as lit keys
    /// down the left (1-4 on the keyboard); the page each opens in the panel in the middle (the bay's own pages: the saved runs, Join,
    /// the Wiki, Settings; MenuMachine.cs DrawBayScreen); your profile card on the right (click it for your profile), with EJECT DISK
    /// under it (Delete), which plays the disk's way back out to Who's playing? (DeskScene.cs).
    public partial class ArenaApp
    {
        static Rect DeskMenuKey(int i) => new Rect(150f, 288f + i * 76f, 244f, 64f);
        static readonly Rect DeskEjectKey = new Rect(886f, 456f, 214f, 44f);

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

        /// The whole menu (live: it takes clicks; drawn only on the glass while the camera zooms in or out).
        void DrawDeskMenu(bool live)
        {
            float t = Time.unscaledTime;
            DrawMonitorGlass(TitleAll(CrtTitleText));  // the title on its CRT glass (PcMonitor.cs), no case round it
            // the keys down the left
            string[] names = { "PLAY", "JOIN GAME", "WIKI", "SETTINGS", "QUIT" };
            BayPage[] pages = { BayPage.Play, BayPage.Join, BayPage.Wiki, BayPage.Settings, BayPage.None };
            for (int i = 0; i < names.Length; i++)
            {
                var r = DeskMenuKey(i);
                Color tint = i == 0 ? CrtStyle.Gold : i == 4 ? CrtStyle.Danger : Ui.Neutral;
                bool sel = i < 4 && bayPage == pages[i];
                bool hit = DkKey(r, names[i], tint, sel, i == 0 ? 22 : 17);
                Ui.Label(new Rect(r.xMax - 34f, r.y + 4f, 28f, 16f), i < 4 ? (i + 1).ToString() : "ESC", 10, CrtStyle.Ink.WithAlpha(0.55f), TextAnchor.MiddleRight, true);
                if (!hit || !live)
                    continue;
                if (i < 4)
                    DeskMenuPick(pages[i]);
                else
                    QuitWithSound();  // MenuHolo.cs: the tube switching off, then quit
            }
            // the page in the middle (the bay's pages, without the machine's shutter)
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
                Ui.Label(new Rect(c.x, c.y + c.height / 2f - 40f, c.width, 30f), "SELECT A PROGRAM", 20, CrtStyle.Head, TextAnchor.MiddleCenter, true);
                bool blink = Mathf.FloorToInt(t * 1.6f) % 2 == 0;
                Ui.Label(new Rect(c.x, c.y + c.height / 2f, c.width, 22f), "PLAY  ·  JOIN GAME  ·  WIKI  ·  SETTINGS" + (blink ? " _" : "  "), 12, CrtStyle.Ink.WithAlpha(0.7f), TextAnchor.MiddleCenter, true);
            }
            // your profile, the drive and its eject key
            DrawProfScreen(99f, 1f, live, t);  // MenuMachine.cs (click it for your profile)
            bool eject = DkKey(DeskEjectKey, "EJECT DISK", DriveAmber, false, 14);
            if (eject && live && EjectAvailable)
                StartProfEject();
            string name = Profile.Current.Name.Length > 0 ? Profile.Current.Name.ToUpperInvariant() : "DISK";
            Ui.Label(new Rect(DeskEjectKey.x, DeskEjectKey.yMax + 8f, DeskEjectKey.width, 18f), "DRIVE A:  " + name + " READY", 11, LampGreen, TextAnchor.MiddleCenter, true);
            Ui.Label(new Rect(0f, H - 34f, W, 18f), "1 PLAY    2 JOIN GAME    3 WIKI    4 SETTINGS    DEL EJECT DISK", 11, CrtStyle.Ink.WithAlpha(0.55f), TextAnchor.MiddleCenter, true);
            DrawMenuSecondary(t, live);
        }
    }
}
