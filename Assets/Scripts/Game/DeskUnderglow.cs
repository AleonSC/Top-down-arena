using UnityEngine;

namespace Arena
{
    /// Neon under the 3D desk (owner, Nov 29): a glowing cyan LED strip all the way round the underside of the stand's top and point
    /// lights under its lip that wash down the cabinet below, steady and bright (no longer synced to the music).
    public partial class ArenaApp
    {
        Material deskGlowMat;
        readonly Light[] deskGlowLights = new Light[3];
        static readonly Color GlowCyan = new Color(0.2f, 0.85f, 1f);

        /// The tubes along the bottom of the apron, and three lights under the stand (front middle, left, right).
        void BuildDeskUnderglow(float x0, float zf, float zb, float y)
        {
            deskGlowMat = DeskMat(Color.Lerp(GlowCyan, Color.white, 0.5f), 0.9f, 0f);
            deskGlowMat.SetColor("_EmissionColor", GlowCyan * 4f);  // steady and bright (owner, Nov 29: no music sync)
            float cz = (zf + zb) / 2f, hz = (zb - zf) / 2f;
            // one LED strip all the way round under the lip: flat, a little wider than tall, its four runs meeting at the corners
            const float th = 0.025f, tw = 0.05f;
            DeskPart("Underglow", DeskBox(new D3(0f, y, zf + 0.02f), new D3(x0 + tw, th, tw)), deskGlowMat);
            DeskPart("Underglow", DeskBox(new D3(0f, y, zb - 0.02f), new D3(x0 + tw, th, tw)), deskGlowMat);
            DeskPart("Underglow", DeskBox(new D3(-x0 + 0.02f, y, cz), new D3(tw, th, hz + tw)), deskGlowMat);
            DeskPart("Underglow", DeskBox(new D3(x0 - 0.02f, y, cz), new D3(tw, th, hz + tw)), deskGlowMat);
            // (the lights sit just outside the cabinet under the lip, so they wash down its front and sides)
            deskGlowLights[0] = DeskLight(LightType.Point, new D3(0f, y - 0.25f, zf - 0.25f), default, GlowCyan, 3f, 5f, 0f, false);
            deskGlowLights[1] = DeskLight(LightType.Point, new D3(-x0 - 0.25f, y - 0.25f, cz), default, GlowCyan, 2.4f, 4.5f, 0f, false);
            deskGlowLights[2] = DeskLight(LightType.Point, new D3(x0 + 0.25f, y - 0.25f, cz), default, GlowCyan, 2.4f, 4.5f, 0f, false);
        }
    }
}
