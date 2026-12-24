using System;
using System.Collections.Generic;
using System.IO;

namespace Arena
{
    /// What a player earned on the wave just cleared (shown as tags in the between-waves box).
    [Flags]
    public enum WaveAward : byte { None = 0, Untouched = 1, MostDamage = 2, MostKills = 4, MostHealing = 8, Reviver = 16 }

    public class WaveLine
    {
        public int Id, Kills;
        public float Damage, Taken, Healing;
        public WaveAward Awards;
        public BossGrade Grade;  // the grade for the boss that fell this wave (BossGrades.cs)
        public int Elites, Vectors, Levels;  // elite kills, vectors earned (the clear's own included), levels gained
        public readonly float[] Dealt = new float[4];  // damage dealt by DealtSrc (weapon, abilities, minions, other)
        public readonly List<KeyValuePair<string, float>> HurtBy = new List<KeyValuePair<string, float>>();  // what hurt them most, most first (HurtKept at most)
        public const int HurtKept = 3;
    }

    /// One enemy type the squad killed on the wave, and how many.
    public struct WaveKill
    {
        public EnemyType Type;
        public int Count;
    }

    /// How the wave just cleared went: the host works it out when the last enemy dies and sends it to everyone.
    public class WaveSummary
    {
        public int Wave, ScoreGain;
        public float ClearTime;
        public int Chests;  // chests opened on the wave
        public readonly List<WaveLine> Lines = new List<WaveLine>();
        public readonly List<WaveKill> Kinds = new List<WaveKill>();  // the squad's kills by enemy type, most first (MaxKinds at most)
        public const int MaxKinds = 24;
        public WaveLine For(int id) => Lines.Find(l => l.Id == id);
    }

    /// A player's status chip in the break (the wave box's rows, Docs/RoundFlow.md step 2): None while they're on the wave box.
    /// New values go at the end.
    public enum BreakStatus : byte { None, Picking, Building, Shopping, Looting, Ready }

    /// The between-waves "ready" system. Each player presses Ready (or turns on Auto-ready, which is remembered between runs).
    /// The break's countdown only runs once everyone is ready: if everyone is on auto-ready it is the usual countdown
    /// (so a solo player with auto-ready keeps today's pace), otherwise it is a short one (ReadyCountdown) after the last
    /// Ready. In co-op, once anyone is ready the rest have CoopBreakLimit before the wave starts anyway (with nobody ready
    /// the wave waits). The clock holds while anyone not yet ready has the build map open (up to BuildHoldMax a break). The host keeps the flags (Player.Ready, Player.AutoReady) and sends
    /// them with Msg.WaveReady; the wave's numbers and awards go out once, with Msg.WaveSummary.
    public partial class Game
    {
        public const float ReadyCountdown = 5f;  // seconds between the last Ready and the next wave
        public const float AutoReadyCountdown = 10f;  // the break's clock when everyone is on Auto-ready

        int clockKind;  // host: which clock runs this break (0 none, 1 everyone auto-ready, 2 everyone ready, 3 the co-op clock)

        /// Switching to clock `kind`: a fresh clock starts at `full`; one already running only gets shorter.
        void StartClock(ref float timer, int kind, float full)
        {
            if (clockKind == kind)
                return;
            timer = clockKind == 0 ? full : Math.Min(timer, full);
            clockKind = kind;
        }
        public const float CoopBreakLimit = 25f;  // in co-op, once anyone is ready, the slowest have this long (Nov 30 gameplay audit)

        public const float BuildHoldMax = 45f;  // the most the break's clock holds for builders in one break

        bool coopClock;  // host: the co-op break clock has started this break
        float buildHeld;  // host: how long the clock has held for builders this break

        /// Someone not yet ready has the build map open: the break's clock holds for them (up to BuildHoldMax a break). Every game can
        /// tell from the status chips; the cap is the host's.
        public bool AnyoneBuilding()
        {
            foreach (var p in Players.Values)
                if (p.Break == BreakStatus.Building)
                    return true;
            return false;
        }

        /// The time the break's clock runs this tick: none while someone builds (until the hold's cap).
        float ClockRun(float dt)
        {
            if (!AnyoneBuilding() || buildHeld >= BuildHoldMax)
                return dt;
            buildHeld += dt;
            return 0f;
        }

        /// Someone's ready but not everyone, with others to wait for: the co-op break clock runs (every game can tell).
        public bool CoopClockOn
        {
            get
            {
                if (Players.Count < 2 || AllReady())
                    return false;
                foreach (var p in Players.Values)
                    if (p.Ready || p.AutoReady)
                        return true;
                return false;
            }
        }

        public WaveSummary WaveReport;  // the wave just cleared (this one's numbers; null before the first clear)

        readonly Dictionary<int, RunStats> waveBase = new Dictionary<int, RunStats>();  // host: each player's tallies when the wave began
        readonly Dictionary<int, int> waveLevel = new Dictionary<int, int>();
        readonly Dictionary<int, float[]> waveDealt = new Dictionary<int, float[]>();  // host: each player's damage by source when the wave began
        readonly Dictionary<int, Dictionary<string, float>> waveTaken = new Dictionary<int, Dictionary<string, float>>();  // and their damage taken by source  // host: each player's level when the wave began
        readonly Dictionary<EnemyType, int> waveKills = new Dictionary<EnemyType, int>();  // host: the squad's kills by type this wave (RunBreakdown.cs NoteKill)
        int waveChests;  // host: chests opened this wave (Props.cs OpenChest)
        float waveStartTime;
        int waveStartScore;

        /// Everyone's ready (pressed it, or on auto-ready).
        public bool AllReady()
        {
            foreach (var p in Players.Values)
                if (!p.Ready && !p.AutoReady)
                    return false;
            return true;
        }

        /// Everyone pressed Ready this break (auto-ready doesn't count): a Data Gate nobody went into closes (Challenges.cs).
        bool AllPressedReady()
        {
            foreach (var p in Players.Values)
                if (!p.Ready)
                    return false;
            return true;
        }

        public bool AllAutoReady()
        {
            foreach (var p in Players.Values)
                if (!p.AutoReady)
                    return false;
            return true;
        }

        /// The break's countdown runs when nothing else holds it and everyone is ready.
        bool TickReadyTimer(ref float timer, float dt)
        {
            if (!ModeRules.Extras || WaveReport == null || WaveReport.Wave != Wave)
            {
                timer -= dt;  // the opening countdown and a dev jump: no ready-up
                return true;
            }
            if (AllAutoReady())
            {
                StartClock(ref timer, 1, AutoReadyCountdown);
                timer -= ClockRun(dt);
                return true;
            }
            if (AllReady())
            {
                StartClock(ref timer, 2, ReadyCountdown);
                timer -= ClockRun(dt);
                return true;
            }
            if (CoopClockOn)  // someone's ready: the rest have CoopBreakLimit, then the wave starts anyway
            {
                if (!coopClock)
                {
                    coopClock = true;
                    timer = CoopBreakLimit;
                }
                clockKind = 3;
                timer -= ClockRun(dt);
                return true;
            }
            clockKind = 0;  // (nobody ready: the next clock starts from its full length)
            return false;
        }

        // --- The wave's numbers and awards (host) ----------------------------------

        /// Called as a wave begins: remembers where everyone's tallies stood.
        void MarkWaveStart()
        {
            waveBase.Clear();
            foreach (var p in Players.Values)
            {
                var b = new RunStats();
                b.DamageDealt = p.Run.DamageDealt; b.DamageTaken = p.Run.DamageTaken; b.HealingDone = p.Run.HealingDone;
                b.Kills = p.Run.Kills; b.Revives = p.Run.Revives;
                b.EliteKills = p.Run.EliteKills; b.VectorsGot = p.Run.VectorsGot;
                waveBase[p.Id] = b;
                waveLevel[p.Id] = p.Level;
                waveDealt[p.Id] = (float[])p.Run.Br.Dealt.Clone();
                waveTaken[p.Id] = new Dictionary<string, float>(p.Run.Br.Taken);
            }
            waveKills.Clear();
            waveChests = 0;
            waveStartTime = RunTime;
            waveStartScore = Score;
        }

        /// Called when a wave is cleared: works out the summary and awards, and sends it.
        void SummariseWave()
        {
            var s = new WaveSummary { Wave = Wave, ClearTime = Math.Max(0f, RunTime - waveStartTime), ScoreGain = Math.Max(0, Score - waveStartScore) };
            foreach (var p in Players.Values)
            {
                RunStats b;
                if (!waveBase.TryGetValue(p.Id, out b))
                    b = new RunStats();
                s.Lines.Add(new WaveLine
                {
                    Id = p.Id,
                    Kills = Math.Max(0, p.Run.Kills - b.Kills),
                    Damage = Math.Max(0f, p.Run.DamageDealt - b.DamageDealt),
                    Taken = Math.Max(0f, p.Run.DamageTaken - b.DamageTaken),
                    Healing = Math.Max(0f, p.Run.HealingDone - b.HealingDone),
                    Awards = p.Run.Revives > b.Revives ? WaveAward.Reviver : WaveAward.None,
                    Grade = p.WaveGrade,
                    Elites = Math.Max(0, p.Run.EliteKills - b.EliteKills),
                    Levels = waveLevel.TryGetValue(p.Id, out int lv) ? Math.Max(0, p.Level - lv) : 0,
                });
            }
            foreach (var l in s.Lines)
                WaveBreakdown(l);
            s.Chests = waveChests;
            foreach (var kv in waveKills)
                s.Kinds.Add(new WaveKill { Type = kv.Key, Count = kv.Value });
            s.Kinds.Sort((a, b) => a.Count != b.Count ? b.Count.CompareTo(a.Count) : a.Type.CompareTo(b.Type));
            if (s.Kinds.Count > WaveSummary.MaxKinds)
                s.Kinds.RemoveRange(WaveSummary.MaxKinds, s.Kinds.Count - WaveSummary.MaxKinds);
            GiveAwards(s);
            WaveReport = s;
        }

        /// A line's damage by source and what hurt them most, this wave's only.
        void WaveBreakdown(WaveLine l)
        {
            Player p;
            if (!Players.TryGetValue(l.Id, out p))
                return;
            float[] d0;
            waveDealt.TryGetValue(l.Id, out d0);
            for (int i = 0; i < l.Dealt.Length; i++)
                l.Dealt[i] = Math.Max(0f, p.Run.Br.Dealt[i] - (d0 != null ? d0[i] : 0f));
            Dictionary<string, float> t0;
            waveTaken.TryGetValue(l.Id, out t0);
            foreach (var kv in p.Run.Br.Taken)
            {
                float had = 0f;
                if (t0 != null)
                    t0.TryGetValue(kv.Key, out had);
                if (kv.Value - had >= 1f)
                    l.HurtBy.Add(new KeyValuePair<string, float>(kv.Key, kv.Value - had));
            }
            l.HurtBy.Sort((a, b) => b.Value != a.Value ? b.Value.CompareTo(a.Value) : string.CompareOrdinal(a.Key, b.Key));
            if (l.HurtBy.Count > WaveLine.HurtKept)
                l.HurtBy.RemoveRange(WaveLine.HurtKept, l.HurtBy.Count - WaveLine.HurtKept);
        }

        /// Called at the end of the clear, once the clear's own vectors are in: each player's vectors earned, then the summary goes out.
        void SendWaveSummary()
        {
            var s = WaveReport;
            if (s == null || s.Wave != Wave)
                return;
            foreach (var l in s.Lines)
            {
                Player p;
                RunStats b;
                if (Players.TryGetValue(l.Id, out p) && waveBase.TryGetValue(l.Id, out b))
                    l.Vectors = Math.Max(0, p.Run.VectorsGot - b.VectorsGot);
            }
            var w = Proto.Begin(Msg.WaveSummary);
            w.Write(s.Wave);
            w.Write(s.ClearTime);
            w.Write(s.ScoreGain);
            w.Write((byte)s.Lines.Count);
            foreach (var l in s.Lines)
            {
                w.Write(l.Id);
                w.Write(l.Kills);
                w.Write(l.Damage);
                w.Write(l.Taken);
                w.Write((byte)l.Awards);
                w.Write((byte)l.Grade);
                w.Write((ushort)Math.Min(ushort.MaxValue, l.Elites));
                w.Write((ushort)Math.Min(ushort.MaxValue, l.Vectors));
                w.Write((byte)Math.Min(255, l.Levels));
                foreach (float d in l.Dealt)
                    w.Write(d);
                w.Write((byte)l.HurtBy.Count);
                foreach (var h in l.HurtBy)
                {
                    w.Write(h.Key ?? "");
                    w.Write(h.Value);
                }
            }
            w.Write((byte)Math.Min(255, s.Chests));
            w.Write((byte)s.Kinds.Count);
            foreach (var k in s.Kinds)
            {
                w.Write((byte)k.Type);
                w.Write((ushort)Math.Min(ushort.MaxValue, k.Count));
            }
            session.Broadcast(Proto.End(w));
        }

        /// Untouched (took no damage) and Reviver go to anyone who earned them; the Most-awards only count in a party,
        /// and only for a single leader with something to show.
        static void GiveAwards(WaveSummary s)
        {
            foreach (var l in s.Lines)
                if (l.Taken <= 0.5f)
                    l.Awards |= WaveAward.Untouched;
            if (s.Lines.Count < 2)
                return;
            Lead(s, l => l.Damage, WaveAward.MostDamage);
            Lead(s, l => l.Kills, WaveAward.MostKills);
            Lead(s, l => l.Healing, WaveAward.MostHealing);
        }

        static void Lead(WaveSummary s, Func<WaveLine, float> value, WaveAward award)
        {
            WaveLine best = null;
            bool tie = false;
            foreach (var l in s.Lines)
            {
                if (best == null || value(l) > value(best)) { best = l; tie = false; }
                else if (Math.Abs(value(l) - value(best)) < 0.01f) tie = true;
            }
            if (best != null && !tie && value(best) > 0.5f)
                best.Awards |= award;
        }

        void ReadWaveSummary(BinaryReader r)
        {
            var s = new WaveSummary { Wave = r.ReadInt32(), ClearTime = r.ReadSingle(), ScoreGain = r.ReadInt32() };
            int n = r.ReadByte();
            for (int i = 0; i < n; i++)
            {
                var l = new WaveLine { Id = r.ReadInt32(), Kills = r.ReadInt32(), Damage = r.ReadSingle(), Taken = r.ReadSingle(), Awards = (WaveAward)r.ReadByte(), Grade = (BossGrade)r.ReadByte(),
                    Elites = r.ReadUInt16(), Vectors = r.ReadUInt16(), Levels = r.ReadByte() };
                for (int j = 0; j < l.Dealt.Length; j++)
                    l.Dealt[j] = r.ReadSingle();
                int h = r.ReadByte();
                for (int j = 0; j < h; j++)
                    l.HurtBy.Add(new KeyValuePair<string, float>(r.ReadString(), r.ReadSingle()));
                s.Lines.Add(l);
            }
            s.Chests = r.ReadByte();
            int k = r.ReadByte();
            for (int i = 0; i < k; i++)
                s.Kinds.Add(new WaveKill { Type = (EnemyType)r.ReadByte(), Count = r.ReadUInt16() });
            WaveReport = s;
        }

        // --- Ready and Auto-ready ------------------------------------------------

        /// This player's own button (kind 0: Ready on or off; kind 1: Auto-ready on or off).
        public void SetMyReady(bool ready) => SendReady(0, ready);
        public void SetMyAutoReady(bool auto) => SendReady(1, auto);

        // What a player's screen shows in the break (kind 2 of Msg.WaveReady): the wave box, the build window, the shop, or out in the arena.
        public const byte BreakUiBox = 0, BreakUiBuild = 1, BreakUiShop = 2, BreakUiOut = 3;
        byte myBreakUiSent = 255;
        Player myBreakUiFor;  // who it was sent for: a new run or a Practice restart makes a new Player (BreakUi back to Box), so send again

        /// The app, each frame in the break: tells the host what this screen shows (sent only when it changes).
        public void SetMyBreakUi(byte ui)
        {
            if (Me == null || ui == myBreakUiSent && Me == myBreakUiFor)
                return;
            myBreakUiSent = ui;
            myBreakUiFor = Me;
            if (IsHost)
            {
                Me.BreakUi = ui;
                return;
            }
            var w = Proto.Begin(Msg.WaveReady);
            w.Write((byte)2);
            w.Write(ui);
            session.SendToHost(Proto.End(w));
        }

        /// Host: what this player is doing in the break. Picks come first (they hold the wave), then Ready, then what their screen shows.
        public BreakStatus StatusOf(Player p)
        {
            if (p.PendingPicks + p.PendingLegendary + p.PendingMods + p.PendingCards + p.PendingMilestones + p.PrizePicks > 0 || p.Offer != null)
                return BreakStatus.Picking;
            if (p.Ready || p.AutoReady)
                return BreakStatus.Ready;
            switch (p.BreakUi)
            {
                case BreakUiBuild: return BreakStatus.Building;
                case BreakUiShop: return BreakStatus.Shopping;
                case BreakUiOut: return BreakStatus.Looting;
                default: return BreakStatus.None;
            }
        }

        /// Host, each tick of the break: everyone's chip, sent with the ready flags when one changes.
        void TickBreakStatus()
        {
            if (!IsHost)
                return;
            bool changed = false;
            foreach (var p in Players.Values)
            {
                var st = StatusOf(p);
                if (st != p.Break)
                {
                    p.Break = st;
                    changed = true;
                }
            }
            if (changed)
                BroadcastReady();
        }

        void SendReady(byte kind, bool value)
        {
            if (Me == null)
                return;
            if (IsHost)
            {
                HostReady(MyId, kind, value);
                return;
            }
            var w = Proto.Begin(Msg.WaveReady);
            w.Write(kind);
            w.Write(value);
            session.SendToHost(Proto.End(w));
        }

        public void OnWaveReady(int peer, BinaryReader r)
        {
            byte kind = r.ReadByte();
            if (kind == 2)
            {
                byte ui = r.ReadByte();
                Player p;
                if (Players.TryGetValue(peer, out p) && ui <= BreakUiOut)
                    p.BreakUi = ui;  // (the chip follows on the next tick: TickBreakStatus)
                return;
            }
            HostReady(peer, kind, r.ReadBoolean());
        }

        void HostReady(int id, byte kind, bool value)
        {
            Player p;
            if (!Players.TryGetValue(id, out p))
                return;
            if (kind == 1)
            {
                if (p.AutoReady == value)
                    return;
                p.AutoReady = value;
                if (value)
                    p.Ready = false;  // (the switch covers it)
            }
            else
            {
                // Ready only means something during the break, and only once this player's own picks are done.
                if (State != MatchState.Intermission || p.AutoReady && !GateUp || p.PendingPicks + p.PendingLegendary + p.PendingMods + p.PendingCards + p.PendingMilestones + p.PrizePicks > 0)
                    return;
                if (p.Ready == value)
                    return;
                p.Ready = value;
            }
            BroadcastReady();
        }

        /// Everyone's flags, to everyone (when anything changes, and as each break begins).
        void BroadcastReady()
        {
            if (!IsHost)
                return;
            var w = Proto.Begin(Msg.WaveReady);
            w.Write((byte)Players.Count);
            foreach (var p in Players.Values)
            {
                w.Write(p.Id);
                w.Write(p.Ready);
                w.Write(p.AutoReady);
                w.Write((byte)p.Break);
            }
            session.Broadcast(Proto.End(w));
        }

        void ReadWaveReady(BinaryReader r)
        {
            int n = r.ReadByte();
            for (int i = 0; i < n; i++)
            {
                int id = r.ReadInt32();
                bool ready = r.ReadBoolean(), auto = r.ReadBoolean();
                var st = (BreakStatus)r.ReadByte();
                Player p;
                if (Players.TryGetValue(id, out p))
                {
                    p.Ready = ready;
                    p.AutoReady = auto;
                    p.Break = st;
                }
            }
        }

        /// A break begins: nobody is ready yet.
        void ClearReady()
        {
            foreach (var p in Players.Values)
                p.Ready = false;
            BroadcastReady();
        }
    }
}
