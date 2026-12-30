using UnityEngine;

namespace Arena
{
    /// Excalibur's look (Core/Excalibur.cs). Drawing only, from the replicated ExcT, ExcAge and ExcSwing and FxKind.Excalibur.
    ///   - In the 3D view its moves, water and swords are Views/Models/ExcaliburMoves.cs. Here: the pool of gold light under you, a gold ring draining with
    ///     the time left (flashing near the end) and three diamonds for the swing you're on.
    ///   - Where those moves can't play (effects turned down, no model, the flat view) a plain version: the sword held and swung in front of you, and rings
    ///     and bands on the floor for the flood, the crater and its split, the twelve swords and the lake taking it back.
    public partial class ArenaApp
    {
        static float ExcH(float n) { float x = Mathf.Sin(n * 78.233f + 12.9898f) * 43758.5453f; return x - Mathf.Floor(x); }
        static float ExcEase(float k) { k = Mathf.Clamp01(k); return k * k * (3f - 2f * k); }

        /// The plain version: where the sword points, how long it's seen (shorter when raised) and how bright it flashes.
        static void ExcPose(Player p, out float ang, out float len, out float flash)
        {
            const float deg = MathX.Pi / 180f;
            float t = Game.ExcSwingAge(p), off = -40f, seen = 1f;
            flash = 0f;
            if (p.ExcAge < Game.ExcDraw)  // up out of the lake, then flung round
            {
                float k = Mathf.Clamp01((p.ExcAge - Game.ExcFloodAt + 0.1f) / 0.3f);
                seen = Mathf.Lerp(0.2f, 0.5f, ExcEase(p.ExcAge / Game.ExcGrab)) + 0.5f * ExcEase(k * 3f);
                off = -40f - 360f * ExcEase(k);
            }
            else if (Game.ExcEnding(p))
            {
                float e = Game.ExcEnd - p.ExcT;
                off = -40f + 40f * ExcEase(e / 0.2f) - 360f * ExcEase((e - Game.ExcRingTurn) / (Game.ExcRingStop - Game.ExcRingTurn));
                seen = e > Game.ExcRingTurn - 0.1f && e < Game.ExcRingStop ? 1f : 0.35f;
                flash = e > Game.ExcPlantAt ? 1f - ExcEase((e - Game.ExcPlantAt) / 0.3f) : 0f;
            }
            else if (t >= 0f)
                switch (Game.ExcSwingOf(Game.ExcSwingNo(p)))
                {
                    case 0:
                        off = t < Game.ExcHeaveFrom ? Mathf.Lerp(-40f, 170f, ExcEase(t / 0.2f)) - 70f * ExcEase((t - 0.6f) / 0.1f)
                            : 100f - Game.ExcHeaveArc * Mathf.Clamp01((t - Game.ExcHeaveFrom) / (Game.ExcHeaveTo - Game.ExcHeaveFrom));
                        flash = t < Game.ExcHeaveFrom ? 0f : 1f;
                        break;
                    case 1:
                        off = 20f - 360f * Mathf.Clamp01(t / Game.ExcSpinTo);
                        flash = 1f;
                        break;
                    default:
                        float down = Mathf.Clamp01((t - Game.ExcChopDown) / (Game.ExcChopAt - Game.ExcChopDown));
                        off = 0f;
                        seen = Mathf.Lerp(1f, 0.3f, ExcEase(t / 0.3f)) + 0.7f * down;
                        flash = t < Game.ExcChopAt ? 0f : 1f - Mathf.Clamp01((t - Game.ExcChopAt) / 0.4f);
                        break;
                }
            ang = p.Aim + off * deg;
            len = Game.ExcSwordLen * seen;
        }

        /// The sword from c along ang, len long (hilt at c).
        void DrawExcSword(V2 c, float ang, float len, float glow, float t, float alpha)
        {
            V2.Axes(ang, out V2 X, out V2 Y);
            float sc = len / Game.ExcSwordLen, bw = 7f * Mathf.Max(0.6f, sc), guard = len * 0.13f;
            V2 b0 = c + X * guard, b1 = c + X * (len * 0.88f), tip = c + X * len;
            if (fxOn)
            {
                for (int i = 0; i < 4; i++)
                    GlowDisc(V2.Lerp(b0, tip, 0.15f + i * 0.25f), 30f * sc + 6f, Game.ExcGold, 0.22f * glow * alpha);
                Quad(b0 - Y * (bw * 2.2f), b1 - Y * (bw * 2.2f), b1 + Y * (bw * 2.2f), b0 + Y * (bw * 2.2f), Game.ExcGold.WithAlpha(0.16f * glow * alpha));
            }
            Quad(b0 - Y * bw, b1 - Y * bw, b1 + Y * bw, b0 + Y * bw, Game.ExcHoly.WithAlpha(alpha));  // the blade
            SetColor(Game.ExcHoly.WithAlpha(alpha));
            Tri(b1 - Y * bw, tip, b1 + Y * bw);
            Line(b0 - Y * bw, b1 - Y * bw, 1.6f, Game.ExcGold.WithAlpha(0.95f * alpha));  // the gold edges
            Line(b0 + Y * bw, b1 + Y * bw, 1.6f, Game.ExcGold.WithAlpha(0.95f * alpha));
            Line(b1 - Y * bw, tip, 1.6f, Game.ExcGold.WithAlpha(0.95f * alpha));
            Line(b1 + Y * bw, tip, 1.6f, Game.ExcGold.WithAlpha(0.95f * alpha));
            Line(b0 + X * 6f, b1, 1.8f, Rgba.White.WithAlpha(0.9f * alpha));  // the fuller's light
            float gw = bw * 3.4f;  // the guard, the grip, the pommel, the gem
            Quad(b0 - Y * gw - X * 3f, b0 + Y * gw - X * 3f, b0 + Y * gw + X * 4f, b0 - Y * gw + X * 4f, Game.ExcGold.WithAlpha(alpha));
            Line(c - X * 4f, b0, 5f, new Rgba(0.33f, 0.2f, 0.11f, alpha));
            Circle(c - X * 6f, 4.5f * Mathf.Max(0.7f, sc), Game.ExcGold.WithAlpha(alpha), 10);
            Circle(b0, 3.2f, Game.ExcGem.WithAlpha(alpha), 8);
            if (fxOn && glow > 0.5f)  // a glint running up the blade
            {
                float g = Mathf.Repeat(t * 0.9f, 1f);
                GlowDisc(V2.Lerp(b0, tip, g), 10f, Rgba.White, 0.7f * alpha * Mathf.Sin(g * MathX.Pi));
            }
        }

        /// WorldRenderer.DrawPlayerAuras: the pool of light, the time ring and the pips.
        void DrawExcaliburUnder(Player p, float t)
        {
            if (!Game.ExcOn(p))
                return;
            V2 c = p.Disp;
            float r = p.Def.BodyR;
            if (fxOn)
                GlowDisc(c, 130f, Game.ExcGold, 0.2f * ExcEase((p.ExcAge - Game.ExcGrab) / 0.2f));
            if (!Game.ExcReady(p))
                return;
            float left = p.ExcT - Game.ExcEnd, total = Mathf.Max(0.01f, p.ExcAge + left - Game.ExcDraw);
            Rgba ring = left < 1.5f && Mathf.Sin(t * 30f) > 0f ? Game.ExcHoly : Game.ExcGold;
            IndRing(c, r + 13f, 3f, ring.WithAlpha(0.18f), 2.5f, ring.WithAlpha(0.9f), Mathf.Clamp01(left / total), 40);
            int on = Game.ExcSwingAge(p) >= 0f ? Game.ExcSwingOf(Game.ExcSwingNo(p)) : -1;
            for (int i = 0; i < Game.ExcSwings; i++)
            {
                float a = MathX.Pi / 2f + (i - (Game.ExcSwings - 1) * 0.5f) * 0.24f;  // a short row under you
                V2 at = c + V2.FromAngle(a) * (r + 22f);
                bool lit = i <= on, last = i == Game.ExcSwings - 1;
                float s = (lit ? 3.4f : 2.4f) * (last ? 1.3f : 1f);
                Quad(at + new V2(0f, -s), at + new V2(s, 0f), at + new V2(0f, s), at + new V2(-s, 0f),
                    (lit ? (last ? Game.ExcHoly : Game.ExcGold) : Game.ExcGold.Mix(new Rgba(0f, 0f, 0f), 0.55f)).WithAlpha(lit ? 1f : 0.6f));
            }
        }

        /// WorldRenderer, after the player's body: the sword in its hands.
        void DrawExcaliburOver(Player p, float t)
        {
            if (!Game.ExcOn(p) || LaunchHides(p))
                return;
            if (ExkOn(p))
            {
                DrawExkHeld(p);  // (Views/Models/ExcaliburMoves.cs)
                return;
            }
            if (Game.ExcEnding(p) && Game.ExcEnd - p.ExcT >= Game.ExcLetGo)
                return;  // (the lake has it)
            ExcPose(p, out float ang, out float len, out float flash);
            V2 hilt = p.Disp + V2.FromAngle(ang) * (p.Def.BodyR - 4f);
            if (AbThing("Excalibur"))  // (the 3D view: its model, Views/Models/AbilityRelics.cs)
            {
                PvFloor();
                AbExcalibur(p, hilt, ang, len, flash);
                PvReliefWeapon(p);
            }
            else
                DrawExcSword(hilt, ang, len, 0.75f + 0.25f * Mathf.Sin(t * 9f) + flash * 0.5f, t, 1f);
        }

        /// FxKind.Excalibur (WorldEffects.cs): in the 3D view the swords nobody holds, else its plain marks.
        void DrawExcalibur(Effect fx)
        {
            if (fxOn && In3D)
            {
                ExkThings(fx);
                return;
            }
            int code = ExkCode(fx);
            float q = Mathf.Clamp01(fx.T / Mathf.Max(0.05f, fx.Dur)), fade = 1f - q;
            Rgba water = Game.ExcGem;
            if (code == Game.ExcFxDraw)
            {
                V2 c = fx.Pos + (fx.Pos2 - fx.Pos).Normalized() * 24f;
                float r = 54f * ExcEase(q * 4f) * (1f - ExcEase((q - 0.8f) / 0.2f));
                if (r < 2f)
                    return;
                Circle(c, r, water.WithAlpha(0.25f), 32);
                Arc(c, r, 3f, water.WithAlpha(0.8f), 32);
            }
            else if (code == Game.ExcFxFlood)
            {
                float r = Mathf.Min(Game.ExcFloodR, Game.ExcFloodFrom + Game.ExcFloodSpeed * fx.T);
                Arc(fx.Pos, r - 7f, 14f, water.WithAlpha(0.35f * fade), 48);
                Arc(fx.Pos, r, 4f, Rgba.White.WithAlpha(0.9f * fade), 48);
            }
            else if (code == Game.ExcFxHit)
            {
                V2 d = (fx.Pos2 - fx.Pos).Normalized();
                Line(fx.Pos - d * 14f, fx.Pos + d * (26f * q + 14f), 4f * fade, Game.ExcHoly.WithAlpha(fade));
            }
            else if (ExkChop(code))
            {
                V2 d = (fx.Pos2 - fx.Pos).Normalized();
                float r = ExkCraterOf(fx), grow = Mathf.Clamp01(fx.T / 0.2f);
                Circle(fx.Pos2, r, Game.ExcGold.WithAlpha(0.18f * fade), 40);
                Arc(fx.Pos2, r * grow, 4f, Game.ExcGold.WithAlpha(0.9f * fade), 40);
                Line(fx.Pos2, fx.Pos2 + d * (r * (1f + Game.ExcSplit / Game.ExcCraterR) * grow), 9f * fade, Game.ExcHoly.WithAlpha(fade));
            }
            else if (code == Game.ExcFxRing)
                for (int i = 0; i < Game.ExcRingN; i++)
                {
                    float out_ = Game.ExcRingOut(fx.T), a = 1f - Mathf.Clamp01((out_ - Game.ExcRingR - Game.ExcRingFar + 150f) / 150f);
                    if (fx.T < Game.ExcRingAt + Game.ExcRingEvery * i || a <= 0f)
                        continue;
                    V2 d = V2.FromAngle((fx.Pos2 - fx.Pos).Angle + Game.ExcRingAngle(i) + Game.ExcRingTurned(fx.T)), at = fx.Pos + d * out_;
                    Line(at - d * 26f, at + d * 26f, 6f, Game.ExcHoly.WithAlpha(a));
                    Circle(at - d * 20f, 6f, Game.ExcGold.WithAlpha(a), 8);
                }
            else if (code == Game.ExcFxTake)
            {
                V2 c = ExkPlanted(fx);
                float r = 50f * ExcEase((fx.T - ExkOpens) / 0.3f) * (1f - ExcEase((fx.T - ExkGone) / 0.4f));
                Arc(c, 92f, 3f, Game.ExcGold.WithAlpha(0.7f * fade), 40);
                if (r < 2f)
                    return;
                Circle(c, r, water.WithAlpha(0.25f), 32);
                Arc(c, r, 3f, water.WithAlpha(0.8f), 32);
            }
        }
    }
}
