using UnityEngine;

namespace Arena
{
    /// A calmer Hangar layout (mockup, hangarLook 1): one grouped slot list on the left, a wide stage with your name and party card
    /// set into it, and a quieter chooser under the stage. No wires, one frame weight, the name shown once.
    public partial class ArenaApp
    {
        internal int hangarLook;  // 0: the Hangar (ProfileHangar.cs), 1: this layout

        const float HbListW = 264f, HbGap = 16f;
        static float HbRight => HbListX + HbListW + HbGap;
        const float HbListX = PartyX;
        // hangarLook 2: no list; a full-width stage, the eight slots as a tab row under it, then the chooser.
        bool HbTabs => hangarLook == 2;
        const float HcStageH = 318f, HcTabH = 62f;
        Rect HbStage => HbTabs ? new Rect(PartyX, ProfPageTop, W - 2f * PartyX, HcStageH) : new Rect(HbRight, ProfPageTop, W - PartyX - HbRight, 404f);
        Rect HcTabRow => new Rect(PartyX, ProfPageTop + HcStageH + 10f, W - 2f * PartyX, HcTabH);
        Rect HbChooser => HbTabs ? new Rect(PartyX, HcTabRow.yMax + 10f, W - 2f * PartyX, ProfPageBottom - HcTabRow.yMax - 10f)
            : new Rect(HbRight, ProfPageTop + 404f + 14f, W - PartyX - HbRight, ProfPageBottom - ProfPageTop - 418f);
        V2 HbStand => HbTabs ? new V2(W / 2f, HbStage.y + 150f) : new V2(HbStage.x + HbStage.width * 0.36f, HbStage.y + 170f);
        static readonly int[] HcOrder = { 0, 3, 4, 1, 5, 6, SkinSection, 2 };

        static readonly string[] HbGroups = { "YOUR CARD", "IN THE ARENA", "MENUS" };
        static readonly int[][] HbGroupSlots = { new[] { 0, 3, 4 }, new[] { 1, 5, 6, SkinSection }, new[] { 2 } };

        void DrawHangarPageB(Rect page, Profile p, float t, bool calm)
        {
            int rank = p.RankNow;
            var ev = Event.current;
            var m = ev.mousePosition;
            var ink = CrtStyle.Ink;
            int sel = Mathf.Clamp(cosmeticsSection, 0, SkinSection - 1);
            cosmeticsSection = sel;
            var kind = KindOfSection(sel);
            var items = Rank.OfKind(kind);
            items.Insert(0, null);

            // The chooser's strip and the card under the mouse.
            var ch = HbChooser;
            const float minW = 128f, gap = 8f, arrowW = 26f;
            var strip = new Rect(ch.x + arrowW + 18f, ch.y + 40f, ch.width - 2f * (arrowW + 18f), ch.height - 56f);
            int fit = Mathf.Max(1, (int)((strip.width + gap) / (minW + gap)));
            float cardW = (strip.width - (fit - 1) * gap) / fit, lead = 0f;  // the cards fill the strip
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
            if (GUI.enabled && ev.type == EventType.ScrollWheel && ch.Contains(m))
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

            // The stage: background, a soft floor light, you, then your name and party card set into its lower edge.
            var st = HbStage;
            int bgTry = kind == CosmeticKind.Background && tryId != null ? (tryId == "" ? PreviousBackground() : BackgroundIndexOfCosmetic(tryId)) : -1;
            int keepBg = menuBg;
            if (bgTry >= 0)
                menuBg = bgTry;
            Ui.Fill(st, new Color(0f, 0f, 0f, 0.7f));
            if (BeginUiGl())
            {
                BackgroundThumb(st, ink, 0f);
                EndUiGl();
            }
            menuBg = keepBg;
            Ui.Fill(st, new Color(0f, 0f, 0f, 0.35f));
            for (int i = 0; i < 10; i++)  // a dark fade at the bottom for the name
            {
                float k = i / 9f;
                Ui.Fill(new Rect(st.x, st.yMax - 130f + i * 13f, st.width, 13f), new Color(0.02f, 0.01f, 0.05f, 0.08f + 0.07f * k));
            }
            int trail = Rank.TrailIndex(tryKind == CosmeticKind.Trail ? tryId : p.Trail);
            int aim = tryKind == CosmeticKind.AimLine ? Rank.AimLineIndex(tryId) : AimLook();
            int cursor = tryKind == CosmeticKind.Cursor ? Rank.CursorIndex(tryId) : CursorLook();
            if (BeginUiGl())
            {
                UiModelAt(V2.Zero, 1f);
                UiClip(st);
                GlowDisc(HbStand, 240f, ink.ToRgba(1f), calm ? 0.14f : 0.16f + 0.03f * Mathf.Sin(t * 1.3f));
                HgEllipse(new V2(HbStand.X, HbStand.Y + 30f), 200f, 44f, ink.ToRgba(0.16f));
                UiModelAt(HbStand, 2.9f);
                DrawTrailSample(trail, 95f, t, 14f);
                if (kind == CosmeticKind.AimLine)
                    DrawAimLook(aim, new V2(18f, 0f), new V2(1f, 0f), 60f, t, AimSampleColor, true);
                DrawGenericPlayer(t);
                if (kind == CosmeticKind.Cursor)
                    DrawCursorSample(cursor, new V2(HbStand.X + 190f, HbStand.Y), t);
                EndUiGl();
            }
            CrtKit.Frame(st, 1f, ink.WithAlpha(0.28f));
            Ui.Fill(new Rect(st.x, st.y, st.width, 1f), ink.WithAlpha(0.5f));  // a lit top edge

            // Top left of the stage: what's tried on.
            string tryName = tryIdx >= 0 ? (items[tryIdx] == null ? NoneName(kind) : items[tryIdx].Name) : null;
            LobbyKit.Spaced(new Rect(st.x + 18f, st.y + 14f, st.width - 36f, 16f),
                tryName != null ? "PREVIEW  ·  " + tryName.ToUpperInvariant() : "WEARING NOW", 10, tryName != null ? Color.white : CrtStyle.Dim, TextAnchor.MiddleLeft, 2.4f);

            int fx = tryKind == CosmeticKind.NameEffect ? Rank.NameFxIndex(tryId) : Rank.Owns(rank, p.NameFx) ? Rank.NameFxIndex(p.NameFx) : 0;
            DrawName(new Rect(st.x + 24f, st.yMax - 82f, 440f, 44f), nameText, 34, fx, t, Color.white, TextAnchor.MiddleLeft, true);
            LobbyKit.Spaced(new Rect(st.x + 26f, st.yMax - 38f, 440f, 16f), (Rank.Title(rank) + "  ·  Rank " + rank).ToUpperInvariant(), 11, RankLook.TierColor(rank), TextAnchor.MiddleLeft, 2.4f);
            var card = new Rect(st.xMax - 340f - 20f, st.yMax - 88f - 20f, 340f, 88f);
            LobbyKit.Spaced(new Rect(card.x, card.y - 20f, card.width, 14f), "LOBBY CARD", 9, CrtStyle.Dim, TextAnchor.MiddleLeft, 2.4f);
            DrawLookCard(card, p, t, tryKind, tryId);

            if (HbTabs)
                HcTabsRow(p, t, sel);
            // The grouped slot list.
            float y = ProfPageTop;
            const float rowH = 59f, rowGap = 5f, headH = 26f;
            for (int g = 0; g < (HbTabs ? 0 : HbGroups.Length); g++)
            {
                LobbyKit.Spaced(new Rect(HbListX + 2f, y + 4f, HbListW, 14f), HbGroups[g], 10, CrtStyle.Dim, TextAnchor.MiddleLeft, 2.6f);
                float lx = HbListX + 2f + Ui.TextWidth(HbGroups[g], 10, true) + HbGroups[g].Length * 3.2f + 10f;
                Ui.Fill(new Rect(lx, y + 11f, HbListX + HbListW - lx, 1f), ink.WithAlpha(0.14f));
                y += headH;
                foreach (int i in HbGroupSlots[g])
                {
                    var r = new Rect(HbListX, y, HbListW, rowH);
                    if (DrawHangarRowB(r, i, p, t, i == sel) && i != cosmeticsSection)
                    {
                        cosmeticsSection = i;
                        hangarScroll = -1;
                    }
                    y += rowH + rowGap;
                }
                y += 4f;
            }

            // The chooser.
            Ui.Fill(ch, new Color(0.01f, 0f, 0.03f, 0.6f));
            CrtKit.Frame(ch, 1f, ink.WithAlpha(0.18f));
            int got = 0;
            foreach (var c in items)
                if (c == null || rank >= c.Rank)
                    got++;
            string head = CosmeticSections[sel].ToUpperInvariant();
            LobbyKit.Spaced(new Rect(ch.x + 18f, ch.y + 10f, 300f, 20f), head, 13, Color.white, TextAnchor.MiddleLeft, 2.4f);
            float bx = ch.x + 18f + Ui.TextWidth(head, 13, true) + head.Length * 3.6f + 18f;
            Ui.Bar(new Rect(bx, ch.y + 17f, 90f, 6f), got / (float)items.Count, ink, ink.WithAlpha(0.18f));
            Ui.Label(new Rect(bx + 98f, ch.y + 10f, 120f, 20f), got + " / " + items.Count + " unlocked", 11, CrtStyle.Dim, TextAnchor.MiddleLeft);
            Ui.Label(new Rect(ch.x + 300f, ch.y + 10f, ch.width - 318f, 20f), LookSubs[sel].Split('.')[0] + ".", 11, CabSoft, TextAnchor.MiddleRight);
            if (DkKey(new Rect(ch.x + 10f, strip.y, arrowW, strip.height), "<", false, calm, size: 16, enabled: hangarScroll > 0))
                hangarScroll = Mathf.Max(0, hangarScroll - fit);
            if (DkKey(new Rect(ch.xMax - 10f - arrowW, strip.y, arrowW, strip.height), ">", false, calm, size: 16, enabled: hangarScroll < maxScroll))
                hangarScroll = Mathf.Min(maxScroll, hangarScroll + fit);
            for (int i = hangarScroll; i < Mathf.Min(items.Count, hangarScroll + fit); i++)
            {
                var c = items[i];
                string id = c == null ? "" : c.Id;
                bool ok = c == null || rank >= c.Rank, on = equipped == id, hover = i == tryIdx;
                var r = HgCardRect(strip, lead, cardW, gap, i - hangarScroll);
                Ui.NoteHover(r);
                Ui.Fill(r, ink.WithAlpha(on ? 0.16f : hover ? 0.1f : 0.035f));
                CrtKit.Frame(r, 1f, on ? ink : ink.WithAlpha(hover ? 0.7f : ok ? 0.22f : 0.1f));
                if (on)
                    Ui.Fill(new Rect(r.x, r.yMax - 3f, r.width, 3f), ink);
                var th = new Rect(r.x + 6f, r.y + 6f, r.width - 12f, 62f);
                RowThumb(th, kind, c, p, t, ok);
                if (!ok)
                    Ui.Fill(th, new Color(0.03f, 0.02f, 0.06f, 0.5f));
                int size;
                bool wrap;
                string name = FitCosmeticName(c != null ? StripKind(c.Name) : NoneName(kind), r.width - 16f, 11, out size, out wrap);
                Ui.Label(new Rect(r.x + 8f, r.y + 74f, r.width - 16f, 18f), name, Mathf.Min(size, 14), ok ? Color.white : CrtStyle.Dim, TextAnchor.MiddleLeft, true);
                var status = new Rect(r.x + 8f, r.y + 93f, r.width - 16f, 14f);
                if (on)
                    Ui.Label(status, "EQUIPPED", 10, ink, TextAnchor.MiddleLeft, true);
                else if (!ok)
                {
                    Ui.Icon(new Rect(status.x, status.y + 1f, 12f, 12f), PixelArt.Get("ui_lock"), CrtStyle.Dim);
                    Ui.Label(new Rect(status.x + 16f, status.y, status.width - 16f, status.height), "RANK " + c.Rank, 10, CrtStyle.Dim, TextAnchor.MiddleLeft, true);
                }
                else
                    Ui.Label(status, hover ? "CLICK TO EQUIP" : "OWNED", 10, hover ? Color.white : CrtStyle.Dim, TextAnchor.MiddleLeft, true);
                if (ok && !on && Ui.HitArea(r))
                    EquipCosmetic(p, kind, id);
            }
        }

        /// hangarLook 2's slot tabs: eight equal keys in a row, grouped by a gap; the open one lit with a bar on top.
        void HcTabsRow(Profile p, float t, int sel)
        {
            var row = HcTabRow;
            const float gap = 6f, groupGap = 18f;
            float w = (row.width - 7f * gap - 2f * (groupGap - gap)) / 8f, x = row.x;
            var ink = CrtStyle.Ink;
            for (int k = 0; k < 8; k++)
            {
                int i = HcOrder[k];
                var r = new Rect(x, row.y, w, row.height);
                x += w + (k == 2 || k == 6 ? groupGap : gap);
                bool on = i == sel, hover = GUI.enabled && r.Contains(Event.current.mousePosition);
                Ui.NoteHover(r);
                Ui.Fill(r, on ? ink.WithAlpha(0.16f) : new Color(0f, 0f, 0f, hover ? 0.42f : 0.28f));
                CrtKit.Frame(r, 1f, on ? ink.WithAlpha(0.6f) : ink.WithAlpha(hover ? 0.35f : 0.12f));
                if (on)
                    Ui.Fill(new Rect(r.x, r.y, r.width, 3f), ink);
                var th = new Rect(r.x + 8f, r.y + 10f, 42f, r.height - 20f);
                string name;
                if (i == SkinSection)
                {
                    Ui.Fill(th, new Color(0.04f, 0.04f, 0.05f, 0.95f));
                    Ui.Icon(new Rect(th.center.x - 13f, th.center.y - 13f, 26f, 26f), PixelArt.Get(SkinIcon), Color.white);
                    name = Defs.KitName(kitChoice);
                }
                else
                {
                    var kind = KindOfSection(i);
                    var c = Rank.Cosmetic(p.Equipped(kind));
                    RowThumb(th, kind, c, p, t, true);
                    name = c != null ? StripKind(c.Name) : NoneName(kind);
                }
                CrtKit.Frame(th, 1f, ink.WithAlpha(on ? 0.5f : 0.2f));
                float tx = th.xMax + 8f, tw = r.xMax - 6f - tx;
                string kindName = CosmeticSections[i].ToUpperInvariant();
                int ks = 9;
                while (ks > 7 && Ui.TextWidth(kindName, ks, true) > tw)
                    ks--;
                Ui.Label(new Rect(tx, r.y + 12f, tw, 14f), kindName, ks, on ? ink : CrtStyle.Dim, TextAnchor.MiddleLeft, true);
                int size = 14;
                while (size > 10 && Ui.TextWidth(name, size, true) > tw)
                    size--;
                Ui.Label(new Rect(tx, r.y + 28f, tw, 20f), name, size, on ? Color.white : new Color(0.86f, 0.86f, 0.92f), TextAnchor.MiddleLeft, true);
                if (Ui.HitArea(r) && i != cosmeticsSection)
                {
                    cosmeticsSection = i;
                    hangarScroll = -1;
                }
            }
        }

        /// One row of the slot list: a small picture, the kind and what's worn. The open one is filled with a bar on its left.
        bool DrawHangarRowB(Rect r, int i, Profile p, float t, bool on)
        {
            bool hover = GUI.enabled && r.Contains(Event.current.mousePosition);
            Ui.NoteHover(r);
            var ink = CrtStyle.Ink;
            Ui.Fill(r, on ? ink.WithAlpha(0.15f) : new Color(0f, 0f, 0f, hover ? 0.4f : 0.25f));
            if (on)
            {
                Ui.Fill(new Rect(r.x, r.y, 3f, r.height), ink);
                CrtKit.Frame(r, 1f, ink.WithAlpha(0.55f));
            }
            else if (hover)
                CrtKit.Frame(r, 1f, ink.WithAlpha(0.35f));
            var th = new Rect(r.x + 10f, r.y + 8f, 64f, r.height - 16f);
            string name;
            if (i == SkinSection)
            {
                Ui.Fill(th, new Color(0.04f, 0.04f, 0.05f, 0.95f));
                Ui.Icon(new Rect(th.center.x - 15f, th.center.y - 15f, 30f, 30f), PixelArt.Get(SkinIcon), Color.white);
                name = Defs.KitName(kitChoice);
            }
            else
            {
                var kind = KindOfSection(i);
                var c = Rank.Cosmetic(p.Equipped(kind));
                RowThumb(th, kind, c, p, t, true);
                name = c != null ? StripKind(c.Name) : NoneName(kind);
            }
            CrtKit.Frame(th, 1f, ink.WithAlpha(on ? 0.5f : 0.22f));
            float tx = th.xMax + 12f, tw = r.xMax - 12f - tx;
            Ui.Label(new Rect(tx, r.y + 10f, tw, 14f), CosmeticSections[i].ToUpperInvariant(), 10, on ? ink : CrtStyle.Dim, TextAnchor.MiddleLeft, true);
            int size = 16;
            while (size > 12 && Ui.TextWidth(name, size, true) > tw)
                size--;
            Ui.Label(new Rect(tx, r.y + 26f, tw, 22f), name, size, on ? Color.white : new Color(0.86f, 0.86f, 0.92f), TextAnchor.MiddleLeft, true);
            return Ui.HitArea(r);
        }
    }
}
