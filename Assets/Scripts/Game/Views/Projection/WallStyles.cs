using UnityEngine;

namespace Arena
{
    /// The 3D view's wall and arena dress options (mock-ups to pick from; `pvWallStyle`, preview `WALLSTYLE=<n>`):
    /// 0 the plain look, 1 Neon Trim, 2 Tech Panels, 3 Grounded, 4 Holo Glass, 5 Deluxe (2 + 3 + Neon's top bloom).
    /// Hooks: `PvFaceStyle` per wall piece (PvFace), `PvLidStyle` per lid strip (PvBoxTop), `PvFloorStyle` (PvWalls).
    public partial class ArenaApp
    {
        internal int pvWallStyle;

        bool WsNeon => pvWallStyle == 1;
        bool WsPanels => pvWallStyle == 2 || pvWallStyle == 5;
        bool WsGround => pvWallStyle == 3 || pvWallStyle == 5;
        bool WsGlass => pvWallStyle == 4;
        bool WsBloom => pvWallStyle == 1 || pvWallStyle == 4 || pvWallStyle == 5;

        /// A wall face's colour's alpha (Holo Glass: see-through).
        float PvFaceAlpha => WsGlass ? 0.55f : 1f;

        /// A wall piece (p to q, the i-th of n along its side) dressed after its plain look.
        void PvFaceStyle(V2 p, V2 q, V2 outward, int i, int n)
        {
            if (pvWallStyle == 0)
                return;
            var ink = Ink.ToColor();
            var core = NeonCore.ToColor();
            float H = PvWallH;
            if (WsGround)  // dark at the foot, catching light at the top
                PvGradQuad(p, q, 0f, H * 0.6f, new Color(0f, 0f, 0f, 0.55f), new Color(0f, 0f, 0f, 0f), false);
            if (WsPanels)
            {
                V2 d = (q - p).Normalized();
                float len = (q - p).Length;
                if (len > 16f)
                {
                    V2 a = p + d * 5f, b = q - d * 5f;
                    var sh = new Color(0f, 0f, 0f, 0.35f);
                    PvWallQuad(a, b, 9f, H - 12f, sh);                              // the recess
                    PvWallQuad(a, b, H - 13f, H - 12f, ink.WithAlpha(0.35f));        // its lit top lip
                    PvWallQuad(a, b, 9f, 10f, new Color(0f, 0f, 0f, 0.5f));          // its shadowed foot
                    PvWallQuad(a, a + d * 1f, 9f, H - 12f, ink.WithAlpha(0.18f));
                    PvWallQuad(b - d * 1f, b, 9f, H - 12f, ink.WithAlpha(0.18f));
                    // a status light per panel, every other one amber
                    V2 m = (a + b) * 0.5f;
                    var lamp = (i % 3 == 1) ? new Color(1f, 0.7f, 0.25f, 1f) : core;
                    bool was = pvGlowNow;
                    pvGlowNow = true;
                    PvWallQuad(m - d * 6f, m + d * 6f, H - 20f, H - 17f, lamp.WithAlpha(0.9f));
                    PvGradQuad(m - d * 10f, m + d * 10f, H - 26f, H - 20f, lamp.WithAlpha(0f), lamp.WithAlpha(0.25f), true);
                    PvGradQuad(m - d * 10f, m + d * 10f, H - 17f, H - 11f, lamp.WithAlpha(0.25f), lamp.WithAlpha(0f), true);
                    pvGlowNow = was;
                }
            }
            if (WsNeon)
            {
                bool was = pvGlowNow;
                pvGlowNow = true;
                PvWallQuad(p, q, H * 0.42f, H * 0.42f + 1.5f, core.WithAlpha(0.8f));       // the mid band
                PvGradQuad(p, q, H * 0.42f - 6f, H * 0.42f, ink.WithAlpha(0f), ink.WithAlpha(0.3f), true);
                PvGradQuad(p, q, H * 0.42f + 1.5f, H * 0.42f + 7.5f, ink.WithAlpha(0.3f), ink.WithAlpha(0f), true);
                V2 d = (q - p).Normalized();
                PvWallQuad(p, p + d * 2f, 3f, H - 4f, ink.WithAlpha(0.55f));               // the strip at each joint
                PvWallQuad(p, q, 2.5f, 5f, ink.WithAlpha(0.5f));                            // the skirting glow
                pvGlowNow = was;
            }
            if (WsGlass)
            {
                bool was = pvGlowNow;
                pvGlowNow = true;
                for (float z = 6f; z < H - 6f; z += 6f)
                    PvWallQuad(p, q, z, z + 0.8f, ink.WithAlpha(0.12f));                    // scanlines
                PvGradQuad(p, q, 0f, 14f, ink.WithAlpha(0.35f), ink.WithAlpha(0f), true);
                pvGlowNow = was;
            }
            if (WsBloom)  // the lit top edge blooms down the face
            {
                bool was = pvGlowNow;
                pvGlowNow = true;
                PvGradQuad(p, q, H - 16f, H - 4f, ink.WithAlpha(0f), ink.WithAlpha(0.4f), true);
                pvGlowNow = was;
            }
        }

        /// A lid strip (sx0..sx1, sy0..sy1, the i-th of n along the box x0..y1) dressed after its plain look.
        void PvLidStyle(float sx0, float sy0, float sx1, float sy1, bool alongX, float x0, float y0, float x1, float y1, int i)
        {
            if (pvWallStyle == 0)
                return;
            var ink = Ink.ToColor();
            var core = NeonCore.ToColor();
            if (WsPanels)  // a dashed glowing line down the middle, rivets at the ends of each strip
            {
                bool was = pvGlowNow;
                pvGlowNow = true;
                if (alongX)
                {
                    float c = (y0 + y1) * 0.5f, ln = (sx1 - sx0);
                    PvLid(sx0 + ln * 0.2f, c - 1f, sx1 - ln * 0.2f, c + 1f, ink.WithAlpha(0.6f));
                }
                else
                {
                    float c = (x0 + x1) * 0.5f, ln = (sy1 - sy0);
                    PvLid(c - 1f, sy0 + ln * 0.2f, c + 1f, sy1 - ln * 0.2f, ink.WithAlpha(0.6f));
                }
                pvGlowNow = was;
            }
            if (WsNeon)  // a second, inner line round the lid
            {
                bool was = pvGlowNow;
                pvGlowNow = true;
                const float In = 7f, W = 1.2f;
                if (alongX)
                {
                    if (y1 - y0 > 2f * In + 4f)
                    {
                        float a = i == 0 ? x0 + In : sx0, b = sx1;
                        PvLid(a, y0 + In, b, y0 + In + W, core.WithAlpha(0.45f));
                        PvLid(a, y1 - In - W, b, y1 - In, core.WithAlpha(0.45f));
                    }
                }
                else if (x1 - x0 > 2f * In + 4f)
                {
                    float a = i == 0 ? y0 + In : sy0, b = sy1;
                    PvLid(x0 + In, a, x0 + In + W, b, core.WithAlpha(0.45f));
                    PvLid(x1 - In - W, a, x1 - In, b, core.WithAlpha(0.45f));
                }
                pvGlowNow = was;
            }
            if (WsGlass)  // a faint diagonal sheen
            {
                bool was = pvGlowNow;
                pvGlowNow = true;
                PvLid(sx0, sy0, sx1, sy1, ink.WithAlpha(0.06f));
                pvGlowNow = was;
            }
        }

        /// The floor round the walls: Grounded's contact shadow and a cyan wash; Neon's skirting light on the floor.
        void PvFloorStyle()
        {
            if (!(WsGround || WsNeon || WsGlass) || pvEye)
                return;
            bool wasWall = pvWallNow;
            pvWallNow = false;
            PvGroupAt(float.MaxValue);
            var ink = Ink.ToColor();
            foreach (var r in pvBoxes)
            {
                PvFloorEdge(true, r.Y0, r.X0, r.X1, -1f, ink);
                PvFloorEdge(true, r.Y1, r.X0, r.X1, 1f, ink);
                PvFloorEdge(false, r.X0, r.Y0, r.Y1, -1f, ink);
                PvFloorEdge(false, r.X1, r.Y0, r.Y1, 1f, ink);
            }
            pvWallNow = wasWall;
        }

        void PvFloorEdge(bool alongX, float at, float a, float b, float outward, Color ink)
        {
            PvOpen(alongX, at, a, b, outward);
            foreach (var iv in pvOpen)
            {
                if (WsGround)
                {
                    PvFloorBand(alongX, at, iv.x, iv.y, outward, 22f, new Color(0f, 0f, 0f, 0.6f), false);
                    PvFloorBand(alongX, at, iv.x, iv.y, outward, 10f, ink.WithAlpha(0.18f), true);
                }
                if (WsNeon || WsGlass)
                    PvFloorBand(alongX, at, iv.x, iv.y, outward, 16f, ink.WithAlpha(WsGlass ? 0.3f : 0.22f), true);
            }
        }

        /// A band on the floor along an edge, `w` out from it, `c` at the edge fading to nothing.
        void PvFloorBand(bool alongX, float at, float a, float b, float outward, float w, Color c, bool glow)
        {
            bool was = pvGlowNow;
            pvGlowNow = glow;
            var c0 = c.WithAlpha(0f);
            float o = at + outward * w;
            int n = Mathf.Max(1, Mathf.CeilToInt((b - a) / PvSeg));
            for (int k = 0; k < n; k++)
            {
                float s0 = Mathf.Lerp(a, b, (float)k / n), s1 = Mathf.Lerp(a, b, (float)(k + 1) / n);
                Vector3 p0 = alongX ? PvToCam(s0, at, 0f) : PvToCam(at, s0, 0f), p1 = alongX ? PvToCam(s1, at, 0f) : PvToCam(at, s1, 0f);
                Vector3 q0 = alongX ? PvToCam(s0, o, 0f) : PvToCam(o, s0, 0f), q1 = alongX ? PvToCam(s1, o, 0f) : PvToCam(o, s1, 0f);
                glCur = c; PvVtx(p0); PvVtx(p1); glCur = c0; PvVtx(q1);
                glCur = c; PvVtx(p0); glCur = c0; PvVtx(q1); PvVtx(q0);
            }
            pvGlowNow = was;
        }

        /// A wall quad with c0 at z0 and c1 at z1.
        void PvGradQuad(V2 p, V2 q, float z0, float z1, Color c0, Color c1, bool glow)
        {
            bool was = pvGlowNow;
            pvGlowNow = glow;
            Vector3 a = PvToCam(p.X, p.Y, z0), b = PvToCam(q.X, q.Y, z0), d = PvToCam(q.X, q.Y, z1), e = PvToCam(p.X, p.Y, z1);
            glCur = c0; PvVtx(a); PvVtx(b); glCur = c1; PvVtx(d);
            glCur = c0; PvVtx(a); glCur = c1; PvVtx(d); PvVtx(e);
            pvGlowNow = was;
        }
    }
}
