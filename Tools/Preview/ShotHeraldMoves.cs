using System; using System.Linq; using Arena;

// The Storm Herald's moves (Tools/Blender/herald_moves.py, Views/Models/HeraldMoves.cs) through the real fight: his strikes, rods, rings, volleys, balls and storm fronts go
// off as in a game. HERALDMOVE=<Rest|Strikes|Rods|Thunderclap|Crosswind|BallLightning|Downburst|StormFront|StrikeRain|RodCage|Eye, or Mark (the Conductor), ToGale|ToSupercell (the
// 2 s changes), ToLastStand; -<turn>: from the breather before it>[,<s into it>[,<deg you stand from him: 90 below>[,<how far>]]]: he starts that turn where he would be and
// plays it that far; clip.sh carries on from there. HERALDWIND=1: the Gale's wind the other way.
// HERALDLOG=1: when in the turn each shot leaves, strikes are marked and land, rods fall, arcs flicker and fire, balls appear and the Conductor is marked.
// e.g. HERALDMOVE=Strikes,0 HERALDLOG=1 NINJA=0 VIEW=3d ZOOM=2.4 CAMAT=herald FRAMES=60 CLIPSTEP=2 FPS=30 Tools/Preview/clip.sh strikes hud -50 9 1
static partial class Shot {
  static string heraldWant; static float heraldClock; static string heraldWas = "";

  static void HeraldMoveScene(Player me) {
    string want = Environment.GetEnvironmentVariable("HERALDMOVE"); if (want == null) return;
    var ci = System.Globalization.CultureInfo.InvariantCulture; var q = want.Split(','); var g = host.Game; var stat = f2 | System.Reflection.BindingFlags.Static;
    float s = q.Length > 1 ? float.Parse(q[1], ci) : 0f, deg = q.Length > 2 ? float.Parse(q[2], ci) : 90f, far = q.Length > 3 ? float.Parse(q[3], ci) : 300f;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Minions.Clear(); g.Zones.Clear(); g.Props.Clear(); g.Effects.Clear(); g.Hazards.Clear(); g.Bot = false;
    bool rest = q[0].StartsWith("-"); if (rest) q[0] = q[0].Substring(1);
    heraldWant = q[0];
    HeraldTurn turn; if (!Enum.TryParse(q[0], out turn)) turn = q[0] == "Mark" ? HeraldTurn.StormFront : q[0] == "ToSupercell" ? HeraldTurn.Crosswind : q[0] == "ToLastStand" ? HeraldTurn.StrikeRain : HeraldTurn.Strikes;
    var turns = (HeraldTurn[][])typeof(Game).GetField("HeraldTurns", stat).GetValue(null);
    var stage = (HeraldStage)Array.FindIndex(turns, l => l.Contains(turn));
    var at = stage == HeraldStage.LastStand ? Game.ArenaMid : new V2(Game.Width / 2f, 150f); float face = deg * 0.017453292f;
    var e = movesOf = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", f2).Invoke(g, new object[] { EnemyType.StormHerald, at, 0f, 0, false });
    e.Spawning = false; e.SpawnT = 0f; e.Facing = face; e.TargetId = me.Id;
    e.Hp = e.MaxHp * (stage == HeraldStage.Gathering ? 0.9f : stage == HeraldStage.Gale ? 0.5f : stage == HeraldStage.Supercell ? 0.2f : 0.09f);
    var d = new HeraldState { Stage = stage }; e.Boss = d;
    foreach (var p in g.Players.Values) p.Pos = p.Disp = at + V2.FromAngle(face) * far;
    typeof(Game).GetMethod("EnterHeraldStage", f2).Invoke(g, new object[] { e, stage });
    e.Pos = e.Disp = at;
    if (Environment.GetEnvironmentVariable("HERALDWIND") == "1") d.Wind = -d.Wind;
    if (stage != HeraldStage.LastStand) {  // the turn before it, about to end: the game itself begins this one
      int i = turn == HeraldTurn.Rest ? 1 : Array.IndexOf(turns[(int)stage], turn), n = turns[(int)stage].Length;
      d.Step = (i + n - 1) % n; d.Turn = turns[(int)stage][d.Step]; d.TurnT = rest ? 0f : 1f; d.TurnLen = rest ? 1f : 0.01f; d.Fired = 99; d.ActT = 9f;
    }
    if (q[0] == "Mark") d.CondWait = 0.5f;
    if (q[0] == "ToGale" || q[0] == "ToSupercell") typeof(Game).GetMethod("StartHeraldTransition", f2).Invoke(g, new object[] { e, Enum.Parse(typeof(HeraldStage), q[0].Substring(2)) });
    for (int k = 0; k < Math.Round(s * 60f); k++) HeraldMoveStep();
  }

  /// Before each step: nobody is hurt, and his health waits for the phase that's wanted.
  static void HeraldMeets() {
    var e = movesOf; var d = e == null ? null : e.Herald; if (d == null) return;
    var g = host.Game;
    foreach (var p in g.Players.Values) p.InvulnT = 1f;
    if (heraldWant == "ToLastStand" && heraldClock > 0.4f) e.Hp = e.MaxHp * 0.09f;
    if (Environment.GetEnvironmentVariable("HERALDLOG") == "1") {
      string now = "strikes " + g.Hazards.Count + ", rods " + d.Rods.Count(r => r.Fall > 0f) + "/" + d.Rods.Count + ", arcs " + d.Arcs.Count(a => Game.ArcLiveNow(a)) + "/" + d.Arcs.Count + ", balls " + g.Enemies.Values.Count(o => o.Type == EnemyType.BallLightning) + ", conductor " + d.CondId + ", wind " + d.Wind;
      if (now != heraldWas) Console.Error.WriteLine(d.Turn + " " + d.TurnT.ToString("0.000") + " (" + heraldClock.ToString("0.00") + "): " + now);
      heraldWas = now;
    }
    heraldClock += 1f / 60f;
  }

  static void HeraldMoveStep() {
    var g = host.Game; var d = movesOf.Herald;
    HeraldMeets(); Step(host);
    UnityEngine.Time.time += 1f / 60f; UnityEngine.Time.unscaledTime += 1f / 60f; UnityEngine.Time.frameCount++;
    if (Environment.GetEnvironmentVariable("HERALDLOG") != "1" || d == null) return;
    int made = g.Bullets.Keys.Count(k => !movesSeen.Contains(k)); foreach (int k in g.Bullets.Keys) movesSeen.Add(k);
    if (made > 0) Console.Error.WriteLine(made + " shots at " + d.Turn + " " + d.TurnT.ToString("0.000") + " (" + heraldClock.ToString("0.00") + ")");
  }
}
