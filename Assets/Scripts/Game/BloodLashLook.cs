using UnityEngine;

namespace Arena
{
    /// The Blood Lash's chains (Core/BloodLash.cs; mockup Docs/Mockups/blood-lash-chains.html). A chain of clotted-blood links runs
    /// from the Hemomancer's whip hand to every enemy in `Player.Chains`: it sags and sways, grows thicker with each link, flickers
    /// when its links are about to drop (the client doesn't know the timers, so it flickers once the enemy is past half the break
    /// distance), and red diamonds over the enemy count its links. The whip and its moves: Views/Models/LashMoves.cs; their blood: BloodLashFxLook.cs.
    public partial class ArenaApp
    {
        static readonly Rgba BlDark = new Rgba(0.36f, 0.03f, 0.07f), BlRed = new Rgba(0.85f, 0.1f, 0.18f);
        static readonly Rgba BlHot = new Rgba(1f, 0.72f, 0.68f);

        /// Called for each player holding chains.
        void DrawLashChains(Player p, float t)
        {
            if (p.Downed)
                return;
            V2 hand = p.Disp + V2.FromAngle(p.Aim) * 14f;
            for (int k = 0; k < p.Chains.Count; k++)
                if (game.Enemies.TryGetValue(p.Chains[k], out var e) && e.Hp > 0f)
                    DrawLashChain(hand, e, p.ChainLinks[k], t);
        }

        /// A point `u` of the way along a chain from `from` (d: to the enemy), sagging `sag` px to one side and down.
        static V2 BlAt(V2 from, V2 d, V2 nrm, float sag, float u)
        {
            float b = Mathf.Sin(u * MathX.Pi) * sag;
            return from + d * u + nrm * b + new V2(0f, b * 0.4f);
        }

        void DrawLashChain(V2 from, Enemy e, int links, float t)
        {
            V2 to = e.Disp, d = to - from;
            float len = d.Length;
            if (len < 4f)
                return;
            V2 dir = d / len, nrm = dir.Orthogonal();
            float sag = Mathf.Min(26f, len * 0.12f) * (1f + 0.3f * Mathf.Sin(t * 2.2f + e.Id));
            float fade = len > Game.LashBreak * 0.5f ? (Mathf.Sin(t * 30f) > 0f ? 0.45f : 1f) : 1f;
            int n = Mathf.Max(6, (int)(len / 9f));
            float w = 2.4f + links * 0.7f, lw = 1.5f + links * 0.35f;
            if (Ef3D)
            {
                LashChain3D(from, e, d, n, w, lw, sag * 0.8f, fade, links);
                return;
            }
            // a glow under the links
            V2 prev = from;
            for (int i = 1; i <= n; i++)
            {
                V2 pt = BlAt(from, d, nrm, sag, (float)i / n);
                Line(prev, pt, 5f + links * 3f, BlRed.WithAlpha(0.16f * fade));
                prev = pt;
            }
            // the links: an oval, then a bar through the next
            prev = from;
            for (int i = 1; i <= n; i++)
            {
                V2 pt = BlAt(from, d, nrm, sag, (float)i / n), m = (prev + pt) * 0.5f, a = (pt - prev);
                float al = a.Length;
                if (al < 0.5f)
                    continue;
                V2 ad = a / al, an = ad.Orthogonal();
                if (i % 2 == 1)
                {
                    Rgba c = BlRed.WithAlpha(fade);
                    V2 h = ad * 5.5f, s = an * w;
                    Line(m - h * 0.7f + s, m + h * 0.7f + s, lw, c);
                    Line(m - h * 0.7f - s, m + h * 0.7f - s, lw, c);
                    Line(m - h * 0.7f + s, m - h, lw, c);
                    Line(m - h * 0.7f - s, m - h, lw, c);
                    Line(m + h * 0.7f + s, m + h, lw, c);
                    Line(m + h * 0.7f - s, m + h, lw, c);
                }
                else
                    Line(m - ad * 5.5f, m + ad * 5.5f, lw, BlDark.WithAlpha(fade));
                prev = pt;
            }
            for (int i = 0; i < links; i++)  // a diamond over the enemy for each link
            {
                V2 c = e.Disp + new V2(-(links - 1) * 5f + i * 10f, -e.Radius - 11f);
                SetColor(BlHot);
                Quad(c + new V2(0f, -4.2f), c + new V2(4.2f, 0f), c + new V2(0f, 4.2f), c + new V2(-4.2f, 0f));
                SetColor(BlRed);
                Quad(c + new V2(0f, -3f), c + new V2(3f, 0f), c + new V2(0f, 3f), c + new V2(-3f, 0f));
            }
        }

        /// The chain in the 3D view: links lying and standing in turn, from the hand to the enemy's middle, hanging by `sag`.
        void LashChain3D(V2 from, Enemy e, V2 d, int n, float w, float lw, float sag, float fade, int links)
        {
            float z0 = 27f, z1 = Mathf.Clamp(e.Radius * 1.1f, 12f, 60f), len = d.Length;
            n = Mathf.Clamp((int)(len / 11f), 3, 60);
            V2 dir = d / len, side = dir.Orthogonal();
            System.Func<float, Vector3> At = u => EfV(from + d * u, Mathf.Max(3f, Mathf.Lerp(z0, z1, u) - sag * 4f * u * (1f - u)));
            Rgba lit = BlRed.WithAlpha(fade), dim = BlDark.WithAlpha(fade), glow = BlRed.WithAlpha(0.14f * fade);
            Vector3 flat = new Vector3(side.X, side.Y, 0f);
            EfAir(20f);
            for (int i = 0; i < n; i++)
            {
                Vector3 a = At(i / (float)n), b = At((i + 1f) / n), along = b - a, up = new Vector3(0f, 0f, 1f), m = (a + b) * 0.5f;
                Vector3 h = along * 0.62f, s = (i % 2 == 0 ? flat : up) * (w + 0.8f);
                EfBar(a, b, 5f + links * 3f, 5f + links * 3f, glow, glow);
                Rgba c = i % 2 == 0 ? lit : dim;
                Vector3 p0 = m - h, p1 = m - h * 0.45f + s, p2 = m + h * 0.45f + s, p3 = m + h, p4 = m + h * 0.45f - s, p5 = m - h * 0.45f - s;
                EfBar(p0, p1, lw, lw, c, c); EfBar(p1, p2, lw, lw, c, c); EfBar(p2, p3, lw, lw, c, c);
                EfBar(p3, p4, lw, lw, c, c); EfBar(p4, p5, lw, lw, c, c); EfBar(p5, p0, lw, lw, c, c);
            }
            bool card = EfCard(e.Disp, e.Radius * 2f + 20f);  // a diamond over the enemy for each link
            for (int i = 0; i < links; i++)
            {
                V2 c = e.Disp + new V2(-(links - 1) * 5f + i * 10f, 0f);
                SetColor(BlHot);
                Quad(c + new V2(0f, -4.2f), c + new V2(4.2f, 0f), c + new V2(0f, 4.2f), c + new V2(-4.2f, 0f));
                SetColor(BlRed);
                Quad(c + new V2(0f, -3f), c + new V2(3f, 0f), c + new V2(0f, 3f), c + new V2(-3f, 0f));
            }
            EfCardEnd(card);
            EfEnd();
        }
    }
}
