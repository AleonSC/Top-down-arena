using UnityEngine;

namespace Arena
{
    /// Neon under the 3D desk (owner, Nov 29): glowing tubes along the underside of the stand's frame (front and sides) and point
    /// lights under its lip that wash down the cabinet below, dancing to the music (MenuBeat.cs): the bass pulses their brightness,
    /// a beat flashes them toward white, and the mids drift the colour between cyan and violet. With no music (or effects off) they
    /// rest at a steady soft cyan.
    public partial class ArenaApp
    {
        Material deskGlowMat;
        readonly Light[] deskGlowLights = new Light[3];
        static readonly Color GlowCyan = new Color(0.2f, 0.85f, 1f), GlowViolet = new Color(0.62f, 0.35f, 1f);

        /// The tubes along the bottom of the apron, and three lights under the stand (front middle, left, right).
        void BuildDeskUnderglow(float x0, float zf, float zb, float y)
        {
            deskGlowMat = DeskMat(Color.Lerp(GlowCyan, Color.white, 0.5f), 0.9f, 0f);
            deskGlowMat.SetColor("_EmissionColor", GlowCyan * 2f);
            float cz = (zf + zb) / 2f, hz = (zb - zf) / 2f;
            const float t = 0.03f;
            DeskPart("Underglow", DeskBox(new D3(0f, y, zf + 0.02f), new D3(x0 - 0.12f, t, t)), deskGlowMat);
            DeskPart("Underglow", DeskBox(new D3(-x0 + 0.02f, y, cz), new D3(t, t, hz - 0.12f)), deskGlowMat);
            DeskPart("Underglow", DeskBox(new D3(x0 - 0.02f, y, cz), new D3(t, t, hz - 0.12f)), deskGlowMat);
            // (the lights sit just outside the cabinet under the lip, so they wash down its front and sides)
            deskGlowLights[0] = DeskLight(LightType.Point, new D3(0f, y - 0.25f, zf - 0.25f), default, GlowCyan, 1.5f, 4.5f, 0f, false);
            deskGlowLights[1] = DeskLight(LightType.Point, new D3(-x0 - 0.25f, y - 0.25f, cz), default, GlowCyan, 1.2f, 4f, 0f, false);
            deskGlowLights[2] = DeskLight(LightType.Point, new D3(x0 + 0.25f, y - 0.25f, cz), default, GlowCyan, 1.2f, 4f, 0f, false);
        }

        /// Every frame with the desk up: the music into the tubes and lights.
        void TickDeskUnderglow()
        {
            if (deskGlowMat == null)
                return;
            ReactTick(Time.unscaledTime);  // (once a frame: the spectrum and beats, MenuBeat.cs)
            float bass = Mathf.Clamp01((BeatBand(0) + BeatBand(1) + BeatBand(2)) * 2f / 3f);
            float mids = Mathf.Clamp01((BeatBand(8) + BeatBand(10) + BeatBand(12)) * 2f / 3f);
            float beat = Mathf.Clamp01(BeatPulse * 2f);
            float rest = fxReduced || !fxOn ? 0f : 0.08f * Mathf.Sin(Time.unscaledTime * 1.3f);  // a slow breath when the music is quiet
            var col = Color.Lerp(Color.Lerp(GlowCyan, GlowViolet, mids), Color.white, 0.45f * beat);
            float k = 0.55f + rest + 0.6f * bass + 0.6f * beat;
            deskGlowMat.SetColor("_EmissionColor", col * (1.2f + 1.6f * k));
            for (int i = 0; i < deskGlowLights.Length; i++)
            {
                var l = deskGlowLights[i];
                if (l == null)
                    continue;
                l.color = col;
                l.intensity = (i == 0 ? 1.5f : 1.2f) * k;
            }
        }
    }
}
