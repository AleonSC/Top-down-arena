using System;
using System.Diagnostics;
using System.IO;
using UnityEngine;

namespace Arena
{
    /// The performance recorder (F3 starts a capture, F3 again stops it and writes the HTML report, then opens it in the
    /// browser). Times the game's own parts each frame (FixedUpdate = simulation, Update, OnGUI) so the report can split a
    /// frame; the numbers and the page are Core/PerfRecorder.cs. A red REC pill sits at the top while it records.
    /// Docs/PerfReport.md.
    public partial class ArenaApp
    {
        readonly PerfRecorder perf = new PerfRecorder();
        long perfSimTicks, perfUpdStart, perfGuiTicks;
        float perfSimPrev, perfUpdPrev, perfGuiPrev;
        string perfSaved;       // the last report's path, for the note
        string perfNote;        // the note's heading ("Performance report saved ...")
        float perfSavedAt = -99f;
        string perfError;

        static string PerfDir => Path.Combine(Application.persistentDataPath, "PerfReports");

        static float PerfMs(long ticks) => (float)(ticks * 1000.0 / Stopwatch.Frequency);

        /// First thing in Update: the frame that just ended goes to the recorder, and F3.
        void PerfUpdateBegin()
        {
            perfUpdStart = Stopwatch.GetTimestamp();
            float sim = PerfMs(perfSimTicks);  // the fixed steps before this Update belong to this frame: recorded next time
            perfSimTicks = 0;
            if (perf.Recording)
                perf.AddFrame(game.LagNow, Time.unscaledDeltaTime, perfSimPrev, perfUpdPrev, perfGuiPrev, GC.CollectionCount(0), GC.GetTotalMemory(false), game.PerfLoadNow());
            perfSimPrev = sim;
            perfGuiPrev = PerfMs(perfGuiTicks);
            perfGuiTicks = 0;
            if (perf.Full)
                PerfStop();
            if (Input.GetKeyDown(KeyCode.F3) && GUIUtility.keyboardControl == 0)
            {
                if (!perf.Recording && (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)))
                    PerfCompareNewest();
                else if (perf.Recording)
                    PerfStop();
                else
                    PerfStart();
            }
        }

        void PerfUpdateEnd() => perfUpdPrev = PerfMs(Stopwatch.GetTimestamp() - perfUpdStart);

        long PerfMark() => Stopwatch.GetTimestamp();
        void PerfAddSim(long from) => perfSimTicks += Stopwatch.GetTimestamp() - from;
        void PerfAddGui(long from) => perfGuiTicks += Stopwatch.GetTimestamp() - from;

        void PerfStart()
        {
            perf.Start(game.LagNow, DateTime.Now);
            perfError = null;
            perfSavedAt = -99f;
        }

        void PerfStop()
        {
            perf.Stop(game.LagNow);
            PerfInfo();
            if (game.Lag.PingCount > 0 || game.Players.Count > 1)
                perf.NetSummary = game.Lag.Summary(game.LagNow, session.IsHost, LagName);
            try
            {
                string dir = PerfDir;
                Directory.CreateDirectory(dir);
                string stem = Path.Combine(dir, "perf-" + perf.StartedAt.ToString("yyyyMMdd-HHmmss"));
                string path = stem + ".html";
                File.WriteAllText(path, perf.Html("Top-Down Arena " + Application.version + " · protocol " + Session.ProtocolVersion));
                File.WriteAllText(stem + ".csv", perf.ToCsv());  // the raw frames, and what Shift+F3 compares
                perfSaved = path;
                perfNote = "Performance report saved (+ .csv) · opened in your browser";
                Application.OpenURL("file:///" + path.Replace('\\', '/'));
            }
            catch (Exception e)
            {
                perfError = e.Message;
            }
            perfSavedAt = Time.unscaledTime;
        }

        /// Shift+F3: the two newest captures side by side (older = A, newer = B), saved and opened like a report.
        void PerfCompareNewest()
        {
            perfError = null;
            perfSavedAt = Time.unscaledTime;
            try
            {
                var two = PerfRecorder.NewestTwo(PerfDir);
                if (two == null)
                {
                    perfError = "Record two captures with F3 first (they're compared oldest to newest)";
                    return;
                }
                var a = PerfRecorder.FromCsv(File.ReadAllText(two[0]));
                var b = PerfRecorder.FromCsv(File.ReadAllText(two[1]));
                if (a == null || b == null)
                {
                    perfError = "A capture couldn't be read: " + Path.GetFileName(a == null ? two[0] : two[1]);
                    return;
                }
                string na = Path.GetFileNameWithoutExtension(two[0]), nb = Path.GetFileNameWithoutExtension(two[1]);
                string path = Path.Combine(PerfDir, "compare-" + na.Replace("perf-", "") + "-vs-" + nb.Replace("perf-", "") + ".html");
                File.WriteAllText(path, PerfRecorder.CompareHtml(a, b, na, nb));
                perfSaved = path;
                perfNote = "Comparison saved · opened in your browser";
                Application.OpenURL("file:///" + path.Replace('\\', '/'));
            }
            catch (Exception e)
            {
                perfError = e.Message;
            }
        }

        /// The System section: the machine, the window and the settings that bound the frame rate.
        void PerfInfo()
        {
            Action<string, string> Add = (k, v) => perf.Info.Add(new System.Collections.Generic.KeyValuePair<string, string>(k, v));
            Add("Game", "Top-Down Arena " + Application.version + " (protocol " + Session.ProtocolVersion + ", Unity " + Application.unityVersion + ")");
            Add("OS", SystemInfo.operatingSystem);
            Add("CPU", SystemInfo.processorType + " (" + SystemInfo.processorCount + " threads)");
            Add("RAM", (SystemInfo.systemMemorySize / 1024f).ToString("0.#") + " GB");
            Add("GPU", SystemInfo.graphicsDeviceName + " (" + (SystemInfo.graphicsMemorySize / 1024f).ToString("0.#") + " GB, " + SystemInfo.graphicsDeviceVersion + ")");
            Add("Window", Screen.width + " x " + Screen.height + ", " + Screen.fullScreenMode);
            Add("Refresh rate", Screen.currentResolution.refreshRateRatio.value.ToString("0", System.Globalization.CultureInfo.InvariantCulture) + " Hz");
            Add("V-sync", QualitySettings.vSyncCount == 0 ? "Off" : "Every " + (QualitySettings.vSyncCount == 1 ? "" : QualitySettings.vSyncCount + "nd ") + "refresh");
            Add("Frame rate cap", Application.targetFrameRate > 0 ? Application.targetFrameRate + " fps" : "None");
            int ql = QualitySettings.GetQualityLevel();
            Add("Quality level", ql >= 0 && ql < QualitySettings.names.Length ? QualitySettings.names[ql] : ql.ToString());
            Add("Fixed step", (Time.fixedDeltaTime * 1000f).ToString("0.#") + " ms (" + Mathf.RoundToInt(1f / Time.fixedDeltaTime) + " a second)");
            Add("View", ViewName());
            Add("Players", game.Players.Count + (session.Net == null ? " (solo)" : session.IsHost ? " (hosting)" : " (guest)"));
            Add("Mode", game.Running ? game.Mode.ToString() : "menus");
        }

        string ViewName() => viewNow == ViewMode.FirstPerson ? "First person" : viewNow == ViewMode.ThreeD ? "3D" : "Top-down";

        static string PerfClock(float secs) => ((int)secs / 60) + ":" + ((int)secs % 60).ToString("00");

        /// Over everything: the REC pill while recording, then where the report went.
        void DrawPerfRecorder()
        {
            if (perf.Recording)
            {
                var r = new Rect(W * 0.5f - 96f, 6f, 192f, 24f);
                DkHud(r, CrtStyle.HudDanger);
                bool blink = Mathf.Repeat(Time.unscaledTime, 1f) < 0.6f;
                if (blink)
                    Ui.Dot(new Rect(r.x + 10f, r.y + 8f, 8f, 8f), CrtStyle.HudDanger);
                Ui.Label(new Rect(r.x + 24f, r.y, 60f, r.height), "REC " + PerfClock(perf.Seconds(game.LagNow)), 11, CrtStyle.HudDanger, TextAnchor.MiddleLeft, true);
                Ui.Label(new Rect(r.x, r.y, r.width - 10f, r.height), "F3 stop + report", 10, Ui.Muted, TextAnchor.MiddleRight, false);
                return;
            }
            float age = Time.unscaledTime - perfSavedAt;
            if (age > 6f)
                return;
            Ui.Alpha = Mathf.Clamp01((6f - age) / 0.5f);
            var s = new Rect(W * 0.5f - 230f, 6f, 460f, 40f);
            bool ok = perfError == null;
            DkHud(s, ok ? Ui.Good : CrtStyle.HudDanger);
            Ui.Label(new Rect(s.x + 12f, s.y + 3f, s.width - 24f, 18f), ok ? perfNote : "Performance report", 11, ok ? Ui.Good : CrtStyle.HudDanger, TextAnchor.MiddleLeft, true);
            Ui.Label(new Rect(s.x + 12f, s.y + 19f, s.width - 24f, 16f), ok ? perfSaved : perfError, 9, Ui.Muted, TextAnchor.MiddleLeft, false);
            Ui.Alpha = 1f;
        }
    }
}
