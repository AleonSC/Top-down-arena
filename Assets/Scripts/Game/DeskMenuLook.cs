using UnityEngine;

namespace Arena
{
    /// The pause menu, the lobby's Esc menu and their windows (Settings, How to play, the profile, Quit?) in the 3D desk's main menu
    /// look (DeskMenu.cs) while the 3D DESK switch is on: the menus' blue instead of the mode's grey, see-through bracket panels
    /// (`DeskPanelAlpha`) instead of the hologram glass, chrome titles, a SELECT PROGRAM heading, and the rows as the menu's slanted
    /// PROGRAMS keys (their glyphs `DlGlyph`, sliding out and lighting up under the pointer or the keys' highlight). Hooked into the
    /// drawer and window machinery (CrtWindows.cs: BeginDrawer, DrawerKey, BeginPanelAnim, OpenSectionPanel); preview `DESK=0` for
    /// the old look.
    public partial class ArenaApp
    {
        bool deskLook;          // set round the pause and lobby menus' drawing (MenuDrawer.cs, WindowAnim.cs)
        string cabHeading;      // the small heading over the drawer's keys (null: SELECT PROGRAM)

        /// Off: the pause and lobby menus always take the Game Mode screen's grey look in the mode's colour (owner Dec 2), whatever
        /// the 3D DESK switch says. (They took this desk look while it was on.)
        bool DeskLookWanted => false;

        static readonly Color DlNeon = new Color(0.32f, 0.78f, 1f), DlDeep = new Color(0.02f, 0.05f, 0.16f);

        /// Chrome text as the main menu's title: a stack of shadows going deep blue, the face pale blue, its top half near white.
        void DlChrome(Rect r, string text, int size, TextAnchor a = TextAnchor.MiddleLeft)
        {
            if (string.IsNullOrEmpty(text))
                return;
            float step = size / 72f;
            for (int k = 6; k >= 1; k--)
                Ui.Label(new Rect(r.x + k * 0.8f * step, r.y + k * step, r.width, r.height), text, size, Color.Lerp(CrtStyle.Ink, DlDeep, k / 6f), a, true);
            Ui.Label(r, text, size, new Color(0.55f, 0.8f, 1f), a, true);
            GUI.BeginGroup(new Rect(r.x, r.y, r.width, r.height * 0.5f + 2f));
            Ui.Label(new Rect(0f, 0f, r.width, r.height), text, size, new Color(0.9f, 0.96f, 1f), a, true);
            GUI.EndGroup();
        }

        /// A box of the desk look: the loadout's box see-through, the menu or arena showing behind.
        static void DlPanel(Rect r)
        {
            float was = LobbyKit.WashAlpha;
            LobbyKit.WashAlpha = DeskPanelAlpha;
            CrtKit.LoadoutBox(r);
            LobbyKit.WashAlpha = was;
        }

        /// The drawer's header in the desk look (inside the cabinet's group): the chrome title, its line in neon capitals, and the
        /// SELECT PROGRAM heading over the keys.
        void DlDrawerHeader(Rect hr, string title, string sub, bool tight, bool heading)
        {
            int size = tight ? 30 : 38;
            while (size > 18 && Ui.TextWidth(title, size, true) > hr.width - 70f)
                size--;
            DlChrome(new Rect(hr.x + 18f, hr.y + (tight ? 2f : 8f), hr.width - 36f, tight ? 44f : 52f), title, size);
            if (!string.IsNullOrEmpty(sub))
                Ui.Label(new Rect(hr.x + 20f, hr.y + (tight ? 48f : 62f), hr.width - 40f, 18f), sub, 11, DlNeon.WithAlpha(0.9f), TextAnchor.MiddleLeft, true);
            if (heading && cabScreen.y - hr.yMax >= 20f)
                DlHeading(hr.x, cabScreen.y - 18f, hr.width, cabHeading ?? "SELECT PROGRAM");
        }

        readonly float[] dlRowLit = new float[32];

        /// The glyph drawn for a row's pixel icon (DlGlyph's kinds), or -1 to draw the icon itself.
        static int DlGlyphFor(Texture2D icon)
        {
            if (icon == null)
                return -1;
            string[] names = { "ui_play", null, "ui_book", "ui_gear", "ui_power", "ui_help", "ui_back", "pulse", "nova", "crosshair", "ui_pencil" };
            for (int k = 0; k < names.Length; k++)
                if (names[k] != null && PixelArt.Get(names[k]) == icon)
                    return k;
            return -1;
        }

        /// A row of the drawer as one of the main menu's slanted PROGRAMS keys (drawn inside the cabinet's group, so its GL is moved
        /// by the drawer's place). The first row is gold when it is the Esc one (Resume, Lobby, Keep playing), as PLAY; the others light from the ink to the neon; danger rows red. True when clicked.
        bool DlDrawerKey(Rect r, int i, Texture2D icon, string name, string line, string key, string tag, Color? tagColor, bool on, bool danger)
        {
            float t = Time.unscaledTime;
            bool hover = GUI.enabled && r.Contains(Event.current.mousePosition);
            if (GUI.enabled)
                Ui.NoteHover(r);
            int slot = Mathf.Clamp(i, 0, dlRowLit.Length - 1);
            if (Event.current.type == EventType.Repaint)
            {
                float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
                bool want = on || hover;
                dlRowLit[slot] = FxCalm || dt <= 0f ? (want ? 1f : 0f) : Mathf.MoveTowards(dlRowLit[slot], want ? 1f : 0f, dt * (want ? 7f : 4f));
            }
            float l = dlRowLit[slot];
            l = l * l * (3f - 2f * l);
            float a = Ui.Alpha;
            Color acc = danger ? CrtStyle.Danger : i == 0 && key != null ? CrtStyle.Gold : Color.Lerp(CrtStyle.Ink, DlNeon, l);
            float sk = 14f;
            var k = new Rect(r.x + 12f + Mathf.Min(i, 5) * 5f + 12f * l, r.y, r.width - 50f, r.height);
            if (DlGl())
            {
                var o = new V2(DrawerSlide + CabX + 1f, CabY + 1f);  // the cabinet's inside, where GUI's groups put this row
                V2 pa = o + new V2(k.x + sk, k.y), pb = o + new V2(k.xMax + sk, k.y), pc = o + new V2(k.xMax - sk, k.yMax), pd = o + new V2(k.x - sk, k.yMax);
                if (l > 0.01f)
                {
                    SetColor(Rg(acc, 0.1f * l * a));
                    Quad(pa - new V2(6f, 6f), pb + new V2(6f, -6f), pc + new V2(6f, 6f), pd + new V2(-6f, 6f));
                }
                SetColor(Rg(acc, (0.05f + 0.22f * l) * a));
                Quad(pa, pb, pc, pd);
                if (l > 0.01f)  // the lit edge on its left
                {
                    SetColor(Rg(acc, 0.9f * l * a));
                    Quad(pa, new V2(pa.X + 4f + 8f * l, pa.Y), new V2(pd.X + 4f + 8f * l, pd.Y), pd);
                    float u = MathX.Fmod(t * 0.9f + i * 0.13f, 1.6f) - 0.3f;  // the shine sweeping across it
                    float x0 = Mathf.Lerp(pd.X, pc.X, Mathf.Clamp01(u)), x1 = Mathf.Lerp(pd.X, pc.X, Mathf.Clamp01(u + 0.12f));
                    if (x1 > x0 + 1f && !FxCalm)
                    {
                        SetColor(new Rgba(1f, 1f, 1f, 0.14f * l * a));
                        Quad(new V2(x0 + 2f * sk, pa.Y), new V2(x1 + 2f * sk, pa.Y), new V2(x1, pd.Y), new V2(x0, pd.Y));
                    }
                }
                var rim = Rg(acc, (0.35f + 0.65f * l) * a);
                float rw = 1.5f + 0.8f * l;
                DlLine(pa, pb, rw, rim); DlLine(pb, pc, rw, rim); DlLine(pc, pd, rw, rim); DlLine(pd, pa, rw, rim);
                int g = DlGlyphFor(icon);
                if (g >= 0)
                    DlGlyph(g, o + new V2(k.x + 30f, k.center.y), Mathf.Min(26f, k.height - 14f) + 4f * l, Rg(acc, (0.55f + 0.45f * l) * a), t);
                EndUiGl();
            }
            float isz = Mathf.Min(26f, k.height - 14f);
            if (icon != null && DlGlyphFor(icon) < 0)
                Ui.Icon(new Rect(k.x + 30f - isz / 2f, k.center.y - isz / 2f, isz, isz), icon, acc.WithAlpha(0.55f + 0.45f * l));
            float tx = k.x + (icon != null ? 58f : 22f), tw = k.xMax - tx - 8f;
            bool two = !string.IsNullOrEmpty(line), small = k.height < 50f;  // (a short row, the profile's: smaller texts)
            int ns = small ? 15 : 20, ds = small ? 9 : 10;
            float nh = ns + 6f, gap = small ? -1f : 1f, ny = two ? k.center.y - (nh + gap + ds + 4f) / 2f : k.y;
            Ui.Label(new Rect(tx, ny, tw, two ? nh : k.height), name, ns, Color.Lerp(acc.WithAlpha(0.8f), Color.white, l), TextAnchor.MiddleLeft, true);
            if (two)
                Ui.Label(new Rect(tx, ny + nh + gap, tw, ds + 4f), line, ds, acc.WithAlpha(0.5f + 0.45f * l), TextAnchor.MiddleLeft, true);
            Color tc = Color.Lerp(acc, Color.white, 0.4f * l);
            if (!string.IsNullOrEmpty(key))
            {
                string hk = key.ToUpperInvariant();
                float kw = Ui.TextWidth(hk, 11, true) + 8f;
                var kr = new Rect(k.xMax - 4f - kw, k.y + 8f, kw, 18f);
                CrtKit.Frame(kr, 1f, tc.WithAlpha(0.7f));
                Ui.Label(kr, hk, 11, tc, TextAnchor.MiddleCenter, true);
            }
            else if (!string.IsNullOrEmpty(tag))
                Ui.Label(new Rect(k.xMax - 120f, k.y, 112f, k.height), tag, 11, l > 0.5f ? tc : (tagColor ?? CabSoft), TextAnchor.MiddleRight, true);
            return Ui.HitArea(r);
        }

        /// A window's heading in the desk look: its chrome title, the line under it and a thin rule.
        void DlWindowHeader(float x, float y, float w, string title, string sub)
        {
            DlChrome(new Rect(x, y + 12f, w - 90f, 44f), title, 30);
            if (!string.IsNullOrEmpty(sub))
                Ui.Label(new Rect(x + 2f, y + 56f, w - 4f, 34f), sub, 13, CabSoft, TextAnchor.UpperLeft, false, true);
            Ui.Fill(new Rect(x, y + 90f, w, 1f), CrtStyle.Ink.WithAlpha(0.3f));
        }
    }
}
