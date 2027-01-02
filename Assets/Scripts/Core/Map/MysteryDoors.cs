using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;

namespace Arena
{
    /// A door that just opened, for the look (Game.MysteryOpened): when (AnimT) and the rooms it added (Expanded[RoomsFrom..RoomsTo)).
    public struct MysteryReveal
    {
        public MysteryDoor Door;
        public float At;
        public int RoomsFrom, RoomsTo;
    }

    /// A sealed door on the Expanding arena's outer wall (Docs/MysteryDoors.md): a room is rolled behind it but hidden; any player pays
    /// vectors to open it, any time. Synced in Msg.ExpandState (after the breach event's mark); the room behind stays on the host.
    public struct MysteryDoor
    {
        public short X, Y;     // the door's middle, on the wall it will open in
        public bool Vertical;  // the wall runs up and down
        public short Price;    // vectors to open it
        public int Saver;      // the player who saved it from expiring (0: nobody)
        public MysteryTier Tier;  // with one kind of door (Mystery.Tiers off): III is a red door, I any other; else its risk band, shown on the door
        /// A red door (Docs/OneCellRooms.md): elites and a relic behind it, and its "?" is red to say so.
        public bool Red => !Mystery.Tiers && Tier == MysteryTier.III;
        public V2 Pos => new V2(X, Y);
    }

    /// A mystery door's risk band (owner Dec 3): danger and reward rise together. The door shows it; what's behind stays hidden.
    /// I: a small room (its placed enemies, or a vendor now and then). II: a medium room or a hallway, guards round its chests.
    /// III: a medium room or a hallway whose placed enemies have elites, and a sure chest.
    public enum MysteryTier : byte { I, II, III }

    /// The room behind a mystery door (host only, never sent; owner Nov 17): a small or medium square or rectangle, or a long hallway.
    public enum MysteryRoom : byte { Small, Medium, Hallway }

    /// What is in it (host only, never sent): enemies (most square rooms), nothing but its chests (rarer), a shop, an Arms Dealer or a Medic (small
    /// rooms only), or a tier II hallway's guards and chests (Chest).
    public enum MysteryKind : byte { Enemies, Empty, Shop, BlackMarket, Chest, Arms, Medic }  // (BlackMarket: retired Dec 2, kept so the codes stay the same; the Relic Gauntlet, once last, was removed Dec 9)

    /// The rules of mystery doors.
    public static class Mystery
    {
        /// Retired (owner Jan 2 2027, Docs/OneCellRooms.md): doors in three tiers, each with its own price, room sizes and contents. Off: one kind
        /// of door, one price, always one cell; now and then a red one. The tiers' code stays until the owner says to delete it (its tests turn this on).
        public static bool Tiers = false;
        public const int Price = 20;           // what a door costs, red or not (before the wave's rise: Shop.cs Priced)
        public const int RedOdds = 12;         // % of doors that are red: RedElites of its enemies are elites, and its best chest is a Relic chest
        public const int RedElites = 2;

        public const int AmbushBase = 4, AmbushMax = 10;  // a medium room's enemies: this many, +1 every 5 waves, at most AmbushMax
        /// A vendor behind the door (shop, Arms Dealer, Medic): open as soon as it's bought, even in the break (ArrivingRooms.cs).
        public static bool IsVendor(MysteryKind k) => k == MysteryKind.Shop || k == MysteryKind.Arms || k == MysteryKind.Medic || k == MysteryKind.BlackMarket;
        public const int SmallPack = 15;                   // a small (tier I) room: a pack of this many of the faction's basic enemy, grouped (owner Nov 19: 25; tiers Dec 3: 15)
        public const int TierThreeElites = 2;              // a tier III enemy room: this many of its placed enemies are elites

        /// Tier weights (owner Dec 3; first guess 45 / 35 / 20, then fewer tier I doors after the bot run): I 35, II 40, III 25.
        static readonly int[] TierWeights = { 35, 40, 25 };
        /// Each tier's price before the wave's rise (Shop.cs Priced; was 8 / 16 / 26, raised after the bot run: vectors weren't scarce): I 8, II 20, III 34.
        static readonly int[] TierPrices = { 8, 20, 34 };
        /// The room a tier holds: II a medium room 70 or a hallway 30; III a medium room 65 or a hallway 35 (both the tier III enemies and sure chest). I is always small.
        static readonly int[] TierTwoRooms = { 0, 70, 30 }, TierThreeRooms = { 0, 65, 35 };
        /// A tier III room's sure chest: Upgrade 8 or Relic 3 (Upgrade or rarer, RoomChestWeights).
        static readonly int[] TierThreeChests = { 8, 3 };
        static readonly ChestKind[] TierThreeChestKinds = { ChestKind.Upgrade, ChestKind.Relic };
        /// What a small room holds: enemies 88 (never empty), shop 4, Arms Dealer 4, Medic 4. A tier II medium room: enemies 78, empty 22.
        static readonly int[] SmallWeights = { 88, 4, 4, 4 }, MediumWeights = { 78, 22 };
        static readonly MysteryKind[] SmallKinds = { MysteryKind.Enemies, MysteryKind.Shop, MysteryKind.Arms, MysteryKind.Medic };

        static int Pick(DetRandom rg, int[] w)
        {
            int total = 0;
            foreach (int x in w) total += x;
            int roll = rg.Int(total);
            for (int k = 0; k < w.Length; k++)
            {
                if (roll < w[k]) return k;
                roll -= w[k];
            }
            return 0;
        }

        /// A new door's tier, seeded (the same on every machine).
        public static MysteryTier TierFor(int seed, int wave, int n)
        {
            var rg = new DetRandom(seed * 6271 + wave * 433 + n * 61 + 11);
            return Tiers ? (MysteryTier)Pick(rg, TierWeights) : rg.Int(100) < RedOdds ? MysteryTier.III : MysteryTier.I;
        }

        /// What a door of this tier costs, before the wave's rise (all the same with the tiers off).
        public static int PriceForTier(MysteryTier t) => Tiers ? TierPrices[(int)t] : Price;

        /// Which of its contents the room behind takes (`ExpansionRoom.Tier`: 1-3): the door's tier; with the tiers off a red door the ones drawn for
        /// tier III, any other the ones for I or II, so every version the owner drew still turns up. A room with none takes its own contents.
        public static byte ContentsOf(MysteryTier t, int seed) => (byte)(Tiers ? (int)t + 1 : t == MysteryTier.III ? 3 : 1 + new DetRandom(seed).Int(2));

        /// The room behind a door of this tier, seeded: I small; II medium or a hallway; III medium or a hallway.
        public static MysteryRoom RoomFor(int seed, int wave, int n, MysteryTier tier) =>
            !Tiers || tier == MysteryTier.I ? MysteryRoom.Small : (MysteryRoom)Pick(new DetRandom(seed * 7121 + wave * 389 + n * 53 + 3), tier == MysteryTier.II ? TierTwoRooms : TierThreeRooms);

        /// What is in it, seeded. I: a pack, or a vendor now and then (never empty, owner Nov 19). II: a medium room's enemies and chests, or its chests alone,
        /// a hallway's guards and chests. III: a medium room's or a hallway's enemies (the Relic Gauntlet hallway: removed Dec 9). Without enemies (round a boss) a medium room that
        /// rolled them is empty (a tier III one keeps its sure chest); a small room keeps its pack.
        public static MysteryKind KindFor(int seed, int wave, int n, MysteryRoom room, bool enemies, MysteryTier tier)
        {
            var rg = new DetRandom(seed * 5167 + wave * 211 + n * 89 + 7);
            if (!Tiers && tier == MysteryTier.III)
                return MysteryKind.Enemies;  // (a red door is never a vendor)
            MysteryKind k = room == MysteryRoom.Small ? SmallKinds[Pick(rg, SmallWeights)]
                : tier == MysteryTier.III ? MysteryKind.Enemies
                : room == MysteryRoom.Hallway ? MysteryKind.Chest : (MysteryKind)Pick(rg, MediumWeights);
            return k == MysteryKind.Enemies && !enemies && room != MysteryRoom.Small ? MysteryKind.Empty : k;
        }

        /// A tier III room's sure chest: Upgrade or rarer (a red door's: always a Relic chest).
        public static ChestKind TierThreeChest(DetRandom rg) => Tiers ? TierThreeChestKinds[Pick(rg, TierThreeChests)] : ChestKind.Relic;

        /// The grid pieces a room comes as: small one cell (a shop, Arms Dealer or Medic always one cell), medium a domino, a corner or a
        /// square, T, S or L tetromino, the hallway a line of 3 or 4. Every piece shape can come from a door (owner Nov 18).
        public static PieceShape[] PiecesOf(MysteryRoom r) =>
            r == MysteryRoom.Small ? new[] { PieceShape.Mono }
            : r == MysteryRoom.Medium ? new[] { PieceShape.Domino, PieceShape.TriL, PieceShape.TetO, PieceShape.TetT, PieceShape.TetS, PieceShape.TetL }
            : new[] { PieceShape.TriI, PieceShape.TetI };

        /// What a door costs: by the cells behind it (you don't pick its shape or spot): 9 for one cell, 24 for four.
        public static int PriceForCells(int cells) => PriceBase + PricePerCell * cells;

        /// How many enemies a room of this size holds at this wave.
        public static int AmbushCount(int wave, MysteryRoom r = MysteryRoom.Medium)  // (the old sprung ambush's count, SpringAmbush)
        {
            int n = Math.Min(AmbushMax, AmbushBase + wave / 5);
            return r == MysteryRoom.Small ? SmallPack : n;
        }

        /// Where a hallway's chest goes: the middle of its far end, 70 px in.
        public static V2 FarEnd(ExpansionRoom r, V2 door)
        {
            V2 mid = new V2((r.X + r.X1) / 2f, (r.Y + r.Y1) / 2f);
            if (r.W > r.H)
                return new V2(door.X < mid.X ? r.X1 - 70f : r.X + 70f, mid.Y);
            return new V2(mid.X, door.Y < mid.Y ? r.Y1 - 70f : r.Y + 70f);
        }

        public const int BotReserve = 10;      // a bot keeps this many vectors back for building when it opens a door (a tier III one: twice that)
        public const float BotTierTwoHealth = 0.4f, BotTierThreeHealth = 0.7f;  // a bot's health share it needs to open a tier II / III door

        /// Does a bot dare a door of this tier (Docs/MysteryDoors.md tiers step 4)? I always; II with BotTierTwoHealth of its health;
        /// III with BotTierThreeHealth and at least two players standing (elites and a full room are a team's job).
        public static bool BotDares(MysteryTier t, float health, int standing) =>
            t == MysteryTier.I || (t == MysteryTier.II ? health >= BotTierTwoHealth : health >= BotTierThreeHealth && standing >= 2);

        /// The vectors a bot keeps back when it opens a door of this tier.
        public static int BotReserveFor(MysteryTier t) => t == MysteryTier.III ? 2 * BotReserve : BotReserve;

        /// A bot with this many vectors to spare past a door's price and reserve goes for the highest tier it dares, not the nearest door.
        public const int BotRich = 40;
        public const int PriceBase = 4, PricePerCell = 5;  // a door's price (PriceForCells)
        public const int Cap = 3;              // doors on the map at once
        public const float UseRange = 150f;    // stand this close to open or save one
        public const float NearTeam = 600f;    // a new door rolls this close to a standing player when it can (reachable in one build break)
        public const float Behind = 30f;       // the planned room has floor this far behind the door's wall

        /// How many new doors a cleared wave rolls: 2 or 3 (was 1 or 2; owner Dec 3: bots opened 4 doors in 10 waves and hoarded), seeded (the same on every machine).
        public static int NewDoors(int seed, int wave) => 2 + new DetRandom(seed * 4421 + wave * 613 + 29).Int(2);
    }

    public partial class Game
    {
        /// The sealed doors on the map (synced in Msg.ExpandState).
        public readonly List<MysteryDoor> MysteryDoors = new List<MysteryDoor>();

        /// Every game, for the look: doors that just opened, when (AnimT) and the rooms they added (Game/MysteryDoorLook.cs: the reveal and the Twin Trace).
        public readonly List<MysteryReveal> MysteryOpened = new List<MysteryReveal>();
        public const float RevealTime = 2.8f;  // (the door, the trace, the Tile build and the warp-in: Game/MysteryDoorLook.cs)

        /// True while a mystery door's reveal still plays over the room at `p`: its sleepers wait for it (TickDormant), so nothing
        /// moves before the enemies have warped in.
        public bool MysteryRevealing(V2 p)
        {
            if (MysteryOpened.Count == 0 || !ExpandingOn)
                return false;
            int room = CurrentWorld.AreaAt(p) - 1;  // (area i is room i - 1)
            foreach (var rv in MysteryOpened)
                if (room >= rv.RoomsFrom && room < rv.RoomsTo && AnimT >= rv.At && AnimT - rv.At < RevealTime)
                    return true;
            return false;
        }

        /// Doors that were in `before` and are gone now, with a doorway where they stood, just opened (an expired one leaves only wall);
        /// `roomsFrom`: Expanded.Count before the map changed (the rooms from there on came with the door).
        void NoteOpenedDoors(List<MysteryDoor> before, int roomsFrom)
        {
            MysteryOpened.RemoveAll(rv => AnimT - rv.At > RevealTime);
            if (before.Count == 0 || !ExpandingOn)
                return;
            var w = ExpansionWorld;
            foreach (var d in before)
            {
                if (MysteryDoors.Exists(o => o.X == d.X && o.Y == d.Y))
                    continue;
                foreach (var wd in w.Doors.Concat(w.Arrivals))  // (bought in the break, its door is sealed till the wave: ArrivingRooms.cs)
                    if (wd.Pos.CloserThan(d.Pos, 2f))
                    {
                        MysteryOpened.Add(new MysteryReveal { Door = d, At = AnimT, RoomsFrom = Math.Min(roomsFrom, Expanded.Count), RoomsTo = Expanded.Count });
                        break;
                    }
            }
        }

        /// Host only: the room behind each door (same index as MysteryDoors) and the point just behind its wall.
        readonly List<SurpriseOption> mysteryPlans = new List<SurpriseOption>();
        readonly List<V2> mysteryBehind = new List<V2>();
        readonly List<MysteryKind> mysteryKinds = new List<MysteryKind>();
        readonly List<V2> ambushPending = new List<V2>();  // enemy rooms opened between waves: their enemies come as the wave starts
        readonly List<MysteryRoom> ambushSizes = new List<MysteryRoom>();
        float ambushHoldT;  // host: a breach wave's warning is playing (everyone held still): the pending ambushes wait it out
        int mysteryMapCount = -1;  // Expanded.Count when the plans were last checked against the map

        void ResetMysteryDoors()
        {
            MysteryDoors.Clear();
            mysteryPlans.Clear();
            mysteryBehind.Clear();
            mysteryKinds.Clear();
            ambushPending.Clear();
            ambushSizes.Clear();
            ambushHoldT = 0f;
            MysteryOpened.Clear();
            mysteryMapCount = -1;
        }

        void RemoveMysteryDoor(int i)
        {
            MysteryDoors.RemoveAt(i);
            if (i < mysteryPlans.Count) mysteryPlans.RemoveAt(i);
            if (i < mysteryBehind.Count) mysteryBehind.RemoveAt(i);
            if (i < mysteryKinds.Count) mysteryKinds.RemoveAt(i);
        }

        /// The door of a planned room: where its walls meet the map (the first plain door the new rooms share with the old ones), and
        /// the point just behind it, inside the new room. False if the plan has no such door.
        bool MysteryDoorOf(SurpriseOption plan, out MysteryDoor door, out V2 behind)
        {
            door = default(MysteryDoor);
            behind = default(V2);
            var all = new List<ExpansionRoom>(Expanded);
            all.AddRange(plan.Rooms);
            var w = Expansion.Build(all, Openings, Links, Nodes, CoreLayout);
            int oldAreas = Expanded.Count + 1;  // (area 0 is the hub, area i is Expanded[i - 1])
            foreach (var d in w.Doors.Concat(w.Arrivals))  // (a door onto an arriving room is sealed for now, but it's still the spot: ArrivingRooms.cs)
            {
                bool aOld = d.A < oldAreas, bOld = d.B < oldAreas;
                if (aOld == bOld || d.Width > 0f)
                    continue;
                int fresh = aOld ? d.B : d.A;
                var a = w.Areas[fresh];
                V2 inside = a.Contains(d.Pos + d.Across * Mystery.Behind) ? d.Pos + d.Across * Mystery.Behind : d.Pos - d.Across * Mystery.Behind;
                door = new MysteryDoor { X = (short)Math.Round(d.Pos.X), Y = (short)Math.Round(d.Pos.Y), Vertical = d.Vertical, Price = (short)Math.Min(short.MaxValue, Priced(plan.Price)) };  // (risen with the wave: Shop.cs Priced)
                behind = inside;
                return true;
            }
            return false;
        }

        /// A door with its tier and the tier's price (risen with the wave: Shop.cs Priced).
        MysteryDoor Tiered(MysteryDoor d, MysteryTier tier)
        {
            d.Tier = tier;
            d.Price = (short)Math.Min(short.MaxValue, Priced(Mystery.PriceForTier(tier)));
            return d;
        }

        /// Would this plan sit on (or crowd) another door's planned room, or put its door next to another one?
        bool MysteryClashes(SurpriseOption plan, MysteryDoor door, int skip)
        {
            for (int i = 0; i < MysteryDoors.Count; i++)
            {
                if (i == skip)
                    continue;
                if (MysteryDoors[i].Pos.CloserThan(door.Pos, 400f))
                    return true;
                if (i < mysteryPlans.Count)
                    foreach (var q in plan.Rooms)
                        foreach (var e in mysteryPlans[i].Rooms)
                            if (q.X < e.X1 + Expansion.Step && e.X < q.X1 + Expansion.Step && q.Y < e.Y1 + Expansion.Step && e.Y < q.Y1 + Expansion.Step)
                                return true;
            }
            return TouchesPlannedEventRoom(plan.Rooms);
        }

        /// Host, when a wave is cleared: the doors nobody saved expire, then 1 or 2 new ones are rolled (up to Mystery.Cap). Each is a
        /// surprise shape set against the map's outer wall (Expansion.SurpriseOptions, seeded), kept apart from the other doors.
        void RollMysteryDoors()
        {
            if (!IsHost || !ExpandingOn || !ModeRules.RunEvents)
                return;
            int expired = 0;
            for (int i = MysteryDoors.Count - 1; i >= 0; i--)
                if (MysteryDoors[i].Saver == 0 || !Players.ContainsKey(MysteryDoors[i].Saver))
                {
                    RemoveMysteryDoor(i);
                    expired++;
                }
            if (expired > 0)
                DoLog("mystery doors: " + expired + " expired");
            if ((Wave >= LastWave && !Endless) || Expansion.BoughtCount(Expanded) > Expansion.MaxRooms - 2 || CellsLeft == 0)
            {
                BroadcastExpansion();
                return;
            }
            int want = Math.Min(Mystery.NewDoors(expandSeed, Wave), Mystery.Cap - MysteryDoors.Count);
            var rg = new DetRandom(expandSeed * 3301 + Wave * 977 + Expanded.Count);
            bool enemies = !BossNow && !BossNext;  // (round a boss the rooms come empty)
            for (int n = 0; n < want; n++)
            {
                var tier = Mystery.TierFor(expandSeed, Wave, n + Expanded.Count * 7);
                var room = Mystery.RoomFor(expandSeed, Wave, n + Expanded.Count * 7, tier);
                var kind = Mystery.KindFor(expandSeed, Wave, n + Expanded.Count * 7, room, enemies, tier);
                var pieces = Mystery.PiecesOf(room);  // (the room behind is a piece on the lattice, a vendor one cell; owner Nov 18)
                int nShapes = pieces.Length;
                int first = rg.Int(nShapes);
                bool placed = false;
                for (int t = 0; t < nShapes && !placed; t++)
                {
                    if (Expansion.PieceShapeCells(pieces[(first + t) % pieces.Length]) > CellsLeft)
                        continue;  // (never a room bigger than the cells left: Docs/BuffRooms.md)
                    var opts = NearTheTeam(Expansion.GridMysteryOptions(Expanded, pieces[(first + t) % pieces.Length]));
                    int top = Math.Min(opts.Count, 8);  // (the best spots: closing loops, not stretching the map)
                    int start = rg.Int(Math.Max(1, top));
                    for (int k = 0; k < opts.Count && !placed; k++)
                    {
                        var o = opts[(start + k) % opts.Count];
                        MysteryDoor d; V2 behind;
                        if (!MysteryDoorOf(o, out d, out behind) || MysteryClashes(o, d, -1))
                            continue;
                        d = Tiered(d, tier);
                        MysteryDoors.Add(d);
                        mysteryPlans.Add(o);
                        mysteryBehind.Add(behind);
                        mysteryKinds.Add(kind);
                        placed = true;
                        DoLog((d.Red ? "red " : "") + "mystery door at " + d.X + "," + d.Y + ": " + (Mystery.Tiers ? "tier " + tier + ", " : "") + Expansion.SurpriseName(o.Shape) + ", " + kind + ", for " + d.Price + " vectors");
                    }
                }
            }
            mysteryMapCount = Expanded.Count;
            BroadcastExpansion();
        }

        /// A door's spots, those within Mystery.NearTeam of a standing player first (in their order), so the team can reach it in the
        /// build break; the rest after them, still a fallback when none is near.
        List<SurpriseOption> NearTheTeam(List<SurpriseOption> opts)
        {
            var near = new List<SurpriseOption>();
            var far = new List<SurpriseOption>();
            foreach (var o in opts)
            {
                MysteryDoor d; V2 behind;
                bool close = false;
                if (MysteryDoorOf(o, out d, out behind))
                    foreach (var p in Players.Values)
                        if (!p.Downed && p.Pos.CloserThan(d.Pos, Mystery.NearTeam))
                            close = true;
                (close ? near : far).Add(o);
            }
            if (near.Count == 0)
                return opts;
            near.AddRange(far);
            return near;
        }

        /// Host, every tick: when the map changed (a room drawn, a gift), each door's room is checked again. One that no longer fits is
        /// re-planned behind the same spot (any shape that fits there); a door with no room left behind it goes.
        void TickMysteryDoors()
        {
            if (!IsHost || MysteryDoors.Count == 0 || mysteryMapCount == Expanded.Count)
                return;
            mysteryMapCount = Expanded.Count;
            bool changed = false;
            for (int i = MysteryDoors.Count - 1; i >= 0; i--)
            {
                SurpriseOption? plan = StillFits(i);
                if (!plan.HasValue)
                {
                    DoLog("mystery door at " + MysteryDoors[i].X + "," + MysteryDoors[i].Y + " is gone: no room fits behind it now");
                    RemoveMysteryDoor(i);
                    changed = true;
                    continue;
                }
                MysteryDoor d; V2 behind;
                if (!MysteryDoorOf(plan.Value, out d, out behind))
                {
                    RemoveMysteryDoor(i);
                    changed = true;
                    continue;
                }
                d.Saver = MysteryDoors[i].Saver;
                d = Tiered(d, MysteryDoors[i].Tier);
                changed |= d.X != MysteryDoors[i].X || d.Y != MysteryDoors[i].Y || d.Price != MysteryDoors[i].Price;
                MysteryDoors[i] = d;
                mysteryPlans[i] = plan.Value;
                mysteryBehind[i] = behind;
            }
            if (changed)
                BroadcastExpansion();
        }

        /// The room behind door i on today's map: its plan if that is still legal, else the best that fits through the same spot.
        SurpriseOption? StillFits(int i)
        {
            var plan = mysteryPlans[i];
            int cells = 0;
            foreach (var q in plan.Rooms)
                cells += Expansion.CellsOf(q);
            if (cells > CellsLeft)
                return null;  // (the map's cells went to other rooms)
            // (the piece behind the door: kept while nothing sits on it; no re-plan, another spot would leave the lattice look)
            foreach (var q in plan.Rooms)
                foreach (var r in Expanded)
                    if (q.X < r.X1 && r.X < q.X1 && q.Y < r.Y1 && r.Y < q.Y1)
                        return null;
            return plan;
        }

        /// The door a player at p can work (closest within Mystery.UseRange), or -1.
        public int MysteryNear(V2 p)
        {
            int best = -1;
            float bestD = Mystery.UseRange;
            for (int i = 0; i < MysteryDoors.Count; i++)
            {
                float d = MysteryDoors[i].Pos.DistanceTo(p);
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        /// The door this player has saved, or -1.
        public int MysterySavedBy(int id) => MysteryDoors.FindIndex(d => d.Saver == id);

        /// This game's player opens (G) or saves (X) the door they stand by. The host decides.
        public void UseMysteryDoor(bool save)
        {
            if (Me == null || Me.Downed)
                return;
            int i = MysteryNear(Me.Pos);
            if (i < 0)
                return;
            if (IsHost)
            {
                HostMysteryDoor(MyId, MysteryDoors[i].X, MysteryDoors[i].Y, save);
                return;
            }
            var w = Proto.Begin(Msg.MysteryDoor);
            w.Write(MysteryDoors[i].X); w.Write(MysteryDoors[i].Y); w.Write(save);
            session.SendToHost(Proto.End(w));
        }

        public void OnMysteryDoor(int peer, BinaryReader r) => HostMysteryDoor(peer, r.ReadInt16(), r.ReadInt16(), r.ReadBoolean());

        /// Host: a player at the door (x, y) saves it (one door per player; saving another moves the save, saving your own again lifts it)
        /// or pays to open it.
        void HostMysteryDoor(int id, short x, short y, bool save)
        {
            Player p;
            if (!IsHost || !Players.TryGetValue(id, out p) || p.Downed)
                return;
            int i = MysteryDoors.FindIndex(d => d.X == x && d.Y == y);
            if (i < 0 || p.Pos.FartherThan(MysteryDoors[i].Pos, Mystery.UseRange + 40f))
                return;
            SaveOrOpenMysteryDoor(p, i, save);
        }

        /// Host: save door i for p (one per player; saving another moves the save, saving your own again lifts it) or pay to open it.
        void SaveOrOpenMysteryDoor(Player p, int i, bool save)
        {
            int id = p.Id;
            var door = MysteryDoors[i];
            if (save)
            {
                if (door.Saver != 0 && door.Saver != id && Players.ContainsKey(door.Saver))
                    return;  // (someone else's save)
                bool lift = door.Saver == id;
                for (int k = 0; k < MysteryDoors.Count; k++)
                    if (MysteryDoors[k].Saver == id)
                    {
                        var o = MysteryDoors[k]; o.Saver = 0; MysteryDoors[k] = o;
                    }
                if (!lift)
                {
                    door.Saver = id;
                    MysteryDoors[i] = door;
                }
                DoLog(p.Name + (lift ? " lets a mystery door go" : " saves a mystery door"));
                Sounds.Add(Sfx.Pick);
                BroadcastExpansion();
                return;
            }
            OpenMysteryDoor(p, i);
        }

        /// The build map: this game's player opens (a click) or saves (a right click) the sealed door at index i from wherever they stand
        /// (a build round only). The host decides.
        public void BuyMysteryDoor(int i, bool save = false)
        {
            if (Me == null || Me.Downed || i < 0 || i >= MysteryDoors.Count)
                return;
            if (IsHost)
            {
                HostMysteryBuy(MyId, MysteryDoors[i].X, MysteryDoors[i].Y, save);
                return;
            }
            var w = Proto.Begin(Msg.MysteryBuy);
            w.Write(MysteryDoors[i].X); w.Write(MysteryDoors[i].Y); w.Write(save);
            session.SendToHost(Proto.End(w));
        }

        public void OnMysteryBuy(int peer, BinaryReader r) => HostMysteryBuy(peer, r.ReadInt16(), r.ReadInt16(), r.ReadBoolean());

        /// Host: a buy or save from the build map: no walk to the door, but only while the build round is open.
        void HostMysteryBuy(int id, short x, short y, bool save)
        {
            Player p;
            if (!IsHost || !ExpandOpen || !Players.TryGetValue(id, out p) || p.Downed)
                return;
            int i = MysteryDoors.FindIndex(d => d.X == x && d.Y == y);
            if (i >= 0)
                SaveOrOpenMysteryDoor(p, i, save);
        }

        /// Host: the door opens if the player can pay. Mid-wave only once the rooms are up (the first room raises them between waves).
        bool OpenMysteryDoor(Player p, int i, bool free = false)
        {
            if (State == MatchState.Fighting && !RoomsUp)
                return false;
            var plan = StillFits(i);
            if (!plan.HasValue)
            {
                RemoveMysteryDoor(i);
                BroadcastExpansion();
                return false;
            }
            int price = free ? 0 : MysteryDoors[i].Price;  // (what the door shows: its plan's price as it was rolled, Priced; the F1 dock's FORCE OPEN: free, DevTools.cs)
            if (price > SpendableVectors(p))
            {
                DoLog("mystery door refused: needs " + price + " vectors, " + p.Name + " has " + p.Vectors);
                return false;
            }
            PayVectors(p, price);
            MysteryDoorsOpened++;
            MysteryVectorsSpent += price;
            MysteryOpenedByTier[(int)MysteryDoors[i].Tier]++;
            var kind = i < mysteryKinds.Count ? mysteryKinds[i] : MysteryKind.Empty;
            var tier = MysteryDoors[i].Tier;
            var at0 = plan.Value.Rooms[0];
            byte contents = Mystery.ContentsOf(tier, expandSeed * 1187 + at0.X * 5 + at0.Y * 11);
            var rooms = new List<ExpansionRoom>(plan.Value.Rooms.Count);
            for (int k = 0; k < plan.Value.Rooms.Count; k++)
            {
                var q = plan.Value.Rooms[k];
                q.Surprise = 0;  // (a bought room, not a gift)
                q.Price = k == 0 ? price : 0;
                q.Owner = p.Id;
                q.Tier = Mystery.IsVendor(kind) ? (byte)0 : contents;  // (which of its contents its cells take; a vendor keeps its own)
                q.Arriving = State == MatchState.Intermission && !Mystery.IsVendor(kind);  // (bought in the break: sealed till the wave starts, a vendor open at once; ArrivingRooms.cs)
                if (kind == MysteryKind.Shop) q.Kind = Arena.RoomKind.Shop;
                else if (kind == MysteryKind.Arms) q.Kind = Arena.RoomKind.Arms;
                else if (kind == MysteryKind.Medic) q.Kind = Arena.RoomKind.Medic;
                rooms.Add(q);
            }
            var doorsBefore = new List<MysteryDoor>(MysteryDoors);
            V2 doorAt = MysteryDoors[i].Pos;
            RemoveMysteryDoor(i);
            var head = rooms[0];
            int roomsFrom = Expanded.Count;
            RollRooms(rooms);
            Expanded.AddRange(rooms);
            if (kind == MysteryKind.Chest && !PlaceSetChests(rooms, "mystery hallway"))  // (the chests its cells place; none: one at its far end)
            {
                V2 end = Mystery.FarEnd(head, doorAt);
                Nodes.Add(new MapNode { X = (short)end.X, Y = (short)end.Y, Kind = NodeKind.Chest });  // (TickNodes puts the chest there)
            }
            if (kind == MysteryKind.Enemies || kind == MysteryKind.Empty)
            {
                if (tier == MysteryTier.III)
                {
                    var crg = new DetRandom(expandSeed * 853 + Expanded.Count * 29 + head.X * 3 + head.Y * 7 + Wave);
                    PlaceRoomChest(rooms, Mystery.Tiers ? "tier III mystery room" : "red door's room", Mystery.TierThreeChest(crg));  // (a sure chest, Upgrade or rarer, in place of the best chest its cells place)
                }
                else if (!PlaceSetChests(rooms, "mystery room") && !Mystery.Tiers)  // (the chests its cells place, Docs/CleanSlate.md; never a vendor's)
                    PlaceRoomChest(rooms, "mystery room", ChestKind.Generic);  // (none drawn: every door pays, so one stands on a clear spot by the middle)
            }
            if (State == MatchState.Fighting)
                PinBreaches(rooms);  // (the wave's other breaches stay put)
            expWorld = null;  // (no LayoutAge reset: the rest of the map's walls stay put, only the new room traces itself in; RaiseRoomsNow resets it if the world first goes up)
            RaiseRoomsNow();
            TickNodes();
            mysteryMapCount = -1;  // (the other doors are checked against the new map)
            NoteOpenedDoors(doorsBefore, roomsFrom);  // the reveal (MysteryDoorLook.cs)
            Sounds.Add(Sfx.Pick);
            DoLog(p.Name + (Mystery.Tiers ? " opens a tier " + tier + " mystery door: " : tier == MysteryTier.III ? " opens a red mystery door: " : " opens a mystery door: ") + kind + " (" + Expansion.SurpriseName(plan.Value.Shape) + ") for " + price + " vectors");
            PlantSetCameras(rooms);  // (the cameras its cells place: SecurityCamera.cs)
            if (kind == MysteryKind.Enemies || kind == MysteryKind.Chest && !BossNow && !BossNext)  // (they sleep in the fog at the spots its cells place, and wake when seen; no burst on opening. Docs/CleanSlate.md)
            {
                var planted = PlantedIn(rooms, () => PlantSetSpawns(rooms));  // (only the enemies its cells place: a tier's set's ENEMY spots)
                if (tier == MysteryTier.III)
                    MakeElites(planted, Mystery.Tiers ? Mystery.TierThreeElites : Mystery.RedElites);  // (two of them elites)
            }
            BroadcastExpansion();
            return true;
        }

        /// The enemies a plant adds (those new since it ran).
        List<Enemy> PlantedIn(List<ExpansionRoom> rooms, Action plant)
        {
            var before = new HashSet<int>(Enemies.Keys);
            plant();
            var made = new List<Enemy>();
            foreach (var e in Enemies.Values)
                if (!before.Contains(e.Id) && e.ParentId == 0)
                    made.Add(e);
            made.Sort((a, b) => a.Id.CompareTo(b.Id));  // (the host's order: the same run to run)
            return made;
        }

        /// Host: up to n of these enemies become elites (as NewEnemy makes one: 2.5x health, bigger), spread over the list.
        void MakeElites(List<Enemy> made, int n)
        {
            n = Math.Min(n, made.Count);
            for (int k = 0; k < n; k++)
            {
                var e = made[k * made.Count / n];
                if (e.Elite || e.Def.IsBoss)
                    continue;
                e.Elite = true;
                e.MaxHp *= 2.5f;
                e.Hp = e.MaxHp;
                e.Radius *= EliteSize;
            }
        }

        /// The wave's own enemy types, for an ambush (a mystery room's, a Breach room's loot): what this wave brings (its queues,
        /// its plan and who's up), with no bosses, planted things or anything another enemy made; the old wave pool only if the
        /// wave has none. In the Campaign that's the coming boss's faction, not the basic one's Grunts.
        List<EnemyType> AmbushPool()
        {
            var set = new HashSet<EnemyType>(spawnQueue);
            foreach (var s in squadQueue)
                foreach (var t in s.Members)
                    set.Add(t);
            if (plan != null)
                set.UnionWith(plan.Kinds);
            foreach (var e in Enemies.Values)
                if (e.ParentId == 0)
                    set.Add(e.Type);
            var pool = new List<EnemyType>();
            foreach (var t in set)
                if (!Defs.Get(t).IsBoss && !IsPlanted(t) && t != EnemyType.SpawnPortal)
                    pool.Add(t);
            pool.Sort();  // (a set's order isn't fixed: keep the host's rolls the same run to run)
            return pool.Count > 0 ? pool : WavePool(Math.Max(1, Wave));
        }

        /// The current faction's basic enemy (its first member: a Rioter in a Warden stretch, a Swarmer where the boss has no faction yet).
        public EnemyType MysteryPackType() => FactionFor(ComingBoss).Members[0].Type;

        /// Host: an ambush room's enemies appear in it (the wave's own types) and swarm out at the players. A small room is one tight
        /// pack of the current faction's basic enemy instead (Mystery.SmallPack).
        void SpringAmbush(V2 at, MysteryRoom size)
        {
            int n = Mystery.AmbushCount(Wave, size);
            if (size == MysteryRoom.Small)
            {
                var basic = MysteryPackType();
                int side = (int)Math.Ceiling(Math.Sqrt(n));
                for (int k = 0; k < n; k++)
                {
                    V2 pos = at + new V2((k % side - (side - 1) * 0.5f) * 44f, (k / side - (side - 1) * 0.5f) * 44f);
                    SpawnEnemyAt(basic, pos, 0.7f, 0);
                }
                BroadcastFx(FxKind.Ring, at, new Rgba(1f, 0.3f, 0.25f), 260f, 0.6f, Sfx.Pick);
                DoLog("ambush: a pack of " + n + " " + basic + " bursts out of a mystery room");
                return;
            }
            var pool = AmbushPool();
            float ring = size == MysteryRoom.Small ? 40f : 60f;
            for (int k = 0; k < n; k++)
            {
                var type = pool[rng.Next(pool.Count)];
                V2 pos = at + V2.FromAngle(MathX.Tau * k / n) * (ring + 30f * (k % 2));
                SpawnEnemyAt(type, pos, 0.7f, 0);
            }
            BroadcastFx(FxKind.Ring, at, new Rgba(1f, 0.3f, 0.25f), 220f, 0.6f, Sfx.Pick);
            DoLog("ambush: " + n + " enemies swarm out of a mystery room");
        }

        /// Host, as a wave starts (once it's built): the ambushes opened between waves spring, or on a breach wave once its
        /// warning is over (Breaches.WarnTime: everyone stands still while the cameras tour, so an ambush then was a free kill).
        void StartPendingAmbushes()
        {
            ambushHoldT = BreachesOn && ModeRules.Extras ? Breaches.WarnTime(ActiveBreaches.Length) : 0f;
            if (ambushHoldT <= 0f)
                SpringPendingAmbushes();
        }

        /// Host, each Fighting tick: held ambushes spring when the breach warning ends.
        void TickPendingAmbushes(float dt)
        {
            if (ambushPending.Count > 0 && (ambushHoldT -= dt) <= 0f)
                SpringPendingAmbushes();
        }

        /// Host: the ambushes opened between waves spring.
        void SpringPendingAmbushes()
        {
            if (!IsHost || ambushPending.Count == 0)
                return;
            for (int k = 0; k < ambushPending.Count; k++)
                SpringAmbush(ambushPending[k], k < ambushSizes.Count ? ambushSizes[k] : MysteryRoom.Medium);
            ambushPending.Clear();
            ambushSizes.Clear();
        }

        void WriteMysteryDoors(BinaryWriter w)
        {
            w.Write((byte)MysteryDoors.Count);
            foreach (var d in MysteryDoors)
            {
                w.Write(d.X); w.Write(d.Y); w.Write(d.Vertical); w.Write(d.Price); w.Write(d.Saver); w.Write((byte)d.Tier);
            }
        }

        void ReadMysteryDoors(BinaryReader r, int roomsFrom)
        {
            var before = new List<MysteryDoor>(MysteryDoors);
            MysteryDoors.Clear();
            int n = r.ReadByte();
            for (int i = 0; i < n; i++)
                MysteryDoors.Add(new MysteryDoor { X = r.ReadInt16(), Y = r.ReadInt16(), Vertical = r.ReadBoolean(), Price = r.ReadInt16(), Saver = r.ReadInt32(), Tier = (MysteryTier)r.ReadByte() });
            NoteOpenedDoors(before, roomsFrom);
        }

        /// Host: doors opened this run (the balance numbers, Docs/MysteryDoors.md step 4; not synced).
        public int MysteryDoorsOpened, MysteryVectorsSpent;
        /// ...and how many of each tier (I, II, III; with the tiers off: plain, none, red).
        public readonly int[] MysteryOpenedByTier = new int[3];

        /// Bots, between waves (each game runs its own bot): walk to the nearest door it dares (Mystery.BotDares: its tier against the
        /// bot's health and who's standing) and can pay for while keeping Mystery.BotReserveFor its tier back, then open it; with
        /// Mystery.BotRich to spare it goes for the highest tier it dares first. While the build round is open it buys from the build map instead. Not while a level-up pick waits, the boss gate is up, or the bot is down.
        void BotMysteryDoor(Player me, ref V2 move)
        {
            if (!ExpandingOn || me.Downed || me.Offer != null || GateUp || State != MatchState.Intermission || MysteryDoors.Count == 0)
                return;
            int best = -1;
            float bestD = float.MaxValue;
            int purse = SpendableVectors(me), standing = 0;
            foreach (var p in Players.Values)
                if (!p.Downed)
                    standing++;
            float health = me.MaxHp > 0f ? me.Hp / me.MaxHp : 0f;
            for (int i = 0; i < MysteryDoors.Count; i++)
            {
                var d = MysteryDoors[i];
                if (purse - d.Price < Mystery.BotReserveFor(d.Tier) || (d.Saver != 0 && d.Saver != me.Id) || !Mystery.BotDares(d.Tier, health, standing))
                    continue;
                bool rich = purse - d.Price - Mystery.BotReserveFor(d.Tier) >= Mystery.BotRich;
                float dist = d.Pos.DistanceTo(me.Pos) - (rich ? (int)d.Tier * 100000f : 0f);  // (rich: the highest tier first, the nearest of those)
                if (dist < bestD) { bestD = dist; best = i; }
            }
            if (best < 0)
                return;
            if (ExpandOpen)  // (the build round is open: buy it from the build map, as a player can, no walk; owner Dec 3)
            {
                if (MathX.Fmod(botT, 0.5f) < tickDt + 0.001f)
                    BuyMysteryDoor(best);
                return;
            }
            var door = MysteryDoors[best];
            V2 across = door.Vertical ? new V2(1f, 0f) : new V2(0f, 1f);
            var w = CurrentWorld;
            int ar = w.AreaAt(door.Pos + across * 70f);
            V2 goal = ar >= 0 && w.Areas[ar].Contains(door.Pos + across * 70f) ? door.Pos + across * 70f : door.Pos - across * 70f;  // (just inside the room the door is on)
            if (MysteryNear(me.Pos) == best && me.Pos.CloserThan(goal, 60f))
            {
                move = V2.Zero;
                if (MathX.Fmod(botT, 0.5f) < tickDt + 0.001f)
                    UseMysteryDoor(false);
                return;
            }
            V2 straight = (goal - me.Pos).LimitLength(1f);
            move = RoomsOn && straight.Length > 0.01f ? BotSteer(-2000 - me.Id, me, botT, goal, straight.Normalized()) : straight;
        }
    }
}
