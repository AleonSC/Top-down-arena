using System;
using System.Collections.Generic;
using Arena;

// Playing over a NetWire (Steam, Game/SteamLine.cs): a friend joins, plays, drops and is turned away as over TCP. And the status Steam friends read (Presence.cs).
static partial class Program
{
    /// A wire in memory that behaves like Steam's: it opens late, keeps packets whole and takes only so much at once.
    class MemWire : NetWire
    {
        public MemWire Other;
        public Stage Now = Stage.Connecting;
        public int Longest_, Refused, Slow;  // the longest packet it was given; packets refused; every Slow-th Put says "no room"
        int puts, taken;
        readonly Queue<byte[]> inbox = new Queue<byte[]>();
        public override Stage State => Now;
        public override int UnderWay { get { int n = 0; foreach (var p in Other.inbox) n += p.Length; return n; } }
        public override bool Put(byte[] data, int count)
        {
            Longest_ = Math.Max(Longest_, count);
            if (Now != Stage.Open || Slow > 0 && ++puts % Slow == 0) { Refused++; return false; }
            var copy = new byte[count];
            Buffer.BlockCopy(data, 0, copy, 0, count);
            Other.inbox.Enqueue(copy);
            return true;
        }
        public override byte[] Take() { taken++; return inbox.Count > 0 ? inbox.Dequeue() : null; }
        public override void Close() { if (Now != Stage.Gone) { Now = Stage.Gone; Other.Now = Stage.Gone; } }
        public static MemWire Pair() { var a = new MemWire(); a.Other = new MemWire { Other = a }; return a; }
        public void Open() { Now = Other.Now = Stage.Open; }
    }

    static void SteamWireTest(float dt)
    {
        // The transport: messages of every size arrive whole and in order, though the wire takes 32 KB packets and refuses some.
        {
            var w = MemWire.Pair();
            w.Slow = 3;
            var host = NetPeer.Offline();
            var guest = NetPeer.Join(w);
            bool early = guest.Poll().Count > 0;
            w.Open();
            host.Accept(w.Other);
            bool joined = guest.Poll().Exists(e => e.Type == NetEventType.Connected) & host.Poll().Exists(e => e.Type == NetEventType.Connected);
            Check(!early && joined, "a wire connects once it opens, not before");
            host.Greet(2);
            var rng = new Random(3);
            var sent = new List<byte[]>();
            foreach (int size in new[] { 1, 5, 40000, 3, 300000, 70000, 12 })
            {
                var m = new byte[size];
                rng.NextBytes(m);
                sent.Add(m);
                guest.Send(1, m);
            }
            int at = 0;
            bool same = true, bounded = true;
            for (int i = 0; i < 400 && at < sent.Count; i++)
            {
                guest.Poll();
                bounded &= w.UnderWay <= NetWire.MostUnderWay;
                foreach (var e in host.Poll())
                    if (e.Type == NetEventType.Data)
                    {
                        same &= at < sent.Count && e.Length == sent[at].Length;
                        for (int k = 0; same && k < e.Length; k++)
                            same = e.Data[k] == sent[at][k];
                        at++;
                    }
            }
            Check(same && at == sent.Count, "messages of 1 byte to 300 KB arrive whole and in order (" + at + " of " + sent.Count + ", " + w.Refused + " packets refused on the way)");
            Check(bounded && w.Longest_ <= NetWire.Longest, "never over " + NetWire.MostUnderWay + " bytes under way or " + NetWire.Longest + " a packet");
            host.Send(2, new byte[] { 9 });
            host.Close();
            var last = guest.Poll();
            Check(last.Count == 2 && last[0].Type == NetEventType.Data && last[1].Type == NetEventType.Disconnected, "a last message still arrives before the hang-up");
            guest.Close();
        }
        // A whole game: one friend over a wire, one by address, into a run; then the wire breaks.
        var h = new Session();
        h.Host(nextPort++, "Host", Role.Tank);
        Check(h.HasRoom, "a new lobby has room");
        var f = new Session();
        var fw = MemWire.Pair();
        f.JoinFriend(fw, "Marlowe", "Friend", Role.Healer);
        Check(f.Connecting && f.Status.Contains("Marlowe"), "joining says who: " + f.Status);
        fw.Open();
        h.AcceptWire(fw.Other);
        var t = new Session();
        t.Join("127.0.0.1", h.Port, "Tess", Role.Dps);
        var all = new[] { h, f, t };
        Run(all, dt, 1f);
        Check(h.Lobby.Count == 3 && f.Lobby.Count == 3 && f.Screen == AppScreen.Lobby, "a Steam friend and one by address share the lobby");
        Check(!h.HasRoom, "a full lobby has no room");
        var x = new Session();
        var xw = MemWire.Pair();
        x.JoinFriend(xw, "Marlowe", "Late", null);
        xw.Open();
        h.AcceptWire(xw.Other);
        Run(new[] { h, f, t, x }, dt, 1f);
        Check(x.Screen == AppScreen.Menu && x.Net == null && x.Status.Length > 0, "a fourth is turned away with a reason: " + x.Status);
        Check(Presence.Of(h).Full == ModeDef.For(h.PlayMode).Name + " lobby (3/3)", "status in the lobby: " + Presence.Of(h).Full);
        fw.Close();
        Run(all, dt, 0.5f);
        Check(h.Lobby.Count == 2 && f.Screen == AppScreen.Menu, "a broken wire frees the seat, and the friend is back in the menu");
        t.Leave("");
        h.Leave("");
        // Nobody there.
        var n = new Session();
        var nw = MemWire.Pair();
        n.JoinFriend(nw, "Marlowe", "Nobody", null);
        nw.Close();
        n.Poll();
        Check(!n.Connecting && n.Status.Contains("Marlowe") && !n.Status.Contains("port"), "a friend who can't be reached: " + n.Status);
        Check(Presence.Of(n).Mood == "AtMainMenu" && Presence.Of(n).Text == null, "status in the menu");
        // The status in a run.
        var s = StartTeam(dt, 3);
        Run(s, dt, 1f);
        var g = s[0].Game;
        string want = g.ModeRules.Name + " · Wave " + g.ShownWave + " of " + g.ShownLastWave;
        Check(Presence.Of(s[0]).Full == want && Presence.Of(s[1]).Full == want, "status in a run, host and guest: " + Presence.Of(s[1]).Full);
        g.Hunt = Hunts.All[0];
        Check(Presence.Of(s[0]).Full.StartsWith("Warden Hunt · Wave "), "status in a hunt: " + Presence.Of(s[0]).Full);
        foreach (var e in s)
            e.Leave("");
    }
}
