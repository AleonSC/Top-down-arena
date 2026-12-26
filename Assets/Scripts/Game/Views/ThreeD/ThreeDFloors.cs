using UnityEngine;

namespace Arena
{
    /// A moving floor (MovingFloorLook.cs) in the 3D view: a slab with sides, hanging over the pit's shaft (ThreeDPits.cs) at the floor's height, so there's no
    /// shadow painted on a bottom that isn't there. A crumbled one drops down the shaft for real, seen through the opening (Projection/Holes.cs).
    /// Preview: `VIEW=3d GPU=1` with MovingFloorLook.cs's `FLOORCELL=1 [FLOORAT=<clock>]`.
    public partial class ArenaApp
    {
        const float TdFloorThick = 11f;    // how thick the slab is
        const float TdFloorPull = 1000f;   // px a second a second, once it lets go

        /// What a floor whose middle is over pit `pi` shows of itself under its top (corners `q`), and from there, `down` it, all of it is down the shaft
        /// if it's falling (true: PvHoleEnd once it's drawn).
        bool TdFloorUnder(V2[] q, int pi, float down, float a)
        {
            SyncPitGroups(game.ActivePits);
            var g = pitGroups[pitGroupOf[pi]];
            V2 mid = ShiftingWalls.Middle(q);
            PvHoleBegin(g);
            for (int i = 0; i < q.Length; i++)
            {
                V2 p = q[i], r = q[(i + 1) % q.Length];
                if (p.DistanceSq(r) < 1f)
                    continue;
                V2 u = (r - p).Normalized(), n = new V2(-u.Y, u.X);
                if (n.Dot(p - mid) < 0f)
                    n = -n;
                if ((pvCam.x - p.X) * n.X + (pvCam.y - p.Y) * n.Y <= 0f)
                    continue;  // (its far side)
                float lit = TdPitSide(n);
                Color top = Color.Lerp(new Color(0.07f, 0.10f, 0.16f), new Color(0.20f, 0.27f, 0.38f), lit).WithAlpha(a), low = new Color(top.r * 0.45f, top.g * 0.45f, top.b * 0.45f, a);
                PvGradQuad(p, r, -down, -down - TdFloorThick, top, low, false);
                PvWallQuad(p, r, -down - TdFloorThick + 1.4f, -down - TdFloorThick, Ink.ToColor().WithAlpha(0.45f * a));
            }
            if (down <= 0f)
            {
                PvHoleEnd();
                return false;
            }
            pvFloorZ = -down;
            return true;
        }
    }
}
