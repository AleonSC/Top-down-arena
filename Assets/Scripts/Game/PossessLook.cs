using UnityEngine;

namespace Arena
{
    /// Possess's look (Core/Possess.cs; mockup Docs/Mockups/arcanist-possess.html):
    ///   - the body left behind is a statue: the player's own model in stone (glStone in SetColor), on a dark plinth, gold
    ///     cracks over it and a slow dashed violet ring (DrawPlayer hands it to DrawStatue);
    ///   - under the players (DrawPossessUnder): a dashed violet tether arcing from the statue to the enemy you're in;
    ///   - on top (DrawPossessTop): the enemy's violet aura, its gold time ring and three gold runes turning round it;
    ///   - in the glow pass (PossessGlow): a soft violet light round it.
    public partial class ArenaApp
    {
        static float glStone;  // SetColor turns everything this far into grey stone (Possess's statue)
        bool drawingStatue;

        static Color StoneTint(Color c, float k)
        {
            float l = 0.3f * c.r + 0.59f * c.g + 0.11f * c.b;
            float g = 0.22f + l * 0.55f;
            return new Color(c.r + (g * 1.02f - c.r) * k, c.g + (g - c.g) * k, c.b + (g * 1.08f - c.b) * k, c.a);
        }

        /// DrawPlayer: a possessing player's body is drawn at the statue, in stone. True if it drew it.
        bool DrawStatue(Player p, float t)
        {
            if (drawingStatue || !Game.PsOn(p))
                return false;
            drawingStatue = true;
            V2 keep = p.Disp;
            float r = p.Def.BodyR;
            V2 at = p.PsBody;
            Circle(at + new V2(0f, r * 0.55f), r * 1.15f, new Rgba(0.16f, 0.15f, 0.19f, 0.85f), 24);  // the plinth
            Arc(at + new V2(0f, r * 0.55f), r * 1.15f, 2f, new Rgba(0.42f, 0.4f, 0.47f), 24);
            p.Disp = at;
            glStone = 1f;
            DrawPlayer(p, t);
            glStone = 0f;
            p.Disp = keep;
            // gold cracks through the stone
            Rgba gold = Game.PsGold.WithAlpha(0.85f);
            Line(at + new V2(-r * 0.5f, -r * 0.6f), at + new V2(-r * 0.1f, -r * 0.1f), 1.4f, gold);
            Line(at + new V2(-r * 0.1f, -r * 0.1f), at + new V2(-r * 0.4f, r * 0.35f), 1.4f, gold);
            Line(at + new V2(-r * 0.1f, -r * 0.1f), at + new V2(r * 0.35f, r * 0.05f), 1.4f, gold);
            Line(at + new V2(r * 0.35f, r * 0.05f), at + new V2(r * 0.55f, r * 0.5f), 1.4f, gold);
            // a slow dashed ring
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 4f);
            for (int i = 0; i < 16; i++)
                Arc(at, r + 8f, 1.5f, Game.PsViolet.WithAlpha(0.3f + 0.3f * pulse), 3, t * 0.5f + i * MathX.Tau / 16f, MathX.Tau / 16f * 0.45f);
            drawingStatue = false;
            return true;
        }

        void DrawPossessUnder(Player p, float t)
        {
            if (!Game.PsOn(p))
                return;
            V2 a = p.PsBody, b = p.Disp;
            if (a.CloserThan(b, 8f))
                return;
            V2 mid = (a + b) * 0.5f + new V2(0f, -Mathf.Min(70f, a.DistanceTo(b) * 0.3f));
            float shift = Mathf.Repeat(t * 1.2f, 1f / 22f);
            for (float k = shift; k < 1f; k += 1f / 22f)
            {
                V2 u = ApQuad(a, mid, b, k), v = ApQuad(a, mid, b, Mathf.Min(1f, k + 0.022f));
                Line(u, v, 4f, Game.PsViolet.WithAlpha(0.12f));
                Line(u, v, 1.8f, Game.PsViolet.WithAlpha(0.6f));
            }
        }

        readonly System.Collections.Generic.Dictionary<int, float> psTotal = new System.Collections.Generic.Dictionary<int, float>();

        /// The enemies players are in, marked over everything in the arena.
        void DrawPossessTop(float t)
        {
            foreach (var p in game.Players.Values)
            {
                if (!Game.PsOn(p))
                {
                    psTotal.Remove(p.Id);  // (the next cast measures its own length)
                    continue;
                }
                var e = game.PsHostOf(p);
                float r = e != null ? e.Radius : 14f;
                V2 c = p.Disp;
                float fade = Mathf.Clamp01(p.PsT / 0.3f), pulse = 0.5f + 0.5f * Mathf.Sin(t * 8f);
                Circle(c, r + 8f + pulse * 2f, Game.PsViolet.WithAlpha(0.16f * fade), 28);
                Arc(c, r + 5f, 2f, Game.PsViolet.WithAlpha(0.75f * fade), 28);
                // the time left: a gold ring over a faint track
                float seen;  // the possession's full length: the longest time left seen this cast (Deep Possession adds to it)
                psTotal.TryGetValue(p.Id, out seen);
                psTotal[p.Id] = seen = Mathf.Max(seen, p.PsT);
                float total = Mathf.Max(seen, p.PsT > Game.PsTime ? Game.PsTimeMastered : Game.PsTime), ring = r + 16f;
                Arc(c, ring, 2.5f, Game.PsGold.WithAlpha(0.22f * fade), 32);
                Arc(c, ring, 2.5f, Game.PsGold.WithAlpha(0.95f * fade), 32, -MathX.Pi / 2f, MathX.Tau * Mathf.Clamp01(p.PsT / total));
                // three runes turning on the ring
                for (int i = 0; i < 3; i++)
                {
                    float ang = t * 2f + i * MathX.Tau / 3f;
                    V2 g = c + V2.FromAngle(ang) * ring, up = V2.FromAngle(ang), side = up.Orthogonal();
                    Rgba gc = Game.PsGold.WithAlpha(fade);
                    Line(g - side * 4f, g + side * 4f, 1.6f, gc);
                    Line(g + side * 4f, g + side * 1f + up * 3.5f, 1.6f, gc);
                    Line(g - side * 4f, g - side * 1f - up * 3.5f, 1.6f, gc);
                }
            }
        }

        /// The glow pass: a soft violet light round each enemy a player is in.
        void PossessGlow(Player p)
        {
            if (Game.PsOn(p))
                GlowDisc(p.Disp, 52f, Game.PsViolet, 0.35f * Mathf.Clamp01(p.PsT / 0.3f));
        }
    }
}
