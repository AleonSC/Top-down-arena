using UnityEngine;

namespace Arena
{
    /// New looks for the 3D desk's digital main menu (DeskMenu.cs), to choose from: deskLook 0 is the current menu,
    /// 1 Neon Mainframe, 2 Command Deck, 3 Synthwave Horizon. Same keys, pages and clicks; only the drawing differs.
    /// The bay's pages still open in BayRect, so every look keeps that box where it is.
    public partial class ArenaApp
    {
        static int deskLook;  // preview DESKLOOK=<0-3>

        static readonly string[] DlNames = { "PLAY", "JOIN GAME", "WIKI", "SETTINGS" };
        static readonly string[] DlDescs = { "Start a new run or continue one", "Join a friend's game", "Every weapon, enemy and boss", "Audio, effects, gameplay, keys" };
        static readonly BayPage[] DlPages = { BayPage.Play, BayPage.Join, BayPage.Wiki, BayPage.Settings };

        static Rgba Rg(Color c, float a = 1f) => c.ToRgba(a);

        /// The key that's lit: the open page's, else the one under the pointer, else PLAY.
        int DlFocus(Rect[] rows, bool live)
        {
            for (int i = 0; i < DlPages.Length; i++)
                if (bayPage == DlPages[i])
                    return i;
            if (live)
                for (int i = 0; i < rows.Length; i++)
                    if (rows[i].Contains(Event.current.mousePosition))
                        return i;
            return 0;
        }

        // --- GL strokes with a soft halo -------------------------------------------------------------------------------------

        void DlLine(V2 a, V2 b, float w, Rgba c)
        {
            Line(a, b, w + 7f, c.WithAlpha(c.A * 0.12f));
            Line(a, b, w, c);
        }

        void DlRing(V2 at, float r, float w, Rgba c, float start = 0f, float sweep = MathX.Tau)
        {
            Arc(at, r, w + 7f, c.WithAlpha(c.A * 0.12f), 48, start, sweep);
            Arc(at, r, w, c, 48, start, sweep);
        }

        /// A program's glyph, s px across: 0 play, 1 join, 2 wiki, 3 settings, 4 quit, 5 disk.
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
                case 5:
                    {
                        V2 a = c + new V2(-0.55f * h, -0.6f * h), b = c + new V2(0.4f * h, -0.6f * h), e = c + new V2(0.55f * h, -0.45f * h),
                            f = c + new V2(0.55f * h, 0.6f * h), g = c + new V2(-0.55f * h, 0.6f * h);
                        DlLine(a, b, w, col); DlLine(b, e, w, col); DlLine(e, f, w, col); DlLine(f, g, w, col); DlLine(g, a, w, col);
                        DlLine(c + new V2(-0.3f * h, -0.6f * h), c + new V2(-0.3f * h, -0.2f * h), w, col);
                        DlLine(c + new V2(-0.3f * h, -0.2f * h), c + new V2(0.25f * h, -0.2f * h), w, col);
                        DlLine(c + new V2(0.25f * h, -0.2f * h), c + new V2(0.25f * h, -0.6f * h), w, col);
                        break;
                    }
            }
        }

        /// A perspective floor of neon lines from a horizon at y0 down to y1, scrolling toward you.
        void DlGridFloor(float y0, float y1, Rgba col, float t, float spread = 2.4f)
        {
            float cx = W / 2f;
            for (int i = -14; i <= 14; i++)
            {
                float xb = cx + i * (W * spread / 28f);
                float a = col.A * (1f - Mathf.Abs(i) / 15f);
                Line(new V2(cx + i * 6f, y0), new V2(xb, y1), 1.4f, col.WithAlpha(a));
            }
            float scroll = MathX.Fmod(t * 0.35f, 1f);
            for (int k = 0; k < 14; k++)
            {
                float u = (k + scroll) / 14f;
                float y = y0 + (y1 - y0) * u * u;
                Line(new V2(0f, y), new V2(W, y), 1f + u * 1.4f, col.WithAlpha(col.A * Mathf.Clamp01(u * 1.6f)));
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

        /// The look picked: false keeps the current menu.
        bool DrawDeskLook(bool live, float t)
        {
            switch (deskLook)
            {
                case 1: DrawDeskMainframe(live, t); return true;
                case 2: DrawDeskCommand(live, t); return true;
                case 3: DrawDeskSynth(live, t); return true;
            }
            return false;
        }

        /// The bay's page in the middle, or the look's own idle screen when none is open.
        bool DlBay(bool live, float t)
        {
            if (bayPage != BayPage.None)
            {
                bayShown = bayPage;
                bayK = 1f;
                DrawBayScreen(t, live);
                return true;
            }
            bayK = 0f;
            bayShown = BayPage.None;
            return false;
        }

        // ======================================================================================================================
        // 1. NEON MAINFRAME: a glowing title over a grid floor, programs as rows with glyphs, a radar on the idle screen
        // ======================================================================================================================

        void DrawDeskMainframe(bool live, float t)
        {
            bool paint = Event.current.type == EventType.Repaint;
            Color ink = CrtStyle.Ink, gold = CrtStyle.Gold;
            if (paint)
            {
                DrawLobbyCrtBackNow(1f);
                Ui.RadialGlow(new Rect(W / 2f - 520f, -40f, 1040f, 300f), ink.WithAlpha(0.22f));
                Ui.RadialGlow(new Rect(W / 2f - 300f, 30f, 600f, 160f), gold.WithAlpha(0.08f));
            }
            if (BeginUiGl())
            {
                UiModelAt(V2.Zero, 1f);
                DlGridFloor(470f, H + 40f, Rg(ink, 0.13f), t);
                EndUiGl();
            }
            if (paint)
                for (int i = 0; i < 6; i++)  // the floor fades into the horizon
                    Ui.Fill(new Rect(0f, 470f + i * 8f, W, 8f), CrtStyle.Bg.WithAlpha(0.5f - i * 0.08f));

            // the title: a chromatic split under the phosphor, a neon rule with a spark running along it
            var tr = new Rect(0f, 58f, W, 80f);
            Ui.Label(new Rect(tr.x - 3f, tr.y, tr.width, tr.height), CrtTitleText, 60, CrtStyle.Danger.WithAlpha(0.35f), TextAnchor.MiddleCenter, true);
            Ui.Label(new Rect(tr.x + 3f, tr.y, tr.width, tr.height), CrtTitleText, 60, new Color(0.3f, 0.95f, 1f, 0.3f), TextAnchor.MiddleCenter, true);
            Ui.Label(tr, CrtTitleText, 60, Color.Lerp(ink, Color.white, 0.35f), TextAnchor.MiddleCenter, true);
            float rx0 = 330f, rx1 = W - 330f, ry = 150f;
            if (BeginUiGl())
            {
                UiModelAt(V2.Zero, 1f);
                DlLine(new V2(rx0, ry), new V2(rx1, ry), 2f, Rg(ink, 0.7f));
                float sp = rx0 + (rx1 - rx0) * MathX.Fmod(t * 0.25f, 1f);
                Line(new V2(sp - 60f, ry), new V2(sp, ry), 3f, Rg(Color.white, 0.5f));
                Circle(new V2(sp, ry), 3.5f, Rg(Color.white), 12);
                for (int s = -1; s <= 1; s += 2)
                    Circle(new V2(W / 2f + s * 330f, ry), 3f, Rg(gold), 10);
                EndUiGl();
            }
            // status chips under it
            string[] chips = { "DRIVE A  " + DlName, "BOOT OK", "4 PROGRAMS", "MAIN MENU" };
            float cw = 0f;
            foreach (var c in chips) cw += Ui.TextWidth(c, 11, true) + 34f;
            float cx = W / 2f - (cw - 12f) / 2f;
            for (int i = 0; i < chips.Length; i++)
            {
                float w = Ui.TextWidth(chips[i], 11, true) + 22f;
                var r = new Rect(cx, 166f, w, 22f);
                Ui.Fill(r, ink.WithAlpha(0.08f));
                Ui.RectEdge(r, 1f, ink.WithAlpha(0.3f));
                Color dot = i == 0 ? LampGreen : i == 1 ? ink : ink.WithAlpha(0.5f);
                if (i == 0 && Mathf.FloorToInt(t * 2f) % 2 == 1) dot = dot.WithAlpha(0.4f);
                Ui.Dot(new Rect(r.x + 7f, r.y + 8f, 6f, 6f), dot);
                Ui.Label(new Rect(r.x + 16f, r.y, w - 18f, r.height), chips[i], 11, ink.WithAlpha(0.85f), TextAnchor.MiddleLeft, true);
                cx += w + 12f;
            }

            // PROGRAMS
            DeskHeading(48f, 262f, 344f, "PROGRAMS");
            var rows = new Rect[4];
            for (int i = 0; i < 4; i++)
                rows[i] = new Rect(48f, 288f + i * 72f, 344f, 64f);
            int focus = DlFocus(rows, live);
            for (int i = 0; i < 4; i++)
            {
                var r = rows[i];
                bool on = i == focus, open = bayPage == DlPages[i];
                Color acc = i == 0 ? gold : ink;
                if (paint)
                {
                    if (on)
                    {
                        Ui.Glow(r, acc, 0.18f);
                        for (int k = 0; k < 12; k++)  // a wash fading to the right
                            Ui.Fill(new Rect(r.x + k * r.width / 12f, r.y, r.width / 12f + 1f, r.height), acc.WithAlpha(0.16f * (1f - k / 12f)));
                    }
                    else
                        Ui.Fill(r, ink.WithAlpha(0.035f));
                    Ui.RectEdge(r, 1f, acc.WithAlpha(on ? 0.55f : 0.18f));
                    Ui.Fill(new Rect(r.x, r.y, on ? 4f : 2f, r.height), acc.WithAlpha(on ? 1f : 0.35f));
                }
                Ui.Label(new Rect(r.x + 16f, r.y, 40f, r.height), "0" + (i + 1), 22, acc.WithAlpha(on ? 0.9f : 0.3f), TextAnchor.MiddleLeft, true);
                Ui.Label(new Rect(r.x + 64f, r.y + 10f, 220f, 26f), DlNames[i], i == 0 ? 22 : 19, on ? Color.Lerp(acc, Color.white, 0.3f) : acc.WithAlpha(0.8f), TextAnchor.MiddleLeft, true);
                Ui.Label(new Rect(r.x + 64f, r.y + 36f, 240f, 16f), DlDescs[i], 11, CrtStyle.Desc.WithAlpha(on ? 0.9f : 0.55f), TextAnchor.MiddleLeft, true);
                if (on)
                {
                    float nudge = Mathf.Sin(t * 5f) * 3f;
                    Ui.Label(new Rect(r.xMax - 84f + nudge, r.y, 20f, r.height), open ? "▾" : "›", 20, acc, TextAnchor.MiddleCenter, true);
                }
                if (live && Ui.HitArea(r))
                    DeskMenuPick(DlPages[i]);
            }
            if (BeginUiGl())
            {
                UiModelAt(V2.Zero, 1f);
                for (int i = 0; i < 4; i++)
                {
                    bool on = i == focus;
                    Color acc = i == 0 ? gold : ink;
                    DlGlyph(i, new V2(rows[i].xMax - 34f, rows[i].center.y), 30f, Rg(acc, on ? 1f : 0.45f), t);
                }
                EndUiGl();
            }
            var quit = new Rect(48f, 614f, 344f, 50f);
            bool qh = live && quit.Contains(Event.current.mousePosition);
            if (paint)
            {
                Ui.Fill(quit, CrtStyle.Danger.WithAlpha(qh ? 0.16f : 0.06f));
                Ui.RectEdge(quit, 1f, CrtStyle.Danger.WithAlpha(qh ? 0.7f : 0.35f));
            }
            Ui.Label(new Rect(quit.x + 52f, quit.y, 200f, quit.height), "QUIT", 16, CrtStyle.Danger.WithAlpha(qh ? 1f : 0.75f), TextAnchor.MiddleLeft, true);
            Ui.Label(new Rect(quit.xMax - 130f, quit.y, 116f, quit.height), "ESC", 11, CrtStyle.Danger.WithAlpha(0.5f), TextAnchor.MiddleRight, true);
            if (BeginUiGl())
            {
                UiModelAt(V2.Zero, 1f);
                DlGlyph(4, new V2(quit.x + 26f, quit.center.y), 22f, Rg(CrtStyle.Danger, qh ? 1f : 0.7f), t);
                EndUiGl();
            }
            if (live && Ui.HitArea(quit))
                QuitWithSound();

            // SCREEN: the bay's pages; idle, a radar sweeping an empty arena
            DeskHeading(BayRect.x, 262f, BayRect.width, "SCREEN");
            if (paint)
            {
                Ui.Fill(BayRect, new Color(0.01f, 0.02f, 0.06f, 0.85f));
                Ui.RectEdge(BayRect, 1f, ink.WithAlpha(0.35f));
            }
            if (!DlBay(live, t))
                DlRadar(BayRect, t, "SELECT A PROGRAM");
            if (BeginUiGl())
            {
                HoloCorners(BayRect, 0.9f, 6f, 26f);
                EndUiGl();
            }

            // PROFILE and DRIVE A
            DeskHeading(886f, 262f, 346f, "PROFILE");
            DlProfileCard(new Rect(886f, 288f, 346f, 150f), live, t, ink, gold);
            DeskHeading(886f, 462f, 346f, "DRIVE A");
            DlDrive(new Rect(886f, 488f, 346f, 176f), live, t, ink);
            DrawMenuSecondary(t, live);
            if (paint)
                DrawLobbyCrtGlassNow(t, 1f);
        }

        /// The idle screen: a radar sweep over an empty octagon arena, with a few blips, and a prompt.
        void DlRadar(Rect r, float t, string prompt)
        {
            Color ink = CrtStyle.Ink;
            var c = new V2(r.center.x, r.y + r.height * 0.43f);
            float R = r.height * 0.34f;
            if (BeginUiGl())
            {
                UiModelAt(V2.Zero, 1f);
                for (int k = 1; k <= 3; k++)
                    Arc(c, R * k / 3f, 1.2f, Rg(ink, 0.25f), 64);
                Line(c + new V2(-R - 14f, 0f), c + new V2(R + 14f, 0f), 1f, Rg(ink, 0.2f));
                Line(c + new V2(0f, -R - 14f), c + new V2(0f, R + 14f), 1f, Rg(ink, 0.2f));
                for (int i = 0; i < 8; i++)  // the arena's octagon
                {
                    V2 a = c + V2.FromAngle(MathX.Tau * (i + 0.5f) / 8f) * R * 0.82f, b = c + V2.FromAngle(MathX.Tau * (i + 1.5f) / 8f) * R * 0.82f;
                    Line(a, b, 1.4f, Rg(ink, 0.45f));
                }
                float sweep = t * 1.3f;
                for (int k = 0; k < 24; k++)  // the beam's fading tail
                {
                    float a0 = sweep - k * 0.035f, a1 = a0 - 0.035f;
                    SetColor(Rg(ink, 0.32f * (1f - k / 24f)));
                    Tri(c, c + V2.FromAngle(a0) * R, c + V2.FromAngle(a1) * R);
                }
                DlLine(c, c + V2.FromAngle(sweep) * R, 2f, Rg(Color.Lerp(ink, Color.white, 0.4f)));
                for (int i = 0; i < 6; i++)
                {
                    float ang = i * 2.39f + 0.7f, dist = R * (0.25f + 0.11f * i);
                    float since = MathX.Fmod(sweep - ang, MathX.Tau);
                    float a = Mathf.Clamp01(1f - since / 3.5f);
                    var p = c + V2.FromAngle(ang) * dist;
                    Rgba col = i == 2 ? Rg(CrtStyle.Gold, a) : i == 4 ? Rg(CrtStyle.Danger, a) : Rg(ink, a);
                    Circle(p, 7f, col.WithAlpha(a * 0.2f), 14);
                    Circle(p, 3f, col, 10);
                }
                Circle(c, 3f, Rg(Color.white), 10);
                EndUiGl();
            }
            DkTitle(new Rect(r.x, r.yMax - 92f, r.width, 28f), prompt, 20, null, TextAnchor.MiddleCenter);
            DlKeyHints(new V2(r.center.x, r.yMax - 46f), t);
        }

        /// The 1-4 keys as little keycaps in a centred row.
        void DlKeyHints(V2 at, float t)
        {
            string[] ks = { "PLAY", "JOIN", "WIKI", "SET" };
            float total = 0f;
            for (int i = 0; i < 4; i++) total += 24f + Ui.TextWidth(ks[i], 11, true) + 18f;
            float x = at.X - (total - 18f) / 2f;
            for (int i = 0; i < 4; i++)
            {
                var k = new Rect(x, at.Y - 11f, 20f, 22f);
                Ui.Fill(k, CrtStyle.Ink.WithAlpha(0.14f));
                Ui.RectEdge(k, 1f, CrtStyle.Ink.WithAlpha(0.5f));
                Ui.Fill(new Rect(k.x, k.yMax - 3f, k.width, 3f), CrtStyle.Ink.WithAlpha(0.3f));
                Ui.Label(k, (i + 1).ToString(), 12, CrtStyle.Ink, TextAnchor.MiddleCenter, true);
                float tw = Ui.TextWidth(ks[i], 11, true);
                Ui.Label(new Rect(k.xMax + 6f, k.y, tw + 4f, k.height), ks[i], 11, CrtStyle.Ink.WithAlpha(0.7f), TextAnchor.MiddleLeft, true);
                x = k.xMax + 6f + tw + 18f;
            }
            if (Mathf.FloorToInt(t * 1.6f) % 2 == 0)
                Ui.Fill(new Rect(x - 10f, at.Y + 4f, 9f, 2f), CrtStyle.Ink);
        }

        /// The profile: the figure in its XP ring, name, title and rank, three record numbers.
        void DlProfileCard(Rect r, bool live, float t, Color ink, Color gold)
        {
            var p = Profile.Current;
            bool hover = live && r.Contains(Event.current.mousePosition);
            if (Event.current.type == EventType.Repaint)
            {
                Ui.Fill(r, new Color(0.02f, 0.04f, 0.1f, 0.85f));
                Ui.RadialGlow(new Rect(r.x - 30f, r.y - 30f, 160f, 160f), ink.WithAlpha(0.18f));
                Ui.RectEdge(r, 1f, ink.WithAlpha(hover ? 0.7f : 0.35f));
            }
            var c = new V2(r.x + 52f, r.y + 52f);
            if (BeginUiGl())
            {
                UiModelAt(V2.Zero, 1f);
                DlAvatarRing(c, 34f, t, gold);
                EndUiGl();
            }
            string name = DlName;
            int size = 22;
            while (size > 12 && Ui.TextWidth(name, size, true) + 6f > r.width - 120f)
                size--;
            Ui.Label(new Rect(r.x + 102f, r.y + 18f, r.width - 112f, 26f), name, size, Color.Lerp(ink, Color.white, 0.6f), TextAnchor.MiddleLeft, true);
            Ui.Label(new Rect(r.x + 102f, r.y + 46f, r.width - 112f, 16f), Rank.Title(p.RankNow).ToUpperInvariant(), 11, gold, TextAnchor.MiddleLeft, true);
            Ui.Label(new Rect(r.x + 102f, r.y + 64f, r.width - 112f, 16f), "RANK " + p.RankNow + "  ·  " + Mathf.RoundToInt(Rank.Of(p.Xp).Fraction * 100f) + "% TO NEXT", 11, ink.WithAlpha(0.7f), TextAnchor.MiddleLeft, true);
            // three numbers along the foot
            string[] lab = { "RUNS", "WINS", "BEST WAVE" };
            int[] val = { p.RunsStarted, p.RunsWon, p.BestWave };
            float sw = (r.width - 28f) / 3f;
            for (int i = 0; i < 3; i++)
            {
                var s = new Rect(r.x + 14f + i * sw, r.y + 100f, sw - 8f, 38f);
                if (Event.current.type == EventType.Repaint)
                    Ui.Fill(s, ink.WithAlpha(0.07f));
                Ui.Label(new Rect(s.x + 8f, s.y + 2f, s.width - 10f, 20f), val[i].ToString(), 16, Color.Lerp(ink, Color.white, 0.5f), TextAnchor.MiddleLeft, true);
                Ui.Label(new Rect(s.x + 8f, s.y + 20f, s.width - 10f, 14f), lab[i], 9, ink.WithAlpha(0.6f), TextAnchor.MiddleLeft, true);
            }
            Ui.Label(new Rect(r.xMax - 120f, r.y + 6f, 110f, 14f), "PROFILE  ›", 10, ink.WithAlpha(hover ? 1f : 0.5f), TextAnchor.MiddleRight, true);
            if (live && Ui.HitArea(r))
                OpenProfile();
        }

        /// The drive: a disk half in its slot with the profile's name on the label, the read lamp, and EJECT.
        void DlDrive(Rect r, bool live, float t, Color ink)
        {
            bool paint = Event.current.type == EventType.Repaint;
            var slot = new Rect(r.x, r.y, r.width, 96f);
            if (paint)
            {
                Ui.Fill(slot, new Color(0.02f, 0.035f, 0.08f, 0.9f));
                Ui.RectEdge(slot, 1f, ink.WithAlpha(0.3f));
                // the disk, sticking out of the slot
                var disk = new Rect(slot.x + 70f, slot.y + 14f, 150f, 50f);
                Ui.Fill(disk, new Color(0.12f, 0.15f, 0.24f));
                Ui.Fill(new Rect(disk.x + 18f, disk.y, 58f, 20f), new Color(0.55f, 0.6f, 0.7f));  // the shutter
                Ui.Fill(new Rect(disk.x + 50f, disk.y + 4f, 12f, 12f), new Color(0.2f, 0.23f, 0.32f));
                var label = new Rect(disk.x + 10f, disk.y + 26f, disk.width - 20f, 22f);
                Ui.Fill(label, new Color(0.93f, 0.92f, 0.86f));
                Ui.Fill(new Rect(label.x, label.y, label.width, 3f), CrtStyle.Gold);
                // the slot's lip over it
                Ui.Fill(new Rect(slot.x + 50f, slot.y + 58f, 190f, 10f), new Color(0.01f, 0.01f, 0.02f));
                Ui.Fill(new Rect(slot.x + 50f, slot.y + 68f, 190f, 2f), ink.WithAlpha(0.35f));
                bool blink = Mathf.FloorToInt(t * 3f) % 4 == 0;
                Ui.Glow(new Rect(slot.xMax - 40f, slot.y + 60f, 10f, 6f), LampGreen, blink ? 0.6f : 0.25f);
                Ui.Fill(new Rect(slot.xMax - 40f, slot.y + 60f, 10f, 6f), LampGreen.WithAlpha(blink ? 1f : 0.7f));
            }
            Ui.Label(new Rect(slot.x + 82f, slot.y + 40f, 126f, 22f), DlName, 12, new Color(0.1f, 0.12f, 0.2f), TextAnchor.MiddleLeft, true);
            Ui.Label(new Rect(slot.x + 12f, slot.y + 74f, 200f, 18f), "DISK READY", 11, LampGreen, TextAnchor.MiddleLeft, true);
            Ui.Label(new Rect(slot.xMax - 120f, slot.y + 74f, 108f, 18f), "1.44 MB", 10, ink.WithAlpha(0.5f), TextAnchor.MiddleRight, true);
            var ej = new Rect(r.x, slot.yMax + 14f, r.width, 50f);
            bool eh = live && ej.Contains(Event.current.mousePosition);
            if (paint)
            {
                Ui.Fill(ej, DriveAmber.WithAlpha(eh ? 0.18f : 0.07f));
                Ui.RectEdge(ej, 1f, DriveAmber.WithAlpha(eh ? 0.8f : 0.4f));
            }
            Ui.Label(new Rect(ej.x + 50f, ej.y, 200f, ej.height), "EJECT DISK", 16, DriveAmber.WithAlpha(eh ? 1f : 0.85f), TextAnchor.MiddleLeft, true);
            Ui.Label(new Rect(ej.xMax - 120f, ej.y, 108f, ej.height), "DEL", 11, DriveAmber.WithAlpha(0.55f), TextAnchor.MiddleRight, true);
            if (BeginUiGl())
            {
                UiModelAt(V2.Zero, 1f);
                var c = new V2(ej.x + 26f, ej.center.y);
                DlLine(c + new V2(-9f, 3f), c + new V2(0f, -7f), 2f, Rg(DriveAmber));
                DlLine(c + new V2(0f, -7f), c + new V2(9f, 3f), 2f, Rg(DriveAmber));
                DlLine(c + new V2(-9f, 8f), c + new V2(9f, 8f), 2f, Rg(DriveAmber));
                EndUiGl();
            }
            if (live && Ui.HitArea(ej) && EjectAvailable)
                StartProfEject();
        }

        // ======================================================================================================================
        // 2. COMMAND DECK: a header bar, a welcome banner with records, programs as big glyph tiles, a status footer
        // ======================================================================================================================

        void DrawDeskCommand(bool live, float t)
        {
            bool paint = Event.current.type == EventType.Repaint;
            Color ink = CrtStyle.Ink, gold = CrtStyle.Gold;
            var p = Profile.Current;
            if (paint)
            {
                DrawLobbyCrtBackNow(1f);
                // a faint dot grid
                for (int y = 0; y < 18; y++)
                    for (int x = 0; x < 32; x++)
                        Ui.Fill(new Rect(20f + x * 40f, 20f + y * 40f, 1.5f, 1.5f), ink.WithAlpha(0.12f));
                // the header bar
                Ui.Fill(new Rect(0f, 28f, W, 64f), new Color(0.02f, 0.04f, 0.1f, 0.9f));
                for (int k = 0; k < 20; k++)
                    Ui.Fill(new Rect(W / 2f - (k + 1) * 32f, 91f, 64f * (k + 1), 1f), ink.WithAlpha(0.04f));
                Ui.Fill(new Rect(0f, 91f, W, 1f), ink.WithAlpha(0.25f));
            }
            // the logo: a hexagon with a chevron, and the title beside it
            if (BeginUiGl())
            {
                UiModelAt(V2.Zero, 1f);
                var lc = new V2(78f, 60f);
                var pts = new V2[6];
                for (int i = 0; i < 6; i++) pts[i] = lc + V2.FromAngle(MathX.Tau * i / 6f + t * 0.3f) * 20f;
                for (int i = 0; i < 6; i++) DlLine(pts[i], pts[(i + 1) % 6], 2f, Rg(ink));
                DlLine(lc + new V2(-8f, -6f), lc + new V2(0f, 6f), 2.4f, Rg(gold));
                DlLine(lc + new V2(0f, 6f), lc + new V2(8f, -6f), 2.4f, Rg(gold));
                EndUiGl();
            }
            Ui.Label(new Rect(112f, 36f, 400f, 30f), "VECTOR SECTOR", 26, Color.Lerp(ink, Color.white, 0.4f), TextAnchor.MiddleLeft, true);
            Ui.Label(new Rect(114f, 64f, 400f, 18f), "A  R  E  N  A     ·     M A I N   M E N U", 11, gold, TextAnchor.MiddleLeft, true);
            // right of the header: lamps and the clock
            string clock = System.DateTime.Now.ToString("HH:mm");
            Ui.Label(new Rect(W - 160f, 36f, 112f, 30f), clock, 24, Color.Lerp(ink, Color.white, 0.4f), TextAnchor.MiddleRight, true);
            Ui.Label(new Rect(W - 260f, 64f, 212f, 18f), "ARENA OS  ·  CRT-14  ·  ONLINE", 10, ink.WithAlpha(0.55f), TextAnchor.MiddleRight, true);
            string[] lamps = { "PWR", "DISK", "NET" };
            for (int i = 0; i < 3; i++)
            {
                float lx = W - 470f + i * 66f;
                Color lc = i == 1 ? (Mathf.FloorToInt(t * 3f) % 3 == 0 ? DriveAmber : DriveAmber.WithAlpha(0.4f)) : LampGreen;
                if (paint)
                {
                    Ui.Glow(new Rect(lx, 55f, 8f, 8f), lc, 0.4f);
                    Ui.Dot(new Rect(lx, 55f, 8f, 8f), lc);
                }
                Ui.Label(new Rect(lx + 13f, 49f, 50f, 20f), lamps[i], 10, ink.WithAlpha(0.7f), TextAnchor.MiddleLeft, true);
            }

            // the welcome banner
            var ban = new Rect(48f, 116f, W - 96f, 134f);
            if (paint)
            {
                Ui.Fill(ban, new Color(0.02f, 0.05f, 0.13f, 0.75f));
                for (int k = 0; k < 16; k++)
                    Ui.Fill(new Rect(ban.x + k * ban.width / 16f, ban.y, ban.width / 16f + 1f, ban.height), ink.WithAlpha(0.09f * (1f - k / 16f)));
                Ui.RectEdge(ban, 1f, ink.WithAlpha(0.3f));
                Ui.Fill(new Rect(ban.x, ban.y, 4f, ban.height), gold);
            }
            if (BeginUiGl())  // a big glyph-disk watermark at the banner's right
            {
                UiModelAt(V2.Zero, 1f);
                var ac = new V2(ban.x + 70f, ban.center.y);
                DlAvatarRing(ac, 42f, t, gold);
                EndUiGl();
            }
            Ui.Label(new Rect(ban.x + 130f, ban.y + 22f, 500f, 18f), "WELCOME BACK", 12, gold, TextAnchor.MiddleLeft, true);
            Ui.Label(new Rect(ban.x + 130f, ban.y + 40f, 500f, 44f), DlName, 38, Color.Lerp(ink, Color.white, 0.6f), TextAnchor.MiddleLeft, true);
            Ui.Label(new Rect(ban.x + 130f, ban.y + 86f, 500f, 18f), Rank.Title(p.RankNow).ToUpperInvariant() + "  ·  RANK " + p.RankNow, 12, ink.WithAlpha(0.8f), TextAnchor.MiddleLeft, true);
            var xb = new Rect(ban.x + 130f, ban.y + 110f, 300f, 5f);
            if (paint)
            {
                Ui.Fill(xb, ink.WithAlpha(0.15f));
                Ui.Fill(new Rect(xb.x, xb.y, xb.width * Mathf.Clamp01(Rank.Of(p.Xp).Fraction), xb.height), gold);
            }
            string[] lab = { "RUNS", "WINS", "BEST WAVE", "BEST SCORE" };
            int[] val = { p.RunsStarted, p.RunsWon, p.BestWave, p.BestScore };
            for (int i = 0; i < 4; i++)
            {
                var s = new Rect(ban.x + 560f + i * 118f, ban.y + 30f, 104f, 74f);
                if (paint)
                {
                    Ui.Fill(s, ink.WithAlpha(0.06f));
                    Ui.Fill(new Rect(s.x, s.yMax - 2f, s.width, 2f), (i == 0 ? gold : ink).WithAlpha(0.6f));
                }
                Ui.Label(new Rect(s.x, s.y + 10f, s.width, 32f), val[i].ToString(), 28, Color.Lerp(ink, Color.white, 0.5f), TextAnchor.MiddleCenter, true);
                Ui.Label(new Rect(s.x, s.y + 44f, s.width, 16f), lab[i], 10, ink.WithAlpha(0.6f), TextAnchor.MiddleCenter, true);
            }
            if (live && Ui.HitArea(new Rect(ban.x, ban.y, 520f, ban.height)))
                OpenProfile();

            // PROGRAMS as tiles, two by two
            DeskHeading(48f, 262f, 344f, "PROGRAMS");
            var tiles = new Rect[4];
            for (int i = 0; i < 4; i++)
                tiles[i] = new Rect(48f + (i % 2) * 176f, 288f + (i / 2) * 140f, 168f, 132f);
            int focus = DlFocus(tiles, live);
            for (int i = 0; i < 4; i++)
            {
                var r = tiles[i];
                bool on = i == focus;
                Color acc = i == 0 ? gold : ink;
                if (paint)
                {
                    if (on) Ui.Glow(r, acc, 0.22f);
                    Ui.Fill(r, new Color(0.02f, 0.04f, 0.1f, 0.85f));
                    Ui.RadialGlow(new Rect(r.x, r.y - 10f, r.width, r.height * 0.9f), acc.WithAlpha(on ? 0.22f : 0.07f));
                    Ui.RectEdge(r, 1f, acc.WithAlpha(on ? 0.75f : 0.25f));
                    if (on) Ui.Fill(new Rect(r.x, r.yMax - 3f, r.width, 3f), acc);
                }
                Ui.Label(new Rect(r.x + 10f, r.y + 6f, 30f, 16f), (i + 1).ToString(), 11, acc.WithAlpha(0.6f), TextAnchor.MiddleLeft, true);
                Ui.Label(new Rect(r.x, r.y + 84f, r.width, 24f), DlNames[i], 17, on ? Color.Lerp(acc, Color.white, 0.35f) : acc.WithAlpha(0.8f), TextAnchor.MiddleCenter, true);
                Ui.Label(new Rect(r.x + 6f, r.y + 106f, r.width - 12f, 14f), DlDescs[i], 9, CrtStyle.Desc.WithAlpha(on ? 0.85f : 0.45f), TextAnchor.MiddleCenter, true);
                if (live && Ui.HitArea(r))
                    DeskMenuPick(DlPages[i]);
            }
            if (BeginUiGl())
            {
                UiModelAt(V2.Zero, 1f);
                for (int i = 0; i < 4; i++)
                {
                    bool on = i == focus;
                    float bob = on ? Mathf.Sin(t * 3f) * 2f : 0f;
                    DlGlyph(i, new V2(tiles[i].center.x, tiles[i].y + 48f + bob), 46f, Rg(i == 0 ? gold : ink, on ? 1f : 0.55f), t);
                }
                EndUiGl();
            }

            // SCREEN
            DeskHeading(BayRect.x, 262f, BayRect.width, "SCREEN");
            if (paint)
            {
                Ui.Fill(BayRect, new Color(0.01f, 0.02f, 0.06f, 0.85f));
                Ui.RectEdge(BayRect, 1f, ink.WithAlpha(0.35f));
            }
            if (!DlBay(live, t))
                DlRadar(BayRect, t, "SELECT A PROGRAM");

            // right: drive and the system panel
            DeskHeading(886f, 262f, 346f, "DRIVE A");
            DlDrive(new Rect(886f, 288f, 346f, 176f), live, t, ink);
            DeskHeading(886f, 490f, 346f, "SYSTEM");
            var sys = new Rect(886f, 516f, 346f, 148f);
            if (paint)
            {
                Ui.Fill(sys, new Color(0.02f, 0.035f, 0.08f, 0.85f));
                Ui.RectEdge(sys, 1f, ink.WithAlpha(0.3f));
            }
            string[] meters = { "CPU", "MEM", "SIGNAL" };
            for (int i = 0; i < 3; i++)
            {
                float v = 0.35f + 0.25f * Mathf.Sin(t * (0.9f + i * 0.7f) + i * 2f) + 0.1f * Mathf.Sin(t * 5.3f + i);
                if (i == 2) v = 0.86f + 0.04f * Mathf.Sin(t * 2f);
                float y = sys.y + 20f + i * 30f;
                Ui.Label(new Rect(sys.x + 14f, y, 60f, 16f), meters[i], 10, ink.WithAlpha(0.7f), TextAnchor.MiddleLeft, true);
                for (int s = 0; s < 20; s++)
                {
                    bool lit = s < Mathf.RoundToInt(v * 20f);
                    Color sc = s >= 16 ? DriveAmber : ink;
                    if (paint) Ui.Fill(new Rect(sys.x + 76f + s * 11f, y + 3f, 8f, 10f), sc.WithAlpha(lit ? 0.85f : 0.12f));
                }
                Ui.Label(new Rect(sys.xMax - 50f, y, 38f, 16f), Mathf.RoundToInt(v * 100f) + "%", 10, ink.WithAlpha(0.8f), TextAnchor.MiddleRight, true);
            }
            var quit = new Rect(sys.x + 14f, sys.yMax - 38f, sys.width - 28f, 28f);
            bool qh = live && quit.Contains(Event.current.mousePosition);
            if (paint)
            {
                Ui.Fill(quit, CrtStyle.Danger.WithAlpha(qh ? 0.2f : 0.08f));
                Ui.RectEdge(quit, 1f, CrtStyle.Danger.WithAlpha(qh ? 0.8f : 0.4f));
            }
            Ui.Label(quit, "POWER OFF  ·  ESC", 12, CrtStyle.Danger.WithAlpha(qh ? 1f : 0.8f), TextAnchor.MiddleCenter, true);
            if (live && Ui.HitArea(quit))
                QuitWithSound();

            // the footer: a status line
            if (paint)
                Ui.Fill(new Rect(0f, 676f, W, 1f), ink.WithAlpha(0.15f));
            Ui.Label(new Rect(48f, 682f, 700f, 20f), "1-4 PROGRAMS   ·   DEL EJECT   ·   ESC POWER OFF   ·   F1 DEV", 10, ink.WithAlpha(0.5f), TextAnchor.MiddleLeft, true);
            Ui.Label(new Rect(W - 548f, 682f, 500f, 20f), "READY" + (Mathf.FloorToInt(t * 1.6f) % 2 == 0 ? " _" : "  "), 10, LampGreen.WithAlpha(0.8f), TextAnchor.MiddleRight, true);
            DrawMenuSecondary(t, live);
            if (paint)
                DrawLobbyCrtGlassNow(t, 1f);
        }

        // ======================================================================================================================
        // 3. SYNTHWAVE HORIZON: a striped sun behind a chrome title, a neon grid floor, slanted program keys on glass
        // ======================================================================================================================

        void DrawDeskSynth(bool live, float t)
        {
            bool paint = Event.current.type == EventType.Repaint;
            Color ink = CrtStyle.Ink, gold = CrtStyle.Gold, hot = new Color(1f, 0.35f, 0.62f);
            if (paint)
            {
                // the sky: navy at the top to a dusky violet at the horizon
                for (int i = 0; i < 24; i++)
                {
                    float u = i / 23f;
                    Ui.Fill(new Rect(0f, i * 15f, W, 16f), Color.Lerp(new Color(0.015f, 0.02f, 0.07f), new Color(0.16f, 0.05f, 0.2f), u * u));
                }
                Ui.Fill(new Rect(0f, 360f, W, H - 360f), new Color(0.02f, 0.01f, 0.05f));
                Ui.RadialGlow(new Rect(W / 2f - 520f, 150f, 1040f, 420f), hot.WithAlpha(0.22f));
                for (int i = 0; i < 40; i++)  // stars
                {
                    float sx = Hash(i * 7 + 3) * W, sy = Hash(i * 13 + 1) * 300f;
                    float tw = 0.3f + 0.5f * Mathf.Abs(Mathf.Sin(t * (0.6f + Hash(i * 5 + 2) * 1.5f) + i));
                    Ui.Fill(new Rect(sx, sy, 2f, 2f), Color.white.WithAlpha(tw * 0.6f));
                }
            }
            if (BeginUiGl())
            {
                UiModelAt(V2.Zero, 1f);
                // the sun: gold at the top to pink, cut by bands that thicken toward the horizon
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
                    var col = Color.Lerp(gold, hot, u);
                    SetColor(Rg(col, 0.95f));
                    Quad(new V2(sc.X - hw, y0), new V2(sc.X + hw, y0), new V2(sc.X + hw, y1), new V2(sc.X - hw, y1));
                }
                // wireframe mountains on the horizon
                float[] hx = { 0f, 90f, 170f, 250f, 330f, 420f, 470f };
                float[] hy = { 360f, 300f, 335f, 270f, 320f, 290f, 360f };
                for (int side = -1; side <= 1; side += 2)
                    for (int i = 0; i < hx.Length - 1; i++)
                    {
                        float xa = side < 0 ? hx[i] : W - hx[i], xb2 = side < 0 ? hx[i + 1] : W - hx[i + 1];
                        SetColor(new Rgba(0.04f, 0.02f, 0.08f, 1f));
                        Quad(new V2(xa, hy[i]), new V2(xb2, hy[i + 1]), new V2(xb2, 361f), new V2(xa, 361f));
                        Line(new V2(xa, hy[i]), new V2(xb2, hy[i + 1]), 1.6f, Rg(ink, 0.7f));
                    }
                DlGridFloor(360f, H + 60f, Rg(hot, 0.5f), t, 3.2f);
                Line(new V2(0f, 360f), new V2(W, 360f), 2f, Rg(hot, 0.9f));
                Line(new V2(0f, 360f), new V2(W, 360f), 10f, Rg(hot, 0.15f));
                EndUiGl();
            }

            // the chrome title
            var tr = new Rect(0f, 40f, W, 90f);
            for (int k = 6; k >= 1; k--)
                Ui.Label(new Rect(tr.x + k * 0.8f, tr.y + k, tr.width, tr.height), "VECTOR SECTOR", 72, Color.Lerp(hot, new Color(0.2f, 0.02f, 0.2f), k / 6f), TextAnchor.MiddleCenter, true);
            Ui.Label(tr, "VECTOR SECTOR", 72, new Color(1f, 0.78f, 0.9f), TextAnchor.MiddleCenter, true);
            GUI.BeginGroup(new Rect(tr.x, tr.y, tr.width, tr.height * 0.5f + 2f));  // chrome: the top half pale, the bottom half pink
            Ui.Label(new Rect(0f, 0f, tr.width, tr.height), "VECTOR SECTOR", 72, new Color(0.9f, 0.96f, 1f), TextAnchor.MiddleCenter, true);
            GUI.EndGroup();
            var ar = new Rect(0f, 140f, W, 40f);
            for (int k = 0; k < 4; k++)
                Ui.Label(new Rect(ar.x + (k % 2 == 0 ? -2f : 2f), ar.y + (k < 2 ? -2f : 2f), ar.width, ar.height), "A  R  E  N  A", 30, new Color(0.15f, 0.02f, 0.15f, 0.9f), TextAnchor.MiddleCenter, true);
            Ui.Label(ar, "A  R  E  N  A", 30, Color.white, TextAnchor.MiddleCenter, true);

            // the programs: slanted keys on the left, on glass
            var glassL = new Rect(36f, 250f, 372f, 432f);
            var glassR = new Rect(874f, 250f, 370f, 432f);
            if (paint)
            {
                foreach (var g in new[] { glassL, glassR })
                {
                    Ui.Fill(g, new Color(0.03f, 0.02f, 0.08f, 0.72f));
                    Ui.RectEdge(g, 1f, hot.WithAlpha(0.35f));
                    Ui.Fill(new Rect(g.x, g.y, g.width, 2f), hot.WithAlpha(0.8f));
                }
                Ui.Fill(new Rect(BayRect.x - 12f, BayRect.y - 38f, BayRect.width + 24f, BayRect.height + 56f), new Color(0.03f, 0.02f, 0.08f, 0.72f));
            }
            DkTitle(new Rect(glassL.x + 14f, glassL.y + 10f, 200f, 16f), "SELECT PROGRAM", 11, hot);
            var rows = new Rect[4];
            for (int i = 0; i < 4; i++)
                rows[i] = new Rect(glassL.x + 26f + i * 5f, glassL.y + 40f + i * 70f, 300f, 58f);
            int focus = DlFocus(rows, live);
            if (BeginUiGl())
            {
                UiModelAt(V2.Zero, 1f);
                for (int i = 0; i < 4; i++)
                {
                    var r = rows[i];
                    bool on = i == focus;
                    Color acc = on ? (i == 0 ? gold : hot) : ink;
                    float sk = 14f;
                    V2 a = new V2(r.x + sk, r.y), b = new V2(r.xMax + sk, r.y), c = new V2(r.xMax - sk, r.yMax), d = new V2(r.x - sk, r.yMax);
                    if (on)
                    {
                        SetColor(Rg(acc, 0.22f));
                        Quad(a, b, c, d);
                        SetColor(Rg(acc, 0.9f));
                        Quad(a, new V2(a.X + 8f, a.Y), new V2(d.X + 8f, d.Y), d);
                    }
                    else
                    {
                        SetColor(Rg(ink, 0.05f));
                        Quad(a, b, c, d);
                    }
                    var rim = Rg(acc, on ? 1f : 0.35f);
                    DlLine(a, b, 1.5f, rim); DlLine(b, c, 1.5f, rim); DlLine(c, d, 1.5f, rim); DlLine(d, a, 1.5f, rim);
                    DlGlyph(i, new V2(r.x + 40f, r.center.y), 28f, Rg(acc, on ? 1f : 0.55f), t);
                }
                EndUiGl();
            }
            for (int i = 0; i < 4; i++)
            {
                var r = rows[i];
                bool on = i == focus;
                Color acc = on ? (i == 0 ? gold : hot) : ink;
                Ui.Label(new Rect(r.x + 70f, r.y + 8f, 200f, 26f), DlNames[i], 20, on ? Color.white : acc.WithAlpha(0.8f), TextAnchor.MiddleLeft, true);
                Ui.Label(new Rect(r.x + 70f, r.y + 32f, 230f, 16f), DlDescs[i], 10, (on ? acc : ink).WithAlpha(on ? 0.95f : 0.5f), TextAnchor.MiddleLeft, true);
                Ui.Label(new Rect(r.xMax - 40f, r.y, 30f, r.height), (i + 1).ToString(), 16, acc.WithAlpha(on ? 1f : 0.35f), TextAnchor.MiddleCenter, true);
                if (live && Ui.HitArea(r))
                    DeskMenuPick(DlPages[i]);
            }
            var quit = new Rect(glassL.x + 22f, glassL.yMax - 62f, 140f, 40f);
            bool qh = live && quit.Contains(Event.current.mousePosition);
            if (paint)
            {
                Ui.Fill(quit, CrtStyle.Danger.WithAlpha(qh ? 0.25f : 0.1f));
                Ui.RectEdge(quit, 1f, CrtStyle.Danger.WithAlpha(qh ? 0.9f : 0.5f));
            }
            Ui.Label(new Rect(quit.x + 34f, quit.y, quit.width - 40f, quit.height), "QUIT", 14, CrtStyle.Danger, TextAnchor.MiddleLeft, true);
            if (BeginUiGl())
            {
                UiModelAt(V2.Zero, 1f);
                DlGlyph(4, new V2(quit.x + 18f, quit.center.y), 18f, Rg(CrtStyle.Danger), t);
                EndUiGl();
            }
            if (live && Ui.HitArea(quit))
                QuitWithSound();
            Ui.Label(new Rect(quit.xMax + 10f, quit.y, glassL.xMax - quit.xMax - 24f, quit.height), "1-4 SELECT  ·  ESC QUIT", 10, ink.WithAlpha(0.5f), TextAnchor.MiddleRight, true);

            // the screen
            DkTitle(new Rect(BayRect.x, BayRect.y - 30f, 200f, 16f), "NOW PLAYING", 11, hot);
            if (paint)
            {
                Ui.Fill(BayRect, new Color(0.02f, 0.01f, 0.05f, 0.9f));
                Ui.RectEdge(BayRect, 1f, hot.WithAlpha(0.4f));
            }
            if (!DlBay(live, t))
            {
                var c = BayRect;
                if (BeginUiGl())  // a spinning wireframe disk
                {
                    UiModelAt(V2.Zero, 1f);
                    var cc = new V2(c.center.x, c.y + 150f);
                    float sq = Mathf.Abs(Mathf.Cos(t * 0.9f));
                    var pts = new V2[] { new V2(-1f, -1f), new V2(0.75f, -1f), new V2(1f, -0.75f), new V2(1f, 1f), new V2(-1f, 1f) };
                    for (int i = 0; i < pts.Length; i++)
                    {
                        V2 a = pts[i], b = pts[(i + 1) % pts.Length];
                        DlLine(cc + new V2(a.X * 80f * sq, a.Y * 80f), cc + new V2(b.X * 80f * sq, b.Y * 80f), 2f, Rg(hot));
                    }
                    var sh = new[] { new V2(-0.5f, -1f), new V2(-0.5f, -0.45f), new V2(0.45f, -0.45f), new V2(0.45f, -1f) };
                    for (int i = 0; i < 3; i++)
                        DlLine(cc + new V2(sh[i].X * 80f * sq, sh[i].Y * 80f), cc + new V2(sh[i + 1].X * 80f * sq, sh[i + 1].Y * 80f), 2f, Rg(gold));
                    DlLine(cc + new V2(-0.65f * 80f * sq, 0.1f * 80f), cc + new V2(0.65f * 80f * sq, 0.1f * 80f), 1.5f, Rg(ink, 0.6f));
                    DlLine(cc + new V2(-0.65f * 80f * sq, 0.85f * 80f), cc + new V2(0.65f * 80f * sq, 0.85f * 80f), 1.5f, Rg(ink, 0.6f));
                    EndUiGl();
                }
                Ui.Label(new Rect(c.x, c.y + 250f, c.width, 30f), DlName + "'S DISK", 22, Color.white, TextAnchor.MiddleCenter, true);
                Ui.Label(new Rect(c.x, c.y + 280f, c.width, 18f), "LOADED  ·  CHOOSE A PROGRAM", 11, hot.WithAlpha(0.85f), TextAnchor.MiddleCenter, true);
                DlKeyHints(new V2(c.center.x, c.yMax - 36f), t);
            }

            // the profile and drive, on the right glass
            var g2 = glassR;
            DkTitle(new Rect(g2.x + 14f, g2.y + 10f, 200f, 16f), "PLAYER ONE", 11, hot);
            var p = Profile.Current;
            if (BeginUiGl())
            {
                UiModelAt(V2.Zero, 1f);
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
                Ui.Label(new Rect(s.x, s.y, s.width, 26f), val[i].ToString(), 22, Color.Lerp(hot, Color.white, 0.5f), TextAnchor.MiddleCenter, true);
                Ui.Label(new Rect(s.x, s.y + 26f, s.width, 14f), lab[i], 9, ink.WithAlpha(0.6f), TextAnchor.MiddleCenter, true);
            }
            var prof = new Rect(g2.x + 22f, g2.y + 290f, g2.width - 44f, 44f);
            var ej = new Rect(g2.x + 22f, g2.y + 346f, g2.width - 44f, 44f);
            bool ph = live && prof.Contains(Event.current.mousePosition), eh = live && ej.Contains(Event.current.mousePosition);
            if (paint)
            {
                Ui.Fill(prof, hot.WithAlpha(ph ? 0.22f : 0.08f));
                Ui.RectEdge(prof, 1f, hot.WithAlpha(ph ? 0.9f : 0.45f));
                Ui.Fill(ej, DriveAmber.WithAlpha(eh ? 0.22f : 0.08f));
                Ui.RectEdge(ej, 1f, DriveAmber.WithAlpha(eh ? 0.9f : 0.45f));
            }
            Ui.Label(prof, "YOUR PROFILE  ›", 14, Color.Lerp(hot, Color.white, 0.4f), TextAnchor.MiddleCenter, true);
            Ui.Label(new Rect(ej.x + 16f, ej.y, ej.width, ej.height), "EJECT DISK", 14, DriveAmber, TextAnchor.MiddleCenter, true);
            if (BeginUiGl())
            {
                UiModelAt(V2.Zero, 1f);
                var ec = new V2(ej.center.x - 62f, ej.center.y);
                DlLine(ec + new V2(-8f, 2f), ec + new V2(0f, -7f), 2f, Rg(DriveAmber));
                DlLine(ec + new V2(0f, -7f), ec + new V2(8f, 2f), 2f, Rg(DriveAmber));
                DlLine(ec + new V2(-8f, 7f), ec + new V2(8f, 7f), 2f, Rg(DriveAmber));
                EndUiGl();
            }
            Ui.Label(new Rect(g2.x, g2.yMax - 34f, g2.width, 16f), "DISK READY  ·  DEL", 10, LampGreen, TextAnchor.MiddleCenter, true);
            if (live && Ui.HitArea(prof))
                OpenProfile();
            if (live && Ui.HitArea(ej) && EjectAvailable)
                StartProfEject();
            DrawMenuSecondary(t, live);
            if (paint)
                DrawLobbyCrtGlassNow(t, 1f);
        }
    }
}
