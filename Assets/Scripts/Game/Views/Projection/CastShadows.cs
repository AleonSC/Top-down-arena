using UnityEngine;

namespace Arena
{
    /// The 3D view's cast shadows: walls, pillars and bodies throw one across the floor, so what stands reads as standing. They lie
    /// one way in the arena (away from the figures' own light, M3Begin, with the camera unturned), so they hold still while it turns. The walls' go on the bare floor, under every light, zone and
    /// warning on it (`PvWallShadows`, from ThreeDFloor.cs); a body's goes in where its plain round shadow did (`PvBodyShadow`,
    /// from PvStand). First person keeps the round one.
    public partial class ArenaApp
    {
        const float PvCastLen = 0.95f;     // a wall's shadow is this much of its height long
        const float PvCastSoft = 0.8f;     // solid this far along it, then fading out
        const float PvCastDark = 0.62f, PvCastFar = 0.81f;  // its strength at the wall (an arena look has its own: ArThrown), and how much of that is left where it starts to fade
        const float PvBodyCastLen = 2.3f, PvBodyCastWide = 0.85f;  // a body's, against its radius
        const int PvBodyCastSides = 10;

        static readonly V2 PvShadowDir = new V2(0.5f, -0.35f);  // which way they fall on the floor, and how far for something 1 high

        /// The floor behind the walls and pillars darkened, away from the light.
        void PvWallShadows()
        {
            PvGatherWalls();
            V2 cast = PvShadowDir * (PvWallH * PvCastLen);
            foreach (var r in pvBoxes)
            {
                if (PvOffScreen(Mathf.Min(r.X0, r.X0 + cast.X), Mathf.Min(r.Y0, r.Y0 + cast.Y), 0f, Mathf.Max(r.X1, r.X1 + cast.X), Mathf.Max(r.Y1, r.Y1 + cast.Y), 0f))
                    continue;
                // (the two sides the shadow leaves from; none where another wall joins on)
                PvOpen(true, cast.Y < 0f ? r.Y0 : r.Y1, r.X0, r.X1, cast.Y < 0f ? -1f : 1f);
                foreach (var iv in pvOpen)
                    PvEdgeShadow(new V2(iv.x, cast.Y < 0f ? r.Y0 : r.Y1), new V2(iv.y, cast.Y < 0f ? r.Y0 : r.Y1), cast);
                PvOpen(false, cast.X < 0f ? r.X0 : r.X1, r.Y0, r.Y1, cast.X < 0f ? -1f : 1f);
                foreach (var iv in pvOpen)
                    PvEdgeShadow(new V2(cast.X < 0f ? r.X0 : r.X1, iv.x), new V2(cast.X < 0f ? r.X0 : r.X1, iv.y), cast);
            }
            foreach (var s in game.LowWallsNow)  // (LowWallLook.cs)
            {
                V2 low = cast * (Game.LowWallHigh / PvWallH);
                if (PvOffScreen(s.Pos.X - s.HW - 30f, s.Pos.Y - s.HH - 30f, 0f, s.Pos.X + s.HW + 30f, s.Pos.Y + s.HH + 30f, 1f) || game.FogHidesStill(s.Pos))
                    continue;
                float ey = s.Pos.Y + (cast.Y < 0f ? -s.HH : s.HH), ex = s.Pos.X + (cast.X < 0f ? -s.HW : s.HW);
                PvEdgeShadow(new V2(s.Pos.X - s.HW, ey), new V2(s.Pos.X + s.HW, ey), low);
                PvEdgeShadow(new V2(ex, s.Pos.Y - s.HH), new V2(ex, s.Pos.Y + s.HH), low);
            }
            if (ArOwn)
                ArCrateShadows();  // (Views/Arena/ArenaShade.cs)
            var d = game.ActiveLayout;
            if (d == null || cast.Length < 1f)
                return;
            V2 side = cast.Normalized().Orthogonal();
            foreach (var s in d.Solids)
                if (s.Round && !(s.Edge && game.Walled) && !PvOffScreen(s.Pos.X - s.R - PvWallH, s.Pos.Y - s.R - PvWallH, 0f, s.Pos.X + s.R + PvWallH, s.Pos.Y + s.R + PvWallH, 0f))
                    PvEdgeShadow(s.Pos - side * s.R, s.Pos + side * s.R, cast + cast.Normalized() * s.R);  // (a pillar: as wide as it is, from its middle)
        }

        /// The shadow a wall's edge (p to q) throws along `cast`.
        void PvEdgeShadow(V2 p, V2 q, V2 cast)
        {
            Rgba near = new Rgba(0f, 0f, 0.01f, ArOwn ? ArThrown : PvCastDark), far = near.WithAlpha(near.A * PvCastFar), gone = near.WithAlpha(0f);
            V2 mid = cast * PvCastSoft;
            VTri(p, near, q, near, q + mid, far);
            VTri(p, near, q + mid, far, p + mid, far);
            VTri(p + mid, far, q + mid, far, q + cast, gone);
            VTri(p + mid, far, q + cast, gone, p + cast, gone);
        }

        /// A body's shadow on the floor (radius r at `at`): dark under its feet, a soft oval thrown away from the light.
        void PvBodyShadow(V2 at, float r)
        {
            if (!Pv3D)
            {
                Circle(at, r * 0.9f, new Rgba(0f, 0f, 0f, 0.32f), 12);
                return;
            }
            V2 dir = PvShadowDir.Normalized(), side = dir.Orthogonal();
            float len = r * PvBodyCastLen, wide = r * PvBodyCastWide;
            V2 mid = at + dir * (len * 0.42f), feet = mid - dir * (len * 0.3f), along = dir * ((len + wide) * 0.5f), across = side * wide;
            Rgba dark = new Rgba(0f, 0f, 0.01f, PvCastDark), edge = dark.WithAlpha(0.42f), gone = dark.WithAlpha(0f);
            if (PvBodyOval(mid, along * 1.12f, across * 1.12f, dark))  // (one square, its shading worked out by the card: View.shader, BodyShadow)
                return;
            V2 was = along;  // (the oval's point at angle 0)
            for (int i = 1; i <= PvBodyCastSides; i++)
            {
                V2 turn = V2.FromAngle(MathX.Tau * i / PvBodyCastSides), now = along * turn.X + across * turn.Y;
                V2 a = mid + was * 0.72f, b = mid + now * 0.72f, c = mid + was * 1.12f, d = mid + now * 1.12f;
                VTri(a, edge, b, edge, feet, dark);
                VTri(c, gone, d, gone, b, edge);
                VTri(c, gone, b, edge, a, edge);
                was = now;
            }
        }
    }
}
