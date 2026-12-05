using System;
using System.Collections.Generic;

namespace Arena
{
    /// The mini-boss room of the Expanding arena (Docs/FloatingRooms.md step 3; RoomKind.Gatekeeper, kept for saves): a floating room that opens once a built room
    /// touches it. Its foe is its faction's mini-boss (ExpansionRoom.Mini, FactionMinis.cs; the Gatekeeper is the Data Gates' only).
    /// Once it is open, the first player to walk in starts the duel, during a regular wave or between waves (not just before a boss,
    /// whose beam would pull you out): the mini-boss wakes in the middle and the room locks behind whoever is inside (you can't leave
    /// until it falls). A duel begun between waves doesn't hold up the next wave: it carries on into it. Beating it gives everyone the vault's prize pick and the room becomes
    /// an ordinary combat room. An unbeaten duel ends with the wave: the mini-boss goes, anyone inside is let out, and it waits for the
    /// next wave. The duel needs no extra sync: the mini-boss is an enemy everyone already sees, and the room's lock is read from it.
    public partial class Game
    {
        /// An unsealed mini-boss room of the Expanding map.
        bool IsDuelRoom(int area)
        {
            if (!ExpandingOn || !RoomsOn)
                return false;
            var areas = CurrentWorld.Areas;
            return area > 0 && area < areas.Length && areas[area].Kind == Arena.RoomKind.Gatekeeper && !areas[area].Sealed;
        }

        /// The mini-boss fighting in this room right now (null: no duel).
        Enemy DuelBoss(int area)
        {
            if (!IsDuelRoom(area))
                return null;
            var a = CurrentWorld.Areas[area];
            foreach (var e in Enemies.Values)
                if (FactionMinis.Duels(e.Type) && e.Hp > 0f && a.Contains(e.Disp, 40f))
                    return e;
            return null;
        }

        /// One a duel's mini-boss called in (the Riot Captain's Taser Guards): it fights in the locked room with it.
        bool IsDuelAdd(Enemy e)
        {
            if (e.ParentId == 0)
                return false;
            foreach (var id in duelBoss.Values)
                if (id == e.ParentId)
                    return true;
            return false;
        }

        /// The mini-boss a room of the Expanding map holds: its own, or (an old save's room) the next boss's faction's.
        EnemyType DuelFoeOf(int area)
        {
            int i = area - 1;
            var t = i >= 0 && i < Expanded.Count ? (EnemyType)Expanded[i].Mini : default(EnemyType);
            return FactionMinis.Is(t) ? t : MiniBossNow();
        }

        /// Between waves, may a mini-boss wake now? Not before a boss (everyone is beamed into the hub for it, BossBeam.cs).
        bool DuelsBetweenWaves => State == MatchState.Intermission && !BossNext && !BossStartsNext && ModeRules.RunEvents;

        /// Is there fighting now: a wave, or a mini-boss duel between waves (every game: read off the duel's foe, set each tick).
        /// Enemies attack, and minions and the kit's fight-only parts work, only while this is true.
        public bool Battle => State == MatchState.Fighting || DuelBetweenWaves || BreakFoes || HangoutOn || InRoom;  // (a Data Gate's challenge between waves, Challenges.cs)  // (the Hangout is always a fight: spawners, turrets, summons; HangoutGame.cs)

        /// A cast ability or ultimate runs on to the end of its own clock: in a fight and between waves (a wave ending or a cast
        /// between waves no longer cuts it short and wastes its cooldown), not once the run is over.
        public bool AbilitiesRun => Battle || State == MatchState.Intermission;

        /// A mini-boss duel is on between waves (every game: a live duel foe stands in an open mini-boss room).
        public bool DuelBetweenWaves { get; private set; }

        void NoteDuelBetweenWaves()
        {
            bool on = false;
            if (State == MatchState.Intermission && ExpandingOn && RoomsOn)
                for (int i = 1; i < CurrentWorld.Areas.Length && !on; i++)
                    on = DuelBoss(i) != null;
            DuelBetweenWaves = on;
            BreakFoes = State == MatchState.Intermission && Surv == null && !CellEdOn && Foes() > 0;
        }

        /// Woken sleepers are up in a wave's break (every game, set each tick; DormantGroups.cs): a fight, so they attack and the
        /// summons, turrets and kits fight back (not in Survival's level-up pause, which holds the field, or the Cell Editor).
        public bool BreakFoes { get; private set; }

        /// Host, every frame of a regular wave and between waves: wake the mini-boss when someone walks in, and settle a duel that was won.
        void TickDuelRooms(float dt)
        {
            if (!ExpandingOn || !RoomsOn || !(State == MatchState.Fighting || State == MatchState.Intermission))
                return;
            var areas = CurrentWorld.Areas;
            for (int i = 1; i < areas.Length; i++)
            {
                if (!IsDuelRoom(i))
                    continue;
                var a = areas[i];
                if (duelBoss.TryGetValue(i, out int id))
                {
                    Enemy boss;
                    if (!Enemies.TryGetValue(id, out boss) || boss.Hp <= 0f)
                        WinDuel(i);
                    else
                        TickDuelOrbs(i, dt);
                    continue;
                }
                if (State == MatchState.Intermission && !DuelsBetweenWaves)
                    continue;
                if (DevQuietDuel(i))
                    continue;  // (forced open from the F1 dock: no new duel till everyone has left, DevRooms.cs)
                foreach (var p in Players.Values)
                    if (!p.Downed && a.Contains(p.Pos, -p.Def.BodyR - 30f))
                    {
                        var boss = SpawnEnemyAt(DuelFoeOf(i), a.Mid, 1.2f, 0);
                        boss.Home = i;
                        boss.T2 = 2.5f;
                        duelBoss[i] = boss.Id;
                        duelOrbT[i] = DuelOrbEvery;
                        DoLog(boss.Def.Name + " wakes: " + p.Name + " walked into " + a.Name);
                        break;
                    }
            }
        }

        readonly Dictionary<int, int> duelBoss = new Dictionary<int, int>();  // host: area -> its mini-boss's id
        readonly Dictionary<int, float> duelOrbT = new Dictionary<int, float>();  // host: area -> time to its next health orbs
        readonly Random duelOrbRng = NewSideRandom();  // its own rolls (Game.cs), so the orbs don't change the game's other random choices (or seeded tests)

        /// Seconds between a duel's health orbs.
        public const float DuelOrbEvery = 10f;

        /// Host, every tick of a live duel: every DuelOrbEvery seconds a health orb drops somewhere in the room for each
        /// player fighting in it (the room is locked, so no kills outside can feed them). Orbs are already synced.
        void TickDuelOrbs(int area, float dt)
        {
            float t;
            if (!duelOrbT.TryGetValue(area, out t))
                t = DuelOrbEvery;
            t -= dt;
            if (t > 0f)
            {
                duelOrbT[area] = t;
                return;
            }
            duelOrbT[area] = DuelOrbEvery;
            var a = CurrentWorld.Areas[area];
            const float inset = 70f;  // (clear of the walls)
            foreach (var p in Players.Values)
            {
                if (p.Downed || !a.Contains(p.Pos))
                    continue;
                var at = new V2(a.Min.X + inset + (float)duelOrbRng.NextDouble() * Math.Max(0f, a.Size.X - 2f * inset),
                                a.Min.Y + inset + (float)duelOrbRng.NextDouble() * Math.Max(0f, a.Size.Y - 2f * inset));
                SpawnOrb(at, false);
                BroadcastFx(FxKind.Ring, at, new Rgba(0.4f, 1f, 0.5f), 40f, 0.4f, Sfx.None);
            }
        }

        /// The mini-boss is down: the prize pick for everyone, and the room is an ordinary one from now on.
        void WinDuel(int area)
        {
            int was;
            if (duelBoss.TryGetValue(area, out was))
                ClearCaptainAdds(was);  // its men go with it (RiotCaptain.cs)
            duelBoss.Remove(area);
            GrantVaultPrize(CurrentWorld.Areas[area].Mid);
            int i = area - 1;  // (area 0 is the hub; the rooms follow in order)
            if (i >= 0 && i < Expanded.Count)
            {
                var r = Expanded[i];
                r.Kind = Arena.RoomKind.Combat;
                Expanded[i] = r;
                expWorld = null;
                BroadcastExpansion();
            }
            DoLog("the mini-boss room is cleared");
        }

        /// A spot just past the room's door, in the room beyond.
        V2 DuelDoorOutside(int area)
        {
            var areas = CurrentWorld.Areas;
            foreach (var d in CurrentWorld.Doors)
                if (d.Joins(area))
                {
                    var other = areas[d.Other(area)];
                    V2 toward = other.Contains(d.Pos + d.Across * Rooms.DoorPad) ? d.Across : new V2(-d.Across.X, -d.Across.Y);
                    return d.Pos + toward * (Rooms.DoorPad + 40f);  // (just past the door, in the room beyond)
                }
            return areas[area].Mid;
        }

        /// Host, every enemy move: while a duel has its room locked, no other foe may be in it (you can't leave, so they'd trap you with them).
        void KeepOutOfDuel(Enemy e)
        {
            if (duelBoss.Count == 0 || FactionMinis.Duels(e.Type) || !IsHost || IsDuelAdd(e))
                return;
            var areas = CurrentWorld.Areas;
            foreach (var area in duelBoss.Keys)
                if (area < areas.Length && areas[area].Contains(e.Pos))
                {
                    e.Pos = DuelDoorOutside(area);
                    return;
                }
        }

        /// Host, as a wave is cleared: an unbeaten mini-boss (and its men) goes, anyone still in its room is put out of the door
        /// (`putOut` false: they stay where they are, the F1 dock's FORCE OPEN, DevRooms.cs).
        void EndDuels() => CloseDuels(true);

        void CloseDuels(bool putOut)
        {
            if (duelBoss.Count == 0)
                return;
            var ids = new List<int>(duelBoss.Keys);
            foreach (var id in duelBoss.Values)
                ClearCaptainAdds(id);
            duelBoss.Clear();
            var areas = CurrentWorld.Areas;
            foreach (var area in ids)
            {
                if (area >= areas.Length)
                    continue;  // (the map changed under the duel)
                var a = areas[area];
                foreach (var e in new List<Enemy>(Enemies.Values))
                    if (FactionMinis.Duels(e.Type) && a.Contains(e.Disp, 40f))
                        Enemies.Remove(e.Id);
                V2 outside = DuelDoorOutside(area);
                foreach (var p in Players.Values)
                    if (putOut && a.Contains(p.Pos))
                        MovePlayer(p, outside);
            }
        }
    }
}
