using UnityEngine;

namespace Arena
{
    /// The profile's Look tab (a page of the full-screen profile, ProfileScreen.cs), in the Game Mode page's CRT look
    /// (ModePageUi.cs): one glass panel with a header band; the eight slots (and Reactive floor design, ReactiveFloorUi.cs, while there is a 2D game) as a numbered list on the left, you in a
    /// scope in the middle (your background, name in its effect, title) with the open slot's choices as cards under it, and
    /// your lobby card, the slot's records and its note in the sidebar, the columns split by the ticked rails. Hover a card to
    /// try it on, click an unlocked one to equip it. The Weapon skin slot shows your weapon in the scope, its skins under it,
    /// and the class, role and weapon dropdowns over your expertise in the class in the sidebar.
    public partial class ArenaApp
    {
        int hangarScroll = -1;      // the chooser's first card (-1: it opens with the equipped one in view)
        int hangarScrollFor = -1;   // the slot hangarScroll belongs to
        int skinScroll;             // the Weapon skin chooser's first card

        /// Your card and menus, then the arena. The floor (ReactiveFloorUi.cs) only shows in Top-down: hidden while that is retired (`Flat2D`).
        static readonly int[] HbOrder = Flat2D ? new[] { 0, 3, 4, 2, 1, 5, 6, SkinSection, FloorSection } : new[] { 0, 3, 4, 2, 1, 5, 6, SkinSection };

        // The panel and its columns (the Game Mode page's sizes).
        static Rect HbPanel => new Rect(PartyX, ModePageTop, W - 2f * PartyX, ModePageBottom - ModePageTop);
        const float HbListW = 270f, HbSideW = 300f, HbColGap = 22f, HbTop = ModePageTop + 64f, HbBottom = ModePageBottom - 18f;
        static float HbX => PartyX + 20f;
        static float HbX2 => HbX + HbListW + HbColGap;
        static float HbW2 => W - 2f * PartyX - 40f - HbListW - HbSideW - 2f * HbColGap;
        static float HbSX => HbX2 + HbW2 + HbColGap;
        static Rect HbScope => new Rect(HbX2, HbTop + 36f, HbW2, 258f);
        static V2 HbStand => new V2(HbScope.center.x, HbScope.y + 118f);
        static Rect HbStrip => new Rect(HbX2, HbScope.yMax + 48f, HbW2, 118f);

        /// The panel, its header band and the column rails; returns the accent.
        Color HbFrame(float t, int sel)
        {
            var r = HbPanel;
            var acc = CrtStyle.Accent ?? CrtStyle.Ink;
            LobbyKit.Panel(r);
            ModeGlass(r, acc);
            const string title = "LOOK";
            float tx = r.x + 20f, y = r.y + 12f, tw = LobbyKit.SpacedWidth(title, 18, 4f);
            LobbyKit.Spaced(new Rect(tx, y + 4f, tw + 12f, 24f), title, 18, acc, TextAnchor.MiddleLeft, 4f);
            Ui.Label(new Rect(tx + tw + 22f, y + 6f, r.width - tw - 80f, 22f), "What you wear, on your card and in the arena. Hover a choice to try it on, click to equip it.", 12, CrtStyle.Desc, TextAnchor.MiddleLeft);
            Ui.Fill(new Rect(r.x + 20f, y + 38f, r.width - 40f, 1f), acc.WithAlpha(0.3f));
            ModeSeparator(HbX + HbListW + HbColGap * 0.5f, HbTop, HbBottom, t, acc, 0f);
            ModeSeparator(HbX2 + HbW2 + HbColGap * 0.5f, HbTop, HbBottom, t, acc, 0.5f);
            return acc;
        }

        /// The slot list: numbered rows as the mode page's, each with a picture of what you wear. A click opens that slot.
        void HbSlotList(Profile p, float t, int sel, Color acc)
        {
            int count = HbOrder.Length;
            LobbyKit.Heading(HbX, HbTop, HbListW, "SLOTS", count + " TO WEAR", fxReduced, 14);
            float y = HbTop + 36f, step = (HbBottom - y) / count;
            for (int k = 0; k < count; k++)
            {
                int i = HbOrder[k];
                var r = new Rect(HbX, y + k * step, HbListW, step - 5f);
                bool on = i == sel, hover = GUI.enabled && r.Contains(Event.current.mousePosition);
                Ui.NoteHover(r);
                CrtKit.SoftBox(r, on ? acc : CrtStyle.Ink, on, hover, false);
                var tc = CrtKit.SoftText(on ? acc : CrtStyle.Ink, on || hover);
                Ui.Label(new Rect(r.x + 8f, r.y, 22f, r.height), (k + 1).ToString("00"), 10, tc.WithAlpha(0.6f), TextAnchor.MiddleLeft);
                var th = new Rect(r.x + 30f, r.y + 6f, 62f, r.height - 12f);
                string name;
                if (i == SkinSection)
                {
                    Ui.Fill(th, new Color(0.03f, 0.03f, 0.035f, 0.95f));
                    Ui.Icon(new Rect(th.center.x - 14f, th.center.y - 14f, 28f, 28f), PixelArt.Get(SkinIcon), Color.white);
                    name = Defs.KitName(kitChoice);
                }
                else if (i == FloorSection)
                {
                    if (BeginUiGl())
                    {
                        DrawFloorDemo(th, floorStyle, 0.5f, t, (on ? acc : CrtStyle.Ink).ToRgba(1f), false, 0.14f);  // ReactiveFloorUi.cs
                        EndUiGl();
                    }
                    name = FloorStyleNames[floorStyle];
                }
                else
                {
                    var kind = KindOfSection(i);
                    var c = Rank.Cosmetic(p.Equipped(kind));
                    RowThumb(th, kind, c, p, t, true);
                    name = c != null ? StripKind(c.Name) : NoneName(kind);
                }
                CrtKit.Frame(th, 1f, (on ? acc : CrtStyle.Ink).WithAlpha(on ? 0.6f : 0.25f));
                float nx = th.xMax + 10f, nw = r.xMax - 8f - nx;
                LobbyKit.Spaced(new Rect(nx, r.y + 7f, nw, 12f), CosmeticSections[i].ToUpperInvariant(), 9, on ? acc : CrtStyle.Dim, TextAnchor.MiddleLeft, 1.4f);
                LobbyKit.Fit(new Rect(nx, r.y + 20f, nw, r.height - 24f), name, 14, 10, tc, TextAnchor.MiddleLeft, true, false);
                if (Ui.HitArea(r) && i != cosmeticsSection)
                {
                    cosmeticsSection = i;
                    hangarScroll = -1;
                    skinDrop = -1;
                }
            }
        }

        /// The scope: your background dimmed behind the mode page's spotlight, the floor rings; what stands on it is drawn after,
        /// then HbScopeFinish.
        void HbScopeBack(int bg, float t, bool calm, Color acc)
        {
            var sc = HbScope;
            ModeScope(sc, "", "");
            int keepBg = menuBg;
            if (bg >= 0)
                menuBg = bg;
            if (BeginUiGl())
            {
                BackgroundThumb(sc, CrtStyle.Ink, 0f);
                EndUiGl();
            }
            menuBg = keepBg;
            Ui.Fill(sc, new Color(0.02f, 0.02f, 0.025f, 0.55f));
            GUI.BeginGroup(sc);
            float rr = sc.height * 0.62f, rw = rr * 1.15f;
            Ui.RadialGlow(new Rect(sc.width / 2f - rw, sc.height / 2f + 6f - rr, rw * 2f, rr * 2f), acc.WithAlpha(0.16f));
            GUI.EndGroup();
            if (BeginUiGl())
            {
                UiModelAt(V2.Zero, 1f);
                UiClip(sc);
                HgEllipse(new V2(HbStand.X, HbStand.Y + 28f), 190f, 40f, acc.ToRgba(0.2f));
                HgEllipse(new V2(HbStand.X, HbStand.Y + 28f), 120f, 25f, acc.ToRgba(0.12f));
                EndUiGl();
            }
        }

        void HbScopeFinish(Color acc)
        {
            var sc = HbScope;
            ModeScopeFinish(sc);
            HuntBox(sc, acc.WithAlpha(0.45f));
        }

        /// The chooser's heading with the paging keys at its right; returns the first card shown.
        int HbStripHead(string head, int count, int first, int fit, bool calm)
        {
            var s = HbStrip;
            float hy = s.y - 36f;
            LobbyKit.Heading(HbX2, hy, HbW2, head, null, fxReduced, 14);
            int maxScroll = Mathf.Max(0, count - fit);
            if (maxScroll > 0)
            {
                var nx = new Rect(HbX2 + HbW2 - 26f, hy + 4f, 26f, 22f);
                var pv = new Rect(nx.x - 30f, nx.y, 26f, 22f);
                Ui.Label(new Rect(pv.x - 130f, hy + 4f, 122f, 22f), (first + 1) + "-" + Mathf.Min(count, first + fit) + " OF " + count, 10, CrtStyle.Dim, TextAnchor.MiddleRight, true);
                if (DkKey(pv, "<", false, calm, size: 13, enabled: first > 0))
                    first = Mathf.Max(0, first - fit);
                if (DkKey(nx, ">", false, calm, size: 13, enabled: first < maxScroll))
                    first = Mathf.Min(maxScroll, first + fit);
            }
            return Mathf.Clamp(first, 0, maxScroll);
        }

        /// One choice card: the mode page's lit box (soft, the accent when equipped), dashed when locked.
        void HbCard(Rect r, bool ok, bool on, bool hover, Color acc)
        {
            Ui.NoteHover(r);
            if (ok || hover)
                CrtKit.SoftBox(r, on ? acc : CrtStyle.Ink, on, hover, false);
            else
            {
                Ui.Fill(r, CrtStyle.Dim.WithAlpha(0.015f));
                CrtKit.Dashed(r, 1f, CrtStyle.Dim.WithAlpha(0.3f));
            }
        }

        void HbCardText(Rect r, string name, bool ok, bool on, bool hover, string lockText, Color acc)
        {
            var tc = ok ? CrtKit.SoftText(on ? acc : CrtStyle.Ink, on || hover) : CrtStyle.Dim.WithAlpha(0.7f);
            LobbyKit.Fit(new Rect(r.x + 8f, r.y + 68f, r.width - 16f, 20f), name, 13, 9, tc, TextAnchor.MiddleLeft, true, false);
            var status = new Rect(r.x + 8f, r.y + 90f, r.width - 16f, 16f);
            if (on)
                DkTag(DkTagAt(r.xMax - 8f, status.center.y, "EQUIPPED", 10, 16f), "EQUIPPED", acc, 10);
            else if (!ok)
            {
                Ui.Icon(new Rect(status.x, status.y + 2f, 12f, 12f), PixelArt.Get("ui_lock"), CrtStyle.Dim);
                LobbyKit.Spaced(new Rect(status.x + 16f, status.y, status.width - 16f, status.height), lockText, 9, CrtStyle.Dim, TextAnchor.MiddleLeft, 1.4f);
            }
            else
                LobbyKit.Spaced(status, hover ? (r.width >= 100f ? "CLICK TO EQUIP" : "EQUIP") : "OWNED", 9, hover ? Color.white : CrtStyle.Dim, TextAnchor.MiddleLeft, 1.4f);
        }

        /// A sidebar records row (label left, value right, every other row shaded), as YOUR RECORDS on the mode page.
        void HbRecord(float y, int i, string label, string value)
        {
            var rr = new Rect(HbSX, y, HbSideW, 26f);
            if (i % 2 == 0)
                Ui.Fill(rr, CrtStyle.Ink.WithAlpha(0.05f));
            Ui.Label(new Rect(rr.x + 10f, rr.y, HbSideW * 0.5f, rr.height), label, 11, CrtStyle.Dim, TextAnchor.MiddleLeft, true);
            LobbyKit.Fit(new Rect(rr.x + HbSideW * 0.4f, rr.y, HbSideW * 0.6f - 10f, rr.height), value, 15, 10, ValueCol, TextAnchor.MiddleRight, fxReduced, false);
        }

        void DrawHangarPage(Rect page, Profile p, float t, bool calm)
        {
            if (cosmeticsSection == SkinSection)
            {
                DrawHangarSkin(p, t, calm);
                return;
            }
            if (cosmeticsSection == FloorSection)
            {
                DrawHangarFloor(p, t, calm);  // ReactiveFloorUi.cs
                return;
            }
            int rank = p.RankNow;
            var ev = Event.current;
            var m = ev.mousePosition;
            int sel = Mathf.Clamp(cosmeticsSection, 0, SkinSection - 1);
            cosmeticsSection = sel;
            var kind = KindOfSection(sel);
            var items = Rank.OfKind(kind);
            items.Insert(0, null);
            var acc = HbFrame(t, sel);

            // The choices: as many cards as fit the column, the equipped one in view when the slot opens.
            var strip = HbStrip;
            const float minW = 104f, gap = 8f;
            int fit = Mathf.Max(1, (int)((strip.width + gap) / (minW + gap)));
            float cardW = (strip.width - (fit - 1) * gap) / fit;
            string equipped = p.Equipped(kind);
            if (hangarScrollFor != sel || hangarScroll < 0)
            {
                hangarScrollFor = sel;
                int eq = 0;
                for (int i = 0; i < items.Count; i++)
                    if (equipped == (items[i] == null ? "" : items[i].Id))
                        eq = i;
                hangarScroll = eq - fit / 2;
            }
            if (GUI.enabled && ev.type == EventType.ScrollWheel && strip.Contains(m))
            {
                hangarScroll += ev.delta.y > 0f ? 1 : -1;
                ev.Use();
            }
            hangarScroll = Mathf.Clamp(hangarScroll, 0, Mathf.Max(0, items.Count - fit));
            int got = 0, next = -1;
            for (int i = 0; i < items.Count; i++)
                if (items[i] == null || rank >= items[i].Rank)
                    got++;
                else if (next < 0 || items[i].Rank < items[next].Rank)
                    next = i;
            hangarScroll = HbStripHead(CosmeticSections[sel], items.Count, hangarScroll, fit, calm);
            int tryIdx = -1;
            for (int i = hangarScroll; i < Mathf.Min(items.Count, hangarScroll + fit); i++)
                if (GUI.enabled && HgCardRect(strip, 0f, cardW, gap, i - hangarScroll).Contains(m))
                    tryIdx = i;
            CosmeticKind? tryKind = tryIdx >= 0 ? kind : (CosmeticKind?)null;
            string tryId = tryIdx >= 0 ? (items[tryIdx] == null ? "" : items[tryIdx].Id) : null;
            string tryName = tryIdx >= 0 ? (items[tryIdx] == null ? NoneName(kind) : StripKind(items[tryIdx].Name)) : null;

            // The scope: you on your background (or the one tried on), your name in its effect and your title at its foot.
            LobbyKit.Heading(HbX2, HbTop, HbW2, "PREVIEW", tryName != null ? "TRYING ON" : "WEARING NOW", fxReduced, 14);
            int bgTry = kind == CosmeticKind.Background && tryId != null ? (tryId == "" ? PreviousBackground() : BackgroundIndexOfCosmetic(tryId)) : -1;
            HbScopeBack(bgTry, t, calm, acc);
            int trail = Rank.TrailIndex(tryKind == CosmeticKind.Trail ? tryId : p.Trail);
            int aim = tryKind == CosmeticKind.AimLine ? Rank.AimLineIndex(tryId) : AimLook();
            int cursor = tryKind == CosmeticKind.Cursor ? Rank.CursorIndex(tryId) : CursorLook();
            if (BeginUiGl())
            {
                UiClip(HbScope);
                UiScene("hangar", HbStand, 2.5f, HbScope, () =>
                {
                    DrawTrailSample(trail, 95f, t, 14f);
                    if (kind == CosmeticKind.AimLine)
                        DrawAimLook(aim, new V2(18f, 0f), new V2(1f, 0f), 60f, t, AimSampleColor, true);
                    DrawGenericPlayer(t, trail != 0 || kind == CosmeticKind.AimLine ? (float?)PwAcross : null);
                }, true);
                if (kind == CosmeticKind.Cursor)
                    DrawCursorSample(cursor, new V2(HbStand.X + 160f, HbStand.Y), t);
                EndUiGl();
            }
            HbScopeFinish(acc);
            var sc = HbScope;
            PwSpinKey(PwSpinSpot(sc));
            int fx = tryKind == CosmeticKind.NameEffect ? Rank.NameFxIndex(tryId) : Rank.Owns(rank, p.NameFx) ? Rank.NameFxIndex(p.NameFx) : 0;
            int nsize = 26;
            while (nsize > 16 && Ui.TextWidth(nameText, nsize, true) + 10f > sc.width - 40f)
                nsize--;
            DrawName(new Rect(sc.x, sc.yMax - 58f, sc.width, 34f), nameText, nsize, fx, t, Color.white, TextAnchor.MiddleCenter, true);
            LobbyKit.Spaced(new Rect(sc.x, sc.yMax - 24f, sc.width, 14f), (Rank.Title(rank) + "  ·  Rank " + rank).ToUpperInvariant(), 10, acc, TextAnchor.MiddleCenter, 2.4f);
            if (tryName != null)
                LobbyKit.Spaced(new Rect(sc.x + 12f, sc.y + 8f, sc.width - 24f, 14f), tryName.ToUpperInvariant(), 10, Color.white, TextAnchor.MiddleLeft, 2f);

            HbSlotList(p, t, sel, acc);

            // The cards.
            for (int i = hangarScroll; i < Mathf.Min(items.Count, hangarScroll + fit); i++)
            {
                var c = items[i];
                string id = c == null ? "" : c.Id;
                bool ok = c == null || rank >= c.Rank, on = equipped == id, hover = i == tryIdx;
                var r = HgCardRect(strip, 0f, cardW, gap, i - hangarScroll);
                HbCard(r, ok, on, hover, acc);
                var th = new Rect(r.x + 6f, r.y + 6f, r.width - 12f, 58f);
                RowThumb(th, kind, c, p, t, ok);
                if (!ok)
                    Ui.Fill(th, new Color(0.02f, 0.02f, 0.025f, 0.45f));
                CrtKit.Frame(th, 1f, CrtStyle.Ink.WithAlpha(ok ? 0.3f : 0.12f));
                HbCardText(r, c != null ? StripKind(c.Name) : NoneName(kind), ok, on, hover, c != null ? "RANK " + c.Rank : "", acc);
                if (ok && !on && Ui.HitArea(r))
                    EquipCosmetic(p, kind, id);
            }

            // The sidebar: your lobby card, the slot's records, what it is.
            float sy = HbTop;
            LobbyKit.Heading(HbSX, sy, HbSideW, "LOBBY CARD", "AS OTHERS SEE IT", fxReduced, 14);
            DrawLookCard(new Rect(HbSX, sy + 38f, HbSideW, 88f), p, t, tryKind, tryId);
            sy += 140f;
            LobbyKit.Heading(HbSX, sy, HbSideW, CosmeticSections[sel], null, fxReduced, 14);
            sy += 38f;
            var eqDef = Rank.Cosmetic(equipped);
            HbRecord(sy, 0, "EQUIPPED", eqDef != null ? StripKind(eqDef.Name) : NoneName(kind));
            HbRecord(sy + 27f, 1, "UNLOCKED", got + " / " + items.Count);
            HbRecord(sy + 54f, 2, "NEXT", next >= 0 ? "Rank " + items[next].Rank : "All yours");
            sy += 54f + 27f + 14f;
            LobbyKit.Heading(HbSX, sy, HbSideW, "ABOUT", null, fxReduced, 14);
            sy += 38f;
            Ui.Label(new Rect(HbSX, sy, HbSideW, 90f), LookSubs[sel], 12, CrtStyle.Desc, TextAnchor.UpperLeft, false, true);
            if (kind == CosmeticKind.Background)  // the main menu keeps the Holo Floor unless this is on (MenuBackgrounds.cs)
            {
                bool ov = DkSwitch(new Rect(HbSX, HbBottom - 26f, HbSideW, 24f), menuBgOverride, "Override menu background");
                if (ov != menuBgOverride)
                    SetMenuBgOverride(ov);
            }
            LobbyGlowBox(HbPanel);
        }

        /// The Weapon skin slot in this look: your weapon in the hovered or equipped skin in the scope, its skins under it, and
        /// in the sidebar the class, role and weapon dropdowns over your expertise in the class.
        void DrawHangarSkin(Profile p, float t, bool calm)
        {
            var ev = Event.current;
            var m = ev.mousePosition;
            var acc = HbFrame(t, SkinSection);

            // The dropdowns (an open one takes the click first; its list opens downward over the sidebar, drawn last).
            float dy = HbTop + 38f;
            var fields = new Rect[3];
            for (int i = 0; i < 3; i++)
                fields[i] = new Rect(HbSX + 84f, dy + i * 36f, HbSideW - 84f, 30f);
            WeaponDef[] weapons;
            SkinWeaponNow(out weapons);
            var kitNames = new string[Defs.KitCount];
            for (int i = 0; i < Defs.KitCount; i++)
                kitNames[i] = Defs.KitName((Kit)i);
            var roleNames = new string[3];
            var roleLocked = new bool[3];
            for (int r = 0; r < 3; r++)
            {
                roleNames[r] = Defs.Get((Role)r).Name;
                roleLocked[r] = Defs.KitLocked((Role)r, skinKit);
            }
            skinDropAt = Time.frameCount;
            if (GUI.enabled && skinDrop >= 0)
            {
                int pick = skinDrop == 0 ? DkDropClick(fields[0], kitNames.Length, false)
                    : skinDrop == 1 ? DkDropClick(fields[1], 3, false, roleLocked)
                    : DkDropClick(fields[2], Mathf.Max(1, weapons.Length), false);
                if (pick >= 0)
                    SkinDropPick(skinDrop, pick);
                if (pick == -2)
                    skinDrop = fields[0].Contains(m) && skinDrop != 0 ? 0 : fields[1].Contains(m) && skinDrop != 1 ? 1 : fields[2].Contains(m) && skinDrop != 2 ? 2 : -1;
                else if (pick >= 0)
                    skinDrop = -1;
                for (int r = 0; r < 3; r++)
                    roleLocked[r] = Defs.KitLocked((Role)r, skinKit);
            }
            var weapon = SkinWeaponNow(out weapons);
            var weaponNames = new string[weapons.Length];
            for (int i = 0; i < weapons.Length; i++)
                weaponNames[i] = weapons[i].Name;
            Kit kit = skinKit;
            var skins = weapon != null ? Expertise.For(weapon.Id) : new System.Collections.Generic.List<WeaponSkinDef>();
            skins.Insert(0, null);
            string equipped = weapon != null ? p.SkinOf(weapon.Id) : "";
            bool listUp = skinDrop >= 0;

            var strip = HbStrip;
            const float minW = 104f, gap = 8f;
            int fit = Mathf.Max(1, (int)((strip.width + gap) / (minW + gap)));
            float cardW = (strip.width - (fit - 1) * gap) / fit;
            if (GUI.enabled && !listUp && ev.type == EventType.ScrollWheel && strip.Contains(m))
            {
                skinScroll += ev.delta.y > 0f ? 1 : -1;
                ev.Use();
            }
            skinScroll = Mathf.Clamp(skinScroll, 0, Mathf.Max(0, skins.Count - fit));
            bool wasOn = GUI.enabled;
            GUI.enabled = wasOn && !listUp;
            skinScroll = HbStripHead("SKINS  ·  " + (weapon != null ? weapon.Name : ""), skins.Count, skinScroll, fit, calm);
            int hover = -1;
            for (int i = skinScroll; i < Mathf.Min(skins.Count, skinScroll + fit); i++)
                if (GUI.enabled && HgCardRect(strip, 0f, cardW, gap, i - skinScroll).Contains(m))
                    hover = i;
            var shown = hover >= 0 ? skins[hover] : Expertise.Skin(equipped);

            // The scope.
            LobbyKit.Heading(HbX2, HbTop, HbW2, "PREVIEW", hover >= 0 ? "TRYING ON" : "WEARING NOW", fxReduced, 14);
            HbScopeBack(-1, t, calm, acc);
            if (BeginUiGl())
            {
                UiClip(HbScope);
                bool twin = weapon != null && weapon.Id == WeaponId.TwinBlades;
                DrawSkinOnStage(twin ? HbStand : new V2(HbStand.X - 100f, HbStand.Y), 2.1f, weapon, shown, t);
                EndUiGl();
            }
            HbScopeFinish(acc);
            var sc = HbScope;
            PwSpinKey(PwSpinSpot(sc));
            Ui.Glitch(new Rect(sc.x, sc.yMax - 58f, sc.width, 34f), shown == null ? "Standard issue" : shown.Name, 24, Color.white, TextAnchor.MiddleCenter);
            LobbyKit.Spaced(new Rect(sc.x, sc.yMax - 24f, sc.width, 14f), weapon != null ? weapon.Name.ToUpperInvariant() : "", 10, acc, TextAnchor.MiddleCenter, 2.4f);

            HbSlotList(p, t, SkinSection, acc);

            for (int i = skinScroll; i < Mathf.Min(skins.Count, skinScroll + fit); i++)
            {
                var c = skins[i];
                string id = c == null ? "" : c.Id;
                bool ok = c == null || p.OwnsSkin(c), on = equipped == id, hot = i == hover;
                var r = HgCardRect(strip, 0f, cardW, gap, i - skinScroll);
                HbCard(r, ok, on, hot, acc);
                var th = new Rect(r.x + 6f, r.y + 6f, r.width - 12f, 58f);
                SkinThumb(th, weapon, c, ok);
                CrtKit.Frame(th, 1f, CrtStyle.Ink.WithAlpha(ok ? 0.3f : 0.12f));
                HbCardText(r, c == null ? "Standard issue" : c.Name, ok, on, hot, c != null ? "EXPERTISE " + c.Level : "", acc);
                if (ok && !on && weapon != null && Ui.HitArea(r) && p.EquipSkin(weapon.Id, id))
                    p.Save();
            }
            if (skins.Count == 1 && weapon != null)
            {
                var nr = HgCardRect(strip, 0f, cardW, gap, 1);
                Ui.Label(new Rect(nr.x, nr.y + 8f, strip.xMax - nr.x, strip.height - 16f), "No skins for the " + weapon.Name + " yet. They unlock here as your " + Defs.KitName(kit) + " expertise rises.", 12, CrtStyle.Desc, TextAnchor.MiddleLeft, false, true);
            }

            // The sidebar: the weapon's dropdowns, then your expertise in the class.
            LobbyKit.Heading(HbSX, HbTop, HbSideW, "WEAPON", "ANY CLASS", fxReduced, 14);
            string[] labels = { "CLASS", "ROLE", "WEAPON" };
            for (int i = 0; i < 3; i++)
                LobbyKit.Spaced(new Rect(HbSX + 4f, fields[i].y, 76f, fields[i].height), labels[i], 10, CrtStyle.Dim, TextAnchor.MiddleLeft, 1.6f);
            GUI.enabled = wasOn;
            if (DkDrop(fields[0], kitNames[(int)kit], skinDrop == 0, calm))
                skinDrop = 0;
            if (DkDrop(fields[1], roleNames[(int)skinRole], skinDrop == 1, calm))
                skinDrop = 1;
            if (DkDrop(fields[2], weapon != null ? weapon.Name : "-", skinDrop == 2, calm))
                skinDrop = 2;
            float ey = dy + 3f * 36f + 12f;
            LobbyKit.Heading(HbSX, ey, HbSideW, Defs.KitName(kit) + " expertise", null, fxReduced, 14);
            DrawExpertiseCard(new Rect(HbSX, ey + 38f, HbSideW, 88f), p, kit);
            Ui.Label(new Rect(HbSX, ey + 134f, HbSideW, 40f), "Every run's XP also goes to the class you played. Skins unlock as it rises.", 12, CrtStyle.Desc, TextAnchor.UpperLeft, false, true);
            LobbyGlowBox(HbPanel);

            if (skinDrop == 0)
                DkDropList(fields[0], kitNames, (int)kit, false);
            else if (skinDrop == 1)
                DkDropList(fields[1], roleNames, (int)skinRole, false, roleLocked);
            else if (skinDrop == 2 && weapons.Length > 0)
                DkDropList(fields[2], weaponNames, skinWeapon, false);
        }

        int skinDrop = -1;   // the Weapon skin chooser's open dropdown: 0 class, 1 role, 2 weapon (-1: none)
        int skinDropAt = -1; // the frame it was last drawn (Esc closes it only while it's on screen)

        /// A row picked in dropdown d: a new class keeps the role unless that class can't take it (then DPS), and starts on its first weapon.
        void SkinDropPick(int d, int row)
        {
            if (d == 0 && (int)skinKit != row)
            {
                skinKit = (Kit)row;
                if (Defs.KitLocked(skinRole, skinKit))
                    skinRole = Role.Dps;
                skinWeapon = 0;
            }
            else if (d == 1 && (int)skinRole != row)
            {
                skinRole = (Role)row;
                skinWeapon = 0;
            }
            else if (d == 2)
                skinWeapon = row;
            skinScroll = 0;
        }

        /// Esc with a Weapon skin dropdown open on screen: it closes (true) before the profile does.
        bool CloseSkinDrop()
        {
            bool open = skinDrop >= 0 && Time.frameCount - skinDropAt <= 2;
            skinDrop = -1;
            return open;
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
    }
}
