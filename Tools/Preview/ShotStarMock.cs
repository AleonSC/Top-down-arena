using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// STARCLIP=<id>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d; starmock.sh runs it, 1 player): the DPS Ninja's Shuriken reworked (Docs/ShurikenRework.md), acted out by the real figure, stars and
// enemies in the real arena (StarMocks below); `today` and `today-alt` are the Fire and the Alt in the game, played by the game. A mockup: the rest isn't played by the game's rules. It borrows the
// Lightbringer mockup's stage (ShotLightMock.cs: LightMock, its foes, hits and hit-stop). starmock.sh compiles copies of a few of the game's files that ask this one first, so the game has nothing of it.
static partial class Shot {
  static bool StarClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("STARCLIP"); if (env == null) return false;
    var inv = System.Globalization.CultureInfo.InvariantCulture; Func<string, string, string> var_ = (k, no) => Environment.GetEnvironmentVariable(k) ?? no;
    var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1;
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    var g = host.Game; g.Bot = false; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    bool today = q[0].StartsWith("today"), alt = q[0] == "today-alt"; var s = StarMocks.Of(today ? "crosscut" : q[0]); var m = s.M; V2 home = new V2(620f, 520f);
    me.Kit = Kit.Ninja; me.Role = Role.Dps; me.Stats = new Stats(); me.Def = Defs.Get(Role.Dps); me.Weapon = Defs.WeaponOf(WeaponId.Shuriken); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f; me.Combo = 0; me.StarStance = 0;
    foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    var foes = new List<Enemy>(); Func<EnemyType, V2, Enemy> put = (type, at) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; return e; };
    foreach (var f in m.Foes) foes.Add(put(f.Type, home + LightMocks.XY(f.Stand)));
    var far = put(EnemyType.Brute, new V2(1500f, 80f));
    float zoom = float.Parse(var_("LKZOOM", "3.05"), inv); V2 look = new V2(112f, -12f);
    int from = q.Length > 2 ? int.Parse(q[2]) : 0, len = q.Length > 3 ? int.Parse(q[3]) : today ? (alt ? 132 : 126) : Mathf.RoundToInt(m.RealLen * 60f), n = 0;
    var steps = new List<string>(); var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(1275f, 5f, 0f); set("aimLine", false);
    var rattle = typeof(ArenaApp).GetMethod("Rattle", f2); float was = -1f;
    ArenaApp.LkHome = home; ArenaApp.LkNow = today ? null : m; ArenaApp.ZkNow = today ? null : s;
    for (int i = -30; i < len; i++) {
      float real = Mathf.Max(0f, i / 60f), t = today ? real : m.Script(real); ArenaApp.LkT = t; ArenaApp.LkReal = real; string say = today ? "" : s.Say(t);
      g.State = MatchState.Fighting; me.Hp = me.MaxHp; me.InvulnT = 9f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear();
      foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
      if (today) {
        // the fan: Fire held; the Great Star: Alt tapped, a route drawn round behind them with Fire held, and let go
        V2 aim = me.Pos + new V2(240f, 0f); bool fire = !alt && i >= 2 && i < 96, act = false;
        if (alt) { act = i >= 4 && i < 7; fire = i >= 42 && i < 78; float u = Mathf.Clamp01((i - 42) / 34f); var c = new ArenaApp.KtClip("h 0 40 30 0,.25 120 34 0,.5 205 20 0,.7 240 -24 0,.85 190 -50 0,1 110 -44 0"); aim = fire || i >= 78 ? home + new V2(c.At(0, u, 0f), c.At(1, u, 0f)) : aim; say = i < 4 ? "" : i < 42 ? "Alt: the other stance" : i < 78 ? "Hold Fire: draw a route" : "Let go: throw"; }
        else say = "";
        HostInput = () => new PlayerInput { AimAt = aim, Fire = fire, WeaponAction = act };
        foreach (var e in foes) { e.FireT = 99f; e.Hp = e.MaxHp; }
      } else {
        g.Bullets.Clear(); g.Effects.Clear(); g.Zones.Clear(); me.FireCd = 1f; HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(240f, 0f) };
        me.Pos = me.Disp = home + LightMocks.XY(m.Base(t)); foreach (var e in foes) e.Pos = e.Disp = new V2(1500f, 860f);  // (out of its way while the game plays its frame)
        if (i > 0) { foreach (var v in m.Hits) if (m.Real(v.T) > was && m.Real(v.T) <= real && v.Shake > 0f) rattle.Invoke(app, new object[] { v.Shake, 0.18f }); foreach (var v in m.Slams) if (m.Real(v.T) > was && m.Real(v.T) <= real && v.Shake > 0f) rattle.Invoke(app, new object[] { v.Shake, 0.22f }); was = real; }
      }
      Step(host); me.InvulnT = 0f; me.Flash = 0f; far.Pos = far.Disp = new V2(1500f, 80f); far.FireT = 99f;
      if (today) { foreach (var e in foes) e.Disp = e.Pos; me.Disp = me.Pos; }
      else {
        me.Aim = 0f; me.Pos = me.Disp = home + LightMocks.XY(m.Base(t)); g.Bullets.Clear(); g.Effects.Clear(); g.Zones.Clear();
        for (int k = 0; k < foes.Count; k++) {
          var e = foes[k]; var f = m.Foes[k]; var at = s.At(f, t); e.Pos = e.Disp = home + LightMocks.XY(at); e.Hp = e.MaxHp; e.FireT = 99f; e.FrozenT = e.FrostChillT = e.IceT = e.SlowT = 0f; e.StunT = f.Stunned(t) ? 0.2f : 0f; e.Flash = 0f;
          ArenaApp.LkLifts[e.Id] = at.z; e.AirFrom = 0f; e.AirMax = 0.6f; e.AirT = at.z > 3f ? 0.3f : 0f;
          foreach (float b in f.Struck) if (t >= b && real - m.Real(b) < 0.07f) e.Flash = 0.1f;
        }
      }
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); set("camZoom", zoom); set("camFocus", home + look - new V2(lean.X, -lean.Y)); set("trauma", 0f);
      if (i >= from && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(var_("LKLABEL", "0") == "1" ? t.ToString("0.00") : say); }
      else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    /// A move of the mockup: LightMock's stage (px from where the Ninja stands: x ahead, y to its right, z up), its body a clip of NinjaMoves.cs's, and the stars in the air.
    public sealed class StarMock
    {
        public readonly LightMock M = new LightMock();
        internal ArenaApp.KtClip Body;
        public List<Fly> Flies = new List<Fly>();
        public Func<float, string> Say = t => "";
        public Func<float, int> Held = t => 1;  // in its right hand: 0 nothing, 1 a star, 2 the Great Star
        public float Back = 0.5f; public bool Walks = true;               // thrown about, they walk back to where they stood before the clip ends

        /// A star in the air from T0 to T1; then, in `In` till `Until` (spinning on there: Saw), or gone.
        public sealed class Fly { public float T0, T1, Until = -1f, Size = 1f, Ink = 1f, Turn = 34f; public Func<float, Vector3> At; public LightMock.Foe In; public Vector3 Off; public bool Great, Saw; }

        public Vector3 At(LightMock.Foe f, float t)
        {
            var p = f.At(t); if (!Walks) return p;
            float u = Mathf.Clamp01((t - (M.Len - 0.05f - Back)) / Back); return Vector3.Lerp(p, f.Stand, u * u * (3f - 2f * u));
        }
    }

    public static class StarMocks
    {
        static Vector3 V(float x, float y, float z = 0f) => new Vector3(x, y, z);
        static float S(float t, float a, float b) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }
        const float Z = 27f;  // how high a star flies, px
        static readonly Vector3 Hand = new Vector3(32f, -3f, 34f);
        const string Rest = "h 0 -11 15 27|b 0 160 25|l 0 15 -9 6|c 0 8|n 0 44|w 0 24|s 0 -6|R 0 -11 8 0|L 0 9 -8 0|u 0 0|y 0 0|g 0 0";

        // the body, a piece at a time
        const string Over = "h 0 -8 13 38,.03 -10 12 41,.075 16 2 44,.11 26 -4 28,.16 19 -15 19,.24 14 -12 20|b 0 150 40,.075 10 40,.11 -10 -10,.16 -60 -30|l 0 18 -8 30,.05 14 -12 28,.12 -10 -14 22,.24 -8 -13 24|c 0 3,.05 2,.11 8,.24 7|n 0 0,.04 -8,.11 42,.24 34|w 0 34,.04 42,.11 -40,.24 -30|s .04 -8,.11 6,.24 0|R 0 -11 7 0,.05 -10 7 2,.11 -13 7 1,.2 -13 7 0|L 0 6 -6 0,.05 10 -6 5,.11 14 -6 0",
            Back = "h 0 0 -16 20,.03 -3 -16 19,.08 22 -4 25,.11 25 10 28,.16 14 24 32,.24 10 23 31|b 0 -120 0,.08 -20 5,.11 30 8,.16 90 20|l 0 6 -14 24,.08 -6 -18 26,.24 -8 -18 27|c 0 7,.05 9,.11 6,.24 5|n 0 34,.05 40,.11 24,.24 20|w 0 -44,.04 -52,.11 34,.24 36|s 0 -6,.11 6|R 0 10 7 0,.05 12 8 3,.11 15 8 0|L 0 -10 -7 0,.11 -13 -6 1,.2 -13 -6 0",
            Leap = "h 0 8 -10 24,.06 0 -16 23,.11 25 8 28,.17 12 22 30,.32 -6 18 28|b 0 -90 0,.06 -120 0,.11 10 0,.17 80 10|l 0 4 -8 24,.11 -4 -20 32,.32 -8 -18 28|y 0 0,.07 -30,.11 6,.3 360|u .07 0,.12 9,.19 19,.25 16,.31 0|c 0 6,.07 10,.17 0,.31 9,.4 7|n 0 26,.07 30,.17 6,.31 38,.4 34|w 0 -20,.07 -34,.11 20,.32 20|R 0 -6 7 0,.11 -6 7 1,.19 -2 5 6,.31 -10 9 0|L 0 6 -7 0,.07 9 -7 2,.19 7 -6 11,.31 10 -8 0",
            Ear = "h 0 -4 16 40,.035 -8 15 43,.08 18 4 40,.11 27 -2 27,.16 18 -14 17,.25 10 -12 18|b 0 150 60,.08 10 30,.11 0 -5,.16 -50 -50|l 0 20 -4 34,.11 -8 -16 22,.25 -8 -14 24|u .03 0,.07 4,.11 0|c 0 1,.04 -1,.11 9,.25 9|n 0 -6,.04 -18,.11 50,.25 44|w 0 38,.04 48,.11 -42,.25 -20|R 0 -9 7 0,.07 -10 7 7,.11 -9 7 9,.17 -4 7 5,.25 -10 7 0|L 0 9 -6 0,.07 10 -5 1,.11 14 -5 0",
            Both = "h 0 10 -11 31,.06 9 -13 32,.11 25 4 31,.18 15 26 33,.38 12 27 31|b 0 -80 20,.06 -95 25,.11 0 0,.18 65 0,.38 65 5|l 0 10 11 29,.06 9 13 30,.11 25 -4 29,.18 15 -26 33,.38 12 -27 31|c 0 5,.06 9,.11 9,.38 9|n 0 10,.06 16,.11 30,.2 22,.38 18|w 0 0,.38 0|s 0 0|R 0 -4 6 0,.11 -16 8 0,.38 -15 8 0|L 0 8 -6 0,.06 10 -6 4,.11 17 -6 0,.38 16 -6 0",
            Discus = "h 0 4 22 24,.12 -14 22 22,.17 -17 20 24,.27 16 20 27,.31 26 6 28,.38 14 -16 34,.5 10 -17 32|b 0 60 0,.15 130 -10,.27 40 0,.31 0 5,.38 -70 20|l 0 12 -8 28,.12 20 -4 27,.27 -8 -20 26,.38 -14 -16 24|y 0 0,.12 34,.16 40,.31 -360|u .15 0,.22 8,.31 0|c 0 7,.14 11,.22 3,.31 12,.5 10|n 0 14,.14 20,.31 36,.5 28|w 0 20,.14 46,.31 -34,.5 -26|s 0 0,.14 10,.31 -10,.5 0|R 0 -6 13 0,.14 -10 13 0,.22 -2 9 5,.31 -14 11 0|L 0 6 -13 0,.14 8 -13 2,.22 4 -9 6,.31 15 -11 0";

        /// Pieces of a body one after another: each from its own time on, slower by `k`; a whole turn in one is kept for the next.
        sealed class Body_
        {
            readonly Dictionary<char, List<KeyValuePair<float, string>>> keys = new Dictionary<char, List<KeyValuePair<float, string>>>(); float turned;
            public Body_ Add(float at, string s, float k = 1f)
            {
                var inv = System.Globalization.CultureInfo.InvariantCulture; float end = turned;
                foreach (var part in s.Split('|'))
                {
                    char c = part.Trim()[0]; if (!keys.TryGetValue(c, out var l)) keys[c] = l = new List<KeyValuePair<float, string>>(); l.RemoveAll(x => x.Key > at - 0.004f);  // (a new piece takes over from the last one)
                    foreach (var key in part.Trim().Substring(1).Split(','))
                    {
                        var n = key.Trim().Split(' '); float t = at + float.Parse(n[0], inv) * k; string rest = string.Join(" ", n.Skip(1));
                        if (c == 'y') { end = turned + float.Parse(rest, inv); rest = end.ToString(inv); }
                        l.Add(new KeyValuePair<float, string>(t, rest));
                    }
                }
                turned = Mathf.Round(end / 360f) * 360f; return this;
            }
            internal ArenaApp.KtClip Clip => new ArenaApp.KtClip(string.Join("|", keys.Select(k => k.Key + " " + string.Join(",", k.Value.OrderBy(x => x.Key).Select(x => x.Key.ToString("0.0000", System.Globalization.CultureInfo.InvariantCulture) + " " + x.Value)))));
        }

        static StarMock New(float len)
        {
            var s = new StarMock(); s.M.Len = len;
            foreach (var p in new[] { V(118f, -46f), V(132f, 4f), V(112f, 52f), V(178f, -30f), V(190f, 26f), V(232f, -4f) }) s.M.Foes.Add(new LightMock.Foe { Stand = p });
            return s;
        }

        static void Hit(StarMock s, float t, LightMock.Foe f, float dir, float push = 6f, float up = 0f, float size = 0.75f, float stop = 0.012f, float shake = 1.6f, float stun = 0f)
        {
            var p = f.At(t); s.M.Knock(f, t, V(Mathf.Cos(dir), Mathf.Sin(dir)) * push, up, 0.28f + 0.01f * up, stun);
            s.M.Hits.Add(new LightMock.Hit { T = t, At = V(p.x - 7f * Mathf.Cos(dir), p.y - 7f * Mathf.Sin(dir), Z + 1f), Dir = dir, Size = size, Stop = stop, Shake = shake });
        }

        /// A star thrown from `a` into `f`, where it stays till `until`.
        static StarMock.Fly Stick(StarMock s, float t, Vector3 a, LightMock.Foe f, Vector3 off, float until, float speed = 760f, float size = 1f, float push = 6f, bool saw = false)
        {
            float t1 = t; Vector3 b = a; for (int i = 0; i < 4; i++) { b = f.At(t1) + off; t1 = t + (b - a).magnitude / speed; }
            var fly = new StarMock.Fly { T0 = t, T1 = t1, In = f, Off = off, Until = until, Size = size, Saw = saw, At = x => Vector3.Lerp(a, b, (x - t) / (t1 - t)) };
            s.Flies.Add(fly); Hit(s, t1, f, Mathf.Atan2(b.y - a.y, b.x - a.x), push); return fly;
        }

        /// A smooth way through points, each at its own time.
        static Func<float, Vector3> Way(params Vector4[] k) => t =>
        {
            int n = k.Length; if (t <= k[0].w) return k[0]; if (t >= k[n - 1].w) return k[n - 1]; int i = 0; while (t >= k[i + 1].w) i++;
            Vector3 a = k[Mathf.Max(0, i - 1)], b = k[i], c = k[i + 1], d = k[Mathf.Min(n - 1, i + 2)]; float u = (t - k[i].w) / (k[i + 1].w - k[i].w), u2 = u * u, u3 = u2 * u;
            return (b * 2f + (c - a) * u + (a * 2f - b * 5f + c * 4f - d) * u2 + (b * 3f - a - c * 3f + d) * u3) * 0.5f;
        };
        static Vector4 K(float t, float x, float y, float z = Z) => new Vector4(x, y, z, t);

        /// Everyone its way passes is cut, once a pass.
        static void Cuts(StarMock s, StarMock.Fly f, float r, float push, float size = 0.8f, float stop = 0.012f, float shake = 1.8f, float up = 0f, float every = 0.16f)
        {
            foreach (var e in s.M.Foes)
            {
                float last = -9f;
                for (float t = f.T0; t < f.T1; t += 1f / 240f) { Vector3 p = f.At(t), q = e.At(t), d = f.At(t + 0.004f) - p; if (t - last > every && V(p.x - q.x, p.y - q.y).magnitude < r + 9f) { Hit(s, t, e, Mathf.Atan2(d.y, d.x), push, up, size, stop, shake); last = t; } }
            }
        }

        static ArenaApp.KtClip Path(float len, Func<float, Vector3> at)
        {
            var inv = System.Globalization.CultureInfo.InvariantCulture; var l = new List<string>();
            for (float t = 0f; t <= len; t += 0.02f) { var p = at(t); l.Add(string.Format(inv, "{0:0.000} {1:0.00} {2:0.00} {3:0.00}", t, p.x, p.y, p.z)); }
            return new ArenaApp.KtClip("h " + string.Join(",", l));
        }

        public static StarMock Of(string id) { var s = Make(id); s.M.Hits.Sort((a, b) => a.T.CompareTo(b.T)); s.M.Slams.Sort((a, b) => a.T.CompareTo(b.T)); s.M.Done(); return s; }

        // the Great Star: taken out with a turn of the wrist over the head (Alt), a route drawn with the free hand while it is held back (Fire), watched, caught
        const float Pen0 = 0.4f, Pen1 = 0.9f;
        const string Watch = "h 0 14 -16 34,.2 8 -14 32|b 0 -40 10|l 0 -14 -16 24,.2 -10 -16 26|c 0 10,.2 7|n 0 26,.2 14|w 0 -24,.2 -14|s 0 0|R 0 -13 9 0|L 0 13 -8 0",
            Caught = "h 0 25 10 44,.07 26 8 42,.16 6 22 34,.28 -14 24 24|b 0 0 20,.16 60 20,.28 140 0|l 0 6 -14 30,.28 18 -6 26|c 0 3,.07 2,.28 12|n 0 14,.07 20,.28 24|w 0 -24,.07 -34,.28 56|s 0 0|R 0 -12 9 0,.07 -10 9 4,.16 -18 12 0|L 0 13 -7 0";

        static Body_ Draw(Ink r)
        {
            var l = new List<string>(); var y = new List<string>(); var inv = System.Globalization.CultureInfo.InvariantCulture;
            for (float t = Pen0; t <= Pen1 + 0.001f; t += 0.05f) { var p = r.At(r.Pen(t)); float g = Mathf.Atan2(p.y, p.x), far = 17f + 8f * Mathf.Clamp01((p.magnitude - 40f) / 200f); l.Add(string.Format(inv, "{0:0.000} {1:0.0} {2:0.0} {3:0.0}", t - 0.3f, Mathf.Cos(g) * far, -3f + Mathf.Sin(g) * far * 1.5f, 27f + 7f * Mathf.Clamp01(p.x / 240f))); y.Add(string.Format(inv, "{0:0.000} {1:0.0}", t - 0.3f, g * Mathf.Rad2Deg * 0.6f)); }
            return new Body_().Add(0f, Rest).Add(0.02f, "h 0 -4 16 34,.07 2 8 52,.14 -2 3 53,.2 -8 12 46|b 0 160 30,.02 -240 40,.07 -270 80,.14 -120 80,.2 -30 40|l 0 14 -8 22,.14 12 -12 24|c 0 7,.07 9,.14 2,.2 4|n 0 24,.07 20,.14 -6,.2 2|w 0 0,.14 -16,.2 10|u 0 0,.07 0,.13 3,.2 0")
                .Add(0.3f, "h 0 -14 20 32,.1 -16 21 30,.6 -18 21 28|b 0 125 15,.1 140 20,.6 145 25|l 0 16 -6 28," + string.Join(",", l) + "|y 0 0," + string.Join(",", y) + ",.64 0|c 0 8,.1 10,.6 11|n 0 14,.1 18,.6 20|w 0 24,.1 30,.6 36|s 0 0,.3 -4,.6 4|R 0 -12 10 0,.1 -14 11 0|L 0 10 -9 0,.1 13 -9 0")
                .Add(Pen1, "b 0 145 25");
        }

        static Func<float, string> Says(float go, params object[] k) => t =>
        {
            if (t < 0.02f) return ""; if (t < Pen0) return "Alt: the Great Star"; if (t < go) return "Hold Fire: draw a route"; string say = "";
            for (int i = 0; i < k.Length; i++) if (k[i] is string) say = (string)k[i]; else if (t >= (float)k[i]) say = ""; else break; return say;
        };

        /// A drawn route: a smooth line through points, measured in px; drawn as far as point `last`, and from there the star's way home.
        public sealed class Ink
        {
            readonly Vector3[] at; readonly float[] px; public readonly float Len, Drawn;
            public Ink(int last, params Vector3[] k)
            {
                var way = Way(k.Select((p, i) => new Vector4(p.x, p.y, 22f, i)).ToArray()); int n = (k.Length - 1) * 40; at = new Vector3[n + 1]; px = new float[n + 1];
                for (int i = 0; i <= n; i++) { at[i] = way(i / 40f); px[i] = i == 0 ? 0f : px[i - 1] + (at[i] - at[i - 1]).magnitude; } Len = px[n]; Drawn = px[last * 40];
            }
            public Vector3 At(float x) { if (x <= 0f) return at[0]; if (x >= Len) return at[at.Length - 1]; int i = Array.BinarySearch(px, x); if (i >= 0) return at[i]; i = ~i; return Vector3.Lerp(at[i - 1], at[i], (x - px[i - 1]) / (px[i] - px[i - 1])); }
            public float Pen(float t) => Drawn * S(t, Pen0, Pen1);
            public float Px(float t, float go, float back, float home) => t < back ? Drawn * Mathf.Clamp01((t - go) / (back - go)) : Mathf.Lerp(Drawn, Len, (t - back) / (home - back));
            internal StarMock.Fly Fly(float go, float back, float home) => new StarMock.Fly { T0 = go, T1 = home, Great = true, Size = 1.45f, Turn = 26f, At = t => { var p = At(Px(t, go, back, home)); p.z += 24f * S(t, home - 0.12f, home) + 10f * (1f - S(t, go, go + 0.06f)); return p; } };
        }

        static StarMock Make(string id)
        {
            StarMock s; LightMock m; LightMock.Foe[] F;
            switch (id)
            {
                // ---- Fire: Crosscut. A fan; a star from each hand that bow out, cross in the crowd and come home; caught, and five flung out of a leap ----
                case "crosscut":
                    {
                        s = New(2.35f); m = s.M; F = m.Foes.ToArray();
                        s.Body = new Body_().Add(0f, Over).Add(0.33f, Both).Add(0.8f, "h 0 8 24 33,.2 20 20 32|l 0 8 -24 33,.2 20 -20 32|n 0 14,.2 12|c 0 8,.2 6|b 0 40 0|w 0 0").Add(1.1f, Leap, 1.3f).Add(2f, Rest).Clip;
                        for (int i = 0; i < 3; i++) Stick(s, 0.11f, Hand, F[i], V(-9f, 7f, 19f + 2f * i), m.Len);
                        for (int k = -1; k <= 1; k += 2)
                        {
                            var f = new StarMock.Fly { T0 = 0.44f, T1 = 1.1f, Size = 1.35f, At = Way(K(0.44f, 32f, 5f * k, 33f), K(0.53f, 88f, 62f * k), K(0.64f, 160f, 66f * k), K(0.75f, 214f, 18f * k), K(0.84f, 196f, -38f * k), K(0.95f, 122f, -48f * k), K(1.03f, 64f, -36f * k), K(1.1f, 24f, -22f * k, 36f)) };
                            s.Flies.Add(f); Cuts(s, f, 11f, 5f);
                        }
                        m.Hits.Add(new LightMock.Hit { T = 0.772f, At = V(214f, 0f, Z), Size = 1.3f, Dir = 0f, Stop = 0.03f, Shake = 3f });
                        float go = 1.1f + 0.11f * 1.3f; var order = new[] { 0, 3, 5, 4, 2 };
                        for (int i = 0; i < 5; i++) Stick(s, go, V(32f, 8f, 44f), F[order[i]], V(-5f, 9f, 27f), m.Len, 820f, 1f, 18f);
                        s.Held = t => t > 0.44f && t < 1.08f ? 0 : 1;
                        s.Say = t => t < 0.33f ? "1  Fan" : t < 1.1f ? "2  Cross" : t < 1.8f ? "3  Leaping Five" : "";
                        m.Fx = (a, glow) => { a.ZkCatch(t => V(24f, -20f, 36f), 1.1f, glow); a.ZkCatch(t => V(24f, 20f, 36f), 1.1f, glow); a.ZkDust(V(0f, 0f), 1.1f + 0.31f * 1.3f, 1f, glow); };
                        return s;
                    }

                // ---- Fire: Skipping Stars. One heavy star a throw that skips from enemy to enemy; the third throw is two, and they come back to the hand ----
                case "skip":
                    {
                        s = New(2.2f); m = s.M; F = m.Foes.ToArray();
                        s.Body = new Body_().Add(0f, Over).Add(0.36f, Back).Add(0.76f, Leap, 1.3f).Add(1.5f, "h 0 14 20 34,.14 22 12 34|l 0 14 -20 34,.14 20 -12 34|c 0 7|n 0 14|w 0 0").Add(1.85f, Rest).Clip;
                        Action<float, Vector3, int[], float, bool> skip = (t0, from, who, size, home) =>
                        {
                            float t = t0; Vector3 a = from;
                            for (int i = 0; i <= who.Length; i++)
                            {
                                bool last = i == who.Length; if (last && !home) { var d = (a - from).normalized; Vector3 o = a; var go = new StarMock.Fly { T0 = t, T1 = t + 0.24f, Size = size, Ink = 0.6f, At = x => o + V(d.x * 420f, d.y * 420f, 0f) * (x - t) + V(0f, 0f, 150f * (x - t)) }; float c = t; go.At = x => o + V(d.x * 420f, d.y * 420f, 150f) * (x - c); s.Flies.Add(go); break; }
                                Vector3 b = last ? V(26f, from.y * 2f, 36f) : F[who[i]].At(t) + V(0f, 0f, Z); float dur = Mathf.Max(0.05f, (b - a).magnitude / 780f), b0 = t; Vector3 p = a, q = b; float arc = i == 0 ? 0f : 10f;
                                s.Flies.Add(new StarMock.Fly { T0 = t, T1 = t + dur, Size = size, At = x => { float u = (x - b0) / dur; return Vector3.Lerp(p, q, u) + V(0f, 0f, arc * Mathf.Sin(MathX.Pi * u)); } });
                                t += dur; if (!last) { var nx = i + 1 < who.Length ? F[who[i + 1]].At(t) + V(0f, 0f, Z) : b + (b - a); float dir = Mathf.Atan2(b.y - a.y, b.x - a.x); Hit(s, t, F[who[i]], dir, 9f, 0f, i == 0 ? 1f : 0.85f, 0.022f, 2.4f); }
                                a = b;
                            }
                        };
                        skip(0.11f, Hand, new[] { 1, 0, 3, 5 }, 1.45f, false); skip(0.47f, Hand, new[] { 2, 4, 3, 0 }, 1.45f, false);
                        float two = 0.76f + 0.11f * 1.3f; skip(two, V(32f, -8f, 42f), new[] { 0, 1, 3, 5, 4 }, 1.45f, true); skip(two, V(32f, 8f, 42f), new[] { 2, 4, 5, 3, 1 }, 1.45f, true);
                        float back = s.Flies.Max(f => f.T1); s.Held = t => t > two && t < back ? 0 : 1;
                        s.Say = t => t < 0.36f ? "1  Skip" : t < 0.76f ? "2  Skip" : t < 1.7f ? "3  Double Skip" : "";
                        m.Fx = (a, glow) => { foreach (var f in s.Flies) if (f.T1 > 1.2f) a.ZkCatch(t => f.At(f.T1), f.T1, glow); a.ZkDust(V(0f, 0f), 0.76f + 0.31f * 1.3f, 1f, glow); };
                        return s;
                    }

                // ---- Fire: Buzzsaw. Stars that go on spinning in what they hit; the third in the same enemy makes all three burst out of it ----
                case "buzzsaw":
                    {
                        s = New(2.3f); m = s.M; F = m.Foes.ToArray(); var it = F[1]; const float pop = 1.16f;
                        s.Body = new Body_().Add(0f, Over).Add(0.36f, Back).Add(0.74f, Ear, 1.5f).Add(1.95f, Rest).Clip;
                        Stick(s, 0.11f, Hand, it, V(-9f, -5f, Z + 8f), pop, 760f, 1.45f, 4f, true); Stick(s, 0.47f, Hand, it, V(-7f, 7f, Z), pop, 760f, 1.45f, 4f, true); var third = Stick(s, 0.74f + 0.11f * 1.5f, V(34f, -2f, 34f), it, V(-10f, 1f, Z + 3f), pop, 900f, 1.9f, 8f, true);
                        for (float t = 0.34f; t < pop; t += 0.1f) it.Struck.Add(t);
                        Vector3 c = it.At(pop); m.Slams.Add(new LightMock.Slam { T = pop, At = V(c.x, c.y), R = 62f, Shake = 9f, Stop = 0.1f }); m.Knock(it, pop + 0.002f, V(26f, 0f), 20f, 0.5f, 0.7f);
                        m.Hits.Add(new LightMock.Hit { T = pop, At = c + V(0f, 0f, Z), Size = 1.7f, Dir = 0f, Stop = 0f, Shake = 0f });
                        foreach (var f in F) if (f != it) Stick(s, pop + 0.01f, c + V(0f, 0f, Z + 6f), f, V(-4f, 8f, 21f) - (f.Stand - c).normalized * 4f, m.Len, 560f, 1f, 16f);
                        for (int i = 0; i < 4; i++) { var d = V2.FromAngle(new[] { 1.9f, -1.9f, 2.9f, -2.75f }[i]); s.Flies.Add(new StarMock.Fly { T0 = pop + 0.01f, T1 = pop + 0.24f, Ink = 0.7f, At = x => c + V(d.X * 520f, d.Y * 520f, 0f) * (x - pop) + V(0f, 0f, Z + 6f) }); }
                        s.Say = t => t < 0.36f ? "1  Saw" : t < 0.74f ? "2  Saw" : t < pop ? "3  Hammer it in" : t < 1.9f ? "Burst" : "";
                        m.Fx = (a, glow) => a.ZkGrind(t => it.At(t) + V(-9f, 0f, Z + 3f), 0.25f, pop, 0.7f, glow);
                        return s;
                    }

                // ---- Alt, every one of them the Great Star's own rule: Alt takes it out, hold Fire and draw a route, let go and it flies the route and home ----
                // Great Star: today's rule as it is, its moves acted out anew
                case "star":
                    {
                        s = New(2.72f); m = s.M; var r = new Ink(6, V(30f, 8f), V(72f, 28f), V(125f, 33f), V(190f, 26f), V(236f, 2f), V(240f, -30f), V(205f, -48f), V(118f, -20f), V(28f, 8f));
                        const float go = 1.19f; float back = go + r.Drawn / 1150f, home = back + (r.Len - r.Drawn) / 1000f;
                        s.Body = Draw(r).Add(go - 0.31f, Discus).Add(go + 0.24f, Watch).Add(home - 0.02f, Caught).Add(2.35f, Rest).Clip;
                        var star = r.Fly(go, back, home); s.Flies.Add(star); Cuts(s, star, 26f, 15f, 1.2f, 0.026f, 3.2f, 13f, 0.14f);
                        s.Held = t => t < 0.04f || t > 2.4f ? 1 : t < go || t >= home ? 2 : 0; s.Say = Says(go, "Let go: it flies your route", back, "And home, cutting again", home);
                        m.Floor = a => a.ZkRoute(r, go, x => r.Px(x, go, back, home), false); m.Fx = (a, glow) => a.ZkCatch(t => V(28f, 8f, 46f), home, glow);
                        return s;
                    }

                // Ink Cut: the route stays on the floor when the star has gone by; caught, a sign of the hand, and the line itself cuts everyone on it
                case "ink":
                    {
                        s = New(3.05f); s.Back = 0.6f; m = s.M; var r = new Ink(6, V(30f, 8f), V(72f, 28f), V(125f, 33f), V(190f, 26f), V(236f, 2f), V(240f, -30f), V(205f, -48f), V(118f, -20f), V(28f, 8f));
                        const float go = 1.19f; float back = go + r.Drawn / 1150f, home = back + (r.Len - r.Drawn) / 1000f, lit = home + 0.3f;
                        s.Body = Draw(r).Add(go - 0.31f, Discus).Add(go + 0.24f, Watch).Add(home - 0.02f, Caught)
                            .Add(lit - 0.14f, "h 0 -12 24 26,.1 -14 24 24,.14 -15 24 22,.5 -14 23 23|b 0 150 0|l 0 10 -4 44,.1 11 -2 47,.14 24 -4 30,.2 25 -4 28,.5 22 -6 28|c 0 8,.1 4,.14 12,.5 11|n 0 16,.1 2,.14 30,.5 24|w 0 20,.1 10,.14 46,.5 40|s 0 0|R 0 -13 9 0|L 0 12 -8 0,.1 10 -7 4,.14 15 -8 0,.5 15 -8 0").Add(2.62f, Rest).Clip;
                        var star = r.Fly(go, back, home); s.Flies.Add(star); Cuts(s, star, 26f, 6f, 1f, 0.016f, 2.2f, 0f, 0.14f);
                        foreach (var e in m.Foes) { float best = 1e9f, at = 0f; for (float x = 0f; x < r.Drawn; x += 4f) { var w = r.At(x); float d = V(w.x - e.At(lit).x, w.y - e.At(lit).y).magnitude; if (d < best) { best = d; at = x; } } if (best < 44f) { float t = lit + at / 2600f; var w = r.At(at); var q = e.At(t); Hit(s, t, e, Mathf.Atan2(q.y - w.y, q.x - w.x), 16f, 30f, 1.3f, 0.022f, 3.4f, 0.3f); } }
                        s.Held = t => t < 0.04f || t > 2.66f ? 1 : t < go || t >= home ? 2 : 0; s.Say = Says(go, "Let go: it flies your route", back, "Home; the ink stays", home, lit, "The line itself cuts");
                        m.Floor = a => a.ZkRoute(r, go, x => r.Px(x, go, back, home), true, lit); m.Fx = (a, glow) => { a.ZkCatch(t => V(28f, 8f, 46f), home, glow); a.ZkInkCut(r, lit, glow); };
                        return s;
                    }

                // Whirlpool: it stops where the route ends and grinds there, drawing them in, and flies home
                case "pool":
                    {
                        s = New(3.5f); s.Back = 0.8f; m = s.M; F = m.Foes.ToArray(); var r = new Ink(6, V(30f, 8f), V(74f, 42f), V(135f, 58f), V(206f, 44f), V(246f, 2f), V(214f, -36f), V(170f, 0f), V(100f, 6f), V(28f, 8f));
                        const float go = 1.19f; float there = go + r.Drawn / 1150f, off = there + 0.8f, home = off + 0.2f; Vector3 c = r.At(r.Drawn); c.z = 0f;
                        s.Body = Draw(r).Add(go - 0.31f, Discus).Add(go + 0.24f, Watch).Add(go + 0.62f, "h 0 20 6 34,.5 22 8 34|b 0 30 20|l 0 -8 -18 26|c 0 7|n 0 16|w 0 -14").Add(home - 0.02f, Caught).Add(3.12f, Rest).Clip;
                        foreach (var f in F)
                        {
                            Vector3 st = f.Stand, d = st - c; float g0 = Mathf.Atan2(d.y, d.x), r0 = d.magnitude; var fl = f;
                            f.Way = Path(s.M.Len, t => { float u = S(t, there, there + 0.45f), b = (t - off) / 0.34f, g = g0 + 2.2f * Mathf.Clamp01((t - there) / (off - there)) * u, q = Mathf.Lerp(r0, 31f, u), z = 0f; if (b > 0f) { float o = Mathf.Clamp01(b); q += 34f * (1f - (1f - o) * (1f - o)); z = 15f * Mathf.Sin(MathX.Pi * o); } else if (u > 0.5f) q += 2.5f * Mathf.Sin(t * 55f + g0); return V(c.x + Mathf.Cos(g) * q, c.y + Mathf.Sin(g) * q, z); });
                            f.StunFrom = off + 0.3f; f.StunTo = off + 0.7f;
                        }
                        foreach (var f in F) for (float t = go; t < there; t += 1f / 240f) { var w = r.At(r.Px(t, go, there, home)); if (V(w.x - f.Stand.x, w.y - f.Stand.y).magnitude < 35f) { f.Struck.Add(t); m.Hits.Add(new LightMock.Hit { T = t, At = f.Stand + V(0f, 0f, Z), Dir = Mathf.Atan2(f.Stand.y - w.y, f.Stand.x - w.x), Size = 1f, Stop = 0.014f, Shake = 2.2f }); break; } }
                        int j = 0; for (float t = there + 0.06f; t < off; t += 0.055f, j++) { var f = F[j * 5 % 6]; if (t < there + 0.3f && V(f.At(t).x - c.x, f.At(t).y - c.y).magnitude > 52f) continue; f.Struck.Add(t); var p = f.At(t); float g = Mathf.Atan2(p.y - c.y, p.x - c.x); m.Hits.Add(new LightMock.Hit { T = t, At = V(Mathf.Lerp(c.x, p.x, 0.7f), Mathf.Lerp(c.y, p.y, 0.7f), Z), Dir = g + 1.5f, Size = 0.7f, Stop = 0f, Shake = 1.8f }); }
                        foreach (var f in F) { f.Struck.Add(off); var p = f.At(off); m.Hits.Add(new LightMock.Hit { T = off, At = p + V(0f, 0f, Z), Dir = Mathf.Atan2(p.y - c.y, p.x - c.x), Size = 1f, Stop = f == F[0] ? 0.08f : 0f, Shake = f == F[0] ? 7f : 0f }); }
                        s.Flies.Add(new StarMock.Fly { T0 = go, T1 = home, Great = true, Size = 1.45f, Turn = 30f, At = t => t < there ? r.At(r.Px(t, go, there, home)) : t < off ? c + V(1.2f * Mathf.Sin(t * 90f), 1.2f * Mathf.Cos(t * 80f), 22f) : Vector3.Lerp(c + V(0f, 0f, 22f), V(28f, 8f, 46f), (t - off) / (home - off)) });
                        s.Held = t => t < 0.04f || t > 3.16f ? 1 : t < go || t >= home ? 2 : 0; s.Say = Says(go, "Let go: it flies your route", there, "Grinds where it ends", off, home, "Home");
                        m.Floor = a => { a.ZkRoute(r, go, x => r.Px(x, go, there, home), false); a.ZkScar(c, there, off, 60f); }; m.Fx = (a, glow) => { a.ZkGrind(t => c + V(0f, 0f, 20f), there, off, 2f, glow); a.ZkDraw(c, there, off - 0.1f, 118f, glow); a.ZkCatch(t => V(28f, 8f, 46f), home, glow); };
                        return s;
                    }

                // Ride the Route: let go and jump on; it carries you along the route you drew, and home
                case "ride":
                    {
                        s = New(3.25f); m = s.M; F = m.Foes.ToArray(); var r = new Ink(6, V(24f, 4f), V(72f, 24f), V(125f, 30f), V(190f, 24f), V(236f, 2f), V(240f, -30f), V(205f, -48f), V(118f, -26f), V(20f, -8f), V(-8f, -4f));
                        const float go = 1.15f, on = go + 0.12f; float end = go + r.Len / 470f, off = end - 0.1f;
                        Func<float, Vector3> way = t => r.At(r.Len * Mathf.Clamp01((t - go) / (end - go)));
                        Func<float, float> head = t => { var d = way(t + 0.01f) - way(t - 0.01f); return Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg; };
                        m.Base = t => { if (t <= go) return V(0f, 0f); if (t < on + 0.06f) { float u = S(t, go, on + 0.06f); var p = way(t); return V(p.x * u, p.y * u); } if (t < off) return V(way(t).x, way(t).y); var q = way(off); float w = S(t, off, off + 0.34f); return V(q.x * (1f - w), q.y * (1f - w)); };
                        var yaw = new List<string>(); float prev = 0f; var inv = System.Globalization.CultureInfo.InvariantCulture;
                        for (float t = on; t <= off + 0.001f; t += 0.05f) { float h = head(t); while (h - prev > 180f) h -= 360f; while (h - prev < -180f) h += 360f; prev = h; yaw.Add((t - on).ToString("0.000", inv) + " " + h.ToString("0.0", inv)); }
                        yaw.Add((off - on + 0.32f).ToString("0.000", inv) + " " + (Mathf.Round((prev - 360f) / 360f) * 360f).ToString(inv));
                        string lifts = "u 0 15,.06 13," + (off - on).ToString("0.000", inv) + " 13," + (off - on + 0.13f).ToString("0.000", inv) + " 34," + (off - on + 0.34f).ToString("0.000", inv) + " 0";
                        s.Body = Draw(r).Add(go - 0.28f, "h 0 -10 20 28,.12 -16 20 18,.24 14 18 9,.28 24 8 8|b 0 130 0,.24 30 0,.28 0 0|l 0 14 -6 28,.24 -6 -18 30|c 0 8,.12 11,.28 13|n 0 20,.12 26,.28 48|w 0 30,.12 48,.28 -28|R 0 -12 9 0,.28 -14 9 0|L 0 12 -8 0,.28 15 -8 0|u 0 0,.28 0|y 0 0,.28 0")
                            .Add(on, "h 0 -4 24 36,.2 -12 22 34,.6 -6 25 38,.9 -13 22 33|b 0 120 20|l 0 12 -18 34,.2 18 -12 30,.6 12 -20 36,.9 18 -12 30|c 0 3,.1 9,.6 7,.9 9|n 0 4,.2 16,.6 8,.9 16|w 0 50,.9 50|R 0 -10 4 0,.9 -10 4 0|L 0 11 -3 0,.9 11 -3 0|s 0 0,.35 -12,.6 -14,.8 0|" + lifts + "|y " + string.Join(",", yaw))
                            .Add(off + 0.05f, "h 0 6 20 48,.14 14 14 50,.3 -10 16 30|l 0 6 -18 44,.3 15 -9 10|c 0 2,.12 6,.3 12|n 0 0,.12 20,.3 42|w 0 10|R 0 -4 6 5,.12 4 5 9,.28 -11 8 0|L 0 5 -6 7,.12 7 -5 10,.28 9 -8 0").Add(off + 0.55f, Rest).Clip;
                        s.Flies.Add(new StarMock.Fly { T0 = go, T1 = end, Great = true, Size = 1.5f, Turn = 26f, At = t => { var p = way(t); return V(p.x, p.y - 8f, 5f + (t > off ? 180f * (t - off) : 0f)); } });  // (a little behind it, so it stands on top)
                        foreach (var e in F) { float l = -9f; for (float t = go; t < off; t += 1f / 240f) { Vector3 p = way(t), q = e.At(t), d = way(t + 0.005f) - p; if (t - l > 0.3f && V(p.x - q.x, p.y - q.y).magnitude < 32f) { float side = d.x * (q.y - p.y) - d.y * (q.x - p.x) >= 0f ? 1f : -1f, dir = Mathf.Atan2(d.y, d.x) + side * 1.05f; Hit(s, t, e, dir, 26f, 17f, 1.1f, 0.028f, 3.6f, 0.3f); l = t; } } }
                        s.Held = t => t < 0.04f ? 1 : t < go ? 2 : t > off + 0.15f ? 1 : 0; float turn = go + (end - go) * r.Drawn / r.Len; s.Say = Says(go, "Let go and jump on: it takes your route", turn, "And home", off);
                        m.Floor = a => { a.ZkRoute(r, go, x => r.Len * Mathf.Clamp01((x - go) / (end - go)), false); a.ZkFurrow(way, go, off); }; m.Fx = (a, glow) => { a.ZkGrind(t => way(t) + V(0f, 0f, 7f), go + 0.05f, off, 1.1f, glow); a.ZkDust(V(0f, 0f), off + 0.34f, 1f, glow); };
                        return s;
                    }
            }
            throw new Exception("no such move: " + id);
        }
    }

    public partial class ArenaApp
    {
        public static StarMock ZkNow;
        static readonly Rgba ZkInk = new Rgba(0.66f, 0.58f, 1f), ZkPale = new Rgba(0.93f, 0.93f, 1f), ZkDeep = new Rgba(0.4f, 0.3f, 0.86f), ZkSpark = new Rgba(1f, 0.82f, 0.5f);

        /// NinjaMoves.cs, its body: the clip of the move playing now.
        static bool ZkBody(Player p, NjBody b, float now)
        {
            if (ZkNow == null || p.Weapon.Id != WeaponId.Shuriken) return false;
            b.Kind = 1; b.Alt = false; b.Clip = ZkNow.Body; b.At = now - LkT; b.Set = now - 9f; b.Threw = b.Took = -9f; return true;
        }

        /// HeldWeaponsBlender.cs: what its right hand holds.
        bool ZkHand(Player p, float t)
        {
            if (ZkNow == null) return false;
            int h = ZkNow.Held(LkT); if (h == 0) WpNothing(); else if (h == 1) WpPut("Shuriken", 6f, 0f, 1f, t * 4f, 0.65f); else WpPut("GreatStar", 14f, 0f, 2f, t * 1.6f, 0.95f);
            return true;
        }

        void ZkFx(bool glow)
        {
            if (ZkNow == null) return; var m = ZkNow.M;
            foreach (var f in ZkNow.Flies) ZkFly(f, glow);
            m.Fx(this, glow);
            foreach (var s in m.Slams) { float a = LkAge(s.T); if (a < 0f || a > 0.8f) continue; V2 c = Lk2(LkAt(s.At)); EfBegin(c, 6f); ZkSlam(c, s.R, a, (int)(s.T * 811f), glow); EfEnd(); }
            foreach (var h in m.Hits)
            {
                float a = LkAge(h.T); if (a < 0f || a > 0.6f) continue;
                Vector3 at = LkAt(h.At); oaCol = ZkInk; EfBegin(new V2(at.x, at.y), at.z); OaHit(at, h.Dir, h.Size, a, (int)(h.T * 977f + h.At.y), glow); EfEnd();
            }
        }

        void ZkFloor() { if (ZkNow != null) ZkNow.M.Floor(this); }

        /// A star: thrown, its stroke of ink behind it; or in what it hit.
        void ZkFly(StarMock.Fly f, bool glow)
        {
            bool fly = LkT >= f.T0 && LkT < f.T1, stuck = !fly && f.In != null && LkT >= f.T1 && LkT < f.Until; if (!fly && !stuck) return;
            Vector3 w = LkAt(fly ? f.At(LkT) : ZkNow.At(f.In, LkT) + f.Off); V2 c = Lk2(w); string part = f.Great ? "GreatStar" : "Shuriken"; float px = f.Size;
            if (!glow)
            {
                float age = stuck ? LkAge(f.T1) : 0f, shake = stuck && !f.Saw ? 0.5f * Mathf.Exp(-age * 14f) * Mathf.Sin(age * 90f) : 0f, spin = fly || f.Saw ? LkReal * f.Turn + f.T0 * 40f : 0f;
                wpHot = f.Great ? ZkInk.WithAlpha(0.3f) : ZkPale.WithAlpha(stuck ? 0f : 0.25f);
                if (stuck && !f.Saw) WpLoose(part, c, 0f, w.z, 1f, px, 0f, 0.75f + 0.05f * f.Off.y + shake, null, -1.57f + 0.04f * f.Off.y, ZkInk);  // (one blade in, its face to you)
                else WpLoose(part, c, 0f, w.z, 1f, px, 0f, 0f, null, spin, ZkInk);
                wpHot = default(Rgba);
            }
            if (!fly) return;
            float wide = (f.Great ? 8f : 7f) * f.Size; EfBegin(c, w.z); int n = f.Great ? 12 : 9; Vector3 was = w;
            if (f.Great)
                for (int b = 0; b < 4; b++)
                {
                    Func<float, Vector3> tip = back => { Vector3 o = LkAt(f.At(Mathf.Max(f.T0, LkT - back))); float g = (LkReal - back) * f.Turn + f.T0 * 40f + b * MathX.Pi / 2f, R = 18.5f * f.Size; return o + new Vector3(Mathf.Cos(g) * R, Mathf.Sin(g) * R, 0f); };
                    Vector3 p = tip(0f);
                    for (int i = 1; i <= 9; i++) { Vector3 q = tip(0.0055f * i); float k = 1f - (i - 1f) / 9f, k2 = 1f - i / 9f; EfBar(p, q, (glow ? 9f : 4.5f) * k, (glow ? 9f : 4.5f) * k2, (glow ? ZkInk : ZkPale).WithAlpha((glow ? 0.28f : 0.7f) * k), ZkInk.WithAlpha((glow ? 0.28f : 0.7f) * k2)); p = q; }
                }
            for (int i = 1; i <= n; i++)
            {
                float t = LkT - (f.Great ? 0.013f : 0.011f) * i; if (t < f.T0) break; Vector3 q = LkAt(f.At(t)); float k = 1f - (i - 1f) / n, k2 = 1f - (float)i / n;
                if (glow) EfBar(was, q, wide * 1.5f * k, wide * 1.5f * k2, ZkInk.WithAlpha(0.3f * k * f.Ink), ZkInk.WithAlpha(0.3f * k2 * f.Ink));
                else { EfBar(was, q, wide * k, wide * k2, ZkDeep.WithAlpha(0.55f * k * f.Ink), ZkDeep.WithAlpha(0.55f * k2 * f.Ink)); EfBar(was, q, wide * 0.32f * k, wide * 0.32f * k2, ZkPale.WithAlpha(0.85f * k * f.Ink), ZkPale.WithAlpha(0.85f * k2 * f.Ink)); }
                was = q;
            }
            if (glow) EfPuff(c, w.z, (f.Great ? 30f : 9f) * f.Size, ZkInk.WithAlpha(0.4f * f.Ink));
            EfEnd();
        }

        /// Steel on the floor or in flesh: a wave of ink, dust, shards of light.
        void ZkSlam(V2 c, float r, float a, int seed, bool glow)
        {
            float u = Mathf.Clamp01(a / 0.3f), grow = KnUp(u), fade = 1f - u;
            if (glow) { if (u < 1f) { EfPuff(c, 20f, r * (0.5f + 0.5f * grow), ZkInk.WithAlpha(0.6f * fade * fade)); EfWave(c, r * grow, 18f * fade + 3f, ZkInk.WithAlpha(0.4f * fade)); } return; }
            if (u < 1f) { EfWave(c, r * 1.03f * grow, 20f * fade + 4f, ZkInk.WithAlpha(0.8f * fade)); EfWave(c, r * grow, 9f * fade + 2f, Rgba.White.WithAlpha(0.9f * fade)); if (a < 0.08f) EfPuff(c, 24f, r * 0.45f * (1f - a / 0.1f), Rgba.White.WithAlpha(0.9f)); }
            for (int i = 0; i < 12; i++) { float g = i * MathX.Tau / 12f + 0.4f * EfNoise(seed + i * 5), v = Mathf.Clamp01(a / (0.55f + 0.2f * EfNoise(seed + i))); if (v < 1f) EfPuff(c + V2.FromAngle(g) * (r * (0.3f + 0.7f * KnUp(v))), 4f + 14f * v, 6f + 9f * v, LkDust.WithAlpha(0.28f * (1f - v))); }
            for (int i = 0; i < 14 && u < 1f; i++) { float g = i * MathX.Tau / 14f + 0.3f * EfNoise(seed + i * 7), l0 = r * (0.3f + 0.7f * grow), l1 = l0 + 24f * fade; V2 d = V2.FromAngle(g); float z = 24f + 10f * EfNoise(seed + i * 3); EfBar(new Vector3(c.X + d.X * l0, c.Y + d.Y * l0, z), new Vector3(c.X + d.X * l1, c.Y + d.Y * l1, z), 3.4f * fade, 0.3f, ZkPale.WithAlpha(fade), ZkInk.WithAlpha(0f)); }
        }

        /// A star home in the hand: a ring and a glint.
        public void ZkCatch(Func<float, Vector3> at, float t, bool glow)
        {
            float a = LkAge(t); if (a < 0f || a > 0.22f) return; float u = a / 0.22f; Vector3 w = LkAt(ZkNow.M.Base(LkT) + at(t)); V2 c = Lk2(w); EfBegin(c, w.z);
            if (glow) EfPuff(c, w.z, 20f * (1f - u), ZkInk.WithAlpha(0.6f * (1f - u)));
            else for (int i = 0; i < 4; i++) { float g = i * MathX.Pi / 2f + 0.5f, l = (i % 2 == 0 ? 20f : 12f) * Mathf.Sin(MathX.Pi * Mathf.Min(1f, u + 0.25f)); EfBar(w, w + new Vector3(Mathf.Cos(g) * l, 0f, Mathf.Sin(g) * l), 3f * (1f - u), 0.3f, Rgba.White.WithAlpha(1f - u), ZkInk.WithAlpha(0f)); }
            EfEnd();
        }

        /// Dust where it lands.
        public void ZkDust(Vector3 px, float t, float k, bool glow)
        {
            float a = LkAge(t); if (glow || a < 0f || a > 0.5f) return; V2 c = Lk2(LkAt(px)); EfBegin(c, 5f);
            for (int i = 0; i < 9; i++) { float g = i * MathX.Tau / 9f, v = a / (0.35f + 0.1f * EfNoise(i)); if (v < 1f) EfPuff(c + V2.FromAngle(g) * ((8f + 22f * KnUp(v)) * k), 3f + 7f * v, (4f + 7f * v) * k, LkDust.WithAlpha(0.3f * (1f - v))); }
            EfEnd();
        }

        /// Sparks thrown off a star that grinds.
        public void ZkGrind(Func<float, Vector3> at, float from, float to, float k, bool glow)
        {
            if (LkT < from || LkT > to + 0.3f) return; Vector3 w = LkAt(at(Mathf.Min(LkT, to))); V2 c = Lk2(w); EfBegin(c, w.z);
            if (glow) { if (LkT < to) EfPuff(c, w.z, (12f + 3f * Mathf.Sin(LkReal * 70f)) * k, ZkSpark.WithAlpha(0.35f)); EfEnd(); return; }
            int n = (int)(14 * k);
            for (int i = 0; i < n; i++)
            {
                float life = 0.26f, born = Mathf.Floor((LkT - from) / life - i / (float)n) * life + i * life / n + from, a = LkT - born; if (born < from || born > to || a < 0f || a > life) continue; int seed = i * 31 + (int)(born * 1000f);
                Vector3 o = LkAt(at(born)); float g = born * 40f + i * 2.4f, sp = (110f + 90f * Mathf.Abs(EfNoise(seed))) * (0.6f + 0.4f * k), vz = 50f + 60f * EfNoise(seed + 3), z = o.z + vz * a - 420f * a * a, r0 = (k > 1f ? 20f : 6f); if (z < 1f) continue;
                V2 d = V2.FromAngle(g), e = d.Orthogonal(), q = Lk2(o) + d * r0 + (d * 0.5f + e * 0.86f) * (sp * a); float back = 0.045f * sp; V2 dir = (d * 0.5f + e * 0.86f); float v = a / life;
                EfBar(new Vector3(q.X, q.Y, z), new Vector3(q.X - dir.X * back, q.Y - dir.Y * back, Mathf.Max(0.5f, z - (vz - 840f * a) * 0.03f)), 2.2f * (1f - v), 0.3f, Rgba.White.Mix(ZkSpark, v).WithAlpha(1f), ZkSpark.WithAlpha(0f));
            }
            EfEnd();
        }

        /// What the Great Star has ground into the floor.
        public void ZkScar(Vector3 px, float from, float to, float r)
        {
            float k = Mathf.Clamp01((LkT - from) / 0.2f) * (1f - Mathf.Clamp01((LkT - to - 0.25f) / 0.5f)); if (k <= 0.01f) return; V2 c = Lk2(LkAt(px));
            Circle(c, r * 0.55f, new Rgba(0.03f, 0.03f, 0.06f, 0.5f * k), 28);
            for (int i = 0; i < 10; i++) { float g = i * MathX.Tau / 10f + 0.2f * EfNoise(i); V2 was = c + V2.FromAngle(g) * (r * 0.35f); for (int j = 1; j <= 4; j++) { V2 n = c + V2.FromAngle(g + 0.3f * j) * (r * (0.35f + 0.16f * j)); Line(was, n, 3f * (1f - j / 5f), new Rgba(0.03f, 0.03f, 0.06f, 0.7f * k)); if (LkT < to) Line(was, n, 1.4f * (1f - j / 5f), ZkInk.WithAlpha(0.7f * k)); was = n; } }
        }

        /// The air drawn in round it.
        public void ZkDraw(Vector3 px, float from, float to, float r, bool glow)
        {
            float k = Mathf.Clamp01((LkT - from) / 0.12f) * (1f - Mathf.Clamp01((LkT - to) / 0.1f)); if (k <= 0.02f) return; V2 c = Lk2(LkAt(px)); EfBegin(c, 12f);
            for (int i = 0; i < 14; i++)
            {
                float v = Mathf.Repeat((LkT - from) * 1.9f + i * 0.383f, 1f), g = i * 2.4f + v * 2.2f, rr = Mathf.Lerp(r, 30f, v * v * 0.4f + v * 0.6f), g2 = g - 0.3f, r2 = rr + 13f, z = 8f + 20f * v, al = Mathf.Sin(MathX.Pi * v) * k; V2 a = c + V2.FromAngle(g) * rr, b = c + V2.FromAngle(g2) * r2;
                EfBar(new Vector3(a.X, a.Y, z), new Vector3(b.X, b.Y, z - 3f), (glow ? 7f : 2.8f), 0.3f, (glow ? ZkInk : ZkPale).WithAlpha((glow ? 0.22f : 0.7f) * al), ZkInk.WithAlpha(0f));
            }
            if (!glow) EfWave(c, r, 5f, ZkInk.WithAlpha(0.35f * k), 48); EfEnd();
        }

        /// The furrow behind the ridden star.
        public void ZkFurrow(Func<float, Vector3> way, float from, float to)
        {
            V2 was = V2.Zero; bool any = false;
            for (float t = from + 0.1f; t < Mathf.Min(LkT, to); t += 0.025f)
            {
                V2 p = Lk2(LkAt(way(t))); float k = 1f - Mathf.Clamp01((LkT - t) / 0.8f); if (k > 0f && any) { Line(was, p, 15f * k, new Rgba(0.04f, 0.03f, 0.08f, 0.42f * k)); Line(was, p, 4f * k, ZkInk.WithAlpha(0.75f * k * k)); } was = p; any = true;
            }
        }

        /// The route on the floor, as the game draws it (GreatStarLook.cs): ink, creeping dashes, a ring at its end and the ink left; the star takes it up as it goes, or it stays (`keep`) until it cuts.
        public void ZkRoute(StarMocks.Ink r, float go, Func<float, float> star, bool keep, float lit = 99f)
        {
            float to = LkT < go ? r.Pen(LkT) : r.Drawn, from = LkT < go || keep ? 0f : star(LkT), out_ = Mathf.Clamp01(1f - (LkT - lit) / 0.25f), dim = keep && LkT > go ? 0.75f + 0.25f * Mathf.Sin(LkT * 14f) : 1f; if (to < 2f || from >= to || out_ <= 0f) return;
            Func<float, V2> at = x => Lk2(LkAt(r.At(x))); V2 was = at(from);
            for (float x = from; x < to; ) { x = Mathf.Min(to, x + 7f); V2 q = at(x); Line(was, q, 15f, ZkInk.WithAlpha(0.24f * out_ * dim)); was = q; }
            float creep = Mathf.Repeat(LkReal * 60f, 18f);
            for (float x = creep - 18f; x < to; x += 18f) { float a = Mathf.Max(from, x), b = Mathf.Min(to, x + 8f); if (b > a) Line(at(a), at(b), 3.2f, ZkInk.WithAlpha(0.95f * out_ * dim)); }
            V2 end = at(to); Arc(end, 9f + 2f * Mathf.Sin(LkReal * 10f), 2f, ZkInk.WithAlpha(0.9f * out_), 16); if (LkT >= go) return;
            V2 bar = end + new V2(14f, -18f); float left = 1f - to / Game.GreatStarInkMax; Line(bar, bar + new V2(60f, 0f), 4f, new Rgba(0.05f, 0.04f, 0.1f, 0.75f)); Line(bar, bar + new V2(60f * left, 0f), 2.5f, ZkInk);
        }

        /// The ink itself cutting: blades of it up out of the line, from one end to the other.
        public void ZkInkCut(StarMocks.Ink r, float t, bool glow)
        {
            if (LkT < t) return;
            for (float x = 4f; x < r.Drawn; x += 9f)
            {
                float a = LkT - t - x / 2600f, u = a / 0.34f; if (u < 0f || u > 1f) continue; Vector3 w = LkAt(r.At(x)), n = LkAt(r.At(x + 5f)) - w; V2 c = Lk2(w), d = new V2(n.x, n.y).Normalized(); int seed = (int)x;
                float up = KnUp(Mathf.Min(1f, u * 2.4f)), fade = 1f - u * u, tall = (34f + 22f * EfNoise(seed)) * up, lean = 7f * EfNoise(seed + 5); EfBegin(c, 8f);
                if (glow) { EfPuff(c, 14f, 20f * fade, ZkInk.WithAlpha(0.3f * fade)); EfEnd(); continue; }
                Vector3 foot = new Vector3(c.X, c.Y, 1f + 30f * u * u), tip = new Vector3(c.X + d.X * (12f + lean), c.Y + d.Y * (12f + lean), foot.z + tall);
                EfBar(foot, tip, 8f * fade, 0.3f, ZkDeep.WithAlpha(0.8f * fade), ZkInk.WithAlpha(0.3f * fade)); EfBar(foot, tip, 3.2f * fade, 0.3f, Rgba.White.WithAlpha(fade), ZkPale.WithAlpha(0.5f * fade));
                EfBar(new Vector3(c.X - d.X * 6f, c.Y - d.Y * 6f, 2f), new Vector3(c.X + d.X * 6f, c.Y + d.Y * 6f, 2f), 7f * fade, 7f * fade, ZkPale.WithAlpha(0.9f * fade), ZkPale.WithAlpha(0.9f * fade)); EfEnd();
            }
        }
    }
}
