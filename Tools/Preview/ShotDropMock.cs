using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// MOCKUP (preview only, not in the game): the loadout's right column as dropdowns instead of rows of keys, through DrawLoadout's
    /// `LoadoutMock` hook. DROPMOCK=<look>[,<open field>[,<hovered row>]] (mode lobby): look A stacked fields, B two-column fields over a
    /// whole-build panel, C labelled lines with detailed lists, D role keys and a class grid,
    /// E is B with C's lists and D's class grid. Fields: 0 role, 1 class, 2 weapon, 3 ability, 4 ultimate.
    public partial class ArenaApp
    {
        sealed class MockItem
        {
            public string Name, Desc, Stat, StatCap;
            public Texture2D Icon;
            public Color Tint = CrtStyle.Ink;
            public bool Locked;
            public int Tier = -1;
        }

        static readonly string[] MockHeads = { "Role", "Class", "Weapon", "Ability", "Ultimate" };
        static readonly string[] mockArgs = (Environment.GetEnvironmentVariable("DROPMOCK") ?? "").Split(',');
        static string MockLook => mockArgs[0];
        static int MockOpen => mockArgs.Length > 1 ? int.Parse(mockArgs[1]) : -1;
        static int MockHot => mockArgs.Length > 2 ? int.Parse(mockArgs[2]) : -1;

        partial void LoadoutMockLine(ref float right, Rect r)
        {
            if (MockLook != "" && MockLook != "A")
                right = r.x + 16f + 300f;  // (the separator stays under the preview: the right column has its own split)
        }

        partial void LoadoutMock(LobbyEntry me, Rect r, bool calm, ref bool drawn)
        {
            if (MockLook == "")
                return;
            drawn = true;
            float x = r.x + 334f, w = 454f, y = r.y + LoadoutTop;
            var lists = new List<MockItem>[5];
            var picks = new int[5];
            for (int i = 0; i < 5; i++)
                lists[i] = MockItems(me, i, out picks[i]);
            var fields = new Rect[5];
            var wdef = Defs.Weapon(me.Role, me.Kit, me.Weapon);
            var ability = Upgrades.Ability(Upgrades.FirstAbility(me.Role, me.Kit, me.Ability));
            var ult = Upgrades.Ability(me.UltId);
            float bottom = r.yMax - 12f;
            detailSel = MockOpen == 0 ? DetailRole : MockOpen == 1 ? DetailClass : MockOpen >= 2 ? MockOpen - 2 : 0;

            if (MockLook == "A")
            {
                for (int i = 0; i < 5; i++)
                {
                    LobbyKit.Heading(x, y + i * CarRowStep, w, MockHeads[i], null, calm, 15);
                    fields[i] = new Rect(x, y + i * CarRowStep + CarKeyY, w, CarKeyH);
                    MockField(fields[i], null, lists[i][picks[i]], i == MockOpen, calm);
                }
                float dy = r.y + BottomTop + 3f;
                DrawDetailBox(new Rect(x, dy, w, bottom - dy), me, wdef, ability, ult);
            }
            else if (MockLook == "B" || MockLook == "E")
            {
                float top = r.y + PreviewTop, half = (w - 8f) / 2f;
                const float h = 48f, step = 56f;
                fields[0] = new Rect(x, top, half, h);
                fields[1] = new Rect(x + half + 8f, top, half, h);
                fields[2] = new Rect(x, top + step, w, h);
                fields[3] = new Rect(x, top + 2f * step, half, h);
                fields[4] = new Rect(x + half + 8f, top + 2f * step, half, h);
                for (int i = 0; i < 5; i++)
                    MockField(fields[i], MockHeads[i], lists[i][picks[i]], i == MockOpen, calm);
                // The whole build at once: weapon, ability and ultimate, each with its numbers and text.
                float py = top + 3f * step + 6f;
                var box = new Rect(x, py, w, bottom - py);
                Ui.Fill(box, CrtStyle.Ink.WithAlpha(0.04f));
                CrtKit.Frame(box, 1f, CrtStyle.Ink.WithAlpha(0.35f));
                float sh = box.height / 3f;
                for (int k = 0; k < 3; k++)
                {
                    var s = new Rect(box.x + 14f, box.y + k * sh + 10f, box.width - 28f, sh - 18f);
                    if (k > 0)
                        Ui.Fill(new Rect(s.x, s.y - 10f, s.width, 1f), CrtStyle.Ink.WithAlpha(0.3f));
                    var a = k == 1 ? ability : ult;
                    var tiles = new List<string[]>();
                    if (k == 0)
                    {
                        tiles.Add(new[] { Mathf.RoundToInt(wdef.Damage).ToString(), wdef.Melee ? "PER SWING" : "PER HIT" });
                        tiles.Add(new[] { (1f / wdef.FireInterval).ToString("0.0"), wdef.Melee ? "SWINGS / S" : "SHOTS / S" });
                    }
                    else
                        tiles.Add(new[] { a.Cooldown.ToString("0.#") + " s", k == 2 ? "TO CHARGE" : "COOLDOWN" });
                    float tw = tiles.Count * 92f + (tiles.Count - 1) * 6f;
                    SpecTiles(new Rect(s.xMax - tw, s.y, tw, 38f), tiles, calm);
                    SpecHeader(new Rect(s.x, s.y, s.width - tw - 12f, 40f), MockHeads[k + 2].ToUpperInvariant(), k == 0 ? wdef.Name : a.Name, calm);
                    var body = new Rect(s.x, s.y + 46f, s.width, s.height - 46f);
                    if (k == 0)
                        FitText(body, KeyText.Fill(wdef.Desc).Replace("\n\n", "\n"), 13, CrtStyle.SpecText);
                    else
                        DrawDescAndMastery(body, KeyText.Fill(a.Desc), a.Id, 13, CrtStyle.SpecText);
                }
            }
            else if (MockLook == "C")
            {
                float top = r.y + PreviewTop;
                const float h = 40f, step = 48f, lw = 96f;
                for (int i = 0; i < 5; i++)
                {
                    var row = new Rect(x, top + i * step, w, h);
                    LobbyKit.Spaced(new Rect(row.x, row.y, lw, h), MockHeads[i].ToUpperInvariant(), CrtKit.Sz(15), CrtStyle.Head, TextAnchor.MiddleLeft, 1.6f);
                    fields[i] = new Rect(x + lw, row.y, w - lw, h);
                    MockField(fields[i], null, lists[i][picks[i]], i == MockOpen, calm, true);
                }
                float dy = top + 5f * step + 6f;
                DrawDetailBox(new Rect(x, dy, w, bottom - dy), me, wdef, ability, ult);
            }
            else
            {
                float q = (w - 18f) / 4f, half = (w - 8f) / 2f;
                LobbyKit.Heading(x, y, w, "Role", null, calm, 15);
                for (int i = 0; i < 4; i++)
                    DkKey(new Rect(x + i * (q + 6f), y + CarKeyY, q, CarKeyH), Defs.Roles[i].Name.ToUpperInvariant(), (int)me.Role == i, calm, PixelArt.Get(RoleIcons[i]),
                        colorIcon: true, size: 17, minSize: 11, accent: Defs.Roles[i].Color.ToColor());
                for (int i = 1; i < 5; i++)
                {
                    float hy = y + Mathf.Min(i, 3) * CarRowStep, hx = i == 4 ? x + half + 8f : x, hw = i < 3 ? w : half;
                    LobbyKit.Heading(hx, hy, hw, MockHeads[i], null, calm, 15);
                    fields[i] = new Rect(hx, hy + CarKeyY, hw, CarKeyH);
                    MockField(fields[i], null, lists[i][picks[i]], i == MockOpen, calm);
                }
                float dy = y + 4f * CarRowStep + 10f;
                DrawDetailBox(new Rect(x, dy, w, bottom - dy), me, wdef, ability, ult);
            }

            if (MockOpen < 0)
                return;
            var under = fields[MockOpen];
            if (MockLook == "E")  // (a half-width field's list is as wide as the column: room for the text)
                under = new Rect(x, under.y, w, under.height);
            if ((MockLook == "D" || MockLook == "E") && MockOpen == 1)
                MockGrid(under, lists[1], picks[1], calm);
            else
                MockList(under, lists[MockOpen], picks[MockOpen], MockLook == "C" || MockLook == "E", calm);
        }

        /// What a field's list holds, in the keys' order, and which one is picked.
        List<MockItem> MockItems(LobbyEntry me, int field, out int pick)
        {
            var l = new List<MockItem>();
            pick = 0;
            if (field == 0)
            {
                for (int i = 0; i < Defs.Roles.Length; i++)
                    l.Add(new MockItem { Name = Defs.Roles[i].Name, Desc = Defs.Roles[i].Desc, Icon = PixelArt.Get(RoleIcons[i]), Tint = Defs.Roles[i].Color.ToColor(),
                        Stat = Mathf.RoundToInt(Defs.Roles[i].Hp).ToString(), StatCap = "HEALTH" });
                pick = (int)me.Role;
            }
            else if (field == 1)
            {
                for (int i = 0; i < Defs.KitCount; i++)
                    l.Add(new MockItem { Name = Defs.KitName((Kit)i), Desc = KitBlurb((Kit)i), Icon = PixelArt.Get(Classes.Get((Kit)i).Icon), Locked = !KitOpen((Kit)i) || Defs.KitLocked(me.Role, (Kit)i),
                        Stat = Mathf.RoundToInt(Defs.Get(me.Role).Hp * Defs.KitHpMult((Kit)i)).ToString(), StatCap = "HEALTH" });
                pick = (int)me.Kit;
            }
            else if (field == 2)
            {
                for (int i = 0; i < Defs.WeaponCount(me.Role, me.Kit); i++)
                {
                    if (Defs.WeaponGap(me.Role, me.Kit, i))
                        continue;
                    var wd = Defs.Weapon(me.Role, me.Kit, i);
                    if (WeaponKeyOn(me, i))
                        pick = l.Count;
                    l.Add(new MockItem { Name = wd.Name, Desc = KeyText.Fill(wd.Desc), Stat = Mathf.RoundToInt(Defs.WeaponDps(wd.Id)).ToString(), StatCap = "DAMAGE / S", Tier = Profile.Current.VariantTier(wd.Name) });
                }
            }
            else
                for (int i = 0; i < 4; i++)
                {
                    if (field == 3 && (i >= Upgrades.AbilityLimit(me.Role, me.Kit) || Upgrades.AbilityGap(me.Role, me.Kit, i)))
                        continue;
                    var id = field == 3 ? Upgrades.FirstAbility(me.Role, me.Kit, i) : i == 0 ? Upgrades.Ultimate(me.Role, me.UltKit) : Upgrades.AltUltimate(me.Role, me.Kit, i);
                    if (id == AbilityId.None)
                        continue;
                    if (i == (field == 3 ? me.Ability : me.Ult))
                        pick = l.Count;
                    var a = Upgrades.Ability(id);
                    l.Add(new MockItem { Name = a.Name, Desc = KeyText.Fill(a.Desc), Stat = a.Cooldown.ToString("0.#") + " s", StatCap = field == 3 ? "COOLDOWN" : "TO CHARGE" });
                }
            foreach (var it in l)  // (one line in a list: without the "Primary Fire:" lead)
            {
                it.Desc = it.Desc.Split('\n')[0];
                if (it.Desc.StartsWith("Primary Fire: "))
                    it.Desc = it.Desc.Substring(14);
            }
            return l;
        }

        /// A closed field: the icon, the value (its label over it when `cap` is set), a weapon's variants key, a divider and the caret.
        void MockField(Rect r, string cap, MockItem it, bool open, bool calm, bool stat = false)
        {
            var c = it.Tint;
            Ui.Fill(r, CrtStyle.Bg.WithAlpha(0.55f));
            Ui.Fill(r, c.WithAlpha(open ? 0.2f : 0.09f));
            CrtKit.Frame(r, open ? 2f : 1f, open ? Color.Lerp(c, Color.white, 0.45f) : c.WithAlpha(0.6f));
            if (open && !calm)
                Ui.NeonRim(r, c, 0.5f);
            float tx = r.x + 14f, end = r.xMax - 36f;
            if (it.Icon != null)
            {
                float s = cap != null ? 24f : 20f;
                Ui.Icon(new Rect(tx, Mathf.Round(r.center.y - s / 2f), s, s), it.Icon);
                tx += s + 10f;
            }
            if (it.Tier >= 0)
            {
                AscensionKey(new Rect(end - 38f, r.y, 38f, r.height), it.Name, true, calm);
                end -= 38f;
            }
            else
                Ui.Fill(new Rect(end, r.y + 7f, 1f, r.height - 14f), c.WithAlpha(0.35f));
            if (stat)
            {
                Ui.Label(new Rect(end - 92f, r.y + 4f, 82f, 18f), it.Stat, 14, CrtStyle.Gold, TextAnchor.MiddleRight, true);
                Ui.Label(new Rect(end - 92f, r.y + 21f, 82f, 13f), it.StatCap, 9, CrtStyle.Dim, TextAnchor.MiddleRight, true);
                end -= 96f;
            }
            if (cap != null)
            {
                Ui.Label(new Rect(tx, r.y + 6f, end - tx - 6f, 14f), cap.ToUpperInvariant(), 11, Color.Lerp(c, CrtStyle.Dim, 0.35f), TextAnchor.MiddleLeft, true);
                LobbyKit.Fit(new Rect(tx, r.y + 19f, end - tx - 6f, 24f), it.Name, 17, 11, Color.white, TextAnchor.MiddleLeft, calm, false);
            }
            else
                LobbyKit.Fit(new Rect(tx, r.y, end - tx - 6f, r.height), it.Name.ToUpperInvariant(), 15, 10, Color.white, TextAnchor.MiddleLeft, calm, false);
            DkCaret(r.xMax - 18f, r.y + r.height / 2f, open, open ? Color.white : Color.Lerp(c, Color.white, 0.3f));
        }

        static void MockBox(Rect r)
        {
            Ui.Fill(new Rect(r.x + 5f, r.y + 7f, r.width, r.height), new Color(0f, 0f, 0f, 0.5f));
            Ui.Fill(r, CrtStyle.Bg);
            Ui.Fill(r, CrtStyle.Ink.WithAlpha(0.05f));
            CrtKit.Frame(r, 1f, CrtStyle.Ink.WithAlpha(0.8f));
        }

        /// The open list under its field: a row each, or (`rich`) two lines each with a description and the number that matters.
        void MockList(Rect f, List<MockItem> items, int pick, bool rich, bool calm)
        {
            float rowH = rich ? 46f : 32f;
            var r = new Rect(f.x, f.yMax + 4f, f.width, items.Count * rowH + 8f);
            MockBox(r);
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                var row = new Rect(r.x + 4f, r.y + 4f + i * rowH, r.width - 8f, rowH);
                bool on = i == pick, hot = i == MockHot;
                if (i > 0 && rich)
                    Ui.Fill(new Rect(row.x + 8f, row.y, row.width - 16f, 1f), CrtStyle.Ink.WithAlpha(0.14f));
                if (on || hot)
                    Ui.Fill(row, it.Tint.WithAlpha(on ? 0.24f : 0.13f));
                if (hot && !on)
                    CrtKit.Frame(row, 1f, it.Tint.WithAlpha(0.55f));
                if (on)
                    Ui.Fill(new Rect(row.x, row.y + 5f, 3f, row.height - 10f), Color.white);
                float tx = row.x + 12f, end = row.xMax - 32f;
                if (it.Icon != null)
                {
                    Ui.Icon(new Rect(tx, Mathf.Round(row.center.y - 10f), 20f, 20f), it.Icon, it.Locked ? 0.35f : 1f);
                    tx += 30f;
                }
                if (it.Locked || on)
                    Ui.Icon(new Rect(row.xMax - 24f, row.center.y - 7f, 14f, 14f), PixelArt.Get(it.Locked ? "ui_lock" : "ui_check"), it.Locked ? CrtStyle.Dim : Color.white);
                Color tc = it.Locked ? CrtStyle.Dim : on || hot ? Color.white : Color.Lerp(it.Tint, Color.white, 0.25f);
                if (rich)
                {
                    Ui.Label(new Rect(end - 78f, row.y + 6f, 74f, 18f), it.Stat, 15, CrtStyle.Gold, TextAnchor.MiddleRight, true);
                    Ui.Label(new Rect(end - 78f, row.y + 25f, 74f, 13f), it.StatCap, 9, CrtStyle.Dim, TextAnchor.MiddleRight, true);
                    end -= 84f;
                    Ui.Label(new Rect(tx, row.y + 5f, end - tx, 18f), it.Name, 14, tc, TextAnchor.MiddleLeft, true);
                    DrawOneLine(new Rect(tx, row.y + 23f, end - tx, 16f), it.Desc, 11, 11, CrtStyle.SpecText.WithAlpha(0.8f), false);
                }
                else
                    Ui.Label(new Rect(tx, row.y, end - tx, row.height), it.Name, 14, tc, TextAnchor.MiddleLeft, true);
            }
        }

        /// The class list as a grid of cards, four across, with the hovered (else the picked) class's line under it.
        void MockGrid(Rect f, List<MockItem> items, int pick, bool calm)
        {
            const float ch = 62f, gap = 6f, pad = 10f;
            int rows = (items.Count + 3) / 4;
            var r = new Rect(f.x, f.yMax + 4f, f.width, pad * 2f + rows * ch + (rows - 1) * gap + 28f);
            MockBox(r);
            float cw = (r.width - pad * 2f - gap * 3f) / 4f;
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                var b = new Rect(r.x + pad + i % 4 * (cw + gap), r.y + pad + i / 4 * (ch + gap), cw, ch);
                bool on = i == pick, hot = i == MockHot;
                CrtKit.SoftBox(b, CrtStyle.Ink, on, hot, it.Locked);
                Ui.Icon(new Rect(Mathf.Round(b.center.x - 14f), b.y + 8f, 28f, 28f), it.Icon, it.Locked ? 0.35f : 1f);
                LobbyKit.Fit(new Rect(b.x + 3f, b.y + 39f, b.width - 6f, 18f), it.Name.ToUpperInvariant(), 12, 9, it.Locked ? CrtStyle.Dim : on || hot ? Color.white : CrtStyle.Ink, TextAnchor.MiddleCenter, calm, false);
                if (it.Locked)
                    Ui.Icon(new Rect(b.xMax - 18f, b.y + 5f, 12f, 12f), PixelArt.Get("ui_lock"), CrtStyle.Dim);
            }
            var tip = items[MockHot >= 0 ? MockHot : pick];
            DrawOneLine(new Rect(r.x + pad + 2f, r.yMax - 30f, r.width - 2f * pad - 4f, 22f), tip.Name + ":  " + tip.Desc, 12, 11, CrtStyle.SpecText, false);
        }
    }
}
