using UnityEngine;

namespace Arena
{
    /// Visitors in the synthwave menu's sky (owner, Nov 29; DrawSynthScene in DeskMenu.cs): every few seconds a shooting star streaks
    /// across it, and now and then (rarer) a UFO glides by, bobbing, its rim lights chasing. Both come from the time alone (hashed
    /// slots), so there's no state to keep; off with effects off. Preview: SKY=<seconds> shot.sh x menu (skyPreviewT).
    public partial class ArenaApp
    {
        const float StarSlot = 6f, StarDur = 0.85f, UfoSlot = 45f, UfoDur = 11f;
        float skyPreviewT = -1f;  // the previews' clock for the visitors

        /// GL, behind the sun: the shooting star of this moment's slot, if it's flying.
        void DrawSkyStars(float t)
        {
            if (!fxOn)
                return;
            if (skyPreviewT >= 0f)
                t = skyPreviewT;
            int k = Mathf.FloorToInt(t / StarSlot);
            if (Hash(k * 17 + 2) > 0.8f)
                return;  // a quiet slot now and then
            float s = (t - (k * StarSlot + 0.4f + Hash(k * 31 + 7) * 4.2f)) / StarDur;
            if (s < 0f || s > 1f)
                return;
            bool right = Hash(k * 11 + 5) < 0.5f;
            float ang = (8f + Hash(k * 23 + 9) * 14f) * Mathf.Deg2Rad;
            var dir = new V2(right ? Mathf.Cos(ang) : -Mathf.Cos(ang), Mathf.Sin(ang));
            var from = new V2(W * (0.12f + Hash(k * 41 + 3) * 0.76f), 14f + Hash(k * 7 + 1) * 70f);
            float travel = 420f + Hash(k * 3 + 8) * 220f;
            var head = from + dir * (travel * EaseOut(s));
            float fade = Mathf.Min(1f, s * 6f) * (1f - Seg(s, 0.7f, 1f));
            float len = 210f * Mathf.Min(1f, s * 3f);
            const int Bits = 10;  // the tail: thinner and fainter toward its end
            for (int i = 0; i < Bits; i++)
            {
                float u0 = i / (float)Bits, u1 = (i + 1f) / Bits;
                float a = (1f - u0) * (1f - u0) * fade;
                Line(head - dir * (len * u0), head - dir * (len * u1), 3.4f * (1f - u0 * 0.7f), new Rgba(0.8f, 0.93f, 1f, a));
            }
            Line(head - dir * len * 0.6f, head, 12f, new Rgba(0.5f, 0.8f, 1f, 0.18f * fade));
            Circle(head, 10f, new Rgba(0.6f, 0.85f, 1f, 0.28f * fade), 16);
            Circle(head, 3.2f, new Rgba(1f, 1f, 1f, fade), 10);
        }

        /// GL, in front of the sun and behind the mountains: the UFO of this moment's slot, if one is passing.
        void DrawSkyUfo(float t)
        {
            if (!fxOn)
                return;
            if (skyPreviewT >= 0f)
                t = skyPreviewT;
            int k = Mathf.FloorToInt(t / UfoSlot);
            if (k != 1 && Hash(k * 29 + 5) > 0.6f)  // the first comes a minute or so in, then about every other slot
                return;
            float t0 = k * UfoSlot + 4f + Hash(k * 13 + 4) * (UfoSlot - UfoDur - 8f);
            float s = (t - t0) / UfoDur;
            if (s < 0f || s > 1f)
                return;
            bool right = Hash(k * 19 + 6) < 0.5f;
            float x = Mathf.Lerp(-80f, W + 80f, right ? s : 1f - s);
            float y = 204f + Hash(k * 37 + 2) * 18f + Mathf.Sin((t - t0) * 2.1f) * 5f;  // under the title, in front of the sun
            float tilt = Mathf.Cos((t - t0) * 2.1f) * 0.06f + (right ? 0.05f : -0.05f);
            var c = new V2(x, y);
            DrawUfo(c, tilt, t - t0);
        }

        /// The saucer at c (canvas), tipped by tilt (radians): its glow, a faint beam, the disc with chasing rim lights, the glass dome.
        void DrawUfo(V2 c, float tilt, float age)
        {
            var neon = DeskLed(0.75f);
            Circle(c, 70f, Rg(neon, 0.05f), 32);
            Circle(c, 40f, Rg(neon, 0.08f), 28);
            // a faint beam under it, flickering on and off
            float beam = Mathf.Clamp01(Mathf.Sin(age * 0.9f) * 3f - 1.6f);
            if (beam > 0f)
            {
                SetColor(Rg(neon, 0.12f * beam));
                Quad(c + new V2(-12f, 6f), c + new V2(12f, 6f), c + new V2(34f, 90f), c + new V2(-34f, 90f));
            }
            // the disc: a dark underside, a lit metal top edge
            Ellipse(c + Rot(new V2(0f, 2f), tilt), 46f, 11f, tilt, new Rgba(0.08f, 0.1f, 0.16f, 1f));
            Ellipse(c + Rot(new V2(0f, -1f), tilt), 44f, 7f, tilt, new Rgba(0.42f, 0.5f, 0.62f, 1f));
            Ellipse(c + Rot(new V2(0f, -2.5f), tilt), 34f, 4f, tilt, new Rgba(0.66f, 0.74f, 0.86f, 1f));
            // the dome
            var dc = c + Rot(new V2(0f, -5f), tilt);
            SetColor(Rg(Color.Lerp(neon, Color.white, 0.35f), 0.85f));
            const int Segs = 16;
            for (int i = 0; i < Segs; i++)
            {
                float a0 = Mathf.PI + i * Mathf.PI / Segs, a1 = Mathf.PI + (i + 1) * Mathf.PI / Segs;
                Tri(dc, dc + Rot(new V2(Mathf.Cos(a0) * 16f, Mathf.Sin(a0) * 12f), tilt), dc + Rot(new V2(Mathf.Cos(a1) * 16f, Mathf.Sin(a1) * 12f), tilt));
            }
            Circle(dc + Rot(new V2(-5f, -6f), tilt), 2.5f, new Rgba(1f, 1f, 1f, 0.7f), 8);
            // rim lights chasing round the disc
            const int Lights = 7;
            for (int i = 0; i < Lights; i++)
            {
                float u = (i + 0.5f) / Lights;
                var p = c + Rot(new V2(Mathf.Lerp(-38f, 38f, u), 3.5f + Mathf.Sin(u * Mathf.PI) * 3f), tilt);
                bool on = (Mathf.FloorToInt(age * 8f) + i) % 3 == 0;
                var col = i % 2 == 0 ? new Rgba(1f, 0.85f, 0.3f, 1f) : Rg(neon, 1f);
                if (on)
                    Circle(p, 5f, new Rgba(col.R, col.G, col.B, 0.3f), 10);
                Circle(p, on ? 2.2f : 1.6f, on ? col : new Rgba(col.R * 0.4f, col.G * 0.4f, col.B * 0.4f, 1f), 8);
            }
        }

        /// GL: a filled ellipse round c, half sizes rx and ry, turned by a.
        void Ellipse(V2 c, float rx, float ry, float a, Rgba col)
        {
            SetColor(col);
            const int Segs = 28;
            V2 prev = c + Rot(new V2(rx, 0f), a);
            for (int i = 1; i <= Segs; i++)
            {
                float u = i * MathX.Tau / Segs;
                var next = c + Rot(new V2(Mathf.Cos(u) * rx, Mathf.Sin(u) * ry), a);
                Tri(c, prev, next);
                prev = next;
            }
        }
    }
}
