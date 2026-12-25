using System; using System.Linq; using Arena;

// The Devourer's moves (Tools/Blender/devourer_moves.py, Views/Models/DevourMoves.cs) through the real fight: its spirals, bites, rings, breaths, globs, eruptions and sprays go
// off as in a game. DEVOURMOVE=<Rest|Spiral|Snap|Hungry|Inhale|Bile|Burrow|Frenzy|Jaws|Vomit|LastMeal, or Swallow (you, by its first breath), ToGorging|ToRavenous (the 2 s
// changes), ToLastMeal; -<turn>: from the breather before it>[,<s into it>[,<deg you stand from it: 90 below>[,<how far>]]]: it starts that turn where it would be and plays it
// that far; clip.sh carries on from there. DEVOURLOG=1: when in the turn each shot leaves, it lunges, breathes in, dives and comes up, and what is eaten.
// e.g. DEVOURMOVE=Snap,0 DEVOURLOG=1 NINJA=0 VIEW=3d ZOOM=2.4 CAMAT=devourer FRAMES=60 CLIPSTEP=2 FPS=30 Tools/Preview/clip.sh snap hud -50 9 1
static partial class Shot {
  static string devourWant; static float devourClock; static string devourWas = "";

  static void DevourMoveScene(Player me) {
    string want = Environment.GetEnvironmentVariable("DEVOURMOVE"); if (want == null) return;
    var ci = System.Globalization.CultureInfo.InvariantCulture; var q = want.Split(','); var g = host.Game; var stat = f2 | System.Reflection.BindingFlags.Static;
    float s = q.Length > 1 ? float.Parse(q[1], ci) : 0f, deg = q.Length > 2 ? float.Parse(q[2], ci) : 90f, far = q.Length > 3 ? float.Parse(q[3], ci) : 300f;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Minions.Clear(); g.Zones.Clear(); g.Props.Clear(); g.Effects.Clear(); g.Hazards.Clear(); g.Bot = false;
    bool rest = q[0].StartsWith("-"); if (rest) q[0] = q[0].Substring(1);
    devourWant = q[0];
    DevourTurn turn; if (!Enum.TryParse(q[0], out turn)) turn = q[0] == "Swallow" ? DevourTurn.Inhale : q[0] == "ToRavenous" ? DevourTurn.Bile : q[0] == "ToLastMeal" ? DevourTurn.Vomit : DevourTurn.Snap;
    var turns = (DevourTurn[][])typeof(Game).GetField("DevourTurns", stat).GetValue(null);
    var stage = (DevourStage)Array.FindIndex(turns, l => l.Contains(turn));
    var at = stage == DevourStage.LastStand ? Game.ArenaMid : new V2(Game.Width / 2f, 250f); float face = deg * 0.017453292f;
    var e = movesOf = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", f2).Invoke(g, new object[] { EnemyType.Devourer, at, 0f, 0, false });
    e.Spawning = false; e.SpawnT = 0f; e.Facing = face; e.TargetId = me.Id;
    e.Hp = e.MaxHp * (stage == DevourStage.Appetite ? 0.9f : stage == DevourStage.Gorging ? 0.5f : stage == DevourStage.Ravenous ? 0.2f : 0.09f);
    var d = new DevourState { Stage = stage }; e.Boss = d;
    foreach (var p in g.Players.Values) p.Pos = p.Disp = at + V2.FromAngle(face) * far;
    typeof(Game).GetMethod("EnterDevourStage", f2).Invoke(g, new object[] { e, stage });
    e.Pos = e.Disp = at;
    if (stage != DevourStage.LastStand) {  // the turn before it, about to end: the game itself begins this one
      int i = turn == DevourTurn.Rest ? 1 : Array.IndexOf(turns[(int)stage], turn), n = turns[(int)stage].Length;
      d.Step = (i + n - 1) % n; d.Turn = turns[(int)stage][d.Step]; d.TurnT = rest ? 0f : 1f; d.TurnLen = rest ? 1f : 0.01f; d.Fired = 99; d.ActT = 9f;
    }
    if (q[0] == "ToGorging" || q[0] == "ToRavenous") typeof(Game).GetMethod("StartDevourTransition", f2).Invoke(g, new object[] { e, Enum.Parse(typeof(DevourStage), q[0].Substring(2)) });
    for (int k = 0; k < Math.Round(s * 60f); k++) DevourMoveStep();
  }

  /// Before each step: nobody is hurt, and its health waits for the phase that's wanted.
  static void DevourMeets() {
    var e = movesOf; var d = e == null ? null : e.Devour; if (d == null) return;
    var g = host.Game;
    foreach (var p in g.Players.Values) {
      p.InvulnT = 1f;
      if (devourWant != "Swallow" && d.InhaleT > 0f && d.InhaleT < 1.99f) p.Pos = p.Disp = e.Pos + V2.FromAngle(e.Facing) * 330f;  // (holding their ground)
    }
    if (devourWant == "ToLastMeal" && devourClock > 0.4f) e.Hp = e.MaxHp * 0.09f;
    if (Environment.GetEnvironmentVariable("DEVOURLOG") == "1") {
      string now = (d.Lunging ? d.LungeWarn > 0f ? "drawn back" : "lunging" : "-") + ", breath " + (d.InhaleT > 0f) + ", under " + (d.BurrowT > 0f) + ", jaws " + (d.JawsT > 0f) + ", swallowed " + d.SwallowId + ", morsels " + g.Enemies.Values.Count(o => o.Type == EnemyType.Morsel) + ", bile " + g.Patches.Count + "/" + g.Patches.Values.Count(o => !o.Active);
      if (now != devourWas) Console.Error.WriteLine(d.Turn + " " + d.TurnT.ToString("0.000") + " (" + devourClock.ToString("0.00") + "): " + now);
      devourWas = now;
    }
    devourClock += 1f / 60f;
  }

  static void DevourMoveStep() {
    var g = host.Game; var d = movesOf.Devour;
    DevourMeets(); Step(host);
    UnityEngine.Time.time += 1f / 60f; UnityEngine.Time.unscaledTime += 1f / 60f; UnityEngine.Time.frameCount++;
    if (Environment.GetEnvironmentVariable("DEVOURLOG") != "1" || d == null) return;
    int made = g.Bullets.Keys.Count(k => !movesSeen.Contains(k)); foreach (int k in g.Bullets.Keys) movesSeen.Add(k);
    if (made > 0) Console.Error.WriteLine(made + " shots at " + d.Turn + " " + d.TurnT.ToString("0.000") + " (" + devourClock.ToString("0.00") + ")");
  }
}
