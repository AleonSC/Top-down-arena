using UnityEngine;

namespace Arena
{
    /// How the Eclipse's legendaries look (EclipseLoot.cs): the Echo is the Eclipse itself, small (DrawEclipseBody and
    /// its corona), with the ghost of the boss it's about to borrow (DrawEchoGhost) rising over it as it winds up;
    /// Totality is the dark falling round you with the totality's red ring on you and a ring of time; Corona is its
    /// ring of light turning round you, petals of light off it.
    public partial class ArenaApp
    {
        readonly Enemy echoBody = new Enemy { Phase = 0 };

        static Rgba EchoColor(int k) => k == 0 ? new Rgba(0.85f, 0.63f, 0.4f) : k == 1 ? new Rgba(0.43f, 1f, 0.69f) : k == 2 ? new Rgba(0.56f, 0.82f, 1f) : UmbraViolet;

        void DrawEclipseEcho(Minion m, float t)
        {
            Player owner;
            var mark = game.Players.TryGetValue(m.Owner, out owner) ? owner.Def.Color : Rgba.White;
            float r = 10f;
            V2 at = m.Disp + new V2(0f, Mathf.Sin(t * 2f + m.Id) * 2f);
            echoBody.Disp = at;
            Arc(at, r + 12f, 1.5f, mark.WithAlpha(0.5f), 20);
            if (!MsMinion(m, t))  // (a figure in the 3D view: Models/SculptedSummons.cs)
            {
                DrawEclipseCorona(echoBody, at, r, SunGold, t);
                DrawEclipseBody(echoBody, at, r, SunGold, t);
            }
            if (m.Wind > 0.05f)  // the borrowed boss's ghost rising over it, and a ring closing in its colour
            {
                int k = m.LinkTo % Game.EchoKinds;
                var col = EchoColor(k);
                Arc(at, r + 30f * (1f - m.Wind) + 6f, 2.5f, col.WithAlpha(0.4f + 0.5f * m.Wind), 24);
                float keep = glAlpha;
                glAlpha = keep * m.Wind;
                DrawEchoGhost(Game.EchoBoss(k), col, at - new V2(0f, 34f + 10f * m.Wind), t);
                glAlpha = keep;
            }
        }

        void DrawTotalityZone(Zone z, float t)
        {
            if (CfLook)
                return;  // (CfBlackSun, Views/Models/CardBossMoves.cs)
            float age = z.Duration - z.T, k = Mathf.Clamp01(age / 0.3f) * Mathf.Clamp01(z.T / 0.4f);
            V2 c = z.Pos;
            Circle(c, z.Radius, new Rgba(0.01f, 0.01f, 0.03f, 0.28f * k), 48);
            Circle(c, z.Radius * 0.75f, new Rgba(0.01f, 0.01f, 0.03f, 0.22f * k), 48);
            Circle(c, z.Radius * 0.45f, new Rgba(0.01f, 0.01f, 0.03f, 0.18f * k), 40);
            Arc(c, z.Radius, 2f, TotalityRed.WithAlpha(0.35f * k), 48);
            // the totality's ring on you: a burning red rim with a white bead, and how long is left
            GlowDisc(c, 44f, TotalityRed, 0.25f * k);
            Arc(c, 26f, 3f, TotalityRed.WithAlpha(0.85f * k), 32);
            V2 bead = c + V2.FromAngle(t * 1.5f) * 26f;
            GlowDisc(bead, 12f, SunWhite, 0.7f * k);
            Circle(bead, 3f, Rgba.White.WithAlpha(k), 8);
            IndClock(c, 32f, 2f, SunWhite.WithAlpha(0.5f * k), Mathf.Clamp01(z.T / Mathf.Max(0.01f, z.Duration)), 32);
        }

        /// Every player's Corona: a ring of light at its reach, turning, with petals of light off it.
        void DrawLateLootPlayers(float t)
        {
            foreach (var p in game.Players.Values)
            {
                if (p.Stats.Corona <= 0 || p.Downed)
                    continue;
                float r = Game.CoronaRadius(p.Stats.Corona);
                V2 c = p.Disp;
                Arc(c, r, Game.CoronaBand * 2f, SunGold.WithAlpha(0.1f + 0.03f * Mathf.Sin(t * 3f)), 48);
                Arc(c, r, 4f, SunGold.WithAlpha(0.8f), 48);
                Arc(c, r, 1.5f, SunWhite, 48);
                SetColor(SunGold.WithAlpha(0.55f));
                const int n = 10;
                for (int k = 0; k < n; k++)
                {
                    float a = MathX.Tau * k / n + t * 0.6f + p.Id, len = 8f + 6f * CoronaHash(k + p.Id) + 3f * Mathf.Sin(t * 2f + k);
                    V2 d = V2.FromAngle(a), side = d.Orthogonal();
                    Tri(c + d * r + side * 4f, c + d * r - side * 4f, c + d * (r + len));
                }
            }
        }
    }
}
