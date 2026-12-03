using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// A small IMGUI toolkit for the menus: rounded panels, tinted buttons, fields,
    /// sliders and checkboxes. Textures are generated in code, so there are no image
    /// files. Call Init() from OnGUI before using anything else.
    public static partial class Ui  // partial: tolerates a stale file from older versions (e.g. ButtonStyles.cs)
    {
        static bool inited;
        static GUIStyle bareField, label, track, hudRim, pill;
        static GUIStyle cardRim;  // choice cards' rim
        static GUIStyle capsule, capsuleRim;      // fully rounded pills (the menu's tip chip)
        static GUIStyle glowStyle;               // a soft glow that falls off over GlowSpread px (Glow)
        static Texture2D dotFill, dotRing;       // true circles (Dot): the 9-sliced capsule collapses when it's small
        public const float GlowSpread = 34f;

        // --- Menu fonts (Assets/Resources/Fonts, the fonts of the CRT mockups) ------------------------------------------
        // Rajdhani for the text of the menus, VT323 for the big screen titles, Permanent Marker for the names on the profile disks. The HUD keeps Unity's default font: the game
        // turns MenuFont on for the menu screens and the pause menu only (ArenaApp.OnGUI). Missing files: the default font.

        /// True while a menu is drawn: Label, TextWidth and TextHeight use Rajdhani (a little bigger, it runs small).
        public static bool MenuFont;
        /// True for a moment while a big screen title is drawn (CrtUi.Title): VT323, at the size asked for.
        public static bool CrtFont;
        /// True for a moment while handwriting is drawn (the names on the profile disks): Permanent Marker, at the size asked for.
        public static bool HandFont;
        const float MenuFontScale = 1.08f;
        /// Which font text measures in right now (for caches of measured text, such as LobbyKit.Truncate).
        public static int FontKey => (HandFont ? 4 : 0) | (CrtFont ? 2 : 0) | (MenuFont ? 1 : 0);
        static Font fontMedium, fontBold, fontCrt, fontHand;
        static bool fontsLoaded;

        static void LoadFonts()
        {
            if (fontsLoaded)
                return;
            fontsLoaded = true;
            fontMedium = Resources.Load<Font>("Fonts/Rajdhani-Medium");
            fontBold = Resources.Load<Font>("Fonts/Rajdhani-Bold");
            fontCrt = Resources.Load<Font>("Fonts/VT323-Regular");
            fontHand = Resources.Load<Font>("Fonts/PermanentMarker-Regular");
        }

        /// Set a label style's font and size for this text. (Bold is the Bold file, not a faked bold.)
        static void UseFont(GUIStyle st, int size, bool bold)
        {
            LoadFonts();
            if (HandFont && fontHand != null)
            {
                st.font = fontHand;
                st.fontSize = size;
                st.fontStyle = FontStyle.Normal;
            }
            else if (CrtFont && fontCrt != null)
            {
                st.font = fontCrt;
                st.fontSize = size;
                st.fontStyle = FontStyle.Normal;
            }
            else if (MenuFont && fontMedium != null)
            {
                st.font = bold && fontBold != null ? fontBold : fontMedium;
                st.fontSize = Mathf.RoundToInt(size * MenuFontScale);
                st.fontStyle = FontStyle.Normal;
            }
            else
            {
                st.font = null;
                st.fontSize = size;
                st.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            }
        }

        public static void Init()
        {
            if (inited)
                return;
            inited = true;
            hudRim = Style(Rounded(9, new Color(1f, 1f, 1f, 0f), new Color(1f, 1f, 1f, 0f), Color.white, 2.5f), 9);
            pill = Style(Rounded(4, Color.white, new Color(0.86f, 0.86f, 0.9f), new Color(1f, 1f, 1f, 0f), 0f), 4);

            // Choice cards: a dark card with a slate rim; the selected one is washed with its colour from the top.
            cardRim = Style(Rounded(10, new Color(1f, 1f, 1f, 0f), new Color(1f, 1f, 1f, 0f), Color.white, 1.5f), 10);
            capsule = Style(Rounded(15, Color.white, Color.white, new Color(1f, 1f, 1f, 0f), 0f), 15);
            capsuleRim = Style(Rounded(15, new Color(1f, 1f, 1f, 0f), new Color(1f, 1f, 1f, 0f), Color.white, 1.2f), 15);
            glowStyle = new GUIStyle();
            glowStyle.normal.background = GlowTexture();
            glowStyle.border = new RectOffset(36, 36, 36, 36);
            dotFill = Circle(32, Color.white, Color.white);
            dotRing = RingTexture(48, 3.2f);

            // A field with no box of its own, for text typed straight onto a card (your name on the menu's name card).
            bareField = new GUIStyle();
            bareField.focused.background = Rounded(4, new Color(1f, 1f, 1f, 0.08f), new Color(1f, 1f, 1f, 0.08f), new Color(0.42f, 0.6f, 1f, 0.6f), 1f);
            bareField.border = new RectOffset(6, 6, 6, 6);
            bareField.fontSize = 19;
            bareField.fontStyle = FontStyle.Bold;
            bareField.alignment = TextAnchor.MiddleLeft;
            bareField.padding = new RectOffset(4, 4, 0, 0);
            bareField.normal.textColor = bareField.focused.textColor = bareField.hover.textColor = Color.white;

            label = new GUIStyle(GUI.skin.label) { richText = false };

            track = new GUIStyle();  // the track itself is drawn by DkSlider (DevKit.cs)

        }

        /// The invisible track style DevKit's DkSlider hands to GUI.HorizontalSlider.
        public static GUIStyle SliderTrack => track;

        // --- Drawing ------------------------------------------------------------


        public static void Label(Rect r, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleLeft, bool bold = false, bool wrap = false)
        {
            UseFont(label, size, bold);
            label.alignment = align;
            label.wordWrap = wrap;
            // Every state gets the same color: the default skin's hover color would otherwise light up
            // the dark shadow copy under titles when the mouse is over them (it looked like doubled text).
            label.normal.textColor = label.hover.textColor = label.active.textColor = label.focused.textColor = color;
            GUI.Label(r, Shown(r, text), label);
        }

        /// The label style's left padding (a Label's text starts this far in from its rect).
        public static float LabelPadLeft => label.padding != null ? label.padding.left : 0f;

        static readonly GUIContent measure = new GUIContent();  // reused by TextWidth/TextHeight (called many times a frame)

        /// How wide a label of this text would be.
        public static float TextWidth(string text, int size, bool bold = false)
        {
            UseFont(label, size, bold);
            label.wordWrap = false;
            measure.text = text;
            return label.CalcSize(measure).x;
        }

        /// How tall a word-wrapped label of this text would be at this width.
        public static float TextHeight(string text, int size, float width, bool bold = false)
        {
            UseFont(label, size, bold);
            label.wordWrap = true;
            measure.text = text;
            return label.CalcHeight(measure, width);
        }

        /// Big text with a soft drop shadow.
        public static void Title(Rect r, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter)
        {
            Label(new Rect(r.x + 3f, r.y + 4f, r.width, r.height), text, size, new Color(0f, 0f, 0f, 0.55f), align, true);
            Label(r, text, size, color, align, true);
        }

        /// Multiplies the alpha of everything drawn (the HUD fading in and out). Drawing that sets GUI.color itself
        /// goes through Faded, so it fades too; everything else is tinted by GUI.color, which the HUD sets as well.
        public static float Alpha = 1f;

        public static Color Faded(Color c) => c.ScaleAlpha(Alpha);

        public static void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = Faded(c);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        // --- Hover and click sounds ---------------------------------------------
        // Every button, card and click area reports itself while the mouse is over it (on Repaint). The last
        // one drawn is the one on top; ArenaApp plays a soft tick when that changes from one frame to the next.

        static Rect hoverNow, hoverLast;
        static bool hoverFound, hoverHadLast;

        /// An invisible click area over something drawn by hand (cards, tabs, swatches). Counts for the hover sound.
        /// Set while a screen is drawn for show only (the CRT moves between screens): it must not take a click or light a hover.
        public static bool NoHit;

        public static bool HitArea(Rect r)
        {
            if (NoHit)
                return false;
            NoteHover(r);
            // Not GUI.Button: that matches the press and the release by a control id counted in draw order, and a screen whose
            // controls change between two events (a fast second click, a layout that just changed) loses the click. This keeps
            // where the press landed (in screen space) and clicks the area that holds both the press and the release.
            var e = Event.current;
            bool clicked = false;
            if (GUI.enabled && e.button == 0)
            {
                if (e.type == EventType.MouseDown && r.Contains(e.mousePosition))
                {
                    pressPoint = GUIUtility.GUIToScreenPoint(e.mousePosition);
                    pressed = true;
                    e.Use();
                }
                else if (e.type == EventType.MouseUp && pressed && r.Contains(e.mousePosition))
                {
                    var o = GUIUtility.GUIToScreenPoint(new Vector2(r.x, r.y));
                    var far = GUIUtility.GUIToScreenPoint(new Vector2(r.xMax, r.yMax));
                    if (pressPoint.x >= Mathf.Min(o.x, far.x) && pressPoint.x <= Mathf.Max(o.x, far.x) && pressPoint.y >= Mathf.Min(o.y, far.y) && pressPoint.y <= Mathf.Max(o.y, far.y))
                    {
                        pressed = false;
                        clicked = true;
                        e.Use();
                    }
                }
            }
            clickedThisEvent |= clicked;
            return clicked;
        }

        static bool pressed;
        static Vector2 pressPoint;

        /// Forget the press: called when any mouse press arrives, so a press that some other control took can't be turned into a click by the next release.
        public static void ForgetPress() { pressed = false; }

        static bool clickedThisEvent;

        /// True once after a button, toggle or click area was clicked (ArenaApp plays the click sound).
        public static bool TakeClick()
        {
            bool c = clickedThisEvent;
            clickedThisEvent = false;
            return c;
        }

        public static void NoteHover(Rect r)
        {
            if (Event.current.type != EventType.Repaint || !GUI.enabled || !r.Contains(Event.current.mousePosition))
                return;
            var p = GUIUtility.GUIToScreenPoint(new Vector2(r.x, r.y));  // screen space, so rects inside groups compare fairly
            hoverNow = new Rect(p.x, p.y, r.width, r.height);
            hoverFound = true;
        }

        public static void BeginHoverFrame()
        {
            if (Event.current.type == EventType.Repaint)
                hoverFound = false;
        }

        /// At the end of a Repaint: true when the mouse has just moved onto a different button.
        public static bool EndHoverFrame()
        {
            if (Event.current.type != EventType.Repaint)
                return false;
            bool entered = hoverFound && (!hoverHadLast || Mathf.Abs(hoverNow.x - hoverLast.x) > 1f || Mathf.Abs(hoverNow.y - hoverLast.y) > 1f
                || Mathf.Abs(hoverNow.width - hoverLast.width) > 1f || Mathf.Abs(hoverNow.height - hoverLast.height) > 1f);
            hoverHadLast = hoverFound;
            hoverLast = hoverNow;
            return entered;
        }


        /// A text field with no box: the text sits on whatever is behind it (a faint box shows while typing).
        public static string BareField(Rect r, string value, int maxLength, int size)
        {
            bareField.fontSize = size;
            return GUI.TextField(r, value, maxLength, bareField);
        }

        // --- In-match HUD pieces ------------------------------------------------

        /// Just a HUD panel's rim, in a colour (an ability tile flashing; HudTiles.cs).
        public static void HudRim(Rect r, Color c)
        {
            var old = GUI.backgroundColor;
            GUI.backgroundColor = c;
            GUI.Box(r, GUIContent.none, hudRim);
            GUI.backgroundColor = old;
        }

        /// A pixel-art icon, scaled up with crisp pixels.
        public static void Icon(Rect r, Texture2D tex, float alpha = 1f)
        {
            if (tex == null)
                return;
            var old = GUI.color;
            GUI.color = Faded(new Color(1f, 1f, 1f, alpha));
            GUI.DrawTexture(r, tex);
            GUI.color = old;
        }

        /// A pixel-art icon tinted a colour (white icons take the colour exactly).
        public static void Icon(Rect r, Texture2D tex, Color tint)
        {
            if (tex == null)
                return;
            var old = GUI.color;
            GUI.color = Faded(tint);
            GUI.DrawTexture(r, tex);
            GUI.color = old;
        }

        /// A rounded rectangle in one color (tints a near-white texture, so the top is a bit lighter).
        /// A fully rounded pill (ends are half circles, up to 30 px tall) in a colour, with an optional rim.
        public static void Capsule(Rect r, Color fill, Color? rimColor = null)
        {
            if (r.width <= 0f || r.height <= 0f)
                return;
            var old = GUI.backgroundColor;
            GUI.backgroundColor = fill;
            GUI.Box(r, GUIContent.none, capsule);
            if (rimColor.HasValue)
            {
                GUI.backgroundColor = rimColor.Value;
                GUI.Box(r, GUIContent.none, capsuleRim);
            }
            GUI.backgroundColor = old;
        }

        static Texture2D radialTex;

        /// A round glow filling the rect (an ellipse if it is not square): colour c at its centre, its alpha falling off smoothly to
        /// nothing at the rect's edge. One soft texture instead of stacked boxes. Draw it inside a GUI group to clip it.
        public static void RadialGlow(Rect r, Color c)
        {
            if (c.a <= 0.003f)
                return;
            if (radialTex == null)
                radialTex = RadialTexture();
            var old = GUI.color;
            GUI.color = c.ScaleAlpha(Alpha);
            GUI.DrawTexture(r, radialTex);
            GUI.color = old;
        }

        /// 128 px, white, alpha 1 in the middle falling to 0 at the edge (a straight ramp).
        static Texture2D RadialTexture()
        {
            const int size = 128;
            var tex = NewTexture(size);
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - size / 2f) / (size / 2f), dy = (y + 0.5f - size / 2f) / (size / 2f);
                    float d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                    float f = 1f - d;
                    px[y * size + x] = new Color(1f, 1f, 1f, f);  // a straight ramp, like a CSS radial gradient
                }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        /// A soft glow round a rect: colour c, strength 0..1 at the rect's edge, falling off smoothly over GlowSpread px.
        /// Draw it before the thing it surrounds (the rect itself is solid, so that covers it).
        public static void Glow(Rect r, Color c, float strength)
        {
            if (strength <= 0.01f)
                return;
            var old = GUI.backgroundColor;
            GUI.backgroundColor = c.WithAlpha(Mathf.Clamp01(strength) * Alpha);
            GUI.Box(new Rect(r.x - GlowSpread, r.y - GlowSpread, r.width + GlowSpread * 2f, r.height + GlowSpread * 2f), GUIContent.none, glowStyle);
            GUI.backgroundColor = old;
        }

        /// A neon tube round a rect: a 2 px line in colour c with a whiter core, and a halo fading out 7 px either side
        /// of it (stronger outside). strength 0..1 scales it all. Draw it after the thing it outlines.
        public static void NeonRim(Rect r, Color c, float strength)
        {
            float a = Mathf.Clamp01(strength);
            if (a <= 0.01f)
                return;
            for (int k = 7; k >= 1; k--)
            {
                float f = 1f - k / 8f;
                RectEdge(new Rect(r.x - k, r.y - k, r.width + 2 * k, r.height + 2 * k), 1f, c.WithAlpha(a * 0.55f * f * f));
                RectEdge(new Rect(r.x + 1 + k, r.y + 1 + k, r.width - 2 - 2 * k, r.height - 2 - 2 * k), 1f, c.WithAlpha(a * 0.3f * f * f * f));
            }
            RectEdge(r, 2f, c.WithAlpha(a));
            RectEdge(new Rect(r.x + 0.5f, r.y + 0.5f, r.width - 1f, r.height - 1f), 1f, Color.Lerp(c, Color.white, 0.55f).WithAlpha(a * 0.9f));
        }

        /// The four edges of a rect, w px thick, inside it.
        public static void RectEdge(Rect r, float w, Color c)
        {
            if (r.width <= 2f * w || r.height <= 2f * w)
                return;
            Fill(new Rect(r.x, r.y, r.width, w), c);
            Fill(new Rect(r.x, r.yMax - w, r.width, w), c);
            Fill(new Rect(r.x, r.y + w, w, r.height - 2f * w), c);
            Fill(new Rect(r.xMax - w, r.y + w, w, r.height - 2f * w), c);
        }

        /// A filled circle (or just its ring, when ring is true), in a colour: for stack counters.
        public static void Dot(Rect r, Color c, bool ring = false)
        {
            var old = GUI.color;
            GUI.color = Faded(c);
            GUI.DrawTexture(r, ring ? dotRing : dotFill);
            GUI.color = old;
        }

        /// A rim only (no fill), in a colour: the outline of a card whose body is drawn some other way.
        public static void Rim(Rect r, Color c, float strength)
        {
            var old = GUI.backgroundColor;
            GUI.backgroundColor = c.WithAlpha(Mathf.Clamp01(strength));
            GUI.Box(r, GUIContent.none, cardRim);
            GUI.backgroundColor = old;
        }

        /// A texture stretched over a rect (card bodies from CardArt).
        public static void Picture(Rect r, Texture2D tex)
        {
            var old = GUI.color;
            GUI.color = Faded(Color.white);
            GUI.DrawTexture(r, tex);
            GUI.color = old;
        }

        public static void Pill(Rect r, Color c)
        {
            if (r.width <= 0f || r.height <= 0f)
                return;
            var old = GUI.backgroundColor;
            GUI.backgroundColor = c;
            GUI.Box(r, GUIContent.none, pill);
            GUI.backgroundColor = old;
        }

        /// A rounded meter: dark track, the filled part clipped from a full-width pill so both
        /// ends stay rounded, and a faint highlight along the top.
        public static void Bar(Rect r, float frac, Color fill, Color? trackColor = null)
        {
            Pill(r, trackColor ?? new Color(0f, 0f, 0f, 0.55f));
            frac = Mathf.Clamp01(frac);
            if (frac > 0f)
            {
                GUI.BeginGroup(new Rect(r.x, r.y, r.width * frac, r.height));
                Pill(new Rect(0f, 0f, r.width, r.height), fill);
                Fill(new Rect(2f, 1f, r.width - 4f, Mathf.Max(1f, r.height * 0.3f)), new Color(1f, 1f, 1f, 0.18f));
                GUI.EndGroup();
            }
        }

        /// Text with a 1 px dark outline-ish shadow, for labels over the arena.
        public static void Shadowed(Rect r, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleCenter, bool bold = true)
        {
            Label(new Rect(r.x + 1f, r.y + 1.5f, r.width, r.height), text, size, new Color(0f, 0f, 0f, 0.75f * color.a), align, bold);
            Label(r, text, size, color, align, bold);
        }

        public enum GlitchKind { Rotate, Punch }

        static float GlitchRnd(float seed)
        {
            float x = Mathf.Sin(seed * 127.1f + 311.7f) * 43758.5453f;
            return x - Mathf.FloorToInt(x);
        }

        /// Random 0..1 to an index in 0..n-1; safe for 1.0, negatives and NaN (which cast to int.MinValue).
        static int GlitchIdx(float rnd, int n)
        {
            if (n <= 0 || float.IsNaN(rnd) || float.IsInfinity(rnd))
                return 0;
            int i = Mathf.FloorToInt(rnd * n) % n;
            return i < 0 ? i + n : i;
        }

        const string GlitchSymbols = "#%&01/=+?<>";

        /// Glitch lettering. Crisp most of the time; the red/cyan split fades in over the 0.6 s before a glitch (the
        /// text goes blurry), holds as it hits, then settles. Rotate: each glitch is the next of three (a band slipping
        /// sideways, five bands shearing, letters flipping to symbols); the tears and shears are for big text only.
        /// Punch: a quick scale pulse with the split and nothing else (the main menu's title).
        public static void Glitch(Rect r, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleLeft, Color? glow = null, GlitchKind kind = GlitchKind.Rotate)
        {
            // Drawing only. Its tear bands open a changing number of GUI groups, and each group takes a control id, so on a
            // mouse event it would shift the ids of every button drawn after it (a click lost between MouseDown and MouseUp).
            if (Event.current.type != EventType.Repaint)
                return;
            float t = Time.unscaledTime, a = color.a;
            float off = Mathf.Max(1f, size * 0.045f);
            const float cycle = 3.6f, pre = 0.6f, len = 0.55f;
            float tt = t + (text.Length % 7) * 0.45f;  // titles on one screen don't all glitch together
            float ph = tt % cycle;
            int cyc = Mathf.FloorToInt(tt / cycle), step = Mathf.FloorToInt(ph * 30f);
            float p = ph < len ? ph / len : -1f;  // 0..1 through the glitch
            float f = p >= 0f ? 1f - p * p * (3f - 2f * p) : ph > cycle - pre ? Mathf.Pow((ph - (cycle - pre)) / pre, 2f) : 0f;  // how split the colours are
            float env = p >= 0f ? Mathf.Sin(p * Mathf.PI) : 0f;
            env *= env;
            float k = f * (1f + 2.2f * env);
            bool big = size >= 28;
            int style = kind == GlitchKind.Punch ? 3 : ((cyc % 3) + 3) % 3;  // 0 slip, 1 shear, 2 scramble, 3 punch
            if (style == 2 && env > 0.02f && text.Length > 0)
            {
                var sb = new System.Text.StringBuilder(text);
                int n = Mathf.RoundToInt(env * 7f);
                for (int i = 0; i < n; i++)
                {
                    int at = GlitchIdx(GlitchRnd(cyc * 17f + step + i * 5f), text.Length);
                    if (text[at] != ' ')
                        sb[at] = GlitchSymbols[GlitchIdx(GlitchRnd(step + at), GlitchSymbols.Length)];
                }
                text = sb.ToString();
            }
            var oldMatrix = GUI.matrix;
            if (style == 3 && env + f > 0.001f)
            {
                // Two thumps (the second smaller), each a quick swell that snaps back, with the split pushed wide.
                float thump = p >= 0f ? Mathf.Abs(Mathf.Sin(p * Mathf.PI * 2f)) * (1f - p * 0.6f) : 0f;
                float sc = 1f + 0.09f * thump + 0.02f * f;
                GUIUtility.ScaleAroundPivot(new Vector2(sc, sc), r.center);
                k = f * (1f + 3f * thump) * 1.8f;
            }
            if (glow.HasValue)
            {
                var g = glow.Value;
                var gc = g.WithAlpha(0.22f * g.a * a);
                for (int i = 0; i < 8; i++)
                {
                    float an = i * Mathf.PI / 4f;
                    Label(new Rect(r.x + Mathf.Cos(an) * 2.5f, r.y + Mathf.Sin(an) * 2.5f, r.width, r.height), text, size, gc, align, true);
                }
            }
            Label(new Rect(r.x, r.y + 1.5f, r.width, r.height), text, size, new Color(0f, 0f, 0f, 0.55f * a), align, true);
            if (f > 0.01f)
            {
                Label(new Rect(r.x - off * k, r.y, r.width, r.height), text, size, new Color(1f, 0.16f, 0.2f, 0.9f * f * a), align, true);
                Label(new Rect(r.x + off * k, r.y, r.width, r.height), text, size, new Color(0.1f, 0.82f, 1f, 0.9f * f * a), align, true);
            }
            Label(r, text, size, color, align, true);
            if (big && env > 0.02f && style < 2)
            {
                int bands = style == 0 ? 1 : 5;
                for (int i = 0; i < bands; i++)
                {
                    float top, h, dx;
                    if (style == 0)
                    {
                        top = 0.15f + 0.5f * p; h = 0.22f;
                        dx = off * 4f * env * Mathf.Sin(p * 9f);
                    }
                    else
                    {
                        top = i * 0.2f + GlitchRnd(cyc * 17f + i) * 0.06f;
                        h = 0.08f + GlitchRnd(cyc * 17f + i + 9f) * 0.08f;
                        dx = (GlitchRnd(cyc * 17f + i * 3f + (env > 0.6f ? step : 0)) - 0.5f) * size * 0.8f * env;
                    }
                    float by = r.height * top;
                    GUI.BeginGroup(new Rect(r.x, r.y + by, r.width, r.height * h));
                    Label(new Rect(dx, -by, r.width, r.height), text, size, color, align, true);
                    GUI.EndGroup();
                }
            }
            GUI.matrix = oldMatrix;
        }

        // --- Texture generation -------------------------------------------------

        static GUIStyle Style(Texture2D bg, int radius)
        {
            var s = new GUIStyle();
            s.normal.background = bg;
            s.border = new RectOffset(radius + 2, radius + 2, radius + 2, radius + 2);
            return s;
        }

        /// A rounded rectangle with a vertical gradient and a border, meant to be 9-sliced.
        static Texture2D Rounded(int radius, Color top, Color bottom, Color border, float borderWidth, int size = 0)
        {
            if (size == 0)
                size = radius * 2 + 6;
            var tex = NewTexture(size);
            var px = new Color[size * size];
            float half = size / 2f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Signed distance to the rounded box (negative inside).
                    float qx = Mathf.Abs(x + 0.5f - half) - (half - radius);
                    float qy = Mathf.Abs(y + 0.5f - half) - (half - radius);
                    float outside = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f));
                    float d = outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                    float alpha = Mathf.Clamp01(0.5f - d);
                    // Unity textures start at the bottom row, so y = 0 is the bottom of the gradient.
                    Color fill = Color.Lerp(bottom, top, (float)y / (size - 1));
                    float edge = Mathf.Clamp01(d + borderWidth + 0.5f);
                    Color c = Color.Lerp(fill, border, edge * border.a);
                    c.a = Mathf.Max(fill.a, edge * border.a) * alpha;
                    px[y * size + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        /// 80 px: a small solid box in the middle with alpha falling off smoothly to nothing at the edge (9-sliced by Glow).
        static Texture2D GlowTexture()
        {
            const int size = 80;
            var tex = NewTexture(size);
            var px = new Color[size * size];
            const float lo = 34f, hi = 46f, radius = 5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float qx = Mathf.Abs(x + 0.5f - size / 2f) - ((hi - lo) / 2f - radius);
                    float qy = Mathf.Abs(y + 0.5f - size / 2f) - ((hi - lo) / 2f - radius);
                    float d = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f)) + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
                    float f = Mathf.Clamp01(1f - Mathf.Max(d, 0f) / lo);
                    px[y * size + x] = new Color(1f, 1f, 1f, f * f * (3f - 2f * f));  // smoothstep: bright at the rim, soft far out
                }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        /// A ring of the given thickness (px at this size), white.
        static Texture2D RingTexture(int size, float thickness)
        {
            var tex = NewTexture(size);
            var px = new Color[size * size];
            float c = size / 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - c) * (x + 0.5f - c) + (y + 0.5f - c) * (y + 0.5f - c));
                    float outer = Mathf.Clamp01(c - 1f - d + 0.5f), inner = Mathf.Clamp01(d - (c - 1f - thickness) + 0.5f);
                    px[y * size + x] = new Color(1f, 1f, 1f, outer * inner);
                }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        static Texture2D Circle(int size, Color fill, Color border)
        {
            var tex = NewTexture(size);
            var px = new Color[size * size];
            float c = size / 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - c) * (x + 0.5f - c) + (y + 0.5f - c) * (y + 0.5f - c)) - (c - 1f);
                    float alpha = Mathf.Clamp01(0.5f - d);
                    Color col = Color.Lerp(fill, border, Mathf.Clamp01(d + 3.5f));
                    col.a = alpha;
                    px[y * size + x] = col;
                }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        static Texture2D NewTexture(int size)
        {
            return new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
        }
    }
}
