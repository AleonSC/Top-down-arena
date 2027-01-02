using System; using System.Collections.Generic; using System.Diagnostics; using System.Linq; using System.Reflection; using System.Threading;
// PERFWHERE=<from s> with PERFRUN and PERFGPU=1: where the drawing's time goes. A thread looks at the drawing one's stack every few ms from that second of
// the run on, and prints each method's share: with all it calls (WITH), and by itself (SELF).
static class Where {
  static volatile bool on, stop; static Thread drawing, watch; static int looks;
  static readonly Dictionary<string, int> with = new Dictionary<string, int>(), self = new Dictionary<string, int>();
  public static void On() { if (watch == null) { drawing = Thread.CurrentThread; watch = new Thread(Watch) { IsBackground = true }; watch.Start(); } on = true; }
  public static void Off() { on = false; }
  static void Watch() {
    var stacks = typeof(Thread).GetMethod("Mono_GetStackTraces", BindingFlags.NonPublic | BindingFlags.Static); var seen = new HashSet<string>();
    while (!stop) {
      Thread.Sleep(3); if (!on) continue;
      StackTrace st; if (!((Dictionary<Thread, StackTrace>)stacks.Invoke(null, null)).TryGetValue(drawing, out st)) continue;
      seen.Clear(); string first = null; bool world = false; var names = new List<string>();
      for (int i = 0; i < st.FrameCount; i++) { var m = st.GetFrame(i).GetMethod(); if (m == null || m.Name.StartsWith("__icall_wrapper")) continue; if (m.Name == "DrawWorld") { world = true; break; } string n = (m.DeclaringType == null ? "" : m.DeclaringType.Name + ".") + m.Name; if (first == null) first = n; names.Add(n); }
      if (!world) continue;
      looks++; foreach (var n in names) if (seen.Add(n)) Count(with, n); if (first != null) Count(self, first);
    }
  }
  static void Count(Dictionary<string, int> to, string n) { int c; to.TryGetValue(n, out c); to[n] = c + 1; }
  public static void Report(double msAFrame) {
    if (watch == null) return; on = false; stop = true; watch.Join();
    Console.WriteLine("WHERE {0} looks, {1:0.00} ms a frame", looks, msAFrame);
    foreach (var kv in with.OrderByDescending(k => k.Value).Take(110)) Console.WriteLine("WITH {0,5:0.00} ms {1,5:0.0}% {2}", msAFrame * kv.Value / looks, 100.0 * kv.Value / looks, kv.Key);
    foreach (var kv in self.OrderByDescending(k => k.Value).Take(40)) Console.WriteLine("SELF {0,5:0.00} ms {1,5:0.0}% {2}", msAFrame * kv.Value / looks, 100.0 * kv.Value / looks, kv.Key);
  }
}
