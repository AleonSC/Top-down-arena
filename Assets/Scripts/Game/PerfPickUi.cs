using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Arena
{
    /// Shift+F3: the Compare captures window. Lists every saved performance capture (newest first: date, length, average
    /// FPS, 1% low, verdict), each with an A and a B key; A is the baseline (before), B the one judged (after). COMPARE
    /// makes the comparison page (PerfReportUi.cs PerfCompare); SWAP, OPEN FOLDER, CLOSE / Esc. A modal tool screen
    /// (UiScreens.cs), so the game's keys and clicks are held while it's up. Docs/PerfReport.md.
    public partial class ArenaApp
    {
        UiScreen screenPerfPick;
        List<PerfRecorder.PerfCapture> perfCaps = new List<PerfRecorder.PerfCapture>();
        int perfPickA = -1, perfPickB = -1, perfPickScroll;

        UiScreen PerfPickScreen => screenPerfPick ?? (screenPerfPick = new UiScreen("perfPick", DrawPerfPick));

        void PerfPickToggle()
        {
            if (PerfPickScreen.IsOpen)
            {
                CloseScreen(PerfPickScreen);
                return;
            }
            PerfPickRefresh();
            OpenScreen(PerfPickScreen);
        }

        /// Read the folder again; A = the second newest and B = the newest by default (the usual before / after).
        void PerfPickRefresh()
        {
            try { perfCaps = PerfRecorder.Catalog(PerfDir); }
            catch (Exception e) { perfCaps = new List<PerfRecorder.PerfCapture>(); perfError = e.Message; }
            perfPickB = perfCaps.Count > 0 ? 0 : -1;
            perfPickA = perfCaps.Count > 1 ? 1 : -1;
            perfPickScroll = 0;
        }

        static Color PerfVerdictColor(string v) => v == "Smooth" ? CrtStyle.Good : v == "OK" ? CrtStyle.Gold : CrtStyle.HudDanger;

        static string PerfLen(float secs) => ((int)secs / 60) + ":" + ((int)secs % 60).ToString("00");

        void DrawPerfPick()
        {
            bool calm = FxCalm;
            var box = new Rect(W * 0.5f - 380f, H * 0.5f - 250f, 760f, 500f);
            DkPanel(box);
            DkTitle(new Rect(box.x + 24f, box.y + 16f, 400f, 30f), "COMPARE CAPTURES", 20);
            Ui.Label(new Rect(box.x + 24f, box.y + 44f, box.width - 48f, 18f),
                "Pick A (before) and B (after). Newest first; F3 records a new capture.", 11, CrtStyle.Muted);

            // The list.
            var list = new Rect(box.x + 20f, box.y + 86f, box.width - 40f, 330f);
            DkSub(list);
            const float rowH = 42f;
            int visible = Mathf.FloorToInt((list.height - 8f) / rowH);
            int maxScroll = Math.Max(0, perfCaps.Count - visible);
            if (Event.current.type == EventType.ScrollWheel && list.Contains(Event.current.mousePosition))
            {
                perfPickScroll += Event.current.delta.y > 0f ? 1 : -1;
                Event.current.Use();
            }
            perfPickScroll = Mathf.Clamp(perfPickScroll, 0, maxScroll);
            if (perfCaps.Count < 2)
                Ui.Label(new Rect(list.x, list.y, list.width, list.height),
                    perfCaps.Count == 0 ? "No captures yet: press F3 to start one and F3 again to stop." : "One capture so far: record another with F3 to compare.",
                    13, CrtStyle.Muted, TextAnchor.MiddleCenter);
            else
            {
                float hx = list.x + 6f + 104f, hy = list.y - 16f;
                string[] heads = { "WHEN", "LENGTH", "AVG FPS", "1% LOW", "VERDICT" };
                float[] at = { 0f, 150f, 220f, 300f, 380f };
                for (int h = 0; h < heads.Length; h++)
                    Ui.Label(new Rect(hx + at[h], hy, 90f, 14f), heads[h], 9, CrtStyle.Muted, TextAnchor.MiddleLeft, true);
            }
            for (int k = 0; k < visible && perfPickScroll + k < perfCaps.Count; k++)
            {
                int i = perfPickScroll + k;
                var c = perfCaps[i];
                var row = new Rect(list.x + 6f, list.y + 6f + k * rowH, list.width - 12f, rowH - 4f);
                bool isA = i == perfPickA, isB = i == perfPickB;
                if (isA || isB)
                    DkBox(row, isB ? CrtStyle.Ink : CrtStyle.Gold, 0.7f);
                if (DkKey(new Rect(row.x + 6f, row.y + 5f, 40f, row.height - 10f), "A", isA, calm, size: 13, rawSize: true, accent: CrtStyle.Gold))
                {
                    if (perfPickB == i) perfPickB = perfPickA;
                    perfPickA = i;
                }
                if (DkKey(new Rect(row.x + 52f, row.y + 5f, 40f, row.height - 10f), "B", isB, calm, size: 13, rawSize: true))
                {
                    if (perfPickA == i) perfPickA = perfPickB;
                    perfPickB = i;
                }
                float x = row.x + 104f;
                Ui.Label(new Rect(x, row.y, 150f, row.height), c.StartedAt == default(DateTime) ? c.Name : c.StartedAt.ToString("MMM d  HH:mm"), 13, Color.white, TextAnchor.MiddleLeft, true);
                Ui.Label(new Rect(x + 150f, row.y, 70f, row.height), PerfLen(c.Seconds), 13, CrtStyle.Muted);
                Ui.Label(new Rect(x + 220f, row.y, 80f, row.height), Mathf.RoundToInt(c.AvgFps).ToString(), 13, Color.white, TextAnchor.MiddleLeft, true);
                Ui.Label(new Rect(x + 300f, row.y, 80f, row.height), Mathf.RoundToInt(c.Low1) + " fps", 13, CrtStyle.Muted);
                Ui.Label(new Rect(x + 380f, row.y, 90f, row.height), c.Verdict.ToUpperInvariant(), 11, PerfVerdictColor(c.Verdict), TextAnchor.MiddleLeft, true);
                if (isA || isB)
                    Ui.Label(new Rect(row.xMax - 90f, row.y, 80f, row.height), isA ? "BEFORE" : "AFTER", 10, isB ? CrtStyle.Ink : CrtStyle.Gold, TextAnchor.MiddleRight, true);
            }
            if (maxScroll > 0)
                Ui.Label(new Rect(list.x, list.yMax + 2f, list.width - 6f, 14f), (perfPickScroll + 1) + "-" + Math.Min(perfCaps.Count, perfPickScroll + visible) + " of " + perfCaps.Count + "  · scroll for more", 9, CrtStyle.Muted, TextAnchor.MiddleRight);

            // The keys.
            bool ready = perfPickA >= 0 && perfPickB >= 0 && perfPickA != perfPickB && perfPickA < perfCaps.Count && perfPickB < perfCaps.Count;
            float ky = box.yMax - 60f;
            if (DkKey(new Rect(box.x + 24f, ky, 200f, 40f), "COMPARE A → B", false, calm, size: 15, rawSize: true, locked: !ready, accent: CrtStyle.Gold) && ready)
            {
                PerfCompare(perfCaps[perfPickA].Path, perfCaps[perfPickB].Path);
                CloseScreen(PerfPickScreen);
            }
            if (DkKey(new Rect(box.x + 236f, ky, 110f, 40f), "SWAP", false, calm, size: 13, rawSize: true, locked: !ready) && ready)
            {
                int t = perfPickA;
                perfPickA = perfPickB;
                perfPickB = t;
            }
            if (DkKey(new Rect(box.x + 358f, ky, 150f, 40f), "OPEN FOLDER", false, calm, size: 13, rawSize: true))
            {
                try { Directory.CreateDirectory(PerfDir); } catch (Exception) { }
                Application.OpenURL("file:///" + PerfDir.Replace('\\', '/'));
            }
            if (DkKey(new Rect(box.xMax - 134f, ky, 110f, 40f), "CLOSE", false, calm, size: 13, rawSize: true))
                CloseScreen(PerfPickScreen);
        }
    }
}
