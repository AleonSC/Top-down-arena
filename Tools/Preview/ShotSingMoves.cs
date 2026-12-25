using System; using System.Linq; using Arena;

// The Singularity's moves (Tools/Blender/singularity_moves.py, Views/Models/SingMoves.cs) through the real fight: its rings, lasers, cages, orbs and shards go off as in a game.
// SINGMOVE=<Pull|Collapse|Lasers|Cage|Slingshot|TwinLasers|Hawking|WhiteHole|Split|Last, or ToAccretion|ToSpaghettify, or -Collapse: from the breather before that turn>[,<s into it>[,<deg you stand from it: 90 below>[,<how far>]]]:
// it starts that turn in the middle and plays it that far; clip.sh carries on from there. SINGLOG=1: when in the turn its volleys leave. CAMAT=sing: the camera on it.
// e.g. SINGMOVE=Collapse,0 SINGLOG=1 NINJA=0 VIEW=3d ZOOM=2.6 CAMAT=sing FRAMES=60 CLIPSTEP=2 FPS=30 Tools/Preview/clip.sh collapse hud -50 9 1
static partial class Shot {
  static void SingMoveScene(Player me) {
    string want = Environment.GetEnvironmentVariable("SINGMOVE"); if (want == null) return;
    var ci = System.Globalization.CultureInfo.InvariantCulture; var q = want.Split(','); var g = host.Game;
    float s = q.Length > 1 ? float.Parse(q[1], ci) : 0f, deg = q.Length > 2 ? float.Parse(q[2], ci) : 90f, far = q.Length > 3 ? float.Parse(q[3], ci) : 280f;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Minions.Clear(); g.Zones.Clear(); g.Props.Clear(); g.Effects.Clear(); g.Bot = false;
    bool rest = q[0].StartsWith("-"); if (rest) q[0] = q[0].Substring(1);
    SingTurn turn; if (!Enum.TryParse(q[0], out turn)) turn = q[0] == "ToAccretion" ? SingTurn.Lasers : SingTurn.TwinLasers;
    var turns = (SingTurn[][])typeof(Game).GetField("SingTurns", f2 | System.Reflection.BindingFlags.Static).GetValue(null);
    var stage = (SingStage)Array.FindIndex(turns, l => l.Contains(turn));
    var at = Game.ArenaMid; float face = deg * 0.017453292f;
    var e = movesOf = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", f2).Invoke(g, new object[] { EnemyType.Singularity, at, 0f, 0, false });
    e.Spawning = false; e.SpawnT = 0f; e.Disp = e.Pos = at; e.Facing = 0f; e.TargetId = me.Id;
    e.Hp = e.MaxHp * (stage == SingStage.EventHorizon ? 0.9f : stage == SingStage.Accretion ? 0.5f : stage == SingStage.Spaghettify ? 0.2f : 0.09f);
    foreach (var p in g.Players.Values) p.Pos = p.Disp = at + V2.FromAngle(face) * far;
    // the turn before it, about to end: the game itself begins this one
    int i = Array.IndexOf(turns[(int)stage], turn), n = turns[(int)stage].Length;
    var w = new SingState { Stage = stage, Step = (i + n - 1) % n, Turn = turns[(int)stage][(i + n - 1) % n], TurnT = rest ? 0f : 1f, TurnLen = rest ? 1f : 0.01f, StageT = 8f };
    e.Boss = w;
    if (stage == SingStage.Spaghettify) w.Horizon = 110f;
    if (turn == SingTurn.Last) { w.Horizon = 170f; typeof(Game).GetMethod("EnterSingStage", f2).Invoke(g, new object[] { e, stage }); }
    if (q[0].StartsWith("To")) typeof(Game).GetMethod("StartSingTransition", f2).Invoke(g, new object[] { e, Enum.Parse(typeof(SingStage), q[0].Substring(2)) });
    for (int k = 0; k < Math.Round(s * 60f); k++) SingMoveStep();
  }

  /// A step of it: nobody hurt, its volleys timed.
  static void SingMoveStep() {
    var g = host.Game;
    foreach (var p in g.Players.Values) p.InvulnT = 1f;
    Step(host);
    UnityEngine.Time.time += 1f / 60f; UnityEngine.Time.unscaledTime += 1f / 60f; UnityEngine.Time.frameCount++;
    var w = movesOf.Sing;
    if (Environment.GetEnvironmentVariable("SINGLOG") != "1" || w == null) return;
    int made = g.Bullets.Keys.Count(k => !movesSeen.Contains(k));
    foreach (int k in g.Bullets.Keys) movesSeen.Add(k);
    if (made > 0) Console.Error.WriteLine("volley at " + w.Turn + " " + w.TurnT.ToString("0.000") + ": " + made + " shots");
  }
}
