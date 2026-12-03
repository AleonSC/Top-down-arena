using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The main menu's Wiki, on the case's bay screen (Docs/Wiki.md): the WIKI key rolls the shutter up onto WIKI_ with a search box and
    /// every entry of Core/Wiki.cs (classes, roles, weapons, abilities, Ultimates, upgrade cards, perks, enemies, bosses). Typing narrows
    /// the list (names first, then text); a row (or Enter, for the first) opens its page: kind, text and every reference, each one a link.
    /// ‹ BACK steps back through the pages opened; Esc does too, then rolls the shutter down. WIKI again rolls it down.
    public partial class ArenaApp
    {
        string wikiQuery = "", wikiShownQuery;
        List<WikiEntry> wikiResults;
        WikiEntry wikiPage;                // the open page, null: the list
        readonly List<WikiEntry> wikiBack = new List<WikiEntry>();  // the pages before it (‹ BACK)
        float wikiScroll, wikiOpenedAt;
        const float WikiRowH = 26f;

        /// The wiki's shelves (the category rail, or the ‹ › strip on the bay): All, then the kinds folded into groups, then Recent.
        /// Kinds null: All (no filter); Recent: the pages opened this session, newest first.
        sealed class WikiShelf
        {
            public string Name, Group;
            public WikiKind[] Kinds;
            public WikiShelf(string group, string name, params WikiKind[] kinds) { Group = group; Name = name; Kinds = kinds.Length > 0 ? kinds : null; }
        }

        static readonly WikiShelf[] WikiShelves =
        {
            new WikiShelf(null, "All"),
            new WikiShelf("Builds", "Classes & roles", WikiKind.Class, WikiKind.Role),
            new WikiShelf("Builds", "Weapons", WikiKind.Weapon),
            new WikiShelf("Builds", "Abilities", WikiKind.Ability, WikiKind.Ultimate),
            new WikiShelf("Builds", "Upgrade cards", WikiKind.Card),
            new WikiShelf("Builds", "Perks", WikiKind.Perk),
            new WikiShelf("Foes", "Bosses", WikiKind.Boss),
            new WikiShelf("Foes", "Phases & attacks", WikiKind.Phase, WikiKind.Attack),
            new WikiShelf("Foes", "Enemies", WikiKind.Enemy),
            new WikiShelf("Foes", "Minions", WikiKind.Minion),
            new WikiShelf("Rules", "Mechanics", WikiKind.Mechanic),
            new WikiShelf("Rules", "Status effects", WikiKind.Status),
            new WikiShelf("Runs & items", "Modes & paths", WikiKind.Mode, WikiKind.Path, WikiKind.Difficulty, WikiKind.Modifier, WikiKind.Challenge, WikiKind.Layout),
            new WikiShelf("Runs & items", "Gear & relics", WikiKind.Gadget, WikiKind.Relic, WikiKind.Buildable),
            new WikiShelf("Runs & items", "Props & chests", WikiKind.Prop),
            new WikiShelf(null, "Pinned"),
            new WikiShelf(null, "Recent"),
        };
        static int WikiRecentShelf => WikiShelves.Length - 1;
        static int WikiPinShelf => WikiShelves.Length - 2;

        int wikiShelf, wikiSel;                  // the shelf shown, the row selected (the preview's entry; Enter opens it)
        List<WikiEntry> wikiShown;               // wikiResults on the shelf
        int wikiShownShelf = -1, wikiRecentVer, wikiShownRecentVer = -1;
        readonly int[] wikiShelfCounts = new int[WikiShelves.Length];
        readonly List<WikiEntry> wikiRecent = new List<WikiEntry>();  // pages opened, newest first (the Recent shelf)
        float wikiListH;                         // the list's height last frame (to keep the selection in view)
        Vector2 wikiLastMouse;
        WikiEntry wikiPreviewFor;                // the preview's cached text (cut to its box)
        string wikiPreviewText;
        float wikiPreviewW, wikiPreviewH;

        static bool WikiOnShelf(WikiShelf s, WikiEntry e) => s.Kinds == null || System.Array.IndexOf(s.Kinds, e.Kind) >= 0;

        /// The rows for the query on the shelf (and each shelf's count, for the rail).
        void WikiRefreshShown()
        {
            if (wikiShown != null && wikiShownShelf == wikiShelf && wikiShownRecentVer == wikiRecentVer && wikiShownQuery == wikiQuery)
                return;
            bool newQuery = wikiShownQuery != null && wikiShownQuery != wikiQuery;
            if (wikiResults == null || wikiShownQuery != wikiQuery)
            {
                wikiResults = Wiki.Search(wikiQuery, int.MaxValue);
                wikiShownQuery = wikiQuery;
            }
            var hits = new HashSet<WikiEntry>(wikiResults);
            for (int s = 0; s < WikiShelves.Length; s++)
                wikiShelfCounts[s] = 0;
            foreach (var it in wikiResults)
                for (int s = 0; s < WikiPinShelf; s++)
                    if (WikiOnShelf(WikiShelves[s], it))
                        wikiShelfCounts[s]++;
            foreach (var it in wikiRecent)
                if (hits.Contains(it))
                    wikiShelfCounts[WikiRecentShelf]++;
            var pins = WikiPinnedEntries();
            foreach (var it in pins)
                if (hits.Contains(it))
                    wikiShelfCounts[WikiPinShelf]++;
            if (wikiShelf == WikiRecentShelf)
                wikiShown = wikiRecent.FindAll(hits.Contains);
            else if (wikiShelf == WikiPinShelf)
                wikiShown = pins.FindAll(hits.Contains);
            else
                wikiShown = wikiResults.FindAll(it => WikiOnShelf(WikiShelves[wikiShelf], it));
            if (wikiShownShelf >= 0 && (newQuery || wikiShownShelf != wikiShelf))
            {
                wikiSel = 0;
                wikiScroll = 0f;
            }
            wikiSel = Mathf.Clamp(wikiSel, 0, Mathf.Max(0, wikiShown.Count - 1));
            wikiShownShelf = wikiShelf;
            wikiShownRecentVer = wikiRecentVer;
        }

        void WikiSetShelf(int s)
        {
            s = (s % WikiShelves.Length + WikiShelves.Length) % WikiShelves.Length;
            if (s == wikiShelf)
                return;
            wikiShelf = s;
            wikiPage = null;
            wikiBack.Clear();
            MenuSound(Sfx.BayTick, 0.4f);
        }

        /// Move the selection and keep it in view.
        void WikiMoveSel(int to)
        {
            if (wikiShown == null || wikiShown.Count == 0)
                return;
            wikiSel = Mathf.Clamp(to, 0, wikiShown.Count - 1);
            float top = wikiSel * WikiRowH;
            if (top < wikiScroll)
                wikiScroll = top;
            else if (top + WikiRowH > wikiScroll + wikiListH)
                wikiScroll = top + WikiRowH - wikiListH;
        }

        /// WIKI on the case: roll the shutter up onto the wiki, or back down.
        void ToggleMenuWiki()
        {
            SetBay(menuWikiOpen ? BayPage.None : BayPage.Wiki);
            if (menuWikiOpen)
            {
                wikiOpenedAt = Time.unscaledTime;
            }
            GUIUtility.keyboardControl = 0;
        }

        /// Esc on the wiki: back a page, back to the list, or the shutter down. True if it took the key.
        bool MenuWikiEsc()
        {
            if (!menuWikiOpen)
                return false;
            if (wikiPage != null)
                WikiGoBack();
            else
                ToggleMenuWiki();
            return true;
        }

        void WikiOpen(WikiEntry e)
        {
            if (e == null || e == wikiPage)
                return;
            if (wikiPage != null)
                wikiBack.Add(wikiPage);
            wikiPage = e;
            wikiScroll = 0f;
            wikiRecent.Remove(e);
            wikiRecent.Insert(0, e);
            if (wikiRecent.Count > 20)
                wikiRecent.RemoveAt(wikiRecent.Count - 1);
            wikiRecentVer++;
            MenuSound(Sfx.BayTick, 0.5f);
        }

        void WikiGoBack()
        {
            wikiPage = wikiBack.Count > 0 ? wikiBack[wikiBack.Count - 1] : null;
            if (wikiBack.Count > 0)
                wikiBack.RemoveAt(wikiBack.Count - 1);
            wikiScroll = 0f;
            MenuSound(Sfx.BayTick, 0.5f);
        }

        /// The bay's screen while the Wiki is up (scr: the screen, MenuCard). live: it takes clicks and keys.
        void DrawBayWiki(Rect scr, bool live)
        {
            bool calm = fxReduced;
            float now = Time.unscaledTime;
            CrtUi.Begin(scr);
            var e = Event.current;
            WikiRefreshShown();
            // The list's keys (before the search box takes them): Enter opens the selection, ↑↓ move it, Tab / Shift+Tab the shelf.
            bool keys = live && (!wikiInDock || GUIUtility.keyboardControl != 0);  // the dock: only while its search box has the keyboard
            if (keys && e.type == EventType.KeyDown && wikiPage != null && e.keyCode == KeyCode.Tab)
            {
                e.Use();
                WikiNextTab(e.shift ? -1 : 1);  // a page's sections (WikiDossier.cs)
            }
            else if (keys && e.type == EventType.KeyDown && wikiPage != null && e.character == '\t')
                e.Use();
            if (keys && e.type == EventType.KeyDown && wikiPage == null)
            {
                if ((e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) && wikiShown.Count > 0)
                {
                    e.Use();
                    WikiOpen(wikiShown[wikiSel]);
                }
                else if (e.keyCode == KeyCode.UpArrow || e.keyCode == KeyCode.DownArrow)
                {
                    e.Use();
                    WikiMoveSel(wikiSel + (e.keyCode == KeyCode.UpArrow ? -1 : 1));
                }
                else if (e.keyCode == KeyCode.Tab)
                {
                    e.Use();
                    WikiSetShelf(wikiShelf + (e.shift ? -1 : 1));
                }
                else if (e.character == '\t')
                    e.Use();
                WikiRefreshShown();
            }

            // The header: WIKI typing itself in, and how many entries there are.
            const string title = "WIKI";
            int n = calm ? title.Length : Mathf.Min(title.Length, Mathf.FloorToInt((now - wikiOpenedAt) / 0.03f));
            bool cursor = n < title.Length || !calm && Mathf.FloorToInt(now * 2f) % 2 == 0;
            CrtUi.Text(new Rect(scr.x + 18f, scr.y + 12f, 200f, 32f), title.Substring(0, n) + (cursor ? "_" : " "), 22, CrtStyle.Ink, TextAnchor.MiddleLeft, true, calm);
            // PICK: the eyedropper from here (WikiPick.cs): the wiki steps aside, the next click on anything opens its page.
            if (DkKey(new Rect(scr.xMax - 104f, scr.y + 14f, 86f, 26f), "PICK", false, calm, PixelArt.Get("ui_cursor"), size: 11, rawSize: true) && live)
            {
                StartWikiPick();
                CrtUi.End(scr, now, calm);
                return;
            }
            if (wikiInDock)
            {
                // EXPAND: the full screen (WikiDock.cs).
                if (DkKey(new Rect(scr.xMax - 200f, scr.y + 14f, 88f, 26f), "EXPAND", false, calm, size: 11, rawSize: true) && live)
                {
                    WikiExpand();
                    CrtUi.End(scr, now, calm);
                    return;
                }
            }
            else
                CrtUi.Text(new Rect(scr.xMax - 290f, scr.y + 12f, 176f, 32f), Wiki.All.Count + " ENTRIES", 10, CrtStyle.Dim, TextAnchor.MiddleRight, false, true);
            Ui.Fill(new Rect(scr.x + 12f, scr.y + 50f, scr.width - 24f, 1f), CrtStyle.Ink.WithAlpha(0.25f));

            // The search box: typing goes back to the list.
            var field = new Rect(scr.x + 12f, scr.y + 60f, scr.width - 24f, 32f);
            Ui.Fill(field, CrtStyle.Ink.WithAlpha(0.06f));
            EdgeRing(field, 1f, CrtStyle.Ink.WithAlpha(0.45f));
            var inner = new Rect(field.x + 10f, field.y + 4f, field.width - 20f, 24f);
            if (live)
            {
                var oldTint = GUI.contentColor;
                GUI.contentColor = CrtStyle.Ink;
                GUI.SetNextControlName("wikiSearch");
                string q = Ui.BareField(inner, wikiQuery, 40, 15);
                GUI.contentColor = oldTint;
                if (wikiPage == null && !wikiInDock && GUIUtility.keyboardControl == 0 && e.type == EventType.Repaint)
                    GUI.FocusControl("wikiSearch");  // type straight away on the list
                if (q != wikiQuery)
                {
                    wikiQuery = q;
                    wikiPage = null;
                    wikiBack.Clear();
                    wikiScroll = 0f;
                }
            }
            else
                CrtUi.Text(inner, wikiQuery, 15, CrtStyle.Ink, TextAnchor.MiddleLeft, false, calm);
            if (wikiQuery.Length == 0)
                CrtUi.Text(inner, wikiInDock && GUIUtility.keyboardControl == 0 ? "CLICK TO SEARCH" : "TYPE ANYTHING: A WEAPON, AN ENEMY, A CARD...", 11, CrtStyle.Dim, TextAnchor.MiddleLeft, false, true);
            WikiRefreshShown();

            var body = new Rect(scr.x + 12f, field.yMax + 8f, scr.width - 24f, scr.yMax - 30f - field.yMax - 8f);
            bool wide = scr.width >= 760f;  // the screen in a run: rail, list and preview; the bay: a shelf strip over the list
            if (wikiPage != null && wide)
                DrawWikiDossier(body, live, calm);  // WikiDossier.cs
            else if (wikiPage != null)
                DrawWikiPage(body, live, calm);
            else if (wide)
            {
                const float railW = 178f;
                float listW = Mathf.Round((body.width - railW) * 0.4f);
                DrawWikiRail(new Rect(body.x, body.y, railW, body.height), live, calm);
                DrawWikiList(new Rect(body.x + railW + 10f, body.y, listW, body.height), live, calm);
                DrawWikiPreview(new Rect(body.x + railW + listW + 22f, body.y, body.width - railW - listW - 22f, body.height), live, calm);
            }
            else
            {
                DrawWikiShelfStrip(new Rect(body.x, body.y, body.width, 24f), live, calm);
                var under = new Rect(body.x, body.y + 30f, body.width, body.height - 30f);
                if (wikiInDock && wikiShelf == 0 && wikiQuery.Length == 0)
                    DrawWikiDockHome(under, live, calm);  // the dock with nothing typed: this fight, pins, your build (WikiDock.cs)
                else
                    DrawWikiList(under, live, calm);
            }

            // The foot: what's on screen and the keys.
            int count = wikiShown.Count;
            string foot = wikiInDock && wikiPage == null && wikiShelf == 0 && wikiQuery.Length == 0 ? "HOLD I TO PICK" : wikiPage == null ? count + (count == 1 ? " RESULT" : " RESULTS") + (wide && count > 0 ? " · ARROWS MOVE · TAB CATEGORY · ENTER OPENS" : " · TAB CATEGORY")
                : Wiki.KindName(wikiPage.Kind).ToUpperInvariant();
            CrtUi.Text(new Rect(scr.x + 18f, scr.yMax - 26f, scr.width / 2f, 18f), foot, 10, CrtStyle.Dim, TextAnchor.MiddleLeft, false, true);
            CrtUi.Text(new Rect(scr.center.x, scr.yMax - 26f, scr.width / 2f - 18f, 18f), wikiPage != null ? "ESC  BACK" : wikiInDock ? Keybinds.KeyName(Keybinds.Get(KeyAction.Wiki)).ToUpperInvariant() + "  CLOSE" : "ESC  CLOSE", 10, CrtStyle.Dim, TextAnchor.MiddleRight, false, true);
            CrtUi.End(scr, now, calm);
        }

        /// The results on the shelf: a row each (name, and its kind on the right), scrolled by the wheel. Pointing at a row selects it
        /// (the preview follows), ↑↓ too; a click or Enter opens its page.
        void DrawWikiList(Rect body, bool live, bool calm)
        {
            wikiListH = body.height;
            float total = wikiShown.Count * WikiRowH;
            wikiScroll = Mathf.Clamp(wikiScroll + WheelOver(body, live) * 12f, 0f, Mathf.Max(0f, total - body.height));
            if (wikiShown.Count == 0)
            {
                string none = wikiShelf == WikiRecentShelf && wikiRecent.Count == 0 ? "PAGES YOU OPEN SHOW HERE"
                    : wikiShelf == WikiPinShelf && wikiQuery.Length == 0 ? "PIN AN ENTRY FROM ITS PAGE" : "NOTHING BY THAT NAME HERE";
                CrtUi.Text(new Rect(body.x + 6f, body.y + 10f, body.width - 12f, 20f), none, 12, CrtStyle.Dim, TextAnchor.MiddleLeft, false, true);
                return;
            }
            var mouse = Event.current.mousePosition;
            bool moved = Mathf.Abs(mouse.x - wikiLastMouse.x) + Mathf.Abs(mouse.y - wikiLastMouse.y) > 0.5f;
            if (Event.current.type == EventType.Repaint)
                wikiLastMouse = mouse;
            GUI.BeginGroup(body);
            int first = Mathf.FloorToInt(wikiScroll / WikiRowH), last = Mathf.Min(wikiShown.Count - 1, Mathf.CeilToInt((wikiScroll + body.height) / WikiRowH));
            for (int i = first; i <= last; i++)
            {
                var it = wikiShown[i];
                var r = new Rect(0f, i * WikiRowH - wikiScroll, body.width - 8f, WikiRowH - 2f);
                bool hover = live && body.Contains(mouse) && new Rect(body.x + r.x, body.y + r.y, r.width, r.height).Contains(mouse);
                if (hover && moved)
                    wikiSel = i;
                bool sel = i == wikiSel;
                Ui.Fill(r, CrtStyle.Ink.WithAlpha(sel ? 0.16f : hover ? 0.1f : i % 2 == 0 ? 0.04f : 0f));
                if (sel)
                    Ui.Fill(new Rect(r.x, r.y, 2f, r.height), CrtStyle.Gold);
                float kindW = Mathf.Min(110f, r.width * 0.36f);
                CrtUi.Text(new Rect(r.x + 8f, r.y, r.width - kindW - 12f, r.height), it.Name, 13, sel ? CrtStyle.BrightText : CrtStyle.Ink, TextAnchor.MiddleLeft, true, calm);
                CrtUi.Text(new Rect(r.xMax - kindW - 8f, r.y, kindW, r.height), Wiki.KindName(it.Kind).ToUpperInvariant(), 9, KindInk(it.Kind), TextAnchor.MiddleRight, false, true);
                if (live && Ui.HitArea(r))
                    WikiOpen(it);
            }
            GUI.EndGroup();
            DrawWikiScrollBar(body, total);
        }

        /// The category rail (the wide screen): All, the groups' shelves with how many entries match the search, Recent at the foot.
        void DrawWikiRail(Rect rail, bool live, bool calm)
        {
            const float rowH = 22f, headH = 18f;
            float y = rail.y;
            string group = null;
            for (int s = 0; s < WikiShelves.Length; s++)
            {
                var sh = WikiShelves[s];
                if (s == WikiPinShelf)
                    y = Mathf.Max(y + 8f, rail.yMax - 2f * rowH);  // Pinned and Recent sit at the foot
                else if (sh.Group != null && sh.Group != group)
                {
                    group = sh.Group;
                    CrtUi.Text(new Rect(rail.x + 6f, y + 3f, rail.width - 12f, headH - 3f), group.ToUpperInvariant(), 9, CrtStyle.Dim, TextAnchor.MiddleLeft, true, true);
                    y += headH;
                }
                var r = new Rect(rail.x, y, rail.width, rowH - 2f);
                bool on = s == wikiShelf, hover = live && r.Contains(Event.current.mousePosition);
                int n = wikiShelfCounts[s];
                Ui.Fill(r, CrtStyle.Ink.WithAlpha(on ? 0.16f : hover ? 0.1f : 0.035f));
                if (on)
                    Ui.Fill(new Rect(r.x, r.y, 2f, r.height), CrtStyle.Gold);
                var dot = sh.Kinds != null ? KindInk(sh.Kinds[0]) : CrtStyle.Ink;
                Ui.Fill(new Rect(r.x + 9f, r.center.y - 3f, 6f, 6f), n > 0 ? dot : dot.WithAlpha(0.3f));
                var ink = on ? CrtStyle.BrightText : n > 0 ? CrtStyle.Ink : CrtStyle.Dim;
                CrtUi.Text(new Rect(r.x + 22f, r.y, r.width - 60f, r.height), sh.Name, 12, ink, TextAnchor.MiddleLeft, true, calm);
                CrtUi.Text(new Rect(r.xMax - 44f, r.y, 36f, r.height), n.ToString(), 10, on ? CrtStyle.Gold : CrtStyle.Dim, TextAnchor.MiddleRight, false, true);
                if (live && Ui.HitArea(r))
                    WikiSetShelf(s);
                y += rowH;
            }
        }

        /// The shelf strip (the bay's narrow screen): ‹ SHELF · count ›, a click on either side steps through the shelves.
        void DrawWikiShelfStrip(Rect r, bool live, bool calm)
        {
            var sh = WikiShelves[wikiShelf];
            Ui.Fill(r, CrtStyle.Ink.WithAlpha(0.05f));
            var left = new Rect(r.x, r.y, 28f, r.height);
            var right = new Rect(r.xMax - 28f, r.y, 28f, r.height);
            var mouse = Event.current.mousePosition;
            CrtUi.Text(left, "‹", 14, live && left.Contains(mouse) ? CrtStyle.Gold : CrtStyle.Ink, TextAnchor.MiddleCenter, true, calm);
            CrtUi.Text(right, "›", 14, live && right.Contains(mouse) ? CrtStyle.Gold : CrtStyle.Ink, TextAnchor.MiddleCenter, true, calm);
            string label = wikiInDock && wikiShelf == 0 && wikiQuery.Length == 0 ? "HOME · ALL " + wikiShelfCounts[0]
                : (sh.Group != null ? sh.Group.ToUpperInvariant() + " · " : "") + sh.Name.ToUpperInvariant() + "  " + wikiShelfCounts[wikiShelf];
            var dot = sh.Kinds != null ? KindInk(sh.Kinds[0]) : CrtStyle.Ink;
            CrtUi.Text(new Rect(r.x + 28f, r.y, r.width - 56f, r.height), label, 11, dot, TextAnchor.MiddleCenter, true, calm);
            if (live && Ui.HitArea(left))
                WikiSetShelf(wikiShelf - 1);
            if (live && Ui.HitArea(right))
                WikiSetShelf(wikiShelf + 1);
        }

        /// The preview (the wide screen): the selected entry's name, kind, text (cut to fit) and its first references, which open
        /// their pages; ENTER / OPEN PAGE opens it in full.
        void DrawWikiPreview(Rect box, bool live, bool calm)
        {
            Ui.Fill(box, CrtStyle.Ink.WithAlpha(0.03f));
            EdgeRing(box, 1f, CrtStyle.Ink.WithAlpha(0.2f));
            if (wikiShown.Count == 0)
                return;
            var p = wikiShown[wikiSel];
            var ink = KindInk(p.Kind);
            float x = box.x + 16f, w = box.width - 32f, y = box.y + 12f;
            CrtUi.Text(new Rect(x, y, w, 14f), p.Sub.ToUpperInvariant(), 10, ink, TextAnchor.MiddleLeft, true, true);
            CrtUi.Text(new Rect(x, y + 14f, w, 34f), p.Name.ToUpperInvariant(), 24, CrtStyle.BrightText, TextAnchor.MiddleLeft, true, calm);
            Ui.Fill(new Rect(x, y + 52f, 40f, 2f), ink);
            y += 64f;

            var refs = Wiki.References(p);
            int showRefs = Mathf.Min(refs.Count, 6);
            float refsH = showRefs > 0 ? 20f + Mathf.Ceil(showRefs / 2f) * WikiRowH : 0f;
            float textMax = box.yMax - 44f - refsH - 12f - y;
            if (wikiPreviewFor != p || wikiPreviewW != w || wikiPreviewH != textMax)
            {
                wikiPreviewFor = p;
                wikiPreviewW = w;
                wikiPreviewH = textMax;
                wikiPreviewText = WikiFit(p.Text, 13, w, textMax);
            }
            float textH = Ui.TextHeight(wikiPreviewText, 13, w);
            CrtUi.Text(new Rect(x, y, w, textH + 4f), wikiPreviewText, 13, CrtStyle.SpecText, TextAnchor.UpperLeft, false, calm, true);
            y += Mathf.Min(textH, textMax) + 12f;

            if (showRefs > 0)
            {
                CrtUi.Text(new Rect(x, y, w, 16f), "LINKED · " + refs.Count, 9, CrtStyle.Dim, TextAnchor.MiddleLeft, true, true);
                y += 20f;
                float cw = (w - 6f) / 2f;
                for (int i = 0; i < showRefs; i++)
                {
                    var it = refs[i];
                    var r = new Rect(x + (i % 2) * (cw + 6f), y + (i / 2) * WikiRowH, cw, WikiRowH - 4f);
                    bool hover = live && r.Contains(Event.current.mousePosition);
                    var ki = KindInk(it.Kind);
                    Ui.Fill(r, ki.WithAlpha(hover ? 0.16f : 0.06f));
                    Ui.Fill(new Rect(r.x, r.y, 2f, r.height), ki);
                    CrtUi.Text(new Rect(r.x + 8f, r.y, r.width - 12f, r.height), it.Name, 12, hover ? CrtStyle.BrightText : CrtStyle.Ink, TextAnchor.MiddleLeft, true, calm);
                    if (live && Ui.HitArea(r))
                        WikiOpen(it);
                }
            }

            if (DkKey(new Rect(box.xMax - 136f, box.yMax - 36f, 120f, 26f), "OPEN PAGE ›", false, calm, size: 11, rawSize: true) && live)
                WikiOpen(p);
            if (refs.Count > showRefs)
                CrtUi.Text(new Rect(x, box.yMax - 36f, w - 140f, 26f), "+" + (refs.Count - showRefs) + " MORE ON ITS PAGE", 9, CrtStyle.Dim, TextAnchor.MiddleLeft, false, true);
        }

        /// The text cut at a word to fit maxH (with "…").
        static string WikiFit(string text, int size, float w, float maxH)
        {
            if (string.IsNullOrEmpty(text) || Ui.TextHeight(text, size, w) <= maxH)
                return text ?? "";
            int lo = 0, hi = text.Length;
            while (hi - lo > 1)
            {
                int mid = (lo + hi) / 2;
                if (Ui.TextHeight(text.Substring(0, mid) + "…", size, w) <= maxH)
                    lo = mid;
                else
                    hi = mid;
            }
            int cut = text.LastIndexOf(' ', Mathf.Max(0, lo - 1));
            return text.Substring(0, cut > 0 ? cut : lo).TrimEnd(',', ';', ':', '.', ' ') + "…";
        }

        /// A page: the name, what it is, its text, and its references as rows of links.
        void DrawWikiPage(Rect body, bool live, bool calm)
        {
            var p = wikiPage;
            var refs = Wiki.References(p);
            float textW = body.width - 24f;
            float textH = Ui.TextHeight(p.Text, 12, textW);
            float refsY = 56f + textH + 14f;
            float total = refsY + 22f + refs.Count * WikiRowH;
            wikiScroll = Mathf.Clamp(wikiScroll + WheelOver(body, live) * 12f, 0f, Mathf.Max(0f, total - body.height));
            var mouse = Event.current.mousePosition;
            GUI.BeginGroup(body);
            float y = -wikiScroll;
            if (DkKey(new Rect(body.width - 84f, y + 2f, 76f, 24f), "‹ BACK", false, calm, size: 11, rawSize: true) && live)
            {
                WikiGoBack();
                GUI.EndGroup();
                return;
            }
            bool pinned = WikiPinned(p);
            if (DkKey(new Rect(body.width - 156f, y + 2f, 66f, 24f), pinned ? "PINNED" : "PIN", pinned, calm, size: 10, rawSize: true) && live)
                WikiTogglePin(p);
            CrtUi.Text(new Rect(4f, y, body.width - 164f, 28f), p.Name, 19, CrtStyle.Ink, TextAnchor.MiddleLeft, true, calm);
            CrtUi.Text(new Rect(4f, y + 28f, body.width - 12f, 16f), p.Sub.ToUpperInvariant(), 10, KindInk(p.Kind), TextAnchor.MiddleLeft, false, true);
            Ui.Fill(new Rect(4f, y + 50f, body.width - 12f, 1f), CrtStyle.Ink.WithAlpha(0.2f));
            CrtUi.Text(new Rect(4f, y + 56f, textW, textH + 4f), p.Text, 12, CrtStyle.Ink.WithAlpha(0.9f), TextAnchor.UpperLeft, false, calm, true);
            CrtUi.Text(new Rect(4f, y + refsY, body.width - 12f, 16f), refs.Count == 0 ? "NO REFERENCES YET" : "REFERENCES · " + refs.Count, 10, CrtStyle.Dim, TextAnchor.MiddleLeft, true, true);
            for (int i = 0; i < refs.Count; i++)
            {
                var it = refs[i];
                var r = new Rect(0f, y + refsY + 22f + i * WikiRowH, body.width - 8f, WikiRowH - 2f);
                if (r.yMax < 0f || r.y > body.height)
                    continue;
                bool hover = live && body.Contains(mouse) && new Rect(body.x + r.x, body.y + r.y, r.width, r.height).Contains(mouse);
                Ui.Fill(r, CrtStyle.Ink.WithAlpha(hover ? 0.14f : 0.04f));
                if (hover)
                    Ui.Fill(new Rect(r.x, r.y, 2f, r.height), CrtStyle.Ink);
                CrtUi.Text(new Rect(r.x + 8f, r.y, r.width - 150f, r.height), it.Name, 12, CrtStyle.Ink, TextAnchor.MiddleLeft, true, calm);
                CrtUi.Text(new Rect(r.xMax - 148f, r.y, 140f, r.height), WikiRefWhy(p, it), 9, KindInk(it.Kind), TextAnchor.MiddleRight, false, true);
                if (live && Ui.HitArea(r))
                    WikiOpen(it);
            }
            GUI.EndGroup();
            DrawWikiScrollBar(body, total);
        }

        /// How a reference touches the page: named in the page's text, naming the page in its own, or linked by the game's data
        /// (a weapon's class, a card's weapons, a boss's faction...), which shows just its kind.
        static string WikiRefWhy(WikiEntry page, WikiEntry it)
        {
            string kind = Wiki.KindName(it.Kind).ToUpperInvariant();
            if (page.Links.Contains(it) || it.Links.Contains(page))
                return kind;
            if (page.Mentions.Contains(it))
                return "NAMED HERE · " + kind;
            return "MENTIONS IT · " + kind;
        }

        /// The kind's colour in the lists: classes and roles gold, cards and perks green, enemies and bosses red, things you carry or
        /// find amber, the run's settings and places cyan, minions steel; gear and mechanics stay dim ink.
        static Color KindInk(WikiKind k)
        {
            switch (k)
            {
                case WikiKind.Class:
                case WikiKind.Role: return CrtStyle.Gold;
                case WikiKind.Card:
                case WikiKind.Perk: return LampGreen;
                case WikiKind.Enemy:
                case WikiKind.Boss:
                case WikiKind.Phase:
                case WikiKind.Attack: return CrtStyle.Danger;
                case WikiKind.Gadget:
                case WikiKind.Relic:
                case WikiKind.Buildable: return LampAmber;
                case WikiKind.Modifier:
                case WikiKind.Path:
                case WikiKind.Mode:
                case WikiKind.Difficulty:
                case WikiKind.Challenge:
                case WikiKind.Layout: return CrtStyle.Head;
                case WikiKind.Minion: return CrtStyle.Steel;
                case WikiKind.Status: return new Color(0.85f, 0.55f, 1f);  // violet: what's on an enemy
                case WikiKind.Prop: return LampAmber;
                default: return CrtStyle.Dim;
            }
        }

        void DrawWikiScrollBar(Rect body, float total)
        {
            if (total <= body.height)
                return;
            float h = Mathf.Max(18f, body.height * body.height / total);
            float y = body.y + (body.height - h) * (wikiScroll / (total - body.height));
            Ui.Fill(new Rect(body.xMax - 3f, body.y, 2f, body.height), CrtStyle.Ink.WithAlpha(0.12f));
            Ui.Fill(new Rect(body.xMax - 3f, y, 2f, h), CrtStyle.Ink.WithAlpha(0.6f));
        }
    }
}
