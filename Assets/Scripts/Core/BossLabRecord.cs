using System;
using System.Collections.Generic;

namespace Arena
{
    /// One moment of a Boss Lab fight for the graphs: the boss's health and each seat's health, boss damage so far and danger.
    public struct LabSample
    {
        public float T, BossHp;
        public float[] Hp, Dmg, Danger;  // by seat
    }

    /// A spot on the heatmaps: where a seat stood, was hit (Amount, Source) or went down.
    public struct LabMark
    {
        public int Seat;
        public V2 Pos;
        public float T, Amount;
        public string Source;
    }

    /// Everything one Boss Lab fight recorded (BossLab.RecordStep, OnDamage).
    public class LabRecord
    {
        public const float Every = 0.25f;  // seconds between samples
        public readonly List<LabSample> Samples = new List<LabSample>();
        public readonly List<LabMark> Spots = new List<LabMark>();
        public readonly List<LabMark> Hits = new List<LabMark>();
        public readonly List<LabMark> Downs = new List<LabMark>();

        public void Clear()
        {
            Samples.Clear();
            Spots.Clear();
            Hits.Clear();
            Downs.Clear();
        }

        /// A seat's damage to the boss a second, over the `window` seconds up to sample i.
        public float Dps(int i, int seat, float window = 5f)
        {
            if (i <= 0 || i >= Samples.Count)
                return 0f;
            var now = Samples[i];
            int j = i;
            while (j > 0 && now.T - Samples[j - 1].T <= window)
                j--;
            var then = Samples[j];
            float dt = now.T - then.T;
            if (dt <= 0f || seat >= now.Dmg.Length || seat >= then.Dmg.Length)
                return 0f;
            return Math.Max(0f, now.Dmg[seat] - then.Dmg[seat]) / dt;
        }
    }

    /// Fights played back to back (the lab's RUN xN): outcomes, times and every fight's marks summed for the heatmaps.
    public class LabBatch
    {
        public const int MaxMarks = 60000;  // per list: enough for dozens of 5-minute fights
        public int Runs, Won, Lost, TimedOut, Downs;
        public float TimeSum, HpLeftSum;
        public readonly List<LabMark> Spots = new List<LabMark>();
        public readonly List<LabMark> Hits = new List<LabMark>();
        public readonly List<LabMark> DownSpots = new List<LabMark>();
        public readonly Dictionary<string, float> TakenFrom = new Dictionary<string, float>();

        public void Clear()
        {
            Runs = Won = Lost = TimedOut = Downs = 0;
            TimeSum = HpLeftSum = 0f;
            Spots.Clear();
            Hits.Clear();
            DownSpots.Clear();
            TakenFrom.Clear();
        }

        /// Count a finished fight in.
        public void Add(BossLab lab)
        {
            Runs++;
            if (lab.Outcome == LabOutcome.Won) Won++;
            else if (lab.Outcome == LabOutcome.Lost) Lost++;
            else TimedOut++;
            TimeSum += lab.FightTime;
            HpLeftSum += lab.BossHpFrac;
            Downs += lab.Record.Downs.Count;
            AddCapped(Spots, lab.Record.Spots);
            AddCapped(Hits, lab.Record.Hits);
            AddCapped(DownSpots, lab.Record.Downs);
            foreach (var st in lab.Stats.Values)
                foreach (var kv in st.TakenFrom)
                {
                    float had;
                    TakenFrom.TryGetValue(kv.Key, out had);
                    TakenFrom[kv.Key] = had + kv.Value;
                }
        }

        static void AddCapped(List<LabMark> to, List<LabMark> from)
        {
            int room = MaxMarks - to.Count;
            if (room <= 0)
                return;
            if (from.Count <= room)
                to.AddRange(from);
            else
                to.AddRange(from.GetRange(0, room));
        }

        public float WinRate => Runs > 0 ? (float)Won / Runs : 0f;
    }

    /// A heatmap: marks summed into square cells of the world.
    public static class LabHeat
    {
        public const float Cell = 40f;  // world pixels a side

        public static long Key(int cx, int cy) => ((long)cx << 32) | (uint)cy;
        public static int KeyX(long k) => (int)(k >> 32);
        public static int KeyY(long k) => (int)(k & 0xffffffffL);

        /// The cells' totals (each mark counts its Amount, or 1 with `count`), only `seat`'s marks unless it's -1. max: the hottest cell.
        public static Dictionary<long, float> Cells(List<LabMark> marks, int seat, bool count, out float max)
        {
            var cells = new Dictionary<long, float>();
            max = 0f;
            foreach (var m in marks)
            {
                if (seat >= 0 && m.Seat != seat)
                    continue;
                long k = Key((int)Math.Floor(m.Pos.X / Cell), (int)Math.Floor(m.Pos.Y / Cell));
                float had;
                cells.TryGetValue(k, out had);
                had += count ? 1f : m.Amount;
                cells[k] = had;
                if (had > max)
                    max = had;
            }
            return cells;
        }
    }
}
