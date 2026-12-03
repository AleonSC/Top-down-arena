using UnityEngine;

namespace Arena
{
    /// Behind the pause menu and the lobby's Esc menu: the arena darkens over the first 1.5 s the menu is open (0.5 to 0.74 black) under a
    /// hologram grid in the mode's colour (48 px cells drifting slowly down-right, a small "+" twinkling at each crossing), which grows out
    /// from the middle row over the first 0.9 s and fades into a vignette at the edges. Reduced effects or Visual effects off: the
    /// darkening only. Fades with the menu (WindowVis).
    public partial class ArenaApp
    {
        const float PauseGridCell = 48f;
        static Texture2D pauseVignette;

        void DrawMenuBackdrop()
        {
            if (Event.current.type != EventType.Repaint)
                return;
            float vis = WindowVis;
            float k = EaseOut(Mathf.Clamp01(WinT / 1.5f));
            var full = new Rect(0, 0, W, H);
            Ui.Fill(full, new Color(0.01f, 0.012f, 0.02f, Mathf.Lerp(0.5f, 0.74f, k) * vis));
            if (FxCalm)
                return;
            float t = WinT;
            Color acc = ModeColor();
            float off = MathX.Fmod(t * 10f, PauseGridCell);
            float reveal = Mathf.Clamp01(t / 0.9f);  // the lines grow out from the middle row
            float cy = H * 0.5f;
            float line = 0.07f * k * vis;
            for (float x = -PauseGridCell + off; x < W + PauseGridCell; x += PauseGridCell)
                Ui.Fill(new Rect(x, cy - cy * reveal, 1f, H * reveal), acc.WithAlpha(line));
            for (float y = -PauseGridCell + off; y < H + PauseGridCell; y += PauseGridCell)
            {
                if (Mathf.Abs(y - cy) / cy > reveal)
                    continue;
                Ui.Fill(new Rect(0, y, W, 1f), acc.WithAlpha(line));
                for (float x = -PauseGridCell + off; x < W + PauseGridCell; x += PauseGridCell)
                {
                    float tw = 0.5f + 0.5f * Mathf.Sin(t * 1.6f + x * 0.031f + y * 0.047f);
                    var c = acc.WithAlpha((0.12f + 0.2f * tw) * k * vis);
                    Ui.Fill(new Rect(x - 3f, y, 7f, 1f), c);
                    Ui.Fill(new Rect(x, y - 3f, 1f, 7f), c);
                }
            }
            PauseVignette(full, new Color(0f, 0f, 0f, 0.85f * k * vis));
        }

        /// A screen vignette: clear in the middle, colour c toward the corners (one soft texture, made once).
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
    }
}
