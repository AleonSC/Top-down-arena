using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Arena;

// The Dec 2 2026 audit's fixes (the build screen and rooms, checkpoints and their retries): a Field Hospital packing up
// shifts the rooms' fog with them, a retry keeps an away player's seat, Cores and rerolls aren't doubled, and a new run
// forgets the last one's breaches, turret wrecks and graphs; old saves lose their retired vendor cards and rooms.
static partial class Program
{
    const BindingFlags AuditPriv = BindingFlags.NonPublic | BindingFlags.Instance;

    static void DecAuditFixesTest(float dt)
    {
        DecAuditRetryTest(dt);
        DecAuditHospitalFogTest(dt);
        DecAuditResetTest(dt);
        DecAuditOldSaveTest();
        DecAuditBalanceTest();
    }

    /// 3 players; one leaves on wave 6; the others wipe and retry: the leaver's seat waits, the save keeps 3 seats, the leaver
    /// can rejoin; Cores found after the checkpoint don't carry into the retry; a retried wave start hands out no extra rerolls.
    static void DecAuditRetryTest(float dt)
    {
        string folder = Path.Combine(Path.GetTempPath(), "arena-dec-" + Guid.NewGuid().ToString("N").Substring(0, 6));
        SaveStore.Folder = folder;
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 3, StartWave = 4 }, port, false, "Host", Role.Tank);
        var client = JoinAs(port, false, "Friend", Role.Dps);
        var c2 = JoinAs(port, false, "Leaver", Role.Healer);
        WaitForGame(host, client, dt);
        var g = host.Game;
        foreach (var p in g.Players.Values) g.DevSetGod(p.Id, true);
        var spawnQ = (IList)typeof(Game).GetField("spawnQueue", AuditPriv).GetValue(g);
        var squadQ = (IList)typeof(Game).GetField("squadQueue", AuditPriv).GetValue(g);
        Action noPicks = () => { foreach (var p in g.Players.Values) { p.PendingPicks = p.PendingLegendary = p.PendingMods = p.PendingCards = 0; p.PrizePicks = 0; p.PendingMilestones = 0; p.LegendaryQueue.Clear(); p.Offer = null; } };
        Action clear = () => { noPicks(); if (g.PathOffer != null) { g.ChoosePath(0); client.Game.ChoosePath(0); } spawnQ.Clear(); squadQ.Clear(); foreach (var e in g.Enemies.Values) e.Hp = 0f; };
        Run(new[] { host, client, c2 }, dt, 120f, () => g.State == MatchState.Fighting && g.Wave == 6, clear);
        g.CoresFound = 3;  // (found after the wave's save)
        int leaverId = g.Players.Values.First(p => p.Name == "Leaver").Id;
        c2.Leave("");
        Run(new[] { host, client }, dt, 1f);
        foreach (var p in g.Players.Values) g.DevSetGod(p.Id, false);
        for (int i = 0; i < 3; i++) spawnQ.Add(EnemyType.Grunt);
        foreach (var p in g.Players.Values) { p.Hp = 0f; p.Downed = true; p.ReviveToken = false; p.SecondWind = false; }
        Run(new[] { host, client }, dt, 3f, () => g.State == MatchState.GameOver);
        Run(new[] { host, client }, dt, 0.5f);
        var cp = SaveStore.Read(g.RunId);
        Check(g.RetryReady && cp != null, "a wipe with a life left offers the retry");
        if (cp == null)
            return;
        host.RetryRun();
        foreach (var p in g.Players.Values) g.DevSetGod(p.Id, true);
        Run(new[] { host, client }, dt, 60f, () => g.State == MatchState.Fighting, noPicks);
        Run(new[] { host, client }, dt, 0.5f);
        var after = SaveStore.Read(g.RunId);
        Console.WriteLine("  retry: players {0}, away {1}, seats {2} -> {3}, Cores {4} (checkpoint {5}), host rerolls saved {6} -> {7}",
            g.Players.Count, g.Away.Count, cp.Seats.Count, after.Seats.Count, g.CoresFound, cp.Cores, cp.Seats[0].Rerolls, after.Seats[0].Rerolls);
        Check(g.Away.ContainsKey(leaverId) && after.Seats.Count == 3, "a player away at the wipe keeps their seat through the retry (and in its save)");
        Check(g.CoresFound == cp.Cores, "the retry's Cores are the checkpoint's (the wiped attempt's aren't paid too)");
        Check(after.Seats[0].Rerolls == cp.Seats[0].Rerolls, "a retried wave start's rerolls aren't saved on top of the save's");
        var c3 = JoinAs(port, false, "Leaver", Role.Healer);
        Run(new[] { host, client, c3 }, dt, 3f);
        Check(g.Players.ContainsKey(leaverId) && g.Players[leaverId].Name == "Leaver", "the leaver rejoins the retried run in their seat");
        host.Leave(""); client.Leave(""); c3.Leave("");
        try { Directory.Delete(folder, true); } catch (IOException) { }
    }

    /// A Field Hospital packing up mid-wave with a room built after it: the later rooms' explored fog moves down with them,
    /// and the fog scan doesn't throw on another room's cells.
    static void DecAuditHospitalFogTest(float dt)
    {
        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Host", Role.Tank);
        var client = JoinAs(port, false, "Friend", Role.Dps);
        WaitForGame(host, client, dt);
        var g = host.Game;
        g.Diff.Set(DiffKnob.ArenaExpanding, 1f);
        for (int i = 0; i < 600 && !g.RoomsOn; i++) { host.Poll(); g.FixedStep(dt, new PlayerInput()); g.Update(dt); client.Poll(); client.Game.FixedStep(dt, new PlayerInput()); }
        var map = Expansion.GridCore();
        var hosp = Expansion.PlacementsFor(map, PieceShape.Mono)[0].Rooms;
        for (int i = 0; i < hosp.Count; i++) { var q = hosp[i]; q.Kind = RoomKind.Hospital; hosp[i] = q; }
        map.AddRange(hosp);
        int hospIdx = map.Count - 1;
        map.AddRange(Expansion.PlacementsFor(map, PieceShape.Mono)[0].Rooms);
        int monoIdx = map.Count - 1;
        map.AddRange(Expansion.PlacementsFor(map, PieceShape.TriI)[0].Rooms);
        for (int i = hospIdx + 1; i < map.Count; i++) { var q = map[i]; q.Unseen = true; map[i] = q; }
        UseMap(new[] { g }, map);
        typeof(Game).GetMethod("SettleRoomFog", AuditPriv).Invoke(g, null);
        RoomFog.Grid(g.CurrentWorld.Areas[monoIdx + 1], out int cols, out int rows);
        typeof(Game).GetMethod("FogSetCell", AuditPriv).Invoke(g, new object[] { monoIdx, 0, (cols * rows + 7) / 8 });
        var mid = new V2(map[hospIdx].X + map[hospIdx].W / 2, map[hospIdx].Y + map[hospIdx].H / 2);
        int gone = Expansion.HospitalAt(g.Expanded, mid);  // (as the hospital zone's end does: FieldHospital.cs)
        Expansion.RemoveHospital(g.Expanded, mid);
        typeof(Game).GetMethod("RoomRemovedAt", AuditPriv).Invoke(g, new object[] { gone });
        typeof(Game).GetField("expWorld", AuditPriv).SetValue(g, null);
        var a = g.CurrentWorld.Areas[monoIdx];
        bool moved = g.FogExplored(monoIdx - 1, 0, 0) && !g.FogExplored(monoIdx, 0, 0);
        foreach (var p in g.Players.Values) { p.Pos = p.Disp = a.Max - new V2(60, 60); p.Downed = false; }
        string threw = null;
        try { typeof(Game).GetMethod("ScanFog", AuditPriv).Invoke(g, null); }
        catch (TargetInvocationException e) { threw = e.InnerException.GetType().Name; }
        Console.WriteLine("  hospital packed up: the mono's fog moved down {0}, scan threw {1}", moved, threw ?? "nothing");
        Check(moved, "a hospital packing up moves the later rooms' explored fog down with them");
        Check(threw == null, "the fog scan after a hospital packs up doesn't throw");
        host.Leave(""); client.Leave("");
    }

    /// A new run forgets the last one's breaches, turret wrecks, trap waits and Cores; a run with lobby bots has no lives.
    static void DecAuditResetTest(float dt)
    {
        var g = new Session().Game;
        var t = typeof(Game);
        t.GetField("breachCache", AuditPriv).SetValue(g, new Breach[1]);
        t.GetField("breachWave", AuditPriv).SetValue(g, 3);
        t.GetField("breachPinned", AuditPriv).SetValue(g, true);
        ((System.Collections.Generic.HashSet<long>)t.GetField("trapWrecks", AuditPriv).GetValue(g)).Add(12345L);
        ((System.Collections.Generic.Dictionary<long, int>)t.GetField("trapShots", AuditPriv).GetValue(g))[12345L] = 20;
        t.GetMethod("ResetExpansion", AuditPriv).Invoke(g, null);
        bool breaches = t.GetField("breachCache", AuditPriv).GetValue(g) == null && (int)t.GetField("breachWave", AuditPriv).GetValue(g) == -1 && !(bool)t.GetField("breachPinned", AuditPriv).GetValue(g);
        bool wrecks = ((System.Collections.Generic.HashSet<long>)t.GetField("trapWrecks", AuditPriv).GetValue(g)).Count == 0
            && ((System.Collections.Generic.Dictionary<long, int>)t.GetField("trapShots", AuditPriv).GetValue(g)).Count == 0;
        Check(breaches, "a new run forgets the last run's breaches (no pinned wave-3 breaches on the old map)");
        Check(wrecks, "a new run's turrets start whole and loaded");
        g.Unrecorded = g.BotParty = true;
        Check(g.LivesMax == 0, "a run with lobby bots shows no lives (it is never saved, so it can't respawn)");
    }

    /// An old save's retired vendor cards and rooms load as today's.
    static void DecAuditOldSaveTest()
    {
        var made = new RunSave { Id = "old", Wave = 8, HasExpansion = true };
        var seat = new SeatSave { Name = "A", Role = Role.Tank };
        seat.Hand.Add((int)PieceCard.Market);
        seat.Hand.Add((int)PieceCard.BuilderShop);
        seat.Hand.Add((int)PieceCard.Medic);
        made.Seats.Add(seat);
        made.Rooms.Add(new ExpansionRoom { Parent = 0, X = 0, Y = 0, W = 400, H = 400, Kind = RoomKind.BlackMarket });
        made.Rooms.Add(new ExpansionRoom { Parent = 0, X = 400, Y = 0, W = 400, H = 400, Kind = RoomKind.Builder });
        var back = RunSave.Parse(made.ToText(), "old");
        var hand = back.Seats[0].Hand;
        Console.WriteLine("  old save: hand {0}, rooms {1}", string.Join(",", hand.Select(c => ((PieceCard)c).ToString())), string.Join(",", back.Rooms.Select(r => r.Kind.ToString())));
        Check(hand.SequenceEqual(new[] { (int)PieceCard.Arms, (int)PieceCard.Medic }), "an old save's Black Market card becomes the Arms Dealer's and its Builder Shop card goes");
        Check(back.Rooms.Count == 2 && back.Rooms[0].Kind == RoomKind.Arms && back.Rooms[1].Kind == RoomKind.Shop, "an old save's Black Market and Builder rooms load as the Arms Dealer and the shop");
    }

    /// The Campaign balance audit's changes: prices rise with the wave in the Expanding arena only, regular kill XP shares out
    /// the difficulty's enemy count, regular enemies gain health past wave 25, and the Warden and Storm Herald are lighter.
    static void DecAuditBalanceTest()
    {
        var g = new Session().Game;
        g.Wave = 21;
        int flat = g.HealPrice;
        g.Diff.Set(DiffKnob.ArenaExpanding, 1f);
        bool expanding = g.ExpandingOn;
        int risen = g.HealPrice;
        Console.WriteLine("  heal price at wave 21: {0} open arena, {1} Expanding ({2})", flat, risen, expanding);
        Check(flat == Game.HealBase && (!expanding || risen == (int)Math.Round(Game.HealBase * 2f)), "vector prices rise 5% a wave in the Expanding arena only");
        float grunt24 = g.SpawnHp(EnemyType.Grunt, 24), grunt25 = g.SpawnHp(EnemyType.Grunt, 25), grunt26 = g.SpawnHp(EnemyType.Grunt, 26);
        Check(Math.Abs((grunt26 - grunt25) / (grunt25 - grunt24) - (0.15f + Game.LateWaveHp) / 0.15f) < 0.01f, "regular enemies gain health faster past wave 25");
        float w = g.SpawnHp(EnemyType.Warden, 5), h = g.SpawnHp(EnemyType.StormHerald, 40), l = g.SpawnHp(EnemyType.Lich, 35);
        Console.WriteLine("  Warden {0:0}, Lich {1:0}, Storm Herald {2:0} ({3:0.00}x the Lich)", w, l, h, h / l);
        Check(h / l < 2.2f, "the Storm Herald is no longer about 2.8x the Lich's health");
    }
}
