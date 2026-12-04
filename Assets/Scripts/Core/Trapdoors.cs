using System;
using System.Collections.Generic;

namespace Arena
{
    /// Trapdoors (owner Dec 3, a first mockup): a room trap (`TrapKind.Trapdoor`) that is two by two of a grid cell's floor squares, its
    /// edges on the floor grid's own lines, so it nearly hides in the floor. A cell layout places it by hand (the Cell Editor's TRAPDOOR,
    /// a set trap: `CellLayout.SetTraps`; the old roll at trap slots is gone since Dec 4, Docs/CleanSlate.md). A player whose middle steps onto one (not dashing, not a bot) drops through:
    /// held on it `Drop` s (the leaves swing open), then lands in the trapdoor room, a one-cell grid room far off the map (`RoomMin`),
    /// where a challenge will go. For now it is empty: walk into the portal in its corner (`PortalAt`) to come back up beside the
    /// trapdoor you fell through. Your own game moves you (as pits do); the room is a pocket outside the world, like a Data Gate's
    /// (`InRoom`: kept in by `ClampToArena`, its shots kept by `TickBullets`, no enemy targets you down there). Look: Game/TrapdoorLook.cs.
    public static class Trapdoors
    {
        public const float Half = 50f;        // half a side in a cell's design frame (two floor squares a side; RoomTraps.Tile)
        public const float FxDur = 0.9f;      // the fall's look (FxKind.PitFall with Color.A 0.9: Game/PitLook.cs)
        public const float Drop = 0.55f;      // held on the open trapdoor before landing below
        public const float Edge = 6f;         // your middle must be this far inside its edge to fall
        public const float PortalR = 42f;     // the way out (Rooms.PortalR)
        public const float PortalIn = 120f;   // the portal's middle from the room's corner walls

        /// The trapdoor room: one grid cell on the lattice, far up and left of any map (the Expanding map grows a few cells from the core).
        public static readonly V2 RoomMin = new V2(Expansion.GridX0 - 30 * Expansion.GridCell, Expansion.GridY0 - 30 * Expansion.GridCell);
        public static readonly V2 RoomMax = RoomMin + new V2(Expansion.GridCell, Expansion.GridCell);
        public static V2 RoomMid => (RoomMin + RoomMax) * 0.5f;
        /// Its floor inside the walls (they stand on the lattice lines, CellLayouts.Inset thick on this side).
        public static V2 FloorMin => RoomMin + new V2(CellLayouts.Inset, CellLayouts.Inset);
        public static V2 FloorMax => RoomMax - new V2(CellLayouts.Inset, CellLayouts.Inset);
        /// Where you land, and the portal out (the far corner from where you came in: top right).
        public static V2 Landing => RoomMid + new V2(-110f, 110f);
        public static V2 PortalAt => new V2(FloorMax.X - PortalIn, FloorMin.Y + PortalIn);

        const float Pad = 200f;  // (past its walls a spot still counts as the room's, and is pulled in)
        public static bool InRoom(V2 p) => p.X > RoomMin.X - Pad && p.X < RoomMax.X + Pad && p.Y > RoomMin.Y - Pad && p.Y < RoomMax.Y + Pad;
        public static V2 ClampIn(V2 p, float r) => p.Clamp(FloorMin + new V2(r, r), FloorMax - new V2(r, r));
    }

    public partial class Game
    {
        /// Your own game: seconds left dropping through a trapdoor (held on it, controls held), the trapdoor, and where you come back up.
        public float TrapdoorFallT;
        V2 trapdoorAt, trapdoorBack;
        public int TrapdoorFalls, TrapdoorExits;  // counters (tests)

        public static bool InTrapdoorRoom(V2 p) => Trapdoors.InRoom(p);

        /// The trapdoor whose square holds p (inset by `edge`), as an index into RoomTrapList, or -1.
        public int TrapdoorAt(V2 p, float edge = Trapdoors.Edge)
        {
            if (!RoomsOn)
                return -1;
            var traps = RoomTrapList;
            for (int i = 0; i < traps.Count; i++)
                if (traps[i].Kind == TrapKind.Trapdoor && RoomTraps.InRect(traps[i].Pos, p, traps[i].HalfX - edge, traps[i].HalfY - edge))
                    return i;
            return -1;
        }

        /// Where someone who fell through the trapdoor at `c` (half sides hx, hy) comes back up: off the side nearest `from`, clear of walls.
        V2 TrapdoorRim(V2 c, float hx, float hy, V2 from, float r)
        {
            V2 d = from - c;
            float gap = r + 14f;
            V2 at = Math.Abs(d.X) / hx >= Math.Abs(d.Y) / hy
                ? new V2(c.X + (d.X >= 0f ? hx + gap : -hx - gap), c.Y + Math.Max(-hy, Math.Min(hy, d.Y)))
                : new V2(c.X + Math.Max(-hx, Math.Min(hx, d.X)), c.Y + (d.Y >= 0f ? hy + gap : -hy - gap));
            return PushOutOfSolids(at, r);
        }

        /// Your own game, after your step (LocalControl, beside PitLocal): onto a trapdoor and down into the trapdoor room; in the room,
        /// into the portal and back up beside the trapdoor.
        void TrapdoorLocal(Player me, V2 before, float dt)
        {
            if (TrapdoorFallT > 0f)
            {
                TrapdoorFallT -= dt;
                if (me.Downed)
                {
                    TrapdoorFallT = 0f;  // (downed on the way: you stay up here)
                    return;
                }
                me.Pos = trapdoorAt;
                DashT = 0f;
                knockLeft = 0f;
                shoveT = 0f;
                if (TrapdoorFallT <= 0f)
                {
                    TrapdoorFallT = 0f;
                    me.Pos = Trapdoors.Landing;
                    TrapdoorFalls++;
                }
                return;
            }
            if (InTrapdoorRoom(me.Pos))
            {
                me.Pos = Trapdoors.ClampIn(me.Pos, me.Def.HitR);
                if (me.Pos.CloserThan(Trapdoors.PortalAt, Trapdoors.PortalR))
                {
                    me.Pos = trapdoorBack.IsZero ? PushOutOfSolids(new V2(Width / 2f, Height / 2f), me.Def.HitR) : trapdoorBack;
                    DashT = 0f;
                    TrapdoorExits++;
                }
                return;
            }
            if (me.Downed || DashT > 0f || Bot && BotLevel != BotSkill.Off || PitFallT > 0f)
                return;
            int i = TrapdoorAt(me.Pos);
            if (i < 0)
                return;
            var t = RoomTrapList[i];
            trapdoorAt = t.Pos;
            trapdoorBack = TrapdoorRim(t.Pos, t.HalfX, t.HalfY, before, me.Def.HitR);
            TrapdoorFallT = Trapdoors.Drop;
            me.Pos = t.Pos;
            DashT = 0f;
            knockLeft = 0f;
            shoveT = 0f;
            var col = me.Def.Color;
            AddFx(FxKind.PitFall, t.Pos, Trapdoors.Landing, new Rgba(col.R, col.G, col.B, 0.9f), me.Def.HitR, Trapdoors.FxDur);  // (your body shrinks into the dark; you rise where you land: A 0.9, PitLook.cs)
        }

        void AddFx(FxKind kind, V2 pos, V2 pos2, Rgba color, float radius, float dur)
        {
            AddFx(kind, pos, color, radius, dur);
            Effects[Effects.Count - 1].Pos2 = pos2;
        }
    }
}
