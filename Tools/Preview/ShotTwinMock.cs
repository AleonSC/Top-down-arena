using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// TWINMOCK=<id>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d; twinmock.sh runs it): a move of the Twin Rifle's rework acted out by the real figure, rifles and enemies in the real
// arena (TwinMock below). A mockup: nothing is played by the game's rules, no damage is dealt; Docs/TwinRifleRework.md says what each is. twinmock.sh compiles copies of three of
// the game's files that ask this one first, so the game itself has nothing of it.
static partial class Shot {
  static bool TwinMockClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("TWINMOCK"); if (env == null) return false;
    Func<string, string, string> var_ = (k, no) => Environment.GetEnvironmentVariable(k) ?? no;
    var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1; const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    var g = host.Game; g.Bot = false; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    var m = TwinMocks.Of(q[0]); V2 home = new V2(640f, 450f); foreach (var o in g.Players.Values.Where(p => p != me)) o.Pos = o.Disp = new V2(150f, 820f);
    me.Kit = Kit.Soldier; me.Role = Role.Dps; foreach (var pl in g.Players.Values) pl.Stats = new Stats(); me.Weapon = Defs.WeaponOf(WeaponId.TwinRifle); me.Role = me.Weapon.Role; me.Def = Defs.Get(me.Role); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f;
    foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    var foes = new List<Enemy>(); Func<EnemyType, V2, Enemy> put = (type, at) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; return e; };
    foreach (var f in m.Foes) foes.Add(put(EnemyType.Grunt, home + TwinMocks.XY(f.At(0f)))); var far = put(EnemyType.Brute, new V2(1500f, 80f));
    float zoom = float.Parse(var_("TMZOOM", m.Zoom.ToString(System.Globalization.CultureInfo.InvariantCulture)), System.Globalization.CultureInfo.InvariantCulture); int len = q.Length > 3 ? int.Parse(q[3]) : Mathf.RoundToInt(m.RealLen * 60f), from = q.Length > 2 ? int.Parse(q[2]) : 0, n = 0;
    var steps = new List<string>(); var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(1275f, 5f, 0f);
    ArenaApp.RgHome = home; ArenaApp.RgNow = m;
    for (int i = -30; i < len; i++) {
      float real = Mathf.Max(0f, i / 60f), t = m.Script(real); ArenaApp.RgT = t; ArenaApp.RgReal = real;
      g.State = MatchState.Fighting; me.InvulnT = 0f; me.Hp = me.MaxHp; me.Flash = 0f; me.FireCd = 1f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Bullets.Clear(); g.Effects.Clear();
      foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
      HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(220f, 0f) }; me.Pos = me.Disp = home + TwinMocks.XY(m.Base(t));
      me.InvulnT = 9f; Step(host); me.InvulnT = 0f; me.Flash = 0f; me.Pos = me.Disp = home + TwinMocks.XY(m.Base(t)); me.Aim = 0f; far.Pos = far.Disp = new V2(1500f, 80f); far.FireT = 99f;
      for (int k = 0; k < foes.Count; k++) {
        var e = foes[k]; var at = m.Foes[k].At(t); V2 xy = TwinMocks.XY(at); e.Pos = e.Disp = home + xy; e.Hp = e.MaxHp; e.FireT = 99f; e.FrozenT = e.FrostChillT = e.IceT = e.SlowT = 0f; e.StunT = t >= m.Foes[k].Stun ? 0.2f : 0f;
        e.AirFrom = 0f; e.AirMax = 0.96f; e.AirT = at.z <= 0.3f ? 0f : 0.96f * (1f - Mathf.Asin(Mathf.Clamp(at.z / 60.8f, 0f, 1f)) / MathX.Pi); e.Flash = 0f;
        foreach (var v in m.Hits) if (t >= v.T && real - m.Real(v.T) < 0.09f && (TwinMocks.XY(v.At) - xy).Length < v.Reach + e.Radius) e.Flash = 0.1f;
        foreach (var s in m.Shots) if (s.Seen && t >= s.T + s.Far / TwinMock.Speed && t < s.T + s.Far / TwinMock.Speed + 0.045f && (TwinMocks.XY(s.To) - xy).Length < e.Radius + 9f) e.Flash = 0.07f;
      }
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      V2 shake = V2.Zero; foreach (var v in m.Hits) { float a = real - m.Real(v.T); if (a >= 0f && a < 0.22f) shake += V2.FromAngle(a * 95f + v.T * 7f) * (v.Shake * (1f - a / 0.22f)); }
      foreach (var s in m.Shots) { float a = t - s.T; if (a >= 0f && a < 0.06f) shake += new V2(-1.1f * s.Size * (1f - a / 0.06f), 0f); }
      var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); set("camZoom", zoom); set("camFocus", home + (var_("TMBODY", "0") == "1" ? new V2(14f, -14f) + TwinMocks.XY(m.Base(t)) : m.Look + TwinMocks.XY(m.Base(t)) * m.Follow) - new V2(lean.X, -lean.Y) + shake); set("trauma", 0f);
      if (i >= from && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(var_("TMLABEL", "0") == "1" ? t.ToString("0.00") : ""); }
      else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames, {1} rounds", n, m.Shots.Count); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    /// A move of the mockup. Body: KatanaMoves.cs's pose language (h the right hand, l the left, the feet, the chest, the whole body). Guns: the same letters for the rifles: h where
    /// the right arm's mount is, b the way its rifle points; l B the left one's. In the figure's units (0.81 px), in the frame that turns, tips and lifts with the body. Everything
    /// else in px from where it began: x ahead, y to its right, z up.
    public sealed class TwinMock
    {
        public const float Speed = 1300f;  // px a second: a round
        internal ArenaApp.KtClip Body, Guns;
        public float Len, Zoom = 3f, Follow;  // Follow: how much of the body's own way the camera goes along
        public V2 Look = new V2(110f, -8f);
        public Func<float, Vector3> Base = t => Vector3.zero;
        public Func<float, int, Vector4> Aim = (t, s) => new Vector4(0f, 0f, 0f, 0f);       // where a rifle (1 the right, -1 the left) is pointed, and how firmly (w): overrides the clip
        public Func<float, int, Fix?> Reach = (t, s) => null;                 // a rifle's far end put somewhere in the arena, its arm stretched out to it
        public Func<float, float> Heat = t => 0f, Shiver = t => 0f, Charge = t => 0f, Step = t => 0f;
        public List<Foe> Foes = new List<Foe>(); public List<Hit> Hits = new List<Hit>(); public List<Shot> Shots = new List<Shot>(); public List<Prop> Props = new List<Prop>(); public List<Vent> Vents = new List<Vent>();
        public struct Fix { public Vector3 Tip; public float Round, Up, W; }
        public sealed class Foe { public Func<float, Vector3> At; public float Stun = 99f; }
        public sealed class Hit { public float T, Reach = 30f, Size = 1f, Dir, Stop = 0.04f, Shake = 3f; public Vector3 At; public char Kind = 'h'; public bool Gold; }  // h a blow, x a grenade going off, d dust off the floor, g the slug, r splinters raining on the floor
        public sealed class Shot { public float T, Size = 1f, Far, Kick = 1f; public int S; public Vector3 To, Muzzle, Mount, Way; public bool Seen, Gold, Past; }
        public sealed class Prop { public Func<float, Vector4?> At; public char Kind = 'm'; }  // m a magazine, g a grenade, b an enemy's shot; w: turned over (degrees)
        public struct Vent { public float From, To; public int S; }

        /// The move's own time, `real` s in: it holds a moment on each blow.
        public float Script(float real) { float t = real; foreach (var h in Hits) if (t > h.T) t = Mathf.Max(h.T, t - h.Stop); return t; }
        public float Real(float t) { float r = t; foreach (var h in Hits) if (h.T < t) r += h.Stop; return r; }
        public float RealLen => Real(Len);
    }

    public static class TwinMocks
    {
        public static V2 XY(Vector3 v) => new V2(v.x, v.y);  // (it looks along x: its right is down the screen)
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static float S(float t, float a, float b) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }
        static float L(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
        static float Out(float t, float a, float b) { float u = 1f - L(t, a, b); return 1f - u * u * u; }
        static float Hop(float t, float a, float b) => Mathf.Sin(MathX.Pi * L(t, a, b));
        static Vector3 Mix(Vector3 a, Vector3 b, float u) => a + (b - a) * u;
        static bool On(float t, float a, float b) => t >= a && t < b;
        static ArenaApp.KtClip C(string s) => new ArenaApp.KtClip(s);
        static string N(float f) => f.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
        static string K(float t, params float[] v) => "," + N(t) + " " + string.Join(" ", v.Select(N));
        static Vector4 To(Vector3 at, float w) => new Vector4(at.x, at.y, at.z, w);
        static TwinMock.Hit H(float t, float x, float y, float size = 1f, float dir = 0f, float reach = 20f, float stop = 0.04f, float shake = 2.5f, float z = 24f, char kind = 'h', bool gold = false) => new TwinMock.Hit { T = t, At = V(x, y, z), Size = size, Dir = dir, Reach = reach, Stop = stop, Shake = shake, Kind = kind, Gold = gold };
        static void Foe(TwinMock m, Func<float, Vector3> at, float stun = 99f) => m.Foes.Add(new TwinMock.Foe { At = at, Stun = stun });
        static void Fire(TwinMock m, float t, int s, Vector3 to, float size = 1f, bool past = false, bool gold = false, float kick = 1f) => m.Shots.Add(new TwinMock.Shot { T = t, S = s, To = to, Size = size, Past = past, Gold = gold, Kick = kick });
        static float Jig(int i, float k) => k * Mathf.Sin(i * 12.9898f + 4f) * Mathf.Cos(i * 4.137f);

        /// Someone shot at from `a` to `b`: pushed back a little all the while.
        static Func<float, Vector3> Pelted(float x, float y, float a, float b, float back = 14f, int seed = 0) => t => V(x + back * L(t, a, b) + (On(t, a, b) ? 1.1f * Mathf.Sin(t * 61f + seed) : 0f), y + (On(t, a, b) ? 0.8f * Mathf.Cos(t * 47f + seed) : 0f), 0f);
        static Func<float, Vector3> Thrown(Vector3 at, Vector3 by, float t0, float high) => t => at + by * Out(t, t0, t0 + 0.55f) + V(0f, 0f, high * Hop(t, t0, t0 + 0.46f));

        // The guard: fists on the arms' control grips, the rifles out at its sides
        const string H0 = "15 10 24", L0 = "15 -10 24", R0 = "-7 9 0", F0 = "8 -8 0", Gr = "9 21 27", Gl = "9 -21 27";

        public static TwinMock Of(string id) { var m = Make(id); m.Hits.Sort((a, b) => a.T.CompareTo(b.T)); m.Shots.Sort((a, b) => a.T.CompareTo(b.T)); return m; }
        static TwinMock Make(string id)
        {
            TwinMock m;
            switch (id)
            {
                // ---- Fire: One-Two. The rifles punch in turn, a burst each, the whole body behind them; both at once to finish; two fresh magazines tossed up and caught ----
                case "onetwo":
                    {
                        m = new TwinMock { Len = 3.1f, Look = new V2(84f, -10f), Zoom = 4.1f };
                        string h = "h 0 " + H0, l = "l 0 " + L0, w = "w 0 0", c = "c 0 5", R = "R 0 " + R0, F = "L 0 " + F0, gr = "h 0 " + Gr, gl = "l 0 " + Gl;
                        for (int k = 0; k < 8; k++)
                        {
                            float t = 0.22f + 0.2f * k; int s = k % 2 == 0 ? 1 : -1;
                            for (int i = 0; i < 3; i++) Fire(m, t + 0.04f * i, s, V(166f + 3f * k, Jig(k * 3 + i, 5f), 22f), 1.15f);
                            w += K(t, -26f * s) + K(t + 0.1f, -12f * s); c += K(t, 8f) + K(t + 0.1f, 5f);
                            if (s > 0) { h += K(t, 25f, 7f, 29f) + K(t + 0.2f, 7f, 12f, 24f); gr += K(t - 0.015f, 27f, 15f, 29f) + K(t + 0.13f, 17f, 17f, 29f) + K(t + 0.2f, -3f, 22f, 27f); F += K(t - 0.06f, 5f, -9f, 5f) + K(t, 13f, -9f, 0f) + K(t + 0.19f, 3f, -9f, 0f); }
                            else { l += K(t, 25f, -7f, 29f) + K(t + 0.2f, 7f, -12f, 24f); gl += K(t - 0.015f, 27f, -15f, 29f) + K(t + 0.13f, 17f, -17f, 29f) + K(t + 0.2f, -3f, -22f, 27f); R += K(t - 0.06f, 0f, 9f, 5f) + K(t, 9f, 9f, 0f) + K(t + 0.19f, -5f, 9f, 0f); }
                        }
                        for (int i = 0; i < 12; i++) Fire(m, 1.92f + 0.018f * i, i % 2 == 0 ? 1 : -1, V(186f, Jig(i, 6f), 22f), 1.35f, false, true, 0.7f);
                        const float drop = 2.24f, toss = 2.42f, grab = 2.78f;
                        h += ",1.9 27 7 29,2.14 25 8 28,2.24 4 13 17,2.33 0 13 15,2.42 15 14 42,2.55 15 14 40,2.78 12 12 25,2.86 18 10 25,3.05 " + H0; l += ",1.9 27 -7 29,2.14 25 -8 28,2.24 4 -13 17,2.33 0 -13 15,2.42 15 -14 42,2.55 15 -14 40,2.78 12 -12 25,2.86 18 -10 25,3.05 " + L0;
                        w += ",1.92 0,3 0"; c += ",1.92 11,2.14 10,2.32 10,2.42 2,2.7 7,2.8 4,3.05 5"; R += ",1.9 -13 11 0,2.4 -13 11 0,3.05 " + R0; F += ",1.9 15 -10 0,2.4 15 -10 0,3.05 " + F0;
                        gr += ",1.9 30 9 29,2.13 25 10 30,2.25 4 25 32,2.42 0 32 27,2.6 2 33 20,2.78 8 27 33,2.86 20 19 29,3.05 " + Gr; gl += ",1.9 30 -9 29,2.13 25 -10 30,2.25 4 -25 32,2.42 0 -32 27,2.6 2 -33 20,2.78 8 -27 33,2.86 20 -19 29,3.05 " + Gl;
                        m.Body = C(h + "|b 0 0 0|" + l + "|" + w + "|" + c + "|n 0 12,.2 18,1.8 18,1.92 32,2.12 30,2.22 -6,2.33 10,2.42 -10,2.7 6,2.82 18,3.05 12|" + R + "|" + F);
                        m.Guns = C(gr + "|b 0 0 0,2.13 0 0,2.25 10 62,2.6 22 74,2.72 16 60,2.84 0 -4,3.05 0 0|" + gl + "|B 0 0 0,2.13 0 0,2.25 -10 62,2.6 -22 74,2.72 -16 60,2.84 0 -4,3.05 0 0");
                        m.Aim = (t, s) => To(V(176f, 0f, 22f), (1f - S(t, 2.14f, 2.2f)) + S(t, 2.8f, 2.86f));
                        m.Base = t => V(5f * 8f * L(t, 0.2f, 1.8f) - 22f * Out(t, 1.92f, 2.22f), 0f, 0f);
                        for (int s = -1; s <= 1; s += 2)
                        {
                            int q = s;
                            m.Props.Add(new TwinMock.Prop { At = t => On(t, drop, drop + 0.3f) ? new Vector4(26f + 14f * (t - drop), q * (24f + 40f * (t - drop)), Mathf.Max(2f, 28f - 420f * (t - drop) * (t - drop) * 1.4f), 500f * (t - drop)) : (Vector4?)null });
                            m.Props.Add(new TwinMock.Prop { At = t => On(t, 2.33f, grab) ? t < toss ? new Vector4(16f + 14f * S(t, 2.33f, toss), q * 12f, 14f + 22f * S(t, 2.33f, toss), 0f) : new Vector4(30f - 1f * L(t, toss, grab), q * (12f + 10f * L(t, toss, grab)), 36f - 9f * L(t, toss, grab) + 34f * Hop(t, toss, grab), 720f * L(t, toss, grab)) : (Vector4?)null });
                            m.Hits.Add(H(grab, 32f, q * 21f, 0.5f, q * 1.2f, 0f, 0.02f, 1.5f, 28f));
                        }
                        Foe(m, Pelted(181f, 0f, 0.35f, 2.15f, 24f)); Foe(m, t => V(214f, -44f, 0f)); Foe(m, t => V(218f, 40f, 0f)); m.Hits.Add(H(1.92f, 18f, 0f, 24f, 0f, 0f, 0f, 4f, 0f, 'd'));
                        return m;
                    }

                // ---- Fire: Redline. Both rifles drawn in over the shoulders: faster and faster, the boots sliding, till they glow; then the steam ----
                case "redline":
                    {
                        m = new TwinMock { Len = 3.45f, Look = new V2(70f, -10f), Zoom = 4.1f };
                        float at = 0.28f; int i = 0;
                        while (at < 2.62f) { Fire(m, at, i % 2 == 0 ? 1 : -1, V(166f + 30f * L(at, 0.5f, 2.6f), (i % 2 == 0 ? 5f : -5f) + Jig(i, 3f + 5f * L(at, 1f, 2.6f)), 23f), 1f + 0.35f * L(at, 0.8f, 2.4f), false, at > 1.7f, 0.8f); at += Mathf.Lerp(0.15f, 0.036f, L(at, 0.2f, 2f)); i++; }
                        m.Body = C("h 0 " + H0 + ",.2 17 13 31,2.6 19 13 31,2.76 2 24 36,2.98 6 21 24,3.3 " + H0 + "|b 0 0 0|l 0 " + L0 + ",.2 17 -13 31,2.6 19 -13 31,2.76 2 -24 36,2.98 6 -21 24,3.3 " + L0
                            + "|c 0 5,.2 8,1.4 10,2.6 13,2.76 3,3 7,3.3 5|n 0 12,.2 20,1.4 28,2.6 38,2.76 -16,3 6,3.3 12|w 0 0,3 0|R 0 " + R0 + ",.2 -13 11 0,1.4 -16 12 0,2.6 -19 12 0,2.8 -12 11 0,3.3 " + R0 + "|L 0 " + F0 + ",.2 13 -10 0,2.6 17 -11 0,2.8 10 -10 0,3.3 " + F0);
                        m.Guns = C("h 0 " + Gr + ",.2 9 14 38,2.6 7 14 38,2.76 -2 30 34,3.05 0 28 32,3.3 " + Gr + "|b 0 0 0,2.6 0 0,2.76 34 52,3.05 26 46,3.3 0 0|l 0 " + Gl + ",.2 9 -14 38,2.6 7 -14 38,2.76 -2 -30 34,3.05 0 -28 32,3.3 " + Gl + "|B 0 0 0,2.6 0 0,2.76 -34 52,3.05 -26 46,3.3 0 0");
                        m.Aim = (t, s) => To(V(180f, s * 5f, 23f), 1f - S(t, 2.64f, 2.72f) + S(t, 3.2f, 3.3f));
                        m.Base = t => V(-34f * L(t, 1.1f, 2.62f) * L(t, 1.1f, 2.62f), 0f, 0f);
                        m.Heat = t => S(t, 0.9f, 2.5f) * (1f - S(t, 2.72f, 3.3f)); m.Shiver = t => 1.3f * L(t, 0.8f, 2.4f) * (1f - S(t, 2.62f, 2.68f));
                        foreach (int s in new[] { 1, -1 }) m.Vents.Add(new TwinMock.Vent { From = 2.7f, To = 3.08f, S = s });
                        for (int k = 0; k < 7; k++) { float t = 1.5f + 0.17f * k; m.Hits.Add(H(t, m.Base(t).x - 12f, k % 2 == 0 ? 10f : -9f, 11f, 0f, 0f, 0f, 0f, 0f, 'd')); }
                        Foe(m, Pelted(178f, 0f, 0.45f, 2.75f, 32f)); Foe(m, t => V(200f, -46f, 0f)); Foe(m, t => V(206f, 42f, 0f));
                        return m;
                    }

                // ---- Fire: Scissors. Two streams from wide out, shut on the middle and past it, and open again; the rifles go over the shoulders to the pack to load ----
                case "scissors":
                    {
                        m = new TwinMock { Len = 3.05f, Look = new V2(84f, -4f), Zoom = 3.8f };
                        const float a0 = 0.26f, cyc = 0.92f; Func<float, float> open = t => 34f + 66f * Mathf.Cos(MathX.Tau * (Mathf.Clamp(t, a0, a0 + 2f * cyc) - a0) / cyc);
                        for (int i = 0; i < 62; i++) { float t = a0 + 2f * cyc * i / 62f; int s = i % 2 == 0 ? 1 : -1; float y = s * open(t); Fire(m, t, s, V(172f - 0.0016f * y * y, y, 22f), 1.05f, false, Mathf.Abs(open(t)) < 20f); }
                        string h = "h 0 " + H0, l = "l 0 " + L0, n = "n 0 12", c = "c 0 5", gr = "h 0 " + Gr, gl = "l 0 " + Gl;
                        for (int k = 0; k < 2; k++)
                        {
                            float t = a0 + cyc * k, mid = t + cyc * 0.5f;
                            h += K(t, 9f, 25f, 31f) + K(mid, 25f, -1f, 28f); l += K(t, 9f, -25f, 31f) + K(mid, 25f, 1f, 25f); n += K(t, -4f) + K(mid, 30f); c += K(t, 3f) + K(mid, 11f);
                            gr += K(t, 2f, 27f, 31f) + K(mid, 20f, 15f, 28f); gl += K(t, 2f, -27f, 31f) + K(mid, 20f, -15f, 28f);
                        }
                        const float done = a0 + 2f * cyc;
                        h += K(done, 9f, 25f, 31f) + ",2.36 4 15 20,2.52 2 15 20,2.7 20 9 27,2.98 " + H0; l += K(done, 9f, -25f, 31f) + ",2.36 4 -15 20,2.52 2 -15 20,2.7 20 -9 27,2.98 " + L0; n += K(done, -4f) + ",2.36 24,2.5 26,2.66 -4,2.78 18,2.98 12"; c += K(done, 3f) + ",2.36 10,2.5 11,2.66 4,2.98 5";
                        gr += K(done, 2f, 27f, 31f) + ",2.24 -2 24 42,2.38 -12 13 46,2.5 -13 11 42,2.62 0 20 44,2.72 18 20 30,2.98 " + Gr; gl += K(done, 2f, -27f, 31f) + ",2.24 -2 -24 42,2.38 -12 -13 46,2.5 -13 -11 42,2.62 0 -20 44,2.72 18 -20 30,2.98 " + Gl;
                        m.Body = C(h + "|b 0 0 0|" + l + "|" + n + "|" + c + "|w 0 0|R 0 " + R0 + ",.24 -9 12 0,2.2 -9 12 0,2.98 " + R0 + "|L 0 " + F0 + ",.24 11 -12 0,2.2 11 -12 0,2.98 " + F0);
                        m.Guns = C(gr + "|b 0 0 0,2.12 20 10,2.24 10 90,2.38 0 158,2.5 0 170,2.62 0 84,2.72 0 -6,2.98 0 0|" + gl + "|B 0 0 0,2.12 -20 10,2.24 -10 90,2.38 0 158,2.5 0 170,2.62 0 84,2.72 0 -6,2.98 0 0");
                        m.Aim = (t, s) => { float y = s * open(t); return To(V(172f - 0.0016f * y * y, y, 22f), S(t, 0.1f, 0.22f) * (1f - S(t, 2.1f, 2.18f))); };
                        m.Hits.Add(H(2.44f, -20f, 9f, 0.5f, 3.1f, 0f, 0.015f, 1.5f, 36f)); m.Hits.Add(H(2.441f, -20f, -9f, 0.5f, 3.1f, 0f, 0f, 1.5f, 36f));
                        for (int k = 0; k < 2; k++) for (int j = -1; j <= 1; j += 2) { float t = a0 + cyc * k + cyc * 0.5f + j * 0.13f + 0.16f; m.Hits.Add(H(t, 164f, 0f, 1.2f, 0f, 22f, 0.03f, 4f, 24f, 'h', true)); }
                        for (int k = -2; k <= 2; k++) { int j = k; float y = 42f * k, x = 186f - 0.0016f * y * y; Foe(m, t => V(x + 5f * L(t, 0.4f, 2.2f) + (k == 0 ? 0f : 0f), y + 0.8f * Mathf.Sin(t * 5f + j), 0f)); }
                        return m;
                    }

                // ---- Alt: Skeet. A grenade thrown by hand, shot out of the air over them ----
                case "skeet":
                    {
                        m = new TwinMock { Len = 1.95f, Look = new V2(92f, -30f), Zoom = 3.6f };
                        Vector3 rel = V(20f, -8f, 38f), pop = V(168f, 0f, 84f); const float t0 = 0.36f, t1 = 0.94f;
                        Func<float, Vector3> ball = t => Mix(rel, pop, L(t, t0, t1)) + V(0f, 0f, 34f * Hop(t, t0, t1));
                        m.Body = C("h 0 " + H0 + ",.2 20 9 30,.4 6 14 24,.6 19 11 29,.76 17 12 27,.84 14 13 26,1.2 17 11 25,1.7 " + H0 + "|b 0 0 0|l 0 " + L0 + ",.08 10 -11 17,.22 -14 -16 28,.3 -4 -15 42,.36 20 -8 44,.46 24 0 26,.62 10 -14 22,1.7 " + L0
                            + "|c 0 5,.2 9,.36 4,.5 6,.76 8,.86 9,1.2 6,1.7 5|n 0 12,.2 -8,.36 28,.5 12,.7 4,.84 -4,1.2 8,1.7 12|w 0 0,.2 -42,.36 30,.5 16,.72 -6,.84 14,1.2 0|R 0 " + R0 + ",.36 " + R0 + ",.6 -12 11 0,1.3 -12 11 0,1.7 " + R0 + "|L 0 " + F0 + ",.14 4 -8 9,.24 8 -9 9,.34 19 -9 0,1.3 14 -9 0,1.7 " + F0);
                        m.Guns = C("h 0 " + Gr + ",.3 4 23 27,.6 16 17 33,.9 12 18 33,1.7 " + Gr + "|b 0 0 0|l 0 " + Gl + ",.3 0 -28 24,.6 12 -21 32,.9 8 -22 32,1.7 " + Gl + "|B 0 0 0");
                        m.Aim = (t, s) => { Vector3 g = ball(Mathf.Clamp(t, 0.45f, t1)); return To(Mix(V(176f, 0f, 22f), g, S(t, 0.36f, 0.52f) * (1f - S(t, 1.15f, 1.4f))), 1f); };
                        Fire(m, 0.815f, 1, pop, 1.9f, false, true, 3f);
                        m.Props.Add(new TwinMock.Prop { Kind = 'g', At = t => t < 0.1f || t >= t1 ? (Vector4?)null : t < t0 ? (Vector4?)new Vector4(Mathf.Lerp(8f, -12f, S(t, 0.1f, 0.22f)) + 32f * S(t, 0.24f, t0), -10f - 5f * Hop(t, 0.1f, t0), Mathf.Lerp(14f, 24f, S(t, 0.1f, 0.22f)) + 14f * S(t, 0.24f, t0), 0f) : To(ball(t), 900f * (t - t0)) });
                        m.Hits.Add(H(t1, pop.x, pop.y, 104f, 0f, 0f, 0.09f, 11f, pop.z, 'x', true)); m.Hits.Add(H(t1 + 0.1f, pop.x, pop.y, 96f, 0f, 110f, 0.03f, 6f, pop.z, 'r', true));
                        foreach (var a in new[] { V(142f, -34f, 0f), V(196f, -40f, 0f), V(164f, 2f, 0f), V(218f, 8f, 0f), V(138f, 40f, 0f), V(192f, 46f, 0f) }) { Vector3 d = (a - V(170f, 0f, 0f)); d = d.magnitude < 12f ? V(10f, 4f, 0f) : d.normalized * 26f; Foe(m, Thrown(a, d, t1 + 0.1f, 20f), t1 + 0.1f); }
                        return m;
                    }

                // ---- Alt: Blowback. Both tubes into the floor at its feet: they go one way, it goes the other, heels over head, still shooting ----
                case "blowback":
                    {
                        m = new TwinMock { Len = 1.95f, Look = new V2(10f, -20f), Zoom = 3f, Follow = 0.34f };
                        const float t0 = 0.3f, t1 = 0.98f;
                        m.Body = C("h 0 " + H0 + ",.18 13 13 16,.3 14 14 14,.42 10 17 34,.7 18 10 26,1 16 13 20,1.2 18 11 26,1.7 " + H0 + "|b 0 0 0|l 0 " + L0 + ",.18 13 -13 16,.3 14 -14 14,.42 10 -17 34,.7 18 -10 26,1 4 -20 12,1.2 16 -11 24,1.7 " + L0
                            + "|c 0 5,.18 12,.3 14,.38 0,.55 9,.8 8,.98 14,1.2 12,1.7 5|n 0 12,.18 30,.3 34,.4 -10,.55 26,.8 22,.98 34,1.2 24,1.7 12|w 0 0|u 0 0,.3 0,.38 22,.5 48,.64 60,.78 50,.9 24,.98 0,1.9 0|p 0 0,.33 0,.44 -50,.86 -330,.98 -360,3 -360"
                            + "|R 0 " + R0 + ",.3 -10 11 0,.4 -3 8 2,.55 9 7 13,.8 8 7 11,.98 -16 11 0,1.3 -16 11 0,1.7 " + R0 + "|L 0 " + F0 + ",.3 10 -11 0,.4 2 -8 3,.55 10 -7 13,.8 9 -7 11,.98 14 -11 0,1.3 14 -11 0,1.7 " + F0);
                        m.Guns = C("h 0 " + Gr + ",.18 15 17 28,.3 16 16 25,.4 12 20 32,.98 14 20 30,1.7 " + Gr + "|b 0 0 0,.18 0 -76,.33 0 -80,.42 0 -30,.5 0 0|l 0 " + Gl + ",.18 15 -17 28,.3 16 -16 25,.4 12 -20 32,.98 14 -20 30,1.7 " + Gl + "|B 0 0 0,.18 0 -76,.33 0 -80,.42 0 -30,.5 0 0");
                        m.Aim = (t, s) => To(V(70f + 30f * L(t, 0.4f, 1f), s * 20f, 20f), S(t, 0.36f, 0.46f));
                        m.Base = t => V(-170f * (0.6f * L(t, t0 + 0.02f, t1) + 0.4f * Out(t, t0 + 0.02f, t1)) - 34f * Out(t, t1, 1.35f), 0f, 0f);
                        var at = new[] { V(48f, -22f, 0f), V(58f, 20f, 0f), V(84f, -4f, 0f), V(18f, 54f, 0f), V(20f, -56f, 0f) }; var by = new[] { V(62f, -40f, 0f), V(64f, 36f, 0f), V(82f, -4f, 0f), V(12f, 62f, 0f), V(14f, -62f, 0f) };
                        for (int k = 0; k < at.Length; k++) Foe(m, Thrown(at[k], by[k], t0 + 0.01f, 38f), t0);
                        for (int k = 0; k < 14; k++) { int e = k % 3; Fire(m, 0.5f + 0.045f * k, k % 2 == 0 ? 1 : -1, at[e] + by[e] + V(Jig(k, 4f), Jig(k + 9, 4f), 18f), 1.1f); }
                        m.Hits.Add(H(t0, 24f, 0f, 92f, 0f, 74f, 0.1f, 13f, 5f, 'x', true)); m.Hits.Add(H(t1, -171f, 0f, 26f, 0f, 0f, 0.02f, 5f, 0f, 'd')); m.Hits.Add(H(1.1f, -192f, 0f, 16f, 0f, 0f, 0f, 0f, 0f, 'd'));
                        return m;
                    }

                // ---- Alt: Flank. Both arms shoot out round a crowd, one down each side, and the rifles rake it from left and right ----
                case "flank":
                    {
                        m = new TwinMock { Len = 1.95f, Look = new V2(118f, -4f), Zoom = 2.9f };
                        Func<float, float> along = t => 176f + 66f * S(t, 0.5f, 1.3f);
                        m.Body = C("h 0 " + H0 + ",.14 8 9 28,.3 16 25 33,.46 20 24 31,1.3 19 23 31,1.42 6 12 27,1.8 " + H0 + "|b 0 0 0|l 0 " + L0 + ",.14 8 -9 28,.3 16 -25 33,.46 20 -24 31,1.3 19 -23 31,1.42 6 -12 27,1.8 " + L0
                            + "|c 0 5,.14 11,.3 7,.5 9,1.3 9,1.45 5,1.8 5|n 0 12,.14 26,.3 16,.5 24,1.3 24,1.45 -4,1.8 12|w 0 0|R 0 " + R0 + ",.2 -13 13 0,1.4 -13 13 0,1.7 " + R0 + "|L 0 " + F0 + ",.12 6 -10 6,.24 15 -12 0,1.4 15 -12 0,1.7 " + F0);
                        m.Guns = C("h 0 " + Gr + ",.14 -4 24 28,1.45 6 24 32,1.8 " + Gr + "|b 0 0 0|l 0 " + Gl + ",.14 -4 -24 28,1.45 6 -24 32,1.8 " + Gl + "|B 0 0 0");
                        m.Aim = (t, s) => To(V(230f, 0f, 22f), 1f - S(t, 0.12f, 0.18f) + S(t, 1.6f, 1.75f));
                        m.Reach = (t, s) => On(t, 0.16f, 1.62f) ? new TwinMock.Fix { Tip = Mix(V(46f, s * 34f, 26f), V(along(t), s * 92f, 23f), Out(t, 0.16f, 0.42f) * (1f - S(t, 1.34f, 1.6f))), Round = -90f * s * S(t, 0.24f, 0.42f) * (1f - S(t, 1.34f, 1.52f)), Up = 0f, W = S(t, 0.16f, 0.22f) * (1f - S(t, 1.5f, 1.62f)) } : (TwinMock.Fix?)null;
                        var at = new[] { V(178f, -30f, 0f), V(184f, 24f, 0f), V(206f, -8f, 0f), V(214f, 40f, 0f), V(228f, -36f, 0f), V(244f, 10f, 0f) };
                        for (int k = 0; k < at.Length; k++) { int j = k; float hit = Mathf.Max(0.55f, 0.5f + 0.8f * (at[k].x - 176f) / 66f - 0.12f); Foe(m, Pelted(at[k].x, at[k].y, hit, Mathf.Min(1.34f, hit + 0.34f), 0f, k)); }
                        for (int k = 0; k < 28; k++)
                        {
                            float t = 0.5f + 0.029f * k; int s = k % 2 == 0 ? 1 : -1; float x = along(t); Vector3 to = V(x, -s * 70f, 21f); float best = 999f;
                            foreach (var a in at) { float gap = Mathf.Abs(a.x - x), d = Mathf.Abs(s * 92f - a.y); if (gap < 17f && d < best) { best = d; to = V(x, a.y + s * 9f, 21f); } }
                            Fire(m, t, s, to, 1.15f, best > 900f, true, 0.8f);
                        }
                        return m;
                    }

                // ---- Alt: Big Gun. The rifles lock side by side, a knee goes down, and everything in the magazines leaves at once ----
                case "biggun":
                    {
                        m = new TwinMock { Len = 2.1f, Look = new V2(98f, -12f), Zoom = 3.5f };
                        const float t0 = 0.84f;
                        m.Body = C("h 0 " + H0 + ",.12 8 18 28,.26 21 9 24,.8 19 9 23,.86 12 10 27,1.3 16 10 25,1.8 " + H0 + "|b 0 0 0|l 0 " + L0 + ",.12 8 -18 28,.26 25 -8 24,.8 23 -8 23,.86 16 -9 27,1.3 16 -10 25,1.8 " + L0
                            + "|c 0 5,.12 3,.3 13,.8 14,.9 10,1.2 9,1.8 5|n 0 12,.12 0,.3 24,.8 28,.87 -16,1.15 2,1.8 12|w 0 0,.3 14,.8 16,.87 26,1.2 6,1.8 0|R 0 " + R0 + ",.1 -10 10 7,.24 -20 11 0,1.3 -20 11 0,1.8 " + R0 + "|L 0 " + F0 + ",.24 16 -9 0,1.3 16 -9 0,1.8 " + F0);
                        m.Guns = C("h 0 " + Gr + ",.12 6 31 30,.24 17 4.6 28,.8 16 4.6 27,.86 2 5 33,1.1 6 6 30,1.25 4 28 34,1.8 " + Gr + "|b 0 0 0,.12 -14 10,.24 0 0,.86 0 13,1.1 0 5,1.25 14 40,1.7 0 0|l 0 " + Gl + ",.12 6 -31 30,.24 17 -4.6 28,.8 16 -4.6 27,.86 2 -5 33,1.1 6 -6 30,1.25 4 -28 34,1.8 " + Gl + "|B 0 0 0,.12 14 10,.24 0 0,.86 0 13,1.1 0 5,1.25 -14 40,1.7 0 0");
                        m.Base = t => V(-62f * Out(t, t0 + 0.005f, 1.3f), 0f, 0f);
                        m.Charge = t => L(t, 0.3f, t0) * (t < t0 ? 1f : 0f); m.Heat = t => 0.6f * L(t, 0.4f, t0) + (t > t0 ? 0.4f : 0f) - S(t, 1f, 1.8f); m.Shiver = t => 1.2f * L(t, 0.4f, t0) * (t < t0 ? 1f : 0f);
                        foreach (int s in new[] { 1, -1 }) m.Vents.Add(new TwinMock.Vent { From = 1.2f, To = 1.42f, S = s });
                        var at = new[] { V(100f, 4f, 0f), V(136f, -8f, 0f), V(172f, 7f, 0f), V(208f, -5f, 0f), V(150f, 58f, 0f) };
                        for (int k = 0; k < at.Length; k++) { int j = k; float go = t0 + at[k].x / 5200f; if (k == 4) { Foe(m, t => at[4]); continue; } Foe(m, Thrown(at[k], V(34f, (k % 2 == 0 ? 46f : -46f), 0f), go, 36f), go); m.Hits.Add(H(go, at[k].x - 6f, at[k].y, 1.3f, 0f, 14f, 0f, 0f, 24f, 'h', true)); }
                        m.Hits.Add(H(0.25f, 34f, 0f, 0.6f, 0f, 0f, 0.02f, 2f, 24f)); m.Hits.Add(H(t0, 29f, 0f, 560f, 0f, 0f, 0.13f, 15f, 23f, 'g', true)); m.Hits.Add(H(t0 + 0.02f, -14f, 0f, 30f, 0f, 0f, 0f, 0f, 0f, 'd'));
                        return m;
                    }

                // ---- Alt: Dive. Sideways through the air, both rifles going all the way, a roll, and up on a knee with the magazines full ----
                case "dive":
                    {
                        m = new TwinMock { Len = 1.95f, Look = new V2(88f, 84f), Zoom = 3.4f };
                        const float t0 = 0.2f, t1 = 0.78f, t2 = 1.06f;
                        m.Body = C("h 0 " + H0 + ",.18 6 16 18,.32 19 7 35,.76 19 7 33,.9 11 5 25,1.06 16 9 24,1.7 " + H0 + "|b 0 0 0|l 0 " + L0 + ",.18 8 -6 22,.32 17 -6 32,.76 17 -6 31,.9 11 -5 25,1.06 18 -9 25,1.7 " + L0
                            + "|c 0 5,.18 13,.3 0,.72 1,.82 12,1.0 13,1.1 13,1.35 11,1.7 5|n 0 12,.18 20,.3 4,.72 6,.84 40,1.02 34,1.15 20,1.7 12|w 0 0,.18 16,.34 -8,.74 -8,1.0 0|r 0 0,.16 14,.32 76,.74 92,.86 205,1.05 360,3 360|u 0 0,.18 0,.36 13,.56 15,.76 1,.86 -5,1.05 0,1.9 0"
                            + "|R 0 " + R0 + ",.18 -4 13 0,.3 -6 6 -3,.72 -8 5 -3,.86 7 6 10,1.04 -15 10 0,1.4 -15 10 0,1.7 " + R0 + "|L 0 " + F0 + ",.14 6 -9 2,.3 4 -6 -5,.72 2 -5 -5,.86 9 -6 11,1.04 14 -10 0,1.4 14 -10 0,1.7 " + F0);
                        m.Guns = C("h 0 " + Gr + ",.18 9 20 27,.32 15 -4 42,.76 14 -6 42,.86 6 16 26,1.05 9 20 28,1.7 " + Gr + "|b 0 0 0|l 0 " + Gl + ",.32 13 -19 24,.76 13 -19 24,.86 6 -16 26,1.05 9 -20 28,1.7 " + Gl + "|B 0 0 0");
                        m.Aim = (t, s) => To(V(180f, 74f, 22f), 1f);
                        m.Base = t => V(0f, 178f * (0.75f * L(t, t0, t1) + 0.25f * Out(t, t0, t1)) + 44f * Out(t, t1, t2 + 0.06f), 0f);
                        for (int k = 0; k < 18; k++) Fire(m, 0.25f + 0.029f * k, k % 2 == 0 ? 1 : -1, V(176f + Jig(k, 6f), 74f + new[] { 0f, -36f, 34f }[k / 6] + Jig(k + 5, 5f), 21f), 1.1f, false, false, 0.7f);
                        Foe(m, Pelted(188f, 74f, 0.4f, 0.65f, 10f)); Foe(m, Pelted(182f, 38f, 0.6f, 0.82f, 10f, 2)); Foe(m, Pelted(184f, 110f, 0.76f, 0.98f, 10f, 4));
                        for (int k = 0; k < 5; k++) { float off = 0.05f * k, y = -26f + 13f * k; m.Props.Add(new TwinMock.Prop { Kind = 'b', At = t => On(t, 0.02f, 1.2f) ? new Vector4(176f - 400f * (t - off), 40f + (y - 40f) * Mathf.Min(1.3f, (t - off) / 0.58f), 22f, 0f) : (Vector4?)null }); }
                        m.Hits.Add(H(t1, 0f, 176f, 20f, 0f, 0f, 0.015f, 4f, 0f, 'd')); m.Hits.Add(H(1.08f, 0f, 222f, 14f, 0f, 0f, 0f, 2f, 0f, 'd')); m.Hits.Add(H(1.12f, 34f, 238f, 0.5f, 0.6f, 0f, 0.015f, 1f, 26f)); m.Hits.Add(H(1.121f, 34f, 204f, 0.5f, -0.6f, 0f, 0f, 1f, 26f));
                        return m;
                    }
            }
            throw new Exception("no such move: " + id);
        }
    }

    public partial class ArenaApp
    {
        public static TwinMock RgNow;
        public static float RgT, RgReal;
        public static V2 RgHome;
        readonly KtBody rgBody = new KtBody();
        readonly float[] rgV = new float[KtN], rgG = new float[KtN];
        static readonly Rgba RgHot = new Rgba(1f, 0.86f, 0.5f), RgFire = new Rgba(1f, 0.5f, 0.12f), RgPale = new Rgba(1f, 0.98f, 0.92f), RgBrass = new Rgba(1f, 0.78f, 0.32f), RgInk = new Rgba(0.03f, 0.03f, 0.05f), RgDust = new Rgba(0.55f, 0.57f, 0.64f);

        static bool RgOn(Player p) => RgNow != null && p != null && p.Weapon != null && p.Weapon.Id == WeaponId.TwinRifle;

        /// The body `t` into the script.
        void RgPose(float t, float[] v)
        {
            for (int k = 0; k < KtN; k++)
                v[k] = RgNow.Body.At(k, t, 0f);
            float calm = Mathf.Sin(RgReal * 2.4f), sh = RgNow.Shiver(t);
            v[KtHand + 2] += 0.4f * calm; v[KtLeft + 2] += 0.4f * calm; v[KtCrouch] += 0.35f * calm;
            v[KtLean] += 1.6f * sh * Mathf.Sin(t * 143f); v[KtTwist] += 2.2f * sh * Mathf.Sin(t * 171f); v[KtHand + 2] += 0.7f * sh * Mathf.Sin(t * 190f); v[KtLeft + 2] += 0.7f * sh * Mathf.Cos(t * 183f);
        }

        KtBody RgK(Player p)
        {
            var k = rgBody;
            k.Weapon = p.Weapon.Id;
            RgPose(RgT, k.Now);
            if (feel.TryGetValue(p.Id, out var speed))
                speed.GhostN = 0;
            k.Stepped = true; k.Walks = false; k.Legs = 9f; k.At = KtClock - 1f; k.LegsOn = 1f; k.Clock = KtClock; k.Path.Clear();
            return k;
        }

        // the arena's px (from the player's place) and the figure's own frame
        static Vector3 RgFig(float[] v, Vector3 px, float u)
        {
            var hips = new Vector3(0f, 0f, KtHips);
            return KtUnturn(v, px / u - hips - new Vector3(0f, 0f, v[KtUp])) + hips;
        }
        static Vector3 RgOut(float[] v, Vector3 fig, float u)
        {
            var d = KtTurn(v, fig - new Vector3(0f, 0f, KtHips));
            return new Vector3(d.x, d.y, d.z + KtHips + v[KtUp]) * u;
        }

        /// A rifle at `t` (`s` 1 the right): its mount and the way it points, in the figure's frame, kicked back by what it has just fired.
        void RgGun(float[] v, float t, int s, float u, out Vector3 at, out Vector3 way)
        {
            var c = RgNow.Guns;
            for (int k = 0; k < KtN; k++)
                rgG[k] = c.At(k, t, 0f);
            float sh = RgNow.Shiver(t);
            at = KtV(rgG, s > 0 ? KtHand : KtLeft) + new Vector3(0f, 0f, 0.5f * Mathf.Sin(RgReal * 2.4f + s) + 0.6f * sh * Mathf.Sin(t * 160f + s));
            way = s > 0 ? KtWay(rgG[KtBlade], rgG[KtBlade + 1]) : KtWay(rgG[TmBlade], rgG[TmBlade + 1]);
            var aim = RgNow.Aim(t, s);
            if (aim.w > 0f)
            {
                Vector3 to = RgFig(v, new Vector3(aim.x, aim.y, aim.z) - RgNow.Base(t), u) - at;
                way = Vector3.Lerp(way, to.normalized, Mathf.Clamp01(aim.w)).normalized;
            }
            var fix = RgNow.Reach(t, s);
            if (fix != null && fix.Value.W > 0f)
            {
                var f = fix.Value;
                Vector3 d = KtUnturn(v, KtWay(f.Round, f.Up)), to = RgFig(v, f.Tip - RgNow.Base(t), u) - d * OaFar(0f);
                at = Vector3.Lerp(at, to, f.W); way = Vector3.Lerp(way, d, f.W);
                way = way.sqrMagnitude < 0.01f ? d : way.normalized;
            }
            float kick = 0f;
            foreach (var h in RgNow.Shots)
                if (h.S == s && t >= h.T && t - h.T < 0.25f)
                    kick += h.Kick * Mathf.Exp((h.T - t) / 0.045f);
            kick = Mathf.Min(kick, 3f);
            at -= way * (3.4f * kick);
            way = (way + KtUnturn(v, Vector3.forward) * (0.05f * kick)).normalized;
        }

        /// The whole Soldier: the figure in its pose, the arms and rifles.
        bool RgSoldier(Player p, float r, float t, Rgba col)
        {
            EngFrame(p.Disp, p.Aim, r, t, col.A, p.Flash > 0f ? 0.85f : 0f);
            if (!PvModelBegin(mO))
                return false;
            float unit = mU, u = p.Def.BodyR / 18f * MsHeroU;
            MsBeginHere(unit * M3Scale, MsHeroEdge(p.Def.Color));
            HeroLean(p);
            msCast = true;
            var v = RgK(p).Now;
            int role = Mathf.Min((int)p.Role, 2);
            Vector3 rh = KtV(v, KtHand), lh = KtV(v, KtLeft);
            mU = unit * MsHeroU;
            heroRodR = heroRodL = new Vector3(0.3f, 0f, 0.95f); heroTwist = float.NaN; heroBrace = 0f; heroElbowR = Vector3.zero; sdOn = false; sdMoveNow = null;
            var body = WpBodyOf(p.Id);
            if (body.R.sqrMagnitude > 1f)  // (no further than the arms go)
            {
                rh = body.R + Vector3.ClampMagnitude(rh - body.R, 27f); lh = body.L + Vector3.ClampMagnitude(lh - body.L, 27f);
            }
            MsHero(p, role, rh, lh, true, true, t);
            heroRodL = heroRodR = Vector3.right;
            mU = unit * MsHeroU;
            msGloss = 0.7f; m3Bias = 0f;
            float heat = Mathf.Clamp01(RgNow.Heat(RgT));
            for (int s = 1; s >= -1; s -= 2)
            {
                RgGun(v, RgT, s, u, out var at, out var way);
                OaArm((s > 0 ? body.R : body.L) + new Vector3(-3f, s * 1.5f, 4.5f), at, way, s);
                Vector3 side = Vector3.Cross(KtUnturn(v, Vector3.forward), way);
                side = side.sqrMagnitude < 0.02f ? Vector3.up : side.normalized;
                if (side.y < 0f && Mathf.Abs(way.x) < 0.98f && way.x < 0f) side = -side;  // (over the shoulder it stays the way up it was)
                OaPart("TwinRifle", at, way, Vector3.Cross(way, side), SdK * OaGunSize, 1f, heat > 0f ? new Rgba(1f, 0.38f + 0.3f * heat, 0.1f, 0.7f * heat) : default(Rgba));
            }
            msCast = false;
            MsEnd(MsHeroKey(p.Id, 0), p.Aim, Time.frameCount);
            PvModelEnd();
            return true;
        }

        // --- What it fires ---------------------------------------------------------------------------------------------------------

        static Vector3 RgArena(Vector3 px, V2 dir, V2 side) => new Vector3(RgHome.X + dir.X * px.x + side.X * px.y, RgHome.Y + dir.Y * px.x + side.Y * px.y, Mathf.Max(1.5f, px.z));

        void RgFx(bool glow)
        {
            if (RgNow == null)
                return;
            var p = game.Players.Values.FirstOrDefault(RgOn);
            if (p == null)
                return;
            var m = RgNow;
            float u = p.Def.BodyR / 18f * MsHeroU;
            KtAxes(p.Aim, out V2 dir, out V2 side);
            int n = 0;
            foreach (var s in m.Shots)
            {
                n++;
                float a = RgT - s.T;
                if (a < 0f || a > 1.1f)
                    continue;
                if (!s.Seen)  // (from where the rifle was, whatever it does after)
                {
                    RgPose(s.T, rgV);
                    RgGun(rgV, s.T - 0.0005f, s.S, u, out var at, out var way);
                    Vector3 off = m.Base(s.T);
                    s.Mount = RgOut(rgV, at, u) + off; s.Muzzle = RgOut(rgV, at + way * (OaFar(0f) + 1f) + new Vector3(0f, 0f, 2.4f), u) + off;
                    s.Way = (s.To - s.Muzzle).normalized; s.Far = (s.To - s.Muzzle).magnitude; s.Seen = true;
                }
                RgShot(s, a, n, dir, side, glow);
            }
            RgPose(RgT, rgV);
            foreach (var w in m.Vents)
                RgVent(w, u, dir, side, glow);
            RgBarrels(u, dir, side, glow);
            foreach (var q in m.Props)
                RgProp(q, dir, side, glow);
            foreach (var h in m.Hits)
            {
                float a = RgReal - m.Real(h.T);
                if (RgT < h.T || a < 0f || a > 1.4f)
                    continue;
                Vector3 at = RgArena(h.At, dir, side); int seed = (int)(h.T * 977f) + (int)h.At.y;
                float way = (dir * Mathf.Cos(h.Dir) + side * Mathf.Sin(h.Dir)).Angle; V2 c = new V2(at.x, at.y);
                oaCol = h.Gold ? OaGold : OaCyan;
                EfBegin(c, Mathf.Max(6f, at.z));
                switch (h.Kind)
                {
                    case 'x': RgBoom(c, h.At.z, h.Size, a, seed, glow); break;
                    case 'd': if (!glow) RgKickUp(c, h.Size, a, seed); break;
                    case 'g': RgSlug(at, way, h.Size, a, seed, glow); break;
                    case 'r': RgRain(c, h.At.z, h.Size, a, seed, glow); break;
                    default: OaHit(at, way, h.Size, a, seed, glow); break;
                }
                EfEnd();
            }
        }

        /// A round: the flash at the muzzle, its light on the floor, the tracer, the brass, the sparks where it lands.
        void RgShot(TwinMock.Shot s, float a, int seed, V2 dir, V2 side, bool glow)
        {
            Vector3 mz = RgArena(s.Muzzle, dir, side), to = RgArena(s.Past ? s.Muzzle + s.Way * (s.Far + 260f) : s.To, dir, side), run = to - mz; float far = run.magnitude; Vector3 way = run / far; V2 c = new V2(mz.x, mz.y);
            Rgba col = s.Gold ? new Rgba(1f, 0.62f, 0.2f) : new Rgba(1f, 0.76f, 0.38f);
            const float flash = 0.05f;
            EfBegin(c, mz.z);
            if (a < flash)
            {
                float f = 1f - a / flash, big = s.Size;
                if (glow)
                {
                    EfPuff(c, mz.z, 22f * big * f + 6f, RgHot.WithAlpha(0.75f * f));
                    EfPuff(c, 2f, 34f * big, RgFire.WithAlpha(0.28f * f));
                }
                else
                {
                    Vector3 across = new Vector3(-way.y, way.x, 0f);
                    EfBar(mz, mz + way * (24f * big), 7f * big * f + 1f, 0.5f, RgPale, col.WithAlpha(0.4f));
                    for (int k = -1; k <= 1; k += 2)
                    {
                        EfBar(mz, mz + (way * 0.55f + across * (0.7f * k)) * (15f * big), 4f * big * f, 0.4f, RgPale.WithAlpha(f), col.WithAlpha(0.2f));
                        EfBar(mz, mz + (way * 0.5f + Vector3.forward * (0.6f * k)) * (12f * big), 3.4f * big * f, 0.4f, RgPale.WithAlpha(f), col.WithAlpha(0.2f));
                    }
                    EfPuff(c, mz.z, 6.5f * big * f, RgPale.WithAlpha(f));
                }
            }
            float head = Mathf.Min(far, a * TwinMock.Speed), tail = Mathf.Max(0f, a * TwinMock.Speed - 52f * s.Size);
            if (tail < far)
            {
                Vector3 h = mz + way * head, b = mz + way * tail;
                if (glow)
                    EfPuff(new V2(h.x, h.y), h.z, 11f * s.Size, col.WithAlpha(0.5f));
                else
                {
                    EfBar(h, b, 4.6f * s.Size, 0.6f, col.WithAlpha(0.95f), col.WithAlpha(0f));
                    EfBar(h, mz + way * Mathf.Lerp(tail, head, 0.45f), 2.4f * s.Size, 0.4f, RgPale, RgPale.WithAlpha(0f));
                }
            }
            EfEnd();
            float land = a - far / TwinMock.Speed;
            if (land >= 0f && land < 0.16f && !s.Past)
            {
                float v = land / 0.16f; V2 e = new V2(to.x, to.y);
                EfBegin(e, to.z);
                if (glow)
                    EfPuff(e, to.z, (9f + 9f * v) * s.Size, col.WithAlpha(0.5f * (1f - v)));
                else
                {
                    EfPuff(e, to.z, 5f * s.Size * (1f - v), RgPale.WithAlpha(1f - v));
                    for (int k = 0; k < 5; k++)
                    {
                        Vector3 d = (way * -0.7f + new Vector3(EfNoise(seed * 7 + k), EfNoise(seed * 11 + k), 0.4f + 0.7f * EfNoise(seed * 13 + k))).normalized; float l0 = (4f + 22f * KnUp(v)) * s.Size;
                        EfBar(to + d * l0, to + d * (l0 + 9f * (1f - v)), 1.8f * (1f - v), 0.3f, RgPale.WithAlpha(1f - v), col.WithAlpha(1f - v));
                    }
                }
                EfEnd();
            }
            if (glow || a > 1f)
                return;
            Vector3 g = RgArena(s.Mount, dir, side); V2 o = side * s.S; float sp = 62f + 26f * EfNoise(seed * 3), up = 92f + 30f * EfNoise(seed * 5), z = g.z + 3f + up * a - 380f * a * a, stop = Mathf.Min(a, 0.62f), turn = seed + a * 19f;  // the brass
            V2 at = new V2(g.x, g.y) + o * (sp * stop) - dir * ((14f + 12f * EfNoise(seed * 9)) * stop);
            if (z < 1.5f) { z = 1.5f; turn = seed; }
            Vector3 q0 = new Vector3(Mathf.Cos(turn), Mathf.Sin(turn), z > 1.6f ? 0.6f * Mathf.Sin(turn * 1.3f) : 0f) * 2.1f; float gone = Mathf.Clamp01((1f - a) / 0.25f);
            EfBegin(at, z);
            EfBar(new Vector3(at.X, at.Y, z) - q0, new Vector3(at.X, at.Y, z) + q0, 1.9f, 1.9f, RgBrass.WithAlpha(gone), RgPale.Mix(RgBrass, 0.4f).WithAlpha(gone));
            EfEnd();
        }

        void RgMuzzle(int s, float u, V2 dir, V2 side, out Vector3 mount, out Vector3 tip)
        {
            RgGun(rgV, RgT, s, u, out var at, out var way);
            Vector3 off = RgNow.Base(RgT);
            mount = RgArena(RgOut(rgV, at, u) + off, dir, side); tip = RgArena(RgOut(rgV, at + way * OaFar(0f) + new Vector3(0f, 0f, 2.4f), u) + off, dir, side);
        }

        /// The barrels' own light: hot from the tip, or a charge drawn in between them.
        void RgBarrels(float u, V2 dir, V2 side, bool glow)
        {
            float heat = Mathf.Clamp01(RgNow.Heat(RgT)), charge = RgNow.Charge(RgT);
            if (heat <= 0.02f && charge <= 0f)
                return;
            RgMuzzle(1, u, dir, side, out var ra, out var rt); RgMuzzle(-1, u, dir, side, out var la, out var lt);
            if (glow)
                for (int s = 0; s < 2; s++)
                    for (int i = 0; i < 4; i++)
                    {
                        Vector3 q = Vector3.Lerp(s == 0 ? rt : lt, s == 0 ? ra : la, i * 0.2f);
                        EfBegin(new V2(q.x, q.y), q.z);
                        EfPuff(new V2(q.x, q.y), q.z, 9f - i, (heat > 0.75f ? RgHot : RgFire).WithAlpha(0.5f * heat * (1f - 0.2f * i)));
                        EfEnd();
                    }
            if (charge <= 0f)
                return;
            Vector3 mid = (rt + lt) * 0.5f; V2 c = new V2(mid.x, mid.y) + dir * 3f;
            EfBegin(c, mid.z);
            if (glow)
                EfPuff(c, mid.z, 10f + 26f * charge, RgHot.WithAlpha(0.35f + 0.5f * charge));
            else
            {
                EfPuff(c, mid.z, 2f + 9f * charge, RgPale.WithAlpha(0.95f));
                for (int i = 0; i < 12; i++)
                {
                    float f = Mathf.Repeat(RgT * 3.4f + i * 0.618f, 1f), g = i * 2.4f, r = 46f * (1f - f) + 5f; Vector3 d = new Vector3(dir.X * 0.35f + side.X * Mathf.Cos(g), dir.Y * 0.35f + side.Y * Mathf.Cos(g), Mathf.Sin(g)), a = new Vector3(c.X, c.Y, mid.z) + d * r;
                    if (a.z > 1f)
                        EfBar(a, a + d * (12f * (1f - f) + 3f), 2f * f, 0.3f, RgHot.WithAlpha(f * charge), RgFire.WithAlpha(0f));
                }
            }
            EfEnd();
        }

        /// Steam out of a rifle's side.
        void RgVent(TwinMock.Vent w, float u, V2 dir, V2 side, bool glow)
        {
            if (glow || RgT < w.From || RgT > w.To + 0.6f)
                return;
            RgMuzzle(w.S, u, dir, side, out var mount, out var tip);
            for (int i = 0; i < 34; i++)
            {
                float born = w.From + (w.To - w.From) * i / 34f, b = (RgT - born) / 0.55f;
                if (b <= 0f || b >= 1f)
                    continue;
                Vector3 q = Vector3.Lerp(mount, tip, 0.35f + 0.6f * Mathf.Abs(EfNoise(i * 3 + w.S))); float go = KnUp(b);
                V2 c = new V2(q.x, q.y) + side * (w.S * (6f + 52f * go * (0.7f + 0.3f * EfNoise(i * 5)))) + dir * (16f * EfNoise(i * 7) * go);
                EfBegin(c, q.z);
                EfPuff(c, q.z + 26f * b + 10f * EfNoise(i * 11) * go, 2.5f + 9f * go, new Rgba(0.9f, 0.93f, 0.97f, 0.2f * (1f - b)));
                EfEnd();
            }
        }

        void RgProp(TwinMock.Prop q, V2 dir, V2 side, bool glow)
        {
            var at = q.At(RgT);
            if (at == null)
                return;
            Vector3 w = RgArena(new Vector3(at.Value.x, at.Value.y, at.Value.z), dir, side); V2 c = new V2(w.x, w.y); float g = at.Value.w * Mathf.Deg2Rad;
            Vector3 along = new Vector3(dir.X * Mathf.Cos(g), dir.Y * Mathf.Cos(g), Mathf.Sin(g)), over = new Vector3(-dir.X * Mathf.Sin(g), -dir.Y * Mathf.Sin(g), Mathf.Cos(g));
            EfBegin(c, w.z);
            if (q.Kind == 'b')
            {
                Rgba red = new Rgba(1f, 0.36f, 0.26f);
                if (glow) EfPuff(c, w.z, 13f, red.WithAlpha(0.5f));
                else { EfBall(c, w.z, 5.6f, red, 10); EfBall(c, w.z + 0.6f, 2.8f, Rgba.White.Mix(red, 0.3f), 8); }
            }
            else if (glow)
                EfPuff(c, w.z, q.Kind == 'g' ? 9f : 6f, RgBrass.WithAlpha(0.3f));
            else if (q.Kind == 'g')
            {
                Rgba olive = new Rgba(0.42f, 0.5f, 0.22f);
                EfBar(w - over * 5f, w + over * 5f, 9.5f, 9.5f, RgInk, RgInk); EfBall(c, w.z, 5f, olive, 12);
                EfBar(w - along * 4.6f, w + along * 4.6f, 2f, 2f, RgBrass, RgBrass); EfBar(w + over * 4f, w + over * 8f, 3.4f, 3f, new Rgba(0.75f, 0.78f, 0.82f), new Rgba(0.5f, 0.53f, 0.58f));
            }
            else
            {
                EfBar(w - over * 5f, w + over * 5f, 5.4f, 5.4f, RgInk, RgInk); EfBar(w - over * 4.2f, w + over * 4.2f, 3.8f, 3.8f, new Rgba(0.34f, 0.37f, 0.43f), new Rgba(0.5f, 0.54f, 0.62f));
                EfBar(w + over * 2.8f, w + over * 4.6f, 3f, 2.4f, RgBrass, RgPale.Mix(RgBrass, 0.5f));
            }
            EfEnd();
        }

        void RgKickUp(V2 c, float r, float a, int seed)
        {
            float v = a / 0.6f;
            if (v >= 1f)
                return;
            for (int i = 0; i < 8; i++)
                EfPuff(c + V2.FromAngle(i * MathX.Tau / 8f + 0.5f * EfNoise(seed + i)) * (r * (0.3f + 0.9f * KnUp(v))), 4f + 10f * v, r * (0.22f + 0.3f * v), RgDust.WithAlpha(0.34f * (1f - v)));
        }

        /// A grenade going off `z` up: a white ball, fire rolling out of it, splinters, smoke; on the floor, a wave and a scorch.
        void RgBoom(V2 c, float z, float r, float a, int seed, bool glow)
        {
            float u = a / 0.34f, grow = KnUp(u), fade = Mathf.Clamp01(1f - u);
            if (glow)
            {
                if (u < 1f) { EfPuff(c, z, r * (0.45f + 0.35f * grow), RgHot.WithAlpha(0.85f * fade)); EfPuff(c, 3f, r * 0.9f, RgFire.WithAlpha(0.4f * fade)); }
                return;
            }
            if (z < 20f)
            {
                float cool = Mathf.Clamp01(1f - (a - 0.7f) / 0.7f);
                EfDown(); Circle(c, r * 0.42f * KnUp(a / 0.08f), RgInk.WithAlpha(0.6f * cool), 28); EfUp();
                if (u < 1f) { EfWave(c, r * grow, 26f * fade + 4f, RgHot.WithAlpha(0.9f * fade)); EfWave(c, r * grow * 0.95f, 12f * fade + 3f, RgPale.WithAlpha(fade)); }
            }
            for (int i = 0; i < 16; i++)  // smoke
            {
                float v = Mathf.Clamp01((a - 0.06f) / 0.95f), g = i * 2.4f, h = EfNoise(seed + i * 3);
                if (v > 0f && v < 1f)
                    EfPuff(c + V2.FromAngle(g) * (r * (0.16f + 0.42f * Mathf.Abs(EfNoise(seed + i * 7))) * KnUp(v)), Mathf.Max(6f, z + r * 0.3f * h * KnUp(v) + 26f * v), r * (0.12f + 0.15f * v), new Rgba(0.3f, 0.28f, 0.3f, 0.5f * (1f - v)));
            }
            if (u < 1f)
            {
                for (int i = 0; i < 26; i++)
                {
                    float g = i * 2.4f + 0.6f; float h = EfNoise(seed + i * 9);
                    EfPuff(c + V2.FromAngle(g) * (r * 0.42f * grow * (0.6f + 0.4f * Mathf.Abs(h))), Mathf.Max(5f, z + r * 0.34f * h * grow), r * (0.13f + 0.07f * Mathf.Abs(EfNoise(seed + i * 17)) - 0.07f * u), (i % 3 == 0 ? RgPale : i % 3 == 1 ? RgHot : RgFire).WithAlpha(0.95f * fade));
                }
                EfPuff(c, Mathf.Max(6f, z), r * 0.3f * Mathf.Clamp01(1f - 2.2f * u), RgPale.WithAlpha(1f));
                for (int i = 0; i < 18; i++)
                {
                    float g = i * 2.4f, h = EfNoise(seed + i * 13); Vector3 d = new Vector3(Mathf.Cos(g), Mathf.Sin(g), z < 20f ? 0.2f + 0.7f * Mathf.Abs(h) : 0.9f * h).normalized, o = new Vector3(c.X, c.Y, z); float l0 = r * (0.25f + 0.75f * grow);
                    if ((o + d * l0).z > 1f)
                        EfBar(o + d * l0, o + d * (l0 + r * 0.22f * fade), 3.6f * fade, 0.4f, RgPale.WithAlpha(fade), RgHot.WithAlpha(fade));
                }
            }
        }

        /// The splinters of one burst up there coming down on everyone under it.
        void RgRain(V2 c, float z, float r, float a, int seed, bool glow)
        {
            for (int i = 0; i < 30; i++)
            {
                float g = i * 2.4f, d = r * Mathf.Sqrt((i + 0.5f) / 30f) * (0.9f + 0.1f * EfNoise(seed + i)), t = a + 0.09f - 0.0022f * i, fall = Mathf.Clamp01(t / 0.1f); V2 e = c + V2.FromAngle(g) * d; Vector3 top = new Vector3(c.X, c.Y, z), low = new Vector3(e.X, e.Y, 3f);
                if (t <= 0f || t > 0.4f)
                    continue;
                if (fall < 1f)
                {
                    if (!glow) EfBar(Vector3.Lerp(top, low, fall), Vector3.Lerp(top, low, Mathf.Max(0f, fall - 0.4f)), 3.2f, 0.4f, RgPale, RgFire.WithAlpha(0f));
                    continue;
                }
                float v = (t - 0.1f) / 0.3f;
                if (glow) { EfPuff(e, 5f, 13f, RgFire.WithAlpha(0.4f * (1f - v))); continue; }
                EfPuff(e, 5f + 8f * v, 5f + 9f * v, RgDust.WithAlpha(0.4f * (1f - v)));
                for (int k = -1; k <= 1; k++)
                    EfBar(new Vector3(e.X + k * 5f * v, e.Y, 3f + 10f * v), new Vector3(e.X + k * 9f * v, e.Y + 2f * k, 6f + 20f * v), 1.9f * (1f - v), 0.3f, RgPale.WithAlpha(1f - v), RgFire.WithAlpha(1f - v));
            }
        }

        /// Everything at once down one line: a bar of light through all of them, rings standing on it, the floor scored under it.
        void RgSlug(Vector3 at, float dir, float len, float a, int seed, bool glow)
        {
            V2 d = V2.FromAngle(dir), s = new V2(-d.Y, d.X), c = new V2(at.x, at.y); float u = a / 0.32f, fade = Mathf.Clamp01(1f - u), f2_ = fade * fade; Vector3 way = new Vector3(d.X, d.Y, 0f), end = at + way * (len * Mathf.Clamp01(a / 0.05f));
            if (glow)
            {
                if (u >= 1f) return;
                EfPuff(c + d * 12f, at.z, 70f * fade + 10f, RgHot.WithAlpha(0.9f * fade));
                for (int i = 0; i < 10; i++) EfPuff(c + d * (len * (i + 0.5f) / 10f), at.z, 30f * fade + 6f, RgFire.WithAlpha(0.55f * fade));
                return;
            }
            float cool = Mathf.Clamp01(1f - (a - 0.5f) / 0.8f);
            EfDown(); Line(c + d * 20f, c + d * (len * 0.92f), 9f, RgInk.WithAlpha(0.45f * cool)); Line(c + d * 20f, c + d * (len * 0.92f), 3f, RgFire.WithAlpha(0.9f * Mathf.Clamp01(1f - a / 0.6f))); EfUp();
            for (int i = 0; i < 14; i++)
            {
                float v = Mathf.Clamp01((a - 0.03f) / 0.8f), g = len * (i + 0.5f) / 14f;
                if (v > 0f && v < 1f) EfPuff(c + d * g + s * (9f * EfNoise(seed + i) * (1f + v)), at.z + 18f * v, 6f + 13f * v, new Rgba(0.5f, 0.48f, 0.5f, 0.32f * (1f - v)));
            }
            if (u >= 1f) return;
            EfBar(at, end, 26f * f2_ + 2f, 20f * f2_ + 1f, RgHot.WithAlpha(0.8f * fade), RgFire.WithAlpha(0.6f * fade)); EfBar(at, end, 12f * f2_ + 1f, 9f * f2_ + 1f, RgPale, RgPale.WithAlpha(fade));
            EfPuff(c + d * 3f, at.z, 24f * fade, RgPale.WithAlpha(fade)); EfPuff(c + d * 12f, at.z, 15f * fade, RgPale.WithAlpha(fade));
            for (int k = 0; k < 3; k++)
            {
                float r = (10f + 24f * KnUp(u)) * (1f - 0.2f * k); Vector3 o = at + way * (18f + 60f * k + 26f * u), across = new Vector3(s.X, s.Y, 0f), was = o + across * r;
                for (int i = 1; i <= 20; i++) { float g = i * MathX.Tau / 20f; Vector3 q = o + (across * Mathf.Cos(g) + Vector3.forward * Mathf.Sin(g)) * r; if (q.z > 0f && was.z > 0f) EfBar(was, q, 3.4f * fade, 3.4f * fade, RgPale.WithAlpha(fade), RgHot.WithAlpha(fade)); was = q; }
            }
            for (int i = 0; i < 14; i++)
            {
                float g = dir + 0.55f * EfNoise(seed + i * 5), l = 70f * (0.5f + 0.5f * Mathf.Abs(EfNoise(seed + i * 11))) * KnUp(u * 1.8f); Vector3 e = new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0.35f * EfNoise(seed + i * 13));
                EfBar(at + e * (l * u * 0.7f), at + e * l, 9f * fade, 1f, RgPale.WithAlpha(fade), RgFire.WithAlpha(0.2f * fade));
            }
        }
    }
}
