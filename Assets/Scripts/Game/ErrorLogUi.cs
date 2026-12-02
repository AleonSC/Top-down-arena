using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Arena
{
    /// The F1 dock's error log (the ERRORS key, `devSheet` 8): every error, exception and warning Unity logs, caught from the start
    /// (`HookErrorLog`) into `ErrorLog` (Core/ErrorLog.cs). The key turns red with new errors; the sheet lists them newest first,
    /// repeats folded with a count; click one for its stack. COPY / COPY ALL to the clipboard, SAVE to errorlog.txt, CLEAR.
    public partial class ArenaApp
    {
        static System.Diagnostics.Stopwatch errClock;
        int errShow = 0;                 // 0 errors only, 1 warnings too
        float errScroll;
        ErrorLog.Entry errOpen;          // the expanded entry
        string errNote = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void HookErrorLog()
        {
            Application.logMessageReceivedThreaded -= OnUnityLog;
            Application.logMessageReceivedThreaded += OnUnityLog;
            errClock = System.Diagnostics.Stopwatch.StartNew();
            ErrorLog.Clear();
        }

        /// Any thread: Time can't be read off the main one, so the stopwatch gives the time.
        static void OnUnityLog(string message, string stack, LogType type)
        {
            if (type == LogType.Log)
                return;
            var kind = type == LogType.Exception ? ErrorLog.Kind.Exception : type == LogType.Warning ? ErrorLog.Kind.Warning : ErrorLog.Kind.Error;
            ErrorLog.Add(kind, message, stack, errClock != null ? (float)errClock.Elapsed.TotalSeconds : 0f);
        }

        /// The pinned key: ERRORS and the count, red while there are errors the sheet hasn't shown.
        void DrawErrorLogKey(Rect r)
        {
            int n = ErrorLog.Errors;
            bool fresh = ErrorLog.Unseen > 0 && devSheet != 8;
            string text = n > 0 ? "ERRORS " + (n > 999 ? "999+" : n.ToString()) : "ERRORS";
            if (DkKey(r, text, fresh ? CrtStyle.Danger : Ui.Neutral, devSheet == 8, 13))
                devSheet = devSheet == 8 ? 0 : 8;
        }

        static Color ErrColor(ErrorLog.Kind k) => k == ErrorLog.Kind.Warning ? CrtStyle.Gold : CrtStyle.Danger;

        void DrawErrorLog(Rect body)
        {
            ErrorLog.MarkSeen();
            var list = ErrorLog.Snapshot(errShow == 1);

            // Filters and actions.
            string[] shows = { "ERRORS", "+ WARNINGS" };
            for (int i = 0; i < 2; i++)
                if (DkChoice(new Rect(body.x + i * 118f, body.y, 112f, 30f), shows[i], errShow == i, CrtStyle.Head))
                {
                    errShow = i;
                    errScroll = 0f;
                }
            float bx = body.xMax;
            Func<float, Rect> key = kw => { bx -= kw; var k = new Rect(bx, body.y, kw, 30f); bx -= 6f; return k; };
            if (DkKey(key(80f), "CLEAR", CrtStyle.Danger, false, 12))
            {
                ErrorLog.Clear();
                errOpen = null;
                errNote = "Cleared.";
            }
            if (DkKey(key(80f), "SAVE", Ui.Neutral, false, 12))
                SaveErrorLog(list);
            if (DkKey(key(104f), "COPY ALL", Ui.Neutral, false, 12))
            {
                GUIUtility.systemCopyBuffer = ErrorLog.Text(list);
                errNote = list.Count + " entries copied.";
            }

            string sum = ErrorLog.Errors + " error" + (ErrorLog.Errors == 1 ? "" : "s") + "  ·  " + ErrorLog.Warnings + " warning" + (ErrorLog.Warnings == 1 ? "" : "s")
                + "  ·  repeats folded, newest " + ErrorLog.Kept + " kept";
            Ui.Label(new Rect(body.x, body.y + 36f, body.width, 22f), errNote.Length > 0 ? errNote : sum, 12, CrtStyle.Desc, TextAnchor.MiddleLeft);

            var box = new Rect(body.x, body.y + 64f, body.width, body.yMax - body.y - 64f);
            DkSub(box);
            if (list.Count == 0)
            {
                Ui.Label(new Rect(box.x, box.y + 30f, box.width, 24f), errShow == 0 ? "No errors" : "No errors or warnings", 16, Color.white, TextAnchor.MiddleCenter, true);
                Ui.Label(new Rect(box.x, box.y + 58f, box.width, 40f), "Errors and exceptions show here as they happen, with their stack.", 12, CrtStyle.Desc, TextAnchor.UpperCenter);
                return;
            }
            if (errOpen != null && !list.Contains(errOpen))
                errOpen = null;

            // Rows: a closed one is one line; the open one adds its whole message and stack.
            const float row = 34f;
            float w = box.width - 12f - 8f;
            string openText = errOpen != null ? (errOpen.Message.TrimEnd() + (errOpen.Stack.Trim().Length > 0 ? "\n\n" + errOpen.Stack.TrimEnd() : "")) : "";
            float openH = errOpen != null ? Mathf.Min(2400f, Ui.TextHeight(openText, 11, w - 28f)) + 46f : 0f;
            float total = list.Count * row + (errOpen != null ? openH : 0f) + 8f;
            float maxScroll = Mathf.Max(0f, total - box.height);
            var e = Event.current;
            if (e.type == EventType.ScrollWheel && box.Contains(e.mousePosition))
            {
                errScroll += e.delta.y * 24f;
                e.Use();
            }
            errScroll = Mathf.Clamp(errScroll, 0f, maxScroll);

            ErrorLog.Entry toggle = null;
            GUI.BeginGroup(box);
            float y = 4f - errScroll;
            foreach (var en in list)
            {
                bool open = en == errOpen;
                float h = row - 4f + (open ? openH : 0f);
                if (y + h >= 0f && y <= box.height)
                {
                    var rr = new Rect(6f, y, w, h);
                    var c = ErrColor(en.Kind);
                    DkSub(rr, c.WithAlpha(open ? 0.10f : 0.05f));
                    Ui.Fill(new Rect(rr.x, rr.y, 3f, rr.height), c.WithAlpha(0.85f));
                    var head = new Rect(rr.x, rr.y, rr.width, row - 4f);
                    Ui.Label(new Rect(head.x + 12f, head.y, 84f, head.height), ErrorLog.KindWord(en.Kind), 11, c, TextAnchor.MiddleLeft, true);
                    string first = en.Message.Split('\n')[0].Trim();
                    float tail = 120f;
                    Ui.Label(new Rect(head.x + 96f, head.y, head.width - 96f - tail, head.height), first.Length > 140 ? first.Substring(0, 140) + "..." : first, 12, Color.white, TextAnchor.MiddleLeft);
                    string when = (en.Count > 1 ? "x" + en.Count + "  " : "") + ErrorLog.Clock(en.Last);
                    Ui.Label(new Rect(head.xMax - tail, head.y, tail - 12f, head.height), when, 11, en.Count > 1 ? c : CrtStyle.Desc, TextAnchor.MiddleRight, en.Count > 1);
                    if (open)
                    {
                        var txt = new Rect(rr.x + 14f, head.yMax + 2f, rr.width - 28f, openH - 46f);
                        Ui.Label(txt, openText, 11, CrtStyle.Ink, TextAnchor.UpperLeft, false, true);
                        if (DkKey(new Rect(rr.xMax - 90f, rr.yMax - 34f, 80f, 26f), "COPY", Ui.Neutral, false, 11))
                        {
                            GUIUtility.systemCopyBuffer = ErrorLog.Text(new[] { en });
                            errNote = "Copied.";
                        }
                        Ui.Label(new Rect(rr.x + 14f, rr.yMax - 34f, 300f, 26f), "first " + ErrorLog.Clock(en.First) + "  ·  latest " + ErrorLog.Clock(en.Last), 11, CrtStyle.Desc);
                    }
                    if (e.type == EventType.MouseDown && e.button == 0 && head.Contains(e.mousePosition))
                    {
                        toggle = en;
                        e.Use();
                    }
                }
                y += h + 4f;
            }
            GUI.EndGroup();
            if (toggle != null)
            {
                errOpen = errOpen == toggle ? null : toggle;
                errNote = "";
            }
        }

        void SaveErrorLog(List<ErrorLog.Entry> list)
        {
            try
            {
                string dir = Profile.Folder ?? Application.persistentDataPath;
                Directory.CreateDirectory(dir);
                string path = Path.Combine(dir, "errorlog.txt");
                File.WriteAllText(path, ErrorLog.Text(list));
                errNote = "Saved to " + path;
            }
            catch (Exception ex)
            {
                errNote = "Couldn't save: " + ex.Message;
            }
        }
    }
}
