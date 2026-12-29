using UnityEngine;

namespace Arena
{
    /// The CRT look for the developer tools and the chat box (F1 menu and its tabs, the balance report, chat): drop-ins for the old
    /// IMGUI widgets (`Ui.Panel`, `Button`, `Toggle`, `Choice`, `Field`, `Pill`, `Fancy`), drawn with the CRT key and box pieces
    /// (`CrtKit`, `CrtStyle`) so they follow the chosen phosphor and Reduced effects. A tint passed to `DkKey` picks the accent:
    /// the old Danger tint means red, GoldButton gold, Neutral / Primary the phosphor.
    public partial class ArenaApp
    {
        /// The big dark box of a tool window: the loadout box (navy, thin rim, bracket corners).
        static void DkPanel(Rect r) => CrtKit.LoadoutBox(r);

        /// A recessed area inside a box (a list, a tile, a status card): a faint tint and a thin dim rim.
        static void DkSub(Rect r, Color? tint = null)
        {
            var ink = CrtStyle.Ink;
            Color c = tint ?? new Color(0f, 0f, 0f, 0.28f);
            Ui.Fill(r, c);
            CrtKit.Frame(r, 1f, ink.WithAlpha(0.18f));
        }

        /// A heading in glowing phosphor text.
        void DkTitle(Rect r, string s, int size, Color? c = null, TextAnchor a = TextAnchor.MiddleLeft) =>
            CrtUi.Text(r, s, size, c ?? CrtStyle.Ink, a, true, FxCalm);

        /// The one CRT key (soft digital key) every screen uses. Returns true when pressed.
        /// on: lit as the chosen one. calm: Reduced effects (FxCalm). The face fits the text (shrinks to minSize, wraps when
        /// the key is tall enough, then cuts); an icon sits beside it (or above it, `stack`), `sub` adds a small second line,
        /// `lamp` a lamp before the text (lampLit). rawSize: size is the drawn size, not scaled by CrtStyle.KeyScale. States: `locked` dim and dashed (can't be used yet), enabled = false shown
        /// as it is but never hot (a guest viewing the host's pick), `isStatic` a plain label in a key's shape, `quiet` dashed
        /// until hovered. danger: red; accent: any other colour.
        public static bool DkKey(Rect r, string text, bool on, bool calm, Texture2D icon = null, bool stack = false, bool colorIcon = false,
            int size = 18, int minSize = 11, bool danger = false, bool enabled = true, Color? accent = null, string sub = null, bool locked = false,
            bool quiet = false, bool isStatic = false, bool lamp = false, bool lampLit = true, bool rawSize = false)
        {
            if (!rawSize)  // (sizes are scaled by CrtStyle.KeyScale unless given as drawn: the old DkKey and SoftKey sizes)
            {
                size = CrtKit.Sz(size);
                minSize = Mathf.Min(size, CrtKit.Sz(minSize));
            }
            int lampKind = lamp ? (lampLit ? 1 : 2) : 0;
            if (locked)
            {
                var d = CrtStyle.Dim;
                Ui.Fill(r, d.WithAlpha(CrtStyle.KeyWaitTint * CrtKit.FillFade));
                CrtKit.Dashed(r, 1f, d.WithAlpha(CrtStyle.KeyWaitDash));  // faded: nothing to press yet
                LobbyKit.KeyFace(r, text, icon, stack, colorIcon, size, minSize, d.WithAlpha(CrtStyle.KeyWaitText), false, calm, sub, true, lampKind);
                return false;
            }
            bool live = enabled && !isStatic;
            bool hover = live && GUI.enabled && r.Contains(Event.current.mousePosition);
            if (live)
                Ui.NoteHover(r);
            Color c = CrtStyle.KeyColor(accent, danger), tc;
            if (isStatic)
            {
                Ui.Fill(r, c.WithAlpha(CrtStyle.KeyStaticTint));
                CrtKit.Frame(r, 1f, c.WithAlpha(CrtStyle.KeyStaticRim));
                tc = CrtKit.SoftText(c, false);
            }
            else if (quiet && !hover && !on)
            {
                Ui.Fill(r, c.WithAlpha(CrtStyle.KeyQuietTint));
                CrtKit.Dashed(r, CrtStyle.KeyQuietDashW, c.WithAlpha(CrtStyle.KeyQuietDash));
                tc = c.WithAlpha(CrtStyle.KeyQuietText);
            }
            else
            {
                CrtKit.SoftBox(r, c, on, hover, false);  // a faint tint and a thin outline; the chosen key gets an underline glow, not a solid fill
                tc = CrtKit.SoftText(c, hover || on);
            }
            LobbyKit.KeyFace(r, text, icon, stack, colorIcon, size, minSize, tc, false, calm, sub, false, lampKind);
            return live && Ui.HitArea(r);
        }

        /// A tool key (dev tools and editors): sized for their rows, locked while GUI.enabled is off. The plain key is the
        /// phosphor; DkDangerKey red, DkGoldKey gold, DkTintKey any accent colour (a class's, a rarity's).
        bool DkToolKey(Rect r, string text, bool sel, int size, bool danger, Color? accent) =>
            DkKey(r, text, sel, FxCalm, size: Mathf.Max(10, size), minSize: 9, danger: danger, accent: accent, locked: !GUI.enabled, rawSize: true);

        bool DkKey(Rect r, string text, bool sel = false, int size = 13) => DkToolKey(r, text, sel, size, false, null);
        bool DkDangerKey(Rect r, string text, bool sel = false, int size = 13) => DkToolKey(r, text, sel, size, true, null);
        bool DkGoldKey(Rect r, string text, bool sel = false, int size = 13) => DkToolKey(r, text, sel, size, false, CrtStyle.Gold);
        bool DkTintKey(Rect r, string text, Color? accent, bool sel = false, int size = 13) => DkToolKey(r, text, sel, size, false, accent);

        /// A key that's lit while chosen, in an accent colour (null: the phosphor).
        bool DkChoice(Rect r, string text, bool selected, Color? accent) => DkTintKey(r, text, accent, selected, 13);

        static GUIStyle crtThumb;

        /// A phosphor slider (the lobby's Difficulty tab): a thin ink track, filled to the value, with a square block for the thumb
        /// (inverse video while dragged or hovered). r should be 18 px tall. Same input as Slider.
        static float DkSlider(Rect r, float value)
        {
            if (crtThumb == null)
                crtThumb = new GUIStyle { fixedWidth = 10f, fixedHeight = 18f };  // no background: drawn below
            float v = GUI.HorizontalSlider(r, value, 0f, 1f, Ui.SliderTrack, crtThumb);
            DkSliderDraw(r, v, true);
            return v;
        }

        /// The same look, read-only (guests).
        static void DkSliderDraw(Rect r, float value, bool live)
        {
            var ink = CrtStyle.Ink;
            var bar = new Rect(r.x, r.y + r.height / 2f - 2f, r.width, 4f);
            Ui.Fill(bar, ink.WithAlpha(0.16f));
            float tx = r.x + (r.width - 10f) * Mathf.Clamp01(value);
            Ui.Fill(new Rect(bar.x, bar.y, tx - bar.x + 5f, bar.height), live ? ink : ink.WithAlpha(0.55f));
            var th = new Rect(tx, r.y + 1f, 10f, r.height - 2f);
            bool hot = live && th.Contains(Event.current.mousePosition);
            Ui.Fill(th, hot ? Color.Lerp(ink, Color.white, 0.5f) : ink);
            Ui.Fill(new Rect(th.x + 3f, th.y + 3f, 4f, th.height - 6f), CrtStyle.Bg);
        }

        /// A small section heading in a tool panel: the title in the phosphor and a dim rule under it.
        void DkHeading(float x, float y, float w, string text)
        {
            DkTitle(new Rect(x, y, w, 20f), text.ToUpperInvariant(), 12);
            Ui.Fill(new Rect(x, y + 21f, w, 1f), CrtStyle.Dim.WithAlpha(0.6f));
        }

        /// The one ON / OFF toggle: a key that lights up with a tick when on. dim: greyed (what it changes needs another
        /// setting on), still clickable. Returns true when clicked.
        /// text: its words in place of ON / OFF (a named chip: SHUFFLE, YOU, ...).
        public static bool DkToggle(Rect r, bool on, bool calm, int size = 13, bool dim = false, Color? accent = null, bool enabled = true, string text = null)
            => DkKey(r, text ?? (on ? "ON" : "OFF"), on, calm, on && !dim ? PixelArt.Get("ui_check") : null, size: size, minSize: Mathf.Min(size, 9),
                enabled: enabled, accent: dim ? CrtStyle.Dim : accent, rawSize: true);

        /// A switch row: its label, and the ON / OFF toggle at the right; the whole row is the hit area. Returns the new value.
        bool DkSwitch(Rect r, bool value, string text)
        {
            bool locked = !GUI.enabled;
            bool hover = !locked && r.Contains(Event.current.mousePosition);
            Ui.NoteHover(r);
            float kh = Mathf.Min(r.height, 22f), kw = 52f;  // (its ON beside the check)
            DkToggle(new Rect(r.xMax - kw, r.center.y - kh / 2f, kw, kh), value, FxCalm, 10, locked, enabled: false);
            Color tc = locked ? CrtStyle.Dim : hover ? Color.white : CrtStyle.Body;
            Ui.Label(new Rect(r.x, r.y, r.width - kw - 6f, r.height), text, 13, tc, TextAnchor.MiddleLeft);
            return !locked && Ui.HitArea(r) ? !value : value;
        }

        /// A text field: a dark well with a thin phosphor rim (brighter while it has focus).
        string DkField(Rect r, string value, int maxLength, int size = 13)
        {
            var ink = CrtStyle.Ink;
            Ui.Fill(r, new Color(0f, 0f, 0f, 0.35f));
            bool focus = r.Contains(Event.current.mousePosition);
            CrtKit.Frame(r, 1f, ink.WithAlpha(focus ? 0.8f : 0.35f));
            return Ui.BareField(new Rect(r.x + 6f, r.y, r.width - 12f, r.height), value, maxLength, size);
        }

        /// A titled card for a tool's content: a faint box with a phosphor-lit left edge, a title and a small line. Returns the y to
        /// draw its contents at.
        float DkCard(Rect r, string title, string blurb, Color accent)
        {
            var ink = CrtStyle.Ink;
            Ui.Fill(r, accent.WithAlpha(0.05f));
            CrtKit.Frame(r, 1f, ink.WithAlpha(0.22f));
            Ui.Fill(new Rect(r.x, r.y + 8f, 3f, 26f), accent);
            DkTitle(new Rect(r.x + 16f, r.y + 8f, r.width - 32f, 22f), title.ToUpperInvariant(), 14, accent);
            if (blurb.Length > 0)
                Ui.Label(new Rect(r.x + 16f, r.y + 30f, r.width - 32f, 18f), blurb, 11, CrtStyle.Desc);
            return r.y + (blurb.Length > 0 ? 56f : 40f);
        }

        /// A card backing: a faint tint of the colour and a thin rim in it (`strength` 0..1 brightens the rim). The CRT look of the old Ui.Card.
        static void DkBox(Rect r, Color accent, float strength)
        {
            strength = Mathf.Clamp01(strength);
            Ui.Fill(r, accent.WithAlpha(0.05f + 0.08f * strength));
            CrtKit.Frame(r, strength > 0.6f ? 2f : 1f, accent.WithAlpha(0.3f + 0.6f * strength));
        }

        /// A translucent in-run panel (player tiles, boss bars, banners): the screen colour at ~88%, a thin rim in the accent (or the phosphor).
        static void DkHud(Rect r, Color? accent = null)
        {
            var ink = CrtStyle.Ink;
            Ui.Fill(r, CrtStyle.Bg.WithAlpha(0.88f));
            Color c = accent ?? ink;
            CrtKit.Frame(r, 1f, c.WithAlpha(accent.HasValue ? 0.7f : 0.28f));
        }

        /// A thin CRT meter: a faint track and a lit fill (a progress or health bar).
        static void DkBar(Rect r, float frac, Color fill, Color? track = null)
        {
            var ink = CrtStyle.Ink;
            Ui.Fill(r, track ?? ink.WithAlpha(0.14f));
            Ui.Fill(new Rect(r.x, r.y, r.width * Mathf.Clamp01(frac), r.height), fill);
        }

        const float DkDropRowH = 26f;

        /// A dropdown's closed field: the value, a divider and a caret (up while its list is open). Returns true when clicked.
        static bool DkDrop(Rect r, string value, bool open, bool calm)
        {
            var ink = CrtStyle.Ink;
            bool hot = GUI.enabled && !Ui.NoHit && r.Contains(Event.current.mousePosition);
            Ui.Fill(r, new Color(0f, 0f, 0f, 0.38f));
            Ui.Fill(r, ink.WithAlpha(open ? 0.14f : hot ? 0.09f : 0.04f));
            CrtKit.Frame(r, open ? 2f : 1f, open ? Color.white : ink.WithAlpha(hot ? 0.8f : 0.45f));
            if (open && !calm)
                Ui.NeonRim(r, ink, 0.5f);
            int size = 14;
            while (size > 10 && Ui.TextWidth(value, size, true) > r.width - 54f)
                size--;
            Ui.Label(new Rect(r.x + 12f, r.y, r.width - 48f, r.height), value, size, Color.white, TextAnchor.MiddleLeft, true);
            Ui.Fill(new Rect(r.xMax - 30f, r.y + 6f, 1f, r.height - 12f), ink.WithAlpha(0.35f));
            DkCaret(r.xMax - 15f, r.y + r.height / 2f, open, open || hot ? Color.white : ink);
            return Ui.HitArea(r);
        }

        const float DkPickCaretW = 36f;

        /// A tall dropdown box: its small caption over the value, an icon before them, a divider and a caret, in colour `c`. `keyW` leaves
        /// room before the divider for a key of the caller's own. Returns true when clicked (not on that key).
        static bool DkPick(Rect r, string caption, string value, Texture2D icon, Color c, bool open, bool calm, float keyW = 0f)
        {
            bool hot = GUI.enabled && !Ui.NoHit && r.Contains(Event.current.mousePosition);
            Ui.Fill(r, CrtStyle.Bg.WithAlpha(0.55f));
            Ui.Fill(r, c.WithAlpha(open ? 0.2f : hot ? 0.16f : 0.09f));
            CrtKit.Frame(r, open ? 2f : 1f, open ? Color.Lerp(c, Color.white, 0.45f) : c.WithAlpha(hot ? 0.95f : 0.6f));
            if (open && !calm)
                Ui.NeonRim(r, c, 0.5f);
            float tx = r.x + 16f, end = r.xMax - DkPickCaretW - keyW;
            if (icon != null)
            {
                Ui.Icon(new Rect(tx, Mathf.Round(r.center.y - 12f), 24f, 24f), icon);
                tx += 34f;
            }
            Ui.Label(new Rect(tx, r.y + 6f, end - tx - 6f, 14f), caption, 11, Color.Lerp(c, CrtStyle.Dim, 0.35f), TextAnchor.MiddleLeft, true);
            LobbyKit.Fit(new Rect(tx, r.y + 19f, end - tx - 6f, 24f), value, 17, 11, Color.white, TextAnchor.MiddleLeft, calm, false);
            if (keyW <= 0f)
                Ui.Fill(new Rect(end, r.y + 7f, 1f, r.height - 14f), c.WithAlpha(0.35f));
            DkCaret(r.xMax - 18f, r.y + r.height / 2f, open, open || hot ? Color.white : Color.Lerp(c, Color.white, 0.3f));
            if (keyW <= 0f)
                return Ui.HitArea(r);
            bool left = Ui.HitArea(new Rect(r.x, r.y, end - r.x, r.height));
            return Ui.HitArea(new Rect(r.xMax - DkPickCaretW, r.y, DkPickCaretW, r.height)) || left;
        }

        /// A small pixel-step triangle pointing down (or up).
        static void DkCaret(float cx, float cy, bool up, Color c)
        {
            for (int i = 0; i < 4; i++)
            {
                float w = 9f - i * 2f;
                Ui.Fill(new Rect(cx - w / 2f, up ? cy + 2f - i * 1.5f : cy - 2f + i * 1.5f, w, 1.5f), c);
            }
        }

        /// Where a dropdown's open list goes: just above (up) or below its field, a row per item.
        static Rect DkDropListRect(Rect field, int count, bool up, float rowH = DkDropRowH)
        {
            float h = count * rowH + 8f;
            return new Rect(field.x, up ? field.y - h - 4f : field.yMax + 4f, field.width, h);
        }

        /// An open dropdown's click, taken before anything under its list sees it: the row picked (a locked one is ignored), -2 for
        /// a click elsewhere (close it), -1 for none. Call it before drawing the screen; draw the list (DkDropList) last.
        static int DkDropClick(Rect field, int count, bool up, bool[] locked = null, float rowH = DkDropRowH)
        {
            var e = Event.current;
            if (e.type != EventType.MouseDown || Ui.NoHit)
                return -1;
            e.Use();
            int i = DkDropRowAt(field, count, up, rowH);
            if (i < 0)
                return -2;
            return locked != null && locked[i] ? -1 : i;
        }

        /// The row of an open list under the mouse (-1: it's off the list).
        static int DkDropRowAt(Rect field, int count, bool up, float rowH = DkDropRowH)
        {
            var lr = DkDropListRect(field, count, up, rowH);
            var m = Event.current.mousePosition;
            return lr.Contains(m) ? Mathf.Clamp((int)((m.y - lr.y - 4f) / rowH), 0, count - 1) : -1;
        }

        /// An open dropdown's list over everything: the chosen row lit with a bar and a tick, the hovered row lifted, locked rows dim
        /// with a lock. `icons` and `tints` (a colour a row) are optional.
        static void DkDropList(Rect field, string[] items, int sel, bool up, bool[] locked = null, Texture2D[] icons = null, Color[] tints = null, float rowH = DkDropRowH)
        {
            var ink = CrtStyle.Ink;
            var r = DkDropListRect(field, items.Length, up, rowH);
            var m = Event.current.mousePosition;
            Ui.Fill(new Rect(r.x + 4f, r.y + 6f, r.width, r.height), new Color(0f, 0f, 0f, 0.5f));  // its shadow
            Ui.Fill(r, CrtStyle.Bg);
            CrtKit.Frame(r, 1f, ink.WithAlpha(0.8f));
            for (int i = 0; i < items.Length; i++)
            {
                var row = new Rect(r.x + 4f, r.y + 4f + i * rowH, r.width - 8f, rowH);
                bool off = locked != null && locked[i], on = i == sel, hot = !off && !Ui.NoHit && row.Contains(m);
                Color c = tints != null ? tints[i] : ink;
                if (on || hot)
                    Ui.Fill(row, c.WithAlpha(on ? 0.22f : 0.1f));
                if (on)
                    Ui.Fill(new Rect(row.x, row.y + 4f, 3f, row.height - 8f), Color.white);
                if (!off)
                    Ui.NoteHover(row);
                float tx = row.x + 12f;
                if (icons != null)
                {
                    Ui.Icon(new Rect(tx, Mathf.Round(row.center.y - 10f), 20f, 20f), icons[i], off ? 0.35f : 1f);
                    tx += 30f;
                }
                Ui.Label(new Rect(tx, row.y, row.xMax - 28f - tx, row.height), items[i], rowH > DkDropRowH ? 14 : 13, off ? CrtStyle.Dim : on || hot ? Color.white : c, TextAnchor.MiddleLeft, true);
                if (off || on)
                    Ui.Icon(new Rect(row.xMax - 22f, Mathf.Round(row.center.y - 7f), 14f, 14f), PixelArt.Get(off ? "ui_lock" : "ui_check"), off ? CrtStyle.Dim : Color.white);
            }
        }

        /// A small outlined tag (the old Badge).
        /// The one tag/chip: a faint fill and a rim in its colour, the text centred (inverse: a solid fill, dark text).
        static void DkTag(Rect r, string text, Color c, int size = 11, bool inverse = false)
        {
            Ui.Fill(r, inverse ? c : c.WithAlpha(0.1f));
            CrtKit.Frame(r, 1f, inverse ? c : c.WithAlpha(0.7f));
            Ui.Label(r, text, size, inverse ? CrtStyle.Bg : CrtKit.SoftText(c, true), TextAnchor.MiddleCenter, true);
        }

        /// A tag in set colours (the lobby's YOU, HOST and READY tags): its fill, its text and an optional rim.
        static void DkTag(Rect r, string text, Color fill, Color ink, Color? rim, int size = 10)
        {
            Ui.Fill(r, fill);
            if (rim.HasValue)
                CrtKit.Frame(r, 1f, rim.Value);
            Ui.Label(r, text, size, ink, TextAnchor.MiddleCenter, true);
        }

        /// Where a tag sized to its text sits with its right edge at xRight, centred on cy.
        static Rect DkTagAt(float xRight, float cy, string text, int size, float h)
        {
            float w = Ui.TextWidth(text, size, true) + 10f;
            return new Rect(xRight - w, cy - h / 2f, w, h);
        }
    }
}
