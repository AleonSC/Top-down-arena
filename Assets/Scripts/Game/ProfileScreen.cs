using UnityEngine;

namespace Arena
{
    /// Your profile, full screen (opened from the main menu's player card): a CRT screen in the Game Mode screen's style, grey and
    /// black with one colour (CrtStyle.Accent = ProfileAccent). The header: Back, PROFILE, the four tab keys in the middle (the open
    /// one big with a neon rim), your id card at the right (badge, name with the pencil, title, XP). Under it the tab's page:
    ///   Look     the Hangar (ProfileHangar.cs)
    ///   Rank, Records, Unlocks   the tab's sections down the left as numbered rows, the open one filling the rest
    ///            (the same section draws as the cabinet's windows, in DrawerPanel moved here: ProfileWindows.cs)
    /// The pause and lobby menus keep the cabinet (ProfileUi.cs).
    public partial class ArenaApp
    {
        /// The profile's one colour. 0 violet (the "YOUR PROFILE" nudge's), 1 your rank tier's, 2 cyan. Preview: PROFACCENT=<n>.
        int profAccentLook = 0;

        Color ProfileAccent()
        {
            if (profAccentLook == 1)
                return RankLook.TierColor(Profile.Current.RankNow);
            if (profAccentLook == 2)
                return new Color(0.4f, 0.86f, 1f);
            return new Color(0.72f, 0.56f, 1f);
        }

        const float ProfPageTop = 92f, ProfPageBottom = 700f;
        static Rect ProfPage => new Rect(PartyX, ProfPageTop, W - 2f * PartyX, ProfPageBottom - ProfPageTop);

        void DrawProfileScreen()
        {
            var oldAccent = CrtStyle.Accent;
            CrtStyle.Accent = ProfileAccent();
            try { DrawProfileScreenNow(); }
            finally { CrtStyle.Accent = oldAccent; }
        }

        void DrawProfileScreenNow()
        {
            var p = Profile.Current;
            float t = WinNow, vis = WindowVis;
            bool calm = FxCalm, repaint = Event.current.type == EventType.Repaint;
            var acc = CrtStyle.Ink;
            float oldAlpha = Ui.Alpha;
            Ui.Alpha = oldAlpha * vis;
            if (repaint)
            {
                DrawLobbyCrtBackNow(1f);  // the grey screen and its glow (LobbyCrt.cs)
                Ui.RadialGlow(new Rect(W * 0.5f - 600f, -130f, 1200f, 260f), acc.WithAlpha(0.32f));  // the header's splash of colour
                Ui.RadialGlow(new Rect(-200f, -60f, 520f, 150f), acc.WithAlpha(0.12f));
                Ui.RadialGlow(new Rect(W - 320f, -60f, 520f, 150f), acc.WithAlpha(0.12f));
                float ry = ProfPageTop - 10f;
                for (int i = 0; i < 12; i++)  // the rule under the header, fading toward both ends
                {
                    float k = 1f - Mathf.Abs(i - 5.5f) / 6f;
                    Ui.Fill(new Rect(PartyX + (W - 2f * PartyX) * i / 12f, ry, (W - 2f * PartyX) / 12f + 1f, 1f), acc.WithAlpha(0.35f * k));
                }
            }

            // The header: Back, the title, the tabs, your id card.
            var back = new Rect(PartyX, LobbyHeadY, LobbyHeadKey, LobbyHeadKey);
            LobbyGlowBox(back);
            if (DkKey(back, "", false, calm, PixelArt.Get("ui_back"), size: 22))
                CloseWindow(() => profileOpen = false);
            LobbyKit.Spaced(new Rect(back.xMax + 18f, LobbyHeadY, 220f, LobbyHeadKey), "PROFILE", 16, acc, TextAnchor.MiddleLeft, 4.8f);
            DrawProfileTabKeys(new Rect(W / 2f - 280f, 26f, 560f, 48f), calm);
            DrawProfileIdCard(new Rect(W - PartyX - 300f, LobbyHeadY - 4f, 300f, 48f), p, calm);

            // The page.
            var page = ProfPage;
            if (profileTab == 0)
                DrawHangarPage(page, p, t, calm);  // ProfileHangar.cs
            else
                DrawProfileSectionsPage(page, p, t, calm);
            Ui.Alpha = oldAlpha;
            if (repaint)
                DrawLobbyCrtGlassNow(t, vis);  // scanlines, the rolling bar, dark edges, the thin frame (LobbyCrt.cs)
        }

        /// The four tabs: the open one big and lit with a neon rim, the others smaller either side of it.
        void DrawProfileTabKeys(Rect r, bool calm)
        {
            int n = ProfileTabs.Length;
            const float gap = 8f;
            float bigW = 160f, smallW = (r.width - bigW - gap * (n - 1)) / (n - 1), x = r.x;
            for (int i = 0; i < n; i++)
            {
                bool on = i == profileTab;
                float w = on ? bigW : smallW, h = on ? r.height : r.height - 16f;
                var kr = new Rect(Mathf.Round(x), Mathf.Round(r.center.y - h / 2f), Mathf.Round(w), Mathf.Round(h));
                x += w + gap;
                if (on)
                    LobbyGlowBox(kr);
                if (DkKey(kr, ProfileTabs[i].ToUpperInvariant(), on, calm, size: on ? 15 : 12, minSize: 9) && !on)
                {
                    profileTab = i;
                    editingName = false;
                }
                if (on)
                    Ui.NeonRim(kr, CrtStyle.Ink, 1f);
            }
        }

        /// Your id card at the header's right: the badge, your name (the pencil renames), title and rank, XP.
        void DrawProfileIdCard(Rect r, Profile p, bool calm)
        {
            var info = Rank.Of(p.Xp);
            LobbyGlowBox(r);
            Ui.Fill(r, CrtStyle.Ink.WithAlpha(0.08f));
            CrtKit.Frame(r, 1f, CrtStyle.Ink.WithAlpha(0.55f));
            RankLook.Draw(new Rect(r.x + 6f, r.y + 4f, 40f, 40f), info.Rank);
            var nameBox = new Rect(r.x + 54f, r.y + 3f, r.width - 54f - 40f, 22f);
            int nsize = 17;
            while (nsize > 11 && Ui.TextWidth(nameText, nsize, true) + 8f > nameBox.width)
                nsize--;
            if (editingName)
            {
                string before = nameText;
                GUI.SetNextControlName("look_name");
                nameText = Ui.BareField(nameBox, nameText, 16, nsize);
                if (nameText != before)
                    SaveMenuFields();
                if (Event.current.type == EventType.KeyDown && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter))
                {
                    editingName = false;
                    GUI.FocusControl(null);
                    Event.current.Use();
                }
            }
            else
                Ui.Label(nameBox, nameText, nsize, Color.white, TextAnchor.MiddleLeft, true);
            if (IconKey(new Rect(r.xMax - 36f, r.y + 6f, 30f, 24f), "ui_pencil", editingName))
            {
                editingName = !editingName;
                if (editingName)
                    GUI.FocusControl("look_name");
                else
                {
                    GUI.FocusControl(null);
                    SaveMenuFields();
                }
            }
            var bar = new Rect(r.x + 54f, r.y + 28f, r.width - 64f, 4f);
            Ui.Fill(bar, Color.white.WithAlpha(0.1f));
            Ui.Fill(new Rect(bar.x, bar.y, bar.width * info.Fraction, bar.height), CrtStyle.Ink);
            string line = (Rank.Title(info.Rank) + " · RANK " + info.Rank).ToUpperInvariant();
            Ui.Label(new Rect(bar.x, bar.yMax + 1f, bar.width, 13f), line, 9, CrtStyle.Ink, TextAnchor.MiddleLeft, true);
            Ui.Label(new Rect(bar.x, bar.yMax + 1f, bar.width, 13f), info.Into.ToString("N0") + " / " + info.Need.ToString("N0") + " XP", 9, CrtStyle.Dim, TextAnchor.MiddleRight, true);
        }

        // --- Rank, Records, Unlocks: the Look tab's panel (ProfileHangar.cs): the sections as a list, the open one beside them ---

        bool profModeHead;  // a section's heading is the panel's header band (OpenSectionPanel, CrtWindows.cs)

        void DrawProfileSectionsPage(Rect page, Profile p, float t, bool calm)
        {
            var opts = ProfileOptions(p, profileTab);  // ProfileUi.cs
            int n = opts.Count;
            ProfSel = Mathf.Clamp(ProfSel, 0, n - 1);
            int sel = ProfSel;
            var acc = CrtStyle.Accent ?? CrtStyle.Ink;
            var panel = HbPanel;
            LobbyKit.Panel(panel);
            ModeGlass(panel, acc);
            Ui.Fill(new Rect(panel.x + 20f, panel.y + 50f, panel.width - 40f, 1f), acc.WithAlpha(0.3f));
            ModeSeparator(HbX + HbListW + HbColGap * 0.5f, HbTop, HbBottom, t, acc, 0f);

            // The list: a heading, then a row per section (number, icon, name, its line or tag).
            LobbyKit.Heading(HbX, HbTop, HbListW, ProfileTabs[profileTab], n + " SECTIONS", fxReduced, 14);
            float y = HbTop + 36f, step = Mathf.Min(62f, (HbBottom - y) / Mathf.Max(n, 8));
            for (int i = 0; i < n; i++)
            {
                if (DrawProfileRailRow(new Rect(HbX, y, HbListW, step - 5f), i, opts[i], i == sel, acc))
                    ProfSel = i;
                y += step;
            }

            // The open section, in the drawer panel's coordinates moved here: its heading becomes the header band, its body
            // starts under the band (a window's body sits about 100 px under its top).
            float bx = HbX2 - 28f;
            var area = new Rect(bx, HbTop - 92f, W - PartyX - 20f + 28f - bx, HbBottom + 18f - (HbTop - 92f));
            if (profileTab != 1 || sel != 1)
                ladderScroll = -1f;  // the ladder opens at your rank each time
            if (profileTab != 1 || sel != 2)
                tierScroll = -1f;
            string key = "fprofile" + profileTab + "_" + sel;
            if (key != panelKeyDrawn)
            {
                panelKeyDrawn = key;
                CrtKit.Forget("win.");  // a new section types in from nothing
            }
            drawerPanelAt = area;
            profModeHead = true;
            cabWinRow = 0;
            try { DrawProfileSectionBody(p, t, sel); }  // ProfileWindows.cs
            finally { drawerPanelAt = null; profModeHead = false; }
            LobbyGlowBox(panel);
        }

        /// The header band in the Game Mode page's style: the title spaced in the accent, the line beside it (OpenSectionPanel).
        void ProfModeBand(string title, string sub)
        {
            var r = HbPanel;
            var acc = CrtStyle.Accent ?? CrtStyle.Ink;
            float tx = r.x + 20f, y = r.y + 12f, tw = LobbyKit.SpacedWidth(title, 18, 4f);
            LobbyKit.Spaced(new Rect(tx, y + 4f, tw + 12f, 24f), title, 18, acc, TextAnchor.MiddleLeft, 4f);
            if (!string.IsNullOrEmpty(sub))
                LobbyKit.Fit(new Rect(tx + tw + 22f, y + 6f, r.xMax - 20f - tx - tw - 22f, 22f), sub, 12, 9, CrtStyle.Desc, TextAnchor.MiddleLeft, true, false);
        }

        /// One section row, as the Look tab's slots and the Game Mode page's list: its number, icon, name, and its line or tag. True when clicked.
        bool DrawProfileRailRow(Rect r, int i, ProfOpt o, bool on, Color acc)
        {
            bool hover = GUI.enabled && r.Contains(Event.current.mousePosition);
            Ui.NoteHover(r);
            CrtKit.SoftBox(r, on ? acc : CrtStyle.Ink, on, hover, false);
            var tc = CrtKit.SoftText(on ? acc : CrtStyle.Ink, on || hover);
            Ui.Label(new Rect(r.x + 8f, r.y, 22f, r.height), (i + 1).ToString("00"), 10, tc.WithAlpha(0.6f), TextAnchor.MiddleLeft);
            Ui.Icon(new Rect(r.x + 34f, r.center.y - 11f, 22f, 22f), PixelArt.Get(o.Icon), on ? Color.white : CrtStyle.Ink.WithAlpha(0.8f));
            float tx = r.x + 66f, tw = r.width - 66f - (string.IsNullOrEmpty(o.Tag) ? 10f : 70f);
            if (r.height < 44f || string.IsNullOrEmpty(o.Line))
                LobbyKit.Fit(new Rect(tx, r.y, tw, r.height), o.Name, 14, 10, tc, TextAnchor.MiddleLeft, true, false);
            else
            {
                LobbyKit.Fit(new Rect(tx, r.y + r.height / 2f - 19f, tw, 20f), o.Name, 14, 10, tc, TextAnchor.MiddleLeft, true, false);
                Ui.Label(new Rect(tx, r.y + r.height / 2f + 1f, tw, 16f), LobbyKit.Truncate(o.Line, 11, tw), 11, CrtStyle.Dim, TextAnchor.MiddleLeft, false);
            }
            if (!string.IsNullOrEmpty(o.Tag))
                DkTag(DkTagAt(r.xMax - 8f, r.center.y, o.Tag.ToUpperInvariant(), 10, 16f), o.Tag.ToUpperInvariant(), on ? acc : CrtStyle.Ink, 10);
            return Ui.HitArea(r);
        }
    }
}
