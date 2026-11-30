using System;
using System.Collections.Generic;

namespace Arena
{
    /// Spawn portals (Docs/Spawns.md): a timed wave's single enemies come in bursts, each through a portal that opens where
    /// the burst will come in (an edge, a layout's enemy gate, a spot on the Rooms map), then lets its cargo out one by one.
    /// Shoot a portal closed before it empties and the rest of its burst is cancelled; it drops coins for each one it still
    /// held (the Expanding arena). Now and then a burst opens behind the party (a flank): it takes longer to open and every
    /// player sees a red arrow pointing at it. Surges (TimedWaves.cs) let more portals open at once.
    /// Not on breach waves (the breaches are the way in), boss, zombie or room-by-room waves.
    /// Replicated through the enemy snapshot: Phase (below) and Facing (the way it lets enemies out); the cargo is host only.
    public static class SpawnPortals
    {
        public static bool Enabled = true;
        public const float Appear = 0.3f;         // the portal's own spawn-in
        public const float OpenTime = 1f;          // from appearing to the first enemy out
        public const float FlankOpenTime = 1.6f;   // a flank portal gives you longer to turn round
        public const float EmitEvery = 0.35f;      // one enemy out every this many seconds
        public const float CloseTime = 0.45f;      // empty: it shrinks shut (no reward)
        public const float Emerge = 0.3f;          // an enemy's spawn-in as it steps out
        public const int FlankFrom = 3;            // flanks from this wave
        public const int FlankOdds = 4;            // one burst in this many is a flank (never the wave's first)
        public const int OpenMax = 2, SurgeOpenMax = 3;  // portals open at once (during a surge)
        public const int SealGold = 2;             // gold per enemy still inside when it is shot closed (Expanding arena coins)
        public const int SealScore = 5;            // score per enemy still inside
        public const float SealFx = 0.6f;          // the sealed flash's length (SpawnPortalLook.cs)
        public const float Quiet = 4f;             // with nothing open this long, a part burst comes anyway (no dead air in a lull)
        public const float Clearance = 60f;        // a portal's spot keeps this far from walls, pillars, props and the arena edge (its ring is ~46 px across)

        // Enemy.Phase of a portal (sent in the snapshot).
        public const byte Opening = 0, Emitting = 1, FlankOpening = 2, FlankEmitting = 3, Closing = 4, SquadOpening = 5, SquadEmitting = 6;

        public static bool IsFlank(byte phase) => phase == FlankOpening || phase == FlankEmitting;
        public static bool IsSquad(byte phase) => phase == SquadOpening || phase == SquadEmitting;
        public static bool IsOpening(byte phase) => phase == Opening || phase == FlankOpening || phase == SquadOpening;

        // A squad's portal (a Line squad on a portal wave): bigger, orange, opens over the squad's spawn-in, lets it out fast.
        public const float SquadOpenTime = SpawnRules.SquadSpawnIn;  // (its warning's length)
        public const float SquadEmitEvery = 0.2f;
        public const float SquadScale = 1.3f;  // its size against a burst's portal

        /// How long a portal in this phase takes to open.
        public static float OpenTimeOf(byte phase) => IsFlank(phase) ? FlankOpenTime : IsSquad(phase) ? SquadOpenTime : OpenTime;

        /// Enemies a burst carries: 3 on wave 1, one more every 4 waves, up to 8 (±1).
        public static int BurstSize(int wave) => Math.Min(8, 3 + Math.Max(0, wave - 1) / 4);
    }

    public partial class Game
    {
        readonly Dictionary<int, List<EnemyType>> portalCargo = new Dictionary<int, List<EnemyType>>();
        readonly Dictionary<int, int[]> portalSquad = new Dictionary<int, int[]>();  // host: a squad portal's squad id, the next member's slot and the slot step
        readonly List<Enemy> scratchPortals = new List<Enemy>();
        int portalsThisWave, nextBurst;
        float lastBurstAt;

        bool PortalsOn => SpawnPortals.Enabled && timedWave && !BreachesOn;

        /// Enemies still inside the open portals (they count toward the wave's Remaining and the alive cap).
        public int PortalCargoCount()
        {
            int n = 0;
            foreach (var c in portalCargo.Values)
                n += c.Count;
            return n;
        }

        int PortalsOpen()
        {
            int n = 0;
            foreach (var e in Enemies.Values)
                if (e.Type == EnemyType.SpawnPortal && e.Phase != SpawnPortals.Closing)
                    n++;
            return n;
        }

        /// BeginTimedWave: a fresh wave's bursts.
        void ResetPortals()
        {
            portalCargo.Clear();
            portalSquad.Clear();
            portalsThisWave = 0;
            lastBurstAt = -SpawnPortals.Quiet;  // (the first burst opens as the wave starts)
            if (PortalsOn)
                nextBurst = RollBurst();  // (only then: other waves keep the rng's sequence as it was)
        }

        int RollBurst() => Math.Max(2, SpawnPortals.BurstSize(Wave) + rng.Next(3) - 1);

        /// TickTimedSpawn: debt is how many enemies the arrival curve says should be out by now and aren't; room is how many
        /// more fit under the alive cap.
        void TickPortalSpawn(int debt, int room, float x)
        {
            if (debt <= 0 || room <= 0)
                return;
            if (SpawnNextSquad())
                return;  // a squad keeps its own formation (Variety.cs)
            if (spawnQueue.Count == 0)
                return;
            var first = spawnQueue[0];
            if (Defs.Get(first).IsBoss)
            {
                SpawnNextSingle();
                return;
            }
            int open = PortalsOpen();
            if (open >= (TimedWaves.InSurge(x) ? SpawnPortals.SurgeOpenMax : SpawnPortals.OpenMax))
                return;
            int size = Math.Min(Math.Min(nextBurst, room), spawnQueue.Count);
            bool quiet = open == 0 && timedClock - lastBurstAt >= SpawnPortals.Quiet;
            if (debt < size && x < 1f && !quiet)
                return;  // wait until a whole burst is due
            if (quiet && portalsThisWave > 0)
                size = Math.Min(size, Math.Max(debt, 2));
            var cargo = new List<EnemyType>();
            while (cargo.Count < size && spawnQueue.Count > 0 && !Defs.Get(spawnQueue[0]).IsBoss)
            {
                cargo.Add(spawnQueue[0]);
                spawnQueue.RemoveAt(0);
            }
            singlesSinceSquad += cargo.Count;
            bool flank = Wave >= SpawnPortals.FlankFrom && portalsThisWave > 0 && rng.Next(SpawnPortals.FlankOdds) == 0;
            OpenPortal(cargo, flank);
            lastBurstAt = timedClock;
            nextBurst = RollBurst();
        }

        /// Host: a portal with this cargo. Also the preview's and tests' way in.
        public Enemy OpenPortal(List<EnemyType> cargo, bool flank, V2? at = null)
        {
            float r = Defs.Get(EnemyType.SpawnPortal).Radius;
            V2 pos = at ?? (flank ? FlankSpot(r) : PortalSpot(r));
            var e = SpawnEnemyAt(EnemyType.SpawnPortal, pos, SpawnPortals.Appear, -1);  // (parent -1: no core carrier, no parent)
            e.Phase = flank ? SpawnPortals.FlankOpening : SpawnPortals.Opening;
            e.PhaseT = flank ? SpawnPortals.FlankOpenTime : SpawnPortals.OpenTime;
            V2 to = PartyMiddle(ArenaMid) - e.Pos;
            e.Facing = to.Length > 1f ? to.Angle : 0f;
            portalCargo[e.Id] = cargo;
            portalsThisWave++;
            BroadcastFx(FxKind.Ring, e.Pos, e.Def.Color, e.Radius * 2.2f, 0.5f, Sfx.Summon);
            return e;
        }

        /// Host (SpawnSquadAt): a Line squad on a portal wave comes in through its own portal at its base spot: bigger and
        /// orange, it opens over the squad's warning and lets the members out in quick succession. Seal it and the members
        /// still inside never come (paid out like a burst's). A Pincer squad splits between two of them on opposite sides of
        /// the party, its members dealt out in turn (OpenPincerPortals).
        void OpenSquadPortal(SquadDef s, int squadId, V2 basePos)
        {
            squadForms[squadId] = s.Form;
            if (s.Form == SquadForm.Pincer)
            {
                OpenPincerPortals(s, squadId, basePos);
                return;
            }
            OpenSquadPortalAt(SquadSpot(basePos), new List<EnemyType>(s.Members), squadId, 0, 1);
            DoLog("squad: " + s.Name + " (portal)");
        }

        /// A Pincer squad: one portal at its base spot, one across the party from it; members 0, 2, 4... through the first,
        /// 1, 3, 5... through the second (so Dusk and Dawn's two Mourners lead a side each).
        void OpenPincerPortals(SquadDef s, int squadId, V2 basePos)
        {
            V2 a = SquadSpot(basePos);
            V2 b = OppositeSpot(a);
            var ca = new List<EnemyType>();
            var cb = new List<EnemyType>();
            for (int i = 0; i < s.Members.Length; i++)
                (i % 2 == 0 ? ca : cb).Add(s.Members[i]);
            OpenSquadPortalAt(a, ca, squadId, 0, 2);
            OpenSquadPortalAt(b, cb, squadId, 1, 2);
            DoLog("squad: " + s.Name + " (two portals)");
        }

        /// A squad portal's spot near pos: clear of walls and players, else a portal spot anywhere.
        V2 SquadSpot(V2 pos)
        {
            pos = ClearOfWalls(pos);
            return PortalFits(pos) && ClearOfPlayers(pos) ? pos : PortalSpot(Defs.Get(EnemyType.SpawnPortal).Radius);
        }

        /// Of a few portal spots, the one most across the party from a (a pincer's second side).
        V2 OppositeSpot(V2 a)
        {
            V2 mid = PartyMiddle(ArenaMid), away = mid - a;
            away = away.Length > 1f ? away.Normalized() : new V2(1f, 0f);
            V2 best = a;
            float bestScore = float.MinValue;
            for (int k = 0; k < 16; k++)
            {
                int home;
                V2 c = ClearOfWalls(SpawnSpot(SpawnPortals.Clearance, true, out home));
                V2 d = c - mid;
                float score = (d.Length > 1f ? d.Normalized().Dot(away) : 0f) - (ClearOfPlayers(c) ? 0f : 2f) - (PortalFits(c) ? 0f : 5f);
                if (score > bestScore) { bestScore = score; best = c; }
            }
            return best;
        }

        /// One squad portal with this cargo; its members take slots first, first + step, ... in their squad.
        Enemy OpenSquadPortalAt(V2 pos, List<EnemyType> cargo, int squadId, int firstSlot, int slotStep)
        {
            var e = SpawnEnemyAt(EnemyType.SpawnPortal, pos, SpawnPortals.Appear, -1);
            e.Radius *= SpawnPortals.SquadScale;
            e.Phase = SpawnPortals.SquadOpening;
            e.PhaseT = SpawnPortals.SquadOpenTime;
            V2 to = PartyMiddle(ArenaMid) - e.Pos;
            e.Facing = to.Length > 1f ? to.Angle : 0f;
            portalCargo[e.Id] = cargo;
            portalSquad[e.Id] = new[] { squadId, firstSlot, slotStep };
            portalsThisWave++;
            // The squad's warning round it (and its off-screen arrow: OffscreenMarkers.cs).
            BroadcastFx(FxKind.SquadWarn, e.Pos, e.Pos + V2.FromAngle(e.Facing) * 100f, SquadWarnColor, e.Radius * 2.4f, SpawnPortals.Appear + SpawnPortals.SquadOpenTime, Sfx.Summon);
            return e;
        }

        /// The middle of the living players (or fallback when nobody is up).
        V2 PartyMiddle(V2 fallback)
        {
            V2 sum = V2.Zero;
            int n = 0;
            foreach (var p in Players.Values)
                if (!p.Downed)
                {
                    sum += p.Pos;
                    n++;
                }
            return n > 0 ? sum / n : fallback;
        }

        /// A portal never opens within SpawnRules.SafeDist of a player, downed ones too (SpawnRules.cs).
        bool ClearOfPlayers(V2 pos) => NearestPlayerDist(pos) >= SpawnRules.SafeDist;

        /// Where a burst's portal opens: a spot its ring fits, clear of players; in a surge, the one most on that surge's
        /// front (SpawnRules.cs), so a surge comes from one side (two from wave 10) instead of everywhere at once.
        V2 PortalSpot(float r)
        {
            int home;
            float c = Math.Max(r, SpawnPortals.Clearance);
            V2? front = NextFront();
            V2 fallback = V2.Zero, best = V2.Zero;
            bool haveFit = false, haveBest = false;
            float bestScore = float.MinValue;
            for (int k = 0; k < 16; k++)
            {
                V2 pos = ClearOfWalls(SpawnSpot(c, true, out home));
                if (k == 0)
                    fallback = pos;
                if (!PortalFits(pos))
                    continue;  // (a gap too narrow for its ring: try another spot)
                if (ClearOfPlayers(pos))
                {
                    if (!front.HasValue)
                        return pos;
                    float score = FrontScore(pos, front.Value);
                    if (score > bestScore) { bestScore = score; best = pos; haveBest = true; }
                    if (score > 0.85f || k >= 11)
                        break;  // (on the front, or enough tries)
                    continue;
                }
                if (!haveFit)
                {
                    fallback = pos;
                    haveFit = true;
                }
            }
            return haveBest ? best : fallback;
        }

        /// No wall or pillar inside a portal's ring here.
        bool PortalFits(V2 pos) => !NearSolid(pos, SpawnPortals.Clearance - 1f);

        /// A portal's spot moved out of walls, pillars and props far enough that its whole ring shows (Clearance).
        V2 ClearOfWalls(V2 pos)
        {
            float c = SpawnPortals.Clearance;
            for (int k = 0; k < 3; k++)
                pos = PushOutOfProps(PushOutOfSolids(pos, c), c);
            return RoomsOn ? SnapIntoRooms(pos, c) : ClampToArena(pos, c);  // (a spot pushed through a room's wall comes back inside)
        }

        /// A spot behind the party: of a few candidate spawn spots, the one most opposite the way the players are aiming.
        V2 FlankSpot(float r)
        {
            V2 mid = PartyMiddle(ArenaMid), aim = V2.Zero;
            foreach (var p in Players.Values)
                if (!p.Downed)
                    aim += V2.FromAngle(p.Aim);
            if (aim.Length < 0.3f)
                return PortalSpot(r);  // (the party is aiming every which way: no "behind")
            V2 back = -aim.Normalized();
            V2 best = V2.Zero;
            float bestScore = float.MinValue;
            for (int k = 0; k < 20; k++)
            {
                int home;
                V2 s = ClearOfWalls(SpawnSpot(Math.Max(r, SpawnPortals.Clearance), true, out home));
                float score = (s - mid).Normalized().Dot(back) - (ClearOfPlayers(s) ? 0f : 2f) - (PortalFits(s) ? 0f : 5f);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = s;
                }
            }
            return best;
        }

        /// Host, each tick (TickEnemies): portals open, let their cargo out and close. A frozen or caged portal holds.
        bool portalSurge;  // TickTimedSpawn: the wave is in a surge right now

        void TickPortals(float dt)
        {
            var list = scratchPortals;
            list.Clear();
            foreach (var e in Enemies.Values)
                if (e.Type == EnemyType.SpawnPortal)
                    list.Add(e);
            foreach (var e in list)
            {
                e.Winding = portalSurge && e.Phase != SpawnPortals.Closing;  // a portal's Winding = a surge is on (replicated; its look speeds up)
                if (e.Hp <= 0f || e.SpawnT > 0f || e.FrozenT > 0f || e.CageT > 0f || e.GraspT > 0f)
                    continue;
                List<EnemyType> cargo;
                if (!portalCargo.TryGetValue(e.Id, out cargo))
                    portalCargo[e.Id] = cargo = new List<EnemyType>();
                e.PhaseT -= dt;
                if (e.PhaseT > 0f)
                    continue;
                bool flank = SpawnPortals.IsFlank(e.Phase);
                switch (e.Phase)
                {
                    case SpawnPortals.Opening:
                    case SpawnPortals.FlankOpening:
                    case SpawnPortals.SquadOpening:
                        e.Phase = flank ? SpawnPortals.FlankEmitting : SpawnPortals.IsSquad(e.Phase) ? SpawnPortals.SquadEmitting : SpawnPortals.Emitting;
                        e.PhaseT = 0f;
                        break;
                    case SpawnPortals.Emitting:
                    case SpawnPortals.FlankEmitting:
                    case SpawnPortals.SquadEmitting:
                        if (cargo.Count > 0)
                        {
                            var m = EmitFromPortal(e, cargo[0]);
                            cargo.RemoveAt(0);
                            int[] sq;
                            if (portalSquad.TryGetValue(e.Id, out sq))
                            {
                                m.SquadId = sq[0];  // (a squad's member: it keeps with its squad, Variety.cs)
                                m.SquadSlot = sq[1];
                                sq[1] += sq[2];
                            }
                            e.PhaseT = SpawnPortals.IsSquad(e.Phase) ? SpawnPortals.SquadEmitEvery : SpawnPortals.EmitEvery;
                        }
                        else
                        {
                            e.Phase = SpawnPortals.Closing;
                            e.PhaseT = SpawnPortals.CloseTime;
                        }
                        break;
                    case SpawnPortals.Closing:
                        portalCargo.Remove(e.Id);
                        portalSquad.Remove(e.Id);
                        Enemies.Remove(e.Id);  // shut: no kill, no reward
                        break;
                }
            }
            if (portalCargo.Count > list.Count)  // a portal taken out some other way: its cargo goes with it
            {
                var gone = new List<int>();
                foreach (int id in portalCargo.Keys)
                    if (!Enemies.ContainsKey(id))
                        gone.Add(id);
                foreach (int id in gone)
                {
                    portalCargo.Remove(id);
                    portalSquad.Remove(id);
                }
            }
        }

        Enemy EmitFromPortal(Enemy portal, EnemyType type)
        {
            var d = Defs.Get(type);
            V2 fwd = V2.FromAngle(portal.Facing);
            V2 pos = portal.Pos + fwd * (portal.Radius * 0.6f) + fwd.Orthogonal() * Rand(-portal.Radius * 0.5f, portal.Radius * 0.5f);
            spawnHome = portal.Home;
            var e = SpawnEnemyAt(type, pos, SpawnPortals.Emerge, 0, RollElite(d));
            spawnHome = -1;
            e.Waypoint = e.Pos + fwd * 40f;
            return e;
        }

        /// Combat.cs, a portal shot closed: the rest of its burst is cancelled, and it pays out for each one.
        void PortalSealed(Enemy e)
        {
            if (e.Type != EnemyType.SpawnPortal)
                return;
            List<EnemyType> cargo;
            int n = portalCargo.TryGetValue(e.Id, out cargo) ? cargo.Count : 0;
            portalCargo.Remove(e.Id);
            portalSquad.Remove(e.Id);
            BroadcastFx(FxKind.PortalSeal, e.Pos, SpawnPortals.IsFlank(e.Phase) ? new Rgba(1f, 0.25f, 0.3f) : SpawnPortals.IsSquad(e.Phase) ? SquadWarnColor : new Rgba(0.78f, 0.35f, 1f), e.Radius, SpawnPortals.SealFx, Sfx.None);
            if (n <= 0)
                return;
            Score += n * SpawnPortals.SealScore;
            if (ExpandingOn)
                DropGold(e.Pos, n * SpawnPortals.SealGold);
            BroadcastFx(FxKind.Ring, e.Pos, new Rgba(1f, 0.85f, 0.35f), e.Radius * 3f, 0.5f, Sfx.PickupBig);
        }

        /// Coins scattered round pos, gold in all (a coin per 5, then ones; at most 10 coins).
        void DropGold(V2 pos, int gold)
        {
            foreach (int owner in LootOwners())  // (a full copy each: Coins.cs)
            {
                int left = gold, n = 0;
                while (left > 0 && n++ < 10)
                {
                    int v = left >= 5 ? 5 : 1;
                    left -= v;
                    AddCoin(owner, v, false, pos, 10f, 24f);
                }
            }
        }
    }
}
