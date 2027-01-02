using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The lobby loadout's right column: Role, Class, Weapon, Ability and Ultimate as dropdown boxes (DevKit's `DkPick`, one list open
    /// at a time: `loadDrop`), over the build panel: the weapon, ability and ultimate with their numbers and text, each a click to play
    /// it in the preview. Hovering a row of the Role or Class list shows a card on that role or class beside it.
    /// Preview: LOADDROP=<box 0-4>[,<hovered row>] shot.sh x lobby.
    public partial class ArenaApp
    {
        /// The loadout's grid: the preview and the boxes start PreviewTop below the body's top; the preview ends at PreviewEnd, a
        /// separator runs under it (SeparatorY), and the class title starts BottomTop down.
        const float PreviewTop = 16f, PreviewEnd = 361f, BottomTop = 387f, SeparatorY = (PreviewEnd + 6f + BottomTop) / 2f;
        const float DropH = 48f, DropGap = 8f, DropRowH = 32f;  // a box, the gap round it, and a row of its list
        const int DropRole = 0, DropClass = 1, DropWeapon = 2, DropAbility = 3, DropUlt = 4;

        int loadDrop = -1, loadDropFor = -1;  // the box whose list is open (-1 none), and whose loadout it's for (yours or a bot's)
        int loadDropPick = -1;                // a row clicked in it, applied where the loadout is drawn
        Rect loadDropField;                   // the open box
        readonly List<int> dropPicks = new List<int>();  // the open list's rows: the role, class or pick each stands for
        string[] dropNames = new string[0];
        bool[] dropLocked;
        Texture2D[] dropIcons;
        Color[] dropTints;
        int dropSel;

        /// Before anything else in the lobby sees a click: the open list takes it (a row picks and closes, anywhere else closes).
        void TickLoadDrop()
        {
            if (loadDrop < 0)
                return;
            if (lobbyTab != 0 || favOpen || vgEditOpen || ascOpen >= 0 || session.Resume != null)
                CloseLoadDrop();
            else if (GUI.enabled)
            {
                int hit = DkDropClick(loadDropField, dropNames.Length, false, dropLocked, DropRowH);
                if (hit >= 0)
                {
                    loadDropPick = hit;
                    Ui.NoteClick();
                }
                else if (hit == -2)
                    CloseLoadDrop();
            }
        }

        void CloseLoadDrop() => loadDrop = loadDropPick = -1;

        /// Box `box`'s rows for this loadout, in their pick order (empty picks are left out).
        void FillLoadDrop(LobbyEntry me, int box)
        {
            var names = new List<string>();
            dropPicks.Clear();
            dropLocked = null;
            dropIcons = null;
            dropTints = null;
            dropSel = -1;
            if (box == DropRole || box == DropClass)
            {
                int n = box == DropRole ? Defs.Roles.Length : Classes.Shown.Length;
                dropLocked = new bool[n];
                dropIcons = new Texture2D[n];
                dropSel = box == DropRole ? (int)me.Role : System.Array.IndexOf(Classes.Shown, me.Kit);
                if (box == DropRole)
                    dropTints = new Color[n];
                for (int row = 0; row < n; row++)
                {
                    int i = box == DropRole ? row : (int)Classes.Shown[row];
                    dropPicks.Add(i);
                    names.Add(box == DropRole ? Defs.Roles[i].Name : Defs.KitName((Kit)i));
                    dropLocked[row] = DropLockText(me, box, i) != null;
                    dropIcons[row] = PixelArt.Get(box == DropRole ? RoleIcons[i] : Classes.Get((Kit)i).Icon);
                    if (box == DropRole)
                        dropTints[row] = Defs.Roles[i].Color.ToColor();
                }
            }
            else
            {
                int n = box == DropWeapon ? Defs.WeaponCount(me.Role, me.Kit) : box == DropAbility ? Upgrades.AbilityLimit(me.Role, me.Kit) : Upgrades.UltKeys;
                for (int i = 0; i < n; i++)
                {
                    string name;
                    if (box == DropWeapon)
                        name = Defs.WeaponGap(me.Role, me.Kit, i) ? null : Defs.Weapon(me.Role, me.Kit, i).Name;
                    else if (box == DropAbility)
                        name = Upgrades.AbilityGap(me.Role, me.Kit, i) ? null : Upgrades.Ability(Upgrades.FirstAbility(me.Role, me.Kit, i)).Name;
                    else
                    {
                        var id = i == 0 ? Upgrades.Ultimate(me.Role, me.UltKit) : Upgrades.AltUltimate(me.Role, me.Kit, i);
                        name = id == AbilityId.None ? null : Upgrades.Ability(id).Name;
                    }
                    if (name == null)
                        continue;
                    if (dropSel < 0 && (box == DropWeapon ? WeaponKeyOn(me, i) : i == (box == DropAbility ? me.Ability : me.Ult)))
                        dropSel = names.Count;
                    dropPicks.Add(i);
                    names.Add(name);
                }
            }
            dropNames = names.ToArray();
        }

        /// Why role or class i can't be picked yet (null: it can).
        string DropLockText(LobbyEntry me, int box, int i)
        {
            if (box == DropRole)
                return (Role)i == Role.Wildcard && !WildcardOpen ? WildcardLockText : null;
            return !KitOpen((Kit)i) ? EngineerLockText : Defs.KitLocked(me.Role, (Kit)i) ? Defs.KitName((Kit)i) + ": DPS only for now" : null;
        }

        /// A row of box `box` picked: ask for it, and play it in the preview.
        void PickLoadDrop(LobbyEntry me, Session tgt, bool self, int box, int row)
        {
            if (row >= dropPicks.Count)
                return;
            int i = dropPicks[row];
            if (box <= DropClass)
            {
                if (row == dropSel)
                    return;  // (the same role or class again: keep the rest of the build)
                if (box == DropRole)
                    tgt.RequestRole((Role)i);
                else
                    tgt.RequestKit((Kit)i);
                detailSel = box == DropRole && (Role)i == Role.Wildcard ? DetailRole : 0;
                if (!self)
                    return;
                if (box == DropRole)
                {
                    hostRole = (Role)i;
                    joinRole = (Role)i;
                    wildSecond = 1;
                    wildPickOpen = -1;
                    detailSecond = false;
                }
                else
                    kitChoice = (Kit)i;
                weaponChoice = abilityChoice = ultChoice = 0;
            }
            else if (box == DropWeapon)
            {
                tgt.RequestWeapon(i);
                if (self)
                    weaponChoice = i;
                detailSel = 0;
            }
            else if (box == DropAbility)
            {
                tgt.RequestAbility(i);
                if (self)
                    abilityChoice = i;
                detailSel = 1;
                detailSecond = false;
            }
            else
            {
                if (me.Ult != i)
                    tgt.RequestUlt(i);
                if (self)
                    ultChoice = i;
                detailSel = 2;  // (the preview then casts it until you click something else)
            }
        }

        /// The column (x, w wide) from the body `r`'s top to its bottom.
        void DrawLoadoutBoxes(LobbyEntry me, Session tgt, bool self, Rect r, float x, float w, WeaponDef wdef, AbilityDef ability, AbilityDef ult, Color roleColor, float t, bool calm)
        {
            bool wild = me.Role == Role.Wildcard;  // (no class; its picks are on its slot cards: WildcardGearUi.cs)
            if (loadDrop >= 0 && (loadDropFor != me.Id || wild && loadDrop != DropRole))
                CloseLoadDrop();
            if (loadDrop >= 0)
            {
                FillLoadDrop(me, loadDrop);
                if (loadDropPick >= 0)
                {
                    PickLoadDrop(me, tgt, self, loadDrop, loadDropPick);
                    CloseLoadDrop();
                }
            }
            bool noHit = Ui.NoHit, listUp = loadDrop >= 0;
            if (listUp)
                Ui.NoHit = true;  // (nothing under an open list lights up or ticks)
            float top = r.y + PreviewTop, half = (w - DropGap) / 2f, step = DropH + DropGap, bottom = r.yMax - 12f;
            LoadoutBox(me, DropRole, new Rect(x, top, wild ? w : half, DropH), "ROLE", Defs.Get(me.Role).Name, PixelArt.Get(RoleIcons[(int)me.Role]), roleColor, calm);
            if (wild)
            {
                DrawWildSlots(me, x, top + DropH, w, r.y + PreviewEnd);  // the four slot cards
                float dy = r.y + BottomTop + 3f;  // level with the class title's letters
                DrawDetailBox(new Rect(x, dy, w, bottom - dy), me, wdef, ability, ult);
            }
            else
            {
                var ink = CrtStyle.Ink;
                var wr = new Rect(x, top + step, w, DropH);
                const float keyW = 38f;
                LoadoutBox(me, DropClass, new Rect(x + half + DropGap, top, half, DropH), "CLASS", Defs.KitName(me.Kit), PixelArt.Get(Classes.Get(me.Kit).Icon), ink, calm);
                LoadoutBox(me, DropWeapon, wr, "WEAPON", wdef.Name, null, ink, calm, keyW);
                int key = 0;  // the weapon whose variants the key opens: a variant's own is its base weapon's
                while (key < Defs.WeaponCount(me.Role, me.Kit) - 1 && !WeaponKeyOn(me, key))
                    key++;
                if (AscensionKey(new Rect(wr.xMax - DkPickCaretW - keyW, wr.y, keyW, wr.height), Defs.Weapon(me.Role, me.Kit, key).Name, true, calm))
                    ascOpen = key;
                LoadoutBox(me, DropAbility, new Rect(x, top + 2f * step, half, DropH), "ABILITY", ability.Name, null, ink, calm);
                LoadoutBox(me, DropUlt, new Rect(x + half + DropGap, top + 2f * step, half, DropH), "ULTIMATE", ult.Name, null, ink, calm);
                int playing = PlayingRow(me);  // the box the preview is playing
                LiveKeyMark(playing == 0 ? new Rect(wr.x, wr.y, wr.width - DkPickCaretW - keyW, wr.height)
                    : new Rect(playing == 1 ? x : x + half + DropGap, top + 2f * step, half - DkPickCaretW, DropH), roleColor, t, calm);
                float py = top + 3f * step + 6f;
                DrawBuildPanel(new Rect(x, py, w, bottom - py), wdef, ability, ult, calm);
            }
            Ui.NoHit = noHit;
            if (listUp)
            {
                lockedTipOn = false;  // (the boxes under the list must not show their tips)
                DkDropList(loadDropField, dropNames, dropSel, false, dropLocked, dropIcons, dropTints, DropRowH);
                if (loadDrop <= DropClass)
                    DrawDropCard(me, x, w, half, roleColor, calm);
            }
        }

        /// One box; a click opens its list.
        void LoadoutBox(LobbyEntry me, int box, Rect r, string cap, string value, Texture2D icon, Color c, bool calm, float keyW = 0f)
        {
            if (loadDrop == box)
                loadDropField = r;
            if (!DkPick(r, cap, value, icon, c, loadDrop == box, calm, keyW))
                return;
            loadDrop = box;
            loadDropFor = me.Id;
            loadDropPick = -1;
            loadDropField = r;
            FillLoadDrop(me, box);
        }

        /// The hovered row's role or class, on a card beside the list: its health, shield and speed, and what it is (or why it's locked).
        void DrawDropCard(LobbyEntry me, float x, float w, float half, Color roleColor, bool calm)
        {
            int row = Ui.NoHit || !GUI.enabled ? -1 : DkDropRowAt(loadDropField, dropNames.Length, false, DropRowH);
            if (row < 0 || Event.current.type != EventType.Repaint)
                return;
            bool role = loadDrop == DropRole;
            int i = dropPicks[row];
            var def = Defs.Get(role ? (Role)i : me.Role);
            var kit = role ? me.Kit : (Kit)i;
            bool noKit = role && (Role)i == Role.Wildcard;
            var r = new Rect(role ? x + w - half : x, loadDropField.yMax + 4f, half, 0f);
            string why = DropLockText(me, loadDrop, i), text = role ? def.Desc : KitBlurb(kit);
            float bodyW = half - 24f, wh = why != null ? Ui.TextHeight(why, 13, bodyW) + 4f : 0f;
            r.height = Mathf.Max(DkDropListRect(loadDropField, dropNames.Length, false, DropRowH).height, 108f + wh + Ui.TextHeight(text, 13, bodyW));  // (as tall as the list, or its text)
            Ui.Fill(new Rect(r.x + 4f, r.y + 6f, r.width, r.height), new Color(0f, 0f, 0f, 0.5f));
            Ui.Fill(r, CrtStyle.Bg);
            CrtKit.Frame(r, 1f, CrtStyle.Ink.WithAlpha(0.8f));
            var inner = new Rect(r.x + 12f, r.y + 8f, r.width - 24f, r.height - 16f);
            SpecHeader(new Rect(inner.x, inner.y, inner.width, 40f), role ? "ROLE" : "CLASS", dropNames[row], calm);
            float shield = Game.StartShield(role ? (Role)i : me.Role, noKit ? Kit.Soldier : kit);
            var tiles = new List<string[]>
            {
                new[] { Mathf.RoundToInt(def.Hp * (noKit ? 1f : Defs.KitHpMult(kit))).ToString(), "HEALTH" },
                new[] { Mathf.RoundToInt(def.Speed * (noKit ? 1f : Defs.KitSpeedMult(kit))).ToString(), "SPEED" },
            };
            if (shield > 0f)
                tiles.Insert(1, new[] { ((int)shield).ToString(), "SHIELD" });
            SpecTiles(new Rect(inner.x, inner.y + 46f, inner.width, 38f), tiles, calm);
            if (why != null)
                FitText(new Rect(inner.x, inner.y + 92f, inner.width, wh), why, 13, CrtStyle.Gold);
            FitText(new Rect(inner.x, inner.y + 92f + wh, inner.width, inner.height - 92f - wh), text, 13, CrtStyle.SpecText);
        }

        /// The whole build at a glance: the weapon, ability and ultimate, each with its number tiles and its text. Click one to play it in
        /// the preview.
        void DrawBuildPanel(Rect r, WeaponDef wdef, AbilityDef ability, AbilityDef ult, bool calm)
        {
            Ui.Fill(r, CrtStyle.Ink.WithAlpha(0.04f));
            CrtKit.Frame(r, 1f, CrtStyle.Ink.WithAlpha(0.35f));
            const float head = 44f, pad = 7f;
            float tw = r.width - 28f, spare = r.height;
            string text = KeyText.Fill(wdef.Desc).Replace("\n\n", "\n");
            for (int k = 0; k < 3; k++)
            {
                var a = k == 1 ? ability : ult;
                panelNeed[k] = head + 2f * pad + (k == 0 ? Ui.TextHeight(text, 13, tw) : DescAndMasteryHeight(KeyText.Fill(a.Desc), a.Id, 13, tw));
                spare -= panelNeed[k];
            }
            float third = r.height / 3f;  // equal parts while every text fits in one, else each as tall as it needs
            bool even = Mathf.Max(panelNeed[0], Mathf.Max(panelNeed[1], panelNeed[2])) <= third;
            float y = r.y;
            for (int k = 0; k < 3; k++)
            {
                float h = even ? third : panelNeed[k] + spare / 3f;
                var part = new Rect(r.x, y, r.width, h);
                var s = new Rect(r.x + 14f, y + pad, tw, h - 2f * pad);
                y += h;
                if (k > 0)
                    Ui.Fill(new Rect(s.x, part.y, s.width, 1f), CrtStyle.Ink.WithAlpha(0.3f));
                if (GUI.enabled && !Ui.NoHit && part.Contains(Event.current.mousePosition))
                    Ui.Fill(part, CrtStyle.Ink.WithAlpha(0.05f));
                var a = k == 1 ? ability : ult;
                var tiles = k == 0 ? WeaponTiles(wdef) : AbilityTiles(a, k == 2);
                float tilesW = tiles.Count * 92f + Mathf.Max(0, tiles.Count - 1) * 6f;
                SpecTiles(new Rect(s.xMax - tilesW, s.y, tilesW, 38f), tiles, calm);
                var hr = new Rect(s.x, s.y, s.width - tilesW - 12f, 40f);
                SpecHeader(hr, k == 0 ? "WEAPON" : k == 1 ? "ABILITY" : "ULTIMATE", k == 0 ? wdef.Name : a.Name, calm);
                if (k == 0 && wdef.Id == WeaponId.Vowguard && vgEditable)
                    DrawVgEditKey(new Rect(hr.xMax - 120f, s.y + 4f, 120f, 30f), calm);  // opens the chain editor (VowguardUi.cs)
                var body = new Rect(s.x, s.y + head, s.width, s.height - head);
                if (k == 0)
                    FitText(body, text, 13, CrtStyle.SpecText);
                else
                    DrawDescAndMastery(body, KeyText.Fill(a.Desc), a.Id, 13, CrtStyle.SpecText);
                if (Ui.HitArea(part))
                {
                    detailSel = k;
                    detailSecond = false;
                }
            }
        }
        readonly float[] panelNeed = new float[3];

        /// How tall DrawDescAndMastery's text is at full size.
        static float DescAndMasteryHeight(string desc, AbilityId id, int size, float width)
        {
            string cap = Game.Capstone(id);
            float h = Ui.TextHeight(desc, size, width);
            return string.IsNullOrEmpty(cap) ? h : h + 3f + Ui.TextHeight(MasteryLead + cap, Mathf.Max(9, size - 1), width - 14f);
        }
    }
}
