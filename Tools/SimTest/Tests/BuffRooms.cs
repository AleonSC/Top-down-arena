using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Arena;
using RoomKind = Arena.RoomKind;

static partial class Program
{
    /// The cards and the numbers on their own (Docs/BuffRooms.md): the table, the offers, how copies stack, the cells a map holds.
    static void RoomCardsTest()
    {
        bool table = true;
        for (int i = 0; i < RoomCards.All.Length; i++)
        {
            var d = RoomCards.All[i];
            table &= (int)d.Card == (int)PieceCard.Foundry + i && RoomCards.Of(d.Card) == d && d.Name.Length > 0 && d.Gives.Length > 0 && d.Costs.Length > 0 && d.Weight > 0
                && Expansion.CardName(d.Card) == d.Name && Expansion.IsGridPieceCard(d.Card) && !Expansion.IsShapePieceCard(d.Card) && Expansion.PieceShapeOf(d.Card) == d.Shape;
        }
        Check(table && RoomCards.All.Length == (int)PieceCard.ShrineRoom - (int)PieceCard.Foundry + 1, "every room card has its place in the table, a name and its two lines");
        Check(Enum.GetValues(typeof(BuffRoomId)).Cast<BuffRoomId>().Where(b => b != BuffRoomId.None).All(b => RoomCards.All.Count(d => d.Buff == b) == 1), "every buff room has one card");
        Check(RoomCards.All.All(d => d.Shape == (d.Card == PieceCard.MiniBossRoom ? PieceShape.Domino : PieceShape.Mono)), "every room is one cell but the mini-boss room, two");
        Check(RoomCards.All.All(d => Expansion.BuilderPrice(d.Card) == 45), "the shop room sells a room card for 45 vectors");

        // The roll: every card turns up, near its weight; offers never repeat a card; a buff room that's on is always there as a copy.
        var seen = new Dictionary<PieceCard, int>();
        var rng = new DetRandom(5);
        const int rolls = 6000;
        for (int i = 0; i < rolls; i++) { var c = RoomCards.Roll(rng); seen[c] = (seen.TryGetValue(c, out int k) ? k : 0) + 1; }
        int lasting = seen.Where(kv => kv.Key <= PieceCard.Treasury && kv.Key >= PieceCard.Foundry).Sum(kv => kv.Value), vendors = seen.Where(kv => Expansion.IsServiceCard(kv.Key)).Sum(kv => kv.Value);
        Check(seen.Count == RoomCards.All.Length + Expansion.ServiceCards.Length && Math.Abs(lasting / (float)rolls - 0.63f) < 0.04f && Math.Abs(vendors / (float)rolls - 0.18f) < 0.03f,
            "a rolled card is a buff room 63%, a vendor 18%, a loot room 19% (" + 100 * lasting / rolls + "%, " + 100 * vendors / rolls + "%)");
        var none = new List<ExpansionRoom>();
        var mint = new List<ExpansionRoom> { NamedRoom(BuffRoomId.Mint, true), NamedRoom(BuffRoomId.Foundry, false), NamedRoom(BuffRoomId.LootRoom, true) };
        bool copies = true, apart = true, sure = true;
        for (int i = 0; i < 300; i++)
        {
            var two = RoomCards.Offer(new DetRandom(i), 2, mint);
            var shop = RoomCards.ShopOffers(i, 7, mint);
            copies &= two.Contains(PieceCard.Mint) && shop.Contains(PieceCard.Mint);
            apart &= two.Distinct().Count() == 2 && shop.Length == 4 && shop.Distinct().Count() == 4 && RoomCards.Offer(new DetRandom(i), 2, none).Distinct().Count() == 2;
            var first = RoomCards.Offer(new DetRandom(i), 2, mint, PieceCard.MiniBossRoom);
            sure &= first[0] == PieceCard.MiniBossRoom && first[1] == PieceCard.Mint;
        }
        Check(apart, "an offer never shows a room twice");
        Check(copies, "once a buff room is on, every pick and the shop's shelf hold a copy of it (never a Loot Room, or one still guarded)");
        Check(sure, "a sure card comes first, beside the copy");

        // Stacking: copies add up in full; what's reduced is divided, so nothing reaches zero.
        Func<BuffRoomId, int, Stats> with = (id, n) => { var on = new int[BuffRooms.Count]; on[(int)id] = n; var st = new Stats(); BuffRooms.Apply(on, st); return st; };
        Func<float, float, bool> near = (a, b) => Math.Abs(a - b) < 0.002f;
        Check(near(with(BuffRoomId.Foundry, 1).DmgMult, 1.2f) && near(with(BuffRoomId.Foundry, 3).DmgMult, 1.6f) && near(with(BuffRoomId.Foundry, 12).DmgMult, 3.4f) && near(with(BuffRoomId.Foundry, 3).DamageTaken, 1.24f),
            "Foundries: +20% damage each, 8% more damage taken each");
        Check(near(with(BuffRoomId.Bunker, 1).DamageTaken, 1f / 1.2f) && near(with(BuffRoomId.Bunker, 5).DamageTaken, 0.5f) && near(with(BuffRoomId.Bunker, 5).SpeedMult, 1f / 1.1f), "Bunkers: 5 halve the damage taken, 9% slower");
        Check(near(with(BuffRoomId.ServerRoom, 5).CdMult, 0.5f) && near(with(BuffRoomId.ServerRoom, 5).FireRateMult, 0.8f), "Server Rooms: 5 halve cooldowns, weapons fire 20% slower");
        Check(near(with(BuffRoomId.Academy, 3).XpMult, 1.75f) && near(with(BuffRoomId.Infirmary, 1).OrbHealMult, 0.8f), "Academies add XP; an Infirmary's orbs heal 20% less");
        // A room gives more than the enemies its cell brings, early and late, and each copy more than the last (Docs/BuffRooms.md, "Balance").
        bool pays = true; string shown = "";
        foreach (int wave in new[] { 5, 15 })
        {
            float before = 1f, bare = CrowdWith(0, wave);
            foreach (int n in new[] { 1, 3, 12 })
            {
                float net = with(BuffRoomId.Foundry, n).DmgMult / (CrowdWith(n, wave) / bare);
                pays &= net > before + 0.05f;
                before = net;
                shown += " " + net.ToString("0.00");
            }
        }
        Check(pays, "a Foundry's damage beats its cell's bigger waves, more with each copy (1, 3, 12 copies on waves 5 and 15: x" + shown.Trim().Replace(" ", ", x") + ")");
        bool worth = true;
        for (int n = 1; n <= 12; n++)
        {
            var f = with(BuffRoomId.Foundry, n); var b = with(BuffRoomId.Bunker, n); var sr = with(BuffRoomId.ServerRoom, n);
            worth &= f.DmgMult / f.DamageTaken > 1.1f && b.SpeedMult / b.DamageTaken > 1.1f && sr.FireRateMult / sr.CdMult > 1.1f;
        }
        Check(worth, "at any count up to 12 a room gives more than it costs");

        // Cells: 12 a map; the core, free rooms and a room waiting off the map use none.
        var map = Expansion.GridCore();
        Check(Expansion.CellsUsed(map) == 0, "the core uses no cells");
        var spot = Expansion.PlacementsFor(map, PieceShape.Domino).First();
        map.AddRange(spot.Rooms);
        Check(Expansion.CellsUsed(map) == 2, "a two-cell room uses two");
        map.Add(new ExpansionRoom { X = 9000, Y = 9000, W = Expansion.GridCell, H = Expansion.GridCell, Surprise = 1 + (int)SurpriseShape.Stash });
        map.Add(new ExpansionRoom { X = 12000, Y = 9000, W = Expansion.GridCell, H = Expansion.GridCell, Floating = true });
        Check(Expansion.CellsUsed(map) == 2 && Expansion.StashCount(map) == 1, "a breach Stash and a room waiting off the map use none");
    }

    static ExpansionRoom NamedRoom(BuffRoomId id, bool on) => new ExpansionRoom { Kind = RoomKind.Buff, Mini = (byte)id, On = on, X = 900 * (int)id, Y = 9000, W = Expansion.GridCell, H = Expansion.GridCell };

    /// Two players on a bare Grid map in a break with the build round open.
    static void RoomCardGame(float dt, int wave, out Session[] s, out Game g, out Game cg, out Action noPicks)
    {
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = wave }, port, false, "Host", Role.Tank);
        var client = JoinAs(port, false, "Friend", Role.Dps);
        var both = s = new[] { host, client };
        WaitForGame(host, client, dt);
        var hg = g = host.Game; var fg = cg = client.Game;
        var skip = noPicks = () => { foreach (var p in hg.Players.Values) { p.PendingPicks = p.PendingLegendary = p.PendingMods = p.PendingCards = p.WavePicks = 0; p.StartPick = false; p.CardsDealt = true; p.LegendaryQueue.Clear(); p.Offer = null; } };
        Run(both, dt, 20f, () => hg.State == MatchState.Fighting && hg.Wave == wave, skip);
        foreach (var gg in new[] { hg, fg }) { gg.Diff.Set(DiffKnob.ArenaExpanding, 1f); gg.Expanded.Clear(); gg.Nodes.Clear(); }
        Run(both, dt, 0.6f, () => fg.Expanded.Count == CoreBoxes, skip);
        foreach (var p in hg.Players.Values) { Array.Clear(p.Hand, 0, p.Hand.Length); p.Vectors = 100; }
        ((List<EnemyType>)typeof(Game).GetField("spawnQueue", flags).GetValue(hg)).Clear();
        ((List<SquadDef>)typeof(Game).GetField("squadQueue", flags).GetValue(hg)).Clear();
        hg.Enemies.Clear();
        hg.DevSetGod(1, true); hg.DevSetGod(2, true);
        typeof(Game).GetMethod("OpenBuildRound", flags).Invoke(hg, null);
        hg.State = MatchState.Intermission; hg.StateTimer = 30f;
        skip();
        Run(both, dt, 1f, () => fg.ExpandOpen && fg.State == MatchState.Intermission, skip);
    }

    /// The host puts this card in the friend's hand and the friend plays it at the first spot; returns its index in Expanded (-1: refused).
    static int PlaceRoomCard(Session[] s, float dt, Game g, Game cg, PieceCard card, Action noPicks)
    {
        g.Players[2].Hand[0] = (int)card;
        Run(s, dt, 0.6f, () => cg.Players[2].Hand[0] == (int)card, noPicks);
        int n = g.Expanded.Count;
        var spots = g.CardPlacements(card);
        if (spots.Count == 0)
            return -1;
        cg.PlayPieceCard(0, spots[0].Orient, spots[0].X, spots[0].Y);
        Run(s, dt, 1f, () => g.Expanded.Count > n && cg.Expanded.Count == g.Expanded.Count, noPicks);
        return g.Expanded.Count > n ? n : -1;
    }

    static List<Enemy> GuardsOf(Game g, int room) => g.Enemies.Values.Where(e => e.GuardOf == room + 1 && e.Hp > 0f).ToList();

    static void BuffRoomsGameTest(float dt)
    {
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        Action<Game, string, object[]> call = (gg, name, args) => typeof(Game).GetMethod(name, flags).Invoke(gg, args);
        Session[] s; Game g, cg; Action noPicks;
        RoomCardGame(dt, 6, out s, out g, out cg, out noPicks);
        var friend = g.Players[2]; var me = g.Players[1];

        // Placed in the break: sealed, its guards asleep in it, its cell counted, nothing on yet.
        int f = PlaceRoomCard(s, dt, g, cg, PieceCard.Foundry, noPicks);
        Check(f >= 0 && g.Expanded[f].Kind == RoomKind.Buff && g.Expanded[f].Mini == (byte)BuffRoomId.Foundry && g.Expanded[f].Arriving && !g.Expanded[f].On && friend.Hand[0] == 0, "a Foundry card builds a sealed Foundry");
        Check(GuardsOf(g, f).Count == BuffRooms.GuardCount && GuardsOf(g, f).All(e => e.Dormant) && g.GuardsLeft(f) == BuffRooms.GuardCount, "15 guards sleep in it");
        Check(g.CellsUsed == 1 && cg.CellsUsed == 1 && cg.CellLimit == 12, "it uses one of the map's 12 cells, on both screens");
        Run(s, dt, 0.3f, null, noPicks);
        Check(g.BuffCount(BuffRoomId.Foundry) == 0, "nothing is on before the fight");
        float dmg = friend.Stats.DmgMult, hurt = friend.Stats.DamageTaken;

        // The wave starts: the guards come out awake. The last one down turns the room on, everywhere, on both screens.
        g.StateTimer = 0.01f;
        Run(s, dt, 3f, () => g.State == MatchState.Fighting && !g.Expanded[f].Arriving, noPicks);
        Check(!g.Expanded[f].Arriving && GuardsOf(g, f).Count == BuffRooms.GuardCount && GuardsOf(g, f).All(e => !e.Dormant), "the wave starts: it opens and its guards wake");
        foreach (var e in GuardsOf(g, f).Skip(1)) e.Hp = 0f;
        Run(s, dt, 0.3f, null, noPicks);
        Check(!g.Expanded[f].On && g.GuardsLeft(f) == 1, "one guard left: still off");
        Run(s, dt, 0.3f, () => cg.GuardsLeft(f) == 1, noPicks);
        Check(cg.GuardsLeft(f) == 1, "the friend's screen counts the guards left too");
        foreach (var e in GuardsOf(g, f)) e.Hp = 0f;
        Run(s, dt, 1f, () => cg.Expanded[f].On, noPicks);
        Check(g.Expanded[f].On && cg.Expanded[f].On && g.BuffCount(BuffRoomId.Foundry) == 1 && cg.BuffCount(BuffRoomId.Foundry) == 1, "the last guard falls: the Foundry is on, on both screens");
        Check(Math.Abs(friend.Stats.DmgMult / dmg - 1.2f) < 0.01f && Math.Abs(friend.Stats.DamageTaken / hurt - 1.08f) < 0.01f && Math.Abs(cg.Players[2].Stats.DmgMult - friend.Stats.DmgMult) < 0.01f, "the whole team deals 20% more and takes 8% more");
        Check(cg.BuffOnLast == BuffRoomId.Foundry && cg.BuffOnAt.Count == 1, "the friend's screen has the moment it turned on");

        // Boss health ignores it.
        float bossWith = g.BossPowerScale();
        var room = g.Expanded[f]; room.On = false; g.Expanded[f] = room;
        call(g, "NoteBuffRooms", null);
        Check(Math.Abs(g.BossPowerScale() - bossWith) < 0.001f && Math.Abs(friend.Stats.DmgMult - dmg) < 0.01f, "a boss's health is the same with or without a Foundry");

        // Guards that went without a fight (a continued run) are put back as the next wave starts.
        room.Guards = 0; g.Expanded[f] = room;
        call(g, "RaiseGuards", null);
        Check(GuardsOf(g, f).Count == BuffRooms.GuardCount && GuardsOf(g, f).All(e => !e.Dormant), "a room not on yet gets its guards back after a continue");
        foreach (var e in GuardsOf(g, f).Take(5)) e.Hp = 0f;
        Run(s, dt, 0.2f, null, noPicks);
        foreach (var e in GuardsOf(g, f)) g.Enemies.Remove(e.Id);  // (swept away, not beaten)
        call(g, "RaiseGuards", null);
        Check(GuardsOf(g, f).Count == 10 && g.GuardsLeft(f) == 10, "and only those still to beat after a boss wave swept them away");
        call(g, "TurnRoomOn", new object[] { f });
        foreach (var e in GuardsOf(g, f)) g.Enemies.Remove(e.Id);

        // What the others do, turned on by hand.
        Action<BuffRoomId, int> have = (id, n) =>
        {
            g.Expanded.RemoveRange(CoreBoxes, g.Expanded.Count - CoreBoxes);
            for (int i = 0; i < n; i++)
            {
                var q = Expansion.PlacementsFor(g.Expanded, PieceShape.Mono).First().Rooms[0];
                q.Kind = RoomKind.Buff; q.Mini = (byte)id; q.On = true;
                g.Expanded.Add(q);
            }
            typeof(Game).GetField("expWorld", flags).SetValue(g, null);
            call(g, "BroadcastExpansion", null);
            call(g, "NoteBuffRooms", null);
        };
        have(BuffRoomId.Mint, 2);
        me.Vectors = 0; me.MintCarry = 0f;
        call(g, "AddVectors", new object[] { me, 9 });
        call(g, "AddVectors", new object[] { me, 9 });
        Check(me.Vectors == 27, "two Mints: 18 vectors pay 27, parts carried (" + me.Vectors + ")");
        call(g, "OweMintElites", null);
        int elites = 0;
        g.Wave = 6;
        for (int i = 0; i < 30; i++) elites += (bool)typeof(Game).GetMethod("RollElite", flags).Invoke(g, new object[] { Defs.Get(EnemyType.Swarmer) }) ? 1 : 0;
        Check(elites == 2, "and two extra elites a wave (" + elites + ")");
        float hp0 = g.SpawnHp(EnemyType.Swarmer, 6), boss0 = g.SpawnHp(EnemyType.Warden, 6);
        have(BuffRoomId.Academy, 3);
        Check(Math.Abs(g.SpawnHp(EnemyType.Swarmer, 6) / hp0 - 1.18f) < 0.01f && Math.Abs(g.SpawnHp(EnemyType.Warden, 6) / boss0 - 1f) < 0.001f, "three Academies: enemies have 18% more health, bosses the same");
        have(BuffRoomId.Infirmary, 1);
        me.Hp = me.MaxHp * 0.3f; me.Wound = me.MaxHp * 0.1f;
        call(g, "InfirmaryHeals", new object[] { me });
        Check(me.Wound < 0.01f && Math.Abs(me.Hp / me.MaxHp - 0.4f) < 0.01f, "an Infirmary heals 20% of your health, the wound first");
        have(BuffRoomId.Treasury, 1);
        int nodes = g.Nodes.Count;
        g.Wave = 7; call(g, "PayTreasuries", null);
        bool odd = g.Nodes.Count == nodes;
        g.Wave = 8; call(g, "PayTreasuries", null);
        var tr = g.Expanded.Last();
        Check(odd && g.Nodes.Count == nodes + 1 && g.Nodes.Last().Kind == NodeKind.Chest && Expansion.NodeEncloses(tr, g.Nodes.Last()) && g.NodeSpot(nodes).CloserThan(g.Nodes.Last().Pos, 1f), "a Treasury puts up a chest in it after every second wave");
        call(g, "SpendNode", new object[] { nodes });
        g.Wave = 10; call(g, "PayTreasuries", null);
        Check(g.Nodes.Count == nodes + 1 && !g.Nodes[nodes].Spent, "an opened chest's place is used again");

        // The 12 cells: the thirteenth is refused.
        g.Wave = 6; g.State = MatchState.Intermission; g.StateTimer = 30f; g.ExpandOpen = true;
        have(BuffRoomId.Foundry, 12);
        Run(s, dt, 0.5f, () => cg.Expanded.Count == g.Expanded.Count, noPicks);
        Check(g.CellsLeft == 0 && g.CardPlacements(PieceCard.Bunker).Count == 0 && PlaceRoomCard(s, dt, g, cg, PieceCard.Bunker, noPicks) < 0, "with 12 cells used no card fits");
        var free = Expansion.PlacementsFor(g.Expanded, PieceShape.Mono).First();
        int full = g.Expanded.Count;
        cg.PlayPieceCard(0, free.Orient, free.X, free.Y);
        Run(s, dt, 0.5f, null, noPicks);
        Check(g.Expanded.Count == full && friend.Hand[0] == (int)PieceCard.Bunker, "the host refuses one more, the card stays");
        Check(Math.Abs(friend.Stats.DmgMult / dmg - 3.4f) < 0.02f, "twelve Foundries stack: 3.4x damage");

        // So it's scrapped instead.
        int vec = friend.Vectors, pays = g.CardScrapValue(PieceCard.Bunker);
        cg.ScrapCard(0);
        Run(s, dt, 0.6f, () => cg.Players[2].Hand[0] == 0, noPicks);
        Check(friend.Hand[0] == 0 && friend.Vectors == vec + pays && pays > 0, "a card that can't be placed is scrapped for vectors (" + pays + ")");

        // Saved and continued: a room that's on stays on. Kept through a map reset: the same.
        var save = new RunSave { Wave = 6, HasExpansion = true };
        save.Seats.Add(new SeatSave());
        save.Rooms.AddRange(g.Expanded);
        var back = RunSave.Parse(save.ToText());
        Check(back != null && back.Rooms.Count == g.Expanded.Count && back.Rooms.Skip(CoreBoxes).All(r => r.On && r.Kind == RoomKind.Buff && r.Mini == (byte)BuffRoomId.Foundry), "a save keeps which rooms are on");
        var keepList = new List<ExpansionRoom>(g.Expanded) { NamedRoom(BuffRoomId.LootRoom, true) };
        Check(!Expansion.KeepsakeChoices(keepList).Contains(keepList.Count - 1), "an opened Loot Room can't be kept");
        Check(Expansion.BestToKeep(g.Expanded, Expansion.KeepsakeChoices(g.Expanded)) == CoreBoxes, "with no votes a buff room that's on is kept");
        var kept = Expansion.PlaceKeepsake(g.Expanded, CoreBoxes, Expansion.GridCore());
        Check(kept.Count == 1 && kept[0].On && kept[0].Mini == (byte)BuffRoomId.Foundry, "a kept Foundry is still on, on the new map");
        s[0].Leave(""); s[1].Leave("");
    }

    /// The loot rooms: three chests, a mini-boss, a relic, a shrine.
    static void LootRoomCardsTest(float dt)
    {
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        Session[] s; Game g, cg; Action noPicks;
        RoomCardGame(dt, 6, out s, out g, out cg, out noPicks);

        int l = PlaceRoomCard(s, dt, g, cg, PieceCard.LootRoom, noPicks);
        Check(l >= 0 && GuardsOf(g, l).Count(e => e.Elite) == 2 && GuardsOf(g, l).Count == BuffRooms.GuardCount, "a Loot Room has 15 guards, two of them elites");
        int nodes = g.Nodes.Count;
        typeof(Game).GetMethod("TurnRoomOn", flags).Invoke(g, new object[] { l });
        var chests = g.Nodes.Skip(nodes).ToList();
        Check(chests.Count == 3 && chests.All(n => n.Kind == NodeKind.Chest && Expansion.NodeEncloses(g.Expanded[l], n)) && g.NodeChestKind(chests[0]) == ChestKind.Upgrade, "beaten, it holds three chests, one an Upgrade chest");
        Check(Enumerable.Range(nodes, 3).All(i => Enumerable.Range(nodes, 3).All(j => i == j || g.NodeSpot(i).DistanceTo(g.NodeSpot(j)) >= CellLayouts.ChestApart)), "each on a spot of its own");

        int b = PlaceRoomCard(s, dt, g, cg, PieceCard.MiniBossRoom, noPicks);
        Check(b >= 0 && g.Expanded[b].Kind == RoomKind.Gatekeeper && FactionMinis.Is((EnemyType)g.Expanded[b].Mini) && !g.Expanded[b].Arriving && !g.Expanded[b].Floating && Expansion.CellsOf(g.Expanded[b]) == 2,
            "a mini-boss room card builds an open two-cell room with the coming boss's mini-boss (" + (EnemyType)g.Expanded[b].Mini + ")");
        var area = g.ExpansionWorld.Areas[b + 1];
        Check(!area.Sealed, "it's not sealed");
        g.Players[1].Pos = g.Players[1].Disp = area.Mid + new V2(200f, 0f);
        Run(s, dt, 2f, () => g.Enemies.Values.Any(e => FactionMinis.Is(e.Type)), noPicks);
        var mini = g.Enemies.Values.FirstOrDefault(e => FactionMinis.Is(e.Type));
        Check(mini != null && area.Contains(mini.Pos, 40f), "walking in wakes its mini-boss");
        if (mini != null) mini.Hp = 0f;
        Run(s, dt, 1f, () => g.Expanded[b].Kind == RoomKind.Combat, noPicks);
        Check(g.Expanded[b].Kind == RoomKind.Combat && g.CellsUsed == 3, "beaten, it's an ordinary room, still two cells");

        nodes = g.Nodes.Count;
        int r = PlaceRoomCard(s, dt, g, cg, PieceCard.RelicRoom, noPicks);
        Check(r >= 0 && g.Expanded[r].Kind == RoomKind.Node && g.Nodes.Count == nodes + 1 && g.Nodes[nodes].Kind == NodeKind.Relic && Relics.IsFaction(Relics.ForNode(g.Nodes[nodes])) && GuardsOf(g, r).Count == BuffRooms.GuardCount,
            "a relic room card builds a guarded room with a faction relic (" + (r >= 0 ? Relics.Name(Relics.ForNode(g.Nodes[nodes])) : "") + ")");
        nodes = g.Nodes.Count;
        int h = PlaceRoomCard(s, dt, g, cg, PieceCard.ShrineRoom, noPicks);
        Check(h >= 0 && !g.Expanded[h].Arriving && g.Nodes.Count == nodes + 1 && g.Nodes[nodes].Kind == NodeKind.Shrine && GuardsOf(g, h).Count == 0, "a shrine room card builds an open room with a shrine, no guards");
        Run(s, dt, 0.5f, () => cg.Nodes.SequenceEqual(g.Nodes), noPicks);
        Check(cg.Nodes.SequenceEqual(g.Nodes), "the friend's game has the same nodes");
        Check(!Expansion.KeepsakeChoices(g.Expanded).Contains(l) && !Expansion.KeepsakeChoices(g.Expanded).Contains(r), "an opened Loot Room and a relic room can't be kept");
        s[0].Leave(""); s[1].Leave("");
    }

    /// The designs kept for one room (the Cell Editor's JOB): a Foundry's, any buff room's, the mini-boss room's.
    static void RoomJobsTest()
    {
        var keepCells = CellLayouts.All;
        var keepRooms = RoomDesigns.All;
        bool keepOld = CellLayouts.OldRoll;
        CellLayouts.OldRoll = false;
        try
        {
            var cell = CellGen.Empty("Works");
            cell.Node = new[] { 150, 450 };
            cell.Made = true;
            int at = CellLayouts.Add(cell), plainAt = CellLayouts.Add(CellGen.Empty("Yard"));
            Func<string, PieceShape, byte, string, RoomDesign> design = (name, shape, job, uses) =>
            {
                var d = RoomDesign.New(name, shape);
                d.Live = true; d.Node = job != 0; d.NodeFor = job;
                foreach (var slot in d.Slots) slot.Add(new RoomPick(uses, 1, 0));
                return d;
            };
            var foundry = design("Foundry floor", PieceShape.Mono, RoomDesign.JobOf(PieceCard.Foundry), "Works");
            var any = design("Any machine", PieceShape.Mono, RoomDesign.AnyBuff, "Works");
            var den = design("The den", PieceShape.Domino, RoomDesign.JobOf(PieceCard.MiniBossRoom), "Yard");
            var piece = design("Yard", PieceShape.Mono, 0, "Yard");
            bool reads = true;
            foreach (var d in new[] { foundry, any, den, piece })
            {
                var back = RoomDesigns.ParseRoom(RoomDesigns.Line(d));
                reads &= back.Node == d.Node && back.NodeFor == d.NodeFor && back.JobCard == d.JobCard && RoomDesigns.Line(back) == RoomDesigns.Line(d);
            }
            Check(reads && RoomDesigns.Line(foundry).EndsWith("\tfoundry") && RoomDesigns.Line(any).EndsWith("\tbuff") && RoomDesigns.Line(den).EndsWith("\tminibossroom"), "a room's job reads back from its line");
            Check(foundry.JobCard == PieceCard.Foundry && den.JobCard == PieceCard.MiniBossRoom && any.JobCard == PieceCard.None, "each job knows its card");
            Check(RoomDesign.JobOf(PieceCard.RelicRoom) == (byte)(NodeKind.Relic + 1) && RoomDesign.JobOf(PieceCard.Shop) == 0, "a relic room keeps the RELIC job, a shop has none");
            var longBuff = design("Long", PieceShape.Domino, RoomDesign.AnyBuff, "Works");
            var smallDen = design("Small den", PieceShape.Mono, den.NodeFor, "Works");
            var noSpot = design("No spot", PieceShape.Mono, foundry.NodeFor, "Yard");
            Check(new[] { foundry, any, den, piece }.All(d => RoomDesigns.Problems(d).Count == 0) && RoomDesigns.Problems(longBuff).Count == 1 && RoomDesigns.Problems(smallDen).Any(t => t.Contains("two cells"))
                && RoomDesigns.Problems(noSpot).Any(t => t.Contains("NODE")), "a buff room's design is one cell with a NODE spot, a mini-boss room's two cells without");

            var small = Expansion.PlacementsFor(Expansion.GridCore(), PieceShape.Mono)[0].Rooms[0];
            var wide = Expansion.PlacementsFor(Expansion.GridCore(), PieceShape.Domino)[0].Rooms[0];
            Func<ExpansionRoom, int, ExpansionRoom> put = (r, cells) => { var q = cells == 1 ? small : wide; q.Kind = r.Kind; q.Mini = r.Mini; q.On = r.On; q.Owner = 1; return q; };
            Func<ExpansionRoom, int> takes = r =>  // the cell its first plan holds (-1: open floor)
            {
                var plans = CellLayouts.Plans(new List<ExpansionRoom> { r });
                return plans.Count == 0 ? -1 : plans.Values.First().Layout;
            };
            var aFoundry = put(NamedRoom(BuffRoomId.Foundry, false), 1);
            var aMint = put(NamedRoom(BuffRoomId.Mint, true), 1);
            var aPiece = put(new ExpansionRoom { Kind = RoomKind.Combat }, 1);
            var mini = put(new ExpansionRoom { Kind = RoomKind.Gatekeeper, Mini = (byte)EnemyType.RiotCaptain }, 2);
            var won = mini; won.Kind = RoomKind.Combat;
            var twoPiece = put(new ExpansionRoom { Kind = RoomKind.Combat }, 2);
            RoomDesigns.All = new List<RoomDesign> { foundry, piece };
            Check(takes(aFoundry) == at && takes(aPiece) == plainAt, "a Foundry takes the Foundry's design, a piece never does");
            Check(takes(aMint) == plainAt, "a Mint with no design of its own takes a piece's");
            RoomDesigns.All = new List<RoomDesign> { any };
            Check(takes(aFoundry) == at && takes(aMint) == at && takes(aPiece) == -1, "a BUFF design fits every buff room, never a piece");
            RoomDesigns.All = new List<RoomDesign> { den };
            Check(takes(mini) == plainAt && takes(won) == plainAt && takes(twoPiece) == -1, "a mini-boss room takes its own design, and keeps it once it's won");
            RoomDesigns.All = new List<RoomDesign> { design("Hall", PieceShape.Domino, 0, "Yard") };
            Check(takes(mini) == -1 && takes(won) == -1 && takes(twoPiece) == plainAt, "with none it's open floor, before and after");

            RoomDesigns.All = new List<RoomDesign> { foundry };
            var map = new List<ExpansionRoom>(Expansion.GridCore());
            var spot = Expansion.PlacementsForCard(map, new List<MapNode>(), PieceCard.Foundry)[0].Rooms[0];
            spot.Kind = RoomKind.Buff; spot.Mini = (byte)BuffRoomId.Foundry; spot.Owner = 1;
            map.Add(spot);
            var built = Expansion.Build(map);
            CellLayouts.CellOf(spot.X + 1, spot.Y + 1, out int cx, out int cy);
            var turned = CellLayouts.TurnedOf(CellLayouts.Plans(map)[CellLayouts.CellKey(cx, cy)]).Node;
            Check(built.Areas[map.Count].Card == PieceCard.Foundry && built.Areas[map.Count].Spot.DistanceTo(CellLayouts.ToWorld(new V2(spot.X, spot.Y), turned[0], turned[1])) < 1f, "its machine stands on the design's NODE spot");
        }
        finally
        {
            CellLayouts.All = keepCells;
            CellLayouts.ForgetTurned();
            RoomDesigns.All = keepRooms;
            CellLayouts.OldRoll = keepOld;
        }
    }
}
