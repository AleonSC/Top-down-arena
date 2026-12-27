using UnityEngine;

namespace Arena
{
    /// Sigil of Ruin's look (Core/SigilOfRuin.cs):
    ///   - over a marked enemy (DrawRuinOver): a gold glow that swells with what it has stored, a dim ring with a gold arc draining
    ///     as the time runs out, three runes turning on it, and a gold eye-glyph bobbing over its head; in the last second it
    ///     throbs faster;
    ///   - on the HUD (DrawRuinHud): the stored amount in gold over the glyph;
    ///   - its burst (FxKind.RuinBurst): a white-gold flash, cracks shooting out, a ring racing to the splash's reach and rune
    ///     shards flung off it.
    public partial class ArenaApp
    {
        static readonly Rgba RuinDeep = new Rgba(0.62f, 0.38f, 0.1f), RuinWhite = new Rgba(1f, 0.97f, 0.86f);

        void DrawRuinOver(float t)
        {
            foreach (var e in game.Enemies.Values)
            {
                if (e.RuinT <= 0f)
                    continue;
                V2 c = e.Disp;
                float R = e.Radius + 12f, left = Mathf.Clamp01(e.RuinT / Game.RuinTime);
                float fill = Mathf.Clamp01(e.RuinStored / Mathf.Max(60f, e.MaxHp * 0.5f));
                float beat = e.RuinT < 1f ? 0.5f + 0.5f * Mathf.Sin(t * 22f) : 0.5f + 0.5f * Mathf.Sin(t * 5f);
                float a0 = e.Id * 2.399f + t * 1.1f;
                SoftGlow(c, R * (1.1f + 0.5f * fill), Game.RuinGold.WithAlpha(0.18f + 0.3f * fill + 0.1f * beat));
                Arc(c, R, 1.2f, RuinDeep.WithAlpha(0.55f), 36);
                if (!Ef3D)
                    Arc(c, R, 5f, Game.RuinGold.WithAlpha(0.14f), 36, -MathX.Pi / 2f, MathX.Tau * left);
                IndClock(c, R, 2.2f, Game.RuinGold.WithAlpha(0.9f), left, 36);  // the time left
                for (int k = 0; k < 12; k++)  // tick marks, inward
                {
                    V2 d = V2.FromAngle(MathX.Tau * k / 12f - t * 0.6f);
                    Line(c + d * (R - 4f), c + d * (R - 1f), 1f, Game.RuinGold.WithAlpha(0.45f));
                }
                for (int k = 0; k < 3; k++)
                    DrawRune(c + V2.FromAngle(a0 + MathX.Tau * k / 3f) * (R + 5f), 3.6f, a0 * 2f + k, Game.RuinGold.WithAlpha(0.95f));
                // the eye-glyph over its head
                V2 g = c + new V2(0f, -(R + 16f + 2.5f * Mathf.Sin(t * 3f + e.Id)));
                float s = 7f + 2f * fill + 1.2f * beat;
                SoftGlow(g, s * 1.8f, Game.RuinGold.WithAlpha(0.35f + 0.25f * beat));
                Polygon(g, s, 4, MathX.Pi / 4f, RuinDeep.WithAlpha(0.85f));
                for (int k = 0; k < 4; k++)
                    Line(g + V2.FromAngle(MathX.Tau * k / 4f) * s, g + V2.FromAngle(MathX.Tau * (k + 1) / 4f) * s, 1.6f, Game.RuinGold);
                Circle(g, s * 0.42f, Game.RuinGold.WithAlpha(0.9f), 10);
                Circle(g, s * 0.18f, RuinWhite, 8);
                Line(g + new V2(0f, s), g + new V2(0f, s + 5f), 1.2f, Game.RuinGold.WithAlpha(0.7f));  // a thread down to the ring
            }
        }

        void DrawRuinHud()
        {
            foreach (var e in game.Enemies.Values)
                if (e.RuinT > 0f && e.RuinStored >= 1f)
                    DomainText(ToUi(e.Disp + new V2(0f, -(e.Radius + 12f + 34f))), Mathf.RoundToInt(e.RuinStored).ToString(),
                        12 + Mathf.RoundToInt(5f * Mathf.Clamp01(e.RuinStored / 200f)), Game.RuinGold);
        }

        /// FxKind.RuinBurst: a white-gold flash, cracks shooting out, a ring racing to the splash's reach, rune shards flung off.
        void DrawRuinBurst(Effect fx, float f)
        {
            float k = 1f - (1f - f) * (1f - f) * (1f - f), a = 1f - f, R = Mathf.Lerp(10f, fx.Radius, k);
            SoftGlow(fx.Pos, R * 1.6f, Game.RuinGold.WithAlpha(0.55f * a));
            float flash = 1f - Mathf.Clamp01(f * 3f);
            if (flash > 0f)
                SoftGlow(fx.Pos, R * 0.6f, RuinWhite.WithAlpha(0.9f * flash));
            for (int s = 0; s < 8; s++)  // jagged cracks
            {
                float ang = MathX.Tau * s / 8f + fx.Pos.X * 0.01f;
                V2 d = V2.FromAngle(ang), n = new V2(-d.Y, d.X);
                V2 p0 = fx.Pos + d * 6f, p1 = fx.Pos + d * (R * 0.5f) + n * (s % 2 == 0 ? 5f : -5f), p2 = fx.Pos + d * (R * 0.95f);
                Line(p0, p1, 2.4f * a + 0.4f, Game.RuinGold.WithAlpha(a));
                Line(p1, p2, 1.6f * a + 0.3f, Game.RuinGold.WithAlpha(0.8f * a));
            }
            Arc(fx.Pos, R, 6f * a + 4f, Game.RuinGold.WithAlpha(0.18f * a), 40);
            Arc(fx.Pos, R, 3f * a + 0.6f, RuinWhite.WithAlpha(a), 40);
            for (int s = 0; s < 5; s++)
                DrawRune(fx.Pos + V2.FromAngle(MathX.Tau * s / 5f - f * 2f) * (R * 1.05f), 4f * a + 1f, f * 8f + s, Game.RuinGold.WithAlpha(a));
        }
    }
}
