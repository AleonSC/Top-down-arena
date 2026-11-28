using UnityEngine;

namespace Arena
{
    /// The scene behind the 3D desk of Who's playing? (DeskScene.cs; mockup https://claude.ai/artifact/63FpHZF3GixKARvqLkajLe): a
    /// big backdrop behind the monitor showing one of five places, a random one each time the game starts, drawn by the UI code into
    /// its own texture every frame (so it moves), with the desk top's colour and the main lamp's light to match:
    ///   0 Synth horizon   the menu's synthwave scene: the striped glowing sun, the music's equalizer, mountains, the grid floor
    ///   1 Midnight study  a warm lamp, a shelf of books, a framed VECTOR SECTOR poster, a wooden desk
    ///   2 Deep field      stars, two nebulas and a ringed planet
    ///   3 Rainy night     a window onto a city's lights, rain running down it
    ///   4 Server room     racks of blinking lights in cold teal
    /// Preview: DESK=backdrop,<0-4> shot.sh x menu.
    public partial class ArenaApp
    {
        public const int DeskBackdropCount = 5;
        static readonly string[] DeskBackdropNames = { "Synth horizon", "Midnight study", "Deep field", "Rainy night", "Server room" };
        int deskBg;
        Material deskBackMat, deskTopMat;
        Mesh deskBackMesh;
        Light deskKeyLight;

        /// The backdrop's quad far behind the monitor, big enough to fill the view, and the desk and lamp in its colours.
        void BuildDeskBackdrop()
        {
            deskBg = Random.Range(0, DeskBackdropCount);
            deskBackMat = Instantiate(deskGlassBase);
            deskBackMesh = DeskQuad(new D3(0f, -0.6f, 7f), 15f, 7.8f);  // (the desk's back edge hides about its lower half: each scene keeps to the top)
            DeskPart("Backdrop", deskBackMesh, deskBackMat);
            Color top, lamp;
            float power;
            switch (deskBg)
            {
                case 1: top = new Color(0.19f, 0.11f, 0.06f); lamp = new Color(1f, 0.78f, 0.52f); power = 2.4f; break;
                case 2: top = new Color(0.05f, 0.055f, 0.08f); lamp = new Color(0.75f, 0.72f, 1f); power = 1.8f; break;
                case 3: top = new Color(0.04f, 0.06f, 0.07f); lamp = new Color(0.6f, 0.85f, 0.9f); power = 1.8f; break;
                case 4: top = new Color(0.035f, 0.05f, 0.06f); lamp = new Color(0.55f, 0.9f, 1f); power = 1.9f; break;
                default: top = new Color(0.02f, 0.035f, 0.09f); lamp = new Color(0.62f, 0.78f, 1f); power = 1.9f; break;
            }
            deskTopMat.color = top;
            deskKeyLight.color = lamp;
            deskKeyLight.intensity = power;
        }

        /// The backdrop's picture (canvas coordinates, the whole 1280 x 720), drawn on Repaint into its texture.
        void DrawDeskBackdrop(float t)
        {
            ReactTick(t);  // the music, for the Synth horizon's equalizer (MenuBeat.cs)
            var old = CrtStyle.Accent;
            CrtStyle.Accent = null;
            try
            {
                switch (deskBg)
                {
                    case 1: DeskBgStudy(t); break;
                    case 2: DeskBgSpace(t); break;
                    case 3: DeskBgRain(t); break;
                    case 4: DeskBgServer(t); break;
                    default: DrawSynthScene(t, true, new Color(0.32f, 0.78f, 1f), CrtStyle.Ink); break;
                }
            }
            finally { CrtStyle.Accent = old; }
        }

        /// A vertical gradient in strips.
        static void DeskGrad(Rect r, Color a, Color b, int strips = 24)
        {
            float h = r.height / strips;
            for (int i = 0; i < strips; i++)
                Ui.Fill(new Rect(r.x, r.y + i * h, r.width, h + 1f), Color.Lerp(a, b, i / (strips - 1f)));
        }

        void DeskBgStudy(float t)
        {
            DeskGrad(new Rect(0f, 0f, W, H), new Color(0.05f, 0.04f, 0.06f), new Color(0.12f, 0.075f, 0.05f));
            // the lamp's pool of light on the wall, flickering a hair
            float f = fxReduced ? 1f : 1f + 0.03f * Mathf.Sin(t * 9f) * Mathf.Sin(t * 2.3f);
            Ui.RadialGlow(new Rect(-120f, 120f, 760f, 640f), new Color(1f, 0.72f, 0.4f, 0.42f * f));
            Ui.RadialGlow(new Rect(120f, 300f, 260f, 200f), new Color(1f, 0.85f, 0.6f, 0.4f * f));
            // the lamp: a shade on a stand
            if (BeginUiGl())
            {
                UiModelAt(V2.Zero, 1f);
                SetColor(new Rgba(0.07f, 0.045f, 0.03f));
                Quad(new V2(175f, 400f), new V2(325f, 400f), new V2(290f, 340f), new V2(210f, 340f));
                FillRect(246f, 400f, 8f, 330f, new Rgba(0.07f, 0.045f, 0.03f));
                EndUiGl();
            }
            // a shelf of books
            Color[] books = { new Color(0.42f, 0.18f, 0.18f), new Color(0.18f, 0.29f, 0.42f), new Color(0.35f, 0.35f, 0.16f), new Color(0.23f, 0.16f, 0.35f), new Color(0.16f, 0.35f, 0.29f) };
            for (int shelf = 0; shelf < 2; shelf++)
            {
                float sy = 300f + shelf * 150f;
                Ui.Fill(new Rect(860f, sy, 340f, 12f), new Color(0.17f, 0.11f, 0.07f));
                float x = 870f;
                for (int i = 0; x < 1180f; i++)
                {
                    float bw = 18f + Hash(i * 7 + shelf * 31) * 14f, bh = 70f + Hash(i * 11 + shelf * 17) * 40f;
                    Ui.Fill(new Rect(x, sy - bh, bw, bh), books[(i + shelf * 2) % books.Length]);
                    Ui.Fill(new Rect(x + 3f, sy - bh + 12f, bw - 6f, 3f), new Color(0.9f, 0.8f, 0.5f, 0.35f));
                    x += bw + 3f;
                }
            }
            // the framed poster, glowing in the game's blue
            var p = new Rect(470f, 140f, 340f, 210f);
            Ui.Fill(new Rect(p.x - 10f, p.y - 10f, p.width + 20f, p.height + 20f), new Color(0.08f, 0.05f, 0.03f));
            DeskGrad(p, new Color(0.02f, 0.04f, 0.12f), new Color(0.05f, 0.1f, 0.26f), 12);
            Ui.RadialGlow(new Rect(p.x, p.y + 20f, p.width, p.height), CrtStyle.Ink.WithAlpha(0.3f));
            Ui.Label(new Rect(p.x, p.y + 64f, p.width, 40f), "VECTOR SECTOR", 34, new Color(0.66f, 0.8f, 1f), TextAnchor.MiddleCenter, true);
            Ui.Label(new Rect(p.x, p.y + 106f, p.width, 22f), "ARENA  ·  TOURNAMENT", 15, CrtStyle.Gold, TextAnchor.MiddleCenter, true);
        }

        void DeskBgSpace(float t)
        {
            Ui.Fill(new Rect(0f, 0f, W, H), new Color(0.005f, 0.008f, 0.03f));
            Ui.RadialGlow(new Rect(60f, -40f, 700f, 560f), new Color(0.47f, 0.31f, 0.86f, 0.35f));
            Ui.RadialGlow(new Rect(640f, 120f, 760f, 600f), new Color(0.23f, 0.55f, 1f, 0.3f));
            for (int i = 0; i < 160; i++)
            {
                float x = Hash(i * 3 + 1) * W, y = Hash(i * 5 + 2) * H, size = Hash(i * 7 + 3) > 0.85f ? 3f : 2f;
                float tw = fxReduced ? 0.7f : 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(t * (0.4f + Hash(i * 13) * 1.6f) + i));
                Ui.Fill(new Rect(x, y, size, size), new Color(0.85f, 0.9f, 1f, tw));
            }
            if (BeginUiGl())
            {
                UiModelAt(V2.Zero, 1f);
                var c = new V2(1060f, 150f);
                Circle(c, 70f, new Rgba(0.05f, 0.07f, 0.2f), 48);
                Arc(c, 70f, 3f, CrtStyle.Ink.ToRgba(0.8f), 48, 2.2f, 2.6f);
                for (int k = 0; k < 2; k++)  // the ring: a squashed ellipse in strokes
                {
                    float rx = 130f + k * 14f, ry = 26f + k * 3f;
                    for (int i = 0; i < 48; i++)
                    {
                        float a0 = i * MathX.Tau / 48f, a1 = (i + 1) * MathX.Tau / 48f;
                        V2 p0 = new V2(Mathf.Cos(a0) * rx, Mathf.Sin(a0) * ry).Rotated(-0.3f), p1 = new V2(Mathf.Cos(a1) * rx, Mathf.Sin(a1) * ry).Rotated(-0.3f);
                        if (Mathf.Sin(a0) < 0f && (p0.Length < 70f))
                            continue;  // behind the planet
                        Line(c + p0, c + p1, 2f, new Rgba(0.56f, 0.71f, 1f, 0.45f - k * 0.15f));
                    }
                }
                EndUiGl();
            }
        }

        void DeskBgRain(float t)
        {
            Ui.Fill(new Rect(0f, 0f, W, H), new Color(0.015f, 0.03f, 0.045f));
            var win = new Rect(150f, 40f, 980f, 340f);
            DeskGrad(win, new Color(0.03f, 0.08f, 0.12f), new Color(0.07f, 0.17f, 0.22f), 16);
            // the city's lights, out of focus
            Color[] lights = { new Color(1f, 0.71f, 0.28f), new Color(0.36f, 0.84f, 1f), new Color(1f, 0.42f, 0.54f), new Color(1f, 0.88f, 0.54f), new Color(0.56f, 0.71f, 1f) };
            for (int i = 0; i < 60; i++)
            {
                float r = 10f + Hash(i * 3 + 7) * 36f;
                float x = win.x + Hash(i * 5 + 1) * win.width, y = win.y + 120f + Hash(i * 7 + 2) * (win.height - 130f);
                float a = 0.18f + 0.14f * (fxReduced ? 0.5f : Mathf.Sin(t * 0.6f + i));
                Ui.RadialGlow(new Rect(x - r, y - r, r * 2f, r * 2f), lights[i % lights.Length].WithAlpha(a));
            }
            // the rain running down the glass
            if (BeginUiGl())
            {
                UiModelAt(V2.Zero, 1f);
                UiClip(win);
                for (int i = 0; i < 140; i++)
                {
                    float speed = 220f + Hash(i * 11) * 260f, len = 12f + Hash(i * 13) * 26f;
                    float x = win.x + Hash(i * 17 + 5) * win.width;
                    float y = win.y + MathX.Fmod((fxReduced ? 0f : t * speed) + Hash(i * 19) * win.height, win.height + len) - len;
                    Line(new V2(x, y), new V2(x - 2f, y + len), 1.4f, new Rgba(0.67f, 0.86f, 0.94f, 0.3f));
                }
                UiNoClip();
                EndUiGl();
            }
            // the frame and its bars
            var frame = new Color(0.035f, 0.05f, 0.065f);
            Ui.Fill(new Rect(win.x - 22f, win.y - 22f, win.width + 44f, 22f), frame);
            Ui.Fill(new Rect(win.x - 22f, win.yMax, win.width + 44f, 30f), frame);
            Ui.Fill(new Rect(win.x - 22f, win.y, 22f, win.height), frame);
            Ui.Fill(new Rect(win.xMax, win.y, 22f, win.height), frame);
            Ui.Fill(new Rect(win.center.x - 11f, win.y, 22f, win.height), frame);
            Ui.Fill(new Rect(win.x, win.y + 150f, win.width, 14f), frame);
        }

        void DeskBgServer(float t)
        {
            DeskGrad(new Rect(0f, 0f, W, H), new Color(0.005f, 0.025f, 0.04f), new Color(0.02f, 0.07f, 0.09f));
            var teal = new Color(0.25f, 0.88f, 1f);
            Ui.Fill(new Rect(0f, 90f, W, 4f), teal.WithAlpha(0.3f));  // the cable tray's light
            Ui.RadialGlow(new Rect(240f, 60f, 800f, 520f), teal.WithAlpha(0.12f));
            for (int i = 0; i < 9; i++)
            {
                var rack = new Rect(20f + i * 140f, 130f, 112f, 560f);
                bool middle = i == 3 || i == 4 || i == 5;
                Ui.Fill(rack, middle ? new Color(0.03f, 0.05f, 0.065f) : new Color(0.045f, 0.06f, 0.075f));
                Ui.RectEdge(rack, 1f, teal.WithAlpha(0.12f));
                for (int u = 0; u < 22; u++)
                {
                    float y = rack.y + 12f + u * 24f;
                    Ui.Fill(new Rect(rack.x + 8f, y, rack.width - 16f, 18f), new Color(0.02f, 0.03f, 0.04f));
                    for (int l = 0; l < 4; l++)
                    {
                        int seed = i * 97 + u * 7 + l;
                        float rate = 0.7f + Hash(seed) * 4f, ph = Hash(seed * 3 + 1) * 10f;
                        bool on = fxReduced ? Hash(seed * 5) > 0.4f : Mathf.Sin(t * rate + ph) > -0.2f;
                        if (!on)
                            continue;
                        var c = Hash(seed * 7 + 2) > 0.85f ? DriveAmber : Hash(seed * 11) > 0.2f ? teal : LampGreen;
                        Ui.Fill(new Rect(rack.x + 14f + l * 10f, y + 7f, 5f, 4f), c.WithAlpha(0.9f));
                    }
                }
            }
        }
    }
}
