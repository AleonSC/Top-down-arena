using UnityEngine;

namespace Arena
{
    /// The quiet reactive menu background, Deep Field (everyone's, free). No lines or grids, so behind a run it
    /// never fights the arena floor's grid (FloorGridLook.cs): only soft light, stars and haze in the arena's dark navy and blue.
    /// In the menus it answers the pointer and clicks gently (BackgroundReact.cs); behind a run it only drifts on its own.
    public partial class ArenaApp
    {
        void ArenaBackdrop()
        {
            GradQuad(new V2(0, 0), new V2(W, 0), new V2(W, H), new V2(0, H), new Rgba(0.016f, 0.024f, 0.06f), new Rgba(0.04f, 0.05f, 0.12f));
        }

        /// The pointer and how much to answer it (0 when it isn't over this view, or behind a run).
        float CalmPointer(out V2 p)
        {
            if (ReactPointer(out p))
                return 1f;
            p = new V2(W / 2f, H / 2f);
            return 0f;
        }

        /// How strongly a click ripple reaches `dist` from where it was made: a soft band travelling out, fading as it ages.
        float CalmWave(int i, float age, float dist, float speed, float width)
        {
            float life = 1f - age / BgRippleLife;
            float d = dist - age * speed;
            return Mathf.Exp(-d * d / (2f * width * width)) * life * life * bgRipples[i].Power;
        }

        // --- Deep Field ----------------------------------------------------------------------------------------------------

        /// Three layers of stars drifting slowly sideways. The pointer tilts the view a little (the near stars move the most) and
        /// brightens the stars round it; a click makes the stars it passes flare. Now and then a star falls across the top.
        void BgDeepField(float t)
        {
            ArenaBackdrop();
            float k = CalmPointer(out var p);
            var tilt = (p - new V2(W / 2f, H / 2f)) * (-0.035f * k);
            for (int i = 0; i < 170; i++)
            {
                float depth = 0.25f + 0.75f * Hash(i * 5 + 3);  // 1 is the nearest
                var at = new V2(MathX.Fmod(Hash(i * 5) * (W + 80f) + t * (2f + 9f * depth), W + 80f) - 40f, Hash(i * 5 + 1) * H) + tilt * depth;
                float tw = 0.55f + 0.45f * Mathf.Sin(t * (0.7f + 1.6f * Hash(i * 5 + 2)) + i);
                float near = k * Mathf.Clamp01(1f - (at - p).Length / 160f);
                float flare = 0f;
                for (int r = 0; r < BgRippleSlots; r++)
                    if (ReactRipple(r, t, out var c, out float age))
                        flare += CalmWave(r, age, (at - c).Length, 420f, 50f);
                float a = Mathf.Min(1f, (0.18f + 0.4f * depth) * tw + 0.35f * near + 0.6f * flare);
                float size = 0.6f + 1.2f * depth + 1.2f * flare;
                var col = new Rgba(0.72f, 0.82f, 1f).Mix(Rgba.White, near + flare);
                if (flare > 0.15f || near > 0.3f)
                    SoftGlow(at, 6f + 10f * (flare + near), col.WithAlpha(0.25f * Mathf.Min(1f, flare + near)));
                Circle(at, size, col.WithAlpha(a), 6);
            }
            // A falling star every 11 s, across the upper part of the sky.
            float fs = MathX.Fmod(t, 11f);
            if (fs < 0.9f)
            {
                int n = Mathf.FloorToInt(t / 11f);
                var from = new V2(W * (0.2f + 0.6f * Hash(n * 7 + 1)), H * (0.08f + 0.2f * Hash(n * 7 + 2)));
                var dir = new V2(1f, 0.32f).Normalized() * (Hash(n * 7 + 3) < 0.5f ? 1f : -1f);
                float f = fs / 0.9f, fade = Mathf.Sin(f * MathX.Pi);
                var head = from + dir * (f * 260f);
                for (int s = 0; s < 8; s++)
                    Line(head - dir * (s * 8f), head - dir * (s * 8f + 8f), 1.4f - s * 0.12f, new Rgba(0.8f, 0.9f, 1f, 0.5f * fade * (1f - s / 8f)));
            }
        }
    }
}
