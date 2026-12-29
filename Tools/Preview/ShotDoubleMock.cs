using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// DOUBLEMOCK=<id>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d; doublemock.sh runs it): a move of the Double Barrel's rework acted out by the real figure, gun and enemies in the real
// arena (DoubleMocks below). A mockup: nothing is played by the game's rules, no damage is dealt; Docs/DoubleBarrelRework.md says what each is. doublemock.sh compiles copies of
// three of the game's files that ask this one first, so the game itself has nothing of it.
static partial class Shot {
  static bool DoubleMockClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("DOUBLEMOCK"); if (env == null) return false;
    Func<string, string, string> var_ = (k, no) => Environment.GetEnvironmentVariable(k) ?? no; var inv = System.Globalization.CultureInfo.InvariantCulture;
    var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1; const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    var g = host.Game; g.Bot = false; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    var m = DoubleMocks.Of(q[0]); V2 home = new V2(640f, 450f); foreach (var o in g.Players.Values.Where(p => p != me)) o.Pos = o.Disp = new V2(150f, 820f);
    me.Kit = Kit.Soldier; me.Role = Role.Dps; foreach (var pl in g.Players.Values) pl.Stats = new Stats(); me.Weapon = Defs.WeaponOf(WeaponId.DoubleBarrel); me.Role = me.Weapon.Role; me.Def = Defs.Get(me.Role); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f;
    foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    var foes = new List<Enemy>(); Func<EnemyType, V2, Enemy> put = (type, at) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; return e; };
    foreach (var f in m.Foes) foes.Add(put(EnemyType.Grunt, home + DoubleMocks.XY(f.At(0f)))); var far = put(EnemyType.Brute, new V2(1500f, 80f));
    float zoom = float.Parse(var_("DMZOOM", m.Zoom.ToString(inv)), inv); int len = q.Length > 3 ? int.Parse(q[3]) : Mathf.RoundToInt(m.RealLen * 60f), from = q.Length > 2 ? int.Parse(q[2]) : 0, n = 0;
    var steps = new List<string>(); var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(1275f, 5f, 0f);
    ArenaApp.DmHome = home; ArenaApp.DmNow = m;
    for (int i = -30; i < len; i++) {
      float real = Mathf.Max(0f, i / 60f), t = m.Script(real); ArenaApp.DmT = t; ArenaApp.DmReal = real;
      g.State = MatchState.Fighting; me.InvulnT = 0f; me.Hp = me.MaxHp; me.Flash = 0f; me.FireCd = 1f; me.DbUsed = 0; me.DbReload = 0f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Bullets.Clear(); g.Effects.Clear();
      foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
      V2 at0 = home + DoubleMocks.XY(m.Base(t)); HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(220f, 0f) }; me.Pos = me.Disp = at0;
      me.InvulnT = 9f; Step(host); me.InvulnT = 0f; me.Flash = 0f; me.Pos = me.Disp = at0; me.Aim = 0f; far.Pos = far.Disp = new V2(1500f, 80f); far.FireT = 99f;
      for (int k = 0; k < foes.Count; k++) {
        var e = foes[k]; var at = m.Foes[k].At(t); V2 xy = DoubleMocks.XY(at); e.Pos = e.Disp = home + xy; e.Hp = e.MaxHp; e.FireT = 99f; e.FrozenT = e.FrostChillT = e.IceT = e.SlowT = 0f; e.StunT = t >= m.Foes[k].Stun ? 0.2f : 0f;
        e.AirFrom = 0f; e.AirMax = 0.96f; e.AirT = at.z <= 0.3f ? 0f : 0.96f * (1f - Mathf.Asin(Mathf.Clamp(at.z / 60.8f, 0f, 1f)) / MathX.Pi); e.Flash = 0f;
        foreach (var v in m.Hits) if (t >= v.T && real - m.Real(v.T) < 0.09f && (DoubleMocks.XY(v.At) - xy).Length < v.Reach + e.Radius) e.Flash = 0.1f;
      }
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      V2 shake = V2.Zero; foreach (var v in m.Hits) { float a = real - m.Real(v.T); if (a >= 0f && a < 0.22f) shake += V2.FromAngle(a * 95f + v.T * 7f) * (v.Shake * (1f - a / 0.22f)); }
      foreach (var s in m.Blasts) { float a = t - s.T; if (a >= 0f && a < 0.12f) shake += new V2(-4f * s.Kick * (1f - a / 0.12f), 0f); }
      var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); set("camZoom", zoom); set("camFocus", home + (var_("DMBODY", "0") == "1" ? new V2(14f, -14f) + DoubleMocks.XY(m.Base(t)) : m.Look + DoubleMocks.XY(m.Base(t)) * m.Follow) - new V2(lean.X, -lean.Y) + shake); set("trauma", 0f);
      if (i >= from && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(var_("DMLABEL", "0") == "1" ? t.ToString("0.00") : ""); }
      else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    /// A move of the mockup. Its body is keyed pose by pose (P) in KatanaMoves.cs's pose language: h the right hand, on the grip; b the way the gun points (round, up); g the left hand is on
    /// the fore-end (1) or at l (0); the feet, the chest, the whole body: the figure's units (0.81 px). Everything else in px from where it began: x ahead, y to its right, z up.
    public sealed class DoubleMock
    {
        public const float Speed = 1300f;  // px a second: a pellet
        internal ArenaApp.KtClip Body;
        public float Len, Zoom = 4.1f, Follow;  // Follow: how much of the body's own way the camera goes along
        public V2 Look = new V2(84f, -10f);
        public Func<float, Vector3> Base = t => Vector3.zero;
        public Func<float, Vector4> Aim = t => new Vector4(0f, 0f, 0f, 0f);  // where the gun is pointed, and how firmly (w): overrides the pose
        public List<Foe> Foes = new List<Foe>(); public List<Hit> Hits = new List<Hit>(); public List<Blast> Blasts = new List<Blast>(); public List<Vector2> Opens = new List<Vector2>(), Holds = new List<Vector2>(); public List<Hull> Hulls = new List<Hull>(); public Hook Chain;
        public sealed class Foe { public Func<float, Vector3> At; public float Stun = 99f, BurnFrom = 99f; }
        public sealed class Hit { public float T, Reach = 30f, Size = 1f, Dir, Stop = 0.04f, Shake = 3f; public Vector3 At; public char Kind = 'h'; public bool Gold; }  // h a blow, x a ball of fire, d dust off the floor, r the gun snapping shut
        public sealed class Blast { public float T, Cone = 0.2f, Size = 1f, Far = 260f, Kick = 1f; public int Bar, N = 9; public bool Hot, Seen; public Vector3 Muzzle, Way, Side; }  // Bar: 0 left, 1 right, 2 both
        public sealed class Hull { public float T; public bool Seen, Hot; public Vector3 At, Way, Side; }
        public sealed class Hook { public float From, Hits, To; public Func<float, Vector3> End; }

        /// The move's own time, `real` s in: it holds a moment on each blow.
        public float Script(float real) { float t = real; foreach (var h in Hits) if (t > h.T) t = Mathf.Max(h.T, t - h.Stop); return t; }
        public float Real(float t) { float r = t; foreach (var h in Hits) if (h.T < t) r += h.Stop; return r; }
        public float RealLen => Real(Len);

        // --- its poses ---
        readonly SortedDictionary<char, List<KeyValuePair<float, string>>> keys = new SortedDictionary<char, List<KeyValuePair<float, string>>>();
        public void P(float t, string pose)
        {
            foreach (var part in pose.Split('|')) { char c = part[0]; if (!keys.ContainsKey(c)) keys[c] = new List<KeyValuePair<float, string>>(); keys[c].RemoveAll(k => k.Key == t); keys[c].Add(new KeyValuePair<float, string>(t, part.Substring(1).Trim())); }
        }
        public void Keep(float t, string channels) { foreach (char c in channels) P(t, c + " " + keys[c].OrderBy(k => k.Key).Last(k => k.Key < t).Value); }
        internal void Make() => Body = new ArenaApp.KtClip(string.Join("|", keys.Select(k => k.Key + " " + string.Join(",", k.Value.OrderBy(v => v.Key).Select(v => v.Key.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + " " + v.Value)))));
        public float Open(float t) { float o = 0f; foreach (var w in Opens) o = Mathf.Max(o, DoubleMocks.S(t, w.x, w.x + 0.08f) * (1f - DoubleMocks.S(t, w.y - 0.07f, w.y))); return o; }
    }

    public static class DoubleMocks
    {
        public static V2 XY(Vector3 v) => new V2(v.x, v.y);  // (it looks along x: its right is down the screen)
        static Vector3 V(float x, float y, float z = 0f) => new Vector3(x, y, z);
        public static float S(float t, float a, float b) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }
        static float L(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
        static float Out(float t, float a, float b) { float u = 1f - L(t, a, b); return 1f - u * u * u; }
        static float Hop(float t, float a, float b) => Mathf.Sin(MathX.Pi * L(t, a, b));
        static void Hit(DoubleMock m, float t, float x, float y, float size = 1f, float dir = 0f, float reach = 20f, float stop = 0.04f, float shake = 2.5f, float z = 24f, char kind = 'h', bool gold = false) => m.Hits.Add(new DoubleMock.Hit { T = t, At = V(x, y, z), Size = size, Dir = dir, Reach = reach, Stop = stop, Shake = shake, Kind = kind, Gold = gold });
        static void Dust(DoubleMock m, float t, float x, float y, float size) => Hit(m, t, x, y, size, 0f, 0f, 0f, 1f, 0f, 'd');
        static void Foe(DoubleMock m, Func<float, Vector3> at, float stun = 99f, float burn = 99f) => m.Foes.Add(new DoubleMock.Foe { At = at, Stun = stun, BurnFrom = burn });
        static void Fire(DoubleMock m, float t, int bar, float size = 1f, float cone = 0.2f, int n = 9, float far = 260f, float kick = 1f, bool hot = false) => m.Blasts.Add(new DoubleMock.Blast { T = t, Bar = bar, Size = size, Cone = cone, N = n, Far = far, Kick = kick, Hot = hot });
        static Vector3 Shove(float t, float t0, Vector3 by, float high) => by * Out(t, t0, t0 + 0.55f) + V(0f, 0f, high * Hop(t, t0, t0 + 0.46f));
        static Func<float, Vector3> Thrown(Vector3 at, Vector3 by, float t0, float high) => t => at + Shove(t, t0, by, high);

        // The guard: the stock in the shoulder, side on
        const string Guard = "h 13.5 7 29.5|b 0 0|g 1|l 20 -6 28|w 38|c 1|n 4|R -7 7 0|L 7 -5 0";

        /// The reload: down off the shoulder, broken open, the hulls out, two from the belt, shut.
        static void Load(DoubleMock m, float t, bool hot = false)
        {
            m.Keep(t, "hbgwcnRL"); m.P(t, "l 20 -6 26");
            m.P(t + 0.13f, "h 9 10 22|b -14 -14|g 1|w 30|c 3|n 14"); m.P(t + 0.2f, "h 9 10 22|b -14 -18|g 1|n 16"); m.P(t + 0.22f, "l 18 1 20");
            m.P(t + 0.3f, "g 0|l -1 -13 19|w 22"); m.P(t + 0.48f, "l 17 3 30"); m.P(t + 0.56f, "h 9 10 22|b -14 -18|g 0|l 16 6 24|w 30|n 18"); m.P(t + 0.63f, "g 1|l 20 0 22");
            m.P(t + 0.7f, "h 11 9 29|b -4 9|w 40|c 0|n 2"); m.P(t + 0.88f, Guard);
            m.Opens.Add(new Vector2(t + 0.08f, t + 0.7f)); m.Hulls.Add(new DoubleMock.Hull { T = t + 0.15f, Hot = hot }); m.Holds.Add(new Vector2(t + 0.3f, t + 0.56f));
            var at = m.Base(t + 0.7f); Hit(m, t + 0.7f, at.x + 18f, at.y + 6f, 0.5f, 0f, 0f, 0.015f, 1f, 24f, 'r');
        }

        public static DoubleMock Of(string id) { var m = Make(id); m.Make(); m.Hits.Sort((a, b) => a.T.CompareTo(b.T)); return m; }
        static DoubleMock Make(string id)
        {
            DoubleMock m;
            switch (id)
            {
                // ---- Fire: Up and Out. The left barrel goes in low and tosses them up; the right one catches them in the air and sends them into the ones behind ----
                case "popup":
                {
                    m = new DoubleMock { Len = 2.1f, Look = new V2(96f, -26f), Zoom = 3.8f }; const float a = 0.26f, b = 0.62f;
                    m.P(0f, Guard); m.P(0.15f, "h 8 11 19|b 0 -9|w 48|c 8|n 24|L 14 -6 0|R -10 9 0"); m.Keep(a, "hbwcnLR"); m.P(0.38f, "h 10 9 26|b 0 8|c 3|n 4"); m.P(0.54f, "h 13 7 31|b 0 20|c 0|n -9|w 40"); m.Keep(b, "hbcnw"); m.P(0.76f, "h 11 8 30|b 0 24|n -10|c 2|R -12 9 0"); Load(m, 0.86f);
                    Func<float, Vector3> up = t => t < b ? V(92f + 14f * L(t, a, b), 0f, 60f * Mathf.Sin(MathX.Pi * 0.5f * Out(t, a, b))) : V(106f + 104f * Out(t, b, b + 0.42f), 0f, 60f * (1f - L(t, b, b + 0.3f) * L(t, b, b + 0.3f)));
                    m.Aim = t => { var f = up(b); return new Vector4(f.x, f.y, f.z + 14f, S(t, 0.4f, 0.54f) * (1f - S(t, b + 0.1f, b + 0.22f))); };
                    Fire(m, a, 0, 1f, 0.2f, 9, 190f); Fire(m, b, 1, 1.25f, 0.16f, 9, 240f, 1.3f);
                    Foe(m, up, a + 0.02f); Foe(m, Thrown(V(206f, -26f), V(34f, -26f), b + 0.27f, 20f), b + 0.27f); Foe(m, Thrown(V(212f, 24f), V(34f, 26f), b + 0.27f, 20f), b + 0.27f);
                    Hit(m, a + 0.03f, 86f, 0f, 1.2f, 0f, 16f, 0.05f, 3f, 14f); Dust(m, a + 0.031f, 88f, 0f, 20f); Hit(m, b + 0.03f, 104f, 0f, 1.7f, 0f, 16f, 0.09f, 6f, 72f, 'h', true); Hit(m, b + 0.27f, 200f, 0f, 1.2f, 0f, 32f, 0.05f, 4f, 20f); Dust(m, b + 0.29f, 204f, 0f, 30f);
                    return m;
                }

                // ---- Fire: Snap Shut. Two shells, then the gun flicked shut with one hand; fired again right on the snap, the next two burn ----
                case "snap":
                {
                    m = new DoubleMock { Len = 2.75f, Look = new V2(88f, -8f) };
                    m.P(0f, Guard); m.Keep(0.5f, "hbgwcnRLl"); Fire(m, 0.18f, 0); Fire(m, 0.46f, 1);
                    m.P(0.64f, "h 9 10 23|b -14 -16|g 1|w 28|c 3|n 14"); m.P(0.7f, "g 1|l 18 0 20"); m.P(0.78f, "g 0|l -1 -13 19|w 22"); m.P(0.94f, "l 17 3 30"); m.P(1.01f, "h 9 10 23|b -14 -18|l 16 6 25|w 30|n 16");
                    m.P(1.1f, "h 7 15 18|b 16 -34|l 6 -15 24|w 58|c 6|n 18"); m.P(1.2f, "h 15 8 35|b -4 30|l 0 -20 21|w 26|c 0|n -8|g 0"); m.P(1.3f, "h 13.5 7 29.5|b 0 0|w 38|g 1|l 20 -6 28|c 2|n 8"); m.Keep(1.7f, "hbgwcnl");
                    m.Opens.Add(new Vector2(0.55f, 1.2f)); m.Hulls.Add(new DoubleMock.Hull { T = 0.63f }); m.Holds.Add(new Vector2(0.78f, 1.01f)); Hit(m, 1.2f, 25f, 6f, 1.1f, 0f, 0f, 0.05f, 2f, 34f, 'r', true);
                    Fire(m, 1.36f, 0, 1.5f, 0.3f, 9, 210f, 1.2f, true); Fire(m, 1.64f, 1, 1.5f, 0.3f, 9, 210f, 1.2f, true); Load(m, 1.84f, true);
                    int i = 0; foreach (var at in new[] { V(118f, 0f), V(142f, -36f), V(146f, 34f) }) { int k = i++; Foe(m, t => at + V(4f * Out(t, 0.2f, 0.4f) + 4f * Out(t, 0.48f, 0.7f) + 9f * Out(t, 1.38f, 1.6f) + 9f * Out(t, 1.66f, 1.9f), 0f), 99f, 1.42f + 0.04f * k); }
                    foreach (float t in new[] { 0.21f, 0.49f }) Hit(m, t, 112f, 0f, 1f, 0f, 16f, 0.03f, 2.5f); foreach (float t in new[] { 1.39f, 1.67f }) Hit(m, t, 124f, 0f, 1.5f, 0f, 46f, 0.05f, 4f, 24f, 'h', true);
                    return m;
                }

                // ---- Fire: Stock and Barrel. Barrel, butt, barrel, boot: the kick jerks the gun open ----
                case "stock":
                {
                    m = new DoubleMock { Len = 2.15f, Look = new V2(92f, -8f), Follow = 0.2f, Zoom = 4f };
                    m.Base = t => V(16f * S(t, 0.02f, 0.18f) + 26f * S(t, 0.28f, 0.46f) + 22f * S(t, 0.86f, 1.06f), 0f, 0f);
                    m.P(0f, Guard); m.Keep(0.2f, "hbgwcnRl"); m.P(0.1f, "L 9 -5 5"); m.P(0.18f, "L 13 -5 0"); Fire(m, 0.2f, 0);
                    m.P(0.35f, "h 3 15 31|b -14 46|w 62|c 4|n -4|R -8 8 0"); m.P(0.46f, "h 21 -3 33|b -138 34|w -40|c 6|n 20|R 14 7 0|L -6 -6 0"); m.P(0.54f, "h 19 -8 32|b -150 30|w -46|n 18|c 5"); m.P(0.68f, "h 13 4 30|b -40 14|w 14|n 6|c 2"); m.P(0.78f, "h 13.5 7 29.5|b 0 0|w 38|n 5|c 2|R -7 7 0|L 7 -5 0"); m.Keep(0.84f, "hbwncRL"); Fire(m, 0.82f, 1);
                    m.P(0.96f, "h 9 10 27|b -4 10|L 4 -5 12|R -4 6 0|n 6|c 3|w 24"); m.P(1.06f, "h 7 13 26|b 10 -10|L 31 -3 20|R -6 6 0|n -26|c 3|w -8|g 1|l 18 1 20"); m.P(1.16f, "h 7 13 25|b 8 -18|L 29 -3 18|n -22|g 1"); m.P(1.3f, "L 10 -5 0|n 8|w 16|c 5|R -8 7 0");
                    m.P(1.22f, "g 0|l -1 -13 19"); m.P(1.42f, "l 17 5 29"); m.P(1.5f, "h 8 11 22|b -6 -18|g 0|l 16 8 24|w 30|n 14|c 4"); m.P(1.57f, "g 1|l 20 0 22"); m.P(1.64f, "h 11 9 29|b -4 9|w 40|c 0|n 2"); m.P(1.84f, Guard);
                    m.Opens.Add(new Vector2(1.04f, 1.64f)); m.Hulls.Add(new DoubleMock.Hull { T = 1.1f }); m.Holds.Add(new Vector2(1.22f, 1.5f)); Hit(m, 1.64f, 80f, 6f, 0.5f, 0f, 0f, 0.015f, 1f, 24f, 'r');
                    Foe(m, t => V(86f + 4f * Out(t, 0.22f, 0.4f), 2f) + Shove(t, 0.46f, V(34f, 58f), 24f), 0.46f); Foe(m, t => V(176f - 56f * L(t, 0.1f, 0.8f) + 6f * Out(t, 0.84f, 1f), -4f) + Shove(t, 1.06f, V(98f, -4f), 18f), 1.06f); Foe(m, Thrown(V(196f, -30f), V(34f, -24f), 1.24f, 16f), 1.24f);
                    Hit(m, 0.22f, 80f, 2f, 1f, 0f, 12f, 0.04f, 3f); Hit(m, 0.46f, 76f, 6f, 1.5f, 0.9f, 16f, 0.09f, 5f, 26f, 'h', true); Hit(m, 0.84f, 114f, -2f, 1f, 0f, 14f, 0.04f, 3f); Hit(m, 1.06f, 106f, -4f, 1.5f, 0f, 22f, 0.09f, 6f, 22f, 'h', true); Dust(m, 0.19f, 26f, -4f, 12f); Dust(m, 1.25f, 196f, -14f, 22f);
                    return m;
                }

                // ---- Alt: Both Barrels. Feet planted, the gun at the hip, both triggers: everyone in front leaves, and it slides back in its own dust ----
                case "both":
                {
                    m = new DoubleMock { Len = 2.05f, Look = new V2(88f, -12f), Follow = 0.35f, Zoom = 3.3f }; const float a = 0.42f;
                    m.Base = t => V(-92f * Out(t, a, a + 0.5f), 0f, 0f);
                    m.P(0f, Guard); m.P(0.18f, "h 3 13 22|b 0 0|w 52|c 8|n 18|L 15 -8 0|R -13 10 0"); m.Keep(a, "hbwcnLR"); m.P(a + 0.05f, "h 2 13 34|b 0 50|n -24|c 4|w 60|L 13 -8 0"); m.P(a + 0.2f, "h 4 12 31|b 0 34|n 20|c 11|w 46|L 16 -9 0|R -15 11 0"); m.P(a + 0.42f, "h 6 11 26|b 0 6|n 20|c 8|w 40"); m.Keep(a + 0.5f, "LRcn"); Load(m, a + 0.54f);
                    Fire(m, a, 2, 2.4f, 0.55f, 26, 230f, 1.8f);
                    foreach (var at in new[] { V(76f, -6f), V(92f, 34f), V(96f, -44f), V(126f, 8f), V(134f, -28f), V(140f, 48f), V(158f, -4f) }) { float go = a + 0.02f + at.x / 2600f; Foe(m, Thrown(at, at.normalized * (120f - at.x * 0.25f), go, 38f), go); }
                    Hit(m, a + 0.01f, 74f, 0f, 46f, 0f, 0f, 0f, 0f, 22f, 'x', true); Hit(m, a + 0.05f, 96f, 0f, 2f, 0f, 90f, 0.11f, 13f, 24f, 'h', true); for (int k = 0; k < 5; k++) { float t = a + 0.05f + 0.07f * k; Dust(m, t, m.Base(t).x + (k % 2 == 0 ? 10f : -12f), k % 2 == 0 ? -7f : 8f, 15f); }
                    return m;
                }

                // ---- Alt: Backfire. Both barrels over the shoulder without looking: the kick throws it forward, boots first ----
                case "backfire":
                {
                    m = new DoubleMock { Len = 2.2f, Look = new V2(50f, -16f), Follow = 0.36f, Zoom = 3.1f }; const float a = 0.34f, b = 0.68f;
                    m.Base = t => V(158f * (0.35f * Out(t, a, b) + 0.65f * L(t, a, b)) + 16f * Out(t, b, b + 0.3f), 0f, 0f);
                    m.P(0f, Guard); m.P(0.15f, "h 8 15 27|b 84 14|g 0|l 17 -10 26|w 34|c 6|n 10"); m.P(0.27f, "h 6 10 37|b 176 2|g 0|l 21 -9 27|w 6|c 10|n 18|L 12 -6 0|R -9 8 0"); m.Keep(a, "hbglwcnLR"); m.P(a, "p 0|u 0");
                    m.P(0.42f, "h 8 10 34|b 172 -14|p -14|u 6|c 2|n 4|L 8 -4 2|R -2 5 0"); m.P(0.56f, "h 6 13 33|b 160 0|p -64|u 11|c 0|n 6|L 7 -4 -3|R 5 4 -2|l 2 -19 32|w 0"); m.P(b, "p -68|u 11|L 8 -4 -5|R 7 4 -5|c 0"); m.P(b + 0.07f, "p -56|u 14|L 6 -4 0|R 5 4 2|c 4");
                    m.P(b + 0.26f, "h 10 14 25|b 70 10|p 0|u 0|c 13|n 26|L 14 -8 0|R -12 9 0|l 14 -14 20|g 0|w 24"); m.P(b + 0.4f, "h 12 8 28|b 0 0|c 7|n 14|g 1|l 20 -6 26|w 38"); Load(m, b + 0.46f);
                    Fire(m, a, 2, 2f, 0.42f, 20, 200f, 1.2f);
                    foreach (var at in new[] { V(-74f, -12f), V(-92f, 22f), V(-112f, -26f) }) { float go = a + 0.03f; Foe(m, Thrown(at, V(-52f, at.y * 0.9f), go, 32f), go); }
                    Foe(m, Thrown(V(198f, 0f), V(66f, 0f), b, 26f), b); Foe(m, Thrown(V(246f, -24f), V(30f, -34f), b + 0.13f, 22f), b + 0.13f); Foe(m, Thrown(V(250f, 22f), V(30f, 34f), b + 0.13f, 22f), b + 0.13f);
                    Hit(m, a + 0.03f, -78f, 0f, 1.7f, 3.14f, 46f, 0.07f, 8f, 26f, 'h', true); Dust(m, a + 0.031f, 0f, 0f, 24f); Hit(m, b, 186f, 0f, 1.9f, 0f, 20f, 0.11f, 9f, 24f, 'h', true); Hit(m, b + 0.13f, 246f, 0f, 1f, 0f, 30f, 0.03f, 3f); Dust(m, b + 0.24f, 172f, 0f, 22f);
                    return m;
                }

                // ---- Alt: Full Circle. Round on its heel twice with both triggers held: everyone around it is blown outward ----
                case "circle":
                {
                    m = new DoubleMock { Len = 2.05f, Look = new V2(0f, -14f), Zoom = 3.7f }; const float a = 0.24f, b = 0.68f;
                    m.P(0f, Guard + "|y 0"); m.P(0.18f, "h 4 13 22|b 0 0|w 50|c 10|n 12|y -60|L 11 -8 0|R -9 9 0"); m.P(b, "h 9 11 24|b 0 2|w 40|c 7|n 6|y 640"); m.P(0.84f, "h 9 11 24|b 0 -4|w 40|c 11|n 20|y 720|L 15 -8 0|R -13 10 0"); m.Keep(0.94f, "hbwcnLR"); Load(m, 0.98f);
                    for (int k = 0; k < 14; k++) Fire(m, a + 0.05f + 0.027f * k, k % 2, 0.85f, 0.34f, 5, 104f, 0.25f);
                    var turn = new ArenaApp.KtClip("y 0 0,.18 -60,.68 640,.84 720");
                    for (int k = 0; k < 8; k++)
                    {
                        float g = 45f * k + 14f, r = k % 2 == 0 ? 62f : 78f, go = a + 0.05f; while (go < b && Mathf.Abs(Mathf.Repeat(turn.At(9, go, 0f) - g + 180f, 360f) - 180f) > 14f) go += 0.004f;
                        V2 o = V2.FromAngle(g * Mathf.Deg2Rad); Foe(m, Thrown(V(o.X * r, o.Y * r), V(o.X * 50f, o.Y * 42f), go, 30f), go); Hit(m, go, o.X * (r - 8f), o.Y * (r - 8f), 1.1f, g * Mathf.Deg2Rad, 6f, 0f, 3f);
                    }
                    Dust(m, 0.3f, 0f, 0f, 22f); Dust(m, 0.5f, 0f, 0f, 24f); Dust(m, 0.7f, 0f, 0f, 26f);
                    return m;
                }

                // ---- Alt: Grapnel. A hook from under the barrels, a chain, and it's pulled in to put both barrels in their chest ----
                case "grapnel":
                {
                    m = new DoubleMock { Len = 2.3f, Look = new V2(112f, -14f), Follow = 0.3f, Zoom = 3.2f }; const float a = 0.2f, b = 0.36f, c = 0.82f;
                    Func<float, float> run = t => { float u = L(t, 0.46f, c - 0.03f); return u * u * (1.6f - 0.6f * u); }; m.Base = t => V(176f * run(t) - 26f * Out(t, c, c + 0.35f), 0f, 0f);
                    Func<float, Vector3> foe = t => V(246f - 10f * S(t, 0.4f, 0.5f), 0f) + Shove(t, c + 0.02f, V(72f, 0f), 34f);
                    m.P(0f, Guard); m.P(0.14f, "h 13 7 30|b 0 0|c 4|n 10|L 12 -6 0|R -10 8 0"); m.Keep(b, "hbcnLR"); m.P(0.42f, "h 17 6 30|b 0 -1|c 7|n -12|w 30|p 0|u 0"); m.P(0.5f, "h 17 6 31|n 12|p 10|u 1|L 8 -6 0|R -12 8 0|c 5"); m.P(0.62f, "h 18 5 30|b 0 -8|p 34|u 9|L -9 -5 5|R -15 6 8|n 10|c 1"); m.P(0.74f, "p 26|u 8|b 0 -8|h 13 8 28|n 6|L -2 -6 8|R -14 7 6"); m.P(c, "h 11 9 27|b 0 0|p 0|u 0|c 7|n 16|w 44|L 15 -7 0|R -12 9 0"); m.P(c + 0.12f, "h 8 10 31|b 0 26|n -12|c 4|w 50"); m.P(c + 0.3f, "h 10 9 28|b 0 6|n 12|c 7"); Load(m, c + 0.36f);
                    m.Chain = new DoubleMock.Hook { From = a, Hits = b, To = c, End = t => t < b ? Vector3.Lerp(V(38f, 5f, 21f), foe(t) + V(-13f, 0f, 24f), L(t, a, b)) : foe(t) + V(-13f, 0f, 24f) };
                    Fire(m, a, 1, 0.7f, 0f, 0, 0f, 0.5f); Fire(m, c, 2, 2.1f, 0.4f, 20, 190f, 1.5f);
                    Foe(m, foe, b); Foe(m, Thrown(V(286f, -32f), V(32f, -34f), c + 0.12f, 22f), c + 0.12f); Foe(m, Thrown(V(290f, 30f), V(32f, 34f), c + 0.12f, 22f), c + 0.12f);
                    Hit(m, b, 232f, 0f, 1f, 0f, 12f, 0.06f, 3f); Dust(m, 0.47f, -6f, 0f, 16f); Dust(m, c, 178f, 0f, 20f); Hit(m, c + 0.02f, 228f, 0f, 2f, 0f, 20f, 0.12f, 11f, 25f, 'h', true); Hit(m, c + 0.12f, 284f, 0f, 1f, 0f, 36f, 0.03f, 3f);
                    return m;
                }

                // ---- Alt: Hoist. The barrels go in under one of them, it's heaved up overhead on the gun, and both go off: it comes down on the others ----
                case "hoist":
                {
                    m = new DoubleMock { Len = 2.4f, Look = new V2(94f, -34f), Zoom = 3.4f }; const float a = 0.22f, b = 0.8f, c = 1.26f;
                    m.Base = t => V(16f * S(t, 0.06f, a), 0f, 0f);
                    m.P(0f, Guard); m.P(0.1f, "h 5 11 23|b 0 -4|c 5|n 6|w 50|L 9 -5 5"); m.P(a, "h 18 6 24|b 0 0|c 7|n 24|w 30|L 16 -6 0|R -12 8 0"); m.P(0.34f, "h 15 6 21|b 0 10|c 11|n 18|L 15 -8 0|R -11 10 0"); m.P(0.58f, "h 13 5 35|b 0 58|c 1|n -14|w 26"); m.Keep(b, "hbcnw"); m.P(b + 0.07f, "h 11 6 25|b 0 66|c 12|n 2"); m.P(b + 0.24f, "h 11 7 28|b 0 34|c 6|n 4|w 34"); Load(m, b + 0.34f);
                    Func<float, Vector3> stuck = t => { float hx = m.Body.At(0, t, 0f), hz = m.Body.At(2, t, 0f), g = m.Body.At(4, t, 0f) * Mathf.Deg2Rad, k = 43f; float w = t > 0.58f && t < b ? 1.4f * Mathf.Sin(t * 70f) : 0f; return new Vector3(m.Base(t).x + (hx + k * Mathf.Cos(g)) * 0.81f + w, 0.6f * w, Mathf.Max(0f, (hz + k * Mathf.Sin(g)) * 0.81f - 19f)); };
                    Foe(m, t => { if (t < a) return V(68f, 0f); if (t < b) { var q = stuck(t); q.z *= S(t, a, 0.4f); return q; } var o = stuck(b - 0.001f); float u = L(t, b, c); return V(Mathf.Lerp(o.x, 206f, u) + 16f * Out(t, c, c + 0.4f), 0f, Mathf.Min(60f, Mathf.Lerp(o.z, 0f, u * u) + 30f * Mathf.Sin(MathX.Pi * u))); }, a);
                    foreach (var at in new[] { V(178f, -34f), V(186f, 32f), V(228f, -20f), V(232f, 26f) }) { var o = at - V(206f, 0f); Foe(m, Thrown(at, o.normalized * 52f, c, 26f), c); }
                    Fire(m, b, 2, 2f, 0.3f, 18, 150f, 1.2f);
                    Hit(m, a, 58f, 0f, 1.1f, 0f, 14f, 0.06f, 3f, 20f); Hit(m, b + 0.02f, 46f, 0f, 2f, 0.3f, 26f, 0.12f, 9f, 70f, 'h', true); Dust(m, b + 0.03f, 16f, 0f, 24f); Hit(m, c, 206f, 0f, 1.9f, 0f, 44f, 0.09f, 10f, 10f, 'h', true); Dust(m, c + 0.01f, 206f, 0f, 46f);
                    return m;
                }
            }
            throw new Exception("no such move: " + id);
        }
    }

    public partial class ArenaApp
    {
        public static DoubleMock DmNow;
        public static float DmT, DmReal;
        public static V2 DmHome;
        readonly KtBody dmBody = new KtBody();
        readonly float[] dmV = new float[KtN];
        static readonly Rgba DmHot = new Rgba(1f, 0.86f, 0.5f), DmFire = new Rgba(1f, 0.5f, 0.12f), DmPale = new Rgba(1f, 0.98f, 0.92f), DmBrass = new Rgba(1f, 0.78f, 0.32f), DmRed = new Rgba(0.86f, 0.2f, 0.14f), DmDust = new Rgba(0.55f, 0.57f, 0.64f), DmSmoke = new Rgba(0.5f, 0.49f, 0.52f);

        static bool DmOn(Player p) => DmNow != null && p != null && p.Weapon != null && p.Weapon.Id == WeaponId.DoubleBarrel;

        static float DmKick(float t)
        {
            float k = 0f;
            foreach (var s in DmNow.Blasts) { float a = t - s.T; if (a >= 0f && a < 0.6f) k += s.Kick * (a < 0.02f ? a / 0.02f : Mathf.Exp((0.02f - a) * 9f)); }
            return Mathf.Min(k, 2f);
        }

        /// The body `t` into the script, thrown back by what it has just fired.
        void DmPose(float t, float[] v)
        {
            for (int k = 0; k < KtN; k++)
                v[k] = DmNow.Body.At(k, t, 0f);
            float calm = Mathf.Sin(DmReal * 2.4f), kick = DmKick(t);
            v[KtHand + 2] += 0.4f * calm; v[KtLeft + 2] += 0.4f * calm; v[KtCrouch] += 0.35f * calm;
            v[KtTwist] += 11f * kick; v[KtLean] -= 11f * kick; v[KtCrouch] += 1.4f * kick;
        }

        KtBody DmK(Player p)
        {
            var k = dmBody;
            k.Weapon = p.Weapon.Id;
            DmPose(DmT, k.Now);
            if (feel.TryGetValue(p.Id, out var speed))
                speed.GhostN = 0;
            k.Stepped = true; k.Walks = false; k.Legs = 9f; k.At = KtClock - 1f; k.LegsOn = 1f; k.Clock = KtClock; k.Path.Clear();
            return k;
        }

        // the arena's px (from where it began) and the figure's own frame
        static Vector3 DmFig(float[] v, Vector3 px, float u)
        {
            var hips = new Vector3(0f, 0f, KtHips);
            return KtUnturn(v, px / u - hips - new Vector3(0f, 0f, v[KtUp])) + hips;
        }
        static Vector3 DmOut(float[] v, Vector3 fig, float u)
        {
            var d = KtTurn(v, fig - new Vector3(0f, 0f, KtHips));
            return new Vector3(d.x, d.y, d.z + KtHips + v[KtUp]) * u;
        }
        static Vector3 DmArena(Vector3 px, V2 dir, V2 side) => new Vector3(DmHome.X + dir.X * px.x + side.X * px.y, DmHome.Y + dir.Y * px.x + side.Y * px.y, Mathf.Max(1.5f, px.z));

        /// The gun at `t`, in the figure's frame: its grip and the way it points, kicked up about its butt.
        void DmGun(float[] v, float t, float u, out Vector3 at, out Vector3 way, out Vector3 up)
        {
            at = KtV(v, KtHand); way = KtWay(v[KtBlade], v[KtBlade + 1]);
            var aim = DmNow.Aim(t);
            if (aim.w > 0f)
                way = Vector3.Lerp(way, (DmFig(v, new Vector3(aim.x, aim.y, aim.z) - DmNow.Base(t), u) - at).normalized, Mathf.Clamp01(aim.w)).normalized;
            float kick = DmKick(t);
            Vector3 side = Vector3.Cross(Vector3.forward, way);
            side = side.sqrMagnitude < 0.02f ? Vector3.up : side.normalized; up = Vector3.Cross(way, side);
            Vector3 to = (way + up * (0.36f * kick)).normalized;
            at += (to - way) * (12.8f * SdK) - way * (4.6f * kick); way = to; up = Vector3.Cross(way, side);
        }

        Vector3 DmPart(Vector3 at, Vector3 way, Vector3 up, float x, float y, float z) => at + (way * x + Vector3.Cross(up, way) * y + up * z) * SdK;

        /// The whole Soldier: the figure in its pose, both hands on the gun or one.
        bool DmSoldier(Player p, float r, float t, Rgba col)
        {
            EngFrame(p.Disp, p.Aim, r, t, col.A, p.Flash > 0f ? 0.85f : 0f);
            if (!PvModelBegin(mO))
                return false;
            float unit = mU, u = p.Def.BodyR / 18f * MsHeroU;
            MsBeginHere(unit * M3Scale, MsHeroEdge(p.Def.Color));
            HeroLean(p);
            msCast = true;
            var v = DmK(p).Now;
            int role = Mathf.Min((int)p.Role, 2);
            DmGun(v, DmT, u, out var at, out var way, out var up);
            mU = unit * MsHeroU;
            float open = 0.8f * DmNow.Open(DmT), hold = Mathf.Clamp01(v[KtGrip]);
            heroTwist = float.NaN; heroBrace = 0f; heroElbowR = Vector3.zero; sdOn = false; sdMoveNow = null;
            var body = WpBodyOf(p.Id);
            Vector3 lh = KtV(v, KtLeft);
            if (body.R.sqrMagnitude > 1f)  // (no further than the arms go)
            {
                at = body.R + Vector3.ClampMagnitude(at - body.R, 27f);
                float c = Mathf.Cos(open), s = Mathf.Sin(open); Vector3 fore = DmPart(at, way, up, 6.2f + 5.8f * c, 0f, 0.4f - 5.8f * s - 0.4f), along = (way * c - up * s).normalized;
                lh = body.L + Vector3.ClampMagnitude(lh - body.L, 27f); lh = Vector3.Lerp(lh, WpReach(body.L, fore, along), hold);
            }
            heroRodR = way; heroRodL = Vector3.Lerp(new Vector3(0.2f, 0f, 1f), way, hold).normalized;
            MsHero(p, role, at, lh, true, true, t);
            heroRodL = heroRodR = Vector3.right;
            mU = unit * MsHeroU;
            msGloss = 0.7f; m3Bias = 0f;
            if (open > 0.01f)
            {
                sdOpen = open; bmWarp = sdHinge ?? (sdHinge = SdHinge); bmWarpWay = sdHingeWay ?? (sdHingeWay = SdHingeWay);
                GnBowPart("DoubleBarrel", at, way, up, SdK, 1f);
                bmWarpWay = null; sdOpen = 0f;
            }
            else
                OaPart("DoubleBarrel", at, way, up, SdK, 1f);
            msCast = false;
            MsEnd(MsHeroKey(p.Id, 0), p.Aim, Time.frameCount);
            PvModelEnd();
            return true;
        }

        // --- What it fires ---------------------------------------------------------------------------------------------------------

        void DmFx(bool glow)
        {
            if (DmNow == null)
                return;
            var p = game.Players.Values.FirstOrDefault(DmOn);
            if (p == null)
                return;
            var m = DmNow;
            float u = p.Def.BodyR / 18f * MsHeroU;
            KtAxes(p.Aim, out V2 dir, out V2 side);
            int n = 0;
            foreach (var s in m.Blasts)
            {
                n++;
                float a = DmT - s.T;
                if (a < 0f || a > 1.2f)
                    continue;
                if (!s.Seen)  // (from where the gun was, whatever it does after)
                {
                    DmPose(s.T, dmV); DmGun(dmV, s.T, u, out var at, out var way, out var up); Vector3 off = m.Base(s.T);
                    s.Muzzle = DmArena(DmOut(dmV, DmPart(at, way, up, 24.5f, s.Bar == 2 ? 0f : s.Bar == 0 ? -1.3f : 1.3f, 2.4f), u) + off, dir, side);
                    s.Way = (DmArena(DmOut(dmV, DmPart(at, way, up, 60f, 0f, 2.4f), u) + off + new Vector3(0f, 0f, 40f), dir, side) - DmArena(DmOut(dmV, DmPart(at, way, up, 24.5f, 0f, 2.4f), u) + off + new Vector3(0f, 0f, 40f), dir, side)).normalized;
                    s.Side = Vector3.Cross(Vector3.forward, s.Way); s.Side = s.Side.sqrMagnitude < 0.02f ? Vector3.up : s.Side.normalized; s.Seen = true;
                }
                DmShot(s, a, n * 31, glow);
            }
            foreach (var h in m.Hulls)
                DmHulls(h, u, dir, side, glow);
            DmPose(DmT, dmV); DmGun(dmV, DmT, u, out var ga, out var gw, out var gu);
            foreach (var w in m.Holds)  // the two in its fingers
                if (DmT >= w.x && DmT < w.y && !glow)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Vector3 q = DmArena(DmOut(dmV, KtV(dmV, KtLeft) + new Vector3(2.6f, 1.6f * s, 1.6f), u) + m.Base(DmT), dir, side); EfBegin(new V2(q.x, q.y), q.z); DmShell(q, new Vector3(dir.X * 0.8f, dir.Y * 0.8f, -0.6f), 1.15f, 1f); EfEnd();
                    }
            if (m.Chain != null)
                DmChain(m.Chain, DmArena(DmOut(dmV, DmPart(ga, gw, gu, 22f, 0f, 0f), u) + m.Base(DmT), dir, side), dir, side, glow);
            for (int i = 0; i < m.Foes.Count; i++)
                if (DmT >= m.Foes[i].BurnFrom)
                    DmBurn(DmArena(m.Foes[i].At(DmT), dir, side), DmT - m.Foes[i].BurnFrom, i * 57, glow);
            foreach (var h in m.Hits)
            {
                float a = DmReal - m.Real(h.T);
                if (DmT < h.T || a < 0f || a > 1.4f)
                    continue;
                Vector3 at = DmArena(h.At, dir, side); int seed = (int)(h.T * 977f) + (int)h.At.y;
                float way = (dir * Mathf.Cos(h.Dir) + side * Mathf.Sin(h.Dir)).Angle; V2 c = new V2(at.x, at.y);
                oaCol = h.Gold ? OaGold : OaPale;
                EfBegin(c, Mathf.Max(6f, at.z));
                switch (h.Kind)
                {
                    case 'x': DmBall(c, h.At.z, h.Size, a, seed, glow); break;
                    case 'd': if (!glow) DmKickUp(c, h.Size, a, seed); break;
                    case 'r': DmSnap(at, h.Size, a, h.Gold, glow); break;
                    default: OaHit(at, way, h.Size, a, seed, glow); break;
                }
                EfEnd();
            }
        }

        /// A barrel (or both) going off: the flash, its light on the floor, the pellets, sparks, the smoke rolling out after them.
        void DmShot(DoubleMock.Blast s, float a, int seed, bool glow)
        {
            Vector3 mz = s.Muzzle, w = s.Way, o = s.Side, up = Vector3.Cross(w, o); V2 c = new V2(mz.x, mz.y); float big = s.Size; const float flash = 0.075f;
            Rgba col = s.Hot ? new Rgba(1f, 0.55f, 0.14f) : new Rgba(1f, 0.76f, 0.38f);
            EfBegin(c, mz.z);
            if (a < flash)
            {
                float f = 1f - a / flash;
                if (glow)
                {
                    float dim = s.N == 5 ? 0.35f : 1f; EfPuff(c, mz.z, 34f * big * f + 8f, DmHot.WithAlpha(0.8f * f * dim)); EfPuff(c, 2f, 62f * big, DmFire.WithAlpha(0.32f * f * dim));
                }
                else
                {
                    for (int b = s.Bar == 2 ? -1 : 0; b <= (s.Bar == 2 ? 1 : 0); b += 2)
                    {
                        Vector3 q = mz + o * (3f * b); EfBar(q, q + (w + o * (0.16f * b)).normalized * (44f * big), 12f * big * f + 1f, 0.6f, DmPale, col.WithAlpha(0.4f));
                    }
                    for (int k = 0; k < 7; k++)
                    {
                        float g = k * MathX.Tau / 7f + seed; Vector3 e = (w * 0.75f + (o * Mathf.Cos(g) + up * Mathf.Sin(g)) * 0.62f).normalized;
                        EfBar(mz, mz + e * ((22f + 8f * EfNoise(seed + k)) * big), 6.5f * big * f, 0.5f, DmPale.WithAlpha(f), col.WithAlpha(0.2f));
                    }
                    EfPuff(c, mz.z, 9f * big * f, DmPale.WithAlpha(f));
                }
            }
            for (int i = 0; i < s.N; i++)  // the pellets
            {
                float x = (EfNoise(seed + i * 3) + EfNoise(seed + i * 5 + 1)) * 0.5f, y = EfNoise(seed + i * 7 + 2) * 0.35f; if (s.N > 12) x = (i + 0.5f) / s.N * 2f - 1f + 0.06f * EfNoise(seed + i * 3);
                Vector3 d = (w + o * (x * s.Cone * 1.4f) + up * (y * s.Cone)).normalized; float far = s.Far * (0.9f + 0.1f * EfNoise(seed + i * 11)), sp = DoubleMock.Speed * (1f + 0.08f * EfNoise(seed + i * 13)), head = Mathf.Min(far, a * sp), tail = Mathf.Max(0f, a * sp - 58f); if (tail >= far) continue;
                float dim = 1f - 0.6f * head / Mathf.Max(1f, far); Vector3 h = mz + d * head, b = mz + d * tail; if (h.z < 1.5f) h.z = 1.5f; if (b.z < 1.5f) b.z = 1.5f;
                if (glow) EfPuff(new V2(h.x, h.y), h.z, 9f * dim, col.WithAlpha(0.45f * dim));
                else { EfBar(h, b, 3.8f, 0.5f, col.WithAlpha(0.95f * dim), col.WithAlpha(0f)); EfBar(h, Vector3.Lerp(b, h, 0.5f), 2.2f, 0.4f, DmPale.WithAlpha(dim), DmPale.WithAlpha(0f)); }
            }
            if (s.Hot && a < 0.42f)  // dragon's breath: fire all the way out
                for (int i = 0; i < 34; i++)
                {
                    float born = 0.12f * i / 34f, v = (a - born) / 0.28f; if (v <= 0f || v >= 1f) continue;
                    float x = EfNoise(seed + i * 17), l = s.Far * 0.72f * KnUp(v) * (0.75f + 0.25f * EfNoise(seed + i * 19)); Vector3 q = mz + (w + o * (x * s.Cone * 1.1f)) * l + new Vector3(0f, 0f, 9f * v * v + 4f * EfNoise(seed + i * 23) * v); V2 e = new V2(q.x, q.y); float r = (4f + 13f * v) * (1f - 0.35f * v);
                    if (glow) { if (i % 3 == 0) EfPuff(e, q.z, r * 1.6f, DmFire.WithAlpha(0.42f * (1f - v))); }
                    else { Vector3 run = (w + o * (x * s.Cone * 1.1f)).normalized; Rgba hue = (v < 0.25f ? DmPale : v < 0.55f ? DmHot : DmFire).WithAlpha(0.9f * (1f - v)); EfBar(q + run * (r * 1.1f), q - run * (r * 2.6f), r * 1.15f, 0.6f, hue, DmFire.WithAlpha(0f)); if (i % 2 == 0) EfPuff(e, q.z, r * 0.6f, hue); }
                }
            if (!glow)
            {
                int puffs = s.N == 0 ? 3 : s.N < 7 ? 3 : 9;
                for (int i = 0; i < puffs; i++)  // the smoke
                {
                    float life = 0.6f + 0.3f * Mathf.Abs(EfNoise(seed + i * 29)), v = (a - 0.02f) / life; if (v <= 0f || v >= 1f) continue;
                    Vector3 q = mz + w * ((10f + 46f * Mathf.Abs(EfNoise(seed + i * 31))) * big * KnUp(v)) + o * (13f * big * EfNoise(seed + i * 37) * KnUp(v)); EfPuff(new V2(q.x, q.y), Mathf.Max(4f, q.z + 16f * v), (4f + 11f * KnUp(v)) * (0.7f + 0.3f * big), DmSmoke.WithAlpha(0.3f * (1f - v)));
                }
                if (s.N >= 7) for (int i = 0; i < 12; i++)  // the sparks
                {
                    float v = a / 0.3f; if (v >= 1f) break; float g = EfNoise(seed + i * 41) * 0.6f; Vector3 d = (w + o * g + up * (0.35f * EfNoise(seed + i * 43) + 0.15f)).normalized; float l = (30f + 60f * Mathf.Abs(EfNoise(seed + i * 47))) * big * KnUp(v); Vector3 q = mz + d * l; q.z -= 30f * v * v; if (q.z < 1.5f) continue;
                    EfBar(q, q - d * (9f * (1f - v)), 1.8f * (1f - v), 0.3f, DmPale.WithAlpha(1f - v), DmFire.WithAlpha(0f));
                }
            }
            EfEnd();
        }

        void DmShell(Vector3 at, Vector3 along, float k, float a, bool spent = false)
        {
            along = along.normalized; Rgba red = (spent ? DmRed.Mix(new Rgba(0.2f, 0.05f, 0.05f), 0.35f) : DmRed).WithAlpha(a);
            EfBar(at - along * (3.6f * k), at + along * (3.8f * k), 3.6f * k, 3.6f * k, red, red); EfBar(at + along * (1.6f * k), at + along * (4f * k), 4f * k, 4f * k, DmBrass.WithAlpha(a), DmPale.Mix(DmBrass, 0.4f).WithAlpha(a));
        }

        /// The two spent hulls, out of the breech and over the shoulder, smoking.
        void DmHulls(DoubleMock.Hull h, float u, V2 dir, V2 side, bool glow)
        {
            float a = DmT - h.T;
            if (a < 0f || a > 1.1f || glow)
                return;
            if (!h.Seen)
            {
                DmPose(h.T, dmV); DmGun(dmV, h.T, u, out var at, out var way, out var up); Vector3 off = DmNow.Base(h.T); h.At = DmArena(DmOut(dmV, DmPart(at, way, up, 7f, 0f, 3f), u) + off, dir, side);
                Vector3 b = DmArena(DmOut(dmV, DmPart(at, way, up, 3f, 0f, 3f), u) + off, dir, side); h.Way = (b - h.At).normalized; h.Side = Vector3.Cross(Vector3.forward, h.Way).normalized; h.Seen = true;
            }
            for (int s = -1; s <= 1; s += 2)
            {
                float z = h.At.z + (120f + 18f * s) * a - 400f * a * a, on = a, turn = a * (17f + 4f * s); if (z < 2f) { z = 2f; on = ((120f + 18f * s) + Mathf.Sqrt((120f + 18f * s) * (120f + 18f * s) + 1600f * h.At.z)) / 800f; turn = on * (17f + 4f * s); }
                Vector3 q = h.At + (h.Way * 78f + h.Side * (34f * s)) * on; q.z = z; float gone = Mathf.Clamp01((1.1f - a) / 0.25f);
                EfBegin(new V2(q.x, q.y), q.z); DmShell(q, h.Way * Mathf.Cos(turn) + (z > 2.1f ? Vector3.forward : h.Side) * Mathf.Sin(turn), 1.15f, gone, true);
                for (int i = 1; i < 4; i++) { float v = a - 0.05f * i; if (v > 0f && a < 0.5f) { Vector3 e = h.At + (h.Way * 78f + h.Side * (34f * s)) * v; EfPuff(new V2(e.x, e.y), Mathf.Max(3f, h.At.z + (120f + 18f * s) * v - 400f * v * v), 2.4f + i, (h.Hot ? DmFire : DmSmoke).WithAlpha(0.3f - 0.07f * i)); } }
                EfEnd();
            }
        }

        /// The gun shut: a click of light; gold and a ring when it was timed.
        void DmSnap(Vector3 at, float k, float a, bool gold, bool glow)
        {
            float v = a / 0.28f; if (v >= 1f) return; V2 c = new V2(at.x, at.y); float f = 1f - v;
            if (glow) { EfPuff(c, at.z, 22f * k * f + 4f, (gold ? DmHot : DmPale).WithAlpha((gold ? 0.8f : 0.4f) * f)); return; }
            for (int i = 0; i < (gold ? 12 : 6); i++) { float g = i * MathX.Tau / (gold ? 12f : 6f) + 0.3f; Vector3 d = new Vector3(Mathf.Cos(g), Mathf.Sin(g) * 0.6f, Mathf.Sin(g)).normalized; float l = (8f + 24f * KnUp(v)) * k; EfBar(at + d * l, at + d * (l + 11f * f * k), 2.6f * f, 0.4f, DmPale.WithAlpha(f), DmHot.WithAlpha(f)); }
            if (gold) { Vector3 was = at + new Vector3(0f, 1f, 0f) * (30f * KnUp(v)); for (int i = 1; i <= 28; i++) { float g = i * MathX.Tau / 28f; Vector3 q = at + new Vector3(0f, Mathf.Cos(g), Mathf.Sin(g)) * (30f * KnUp(v)); EfBar(was, q, 3.4f * f, 3.4f * f, DmHot.WithAlpha(f), DmHot.WithAlpha(f)); was = q; } }
        }

        /// The chain from under the barrels to the hook, link by link, taut once it has bitten.
        void DmChain(DoubleMock.Hook h, Vector3 from, V2 dir, V2 side, bool glow)
        {
            if (glow || DmT < h.From || DmT > h.To + 0.1f)
                return;
            float drop = Mathf.Clamp01((DmT - h.To) / 0.1f), slack = DmT < h.Hits ? 9f * (1f - (DmT - h.From) / (h.Hits - h.From)) : 0f; Vector3 end = DmArena(h.End(Mathf.Min(DmT, h.To)), dir, side), d = end - from; float len = d.magnitude; if (len < 2f) return;
            Vector3 way = d / len, o = Vector3.Cross(Vector3.forward, way).normalized, up = Vector3.Cross(way, o); int links = Mathf.CeilToInt(len / 6.4f); Rgba steel = new Rgba(0.74f, 0.78f, 0.84f, 1f - drop), dark = new Rgba(0.4f, 0.43f, 0.5f, 1f - drop);
            Func<float, Vector3> on = x => from + way * (len * x) + (up * Mathf.Sin(x * 17f + DmT * 60f) + o * Mathf.Cos(x * 13f + DmT * 50f)) * (slack * Mathf.Sin(MathX.Pi * x)) - Vector3.forward * (12f * drop);
            for (int i = 0; i < links; i++)
            {
                Vector3 a = on((i + 0.02f) / links), b = on((i + 0.98f) / links); EfBegin(new V2(a.x, a.y), a.z);
                if (i % 2 == 0) { EfBar(a + o * 2f, b + o * 2f, 1.8f, 1.8f, steel, steel); EfBar(a - o * 2f, b - o * 2f, 1.8f, 1.8f, steel, dark); } else EfBar(a, b, 2.4f, 2.4f, steel, dark);
                EfEnd();
            }
            EfBegin(new V2(end.x, end.y), end.z); EfBar(end - way * 6f, end + way * 5f, 4f, 3f, dark, steel);
            for (int k = 0; k < 3; k++) { float g = k * MathX.Tau / 3f + 0.5f; Vector3 r = o * Mathf.Cos(g) + up * Mathf.Sin(g), a = end + way * 4f, b = end + r * 8f - way * 1f, c = end + r * 9f - way * 7f; EfBar(a, b, 2.8f, 2.4f, steel, steel); EfBar(b, c, 2.4f, 0.5f, steel, DmPale.WithAlpha(1f - drop)); }
            EfEnd();
        }

        /// Someone on fire.
        void DmBurn(Vector3 at, float a, int seed, bool glow)
        {
            V2 c = new V2(at.x, at.y); float on = Mathf.Clamp01(a / 0.1f);
            EfBegin(c, 20f);
            if (glow) { EfPuff(c, 20f, 24f, DmFire.WithAlpha(on * (0.3f + 0.05f * EfNoise(seed + (int)(a * 20f))))); EfPuff(c, 2f, 34f, DmFire.WithAlpha(0.2f * on)); }
            else
                for (int i = 0; i < 22; i++)
                {
                    float v = Mathf.Repeat(a * 2.1f + i * 0.618f, 1f); int k = seed + i * 7; if (a * 2.1f + i * 0.618f - v < 0f) continue; Vector3 q = at + new Vector3(12f * EfNoise(k) * (1f - 0.6f * v), 10f * EfNoise(k + 3) * (1f - 0.6f * v), 6f + 18f * Mathf.Abs(EfNoise(k + 5)) + 26f * v);
                    Rgba hue = v < 0.3f ? DmHot : v < 0.7f ? DmFire : new Rgba(0.8f, 0.22f, 0.08f); float tall = (15f - 9f * v) * on;
                    EfBar(q, q + new Vector3(3f * EfNoise(k + 9), 0f, tall), (6.4f - 4.6f * v) * on, 0.4f, hue.WithAlpha(0.9f * (1f - v) * on), DmFire.WithAlpha(0.15f * (1f - v)));
                }
            EfEnd();
        }

        void DmKickUp(V2 c, float r, float a, int seed)
        {
            float v = a / 0.6f;
            if (v >= 1f)
                return;
            for (int i = 0; i < 8; i++)
                EfPuff(c + V2.FromAngle(i * MathX.Tau / 8f + 0.5f * EfNoise(seed + i)) * (r * (0.3f + 0.9f * KnUp(v))), 4f + 10f * v, r * (0.22f + 0.3f * v), DmDust.WithAlpha(0.34f * (1f - v)));
        }

        /// The fireball both barrels leave in front of them.
        void DmBall(V2 c, float z, float r, float a, int seed, bool glow)
        {
            float u = a / 0.26f, grow = KnUp(u), fade = Mathf.Clamp01(1f - u);
            if (u >= 1f) return;
            if (glow) { EfPuff(c, z, r * (0.8f + 0.5f * grow), DmHot.WithAlpha(0.7f * fade)); EfPuff(c, 3f, r * 1.7f, DmFire.WithAlpha(0.4f * fade)); return; }
            EfWave(c, r * (0.6f + 1.5f * grow), 22f * fade + 3f, DmHot.WithAlpha(0.55f * fade));
            for (int i = 0; i < 24; i++) { float g = i * 2.4f, h = EfNoise(seed + i * 9); V2 q = c + new V2(Mathf.Cos(g) * 1.35f, Mathf.Sin(g)) * (r * 0.7f * grow * (0.5f + 0.5f * Mathf.Abs(h))); EfPuff(q, Mathf.Max(5f, z + r * 0.3f * h * grow), r * (0.24f - 0.12f * u), (i % 3 == 0 ? DmPale : i % 3 == 1 ? DmHot : DmFire).WithAlpha(0.85f * fade)); }
        }
    }
}
