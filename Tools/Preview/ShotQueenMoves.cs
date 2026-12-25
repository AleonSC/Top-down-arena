using System; using System.Linq; using Arena;

// The Hive Queen's moves (Tools/Blender/queen_moves.py, Views/Models/QueenMoves.cs) through the real fight: her drones, bombers, eggs and rings go off as in a game.
// QUEENMOVE=<Drones|Bombers|Fan|Rings|Eggs|Cells|Spray|Cloud|Dive|Barrage|LastStand, or ToHoneycomb|ToFrenzy, or -Fan: from the breather before that turn>[,<s into it>[,<deg you stand from her: 90 below>[,<how far>]]]:
// she starts that turn in the middle and plays it that far; clip.sh carries on from there. QUEENLOG=1: when in the turn her volleys and bombers leave. CAMAT=queen: the camera on her.
// e.g. QUEENMOVE=Fan,0 QUEENLOG=1 NINJA=0 VIEW=3d ZOOM=3 CAMAT=queen FRAMES=60 CLIPSTEP=2 FPS=30 Tools/Preview/clip.sh fan hud -50 9 1
static partial class Shot {
  static void QueenMoveScene(Player me) {
    string want = Environment.GetEnvironmentVariable("QUEENMOVE"); if (want == null) return;
    var ci = System.Globalization.CultureInfo.InvariantCulture; var q = want.Split(','); var g = host.Game;
    float s = q.Length > 1 ? float.Parse(q[1], ci) : 0f, deg = q.Length > 2 ? float.Parse(q[2], ci) : 90f, far = q.Length > 3 ? float.Parse(q[3], ci) : 230f;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Minions.Clear(); g.Zones.Clear(); g.Props.Clear(); g.Effects.Clear(); g.Bot = false;
    bool rest = q[0].StartsWith("-"); if (rest) q[0] = q[0].Substring(1);
    QueenTurn turn; if (!Enum.TryParse(q[0], out turn)) turn = q[0] == "ToFrenzy" ? QueenTurn.Spray : QueenTurn.Rings;
    var turns = (QueenTurn[][])typeof(Game).GetField("QueenTurns", f2 | System.Reflection.BindingFlags.Static).GetValue(null);
    var stage = (QueenStage)Array.FindIndex(turns, l => l.Contains(turn));
    var at = Game.ArenaMid; float face = deg * 0.017453292f;
    var e = movesOf = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", f2).Invoke(g, new object[] { EnemyType.HiveQueen, at, 0f, 0, false });
    e.Spawning = false; e.SpawnT = 0f; e.Disp = e.Pos = at; e.Facing = face; e.TargetId = me.Id;
    e.Hp = e.MaxHp * (stage == QueenStage.Swarm ? 0.9f : stage == QueenStage.Honeycomb ? 0.6f : stage == QueenStage.Frenzy ? 0.25f : 0.09f);
    // the turn before it, about to end: the game itself begins this one
    int i = Array.IndexOf(turns[(int)stage], turn), n = turns[(int)stage].Length;
    e.Boss = new QueenState { Stage = stage, Step = (i + n - 1) % n, Turn = turns[(int)stage][(i + n - 1) % n], TurnT = rest ? 0f : 1f, TurnLen = rest ? 1f : 0.01f };
    foreach (var p in g.Players.Values) p.Pos = p.Disp = at + V2.FromAngle(face) * far;
    if (turn == QueenTurn.LastStand) typeof(Game).GetMethod("EnterQueenStage", f2).Invoke(g, new object[] { e, stage });
    if (q[0].StartsWith("To")) typeof(Game).GetMethod("StartQueenTransition", f2).Invoke(g, new object[] { e, Enum.Parse(typeof(QueenStage), q[0].Substring(2)) });
    for (int k = 0; k < Math.Round(s * 60f); k++) QueenMoveStep();
  }

  /// A step of it: nobody hurt, her volleys timed.
  static void QueenMoveStep() {
    var g = host.Game;
    foreach (var p in g.Players.Values) p.InvulnT = 1f;
    Step(host);
    UnityEngine.Time.time += 1f / 60f; UnityEngine.Time.unscaledTime += 1f / 60f; UnityEngine.Time.frameCount++;
    var w = movesOf.Queen;
    if (Environment.GetEnvironmentVariable("QUEENLOG") != "1" || w == null) return;
    int made = g.Bullets.Keys.Count(k => !movesSeen.Contains(k)), sent = g.Enemies.Values.Count(o => o.Type == EnemyType.HiveBomber && !movesSeen.Contains(-o.Id));
    foreach (int k in g.Bullets.Keys) movesSeen.Add(k); foreach (var o in g.Enemies.Values) movesSeen.Add(-o.Id);
    if (made + sent > 0) Console.Error.WriteLine("volley at " + w.Turn + " " + w.TurnT.ToString("0.000") + ": " + made + " shots, " + sent + " bombers");
  }
}
