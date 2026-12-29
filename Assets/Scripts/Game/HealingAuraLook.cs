using UnityEngine;

namespace Arena
{
    /// The healing aura: round every player a healing circle is healing (Game.CircleHealing, Core/HealingCircles.cs), so you can see who is
    /// getting health and who only stands there. Green light at their feet, two ribbons of it winding up round the body, a ring
    /// rising through them and crosses drifting off the top; stronger the more they are healed. It eases in and out (Player.HealShow).
    /// With Visual effects off: the light, a ring and the crosses. Preview HEALAURA=1|2 HEALHURT=1.
    public partial class ArenaApp
    {
        const float HaTall = 52f;  // px: how high the ribbons and the ring climb in the 3D view
        static readonly Rgba HaPale = new Rgba(0.78f, 1f, 0.82f);

        void DrawHealingAura(Player p, float t)
        {
            float rate = game.CircleHealing(p);
            float goal = rate <= 0f ? 0f : 0.6f + 0.4f * Mathf.Clamp01(rate / 20f);
            p.HealShow += (goal - p.HealShow) * (1f - Mathf.Exp(-Time.deltaTime * (goal > p.HealShow ? 7f : 3.5f)));
            if (p.HealShow < 0.02f)
                return;
            float k = p.HealShow, r = p.Def.BodyR + 7f, beat = 0.5f + 0.5f * Mathf.Sin(t * 4f + p.Id);
            V2 c = p.Disp;
            EfZone(c);
            EfDown();
            for (int i = 0; i < 4; i++)  // light on the floor, brightest under them
                Circle(c, (r + 9f) * (1f - i * 0.2f), AuraGreen.WithAlpha((0.07f + 0.03f * beat) * k), 32);
            if (!Ef3D || !fxOn)
                Arc(c, r + 2f, 1.3f, AuraGreen.WithAlpha((0.4f + 0.2f * beat) * k), 32);
            EfUp();
            if (fxOn)
            {
                if (Ef3D)
                {
                    EfWave(c, r, 14f + 4f * beat, AuraGreen.WithAlpha(0.5f * k), 32, 0f, MathX.Tau, 0.12f);  // a glow standing round their feet
                    EfWave(c, r, HaTall + 8f, AuraGreen.WithAlpha((0.16f + 0.05f * beat) * k), 32, 0f, MathX.Tau, -0.06f);  // and a soft column of it round the body
                }
                HaRibbons(p, c, r, t, k);
                float f = MathX.Fmod(t * 0.8f + p.Id * 0.37f, 1f);  // a ring rising through them, closing in as it goes
                float ra = Mathf.Sin(f * Mathf.PI) * k;
                if (Ef3D)
                    EfWave(c, r + 1f - 5f * f, 7f, HaPale.WithAlpha(0.5f * ra), 32, 0f, MathX.Tau, 0f, 2f + f * HaTall);
                else
                    Arc(c, r + 2f + 9f * f, 1.4f, HaPale.WithAlpha(0.45f * ra), 32);
            }
            HaCrosses(p, c, r, t, k);
            EfEnd();
        }

        /// Two ribbons of light winding round the body: bands up it in the 3D view, lines turning round it on the floor in Top-down.
        void HaRibbons(Player p, V2 c, float r, float t, float k)
        {
            const int n = 22;
            const float turn = 4f;  // radians a ribbon winds from its tail to its head
            for (int s = 0; s < 2; s++)
            {
                float run = MathX.Fmod(t * 0.55f + s * 0.5f + p.Id * 0.21f, 1f);  // its head's way up, its tail following
                V2 was = V2.Zero;
                float wasZ = 0f, wasA = 0f;
                for (int i = 0; i <= n; i++)
                {
                    float u = i / (float)n, up = run * 1.5f - (1f - u) * 0.5f;  // (past the top the tail runs out)
                    float ang = s * MathX.Pi + up * turn * 2f + t * 0.6f;
                    float rr = r + (Ef3D ? 1f - 4f * up : 3f);
                    V2 at = c + V2.FromAngle(ang) * rr;
                    float z = 2f + up * HaTall, a = up < 0f || up > 1f ? 0f : u * Mathf.Sin(up * Mathf.PI) * 1.1f * k;
                    if (i > 0 && a + wasA > 0.02f)
                    {
                        var ca = AuraGreen.Mix(HaPale, u * 0.6f);
                        if (Ef3D)
                        {
                            EfSolidAt((was + at) * 0.5f);
                            Vector3 h = new Vector3(0f, 0f, 4f + 8f * u);  // a band on its edge: bright along its foot, gone at its top
                            Vector3 a0 = EfV(was, wasZ), b0 = EfV(at, z);
                            Color la = EfInk(ca.WithAlpha(wasA)), lb = EfInk(ca.WithAlpha(a)), none = EfInk(ca.WithAlpha(0f));
                            EfQuadCam(EfCam(a0), EfCam(b0), EfCam(b0 + h), EfCam(a0 + h), la, lb, none, none);
                            EfSolidDone();
                        }
                        else
                            Line(was, at, 0.8f + 1.8f * u, ca.WithAlpha((a + wasA) * 0.5f));
                    }
                    was = at; wasZ = z; wasA = a;
                }
            }
        }

        /// Crosses rising round them and fading: each side-on over its own spot in the 3D view, up the screen in Top-down.
        void HaCrosses(Player p, V2 c, float r, float t, float k)
        {
            const int n = 6;
            for (int i = 0; i < n; i++)
            {
                float life = t * 0.7f + i / (float)n + p.Id * 0.13f, f = MathX.Fmod(life, 1f);
                float h = AuraHash(p.Id * 3.1f + i * 1.7f + Mathf.Floor(life) * 5.3f);  // a new spot each time round
                V2 foot = c + V2.FromAngle(MathX.Tau * (i / (float)n + 0.12f * h)) * (r * (0.75f + 0.4f * h));
                float size = (2.6f + 1.6f * h) * (0.6f + 0.4f * Mathf.Sin(f * Mathf.PI));
                var col = AuraGreen.Mix(HaPale, 0.35f).WithAlpha(0.95f * Mathf.Sin(f * Mathf.PI) * k);
                EfStand(foot);
                AuraCross(foot + new V2(0f, -(6f + f * (Ef3D ? HaTall + 6f : 24f))), size, col);
                EfStandEnd();
            }
        }
    }
}
