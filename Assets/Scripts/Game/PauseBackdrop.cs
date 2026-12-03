using UnityEngine;

namespace Arena
{
    /// Behind the pause menu and the lobby's Esc menu: the arena darkens over the first 1.5 s the menu is open (0.5 to 0.8 black) under a faint, moving
    /// static (sparse grey-white grains, four pre-made frames cycled, and a soft band rolling down). Reduced effects or Visual effects
    /// off: the darkening only. Fades with the menu (WindowVis).
    public partial class ArenaApp
    {
        const int PauseSnowW = 320, PauseSnowH = 180, PauseSnowFrames = 4;
        static Texture2D[] pauseSnow;
        /// MOCKUP: which backdrop look (0 static, 1 scanlines, 2 holo grid, 3 freeze sweep, 4 dither dissolve). Preview: PAUSELOOK=<n>.
        public static int PauseLook = 0;
        static Texture2D pauseVignette, pauseDither;

        void DrawMenuBackdrop()
        {
            if (Event.current.type != EventType.Repaint)
                return;
            float vis = WindowVis;
            float k = EaseOut(Mathf.Clamp01(WinT / 1.5f));
            if (PauseLook != 0)
            {
                DrawPauseLook(PauseLook, vis, k);
                return;
            }
            Ui.Fill(new Rect(0, 0, W, H), new Color(0.008f, 0.008f, 0.01f, Mathf.Lerp(0.5f, 0.8f, k) * vis));
            if (FxCalm)
                return;
            var snow = PauseSnow();
            float now = WinNow;
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, (0.03f + 0.07f * k) * vis);
            GUI.DrawTexture(new Rect(0, 0, W, H), snow[Mathf.FloorToInt(now * 16f) % PauseSnowFrames]);
            GUI.color = old;
            // a soft brighter band rolling down the screen every 4 s
            float by = Mathf.Lerp(-120f, H, MathX.Fmod(now, 4f) / 4f);
            for (int i = 0; i < 12; i++)
            {
                float a = Mathf.Sin((i + 0.5f) / 12f * Mathf.PI) * 0.025f * k * vis;
                Ui.Fill(new Rect(0, by + i * 10f, W, 10f), new Color(0.8f, 0.8f, 0.82f, a));
            }
        }

        void DrawPauseLook(int look, float vis, float k)
        {
            float t = WinT;
            Color acc = ModeColor();
            var full = new Rect(0, 0, W, H);
            if (look == 1)  // Scanlines: dim, fine CRT lines, a vignette, one slow soft band
            {
                Ui.Fill(full, new Color(0.01f, 0.012f, 0.02f, Mathf.Lerp(0.45f, 0.68f, k) * vis));
                for (float y = 0; y < H; y += 3f)
                    Ui.Fill(new Rect(0, y, W, 1f), new Color(0f, 0f, 0f, 0.35f * k * vis));
                PauseVignette(full, new Color(0f, 0f, 0f, 0.75f * k * vis));
                float by = Mathf.Lerp(-160f, H + 40f, MathX.Fmod(t, 6f) / 6f);
                for (int i = 0; i < 16; i++)
                    Ui.Fill(new Rect(0, by + i * 8f, W, 8f), acc.WithAlpha(Mathf.Sin((i + 0.5f) / 16f * Mathf.PI) * 0.035f * k * vis));
            }
            else if (look == 2)  // Holo grid: dim, a drifting grid in the mode's colour with brighter crossings, fading at the edges
            {
                Ui.Fill(full, new Color(0.01f, 0.012f, 0.02f, Mathf.Lerp(0.5f, 0.74f, k) * vis));
                const float cell = 48f;
                float off = MathX.Fmod(t * 10f, cell);
                float reveal = Mathf.Clamp01(t / 0.9f);  // lines grow out from the middle row on opening
                float cy = H * 0.5f;
                for (float x = -cell + off; x < W + cell; x += cell)
                    Ui.Fill(new Rect(x, cy - cy * reveal, 1f, H * reveal), acc.WithAlpha(0.07f * k * vis));
                for (float y = -cell + off; y < H + cell; y += cell)
                {
                    float d = Mathf.Abs(y - cy) / cy;
                    if (d > reveal) continue;
                    Ui.Fill(new Rect(0, y, W, 1f), acc.WithAlpha(0.07f * k * vis));
                    for (float x = -cell + off; x < W + cell; x += cell)
                    {
                        float tw = 0.5f + 0.5f * Mathf.Sin(t * 1.6f + x * 0.031f + y * 0.047f);
                        float a = (0.12f + 0.2f * tw) * k * vis;
                        Ui.Fill(new Rect(x - 3f, y, 7f, 1f), acc.WithAlpha(a));
                        Ui.Fill(new Rect(x, y - 3f, 1f, 7f), acc.WithAlpha(a));
                    }
                }
                PauseVignette(full, new Color(0f, 0f, 0f, 0.85f * k * vis));
            }
            else if (look == 3)  // Freeze sweep: a bright line wipes down on opening, leaving the frame dim and tinted; then a slow breath
            {
                float wipe = EaseOut(Mathf.Clamp01(t / 0.45f));
                float ly = wipe * H;
                float breathe = 0.04f * Mathf.Sin(t * 1.4f);
                Ui.Fill(new Rect(0, 0, W, ly), new Color(0.01f, 0.012f, 0.02f, (0.62f + breathe) * vis));
                Ui.Fill(new Rect(0, 0, W, ly), acc.WithAlpha(0.06f * vis));
                Ui.Fill(new Rect(0, ly, W, H - ly), new Color(0.01f, 0.012f, 0.02f, 0.25f * vis));
                if (wipe < 1f)
                {
                    float fa = 1f - wipe * wipe;
                    for (int i = 0; i < 10; i++)
                        Ui.Fill(new Rect(0, ly - 2f - i * 4f, W, 4f), acc.WithAlpha(0.18f * fa * (1f - i / 10f) * vis));
                    Ui.Fill(new Rect(0, ly - 2f, W, 3f), Color.Lerp(acc, Color.white, 0.6f).WithAlpha(0.85f * fa * vis));
                }
                PauseVignette(full, new Color(0f, 0f, 0f, (0.6f + breathe * 2f) * vis));
            }
            else if (look == 4)  // Dither dissolve: chunky ordered-dither pixels fill in from the edges, settling at a retro half-tone
            {
                Ui.Fill(full, new Color(0.01f, 0.012f, 0.02f, 0.3f * vis));
                var lv = PauseDither();
                float fillK = EaseOut(Mathf.Clamp01(t / 1.1f));
                var old = GUI.color;
                for (int i = 0; i < lv.Length; i++)
                {
                    float on = Mathf.Clamp01(fillK * lv.Length * 1.1f - i);
                    if (on <= 0f) break;
                    GUI.color = new Color(0.01f, 0.012f, 0.02f, on * vis);
                    GUI.DrawTexture(full, lv[i]);
                }
                GUI.color = old;
                float shimmer = MathX.Fmod(t * 0.35f, 1f);
                Ui.Fill(new Rect(0, Mathf.Lerp(-40f, H, shimmer), W, 2f), acc.WithAlpha(0.12f * k * vis));
                PauseVignette(full, new Color(0f, 0f, 0f, 0.6f * k * vis));
            }
        }

        static Texture2D[] pauseDitherLevels;

        /// The dissolve's pixels (4 px blocks at 1280x720) in 10 groups by rank: a 4x4 Bayer threshold mixed with the distance from the
        /// middle, so the corners fill first; group i holds ranks in [i, i+1) * 0.07 (the last group reaches rank 0.7: the middle stays half open).
        static Texture2D[] PauseDither()
        {
            if (pauseDitherLevels != null && pauseDitherLevels[0] != null)
                return pauseDitherLevels;
            int[] bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
            const int w = 320, h = 180, n = 10;
            pauseDitherLevels = new Texture2D[n];
            var px = new Color32[w * h];
            for (int l = 0; l < n; l++)
            {
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float dx = (x + 0.5f) / w * 2f - 1f, dy = (y + 0.5f) / h * 2f - 1f;
                        float edge = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy) / 1.414f);
                        float r = 0.6f * (bayer[(y & 3) * 4 + (x & 3)] + 0.5f) / 16f + 0.4f * (1f - edge);
                        int g = Mathf.FloorToInt(r / 0.07f);
                        px[(h - 1 - y) * w + x] = new Color32(255, 255, 255, (byte)(g == l ? 255 : 0));
                    }
                var tx = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                tx.SetPixels32(px);
                tx.Apply(false);
                pauseDitherLevels[l] = tx;
            }
            return pauseDitherLevels;
        }

        /// A screen vignette: clear in the middle, colour c toward the corners.
        static void PauseVignette(Rect r, Color c)
        {
            if (pauseVignette == null)
            {
                const int w = 64, h = 36;
                pauseVignette = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                var px = new Color32[w * h];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        float dx = (x + 0.5f) / w * 2f - 1f, dy = (y + 0.5f) / h * 2f - 1f;
                        float d = Mathf.Clamp01((Mathf.Sqrt(dx * dx + dy * dy) - 0.45f) / 0.95f);
                        px[y * w + x] = new Color32(255, 255, 255, (byte)(255 * d * d));
                    }
                pauseVignette.SetPixels32(px);
                pauseVignette.Apply(false);
            }
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, pauseVignette);
            GUI.color = old;
        }

        /// The static's frames, made once: about one pixel in six lit, at a random brightness.
        static Texture2D[] PauseSnow()
        {
            if (pauseSnow != null && pauseSnow[0] != null)
                return pauseSnow;
            pauseSnow = new Texture2D[PauseSnowFrames];
            var rng = new System.Random(7);
            var px = new Color32[PauseSnowW * PauseSnowH];
            for (int f = 0; f < PauseSnowFrames; f++)
            {
                for (int i = 0; i < px.Length; i++)
                {
                    if (rng.NextDouble() < 0.16)
                    {
                        byte v = (byte)(150 + rng.Next(106));
                        px[i] = new Color32(v, v, v, (byte)(120 + rng.Next(136)));
                    }
                    else
                        px[i] = new Color32(0, 0, 0, 0);
                }
                var t = new Texture2D(PauseSnowW, PauseSnowH, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                t.SetPixels32(px);
                t.Apply(false);
                pauseSnow[f] = t;
            }
            return pauseSnow;
        }
    }
}
