using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Neon under the 3D desk (owner, Nov 29): a hidden LED strip all the way round under the stand's ledge, seen only by its light.
    /// The strip is a row of real spot lights tucked under the ledge (front and both sides), each pointing down and a little in at
    /// the cabinet, so their cones wash down its faces from just under the lip as a strip would; per-pixel (ForcePixel) so every
    /// one of them lights the cabinet.
    public partial class ArenaApp
    {
        readonly List<Light> deskGlowLights = new List<Light>();
        static readonly Color GlowCyan = new Color(0.2f, 0.85f, 1f);

        /// The lights under the ledge round the cabinet (x ±cx, front z cf, back z zb, its top at y top).
        void BuildDeskUnderglow(float cx, float cf, float zb, float top, float h, Color body)
        {
            deskGlowLights.Clear();
            float y = top - 0.03f, gap = 0.16f;  // just under the ledge, in the gap between its edge and the cabinet
            const int front = 7, side = 4;
            for (int i = 0; i < front; i++)
            {
                float x = Mathf.Lerp(-cx + 0.25f, cx - 0.25f, i / (front - 1f));
                DeskStripLight(new D3(x, y, cf - gap), new D3(0f, -1f, 0.32f));
            }
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < side; i++)
                {
                    float z = Mathf.Lerp(cf + 0.3f, zb - 0.3f, i / (side - 1f));
                    DeskStripLight(new D3(s * (cx + gap), y, z), new D3(-s * 0.32f, -1f, 0f));
                }
        }

        void DeskStripLight(D3 at, D3 dir)
        {
            var l = DeskLight(LightType.Spot, at, at + dir.Norm, GlowCyan, 4.5f, 3.6f, 115f, false);  // (brighter, reaching the floor: owner, Nov 29)
            l.renderMode = LightRenderMode.ForcePixel;
            deskGlowLights.Add(l);
        }
    }
}
