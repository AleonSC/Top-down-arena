using UnityEngine;

namespace Arena
{
    /// The Sightline floor (Settings > Visual effects > Arena floor: SIGHT, the default; mockup
    /// https://claude.ai/artifact/96y3sPr13S8cCtemxbDXoF, C): 25 px LED tiles (half a floor square, so traps sit on whole
    /// tiles) that never move. Tiles a player can see within SightReach light in their colour, fading smoothly out from
    /// them; walls, pillars and cover throw hard shadows (the room fog's sight
    /// lines, World.SightGrid). A ripple lights the tiles its front crosses that its origin can see. A tile on a pillar, trap
    /// or pit is left out; one partly over a wall is cut back to the wall's face (ClipFloorTile), so the tiles run right up
    /// to every wall with no dark strip. Never bends (FloorWarp); purely cosmetic.
    public partial class ArenaApp
    {
        const int SightFloorStyle = 5;  // FloorStyleNames' "Sight"
        const float SightTile = RoomTraps.Tile / 2f, SightGap = 2f, SightReach = 190f;

        bool SightFloorOn => Juicy && FloorStyle == SightFloorStyle;

        SolidGrid sightFloorGrid;  // the plain arena's walls sorted for sight lines (a Rooms map uses World.SightGrid)
        Solid[] sightFloorOf;

        /// What blocks sight on this map, or null for none.
        SolidGrid SightFloorGrid()
        {
            if (game.RoomsOn)
                return game.CurrentWorld.SightGrid();
            var d = game.ActiveLayout;
            if (d == null || d.Solids == null)
                return null;
            if (sightFloorOf != d.Solids)
            {
                sightFloorOf = d.Solids;
                sightFloorGrid = SolidGrid.Over(d.Solids);
            }
            return sightFloorGrid;
        }

        /// The light's falloff from a player: full by them, easing smoothly to nothing at SightReach (owner: no steps).
        static float SightFade(float v) { v = Mathf.Clamp01(v); return v * v * (3f - 2f * v); }

        /// The tiles in lo..hi (world-anchored), lit by what each player can see and by the ripples.
        void DrawSightFloor(V2 lo, V2 hi, Rgba grid)
        {
            var sight = SightFloorGrid();
            var ink = new Rgba(grid.R, grid.G, grid.B, 1f);
            var off = ink.WithAlpha(Mathf.Min(0.2f, grid.A * 1.6f));
            var flash = new Rgba(1f, 1f, 1f, 1f).Mix(ink, 0.35f);
            float half = SightTile / 2f, inner = SightTile - SightGap;
            for (float tx = Mathf.Floor(lo.X / SightTile) * SightTile; tx < hi.X; tx += SightTile)
                for (float ty = Mathf.Floor(lo.Y / SightTile) * SightTile; ty < hi.Y; ty += SightTile)
                {
                    float cx = tx + half, cy = ty + half;
                    if (cx < lo.X || cy < lo.Y || cx > hi.X || cy > hi.Y)
                        continue;  // (another area's tile)
                    float x0 = Mathf.Max(lo.X, tx + SightGap / 2f), y0 = Mathf.Max(lo.Y, ty + SightGap / 2f);
                    float x1 = Mathf.Min(hi.X, tx + SightGap / 2f + inner), y1 = Mathf.Min(hi.Y, ty + SightGap / 2f + inner);
                    if (FloorRigidDist(cx, cy) < half && !ClipFloorTile(cx, cy, SightGap, ref x0, ref y0, ref x1, ref y1))
                        continue;  // (on a wall, trap or pit; a tile part over a wall is cut back to its face)
                    FillRect(x0, y0, x1 - x0, y1 - y0, off);
                    // the players' sight: the brightest player who can see this tile
                    float lit = 0f;
                    Rgba pcol = ink;
                    V2 at = new V2(cx, cy);
                    foreach (var f in floorPulls)
                    {
                        float dx = cx - f.Pos.X, dy = cy - f.Pos.Y;
                        if (dx * dx + dy * dy >= SightReach * SightReach)
                            continue;
                        float v = SightFade(1f - Mathf.Sqrt(dx * dx + dy * dy) / SightReach);
                        if (v <= lit || (sight != null && sight.Blocks(f.Pos, at, 0f)))
                            continue;
                        lit = v;
                        pcol = f.Col;
                    }
                    if (lit > 0f)
                    {
                        FillRect(x0, y0, x1 - x0, y1 - y0, ink.Mix(pcol, 0.55f).WithAlpha(lit * 0.16f));
                        float mx = (x0 + x1) * 0.5f, my = (y0 + y1) * 0.5f;  // (a tile cut back at a wall: its core in what's left)
                        if (lit > 0.5f && x1 - x0 >= 9f && y1 - y0 >= 9f)  // right by them: a faint lit core in the tile
                            FillRect(mx - 3.5f, my - 3.5f, 7f, 7f, ink.Mix(pcol, 0.8f).WithAlpha((lit - 0.5f) * 0.4f));
                    }
                    // the ripples: a stepped band at each front, only where its origin can see
                    float ring = 0f;
                    var rcol = flash;
                    foreach (var r in ripples)
                    {
                        float life = r.Life > 0f ? r.Life : RippleLife, fade = 1f - r.T / life;
                        if (fade <= 0f)
                            continue;
                        float d = (at - r.Pos).Length, band = 1f - Mathf.Abs(d - r.T * 700f) / 30f;
                        if (band <= 0f)
                            continue;
                        float v = SightFade(band) * fade * Mathf.Min(1f, r.Power + 0.4f);
                        if (v <= ring || (sight != null && sight.Blocks(r.Pos, at, 0f)))
                            continue;
                        ring = v;
                        rcol = r.Col.A > 0f ? r.Col : flash;
                    }
                    if (ring > 0f)
                        FillRect(x0, y0, x1 - x0, y1 - y0, rcol.WithAlpha(0.22f * ring));
                }
        }
    }
}
