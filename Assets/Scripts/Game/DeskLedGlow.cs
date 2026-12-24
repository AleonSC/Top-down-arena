using UnityEngine;

namespace Arena
{
    /// The LED glow on the 3D desk's drive and keyboard (owner, Dec 3), in the LED colour picked on the phone (DeskPhone.cs):
    /// the floppy slot lit from inside, throwing a fan of light out toward the viewer that fades over the keyboard (a real spot
    /// light for what it lands on, the ray itself drawn on the UI like the overhead cone, DeskLightCone.cs), brighter while a disk
    /// reads; the keyboard backlit, the plate under the keys glowing through the gaps and up the caps' sides, and a faint strip
    /// under the case's front lip pooling on the desk.
    public partial class ArenaApp
    {
        Material deskSlotMat, deskKbWellMat, deskKbSkirtMat, deskKbLipMat;
        Light deskSlotLight, deskKbLipLight;
        float deskSlotRead;  // 0..1, eased up while a disk reads

        const float SlotHalfW = 0.32f;           // the slit's half width (BuildDeskDrive)
        const float RayEndZ = -2.35f, RayEndY = 0.18f, RayEndHalfW = 1.05f;  // where the ray fades out: over the keyboard's back rows

        /// The slit's own glow (in place of the dark slit) and its light thrown forward and down onto the keyboard.
        Material BuildDeskSlotGlow()
        {
            deskSlotMat = DeskMat(Color.black, 0.2f, 0f);
            var s = DeskSlot;
            deskSlotLight = DeskLight(LightType.Spot, new D3(s.x, s.y, DeskDriveFront - 0.06f), new D3(s.x, 0f, RayEndZ), Color.white, 1.4f, 2.6f, 80f, false);
            deskSlotLight.renderMode = LightRenderMode.ForcePixel;
            ApplyDeskLedGlow();
            return deskSlotMat;
        }

        /// The keyboard's backlight materials (BuildDeskKeyboard uses them) and its lip strip.
        void BuildDeskKbGlow(float caseHx, float caseHz)
        {
            deskKbWellMat = DeskMat(new Color(0.04f, 0.045f, 0.06f), 0.1f, 0f);
            deskKbSkirtMat = DeskMat(new Color(0.11f, 0.125f, 0.16f), 0.45f, 0.2f);
            deskKbLipMat = DeskMat(Color.black, 0.3f, 0f);
            float front = DeskKb.z - caseHz;
            DeskPart("Keyboard lip strip", DeskBox(new D3(DeskKb.x, DeskKb.y + 0.006f, front + 0.02f), new D3(caseHx - 0.08f, 0.005f, 0.012f)), deskKbLipMat);
            deskKbLipLight = DeskLight(LightType.Spot, new D3(DeskKb.x, DeskKb.y + 0.02f, front + 0.04f), new D3(DeskKb.x, 0f, front - 0.6f), Color.white, 1.2f, 1.6f, 150f, false);
            ApplyDeskLedGlow();
        }

        /// The colours from the hue (ApplyDeskHue, and each frame for the slot's read pulse).
        void ApplyDeskLedGlow()
        {
            var led = DeskLed(0.72f);
            float read = 1f + 0.8f * deskSlotRead;
            if (deskSlotMat != null)
            {
                deskSlotMat.color = Color.Lerp(led, Color.white, 0.3f);
                deskSlotMat.SetColor("_EmissionColor", led * 1.8f * read);
            }
            if (deskSlotLight != null)
            {
                deskSlotLight.color = led;
                deskSlotLight.intensity = 1.4f * read;
            }
            if (deskKbWellMat != null)
                deskKbWellMat.SetColor("_EmissionColor", led * 0.55f);
            if (deskKbSkirtMat != null)
                deskKbSkirtMat.SetColor("_EmissionColor", led * 0.1f);
            if (deskKbLipMat != null)
            {
                deskKbLipMat.color = led;
                deskKbLipMat.SetColor("_EmissionColor", led * 1.2f);
            }
            if (deskKbLipLight != null)
                deskKbLipLight.color = led;
        }

        /// The read pulse: the slot brightens while the drive reads (TickDeskLights).
        void TickDeskSlotGlow(bool reading, float dt)
        {
            float to = reading && !fxReduced ? 1f : 0f;
            if (deskSlotRead == to)  // (MoveTowards lands exactly on it)
                return;
            deskSlotRead = Mathf.MoveTowards(deskSlotRead, to, dt * 4f);
            ApplyDeskLedGlow();
        }

        /// The ray on the UI, under the menus: a fan from the slit to a wider line over the keyboard, in slices (faint streaks) and
        /// bands (fading out), plus a soft halo round the slit; gone as the camera zooms into the glass.
        void DrawDeskSlotRay()
        {
            float a = 1f - DeskZoom;
            if (a <= 0.01f || deskSlotMat == null)
                return;
            var led = DeskLed(0.72f);
            float k = a * ((deskCreamOn ? 0f : 1f) + 0.6f * deskSlotRead);  // (the cream desk's own is in its pictures: only what a read adds)
            if (k <= 0.01f)
                return;
            var s = DeskSlot;
            var l0 = DeskToCanvas(new D3(s.x - SlotHalfW, s.y, DeskDriveFront - 0.03f));
            var r0 = DeskToCanvas(new D3(s.x + SlotHalfW, s.y, DeskDriveFront - 0.03f));
            float sw = Mathf.Abs(r0.x - l0.x);
            if (sw > 1f)
            {
                var c = (l0 + r0) * 0.5f;
                Ui.RadialGlow(new Rect(c.x - sw * 0.7f, c.y - sw * 0.12f, sw * 1.4f, sw * 0.24f), led.WithAlpha(0.35f * k));
            }
            if (!BeginUiGl())
                return;
            UiModelAt(V2.Zero, 1f);
            const int Slices = 28, Bands = 20;
            for (int i = 0; i < Slices; i++)
            {
                float u0 = i / (float)Slices, u1 = (i + 1) / (float)Slices, um = (u0 + u1) * 0.5f * 2f - 1f;
                float edge = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(um)), 0.6f);
                float streak = 0.75f + 0.25f * Mathf.Sin(um * 22f + 1.3f) * Mathf.Sin(um * 9f);
                for (int b = 0; b < Bands; b++)
                {
                    float t0 = b / (float)Bands, t1 = (b + 1) / (float)Bands, tm = (t0 + t1) * 0.5f;
                    float alpha = 0.16f * Mathf.Pow(1f - tm, 1.8f) * edge * streak * k;
                    if (alpha < 0.002f)
                        continue;
                    SetColor(led.ToRgba(alpha));
                    var p00 = RayPoint(u0, t0);
                    var p10 = RayPoint(u1, t0);
                    var p01 = RayPoint(u0, t1);
                    var p11 = RayPoint(u1, t1);
                    Tri(p00, p10, p11);
                    Tri(p00, p11, p01);
                }
            }
            EndUiGl();
        }

        /// A point of the ray on the canvas: u across it (0 left, 1 right), t along it (0 the slit, 1 its far end).
        V2 RayPoint(float u, float t)
        {
            var s = DeskSlot;
            float hw = Mathf.Lerp(SlotHalfW, RayEndHalfW, t);
            var p = DeskToCanvas(new D3(s.x + (u * 2f - 1f) * hw, Mathf.Lerp(s.y, RayEndY, t), Mathf.Lerp(DeskDriveFront - 0.03f, RayEndZ, t)));
            return new V2(p.x, p.y);
        }
    }
}
