using UnityEngine;

namespace Arena
{
    /// The neon sign on the 3D desk (owner's pick B of https://claude.ai/artifact/63FpHZF3GixKARvqLkajLe): the game's hexagon and
    /// chevron as a little standing neon sign left of the monitor, a cyan hexagon tube round a gold chevron on a dark glass plate on a
    /// stand. The tubes are emissive boxes lit by their own point light; their soft halo is drawn on the UI just under the menus
    /// (DrawDeskNeonGlow, from DeskGuiBegin), as the built-in pipeline has no bloom. Now and then the tubes flicker.
    public partial class ArenaApp
    {
        static readonly D3 DeskSignAt = new D3(-3.45f, 1.25f, -0.9f);  // the hexagon's centre
        const float DeskSignR = 0.5f;
        static readonly Color SignCyan = new Color(0.36f, 0.84f, 1f), SignGold = new Color(1f, 0.8f, 0.35f);
        Material deskSignHex, deskSignChev;
        Light deskSignLight;

        /// One straight neon tube from a to b (in the hexagon's plane, facing you), t thick.
        void DeskTube(D3 a, D3 b, float t, Material m)
        {
            var d = b - a;
            float len = Mathf.Sqrt(d.x * d.x + d.y * d.y);
            var go = DeskPart("Neon", DeskBox(new D3(0f, 0f, 0f), new D3(len / 2f + t / 2f, t / 2f, t / 2f)), m);
            float ang = Mathf.Atan2(d.y, d.x);
            go.transform.position = ((a + b) * 0.5f).V;  // (the desk's root sits at the origin)
            go.transform.rotation = Quaternion.LookRotation(new Vector3(0f, 0f, 1f), new Vector3(-Mathf.Sin(ang), Mathf.Cos(ang), 0f));  // turned in its plane
        }

        Material DeskNeonMat(Color c)
        {
            var m = DeskMat(Color.Lerp(c, Color.white, 0.6f), 0.8f, 0f);
            m.SetColor("_EmissionColor", c * 2.2f);
            return m;
        }

        void BuildDeskNeonSign()
        {
            var s = DeskSignAt;
            var dark = DeskMat(new Color(0.06f, 0.07f, 0.09f), 0.7f, 0.6f);
            DeskPart("Sign stand", DeskBox(new D3(s.x, 0.05f, s.z), new D3(0.62f, 0.05f, 0.22f)), dark);
            DeskPart("Sign post", DeskBox(new D3(s.x, (0.1f + s.y - DeskSignR) / 2f, s.z + 0.05f), new D3(0.05f, (s.y - DeskSignR - 0.1f) / 2f + 0.02f, 0.05f)), dark);
            DeskPart("Sign plate", DeskBox(new D3(s.x, s.y, s.z + 0.06f), new D3(DeskSignR + 0.14f, DeskSignR + 0.14f, 0.015f)), DeskMat(new Color(0.03f, 0.035f, 0.05f), 0.9f, 0.3f));
            deskSignHex = DeskNeonMat(SignCyan);
            deskSignChev = DeskNeonMat(SignGold);
            float z = s.z - 0.01f;
            for (int i = 0; i < 6; i++)
            {
                float a0 = (i * 60f + 30f) * Mathf.Deg2Rad, a1 = ((i + 1) * 60f + 30f) * Mathf.Deg2Rad;
                DeskTube(new D3(s.x + Mathf.Cos(a0) * DeskSignR, s.y + Mathf.Sin(a0) * DeskSignR, z), new D3(s.x + Mathf.Cos(a1) * DeskSignR, s.y + Mathf.Sin(a1) * DeskSignR, z), 0.05f, deskSignHex);
            }
            DeskTube(new D3(s.x - 0.24f, s.y + 0.16f, z), new D3(s.x, s.y - 0.2f, z), 0.055f, deskSignChev);
            DeskTube(new D3(s.x, s.y - 0.2f, z), new D3(s.x + 0.24f, s.y + 0.16f, z), 0.055f, deskSignChev);
            deskSignLight = DeskLight(LightType.Point, new D3(s.x + 0.2f, s.y, s.z - 0.6f), default, new Color(0.5f, 0.78f, 1f), 1.6f, 5f, 0f, false);
        }

        /// The tubes' brightness: steady, with two quick dips every 7 s or so (none on Reduced effects).
        float DeskSignFlicker => NeonFlicker(Time.unscaledTime, 7.3f, 2.1f);

        void TickDeskNeonSign()
        {
            if (deskSignHex == null)
                return;
            float f = DeskSignFlicker;
            deskSignHex.SetColor("_EmissionColor", SignCyan * 2.2f * f);
            deskSignChev.SetColor("_EmissionColor", SignGold * 2.2f * f);
            deskSignLight.intensity = 1.6f * f;
        }

        /// The tubes' halo on the UI (Repaint, before the menus): a wide cyan glow and a tighter gold one, fading as the camera zooms in.
        void DrawDeskNeonGlow()
        {
            float a = (1f - DeskZoom) * DeskSignFlicker;
            if (a <= 0.01f || deskSignHex == null)
                return;
            var c = DeskToCanvas(DeskSignAt);
            var edge = DeskToCanvas(DeskSignAt + new D3(DeskSignR, 0f, 0f));
            float r = Mathf.Abs(edge.x - c.x);
            Ui.RadialGlow(new Rect(c.x - r * 2.6f, c.y - r * 2.6f, r * 5.2f, r * 5.2f), SignCyan.WithAlpha(0.32f * a));
            Ui.RadialGlow(new Rect(c.x - r * 1.4f, c.y - r * 1.4f, r * 2.8f, r * 2.8f), SignCyan.WithAlpha(0.3f * a));
            Ui.RadialGlow(new Rect(c.x - r * 0.8f, c.y - r * 0.9f, r * 1.6f, r * 1.6f), SignGold.WithAlpha(0.22f * a));
        }
    }
}
