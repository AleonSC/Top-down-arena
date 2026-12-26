using System;
using System.Collections.Generic;

namespace Arena
{
    /// Challenge rooms (Docs/DataGates.md). Once in every five waves (in one of the first three regular waves of each
    /// stretch; in the very first stretch wave 2 or 3) a Data Gate appears on the ground as the wave starts, locked. When
    /// the wave is cleared it unlocks and stays open through the break (no timer); if nobody has gone in when the next
    /// wave starts, it goes. Stepping into it starts a 5 s countdown for the others to join; then everyone standing in it
    /// goes through to the pocket arena (a copy of the arena far off the map, like the Holding Cells) for one challenge:
    /// defend a crystal, duel a mini-boss, a kill rush, hold three zones in turn, or fight shadows of yourselves. Anyone
    /// who steps in after that drops into the fight. The break's countdown waits while the challenge runs. Win and an
    /// altar rises with a "?" prize card for everyone who took part (Interact opens their prize pick: rare or better,
    /// sometimes a legendary) and, in the Expanding arena, a room kit card for one of them (take or scrap it); lose (or all go down) and
    /// you're simply sent back, the downed back up at low health. Either way everyone comes back out at the gate and it
    /// closes. Drawn in Game/ChallengeLook.cs; the state rides in every snapshot (SyncRoom).
    public enum ChallengeKind : byte { None, Defend, MiniBoss, KillRush, HoldZones, Mirror }

    /// None; Locked (on the ground through its wave); Portal (open, in the break); Gathering (someone's in: the countdown);
    /// Intro (the challenge named, in the pocket arena); Active; Won (the altar is up, its prize cards waiting); Claimed (the cards dealt with, leaving);
    /// Lost (failed, leaving).
    public enum RoomPhase : byte { None, Locked, Portal, Gathering, Intro, Active, Won, Claimed, Lost }

    public static class Challenges
    {
        public static readonly ChallengeKind[] All = { ChallengeKind.Defend, ChallengeKind.MiniBoss, ChallengeKind.KillRush, ChallengeKind.HoldZones, ChallengeKind.Mirror };

        public const float PortalR = 70f;       // stand this close to its middle to be in it
        public const float GatherTime = 5f;     // the countdown once someone steps in, for the others to join
        public const float IntroTime = 2f, ClaimTime = 1.4f, LostTime = 2.6f, AltarR = 46f;
        /// Won: how long the altar's prize cards wait in the room; any still lying there then go out to the gate with you.
        public const float AltarWait = 25f;
        public const float SafetyTime = 150f;   // the duels give up after this long (sent back, no prize)
        public const float ReturnBreak = 8f;    // back from a challenge: at least this long left on the break's countdown

        // The pocket arena: the arena's size, far below the map (the Holding Cells are at y 5000, HoldingCell.cs).
        public const float PocketY = 9000f;
        public const float PocketPad = 140f;    // past its edge, a spot still counts as the pocket's (and is pulled in)
        public static readonly V2 PocketMin = new V2(0f, PocketY);
        public static readonly V2 PocketMax = new V2(Game.Width, PocketY + Game.Height);
        public static readonly V2 PocketMid = new V2(Game.Width / 2f, PocketY + Game.Height / 2f);

        /// A spot in the pocket arena, given as where it would be in the arena.
        public static V2 Pocket(V2 arena) => arena + PocketMin;

        // Defend the crystal.
        public const float DefendTime = 40f, CrystalR = 34f, CrystalHpBase = 600f, CrystalHpPerPlayer = 0.3f, CrystalContact = 18f;
        public const float DefendRanged = 0.15f;  // the share of the Defend room's enemies that shoot (the rest are melee)
        // Kill rush.
        public const float RushTime = 40f, RushHp = 0.5f;
        public static int RushGoal(int players) => 40 + 14 * (players - 1);
        // Hold the zones.
        public const float ZonesTime = 60f, ZoneR = 110f, ZoneFillTime = 8f, ZoneDrain = 0.05f;
        public const int ZoneCount = 3;
        public static readonly V2[] ZoneSpots = { new V2(420f, 300f), new V2(1180f, 300f), new V2(800f, 690f) };
        // The room's own enemies' health: a share of what the Warden would have at that wave, for this party (BossEquivalentHp).
        // A shadow is a one-on-one fight, so it takes its share of a solo Warden, however many are playing (ShadowHp).
        public const float MiniBossShare = 0.65f, ShadowShare = 0.2f;
        // The prize: each card's spot under the altar (the "?" card left, the room kit card right).
        public const float PrizeLegendaryChance = 0.25f;
        public static readonly V2 PrizeCardAt = new V2(-75f, 95f), KitCardAt = new V2(75f, 95f);

        public static string Name(ChallengeKind k)
        {
            switch (k)
            {
                case ChallengeKind.Defend: return "Defend the Crystal";
                case ChallengeKind.MiniBoss: return "The Gatekeeper";
                case ChallengeKind.KillRush: return "Kill Rush";
                case ChallengeKind.HoldZones: return "Hold the Zones";
                case ChallengeKind.Mirror: return "Mirror Match";
            }
            return "";
        }

        public static string Goal(ChallengeKind k, int players)
        {
            switch (k)
            {
                case ChallengeKind.Defend: return "Keep the crystal alive for " + (int)DefendTime + " seconds";
                case ChallengeKind.MiniBoss: return "Defeat the mini-boss";
                case ChallengeKind.KillRush: return "Kill " + RushGoal(players) + " enemies in " + (int)RushTime + " seconds";
                case ChallengeKind.HoldZones: return "Stand in each zone until it fills";
                case ChallengeKind.Mirror: return players > 1 ? "Defeat your shadows" : "Defeat your shadow";
            }
            return "";
        }

        /// The room's timer (0: none, only the safety limit).
        public static float Clock(ChallengeKind k) => k == ChallengeKind.Defend ? DefendTime : k == ChallengeKind.KillRush ? RushTime : k == ChallengeKind.HoldZones ? ZonesTime : 0f;

        public static Rgba Accent(ChallengeKind k)
        {
            switch (k)
            {
                case ChallengeKind.Defend: return new Rgba(0.45f, 0.9f, 1f);
                case ChallengeKind.MiniBoss: return new Rgba(1f, 0.62f, 0.3f);
                case ChallengeKind.KillRush: return new Rgba(1f, 0.38f, 0.42f);
                case ChallengeKind.HoldZones: return new Rgba(0.55f, 1f, 0.55f);
                case ChallengeKind.Mirror: return new Rgba(0.72f, 0.5f, 1f);
            }
            return new Rgba(0.7f, 0.6f, 1f);
        }

        /// Enemies that only live in the rooms: their AI is in this file.
        public static bool Own(EnemyType t) => t == EnemyType.Gatekeeper || t == EnemyType.Shadow;
    }

    public partial class Game
    {
        public RoomPhase ChallengePhase;
        public ChallengeKind ChallengeNow;
        public float RoomT;          // the phase's own clock: the gathering countdown's time left, the intro's, the altar's cards', leaving
        public float RoomClock;      // Active: the challenge's time left (or, for the duels, time spent)
        public V2 PortalPos;
        public V2 CrystalPos, AltarPos;
        public float CrystalHp, CrystalMax;
        public int RoomKills, RoomGoal;
        public int ZoneIndex;        // the zone being held (ZoneCount when all are done)
        public float ZoneFill;
        public readonly V2[] RoomZones = new V2[Challenges.ZoneCount];
        public readonly Dictionary<int, int> ShadowOf = new Dictionary<int, int>();  // a Mirror Match shadow's enemy id -> the player it copies
        public readonly List<int> RoomIn = new List<int>();  // the players who went through (the host decides; in the snapshot)
        public static bool ChallengesByDefault = true;  // the test runner turns them off (like props) unless a test asks
        public bool ChallengesOn = ChallengesByDefault;
        public int RoomsWon, RoomsPlayed;  // this run (the log and the results)

        int portalBlock = -1;          // the last five-wave stretch a portal opened in
        ChallengeKind lastRoom;
        float roomSpawnT;

        /// A legendary on offer after a regular wave can only be a challenge room's prize (a boss's come after its wave).
        public bool PrizeLegendary(Player p) => p.OfferLegendary && !BossNow;

        /// A challenge is on in the pocket arena (its intro to leaving).
        public bool InRoom => ChallengePhase >= RoomPhase.Intro;

        /// The room's fight is on.
        public bool RoomActive => ChallengePhase == RoomPhase.Active;

        /// The gate is open on the ground: waiting for someone, or counting down.
        public bool GateOpen => ChallengePhase == RoomPhase.Portal || ChallengePhase == RoomPhase.Gathering;

        /// The break's countdown waits: the gate is counting down, or a challenge is on.
        public bool ChallengeHoldsBreak => ChallengePhase == RoomPhase.Gathering || InRoom;

        /// A point in the pocket arena (or just past its edge, where anything is pulled back in). Fixed, so it works everywhere.
        public static bool InPocket(V2 p) => p.Y > Challenges.PocketY - Challenges.PocketPad && p.Y < Challenges.PocketMax.Y + Challenges.PocketPad
            && p.X > -Challenges.PocketPad && p.X < Challenges.PocketMax.X + Challenges.PocketPad;

        static V2 ClampToPocket(V2 pos, float r) => pos.Clamp(Challenges.PocketMin + new V2(r, r), Challenges.PocketMax - new V2(r, r));

        /// Went through the gate into the challenge on now.
        public bool InChallenge(Player p) => p != null && InRoom && RoomIn.Contains(p.Id);

        /// Outside the pocket arena while a challenge is on: out of its fight (Jailed, HoldingCell.cs).
        bool Benched(Player p) => InRoom && !InPocket(p.Pos);

        /// May this player go through the gate now: up, and no cards left to pick (the picks wait for the break).
        bool CanTakeGate(Player p) => !p.Downed && p.Offer == null && p.PendingPicks == 0 && p.PendingLegendary == 0 && p.PendingMods == 0
            && p.PendingCards == 0 && p.PendingMilestones == 0 && p.PrizePicks == 0 && p.LegendaryQueue.Count == 0;

        /// Standing on the gate, and free to go through.
        bool OnGate(Player p) => CanTakeGate(p) && !RoomIn.Contains(p.Id) && p.Pos.CloserThan(PortalPos, Challenges.PortalR);

        void ResetRoom()
        {
            ChallengePhase = RoomPhase.None;
            ChallengeNow = ChallengeKind.None;
            portalBlock = -1;
            lastRoom = ChallengeKind.None;
            ShadowOf.Clear();
            RoomIn.Clear();
            RoomsWon = RoomsPlayed = 0;
        }

        // --- The gate -----------------------------------------------------------------------------------------------

        /// Host, as a regular wave starts: a locked gate once in every five waves, in one of the first three regular
        /// waves (each equally likely; the first stretch skips wave 1). It unlocks when the wave is cleared.
        void MaybeLockPortal()
        {
            if (!IsHost || !ChallengesOn || !ModeRules.Challenges || ShowcaseMode || ChallengePhase != RoomPhase.None || BossSlot || Wave >= MaxWave && !Endless)
                return;
            int k = Wave % 5, block = (Wave - 1) / 5;
            if (k < 1 || k > 3 || block == portalBlock)
                return;
            double chance = block == 0 ? (k == 1 ? 0.0 : k == 2 ? 0.5 : 1.0) : 1.0 / (4 - k);
            if (rng.NextDouble() >= chance)
                return;
            portalBlock = block;
            var pool = new List<ChallengeKind>();
            foreach (var c in Challenges.All)
                if (c != lastRoom)  // (the Gatekeeper is the Data Gates' mini-boss in every arena; vaults and mini-boss rooms hold a faction's, FactionMinis.cs)
                    pool.Add(c);
            PlacePortal(pool[rng.Next(pool.Count)], RoomPhase.Locked);
        }

        /// Host, as the wave is cleared: a locked gate opens.
        void UnlockPortal()
        {
            if (ChallengePhase != RoomPhase.Locked)
                return;
            ChallengePhase = RoomPhase.Portal;
            BroadcastFx(FxKind.Ring, PortalPos, Challenges.Accent(ChallengeNow), 160f, 0.8f, Sfx.BossWarp);
            DoLog("the Data Gate unlocks: " + Challenges.Name(ChallengeNow));
        }

        /// Host, as the next wave starts: a gate nobody went through goes.
        void CloseUnusedPortal()
        {
            if (ChallengePhase == RoomPhase.None || InRoom)
                return;
            ChallengePhase = RoomPhase.None;
            ChallengeNow = ChallengeKind.None;
            BroadcastFx(FxKind.Implode, PortalPos, new Rgba(0.7f, 0.6f, 1f), 120f, 0.5f, Sfx.None);
            DoLog("the Data Gate closes unused");
        }

        /// Is a whole Data Gate (its ring and a margin) free of walls, pillars and solid props at `at`?
        bool PortalSpotClear(V2 at)
        {
            float pad = Challenges.PortalR + 24f;
            if (NearSolid(at, pad))
                return false;
            foreach (var pr in Props.Values)
                if (Solid(pr) && pr.Hp > 0f && PropCovers(pr, at, pad))
                    return false;
            return true;
        }

        void PlacePortal(ChallengeKind kind, RoomPhase phase)
        {
            ChallengeNow = kind;
            lastRoom = kind;
            ChallengePhase = phase;
            RoomT = 0f;
            RoomIn.Clear();
            // Somewhere open, away from where everyone is standing, and clear of every wall, pillar and crate.
            PortalPos = ArenaMid;
            bool found = false;
            for (int tries = 0; tries < 80 && !found; tries++)
            {
                var at = new V2(Rand(HubMin.X + 320f, HubMax.X - 320f), Rand(HubMin.Y + 230f, HubMax.Y - 230f));  // (in the hub with the Rooms arena)
                if (!PortalSpotClear(at))
                    continue;
                bool away = true;
                foreach (var p in Players.Values)
                    away &= p.Pos.DistanceTo(at) > (tries < 40 ? 220f : 0f);
                if (away)
                {
                    PortalPos = at;
                    found = true;
                }
            }
            if (!found)  // a crowded layout: sweep the arena for any clear spot
            {
                V2 lo = HubMin, hi = HubMax;
                float best = -1f;
                for (float y = lo.Y + 120f; y <= hi.Y - 120f; y += 40f)
                    for (float x = lo.X + 120f; x <= hi.X - 120f; x += 40f)
                    {
                        var at = new V2(x, y);
                        if (!PortalSpotClear(at))
                            continue;
                        float near = float.MaxValue;
                        foreach (var p in Players.Values)
                            near = Math.Min(near, p.Pos.DistanceTo(at));
                        if (near > best)
                        {
                            best = near;
                            PortalPos = at;
                        }
                    }
            }
            BroadcastFx(FxKind.Ring, PortalPos, Challenges.Accent(kind), 120f, 0.6f, phase == RoomPhase.Locked ? Sfx.None : Sfx.BossWarp);
            DoLog((phase == RoomPhase.Locked ? "a locked Data Gate appears: " : "a Data Gate opens: ") + Challenges.Name(kind));
        }

        /// Dev menu: open a gate to this challenge now (in a break), or straight into the room with `enter` (everyone up).
        public void DevOpenPortal(ChallengeKind kind, bool enter = false)
        {
            if (!IsHost || kind == ChallengeKind.None || State != MatchState.Intermission || ChallengePhase != RoomPhase.None)
                return;
            PlacePortal(kind, RoomPhase.Portal);
            if (!enter)
                return;
            var party = new List<Player>();
            foreach (var p in Players.Values)
                if (!p.Downed)
                    party.Add(p);
            EnterRoom(party);
        }

        /// Host, each tick of the break: the gate waits for someone to step in, then counts down; the room runs; and
        /// anyone stepping onto the gate during the room drops into it.
        void TickChallengeBreak(float dt)
        {
            if (ChallengePhase == RoomPhase.Portal)
            {
                foreach (var p in Players.Values)
                    if (OnGate(p))
                    {
                        ChallengePhase = RoomPhase.Gathering;
                        RoomT = Challenges.GatherTime;
                        Sounds.Add(Sfx.BossChime);
                        break;
                    }
            }
            else if (ChallengePhase == RoomPhase.Gathering)
            {
                var on = new List<Player>();
                foreach (var p in Players.Values)
                    if (OnGate(p))
                        on.Add(p);
                if (on.Count == 0)
                    ChallengePhase = RoomPhase.Portal;  // everyone stepped off: it waits again
                else
                {
                    RoomT -= dt;
                    if (RoomT <= 0f)
                        EnterRoom(on);
                }
            }
            else if (InRoom)
            {
                if (ChallengePhase == RoomPhase.Intro || ChallengePhase == RoomPhase.Active)
                    foreach (var p in Players.Values)
                        if (OnGate(p))
                            JoinRoom(p, true);
                RoomIn.RemoveAll(id => !Players.ContainsKey(id));  // (someone who left the game)
                if (RoomIn.Count == 0)
                {
                    ExitRoom();
                    return;
                }
                TickRoom(dt);
            }
        }

        // --- In the room --------------------------------------------------------------------------------------------

        void EnterRoom(List<Player> party)
        {
            ChallengePhase = RoomPhase.Intro;
            RoomT = Challenges.IntroTime;
            RoomsPlayed++;
            RoomIn.Clear();
            RoomKills = 0;
            RoomGoal = ChallengeNow == ChallengeKind.KillRush ? Challenges.RushGoal(party.Count) : 0;
            RoomClock = Challenges.Clock(ChallengeNow);
            ZoneIndex = 0;
            ZoneFill = 0f;
            ShadowOf.Clear();
            roomSpawnT = 0f;
            HostClearEnemyBullets();
            var mid = Challenges.PocketMid;
            CrystalPos = mid;
            CrystalMax = CrystalHp = ChallengeNow == ChallengeKind.Defend ? Challenges.CrystalHpBase * (1f + Challenges.CrystalHpPerPlayer * (party.Count - 1)) : 0f;
            AltarPos = mid;
            // The zones, in a random order.
            var spots = new List<V2>(Challenges.ZoneSpots);
            for (int i = 0; i < RoomZones.Length; i++)
            {
                int k = rng.Next(spots.Count);
                RoomZones[i] = Challenges.Pocket(spots[k]);
                spots.RemoveAt(k);
            }
            foreach (var p in party)
                JoinRoom(p, false);
            BroadcastFx(FxKind.Ring, mid, Challenges.Accent(ChallengeNow), 600f, 0.9f, Sfx.BossWarp);
            DoLog("into the room: " + Challenges.Name(ChallengeNow) + " (" + party.Count + " in)");
        }

        /// Host: one more player through the gate, landing beside the others (round the crystal, or in a line below the
        /// middle). `late`: after the countdown, into the fight (a Kill Rush's goal, the crystal's health and the Gatekeeper's grow by a player's share; a Mirror Match
        /// makes their shadow at once).
        void JoinRoom(Player p, bool late)
        {
            int n = RoomIn.Count;
            RoomIn.Add(p.Id);
            float side = (n % 2 == 0 ? 1f : -1f) * ((n + 1) / 2);
            V2 at = ChallengeNow == ChallengeKind.Defend ? Challenges.PocketMid + V2.FromAngle(MathX.Pi / 2f + side * 0.7f) * 110f
                : Challenges.Pocket(new V2(Width / 2f + side * 90f, Height * 0.72f));
            MovePlayer(p, at);  // Ninja.cs: each player's own game moves them
            if (!late)
                return;
            BroadcastFx(FxKind.Ring, at, Challenges.Accent(ChallengeNow), 140f, 0.5f, Sfx.BossWarp);
            BroadcastFx(FxKind.Implode, PortalPos, Challenges.Accent(ChallengeNow), 110f, 0.4f, Sfx.None);
            if (ChallengeNow == ChallengeKind.KillRush)
                RoomGoal += Challenges.RushGoal(RoomIn.Count) - Challenges.RushGoal(RoomIn.Count - 1);  // one more player, the goal grows as if they'd gone in with the rest
            if (ChallengeNow == ChallengeKind.Defend)
            {
                float more = Challenges.CrystalHpBase * Challenges.CrystalHpPerPlayer;  // and the crystal gets their share, its damage kept
                CrystalMax += more;
                CrystalHp += more;
            }
            if (ChallengeNow == ChallengeKind.MiniBoss && RoomActive)
            {
                float k = PartyHpScale(true, RoomIn.Count) / PartyHpScale(true, RoomIn.Count - 1);  // and the Gatekeeper grows to their party's size, its damage taken kept in proportion
                foreach (var e in Enemies.Values)
                    if (e.Type == EnemyType.Gatekeeper)
                    {
                        e.MaxHp *= k;
                        e.Hp *= k;
                    }
            }
            if (ChallengeNow == ChallengeKind.Mirror && RoomActive)
                SpawnShadow(p, at);
            DoLog(p.Name + " joins the challenge");
        }

        /// Host, each tick while a challenge is on (from TickChallengeBreak).
        void TickRoom(float dt)
        {
            switch (ChallengePhase)
            {
                case RoomPhase.Intro:
                    RoomT -= dt;
                    if (RoomT <= 0f)
                        StartChallenge();
                    break;
                case RoomPhase.Active:
                    TickChallenge(dt);
                    break;
                case RoomPhase.Won:
                    RoomT -= dt;
                    if (RoomT <= 0f || !RoomLootLeft())
                        EndPrizes();
                    break;
                case RoomPhase.Claimed:
                case RoomPhase.Lost:
                    RoomT -= dt;
                    if (RoomT <= 0f)
                        ExitRoom();
                    break;
            }
        }

        void StartChallenge()
        {
            ChallengePhase = RoomPhase.Active;
            var top = Challenges.Pocket(new V2(Width / 2f, Height * 0.3f));
            switch (ChallengeNow)
            {
                case ChallengeKind.MiniBoss:
                {
                    var gk = SpawnEnemyAt(EnemyType.Gatekeeper, top, 1.2f, 0);
                    gk.T2 = 2.5f;
                    gk.MaxHp = gk.Hp = gk.MaxHp * PartyHpScale(true, RoomIn.Count) / PartyHpScale(true);  // sized for those who went in, not the whole party
                    break;
                }
                case ChallengeKind.Mirror:
                    foreach (var p in Players.Values)
                        if (!p.Downed && InChallenge(p))
                            SpawnShadow(p, p.Pos);
                    break;
            }
            Sounds.Add(Sfx.WaveStart);
        }

        /// A Mirror Match shadow for `p`, across the middle from where they stand.
        void SpawnShadow(Player p, V2 from)
        {
            V2 local = from - Challenges.PocketMin;
            var at = ClampToPocket(Challenges.Pocket(new V2(Width - local.X, Height - local.Y)), 30f);
            var e = SpawnEnemyAt(EnemyType.Shadow, at, 1.2f, 0);
            e.MaxHp = e.Hp = ShadowHp(p);
            e.TargetId = p.Id;
            e.PhaseT = Rand(2f, 3.5f);
            ShadowOf[e.Id] = p.Id;
        }

        void TickChallenge(float dt)
        {
            bool timed = Challenges.Clock(ChallengeNow) > 0f;
            if (timed)
                RoomClock -= dt;
            else
                RoomClock += dt;
            int n = RoomIn.Count;
            switch (ChallengeNow)
            {
                case ChallengeKind.Defend:
                    RoomSpawner(dt, 1.3f, 9 + 2 * n);
                    TickCrystal(dt);
                    if (CrystalHp <= 0f)
                    {
                        BroadcastFx(FxKind.Shatter, CrystalPos, CrystalPos + new V2(0f, -1f), Challenges.Accent(ChallengeNow), 60f, 0.6f, Sfx.BossCrack);
                        LoseRoom("the crystal broke");
                    }
                    else if (RoomClock <= 0f)
                        WinRoom();
                    break;
                case ChallengeKind.KillRush:
                    RoomSpawner(dt, 0.55f, 14 + 4 * n);
                    if (RoomKills >= RoomGoal)
                        WinRoom();
                    else if (RoomClock <= 0f)
                        LoseRoom("out of time (" + RoomKills + " of " + RoomGoal + ")");
                    break;
                case ChallengeKind.HoldZones:
                    RoomSpawner(dt, 1.5f, 7 + 2 * n);
                    TickZone(dt);
                    if (ZoneIndex >= Challenges.ZoneCount)
                        WinRoom();
                    else if (RoomClock <= 0f)
                        LoseRoom("out of time");
                    break;
                case ChallengeKind.MiniBoss:
                case ChallengeKind.Mirror:
                    if (Foes() == 0)
                        WinRoom();
                    else if (RoomClock > Challenges.SafetyTime)
                        LoseRoom("took too long");
                    break;
            }
        }

        /// The room's stream of enemies: one every `every` seconds (faster with more players in), up to `cap` at once.
        void RoomSpawner(float dt, float every, int cap)
        {
            roomSpawnT -= dt * (1f + 0.3f * (RoomIn.Count - 1));
            if (roomSpawnT > 0f || PocketFoes() >= cap)
                return;
            roomSpawnT = every;
            EnemyType type;
            if (ChallengeNow == ChallengeKind.KillRush)
            {
                var weak = new[] { EnemyType.Swarmer, EnemyType.Swarmer, EnemyType.Swarmer, EnemyType.Grunt, EnemyType.Lunger, EnemyType.Sniper };
                type = weak[rng.Next(weak.Length)];
            }
            else if (ChallengeNow == ChallengeKind.Defend)
            {
                // Bodies rushing the crystal, for the party to cut off: melee enemies, with a gun only now and then
                // (DefendRanged), so the crystal isn't simply shot down from across the room.
                var melee = new[] { EnemyType.Swarmer, EnemyType.Swarmer, EnemyType.Lunger, EnemyType.Brute };
                type = rng.NextDouble() < Challenges.DefendRanged ? (Wave >= 3 && rng.Next(2) == 0 ? EnemyType.Sniper : EnemyType.Grunt)
                    : melee[rng.Next(melee.Length)];
            }
            else
            {
                var pool = new List<EnemyType> { EnemyType.Grunt, EnemyType.Swarmer };
                if (Wave >= 3) pool.Add(EnemyType.Sniper);
                if (Wave >= 4) pool.Add(EnemyType.Brute);
                if (Wave >= 5) pool.Add(EnemyType.Lunger);
                if (Wave >= 8) pool.Add(EnemyType.Mortar);
                if (Wave >= 9) pool.Add(EnemyType.Shielder);  // (the basic faction's: BasicFaction.cs)
                type = pool[rng.Next(pool.Count)];
            }
            var d = Defs.Get(type);
            float m = d.Radius + 30f;
            V2 lo = Challenges.PocketMin + new V2(m, m), hi = Challenges.PocketMax - new V2(m, m), pos;
            switch (rng.Next(4))
            {
                case 0: pos = new V2(Rand(lo.X, hi.X), lo.Y); break;
                case 1: pos = new V2(Rand(lo.X, hi.X), hi.Y); break;
                case 2: pos = new V2(lo.X, Rand(lo.Y, hi.Y)); break;
                default: pos = new V2(hi.X, Rand(lo.Y, hi.Y)); break;
            }
            var e = SpawnEnemyAt(type, pos, 0.7f, 0);
            if (ChallengeNow == ChallengeKind.KillRush)
                e.MaxHp = e.Hp = e.MaxHp * Challenges.RushHp;
        }

        /// Defend: enemy shots that reach the crystal hit it; enemies that reach it batter it and are pushed off.
        void TickCrystal(float dt)
        {
            scratchIds.Clear();
            foreach (var b in Bullets.Values)
                if (Defs.IsEnemyShot(b.Kind) && b.Pos.CloserThan(CrystalPos, Challenges.CrystalR + b.Radius))
                {
                    CrystalHp -= b.Dmg;
                    scratchIds.Add(b.Id);
                }
            foreach (int id in scratchIds)
            {
                KillBullet(id);
            }
            if (scratchIds.Count > 0)
                AddFx(FxKind.Spark, CrystalPos, Challenges.Accent(ChallengeKind.Defend), Challenges.CrystalR + 10f, 0.25f);
            float scale = EnemyDamageScale(Wave);
            foreach (var e in Enemies.Values)
            {
                if (e.SpawnT > 0f)
                    continue;
                V2 d = e.Pos - CrystalPos;
                float reach = Challenges.CrystalR + e.Radius;
                if (d.Length < reach)
                {
                    CrystalHp -= (e.Def.Contact > 0f ? e.Def.Contact : Challenges.CrystalContact) * scale * dt;
                    e.Pos = CrystalPos + (d.Length > 0.1f ? d.Normalized() : new V2(1f, 0f)) * reach;
                }
            }
            CrystalHp = Math.Max(0f, CrystalHp);
        }

        /// Hold the zones: the zone fills while someone in the room stands in it (half as fast with an enemy in it too),
        /// and drains slowly when nobody is.
        void TickZone(float dt)
        {
            if (ZoneIndex >= Challenges.ZoneCount)
                return;
            V2 z = RoomZones[ZoneIndex];
            int alive = 0, inside = 0;
            foreach (var p in Players.Values)
                if (!p.Downed && InChallenge(p))
                {
                    alive++;
                    if (p.Pos.CloserThan(z, Challenges.ZoneR))
                        inside++;
                }
            bool contested = false;
            foreach (var e in Enemies.Values)
                contested |= e.SpawnT <= 0f && e.Pos.CloserThan(z, Challenges.ZoneR);
            if (inside > 0)
                ZoneFill += dt / Challenges.ZoneFillTime * (0.7f + 0.3f * inside / Math.Max(1, alive)) * (contested ? 0.5f : 1f);
            else
                ZoneFill = Math.Max(0f, ZoneFill - Challenges.ZoneDrain * dt);
            if (ZoneFill >= 1f)
            {
                BroadcastFx(FxKind.Ring, z, Challenges.Accent(ChallengeKind.HoldZones), Challenges.ZoneR + 60f, 0.6f, Sfx.BossChime);
                ZoneIndex++;
                ZoneFill = 0f;
            }
        }

        /// Where a room's enemy goes for instead of its player (TickEnemies): the crystal, or the zone to stand in.
        V2 RoomTarget(Enemy e, V2 tpos)
        {
            if (!RoomActive)
                return tpos;
            if (e.Type == EnemyType.Shadow)
            {
                var me = CopyOf(e);
                if (me != null && !me.Downed && me.VanishT <= 0f)
                    return me.Pos;  // a shadow hunts its own player while they're up
                return tpos;
            }
            if (ChallengeNow == ChallengeKind.Defend && e.Id % 3 != 0)
                return CrystalPos;  // two in three go for the crystal
            if (ChallengeNow == ChallengeKind.HoldZones && e.Id % 2 == 0 && ZoneIndex < Challenges.ZoneCount)
                return RoomZones[ZoneIndex];  // half crowd the zone
            return tpos;
        }

        /// Host, when an enemy dies in the room (OnEnemyKilled).
        void RoomKilled(Enemy e)
        {
            if (RoomActive)
                RoomKills++;
            ShadowOf.Remove(e.Id);
        }

        void WinRoom()
        {
            ChallengePhase = RoomPhase.Won;
            RoomT = Challenges.AltarWait;
            RoomsWon++;
            RoomRecord(ChallengeNow, true);  // everyone's Records (RunSaves.cs)
            ClearRoomEnemies();
            DropRoomPrizes();
            BroadcastFx(FxKind.Ring, AltarPos, new Rgba(1f, 0.85f, 0.4f), 500f, 0.8f, Sfx.WaveClear);
            DoLog("challenge complete: " + Challenges.Name(ChallengeNow));
        }

        void LoseRoom(string why)
        {
            ChallengePhase = RoomPhase.Lost;
            RoomT = Challenges.LostTime;
            RoomRecord(ChallengeNow, false);
            ClearRoomEnemies();
            Sounds.Add(Sfx.BossGong);
            DoLog("challenge failed: " + Challenges.Name(ChallengeNow) + " (" + why + ")");
        }

        /// The enemies in the pocket arena: the room's own (an arriving room's sleepers wait on the map through the break).
        int PocketFoes()
        {
            int n = 0;
            foreach (var e in Enemies.Values)
                if (!e.Dormant && InPocket(e.Pos))
                    n++;
            return n;
        }

        /// The room's enemies go; the ones out on the map (an arriving room's sleepers) stay.
        void ClearRoomEnemies()
        {
            scratchIds.Clear();
            foreach (var e in Enemies.Values)
                if (InPocket(e.Pos))
                {
                    AddFx(FxKind.Implode, e.Pos, Defs.Get(e.Type).Color, e.Radius + 20f, 0.4f);
                    scratchIds.Add(e.Id);
                }
            foreach (int id in scratchIds)
                Enemies.Remove(id);
            ShadowOf.Clear();
            HostClearEnemyBullets();
        }

        /// Host, as the room is won: the altar's cards, as chest items (Props.cs Loot) under it. Everyone who took part (the
        /// downed got back up for it) gets a "?" card, LootKind.Prize: Interact opens their prize pick, and one in
        /// PrizeLegendaryChance has a legendary pick behind it too (Item: the boss key + 1, 0 for none). In the Expanding arena
        /// one of them (a player before a bot) also gets a Shop room kit card, LootKind.Kit, to take for the team or scrap (not while kits are retired: Expansion.RoomKitsOn).
        void DropRoomPrizes()
        {
            var boss = BossAt(Math.Min(MaxWave, Bosses.NextBossWaveFrom(Wave)));  // the boss this cycle leads up to
            var key = IsReaper(boss) ? EnemyType.ReaperOfDusk : boss;
            var takers = new List<Player>();
            foreach (var p in Players.Values)
            {
                if (!InChallenge(p))
                    continue;
                if (p.Downed)
                    RevivePlayer(p, 0.3f);
                int item = rng.NextDouble() < Challenges.PrizeLegendaryChance ? (int)key + 1 : 0;
                AddRoomLoot(p, LootKind.Prize, item, Challenges.PrizeCardAt);
                takers.Add(p);
            }
            if (Expansion.RoomKitsOn && ExpandingOn && takers.Count > 0)
            {
                var people = takers.FindAll(p => !p.IsBot);
                var pool = people.Count > 0 ? people : takers;
                AddRoomLoot(pool[rng.Next(pool.Count)], LootKind.Kit, GenericChest.KitItem(new RoomToken { Kind = Arena.RoomKind.Shop }), Challenges.KitCardAt);
            }
        }

        void AddRoomLoot(Player p, LootKind kind, int item, V2 offset)
        {
            var l = new Loot { Id = nextLootId++, Owner = p.Id, Kind = kind, Item = item, Pos = AltarPos + offset };
            Loots[l.Id] = l;
        }

        /// Host: player p takes their "?" card: a prize pick (and the legendary behind it, if any), offered at once.
        bool TakePrizeLoot(Player p, int item)
        {
            p.PrizePicks++;
            if (item > 0)
                p.LegendaryQueue.Add((EnemyType)(item - 1));
            if (p.Offer == null)
                NextOffer(p);
            BroadcastFx(FxKind.Ring, p.Pos, new Rgba(1f, 0.85f, 0.4f), 120f, 0.5f, Sfx.LevelUp);
            DoLog(p.Role + " took a challenge prize" + (item > 0 ? " (a legendary too)" : ""));
            return true;
        }

        /// The altar's cards still lying in the room.
        bool RoomLootLeft()
        {
            foreach (var l in Loots.Values)
                if (InPocket(l.Pos) && Players.ContainsKey(l.Owner))
                    return true;
            return false;
        }

        /// Host: the altar's cards are all dealt with (or it waited long enough): leaving.
        void EndPrizes()
        {
            ChallengePhase = RoomPhase.Claimed;
            RoomT = Challenges.ClaimTime;
            BroadcastFx(FxKind.Ring, AltarPos, new Rgba(1f, 0.85f, 0.4f), 220f, 0.6f, Sfx.None);
        }

        /// Back to the break: everyone who went in comes out round the gate (the downed back up at low health), the gate
        /// closes, the prize picks are offered, and the break's countdown carries on (with at least ReturnBreak left).
        void ExitRoom()
        {
            ClearRoomEnemies();
            int n = 0;
            foreach (var p in Players.Values)
            {
                if (!RoomIn.Contains(p.Id))
                    continue;
                if (p.Downed)
                    RevivePlayer(p, 0.3f);
                MovePlayer(p, ClampToArena(PortalPos + V2.FromAngle(MathX.Tau * n / Math.Max(1, RoomIn.Count) + 0.5f) * (Challenges.PortalR + 30f), p.Def.BodyR));
                n++;
                if (p.Offer == null)
                    NextOffer(p);
            }
            foreach (var l in Loots.Values)  // the altar's cards nobody dealt with: out round the gate, still to take
                if (InPocket(l.Pos))
                    l.Pos = ClampToArena(PortalPos + new V2(l.Pos.X - AltarPos.X, Challenges.PortalR + 20f), 20f);
            BroadcastFx(FxKind.Implode, PortalPos, Challenges.Accent(ChallengeNow), 160f, 0.6f, Sfx.BossWarp);
            RoomIn.Clear();
            ChallengePhase = RoomPhase.None;
            ChallengeNow = ChallengeKind.None;
            if (State == MatchState.Intermission)
                StateTimer = Math.Max(StateTimer, Challenges.ReturnBreak);
        }

        /// Everyone in the room is down: no game over, the challenge is just lost (CheckGameOver).
        bool RoomCatchesWipe()
        {
            if (!InRoom)
                return false;
            if (ChallengePhase == RoomPhase.Active || ChallengePhase == RoomPhase.Intro)
                LoseRoom("everyone went down");
            return true;
        }

        /// Everyone who went in is down.
        bool RoomWiped()
        {
            foreach (var p in Players.Values)
                if (InChallenge(p) && !p.Downed)
                    return false;
            return true;
        }

        /// Bots: onto an open gate (and into a challenge already on), onto the zone being held, back near the crystal,
        /// and onto their cards at the altar.
        void BotRoom(Player me, ref V2 move)
        {
            if (me.Downed || ChallengePhase == RoomPhase.None || ChallengePhase == RoomPhase.Locked)
                return;
            V2? goal = null;
            float near = 20f;
            bool toGate = !InPocket(me.Pos) && CanTakeGate(me) && (GateOpen || ChallengePhase == RoomPhase.Intro || RoomActive);
            if (toGate)
            {
                goal = PortalPos;
                near = Challenges.PortalR * 0.4f;
            }
            else if (!InPocket(me.Pos))
                return;
            else if (ChallengePhase == RoomPhase.Won)
            {
                var mine = MyLoot;  // take their "?" card (and the room kit card)
                if (mine == null)
                    return;
                if (MyLootInReach != null)
                {
                    if (MathX.Fmod(botT, 0.5f) < tickDt + 0.001f)
                        ResolveLoot(true);
                    move = V2.Zero;
                    return;
                }
                goal = mine.Pos;
                near = 10f;
            }
            else if (RoomActive && ChallengeNow == ChallengeKind.HoldZones && ZoneIndex < Challenges.ZoneCount)
            {
                goal = RoomZones[ZoneIndex];
                near = Challenges.ZoneR * 0.5f;
            }
            else if (RoomActive && ChallengeNow == ChallengeKind.Defend)
            {
                goal = CrystalPos;
                near = 240f;
            }
            if (!goal.HasValue)
                return;
            if (me.Pos.FartherThan(goal.Value, near))
                move = (goal.Value - me.Pos).LimitLength(1f);
            else if (toGate)
                move = V2.Zero;  // stay on it
            else if (ChallengeNow == ChallengeKind.HoldZones)
                move *= 0.3f;    // dodge a little, but stay on it
        }

        // --- The room's own enemies: the Gatekeeper and the shadows --------------------------------------------------

        public const float GateRange = 260f, GateDash = 720f, GateWindup = 0.9f, GateDashTime = 0.45f;
        public const float ShadowRange = 300f, ShadowMeleeRange = 70f, ShadowBlink = 130f;

        /// What the Warden would have at this wave against this party: a boss's health, growth and build boost.
        public float BossEquivalentHp(int wave)
        {
            float late = LateBossBoost(wave);
            return SpawnHp(EnemyType.Warden, wave) * Math.Max(late, BossPowerScale()) / late;
        }

        /// A shadow's health: its share of the Warden, as if its player were alone (each player fights their own).
        float ShadowHp(Player p) => SpawnHp(EnemyType.Shadow, Wave) / PartyHpScale(true) * PartyHpScale(true, 1);

        Player CopyOf(Enemy e)
        {
            int id;
            Player p;
            return ShadowOf.TryGetValue(e.Id, out id) && Players.TryGetValue(id, out p) ? p : null;
        }

        V2 RoomMove(Enemy e, V2 tpos, V2 dir, float dist, ref float speed)
        {
            if (e.Type == EnemyType.Gatekeeper)
            {
                if (e.Phase == 2)
                {
                    speed = GateDash;
                    return V2.FromAngle(e.Facing);
                }
                return e.Phase == 0 ? KeepDistance(dir, dist, GateRange) + dir.Orthogonal() * e.Strafe * 0.5f : V2.Zero;
            }
            // A shadow: in close with a melee weapon, else at range, always on the move.
            var p = CopyOf(e);
            bool melee = p != null && p.Weapon.Melee;
            return melee ? (dist > ShadowMeleeRange ? dir : V2.Zero) + dir.Orthogonal() * e.Strafe * 0.4f
                : KeepDistance(dir, dist, ShadowRange) + dir.Orthogonal() * e.Strafe * 0.8f;
        }

        /// The Gatekeeper's attacks, in turn: a ring of shots with a gap, three aimed fans, and a charge that ends in a
        /// burst. Below half health it attacks a third faster and rings twice.
        void RoomSpecial(Enemy e, V2 tpos, float dt)
        {
            if (e.Type == EnemyType.Shadow)
            {
                e.PhaseT -= dt;
                if (e.PhaseT <= 0f)  // a sidestep, like a dash
                {
                    e.PhaseT = Rand(2.2f, 3.8f);
                    V2 side = (tpos - e.Pos).Normalized().Orthogonal() * (rng.NextDouble() < 0.5 ? -1f : 1f);
                    var from = e.Pos;
                    e.Pos = ClampToArena(e.Pos + side * ShadowBlink, e.Radius);
                    BroadcastFx(FxKind.Ring, from, Defs.Get(EnemyType.Shadow).Color, 30f, 0.3f, Sfx.Blink);
                }
                return;
            }
            bool enraged = e.Hp < e.MaxHp * 0.5f;
            float aim = (tpos - e.Pos).Angle;
            switch (e.Phase)
            {
                case 0:
                    e.T2 -= dt * (enraged ? 1.35f : 1f);
                    if (e.T2 > 0f)
                        break;
                    int attack = (int)e.Ang % 3;
                    e.Ang += 1f;
                    if (attack == 0)
                    {
                        GateRing(e);
                        if (enraged)
                        {
                            e.Phase = 4;  // the second ring, a moment later
                            e.PhaseT = 0.55f;
                        }
                        e.T2 = 2.4f;
                    }
                    else if (attack == 1)
                    {
                        e.Phase = 3;
                        e.SquadSlot = enraged ? 4 : 3;  // fans to go
                        e.PhaseT = 0f;
                    }
                    else
                    {
                        e.Phase = 1;
                        e.PhaseT = GateWindup;
                        e.Facing = aim;
                        Sounds.Add(Sfx.BossCharge);
                    }
                    break;
                case 1:  // winding up the charge, its line shown
                    e.PhaseT -= dt;
                    if (e.PhaseT <= 0f)
                    {
                        e.Phase = 2;
                        e.PhaseT = GateDashTime;
                        Sounds.Add(Sfx.BossWhoosh);
                    }
                    break;
                case 2:  // charging
                    e.PhaseT -= dt;
                    if (e.PhaseT <= 0f)
                    {
                        int n = enraged ? 18 : 14;
                        EnemyRing(e, n, e.Facing, 190f, Defs.SmallShot);
                        BroadcastFx(FxKind.Ring, e.Pos, Defs.Get(EnemyType.Gatekeeper).Color, 120f, 0.4f, Sfx.BossSlam);
                        e.Phase = 0;
                        e.T2 = 2.1f;
                    }
                    break;
                case 3:  // aimed fans
                    e.PhaseT -= dt;
                    if (e.PhaseT <= 0f)
                    {
                        for (int i = 0; i < 5; i++)
                            EnemyShot(e, aim + (i - 2) * 0.16f, 260f, Defs.FastShot);
                        e.SquadSlot--;
                        e.PhaseT = 0.32f;
                        if (e.SquadSlot <= 0)
                        {
                            e.Phase = 0;
                            e.T2 = 2.2f;
                        }
                    }
                    break;
                case 4:  // the enraged second ring
                    e.PhaseT -= dt;
                    if (e.PhaseT <= 0f)
                    {
                        GateRing(e);
                        e.Phase = 0;
                    }
                    break;
            }
        }

        /// A ring of big shots with a gap of four, the gap somewhere new each time.
        void GateRing(Enemy e)
        {
            const int n = 24;
            int gap = rng.Next(n);
            EnemyRing(e, n, 0f, 150f, Defs.BigShot, MathX.Tau * (gap + 1.5f) / n, 1.75f * MathX.Tau / n);  // (four slots open from slot `gap`)
            Sounds.Add(Sfx.BossPulse);
        }

        /// The room's enemies' shots (EnemyFire). A shadow fires its player's way: a fan as wide as their extra shots,
        /// or, with a melee weapon, a short-lived slash up close.
        bool RoomFire(Enemy e, V2 tpos, float aim)
        {
            if (e.Type == EnemyType.Gatekeeper)
            {
                e.FireT = 99f;  // its attacks are its Special
                return true;
            }
            var p = CopyOf(e);
            if (p == null)
            {
                e.FireT = 1f;
                return true;
            }
            if (p.Weapon.Melee)
            {
                if (e.Pos.FartherThan(tpos, ShadowMeleeRange + 60f))
                {
                    e.FireT = 0.2f;
                    return true;
                }
                for (int i = 0; i < 7; i++)
                {
                    V2 dir = V2.FromAngle(aim + (i - 3) * 0.2f);
                    var b = SpawnBullet(Defs.SmallShot, e.Pos + dir * e.Radius, dir * 380f, 0f, 0.35f, Defs.BulletDamage(Defs.SmallShot), 0);
                    b.Source = e.Type;
                }
                e.FireT = 0.95f;
                Sounds.Add(Sfx.SwingLight);
                return true;
            }
            int shots = Math.Min(5, 1 + p.Stats.ExtraShots + p.Stats.Fan);
            for (int i = 0; i < shots; i++)
                EnemyShot(e, aim + (i - (shots - 1) / 2f) * 0.14f, 300f, Defs.FastShot);
            e.FireT = Math.Max(0.6f, Math.Min(1.6f, p.Weapon.FireInterval * 2.5f));
            return true;
        }

        /// The snapshot's room block: everyone draws the portal and the room from this.
        void SyncRoom(NetSync s)
        {
            int room = (int)ChallengePhase, kind = (int)ChallengeNow, zone = ZoneIndex;
            s.Byte(ref room);
            s.Byte(ref kind);
            ChallengePhase = (RoomPhase)room;
            ChallengeNow = (ChallengeKind)kind;
            if (ChallengePhase == RoomPhase.None)
                return;
            s.Float(ref RoomT);
            s.Float(ref RoomClock);
            s.Vec(ref PortalPos);
            int ins = RoomIn.Count;
            s.Byte(ref ins);
            if (s.Reading)
                RoomIn.Clear();
            for (int i = 0; i < ins; i++)
            {
                int id = s.Reading ? 0 : RoomIn[i];
                s.Byte(ref id);
                if (s.Reading)
                    RoomIn.Add(id);
            }
            s.Vec(ref CrystalPos);
            s.Float(ref CrystalHp);
            s.Float(ref CrystalMax);
            s.Vec(ref AltarPos);
            s.Int(ref RoomKills);
            s.Int(ref RoomGoal);
            s.Byte(ref zone);
            ZoneIndex = zone;
            s.Float(ref ZoneFill);
            for (int i = 0; i < RoomZones.Length; i++)
                s.Vec(ref RoomZones[i]);
            int shadows = ShadowOf.Count;
            s.Byte(ref shadows);
            if (s.Reading)
            {
                ShadowOf.Clear();
                for (int i = 0; i < shadows; i++)
                {
                    int id = 0, of = 0;
                    s.Int(ref id);
                    s.Byte(ref of);
                    ShadowOf[id] = of;
                }
            }
            else
                foreach (var kv in ShadowOf)
                {
                    int id = kv.Key, of = kv.Value;
                    s.Int(ref id);
                    s.Byte(ref of);
                }
        }
    }
}
