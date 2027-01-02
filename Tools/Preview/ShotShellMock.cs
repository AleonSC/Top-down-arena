using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// SHELLCLIP=<id>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d; shellmock.sh runs it, 3 players): the Tank Hemomancer's Blood Shell reworked, acted out by the real figure, an ally and enemies in the
// real arena (Docs/BloodShellRework.md): `carapace` (plates of clotted blood), `maelstrom` (a whirling wall of it), `today` (the game's own look on the same stage). A mockup: no rules are played.
// The blood is drawn with the Blood Blast's own pieces (Game/BloodBlastForge.cs), so a picked look moves into the game as it is.
static partial class Shot {
  static bool ShellClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("SHELLCLIP"); if (env == null) return false;
    var inv = System.Globalization.CultureInfo.InvariantCulture; var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1; NetPeer.PeerTimeout = 1e9;
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    var g = host.Game; g.Bot = false; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    var s = HealMocks.Shell(q[0]); bool today = s.Id == "today"; V2 home = new V2(640f, 460f);
    me.Kit = Kit.Hemomancer; me.Role = Role.Tank; me.Stats = new Stats(); me.Def = Defs.Get(Role.Tank); me.Weapon = Defs.WeaponOf(WeaponId.BloodBlast); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f; me.Combo = 0;
    foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    var mates = g.Players.Values.Where(p => p != me).OrderBy(p => p.Id).ToList(); var ally = mates[0];
    ally.Kit = Kit.Soldier; ally.Role = Role.Dps; ally.Def = Defs.Get(Role.Dps); ally.Weapon = Defs.Weapon(Role.Dps, Kit.Soldier, 1); ally.MaxHp = ally.Hp = 200f;
    Func<EnemyType, V2, Enemy> put = (type, at) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; return e; };
    var foes = s.Foes.Select(f => put(EnemyType.Grunt, home)).ToList(); var far = put(EnemyType.Brute, new V2(1500f, 80f));
    float zoom = float.Parse(Environment.GetEnvironmentVariable("SHZOOM") ?? "2.6", inv); int from = q.Length > 2 ? int.Parse(q[2]) : 0, len = q.Length > 3 ? int.Parse(q[3]) : Mathf.RoundToInt(ShellMock.Len * 60f), n = 0;
    var steps = new List<string>(); var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(1275f, 5f, 0f); set("aimLine", false);
    var rattle = typeof(ArenaApp).GetMethod("Rattle", f2); ArenaApp.LkHome = home; ArenaApp.LkNow = s.M; ArenaApp.BzPaint(); ArenaApp.BzBody = s.Body;
    var shown = new List<Effect>(); Action<float, FxKind, V2, V2, float> show = (t0, kind, at, to, dur) => shown.Add(new Effect { Kind = kind, Pos = at, Pos2 = to, Color = new Rgba(0.85f, 0.12f, 0.2f), Radius = Game.ShellRadius, Dur = dur, T = -t0 });
    if (today) { show(ShellMock.Up, FxKind.ShellPop, home, new V2(me.Id, 2f), 0.5f); foreach (var b in s.Shots) show(b.Hit, FxKind.ShellHit, home + LightMocks.XY(b.Spot), home, 0.55f); show(ShellMock.Pop, FxKind.ShellPop, home, new V2(me.Id, 1f), 0.7f); }
    for (int i = -30; i < len; i++) {
      float t = Mathf.Max(0f, i / 60f); ArenaApp.LkT = ArenaApp.LkReal = t;
      g.State = MatchState.Fighting; me.FireCd = 1f; me.ShellOn = false; me.Hp = me.MaxHp; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Bullets.Clear(); g.Effects.Clear(); g.Zones.Clear(); ((System.Collections.IDictionary)typeof(ArenaApp).GetField("hurtBars", f2).GetValue(app)).Clear();
      foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
      foreach (var p in g.Players.Values) { p.InvulnT = 9f; p.ShieldHp = 0f; } foreach (var e in foes) e.Pos = e.Disp = new V2(1500f, 820f);
      HostInput = () => new PlayerInput { AimAt = home + new V2(240f, 0f) }; if (i > 0) foreach (var v in s.Shakes) if (v.x > t - 1f / 60f && v.x <= t) rattle.Invoke(app, new object[] { v.y, 0.24f });
      Step(host); g.Bullets.Clear(); g.Effects.Clear(); g.Orbs.Clear(); me.InvulnT = 0f; me.Flash = 0f; me.Pos = me.Disp = home; me.Aim = 0f; me.Hp = me.MaxHp * (1f / 3f + 2f / 3f * s.Left(t)); far.Pos = far.Disp = new V2(1500f, 80f); far.FireT = 99f;
      me.ShellOn = today && t >= ShellMock.Up && t < ShellMock.Pop;
      if (today) foreach (var x in s.Live(shown, t)) g.Effects.Add(x);
      foreach (var p in mates) { p.InvulnT = 0f; p.Flash = 0f; p.DashT = 0f; p.FireCd = 9f; p.Firing = false; p.Hp = p.MaxHp; p.Pos = p.Disp = new V2(150f, 820f); }
      ally.Pos = ally.Disp = home + LightMocks.XY(s.Mate); ally.Aim = s.MateAim(t); ally.AimAt = ally.Pos + V2.FromAngle(ally.Aim) * 200f; ally.Hp = ally.MaxHp * s.MateHp(t);
      ArenaApp.LkBarsOf.Clear(); ArenaApp.LkBarsOf.Add(new KeyValuePair<V2, float>(ally.Pos, s.MateHp(t)));
      for (int k = 0; k < foes.Count; k++) {
        var e = foes[k]; var at = s.FoeAt(k, t); e.Pos = e.Disp = home + LightMocks.XY(at); e.Hp = e.MaxHp; e.FireT = 99f; e.SlowT = 0f; e.StunT = t > ShellMock.Pop + 0.4f ? 0.2f : 0f; e.Flash = t >= ShellMock.Pop && t < ShellMock.Pop + 0.09f ? 0.1f : 0f; e.Ang = e.Facing = Mathf.Atan2(-at.y, -at.x);
        ArenaApp.LkLifts[e.Id] = at.z; e.AirFrom = 0f; e.AirMax = 0.6f; e.AirT = at.z > 3f ? 0.3f : 0f;
      }
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      typeof(ArenaApp).GetMethod("ClearAirTrails", f2).Invoke(app, null);
      var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); set("camZoom", zoom); set("camFocus", home + new V2(0f, -14f) - new V2(lean.X, -lean.Y)); set("trauma", 0f);
      if (i >= from && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(Environment.GetEnvironmentVariable("SHLABEL") == "1" ? t.ToString("0.00", inv) : s.Say(t)); }
      else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    /// The stage all three play on: when it goes up and bursts, the shots it stops, who comes at it, the ally inside.
    public sealed class ShellMock
    {
        public const float Up = 0.46f, Pop = 3.7f, Len = 4.9f, R = 96f;
        public struct Shot_ { public float Hit, G; public bool Hard; public Vector3 Way => new Vector3(Mathf.Cos(G), Mathf.Sin(G), 0f); public Vector3 Spot => Way * (R + 2f) + new Vector3(0f, 0f, 20f); }
        public string Id; public readonly LightMock M = new LightMock(); internal ArenaApp.KtClip Body; public readonly List<Shot_> Shots = new List<Shot_>(); public readonly List<Vector2> Foes = new List<Vector2>(), Shakes = new List<Vector2>(); public readonly List<Vector2> Fires = new List<Vector2>();
        public Vector3 Mate = new Vector3(-30f, 44f, 0f); public object[] Words;
        /// How much health it has left to spend, 1 to 0.
        public float Left(float t) { float n = 0f; foreach (var s in Shots) n += Mathf.Clamp01((t - s.Hit) / 0.12f); return t >= Pop ? 0f : 1f - 0.97f * n / Shots.Count; }
        public float MateHp(float t) { float n = 0f; foreach (var s in Shots) n += Mathf.Clamp01((t - s.Hit - 0.42f) / 0.14f); return 0.3f + 0.62f * n / Shots.Count; }
        public float MateAim(float t) { float a = Fires[0].y; foreach (var f in Fires) a = Mathf.Lerp(a, f.y, HealMocks.S(t, f.x - 0.2f, f.x - 0.04f)); return a; }
        public Vector3 FoeAt(int k, float t)
        {
            float g = Foes[k].x, r0 = Foes[k].y, rest = R + 21f, r = r0 > rest ? Mathf.Lerp(r0, rest, HealMocks.L(t, 0.1f, 1.3f + 0.07f * k)) : Mathf.Lerp(r0, rest, HealMocks.Out(t, Up + 0.1f, Up + 0.34f)), z = r0 > rest ? 0f : 16f * Mathf.Sin(MathX.Pi * HealMocks.L(t, Up + 0.1f, Up + 0.38f));
            g += (k % 2 == 0 ? 0.13f : -0.11f) * HealMocks.L(t, 1.3f, Pop) * 1.6f; float u = HealMocks.L(t, Pop + 0.02f, Pop + 0.55f);
            if (u > 0f) { r += 74f * (1f - (1f - u) * (1f - u)); z = 46f * Mathf.Sin(MathX.Pi * u); } return new Vector3(Mathf.Cos(g) * r, Mathf.Sin(g) * r, z);
        }
        public IEnumerable<Effect> Live(List<Effect> all, float t) { foreach (var x in all) { if (!born.TryGetValue(x, out float b)) born[x] = b = -x.T; float a = t - b; if (a < 0f || a >= x.Dur) continue; x.T = a; yield return x; } }
        readonly Dictionary<Effect, float> born = new Dictionary<Effect, float>();
        public string Say(float t) { string s = ""; for (int i = 0; i < Words.Length; i += 2) if (t >= Convert.ToSingle(Words[i])) s = (string)Words[i + 1]; return s; }
    }

    public static partial class HealMocks
    {
        public static ShellMock Shell(string id)
        {
            var s = new ShellMock { Id = id }; const float Up = ShellMock.Up, Pop = ShellMock.Pop;
            for (int i = 0; i < 30; i++) { float u = i / 29f; s.Shots.Add(new ShellMock.Shot_ { Hit = 1.15f + 2.3f * u + 0.03f * (Rnd(i * 7) - 0.5f), G = i * 2.4f + 0.5f * (Rnd(i * 3) - 0.5f) }); }
            foreach (var f in new[] { new Vector2(0.15f, 176f), new Vector2(-0.75f, 74f), new Vector2(0.95f, 186f), new Vector2(2.5f, 190f), new Vector2(-2.6f, 176f), new Vector2(1.75f, 72f), new Vector2(-1.65f, 168f), new Vector2(3.3f, 180f) }) s.Foes.Add(f);
            for (int i = 0; i < 7; i++) { int k = new[] { 5, 3, 7, 3, 5, 2, 5 }[i]; float t = 1.3f + 0.34f * i; Vector3 d = s.FoeAt(k, t) - s.Mate; for (int j = 0; j < 3; j++) s.Fires.Add(new Vector2(t + 0.07f * j, Mathf.Atan2(d.y, d.x))); }
            s.Shakes.Add(new Vector2(Up, 7f)); s.Shakes.Add(new Vector2(Pop, 16f)); for (int i = 0; i < s.Shots.Count; i += 2) s.Shakes.Add(new Vector2(s.Shots[i].Hit, 1.3f));
            s.Words = new object[] { 0f, "", 0.1f, "", Up, "", 1.1f, "", Pop, "" };
            if (id == "carapace")
            {
                s.Words = new object[] { 0f, "", 0.1f, "Fists into the floor", Up + 0.1f, "Blood rises and clots into plates", 1.15f, "Each shot cracks a plate", 2.7f, "Cracked through: nearly out of health", Pop, "Burst" };
                s.Body = P("0 h 13 12 23;l 14 -11 25;b 0 10;B 0 10;g 0;n 12;c 4;w 8;y 0;u 0;p 0;R -6 7 0;L 7 -6 0", ".14 h 2 14 46;l 4 -13 46;n -10;c 0", ".3 h -2 10 60;l 0 -10 60;n -24;c 1;w 0;u 12", Up + " h 20 8 7;l 20 -8 7;n 48;c 13;u 0;R -11 9 0;L 13 -8 0", ".74 h 20 9 7;l 20 -9 7;n 45;c 13",
                    "1.02 h 14 19 30;l 14 -19 30;n 6;c 6;R -8 10 0;L 9 -9 0", "1.9 h 15 20 33;l 15 -20 33;n 9;c 7", "2.6 h 15 19 31;l 15 -19 31;n 13;c 8", "3.3 h 10 9 27;l 10 -9 27;n 24;c 11", "3.58 h 9 4 25;l 9 -4 25;n 34;c 14", Pop + " h 6 27 42;l 6 -27 42;n -20;c 2;u 9", "3.92 h 3 26 45;l 3 -26 45;n -18;c 2;u 0", "4.4 h 12 14 26;l 13 -13 27;n 10;c 5", "4.8 h 13 12 23;l 14 -11 25;n 12;c 4;R -6 7 0;L 7 -6 0");
            }
            else if (id == "maelstrom")
            {
                s.Words = new object[] { 0f, "", 0.1f, "Whip it up off the floor", Up + 0.1f, "A wall of blood, whirling", 1.15f, "Shots are swallowed and carried round", 2.7f, "Running thin: nearly out of health", Pop - 0.3f, "Pulled tight...", Pop, "...and let go" };
                s.Body = P("0 h 13 12 23;l 14 -11 25;b 0 10;B 0 10;g 0;n 12;c 4;w 8;y 0;u 0;p 0;R -6 7 0;L 7 -6 0", ".2 h 4 -12 12;l -2 -19 14;n 24;c 11;w -34;y -20", ".34 h 12 20 16;l -8 -22 18;n 14;c 9;w 10;y 60", Up + " h 8 25 28;l 4 -24 30;n 4;c 5;y 220;w 20;u 3", ".7 h 4 24 44;l 6 -24 40;n -6;c 2;y 360;w 0;u 0",
                    "1.0 h 4 10 62;l 16 -17 24;n -2;c 4;y 360;R -8 10 0;L 9 -9 0", "1.3 h 10 4 62;l 16 -18 25", "1.6 h 6 14 62;l 15 -19 24", "1.9 h 0 8 62;l 16 -17 25", "2.2 h 9 3 62;l 16 -18 24;n 2", "2.5 h 7 14 61;l 15 -19 25", "2.8 h 0 9 60;l 16 -17 24;n 5;c 6", "3.1 h 9 4 58;l 15 -18 25;n 8", "3.36 h 8 16 50;l 14 -20 30;c 7;n 10",
                    "3.62 h 9 3 29;l 9 -3 27;n 28;c 12;w -24", Pop + " h 8 27 34;l 8 -27 34;n -14;c 3;w 12;u 7", "3.94 h 5 27 38;l 5 -27 38;n -14;c 3;u 0", "4.4 h 12 14 26;l 13 -13 27;n 10;c 5;w 8", "4.8 h 13 12 23;l 14 -11 25;n 12;c 4;R -6 7 0;L 7 -6 0");
            }
            s.M.Fx = (app, glow) => app.ShmDraw(s, glow); s.M.Floor = app => app.ShmFloor(s); return s;
        }
    }

    public partial class ArenaApp
    {
        const int ShmRows = 3, ShmPer = 13; readonly List<Vector3> shmOrder = new List<Vector3>(); readonly Vector3[,] shmP = new Vector3[80, 12]; readonly Color[,] shmC = new Color[80, 12]; float shmA;

        static Vector3 ShmV(float g, float r, float z = 0f) => new Vector3(Mathf.Cos(g) * r, Mathf.Sin(g) * r, z);
        static float ShmTurn(float g) => Mathf.Repeat(g + MathX.Pi, MathX.Tau) - MathX.Pi;
        static float ShmBeat(float t, float left) => Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * Mathf.Lerp(9f, 4.2f, left))), 5f);

        /// What both lay on the floor: a dark wet ring, and the arteries that run from his feet out to the wall and feed it.
        public void ShmFloor(ShellMock s)
        {
            if (s.Id == "today") return; float t = LkReal, gone = 1f - VbS(t, ShellMock.Pop + 0.05f, ShellMock.Pop + 0.5f), dry = 1f - VbS(t, ShellMock.Pop + 0.45f, ShellMock.Pop + 1.1f), k = VbS(t, ShellMock.Up, ShellMock.Up + 0.3f) * gone, R = ShellMock.R; V2 o = LkHome; if (t > ShellMock.Pop && dry > 0.01f) { float u = KnUp((t - ShellMock.Pop) / 0.25f); for (int i = 0; i < 26; i++) { float g = i * 2.4f, q = (40f + 95f * VbRand(i + 5)) * (0.5f + 0.5f * u); V2 c = o + V2.FromAngle(g) * q; float w = (5f + 11f * VbRand(i + 40)) * u * (0.5f + 0.5f * dry); Circle(c, w + 1.5f, VbFloorC.Mix(VbBlack, 0.4f).WithAlpha(dry), 16); Circle(c, w, VbFloorC.Mix(VbMid, 0.2f).WithAlpha(dry), 16); Line(c, c + V2.FromAngle(g) * (w * 2.1f), w * 0.5f, VbFloorC.Mix(VbMid, 0.12f).WithAlpha(dry)); } } if (k <= 0.01f) return;
            Circle(o, R, VbFloorC.Mix(VbBlack, 0.3f).WithAlpha(0.3f * k), 48); Arc(o, R + 2f, 15f * k, VbFloorC.Mix(VbBlack, 0.35f).WithAlpha(0.95f * k), 56); Arc(o, R + 1f, 9f * k, VbFloorC.Mix(VbMid, 0.25f).WithAlpha(0.95f * k), 56);
            for (int v = 0; v < 9; v++)
            {
                float g = v * MathX.Tau / 9f + 0.2f, go = Mathf.Repeat(t * 1.5f + v * 0.37f, 1f); V2 was = o + V2.FromAngle(g) * 12f;
                for (int i = 1; i <= 12; i++) { float u = i / 12f; V2 n = o + V2.FromAngle(g + 0.3f * Mathf.Sin(v * 2f + u * 5f) * u) * Mathf.Lerp(12f, R, u * Mathf.Min(1f, k * 1.2f)); float w = (1.1f + 2.2f * u) * k * (1f + 1.5f * Mathf.Max(0f, 1f - 7f * Mathf.Abs(u - go))); Line(was, n, w + 2f, VbDeep.Mix(VbBlack, 0.3f).WithAlpha(0.8f * k)); Line(was, n, w, VbMid.Mix(VbHot, Mathf.Max(0f, 1f - 6f * Mathf.Abs(u - go))).WithAlpha(0.95f * k)); was = n; }
            }
        }

        public void ShmDraw(ShellMock s, bool glow)
        {
            float t = LkReal; VbFrame was = vbIn; float wasT = vbT, wasFar = vbFar; vbFar = 1f; vbT = t; vbIn = new VbFrame { O = LkHome, F = new V2(1f, 0f), S = new V2(0f, 1f) };
            foreach (var b in s.Shots) { float a = b.Hit - t; if (a > 0f && a < 1.15f) CzOrb(b.Spot + b.Way * (165f * a), b.Way * -165f, glow); }
            foreach (var f in s.Fires) { Vector3 d = ShmV(f.y, 1f); HqTracer(s.Mate + d * 22f + new Vector3(0f, 0f, 26f), s.Mate + d * 150f + new Vector3(0f, 0f, 20f), f.x, CzVolt, glow); }
            if (s.Id == "carapace") ShmCarapace(s, t, glow); else if (s.Id == "maelstrom") ShmMaelstrom(s, t, glow);
            if (s.Id != "today")
            {
                int k = 0; foreach (var b in s.Shots) { if (k++ % 2 == 0) { VbFrame f = vbIn; VbPlain(); Vector3 h = new Vector3(LkHome.X, LkHome.Y, 30f); VbHome(h, new Vector3(h.x + s.Mate.x, h.y + s.Mate.y, 26f), b.Hit + 0.06f, b.Hit + 0.42f, k, glow); vbIn = f; } }
                ShmBurst(s, t, glow);
            }
            vbIn = was; vbT = wasT; vbFar = wasFar;
        }

        /// The blow both end with: a crown, rings, and drops of it thrown over the floor.
        void ShmBurst(ShellMock s, float t, bool glow)
        {
            const float P = ShellMock.Pop; float R = ShellMock.R; VbFlash(new Vector3(0f, 0f, 30f), 120f, P, glow); VbRipple(Vector3.zero, 190f, P, glow); VbRipple(Vector3.zero, 150f, P + 0.07f, glow); VbFrame f = vbIn; VbCrown(Vector3.zero, 70f, 62f, P + 0.01f, glow); vbIn = f;
            ShmSpray(P, 90, R * 0.9f, 190f, 210f, 3, glow);
        }

        /// Drops thrown out from a ring of radius r, falling.
        void ShmSpray(float from, int n, float r, float speed, float up, int seed, bool glow)
        {
            float a = vbT - from; if (a < 0f || a > 1f || glow) return;
            for (int i = 0; i < n; i++) { float g = i * 2.4f + VbRand(seed + i), v = speed * (0.3f + 0.7f * VbRand(seed + i * 3)), h = up * (0.3f + 0.7f * VbRand(seed + i * 5)), z0 = 12f + 40f * VbRand(seed + i * 7); Func<float, Vector3> at = q => ShmV(g, r + v * q, z0 + h * q - 390f * q * q); Vector3 p = at(a), q0 = at(Mathf.Max(0f, a - 0.035f)); if (p.z < 1f) continue; VbBar(p, q0, 4.6f * (0.35f + 0.65f * VbRand(seed + i * 11)), 0.5f, VbMid.Mix(VbHot, 0.4f * VbRand(i)), VbDeep); }
        }

        // --- Carapace: three rows of clotted plates, closing like a bud ---------------------------------------------------------------

        void ShmCarapace(ShellMock s, float t, bool glow)
        {
            const float Up = ShellMock.Up, Pop = ShellMock.Pop; float R = ShellMock.R, left = s.Left(t), beat = ShmBeat(t, left), strain = VbS(t, Pop - 0.34f, Pop);
            VbCrown(new Vector3(20f, 0f, 0f), 22f, 34f, Up, glow); vbIn = new VbFrame { O = LkHome, F = new V2(1f, 0f), S = new V2(0f, 1f) }; VbRipple(Vector3.zero, R + 10f, Up, glow);
            for (int i = 0; i < 20; i++) { float g = i * MathX.Tau / 20f, d = Mathf.Abs(ShmTurn(g)) / MathX.Pi; VbGeyser(ShmV(g, R + 3f), ShmV(g, 14f), 54f + 22f * VbRand(i), 7f, Up + 0.1f + 0.2f * d, 0.5f, glow); }
            shmOrder.Clear(); for (int j = 0; j < ShmRows; j++) for (int i = 0; i < ShmPer; i++) { float g = (i + 0.5f * (j % 2)) * MathX.Tau / ShmPer; Vector3 m = VbW(ShmV(g, R - 5f * j, 18f + 16f * j)); shmOrder.Add(new Vector3(-Vector3.Dot(m, pvFwd), j, i)); } shmOrder.Sort((a, b) => a.x.CompareTo(b.x));
            EfBegin(LkHome, 14f);
            foreach (var o in shmOrder) ShmPlate(s, t, (int)o.y, (int)o.z, left, beat, strain, glow);
            EfEnd();
            foreach (var b in s.Shots)  // chips and a spark where each shot stops
            {
                float a = t - b.Hit; if (a < 0f || a > 0.5f) continue; VbFlash(b.Spot, 26f, b.Hit, glow); if (glow) continue; int sd = (int)(b.G * 97f);
                for (int i = 0; i < 9; i++) { float g = b.G + 1.1f * (VbRand(sd + i) - 0.5f) * 2f, v = 60f + 110f * VbRand(sd + i * 3); Vector3 p = b.Spot + ShmV(g, v * a, (60f + 90f * VbRand(sd + i * 5)) * a - 330f * a * a); if (p.z < 1f) continue; Vector3 d = new Vector3(Mathf.Cos(a * 14f + i), Mathf.Sin(a * 11f + i), Mathf.Sin(a * 17f + i)) * 3.4f; VbBar(p - d, p + d, 3.6f * (1f - a), 0.6f, VbMid, VbDeep); }
            }
        }

        void ShmPlate(ShellMock s, float t, int j, int i, float left, float beat, float strain, bool glow)
        {
            const float Up = ShellMock.Up, Pop = ShellMock.Pop; int sd = j * 31 + i; float g = (i + 0.5f * (j % 2)) * MathX.Tau / ShmPer, late = Up + 0.16f + 0.2f * Mathf.Abs(ShmTurn(g)) / MathX.Pi + 0.1f * j, k = VbSpring((t - late) / 0.17f); if (k <= 0.02f) return;
            float a = t - Pop; if (a > 0.85f) return; float hit = 0f, hurt = 0f;
            foreach (var b in s.Shots) { if (t < b.Hit) continue; float near = Mathf.Abs(ShmTurn(b.G - g)) * ShmPer / MathX.Tau; if (near > 0.75f) continue; hit = Mathf.Max(hit, Mathf.Exp(-(t - b.Hit) * 9f) * (1f - 0.5f * near)); hurt += 0.34f; }
            hurt = Mathf.Clamp01(Mathf.Max(hurt * (j == 0 ? 1f : 0.7f), strain)); float hot = Mathf.Clamp01(hit + 0.75f * strain), fresh = 1f - VbS(t, late + 0.1f, late + 0.5f);
            float tall = (j == 0 ? 40f : j == 1 ? 62f : 82f) * (0.92f + 0.16f * VbRand(sd)) * k * (1f - (0.1f + 0.19f * j) * Mathf.Clamp01(0.3f - 1.6f * Vector3.Dot(ShmV(g, 1f), pvFwd) / new Vector2(pvFwd.x, pvFwd.y).magnitude)), r0 = ShellMock.R + 5f - 5f * j, lean = j == 0 ? -7f : j == 1 ? 12f : 34f, wide = MathX.Tau / ShmPer * (j == 2 ? 0.52f : 0.64f), push = -7f * hit + 2.2f * beat + 5f * strain * Mathf.Sin(t * 70f + sd);
            Vector3 mid = ShmV(g, r0, tall * 0.45f), rad = ShmV(g, 1f), tan = new Vector3(-rad.y, rad.x, 0f), fly = Vector3.zero; float turn = 0f, size = 1f;
            if (a > 0f) { fly = rad * ((190f + 110f * VbRand(sd + 9)) * a) + new Vector3(0f, 0f, (130f + 110f * VbRand(sd + 5)) * a - 330f * a * a) + tan * (50f * (VbRand(sd + 3) - 0.5f) * a); turn = a * (7f + 7f * VbRand(sd + 7)); size = 1f - VbS(a, 0.45f, 0.85f); }
            float c0 = Mathf.Cos(turn), s0 = Mathf.Sin(turn);
            Func<float, float, Vector3> at = (u, w) =>
            {
                float shape = Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(w, 2.1f)), 0.7f) * (0.8f + 0.5f * w * (1f - w)), h = g + wide * u * shape; Vector3 p = ShmV(h, r0 - lean * w * w + 6.5f * (1f - u * u) * (1f - 0.5f * w) + push, tall * w);
                if (a <= 0f) return p; Vector3 d = p - mid; float x = Vector3.Dot(d, rad), y = Vector3.Dot(d, tan); return mid + fly + (rad * (x * c0 - d.z * s0) + tan * y + new Vector3(0f, 0f, x * s0 + d.z * c0)) * size;
            };
            EfSliceAt(VbXY(VbW(at(0f, 0.4f))));
            if (glow)
            {
                float heat = 0.1f * beat + 0.5f * hot + 0.22f * hurt * (0.5f + 0.5f * beat) + 0.25f * fresh; if (heat > 0.03f) VbPuff(at(0f, 0.45f), 24f, VbGlowC.WithAlpha(Mathf.Min(0.6f, heat) * size)); return;
            }
            const int U = 6, W = 7; bool inner = Vector3.Dot(rad, VbW(mid) - pvCam) > 0f;
            for (int x = 0; x <= U; x++) for (int z = 0; z <= W; z++)
            {
                float u = -1f + 2f * x / U, w = z / (float)W, uu = Mathf.Clamp(u, -0.9f, 0.9f), ww = Mathf.Clamp(w, 0.03f, 0.93f); Vector3 n = Vector3.Cross(at(uu + 0.06f, ww) - at(uu - 0.06f, ww), at(uu, ww + 0.04f) - at(uu, ww - 0.04f)).normalized, p = VbW(at(u, w)); if (Vector3.Dot(n, p - pvCam) > 0f) n = -n;
                float ring = Mathf.Sin(w * 21f + 2.5f * u * u + sd), edge = Mathf.Max(Mathf.Abs(u), w); Rgba core = VbMid.Mix(VbDeep, 0.42f - 0.16f * ring + 0.3f * (1f - w) - 0.35f * fresh + (inner ? 0.2f : 0f)).Mix(VbHot, 0.5f * edge * edge * edge + 0.55f * hot); shmP[x, z] = EfCam(VbOver(p)); shmC[x, z] = VbInk((n + new Vector3(0f, 0f, 0.16f * ring)).normalized, VbDeep.Mix(VbMid, 0.5f * hot), core, 0.85f);
            }
            for (int x = 0; x < U; x++) for (int z = 0; z < W; z++) EfQuadCam(shmP[x, z], shmP[x + 1, z], shmP[x + 1, z + 1], shmP[x, z + 1], shmC[x, z], shmC[x + 1, z], shmC[x + 1, z + 1], shmC[x, z + 1]);
            Rgba lip = VbHot.Mix(VbPale, 0.35f + 0.5f * hot); for (int e = -1; e <= 1; e += 2) for (int z = 0; z < W; z++) VbBar(at(e, z / (float)W), at(e, (z + 1f) / W), 1.5f * size, 1.5f * size, lip.WithAlpha(0.85f), lip.WithAlpha(0.85f));
            if (hurt > 0.05f) for (int c = 0; c < 3; c++)  // the cracks shots have left in it, lit from inside
            {
                Vector2 q = new Vector2(0.3f * (VbRand(sd + c) - 0.5f), 0.42f); for (int z = 0; z < 4; z++) { float way = c * 2.1f + sd + 1.5f * (VbRand(sd * 3 + c * 7 + z) - 0.5f); Vector2 to = q + new Vector2(Mathf.Cos(way) * 0.3f, Mathf.Sin(way) * 0.17f) * hurt; to.x = Mathf.Clamp(to.x, -0.85f, 0.85f); to.y = Mathf.Clamp(to.y, 0.06f, 0.9f); float lw = (2.6f - 0.45f * z) * hurt * size; Vector3 o = rad * (inner ? -1f : 1f); VbBar(at(q.x, q.y) + o, at(to.x, to.y) + o, lw, lw * 0.8f, VbHot.Mix(VbPale, 0.4f + 0.5f * hot), VbHot.Mix(VbPale, 0.2f + 0.5f * hot)); q = to; }
            }
        }

        // --- Maelstrom: a wall of blood that whirls round them --------------------------------------------------------------------------

        static float ShmSpun(float t) => 3.4f * (t - ShellMock.Up) + 2.2f * (1f - Mathf.Exp(-3f * Mathf.Max(0f, t - ShellMock.Up)));

        void ShmMaelstrom(ShellMock s, float t, bool glow)
        {
            const float Up = ShellMock.Up, Pop = ShellMock.Pop; float R = ShellMock.R, left = s.Left(t), a = t - Pop, tight = VbS(t, Pop - 0.3f, Pop) * (a > 0f ? 0f : 1f), rise = VbS(t, Up - 0.06f, Up + 0.5f), spin = ShmSpun(t), fall = Mathf.Clamp01(a / 0.5f); EfBegin(LkHome, 14f);
            float open = Mathf.Lerp(0.34f, 1f, KnUp(Mathf.Clamp01((t - Up + 0.06f) / 0.42f))), rr = R * open * (1f - 0.13f * tight) + (a > 0f ? 96f * (1f - (1f - fall) * (1f - fall)) : 0f), high = (62f - 16f * (1f - left) + 26f * tight) * rise * (a > 0f ? 1.25f * (1f - fall * fall) : 1f);
            if (high > 1f && a < 0.5f)
            {
                Func<float, float, Vector3> at = (g, v) => { float w = g - spin - 1.1f * v, tall = high * (0.84f + 0.13f * Mathf.Sin(3f * w) + 0.1f * Mathf.Sin(7f * w + 1f) + 0.07f * Mathf.Sin(13f * w + t * 3f)), bulge = 5f * Mathf.Sin(4f * w + 6f * v) * v; foreach (var b in s.Shots) { float q = t - b.Hit; if (q < 0f || q > 0.35f) continue; float d = ShmTurn(g - b.G - 3.4f * q); bulge -= 15f * Mathf.Exp(-d * d * 42f) * Mathf.Exp(-9f * q) * Mathf.Cos(q * 24f); } return ShmV(g, rr + bulge - 15f * v * v + (a > 0f ? 30f * v * v * (1f + fall) : 0f), tall * v); };
                if (glow) for (int i = 0; i < 18; i++) VbPuff(at(i * MathX.Tau / 18f, 0.8f), 20f, VbGlowC.WithAlpha(0.1f + 0.12f * tight + 0.06f * ShmBeat(t, left)));
                else
                {
                    const int G = 72, V = 9; float thin = Mathf.Lerp(0.5f, 0.9f, left) + 0.3f * tight;
                    for (int i = 0; i <= G; i++) for (int j = 0; j <= V; j++)
                    {
                        float g = MathX.Tau * i / G, v = j / (float)V, vv = Mathf.Clamp(v, 0.04f, 0.94f), w = g - spin - 1.1f * v; Vector3 p = VbW(at(g, v)), n = Vector3.Cross(at(g + 0.04f, vv) - at(g - 0.04f, vv), at(g, vv + 0.05f) - at(g, vv - 0.05f)).normalized; if (Vector3.Dot(n, p - pvCam) > 0f) n = -n;
                        float streak = Mathf.Sin(9f * w + 13f * v + 1.6f * Mathf.Sin(5f * w)) * 0.6f + 0.4f * Mathf.Sin(21f * w + 27f * v), al = Mathf.Clamp01((0.97f - 0.5f * v * v + 0.26f * streak * v) * thin); Rgba core = VbMid.Mix(VbDeep, 0.3f - 0.24f * streak + 0.3f * (1f - v)).Mix(VbHot, 0.55f * VbS(v, 0.65f, 1f) + 0.25f * Mathf.Max(0f, streak - 0.5f));
                        shmP[i, j] = EfCam(VbOver(p)); Color ink = VbInk((n + new Vector3(0.1f, 0.1f, 0.34f) * streak).normalized, VbDeep, core, 0.95f); ink.a *= al; shmC[i, j] = ink;
                    }
                    for (int i = 0; i < G; i++)
                    {
                        float g = MathX.Tau * (i + 0.5f) / G; EfSliceAt(VbXY(VbW(at(g, 0.4f)))); bool back = Vector3.Dot(ShmV(g, 1f), pvFwd) > 0f;
                        for (int q = 0; q < V; q++) { int j = back ? V - 1 - q : q; EfQuadCam(shmP[i, j], shmP[i + 1, j], shmP[i + 1, j + 1], shmP[i, j + 1], shmC[i, j], shmC[i + 1, j], shmC[i + 1, j + 1], shmC[i, j + 1]); }
                        for (int q = 0; q < 2; q++) { int sd = (i * 2 + q); float h = MathX.Tau * VbRand(sd) + spin * (0.85f + 0.3f * VbRand(sd + 200)); Vector3 f = at(h, 1f); f.z += 3f * Mathf.Sin(t * 17f + sd); VbBall(f, (1.1f + 2.6f * VbRand(sd + 70) * VbRand(sd + 71)) * rise * (0.55f + 0.45f * left), VbHot.Mix(VbPale, 0.55f * VbRand(sd + 9))); }
                    }
                    for (int i = 0; i < 5; i++)  // thick streams winding up through it
                    {
                        float g0 = i * MathX.Tau / 5f, w = (5.2f - 1.8f * (i % 2)) * (0.45f + 0.55f * left) * rise; if (i >= 5 * (0.35f + 0.65f * left) + 0.4f) continue; Func<float, Vector3> line = u => { float g = g0 + spin * 1.15f + 1.75f * u; Vector3 p = at(g, 0.08f + 0.8f * u); return p + ShmV(g, 2.5f); };
                        VbTube(line, u => w * Mathf.Pow(Mathf.Sin(MathX.Pi * Mathf.Clamp01(0.03f + 0.94f * u)), 0.6f) * (1f + 0.16f * Mathf.Sin(u * 24f - t * 20f)), 22, 7, VbDeep, VbMid.Mix(VbHot, 0.15f));
                    }
                }
            }
            EfEnd();
            if (t > 0.3f && t < Up + 0.42f) for (int i = 0; i < 6; i++) { float g0 = i * MathX.Tau / 6f + 9f * t, k = VbS(t, 0.3f, Up) * (1f - VbS(t, Up + 0.24f, Up + 0.42f)); if (glow) { VbPuff(ShmV(g0, rr * 0.7f, 22f), 20f, VbGlowC.WithAlpha(0.2f * k)); continue; } VbTube(u => ShmV(g0 - 1.9f * u, Mathf.Lerp(14f, rr, u), 34f - 26f * u), u => 4.6f * k * (0.3f + u) * (1.05f - u * u), 14, 6, VbDeep, VbMid); }
            foreach (var b in s.Shots)  // swallowed: it goes dark and round with the current
            {
                float q = t - b.Hit; if (q < 0f || a > 0.6f) continue; float g = b.G + ShmSpun(t) - ShmSpun(b.Hit), r = a > 0f ? rr + 40f * a : rr + 2f - 3f * Mathf.Min(1f, q * 5f); Vector3 p = ShmV(g, r, (20f + 13f * Mathf.Sin(q * 2.3f + b.G) * Mathf.Min(1f, q * 2f)) * (a > 0f ? 1f - fall * 0.8f : 1f)); float live = Mathf.Exp(-q * 1.1f), k = 1f - VbS(a, 0.3f, 0.6f);
                VbFlash(b.Spot, 24f, b.Hit, glow); if (glow) { VbPuff(p, 12f, MmShotC.WithAlpha((0.2f + 0.45f * live) * k)); continue; }
                Vector3 p0 = p; VbTube(u => ShmV(g - 0.34f * u, r + 1.5f, p0.z - 3f * u), u => 4.4f * (1f - u) * k + 0.1f, 6, 6, VbDeep, VbMid); VbBall(p + ShmV(g, 2f), 5.2f * k, MmShotC.Mix(VbDeep, 0.5f * (1f - live))); VbBall(p + ShmV(g, 3.5f, 1.5f), 2.5f * k, VbPale.Mix(MmShotC, 0.5f * (1f - live)));
                if (q < 0.42f) { int sd = (int)(b.G * 97f); for (int i = 0; i < 10; i++) { float h = b.G + 1.3f * (VbRand(sd + i) - 0.5f) + 1.2f * q, v = 40f + 100f * VbRand(sd + i * 3); Vector3 d = b.Spot + ShmV(h, v * q, (70f + 110f * VbRand(sd + i * 5)) * q - 380f * q * q); if (d.z > 1f) VbBall(d, 2.6f * (1f - q * 1.6f), VbMid); } }
            }
        }
    }
}
