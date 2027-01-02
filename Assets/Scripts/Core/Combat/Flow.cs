using System;
using System.IO;

namespace Arena
{
    public partial class Player
    {
        public float Flow;           // 0 to Game.FlowMax: how well they're playing right now (host; replicated)
        public float FlowSeen;       // drawing: the bar easing towards Flow (Game/SkillLook.cs)
    }

    public partial class RunStats
    {
        public int PerfectDodges, PerfectParries, Counters;
        public float FlowSum, FlowTime;       // Flow x seconds fought, and the seconds
        /// The run's average Flow, 0 to 1.
        public float FlowShare => FlowTime > 0f ? Math.Max(0f, Math.Min(1f, FlowSum / FlowTime / Game.FlowMax)) : 0f;
    }

    /// Flow (Docs/SkillRewards.md): one meter a player, 0 to 100, that playing well fills and getting hit halves. It multiplies the
    /// score of your kills, up to x4, and its average over the run adds up to half your wave XP again (Rank.cs). It never makes you
    /// stronger: that's what the timing payoffs in the fight are for (PerfectDodge.cs, CounterHits.cs).
    /// Fills: a graze, a kill (more for an elite, much more for a boss), a counter hit, a perfect dodge or parry. Halves on a hit
    /// that costs health (not the ticks of a burn or a pool); empty when you go down. It doesn't drain with time.
    /// The host keeps it; the snapshot carries it as a byte.
    public partial class Game
    {
        public const float FlowMax = 100f, FlowTop = 4f;
        public const float FlowGraze = 1f, FlowKill = 0.5f, FlowElite = 4f, FlowBoss = 20f, FlowCounter = 4f, FlowPerfect = 6f, FlowHitKeep = 0.5f;

        /// What a player's Flow multiplies their score by: x1 empty, x4 full.
        public static float FlowMult(Player p) => p == null ? 1f : 1f + (FlowTop - 1f) * MathX.Clamp01(p.Flow / FlowMax);

        /// Host.
        static void AddFlow(Player p, float gain)
        {
            if (!p.Downed)
                p.Flow = Math.Min(FlowMax, p.Flow + gain);
        }

        /// Host: a kill's share, after its score has counted (EnemyDied).
        static void FlowKilled(Player killer, Enemy e)
        {
            if (killer != null && e.Def.Xp > 0)
                AddFlow(killer, e.Def.IsBoss ? FlowBoss : e.Elite ? FlowElite : FlowKill);
        }

        /// Host, each step.
        void TickFlow(Player p, float dt)
        {
            p.DodgeWinT = Math.Max(0f, p.DodgeWinT - dt);  // PerfectDodge.cs
            if (p.Downed)
                p.Flow = 0f;
            if (!Battle || Enemies.Count == 0)
                return;
            p.Run.FlowSum += p.Flow * dt;
            p.Run.FlowTime += dt;
        }

        /// The run stats' share (RunStats.cs): the timing counts, the average Flow's parts and the boss grades.
        static void WriteSkill(BinaryWriter w, RunStats s)
        {
            w.Write(s.PerfectDodges);
            w.Write(s.PerfectParries);
            w.Write(s.Counters);
            w.Write(s.FlowSum);
            w.Write(s.FlowTime);
            int n = Math.Min(255, s.Grades.Count);
            w.Write((byte)n);
            for (int i = s.Grades.Count - n; i < s.Grades.Count; i++)
                w.Write((byte)s.Grades[i]);
        }

        static void ReadSkill(BinaryReader r, RunStats s)
        {
            s.PerfectDodges = r.ReadInt32();
            s.PerfectParries = r.ReadInt32();
            s.Counters = r.ReadInt32();
            s.FlowSum = r.ReadSingle();
            s.FlowTime = r.ReadSingle();
            int n = r.ReadByte();
            for (int i = 0; i < n; i++)
                s.Grades.Add((BossGrade)r.ReadByte());
        }

        /// Snapshot (GameNet.cs SyncPlayer).
        static void SyncFlow(NetSync s, Player p)
        {
            byte flow = (byte)Math.Round(Math.Max(0f, Math.Min(FlowMax, p.Flow)));
            s.Byte(ref flow);
            if (s.Reading)
                p.Flow = flow;
        }
    }
}
