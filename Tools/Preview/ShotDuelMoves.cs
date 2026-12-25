using System; using System.Linq; using Arena;

// The Duelist's moves (Tools/Blender/duelist_moves.py, Views/Models/DuelMoves.cs) through the real fight: his volleys, dashes, slashes and decoys go off as in a game.
// DUELMOVE=<Volleys|Lunge|Guard|Blink|Masquerade|Crossing|LungeChain|Salute|Flurry|Last, or Parried (a salute turned aside), ToMasquerade|ToToTheDeath (the 2 s changes), ToLastStand; -<turn>: from the
// breather before it>[,<s into it>[,<deg you stand from him: 90 below>[,<how far>]]]: he starts that turn in the middle and plays it that far; clip.sh carries on from there. On guard he's hit
// four times a second; you step out of a salute's way. DUELLOG=1: when in the turn each shot leaves and each dash starts and ends (or each decoy comes).
// e.g. DUELMOVE=Lunge,0 DUELLOG=1 NINJA=0 VIEW=3d ZOOM=2.4 CAMAT=duel FRAMES=60 CLIPSTEP=2 FPS=30 Tools/Preview/clip.sh lunge hud -50 9 1
static partial class Shot {
  static string duelWant; static float duelClock, duelHit; static DuelDash duelDash; static int duelDecoys;

  static void DuelMoveScene(Player me) {
    string want = Environment.GetEnvironmentVariable("DUELMOVE"); if (want == null) return;
    var ci = System.Globalization.CultureInfo.InvariantCulture; var q = want.Split(','); var g = host.Game;
    float s = q.Length > 1 ? float.Parse(q[1], ci) : 0f, deg = q.Length > 2 ? float.Parse(q[2], ci) : 90f, far = q.Length > 3 ? float.Parse(q[3], ci) : 280f;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Minions.Clear(); g.Zones.Clear(); g.Props.Clear(); g.Effects.Clear(); g.Bot = false;
    bool rest = q[0].StartsWith("-"); if (rest) q[0] = q[0].Substring(1);
    duelWant = q[0];
    DuelTurn turn; if (!Enum.TryParse(q[0], out turn)) turn = q[0] == "Parried" ? DuelTurn.Salute : q[0] == "ToMasquerade" ? DuelTurn.Volleys : q[0] == "ToToTheDeath" ? DuelTurn.LungeChain : q[0] == "ToLastStand" ? DuelTurn.Guard : DuelTurn.Flourish;
    var turns = (DuelTurn[][])typeof(Game).GetField("DuelTurns", f2 | System.Reflection.BindingFlags.Static).GetValue(null);
    var stage = q[0] == "ToLastStand" ? DuelStage.ToTheDeath : (DuelStage)Array.FindIndex(turns, l => l.Contains(turn));
    var at = Game.ArenaMid; float face = deg * 0.017453292f;
    var e = movesOf = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", f2).Invoke(g, new object[] { EnemyType.Duelist, at, 0f, 0, false });
    e.Spawning = false; e.SpawnT = 0f; e.Disp = e.Pos = at; e.Facing = face; e.TargetId = me.Id;
    e.Hp = e.MaxHp * (stage == DuelStage.EnGarde ? 0.9f : stage == DuelStage.Masquerade ? 0.5f : stage == DuelStage.ToTheDeath ? 0.2f : 0.09f);
    var d = new DuelState { Stage = stage }; e.Boss = d;
    foreach (var p in g.Players.Values) p.Pos = p.Disp = at + V2.FromAngle(face) * far;
    typeof(Game).GetMethod("EnterDuelStage", f2).Invoke(g, new object[] { e, stage });
    // the turn before it, about to end: the game itself begins this one
    int i = Array.IndexOf(turns[(int)stage], turn), n = turns[(int)stage].Length;
    if (stage != DuelStage.LastStand) {
      typeof(Game).GetMethod("ClearDuelDecoys", f2).Invoke(g, new object[] { e, false });
      d.Step = (i + n - 1) % n; d.Turn = turns[(int)stage][d.Step]; d.TurnT = rest ? 0f : 1f; d.TurnLen = rest ? 1f : 0.01f; d.Fired = 99;
    }
    if (q[0].StartsWith("ToM") || q[0].StartsWith("ToT")) typeof(Game).GetMethod("StartDuelTransition", f2).Invoke(g, new object[] { e, Enum.Parse(typeof(DuelStage), q[0].Substring(2)) });
    for (int k = 0; k < Math.Round(s * 60f); k++) DuelMoveStep();
  }

  /// Before each step: nobody is hurt, his guard is hit, and you get out of a salute's way (or turn it aside).
  static void DuelMeets() {
    var e = movesOf; var d = e == null ? null : e.Duel; if (d == null) return;
    var g = host.Game;
    foreach (var p in g.Players.Values) p.InvulnT = 1f;
    duelHit += 1f / 60f;
    if (duelWant == "ToLastStand" && d.Stage == DuelStage.ToTheDeath && duelHit > 0.2f) e.Hp = e.MaxHp * 0.09f;
    var parried = typeof(Game).GetMethod("DuelParried", f2);
    if (Game.DuelGuarding(e) && parried != null && d.TurnT > 0.5f && duelHit > 0.25f) { duelHit = 0f; parried.Invoke(g, new object[] { e }); }
    if (d.Dash == DuelDash.Salute && duelDash != DuelDash.Salute && duelWant != "Parried") foreach (var p in g.Players.Values) p.Pos = p.Disp = p.Pos + V2.FromAngle(d.DashAng).Orthogonal() * 130f;
    if (d.Dash == DuelDash.Salute && duelWant == "Parried" && d.DashDone > d.DashLen - 110f) { d.StaggerT = Game.StaggerTime; d.Dash = DuelDash.None; }
    if (Environment.GetEnvironmentVariable("DUELLOG") == "1" && d.Dash != duelDash) Console.Error.WriteLine((d.Dash == DuelDash.None ? "ends " + duelDash : "starts " + d.Dash) + " at " + d.Turn + " " + d.TurnT.ToString("0.000") + " (" + duelClock.ToString("0.00") + ")");
    duelDash = d.Dash;
  }

  static void DuelMoveStep() {
    var g = host.Game; var d = movesOf.Duel;
    DuelMeets(); Step(host); duelClock += 1f / 60f;
    UnityEngine.Time.time += 1f / 60f; UnityEngine.Time.unscaledTime += 1f / 60f; UnityEngine.Time.frameCount++;
    if (Environment.GetEnvironmentVariable("DUELLOG") != "1" || d == null) return;
    int made = g.Bullets.Keys.Count(k => !movesSeen.Contains(k)); foreach (int k in g.Bullets.Keys) movesSeen.Add(k);
    if (made > 0) Console.Error.WriteLine(made + " shots at " + d.Turn + " " + d.TurnT.ToString("0.000") + " (" + duelClock.ToString("0.00") + ")");
    int decoys = g.Enemies.Values.Count(o => o.Type == EnemyType.Decoy); if (decoys != duelDecoys) Console.Error.WriteLine(decoys + " decoys at " + d.Turn + " " + d.TurnT.ToString("0.000")); duelDecoys = decoys;
  }
}
