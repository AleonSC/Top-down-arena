using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Arena
{
    /// The performance report's raw data and comparisons (PerfRecorder.cs): every capture is also saved as a CSV (one row a
    /// frame, the system lines and marks as "#" lines on top), which loads back with FromCsv, and CompareHtml puts two
    /// captures side by side (before / after a change, or two PCs). Shift+F3 compares the two newest (Game/PerfReportUi.cs).
    public partial class PerfRecorder
    {
        public const string CsvMagic = "# Top-Down Arena performance capture";
        public const string CsvColumns = "t,frame_ms,sim_ms,update_ms,ui_ms,other_ms,gc,mem_mb,enemies,enemy_shots,shots,minions,effects,players,wave,state,running,paused,boss,event";

        /// The heading's game name and version, kept with a capture (the CSV carries it).
        public string Title = "";

        static string Csv(string s)
        {
            s = s ?? "";
            return s.IndexOfAny(new[] { ',', '"', '\n', '\r' }) < 0 ? s : "\"" + s.Replace("\"", "\"\"").Replace("\r", " ").Replace("\n", " ") + "\"";
        }

        static string G(float v) => v.ToString("0.###", Inv);

        /// The whole capture as CSV: open it in a spreadsheet, or load it back for a comparison.
        public string ToCsv()
        {
            var sb = new StringBuilder(Frames.Count * 64 + 1024);
            sb.Append(CsvMagic).Append(",1\n");
            sb.Append("# Title,").Append(Csv(Title)).Append('\n');
            sb.Append("# Started,").Append(StartedAt.ToString("yyyy-MM-ddTHH:mm:ss", Inv)).Append('\n');
            sb.Append("# Seconds,").Append(G(Seconds(Stopped))).Append('\n');
            string why;
            sb.Append("# Summary,").Append(Frames.Count).Append(',').Append(G(AvgFps)).Append(',').Append(G(FpsLow(0.01f))).Append(',').Append(Verdict(out why)).Append('\n');  // for the picker's list
            foreach (var kv in Info)
                sb.Append("# Info,").Append(Csv(kv.Key)).Append(',').Append(Csv(kv.Value)).Append('\n');
            foreach (var m in Marks)
                sb.Append("# Mark,").Append(G(m.T)).Append(',').Append(Csv(m.Kind)).Append(',').Append(Csv(m.Label)).Append('\n');
            sb.Append(CsvColumns).Append('\n');
            int mi = 0;
            foreach (var f in Frames)
            {
                var l = f.Load;
                string ev = "";
                while (mi < Marks.Count && Marks[mi].T <= f.T)
                    ev += (ev.Length > 0 ? "; " : "") + Marks[mi++].Label;
                sb.Append(G(f.T)).Append(',').Append(G(f.Ms)).Append(',').Append(G(f.SimMs)).Append(',').Append(G(f.UpdMs)).Append(',').Append(G(f.GuiMs)).Append(',')
                  .Append(G(Math.Max(0f, f.Ms - f.SimMs - f.UpdMs - f.GuiMs))).Append(',').Append(f.Gc ? 1 : 0).Append(',').Append(G(f.MemMb)).Append(',')
                  .Append(l.Enemies).Append(',').Append(l.EnemyShots).Append(',').Append(l.Shots).Append(',').Append(l.Minions).Append(',').Append(l.Effects).Append(',')
                  .Append(l.Players).Append(',').Append(l.Wave).Append(',').Append(l.State).Append(',').Append(l.Running ? 1 : 0).Append(',').Append(l.Paused ? 1 : 0).Append(',')
                  .Append(Csv(l.Boss)).Append(',').Append(Csv(ev)).Append('\n');
            }
            return sb.ToString();
        }

        /// One CSV line's fields (quotes understood).
        static List<string> Fields(string line)
        {
            var list = new List<string>();
            var cur = new StringBuilder();
            bool q = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (q)
                {
                    if (c == '"' && i + 1 < line.Length && line[i + 1] == '"') { cur.Append('"'); i++; }
                    else if (c == '"') q = false;
                    else cur.Append(c);
                }
                else if (c == '"') q = true;
                else if (c == ',') { list.Add(cur.ToString()); cur.Length = 0; }
                else cur.Append(c);
            }
            list.Add(cur.ToString());
            return list;
        }

        static float Fl(string s) => float.TryParse(s, NumberStyles.Float, Inv, out float v) ? v : 0f;
        static int In(string s) => int.TryParse(s, NumberStyles.Integer, Inv, out int v) ? v : 0;

        /// A capture saved by ToCsv; null if `text` isn't one.
        public static PerfRecorder FromCsv(string text)
        {
            if (text == null || !text.StartsWith(CsvMagic, StringComparison.Ordinal))
                return null;
            var r = new PerfRecorder();
            float secs = 0f;
            bool header = false;
            foreach (var raw in text.Split('\n'))
            {
                string line = raw.TrimEnd('\r');
                if (line.Length == 0)
                    continue;
                var f = Fields(line);
                if (line[0] == '#')
                {
                    switch (f[0])
                    {
                        case "# Title": r.Title = f.Count > 1 ? f[1] : ""; break;
                        case "# Started":
                            if (f.Count > 1 && DateTime.TryParseExact(f[1], "yyyy-MM-ddTHH:mm:ss", Inv, DateTimeStyles.None, out DateTime d)) r.StartedAt = d;
                            break;
                        case "# Seconds": secs = f.Count > 1 ? Fl(f[1]) : 0f; break;
                        case "# Info": if (f.Count > 2) r.Info.Add(new KeyValuePair<string, string>(f[1], f[2])); break;
                        case "# Mark": if (f.Count > 3) r.Marks.Add(new PerfMark { T = Fl(f[1]), Kind = f[2], Label = f[3] }); break;
                    }
                    continue;
                }
                if (!header)
                {
                    header = true;  // the column names
                    continue;
                }
                if (f.Count < 19)
                    continue;
                MatchState st;
                if (!Enum.TryParse(f[15], out st)) st = MatchState.Idle;
                r.Frames.Add(new PerfFrame
                {
                    T = Fl(f[0]), Ms = Fl(f[1]), SimMs = Fl(f[2]), UpdMs = Fl(f[3]), GuiMs = Fl(f[4]), Gc = f[6] == "1", MemMb = Fl(f[7]),
                    Load = new PerfLoad
                    {
                        Enemies = In(f[8]), EnemyShots = In(f[9]), Shots = In(f[10]), Minions = In(f[11]), Effects = In(f[12]), Players = In(f[13]), Wave = In(f[14]),
                        State = st, Running = f[16] == "1", Paused = f[17] == "1", Boss = f[18].Length > 0 ? f[18] : null,
                    },
                });
            }
            if (secs <= 0f && r.Frames.Count > 0)
                secs = r.Frames[r.Frames.Count - 1].T;
            r.Started = 0;
            r.Stopped = secs;
            return r;
        }

        /// The picker's line for a saved capture (Shift+F3's list): read from the CSV's "#" lines (an older CSV without the
        /// Summary line is loaded whole once).
        public class PerfCapture
        {
            public string Path, Name, Title, Verdict;
            public DateTime StartedAt;
            public float Seconds, AvgFps, Low1;
            public int Frames;
        }

        /// One capture's line, or null if the file isn't a capture.
        public static PerfCapture Describe(string path)
        {
            var c = new PerfCapture { Path = path, Name = System.IO.Path.GetFileNameWithoutExtension(path), Title = "", Verdict = "" };
            bool summary = false;
            using (var r = new StreamReader(path))
            {
                string first = r.ReadLine();
                if (first == null || !first.StartsWith(CsvMagic, StringComparison.Ordinal))
                    return null;
                string line;
                while ((line = r.ReadLine()) != null && line.StartsWith("#", StringComparison.Ordinal))
                {
                    var f = Fields(line.TrimEnd('\r'));
                    if (f[0] == "# Title" && f.Count > 1) c.Title = f[1];
                    else if (f[0] == "# Started" && f.Count > 1 && DateTime.TryParseExact(f[1], "yyyy-MM-ddTHH:mm:ss", Inv, DateTimeStyles.None, out DateTime d)) c.StartedAt = d;
                    else if (f[0] == "# Seconds" && f.Count > 1) c.Seconds = Fl(f[1]);
                    else if (f[0] == "# Summary" && f.Count > 4)
                    {
                        c.Frames = In(f[1]); c.AvgFps = Fl(f[2]); c.Low1 = Fl(f[3]); c.Verdict = f[4];
                        summary = true;
                    }
                }
            }
            if (!summary)
            {
                var whole = FromCsv(File.ReadAllText(path));
                if (whole == null)
                    return null;
                string why;
                c.Frames = whole.Frames.Count; c.AvgFps = whole.AvgFps; c.Low1 = whole.FpsLow(0.01f); c.Verdict = whole.Verdict(out why);
            }
            return c;
        }

        /// Every capture in `dir`, newest first (unreadable files skipped).
        public static List<PerfCapture> Catalog(string dir)
        {
            var list = new List<PerfCapture>();
            if (dir == null || !Directory.Exists(dir))
                return list;
            var files = new List<string>(Directory.GetFiles(dir, "perf-*.csv"));
            files.Sort(StringComparer.Ordinal);
            for (int i = files.Count - 1; i >= 0; i--)
            {
                PerfCapture c = null;
                try { c = Describe(files[i]); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                if (c != null)
                    list.Add(c);
            }
            return list;
        }

        /// The two newest captures in `dir` (older first), or null when there are fewer than two.
        public static string[] NewestTwo(string dir)
        {
            if (dir == null || !Directory.Exists(dir))
                return null;
            var files = new List<string>(Directory.GetFiles(dir, "perf-*.csv"));
            if (files.Count < 2)
                return null;
            files.Sort(StringComparer.Ordinal);  // perf-yyyyMMdd-HHmmss: name order is time order
            return new[] { files[files.Count - 2], files[files.Count - 1] };
        }

        // --- The comparison page ------------------------------------------------------------------

        struct Sum
        {
            public float Fps, Low1, Low01, Med, P95, P99, Hpm, Gpm, Mem, Sim, Upd, Gui, Oth, Enemies, Shots, Secs;
        }

        Sum Summarize()
        {
            float dur = Seconds(Stopped), mins = Math.Max(1f / 60f, dur / 60f), ms = AvgOf(f => f.Ms);
            var s = new Sum
            {
                Fps = AvgFps, Low1 = FpsLow(0.01f), Low01 = FpsLow(0.001f), Med = FrameMsAt(0.5f), P95 = FrameMsAt(0.95f), P99 = FrameMsAt(0.99f),
                Hpm = Hitches / mins, Gpm = GcCount / mins, Sim = AvgOf(f => f.SimMs), Upd = AvgOf(f => f.UpdMs), Gui = AvgOf(f => f.GuiMs),
                Enemies = AvgOf(f => f.Load.Enemies), Shots = AvgOf(f => f.Load.Shots), Secs = dur,
            };
            s.Oth = Math.Max(0f, ms - s.Sim - s.Upd - s.Gui);
            foreach (var f in Frames) s.Mem = Math.Max(s.Mem, f.MemMb);
            return s;
        }

        /// Percent change from a to b, signed so that positive is always better (`higherBetter`: fps; else ms, counts).
        static float Better(float a, float b, bool higherBetter)
        {
            if (a <= 0f && b <= 0f) return 0f;
            if (a <= 0f) return higherBetter ? 100f : -100f;
            float pct = (b - a) / a * 100f;
            return higherBetter ? pct : -pct;
        }

        static void CmpRow(StringBuilder sb, string name, float a, float b, string unit, bool higherBetter, bool oneDecimal = false, bool neutral = false)
        {
            float d = Better(a, b, higherBetter);
            string cls = neutral || Math.Abs(d) < 3f ? "same" : d > 0 ? "ok" : "bad";
            float raw = b - a;
            string sign = raw > 0 ? "+" : raw < 0 ? "−" : "±";
            Func<float, string> fmt = v => oneDecimal ? F1(v) : F0(v);
            sb.Append("<tr><td>").Append(name).Append("</td><td>").Append(fmt(a)).Append(unit).Append("</td><td>").Append(fmt(b)).Append(unit).Append("</td><td class=\"").Append(cls).Append("\">")
              .Append(sign).Append(fmt(Math.Abs(raw))).Append(unit);
            if (a > 0f && !neutral && Math.Abs(d) >= 0.5f)
                sb.Append(" <small>(").Append(d >= 0 ? "better " : "worse ").Append(F0(Math.Abs(d))).Append("%)</small>");
            sb.Append("</td></tr>");
        }

        /// Two captures side by side: `a` is the baseline (before), `b` the one being judged (after).
        public static string CompareHtml(PerfRecorder a, PerfRecorder b, string nameA, string nameB)
        {
            var sb = new StringBuilder(64 * 1024);
            sb.Append("<!doctype html><html lang=\"en\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\">");
            sb.Append("<title>Performance comparison</title><style>").Append(Css).Append(CompareCss).Append("</style></head><body><main>");
            sb.Append("<header><div><h1>Performance comparison</h1><p class=\"sub\"><i class=\"k ca\"></i>A: ").Append(Esc(nameA)).Append(" · ").Append(a.StartedAt.ToString("yyyy-MM-dd HH:mm", Inv))
              .Append(" · ").Append(Clock(a.Seconds(a.Stopped))).Append("<br><i class=\"k cb\"></i>B: ").Append(Esc(nameB)).Append(" · ").Append(b.StartedAt.ToString("yyyy-MM-dd HH:mm", Inv))
              .Append(" · ").Append(Clock(b.Seconds(b.Stopped))).Append("</p></div>");
            if (a.Frames.Count == 0 || b.Frames.Count == 0)
            {
                sb.Append("</header><p>One of the captures has no frames.</p></main></body></html>");
                return sb.ToString();
            }
            Sum sa = a.Summarize(), sB = b.Summarize();
            float fpsD = Better(sa.Fps, sB.Fps, true), lowD = Better(sa.Low1, sB.Low1, true);
            float score = (fpsD + lowD) / 2f;
            string verdict = Math.Abs(score) < 3f ? "About the same" : score > 0 ? "B is faster" : "B is slower";
            string vcls = Math.Abs(score) < 3f ? "ok" : score > 0 ? "smooth" : "rough";
            sb.Append("<div class=\"verdict v-").Append(vcls).Append("\"><b>").Append(verdict).Append("</b><span>average FPS ").Append(fpsD >= 0 ? "+" : "−").Append(F0(Math.Abs(fpsD)))
              .Append("%, 1% low ").Append(lowD >= 0 ? "+" : "−").Append(F0(Math.Abs(lowD))).Append("%</span></div></header>");

            // Fairness: different load or a different machine makes the numbers less comparable.
            var notes = new List<string>();
            if (sa.Shots > 0 && sB.Shots > 0 && (sB.Shots > sa.Shots * 1.25f || sa.Shots > sB.Shots * 1.25f))
                notes.Add("The load differs: " + F0(sa.Shots) + " vs " + F0(sB.Shots) + " shots in the air on average, so part of the change is the fight, not the build. Compare the by-shots table below for a like-for-like view.");
            if (Math.Abs(sa.Secs - sB.Secs) > Math.Max(sa.Secs, sB.Secs) * 0.5f)
                notes.Add("The captures differ a lot in length (" + Clock(sa.Secs) + " vs " + Clock(sB.Secs) + ").");
            foreach (var key in new[] { "CPU", "GPU", "V-sync", "Window", "Quality level", "View" })
            {
                string va = a.InfoOf(key), vb = b.InfoOf(key);
                if (va != null && vb != null && va != vb)
                    notes.Add("<b>" + Esc(key) + "</b> differs: " + Esc(va) + " vs " + Esc(vb) + ".");
            }
            if (notes.Count > 0)
            {
                sb.Append("<section class=\"findings\"><h2>Before you read the numbers</h2><ul>");
                foreach (var n in notes) sb.Append("<li>").Append(n).Append("</li>");
                sb.Append("</ul></section>");
            }

            sb.Append("<section><h2>Numbers</h2><table class=\"grid cmp\"><tr><th></th><th>A</th><th>B</th><th>Change</th></tr>");
            CmpRow(sb, "Average FPS", sa.Fps, sB.Fps, "", true);
            CmpRow(sb, "1% low", sa.Low1, sB.Low1, " fps", true);
            CmpRow(sb, "0.1% low", sa.Low01, sB.Low01, " fps", true);
            CmpRow(sb, "Median frame", sa.Med, sB.Med, " ms", false, true);
            CmpRow(sb, "p95 frame", sa.P95, sB.P95, " ms", false, true);
            CmpRow(sb, "p99 frame", sa.P99, sB.P99, " ms", false, true);
            CmpRow(sb, "Hitches a minute", sa.Hpm, sB.Hpm, "", false, true);
            CmpRow(sb, "GCs a minute", sa.Gpm, sB.Gpm, "", false, true);
            CmpRow(sb, "Peak managed memory", sa.Mem, sB.Mem, " MB", false);
            CmpRow(sb, "Simulation", sa.Sim, sB.Sim, " ms", false, true);
            CmpRow(sb, "Update", sa.Upd, sB.Upd, " ms", false, true);
            CmpRow(sb, "UI drawing", sa.Gui, sB.Gui, " ms", false, true);
            CmpRow(sb, "Rendering / GPU / v-sync", sa.Oth, sB.Oth, " ms", false, true);
            CmpRow(sb, "Avg enemies (load)", sa.Enemies, sB.Enemies, "", true, false, true);
            CmpRow(sb, "Avg shots (load)", sa.Shots, sB.Shots, "", true, false, true);
            sb.Append("</table></section>");

            // Both frame-rate lines over time.
            var pa = a.PerSecond();
            var pb = b.PerSecond();
            float dur = Math.Max(sa.Secs, sB.Secs), top = 0f;
            foreach (var s in pa) top = Math.Max(top, s.Fps);
            foreach (var s in pb) top = Math.Max(top, s.Fps);
            float max = NiceMax(top * 1.05f);
            sb.Append("<section><h2>Frame rate</h2><p class=\"note\">Each capture's frame rate a second, from its own start.</p>");
            Frame(sb, max, dur, " fps");
            Line(sb, pa, dur, max, s => s.Fps, "c-a");
            Line(sb, pb, dur, max, s => s.Fps, "c-b");
            sb.Append("</svg></section>");

            // Where the time goes, as two stacked bars.
            sb.Append("<section><h2>Where the time goes</h2><p class=\"note\">Average CPU per frame: <i class=\"k sim\"></i>simulation, <i class=\"k upd\"></i>update, <i class=\"k gui\"></i>UI drawing, <i class=\"k oth\"></i>rendering / GPU / v-sync.</p>");
            float most = Math.Max(sa.Sim + sa.Upd + sa.Gui + sa.Oth, sB.Sim + sB.Upd + sB.Gui + sB.Oth);
            SplitBar(sb, "A", sa, most);
            SplitBar(sb, "B", sB, most);
            sb.Append("</section>");

            // Frame-time spread side by side.
            sb.Append("<section class=\"two\"><div><h2>Frame time spread</h2><table class=\"hist\">");
            int[] ha = a.HistCounts(), hb = b.HistCounts();
            float hmax = 1f;
            for (int i = 0; i < ha.Length; i++) hmax = Math.Max(hmax, Math.Max(ha[i] * 100f / a.Frames.Count, hb[i] * 100f / b.Frames.Count));
            for (int i = 0; i < ha.Length; i++)
            {
                float pA = ha[i] * 100f / a.Frames.Count, pB = hb[i] * 100f / b.Frames.Count;
                sb.Append("<tr><th>").Append(HistName(i)).Append("</th><td><div class=\"bar c-a\" style=\"width:").Append(P(pA * 100f / hmax)).Append("%\"></div><div class=\"bar c-b\" style=\"width:")
                  .Append(P(pB * 100f / hmax)).Append("%\"></div></td><td class=\"num\">").Append(F1(pA)).Append("%<br>").Append(F1(pB)).Append("%</td></tr>");
            }
            sb.Append("</table></div><div><h2>By shots in the air</h2><table class=\"grid\"><tr><th>Shots</th><th>A fps</th><th>B fps</th><th>A 1% low</th><th>B 1% low</th></tr>");
            var ga = a.ShotGroups();
            var gb = b.ShotGroups();
            for (int i = 0; i < ga.Length; i++)
            {
                if (ga[i].Count == 0 && gb[i].Count == 0)
                    continue;
                sb.Append("<tr><td>").Append(ShotName(i)).Append("</td>");
                float fa = GroupFps(ga[i]), fb = GroupFps(gb[i]);
                float la = ga[i].Count > 0 ? LowOf(ga[i], 0.01f) : float.NaN, lb = gb[i].Count > 0 ? LowOf(gb[i], 0.01f) : float.NaN;
                sb.Append("<td>").Append(F0(fa)).Append("</td><td class=\"").Append(Cmp(fa, fb)).Append("\">").Append(F0(fb)).Append("</td><td>").Append(F0(la)).Append("</td><td class=\"")
                  .Append(Cmp(la, lb)).Append("\">").Append(F0(lb)).Append("</td></tr>");
            }
            sb.Append("</table></div></section>");

            // Per wave.
            var wa = a.WaveFrames();
            var wb = b.WaveFrames();
            var waves = new SortedSet<int>(wa.Keys);
            waves.UnionWith(wb.Keys);
            if (waves.Count > 0)
            {
                sb.Append("<section><h2>By wave</h2><table class=\"grid\"><tr><th>Wave</th><th>A fps</th><th>B fps</th><th>A 1% low</th><th>B 1% low</th><th>A peak shots</th><th>B peak shots</th></tr>");
                foreach (int w in waves)
                {
                    List<float> la, lb;
                    wa.TryGetValue(w, out la);
                    wb.TryGetValue(w, out lb);
                    float fa = la != null ? GroupFps(la) : float.NaN, fb = lb != null ? GroupFps(lb) : float.NaN;
                    float lowA = la != null ? LowOf(la, 0.01f) : float.NaN, lowB = lb != null ? LowOf(lb, 0.01f) : float.NaN;
                    sb.Append("<tr><td>").Append(w).Append("</td><td>").Append(F0(fa)).Append("</td><td class=\"").Append(Cmp(fa, fb)).Append("\">").Append(F0(fb)).Append("</td><td>").Append(F0(lowA))
                      .Append("</td><td class=\"").Append(Cmp(lowA, lowB)).Append("\">").Append(F0(lowB)).Append("</td><td>").Append(a.PeakShots(w)).Append("</td><td>").Append(b.PeakShots(w)).Append("</td></tr>");
                }
                sb.Append("</table></section>");
            }

            // System side by side.
            var keys = new List<string>();
            foreach (var kv in a.Info) if (!keys.Contains(kv.Key)) keys.Add(kv.Key);
            foreach (var kv in b.Info) if (!keys.Contains(kv.Key)) keys.Add(kv.Key);
            if (keys.Count > 0)
            {
                sb.Append("<section><h2>System</h2><table class=\"info\"><tr><th></th><th>A</th><th>B</th></tr>");
                foreach (var k in keys)
                {
                    string va = a.InfoOf(k) ?? "-", vb = b.InfoOf(k) ?? "-";
                    sb.Append("<tr").Append(va != vb ? " class=\"diff\"" : "").Append("><th>").Append(Esc(k)).Append("</th><td>").Append(Esc(va)).Append("</td><td>").Append(Esc(vb)).Append("</td></tr>");
                }
                sb.Append("</table></section>");
            }
            sb.Append("<footer>Made by the game's performance recorder (Shift+F3 picks the captures to compare). Green: B is better by 3% or more; red: worse.</footer></main></body></html>");
            return sb.ToString();
        }

        static string Cmp(float a, float b) => float.IsNaN(a) || float.IsNaN(b) ? "" : b > a * 1.03f ? "ok" : b < a * 0.97f ? "bad" : "";

        static float GroupFps(List<float> ms)
        {
            if (ms == null || ms.Count == 0) return float.NaN;
            double s = 0;
            foreach (float m in ms) s += m;
            return (float)(1000.0 * ms.Count / s);
        }

        static void SplitBar(StringBuilder sb, string name, Sum s, float most)
        {
            float total = s.Sim + s.Upd + s.Gui + s.Oth;
            sb.Append("<div class=\"sbar\"><span>").Append(name).Append("</span><div class=\"track\">");
            foreach (var part in new[] { new KeyValuePair<string, float>("sim", s.Sim), new KeyValuePair<string, float>("upd", s.Upd), new KeyValuePair<string, float>("gui", s.Gui), new KeyValuePair<string, float>("oth", s.Oth) })
                sb.Append("<i class=\"").Append(part.Key).Append("\" style=\"width:").Append(P(part.Value / Math.Max(0.01f, most) * 100f)).Append("%\" title=\"").Append(F1(part.Value)).Append(" ms\"></i>");
            sb.Append("</div><b>").Append(F1(total)).Append(" ms</b></div>");
        }

        int[] HistCounts()
        {
            var counts = new int[HistEdges.Length + 1];
            foreach (var f in Frames)
            {
                int b = 0;
                while (b < HistEdges.Length && f.Ms >= HistEdges[b]) b++;
                counts[b]++;
            }
            return counts;
        }

        static string HistName(int b) => b == 0 ? "under " + F0(HistEdges[0]) + " ms" : b == HistEdges.Length ? F0(HistEdges[b - 1]) + "+ ms" : F0(HistEdges[b - 1]) + "-" + F0(HistEdges[b]) + " ms";

        List<float>[] ShotGroups()
        {
            var groups = new List<float>[ShotEdges.Length + 1];
            for (int i = 0; i < groups.Length; i++) groups[i] = new List<float>();
            foreach (var f in Frames)
            {
                if (!f.Load.Running)
                    continue;
                int b = 0;
                while (b < ShotEdges.Length && f.Load.Shots >= ShotEdges[b]) b++;
                groups[b].Add(f.Ms);
            }
            return groups;
        }

        static string ShotName(int b) => b == 0 ? "0-" + (ShotEdges[0] - 1) : b == ShotEdges.Length ? ShotEdges[b - 1] + "+" : ShotEdges[b - 1] + "-" + (ShotEdges[b] - 1);

        Dictionary<int, List<float>> WaveFrames()
        {
            var d = new Dictionary<int, List<float>>();
            foreach (var f in Frames)
                if (f.Load.Running && f.Load.State == MatchState.Fighting)
                {
                    List<float> l;
                    if (!d.TryGetValue(f.Load.Wave, out l))
                        d[f.Load.Wave] = l = new List<float>();
                    l.Add(f.Ms);
                }
            return d;
        }

        int PeakShots(int wave)
        {
            int p = 0;
            foreach (var f in Frames)
                if (f.Load.Running && f.Load.State == MatchState.Fighting && f.Load.Wave == wave)
                    p = Math.Max(p, f.Load.Shots);
            return p;
        }

        const string CompareCss =
            ":root{--ca:#8b949e;--cb:#56d4ff}@media (prefers-color-scheme:light){:root{--ca:#8c959f;--cb:#0969da}}"
            + ".k.ca{background:var(--ca)}.k.cb{background:var(--cb)}polyline.c-a{stroke:var(--ca)}polyline.c-b{stroke:var(--cb)}.bar.c-a{background:var(--ca);margin-bottom:2px}.bar.c-b{background:var(--cb)}"
            + ".cmp td small{color:var(--dim)}td.same{color:var(--dim)}.diff td{color:var(--warn)}.v-same b{color:var(--dim)}"
            + ".sbar{display:flex;align-items:center;gap:10px;margin:6px 0}.sbar span{width:16px;color:var(--dim)}.sbar b{width:70px;font-size:13px}.track{flex:1;display:flex;height:18px;border-radius:4px;overflow:hidden;background:var(--bg)}"
            + ".track i{display:block;height:100%}.track .sim{background:var(--sim)}.track .upd{background:var(--upd)}.track .gui{background:var(--gui)}.track .oth{background:var(--oth)}";
    }
}
