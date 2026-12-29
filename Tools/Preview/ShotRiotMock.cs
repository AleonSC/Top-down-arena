using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// RIOTMOCK=<id>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d; riotmock.sh runs it): a move of the Riot Repeater's rework acted out by the real figure, gun and enemies in the real
// arena (RiotMock below). A mockup: nothing is played by the game's rules, no damage is dealt; Docs/RiotRepeaterRework.md says what each is. riotmock.sh compiles copies of two of
// the game's files that ask this one first, so the game itself has nothing of it.
static partial class Shot {
  static bool RiotMockClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("RIOTMOCK"); if (env == null) return false;
    Func<string, string, string> var_ = (k, no) => Environment.GetEnvironmentVariable(k) ?? no;
    var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1; const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    var g = host.Game; g.Bot = false; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    var m = RiotMocks.Of(q[0]); V2 home = new V2(640f, 450f); foreach (var o in g.Players.Values.Where(p => p != me)) o.Pos = o.Disp = new V2(150f, 820f);
    me.Kit = Kit.Soldier; me.Role = Role.Tank; foreach (var pl in g.Players.Values) pl.Stats = new Stats(); me.Weapon = Defs.WeaponOf(WeaponId.RiotRepeater); me.Role = me.Weapon.Role; me.Def = Defs.Get(me.Role); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f;
    foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    var foes = new List<Enemy>(); Func<EnemyType, V2, Enemy> put = (type, at) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; return e; };
    foreach (var f in m.Foes) foes.Add(put(EnemyType.Grunt, home + RiotMocks.XY(f.At(0f)))); var far = put(EnemyType.Brute, new V2(1500f, 80f));
    float zoom = float.Parse(var_("RMZOOM", m.Zoom.ToString(System.Globalization.CultureInfo.InvariantCulture)), System.Globalization.CultureInfo.InvariantCulture); int len = q.Length > 3 ? int.Parse(q[3]) : Mathf.RoundToInt(m.RealLen * 60f), from = q.Length > 2 ? int.Parse(q[2]) : 0, n = 0;
    var steps = new List<string>(); var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(1275f, 5f, 0f);
    ArenaApp.RrHome = home; ArenaApp.RrNow = m;
    for (int i = -30; i < len; i++) {
      float real = Mathf.Max(0f, i / 60f), t = m.Script(real); ArenaApp.RrT = t; ArenaApp.RrReal = real;
      g.State = MatchState.Fighting; me.InvulnT = 0f; me.Hp = me.MaxHp; me.Flash = 0f; me.FireCd = 1f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Bullets.Clear(); g.Effects.Clear();
      foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
      HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(220f, 0f) }; me.Pos = me.Disp = home + RiotMocks.XY(m.Base(t));
      me.InvulnT = 9f; Step(host); me.InvulnT = 0f; me.Flash = 0f; me.Pos = me.Disp = home + RiotMocks.XY(m.Base(t)); me.Aim = 0f; far.Pos = far.Disp = new V2(1500f, 80f); far.FireT = 99f;
      for (int k = 0; k < foes.Count; k++) {
        var e = foes[k]; var at = m.Foes[k].At(t); V2 xy = RiotMocks.XY(at); e.Pos = e.Disp = home + xy; e.Hp = e.MaxHp; e.FireT = 99f; e.FrozenT = e.FrostChillT = e.IceT = e.SlowT = 0f; e.StunT = t >= m.Foes[k].Stun ? 0.2f : 0f; e.Suppress = t >= m.Foes[k].Sup ? 0.5f : 0f; e.SlowT = t >= m.Foes[k].Slow ? 0.3f : 0f;
        e.AirFrom = 0f; e.AirMax = 0.96f; e.AirT = at.z <= 0.3f ? 0f : 0.96f * (1f - Mathf.Asin(Mathf.Clamp(at.z / 60.8f, 0f, 1f)) / MathX.Pi); e.Flash = 0f;
        foreach (var v in m.Hits) if (t >= v.T && real - m.Real(v.T) < 0.09f && (RiotMocks.XY(v.At) - xy).Length < v.Reach + e.Radius) e.Flash = 0.1f;
        foreach (var s in m.Shots) if (s.Seen && t >= s.T + s.Far / s.V && t < s.T + s.Far / s.V + 0.045f && (RiotMocks.XY(s.To) - xy).Length < e.Radius + 9f) e.Flash = 0.07f;
      }
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      V2 shake = V2.Zero; foreach (var v in m.Hits) { float a = real - m.Real(v.T); if (a >= 0f && a < 0.22f) shake += V2.FromAngle(a * 95f + v.T * 7f) * (v.Shake * (1f - a / 0.22f)); }
      foreach (var s in m.Shots) { float a = t - s.T; if (s.From == null && a >= 0f && a < 0.06f) shake += new V2(-0.7f * s.Kick * (1f - a / 0.06f), 0f); }
      var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); set("camZoom", zoom); set("camFocus", home + (var_("RMBODY", "0") == "1" ? new V2(14f, -14f) + RiotMocks.XY(m.Base(t)) : m.Look + RiotMocks.XY(m.Base(t)) * m.Follow) - new V2(lean.X, -lean.Y) + shake); set("trauma", 0f);
      if (i >= from && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(var_("RMLABEL", "0") == "1" ? t.ToString("0.00") : ""); }
      else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames, {1} rounds", n, m.Shots.Count); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    /// A move of the mockup. Body: KatanaMoves.cs's pose language (h the right hand, on the grip; b the way the gun points; g the left hand on the gun, else l; the feet, the
    /// chest, the whole body), in the figure's units (0.81 px and up), in the frame that turns, tips and lifts with the body. Everything else in px from where it began: x ahead,
    /// y to its right, z up.
    public sealed class RiotMock
    {
        internal ArenaApp.KtClip Body;
        public float Len, Zoom = 3f, Follow;  // Follow: how much of the body's own way the camera goes along
        public V2 Look = new V2(110f, -8f);
        public Func<float, Vector3> Base = t => Vector3.zero;
        public Func<float, Vector4> Aim = t => new Vector4(0f, 0f, 0f, 0f);   // where the gun is pointed, and how firmly (w): overrides the clip
        public Func<float, float> Lever = null;                // the lever, open (0 to 1)
        public Func<float, Vector4> Shield = null;             // the riot shield in the left hand: its middle in the figure's units, the way it faces (degrees)
        public List<Foe> Foes = new List<Foe>(); public List<Hit> Hits = new List<Hit>(); public List<Shot> Shots = new List<Shot>(); public List<Prop> Props = new List<Prop>(); public List<Gas> Clouds = new List<Gas>(); public List<Panel> Panels = new List<Panel>();
        public sealed class Foe { public Func<float, Vector3> At; public float Stun = 99f, Sup = 99f, Slow = 99f; }
        public sealed class Hit { public float T, Reach = 30f, Size = 1f, Dir, Stop = 0.04f, Shake = 3f; public Vector3 At; public char Kind = 'h'; public bool Gold; }  // h a blow, x a burst, d dust off the floor, s a shot stopped on the shield
        public sealed class Shot { public float T, Size = 1f, Far, Kick = 1f, V = 1100f; public Vector3 To, Muzzle, Mount, Way; public Vector3? From; public bool Seen, Past; public char Kind = 'r'; }  // r a round, s a rubber slug, b a beanbag, k the kettle's shell; From: it comes off something, not out of the gun
        public sealed class Prop { public Func<float, Vector4?> At; public char Kind = 'm'; }  // m a magazine, c a gas canister, s a rubber ball, f a fat shell, g a sting grenade, b an enemy's shot; w: turned over (degrees)
        public struct Gas { public float X, Y, R, From; }
        public sealed class Panel { public Func<float, Vector3> At; public float Round, From, Wide = 34f, High = 20f; }

        /// The move's own time, `real` s in: it holds a moment on each blow.
        public float Script(float real) { float t = real; foreach (var h in Hits) if (t > h.T) t = Mathf.Max(h.T, t - h.Stop); return t; }
        public float Real(float t) { float r = t; foreach (var h in Hits) if (h.T < t) r += h.Stop; return r; }
        public float RealLen => Real(Len);
    }

    public static class RiotMocks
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
        static RiotMock.Hit H(float t, float x, float y, float size = 1f, float dir = 0f, float reach = 20f, float stop = 0.04f, float shake = 2.5f, float z = 24f, char kind = 'h', bool gold = false) => new RiotMock.Hit { T = t, At = V(x, y, z), Size = size, Dir = dir, Reach = reach, Stop = stop, Shake = shake, Kind = kind, Gold = gold };
        static float Jig(int i, float k) => k * Mathf.Sin(i * 12.9898f + 4f) * Mathf.Cos(i * 4.137f);

        /// Someone shot at from `a` to `b`: pushed back a little all the while.
        static Func<float, Vector3> Pelted(float x, float y, float a, float b, float back = 14f, int seed = 0) => t => V(x + back * L(t, a, b) + (On(t, a, b) ? 1.1f * Mathf.Sin(t * 61f + seed) : 0f), y + (On(t, a, b) ? 0.8f * Mathf.Cos(t * 47f + seed) : 0f), 0f);
        static Func<float, Vector3> Thrown(Vector3 at, Vector3 by, float t0, float high) => t => at + by * Out(t, t0, t0 + 0.55f) + V(0f, 0f, high * Hop(t, t0, t0 + 0.46f));

        static void Foe(RiotMock m, Func<float, Vector3> at, float stun = 99f, float sup = 99f, float slow = 99f) => m.Foes.Add(new RiotMock.Foe { At = at, Stun = stun, Sup = sup, Slow = slow });
        static void Fire(RiotMock m, float t, Vector3 to, float size = 1f, bool past = false, float kick = 0.8f, char kind = 'r', float v = 1100f) => m.Shots.Add(new RiotMock.Shot { T = t, To = to, Size = size, Past = past, Kick = kick, Kind = kind, V = v });

        /// Someone moved a little by each of these: (when, x, y).
        static Func<float, Vector3> Nudged(Vector3 at, params Vector3[] by) => t => { Vector3 p = at; foreach (var b in by) p += V(b.y, b.z, 0f) * Out(t, b.x, b.x + 0.2f); return p; };

        /// A slug that goes on from one to the next. Gives back when it gets to each.
        static float[] Slug(RiotMock m, float t, float v, params Vector3[] to)
        {
            var at = new float[to.Length]; Vector3 was = V(50f, 7f, 27f);
            for (int i = 0; i < to.Length; i++)
            {
                m.Shots.Add(new RiotMock.Shot { T = t, To = to[i], From = i == 0 ? (Vector3?)null : was, Size = i == 0 ? 1.5f : 1.25f, Kick = i == 0 ? 2.6f : 0f, Kind = 's', V = v });
                t += (to[i] - was).magnitude / v; at[i] = t;
                m.Hits.Add(H(t, to[i].x, to[i].y, i == 0 ? 1.15f : 0.8f, Mathf.Atan2(to[i].y - was.y, to[i].x - was.x), 9f, i == 0 ? 0.03f : 0f, i == 0 ? 3f : 1f, 24f));
                was = to[i];
            }
            return at;
        }

        // Aiming: the butt in the shoulder, side on
        const string H0 = "9.5 7.5 29", W0 = "34", C0 = "1.5", N0 = "5", R0 = "-8 7 0", F0 = "7.5 -5 0", L0 = "12 -8 24";

        public static RiotMock Of(string id) { var m = Make(id); m.Hits.Sort((a, b) => a.T.CompareTo(b.T)); m.Shots.Sort((a, b) => a.T.CompareTo(b.T)); return m; }
        static RiotMock Make(string id)
        {
            RiotMock m;
            switch (id)
            {
                // ---- Fire: Lever Action. One fat rubber slug at a time, off one enemy onto the next; the gun spun round by its lever to load ----
                case "lever":
                    {
                        m = new RiotMock { Len = 2.28f, Look = new V2(104f, -10f), Zoom = 3.5f };
                        string h = "h 0 " + H0, b = "b 0 0 0", g = "g 0 1", l = "l 0 " + L0, w = "w 0 " + W0, c = "c 0 " + C0, n = "n 0 " + N0, R = "R 0 " + R0, F = "L 0 " + F0;
                        var A = V(158f, 0f, 24f); var B = V(196f, -52f, 24f); var D = V(204f, 48f, 24f); var E = V(238f, -4f, 24f); var T = new[] { 0.24f, 0.96f, 1.68f }; var hit = new List<float[]>();
                        for (int k = 0; k < 3; k++)
                        {
                            float t = T[k], u = -360f * k; hit.Add(k == 0 ? Slug(m, t, 640f, A, B, D) : k == 1 ? Slug(m, t, 640f, A, D, E, B) : Slug(m, t, 640f, A, E, B, D));
                            h += K(t, 9.5f, 7.5f, 29f) + K(t + 0.1f, 9f, 8f, 30f) + K(t + 0.2f, 17f, 14f, 29f) + K(t + 0.38f, 18f, 14f, 25f) + K(t + 0.5f, 9.5f, 7.5f, 29f);
                            b += K(t + 0.1f, 0f, u) + K(t + 0.2f, 6f, u - 70f) + K(t + 0.36f, 6f, u - 310f) + K(t + 0.46f, 0f, u - 360f);
                            g += K(t + 0.06f, 1f) + K(t + 0.14f, 0f) + K(t + 0.42f, 0f) + K(t + 0.5f, 1f); l += K(t + 0.06f, 20f, -3f, 27f) + K(t + 0.2f, 9f, -16f, 23f) + K(t + 0.36f, 12f, -13f, 24f) + K(t + 0.5f, 20f, -3f, 27f);
                            w += K(t, 34f) + K(t + 0.24f, 2f) + K(t + 0.36f, 4f) + K(t + 0.5f, 34f); c += K(t, 1.5f) + K(t + 0.25f, 4f) + K(t + 0.5f, 1.5f); n += K(t, 7f) + K(t + 0.25f, 12f) + K(t + 0.5f, 5f);
                            F += K(t + 0.12f, 7.5f, -5f, 0f) + K(t + 0.24f, 11f, -5f, 4f) + K(t + 0.34f, 13f, -5f, 0f) + K(t + 0.6f, 7.5f, -5f, 0f);
                        }
                        m.Body = C(string.Join("|", h, b, g, l, w, c, n, R, F));
                        m.Aim = t => { float w0 = 0f; foreach (float s in T) w0 = Mathf.Max(w0, S(t, s - 0.2f, s - 0.12f) * (1f - S(t, s + 0.08f, s + 0.13f))); return To(V(A.x, 0f, 25f), w0); };
                        m.Lever = t => { float o = 0f; foreach (float s in T) o = Mathf.Max(o, S(t, s + 0.12f, s + 0.2f) * (1f - S(t, s + 0.38f, s + 0.46f))); return o; };
                        Foe(m, Nudged(V(158f, 0f, 0f), V(hit[0][0], 9f, 2f), V(hit[1][0], 9f, -3f), V(hit[2][0], 9f, 2f)), 99f, hit[1][0]);
                        Foe(m, Nudged(V(196f, -52f, 0f), V(hit[0][1], 4f, -7f), V(hit[1][3], -5f, -5f), V(hit[2][2], -5f, -5f)), 99f, hit[1][3]);
                        Foe(m, Nudged(V(204f, 48f, 0f), V(hit[0][2], 1f, 8f), V(hit[1][1], 5f, 6f), V(hit[2][3], 1f, 7f)), 99f, hit[1][1]);
                        Foe(m, Nudged(V(238f, -4f, 0f), V(hit[1][2], 5f, -5f), V(hit[2][1], 8f, 0f)), 99f, hit[2][1]);
                        return m;
                    }

                // ---- Fire: Riot Drill. Stamp and burst, three times, walking them down; then the butt of the gun ----
                case "drill":
                    {
                        m = new RiotMock { Len = 2.45f, Look = new V2(74f, -10f), Zoom = 3.7f, Follow = 0.55f };
                        string h = "h 0 " + H0, w = "w 0 " + W0, c = "c 0 " + C0, n = "n 0 " + N0, R = "R 0 " + R0, F = "L 0 " + F0; var T = new[] { 0.3f, 0.7f, 1.1f }; const float hit = 1.72f;
                        for (int k = 0; k < 3; k++)
                        {
                            float t = T[k];
                            for (int i = 0; i < 3; i++) Fire(m, t + 0.05f * i, V(150f + 4f * k, Jig(k * 3 + i, 5f), 23f), 1.1f, false, 1f);
                            c += K(t - 0.12f, 0f) + K(t, 4f) + K(t + 0.16f, 2f); n += K(t - 0.12f, 2f) + K(t, 10f) + K(t + 0.16f, 6f);
                            F += K(t - 0.22f, 2f, -5f, 0f) + K(t - 0.1f, 12f, -5f, 9f) + K(t, 13f, -5f, 0f) + K(t + 0.17f, 2f, -5f, 0f);
                            R += K(t - 0.01f, -12f, 7f, 0f) + K(t + 0.08f, -10f, 7f, 4f) + K(t + 0.17f, -5f, 7f, 0f);
                            m.Hits.Add(H(t, 22f * (k + 1) + 10f, -5f, 13f, 0f, 0f, 0f, 2f, 0f, 'd'));
                        }
                        h += ",1.36 9.5 7.5 29,1.54 -1 15 25,1.62 6 13 25,1.72 25 1 32,1.86 24 -6 36,2.02 16 4 30,2.3 " + H0; w += ",1.36 34,1.56 58,1.72 -40,1.86 -52,2.05 0,2.3 " + W0; c += ",1.4 2,1.56 6,1.72 3,1.9 4,2.3 " + C0; n += ",1.4 6,1.56 -4,1.72 24,1.88 22,2.3 " + N0;
                        F += ",1.4 4 -5 0,1.5 0 -5 0,1.72 -9 -6 0,2.0 -9 -6 0,2.3 " + F0; R += ",1.42 -5 7 0,1.55 -2 7 9,1.7 15 6 0,2.0 15 6 0,2.3 " + R0;
                        m.Body = C(h + "|b 0 0 0,1.36 0 0,1.54 -24 62,1.62 -70 60,1.72 -146 14,1.86 -190 22,2.02 -70 40,2.25 0 0|g 0 1|l 0 " + L0 + "|" + w + "|" + c + "|" + n + "|" + R + "|" + F);
                        m.Aim = t => To(V(158f, 0f, 24f), (1f - S(t, 1.34f, 1.42f)) + S(t, 2.2f, 2.32f));
                        m.Base = t => { float x = 0f; foreach (float s in T) x += 22f * S(t, s - 0.2f, s); return V(x + 40f * S(t, 1.5f, hit), 0f, 0f); };
                        m.Hits.Add(H(hit, 143f, -2f, 2.1f, -0.25f, 34f, 0.1f, 11f, 30f, 'h', true)); m.Hits.Add(H(hit, 118f, 6f, 18f, 0f, 0f, 0f, 0f, 0f, 'd')); m.Hits.Add(H(hit + 0.1f, 194f, -22f, 1f, 0f, 14f, 0f, 3f, 24f, 'h', true)); m.Hits.Add(H(hit + 0.13f, 200f, 24f, 1f, 0f, 14f, 0f, 2f, 24f, 'h', true));
                        Func<float, Vector3> pelt = Pelted(148f, 0f, 0.4f, 1.3f, 8f), thrown = Thrown(V(156f, 0f, 0f), V(92f, -6f, 0f), hit, 26f);
                        Foe(m, t => t < hit ? pelt(t) : thrown(t), hit, 0.8f); Foe(m, Thrown(V(190f, -26f, 0f), V(44f, -30f, 0f), hit + 0.1f, 16f), hit + 0.1f, 1.2f); Foe(m, Thrown(V(196f, 28f, 0f), V(42f, 30f, 0f), hit + 0.13f, 16f), hit + 0.13f, 1.2f);
                        return m;
                    }

                // ---- Fire: Behind the Shield. A riot shield on the left arm, the gun beside it; it walks them down and their shots stop on it ----
                case "shield":
                    {
                        m = new RiotMock { Len = 2.72f, Look = new V2(82f, -10f), Zoom = 3.8f, Follow = 0.4f };
                        var stops = new[] { 0.95f, 1.03f, 1.12f, 1.2f, 1.31f, 1.38f, 1.48f, 1.56f };
                        Func<float, float> jolt = t => { float k = 0f; foreach (float s in stops) if (t >= s) k += Mathf.Exp((s - t) / 0.06f); return Mathf.Min(1.6f, k); };
                        m.Base = t => V(48f * (L(t, 0.1f, 2.6f) - 0.12f * S(t, 0.95f, 1.5f)), 0f, 0f);
                        for (int k = 0; k < 11; k++) { float t = 0.22f + 0.215f * k; var to = k % 3 == 1 ? V(172f, -36f, 23f) : k % 3 == 2 ? V(176f, 38f, 23f) : V(160f, 2f, 23f); Fire(m, t, to, 1.1f, false, 0.7f); }
                        string R = "R 0 -9 8 0", F = "L 0 8 -7 0";
                        for (int k = 0; k < 4; k++) { float t = 0.1f + 0.62f * k; F += K(t, 5f, -7f, 0f) + K(t + 0.14f, 9f, -7f, 4f) + K(t + 0.28f, 11f, -7f, 0f) + K(t + 0.6f, 5.2f, -7f, 0f); R += K(t + 0.3f, -11f, 8f, 0f) + K(t + 0.44f, -7f, 8f, 4f) + K(t + 0.58f, -5f, 8f, 0f); }
                        m.Body = C("h 0 15 14 26|b 0 0 0|g 0 0|l 0 14 -4 23|w 0 -10,.9 -10,1.0 -4,1.6 -4,1.8 -10|c 0 6,.85 6,1 9,1.6 9,1.8 6|n 0 15,.85 15,1 20,1.6 20,1.8 15|" + R + "|" + F);
                        m.Aim = t => { var a = V(160f, 2f, 24f); foreach (var s in m.Shots) if (t > s.T - 0.11f) a = s.To; return To(a, 1f); };
                        m.Shield = t => new Vector4(21.5f - 3f * jolt(t), -6f, 24f + 0.5f * Mathf.Sin(t * 9f), 26f);
                        for (int k = 0; k < stops.Length; k++)
                        {
                            float at = stops[k], x1 = m.Base(at).x + 31f, y0 = k % 3 == 0 ? 2f : k % 3 == 1 ? -36f : 38f, y1 = -4f + 9f * Jig(k + 2, 1.4f), z = 20f + 8f * Jig(k + 5, 1f), x0 = 158f, go = at - (x0 - x1) / 300f;
                            m.Props.Add(new RiotMock.Prop { Kind = 'b', At = t => On(t, go, at) ? new Vector4(Mathf.Lerp(x0, x1, L(t, go, at)), Mathf.Lerp(y0, y1, L(t, go, at)), z, 0f) : (Vector4?)null });
                            m.Hits.Add(H(at, x1, y1, 1f, 3.14f, 0f, 0f, 1.6f, z, 's'));
                        }
                        Foe(m, Pelted(170f, 2f, 0.4f, 2.6f, 14f), 99f, 1.6f); Foe(m, Pelted(182f, -36f, 0.5f, 2.6f, 10f, 2), 99f, 1.8f); Foe(m, Pelted(186f, 38f, 0.8f, 2.6f, 10f, 4), 99f, 2f);
                        return m;
                    }

                // ---- Alt: Gas Punt. A canister dropped and booted through the crowd, leaking all the way ----
                case "punt":
                    {
                        m = new RiotMock { Len = 2.7f, Look = new V2(120f, -10f), Zoom = 2.95f };
                        const float kick = 0.5f, stop = 1.3f; Func<float, float> along = t => 20f + 205f * Out(t, kick, stop);
                        Func<float, float> when = x => { float t = kick; while (t < stop && along(t) < x) t += 0.004f; return t; };
                        m.Body = C("h 0 " + H0 + ",.14 6 14 25,.5 -2 17 30,.7 0 17 28,1.2 6 13 25,1.6 " + H0 + "|b 0 0 0,.14 24 -38,.5 58 -10,.8 40 -30,1.3 10 -20,1.6 0 0|g 0 1,.08 0,1.4 0,1.6 1|l 0 " + L0 + ",.1 1 -11 18,.2 15 -5 28,.27 16 -4 27,.38 14 -14 30,.52 2 -20 33,.72 6 -17 29,1.4 14 -8 24"
                            + "|w 0 34,.16 0,.36 24,.5 -26,.66 -22,1.1 0,1.6 34|c 0 1.5,.3 4,.5 1,.62 0,.95 4,1.6 1.5|n 0 5,.2 12,.36 10,.5 -12,.64 -16,.95 8,1.6 5|u 0 0,.46 0,.6 3,.74 0,2 0"
                            + "|R 0 " + R0 + ",.2 -8 7 0,.36 -21 7 13,.45 -4 5 3,.5 14 3 5,.58 26 1 20,.68 24 2 21,.84 12 5 7,.95 13 6 0,1.35 13 6 0,1.48 2 7 4,1.6 " + R0 + "|L 0 " + F0 + ",.16 7 -5 0,.24 12 -5 4,.32 10 -5 0,.95 -5 -6 0,1.35 -5 -6 0,1.6 " + F0);
                        m.Props.Add(new RiotMock.Prop { Kind = 'c', At = t => t < 0.12f ? (Vector4?)null : t < 0.27f ? new Vector4(Mathf.Lerp(4f, 20f, S(t, 0.12f, 0.22f)), Mathf.Lerp(-13f, -3f, S(t, 0.12f, 0.24f)), Mathf.Lerp(18f, 32f, S(t, 0.12f, 0.22f)), 0f)
                            : t < kick ? new Vector4(20f, 2f - 5f * (1f - L(t, 0.27f, kick)), 32f - 25f * L(t, 0.27f, kick) * L(t, 0.27f, kick), 60f * L(t, 0.27f, kick))
                            : new Vector4(along(t), 2f + 6f * L(t, kick, stop) + 9f * Mathf.Sin((t - kick) * 9f) * (1f - L(t, kick, stop)), 5f + 17f * Mathf.Abs(Mathf.Sin((t - kick) * 11f)) * (1f - L(t, kick, stop)), 1900f * Out(t, kick, stop)) });
                        m.Hits.Add(H(kick, 21f, 2f, 1.4f, 0f, 0f, 0.06f, 7f, 8f, 'h', true)); m.Hits.Add(H(kick, 14f, 2f, 15f, 0f, 0f, 0f, 0f, 0f, 'd'));
                        for (int k = 0; k < 9; k++) { float x = 38f + 21f * k; m.Clouds.Add(new RiotMock.Gas { X = x, Y = 3f + 3f * Jig(k, 1f), R = 25f, From = when(x) }); }
                        m.Clouds.Add(new RiotMock.Gas { X = 222f, Y = 6f, R = 76f, From = stop - 0.12f });
                        foreach (var a in new[] { V(84f, 12f, 0f), V(118f, -10f, 0f), V(152f, 14f, 0f) }) { float t0 = when(a.x - 8f); float y = a.y > 0f ? 22f : -22f; Foe(m, Thrown(a, V(14f, y, 0f), t0, 22f), t0, t0, t0); m.Hits.Add(H(t0, a.x - 8f, a.y * 0.6f, 0.9f, 0f, 12f, 0.02f, 3f, 14f)); }
                        foreach (var a in new[] { V(204f, -34f, 0f), V(238f, -16f, 0f), V(214f, 44f, 0f), V(252f, 28f, 0f) }) { int s = (int)a.x; Foe(m, t => a + (t > stop ? V(1.3f * Mathf.Sin(t * 17f + s), 0.8f * Mathf.Sin(t * 13f + s), 0f) : Vector3.zero), 99f, stop, stop); }
                        return m;
                    }

                // ---- Alt: Sting Ball. Slammed into the floor: it hops up and goes off, and the rubber balls go round and round between them ----
                case "sting":
                    {
                        m = new RiotMock { Len = 2.35f, Look = new V2(100f, -14f), Zoom = 3.2f };
                        const float slam = 0.46f, pop = 0.72f; Vector3 mid = V(150f, 0f, 34f);
                        m.Body = C("h 0 " + H0 + ",.16 5 15 24,.46 2 16 22,.9 6 14 25,1.4 " + H0 + "|b 0 0 0,.16 26 -34,.46 34 -40,.9 16 -26,1.4 0 0|g 0 1,.08 0,1.2 0,1.4 1|l 0 " + L0 + ",.12 1 -11 18,.3 -7 -11 44,.38 6 -8 47,.46 22 -3 20,.58 18 0 14,.9 12 -10 21,1.2 14 -7 24"
                            + "|w 0 34,.14 10,.32 -34,.46 34,.6 36,1.0 20,1.4 34|c 0 1.5,.16 4,.34 -1,.46 8,.6 9,.95 3,1.4 1.5|n 0 5,.16 10,.34 -16,.46 34,.6 36,.95 8,1.4 5|u 0 0,.2 0,.34 7,.45 0,2 0"
                            + "|R 0 " + R0 + ",.3 -9 7 0,.46 -13 8 0,1.0 -13 8 0,1.3 " + R0 + "|L 0 " + F0 + ",.2 4 -5 0,.34 9 -5 8,.45 15 -6 0,1.0 15 -6 0,1.3 " + F0);
                        Vector3 low = V(56f, -2f, 3f);
                        m.Props.Add(new RiotMock.Prop { Kind = 'g', At = t => t < 0.14f || t >= pop ? (Vector4?)null : t < 0.42f ? new Vector4(Mathf.Lerp(3f, -7f, S(t, 0.14f, 0.3f)) + 24f * S(t, 0.31f, 0.42f), -11f + 3f * S(t, 0.3f, 0.42f), Mathf.Lerp(20f, 54f, S(t, 0.14f, 0.3f)) - 16f * S(t, 0.34f, 0.42f), 0f)
                            : t < slam ? To(Mix(V(24f, -7f, 32f), low, L(t, 0.42f, slam)), 0f) : To(Mix(low, mid, L(t, slam, pop)) + V(0f, 0f, 34f * Hop(t, slam, pop)), 1400f * (t - slam)) });
                        m.Hits.Add(H(slam, 56f, -2f, 0.9f, 0f, 0f, 0.05f, 7f, 5f, 'h', true)); m.Hits.Add(H(slam, 56f, -2f, 20f, 0f, 0f, 0f, 0f, 0f, 'd')); m.Hits.Add(H(pop, mid.x, mid.y, 34f, 0f, 0f, 0.05f, 6f, mid.z, 'x'));
                        var at = new[] { V(118f, -38f, 0f), V(176f, -50f, 0f), V(206f, -6f, 0f), V(172f, 44f, 0f), V(116f, 34f, 0f), V(150f, -4f, 0f) };
                        for (int k = 0; k < at.Length; k++) { var j = Pelted(at[k].x, at[k].y, pop + 0.08f, 1.95f, 0f, k); Vector3 d = (at[k] - V(148f, 0f, 0f)) * 0.2f; Foe(m, t => j(t) + d * L(t, pop, 1.9f), 99f, pop + 0.35f + 0.06f * k); }
                        for (int i = 0; i < 22; i++)
                        {
                            var way = new List<Vector3> { mid }; var ts = new List<float> { pop }; int last = -1;
                            for (int j = 0; ts[ts.Count - 1] < 1.9f; j++)
                            {
                                Vector3 q; bool foe = j % 2 == 0 ? (i + j) % 4 != 3 : (i + j) % 3 == 0; int f = (i * 5 + j * 2 + j * j) % 6;
                                if (foe && f != last) { q = at[f] + V(Jig(i + j, 5f), Jig(i * 3 + j, 5f), 14f + 10f * Mathf.Abs(Jig(i + 7 * j, 1f))); last = f; } else { float a = 2.4f * (i + 3.1f * j); q = V(150f + 88f * Mathf.Cos(a), 78f * Mathf.Sin(a), 2.5f); foe = false; last = -1; }
                                float t = ts[ts.Count - 1] + Mathf.Max(0.07f, (q - way[way.Count - 1]).magnitude / Mathf.Lerp(620f, 380f, L(ts[ts.Count - 1], pop, 1.9f)));
                                way.Add(q); ts.Add(t); if (foe && t < 1.95f) m.Hits.Add(H(t, q.x, q.y, 0.42f, 2.4f * i, 9f, 0f, 0.35f, q.z));
                            }
                            m.Props.Add(new RiotMock.Prop { Kind = 's', At = t => { if (t < pop || t >= ts[ts.Count - 1]) return null; int at0 = 0; while (t >= ts[at0 + 1]) at0++; float u = L(t, ts[at0], ts[at0 + 1]); return To(Mix(way[at0], way[at0 + 1], u) + V(0f, 0f, (4f + 0.14f * (way[at0 + 1] - way[at0]).magnitude) * Mathf.Sin(MathX.Pi * u)), 0f); } });
                        }
                        return m;
                    }

                // ---- Alt: Mag Dump. Feet wide, the gun on its hip, the whole magazine from one side to the other and back ----
                case "dump":
                    {
                        m = new RiotMock { Len = 2.75f, Look = new V2(66f, -6f), Zoom = 2.85f };
                        const float t0 = 0.34f, t1 = 1.74f; Func<float, float> turn = t => -56f * S(t, 0.08f, 0.3f) + 112f * S(t, t0, 1.02f) - 112f * S(t, 1.06f, t1) + 56f * S(t, t1 + 0.04f, 2.1f);
                        Func<float, Vector3> spot = t => { float a = turn(t) * Mathf.Deg2Rad; return V(142f * Mathf.Cos(a), 142f * Mathf.Sin(a), 22f); };
                        string y = "y 0 0", w = "w 0 34,.2 10,1.9 10,2.6 34"; for (float t = 0.08f; t < 2.15f; t += 0.08f) y += K(t, 0.82f * turn(t));
                        m.Body = C("h 0 " + H0 + ",.24 8 12 20,1.76 8 12 20,1.94 11 8 25,2.3 11 8 25,2.6 " + H0 + "|b 0 0 0,1.76 0 0,1.94 -24 26,2.3 -24 26,2.6 0 0|g 0 1,1.8 1,1.88 0,2.2 0,2.42 1|l 0 " + L0 + ",1.8 18 -3 20,1.92 4 -11 17,2.0 3 -11 17,2.15 15 0 14,2.21 16 1 20,2.28 15 0 17,2.45 20 0 26"
                            + "|" + y + "|" + w + "|c 0 1.5,.24 7,1.76 7,2.0 4,2.6 1.5|n 0 5,.24 -9,1.76 -9,1.95 8,2.3 8,2.6 5|R 0 " + R0 + ",.12 -8 9 5,.24 -8 13 0,2.2 -8 13 0,2.4 -8 9 3,2.6 " + R0 + "|L 0 " + F0 + ",.14 8 -9 4,.26 8 -12 0,2.2 8 -12 0,2.6 " + F0);
                        m.Aim = t => To(spot(t), S(t, 0.12f, 0.26f) * (1f - S(t, 1.78f, 1.86f)));
                        var at = new[] { -54f, -30f, -4f, 22f, 47f }; var far = new[] { 136f, 158f, 142f, 160f, 138f }; var first = new float[5];
                        for (int k = 0; k < 5; k++) { float t = t0; while (turn(t) < at[k] - 7f && t < 1.04f) t += 0.004f; first[k] = t; float back = 1.06f; while (turn(back) > at[k] + 7f) back += 0.004f; float b0 = back, x = far[k] * Mathf.Cos(at[k] * Mathf.Deg2Rad), yy = far[k] * Mathf.Sin(at[k] * Mathf.Deg2Rad); var p1 = Pelted(x, yy, t + 0.08f, t + 0.3f, 0f, k); var p2 = Pelted(0f, 0f, b0 + 0.08f, b0 + 0.3f, 0f, k); Vector3 d = V(x, yy, 0f).normalized * 9f; Foe(m, q => p1(q) + p2(q) + d * (L(q, t + 0.08f, t + 0.3f) + L(q, b0 + 0.08f, b0 + 0.3f)), b0 + 0.15f, t + 0.12f); }
                        for (int i = 0; i < 44; i++) { float t = t0 + (t1 - t0) * i / 44f, a = turn(t); int near = -1; for (int k = 0; k < 5; k++) if (Mathf.Abs(at[k] - a) < 9.5f) near = k; float r = (near >= 0 ? far[near] - 4f : 142f), g = (a + Jig(i, 2.5f)) * Mathf.Deg2Rad; Fire(m, t, V(r * Mathf.Cos(g), r * Mathf.Sin(g), 22f), 1.15f, near < 0, 0.75f); }
                        m.Props.Add(new RiotMock.Prop { At = t => On(t, 1.8f, 2.15f) ? new Vector4(20f, 3f + 16f * (t - 1.8f), Mathf.Max(2f, 22f - 380f * (t - 1.8f) * (t - 1.8f)), 420f * (t - 1.8f)) : (Vector4?)null });
                        m.Props.Add(new RiotMock.Prop { At = t => On(t, 1.98f, 2.2f) ? new Vector4(Mathf.Lerp(6f, 21f, S(t, 1.98f, 2.16f)), Mathf.Lerp(-13f, 2f, S(t, 1.98f, 2.16f)), Mathf.Lerp(17f, 16f, L(t, 1.98f, 2.12f)) + 6f * S(t, 2.14f, 2.2f), 0f) : (Vector4?)null });
                        m.Hits.Add(H(2.21f, 22f, 3f, 0.5f, 0f, 0f, 0.02f, 2f, 24f));
                        return m;
                    }

                // ---- Alt: Kettle. One shell over their heads: four riot barriers come down round them and slide shut ----
                case "kettle":
                    {
                        m = new RiotMock { Len = 2.6f, Look = new V2(112f, -22f), Zoom = 2.95f };
                        const float shot = 0.36f, down = 0.98f; Vector3 top = V(186f, 0f, 118f); float burst = shot + (top - V(28f, 6f, 54f)).magnitude / 620f;
                        m.Body = C("h 0 " + H0 + ",.22 10 9 25,.5 10 9 24,.9 10 9 26,1.3 13 9 21,2.3 13 9 21,2.55 " + H0 + "|b 0 0 0,.22 0 46,.55 0 48,.9 0 20,1.3 -52 -30,2.3 -52 -30,2.55 0 0|g 0 1,1.08 1,1.2 0,2.2 0,2.5 1|l 0 " + L0 + ",1.1 20 -4 22,1.26 24 -13 37,1.42 22 -15 36,1.56 17 -8 30,1.7 18 -7 30,2.2 16 -6 24"
                            + "|w 0 34,.22 26,.9 26,1.3 -8,2.3 -8,2.55 34|c 0 1.5,.22 6,.5 7,.9 3,1.3 1,2.55 1.5|n 0 5,.22 -10,.5 -14,.9 0,1.3 4,2.55 5|R 0 " + R0 + ",.2 -12 9 0,.9 -12 9 0,1.2 " + R0 + "|L 0 " + F0 + ",.2 9 -6 0,.9 9 -6 0,1.2 " + F0);
                        m.Shots.Add(new RiotMock.Shot { T = shot, To = top, Size = 1.8f, Kick = 2.8f, Kind = 'k', V = 620f });
                        m.Hits.Add(H(burst, top.x, top.y, 26f, 0f, 0f, 0.03f, 3f, top.z, 'x'));
                        for (int k = 0; k < 4; k++)
                        {
                            float a = 90f * k, g = a * Mathf.Deg2Rad, fall = down + 0.035f * k; var d = V(Mathf.Cos(g), Mathf.Sin(g), 0f);
                            m.Panels.Add(new RiotMock.Panel { Round = a, From = burst, At = t => V(186f, 0f, 0f) + d * (Mathf.Lerp(8f, 78f, Out(t, burst, fall)) - 40f * S(t, 1.3f, 1.62f)) + V(0f, 0f, 118f * (1f - Mathf.Pow(L(t, burst, fall), 2f)) + (t > fall ? 4f * Hop(t, fall, fall + 0.1f) : 0f)) });
                            m.Hits.Add(H(fall, 186f + 78f * d.x, 78f * d.y, 28f, 0f, 0f, 0.012f, 7f, 0f, 'd'));
                        }
                        m.Hits.Add(H(1.62f, 186f, 0f, 1.6f, 0f, 60f, 0.05f, 7f, 30f, 'h', true));
                        var from = new[] { V(150f, -30f, 0f), V(196f, -44f, 0f), V(232f, -8f, 0f), V(208f, 38f, 0f), V(156f, 34f, 0f), V(184f, 0f, 0f) }; var to = new[] { V(172f, -14f, 0f), V(190f, -17f, 0f), V(204f, -4f, 0f), V(196f, 15f, 0f), V(172f, 14f, 0f), V(184f, -1f, 0f) };
                        for (int k = 0; k < 6; k++) { int j = k; Foe(m, t => Mix(from[j], to[j], S(t, 1.32f, 1.62f)) + (t > 1.62f ? V(1.2f * Mathf.Sin(t * 23f + j), 0.9f * Mathf.Cos(t * 19f + j), 0f) : Vector3.zero), 1.62f, down); }
                        return m;
                    }

                // ---- Alt: Beanbag. One fat shell by hand into the breech, and somebody leaves ----
                case "beanbag":
                    {
                        m = new RiotMock { Len = 2.3f, Look = new V2(118f, -10f), Zoom = 3f };
                        const float shot = 0.8f, v = 760f; float hit = shot + (112f - 52f) / v;
                        m.Body = C("h 0 " + H0 + ",.16 12 8 22,.5 12 8 22,.64 " + H0 + ",1.3 9 8 28,2.1 " + H0 + "|b 0 0 0,.16 -34 14,.42 -34 14,.47 -34 6,.62 0 0|g 0 1,.06 1,.12 0,.5 0,.62 1|l 0 " + L0 + ",.06 20 -3 25,.2 2 -11 17,.27 2 -11 17,.4 17 -1 34,.46 18 1 27,.62 21 -3 26"
                            + "|w 0 34,.18 6,.44 10,.62 38,.8 38,1.2 34,2.1 34|c 0 1.5,.2 4,.62 4,.8 5,1.2 6,1.6 4,2.1 1.5|n 0 5,.2 13,.44 14,.62 12,.8 13,.92 -14,1.3 4,2.1 5|R 0 " + R0 + ",.5 -8 7 0,.64 -14 9 0,1.5 -14 9 0,1.75 -11 8 4,2.0 " + R0 + "|L 0 " + F0 + ",.5 7.5 -5 0,.6 11 -6 5,.68 13 -6 0,1.6 13 -6 0,2.1 " + F0);
                        m.Aim = t => To(V(112f, 0f, 25f), S(t, 0.54f, 0.64f));
                        m.Base = t => V(-40f * Out(t, shot + 0.005f, 1.25f), 0f, 0f);
                        m.Props.Add(new RiotMock.Prop { Kind = 'f', At = t => On(t, 0.26f, 0.47f) ? new Vector4(Mathf.Lerp(4f, 23f, S(t, 0.26f, 0.41f)), Mathf.Lerp(-13f, 1f, S(t, 0.26f, 0.41f)), Mathf.Lerp(19f, 42f, S(t, 0.26f, 0.4f)) - 10f * S(t, 0.41f, 0.47f), 0f) : (Vector4?)null });
                        m.Hits.Add(H(0.47f, 24f, 2f, 0.5f, 0f, 0f, 0.02f, 2f, 32f));
                        m.Shots.Add(new RiotMock.Shot { T = shot, To = V(112f, 0f, 25f), Size = 3f, Kick = 5f, Kind = 'b', V = v });
                        m.Hits.Add(H(hit, 112f, 0f, 2.4f, 0f, 12f, 0.12f, 13f, 25f, 'h', true)); m.Hits.Add(H(shot, -16f, 6f, 24f, 0f, 0f, 0f, 0f, 0f, 'd'));
                        Func<float, Vector3> fly = t => V(120f + 172f * (0.55f * L(t, hit, hit + 0.55f) + 0.45f * Out(t, hit, hit + 0.55f)), 0f, 22f * Hop(t, hit, hit + 0.5f)); Foe(m, fly, hit);
                        Func<float, float> when = x => { float t = hit; while (fly(t).x < x && t < 3f) t += 0.004f; return t; };
                        foreach (var a in new[] { V(172f, -10f, 0f), V(208f, 12f, 0f), V(246f, -9f, 0f) }) { float t0 = when(a.x - 16f); Foe(m, Thrown(a, V(40f, a.y * 4.6f, 0f), t0, 26f), t0); m.Hits.Add(H(t0, a.x - 6f, a.y * 0.5f, 1.2f, 0f, 13f, 0.03f, 5f, 24f)); }
                        Foe(m, t => V(196f, 60f, 0f)); m.Hits.Add(H(hit + 0.56f, 292f, 0f, 20f, 0f, 0f, 0f, 3f, 0f, 'd'));
                        return m;
                    }
            }
            throw new Exception("no such move: " + id);
        }
    }

    public partial class ArenaApp
    {
        public static RiotMock RrNow;
        public static float RrT, RrReal;
        public static V2 RrHome;
        readonly KtBody rrBody = new KtBody();
        readonly float[] rrV = new float[KtN];
        static readonly Rgba RrHot = new Rgba(1f, 0.86f, 0.5f), RrFire = new Rgba(1f, 0.5f, 0.12f), RrPale = new Rgba(1f, 0.98f, 0.92f), RrBrass = new Rgba(1f, 0.78f, 0.32f), RrInk = new Rgba(0.03f, 0.03f, 0.05f), RrDust = new Rgba(0.55f, 0.57f, 0.64f);

        static bool RrOn(Player p) => RrNow != null && p != null && p.Weapon != null && p.Weapon.Id == WeaponId.RiotRepeater;

        /// The body `t` into the script.
        void RrPose(float t, float[] v)
        {
            for (int k = 0; k < KtN; k++)
                v[k] = RrNow.Body.At(k, t, 0f);
            float calm = Mathf.Sin(RrReal * 2.4f);
            v[KtHand + 2] += 0.4f * calm; v[KtLeft + 2] += 0.4f * calm; v[KtCrouch] += 0.35f * calm;
            float kick = 0f;  // (thrown back by each shot)
            foreach (var h in RrNow.Shots)
                if (h.From == null && t >= h.T && t - h.T < 0.6f)
                    kick += h.Kick * Mathf.Exp((h.T - t) / 0.09f);
            kick = Mathf.Min(kick, 3.5f);
            v[KtLean] -= 4.5f * kick; v[KtTwist] += 3f * kick; v[KtCrouch] += 0.6f * kick;
        }

        KtBody RrK(Player p)
        {
            var k = rrBody;
            k.Weapon = p.Weapon.Id;
            RrPose(RrT, k.Now);
            if (feel.TryGetValue(p.Id, out var speed))
                speed.GhostN = 0;
            k.Stepped = true; k.Walks = false; k.Legs = 9f; k.At = KtClock - 1f; k.LegsOn = 1f; k.Clock = KtClock; k.Path.Clear();
            return k;
        }

        // the arena's px (from the player's place) and the figure's own frame
        static Vector3 RrFig(float[] v, Vector3 px, float u)
        {
            var hips = new Vector3(0f, 0f, KtHips);
            return KtUnturn(v, px / u - hips - new Vector3(0f, 0f, v[KtUp])) + hips;
        }
        static Vector3 RrOut(float[] v, Vector3 fig, float u)
        {
            var d = KtTurn(v, fig - new Vector3(0f, 0f, KtHips));
            return new Vector3(d.x, d.y, d.z + KtHips + v[KtUp]) * u;
        }

        /// The gun at `t`: its grip, the way it points and its top, in the figure's frame, kicked back by what it has just fired.
        void RrGun(float[] v, float t, float u, out Vector3 at, out Vector3 way, out Vector3 up)
        {
            float r = v[KtBlade] * Mathf.Deg2Rad, q = v[KtBlade + 1] * Mathf.Deg2Rad;
            at = KtV(v, KtHand);
            way = new Vector3(Mathf.Cos(r) * Mathf.Cos(q), Mathf.Sin(r) * Mathf.Cos(q), Mathf.Sin(q));
            up = Vector3.Cross(way, new Vector3(-Mathf.Sin(r), Mathf.Cos(r), 0f));
            var aim = RrNow.Aim(t);
            if (aim.w > 0f)
                way = Vector3.Lerp(way, (RrFig(v, new Vector3(aim.x, aim.y, aim.z) - RrNow.Base(t), u) - at).normalized, Mathf.Clamp01(aim.w)).normalized;
            float kick = 0f;
            foreach (var h in RrNow.Shots)
                if (h.From == null && t >= h.T && t - h.T < 0.4f)
                    kick += h.Kick * Mathf.Exp((h.T - t) / 0.055f);
            kick = Mathf.Min(kick, 3.4f);
            at -= way * (2f * kick);
            way = (way + up * (0.06f * kick)).normalized;
            up = (up - way * Vector3.Dot(up, way)).normalized;
        }

        const float RrFar = 25.8f * SdK;  // from the grip to the muzzle

        static readonly Rgba RrSteel = new Rgba(0.2f, 0.27f, 0.42f), RrEdge = new Rgba(0.1f, 0.13f, 0.2f), RrGlass = new Rgba(0.6f, 0.82f, 1f), RrWarn = new Rgba(1f, 0.78f, 0.2f), RrWhite = new Rgba(0.92f, 0.95f, 1f);
        static readonly string[] RrLetters = { "110101110101", "111010010111", "111101101111", "111010010010" };

        /// A riot barrier: its middle, the way it faces, its top; half as wide and high as that; `seen`: which side the camera sees (1 its face, -1 its back).
        void RrPanel(Vector3 c, Vector3 face, Vector3 up, float wide, float high, int seen)
        {
            Vector3 x = Vector3.Cross(up, face); Func<float, float, float, Vector3> at = (a, b, d) => c + x * a + up * b + face * d;
            M3OBox(c, x, up, face, new Vector3(wide, high, 0.9f), RrSteel);
            foreach (int s in new[] { -1, 1 })
            {
                m3Bias = s == seen ? 1.5f : 0f;
                M3OBox(at(s * wide, 0f, 0f), x, up, face, new Vector3(1.1f, high + 0.8f, 1.5f), RrEdge);
                M3OBox(at(0f, s * high, 0f), x, up, face, new Vector3(wide + 0.8f, 1.1f, 1.5f), RrEdge);
                M3OBox(at(0f, high * 0.52f, s * 0.8f), x, up, face, new Vector3(wide * 0.8f, high * 0.24f, 0.5f), RrGlass, false);
                M3OBox(at(0f, -high * 0.72f, s * 0.8f), x, up, face, new Vector3(wide * 0.9f, high * 0.11f, 0.5f), RrWarn);
            }
            m3Bias = 0f;
        }

        /// The whole Soldier: the figure in its pose, the gun, the shield, the barriers.
        bool RrSoldier(Player p, float r, float t, Rgba col)
        {
            EngFrame(p.Disp, p.Aim, r, t, col.A, p.Flash > 0f ? 0.85f : 0f);
            if (!PvModelBegin(mO))
                return false;
            float unit = mU, u = p.Def.BodyR / 18f * MsHeroU;
            MsBeginHere(unit * M3Scale, MsHeroEdge(p.Def.Color));
            HeroLean(p);
            msCast = true;
            var v = RrK(p).Now;
            int role = Mathf.Min((int)p.Role, 2);
            RrGun(v, RrT, u, out var rh, out var way, out var up);
            var body = WpBodyOf(p.Id);
            if (body.R.sqrMagnitude > 1f)  // (no further than the arm goes)
                rh = body.R + Vector3.ClampMagnitude(rh - body.R, 27f);
            Vector3 fore = rh + way * (11.4f * SdK) - up * (1.4f * SdK), lh = Vector3.Lerp(KtV(v, KtLeft), fore, Mathf.Clamp01(v[KtGrip]));
            var sh = RrNow.Shield == null ? new Vector4(0f, 0f, 0f, 0f) : RrNow.Shield(RrT);
            if (RrNow.Shield != null)
                lh = new Vector3(sh.x - 5f, sh.y - 1f, sh.z);
            if (body.L.sqrMagnitude > 1f)
                lh = body.L + Vector3.ClampMagnitude(lh - body.L, 27f);
            mU = unit * MsHeroU;
            heroRodR = way; heroRodL = Vector3.Lerp(new Vector3(0.2f, 0f, 1f), way, v[KtGrip]).normalized; heroTwist = float.NaN; heroBrace = 0f; heroElbowR = Vector3.zero; sdOn = false; sdMoveNow = null;
            MsHero(p, role, rh, lh, true, true, t);
            heroRodL = heroRodR = Vector3.right;
            mU = unit * MsHeroU;
            msGloss = 0.7f; m3Bias = 0f;
            OaPart("RiotRepeater", rh, way, up, SdK, 1f);
            if (RrNow.Lever != null)  // (a loop of steel under the grip)
            {
                float a = -1.1f * RrNow.Lever(RrT); Vector3 side = Vector3.Cross(up, way), d = way * Mathf.Cos(a) - up * Mathf.Sin(a) * -1f, e = Vector3.Cross(d, side); Vector3 o = rh + way * 3.4f - up * 1f;
                M3OBox(o - e * 4f, d, side, e, new Vector3(0.7f, 0.8f, 4.6f), RrBrass); M3OBox(o - e * 8.4f - d * 4f, d, side, e, new Vector3(4.6f, 0.8f, 0.7f), RrBrass); M3OBox(o - e * 5.4f - d * 8f, d, side, e, new Vector3(0.7f, 0.8f, 3.4f), RrBrass);
            }
            if (RrNow.Shield != null)
            {
                Vector3 c = new Vector3(sh.x, sh.y, sh.z), f = KtWay(sh.w, 0f), x = new Vector3(-f.y, f.x, 0f);
                RrPanel(c, f, Vector3.forward, 10f, 21f, 1);
                foreach (int s in new[] { -1, 1 }) { float a = 0.5f; Vector3 out1 = (x * Mathf.Cos(a) - f * Mathf.Sin(a)) * s; RrPanel(c + x * (10f * s) + out1 * 3.6f, Vector3.Cross(out1, Vector3.forward) * -s, Vector3.forward, 3.6f, 19.5f, 1); }
            }
            foreach (var q in RrNow.Panels)
                if (RrT >= q.From && q.Round != 90f)  // (the near one goes over the enemies: RrNear)
                {
                    Vector3 c = q.At(RrT) + new Vector3(0f, 0f, q.High);
                    RrPanel(RrFig(v, c - RrNow.Base(RrT), u), KtUnturn(v, KtWay(q.Round, 0f)), KtUnturn(v, Vector3.forward), q.Wide / u, q.High / u, q.Round == 270f ? -1 : 0);
                }
            msCast = false;
            MsEnd(MsHeroKey(p.Id, 0), p.Aim, Time.frameCount);
            PvModelEnd();
            return true;
        }

        // --- What it fires ---------------------------------------------------------------------------------------------------------

        static Vector3 RrArena(Vector3 px, V2 dir, V2 side) => new Vector3(RrHome.X + dir.X * px.x + side.X * px.y, RrHome.Y + dir.Y * px.x + side.Y * px.y, Mathf.Max(1.5f, px.z));

        static readonly Rgba RrCyan = new Rgba(0.48f, 0.85f, 1f), RrRubber = new Rgba(1f, 0.52f, 0.16f), RrCanvas = new Rgba(0.86f, 0.74f, 0.5f), RrGasCol = new Rgba(0.92f, 0.9f, 0.7f);

        void RrFx(bool glow)
        {
            if (RrNow == null)
                return;
            var p = game.Players.Values.FirstOrDefault(RrOn);
            if (p == null)
                return;
            var m = RrNow;
            float u = p.Def.BodyR / 18f * MsHeroU;
            KtAxes(p.Aim, out V2 dir, out V2 side);
            int n = 0;
            if (!glow)
                foreach (var c in m.Clouds)
                    RrCloud(c, n++, dir, side);
            if (!glow)
                foreach (var q in m.Panels)
                    if (RrT >= q.From && q.Round == 90f)
                        RrNear(q.At(RrT), q.Wide, q.High, dir, side);
            foreach (var s in m.Shots)
            {
                n++;
                float a = RrT - s.T;
                if (a < 0f || a > 1.1f)
                    continue;
                if (!s.Seen)  // (from where the gun was, whatever it does after)
                {
                    if (s.From != null) s.Muzzle = s.From.Value;
                    else
                    {
                        RrPose(s.T - 0.0005f, rrV);
                        RrGun(rrV, s.T - 0.0005f, u, out var at, out var way, out var up);
                        Vector3 off = m.Base(s.T);
                        s.Mount = RrOut(rrV, at + way * 2f + up * 4f, u) + off; s.Muzzle = RrOut(rrV, at + way * RrFar + up * 2.5f, u) + off;
                    }
                    s.Way = (s.To - s.Muzzle).normalized; s.Far = (s.To - s.Muzzle).magnitude; s.Seen = true;
                }
                RrShot(s, a, n, dir, side, glow);
            }
            foreach (var q in m.Props)
                RrProp(q, dir, side, glow);
            foreach (var h in m.Hits)
            {
                float a = RrReal - m.Real(h.T);
                if (RrT < h.T || a < 0f || a > 1.4f)
                    continue;
                Vector3 at = RrArena(h.At, dir, side); int seed = (int)(h.T * 977f) + (int)h.At.y;
                float way = (dir * Mathf.Cos(h.Dir) + side * Mathf.Sin(h.Dir)).Angle; V2 c = new V2(at.x, at.y);
                oaCol = h.Gold ? OaGold : RrCyan;
                EfBegin(c, Mathf.Max(6f, at.z));
                switch (h.Kind)
                {
                    case 'x': RrBoom(c, h.At.z, h.Size, a, seed, glow); break;
                    case 'd': if (!glow) RrKickUp(c, h.Size, a, seed); break;
                    case 's': OaStop(at, way, a, seed, glow); break;
                    default: OaHit(at, way, h.Size, a, seed, glow); break;
                }
                EfEnd();
            }
        }

        /// A round, a rubber slug, a beanbag: a wisp and a little light at the muzzle (no flash, as today), its trail, the brass, where it lands.
        void RrShot(RiotMock.Shot s, float a, int seed, V2 dir, V2 side, bool glow)
        {
            Vector3 mz = RrArena(s.Muzzle, dir, side), to = RrArena(s.Past ? s.Muzzle + s.Way * (s.Far + 200f) : s.To, dir, side), run = to - mz; float far = run.magnitude; Vector3 way = run / far; V2 c = new V2(mz.x, mz.y);
            Rgba col = s.Kind == 's' ? RrRubber : s.Kind == 'b' ? RrCanvas : s.Kind == 'k' ? RrWarn : RrCyan;
            if (s.From == null && a < 0.5f)
            {
                EfBegin(c, mz.z);
                float big = Mathf.Min(2.4f, s.Size), f = Mathf.Clamp01(1f - a / 0.07f);
                if (glow) { if (f > 0f) { EfPuff(c, mz.z, 13f * big * f + 4f, col.WithAlpha(0.5f * f)); EfPuff(c, 2f, 26f * big, col.WithAlpha(0.16f * f)); } }
                else
                {
                    int many = s.Kind == 'r' ? 2 : 9; float q = a / (s.Kind == 'r' ? 0.22f : 0.5f);
                    if (q < 1f) for (int k = 0; k < many; k++) { Vector3 d = way * ((8f + 26f * Mathf.Abs(EfNoise(seed + k * 3))) * KnUp(q) * big * 0.6f); EfPuff(new V2(mz.x + d.x + 5f * big * EfNoise(seed + k * 5) * q, mz.y + d.y + 5f * big * EfNoise(seed + k * 7) * q), mz.z + d.z + 9f * q + 4f * EfNoise(seed + k * 11) * q, (1.6f + 4.5f * q) * Mathf.Sqrt(big), new Rgba(0.85f, 0.88f, 0.94f, 0.3f * (1f - q))); }
                }
                EfEnd();
            }
            float go = a * s.V;
            if (go < far)
            {
                Vector3 h = mz + way * go, b = mz + way * Mathf.Max(0f, go - (s.Kind == 'r' ? 42f : s.Kind == 'b' ? 46f : 58f)); V2 hc = new V2(h.x, h.y); float r = s.Kind == 'r' ? 2.6f * s.Size : s.Kind == 'b' ? 6.4f : 3.1f * s.Size;
                EfBegin(hc, h.z);
                if (glow) EfPuff(hc, h.z, r * 3f, col.WithAlpha(s.Kind == 'b' ? 0.25f : 0.5f));
                else
                {
                    EfBar(h, b, r * 1.7f, 0.6f, col.WithAlpha(s.Kind == 'b' ? 0.45f : 0.8f), col.WithAlpha(0f));
                    if (s.Kind == 'r') { EfBall(hc, h.z, r, RrCyan, 10); EfBall(hc, h.z + 0.5f, r * 0.6f, RrPale, 8); }
                    else if (s.Kind == 's')  // (a fat ball of rubber)
                    {
                        EfBall(hc, h.z, r * 1.7f, RrInk, 14); EfBall(hc, h.z + 0.4f, r * 1.35f, col, 14); EfBall(new V2(hc.X - r * 0.35f, hc.Y - r * 0.2f), h.z + r * 0.9f, r * 0.45f, RrPale, 8);
                    }
                    else
                    {
                        Vector3 across = new Vector3(-way.y, way.x, 0f);
                        if (s.Kind == 'b') { EfBall(hc, h.z, r * 1.35f, RrInk, 12); EfBall(hc, h.z + 0.4f, r * 1.05f, col, 12); EfBall(new V2(hc.X - r * 0.3f, hc.Y - r * 0.2f), h.z + r * 0.7f, r * 0.4f, RrPale, 8); }  // (a stuffed bag)
                        else { EfBar(h - way * (r * 1.25f), h + way * (r * 1.25f), r * 2.3f, r * 2.3f, RrInk, RrInk); EfBar(h - way * r, h + way * r, r * 1.8f, r * 1.8f, col.Mix(RrInk, 0.15f), col); EfBar(h - way * (r * 0.3f), h + way * (r * 0.3f), r * 1.8f, r * 1.8f, RrPale, RrPale); }
                        if (s.Kind == 'b') for (int j = 0; j < 4; j++) { float g = a * 34f + j * 1.6f; Vector3 e = (across * Mathf.Cos(g) + Vector3.forward * Mathf.Sin(g)) * 9f - way * 14f; EfBar(h - way * r, h + e, 3.4f, 1.2f, col, RrCanvas.WithAlpha(0.7f)); }  // (its tails)
                    }
                }
                EfEnd();
            }
            float land = a - far / s.V;
            if (land >= 0f && land < 0.16f && !s.Past && s.Kind == 'r')
            {
                float v = land / 0.16f; V2 e = new V2(to.x, to.y);
                EfBegin(e, to.z);
                if (glow) EfPuff(e, to.z, (9f + 9f * v) * s.Size, col.WithAlpha(0.5f * (1f - v)));
                else
                {
                    EfPuff(e, to.z, 5f * s.Size * (1f - v), RrPale.WithAlpha(1f - v));
                    for (int k = 0; k < 5; k++) { Vector3 d = (way * -0.7f + new Vector3(EfNoise(seed * 7 + k), EfNoise(seed * 11 + k), 0.4f + 0.7f * EfNoise(seed * 13 + k))).normalized; float l0 = (4f + 22f * KnUp(v)) * s.Size; EfBar(to + d * l0, to + d * (l0 + 9f * (1f - v)), 1.8f * (1f - v), 0.3f, RrPale.WithAlpha(1f - v), col.WithAlpha(1f - v)); }
                }
                EfEnd();
            }
            float late = s.Kind == 's' ? 0.18f : 0f, w = a - late;  // (the lever throws the slug's case out)
            if (glow || w > 1f || w < 0f || s.From != null || s.Kind == 'k')
                return;
            float fat = s.Kind == 'r' ? 1f : 1.7f;
            Vector3 g0 = RrArena(s.Mount, dir, side); float sp = 58f + 26f * EfNoise(seed * 3), rise = 92f + 30f * EfNoise(seed * 5), z = g0.z + rise * w - 380f * w * w, stop = Mathf.Min(w, 0.6f), turn = seed + w * 19f;  // the brass
            V2 at = new V2(g0.x, g0.y) + side * (sp * stop) - dir * ((14f + 12f * EfNoise(seed * 9)) * stop);
            if (z < 1.5f) { z = 1.5f; turn = seed; }
            Vector3 q0 = new Vector3(Mathf.Cos(turn), Mathf.Sin(turn), z > 1.6f ? 0.6f * Mathf.Sin(turn * 1.3f) : 0f) * (2.1f * fat); float gone = Mathf.Clamp01((1f - w) / 0.25f);
            EfBegin(at, z);
            EfBar(new Vector3(at.X, at.Y, z) - q0, new Vector3(at.X, at.Y, z) + q0, 1.9f * fat, 1.9f * fat, (fat > 1f ? RrRubber : RrBrass).WithAlpha(gone), RrPale.Mix(RrBrass, 0.4f).WithAlpha(gone));
            EfEnd();
        }

        /// The barrier nearest the camera, over the enemies it holds: its window is glass, so they show through it.
        void RrNear(Vector3 px, float wide, float high, V2 dir, V2 side)
        {
            V2 o = new V2(RrHome.X + dir.X * px.x + side.X * px.y, RrHome.Y + dir.Y * px.x + side.Y * px.y), up = dir.Orthogonal();
            EfWall(o, dir, high, 2f * high, Mathf.Max(1f, px.z));
            Action<float, float, float, float, Rgba> box = (x0, z0, x1, z1, c) => Quad(o + dir * x0 + up * z0, o + dir * x1 + up * z0, o + dir * x1 + up * z1, o + dir * x0 + up * z1, c);
            float g0 = high * 0.26f, g1 = high * 0.8f, gx = wide * 0.82f;
            box(-wide, -high, wide, g0, RrSteel); box(-wide, g1, wide, high, RrSteel); box(-wide, g0, -gx, g1, RrSteel); box(gx, g0, wide, g1, RrSteel);
            box(-gx, g0, gx, g1, RrGlass.WithAlpha(0.28f)); box(-gx * 0.7f, g0, -gx * 0.45f, g1, RrPale.WithAlpha(0.22f));
            box(-wide, high - 1.6f, wide, high, RrGlass.Mix(RrSteel, 0.4f)); box(-wide, -high, wide, -high + 1.6f, RrEdge); box(-wide, -high, -wide + 1.6f, high, RrEdge); box(wide - 1.6f, -high, wide, high, RrEdge);
            box(-wide * 0.9f, -high * 0.9f, wide * 0.9f, -high * 0.72f, RrWarn);
            float k = high * 0.19f;
            for (int i = 0; i < 4; i++)
                for (int q = 0; q < 12; q++)
                    if (RrLetters[i][q] == '1')
                    {
                        float x = (i - 1.5f) * k * 4.4f + (q % 3 - 1) * k * 1.15f, z = high * 0.08f - (q / 3) * k * 1.0f;
                        box(x - k * 0.58f, z - k * 0.52f, x + k * 0.58f, z + k * 0.52f, RrWhite);
                    }
            EfEnd();
        }

        /// Tear gas hanging over the floor.
        void RrCloud(RiotMock.Gas g, int seed, V2 dir, V2 side)
        {
            float a = RrT - g.From;
            if (a <= 0f)
                return;
            Vector3 w = RrArena(new Vector3(g.X, g.Y, 0f), dir, side); V2 c = new V2(w.x, w.y); float grow = KnUp(Mathf.Clamp01(a / 0.5f)); int n = g.R > 40f ? 46 : 9;
            EfBegin(c, 12f);
            EfDown(); Circle(c, g.R * grow, RrGasCol.WithAlpha(0.1f), 28); EfUp();
            for (int i = 0; i < n; i++)
            {
                float r = g.R * 0.92f * Mathf.Sqrt((i + 0.5f) / n) * grow, q = i * 2.4f + RrT * 0.5f * (i % 2 == 0 ? 1f : -1f);
                EfPuff(c + V2.FromAngle(q) * r, 6f + (g.R > 40f ? 22f : 12f) * (0.5f + 0.5f * EfNoise(seed + i * 3)) * grow + 2f * Mathf.Sin(RrT * 3f + i), (g.R > 40f ? 17f : 12f) * (0.8f + 0.3f * EfNoise(seed + i * 7)) * (0.4f + 0.6f * grow), RrGasCol.Mix(RrPale, 0.3f * Mathf.Abs(EfNoise(i))).WithAlpha(0.17f));
            }
            EfEnd();
        }

        void RrProp(RiotMock.Prop q, V2 dir, V2 side, bool glow)
        {
            var at = q.At(RrT);
            if (at == null)
                return;
            Vector3 w = RrArena(new Vector3(at.Value.x, at.Value.y, at.Value.z), dir, side); V2 c = new V2(w.x, w.y); float g = at.Value.w * Mathf.Deg2Rad;
            Vector3 along = new Vector3(dir.X * Mathf.Cos(g), dir.Y * Mathf.Cos(g), Mathf.Sin(g)), over = new Vector3(-dir.X * Mathf.Sin(g), -dir.Y * Mathf.Sin(g), Mathf.Cos(g));
            EfBegin(c, w.z);
            if (q.Kind == 'b')
            {
                Rgba red = new Rgba(1f, 0.36f, 0.26f);
                if (glow) EfPuff(c, w.z, 13f, red.WithAlpha(0.5f));
                else { EfBall(c, w.z, 5.6f, red, 10); EfBall(c, w.z + 0.6f, 2.8f, Rgba.White.Mix(red, 0.3f), 8); }
            }
            else if (q.Kind == 's')
            {
                if (glow) EfPuff(c, w.z, 8f, RrRubber.WithAlpha(0.35f));
                else
                {
                    for (int k = 4; k >= 1; k--) { var b = q.At(RrT - 0.014f * k); if (b == null) continue; Vector3 e = RrArena(new Vector3(b.Value.x, b.Value.y, b.Value.z), dir, side); EfBar(w, e, 3.6f - 0.6f * k, 1f, RrRubber.WithAlpha(0.32f), RrRubber.WithAlpha(0.05f)); }
                    EfBall(c, w.z, 4.2f, RrInk, 10); EfBall(c, w.z + 0.4f, 3.4f, RrRubber, 10); EfBall(new V2(c.X - 0.8f, c.Y), w.z + 2f, 1.2f, RrPale, 6);
                }
            }
            else if (glow)
                EfPuff(c, w.z, 7f, RrBrass.WithAlpha(0.2f));
            else if (q.Kind == 'g')
            {
                EfBall(c, w.z, 6f, RrInk, 12); EfBall(c, w.z + 0.3f, 5f, RrRubber, 12); EfBar(w - along * 5f, w + along * 5f, 1.8f, 1.8f, RrInk, RrInk); EfBar(w + over * 4f, w + over * 8f, 3.4f, 3f, new Rgba(0.75f, 0.78f, 0.82f), new Rgba(0.5f, 0.53f, 0.58f));
            }
            else if (q.Kind == 'c' || q.Kind == 'f')
            {
                Rgba skin = q.Kind == 'c' ? new Rgba(0.74f, 0.77f, 0.8f) : RrRubber; float k = q.Kind == 'c' ? 1.15f : 1f;
                EfBar(w - over * (7f * k), w + over * (7f * k), 8.4f * k, 8.4f * k, RrInk, RrInk); EfBar(w - over * (6f * k), w + over * (6f * k), 6.6f * k, 6.6f * k, skin.Mix(RrInk, 0.2f), skin);
                if (q.Kind == 'c') EfBar(w - over * 1.6f, w + over * 1.6f, 7.8f, 7.8f, RrWarn, RrWarn); else EfBar(w - over * 6f, w - over * 2.6f, 7f, 7f, RrBrass, RrBrass);
            }
            else
            {
                EfBar(w - over * 5f, w + over * 5f, 5.4f, 5.4f, RrInk, RrInk); EfBar(w - over * 4.2f, w + over * 4.2f, 3.8f, 3.8f, new Rgba(0.34f, 0.37f, 0.43f), new Rgba(0.5f, 0.54f, 0.62f));
                EfBar(w + over * 2.8f, w + over * 4.6f, 3f, 2.4f, RrBrass, RrPale.Mix(RrBrass, 0.5f));
            }
            EfEnd();
        }

        void RrKickUp(V2 c, float r, float a, int seed)
        {
            float v = a / 0.6f;
            if (v >= 1f)
                return;
            for (int i = 0; i < 8; i++)
                EfPuff(c + V2.FromAngle(i * MathX.Tau / 8f + 0.5f * EfNoise(seed + i)) * (r * (0.3f + 0.9f * KnUp(v))), 4f + 10f * v, r * (0.22f + 0.3f * v), RrDust.WithAlpha(0.34f * (1f - v)));
        }

        /// A grenade going off `z` up: a white ball, fire rolling out of it, splinters, smoke; on the floor, a wave and a scorch.
        void RrBoom(V2 c, float z, float r, float a, int seed, bool glow)
        {
            float u = a / 0.34f, grow = KnUp(u), fade = Mathf.Clamp01(1f - u);
            if (glow)
            {
                if (u < 1f) { EfPuff(c, z, r * (0.45f + 0.35f * grow), RrHot.WithAlpha(0.85f * fade)); EfPuff(c, 3f, r * 0.9f, RrFire.WithAlpha(0.4f * fade)); }
                return;
            }
            if (z < 20f)
            {
                float cool = Mathf.Clamp01(1f - (a - 0.7f) / 0.7f);
                EfDown(); Circle(c, r * 0.42f * KnUp(a / 0.08f), RrInk.WithAlpha(0.6f * cool), 28); EfUp();
                if (u < 1f) { EfWave(c, r * grow, 26f * fade + 4f, RrHot.WithAlpha(0.9f * fade)); EfWave(c, r * grow * 0.95f, 12f * fade + 3f, RrPale.WithAlpha(fade)); }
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
                    EfPuff(c + V2.FromAngle(g) * (r * 0.42f * grow * (0.6f + 0.4f * Mathf.Abs(h))), Mathf.Max(5f, z + r * 0.34f * h * grow), r * (0.13f + 0.07f * Mathf.Abs(EfNoise(seed + i * 17)) - 0.07f * u), (i % 3 == 0 ? RrPale : i % 3 == 1 ? RrHot : RrFire).WithAlpha(0.95f * fade));
                }
                EfPuff(c, Mathf.Max(6f, z), r * 0.3f * Mathf.Clamp01(1f - 2.2f * u), RrPale.WithAlpha(1f));
                for (int i = 0; i < 18; i++)
                {
                    float g = i * 2.4f, h = EfNoise(seed + i * 13); Vector3 d = new Vector3(Mathf.Cos(g), Mathf.Sin(g), z < 20f ? 0.2f + 0.7f * Mathf.Abs(h) : 0.9f * h).normalized, o = new Vector3(c.X, c.Y, z); float l0 = r * (0.25f + 0.75f * grow);
                    if ((o + d * l0).z > 1f)
                        EfBar(o + d * l0, o + d * (l0 + r * 0.22f * fade), 3.6f * fade, 0.4f, RrPale.WithAlpha(fade), RrHot.WithAlpha(fade));
                }
            }
        }
    }
}
