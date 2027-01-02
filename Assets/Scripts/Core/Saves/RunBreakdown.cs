using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Arena
{
    /// Where a player's damage dealt came from (Docs/RecentRuns.md, Tier 2).
    public enum DealtSrc : byte { Weapon, Ability, Minion, Other }

    /// One ability press in the run, for the ability timeline.
    public struct CastMark
    {
        public float T;
        public AbilityId Id;
    }

    /// The Tier 2 breakdowns of a player's run (Docs/RecentRuns.md phase 2): damage dealt by source, kills by enemy type,
    /// damage taken by what dealt it, the ability timeline, and a coarse grid of where it was hurt (the heat map, phase 3).
    /// The host keeps them (Combat.cs, Abilities.cs) and sends them once, with the final tallies (Msg.RunStats); each
    /// profile saves them in the run's timeline file (RunTimeline.Breakdowns).
    public class RunBreakdown
    {
        public const int GridW = 12, GridH = 8, TakenKept = 8, CastsKept = 200;
        public readonly float[] Dealt = new float[4];                                     // by DealtSrc
        public readonly Dictionary<EnemyType, int> Kills = new Dictionary<EnemyType, int>();
        public readonly Dictionary<string, float> Taken = new Dictionary<string, float>(); // by what dealt it (Damage's source)
        public readonly List<CastMark> Casts = new List<CastMark>();
        public readonly float[] Grid = new float[GridW * GridH];                          // damage taken where it stood

        public float DealtTotal { get { float t = 0f; foreach (var d in Dealt) t += d; return t; } }

        /// The biggest sources of damage taken, biggest first, the rest summed as "Other" (at most TakenKept rows).
        public List<KeyValuePair<string, float>> TakenTop()
        {
            var all = new List<KeyValuePair<string, float>>(Taken);
            all.Sort((a, b) => b.Value.CompareTo(a.Value));
            if (all.Count <= TakenKept)
                return all;
            float rest = 0f;
            for (int i = TakenKept - 1; i < all.Count; i++)
                rest += all[i].Value;
            all.RemoveRange(TakenKept - 1, all.Count - (TakenKept - 1));
            all.Add(new KeyValuePair<string, float>("Other", rest));
            return all;
        }

        // --- The wire (the final Msg.RunStats only) ------------------------------------------------------------------

        public void Write(BinaryWriter w)
        {
            foreach (var d in Dealt)
                w.Write(d);
            w.Write((byte)Math.Min(255, Kills.Count));
            int k = 0;
            foreach (var kv in Kills)
            {
                if (k++ >= 255) break;
                w.Write((byte)kv.Key);
                w.Write(kv.Value);
            }
            var top = TakenTop();
            w.Write((byte)top.Count);
            foreach (var kv in top)
            {
                w.Write(kv.Key ?? "");
                w.Write(kv.Value);
            }
            int casts = Math.Min(CastsKept, Casts.Count);
            w.Write((short)casts);
            for (int i = Casts.Count - casts; i < Casts.Count; i++)
            {
                w.Write(Casts[i].T);
                w.Write((byte)Casts[i].Id);
            }
            foreach (var g in Grid)
                w.Write(g);
        }

        public static RunBreakdown Read(BinaryReader r)
        {
            var b = new RunBreakdown();
            for (int i = 0; i < b.Dealt.Length; i++)
                b.Dealt[i] = r.ReadSingle();
            int n = r.ReadByte();
            for (int i = 0; i < n; i++)
            {
                var t = (EnemyType)r.ReadByte();
                b.Kills[t] = r.ReadInt32();
            }
            n = r.ReadByte();
            for (int i = 0; i < n; i++)
            {
                string what = r.ReadString();
                b.Taken[what] = r.ReadSingle();
            }
            n = r.ReadInt16();
            for (int i = 0; i < n; i++)
                b.Casts.Add(new CastMark { T = r.ReadSingle(), Id = (AbilityId)r.ReadByte() });
            for (int i = 0; i < b.Grid.Length; i++)
                b.Grid[i] = r.ReadSingle();
            return b;
        }

        // --- The run file (RunTimeline text lines) ---------------------------------------------------------------------

        static string Tok(string s) => string.IsNullOrEmpty(s) ? "-" : s.Replace(' ', '_');
        static string UnTok(string s) => s == "-" ? "" : s.Replace('_', ' ');

        /// Its lines for player index `p` in a run file: "bd", "bk", "bt", "bc", "bg".
        public void AppendText(StringBuilder sb, int p)
        {
            sb.Append("bd ").Append(p);
            foreach (var d in Dealt) sb.Append(' ').Append(RunSave.F(d));
            sb.Append('\n');
            sb.Append("bk ").Append(p);
            foreach (var kv in Kills) sb.Append(' ').Append(kv.Key).Append(':').Append(kv.Value);
            sb.Append('\n');
            sb.Append("bt ").Append(p);
            foreach (var kv in TakenTop()) sb.Append(' ').Append(Tok(kv.Key).Replace(':', ';')).Append(':').Append(RunSave.F(kv.Value));
            sb.Append('\n');
            sb.Append("bc ").Append(p);
            foreach (var c in Casts) sb.Append(' ').Append(RunSave.F(c.T)).Append(':').Append(c.Id);  // (by name: AbilityId numbers shift as abilities are added)
            sb.Append('\n');
            sb.Append("bg ").Append(p);
            foreach (var g in Grid) sb.Append(' ').Append(RunSave.F(g));
            sb.Append('\n');
        }

        /// Reads one of those lines (its fields after the player index) into this breakdown.
        public void ReadLine(string key, string[] f)
        {
            switch (key)
            {
                case "bd":
                    for (int i = 0; i < Dealt.Length && i + 1 < f.Length; i++) Dealt[i] = RunSave.Fl(f[i + 1]);
                    break;
                case "bk":
                    for (int i = 1; i < f.Length; i++)
                    {
                        var kv = f[i].Split(':');
                        if (kv.Length == 2 && kv[0].Length > 0 && !char.IsDigit(kv[0][0]) && Enum.TryParse(OldNames.Enemy(kv[0]), out EnemyType t)) Kills[t] = RunSave.I(kv[1]);
                    }
                    break;
                case "bt":
                    for (int i = 1; i < f.Length; i++)
                    {
                        int c = f[i].LastIndexOf(':');
                        if (c > 0) Taken[UnTok(f[i].Substring(0, c)).Replace(';', ':')] = RunSave.Fl(f[i].Substring(c + 1));
                    }
                    break;
                case "bc":
                    for (int i = 1; i < f.Length; i++)
                    {
                        var kv = f[i].Split(':');
                        if (kv.Length == 2 && kv[1].Length > 0 && !char.IsDigit(kv[1][0]) && Enum.TryParse(OldNames.Ability(kv[1]), out AbilityId id))
                            Casts.Add(new CastMark { T = RunSave.Fl(kv[0]), Id = id });  // (a number, from a file before Dec 2026, can't be trusted: skipped)
                    }
                    break;
                case "bg":
                    for (int i = 0; i < Grid.Length && i + 1 < f.Length; i++) Grid[i] = RunSave.Fl(f[i + 1]);
                    break;
            }
        }
    }

    public partial class RunStats
    {
        public RunBreakdown Br = new RunBreakdown();  // the Tier 2 breakdowns (host; everyone after the final tallies)
    }

    public partial class Game
    {
        /// Credits damage dealt to a player: the total and its source (the hit's dmgSrc and whether an ability is being cast).
        void CreditDealt(Player p, float amount)
        {
            p.Run.DamageDealt += amount;
            var src = dmgSrc == "weapon" ? DealtSrc.Weapon : dmgSrc == "minion" ? DealtSrc.Minion
                : casting || dmgSrc == "shot" ? DealtSrc.Ability : DealtSrc.Other;
            p.Run.Br.Dealt[(int)src] += amount;
        }

        /// Notes damage taken: by what dealt it, and where in the map the player stood.
        void NoteTaken(Player p, float amount, string source)
        {
            if (amount <= 0f)
                return;
            var br = p.Run.Br;
            string key = source ?? "Other";
            br.Taken.TryGetValue(key, out float had);
            br.Taken[key] = had + amount;
            V2 lo = ArenaMin, hi = ArenaMax;
            float w = Math.Max(1f, hi.X - lo.X), h = Math.Max(1f, hi.Y - lo.Y);
            int gx = Math.Max(0, Math.Min(RunBreakdown.GridW - 1, (int)((p.Pos.X - lo.X) / w * RunBreakdown.GridW)));
            int gy = Math.Max(0, Math.Min(RunBreakdown.GridH - 1, (int)((p.Pos.Y - lo.Y) / h * RunBreakdown.GridH)));
            br.Grid[gy * RunBreakdown.GridW + gx] += amount;
        }

        void NoteKill(Player killer, EnemyType t)
        {
            killer.Run.Br.Kills.TryGetValue(t, out int had);
            killer.Run.Br.Kills[t] = had + 1;
            waveKills.TryGetValue(t, out int wk);  // (the wave report, WaveReady.cs)
            waveKills[t] = wk + 1;
        }

        void NoteCast(Player p, AbilityId id)
        {
            if (p.Run.Br.Casts.Count < 2000)
                p.Run.Br.Casts.Add(new CastMark { T = RunTime, Id = id });
        }
    }
}
