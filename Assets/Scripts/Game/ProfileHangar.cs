using UnityEngine;

namespace Arena
{
    /// The profile's Look tab as a full-screen Hangar (mockup: layout B of the full-screen profile). You stand big in the middle
    /// on your own background, with your name (in its effect), title and party card under you; the eight cosmetic slots sit in
    /// two columns either side, wired to you; the open slot's choices run along the bottom as cards. Hover a card to try it on,
    /// click an unlocked one to equip it. Your id card (badge, name with the pencil, XP) is at the top left, the tab keys at the
    /// top middle (another tab goes back to the cabinet), X at the top right. The Weapon skin slot opens the cabinet's Weapon
    /// skin window (WeaponSkinUi.cs), whose Look key comes back here.
    public partial class ArenaApp
    {
        bool lookClassic;           // the Look tab shows the cabinet (for the Weapon skin window) instead of the Hangar
        int hangarScroll = -1;      // the chooser's first card (-1: it opens with the equipped one in view)
        int hangarScrollFor = -1;   // the slot hangarScroll belongs to

        const float HgSlotW = 300f, HgSlotH = 84f, HgSlotStep = 94f, HgSlotTop = 120f;
        static readonly Rect HgChooser = new Rect(28f, 546f, W - 56f, 152f);
        static readonly V2 HgStage = new V2(W / 2f, 236f);  // where you stand

        bool HangarOn(bool inMenu) => !inMenu && profileTab == 0 && !lookClassic;

        /// Slot i's box: 0..3 on the left (Frame, Trail, Background, Card background), 4..7 on the right (Name effect, Aim line,
        /// Cursor, Weapon skin): the cosmeticsSection numbers.
        static Rect HgSlotRect(int i) => new Rect(i < 4 ? 28f : W - 28f - HgSlotW, HgSlotTop + (i % 4) * HgSlotStep, HgSlotW, HgSlotH);

        void DrawProfileHangar()
        {
            var p = Profile.Current;
            float t = WinNow, vis = WindowVis;
            bool calm = FxCalm;
            int rank = p.RankNow;
            var ev = Event.current;
            var m = ev.mousePosition;
            int sel = Mathf.Clamp(cosmeticsSection, 0, SkinSection - 1);
            if (cosmeticsSection >= SkinSection)
                cosmeticsSection = sel;
            var kind = KindOfSection(sel);
            var items = Rank.OfKind(kind);
            items.Insert(0, null);  // null: none (the default)

            // The chooser's layout and the card under the mouse (tried on in the middle).
            const float cardW = 148f, cardH = 96f, gap = 10f, arrowW = 34f;
            var strip = new Rect(HgChooser.x + 14f + arrowW + 8f, HgChooser.y + 38f, HgChooser.width - 28f - 2f * (arrowW + 8f), cardH);
            int fit = Mathf.Max(1, (int)((strip.width + gap) / (cardW + gap)));
            float lead = (strip.width - (fit * cardW + (fit - 1) * gap)) / 2f;
            int maxScroll = Mathf.Max(0, items.Count - fit);
            string equipped = p.Equipped(kind);
            if (hangarScrollFor != sel || hangarScroll < 0)
            {
                hangarScrollFor = sel;
                int eq = 0;
                for (int i = 0; i < items.Count; i++)
                    if (equipped == (items[i] == null ? "" : items[i].Id))
                        eq = i;
                hangarScroll = Mathf.Clamp(eq - fit / 2, 0, maxScroll);
            }
            if (GUI.enabled && ev.type == EventType.ScrollWheel && HgChooser.Contains(m))
            {
                hangarScroll += ev.delta.y > 0f ? 1 : -1;
                ev.Use();
            }
            hangarScroll = Mathf.Clamp(hangarScroll, 0, maxScroll);
            int tryIdx = -1;
            for (int i = hangarScroll; i < Mathf.Min(items.Count, hangarScroll + fit); i++)
                if (GUI.enabled && HgCardRect(strip, lead, cardW, gap, i - hangarScroll).Contains(m))
                    tryIdx = i;
            CosmeticKind? tryKind = tryIdx >= 0 ? kind : (CosmeticKind?)null;
            string tryId = tryIdx >= 0 ? (items[tryIdx] == null ? "" : items[tryIdx].Id) : null;

            // The room: your background (or the one tried on) over the whole screen, dimmed, with a glow where you stand.
            var full = new Rect(0f, 0f, W, H);
            Ui.Fill(full, new Color(0.01f, 0.02f, 0.05f, vis));
            int keepBg = menuBg;
            if (kind == CosmeticKind.Background && tryId != null)
                menuBg = tryId == "" ? PreviousBackground() : BackgroundIndexOfCosmetic(tryId);  // (only for the draw: nothing is saved)
            if (BeginUiGl())
            {
                BackgroundThumb(full, CrtStyle.Ink, 0f);
                EndUiGl();
            }
            menuBg = keepBg;
            Ui.Fill(full, new Color(0.01f, 0.02f, 0.06f, 0.42f));
            Ui.Fill(new Rect(0f, 0f, W, 110f), new Color(0.01f, 0.02f, 0.06f, 0.35f));

            // The stage: two rings on the floor, the wires to the slots, you (trail, aim line, cursor as the open slot needs).
            int trail = Rank.TrailIndex(tryKind == CosmeticKind.Trail ? tryId : p.Trail);
            int aim = tryKind == CosmeticKind.AimLine ? Rank.AimLineIndex(tryId) : AimLook();
            int cursor = tryKind == CosmeticKind.Cursor ? Rank.CursorIndex(tryId) : CursorLook();
            if (BeginUiGl())
            {
                UiModelAt(V2.Zero, 1f);
                GlowDisc(HgStage, 210f, CrtStyle.Ink.ToRgba(1f), calm ? 0.16f : 0.18f + 0.04f * Mathf.Sin(t * 1.3f));  // the light where you stand
                var ring = CrtStyle.Ink.ToRgba(0.22f);
                HgEllipse(new V2(HgStage.X, HgStage.Y + 26f), 230f, 56f, ring);
                HgEllipse(new V2(HgStage.X, HgStage.Y + 26f), 150f, 36f, CrtStyle.Ink.ToRgba(0.14f));
                for (int i = 0; i < 8; i++)
                {
                    var sr = HgSlotRect(i);
                    bool on = i == sel;
                    var from = new V2(i < 4 ? sr.xMax : sr.x, sr.center.y);
                    var to = new V2(HgStage.X + (i < 4 ? -110f : 110f), HgStage.Y + 26f + (i % 4 - 1.5f) * 12f);
                    var mid = new V2(from.X + (i < 4 ? 40f : -40f), from.Y);
                    var c = on ? CrtStyle.Gold.ToRgba(0.85f) : CrtStyle.Ink.ToRgba(0.22f);
                    Line(from, mid, on ? 2f : 1f, c);
                    Line(mid, to, on ? 2f : 1f, c);
                    Circle(from, on ? 3.5f : 2.5f, c, 10);
                }
                UiModelAt(HgStage, 3.1f);
                DrawTrailSample(trail, 95f, t, 14f);
                if (kind == CosmeticKind.AimLine)
                    DrawAimLook(aim, new V2(18f, 0f), new V2(1f, 0f), 60f, t, AimSampleColor, true);  // AimLineLooks.cs
                DrawGenericPlayer(t);
                if (kind == CosmeticKind.Cursor)
                    DrawCursorSample(cursor, new V2(HgStage.X + 200f, HgStage.Y), t);  // CursorLooks.cs
                EndUiGl();
            }

            // Your name in its effect, your title, and your party card as the lobby shows it.
            int fx = tryKind == CosmeticKind.NameEffect ? Rank.NameFxIndex(tryId) : Rank.Owns(rank, p.NameFx) ? Rank.NameFxIndex(p.NameFx) : 0;
            int nsize = 44;
            while (nsize > 22 && Ui.TextWidth(nameText, nsize, true) + 10f > 560f)
                nsize--;
            DrawName(new Rect(W / 2f - 290f, 334f, 580f, 54f), nameText, nsize, fx, t, Color.white, TextAnchor.MiddleCenter, true);  // NameEffects.cs
            Ui.Label(new Rect(W / 2f - 290f, 386f, 580f, 20f), (Rank.Title(rank) + "  ·  Rank " + rank).ToUpperInvariant(), 13, RankLook.TierColor(rank), TextAnchor.MiddleCenter, true);
            DrawLookCard(new Rect(W / 2f - 170f, 424f, 340f, 88f), p, t, tryKind, tryId);
            Ui.Label(new Rect(W / 2f - 170f, 514f, 340f, 18f), "HOW OTHERS SEE YOU", 10, CabSoft.WithAlpha(0.8f), TextAnchor.MiddleCenter, true);

            // The id card, the tabs, the X.
            DrawHangarIdCard(new Rect(28f, 22f, 340f, 78f), p, calm);
            float tw = 112f, tg = 6f, tx = W / 2f - (ProfileTabs.Length * tw + (ProfileTabs.Length - 1) * tg) / 2f;
            var tabsBox = new Rect(tx - 6f, 28f, ProfileTabs.Length * tw + (ProfileTabs.Length - 1) * tg + 12f, 44f);
            Ui.Fill(tabsBox, new Color(0.02f, 0.05f, 0.12f, 0.85f));
            CrtKit.Frame(tabsBox, 1f, CrtStyle.Ink.WithAlpha(0.35f));
            for (int i = 0; i < ProfileTabs.Length; i++)
                if (QuietTab(new Rect(tx + i * (tw + tg), 34f, tw, 32f), ProfileTabs[i].ToUpperInvariant(), i == 0) && i != 0)
                {
                    profileTab = i;
                    ProfSel = 0;
                    OpenCabWindow(3);  // the cabinet comes back with the tab's first window open
                }
            if (DkKey(new Rect(W - 28f - 44f, 32f, 44f, 36f), "X", false, calm, size: 18))
                CloseWindow(() => profileOpen = false);

            // The slots.
            for (int i = 0; i < 8; i++)
                if (DrawHangarSlot(HgSlotRect(i), i, p, t, i == sel, calm))
                {
                    if (i == SkinSection)
                    {
                        lookClassic = true;  // the Weapon skin window lives on the cabinet
                        cosmeticsSection = SkinSection;
                        OpenCabWindow(3);
                    }
                    else
                        cosmeticsSection = i;
                }

            // The chooser.
            var ch = HgChooser;
            Ui.Fill(ch, new Color(0.02f, 0.05f, 0.12f, 0.9f));
            CrtKit.Frame(ch, 1f, CrtStyle.Ink.WithAlpha(0.45f));
            int got = 0;
            foreach (var c in items)
                if (c == null || rank >= c.Rank)
                    got++;
            DkTitle(new Rect(ch.x + 16f, ch.y + 8f, 420f, 26f), CosmeticSections[sel].ToUpperInvariant() + "  ·  " + got + " OF " + items.Count + " UNLOCKED", 17);
            if (kind == CosmeticKind.Background)  // the main menu keeps the Holo Floor unless this is on (MenuBackgrounds.cs)
            {
                bool ov = DkSwitch(new Rect(ch.xMax - 16f - 260f, ch.y + 9f, 260f, 24f), menuBgOverride, "Override menu background");
                if (ov != menuBgOverride)
                    SetMenuBgOverride(ov);
                Ui.Label(new Rect(ch.x + 440f, ch.y + 8f, ch.width - 440f - 300f, 26f), LookSubs[sel], 12, CabSoft, TextAnchor.MiddleCenter, false);
            }
            else
                Ui.Label(new Rect(ch.x + 440f, ch.y + 8f, ch.width - 456f, 26f), LookSubs[sel] + "  Hover a card to try it on.", 12, CabSoft, TextAnchor.MiddleRight, false);
            if (DkKey(new Rect(ch.x + 14f, strip.y, arrowW, cardH), "<", false, calm, size: 18, enabled: hangarScroll > 0))
                hangarScroll = Mathf.Max(0, hangarScroll - fit);
            if (DkKey(new Rect(ch.xMax - 14f - arrowW, strip.y, arrowW, cardH), ">", false, calm, size: 18, enabled: hangarScroll < maxScroll))
                hangarScroll = Mathf.Min(maxScroll, hangarScroll + fit);
            var ink = CrtStyle.Ink;
            for (int i = hangarScroll; i < Mathf.Min(items.Count, hangarScroll + fit); i++)
            {
                var c = items[i];
                string id = c == null ? "" : c.Id;
                bool ok = c == null || rank >= c.Rank, on = equipped == id, hover = i == tryIdx;
                var r = HgCardRect(strip, lead, cardW, gap, i - hangarScroll);
                Ui.NoteHover(r);
                if (on && !calm)
                    Ui.Glow(r, CrtStyle.Gold, 0.35f);
                Ui.Fill(r, on ? CrtStyle.Gold.WithAlpha(0.1f) : ink.WithAlpha(hover ? 0.16f : 0.05f));
                if (ok)
                    CrtKit.Frame(r, on || hover ? 2f : 1f, on ? CrtStyle.Gold : ink.WithAlpha(hover ? 0.9f : 0.3f));
                else
                    CrtKit.Dashed(r, 1f, CrtStyle.Dim.WithAlpha(hover ? 0.9f : 0.55f));
                var th = new Rect(r.x + 8f, r.y + 8f, r.width - 16f, 42f);
                RowThumb(th, kind, c, p, t, ok);
                CrtKit.Frame(th, 1f, ink.WithAlpha(ok ? 0.45f : 0.2f));
                int size;
                bool wrap;
                string name = FitCosmeticName(c != null ? c.Name : NoneName(kind), r.width - 16f, 12, out size, out wrap);
                Ui.Label(new Rect(r.x + 8f, r.y + 54f, r.width - 16f, 20f), name, Mathf.Min(size, 15), ok ? Color.white : CrtStyle.Dim, TextAnchor.MiddleLeft, true);
                var status = new Rect(r.x + 8f, r.y + 74f, r.width - 16f, 16f);
                if (on)
                    Ui.Label(status, "EQUIPPED", 11, CrtStyle.Gold, TextAnchor.MiddleLeft, true);
                else if (!ok)
                {
                    Ui.Icon(new Rect(status.x, status.y + 1f, 14f, 14f), PixelArt.Get("ui_lock"), CrtStyle.Dim);
                    Ui.Label(new Rect(status.x + 18f, status.y, status.width - 18f, status.height), "RANK " + c.Rank, 11, CrtStyle.Dim, TextAnchor.MiddleLeft, true);
                }
                else
                    Ui.Label(status, hover ? "CLICK TO EQUIP" : (c == null ? "default" : "unlocked"), 11, hover ? Color.white : Ui.Good, TextAnchor.MiddleLeft, true);
                if (ok && !on && Ui.HitArea(r))
                    EquipCosmetic(p, kind, id);
            }
            if (maxScroll > 0)
                Ui.Label(new Rect(ch.x, ch.yMax - 15f, ch.width, 12f), (hangarScroll + 1) + " TO " + Mathf.Min(items.Count, hangarScroll + fit) + " OF " + items.Count + "  ·  WHEEL OR ARROWS", 9, CrtStyle.Dim, TextAnchor.MiddleCenter, true);
        }

        static Rect HgCardRect(Rect strip, float lead, float w, float gap, int i) => new Rect(strip.x + lead + i * (w + gap), strip.y, w, strip.height);

        /// GL: a flat ellipse on the floor.
        void HgEllipse(V2 c, float rx, float ry, Rgba col)
        {
            const int n = 48;
            var prev = new V2(c.X + rx, c.Y);
            for (int i = 1; i <= n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                var pt = new V2(c.X + Mathf.Cos(a) * rx, c.Y + Mathf.Sin(a) * ry);
                Line(prev, pt, 1f, col);
                prev = pt;
            }
        }

        /// One cosmetic slot: a picture of what you wear, the kind, its name and where it came from. True when clicked.
        bool DrawHangarSlot(Rect r, int i, Profile p, float t, bool on, bool calm)
        {
            bool hover = GUI.enabled && r.Contains(Event.current.mousePosition);
            Ui.NoteHover(r);
            var ink = CrtStyle.Ink;
            if (on && !calm)
                Ui.Glow(r, ink, 0.45f);
            Ui.Fill(r, on ? new Color(0.06f, 0.15f, 0.34f, 0.94f) : new Color(0.02f, 0.05f, 0.12f, hover ? 0.95f : 0.86f));
            CrtKit.Frame(r, on ? 2f : 1f, on ? Color.Lerp(ink, Color.white, 0.35f) : ink.WithAlpha(hover ? 0.75f : 0.4f));
            var th = new Rect(r.x + 10f, r.y + 10f, 96f, r.height - 20f);
            string name, sub;
            if (i == SkinSection)
            {
                Ui.Fill(th, new Color(0.05f, 0.07f, 0.12f, 0.95f));
                Ui.Icon(new Rect(th.center.x - 18f, th.center.y - 18f, 36f, 36f), PixelArt.Get(SkinIcon), Color.white);
                name = Defs.KitName(kitChoice);
                sub = "Expertise " + p.ExpertiseLevel(kitChoice) + "  ·  opens the skins";
            }
            else
            {
                var kind = KindOfSection(i);
                var c = Rank.Cosmetic(p.Equipped(kind));
                RowThumb(th, kind, c, p, t, true);
                name = c != null ? StripKind(c.Name) : NoneName(kind);
                sub = c != null ? "Rank " + c.Rank + " reward" : "Default";
            }
            CrtKit.Frame(th, 1f, ink.WithAlpha(0.5f));
            float tx = th.xMax + 12f, tw = r.xMax - 10f - tx;
            Ui.Label(new Rect(tx, r.y + 12f, tw, 16f), CosmeticSections[i].ToUpperInvariant(), 11, on ? CrtStyle.Gold : CabSoft, TextAnchor.MiddleLeft, true);
            int size = 19;
            while (size > 13 && Ui.TextWidth(name, size, true) > tw)
                size--;
            Ui.Label(new Rect(tx, r.y + 30f, tw, 24f), name, size, Color.white, TextAnchor.MiddleLeft, true);
            Ui.Label(new Rect(tx, r.y + 56f, tw, 16f), sub, 12, CrtStyle.Dim, TextAnchor.MiddleLeft);
            return Ui.HitArea(r);
        }

        /// The top left: your badge, your name (the pencil renames), your XP.
        void DrawHangarIdCard(Rect r, Profile p, bool calm)
        {
            var info = Rank.Of(p.Xp);
            var tc = RankLook.TierColor(info.Rank);
            Ui.Fill(r, new Color(0.02f, 0.05f, 0.12f, 0.88f));
            CrtKit.Frame(r, 1f, CrtStyle.Ink.WithAlpha(0.45f));
            RankLook.Draw(new Rect(r.x + 10f, r.y + 9f, 60f, 60f), info.Rank);
            var nameBox = new Rect(r.x + 82f, r.y + 8f, r.width - 82f - 54f, 30f);
            int nsize = 24;
            while (nsize > 14 && Ui.TextWidth(nameText, nsize, true) + 10f > nameBox.width)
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
            if (IconKey(new Rect(r.xMax - 10f - 40f, r.y + 8f, 40f, 30f), "ui_pencil", editingName))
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
            var bar = new Rect(r.x + 82f, r.y + 46f, r.width - 92f, 8f);
            Ui.Fill(bar, new Color(1f, 1f, 1f, 0.1f));
            if (!calm)
                Ui.Fill(new Rect(bar.x - 1f, bar.y - 2f, bar.width * info.Fraction + 2f, bar.height + 4f), tc.WithAlpha(0.18f));
            Ui.Fill(new Rect(bar.x, bar.y, bar.width * info.Fraction, bar.height), tc);
            Ui.Label(new Rect(bar.x, bar.yMax + 2f, bar.width, 16f), Rank.Title(info.Rank) + " · Rank " + info.Rank, 12, tc, TextAnchor.MiddleLeft, true);
            Ui.Label(new Rect(bar.x, bar.yMax + 2f, bar.width, 16f), info.Into.ToString("N0") + " / " + info.Need.ToString("N0") + " XP", 12, CrtStyle.Dim, TextAnchor.MiddleRight, true);
        }
    }
}
