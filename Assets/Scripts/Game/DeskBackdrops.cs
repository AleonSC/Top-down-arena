using UnityEngine;

namespace Arena
{
    /// The scene behind the 3D desk of Who's playing? (DeskScene.cs; mockup https://claude.ai/artifact/63FpHZF3GixKARvqLkajLe): a
    /// big backdrop behind the monitor showing one of five places (Rainy night since Nov 29; the others unused for now), drawn by the UI code into
    /// its own texture every frame (so it moves), with the desk top's colour and the main lamp's light to match:
    ///   0 Synth horizon   the menu's synthwave scene: the striped glowing sun, the music's equalizer, mountains, the grid floor
    ///   1 Midnight study  a warm lamp, a shelf of books, a framed VECTOR SECTOR poster, a wooden desk
    ///   2 Deep field      stars, two nebulas and a ringed planet
    ///   3 Rainy night     a window onto a city's lights, rain running down it
    ///   4 Server room     racks of blinking lights in cold teal
    /// The desk top's texture is built here too (DressDeskTop). Preview: DESK=backdrop,<0-4> shot.sh x menu.
    public partial class ArenaApp
    {
        public const int DeskBackdropCount = 5;
        int deskBg;
        Material deskBackMat, deskTopMat;
        Mesh deskBackMesh;
        Light deskKeyLight;

        /// The backdrop's quad far behind the monitor, big enough to fill the view, and the desk and lamp in its colours.
        void BuildDeskBackdrop()
        {
            deskBg = 4;  // Server room (owner, Nov 29; Rainy night before); the others stay, unused for now
            deskBackMat = Instantiate(deskGlassBase);
            deskBackMesh = DeskQuad(new D3(0f, 1.2f, 7f), 12.5f, 6.3f);  // (the picture's top part, e.g. the rainy window, above the desk's back edge; its outer wall is near the camera's clear colour)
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
            var teal = DeskLed(0.75f);  // the LEDs' colour, picked on the desk's phone (DeskPhone.cs)
            Ui.Fill(new Rect(0f, 90f, W, 4f), teal.WithAlpha(0.3f));  // the cable tray's light
            Ui.RadialGlow(new Rect(240f, 60f, 800f, 520f), teal.WithAlpha(0.12f));
            // one solid base the whole row stands on, flush along the floor's seam (y ~714): a lit seam on top, a dark joint under
            // each cabinet's edge, a perforated kick panel under each
            const float baseY = 672f;
            Ui.Fill(new Rect(0f, baseY, W, 714f - baseY), new Color(0.024f, 0.032f, 0.04f));
            Ui.Fill(new Rect(0f, baseY, W, 2f), teal.WithAlpha(0.3f));
            Ui.Fill(new Rect(0f, 711f, W, 3f), new Color(0.01f, 0.013f, 0.017f));
            for (int i = 0; i < 7; i++)
            {
                // the cabinet: a glass-doored body down to the shared base (seven wide cabinets across the room)
                var rack = new Rect(22f + i * 180f, 130f, 156f, baseY - 130f);
                bool middle = i >= 2 && i <= 4;
                Ui.Fill(rack, middle ? new Color(0.03f, 0.05f, 0.065f) : new Color(0.045f, 0.06f, 0.075f));
                // the servers inside, their lights blinking
                for (int u = 0; u < 22; u++)
                {
                    float y = rack.y + 14f + u * 23.5f;
                    Ui.Fill(new Rect(rack.x + 12f, y, rack.width - 24f, 17f), new Color(0.02f, 0.03f, 0.04f));
                    for (int l = 0; l < 6; l++)
                    {
                        int seed = i * 97 + u * 7 + l;
                        float rate = 0.7f + Hash(seed) * 4f, ph = Hash(seed * 3 + 1) * 10f;
                        bool on = fxReduced ? Hash(seed * 5) > 0.4f : Mathf.Sin(t * rate + ph) > -0.2f;
                        if (!on)
                            continue;
                        var c = Hash(seed * 7 + 2) > 0.85f ? DriveAmber : Hash(seed * 11) > 0.2f ? teal : LampGreen;
                        Ui.Fill(new Rect(rack.x + 18f + l * 10f, y + 6.5f, 5f, 4f), c.WithAlpha(0.9f));
                    }
                }
                // LED strips down both inner edges behind the glass, washing the servers' faces
                for (int s = 0; s < 2; s++)
                {
                    float lx = s == 0 ? rack.x + 6f : rack.xMax - 9f;
                    var strip = new Rect(lx, rack.y + 6f, 3f, rack.height - 12f);
                    Ui.RadialGlow(new Rect(lx - 22f, rack.y - 10f, 47f, rack.height + 20f), teal.WithAlpha(0.22f));
                    Ui.Fill(strip, teal.WithAlpha(0.85f));
                    Ui.Fill(new Rect(lx + 1f, strip.y, 1f, strip.height), Color.Lerp(teal, Color.white, 0.6f));
                }
                Ui.Fill(new Rect(rack.x + 6f, rack.y + 4f, rack.width - 12f, 2f), teal.WithAlpha(0.5f));  // and one along the top
                // the glass door: a faint teal tint, a soft sheen across its upper half, a dark frame with a lit edge, a handle
                Ui.Fill(rack, teal.WithAlpha(0.045f));
                Ui.RadialGlow(new Rect(rack.x - rack.width * 0.3f, rack.y - 40f, rack.width * 1.2f, rack.height * 0.55f), Color.white.WithAlpha(0.05f));
                Ui.RectEdge(rack, 4f, new Color(0.035f, 0.045f, 0.056f));
                Ui.RectEdge(new Rect(rack.x + 4f, rack.y + 4f, rack.width - 8f, rack.height - 8f), 1f, teal.WithAlpha(0.28f));
                Ui.Fill(new Rect(rack.xMax - 8f, rack.y + rack.height * 0.42f, 3f, 46f), new Color(0.5f, 0.6f, 0.68f));
                // its share of the base: a joint at each side, and its kick panel's vents
                Ui.Fill(new Rect(rack.x - 6f, baseY + 2f, 2f, 714f - baseY - 5f), new Color(0.012f, 0.016f, 0.02f));
                for (int row = 0; row < 3; row++)
                    for (int v = 0; v < 18; v++)
                        Ui.Fill(new Rect(rack.x + 10f + v * 8f, baseY + 12f + row * 8f, 4f, 4f), new Color(0.008f, 0.01f, 0.014f));
            }
        }

        /// The desk top's look (owner, Nov 29: "a fancy texture"): dark gunmetal with a fine carbon weave and a brushed grain, cut into
        /// panels by bevelled seams, with circuit traces etched across it whose pads and lines glow a faint cyan (an emission map),
        /// tiled over the desk. Built once in code (DeskTopTexture), tinted a little toward the lamp's colour.
        void DressDeskTop()
        {
            var tex = DeskTopTexture(out var glow);
            deskTopMat.mainTexture = tex;
            deskTopMat.mainTextureScale = new Vector2(1.15f, 0.72f);  // (the same texel size on the smaller stand)
            deskTopMat.SetTexture("_EmissionMap", glow);
            deskTopMat.SetColor("_EmissionColor", new Color(0.25f, 0.85f, 1f) * 0.9f);
            deskTopMat.SetFloat("_Glossiness", 0.62f);
            deskTopMat.SetFloat("_Metallic", 0.55f);
            deskTopMat.color = Color.Lerp(Color.white, deskKeyLight.color, 0.2f);
        }

        /// 512 px square, seamless: the albedo, and the glow (white where the traces shine).
        static Texture2D DeskTopTexture(out Texture2D glow)
        {
            const int N = 512;
            var px = new Color[N * N];
            var gl = new Color[N * N];
            var rnd = new System.Random(7);
            for (int y = 0; y < N; y++)
            {
                float grain = (float)(new System.Random(y * 31 + 5).NextDouble()) * 0.012f;  // brushed: one value a row
                for (int x = 0; x < N; x++)
                {
                    int cx = x / 6, cy = y / 6;
                    bool warp = ((cx + cy) & 1) == 0;  // the carbon weave: alternating cells, shaded across their threads
                    float u = warp ? (x % 6) / 5f : (y % 6) / 5f;
                    float weave = 0.012f * Mathf.Sin(u * Mathf.PI);
                    float v = 0.055f + grain + weave;
                    px[y * N + x] = new Color(v * 0.95f, v * 1.05f, v * 1.3f);
                    gl[y * N + x] = Color.black;
                }
            }
            // the panel seams: every 256 px, a dark groove with a bright lip under it
            for (int k = 0; k < N; k += 256)
                for (int t = 0; t < N; t++)
                    for (int w = 0; w < 3; w++)
                    {
                        float c = w == 2 ? 0.16f : 0.015f;
                        px[(k + w) % N * N + t] = new Color(c, c * 1.05f, c * 1.25f);
                        px[t * N + (k + w) % N] = new Color(c, c * 1.05f, c * 1.25f);
                    }
            // circuit traces: walks that run straight and turn at right angles, ending on pads
            for (int trace = 0; trace < 18; trace++)
            {
                int x = rnd.Next(N), y = rnd.Next(N), dir = rnd.Next(4), len = 0, steps = 120 + rnd.Next(260);
                float bright = 0.35f + (float)rnd.NextDouble() * 0.4f;
                DeskPad(px, gl, N, x, y, bright);
                for (int s = 0; s < steps; s++)
                {
                    if (len > 24 && rnd.Next(40) == 0)
                    {
                        dir = (dir + (rnd.Next(2) == 0 ? 1 : 3)) % 4;
                        len = 0;
                    }
                    x = (x + (dir == 0 ? 1 : dir == 2 ? -1 : 0) + N) % N;
                    y = (y + (dir == 1 ? 1 : dir == 3 ? -1 : 0) + N) % N;
                    len++;
                    for (int w = -1; w <= 1; w++)
                    {
                        int tx = dir % 2 == 0 ? x : (x + w + N) % N, ty = dir % 2 == 0 ? (y + w + N) % N : y;
                        px[ty * N + tx] = w == 0 ? new Color(0.17f, 0.21f, 0.27f) : new Color(0.11f, 0.13f, 0.17f);
                        if (w == 0)
                            gl[ty * N + tx] = new Color(bright * 0.35f, bright * 0.35f, bright * 0.35f);
                    }
                }
                DeskPad(px, gl, N, x, y, bright);
            }
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            tex.SetPixels(px);
            tex.Apply();
            glow = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            glow.SetPixels(gl);
            glow.Apply();
            return tex;
        }

        /// A trace's round pad: a bright ring round a dark middle, glowing.
        static void DeskPad(Color[] px, Color[] gl, int n, int cx, int cy, float bright)
        {
            for (int dy = -6; dy <= 6; dy++)
                for (int dx = -6; dx <= 6; dx++)
                {
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > 6f)
                        continue;
                    int i = ((cy + dy + n) % n) * n + (cx + dx + n) % n;
                    bool ring = d > 3.2f;
                    px[i] = ring ? new Color(0.22f, 0.27f, 0.34f) : new Color(0.03f, 0.035f, 0.045f);
                    gl[i] = ring ? new Color(bright, bright, bright) : Color.black;
                }
        }

        const float DeskFloorY = -5f;  // the floor the cabinet stands on, well below the view (owner, Nov 29: "a modern sheen tile", then lower); it meets the backdrop's wall just under the racks' bases

        /// The floor: big dark glossy tiles with fine grout, a little variation from tile to tile, polished so the lights' pools and
        /// highlights sheen across it; it runs back to the Server room's wall and out past the view's sides.
        void DressDeskFloor()
        {
            var m = DeskMat(Color.white, 0.88f, 0.25f);
            m.mainTexture = DeskFloorTexture();
            const float hx = 16f, z0 = -14f, z1 = 7f;
            m.mainTextureScale = new Vector2(hx * 2f / 2.4f, (z1 - z0) / 2.4f);  // two tiles each way a repeat: 1.2 units a tile
            DeskPart("Floor", DeskBox(new D3(0f, DeskFloorY - 0.05f, (z0 + z1) / 2f), new D3(hx, 0.05f, (z1 - z0) / 2f)), m);
        }

        /// 256 px, seamless, 2 × 2 tiles: near-black blue-grey tiles, each a shade apart, with a soft sheen streak and a thin grout.
        static Texture2D DeskFloorTexture()
        {
            const int N = 256, T = N / 2;
            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    int tx = x / T, ty = y / T, lx = x % T, ly = y % T;
                    float tone = 0.075f + 0.012f * ((tx + ty * 2) % 3);  // each tile a little apart
                    float streak = 0.018f * Mathf.Exp(-Mathf.Pow((lx - ly * 0.6f - T * 0.3f) / (T * 0.22f), 2f));  // a polished sheen
                    float v = tone + streak;
                    bool grout = lx < 2 || ly < 2;
                    bool bevel = !grout && (lx < 4 || ly < 4);
                    if (grout)
                        v = 0.02f;
                    else if (bevel)
                        v += 0.025f;  // the tile's lit edge beside the grout
                    px[y * N + x] = new Color(v * 0.92f, v * 1.0f, v * 1.18f);
                }
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }
    }
}
