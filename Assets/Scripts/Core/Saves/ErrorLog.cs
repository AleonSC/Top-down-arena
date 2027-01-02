using System;
using System.Collections.Generic;
using System.Text;

namespace Arena
{
    /// The error log the F1 dock's ERRORS sheet shows (Game/ErrorLogUi.cs): errors, exceptions and warnings as they're logged,
    /// the same message folded into one entry with a count, the newest `Kept` entries. Thread safe (Unity logs from any thread).
    public static class ErrorLog
    {
        public enum Kind { Warning, Error, Exception }

        public sealed class Entry
        {
            public Kind Kind;
            public string Message = "", Stack = "";
            public int Count = 1;
            public float First, Last;  // when (seconds since start), first and latest time
        }

        public const int Kept = 200;
        static readonly List<Entry> entries = new List<Entry>();
        static readonly object gate = new object();

        /// Entries added since the sheet last looked (`MarkSeen`), errors and exceptions only: the dock's key goes red with it.
        public static int Unseen { get; private set; }
        public static int Errors { get; private set; }    // errors and exceptions, counting repeats
        public static int Warnings { get; private set; }  // counting repeats

        public static void Add(Kind kind, string message, string stack, float time)
        {
            message = message ?? "";
            stack = stack ?? "";
            lock (gate)
            {
                if (kind == Kind.Warning)
                    Warnings++;
                else
                {
                    Errors++;
                    Unseen++;
                }
                for (int i = entries.Count - 1; i >= 0; i--)
                {
                    var e = entries[i];
                    if (e.Kind == kind && e.Message == message && e.Stack == stack)
                    {
                        e.Count++;
                        e.Last = time;
                        entries.RemoveAt(i);
                        entries.Add(e);  // the newest at the end
                        return;
                    }
                }
                entries.Add(new Entry { Kind = kind, Message = message, Stack = stack, First = time, Last = time });
                if (entries.Count > Kept)
                    entries.RemoveAt(0);
            }
        }

        /// A copy, newest first; warnings left out unless asked for.
        public static List<Entry> Snapshot(bool warnings)
        {
            var list = new List<Entry>();
            lock (gate)
                for (int i = entries.Count - 1; i >= 0; i--)
                    if (warnings || entries[i].Kind != Kind.Warning)
                        list.Add(entries[i]);
            return list;
        }

        public static void MarkSeen()
        {
            lock (gate)
                Unseen = 0;
        }

        public static void Clear()
        {
            lock (gate)
            {
                entries.Clear();
                Unseen = Errors = Warnings = 0;
            }
        }

        /// The entries as text (for COPY ALL and SAVE): kind, count, times, message, then its stack.
        public static string Text(IEnumerable<Entry> list)
        {
            var sb = new StringBuilder();
            foreach (var e in list)
            {
                sb.Append('[').Append(KindWord(e.Kind)).Append(']');
                if (e.Count > 1)
                    sb.Append(" x").Append(e.Count);
                sb.Append("  ").Append(Clock(e.First));
                if (e.Count > 1)
                    sb.Append(" - ").Append(Clock(e.Last));
                sb.Append('\n').Append(e.Message.TrimEnd()).Append('\n');
                if (e.Stack.Trim().Length > 0)
                    sb.Append(e.Stack.TrimEnd()).Append('\n');
                sb.Append('\n');
            }
            return sb.ToString();
        }

        public static string KindWord(Kind k) => k == Kind.Exception ? "EXCEPTION" : k == Kind.Error ? "ERROR" : "WARNING";

        /// m:ss since start.
        public static string Clock(float t)
        {
            int s = Math.Max(0, (int)t);
            return (s / 60) + ":" + (s % 60).ToString("00");
        }
    }
}
