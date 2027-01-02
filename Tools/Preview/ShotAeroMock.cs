using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// AEROCLIP=<id>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d; aeromock.sh runs it, 3 players): the Tank Elementalist's Aeroaegis reworked (Docs/AeroaegisRework.md): `serpent` (a dragon of wind
// coils round the player), `hurricane` (a storm with the player in its eye), `today` (the game's own look); with `-ally`: cast on a teammate. MOCKUP: the cast, who is held out and which shots
// go back are the game's own rules; only what's drawn, and the caster's move, are new.
static partial class Shot {
  static bool AeroClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("AEROCLIP"); if (env == null) return false;
    var inv = System.Globalization.CultureInfo.InvariantCulture; var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1; NetPeer.PeerTimeout = 1e9;
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    bool given = q[0].EndsWith("-ally"); var s = new AeroMock { Id = q[0].Replace("-ally", ""), Given = given }; bool today = s.Id == "today"; V2 mid = new V2(700f, 450f), home = given ? mid + new V2(-118f, 62f) : mid;
    foreach (var p in g.Players.Values) { p.DevGod = true; if (p != me) p.Pos = p.Disp = new V2(150f, 820f); }
    me.Kit = Kit.Elementalist; me.Role = Role.Tank; me.Def = Defs.Get(Role.Tank); me.Weapon = Defs.WeaponOf(WeaponId.WindClash); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    me.Slots[0].Id = AbilityId.Aeroaegis; me.Slots[0].Charges = 1; me.Slots[0].Timer = 0f;
    var ally = g.Players.Values.Where(p => p != me).OrderBy(p => p.Id).First(); ally.Kit = Kit.Soldier; ally.Role = Role.Dps; ally.Def = Defs.Get(Role.Dps); ally.Weapon = Defs.Weapon(Role.Dps, Kit.Soldier, 1); ally.MaxHp = ally.Hp = 200f; var ward = given ? ally : me;
    Func<V2, Enemy> put = at => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Grunt, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; return e; };
    var guns = new[] { 0.1f, -0.62f, -2.45f, 2.75f, 1.0f }.Select((a, i) => put(mid + V2.FromAngle(a) * (212f + 9f * (i % 3)))).ToList(); var gunAt = guns.Select(e => e.Pos).ToList();
    var rush = new[] { new V2(0.45f, 128f), new V2(-1.35f, 150f), new V2(2.1f, 140f), new V2(3.35f, 165f), new V2(-0.3f, 186f) }.Select(v => put(mid + V2.FromAngle(v.X) * v.Y)).ToList();
    float zoom = float.Parse(Environment.GetEnvironmentVariable("AGZOOM") ?? "2.7", inv); int from = q.Length > 2 ? int.Parse(q[2]) : 0, to = q.Length > 3 ? int.Parse(q[3]) : Mathf.RoundToInt(AeroMock.Len * 60f), n = 0;
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(-400f, 360f, 0f); var steps = new List<string>();
    var cast = typeof(Game).GetMethod("HostAbility", inst, null, new[] { typeof(int), typeof(int), typeof(V2), typeof(bool) }, null); var fire = typeof(Game).GetMethod("SpawnBullet", inst); var rattle = typeof(ArenaApp).GetMethod("Rattle", f2);
    if (!today) { ArenaApp.AgNow = s; ArenaApp.AgBody(s.Id); } if (Environment.GetEnvironmentVariable("REDUCED") != null) set("fxReduced", true);
    var seen = new HashSet<int>(); int shots = 0; V2 cam = mid; Graphics.Card = (m, x, y, z) => { };
    for (int i = -40; i < to; i++) {
      float t = i / 60f, tc = t - AeroMock.Up; s.T = t;
      foreach (int k in g.Enemies.Keys.ToList()) if (!guns.Contains(g.Enemies[k]) && !rush.Contains(g.Enemies[k])) g.Enemies.Remove(k);
      g.State = MatchState.Fighting; me.InvulnT = 0f; if (i < 0) me.Pos = home; g.Zones.Clear(); g.Orbs.Clear(); g.Minions.Clear(); foreach (var p in g.Players.Values) if (p != me) { p.Pos = p.Disp = new V2(150f, 820f); p.Firing = false; p.FireCd = 9f; p.DashT = 0f; foreach (var sl in p.Slots) sl.Id = AbilityId.None; } ally.Pos = ally.Disp = given ? mid : new V2(150f, 820f); ally.Aim = given ? 0.1f : 0f; ally.AimAt = ally.Pos + V2.FromAngle(ally.Aim) * 200f;
      for (int k = 0; k < guns.Count; k++) { var e = guns[k]; e.Pos = gunAt[k]; e.Ang = e.Facing = (ward.Pos - e.Pos).Angle; }
      for (int k = 0; k < rush.Count; k++) { var e = rush[k]; V2 off = ward.Pos - e.Pos; if (i >= 0 && tc < AeroMock.Last + 0.2f && off.Length > 34f) e.Pos += off.Normalized() * ((92f + 9f * k) / 60f); e.Ang = e.Facing = off.Angle; }
      foreach (var e in g.Enemies.Values) { e.FireT = 99f; e.Hp = 1e6f; }
      if (i == Mathf.RoundToInt(AeroMock.Up * 60f)) { cast.Invoke(g, new object[] { me.Id, 0, ward.Pos, false }); rattle.Invoke(app, new object[] { 5f, 0.25f }); }
      for (; shots < 20 && tc > 0.02f + 0.118f * shots; shots++) { var e = guns[shots * 3 % guns.Count]; V2 d = (ward.Pos + V2.FromAngle(shots * 2.4f) * 14f - e.Pos).Normalized(); fire.Invoke(g, new object[] { Defs.SmallShot, e.Pos + d * 16f, d * 330f, 0f, 2f, 1f, 0, false, 0f }); }
      bool walk = !given && tc > 1.25f && tc < 2.25f;
      host.Poll(); g.FixedStep(1f / 60f, new PlayerInput { AimAt = me.Pos + new V2(230f, given ? -120f : 30f), Move = walk ? new V2(0.94f, 0.34f) : V2.Zero }); g.Update(1f / 60f); me.Disp = me.Pos; me.Flash = ally.Flash = 0f; if (given) ally.Pos = ally.Disp = mid;
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      foreach (var b in g.Bullets) if (b.Value.Kind == Defs.ArcaneShot && b.Value.Owner == ward.Id && seen.Add(b.Key)) { s.Hits.Add(new AeroMock.Hit { T = t, Key = b.Key, G = (b.Value.Pos - ward.Pos).Angle, At = b.Value.Pos, Dir = b.Value.Vel.Normalized(), Pos = b.Value.Pos }); rattle.Invoke(app, new object[] { 1.1f, 0.14f }); }
      s.O = ward.Pos; s.By = me.Pos; s.Coming.Clear(); s.Pressed.Clear();
      foreach (var b in g.Bullets.Values) if (b.Owner == 0) { V2 off = b.Pos - ward.Pos; if (off.Length < 170f) s.Coming.Add(new Vector2(off.Angle, off.Length - Game.AegisRadius)); }
      if (ward.AegisT > 0f) foreach (var e in g.Enemies.Values) { V2 off = e.Pos - ward.Pos; if (off.Length < Game.AegisRadius + e.Radius + 3f) s.Pressed.Add(off.Angle); }
      var away = new List<KeyValuePair<int, Bullet>>();
      foreach (var h in s.Hits) { Bullet b; if (g.Bullets.TryGetValue(h.Key, out b)) { h.Pos = b.Pos; if (!today) away.Add(new KeyValuePair<int, Bullet>(h.Key, b)); } else if (h.Gone < 0f) h.Gone = t; }
      foreach (var b in away) g.Bullets.Remove(b.Key); if (!today) foreach (var fx in g.Effects.Where(x => x.Kind == FxKind.Ring).ToList()) g.Effects.Remove(fx);  // (drawn here instead)
      cam += ((given ? (mid + home) * 0.5f + new V2(24f, 0f) : ward.Pos) - cam) * 0.06f;
      set("camZoom", zoom); set("camFocus", cam + new V2(0f, -18f)); set("tdLean", V2.Zero); set("aimLine", false); set("trauma", 0f);
      if (i == 0) Graphics.Card = null;
      if (i >= from && i >= 0 && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(Environment.GetEnvironmentVariable("AGLABEL") == "1" ? t.ToString("0.00", inv) : ""); }
      else { Graphics.Card = (m, x, y, z) => { }; frame(); if (i >= 0) Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear(); foreach (var b in away) g.Bullets[b.Key] = b.Value;
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames, {1} shots back", n, s.Hits.Count); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    /// What both looks go by, each frame.
    public sealed class AeroMock
    {
        public const float Up = 0.35f, Last = 3f, Len = 4.35f;  // s: the cast, how long it stands, the clip
        public sealed class Hit { public float T, G, Gone = -1f; public int Key; public V2 At, Pos, Dir; }
        public string Id;
        public bool Given;                // cast on a teammate
        public float T;
        public V2 O, By;                  // who it's round; the caster
        public readonly List<Hit> Hits = new List<Hit>();
        public readonly List<Vector2> Coming = new List<Vector2>();  // shots on their way: bearing, px still to go
        public readonly List<float> Pressed = new List<float>();     // bearings of the enemies against it
    }

    public partial class ArenaApp
    {
        public static AeroMock AgNow;
        static readonly Rgba AgInkDeep = new Rgba(0.02f, 0.13f, 0.24f), AgJade = new Rgba(0.04f, 0.33f, 0.42f), AgTeal = new Rgba(0.34f, 0.84f, 0.86f), AgBelly = new Rgba(0.86f, 0.98f, 0.95f), AgHorn = new Rgba(0.97f, 0.95f, 0.82f), AgEye = new Rgba(1f, 0.86f, 0.35f),
            AgSlate = new Rgba(0.3f, 0.39f, 0.49f), AgCloud = new Rgba(0.72f, 0.82f, 0.88f), AgSun = new Rgba(0.97f, 0.99f, 1f);

        /// The caster's move: serpent: scooped up off the floor and sent winding round and up; hurricane: one arm stirring the sky, then both hauled down and thrown open.
        public static void AgBody(string id)
        {
            CmCasts[AbilityId.Aeroaegis] = id == "serpent"
                ? new CmSpell(CmEl.Wind, "h 0 12 10 24,.07 15 12 7,.14 15 12 7,.24 20 16 30,.36 8 20 54,.56 2 19 60,.9 4 20 56|l 0 12 -10 24,.07 15 -9 7,.14 15 -9 7,.24 18 -18 24,.36 6 -22 46,.56 2 -19 58,.9 4 -20 54|F 0 2,.14 2,.24 0,.9 0"
                    + "|y 0 0,.1 -30,.46 360|c 0 3,.07 11,.14 11,.3 3,.5 -2,.9 0|n 0 10,.07 42,.14 42,.3 6,.5 -14,.9 -8|g .07 -14,.4 24,.9 16|u .24 0,.4 7,.54 0|R .1 5 9,.5 -4 8|L .1 -5 -9,.5 5 -8|Q 0 .3,.07 1,.7 1,.95 0")
                : new CmSpell(CmEl.Wind, "h 0 8 12 40,.06 12 8 60,.12 2 20 61,.18 -6 10 61,.24 12 8 60,.32 16 12 26,.4 4 31 27,.8 4 30 28|l 0 10 -14 24,.12 8 -18 22,.24 8 -12 58,.32 16 -12 26,.4 4 -31 27,.8 4 -30 28|F 0 0,.24 0,.34 2,.8 2"
                    + "|w 0 0,.12 22,.24 -14,.34 0|c 0 1,.12 -1,.24 -2,.34 10,.8 7|n 0 -4,.24 -14,.34 26,.8 12|g .1 26,.24 22,.36 -6,.8 6|u .12 0,.22 6,.31 0|R .3 -7 9|L .3 7 -9|Q 0 .4,.06 1,.62 1,.85 0");
        }

        static Vector3 AgV(float g, float r, float z = 0f) => new Vector3(Mathf.Cos(g) * r, Mathf.Sin(g) * r, z);
        static float AgTurn(float g) => Mathf.Repeat(g + MathX.Pi, MathX.Tau) - MathX.Pi;
        static float AgS(float t, float a, float b) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }
        static float AgOut(float u) { u = 1f - Mathf.Clamp01(u); return 1f - u * u * u; }
        static float AgR(int i) => WgHash(i * 3 + 1);
        /// 1 on the side away from the camera, -1 on the near one.
        float AgBack(float g) => (Mathf.Cos(g) * pvFwd.x + Mathf.Sin(g) * pvFwd.y) / Mathf.Max(0.1f, Mathf.Sqrt(pvFwd.x * pvFwd.x + pvFwd.y * pvFwd.y));
        static Vector3 AgW(Vector3 p) => new Vector3(AgNow.O.X + p.x, AgNow.O.Y + p.y, Mathf.Max(0.6f, p.z));
        static V2 AgXY(Vector3 w) => new V2(w.x, w.y);
        void AgPuff(Vector3 p, float r, Rgba c) { Vector3 w = AgW(p); EfPuff(AgXY(w), w.z, r, c); }

        void AgStreak(Func<float, Vector3> at, int n, float w, float peak, Func<float, Rgba> ink) => WgStreak(v => AgW(at(v)), n, w, peak, ink);
        void AgWind(Func<float, Vector3> at, int n, float w, float peak, Rgba c, float a) => WgWind(v => AgW(at(v)), n, w, peak, c, a);

        Color AgLit(Rgba c, Vector3 n, float wet)
        {
            if (pvGlowNow) return EfInk(c);
            Vector3 l = EfToLight.normalized, v = pvFwd * -1f; float w = Mathf.Max(0f, Vector3.Dot(n, l)), sp = Mathf.Pow(Mathf.Max(0f, Vector3.Dot(n, (l + v).normalized)), 14f), rim = Mathf.Pow(1f - Mathf.Clamp01(Vector3.Dot(n, v)), 2.5f);
            return EfInk(EfShade(c, 0.5f + 0.62f * w).Mix(AgTeal, 0.45f * rim).Mix(AgSun, Mathf.Clamp01(wet * sp)).WithAlpha(c.A));
        }

        const int AgMost = 240;
        static readonly Vector3[] agP = new Vector3[AgMost], agX = new Vector3[AgMost], agY = new Vector3[AgMost]; static readonly float[] agRad = new float[AgMost], agKey = new float[AgMost]; static readonly int[] agOrder = new int[AgMost];

        /// A solid tube along `at` (0 to 1, round who it protects), `ink` its colour there on a face that way.
        void AgTube(Func<float, Vector3> at, Func<float, float> rad, int n, int sides, Func<float, int, Vector3, Rgba> ink, float wet = 0.7f)
        {
            for (int i = 0; i <= n; i++) { float u = i / (float)n; agP[i] = at(u) + new Vector3(AgNow.O.X, AgNow.O.Y, 0f); agRad[i] = Mathf.Max(0.05f, rad(u)); }
            Vector3 was = Vector3.zero;
            for (int i = 0; i <= n; i++)
            {
                Vector3 d = agP[Mathf.Min(n, i + 1)] - agP[Mathf.Max(0, i - 1)]; d = d.sqrMagnitude < 1e-6f ? Vector3.forward : d.normalized;
                Vector3 q = i == 0 ? Vector3.Cross(d, Mathf.Abs(d.z) > 0.9f ? Vector3.right : Vector3.forward) : was - d * Vector3.Dot(was, d); if (q.sqrMagnitude < 1e-6f) q = Vector3.Cross(d, new Vector3(0f, 1f, 0.1f));
                agX[i] = was = q.normalized; agY[i] = Vector3.Cross(d, agX[i]);
            }
            for (int i = 0; i < n; i++) { agOrder[i] = i; agKey[i] = -Vector3.Dot((agP[i] + agP[i + 1]) * 0.5f, pvFwd); }
            Array.Sort(agKey, agOrder, 0, n); var unit = UnitCircle(sides);
            for (int o = 0; o < n; o++)
            {
                int i = agOrder[o]; float r0 = agRad[i], r1 = agRad[i + 1]; if (agP[i].z < -r0 && agP[i + 1].z < -r1) continue;
                Vector3 p0 = agP[i], p1 = agP[i + 1], m = (p0 + p1) * 0.5f, go = p1 - p0, lean = go.normalized * ((r0 - r1) / Mathf.Max(0.5f, go.magnitude)); EfSliceAt(AgXY(m)); float u0 = i / (float)n, u1 = (i + 1f) / n;
                for (int j = 0; j < sides; j++)
                {
                    V2 g0 = unit[j], g1 = unit[j + 1]; Vector3 a0 = agX[i] * g0.X + agY[i] * g0.Y, a1 = agX[i] * g1.X + agY[i] * g1.Y, b0 = agX[i + 1] * g0.X + agY[i + 1] * g0.Y, b1 = agX[i + 1] * g1.X + agY[i + 1] * g1.Y;
                    if (Vector3.Dot(a0 + a1 + b0 + b1 + lean * 4f, m - pvCam) > 0f) continue;
                    Vector3 n0 = (a0 + lean).normalized, n1 = (a1 + lean).normalized, n2 = (b1 + lean).normalized, n3 = (b0 + lean).normalized;
                    EfQuadCam(EfCam(VbOver(p0 + a0 * r0)), EfCam(VbOver(p0 + a1 * r0)), EfCam(VbOver(p1 + b1 * r1)), EfCam(VbOver(p1 + b0 * r1)), AgLit(ink(u0, j, n0), n0, wet), AgLit(ink(u0, j + 1, n1), n1, wet), AgLit(ink(u1, j + 1, n2), n2, wet), AgLit(ink(u1, j, n3), n3, wet));
                }
            }
        }

        // --- Both: drawn by the hooks aeromock.sh puts in -------------------------------------------------------------------------------

        void AgDraw(bool glow)
        {
            var s = AgNow; if (s == null) return; float tc = s.T - AeroMock.Up; if (tc < -0.15f) return;
            WgFrame(s.O, 0f); wgT = s.T; EfBegin(s.O, 14f);
            if (s.Id == "serpent") AgSerpent(s, tc, glow); else AgHurricane(s, tc, glow);
            EfEnd();
            foreach (var h in s.Hits) AgShot(s, h, glow);
        }

        /// On the floor: how far it reaches (its real size from the cast on) and how long it has left.
        void AgFloor()
        {
            var s = AgNow; if (s == null) return; float tc = s.T - AeroMock.Up, k = AgS(tc, 0f, 0.14f) * (1f - AgS(tc, AeroMock.Last - 0.02f, AeroMock.Last + 0.25f)), R = Game.AegisRadius; V2 o = s.O; if (k <= 0.01f) return; bool storm = s.Id != "serpent";
            Circle(o, R + 2f, (storm ? AgCloud : AgTeal).WithAlpha(0.1f * k), 48); Arc(o, R + 3f, 20f, new Rgba(0.02f, 0.04f, 0.07f, 0.34f * k), 56);
            for (int i = 0; i < 12; i++)  // the floor swept round
            {
                float g = i * 2.4f + s.T * (2.2f + AgR(i)), r = R * (storm ? 0.42f + 0.5f * AgR(i + 20) : 0.3f + 0.55f * AgR(i + 20)); Arc(o, r, 1.6f + 1.6f * AgR(i + 7), (storm ? AgCloud : GalePale).WithAlpha(0.26f * k), 10, g, 0.5f + 0.9f * AgR(i + 3));
            }
            Arc(o, R + 1f, 2.4f, GalePale.WithAlpha(0.75f * k), 56);
            IndRing(o, R + 15f, 1.4f, GalePale.WithAlpha(0.12f * k), 1.5f, GalePale.WithAlpha(0.6f * k), Mathf.Clamp01(1f - tc / AeroMock.Last), 64);
        }

        /// A shot sent back: the crack of air where it was met, and the shot itself, wound up in wind, flying home.
        void AgShot(AeroMock s, AeroMock.Hit h, bool glow)
        {
            float a = s.T - h.T; V2 d = h.Dir, x = d.Orthogonal(); Vector3 dir = new Vector3(d.X, d.Y, 0f), side = new Vector3(x.X, x.Y, 0f); const float Z = 21f;
            if (a < 0.34f)  // met
            {
                Vector3 c = new Vector3(h.At.X, h.At.Y, Z); float u = a / 0.34f, o = AgOut(u), al = 1f - u; EfBegin(h.At, Z);
                if (glow) { EfPuff(h.At, Z, 12f + 24f * o, AgTeal.WithAlpha(0.6f * al * al)); }
                else
                {
                    if (a < 0.07f) EfPuff(h.At, Z, 13f, AgSun.WithAlpha(0.95f * (1f - a / 0.09f)));
                    for (int i = 0; i < 2; i++) { float r = (13f + 11f * i) * (0.35f + 0.75f * o), go = (6f + 20f * i) * o; WgStreak(v => c + dir * go + side * (Mathf.Cos(v * MathX.Tau) * r) + new Vector3(0f, 0f, Mathf.Sin(v * MathX.Tau) * r * 0.9f), 26, 4.6f * al, 0.5f, v => GaleWhite.WithAlpha(0.95f * al)); }
                    for (int i = 0; i < 9; i++) { float g = (i / 8f - 0.5f) * 2.3f, l = (30f + 26f * AgR(i + h.Key)) * o; Vector3 w = dir * Mathf.Cos(g) + side * Mathf.Sin(g) + new Vector3(0f, 0f, 0.7f * (AgR(i * 5 + h.Key) - 0.35f)); EfBar(c + w * (l * 0.45f), c + w * l, 3.2f * al, 0.3f, GaleWhite.WithAlpha(0.95f * al), GaleMid.WithAlpha(0f)); }
                }
                EfEnd();
            }
            float fade = h.Gone < 0f ? 1f : 1f - (s.T - h.Gone) / 0.16f; if (fade <= 0f || a < 0.01f) return;
            Vector3 p = new Vector3(h.Pos.X, h.Pos.Y, Z); float len = Mathf.Min(74f, 520f * a), t = s.T; EfBegin(h.Pos, Z);
            if (glow) { EfPuff(h.Pos, Z, 17f, AgTeal.WithAlpha(0.55f * fade)); EfPuff(h.Pos - d * 14f, Z, 11f, GaleMid.WithAlpha(0.35f * fade)); }
            else
            {
                WgStreak(v => p - dir * (len * (1f - v) - 7f * v), 12, 9f * fade, 0.86f, v => GaleMid.WithAlpha(0.55f * v * fade)); WgStreak(v => p - dir * (len * 0.8f * (1f - v) - 9f * v), 12, 4.6f * fade, 0.88f, v => GaleWhite.WithAlpha((0.2f + 0.8f * v) * fade));
                for (int i = 0; i < 3; i++) { float off = i * MathX.Tau / 3f + t * 34f; WgStreak(v => { float g = off - (1f - v) * 7f, r = 3f + 7.5f * Mathf.Sin(MathX.Pi * Mathf.Clamp01(0.12f + 0.8f * v)); return p - dir * (len * 0.9f * (1f - v)) + side * (Mathf.Cos(g) * r) + new Vector3(0f, 0f, Mathf.Sin(g) * r); }, 22, 2.8f * fade, 0.8f, v => GalePale.WithAlpha(0.85f * v * fade)); }
            }
            EfEnd();
        }

        // --- Sky Serpent: a dragon of wind, coiled round them ------------------------------------------------------------------------------

        const float AgLong = 11.2f, AgIn = 6.3f, AgThick = 10.5f;  // rad: its length along the ring (1.8 laps), the way it comes in by; px: how thick it is
        float agQ, agOutQ, agClock = -9f, agJaw; Vector3 agReach, agLook = new Vector3(1f, 0f, 0f);

        static float AgHead(float tc) { float k = 18.6f * (1f - Mathf.Exp(-7.5f * Mathf.Max(0f, tc + 0.05f))) + 1.35f * tc, x = Mathf.Max(0f, tc - AeroMock.Last); return k + 62f * x * x; }

        /// The dragon's spine at `q` (rad along its way): up out of the floor, round and round them, then off into the sky.
        Vector3 AgSpine(AeroMock s, float q)
        {
            float u = 1f - (agQ - q) / AgLong, g = q - 1.1f, lap = AgS(u, 0.26f, 0.8f), head = AgS(u, 0.86f, 1f), R = Game.AegisRadius, back = AgBack(g), r = R - 3f - 4f * lap + 2.2f * Mathf.Sin(3f * g - 5f * s.T), z = 10f + lap * (24f + 7f * back) + 2.2f * Mathf.Sin(2f * g + 4f * s.T) + head * (19f + 5f * back);
            foreach (var h in s.Hits) { float a = s.T - h.T; if (a < 0f || a > 0.34f) continue; float d = AgTurn(g - h.G); r += 19f * Mathf.Exp(-d * d * 8f) * Mathf.Sin(MathX.Pi * Mathf.Sqrt(a / 0.34f)) * (1f - head); }
            Vector3 p = AgV(g, r, z) + agReach * head; float x = Mathf.Clamp01(q / AgIn);
            if (x < 1f)
            {
                Vector3 from;
                if (!s.Given) from = AgV(g, Mathf.Lerp(20f, R, x), -22f + 128f * Mathf.Sin(MathX.Pi * Mathf.Pow(x, 0.8f)));
                else { V2 f = s.By - s.O; float ge = AgIn - 1.1f; Vector3 a = new Vector3(f.X + 16f, f.Y - 6f, -24f), d = AgV(ge, R - 3f, 12f), b = a + new Vector3(-30f, 10f, 190f), c = d + AgV(ge - MathX.Pi * 0.5f, 120f, 110f); float y = 1f - x; from = a * (y * y * y) + b * (3f * y * y * x) + c * (3f * y * x * x) + d * (x * x * x); }
                p = Vector3.Lerp(from, p, AgS(x, 0.62f, 1f));
            }
            float e = q - agOutQ; if (agOutQ > 0f && e > 0f) { float w = AgS(e, 0f, 9f); p.x *= 1f - 0.45f * w; p.y *= 1f - 0.45f * w; p.z += 7f * Mathf.Pow(e, 1.45f); }
            return p;
        }

        void AgSerpent(AeroMock s, float tc, bool glow)
        {
            float t = s.T; agQ = AgHead(tc); agOutQ = tc >= AeroMock.Last ? AgHead(AeroMock.Last) : -1f; if (agQ <= 0.05f) return;
            float gh = agQ - 1.1f; Vector3 hs = AgSpine(s, agQ), dir = (hs - AgSpine(s, agQ - 0.12f)).normalized;
            if (agClock != t)  // its head: after the shots that come its way
            {
                float dt = Mathf.Clamp(t - agClock, 0f, 0.05f); agClock = t; Vector3 reach = Vector3.zero, look = (dir * 0.75f + AgV(gh, 0.8f, -0.12f)).normalized; float jaw = 0.25f + 0.1f * Mathf.Sin(t * 3f), near = 99f;
                foreach (var c in s.Coming) { float d = AgTurn(c.x - gh); if (d < -0.5f || d > 1.5f || c.y > 90f || c.y > near) continue; near = c.y; float k = 1f - Mathf.Clamp01(c.y / 90f); look = AgV(c.x, 1f, -0.25f).normalized; reach = (AgV(c.x, Game.AegisRadius + 8f, 30f) - hs) * (0.62f * k); jaw = 0.4f + 0.8f * k; }
                foreach (var h in s.Hits) { float d = AgTurn(h.G - gh), a = t - h.T; if (d < -0.5f || d > 1.5f || a > 0.16f) continue; look = AgV(h.G, 1f, -0.1f).normalized; jaw = 0.1f; reach = (AgV(h.G, Game.AegisRadius + 16f, 26f) - hs) * 0.5f; }
                if (tc < 0.45f) { look = dir; jaw = 1.1f * AgS(tc, 0.05f, 0.2f); reach = Vector3.zero; } if (tc > AeroMock.Last - 0.35f && tc < AeroMock.Last) { jaw = 1.3f; look = (AgV(gh, 0.5f, 1f)).normalized; } if (tc >= AeroMock.Last) { look = dir; jaw = 0.9f; }
                agReach += (reach - agReach) * (1f - Mathf.Exp(-22f * dt)); agLook = (agLook + (look - agLook) * (1f - Mathf.Exp(-(tc < 0.45f || tc >= AeroMock.Last ? 60f : 15f) * dt))).normalized; agJaw += (jaw - agJaw) * (1f - Mathf.Exp(-26f * dt));
            }
            float q0 = agQ - AgLong, gone = 1f - AgS(tc, AeroMock.Last + 0.5f, AeroMock.Last + 0.95f); if (gone <= 0.01f) return;
            Func<float, Vector3> at = u => AgSpine(s, Mathf.Max(0f, q0 + AgLong * u)); Func<float, float> rad = u => AgThick * Mathf.Pow(Mathf.Clamp01(0.03f + u * 1.9f), 0.72f) * (1f - 0.2f * AgS(u, 0.84f, 0.95f)) * (q0 + AgLong * u < 0f ? 0.02f : 1f);
            if (glow)
            {
                for (int i = 2; i < 15; i++) { Vector3 p = at(i / 15f); if (p.z > 3f) AgPuff(p, 20f, AgTeal.WithAlpha(0.06f * gone)); } Vector3 hp = at(1f); AgPuff(hp + agLook * 14f, 26f, AgTeal.WithAlpha((0.2f + 0.2f * agJaw) * gone));
                foreach (float g in s.Pressed) AgPuff(AgV(g, Game.AegisRadius, 20f), 20f, AgTeal.WithAlpha(0.3f)); if (tc < 0.5f) AgPuff(AgV(0f, 0f, 30f), 90f, AgTeal.WithAlpha(0.4f * Mathf.Sin(MathX.Pi * Mathf.Clamp01(tc / 0.5f)))); return;
            }
            AgTube(at, rad, 190, 11, (u, j, n) =>
            {
                float scale = ((int)(u * 190f) / 2 + j) % 2 == 0 ? 1f : 0f, belly = AgS(-n.z, -0.2f, 0.45f), flow = 0.5f + 0.5f * Mathf.Sin(u * 60f - t * 16f); return AgJade.Mix(AgInkDeep, 0.7f * scale).Mix(AgTeal, 0.06f + 0.42f * flow * (1f - scale)).Mix(AgBelly, 0.6f * belly).WithAlpha((0.25f + 0.73f * AgS(u, 0.04f, 0.34f)) * gone);
            }, 0.8f);
            for (int i = 0; i < 44; i++)  // the mane down its back, blown along it
            {
                float u = 0.1f + 0.87f * i / 43f, w = rad(u); Vector3 p = at(u), go = (at(Mathf.Min(1f, u + 0.01f)) - at(u - 0.01f)).normalized, o = new Vector3(p.x, p.y, 0f).normalized, up = (new Vector3(0f, 0f, 1f) + o * 0.3f).normalized; if (p.z < 2f) continue; float tall = (11f + 9f * AgR(i) + 9f * AgS(u, 0.75f, 1f)) * (0.5f + 0.5f * u), ph = i * 1.7f;
                AgStreak(v => p + up * (w * 0.72f + tall * Mathf.Sin(v * 1.9f)) - go * (w * 2.9f * v * v + 4f * v) + o * (2.6f * Mathf.Sin(v * 4f - t * 11f + ph) * v), 7, 8.5f * (0.55f + 0.45f * u), 0.25f, v => AgBelly.Mix(AgTeal, 0.3f + 0.6f * v).WithAlpha((0.95f - 0.6f * v) * (0.55f + 0.45f * AgS(AgBack(Mathf.Atan2(o.y, o.x)), -0.6f, 0.2f)) * gone));
            }
            for (int i = 0; i < 4; i++)  // threads of wind running up its length
            {
                float off = i * MathX.Tau / 4f; AgStreak(v => { float u = 0.06f + 0.86f * v, g = u * 30f - t * 10f + off, w = rad(u) * 1.42f + 1.5f; Vector3 p = at(u), o = new Vector3(p.x, p.y, 0f).normalized; return p + o * (Mathf.Cos(g) * w) + new Vector3(0f, 0f, Mathf.Sin(g) * w); }, 120, 2.6f, 0.6f, v => GaleWhite.WithAlpha((0.34f + 0.4f * Mathf.Max(0f, Mathf.Sin(v * 21f - t * 13f + off))) * gone));
            }
            AgDragonHead(s, at(1f), dir, gone);
            for (int i = 0; i < 7; i++)  // its tail is only wind
            {
                float off = i * 2.4f, q = Mathf.Max(0f, q0 + 0.9f); AgWind(v => { float z = q - 1.9f * (1f - v); if (q0 < AgIn && !s.Given && z < 0f) z = 0f; Vector3 p = AgSpine(s, Mathf.Max(0f, z)); return p + new Vector3(Mathf.Cos(off + v * 3f) * 7f * (1f - 0.6f * v), Mathf.Sin(off + v * 3f) * 7f * (1f - 0.6f * v), 5f * Mathf.Sin(off * 2f + v * 4f)); }, 16, 3.4f, 0.8f, i % 2 == 0 ? GaleMid : GalePale, 0.75f * gone);
            }
            AgContact(s, t);
            if (tc < 0.5f) { float u = tc / 0.5f; V2 f = s.Given ? s.By - s.O : V2.Zero; EfWave(s.O + f, 22f + 70f * AgOut(u), 20f * (1f - u) + 1f, GaleWhite.WithAlpha(0.7f * (1f - u)), 44); WgDust(new Vector3(f.X, f.Y, 0f), 70f, Mathf.Max(0f, tc), 11, 14, 0.42f); if (s.Given) EfWave(s.O, Game.AegisRadius * AgOut((tc - 0.14f) / 0.25f), 16f, GaleWhite.WithAlpha(0.6f * (1f - u))); }
            float end = tc - AeroMock.Last; if (end > 0f && end < 0.5f) { float u = end / 0.5f; EfWave(s.O, Game.AegisRadius + 46f * AgOut(u), 24f * (1f - u) + 1f, GaleWhite.WithAlpha(0.75f * (1f - u)), 48); WgDust(Vector3.zero, 96f, end, 47, 14, 0.4f); for (int i = 0; i < 9; i++) { float g = i * MathX.Tau / 9f + end * 9f; int k = i; AgWind(v => AgV(g + 1.6f * v, Mathf.Lerp(54f, 30f, v), 10f + 190f * AgOut(u) * v * (0.5f + 0.5f * AgR(k))), 16, 5f, 0.7f, i % 2 == 0 ? GaleMid : GalePale, Mathf.Sin(MathX.Pi * u)); } }
        }

        void AgDragonHead(AeroMock s, Vector3 h, Vector3 dir, float al)
        {
            if (h.z < -4f) return; float t = s.T; const float K = 1.16f; Vector3 d = agLook, lat = Vector3.Cross(new Vector3(0f, 0f, 1f), d); lat = lat.sqrMagnitude < 0.01f ? new Vector3(0f, 1f, 0f) : lat.normalized; Vector3 up = Vector3.Cross(d, lat).normalized, root = h - d * 3f;
            float hi = 24f * agJaw * Mathf.Deg2Rad, lo = -40f * agJaw * Mathf.Deg2Rad; Vector3 dU = d * Mathf.Cos(hi) + up * Mathf.Sin(hi), nU = up * Mathf.Cos(hi) - d * Mathf.Sin(hi), dL = d * Mathf.Cos(lo) + up * Mathf.Sin(lo), nL = up * Mathf.Cos(lo) - d * Mathf.Sin(lo); Vector3 o = new Vector3(AgNow.O.X, AgNow.O.Y, 0f);
            for (int i = 0; i < 17; i++)  // the mane round its neck
            {
                float g = -0.5f + 4.1f * i / 16f, len = 20f + 12f * AgR(i + 50); Vector3 w = lat * Mathf.Cos(g) + up * Mathf.Sin(g); int k = i; WgStreak(v => o + root - d * 5f - Vector3.Lerp(d, dir, 0.25f + 0.75f * v).normalized * (len * v) + w * (8f * K + 7f * Mathf.Sin(v * 2.4f) + 3f * v * Mathf.Sin(t * 9f + k * 2f - v * 4f)) + new Vector3(0f, 0f, 5f * v), 9, 7f, 0.22f, v => AgBelly.Mix(AgTeal, 0.25f + 0.65f * v).WithAlpha((0.95f - 0.6f * v) * al));
            }
            Func<float, int, Vector3, Rgba> skin = (u, j, n) => AgJade.Mix(AgTeal, 0.1f + 0.3f * ((j + (int)(u * 9f)) % 2)).Mix(AgBelly, 0.8f * AgS(-Vector3.Dot(n, up), 0f, 0.6f) + 0.35f * AgS(u, 0.75f, 1f)).WithAlpha(al), jawInk = (u, j, n) => AgTeal.Mix(AgBelly, 0.75f).WithAlpha(al);
            AgTube(u => root + dL * (25f * K * u) - up * (4.4f * K * (1f - u)), u => K * (6.6f - 3.6f * u * u), 8, 9, jawInk);
            if (agJaw > 0.3f) AgTube(u => root + d * (19f * K * u) - up * (1f + 2f * u), u => K * (4.4f - 3f * u), 5, 7, (u, j, n) => AgInkDeep.Mix(new Rgba(0.6f, 1f, 1f), 0.25f * u).WithAlpha(al));
            for (int i = 0; i < 3; i++) for (int e = -1; e <= 1; e += 2) { Vector3 p = o + root + dL * (K * (10f + 5.5f * i)) + lat * (e * K * (4.9f - 0.8f * i)) + nL * (K * 2.2f); if (agJaw > 0.2f) EfCrystal(p, p + nL * (4.6f * K), 1.3f, AgHorn, AgSun, 0.3f, 1f, 0.4f, 4); }
            Func<float, float> skull = u => K * (u < 0.35f ? Mathf.Lerp(8.6f, 9.6f, u / 0.35f) : u < 0.62f ? Mathf.Lerp(9.6f, 6.2f, AgS(u, 0.35f, 0.62f)) : u < 0.9f ? Mathf.Lerp(6.2f, 6.6f, AgS(u, 0.62f, 0.85f)) : Mathf.Lerp(6.6f, 3f, (u - 0.9f) / 0.1f));
            AgTube(u => root + dU * (31f * K * u) + nU * (K * (3.2f - 3f * AgS(u, 0.25f, 0.6f) + 1.4f * AgS(u, 0.75f, 0.95f))), skull, 15, 11, skin);
            for (int i = 0; i < 4; i++) for (int e = -1; e <= 1; e += 2) { Vector3 p = o + root + dU * (K * (12f + 5f * i)) + lat * (e * K * 5.2f) - nU * (K * 3f); if (agJaw > 0.2f) EfCrystal(p, p - nU * (K * (i == 3 ? 8f : 5f)), i == 3 ? 1.8f : 1.3f, AgHorn, AgSun, 0.3f, 1f, 0.4f, 4); }
            for (int e = -1; e <= 1; e += 2)
            {
                float f = e; Vector3 hb = root + dU * (4f * K) + nU * (9f * K) + lat * (f * 5f * K);
                Func<float, Vector3> horn = u => hb - dU * (29f * K * u) + nU * (K * (15f * u - 6f * u * u)) + lat * (f * K * (9f * u + 4f * Mathf.Sin(u * 3f))); Func<float, int, Vector3, Rgba> ivory = (u, j, n) => AgHorn.Mix(AgTeal, 0.35f * (1f - u)).WithAlpha(al);
                AgTube(horn, u => K * (3.3f * (1f - 0.85f * u)), 9, 7, ivory); Vector3 tb = horn(0.42f); AgTube(u => tb + (nU * 11f - dU * 5f + lat * (f * 3f)) * (K * u), u => K * 1.9f * (1f - 0.9f * u), 4, 6, ivory);
                Vector3 ear = o + root + dU * (1f * K) + lat * (f * 9f * K) + nU * (3f * K); WgStreak(v => ear + lat * (f * 15f * K * Mathf.Sin(v * 1.7f)) - dU * (19f * K * v) + nU * (4f * v), 8, 11f, 0.35f, v => AgTeal.Mix(AgBelly, v).WithAlpha(0.95f * al));
                Vector3 nose = o + root + dU * (28f * K) + lat * (f * 4f * K); WgStreak(v => nose + lat * (f * (20f * Mathf.Sin(v * 2f) + 4f * Mathf.Sin(t * 7f - v * 6f) * v)) - dU * (46f * v * v - 7f * v) + nU * (8f * Mathf.Sin(v * 3f) + 5f * Mathf.Sin(t * 6f + f - v * 5f) * v), 16, 3.6f, 0.2f, v => AgSun.Mix(AgTeal, 0.5f * v).WithAlpha(0.98f * al));
                if (Vector3.Dot(lat * f + nU * 0.9f, pvFwd) > 0.1f) continue; Vector3 eye = o + root + dU * (13.5f * K) + nU * (7.3f * K) + lat * (f * 6.4f * K); EfBall(AgXY(eye), eye.z, 3.5f * K, AgInkDeep.WithAlpha(al), 9); EfBall(AgXY(eye), eye.z + 0.5f, 2.7f * K, AgEye.WithAlpha(al), 9);
                EfBar(eye - dU * 5f + nU * 3.4f, eye + dU * 5.5f + nU * 1.2f, 3.4f, 1.2f, AgBelly.WithAlpha(al), AgBelly.WithAlpha(al));
            }
        }

        /// An enemy against it: the air piles up between them.
        void AgContact(AeroMock s, float t)
        {
            int n = 0; foreach (float g in s.Pressed)
            {
                int k = n++; for (int i = 0; i < 4; i++) { float z = 8f + 9f * i, r = Game.AegisRadius + 5f + 1.5f * Mathf.Sin(t * 30f + i * 2f + k), w = 0.34f - 0.04f * i, run = Mathf.Repeat(t * 3f + i * 0.27f, 1f); WgStreak(v => AgW(AgV(g + w * (2f * v - 1f), r + 5f * Mathf.Sin(MathX.Pi * v), z)), 12, 4.4f, 0.2f + 0.6f * run, v => GaleWhite.WithAlpha(0.8f)); }
                for (int i = 0; i < 3; i++) { float u = Mathf.Repeat(t * 2.3f + i / 3f + k * 0.2f, 1f), h = g + (i - 1) * 0.3f; AgPuff(AgV(h, Game.AegisRadius + 8f + 20f * u, 3f + 9f * u), 4f + 7f * u, WgGrit.WithAlpha(0.4f * (1f - u))); }
            }
        }

        // --- Hurricane: a storm's wall of cloud, them in its eye ------------------------------------------------------------------------------

        const int AgG = 84, AgN = 10; readonly Vector3[,] agSkin = new Vector3[AgG + 1, AgN + 1]; readonly Color[,] agTint = new Color[AgG + 1, AgN + 1]; float agOpen, agTall, agFoot, agSpin;

        static float AgLump(float w, float v) => 0.5f * Mathf.Sin(5f * w + 4f * v) + 0.3f * Mathf.Sin(9f * w - 5f * v + 1.3f) + 0.22f * Mathf.Sin(15f * w + 9f * v + 4f);

        /// A spot of the wall: bearing, and 0 its foot to 1 its top; lower toward the camera, so they show.
        Vector3 AgWall(AeroMock s, float g, float v)
        {
            float w = g - agSpin - 1.3f * v, back = AgBack(g), tall = agTall * (0.62f + 0.38f * AgS(back, -0.7f, 0.8f)) * (1f + 0.07f * Mathf.Sin(3f * w)), r = (Game.AegisRadius - 1f) * agOpen + (26f * v * v + 4.5f * AgLump(w, v) * (0.4f + v)) * (0.3f + 0.7f * agOpen);
            foreach (var h in s.Hits) { float a = s.T - h.T; if (a < 0f || a > 0.4f) continue; float d = AgTurn(g - h.G - 2f * a); r += 19f * Mathf.Exp(-d * d * 11f) * Mathf.Exp(-6f * a) * Mathf.Sin(a * 17f - 0.9f); }
            return AgV(g, r, agFoot + tall * v);
        }

        void AgHurricane(AeroMock s, float tc, bool glow)
        {
            float t = s.T, end = tc - AeroMock.Last, e = Mathf.Max(0f, end), touch = AgOut((tc + 0.12f) / 0.15f), wide = AgOut((tc - 0.03f) / 0.26f), al = AgS(tc, -0.12f, 0.02f) * (1f - AgS(end, 0.3f, 0.75f)), pull = AgS(end, -0.18f, 0.22f); if (al <= 0.01f && end > 1f) return;
            agSpin = 2.6f * tc + 3.4f * (1f - Mathf.Exp(-5f * Mathf.Max(0f, tc))) + 9f * e * e + 2.4f * AgS(end, -0.3f, 0.4f); agOpen = Mathf.Lerp(0.13f, 1f, wide) * (1f - 0.62f * pull); agTall = Mathf.Lerp(250f, 66f, AgS(tc, 0.02f, 0.3f)) + 190f * pull; agFoot = 250f * (1f - touch) + 330f * e * e * 1.6f;
            if (s.Given && tc < 0.2f) { }  // (it comes down on them from the sky: the caster only calls it)
            float R = Game.AegisRadius;
            if (glow)
            {
                foreach (var h in s.Hits) { float a = t - h.T; if (a > 0.3f) continue; float k = Mathf.Exp(-9f * a) * (0.6f + 0.4f * Mathf.Sin(a * 90f)); for (int i = -1; i <= 1; i++) AgPuff(AgV(h.G + 0.3f * i + a, R + 6f, 32f + 8f * i * i), 30f, new Rgba(0.6f, 0.86f, 1f).WithAlpha(0.5f * k)); }
                for (int i = 0; i < 12; i++) AgPuff(AgWall(s, i * MathX.Tau / 12f, 0.85f), 20f, GaleMid.WithAlpha(0.05f * al)); if (tc > 0f && tc < 0.4f) AgPuff(Vector3.zero, 80f, AgCloud.WithAlpha(0.35f * (1f - tc / 0.4f))); return;
            }
            if (al > 0.01f)
            {
                for (int i = 0; i <= AgG; i++) for (int j = 0; j <= AgN; j++) agSkin[i, j] = AgW(AgWall(s, MathX.Tau * i / AgG, j / (float)AgN));
                for (int i = 0; i <= AgG; i++)
                {
                    float g = MathX.Tau * i / AgG, back = AgBack(g), see = Mathf.Lerp(0.5f, 0.96f, AgS(back, -0.5f, 0.3f));
                    for (int j = 0; j <= AgN; j++)
                    {
                        float v = j / (float)AgN, w = g - agSpin - 1.3f * v; Vector3 p = agSkin[i, j], nn = Vector3.Cross(agSkin[i == AgG ? 1 : i + 1, j] - agSkin[i == 0 ? AgG - 1 : i - 1, j], agSkin[i, Mathf.Min(AgN, j + 1)] - agSkin[i, Mathf.Max(0, j - 1)]).normalized; if (Vector3.Dot(nn, p - pvCam) > 0f) nn = -nn;
                        float lump = AgLump(w, v), streak = Mathf.Sin(7f * w + 16f * v) * 0.5f + 0.5f * Mathf.Sin(17f * w + 31f * v); Rgba c = AgSlate.Mix(AgCloud, Mathf.Clamp01(0.25f + 0.5f * v + 0.3f * lump + 0.16f * streak)).Mix(AgSun, Mathf.Clamp01(0.9f * v * v * (0.6f + 0.5f * lump) + 0.22f * Mathf.Max(0f, streak)));
                        float a = al * see * (1f - 0.55f * v * v) * Mathf.Clamp01(0.86f + 0.3f * lump + 0.16f * streak) * (0.45f + 0.55f * AgS(v, 0f, 0.16f)); agTint[i, j] = AgLit(c.WithAlpha(a), (nn + new Vector3(0.2f * lump, 0.1f * streak, 0.3f * lump)).normalized, 0.15f); agSkin[i, j] = EfCam(p);
                    }
                }
                for (int i = 0; i < AgG; i++)
                {
                    float g = MathX.Tau * (i + 0.5f) / AgG; EfSliceAt(s.O + V2.FromAngle(g) * (R * agOpen + 5f)); bool far = AgBack(g) > 0f;
                    for (int k = 0; k < AgN; k++) { int j = far ? AgN - 1 - k : k; EfQuadCam(agSkin[i, j], agSkin[i + 1, j], agSkin[i + 1, j + 1], agSkin[i, j + 1], agTint[i, j], agTint[i + 1, j], agTint[i + 1, j + 1], agTint[i, j + 1]); }
                }
                for (int i = 0; i < 64; i++)  // the cloud blown off its top in long wisps, lit above and dark below
                {
                    float g0 = MathX.Tau * AgR(i) + agSpin * (0.8f + 0.3f * AgR(i + 90)), v0 = 0.42f + 0.62f * AgR(i + 200), big = (9f + 9f * AgR(i + 300)) * (0.4f + 0.6f * agOpen); Rgba c = AgSlate.Mix(AgCloud, 0.3f + 0.6f * AgR(i + 411)).Mix(AgSun, 0.75f * v0 * AgR(i + 500));
                    for (int k = 0; k < 6; k++)
                    {
                        float x = k / 5f, g = g0 - 0.62f * x, near = AgS(-AgBack(g), 0.1f, 0.8f); Vector3 p = AgWall(s, g, v0 + 0.1f * x) + AgV(g, 9f * x * x, -2f * x); AgPuff(p, big * (1f - 0.62f * x) * (1f - 0.3f * near), c.WithAlpha((0.27f - 0.13f * near) * (1f - 0.55f * x) * al));
                    }
                }
                for (int i = 0; i < 26; i++)  // torn edges of it, going round fast
                {
                    float g0 = i * 2.4f + agSpin * (1.05f + 0.35f * AgR(i + 61)), v0 = 0.25f + 0.78f * AgR(i + 77), len = 0.5f + 0.7f * AgR(i + 83), near = AgS(-AgBack(g0), 0.1f, 0.8f); WgStreak(v => AgW(AgWall(s, g0 + len * v, v0 + 0.06f * v) + AgV(g0 + len * v, 2f + 5f * AgR(i))), 14, 7f, 0.6f, v => AgCloud.Mix(AgSun, v).WithAlpha((0.42f - 0.2f * near) * v * al));
                }
                for (int i = 0; i < 9; i++)  // white wind wound through it
                {
                    float g0 = i * MathX.Tau / 9f + agSpin * 1.25f, v0 = 0.12f + 0.55f * AgR(i + 31); int k = i; WgStreak(v => { float g = g0 + 1.7f * v; Vector3 p = AgWall(s, g, v0 + 0.3f * v); return AgW(p + AgV(g, 3f)); }, 24, 4.6f, 0.75f, v => GaleWhite.WithAlpha(0.8f * al));
                }
                float arms = wide * (1f - AgS(end, 0f, 0.35f));
                for (int j = 0; j < 4; j++)  // its arms, trailing out over the floor
                {
                    float g0 = j * MathX.Tau / 4f + agSpin * 0.8f; for (int i = 0; i < 15; i++) { float x = (i + AgR(i + j * 20)) / 15f, g = g0 - 1.75f * x; AgPuff(AgV(g, (R + 7f + 62f * x) * (0.5f + 0.5f * arms), 9f * (1f - x) + 4f), (14f - 7f * x) * (0.85f + 0.3f * AgR(i * 7 + j)), AgCloud.Mix(AgSun, 0.5f * AgR(i + j * 9)).WithAlpha(0.62f * (1f - x) * (1f - 0.4f * x) * arms)); }
                    for (int i = 0; i < 2; i++) { float off = 0.16f * i, z = 5f + 5f * i; WgWind(v => AgW(AgV(g0 - 1.9f * (1f - v) - off, R + 6f + 74f * (1f - v) * (1f - 0.12f * off), z)), 24, 4.2f - i, 0.8f, GalePale, 0.75f * arms); }
                }
            }
            for (int i = 0; i < 13; i++)  // the floor it has torn up, going round with it; dropped at the end
            {
                float born = 0.04f + 0.03f * i, k = AgS(tc, born, born + 0.25f); if (k <= 0.01f) continue; float g = i * 2.4f + agSpin * (0.62f + 0.3f * AgR(i + 5)), back = AgBack(g), z = Mathf.Lerp(2f, 14f + 44f * AgR(i + 60), k) * (0.68f + 0.32f * back) + 3f * Mathf.Sin(t * 4f + i), r = R + 12f + 16f * AgR(i + 11); float drop = end - 0.12f - 0.1f * AgR(i), sz = 3.4f + 4.2f * AgR(i + 70), turn = t * (2f + 3f * AgR(i + 8)) + i; Vector3 p = AgV(g, r, z), land = Vector3.zero;
                if (drop > 0f) { float fall = Mathf.Sqrt(2f * Mathf.Max(1f, z) / 620f), q = Mathf.Min(drop, fall); Vector3 dir = AgV(agDropG(i), 1f); p = AgV(agDropG(i), r + 90f * q, Mathf.Max(sz * 0.4f, z - 310f * q * q)); turn = i + 6f * q; if (drop > fall && drop < fall + 0.3f) AgPuff(p, 5f + 20f * (drop - fall), WgGrit.WithAlpha(0.5f * (1f - (drop - fall) / 0.3f))); k *= 1f - AgS(drop, 0.6f, 0.85f); }
                else agDrops[i] = g;
                AgSlab(AgW(p), new Vector3(sz * 1.25f, sz, sz * 0.38f) * k, turn, i);
            }
            if (al > 0.01f && end < 0f) AgContact(s, t);
            foreach (var h in s.Hits)  // the wall whips each shot back
            {
                float a = t - h.T; if (a > 0.3f) continue; float u = a / 0.3f, sweep = AgOut(u * 1.5f); for (int i = 0; i < 3; i++) { int k = i; float g1 = h.G + 0.25f * u; WgWind(v => AgW(AgV(g1 - (1.5f - 0.25f * k) * (1f - v) * sweep, R + 4f + (12f + 10f * k) * v * v * sweep, 14f + 9f * k + 6f * v)), 20, 6f - 1.2f * k, 0.84f, GalePale, 1f - u); } for (int i = 0; i < 5; i++) { float g = h.G + 0.5f * (AgR(i + h.Key) - 0.5f); AgPuff(AgV(g, R + 8f + 30f * AgR(i + h.Key * 3) * sweep, 16f + 18f * AgR(i + 9) ), 6f + 9f * u, AgSun.WithAlpha(0.6f * (1f - u))); }
            }
            if (tc > 0f && tc < 0.55f) { float u = tc / 0.55f; EfWave(s.O, 16f + 104f * AgOut(u), 24f * (1f - u) + 1f, AgSun.WithAlpha(0.8f * (1f - u)), 48); WgDust(Vector3.zero, 110f, tc, 31, 18, 0.5f); }
            if (end > 0f && end < 0.6f) { float u = end / 0.6f; EfWave(s.O, R + 66f * AgOut(u), 20f * (1f - u) + 1f, AgSun.WithAlpha(0.7f * (1f - u)), 48); WgDust(Vector3.zero, 120f, end, 77, 18, 0.45f); }
            if (al > 0.01f && end < 0f) for (int i = 0; i < 10; i++) { float u = Mathf.Repeat(t * 0.5f + AgR(i), 1f), g = i * 2.4f + t * 0.5f; Vector3 p = AgW(AgV(g, 12f + 30f * AgR(i + 40), 4f + 62f * u)); EfBall(AgXY(p), p.z, 1.2f, GaleWhite.WithAlpha(0.8f * Mathf.Sin(MathX.Pi * u)), 6); }  // (the eye is calm)
        }

        readonly float[] agDrops = new float[16]; float agDropG(int i) => agDrops[i];

        /// A broken piece of floor tile, tumbling.
        void AgSlab(Vector3 at, Vector3 half, float turn, int seed)
        {
            if (half.x < 0.4f) return; float a = turn, b = turn * 0.63f + seed; Vector3 x = new Vector3(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(a) * Mathf.Cos(b), Mathf.Sin(b)), y = Vector3.Cross(new Vector3(-Mathf.Cos(a) * Mathf.Sin(b), -Mathf.Sin(a) * Mathf.Sin(b), Mathf.Cos(b)), x).normalized, z = Vector3.Cross(x, y).normalized; x = x * half.x; y = y * half.y; z = z * half.z; EfSliceAt(AgXY(at));
            Vector3[] f = { x, y, z, -x, -y, -z }, p = { y, z, x, y, z, x }, q = { z, x, y, z, x, y };
            for (int i = 0; i < 6; i++) { Vector3 n = f[i].normalized; if (Vector3.Dot(n, at + f[i] - pvCam) > 0f) continue; Rgba c = i % 3 == 2 ? new Rgba(0.44f, 0.5f, 0.56f) : new Rgba(0.27f, 0.3f, 0.35f); Color ink = EfInk(EfLit(c, n, 0.2f)); EfQuadCam(EfCam(VbOver(at + f[i] + p[i] + q[i])), EfCam(VbOver(at + f[i] + p[i] - q[i])), EfCam(VbOver(at + f[i] - p[i] - q[i])), EfCam(VbOver(at + f[i] - p[i] + q[i])), ink, ink, ink, ink); }
        }
    }
}
