using System; using System.Linq; using Arena;

// The Warden's moves (Tools/Blender/warden_moves.py, Views/Models/WardenMoves.cs) through the real fight: his guns, gates and gas go off as in a game.
// WARDENMOVE=<Rings|Spiral|Fan|Light|Cross|Rioters|Charge|LastStand|Gas, or ToLockdown|ToRiot|ToLastStand, Blind, Dazed, or -Fan: from the breather before that turn>[,<s into it>[,<deg you stand from him: 90 below>[,<how far>]]]: he starts that turn in the middle
// and plays it that far; clip.sh carries on from there. WARDENLOG=1: when in the turn each volley leaves. CAMAT=warden: the camera on him.
// e.g. WARDENMOVE=Fan,0 WARDENLOG=1 NINJA=0 VIEW=3d ZOOM=3 CAMAT=warden FRAMES=60 CLIPSTEP=2 FPS=30 Tools/Preview/clip.sh fan hud -50 9 1
static partial class Shot {
  static Enemy movesOf;  // (the Warden of that scene, or ShotQueenMoves.cs's Hive Queen, a Reaper of ShotReaperMoves.cs, ShotSingMoves.cs's Singularity, ShotColMoves.cs's Colossus, ShotDuelMoves.cs's Duelist, ShotLichMoves.cs's Lich, ShotHeraldMoves.cs's Storm Herald, ShotDevourMoves.cs's Devourer, or ShotEclipseMoves.cs's Eclipse)
  static readonly System.Collections.Generic.HashSet<int> movesSeen = new System.Collections.Generic.HashSet<int>();

  static void WardenMoveScene(Player me) {
    string want = Environment.GetEnvironmentVariable("WARDENMOVE"); if (want == null) return;
    var ci = System.Globalization.CultureInfo.InvariantCulture; var q = want.Split(','); var g = host.Game;
    float s = q.Length > 1 ? float.Parse(q[1], ci) : 0f, deg = q.Length > 2 ? float.Parse(q[2], ci) : 90f, far = q.Length > 3 ? float.Parse(q[3], ci) : 230f;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Minions.Clear(); g.Zones.Clear(); g.Props.Clear(); g.Effects.Clear(); g.Bot = false;
    bool rest = q[0].StartsWith("-"); if (rest) q[0] = q[0].Substring(1);
    WardenTurn turn; bool plain = Enum.TryParse(q[0], out turn);  // (else: from his first turn)
    if (!plain) turn = q[0] == "ToRiot" ? WardenTurn.Cross : q[0] == "ToLastStand" ? WardenTurn.Rioters : WardenTurn.Rings;
    var stage = turn == WardenTurn.Cross || turn == WardenTurn.Gas ? WardenStage.Lockdown : turn == WardenTurn.Rioters || turn == WardenTurn.Charge ? WardenStage.Riot : turn == WardenTurn.LastStand ? WardenStage.LastStand : WardenStage.Count;
    var stages = (WardenTurn[][])typeof(Game).GetField("StageTurns", f2 | System.Reflection.BindingFlags.Static).GetValue(null);
    var at = Game.ArenaMid; float face = deg * 0.017453292f;
    var e = movesOf = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", f2).Invoke(g, new object[] { EnemyType.Warden, at, 0f, 0, false });
    e.Spawning = false; e.SpawnT = 0f; e.Disp = e.Pos = at; e.Facing = face; e.TargetId = me.Id;
    e.Hp = e.MaxHp * (stage == WardenStage.Count ? 0.9f : stage == WardenStage.Lockdown ? 0.6f : stage == WardenStage.Riot ? 0.25f : 0.09f);
    // the turn before it, about to end: the game itself begins this one
    int i = Array.IndexOf(stages[(int)stage], turn), n = stages[(int)stage].Length;
    e.Warden = new WardenState { Stage = stage, Step = (i + n - 1) % n, Turn = stages[(int)stage][(i + n - 1) % n], TurnT = rest ? 0f : 1f, TurnLen = rest ? 1f : 0.01f };
    foreach (var p in g.Players.Values) p.Pos = p.Disp = at + V2.FromAngle(face) * far;
    if (turn == WardenTurn.LastStand) { typeof(Game).GetMethod("EnterWardenStage", f2).Invoke(g, new object[] { e, stage }); e.Warden.ArmorMax = e.Warden.Armor = e.MaxHp * Game.WardenArmorFrac; }
    if (q[0].StartsWith("To")) typeof(Game).GetMethod("StartWardenTransition", f2).Invoke(g, new object[] { e, Enum.Parse(typeof(WardenStage), q[0].Substring(2)) });
    if (q[0] == "Blind") { e.Warden.ExposedT = Game.ExposeTime; e.Warden.Light = e.Warden.LightDisp = at + V2.FromAngle(face) * 60f; }
    if (q[0] == "Dazed") e.Warden.StunT = Game.WardenStunTime;
    for (int k = 0; k < Math.Round(s * 60f); k++) WardenMoveStep();
  }

  /// A step of it: nobody hurt, his volleys timed.
  static void WardenMoveStep() {
    var g = host.Game;
    foreach (var p in g.Players.Values) p.InvulnT = 1f;
    Step(host);
    UnityEngine.Time.time += 1f / 60f; UnityEngine.Time.unscaledTime += 1f / 60f; UnityEngine.Time.frameCount++;
    if (Environment.GetEnvironmentVariable("WARDENLOG") != "1" || movesOf.Warden == null) return;
    int made = g.Bullets.Keys.Count(k => !movesSeen.Contains(k)); foreach (int k in g.Bullets.Keys) movesSeen.Add(k);
    if (made > 0) Console.Error.WriteLine("volley at " + movesOf.Warden.Turn + " " + movesOf.Warden.TurnT.ToString("0.000") + ": " + made + " shots" + (movesOf.Warden.Dashing ? ", dashing" : ""));
  }
}
