using UnityEngine;

namespace Arena
{
    /// The 3D view's Grounded walls (picked from the "3D Wall Looks" options): each face darkens toward its foot, and the
    /// floor round the walls gets a soft contact shadow with a faint cyan rim, so the walls sit on the floor.
    /// Hooks: `PvFaceStyle` per wall piece (PvFace), `PvFloorStyle` (PvWalls).
    public partial class ArenaApp
    {
        const float PvFootDark = 0.55f, PvShadowW = 22f, PvShadowA = 0.6f, PvRimW = 10f, PvRimA = 0.18f;

        /// A wall piece (p to q): dark at the foot, fading out up to 60% of its height.
        void PvFaceStyle(V2 p, V2 q)
        {
            PvGradQuad(p, q, 0f, PvWallH * 0.6f, new Color(0f, 0f, 0f, PvFootDark), new Color(0f, 0f, 0f, 0f), false);
        }

        /// The floor round the walls: a contact shadow and a cyan wash along each open edge (none where boxes join).
        void PvFloorStyle()
        {
            if (pvEye)
                return;
            bool wasWall = pvWallNow;
            pvWallNow = false;
            PvGroupAt(float.MaxValue);
            var ink = Ink.ToColor();
            const float S = PvShadowW > PvRimW ? PvShadowW : PvRimW;  // (how far its bands reach out)
            foreach (var r in pvBoxes)
            {
                if (PvOffScreen(r.X0 - S, r.Y0 - S, 0f, r.X1 + S, r.Y1 + S, 0f))
                    continue;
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
                PvFloorBand(alongX, at, iv.x, iv.y, outward, PvShadowW, new Color(0f, 0f, 0f, PvShadowA), false);
                if (arNeon > 0.01f)  // (no neon round a boss's own walls)
                    PvFloorBand(alongX, at, iv.x, iv.y, outward, PvRimW, ink.WithAlpha(PvRimA * arNeon), true);
            }
        }

        /// A band on the floor along an edge, `w` out from it, `c` at the edge fading to nothing.
        void PvFloorBand(bool alongX, float at, float a, float b, float outward, float w, Color c, bool glow)
        {
            bool was = pvGlowNow;
            pvGlowNow = glow;
            var c0 = c.WithAlpha(0f);
            float o = at + outward * w, lo = Mathf.Min(at, o), hi = Mathf.Max(at, o);
            bool off = alongX ? PvOffHoles(a, lo, b, hi) : PvOffHoles(lo, a, hi, b);  // (none over a pit at its foot: Holes.cs)
            int n = pvGpu ? 1 : Mathf.Max(1, Mathf.CeilToInt((b - a) / PvSeg));  // (the card cuts a long one at the camera itself, and hazes each pixel)
            for (int k = 0; k < n; k++)
            {
                float s0 = Mathf.Lerp(a, b, (float)k / n), s1 = Mathf.Lerp(a, b, (float)(k + 1) / n);
                Vector3 p0 = alongX ? PvToCam(s0, at, 0f) : PvToCam(at, s0, 0f), p1 = alongX ? PvToCam(s1, at, 0f) : PvToCam(at, s1, 0f);
                Vector3 q0 = alongX ? PvToCam(s0, o, 0f) : PvToCam(o, s0, 0f), q1 = alongX ? PvToCam(s1, o, 0f) : PvToCam(o, s1, 0f);
                glCur = c; PvVtx(p0); PvVtx(p1); glCur = c0; PvVtx(q1);
                glCur = c; PvVtx(p0); glCur = c0; PvVtx(q1); PvVtx(q0);
            }
            if (off)
                PvHoleEnd();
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
