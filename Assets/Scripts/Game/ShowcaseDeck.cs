using UnityEngine;

namespace Arena
{
    /// The loadout preview window (mockup: claude.ai artifact "Loadout Preview Rework", the owner's mix of A, B and C):
    /// a stage on top that draws one live loop with the real draw code, a caption saying what it is (NOW PLAYING), a gear key
    /// with the view settings (zoom, light, sound, stand still), PAUSE / SLOW / REPLAY keys, and a strip of four live loops
    /// under it (MAIN, ALT, ABILITY, ULT), each its own private game (Showcase). A click on one puts it on the stage (and
    /// opens its page in the detail box, as the right column's keys do). The strip draws each loop as a plain schematic
    /// (circles, shots, zones): the real look code keeps per-player state, and four games drawing the same player 1 in one
    /// frame would trip over each other's animations.
    public partial class ArenaApp
    {
        const int DeckMain = 0, DeckAlt = 1, DeckAbility = 2, DeckUlt = 3, DeckSlots = 4;
        const float DeckStripFull = 78f;  // the strip of four under the stage
        float DeckStripH => DeckShut ? 0f : DeckStripFull;  // (0 while the chevron has it minimised)
        bool deckShut, deckShutLoaded;  // the strip minimised by the chevron key (the default; kept in PlayerPrefs)
        readonly Showcase[] deck = new Showcase[DeckSlots];
        readonly int[] deckKey = new int[DeckSlots];  // the loadout each loop was last shown (a change rebuilds it, one loop a frame)
        int deckStage;              // the loop on the stage
        bool showcasePaused, showcaseSlow;  // the PAUSE and SLOW keys (SLOW: steps every other tick)
        int showcaseTick;
        bool showcaseMenuOpen;      // the gear key's menu

        /// The stage's loop (null until built).
        Showcase showcase => deck[deckStage];

        bool DeckShut
        {
            get
            {
                if (!deckShutLoaded)
                {
                    deckShut = PlayerPrefs.GetInt("showcase_strip_open", 0) == 0;  // (minimised by default)
                    deckShutLoaded = true;
                }
                return deckShut;
            }
        }

        Rect DeckStage(Rect view) => new Rect(view.x, view.y, view.width, view.height - DeckStripH);

        static Rect DeckThumb(Rect view, int i)
        {
            const float Pad = 4f, Gap = 4f;
            float w = (view.width - Pad * 2f - Gap * (DeckSlots - 1)) / DeckSlots;
            return new Rect(view.x + Pad + i * (w + Gap), view.yMax - DeckStripFull + Pad, w, DeckStripFull - Pad * 2f);
        }

        /// The loop a page of the detail box shows: the weapon's (Alt when ALT is picked), the ability's or the ultimate's.
        int DeckSlotFor(int sel) => sel == 1 ? DeckAbility : sel == 2 ? DeckUlt : showcaseAlt && showcaseHasAlt ? DeckAlt : DeckMain;

        /// Show this loadout on every loop (a new one is built at most once a frame, the stage's first, so a loadout change
        /// doesn't build four games at once). pw, ab, pu: the weapon, ability and ultimate pick (the Wildcard's hovered option).
        void ShowDeck(LobbyEntry me, int pw, int ab, int pu)
        {
            var abId = Upgrades.FirstAbility(me.Role, me.Kit, ab);
            int key = (((((int)me.Role * 31 + (int)me.Kit) * 97 + pw) * 997 + (int)abId) * 31 + pu);
            bool built = false;
            for (int k = 0; k < DeckSlots; k++)
            {
                int s = (deckStage + k) % DeckSlots;  // (the stage first)
                if (s == DeckAlt && !showcaseHasAlt)
                {
                    StopDeck(s);
                    continue;
                }
                bool fresh = deck[s] == null || deckKey[s] != key;
                if (fresh && built)
                    continue;  // (next frame)
                if (deck[s] == null)
                    deck[s] = new Showcase();
                deck[s].AltFire = s == DeckAlt;
                deck[s].Show(me.Role, me.Kit, pw, abId, s >= DeckAbility, s == DeckUlt, pu);
                deckKey[s] = key;
                built |= fresh;
            }
        }

        void StopDeck(int s)
        {
            if (deck[s] == null)
                return;
            deck[s].Stop();
            deck[s] = null;
        }

        void StopDeck()
        {
            for (int s = 0; s < DeckSlots; s++)
                StopDeck(s);
        }

        /// Every loop's fixed step (PAUSE holds them, SLOW steps every other tick); only the stage's sounds play.
        void StepDeck(float dt, bool warming)
        {
            showcaseTick++;
            bool step = !showcasePaused && (!showcaseSlow || showcaseTick % 2 == 0);
            for (int s = 0; s < DeckSlots; s++)
            {
                var sc = deck[s];
                if (sc == null)
                    continue;
                if (step)
                {
                    sc.Idle = showcaseIdle;
                    sc.Step(dt);
                }
                if (s == deckStage && !showcaseMute && !warming)
                    foreach (var sfx in sc.Game.Sounds)
                        sounds.PlayMuffled(sfx.Sfx, sfx.Volume, Time.unscaledTime);
                sc.Game.Sounds.Clear();
            }
        }

        /// The strip's four loops as schematics: a dark floor in the preview's light, zones as rings, dummies as red discs
        /// (white on a hit), shots as dots, players as discs in their role's colour with a tick where they aim.
        void DrawDeckThumbs(Rect view, Color glow)
        {
            if (DeckShut)
                return;
            var strip = new Rect(view.x, view.yMax - DeckStripH, view.width, DeckStripH);
            Ui.Fill(strip, new Color(0.01f, 0.02f, 0.04f, 0.96f));
            if (!BeginUiGl())
                return;
            for (int s = 0; s < DeckSlots; s++)
            {
                var sc = deck[s];
                if (sc == null || sc.Game == null)
                    continue;
                var r = DeckThumb(view, s);
                var g = sc.Game;
                float zoom = Mathf.Min((r.height - 14f) / (sc.Extent + 40f), r.width / 170f);
                V2 focus = Showcase.Home + new V2(0f, -sc.Extent / 2f);
                UiModelAt(new V2(r.center.x, r.center.y - 5f) - focus * zoom, zoom);
                UiClip(r);
                float hw = r.width / 2f / zoom + 8f, hh = r.height / 2f / zoom + 8f;
                FillRect(focus.X - hw, focus.Y - hh, hw * 2f, hh * 2f, CrtStyle.ShowcaseFloor.ToRgba(1f));
                FanGradient(Showcase.Home, 300f, glow.ToRgba(0.3f), glow.ToRgba(0f), 32);
                float px = 1f / zoom;  // one screen pixel in world units
                foreach (var z in g.Zones.Values)
                    if (z.Radius > 6f)
                    {
                        var zc = Defs.Get(g.Players.ContainsKey(z.Owner) ? g.Players[z.Owner].Role : Role.Tank).Color;
                        Circle(z.Pos, z.Radius, zc.WithAlpha(0.14f), 32);
                        Arc(z.Pos, z.Radius, 1.2f * px, zc.WithAlpha(0.6f), 32);
                    }
                var danger = CrtStyle.HudDanger.ToRgba(1f);
                foreach (var e in g.Enemies.Values)
                {
                    float f = Mathf.Clamp01(e.Flash * 12f);
                    var c = new Rgba(danger.R + (1f - danger.R) * f, danger.G + (1f - danger.G) * f, danger.B + (1f - danger.B) * f, 1f);
                    Circle(e.Pos, Mathf.Max(e.Radius, 3f * px), c.WithAlpha(0.35f + 0.65f * f), 16);
                    Arc(e.Pos, Mathf.Max(e.Radius, 3f * px), 1.2f * px, c, 16);
                }
                foreach (var m in g.Minions.Values)
                    Circle(m.Pos, 2.5f * px, new Rgba(0.75f, 0.85f, 1f, 0.9f), 8);
                foreach (var b in g.Bullets.Values)
                {
                    bool hostile = Defs.IsEnemyShot(b.Kind);
                    Rgba bc = hostile ? danger : g.Players.ContainsKey(b.Owner) ? Defs.Get(g.Players[b.Owner].Role).Color : new Rgba(1f, 0.9f, 0.6f, 1f);
                    Circle(b.Pos, Mathf.Max(b.Radius, 1.6f * px), bc.WithAlpha(0.95f), 8);
                }
                foreach (var p in g.Players.Values)
                {
                    var pc = Defs.Get(p.Role).Color;
                    float pr = Mathf.Max(p.Def.BodyR, 3.5f * px);
                    float a = p.Downed ? 0.35f : 1f;
                    Circle(p.Pos, pr + 1.2f * px, new Rgba(1f, 1f, 1f, 0.8f * a), 16);
                    Circle(p.Pos, pr, pc.WithAlpha(a), 16);
                    if (!p.Downed)
                        Line(p.Pos, p.Pos + V2.FromAngle(p.Aim) * (pr + 5f * px), 1.4f * px, new Rgba(1f, 1f, 1f, 0.9f));
                }
            }
            UiModelAt(V2.Zero, 1f);
            UiNoClip();
            EndUiGl();
        }

        /// The keys over the stage and the strip's frames and labels: the caption, the gear key and its menu, PAUSE / SLOW /
        /// REPLAY, and a click on a loop. (Outside DrawShowcase: that draws on Repaint only, and these need the mouse.)
        void DrawShowcaseKeys(LobbyEntry me, Rect view, Color roleColor)
        {
            if (uiGlBlocked && !pieceGlOn)
                return;  // (pieceGlOn: a lobby piece sliding in shows it with the preview)
            var e = Event.current;
            var stage = DeckStage(view);
            bool over = view.Contains(e.mousePosition);
            const float Min = 0.5f, Max = 2f;
            if (e.type == EventType.ScrollWheel && stage.Contains(e.mousePosition))
            {
                showcaseZoom = Mathf.Clamp(showcaseZoom * (e.delta.y > 0f ? 0.9f : 1.1f), Min, Max);
                e.Use();
            }
            if (!over && !showcaseHueDrag && !showcaseZoomDrag && e.type == EventType.Repaint)
                showcaseMenuOpen = false;  // (shut once the mouse leaves the window)
            if (e.type == EventType.MouseUp)
                showcaseZoomDrag = false;

            // The caption: NOW PLAYING and the slot, then the weapon, ability or ultimate's name.
            var wdef = Defs.Weapon(me.Role, me.Kit, me.Weapon);
            string slot = deckStage == DeckMain ? "MAIN FIRE" : deckStage == DeckAlt ? "ALT FIRE" : deckStage == DeckAbility ? "ABILITY" : "ULTIMATE";
            string name = deckStage <= DeckAlt ? wdef.Name : Upgrades.Ability(deckStage == DeckUlt ? me.UltId : Upgrades.FirstAbility(me.Role, me.Kit, ShownAbility(me))).Name;
            Ui.Fill(new Rect(stage.x, stage.y, stage.width, 20f), new Color(0f, 0f, 0f, 0.45f));
            Ui.Fill(new Rect(stage.x, stage.y + 20f, stage.width, 22f), new Color(0f, 0f, 0f, 0.22f));
            Ui.Label(new Rect(stage.x + 8f, stage.y + 3f, 200f, 14f), showcasePaused ? "PAUSED  ·  " + slot : "NOW PLAYING  ·  " + slot, 9,
                showcasePaused ? CrtStyle.Gold : CrtStyle.Dim, TextAnchor.MiddleLeft, true);
            Ui.Label(new Rect(stage.x + 8f, stage.y + 17f, stage.width - (PwOn ? 78f : 50f), 20f), name.ToUpperInvariant(), 15,
                Color.Lerp(roleColor, Color.white, 0.7f), TextAnchor.MiddleLeft, true);

            // The gear key and its menu.
            var gear = new Rect(stage.xMax - 30f, stage.y + 6f, 24f, 22f);
            if (DkKey(gear, "", showcaseMenuOpen, 10))
                showcaseMenuOpen = !showcaseMenuOpen;
            DrawGearGlyph(gear, showcaseMenuOpen ? CrtStyle.Gold : CrtStyle.Ink);
            PwSpinKey(new Rect(gear.x - 28f, gear.y, gear.width, gear.height));  // (Views/ThreeD/PreviewTurn.cs)

            // PAUSE / SLOW / REPLAY along the stage's foot.
            float ky = stage.yMax - 26f;
            Ui.Fill(new Rect(stage.x, stage.yMax - 32f, stage.width, 32f), new Color(0f, 0f, 0f, 0.35f));  // (a dark band, so the keys read over a big ultimate)
            var replay = new Rect(stage.xMax - 6f - 56f, ky, 56f, 20f);
            var slow = new Rect(replay.x - 4f - 46f, ky, 46f, 20f);
            var pause = new Rect(slow.x - 4f - 52f, ky, 52f, 20f);
            if (DkTintKey(pause, showcasePaused ? "PLAY" : "PAUSE", CrtStyle.Gold, showcasePaused, 10))
                showcasePaused = !showcasePaused;
            if (DkTintKey(slow, "SLOW", CrtStyle.Gold, showcaseSlow, 10))
                showcaseSlow = !showcaseSlow;
            if (DkKey(replay, "REPLAY", false, 10) && showcase != null)
            {
                showcase.Restart();
                deckKey[deckStage] = 0;
            }
            // The chevron key at the band's left: down minimises the strip of four, up brings it back.
            var fold = new Rect(stage.x + 6f, ky, 22f, 20f);
            if (DkKey(fold, "", false, 10))
            {
                deckShut = !DeckShut;
                PlayerPrefs.SetInt("showcase_strip_open", deckShut ? 0 : 1);
            }
            FoldChevron(fold.center, !deckShut, fold.Contains(e.mousePosition) ? CrtStyle.Gold : CrtStyle.Ink);
            if (showcaseSlow && !showcasePaused)
                Ui.Label(new Rect(fold.xMax + 6f, ky, 70f, 20f), "HALF SPEED", 9, CrtStyle.Gold, TextAnchor.MiddleLeft, true);

            // The strip: a frame and a label on each loop; a click puts it on the stage.
            for (int s = 0; s < DeckSlots && !deckShut; s++)
            {
                var r = DeckThumb(view, s);
                bool none = s == DeckAlt && !showcaseHasAlt;
                bool on = s == deckStage, hover = !none && r.Contains(e.mousePosition);
                if (none)
                    Ui.Fill(r, new Color(0.03f, 0.05f, 0.09f, 1f));
                Ui.Fill(new Rect(r.x, r.yMax - 17f, r.width, 17f), new Color(0.01f, 0.02f, 0.04f, 0.85f));
                Color edge = on ? CrtStyle.Gold : hover ? CrtStyle.Ink : CrtStyle.Ink.WithAlpha(0.3f);
                Ui.RectEdge(r, on ? 1.5f : 1f, edge);
                if (on)
                    Ui.Fill(new Rect(r.x, r.y, r.width, 2f), CrtStyle.Gold);
                string key = s == DeckMain ? ShortKey(KeyAction.Fire) : s == DeckAlt ? ShortKey(KeyAction.WeaponAction)
                    : s == DeckAbility ? ShortKey(KeyAction.Ability1) : ShortKey(KeyAction.Ultimate);
                string label = s == DeckMain ? "MAIN" : s == DeckAlt ? (none ? "NO ALT" : "ALT FIRE") : s == DeckAbility ? "ABILITY" : "ULT";
                Color tc = none ? CrtStyle.Dim.WithAlpha(0.6f) : on ? CrtStyle.Gold : hover ? Color.white : CrtStyle.Body;
                float kw = 6f + key.Length * 6f;
                var chip = new Rect(r.x + 4f, r.yMax - 14f, kw, 11f);
                if (!none)
                {
                    Ui.RectEdge(chip, 1f, tc.WithAlpha(0.7f));
                    Ui.Label(chip, key, 8, tc, TextAnchor.MiddleCenter, true);
                }
                Ui.Label(new Rect(none ? r.x : chip.xMax + 3f, r.yMax - 17f, none ? r.width : r.xMax - chip.xMax - 4f, 17f), label, 9, tc,
                    none ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft, true);
                if (!none && Ui.HitArea(r) && s != deckStage)
                    PickDeck(s);
            }

            if (showcaseMenuOpen)
                DrawShowcaseMenu(new Rect(stage.xMax - 196f, gear.yMax + 4f, 190f, 116f), roleColor);
        }

        /// A pixel chevron (2 px squares like LobbyUi's side chevrons): pointing down, or up.
        static void FoldChevron(Vector2 c, bool down, Color col)
        {
            for (int i = 0; i < 5; i++)
            {
                float off = (2 - Mathf.Abs(i - 2)) * 2f * (down ? 1f : -1f);
                Ui.Fill(new Rect(Mathf.Round(c.x - 5f + i * 2f), Mathf.Round(c.y + off - 2f), 2f, 2f), col);
            }
        }

        /// A loop clicked in the strip: on the stage, and its page in the detail box (the weapon's for MAIN and ALT).
        void PickDeck(int s)
        {
            if (s == DeckAbility)
                detailSel = 1;
            else if (s == DeckUlt)
                detailSel = 2;
            else
                PickShowcaseFire(s == DeckAlt);
        }

        /// The gear key's menu: zoom, the light's hue, sound and stand still.
        void DrawShowcaseMenu(Rect m, Color roleColor)
        {
            Ui.Fill(m, new Color(0.02f, 0.04f, 0.08f, 0.96f));
            Ui.RectEdge(m, 1f, CrtStyle.Ink.WithAlpha(0.5f));
            const float Lw = 46f, Row = 26f;
            float x = m.x + 8f, y = m.y + 6f, w = m.width - 16f;
            // ZOOM: a slider on a log scale (out and in feel even), the mouse wheel over the stage too.
            const float Min = 0.5f, Max = 2f;
            Ui.Label(new Rect(x, y, Lw, Row), "ZOOM", 10, CrtStyle.Body, TextAnchor.MiddleLeft, true);
            var track = new Rect(x + Lw, y + 4f, w - Lw - 38f, Row - 8f);
            if (Event.current.type == EventType.MouseDown && track.Contains(Event.current.mousePosition))
                showcaseZoomDrag = true;
            float lo = (float)System.Math.Log(Min), hi = (float)System.Math.Log(Max);
            float t = Mathf.Clamp01(((float)System.Math.Log(showcaseZoom) - lo) / (hi - lo));
            float nt = DkSlider(track, t);
            if (nt != t)
                showcaseZoom = (float)System.Math.Exp(lo + (hi - lo) * nt);
            Ui.Label(new Rect(track.xMax + 2f, y, 36f, Row), Mathf.RoundToInt(showcaseZoom * 100f) + "%", 10, CrtStyle.Gold, TextAnchor.MiddleRight, true);
            y += Row;
            // LIGHT: the hue strip and ROLE (back to the role's colour).
            Ui.Label(new Rect(x, y, Lw, Row), "LIGHT", 10, CrtStyle.Body, TextAnchor.MiddleLeft, true);
            DrawHuePanel(new Rect(x + Lw - 8f, y - 2f, w - Lw + 8f, Row + 4f), roleColor, false);
            y += Row + 4f;
            showcaseMute = !DkSwitch(new Rect(x, y, w, Row - 4f), !showcaseMute, "Sound");
            y += Row - 2f;
            showcaseIdle = DkSwitch(new Rect(x, y, w, Row - 4f), showcaseIdle, "Stand still");
        }

        /// The gear key's face: a ring with eight teeth.
        static void DrawGearGlyph(Rect r, Color c)
        {
            var o = r.center;
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                var at = o + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 6f;
                Ui.Fill(new Rect(at.x - 1.5f, at.y - 1.5f, 3f, 3f), c);
            }
            Ui.Dot(new Rect(o.x - 5f, o.y - 5f, 10f, 10f), c, true);
            Ui.Dot(new Rect(o.x - 2f, o.y - 2f, 4f, 4f), c);
        }

        /// A bound key in a few letters, for the strip's chips (LMB, RMB, ALT, Q...).
        static string ShortKey(KeyAction a)
        {
            var k = Keybinds.Get(a);
            switch (k)
            {
                case KeyCode.Mouse0: return "LMB";
                case KeyCode.Mouse1: return "RMB";
                case KeyCode.Mouse2: return "MMB";
                case KeyCode.LeftAlt: case KeyCode.RightAlt: return "ALT";
                case KeyCode.LeftShift: case KeyCode.RightShift: return "SHFT";
                case KeyCode.LeftControl: case KeyCode.RightControl: return "CTRL";
                case KeyCode.Space: return "SPC";
                case KeyCode.None: return "—";
            }
            string n = Keybinds.KeyName(k).ToUpperInvariant();
            return n.Length > 4 ? n.Substring(0, 4) : n;
        }
    }
}
