using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Arena
{
    /// The wiki's entry page on the wide screen (design B of the Nov 29 wiki mockups, Docs/Wiki.md step 6): a trail and ‹ BACK / PIN on
    /// top; on the left the entry's kind, name and text; on the right its sections as tabs: a boss's PHASES (a health bar cut at each
    /// phase, and the phases folding open onto their attacks), a phase's ATTACKS, then LINKED (what it belongs to and what its text names)
    /// and MENTIONED BY, as cards grouped like the categories. Tab steps through the sections. The bay and the dock keep the one-column page
    /// (DrawWikiPage, BayWiki.cs).
    public partial class ArenaApp
    {
        enum WikiSection { Phases, Attacks, Linked, MentionedBy }

        int wikiTab;                  // the section shown (an index into wikiTabs)
        int wikiOpenPhase;            // the phase folded open on a boss's PHASES
        float wikiScroll2;            // the right column's scroll (wikiScroll is the left column's)
        WikiEntry wikiTabsFor;
        readonly List<WikiSection> wikiTabs = new List<WikiSection>();
        readonly Dictionary<WikiSection, List<WikiEntry>> wikiSectionItems = new Dictionary<WikiSection, List<WikiEntry>>();

        /// A boss's phases in their order (Last stand last), from what links to it.
        static List<WikiEntry> WikiPhasesOf(WikiEntry boss)
        {
            var list = boss.MentionedBy.FindAll(x => x.Kind == WikiKind.Phase && x.Links.Contains(boss));
            list.Sort((a, b) => WikiPhaseTop(b).CompareTo(WikiPhaseTop(a)));
            return list;
        }

        /// A phase's attacks.
        static List<WikiEntry> WikiAttacksOf(WikiEntry phase) => phase.MentionedBy.FindAll(x => x.Kind == WikiKind.Attack && x.Links.Contains(phase));

        static readonly Regex WikiRange = new Regex(@"(\d+)\s*[–-]\s*(\d+)\s*%");

        /// A phase's health range in percent from its line ("Warden · phase, 100–65%"; Last stand "below 10%"), or 100..0 if it has none.
        static Vector2 WikiPhaseRange(WikiEntry ph)
        {
            var m = WikiRange.Match(ph.Sub ?? "");
            if (m.Success)
                return new Vector2(float.Parse(m.Groups[1].Value), float.Parse(m.Groups[2].Value));
            var b = Regex.Match(ph.Sub ?? "", @"below (\d+)%");
            return b.Success ? new Vector2(float.Parse(b.Groups[1].Value), 0f) : new Vector2(100f, 0f);
        }

        static float WikiPhaseTop(WikiEntry ph) => WikiPhaseRange(ph).x;

        /// The page's sections (once per page): which tabs it has and what's under each.
        void WikiBuildSections(WikiEntry p)
        {
            if (wikiTabsFor == p)
                return;
            wikiTabsFor = p;
            wikiTabs.Clear();
            wikiSectionItems.Clear();
            wikiTab = 0;
            wikiOpenPhase = 0;
            wikiScroll2 = 0f;
            var shown = new HashSet<WikiEntry> { p };
            if (p.Kind == WikiKind.Boss)
                WikiAddSection(WikiSection.Phases, WikiPhasesOf(p), shown);
            if (p.Kind == WikiKind.Phase)
                WikiAddSection(WikiSection.Attacks, WikiAttacksOf(p), shown);
            var linked = new List<WikiEntry>();
            foreach (var x in p.Links)
                if (!shown.Contains(x) && !linked.Contains(x))
                    linked.Add(x);
            foreach (var x in p.Mentions)
                if (!shown.Contains(x) && !linked.Contains(x))
                    linked.Add(x);
            WikiAddSection(WikiSection.Linked, linked, shown);
            WikiAddSection(WikiSection.MentionedBy, p.MentionedBy.FindAll(x => !shown.Contains(x)), shown);
        }

        void WikiAddSection(WikiSection s, List<WikiEntry> items, HashSet<WikiEntry> shown)
        {
            if (s == WikiSection.Phases)  // the attacks under the phases count as shown
                foreach (var ph in items)
                    foreach (var at in WikiAttacksOf(ph))
                        shown.Add(at);
            foreach (var x in items)
                shown.Add(x);
            if (items.Count == 0)
                return;
            wikiTabs.Add(s);
            wikiSectionItems[s] = items;
        }

        static string WikiSectionName(WikiSection s) =>
            s == WikiSection.Phases ? "PHASES" : s == WikiSection.Attacks ? "ATTACKS" : s == WikiSection.Linked ? "LINKED" : "MENTIONED BY";

        /// The shelf (category) an entry sits on, for the trail and the groups.
        static WikiShelf WikiShelfOf(WikiEntry e)
        {
            for (int s = 1; s < WikiShelves.Length; s++)
                if (WikiShelves[s].Kinds != null && System.Array.IndexOf(WikiShelves[s].Kinds, e.Kind) >= 0)
                    return WikiShelves[s];
            return WikiShelves[0];
        }

        /// The page on the wide screen. Tab (in DrawBayWiki) steps through the sections.
        void DrawWikiDossier(Rect body, bool live, bool calm)
        {
            var p = wikiPage;
            WikiBuildSections(p);
            var mouse = Event.current.mousePosition;

            // The top line: ‹ BACK, the trail, PIN.
            if (DkKey(new Rect(body.x, body.y, 76f, 24f), "‹ BACK", false, calm, size: 11, rawSize: true) && live)
            {
                WikiGoBack();
                return;
            }
            var shelf = WikiShelfOf(p);
            string trail = "WIKI  ›  " + (shelf.Group != null ? shelf.Group.ToUpperInvariant() + "  ›  " : "") + shelf.Name.ToUpperInvariant() + "  ›  ";
            float tw = Ui.TextWidth(trail, 10);
            CrtUi.Text(new Rect(body.x + 88f, body.y, tw + 4f, 24f), trail, 10, CrtStyle.Dim, TextAnchor.MiddleLeft, false, true);
            CrtUi.Text(new Rect(body.x + 88f + tw, body.y, body.width - 200f - tw, 24f), p.Name.ToUpperInvariant(), 10, KindInk(p.Kind), TextAnchor.MiddleLeft, true, true);
            bool pinned = WikiPinned(p);
            if (DkKey(new Rect(body.xMax - 92f, body.y, 92f, 24f), pinned ? "PINNED" : "PIN", pinned, calm, size: 11, rawSize: true) && live)
                WikiTogglePin(p);

            // The left column: kind, name, the text (the wheel scrolls it).
            const float leftW = 330f;
            const float artH = 172f;
            DrawWikiArt(new Rect(body.x, body.y + 36f, leftW - 8f, artH), p, calm);
            var left = new Rect(body.x, body.y + 36f + artH + 12f, leftW, body.height - 48f - artH);
            var ink = KindInk(p.Kind);
            float textW = leftW - 20f;
            float nameH = Ui.TextHeight(p.Name.ToUpperInvariant(), 26, textW, true);
            float textH = Ui.TextHeight(p.Text, 14, textW);
            float leftTotal = 22f + nameH + 18f + textH + 10f;
            wikiScroll = Mathf.Clamp(wikiScroll + WheelOver(left, live) * 12f, 0f, Mathf.Max(0f, leftTotal - left.height));
            GUI.BeginGroup(left);
            float y = -wikiScroll;
            CrtUi.Text(new Rect(2f, y, textW, 16f), p.Sub.ToUpperInvariant(), 10, ink, TextAnchor.MiddleLeft, true, true);
            CrtUi.Text(new Rect(2f, y + 18f, textW, nameH + 4f), p.Name.ToUpperInvariant(), 26, CrtStyle.BrightText, TextAnchor.UpperLeft, true, calm, true);
            y += 22f + nameH;
            Ui.Fill(new Rect(2f, y + 2f, 48f, 2f), ink);
            y += 16f;
            CrtUi.Text(new Rect(2f, y, textW, textH + 4f), p.Text, 14, CrtStyle.SpecText, TextAnchor.UpperLeft, false, calm, true);
            GUI.EndGroup();
            if (leftTotal > left.height)
            {
                float h = Mathf.Max(18f, left.height * left.height / leftTotal);
                Ui.Fill(new Rect(left.xMax - 4f, left.y, 2f, left.height), CrtStyle.Ink.WithAlpha(0.12f));
                Ui.Fill(new Rect(left.xMax - 4f, left.y + (left.height - h) * (wikiScroll / (leftTotal - left.height)), 2f, h), CrtStyle.Ink.WithAlpha(0.6f));
            }

            // The right column: the section tabs, then the section.
            var right = new Rect(body.x + leftW + 16f, body.y + 36f, body.width - leftW - 16f, body.height - 36f);
            if (wikiTabs.Count == 0)
            {
                CrtUi.Text(new Rect(right.x, right.y, right.width, 20f), "NO REFERENCES YET", 10, CrtStyle.Dim, TextAnchor.MiddleLeft, true, true);
                return;
            }
            wikiTab = Mathf.Clamp(wikiTab, 0, wikiTabs.Count - 1);
            float tx = right.x;
            for (int i = 0; i < wikiTabs.Count; i++)
            {
                var s = wikiTabs[i];
                int n = wikiSectionItems[s].Count;
                string label = WikiSectionName(s) + " · " + n;
                float w = Ui.TextWidth(label, 12, true) + 24f;
                var r = new Rect(tx, right.y, w, 26f);
                bool on = i == wikiTab, hover = live && r.Contains(mouse);
                if (on || hover)
                    Ui.Fill(r, CrtStyle.Ink.WithAlpha(on ? 0.1f : 0.05f));
                CrtUi.Text(r, label, 12, on ? CrtStyle.BrightText : hover ? CrtStyle.Ink : CrtStyle.Dim, TextAnchor.MiddleCenter, true, calm);
                if (on)
                    Ui.Fill(new Rect(r.x, r.yMax - 2f, r.width, 2f), CrtStyle.Gold);
                if (live && Ui.HitArea(r) && !on)
                {
                    wikiTab = i;
                    wikiScroll2 = 0f;
                    MenuSound(Sfx.BayTick, 0.4f);
                }
                tx += w + 2f;
            }
            Ui.Fill(new Rect(right.x, right.y + 26f, right.width, 1f), CrtStyle.Ink.WithAlpha(0.2f));
            var sec = new Rect(right.x, right.y + 36f, right.width, right.height - 36f);
            var cur = wikiTabs[wikiTab];
            if (cur == WikiSection.Phases)
                DrawWikiPhases(sec, wikiSectionItems[cur], live, calm);
            else if (cur == WikiSection.Attacks)
                DrawWikiAttackCards(sec, wikiSectionItems[cur], live, calm);
            else
                DrawWikiCardGroups(sec, wikiSectionItems[cur], live, calm);
        }

        // The art tile's subject, worked out once per page.
        WikiEntry wikiArtFor;
        EnemyType? wikiArtModel;
        MinionKind? wikiArtMinion;
        WeaponDef wikiArtWeapon;              // shown in the hands of a figure of its class
        Role wikiArtRole;
        Kit wikiArtKit;
        int wikiArtWeaponIx;
        readonly HashSet<MinionKind> wikiArtBroken = new HashSet<MinionKind>();  // minions whose model wouldn't draw on their own (the icon instead)
        readonly Dictionary<MinionKind, Minion> previewMinions = new Dictionary<MinionKind, Minion>();
        Texture2D wikiArtTex;
        string wikiArtPic;    // an ability or card: its name, whose picture shows
        Color wikiArtInk;
        string wikiArtCaption;

        /// What the art tile shows for an entry: an enemy or boss as its live model (a boss phase or attack: its boss), a class, role,
        /// ability or card as its pixel icon; else nothing (the tile shows the wiki's book in the kind's colour).
        void WikiArtSubject(WikiEntry p)
        {
            if (wikiArtFor == p)
                return;
            wikiArtFor = p;
            wikiArtModel = null;
            wikiArtMinion = null;
            wikiArtWeapon = null;
            wikiArtTex = null;
            wikiArtPic = null;
            wikiArtCaption = Wiki.KindName(p.Kind).ToUpperInvariant();
            var subject = p;
            if (p.Kind == WikiKind.Phase || p.Kind == WikiKind.Attack)
            {
                var boss = p.Links.Find(x => x.Kind == WikiKind.Boss);
                if (boss != null)
                {
                    subject = boss;
                    wikiArtCaption = boss.Name.ToUpperInvariant() + (p.Kind == WikiKind.Attack ? " · " + p.Sub.Substring(p.Sub.IndexOf('·') + 1).Trim().ToUpperInvariant() : " · PHASE");
                }
            }
            if (subject.Kind == WikiKind.Enemy || subject.Kind == WikiKind.Boss)
            {
                foreach (EnemyType t in System.Enum.GetValues(typeof(EnemyType)))
                    if ((int)t < Defs.Enemies.Length && Defs.Enemies[(int)t] != null && Wiki.Of(t) == subject)
                    {
                        wikiArtModel = t;
                        break;
                    }
            }
            else if (p.Kind == WikiKind.Weapon)
            {
                for (int r = 0; r < (int)Role.Wildcard && wikiArtWeapon == null; r++)
                    foreach (Kit k in System.Enum.GetValues(typeof(Kit)))
                    {
                        for (int i = 0; i < Defs.WeaponsPerRole + 3 && wikiArtWeapon == null; i++)
                        {
                            var w = Defs.Weapon((Role)r, k, i);
                            if (w != null && w.Name == p.Name)
                            {
                                wikiArtWeapon = w;
                                wikiArtRole = (Role)r;
                                wikiArtKit = k;
                                wikiArtWeaponIx = i;
                            }
                        }
                        if (wikiArtWeapon != null)
                            break;
                    }
            }
            else if (p.Kind == WikiKind.Minion)
            {
                foreach (MinionKind k in System.Enum.GetValues(typeof(MinionKind)))
                    if (Wiki.Of(k) == p && !wikiArtBroken.Contains(k) && k != MinionKind.BasaltGolem && k != MinionKind.ClotCrystal)  // (those two need their owner and walls)
                    {
                        wikiArtMinion = k;
                        break;
                    }
            }
            else if (p.Kind == WikiKind.Perk)
            {
                foreach (PerkId id in System.Enum.GetValues(typeof(PerkId)))
                    if (Perks.Get(id) != null && Perks.Get(id).Name == p.Name)
                    {
                        var tex = PerkIcon(id);
                        wikiArtTex = tex != PixelArt.Get("ui_lock") ? tex : null;
                        break;
                    }
            }
            else if (p.Kind == WikiKind.Class)
            {
                foreach (Kit k in System.Enum.GetValues(typeof(Kit)))
                    if (Wiki.Of(k) == p)
                        wikiArtTex = PixelArt.Get("class_" + k.ToString().ToLowerInvariant());
            }
            else if (p.Kind == WikiKind.Role)
                wikiArtTex = PixelArt.Get("role_" + p.Name.ToLowerInvariant());
            else if (p.Kind == WikiKind.Ability || p.Kind == WikiKind.Ultimate)
            {
                wikiArtPic = PhosphorArt.Has(p.Name) ? p.Name : null;
                wikiArtInk = AbilityInk(p.Name);
            }
            else if (p.Kind == WikiKind.Card)
            {
                foreach (var u in Upgrades.All)
                    if (u.Name == p.Name)
                    {
                        wikiArtPic = u.Name;
                        wikiArtInk = Upgrades.ColorOf(u).ToColor();
                        break;
                    }
            }
        }

        /// The minion of a kind the previews draw, as summoned.
        Minion PreviewMinion(MinionKind kind)
        {
            Minion m;
            if (!previewMinions.TryGetValue(kind, out m))
            {
                m = new Minion { Id = 980 + (int)kind, Kind = kind, Owner = -1, Hp = 1f, MaxHp = 1f, Companion = true };
                previewMinions[kind] = m;
            }
            if (kind == MinionKind.Golem)
                m.Scale = Game.GolemScale;  // a small Titan, as summoned
            if (Game.IsTitanLike(kind))
                m.T = 99f;  // (T < 0 reads as crumbling away: TitanLook.cs)
            if (kind == MinionKind.Thrall)
                m.Pact = (byte)EnemyType.Grunt;  // a thrall wears the enemy it was
            return m;
        }

        /// One minion drawn as in a run, fitted into a box `size` across (between BeginUiGl and EndUiGl), turning slowly (3D: on its turntable).
        void DrawMinionPreview(MinionKind kind, V2 center, float size, float t)
        {
            var m = PreviewMinion(kind);
            if (PwOn && !pvProject)  // (standing up: Views/ThreeD/PreviewFigures.cs)
            {
                PwMinion(m, center, size, t);
                return;
            }
            var def = Kits.Get(kind);
            float extent = Game.IsTitanLike(kind) ? 200f * m.Scale : (def != null && def.Radius > 0f ? def.Radius : 10f) + 6f;
            if (def != null && def.BlockRadius > extent && kind != MinionKind.HiveDrone)
                extent = def.BlockRadius + 4f;  // its guard field fits too
            if (kind == MinionKind.Wyvern)
                extent *= 3.6f;  // its wings reach well past its radius
            else if (kind == MinionKind.Octopus)
                extent *= 2f;
            UiModelAt(center, Mathf.Min(2.4f, size * 0.42f / extent));
            m.Pos = m.Disp = new V2(0f, 1.5f * Mathf.Sin(t * 2.2f));
            m.Aim = m.Ang = t * 0.6f;
            menuPreview = true;
            DrawMinion(m, t);
            menuPreview = false;
        }

        /// The art tile at the top of a page: a dark scope with a floor grid, the entry's live model or icon, the CRT finish over it,
        /// and a caption (what it is) in the corner.
        void DrawWikiArt(Rect r, WikiEntry p, bool calm)
        {
            WikiArtSubject(p);
            var ink = KindInk(p.Kind);
            float t = Time.unscaledTime;
            Ui.Fill(r, new Color(0.008f, 0.012f, 0.035f, 1f));
            for (float gx = r.x + 20f; gx < r.xMax; gx += 24f)
                Ui.Fill(new Rect(gx, r.y, 1f, r.height), ink.WithAlpha(0.05f));
            for (float gy = r.y + 16f; gy < r.yMax; gy += 24f)
                Ui.Fill(new Rect(r.x, gy, r.width, 1f), ink.WithAlpha(0.05f));
            for (int k = 0; k < 5; k++)  // a soft pool of the kind's colour under the subject
            {
                float w = r.width * (0.6f - k * 0.1f), h = 26f - k * 4f;
                Ui.Fill(new Rect(r.center.x - w / 2f, r.yMax - 44f - h / 2f, w, h), ink.WithAlpha(0.025f));
            }
            var c = new Vector2(r.center.x, r.center.y - 6f);
            if (wikiArtWeapon != null)
            {
                if (BeginUiGl())
                {
                    UiClip(new Rect(r.x + 1f, r.y + 1f, r.width - 2f, r.height - 2f));
                    UiModelAt(new V2(c.x, c.y), Mathf.Min(1.9f, (r.height - 40f) * 0.5f / 36f));
                    DrawPreviewPlayer(wikiArtRole, wikiArtKit, wikiArtWeaponIx, calm ? 0f : t);  // (LobbyUi.cs: the party cards' figure)
                    EndUiGl();
                }
            }
            else if (wikiArtMinion.HasValue)
            {
                if (BeginUiGl())
                {
                    UiClip(new Rect(r.x + 1f, r.y + 1f, r.width - 2f, r.height - 2f));
                    try
                    {
                        DrawMinionPreview(wikiArtMinion.Value, new V2(c.x, c.y), r.height - 40f, calm ? 0f : t);
                    }
                    catch (System.Exception)
                    {
                        wikiArtBroken.Add(wikiArtMinion.Value);  // it needs the run around it: the book from the next frame
                        wikiArtFor = null;
                    }
                    finally
                    {
                        EndUiGl();
                    }
                }
            }
            else if (wikiArtModel.HasValue)
            {
                if (BeginUiGl())
                {
                    UiClip(new Rect(r.x + 1f, r.y + 1f, r.width - 2f, r.height - 2f));
                    DrawEnemyPreview(wikiArtModel.Value, new V2(c.x, c.y), r.height - 34f, calm ? 0f : t, !calm);
                    EndUiGl();
                }
            }
            else
            {
                float sz = wikiArtTex != null ? Mathf.Min(r.height - 50f, 112f) : 56f;
                if (wikiArtTex != null)
                    sz = Mathf.Max(1f, Mathf.Floor(sz * scale / wikiArtTex.width)) * wikiArtTex.width / scale;  // (whole screen pixels to an art pixel)
                float bob = calm ? 0f : Mathf.Round(2f * Mathf.Sin(t * 2f) * scale) / scale;
                if (wikiArtPic != null)
                    sz = Mathf.Min(r.height - 44f, 128f);
                var ir = new Rect(c.x - sz / 2f, c.y - sz / 2f + bob, sz, sz);
                if (wikiArtPic != null)
                    DrawCardIcon(ir, wikiArtPic, wikiArtInk);
                else if (wikiArtTex != null)
                    Ui.Icon(ir, wikiArtTex);
                else
                    Ui.Icon(ir, PixelArt.Get("ui_book"), ink.WithAlpha(0.55f));
            }
            ModeScopeFinish(r);
            EdgeRing(r, 1f, ink.WithAlpha(0.35f));
            Ui.Fill(new Rect(r.x, r.y, 14f, 2f), ink);
            Ui.Fill(new Rect(r.x, r.y, 2f, 14f), ink);
            CrtUi.Text(new Rect(r.x + 10f, r.yMax - 22f, r.width - 20f, 16f), wikiArtCaption, 9, ink.WithAlpha(0.8f), TextAnchor.MiddleLeft, true, true);
        }

        /// Tab on a page: the next section (Shift: the one before).
        void WikiNextTab(int dir)
        {
            if (wikiTabs.Count < 2)
                return;
            wikiTab = ((wikiTab + dir) % wikiTabs.Count + wikiTabs.Count) % wikiTabs.Count;
            wikiScroll2 = 0f;
            MenuSound(Sfx.BayTick, 0.4f);
        }

        /// The health bar cut at each phase (the one folded open lit) with its marks under it.
        void DrawWikiPhaseBar(Rect r, List<WikiEntry> phases, int lit, bool calm)
        {
            for (int i = 0; i < phases.Count; i++)
            {
                var rg = WikiPhaseRange(phases[i]);
                float x0 = r.x + r.width * (1f - rg.x / 100f), x1 = r.x + r.width * (1f - rg.y / 100f);
                bool last = phases[i].Name == WikiPhases.LastStandName;
                var c = last ? CrtStyle.HudDanger : CrtStyle.Danger;
                Ui.Fill(new Rect(x0 + 1f, r.y, Mathf.Max(2f, x1 - x0 - 2f), 8f), c.WithAlpha(i == lit ? 1f : 0.28f));
                CrtUi.Text(new Rect(x0 + 1f, r.y + 10f, 60f, 12f), rg.x + "%", 9, i == lit ? CrtStyle.BrightText : CrtStyle.Dim, TextAnchor.MiddleLeft, false, true);
            }
        }

        /// A boss's PHASES: the bar, then each phase: the one open shows its text and attacks, the others one line with their attacks named.
        void DrawWikiPhases(Rect sec, List<WikiEntry> phases, bool live, bool calm)
        {
            wikiOpenPhase = Mathf.Clamp(wikiOpenPhase, 0, phases.Count - 1);
            DrawWikiPhaseBar(new Rect(sec.x, sec.y, sec.width - 8f, 24f), phases, wikiOpenPhase, calm);
            var list = new Rect(sec.x, sec.y + 30f, sec.width, sec.height - 30f);
            var mouse = Event.current.mousePosition;
            float w = list.width - 8f;

            // Measure, then draw in a scrolled group.
            float total = 0f;
            for (int i = 0; i < phases.Count; i++)
                total += WikiPhaseCardH(phases[i], i == wikiOpenPhase, w) + 6f;
            wikiScroll2 = Mathf.Clamp(wikiScroll2 + WheelOver(list, live) * 12f, 0f, Mathf.Max(0f, total - list.height));
            GUI.BeginGroup(list);
            float y = -wikiScroll2;
            for (int i = 0; i < phases.Count; i++)
            {
                var ph = phases[i];
                bool open = i == wikiOpenPhase;
                float h = WikiPhaseCardH(ph, open, w);
                var card = new Rect(0f, y, w, h);
                bool last = ph.Name == WikiPhases.LastStandName;
                var c = last ? CrtStyle.HudDanger : CrtStyle.Danger;
                var head = new Rect(card.x, card.y, card.width, 30f);
                bool hover = live && list.Contains(mouse) && new Rect(list.x + head.x, list.y + head.y, head.width, head.height).Contains(mouse);
                Ui.Fill(card, c.WithAlpha(open ? 0.08f : hover ? 0.07f : 0.03f));
                EdgeRing(card, 1f, c.WithAlpha(open ? 0.5f : 0.2f));
                var rg = WikiPhaseRange(ph);
                string title = (last ? "" : (i + 1) + " · ") + ph.Name.ToUpperInvariant();
                CrtUi.Text(new Rect(card.x + 12f, card.y, card.width - 40f, 30f), title, 16, open ? CrtStyle.BrightText : c, TextAnchor.MiddleLeft, true, calm);
                float tW = Ui.TextWidth(title, 16, true);
                var attacks = WikiAttacksOf(ph);
                string tail = rg.x + "–" + rg.y + "%" + (!open && attacks.Count > 0 ? " · " + string.Join(", ", attacks.ConvertAll(a => a.Name)) : "");
                CrtUi.Text(new Rect(card.x + 22f + tW, card.y, card.width - tW - 60f, 30f), tail.ToUpperInvariant(), 9, CrtStyle.Dim, TextAnchor.MiddleLeft, false, true);
                CrtUi.Text(new Rect(card.xMax - 28f, card.y, 20f, 30f), open ? "–" : "+", 12, CrtStyle.Dim, TextAnchor.MiddleCenter, false, true);
                if (live && Ui.HitArea(head))
                {
                    wikiOpenPhase = open ? -1 : i;
                    if (wikiOpenPhase < 0)
                        wikiOpenPhase = i;
                    MenuSound(Sfx.BayTick, 0.4f);
                }
                if (open)
                {
                    float ty = card.y + 30f;
                    float textH = Ui.TextHeight(ph.Text, 13, w - 24f);
                    CrtUi.Text(new Rect(card.x + 12f, ty, w - 24f, textH + 4f), ph.Text, 13, CrtStyle.SpecText, TextAnchor.UpperLeft, false, calm, true);
                    ty += textH + 10f;
                    DrawWikiAttackGrid(new Rect(card.x + 12f, ty, w - 24f, 0f), attacks, list, live, calm);
                }
                y += h + 6f;
            }
            GUI.EndGroup();
            DrawWikiScrollBar2(list, total);
        }

        float WikiPhaseCardH(WikiEntry ph, bool open, float w)
        {
            if (!open)
                return 30f;
            float h = 30f + Ui.TextHeight(ph.Text, 13, w - 24f) + 10f;
            return h + WikiAttackGridH(WikiAttacksOf(ph), w - 24f) + 10f;
        }

        /// Attack cards two to a row (name and text, a red edge); a click opens the attack. Drawn inside the scrolled group (clip: the
        /// group's rect on screen, for the hover test).
        float DrawWikiAttackGrid(Rect at, List<WikiEntry> attacks, Rect clip, bool live, bool calm)
        {
            float cw = (at.width - 8f) / 2f;
            float y = at.y;
            var mouse = Event.current.mousePosition;
            for (int i = 0; i < attacks.Count; i += 2)
            {
                float rowH = Mathf.Max(WikiAttackCardH(attacks[i], cw), i + 1 < attacks.Count ? WikiAttackCardH(attacks[i + 1], cw) : 0f);
                for (int k = 0; k < 2 && i + k < attacks.Count; k++)
                {
                    var a = attacks[i + k];
                    var r = new Rect(at.x + k * (cw + 8f), y, cw, rowH);
                    bool hover = live && clip.Contains(mouse) && new Rect(clip.x + r.x, clip.y + r.y, r.width, r.height).Contains(mouse);
                    Ui.Fill(r, CrtStyle.HudDanger.WithAlpha(hover ? 0.1f : 0.045f));
                    Ui.Fill(new Rect(r.x, r.y, 2f, r.height), CrtStyle.HudDanger);
                    CrtUi.Text(new Rect(r.x + 10f, r.y + 4f, r.width - 16f, 18f), a.Name, 14, hover ? CrtStyle.BrightText : CrtStyle.Ink, TextAnchor.MiddleLeft, true, calm);
                    float th = Ui.TextHeight(a.Text, 12, r.width - 18f);
                    CrtUi.Text(new Rect(r.x + 10f, r.y + 23f, r.width - 18f, th + 4f), a.Text, 12, CrtStyle.SpecText, TextAnchor.UpperLeft, false, calm, true);
                    if (live && Ui.HitArea(r))
                        WikiOpen(a);
                }
                y += rowH + 8f;
            }
            return y - at.y;
        }

        static float WikiAttackCardH(WikiEntry a, float cw) => 30f + Ui.TextHeight(a.Text, 12, cw - 18f);

        static float WikiAttackGridH(List<WikiEntry> attacks, float w)
        {
            float cw = (w - 8f) / 2f, h = 0f;
            for (int i = 0; i < attacks.Count; i += 2)
                h += Mathf.Max(WikiAttackCardH(attacks[i], cw), i + 1 < attacks.Count ? WikiAttackCardH(attacks[i + 1], cw) : 0f) + 8f;
            return h;
        }

        /// A phase's ATTACKS: the same cards, scrolled.
        void DrawWikiAttackCards(Rect sec, List<WikiEntry> attacks, bool live, bool calm)
        {
            float w = sec.width - 8f;
            float total = WikiAttackGridH(attacks, w);
            wikiScroll2 = Mathf.Clamp(wikiScroll2 + WheelOver(sec, live) * 12f, 0f, Mathf.Max(0f, total - sec.height));
            GUI.BeginGroup(sec);
            DrawWikiAttackGrid(new Rect(0f, -wikiScroll2, w, 0f), attacks, sec, live, calm);
            GUI.EndGroup();
            DrawWikiScrollBar2(sec, total);
        }

        /// LINKED / MENTIONED BY: cards two to a row (name, and its line in the kind's colour), under the category groups' heads.
        void DrawWikiCardGroups(Rect sec, List<WikiEntry> items, bool live, bool calm)
        {
            // Sort by category (the rail's order), then keep each group's own order.
            var sorted = new List<KeyValuePair<int, WikiEntry>>();
            for (int i = 0; i < items.Count; i++)
                sorted.Add(new KeyValuePair<int, WikiEntry>(System.Array.IndexOf(WikiShelves, WikiShelfOf(items[i])) * 10000 + i, items[i]));
            sorted.Sort((a, b) => a.Key.CompareTo(b.Key));
            const float cardH = 40f, headH = 22f;
            float w = sec.width - 8f, cw = (w - 8f) / 2f;
            // Lay out: a head per new group, two cards a row.
            var places = new List<Rect>();
            var heads = new List<KeyValuePair<float, string>>();
            string group = null;
            float y = 0f;
            int col = 0;
            foreach (var kv in sorted)
            {
                var g = WikiShelfOf(kv.Value);
                string gname = (g.Group ?? "Other").ToUpperInvariant() + " · " + g.Name.ToUpperInvariant();
                if (gname != group)
                {
                    if (col == 1)
                        y += cardH + 6f;
                    col = 0;
                    group = gname;
                    heads.Add(new KeyValuePair<float, string>(y, gname));
                    y += headH;
                }
                places.Add(new Rect(col * (cw + 8f), y, cw, cardH));
                if (col == 1)
                    y += cardH + 6f;
                col = 1 - col;
            }
            float total = y + (col == 1 ? cardH + 6f : 0f);
            wikiScroll2 = Mathf.Clamp(wikiScroll2 + WheelOver(sec, live) * 12f, 0f, Mathf.Max(0f, total - sec.height));
            var mouse = Event.current.mousePosition;
            GUI.BeginGroup(sec);
            foreach (var h in heads)
                CrtUi.Text(new Rect(0f, h.Key - wikiScroll2, w, headH - 4f), h.Value, 9, CrtStyle.Dim, TextAnchor.MiddleLeft, true, true);
            for (int i = 0; i < sorted.Count; i++)
            {
                var it = sorted[i].Value;
                var r = places[i];
                r.y -= wikiScroll2;
                if (r.yMax < 0f || r.y > sec.height)
                    continue;
                bool hover = live && sec.Contains(mouse) && new Rect(sec.x + r.x, sec.y + r.y, r.width, r.height).Contains(mouse);
                var ki = KindInk(it.Kind);
                Ui.Fill(r, ki.WithAlpha(hover ? 0.14f : 0.05f));
                Ui.Fill(new Rect(r.x, r.y, 2f, r.height), ki);
                CrtUi.Text(new Rect(r.x + 10f, r.y + 3f, r.width - 16f, 18f), it.Name, 14, hover ? CrtStyle.BrightText : CrtStyle.Ink, TextAnchor.MiddleLeft, true, calm);
                CrtUi.Text(new Rect(r.x + 10f, r.y + 21f, r.width - 16f, 14f), it.Sub.ToUpperInvariant(), 9, ki, TextAnchor.MiddleLeft, false, true);
                if (live && Ui.HitArea(r))
                    WikiOpen(it);
            }
            GUI.EndGroup();
            DrawWikiScrollBar2(sec, total);
        }

        void DrawWikiScrollBar2(Rect body, float total)
        {
            if (total <= body.height)
                return;
            float h = Mathf.Max(18f, body.height * body.height / total);
            float y = body.y + (body.height - h) * (wikiScroll2 / (total - body.height));
            Ui.Fill(new Rect(body.xMax - 3f, body.y, 2f, body.height), CrtStyle.Ink.WithAlpha(0.12f));
            Ui.Fill(new Rect(body.xMax - 3f, y, 2f, h), CrtStyle.Ink.WithAlpha(0.6f));
        }
    }
}
