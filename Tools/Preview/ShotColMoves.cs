using System; using System.Linq; using Arena;

// The Colossus's moves (Tools/Blender/colossus_moves.py, Views/Models/ColMoves.cs) through the real fight: its rings, boulders, fissures, meteors and pillars go off as in a game.
// COLMOVE=<Stomps|Boulders|Fissures|Charge|Rockslide|Aftershocks|LavaStomps|Meteors|CaveIn|Last, or Scars (the fissures waking), Dazed (a charge into a plate), ToCrumbling|ToMoltenCore|ToLastStand (staggered 1.2 s, then broken), or -Charge: from the
// breather before that turn>[,<s into it>[,<deg you stand from it: 90 below>[,<how far>]]]: it starts that turn in the middle and plays it that far; clip.sh carries on from there. COLLOG=1: when in the turn its attacks land. CAMAT=col: the camera on it.
// e.g. COLMOVE=Stomps,0 COLLOG=1 NINJA=0 VIEW=3d ZOOM=1.6 CAMAT=col FRAMES=60 CLIPSTEP=2 FPS=30 Tools/Preview/clip.sh stomps hud -50 9 1
static partial class Shot {
  static string colWant; static float colClock; static readonly System.Collections.Generic.HashSet<object> colSeen = new System.Collections.Generic.HashSet<object>();

  static void ColMoveScene(Player me) {
    string want = Environment.GetEnvironmentVariable("COLMOVE"); if (want == null) return;
    var ci = System.Globalization.CultureInfo.InvariantCulture; var q = want.Split(','); var g = host.Game;
    float s = q.Length > 1 ? float.Parse(q[1], ci) : 0f, deg = q.Length > 2 ? float.Parse(q[2], ci) : 90f, far = q.Length > 3 ? float.Parse(q[3], ci) : 0f;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Minions.Clear(); g.Zones.Clear(); g.Props.Clear(); g.Effects.Clear(); g.Bot = false;
    bool rest = q[0].StartsWith("-"); if (rest) q[0] = q[0].Substring(1);
    colWant = q[0];
    ColTurn turn; if (!Enum.TryParse(q[0], out turn)) turn = q[0] == "Scars" ? ColTurn.Fissures : q[0] == "Dazed" ? ColTurn.Charge : q[0] == "ToMoltenCore" ? ColTurn.Rockslide : q[0] == "ToLastStand" ? ColTurn.Meteors : ColTurn.Stomps;
    var turns = (ColTurn[][])typeof(Game).GetField("ColTurns", f2 | System.Reflection.BindingFlags.Static).GetValue(null);
    var stage = (ColStage)Array.FindIndex(turns, l => l.Contains(turn));
    var at = Game.ArenaMid; float face = deg * 0.017453292f;
    var e = movesOf = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", f2).Invoke(g, new object[] { EnemyType.Colossus, at, 0f, 0, false });
    e.Spawning = false; e.SpawnT = 0f; e.Disp = e.Pos = at; e.Facing = face; e.TargetId = me.Id;
    e.Hp = e.MaxHp * (stage == ColStage.Awakening ? 0.9f : stage == ColStage.Crumbling ? 0.5f : stage == ColStage.MoltenCore ? 0.2f : 0.09f);
    e.Boss = new ColossusState { Stage = stage };
    typeof(Game).GetMethod("EnterColStage", f2).Invoke(g, new object[] { e, stage });
    // the turn before it, about to end: the game itself begins this one
    int i = Array.IndexOf(turns[(int)stage], turn), n = turns[(int)stage].Length; var c = e.Colossus;
    if (stage != ColStage.LastStand) { c.Step = (i + n - 1) % n; c.Turn = turns[(int)stage][c.Step]; c.TurnT = rest ? 0f : 1f; c.TurnLen = rest ? 1f : 0.01f; }
    e.Radius = Game.ColRadius(e);
    if (far <= 0f) far = e.Radius + 190f;
    foreach (var p in g.Players.Values) p.Pos = p.Disp = at + V2.FromAngle(face) * far;
    if (q[0] == "Scars") for (int k = 0; k < Game.ColMaxCracks; k++) { float a = face + (k - 2) * 0.9f; c.Cracks.Add(new ColCrack { From = at, Ang = a, Max = 700f, Len = 700f, Seed = 40 + k * 7, State = ColCrack.Dormant }); }
    if (stage == ColStage.Crumbling && q[0] != "Dazed") c.Slabs.Clear();
    if (q[0] == "Dazed") { c.Slabs.Clear(); c.Slabs.Add(new ColSlab { Pos = at + V2.FromAngle(face) * 420f, W = Game.SlabW, H = Game.SlabH, Hp = 40 }); foreach (var p in g.Players.Values) p.Pos = p.Disp = at + V2.FromAngle(face) * 560f; }
    if (q[0].StartsWith("To")) typeof(Game).GetMethod("StartColStagger", f2).Invoke(g, new object[] { e, Enum.Parse(typeof(ColStage), q[0].Substring(2)), 0f });
    for (int k = 0; k < Math.Round(s * 60f); k++) ColMoveStep();
  }

  /// Staggered, it's hit until it breaks.
  static void ColBreaks() { var c = movesOf == null ? null : movesOf.Colossus; if (c != null && c.Stagger) c.Break = Math.Min(1f, c.Break + 1f / 60f / 1.2f); }

  /// A step of it: nobody hurt, what lands timed.
  static void ColMoveStep() {
    var g = host.Game; var e = movesOf; var c = e.Colossus;
    foreach (var p in g.Players.Values) p.InvulnT = 1f;
    ColBreaks();
    Step(host); colClock += 1f / 60f;
    UnityEngine.Time.time += 1f / 60f; UnityEngine.Time.unscaledTime += 1f / 60f; UnityEngine.Time.frameCount++;
    if (Environment.GetEnvironmentVariable("COLLOG") != "1" || c == null) return;
    Action<object, bool, string> say = (o, now, what) => { if (now && colSeen.Add(o)) Console.Error.WriteLine(what + " at " + c.Turn + " " + c.TurnT.ToString("0.000") + " (" + colClock.ToString("0.00") + "), next in " + c.ShotIn.ToString("0.000") + " of " + c.ShotEvery.ToString("0.00")); };
    foreach (var r in c.Rings) say(r, r.Warn <= 0f, "ring");
    foreach (var d in c.Drops) say(d, true, "drop " + d.Kind);
    foreach (var k in c.Cracks) say(k, k.State == ColCrack.Racing || k.State == ColCrack.Waiting && k.Wait < 0.03f && colWant == "Scars", "crack");
    int made = g.Bullets.Keys.Count(k => !movesSeen.Contains(k)); foreach (int k in g.Bullets.Keys) movesSeen.Add(k);
    if (made > 0) say(new object(), true, made + " shots");
  }
}
