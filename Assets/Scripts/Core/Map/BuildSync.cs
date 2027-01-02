using System;
using System.Collections.Generic;
using System.IO;

namespace Arena
{
    /// What the Cell Editor edits, one kind of thing each (BuildSync.cs): a thing goes over the wire as its key (its name) and its line.
    public enum BuildDomain : byte { Cell, Room, Core, Hub, Arena }

    /// Live build sync (Docs/BuildMode.md, owner Dec 5): in the Cell Editor mode every player edits the same cells, rooms, core plans, hub
    /// plans and boss arenas at once. Each thing is one line of text keyed by its name (the lines the editor's files hold: `CellLayoutEdits.Line`,
    /// `RoomDesigns.Line`, `CoreLayoutEdits.Line`, `HubLayoutEdits.Line`, `BossArenaEdits.Line`); `Snapshot` reads them all, `Apply` puts one
    /// in (an empty line takes a cell, room or plan of yours away). A guest first takes every thing as the host has it (`Msg.BuildAll`);
    /// then the Game watches for changes (`TickBuildSync`) and sends only the things that changed, so two players editing different
    /// cells never clash; on the same one the host's order wins (a guest's own edit comes back numbered, `Msg.BuildEdit`).
    public static class BuildSync
    {
        public const int Domains = 5;

        /// Every thing of a kind as it is now: name -> line.
        public static Dictionary<string, string> Snapshot(BuildDomain d)
        {
            var map = new Dictionary<string, string>();
            switch (d)
            {
                case BuildDomain.Cell:
                    foreach (var l in CellLayouts.All)
                        map[l.Name] = CellLayoutEdits.Line(l);
                    break;
                case BuildDomain.Room:
                    foreach (var r in RoomDesigns.All)
                        if (r != null)
                            map[r.Name] = RoomDesigns.Line(r);
                    break;
                case BuildDomain.Core:
                    foreach (var c in CoreLayouts.All)
                        map[c.Name] = CoreLayoutEdits.Line(c.Name, c.Pieces);
                    break;
                case BuildDomain.Hub:
                    foreach (var id in HubLayoutEdits.Ids())
                        map[Layouts.Get(id).Name] = HubLayoutEdits.Line(HubLayoutEdits.Current(id));
                    break;
                case BuildDomain.Arena:
                    foreach (var a in BossArenas.All)
                        map[a.Name] = BossArenaEdits.Line(a.Name, a);
                    break;
            }
            return map;
        }

        /// Put a thing in as this line says (or, with an empty line, take a new one of yours away). True if anything changed.
        public static bool Apply(BuildDomain d, string key, string line)
        {
            if (string.IsNullOrEmpty(key))
                return false;
            if (string.IsNullOrEmpty(line) ? (d == BuildDomain.Hub || d == BuildDomain.Arena) : LineName(d, line) != key)
                return false;  // (a hub plan or boss arena can't be taken away; a line must be the thing its key names)
            var now = Snapshot(d);
            if (now.TryGetValue(key, out string was) ? was == line : string.IsNullOrEmpty(line))
                return false;
            switch (d)
            {
                case BuildDomain.Cell:
                    if (string.IsNullOrEmpty(line))
                    {
                        int i = Array.FindIndex(CellLayouts.All, l => l.Name == key);
                        if (i >= 0)
                            CellLayouts.Remove(i);
                    }
                    else
                        CellLayoutEdits.ApplyLine(line);
                    break;
                case BuildDomain.Room:
                {
                    int i = RoomDesigns.All.FindIndex(r => r != null && r.Name == key);
                    var room = string.IsNullOrEmpty(line) ? null : RoomDesigns.ParseRoom(line);
                    if (room == null && i >= 0)
                        RoomDesigns.All.RemoveAt(i);
                    else if (room != null && i >= 0)
                        RoomDesigns.All[i] = room;
                    else if (room != null)
                        RoomDesigns.All.Add(room);
                    break;
                }
                case BuildDomain.Core:
                    if (string.IsNullOrEmpty(line))
                    {
                        int i = Array.FindIndex(CoreLayouts.All, l => l.Name == key);
                        if (i >= 0)
                            CoreLayouts.Remove(i);
                    }
                    else
                        CoreLayoutEdits.Parse(CoreLayoutEdits.Whole + "\n" + line);
                    break;
                case BuildDomain.Hub:
                    if (!string.IsNullOrEmpty(line))
                        HubLayoutEdits.Parse(line);
                    break;
                case BuildDomain.Arena:
                    if (!string.IsNullOrEmpty(line))
                        BossArenaEdits.Parse(line);
                    break;
            }
            return true;
        }

        /// The name a thing's line is for (a room's line starts "room", then its name; every other kind's starts with its name).
        public static string LineName(BuildDomain d, string line)
        {
            var f = line.Split('\t');
            return d == BuildDomain.Room ? (f.Length > 1 && f[0] == "room" ? f[1] : null) : f[0];
        }

        /// Every thing of every kind (host -> a guest, `Msg.BuildAll`): the kinds' count, then per kind a count and each name and line.
        public static void WriteAll(BinaryWriter w)
        {
            w.Write((byte)Domains);
            for (int d = 0; d < Domains; d++)
            {
                var map = Snapshot((BuildDomain)d);
                w.Write((ushort)map.Count);
                foreach (var kv in map)
                {
                    w.Write(kv.Key); w.Write(kv.Value);
                }
            }
        }

        public static List<Dictionary<string, string>> ReadAll(BinaryReader r)
        {
            var all = new List<Dictionary<string, string>>();
            int n = r.ReadByte();
            for (int d = 0; d < n; d++)
            {
                var map = new Dictionary<string, string>();
                int k = r.ReadUInt16();
                for (int i = 0; i < k; i++)
                {
                    string key = r.ReadString();
                    map[key] = r.ReadString();
                }
                all.Add(map);
            }
            return all;
        }
    }

    public partial class Game
    {
        Dictionary<string, string>[] buildSeen;  // each kind's lines as everyone last agreed (a change from it is this machine's own edit)
        float buildSyncT;
        const float BuildSyncEvery = 0.2f;

        /// An edit from another player landed (UI: its working copies take it, CellEditorModeUi.cs).
        public event Action<BuildDomain, string> BuildEditIn;

        /// How many edits came in from others and went out from here (tests, the plate).
        public int BuildEditsIn, BuildEditsOut;

        /// Every machine, in the Cell Editor mode: five times a second, send what this machine changed (each thing whose line differs from
        /// the agreed one), a cell or room taken away too. The host applies an edit and sends it on to everyone.
        void TickBuildSync(float dt)
        {
            if (!CellEdOn || !Running)
            {
                buildSeen = null;
                buildUndo.Clear();
                buildRedo.Clear();
                return;
            }
            if (buildSeen == null)
            {
                SeedBuildSeen();
                buildSynced = IsHost;  // (a guest takes the host's things first: its own files may differ, `Msg.BuildAll`)
                buildAskT = 0f;
                buildSeqOf.Clear();
                return;
            }
            if (!buildSynced)
            {
                if ((buildAskT -= dt) <= 0f)
                {
                    buildAskT = 1f;  // (asked again each second till the host's answer is in)
                    session.SendToHost(Proto.End(Proto.Begin(Msg.BuildAsk)));
                }
                return;
            }
            buildStepAge += dt;
            buildSyncT -= dt;
            if (buildSyncT > 0f)
                return;
            buildSyncT = BuildSyncEvery;
            bool cells = false;
            for (int d = 0; d < BuildSync.Domains; d++)
            {
                var now = BuildSync.Snapshot((BuildDomain)d);
                var seen = buildSeen[d];
                foreach (var kv in now)
                    if (!seen.TryGetValue(kv.Key, out string was) || was != kv.Value)
                    {
                        RecordBuildStep((BuildDomain)d, kv.Key, was ?? "", kv.Value, MyId);
                        SendBuildEdit((BuildDomain)d, kv.Key, kv.Value);
                        cells = true;
                    }
                foreach (var kv in new List<KeyValuePair<string, string>>(seen))
                    if (!now.ContainsKey(kv.Key))
                    {
                        RecordBuildStep((BuildDomain)d, kv.Key, kv.Value, "", MyId);
                        SendBuildEdit((BuildDomain)d, kv.Key, "");
                        cells = true;
                    }
                buildSeen[d] = now;
            }
            if (cells)
                BuildMapChanged();
        }

        bool buildSynced;  // a guest has the host's things (`Msg.BuildAll`): only then does it send its own edits
        float buildAskT;
        int buildSeq;      // a guest's edits, numbered: the host's echo of an older one is skipped while a newer is on its way
        readonly Dictionary<string, int> buildSeqOf = new Dictionary<string, int>();

        /// Has this machine the host's things yet (`Msg.BuildAll`; the host always)?
        public bool BuildSynced => buildSeen != null && buildSynced;

        /// The cells as they were just before an edit from elsewhere went in (UI: find the open cell again by name, CellEditorBuildUi.cs).
        public CellLayout[] BuildCellsBefore = new CellLayout[0];

        void SeedBuildSeen()
        {
            buildSeen = new Dictionary<string, string>[BuildSync.Domains];
            for (int d = 0; d < BuildSync.Domains; d++)
                buildSeen[d] = BuildSync.Snapshot((BuildDomain)d);
        }

        /// This machine's own edit: to the host (a guest, numbered), or to everyone (the host).
        void SendBuildEdit(BuildDomain d, string key, string line)
        {
            BuildEditsOut++;
            int seq = 0;
            if (!IsHost)
                buildSeqOf[(int)d + "\n" + key] = seq = ++buildSeq;
            var w = Proto.Begin(Msg.BuildEdit);
            w.Write(MyId); w.Write((byte)d); w.Write(key); w.Write(line ?? ""); w.Write(seq);
            if (IsHost)
                session.Broadcast(Proto.End(w));
            else
                session.SendToHost(Proto.End(w));
        }

        /// Host: a guest's edit (from a player in the game, a line for the thing it names): apply it and send it on to everyone, the
        /// sender too with its number (the host's order is the one every machine ends on).
        public void OnBuildEdit(int peer, BinaryReader r)
        {
            r.ReadInt32();
            var d = (BuildDomain)r.ReadByte();
            string key = r.ReadString(), line = r.ReadString();
            int seq = r.ReadInt32();
            if (!CellEdOn || !IsHost || (int)d >= BuildSync.Domains || !Players.ContainsKey(peer))
                return;
            BuildSync.Snapshot(d).TryGetValue(key, out string before);
            if (!TakeBuildEdit(d, key, line))
                return;  // (no change, or not a line for that thing: no UNDO step, nothing sent on)
            RecordBuildStep(d, key, before ?? "", line, peer);
            var w = Proto.Begin(Msg.BuildEdit);
            w.Write(peer); w.Write((byte)d); w.Write(key); w.Write(line); w.Write(seq);
            session.Broadcast(Proto.End(w));
        }

        /// Client: an edit from the host (its own, a guest's it sent on, or this guest's own come back: taken unless a newer edit of
        /// this guest's to that thing is still on its way, so two players' edits to one thing end the same on every machine).
        void ReadBuildEdit(BinaryReader r)
        {
            int from = r.ReadInt32();
            var d = (BuildDomain)r.ReadByte();
            string key = r.ReadString(), line = r.ReadString();
            int seq = r.ReadInt32();
            if (!CellEdOn || IsHost || (int)d >= BuildSync.Domains)
                return;
            if (from == MyId && buildSeqOf.TryGetValue((int)d + "\n" + key, out int last) && last != seq)
                return;
            TakeBuildEdit(d, key, line);
        }

        /// Host: a guest asks for every thing as the host has it (its first moment in the mode).
        public void OnBuildAsk(int peer, BinaryReader r)
        {
            if (!CellEdOn || !IsHost || !Running || !Players.ContainsKey(peer))
                return;
            var w = Proto.Begin(Msg.BuildAll);
            BuildSync.WriteAll(w);
            session.SendTo(peer, Proto.End(w));
        }

        /// Guest: the host's things, each put in as the host has it, and any only this machine has taken away (the host's are the ones
        /// everyone edits, so the canvas's rooms and cells match); this machine's own edits go out from there on.
        void ReadBuildAll(BinaryReader r)
        {
            var all = BuildSync.ReadAll(r);
            if (!CellEdOn || IsHost || buildSeen == null || all.Count < BuildSync.Domains)
                return;
            BuildCellsBefore = CellLayouts.All;
            var changed = new List<KeyValuePair<BuildDomain, string>>();
            for (int d = 0; d < BuildSync.Domains; d++)
            {
                var dom = (BuildDomain)d;
                foreach (var kv in all[d])
                    if (BuildSync.Apply(dom, kv.Key, kv.Value))
                        changed.Add(new KeyValuePair<BuildDomain, string>(dom, kv.Key));
                foreach (var key in new List<string>(BuildSync.Snapshot(dom).Keys))
                    if (!all[d].ContainsKey(key) && BuildSync.Apply(dom, key, ""))
                        changed.Add(new KeyValuePair<BuildDomain, string>(dom, key));
            }
            SeedBuildSeen();
            buildSynced = true;
            BuildEditsIn += changed.Count;
            foreach (var kv in changed)
            {
                BuildEditIn?.Invoke(kv.Key, kv.Value);
                BuildCellsBefore = CellLayouts.All;  // (the first one found the open cell again: the rest go from here)
            }
            BuildMapChanged();
        }

        bool TakeBuildEdit(BuildDomain d, string key, string line)
        {
            var before = CellLayouts.All;
            if (!BuildSync.Apply(d, key, line))
                return false;
            BuildCellsBefore = before;
            BuildEditsIn++;
            if (buildSeen != null)  // (not this machine's edit: nothing to send back; its own unsent edits to other things stay pending)
            {
                if (string.IsNullOrEmpty(line))
                    buildSeen[(int)d].Remove(key);
                else if (BuildSync.Snapshot(d).TryGetValue(key, out string now))
                    buildSeen[(int)d][key] = now;
            }
            BuildEditIn?.Invoke(d, key);
            BuildMapChanged();
            return true;
        }

        // --- TEAM UNDO / REDO: the host keeps everyone's edits in one history -----------------------------------------------

        struct BuildStep
        {
            public BuildDomain D;
            public string Key, Before, After;
            public int By;
        }

        readonly List<BuildStep> buildUndo = new List<BuildStep>(), buildRedo = new List<BuildStep>();
        const int BuildUndoMost = 200;

        /// How many edits TEAM UNDO and TEAM REDO can take back or make again (the host's; a guest has them from the host's pointers).
        public int BuildUndoCount => IsHost ? buildUndo.Count : buildUndoSeen;
        public int BuildRedoCount => IsHost ? buildRedo.Count : buildRedoSeen;
        int buildUndoSeen, buildRedoSeen;

        /// Host: an edit by anyone, kept for TEAM UNDO (a new edit drops the REDOs; one player's quick run on one thing is one step).
        void RecordBuildStep(BuildDomain d, string key, string before, string after, int by)
        {
            if (!IsHost || before == after)
                return;
            buildRedo.Clear();
            int last = buildUndo.Count - 1;
            if (last >= 0 && buildUndo[last].D == d && buildUndo[last].Key == key && buildUndo[last].By == by && buildStepAge < 1.5f)
            {
                var s = buildUndo[last];
                s.After = after;  // (the same player on the same thing within a moment: one step, back to before all of it)
                buildUndo[last] = s;
            }
            else
                buildUndo.Add(new BuildStep { D = d, Key = key, Before = before, After = after, By = by });
            if (buildUndo.Count > BuildUndoMost)
                buildUndo.RemoveAt(0);
            buildStepAge = 0f;
        }

        float buildStepAge;

        /// Any machine: TEAM UNDO (false) or TEAM REDO (true). A guest asks the host.
        public void BuildTeamUndo(bool redo)
        {
            if (!CellEdOn || !Running)
                return;
            if (IsHost)
            {
                HostBuildUndo(redo);
                return;
            }
            var w = Proto.Begin(Msg.BuildUndo);
            w.Write(redo);
            session.SendToHost(Proto.End(w));
        }

        public void OnBuildUndo(int peer, BinaryReader r) => HostBuildUndo(r.ReadBoolean());

        /// Host: the last edit (by anyone) put back to before it, or the last undone one made again; everyone gets it as an edit.
        void HostBuildUndo(bool redo)
        {
            var from = redo ? buildRedo : buildUndo;
            if (from.Count == 0 || !CellEdOn)
                return;
            var s = from[from.Count - 1];
            from.RemoveAt(from.Count - 1);
            (redo ? buildUndo : buildRedo).Add(s);
            string line = redo ? s.After : s.Before;
            var cellsBefore = CellLayouts.All;
            if (BuildSync.Apply(s.D, s.Key, line))
            {
                BuildCellsBefore = cellsBefore;
                if (buildSeen != null)
                {
                    if (string.IsNullOrEmpty(line)) buildSeen[(int)s.D].Remove(s.Key);
                    else if (BuildSync.Snapshot(s.D).TryGetValue(s.Key, out string now)) buildSeen[(int)s.D][s.Key] = now;
                }
                BuildEditIn?.Invoke(s.D, s.Key);  // (the host's own working copy of it goes too)
                BuildMapChanged();
            }
            buildStepAge = 99f;
            var w = Proto.Begin(Msg.BuildEdit);
            w.Write(-1); w.Write((byte)s.D); w.Write(s.Key); w.Write(line ?? ""); w.Write(0);  // (player -1: everyone applies it)
            session.Broadcast(Proto.End(w));
            DoLog("build: team " + (redo ? "redo" : "undo") + " of " + s.D + " " + s.Key);
        }

        /// The cells or rooms changed: the canvas's rooms are built again from them (each machine its own). The host tells everyone
        /// when a room fell off the canvas (its catalog entry gone), so a guest drops it too and an UNDO that brings the entry back
        /// can't show the room on one machine only.
        void BuildMapChanged()
        {
            CellLayouts.ForgetTurned();
            int rooms = CellEdEntries.Count;
            BuildCellEdMap();
            if (IsHost && CellEdEntries.Count != rooms)
                BroadcastExpansion();
        }
    }
}
