using System; using System.Linq; using Arena;

// The Lich's moves (Tools/Blender/lich_moves.py, Views/Models/LichMoves.cs) through the real fight: his fans, rings, beams, prisons, spirits and blinks go off as in a game.
// LICHMOVE=<Fans|Rings|Raise|Sweep|Prison|Spirits|Hop|Hands|Storm|Rite, or Open (his phylacteries broken), ToHarvest|ToUndeath (the 2 s changes), ToLastStand; -<turn>: from the
// breather before it>[,<s into it>[,<deg you stand from him: 90 below>[,<how far>]]]: he starts that turn where he would be and plays it that far; clip.sh carries on from there.
// LICHLOG=1: when in the turn each shot leaves, the beam warns, fires and stops, a prison rises and shuts, a spirit dives, he blinks out and in, hands stir and the dead rise.
// e.g. LICHMOVE=Sweep,0 LICHLOG=1 NINJA=0 VIEW=3d ZOOM=2.4 CAMAT=lich FRAMES=60 CLIPSTEP=2 FPS=30 Tools/Preview/clip.sh sweep hud -50 9 1
static partial class Shot {
  static string lichWant; static float lichClock; static string lichWas = "";

  static void LichMoveScene(Player me) {
    string want = Environment.GetEnvironmentVariable("LICHMOVE"); if (want == null) return;
    var ci = System.Globalization.CultureInfo.InvariantCulture; var q = want.Split(','); var g = host.Game; var stat = f2 | System.Reflection.BindingFlags.Static;
    float s = q.Length > 1 ? float.Parse(q[1], ci) : 0f, deg = q.Length > 2 ? float.Parse(q[2], ci) : 90f, far = q.Length > 3 ? float.Parse(q[3], ci) : 300f;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Minions.Clear(); g.Zones.Clear(); g.Props.Clear(); g.Effects.Clear(); g.Hazards.Clear(); g.Bot = false;
    bool rest = q[0].StartsWith("-"); if (rest) q[0] = q[0].Substring(1);
    lichWant = q[0];
    LichTurn turn; if (!Enum.TryParse(q[0], out turn)) turn = q[0] == "ToUndeath" ? LichTurn.Prison : q[0] == "ToLastStand" ? LichTurn.Storm : LichTurn.Fans;
    var turns = (LichTurn[][])typeof(Game).GetField("LichTurns", stat).GetValue(null);
    var stage = (LichStage)Array.FindIndex(turns, l => l.Contains(turn));
    var at = stage <= LichStage.Harvest ? new V2(Game.Width / 2f, 220f) : Game.ArenaMid; float face = deg * 0.017453292f;
    var e = movesOf = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", f2).Invoke(g, new object[] { EnemyType.Lich, at, 0f, 0, false });
    e.Spawning = false; e.SpawnT = 0f; e.Facing = face; e.TargetId = me.Id;
    e.Hp = e.MaxHp * (stage == LichStage.Crypt ? 0.9f : stage == LichStage.Harvest ? 0.5f : stage == LichStage.Undeath ? 0.2f : 0.09f);
    var d = new LichState { Stage = stage }; e.Boss = d;
    foreach (var p in g.Players.Values) p.Pos = p.Disp = at + V2.FromAngle(face) * far;
    typeof(Game).GetMethod("EnterLichStage", f2).Invoke(g, new object[] { e, stage });
    e.Pos = e.Disp = at;
    if (stage != LichStage.LastStand) {  // the turn before it, about to end: the game itself begins this one
      int i = Array.IndexOf(turns[(int)stage], turn), n = turns[(int)stage].Length;
      d.Step = (i + n - 1) % n; d.Turn = turns[(int)stage][d.Step]; d.TurnT = rest ? 0f : 1f; d.TurnLen = rest ? 1f : 0.01f; d.Fired = 99;
    }
    if (q[0] == "ToHarvest" || q[0] == "ToUndeath") typeof(Game).GetMethod("StartLichTransition", f2).Invoke(g, new object[] { e, Enum.Parse(typeof(LichStage), q[0].Substring(2)) });
    for (int k = 0; k < Math.Round(s * 60f); k++) LichMoveStep();
  }

  /// Before each step: nobody is hurt, his health waits for the phase that's wanted, and for `Open` his phylacteries break.
  static void LichMeets() {
    var e = movesOf; var d = e == null ? null : e.Lich; if (d == null) return;
    var g = host.Game;
    foreach (var p in g.Players.Values) p.InvulnT = 1f;
    if (lichWant == "ToLastStand" && lichClock > 0.4f) e.Hp = e.MaxHp * 0.09f;
    if (lichWant == "Open" && lichClock > 0.4f && d.Window <= 0f) foreach (var o in g.Enemies.Values.Where(o => o.Type == EnemyType.Phylactery).ToList()) g.Enemies.Remove(o.Id);
    if (Environment.GetEnvironmentVariable("LICHLOG") == "1") {
      string now = "beam " + d.SweepOn + ", prisons " + d.Prisons.Count(p => !p.Fired) + "/" + d.Prisons.Count + ", spirits " + d.Spirits.Count(p => !p.Diving) + "/" + d.Spirits.Count + ", fading " + (d.FadeT > 0f) + ", hands " + g.Hazards.Count + ", dead " + g.Enemies.Values.Count(o => o.Type == EnemyType.Grunt);
      if (now != lichWas) Console.Error.WriteLine(d.Turn + " " + d.TurnT.ToString("0.000") + " (" + lichClock.ToString("0.00") + "): " + now);
      lichWas = now;
    }
    lichClock += 1f / 60f;
  }

  static void LichMoveStep() {
    var g = host.Game; var d = movesOf.Lich;
    LichMeets(); Step(host);
    UnityEngine.Time.time += 1f / 60f; UnityEngine.Time.unscaledTime += 1f / 60f; UnityEngine.Time.frameCount++;
    if (Environment.GetEnvironmentVariable("LICHLOG") != "1" || d == null) return;
    int made = g.Bullets.Keys.Count(k => !movesSeen.Contains(k)); foreach (int k in g.Bullets.Keys) movesSeen.Add(k);
    if (made > 0) Console.Error.WriteLine(made + " shots at " + d.Turn + " " + d.TurnT.ToString("0.000") + " (" + lichClock.ToString("0.00") + ")");
  }
}
