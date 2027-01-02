using System.Collections.Generic;
using System.IO;

namespace Arena
{
    /// One player's pointer (host -> all also carries the TEAM UNDO / REDO counts) in the Cell Editor mode (BuildCursors.cs): where it is in the world, and what they're doing.
    public struct BuildCursor
    {
        public V2 At;
        public byte State;   // BuildCursors.Off, Walking, Overhead, Editing
        public string What;  // what they edit ("Open Plaza", "Core"...), or ""
    }

    public static class BuildCursors
    {
        public const byte Off = 0, Walking = 1, Overhead = 2, Editing = 3;
    }

    public partial class Game
    {
        /// Everyone's pointer (by player id), the host's word for guests; your own is set by the UI (`SetBuildCursor`).
        public readonly Dictionary<int, BuildCursor> BuildCursorsNow = new Dictionary<int, BuildCursor>();
        BuildCursor myBuildCursor;
        float buildCursorT;
        const float BuildCursorEvery = 0.1f;

        /// UI, every frame in the Cell Editor mode: where your pointer is and what you do.
        public void SetBuildCursor(V2 at, byte state, string what)
        {
            myBuildCursor = new BuildCursor { At = at, State = state, What = what ?? "" };
            BuildCursorsNow[MyId] = myBuildCursor;
        }

        /// Ten times a second: a guest tells the host its pointer; the host tells everyone everyone's.
        void TickBuildCursors(float dt)
        {
            if (!CellEdOn || !Running)
            {
                BuildCursorsNow.Clear();
                return;
            }
            buildCursorT -= dt;
            if (buildCursorT > 0f)
                return;
            buildCursorT = BuildCursorEvery;
            if (!IsHost)
            {
                var w = Proto.Begin(Msg.BuildCursor);
                WriteCursor(w, myBuildCursor);
                session.SendToHost(Proto.End(w));
                return;
            }
            foreach (var id in new List<int>(BuildCursorsNow.Keys))
                if (!Players.ContainsKey(id))
                    BuildCursorsNow.Remove(id);
            var all = Proto.Begin(Msg.BuildCursor);
            all.Write((ushort)BuildUndoCount); all.Write((ushort)BuildRedoCount);  // (TEAM UNDO / REDO: what's there to take back, BuildSync.cs)
            all.Write((byte)BuildCursorsNow.Count);
            foreach (var kv in BuildCursorsNow)
            {
                all.Write(kv.Key);
                WriteCursor(all, kv.Value);
            }
            session.Broadcast(Proto.End(all));
        }

        static void WriteCursor(BinaryWriter w, BuildCursor c)
        {
            w.Write((short)System.Math.Max(-32000f, System.Math.Min(32000f, c.At.X)));
            w.Write((short)System.Math.Max(-32000f, System.Math.Min(32000f, c.At.Y)));
            w.Write(c.State);
            w.Write(c.What ?? "");
        }

        static BuildCursor ReadCursor(BinaryReader r) => new BuildCursor { At = new V2(r.ReadInt16(), r.ReadInt16()), State = r.ReadByte(), What = r.ReadString() };

        /// Host: a guest's pointer.
        public void OnBuildCursor(int peer, BinaryReader r)
        {
            var c = ReadCursor(r);
            if (CellEdOn && Players.ContainsKey(peer))
                BuildCursorsNow[peer] = c;
        }

        /// Client: everyone's pointers (your own stays as your UI set it).
        void ReadBuildCursors(BinaryReader r)
        {
            buildUndoSeen = r.ReadUInt16();
            buildRedoSeen = r.ReadUInt16();
            int n = r.ReadByte();
            var mine = myBuildCursor;
            BuildCursorsNow.Clear();
            for (int i = 0; i < n; i++)
            {
                int id = r.ReadInt32();
                var c = ReadCursor(r);
                if (id != MyId)
                    BuildCursorsNow[id] = c;
            }
            BuildCursorsNow[MyId] = mine;
        }
    }
}
