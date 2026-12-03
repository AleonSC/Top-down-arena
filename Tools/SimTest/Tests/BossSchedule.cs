using System;
using Arena;

// The boss schedules (Core/BossSchedule.cs, Docs/QuickPlay.md step 0): the Campaign's and a hunt's give the same
// answers as the every-fifth-wave formulas they replaced.
static partial class Program
{
    static readonly EnemyType[] OldCycle =
    {
        EnemyType.Warden, EnemyType.HiveQueen, EnemyType.ReaperOfDusk, EnemyType.Singularity, EnemyType.Colossus,
        EnemyType.Duelist, EnemyType.Lich, EnemyType.StormHerald, EnemyType.Devourer, EnemyType.Eclipse,
    };

    static void BossScheduleTest()
    {
        var c = BossSchedule.Campaign;
        bool same = c.Slotted && c.FirstBossWave == 5;
        for (int w = 0; w <= 120; w++)
        {
            same &= c.IsBossWave(w) == (w > 0 && w % 5 == 0);
            same &= c.BossAt(w) == OldCycle[(Math.Max(5, w) / 5 - 1) % OldCycle.Length];
            same &= c.NextBossWaveFrom(w) == Math.Max(5, (w + 4) / 5 * 5);
            same &= c.ApproachStep(w) == (w <= 0 ? 0 : Math.Min(4, (w - 1) % 5 + 1));
            same &= c.FinaleWave(w) == ((w - 1) % 5 == 4);
            same &= c.LastBossWave(w) == w - w % 5;
        }
        Check(same, "the Campaign's boss schedule matches the old every-fifth-wave formulas (waves 0-120)");

        var g = new Session().Game;
        Check(g.Bosses == BossSchedule.Campaign, "a run without a hunt uses the Campaign's schedule");
        g.Hunt = Hunts.Get(EnemyType.Warden);
        var h = g.Bosses;
        bool hunt = !h.Slotted && h.FirstBossWave == Hunts.Length;
        for (int w = 0; w <= Hunts.Length; w++)
        {
            hunt &= h.IsBossWave(w) == (w >= Hunts.Length) && h.BossAt(w) == EnemyType.Warden && h.NextBossWaveFrom(w) == Hunts.Length;
            hunt &= h.ApproachStep(w) == (w >= Hunts.Length ? 0 : Hunts.Step(w)) && h.FinaleWave(w) == Hunts.FinaleWave(w);
        }
        Check(hunt && g.Bosses == h, "a Boss Hunt's schedule: only its boss, on its last wave (and the same object each time)");

        // BossesBefore: the bosses fought before a wave, in the run's own cycle (Tiny Arena, floor plans, chest legendaries)
        bool before = true;
        for (int w = 1; w <= 60; w++)
            before &= c.BossesBefore(w) == (w - 1) / 5;
        var q = new QuickBosses(new[] { EnemyType.Warden, EnemyType.Lich });
        for (int w = 1; w <= 60; w++)
            before &= q.BossesBefore(w) == (w - 1) / QuickPlay.Length;
        before &= h.BossesBefore(1) == 0 && h.BossesBefore(Hunts.Length) == 0 && h.BossesBefore(Hunts.Length + 1) == 1;
        Check(before, "BossesBefore counts each schedule's own bosses (Campaign every 5, Quick Play every 10, a hunt's one)");

        // an old save name that is a current id again stays itself (Blood Boil was once renamed Arterial Spray)
        Check(OldNames.Ability("BloodBoil") == "BloodBoil" && OldNames.Ability("Nova") == "Starburst",
            "OldNames keeps a current ability id (BloodBoil) and still renames a retired one (Nova)");
    }
}
