namespace Arena
{
    /// A connection to one other machine that isn't a TCP socket: it carries packets, whole, reliably and in order (Steam's: Game/SteamLine.cs;
    /// the tests' in memory). NetPeer runs its usual framing, queue and timeouts over it (Join(wire), Accept(wire)). Main thread only.
    public abstract class NetWire
    {
        public enum Stage { Connecting, Open, Gone }

        /// In bytes: the longest packet, and how much NetPeer lets be on its way at once (the rest waits in its own queue, where Backlogged sees it).
        public const int Longest = 32 << 10, MostUnderWay = 64 << 10;

        /// Gone: the other end hung up or can't be reached any more. What came in before that can still be taken.
        public abstract Stage State { get; }
        /// Send data[0..count), copied before this returns. False: no room now, try again later.
        public abstract bool Put(byte[] data, int count);
        /// The next packet that came in, or null.
        public abstract byte[] Take();
        /// Bytes sent that haven't arrived yet, as far as we know.
        public abstract int UnderWay { get; }
        /// Hang up; what was sent before still arrives. Safe to call twice.
        public abstract void Close();
    }
}
