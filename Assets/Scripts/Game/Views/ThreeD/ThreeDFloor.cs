using UnityEngine;

namespace Arena
{
    /// The 3D view's floor. It holds still (ViewFloorStill): no bend, no ripple.
    ///   slabs    the floor lifted off black, two by two shades of still tile under brighter grid lines (`TdFloorSlabs`, from DrawFloorGrid)
    ///   beyond   past the arena's edge the grid runs on over a faint glow and fades out, in place of an empty black screen
    ///            (`TdFloorBeyond`, from DrawWorldFrame, under everything)
    ///   shadows  the walls' cast shadows, on the bare floor (Projection/CastShadows.cs)
    public partial class ArenaApp
    {
        const float TdFloorLift = 0.105f, TdFloorLines = 2.6f;  // the wash over the whole floor; the grid lines against the flat view's
        const float TdBeyond = 620f, TdBeyondLine = 0.13f, TdBeyondGlow = 0.085f;  // how far past the edge the grid runs, and how bright it starts

        /// The still tiles inside lo..hi (the part of the area areaLo..areaHi in view; the grid's lines start at `first`).
        void TdFloorSlabs(V2 areaLo, V2 areaHi, V2 lo, V2 hi, V2 first)
        {
            Rgba tint = new Rgba(0.62f, 0.72f, 0.95f).Mix(Ink, 0.45f), dark = new Rgba(0f, 0f, 0.02f, 0.13f);
            float x0 = Mathf.Max(areaLo.X, lo.X), y0 = Mathf.Max(areaLo.Y, lo.Y), x1 = Mathf.Min(areaHi.X, hi.X), y1 = Mathf.Min(areaHi.Y, hi.Y);
            if (x1 <= x0 || y1 <= y0)
                return;
            FillRect(x0, y0, x1 - x0, y1 - y0, tint.WithAlpha(TdFloorLift));
            const float gap = 1.5f;  // (clear of the lines)
            for (float y = first.Y - FloorStepY; y < y1; y += FloorStepY)
                for (float x = first.X - FloorStep; x < x1; x += FloorStep)
                {
                    uint shade = TdSlabShade(Mathf.RoundToInt(x / FloorStep), Mathf.RoundToInt(y / FloorStepY));
                    if (shade > 3)
                        continue;  // (half of them: the plain floor)
                    float ax = Mathf.Max(x0, x + gap), ay = Mathf.Max(y0, y + gap), bx = Mathf.Min(x1, x + FloorStep - gap), by = Mathf.Min(y1, y + FloorStepY - gap);
                    if (bx > ax && by > ay)
                        FillRect(ax, ay, bx - ax, by - ay, shade == 0 ? tint.WithAlpha(0.042f) : shade == 1 ? tint.WithAlpha(0.024f) : dark);
                }
        }

        /// A tile's shade, 0..7, the same every frame (0, 1 lighter, 2, 3 darker, the rest plain).
        static uint TdSlabShade(int col, int row)
        {
            uint h = unchecked((uint)(col * 73856093 ^ row * 19349663));
            h ^= h >> 13;
            h = unchecked(h * 1274126177u);
            return (h ^ h >> 16) % 8u;
        }

        /// The grid running on past the arena's edge into the dark (the rooms' hub, a boss's arena, or the plain arena).
        void TdFloorBeyond()
        {
            V2 lo = V2.Zero, hi = new V2(AW, AH);
            if (game.RoomsOn)
            {
                var hub = System.Array.Find(game.CurrentWorld.Areas, a => a.Hub);
                bool core = game.CurrentWorld.GridCore;  // (a Grid run's hub is only the middle of its core)
                lo = core ? Expansion.CoreMin : hub.Min;
                hi = core ? Expansion.CoreMax : hub.Max;
            }
            else if (game.BossArenaOn)
            {
                lo = game.ArenaMin;
                hi = game.ArenaMax;
            }
            if (hi.X <= lo.X || hi.Y <= lo.Y)
                return;
            // A glow falling away from the edge: four sides and the corners between them
            const float glow = TdBeyond * 0.8f;
            bool own = ArOwn && !ArAllHolo;  // (a boss's own arena: bare ground, no grid)
            Rgba ground = own ? new Rgba(arNow.Beyond.r, arNow.Beyond.g, arNow.Beyond.b) : Ink, lit = ground.WithAlpha(own ? 0.85f : TdBeyondGlow), gone = ground.WithAlpha(0f);
            V2 nx = new V2(glow, 0f), ny = new V2(0f, glow), tr = new V2(hi.X, lo.Y), bl = new V2(lo.X, hi.Y);
            TdFade(lo, tr, -ny, lit, gone);
            TdFade(bl, hi, ny, lit, gone);
            TdFade(lo, bl, -nx, lit, gone);
            TdFade(tr, hi, nx, lit, gone);
            const int steps = 6;
            for (int corner = 0; corner < 4; corner++)
            {
                V2 at = corner == 0 ? hi : corner == 1 ? bl : corner == 2 ? lo : tr;  // (each one's quarter turn starts at corner x 90 degrees)
                for (int i = 0; i < steps; i++)
                    VTri(at, lit, at + V2.FromAngle((corner + (float)i / steps) * MathX.Pi * 0.5f) * glow, gone, at + V2.FromAngle((corner + (float)(i + 1) / steps) * MathX.Pi * 0.5f) * glow, gone);
            }
            if (own)
            {
                ArOutside();
                return;
            }
            // The grid's lines, straight out from the edge, then across them
            const float step = RoomTraps.Tile, half = 0.6f;
            Rgba line = Ink.WithAlpha(TdBeyondLine);
            V2 wx = new V2(half * 2f, 0f), wy = new V2(0f, half * 2f), ox = new V2(TdBeyond, 0f), oy = new V2(0f, TdBeyond);
            for (float x = Mathf.Ceil(lo.X / step) * step; x <= hi.X; x += step)
            {
                TdFade(new V2(x - half, lo.Y), new V2(x - half, lo.Y) + wx, -oy, line, gone);
                TdFade(new V2(x - half, hi.Y), new V2(x - half, hi.Y) + wx, oy, line, gone);
            }
            for (float y = Mathf.Ceil(lo.Y / step) * step; y <= hi.Y; y += step)
            {
                TdFade(new V2(lo.X, y - half), new V2(lo.X, y - half) + wy, -ox, line, gone);
                TdFade(new V2(hi.X, y - half), new V2(hi.X, y - half) + wy, ox, line, gone);
            }
            for (float o = step; o < TdBeyond; o += step)
            {
                float k = 1f - o / TdBeyond;
                var c = line.WithAlpha(TdBeyondLine * k * k);
                Line(new V2(lo.X - o, lo.Y - o), new V2(hi.X + o, lo.Y - o), 1f, c);
                Line(new V2(lo.X - o, hi.Y + o), new V2(hi.X + o, hi.Y + o), 1f, c);
                Line(new V2(lo.X - o, lo.Y - o), new V2(lo.X - o, hi.Y + o), 1f, c);
                Line(new V2(hi.X + o, lo.Y - o), new V2(hi.X + o, hi.Y + o), 1f, c);
            }
        }

        /// The strip from a..b out along `away`, `near` at a..b to `far` at its end.
        void TdFade(V2 a, V2 b, V2 away, Rgba near, Rgba far)
        {
            VTri(a, near, b, near, b + away, far);
            VTri(a, near, b + away, far, a + away, far);
        }
    }
}
