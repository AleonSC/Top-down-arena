using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Arena
{
    /// How busy the game is in one frame, for lining a slow frame up with its cause (Game.PerfLoadNow).
    public struct PerfLoad
    {
        public int Enemies, EnemyShots, Shots, Minions, Effects, Players, Wave;
        public MatchState State;
        public bool Running, Paused;
        public string Boss;  // the live boss's name, or null
    }

    /// One rendered frame: its length and where the CPU time went (ms). Other = frame - sim - update - gui: Unity's
    /// rendering, the GPU and waiting for v-sync.
    public struct PerfFrame
    {
        public float T, Ms, SimMs, UpdMs, GuiMs, MemMb;
        public bool Gc;
        public PerfLoad Load;
    }

    public struct PerfMark
    {
        public float T;
        public string Kind, Label;
    }

    /// The performance report (F3 starts and stops a capture; Game/PerfReportUi.cs): every frame's time and CPU split, the
    /// game's load (enemies, shots, effects), garbage collections and memory, with wave, boss and storm marks, turned into
    /// one self-contained HTML page (charts as inline SVG, no scripts) to send to whoever's looking into it. Plain C#: the
    /// clock is whatever `now` the caller passes. Docs/PerfReport.md.
    public partial class PerfRecorder
    {
        public const float HitchMs = 50f;         // a frame longer than this is a hitch (under 20 fps for a moment)
        public const int MaxFrames = 1000000;   // about an hour at 280 fps; recording stops itself there
        public const int StormShots = 450;        // as the lag chart's bullet storm

        public readonly List<PerfFrame> Frames = new List<PerfFrame>();
        public readonly List<PerfMark> Marks = new List<PerfMark>();
        /// System and settings lines for the report's last section (CPU, GPU, resolution, v-sync, ...), in order.
        public readonly List<KeyValuePair<string, string>> Info = new List<KeyValuePair<string, string>>();
        /// The lag chart's copied summary at the end, when there was a network game (plain text, shown as is).
        public string NetSummary;

        public bool Recording { get; private set; }
        public bool Full { get; private set; }
        public double Started { get; private set; }
        public double Stopped { get; private set; }
        public DateTime StartedAt { get; private set; }

        int lastGc = -1, lastWave = -1;
        MatchState lastState;
        string lastBoss;
        bool storm, first;

        public float Seconds(double now) => Recording ? (float)(now - Started) : (float)(Stopped - Started);

        public void Start(double now, DateTime wallClock)
        {
            Frames.Clear();
            Marks.Clear();
            Info.Clear();
            NetSummary = null;
            Recording = true;
            Full = false;
            Started = Stopped = now;
            StartedAt = wallClock;
            lastGc = lastWave = -1;
            lastBoss = null;
            storm = false;
            first = true;
        }

        public void Stop(double now)
        {
            if (!Recording)
                return;
            Recording = false;
            Stopped = now;
        }

        /// One frame that has just ended. `gcCount`: GC.CollectionCount(0) so far; `memBytes`: the managed heap.
        public void AddFrame(double now, float dt, float simMs, float updMs, float guiMs, int gcCount, long memBytes, PerfLoad load)
        {
            if (!Recording)
                return;
            float t = (float)(now - Started);
            bool gc = lastGc >= 0 && gcCount != lastGc;
            lastGc = gcCount;
            Frames.Add(new PerfFrame
            {
                T = t, Ms = dt * 1000f, SimMs = simMs, UpdMs = updMs, GuiMs = guiMs,
                MemMb = memBytes / (1024f * 1024f), Gc = gc, Load = load,
            });
            NoteEvents(t, load);
            if (Frames.Count >= MaxFrames)
            {
                Full = true;
                Stop(now);
            }
        }

        public void Mark(float t, string kind, string label) => Marks.Add(new PerfMark { T = t, Kind = kind, Label = label });

        void NoteEvents(float t, PerfLoad l)
        {
            if (first)
            {
                first = false;
                lastState = l.State;
                lastWave = l.Wave;
                lastBoss = l.Boss;
                return;
            }
            if (l.Running && l.Wave != lastWave && l.State == MatchState.Fighting)
            {
                Mark(t, "wave", "Wave " + l.Wave);
                lastWave = l.Wave;
            }
            if (l.State != lastState)
            {
                if (l.State == MatchState.GameOver || l.State == MatchState.Victory)
                    Mark(t, "end", l.State == MatchState.Victory ? "Victory" : "Game over");
                lastState = l.State;
            }
            if (l.Boss != null && lastBoss == null)
                Mark(t, "boss", l.Boss);
            lastBoss = l.Boss;
            if (!storm && l.EnemyShots >= StormShots)
            {
                storm = true;
                Mark(t, "storm", l.EnemyShots + " shots");
            }
            else if (storm && l.EnemyShots < StormShots * 2 / 3)
                storm = false;
        }

        // --- Numbers ------------------------------------------------------------------------

        public float AvgFps => Frames.Count == 0 ? 0f : 1000f / AvgOf(f => f.Ms);

        float AvgOf(Func<PerfFrame, float> get)
        {
            if (Frames.Count == 0)
                return 0f;
            double s = 0;
            foreach (var f in Frames)
                s += get(f);
            return (float)(s / Frames.Count);
        }

        /// The frame time at quantile q (0.5 = median, 0.99 = the slowest 1% start here).
        public float FrameMsAt(float q) => Quantile(Frames.ConvertAll(f => f.Ms), q);

        /// The "1% low" (or 0.1%): the average frame rate of the slowest 1% of frames.
        public float FpsLow(float share) => LowOf(Frames.ConvertAll(f => f.Ms), share);

        static float LowOf(List<float> ms, float share)
        {
            if (ms.Count == 0)
                return 0f;
            ms.Sort();
            int n = Math.Max(1, (int)(ms.Count * share));
            double s = 0;
            for (int i = ms.Count - n; i < ms.Count; i++)
                s += ms[i];
            return (float)(1000.0 / (s / n));
        }

        public static float Quantile(List<float> v, float q)
        {
            if (v.Count == 0)
                return 0f;
            var s = new List<float>(v);
            s.Sort();
            return s[Math.Min(s.Count - 1, Math.Max(0, (int)Math.Ceiling(q * s.Count) - 1))];
        }

        public int Hitches => Frames.FindAll(f => f.Ms > HitchMs).Count;
        public int GcCount => Frames.FindAll(f => f.Gc).Count;

        /// Smooth / OK / Rough, from the 1% low and how often it hitches.
        public string Verdict(out string why)
        {
            float low = FpsLow(0.01f), mins = Math.Max(1f / 60f, Seconds(Stopped) / 60f);
            float hpm = Hitches / mins;
            if (Frames.Count == 0)
            {
                why = "nothing recorded";
                return "Empty";
            }
            if (low >= 50f && hpm < 1f)
            {
                why = "steady frame rate, hardly any hitches";
                return "Smooth";
            }
            if (low >= 30f && hpm < 6f)
            {
                why = "playable, with some dips";
                return "OK";
            }
            why = low < 30f ? "the slowest 1% of frames run under 30 fps" : "frequent hitches (" + hpm.ToString("0.0", Inv) + " a minute)";
            return "Rough";
        }

        // --- The report -----------------------------------------------------------------------

        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        static string F0(float v) => float.IsNaN(v) || float.IsInfinity(v) ? "-" : v.ToString("0", Inv);
        static string F1(float v) => float.IsNaN(v) || float.IsInfinity(v) ? "-" : v.ToString("0.0", Inv);
        static string Esc(string s) => (s ?? "").Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
        static string Clock(float secs) => ((int)secs / 60) + ":" + ((int)secs % 60).ToString("00", Inv);

        /// One second of the capture, averaged (the charts' points).
        public struct PerfSecond
        {
            public float T, Fps, AvgMs, MaxMs, Sim, Upd, Gui, Mem, Enemies, Shots, Effects;
            public int Frames, Hitches, Gcs;
        }

        public List<PerfSecond> PerSecond()
        {
            var list = new List<PerfSecond>();
            int i = 0;
            while (i < Frames.Count)
            {
                int sec = (int)Frames[i].T;
                var s = new PerfSecond { T = sec };
                double ms = 0, sim = 0, upd = 0, gui = 0, en = 0, sh = 0, fx = 0;
                float mem = 0f;
                int n = 0;
                for (; i < Frames.Count && (int)Frames[i].T == sec; i++, n++)
                {
                    var f = Frames[i];
                    ms += f.Ms; sim += f.SimMs; upd += f.UpdMs; gui += f.GuiMs;
                    en += f.Load.Enemies; sh += f.Load.Shots; fx += f.Load.Effects;
                    mem = Math.Max(mem, f.MemMb);
                    s.MaxMs = Math.Max(s.MaxMs, f.Ms);
                    if (f.Ms > HitchMs) s.Hitches++;
                    if (f.Gc) s.Gcs++;
                }
                s.Frames = n;
                s.AvgMs = (float)(ms / n);
                s.Fps = 1000f / Math.Max(0.01f, s.AvgMs);
                s.Sim = (float)(sim / n); s.Upd = (float)(upd / n); s.Gui = (float)(gui / n);
                s.Enemies = (float)(en / n); s.Shots = (float)(sh / n); s.Effects = (float)(fx / n);
                s.Mem = mem;
                list.Add(s);
            }
            return list;
        }

        /// The finished page. `title`: the game's name and version for the heading.
        public string Html(string title)
        {
            if (!string.IsNullOrEmpty(title))
                Title = title;
            title = Title;
            var sb = new StringBuilder(64 * 1024);
            var secs = PerSecond();
            float dur = Seconds(Stopped);
            string verdict = Verdict(out string why);
            sb.Append("<!doctype html><html lang=\"en\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\">");
            sb.Append("<title>Performance report</title><style>").Append(Css).Append("</style></head><body><main>");

            // Heading and verdict.
            sb.Append("<header><div><h1>Performance report</h1><p class=\"sub\">").Append(Esc(title)).Append(" · ")
              .Append(StartedAt.ToString("yyyy-MM-dd HH:mm", Inv)).Append(" · ").Append(Clock(dur)).Append(" recorded · ")
              .Append(Frames.Count.ToString("N0", Inv)).Append(" frames").Append(Full ? " (stopped at the frame limit)" : "").Append("</p></div>");
            sb.Append("<div class=\"verdict v-").Append(verdict.ToLowerInvariant()).Append("\"><b>").Append(verdict).Append("</b><span>").Append(Esc(why)).Append("</span></div></header>");

            if (Frames.Count == 0)
            {
                sb.Append("<p>No frames were recorded.</p></main></body></html>");
                return sb.ToString();
            }

            // Headline tiles.
            float mins = Math.Max(1f / 60f, dur / 60f);
            float simAvg = AvgOf(f => f.SimMs), updAvg = AvgOf(f => f.UpdMs), guiAvg = AvgOf(f => f.GuiMs), msAvg = AvgOf(f => f.Ms);
            float peakMem = 0f;
            foreach (var f in Frames) peakMem = Math.Max(peakMem, f.MemMb);
            sb.Append("<section class=\"tiles\">");
            Tile(sb, "Average FPS", F0(AvgFps), F1(msAvg) + " ms a frame");
            Tile(sb, "1% low", F0(FpsLow(0.01f)) + " fps", "0.1% low " + F0(FpsLow(0.001f)) + " fps");
            Tile(sb, "Frame time", F1(FrameMsAt(0.5f)) + " ms", "median · p95 " + F1(FrameMsAt(0.95f)) + " · p99 " + F1(FrameMsAt(0.99f)));
            Tile(sb, "Hitches", Hitches.ToString(Inv), F1(Hitches / mins) + " a minute (over " + F0(HitchMs) + " ms)");
            Tile(sb, "Garbage collections", GcCount.ToString(Inv), F1(GcCount / mins) + " a minute");
            Tile(sb, "Managed memory", F0(peakMem) + " MB", "peak");
            sb.Append("</section>");

            Findings(sb, secs, simAvg, updAvg, guiAvg, msAvg);

            // Charts.
            sb.Append("<section><h2>Frame rate</h2><p class=\"note\">Each point is one second: the line is its average, the shade its slowest frame. Red ticks are hitches, dotted lines are run events.</p>");
            FpsChart(sb, secs, dur);
            sb.Append("</section>");

            sb.Append("<section><h2>Where the time goes</h2><p class=\"note\">CPU per frame, averaged each second: <i class=\"k sim\"></i>simulation (the game's fixed steps), <i class=\"k upd\"></i>update (sounds, input, the camera), <i class=\"k gui\"></i>UI drawing (OnGUI), <i class=\"k oth\"></i>the rest of the frame (Unity's rendering, the GPU, waiting for v-sync).</p>");
            SplitChart(sb, secs, dur);
            sb.Append("<table class=\"split\"><tr><th></th><th>avg ms</th><th>share</th><th>p99 ms</th></tr>");
            SplitRow(sb, "Simulation", simAvg, msAvg, Quantile(Frames.ConvertAll(f => f.SimMs), 0.99f));
            SplitRow(sb, "Update", updAvg, msAvg, Quantile(Frames.ConvertAll(f => f.UpdMs), 0.99f));
            SplitRow(sb, "UI drawing", guiAvg, msAvg, Quantile(Frames.ConvertAll(f => f.GuiMs), 0.99f));
            float oth = Math.Max(0f, msAvg - simAvg - updAvg - guiAvg);
            SplitRow(sb, "Rendering / GPU / v-sync", oth, msAvg, float.NaN);
            sb.Append("</table></section>");

            sb.Append("<section><h2>Load</h2><p class=\"note\"><i class=\"k en\"></i>enemies, <i class=\"k sh\"></i>shots in the air, <i class=\"k fx\"></i>effects, each second's average.</p>");
            LoadChart(sb, secs, dur);
            sb.Append("</section>");

            sb.Append("<section class=\"two\"><div><h2>Frame time spread</h2>");
            Histogram(sb);
            sb.Append("</div><div><h2>Frame rate by shots in the air</h2>");
            LoadTable(sb);
            sb.Append("</div></section>");

            WaveTable(sb);
            HitchTable(sb);
            MemoryChart(sb, secs, dur);

            if (!string.IsNullOrEmpty(NetSummary))
                sb.Append("<section><h2>Network</h2><pre>").Append(Esc(NetSummary.TrimEnd())).Append("</pre></section>");

            sb.Append("<section><h2>System</h2><table class=\"info\">");
            foreach (var kv in Info)
                sb.Append("<tr><th>").Append(Esc(kv.Key)).Append("</th><td>").Append(Esc(kv.Value)).Append("</td></tr>");
            sb.Append("</table></section>");
            sb.Append("<footer>Made by the game's F3 performance recorder; the raw frames are in the .csv next to this page. Frame times are the time between frames as the game saw them (unscaled).</footer>");
            sb.Append("</main></body></html>");
            return sb.ToString();
        }

        static void Tile(StringBuilder sb, string name, string big, string small)
        {
            sb.Append("<div class=\"tile\"><span>").Append(Esc(name)).Append("</span><b>").Append(Esc(big)).Append("</b><small>").Append(Esc(small)).Append("</small></div>");
        }

        static void SplitRow(StringBuilder sb, string name, float v, float total, float p99)
        {
            sb.Append("<tr><td>").Append(name).Append("</td><td>").Append(F1(v)).Append("</td><td>").Append(F0(total > 0 ? v / total * 100f : 0f)).Append("%</td><td>").Append(F1(p99)).Append("</td></tr>");
        }

        /// The plain-words list at the top: what stands out and what probably causes it.
        void Findings(StringBuilder sb, List<PerfSecond> secs, float sim, float upd, float gui, float ms)
        {
            var notes = new List<string>();
            float other = Math.Max(0f, ms - sim - upd - gui);
            string biggest = sim >= upd && sim >= gui && sim >= other ? "simulation" : upd >= gui && upd >= other ? "update" : gui >= other ? "UI drawing" : "rendering / GPU / v-sync";
            notes.Add("Most of each frame goes to <b>" + biggest + "</b> (" + F0(Math.Max(Math.Max(sim, upd), Math.Max(gui, other)) / Math.Max(0.01f, ms) * 100f) + "%).");
            int hitches = Hitches;
            if (hitches > 0)
            {
                int gcHitch = 0, simHitch = 0, guiHitch = 0, otherHitch = 0;
                foreach (var f in Frames)
                    if (f.Ms > HitchMs)
                    {
                        if (f.Gc) gcHitch++;
                        float o = f.Ms - f.SimMs - f.UpdMs - f.GuiMs;
                        if (f.SimMs >= f.Ms * 0.5f) simHitch++;
                        else if (f.GuiMs >= f.Ms * 0.5f) guiHitch++;
                        else if (o >= f.Ms * 0.5f) otherHitch++;
                    }
                if (gcHitch * 4 >= hitches)
                    notes.Add(gcHitch + " of " + hitches + " hitches landed on a <b>garbage collection</b>: cutting allocations per frame would help.");
                if (simHitch * 4 >= hitches)
                    notes.Add(simHitch + " of " + hitches + " hitches were mostly <b>simulation</b> (several fixed steps catching up, or a heavy step).");
                if (guiHitch * 4 >= hitches)
                    notes.Add(guiHitch + " of " + hitches + " hitches were mostly <b>UI drawing</b>.");
                if (otherHitch * 4 >= hitches)
                    notes.Add(otherHitch + " of " + hitches + " hitches were outside the game's code: <b>rendering, the GPU or the system</b> (another program, a driver, loading).");
            }
            // How much the frame rate falls with a crowd.
            var calm = Frames.FindAll(f => f.Load.Running && f.Load.Shots < 100);
            var busy = Frames.FindAll(f => f.Load.Running && f.Load.Shots >= 500);
            if (calm.Count > 60 && busy.Count > 60)
            {
                float a = LowOf(calm.ConvertAll(f => f.Ms), 1f), b = LowOf(busy.ConvertAll(f => f.Ms), 1f);
                if (b < a * 0.8f)
                    notes.Add("With 500+ shots in the air the frame rate falls from " + F0(a) + " to <b>" + F0(b) + " fps</b>.");
                else
                    notes.Add("Crowds barely matter: " + F0(a) + " fps calm, " + F0(b) + " fps with 500+ shots.");
            }
            string vs = InfoOf("V-sync");
            float refresh = 0f;
            float.TryParse((InfoOf("Refresh rate") ?? "").Replace(" Hz", ""), NumberStyles.Float, Inv, out refresh);
            if (vs != null && vs != "Off" && refresh > 0f && Math.Abs(AvgFps - refresh) < refresh * 0.06f)
                notes.Add("The frame rate sits at the screen's " + F0(refresh) + " Hz: <b>v-sync caps it</b>, so the PC has room to spare.");
            if (secs.Count > 20)
            {
                float early = 0f, late = 0f;
                int k = Math.Min(10, secs.Count / 4);
                for (int i = 0; i < k; i++) { early += secs[i].Mem; late += secs[secs.Count - 1 - i].Mem; }
                early /= k; late /= k;
                if (late > early * 1.5f && late - early > 50f)
                    notes.Add("Managed memory grew from " + F0(early) + " to <b>" + F0(late) + " MB</b> over the capture: possibly a leak.");
            }
            sb.Append("<section class=\"findings\"><h2>Findings</h2><ul>");
            foreach (var n in notes)
                sb.Append("<li>").Append(n).Append("</li>");
            sb.Append("</ul></section>");
        }

        string InfoOf(string key)
        {
            foreach (var kv in Info)
                if (kv.Key == key)
                    return kv.Value;
            return null;
        }

        // --- SVG charts ---------------------------------------------------------------------------

        const float W = 960f, H = 220f, PadL = 60f, PadR = 10f, PadT = 10f, PadB = 24f;

        static float X(float t, float dur) => PadL + (W - PadL - PadR) * (dur <= 0f ? 0f : Math.Min(1f, t / dur));
        static float Y(float v, float max) => PadT + (H - PadT - PadB) * (1f - Math.Min(1f, Math.Max(0f, v / max)));
        static string P(float v) => v.ToString("0.#", Inv);

        static float NiceMax(float v)
        {
            float[] steps = { 8, 12, 20, 40, 60, 80, 100, 120, 160, 200, 240, 320, 400, 600, 800, 1000, 1200, 1600, 2000, 3200, 4000, 6000, 8000, 10000 };
            foreach (float s in steps)
                if (v <= s)
                    return s;
            return (float)Math.Ceiling(v / 10000f) * 10000f;
        }

        static void Frame(StringBuilder sb, float max, float dur, string unit)
        {
            sb.Append("<svg viewBox=\"0 0 ").Append(P(W)).Append(' ').Append(P(H)).Append("\" class=\"chart\" role=\"img\">");
            for (int i = 0; i <= 4; i++)
            {
                float v = max * i / 4f, y = Y(v, max);
                sb.Append("<line class=\"grid\" x1=\"").Append(P(PadL)).Append("\" x2=\"").Append(P(W - PadR)).Append("\" y1=\"").Append(P(y)).Append("\" y2=\"").Append(P(y)).Append("\"/>");
                sb.Append("<text class=\"ax\" x=\"").Append(P(PadL - 6)).Append("\" y=\"").Append(P(y + 4)).Append("\" text-anchor=\"end\">").Append(F0(v)).Append(i == 4 ? unit : "").Append("</text>");
            }
            int ticks = Math.Max(1, Math.Min(10, (int)(dur / 30f)));
            float step = dur / ticks;
            for (int i = 0; i <= ticks; i++)
            {
                float t = step * i;
                sb.Append("<text class=\"ax\" x=\"").Append(P(X(t, dur))).Append("\" y=\"").Append(P(H - 6)).Append("\" text-anchor=\"middle\">").Append(Clock(t)).Append("</text>");
            }
        }

        void Marks_(StringBuilder sb, float dur)
        {
            foreach (var m in Marks)
            {
                float x = X(m.T, dur);
                sb.Append("<g class=\"mark m-").Append(m.Kind).Append("\"><line x1=\"").Append(P(x)).Append("\" x2=\"").Append(P(x)).Append("\" y1=\"").Append(P(PadT)).Append("\" y2=\"").Append(P(H - PadB)).Append("\"/>")
                  .Append("<text x=\"").Append(P(x + 3)).Append("\" y=\"").Append(P(PadT + 10)).Append("\">").Append(Esc(m.Label)).Append("</text><title>").Append(Clock(m.T)).Append(' ').Append(Esc(m.Label)).Append("</title></g>");
            }
        }

        static void Line(StringBuilder sb, List<PerfSecond> secs, float dur, float max, Func<PerfSecond, float> get, string cls)
        {
            if (secs.Count == 0)
                return;
            sb.Append("<polyline class=\"").Append(cls).Append("\" points=\"");
            foreach (var s in secs)
                sb.Append(P(X(s.T + 0.5f, dur))).Append(',').Append(P(Y(get(s), max))).Append(' ');
            sb.Append("\"/>");
        }

        void FpsChart(StringBuilder sb, List<PerfSecond> secs, float dur)
        {
            float top = 0f;
            foreach (var s in secs) top = Math.Max(top, s.Fps);
            float max = NiceMax(top * 1.05f);
            Frame(sb, max, dur, " fps");
            // The slowest frame of each second as a band under the average.
            sb.Append("<polygon class=\"band\" points=\"");
            foreach (var s in secs) sb.Append(P(X(s.T + 0.5f, dur))).Append(',').Append(P(Y(s.Fps, max))).Append(' ');
            for (int i = secs.Count - 1; i >= 0; i--) sb.Append(P(X(secs[i].T + 0.5f, dur))).Append(',').Append(P(Y(1000f / Math.Max(1f, secs[i].MaxMs), max))).Append(' ');
            sb.Append("\"/>");
            foreach (float y in new[] { 30f, 60f })
                if (y < max)
                    sb.Append("<line class=\"ref\" x1=\"").Append(P(PadL)).Append("\" x2=\"").Append(P(W - PadR)).Append("\" y1=\"").Append(P(Y(y, max))).Append("\" y2=\"").Append(P(Y(y, max))).Append("\"/>");
            Line(sb, secs, dur, max, s => s.Fps, "fps");
            foreach (var f in Frames)
                if (f.Ms > HitchMs)
                {
                    float x = X(f.T, dur);
                    sb.Append("<line class=\"hitch\" x1=\"").Append(P(x)).Append("\" x2=\"").Append(P(x)).Append("\" y1=\"").Append(P(H - PadB)).Append("\" y2=\"").Append(P(H - PadB - 8)).Append("\"><title>")
                      .Append(Clock(f.T)).Append(" · ").Append(F0(f.Ms)).Append(" ms</title></line>");
                }
            Marks_(sb, dur);
            sb.Append("</svg>");
        }

        void SplitChart(StringBuilder sb, List<PerfSecond> secs, float dur)
        {
            float top = 0f;
            foreach (var s in secs) top = Math.Max(top, s.AvgMs);
            float max = NiceMax(top * 1.1f);
            Frame(sb, max, dur, " ms");
            // Stacked areas: sim, + update, + gui, + other (= the whole frame).
            Area(sb, secs, dur, max, s => 0f, s => s.Sim, "a-sim");
            Area(sb, secs, dur, max, s => s.Sim, s => s.Sim + s.Upd, "a-upd");
            Area(sb, secs, dur, max, s => s.Sim + s.Upd, s => s.Sim + s.Upd + s.Gui, "a-gui");
            Area(sb, secs, dur, max, s => s.Sim + s.Upd + s.Gui, s => Math.Max(s.Sim + s.Upd + s.Gui, s.AvgMs), "a-oth");
            Marks_(sb, dur);
            sb.Append("</svg>");
        }

        static void Area(StringBuilder sb, List<PerfSecond> secs, float dur, float max, Func<PerfSecond, float> lo, Func<PerfSecond, float> hi, string cls)
        {
            if (secs.Count == 0)
                return;
            sb.Append("<polygon class=\"").Append(cls).Append("\" points=\"");
            foreach (var s in secs) sb.Append(P(X(s.T + 0.5f, dur))).Append(',').Append(P(Y(hi(s), max))).Append(' ');
            for (int i = secs.Count - 1; i >= 0; i--) sb.Append(P(X(secs[i].T + 0.5f, dur))).Append(',').Append(P(Y(lo(secs[i]), max))).Append(' ');
            sb.Append("\"/>");
        }

        void LoadChart(StringBuilder sb, List<PerfSecond> secs, float dur)
        {
            float top = 0f;
            foreach (var s in secs) top = Math.Max(top, Math.Max(s.Shots, Math.Max(s.Enemies, s.Effects)));
            float max = NiceMax(Math.Max(10f, top * 1.05f));
            Frame(sb, max, dur, "");
            Line(sb, secs, dur, max, s => s.Shots, "l-sh");
            Line(sb, secs, dur, max, s => s.Effects, "l-fx");
            Line(sb, secs, dur, max, s => s.Enemies, "l-en");
            Marks_(sb, dur);
            sb.Append("</svg>");
        }

        void MemoryChart(StringBuilder sb, List<PerfSecond> secs, float dur)
        {
            float top = 0f;
            foreach (var s in secs) top = Math.Max(top, s.Mem);
            float max = NiceMax(Math.Max(10f, top * 1.1f));
            sb.Append("<section><h2>Memory and garbage collection</h2><p class=\"note\">The managed heap (C# objects) each second; amber ticks are collections, each a likely small stall.</p>");
            Frame(sb, max, dur, " MB");
            Line(sb, secs, dur, max, s => s.Mem, "l-mem");
            foreach (var f in Frames)
                if (f.Gc)
                {
                    float x = X(f.T, dur);
                    sb.Append("<line class=\"gc\" x1=\"").Append(P(x)).Append("\" x2=\"").Append(P(x)).Append("\" y1=\"").Append(P(H - PadB)).Append("\" y2=\"").Append(P(H - PadB - 8)).Append("\"/>");
                }
            sb.Append("</svg></section>");
        }

        static readonly float[] HistEdges = { 4, 8, 12, 17, 25, 33, 50, 100 };

        void Histogram(StringBuilder sb)
        {
            var counts = new int[HistEdges.Length + 1];
            foreach (var f in Frames)
            {
                int b = 0;
                while (b < HistEdges.Length && f.Ms >= HistEdges[b]) b++;
                counts[b]++;
            }
            int most = 1;
            foreach (int c in counts) most = Math.Max(most, c);
            sb.Append("<table class=\"hist\">");
            for (int b = 0; b < counts.Length; b++)
            {
                string range = b == 0 ? "under " + F0(HistEdges[0]) + " ms" : b == HistEdges.Length ? F0(HistEdges[b - 1]) + "+ ms" : F0(HistEdges[b - 1]) + "-" + F0(HistEdges[b]) + " ms";
                string fps = b == HistEdges.Length ? "under " + F0(1000f / HistEdges[b - 1]) + " fps" : b == 0 ? F0(1000f / HistEdges[0]) + "+ fps" : F0(1000f / HistEdges[b]) + "-" + F0(1000f / HistEdges[b - 1]) + " fps";
                float pct = counts[b] * 100f / Frames.Count;
                string cls = b >= 6 ? "bad" : b >= 5 ? "warn" : "ok";
                sb.Append("<tr><th>").Append(range).Append("<small>").Append(fps).Append("</small></th><td><div class=\"bar ").Append(cls).Append("\" style=\"width:")
                  .Append(P(counts[b] * 100f / most)).Append("%\"></div></td><td class=\"num\">").Append(pct < 0.1f && counts[b] > 0 ? "<0.1" : F1(pct)).Append("%</td></tr>");
            }
            sb.Append("</table>");
        }

        static readonly int[] ShotEdges = { 50, 150, 300, 500, 800, 1200 };

        void LoadTable(StringBuilder sb)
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
            sb.Append("<table class=\"grid\"><tr><th>Shots</th><th>Time</th><th>Avg FPS</th><th>1% low</th></tr>");
            int any = 0;
            for (int b = 0; b < groups.Length; b++)
            {
                var g = groups[b];
                if (g.Count == 0)
                    continue;
                any++;
                double sum = 0;
                foreach (float m in g) sum += m;
                string range = b == 0 ? "0-" + (ShotEdges[0] - 1) : b == ShotEdges.Length ? ShotEdges[b - 1] + "+" : ShotEdges[b - 1] + "-" + (ShotEdges[b] - 1);
                sb.Append("<tr><td>").Append(range).Append("</td><td>").Append(Clock((float)(sum / 1000.0))).Append("</td><td>").Append(F0((float)(1000.0 * g.Count / sum)))
                  .Append("</td><td>").Append(F0(LowOf(g, 0.01f))).Append("</td></tr>");
            }
            if (any == 0)
                sb.Append("<tr><td colspan=\"4\">No frames in a run.</td></tr>");
            sb.Append("</table>");
        }

        void WaveTable(StringBuilder sb)
        {
            var rows = new SortedDictionary<int, List<PerfFrame>>();
            foreach (var f in Frames)
                if (f.Load.Running && f.Load.State == MatchState.Fighting)
                {
                    if (!rows.TryGetValue(f.Load.Wave, out var l))
                        rows[f.Load.Wave] = l = new List<PerfFrame>();
                    l.Add(f);
                }
            if (rows.Count == 0)
                return;
            sb.Append("<section><h2>By wave</h2><table class=\"grid\"><tr><th>Wave</th><th>Fighting</th><th>Avg FPS</th><th>1% low</th><th>Worst frame</th><th>Hitches</th><th>Avg enemies</th><th>Peak shots</th></tr>");
            foreach (var kv in rows)
            {
                var l = kv.Value;
                double sum = 0, en = 0;
                float worst = 0f;
                int hitch = 0, peak = 0;
                foreach (var f in l)
                {
                    sum += f.Ms; en += f.Load.Enemies;
                    worst = Math.Max(worst, f.Ms);
                    if (f.Ms > HitchMs) hitch++;
                    peak = Math.Max(peak, f.Load.Shots);
                }
                float fps = (float)(1000.0 * l.Count / sum), low = LowOf(l.ConvertAll(f => f.Ms), 0.01f);
                sb.Append("<tr><td>").Append(kv.Key).Append("</td><td>").Append(Clock((float)(sum / 1000.0))).Append("</td><td class=\"").Append(Grade(fps)).Append("\">").Append(F0(fps))
                  .Append("</td><td class=\"").Append(Grade(low)).Append("\">").Append(F0(low)).Append("</td><td>").Append(F0(worst)).Append(" ms</td><td>").Append(hitch)
                  .Append("</td><td>").Append(F0((float)(en / l.Count))).Append("</td><td>").Append(peak).Append("</td></tr>");
            }
            sb.Append("</table></section>");
        }

        static string Grade(float fps) => fps >= 55f ? "ok" : fps >= 30f ? "warn" : "bad";

        void HitchTable(StringBuilder sb)
        {
            var worst = Frames.FindAll(f => f.Ms > HitchMs);
            if (worst.Count == 0)
                return;
            worst.Sort((a, b) => b.Ms.CompareTo(a.Ms));
            sb.Append("<section><h2>Worst hitches</h2><table class=\"grid\"><tr><th>When</th><th>Frame</th><th>Sim</th><th>Update</th><th>UI</th><th>Other</th><th>GC</th><th>Wave</th><th>Enemies</th><th>Shots</th><th>Nearby event</th></tr>");
            for (int i = 0; i < Math.Min(15, worst.Count); i++)
            {
                var f = worst[i];
                float o = Math.Max(0f, f.Ms - f.SimMs - f.UpdMs - f.GuiMs);
                string near = "";
                float best = 3f;
                foreach (var m in Marks)
                    if (Math.Abs(m.T - f.T) < best)
                    {
                        best = Math.Abs(m.T - f.T);
                        near = m.Label + " (" + (m.T <= f.T ? "+" : "-") + F1(best) + " s)";
                    }
                sb.Append("<tr><td>").Append(Clock(f.T)).Append("</td><td class=\"bad\">").Append(F0(f.Ms)).Append(" ms</td><td>").Append(F1(f.SimMs)).Append("</td><td>").Append(F1(f.UpdMs))
                  .Append("</td><td>").Append(F1(f.GuiMs)).Append("</td><td>").Append(F1(o)).Append("</td><td>").Append(f.Gc ? "yes" : "").Append("</td><td>").Append(f.Load.Running ? f.Load.Wave.ToString(Inv) : "menu")
                  .Append("</td><td>").Append(f.Load.Enemies).Append("</td><td>").Append(f.Load.Shots).Append("</td><td>").Append(Esc(near)).Append("</td></tr>");
            }
            sb.Append("</table></section>");
        }

        const string Css =
            ":root{--bg:#0e1116;--panel:#161b22;--line:#2a313c;--ink:#e6edf3;--dim:#8b949e;--acc:#56d4ff;--ok:#3fb950;--warn:#e3b341;--bad:#f85149;--sim:#56d4ff;--upd:#a371f7;--gui:#e3b341;--oth:#3a4250}"
            + "@media (prefers-color-scheme:light){:root{--bg:#f6f8fa;--panel:#fff;--line:#d0d7de;--ink:#1f2328;--dim:#59636e;--acc:#0969da;--oth:#d0d7de}}"
            + "*{box-sizing:border-box}body{margin:0;background:var(--bg);color:var(--ink);font:14px/1.5 system-ui,-apple-system,Segoe UI,Roboto,sans-serif}"
            + "main{max-width:1000px;margin:0 auto;padding:24px 16px 48px}h1{margin:0;font-size:26px}h2{font-size:16px;margin:0 0 6px}.sub,.note,footer{color:var(--dim)}.note{margin:0 0 8px;font-size:13px}"
            + "header{display:flex;justify-content:space-between;align-items:center;gap:16px;flex-wrap:wrap;margin-bottom:16px}"
            + ".verdict{padding:10px 16px;border-radius:10px;border:1px solid var(--line);background:var(--panel);display:flex;flex-direction:column}.verdict b{font-size:20px}.verdict span{color:var(--dim);font-size:13px}"
            + ".v-smooth b{color:var(--ok)}.v-ok b{color:var(--warn)}.v-rough b,.v-empty b{color:var(--bad)}"
            + "section{background:var(--panel);border:1px solid var(--line);border-radius:10px;padding:14px 16px;margin:12px 0}"
            + ".tiles{display:grid;grid-template-columns:repeat(auto-fit,minmax(150px,1fr));gap:10px;background:none;border:0;padding:0}"
            + ".tile{background:var(--panel);border:1px solid var(--line);border-radius:10px;padding:10px 12px;display:flex;flex-direction:column}.tile span{color:var(--dim);font-size:12px}.tile b{font-size:24px}.tile small{color:var(--dim);font-size:12px}"
            + ".findings ul{margin:0;padding-left:20px}.findings li{margin:3px 0}"
            + ".two{display:grid;grid-template-columns:1fr 1fr;gap:20px}@media (max-width:700px){.two{grid-template-columns:1fr}}"
            + "svg.chart{width:100%;height:auto;display:block}.grid line,line.grid{stroke:var(--line);stroke-width:1}.ax{fill:var(--dim);font-size:11px}"
            + "polyline{fill:none;stroke-width:1.6;stroke-linejoin:round}.fps{stroke:var(--acc)}.band{fill:var(--acc);opacity:.18}.ref{stroke:var(--dim);stroke-dasharray:2 4}"
            + ".hitch{stroke:var(--bad);stroke-width:1.5}.gc{stroke:var(--warn);stroke-width:1.5}.l-sh{stroke:var(--bad)}.l-en{stroke:var(--acc)}.l-fx{stroke:var(--upd)}.l-mem{stroke:var(--ok)}"
            + ".a-sim{fill:var(--sim);opacity:.85}.a-upd{fill:var(--upd);opacity:.85}.a-gui{fill:var(--gui);opacity:.85}.a-oth{fill:var(--oth)}"
            + ".mark line{stroke:var(--dim);stroke-dasharray:3 3}.mark text{fill:var(--dim);font-size:10px}.m-boss line{stroke:var(--bad)}.m-boss text{fill:var(--bad)}.m-storm line{stroke:var(--warn)}"
            + "i.k{display:inline-block;width:10px;height:10px;border-radius:2px;margin:0 4px 0 6px;vertical-align:-1px}.k.sim{background:var(--sim)}.k.upd{background:var(--upd)}.k.gui{background:var(--gui)}.k.oth{background:var(--oth)}.k.en{background:var(--acc)}.k.sh{background:var(--bad)}.k.fx{background:var(--upd)}"
            + "table{border-collapse:collapse;width:100%;font-variant-numeric:tabular-nums}th,td{text-align:left;padding:4px 8px;border-bottom:1px solid var(--line);font-size:13px}th{color:var(--dim);font-weight:600}"
            + "section{overflow-x:auto}.hist th{white-space:nowrap;width:1%}.hist small{display:block;font-weight:400;font-size:11px}.hist td{border:0}.num{text-align:right;width:1%;white-space:nowrap}"
            + ".bar{height:14px;border-radius:3px;min-width:1px}.bar.ok{background:var(--ok)}.bar.warn{background:var(--warn)}.bar.bad{background:var(--bad)}"
            + "td.ok{color:var(--ok)}td.warn{color:var(--warn)}td.bad{color:var(--bad)}.split{max-width:460px;margin-top:10px}.info th{width:30%}"
            + "pre{margin:0;white-space:pre-wrap;font-size:13px}footer{font-size:12px;margin-top:16px}";
    }

    public partial class Game
    {
        /// What the performance recorder notes with each frame (PerfRecorder.cs).
        public PerfLoad PerfLoadNow()
        {
            var l = new PerfLoad
            {
                Enemies = Enemies.Count, Shots = Bullets.Count, Minions = Minions.Count, Effects = Effects.Count,
                Players = Players.Count, Wave = Wave, State = State, Running = Running, Paused = Paused,
            };
            foreach (var b in Bullets.Values)
                if (b.Owner == 0)
                    l.EnemyShots++;
            foreach (var e in Enemies.Values)
                if (e.Def.IsBoss && e.Hp > 0f)
                {
                    l.Boss = e.Def.Name ?? "Boss";
                    break;
                }
            return l;
        }
    }
}
