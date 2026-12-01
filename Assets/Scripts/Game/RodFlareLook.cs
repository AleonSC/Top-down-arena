using UnityEngine;

namespace Arena
{
    /// The Elementalist Healer's late Alts (Core/SoldierElementAlts.cs), in Chain Light's and the Radiant Orb's warm light. Drawing only.
    ///   - FxKind.RadiantFlare: the orb bursting: a white flash, a shock ring rolling out to the Flare's reach, a second thin ring,
    ///     twelve rays and motes flung out, the reach's disc lit faintly as it fades;
    ///   - FxKind.ChainRod (Chain Light's Lightning Rod), for its whole life: struck in by a bolt from the sky (white flash, a ring
    ///     on the floor), then an iron rod with gold bands and a glowing crystal on top, small arcs crackling off the crystal, its
    ///     reach marked by a dashed ring that breathes; it flickers over its last second and sinks away. Its arcs to enemies
    ///     are Chain Light's own beams (FxKind.Bolt in the light's colour: ChainLightLooks.cs).
    /// With Visual effects off: plain rings and a plain rod.
    public partial class ArenaApp
    {
        static readonly Rgba RodIron = new Rgba(0.2f, 0.19f, 0.22f), RodIronHi = new Rgba(0.45f, 0.42f, 0.46f), RodGold = new Rgba(0.95f, 0.76f, 0.3f);
        const float ChainRodStrike = 0.3f;  // the bolt that plants it

        /// WorldEffects.cs: FxKind.RadiantFlare.
        void DrawRadiantFlareFx(Effect fx, float t)
        {
            V2 c = fx.Pos;
            float R = fx.Radius, T = fx.T, f = Mathf.Clamp01(T / fx.Dur), fade = 1f - f;
            var col = fx.Color;
            float roll = EaseOut3(Mathf.Clamp01(T / 0.28f));
            if (!fxOn)
            {
                Arc(c, R * roll, 3f, col.WithAlpha(fade), 36);
                Circle(c, R * 0.4f * fade, col.WithAlpha(0.4f * fade), 18);
                return;
            }
            GlowDisc(c, R * (0.6f + 0.5f * roll), col, 0.35f * fade);  // the reach lit
            GlowDisc(c, R * 0.55f * (1f - 0.5f * f), Rgba.White, 0.9f * fade * fade);  // the flash
            Arc(c, R * roll, 1.5f + 4f * fade, col.WithAlpha(0.85f * fade), 40);  // the shock ring
            Arc(c, R * roll * 0.82f, 1.4f, Rgba.White.WithAlpha(0.8f * fade), 40);
            Arc(c, R + 4f, 1.2f, col.WithAlpha(0.35f * fade), 40);  // the reach's edge
            uint s = (uint)(c.X * 7f + c.Y * 13f);
            for (int i = 0; i < 12; i++)  // rays
            {
                float a = i * MathX.Tau / 12f + 0.13f * Rand01(ref s), len = R * (0.75f + 0.45f * Rand01(ref s)) * roll;
                SoftLineFade(c + V2.FromAngle(a) * (R * 0.12f), c + V2.FromAngle(a) * len, 3.5f, Rgba.White.WithAlpha(0.7f * fade), col.WithAlpha(0f));
            }
            for (int i = 0; i < 22; i++)  // motes flung out
            {
                float a = Rand01(ref s) * MathX.Tau, d = R * (0.2f + 0.95f * Rand01(ref s)) * (0.4f + 0.6f * roll) + T * 40f;
                Square(c + V2.FromAngle(a) * d, 2.2f, (i % 3 == 0 ? Rgba.White : col).WithAlpha(0.9f * fade));
            }
        }

        /// WorldEffects.cs: FxKind.ChainRod, for the rod's whole life.
        void DrawChainRodFx(Effect fx, float t)
        {
            V2 b = fx.Pos, tip = Game.ChainRodTipOf(b);
            float T = fx.T, left = fx.Dur - T, reach = fx.Radius;
            if (left <= 0f)
                return;
            var col = fx.Color;
            float k = Mathf.Clamp01(left / 0.35f);                 // sinks away at the end
            if (left < 1f && Mathf.Sin(t * 40f) > 0.4f)
                k *= 0.5f;                                       // flickers over its last second
            float rise = Mathf.Clamp01(T / 0.12f), h = Game.ChainRodTip * rise * (0.4f + 0.6f * Mathf.Clamp01(left / 0.35f));
            tip = b + new V2(0f, -h);
            if (!fxOn)
            {
                Arc(b, reach, 1.5f, col.WithAlpha(0.45f * k), 40);
                Line(b, tip, 3f, RodIronHi.WithAlpha(k));
                Circle(tip, 4f, col.WithAlpha(k), 10);
                return;
            }
            // The reach: a dashed ring breathing, a soft pool of light at the foot.
            float breath = 0.5f + 0.5f * Mathf.Sin(t * 3.2f);
            const int dashes = 36;
            for (int i = 0; i < dashes; i++)
                Arc(b, reach, 1.6f, col.WithAlpha((0.28f + 0.17f * breath) * k), 3, i * MathX.Tau / dashes + t * 0.15f, MathX.Tau / dashes * 0.5f);
            Arc(b, reach - 5f, 5f, col.WithAlpha(0.06f * k), 40);
            GlowDisc(b, 46f, col, 0.22f * k);
            // The foot: a shadow and scorch marks.
            Circle(b + new V2(2f, 2f), 7f, new Rgba(0f, 0f, 0f).WithAlpha(0.35f * k), 12);
            Arc(b, 9f, 2f, RodIron.WithAlpha(0.6f * k), 14);
            // The rod: an iron shaft with a lit edge and two gold bands.
            Line(b, tip, 9f, col.WithAlpha(0.35f * k));  // a rim of light so it reads on the dark floor
            Line(b, tip, 6.5f, RodIron.WithAlpha(k));
            Line(b + new V2(-1.6f, 0f), tip + new V2(-1.6f, 0f), 1.6f, RodIronHi.WithAlpha(k));
            for (int i = 1; i <= 2; i++)
            {
                V2 band = V2.Lerp(b, tip, 0.3f * i);
                Line(band + new V2(-4.5f, 0f), band + new V2(4.5f, 0f), 2.6f, RodGold.WithAlpha(k));
            }
            // The crystal on top: a diamond with a white heart, glowing.
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 9f);
            GlowDisc(tip, 22f + 5f * pulse, col, 0.65f * k);
            V2 up = tip + new V2(0f, -13f), dn = tip + new V2(0f, 4f), l = tip + new V2(-6.5f, -4f), r = tip + new V2(6.5f, -4f);
            Rgba cc = RodGold.WithAlpha(k), cw = Rgba.White.WithAlpha(k);
            VTri(up, cw, l, cc, dn, cc);
            VTri(up, cw, dn, cc, r, cc);
            // Small arcs crackling off the crystal, re-struck 15 times a second.
            int strike = Mathf.FloorToInt(t * 15f);
            for (int j = 0; j < 3; j++)
            {
                int seed = strike * 5 + j * 17 + Mathf.RoundToInt(b.X);
                V2 to = tip + V2.FromAngle(RodHash(seed) * MathX.Tau) * (12f + 10f * RodHash(seed + 1));
                Jag(tip, to, 1.3f, Rgba.White.WithAlpha(0.8f * k), seed, 3, 4f, true);
            }
            // The strike that plants it: a bolt from the sky, a flash and a ring on the floor.
            if (T < ChainRodStrike)
            {
                float s = T / ChainRodStrike, fade = 1f - s;
                int seed = Mathf.RoundToInt(b.X * 7f + b.Y * 13f) + Mathf.FloorToInt(T * 30f);
                V2 sky = tip + new V2(10f + (RodHash(seed) - 0.5f) * 40f, -520f);
                Jag(sky, tip, 7f, col.WithAlpha(0.3f * fade), seed, 9, 20f, false);
                Jag(sky, tip, 2.6f, Rgba.White.WithAlpha(fade), seed, 9, 20f, false);
                GlowDisc(tip, 60f, Rgba.White, 0.8f * fade);
                Arc(b, 12f + 60f * EaseOut3(s), 3f * fade + 0.5f, col.WithAlpha(0.8f * fade), 28);
            }
        }
    }
}
