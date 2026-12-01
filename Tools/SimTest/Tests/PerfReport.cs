using System;
using System.IO;
using System.Linq;
using Arena;

// The performance report (Core/PerfRecorder.cs; F3 in Game/PerfReportUi.cs). First a made-up capture: 60 s at 120 fps with
// a hitch every 2 s (half on a GC), a crowd of shots in the second half, a wave and a boss: the numbers, the verdict,
// marks, the per-second points and the page's sections. Then a real solo run recorded frame by frame.
static partial class Program
{
    static void PerfReportTest(float dt)
    {
        var rec = new PerfRecorder();
        rec.Start(10.0, new DateTime(2026, 12, 1, 12, 0, 0));
        double t = 10.0;
        int gc = 0, frame = 0;
        while (t < 70.0)
        {
            double s = t - 10.0;
            bool hitch = frame % 240 == 239;
            float ms = hitch ? 80f : s >= 30.0 ? 12f : 8f;  // 125 fps, 83 in the crowd, an 80 ms hitch every ~2 s
            if (hitch && frame % 480 == 479) gc++;
            t += ms / 1000.0;
            var load = new PerfLoad { Running = true, State = MatchState.Fighting, Wave = s < 20.0 ? 1 : 2, Enemies = 20, Shots = s >= 30.0 ? 600 : 40, EnemyShots = s >= 30.0 ? 500 : 30, Effects = 10, Boss = s >= 45.0 ? "Warden" : null };
            rec.AddFrame(t, ms / 1000f, ms * 0.3f, 0.5f, hitch ? 1f : 1.5f, gc, (100 + frame / 100) * 1024L * 1024L, load);
            frame++;
        }
        rec.Stop(t);
        rec.Info.Add(new System.Collections.Generic.KeyValuePair<string, string>("CPU", "Test CPU"));
        var secs = rec.PerSecond();
        string why;
        string verdict = rec.Verdict(out why);
        Console.WriteLine("  perf: {0} frames, avg {1:0} fps, 1% low {2:0}, median {3:0.0} ms, p99 {4:0.0} ms, {5} hitches, {6} GCs, {7} seconds, marks {8}; {9} ({10})",
            rec.Frames.Count, rec.AvgFps, rec.FpsLow(0.01f), rec.FrameMsAt(0.5f), rec.FrameMsAt(0.99f), rec.Hitches, rec.GcCount, secs.Count, string.Join(", ", rec.Marks.Select(m => m.Label)), verdict, why);
        Check(rec.AvgFps > 85f && rec.AvgFps < 115f, "the average frame rate");
        Check(Math.Abs(rec.FpsLow(0.001f) - 12.5f) < 0.1f && rec.FpsLow(0.01f) > 20f && rec.FpsLow(0.01f) < 30f && Math.Abs(rec.FrameMsAt(0.99f) - 12f) < 0.01f, "the 0.1% low is the 80 ms hitches, the 1% low mixes in the crowd's 12 ms frames");
        Check(rec.Hitches > 20 && rec.GcCount > 10 && rec.GcCount <= rec.Hitches, "hitches and collections counted");
        Check(verdict == "Rough", "a 1% low under 30 is Rough");
        Check(secs.Count >= 59 && secs.Count <= 61 && secs.Any(x => x.Hitches > 0) && secs[5].Shots < 100 && secs[50].Shots > 500, "one point a second, with the load");
        Check(rec.Marks.Any(m => m.Label == "Wave 2") && rec.Marks.Any(m => m.Label == "Warden") && rec.Marks.Any(m => m.Kind == "storm"), "the wave, the boss and the bullet storm are marked");
        string html = rec.Html("Test build");
        foreach (var part in new[] { "<!doctype html>", "Rough", "Findings", "garbage collection", "500+ shots", "Frame rate", "Where the time goes", "By wave", "Worst hitches", "Memory and garbage collection", "Test CPU", "<svg", "</html>" })
            Check(html.Contains(part), "the report has " + part);
        Check(!html.Contains("<script") && !html.Contains("http"), "the page is self-contained (no scripts, nothing fetched)");
        Check(!html.Contains("NaN") && !html.Contains("Infinity"), "no broken numbers");
        string sample = Environment.GetEnvironmentVariable("PERF_HTML");  // PERF_HTML=/path/x.html: keep the sample page to look at
        if (!string.IsNullOrEmpty(sample))
            File.WriteAllText(sample, html);

        // --- CSV and comparing -------------------------------------------------------------------
        rec.Title = "Test, \"build\" 2";
        rec.Info.Add(new System.Collections.Generic.KeyValuePair<string, string>("GPU", "Old GPU, 2 GB"));
        string csv = rec.ToCsv();
        var back = PerfRecorder.FromCsv(csv);
        Check(csv.StartsWith(PerfRecorder.CsvMagic) && csv.Contains(PerfRecorder.CsvColumns) && csv.Split('\n').Length > rec.Frames.Count, "the CSV has a header, the columns and a row a frame");
        Check(back != null && back.Frames.Count == rec.Frames.Count && back.Marks.Count == rec.Marks.Count && back.Title == rec.Title && back.StartedAt == rec.StartedAt, "it loads back: frames, marks, the title (with a comma and quotes), the start");
        Check(back != null && Math.Abs(back.AvgFps - rec.AvgFps) < 0.5f && back.Hitches == rec.Hitches && back.GcCount == rec.GcCount && Math.Abs(back.Seconds(back.Stopped) - rec.Seconds(rec.Stopped)) < 0.01f, "with the same numbers");
        Check(back != null && back.Frames[100].Load.Wave == rec.Frames[100].Load.Wave && back.Frames[rec.Frames.Count - 1].Load.Boss == "Warden" && back.Info.Count == 2 && back.Info[1].Value == "Old GPU, 2 GB", "the load, the boss and the system lines");
        Check(PerfRecorder.FromCsv("t,frame_ms\n1,2") == null, "a file that isn't a capture is refused");
        // B: the same fight 30% quicker and without the GC hitches, on a different GPU.
        var fast = new PerfRecorder();
        fast.Start(0, new DateTime(2026, 12, 1, 13, 0, 0));
        double tb = 0;
        for (int i = 0; i < rec.Frames.Count; i++)
        {
            var f = rec.Frames[i];
            float ms = f.Ms > PerfRecorder.HitchMs ? 20f : f.Ms * 0.7f;
            tb += ms / 1000.0;
            fast.AddFrame(tb, ms / 1000f, f.SimMs * 0.7f, f.UpdMs, f.GuiMs, 0, 90L << 20, f.Load);
        }
        fast.Stop(tb);
        fast.Info.Add(new System.Collections.Generic.KeyValuePair<string, string>("GPU", "New GPU"));
        string cmp = PerfRecorder.CompareHtml(back, PerfRecorder.FromCsv(fast.ToCsv()), "perf-before", "perf-after");
        foreach (var part in new[] { "Performance comparison", "B is faster", "1% low", "Where the time goes", "By wave", "By shots in the air", "GPU</b> differs", "perf-before", "</html>" })
            Check(cmp.Contains(part), "the comparison has " + part);
        Check(!cmp.Contains("NaN") && !cmp.Contains("Infinity") && !cmp.Contains("<script"), "the comparison is clean and self-contained");
        Check(PerfRecorder.CompareHtml(fast, rec, "a", "b").Contains("B is slower"), "and the other way round reads slower");
        string cmpSample = Environment.GetEnvironmentVariable("PERF_COMPARE_HTML");
        if (!string.IsNullOrEmpty(cmpSample))
            File.WriteAllText(cmpSample, cmp);
        string dir = Path.Combine(Path.GetTempPath(), "perftest-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        Check(PerfRecorder.NewestTwo(dir) == null, "fewer than two captures: nothing to compare");
        foreach (var n in new[] { "perf-20261201-120000.csv", "perf-20261201-090000.csv", "perf-20261130-235959.csv", "compare-x.html" })
            File.WriteAllText(Path.Combine(dir, n), csv);
        var two = PerfRecorder.NewestTwo(dir);
        Check(two != null && Path.GetFileName(two[0]) == "perf-20261201-090000.csv" && Path.GetFileName(two[1]) == "perf-20261201-120000.csv", "Shift+F3 picks the two newest, older first");
        // The picker's list: newest first, from the "#" lines; a CSV from before the Summary line is read whole; junk skipped.
        File.WriteAllText(Path.Combine(dir, "perf-20261201-130000.csv"), fast.ToCsv());
        var lines = new System.Collections.Generic.List<string>(csv.Split('\n'));
        lines.RemoveAll(l => l.StartsWith("# Summary"));
        File.WriteAllText(Path.Combine(dir, "perf-20261201-090000.csv"), string.Join("\n", lines));
        File.WriteAllText(Path.Combine(dir, "perf-20261202-000000.csv"), "not a capture");
        var cat = PerfRecorder.Catalog(dir);
        Console.WriteLine("  perf catalog: " + string.Join(", ", cat.Select(c => c.Name + " " + c.AvgFps.ToString("0") + "/" + c.Low1.ToString("0") + " " + c.Verdict)));
        Check(cat.Count == 4 && cat[0].Name == "perf-20261201-130000" && cat[3].Name == "perf-20261130-235959", "every capture listed, newest first, the junk file skipped");
        Check(Math.Abs(cat[0].AvgFps - fast.AvgFps) < 0.5f && cat[0].Frames == fast.Frames.Count && cat[0].Verdict == fast.Verdict(out why) && cat[0].StartedAt == fast.StartedAt, "a line's numbers come from the Summary");
        var old = cat.First(c => c.Name == "perf-20261201-090000");
        Check(Math.Abs(old.AvgFps - rec.AvgFps) < 0.5f && old.Verdict == "Rough" && old.Title == rec.Title, "an older CSV without it is read whole");
        Directory.Delete(dir, true);

        // A smooth capture reads Smooth; an empty one doesn't break.
        var calm = new PerfRecorder();
        calm.Start(0, DateTime.Now);
        for (int i = 1; i <= 600; i++) calm.AddFrame(i / 60.0, 1 / 60f, 2f, 0.5f, 1f, 0, 50L << 20, new PerfLoad());
        calm.Stop(10.0);
        Check(calm.Verdict(out why) == "Smooth" && Math.Abs(calm.AvgFps - 60f) < 0.5f, "a steady 60 fps is Smooth");
        var empty = new PerfRecorder();
        empty.Start(0, DateTime.Now);
        empty.Stop(1);
        Check(empty.Verdict(out why) == "Empty" && empty.Html("x").Contains("No frames"), "an empty capture still makes a page");

        // --- A real run --------------------------------------------------------------------
        var host = HostAs(new Session { AutoStart = 1 }, nextPort++, false, "Solo", Role.Dps, 0, 0, Kit.Soldier);
        var g = host.Game;
        host.StartMatch();
        g.DevSetGod(1, true);
        var live = new PerfRecorder();
        double now = 0;
        live.Start(now, DateTime.Now);
        for (int f = 0; f < 20 / dt; f++)
        {
            host.Poll();
            g.FixedStep(dt, new PlayerInput { Fire = true, AimAt = new V2(400f, 400f) });
            now += dt;
            live.AddFrame(now, dt, 1f, 0.2f, 0.5f, GC.CollectionCount(0), GC.GetTotalMemory(false), g.PerfLoadNow());
        }
        live.Stop(now);
        var last = live.Frames[live.Frames.Count - 1].Load;
        Console.WriteLine("  perf live: {0} frames, wave {1}, {2} enemies, {3} shots, marks {4}", live.Frames.Count, last.Wave, last.Enemies, last.Shots, string.Join(", ", live.Marks.Select(m => m.Label)));
        Check(Math.Abs(live.Frames.Count - 20 / dt) < 2 && live.Frames.Any(x => x.Load.Running && x.Load.Enemies > 0 && x.Load.Shots > 0), "a real run's load is recorded");
        Check(live.Html("Live").Contains("By wave"), "and makes a report");
        host.Leave("");
    }
}
