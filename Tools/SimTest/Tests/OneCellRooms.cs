using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Arena;

// One-cell rooms, one kind of mystery door (Docs/OneCellRooms.md, owner Jan 2 2027): one price, one cell, a red door now and then; gift rooms one cell.
static partial class Program
{
    /// The retired door tiers on, for the tests of their kept code.
    static void WithDoorTiers(Action test)
    {
        Mystery.Tiers = true;
        try { test(); }
        finally { Mystery.Tiers = false; }
    }

    /// The retired 2-4 cell gift rooms on, for the tests of their kept code.
    static void WithBigGifts(Action test)
    {
        Expansion.BigGifts = true;
        try { test(); }
        finally { Expansion.BigGifts = false; }
    }

    static void OneCellRulesTest()
    {
        Check(!Mystery.Tiers && !Expansion.BigGifts, "door tiers and 2-4 cell gift rooms are off");
        int red = 0, redVendors = 0, big = 0, n = 6000;
        var plain = new int[8];
        var contents = new HashSet<byte>();
        bool quiet = true, prices = true, redContents = true;
        for (int sd = 1; sd <= n; sd++)
        {
            var t = Mystery.TierFor(sd, 9, 0);
            var d = new MysteryDoor { Tier = t };
            var room = Mystery.RoomFor(sd, 9, 0, t);
            big += Mystery.PiecesOf(room).Any(p => p != PieceShape.Mono) ? 1 : 0;
            prices &= Mystery.PriceForTier(t) == Mystery.Price;
            var k = Mystery.KindFor(sd, 9, 0, room, true, t);
            quiet &= Mystery.KindFor(sd, 9, 0, room, false, t) == k;  // (round a boss too: never an empty room)
            byte c = Mystery.ContentsOf(t, sd);
            if (d.Red) { red++; redVendors += k != MysteryKind.Enemies ? 1 : 0; redContents &= c == 3; }
            else { plain[(int)k]++; contents.Add(c); }
        }
        float share = 100f * red / n;
        Check(Math.Abs(share - Mystery.RedOdds) < 2f, "about " + Mystery.RedOdds + "% of doors are red (" + share.ToString("0.0") + "%)");
        Check(big == 0 && prices && Mystery.Price == 20, "every door costs 20 vectors and opens onto one cell");
        int vendors = plain[(int)MysteryKind.Shop] + plain[(int)MysteryKind.Arms] + plain[(int)MysteryKind.Medic];
        Check(redVendors == 0 && quiet && plain[(int)MysteryKind.Enemies] + vendors == n - red && vendors > 0 && vendors < (n - red) / 5,
            "a red door always holds enemies, any other enemies or now and then a vendor, never nothing (" + vendors + " vendors of " + (n - red) + ")");
        Check(redContents && contents.SetEquals(new byte[] { 1, 2 }), "a red door takes a room's tier III contents, the others its tier I and II ones");

        // Gift rooms: one cell, whatever their shape's name.
        bool one = true;
        foreach (SurpriseShape s in Enum.GetValues(typeof(SurpriseShape)))
            one &= Expansion.PieceShapeOfSurprise(s) == PieceShape.Mono;
        var gift = Expansion.SurpriseFor(7, 10, Expansion.GridCore(), SurpriseShape.Cross, out _);
        Check(one && gift.HasValue && gift.Value.Rooms.Count == 1 && gift.Value.Rooms[0].W == Expansion.GridCell && gift.Value.Rooms[0].H == Expansion.GridCell, "a gift room is one cell");
        WithBigGifts(() => Check(Expansion.PieceShapeOfSurprise(SurpriseShape.Cross) == PieceShape.TetT, "the old gift shapes are still there, switched off"));
        Check(RoomCards.All.All(d => d.Shape == (d.Card == PieceCard.MiniBossRoom ? PieceShape.Domino : PieceShape.Mono)), "every room card is one cell, the Mini-boss Room two");
    }

    static readonly string[] DoorRooms = { "Crossfire", "Lighthouse", "Moat", "Crusher", "Checkerboard", "Barracks", "Strongroom", "Mortar Nest" };

    /// The eight rooms of step 2 (owner Jan 2): in the game, sound, each chest reachable from every door, and nothing moving in a vendor's.
    static void OneCellNewRoomsTest()
    {
        ShippedSlate(() =>
        {
            var wrong = new List<string>();
            foreach (var name in DoorRooms)
            {
                var d = RoomDesigns.All.Find(r => r.Name == name);
                int li = d == null ? -1 : CellLayouts.IndexOf(d.Slots[0][0].Cell);
                if (d == null || li < 0 || !d.Live || d.Node || d.Shape != PieceShape.Mono || !RoomDesigns.Usable(d)) { wrong.Add(name + " isn't a live one-cell room"); continue; }
                var l = CellLayouts.All[li];
                var problems = CellLayoutEdits.Problems(l);
                if (problems.Count > 0) wrong.Add(name + ": " + problems[0]);
                if (l.Chests.Length == 0 || l.Spawns.Sum(s => s.Count) < 10) wrong.Add(name + " has no chest or hardly an enemy");
                // A walk over the floor (walls and open voids stop it; a low wall is vaulted, a moving floor or wall lets you by in time).
                Func<int, int, bool> free = (x, y) => x >= 20 && y >= 20 && x <= 580 && y <= 580
                    && !l.Walls.Any(w => x > w[0] - 15 && x < w[0] + w[2] + 15 && y > w[1] - 15 && y < w[1] + w[3] + 15)
                    && (!l.Pits.Any(p => CellLayouts.InPit(p, x, y, 0)) || l.Floors.Any(f => x >= f[1] - (f[10] == 1 ? Math.Abs(f[11]) : 0) && x <= f[1] + f[3] + (f[10] == 1 ? Math.Abs(f[11]) : 0)
                        && y >= f[2] - (f[10] == 2 ? Math.Abs(f[11]) : 0) && y <= f[2] + f[4] + (f[10] == 2 ? Math.Abs(f[11]) : 0)));
                var seen = new HashSet<int> { 300 * 1000 + 20 };
                var todo = new Queue<int>(seen);
                while (todo.Count > 0)
                {
                    int q = todo.Dequeue(), x = q / 1000, y = q % 1000;
                    foreach (var s in new[] { new[] { 5, 0 }, new[] { -5, 0 }, new[] { 0, 5 }, new[] { 0, -5 } })
                        if (free(x + s[0], y + s[1]) && seen.Add((x + s[0]) * 1000 + y + s[1])) todo.Enqueue((x + s[0]) * 1000 + y + s[1]);
                }
                foreach (var at in new[] { new[] { 300, 580 }, new[] { 20, 300 }, new[] { 580, 300 } }.Concat(l.Chests.Select(c => new[] { c[1], c[2] })))
                    if (!seen.Contains(at[0] * 1000 + at[1])) wrong.Add(name + ": no way to " + at[0] + "," + at[1]);
            }
            Check(wrong.Count == 0, "the eight rooms are live and sound, every door and chest reachable (" + string.Join("; ", wrong) + ")");

            var rolled = new HashSet<string>(); var vendor = new HashSet<string>();
            for (int x = -12; x < 12; x++)
                for (int y = -12; y < 12; y++)
                {
                    var at = new List<int[]> { new[] { x, y } };
                    rolled.Add(RoomDesigns.RollRoom(at, out _, out _, out _, out _).Name);
                    vendor.Add(RoomDesigns.RollRoom(at, out _, out _, out _, out _, calm: true).Name);
                }
            Check(DoorRooms.All(rolled.Contains), "every one of them comes up (" + rolled.Count + " rooms in the roll)");
            Check(!vendor.Contains("Moat") && !vendor.Contains("Crusher") && vendor.Count == rolled.Count - 2, "a vendor's room never has moving walls or floors");
            var shop = new List<ExpansionRoom>();
            for (int x = -12; x < 12; x += 2)  // (apart, so each is a room of its own)
                shop.Add(new ExpansionRoom { X = Expansion.GridX0 + x * Expansion.GridCell, Y = Expansion.GridY0 - 4 * Expansion.GridCell, W = Expansion.GridCell, H = Expansion.GridCell, Kind = RoomKind.Shop });
            var plans = CellLayouts.Plans(shop);
            Check(plans.Count == shop.Count && plans.Values.All(p => CellLayouts.All[p.Layout].Shifters.Length == 0 && CellLayouts.All[p.Layout].Floors.Length == 0), "nor do the shops the map builds (" + plans.Count + ")");
        });
    }

    static void OneCellDoorsTest(float dt)
    {
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        var host = HostAs(new Session { AutoStart = 1, StartWave = 8 }, nextPort++, false, "Host", Role.Tank);
        var g = host.Game;
        host.StartMatch();
        for (int f = 0; f < 60 * 8 && g.State != MatchState.Fighting; f++) Step(host, dt);
        g.Diff.Set(DiffKnob.ArenaExpanding, 1f); g.RoomsUp = true;
        var hp = g.Players[g.MyId];
        Action<int> fresh = seed =>
        {
            typeof(Game).GetField("expandSeed", flags).SetValue(g, seed);
            UseMap(new[] { g }, GridMap(PieceShape.Mono));
            g.Enemies.Clear(); g.Nodes.Clear(); g.State = MatchState.Intermission; g.StateTimer = 99f; hp.Vectors = 999;
            typeof(Game).GetMethod("ResetMysteryDoors", flags).Invoke(g, null);
        };
        var plans = (List<SurpriseOption>)typeof(Game).GetField("mysteryPlans", flags).GetValue(g);
        var kinds = (List<MysteryKind>)typeof(Game).GetField("mysteryKinds", flags).GetValue(g);
        // Rolls a door, makes it an enemy room, red or not, and opens it: the rooms it added.
        Func<int, bool, List<ExpansionRoom>> open = (seed, red) =>
        {
            fresh(seed);
            typeof(Game).GetMethod("RollMysteryDoors", flags).Invoke(g, null);
            if (g.MysteryDoors.Count == 0) return new List<ExpansionRoom>();
            var d = g.MysteryDoors[0];
            d.Tier = red ? MysteryTier.III : MysteryTier.I;
            g.MysteryDoors[0] = d;
            kinds[0] = MysteryKind.Enemies;
            hp.Pos = hp.Disp = d.Pos;
            int before = g.Expanded.Count;
            g.UseMysteryDoor(false);
            return g.Expanded.Skip(before).ToList();
        };
        Func<int> chests = () => g.Nodes.Count(x => x.Kind == NodeKind.Chest);

        int doors = 0, wide = 0, offPrice = 0;
        for (int seed = 1; seed <= 12; seed++)
        {
            fresh(seed);
            typeof(Game).GetMethod("RollMysteryDoors", flags).Invoke(g, null);
            doors += g.MysteryDoors.Count;
            wide += plans.Count(p => p.Rooms.Sum(r => Expansion.CellsOf(r)) != 1);
            offPrice += g.MysteryDoors.Count(d => d.Price != g.MysteryDoors[0].Price || d.Price < Mystery.Price);
        }
        Check(doors >= 12 && wide == 0 && offPrice == 0, "rolled in a run, every door has one cell behind it and the wave's one price (" + doors + " doors)");

        ShippedSlate(() =>  // (the owner's own rooms)
        {
            var wrong = new List<string>();
            for (int seed = 1; seed <= 8; seed++)
                foreach (bool red in new[] { false, true })
                {
                    var made = open(seed, red);
                    int asleep = g.Enemies.Values.Count(e => e.Dormant), elites = g.Enemies.Values.Count(e => e.Elite), relics = g.Nodes.Count(x => x.Rule == (int)ChestKind.Relic + 1);
                    if (made.Count != 1 || asleep < 8 || chests() == 0 || red && (elites != Mystery.RedElites || relics != 1))
                        wrong.Add("seed " + seed + (red ? " red" : "") + ": " + made.Count + " rooms, " + asleep + " asleep, " + elites + " elites, " + chests() + " chests, " + relics + " relic");
                }
            Check(wrong.Count == 0, "a door opens onto one room with guards and a chest, a red one with two elites and a relic chest (" + string.Join("; ", wrong.Take(6)) + ")");
        });
        ShippedSlate(() =>  // (owner Jan 2: one spot held the same room in every run)
        {
            var held = new HashSet<string>(); int moved = 0, apart = 0;
            for (int seed = 1; seed <= 24; seed++)
            {
                var made = open(seed * 7919, false);
                if (made.Count != 1 || made[0].Roll == 0) { apart++; continue; }
                Func<ExpansionRoom, string> name = r => { var l = CellLayouts.Plans(new[] { r }).Values.First(); return CellLayouts.All[l.Layout].Name + " " + l.Rot + l.Mirror + l.Odds; };
                var far = made[0]; far.X += 3 * Expansion.GridCell; far.Y -= 5 * Expansion.GridCell;
                if (name(far) != name(made[0])) moved++;
                var spot = made[0]; spot.X = Expansion.GridX0; spot.Y = Expansion.GridY0 - Expansion.GridCell;  // (every run's room on one spot)
                held.Add(CellLayouts.All[CellLayouts.Plans(new[] { spot }).Values.First().Layout].Name);
            }
            Check(apart == 0 && held.Count >= 6, "one spot of the map holds another room in another run (" + held.Count + " kinds in 24 runs, " + apart + " without a roll)");
            Check(moved == 0, "and a room moved to the next map stays as it was");
            var all = new HashSet<string>();
            for (int k = 1; k < 256; k++)
                all.Add(RoomDesigns.RollRoom(new List<int[]> { new[] { 0, -1 } }, out _, out _, out _, out _, roll: (byte)k).Name);
            Check(DoorRooms.All(all.Contains), "each of the eight rooms is in the runs' rolls (" + all.Count + ")");
            var one = open(77, false)[0];
            var save = new RunSave { HasExpansion = true }; save.Seats.Add(new SeatSave()); save.Rooms.Add(one);
            var back = RunSave.Parse(save.ToText()).Rooms[0];
            Check(back.Roll == one.Roll && one.Roll > 0, "a saved run keeps its rooms' rolls");
        });
        BareSlate(() =>  // (a room drawn with no chest)
        {
            var made = open(3, false);
            Check(made.Count == 1 && chests() == 1, "a room with no chest drawn still gets one: every door pays (" + chests() + ")");
        });
        host.Leave("");
    }
}
