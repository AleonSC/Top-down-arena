using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The wiki in a co-op run as a side dock (design C of the Nov 29 wiki mockups, Docs/Wiki.md step 7): the Wiki key opens a 340 px
    /// panel on the right instead of the full screen, and the run goes on: only the mouse over the dock is the dock's (the F1 dock's
    /// rules, DevDock.cs), and the search box takes the keyboard only once clicked. With nothing typed it opens on THIS FIGHT (the boss
    /// alive, the phase its health is in, that phase's attacks), PINNED and YOUR BUILD; typing, the ‹ › categories and pages work as on
    /// the bay. EXPAND opens the full screen. A solo run keeps the full screen (it pauses). Pins (PIN on a page) are saved on this
    /// computer (PlayerPrefs) and listed on the Pinned category too.
    public partial class ArenaApp
    {
        UiScreen screenWikiDock;
        bool wikiInDock;              // DrawBayWiki is drawing the dock (no focus grab, the home view, EXPAND)
        const float WikiDockW = 340f;
        List<string> wikiPins;        // "Kind:Name" of each pinned entry, in the order pinned

        bool WikiDockOpen => screenWikiDock != null && screenWikiDock.IsOpen;

        /// A co-op run (fighting or between waves): the Wiki key opens the dock.
        bool WikiDockWanted => session.Screen == AppScreen.Game && game.Players.Count > 1
            && (game.State == MatchState.Fighting || game.State == MatchState.Intermission);

        void InitWikiDock()
        {
            if (screenWikiDock != null)
                return;
            screenWikiDock = new UiScreen("wikiDock", DrawWikiDock)
            {
                Modal = false,
                ModalFn = () => session.Screen != AppScreen.Game,
                EscNeedsFreeFocus = true,
                OnEsc = () =>
                {
                    if (wikiPage == null)
                        return false;
                    WikiGoBack();
                    return true;
                },
                OnClose = () => GUIUtility.keyboardControl = 0,
            };
        }

        void OpenWikiDock()
        {
            InitWikiDock();
            if (WikiDockOpen)
                return;
            OpenScreen(screenWikiDock);
            wikiOpenedAt = Time.unscaledTime;
            GUIUtility.keyboardControl = 0;
        }

        /// EXPAND: the dock gives way to the full screen (same query, page and category; co-op: the run goes on).
        void WikiExpand()
        {
            CloseScreen(screenWikiDock);
            InitWikiScreen();
            OpenScreen(screenWiki);
            GUIUtility.keyboardControl = 0;
            MenuSound(Sfx.MenuKey);
        }

        void DrawWikiDock()
        {
            var box = new Rect(W - WikiDockW, 0f, WikiDockW, H);
            if (Event.current.type == EventType.Repaint)
                dockHit.Clear();
            dockHit.Add(box);  // the mouse over it is the dock's (no shot, nothing under it takes the click)
            bool old = Ui.MenuFont;
            Ui.MenuFont = true;
            Ui.Fill(new Rect(box.x - 18f, 0f, 18f, H), new Color(0f, 0f, 0.02f, 0.25f));  // a soft shadow onto the arena
            Ui.Fill(box, new Color(0.012f, 0.024f, 0.07f, 0.94f));
            Ui.Fill(new Rect(box.x, 0f, 2f, H), CrtStyle.Corner);
            wikiInDock = true;
            DrawBayWiki(new Rect(box.x + 12f, box.y + 10f, box.width - 20f, box.height - 20f), true);
            wikiInDock = false;
            Ui.MenuFont = old;
        }

        // ----- Pins -----

        static string WikiPinKey(WikiEntry e) => e.Kind + ":" + e.Name;

        void WikiLoadPins()
        {
            if (wikiPins != null)
                return;
            wikiPins = new List<string>();
            foreach (var s in PlayerPrefs.GetString("wikiPins", "").Split('\n'))
                if (s.Length > 0 && !wikiPins.Contains(s))
                    wikiPins.Add(s);
        }

        bool WikiPinned(WikiEntry e)
        {
            WikiLoadPins();
            return wikiPins.Contains(WikiPinKey(e));
        }

        void WikiTogglePin(WikiEntry e)
        {
            WikiLoadPins();
            string k = WikiPinKey(e);
            if (!wikiPins.Remove(k))
                wikiPins.Add(k);
            PlayerPrefs.SetString("wikiPins", string.Join("\n", wikiPins));
            PlayerPrefs.Save();
            wikiRecentVer++;  // (the Pinned category's list and count)
            MenuSound(Sfx.BayTick, 0.6f);
        }

        /// The pinned entries still in the wiki, in the order pinned.
        List<WikiEntry> WikiPinnedEntries()
        {
            WikiLoadPins();
            var list = new List<WikiEntry>();
            foreach (var k in wikiPins)
            {
                int at = k.IndexOf(':');
                if (at <= 0 || !System.Enum.TryParse(k.Substring(0, at), out WikiKind kind))
                    continue;
                var e = Wiki.Find(k.Substring(at + 1), kind);
                if (e != null)
                    list.Add(e);
            }
            return list;
        }

        // ----- The dock's home -----

        /// The boss being fought (the biggest one alive), or null; frac: its health left.
        Enemy WikiFightBoss(out float frac)
        {
            Enemy best = null;
            frac = 0f;
            if (session.Screen != AppScreen.Game)
                return null;
            foreach (var e in game.Enemies.Values)
                if (e.Hp > 0f && Defs.Get(e.Type).IsBoss && Wiki.Of(e.Type) != null && (best == null || e.MaxHp > best.MaxHp))
                    best = e;
            if (best != null)
                frac = best.MaxHp > 0f ? Mathf.Clamp01(best.Hp / best.MaxHp) : 0f;
            return best;
        }

        /// Your class, weapon, abilities and cards, as entries (each once).
        List<WikiEntry> WikiBuildEntries()
        {
            var list = new List<WikiEntry>();
            var me = session.Screen == AppScreen.Game ? game.Me : null;
            if (me == null)
                return list;
            System.Action<WikiEntry> Add = e =>
            {
                if (e != null && !list.Contains(e))
                    list.Add(e);
            };
            if (!me.Recruit)
                Add(Wiki.Of(me.Kit));
            if (me.Weapon != null)
                Add(Wiki.Find(me.Weapon.Name, WikiKind.Weapon));
            if (me.FirstAbility != AbilityId.None)
                Add(Wiki.Find(Upgrades.Ability(me.FirstAbility).Name));
            foreach (var a in me.CardAbilities)
                if (a != AbilityId.None)
                    Add(Wiki.Find(Upgrades.Ability(a).Name));
            foreach (int i in me.Taken)
                if (i >= 0 && i < Upgrades.All.Length)
                    Add(Wiki.Find(Upgrades.All[i].Name));
            return list;
        }

        /// The dock with nothing typed: THIS FIGHT, PINNED, YOUR BUILD, top to bottom, as far as they fit.
        void DrawWikiDockHome(Rect r, bool live, bool calm)
        {
            float y = r.y + 2f;
            var mouse = Event.current.mousePosition;
            var boss = WikiFightBoss(out float frac);
            if (boss != null)
            {
                var be = Wiki.Of(boss.Type);
                var phases = WikiPhasesOf(be);
                if (phases.Count == 0 && (boss.Type == EnemyType.ReaperOfDawn || boss.Type == EnemyType.DualReaper))
                    phases = WikiPhasesOf(Wiki.Of(EnemyType.ReaperOfDusk));  // (the Reapers' phases are Dusk's)
                int cur = -1;
                for (int i = 0; i < phases.Count && cur < 0; i++)
                {
                    var rg = WikiPhaseRange(phases[i]);
                    if (frac * 100f <= rg.x + 0.01f && frac * 100f >= rg.y)
                        cur = i;
                }
                CrtUi.Text(new Rect(r.x, y, r.width, 16f), "THIS FIGHT", 9, CrtStyle.Dim, TextAnchor.MiddleLeft, true, true);
                y += 18f;
                var ph = cur >= 0 ? phases[cur] : null;
                var attacks = ph != null ? WikiAttacksOf(ph) : new List<WikiEntry>();
                string text = ph != null ? WikiFit(ph.Text, 12, r.width - 20f, 64f) : WikiFit(be.Text, 12, r.width - 20f, 64f);
                float textH = Ui.TextHeight(text, 12, r.width - 20f);
                float cardH = 30f + (phases.Count > 0 ? 24f : 0f) + textH + 8f + Mathf.Ceil(attacks.Count / 2f) * 24f + 6f;
                var card = new Rect(r.x, y, r.width, cardH);
                var c = ph != null && ph.Name == WikiPhases.LastStandName ? CrtStyle.HudDanger : CrtStyle.Danger;
                Ui.Fill(card, c.WithAlpha(0.07f));
                EdgeRing(card, 1f, c.WithAlpha(0.45f));
                var head = new Rect(card.x, card.y, card.width, 30f);
                bool hh = live && head.Contains(mouse);
                CrtUi.Text(new Rect(card.x + 10f, card.y, card.width * 0.55f, 30f), be.Name.ToUpperInvariant(), 15, hh ? CrtStyle.BrightText : c, TextAnchor.MiddleLeft, true, calm);
                if (ph != null)
                    CrtUi.Text(new Rect(card.x + card.width * 0.45f, card.y, card.width * 0.55f - 10f, 30f), ph.Name.ToUpperInvariant() + " · " + Mathf.CeilToInt(frac * 100f) + "%", 10, CrtStyle.BrightText, TextAnchor.MiddleRight, true, true);
                if (live && Ui.HitArea(head))
                    WikiOpen(ph ?? be);
                float cy = card.y + 30f;
                if (phases.Count > 0)
                {
                    DrawWikiPhaseBar(new Rect(card.x + 10f, cy, card.width - 20f, 22f), phases, cur, calm);
                    cy += 24f;
                }
                CrtUi.Text(new Rect(card.x + 10f, cy, card.width - 20f, textH + 4f), text, 12, CrtStyle.SpecText, TextAnchor.UpperLeft, false, calm, true);
                cy += textH + 8f;
                cy = DrawWikiChips(new Rect(card.x + 10f, cy, card.width - 20f, 0f), attacks, live, calm);
                y = card.yMax + 12f;
            }

            var pins = WikiPinnedEntries();
            CrtUi.Text(new Rect(r.x, y, r.width, 16f), "PINNED · " + pins.Count, 9, CrtStyle.Dim, TextAnchor.MiddleLeft, true, true);
            y += 18f;
            if (pins.Count == 0)
            {
                CrtUi.Text(new Rect(r.x, y, r.width, 16f), "PIN AN ENTRY FROM ITS PAGE", 10, CrtStyle.Dim.WithAlpha(0.7f), TextAnchor.MiddleLeft, false, true);
                y += 26f;
            }
            else
                y = DrawWikiChips(new Rect(r.x, y, r.width, 0f), pins, live, calm, r.yMax - 80f) + 8f;

            var build = WikiBuildEntries();
            if (build.Count > 0 && y < r.yMax - 40f)
            {
                CrtUi.Text(new Rect(r.x, y, r.width, 16f), "YOUR BUILD", 9, CrtStyle.Dim, TextAnchor.MiddleLeft, true, true);
                y += 18f;
                DrawWikiChips(new Rect(r.x, y, r.width, 0f), build, live, calm, r.yMax);
            }
        }

        /// Entries as chips two to a row (a stripe in the kind's colour, the name); a click opens one. Stops at maxY. Returns the y under them.
        float DrawWikiChips(Rect at, List<WikiEntry> items, bool live, bool calm, float maxY = float.MaxValue)
        {
            const float h = 22f;
            float cw = (at.width - 6f) / 2f, y = at.y;
            for (int i = 0; i < items.Count; i++)
            {
                if (i % 2 == 0 && i > 0)
                    y += h + 2f;
                if (y + h > maxY)
                    return y;
                var it = items[i];
                var r = new Rect(at.x + (i % 2) * (cw + 6f), y, cw, h);
                bool hover = live && r.Contains(Event.current.mousePosition);
                var ki = KindInk(it.Kind);
                Ui.Fill(r, ki.WithAlpha(hover ? 0.16f : 0.06f));
                Ui.Fill(new Rect(r.x, r.y, 2f, r.height), ki);
                CrtUi.Text(new Rect(r.x + 8f, r.y, r.width - 10f, r.height), it.Name, 12, hover ? CrtStyle.BrightText : CrtStyle.Ink, TextAnchor.MiddleLeft, true, calm);
                if (live && Ui.HitArea(r))
                    WikiOpen(it);
            }
            return items.Count > 0 ? y + h + 2f : y;
        }
    }
}
