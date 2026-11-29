using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Neon under the 3D desk (owner, Nov 29): a hidden strip all the way round under the stand's top, seen only by its light. The
    /// cabinet's front and sides glow cyan, brightest just under the lip and fading down (an emission gradient on skins over those
    /// faces, so the whole length lights evenly), and point lights under the lip throw the colour onto the handles and round about.
    public partial class ArenaApp
    {
        readonly Light[] deskGlowLights = new Light[3];
        static readonly Color GlowCyan = new Color(0.2f, 0.85f, 1f);

        /// The glow: skins over the cabinet's front and sides (x ±cx, front z cf, back z zb, from y top down h), and three lights
        /// just outside it under the lip (front middle, left, right).
        void BuildDeskUnderglow(float cx, float cf, float zb, float top, float h, Color body)
        {
            var glow = DeskMat(body, 0.45f, 0.6f);
            glow.SetTexture("_EmissionMap", DeskGlowRamp());
            glow.SetColor("_EmissionColor", GlowCyan * 2.6f);
            float cy = top - h / 2f, hy = h / 2f, cz = (cf + zb) / 2f, hz = (zb - cf) / 2f;
            const float off = 0.003f;  // (just off the faces: the door seams and handles still sit in front)
            DeskPart("Underglow", DeskGlowSkin(new D3(0f, cy, cf - off), new D3(cx, 0f, 0f), hy), glow);        // front, facing you
            DeskPart("Underglow", DeskGlowSkin(new D3(-cx - off, cy, cz), new D3(0f, 0f, -hz), hy), glow);      // left
            DeskPart("Underglow", DeskGlowSkin(new D3(cx + off, cy, cz), new D3(0f, 0f, hz), hy), glow);        // right
            float ly = top + 0.05f;
            deskGlowLights[0] = DeskLight(LightType.Point, new D3(0f, ly, cf - 0.35f), default, GlowCyan, 3f, 5f, 0f, false);
            deskGlowLights[1] = DeskLight(LightType.Point, new D3(-cx - 0.35f, ly, cz), default, GlowCyan, 2.4f, 4.5f, 0f, false);
            deskGlowLights[2] = DeskLight(LightType.Point, new D3(cx + 0.35f, ly, cz), default, GlowCyan, 2.4f, 4.5f, 0f, false);
        }

        /// A flat skin round c spanning ±u across and ±hy up, facing Cross(up, u), its texture's v running from 0 at the foot to 1 at
        /// the top (so the glow ramp is brightest under the lip whichever way it faces).
        static Mesh DeskGlowSkin(D3 c, D3 u, float hy)
        {
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            DeskFace(v, uv, t, c, u, new D3(0f, hy, 0f));
            return DeskMesh(v, uv, t);
        }

        /// The glow's falloff, bottom (dark) to top (bright): a bright band right under the lip, then an exponential fade.
        static Texture2D DeskGlowRamp()
        {
            const int N = 128;
            var px = new Color[4 * N];
            for (int y = 0; y < N; y++)
            {
                float d = 1f - y / (N - 1f);  // 0 at the top
                float k = Mathf.Exp(-d * 7f) + 0.6f * Mathf.Exp(-d * 40f);
                for (int x = 0; x < 4; x++)
                    px[y * 4 + x] = new Color(k, k, k);
            }
            var tex = new Texture2D(4, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }
    }
}
