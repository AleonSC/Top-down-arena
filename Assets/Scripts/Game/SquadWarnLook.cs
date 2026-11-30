using UnityEngine;

namespace Arena
{
    /// A squad's warning (FxKind.SquadWarn, Core/SpawnRules.cs): over where it forms up, for its spawn-in.
    ///   brackets  four corner brackets round the squad close in as the spawn-in runs out
    ///   ring      a dashed ring fills like a progress bar (the same "loading" language as the spawn portals)
    ///   chevrons  three chevrons out in front chase the way the squad will come
    /// Then a quick flash as the members step in.
    public partial class ArenaApp
    {
        void DrawSquadWarn(Effect fx, float f, float t)
        {
            V2 pos = fx.Pos, fwd = fx.Pos2 - fx.Pos;
            fwd = fwd.Length > 1f ? fwd.Normalized() : new V2(0f, -1f);
            V2 across = fwd.Orthogonal();
            var col = fx.Color;
            var hot = col.Mix(Rgba.White, 0.5f);
            float R = fx.Radius, fade = f > 0.85f ? (1f - f) / 0.15f : 1f, blink = 0.6f + 0.4f * Mathf.Sin(t * 14f);

            GlowDisc(pos, R * 1.1f, col, (0.05f + 0.05f * blink) * fade);

            // Corner brackets: from 1.3x the ring in to it.
            float B = R * (1.3f - 0.3f * Mathf.Clamp01(f / 0.85f)), arm = Mathf.Min(34f, R * 0.3f);
            for (int k = 0; k < 4; k++)
            {
                V2 dx = (k & 1) == 0 ? fwd : -fwd, dy = (k & 2) == 0 ? across : -across;
                V2 c = pos + (dx + dy) * (B * 0.7071f);
                Line(c, c - dx * arm, 3f, col.WithAlpha(0.9f * fade));
                Line(c, c - dy * arm, 3f, col.WithAlpha(0.9f * fade));
            }

            // The dashed ring fills (the spawn-in's progress).
            const int S = 32;
            float fill = Mathf.Clamp01(f / 0.85f);
            for (int i = 0; i < S; i++)
            {
                float a0 = -MathX.Tau / 4f + MathX.Tau * i / S;
                bool lit = i < fill * S;
                Arc(pos, R, lit ? 4f : 1.5f, (lit ? hot : col).WithAlpha((lit ? 1f : 0.25f) * fade), 3, a0 + 0.02f, MathX.Tau / S - 0.06f);
            }

            // Chevrons out in front, chasing the way it will come.
            float h = Mathf.Clamp(R * 0.14f, 10f, 16f);
            for (int k = 0; k < 3; k++)
            {
                float u = Mathf.Repeat(t * 1.6f - k / 3f, 1f);
                V2 tip = pos + fwd * (R + h * 1.5f + u * h * 3f);
                float a = Mathf.Sin(u * Mathf.PI) * fade;
                Line(tip, tip - fwd * h + across * h, 4f, col.WithAlpha(a));
                Line(tip, tip - fwd * h - across * h, 4f, col.WithAlpha(a));
            }

            // The step-in flash.
            if (f > 0.85f)
            {
                float g = (f - 0.85f) / 0.15f;
                Arc(pos, R * (1f + 0.4f * g), 3f * (1f - g) + 0.5f, Rgba.White.WithAlpha(0.8f * (1f - g)), 48);
            }
        }
    }
}
