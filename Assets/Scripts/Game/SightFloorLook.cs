using UnityEngine;

namespace Arena
{
    /// The Sightline floor (Profile > Look > Reactive floor design: Sight; mockup
    /// https://claude.ai/artifact/96y3sPr13S8cCtemxbDXoF, C): 25 px LED tiles (half a floor square, so traps sit on whole
    /// tiles; a grid piece's or the core's squares split the same way, so every wall's face sits on a tile edge) that never move. Tiles a player can see within SightReach light in their colour, fading smoothly out from
    /// them; walls, pillars and cover throw hard shadows (the room fog's sight
    /// lines, World.SightGrid). A ripple lights the tiles its front crosses that its origin can see. A tile on a trap or pit is
    /// left out (FloorTileOnHole); under walls, pillars and cover the tiles run on whole and the opaque slab hides them. Never bends (FloorWarp); purely cosmetic.
    public partial class ArenaApp
    {
        const int SightFloorStyle = 5;  // FloorStyleNames' "Sight"
        const float SightGap = 2f, SightReach = 190f;

        bool SightFloorOn => Juicy && FloorStyle == SightFloorStyle;

        SolidGrid sightFloorGrid;  // the plain arena's walls sorted for sight lines (a Rooms map uses World.SightGrid)
        Solid[] sightFloorOf;

        /// What blocks sight on this map, or null for none.
        SolidGrid SightFloorGrid()
        {
            if (floorDemo)
                return null;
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

        /// The floor's tile texture alone (the Grid pattern draws it under its bending lines, owner Dec 2): the Sight
        /// floor's unlit tiles. With `bend`, a tile near a bend (a player or a ripple ring, BendZone) is drawn with its
        /// corners moved with the floor (FloorWarp, so rigid by walls); the rest are plain rectangles.
        void DrawFloorTiles(V2 lo, V2 hi, V2 first, Rgba grid, bool bend, bool glow = false)
        {
            var ink = new Rgba(grid.R, grid.G, grid.B, 1f);
            var off = ink.WithAlpha(Mathf.Min(0.2f, grid.A * 1.6f));
            var sight = glow ? SightFloorGrid() : null;
            float tw = FloorStep / 2f, th = FloorStepY / 2f, halfW = tw / 2f, halfH = th / 2f, g = SightGap / 2f;
            float sx = first.X + Mathf.Floor((lo.X - first.X) / tw) * tw, sy = first.Y + Mathf.Floor((lo.Y - first.Y) / th) * th;
            for (float tx = sx; tx < hi.X; tx += tw)
                for (float ty = sy; ty < hi.Y; ty += th)
                {
                    float cx = tx + halfW, cy = ty + halfH;
                    if (cx < lo.X || cy < lo.Y || cx > hi.X || cy > hi.Y)
                        continue;  // (another area's tile)
                    float x0 = Mathf.Max(lo.X, tx + g), y0 = Mathf.Max(lo.Y, ty + g);
                    float x1 = Mathf.Min(hi.X, tx + tw - g), y1 = Mathf.Min(hi.Y, ty + th - g);
                    if (FloorTileOnHole(cx, cy, Mathf.Min(halfW, halfH)))
                        continue;  // (on a trap or pit)
                    bool warp = bend && NearBend(x0, y0, x1, y1);
                    V2 a = warp ? FloorWarp(x0, y0) : new V2(x0, y0), b = warp ? FloorWarp(x1, y0) : new V2(x1, y0);
                    V2 c = warp ? FloorWarp(x1, y1) : new V2(x1, y1), d = warp ? FloorWarp(x0, y1) : new V2(x0, y1);
                    Quad(a, b, c, d, off);
                    if (!glow)
                        continue;
                    // the slight glow under each player (the Sight floor's light without its core, owner Dec 2)
                    float lit = 0f;
                    Rgba pcol = off;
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
                        Quad(a, b, c, d, ink.Mix(pcol, 0.55f).WithAlpha(lit * 0.16f));
                }
        }

        /// The tiles in lo..hi: each floor square split in four, anchored on the area's grid at `first` (the world's 50 px
        /// squares, or a grid piece's or the core's own: their walls stand on that grid, so a wall's face always falls on a
        /// tile edge). Tiles run on whole under walls; the wall's opaque slab hides them.
        void DrawSightFloor(V2 lo, V2 hi, V2 first, Rgba grid)
        {
            DrawFloorTiles(lo, hi, first, grid, false);
            var sight = SightFloorGrid();
            var ink = new Rgba(grid.R, grid.G, grid.B, 1f);
            var flash = new Rgba(1f, 1f, 1f, 1f).Mix(ink, 0.35f);
            float tw = FloorStep / 2f, th = FloorStepY / 2f, halfW = tw / 2f, halfH = th / 2f, g = SightGap / 2f;
            float sx = first.X + Mathf.Floor((lo.X - first.X) / tw) * tw, sy = first.Y + Mathf.Floor((lo.Y - first.Y) / th) * th;
            for (float tx = sx; tx < hi.X; tx += tw)
                for (float ty = sy; ty < hi.Y; ty += th)
                {
                    float cx = tx + halfW, cy = ty + halfH;
                    if (cx < lo.X || cy < lo.Y || cx > hi.X || cy > hi.Y)
                        continue;  // (another area's tile)
                    float x0 = Mathf.Max(lo.X, tx + g), y0 = Mathf.Max(lo.Y, ty + g);
                    float x1 = Mathf.Min(hi.X, tx + tw - g), y1 = Mathf.Min(hi.Y, ty + th - g);
                    if (FloorTileOnHole(cx, cy, Mathf.Min(halfW, halfH)))
                        continue;  // (on a trap or pit)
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
