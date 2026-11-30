using System;
using System.Collections.Generic;
using System.Reflection;
using Arena;

// The multiplayer readiness pass (Nov 30 2026): joining by "ip:port" / IPv6, the router's port forward (PortMap.cs) parsing,
// "full" and "the host closed" reaching the joiner, a pause let go when whoever paused leaves, rejoining a run in progress
// (Rejoin.cs, also when the old link died quietly), and the cooldowns a guest's own game runs: Force Pact's refund
// (Msg.SlotSet) and Telekinetic Crush opening again.
static partial class Program
{
    static void MultiplayerReadyTest(float dt)
    {
        // 1. What a player types to join.
        Func<string, string> parse = text => { string ah; int ap; NetPeer.ParseAddress(text, 7777, out ah, out ap); return ah + "|" + ap; };
        Check(parse(" 1.2.3.4 ") == "1.2.3.4|7777" && parse("1.2.3.4:8000") == "1.2.3.4|8000" && parse("host.example.com:9000") == "host.example.com|9000"
              && parse("[2001:db8::1]:7000") == "2001:db8::1|7000" && parse("2001:db8::1") == "2001:db8::1|7777" && parse("tcp://5.6.7.8:7001/") == "5.6.7.8|7001"
              && parse("1.2.3.4:notaport") == "1.2.3.4|7777", "an address with its port, a name, IPv6 (bracketed or bare) and junk ports all parse");

        // 2. The router's replies (PortMap.cs).
        string loc = PortMap.ParseLocation("HTTP/1.1 200 OK\r\nCACHE-CONTROL: max-age=120\r\nLocation: http://192.168.1.1:5000/rootDesc.xml\r\nST: x\r\n\r\n");
        string desc = "<root><device><serviceList><service><serviceType>urn:schemas-upnp-org:service:Layer3Forwarding:1</serviceType><controlURL>/l3f</controlURL></service>"
                    + "<service><serviceType>urn:schemas-upnp-org:service:WANPPPConnection:1</serviceType><controlURL>/ppp</controlURL></service>"
                    + "<service><serviceType>urn:schemas-upnp-org:service:WANIPConnection:1</serviceType><controlURL>/ctl/IPConn</controlURL></service></serviceList></device></root>";
        string svc, url;
        bool found = PortMap.FindService(desc, loc, out svc, out url);
        string ip = PortMap.Tag("<s:Body><u:GetExternalIPAddressResponse><NewExternalIPAddress>203.0.113.7</NewExternalIPAddress></u:GetExternalIPAddressResponse>", "NewExternalIPAddress");
        Console.WriteLine("  router: {0} -> {1} at {2}; public {3}", loc, svc, url, ip);
        Check(loc == "http://192.168.1.1:5000/rootDesc.xml" && found && svc == "urn:schemas-upnp-org:service:WANIPConnection:1" && url == "http://192.168.1.1:5000/ctl/IPConn" && ip == "203.0.113.7",
            "the router's answer, its port-forward service (IP over PPP) and its public address are read");

        // 2b. A guest that stops reading (real TCP): the host's sends don't wait for it; its bytes queue, and snapshots skip it.
        bool lb = NetPeer.Loopback;
        NetPeer.Loopback = false;
        int rawPort = nextPort++;
        var np = NetPeer.Host(rawPort);
        np.MaxClients = 2;
        var raw = new System.Net.Sockets.TcpClient();
        raw.ReceiveBufferSize = 4096;
        raw.Connect("127.0.0.1", rawPort);
        int rawId = -1;
        for (int i = 0; i < 100 && rawId < 0; i++)
        {
            foreach (var ev in np.Poll())
                if (ev.Type == NetEventType.Connected)
                    rawId = ev.Peer;
            System.Threading.Thread.Sleep(5);
        }
        np.Greet(rawId);
        var big = new byte[200000];
        var clock = System.Diagnostics.Stopwatch.StartNew();
        for (int k = 0; k < 30; k++)
        {
            np.Send(rawId, big);
            np.Poll();
        }
        long ms = clock.ElapsedMilliseconds;
        bool skipped = np.BroadcastState(big, 1000);
        Console.WriteLine("  6 MB to a guest that never reads: {0} ms, {1} KB still queued, a snapshot skipped it: {2}", ms, np.Pending(rawId) / 1024, skipped);
        Check(rawId > 0 && ms < 1500 && np.Backlogged(rawId) && skipped, "a guest whose link stops taking data doesn't stall the host: its data queues and full snapshots skip it");
        np.Close();
        raw.Close();
        NetPeer.Loopback = lb;

        // 3. A full game says so; the host closing says so.
        int port = nextPort++;
        var h = HostAs(new Session(), port, false, "Host", Role.Tank);
        var a = JoinAs(port, false, "A", Role.Dps);
        var c = JoinAs(port, false, "C", Role.Healer);
        for (int i = 0; i < 40; i++) { h.Poll(); a.Poll(); c.Poll(); Nap(2); }
        var d = JoinAs(port, false, "D", Role.Dps);
        for (int i = 0; i < 40 && d.Net != null; i++) { h.Poll(); a.Poll(); c.Poll(); d.Poll(); Nap(2); }
        Console.WriteLine("  fourth joiner: \"{0}\"", d.Status);
        Check(h.Lobby.Count == 3 && d.Net == null && d.Status.Contains("full"), "a fourth player is told the game is full (not just disconnected)");
        h.Leave("");
        for (int i = 0; i < 20; i++) { a.Poll(); c.Poll(); Nap(2); }
        Console.WriteLine("  after the host left: \"{0}\"", a.Status);
        Check(a.Net == null && a.Status == "The host closed the game.", "guests hear that the host closed the game, not that the link was lost");
        c.Leave("");

        // 4. A guest pauses, then leaves: the run doesn't stay paused.
        port = nextPort++;
        h = HostAs(new Session { AutoStart = 2, StartWave = 1 }, port, true, "Host", Role.Tank);
        a = JoinAs(port, true, "A", Role.Dps);
        WaitForGame(h, a, dt);
        a.Game.RequestPause(true);
        Run(new[] { h, a }, dt, 0.2f);
        bool pausedByA = h.Game.Paused && h.Game.PausedBy == a.MyId;
        a.Leave("");
        Run(new[] { h }, dt, 0.2f);
        Check(pausedByA && !h.Game.Paused, "a pause is let go when the player who paused leaves");

        // 5. Rejoin: the guest who left comes back by name, with their character as it was.
        int oldId = a.MyId;
        Player away;
        bool held = h.Game.Away.TryGetValue(oldId, out away) && !h.Game.Players.ContainsKey(oldId);
        away.Level = 7;
        away.Gold = 321;
        var a2 = JoinAs(port, true, "A", Role.Healer);
        for (int i = 0; i < 300 && a2.Screen != AppScreen.Game; i++) { Step(h, dt); Step(a2, dt); Nap(2); }
        var me = a2.Game.Me;
        Console.WriteLine("  held: {0}; back as id {1} (was {2}), level {3}, gold {4}, players {5}/{6}, screen {7}",
            held, a2.MyId, oldId, me != null ? me.Level : -1, me != null ? me.Gold : -1, a2.Game.Players.Count, h.Game.Players.Count, a2.Screen);
        Check(held && a2.MyId == oldId && me != null && me.Level == 7 && me.Gold == 321 && me.Role == Role.Dps && h.Game.Players.ContainsKey(oldId) && h.Game.Away.Count == 0,
            "a guest who left mid-run joins again by name and gets their own character back (same id, level, gold, class)");
        Run(new[] { h, a2 }, dt, 3f);
        Console.WriteLine("  3 s on: client running {0}, wave {1}/{2}, enemies {3}/{4}", a2.Game.Running, a2.Game.Wave, h.Game.Wave, a2.Game.Enemies.Count, h.Game.Enemies.Count);
        Check(a2.Game.Running && a2.Screen == AppScreen.Game && a2.Game.Players.Count == 2 && a2.Game.Wave == h.Game.Wave, "the rejoined game plays on in step with the host");
        var stranger = JoinAs(port, true, "Stranger", Role.Dps);
        for (int i = 0; i < 40 && stranger.Net != null; i++) { Step(h, dt); Step(a2, dt); stranger.Poll(); Nap(2); }
        Check(stranger.Net == null && stranger.Status.Contains("already started"), "someone new still can't join a run in progress");

        // 6. The old link died quietly (no hang-up, not timed out): the same name joining takes the seat over.
        var t0 = DateTime.UtcNow;
        while ((DateTime.UtcNow - t0).TotalSeconds < Session.QuietGone + 0.2)
        {
            h.Poll();  // (a2 says nothing: its link has "died")
            System.Threading.Thread.Sleep(50);
        }
        var a3 = JoinAs(port, true, "A", Role.Dps);
        for (int i = 0; i < 300 && a3.Screen != AppScreen.Game; i++) { Step(h, dt); Step(a3, dt); Nap(2); }
        Check(a3.Screen == AppScreen.Game && a3.MyId == oldId && h.Game.Players.Count == 2 && a3.Game.Me != null && a3.Game.Me.Level == 7,
            "a rejoin while the old link is silent but not yet timed out takes the seat over");
        a2.Leave("");
        h.Leave(""); a3.Leave("");

        // 6b. Three players: when one guest rejoins, the other guest sees them again too (not just the host and the rejoiner).
        port = nextPort++;
        h = HostAs(new Session { AutoStart = 3, StartWave = 1 }, port, true, "Host", Role.Tank);
        var b = JoinAs(port, true, "B", Role.Dps);
        c = JoinAs(port, true, "C", Role.Healer);
        for (int i = 0; i < 300 && (b.Screen != AppScreen.Game || c.Screen != AppScreen.Game); i++) { Step(h, dt); Step(b, dt); Step(c, dt); Nap(2); }
        Run(new[] { h, b, c }, dt, 0.5f);
        int bId = b.MyId;
        h.Game.Players[bId].Level = 5;
        Run(new[] { h, b, c }, dt, 0.5f);
        b.Leave("");
        Run(new[] { h, c }, dt, 1f);
        bool gone = !c.Game.Players.ContainsKey(bId) && c.Game.Players.Count == 2;
        var b2 = JoinAs(port, true, "B", Role.Dps);
        for (int i = 0; i < 300 && b2.Screen != AppScreen.Game; i++) { Step(h, dt); Step(b2, dt); Step(c, dt); Nap(2); }
        Run(new[] { h, b2, c }, dt, 1f);
        Player onC;
        bool back = c.Game.Players.TryGetValue(bId, out onC);
        Console.WriteLine("  3 players: B gone on C {0}; back as {1} (was {2}); players host {3}, B {4}, C {5}; B's level on C {6}",
            gone, b2.MyId, bId, h.Game.Players.Count, b2.Game.Players.Count, c.Game.Players.Count, back ? onC.Level : -1);
        Check(gone && b2.MyId == bId && back && onC.Level == 5 && onC.Kit == h.Game.Players[bId].Kit && c.Game.Players.Count == 3 && b2.Game.Players.Count == 3,
            "with three players, a guest who rejoins shows up again for the other guest (with their level and class)");
        h.Leave(""); b2.Leave(""); c.Leave("");

        // 7. Cooldowns a guest's own game runs: Force Pact's refund reaches it; Telekinetic Crush opens again.
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        port = nextPort++;
        h = HostAs(new Session { AutoStart = 2, StartWave = 1 }, port, false, "Host", Role.Dps);
        a = JoinAs(port, false, "Pact", Role.Tank, 0, 2, Kit.Summoner);
        WaitForGame(h, a, dt);
        h.Game.Bot = false;
        var hostSide = h.Game.Players[a.MyId];
        var mine = a.Game.Me;
        bool isPact = hostSide.Slots[0].Id == AbilityId.ForcePact && mine.Slots[0].Id == AbilityId.ForcePact;
        h.Game.Enemies.Clear();
        hostSide.Slots[0].Charges = 1; hostSide.Slots[0].Timer = 0f;
        mine.Slots[0].Charges = 0; mine.Slots[0].Timer = 30f;  // (as its own game left it after casting)
        typeof(Game).GetMethod("HostAbility", flags).Invoke(h.Game, new object[] { a.MyId, 0, new V2(100f, 100f), false });
        Run(new[] { h, a }, dt, 0.1f);
        Console.WriteLine("  Force Pact fizzled: guest's slot {0} charge(s), {1:0.0} s", mine.Slots[0].Charges, mine.Slots[0].Timer);
        Check(isPact && mine.Slots[0].Charges == 1 && mine.Slots[0].Timer < 0.5f, "a guest's fizzled Force Pact gets its refund on the guest's own game");
        h.Leave(""); a.Leave("");

        port = nextPort++;
        h = HostAs(new Session { AutoStart = 2, StartWave = 1 }, port, false, "Host", Role.Tank);
        a = JoinAs(port, false, "Grip", Role.Dps, 0, 0, Kit.Arcanist);
        WaitForGame(h, a, dt);
        h.Game.Bot = false;
        hostSide = h.Game.Players[a.MyId];
        mine = a.Game.Me;
        bool isCrush = mine.Slots[0].Id == AbilityId.TelekineticCrush;
        mine.Slots[0].Charges = 0;  // (its own game spent it opening the grip once)
        hostSide.CrushMeter = 1f; hostSide.CrushLockT = 0f; hostSide.CrushOn = false;
        Run(new[] { h, a }, dt, 0.3f);
        Console.WriteLine("  Crush: guest's slot {0} charge(s), meter {1:0.00}", mine.Slots[0].Charges, mine.CrushMeter);
        Check(isCrush && mine.Slots[0].Charges == 1, "a guest's Telekinetic Crush is ready again once the meter is full (not only once a run)");
        h.Leave(""); a.Leave("");
    }
}
