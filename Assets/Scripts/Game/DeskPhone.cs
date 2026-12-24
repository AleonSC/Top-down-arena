using UnityEngine;

namespace Arena
{
    /// The phone on the 3D desk and the LED colour it sets (owner, Nov 29): a smartphone lying diagonally on the desk's left front
    /// shows a hue circle; hover lights it, click opens a picker (a hue ring in a loadout window) whose hue colours the desk's LEDs:
    /// the Server room's lights and strips, the underglow under the desk's ledge, the light bar, the rack's rim, the trackpad's rim
    /// and the UI glows that go with them (DeskLed). Remembered (PlayerPrefs "desk_hue"; the default is the original cyan).
    public partial class ArenaApp
    {
        const float DefaultDeskHue = 0.535f;
        float deskHue = -1f;
        bool deskHueOpen, deskHueDrag;
        bool deskPhoneHover;
        float deskPhoneGlowK;
        static readonly D3 DeskPhoneAt = new D3(-2.92f, 0f, -2.85f);
        const float PhoneYaw = 32f, PhoneHw = 0.19f, PhoneHd = 0.38f;
        Material deskPhoneScreenMat, deskBarMat, deskPadRimMat;
        Light deskBarLight;
        Mesh deskPhoneScreen;
        static readonly Rect PhoneCell = new Rect(1010f, 508f, 104f, 208f);  // its screen on the disk atlas, beside the rack's cells

        float DeskHue
        {
            get
            {
                if (deskHue < 0f)
                    deskHue = PlayerPrefs.GetFloat("desk_hue", DefaultDeskHue);
                return deskHue;
            }
        }

        /// An LED colour in the picked hue: s its saturation, v its brightness.
        Color DeskLed(float s = 0.72f, float v = 1f) => Color.HSVToRGB(DeskHue, s, v);
        Color BarCyan => DeskLed(0.7f);
        Color GlowCyan => DeskLed(0.8f);

        void BuildDeskPhone()
        {
            var go = new GameObject("Phone") { layer = DeskLayer };
            go.transform.SetParent(deskRoot.transform, false);
            go.transform.position = DeskPhoneAt.V;
            float a = PhoneYaw * Mathf.Deg2Rad;
            go.transform.rotation = Quaternion.LookRotation(new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)), Vector3.up);
            var body = DeskMat(new Color(0.05f, 0.055f, 0.065f), 0.85f, 0.6f);
            var plain = new GameObject("Phone body") { layer = DeskLayer };  // (the cream desk has its own)
            plain.transform.SetParent(deskBuildRoot.transform, false);
            plain.transform.position = go.transform.position;
            plain.transform.rotation = go.transform.rotation;
            DeskPart("Phone body", DeskBox(new D3(0f, 0.012f, 0f), new D3(PhoneHw, 0.012f, PhoneHd)), body, plain);
            deskPhoneScreen = DeskTopQuad(new D3(0f, 0.0272f, 0f), PhoneHw - 0.015f, PhoneHd - 0.03f);
            deskPhoneScreenMat = Instantiate(deskGlassBase);  // unlit: the screen glows
            DeskPart("Phone screen", deskPhoneScreen, deskPhoneScreenMat, go);
        }

        /// The screen's texture and texture points (from EnsureDeskTextures, with the rack's).
        void DeskPhoneTextures(bool newRt, int w, int h)
        {
            if (deskPhoneScreenMat == null)
                return;
            if (newRt)
                deskPhoneScreenMat.mainTexture = deskDiskRt;
            deskPhoneScreen.uv = CellUv(PhoneCell, w, h);
        }

        /// The phone's screen on the disk atlas: dark, the hue circle with the picked hue marked, and LED under it.
        void DrawDeskPhoneScreen()
        {
            var r = PhoneCell;
            Ui.Fill(r, new Color(0.02f, 0.025f, 0.035f));
            float glow = deskPhoneGlowK;
            if (glow > 0.01f)
                Ui.Fill(r, DeskLed(0.5f).WithAlpha(0.12f * glow));
            var c = new V2(r.center.x, r.y + r.height * 0.42f);
            if (BeginUiGl())
            {
                UiModelAt(V2.Zero, 1f);
                DrawHueRing(c, 38f, 26f);
                float ang = DeskHue * MathX.Tau;
                Circle(c + V2.FromAngle(ang) * 32f, 5f, Rgba.White, 16);
                Circle(c, 14f, DeskLed().ToRgba(1f), 24);
                EndUiGl();
            }
            Ui.Label(new Rect(r.x, r.y + r.height * 0.74f, r.width, 16f), "LED", 12, DeskLed(0.4f), TextAnchor.MiddleCenter, true);
            Ui.Fill(new Rect(r.center.x - 14f, r.yMax - 14f, 28f, 3f), new Color(0.3f, 0.32f, 0.36f));
        }

        /// GL: a ring of every hue, round c from radius r0 to r1.
        void DrawHueRing(V2 c, float r1, float r0)
        {
            const int Segs = 72;
            for (int i = 0; i < Segs; i++)
            {
                float a0 = i * MathX.Tau / Segs, a1 = (i + 1) * MathX.Tau / Segs;
                SetColor(Color.HSVToRGB((i + 0.5f) / Segs, 0.8f, 1f).ToRgba(1f));
                V2 d0 = V2.FromAngle(a0), d1 = V2.FromAngle(a1);
                Quad(c + d0 * r0, c + d0 * r1, c + d1 * r1, c + d1 * r0);
            }
        }

        /// The ray under the pointer is on the phone (its box, a little loose; the picker shut, the carousel put away).
        bool DeskPhoneUnder(D3 o, D3 d) => !deskHueOpen && !DeskCarouselOut && DeskZoom < 0.01f && whoOpen
            && DeskHitBox(o, d, new D3(DeskPhoneAt.x, 0.03f, DeskPhoneAt.z), new D3(0.36f, 0.06f, 0.4f), out _);

        void TickDeskPhone(float dt)
        {
            float target = deskPhoneHover ? 1f : 0f;
            deskPhoneGlowK = fxReduced || !fxOn ? target : Mathf.MoveTowards(deskPhoneGlowK, target, dt * 6f);
        }

        void OpenDeskHue()
        {
            deskHueOpen = true;
            deskPhoneHover = false;
            MenuSound(Sfx.MenuKey);
        }

        void CloseDeskHue()
        {
            deskHueOpen = false;
            deskHueDrag = false;
            PlayerPrefs.SetFloat("desk_hue", DeskHue);
            SavePrefsSoon();
            MenuSound(Sfx.MenuKey, 0.6f);
        }

        /// A new hue: the LEDs built with one colour take it now (the rest read DeskLed as they draw).
        void SetDeskHue(float h)
        {
            deskHue = MathX.Fmod(h, 1f);
            ApplyDeskHue();
        }

        void ApplyDeskHue()
        {
            ApplyDeskLedGlow();  // the slot and keyboard (DeskLedGlow.cs)
            foreach (var l in deskGlowLights)
                if (l != null)
                    l.color = GlowCyan;
            if (deskBarMat != null)
            {
                deskBarMat.color = Color.Lerp(BarCyan, Color.white, 0.6f);
                deskBarMat.SetColor("_EmissionColor", BarCyan * 3.2f);
            }
            if (deskBarLight != null)
                deskBarLight.color = BarCyan;
            if (deskPadRimMat != null)
            {
                deskPadRimMat.color = BarCyan;
                deskPadRimMat.SetColor("_EmissionColor", BarCyan * 0.9f);
            }
        }

        static readonly Rect HueWin = new Rect(W / 2f - 190f, H / 2f - 220f, 380f, 420f);

        /// The picker: a loadout window with the hue ring (click or drag on it), the picked colour in its middle, RESET and DONE.
        void DrawDeskHuePicker()
        {
            var r = HueWin;
            var e = Event.current;
            if (e.type == EventType.Repaint)
                Ui.Fill(new Rect(0f, 0f, W, H), new Color(0f, 0f, 0f, 0.35f));
            DkPanel(r);
            DkTitle(new Rect(r.x + 18f, r.y + 14f, r.width - 36f, 16f), "LED COLOUR", 12);
            Ui.Label(new Rect(r.x + 18f, r.y + 34f, r.width - 36f, 16f), "SERVERS  ·  DESK  ·  DRIVE  ·  KEYS", 10, CrtStyle.Ink.WithAlpha(0.7f), TextAnchor.MiddleLeft, true);
            var c = new V2(r.center.x, r.y + 196f);
            const float R1 = 128f, R0 = 88f;
            if (BeginUiGl())
            {
                UiModelAt(V2.Zero, 1f);
                DrawHueRing(c, R1, R0);
                Circle(c, 62f, DeskLed().ToRgba(1f), 48);
                float ang = DeskHue * MathX.Tau;
                var m = c + V2.FromAngle(ang) * ((R0 + R1) / 2f);
                Circle(m, 15f, new Rgba(0.05f, 0.06f, 0.08f, 1f), 24);
                Circle(m, 12f, Rgba.White, 24);
                Circle(m, 9f, DeskLed().ToRgba(1f), 20);
                EndUiGl();
            }
            // clicking or dragging on the ring sets the hue, live
            var mp = e.mousePosition;
            float dist = new V2(mp.x - c.X, mp.y - c.Y).Length;
            bool onRing = dist >= R0 - 10f && dist <= R1 + 10f;
            if (e.type == EventType.MouseDown && e.button == 0 && onRing)
            {
                deskHueDrag = true;
                e.Use();
            }
            if (deskHueDrag && (e.type == EventType.MouseDown || e.type == EventType.MouseDrag || e.type == EventType.Used))
            {
                float h = Mathf.Atan2(mp.y - c.Y, mp.x - c.X) / MathX.Tau;
                SetDeskHue(h < 0f ? h + 1f : h);
                if (e.type == EventType.MouseDrag)
                    e.Use();
            }
            if (e.type == EventType.MouseUp && deskHueDrag)
            {
                deskHueDrag = false;
                e.Use();
            }
            if (DkKey(new Rect(r.x + 18f, r.yMax - 66f, 160f, 46f), "RESET", false, 14))
                SetDeskHue(DefaultDeskHue);
            if (DkTintKey(new Rect(r.xMax - 178f, r.yMax - 66f, 160f, 46f), "DONE", CrtStyle.Gold, false, 15))
                CloseDeskHue();
        }

        /// On the UI under the menus: the phone's glow when hovered, and its name.
        void DrawDeskPhoneGlow()
        {
            float k = deskPhoneGlowK * (1f - DeskZoom);
            if (k <= 0.01f)
                return;
            var c = DeskToCanvas(DeskPhoneAt);
            var e = DeskToCanvas(DeskPhoneAt + new D3(0.4f, 0f, 0f));
            float rw = Mathf.Abs(e.x - c.x) * 2.2f;
            Ui.RadialGlow(new Rect(c.x - rw, c.y - rw * 0.8f, rw * 2f, rw * 1.6f), DeskLed().WithAlpha(0.3f * k));
            Ui.Label(new Rect(c.x - 120f, c.y + rw * 0.55f, 240f, 18f), "LED COLOUR  ·  CLICK", 11, DeskLed().WithAlpha(k), TextAnchor.MiddleCenter, true);
        }
    }
}
