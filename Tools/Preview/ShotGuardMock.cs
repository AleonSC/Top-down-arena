using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// GUARDMOCK=<id>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d; guardmock.sh runs it): a rework of the Guard's nightstick acted out by the real figures in the real arena (GuardMocks below).
// Two are in the game now (GuardSwing.cs, GuardBat.cs). A mockup: he follows a script, not the game's rules; Docs/GuardRework.md says what each is. guardmock.sh compiles copies of two of the game's files that ask this one first (GkPose,
// GkFloor, GkFx), so the game itself has nothing of it. His extra poses: Tools/Blender/guard_mock.py. "today" is the game's own Guard, fighting for real.
static partial class Shot {
  static bool GuardClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("GUARDMOCK"); if (env == null) return false;
    var inv = System.Globalization.CultureInfo.InvariantCulture; Func<string, string, string> var_ = (k, no) => Environment.GetEnvironmentVariable(k) ?? no; const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1; NetPeer.PeerTimeout = 1e9;
    var file = Environment.GetEnvironmentVariable("GUARDBYTES"); var kept = (Dictionary<string, FigureMesh>)typeof(FigureMesh).GetField("loaded", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
    if (file != null) kept["Guard"] = (FigureMesh)typeof(FigureMesh).GetMethod("Read", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { File.ReadAllBytes(file) });
    var g = host.Game; g.Bot = false; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    var m = GuardMocks.Of(q[0]); V2 home = new V2(640f, 450f); bool today = q[0] == "today";
    foreach (var pl in g.Players.Values) { pl.Stats = new Stats(); pl.AegisT = 0f; foreach (var sl in pl.Slots) sl.Id = AbilityId.None; if (pl != me) pl.Pos = pl.Disp = new V2(150f, 820f); }
    me.Kit = Kit.Soldier; me.Role = Role.Dps; me.Def = Defs.Get(me.Role); me.Weapon = Defs.WeaponOf(WeaponId.TwinPistols); me.MaxHp = me.Hp = 1e5f; me.Pos = me.Disp = home + m.You(0f);
    var put = new Func<EnemyType, V2, Enemy>((type, at) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; e.Variant = EnemyVariant.None; e.Radius = Defs.Get(type).Radius; return e; });
    var foes = m.Foes.Select(f => put(f.Type, home + f.At(0f))).ToList(); for (int i = 0; i < foes.Count; i++) { m.Foes[i].E = foes[i]; foes[i].Facing = m.Foes[i].Face; }
    var hurt = typeof(Game).GetMethod("Damage", inst); var rattle = typeof(ArenaApp).GetMethod("Rattle", inst); var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(1275f, 5f, 0f);
    float zoom = float.Parse(var_("GKZOOM", m.Zoom.ToString(inv)), inv); int len = q.Length > 3 ? int.Parse(q[3]) : Mathf.RoundToInt(m.Len * 60f), from = q.Length > 2 ? int.Parse(q[2]) : 0, n = 0; var steps = new List<string>(); float was = -9f;
    ArenaApp.GkHome = home; ArenaApp.GkNow = m; ArenaApp.GkAct = !today;
    for (int i = -30; i < len; i++) {
      float t = Mathf.Max(0f, i / 60f); ArenaApp.GkT = t; g.State = MatchState.Fighting; g.StateTimer = 9f; me.Hp = me.MaxHp; me.FireCd = 1f;
      g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Bullets.Clear(); foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id])) g.Enemies.Remove(id);
      V2 you = home + m.You(t), aimAt = m.Aim != null ? home + m.Aim(t) : foes[0].Pos; bool shield = m.Shield(t);
      HostInput = () => new PlayerInput { AimAt = aimAt, Parry = shield }; me.Pos = me.Disp = you; me.InvulnT = today ? 0f : 9f;
      if (!today) foreach (var e in foes) e.Pos = e.Disp = new V2(1500f, 820f);  // (out of its way while the game plays its frame)
      Step(host); g.Bullets.Clear(); me.InvulnT = 0f; me.Pos = me.Disp = you; me.Aim = (aimAt - you).Angle;
      for (int k = 0; k < foes.Count; k++) {
        var e = foes[k]; var f = m.Foes[k]; V2 at = home + f.At(t), on = home + f.At(t + 0.05f); float air = f.Up(t); e.Pos = e.Disp = at; e.Hp = e.MaxHp; e.FireT = 99f; e.StunT = f.Dazed(t) ? 0.2f : 0f; e.Phase = 0;
        if (!today) { e.LarderStage = 0; e.LarderCd = 9f; if (f.Turn(t)) { float want = f.Look != null ? (home + f.Look(t) - at).Angle : (you - at).Angle; f.Face += Mathf.Clamp(MathX.WrapPi(want - f.Face), -0.2f, 0.2f); } e.Facing = f.Face; }
        e.AirFrom = 0f; e.AirMax = 0.96f; e.AirT = air <= 0.3f ? 0f : 0.96f * (1f - Mathf.Asin(Mathf.Clamp(air / 60.8f, 0f, 1f)) / MathX.Pi); e.Flash = f.Hits.Any(h => t >= h && t - h < 0.08f) ? 0.1f : 0f;
      }
      foreach (var h in m.Blows) if (t >= h.T && was < h.T) { if (h.Hurt > 0f) { me.InvulnT = 0f; hurt.Invoke(g, new object[] { me, h.Hurt, "Guard" }); } if (h.Shake > 0f) rattle.Invoke(app, new object[] { h.Shake, 0.22f }); }
      was = t; Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      set("camZoom", zoom); set("camFocus", home + m.Cam(t) + new V2(0f, -16f)); set("tdLean", V2.Zero); set("aimLine", false); set("trauma", 0f);
      if (i >= from && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(var_("GKLABEL", "0") == "1" ? t.ToString("0.00") : ""); }
      else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    /// One option acted out. Places are px from its middle: x to the right, y down the screen.
    public sealed class GuardMock
    {
        public float Len, Zoom = 5.4f; public Func<float, V2> You = t => V2.Zero, Cam = t => V2.Zero, Aim; public Func<float, bool> Shield = t => false;
        public List<Foe> Foes = new List<Foe>(); public List<Blow> Blows = new List<Blow>(); public List<Shot> Shots = new List<Shot>(); public List<Tell> Tells = new List<Tell>();
        public Action<ArenaApp, bool, float> Fx = (a, glow, t) => { };
        public struct Blow { public float T, Hurt, Shake, Size, Dir, Z; public V2 At; public char Kind; }                      // h a hit, s a slam on the floor, b a shot turned aside, w a ring of air; Kind 'c' a counter hit
        public struct Shot { public float T, Meet; public V2 From, To; public bool Off; }                                        // yours; Off: turned aside where it meets him
        public struct Tell { public float From, To, Till, Half, R, Wide, Side; public int Who; public char Kind; public V2 At, Dir; }  // w a wedge ahead of him, l a lane from At along Dir (locked at To), c the crescent of a swing
        public struct Act { public string Clip; public float A, B, Rate; }
        public sealed class Foe
        {
            public EnemyType Type = EnemyType.Guard; public Enemy E; public Func<float, V2> At, Look; public Func<float, float> Up = t => 0f; public float Face; public Func<float, bool> Turn = t => true, Dazed = t => false, NoStick = t => false;
            public List<Act> Acts = new List<Act>(); public List<float> Hits = new List<float>(); public char Stick = ' ';  // h: held by its far end, the handle a hook; t: spun by its handle
        }
    }

    public static class GuardMocks
    {
        static float N(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
        /// "when x y; ..." : straight lines between; with an o after it, that stretch starts fast and settles.
        public static Func<float, V2> Path(string s)
        {
            var k = s.Split(';').Select(p => p.Trim().Split(' ')).ToList(); var at = k.Select(p => new Vector3(N(p[1]), N(p[2]), N(p[0]))).ToArray(); var o = k.Select(p => p.Length > 3).ToArray();
            return t => { if (t <= at[0].z) return new V2(at[0].x, at[0].y); for (int i = 1; i < at.Length; i++) if (t < at[i].z) { float u = (t - at[i - 1].z) / (at[i].z - at[i - 1].z); if (o[i]) u = 1f - (1f - u) * (1f - u) * (1f - u); return new V2(Mathf.Lerp(at[i - 1].x, at[i].x, u), Mathf.Lerp(at[i - 1].y, at[i].y, u)); } var e = at[at.Length - 1]; return new V2(e.x, e.y); };
        }
        /// "Clip from-to; ..." ; with xN it goes round N times a second.
        static List<GuardMock.Act> Acts(string s) => s.Split(';').Select(p => p.Trim().Split(' ')).Select(p => new GuardMock.Act { Clip = p[0], A = N(p[1].Split('-')[0]), B = N(p[1].Split('-')[1]), Rate = p.Length > 2 ? N(p[2].Substring(1)) : 0f }).ToList();
        static bool In(float t, params float[] ab) { for (int i = 0; i < ab.Length; i += 2) if (t >= ab[i] && t < ab[i + 1]) return true; return false; }
        static GuardMock.Foe Guard(string at, string acts, float face = 0f) { var f = new GuardMock.Foe { At = Path(at), Face = face }; if (acts != "") f.Acts = Acts(acts); return f; }
        static GuardMock.Foe Rioter(string at, float face = 0f) => new GuardMock.Foe { Type = EnemyType.Rioter, At = Path(at), Face = face };
        static GuardMock.Blow Hit(float t, V2 at, float hurt, float dir = 0f, float size = 0.8f, float shake = 1.5f, float z = 24f) => new GuardMock.Blow { T = t, At = at, Hurt = hurt, Dir = dir, Size = size, Shake = shake, Z = z, Kind = 'h' };
        static GuardMock.Tell Wedge(int who, float a, float b, float half, float r, float side = 0f) => new GuardMock.Tell { Kind = 'w', Who = who, From = a, To = b, Till = b, Half = half, R = r, Side = side };
        static GuardMock.Tell Sweep(int who, float a, float b, float half, float r, float side) => new GuardMock.Tell { Kind = 'c', Who = who, From = a, To = b, Till = b, Half = half, R = r, Side = side };
        static GuardMock.Tell Lane(float a, float b, float till, V2 at, V2 dir, float r, float wide) => new GuardMock.Tell { Kind = 'l', From = a, To = b, Till = till, At = at, Dir = dir.Normalized(), R = r, Wide = wide };
        static void Fire(GuardMock m, int who, float a, float b, float every = 0.2f, bool off = false)
        {
            for (float t = a; t < b; t += every) { V2 p = m.You(t), to = m.Foes[who].At(t + 0.15f), d = (to - p).Normalized(); float far = p.DistanceTo(to) - (off ? 27f : 9f); int n = m.Shots.Count; V2 s = d.Orthogonal() * (n % 2 == 0 ? 5f : -5f); var h = new GuardMock.Shot { T = t, Meet = t + (far - 18f) / 620f, From = p + d * 18f + s, To = p + d * far + s * 0.6f, Off = off }; m.Shots.Add(h); if (off) m.Blows.Add(new GuardMock.Blow { T = h.Meet, At = h.To, Dir = (d * -1f).Angle, Z = 27f, Kind = 'b' }); else m.Foes[who].Hits.Add(h.Meet); }
        }
        const float Arc120 = MathX.Pi / 3f;

        public static GuardMock Of(string id)
        {
            var m = new GuardMock(); V2 X = new V2(1f, 0f);
            switch (id)
            {
                case "today":
                    m.Len = 4.4f; m.Foes.Add(Guard("0 -120 0; 0.7 -26 0; 2.2 -26 0; 2.55 18 0", "")); m.You = Path("0 28 0; 2 28 0; 2.3 72 0 o"); m.Cam = Path("0 0 0; 2 0 0; 2.6 34 0"); break;
                case "drill":
                    m.Len = 6.0f; m.You = Path("0 32 0; 1 32 0; 1.14 42 0 o; 1.42 42 0; 1.56 52 0 o; 2.14 52 0; 2.4 100 0 o; 3.66 100 0; 3.86 160 0 o; 4 166 0; 4.72 166 0; 4.9 176 -44 o"); m.Cam = Path("0 -10 0; 2.1 0 0; 3.6 50 0; 4.6 112 -6");
                    m.Foes.Add(Guard("0 -125 0; 0.7 -34 0; 0.98 -34 0; 1.1 -26 0 o; 1.4 -26 0; 1.5 -16 0 o; 2.06 -14 0; 2.16 -2 0 o; 3.1 -2 0; 3.5 42 0; 3.8 42 0; 3.92 52 0 o; 4.14 58 0; 4.26 70 0 o; 4.82 72 0; 4.92 88 0 o",
                        "WindA 0.7-0.98; SwingA 0.98-1.1; WindB 1.12-1.4; SwingB 1.4-1.52; Raise 1.54-2.06; Smash 2.06-2.16; Stuck 2.16-3.06; WindA 3.5-3.8; SwingA 3.8-3.92; WindB 3.94-4.14; SwingB 4.14-4.26; Raise 4.28-4.82; Smash 4.82-4.92; Stuck 4.92-5.9"));
                    foreach (float o in new[] { 0f, 2.8f }) { bool two = o > 0f; float b = two ? 4.14f : 1.4f, s = two ? 4.82f : 2.06f; m.Tells.Add(Wedge(0, o + 0.7f, o + 0.98f + (two ? 0.02f : 0f), Arc120, 80f, 1f)); m.Tells.Add(Sweep(0, two ? 3.8f : 0.98f, two ? 3.92f : 1.1f, Arc120, 80f, 1f)); m.Tells.Add(Wedge(0, b - 0.26f, b, Arc120, 80f, -1f)); m.Tells.Add(Sweep(0, b, b + 0.12f, Arc120, 80f, -1f)); m.Tells.Add(Wedge(0, s - 0.5f, s + 0.08f, 0.3f, 92f)); }
                    m.Foes[0].Turn = t => !In(t, 2f, 3f, 4.76f, 5.9f);
                    m.Blows.Add(Hit(1.03f, new V2(28f, 2f), 8f)); m.Blows.Add(Hit(1.45f, new V2(38f, -2f), 8f)); m.Blows.Add(Hit(2.15f, new V2(50f, 0f), 20f, 0f, 1.3f, 5f)); m.Blows.Add(new GuardMock.Blow { T = 2.15f, At = new V2(40f, 0f), Size = 26f, Dir = 0.001f, Kind = 's' });
                    m.Blows.Add(new GuardMock.Blow { T = 4.91f, At = new V2(127f, 0f), Size = 26f, Dir = 0.001f, Shake = 5f, Kind = 's' }); Fire(m, 0, 5.05f, 5.8f); break;
                case "twirl":
                    m.Len = 5.8f; m.Zoom = 4.9f; m.You = Path("0 118 0; 2 118 0; 2.2 168 0 o; 3 180 0; 4 226 0; 4.28 226 0; 4.48 214 64 o"); m.Cam = Path("0 0 0; 2 20 0; 3 76 0; 4.4 140 8");
                    m.Foes.Add(Guard("0 -135 0; 1.5 -10 0; 1.94 -12 0; 2.04 46 0 o; 3.05 46 0; 4 112 0; 4.42 110 0; 4.52 172 0 o", "SpinIn 0-0.01; Spin 0.01-1.5 x3; Load 1.5-1.94; Stab 1.94-2.06; Puff 2.1-3; Spin 3.05-4 x3; Load 4-4.42; Stab 4.42-4.54; Puff 4.58-5.7")); m.Foes[0].Stick = 't';
                    m.Foes[0].Turn = t => !In(t, 1.8f, 3f, 4.24f, 5.8f); Fire(m, 0, 0.2f, 1.36f, 0.17f, true); Fire(m, 0, 3.1f, 3.9f, 0.17f, true); Fire(m, 0, 4.72f, 5.7f);
                    m.Tells.Add(Lane(1.5f, 1.8f, 1.98f, new V2(-6f, 0f), X, 138f, 28f)); m.Tells.Add(Lane(4f, 4.24f, 4.46f, new V2(116f, 0f), X, 138f, 28f));
                    m.Blows.Add(Hit(2f, new V2(108f, 0f), 16f, 0f, 1.1f, 3f, 28f)); break;
                case "hook":
                    m.Len = 5.0f; m.You = Path("0 46 0; 1.13 46 0; 1.34 -8 0 o; 1.63 -6 0; 1.86 82 0 o; 3.2 82 0; 3.4 40 -58 o"); m.Cam = Path("0 -6 0; 5 0 -8");
                    m.Foes.Add(Guard("0 -130 0; 0.62 -54 0; 1.03 -54 0; 1.13 -40 0 o; 1.55 -40 0; 1.63 -30 0; 2.2 -30 0; 2.4 -14 0; 3.18 -14 0; 3.28 4 0 o; 3.6 12 0", "HookWind 0.62-1.04; HookOut 1.04-1.14; HookPull 1.14-1.34; Check 1.34-1.72; HookWind 2.74-3.18; HookOut 3.18-3.28; Reel 3.28-4.3")); m.Foes[0].Stick = 'h';
                    m.Foes[0].Turn = t => !In(t, 0.9f, 1.8f, 3.04f, 4.3f); m.Tells.Add(Lane(0.62f, 0.9f, 1.12f, new V2(-46f, 0f), X, 104f, 32f)); m.Tells.Add(Lane(2.74f, 3.04f, 3.26f, new V2(-6f, 0f), X, 104f, 32f));
                    m.Blows.Add(Hit(1.13f, new V2(40f, 0f), 4f, MathX.Pi, 0.7f, 1.5f, 18f)); m.Blows.Add(Hit(1.63f, new V2(-10f, 0f), 14f, 0f, 1.2f, 3.5f, 30f)); Fire(m, 0, 3.5f, 4.7f); break;
                case "throw":
                    m.Len = 5.6f; m.Zoom = 4.2f; m.You = Path("0 112 0; 0.95 112 0; 1.13 104 -48 o; 1.45 104 -48; 1.72 108 0; 1.76 108 0; 1.92 78 0 o; 5.6 78 0"); m.Cam = Path("0 26 -6; 2.4 26 -6; 3.6 6 0"); m.Shield = t => In(t, 3.14f, 3.7f);
                    m.Foes.Add(Guard("0 -150 0; 0.6 -84 0; 3.62 -84 0; 4.18 -26 22; 5.6 -26 22", "WindA 0.6-1.02; SwingA 1.02-1.14; Fists 1.14-2.06 x1.6; Catch 2.06-2.3; WindA 2.6-3.12; SwingA 3.12-3.24; Fists 3.24-3.62 x1.6; Grab 4.18-4.9"));
                    m.Foes[0].NoStick = t => In(t, 1.06f, 2.12f, 3.16f, 4.5f); m.Foes[0].Turn = t => !In(t, 0.9f, 2.2f, 3.0f, 3.6f, 4.1f, 4.9f); m.Foes[0].Look = t => In(t, 3.5f, 4.2f) ? new V2(-14f, 26f) : m.You(t);
                    m.Tells.Add(Lane(0.6f, 0.9f, 1.1f, new V2(-70f, 0f), X, 262f, 26f)); m.Tells.Add(Lane(2.6f, 3f, 3.2f, new V2(-70f, 0f), X, 262f, 26f)); Fire(m, 0, 3.85f, 4.9f);
                    m.Blows.Add(Hit(1.755f, new V2(114f, 0f), 10f, MathX.Pi, 1f, 2.5f, 26f)); m.Blows.Add(new GuardMock.Blow { T = 3.4f, At = new V2(54f, 0f), Size = 1.2f, Dir = MathX.Pi, Z = 26f, Kind = 'h', Shake = 2f });
                    m.Fx = (a, glow, t) => { V2 p; float z, spin; if (Flight(t, out p, out z, out spin)) a.GkStick(p, z, spin, t < 4f, glow); }; break;
                case "bat":
                    m.Len = 5.0f; m.Zoom = 4.2f; m.You = Path("0 128 0; 1.42 128 0; 1.64 176 0 o; 2.86 176 0; 3.04 158 -56 o"); m.Cam = Path("0 26 -6; 1.6 30 -6; 3 44 -8");
                    m.Foes.Add(Guard("0 -132 0; 0.4 -80 0; 1.7 -80 0; 2.1 -58 0", "BatWind 0.4-1.06; Bat 1.06-1.24; BatWind 2.2-2.86; Bat 2.86-3.04")); m.Foes[0].Turn = t => !In(t, 0.8f, 1.6f, 2.5f, 3.5f);
                    var a1 = Rioter("0 -96 0; 0.5 -50 0; 1.13 -50 0; 1.44 116 0; 1.8 96 40 o; 2.7 96 40; 4 120 -14"); a1.Up = t => Hop(t, 1.13f, 1.5f, 30f) + Hop(t, 1.5f, 1.72f, 8f); a1.Dazed = t => In(t, 1.5f, 2.6f); a1.Hits.Add(1.13f);
                    var a2 = Rioter("0 -170 60; 1.9 -28 0; 2.93 -28 0; 3.36 206 0; 3.7 226 0 o"); a2.Up = t => Hop(t, 2.93f, 3.36f, 32f) + Hop(t, 3.36f, 3.6f, 9f); a2.Dazed = t => t > 3.36f; a2.Hits.Add(2.93f); m.Foes.Add(a1); m.Foes.Add(a2);
                    m.Tells.Add(Lane(0.4f, 0.8f, 1.12f, new V2(-44f, 0f), X, 228f, 34f)); m.Tells.Add(Lane(2.2f, 2.5f, 2.92f, new V2(-22f, 0f), X, 228f, 34f));
                    m.Blows.Add(new GuardMock.Blow { T = 1.13f, At = new V2(-54f, 0f), Size = 1f, Z = 24f, Kind = 'h', Shake = 2.5f }); m.Blows.Add(Hit(1.44f, new V2(122f, 0f), 12f, 0f, 1.2f, 3f)); m.Blows.Add(new GuardMock.Blow { T = 2.93f, At = new V2(-32f, 0f), Size = 1f, Z = 24f, Kind = 'h', Shake = 2.5f }); m.Blows.Add(new GuardMock.Blow { T = 3.36f, At = new V2(208f, 0f), Size = 20f, Shake = 1.5f, Kind = 's' });
                    Fire(m, 0, 3.4f, 4.7f); break;
                case "whistle":
                    m.Len = 5.4f; m.Zoom = 4.0f; m.You = Path("0 120 0; 1.75 120 0; 1.95 134 -4 o; 2.3 134 -4; 2.55 40 -78 o; 5.4 40 -78"); m.Cam = Path("0 10 0; 2.4 10 -4; 3.2 -6 -22"); m.Aim = t => t < 2.4f ? new V2(-120f, 0f) : new V2(-112f, 0f);
                    m.Foes.Add(Guard("0 -140 0; 0.3 -112 0", "BlowIn 0.4-0.62; Blow 0.62-1.05; Point 1.05-1.7; BlowIn 3.1-3.34; Flinch 3.62-4.6; Blow 3.34-3.36"));
                    var from = new[] { new V2(-66f, -50f), new V2(-52f, 46f), new V2(-10f, -28f), new V2(-24f, 12f), new V2(6f, 52f) }; for (int i = 0; i < 5; i++) { V2 p = from[i]; float g = 2.2f + i * 0.85f; V2 e = new V2(120f + Mathf.Cos(g) * 33f, Mathf.Sin(g) * 33f), b = p + new V2(40f, 0f) * 0.9f, z = new V2(40f + Mathf.Cos(g - 0.4f) * 78f, -30f + Mathf.Sin(g - 0.4f) * 52f); m.Foes.Add(Rioter(System.FormattableString.Invariant($"0 {p.X} {p.Y}; 0.85 {b.X} {b.Y}; {1.45f + i * 0.07f} {e.X} {e.Y}; 2.5 {e.X} {e.Y}; 3.7 {z.X} {z.Y}; 5.4 {z.X} {z.Y}"))); }
                    m.Blows.Add(Hit(1.75f, new V2(112f, 0f), 15f, 0f, 0.8f, 1.5f)); m.Blows.Add(new GuardMock.Blow { T = 0.69f, At = new V2(-112f, 0f), Size = 200f, Kind = 'w' }); m.Blows.Add(new GuardMock.Blow { T = 0.85f, At = new V2(-112f, 0f), Size = 200f, Kind = 'w' }); m.Shots.Add(new GuardMock.Shot { T = 3.4f, Meet = 3.62f, From = new V2(24f, -72f), To = new V2(-104f, -4f) }); m.Foes[0].Hits.Add(3.62f); m.Blows.Add(new GuardMock.Blow { T = 3.62f, At = new V2(-108f, -2f), Size = 1.1f, Dir = 2.7f, Z = 28f, Shake = 2f, Kind = 'c' }); Fire(m, 0, 3.8f, 5f);
                    for (int i = 1; i <= 5; i++) m.Foes[i].Dazed = t => In(t, 3.64f, 4.7f);
                    m.Fx = (a, glow, t) => a.GkRush(m, t, 0.85f, 2.3f, glow); break;
                default:  // pair
                    m.Len = 5.2f; m.Zoom = 5.0f; m.You = Path("0 0 0; 1.02 0 0; 1.12 7 0 o; 1.4 7 0; 1.52 -2 0 o; 1.78 -2 0; 1.98 0 76 o; 5.2 0 76"); m.Cam = Path("0 0 0; 1.8 0 6; 2.6 0 40");
                    m.Foes.Add(Guard("0 -132 0; 0.55 -56 0; 1.7 -54 0; 2.5 -58 58; 2.7 -56 72; 5.2 -56 72", "WindA 0.62-0.98; SwingA 0.98-1.1; WindB 1.42-1.78; SwingB 1.78-1.9; WindA 2.8-3.06; Flinch 3.08-4.2"));
                    m.Foes.Add(Guard("0 132 0; 0.55 56 0; 1.7 54 0; 2.5 58 58; 2.7 56 72; 5.2 56 72", "WindA 1.02-1.38; SwingA 1.38-1.5; Flinch 3.12-4.2", MathX.Pi));
                    m.Tells.Add(Wedge(0, 0.62f, 0.98f, Arc120, 80f, 1f)); m.Tells.Add(Sweep(0, 0.98f, 1.1f, Arc120, 80f, 1f)); m.Tells.Add(Wedge(1, 1.02f, 1.38f, Arc120, 80f, 1f)); m.Tells.Add(Sweep(1, 1.38f, 1.5f, Arc120, 80f, 1f)); m.Tells.Add(Wedge(0, 1.42f, 1.78f, Arc120, 80f, -1f)); m.Tells.Add(Sweep(0, 1.78f, 1.9f, Arc120, 80f, -1f)); m.Tells.Add(Wedge(0, 2.8f, 3.06f, Arc120, 80f, 1f));
                    m.Blows.Add(Hit(1.03f, new V2(-6f, 0f), 7f)); m.Blows.Add(Hit(1.43f, new V2(10f, 0f), 7f, MathX.Pi)); m.Shots.Add(new GuardMock.Shot { T = 2.98f, Meet = 3.06f, From = new V2(-18f, 76f), To = new V2(-46f, 73f) }); m.Foes[0].Hits.Add(3.06f); m.Foes[1].Hits.Add(3.12f); m.Blows.Add(new GuardMock.Blow { T = 3.06f, At = new V2(-50f, 72f), Size = 1.1f, Dir = MathX.Pi, Z = 28f, Shake = 2f, Kind = 'c' });
                    m.Foes[0].Dazed = m.Foes[1].Dazed = t => In(t, 3.1f, 4.6f); Fire(m, 0, 3.3f, 4.8f); m.Fx = (a, glow, t) => { }; break;
            }
            return m;
        }
        static float Hop(float t, float a, float b, float h) => t <= a || t >= b ? 0f : h * Mathf.Sin(MathX.Pi * (t - a) / (b - a));
        /// The thrown stick: out and back, then knocked down.
        static bool Flight(float t, out V2 p, out float z, out float spin)
        {
            p = V2.Zero; z = 26f; spin = t * 26f; const float x0 = -62f, x1 = 196f;
            if (In(t, 1.06f, 2.12f)) { float u = (t - 1.06f) / 1.06f; p = new V2(u < 0.5f ? Mathf.Lerp(x0, x1, 1f - (1f - u * 2f) * (1f - u * 2f)) : Mathf.Lerp(x0, x1, 1f - (u * 2f - 1f) * (u * 2f - 1f)), 0f); return true; }
            if (In(t, 3.16f, 3.4f)) { float u = (t - 3.16f) / 0.53f; p = new V2(Mathf.Lerp(x0, x1, 1f - (1f - u * 2f) * (1f - u * 2f)), 0f); p.X = Mathf.Lerp(x0, 52f, (t - 3.16f) / 0.24f); return true; }
            if (In(t, 3.4f, 4.5f)) { float u = Mathf.Clamp01((t - 3.4f) / 0.5f); p = V2.Lerp(new V2(52f, 0f), new V2(-10f, 26f), u); z = u < 1f ? 26f + 46f * Mathf.Sin(u * 2.4f) - 45f * u : 3f; z = Mathf.Max(3f, z); spin = 3.4f * 26f - Mathf.Min(0.5f, t - 3.4f) * 17f; return true; }
            return false;
        }
    }

    public partial class ArenaApp
    {
        public static GuardMock GkNow; public static float GkT; public static V2 GkHome; public static bool GkAct;
        static readonly Rgba GkAmber = new Rgba(1f, 0.78f, 0.35f), GkSteel = new Rgba(0.3f, 0.36f, 0.52f), GkRed = new Rgba(1f, 0.36f, 0.24f); static readonly Vector3 GkFist = new Vector3(0f, 30.48f, 10.06f);
        static GuardMock.Foe GkOf(Enemy e) { if (GkNow != null && GkAct) foreach (var f in GkNow.Foes) if (f.E == e) return f; return null; }

        /// Asked by GuardModel.cs: his pose now, over his run. False: the game's own.
        bool GkPose(Enemy e, FigureMesh m, float going, ref float rate)
        {
            var f = GkOf(e); if (f == null) return false; rate = 24f;
            foreach (var a in f.Acts) if (GkT >= a.A && GkT < a.B) { float u = a.Rate > 0f ? (GkT - a.A) * a.Rate : (GkT - a.A) / (a.B - a.A); FigurePose(m, a.Clip, u, 1f - 0.75f * going); FigurePose(m, a.Clip, u, 1f, "spine"); rate = a.B - a.A < 0.2f ? 90f : 30f; return true; }
            FigurePose(m, "ReadyA", 0f, 0.8f, "spine"); return true;
        }
        static bool GkNoStick(Enemy e) { var f = GkOf(e); return f != null && (f.NoStick(GkT) || f.Stick == 'h' || f.Stick == 't' && GkSpins(f)); }
        static bool GkSpins(GuardMock.Foe f) => f.Acts.Any(a => a.Clip == "Spin" && GkT >= a.A && GkT < a.B);

        /// The stick held another way: by its far end, the handle a hook; or going round by its handle.
        void GkExtra(Enemy e, FigureMesh m)
        {
            var f = GkOf(e); if (f == null || f.Stick == ' ' || f.NoStick(GkT)) return; Rgba col = GuardBaton.Mix(MsNavy, 0.3f); msGloss = 0.6f;
            Vector3 h = FigureSpot(m, "fistL", GkFist), tip = FigureSpot(m, "fistL", GuardTip), d = (tip - h).normalized;
            if (f.Stick == 'h') { Vector3 s = Vector3.Cross(d, Vector3.forward).normalized, k = h + d * 34f; MsLimb(h - d * 5f, h + d * 38f, 1.8f, 1.8f, col, 8); MsLimb(k, k + s * 11f - d * 2f, 1.7f, 1.7f, col, 8); MsLimb(k + s * 11f - d * 2f, k + s * 11f - d * 8f, 1.7f, 1.5f, col, 7); return; }
            if (!GkSpins(f)) return;
            { Vector3 q = h + new Vector3(6f, 0f, 0f); V2 w0 = mO + (mDir * q.x + mSide * q.y) * mU; gkDisc = new Vector3(w0.X, w0.Y, q.z * mU); gkDiscT = GkT; gkWay = mDir; } float a = GkT * 30f; for (int i = 2; i >= 0; i--) { float b = a - i * 0.2f; Vector3 w = new Vector3(0.12f, Mathf.Cos(b), Mathf.Sin(b)), o = h + new Vector3(6f, 0f, 0f); if (i == 0) { MsLimb(o - w * 11f, o + w * 28f, 1.8f, 1.8f, col, 8); MsLimb(h - new Vector3(3f, 0f, 0f), o, 1.6f, 1.6f, col, 7); } }
        }

        /// Under everyone: his tells.
        bool GkFloor(float now)
        {
            if (GkNow == null || !GkAct) return false; float t = GkT;
            foreach (var q in GkNow.Tells)
            {
                if (t < q.From || t >= q.Till + (q.Kind == 'c' ? 0.1f : 0f)) continue; float w = Mathf.Clamp01((t - q.From) / Mathf.Max(0.01f, q.To - q.From));
                if (q.Kind == 'l')
                {
                    V2 a = GkHome + q.At, b = a + q.Dir * q.R, s = q.Dir.Orthogonal() * (q.Wide * 0.5f); bool locked = t >= q.To; Rgba c = locked ? GkRed : GkAmber; float beat = locked ? 0.75f + 0.25f * Mathf.Sin(t * 60f) : 1f;
                    Line(a, b, q.Wide, c.WithAlpha(0.1f)); Line(a, a + q.Dir * (q.R * w), q.Wide, c.WithAlpha(0.22f * beat)); Line(a + s, b + s, 2f, c.WithAlpha(0.8f)); Line(a - s, b - s, 2f, c.WithAlpha(0.8f)); Line(b + s, b - s, 2f, c.WithAlpha(0.8f)); continue;
                }
                var e = GkNow.Foes[q.Who].E; V2 p = e.Disp; float side = q.Side;
                if (q.Kind == 'w')
                {
                    Wedge(p, q.R, e.Facing, q.Half, GkAmber.WithAlpha(0.1f), 20); Arc(p, q.R, 2f, GkAmber.WithAlpha(0.85f), 20, e.Facing - q.Half, q.Half * 2f);
                    if (side == 0f) { Wedge(p, Mathf.Max(1f, q.R * w), e.Facing, q.Half, GkRed.WithAlpha(0.28f), 14); foreach (int k in new[] { -1, 1 }) Line(p, p + V2.FromAngle(e.Facing + k * q.Half) * q.R, 1.8f, GkAmber.WithAlpha(0.8f)); }
                    else Wedge(p, q.R, e.Facing + side * (q.Half - q.Half * w), q.Half * w + 0.001f, GkAmber.WithAlpha(0.2f), 20); continue;
                }
                float u = GuardSwingEase(w), fade = 1f - Mathf.Clamp01((t - q.To) / 0.1f), sweep = Mathf.Min(1.2f, u * q.Half * 2f), lead = e.Facing + side * (q.Half - u * q.Half * 2f), from = side > 0f ? lead : lead - sweep;
                Wedge(p, q.R, e.Facing + side * (q.Half - u * q.Half), u * q.Half + 0.001f, Rgba.White.WithAlpha(0.12f * fade), 20); for (int k = 0; k < 3; k++) Arc(p, q.R * (0.9f - 0.22f * k), 5f - k * 1.4f, Rgba.White.WithAlpha((0.9f - 0.2f * k) * fade), 12, from, sweep);
            }
            GkUnder?.Invoke(this); return true;
        }
        public static Action<ArenaApp> GkUnder; Vector3 gkDisc; float gkDiscT = -9f; V2 gkWay;

        Vector3 GkAt(V2 p, float z) => new Vector3(GkHome.X + p.X, GkHome.Y + p.Y, z);

        /// The stick in the air (or lying there), `spin` round.
        internal void GkStick(V2 p, float z, float spin, bool flying, bool glow)
        {
            Vector3 c = GkAt(p, z), d = new Vector3(Mathf.Cos(spin), Mathf.Sin(spin), flying && z < 24f ? 0.3f : 0f), s = new Vector3(-d.y, d.x, 0f); V2 g = new V2(c.x, c.y);
            if (glow) { if (flying) { EfBegin(g, z); EfPuff(g, z, 20f, GkAmber.WithAlpha(0.35f)); EfEnd(); } return; }
            Rgba lit = GkSteel; if (flying) for (int i = 5; i >= 1; i--) { float b = spin - i * 0.24f; Vector3 w = new Vector3(Mathf.Cos(b), Mathf.Sin(b), 0f); EfStick(c - w * 15f, c + w * 15f, 1.6f, 1.6f, Rgba.White.WithAlpha(0.32f - 0.05f * i), Rgba.White.WithAlpha(0.32f - 0.05f * i)); }
            EfStick(c - d * 14f, c + d * 14f, 3.4f, 3.4f, lit, lit); EfStick(c - d * 7f, c - d * 7f + s * 6.5f, 3f, 3f, lit, lit); EfStick(c - d * 14f + new Vector3(0f, 0f, 0.8f), c + d * 14f + new Vector3(0f, 0f, 0.8f), 1f, 1f, new Rgba(0.75f, 0.82f, 1f), new Rgba(0.75f, 0.82f, 1f));
        }

        /// The Rioters he has whistled on: an amber ring and streaks behind them.
        internal void GkRush(GuardMock m, float t, float a, float b, bool glow)
        {
            if (t < a || t > b) return; foreach (var f in m.Foes) if (f.Type == EnemyType.Rioter) { V2 p = f.At(t), w = f.At(t - 0.05f), d = p - w; float v = d.Length; Vector3 c = GkAt(p, 14f); EfBegin(new V2(c.x, c.y), 10f); if (glow) EfPuff(new V2(c.x, c.y), 14f, 20f, GkAmber.WithAlpha(0.3f)); else { EfWave(new V2(c.x, c.y), 17f, 5f, GkAmber.WithAlpha(0.85f), 28); if (v > 3f) { d = d * (1f / v); for (int i = -1; i <= 1; i++) { V2 o = p + d.Orthogonal() * (i * 8f) - d * 12f; EfBar(GkAt(o, 14f + 7f * Mathf.Abs(i)), GkAt(o - d * 26f, 14f + 7f * Mathf.Abs(i)), 2.6f, 0.4f, GkAmber.WithAlpha(0.8f), GkAmber.WithAlpha(0f)); } } } EfEnd(); }
        }

        void GkFx(bool glow)
        {
            if (GkNow == null || !GkAct) return; var m = GkNow; float t = GkT; m.Fx(this, glow, t);
            if (t - gkDiscT < 0.04f && t > 0f)
            {
                Vector3 s = new Vector3(-gkWay.Y, gkWay.X, 0f), c = gkDisc, p = c + s * 16f; V2 g = new V2(c.x, c.y); if (glow) { EfBegin(g, c.z); EfPuff(g, c.z, 17f, GkAmber.WithAlpha(0.22f)); EfEnd(); }
                else for (int i = 1; i <= 26; i++) { float a = i * MathX.Tau / 26f, k = Mathf.Repeat(a - t * 30f, MathX.Tau) / MathX.Tau; Vector3 d = s * Mathf.Cos(a) + Vector3.forward * Mathf.Sin(a), q = c + d * 16f; var col = Rgba.White.WithAlpha(0.15f + 0.6f * k * k); EfStick(p, q, 1.6f, 1.6f, col, col); if (i % 2 == 0) EfStick(c + d * 3f, q, 1f, 2.4f, Rgba.White.WithAlpha(0f), Rgba.White.WithAlpha(0.05f + 0.3f * k * k)); p = q; }
            }
            foreach (var s in m.Shots)
            {
                Vector3 p; Vector3 w; float k = (t - s.T) / Mathf.Max(0.01f, s.Meet - s.T); if (k < 0f) continue; Rgba col = OaCyan;
                if (k < 1f) { p = GkAt(V2.Lerp(s.From, s.To, k), 24f); w = GkAt(V2.Lerp(s.From, s.To, Mathf.Max(0f, k - 0.22f)), 24f); }
                else if (s.Off && t < s.Meet + 0.22f) { float seed = s.T * 977f; V2 d = V2.FromAngle((s.From - s.To).Angle + ((int)(seed) % 2 == 0 ? 1f : -1f) * (0.9f + 0.5f * Mathf.Abs(Mathf.Sin(seed)))); float o = (t - s.Meet) * 420f; p = GkAt(s.To + d * o, 26f + o * 0.5f); w = GkAt(s.To + d * Mathf.Max(0f, o - 22f), 26f + Mathf.Max(0f, o - 22f) * 0.5f); col = GkAmber; }
                else continue;
                V2 c = new V2(p.x, p.y); EfBegin(c, p.z); if (glow) EfPuff(c, p.z, 11f, col.WithAlpha(0.45f)); else { EfBar(p, w, 3.6f, 0.4f, Rgba.White, col.WithAlpha(0f)); EfBall(c, p.z, 2.6f, Rgba.White.Mix(col, 0.35f), 8); } EfEnd();
            }
            foreach (var h in m.Blows)
            {
                float a = t - h.T; if (a < 0f || a > 1.4f) continue; Vector3 at = GkAt(h.At, h.Z); V2 c = new V2(at.x, at.y); int seed = (int)(h.T * 977f); oaCol = h.Kind == 'c' ? OaCyan : OaGold;
                if (h.Kind == 'b') oaCol = GkAmber; EfBegin(c, Mathf.Max(6f, at.z));
                switch (h.Kind) { case 'h': OaHit(at, h.Dir, h.Size, a, seed, glow); break; case 'c': OaHit(at, h.Dir, h.Size * 1.3f, a, seed, glow); if (a < 0.4f) OaWave(c, 46f, a, glow); break; case 'b': OaHit(at, h.Dir, 0.34f, a, seed, glow); break; case 'w': if (a < 0.45f) { float u = a / 0.45f; if (!glow) for (int k = 0; k < 2; k++) EfWave(c, h.Size * (1f - (1f - u) * (1f - u)) * (1f - 0.07f * k), (6f - 3f * k) * (1f - u) + 1f, GkAmber.WithAlpha((0.8f - 0.35f * k) * (1f - u)), 56); } break; default: GkSlam(c, h.Size, a, seed, glow, h.Dir != 0f); break; }
                EfEnd();
            }
        }

        /// The stick on the floor: cracks, a ring of dust.
        void GkSlam(V2 at, float r, float a, int seed, bool glow, bool ahead)
        {
            float u = Mathf.Clamp01(a / 0.36f), grow = KnUp(u), fade = 1f - u, cool = Mathf.Clamp01(1f - (a - 0.5f) / 0.8f); if (glow) { EfPuff(at, 6f, r * (0.35f + 0.4f * grow), oaCol.WithAlpha(0.6f * fade * fade)); return; }
            EfDown(); for (int i = 0; i < 9; i++) { float g = i * MathX.Tau / 9f + 0.4f * EfNoise(seed + i), l = r * (0.7f + 0.3f * EfNoise(seed + i * 5)) * KnUp(a / 0.1f); V2 p = at; for (int k = 1; k <= 3; k++) { V2 q = at + V2.FromAngle(g + 0.3f * EfNoise(seed + i * 9 + k)) * (l * k / 3f); Line(p, q, 3.6f - k, new Rgba(0.03f, 0.03f, 0.05f, 0.85f * cool)); p = q; } } if (ahead) for (int i = -1; i <= 1; i++) { V2 p = at; for (int k = 1; k <= 5; k++) { V2 q = at + V2.FromAngle(i * 0.3f + 0.16f * EfNoise(seed + i * 7 + k * 3)) * (50f * (1f - 0.25f * Math.Abs(i)) * KnUp(a / 0.12f) * k / 5f); Line(p, q, 4.6f - 0.7f * k, new Rgba(0.03f, 0.03f, 0.05f, 0.9f * cool)); p = q; } } EfUp();
            if (u < 1f) EfWave(at, r * grow, 16f * fade + 2f, OaPale.WithAlpha(0.7f * fade));
        }
    }
}
