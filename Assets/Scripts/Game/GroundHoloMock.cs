using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// MOCKUP (GgPick, set by ShotKatana.cs HOLOSLAM): the ground slam as the base arena's hologram (Views/Arena/ArenaGlitch.cs). 1 patch, 2 cracks, 3 blocks, 4 circle.
    public partial class ArenaApp
    {
        public static int GgPick;
        const float GhCell = 12f;
        struct GhBit { public float Far, Flash; }
        readonly Dictionary<long, GhBit> ghOpen = new Dictionary<long, GhBit>();
        static long GhKey(int x, int y) => ((long)x << 32) ^ (uint)y;
        static int GhX(long k) => (int)(k >> 32);
        static int GhY(long k) => (int)(uint)k;

        void GroundHolo(V2 at, float turn, float R, float age, float life)
        {
            if (age >= life) return;
            bool calm = FxCalm;
            int seed = Mathf.RoundToInt(at.X * 7f + at.Y * 131f + turn * 1000f);
            float reach = GgPick == 1 ? 118f : GgPick == 2 ? 128f : GgPick == 3 ? 112f : R;
            float open = calm ? 2f : EaseOut3(Mathf.Clamp01(age / (GgPick == 4 ? 0.26f : 0.16f))) * 1.15f;
            float shut = Mathf.Clamp01((age - 0.42f) / Mathf.Max(0.01f, life - 0.46f)), fade = calm ? 1f - age / life : 1f;
            ghOpen.Clear();
            System.Action<int, int, float> put = (x, y, far) =>
            {
                float when = GgPick == 4 ? far * 0.85f : (1f - far) * 0.8f;  // (4 renders back from the middle out, the rest from the rim in)
                when += 0.12f * Hash01(seed, x * 91 + y * 17);
                if (far > open || !calm && shut > 0f && shut > when) return;
                long k = GhKey(x, y);
                if (ghOpen.ContainsKey(k) || FloorTileOnHole((x + 0.5f) * GhCell, (y + 0.5f) * GhCell, GhCell * 0.5f)) return;
                float fl = calm ? 0f : Mathf.Max(Mathf.Clamp01(1f - (open - far) / 0.2f) * (open < 1.14f ? 1f : 0f), shut > 0f ? Mathf.Clamp01(1f - (when - shut) / 0.09f) : 0f);
                ghOpen[k] = new GhBit { Far = far, Flash = fl };
            };
            if (GgPick == 2)
            {
                GgPaths(at, turn, reach, seed);
                foreach (var s in ggSpots) put(Mathf.FloorToInt((s.X + 0.5f) * GgCell / GhCell), Mathf.FloorToInt((s.Y + 0.5f) * GgCell / GhCell), s.Far);
            }
            else
            {
                int n = Mathf.CeilToInt(reach * 1.25f / GhCell), cx = Mathf.FloorToInt(at.X / GhCell), cy = Mathf.FloorToInt(at.Y / GhCell);
                for (int y = cy - n; y <= cy + n; y++)
                    for (int x = cx - n; x <= cx + n; x++)
                    {
                        float d = (new V2((x + 0.5f) * GhCell, (y + 0.5f) * GhCell) - at).Length / reach;
                        int bx = Mathf.FloorToInt(x / 3f), by = Mathf.FloorToInt(y / 3f);
                        if (GgPick != 4) d *= 0.78f + 0.5f * Hash01(seed, bx * 37 + by * 511) + 0.16f * (Hash01(seed, x * 13 + y * 197) - 0.5f);
                        if (d <= 1f) put(x, y, d);
                    }
            }
            GhFloor(seed, age, fade, calm);
            if (GgPick == 3 && pvProject) GhBlocks(at, seed, reach, age, shut);
        }

        void GhFloor(int seed, float age, float fade, bool calm)
        {
            Rgba dark = new Rgba(0.03f, 0.05f, 0.072f), glass = GgCyan, tile = new Rgba(0.09f, 0.2f, 0.25f);
            foreach (var e in ghOpen)
            {
                float x = GhX(e.Key) * GhCell, y = GhY(e.Key) * GhCell;
                FillRect(x, y, GhCell, GhCell, dark.WithAlpha(0.97f * fade));
            }
            float run = calm ? 0f : Mathf.Repeat(Time.time * 9f, 6f);
            foreach (var e in ghOpen)
            {
                int cx = GhX(e.Key), cy = GhY(e.Key);
                float x = cx * GhCell, y = cy * GhCell;
                int bx = Mathf.FloorToInt(cx / 3f), by = Mathf.FloorToInt(cy / 3f);
                float roll = Hash01(seed + (calm ? 0 : (int)(age * 7f)) * 13, bx * 73 + by * 419);
                if (roll < 0.2f) FillRect(x, y, GhCell, GhCell, tile.WithAlpha(0.75f * fade));
                if (Mathf.Repeat(cx, 3f) < 0.5f) FillRect(x, y, 1.3f, GhCell, glass.WithAlpha(0.42f * fade));
                if (Mathf.Repeat(cy, 3f) < 0.5f) FillRect(x, y, GhCell, 1.3f, glass.WithAlpha(0.42f * fade));
                bool n = ghOpen.ContainsKey(GhKey(cx, cy - 1)), s = ghOpen.ContainsKey(GhKey(cx, cy + 1)), w = ghOpen.ContainsKey(GhKey(cx - 1, cy)), o = ghOpen.ContainsKey(GhKey(cx + 1, cy));
                if (!n)  // the cut's far side: a strip of the walls' hologram, its scanlines sinking
                {
                    float deep = 11f;
                    FillRect(x, y, GhCell, deep, new Rgba(0.075f, 0.2f, 0.25f).WithAlpha(fade));
                    for (float z = run - 6f; z < deep - 1f; z += 3f)
                        if (z > 0f) FillRect(x, y + z, GhCell, 1f, glass.WithAlpha(0.32f * fade));
                    FillRect(x, y + 2.4f, GhCell, 1.5f, GgPink.WithAlpha(0.5f * fade));
                    FillRect(x, y, GhCell, 2f, glass.WithAlpha(0.95f * fade));
                }
                if (!s) FillRect(x, y + GhCell - 1.6f, GhCell, 1.6f, glass.WithAlpha(0.8f * fade));
                if (!w) FillRect(x, y, 1.6f, GhCell, glass.WithAlpha(0.8f * fade));
                if (!o) FillRect(x + GhCell - 1.6f, y, 1.6f, GhCell, glass.WithAlpha(0.8f * fade));
                if (e.Value.Flash > 0.02f) FillRect(x, y, GhCell, GhCell, new Rgba(0.56f, 0.96f, 1f).WithAlpha(0.6f * e.Value.Flash));
            }
        }

        /// Squares of the hologram thrown up by the blow in a ring, then sinking back.
        void GhBlocks(V2 at, int seed, float reach, float age, float shut)
        {
            const float w = 36f;
            int cx = Mathf.FloorToInt(at.X / w), cy = Mathf.FloorToInt(at.Y / w);
            for (int by = cy - 4; by <= cy + 4; by++)
                for (int bx = cx - 4; bx <= cx + 4; bx++)
                {
                    float x0 = bx * w, y0 = by * w, x1 = x0 + w, y1 = y0 + w, d = (new V2(x0 + w / 2, y0 + w / 2) - at).Length;
                    if (d < 34f || !ghOpen.ContainsKey(GhKey(bx * 3 + 1, by * 3 + 1))) continue;
                    float a = age - d / 700f, dice = Hash01(seed, bx * 311 + by * 7);
                    if (a <= 0f || dice < 0.25f) continue;
                    float h = (10f + 20f * dice) * EaseOut3(Mathf.Clamp01(a / 0.12f)) * (1f - Mathf.Clamp01((a - 0.16f) / 0.42f));
                    if (h < 0.8f) continue;
                    x0 += 0.8f; y0 += 0.8f; x1 -= 0.8f; y1 -= 0.8f;
                    System.Action<V2, V2, float> face = (p, q, side) =>
                    {
                        PvWallQuad(p, q, 0f, h, new Color(0.07f * side, 0.19f * side, 0.24f * side, 1f));
                        for (float z = Mathf.Repeat(Time.time * 9f, 5f); z < h - 1.5f; z += 5f) PvWallQuad(p, q, z, z + 1.4f, ArGlass.WithAlpha(0.28f * side));
                        if (h > 6f) PvWallQuad(p, q, h - 4f, h - 2.4f, ArFringe.WithAlpha(0.45f));
                        PvWallQuad(p, q, h - 1.8f, h, ArGlass.WithAlpha(0.9f));
                    };
                    if (x1 < pvCam.x) face(new V2(x1, y1), new V2(x1, y0), 0.8f); else if (x0 > pvCam.x) face(new V2(x0, y0), new V2(x0, y1), 0.8f);
                    face(new V2(x0, y1), new V2(x1, y1), 1f);
                    ArFlat(x0, y0, x1, y1, h, new Color(0.07f, 0.135f, 0.18f, 1f));
                    var ink = ArGlass.WithAlpha(0.8f);
                    ArFlat(x0, y0, x1, y0 + 1.5f, h, ink); ArFlat(x0, y1 - 1.5f, x1, y1, h, ink); ArFlat(x0, y0, x0 + 1.5f, y1, h, ink); ArFlat(x1 - 1.5f, y0, x1, y1, h, ink);
                }
        }
    }
}
