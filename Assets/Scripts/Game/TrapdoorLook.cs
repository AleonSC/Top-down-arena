using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Trapdoors (Core/Trapdoors.cs). Shut, one nearly hides in the floor: two by two of the floor's own squares, a shade darker, its
    /// edges and middle seam a thin dark gap under the grid's lines, a small hinge at each side. When a body stands on it the two leaves
    /// swing down from their hinges onto a black shaft (the floor's lines running down it, as a pit's do), and swing shut after.
    /// In the 3D view that shaft is a pit's, with the floor still on the leaves, and your own body falls (Views/Models/TrapModels.cs, Views/ThreeD/ThreeDFalls.cs).
    /// The trapdoor room below: a one-cell grid room off the map (dark round it, the cell's floor grid, slate walls) with the portal
    /// out in its corner. Your fall is FxKind.PitFall's look (PitLook.cs): your body shrinks into the dark, you rise where you land.
    public partial class ArenaApp
    {
        static readonly Rgba TrapdoorGap = new Rgba(0f, 0f, 0.01f), TrapdoorLeaf = new Rgba(0.07f, 0.085f, 0.12f), TrapdoorExit = new Rgba(0.35f, 0.95f, 0.85f);
        readonly Dictionary<long, float> trapdoorOpen = new Dictionary<long, float>();  // each trapdoor's swing (0 shut, 1 open), by place
        float trapdoorDrawnAt, trapdoorDt;
        bool floorApart;  // the room below's floor: laid after the map's own slabs are down (DrawFloorGrid)

        bool MeInTrapdoorRoom => game.Me != null && Game.InTrapdoorRoom(game.Me.Pos);

        static long TrapdoorKey(V2 c) => ((long)(int)c.X << 32) ^ (uint)(int)c.Y;

        /// How far open the trapdoor at c is this frame: open while a body stands on it, swinging shut after.
        float TrapdoorSwing(RoomTrap tr)
        {
            long key = TrapdoorKey(tr.Pos);
            trapdoorOpen.TryGetValue(key, out float k);
            bool on = false;
            foreach (var p in game.Players.Values)
                on |= !p.Downed && RoomTraps.InRect(tr.Pos, p.Disp, tr.HalfX - Trapdoors.Edge, tr.HalfY - Trapdoors.Edge);
            on |= game.TrapdoorFallT > 0f && game.Me != null && RoomTraps.InRect(tr.Pos, game.Me.Pos, tr.HalfX, tr.HalfY);
            k = on ? Mathf.Min(1f, k + trapdoorDt * 7f) : Mathf.Max(0f, k - trapdoorDt * 1.6f);
            if (PreviewTrapdoorOpen >= 0f)
                k = PreviewTrapdoorOpen;
            trapdoorOpen[key] = k;
            return k;
        }

        /// Dev (previews): every trapdoor drawn this far open (-1: as played).
        public static float PreviewTrapdoorOpen = -1f;

        void DrawTrapdoor(RoomTrap tr, float t)
        {
            V2 c = tr.Pos;
            float hx = tr.HalfX, hy = tr.HalfY, x0 = c.X - hx, y0 = c.Y - hy, x1 = c.X + hx, y1 = c.Y + hy;
            float open = TrapdoorSwing(tr);
            if (open <= 0.001f)
            {
                WFill(x0, y0, x1, y1, TrapdoorGap.WithAlpha(0.05f));  // (a shade darker than the floor round it; bending with it, as the floor does)
                WRect(x0, y0, x1, y1, 2.2f, TrapdoorGap.WithAlpha(0.5f), false);  // the gap round it
                WLine(new V2(c.X, y0 + 1f), new V2(c.X, y1 - 1f), 1.8f, TrapdoorGap.WithAlpha(0.42f), false);  // the seam between the leaves
                for (int s = -1; s <= 1; s += 2)  // a hinge on each outer edge, two knuckles each
                    for (int k = -1; k <= 1; k += 2)
                    {
                        V2 h = TW(new V2(c.X + s * (hx - 3f), c.Y + k * hy * 0.5f));
                        FillRect(h.X - 2f, h.Y - 6f, 4f, 12f, RoomTrapSteel.WithAlpha(0.08f));
                    }
                return;
            }
            if (PvTrapdoorOpen(c, hx, hy, open, t))  // the 3D view: a real hole (Views/Models/TrapModels.cs)
                return;
            // Open: the shaft, the floor's lines running down it, the two leaves swung down from their hinges (narrower as they drop).
            FillRect(x0, y0, 2f * hx, 2f * hy, PitVoid);
            float sq = game.FloorGridAt(c, out V2 go);
            for (float x = go.X + Mathf.Ceil((x0 - go.X) / sq - 0.001f) * sq; x <= x1 + 0.5f; x += sq)
            {
                PitShaftLine(c, new V2(x, y0), 0.2f);
                PitShaftLine(c, new V2(x, y1), 0.2f);
            }
            for (float y = go.Y + Mathf.Ceil((y0 - go.Y) / sq - 0.001f) * sq; y <= y1 + 0.5f; y += sq)
            {
                PitShaftLine(c, new V2(x0, y), 0.2f);
                PitShaftLine(c, new V2(x1, y), 0.2f);
            }
            FillRect(c.X - hx * 0.4f, c.Y - hy * 0.4f, hx * 0.8f, hy * 0.8f, PitVoid.WithAlpha(0.6f));
            float w = hx * Mathf.Cos(open * Mathf.PI * 0.5f * 0.92f);  // (each leaf's width seen from above)
            float shade = 1f - 0.55f * open;
            var leaf = new Rgba(TrapdoorLeaf.R * shade, TrapdoorLeaf.G * shade, TrapdoorLeaf.B * shade, 1f);
            FillRect(x0, y0, w, 2f * hy, leaf);
            FillRect(x1 - w, y0, w, 2f * hy, leaf);
            OutlineRect(x0, y0, w, 2f * hy, 1.2f, RoomTrapSteel.WithAlpha(0.25f));
            OutlineRect(x1 - w, y0, w, 2f * hy, 1.2f, RoomTrapSteel.WithAlpha(0.25f));
            OutlineRect(x0, y0, 2f * hx, 2f * hy, 2f, PitGold.WithAlpha(0.5f * open));  // the lip
        }

        /// The trapdoor room (only when the camera is near it): the dark round it, the cell's grid floor, its four walls, the portal out.
        void DrawTrapdoorRoom(Rgba grid)
        {
            trapdoorDt = Mathf.Clamp(Time.unscaledTime - trapdoorDrawnAt, 0f, 0.1f);  // (this frame's step for the trapdoors' swing, DrawRoomTraps)
            trapdoorDrawnAt = Time.unscaledTime;
            V2 lo = Trapdoors.RoomMin, hi = Trapdoors.RoomMax;
            WallView();
            if (!WallSeen(lo.X - 900f, lo.Y - 900f, hi.X + 900f, hi.Y + 900f))
                return;
            if (pvView && (new V2(pvCam.x, pvCam.y) - Trapdoors.RoomMid).Length > 4000f)  // (a camera view: WallView has no edges there, and the room was drawn every frame, far past the haze)
                return;
            FillRect(lo.X - 2400f, lo.Y - 2400f, hi.X - lo.X + 4800f, hi.Y - lo.Y + 4800f, new Rgba(0.015f, 0.018f, 0.03f));  // (past the edge of any view)
            FillRect(lo.X, lo.Y, hi.X - lo.X, hi.Y - lo.Y, new Rgba(0.05f, 0.06f, 0.09f));
            floorApart = true;
            DrawCellFloors(new[] { lo }, grid);
            floorApart = false;
            float i = CellLayouts.Inset;
            DrawSolid(World.Box(lo.X - i, lo.Y - i, hi.X + i, lo.Y + i), 0f, false, 1f);
            DrawSolid(World.Box(lo.X - i, hi.Y - i, hi.X + i, hi.Y + i), 0f, false, 1f);
            DrawSolid(World.Box(lo.X - i, lo.Y + i, lo.X + i, hi.Y - i), 0f, false, 1f);
            DrawSolid(World.Box(hi.X - i, lo.Y + i, hi.X + i, hi.Y - i), 0f, false, 1f);
            V2 at = Trapdoors.PortalAt;
            DrawPortal(at, (Trapdoors.RoomMid - at).Normalized(), TrapdoorExit, 1f, 0f);
            float bob = 3f * Mathf.Sin(game.AnimT * 3f);
            for (int k = 0; k < 3; k++)  // chevrons up toward it: the way out
            {
                float y = at.Y + Trapdoors.PortalR + 30f + k * 14f + bob;
                var cc = TrapdoorExit.WithAlpha(0.7f - k * 0.2f);
                Line(new V2(at.X - 9f, y + 6f), new V2(at.X, y), 2.5f, cc);
                Line(new V2(at.X, y), new V2(at.X + 9f, y + 6f), 2.5f, cc);
            }
        }
    }
}
