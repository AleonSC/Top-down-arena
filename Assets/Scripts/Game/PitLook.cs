using UnityEngine;

namespace Arena
{
    /// Pits (Core/Pits.cs) on the floor, part of the Pressure grid (owner's pick, Dec 2026, "grid-native"): a glowing gold lip and a
    /// faint gold haze round it that bend with the floor (`FloorWarp`), a black void, and a gold grid falling away inside it
    /// (outlines shrinking to the middle; the floor's 50 px lines carry on down the shaft). Drawn over the floor and under the fog veil and the walls; a pit in a room you haven't
    /// seen stays hidden. FxKind.PitFall: the body falling (shrinking and turning into the dark); a player then rises on the rim.
    public partial class ArenaApp
    {
        static readonly Rgba PitGold = Rgba.Gold, PitVoid = new Rgba(0.005f, 0.005f, 0.012f);

        void DrawPits(float t)
        {
            var pits = game.ActivePits;
            foreach (var s in pits)
            {
                if (game.FogHidesStill(s.Pos))
                    continue;
                if (s.Round) DrawRoundPit(s.Pos, s.R, t);
                else DrawBoxPit(s.Pos, s.HW, s.HH, t);
            }
        }

        void DrawRoundPit(V2 c, float r, float t)
        {
            const int segs = 48;
            for (int k = 3; k >= 1; k--)  // a gold haze on the floor round the lip
                WRing(c, r + 3f * k, 2f, PitGold.WithAlpha(0.06f * (4 - k)), false);
            V2 cw = TW(c), prev = TW(c + new V2(r, 0f));
            for (int i = 1; i <= segs; i++)  // the void, bent with the floor
            {
                V2 q = TW(c + V2.FromAngle(MathX.Tau * i / segs) * r);
                Tri3(cw, prev, q, PitVoid);
                prev = q;
            }
            for (int k = 0; k < 5; k++)
            {
                float f = (k + (t * 0.6f) % 1f) / 5f, rr = r * (1f - Mathf.Pow(f, 0.7f));
                if (rr > 1.5f)
                    Arc(cw, rr, 1.4f, PitGold.WithAlpha(0.2f * (1f - f)), 32);
            }
            for (int a = 0; a < 12; a++)
                PitShaftLine(c, c + V2.FromAngle(MathX.Tau * a / 12f) * r * 0.97f, 0.16f);
            Circle(cw, r * 0.55f, PitVoid.WithAlpha(0.6f), 28);
            WRing(c, r - 0.8f, 1.8f, PitGold.WithAlpha(0.8f), true);
        }

        void DrawBoxPit(V2 c, float hw, float hh, float t)
        {
            float x0 = c.X - hw, y0 = c.Y - hh, x1 = c.X + hw, y1 = c.Y + hh;
            for (int k = 3; k >= 1; k--)  // a gold haze on the floor round the lip
                WRect(x0 - 3f * k, y0 - 3f * k, x1 + 3f * k, y1 + 3f * k, 2f, PitGold.WithAlpha(0.06f * (4 - k)), false);
            WFill(x0, y0, x1, y1, PitVoid);
            for (int k = 0; k < 5; k++)  // the grid falling away
            {
                float f = (k + (t * 0.6f) % 1f) / 5f, g = 1f - Mathf.Pow(f, 0.7f);
                float ix = hw * g, iy = hh * g;
                if (ix > 1.5f && iy > 1.5f)
                    WRect(c.X - ix, c.Y - iy, c.X + ix, c.Y + iy, 1.4f, PitGold.WithAlpha(0.2f * (1f - f)), false);
            }
            const float deep = 0.18f;
            // the floor's lines carry on down the shaft
            {
                float sq = game.FloorGridAt(c, out V2 go);  // (a grid piece's cell has its own grid: Game.FloorGridAt)
                for (float x = go.X + Mathf.Ceil((x0 - go.X) / sq - 0.001f) * sq; x <= x1 + 0.5f; x += sq)
                {
                    PitShaftLine(c, new V2(x, y0), deep);
                    PitShaftLine(c, new V2(x, y1), deep);
                }
                for (float y = go.Y + Mathf.Ceil((y0 - go.Y) / sq - 0.001f) * sq; y <= y1 + 0.5f; y += sq)
                {
                    PitShaftLine(c, new V2(x0, y), deep);
                    PitShaftLine(c, new V2(x1, y), deep);
                }
            }
            WFill(c.X - hw * 0.5f, c.Y - hh * 0.5f, c.X + hw * 0.5f, c.Y + hh * 0.5f, PitVoid.WithAlpha(0.55f));
            WRect(x0, y0, x1, y1, 1.8f, PitGold.WithAlpha(0.8f), true);  // the lip
        }

        void PitShaftLine(V2 c, V2 lip, float deep)
        {
            V2 a = TW(lip), b = TW(c) + (lip - c) * deep;
            Line(a, b, 1.1f, PitGold.WithAlpha(0.13f));
        }

        /// A player down in a pit isn't drawn (the fall's look stands in): your own while `PitFallT` runs; a teammate while a player's
        /// fall (Color.A 1) at their spot is still falling.
        bool PitHides(Player p)
        {
            if (!ReferenceEquals(game, session.Game))
                return false;
            if (p.Id == game.MyId)
                return game.PitFallT > 0f || game.TrapdoorFallT > 0f;  // (or dropping through a trapdoor: TrapdoorLook.cs)
            foreach (var fx in FxOf(FxKind.PitFall))
                if (fx.Kind == FxKind.PitFall && fx.Color.A > 0.75f && fx.T < Game.PitDrop && p.Disp.CloserThan(fx.Pos, 30f))
                    return true;
            return false;
        }

        /// FxKind.PitFall: the body shrinks and turns into the dark where it fell; a player (Color.A 1) then rises on the rim in a
        /// gold ring with chevrons; an enemy (0.5) leaves a red puff over the void.
        void DrawPitFall(Effect fx, float f)
        {
            bool player = fx.Color.A > 0.75f;
            var col = new Rgba(fx.Color.R, fx.Color.G, fx.Color.B, 1f);
            float r = Mathf.Max(8f, fx.Radius);
            float fall = Mathf.Clamp01(f / 0.55f);
            if (fall < 1f)  // falling: shrinking, turning, fading to black
            {
                float k = 1f - fall * fall, spin = fall * 4f;
                Circle(fx.Pos, r * k, col.Mix(PitVoid, fall).WithAlpha(0.85f), 20);
                for (int i = 0; i < 3; i++)
                {
                    float a = spin + MathX.Tau * i / 3f;
                    Arc(fx.Pos, r * k * 1.15f, 2f, col.WithAlpha(0.9f * (1f - fall)), 6, a, 1.3f);
                }
                if (f < 0.25f)
                    Arc(fx.Pos, r * (1.2f + f * 3f), 2f, PitGold.WithAlpha(0.8f * (1f - f / 0.25f)), 28);  // dust off the lip
            }
            if (!player)
            {
                if (f > 0.45f)  // the kill: a red puff and sparks up out of the dark
                {
                    float g = (f - 0.45f) / 0.55f;
                    for (int i = 0; i < 8; i++)
                    {
                        V2 d = V2.FromAngle(MathX.Tau * i / 8f + 0.3f);
                        V2 p = fx.Pos + d * (r * 0.4f + g * r * 1.6f);
                        Circle(p, 2.5f * (1f - g) + 0.5f, new Rgba(1f, 0.3f, 0.34f, 1f - g), 6);
                    }
                }
                return;
            }
            if (f > 0.35f)  // climbing out on the rim
            {
                float g = (f - 0.35f) / 0.65f;
                Arc(fx.Pos2, r + 4f + g * 26f, 2.5f * (1f - g) + 0.5f, PitGold.WithAlpha(0.9f * (1f - g)), 32);
                for (int i = 0; i < 3; i++)
                {
                    float y = fx.Pos2.Y - r - 6f - i * 8f - g * 16f;
                    var cc = PitGold.WithAlpha((1f - g) * (1f - i * 0.25f));
                    Line(new V2(fx.Pos2.X - 7f, y + 5f), new V2(fx.Pos2.X, y), 2f, cc);
                    Line(new V2(fx.Pos2.X, y), new V2(fx.Pos2.X + 7f, y + 5f), 2f, cc);
                }
            }
        }
    }
}
