using UnityEngine;

namespace Arena
{
    /// The 3D desk keyboard's trackpad (owner, Nov 29): a module on the keyboard's right end, its case matching the keyboard's, with a
    /// dark glass pad in a soft cyan rim and two buttons in front of it. A small glowing dot on the pad follows the real mouse.
    public partial class ArenaApp
    {
        GameObject deskPadDot;
        D3 deskPadCentre;
        const float PadHx = 0.2f, PadHz = 0.4f;

        void BuildDeskTrackpad()
        {
            float tw = 18.5f * DeskU, kd = (5f + 1.35f) * DeskU;
            float caseHx = tw / 2f + 0.17f, caseHz = kd / 2f + 0.17f, top = DeskKb.y + 0.145f;
            const float modHx = 0.3f;
            float mx = DeskKb.x + caseHx + modHx;
            var shell = DeskMat(new Color(0.1f, 0.11f, 0.145f), 0.55f, 0.35f);  // (the keyboard case's own colour)
            DeskPart("Trackpad case", DeskBox(new D3(mx, DeskKb.y + 0.07f, DeskKb.z), new D3(modHx, 0.075f, caseHz)), shell);
            // the pad: dark glass a hair proud of the case, a thin cyan rim round it
            deskPadCentre = new D3(mx, top + 0.004f, DeskKb.z + 0.12f);
            var glass = DeskMat(new Color(0.02f, 0.025f, 0.035f), 0.95f, 0.2f);
            DeskPart("Trackpad", DeskBox(deskPadCentre, new D3(PadHx, 0.004f, PadHz)), glass);
            var rim = DeskMat(BarCyan, 0.9f, 0f);
            rim.SetColor("_EmissionColor", BarCyan * 0.9f);
            deskPadRimMat = rim;  // (its colour follows the phone's hue, DeskPhone.cs)
            float ry = top + 0.006f, w = 0.008f;
            var c = deskPadCentre;
            DeskPart("Pad rim", DeskBox(new D3(c.x, ry, c.z - PadHz - w), new D3(PadHx + w * 2f, 0.003f, w)), rim);
            DeskPart("Pad rim", DeskBox(new D3(c.x, ry, c.z + PadHz + w), new D3(PadHx + w * 2f, 0.003f, w)), rim);
            DeskPart("Pad rim", DeskBox(new D3(c.x - PadHx - w, ry, c.z), new D3(w, 0.003f, PadHz)), rim);
            DeskPart("Pad rim", DeskBox(new D3(c.x + PadHx + w, ry, c.z), new D3(w, 0.003f, PadHz)), rim);
            // two buttons in front of it
            var key = DeskMat(new Color(0.16f, 0.18f, 0.22f), 0.6f, 0.3f);
            float bz = DeskKb.z - caseHz + 0.12f;
            DeskPart("Pad button", DeskBox(new D3(mx - 0.105f, top + 0.012f, bz), new D3(0.095f, 0.012f, 0.06f)), key);
            DeskPart("Pad button", DeskBox(new D3(mx + 0.105f, top + 0.012f, bz), new D3(0.095f, 0.012f, 0.06f)), key);
            // the finger: a small glowing dot
            var dot = DeskMat(Color.white, 0.9f, 0f);
            dot.SetColor("_EmissionColor", new Color(0.55f, 0.92f, 1f) * 2.2f);
            deskPadDot = DeskPart("Pad dot", DeskBox(new D3(0f, 0f, 0f), new D3(0.018f, 0.002f, 0.018f)), dot);
        }

        /// The dot on the pad where the mouse is on the screen (left to right across it, bottom to top along it).
        void TickDeskTrackpad()
        {
            if (deskPadDot == null)
                return;
            float u = Input.mousePosition.x / Mathf.Max(1, UnityEngine.Screen.width) * 2f - 1f;
            float v = Input.mousePosition.y / Mathf.Max(1, UnityEngine.Screen.height) * 2f - 1f;
            u = Mathf.Clamp(u, -1f, 1f) * (PadHx - 0.03f);
            v = Mathf.Clamp(v, -1f, 1f) * (PadHz - 0.03f);
            deskPadDot.transform.position = (deskPadCentre + new D3(u, 0.006f, v)).V;
        }
    }
}
