using UnityEngine;

namespace Arena
{
    /// What the Blood Blast leaves on its enemies, and what comes back (Docs/BloodBlast.md; its moves: BloodBlastFxLook.cs):
    ///   - FxKind.BlastReturn (a stacked enemy died; Pos = where, Pos2 = (the owner's id, its stacks), Radius = its size, Dur =
    ///     Game.BlastReturnFx): the Blood Vortex: drops spin up out of the body into an orb, the orb flies to its owner trailing a helix
    ///     of drops, and the owner flashes with an absorb ring as it lands (the heal lands then: Game.BlastReturnTime).
    ///   - Enemy.BlastStacks: crimson drops circling the enemy, one a stack (up to ten), swelling a little as they build.
    public partial class ArenaApp
    {
        static readonly Rgba BlbDark = new Rgba(0.33f, 0f, 0.055f), BlbCore = new Rgba(0.78f, 0.055f, 0.16f), BlbEdge = new Rgba(1f, 0.5f, 0.55f);
        static readonly Rgba BlbHi = new Rgba(1f, 0.78f, 0.8f);

        static float BlbEaseOut(float p) { p = Mathf.Clamp01(p); return 1f - (1f - p) * (1f - p) * (1f - p); }
        static float BlbEaseIn(float p) { p = Mathf.Clamp01(p); return p * p * p; }

        Player BlbOwner(int id)
        {
            Player p;
            return game.Players.TryGetValue(id, out p) ? p : null;
        }

        /// FxKind.BlastReturn: the Blood Vortex.
        void DrawBlastReturn(Effect fx)
        {
            var owner = BlbOwner((int)fx.Pos2.X);
            int n = Mathf.Clamp((int)fx.Pos2.Y, 1, 20) + 4;
            float q = Mathf.Clamp01(fx.T / Mathf.Max(0.05f, fx.Dur)), seed = fx.Pos.X * 0.29f + fx.Pos.Y * 0.61f;
            V2 to = owner != null ? owner.Disp : fx.Pos, from = fx.Pos;
            float orbR = 4f + (n - 4) * 0.8f;
            if (q < 0.25f)
                Circle(from, (fx.Radius + 4f) * (1f - q * 3f), BlbDark.WithAlpha(0.6f * (1f - q * 4f)), 18);  // the body's blood pooling up
            V2 orb;
            if (q < 0.38f)
            {
                float g = q / 0.38f;
                orb = from;
                orbR *= BlbEaseOut(g);
                for (int i = 0; i < n; i++)
                {
                    float a = seed + i * MathX.Tau / n + g * 9f, rr = 42f * (1f - BlbEaseIn(g)) + 5f;
                    V2 at = from + new V2(Mathf.Cos(a) * rr, Mathf.Sin(a) * rr * 0.8f);
                    DrawDrop(at, 3.2f, new V2(-Mathf.Sin(a), Mathf.Cos(a)), BlbDark);
                    DrawDrop(at, 2.4f, new V2(-Mathf.Sin(a), Mathf.Cos(a)), BlbCore);
                }
            }
            else if (q < 0.84f)
            {
                float g = BlbEaseIn((q - 0.38f) / 0.46f);
                orb = from + (to - from) * g;
                orbR *= 1f - g * 0.4f;
                V2 d = to - from, nrm = d.IsZero ? new V2(0f, 1f) : d.Normalized().Orthogonal();
                for (int i = 0; i < n; i++)  // the helix trailing it
                {
                    float gg = Mathf.Max(0f, g - i * 0.035f), w = Mathf.Sin(Time.unscaledTime * 16f + i * 1.3f) * 9f;
                    V2 at = from + d * gg + nrm * w;
                    DrawDrop(at, 2.6f, d.IsZero ? new V2(1f, 0f) : d.Normalized(), BlbCore.WithAlpha(1f - (float)i / n * 0.6f));
                }
            }
            else
            {
                orb = to;
                orbR = 0f;
                float a = 1f - (q - 0.84f) / 0.16f;
                float br = (owner != null ? owner.Def.BodyR : 14f) + 26f * (1f - a);
                Arc(to, br, 3f * a, BlbEdge.WithAlpha(a), 28);  // the absorb ring
                Circle(to, br * 0.8f, BlbCore.WithAlpha(0.3f * a), 20);
            }
            if (orbR > 0.5f)
            {
                Circle(orb, orbR * 2.6f, BlbCore.WithAlpha(0.18f), 16);
                Circle(orb, orbR, BlbDark, 14);
                Circle(orb, orbR * 0.7f, BlbCore, 12);
                Circle(orb + new V2(-orbR * 0.25f, -orbR * 0.3f), orbR * 0.25f, BlbHi.WithAlpha(0.9f), 8);
            }
        }

        /// An enemy's Blood Blast stacks: a drop each, circling it; they swell a little as they build.
        void DrawBlastStacks(Enemy e, V2 pos, float r, float t)
        {
            var owner = BlbOwner(e.BlastOwner);
            int cap = owner != null ? Game.BlastStackCap(owner) : Game.BlastStackMax, n = Mathf.Min(e.BlastStacks, cap);
            float f = n / (float)cap, ring = r + 9f + (cap > Game.BlastStackMax ? 4f : 0f), sz = 2.6f + 1.2f * f;
            for (int i = 0; i < n; i++)
            {
                V2 d = V2.FromAngle(-t * 1.8f + MathX.Tau * i / cap + e.Id * 0.7f);
                V2 at = pos + new V2(d.X * ring, d.Y * ring * 0.9f);
                DrawDrop(at, sz + 1.1f, d.Orthogonal(), BlbDark);
                DrawDrop(at, sz, d.Orthogonal(), BlbCore);
            }
            if (n >= cap)
                Arc(pos, ring, 1.5f, BlbEdge.WithAlpha(0.35f + 0.2f * Mathf.Sin(t * 6f)), 24);  // full
        }

        /// The glow pass: a soft light on the returning orb.
        void DrawBloodBlastGlow()
        {
            foreach (var fx in game.Effects)
            {
                if (fx.Kind == FxKind.BlastReturn)
                {
                    float q = fx.T / Mathf.Max(0.05f, fx.Dur);
                    var owner = BlbOwner((int)fx.Pos2.X);
                    if (q > 0.38f && q < 0.84f && owner != null)
                        GlowDisc(fx.Pos + (owner.Disp - fx.Pos) * BlbEaseIn((q - 0.38f) / 0.46f), 26f, BlbCore, 0.4f);
                    else if (q <= 0.38f)
                        GlowDisc(fx.Pos, 30f * q / 0.38f, BlbCore, 0.35f);
                    else if (q >= 0.84f && owner != null)
                        GlowDisc(owner.Disp, 34f, BlbCore, 0.35f * (1f - (q - 0.84f) / 0.16f));
                }
            }
        }
    }
}
