using System; using System.Reflection; using Arena; using UnityEngine;
// The Boss Lab (BossLabUi.cs, BossLabLook.cs): modes `labsetup` (the setup screen) and `lab` (a live lab fight with the lab bar,
// the bots' debug overlay, labels and, with flags, the graphs, a heatmap or the end card).
//   shot.sh x labsetup [LABBOSS=<0-9>]
//   shot.sh x lab 20 25 3 [LABBOSS=<0-9>] [LABALL=1 overlay on every bot] [LABHEAT=1|2|3] [LABGRAPHS=1] [LABEND=1] [LABDEBUG=0]
//   (wave = the lab's "after wave", seconds of fight before the shot, players = seats)
static partial class Shot {
  static BossLab shotLab;

  /// Main, mode lab: the fight is a real BossLab on the host (bots in every seat) instead of the usual run.
  static bool LabShotSetup() {
    if ((args.Length > 4 ? args[4] : "") != "lab") return false;
    NetPeer.Loopback = true;
    int boss = int.Parse(Environment.GetEnvironmentVariable("LABBOSS") ?? "0");
    shotLab = new BossLab { Quick = true, QuickBoss = Defs.Bosses[boss], Wave = wave > 0 ? wave : 20, PlayerCount = Math.Max(1, Math.Min(3, players)), Seed = 5, BotDebug = Environment.GetEnvironmentVariable("LABDEBUG") != "0" };
    shotLab.Seats[0].Role = Role.Tank; shotLab.Seats[1].Role = Role.Dps; shotLab.Seats[2].Role = Role.Healer; shotLab.Seats[2].Kit = Kit.Elementalist;
    host = new Session();
    shotLab.Start(host, 7400);
    others = new System.Collections.Generic.List<Session>();
    for (int s = 1; s < shotLab.SeatCount; s++) others.Add(shotLab.SessionOf(s));
    for (int i = 0; i < 900 && shotLab.FightTime <= 0f; i++) { Step(host); foreach (var c in others) Step(c); shotLab.Watch(1f / 60f); }
    return true;
  }

  /// Each frame of the run-up: the lab keeps score (samples, marks).
  static void LabShotWatch() { if (shotLab != null) shotLab.Watch(1f / 60f); }

  /// After the app is made: hand it the lab, as LabStart would have.
  static void LabShotApp() {
    if (shotLab == null) return;
    typeof(ArenaApp).GetField("lab", f2).SetValue(app, shotLab);
    set("labHome", host);
    set("labDebugAll", Environment.GetEnvironmentVariable("LABALL") != null);
    set("labDebug", Environment.GetEnvironmentVariable("LABDEBUG") != "0");
    if (Environment.GetEnvironmentVariable("LABHEAT") != null) set("labHeat", int.Parse(Environment.GetEnvironmentVariable("LABHEAT")));
    set("labGraphs", Environment.GetEnvironmentVariable("LABGRAPHS") != null);
    if (Environment.GetEnvironmentVariable("LABEND") != null) shotLab.Outcome = LabOutcome.Won;
  }

  static void LabShotDraw() {
    Event.current.type = EventType.Repaint; set("glMaterial", new Material(null)); GL.ToUi = true;
    if (mode == "labsetup") {
      int boss = int.Parse(Environment.GetEnvironmentVariable("LABBOSS") ?? "0");
      set("labBoss", boss);
      typeof(ArenaApp).GetMethod("InitLabScreen", f2).Invoke(app, null);
      typeof(ArenaApp).GetMethod("DrawLabSetup", f2).Invoke(app, null);
    } else {
      typeof(ArenaApp).GetMethod("DrawHud", f2).Invoke(app, null);
      typeof(ArenaApp).GetMethod("DrawLabHud", f2).Invoke(app, null);
    }
    GL.ToUi = false;
  }
}
