using System; using System.Linq; using Arena;

// The Eclipse's moves (Tools/Blender/eclipse_moves.py, Views/Models/EclipseMoves.cs) through the real fight: its spirals, rings, flares, flashes, crescents, closing rings, echoes
// and nova go off as in a game. ECLIPSEMOVE=<Rest|Spiral|CoronaRings|Flares|LunarWake|Flash|Gravity|Crescents|ClosingUmbra|DarkSpiral|EchoColossus|EchoLich|EchoHerald|
// EchoSingularity|FranticSpiral|ShadowNova|SolarStorm|Totality, or Nova (the last 3 s before it), ToPenumbra|ToUmbra|ToEchoes|ToLastLight (the 2.5 s changes), ToTotality;
// -<turn>: from the breather before it>[,<s into it>[,<deg you stand from it: 90 below>[,<how far>[,<deg its moon is from it>]]]]: it starts that turn where it would be and
// plays it that far; clip.sh carries on from there. ECLIPSELOG=1: when in the turn each shot, flare, ring and flash goes. ECLIPSECOURT=1: with its court.
// e.g. ECLIPSEMOVE=Flash,0 ECLIPSELOG=1 NINJA=0 VIEW=3d ZOOM=2.4 CAMAT=eclipse FRAMES=60 CLIPSTEP=2 FPS=30 Tools/Preview/clip.sh flash hud -50 9 1
static partial class Shot {
  static string eclipseWant; static float eclipseClock; static string eclipseWas = "";

  static void EclipseMoveScene(Player me) {
    string want = Environment.GetEnvironmentVariable("ECLIPSEMOVE"); if (want == null) return;
    var ci = System.Globalization.CultureInfo.InvariantCulture; var q = want.Split(','); var g = host.Game; var stat = f2 | System.Reflection.BindingFlags.Static;
    float s = q.Length > 1 ? float.Parse(q[1], ci) : 0f, deg = q.Length > 2 ? float.Parse(q[2], ci) : 90f, far = q.Length > 3 ? float.Parse(q[3], ci) : 300f, moon = q.Length > 4 ? float.Parse(q[4], ci) : 30f;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Minions.Clear(); g.Zones.Clear(); g.Props.Clear(); g.Effects.Clear(); g.Hazards.Clear(); g.Bot = false;
    bool rest = q[0].StartsWith("-"); if (rest) q[0] = q[0].Substring(1);
    eclipseWant = q[0];
    EclipseTurn turn; EclipseStage to = EclipseStage.Corona;
    bool shift = q[0].StartsWith("To") && Enum.TryParse(q[0].Substring(2), out to) && q[0] != "Totality";
    var turns = (EclipseTurn[][])typeof(Game).GetField("EclipseTurns", stat).GetValue(null);
    if (shift) turn = turns[(int)to - 1][0]; else if (!Enum.TryParse(q[0], out turn)) turn = EclipseTurn.Totality;
    var stage = shift ? to - 1 : (EclipseStage)Array.FindIndex(turns, l => l.Contains(turn));
    var at = stage == EclipseStage.Totality ? Game.ArenaMid : Game.ArenaMid + new V2(0f, -Game.EclipseOrbit); float face = deg * 0.017453292f;
    var e = movesOf = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", f2).Invoke(g, new object[] { EnemyType.Eclipse, at, 0f, 0, false });
    e.Spawning = false; e.SpawnT = 0f; e.Facing = face; e.TargetId = me.Id;
    e.Hp = e.MaxHp * new[] { 0.9f, 0.7f, 0.5f, 0.3f, 0.12f, 0.04f }[(int)stage];
    var d = new EclipseState { Stage = stage, Orbit = -MathX.Pi / 2f }; e.Boss = d;
    foreach (var p in g.Players.Values) p.Pos = p.Disp = at + V2.FromAngle(face) * far;
    typeof(Game).GetMethod("EnterEclipseStage", f2).Invoke(g, new object[] { e, stage });
    if (Environment.GetEnvironmentVariable("ECLIPSECOURT") != "1") foreach (int id in g.Enemies.Keys.Where(k => k != e.Id).ToList()) g.Enemies.Remove(id);
    e.Pos = e.Disp = at; d.MoonA = moon * 0.017453292f;
    if (stage == EclipseStage.LastLight) d.Inset = 90f;
    if (stage != EclipseStage.Totality) {  // the turn before it, about to end: the game itself begins this one
      int i = Array.IndexOf(turns[(int)stage], turn), n = turns[(int)stage].Length;
      d.Step = (i + n - 1) % n; d.Turn = turns[(int)stage][d.Step]; d.TurnT = rest ? 0f : 1f; d.TurnLen = rest ? 1f : 0.01f; d.FlashT = 0f;
    }
    if (q[0] == "Nova") d.NovaT = 3f;
    if (shift && to != EclipseStage.Totality) typeof(Game).GetMethod("StartEclipseTransition", f2).Invoke(g, new object[] { e, to });
    for (int k = 0; k < Math.Round(s * 60f); k++) EclipseMoveStep();
  }

  /// Before each step: nobody is hurt, and its health waits for the phase that's wanted.
  static void EclipseMeets() {
    var e = movesOf; var d = e == null ? null : e.Eclipse; if (d == null) return;
    var g = host.Game;
    foreach (var p in g.Players.Values) p.InvulnT = 1f;
    if (eclipseWant == "ToTotality" && eclipseClock > 0.4f) e.Hp = e.MaxHp * 0.04f;
    if (Environment.GetEnvironmentVariable("ECLIPSELOG") == "1") {
      string now = "flares " + d.Flares.Count + "/" + d.Flares.Count(f => Game.FlareLiveNow(f)) + ", rings " + d.Rings.Count + ", swelling " + (d.FlashT > 0f) + " " + d.FlashLeft + ", beams " + d.SweepOn + ", disk " + (d.DiskT >= 0f) + ", strikes " + g.Hazards.Count;
      if (now != eclipseWas) Console.Error.WriteLine(d.Turn + " " + d.TurnT.ToString("0.000") + " (" + eclipseClock.ToString("0.00") + "): " + now);
      eclipseWas = now;
    }
    eclipseClock += 1f / 60f;
  }

  static void EclipseMoveStep() {
    var g = host.Game; var d = movesOf.Eclipse;
    EclipseMeets(); Step(host);
    UnityEngine.Time.time += 1f / 60f; UnityEngine.Time.unscaledTime += 1f / 60f; UnityEngine.Time.frameCount++;
    if (Environment.GetEnvironmentVariable("ECLIPSELOG") != "1" || d == null) return;
    int made = g.Bullets.Keys.Count(k => !movesSeen.Contains(k)); foreach (int k in g.Bullets.Keys) movesSeen.Add(k);
    if (made > 0) Console.Error.WriteLine(made + " shots at " + d.Turn + " " + d.TurnT.ToString("0.000") + " (" + eclipseClock.ToString("0.00") + ")");
  }
}
