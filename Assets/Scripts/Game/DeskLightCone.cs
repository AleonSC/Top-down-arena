using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// A light over the 3D desk (owner, Nov 29): a spot hung out of view above the computer shining straight down in a cone, lighting
    /// the desk with a real spot light, and the cone itself seen as a soft beam of haze, bright at the top and fading down to the
    /// desk (built-in pipeline has no volumetric light, so the beam is drawn on the UI under the menus: the cone's outline as the
    /// camera sees it, its apex and the circle it lights, filled in bands that fade toward the bottom).
    public partial class ArenaApp
    {
        static readonly D3 ConeApex = new D3(0f, 9f, -1.9f);   // the lamp, out of view above
        const float ConeHalfAngle = 18f;                         // degrees: the lit circle about as wide as the desk
        static readonly Color ConeColor = new Color(0.82f, 0.93f, 1f);
        readonly List<Vector2> coneHull = new List<Vector2>();
        readonly List<Vector2> conePts = new List<Vector2>();
        readonly List<Vector2> coneBand = new List<Vector2>(), coneTmp = new List<Vector2>();

        void BuildDeskLightCone()
        {
            var at = new D3(ConeApex.x, 0f, ConeApex.z);
            var l = DeskLight(LightType.Spot, ConeApex, at, ConeColor, 3.2f, 14f, ConeHalfAngle * 2f + 6f, true);
            l.renderMode = LightRenderMode.ForcePixel;
        }

        /// The beam on the UI, under the menus (from DeskGuiBegin on Repaint), fading as the camera zooms into the glass.
        void DrawDeskLightCone()
        {
            float a = 1f - DeskZoom;
            if (a <= 0.01f || deskRackRim == null)
                return;
            // the cone's outline on the canvas: the apex and the circle it lights on the desk, wrapped in their hull
            conePts.Clear();
            conePts.Add(DeskToCanvas(ConeApex));
            float r = ConeApex.y * Mathf.Tan(ConeHalfAngle * Mathf.Deg2Rad);
            for (int i = 0; i < 32; i++)
            {
                float ang = i * Mathf.PI * 2f / 32f;
                conePts.Add(DeskToCanvas(new D3(ConeApex.x + Mathf.Cos(ang) * r, 0f, ConeApex.z + Mathf.Sin(ang) * r)));
            }
            Hull(conePts, coneHull);
            if (coneHull.Count < 3)
                return;
            float top = float.MaxValue, bottom = float.MinValue;
            foreach (var p in coneHull)
            {
                top = Mathf.Min(top, p.y);
                bottom = Mathf.Max(bottom, p.y);
            }
            float y0 = Mathf.Max(top, -40f), y1 = Mathf.Min(bottom, H + 40f);
            if (y1 <= y0 || !BeginUiGl())
                return;
            UiModelAt(V2.Zero, 1f);
            const int Bands = 48;
            for (int b = 0; b < Bands; b++)
            {
                float ya = Mathf.Lerp(y0, y1, b / (float)Bands), yb = Mathf.Lerp(y0, y1, (b + 1) / (float)Bands);
                float u = (b + 0.5f) / Bands;  // 0 at the top
                float alpha = 0.13f * (1f - u) * (1f - u) + 0.02f * (1f - u);
                ClipBand(coneHull, ya, yb, coneBand);
                if (coneBand.Count < 3)
                    continue;
                SetColor(ConeColor.ToRgba(alpha * a));
                for (int i = 1; i + 1 < coneBand.Count; i++)
                    Tri(new V2(coneBand[0].x, coneBand[0].y), new V2(coneBand[i].x, coneBand[i].y), new V2(coneBand[i + 1].x, coneBand[i + 1].y));
            }
            EndUiGl();
        }

        /// The convex hull of pts (monotone chain), counter-clockwise.
        static void Hull(List<Vector2> pts, List<Vector2> hull)
        {
            hull.Clear();
            var p = new List<Vector2>(pts);
            p.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
            int n = p.Count;
            if (n < 3)
            {
                hull.AddRange(p);
                return;
            }
            var h = new Vector2[2 * n];
            int k = 0;
            for (int i = 0; i < n; i++)
            {
                while (k >= 2 && Cross2(h[k - 2], h[k - 1], p[i]) <= 0f) k--;
                h[k++] = p[i];
            }
            for (int i = n - 2, t = k + 1; i >= 0; i--)
            {
                while (k >= t && Cross2(h[k - 2], h[k - 1], p[i]) <= 0f) k--;
                h[k++] = p[i];
            }
            for (int i = 0; i < k - 1; i++)
                hull.Add(h[i]);
        }

        static float Cross2(Vector2 o, Vector2 a, Vector2 b) => (a.x - o.x) * (b.y - o.y) - (a.y - o.y) * (b.x - o.x);

        /// The convex polygon poly cut to the band ya <= y <= yb (Sutherland-Hodgman, two edges).
        void ClipBand(List<Vector2> poly, float ya, float yb, List<Vector2> outPoly)
        {
            ClipY(poly, ya, true, coneTmp);
            ClipY(coneTmp, yb, false, outPoly);
        }

        static void ClipY(List<Vector2> src, float y, bool keepBelow, List<Vector2> dst)
        {
            dst.Clear();
            int n = src.Count;
            for (int i = 0; i < n; i++)
            {
                Vector2 p = src[i], q = src[(i + 1) % n];
                bool pin = keepBelow ? p.y >= y : p.y <= y, qin = keepBelow ? q.y >= y : q.y <= y;
                if (pin)
                    dst.Add(p);
                if (pin != qin)
                {
                    float t = (y - p.y) / (q.y - p.y);
                    dst.Add(new Vector2(p.x + (q.x - p.x) * t, y));
                }
            }
        }
    }
}
