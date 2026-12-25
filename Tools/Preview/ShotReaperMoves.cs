using System; using System.Linq; using Arena;

// The Twin Reapers' moves (Tools/Blender/reaper_moves.py, Views/Models/ReaperMoves.cs) through the real fight: their volleys, reaps and phase changes go off as in a game.
// REAPERMOVE=<Sweep|Lines|Cross|Reap|Spiral|Crossfire|Lasers|Suck|Chase|Trap|Open|Leap, or Fuse|Split, or -Lines: from the breather before that turn>[,<s into it>[,<deg you stand from the middle: 90 below>[,<how far>]]]:
// they start that turn in the middle of the arena and play it that far; clip.sh carries on from there. REAPERLOG=1: when in the turn each volley and swing comes.
// CAMAT=reapers: the camera between them, or on the Dual Reaper; CAMAT=dusk or dawn: on that one. REAPERS=enraged|bond: Dusk's own state.
// e.g. REAPERMOVE=Lines,0 REAPERLOG=1 NINJA=0 VIEW=3d ZOOM=3 CAMAT=dusk FRAMES=60 CLIPSTEP=2 FPS=30 Tools/Preview/clip.sh lines hud -50 9 1
static partial class Shot {
  static bool reaperMoves;

  static void ReaperMoveScene(Player me) {
    string want = Environment.GetEnvironmentVariable("REAPERMOVE"); if (want == null) return;
    var ci = System.Globalization.CultureInfo.InvariantCulture; var q = want.Split(','); var g = host.Game;
    float s = q.Length > 1 ? float.Parse(q[1], ci) : 0f, deg = q.Length > 2 ? float.Parse(q[2], ci) : 90f, far = q.Length > 3 ? float.Parse(q[3], ci) : 260f;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Minions.Clear(); g.Zones.Clear(); g.Props.Clear(); g.Effects.Clear(); g.Bot = false; reaperMoves = true;
    bool rest = q[0].StartsWith("-"); if (rest) q[0] = q[0].Substring(1);
    var turns = (ReaperTurn[][])typeof(Game).GetField("ReaperTurns", f2 | System.Reflection.BindingFlags.Static).GetValue(null);
    ReaperTurn turn; bool plain = Enum.TryParse(q[0], out turn);
    if (!plain) turn = q[0] == "Suck" ? ReaperTurn.Lasers : q[0] == "Fuse" ? ReaperTurn.Sweep : ReaperTurn.Chase;
    var stage = (ReaperStage)Array.FindIndex(turns, l => l.Contains(turn));
    V2 mid = Game.ArenaMid; float face = deg * 0.017453292f, half = turn == ReaperTurn.Crossfire ? 500f : turn == ReaperTurn.Spiral ? 340f : 150f;
    var spawn = typeof(Game).GetMethod("SpawnEnemyAt", f2);
    Func<EnemyType, V2, Enemy> put = (type, at) => {
      var e = (Enemy)spawn.Invoke(g, new object[] { type, at, 0f, 0, false });
      e.Spawning = false; e.SpawnT = 0f; e.Disp = e.Pos = at; e.TargetId = me.Id; e.Facing = (mid + V2.FromAngle(face) * far - at).Angle; return e; };
    foreach (var p in g.Players.Values) p.Pos = p.Disp = mid + V2.FromAngle(face) * far;
    var R = g.Reapers = new ReaperFight { Stage = stage };
    if (stage == ReaperStage.Dual) { movesOf = put(EnemyType.DualReaper, mid); movesOf.MaxHp = 5200f; movesOf.Hp = movesOf.MaxHp * 0.5f; }
    else {
      var a = put(EnemyType.ReaperOfDusk, mid - new V2(half, 0f)); var b = put(EnemyType.ReaperOfDawn, mid + new V2(half, 0f));
      a.Hp = b.Hp = a.MaxHp * (stage == ReaperStage.Twilight ? 0.9f : 0.2f);
      string own = Environment.GetEnvironmentVariable("REAPERS"); if (own == "enraged") a.Phase = 1; if (own == "bond") a.Hp *= 0.6f;
      movesOf = Environment.GetEnvironmentVariable("CAMAT") == "dawn" ? b : a;
    }
    R.MaxA = R.MaxB = 2600f;
    // the turn before it, about to end: the game itself begins this one
    int i = Array.IndexOf(turns[(int)stage], turn), n = turns[(int)stage].Length;
    R.Step = (i + n - 1) % n; R.Turn = turns[(int)stage][R.Step]; R.TurnT = rest ? 0f : 1f; R.TurnLen = rest ? 1f : 0.01f;
    if (turn == ReaperTurn.Reap) { R.Step = n - 1; R.Turn = ReaperTurn.Rest; }
    if (stage == ReaperStage.Dual && turn != ReaperTurn.Lasers) { R.Step = 0; R.Turn = ReaperTurn.Rest; R.Step = 1; R.TurnT = rest ? 0f : 1f; R.TurnLen = rest ? 1f : 0.01f; }
    if (turn == ReaperTurn.Lasers) { R.Step = 2; typeof(Game).GetMethod("NextReaperTurn", f2).Invoke(g, new object[] { R }); }  // (a chase has no end of its own)
    if (q[0] == "Fuse" || q[0] == "Split") typeof(Game).GetMethod("StartReaperChange", f2).Invoke(g, new object[] { R, (byte)(q[0] == "Fuse" ? 1 : 2) });
    if (q[0] == "Suck") { for (int k = 0; k < 90; k++) ReaperMoveStep(); R.TurnT = 11.99f; }
    if (q[0] == "Trap" || q[0] == "Open") { for (int k = 0; k < 60; k++) ReaperMoveStep(); R.Holes.Add(movesOf.Pos + V2.FromAngle(face) * 52f); }
    if (q[0] == "Open") { for (int k = 0; k < 60; k++) ReaperMoveStep(); R.Shield = 0f; R.ShieldFrac = 0f; R.Open = Game.OpenTime; }
    if (q[0] == "Leap") { movesOf.Pos = movesOf.Disp = mid + new V2(220f, 60f); for (int k = 0; k < 30; k++) ReaperMoveStep(); R.Trapped = true; R.Shield = R.ShieldFrac = 0f; R.Open = 0.001f; }
    for (int k = 0; k < Math.Round(s * 60f); k++) ReaperMoveStep();
  }

  /// A step of it: nobody hurt, their volleys and swings timed.
  static void ReaperMoveStep() {
    var g = host.Game;
    foreach (var p in g.Players.Values) p.InvulnT = 1f;
    var was = g.Reapers; float swing = was != null ? was.SwingT : 0f; byte pa = was != null ? was.ReapA.Phase : (byte)0, pb = was != null ? was.ReapB.Phase : (byte)0;
    Step(host);
    UnityEngine.Time.time += 1f / 60f; UnityEngine.Time.unscaledTime += 1f / 60f; UnityEngine.Time.frameCount++;
    var R = g.Reapers;
    if (Environment.GetEnvironmentVariable("REAPERLOG") != "1" || R == null) return;
    string at = R.Turn + " " + R.TurnT.ToString("0.000");
    foreach (var type in new[] { EnemyType.ReaperOfDusk, EnemyType.ReaperOfDawn }) {
      int made = g.Bullets.Count(b => b.Value.Source == type && !movesSeen.Contains(b.Key));
      if (made > 0) Console.Error.WriteLine("volley at " + at + ": " + made + " shots from " + type);
    }
    foreach (int k in g.Bullets.Keys) movesSeen.Add(k);
    if (R.SwingT > swing + 0.5f) Console.Error.WriteLine("swing at " + at);
    if (R.ReapA.Phase != pa) Console.Error.WriteLine("Dusk's reap " + R.ReapA.Phase + " at " + at);
    if (R.ReapB.Phase != pb) Console.Error.WriteLine("Dawn's reap " + R.ReapB.Phase + " at " + at);
  }

  /// Where the camera goes: with one of them, between the two, or on the Dual Reaper (they turn into each other: whichever there is now).
  static V2 ReaperCam() {
    string cam = Environment.GetEnvironmentVariable("CAMAT"); V2 sum = V2.Zero; int n = 0;
    foreach (var e in host.Game.Enemies.Values)
      if (Game.IsReaper(e.Type) && !(cam == "dusk" && e.Type == EnemyType.ReaperOfDawn) && !(cam == "dawn" && e.Type == EnemyType.ReaperOfDusk)) { sum += e.Disp; n++; }
    return n > 0 ? sum / n : Game.ArenaMid;
  }
}
