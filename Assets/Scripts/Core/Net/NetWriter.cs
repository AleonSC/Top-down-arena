using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Arena
{
    /// The BinaryWriter every message, snapshot and save is written with. The bytes are BinaryWriter's own (little-endian),
    /// but a float or double goes out as its bits through the integer write: under Mono, BinaryWriter.Write(float) makes
    /// 40 B of garbage a call, and a busy snapshot writes hundreds of floats (the host's sim made ~15 KB of garbage a frame).
    public sealed class NetWriter : BinaryWriter
    {
        public NetWriter(Stream output) : base(output) { }
        public NetWriter(Stream output, Encoding encoding) : base(output, encoding) { }

        // (a union, not BitConverter.SingleToInt32Bits: Enemy Forge builds Core against .NET Framework 4.8, which has no such call)
        [StructLayout(LayoutKind.Explicit)] struct FloatBits { [FieldOffset(0)] public float F; [FieldOffset(0)] public int I; }
        public override void Write(float value) => base.Write(new FloatBits { F = value }.I);
        public override void Write(double value) => base.Write(BitConverter.DoubleToInt64Bits(value));

        // --- Event messages (Proto.Begin / Proto.End): writers reused, not a new stream and writer per message ---------------
        [ThreadStatic] static Stack<NetWriter> free;

        /// A cleared writer from the pool (or a new one).
        internal static NetWriter Rent()
        {
            var pool = free;
            if (pool != null && pool.Count > 0)
            {
                var w = pool.Pop();
                var ms = (MemoryStream)w.BaseStream;
                ms.Position = 0;
                ms.SetLength(0);
                return w;
            }
            return new NetWriter(new MemoryStream(256));
        }

        /// The message's bytes (an array of its own), and the writer back to the pool. A writer that never comes back (a
        /// message begun and dropped) is just left to the GC.
        internal static byte[] Finish(BinaryWriter w)
        {
            w.Flush();
            var bytes = ((MemoryStream)w.BaseStream).ToArray();
            if (w is NetWriter nw)
            {
                var pool = free ?? (free = new Stack<NetWriter>());
                if (pool.Count < 16 && !pool.Contains(nw))  // (Contains: a message ended twice isn't pooled twice)
                    pool.Push(nw);
            }
            return bytes;
        }
    }

    /// Zero runs squeezed out of a snapshot (protocol 580): a zero byte is followed by how many zeros it stands for (1-255),
    /// every other byte is itself. A busy snapshot was about 70% zero bytes (every player carries every class's state, most of
    /// it zero), so it comes out at about half; plain, fast and garbage-free (the buffers are the caller's, grown as needed).
    public static class ZeroRuns
    {
        /// src[start..start+len) packed into dst from dstAt; returns the end of what was written in dst.
        public static int Pack(byte[] src, int start, int len, ref byte[] dst, int dstAt)
        {
            if (dst.Length < dstAt + len * 2)
                Array.Resize(ref dst, Math.Max(dstAt + len * 2, dst.Length * 2));  // (the worst case: lone zeros double)
            int o = dstAt, end = start + len;
            for (int i = start; i < end;)
            {
                byte b = src[i++];
                dst[o++] = b;
                if (b != 0)
                    continue;
                int run = 1;
                while (i < end && src[i] == 0 && run < 255)
                {
                    run++;
                    i++;
                }
                dst[o++] = (byte)run;
            }
            return o;
        }

        /// How long the packed bytes src[start..start+len) are once unpacked.
        public static int UnpackedLength(byte[] src, int start, int len)
        {
            int n = 0, end = start + len;
            for (int i = start; i < end; i++)
            {
                if (src[i] != 0)
                    n++;
                else if (++i < end)
                    n += src[i];
            }
            return n;
        }

        /// The packed bytes src[start..start+len) unpacked into dst from 0; returns the unpacked length.
        public static int Unpack(byte[] src, int start, int len, ref byte[] dst)
        {
            int o = 0, end = start + len;
            for (int i = start; i < end;)
            {
                byte b = src[i++];
                if (b != 0)
                {
                    if (o == dst.Length)
                        Array.Resize(ref dst, Math.Max(1024, dst.Length * 2));
                    dst[o++] = b;
                    continue;
                }
                if (i == end)
                    throw new InvalidDataException("a zero run without its length");  // (a garbled snapshot: Session drops the link)
                int run = src[i++];
                if (o + run > dst.Length)
                    Array.Resize(ref dst, Math.Max(o + run, dst.Length * 2));
                Array.Clear(dst, o, run);
                o += run;
            }
            return o;
        }
    }
}
