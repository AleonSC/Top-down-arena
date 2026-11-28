using UnityEngine;

namespace Arena
{
    /// The profile's Look tab, the **Hangar** (a page of the full-screen profile, ProfileScreen.cs): you big in the middle of a
    /// framed stage that shows your background (or the one tried on), your name in its effect, your title and your party card under
    /// it; the eight cosmetic slots in two columns either side, wired to the stage; the open slot's choices as cards along the
    /// bottom. Hover a card to try it on, click an unlocked one to equip it. The Weapon skin slot shows your weapon on the stage, your
    /// expertise in its class under it, and the class, role and weapon keys beside its skins (DrawHangarSkin).
    public partial class ArenaApp
    {
        int hangarScroll = -1;      // the chooser's first card (-1: it opens with the equipped one in view)
        int hangarScrollFor = -1;   // the slot hangarScroll belongs to

        const float HgSlotW = 300f, HgSlotH = 86f, HgSlotStep = 96f;
        static Rect HgChooser => new Rect(PartyX, ProfPageBottom - 158f, W - 2f * PartyX, 158f);
        static Rect HgStageBox => new Rect(W / 2f - 280f, ProfPageTop, 560f, 270f);
        static V2 HgStage => new V2(W / 2f, ProfPageTop + 124f);  // where you stand

        /// Slot i's box: 0..3 on the left (Frame, Trail, Background, Card background), 4..7 on the right (Name effect, Aim line,
        /// Cursor, Weapon skin): the cosmeticsSection numbers.
        static Rect HgSlotRect(int i) => new Rect(i < 4 ? PartyX : W - PartyX - HgSlotW, ProfPageTop + (i % 4) * HgSlotStep, HgSlotW, HgSlotH);

        void DrawHangarPage(Rect page, Profile p, float t, bool calm)
        {
            int rank = p.RankNow;
            var ev = Event.current;
            var m = ev.mousePosition;
            if (cosmeticsSection == SkinSection)
            {
                DrawHangarSkin(p, t, calm);  // the Weapon skin slot: its own stage, card and chooser
                return;
            }
            int sel = Mathf.Clamp(cosmeticsSection, 0, SkinSection - 1);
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

            int bgTry = kind == CosmeticKind.Background && tryId != null ? (tryId == "" ? PreviousBackground() : BackgroundIndexOfCosmetic(tryId)) : -1;
            HgStageBack(sel, bgTry, t, calm);

            // You on it: trail, aim line, cursor as the open slot needs.
            int trail = Rank.TrailIndex(tryKind == CosmeticKind.Trail ? tryId : p.Trail);
            int aim = tryKind == CosmeticKind.AimLine ? Rank.AimLineIndex(tryId) : AimLook();
            int cursor = tryKind == CosmeticKind.Cursor ? Rank.CursorIndex(tryId) : CursorLook();
            if (BeginUiGl())
            {
                UiClip(HgStageBox);
                UiModelAt(HgStage, 2.7f);
                DrawTrailSample(trail, 95f, t, 14f);
                if (kind == CosmeticKind.AimLine)
                    DrawAimLook(aim, new V2(18f, 0f), new V2(1f, 0f), 60f, t, AimSampleColor, true);  // AimLineLooks.cs
                DrawGenericPlayer(t);
                if (kind == CosmeticKind.Cursor)
                    DrawCursorSample(cursor, new V2(HgStage.X + 170f, HgStage.Y), t);  // CursorLooks.cs
                EndUiGl();
            }

            // Your name in its effect, your title, and your party card as the lobby shows it.
            int fx = tryKind == CosmeticKind.NameEffect ? Rank.NameFxIndex(tryId) : Rank.Owns(rank, p.NameFx) ? Rank.NameFxIndex(p.NameFx) : 0;
            int nsize = 36;
            while (nsize > 20 && Ui.TextWidth(nameText, nsize, true) + 10f > 540f)
                nsize--;
            DrawName(new Rect(W / 2f - 290f, HgStageBox.yMax + 4f, 580f, 46f), nameText, nsize, fx, t, Color.white, TextAnchor.MiddleCenter, true);  // NameEffects.cs
            LobbyKit.Spaced(new Rect(W / 2f - 290f, HgStageBox.yMax + 48f, 580f, 16f), (Rank.Title(rank) + "  ·  Rank " + rank).ToUpperInvariant(), 11, CrtStyle.Head, TextAnchor.MiddleCenter, 2.4f);
            DrawLookCard(new Rect(W / 2f - 170f, HgStageBox.yMax + 72f, 340f, 88f), p, t, tryKind, tryId);

            HgSlots(p, t, sel, calm);

            // The chooser.
            var ch = HgChooser;
            LobbyKit.Panel(ch);
            int got = 0;
            foreach (var c in items)
                if (c == null || rank >= c.Rank)
                    got++;
            LobbyKit.Spaced(new Rect(ch.x + 16f, ch.y + 8f, 420f, 26f), CosmeticSections[sel].ToUpperInvariant() + "  ·  " + got + " OF " + items.Count + " UNLOCKED", 14, CrtStyle.Head, TextAnchor.MiddleLeft, 2f);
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
                Ui.Fill(r, ink.WithAlpha(on ? 0.2f : hover ? 0.12f : 0.04f));
                if (ok)
                    CrtKit.Frame(r, on || hover ? 2f : 1f, on ? Color.white : ink.WithAlpha(hover ? 0.9f : 0.3f));
                else
                    CrtKit.Dashed(r, 1f, CrtStyle.Dim.WithAlpha(hover ? 0.9f : 0.55f));
                if (on && !calm)
                    Ui.NeonRim(r, ink, 0.8f);
                var th = new Rect(r.x + 8f, r.y + 8f, r.width - 16f, 42f);
                RowThumb(th, kind, c, p, t, ok);
                CrtKit.Frame(th, 1f, ink.WithAlpha(ok ? 0.45f : 0.2f));
                int size;
                bool wrap;
                string name = FitCosmeticName(c != null ? c.Name : NoneName(kind), r.width - 16f, 12, out size, out wrap);
                Ui.Label(new Rect(r.x + 8f, r.y + 54f, r.width - 16f, 20f), name, Mathf.Min(size, 15), ok ? Color.white : CrtStyle.Dim, TextAnchor.MiddleLeft, true);
                var status = new Rect(r.x + 8f, r.y + 74f, r.width - 16f, 16f);
                if (on)
                    Ui.Label(status, "EQUIPPED", 11, Color.white, TextAnchor.MiddleLeft, true);
                else if (!ok)
                {
                    Ui.Icon(new Rect(status.x, status.y + 1f, 14f, 14f), PixelArt.Get("ui_lock"), CrtStyle.Dim);
                    Ui.Label(new Rect(status.x + 18f, status.y, status.width - 18f, status.height), "RANK " + c.Rank, 11, CrtStyle.Dim, TextAnchor.MiddleLeft, true);
                }
                else
                    Ui.Label(status, hover ? "CLICK TO EQUIP" : (c == null ? "default" : "unlocked"), 11, hover ? Color.white : ink, TextAnchor.MiddleLeft, true);
                if (ok && !on && Ui.HitArea(r))
                    EquipCosmetic(p, kind, id);
            }
            if (maxScroll > 0)
                Ui.Label(new Rect(ch.x, ch.yMax - 15f, ch.width, 12f), (hangarScroll + 1) + " TO " + Mathf.Min(items.Count, hangarScroll + fit) + " OF " + items.Count + "  ·  WHEEL OR ARROWS", 9, CrtStyle.Dim, TextAnchor.MiddleCenter, true);
        }

        /// The stage's frame: your background (bg >= 0: that one instead, being tried on), dimmed, the light and rings on its
        /// floor, and the wires from the slots to it (the open one lit). Whatever stands on it is drawn after.
        void HgStageBack(int sel, int bg, float t, bool calm)
        {
            var box = HgStageBox;
            int keepBg = menuBg;
            if (bg >= 0)
                menuBg = bg;  // (only for the draw: nothing is saved)
            Ui.Fill(box, new Color(0f, 0f, 0f, 0.6f));
            if (BeginUiGl())
            {
                BackgroundThumb(box, CrtStyle.Ink, 0f);
                EndUiGl();
            }
            menuBg = keepBg;
            Ui.Fill(box, new Color(0f, 0f, 0f, 0.45f));
            LobbyKit.Panel(box, true, false);
            Ui.Label(new Rect(box.x + 12f, box.yMax - 20f, box.width - 24f, 14f), "TRY IT ON  ·  HOVER A CARD", 9, CrtStyle.Dim, TextAnchor.MiddleCenter, true);
            if (!BeginUiGl())
                return;
            UiModelAt(V2.Zero, 1f);
            UiClip(box);
            GlowDisc(HgStage, 210f, CrtStyle.Ink.ToRgba(1f), calm ? 0.16f : 0.18f + 0.04f * Mathf.Sin(t * 1.3f));  // the light where you stand
            HgEllipse(new V2(HgStage.X, HgStage.Y + 26f), 230f, 56f, CrtStyle.Ink.ToRgba(0.22f));
            HgEllipse(new V2(HgStage.X, HgStage.Y + 26f), 150f, 36f, CrtStyle.Ink.ToRgba(0.14f));
            UiNoClip();
            for (int i = 0; i < 8; i++)
            {
                var sr = HgSlotRect(i);
                bool on = i == sel;
                var from = new V2(i < 4 ? sr.xMax : sr.x, sr.center.y);
                var to = new V2(i < 4 ? box.x : box.xMax, box.y + 40f + (i % 4) * 56f);
                var mid = new V2(from.X + (i < 4 ? 8f : -8f), from.Y);
                var c = on ? CrtStyle.Ink.ToRgba(0.95f) : CrtStyle.Ink.ToRgba(0.2f);
                Line(from, mid, on ? 2f : 1f, c);
                Line(mid, to, on ? 2f : 1f, c);
                Circle(from, on ? 3.5f : 2.5f, c, 10);
                Circle(to, on ? 3.5f : 2.5f, c, 10);
            }
            EndUiGl();
        }

        /// The eight slots; a click opens that slot.
        void HgSlots(Profile p, float t, int sel, bool calm)
        {
            for (int i = 0; i < 8; i++)
                if (DrawHangarSlot(HgSlotRect(i), i, p, t, i == sel, calm) && i != cosmeticsSection)
                {
                    cosmeticsSection = i;
                    hangarScroll = -1;
                }
        }

        int skinScroll;  // the Weapon skin chooser's first card

        /// The Weapon skin slot: your weapon in the hovered or equipped skin on the stage, your expertise in the class under it, and
        /// along the bottom the class, role and weapon keys (any of them, starting on the lobby's) beside that weapon's skins.
        void DrawHangarSkin(Profile p, float t, bool calm)
        {
            var ev = Event.current;
            var m = ev.mousePosition;
            var ink = CrtStyle.Ink;
            WeaponDef[] weapons;
            var weapon = SkinWeaponNow(out weapons);  // WeaponSkinUi.cs
            Kit kit = skinKit;
            Role role = skinRole;
            var skins = weapon != null ? Expertise.For(weapon.Id) : new System.Collections.Generic.List<WeaponSkinDef>();
            skins.Insert(0, null);  // null: the standard look
            string equipped = weapon != null ? p.SkinOf(weapon.Id) : "";

            // The chooser's layout: the keys on the left, the skin cards on the right.
            var ch = HgChooser;
            const float cardW = 148f, cardH = 96f, gap = 10f, keysW = 560f;
            var strip = new Rect(ch.x + 16f + keysW + 24f, ch.y + 38f, ch.xMax - 16f - (ch.x + 16f + keysW + 24f), cardH);
            int fit = Mathf.Max(1, (int)((strip.width + gap) / (cardW + gap)));
            int maxScroll = Mathf.Max(0, skins.Count - fit);
            if (GUI.enabled && ev.type == EventType.ScrollWheel && strip.Contains(m))
            {
                skinScroll += ev.delta.y > 0f ? 1 : -1;
                ev.Use();
            }
            skinScroll = Mathf.Clamp(skinScroll, 0, maxScroll);
            int hover = -1;
            for (int i = skinScroll; i < Mathf.Min(skins.Count, skinScroll + fit); i++)
                if (GUI.enabled && HgCardRect(strip, 0f, cardW, gap, i - skinScroll).Contains(m))
                    hover = i;
            var shown = hover >= 0 ? skins[hover] : Expertise.Skin(equipped);

            // The stage: you with the weapon in the skin.
            HgStageBack(SkinSection, -1, t, calm);
            if (BeginUiGl())
            {
                UiClip(HgStageBox);
                bool twin = weapon != null && weapon.Id == WeaponId.TwinBlades;
                DrawSkinOnStage(twin ? HgStage : new V2(HgStage.X - 120f, HgStage.Y), 2.2f, weapon, shown, t);
                EndUiGl();
            }
            LobbyKit.Spaced(new Rect(HgStageBox.x + 14f, HgStageBox.y + 10f, HgStageBox.width - 28f, 16f),
                (shown == null ? "STANDARD ISSUE" : shown.Name.ToUpperInvariant()) + (weapon != null ? "  ·  " + weapon.Name.ToUpperInvariant() : ""), 11, CrtStyle.Head, TextAnchor.MiddleLeft, 2f);

            // Under it: your expertise in the class.
            var below = new Rect(W / 2f - 280f, HgStageBox.yMax + 10f, 560f, 16f);
            LobbyKit.Spaced(below, Defs.KitName(kit).ToUpperInvariant() + " EXPERTISE", 11, CrtStyle.Head, TextAnchor.MiddleCenter, 2.4f);
            DrawExpertiseCard(new Rect(W / 2f - 220f, below.yMax + 8f, 440f, 88f), p, kit);  // WeaponSkinUi.cs
            Ui.Label(new Rect(W / 2f - 280f, below.yMax + 100f, 560f, 18f), "Every run's XP also goes to the class you played.", 12, CabSoft, TextAnchor.MiddleCenter);

            HgSlots(p, t, SkinSection, calm);

            // The chooser: class, role and weapon keys, then the skins.
            LobbyKit.Panel(ch);
            LobbyKit.Spaced(new Rect(ch.x + 16f, ch.y + 8f, keysW, 26f), "WEAPON SKIN  ·  " + Defs.KitName(kit).ToUpperInvariant() + " " + Defs.Get(role).Name.ToUpperInvariant(), 14, CrtStyle.Head, TextAnchor.MiddleLeft, 2f);
            Ui.Label(new Rect(strip.x, ch.y + 8f, strip.width, 26f), "One per weapon, earned with expertise.  Hover a card to try it on.", 12, CabSoft, TextAnchor.MiddleRight, false);
            float kx = ch.x + 16f, ckw = (keysW - 7f * 4f) / Defs.KitCount;
            for (int i = 0; i < Defs.KitCount; i++)
                if (DkKey(new Rect(kx + i * (ckw + 4f), ch.y + 40f, ckw, 26f), Defs.KitName((Kit)i).ToUpperInvariant(), (int)kit == i, calm, size: 10, minSize: 7) && (int)kit != i)
                {
                    skinKit = (Kit)i;
                    if (Defs.KitLocked(skinRole, skinKit))
                        skinRole = Role.Dps;
                    skinWeapon = 0;
                    skinScroll = 0;
                }
            float rkw = (keysW - 2f * 4f) / 3f;
            for (int r = 0; r < 3; r++)
            {
                var rk = (Role)r;
                bool was = GUI.enabled;
                GUI.enabled = was && !Defs.KitLocked(rk, kit);
                if (DkKey(new Rect(kx + r * (rkw + 4f), ch.y + 72f, rkw, 26f), Defs.Get(rk).Name.ToUpperInvariant(), role == rk, calm, size: 11, minSize: 8) && role != rk)
                {
                    skinRole = rk;
                    skinWeapon = 0;
                    skinScroll = 0;
                }
                GUI.enabled = was;
            }
            float wkw = (keysW - 4f * Mathf.Max(0, weapons.Length - 1)) / Mathf.Max(1, weapons.Length);
            for (int i = 0; i < weapons.Length; i++)
                if (DkKey(new Rect(kx + i * (wkw + 4f), ch.y + 104f, wkw, 30f), weapons[i].Name.ToUpperInvariant(), i == skinWeapon, calm, size: 12, minSize: 8) && i != skinWeapon)
                {
                    skinWeapon = i;
                    skinScroll = 0;
                }
            for (int i = skinScroll; i < Mathf.Min(skins.Count, skinScroll + fit); i++)
            {
                var c = skins[i];
                string id = c == null ? "" : c.Id;
                bool ok = c == null || p.OwnsSkin(c), on = equipped == id, hot = i == hover;
                var r = HgCardRect(strip, 0f, cardW, gap, i - skinScroll);
                Ui.NoteHover(r);
                Ui.Fill(r, ink.WithAlpha(on ? 0.2f : hot ? 0.12f : 0.04f));
                if (ok)
                    CrtKit.Frame(r, on || hot ? 2f : 1f, on ? Color.white : ink.WithAlpha(hot ? 0.9f : 0.3f));
                else
                    CrtKit.Dashed(r, 1f, CrtStyle.Dim.WithAlpha(hot ? 0.9f : 0.55f));
                if (on && !calm)
                    Ui.NeonRim(r, ink, 0.8f);
                var th = new Rect(r.x + 8f, r.y + 8f, r.width - 16f, 42f);
                SkinThumb(th, weapon, c, ok);  // WeaponSkinUi.cs
                CrtKit.Frame(th, 1f, ink.WithAlpha(ok ? 0.45f : 0.2f));
                string name = c == null ? "Standard issue" : c.Name;
                int size = 15;
                while (size > 11 && Ui.TextWidth(name, size, true) > r.width - 16f)
                    size--;
                Ui.Label(new Rect(r.x + 8f, r.y + 54f, r.width - 16f, 20f), name, size, ok ? Color.white : CrtStyle.Dim, TextAnchor.MiddleLeft, true);
                var status = new Rect(r.x + 8f, r.y + 74f, r.width - 16f, 16f);
                if (on)
                    Ui.Label(status, "EQUIPPED", 11, Color.white, TextAnchor.MiddleLeft, true);
                else if (!ok)
                {
                    Ui.Icon(new Rect(status.x, status.y + 1f, 14f, 14f), PixelArt.Get("ui_lock"), CrtStyle.Dim);
                    Ui.Label(new Rect(status.x + 18f, status.y, status.width - 18f, status.height), "EXPERTISE " + c.Level, 11, CrtStyle.Dim, TextAnchor.MiddleLeft, true);
                }
                else
                    Ui.Label(status, hot ? "CLICK TO EQUIP" : (c == null ? "default" : "unlocked"), 11, hot ? Color.white : ink, TextAnchor.MiddleLeft, true);
                if (ok && !on && weapon != null && Ui.HitArea(r) && p.EquipSkin(weapon.Id, id))
                    p.Save();
            }
            if (skins.Count == 1 && weapon != null)
            {
                var nr = HgCardRect(strip, 0f, cardW, gap, 1);
                Ui.Label(new Rect(nr.x, nr.y + 8f, strip.xMax - nr.x, cardH - 16f), "No skins for the " + weapon.Name + " yet. They unlock here as your " + Defs.KitName(kit) + " expertise rises.", 12, CabSoft, TextAnchor.MiddleLeft, false, true);
            }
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
            Ui.Fill(r, new Color(0f, 0f, 0f, 0.35f));
            Ui.Fill(r, ink.WithAlpha(on ? 0.16f : hover ? 0.09f : 0.04f));
            CrtKit.Frame(r, on ? 2f : 1f, on ? ink : ink.WithAlpha(hover ? 0.6f : 0.25f));
            if (on)
            {
                Ui.Fill(new Rect(r.x, r.y, 3f, r.height), ink);
                if (!calm)
                    Ui.NeonRim(r, ink, 0.7f);
            }
            var th = new Rect(r.x + 10f, r.y + 10f, 96f, r.height - 20f);
            string name, sub;
            if (i == SkinSection)
            {
                Ui.Fill(th, new Color(0.04f, 0.04f, 0.05f, 0.95f));
                Ui.Icon(new Rect(th.center.x - 18f, th.center.y - 18f, 36f, 36f), PixelArt.Get(SkinIcon), Color.white);
                name = Defs.KitName(kitChoice);
                sub = "Expertise " + p.ExpertiseLevel(kitChoice) + "  ·  skins per weapon";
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
            Ui.Label(new Rect(tx, r.y + 12f, tw, 16f), CosmeticSections[i].ToUpperInvariant(), 11, on ? ink : CrtStyle.Head, TextAnchor.MiddleLeft, true);
            int size = 19;
            while (size > 13 && Ui.TextWidth(name, size, true) > tw)
                size--;
            Ui.Label(new Rect(tx, r.y + 30f, tw, 24f), name, size, Color.white, TextAnchor.MiddleLeft, true);
            Ui.Label(new Rect(tx, r.y + 56f, tw, 16f), sub, 12, CrtStyle.Dim, TextAnchor.MiddleLeft);
            return Ui.HitArea(r);
        }
    }
}
