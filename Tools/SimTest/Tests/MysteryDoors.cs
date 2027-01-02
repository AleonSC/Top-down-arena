using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Arena;

// Mystery doors (Docs/MysteryDoors.md step 1): sealed doors on the outer wall, a hidden room rolled behind each; pay to open, save one each.
static partial class Program
{
    static void MysteryDoorsTest(float dt)
    {
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        Action<Game> roll = gg => typeof(Game).GetMethod("RollMysteryDoors", flags).Invoke(gg, null);
        Action<Game> tick = gg => typeof(Game).GetMethod("TickMysteryDoors", flags).Invoke(gg, null);

        // The roll: 2 or 3 new doors, both counts seen.
        var counts = Enumerable.Range(1, 200).Select(sd => Mystery.NewDoors(sd, 7)).ToList();
        Check(counts.All(c => c == 2 || c == 3) && counts.Contains(2) && counts.Contains(3), "a cleared wave rolls 2 or 3 new doors (seeded)");
        Check(Mystery.PriceForCells(1) == 9 && Mystery.PriceForCells(4) == 24, "a door costs by the cells behind it: 9 for one, 24 for four");

        string why = null;
        var list = GridMap(PieceShape.Mono);

        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 6 }, port, false, "Host", Role.Tank);
        var client = JoinAs(port, false, "Friend", Role.Dps);
        WaitForGame(host, client, dt);
        var g = host.Game; var cg = client.Game;
        foreach (var gg in new[] { g, cg }) { gg.Diff.Set(DiffKnob.ArenaExpanding, 1f); gg.RoomsUp = true; }
        UseMap(new[] { g, cg }, list);
        typeof(Game).GetField("expandSeed", flags).SetValue(g, 4242);
        var hp = g.Players[g.MyId]; var fp = g.Players[cg.MyId]; var cme = cg.Players[cg.MyId];
        Action<Player, Player, V2> place = (onHost, onClient, at) => { onHost.Pos = onHost.Disp = at; if (onClient != null) onClient.Pos = onClient.Disp = at; };

        // Rolled at a cleared wave: on the map's outer wall, no room behind yet, and the friend sees them.
        roll(g);
        PollBoth(host, client);
        var w0 = g.CurrentWorld;
        int n0 = g.MysteryDoors.Count;
        Check(n0 >= 1 && n0 <= Mystery.Cap, "the first roll puts up to " + Mystery.Cap + " sealed doors on the map (" + n0 + ")");
        bool onWall = g.MysteryDoors.All(d => w0.Areas.Any(ar => ar.Contains(d.Pos, 2f)) && !w0.Doors.Any(x => x.Pos.CloserThan(d.Pos, 2f)));
        Check(onWall, "each sits on an existing room's wall, where no door is yet");
        Check(cg.MysteryDoors.Count == n0 && cg.MysteryDoors.Zip(g.MysteryDoors, (u, v) => u.X == v.X && u.Y == v.Y && u.Price == v.Price && u.Tier == v.Tier).All(x => x), "the friend gets the same doors, prices and tiers");
        Check(g.MysteryDoors.All(d => d.Price >= 1) && g.MysteryDoors.Select(d => d.Pos).Distinct().Count() == n0, "every door has a price and its own spot");

        // Too poor: nothing happens.
        var d0 = g.MysteryDoors[0];
        place(fp, cme, d0.Pos + new V2(0f, 0f));
        fp.Vectors = cme.Vectors = d0.Price - 1;
        int rooms0 = g.Expanded.Count;
        cg.UseMysteryDoor(false);
        PollBoth(host, client);
        Check(g.Expanded.Count == rooms0 && g.MysteryDoors.Count == n0 && fp.Vectors == d0.Price - 1, "without the vectors the door stays shut and nothing is charged");

        // Paying opens it: the room is built, the payer charged, the door gone, the friend told; the new room's door is at that spot.
        fp.Vectors = cme.Vectors = d0.Price + 5;
        bool upBefore = g.RoomsUp && cg.RoomsUp;
        g.LayoutAge = cg.LayoutAge = 50f;
        cg.UseMysteryDoor(false);
        PollBoth(host, client);
        var w1 = g.CurrentWorld;
        if (upBefore)
            Check(g.LayoutAge >= 50f && cg.LayoutAge >= 50f, "opening it leaves the rest of the map's walls standing (no wall rise: host " + g.LayoutAge + ", friend " + cg.LayoutAge + ")");
        Check(g.MysteryOpened.Count == 1 && g.MysteryOpened[0].RoomsFrom == rooms0 && g.MysteryOpened[0].RoomsTo == g.Expanded.Count
            && cg.MysteryOpened.Count == 1 && cg.MysteryOpened[0].RoomsFrom == rooms0 && cg.MysteryOpened[0].RoomsTo == cg.Expanded.Count,
            "both note the opening and the rooms it added (the Twin Trace's outline)");
        Check(g.Expanded.Count > rooms0 && fp.Vectors == 5 && g.MysteryDoors.Count == n0 - 1, "paying " + d0.Price + " opens it: a room is built and the payer charged (" + fp.Vectors + " left)");
        Check(w1.Doors.Concat(w1.Arrivals).Any(x => x.Pos.CloserThan(d0.Pos, 2f)), "the room's door is where the sealed door was");
        Check(g.State != MatchState.Intermission || g.Expanded.Skip(rooms0).All(r => r.Arriving) && w1.Arrivals.Any(x => x.Pos.CloserThan(d0.Pos, 2f)), "bought in the break, it stays sealed till the wave starts (ArrivingRooms.cs)");
        Check(g.Expanded.Skip(rooms0).All(r => r.Surprise == 0 && r.Owner == cg.MyId) && g.Expanded[rooms0].Price == d0.Price, "it is a bought room: the payer's, its price on it, not a gift");
        Check(cg.Expanded.Count == g.Expanded.Count && cg.MysteryDoors.Count == g.MysteryDoors.Count, "the friend gets the room and loses the door");

        // Saving: one door per player; a saved door outlives the next roll, the others expire.
        g.Wave = 7;
        roll(g);
        PollBoth(host, client);
        Check(g.MysteryDoors.Count >= 2 && g.MysteryDoors.Count <= Mystery.Cap, "the next roll tops the map up (" + g.MysteryDoors.Count + ", cap " + Mystery.Cap + ")");
        var a = g.MysteryDoors[0]; var b = g.MysteryDoors[1];
        place(hp, null, a.Pos);
        g.UseMysteryDoor(true);
        Check(g.MysterySavedBy(g.MyId) == 0, "the host saves a door");
        place(hp, null, b.Pos);
        g.UseMysteryDoor(true);
        Check(g.MysterySavedBy(g.MyId) == 1 && g.MysteryDoors.Count(x => x.Saver == g.MyId) == 1, "saving another moves the save: one per player");
        g.UseMysteryDoor(true);
        Check(g.MysterySavedBy(g.MyId) < 0, "saving your own again lets it go");
        g.UseMysteryDoor(true);
        place(fp, cme, a.Pos);
        cg.UseMysteryDoor(true);
        PollBoth(host, client);
        Check(g.MysteryDoors[0].Saver == cg.MyId && cg.MysteryDoors[0].Saver == cg.MyId, "the friend saves another, and sees it saved");
        place(hp, null, a.Pos);
        g.UseMysteryDoor(true);
        Check(g.MysteryDoors[0].Saver == cg.MyId, "a door someone else saved can't be taken over");
        var kept = new[] { a, b }.Select(x => x.Pos).ToList();
        g.Wave = 8;
        roll(g);
        PollBoth(host, client);
        Check(kept.All(k => g.MysteryDoors.Any(x => x.Pos.CloserThan(k, 1f) && x.Saver != 0)) && g.MysteryDoors.Count <= Mystery.Cap, "the saved doors outlive the roll, the rest expire (" + g.MysteryDoors.Count + " now)");
        Check(g.MysteryDoors.Count(x => x.Saver == 0) == Mystery.Cap - 2, "new doors only fill up to the cap");

        // The build map: a click buys a door from anywhere, but only while the build round is open.
        {
            var bd = g.MysteryDoors[g.MysteryDoors.Count - 1];
            place(fp, cme, new V2(Game.Width / 2f, Game.Height / 2f));
            fp.Vectors = cme.Vectors = bd.Price + 3;
            int nd = g.MysteryDoors.Count, nr = g.Expanded.Count;
            g.ExpandOpen = false;
            cg.BuyMysteryDoor(cg.MysteryDoors.FindIndex(x => x.X == bd.X && x.Y == bd.Y));
            PollBoth(host, client);
            Check(g.MysteryDoors.Count == nd && g.Expanded.Count == nr && fp.Vectors == bd.Price + 3, "no build round open: a buy from the map does nothing");
            g.ExpandOpen = true;
            cg.BuyMysteryDoor(cg.MysteryDoors.FindIndex(x => x.X == bd.X && x.Y == bd.Y));
            PollBoth(host, client);
            Check(g.MysteryDoors.Count == nd - 1 && g.Expanded.Count > nr && fp.Vectors == 3 && cg.MysteryDoors.Count == nd - 1, "in a build round the friend buys a far door from the map: room built, " + bd.Price + " charged");
            // Right clicks on the map: let your own save go, save a far door, can't take over someone else's, a second lets it go.
            var sd = g.MysteryDoors.FindIndex(x => x.Saver == g.MyId);
            if (sd >= 0)
            {
                var sdd = g.MysteryDoors[sd];
                System.Func<Game, int> at = gg => gg.MysteryDoors.FindIndex(x => x.X == sdd.X && x.Y == sdd.Y);
                g.BuyMysteryDoor(at(g), true);
                Check(g.MysteryDoors[at(g)].Saver == 0, "the host's right click on its own saved door lets it go");
                cg.BuyMysteryDoor(at(cg), true);
                PollBoth(host, client);
                Check(g.MysteryDoors[at(g)].Saver == cg.MyId && cg.MysteryDoors[at(cg)].Saver == cg.MyId && g.MysteryDoors.Count(x => x.Saver == cg.MyId) == 1, "the friend's right click saves that far door (the save moves), and they see it");
                g.BuyMysteryDoor(at(g), true);
                Check(g.MysteryDoors[at(g)].Saver == cg.MyId, "the host can't take over the friend's save from the map");
                cg.BuyMysteryDoor(at(cg), true);
                PollBoth(host, client);
                Check(g.MysteryDoors[at(g)].Saver == 0, "a second right click lets it go");
            }
            else
                Check(false, "a door the host saved, to work from the map");
            g.ExpandOpen = false;
        }

        // A drawn room taking a door's space: the door is re-planned behind the same spot, or goes; never left over a room.
        for (int t = 0; t < 6; t++)
        {
            var free = g.MysteryDoors.FindIndex(x => x.Saver == 0);
            if (free < 0) break;
            var plans = (System.Collections.IList)typeof(Game).GetField("mysteryPlans", flags).GetValue(g);
            var plan = (SurpriseOption)plans[free];
            g.Expanded.AddRange(plan.Rooms.Select(r => { r.Surprise = 0; return r; }));
            typeof(Game).GetField("expWorld", flags).SetValue(g, null);
            tick(g);
        }
        var w2 = g.CurrentWorld;
        Check(g.MysteryDoors.All(x => !w2.Doors.Any(o => o.Pos.CloserThan(x.Pos, 2f))), "a door whose room was built over is re-planned or gone, never left in a doorway");

        // Mid-wave: a door opens during a fight too (on a map with cells to spare: the rooms above used up nearly all 12).
        g.Expanded.RemoveAll(r => !Expansion.IsGridCore(r));
        typeof(Game).GetField("expWorld", flags).SetValue(g, null);
        g.Wave = 9;
        roll(g);
        g.State = MatchState.Fighting;
        if (g.MysteryDoors.Count > 0)
        {
            var m = g.MysteryDoors[0];
            place(hp, null, m.Pos);
            hp.Vectors = 500;
            int before = g.Expanded.Count;
            g.UseMysteryDoor(false);
            Check(g.Expanded.Count > before && hp.Vectors == 500 - m.Price, "a door opens mid-wave too, for its price");
        }
        else
            Check(false, "a door to open mid-wave");
    }
}

// Mystery doors' rooms (owner Nov 17): small or medium squares and rectangles (mostly enemies, sometimes empty; a small one can be a shop or
// an Arms Dealer or a Medic) and long hallways with a chest at the far end.
static partial class Program
{
    static void MysteryContentsTest(float dt)
    {
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;

        // The roll (tiers, owner Dec 3): the tier near its weights, then the room and what it holds by tier.
        var tiers = new int[3]; var rooms = new int[3]; var small = new int[8]; var medium = new int[8]; int tierOneBig = 0, enemiesOff3 = 0, chestsOff2 = 0, empties3 = 0, halls2 = 0, halls3 = 0;
        bool quiet = true;
        for (int sd = 1; sd <= 6000; sd++)
        {
            var t = Mystery.TierFor(sd, 9, 0);
            tiers[(int)t]++;
            var r = Mystery.RoomFor(sd, 9, 0, t);
            rooms[(int)r]++;
            var k = Mystery.KindFor(sd, 9, 0, r, true, t);
            if (t == MysteryTier.I && r != MysteryRoom.Small) tierOneBig++;
            if (r == MysteryRoom.Small) small[(int)k]++;
            if (r == MysteryRoom.Medium && t == MysteryTier.II) medium[(int)k]++;
            if (r == MysteryRoom.Medium && t == MysteryTier.III && k != MysteryKind.Enemies) empties3++;
            if (r == MysteryRoom.Hallway && t == MysteryTier.II) { halls2++; chestsOff2 += k != MysteryKind.Chest ? 1 : 0; }
            if (r == MysteryRoom.Hallway && t == MysteryTier.III) { halls3++; enemiesOff3 += k != MysteryKind.Enemies ? 1 : 0; }
            var kq = Mystery.KindFor(sd, 9, 0, r, false, t);
            quiet &= r == MysteryRoom.Small ? kq == k : kq != MysteryKind.Enemies;
        }
        Check(tiers[0] > 1800 && tiers[0] < 2400 && tiers[1] > 2100 && tiers[1] < 2700 && tiers[2] > 1200 && tiers[2] < 1800, "tiers roll near 35 / 40 / 25 (" + string.Join(" ", tiers) + ")");
        Check(Mystery.TierFor(31, 9, 2) == Mystery.TierFor(31, 9, 2), "a door's tier is seeded");
        Check(Mystery.PriceForTier(MysteryTier.I) == 8 && Mystery.PriceForTier(MysteryTier.II) == 20 && Mystery.PriceForTier(MysteryTier.III) == 34, "a door costs by its tier: 8, 20, 34");
        Check(tierOneBig == 0 && rooms.All(c => c > 600), "tier I is always a small room; medium rooms and hallways come from II and III (" + string.Join(" ", rooms) + ")");
        Check(small[(int)MysteryKind.Enemies] > 15 * small[(int)MysteryKind.Shop] && small[(int)MysteryKind.Empty] == 0 && small[(int)MysteryKind.Shop] > 0 && small[(int)MysteryKind.BlackMarket] == 0 && small[(int)MysteryKind.Arms] > 0 && small[(int)MysteryKind.Medic] > 0 && small[(int)MysteryKind.Chest] == 0,
            "a tier I room is mostly a pack, never empty, rarely a shop, an Arms Dealer or a Medic (vendors only here), never the retired Black Market (" + string.Join(" ", small) + ")");
        Check(medium[(int)MysteryKind.Enemies] > 2 * medium[(int)MysteryKind.Empty] && medium[(int)MysteryKind.Empty] > 0 && medium[(int)MysteryKind.Shop] + medium[(int)MysteryKind.Arms] + medium[(int)MysteryKind.Medic] + medium[(int)MysteryKind.Chest] == 0,
            "a tier II medium room is mostly enemies, rarely empty, never a vendor (" + string.Join(" ", medium) + ")");
        Check(halls2 > 0 && chestsOff2 == 0 && halls3 > 0 && enemiesOff3 == 0 && empties3 == 0, "a tier II hallway is its own kind (guards and chests); a tier III hallway or medium room always holds enemies (no Relic Gauntlet)");
        Check(quiet, "round a boss no medium room holds enemies, but a small room keeps its pack");
        Check(Mystery.AmbushCount(5) == 5 && Mystery.AmbushCount(100) == Mystery.AmbushMax && Mystery.AmbushCount(5, MysteryRoom.Small) == Mystery.SmallPack && Mystery.SmallPack == 15, "enemies grow with the waves; a small room is a pack of 15");
        Check(Mystery.PiecesOf(MysteryRoom.Small).All(pc => pc == PieceShape.Mono) && Mystery.PiecesOf(MysteryRoom.Hallway).All(pc => pc == PieceShape.TriI || pc == PieceShape.TetI), "a small room is one cell, a hallway a straight line of cells");

        string why = null;
        var list = GridMap(PieceShape.Mono);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 8 }, port, false, "Host", Role.Tank);
        var client = JoinAs(port, false, "Friend", Role.Dps);
        WaitForGame(host, client, dt);
        var g = host.Game; var cg = client.Game;
        foreach (var gg in new[] { g, cg }) { gg.Diff.Set(DiffKnob.ArenaExpanding, 1f); gg.RoomsUp = true; }
        UseMap(new[] { g, cg }, list);
        typeof(Game).GetField("expandSeed", flags).SetValue(g, 777);
        g.ExtraCells = cg.ExtraCells = 60;  // (one map takes every door here)
        var hp = g.Players[g.MyId];
        hp.Vectors = 999;

        // A real roll: hallways open at one end, nothing touching their sides.
        for (int w = 3; w < 40; w++)
        {
            g.Wave = w;
            typeof(Game).GetMethod("RollMysteryDoors", flags).Invoke(g, null);
        }
        typeof(Game).GetMethod("ResetMysteryDoors", flags).Invoke(g, null);

        // Puts a door of this room and kind on the map (the first spot that fits) and opens it. Returns the rooms it built and the door.
        MysteryDoor lastDoor = default(MysteryDoor);
        var openTier = MysteryTier.II;  // (the tier the next door opened carries)
        Func<PieceShape, MysteryKind, List<ExpansionRoom>> open = (piece, kind) =>
        {
            typeof(Game).GetMethod("ResetMysteryDoors", flags).Invoke(g, null);
            var opts = Expansion.GridMysteryOptions(g.Expanded, piece);
            foreach (var o in opts)
            {
                var args = new object[] { o, null, null };
                if (!(bool)typeof(Game).GetMethod("MysteryDoorOf", flags).Invoke(g, args)) continue;
                var d = (MysteryDoor)args[1];
                d.Tier = openTier;
                g.MysteryDoors.Add(d);
                ((List<SurpriseOption>)typeof(Game).GetField("mysteryPlans", flags).GetValue(g)).Add(o);
                ((List<V2>)typeof(Game).GetField("mysteryBehind", flags).GetValue(g)).Add((V2)args[2]);
                ((List<MysteryKind>)typeof(Game).GetField("mysteryKinds", flags).GetValue(g)).Add(kind);
                hp.Pos = hp.Disp = d.Pos;
                lastDoor = d;
                int before = g.Expanded.Count;
                g.UseMysteryDoor(false);
                PollBoth(host, client);
                return g.Expanded.Skip(before).ToList();
            }
            return new List<ExpansionRoom>();
        };
        Func<ExpansionRoom, V2> mid = r => new V2((r.X + r.X1) / 2f, (r.Y + r.Y1) / 2f);

        // A hallway: a line of four cells, its chest at the far end.
        int nodes0 = g.Nodes.Count;
        var hall = open(PieceShape.TetI, MysteryKind.Chest);
        var hr = hall.Count == 1 ? hall[0] : default(ExpansionRoom);
        Check(hall.Count == 1 && Math.Max(hr.W, hr.H) == 4 * Expansion.GridCell && Math.Min(hr.W, hr.H) == Expansion.GridCell, "a hallway is a line of four cells (" + hr.W + " x " + hr.H + ")");
        var chestNode = g.Nodes.Count == nodes0 + 1 ? g.Nodes.Last() : default(MapNode);
        float doorToChest = chestNode.Pos.DistanceTo(lastDoor.Pos);
        Check(g.Nodes.Count == nodes0 + 1 && chestNode.Kind == NodeKind.Chest && Expansion.NodeClaimed(g.Expanded, chestNode) && doorToChest > 600f, "its chest is away from the door (" + doorToChest.ToString("0") + " px from the door)");
        V2 chestSpot = g.NodeSpot(g.Nodes.Count - 1);  // (a claimed chest stands in the middle of the room that claims it)
        Check(g.Props.Values.Any(pr => pr.Kind == PropKind.Chest && pr.Pos.DistanceTo(chestSpot) < 2f), "the chest is there at once");

        // A beam tapers to a point at its ends, and goes off every so often (the set lasers' shape and timing, Lasers.cs).
        var tb = new TrapBeam { A = new V2(0, 0), B = new V2(400, 0), Half = Lasers.BeamHalf };
        var offBeam = Lasers.Power(tb, Lasers.Cycle - 1f, 0f);
        var onBeam = Lasers.Power(tb, 1f, 0f);
        Check(!offBeam.Live && onBeam.Live && !Lasers.Touches(offBeam, new V2(200, 0), 10f) && Lasers.Touches(onBeam, new V2(200, 0), 10f),
            "a laser goes off every so often, and an off beam doesn't touch");
        Check(Lasers.Taper(0f) == 0f && Lasers.Taper(0.5f) == 1f && !Lasers.Touches(onBeam, new V2(2, 5), 1f), "a beam tapers to a point at its ends (its tip doesn't hurt beside it)");
        PollBoth(host, client);
        Check(Math.Abs(cg.TrapClock - g.TrapClock) < 1.5f, "the friend gets the room traps' clock");
        typeof(Game).GetMethod("ResetMysteryDoors", flags).Invoke(g, null);

        var shop = open(PieceShape.Mono, MysteryKind.Shop);
        Check(shop.Count == 1 && shop[0].W == Expansion.GridCell && shop[0].H == Expansion.GridCell && shop[0].Kind == RoomKind.Shop && g.HasShopRoom, "a small room (one cell) can be a shop");
        var armsRoom = open(PieceShape.Mono, MysteryKind.Arms);
        Check(armsRoom.Count == 1 && armsRoom[0].Kind == RoomKind.Arms && g.HasArmsRoom, "or an Arms Dealer (Docs/ArmsDealer.md)");
        var medicRoom = open(PieceShape.Mono, MysteryKind.Medic);
        Check(medicRoom.Count == 1 && medicRoom[0].Kind == RoomKind.Medic && g.HasMedicRoom, "or a Medic");
        PollBoth(host, client);
        Check(cg.HasShopRoom && cg.HasArmsRoom && cg.HasMedicRoom && cg.Nodes.Count == g.Nodes.Count, "the friend gets them too");

        // Enemies (owner Nov 20; Docs/CleanSlate.md step 3): the cells' placed enemies sleep in the fog, mid-wave or between waves, and wake when the room is seen.
        var keepCells = CellLayouts.All;
        var placed = CellGen.Empty("Placed enemies");
        placed.Spawns = new[] { SetSpawn.BasicAt(300, 300, 3) };
        CellLayouts.All = new[] { placed };
        CellLayouts.ForgetTurned();
        try
        {
            Func<List<ExpansionRoom>, int> cellsIn = rs => rs.Sum(r => CellLayouts.CellOrigins(r).Count());
            g.State = MatchState.Fighting;
            g.Enemies.Clear();
            int e0 = g.Enemies.Count;
            var med = open(PieceShape.TetO, MysteryKind.Enemies);
            var asleep = g.Enemies.Values.Where(e => e.Dormant && med.Any(r => e.Pos.X >= r.X && e.Pos.X <= r.X1 && e.Pos.Y >= r.Y && e.Pos.Y <= r.Y1)).ToList();
            Check(med.Count == 1 && med[0].W == 2 * Expansion.GridCell && med[0].H == 2 * Expansion.GridCell && asleep.Count == 3 * cellsIn(med) && asleep.Count == g.Enemies.Count - e0,
                "mid-wave a medium room's placed enemies are planted asleep in it, not sprung (" + asleep.Count + " asleep)");
            var mids = med.SelectMany(r => CellLayouts.CellOrigins(r)).Select(o => CellLayouts.ToWorld(o, 300, 300)).ToList();
            Check(asleep.All(e => mids.Any(m => m.DistanceTo(e.Pos) < 100f)), "each stands where its cell placed it");
            // They wait for the reveal (owner Dec 2 2026: no aggro before the warp-in): seen at once, they stay asleep until it has played.
            var watcher = g.Players.Values.First(p => !p.Downed);
            var stoodAt = watcher.Pos;
            watcher.Pos = Enumerable.Range(0, 16).Select(k => asleep[0].Pos + V2.FromAngle(k * MathX.Tau / 16f) * 120f).First(q => !RoomFog.Blocked(g.CurrentWorld, q, asleep[0].Pos));  // (looking at them from close)
            var tickDormant = typeof(Game).GetMethod("TickDormant", flags);
            tickDormant.Invoke(g, null);
            Check(asleep.Count > 0 && g.MysteryRevealing(asleep[0].Pos) && asleep.All(e => e.Dormant), "seen while its reveal plays, the room's sleepers stay asleep");
            g.AnimT += Game.RevealTime + 0.1f;
            tickDormant.Invoke(g, null);
            Check(!g.MysteryRevealing(asleep[0].Pos) && asleep.All(e => !e.Dormant), "once the reveal has played they wake");
            watcher.Pos = stoodAt;
            g.AnimT -= Game.RevealTime + 0.1f;
            g.State = MatchState.Intermission;
            e0 = g.Enemies.Count;
            var sm = open(PieceShape.Mono, MysteryKind.Enemies);
            var pack = g.Enemies.Values.Where(e => !(e.Pos.X < sm[0].X - 20 || e.Pos.X > sm[0].X1 + 20 || e.Pos.Y < sm[0].Y - 20 || e.Pos.Y > sm[0].Y1 + 20)).ToList();
            Check(sm.Count == 1 && pack.Count == 3 && pack.Count == g.Enemies.Count - e0 && pack.All(e => e.Dormant && e.Type == g.FactionRoleType(FactionRole.Basic)),
                "between waves a small room holds only its placed group: 3 asleep " + g.FactionRoleType(FactionRole.Basic) + " (" + pack.Count + ")");
            Check(Game.FactionFor(EnemyType.Warden).Members[0].Type == EnemyType.Rioter, "a Warden stretch's basic enemy is the Rioter");

            e0 = g.Enemies.Count;
            var empty = open(PieceShape.Domino, MysteryKind.Empty);
            Check(empty.Count == 1 && empty[0].W * empty[0].H == 2 * Expansion.GridCell * Expansion.GridCell && empty[0].Kind == RoomKind.Combat && g.Enemies.Count == e0, "an empty room (7 x 6 here) is just floor");

            // Tiers (owner Dec 3; step 3: only the placed enemies): a tier III enemy room makes two of its placed enemies elites and holds a sure chest (Upgrade or rarer).
            openTier = MysteryTier.III;
            g.State = MatchState.Intermission;
            g.Enemies.Clear();
            int nodes3 = g.Nodes.Count;
            var withChest = CellLayoutEdits.Clone(placed);  // (a sure chest stands at a placed chest spot, Docs/CleanSlate.md)
            withChest.Chests = new[] { new[] { (int)ChestKind.Generic + 1, 150, 150 } };
            CellLayouts.All = new[] { withChest };
            CellLayouts.ForgetTurned();
            var big = open(PieceShape.TetO, MysteryKind.Enemies);
            var bigIn = g.Enemies.Values.Where(e => big.Any(r => e.Pos.X >= r.X - 20 && e.Pos.X <= r.X1 + 20 && e.Pos.Y >= r.Y - 20 && e.Pos.Y <= r.Y1 + 20)).ToList();
            var newChests = g.Nodes.Skip(nodes3).Where(nd => nd.Kind == NodeKind.Chest).ToList();
            Check(big.Count == 1 && bigIn.Count(e => e.Elite) == Mystery.TierThreeElites && bigIn.All(e => e.Dormant) && bigIn.Count == 3 * cellsIn(big),
                "a tier III room: its placed enemies (" + bigIn.Count + " asleep), " + Mystery.TierThreeElites + " of them elites");
            Check(newChests.Count >= 1 && (newChests[0].Rule == (int)ChestKind.Upgrade + 1 || newChests[0].Rule == (int)ChestKind.Relic + 1)
                  && newChests.Skip(1).All(nd => nd.Rule == (int)ChestKind.Generic + 1), "and a sure chest at its first chest spot, the others keeping theirs (" + newChests.Count + ")");
            Check(big.All(r => r.Tier == (byte)MysteryTier.III + 1) && cg.Expanded.Where(r => r.X == big[0].X && r.Y == big[0].Y).All(r => r.Tier == (byte)MysteryTier.III + 1), "its rooms carry the tier (for the tier's layouts), on the friend's map too");
        }
        finally
        {
            CellLayouts.All = keepCells;
            CellLayouts.ForgetTurned();
        }
        var rg3 = new DetRandom(5);
        var kinds3 = Enumerable.Range(0, 400).Select(_ => Mystery.TierThreeChest(rg3)).ToList();
        Check(kinds3.All(k => k == ChestKind.Upgrade || k == ChestKind.Relic) && kinds3.Contains(ChestKind.Relic) && kinds3.Count(k => k == ChestKind.Upgrade) > kinds3.Count / 2, "a tier III chest is an Upgrade chest, now and then a Relic one");
        Check(lastDoor.Tier == MysteryTier.III && cg.MysteryDoors.Count == 0, "the opened door is gone for the friend too");
    }
}

// The mystery rooms as they ship (owner Dec 30: "Fill mystery rooms"): every ready-made room of two or more cells has tier II and III contents
// with guards and chests, and a tier II or III door opens onto them, a hallway too.
static partial class Program
{
    static void StockedRoomsTest(float dt)
    {
        ShippedSlate(() =>
        {
            var flags = BindingFlags.NonPublic | BindingFlags.Instance;
            var bad = new List<string>();
            int seen = 0, fewest = 999, most = 0;
            foreach (var d in RoomDesigns.All.Where(x => x.Live && !x.Node && x.SlotCount > 1))
                foreach (int tier in new[] { 2, 3 })
                {
                    int variants = 0;
                    for (int v = 1; v <= 2; v++)
                    {
                        var sets = d.SetList[0].Cells.Select(c => CellLayouts.All[CellLayouts.IndexOf(c.Cell)]).Select(l => (l.Sets ?? new CellSet[0]).FirstOrDefault(s => RoomDesigns.IsVariant(s, d.Name, tier, v))).ToList();
                        if (sets.Any(s => s == null)) continue;
                        variants++; seen++;
                        int guards = sets.Sum(s => s.Spawns.Sum(q => q.Count)), chests = sets.Sum(s => s.Chests.Length), sure = sets.Sum(s => s.Chests.Count(c => c[0] == (int)ChestKind.Upgrade + 1));
                        fewest = Math.Min(fewest, guards); most = Math.Max(most, guards);
                        string at = d.Name + " tier " + tier + " no. " + v + ": ";
                        if (guards < 15 || guards > 40) bad.Add(at + guards + " guards");
                        if (chests != tier + 1 || sure != 1) bad.Add(at + chests + " chests, " + sure + " of them Upgrade");
                        foreach (var p in RoomDesigns.VariantProblems(d, tier, v)) bad.Add(at + p);
                    }
                    if (variants < 2) bad.Add(d.Name + " tier " + tier + ": " + variants + " variants");
                }
            Check(seen > 0 && bad.Count == 0, "every ready-made room of 2+ cells holds guards and chests at tier II and III (" + seen + " versions, " + fewest + " to " + most + " guards; " + string.Join("; ", bad.Take(8)) + ")");

            // Opened for real: each shape at each tier.
            var host = HostAs(new Session { AutoStart = 1, StartWave = 8 }, nextPort++, false, "Host", Role.Tank);
            var g = host.Game;
            host.StartMatch();
            for (int f = 0; f < 60 * 8 && g.State != MatchState.Fighting; f++) Step(host, dt);
            g.Diff.Set(DiffKnob.ArenaExpanding, 1f); g.RoomsUp = true;
            typeof(Game).GetField("expandSeed", flags).SetValue(g, 777);
            g.ExtraCells = 60;
            var hp = g.Players[g.MyId];
            Func<PieceShape, MysteryKind, MysteryTier, List<ExpansionRoom>> open = (piece, kind, tier) =>
            {
                UseMap(new[] { g }, GridMap(PieceShape.Mono));
                g.Enemies.Clear(); g.Nodes.Clear(); g.State = MatchState.Intermission; g.StateTimer = 99f; hp.Vectors = 999;
                typeof(Game).GetMethod("ResetMysteryDoors", flags).Invoke(g, null);
                foreach (var o in Expansion.GridMysteryOptions(g.Expanded, piece))
                {
                    var args = new object[] { o, null, null };
                    if (!(bool)typeof(Game).GetMethod("MysteryDoorOf", flags).Invoke(g, args)) continue;
                    var d = (MysteryDoor)args[1];
                    d.Tier = tier;
                    g.MysteryDoors.Add(d);
                    ((List<SurpriseOption>)typeof(Game).GetField("mysteryPlans", flags).GetValue(g)).Add(o);
                    ((List<V2>)typeof(Game).GetField("mysteryBehind", flags).GetValue(g)).Add((V2)args[2]);
                    ((List<MysteryKind>)typeof(Game).GetField("mysteryKinds", flags).GetValue(g)).Add(kind);
                    hp.Pos = hp.Disp = d.Pos;
                    int before = g.Expanded.Count;
                    g.UseMysteryDoor(false);
                    return g.Expanded.Skip(before).ToList();
                }
                return new List<ExpansionRoom>();
            };
            var wrong = new List<string>();
            foreach (var room in new[] { MysteryRoom.Medium, MysteryRoom.Hallway })
                foreach (var shape in Mystery.PiecesOf(room).Distinct())
                    foreach (var tier in new[] { MysteryTier.II, MysteryTier.III })
                    {
                        bool hall2 = room == MysteryRoom.Hallway && tier == MysteryTier.II;
                        g.Wave = 8;
                        var made = open(shape, hall2 ? MysteryKind.Chest : MysteryKind.Enemies, tier);
                        int asleep = g.Enemies.Values.Count(e => e.Dormant), chests = g.Nodes.Count(n => n.Kind == NodeKind.Chest), best = g.Nodes.Count(n => n.Rule == (int)ChestKind.Upgrade + 1 || n.Rule == (int)ChestKind.Relic + 1);
                        if (made.Count == 0 || asleep < 15 || chests != (int)tier + 2 || best != 1)
                            wrong.Add(shape + " " + tier + ": " + made.Count + " rooms, " + asleep + " asleep, " + chests + " chests (" + best + " Upgrade or Relic)");
                    }
            Check(wrong.Count == 0, "a tier II door opens onto guards and 3 chests, a tier III onto guards and 4, one of them Upgrade or rarer, hallways too (" + string.Join("; ", wrong.Take(8)) + ")");
            g.Wave = 10; g.BossSlot = true;
            var calm = open(PieceShape.TetI, MysteryKind.Chest, MysteryTier.II);
            Check(g.BossNow && calm.Count > 0 && g.Enemies.Values.Count(e => e.Dormant) == 0 && g.Nodes.Count(n => n.Kind == NodeKind.Chest) == 3, "round a boss a hallway's chests stand unguarded (wave " + g.Wave + ", " + calm.Count + " rooms, " + g.Enemies.Values.Count(e => e.Dormant) + " asleep, " + g.Nodes.Count(n => n.Kind == NodeKind.Chest) + " chests)");
            host.Leave("");
        });
    }
}

// Mystery doors step 4: bots open the doors they can pay for between waves, keeping a reserve back for building.
static partial class Program
{
    static void MysteryBotsTest(float dt)
    {
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;

        // One door, a bot host beside it: too poor (inside the reserve) it waits; with the vectors it opens it.
        string why = null;
        var list = GridMap(PieceShape.Mono);
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 6 }, port, true, "Host", Role.Tank);
        var client = JoinAs(port, true, "Friend", Role.Dps);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game; var cg = client.Game;
        g.DevSetGod(1, true); g.DevSetGod(2, true);
        foreach (var gg in new[] { g, cg }) { gg.Diff.Set(DiffKnob.ArenaExpanding, 1f); gg.RoomsUp = true; }
        UseMap(new[] { g, cg }, list);
        typeof(Game).GetField("expandSeed", flags).SetValue(g, 99);
        Action hold = () => { g.State = MatchState.Intermission; g.StateTimer = 30f; foreach (var p in g.Players.Values) { p.PendingPicks = p.PendingLegendary = p.PendingMods = p.PendingCards = 0; p.LegendaryQueue.Clear(); p.Offer = null; } };
        hold();
        typeof(Game).GetMethod("RollMysteryDoors", flags).Invoke(g, null);
        Run(s, dt, 0.5f, null, hold);
        Check(g.MysteryDoors.Count > 0, "a door to try (" + g.MysteryDoors.Count + ")");
        {   // Mystery.NearTeam: a new door's spots within reach of a standing player come first (NearTheTeam)
            var opts = Expansion.GridMysteryOptions(g.Expanded, PieceShape.Mono);
            var doorOf = typeof(Game).GetMethod("MysteryDoorOf", flags);
            Func<SurpriseOption, V2?> at = o => { var args = new object[] { o, null, null }; return (bool)doorOf.Invoke(g, args) ? ((MysteryDoor)args[1]).Pos : (V2?)null; };
            var spots = opts.Select(at).Where(v => v.HasValue).Select(v => v.Value).ToList();
            V2 far = spots.OrderByDescending(v => v.DistanceTo(spots[0])).First();
            var keep = g.Players.Values.ToDictionary(p => p.Id, p => p.Pos);
            foreach (var p in g.Players.Values) p.Pos = far + new V2(0f, 40f);
            var sorted = (List<SurpriseOption>)typeof(Game).GetMethod("NearTheTeam", flags).Invoke(g, new object[] { opts });
            V2 firstAt = at(sorted.First(o => at(o).HasValue)).Value;
            foreach (var p in g.Players.Values) p.Pos = keep[p.Id];
            Check(spots.Count > 1 && firstAt.DistanceTo(far + new V2(0f, 40f)) < Mystery.NearTeam && sorted.Count == opts.Count,
                "a new door's spots near the team come first, the rest kept as a fallback (" + spots.Count + " spots; first " + firstAt.DistanceTo(far).ToString("0") + " px from you)");
        }
        var d = g.MysteryDoors.OrderBy(x => x.Price).First();
        var hp = g.Players[g.MyId]; var fp = g.Players[cg.MyId]; var cme = cg.Players[cg.MyId];
        foreach (var p in new[] { hp, fp, cme }) { p.Vectors = d.Price + Mystery.BotReserveFor(d.Tier) - 1; }
        hp.Pos = hp.Disp = d.Pos + (d.Vertical ? new V2(-70f, 0f) : new V2(0f, -70f));
        if (g.CurrentWorld.AreaAt(hp.Pos) < 0) hp.Pos = hp.Disp = d.Pos - (hp.Pos - d.Pos);
        int rooms0 = g.Expanded.Count, doors0 = g.MysteryDoors.Count;
        Run(s, dt, 3f, null, hold);
        Check(g.Expanded.Count == rooms0 && g.MysteryDoors.Count == doors0, "a bot that would dip into its " + Mystery.BotReserveFor(d.Tier) + "-vector reserve leaves the doors shut");

        foreach (var p in new[] { hp, fp, cme }) p.Vectors = 200;
        Run(s, dt, 12f, () => g.MysteryDoorsOpened > 0, hold);  // (a tier I or II door, or III with both up)
        Check(g.MysteryDoorsOpened > 0 && g.Expanded.Count > rooms0, "with the vectors a bot walks to a door and opens it (" + g.MysteryDoorsOpened + " opened, " + g.MysteryVectorsSpent + " vectors)");
        Run(s, dt, 1f, null, hold);
        Check(cg.Expanded.Count == g.Expanded.Count && cg.MysteryDoors.Count == g.MysteryDoors.Count, "the friend's game agrees");

        // A run: bots from wave 1, the Expanding arena; the doors get opened along the way. The numbers for the balance pass.
        port = nextPort++;
        var h2 = HostAs(new Session { AutoStart = 2, StartWave = 1 }, port, true, "Host", Role.Tank);
        var c2 = JoinAs(port, true, "Friend", Role.Dps);
        var s2 = new[] { h2, c2 };
        WaitForGame(h2, c2, dt);
        var g2 = h2.Game; var cg2 = c2.Game;
        g2.DevSetGod(1, true); g2.DevSetGod(2, true);
        g2.Diff.Set(DiffKnob.ArenaExpanding, 1f); cg2.Diff.Set(DiffKnob.ArenaExpanding, 1f);
        Run(s2, dt, 900f, () => g2.Wave >= 10 && g2.State == MatchState.Fighting);
        Console.WriteLine("  by wave " + g2.Wave + ": " + g2.MysteryDoorsOpened + " doors opened (tiers I/II/III " + string.Join("/", g2.MysteryOpenedByTier) + ") for " + g2.MysteryVectorsSpent + " vectors, " + g2.Expanded.Count + " rooms in all, " + g2.MysteryDoors.Count + " doors waiting, vectors " + string.Join("/", g2.Players.Values.Select(p => p.Vectors.ToString()).ToArray()));
        Check(g2.Wave >= 5 && g2.MysteryDoorsOpened >= 1, "bots open mystery doors in a run (" + g2.MysteryDoorsOpened + " by wave " + g2.Wave + ")");
        Check(cg2.Expanded.Count == g2.Expanded.Count, "both games have the same map");

        // Room turrets (RoomTraps.cs): your shots wear one down and wreck it, and the friend's game loses it too.
        int cellsBefore = CellLayouts.All.Length;  // (the map's turrets: two wall turrets set in the Mono's cell; forced after the runs, a new game clears it)
        var turretCell = CellGen.Empty("Turret test");
        turretCell.Walls = new[] { new[] { 150, 250, 50, 100 }, new[] { 400, 250, 50, 100 } };
        turretCell.SetTraps = new[] { new[] { (int)TrapKind.Turret, 240, 300, 0, 0, 0 }, new[] { (int)TrapKind.Turret, 360, 300, 0, 0, 0 } };
        ForceCells(list[list.Count - 1], CellLayouts.Add(turretCell));
        foreach (var gg in new[] { g, cg }) typeof(Game).GetField("expWorld", flags).SetValue(gg, null);
        for (int ri = 0; ri < g.Expanded.Count; ri++) { var rr = g.Expanded[ri]; rr.Unseen = true; g.Expanded[ri] = rr; }  // (turrets work in fog too)
        var turret = g.RoomTrapList.FirstOrDefault(tr => tr.Kind == TrapKind.Turret);
        var mapTurrets = g.RoomTrapList.Where(tr => tr.Kind == TrapKind.Turret).ToList();
        var walls = g.CurrentWorld.Walls().Concat(g.CurrentWorld.Cover).Where(w => !w.Round).ToList();
        Func<RoomTrap, bool> flush = tr => walls.Any(w => { var q = tr.Pos - tr.Face * RoomTraps.WallOut; return Math.Abs(q.X - w.Pos.X) <= w.HW + 0.5f && Math.Abs(q.Y - w.Pos.Y) <= w.HH + 0.5f; });
        Check(mapTurrets.Count > 0 && mapTurrets.All(tr => tr.Face.Length > 0.99f && flush(tr)), "every map turret is set into a wall, facing out of it (" + mapTurrets.Count + ")");
        Check(cg.RoomTrapList.Where(tr => tr.Kind == TrapKind.Turret).Select(tr => tr.Pos).SequenceEqual(mapTurrets.Select(tr => tr.Pos)), "the friend's game sets them in the same walls");
        Check(RoomTraps.InArc(new V2(0f, 0f), new V2(0f, -1f), new V2(100f, -100f)) && !RoomTraps.InArc(new V2(0f, 0f), new V2(0f, -1f), new V2(100f, -10f)) && !RoomTraps.InArc(new V2(0f, 0f), new V2(0f, -1f), new V2(0f, 50f)) && RoomTraps.InArc(new V2(0f, 0f), new V2(0f, 0f), new V2(0f, 50f)),
            "a wall turret only aims 75 degrees either side of straight out; a free-standing one anywhere");
        var collide = typeof(Game).GetMethod("Collide", flags);
        var syncStandIns = typeof(Game).GetMethod("SyncTurretStandIns", flags);  // (each turret's stand-in enemy takes the hits: RoomTurretStandIn.cs)
        var spawnB = typeof(Game).GetMethod("SpawnBullet", flags);
        Func<float, bool> shoot = dmg =>
        {
            syncStandIns.Invoke(g, null);
            var bl = (Bullet)spawnB.Invoke(g, new object[] { Defs.DpsShot, turret.Pos, V2.Zero, 0f, 1f, dmg, 1, false, 0f });
            collide.Invoke(g, null);
            syncStandIns.Invoke(g, null);
            return !g.Bullets.ContainsKey(bl.Id);
        };
        var pushedOut = new[] { new V2(4f, 0f), new V2(-4f, 0f), new V2(0f, 4f), new V2(0f, -4f) }  // (from its open side: a wall turret's back is against a wall)
            .Select(o => g.PushOutOfSolids(turret.Pos + o, 9f)).OrderByDescending(q => q.DistanceTo(turret.Pos)).First();
        Check(g.RoomTrapList.Any(tr => tr.Kind == TrapKind.Turret) && pushedOut.DistanceTo(turret.Pos) >= RoomTraps.TurretSolidR + 9f - 0.5f, "a room turret is a solid post: something on it is pushed clear (" + pushedOut.DistanceTo(turret.Pos).ToString("0") + " px)");
        int turretsBefore = g.RoomTrapList.Count(tr => tr.Kind == TrapKind.Turret);
        bool hurt = turretsBefore > 0 && shoot(1f) && g.RoomTrapList.Count(tr => tr.Kind == TrapKind.Turret) == turretsBefore;
        PollBoth(host, client);
        bool barSynced = turretsBefore > 0 && g.TurretHpFrac(turret.Pos) < 1f && cg.TurretHpFrac(turret.Pos) < 1f && cg.TurretHpFrac(turret.Pos) > 0f;  // (a hit shows as a health bar on both screens)
        bool wrecked = turretsBefore > 0 && shoot(9999f) && g.RoomTrapList.Count(tr => tr.Kind == TrapKind.Turret) == turretsBefore - 1;
        PollBoth(host, client);
        Check(hurt && barSynced && wrecked && cg.RoomTrapList.Count(tr => tr.Kind == TrapKind.Turret) == turretsBefore - 1, "a room turret takes your shots, shows a health bar on both screens, is wrecked at zero health, and the friend's game loses it too (" + turretsBefore + " turrets)");

        // Turret ammo and sight (owner Dec 1): a turret sees only along a clear line (not through the wall it's set in) and runs dry.
        var t2 = g.RoomTrapList.First(tr => tr.Kind == TrapKind.Turret);
        Check(!g.TurretSees(t2.Pos, t2.Pos - t2.Face * 80f) && g.TurretSees(t2.Pos, t2.Pos + t2.Face * 20f), "a wall turret can't see through its wall, but sees just in front of it");
        V2 laserEnd = g.TurretLaserEnd(t2.Pos, t2.Face * -1f, 300f);
        Check(laserEnd.DistanceTo(t2.Pos) < 40f, "its laser pointer stops at the wall (" + laserEnd.DistanceTo(t2.Pos).ToString("0") + " px)");
        var spend = typeof(Game).GetMethod("SpendTurretShot", flags);
        bool fullFirst = g.TurretAmmoLeft(t2.Pos) == RoomTraps.TurretAmmo;
        for (int k = 0; k < RoomTraps.TurretAmmo - 1; k++)
            spend.Invoke(g, new object[] { t2.Pos });
        PollBoth(host, client);
        bool oneLeft = g.TurretAmmoLeft(t2.Pos) == 1 && cg.TurretAmmoLeft(t2.Pos) == 1;
        spend.Invoke(g, new object[] { t2.Pos });
        PollBoth(host, client);
        Check(fullFirst && oneLeft && g.TurretAmmoLeft(t2.Pos) == 0 && cg.TurretAmmoLeft(t2.Pos) == 0, "a turret starts with " + RoomTraps.TurretAmmo + " shots, each one counted on both screens, then it's empty");
        var shotsF = (System.Collections.Generic.Dictionary<long, int>)typeof(Game).GetField("trapShots", flags).GetValue(g);
        shotsF.Clear(); typeof(Game).GetMethod("BroadcastExpansion", flags).Invoke(g, null);  // (the map's state again: the friend's game takes the full magazines from it)
        PollBoth(host, client);
        Check(cg.TurretAmmoLeft(t2.Pos) == RoomTraps.TurretAmmo, "the map's state carries each turret's ammo");
        shotsF[((long)(int)Math.Round(t2.Pos.X) << 32) ^ (uint)(int)Math.Round(t2.Pos.Y)] = RoomTraps.TurretAmmo;

        // Spike plates (owner Nov 30): up and down on a slow cycle, one clock on both screens; they only hurt while up.
        Check(Math.Abs(cg.TrapClock - g.TrapClock) < 1.5f, "the friend's game keeps the spike plates' clock (" + cg.TrapClock.ToString("0.00") + " vs " + g.TrapClock.ToString("0.00") + ")");
        var stander = g.Players.Values.First();
        g.DevSetGod(stander.Id, false);  // (god mode, set above, would hide every hit)
        g.DevPlaceTrap(TrapKind.Spike, stander.Pos, 50f);
        var plate = g.RoomTrapList.Last(tr => tr.Kind == TrapKind.Spike);
        var clockF = typeof(Game).GetField("hostClock", flags);
        var tickTraps = typeof(Game).GetMethod("TickRoomTraps", flags);
        Func<float, float, float> hurtBetween = (t0, t1) =>
        {
            stander.Pos = plate.Pos; stander.Downed = false; stander.InvulnT = 0f; stander.MaxHp = stander.Hp = 5000f;
            float start = t0 - RoomTraps.SpikeCycleAt(0f, plate.Phase);  // (the clock where this plate's cycle is at t0)
            float before = stander.Hp;
            for (float t = t0; t < t1; t += 0.05f)
            {
                clockF.SetValue(g, start + (t - t0) + 1000f * RoomTraps.SpikeCycle);
                tickTraps.Invoke(g, new object[] { 0.05f });
            }
            return before - stander.Hp;
        };
        float downHurt = hurtBetween(0.3f, RoomTraps.SpikeDown + RoomTraps.SpikeWarn - 0.05f);
        float upHurt = hurtBetween(RoomTraps.SpikeDown + RoomTraps.SpikeWarn + 0.02f, RoomTraps.SpikeCycle - 0.05f);
        Check(downHurt == 0f && upHurt > 0f, "a spike plate hurts only while its spikes are up (down and warning: " + downHurt.ToString("0") + ", up: " + upHurt.ToString("0") + ")");
        g.DevRemoveTrapAt(plate.Pos);
        g.DevSetGod(stander.Id, true);
        // Tiers (step 4): a bot weighs a door's tier against its health and who's standing.
        Check(Mystery.BotDares(MysteryTier.I, 0.1f, 1) && !Mystery.BotDares(MysteryTier.II, 0.3f, 3) && Mystery.BotDares(MysteryTier.II, 0.5f, 1)
            && !Mystery.BotDares(MysteryTier.III, 1f, 1) && !Mystery.BotDares(MysteryTier.III, 0.5f, 3) && Mystery.BotDares(MysteryTier.III, 0.8f, 2) && Mystery.BotReserveFor(MysteryTier.III) > Mystery.BotReserveFor(MysteryTier.I),
            "a bot opens tier I any time, tier II with 40% health, tier III only with 70% health, a teammate standing and a bigger reserve");
        {   // only tier III doors on the map and the friend down: the bot leaves them shut; the friend back up, it opens one
            if (g.MysteryDoors.Count == 0) { g.Wave++; typeof(Game).GetMethod("RollMysteryDoors", flags).Invoke(g, null); Run(s, dt, 0.5f, null, hold); }
            for (int di = 0; di < g.MysteryDoors.Count; di++) { var td = g.MysteryDoors[di]; td.Tier = MysteryTier.III; g.MysteryDoors[di] = td; }
            var d3 = g.MysteryDoors[0];
            hp.Pos = hp.Disp = d3.Pos + (d3.Vertical ? new V2(-70f, 0f) : new V2(0f, -70f));
            if (g.CurrentWorld.AreaAt(hp.Pos) < 0) hp.Pos = hp.Disp = d3.Pos - (hp.Pos - d3.Pos);
            foreach (var p in new[] { hp, fp, cme }) p.Vectors = 200;
            fp.Downed = true;
            int opened3 = g.MysteryDoorsOpened;
            Run(s, dt, 3f, null, hold);
            bool waited = g.MysteryDoorsOpened == opened3;
            fp.Downed = false;
            fp.Hp = fp.MaxHp;
            hp.Hp = hp.MaxHp;
            Run(s, dt, 12f, () => g.MysteryDoorsOpened > opened3, hold);
            Check(waited && g.MysteryDoorsOpened > opened3 && g.MysteryOpenedByTier[2] > 0, "alone on its feet a bot leaves a tier III door shut; with its teammate up it opens one (" + g.MysteryOpenedByTier[2] + " tier III)");
        }

        // The build round open (owner Dec 3): a bot buys a door from the build map, wherever it stands.
        {
            if (g.MysteryDoors.Count == 0) { g.Wave++; typeof(Game).GetMethod("RollMysteryDoors", flags).Invoke(g, null); Run(s, dt, 0.5f, null, hold); }
            for (int di = 0; di < g.MysteryDoors.Count; di++) { var td = g.MysteryDoors[di]; td.Tier = MysteryTier.I; g.MysteryDoors[di] = td; }
            var far = g.MysteryDoors[0];
            hp.Pos = hp.Disp = g.CurrentWorld.Areas[0].Mid;
            float away = hp.Pos.DistanceTo(far.Pos);
            foreach (var p in new[] { hp, fp, cme }) p.Vectors = 200;
            g.ExpandOpen = true;
            int openedB = g.MysteryDoorsOpened;
            Action holdOpen = () => { hold(); g.ExpandOpen = true; };
            Run(s, dt, 2f, () => g.MysteryDoorsOpened > openedB, holdOpen);
            g.ExpandOpen = false;
            Check(g.MysteryDoorsOpened > openedB && away > Mystery.UseRange, "with the build round open a bot buys a door from the build map, " + away.ToString("0") + " px away");
        }
        CellLayouts.ClearForced();
        while (CellLayouts.All.Length > cellsBefore)
            CellLayouts.Remove(CellLayouts.All.Length - 1);
        CellLayouts.ForgetTurned();
    }
}
