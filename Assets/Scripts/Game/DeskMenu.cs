using UnityEngine;

namespace Arena
{
    /// The digital main menu of the 3D desk (Docs/DeskMenu3D.md): what the monitor's glass shows once a disk is in and the camera
    /// has zoomed in, filling the screen. The Synthwave Horizon look, in the menu's blue: a striped sun setting behind the chrome
    /// title, wireframe mountains and a neon grid floor running toward you; on glass panels over it, PROGRAMS as slanted keys down
    /// the left (PLAY, JOIN GAME, WIKI, SETTINGS) with QUIT at the foot, the page each opens in the box in the
    /// middle (the bay's own pages: the saved runs, Join, the Wiki, Settings; MenuMachine.cs DrawBayScreen; idle, your disk
    /// spinning), and PLAYER ONE on the right: your figure in its XP ring, rank, records, YOUR PROFILE and EJECT DISK (Delete),
    /// which plays the disk's way back out to Who's playing? (DeskScene.cs). Over it all, the lobby's CRT glass (LobbyCrt.cs).
    public partial class ArenaApp
    {
        bool deskMenuNoScene;   // drawn over the grid dive (DeskGridLobby.cs): the panels and title only, not the scene behind or the glass
        bool deskMenuNoModels;  // drawn clipped (New run's wipe, LobbyCrt.cs): the profile card's figure stays out
        float deskMenuClipY;    // and GL (which ignores GUI's clip) is cut to below this line

        /// Start the menu's GL drawing in canvas coordinates, cut to the wipe's part of the screen while New run wipes it.
        bool DlGl()
        {
            if (!BeginUiGl())
                return false;
            UiModelAt(V2.Zero, 1f);
            if (deskMenuNoModels)
                UiClip(new Rect(0f, deskMenuClipY, W, H - deskMenuClipY));
            return true;
        }

        /// A menu key (or its number on the keyboard): the page it opens, or back off it.
        void DeskMenuPick(BayPage p)
        {
            switch (p)
            {
                case BayPage.Play:
                    MenuSound(Sfx.MenuPlay);
                    if (PacSkin)
                        OpenPacman();  // a Pac profile's Play is the Pac-Man game (PacmanUi.cs)
                    else if (menuPlayOpen)
                        PlayPickerBack();
                    else
                        OpenPlayPicker();
                    break;
                case BayPage.Join:
                    MenuSound(Sfx.MenuKey);
                    SetBay(menuJoinOpen ? BayPage.None : BayPage.Join);
                    break;
                case BayPage.Wiki:
                    MenuSound(Sfx.MenuKey);
                    ToggleMenuWiki();
                    break;
                case BayPage.Settings:
                    MenuSound(Sfx.MenuKey);
                    ToggleMenuSettings();
                    break;
            }
        }

        /// The whole menu (live: it takes clicks; drawn only on the glass while the camera zooms in or out, and under the moves
        /// into the lobby).
        void DrawDeskMenu(bool live)
        {
            float t = Time.unscaledTime;
            var oldAccent = CrtStyle.Accent;
            CrtStyle.Accent = null;  // the blue CRT, as the lobby's New run boot is
            try { DrawDeskSynth(live, t); }
            finally { CrtStyle.Accent = oldAccent; }
        }

        static readonly string[] DlNames = { "PLAY", "JOIN GAME", "WIKI", "SETTINGS" };
        static readonly string[] DlDescs = { "Start a new run or continue one", "Join a friend's game", "Every weapon, enemy and boss", "Audio, effects, gameplay, keys" };
        static readonly BayPage[] DlPages = { BayPage.Play, BayPage.Join, BayPage.Wiki, BayPage.Settings };

        static Rgba Rg(Color c, float a = 1f) => c.ToRgba(a);

        /// A heading as the loadout's (ROLE, CLASS...): small phosphor capitals and a line running on from them.
        void DlHeading(float x, float y, float w, string text)
        {
            DkTitle(new Rect(x, y, w, 16f), text, 11);
            float tw = Ui.TextWidth(text, 11, true) + 10f;
            Ui.Fill(new Rect(x + tw, y + 8f, w - tw, 1f), CrtStyle.Ink.WithAlpha(0.3f));
        }

        readonly float[] dlHover = new float[7];  // each key's hover, 0 to 1 (the four programs, QUIT, YOUR PROFILE, EJECT DISK)

        /// How far key i's hover has eased in (on Repaint it moves toward the pointer being over r: in ~0.15 s, out ~0.25 s).
        float DlHover(int i, Rect r, bool live) => DlHover(dlHover, i, r, live);

        /// The same, for key i of another set of keys (`hover` holds their eases).
        float DlHover(float[] hover, int i, Rect r, bool live)
        {
            if (Event.current.type == EventType.Repaint)
            {
                bool over = live && r.Contains(Event.current.mousePosition);
                float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
                hover[i] = !fxOn || fxReduced || dt <= 0f ? (over ? 1f : 0f) : Mathf.MoveTowards(hover[i], over ? 1f : 0f, dt * (over ? 7f : 4f));
            }
            float k = hover[i];
            return k * k * (3f - 2f * k);
        }

        /// A program key's GL part (between DlGl and EndUiGl): a slanted key in `acc` with its glyph at the left. `h` its hover (it
        /// has already slid out by it), `l` its light (hover, or its page open), `fade` 0..1 for a key fading in (GL can't take
        /// GUI's fade), `seed` staggers its shine, `baseAlpha` a dark base under it.
        void DlSlantKey(Rect r, int glyph, Color acc, float h, float l, float t, float seed, float fade = 1f, float baseAlpha = 0f)
        {
            float sk = 14f;
            V2 a = new V2(r.x + sk, r.y), b = new V2(r.xMax + sk, r.y), c = new V2(r.xMax - sk, r.yMax), d = new V2(r.x - sk, r.yMax);
            if (baseAlpha > 0f)  // a dark base, for a key over something busier than the menu's glass
            {
                SetColor(new Rgba(0.02f, 0.05f, 0.14f, baseAlpha * fade));
                Quad(a, b, c, d);
            }
            if (h > 0.01f)  // a soft glow under it
            {
                V2 grow = new V2(6f, 6f);
                SetColor(Rg(acc, 0.1f * h * fade));
                Quad(a - grow, b + new V2(6f, -6f), c + grow, d + new V2(-6f, 6f));
            }
            SetColor(Rg(acc, (0.05f + 0.22f * l) * fade));
            Quad(a, b, c, d);
            if (l > 0.01f)  // the lit edge on its left
            {
                SetColor(Rg(acc, 0.9f * l * fade));
                Quad(a, new V2(a.X + 4f + 8f * l, a.Y), new V2(d.X + 4f + 8f * l, d.Y), d);
            }
            if (h > 0.01f)  // a slanted shine sweeping across the key
            {
                float u = MathX.Fmod(t * 0.9f + seed, 1.6f) - 0.3f, x0 = Mathf.Lerp(d.X, c.X, Mathf.Clamp01(u)), x1 = Mathf.Lerp(d.X, c.X, Mathf.Clamp01(u + 0.12f));
                if (x1 > x0 + 1f)
                {
                    SetColor(new Rgba(1f, 1f, 1f, 0.14f * h * fade));
                    Quad(new V2(x0 + 2f * sk, r.y), new V2(x1 + 2f * sk, r.y), new V2(x1, r.yMax), new V2(x0, r.yMax));
                }
            }
            var rim = Rg(acc, (0.35f + 0.65f * l) * fade);
            float rw = 1.5f + 0.8f * h;
            DlLine(a, b, rw, rim); DlLine(b, c, rw, rim); DlLine(c, d, rw, rim); DlLine(d, a, rw, rim);
            DlGlyph(glyph, new V2(r.x + 40f, r.center.y), 28f + 6f * h, Rg(acc, (0.55f + 0.45f * l) * fade), t);
        }

        /// A flat key's hover: its fill and rim brighten, a bar grows out from the middle of its foot and a light sweeps across it.
        void DlFlatKey(Rect r, Color c, float h, float t)
        {
            if (Event.current.type != EventType.Repaint)
                return;
            if (h > 0.01f)
                Ui.Glow(r, c, 0.25f * h);
            Ui.Fill(r, c.WithAlpha(0.08f + 0.16f * h));
            Ui.RectEdge(r, 1f, c.WithAlpha(0.45f + 0.5f * h));
            float bw = r.width * h;
            Ui.Fill(new Rect(r.center.x - bw / 2f, r.yMax - 2f, bw, 2f), Color.Lerp(c, Color.white, 0.4f).WithAlpha(h));
            if (h > 0.01f)
            {
                float u = MathX.Fmod(t * 0.9f, 1.6f) - 0.3f;  // the sweep: a soft band crossing every 1.8 s
                GUI.BeginGroup(r);
                Ui.RadialGlow(new Rect(u * r.width - 40f, -r.height * 0.5f, 80f, r.height * 2f), Color.white.WithAlpha(0.12f * h));
                GUI.EndGroup();
            }
        }

        /// A flat key with its text in the middle (the menu's YOUR PROFILE), key i of `hover`'s set: `on` keeps it part-lit (a
        /// selected tab). True on a click.
        bool DlFlatButton(float[] hover, int i, Rect r, string text, Color c, bool on, bool live, int size = 14)
        {
            float h = DlHover(hover, i, r, live), l = Mathf.Max(h, on ? 0.7f : 0f);
            DlFlatKey(r, c, l, Time.unscaledTime);
            Ui.Label(r, text, size, Color.Lerp(c, Color.white, 0.3f + 0.6f * l), TextAnchor.MiddleCenter, true);
            return live && Ui.HitArea(r);
        }

        /// A whole program key outside the menu (the results', the wave box's), key i of `hover`'s set: the slanted key with its
        /// glyph (DlSlantKey) on a dark base, the name with a line under it, and its keyboard key in a small box at the right.
        /// `acc` null: the menu's ink, lighting to its neon; `lit` lights it beyond its hover (a pulse, a pressed state); `fade`
        /// for its GL while it fades in (call it inside the same fade for the text). True on a click.
        bool DlProgramKey(float[] hover, int i, Rect r, int glyph, string name, string desc, string key, Color? acc, float lit, float fade, bool live)
        {
            float t = Time.unscaledTime, h = DlHover(hover, i, r, live), l = Mathf.Max(h, lit);
            var neon = new Color(0.32f, 0.78f, 1f);
            Color c = acc ?? Color.Lerp(CrtStyle.Ink, neon, l);
            var k = r;
            k.x += 8f * h;  // hovered, the key slides out to the right
            if (DlGl())
            {
                DlSlantKey(k, glyph, c, h, l, t, i * 0.13f, fade, 0.88f);
                EndUiGl();
            }
            float tx = k.x + 70f, tw = k.xMax - tx - (key != null ? 46f : 8f);
            int size = 20;
            while (size > 14 && Ui.TextWidth(name, size, true) > tw)  // (narrow keys: the name shrinks to fit)
                size--;
            bool one = string.IsNullOrEmpty(desc);  // (no line under it: the name sits in the middle)
            Ui.Label(new Rect(tx, k.y + k.height / 2f - (one ? 13f : 21f), tw, 26f), name, size, Color.Lerp(c.WithAlpha(0.85f), Color.white, l), TextAnchor.MiddleLeft, true);
            if (!one)
                Ui.Label(new Rect(tx, k.y + k.height / 2f + 3f, tw, 16f), desc, 10, c.WithAlpha(0.55f + 0.4f * l), TextAnchor.MiddleLeft, true);
            if (key != null)
            {
                var kb = new Rect(k.xMax - 40f, k.center.y - 12f, 24f, 24f);
                Ui.RectEdge(kb, 1f, c.WithAlpha(0.5f + 0.5f * l));
                Ui.Label(kb, key, 12, Color.Lerp(c, Color.white, 0.3f + 0.5f * l), TextAnchor.MiddleCenter, true);
            }
            return live && fade >= 1f && Ui.HitArea(r);
        }

        // --- GL strokes with a soft halo -------------------------------------------------------------------------------------

        void DlLine(V2 a, V2 b, float w, Rgba c)
        {
            if (dlSquash < 1f)  // the screen flipping page (DeskBaySwitch.cs): squashed about its middle line with the page's GUI
            {
                a = new V2(a.X, dlSquashY + (a.Y - dlSquashY) * dlSquash);
                b = new V2(b.X, dlSquashY + (b.Y - dlSquashY) * dlSquash);
            }
            Line(a, b, w + 7f, c.WithAlpha(c.A * 0.12f));
            Line(a, b, w, c);
        }

        void DlRing(V2 at, float r, float w, Rgba c, float start = 0f, float sweep = MathX.Tau)
        {
            Arc(at, r, w + 7f, c.WithAlpha(c.A * 0.12f), 48, start, sweep);
            Arc(at, r, w, c, 48, start, sweep);
        }

        /// A program's glyph, s px across: 0 play, 1 join, 2 wiki, 3 settings, 4 quit (others by their cases: 11 trophy, 12 loop, ...).
        void DlGlyph(int kind, V2 c, float s, Rgba col, float t)
        {
            float h = s / 2f, w = Mathf.Max(1.6f, s / 14f);
            switch (kind)
            {
                case 0:
                    {
                        V2 a = c + new V2(-0.32f * h, -0.55f * h), b = c + new V2(0.6f * h, 0f), d = c + new V2(-0.32f * h, 0.55f * h);
                        DlLine(a, b, w, col); DlLine(b, d, w, col); DlLine(d, a, w, col);
                        break;
                    }
                case 1:
                    DlRing(c + new V2(-0.22f * h, 0f), 0.36f * h, w, col);
                    DlRing(c + new V2(0.22f * h, 0f), 0.36f * h, w, col);
                    break;
                case 2:
                    {
                        V2 top = c + new V2(0f, -0.38f * h), bot = c + new V2(0f, 0.5f * h);
                        DlLine(top, bot, w, col);
                        for (int sd = -1; sd <= 1; sd += 2)
                        {
                            V2 o1 = c + new V2(sd * 0.62f * h, -0.5f * h), o2 = c + new V2(sd * 0.62f * h, 0.38f * h);
                            DlLine(top, o1, w, col); DlLine(o1, o2, w, col); DlLine(o2, bot, w, col);
                        }
                        break;
                    }
                case 3:
                    {
                        float spin = t * 0.4f;
                        DlRing(c, 0.3f * h, w, col);
                        for (int i = 0; i < 8; i++)
                        {
                            var d = V2.FromAngle(spin + i * MathX.Tau / 8f);
                            DlLine(c + d * 0.42f * h, c + d * 0.62f * h, w * 1.6f, col);
                        }
                        break;
                    }
                case 4:
                    DlRing(c, 0.48f * h, w, col, -MathX.Pi / 2f + 0.65f, MathX.Tau - 1.3f);
                    DlLine(c + new V2(0f, -0.66f * h), c + new V2(0f, -0.08f * h), w, col);
                    break;
                case 5:  // help: a question mark
                    DlRing(c + new V2(0f, -0.28f * h), 0.32f * h, w, col, -MathX.Pi * 1.05f, MathX.Pi * 1.55f);
                    DlLine(c + new V2(0.04f * h, 0.04f * h), c + new V2(0f, 0.28f * h), w, col);
                    Circle(c + new V2(0f, 0.56f * h), w * 1.1f, col, 10);
                    break;
                case 6:  // back: an arrow to the left
                    DlLine(c + new V2(0.6f * h, 0f), c + new V2(-0.6f * h, 0f), w, col);
                    DlLine(c + new V2(-0.6f * h, 0f), c + new V2(-0.15f * h, -0.45f * h), w, col);
                    DlLine(c + new V2(-0.6f * h, 0f), c + new V2(-0.15f * h, 0.45f * h), w, col);
                    break;
                case 7:  // audio: a speaker and two sound waves
                    {
                        V2 p0 = c + new V2(-0.7f * h, -0.2f * h), p1 = c + new V2(-0.42f * h, -0.2f * h), p2 = c + new V2(-0.1f * h, -0.5f * h),
                            p3 = c + new V2(-0.1f * h, 0.5f * h), p4 = c + new V2(-0.42f * h, 0.2f * h), p5 = c + new V2(-0.7f * h, 0.2f * h);
                        DlLine(p0, p1, w, col); DlLine(p1, p2, w, col); DlLine(p2, p3, w, col); DlLine(p3, p4, w, col); DlLine(p4, p5, w, col); DlLine(p5, p0, w, col);
                        DlRing(c + new V2(-0.1f * h, 0f), 0.36f * h, w, col, -0.75f, 1.5f);
                        DlRing(c + new V2(-0.1f * h, 0f), 0.66f * h, w, col, -0.75f, 1.5f);
                        break;
                    }
                case 8:  // visual effects: a four-point spark
                    {
                        float pulse = 1f + 0.08f * Mathf.Sin(t * 3f);
                        for (int i = 0; i < 4; i++)
                        {
                            float ang = i * MathX.Pi / 2f - MathX.Pi / 2f;
                            var tip = c + V2.FromAngle(ang) * 0.72f * h * pulse;
                            DlLine(c + V2.FromAngle(ang - MathX.Pi / 4f) * 0.2f * h, tip, w, col);
                            DlLine(tip, c + V2.FromAngle(ang + MathX.Pi / 4f) * 0.2f * h, w, col);
                        }
                        break;
                    }
                case 9:  // gameplay: a crosshair
                    DlRing(c, 0.42f * h, w, col);
                    DlLine(c + new V2(0f, -0.7f * h), c + new V2(0f, -0.2f * h), w, col);
                    DlLine(c + new V2(0f, 0.2f * h), c + new V2(0f, 0.7f * h), w, col);
                    DlLine(c + new V2(-0.7f * h, 0f), c + new V2(-0.2f * h, 0f), w, col);
                    DlLine(c + new V2(0.2f * h, 0f), c + new V2(0.7f * h, 0f), w, col);
                    break;
                case 10:  // keybinds: a keycap with a letter mark
                    {
                        V2 a = c + new V2(-0.62f * h, -0.5f * h), b = c + new V2(0.62f * h, -0.5f * h), d = c + new V2(0.62f * h, 0.5f * h), e = c + new V2(-0.62f * h, 0.5f * h);
                        DlLine(a, b, w, col); DlLine(b, d, w, col); DlLine(d, e, w, col); DlLine(e, a, w, col);
                        DlLine(c + new V2(-0.3f * h, 0.18f * h), c + new V2(0.3f * h, 0.18f * h), w, col);
                        DlLine(c + new V2(-0.3f * h, -0.16f * h), c + new V2(0.1f * h, -0.16f * h), w, col);
                        break;
                    }
                case 11:  // rank report: a trophy cup on its stem and foot
                    {
                        V2 l0 = c + new V2(-0.5f * h, -0.6f * h), r0 = c + new V2(0.5f * h, -0.6f * h), l1 = c + new V2(-0.36f * h, -0.05f * h), r1 = c + new V2(0.36f * h, -0.05f * h);
                        DlLine(l0, r0, w, col); DlLine(l0, l1, w, col); DlLine(r0, r1, w, col);
                        DlRing(c + new V2(0f, -0.05f * h), 0.36f * h, w, col, 0f, MathX.Pi);
                        DlRing(c + new V2(-0.5f * h, -0.38f * h), 0.2f * h, w, col, MathX.Pi / 2f, MathX.Pi);
                        DlRing(c + new V2(0.5f * h, -0.38f * h), 0.2f * h, w, col, -MathX.Pi / 2f, MathX.Pi);
                        DlLine(c + new V2(0f, 0.31f * h), c + new V2(0f, 0.55f * h), w, col);
                        DlLine(c + new V2(-0.32f * h, 0.62f * h), c + new V2(0.32f * h, 0.62f * h), w, col);
                        break;
                    }
                case 13:  // choose: a tick
                    DlLine(c + new V2(-0.55f * h, 0.02f * h), c + new V2(-0.15f * h, 0.45f * h), w, col);
                    DlLine(c + new V2(-0.15f * h, 0.45f * h), c + new V2(0.6f * h, -0.45f * h), w, col);
                    break;
                case 12:  // play again: a loop arrow
                    {
                        DlRing(c, 0.5f * h, w, col, -MathX.Pi / 2f + 0.5f, MathX.Tau - 1.1f);
                        float e = -MathX.Pi / 2f - 0.6f;  // the arrow's head at the end of the loop, along its way round
                        V2 tip = c + V2.FromAngle(e) * 0.5f * h, along = V2.FromAngle(e + MathX.Pi / 2f), side = V2.FromAngle(e);
                        DlLine(tip, tip - along * 0.3f * h + side * 0.22f * h, w, col);
                        DlLine(tip, tip - along * 0.3f * h - side * 0.22f * h, w, col);
                        break;
                    }
            }
        }

        /// The profile's figure in a box with its XP as a ring round it.
        void DlAvatarRing(V2 c, float r, float t, Color ring)
        {
            float f = Mathf.Clamp01(Rank.Of(Profile.Current.Xp).Fraction);
            Arc(c, r, 4f, Rg(ring, 0.16f), 64);
            DlRing(c, r, 4f, Rg(ring, 0.95f), -MathX.Pi / 2f, Mathf.Max(0.05f, f) * MathX.Tau);
            var tip = c + V2.FromAngle(-MathX.Pi / 2f + Mathf.Max(0.05f, f) * MathX.Tau) * r;
            Circle(tip, 4.5f, Rg(Color.white, 0.95f), 16);
            if (!deskMenuNoModels)
            {
                UiModelAt(c, 0.85f);
                DrawGenericPlayer(t);
                UiModelAt(V2.Zero, 1f);
            }
        }

        string DlName => (nameText.Length > 0 ? nameText : Profile.Current.Name).ToUpperInvariant();

        /// The screen's page p: the bay's (Play, Join, Wiki, Settings), or the look's own idle screen (None: your disk spinning).
        void DlPage(BayPage p, bool live, float t)
        {
            if (p != BayPage.None)
            {
                bayShown = p;
                bayK = 1f;
                DrawBayScreen(t, live);
                return;
            }
            bayK = 0f;
            bayShown = BayPage.None;
            Color ink = CrtStyle.Ink, gold = CrtStyle.Gold, neon = new Color(0.32f, 0.78f, 1f);
            var c = BayRect;
            if (DlGl())  // a spinning wireframe disk
            {
                var cc = new V2(c.center.x, c.y + 150f);
                float sq = Mathf.Abs(Mathf.Cos(t * 0.9f));
                var pts = new V2[] { new V2(-1f, -1f), new V2(0.75f, -1f), new V2(1f, -0.75f), new V2(1f, 1f), new V2(-1f, 1f) };
                for (int i = 0; i < pts.Length; i++)
                {
                    V2 a = pts[i], b = pts[(i + 1) % pts.Length];
                    DlLine(cc + new V2(a.X * 80f * sq, a.Y * 80f), cc + new V2(b.X * 80f * sq, b.Y * 80f), 2f, Rg(neon));
                }
                var sh = new[] { new V2(-0.5f, -1f), new V2(-0.5f, -0.45f), new V2(0.45f, -0.45f), new V2(0.45f, -1f) };
                for (int i = 0; i < 3; i++)
                    DlLine(cc + new V2(sh[i].X * 80f * sq, sh[i].Y * 80f), cc + new V2(sh[i + 1].X * 80f * sq, sh[i + 1].Y * 80f), 2f, Rg(gold));
                DlLine(cc + new V2(-0.65f * 80f * sq, 0.1f * 80f), cc + new V2(0.65f * 80f * sq, 0.1f * 80f), 1.5f, Rg(ink, 0.6f));
                DlLine(cc + new V2(-0.65f * 80f * sq, 0.85f * 80f), cc + new V2(0.65f * 80f * sq, 0.85f * 80f), 1.5f, Rg(ink, 0.6f));
                EndUiGl();
            }
            Ui.Label(new Rect(c.x, c.y + 250f, c.width, 30f), DlName + "'S DISK", 22, Color.white, TextAnchor.MiddleCenter, true);
            Ui.Label(new Rect(c.x, c.y + 280f, c.width, 18f), "LOADED  ·  CHOOSE A PROGRAM", 11, neon.WithAlpha(0.85f), TextAnchor.MiddleCenter, true);
        }

        /// GL: the equalizer behind the mountains: the music's bands (MenuBeat.cs) as columns of lit segments rising from the horizon,
        /// mirrored, the bass at the two edges and the highs toward the sun. With no music they rest as a low glowing ridge.
        void DlEqualizer(float horizon, float t, Color neon, Color ink)
        {
            const int Cols = BeatBandCount;
            const float Seg = 9f, Gap = 3f, MaxH = 210f;
            float colW = (W / 2f) / Cols;
            for (int i = 0; i < Cols; i++)
            {
                float v = Mathf.Clamp01(BeatBand(i) * 2f);  // (BeatBand tops out at 0.5 at full effects)
                float rest = 0.05f + 0.03f * Mathf.Sin(t * 0.8f + i * 0.6f);
                float h = Mathf.Max(rest, v) * MaxH;
                int segs = Mathf.Max(1, Mathf.FloorToInt(h / (Seg + Gap)));
                for (int side = -1; side <= 1; side += 2)
                {
                    float x0 = side < 0 ? i * colW : W - (i + 1) * colW;
                    for (int k = 0; k < segs; k++)
                    {
                        float y1 = horizon - k * (Seg + Gap), y0 = y1 - Seg;
                        float u = k / (MaxH / (Seg + Gap));
                        var c = Color.Lerp(ink, neon, u);
                        if (k == segs - 1)
                            c = Color.Lerp(c, Color.white, 0.5f);
                        SetColor(Rg(c, 0.32f + 0.3f * u));
                        Quad(new V2(x0 + 2f, y0), new V2(x0 + colW - 2f, y0), new V2(x0 + colW - 2f, y1), new V2(x0 + 2f, y1));
                    }
                }
            }
        }

        /// The synthwave scene behind the menu (and the 3D desk's Synth horizon backdrop, DeskBackdrops.cs): the sky and stars, the
        /// glowing striped sun, the music's equalizer, the wireframe mountains and the grid floor running toward you.
        void DrawSynthScene(float t, bool paint, Color neon, Color ink, bool floor = true)
        {
            if (paint)
            {
                // the sky: navy at the top to a dusky violet at the horizon
                for (int i = 0; i < 24; i++)
                {
                    float u = i / 23f;
                    Ui.Fill(new Rect(0f, i * 15f, W, 16f), Color.Lerp(new Color(0.01f, 0.015f, 0.05f), new Color(0.05f, 0.12f, 0.3f), u * u));
                }
                Ui.Fill(new Rect(0f, 360f, W, H - 360f), new Color(0.01f, 0.015f, 0.045f));
                Ui.RadialGlow(new Rect(W / 2f - 520f, 150f, 1040f, 420f), neon.WithAlpha(0.22f));
                // the sun's glow: a wide soft halo and a brighter one close round it, swelling a little on the beat (MenuBeat.cs)
                float swell = BeatPulse;
                Ui.RadialGlow(new Rect(W / 2f - 300f, 262f - 300f, 600f, 600f), new Color(0.45f, 0.75f, 1f, 0.3f + 0.25f * swell));
                Ui.RadialGlow(new Rect(W / 2f - 200f, 262f - 200f, 400f, 400f), new Color(0.7f, 0.9f, 1f, 0.28f + 0.2f * swell));
                for (int i = 0; i < 40; i++)  // stars
                {
                    float sx = Hash(i * 7 + 3) * W, sy = Hash(i * 13 + 1) * 300f;
                    float tw = 0.3f + 0.5f * Mathf.Abs(Mathf.Sin(t * (0.6f + Hash(i * 5 + 2) * 1.5f) + i));
                    Ui.Fill(new Rect(sx, sy, 2f, 2f), Color.white.WithAlpha(tw * 0.6f));
                }
            }
            if (DlGl())
            {
                DrawSkyStars(t);  // a shooting star now and then (SynthSkyVisitors.cs)
                DlEqualizer(360f, t, neon, ink);
                // the sun: pale cyan at the top to the deep phosphor blue, cut by bands that thicken toward the horizon
                var sc = new V2(W / 2f, 262f);
                float sr = 140f;
                for (int row = 0; row < 60; row++)
                {
                    float y0 = sc.Y - sr + row * (sr / 30f), y1 = y0 + sr / 30f + 0.5f;
                    float u = row / 59f;
                    if (y0 > 360f) break;
                    float yy = (y0 + y1) / 2f - sc.Y;
                    if (u > 0.45f)
                    {
                        float band = MathX.Fmod((y0 - t * 12f), 22f);
                        if (band < 4f + (u - 0.45f) * 16f) continue;
                    }
                    float hw = Mathf.Sqrt(Mathf.Max(0f, sr * sr - yy * yy));
                    var col = Color.Lerp(new Color(0.8f, 0.95f, 1f), new Color(0.16f, 0.36f, 0.95f), u);
                    SetColor(Rg(col, 0.95f));
                    Quad(new V2(sc.X - hw, y0), new V2(sc.X + hw, y0), new V2(sc.X + hw, y1), new V2(sc.X - hw, y1));
                }
                DrawSkyUfo(t);  // rarer: a UFO gliding by (SynthSkyVisitors.cs)
                // wireframe mountains on the horizon
                float[] hx = { 0f, 90f, 170f, 250f, 330f, 420f, 470f };
                float[] hy = { 360f, 300f, 335f, 270f, 320f, 290f, 360f };
                for (int side = -1; side <= 1; side += 2)
                    for (int i = 0; i < hx.Length - 1; i++)
                    {
                        float xa = side < 0 ? hx[i] : W - hx[i], xb2 = side < 0 ? hx[i + 1] : W - hx[i + 1];
                        SetColor(new Rgba(0.015f, 0.03f, 0.08f, 1f));
                        Quad(new V2(xa, hy[i]), new V2(xb2, hy[i + 1]), new V2(xb2, 361f), new V2(xa, 361f));
                        Line(new V2(xa, hy[i]), new V2(xb2, hy[i + 1]), 1.6f, Rg(ink, 0.7f));
                    }
                if (floor)
                    DrawGridAt(0f, fxReduced ? 0f : t * 0.6f, Rg(neon, 0.5f), t);  // the same grid New run's dive tips down to (DeskGridLobby.cs)
                Line(new V2(0f, 360f), new V2(W, 360f), 2f, Rg(neon, 0.9f));
                Line(new V2(0f, 360f), new V2(W, 360f), 10f, Rg(neon, 0.15f));
                EndUiGl();
            }

        }

        void DrawDeskSynth(bool live, float t)
        {
            if (live)
                ReactTick(t);  // the music's spectrum for the equalizer and the sun's glow (MenuBeat.cs), as the menu background reads it
            bool paint = Event.current.type == EventType.Repaint;
            Color ink = CrtStyle.Ink, gold = CrtStyle.Gold, neon = new Color(0.32f, 0.78f, 1f), deep = new Color(0.02f, 0.05f, 0.16f);  // the menu's blue: a cyan neon, a deep navy
            if (!deskMenuNoScene)
                DrawSynthScene(t, paint, neon, ink);

            // the chrome title
            var tr = new Rect(0f, 40f, W, 90f);
            for (int k = 6; k >= 1; k--)
                Ui.Label(new Rect(tr.x + k * 0.8f, tr.y + k, tr.width, tr.height), "VECTOR SECTOR", 72, Color.Lerp(ink, deep, k / 6f), TextAnchor.MiddleCenter, true);
            Ui.Label(tr, "VECTOR SECTOR", 72, new Color(0.55f, 0.8f, 1f), TextAnchor.MiddleCenter, true);
            GUI.BeginGroup(new Rect(tr.x, tr.y, tr.width, tr.height * 0.5f + 2f));  // chrome: the top half pale, the bottom half pink
            Ui.Label(new Rect(0f, 0f, tr.width, tr.height), "VECTOR SECTOR", 72, new Color(0.9f, 0.96f, 1f), TextAnchor.MiddleCenter, true);
            GUI.EndGroup();
            var ar = new Rect(0f, 140f, W, 40f);
            for (int k = 0; k < 4; k++)
                Ui.Label(new Rect(ar.x + (k % 2 == 0 ? -2f : 2f), ar.y + (k < 2 ? -2f : 2f), ar.width, ar.height), "A  R  E  N  A", 30, deep.WithAlpha(0.95f), TextAnchor.MiddleCenter, true);
            Ui.Label(ar, "A  R  E  N  A", 30, Color.white, TextAnchor.MiddleCenter, true);

            // the programs: slanted keys on the left, on glass
            var glassL = new Rect(36f, 250f, 372f, 432f);
            var glassR = new Rect(874f, 250f, 370f, 432f);
            if (paint)
            {
                // the three panels are the lobby loadout's boxes (CrtKit.LoadoutBox: its gradient wash, thin rim and bracket corners)
            }
            float washWas = LobbyKit.WashAlpha;
            LobbyKit.WashAlpha = DeskPanelAlpha;  // see-through, the scene showing behind
            DkPanel(glassL);
            DkPanel(glassR);
            DkPanel(new Rect(BayRect.x - 6f, BayRect.y - 38f, BayRect.width + 12f, BayRect.height + 50f));
            LobbyKit.WashAlpha = washWas;
            DlHeading(glassL.x + 16f, glassL.y + 12f, glassL.width - 32f, "SELECT PROGRAM");
            var rows = new Rect[4];
            for (int i = 0; i < 4; i++)
                rows[i] = new Rect(glassL.x + 26f + i * 5f, glassL.y + 40f + i * 70f, 300f, 58f);
            // each key's light: 1 while its page is open, else its hover easing in and out (nothing lights by default, so moving
            // between keys or scrolling never flicks a key on and off); PLAY is gold at rest, dim until lit
            var hov = new float[4];
            var lit = new float[4];
            for (int i = 0; i < 4; i++)
            {
                hov[i] = DlHover(i, rows[i], live);
                lit[i] = Mathf.Max(bayPage == DlPages[i] ? 1f : 0f, hov[i]);
            }
            if (DlGl())
            {
                for (int i = 0; i < 4; i++)
                {
                    float h = hov[i], l = lit[i];
                    var r = rows[i];
                    r.x += 12f * h;  // hovered, the key slides out to the right
                    Color acc = i == 0 ? gold : Color.Lerp(ink, neon, l);
                    DlSlantKey(r, i, acc, h, l, t, i * 0.13f);
                }
                EndUiGl();
            }
            for (int i = 0; i < 4; i++)
            {
                var hit = rows[i];
                var r = hit;
                r.x += 12f * hov[i];
                float l = lit[i];
                Color acc = i == 0 ? gold : Color.Lerp(ink, neon, l);
                Ui.Label(new Rect(r.x + 70f, r.y + 8f, 200f, 26f), DlNames[i], 20, Color.Lerp(acc.WithAlpha(0.8f), Color.white, l), TextAnchor.MiddleLeft, true);
                Ui.Label(new Rect(r.x + 70f, r.y + 32f, 230f, 16f), DlDescs[i], 10, acc.WithAlpha(0.5f + 0.45f * l), TextAnchor.MiddleLeft, true);
                if (live && Ui.HitArea(hit))
                    DeskMenuPick(DlPages[i]);
            }
            var quit = new Rect(glassL.x + 22f, glassL.yMax - 62f, 140f, 40f);
            float qh = DlHover(4, quit, live);
            DlFlatKey(quit, CrtStyle.Danger, qh, t);
            Ui.Label(new Rect(quit.x + 34f + 4f * qh, quit.y, quit.width - 40f, quit.height), "QUIT", 14, Color.Lerp(CrtStyle.Danger, Color.white, 0.35f * qh), TextAnchor.MiddleLeft, true);
            if (DlGl())
            {
                DlGlyph(4, new V2(quit.x + 18f, quit.center.y), 18f + 4f * qh, Rg(Color.Lerp(CrtStyle.Danger, Color.white, 0.3f * qh)), t);
                EndUiGl();
            }
            if (live && Ui.HitArea(quit))
                QuitWithSound();

            // the screen
            DlHeading(BayRect.x, BayRect.y - 26f, BayRect.width, "NOW PLAYING");
            DkSub(BayRect, new Color(0f, 0f, 0f, 0.35f));
            DlScreen(live, t);
            // the profile and drive, on the right glass
            var g2 = glassR;
            DlHeading(g2.x + 16f, g2.y + 12f, g2.width - 32f, "PLAYER ONE");
            var p = Profile.Current;
            if (DlGl())
            {
                DlAvatarRing(new V2(g2.center.x, g2.y + 100f), 52f, t, gold);
                EndUiGl();
            }
            Ui.Label(new Rect(g2.x, g2.y + 162f, g2.width, 30f), DlName, 24, Color.white, TextAnchor.MiddleCenter, true);
            Ui.Label(new Rect(g2.x, g2.y + 192f, g2.width, 16f), Rank.Title(p.RankNow).ToUpperInvariant() + "  ·  RANK " + p.RankNow, 11, gold, TextAnchor.MiddleCenter, true);
            string[] lab = { "RUNS", "WINS", "BEST" };
            int[] val = { p.RunsStarted, p.RunsWon, p.BestWave };
            for (int i = 0; i < 3; i++)
            {
                var s = new Rect(g2.x + 24f + i * 110f, g2.y + 222f, 100f, 48f);
                Ui.Label(new Rect(s.x, s.y, s.width, 26f), val[i].ToString(), 22, Color.Lerp(neon, Color.white, 0.5f), TextAnchor.MiddleCenter, true);
                Ui.Label(new Rect(s.x, s.y + 26f, s.width, 14f), lab[i], 9, ink.WithAlpha(0.6f), TextAnchor.MiddleCenter, true);
            }
            var prof = new Rect(g2.x + 22f, g2.y + 290f, g2.width - 44f, 44f);
            var ej = new Rect(g2.x + 22f, g2.y + 346f, g2.width - 44f, 44f);
            float ph = DlHover(5, prof, live), eh = DlHover(6, ej, live);
            DlFlatKey(prof, neon, ph, t);
            DlFlatKey(ej, DriveAmber, eh, t);
            Ui.Label(new Rect(prof.x + 6f * ph, prof.y, prof.width, prof.height), "YOUR PROFILE  ›", 14, Color.Lerp(neon, Color.white, 0.4f + 0.4f * ph), TextAnchor.MiddleCenter, true);
            Ui.Label(new Rect(ej.x + 16f, ej.y, ej.width, ej.height), "EJECT DISK", 14, Color.Lerp(DriveAmber, Color.white, 0.35f * eh), TextAnchor.MiddleCenter, true);
            if (DlGl())
            {
                var ec = new V2(ej.center.x - 62f, ej.center.y - 3f * eh);  // hovered, the eject arrow lifts
                DlLine(ec + new V2(-8f, 2f), ec + new V2(0f, -7f), 2f, Rg(DriveAmber));
                DlLine(ec + new V2(0f, -7f), ec + new V2(8f, 2f), 2f, Rg(DriveAmber));
                DlLine(ec + new V2(-8f, 7f), ec + new V2(8f, 7f), 2f, Rg(DriveAmber));
                EndUiGl();
            }
            Ui.Label(new Rect(g2.x, g2.yMax - 34f, g2.width, 16f), "DISK READY  ·  DEL", 10, LampGreen, TextAnchor.MiddleCenter, true);
            if (live && Ui.HitArea(prof))
                OpenProfileFromMenu();  // ProfileBoot.cs
            if (live && Ui.HitArea(ej) && EjectAvailable)
                StartProfEject();
            DrawMenuSecondary(t, live);
            if (paint && !deskMenuNoScene)  // (the grid dive keeps one glass on throughout instead, LobbyCrt.cs)
                DrawLobbyCrtGlassNow(t, 1f);
        }
    }
}
