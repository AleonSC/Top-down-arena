using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;

namespace Arena
{
    public enum NetEventType { Connected, Disconnected, Data, ConnectFailed }

    public struct NetEvent
    {
        public NetEventType Type;
        public int Peer;
        /// The message is Data[0..Length). Data is a pooled buffer, longer than the message and valid only until the
        /// next Poll: read it there and then, never keep it.
        public byte[] Data;
        public int Length;
    }

    /// Minimal TCP transport polled from the main thread. Messages are framed
    /// with a 4-byte length prefix. The host is peer 1; clients get 2, 3, ...
    /// With `Loopback` on (the test suites, Tools/SimTest), hosts and joins in this process are wired together in memory
    /// instead: a message sent is waiting on the receiver's next Poll, every time, so a test never depends on how fast the
    /// machine's TCP stack delivers (the old cause of tests failing now and then on a busy CI machine).
    public class NetPeer
    {
        /// Tests: connect hosts and joins in this process in memory, not over TCP (set before hosting or joining).
        public static bool Loopback;

        class Conn
        {
            public int Id;
            public TcpClient Tcp;
            public Socket Sock;        // TCP: sends go out on a worker (BeginSend), so a slow peer never stalls the game (its bytes wait in Out)
            public NetWire Wire;       // over something that isn't a socket (Steam): the same framing and queue, sent on this thread (FlushWire)
            public byte[] Out = new byte[0];  // TCP: framed bytes not handed to the socket yet, Out[OutStart..OutEnd)
            public int OutStart, OutEnd;
            public byte[] Chunk;       // TCP: the bytes of the send in flight (Out may move meanwhile)
            public volatile int InFlight;      // its size, 0 when no send is in flight
            public volatile bool SendFailed;   // the worker saw the link fail
            public DateTime SendStarted;       // when the send in flight began
            public int OutPending => OutEnd - OutStart + InFlight;
            public bool Stuck;         // dropped for not taking our bytes: no last flush on the hang-up
            public Conn Remote;                                // loopback: the other end (null until the host accepts)
            public NetPeer Owner;                              // loopback: the peer this end belongs to
            public readonly Queue<byte[]> Inbox = new Queue<byte[]>();    // loopback: messages sent here, not yet read
            public readonly List<byte[]> Unsent = new List<byte[]>();     // loopback: a joiner's sends before the host accepted
            public bool RemoteClosed;                          // loopback: the other end hung up (or was turned away)
            public byte[] Buf = new byte[1 << 16];
            public int Len;
            public bool Dead;
            public bool Greeted;       // host: Session accepted its Hello (Greet); until then only small frames, and not for long
            public DateTime Since = DateTime.UtcNow;
            public DateTime LastIn = DateTime.UtcNow, LastOut = DateTime.UtcNow;  // the last bytes heard from it and sent to it (keepalive)
        }

        /// A quiet link sends an empty frame this often, and a peer heard nothing from for PeerTimeout is dropped:
        /// a Wi-Fi drop otherwise leaves a half-open connection holding its lobby seat forever.
        public const double KeepAliveEvery = 2.0;
        public static double PeerTimeout = 12.0;  // (the sim tests step games slower than real time and turn it off)
        DateTime lastPoll = DateTime.UtcNow;

        /// Host: how long a connection may stay without a Hello the game accepted, and the biggest frame it may send meanwhile.
        public const double HelloTimeout = 10.0;
        const int UngreetedMaxFrame = 1 << 16;
        /// Sends never block: what a peer's link can't take yet waits in its queue. A peer whose queue hasn't moved for
        /// SendStuck seconds (a frozen or sleeping machine), or holds more than MaxBacklog bytes, is dropped.
        public const double SendStuck = 10.0;
        public const int MaxBacklog = 8 << 20;
        /// A peer with more than this queued is "backlogged": the game skips its full-state snapshots (the next one
        /// replaces them anyway) so a slow link catches up instead of falling seconds behind (Backlogged, BroadcastState).
        public const int BacklogBytes = 48 << 10;
        /// Host: asked before a full-state message goes to a peer; true skips it for them. The game says a peer is behind
        /// when they haven't yet acknowledged a recent enough snapshot (Game.SnapshotBehind): the bytes queued here can't
        /// see what is still sitting in the system's own send buffer, which on a slow link holds seconds of snapshots.
        public Func<int, bool> StateBehind;

        /// Host: the game accepted this connection's Hello (it is in the lobby): no more join timeout or small-frame limit.
        public void Greet(int peer)
        {
            Conn c;
            if (conns.TryGetValue(peer, out c))
                c.Greeted = true;
        }

        const float ConnectTimeout = 8f;
        const float WireTimeout = 20f;  // (Steam may take a while to find the way between two machines)

        public bool IsHost { get; private set; }

        /// Every byte read and written so far (length prefixes included), for the lag chart's bandwidth (LagNet.cs).
        public long BytesIn, BytesOut;
        /// Bytes sent per message type (its first byte, Msg), framing included: the perf report's bandwidth table.
        public readonly long[] SentByMsg = new long[256];
        public int MaxClients = 1;

        TcpListener listener;
        Task<TcpClient> connectTask;
        DateTime connectStarted;
        NetWire joinWire;                                      // a joiner's wire until it opens
        readonly List<NetWire> wireAccept = new List<NetWire>();  // host: wires waiting to be taken on the next Poll
        bool closed;
        readonly Dictionary<int, Conn> conns = new Dictionary<int, Conn>();
        /// Host: the guests whose Hello the game accepted (Greet), not a connection still in its handshake (a run snapshot
        /// loads only with none, RunSnapshot.cs; Session.HasPeers). A joiner: its link to the host, once connected.
        public int PeerCount
        {
            get
            {
                if (!IsHost)
                    return conns.Count;
                int n = 0;
                foreach (var c in conns.Values)
                    if (c.Greeted && !c.Dead)
                        n++;
                return n;
            }
        }
        readonly List<NetEvent> events = new List<NetEvent>();
        int nextId = 2;
        /// The received messages' buffers, reused every Poll (a Data event's bytes live until the next Poll).
        readonly List<byte[]> msgPool = new List<byte[]>();
        int msgPoolUsed;
        const int PooledMaxFrame = 1 << 18;  // a bigger message (a rare large snapshot) gets its own array, so the pool stays small

        byte[] MsgBuffer(int size)
        {
            if (size > PooledMaxFrame)
                return new byte[size];
            if (msgPoolUsed == msgPool.Count)
                msgPool.Add(new byte[Math.Max(size, 1024)]);
            var buf = msgPool[msgPoolUsed];
            if (buf.Length < size)
                msgPool[msgPoolUsed] = buf = new byte[Math.Max(size, buf.Length * 2)];
            msgPoolUsed++;
            return buf;
        }

        static readonly Dictionary<int, NetPeer> loopHosts = new Dictionary<int, NetPeer>();  // loopback: hosts by port
        readonly List<Conn> loopAccept = new List<Conn>();  // loopback host: joiners waiting to be accepted on the next Poll
        int loopPort = -1;                                  // loopback: the port hosted on, or (a joiner) to connect to
        bool loopJoining;

        public static NetPeer Host(int port)
        {
            if (Loopback)
            {
                lock (loopHosts)
                {
                    if (loopHosts.ContainsKey(port))
                        throw new SocketException(10048);  // (address in use, as TCP would say)
                    var lp = new NetPeer { IsHost = true, loopPort = port };
                    loopHosts[port] = lp;
                    return lp;
                }
            }
            var peer = new NetPeer { IsHost = true };
            peer.listener = Listen(port);
            return peer;
        }

        /// Listen on IPv6 and IPv4 at once where the machine can (a friend may only have an IPv6 route), else IPv4 only.
        /// A port already in use is still an error for the caller.
        static TcpListener Listen(int port)
        {
            TcpListener l = null;
            try
            {
                l = new TcpListener(IPAddress.IPv6Any, port);
                l.Server.DualMode = true;
                l.Start();
                return l;
            }
            catch (SocketException e) when (e.SocketErrorCode == SocketError.AddressAlreadyInUse)
            {
                l?.Stop();
                throw;
            }
            catch (Exception)
            {
                l?.Stop();  // (no IPv6 here, or no dual mode)
            }
            l = new TcpListener(IPAddress.Any, port);
            l.Start();
            return l;
        }

        /// What a player typed to join, split into a host and a port: "1.2.3.4", "1.2.3.4:7777", "name.example.com:7777",
        /// "[2001:db8::1]:7777" or a bare IPv6 address. A missing or bad port gives `port` back. Leading "tcp://" and
        /// spaces are dropped.
        public static void ParseAddress(string text, int defaultPort, out string host, out int port)
        {
            host = (text ?? "").Trim();
            port = defaultPort;
            int scheme = host.IndexOf("://", StringComparison.Ordinal);
            if (scheme >= 0)
                host = host.Substring(scheme + 3);
            host = host.TrimEnd('/');
            string portText = null;
            if (host.StartsWith("["))
            {
                int close = host.IndexOf(']');
                if (close > 0)
                {
                    if (close + 1 < host.Length && host[close + 1] == ':')
                        portText = host.Substring(close + 2);
                    host = host.Substring(1, close - 1);
                }
            }
            else
            {
                int colon = host.IndexOf(':');
                if (colon >= 0 && colon == host.LastIndexOf(':'))  // one colon: host:port (two or more: a bare IPv6 address)
                {
                    portText = host.Substring(colon + 1);
                    host = host.Substring(0, colon);
                }
            }
            int p;
            if (portText != null && int.TryParse(portText.Trim(), out p) && p > 0 && p < 65536)
                port = p;
            host = host.Trim();
        }

        /// Resolve the name off the main thread (a slow DNS must not freeze the game) and try its addresses, IPv4 first.
        static async Task<TcpClient> ConnectTo(string host, int port)
        {
            IPAddress one;
            IPAddress[] addrs = IPAddress.TryParse(host, out one) ? new[] { one }
                : await Dns.GetHostAddressesAsync(host).ConfigureAwait(false);
            Array.Sort(addrs, (a, b) => (a.AddressFamily == AddressFamily.InterNetwork ? 0 : 1).CompareTo(b.AddressFamily == AddressFamily.InterNetwork ? 0 : 1));
            Exception last = null;
            foreach (var a in addrs)
            {
                var t = new TcpClient(a.AddressFamily);
                try
                {
                    await t.ConnectAsync(a, port).ConfigureAwait(false);
                    return t;
                }
                catch (Exception e)
                {
                    last = e;
                    t.Close();
                }
            }
            throw last ?? new SocketException((int)SocketError.HostNotFound);
        }

        /// Give up on a connect still under way: whatever it ends with is closed, whenever that is.
        static void Abandon(Task<TcpClient> t)
        {
            t?.ContinueWith(x =>
            {
                if (x.Status == TaskStatus.RanToCompletion)
                    x.Result?.Close();
            });
        }

        /// No network at all: a host nobody can reach (the lobby's loadout preview, Showcase).
        public static NetPeer Offline() => new NetPeer { IsHost = true };

        public static NetPeer Join(string host, int port)
        {
            if (Loopback)
                return new NetPeer { IsHost = false, loopPort = port, loopJoining = true };
            var peer = new NetPeer { IsHost = false };
            peer.connectTask = ConnectTo(host, port);
            peer.connectStarted = DateTime.UtcNow;
            return peer;
        }

        /// Join over a wire already being connected (Steam).
        public static NetPeer Join(NetWire wire) => new NetPeer { IsHost = false, joinWire = wire, connectStarted = DateTime.UtcNow };

        /// Host: someone came in over a wire (Steam), beside those who come by address. They're in on the next Poll.
        public void Accept(NetWire wire)
        {
            if (IsHost && !closed)
                wireAccept.Add(wire);
            else
                wire.Close();
        }

        void PollWires()
        {
            foreach (var w in wireAccept)
            {
                if (conns.Count >= MaxClients + 2)  // (as the TCP listener: the game itself says "full")
                    w.Close();
                else
                    AddWire(nextId++, w);
            }
            wireAccept.Clear();
            if (joinWire == null)
                return;
            var stage = joinWire.State;
            if (stage == NetWire.Stage.Connecting && (DateTime.UtcNow - connectStarted).TotalSeconds <= WireTimeout)
                return;
            var wire = joinWire;
            joinWire = null;
            if (stage == NetWire.Stage.Open)
            {
                AddWire(1, wire);
                return;
            }
            wire.Close();
            events.Add(new NetEvent { Type = NetEventType.ConnectFailed });
        }

        void AddWire(int id, NetWire wire)
        {
            conns[id] = new Conn { Id = id, Wire = wire };
            events.Add(new NetEvent { Type = NetEventType.Connected, Peer = id });
        }

        public List<NetEvent> Poll()
        {
            events.Clear();
            msgPoolUsed = 0;  // the last Poll's messages have been handled
            if (loopJoining)
                LoopConnect();
            if (loopAccept.Count > 0)
                LoopAccept();
            PollWires();
            if (listener != null)
            {
                while (listener.Pending())
                {
                    TcpClient tcp = null;
                    try
                    {
                        tcp = listener.AcceptTcpClient();
                        if (conns.Count >= MaxClients + 2)  // (the slack lets the game say "full" itself, and a rejoiner in while its old link times out)
                        {
                            tcp.Close();
                            continue;
                        }
                        AddConn(nextId++, tcp);
                    }
                    catch (Exception)
                    {
                        // Reset before we got to it (accepting, or setting the socket up): drop it, keep listening.
                        tcp?.Close();
                        if (tcp == null)
                            break;  // (the listener itself failed: try again next Poll)
                    }
                }
            }
            if (connectTask != null)
            {
                if (connectTask.IsCompleted)
                {
                    var tcp = connectTask.Status == TaskStatus.RanToCompletion ? connectTask.Result : null;
                    bool ok = tcp != null && tcp.Connected;
                    connectTask = null;
                    if (ok)
                    {
                        try
                        {
                            AddConn(1, tcp);
                        }
                        catch (Exception)
                        {
                            ok = false;  // (reset as soon as it connected)
                        }
                    }
                    if (!ok)
                    {
                        tcp?.Close();
                        events.Add(new NetEvent { Type = NetEventType.ConnectFailed });
                    }
                }
                else if ((DateTime.UtcNow - connectStarted).TotalSeconds > ConnectTimeout)
                {
                    Abandon(connectTask);
                    connectTask = null;
                    events.Add(new NetEvent { Type = NetEventType.ConnectFailed });
                }
            }

            var now = DateTime.UtcNow;
            bool stalled = (now - lastPoll).TotalSeconds > KeepAliveEvery;  // this game didn't poll for a while (a hitch, a long load)
            lastPoll = now;
            foreach (var c in conns.Values)
            {
                Flush(c);
                if (c.InFlight > 0 && (now - c.SendStarted).TotalSeconds > SendStuck && !stalled)
                    c.Dead = c.Stuck = true;  // it stopped taking our bytes (a frozen or sleeping machine)
                Read(c);
                if (IsHost && !c.Greeted && (now - c.Since).TotalSeconds > HelloTimeout)
                    c.Dead = true;  // connected but never joined (a half-open or silent connection would hold a seat)
                if (c.Dead || IsHost && !c.Greeted)
                    continue;
                if (stalled)
                    c.LastIn = now;  // we weren't listening (a long hitch here): their silence doesn't count
                else if ((now - c.LastIn).TotalSeconds > PeerTimeout)
                    c.Dead = true;  // gone quiet (its keepalives stopped): a dropped link
                else if ((now - c.LastOut).TotalSeconds > KeepAliveEvery)
                    SendFrame(c, keepAlive, 0);  // an empty frame: "still here" (Read skips it)
            }
            var dead = deadIds;
            dead.Clear();
            foreach (var c in conns.Values)
                if (c.Dead)
                    dead.Add(c.Id);
            foreach (int id in dead)
            {
                Hangup(conns[id]);
                conns.Remove(id);
                events.Add(new NetEvent { Type = NetEventType.Disconnected, Peer = id });
            }
            return events;
        }

        /// Loopback joiner: reach the host on our port (it accepts on its next Poll), or fail at once if nobody hosts there.
        void LoopConnect()
        {
            loopJoining = false;
            NetPeer host;
            lock (loopHosts)
                loopHosts.TryGetValue(loopPort, out host);
            if (host == null)
            {
                events.Add(new NetEvent { Type = NetEventType.ConnectFailed });
                return;
            }
            var c = new Conn { Id = 1, Owner = this };
            conns[1] = c;
            host.loopAccept.Add(c);
            events.Add(new NetEvent { Type = NetEventType.Connected, Peer = 1 });
        }

        /// Loopback host: take the joiners waiting (or turn them away when full), as the TCP listener does.
        void LoopAccept()
        {
            foreach (var j in loopAccept)
            {
                if (j.RemoteClosed)
                    continue;  // (it gave up before we got to it)
                if (conns.Count >= MaxClients + 2)  // (as the TCP listener: the game itself says "full")
                {
                    j.RemoteClosed = true;
                    continue;
                }
                var c = new Conn { Id = nextId++, Owner = this, Remote = j };
                j.Remote = c;
                foreach (var m in j.Unsent)
                    c.Inbox.Enqueue(m);
                j.Unsent.Clear();
                conns[c.Id] = c;
                events.Add(new NetEvent { Type = NetEventType.Connected, Peer = c.Id });
            }
            loopAccept.Clear();
        }

        /// Close one connection: the socket, or (loopback) tell the other end it was hung up on.
        void Hangup(Conn c)
        {
            if (c.Tcp != null)
            {
                LastFlush(c);  // (a Reject or Goodbye queued just before the hang-up still reaches them)
                c.Tcp.Close();
            }
            if (c.Wire != null)
            {
                LastFlush(c);
                c.Wire.Close();
            }
            if (c.Remote != null)
                c.Remote.RemoteClosed = true;
            c.Dead = true;
        }

        void AddConn(int id, TcpClient tcp)
        {
            tcp.NoDelay = true;  // (any of these can throw on a link reset at once: the callers catch it)
            tcp.SendBufferSize = 1 << 18;
            tcp.ReceiveBufferSize = 1 << 18;
            conns[id] = new Conn { Id = id, Tcp = tcp, Sock = tcp.Client };
            events.Add(new NetEvent { Type = NetEventType.Connected, Peer = id });
        }

        void Read(Conn c)
        {
            if (c.Dead)
                return;
            if (c.Owner != null)
            {
                ReadLoop(c);
                return;
            }
            if (c.Wire != null)
            {
                bool gone = c.Wire.State == NetWire.Stage.Gone;  // (asked first: the last packet may come in between the two)
                byte[] packet;
                while ((packet = c.Wire.Take()) != null)
                {
                    if (c.Len + packet.Length > c.Buf.Length)
                        Array.Resize(ref c.Buf, Math.Max(c.Len + packet.Length, c.Buf.Length * 2));
                    Buffer.BlockCopy(packet, 0, c.Buf, c.Len, packet.Length);
                    c.Len += packet.Length;
                    BytesIn += packet.Length;
                    c.LastIn = DateTime.UtcNow;
                }
                ReadFrames(c);
                if (gone)
                    c.Dead = true;
                return;
            }
            try
            {
                var sock = c.Sock;
                if (sock.Poll(0, SelectMode.SelectRead) && sock.Available == 0)
                {
                    c.Dead = true;  // remote closed the connection
                    return;
                }
                while (sock.Available > 0)
                {
                    if (c.Len == c.Buf.Length)
                        Array.Resize(ref c.Buf, c.Buf.Length * 2);
                    SocketError err;
                    int n = sock.Receive(c.Buf, c.Len, c.Buf.Length - c.Len, SocketFlags.None, out err);
                    if (err == SocketError.WouldBlock)
                        break;
                    if (err != SocketError.Success || n <= 0)
                    {
                        c.Dead = true;
                        return;
                    }
                    c.Len += n;
                    BytesIn += n;
                    c.LastIn = DateTime.UtcNow;
                }
            }
            catch (Exception)
            {
                c.Dead = true;
                return;
            }
            ReadFrames(c);
        }

        /// Hand on the whole messages in a connection's buffer; the start of the next one stays.
        void ReadFrames(Conn c)
        {
            int offset = 0;
            while (c.Len - offset >= 4)
            {
                int size = BitConverter.ToInt32(c.Buf, offset);
                if (size < 0 || size > (IsHost && !c.Greeted ? UngreetedMaxFrame : 1 << 24))
                {
                    c.Dead = true;
                    return;
                }
                if (c.Len - offset - 4 < size)
                {
                    if (4 + size > c.Buf.Length)
                        Array.Resize(ref c.Buf, 4 + size);
                    break;
                }
                if (size == 0)
                {
                    offset += 4;  // a keepalive: nothing to hand on
                    continue;
                }
                var msg = MsgBuffer(size);
                Buffer.BlockCopy(c.Buf, offset + 4, msg, 0, size);
                events.Add(new NetEvent { Type = NetEventType.Data, Peer = c.Id, Data = msg, Length = size });
                offset += 4 + size;
            }
            if (offset > 0)
            {
                Buffer.BlockCopy(c.Buf, offset, c.Buf, 0, c.Len - offset);
                c.Len -= offset;
            }
        }

        /// Loopback: hand on what was sent here (as TCP would, the rest arrives before the hang-up).
        void ReadLoop(Conn c)
        {
            while (c.Inbox.Count > 0)
            {
                var msg = c.Inbox.Dequeue();
                BytesIn += msg.Length + 4;
                c.LastIn = DateTime.UtcNow;
                if (msg.Length == 0)
                    continue;  // a keepalive: nothing to hand on
                if (msg.Length > (IsHost && !c.Greeted ? UngreetedMaxFrame : 1 << 24))
                {
                    c.Dead = true;
                    return;
                }
                events.Add(new NetEvent { Type = NetEventType.Data, Peer = c.Id, Data = msg, Length = msg.Length });
            }
            if (c.RemoteClosed)
                c.Dead = true;
        }

        static readonly byte[] keepAlive = new byte[0];
        readonly List<int> deadIds = new List<int>();  // reused by Poll

        public void Send(int peer, byte[] data) => Send(peer, data, data.Length);

        /// Send data[0..length): a reused buffer longer than the message (the snapshot's), copied before this returns.
        public void Send(int peer, byte[] data, int length)
        {
            Conn c;
            if (conns.TryGetValue(peer, out c) && !c.Dead)
                SendFrame(c, data, length);
        }

        void SendFrame(Conn c, byte[] data, int size)
        {
            if (size > 0)
                SentByMsg[data[0]] += size + 4;
            c.LastOut = DateTime.UtcNow;
            if (c.Owner != null)
            {
                BytesOut += size + 4;
                if (c.RemoteClosed)
                    return;
                var copy = new byte[size];  // (the caller may reuse its buffer)
                Buffer.BlockCopy(data, 0, copy, 0, size);
                if (c.Remote != null)
                    c.Remote.Inbox.Enqueue(copy);
                else
                    c.Unsent.Add(copy);
                return;
            }
            int len = size + 4;
            if (c.OutPending + len > MaxBacklog)
            {
                c.Dead = c.Stuck = true;  // far behind: a link this slow can't keep up with the game
                return;
            }
            // Queue the frame (the length, little-endian as BitConverter.ToInt32 reads it, then the message), then send
            // what the socket takes now; the rest goes on the next Flush.
            BytesOut += len;
            lock (c)
            {
            if (c.OutEnd == c.OutStart)
                c.OutStart = c.OutEnd = 0;
            if (c.OutEnd + len > c.Out.Length)
            {
                int pending = c.OutEnd - c.OutStart;
                var buf = c.Out.Length >= pending + len ? c.Out : new byte[Math.Max(pending + len, Math.Max(4096, c.Out.Length * 2))];
                Buffer.BlockCopy(c.Out, c.OutStart, buf, 0, pending);
                c.Out = buf;
                c.OutStart = 0;
                c.OutEnd = pending;
            }
            c.Out[c.OutEnd] = (byte)size;
            c.Out[c.OutEnd + 1] = (byte)(size >> 8);
            c.Out[c.OutEnd + 2] = (byte)(size >> 16);
            c.Out[c.OutEnd + 3] = (byte)(size >> 24);
            Buffer.BlockCopy(data, 0, c.Out, c.OutEnd + 4, size);
            c.OutEnd += len;
            }
            Flush(c);
        }

        /// The biggest send handed to the socket at once.
        const int ChunkMax = 1 << 18;

        /// Hand the next part of a TCP peer's queue to the socket, on a worker (BeginSend): never waits here, even when
        /// the peer stops reading (Mono's Socket.Send waits for every byte, even on a non-blocking socket). One send in
        /// flight at a time; when it's done the worker starts the next itself (SendDone), so the link stays busy.
        /// Out and InFlight are shared with that worker: changed only under lock (c).
        void Flush(Conn c, bool closing = false)
        {
            if (c.Wire != null && (!c.Dead || closing))
                FlushWire(c);
            if (c.Sock == null || c.Dead && !closing)
                return;
            if (c.SendFailed)
            {
                if (!closing)
                    c.Dead = true;
                return;
            }
            if (!StartSend(c, true))
                c.Dead = true;
        }

        /// Hand a wire what may be on its way now; the rest stays in the queue.
        static void FlushWire(Conn c)
        {
            if (c.OutEnd == c.OutStart || c.Wire.State != NetWire.Stage.Open)
                return;
            int room = NetWire.MostUnderWay - c.Wire.UnderWay;
            while (c.OutEnd > c.OutStart && room > 0)
            {
                int n = Math.Min(Math.Min(c.OutEnd - c.OutStart, NetWire.Longest), room);
                if (c.Chunk == null)
                    c.Chunk = new byte[NetWire.Longest];
                Buffer.BlockCopy(c.Out, c.OutStart, c.Chunk, 0, n);
                if (!c.Wire.Put(c.Chunk, n))
                    return;
                c.OutStart += n;
                room -= n;
            }
        }

        /// A queue this small goes out at once, on this thread, when the socket says it has room: a writable TCP socket
        /// has a good part of its 256 KB buffer free, so the write can't wait. Bigger, or with a send already in flight
        /// (a slow link), it goes on the worker. (Straight away matters: the other end may read in the same moment.)
        const int DirectMax = 64 << 10;

        /// Start the next send if none is in flight. False: the socket refused it (closed or reset).
        static bool StartSend(Conn c, bool direct = false)
        {
            int n;
            lock (c)
            {
                n = Math.Min(c.OutEnd - c.OutStart, ChunkMax);
                if (c.InFlight > 0 || n <= 0)
                    return true;
                if (direct && n <= DirectMax)
                {
                    try
                    {
                        if (c.Sock.Poll(0, SelectMode.SelectWrite))
                        {
                            SocketError err;
                            int sent = c.Sock.Send(c.Out, c.OutStart, n, SocketFlags.None, out err);
                            if (err != SocketError.Success)
                            {
                                c.SendFailed = true;
                                return false;
                            }
                            c.OutStart += sent;
                            return true;
                        }
                    }
                    catch (Exception)
                    {
                        c.SendFailed = true;
                        return false;
                    }
                    n = Math.Min(c.OutEnd - c.OutStart, ChunkMax);
                }
                if (c.Chunk == null || c.Chunk.Length < n)
                    c.Chunk = new byte[Math.Max(n, 16384)];
                Buffer.BlockCopy(c.Out, c.OutStart, c.Chunk, 0, n);
                c.OutStart += n;
                c.InFlight = n;
                c.SendStarted = DateTime.UtcNow;
            }
            try
            {
                c.Sock.BeginSend(c.Chunk, 0, n, SocketFlags.None, SendDone, c);
                return true;
            }
            catch (Exception)
            {
                lock (c)
                    c.InFlight = 0;
                c.SendFailed = true;
                return false;
            }
        }

        static void SendDone(IAsyncResult ar)
        {
            var c = (Conn)ar.AsyncState;
            try
            {
                c.Sock.EndSend(ar);
            }
            catch (Exception)
            {
                c.SendFailed = true;  // (reset, or closed by us)
            }
            lock (c)
                c.InFlight = 0;
            if (!c.SendFailed)
                StartSend(c);  // (the next part, straight away)
        }

        /// Before hanging up: give what's still queued (a Reject, a Goodbye) a short chance to go out.
        void LastFlush(Conn c)
        {
            if (c.Sock == null && c.Wire == null || c.Stuck)
                return;
            var until = DateTime.UtcNow.AddMilliseconds(300);
            while (c.OutPending > 0 && !c.SendFailed && DateTime.UtcNow < until && (c.Wire == null || c.Wire.State == NetWire.Stage.Open))
            {
                Flush(c, true);
                System.Threading.Thread.Sleep(1);
            }
        }

        /// The bytes waiting to go to a peer (0 when its link keeps up). The lag chart shows it (LagNet.cs).
        public int Pending(int peer)
        {
            Conn c;
            return conns.TryGetValue(peer, out c) ? c.OutPending : 0;
        }

        /// A peer far enough behind that a full-state snapshot should skip it this time (BacklogBytes).
        public bool Backlogged(int peer) => Pending(peer) > BacklogBytes;

        readonly List<int> broadcastIds = new List<int>();  // reused by Broadcast

        public void Broadcast(byte[] data) => Broadcast(data, data.Length);

        /// To every connection, except (host) one whose Hello the game hasn't accepted yet: it gets only the handshake's
        /// direct replies (Welcome, Reject, Pong) until Greet, which comes before the Lobby broadcast that follows a Hello.
        public void Broadcast(byte[] data, int length) => Broadcast(data, length, false);

        /// Broadcast a full-state message (the snapshot): a backlogged peer skips this one, as the next replaces it.
        /// Returns true when someone skipped it (the caller makes the next one whole: its coins go as changes, Coins.cs).
        public bool BroadcastState(byte[] data, int length) => Broadcast(data, length, true);

        bool Broadcast(byte[] data, int length, bool state)
        {
            bool skipped = false;
            broadcastIds.Clear();
            foreach (var c in conns.Values)
                if (!IsHost || c.Greeted)
                {
                    if (state && (c.OutPending > BacklogBytes || (StateBehind != null && StateBehind(c.Id))))
                        skipped = true;
                    else
                        broadcastIds.Add(c.Id);
                }
            foreach (int id in broadcastIds)
                Send(id, data, length);
            return skipped;
        }

        /// Host: a connection that just said Hello takes back the id of a player who dropped out of the run (a rejoin), so
        /// every owner, slot and list keyed by that player's id stays theirs. A connection still on that id (a link that
        /// died quietly and hasn't timed out yet) is hung up first, with no Disconnected event: the game has seen to it.
        public bool Rebind(int from, int to)
        {
            Conn c, old;
            if (from == to || !conns.TryGetValue(from, out c))
                return false;
            if (conns.TryGetValue(to, out old))
            {
                Hangup(old);
                conns.Remove(to);
            }
            conns.Remove(from);
            c.Id = to;
            conns[to] = c;
            return true;
        }

        /// How long since anything was heard from a peer (seconds; 0 for one we don't have).
        public double SilentFor(int peer)
        {
            Conn c;
            return conns.TryGetValue(peer, out c) ? (DateTime.UtcNow - c.LastIn).TotalSeconds : 0.0;
        }

        public void Kick(int peer)
        {
            Conn c;
            if (conns.TryGetValue(peer, out c))
                c.Dead = true;
        }

        public void Close()
        {
            foreach (var c in conns.Values)
                Hangup(c);
            conns.Clear();
            closed = true;
            foreach (var w in wireAccept)
                w.Close();
            wireAccept.Clear();
            joinWire?.Close();
            joinWire = null;
            foreach (var j in loopAccept)
                j.RemoteClosed = true;
            loopAccept.Clear();
            loopJoining = false;
            if (IsHost && loopPort >= 0)
                lock (loopHosts)
                {
                    NetPeer h;
                    if (loopHosts.TryGetValue(loopPort, out h) && h == this)
                        loopHosts.Remove(loopPort);
                }
            if (listener != null)
                listener.Stop();
            Abandon(connectTask);
            listener = null;
            connectTask = null;
        }

        /// Local IPv4 addresses the host can share with a friend.
        public static List<string> LocalAddresses()
        {
            var list = new List<string>();
            try
            {
                foreach (var ni in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != System.Net.NetworkInformation.OperationalStatus.Up)
                        continue;
                    foreach (var ua in ni.GetIPProperties().UnicastAddresses)
                    {
                        if (ua.Address.AddressFamily != AddressFamily.InterNetwork)
                            continue;
                        string s = ua.Address.ToString();
                        if (!s.StartsWith("127.") && !s.StartsWith("169.254.") && !list.Contains(s))
                            list.Add(s);
                    }
                }
            }
            catch (Exception)
            {
                // Some platforms don't allow listing interfaces; fall through.
            }
            if (list.Count == 0)
                list.Add("127.0.0.1");
            return list;
        }
    }
}
