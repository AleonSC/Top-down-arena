using System.Collections.Generic;

namespace Arena
{
    /// F1 PATHS (Core/DevPaths.cs): each walking enemy's route over the arena. Green: straight at its goal; gold: round the
    /// walls, a dot at each corner it will take; red with a cross: no way round (it walks straight at a wall). A ring marks
    /// the goal (you, or the spot its brain picked: a flank, a Rioter it guards) and a bead runs along the first leg.
    public partial class ArenaApp
    {
        readonly List<V2> devPathPts = new List<V2>();

        void DrawDevPaths(float t)
        {
            if (!game.DevPaths)
                return;
            foreach (var e in game.Enemies.Values)
            {
                Game.DevPathMode mode;
                if (e.Hp <= 0f || !game.DevPathOf(e, devPathPts, out mode))
                    continue;
                var pts = devPathPts;
                pts[0] = e.Disp;
                var col = mode == Game.DevPathMode.Blocked ? CrtStyle.HudDanger.ToRgba(0.9f)
                    : mode == Game.DevPathMode.Corner ? CrtStyle.Gold.ToRgba(0.8f) : CrtStyle.Good.ToRgba(0.45f);
                for (int i = 0; i + 1 < pts.Count; i++)
                {
                    var c = i == 0 ? col : col.WithAlpha(col.A * 0.55f);  // the leg it's on now brightest
                    Line(pts[i], pts[i + 1], i == 0 ? 2f : 1.2f, c);
                    if (i > 0)
                        Circle(pts[i], 3.5f, c, 8);  // a corner on the route
                }
                V2 goal = pts[pts.Count - 1];
                DevPathRing(goal, 7f, col);
                V2 leg = pts[1] - pts[0];
                if (leg.Length > 1f)
                    Circle(pts[0] + leg * ((t * 1.5f + e.Id * 0.37f) % 1f), 2.5f, col, 8);  // which way it's heading
                if (mode == Game.DevPathMode.Blocked)
                {
                    float s = e.Def.Radius + 6f;
                    Line(e.Disp + new V2(-s, -s), e.Disp + new V2(s, s), 2.5f, col);
                    Line(e.Disp + new V2(-s, s), e.Disp + new V2(s, -s), 2.5f, col);
                }
            }
        }

        void DevPathRing(V2 at, float r, Rgba c)
        {
            const int n = 12;
            for (int i = 0; i < n; i++)
                Line(at + V2.FromAngle(MathX.Tau * i / n) * r, at + V2.FromAngle(MathX.Tau * (i + 1) / n) * r, 1.5f, c);
        }
    }
}
