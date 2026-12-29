using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// AMMOCLIP=<id>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d; ammomock.sh runs it): a move of Out of Ammo's rework acted out by the real figure, rifles, knife and enemies in the real
// arena (AmmoMock below). A mockup: nothing is played by the game's rules, no damage is dealt; Docs/OutOfAmmoRework.md says what each is. ammomock.sh compiles copies of three of
// the game's files that ask this one first, so the game itself has nothing of it.
static partial class Shot {
  static bool AmmoClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("AMMOCLIP"); if (env == null) return false;
    Func<string, string, string> var_ = (k, no) => Environment.GetEnvironmentVariable(k) ?? no;
    var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1; const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    var g = host.Game; g.Bot = false; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    var m = AmmoMocks.Of(q[0]); V2 home = new V2(640f, 450f); foreach (var o in g.Players.Values.Where(p => p != me)) o.Pos = o.Disp = new V2(150f, 820f);
    me.Kit = Kit.Soldier; me.Role = Role.Dps; foreach (var pl in g.Players.Values) pl.Stats = new Stats(); me.Weapon = Defs.WeaponOf(WeaponId.OutOfAmmo); me.Role = me.Weapon.Role; me.Def = Defs.Get(me.Role); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f;
    foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    var foes = new List<Enemy>(); Func<EnemyType, V2, Enemy> put = (type, at) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; return e; };
    foreach (var f in m.Foes) foes.Add(put(f.Type, home + AmmoMocks.XY(f.At(0f)))); var far = put(EnemyType.Brute, new V2(1500f, 80f));
    float zoom = float.Parse(var_("OAZOOM", m.Zoom.ToString(System.Globalization.CultureInfo.InvariantCulture)), System.Globalization.CultureInfo.InvariantCulture); int len = q.Length > 3 ? int.Parse(q[3]) : Mathf.RoundToInt(m.RealLen * 60f), from = q.Length > 2 ? int.Parse(q[2]) : 0, n = 0;
    var steps = new List<string>(); var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(1275f, 5f, 0f);
    ArenaApp.OaHome = home; ArenaApp.OaNow = m;
    for (int i = -30; i < len; i++) {
      float real = Mathf.Max(0f, i / 60f), t = m.Script(real); ArenaApp.OaT = t; ArenaApp.OaReal = real;
      g.State = MatchState.Fighting; me.InvulnT = 0f; me.Hp = me.MaxHp; me.Flash = 0f; me.FireCd = 1f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Bullets.Clear(); g.Effects.Clear();
      foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
      HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(220f, 0f) }; me.Pos = me.Disp = home + AmmoMocks.XY(m.Base(t));
      me.InvulnT = 9f; foreach (var e in foes) e.Pos = e.Disp = new V2(1500f, 820f);  // (out of its way while the game plays its frame: no bash, no blow)
      Step(host); me.InvulnT = 0f; me.Flash = 0f; me.Pos = me.Disp = home + AmmoMocks.XY(m.Base(t)); me.Aim = 0f; far.Pos = far.Disp = new V2(1500f, 80f); far.FireT = 99f;
      for (int k = 0; k < foes.Count; k++) {
        var e = foes[k]; var at = m.Foes[k].At(t); e.Pos = e.Disp = home + AmmoMocks.XY(at); e.Hp = e.MaxHp; e.FireT = 99f; e.FrozenT = e.FrostChillT = e.IceT = e.SlowT = 0f; e.StunT = t >= m.Foes[k].Stun ? 0.2f : 0f;
        e.AirFrom = 0f; e.AirMax = 0.96f; e.AirT = at.z <= 0.3f ? 0f : 0.96f * (1f - Mathf.Asin(Mathf.Clamp(at.z / 60.8f, 0f, 1f)) / MathX.Pi); e.Flash = 0f;
        foreach (var v in m.Hits) if (v.Kind != 'b' && t >= v.T && real - m.Real(v.T) < 0.09f && (AmmoMocks.XY(v.At) - AmmoMocks.XY(at)).Length < v.Reach + e.Radius) e.Flash = 0.1f;
      }
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      V2 shake = V2.Zero; foreach (var v in m.Hits) { float a = real - m.Real(v.T); if (a >= 0f && a < 0.22f) shake += V2.FromAngle(a * 95f + v.T * 7f) * (v.Shake * (1f - a / 0.22f)); }
      var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); set("camZoom", zoom); set("camFocus", home + m.Look - new V2(lean.X, -lean.Y) + shake); set("trauma", 0f);
      if (i >= from && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(var_("OALABEL", "0") == "1" ? t.ToString("0.00") : ""); }
      else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    /// A move of the mockup. Body: KatanaMoves.cs's pose language: h the knife hand, b the way the blade points (round, up), l the left hand, the feet, the chest and the whole body.
    /// Guns: the same letters for the rifles: h where the right arm's mount is, b the way the rifle's far end points, c how it's held (0 by the grip, 1 twirled round, by the
    /// barrel: a club), e its light; l B n E the left one's. In the figure's units (0.81 px), in the frame that turns, tips and lifts with the body. Everything else in px from where
    /// it began: x ahead, y to its right, z up.
    public sealed class AmmoMock
    {
        internal ArenaApp.KtClip Body, Guns;
        public float Len, Zoom = 3.6f;
        public V2 Look = new V2(50f, -8f);
        public Func<float, Vector3> Base = t => Vector3.zero;
        public Func<float, Fix?> FixR = t => null, FixL = t => null;  // a rifle's far end somewhere in the arena (planted, stretched out to someone): overrides the clip by W
        public Func<float, Vector4?> Knife = t => null;               // the knife out of the hand: where (from the player), and how far it has turned over (degrees)
        public Func<float, float> Shells = t => 0f, Heat = t => 0f, Runs = t => 0f;  // a shell in each hand; the muzzles hot; its feet running
        public List<Foe> Foes = new List<Foe>(); public List<Hit> Hits = new List<Hit>(); public List<Ball> Balls = new List<Ball>();
        public struct Fix { public Vector3 Tip; public float Round, Up, W; }
        public sealed class Foe { public EnemyType Type = EnemyType.Grunt; internal ArenaApp.KtClip Way; public Func<float, Vector3> Fn; public float Stun = 99f; public Vector3 At(float t) => Fn != null ? Fn(t) : new Vector3(Way.At(0, t, 0f), Way.At(1, t, 0f), Way.At(2, t, 0f)); }
        public sealed class Hit { public float T, Reach = 30f, Size = 1f, Dir, Stop = 0.04f, Shake = 3f; public Vector3 At; public char Kind = 'h'; public bool Gold; }  // h a blow, s the floor struck, c a cone of force, f both barrels fired, l a line along the floor, b a shot swatted
        public sealed class Ball { public Func<float, Vector3?> At; public Func<float, bool> Ours = t => false; }  // a shot

        /// The move's own time, `real` s in: it holds a moment on each blow.
        public float Script(float real) { float t = real; foreach (var h in Hits) if (t > h.T) t = Mathf.Max(h.T, t - h.Stop); return t; }
        public float Real(float t) { float r = t; foreach (var h in Hits) if (h.T < t) r += h.Stop; return r; }
        public float RealLen => Real(Len);
    }

    public static class AmmoMocks
    {
        public static V2 XY(Vector3 v) => new V2(v.x, v.y);  // (it looks along x: its right is down the screen)
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static float S(float t, float a, float b) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }
        static float L(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
        static float Out(float t, float a, float b) { float u = 1f - L(t, a, b); return 1f - u * u * u; }
        static float In(float t, float a, float b) { float u = L(t, a, b); return u * u; }
        static float Hop(float t, float a, float b) => Mathf.Sin(MathX.Pi * L(t, a, b));
        static Vector3 Mix(Vector3 a, Vector3 b, float u) => a + (b - a) * u;
        static bool On(float t, float a, float b) => t >= a && t < b;
        static ArenaApp.KtClip C(string s) => new ArenaApp.KtClip(s);
        static AmmoMock.Foe F(string way, float stun = 99f, EnemyType type = EnemyType.Grunt) => new AmmoMock.Foe { Way = C("h " + way), Stun = stun, Type = type };
        static AmmoMock.Foe F(Func<float, Vector3> way, float stun = 99f, EnemyType type = EnemyType.Grunt) => new AmmoMock.Foe { Fn = way, Stun = stun, Type = type };
        static AmmoMock.Hit H(float t, float x, float y, float size = 1f, float dir = 0f, float reach = 20f, float stop = 0.04f, float shake = 2.5f, float z = 24f, char kind = 'h', bool gold = false) => new AmmoMock.Hit { T = t, At = V(x, y, z), Size = size, Dir = dir, Reach = reach, Stop = stop, Shake = shake, Kind = kind, Gold = gold };
        static AmmoMock.Fix Fx(Vector3 tip, float round, float up, float w) => new AmmoMock.Fix { Tip = tip, Round = round, Up = up, W = w };

        // The guard: knife ahead, the off hand up, the rifles out at its sides on their arms
        const string H0 = "17 9 23", B0 = "-14 12", L0 = "15 -9 25", R0 = "-8 8 0", F0 = "8 -7 0";
        const string Gr = "9 21 27", Br = "14 12", Gl = "9 -21 27", Bl = "-14 12";
        // The knife tucked in against the chest while the rifles work
        const string Hk = "13 8 25", Bk = "-70 8", Lk = "13 -9 26";

        /// A leg of its long ones: the rifle's end on the floor at `tip`, leaning in to the shoulder it carries.
        static AmmoMock.Fix Leg(Vector3 tip, Vector3 b, float up, int s, float w)
        {
            Vector3 d = tip - (b + V(2f, s * 21f, (34f + up) * 0.81f));
            return Fx(tip, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, Mathf.Atan2(d.z, Mathf.Sqrt(d.x * d.x + d.y * d.y)) * Mathf.Rad2Deg, w);
        }

        public static AmmoMock Of(string id) { var m = Make(id); m.Hits.Sort((a, b) => a.T.CompareTo(b.T)); return m; }
        static AmmoMock Make(string id)
        {
            AmmoMock m;
            switch (id)
            {
                // ---- Fire: Clubs. The rifles twirled round to be swung by their barrels: right, left, a full turn, and both down on them ----
                case "clubs":
                    m = new AmmoMock
                    {
                        Len = 2.2f, Look = new V2(56f, -4f), Zoom = 4.3f,
                        Body = C("h 0 " + H0 + ",.14 " + Hk + ",.72 " + Hk + ",.8 8 20 25,.98 8 20 25,1.1 " + Hk + ",1.3 6 10 38,1.44 16 9 18,1.75 16 9 18,2.05 " + H0 + "|b 0 " + B0 + ",.14 " + Bk + ",.72 " + Bk + ",.8 80 5,.98 80 5,1.1 " + Bk + ",1.75 " + Bk + ",2.05 " + B0
                            + "|l 0 " + L0 + ",.14 14 -8 27,.24 -4 -17 24,.4 16 -8 28,.52 18 2 26,.66 14 -8 26,.8 6 -21 25,.98 6 -21 25,1.12 13 -9 26,1.3 6 -10 38,1.44 16 -9 18,1.75 16 -9 18,2.05 " + L0
                            + "|y 0 0,.7 0,.78 -40,.92 -290,1.0 -360,3 -360|c 0 5,.14 8,.25 7,.32 9,.42 7,.52 6,.6 9,.7 11,.85 8,1.0 9,1.12 13,1.22 1,1.34 -1,1.44 14,1.7 12,2.0 5"
                            + "|n 0 10,.14 4,.25 22,.34 20,.42 6,.52 22,.6 20,.72 10,.98 8,1.12 22,1.3 -20,1.44 46,1.7 40,2.0 10|w 0 0,.15 52,.25 -20,.32 -46,.42 -56,.52 20,.6 46,.7 40,.8 -10,.98 -12,1.12 0,2 0|s 0 0,.15 8,.3 -8,.42 -8,.58 8,.7 0"
                            + "|u 0 0,1.12 0,1.2 9,1.31 19,1.38 12,1.44 0|R 0 " + R0 + ",.16 -12 10 0,.2 0 10 6,.25 14 9 0,.42 14 9 0,.55 8 9 0,.72 -4 12 0,.85 4 13 3,1.0 -8 11 0,1.14 -12 9 0,1.3 -6 8 8,1.44 -14 10 0,1.75 -14 10 0,2.0 " + R0
                            + "|L 0 " + F0 + ",.16 10 -8 0,.4 -8 -9 0,.46 4 -9 6,.52 18 -8 0,.72 6 -12 0,.85 -2 -13 0,1.0 9 -9 0,1.14 12 -8 0,1.3 6 -8 9,1.44 14 -9 0,1.75 14 -9 0,2.0 " + F0),
                        Guns = C("c 0 0,.02 0,.14 1,1.84 1,2.02 0|n 0 0,.04 0,.16 1,1.84 1,2.02 0"
                            + "|h 0 " + Gr + ",.1 4 24 32,.17 -12 24 30,.215 12 28 27,.25 30 10 25,.3 22 -12 24,.38 14 -16 26,.52 6 20 33,.7 4 26 28,.78 6 30 24,.98 6 30 24,1.1 4 24 24,1.24 -2 14 52,1.34 -4 13 58,1.4 20 11 44,1.44 30 9 15,1.75 30 9 15,1.92 14 18 30,2.05 " + Gr
                            + "|b 0 " + Br + ",.1 60 40,.17 150 18,.215 70 6,.25 2 0,.3 -80 4,.38 -112 12,.52 20 60,.7 70 14,.78 90 0,.98 90 0,1.1 60 10,1.24 6 100,1.34 4 128,1.4 0 40,1.44 -3 -16,1.75 -3 -16,1.92 14 50,2.05 " + Br
                            + "|l 0 " + Gl + ",.16 6 -24 32,.34 -4 -26 34,.43 -12 -24 34,.485 12 -28 31,.52 30 -10 28,.57 22 12 26,.65 10 16 27,.74 4 -26 28,.8 6 -30 24,.98 6 -30 24,1.1 4 -24 24,1.24 -2 -14 52,1.34 -4 -13 58,1.4 20 -11 44,1.44 30 -9 15,1.75 30 -9 15,1.92 14 -18 30,2.05 " + Gl
                            + "|B 0 " + Bl + ",.16 -20 60,.34 -100 40,.43 -150 20,.485 -70 8,.52 -2 2,.57 80 4,.65 108 10,.74 -60 30,.8 -90 0,.98 -90 0,1.1 -60 10,1.24 -6 100,1.34 -4 128,1.4 0 40,1.44 3 -16,1.75 3 -16,1.92 -14 50,2.05 " + Bl
                            + "|e 0 0,.18 0,.2 1,.31 1,.35 0,.72 0,.76 1,.97 1,1.01 0,1.35 0,1.37 1,1.45 1,1.5 0|E 0 0,.45 0,.47 1,.58 1,.62 0,.74 0,.78 1,.97 1,1.01 0,1.35 0,1.37 1,1.45 1,1.5 0"),
                        Base = t => V(12f * S(t, 0.16f, 0.25f) + 12f * S(t, 0.43f, 0.52f) + 6f * S(t, 0.72f, 0.95f) + 42f * S(t, 1.14f, 1.44f), 0f, 0f),
                    };
                    m.Foes.Add(F("0 64 -30 0,.26 64 -30 0,.36 68 -46 0,.51 68 -46 0,.6 78 -34 0,.84 78 -34 0,1.0 112 -40 14,1.1 116 -40 0,1.44 116 -40 0,1.62 134 -66 34,1.8 142 -76 0", 0.26f)); m.Foes.Add(F("0 72 2 0,.25 72 2 0,.36 78 -14 0,.52 78 -14 0,.62 88 4 0,.82 88 4 0,.98 122 4 16,1.08 126 4 0,1.44 126 4 0,1.62 156 8 40,1.82 170 10 0", 0.25f));
                    m.Foes.Add(F("0 62 34 0,.235 62 34 0,.34 70 22 0,.53 70 22 0,.63 74 40 0,.8 74 40 0,.96 106 50 14,1.06 110 50 0,1.44 110 50 0,1.62 126 74 34,1.8 134 84 0", 0.235f)); m.Foes.Add(F("0 -46 34 0,.9 -46 34 0,1.06 -78 50 14,1.2 -84 54 0", 0.9f)); m.Foes.Add(F("0 -40 -46 0,.87 -40 -46 0,1.03 -66 -76 14,1.16 -72 -82 0", 0.87f));
                    m.Hits.Add(H(0.235f, 60f, 26f, 0.8f, -1.4f, 18f, 0.02f)); m.Hits.Add(H(0.25f, 66f, 0f, 1f, -1.4f, 18f, 0.04f, 3.5f)); m.Hits.Add(H(0.268f, 60f, -26f, 0.8f, -1.6f, 18f, 0.01f)); m.Hits.Add(H(0.505f, 66f, -42f, 0.8f, 1.5f, 18f, 0.02f, 3f, 27f)); m.Hits.Add(H(0.525f, 74f, -12f, 1.05f, 1.4f, 18f, 0.04f, 3.5f, 27f)); m.Hits.Add(H(0.54f, 68f, 22f, 0.8f, 1.6f, 18f, 0.01f, 3f, 27f));
                    m.Hits.Add(H(0.8f, 72f, 38f, 0.9f, 0.6f, 14f, 0.015f)); m.Hits.Add(H(0.825f, 84f, 4f, 0.9f, 0f, 14f, 0.015f)); m.Hits.Add(H(0.845f, 76f, -32f, 0.9f, -0.6f, 14f, 0.015f)); m.Hits.Add(H(0.875f, -34f, -40f, 0.9f, -2.4f, 16f, 0.015f)); m.Hits.Add(H(0.905f, -40f, 32f, 0.9f, 2.5f, 16f, 0.015f));
                    m.Hits.Add(H(1.44f, 120f, 0f, 78f, 0f, 62f, 0.13f, 12f, 0f, 's'));
                    return m;

                // ---- Fire: Pin and Carve. A cut, a rifle in the ribs, both rifles shut on it like a pincer, the knife goes to work, and a boot sends it off ----
                case "pin":
                    {
                        m = new AmmoMock
                        {
                            Len = 2.2f, Look = new V2(98f, -12f), Zoom = 4.3f,
                            Body = C("h 0 " + H0 + ",.05 14 13 27,.11 0 19 37,.18 26 5 29,.24 12 -13 23,.34 10 -10 24,.44 -2 13 27,.6 14 12 26,.78 4 18 34,.86 27 3 32,.92 13 -13 27,.98 27 0 33,1.04 12 17 38,1.1 27 2 29,1.16 13 -13 24,1.22 27 1 34,1.28 8 19 40,1.36 12 14 32,1.46 4 17 30,1.54 -6 17 26,1.72 6 14 26,1.95 " + H0
                                + "|b 0 " + B0 + ",.05 40 24,.11 118 40,.18 8 2,.24 -96 -12,.34 -80 -4,.44 30 10,.6 -10 20,.78 95 30,.86 0 4,.92 -88 -10,.98 0 6,1.04 88 30,1.1 0 0,1.16 -88 -16,1.22 0 10,1.28 100 36,1.36 30 20,1.54 60 -10,1.95 " + B0
                                + "|e 0 0,.12 0,.14 1,.25 1,.3 0,.81 0,.83 1,1.27 1,1.31 0|l 0 " + L0 + ",.11 18 -8 28,.24 -6 -17 24,.34 14 -9 27,.44 -4 -17 25,.6 14 -10 28,.86 0 -17 24,1.28 2 -17 25,1.42 16 -12 32,1.54 12 -20 36,1.72 14 -12 28,1.95 " + L0
                                + "|c 0 5,.11 6,.18 8,.3 7,.36 8,.44 7,.6 6,.78 8,.86 9,1.28 9,1.42 4,1.54 4,1.7 9,1.95 5|n 0 10,.11 0,.18 26,.28 22,.36 6,.44 30,.5 26,.62 8,.78 6,.86 20,1.28 18,1.42 -6,1.54 -30,1.62 -26,1.74 18,1.95 10"
                                + "|w 0 0,.11 50,.18 0,.25 -48,.35 40,.44 -38,.52 -34,.64 0,.78 44,.86 6,.92 -34,.98 0,1.04 36,1.1 2,1.16 -34,1.22 0,1.28 40,1.42 20,1.54 -18,1.75 0,1.95 0"
                                + "|R 0 " + R0 + ",.12 -10 9 0,.18 12 8 0,.3 12 8 0,.38 -10 9 0,.78 -10 9 0,.88 -8 9 0,1.36 -8 9 0,1.45 8 5 20,1.54 36 2 24,1.6 34 2 23,1.7 16 7 6,1.76 12 8 0,1.85 0 8 4,1.95 " + R0
                                + "|L 0 " + F0 + ",.12 9 -8 0,.36 -4 -8 3,.44 16 -8 0,.78 14 -8 0,.88 12 -8 0,1.4 4 -6 0,1.62 4 -6 0,1.75 -8 -8 0,1.95 " + F0),
                            Guns = C("c 0 0|n 0 0|h 0 " + Gr + ",.22 6 24 28,.34 -16 22 29,.385 4 18 28,.44 38 7 28,.5 36 8 28,.62 20 34 28,1.4 16 30 30,1.56 0 32 32,1.75 6 24 29,1.95 " + Gr + "|b 0 " + Br + ",.34 10 4,.44 -5 0,.5 -5 2,.62 12 6,1.4 10 10,1.56 60 24,1.95 " + Br
                                + "|l 0 " + Gl + ",.44 -4 -24 29,.62 20 -34 28,1.4 16 -30 30,1.56 0 -32 32,1.75 6 -24 29,1.95 " + Gl + "|B 0 " + Bl + ",.44 -30 20,.62 -12 6,1.4 -10 10,1.56 -60 24,1.95 " + Bl + "|e 0 0,.37 0,.39 1,.45 1,.5 0,.68 0,.69 1,.74 1,.78 0|E 0 0,.68 0,.69 1,.74 1,.78 0"),
                            Base = t => V(10f * S(t, 0.1f, 0.18f) + 10f * S(t, 0.36f, 0.44f) + 18f * S(t, 0.78f, 0.87f) + 8f * S(t, 1.44f, 1.54f), 0f, 0f),
                        };
                        Func<float, Vector3> foe = t => t < 1.55f ? V(62f + 6f * Out(t, 0.18f, 0.28f) + 16f * Out(t, 0.44f, 0.56f), -5f * Out(t, 0.18f, 0.28f) + 5f * S(t, 0.62f, 0.74f) + (On(t, 0.86f, 1.3f) ? 1.6f * Mathf.Sin(t * 70f) : 0f), 15f * S(t, 0.76f, 0.88f) * (1f - S(t, 1.43f, 1.5f)))
                            : V(84f + 170f * Out(t, 1.55f, 2.05f), -6f * L(t, 1.55f, 2f), 26f * Hop(t, 1.55f, 1.98f));
                        m.FixR = t => On(t, 0.6f, 1.52f) ? Fx(foe(t) + V(2f, 9f + 26f * (1f - S(t, 0.66f, 0.74f)), 23f), -24f, 4f, S(t, 0.6f, 0.68f) * (1f - S(t, 1.4f, 1.5f))) : (AmmoMock.Fix?)null;
                        m.FixL = t => On(t, 0.6f, 1.52f) ? Fx(foe(t) + V(2f, -9f - 26f * (1f - S(t, 0.66f, 0.74f)), 23f), 24f, 4f, S(t, 0.6f, 0.68f) * (1f - S(t, 1.4f, 1.5f))) : (AmmoMock.Fix?)null;
                        m.Foes.Add(F(foe, 0.18f)); m.Foes.Add(F("0 146 -26 0,1.68 146 -26 0,1.86 166 -58 22,2.02 174 -70 0", 1.68f)); m.Foes.Add(F("0 176 16 0,1.73 176 16 0,1.92 200 46 24,2.08 208 58 0", 1.73f));
                        m.Hits.Add(H(0.185f, 56f, 0f, 0.95f, -1.4f, 20f, 0.035f, 2.5f, 26f, 'h', true)); m.Hits.Add(H(0.44f, 62f, 0f, 1.1f, 0f, 22f, 0.05f, 4f, 24f)); m.Hits.Add(H(0.74f, 80f, 13f, 0.8f, -1.57f, 22f, 0.05f, 4f, 24f)); m.Hits.Add(H(0.741f, 80f, -13f, 0.8f, 1.57f, 22f, 0f, 0f, 24f));
                        for (int i = 0; i < 4; i++) m.Hits.Add(H(0.86f + 0.12f * i, 78f, 0f, 0.8f, i % 2 == 0 ? -1.5f : 1.5f, 20f, 0.018f, 2f, 36f, 'h', true));
                        m.Hits.Add(H(1.55f, 80f, 0f, 1.7f, 0f, 24f, 0.12f, 9f, 24f, 'h', true)); m.Hits.Add(H(1.68f, 142f, -16f, 1f, -0.9f, 22f, 0.02f, 3f)); m.Hits.Add(H(1.73f, 170f, 6f, 1f, 0.9f, 20f, 0.02f, 3f));
                        return m;
                    }

                // ---- Fire: Stilts. A lunge, both rifles up under them, over the top on the rifles boots first, then hoisted up on them and down with the knife ----
                case "stilts":
                    m = new AmmoMock
                    {
                        Len = 2.35f, Look = new V2(108f, -18f), Zoom = 4f,
                        Body = C("h 0 " + H0 + ",.1 -4 15 27,.18 28 4 29,.3 26 5 29,.42 10 12 22,.52 6 14 34,.7 12 10 34,.9 8 14 32,1.1 14 10 25,1.3 8 8 48,1.44 4 5 56,1.52 6 4 56,1.62 22 1 14,1.9 22 1 13,2.2 " + H0
                            + "|b 0 " + B0 + ",.1 4 2,.3 0 0,.42 -30 -10,.52 0 40,.7 20 20,1.1 -10 10,1.3 0 100,1.44 0 -70,1.52 0 -72,1.62 0 -78,1.9 0 -78,2.2 " + B0 + "|e 0 0,.11 0,.13 1,.2 1,.25 0,1.53 0,1.55 1,1.63 1,1.7 0"
                            + "|l 0 " + L0 + ",.1 18 -8 28,.18 -10 -15 25,.3 -8 -15 25,.42 12 -12 20,.52 8 -13 36,.7 12 -11 34,.9 8 -15 32,1.1 14 -10 25,1.3 8 -8 48,1.44 6 -3 57,1.52 8 -2 57,1.62 20 -4 17,1.9 14 -14 14,2.2 " + L0
                            + "|c 0 5,.1 8,.18 11,.3 10,.42 14,.52 0,.62 7,.72 4,.95 0,1.08 11,1.18 13,1.28 2,1.5 0,1.62 15,1.9 13,2.2 5|n 0 10,.1 4,.18 38,.3 32,.42 44,.52 -14,.62 10,.75 14,.95 20,1.08 28,1.18 30,1.3 0,1.44 -16,1.52 -10,1.62 50,1.9 44,2.2 10"
                            + "|w 0 0,.1 44,.18 -40,.3 -34,.42 0,2 0|u 0 0,.68 0,.76 16,.86 28,.96 24,1.02 14,1.1 0,1.18 0,1.3 40,1.42 62,1.5 64,1.56 44,1.62 0|p 0 0,.7 0,.8 10,.88 -38,.96 -58,1.02 -40,1.1 0,1.5 0,1.56 16,1.62 0"
                            + "|R 0 " + R0 + ",.1 -10 8 0,.14 4 8 5,.18 20 6 0,.3 20 6 0,.4 8 9 0,.62 -6 9 0,.72 -6 8 2,.84 4 6 14,.93 16 5 2,1.0 16 5 1,1.1 9 9 0,1.2 4 9 0,1.32 -4 6 5,1.44 -10 6 12,1.55 -8 6 10,1.62 -12 9 0,1.9 -12 9 0,2.2 " + R0
                            + "|L 0 " + F0 + ",.18 -13 -8 0,.3 -13 -8 0,.4 -2 -10 0,.62 10 -8 0,.72 4 -7 4,.84 6 -6 14,.93 16 -5 0,1.0 16 -5 -1,1.1 -4 -9 0,1.2 -4 -9 0,1.32 6 -6 8,1.44 8 -5 16,1.55 8 -6 14,1.62 14 -9 0,1.9 14 -9 0,2.2 " + F0),
                        Guns = C("c 0 0|n 0 0|h 0 " + Gr + ",.18 4 24 30,.3 0 20 20,.41 4 17 9,.46 30 12 14,.52 34 10 40,.58 24 11 52,.7 14 18 40,.98 -6 24 44,1.12 6 22 30,1.5 0 24 44,1.62 -10 28 40,1.9 -6 26 34,2.2 " + Gr
                            + "|b 0 " + Br + ",.18 30 20,.3 10 -10,.41 8 -22,.46 2 8,.52 0 62,.58 0 98,.7 0 20,.98 30 60,1.12 10 0,1.5 100 40,1.62 125 38,1.9 80 30,2.2 " + Br
                            + "|l 0 " + Gl + ",.18 4 -24 30,.3 0 -20 20,.41 4 -17 9,.46 30 -12 14,.52 34 -10 40,.58 24 -11 52,.7 14 -18 40,.98 -6 -24 44,1.12 6 -22 30,1.5 0 -24 44,1.62 -10 -28 40,1.9 -6 -26 34,2.2 " + Gl
                            + "|B 0 " + Bl + ",.18 -30 20,.3 -10 -10,.41 -8 -22,.46 -2 8,.52 0 62,.58 0 98,.7 0 20,.98 -30 60,1.12 -10 0,1.5 -100 40,1.62 -125 38,1.9 -80 30,2.2 " + Bl + "|e 0 0,.42 0,.44 1,.55 1,.6 0|E 0 0,.42 0,.44 1,.55 1,.6 0"),
                        Base = t => V(26f * S(t, 0.1f, 0.18f) + 10f * S(t, 0.42f, 0.5f) + 76f * L(t, 0.74f, 1.02f) + 10f * S(t, 1.02f, 1.12f) + 34f * S(t, 1.49f, 1.62f), 0f, 0f),
                    };
                    for (int s = -1; s <= 1; s += 2)
                    {
                        int q = s; Func<float, AmmoMock.Fix?> fix = t => On(t, 0.62f, 1.06f) ? Fx(V(66f, q * 17f, 0f), 0f, Mathf.Lerp(-66f, -118f, L(t, 0.72f, 1.0f)), S(t, 0.62f, 0.7f) * (1f - S(t, 0.94f, 1.04f)))
                            : On(t, 1.1f, 1.56f) ? Leg(V(120f - q * 26f, q * 24f, 0f), V(122f, 0f, 0f), 6f, q, S(t, 1.1f, 1.18f) * (1f - S(t, 1.47f, 1.55f))) : (AmmoMock.Fix?)null;
                        if (s > 0) m.FixR = fix; else m.FixL = fix;
                    }
                    m.Foes.Add(F("0 78 0 0,.18 78 0 0,.28 88 0 0,.5 88 0 0,.64 98 0 48,.78 104 0 46,.92 108 0 8,.96 112 0 6,1.14 172 -4 26,1.3 184 -6 0,1.62 184 -6 0,1.78 204 -20 36,1.98 214 -26 0", 0.18f)); m.Foes.Add(F("0 84 -32 0,.5 84 -32 0,.64 94 -34 44,.78 100 -34 42,.94 104 -34 0,1.02 108 -36 0,1.18 150 -52 16,1.3 158 -54 0,1.62 158 -54 0,1.78 164 -84 32,1.96 168 -94 0", 0.5f));
                    m.Foes.Add(F("0 80 34 0,.5 80 34 0,.64 90 36 44,.78 96 36 42,.94 100 36 0,1.02 104 38 0,1.18 146 52 16,1.3 154 54 0,1.62 154 54 0,1.78 158 82 32,1.96 162 92 0", 0.5f)); m.Foes.Add(F("0 196 40 0,1.62 196 40 0,1.78 214 58 32,1.96 222 66 0", 1.62f));
                    m.Hits.Add(H(0.18f, 72f, 0f, 1.1f, 0f, 20f, 0.045f, 3f, 24f, 'h', true)); m.Hits.Add(H(0.5f, 86f, -14f, 1.1f, 0f, 30f, 0.05f, 4f, 28f)); m.Hits.Add(H(0.501f, 86f, 16f, 1.1f, 0f, 30f, 0f, 0f, 28f)); m.Hits.Add(H(0.97f, 116f, 0f, 1.5f, 0f, 44f, 0.09f, 7f, 22f, 'h', true)); m.Hits.Add(H(1.62f, 176f, 0f, 78f, 0f, 62f, 0.13f, 12f, 0f, 's', true));
                    return m;

                // ---- Alt: Mincer. Today's spin with the whole body in it, walking into them, every shot batted away; it ends with both arms flung open ----
                case "mincer":
                    m = new AmmoMock
                    {
                        Len = 2.35f, Look = new V2(66f, -20f), Zoom = 3.6f,
                        Body = C("h 0 " + H0 + ",.16 6 20 26,.24 10 22 26,1.36 10 22 26,1.5 0 27 34,1.8 2 26 32,2.15 " + H0 + "|b 0 " + B0 + ",.16 80 5,1.36 84 0,1.5 95 20,1.8 90 16,2.15 " + B0 + "|e 0 0,.22 0,.3 .8,1.34 .8,1.42 0|l 0 " + L0 + ",.16 6 -21 26,1.36 6 -23 26,1.5 0 -27 34,1.8 2 -26 32,2.15 " + L0
                            + "|y 0 0,.12 0,.22 24,.36 -60,1.36 -1330,1.48 -1440,3 -1440|c 0 5,.2 11,.36 7,1.2 6,1.36 10,1.48 13,1.7 11,2.15 5|n 0 10,.2 14,.36 8,1.36 10,1.48 -8,1.7 -4,2.15 10|w 0 0,.2 30,.36 -10,1.36 -10,1.48 0,2 0|s 0 0,.36 0,.6 7,.85 -7,1.1 7,1.36 0"
                            + "|R 0 " + R0 + ",.3 -3 9 0,.45 0 9 5,.6 -3 9 0,.75 0 9 5,.9 -3 9 0,1.05 0 9 5,1.2 -3 9 0,1.36 0 9 7,1.48 -8 14 0,1.8 -8 14 0,2.15 " + R0 + "|L 0 " + F0 + ",.3 3 -9 5,.45 3 -9 0,.6 0 -9 5,.75 3 -9 0,.9 0 -9 5,1.05 3 -9 0,1.2 0 -9 5,1.36 3 -9 0,1.48 10 -13 0,1.8 10 -13 0,2.15 " + F0),
                        Guns = C("c 0 0,.06 0,.2 1,1.85 1,2.1 0|n 0 0,.06 0,.2 1,1.85 1,2.1 0|h 0 " + Gr + ",.2 2 28 30,.36 4 34 28,1.36 4 34 28,1.48 6 34 40,1.8 6 32 38,2.15 " + Gr + "|b 0 " + Br + ",.2 60 20,.36 90 6,.7 90 -8,1.0 90 8,1.36 90 0,1.48 74 26,1.8 70 24,2.15 " + Br
                            + "|l 0 " + Gl + ",.2 2 -28 30,.36 4 -34 28,1.36 4 -34 28,1.48 6 -34 40,1.8 6 -32 38,2.15 " + Gl + "|B 0 " + Bl + ",.2 -60 20,.36 -90 -6,.7 -90 8,1.0 -90 -8,1.36 -90 0,1.48 -74 26,1.8 -70 24,2.15 " + Bl + "|e 0 0,.24 0,.32 1,1.46 1,1.52 0|E 0 0,.24 0,.32 1,1.46 1,1.52 0"),
                        Base = t => V(76f * S(t, 0.26f, 1.46f), 14f * Mathf.Sin(MathX.Tau * L(t, 0.3f, 1.4f)), 0f),
                    };
                    {
                        var at = new[] { V(78f, -24f, 0f), V(92f, 18f, 0f), V(120f, -44f, 0f), V(128f, 44f, 0f), V(150f, 0f, 0f), V(-52f, 26f, 0f) };
                        for (int i = 0; i < at.Length; i++)
                        {
                            int k = i; float first = 0.36f; while (first < 1.3f && (at[k] - m.Base(first)).magnitude > 66f) first += 0.01f; float go = first;
                            Func<float, Vector3> way = t => { Vector3 p = at[k]; for (float h = go; h < 1.44f && h <= t; h += 0.2f) { Vector3 b = m.Base(h), d = p - b; if (d.magnitude < 74f) p = Mix(p, b + d.normalized * Mathf.Max(d.magnitude, 66f) + V(-d.y, d.x, 0f).normalized * -9f, Out(t, h, h + 0.12f)); } return p; };
                            m.Foes.Add(F(t => { Vector3 p = way(Mathf.Min(t, 1.48f)), d = (p - V(76f, 0f, 0f)).normalized; return p + (p - V(76f, 0f, 0f)).magnitude * 0f * d + ((p - V(76f, 0f, 0f)).magnitude < 110f ? d * (62f * Out(t, 1.48f, 1.86f)) + V(0f, 0f, 30f * Hop(t, 1.48f, 1.8f)) : Vector3.zero); }, go));
                            for (float h = go; h < 1.44f; h += 0.2f) { Vector3 p = way(h), d = p - m.Base(h); if (d.magnitude < 76f) { d = d.normalized; m.Hits.Add(H(h, p.x - 8f * d.x, p.y - 8f * d.y, 0.75f, Mathf.Atan2(d.y, d.x) - 0.7f, 12f, 0.008f, 1.6f, 24f, 'h', k % 2 == 0)); } }
                        }
                        for (int i = 0; i < 9; i++)
                        {
                            float t = 0.45f + 0.105f * i, a = new[] { 0.3f, -0.9f, 1.4f, 2.6f, -0.3f, -2.2f, 0.8f, -1.5f, 0.1f }[i]; Vector3 e = V(Mathf.Cos(a), Mathf.Sin(a), 0f), stop = m.Base(t) + e * 56f + V(0f, 0f, 24f), back = V(Mathf.Cos(a - 0.8f), Mathf.Sin(a - 0.8f), 0f);
                            m.Balls.Add(new AmmoMock.Ball { At = s => On(s, t - 0.5f, t) ? Mix(stop + e * 230f, stop, L(s, t - 0.5f, t)) : On(s, t, t + 0.4f) ? stop + back * (560f * (s - t)) : (Vector3?)null, Ours = s => s >= t }); m.Hits.Add(H(t, stop.x, stop.y, 0.6f, a, 0f, 0f, 0.6f, 24f, 'b'));
                        }
                    }
                    m.Hits.Add(H(1.48f, 76f, 0f, 104f, 0f, 90f, 0.11f, 10f, 0f, 'w'));
                    return m;

                // ---- Alt: Home Run. Both rifles side by side, one big bat: a wind-up, a step, and everyone in front leaves; so do their shots ----
                case "homerun":
                    m = new AmmoMock
                    {
                        Len = 1.95f, Look = new V2(118f, -12f), Zoom = 3.5f,
                        Body = C("h 0 " + H0 + ",.18 4 18 34,.46 -4 17 38,.52 6 18 32,.57 25 4 28,.64 14 -15 32,.75 6 -17 37,1.2 6 -16 36,1.6 " + H0 + "|b 0 " + B0 + ",.2 150 45,.46 160 50,.57 0 0,.64 -90 10,.75 -130 30,1.2 -126 28,1.6 " + B0 + "|l 0 " + L0 + ",.18 14 6 34,.46 8 10 38,.52 18 6 30,.57 25 -2 27,.64 8 -20 31,.75 -2 -21 36,1.2 0 -20 35,1.6 " + L0
                            + "|y 0 0,.12 0,.3 34,.46 40,.57 -10,.68 -56,1.2 -52,1.6 0|c 0 5,.2 6,.42 4,.5 8,.57 10,.7 8,1.2 7,1.6 5|n 0 10,.2 2,.44 -8,.57 18,.68 12,1.2 8,1.6 10|w 0 0,.2 34,.46 48,.52 30,.57 -14,.68 -50,1.2 -44,1.6 0|s 0 0,.44 10,.57 -10,.7 -6,1.2 -4,1.6 0"
                            + "|R 0 " + R0 + ",.2 -10 9 0,.5 -10 9 0,.6 -9 7 2,1.2 -9 7 2,1.6 " + R0 + "|L 0 " + F0 + ",.24 6 -7 0,.34 2 -5 13,.43 4 -5 14,.52 21 -9 0,1.2 21 -9 0,1.45 14 -8 4,1.6 " + F0),
                        Guns = C("c 0 0,.03 0,.2 1,1.36 1,1.58 0|n 0 0,.03 0,.2 1,1.36 1,1.58 0|h 0 " + Gr + ",.18 0 26 40,.34 -12 20 46,.46 -14 20 47,.52 8 26 32,.57 34 6 27,.62 24 -20 30,.72 4 -28 42,1.2 4 -26 40,1.42 10 8 38,1.6 " + Gr + "|b 0 " + Br + ",.18 70 50,.34 150 52,.46 162 46,.52 80 14,.57 2 -2,.62 -72 4,.72 -150 34,1.2 -146 36,1.42 -30 60,1.6 " + Br
                            + "|l 0 " + Gl + ",.18 14 4 44,.34 -4 14 52,.46 -6 14 53,.52 18 18 38,.57 36 -4 33,.62 18 -26 35,.72 -4 -30 47,1.2 -4 -28 45,1.42 6 -22 38,1.6 " + Gl + "|B 0 " + Bl + ",.18 60 60,.34 148 56,.46 160 50,.52 78 16,.57 0 0,.62 -74 6,.72 -152 38,1.2 -148 40,1.42 -60 60,1.6 " + Bl
                            + "|e 0 0,.47 0,.49 1,.66 1,.72 0|E 0 0,.47 0,.49 1,.66 1,.72 0"),
                        Base = t => V(20f * S(t, 0.42f, 0.56f), 0f, 0f),
                    };
                    {
                        var at = new[] { V(74f, -26f, 0f), V(84f, 6f, 0f), V(72f, 38f, 0f) }; var to = new[] { V(238f, -118f, 0f), V(330f, -8f, 0f), V(228f, 104f, 0f) };
                        for (int i = 0; i < 3; i++) { int k = i; m.Foes.Add(F(t => Mix(at[k], to[k], 0.6f * L(t, 0.572f, 1.15f) + 0.4f * Out(t, 0.572f, 1.15f)) + V(0f, 0f, 44f * Hop(t, 0.572f, 1.08f)), 0.572f)); m.Hits.Add(H(0.57f + 0.0005f * k, at[k].x - 6f, at[k].y, k == 1 ? 1.6f : 1.1f, k == 1 ? 0f : (k - 1) * 0.5f, 22f, k == 0 ? 0.14f : 0f, k == 0 ? 10f : 0f, 26f)); }
                        m.Foes.Add(F("0 196 -78 0,.8 196 -78 0,1.0 214 -46 20,1.16 220 -36 0", 0.8f)); m.Hits.Add(H(0.8f, 190f, -84f, 1f, 0.6f, 16f, 0.02f, 3f)); m.Foes.Add(F("0 206 12 0,.79 206 12 0,1.0 232 44 22,1.16 240 54 0", 0.79f)); m.Hits.Add(H(0.79f, 198f, 2f, 1f, 0.6f, 16f, 0.02f, 3f));
                        for (int i = 0; i < 5; i++)
                        {
                            float a = new[] { -0.55f, 0.24f, -0.16f, 0.62f, 0.04f }[i], t = 0.55f + 0.006f * i; Vector3 e = V(Mathf.Cos(a), Mathf.Sin(a), 0f), stop = V(20f, 0f, 26f) + e * (50f + 5f * i);
                            m.Balls.Add(new AmmoMock.Ball { At = s => s < t ? On(s, t - 0.55f, t) ? Mix(stop + e * 250f, stop, L(s, t - 0.55f, t)) : (Vector3?)null : s < t + 0.4f ? stop + e * (900f * (s - t)) : (Vector3?)null, Ours = s => s >= t }); m.Hits.Add(H(t, stop.x, stop.y, 0.6f, a, 0f, 0f, 0.4f, 26f, 'b'));
                        }
                        m.Hits.Add(H(0.573f, 60f, 0f, 170f, 0f, 0f, 0f, 0f, 22f, 'c'));
                    }
                    return m;

                // ---- Alt: Last Round. The knife goes up in the air, a shell slapped into each rifle, both into their chest, and the kick slides it back under the knife ----
                case "lastround":
                    m = new AmmoMock
                    {
                        Len = 2.35f, Look = new V2(70f, -18f), Zoom = 3.7f,
                        Body = C("h 0 " + H0 + ",.06 14 9 17,.14 16 8 44,.24 4 11 18,.3 4 11 17,.42 15 14 27,.48 17 14 27,.58 8 13 24,.68 14 10 25,.76 2 14 28,.95 2 15 24,1.24 8 10 40,1.36 10 8 50,1.44 14 9 34,1.7 " + H0 + "|b 0 " + B0 + ",.12 0 70,.2 -20 20,1.3 0 70,1.38 0 60,1.46 -20 20,1.7 " + B0
                            + "|l 0 " + L0 + ",.14 12 -10 24,.24 4 -11 18,.3 4 -11 17,.42 15 -14 27,.48 17 -14 27,.58 8 -13 24,.68 14 -10 25,.76 2 -16 28,.95 14 -12 6,1.1 13 -12 6,1.3 10 -12 24,1.7 " + L0
                            + "|c 0 5,.06 9,.14 3,.3 6,.45 6,.58 9,.69 10,.76 9,.95 14,1.1 13,1.3 5,1.7 5|n 0 10,.14 -10,.24 10,.44 16,.58 6,.69 32,.76 -4,.9 34,1.1 36,1.3 -8,1.38 -10,1.7 10|w 0 0,2 0"
                            + "|R 0 " + R0 + ",.56 " + R0 + ",.62 4 8 5,.69 15 7 0,.75 15 7 0,.82 -16 10 0,1.15 -16 10 0,1.35 " + R0 + "|L 0 " + F0 + ",.6 8 -8 0,.69 -12 -8 0,.75 -12 -8 0,.82 16 -9 0,1.15 16 -9 0,1.35 " + F0),
                        Guns = C("c 0 0|n 0 0|h 0 " + Gr + ",.2 10 20 30,.3 17 15 28,.48 17 15 28,.52 17 15 25,.6 0 16 28,.69 34 8 28,.74 34 8 28,.79 -8 18 40,.95 -2 22 38,1.2 6 22 30,1.7 " + Gr + "|b 0 " + Br + ",.2 0 40,.3 0 66,.48 0 66,.52 0 60,.6 0 0,.69 -4 0,.74 -4 0,.79 14 62,.95 16 44,1.2 14 20,1.7 " + Br
                            + "|l 0 " + Gl + ",.2 10 -20 30,.3 17 -15 28,.48 17 -15 28,.52 17 -15 25,.6 0 -16 28,.69 34 -8 28,.74 34 -8 28,.79 -8 -18 40,.95 -2 -22 38,1.2 6 -22 30,1.7 " + Gl + "|B 0 " + Bl + ",.2 0 40,.3 0 66,.48 0 66,.52 0 60,.6 0 0,.69 4 0,.74 4 0,.79 -14 62,.95 -16 44,1.2 -14 20,1.7 " + Bl + "|e 0 0,.62 0,.64 1,.69 1,.74 0|E 0 0,.62 0,.64 1,.69 1,.74 0"),
                        Base = t => V(26f * S(t, 0.58f, 0.69f) - 78f * Out(t, 0.745f, 1.15f), 0f, 0f), Heat = t => S(t, 0.74f, 0.76f) * (1f - S(t, 0.9f, 1.9f)), Shells = t => S(t, 0.26f, 0.32f) * (1f - S(t, 0.46f, 0.5f)),
                        Knife = t => On(t, 0.14f, 1.36f) ? new Vector4(12f, 7f, 38f + 92f * Hop(t, 0.14f, 1.36f), 70f + 1080f * L(t, 0.14f, 1.36f)) : (Vector4?)null,
                    };
                    {
                        var at = new[] { V(84f, 0f, 0f), V(112f, -26f, 0f), V(118f, 26f, 0f), V(156f, -8f, 0f), V(176f, 34f, 0f), V(168f, -48f, 0f) };
                        for (int i = 0; i < at.Length; i++) { int k = i; Vector3 d = at[k] - V(40f, 0f, 0f); float r = d.magnitude; d = d / r; float go = 0.745f + r / 2600f; m.Foes.Add(F(t => at[k] + d * ((r < 90f ? 120f : 70f) * Out(t, go, go + 0.5f)) + V(0f, 0f, (r < 90f ? 44f : 26f) * Hop(t, go, go + 0.44f)), go)); m.Hits.Add(H(go, at[k].x - 8f, at[k].y, i == 0 ? 1.5f : 0.9f, Mathf.Atan2(d.y, d.x), 14f, 0f, 0f, 24f, 'h', true)); }
                        m.Hits.Add(H(0.69f, 76f, 0f, 0.8f, 0f, 16f, 0.05f, 2.5f, 23f)); m.Hits.Add(H(0.745f, 78f, 0f, 150f, 0f, 0f, 0.1f, 13f, 23f, 'f', true));
                    }
                    return m;

                // ---- Alt: Long Legs. The rifles for legs: up over their heads, a stamp with every step, and down on the last of them ----
                case "longlegs":
                    {
                        const float up = 62f;
                        m = new AmmoMock
                        {
                            Len = 2.6f, Look = new V2(172f, -18f), Zoom = 2.9f,
                            Body = C("h 0 " + H0 + ",.2 16 9 30,.4 14 14 22,.6 20 10 18,.85 12 15 24,1.1 20 10 18,1.35 12 15 24,1.62 8 6 50,1.8 5 4 56,1.92 22 2 13,2.15 22 2 13,2.45 " + H0 + "|b 0 " + B0 + ",.2 0 30,.4 10 -30,1.35 10 -30,1.62 0 -60,1.8 0 -74,1.92 0 -78,2.15 0 -78,2.45 " + B0 + "|e 0 0,1.8 0,1.83 1,1.93 1,2.0 0"
                                + "|l 0 " + L0 + ",.4 14 -16 26,.7 6 -22 30,1.0 14 -16 26,1.35 6 -22 30,1.62 8 -4 50,1.8 7 -2 56,1.92 20 -4 16,2.15 14 -12 14,2.45 " + L0 + "|c 0 5,.12 13,.2 10,.32 0,1.6 0,1.8 0,1.92 15,2.15 13,2.45 5"
                                + "|n 0 10,.12 24,.3 4,.5 16,1.5 18,1.7 -8,1.8 -8,1.92 50,2.15 44,2.45 10|w 0 0,.45 0,.68 -12,.9 12,1.12 -12,1.34 12,1.56 0|s 0 0,.45 0,.68 -7,.9 7,1.12 -7,1.34 7,1.56 0|u 0 0,.14 0,.3 44,.44 62,.56 57,.68 63,.78 57,.9 63,1.0 57,1.12 63,1.22 57,1.34 63,1.44 57,1.6 70,1.74 78,1.84 52,1.92 0"
                                + "|R 0 " + R0 + ",.16 " + R0 + ",.36 -5 6 7,.7 3 6 11,1.05 -5 6 7,1.4 3 6 11,1.7 -10 6 12,1.86 -8 6 8,1.92 -12 9 0,2.15 -12 9 0,2.45 " + R0 + "|L 0 " + F0 + ",.16 " + F0 + ",.36 3 -6 11,.7 -5 -6 7,1.05 3 -6 11,1.4 -5 -6 7,1.7 8 -6 15,1.86 9 -6 12,1.92 14 -9 0,2.15 14 -9 0,2.45 " + F0),
                            Guns = C("c 0 0|n 0 0|h 0 " + Gr + ",1.7 0 26 46,1.92 -10 28 40,2.15 -6 26 34,2.45 " + Gr + "|b 0 " + Br + ",1.7 100 40,1.92 125 38,2.15 80 30,2.45 " + Br + "|l 0 " + Gl + ",1.7 0 -26 46,1.92 -10 -28 40,2.15 -6 -26 34,2.45 " + Gl + "|B 0 " + Bl + ",1.7 -100 40,1.92 -125 38,2.15 -80 30,2.45 " + Bl + "|e 0 0|E 0 0"),
                            Base = t => V(262f * (0.75f * L(t, 0.4f, 1.62f) + 0.25f * S(t, 0.36f, 1.7f)) + 34f * S(t, 1.7f, 1.92f), 0f, 0f),
                        };
                        // each foot: where it stands, from when
                        var stepT = new[] { new[] { 0.68f, 1.12f, 1.56f }, new[] { 0.9f, 1.34f } }; var stepX = new[] { new[] { 96f, 190f, 284f }, new[] { 142f, 238f } };
                        for (int s = -1; s <= 1; s += 2)
                        {
                            int q = s; var ts = stepT[s < 0 ? 0 : 1]; var xs = stepX[s < 0 ? 0 : 1];
                            Func<float, Vector3> foot = t => { Vector3 at = V(4f - q * 20f, q * 26f, 0f); for (int i = 0; i < ts.Length; i++) { float a = ts[i] - 0.21f; at = Mix(at, V(xs[i], q * 27f, 0f), S(t, a, ts[i])) + V(0f, 0f, 34f * Hop(t, a, ts[i])); } return at; };
                            Func<float, AmmoMock.Fix?> fix = t => On(t, 0.06f, 1.8f) ? Leg(foot(t), m.Base(t), 14f, q, S(t, 0.06f, 0.15f) * (1f - S(t, 1.68f, 1.78f))) : (AmmoMock.Fix?)null;
                            if (s > 0) m.FixR = fix; else m.FixL = fix;
                            for (int i = 0; i < ts.Length; i++) m.Hits.Add(H(ts[i], xs[i], q * 27f, 40f, 0f, 34f, 0.035f, 5f, 0f, 's'));
                            for (int i = 0; i < ts.Length; i++)
                            {
                                float go = ts[i], x = xs[i], y = q * 27f;
                                for (int k = 0; k < 2; k++) { Vector3 at = V(x + (k == 0 ? -13f : 17f), y + q * (k == 0 ? -7f : 9f), 0f), d = (at - V(x, y, 0f)).normalized; m.Foes.Add(F(t => at + d * (26f * Out(t, go, go + 0.3f)) + V(0f, 0f, 22f * Hop(t, go, go + 0.28f)), go)); }
                            }
                        }
                        foreach (var a in new[] { V(330f, -20f, 0f), V(344f, 26f, 0f), V(362f, 0f, 0f) }) { Vector3 at = a, d = (a - V(314f, 0f, 0f)).normalized; m.Foes.Add(F(t => at + d * (42f * Out(t, 1.92f, 2.3f)) + V(0f, 0f, 36f * Hop(t, 1.92f, 2.24f)), 1.92f)); }
                        m.Hits.Add(H(1.92f, 316f, 0f, 80f, 0f, 66f, 0.13f, 12f, 0f, 's', true));
                        return m;
                    }

                // ---- Alt: Cymbals. Both rifle arms shoot out either side of a crowd, and shut on it ----
                case "cymbals":
                    {
                        m = new AmmoMock
                        {
                            Len = 1.7f, Look = new V2(92f, -4f), Zoom = 3.6f,
                            Body = C("h 0 " + H0 + ",.12 " + Hk + ",.22 6 20 30,.34 14 25 32,.52 12 26 34,.62 24 5 28,.8 23 6 27,1.2 14 9 25,1.55 " + H0 + "|b 0 " + B0 + ",.12 " + Bk + ",.34 40 10,.52 60 10,.62 -30 5,.8 -30 5,1.55 " + B0 + "|l 0 " + L0 + ",.12 " + Lk + ",.22 6 -20 30,.34 14 -25 32,.52 12 -26 34,.62 24 -3 28,.8 23 -4 27,1.2 14 -9 25,1.55 " + L0
                                + "|c 0 5,.16 11,.26 8,.36 8,.52 9,.62 10,.8 9,1.2 6,1.55 5|n 0 10,.18 -10,.3 24,.5 4,.62 32,.8 28,1.2 12,1.55 10|w 0 0,2 0|R 0 " + R0 + ",.2 -12 11 0,1.2 -12 11 0,1.5 " + R0 + "|L 0 " + F0 + ",.18 4 -9 0,.24 10 -9 5,.3 16 -10 0,1.2 16 -10 0,1.5 " + F0),
                            Guns = C("c 0 0|n 0 0|h 0 " + Gr + ",.2 -12 26 30,1.0 10 24 30,1.55 " + Gr + "|b 0 " + Br + ",.2 10 6,1.0 10 14,1.55 " + Br + "|l 0 " + Gl + ",.2 -12 -26 30,1.0 10 -24 30,1.55 " + Gl + "|B 0 " + Bl + ",.2 -10 6,1.0 -10 14,1.55 " + Bl + "|e 0 0,.22 0,.24 .5,.42 .5,.46 0,.51 0,.53 1,.64 1,.7 0|E 0 0,.22 0,.24 .5,.42 .5,.46 0,.51 0,.53 1,.64 1,.7 0"),
                            Base = t => V(8f * S(t, 0.2f, 0.3f), 0f, 0f),
                        };
                        Func<float, float> wide = t => 24f + 74f * Out(t, 0.23f, 0.42f) - 87f * In(t, 0.5f, 0.62f), far_ = t => 46f + 138f * Out(t, 0.22f, 0.4f) - 122f * S(t, 0.8f, 1.02f);
                        m.FixR = t => On(t, 0.2f, 1.06f) ? Fx(V(far_(t), wide(t), 24f), 14f * (1f - S(t, 0.42f, 0.6f)), 0f, S(t, 0.2f, 0.26f) * (1f - S(t, 0.95f, 1.05f))) : (AmmoMock.Fix?)null;
                        m.FixL = t => On(t, 0.2f, 1.06f) ? Fx(V(far_(t), -wide(t), 24f), -14f * (1f - S(t, 0.42f, 0.6f)), 0f, S(t, 0.2f, 0.26f) * (1f - S(t, 0.95f, 1.05f))) : (AmmoMock.Fix?)null;
                        var at = new[] { V(150f, -66f, 0f), V(176f, -40f, 0f), V(158f, -14f, 0f), V(178f, 14f, 0f), V(154f, 38f, 0f), V(172f, 68f, 0f) };
                        for (int i = 0; i < at.Length; i++)
                        {
                            int k = i; float s = Mathf.Sign(at[k].y), go = 0.5f; while (go < 0.62f && wide(go) > Mathf.Abs(at[k].y) + 8f) go += 0.002f; float hit = go; Vector3 mid = V(154f + 9f * (k % 3 - 1) * 1.5f, s * (4f + 9f * (k % 2)), 0f);
                            m.Foes.Add(F(t => t < 0.5f ? at[k] : t < 0.62f ? V(at[k].x, s * Mathf.Min(Mathf.Abs(at[k].y), Mathf.Max(Mathf.Abs(mid.y), wide(t) - 8f)), 0f) : Mix(V(at[k].x, mid.y, 0f), V(mid.x, mid.y * 1.6f, 0f), Out(t, 0.62f, 0.9f)) + V(0f, 0f, 40f * Hop(t, 0.62f, 1.02f)), hit));
                            if (Mathf.Abs(at[k].y) > 20f) m.Hits.Add(H(hit, at[k].x, at[k].y + s * 6f, 0.7f, s > 0f ? -1.57f : 1.57f, 12f, 0.006f, 2f));
                        }
                        m.Hits.Add(H(0.62f, 160f, 0f, 2f, 0f, 46f, 0.14f, 11f, 24f)); m.Hits.Add(H(0.6205f, 160f, 0f, 76f, 0f, 0f, 0f, 0f, 0f, 's'));
                        return m;
                    }
            }
            throw new Exception("no such move: " + id);
        }
    }

    public partial class ArenaApp
    {
        public static AmmoMock OaNow;
        public static float OaT, OaReal;
        public static V2 OaHome;
        const float OaGunSize = 1.2f;  // the rifles a little bigger than today's: they are what it hits with
        readonly KtBody oaBody = new KtBody();
        readonly float[] oaV = new float[KtN], oaG = new float[KtN];
        static readonly Rgba OaCyan = new Rgba(0.25f, 0.88f, 0.91f), OaGold = new Rgba(1f, 0.76f, 0.24f), OaSpark = new Rgba(1f, 0.8f, 0.42f);
        Rgba oaCol = new Rgba(0.25f, 0.88f, 0.91f);  // the blow being drawn: a rifle's or the knife's

        static bool OaOn(Player p) => OaNow != null && p != null && p.Weapon != null && p.Weapon.Id == WeaponId.OutOfAmmo;

        /// The body `t` into the script.
        void OaPose(float t, float[] v)
        {
            for (int k = 0; k < KtN; k++)
                v[k] = OaNow.Body.At(k, t, 0f);
            float calm = Mathf.Sin(OaReal * 2.4f);
            v[KtHand + 2] += 0.4f * calm; v[KtLeft + 2] += 0.4f * calm; v[KtCrouch] += 0.35f * calm;
            float run = OaNow.Runs(t);
            if (run > 0f)
            {
                float ph = t * 24f;
                v[KtFootR] += 13f * run * Mathf.Sin(ph); v[KtFootR + 2] += 7f * run * Mathf.Max(0f, Mathf.Cos(ph));
                v[KtFootL] -= 13f * run * Mathf.Sin(ph); v[KtFootL + 2] += 7f * run * Mathf.Max(0f, -Mathf.Cos(ph));
            }
        }

        /// Its pose this frame, as KatanaMoves.cs asks for it.
        KtBody OaK(Player p)
        {
            var k = oaBody;
            k.Weapon = p.Weapon.Id;
            OaPose(OaT, k.Now);
            if (feel.TryGetValue(p.Id, out var speed))
                speed.GhostN = 0;
            k.Stepped = true; k.Walks = false; k.Legs = 9f; k.At = KtClock - 1f; k.LegsOn = 1f; k.Clock = KtClock; k.Path.Clear();
            return k;
        }

        // the arena's px (from the player's place) and the figure's own frame
        static Vector3 OaFig(float[] v, Vector3 px, float u)
        {
            var hips = new Vector3(0f, 0f, KtHips);
            return KtUnturn(v, px / u - hips - new Vector3(0f, 0f, v[KtUp])) + hips;
        }
        static Vector3 OaOut(float[] v, Vector3 fig, float u)
        {
            var d = KtTurn(v, fig - new Vector3(0f, 0f, KtHips));
            return new Vector3(d.x, d.y, d.z + KtHips + v[KtUp]) * u;
        }

        static float OaFar(float club) => (club < 0.5f ? 20.5f : 28f) * SdK * OaGunSize;  // from the mount to the rifle's far end

        /// A rifle at `t` (`s` 1 the right): its mount, the way its far end points, both in the figure's frame, how it's held and its light.
        void OaGun(float[] v, float t, int s, float u, out Vector3 at, out Vector3 way, out float club, out float lit)
        {
            var c = OaNow.Guns;
            for (int k = 0; k < KtN; k++)
                oaG[k] = c.At(k, t, 0f);
            float calm = 0.5f * Mathf.Sin(OaReal * 2.4f + s);
            at = KtV(oaG, s > 0 ? KtHand : KtLeft) + new Vector3(0f, 0f, calm);
            way = s > 0 ? KtWay(oaG[KtBlade], oaG[KtBlade + 1]) : KtWay(oaG[TmBlade], oaG[TmBlade + 1]);
            club = s > 0 ? oaG[KtCrouch] : oaG[KtLean]; lit = s > 0 ? oaG[KtCut] : oaG[TmCut];
            var fix = s > 0 ? OaNow.FixR(t) : OaNow.FixL(t);
            if (fix == null || fix.Value.W <= 0f)
                return;
            var f = fix.Value;
            Vector3 d = KtUnturn(v, KtWay(f.Round, f.Up)), to = OaFig(v, f.Tip - OaNow.Base(t), u) - d * OaFar(club);
            at = Vector3.Lerp(at, to, f.W); way = Vector3.Lerp(way, d, f.W);
            way = way.sqrMagnitude < 0.01f ? d : way.normalized;
        }

        void OaPart(string part, Vector3 at, Vector3 x, Vector3 z, float scale, float sx, Rgba hot = default(Rgba))
        {
            var g = WpFind(part, Kit.Soldier);
            if (g == null)
                return;
            BmPlace(at, x, z);
            bmScale = scale; bmTint = Rgba.White; bmHot = hot;
            BmDraw(g.M.Part(part, BmLevel), sx, 0f);
            bmHot = default(Rgba);
        }

        /// A rifle arm: a shoulder, an elbow and the mount; stretched out it's a lattice of short links.
        void OaArm(Vector3 pad, Vector3 mount, Vector3 way, int s)
        {
            Vector3 d = mount - pad, dir = d.normalized;
            float len = d.magnitude;
            int n = Mathf.Max(2, Mathf.CeilToInt(len / 24f));
            Vector3 was = pad, bend = new Vector3(-0.5f, s * 0.75f, 0.75f);
            bend = (bend - dir * Vector3.Dot(bend, dir)).normalized;
            float k = SdK * (n > 2 ? 1.12f : 1f), slack = n == 2 ? Mathf.Sqrt(Mathf.Max(9f, 23f * 23f - len * len * 0.25f)) : 5.5f;
            OaPart("MechJoint", pad, Vector3.right, Vector3.forward, SdK * 1.1f, 1f);
            for (int i = 1; i <= n; i++)
            {
                Vector3 q = i == n ? mount : pad + d * ((n == 2 ? 0.46f : (float)i / n)) + bend * (n == 2 ? slack : i % 2 == 1 ? slack : -slack);
                Vector3 l = q - was;
                OaPart("MechArm", was, l, bend, k, l.magnitude / (10f * k));
                OaPart("MechJoint", q, l, bend, k * (i == n ? 0.9f : 1f), 1f);
                was = q;
            }
            OaPart("MechMount", mount, way, Vector3.forward, SdK * OaGunSize, 1f);
        }

        /// The whole Soldier: the figure in its pose, the arms and rifles, the knife.
        bool OaSoldier(Player p, float r, float t, Rgba col)
        {
            EngFrame(p.Disp, p.Aim, r, t, col.A, p.Flash > 0f ? 0.85f : 0f);
            if (!PvModelBegin(mO))
                return false;
            float unit = mU, u = p.Def.BodyR / 18f * MsHeroU;
            MsBeginHere(unit * M3Scale, MsHeroEdge(p.Def.Color));
            HeroLean(p);
            msCast = true;
            var v = OaK(p).Now;
            int role = Mathf.Min((int)p.Role, 2);
            Vector3 blade = KtWay(v[KtBlade], v[KtBlade + 1]), rh = KtV(v, KtHand), lh = KtV(v, KtLeft);
            mU = unit * MsHeroU;
            heroRodR = blade; heroRodL = new Vector3(0.3f, 0f, 0.95f); heroTwist = float.NaN; heroBrace = 0f; heroElbowR = Vector3.zero; sdOn = false; sdMoveNow = null;
            var body = WpBodyOf(p.Id);
            if (body.R.sqrMagnitude > 1f)  // (no further than the arms go)
            {
                rh = body.R + Vector3.ClampMagnitude(rh - body.R, 27f); lh = body.L + Vector3.ClampMagnitude(lh - body.L, 27f);
            }
            MsHero(p, role, rh, lh, true, true, t);
            heroRodL = heroRodR = Vector3.right;
            mU = unit * MsHeroU;
            msGloss = 0.7f; m3Bias = 0f;
            Vector3 glowAt = Vector3.zero; float heat = OaNow.Heat(OaT);
            for (int s = 1; s >= -1; s -= 2)
            {
                OaGun(v, OaT, s, u, out var at, out var way, out float club, out float lit);
                Vector3 pad = (s > 0 ? body.R : body.L) + new Vector3(-3f, s * 1.5f, 4.5f);
                OaArm(pad, at, way, s);
                Vector3 side = Vector3.Cross(Vector3.forward, way);
                side = side.sqrMagnitude < 0.02f ? Vector3.up : side.normalized;
                Vector3 up = Vector3.Cross(way, side); float a = club * MathX.Pi;
                Vector3 x = way * Mathf.Cos(a) + up * Mathf.Sin(a), z = up * Mathf.Cos(a) - way * Mathf.Sin(a);
                const float k = SdK * OaGunSize;
                Rgba hot = heat > 0f ? new Rgba(1f, 0.45f, 0.12f, 0.8f * heat) : lit > 0.05f ? OaCyan.WithAlpha(0.35f * Mathf.Min(1f, lit)) : default(Rgba);
                OaPart("TwinRifle", at - x * (17f * k * Mathf.Clamp01(club)), x, z, k, 1f, hot);
            }
            var loose = OaNow.Knife(OaT);
            Vector3 kx = blade, kz = Vector3.Cross(blade, Vector3.up), ko = rh;
            if (kz.sqrMagnitude < 0.05f) kz = Vector3.forward;
            if (loose != null)
            {
                var l = loose.Value;
                ko = OaFig(v, new Vector3(l.x, l.y, l.z), u);
                float a = l.w * Mathf.Deg2Rad;
                kx = KtUnturn(v, new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a))); kz = KtUnturn(v, Vector3.up);
            }
            float cut = v[KtCut];
            OaPart("AmmoKnife", ko, kx, kz, SdK * 1.25f, 1f);
            OaPart("AmmoKnifeBlade", ko, kx, kz, SdK * 1.25f, 1f, cut > 0.05f ? OaGold.WithAlpha(0.75f * Mathf.Min(1f, cut)) : default(Rgba));
            float shell = OaNow.Shells(OaT);
            if (shell > 0f)
                foreach (var h in new[] { rh, lh })
                {
                    MsLimb(h + new Vector3(0f, 0f, 1f), h + new Vector3(3f, 0f, 6.5f) * shell, 1.9f, 1.9f, new Rgba(0.85f, 0.2f, 0.16f), 9);
                    MsLimb(h + new Vector3(-1f, 0f, -0.6f), h + new Vector3(0f, 0f, 1f), 2.1f, 2.1f, OaGold, 9);
                }
            msCast = false;
            MsEnd(MsHeroKey(p.Id, 0), p.Aim, Time.frameCount);
            PvModelEnd();
            return true;
        }

        // --- The light and the blows ---------------------------------------------------------------------------------------------

        const float OaLife = 0.17f;
        static readonly Rgba OaPale = new Rgba(0.96f, 0.98f, 1f), OaInk = new Rgba(0.03f, 0.03f, 0.05f), OaShot = new Rgba(1f, 0.42f, 0.28f);
        readonly List<KtPath> oaPath = new List<KtPath>();

        static Vector3 OaArena(Vector3 px, V2 dir, V2 side) => new Vector3(OaHome.X + dir.X * px.x + side.X * px.y, OaHome.Y + dir.Y * px.x + side.Y * px.y, Mathf.Max(1.5f, px.z));

        /// What a rifle (1, -1) or the knife (0) left in the air in the last moments, from the script itself.
        void OaTrail(Player p, int s, V2 dir, V2 side, float u, bool glow)
        {
            var m = OaNow;
            oaPath.Clear();
            const float dt = 1f / 600f;
            for (int i = Mathf.CeilToInt(OaLife / dt); i >= 0; i--)
            {
                float age = i * dt, t = m.Script(OaReal - age);
                if (OaReal - age < 0f)
                    continue;
                float lit = s == 0 ? m.Body.At(KtCut, t, 0f) : m.Guns.At(s > 0 ? KtCut : TmCut, t, 0f);
                if (lit <= 0.02f && oaPath.Count == 0)
                    continue;
                OaPose(t, oaV);
                Vector3 a, b;
                if (s == 0)
                {
                    if (m.Knife(t) != null) lit = 0f;
                    Vector3 way = KtWay(oaV[KtBlade], oaV[KtBlade + 1]), h = KtV(oaV, KtHand);
                    a = h + way * 6f; b = h + way * 38f;
                }
                else
                {
                    OaGun(oaV, t, s, u, out var at, out var way, out float club, out _);
                    a = at + way * 8f; b = at + way * (OaFar(club) + 5f);
                }
                Vector3 off = m.Base(t), pa = OaArena(OaOut(oaV, a, u) + off, dir, side), pb = OaArena(OaOut(oaV, b, u) + off, dir, side);
                if (i > 0 && oaPath.Count > 0 && (pb - oaPath[oaPath.Count - 1].Tip).sqrMagnitude < 9f && (pa - oaPath[oaPath.Count - 1].In).sqrMagnitude < 9f)
                    continue;
                oaPath.Add(new KtPath { In = pa, Tip = pb, T = KtClock - age, E = lit });
            }
            if (oaPath.Count < 2)
                return;
            EfBegin(p.Disp);
            Rgba col = s == 0 ? OaGold : OaCyan, deep = s == 0 ? new Rgba(0.6f, 0.22f, 0.04f) : new Rgba(0.05f, 0.25f, 0.45f);
            for (int i = 1; i < oaPath.Count; i++)
            {
                KtPath a = oaPath[i - 1], b = oaPath[i];
                float x = a.E * Mathf.Clamp01(1f - (KtClock - a.T) / OaLife), y = b.E * Mathf.Clamp01(1f - (KtClock - b.T) / OaLife);
                if (x + y < 0.01f)
                    continue;
                KtSlice(a, b);
                if (glow)
                {
                    TmStrip(Vector3.Lerp(a.In, a.Tip, 0.4f), Vector3.Lerp(b.In, b.Tip, 0.4f), b.Tip, a.Tip, col.WithAlpha(0f), col.WithAlpha(0f), col.WithAlpha(0.35f * y), col.WithAlpha(0.35f * x));
                    continue;
                }
                TmStrip(a.In, b.In, b.Tip, a.Tip, deep.WithAlpha(0.04f * x), deep.WithAlpha(0.04f * y), col.WithAlpha(0.6f * y), col.WithAlpha(0.6f * x));
                TmStrip(Vector3.Lerp(a.In, a.Tip, 0.9f), Vector3.Lerp(b.In, b.Tip, 0.9f), b.Tip, a.Tip, OaPale.WithAlpha(0.2f * x), OaPale.WithAlpha(0.2f * y), OaPale.WithAlpha(0.95f * y), OaPale.WithAlpha(0.95f * x));
            }
            EfEnd();
        }

        void OaFx(bool glow)
        {
            if (OaNow == null)
                return;
            var p = game.Players.Values.FirstOrDefault(OaOn);
            if (p == null)
                return;
            var m = OaNow;
            float u = p.Def.BodyR / 18f * MsHeroU;
            KtAxes(p.Aim, out V2 dir, out V2 side);
            for (int s = -1; s <= 1; s++)
                OaTrail(p, s, dir, side, u, glow);
            foreach (var b in m.Balls)
            {
                var at = b.At(OaT);
                if (at == null)
                    continue;
                Vector3 q = OaArena(at.Value, dir, side); var was = b.At(OaT - 0.02f); V2 c = new V2(q.x, q.y); bool ours = b.Ours(OaT);
                Rgba col = ours ? OaCyan : OaShot;
                EfBegin(c, q.z);
                if (glow)
                    EfPuff(c, q.z, 13f, col.WithAlpha(0.5f));
                else
                {
                    if (was != null)
                    {
                        Vector3 w = OaArena(was.Value, dir, side); w = q + (w - q) * 1.6f;
                        EfBar(q, w, 4.4f, 0.4f, col.WithAlpha(0.8f), col.WithAlpha(0f));
                    }
                    EfBall(c, q.z, 5.4f, col, 10);
                    EfBall(c, q.z + 0.6f, 2.6f, Rgba.White.Mix(col, 0.35f), 8);
                }
                EfEnd();
            }
            foreach (var h in m.Hits)
            {
                float a = OaReal - m.Real(h.T);
                if (OaT < h.T || a < 0f || a > 1.4f)
                    continue;
                Vector3 at = OaArena(h.At, dir, side);
                float way = (dir * Mathf.Cos(h.Dir) + side * Mathf.Sin(h.Dir)).Angle; int seed = (int)(h.T * 977f);
                V2 c = new V2(at.x, at.y);
                oaCol = h.Gold ? OaGold : OaCyan;
                EfBegin(c, Mathf.Max(6f, at.z));
                switch (h.Kind)
                {
                    case 'h': OaHit(at, way, h.Size, a, seed, glow); break;
                    case 'b': OaStop(at, way, a, seed, false, glow); break;
                    case 's': OaSlam(c, h.Size, a, seed, glow); break;
                    case 'w': OaWave(c, h.Size, a, glow); break;
                    case 'c': OaCone(c, way, h.Size, a, seed, glow); break;
                    case 'f': OaBlast(at, way, h.Size, a, seed, glow); break;
                    default: OaLine(c, way, h.Size, a, seed, glow); break;
                }
                EfEnd();
            }
        }

        /// Both barrels at once: a white muzzle, tongues of fire out ahead, burning flecks, then smoke rolling after it.
        void OaBlast(Vector3 at, float dir, float r, float a, int seed, bool glow)
        {
            V2 c = new V2(at.x, at.y), d = V2.FromAngle(dir);
            float u = a / 0.26f; Rgba fire = new Rgba(1f, 0.5f, 0.12f), hot = new Rgba(1f, 0.86f, 0.45f);
            if (glow)
            {
                if (u < 1f)
                {
                    EfPuff(c + d * 14f, at.z, 62f * (1f - 0.4f * u), hot.WithAlpha(0.9f * (1f - u)));
                    EfPuff(c + d * (r * 0.5f * KnUp(u)), at.z, r * 0.42f, fire.WithAlpha(0.6f * (1f - u)));
                }
                return;
            }
            for (int i = 0; i < 12; i++)  // the smoke
            {
                float v = Mathf.Clamp01((a - 0.04f) / 0.95f), g = dir + 0.5f * EfNoise(seed + i * 3);
                if (v > 0f && v < 1f)
                    EfPuff(c + V2.FromAngle(g) * (12f + r * (0.25f + 0.6f * Mathf.Abs(EfNoise(seed + i * 7))) * KnUp(v)), at.z + 22f * v, 8f + 17f * v, new Rgba(0.36f, 0.34f, 0.36f, 0.42f * (1f - v)));
            }
            if (u < 1f)
            {
                float grow = KnUp(u * 1.8f), fade = 1f - u;
                for (int i = 0; i < 15; i++)
                {
                    float g = dir + 0.52f * EfNoise(seed + i * 5), len = r * (0.6f + 0.4f * Mathf.Abs(EfNoise(seed + i * 11))) * grow, z = at.z + 16f * EfNoise(seed + i * 13) * grow;
                    V2 e = V2.FromAngle(g), s0 = c + e * (len * u * 0.75f), s1 = c + e * len;
                    EfBar(new Vector3(s0.X, s0.Y, at.z), new Vector3(s1.X, s1.Y, Mathf.Max(2f, z)), 13f * fade, 1.5f, (i % 3 == 0 ? Rgba.White : hot).WithAlpha(0.95f * fade), fire.WithAlpha(0.15f * fade));
                }
                EfPuff(c + d * 8f, at.z, 24f * fade, Rgba.White.WithAlpha(fade));
                EfWave(c - d * 12f, 30f + r * KnUp(u), 34f * fade, hot.WithAlpha(0.7f * fade), 30, dir - 0.6f, 1.2f, 0.2f);
            }
            for (int i = 0; i < 26 && a < 0.6f; i++)
            {
                float g = dir + 0.6f * EfNoise(seed + i * 17), sp = 260f + 300f * Mathf.Abs(EfNoise(seed + i * 19)), z = at.z + (50f * EfNoise(seed + i * 23) + 40f) * a - 260f * a * a;
                V2 e = V2.FromAngle(g), q = c + e * (sp * a * (1f - 0.5f * a));
                if (z > 1f)
                    EfBar(new Vector3(q.X, q.Y, z), new Vector3(q.X - e.X * 12f, q.Y - e.Y * 12f, z), 2.2f * (1f - a / 0.6f), 0.3f, hot.WithAlpha(1f), fire.WithAlpha(0f));
            }
        }

        /// A blow: a white core, spikes the way it went, sparks off steel.
        void OaHit(Vector3 at, float dir, float k, float a, int seed, bool glow)
        {
            float life = 0.2f + 0.08f * k, u = a / life;
            V2 c = new V2(at.x, at.y);
            Vector3 way = new Vector3(Mathf.Cos(dir), Mathf.Sin(dir), 0f), across = new Vector3(-way.y, way.x, 0f), up = Vector3.forward;
            if (a < 0.5f && !glow)
                for (int i = 0; i < 12; i++)
                {
                    float sp = 90f + 170f * Mathf.Abs(EfNoise(seed + i * 3)), vz = 60f + 90f * EfNoise(seed + i * 5), z = at.z + vz * a - 430f * a * a;
                    if (z < 1f)
                        continue;
                    V2 w = V2.FromAngle(dir + 1.1f * EfNoise(seed + i * 7)), q = c + w * (sp * a * k);
                    float back = 0.035f * sp * k, fall = (vz - 860f * a) * 0.035f;
                    EfBar(new Vector3(q.X, q.Y, z), new Vector3(q.X - w.X * back, q.Y - w.Y * back, Mathf.Max(0.5f, z - fall)), 2f * (1f - a / 0.5f), 0.3f, OaPale.Mix(OaSpark, Mathf.Clamp01(a * 6f)).WithAlpha(1f), OaSpark.WithAlpha(0f));
                }
            if (u >= 1f)
                return;
            float fade = (1f - u) * (1f - u), grow = KnUp(u * 1.4f);
            if (glow)
            {
                EfPuff(c, at.z, (15f + 24f * grow) * k, oaCol.WithAlpha(0.55f * fade));
                return;
            }
            EfPuff(c, at.z, (12f - 6f * u) * k, OaPale.WithAlpha(0.95f * fade));
            for (int i = 0; i < 8; i++)
            {
                float g = i * MathX.Tau / 8f + EfNoise(seed + i), w = 0.5f + 0.5f * EfNoise(seed + i * 3);
                Vector3 d = (way * (1.1f + 0.4f * EfNoise(seed + i * 7)) + (across * Mathf.Cos(g) + up * Mathf.Sin(g)) * w * 1.2f).normalized;
                float l0 = (5f + 28f * grow) * k, l1 = l0 + (18f + 8f * EfNoise(seed + i * 13)) * k * (1f - u);
                Vector3 p = at + d * l0, q = at + d * l1;
                if (p.z > 0f && q.z > 0f)
                    EfBar(p, q, 3.2f * k * (1f - u), 0.4f, OaPale.WithAlpha(fade), oaCol.WithAlpha(fade));
            }
        }

        /// A shot stopped on the light: a ripple on it and a few sparks.
        void OaStop(Vector3 at, float dir, float a, int seed, bool soaked, bool glow)
        {
            float u = a / 0.24f;
            if (u >= 1f)
                return;
            V2 c = new V2(at.x, at.y);
            Rgba col = soaked ? OaGold : oaCol;
            if (glow)
            {
                EfPuff(c, at.z, 10f + 14f * u, col.WithAlpha(0.7f * (1f - u)));
                return;
            }
            Vector3 across = new Vector3(-Mathf.Sin(dir), Mathf.Cos(dir), 0f), up = Vector3.forward;
            float r = 4f + 15f * KnUp(u);
            Vector3 was = at + across * r;
            for (int i = 1; i <= 14; i++)
            {
                float g = i * MathX.Tau / 14f; Vector3 q = at + (across * Mathf.Cos(g) + up * Mathf.Sin(g)) * r;
                EfBar(was, q, 2.6f * (1f - u), 2.6f * (1f - u), OaPale.WithAlpha(1f - u), col.WithAlpha(1f - u));
                was = q;
            }
            EfPuff(c, at.z, 8f * (1f - u), OaPale.WithAlpha(1f - u));
        }

        /// The floor struck: cracks lit from under, a wave standing on it, slabs and dust.
        void OaSlam(V2 at, float r, float a, int seed, bool glow)
        {
            float u = Mathf.Clamp01(a / 0.36f), grow = KnUp(u), fade = 1f - u, cool = Mathf.Clamp01(1f - (a - 0.5f) / 0.8f);
            if (glow)
            {
                EfPuff(at, 6f, r * (0.35f + 0.4f * grow), oaCol.WithAlpha(0.7f * fade * fade));
                EfWave(at, r * grow, 24f * fade + 4f, oaCol.WithAlpha(0.45f * fade));
                return;
            }
            EfDown();
            Circle(at, r * 0.4f * KnUp(a / 0.08f), OaInk.WithAlpha(0.55f * cool), 28);
            for (int i = 0; i < 9; i++)
                OaCrack(at, i * MathX.Tau / 9f + 0.3f * EfNoise(seed + i), r * (0.75f + 0.25f * EfNoise(seed + i * 5)) * KnUp(a / 0.1f), 4, 4.4f, seed + i * 9, a, cool);
            EfUp();
            if (u < 1f)
            {
                EfWave(at, r * grow, 26f * fade + 5f, oaCol.WithAlpha(0.9f * fade));
                EfWave(at, r * grow * 0.97f, 11f * fade + 3f, OaPale.WithAlpha(fade));
            }
            for (int i = 0; i < 10; i++)
            {
                float g = i * MathX.Tau / 10f + 0.4f * EfNoise(seed + i * 5), v = Mathf.Clamp01(a / 0.75f);
                if (v < 1f)
                    EfPuff(at + V2.FromAngle(g) * (r * (0.35f + 0.6f * KnUp(v))), 5f + 13f * v, r * (0.12f + 0.13f * v), new Rgba(0.55f, 0.57f, 0.64f, 0.28f * (1f - v)));
            }
            for (int i = 0; i < 12; i++)
            {
                float g = i * MathX.Tau / 12f + 0.4f * EfNoise(seed + i * 7), sp = 0.75f + 0.35f * EfNoise(seed + i * 11);
                OaSlab(at + V2.FromAngle(g) * (r * (0.2f + 1.3f * a) * sp), (150f * a - 330f * a * a) * (0.8f + 0.35f * EfNoise(seed + i * 17)) * Mathf.Min(1.3f, r / 80f), 2.6f + 1.8f * sp, seed + i, a);
            }
        }

        /// The end of a spin: a ring of air, and the floor left whole.
        void OaWave(V2 at, float r, float a, bool glow)
        {
            float u = Mathf.Clamp01(a / 0.4f), grow = KnUp(u), fade = 1f - u;
            if (u >= 1f)
                return;
            for (int i = 0; i < (glow ? 1 : 3); i++)
                EfWave(at, r * grow * (1f - 0.16f * i), (glow ? 30f : 20f - 6f * i) * fade + 2f, (i == 1 ? OaPale : i == 2 ? OaGold : oaCol).WithAlpha((glow ? 0.45f : 0.85f - 0.2f * i) * fade));
        }

        void OaSlab(V2 at, float z, float size, int seed, float a)
        {
            if (z < 0f || a > 0.7f)
                return;
            EfUp(z + 3f);
            EfRock(at, size, seed, new Rgba(0.09f, 0.1f, 0.14f), new Rgba(0.27f, 0.29f, 0.36f), new Rgba(0.56f, 0.6f, 0.7f), oaCol.WithAlpha(0.6f), 1f);
        }

        void OaCrack(V2 at, float g, float len, int n, float wide, int seed, float a, float cool)
        {
            V2 was = at;
            for (int k = 1; k <= n; k++)
            {
                V2 q = at + V2.FromAngle(g + 0.16f * EfNoise(seed + k)) * (len * k / n);
                Line(was, q, wide * (1f - 0.8f * k / n), OaInk.WithAlpha(0.85f * cool));
                if (a < 0.5f)
                    Line(was, q, wide * 0.4f * (1f - 0.8f * k / n), oaCol.WithAlpha(1f - a / 0.5f));
                was = q;
            }
        }

        /// Force let go of ahead: three walls of it one after another, wider as they go, and the floor's dust with them.
        void OaCone(V2 at, float dir, float r, float a, int seed, bool glow)
        {
            const float half = 0.86f;
            V2 o = at - V2.FromAngle(dir) * 30f;
            for (int i = 0; i < 3; i++)
            {
                float u = (a - 0.045f * i) / 0.34f;
                if (u <= 0f || u >= 1f)
                    continue;
                float g = 30f + r * KnUp(u), fade = 1f - u; Rgba col = i == 1 ? OaPale : i == 0 ? OaGold : oaCol;
                EfWave(o, g, (46f - 9f * i) * (0.5f + 0.5f * fade), col.WithAlpha((glow ? 0.4f : 0.85f) * fade), 34, dir - half, 2f * half, 0.2f);
            }
            if (glow)
            {
                EfPuff(at, 24f, 60f, OaGold.WithAlpha(0.7f * Mathf.Clamp01(1f - a / 0.2f)));
                return;
            }
            if (a < 0.14f)
                EfPuff(at, 24f, 26f * (1f - a / 0.14f) + 6f, OaPale.WithAlpha(1f - a / 0.14f));
            for (int i = 0; i < 16; i++)
            {
                float g = dir + half * EfNoise(seed + i * 3), u = a / 0.4f, sp = 0.65f + 0.35f * EfNoise(seed + i * 7);
                if (u >= 1f)
                    break;
                float d0 = 20f + r * sp * KnUp(u), d1 = d0 + 34f * (1f - u), z = 8f + 34f * Mathf.Abs(EfNoise(seed + i * 5));
                V2 p = o + V2.FromAngle(g) * d0, q = o + V2.FromAngle(g) * d1;
                EfBar(new Vector3(p.X, p.Y, z), new Vector3(q.X, q.Y, z), 0.4f, 2.8f * (1f - u), oaCol.WithAlpha(0f), (i % 3 == 0 ? OaGold : OaPale).WithAlpha(1f - u));
            }
            for (int i = 0; i < 11; i++)
            {
                float v = Mathf.Clamp01(a / 0.7f);
                if (v < 1f)
                    EfPuff(o + V2.FromAngle(dir + half * (i / 5f - 1f)) * (24f + r * 0.85f * KnUp(v)), 5f + 14f * v, 12f + 20f * v, new Rgba(0.55f, 0.57f, 0.64f, 0.26f * (1f - v)));
            }
        }

        /// The floor split ahead of a planted shield: one long crack, slabs thrown up along it as it runs.
        void OaLine(V2 at, float dir, float len, float a, int seed, bool glow)
        {
            V2 d = V2.FromAngle(dir), s = new V2(-d.Y, d.X);
            float run = Mathf.Clamp01(a / 0.16f), cool = Mathf.Clamp01(1f - (a - 0.5f) / 0.8f);
            for (int i = 0; i < 9; i++)
            {
                float f = (i + 0.5f) / 9f, b = a - 0.16f * f;
                if (b < 0f)
                    continue;
                V2 c = at + d * (len * f) + s * (6f * EfNoise(seed + i));
                float v = b / 0.3f, tall = (30f + 22f * f) * Mathf.Sin(MathX.Pi * Mathf.Clamp01(v * 0.8f + 0.2f)), w = 10f + 16f * f;
                if (glow)
                {
                    if (v < 1f)
                        EfPuff(c, 8f, 18f + 14f * f, oaCol.WithAlpha(0.45f * (1f - v)));
                    continue;
                }
                if (v < 1f)
                {
                    EfSheet(c - s * w, c + d * 5f, 0f, tall, OaPale.WithAlpha(1f - v), oaCol.WithAlpha(0f), d * 7f);
                    EfSheet(c + d * 5f, c + s * w, 0f, tall, OaPale.WithAlpha(1f - v), oaCol.WithAlpha(0f), d * 7f);
                }
                if (b < 0.6f)
                    EfPuff(c + s * (14f * EfNoise(seed + i * 3)), 5f + 20f * b, 8f + 24f * b, new Rgba(0.55f, 0.57f, 0.64f, 0.3f * (1f - b / 0.6f)));
                for (int k = -1; k <= 1; k += 2)
                    OaSlab(c + s * (k * (5f + 45f * b)) + d * (22f * b), (150f * b - 350f * b * b) * (0.8f + 0.3f * EfNoise(seed + i * 11 + k)), 2.8f + 2f * f, seed + i * 5 + k, b);
            }
            if (glow)
                return;
            EfDown();
            for (int k = -1; k <= 1; k++)
                OaCrack(at + d * (len * 0.16f * Mathf.Abs(k)), dir + 0.24f * k, (len * (k == 0 ? 1f : 0.7f)) * run, 7, k == 0 ? 7f : 4f, seed + k * 13, a, cool);
            EfUp();
        }
    }
}
