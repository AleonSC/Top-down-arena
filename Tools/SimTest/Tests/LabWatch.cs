using System;
using System.Linq;
using Arena;

// The Unity Boss Lab's core (Docs/BossLabWatch.md): watching any seat, taking a seat over and handing it back, the bots'
// debug record, and the samples and marks behind the graphs and heatmaps.
static partial class Program
{
    static void LabWatchTest(float dt)
    {
        var lab = new BossLab { Wave = 10, Skill = BotSkill.Good, PlayerCount = 2, Seed = 11, Quick = true, QuickBoss = EnemyType.Warden, BotDebug = true };
        lab.Seats[0].Role = Role.Tank;
        lab.Seats[1].Role = Role.Dps;
        var host = new Session();
        lab.Start(host, nextPort++);
        Check(lab.SeatCount == 2 && lab.SessionOf(0) == host && lab.SessionOf(1) != null && lab.SessionOf(2) == null, "Boss Lab: a seat's session by its number, the host first");

        // The view is on seat 2 (a client): the caller steps it with "your" input, the lab steps the rest.
        var focus = lab.SessionOf(1);
        Action<PlayerInput> frame = input =>
        {
            focus.Poll();
            focus.Game.FixedStep(dt, input);
            lab.StepOthers(focus, dt);
            focus.Game.Update(dt);
            lab.UpdateOthers(focus, dt);
            lab.Watch(dt);
        };
        for (int i = 0; i < 60 * 20 && lab.FightTime < 12f && lab.Outcome == LabOutcome.Running; i++)
        {
            frame(new PlayerInput());
            Nap(1);
        }
        Check(lab.FightTime > 5f, "Boss Lab: the fight starts straight at the boss (" + lab.FightTime.ToString("0.0") + " s fought)");
        Check(lab.SeatOf(host.MyId) == 0 && lab.SeatOf(focus.MyId) == 1 && lab.SeatOf(99) == -1, "Boss Lab: a player's seat from its id");

        // The graphs' samples and the heatmaps' marks.
        var rec = lab.Record;
        int want = (int)(lab.FightTime / LabRecord.Every);
        Check(Math.Abs(rec.Samples.Count - want) <= 2, "Boss Lab: a sample every " + LabRecord.Every + " s (" + rec.Samples.Count + " for " + want + ")");
        Check(rec.Samples.All(s => s.Hp.Length == 2 && s.BossHp >= 0f && s.BossHp <= 1f), "Boss Lab: each sample has every seat's health and the boss's");
        Check(rec.Samples.Last().BossHp < 1f, "Boss Lab: the bots hurt the boss (" + (rec.Samples.Last().BossHp * 100f).ToString("0") + "% left)");
        Check(rec.Spots.Count > 0 && rec.Spots.Any(m => m.Seat == 0) && rec.Spots.Any(m => m.Seat == 1), "Boss Lab: where each seat stood is marked");
        Check(Enumerable.Range(1, rec.Samples.Count - 1).All(i => rec.Dps(i, 0) >= 0f) && Enumerable.Range(1, rec.Samples.Count - 1).Any(i => rec.Dps(i, 0) + rec.Dps(i, 1) > 0f), "Boss Lab: a seat's DPS from the samples");
        float max;
        var cells = LabHeat.Cells(rec.Spots, -1, true, out max);
        Check(max >= 1f && Math.Abs(cells.Values.Sum() - rec.Spots.Count) < 0.01f, "Boss Lab: the heatmap's cells add up to its marks");
        var one = LabHeat.Cells(rec.Spots, 1, true, out max);
        Check(Math.Abs(one.Values.Sum() - rec.Spots.Count(m => m.Seat == 1)) < 0.01f, "Boss Lab: a heatmap for one seat");
        long k = LabHeat.Key(-3, 7);
        Check(LabHeat.KeyX(k) == -3 && LabHeat.KeyY(k) == 7, "Boss Lab: a heatmap cell's key holds negative cells");

        // The bots' debug record.
        var dbg = focus.Game.BotDbg;
        Check(dbg.Valid && dbg.Doing.Length > 0 && dbg.Best >= 0 && dbg.Best <= 8, "Boss Lab: a bot's debug record says what it's doing (" + dbg.Doing + ")");
        Check(host.Game.BotDbg.Valid, "Boss Lab: every seat's bot keeps its debug record");

        // Take seat 2 over, then hand it back.
        lab.SetHuman(1, true);
        Check(lab.IsHuman(1) && !focus.Game.Bot && focus.Game.BotLevel == BotSkill.Off && !lab.IsHuman(0), "Boss Lab: taking a seat over turns its bot off");
        dbg.Valid = false;
        for (int i = 0; i < 60; i++)
            frame(new PlayerInput());
        Check(!dbg.Valid, "Boss Lab: a seat you play has no bot thinking for it");
        lab.SetHuman(1, false);
        for (int i = 0; i < 60; i++)
            frame(new PlayerInput());
        Check(!lab.IsHuman(1) && focus.Game.BotLevel == BotSkill.Good && dbg.Valid, "Boss Lab: handing a seat back wakes its bot");

        lab.SetBotDebug(false);
        Check(!host.Game.BotDebugOn && !focus.Game.BotDebugOn, "Boss Lab: the debug record switches off for every seat");

        // A batch counts the fight in.
        var batch = new LabBatch();
        batch.Add(lab);
        Check(batch.Runs == 1 && batch.Spots.Count == rec.Spots.Count && batch.Hits.Count == rec.Hits.Count, "Boss Lab: a batch sums its fights' marks");
        lab.Stop();
        Check(!lab.Active && !host.Game.BotDebugOn, "Boss Lab: stopping leaves the host as it was");
    }
}
