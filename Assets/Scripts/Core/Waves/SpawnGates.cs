using System;
using System.Collections.Generic;

namespace Arena
{
    /// Spawn gates (Docs/Spawns.md "Scattered singles", owner Dec 12): on a portal wave each single enemy comes in on its own,
    /// through a small gate at its own spot anywhere on the open floor (at least SpawnRules.SafeDist from every player),
    /// the spot farthest from the last few gates, so a wave's arrivals scatter round the whole arena instead of pouring
    /// out of one place. A gate can't be shot or cancelled: it is only an effect (FxKind.SpawnGate) and a host-side timer;
    /// its enemy steps out when it has opened. Squads and bosses keep their own way in (SpawnPortals.cs, Variety.cs).
    public static class SpawnGates
    {
        public const float OpenTime = 0.7f;       // from the gate appearing to its enemy stepping out
        public const float CloseTime = 0.35f;     // the gate shrinking shut after it
        public const float Gap = 0.3f;            // at least this long between two gates opening
        public const float SurgeGap = 0.15f;      // in a surge (TimedWaves.cs)
        public const float Clearance = 40f;       // a gate's spot keeps this far from walls, pillars and props
        public const int Tries = 14;              // candidate spots per gate
        public const int Recent = 6;              // a new gate keeps away from this many of the last gates
        public const float SpreadCap = 900f;      // past this from every recent gate, any spot is as good (the luck decides)
        public const float Luck = 160f;           // random score on top, so the farthest spot doesn't always win
    }

    public partial class Game
    {
        struct PendingSpawnGate { public EnemyType Type; public V2 Pos; public float T; public float Facing; }

        readonly List<PendingSpawnGate> spawnGates = new List<PendingSpawnGate>();   // host: gates still opening, each with its one enemy
        readonly List<V2> recentSpawnGates = new List<V2>();               // host: where the last few gates opened
        float spawnGateGapT;

        /// Enemies still waiting behind an opening gate (they count toward the wave's Remaining and the alive cap).
        public int SpawnGateCount => spawnGates.Count;

        /// BeginTimedWave (via ResetPortals): a fresh wave's gates.
        void ResetSpawnGates()
        {
            spawnGates.Clear();
            recentSpawnGates.Clear();
            spawnGateGapT = 0f;
        }

        /// TickPortalSpawn: the next single, one at a time, through its own gate.
        void SpawnNextThroughGate(float x)
        {
            if (spawnGateGapT > 0f || spawnQueue.Count == 0)
                return;
            var type = spawnQueue[0];
            spawnQueue.RemoveAt(0);
            singlesSinceSquad++;
            OpenSpawnGate(type);
            spawnGateGapT = TimedWaves.InSurge(x) ? SpawnGates.SurgeGap : SpawnGates.Gap;
        }

        /// Host: a gate for one enemy of this type, at a scattered spot (or at). Also the tests' and preview's way in.
        public V2 OpenSpawnGate(EnemyType type, V2? at = null)
        {
            var d = Defs.Get(type);
            V2 pos = at ?? SpawnGateSpot(d.Radius);
            V2 to = PartyMiddle(ArenaMid) - pos;
            float facing = to.Length > 1f ? to.Angle : 0f;
            spawnGates.Add(new PendingSpawnGate { Type = type, Pos = pos, T = SpawnGates.OpenTime, Facing = facing });
            recentSpawnGates.Add(pos);
            if (recentSpawnGates.Count > SpawnGates.Recent)
                recentSpawnGates.RemoveAt(0);
            float r = Math.Max(22f, d.Radius * 1.5f);
            BroadcastFx(FxKind.SpawnGate, pos, pos + V2.FromAngle(facing) * 100f, d.Color, r, SpawnGates.OpenTime + SpawnGates.CloseTime, Sfx.None);
            return pos;
        }

        /// Where the next gate opens: of a few open-floor spots clear of walls and at least SafeDist from every player, the
        /// one farthest from the recent gates (with a little luck), so the wave scatters round the arena.
        V2 SpawnGateSpot(float radius)
        {
            float c = Math.Max(radius + 8f, SpawnGates.Clearance);
            V2 best = V2.Zero, near = V2.Zero;
            float bestScore = float.MinValue, nearD = -1f;
            bool any = false;
            for (int k = 0; k < SpawnGates.Tries; k++)
            {
                V2 s = RoomsOn ? RandomInRooms(c + 30f, c + 30f) : new V2(Rand(ArenaMin.X + c, ArenaMax.X - c), Rand(ArenaMin.Y + c, ArenaMax.Y - c));
                s = PushOutOfProps(PushOutOfSolids(s, c), c);
                s = RoomsOn ? SnapIntoRooms(s, c) : ClampToArena(s, c);
                if (NearSolid(s, c - 1f) || OnProp(s, c))
                    continue;  // (still in a wall or on a crate: snapped back into its room after the push)
                float pd = NearestPlayerDist(s);
                if (pd > nearD) { nearD = pd; near = s; any = true; }  // (the fallback: the farthest from players)
                if (pd < SpawnRules.SafeDist || RoomsOn && pd > Rooms.SpawnReach)
                    continue;  // (on top of someone, or a straggler on the far side of a big map)
                float spread = SpawnGates.SpreadCap;
                foreach (var g in recentSpawnGates)
                    spread = Math.Min(spread, g.DistanceTo(s));
                float score = spread + Rand(0f, SpawnGates.Luck);
                if (score > bestScore) { bestScore = score; best = s; }
            }
            if (bestScore > float.MinValue)
                return best;
            if (any)
                return near;
            int home;
            return SpawnSpot(radius, true, out home);  // (nowhere open: the old way in)
        }

        /// Is a crate, barrel or other standing prop within pad of this spot?
        bool OnProp(V2 at, float pad)
        {
            foreach (var p in Props.Values)
                if (Solid(p) && p.Hp > 0f && PropCovers(p, at, pad))
                    return true;
            return false;
        }

        /// Host, each tick (TickEnemies): gates count down; an open gate lets its enemy out.
        void TickSpawnGates(float dt)
        {
            spawnGateGapT -= dt;
            for (int i = spawnGates.Count - 1; i >= 0; i--)
            {
                var g = spawnGates[i];
                g.T -= dt;
                if (g.T > 0f)
                {
                    spawnGates[i] = g;
                    continue;
                }
                spawnGates.RemoveAt(i);
                var e = SpawnEnemyAt(g.Type, g.Pos, SpawnPortals.Emerge, 0, RollElite(Defs.Get(g.Type)));
                e.Waypoint = e.Pos + V2.FromAngle(g.Facing) * 40f;
            }
        }
    }
}
