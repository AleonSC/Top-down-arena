using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// NADECLIP=<id>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d; nademock.sh runs it): a move of the Grenade Launcher's rework acted out by the real figure, gun and enemies in the real arena
// (NadeMock below). A mockup: nothing is played by the game's rules, no damage is dealt; Docs/GrenadeLauncherRework.md says what each is. nademock.sh compiles copies of a few of the
// game's files that ask this one first, so the game itself has nothing of it.
static partial class Shot {
  static bool NadeClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("NADECLIP"); if (env == null) return false;
    var inv = System.Globalization.CultureInfo.InvariantCulture; Func<string, string, string> var_ = (k, no) => Environment.GetEnvironmentVariable(k) ?? no;
    var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1; const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    var g = host.Game; g.Bot = false; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    var m = NadeMocks.Of(q[0]); V2 home = new V2(640f, 450f); foreach (var o in g.Players.Values.Where(p => p != me)) o.Pos = o.Disp = new V2(150f, 820f);
    me.Kit = Kit.Soldier; foreach (var pl in g.Players.Values) pl.Stats = new Stats(); me.Weapon = Defs.WeaponOf(WeaponId.GrenadeLauncher); me.Role = Role.Tank; me.Def = Defs.Get(me.Role); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f;
    foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    var foes = new List<Enemy>(); Func<EnemyType, V2, Enemy> put = (type, at) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; return e; };
    foreach (var f in m.Foes) foes.Add(put(f.Type, home + NadeMocks.XY(f.At(0f)))); var far = put(EnemyType.Brute, new V2(1500f, 80f));
    float zoom = float.Parse(var_("GXZOOM", m.Zoom.ToString(inv)), inv); int len = q.Length > 3 ? int.Parse(q[3]) : Mathf.RoundToInt(m.RealLen * 60f), from = q.Length > 2 ? int.Parse(q[2]) : 0, n = 0;
    var steps = new List<string>(); var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(1275f, 5f, 0f);
    ArenaApp.GxHome = home; ArenaApp.GxNow = m;
    for (int i = -30; i < len; i++) {
      float real = Mathf.Max(0f, i / 60f), t = m.Script(real); ArenaApp.GxT = t; ArenaApp.GxReal = real;
      g.State = MatchState.Fighting; me.Hp = me.MaxHp; me.FireCd = 1f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Bullets.Clear(); g.Effects.Clear();
      foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
      HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(220f, 0f) }; me.Pos = me.Disp = home + NadeMocks.XY(m.Base(t));
      me.InvulnT = 9f; foreach (var e in foes) e.Pos = e.Disp = new V2(1500f, 820f);  // (out of its way while the game plays its frame)
      Step(host); me.InvulnT = 0f; me.Flash = 0f; me.Pos = me.Disp = home + NadeMocks.XY(m.Base(t)); me.Aim = 0f; far.Pos = far.Disp = new V2(1500f, 80f); far.FireT = 99f;
      for (int k = 0; k < foes.Count; k++) {
        var e = foes[k]; var f = m.Foes[k]; var at = f.At(t); e.Pos = e.Disp = home + NadeMocks.XY(at); e.Hp = e.MaxHp; e.FireT = 99f; e.FrozenT = e.FrostChillT = e.IceT = e.SlowT = 0f; e.StunT = f.Stunned(t) ? 0.2f : 0f; e.SmokeT = t >= f.JamFrom && t < f.JamTo ? 0.2f : 0f;
        e.AirFrom = 0f; e.AirMax = 0.96f; if (at.z < 8f) at.z = 0f; e.AirT = at.z <= 0.3f ? 0f : 0.96f * (1f - Mathf.Asin(Mathf.Clamp(at.z / 60.8f, 0f, 1f)) / MathX.Pi); e.Flash = 0f;
        foreach (var b in f.Blows) if (t >= b.T && real - m.Real(b.T) < 0.09f) e.Flash = 0.1f;
      }
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      V2 shake = V2.Zero; foreach (var v in m.Hits) { float a = real - m.Real(v.T); if (a >= 0f && a < 0.22f) shake += V2.FromAngle(a * 95f + v.T * 7f) * (v.Shake * (1f - a / 0.22f)); }
      foreach (var v in m.Booms) { float a = real - m.Real(v.T); if (a >= 0f && a < 0.3f) shake += V2.FromAngle(a * 88f + v.T * 7f) * (v.Shake * (1f - a / 0.3f)); }
      foreach (var b in m.Shots) { float a = real - m.Real(b.T); if (a >= 0f && a < 0.3f) shake += new V2(b.Kick * 6f * (1f - a / 0.3f) * (1f - a / 0.3f), 0f); }  // (your own shot snaps the picture back toward you, as today)
      var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); set("camZoom", zoom); set("camFocus", home + m.Look - new V2(lean.X, -lean.Y) + shake); set("trauma", 0f);
      if (i >= from && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(var_("GXLABEL", "0") == "1" ? t.ToString("0.00") : ""); }
      else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    /// A move of the mockup. Body: KatanaMoves.cs's pose language: h the right hand on the grip, b the way the barrel points (round, up), g how far the left hand is on the foregrip, l where
    /// it is otherwise, the feet, the chest and the whole body; E the light the stock leaves. Gun: c the drum swung out (0 to 1), E the drum gone from it, e how far the gun has slid through
    /// the hand (1: held by the barrel, a bat). In the figure's units (1.04 px), in the frame that turns, tips and lifts with the body. Everything else in px from where it began: x ahead,
    /// y to its right, z up.
    public sealed class NadeMock
    {
        internal ArenaApp.KtClip Body, Gun = new ArenaApp.KtClip("c 0 0|E 0 0|e 0 0");
        public float Len, Zoom = 3.4f;
        public V2 Look = new V2(100f, -16f);
        public Func<float, Vector3> Base = t => Vector3.zero;
        public List<Foe> Foes = new List<Foe>(); public List<Hit> Hits = new List<Hit>(); public List<Nade> Nades = new List<Nade>(); public List<Shot> Shots = new List<Shot>(); public List<Boom> Booms = new List<Boom>();
        public Action<ArenaApp, bool> Fx = (a, glow) => { };   // the move's own (smoke, a clacker)
        public Func<float, Vector4?> Drum = t => null;         // the drum rolling on the floor: its middle, turned over (degrees)
        public Func<float, bool> InHand = t => false;             // a drum in the left hand

        public sealed class Foe
        {
            public EnemyType Type = EnemyType.Grunt; public Vector3 Stand; public List<Blow> Blows = new List<Blow>();
            public float JamFrom = 99f, JamTo = 99f;
            public Vector3 At(float t)
            {
                Vector3 p = Stand; float up = 0f;
                foreach (var b in Blows) if (t > b.T) { float u = Mathf.Clamp01((t - b.T) / b.Dur), o = 1f - (1f - u) * (1f - u) * (1f - u); p += b.Go * o; up = Mathf.Max(up, b.Up * Mathf.Sin(MathX.Pi * Mathf.Clamp01(u * 1.1f))); }
                p.z = up; return p;
            }
            public bool Stunned(float t) => Blows.Any(b => b.Stun >= 1f && t >= b.T && t < b.T + b.Stun);
        }
        public struct Blow { public float T, Dur, Up, Stun; public Vector3 Go; }
        public sealed class Hit { public float T, Size = 1f, Dir, Stop = 0.03f, Shake = 2.5f; public Vector3 At; public char Kind = 'h'; public bool Gold = true; }  // h a blow, s the floor struck
        public sealed class Boom { public float T, R, Shake = 5f, Stop; public Vector3 At; }
        /// The gun fired: how hard it kicks, how much smoke.
        public sealed class Shot { public float T, Kick = 1f; public bool Teal; }
        /// Something in the air. From the gun when Way is null. Kind: g a grenade, s a smoke canister, f a burning round, F the fat shell. Lit: its light blinks from then.
        public sealed class Nade { public float T, End, Land, High, Big = 1f, Turn = 900f, Lit = 99f; public Vector3 To; public Vector3? Muzzle; public Func<float, Vector3> Way, After; public char Kind = 'g'; public bool Trail = true; }

        public float Script(float real) { float t = real; foreach (var h in stops) if (t > h.x) t = Mathf.Max(h.x, t - h.y); return t; }
        public float Real(float t) { float r = t; foreach (var h in stops) if (h.x < t) r += h.y; return r; }
        List<Vector2> stops = new List<Vector2>();
        public void Done() { stops = Hits.Select(h => new Vector2(h.T, h.Stop)).Concat(Booms.Select(b => new Vector2(b.T, b.Stop))).Where(v => v.y > 0f).OrderBy(v => v.x).ToList(); }
        public float RealLen => Real(Len);

        /// A shot lobbed out of the gun: lands on `to` `fly` s later, `high` px over a straight line on the way.
        public Nade Lob(float t, Vector3 to, float fly, float high, float kick = 1f, char kind = 'g', float big = 1f)
        {
            Shots.Add(new Shot { T = t, Kick = kick, Teal = kind == 's' }); var n = new Nade { T = t, Land = t + fly, End = t + fly, To = to, High = high, Kind = kind, Big = big }; Nades.Add(n); return n;
        }
        /// It goes off: everyone within `r` thrown out from it.
        public void Blast(float t, Vector3 at, float r, float push, float up, float stun = 0.5f, float shake = 5f, float stop = 0.02f, Vector3 drift = default(Vector3))
        {
            Booms.Add(new Boom { T = t, At = at, R = r, Shake = shake, Stop = stop });
            foreach (var f in Foes)
            {
                Vector3 d = f.At(t) - at; d.z = 0f; float l = Mathf.Max(1f, d.magnitude); if (l > r + 12f) continue;
                float near = 1f - 0.5f * l / (r + 12f); f.Blows.Add(new Blow { T = t + 0.03f * l / r + 0.005f, Dur = 0.34f + 0.2f * near, Go = d / l * (push * near) + drift, Up = up * near, Stun = stun });
            }
        }
        public void Knock(Foe f, float t, Vector3 go, float up, float dur = 0.45f, float stun = 0.6f) => f.Blows.Add(new Blow { T = t, Dur = dur, Go = go, Up = up, Stun = stun });
    }

    public static class NadeMocks
    {
        public static V2 XY(Vector3 v) => new V2(v.x, v.y);  // (it looks along x: its right is down the screen)
        static Vector3 V(float x, float y, float z = 0f) => new Vector3(x, y, z);
        static float S(float t, float a, float b) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }
        static float L(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
        static float Out(float t, float a, float b) { float u = 1f - L(t, a, b); return 1f - u * u * u; }
        static float Hop(float t, float a, float b) => Mathf.Sin(MathX.Pi * L(t, a, b));
        static Vector3 Mix(Vector3 a, Vector3 b, float u) => a + (b - a) * u;
        static bool On(float t, float a, float b) => t >= a && t < b;
        static ArenaApp.KtClip C(string s) => new ArenaApp.KtClip(s);
        static string N(float f) => f.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
        static string K(float t, params float[] v) => "," + N(t) + " " + string.Join(" ", v.Select(N));
        static NadeMock.Hit H(float t, float x, float y, float size = 1f, float dir = 0f, float stop = 0.04f, float shake = 3f, float z = 24f, char kind = 'h') => new NadeMock.Hit { T = t, At = V(x, y, z), Size = size, Dir = dir, Stop = stop, Shake = shake, Kind = kind };
        static void Stand(NadeMock m, params float[] xy) { for (int i = 0; i < xy.Length; i += 2) m.Foes.Add(new NadeMock.Foe { Stand = V(xy[i], xy[i + 1]) }); }

        // The stance: the stock in the right shoulder, the left foot ahead
        const string H0 = "12 8 27", B0 = "0 8", L0 = "16 -8 24", R0 = "-9 8 0", F0 = "10 -7 0";

        public static NadeMock Of(string id) { var m = Make(id); m.Hits.Sort((a, b) => a.T.CompareTo(b.T)); m.Booms.Sort((a, b) => a.T.CompareTo(b.T)); m.Shots.Sort((a, b) => a.T.CompareTo(b.T)); m.Done(); return m; }
        static NadeMock Make(string id)
        {
            NadeMock m;
            switch (id)
            {
                // ---- Fire: Skipping Stones. Low from the hip, swung like a stone over water: it skips along the floor and goes off every time it touches ----
                case "skip":
                    {
                        m = new NadeMock { Len = 2.5f, Look = new V2(114f, -14f), Zoom = 3.35f };
                        var T = new[] { 0.3f, 0.86f, 1.42f }; var A = new[] { -9f, 9f, 0f };
                        string h = "h 0 6 13 20", b = "b 0 14 4", w = "w 0 24", c = "c 0 6", n = "n 0 8", s = "s 0 4", R = "R 0 -11 9 0", F = "L 0 11 -8 0", y = "y 0 0";
                        for (int k = 0; k < 3; k++)
                        {
                            float t = T[k], a = A[k];
                            h += K(t - 0.16f, -3f, 17f, 17f) + K(t, 14f, 10f, 17f) + K(t + 0.12f, 14f, 3f, 21f) + K(t + 0.3f, 6f, 13f, 20f); b += K(t - 0.16f, 44f, -4f) + K(t, a, -2f) + K(t + 0.12f, -26f, 10f) + K(t + 0.32f, 14f, 4f);
                            w += K(t - 0.16f, 50f) + K(t, 0f) + K(t + 0.12f, -24f) + K(t + 0.32f, 24f); c += K(t - 0.16f, 9f) + K(t, 13f) + K(t + 0.3f, 6f); n += K(t - 0.16f, 4f) + K(t, 20f) + K(t + 0.14f, 16f) + K(t + 0.32f, 8f); s += K(t - 0.16f, 12f) + K(t, 10f) + K(t + 0.3f, 4f);
                            y += K(t - 0.16f, 8f) + K(t, 0f) + K(t + 0.12f, -8f) + K(t + 0.32f, 0f);
                            F += K(t - 0.16f, 8f, -8f, 5f) + K(t - 0.03f, 18f, -8f, 0f) + K(t + 0.2f, 16f, -8f, 0f) + K(t + 0.34f, 11f, -8f, 0f); R += K(t + 0.14f, -14f, 9f, 0f) + K(t + 0.24f, -12f, 9f, 3f) + K(t + 0.34f, -11f, 9f, 0f);
                        }
                        m.Body = C(string.Join("|", h, b, "g 0 1", "l 0 " + L0, w, c, n, s, y, R, F));
                        m.Base = t => { float x = 0f; foreach (float q in T) x += 10f * S(t, q - 0.12f, q); return V(x, 0f); };
                        Stand(m, 104f, -18f, 108f, 20f, 168f, -30f, 172f, 4f, 166f, 36f, 232f, -44f, 236f, 0f, 232f, 42f);
                        for (int k = 0; k < 3; k++)
                        {
                            float t = T[k], g = A[k] * Mathf.Deg2Rad; Vector3 d = V(Mathf.Cos(g), Mathf.Sin(g)), o = m.Base(t); var at = new[] { 92f, 160f, 226f }; var when = new[] { t + 0.13f, t + 0.32f, t + 0.49f }; var hop = new[] { 0f, 30f, 24f }; int j = k;
                            m.Shots.Add(new NadeMock.Shot { T = t, Kick = 1.1f });
                            m.Nades.Add(new NadeMock.Nade { T = t, End = when[2], Land = when[0], To = o + d * at[0], High = 1f, Turn = 1500f, Big = 1.25f, After = q => { int i = q < when[1] ? 1 : 2; float u = L(q, when[i - 1], when[i]); return o + d * Mathf.Lerp(at[i - 1], at[i], u) + V(0f, 0f, hop[i] * Mathf.Sin(MathX.Pi * u)); } });
                            for (int i = 0; i < 3; i++) m.Blast(when[i], o + d * at[i], i == 2 ? 48f : 32f, i == 2 ? 26f : 12f, i == 2 ? 26f : 15f, 0.3f, i == 2 ? 5f : 3f, 0.012f, d * 5f);
                        }
                        return m;
                    }

                // ---- Fire: Daisy Chain. Held, it plants them, stuck where they land and blinking; let go, and the clacker sets them off one after another, each bigger ----
                case "daisy":
                    {
                        m = new NadeMock { Len = 2.75f, Look = new V2(112f, -16f), Zoom = 3.25f };
                        const float go = 1.48f, gap = 0.12f; var on = new[] { 0, 2, 1, 4, 3, 5 };
                        string b = "b 0 0 8", w = "w 0 34", n = "n 0 5"; Stand(m, 118f, -34f, 128f, 32f, 158f, -4f, 186f, -48f, 196f, 40f, 218f, -6f);
                        for (int i = 0; i < 6; i++) { float t = 0.18f + 0.17f * i; Vector3 q = m.Foes[on[i]].Stand; float a = Mathf.Atan2(q.y, q.x) * Mathf.Rad2Deg; b += K(t - 0.03f, a, 8f) + K(t + 0.04f, a, 8f); w += K(t, 34f + a * 0.6f); }
                        m.Body = C("h 0 " + H0 + ",1.1 " + H0 + ",1.26 3 14 25,1.42 2 14 24,2.4 2 14 24,2.7 " + H0 + "|" + b + ",1.24 20 62,1.42 24 74,2.35 24 70,2.7 0 8|g 0 1,1.12 1,1.2 0,2.5 0,2.68 1|l 0 " + L0 + ",1.12 22 -3 24,1.24 5 -13 19,1.38 14 -15 38,1.44 15 -15 41,1.48 18 -13 35,1.6 17 -13 36,2.3 16 -12 34,2.66 20 -4 24"
                            + "|" + w + ",1.24 0,1.42 -26,1.48 -32,2.3 -26,2.7 34|" + n + ",.6 8,1.12 8,1.4 -8,1.48 4,1.62 -6,1.9 -9,2.3 -7,2.7 5|c 0 3,.6 5,1.12 5,1.3 1,1.4 0,1.49 5,1.7 2,2.7 3|R 0 " + R0 + ",1.16 " + R0 + ",1.3 -12 9 0,2.4 -12 9 0,2.7 " + R0 + "|L 0 " + F0 + ",1.2 10 -7 0,1.32 14 -9 5,1.46 17 -10 0,2.4 17 -10 0,2.7 " + F0);
                        for (int i = 0; i < 6; i++)
                        {
                            float t = 0.18f + 0.17f * i, bang = go + 0.03f + gap * i; var f = m.Foes[on[i]]; Vector3 stick = V(-7f, 0f, 21f); var z = m.Lob(t, f.Stand + stick, 0.17f, 9f, 0.7f);
                            z.End = bang; z.Lit = t + 0.17f; z.Turn = 700f; z.After = q => f.At(q) + stick; m.Knock(f, t + 0.17f, V(4f, 0f), 2f, 0.18f, 0f); m.Hits.Add(H(t + 0.17f, f.Stand.x - 8f, f.Stand.y, 0.55f, 0f, 0f, 1f, 22f));
                        }
                        for (int i = 0; i < 6; i++) { float bang = go + 0.03f + gap * i; Vector3 p = m.Foes[on[i]].At(bang); p.z = 0f; m.Blast(bang, p - V(8f, 0f), 34f + 7f * i, 14f + 5f * i, 16f + 5f * i, 0.6f, 3f + 1.2f * i, i == 5 ? 0.06f : 0.015f); }
                        m.Fx = (a, glow) => a.GxClacker(1.2f, 2.5f, go, glow);
                        return m;
                    }

                // ---- Fire: Walk It In. Near, further, then down on a knee with the butt on the floor: a fat one dropped down the barrel like a mortar's ----
                case "mortar":
                    {
                        m = new NadeMock { Len = 2.85f, Look = new V2(104f, -30f), Zoom = 3.1f };
                        const float up = 1.5f, down = 2.16f;
                        m.Body = C("h 0 " + H0 + ",.6 " + H0 + ",.95 12 8 27,1.12 9 4 10,1.44 9 4 9,1.5 9 4 7,1.62 9 4 9,2.3 9 4 10,2.7 " + H0 + "|b 0 0 4,.12 0 14,.2 0 16,.4 0 10,.6 0 24,.72 0 28,.95 0 26,1.12 0 74,2.3 0 74,2.7 0 8|g 0 1,.96 1,1.04 0,1.4 0,2.4 0,2.62 1"
                            + "|l 0 " + L0 + ",.96 22 -2 28,1.08 2 -12 16,1.16 4 -13 20,1.28 13 -3 43,1.36 14 1 42,1.4 14 -4 36,1.47 5 -9 38,1.62 4 -9 38,1.8 5 -9 37,2.1 10 -8 30,2.4 16 -5 26"
                            + "|w 0 36,.12 28,.2 22,.42 34,.6 24,.68 20,.95 26,1.12 6,2.3 6,2.7 36|n 0 4,.12 9,.22 2,.42 6,.6 8,.72 0,1.0 10,1.12 10,1.28 -2,1.4 14,1.48 26,1.56 32,1.7 26,2.1 12,2.2 18,2.7 4|c 0 2,.12 4,.6 4,1.0 6,1.12 15,1.47 16,1.55 18,1.75 16,2.3 15,2.7 2"
                            + "|R 0 " + R0 + ",.3 " + R0 + ",.4 -3 8 4,.5 -9 8 0,1.0 -9 8 0,1.12 -14 9 0,2.3 -14 9 0,2.7 " + R0 + "|L 0 " + F0 + ",.02 8 -7 5,.12 14 -8 0,.44 10 -7 5,.58 15 -8 0,1.0 13 -9 0,1.12 15 -10 0,2.3 15 -10 0,2.7 " + F0);
                        m.Base = t => V(8f * S(t, 0.02f, 0.12f) + 8f * S(t, 0.44f, 0.58f), 0f);
                        Stand(m, 96f, -14f, 106f, 22f, 156f, -30f, 160f, 14f, 206f, -42f, 214f, 0f, 208f, 40f, 246f, -18f, 244f, 22f);
                        var A = V(108f, 2f); var B = V(168f, -6f); var D = V(222f, 0f);
                        m.Lob(0.14f, A, 0.3f, 30f); m.Blast(0.44f, A, 44f, 46f, 20f, 0.4f, 4f, 0.02f, V(14f, 0f)); m.Lob(0.62f, B, 0.36f, 44f); m.Blast(0.98f, B, 48f, 40f, 22f, 0.4f, 4f, 0.02f, V(16f, 0f));
                        m.Shots.Add(new NadeMock.Shot { T = up, Kick = 1.3f }); m.Hits.Add(H(up, 24f, 4f, 40f, 0f, 0.05f, 7f, 0f, 's'));
                        m.Nades.Add(new NadeMock.Nade { T = 1.12f, End = 1.44f, Kind = 'F', Big = 1f, Turn = 0f, Trail = false, Way = null, After = null, Land = -1f });  // (in the left hand, then down the barrel)
                        m.Nades.Add(new NadeMock.Nade { T = up, End = down, Kind = 'F', Big = 1.5f, Turn = 0f, Way = t => t < 1.8f ? V(Mathf.Lerp(33f, 70f, L(t, up, 1.8f)), 0f, Mathf.Lerp(48f, 420f, L(t, up, 1.8f))) : V(D.x - 26f * (1f - L(t, 1.9f, down)), 0f, 400f * (1f - L(t, 1.9f, down))) });
                        m.Fx = (a, glow) => a.GxMark(D, 74f, 1.66f, down, glow);
                        m.Blast(down, D, 84f, 62f, 58f, 1f, 13f, 0.12f);
                        return m;
                    }

                // ---- Alt: Light It Up. Today's smoke, and a burning round to follow: the whole cloud goes up ----
                case "flash":
                    {
                        m = new NadeMock { Len = 2.9f, Look = new V2(112f, -20f), Zoom = 3f };
                        const float lob = 0.24f, open = 0.62f, lit = 1.86f; Vector3 mid = V(180f, 0f), hit = V(126f, 4f, 22f);
                        m.Body = C("h 0 " + H0 + ",.18 10 10 25,.5 " + H0 + ",1.1 8 12 23,1.42 5 13 25,1.62 11 7 29,1.74 12 7 29,2.0 9 9 28,2.3 7 11 25,2.75 " + H0 + "|b 0 0 8,.18 0 30,.34 0 34,.6 0 10,1.1 -20 28,1.3 -22 26,1.42 -14 20,1.62 0 2,1.74 0 2,2.0 0 8,2.75 0 8"
                            + "|g 0 1,.96 1,1.04 0,1.42 0,1.54 1|l 0 " + L0 + ",.98 22 -4 24,1.1 3 -11 16,1.18 3 -11 16,1.3 14 -1 29,1.36 15 0 28,1.5 20 -2 28|w 0 36,.18 26,.4 32,1.1 14,1.35 12,1.6 42,1.76 42,1.86 36,2.75 36|n 0 4,.18 -4,.34 -8,.6 4,1.1 12,1.35 10,1.62 12,1.76 11,1.86 6,1.98 -9,2.3 -4,2.75 4"
                            + "|c 0 2,.2 5,.6 2,1.1 5,1.4 5,1.6 9,1.78 9,2.0 5,2.75 2|R 0 " + R0 + ",1.46 " + R0 + ",1.6 -15 9 0,1.9 -15 9 0,2.0 -17 9 0,2.4 -17 9 0,2.75 " + R0 + "|L 0 " + F0 + ",1.46 9 -7 5,1.58 15 -8 0,2.4 15 -8 0,2.75 " + F0);
                        m.Gun = C("c 0 0,1.06 0,1.14 1,1.36 1,1.44 0|E 0 0|e 0 0"); m.Base = t => V(-9f * Out(t, lit + 0.02f, 2.2f), 0f);
                        Stand(m, 138f, -30f, 146f, 26f, 180f, -56f, 184f, -6f, 190f, 50f, 226f, -34f, 232f, 22f); foreach (var f in m.Foes) { f.JamFrom = open + 0.15f; f.JamTo = lit; }
                        m.Lob(lob, V(174f, 0f, 3f), 0.32f, 44f, 0.8f, 's'); m.Lob(1.74f, hit, 0.12f, 2f, 1.2f, 'f');
                        m.Nades.Add(new NadeMock.Nade { T = 1.18f, End = 1.36f, Kind = 'f', Turn = 0f, Trail = false, Land = -1f });
                        m.Fx = (a, glow) => a.GxCloud(mid, 92f, open, hit, lit, glow);
                        m.Hits.Add(H(lit, hit.x, hit.y, 1.4f, 0f, 0.03f, 4f, 22f));
                        m.Booms.Add(new NadeMock.Boom { T = lit + 0.1f, At = mid, R = 96f, Shake = 12f, Stop = 0.08f });
                        foreach (var f in m.Foes) { Vector3 d = (f.Stand - V(168f, 0f)).normalized; float go = lit + 0.02f + (f.Stand - hit).magnitude / 900f; m.Knock(f, go, d * 46f + V(10f, 0f), 40f, 0.6f, 1f); }
                        return m;
                    }

                // ---- Alt: Strike. The whole drum pulled out of the gun and bowled down the lane, going off all the way ----
                case "roll":
                    {
                        m = new NadeMock { Len = 2.7f, Look = new V2(128f, -14f), Zoom = 3.05f };
                        const float let = 0.66f, end = 1.7f; Func<float, float> x = t => 34f + 240f * (1.25f * L(t, let, end) - 0.25f * L(t, let, end) * L(t, let, end)); Func<float, float> when = q => { float t = let; while (t < end && x(t) < q) t += 0.004f; return t; };
                        m.Body = C("h 0 " + H0 + ",.14 10 9 24,.3 4 14 24,.5 0 16 22,.66 -4 17 24,.9 2 15 24,1.3 8 11 23,1.7 " + H0 + "|b 0 0 8,.14 -14 26,.3 14 40,.66 40 34,.9 24 38,1.3 -12 24,1.56 -8 20,1.75 0 8|g 0 1,.06 1,.12 0,1.66 0,1.8 1"
                            + "|l 0 " + L0 + ",.13 15 0 27,.2 15 -4 26,.32 6 -14 20,.48 -16 -13 22,.54 -15 -13 18,.66 16 -10 7,.76 22 -8 24,.86 21 -7 36,1.0 14 -9 28,1.16 3 -11 16,1.24 3 -11 16,1.38 14 -4 26,1.45 15 0 26,1.52 15 1 26,1.7 20 -3 25"
                            + "|w 0 36,.14 22,.3 4,.48 -34,.66 34,.86 36,1.1 16,1.4 20,1.75 36|n 0 4,.16 10,.34 8,.5 26,.66 42,.78 26,.95 8,1.4 8,1.75 4|c 0 2,.3 3,.5 10,.66 17,.8 13,1.05 3,1.75 2|s 0 0,.5 -4,.66 -8,.9 0|R 0 " + R0 + ",.3 -9 8 0,.4 2 8 6,.52 18 8 0,.9 18 8 0,1.05 8 8 4,1.2 -4 8 0,1.75 " + R0
                            + "|L 0 " + F0 + ",.2 10 -7 0,.5 -4 -7 0,.62 -16 -5 3,.72 -17 -2 6,.9 -12 -5 2,1.1 4 -7 3,1.24 10 -7 0");
                        m.Gun = C("c 0 0,.1 0,.17 1,.19 1,.2 0,1.42 0,1.43 .9,1.52 0|E 0 0,.18 0,.19 1,1.42 1,1.43 0|e 0 0"); m.Base = t => V(16f * S(t, 0.36f, 0.62f), 0f);
                        m.InHand = t => On(t, 0.19f, let) || On(t, 1.18f, 1.43f);
                        m.Drum = t => On(t, let, end) ? new Vector4(x(t), 0f, 8.5f + 5f * Mathf.Abs(Mathf.Sin((t - let) * 15f)) * (1f - L(t, let, end)), x(t) * 9f) : (Vector4?)null;
                        Stand(m, 122f, -15f, 126f, 17f, 156f, -26f, 162f, 8f, 194f, -20f, 198f, 24f, 232f, -10f, 240f, 30f, 256f, -34f);
                        for (int i = 0; i < 6; i++) { float q = 116f + 26f * i, t = when(q), side = i % 2 == 0 ? -1f : 1f; m.Blast(t + 0.02f, V(q, side * 15f), 32f, 34f, 24f, 0.6f, 3.5f, 0.012f, V(6f, 0f)); }
                        m.Blast(end, V(x(end), 0f), 66f, 46f, 40f, 0.9f, 10f, 0.09f);
                        m.Hits.Add(H(let, 34f, 0f, 22f, 0f, 0f, 2f, 0f, 's'));
                        return m;
                    }

                // ---- Alt: Don't Look Back. All six straight up; it shoulders the gun, turns its back on them and walks. Then they land ----
                case "rain":
                    {
                        m = new NadeMock { Len = 3f, Look = new V2(84f, -26f), Zoom = 2.95f };
                        Vector3 mid = V(172f, 0f); const float land = 1.5f;
                        m.Body = C("h 0 " + H0 + ",.16 10 9 28,.72 10 9 28,.9 4 13 26,1.05 3 11 31,2.7 3 11 31,3 3 11 31|b 0 0 8,.16 0 66,.72 0 70,.9 40 66,1.05 160 50,1.2 172 40,3 172 40|g 0 1,.74 1,.84 0,3 0|l 0 " + L0 + ",.76 14 -4 36,.95 3 -13 18,3 3 -13 17"
                            + "|y 0 0,.78 0,1.02 -110,1.2 -180,3 -180|w 0 34,.16 14,.72 14,.9 0,3 0|n 0 4,.16 -14,.72 -18,.9 -4,1.2 2,1.55 5,1.62 8,1.8 3,2.05 7,2.25 3,3 2|c 0 2,.16 7,.72 8,.9 3,1.2 2,3 2"
                            + "|R 0 " + R0 + ",.1 -13 10 0,.8 -13 10 0,.95 -4 8 4,1.15 8 6 0,1.4 -8 6 0,1.55 1 6 5,1.7 9 6 0,1.98 -8 6 0,2.12 1 6 5,2.28 9 6 0,2.6 -6 6 0,3 -6 6 0|L 0 " + F0 + ",.1 12 -9 0,.85 12 -9 0,1.02 0 -7 4,1.2 -8 -6 0,1.28 0 -6 5,1.42 9 -6 0,1.7 -8 -6 0,1.84 1 -6 5,1.99 9 -6 0,2.28 -8 -6 0,2.42 1 -6 5,2.58 7 -6 0,3 7 -6 0");
                        m.Base = t => V(-58f * L(t, 1.2f, 2.7f) - 4f * Out(t, land + 0.02f, land + 0.3f), 0f);
                        Stand(m, 122f, -24f, 126f, 26f, 154f, -54f, 162f, 2f, 160f, 50f, 198f, -28f, 202f, 30f, 226f, 0f);
                        var at = new[] { V(120f, -36f), V(196f, 48f), V(210f, -38f), V(126f, 38f), V(228f, 6f), V(170f, 0f) };
                        for (int i = 0; i < 6; i++)
                        {
                            float t = 0.2f + 0.085f * i, end = land + 0.13f * i + (i == 5 ? 0.1f : 0f); var to = at[i]; int j = i; m.Shots.Add(new NadeMock.Shot { T = t, Kick = 0.9f }); bool last = i == 5;
                            m.Nades.Add(new NadeMock.Nade { T = t, End = t + 0.3f, Land = t + 0.3f, To = V(60f + 6f * i, (i - 2.5f) * 8f, 420f), High = 0f, Turn = 200f, Big = 1.05f });
                            m.Nades.Add(new NadeMock.Nade { T = end - 0.3f, End = end, Big = last ? 1.5f : 1.15f, Turn = 0f, Kind = last ? 'F' : 'g', Way = q => to + V(-20f * (1f - L(q, end - 0.3f, end)), 0f, 380f * (1f - L(q, end - 0.3f, end))) });
                        }
                        for (int i = 0; i < 6; i++) m.Blast(land + 0.13f * i + (i == 5 ? 0.1f : 0f), at[i], i == 5 ? 78f : 46f, i == 5 ? 50f : 20f, i == 5 ? 50f : 26f, 0.8f, i == 5 ? 12f : 4f, i == 5 ? 0.08f : 0.012f, i < 5 ? (V(170f, 0f) - at[i]) * 0.12f : V(0f, 0f));
                        m.Fx = (a, glow) => { for (int i = 0; i < 6; i++) a.GxMark(at[i], i == 5 ? 62f : 34f, 0.95f + 0.07f * i, land + 0.13f * i + (i == 5 ? 0.1f : 0f), glow); };
                        return m;
                    }

                // ---- Alt: Special Delivery. A grenade stuck in somebody's belly, and a boot to send them back to their friends with it ----
                case "deliver":
                    {
                        m = new NadeMock { Len = 2.3f, Look = new V2(112f, -16f), Zoom = 3.4f };
                        const float jab = 0.34f, boot = 0.74f; float bang = boot + 0.46f;
                        m.Body = C("h 0 " + H0 + ",.16 1 13 21,.26 0 13 21,.34 20 5 24,.42 19 5 24,.52 13 8 26,.66 4 14 28,.74 2 15 29,.9 3 14 28,1.15 8 11 26,1.7 " + H0 + "|b 0 0 8,.16 0 6,.34 0 4,.42 0 8,.52 6 24,.66 24 40,.9 26 38,1.15 8 20,1.7 0 8|g 0 1,.46 1,.56 0,1.2 0,1.4 1"
                            + "|l 0 " + L0 + ",.5 20 -4 24,.62 8 -16 28,.74 -2 -18 30,.95 6 -16 28,1.2 18 -6 24|w 0 36,.16 50,.26 52,.34 -4,.44 -2,.58 16,.74 -22,.9 -16,1.2 20,1.7 36|n 0 4,.2 10,.34 26,.44 18,.6 6,.74 -18,.88 -14,1.05 6,1.2 2,1.28 -4,1.7 4|c 0 2,.2 8,.34 11,.46 7,.6 4,.74 3,1.05 6,1.7 2"
                            + "|R 0 " + R0 + ",.2 -10 9 0,.28 2 8 6,.35 15 8 0,.5 15 8 0,.56 8 8 5,.64 9 5 17,.74 32 2 21,.82 31 2 20,.94 16 6 8,1.04 14 8 0,1.4 14 8 0,1.52 2 8 4,1.7 " + R0 + "|L 0 " + F0 + ",.3 6 -7 0,.44 -6 -7 0,.52 0 -7 4,.6 3 -6 0,.94 3 -6 0,1.05 -4 -7 0,1.5 -4 -7 0,1.7 " + F0);
                        m.Base = t => V(40f * S(t, 0.18f, jab) + 12f * S(t, 0.56f, boot), 0f);
                        Stand(m, 90f, 0f, 176f, -30f, 184f, 4f, 178f, 36f, 214f, -16f, 216f, 24f, 234f, 2f); var f = m.Foes[0]; Vector3 stuck = V(-9f, 1f, 20f);
                        m.Shots.Add(new NadeMock.Shot { T = jab + 0.05f, Kick = 0.9f }); m.Hits.Add(H(jab, 80f, 0f, 1f, 0f, 0.05f, 4f, 23f)); m.Knock(f, jab, V(9f, 0f), 3f, 0.16f, 0.5f);
                        m.Nades.Add(new NadeMock.Nade { T = jab + 0.05f, End = bang, Land = jab + 0.05f, Turn = 0f, Lit = jab + 0.05f, Trail = false, Way = q => f.At(q) + stuck });
                        m.Hits.Add(H(boot, 90f, 0f, 1.9f, 0f, 0.09f, 9f, 22f)); m.Knock(f, boot, V(96f, 0f), 22f, 0.62f, 1.4f); m.Blast(bang, V(188f, 0f), 88f, 64f, 46f, 1f, 13f, 0.11f);
                        return m;
                    }

                // ---- Alt: Home Run. The gun flipped round and held by the barrel, a grenade tossed up, and the stock through it ----
                case "swing":
                    {
                        m = new NadeMock { Len = 2.35f, Look = new V2(132f, -16f), Zoom = 2.95f };
                        const float hit = 0.84f; float bang = hit + 0.36f; Vector3 meet = V(50f, 1f, 30f), end = V(262f, 0f, 14f);
                        m.Body = C("h 0 " + H0 + ",.14 12 9 28,.28 6 12 28,.44 -5 12 33,.62 -8 12 36,.74 -4 13 33,.84 17 3 31,.93 11 -10 34,1.05 1 -13 41,1.5 2 -12 40,1.8 9 4 30,2.1 " + H0 + "|b 0 0 8,.14 -10 30,.28 -45 -30,.44 -58 -46,.66 -66 -44,.76 -90 -20,.84 -180 0,.93 -262 -14,1.05 -312 -30,1.5 -314 -30,1.8 -352 10,2.1 -360 8"
                            + "|g 0 1,.1 1,.16 0,.68 0,.76 1,1.55 1,1.62 0,1.9 0,2.05 1|l 0 " + L0 + ",.16 14 -10 22,.24 6 -14 19,.38 17 -9 24,.46 19 -8 37,.54 17 -8 37,.68 4 4 34,1.6 6 -10 34,1.9 18 -4 25|w 0 36,.2 40,.44 60,.7 66,.84 4,.93 -44,1.05 -62,1.5 -58,2.1 36|n 0 4,.3 6,.6 2,.72 6,.84 8,1.05 -4,1.5 -6,2.1 4"
                            + "|y 0 0,.44 10,.72 12,.84 0,1.05 -22,1.5 -20,2.1 0|c 0 2,.3 5,.6 6,.84 9,1.05 5,1.5 3,2.1 2|R 0 " + R0 + ",.4 -12 6 0,.84 -12 7 0,1.05 -10 8 2,1.5 -10 8 2,2.1 " + R0 + "|L 0 " + F0 + ",.46 4 -6 0,.56 5 -6 11,.68 11 -7 9,.79 21 -8 0,1.5 21 -8 0,1.7 14 -7 3,1.85 " + F0 + "|E 0 0,.72 0,.78 1,.98 1,1.06 0");
                        m.Gun = C("c 0 0|E 0 0|e 0 0,.12 0,.3 1,1.62 1,1.82 0"); m.Base = t => V(10f * S(t, 0.62f, 0.8f), 0f);
                        Stand(m, 112f, -4f, 146f, 8f, 182f, -6f, 238f, -36f, 262f, 2f, 244f, 38f, 292f, -24f, 294f, 28f);
                        Func<float, Vector3> toss = t => V(Mathf.Lerp(25f, meet.x, L(t, 0.44f, hit)), Mathf.Lerp(-8f, meet.y, L(t, 0.44f, hit)), Mathf.Lerp(44f, meet.z, L(t, 0.44f, hit)) + 28f * Hop(t, 0.44f, hit));
                        m.Nades.Add(new NadeMock.Nade { T = 0.24f, End = 0.44f, Turn = 0f, Trail = false, Land = -1f }); m.Nades.Add(new NadeMock.Nade { T = 0.44f, End = hit, Turn = 700f, Trail = false, Way = toss });
                        m.Nades.Add(new NadeMock.Nade { T = hit, End = bang, Turn = 2600f, Big = 1.2f, Kind = 'H', Way = t => Mix(meet, end, L(t, hit, bang)) + V(0f, 0f, 6f * Hop(t, hit, bang)) });
                        m.Hits.Add(H(hit, meet.x + 10f, meet.y, 2.1f, 0f, 0.13f, 10f, meet.z));
                        for (int i = 0; i < 3; i++) { var f = m.Foes[i]; float t = hit + (bang - hit) * (f.Stand.x - 45f) / (end.x - 45f), side = f.Stand.y < 0f ? -1f : 1f; m.Knock(f, t, V(34f, 40f * side), 30f, 0.5f, 0.9f); m.Hits.Add(H(t, f.Stand.x - 6f, f.Stand.y * 0.5f, 1.1f, 0.6f * side, 0.015f, 3f, 24f)); }
                        m.Blast(bang, V(262f, 0f), 74f, 52f, 42f, 0.9f, 11f, 0.08f);
                        return m;
                    }
            }
            throw new Exception("no such move: " + id);
        }
    }

    public partial class ArenaApp
    {
        public static NadeMock GxNow;
        public static float GxT, GxReal;
        public static V2 GxHome;
        const float GxMuzzle = 22.4f * SdK, GxStock = 13f * SdK, GxFore = 13.4f * SdK, GxSlide = 17f * SdK;
        readonly KtBody gxBody = new KtBody();
        readonly float[] gxV = new float[KtN], gxQ = new float[KtN];
        static readonly Rgba GxInk = new Rgba(0.03f, 0.03f, 0.05f), GxOlive = new Rgba(0.42f, 0.5f, 0.24f), GxOliveLt = new Rgba(0.6f, 0.68f, 0.36f), GxTip = new Rgba(0.93f, 0.33f, 0.16f), GxFire = new Rgba(1f, 0.52f, 0.14f), GxHot = new Rgba(1f, 0.84f, 0.46f),
            GxTeal = new Rgba(0.37f, 0.83f, 0.74f), GxRed = new Rgba(1f, 0.2f, 0.12f), GxDust = new Rgba(0.55f, 0.52f, 0.48f), GxCan = new Rgba(0.66f, 0.71f, 0.73f);

        static bool GxOn(Player p) => GxNow != null && p != null && p.Weapon != null && p.Weapon.Id == WeaponId.GrenadeLauncher;

        /// The body `t` into the script, kicked by its own shots.
        void GxPose(float t, float[] v, bool kicked = true)
        {
            for (int k = 0; k < KtN; k++)
                v[k] = GxNow.Body.At(k, t, 0f);
            float calm = Mathf.Sin(GxReal * 2.4f);
            v[KtHand + 2] += 0.35f * calm; v[KtLeft + 2] += 0.35f * calm; v[KtCrouch] += 0.35f * calm;
            if (!kicked)
                return;
            foreach (var b in GxNow.Shots)
            {
                float a = t - b.T, life = 0.17f + 0.05f * b.Kick;
                if (a < 0f || a > life)
                    continue;
                float k = Mathf.Sqrt(b.Kick) * (1f - a / life) * (1f - a / life);
                Vector3 way = KtWay(v[KtBlade], v[KtBlade + 1]);
                v[KtHand] -= way.x * 5f * k; v[KtHand + 1] -= way.y * 5f * k; v[KtHand + 2] -= way.z * 4f * k - 1.4f * k;
                v[KtBlade + 1] += 14f * k * Mathf.Clamp01(1.2f - v[KtBlade + 1] / 80f); v[KtLean] -= 9f * k; v[KtTwist] += 6f * k; v[KtCrouch] += 2f * k;
            }
        }

        KtBody GxK(Player p)
        {
            var k = gxBody;
            k.Weapon = p.Weapon.Id;
            GxPose(GxT, k.Now);
            k.Stepped = true; k.Walks = false; k.Legs = 9f; k.At = KtClock - 1f; k.LegsOn = 1f; k.Clock = KtClock; k.Path.Clear();
            return k;
        }

        // the arena's px (from where it began) and the figure's own frame
        static Vector3 GxOut(float[] v, Vector3 fig, float u)
        {
            var d = KtTurn(v, fig - new Vector3(0f, 0f, KtHips));
            return new Vector3(d.x, d.y, d.z + KtHips + v[KtUp]) * u;
        }
        static Vector3 GxFig(float[] v, Vector3 px, float u)
        {
            var hips = new Vector3(0f, 0f, KtHips);
            return KtUnturn(v, px / u - hips - new Vector3(0f, 0f, v[KtUp])) + hips;
        }
        static Vector3 GxArena(Vector3 px) => new Vector3(GxHome.X + px.x, GxHome.Y + px.y, Mathf.Max(1f, px.z));

        static Vector3 GxUp(float round, float up) { round *= Mathf.Deg2Rad; up *= Mathf.Deg2Rad; return new Vector3(-Mathf.Sin(up) * Mathf.Cos(round), -Mathf.Sin(up) * Mathf.Sin(round), Mathf.Cos(up)); }

        /// A place on the gun at `t`, in px from where the move began.
        Vector3 GxGunPx(float t, float along, float over = 0f, bool kicked = false)
        {
            GxPose(t, gxQ, kicked);
            Vector3 way = KtWay(gxQ[KtBlade], gxQ[KtBlade + 1]), up = GxUp(gxQ[KtBlade], gxQ[KtBlade + 1]); float slid = GxNow.Gun.At(KtCut, t, 0f);
            return GxOut(gxQ, KtV(gxQ, KtHand) + way * (along - GxSlide * slid) + up * over, MsHeroU) + GxNow.Base(t);
        }
        Vector3 GxGunAt(float t, float along, float over = 0f, bool kicked = false) => GxArena(GxGunPx(t, along, over, kicked));
        Vector3 GxLeftPx(float t, Vector3 off) { GxPose(t, gxQ); return GxOut(gxQ, KtV(gxQ, KtLeft) + off, MsHeroU) + GxNow.Base(t); }

        void GxPart(string part, Vector3 at, Vector3 x, Vector3 z, Rgba hot = default(Rgba))
        {
            var g = WpFind(part, Kit.Soldier);
            if (g == null)
                return;
            BmPlace(at, x, z);
            bmScale = SdK; bmTint = Rgba.White; bmHot = hot;
            BmDraw(g.M.Part(part, BmLevel), 1f, 0f);
            bmHot = default(Rgba);
        }

        bool GxSoldier(Player p, float r, float t, Rgba col)
        {
            EngFrame(p.Disp, p.Aim, r, t, col.A, 0f);
            if (!PvModelBegin(mO))
                return false;
            float unit = mU, T = GxT;
            MsBeginHere(unit * M3Scale, MsHeroEdge(p.Def.Color));
            HeroLean(p);
            msCast = true;
            var v = GxK(p).Now;
            int role = Mathf.Min((int)p.Role, 2);
            float g = v[KtGrip], slid = GxNow.Gun.At(KtCut, T, 0f), open = Mathf.Clamp01(GxNow.Gun.At(KtCrouch, T, 0f)); bool gone = GxNow.Gun.At(TmCut, T, 0f) > 0.5f;
            Vector3 way = KtWay(v[KtBlade], v[KtBlade + 1]), up = GxUp(v[KtBlade], v[KtBlade + 1]), rh = KtV(v, KtHand), lh = KtV(v, KtLeft);
            var body = WpBodyOf(p.Id);
            bool known = body.R.sqrMagnitude > 1f;
            if (known)
                rh = body.R + Vector3.ClampMagnitude(rh - body.R, 27f);
            Vector3 grip = rh - way * (GxSlide * slid);
            float fore = Mathf.Lerp(GxFore, -5f, slid);  // the front hand, as far out along the gun as its arm goes
            if (known && slid < 0.5f)
                while (fore > 5f && (rh + way * fore - up * 2f - body.L).magnitude > 27f)
                    fore -= 0.25f;
            lh = Vector3.Lerp(lh, rh + way * fore - up * (2f * (1f - slid)), g);
            if (known)
                lh = body.L + Vector3.ClampMagnitude(lh - body.L, 27f);
            mU = unit * MsHeroU;
            heroRodR = way; heroRodL = Vector3.Lerp(new Vector3(0.3f, 0f, 0.95f), way, g).normalized; heroTwist = float.NaN; heroBrace = 0f; heroElbowR = Vector3.zero; sdOn = false; sdMoveNow = null;
            MsHero(p, role, rh, lh, true, true, t);
            heroRodL = heroRodR = Vector3.right;
            mU = unit * MsHeroU;
            msGloss = 0.7f; m3Bias = 0f;
            GxPart("GrenadeLauncher", grip, way, up);
            Vector3 side = Vector3.Cross(up, way); float turn = 0f;
            foreach (var s in GxNow.Shots)
                turn += 60f * Mathf.SmoothStep(0f, 1f, (T - s.T - 0.03f) / 0.1f);
            if (!gone)
            {
                turn = (turn + 200f * open) * Mathf.Deg2Rad;
                GxPart("GrenadeDrum", grip + way * (7.5f * SdK) + up * ((2f - 1.5f * open) * SdK) + side * (6f * SdK * open), way, up * Mathf.Cos(turn) + side * Mathf.Sin(turn));
            }
            var d = GxNow.Drum(T);
            if (GxNow.InHand(T))  // in the left hand, its rounds showing
                GxPart("GrenadeDrum", lh + new Vector3(1f, -0.5f, 1.5f), new Vector3(0.25f, 0.95f, 0.15f).normalized, new Vector3(-0.03f, -0.15f, 1f).normalized);
            if (d != null)  // bowled: rolling on its edge
            {
                float a = d.Value.w * Mathf.Deg2Rad; Vector3 ax = KtUnturn(v, new Vector3(0.18f, 0.98f, 0f)), o = GxFig(v, new Vector3(d.Value.x, d.Value.y, d.Value.z) - GxNow.Base(T), MsHeroU), roll = KtUnturn(v, new Vector3(Mathf.Sin(a) * 0.98f, -0.18f * Mathf.Sin(a), Mathf.Cos(a)));
                float was = SdK; BmPlace(o, ax, roll); var dg = WpFind("GrenadeDrum", Kit.Soldier); bmScale = was * 1.75f; bmTint = Rgba.White; bmHot = new Rgba(1f, 0.45f, 0.12f, 0.4f + 0.25f * Mathf.Sin(T * 40f)); BmDraw(dg.M.Part("GrenadeDrum", BmLevel), 1f, 0f); bmHot = default(Rgba);
            }
            msCast = false;
            MsEnd(MsHeroKey(p.Id, 0), p.Aim, Time.frameCount);
            PvModelEnd();
            return true;
        }

        // --- The light and the blows ---------------------------------------------------------------------------------------------

        readonly List<KtPath> gxPath = new List<KtPath>();

        void GxTrail(bool stock, bool glow)
        {
            const float dt = 1f / 600f, life = 0.15f;
            gxPath.Clear();
            for (int i = Mathf.CeilToInt(life / dt); i >= 0; i--)
            {
                float age = i * dt, t = GxNow.Script(GxReal - age), lit = GxReal < age ? 0f : GxNow.Body.At(stock ? TmCut : KtCut, t, 0f);
                if (lit <= 0.02f && gxPath.Count == 0)
                    continue;
                Vector3 a = GxGunAt(t, stock ? -2f : 12f, 0f, true), b = GxGunAt(t, stock ? -GxStock - 3f : GxMuzzle, 0f, true);
                if (i > 0 && gxPath.Count > 0 && (b - gxPath[gxPath.Count - 1].Tip).sqrMagnitude < 9f)
                    continue;
                gxPath.Add(new KtPath { In = a, Tip = b, T = KtClock - age, E = lit });
            }
            if (gxPath.Count < 2)
                return;
            EfBegin(new V2(gxPath[0].In.x, gxPath[0].In.y));
            Rgba col = OaGold, deep = new Rgba(0.6f, 0.22f, 0.04f);
            for (int i = 1; i < gxPath.Count; i++)
            {
                KtPath a = gxPath[i - 1], b = gxPath[i];
                float x = a.E * Mathf.Clamp01(1f - (KtClock - a.T) / life), y = b.E * Mathf.Clamp01(1f - (KtClock - b.T) / life);
                if (x + y < 0.01f)
                    continue;
                KtSlice(a, b);
                if (glow) { TmStrip(a.In, b.In, b.Tip, a.Tip, col.WithAlpha(0f), col.WithAlpha(0f), col.WithAlpha(0.3f * y), col.WithAlpha(0.3f * x)); continue; }
                TmStrip(a.In, b.In, b.Tip, a.Tip, deep.WithAlpha(0.04f * x), deep.WithAlpha(0.04f * y), col.WithAlpha(0.6f * y), col.WithAlpha(0.6f * x));
                TmStrip(Vector3.Lerp(a.In, a.Tip, 0.9f), Vector3.Lerp(b.In, b.Tip, 0.9f), b.Tip, a.Tip, OaPale.WithAlpha(0.2f * x), OaPale.WithAlpha(0.2f * y), OaPale.WithAlpha(0.95f * y), OaPale.WithAlpha(0.95f * x));
            }
            EfEnd();
        }

        void GxFx(bool glow)
        {
            if (GxNow == null || !game.Players.Values.Any(GxOn))
                return;
            var m = GxNow;
            GxTrail(true, glow);
            foreach (var s in m.Shots)
            {
                float a = GxReal - m.Real(s.T);
                if (GxT >= s.T && a >= 0f && a < 1f)
                    GxPuffs(s, a, glow);
            }
            m.Fx(this, glow);
            { var d = GxNow.Drum(GxT); if (d != null) { Vector3 q = GxArena(new Vector3(d.Value.x, d.Value.y, d.Value.z)); EfBegin(new V2(q.x, q.y), q.z); if (glow) EfPuff(new V2(q.x, q.y), q.z, 34f, GxFire.WithAlpha(0.5f)); EfEnd(); if (!glow) EfTrail(u => { var e = GxNow.Drum(Mathf.Max(0.67f, GxT - 0.12f * u)) ?? d; return GxArena(new Vector3(e.Value.x - 8f * u, e.Value.y, 5f)); }, 10, 15f, 0.8f, 0.85f, GxReal); } }
            foreach (var d in new[] { GxNow.Drum(GxT) })
                if (d != null && !glow)  // sparks and smoke off the rolling drum
                    for (int i = 0; i < 8; i++)
                    {
                        float ago = 0.02f * i; var e = GxNow.Drum(GxT - ago); if (e == null) break;
                        Vector3 q = GxArena(new Vector3(e.Value.x - 5f, 4f * EfNoise(i * 7), 4f + 40f * ago)); EfBegin(new V2(q.x, q.y), q.z); EfPuff(new V2(q.x, q.y), q.z, 3f + 1.2f * i, new Rgba(0.7f, 0.68f, 0.64f, 0.28f * (1f - i / 8f))); if (i < 4) EfPuff(new V2(q.x, q.y), q.z, 2.4f, GxFire.WithAlpha(0.8f)); EfEnd();
                    }
            foreach (var n in m.Nades)
                if (GxT >= n.T && GxT < n.End)
                    GxNade(n, glow);
            foreach (var b in m.Booms)
            {
                float a = GxReal - m.Real(b.T);
                if (GxT >= b.T && a >= 0f && a < 1.5f)
                {
                    Vector3 at = GxArena(b.At); V2 c = new V2(at.x, at.y);
                    EfBegin(c, Mathf.Max(6f, at.z)); GxBoom(c, b.R, a, (int)(b.T * 811f) + (int)b.At.x, glow); EfEnd();
                }
            }
            foreach (var h in m.Hits)
            {
                float a = GxReal - m.Real(h.T);
                if (GxT < h.T || a < 0f || a > 1.4f || h.Size < 0.05f)
                    continue;
                Vector3 at = GxArena(h.At); int seed = (int)(h.T * 977f + h.At.y); V2 c = new V2(at.x, at.y);
                oaCol = OaGold;
                EfBegin(c, Mathf.Max(6f, at.z));
                if (h.Kind == 's') GxKickUp(c, h.Size, a, seed, glow); else OaHit(at, h.Dir, h.Size, a, seed, glow);
                EfEnd();
            }
        }

        /// Where something in the air is, in px.
        Vector3 GxNadePx(NadeMock.Nade n, float t)
        {
            if (n.Way != null) return n.Way(t);
            if (n.Land < 0f) return GxLeftPx(t, new Vector3(2f, 0f, 3.5f));  // (in the left hand)
            if (t >= n.Land && n.After != null) return n.After(t);
            if (n.Muzzle == null) n.Muzzle = GxGunPx(n.T, GxMuzzle, 2.6f * SdK);
            float u = Mathf.Clamp01((t - n.T) / Mathf.Max(0.01f, n.Land - n.T));
            return Vector3.Lerp(n.Muzzle.Value, n.To, u) + new Vector3(0f, 0f, 4f * n.High * u * (1f - u));
        }

        void GxNade(NadeMock.Nade n, bool glow)
        {
            Vector3 px = GxNadePx(n, GxT), q = GxArena(px); if (q.z > 330f) return;
            V2 c = new V2(q.x, q.y); bool held = n.Land < 0f && n.Way == null; float k = n.Big * (n.Kind == 'F' ? 1.45f : 1f), a = GxT - n.T; int seed = (int)(n.T * 733f);
            Vector3 was = GxNadePx(n, Mathf.Max(n.T, GxT - 0.012f)), run = px - was; Vector3 d;
            if (n.Kind == 'F' || run.sqrMagnitude < 0.05f || n.Turn == 0f && !held) d = n.Kind == 'F' ? (held ? (GxT > 1.38f ? new Vector3(0f, 0f, -1f) : new Vector3(0.2f, 0f, 1f)) : run.sqrMagnitude > 0.05f ? run.normalized : Vector3.forward) : n.Lit < 90f ? new Vector3(-0.8f, 0f, 0.6f) : run.sqrMagnitude > 0.05f ? run.normalized : Vector3.forward;
            else if (held) d = new Vector3(0.3f, 0f, 0.95f); else { float g = 0.6f - Mathf.Min(a, n.Lit - n.T) * n.Turn * Mathf.Deg2Rad; d = new Vector3(Mathf.Cos(g), 0.3f, Mathf.Sin(g)); }
            d = d.normalized;
            Rgba skin = n.Kind == 's' ? GxCan : n.Kind == 'f' ? GxRed : GxOlive, lit = n.Kind == 's' ? Rgba.White : n.Kind == 'f' ? GxHot : GxOliveLt, tip = n.Kind == 's' ? GxTeal : n.Kind == 'f' ? GxHot : GxTip;
            if (!glow && !held && q.z > 4f) { EfBegin(c, 1f); EfDown(); Circle(c, 6.5f * k * Mathf.Clamp01(1.3f - q.z / 240f), GxInk.WithAlpha(0.45f * Mathf.Clamp01(1.2f - q.z / 260f)), 14); EfUp(); EfEnd(); }
            if (n.Trail && GxT < n.Lit)
            {
                bool flare = n.Kind == 'f' || n.Kind == 'H'; int many = 12;
                for (int i = many; i >= 1 && !glow; i--)
                {
                    float t = GxT - 0.016f * i; if (t < n.T) continue;
                    Vector3 e = GxArena(GxNadePx(n, t)); V2 ec = new V2(e.x, e.y); float u = i / (many + 1f); if (e.z > 330f) continue;
                    EfBegin(ec, e.z); EfPuff(ec, e.z + 3f * u, (2.6f + 4.4f * u) * k, (flare ? GxFire.Mix(new Rgba(0.4f, 0.36f, 0.36f), u) : n.Kind == 's' ? GxTeal.Mix(Rgba.White, 0.4f) : new Rgba(0.84f, 0.8f, 0.72f)).WithAlpha(0.42f * (1f - u))); if (i < 6 && n.Kind != 's') EfPuff(ec, e.z, (3.2f - 0.4f * i) * k, GxFire.WithAlpha(0.75f * (1f - u))); EfEnd();
                }
                if (n.Kind == 'H' && !glow) for (int s = 0; s < 2; s++) EfTrail(u => { float t = Mathf.Max(n.T, GxT - 0.11f * u); return GxArena(GxNadePx(n, t)); }, 9, s == 0 ? 20f : 10f, s == 0 ? 0.6f : 1f, 0.9f, GxReal);
            }
            EfBegin(c, q.z);
            if (glow)
            {
                EfPuff(c, q.z, (n.Kind == 'f' ? 24f : n.Kind == 'H' ? 22f : 11f) * k, (n.Kind == 's' ? GxTeal : GxFire).WithAlpha(held ? 0.15f : 0.4f));
                if (GxT >= n.Lit && Mathf.Repeat((GxT - n.Lit) * 9f, 1f) < 0.5f) EfPuff(c, q.z + 3f, 20f, GxRed.WithAlpha(0.8f));
            }
            else
            {
                float l = 6f * k, w = 7f * k;
                EfBar(q - d * (l + 1.4f), q + d * (l + 1.4f), w + 2.4f, w + 2.4f, GxInk, GxInk); EfBall(new V2(q.x + d.x * l, q.y + d.y * l), q.z + d.z * l, w * 0.5f + 1.2f, GxInk, 12);
                EfBar(q - d * l, q + d * l * 0.7f, w, w, skin, skin.Mix(lit, 0.45f)); EfBar(q - d * l, q - d * (l * 0.55f), w * 1.06f, w * 1.06f, OaGold, OaGold); EfBar(q + d * (l * 0.25f), q + d * (l * 0.45f), w * 1.04f, w * 1.04f, OaGold, OaGold);
                EfBall(new V2(q.x + d.x * l * 0.85f, q.y + d.y * l * 0.85f), q.z + d.z * l * 0.85f, w * 0.48f, tip, 12);
                if (GxT >= n.Lit) { bool on = Mathf.Repeat((GxT - n.Lit) * 9f, 1f) < 0.5f; EfBall(new V2(q.x - 1f, q.y + 1.5f), q.z + 5f, on ? 4f : 2.6f, on ? GxHot.Mix(GxRed, 0.4f) : GxRed.Mix(GxInk, 0.5f), 10); }
            }
            EfEnd();
        }

        /// The gun fired: light on the floor and at the muzzle (no flash drawn, as today), a kick of smoke, dust round its feet.
        void GxPuffs(NadeMock.Shot s, float a, bool glow)
        {
            Vector3 at = GxGunAt(s.T, GxMuzzle, 2.6f * SdK), back = GxGunAt(s.T, GxMuzzle - 8f, 2.6f * SdK), way = (at - back).normalized; V2 c = new V2(at.x, at.y); float k = Mathf.Sqrt(s.Kick); int seed = (int)(s.T * 613f);
            Rgba col = s.Teal ? GxTeal : new Rgba(1f, 0.72f, 0.36f);
            EfBegin(c, Mathf.Max(6f, at.z));
            if (glow) { float u = a / 0.14f; if (u < 1f) { EfPuff(c, at.z, 46f * k * (1f - 0.3f * u), col.WithAlpha(0.55f * (1f - u))); EfPuff(c, 3f, 60f * k, col.WithAlpha(0.2f * (1f - u))); } EfEnd(); return; }
            for (int i = 0; i < 11 * k; i++)
            {
                float v = Mathf.Clamp01(a / (0.5f + 0.3f * Mathf.Abs(EfNoise(seed + i * 5)))), far = (6f + 34f * k * Mathf.Abs(EfNoise(seed + i * 7))) * KnUp(v); if (v >= 1f) continue;
                Vector3 e = at + way * far + new Vector3(EfNoise(seed + i * 3), EfNoise(seed + i * 11), EfNoise(seed + i * 13)) * (12f * v) + new Vector3(0f, 0f, 14f * v);
                EfPuff(new V2(e.x, e.y), Mathf.Max(3f, e.z), 3.5f + 9f * k * v, (s.Teal ? GxTeal.Mix(Rgba.White, 0.5f) : new Rgba(0.75f, 0.73f, 0.7f)).WithAlpha(0.34f * (1f - v)));
            }
            for (int i = 0; i < 9 && a < 0.2f; i++) { float u = a / 0.2f; Vector3 e = (way + new Vector3(EfNoise(seed + i * 17), EfNoise(seed + i * 19), EfNoise(seed + i * 23)) * 0.35f).normalized, o = at + e * (60f * k * KnUp(u)); EfBar(o, o + e * (9f * (1f - u)), 2f * (1f - u), 0.3f, GxHot, col.WithAlpha(0f)); }
            EfEnd();
            Vector3 b = GxArena(GxNow.Base(s.T)); V2 f = new V2(b.x, b.y);
            EfBegin(f, 4f); for (int i = 0; i < 7; i++) { float v = a / 0.55f; if (v < 1f) EfPuff(f + V2.FromAngle(i * 0.9f + EfNoise(seed + i)) * (12f + 20f * KnUp(v)), 3f + 6f * v, 5f + 7f * v, GxDust.WithAlpha(0.22f * (1f - v))); } EfEnd();
        }

        void GxKickUp(V2 c, float r, float a, int seed, bool glow)
        {
            float v = a / 0.6f; if (v >= 1f || glow) return;
            if (a < 0.24f) EfWave(c, r * 1.3f * KnUp(a / 0.24f), 8f * (1f - a / 0.24f) + 1f, new Rgba(0.9f, 0.86f, 0.78f, 0.5f * (1f - a / 0.24f)));
            for (int i = 0; i < 10; i++) EfPuff(c + V2.FromAngle(i * MathX.Tau / 10f + 0.5f * EfNoise(seed + i)) * (r * (0.3f + 0.9f * KnUp(v))), 4f + 9f * v, r * (0.2f + 0.24f * v), GxDust.WithAlpha(0.36f * (1f - v)));
        }

        /// A lump of fire `v` through its life: white hot, orange, then soft smoke that thins out.
        void GxRoll(Vector3 p, float r, float v, float seed)
        {
            float hot = Mathf.Clamp01(1f - v / 0.42f), smoke = Mathf.Clamp01((v - 0.2f) / 0.25f) * Mathf.Clamp01((1f - v) / 0.55f);
            if (smoke > 0.01f) EfPuff(new V2(p.x, p.y), p.z + 3f, r * 1.75f, new Rgba(0.2f, 0.18f, 0.18f).Mix(new Rgba(0.46f, 0.43f, 0.42f), v).WithAlpha(0.3f * smoke));
            if (hot > 0.01f) EfBillow(p, r, 0.34f + 0.72f * hot, 0.95f * Mathf.Clamp01(hot * 2.6f), GxReal, seed);
        }

        /// A grenade going off on the floor: a white heart, fire rolling up and out of it, a wave, slabs, splinters, then smoke and a scorch.
        void GxBoom(V2 c, float r, float a, int seed, bool glow)
        {
            float u = Mathf.Clamp01(a / 0.3f), grow = KnUp(u), fade = 1f - u, clock = GxReal;
            if (glow)
            {
                if (u < 1f) { EfPuff(c, r * 0.25f, r * (0.8f + 0.5f * grow), GxHot.WithAlpha(0.75f * fade)); EfPuff(c, 3f, r * 1.7f, GxFire.WithAlpha(0.4f * fade)); }
                return;
            }
            float cool = Mathf.Clamp01(1f - (a - 0.7f) / 0.8f);
            EfDown(); Circle(c, r * 0.5f * KnUp(a / 0.08f), GxInk.WithAlpha(0.28f * cool), 28); Circle(c, r * 0.34f * KnUp(a / 0.08f), GxInk.WithAlpha(0.4f * cool), 24);
            for (int i = 0; i < 7; i++) GxCrack(c, i * MathX.Tau / 7f + 0.4f * EfNoise(seed + i), r * (0.62f + 0.2f * EfNoise(seed + i * 5)) * KnUp(a / 0.1f), 3, 3.4f * r / 50f, seed + i * 9, a, cool);
            EfUp();
            if (u < 1f) { EfWave(c, r * 1.1f * grow, (14f + 0.16f * r) * fade + 2f, GxFire.Mix(GxHot, 0.5f).WithAlpha(0.85f * fade)); EfWave(c, r * 1.07f * grow, 7f * fade + 2f, OaPale.WithAlpha(0.95f * fade)); }
            int n = r > 60f ? 40 : 22;
            for (int i = 0; i < n; i++)  // fire, rolling up as it cools to smoke
            {
                float late = 0.05f * Mathf.Abs(EfNoise(seed + i * 23)), life = 0.62f + 0.4f * Mathf.Abs(EfNoise(seed + i * 3)), v = (a - late) / life; if (v <= 0f || v >= 1f) continue;
                float g = i * 2.4f + 0.4f * EfNoise(seed + i), out1 = r * (0.1f + 0.5f * Mathf.Sqrt((i + 0.5f) / n)) * KnUp(v * 1.6f), z = r * (0.12f + 0.5f * (1f - (float)i / n)) * KnUp(v * 1.3f) + 16f * v * v;
                GxRoll(new Vector3(c.X + Mathf.Cos(g) * out1, c.Y + Mathf.Sin(g) * out1, 4f + z), r * (0.1f + 0.13f * Mathf.Sqrt(v)), v, seed + i * 1.7f);
            }
            if (a < 0.1f) { EfPuff(c, r * 0.22f, r * 0.62f * (1f - a / 0.13f), OaPale.WithAlpha(1f)); }
            if (u < 1f)
                for (int i = 0; i < 16; i++)  // splinters
                {
                    float g = i * 2.4f + EfNoise(seed + i * 13), e = 0.25f + 0.9f * Mathf.Abs(EfNoise(seed + i * 29)); Vector3 d = new Vector3(Mathf.Cos(g) * Mathf.Cos(e), Mathf.Sin(g) * Mathf.Cos(e), Mathf.Sin(e)), o = new Vector3(c.X, c.Y, 5f); float l0 = r * (0.3f + 1.05f * grow);
                    EfBar(o + d * l0, o + d * (l0 + r * 0.3f * fade), 3f * fade, 0.4f, OaPale.WithAlpha(fade), GxFire.WithAlpha(0.6f * fade));
                }
            oaCol = GxFire;
            for (int i = 0; i < 9; i++) { float g = i * MathX.Tau / 9f + 0.5f * EfNoise(seed + i * 7), sp = 0.75f + 0.35f * EfNoise(seed + i * 11); GxSlab(c + V2.FromAngle(g) * (r * (0.2f + 1.5f * a) * sp), (170f * a - 360f * a * a) * (0.8f + 0.35f * EfNoise(seed + i * 17)) * Mathf.Min(1.3f, r / 62f), (2f + 1.5f * sp) * Mathf.Min(1.3f, r / 50f), seed + i, a); }
        }

        // --- What a move has of its own ------------------------------------------------------------------------------------------

        /// Daisy Chain's clacker in the left fist: its light goes from red to white as it's squeezed.
        public void GxClacker(float from, float to, float squeeze, bool glow)
        {
            if (GxT < from || GxT > to) return;
            Vector3 at = GxArena(GxLeftPx(GxT, new Vector3(1f, 0f, 3f))); V2 c = new V2(at.x, at.y); float hit = Mathf.Clamp01(1f - Mathf.Abs(GxReal - GxNow.Real(squeeze) - 0.03f) / 0.12f);
            EfBegin(c, at.z);
            if (glow) EfPuff(c, at.z + 6f, 10f + 15f * hit, GxRed.WithAlpha(0.45f + 0.5f * hit));
            else
            {
                EfBar(at - new Vector3(0f, 0f, 3f), at + new Vector3(0f, 0f, 6f), 7f, 7f, GxInk, GxInk); EfBar(at - new Vector3(0f, 0f, 2f), at + new Vector3(0f, 0f, 5f), 4.8f, 4.8f, new Rgba(0.3f, 0.34f, 0.24f), GxOlive);
                float lift = GxT < squeeze ? 5f : 1.5f; EfBar(at + new Vector3(2f, 0f, 5f), at + new Vector3(2f + lift, 0f, -1f), 2.4f, 2f, GxCan, GxCan); EfBall(c, at.z + 7f, 2.4f + 2f * hit, GxRed.Mix(Rgba.White, 0.8f * hit), 10);
            }
            EfEnd();
        }

        /// Where one is coming down: a ring closing on it.
        public void GxMark(Vector3 px, float r, float from, float land, bool glow)
        {
            float u = (GxT - from) / (land - from); if (u <= 0f || u >= 1f || glow) return;
            Vector3 at = GxArena(px); V2 c = new V2(at.x, at.y); float on = Mathf.Clamp01(u * 4f);
            EfBegin(c, 1f); EfDown(); Circle(c, r * (0.15f + 0.4f * u), GxInk.WithAlpha(0.4f * u), 24); Arc(c, r, 0.8f, GxFire.WithAlpha(0.4f * on), 40); Circle(c, r * u, GxFire.WithAlpha(0.13f * on), 32); EfUp(); EfEnd();
        }

        /// Light It Up: the smoke, and the fire that runs through it from where the round went in.
        public void GxCloud(Vector3 mid, float r, float open, Vector3 hit, float lit, bool glow)
        {
            float a = GxT - open; if (a <= 0f) return;
            Vector3 w = GxArena(mid), h = GxArena(hit); V2 c = new V2(w.x, w.y); float grow = KnUp(Mathf.Clamp01(a / 0.55f)), real = GxReal - GxNow.Real(lit); if (GxT < lit) real = -1f;
            if (glow) { if (real > 0f && real < 0.7f) { EfBegin(c, 20f); EfPuff(c, 22f, r * 1.7f, GxFire.WithAlpha(0.7f * (1f - real / 0.7f))); EfEnd(); } return; }
            EfBegin(c, 12f);
            if (real < 0f) { EfDown(); Circle(c, r * grow, GxTeal.WithAlpha(0.1f), 32); Arc(c, r * grow, 1.6f, GxTeal.WithAlpha(0.6f), 48); EfUp(); }
            const int n = 74;
            for (int i = 0; i < n; i++)
            {
                float d = r * 0.94f * Mathf.Sqrt((i + 0.5f) / n) * grow, g = i * 2.4f + GxT * 0.35f * (i % 2 == 0 ? 1f : -1f); V2 q = c + V2.FromAngle(g) * d; float z = 7f + 24f * (0.5f + 0.5f * EfNoise(i * 3)) * grow + 2f * Mathf.Sin(GxT * 3f + i), size = (18f + 5f * EfNoise(i * 7)) * (0.4f + 0.6f * grow);
                float burn = real < 0f ? -1f : real - q.DistanceTo(new V2(h.x, h.y)) / 760f;
                if (burn < 0f) EfPuff(q, z, size, GxTeal.Mix(Rgba.White, 0.45f + 0.25f * EfNoise(i)).WithAlpha(0.2f));
                else { float v = burn / (0.65f + 0.35f * Mathf.Abs(EfNoise(i * 5))); if (v < 1f) GxRoll(new Vector3(q.X, q.Y, z + 40f * v), size * (0.55f + 0.5f * v), v, i * 1.7f); }
            }
            EfEnd();
        }

        void GxSlab(V2 at, float z, float size, int seed, float a)
        {
            if (z < 0f || a > 0.7f)
                return;
            EfUp(z + 3f);
            EfRock(at, size, seed, new Rgba(0.09f, 0.1f, 0.14f), new Rgba(0.27f, 0.29f, 0.36f), new Rgba(0.56f, 0.6f, 0.7f), oaCol.WithAlpha(0.6f), 1f);
        }

        void GxCrack(V2 at, float g, float len, int n, float wide, int seed, float a, float cool)
        {
            V2 was = at;
            for (int k = 1; k <= n; k++)
            {
                V2 q = at + V2.FromAngle(g + 0.16f * EfNoise(seed + k)) * (len * k / n);
                Line(was, q, wide * (1f - 0.8f * k / n), GxInk.WithAlpha(0.85f * cool));
                if (a < 0.5f)
                    Line(was, q, wide * 0.4f * (1f - 0.8f * k / n), oaCol.WithAlpha(1f - a / 0.5f));
                was = q;
            }
        }

    }
}
