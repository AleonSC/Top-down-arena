using System;
using System.Collections.Generic;

namespace Arena
{
    /// How well a player fought one boss (Docs/SkillRewards.md), worst to best. New values go at the end.
    public enum BossGrade : byte { None, C, B, A, S, Flawless }

    public partial class Player
    {
        public float FightTaken;      // host: health lost since the wave began, as a share of max health
        public bool FightDowned;      // host: went down since the wave began
        public BossGrade WaveGrade;   // host: the grade for the boss that fell this wave (None: no boss)
    }

    public partial class RunStats
    {
        public readonly List<BossGrade> Grades = new List<BossGrade>();  // one a boss beaten, in order
    }

    /// Boss grades: when a boss falls, each player is graded on the health they lost in the fight, as a share of their max:
    /// none at all is Flawless, up to GradeS an S, GradeA an A, GradeB a B, more a C. Going down caps it at a B. The grade shows on the
    /// BOSS CLEARED card and the results, the best one per boss is kept in the profile, and each is worth rank XP (Rank.GradeXp).
    /// Like Flow, it never makes you stronger.
    public partial class Game
    {
        public const float GradeS = 0.25f, GradeA = 0.75f, GradeB = 1.5f;

        public static BossGrade GradeFor(float taken, bool downed) => taken <= 0f && !downed ? BossGrade.Flawless
            : taken <= GradeS && !downed ? BossGrade.S : taken <= GradeA && !downed ? BossGrade.A : taken <= GradeB ? BossGrade.B : BossGrade.C;

        public static string GradeName(BossGrade g) => g == BossGrade.None ? "" : g == BossGrade.Flawless ? "Flawless" : g.ToString();

        /// Host, from Damage: health lost to a hit (`tick`: a burn's or a pool's tick, which counts for the grade but leaves Flow alone).
        static void NoteFightHit(Player p, float lost, bool tick)
        {
            if (lost <= 0f)
                return;
            p.FightTaken += lost / Math.Max(1f, p.MaxHp);
            if (!tick)
                p.Flow *= FlowHitKeep;  // Flow.cs
        }

        /// Host: a new wave: everyone starts it clean.
        void ResetFight()
        {
            foreach (var p in Players.Values)
            {
                p.FightTaken = 0f;
                p.FightDowned = p.Downed;
                p.WaveGrade = BossGrade.None;
            }
        }

        /// Host: the boss is down: everyone's grade for it.
        void GradeBoss()
        {
            foreach (var p in Players.Values)
            {
                p.WaveGrade = GradeFor(p.FightTaken, p.FightDowned);
                p.Run.Grades.Add(p.WaveGrade);
                p.FightTaken = 0f;  // (a mode with more than one boss a wave: the next starts clean)
                p.FightDowned = p.Downed;
            }
        }
    }
}
