using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// Room fog (Docs/FogOfWar.md, Core/RoomFog.cs): a room the map gets after the core starts unseen for everyone; a player's
// line-of-sight cone (aim, stopped by walls) explores its cells for the whole team and shows what's in it; a mostly explored
// piece is seen for everyone; it's on the wire and in saves; bots scout unseen rooms.
static partial class Program
{
    static void RoomFogTest()
    {
        var core = Expansion.GridCore();
        Check(core.All(r => !RoomFog.StartsUnseen(r)), "the core never starts unseen");
        var room = new ExpansionRoom { X = 2000, Y = 0, W = 600, H = 600, Kind = Arena.RoomKind.Combat, Unseen = true };
        Check(RoomFog.StartsUnseen(room), "a built room starts unseen");
        var list = core.ToList(); list.Add(room);
        Check(RoomFog.UnseenCount(list) == 1, "the unseen count counts it");

        // Saves keep it; an old save's room (no field) is seen.
        var save = new RunSave { Wave = 6, HasExpansion = true };
        save.Seats.Add(new SeatSave());
        save.Rooms.AddRange(list);
        var back = RunSave.Parse(save.ToText());
        Check(back != null && back.Rooms.Count == list.Count && back.Rooms.Last().Unseen && back.Rooms.Take(2).All(r => !r.Unseen), "a save keeps which rooms are unseen");
        var line = save.ToText().Split('\n').Last(l => l.StartsWith("room "));
        save.Fog[4] = "FF0F";
        back = RunSave.Parse(save.ToText());
        Check(back != null && back.Fog.Count == 1 && back.Fog[4] == "FF0F", "a save keeps the explored cells");
        var oldLine = string.Join(" ", line.Split(' ').Reverse().Skip(6).Reverse());  // (before the Unseen, One-way, Tier, Sets, On and Roll fields)
        var old = RunSave.Parse(save.ToText().Replace(line, oldLine));
        Check(old != null && !old.Rooms.Last().Unseen, "an old save's rooms are seen");

        // Cover (owner Nov 30): a crate or pillar hides what's behind it, but exploring sees the floor over it.
        var rnd = new Random(3);
        var map = Expansion.GridCore().ToList();
        for (int k = 0; k < 8; k++)
            map.AddRange(Expansion.PlacementsFor(map, k % 2 == 0 ? PieceShape.Domino : PieceShape.Mono).OrderBy(_ => rnd.Next()).First().Rooms);
        var wd = Expansion.Build(map);
        bool coverHides = false;
        foreach (var cv in wd.Cover)
        {
            float w = cv.Round ? cv.R : cv.HW;
            V2 from = cv.Pos - new V2(w + 60f, 0f), to = cv.Pos + new V2(w + 60f, 0f);
            if (RoomFog.Blocked(wd, from, to) || wd.WallGrid().Blocks(from, to, 0f))
            {
                if (wd.WallGrid().Blocks(from, to, 0f))
                    continue;  // (a wall in the way too)
                coverHides = !RoomFog.Sees(wd, from, 0f, to) && RoomFog.Sees(wd, from, 0f, to, RoomFog.ConeReach, false);
                break;
            }
        }
        Check(wd.Cover.Length > 0 && coverHides, "cover hides what's behind it, but exploring sees over it");
        V2 o = new V2(0f, 0f);
        var open = World.Single;  // (no walls)
        Check(RoomFog.Sees(open, o, 0f, V2.FromAngle(0.95f) * 600f) && !RoomFog.Sees(open, o, 0f, V2.FromAngle(1.15f) * 600f), "a 120 degree cone");
        Check(RoomFog.Sees(open, o, 0f, new V2(-240f, 0f)) && !RoomFog.Sees(open, o, 0f, new V2(-270f, 0f)), "a 250 px circle all round");
    }

    /// The fog is switched off in the game (`RoomFog.On`): its own checks turn it on.
    static void WithRoomFog(Action check)
    {
        RoomFog.On = true;
        try { check(); }
        finally { RoomFog.On = false; }
    }

    // The game as it is, fog off: a built room is seen at once by everyone and hides nothing, its sleepers sleep on until somebody
    // looks at them from close, and a bot goes to wake them.
    static void NoRoomFogTest(float dt)
    {
        Check(!RoomFog.On, "the fog is off");
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 6 }, port, false, "Host", Role.Tank);
        var client = JoinAs(port, false, "Friend", Role.Dps);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game; var cg = client.Game;
        Action noPicks = () => { foreach (var p in g.Players.Values) { p.PendingPicks = p.PendingLegendary = p.PendingMods = p.PendingCards = 0; p.LegendaryQueue.Clear(); p.Offer = null; p.InvulnT = 1f; } };
        Run(s, dt, 20f, () => g.State == MatchState.Fighting && g.Wave == 6, noPicks);
        foreach (var gg in new[] { g, cg }) { gg.Diff.Set(DiffKnob.ArenaExpanding, 1f); gg.Expanded.Clear(); gg.Nodes.Clear(); gg.ExpandOpen = true; }
        Run(s, dt, 0.6f, () => cg.Expanded.Count == CoreBoxes, noPicks);
        WithPlacedEnemies(() =>
        {
            g.Players[2].Hand[0] = (int)Expansion.MakePieceCardMods(PieceShape.Mono, 0);
            var opt = Expansion.PlacementsFor(g.Expanded, PieceShape.Mono).First();
            var before = new HashSet<int>(g.Enemies.Keys);
            cg.PlayPieceCard(0, opt.Orient, opt.X, opt.Y);
            Run(s, dt, 1f, () => cg.Expanded.Count > CoreBoxes, noPicks);
            var sleepers = g.Enemies.Values.Where(e => !before.Contains(e.Id) && e.Dormant).ToList();
            Run(s, dt, 2f, null, noPicks);
            Check(sleepers.Count == 3 && g.Expanded.Concat(cg.Expanded).All(r => !r.Unseen), "a built room is seen at once on both screens (" + sleepers.Count + " sleepers)");
            Check(sleepers.All(e => e.Dormant && !g.FogHidesEnemy(e) && cg.Enemies.ContainsKey(e.Id) && !cg.FogHidesEnemy(cg.Enemies[e.Id])), "its enemies show, still asleep");
            var scout = typeof(Game).GetMethod("NearestSleeper", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var to = (V2?)scout.Invoke(g, new object[] { g.Players[1].Pos });
            Check(to.HasValue && sleepers.Any(e => e.Pos.CloserThan(to.Value, 1f)), "a bot with nothing to fight heads for them");
            var look = Enumerable.Range(0, 16).Select(k => sleepers[0].Pos + V2.FromAngle(k * MathX.Tau / 16f) * 150f).First(q => !RoomFog.Blocked(g.CurrentWorld, q, sleepers[0].Pos));
            aimOverride = sleepers[0].Pos;
            Run(s, dt, 1f, () => sleepers.All(e => !e.Dormant), () => { noPicks(); g.Players[1].Pos = look; });
            Check(sleepers.All(e => !e.Dormant), "looked at from close, the room wakes");
        });
        aimOverride = null;
        host.Leave(""); client.Leave("");
    }

    static void RoomFogGameTest(float dt)
    {
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 6 }, port, false, "Host", Role.Tank);
        var client = JoinAs(port, false, "Friend", Role.Dps);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game; var cg = client.Game;
        Action noPicks = () => { foreach (var p in g.Players.Values) { p.PendingPicks = p.PendingLegendary = p.PendingMods = p.PendingCards = 0; p.LegendaryQueue.Clear(); p.Offer = null; } };
        Run(s, dt, 20f, () => g.State == MatchState.Fighting && g.Wave == 6, noPicks);
        foreach (var gg in new[] { g, cg })
        {
            gg.Diff.Set(DiffKnob.ArenaExpanding, 1f);
            gg.Expanded.Clear(); gg.Nodes.Clear(); gg.ExpandOpen = true;
        }
        Run(s, dt, 0.6f, () => cg.Expanded.Count == CoreBoxes, noPicks);
        Check(g.Expanded.Count == CoreBoxes && g.Expanded.All(r => !r.Unseen) && cg.Expanded.All(r => !r.Unseen), "the core starts seen");

        // Two pieces: both go up unseen on both screens.
        var friend = g.Players[2];
        friend.Hand[0] = (int)Expansion.MakePieceCard(PieceShape.Domino);
        friend.Hand[1] = (int)Expansion.MakePieceCard(PieceShape.Mono);
        var a = Expansion.PlacementsFor(g.Expanded, PieceShape.Domino).First();
        cg.PlayPieceCard(0, a.Orient, a.X, a.Y);
        Run(s, dt, 1f, () => cg.Expanded.Count == CoreBoxes + a.Rooms.Count, noPicks);
        int aHead = CoreBoxes, bHead = g.Expanded.Count;
        var b = Expansion.PlacementsFor(g.Expanded, PieceShape.Mono).First(o => !o.Rooms.Any(r => r.X < g.Expanded[aHead].X1 + 100 && r.X1 > g.Expanded[aHead].X - 100 && r.Y < g.Expanded[aHead].Y1 + 100 && r.Y1 > g.Expanded[aHead].Y - 100));
        int slot = Array.FindIndex(friend.Hand, h => h == (int)Expansion.MakePieceCard(PieceShape.Mono));
        cg.PlayPieceCard(slot, b.Orient, b.X, b.Y);
        Run(s, dt, 1f, () => cg.Expanded.Count == bHead + b.Rooms.Count, noPicks);
        Check(g.Expanded.Count == bHead + b.Rooms.Count && g.Expanded.Skip(CoreBoxes).All(r => r.Unseen) && cg.Expanded.Skip(CoreBoxes).All(r => r.Unseen), "new pieces go up unseen, every box, on both screens");
        Check(RoomFog.UnseenCount(g.Expanded) == 2, "two unseen rooms");
        Run(s, dt, 0.3f, null, noPicks);

        // Fog hides what's inside unless a player is close; bots head for the nearest one.
        var head = g.Expanded[aHead];
        var mid = new V2((head.X + head.X1) / 2f, (head.Y + head.Y1) / 2f);
        bool far = g.Players.Values.All(p => p.Pos.FartherThan(mid, RoomFog.ConeReach));
        Check(cg.UnseenAt(mid) && (!far || cg.FogHides(mid)), "inside an unseen room is hidden from afar");
        Check(cg.NearestUnseen(g.Players[1].Pos).HasValue, "a bot has an unseen room to scout");

        // The cone: a player in the middle facing +x sees ahead (and the circle round them), not behind; walls stop it.
        var wd = g.CurrentWorld;
        var area = wd.Areas[aHead + 1];
        Check(RoomFog.Sees(wd, mid, 0f, mid + new V2(250f, 0f)) && !RoomFog.Sees(wd, mid, 0f, mid + new V2(-290f, 0f)), "the cone sees ahead, not behind");
        Check(RoomFog.Sees(wd, mid, 0f, mid + new V2(-100f, 0f)), "the close circle sees all round");
        Check(!RoomFog.Sees(wd, mid, 0f, mid + new V2(RoomFog.ConeReach + 50f, 0f)), "the cone has a reach");
        var wall = wd.Walls()[0];
        Check(RoomFog.Blocked(wd, wall.Pos - new V2(wall.HW + 40f, 0f), wall.Pos + new V2(wall.HW + 40f, 0f)) && !RoomFog.Blocked(wd, mid, mid + new V2(20f, 0f)), "a wall in the way blocks the line");
        aimOverride = mid + new V2(1000f, 0f);  // (the player faces +x)
        Action face = () => { noPicks(); g.Players[1].Pos = mid; };
        Run(s, dt, 0.6f, null, face);
        int fc = (int)((mid.X + 200f - area.Min.X) / RoomFog.Cell), fr = (int)((mid.Y - area.Min.Y) / RoomFog.Cell);
        int bc = (int)((mid.X - 290f - area.Min.X) / RoomFog.Cell);
        Check(g.Expanded[aHead].Unseen && cg.Expanded[aHead].Unseen, "a look from the middle doesn't see the whole room");
        Check(g.FogExplored(aHead, fc, fr) && !g.FogExplored(aHead, bc, fr), "the cone explores ahead and not behind");
        Check(cg.FogExplored(aHead, fc, fr) && !cg.FogExplored(aHead, bc, fr), "the friend's game has the same cells");
        Check(!g.FogHides(mid + new V2(200f, 0f)) && g.FogHides(mid + new V2(-290f, 0f)), "what the cone is on shows, what it isn't on stays hidden");

        // An enemy in the fog is hidden whole: no body, no name, no sound (owner Dec 3). A Rioter walking in the dark makes no step, no yell;
        // walked into the light it's heard.
        {
            var upd = typeof(Game).GetMethod("UpdateMeleeSounds", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            V2 dark = mid + new V2(-290f, 0f), lit = mid + new V2(200f, 0f);
            var riot = new Enemy { Id = 987001, Type = EnemyType.Rioter, Def = Defs.Get(EnemyType.Rioter), Hp = 40f, Pos = dark, Disp = dark };
            g.Enemies[riot.Id] = riot;
            g.Sounds.Clear();
            for (int i = 0; i < 6; i++) { riot.Pos += new V2(0f, i % 2 == 0 ? 8f : -8f); upd.Invoke(g, new object[] { 0.3f }); }
            bool hiddenQuiet = g.FogHidesEnemy(riot) && !g.Sounds.Any(c => c.Sfx == Sfx.RiotStep || c.Sfx == Sfx.RiotYell);
            g.Enemies.Remove(riot.Id);
            upd.Invoke(g, new object[] { 0.3f });
            bool deathQuiet = !g.Sounds.Any(c => c.Sfx == Sfx.RiotDie);
            var riot2 = new Enemy { Id = 987002, Type = EnemyType.Rioter, Def = Defs.Get(EnemyType.Rioter), Hp = 40f, Pos = lit, Disp = lit };
            g.Enemies[riot2.Id] = riot2;
            g.Sounds.Clear();
            for (int i = 0; i < 6; i++) { riot2.Pos += new V2(0f, i % 2 == 0 ? 8f : -8f); upd.Invoke(g, new object[] { 0.3f }); }
            bool litHeard = !g.FogHidesEnemy(riot2) && g.Sounds.Any(c => c.Sfx == Sfx.RiotStep);
            g.Enemies.Remove(riot2.Id);
            upd.Invoke(g, new object[] { 0.3f });
            g.Sounds.Clear();
            Check(hiddenQuiet && deathQuiet && litHeard, "an enemy hidden by room fog makes no sound, not even its death; one in sight is heard");
        }

        float spin = 0f; int tick = 0;
        // (the stops are the middle, then the four corners and the four edge middles of the box, 110 px in: fins inside cast shadows, so a few spots in the middle leave the corners dark)
        V2 half = (area.Max - area.Min) * 0.5f - new V2(110f, 110f);
        var stops = new[] { V2.Zero, new V2(half.X, half.Y), new V2(-half.X, -half.Y), new V2(-half.X, half.Y), new V2(half.X, -half.Y), new V2(half.X, 0f), new V2(-half.X, 0f), new V2(0f, half.Y), new V2(0f, -half.Y) };
        // The host's player turns on the spot at a few points (fins inside cast shadows): the cone sweeps the whole piece, and it's seen on both screens; the second stays unseen.
        Run(s, dt, 24f, () => cg.Expanded.Count > aHead && !cg.Expanded[aHead].Unseen, () => { noPicks(); g.Players[1].Pos = mid + stops[(tick++ / 120) % stops.Length]; spin += 0.05f; aimOverride = mid + V2.FromAngle(spin) * 1000f; });
        var group = Expansion.GroupOf(g.Expanded, aHead);
        Check(group.All(i => !g.Expanded[i].Unseen) && group.All(i => !cg.Expanded[i].Unseen), "exploring most of it reveals the whole piece for everyone (" + group.Count + " boxes)");
        Check(g.Expanded[bHead].Unseen && cg.Expanded[bHead].Unseen, "the other room stays unseen");
        Check(!cg.UnseenAt(mid) && !cg.FogHides(mid), "inside a seen room shows");
        Check(g.Expanded.Count == bHead + b.Rooms.Count && cg.Expanded.Count == g.Expanded.Count, "a reveal doesn't rebuild the map");
        aimOverride = null;
        host.Leave(""); client.Leave("");
    }

    static void RoomFogBotTest(float dt)
    {
        // A bot with nothing to fight walks into the unseen room and reveals it.
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 1, StartWave = 6 }, port, true, "Bot", Role.Dps);
        var s = new[] { host };
        var g = host.Game;
        host.StartMatch();
        Action noPicks = () => { foreach (var p in g.Players.Values) { p.PendingPicks = p.PendingLegendary = p.PendingMods = p.PendingCards = 0; p.LegendaryQueue.Clear(); p.Offer = null; } };
        Run(s, dt, 20f, () => g.State == MatchState.Fighting && g.Wave == 6, noPicks);
        g.DevSetGod(1, true);
        g.BotLevel = BotSkill.Good;
        g.Diff.Set(DiffKnob.ArenaExpanding, 1f);
        g.Expanded.Clear(); g.Nodes.Clear(); g.ExpandOpen = true;
        Run(s, dt, 0.6f, () => g.Expanded.Count == CoreBoxes, noPicks);
        var me = g.Players.Values.First();
        me.Hand[0] = (int)Expansion.MakePieceCard(PieceShape.Mono);
        var opt = Expansion.PlacementsFor(g.Expanded, PieceShape.Mono).First();
        g.PlayPieceCard(0, opt.Orient, opt.X, opt.Y);
        Run(s, dt, 1f, () => g.Expanded.Count == CoreBoxes + 1, noPicks);
        Check(g.Expanded.Count == CoreBoxes + 1 && g.Expanded[CoreBoxes].Unseen, "the bot's room goes up unseen");
        Action calm = () => { noPicks(); g.Enemies.Clear(); };
        Run(s, dt, 25f, () => !g.Expanded[CoreBoxes].Unseen, calm);
        Check(!g.Expanded[CoreBoxes].Unseen, "with nothing to fight the bot scouts it");
        host.Leave("");
    }

    // Dormant groups (Core/DormantGroups.cs): the enemies a built piece's cells place (ENEMY spots) sleep in it until it is seen or hit.
    static void DormantGroupsTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 6 }, port, false, "Host", Role.Tank);
        var client = JoinAs(port, false, "Friend", Role.Dps);
        var s = new[] { host, client };
        WaitForGame(host, client, dt);
        var g = host.Game; var cg = client.Game;
        Action noPicks = () => { foreach (var p in g.Players.Values) { p.PendingPicks = p.PendingLegendary = p.PendingMods = p.PendingCards = 0; p.LegendaryQueue.Clear(); p.Offer = null; p.InvulnT = 1f; } };
        Run(s, dt, 20f, () => g.State == MatchState.Fighting && g.Wave == 6, noPicks);
        foreach (var gg in new[] { g, cg })
        {
            gg.Diff.Set(DiffKnob.ArenaExpanding, 1f);
            gg.Expanded.Clear(); gg.Nodes.Clear(); gg.ExpandOpen = true;
        }
        Run(s, dt, 0.6f, () => cg.Expanded.Count == CoreBoxes, noPicks);
        WithPlacedEnemies(() =>  // (every cell places a group of three of the faction's basic enemy)
        {
            var friend = g.Players[2];
            friend.Hand[0] = (int)Expansion.MakePieceCardMods(PieceShape.Domino, PieceMods.Combat.Set(0, 1));
            var a = Expansion.PlacementsFor(g.Expanded, PieceShape.Domino).First();
            var before = new HashSet<int>(g.Enemies.Keys);
            cg.PlayPieceCard(0, a.Orient, a.X, a.Y);
            Run(s, dt, 1f, () => cg.Expanded.Count > CoreBoxes, noPicks);
            var sleepers = g.Enemies.Values.Where(e => !before.Contains(e.Id) && e.Dormant).ToList();
            const int size = 3;  // (the placed group's count)
            var basic = g.FactionRoleType(FactionRole.Basic);
            Check(sleepers.Count == 2 * size, "a Combat domino: each of its two cells' placed group sleeps in it (" + sleepers.Count + ")");
            Check(sleepers.All(e => e.Type == basic), "a faction spot is the wave's faction's basic enemy (" + basic + ")");
            Check(sleepers.All(e => g.UnseenAt(e.Pos)), "they sleep in the unseen room");
            Run(s, dt, 0.4f, null, noPicks);
            Check(sleepers.All(e => cg.Enemies.ContainsKey(e.Id) && cg.Enemies[e.Id].Dormant), "the friend's game sees them asleep");
            int foes = g.Foes();
            Check(foes == g.Enemies.Values.Count(e => !e.Dormant && !Game.IsPlanted(e.Type)), "they don't count for the wave");
            var at = sleepers.ToDictionary(e => e.Id, e => e.Pos);
            Run(s, dt, 2f, null, noPicks);
            Check(sleepers.All(e => e.Dormant && e.Pos.CloserThan(at[e.Id], 1f)), "they don't move while the room is unseen");

            // One hit from the doorway wakes its room's groups.
            var hurt = typeof(Game).GetMethod("HurtEnemy", flags);
            hurt.Invoke(g, new object[] { sleepers[0], 1f, 1 });
            Check(sleepers.All(e => !e.Dormant), "a hit wakes the room's groups");
            Run(s, dt, 0.4f, null, noPicks);
            Check(sleepers.Where(e => e.Hp > 0f).All(e => cg.Enemies.ContainsKey(e.Id) && !cg.Enemies[e.Id].Dormant), "the friend's game sees them wake");

            // A second piece: a player looking at its group from close wakes it.
            var combatMono = Expansion.MakePieceCardMods(PieceShape.Mono, PieceMods.Combat.Set(0, 1));
            friend.Hand[1] = (int)combatMono;
            int n0 = g.Expanded.Count;
            var b = Expansion.PlacementsFor(g.Expanded, PieceShape.Mono).Last();
            before = new HashSet<int>(g.Enemies.Keys);
            int slot = Array.FindIndex(friend.Hand, h => h == (int)combatMono);
            cg.PlayPieceCard(slot, b.Orient, b.X, b.Y);
            Run(s, dt, 1f, () => g.Expanded.Count > n0, noPicks);
            var second = g.Enemies.Values.Where(e => !before.Contains(e.Id) && e.Dormant).ToList();
            Check(second.Count == size, "the one-cell piece holds its cell's placed group (" + second.Count + ")");
            var room = g.Expanded[n0];
            var mid = new V2((room.X + room.X1) / 2f, (room.Y + room.Y1) / 2f);
            // (a fin inside the room can stand in the way: take a spot with a clear line to the first sleeper)
            var look = new V2[] { new V2(100f, 0f), new V2(-100f, 0f), new V2(0f, 100f), new V2(0f, -100f), new V2(70f, 70f), new V2(-70f, -70f) }
                .Select(o => second[0].Pos + o).First(q => !RoomFog.Blocked(g.CurrentWorld, q, second[0].Pos));
            aimOverride = second[0].Pos;
            Run(s, dt, 1f, () => second.All(e => !e.Dormant), () => { noPicks(); g.Players[1].Pos = look; });
            Check(second.All(e => !e.Dormant), "looking at a group from close wakes it");

            // A plain piece plants its cells' placed enemies too; a cell with no ENEMY spot holds nobody, Combat or not (no rolled groups).
            foreach (bool bare in new[] { false, true })
            {
                if (bare)
                {
                    CellLayouts.All = new[] { CellGen.Empty("Bare") };
                    CellLayouts.ForgetTurned();
                }
                friend.Hand[0] = (int)Expansion.MakePieceCardMods(PieceShape.Mono, bare ? PieceMods.Combat.Set(0, 1) : 0);
                int n1 = g.Expanded.Count;
                var pl = Expansion.PlacementsFor(g.Expanded, PieceShape.Mono).Last();
                var before2 = new HashSet<int>(g.Enemies.Keys);
                cg.PlayPieceCard(0, pl.Orient, pl.X, pl.Y);
                Run(s, dt, 1f, () => g.Expanded.Count > n1, noPicks);
                int slept = g.Enemies.Values.Count(e => !before2.Contains(e.Id) && e.Dormant);
                Check(bare ? slept == 0 : slept == size, bare ? "a Combat piece over cells with no ENEMY spot holds nobody (" + slept + ")" : "a plain piece holds its cells' placed group (" + slept + ")");
            }

            // Ground you have explored stays shown (owner Nov 20): a static thing there isn't hidden again when you look away.
            int ri = g.Expanded.Count - 1;
            var rr = g.Expanded[ri]; rr.Unseen = true; g.Expanded[ri] = rr;
            var fogArea = g.CurrentWorld.Areas[ri + 1];
            RoomFog.Grid(fogArea, out int fcols, out int frows);
            var fogBits = new byte[(fcols * frows + 7) / 8];
            int fbit = 3 * fcols + 2; fogBits[fbit >> 3] |= (byte)(1 << (fbit & 7));
            var fogArr = new byte[g.Expanded.Count][]; fogArr[ri] = fogBits;
            typeof(Game).GetField("fogCells", flags).SetValue(g, fogArr);
            var seenSpot = fogArea.Min + new V2(2.5f * RoomFog.Cell, 3.5f * RoomFog.Cell);
            var darkSpot = fogArea.Max - new V2(30f, 30f);
            Check(g.UnseenAt(seenSpot) && g.FogRevealedAt(seenSpot) && !g.FogRevealedAt(darkSpot), "ground that has been explored counts as revealed, the rest of the unseen room doesn't");
        });
        aimOverride = null;
        host.Leave(""); client.Leave("");
    }
}
