using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace Arena
{
    /// Hosting over the internet without touching the router: on Host, ask the home router (UPnP IGD) to forward the
    /// game's TCP port to this PC, and ask it for the public address friends join with. Runs on a worker thread; the
    /// lobby's invite popup reads State / ExternalIp / Note (Game/LobbyUi.cs). Only the router on the local network is
    /// contacted: no outside service. The mapping is removed on Leave, and leased for 2 hours so a crash doesn't leave it
    /// open for good. Routers with UPnP off (or none, a phone hotspot, a carrier NAT) end in Failed, and the popup says
    /// to forward the port by hand or use Tailscale. Off in the sim tests (NetPeer.Loopback). Parsing tested in suite `netjoin`.
    public static class PortMap
    {
        public enum Stage { Off, Working, Open, Failed }

        public static volatile Stage State;
        public static volatile string ExternalIp;  // the router's public address (null: unknown)
        public static volatile string Note;        // why it failed, for the popup
        public static int Port { get; private set; }

        const string Description = "Vector Sector: Arena";
        const int LeaseSeconds = 7200;
        const int TimeoutMs = 3000;
        static readonly object gate = new object();
        static int generation;
        static string mappedUrl, mappedService;  // the open mapping, to remove on Close

        public static void Open(int port)
        {
            Close();
            if (NetPeer.Loopback)
                return;
            int gen;
            lock (gate)
                gen = ++generation;
            Port = port;
            ExternalIp = null;
            Note = null;
            State = Stage.Working;
            var th = new Thread(() => Run(gen, port)) { IsBackground = true, Name = "PortMap" };
            th.Start();
        }

        /// Remove the mapping (off the main thread) and forget the state.
        public static void Close()
        {
            string url, svc;
            lock (gate)
            {
                generation++;
                url = mappedUrl;
                svc = mappedService;
                mappedUrl = mappedService = null;
            }
            int port = Port;
            if (url != null)
                ThreadPool.QueueUserWorkItem(_ =>
                {
                    try
                    {
                        Soap(url, svc, "DeletePortMapping", "<NewRemoteHost></NewRemoteHost><NewExternalPort>" + port + "</NewExternalPort><NewProtocol>TCP</NewProtocol>");
                    }
                    catch (Exception)
                    {
                        // the lease runs out by itself
                    }
                });
            State = Stage.Off;
            ExternalIp = null;
            Note = null;
        }

        static void Run(int gen, int port)
        {
            try
            {
                string location;
                IPAddress local;
                if (!Discover(out location, out local))
                {
                    Fail(gen, "Your router didn't answer (UPnP is off).");
                    return;
                }
                string svc, url;
                if (!FindService(HttpGet(location), location, out svc, out url))
                {
                    Fail(gen, "Your router can't open ports by itself.");
                    return;
                }
                string args = MapArgs(port, local.ToString(), LeaseSeconds);
                try
                {
                    Soap(url, svc, "AddPortMapping", args);
                }
                catch (UpnpError e) when (e.Code == 725)  // OnlyPermanentLeasesSupported
                {
                    Soap(url, svc, "AddPortMapping", MapArgs(port, local.ToString(), 0));
                }
                lock (gate)
                {
                    if (gen != generation)
                    {
                        mappedUrl = null;  // (closed meanwhile: take it back down)
                        ThreadPool.QueueUserWorkItem(_ => { try { Soap(url, svc, "DeletePortMapping", "<NewRemoteHost></NewRemoteHost><NewExternalPort>" + port + "</NewExternalPort><NewProtocol>TCP</NewProtocol>"); } catch (Exception) { } });
                        return;
                    }
                    mappedUrl = url;
                    mappedService = svc;
                }
                try
                {
                    string ip = Tag(Soap(url, svc, "GetExternalIPAddress", ""), "NewExternalIPAddress");
                    IPAddress parsed;
                    if (ip != null && IPAddress.TryParse(ip.Trim(), out parsed) && !IsPrivate(parsed))
                        ExternalIp = parsed.ToString();
                    else if (ip != null)
                        Note = "Your provider's network may block friends: Tailscale works.";
                }
                catch (Exception)
                {
                    // the port is open anyway
                }
                lock (gate)
                    if (gen == generation)
                        State = Stage.Open;
            }
            catch (UpnpError e)
            {
                Fail(gen, e.Code == 718 ? "Port " + port + " already goes to another PC." : "Your router said no (" + e.Code + ").");
            }
            catch (Exception)
            {
                Fail(gen, "Couldn't reach your router.");
            }
        }

        static void Fail(int gen, string why)
        {
            lock (gate)
                if (gen == generation)
                {
                    Note = why;
                    State = Stage.Failed;
                }
        }

        static string MapArgs(int port, string client, int lease) =>
            "<NewRemoteHost></NewRemoteHost><NewExternalPort>" + port + "</NewExternalPort><NewProtocol>TCP</NewProtocol>" +
            "<NewInternalPort>" + port + "</NewInternalPort><NewInternalClient>" + client + "</NewInternalClient><NewEnabled>1</NewEnabled>" +
            "<NewPortMappingDescription>" + Description + "</NewPortMappingDescription><NewLeaseDuration>" + lease + "</NewLeaseDuration>";

        /// SSDP: ask the local network for an internet gateway; the first to answer gives its description URL, and the
        /// address this PC reaches it from (the one the router forwards to).
        static bool Discover(out string location, out IPAddress local)
        {
            location = null;
            local = null;
            using (var udp = new UdpClient(0))
            {
                udp.Client.ReceiveTimeout = 600;
                var group = new IPEndPoint(IPAddress.Parse("239.255.255.250"), 1900);
                foreach (var st in new[] { "urn:schemas-upnp-org:device:InternetGatewayDevice:1", "urn:schemas-upnp-org:device:InternetGatewayDevice:2", "urn:schemas-upnp-org:service:WANIPConnection:1" })
                {
                    var req = Encoding.ASCII.GetBytes("M-SEARCH * HTTP/1.1\r\nHOST: 239.255.255.250:1900\r\nST: " + st + "\r\nMAN: \"ssdp:discover\"\r\nMX: 2\r\n\r\n");
                    udp.Send(req, req.Length, group);
                }
                var until = DateTime.UtcNow.AddMilliseconds(2500);
                while (DateTime.UtcNow < until)
                {
                    IPEndPoint from = null;
                    byte[] got;
                    try
                    {
                        got = udp.Receive(ref from);
                    }
                    catch (SocketException)
                    {
                        continue;  // (a receive timeout: ask the clock)
                    }
                    location = ParseLocation(Encoding.ASCII.GetString(got));
                    if (location != null)
                        break;
                }
            }
            if (location == null)
                return false;
            var uri = new Uri(location);
            using (var probe = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp))
            {
                probe.Connect(uri.Host, uri.Port);  // (UDP: nothing is sent, it only picks the route)
                local = ((IPEndPoint)probe.LocalEndPoint).Address;
            }
            return true;
        }

        /// The LOCATION header of an SSDP reply, or null.
        public static string ParseLocation(string reply)
        {
            foreach (var line in (reply ?? "").Split('\n'))
            {
                int colon = line.IndexOf(':');
                if (colon > 0 && line.Substring(0, colon).Trim().Equals("LOCATION", StringComparison.OrdinalIgnoreCase))
                {
                    string url = line.Substring(colon + 1).Trim();
                    return url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ? url : null;
                }
            }
            return null;
        }

        /// In a router's description: the WAN connection service (IP v2, IP v1, else PPP) and its full control URL.
        public static bool FindService(string desc, string location, out string service, out string controlUrl)
        {
            service = controlUrl = null;
            desc = desc ?? "";
            string found = null, ctl = null;
            int best = 99;
            int at = 0;
            while (true)
            {
                int start = desc.IndexOf("<service>", at, StringComparison.OrdinalIgnoreCase);
                if (start < 0)
                    break;
                int end = desc.IndexOf("</service>", start, StringComparison.OrdinalIgnoreCase);
                if (end < 0)
                    break;
                string block = desc.Substring(start, end - start);
                at = end;
                string type = Tag(block, "serviceType"), url = Tag(block, "controlURL");
                if (type == null || url == null)
                    continue;
                type = type.Trim();
                int rank = type.StartsWith("urn:schemas-upnp-org:service:WANIPConnection:2") ? 0
                    : type.StartsWith("urn:schemas-upnp-org:service:WANIPConnection:1") ? 1
                    : type.StartsWith("urn:schemas-upnp-org:service:WANPPPConnection:1") ? 2 : 99;
                if (rank < best)
                {
                    best = rank;
                    found = type;
                    ctl = url.Trim();
                }
            }
            if (found == null)
                return false;
            string root = Tag(desc, "URLBase");
            var baseUri = new Uri(string.IsNullOrEmpty(root) ? location : root.Trim());
            service = found;
            controlUrl = new Uri(baseUri, ctl).ToString();
            return true;
        }

        /// The text inside the first <name>...</name> (a namespace prefix on the tag is allowed), or null.
        public static string Tag(string xml, string name)
        {
            if (xml == null)
                return null;
            int i = 0;
            while ((i = xml.IndexOf(name + ">", i, StringComparison.OrdinalIgnoreCase)) >= 0)
            {
                int lt = xml.LastIndexOf('<', i);
                if (lt >= 0 && xml[lt + 1] != '/' && (lt + 1 == i || xml[i - 1] == ':'))
                {
                    int from = i + name.Length + 1;
                    int close = xml.IndexOf("</", from, StringComparison.Ordinal);
                    return close < 0 ? null : xml.Substring(from, close - from);
                }
                i += name.Length + 1;
            }
            return null;
        }

        static bool IsPrivate(IPAddress a)
        {
            var b = a.GetAddressBytes();
            return b.Length == 4 && (b[0] == 10 || b[0] == 172 && b[1] >= 16 && b[1] < 32 || b[0] == 192 && b[1] == 168 || b[0] == 100 && b[1] >= 64 && b[1] < 128 || b[0] == 127 || b[0] == 0);
        }

        class UpnpError : Exception
        {
            public readonly int Code;
            public UpnpError(int code) : base("UPnP error " + code) { Code = code; }
        }

        static string HttpGet(string url)
        {
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.Proxy = null;  // (the router is on this network)
            req.Timeout = req.ReadWriteTimeout = TimeoutMs;
            using (var resp = req.GetResponse())
            using (var rd = new StreamReader(resp.GetResponseStream()))
                return rd.ReadToEnd();
        }

        static string Soap(string url, string service, string action, string args)
        {
            string body = "<?xml version=\"1.0\"?><s:Envelope xmlns:s=\"http://schemas.xmlsoap.org/soap/envelope/\" s:encodingStyle=\"http://schemas.xmlsoap.org/soap/encoding/\">" +
                          "<s:Body><u:" + action + " xmlns:u=\"" + service + "\">" + args + "</u:" + action + "></s:Body></s:Envelope>";
            var data = Encoding.UTF8.GetBytes(body);
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.Proxy = null;
            req.Method = "POST";
            req.Timeout = req.ReadWriteTimeout = TimeoutMs;
            req.ContentType = "text/xml; charset=\"utf-8\"";
            req.Headers.Add("SOAPACTION", "\"" + service + "#" + action + "\"");
            req.ContentLength = data.Length;
            using (var s = req.GetRequestStream())
                s.Write(data, 0, data.Length);
            try
            {
                using (var resp = req.GetResponse())
                using (var rd = new StreamReader(resp.GetResponseStream()))
                    return rd.ReadToEnd();
            }
            catch (WebException e) when (e.Response != null)
            {
                string text;
                using (var rd = new StreamReader(e.Response.GetResponseStream()))
                    text = rd.ReadToEnd();
                int code;
                throw int.TryParse((Tag(text, "errorCode") ?? "").Trim(), out code) ? new UpnpError(code) : (Exception)e;
            }
        }
    }
}
