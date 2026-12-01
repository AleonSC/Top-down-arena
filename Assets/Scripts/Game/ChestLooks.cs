using UnityEngine;

namespace Arena
{
    /// The chests' look with Visual effects on (Core ChestKind, Props.cs), "Slate minimal" (owner's pick, Dec 2026): a dark slab with a
    /// faint hologram in its kind's ink, one crisp outline and lid seam, and its emblem big on a framed slab plate; once open, light pours
    /// out with the emblem rising out of it. Upgrade (green, chevrons), Gold (coin), Vector (the vector arrow, also the vector chest node),
    /// Relic (violet, cut corners, a gem; the relic node), Piece chest (orange, a floor-plan card), Buildables (pink, blueprint grid, a
    /// wrench), Gadget (red, a magnet) and Generic (pale silver, a die: anything can be in it). Preview: CHESTLOOKS=1 (Tools/Preview/ShotChests.cs).
    public partial class ArenaApp
    {
        static readonly Rgba[] ChestKindInk =  // by ChestKind
        {
            new Rgba(0.4f, 1f, 0.5f),     // Upgrade
            new Rgba(1f, 0.81f, 0.35f),   // Gold
            new Rgba(0.3f, 0.88f, 1f),    // Vector (VecCyan)
            new Rgba(0.78f, 0.5f, 1f),    // Relic
            new Rgba(1f, 0.55f, 0.3f),    // Piece chest
            new Rgba(1f, 0.4f, 0.72f),    // Buildables (Black Market)
            new Rgba(0.92f, 0.2f, 0.22f), // Gadget chest (MagRed)
            Game.GenericInk,              // Generic chest (pale silver)
        };

        static Rgba ChestInkOf(ChestKind k) => (int)k < ChestKindInk.Length ? ChestKindInk[(int)k] : ChestKindInk[0];

        /// A chest of this kind centred on c: closed, or open openT seconds ago (the light and the rising emblems fade by 2.5 s, so a spent
        /// node's chest passes a big openT and shows just the lifted lid).
        void DrawChestLook(V2 c, float a, float t, ChestKind look, bool isOpen, float openT)
        {
            float hw = Game.ChestW / 2f, hh = Game.ChestH / 2f;
            var ink = ChestInkOf(look);
            var col = ink.WithAlpha(a);
            var hot = ink.Mix(new Rgba(1f, 1f, 1f), 0.6f).WithAlpha(a);
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 3f + (int)look);
            float open = isOpen ? Mathf.Clamp01(openT / 0.25f) : 0f;
            bool spill = isOpen && openT < 2.5f;
            if (!isOpen)  // waiting: it lights the floor round it faintly in its ink, breathing
                GradDisc(c, hw + 70f + 8f * pulse, ink.WithAlpha((0.13f + 0.05f * pulse) * a), ink.WithAlpha(0f), 32);  // (BallChargeLook.cs)
            else if (spill)
                ChestLight(c, hw, hh, ink, openT, a);  // light pours up out of it

            // Body: faint fill and scanlines.
            FillRect(c.X - hw, c.Y - hh, hw * 2f, hh * 2f, PickupSlab.WithAlpha(a));  // the dark slab (the Slate look, PickupSlateLook.cs)
            var fill = ink.WithAlpha(0.09f * a);
            FillRect(c.X - hw, c.Y - hh, hw * 2f, hh * 2f, fill);
            if (!fxReduced)
                for (float y = -hh + 1f; y < hh; y += 3f)
                    FillRect(c.X - hw, c.Y + y, hw * 2f, 1f, ink.WithAlpha(0.06f * a));
            if (look == ChestKind.Buildable)  // blueprint grid
                for (float gx = -hw + 8f; gx < hw; gx += 8f)
                    FillRect(c.X + gx - 0.5f, c.Y - hh, 1f, hh * 2f, ink.WithAlpha(0.22f * a));
            if (spill)  // lit from inside: brightest under the lid
            {
                float glow = ChestLightK(openT);
                GradQuad(new V2(c.X - hw + 3f, c.Y - hh + 2f), new V2(c.X + hw - 3f, c.Y - hh + 2f), new V2(c.X + hw - 3f, c.Y + hh * 0.4f),
                    new V2(c.X - hw + 3f, c.Y + hh * 0.4f), hot.WithAlpha(0.75f * glow * a), ink.WithAlpha(0.05f * glow * a));
            }

            // Outline: Relic has cut corners, the rest a box.
            float ch = look == ChestKind.Relic ? 7f : 0f;
            V2[] o =
            {
                new V2(c.X - hw + ch, c.Y - hh), new V2(c.X + hw - ch, c.Y - hh), new V2(c.X + hw, c.Y - hh + ch), new V2(c.X + hw, c.Y + hh - ch),
                new V2(c.X + hw - ch, c.Y + hh), new V2(c.X - hw + ch, c.Y + hh), new V2(c.X - hw, c.Y + hh - ch), new V2(c.X - hw, c.Y - hh + ch),
            };
            for (int i = 0; i < 8; i++)
                if (ch > 0f || i % 2 == 0)
                    SlateLine(o[i], o[(i + 1) % 8], 1.5f, col);
            if (ch == 0f)
                for (int i = 1; i < 8; i += 2)
                    SlateLine(o[i], o[(i + 1) % 8], 1.5f, col);

            // Lid: the seam, or lifted away as an outline.
            if (isOpen)
            {
                float ly = c.Y - hh - 18f * open, lh = hh * 0.9f;
                var lid = col.WithAlpha(0.7f * a);
                SlateLine(new V2(c.X - hw, ly), new V2(c.X + hw, ly), 1.2f, lid);
                SlateLine(new V2(c.X + hw, ly), new V2(c.X + hw, ly + lh), 1.2f, lid);
                SlateLine(new V2(c.X + hw, ly + lh), new V2(c.X - hw, ly + lh), 1.2f, lid);
                SlateLine(new V2(c.X - hw, ly + lh), new V2(c.X - hw, ly), 1.2f, lid);
            }
            else
                SlateLine(new V2(c.X - hw, c.Y - hh * 0.15f), new V2(c.X + hw, c.Y - hh * 0.15f), 1.5f, col);

            if (!isOpen)
            {
                // The emblem plate on the seam.
                V2 m = c + new V2(0f, 1f);
                FillRect(m.X - 11f, m.Y - 11f, 22f, 22f, PickupSlab.WithAlpha(a));
                SlateLine(m + new V2(-11f, -11f), m + new V2(11f, -11f), 1.2f, col);
                SlateLine(m + new V2(11f, -11f), m + new V2(11f, 11f), 1.2f, col);
                SlateLine(m + new V2(11f, 11f), m + new V2(-11f, 11f), 1.2f, col);
                SlateLine(m + new V2(-11f, 11f), m + new V2(-11f, -11f), 1.2f, col);
                ChestEmblem(look, m, 1.25f, col, hot, a);
            }
        }

        /// How bright an opening chest's light is, openT seconds after it opened: up fast, holding, then fading out by 2.5 s.
        static float ChestLightK(float openT) => Mathf.Clamp01(openT / 0.15f) * (1f - Mathf.Clamp01((openT - 1.6f) / 0.9f));

        /// The light pouring up out of an open chest in its ink: a wide soft fan and a brighter core, both brightest at the chest's
        /// mouth and fading to nothing above, with a few motes drifting up through it.
        void ChestLight(V2 c, float hw, float hh, Rgba ink, float openT, float a)
        {
            float k = ChestLightK(openT) * a;
            if (k <= 0f)
                return;
            var hot = ink.Mix(new Rgba(1f, 1f, 1f), 0.55f);
            float mouth = c.Y - hh + 2f, up = 120f;
            GradQuad(new V2(c.X - hw * 0.9f, mouth), new V2(c.X + hw * 0.9f, mouth), new V2(c.X + hw * 1.5f, mouth - up), new V2(c.X - hw * 1.5f, mouth - up),
                ink.WithAlpha(0.22f * k), ink.WithAlpha(0f));
            GradQuad(new V2(c.X - hw * 0.55f, mouth), new V2(c.X + hw * 0.55f, mouth), new V2(c.X + hw * 0.8f, mouth - up * 0.8f), new V2(c.X - hw * 0.8f, mouth - up * 0.8f),
                hot.WithAlpha(0.30f * k), hot.WithAlpha(0f));
            if (fxReduced)
                return;
            for (int i = 0; i < 6; i++)  // motes
            {
                float f = MathX.Fmod(openT * 0.6f + i * 0.17f, 1f), x = c.X + (PropHash(i * 7 + 3) - 0.5f) * hw * 1.4f * (0.6f + f);
                float y = mouth - up * 0.9f * f;
                FillRect(x - 1f, y - 1f, 2f, 2f, hot.WithAlpha(0.8f * k * Mathf.Sin(f * Mathf.PI)));
            }
        }

        /// Each chest kind's mark, centred on m, scaled by s.
        void ChestEmblem(ChestKind look, V2 m, float s, Rgba col, Rgba hot, float a)
        {
            switch (look)
            {
                case ChestKind.Gold:  // a coin
                    GlowArc(m, 5.5f * s, 1.3f, col, 16);
                    Circle(m, 3.6f * s, col.WithAlpha(0.35f * col.A), 12);
                    GlowLine(m + new V2(0f, -2.6f) * s, m + new V2(0f, 2.6f) * s, 1.3f, hot);
                    break;
                case ChestKind.Vector:  // the vector arrow
                {
                    V2 f = m + new V2(-5f, 5f) * s, b = m + new V2(5f, -5f) * s;
                    GlowLine(f, b, 1.5f, hot);
                    GlowLine(b, b + new V2(-5f, 0f) * s, 1.5f, hot);
                    GlowLine(b, b + new V2(0f, 5f) * s, 1.5f, hot);
                    break;
                }
                case ChestKind.Upgrade:  // two stacked up chevrons
                    for (int k = 0; k < 2; k++)
                    {
                        V2 tip = m + new V2(0f, (-4f + k * 5f) * s);
                        GlowLine(tip + new V2(-5f, 4f) * s, tip, 1.5f, k == 0 ? hot : col);
                        GlowLine(tip, tip + new V2(5f, 4f) * s, 1.5f, k == 0 ? hot : col);
                    }
                    break;
                case ChestKind.Relic:  // a faceted gem
                {
                    V2 tp = m + new V2(0f, -6f) * s, l = m + new V2(-5.5f, -1.5f) * s, r = m + new V2(5.5f, -1.5f) * s, bt = m + new V2(0f, 6.5f) * s;
                    SetColor(col.WithAlpha(0.35f * col.A));
                    Quad(tp, r, bt, l);
                    GlowLine(tp, r, 1.2f, hot); GlowLine(r, bt, 1.2f, hot); GlowLine(bt, l, 1.2f, hot); GlowLine(l, tp, 1.2f, hot);
                    GlowLine(l, r, 0.9f, col);
                    GlowLine(m + new V2(-2f, -1.5f) * s, bt, 0.8f, col);
                    GlowLine(m + new V2(2f, -1.5f) * s, bt, 0.8f, col);
                    break;
                }
                case ChestKind.Piece:  // a T piece: four cells with gaps, as on the pieces
                {
                    float u = 5.4f * s, g = 0.9f * s;
                    var cell = hot.WithAlpha(0.9f * hot.A);
                    int[,] t = { { -1, -1 }, { 0, -1 }, { 1, -1 }, { 0, 0 } };
                    for (int k = 0; k < 4; k++)
                    {
                        float x = m.X + (t[k, 0] - 0.5f) * u + g / 2f, y = m.Y + (t[k, 1] - 0f) * u + g / 2f;
                        FillRect(x, y, u - g, u - g, cell);
                    }
                    break;
                }
                case ChestKind.Gadget:  // a horseshoe magnet
                    DrawMagnetShape(m + new V2(0f, -2f * s), 3.2f * s, -Mathf.PI / 2f, hot.A, false);
                    break;
                case ChestKind.Generic:  // a die showing five: anything can be in it
                {
                    float h = 5.6f * s;
                    SetColor(col.WithAlpha(0.3f * col.A));
                    Quad(m + new V2(-h, -h), m + new V2(h, -h), m + new V2(h, h), m + new V2(-h, h));
                    GlowLine(m + new V2(-h, -h), m + new V2(h, -h), 1.2f, hot); GlowLine(m + new V2(h, -h), m + new V2(h, h), 1.2f, hot);
                    GlowLine(m + new V2(h, h), m + new V2(-h, h), 1.2f, hot); GlowLine(m + new V2(-h, h), m + new V2(-h, -h), 1.2f, hot);
                    float q = 2.9f * s, pip = 1.1f * s;
                    Circle(m, pip, hot, 8);
                    for (int k = 0; k < 4; k++)
                        Circle(m + new V2(k % 2 == 0 ? -q : q, k < 2 ? -q : q), pip, hot, 8);
                    break;
                }
                case ChestKind.Buildable:  // a wrench
                {
                    V2 head = m + new V2(3f, -3f) * s, tail = m + new V2(-5f, 5f) * s;
                    GlowLine(tail, head, 2f, hot);
                    Arc(head, 3.2f * s, 1.6f, hot, 12, -0.4f, 4.4f);
                    Circle(tail, 1.3f * s, hot, 6);
                    break;
                }
            }
        }
    }
}
