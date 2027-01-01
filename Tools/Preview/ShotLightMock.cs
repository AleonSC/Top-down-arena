using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// LIGHTCLIP=<id>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d; lightmock.sh runs it, 3 players): a move of the Lightbringer's rework acted out by the real figure, sword, allies and
// enemies in the real arena (LightMock below); `today` and `today-alt` are the ones in the game, played by the game (Daybreak and Blinding Dawn, built from these picks). A mockup: nothing else is played by the game's rules, no damage
// or healing is dealt; Docs/LightbringerRework.md says what each is. lightmock.sh compiles copies of a few of the game's files that ask this one first, so the game has nothing of it.
static partial class Shot {
  static readonly Kit[] LkKits = { Kit.Soldier, Kit.Soldier };
  static readonly Role[] LkRoles = { Role.Dps, Role.Dps };

  static bool LightClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("LIGHTCLIP"); if (env == null) return false;
    var inv = System.Globalization.CultureInfo.InvariantCulture; Func<string, string, string> var_ = (k, no) => Environment.GetEnvironmentVariable(k) ?? no;
    var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1; NetPeer.PeerTimeout = 1e9;  // (drawing is slower than real time: the quiet allies would be dropped)
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    var g = host.Game; g.Bot = false; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    bool today = q[0].StartsWith("today"), alt = q[0] == "today-alt";
    var m = today ? null : LbMocks.Has(q[0]) ? LbMocks.Of(q[0]) : LightMocks.Of(q[0]); V2 home = new V2(620f, 520f);
    me.Kit = Kit.Knight; me.Role = Role.Healer; foreach (var pl in g.Players.Values) pl.Stats = new Stats(); me.Def = Defs.Get(Role.Healer); me.Weapon = Defs.WeaponOf(WeaponId.Lightbringer); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f; me.Light = 0; me.Combo = 0;
    foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    var allies = g.Players.Values.Where(p => p != me).OrderBy(p => p.Id).Take(2).ToList();
    for (int i = 0; i < allies.Count; i++) {
      var a = allies[i]; a.Kit = LkKits[i]; a.Role = today ? Role.Tank : LkRoles[i];  // (blue in the game's own clips, so they don't read as enemies)
      a.Def = Defs.Get(a.Role); a.Weapon = Defs.Weapon(a.Role, a.Kit, 0); a.MaxHp = 200f; a.Hp = 200f; a.Aim = 0f;
      foreach (var sl in a.Slots) sl.Id = AbilityId.None;
    }
    var spots = today ? (alt ? new[] { new V2(40f, -108f), new V2(-92f, 66f) } : new[] { new V2(92f, -66f), new V2(92f, 66f) }) : null;
    var hp0 = today ? (alt ? new[] { 0.4f, 0.55f } : new[] { 0.35f, 0.55f }) : null;
    var foes = new List<Enemy>(); Func<EnemyType, V2, Enemy> put = (type, at) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; return e; };
    if (today) foreach (var at in alt ? new[] { new V2(92f, -12f), new V2(150f, -26f), new V2(204f, -30f), new V2(80f, 48f) } : new[] { new V2(60f, -20f), new V2(66f, 14f), new V2(112f, -28f), new V2(122f, 6f), new V2(116f, 34f) }) foes.Add(put(EnemyType.Grunt, home + at));
    else foreach (var f in m.Foes) foes.Add(put(f.Type, home + LightMocks.XY(f.At(0f))));
    var far = put(EnemyType.Brute, new V2(1500f, 80f));
    float zoom = float.Parse(var_("LKZOOM", today ? (alt ? "3.2" : "3.4") : m.Zoom.ToString(inv)), inv); V2 look = today ? (alt ? new V2(20f, -44f) : new V2(84f, -16f)) : m.Look;
    int len = q.Length > 3 ? int.Parse(q[3]) : today ? (alt ? 132 : 150) : Mathf.RoundToInt((m.To > 0f ? m.Real(m.To) : m.RealLen) * 60f), from = q.Length > 2 ? int.Parse(q[2]) : today ? 0 : Mathf.RoundToInt(m.Real(m.From) * 60f), n = 0;
    var steps = new List<string>(); var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(1275f, 5f, 0f); set("aimLine", false);
    var rattle = typeof(ArenaApp).GetMethod("Rattle", f2); float was = -1f;
    var blind = typeof(Game).GetMethod("HostBlindingDawn", inst);
    ArenaApp.LkHome = home; ArenaApp.LkNow = m;
    for (int i = -30; i < len; i++) {
      float real = Mathf.Max(0f, i / 60f), t = today ? real : m.Script(real); ArenaApp.LkT = t; ArenaApp.LkReal = real;
      g.State = MatchState.Fighting; me.Hp = me.MaxHp; me.InvulnT = 9f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); if (!today) { me.FireCd = 1f; g.Bullets.Clear(); g.Effects.Clear(); }
      foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
      bool fire = today && !alt && i >= 12;
      HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(240f, 0f), Fire = fire };
      me.Pos = me.Disp = home + (today ? V2.Zero : LightMocks.XY(m.Base(t)));
      for (int k = 0; k < allies.Count; k++) {
        var a = allies[k];
        if (today) { a.Pos = a.Disp = home + spots[k]; if (i == -30) a.Hp = a.MaxHp * hp0[k]; a.FireCd = 9f; }
        else {
          var w = m.Allies[k]; a.Pos = a.Disp = home + LightMocks.XY(w.At(t)); a.Hp = a.MaxHp * w.Health(t); a.FireCd = 9f;
          a.Downed = t < w.DownUntil; a.Revive = a.Downed ? Mathf.Clamp01((t - w.ReviveFrom) / Mathf.Max(0.05f, w.DownUntil - w.ReviveFrom)) : 0f;
        }
        a.InvulnT = 0f;
      }
      if (alt && i == 18) { me.BlindCd = 0f; blind.Invoke(g, new object[] { me }); }
      if (!today) {
        me.InvulnT = 9f; foreach (var e in foes) e.Pos = e.Disp = new V2(1500f, 860f);  // (out of its way while the game plays its frame)
        // the shake through ClipFeel.cs, by the numbers the game would use (the hit-stop is Script's)
        if (i > 0) { foreach (var v in m.Hits) if (m.Real(v.T) > was && m.Real(v.T) <= real && v.Shake > 0f) rattle.Invoke(app, new object[] { v.Shake, 0.22f }); foreach (var v in m.Slams) if (m.Real(v.T) > was && m.Real(v.T) <= real && v.Shake > 0f) rattle.Invoke(app, new object[] { v.Shake, 0.22f }); was = real; }
      } else foreach (var e in foes) { e.FireT = 99f; e.Hp = e.MaxHp; }
      Step(host); me.InvulnT = 0f; me.Flash = 0f; me.Aim = 0f; far.Pos = far.Disp = new V2(1500f, 80f); far.FireT = 99f;
      for (int k = 0; k < allies.Count; k++) { var a = allies[k]; a.Aim = 0f; a.Flash = 0f; a.Disp = a.Pos = home + (today ? spots[k] : LightMocks.XY(m.Allies[k].At(t))); }
      if (today) { foreach (var e in foes) e.Disp = e.Pos; me.Disp = me.Pos; }
      else {
        me.Pos = me.Disp = home + LightMocks.XY(m.Base(t)); me.Light = 0; g.Bullets.Clear();
        for (int k = 0; k < foes.Count; k++) {
          var e = foes[k]; var f = m.Foes[k]; var at = f.At(t); e.Pos = e.Disp = home + LightMocks.XY(at); e.Hp = e.MaxHp; e.FireT = 99f; e.FrozenT = e.FrostChillT = e.IceT = e.SlowT = 0f; e.StunT = f.Stunned(t) ? 0.2f : 0f; e.Flash = 0f;
          ArenaApp.LkLifts[e.Id] = at.z; e.AirFrom = 0f; e.AirMax = 0.6f; e.AirT = at.z > 3f ? 0.3f : 0f;
          foreach (float b in f.Struck) if (t >= b && real - m.Real(b) < 0.09f) e.Flash = 0.1f;
        }
        g.Effects.Clear();
        for (int k = 0; k < allies.Count; k++) {
          var a = allies[k]; var w = m.Allies[k]; a.MercyT = t >= w.WardFrom && t < w.WardTo ? Game.MercyTime - (t - w.WardFrom) : 0f; foreach (float f in w.Wards) if (t >= f) a.MercyT = Mathf.Max(0f, Game.MercyTime - (t - f));
          foreach (var h in w.Heals) { float age = t < h.T ? -1f : real - m.Real(h.T); if (age >= 0f && age < 0.85f && h.Mark) g.Effects.Add(new Effect { Kind = FxKind.LightMark, Pos = a.Pos, Pos2 = new V2(1f, 0f), Color = Game.LightGold.WithAlpha(h.Big ? 1f : 0.5f), Radius = a.Id, T = age, Dur = 0.85f }); }
        }
      }
      ArenaApp.LkBarsOf.Clear(); foreach (var a in allies) if (!a.Downed) ArenaApp.LkBarsOf.Add(new KeyValuePair<V2, float>(a.Pos, a.Hp / a.MaxHp));
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); set("camZoom", zoom); set("camFocus", home + look + (today ? V2.Zero : LightMocks.XY(m.Eye(t))) - new V2(lean.X, -lean.Y)); set("trauma", 0f);
      if (i >= from && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(var_("LKLABEL", "0") == "1" ? t.ToString("0.00") : today ? "" : m.Say(t)); }
      else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    /// A move of the mockup. Body: a clip of KnightMoves.cs's (h the sword hand, b the way the sword points: round, up; g the other hand on it too; E turned about itself, 90: flat;
    /// the chest, the feet and the whole body), with the weapon to itself. Everything else in px from where it began: x ahead, y to its right, z up.
    public sealed class LightMock
    {
        public string Body;
        public float Len, Zoom = 2.7f;
        public V2 Look = new V2(40f, -6f);
        public Func<float, Vector3> Base = t => Vector3.zero, Eye = t => Vector3.zero;  // (Eye: how far the camera has gone with it)
        public float From, To; public Func<float, string> Say = t => "";  // the part a clip shows (s; To 0: all), and the words on it
        public List<Foe> Foes = new List<Foe>(); public List<Hit> Hits = new List<Hit>(); public List<Slam> Slams = new List<Slam>(); public List<Shot_> Shots = new List<Shot_>();
        public List<Ally> Allies = new List<Ally>();
        public Action<ArenaApp, bool> Fx = (a, glow) => { }; public Action<ArenaApp> Floor = a => { };
        public Func<float, bool> Bare = t => false, Flip = t => false;  // (Bare: its hands empty; Flip: held by the blade, hilt out)
        public Func<float, float> Glow = t => 0.25f;                   // the blade's light

        public sealed class Foe
        {
            public EnemyType Type = EnemyType.Grunt; public Vector3 Stand; internal ArenaApp.KtClip Way; public List<Blow> Blows = new List<Blow>(); public List<float> Struck = new List<float>();
            public float StunFrom = 99f, StunTo = 99f; public List<Vector2> Stuns = new List<Vector2>();
            public Vector3 At(float t)
            {
                Vector3 p = Way != null ? new Vector3(Way.At(0, t, 0f), Way.At(1, t, 0f), Way.At(2, t, 0f)) : Stand; float up = 0f;
                foreach (var b in Blows) if (t > b.T) { float u = Mathf.Clamp01((t - b.T) / b.Dur), o = 1f - (1f - u) * (1f - u); p += b.Go * o; up = Mathf.Max(up, b.Up * Mathf.Sin(MathX.Pi * u)); }
                p.z += up; return p;
            }
            public bool Stunned(float t) => t >= StunFrom && t < StunTo || Stuns.Any(s => t >= s.x && t < s.y);
        }
        public struct Blow { public float T, Dur, Up; public Vector3 Go; }
        public sealed class Hit { public float T, Size = 1f, Dir, Stop = 0.03f, Shake = 2.5f; public Vector3 At; }
        public sealed class Slam { public float T, R, Shake = 8f, Stop = 0.08f; public Vector3 At; }
        public sealed class Shot_ { public float From, To; public Vector3 A, B; }  // an enemy shot, stopped at B
        public sealed class Heal { public float T, Amount; public bool Big, Mark = true; }
        public sealed class Ally
        {
            public Vector3 Stand; public Func<float, Vector3> Moves; public float Hp = 0.4f, DownUntil = -99f, ReviveFrom = 99f, WardFrom = 99f, WardTo = 99f; public List<Heal> Heals = new List<Heal>(); public List<float> Wards = new List<float>();
            public Vector3 At(float t) => Moves != null ? Moves(t) : Stand;
            public float Health(float t) { float h = Hp; foreach (var x in Heals) h += x.Amount * Mathf.Clamp01((t - x.T) / 0.14f); return Mathf.Clamp01(h); }
        }

        public float Script(float real) { float t = real; foreach (var h in stops) if (t > h.x) t = Mathf.Max(h.x, t - h.y); return t; }
        public float Real(float t) { float r = t; foreach (var h in stops) if (h.x < t) r += h.y; return r; }
        List<Vector2> stops = new List<Vector2>();
        public void Done() { stops = Hits.Select(h => new Vector2(h.T, h.Stop)).Concat(Slams.Select(b => new Vector2(b.T, b.Stop))).Where(v => v.y > 0f).OrderBy(v => v.x).ToList(); }
        public float RealLen => Real(Len);

        public void Knock(Foe f, float t, Vector3 go, float up, float dur = 0.45f, float stun = 0.6f)
        {
            f.Blows.Add(new Blow { T = t, Dur = dur, Go = go, Up = up }); f.Struck.Add(t);
            if (stun > 0f) { f.StunFrom = Mathf.Min(f.StunFrom, t + dur * 0.9f); f.StunTo = t + dur + stun; }
        }
        /// Everyone within `r` of `at` thrown out from it.
        public void Throw(float t, Vector3 at, float r, float push, float up, float dur = 0.5f, float stun = 0.6f)
        {
            foreach (var f in Foes)
            {
                Vector3 d = f.At(t) - at; if (d.z > 14f) continue; d.z = 0f; float l = Mathf.Max(1f, d.magnitude); if (l > r + 12f) continue;
                float near = 1f - 0.45f * l / (r + 12f); Knock(f, t + 0.06f * l / r + 0.002f, d / l * (push * near), up * near, dur * (0.75f + 0.25f * near), stun);
            }
        }
    }

    public static class LightMocks
    {
        public static V2 XY(Vector3 v) => new V2(v.x, v.y);  // (it looks along x: its right is down the screen)
        static Vector3 V(float x, float y, float z = 0f) => new Vector3(x, y, z);
        static float S(float t, float a, float b) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }
        static float L(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
        static LightMock.Hit H(float t, float x, float y, float size = 1f, float dir = 0f, float stop = 0.03f, float shake = 2.5f, float z = 24f) => new LightMock.Hit { T = t, At = V(x, y, z), Size = size, Dir = dir, Stop = stop, Shake = shake };
        static void Stand(LightMock m, params float[] xy) { for (int i = 0; i < xy.Length; i += 2) m.Foes.Add(new LightMock.Foe { Stand = V(xy[i], xy[i + 1]) }); }
        static LightMock.Ally Ally(LightMock m, float x, float y, float hp) { var a = new LightMock.Ally { Stand = V(x, y), Hp = hp }; m.Allies.Add(a); return a; }
        static void Heal(LightMock.Ally a, float t, float amount, bool big = false, bool mark = true) => a.Heals.Add(new LightMock.Heal { T = t, Amount = amount, Big = big, Mark = mark });

        public static LightMock Of(string id) { var m = Make(id); m.Hits.Sort((a, b) => a.T.CompareTo(b.T)); m.Slams.Sort((a, b) => a.T.CompareTo(b.T)); m.Done(); return m; }

        static LightMock Make(string id)
        {
            LightMock m;
            switch (id)
            {
                // ---- Fire: Struck Sparks. Forehand, backhand, a rising spin; every enemy cut sheds a spark that flies to a hurt ally ----
                case "sparks":
                    {
                        m = new LightMock { Len = 2.15f, Look = new V2(32f, -26f), Zoom = 4.1f };
                        m.Body = "h 0 11 9 24,.1 4 16 28,.16 2 17 30,.24 22 -2 24,.3 16 -13 22,.38 14 -14 22,.46 8 -15 28,.54 22 4 24,.6 14 17 22,.66 10 18 22,.82 6 10 22,.92 9 8 24,1.02 14 8 26,1.14 16 6 34,1.26 10 0 46,1.38 6 0 54,1.52 8 2 48,1.8 11 9 24"
                            + "|b 0 24 26,.1 110 14,.16 128 10,.24 0 -4,.3 -86 -4,.38 -96 4,.46 -124 14,.54 -8 -2,.6 84 -2,.66 96 4,.82 110 8,.92 80 -8,1.12 80 14,1.26 40 56,1.38 0 86,1.52 10 76,1.8 24 26"
                            + "|y 0 0,.1 36,.16 42,.24 -6,.3 -36,.38 -40,.46 -48,.54 -4,.6 34,.66 38,.82 70,.9 50,1.02 -90,1.12 -230,1.22 -320,1.34 -360,2.1 -360"
                            + "|w 0 12,.1 34,.24 -10,.3 -30,.46 -36,.6 32,.66 32,.82 34,.92 -20,1.2 -10,1.8 12|c 0 2,.16 8,.3 4,.46 6,.6 4,.82 13,1.02 2,1.2 8,1.38 0,1.8 2"
                            + "|n 0 6,.16 0,.24 26,.3 22,.46 4,.54 26,.6 18,.82 20,1.02 8,1.26 -6,1.38 -16,1.8 6|g .68 0,.82 1,1.55 1,1.75 0|u .86 0,1.04 13,1.22 0"
                            + "|e .17 0,.19 1,.3 1,.36 0,.47 0,.49 1,.6 1,.66 0,.88 0,.9 1,1.26 1,1.34 0"
                            + "|R 0 -6 8,.1 -8 10,.24 10 8 4,.3 12 9 0,.82 -4 11,1.02 0 8 6,1.2 -8 10 0,1.8 -6 8|L 0 7 -6,.24 8 -7,.46 -8 -9,.54 10 -8 4,.66 12 -8 0,1.2 6 -10,1.8 7 -6";
                        m.Base = t => V(6f * S(t, 0.16f, 0.28f) + 6f * S(t, 0.46f, 0.58f) + 8f * S(t, 0.9f, 1.15f), 0f);
                        Stand(m, 62f, -32f, 76f, 6f, 60f, 42f, 108f, -8f, 96f, 48f);
                        var a = Ally(m, -46f, 70f, 0.3f); var b = Ally(m, 34f, -96f, 0.45f);
                        var sparks = new List<Vector4>();  // from (x, y), when, to which ally
                        Action<int, float, int, float, float> cut = (k, at, ally, push, up) =>
                        {
                            var f = m.Foes[k]; Vector3 p = f.At(at); Vector3 o = V(p.x, p.y).normalized; m.Knock(f, at, o * push, up, 0.3f, push > 20f ? 0.6f : 0f);
                            m.Hits.Add(H(at, p.x - 6f * o.x, p.y - 6f * o.y, push > 20f ? 1.1f : 0.85f, Mathf.Atan2(o.y, o.x) + 1.4f, 0.016f, push > 20f ? 3.5f : 2f));
                            sparks.Add(new Vector4(p.x, p.y, at + 0.03f, ally));
                        };
                        cut(2, 0.21f, 0, 8f, 2f); cut(1, 0.235f, 0, 8f, 2f); cut(0, 0.26f, 0, 8f, 2f);
                        cut(0, 0.51f, 1, 8f, 2f); cut(1, 0.535f, 1, 8f, 2f); cut(2, 0.56f, 1, 8f, 2f);
                        cut(4, 0.975f, 0, 34f, 14f); cut(2, 0.985f, 1, 34f, 14f); cut(1, 1.0f, 0, 34f, 14f); cut(3, 1.015f, 1, 34f, 14f); cut(0, 1.035f, 0, 34f, 14f);
                        foreach (var s in sparks) Heal(m.Allies[(int)s.w], s.z + 0.5f, 0.055f, false, true);
                        m.Glow = t => 0.25f + 0.6f * S(t, 0.8f, 1.0f) * (1f - S(t, 1.5f, 1.8f));
                        m.Fx = (app, glow) => { foreach (var s in sparks) app.LkSpark(V(s.x, s.y, 26f), m.Allies[(int)s.w].Stand, s.z, 0.5f, s.z > 0.9f ? 1.35f : 1f, glow); app.LkFountain(t => m.Base(t) + V(8f, 0f), 1.34f, glow); };
                        return m;
                    }

                // ---- Fire: Daybreak. Each cut breaks the sky open where the blade points; the third, both hands, brings the whole of it down ----
                case "daybreak":
                    {
                        m = new LightMock { Len = 2.45f, Look = new V2(88f, -28f), Zoom = 3.9f };
                        m.Body = "h 0 11 9 24,.12 4 14 40,.18 2 14 44,.26 22 -4 18,.34 22 -6 16,.42 8 -14 30,.48 6 -15 34,.56 22 8 18,.64 20 10 16,.82 12 4 28,1.02 2 2 54,1.18 0 1 58,1.26 -2 0 59,1.34 26 0 18,1.62 25 0 17,1.95 18 5 22,2.25 11 9 24"
                            + "|b 0 24 26,.12 130 48,.18 140 52,.26 -30 -22,.34 -36 -18,.42 -110 30,.48 -130 44,.56 30 -22,.64 36 -18,.82 20 40,1.02 0 88,1.18 0 104,1.26 0 120,1.34 0 -18,1.62 0 -16,1.95 14 6,2.25 24 26"
                            + "|y 0 0,.18 40,.26 -20,.34 -30,.48 -40,.56 18,.64 26,.82 0,2.25 0|w 0 12,.18 32,.34 -28,.48 -30,.64 26,.82 0,2.25 12|c 0 2,.18 7,.34 8,.48 6,.64 8,1.02 0,1.26 -2,1.34 12,1.62 10,2.25 2"
                            + "|n 0 6,.18 -4,.26 30,.34 24,.48 0,.56 28,.64 22,.9 -6,1.26 -26,1.34 34,1.62 30,2.25 6|g 0 0,.7 0,.88 1,1.95 1,2.15 0|u .9 0,1.2 14,1.26 14,1.34 0"
                            + "|e .2 0,.22 1,.32 1,.38 0,.5 0,.52 1,.62 1,.68 0,1.27 0,1.29 1,1.4 1,1.48 0"
                            + "|R 0 -6 8,.26 10 8 0,.6 -4 9,1.2 -6 8,1.34 16 9 0,1.95 -6 8|L 0 7 -6,.48 -6 -8,.56 14 -8,1.02 7 -7,1.34 -13 -9,1.95 -10 -8,2.25 7 -6";
                        m.Base = t => V(8f * S(t, 0.18f, 0.3f) + 6f * S(t, 0.48f, 0.6f) + 8f * S(t, 1.27f, 1.36f), 0f);
                        Stand(m, 90f, -22f, 108f, -46f, 122f, -4f, 112f, 30f, 134f, 46f, 150f, 6f, 90f, 24f, 156f, -40f);
                        var a = Ally(m, 66f, -66f, 0.3f); var b = Ally(m, 178f, 56f, 0.4f);
                        Vector3 one = V(92f, -38f), two = V(116f, 44f), all = V(114f, 2f);
                        Action<float, Vector3, float> shaft = (at, c, r) => { foreach (var f in m.Foes) { var p = f.At(at); if (V(p.x - c.x, p.y - c.y).magnitude < r + 8f) { m.Knock(f, at + 0.015f, V(p.x - c.x, p.y - c.y).normalized * 8f, 6f, 0.3f, 0f); m.Hits.Add(H(at + 0.015f, p.x, p.y, 0.8f, 0f, 0.008f, 1.5f, 30f)); } } };
                        shaft(0.26f, one, 40f); shaft(0.56f, two, 40f);
                        Heal(a, 0.3f, 0.12f); Heal(b, 0.6f, 0.12f);
                        m.Slams.Add(new LightMock.Slam { T = 0.262f, At = one, R = 40f, Shake = 4f, Stop = 0.03f }); m.Slams.Add(new LightMock.Slam { T = 0.562f, At = two, R = 40f, Shake = 4f, Stop = 0.03f });
                        m.Slams.Add(new LightMock.Slam { T = 1.34f, At = all, R = 84f, Shake = 13f, Stop = 0.13f }); m.Throw(1.34f, all, 84f, 34f, 22f, 0.5f);
                        foreach (var f in m.Foes) { var p = f.At(1.34f); if (V(p.x - all.x, p.y - all.y).magnitude < 92f) m.Hits.Add(H(1.355f, p.x, p.y, 1f, 0f, 0.006f, 1.5f, 30f)); }
                        Heal(a, 1.4f, 0.34f, true); Heal(b, 1.4f, 0.34f, true);
                        m.Glow = t => 0.25f + 0.75f * S(t, 0.85f, 1.2f) * (1f - S(t, 1.5f, 1.9f));
                        m.Fx = (app, glow) => { app.LkShaft(one, 40f, 0.26f, 0.55f, glow); app.LkShaft(two, 40f, 0.56f, 0.55f, glow); app.LkTelegraph(all, 84f, 0.9f, 1.34f, glow); app.LkShaft(all, 84f, 1.34f, 0.95f, glow); app.LkGlint(t => m.Base(t) + V(-4f, 2f, 96f), 1.02f, 1.3f, glow); };
                        return m;
                    }

                // ---- Fire: Morning Bell. The sword flipped and held by the blade, its hilt swung like a bell's clapper: each blow rings out ----
                case "bell":
                    {
                        m = new LightMock { Len = 2.4f, Look = new V2(42f, -26f), Zoom = 3.85f };
                        m.Body = "h 0 11 9 24,.08 11 9 28,.22 8 6 46,.36 6 6 42,.46 -1 8 49,.54 3 6 47,.62 18 0 22,.72 17 0 22,.86 6 -6 40,.94 2 -8 47,1.02 18 0 22,1.12 17 0 22,1.28 4 0 48,1.42 -2 0 57,1.49 -2 0 58,1.56 20 0 20,1.72 19 0 20,1.82 13 2 28,1.96 10 8 40,2.08 11 9 24,2.3 11 9 24"
                            + "|b 0 24 26,.08 24 70,.3 20 -30,.36 20 -30,.46 22 -44,.54 16 -46,.62 0 -222,.72 0 -216,.86 -18 -64,.94 -22 -44,1.02 0 -222,1.12 0 -216,1.28 0 -64,1.42 0 -42,1.49 0 -38,1.56 0 -222,1.72 0 -216,1.82 0 -204,1.84 24 26,2.3 24 26"
                            + "|y 0 0,.46 30,.62 -10,.72 -14,.94 -34,1.02 6,1.12 10,1.42 0,2.3 0|w 0 12,.46 30,.62 -14,.94 -30,1.02 10,1.42 0,2.3 12|c 0 2,.36 4,.46 2,.62 13,.72 14,.94 2,1.02 13,1.12 14,1.42 -2,1.49 -2,1.56 13,1.72 12,2.3 2"
                            + "|n 0 6,.22 -8,.46 -14,.62 40,.72 42,.94 -12,1.02 40,1.12 42,1.42 -28,1.49 -28,1.56 36,1.72 34,2.3 6|u 1.28 0,1.42 13,1.5 14,1.56 0|g .28 0,.36 1,1.8 1,1.84 0"
                            + "|e .55 0,.57 1,.64 1,.7 0,.95 0,.97 1,1.04 1,1.1 0,1.49 0,1.51 1,1.58 1,1.66 0"
                            + "|R 0 -6 8,.46 -10 9,.62 14 9 0,1.02 16 9,1.42 4 8 6,1.56 18 10 0,2.3 -6 8|L 0 7 -6,.62 -10 -9,1.02 -12 -9,1.42 6 -7 8,1.56 -14 -10 0,1.9 -10 -8,2.3 7 -6";
                        m.Base = t => V(8f * S(t, 0.54f, 0.64f) + 6f * S(t, 0.95f, 1.04f) + 10f * S(t, 1.49f, 1.58f), 0f);
                        Stand(m, 66f, -18f, 62f, 32f, 92f, -46f, 100f, 16f, 46f, -54f, 74f, 68f, 130f, -16f, -30f, -48f);
                        var a = Ally(m, -66f, 40f, 0.3f); var b = Ally(m, 38f, -92f, 0.4f);
                        Vector3 one = V(48f, 0f), two = V(56f, 0f), three = V(66f, 0f);
                        m.Slams.Add(new LightMock.Slam { T = 0.62f, At = one, R = 70f, Shake = 6f, Stop = 0.07f }); m.Slams.Add(new LightMock.Slam { T = 1.02f, At = two, R = 100f, Shake = 8f, Stop = 0.08f }); m.Slams.Add(new LightMock.Slam { T = 1.56f, At = three, R = 170f, Shake = 14f, Stop = 0.15f });
                        m.Throw(0.62f, one, 62f, 10f, 4f, 0.3f, 0f); m.Throw(1.02f, two, 90f, 12f, 4f, 0.3f, 0f); m.Throw(1.56f, three, 150f, 46f, 24f, 0.55f, 0.7f);
                        foreach (var x in new[] { new[] { 0.62f, 48f, 62f }, new[] { 1.02f, 56f, 90f }, new[] { 1.56f, 66f, 150f } }) foreach (var f in m.Foes) { var p = f.At(x[0]); float d = V(p.x - x[1], p.y).magnitude; if (d < x[2]) m.Hits.Add(H(x[0] + 0.06f * d / x[2] + 0.003f, p.x, p.y, x[0] > 1.5f ? 1f : 0.7f, Mathf.Atan2(p.y, p.x - x[1]), 0.004f, 1f)); }
                        Heal(a, 0.72f, 0.05f, false, false); Heal(b, 0.68f, 0.05f, false, false); Heal(a, 1.12f, 0.06f, false, false); Heal(b, 1.08f, 0.06f, false, false); Heal(a, 1.66f, 0.3f, true); Heal(b, 1.62f, 0.3f, true);
                        m.Bare = t => t >= 0.08f && t < 0.36f || t >= 1.82f && t < 2.06f; m.Flip = t => t >= 0.36f && t < 1.82f;
                        m.Glow = t => 0.25f + 0.6f * S(t, 0.4f, 0.6f) * (1f - S(t, 1.7f, 2f));
                        m.Fx = (app, glow) =>
                        {
                            app.LkToss(0.08f, 0.36f, V(14f, 9f, 26f), V(0.82f, 0f, 0.5f), V(6f, 3f, 39f), 690f * Mathf.Deg2Rad, 58f, glow);
                            app.LkToss(1.82f, 2.06f, V(46f, 2f, 40f), V(-0.91f, 0f, 0.4f), V(14f, 9f, 26f), 25f * Mathf.Deg2Rad, 40f, glow);
                            app.LkToll(one, 0.62f, 70f, 1, glow); app.LkToll(two, 1.02f, 100f, 2, glow); app.LkToll(three, 1.56f, 170f, 3, glow);
                        };
                        return m;
                    }

                // ---- Alt: Arise. A leap on wings of light to a fallen ally; a tap on each shoulder with the flat of the blade, and up they get ----
                case "arise":
                    {
                        m = new LightMock { Len = 2.5f, Look = new V2(100f, -22f), Zoom = 3.6f };
                        m.Body = "h 0 11 9 24,.14 2 12 20,.24 0 12 18,.36 8 8 44,.52 4 2 56,.62 20 2 30,.74 16 10 32,.86 20 13 23,.98 14 0 40,1.08 16 -10 34,1.18 20 -13 23,1.32 10 0 44,1.44 6 0 56,1.75 6 0 54,2 10 8 30,2.25 11 9 24"
                            + "|b 0 24 26,.14 140 20,.24 150 20,.36 0 130,.52 0 100,.62 0 0,.74 30 22,.86 16 -16,.98 0 40,1.08 -30 22,1.18 -16 -16,1.32 0 60,1.44 0 88,1.75 0 86,2 20 40,2.25 24 26"
                            + "|y 0 0,.24 30,.52 0,2.25 0|w 0 12,.24 30,.52 0,.86 10,1.18 -10,1.44 0,2.25 12|c 0 2,.24 12,.36 6,.52 -2,.62 14,.86 12,1.18 12,1.44 0,2.25 2"
                            + "|n 0 6,.24 24,.36 -10,.52 -18,.62 32,.86 24,1.18 24,1.44 -12,2.25 6|u .26 0,.36 40,.45 54,.54 38,.6 0|E .68 0,.8 90,1.24 90,1.36 0"
                            + "|e .55 0,.58 1,.66 1,.72 0|R 0 -6 8,.24 -10 9,.45 -6 10 12,.6 14 10 0,2.25 -6 8|L 0 7 -6,.45 8 -8 16,.6 -12 -9 0,2.25 7 -6";
                        m.Base = t => { float u = S(t, 0.27f, 0.6f); return V(126f * u, -30f * u); };
                        Stand(m, 196f, -58f, 208f, -18f, 160f, -74f, 190f, 14f, 144f, 18f, 66f, 28f);
                        var a = Ally(m, 176f, -34f, 0.05f); a.DownUntil = 1.44f; a.ReviveFrom = 0.86f; Heal(a, 1.45f, 0.65f, true); var b = Ally(m, -36f, 74f, 0.7f);
                        Vector3 land = V(140f, -32f);
                        m.Slams.Add(new LightMock.Slam { T = 0.6f, At = land, R = 82f, Shake = 10f, Stop = 0.09f }); m.Throw(0.6f, land, 82f, 46f, 26f, 0.5f);
                        m.Hits.Add(H(0.86f, 178f, -24f, 0.6f, 0f, 0.06f, 2f, 20f)); m.Hits.Add(H(1.18f, 178f, -44f, 0.6f, 0f, 0.06f, 2f, 20f));
                        m.Glow = t => 0.3f + 0.7f * S(t, 1.3f, 1.44f) * (1f - S(t, 1.9f, 2.2f));
                        m.Fx = (app, glow) => { app.LkWings(t => m.Base(t), 0.26f, 0.72f, glow); app.LkShaft(a.Stand, 30f, 1.44f, 0.75f, glow); app.LkKnighted(a.Stand, 1.5f, glow); };
                        return m;
                    }

                // ---- Alt: Guardian Blade. A sword of light thrown to an ally that stays by them: it bats shots away and cuts whoever gets close ----
                case "guardian":
                    {
                        m = new LightMock { Len = 2.9f, Look = new V2(112f, -28f), Zoom = 3.5f };
                        m.Body = "h 0 11 9 24,.16 8 8 42,.28 4 4 52,.38 18 4 38,.52 20 4 30,.84 11 9 24,2.9 11 9 24|b 0 24 26,.16 10 70,.28 0 96,.38 0 24,.52 10 0,.84 24 26,2.9 24 26"
                            + "|y 0 0,.28 30,.38 -20,.8 0,2.9 0|w 0 12,.28 30,.38 -22,.8 12|c 0 2,.28 0,.38 8,.8 2|n 0 6,.28 -14,.38 26,.8 6|e .3 0,.32 1,.42 1,.5 0"
                            + "|R 0 -6 8,.38 10 8 0,.8 -6 8|L 0 7 -6,.38 -10 -9,.8 7 -6";
                        var a = Ally(m, 148f, -30f, 0.4f); var b = Ally(m, -40f, 68f, 0.8f);
                        Stand(m, 262f, -66f, 274f, -8f, 246f, 44f);
                        var rush = new LightMock.Foe { Way = new ArenaApp.KtClip("h 0 250 -112 0,1.3 250 -112 0,1.78 186 -62 0,3 186 -62 0") }; m.Foes.Add(rush);
                        Vector3 c = a.Stand; var shots = new[] { new Vector3(0.64f, 0.98f, 0f), new Vector3(0.96f, 1.3f, 1f), new Vector3(1.24f, 1.56f, 2f) };  // fired, stopped, by whom
                        foreach (var s in shots) { Vector3 from = m.Foes[(int)s.z].At(0f) + V(-8f, 0f, 24f), d = (c + V(0f, 0f, 24f) - from).normalized, at = c + V(0f, 0f, 24f) - d * 28f; m.Shots.Add(new LightMock.Shot_ { From = s.x, To = s.y, A = from, B = at }); m.Hits.Add(new LightMock.Hit { T = s.y, At = at, Size = 0.7f, Dir = Mathf.Atan2(d.y, d.x) + 3.14f, Stop = 0.02f, Shake = 1.5f }); }
                        m.Knock(rush, 1.86f, V(46f, -34f), 20f, 0.45f, 0.8f); m.Hits.Add(H(1.86f, 180f, -56f, 1.2f, -0.6f, 0.06f, 4f));
                        for (int i = 0; i < 5; i++) Heal(a, 0.75f + 0.45f * i, 0.055f, false, i % 2 == 0);
                        m.Glow = t => 0.25f + 0.6f * S(t, 0.1f, 0.28f) * (1f - S(t, 0.4f, 0.7f));
                        m.Fx = (app, glow) => app.LkGuardian(c, shots, m.Shots, 1.86f, glow);
                        return m;
                    }

                // ---- Alt: Blinding Dawn. The blade thrust at the sky: a sun bursts over it, shots go out like sparks and everyone near is blinded ----
                case "flash":
                    {
                        m = new LightMock { Len = 2.2f, Look = new V2(20f, -44f), Zoom = 3.2f };
                        m.Body = "h 0 11 9 24,.2 10 4 18,.42 9 2 15,.52 7 0 40,.6 2 0 58,.68 2 0 60,1.3 3 0 56,1.6 8 6 34,1.95 11 9 24|b 0 24 26,.2 10 -30,.42 6 -42,.52 0 70,.6 0 90,1.3 0 90,1.6 16 50,1.95 24 26"
                            + "|g .1 0,.2 1,1.35 1,1.6 0|c 0 2,.42 14,.6 -2,1.3 0,1.95 2|n 0 6,.42 26,.6 -20,1.3 -14,1.95 6|u .5 0,.64 13,.95 9,1.3 0|w 0 12,.42 4,.6 0,1.95 12"
                            + "|R 0 -6 8,.42 -8 10,.6 -4 9 4,1.3 -6 8 0|L 0 7 -6,.42 8 -9,.6 5 -8 6,1.3 7 -6 0";
                        Stand(m, 92f, -56f, 120f, 14f, 108f, 56f, -76f, -34f, -58f, 56f, 150f, -34f, 26f, -92f, -100f, 18f);
                        var a = Ally(m, -40f, -68f, 0.35f); var b = Ally(m, 26f, 90f, 0.45f);
                        for (int i = 0; i < m.Foes.Count; i++)
                        {
                            var f = m.Foes[i]; Vector3 p = f.Stand, o = p.normalized; float fired = 0.04f + 0.05f * (i % 4), u = 0.56f + 0.07f * (i % 3);
                            m.Shots.Add(new LightMock.Shot_ { From = fired, To = 0.63f + 0.02f * (i % 3), A = p - o * 10f + V(0f, 0f, 24f), B = p * (1f - u) + V(0f, 0f, 24f) });
                            m.Knock(f, 0.62f + 0.05f * p.magnitude / 200f, o * 14f, 5f, 0.3f, 1.2f);
                        }
                        m.Slams.Add(new LightMock.Slam { T = 0.62f, At = V(0f, 0f), R = 200f, Shake = 10f, Stop = 0.14f });
                        Heal(a, 0.72f, 0.3f, true); Heal(b, 0.72f, 0.3f, true);
                        m.Glow = t => 0.25f + 0.75f * S(t, 0.45f, 0.6f) * (1f - S(t, 1.3f, 1.7f));
                        m.Fx = (app, glow) => { app.LkSun(V(2f, 0f, 118f), 0.6f, 200f, glow); };
                        return m;
                    }

                // ---- Alt: Sunpath. The point driven into the floor: a road of light runs to an ally, and you run it ----
                case "path":
                    {
                        m = new LightMock { Len = 2.4f, Look = new V2(114f, 0f), Zoom = 3.5f };
                        m.Body = "h 0 11 9 24,.16 6 4 46,.24 4 2 52,.34 24 0 30,.62 23 0 30,.72 8 14 26,.9 4 14 24,1.45 4 14 24,1.68 12 10 24,2 11 9 24|b 0 24 26,.16 0 -76,.24 0 -84,.34 0 -76,.62 0 -76,.74 150 -18,1.45 150 -18,1.7 30 12,2 24 26"
                            + "|g .08 0,.14 1,.64 1,.72 0|c 0 2,.24 0,.34 11,.62 11,.8 6,1.45 6,2 2|n 0 6,.24 -12,.34 26,.62 24,.8 30,1.4 30,1.7 6|w 0 12,.34 0,.8 20,1.45 20,2 12"
                            + "|R 0 -6 8,.34 -10 10,.66 -6 8,.8 15 8 0,.95 -13 8 8,1.1 15 8 0,1.25 -13 8 8,1.42 12 9 0,2 -6 8|L 0 7 -6,.34 12 -8,.66 7 -6,.8 -13 -8 8,.95 15 -8 0,1.1 -13 -8 8,1.25 15 -8 0,1.42 -6 -8 0,2 7 -6";
                        m.Base = t => { float u = S(t, 0.7f, 1.5f); return V(196f * u, 12f * u); };
                        Vector3 from = V(26f, 0f), to = V(250f, 18f);
                        var a = Ally(m, 250f, 18f, 0.3f); var b = Ally(m, -26f, 74f, 0.5f);
                        b.Moves = t => { float u = S(t, 0.95f, 1.35f), v = L(t, 1.35f, 2.35f); return V(-26f + 56f * u + 100f * v, 74f - 62f * u); };
                        Stand(m, 92f, 4f, 142f, 26f, 196f, -2f, 128f, -68f, 176f, 76f);
                        m.Slams.Add(new LightMock.Slam { T = 0.34f, At = from, R = 40f, Shake = 8f, Stop = 0.08f });
                        for (int i = 0; i < 3; i++) for (int k = 0; k < 6; k++) { var f = m.Foes[i]; float t = 0.34f + 0.24f * (f.Stand.x / 250f) + 0.34f * k; if (t < 2.3f) f.Struck.Add(t); }
                        m.Throw(0.34f, from, 80f, 20f, 8f, 0.3f, 0f);
                        for (int i = 0; i < 6; i++) { Heal(a, 0.66f + 0.28f * i, 0.07f, false, i % 2 == 0); Heal(b, 1.3f + 0.2f * i, 0.06f, false, i % 2 == 1); }
                        m.Glow = t => 0.3f + 0.6f * S(t, 0.2f, 0.34f) * (1f - S(t, 0.7f, 0.9f));
                        m.Floor = app => app.LkRoad(from, to, 0.34f, 0.24f, 42f);
                        m.Fx = (app, glow) => { app.LkRoadLight(from, to, 0.34f, 0.24f, 42f, glow); foreach (var f in m.Foes.Take(3)) app.LkBurn(f, 0.34f + 0.24f * (f.Stand.x / 250f), glow); app.LkStreak(t => m.Base(t), 0.74f, 1.46f, glow); };
                        return m;
                    }
            }
            throw new Exception("no such move: " + id);
        }
    }

    public partial class ArenaApp
    {
        public static LightMock LkNow; public static float LkT, LkReal; public static V2 LkHome;
        public static readonly Dictionary<int, float> LkLifts = new Dictionary<int, float>();
        public static readonly List<KeyValuePair<V2, float>> LkBarsOf = new List<KeyValuePair<V2, float>>();
        static Rgba LkGold = new Rgba(1f, 0.8f, 0.38f), LkWarm = new Rgba(1f, 0.93f, 0.68f), LkWhite = new Rgba(1f, 0.99f, 0.94f), LkDeep = new Rgba(0.95f, 0.62f, 0.18f), LkGreen = new Rgba(0.55f, 0.98f, 0.62f), LkDust = new Rgba(0.62f, 0.58f, 0.52f), LkRed = new Rgba(1f, 0.42f, 0.28f);
        static KmSet lkSet; static LightMock lkOf;
        static bool LightMockOn => LkNow != null || LkBarsOf.Count > 0;  // (today's clips too)

        static bool LkLift(Enemy e, out float z) => LkLifts.TryGetValue(e.Id, out z);

        /// The Lightbringer's clips while one of these plays: the guard, and the move.
        static KmSet LkSets(Player p)
        {
            if (LkNow == null || p == null || p.Weapon == null || p.Weapon.Id != WeaponId.Lightbringer) return null;
            if (lkOf != LkNow) { lkOf = LkNow; lkSet = new KmSet("c 0 2|n 0 6|w 0 12|b 0 24 26|R 0 -6 8|L 0 7 -6", "!" + LkNow.Body) { OneHand = true, Slip = 2f, Wide = 46f, Light = LkWarm, Deep = LkDeep, Rare = LkGold }; }
            return lkSet;
        }

        static bool LkMove(ref KmMove o) { if (LkNow == null) return false; o.Clip = 1; o.T = LkT; o.By = LkNow; o.Into = 0.001f; return true; }

        /// The sword, flat ahead: the clip has the rest. Held by the blade when flipped; only its hands while it's in the air.
        bool LkHold(Player p)
        {
            if (LkNow == null || p.Weapon.Id != WeaponId.Lightbringer) return false;
            V2 dir = V2.FromAngle(p.Aim), side = new V2(-dir.Y, dir.X), hR = p.Disp + dir * 14f + side * 6f, hL = p.Disp + dir * 8f - side * 9f;
            if (!WpPose(p.Disp, 1f, "Lightbringer", p)) return true;
            bool flip = LkNow.Flip(LkT), bare = LkNow.Bare(LkT);
            wpHot = LkWarm.WithAlpha(LkNow.Glow(LkT));
            WpAdd("Lightbringer", flip ? hR + dir * 30f : hR, flip ? dir * -1f : dir);
            if (bare && wpItems.Count > 0) { var it = wpItems[wpItems.Count - 1]; it.Px = 0.001f; wpItems[wpItems.Count - 1] = it; }
            wpHot = default(Rgba);
            WpArm(1, hR, dir); WpArm(-1, hL, dir); WpDone(); return true;
        }

        static Vector3 LkAt(Vector3 px) => new Vector3(LkHome.X + px.x, LkHome.Y + px.y, Mathf.Max(0.5f, px.z));
        static V2 Lk2(Vector3 w) => new V2(w.x, w.y);
        static float LkAge(float t) => LkT < t ? -1f : LkReal - LkNow.Real(t);

        /// Under everyone: the cracks of light where the floor was struck, and what a move lays on it.
        void LkFloor()
        {
            if (LkNow == null) return;
            LkNow.Floor(this);
            foreach (var s in LkNow.Slams)
            {
                float a = LkAge(s.T); if (a < 0f || a > 1.2f || s.R >= 190f) continue; V2 c = Lk2(LkAt(s.At)); int seed = (int)(s.T * 811f); float cool = Mathf.Clamp01(1f - (a - 0.6f) / 0.6f), grow = Mathf.Clamp01(a / 0.09f);
                for (int i = 0; i < 8; i++)
                {
                    float g = i * MathX.Tau / 8f + 0.3f * EfNoise(seed + i), len = Mathf.Min(70f, s.R * 0.7f) * (0.75f + 0.3f * EfNoise(seed + i * 5)) * grow; V2 was = c;
                    for (int k = 1; k <= 3; k++) { V2 n = c + V2.FromAngle(g + 0.18f * EfNoise(seed + i * 9 + k)) * (len * k / 3f); Line(was, n, 3.4f * (1f - 0.7f * k / 3f), new Rgba(0.03f, 0.03f, 0.05f, 0.8f * cool)); if (a < 0.6f) Line(was, n, 1.6f * (1f - 0.7f * k / 3f), LkGold.WithAlpha(1f - a / 0.6f)); was = n; }
                }
            }
        }

        void LkFx(bool glow)
        {
            if (!glow) LkBars();
            if (LkNow == null) return;
            LkNow.Fx(this, glow);
            foreach (var s in LkNow.Shots) LkShot(s, glow);
            foreach (var s in LkNow.Slams) { float a = LkAge(s.T); if (a < 0f || a > 0.9f) continue; V2 c = Lk2(LkAt(s.At)); EfBegin(c, 6f); LkSlam(c, s, a, (int)(s.T * 811f), glow); EfEnd(); }
            foreach (var h in LkNow.Hits)
            {
                float a = LkAge(h.T); if (a < 0f || a > 0.6f) continue;
                Vector3 at = LkAt(h.At); oaCol = LkGold; EfBegin(new V2(at.x, at.y), at.z); OaHit(at, h.Dir, h.Size, a, (int)(h.T * 977f + h.At.y), glow); EfEnd();
            }
        }

        /// The allies' health, so a heal shows.
        void LkBars()
        {
            foreach (var b in LkBarsOf)
            {
                V2 c = b.Key; const float z = 66f, w = 16f; EfBegin(c, z);
                EfBar(new Vector3(c.X - w - 1.2f, c.Y, z), new Vector3(c.X + w + 1.2f, c.Y, z), 6.4f, 6.4f, new Rgba(0.05f, 0.05f, 0.07f, 0.9f), new Rgba(0.05f, 0.05f, 0.07f, 0.9f));
                float f = Mathf.Clamp01(b.Value); Rgba col = f < 0.4f ? new Rgba(1f, 0.45f, 0.32f) : new Rgba(0.42f, 0.9f, 0.45f);
                if (f > 0.01f) EfBar(new Vector3(c.X - w, c.Y, z + 0.6f), new Vector3(c.X - w + 2f * w * f, c.Y, z + 0.6f), 4f, 4f, col, col);
                EfEnd();
            }
        }

        /// What stands up off the floor when it's struck: light, a wave, dust, motes.
        void LkSlam(V2 c, LightMock.Slam s, float a, int seed, bool glow)
        {
            float r = s.R, u = Mathf.Clamp01(a / 0.34f), grow = KnUp(u), fade = 1f - u, k = r >= 190f ? 0.8f : 1f;
            if (glow) { if (u < 1f) { EfPuff(c, 8f, Mathf.Min(r, 90f) * (0.45f + 0.4f * grow), LkGold.WithAlpha(0.6f * fade * fade)); EfWave(c, r * grow, 20f * fade + 3f, LkGold.WithAlpha(0.4f * fade)); } return; }
            if (u < 1f) { EfWave(c, r * 1.03f * grow, (20f * fade + 4f) * k, LkGold.WithAlpha(0.8f * fade)); EfWave(c, r * grow, (9f * fade + 2f) * k, Rgba.White.WithAlpha(0.9f * fade)); if (a < 0.09f) EfPuff(c, 10f, Mathf.Min(r, 90f) * 0.4f * (1f - a / 0.12f), LkWhite.WithAlpha(0.9f)); }
            float spread = Mathf.Min(r, 100f);
            for (int i = 0; i < 12; i++) { float g = i * MathX.Tau / 12f + 0.4f * EfNoise(seed + i * 5), v = Mathf.Clamp01(a / (0.6f + 0.2f * EfNoise(seed + i))); if (v < 1f) EfPuff(c + V2.FromAngle(g) * (spread * (0.3f + 0.7f * KnUp(v))), 4f + 14f * v, 6f + 9f * v, LkDust.WithAlpha(0.26f * (1f - v))); }
            for (int i = 0; i < 16; i++) { float g = i * MathX.Tau / 16f + 0.4f * EfNoise(seed + i * 7), v = a / 0.8f; if (v >= 1f) continue; V2 q = c + V2.FromAngle(g) * (spread * (0.35f + 0.6f * KnUp(v))); float z = 6f + (40f + 30f * EfNoise(seed + i * 3)) * KnUp(v); EfBall(q, z, 1.9f * (1f - v), LkWarm.WithAlpha(1f - v), 6); }
        }

        void LkShot(LightMock.Shot_ b, bool glow)
        {
            float u = (LkT - b.From) / (b.To - b.From), a = LkAge(b.To);
            if (u >= 0f && u < 1f)
            {
                Vector3 q = LkAt(Vector3.Lerp(b.A, b.B, u)), w = LkAt(Vector3.Lerp(b.A, b.B, Mathf.Max(0f, u - 0.07f))); V2 c = new V2(q.x, q.y); EfBegin(c, q.z);
                if (glow) EfPuff(c, q.z, 13f, LkRed.WithAlpha(0.55f)); else { EfBar(q, w, 4.4f, 0.4f, LkRed.WithAlpha(0.8f), LkRed.WithAlpha(0f)); EfBall(c, q.z, 5.4f, LkRed, 10); EfBall(c, q.z + 0.6f, 2.6f, Rgba.White.Mix(LkRed, 0.35f), 8); } EfEnd();
            }
            else if (a >= 0f && a < 0.4f)
            {
                Vector3 at = LkAt(b.B); V2 c = new V2(at.x, at.y); float v = a / 0.4f; EfBegin(c, at.z);
                for (int i = 0; i < 6; i++) { float g = i * MathX.Tau / 6f + b.From * 9f; Vector3 q = at + new Vector3(Mathf.Cos(g) * 16f * KnUp(v), Mathf.Sin(g) * 16f * KnUp(v), 14f * v); EfBall(new V2(q.x, q.y), q.z, 2.2f * (1f - v), (glow ? LkGold : LkWhite).WithAlpha(1f - v), 6); }
                EfEnd();
            }
        }

        // --- What a move has of its own ------------------------------------------------------------------------------------------

        /// A spark knocked off an enemy, arcing over to an ally.
        public void LkSpark(Vector3 from, Vector3 to, float t, float dur, float size, bool glow)
        {
            float u = (LkT - t) / dur; if (u < 0f || u >= 1f) return; to += new Vector3(0f, 0f, 30f);
            Func<float, Vector3> at = v => { float e = v * v * (3f - 2f * v); Vector3 q = Vector3.Lerp(from, to, e); Vector3 d = to - from; Vector3 sway = new Vector3(-d.y, d.x, 0f).normalized * (26f * Mathf.Sin(MathX.Pi * v) * ((t * 100f) % 2f < 1f ? 1f : -1f)); q += sway; q.z += 56f * Mathf.Sin(MathX.Pi * v); return LkAt(q); };
            Vector3 head = at(u); V2 c = new V2(head.x, head.y); EfBegin(c, head.z);
            if (glow) EfPuff(c, head.z, 12f * size, LkGold.WithAlpha(0.6f));
            else
            {
                Vector3 was = head;
                for (int i = 1; i <= 9; i++) { float v = u - 0.028f * i; if (v < 0f) break; Vector3 q = at(v); float k = 1f - i / 10f; EfBar(was, q, 3.6f * size * k, 2.8f * size * k, LkGold.WithAlpha(0.85f * k), LkGold.WithAlpha(0.7f * k)); was = q; }
                EfBall(c, head.z, 3.6f * size, LkGold, 10); EfBall(c, head.z + 0.5f, 1.9f * size, LkWhite, 8);
            }
            EfEnd();
        }

        /// The spin's end: a last spray of light off the raised blade.
        public void LkFountain(Func<float, Vector3> at, float t, bool glow)
        {
            float a = LkAge(t); if (a < 0f || a > 0.7f) return; Vector3 w = LkAt(at(LkT)); V2 c = new V2(w.x, w.y); EfBegin(c, 80f);
            for (int i = 0; i < 26; i++) { float g = i * 2.4f, v = a / (0.5f + 0.2f * Mathf.Abs(EfNoise(i))); if (v >= 1f) continue; float r = (18f + 34f * Mathf.Abs(EfNoise(i * 3))) * v, z = 86f + 70f * v - 90f * v * v; V2 q = c + V2.FromAngle(g) * r; EfBall(q, z, (glow ? 4.5f : 2.1f) * (1f - v), glow ? LkGold.WithAlpha(0.5f * (1f - v)) : LkWarm.WithAlpha(1f - v), 6); }
            if (glow && a < 0.25f) EfPuff(c, 86f, 30f, LkWarm.WithAlpha(0.6f * (1f - a / 0.25f)));
            EfEnd();
        }

        /// A shaft of sunlight falling on a spot: it comes down from above, stands, and thins away.
        public void LkShaft(Vector3 px, float r, float t, float life, bool glow)
        {
            float a = LkAge(t); if (a < -0f || a >= life) return; V2 c = Lk2(LkAt(px)); float fall = Mathf.Clamp01(a / 0.06f), thin = 1f - KnUp(Mathf.Clamp01((a - life * 0.4f) / (life * 0.6f))), high = 460f, foot = high * (1f - fall);
            EfBegin(c, 40f);
            Vector3 bot = new Vector3(c.X, c.Y, Mathf.Max(2f, foot)), top = new Vector3(c.X, c.Y, high); float wide = r * 1.5f * (0.45f + 0.55f * thin) * (a < 0.12f ? 1f + 0.35f * (1f - a / 0.12f) : 1f);
            if (glow) { EfBar(bot, top, wide * 1.15f, wide * 0.7f, LkGold.WithAlpha(0.22f * thin), LkGold.WithAlpha(0f)); if (fall >= 1f) EfPuff(c, 8f, r * 1.1f, LkWarm.WithAlpha(0.45f * thin)); EfEnd(); return; }
            EfBar(bot, top, wide, wide * 0.65f, LkGold.WithAlpha(0.3f * thin), LkGold.WithAlpha(0f));
            EfBar(bot, top, wide * 0.55f, wide * 0.32f, LkWarm.WithAlpha(0.42f * thin), LkWarm.WithAlpha(0f));
            EfBar(bot, new Vector3(c.X, c.Y, high * 0.7f), wide * 0.2f * thin, wide * 0.1f, LkWhite.WithAlpha(0.85f * thin), LkWhite.WithAlpha(0f));
            if (fall >= 1f)
            {
                EfPuff(c, 3f, r * 0.9f, LkWarm.WithAlpha(0.3f * thin)); EfWave(c, r * (0.85f + 0.15f * KnUp(a / 0.2f)), 13f * thin + 2f, LkGold.WithAlpha(0.9f * thin)); EfWave(c, r * 0.55f, 7f * thin + 1f, LkWhite.WithAlpha(0.6f * thin));
                for (int i = 0; i < 16; i++) { float f = Mathf.Repeat(a * 1.6f + i * 0.383f, 1f), g = i * 2.4f + a * 2f, rr = r * (0.25f + 0.7f * Mathf.Abs(EfNoise(i * 7))); EfBall(c + V2.FromAngle(g) * rr, 4f + 110f * f, 1.9f * (1f - f), LkWarm.WithAlpha(thin * Mathf.Sin(MathX.Pi * f)), 6); }
            }
            EfEnd();
        }

        /// Where the column is about to fall.
        public void LkTelegraph(Vector3 px, float r, float from, float to, bool glow)
        {
            if (LkT < from || LkT >= to || glow) return; float u = (LkT - from) / (to - from); V2 c = Lk2(LkAt(px)); EfBegin(c, 3f);
            EfWave(c, r, 5f, LkGold.WithAlpha(0.35f + 0.4f * u)); EfWave(c, r * u, 8f, LkWarm.WithAlpha(0.55f)); EfEnd();
        }

        /// A glint at the raised point.
        public void LkGlint(Func<float, Vector3> at, float from, float to, bool glow)
        {
            if (LkT < from || LkT >= to) return; float u = (LkT - from) / (to - from), k = Mathf.Sin(MathX.Pi * Mathf.Min(1f, u * 1.1f)); Vector3 w = LkAt(at(LkT)); V2 c = new V2(w.x, w.y); EfBegin(c, w.z);
            if (glow) { EfPuff(c, w.z, 26f * k, LkGold.WithAlpha(0.6f)); }
            else for (int i = 0; i < 4; i++) { float g = i * MathX.Pi / 2f + LkReal * 3f, len = (i % 2 == 0 ? 30f : 18f) * k; EfBar(w, w + new Vector3(Mathf.Cos(g) * len, 0f, Mathf.Sin(g) * len), 4f * k, 0.3f, LkWhite, LkWarm.WithAlpha(0f)); EfBar(w, w - new Vector3(Mathf.Cos(g) * len, 0f, Mathf.Sin(g) * len), 4f * k, 0.3f, LkWhite, LkWarm.WithAlpha(0f)); }
            EfEnd();
        }

        /// The sword in the air by itself: its grip's end at `at`, pointing `dir`; `ghost`: made of light.
        void LkSword(Vector3 at, Vector3 dir, float alpha, bool ghost)
        {
            Vector3 w = LkAt(at); float h = Mathf.Sqrt(dir.x * dir.x + dir.y * dir.y), bearing = h < 0.001f ? 0f : Mathf.Atan2(dir.y, dir.x), slope = dir.z / Mathf.Max(0.02f, h);
            wpHot = ghost ? new Rgba(1f, 0.9f, 0.55f, 0.75f) : LkWarm.WithAlpha(0.45f);
            WpLoose("Lightbringer", new V2(w.x, w.y), bearing, w.z, alpha, 0.86f, 0f, slope, null, 0f, LkGold);
            wpHot = default(Rgba);
        }

        /// The sword flipped in the air: from a grip at `from` pointing `way`, to be caught with its middle at `to` after turning to `turn` (rad, up from ahead).
        public void LkToss(float t0, float t1, Vector3 from, Vector3 way, Vector3 to, float turn, float high, bool glow)
        {
            if (glow || LkT < t0 || LkT >= t1) return;
            float u = (LkT - t0) / (t1 - t0), start = Mathf.Atan2(way.z, way.x), g = Mathf.Lerp(start, turn, u * u * (3f - 2f * u) * 0.3f + u * 0.7f);
            Vector3 dir = new Vector3(Mathf.Cos(g), 0f, Mathf.Sin(g)), c = Vector3.Lerp(from + way * 25f, to, u) + new Vector3(0f, 0f, high * Mathf.Sin(MathX.Pi * u));
            LkSword(c - dir * 25f, dir, 1f, false);
            EfBegin(Lk2(LkAt(c)), c.z);
            for (int i = 0; i < 10; i++) { float a = g - 0.16f * (i + 1), b = g - 0.16f * i, k = 1f - i / 10f; EfBar(LkAt(c + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 30f), LkAt(c + new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b)) * 30f), 4f * k, 4f * k, LkWarm.WithAlpha(0.45f * k), LkWarm.WithAlpha(0.45f * k)); }
            EfEnd();
        }

        /// The bell: rings of gold rolling out over the floor, chimes rising off the hilt.
        public void LkToll(Vector3 px, float t, float r, int rings, bool glow)
        {
            float a = LkAge(t); if (a < 0f || a > 1f) return; V2 c = Lk2(LkAt(px)); EfBegin(c, 8f);
            for (int i = 0; i < rings; i++)
            {
                float v = (a - 0.09f * i) / 0.55f; if (v < 0f || v >= 1f) continue; float rr = r * KnUp(v), fade = 1f - v;
                if (glow) EfWave(c, rr, 16f * fade + 2f, LkGold.WithAlpha(0.45f * fade));
                else { EfWave(c, rr, (rings > 2 ? 24f : 17f) * fade + 3f, LkGold.WithAlpha(0.85f * fade), 56, 0f, MathX.Tau, 0.1f); EfWave(c, rr * 0.94f, 7f * fade + 1f, LkWhite.WithAlpha(0.85f * fade), 56, 0f, MathX.Tau, 0.1f); }
            }
            for (int i = 0; i < 3; i++)  // the chime: thin hoops rising off the hilt
            {
                float v = (a - 0.08f * i) / 0.45f; if (v < 0f || v >= 1f || glow) continue; float rr = 8f + 30f * KnUp(v) * (0.6f + 0.2f * rings), z = 10f + 62f * KnUp(v) + 6f * i; Vector3 was = Vector3.zero;
                for (int j = 0; j <= 22; j++) { float g = j * MathX.Tau / 22f; Vector3 q = new Vector3(c.X + Mathf.Cos(g) * rr, c.Y + Mathf.Sin(g) * rr, z); if (j > 0) EfBar(was, q, 2.2f * (1f - v), 2.2f * (1f - v), LkWarm.WithAlpha(0.9f * (1f - v)), LkWarm.WithAlpha(0.9f * (1f - v))); was = q; }
            }
            EfEnd();
        }

        /// Wings of light off the knight's back while it leaps.
        public void LkWings(Func<float, Vector3> at, float from, float to, bool glow, float off = -1f)
        {
            float k = Mathf.Clamp01((LkT - from) / 0.08f) * (1f - Mathf.Clamp01((LkT - to) / 0.16f)); if (k <= 0.02f) return;
            float u = Mathf.Clamp01((LkT - 0.26f) / 0.34f), up = off >= 0f ? off : 54f * Mathf.Sin(MathX.Pi * u), flap = Mathf.Sin((LkT - from) * 16f);
            Vector3 b = LkAt(at(LkT) + new Vector3(-6f, 0f, 38f + up)); V2 c = new V2(b.x, b.y); EfBegin(c, b.z);
            for (int side = -1; side <= 1; side += 2) for (int i = 0; i < 6; i++)
            {
                float open = (0.3f + 0.2f * i + 0.22f * flap) , len = (62f - 6f * i) * k;
                Vector3 d = new Vector3(-0.34f - 0.1f * i, side * Mathf.Cos(open - 0.55f), 0.95f - 0.27f * i + 0.3f * flap).normalized, tip = b + d * len, mid = b + d * (len * 0.5f) + new Vector3(0f, 0f, 7f);
                if (tip.z < 2f) tip.z = 2f;
                if (glow) EfBar(b, tip, 12f * k, 3f, LkGold.WithAlpha(0.25f * k), LkGold.WithAlpha(0f));
                else { EfBar(b, mid, 3f, 7.5f * k, LkWhite.WithAlpha(0.9f * k), LkWarm.WithAlpha(0.8f * k)); EfBar(mid, tip, 7.5f * k, 0.5f, LkWarm.WithAlpha(0.8f * k), LkGold.WithAlpha(0.15f * k)); }
            }
            EfEnd();
        }

        /// Knighted: a little crown of light over their head, and a ring round their feet, while it lasts.
        public void LkKnighted(Vector3 px, float from, bool glow)
        {
            float a = LkAge(from); if (a < 0f) return; float k = Mathf.Clamp01(a / 0.2f); V2 c = Lk2(LkAt(px)); EfBegin(c, 4f);
            EfWave(c, 24f + 2f * Mathf.Sin(LkReal * 6f), glow ? 14f : 8f, LkGold.WithAlpha((glow ? 0.25f : 0.6f) * k));
            if (!glow)
            {
                float z = 80f + 2f * Mathf.Sin(LkReal * 4f), w = 11f; Vector3 o = new Vector3(c.X, c.Y, z);
                var pts = new[] { new Vector3(-w, 0f, 0f), new Vector3(-w, 0f, 10f), new Vector3(-w * 0.45f, 0f, 4f), new Vector3(0f, 0f, 13f), new Vector3(w * 0.45f, 0f, 4f), new Vector3(w, 0f, 10f), new Vector3(w, 0f, 0f), new Vector3(-w, 0f, 0f) };
                for (int i = 0; i + 1 < pts.Length; i++) EfBar(o + pts[i] * k, o + pts[i + 1] * k, 3.2f, 3.2f, LkGold, LkGold);
            }
            else EfPuff(c, 86f, 18f, LkGold.WithAlpha(0.4f * k));
            EfEnd();
        }

        /// The Guardian Blade: thrown from the knight, then by its ally: circling them point down, snapping to meet each shot, and one great cut round them.
        public void LkGuardian(Vector3 ally, Vector3[] stops, List<LightMock.Shot_> shots, float slash, bool glow)
        {
            const float leave = 0.36f, arrive = 0.66f; if (LkT < leave) return;
            Func<float, KeyValuePair<Vector3, Vector3>> pose = t =>
            {
                Func<float, Vector3> orbit = x => ally + new Vector3(Mathf.Cos(3.1f + (x - arrive) * 3.4f) * 31f, Mathf.Sin(3.1f + (x - arrive) * 3.4f) * 31f, 52f + 3f * Mathf.Sin(x * 7f));
                if (t < arrive)
                {
                    float u = Mathf.Clamp01((t - leave) / (arrive - leave)), spin = u * MathX.Tau * 2.5f; Vector3 p = Vector3.Lerp(new Vector3(24f, 4f, 40f), orbit(arrive), u) + new Vector3(0f, 0f, 44f * Mathf.Sin(MathX.Pi * u));
                    Vector3 d = new Vector3(Mathf.Cos(spin), Mathf.Sin(spin), -0.05f - 0.95f * u * u).normalized; return new KeyValuePair<Vector3, Vector3>(p - d * 24f, d);
                }
                Vector3 at = orbit(t), dir = new Vector3(0f, 0f, -1f);
                foreach (var s in shots)
                {
                    float w = Mathf.Clamp01(1f - Mathf.Abs(t - s.To) / 0.13f); if (w <= 0f) continue; Vector3 side = new Vector3(-(s.B - ally).y, (s.B - ally).x, 0f).normalized;
                    float swat = Mathf.Clamp((t - s.To) / 0.09f, -1f, 1f); Vector3 want = s.B + (s.B - ally).normalized * 4f + side * (30f * swat), way = (side * -1f + new Vector3(0f, 0f, 0.35f)).normalized;
                    float e = w * w * (3f - 2f * w); at = Vector3.Lerp(at, want - way * 26f, e); dir = Vector3.Lerp(dir, way, e).normalized;
                }
                float c = (t - (slash - 0.16f)) / 0.32f;
                if (c > 0f && c < 1f)
                {
                    float g = -2.4f + c * c * (3f - 2f * c) * MathX.Tau, e = Mathf.Clamp01(Mathf.Min(c, 1f - c) * 6f); Vector3 o = new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0f);
                    at = Vector3.Lerp(at, ally + o * 16f + new Vector3(0f, 0f, 30f), e); dir = Vector3.Lerp(dir, o, e).normalized;
                }
                return new KeyValuePair<Vector3, Vector3>(at, dir.normalized);
            };
            var now = pose(LkT);
            if (!glow) LkSword(now.Key, now.Value, 0.92f, true);
            V2 oc = Lk2(LkAt(now.Key)); EfBegin(oc, now.Key.z);
            var tipWas = now.Key + now.Value * 46f;
            for (int i = 1; i <= 8; i++) { float t = LkT - 0.014f * i; if (t < leave) break; var p = pose(t); Vector3 tip = p.Key + p.Value * 46f; float k = 1f - i / 9f; EfBar(LkAt(tipWas), LkAt(tip), (glow ? 14f : 6f) * k, (glow ? 14f : 6f) * k, LkGold.WithAlpha((glow ? 0.25f : 0.55f) * k), LkGold.WithAlpha((glow ? 0.25f : 0.55f) * k)); tipWas = tip; }
            if (glow) EfPuff(oc, now.Key.z - 8f, 26f, LkGold.WithAlpha(0.35f));
            EfEnd();
            if (LkT > arrive) { V2 c = Lk2(LkAt(ally)); EfBegin(c, 3f); EfWave(c, 40f, glow ? 8f : 4f, LkGold.WithAlpha(glow ? 0.2f : 0.45f)); EfEnd(); }
            float s2 = LkAge(slash - 0.04f);
            if (s2 >= 0f && s2 < 0.35f) { V2 c = Lk2(LkAt(ally)); EfBegin(c, 26f); float v = s2 / 0.35f; EfWave(c, 30f + 34f * KnUp(v), glow ? 20f : 10f, (glow ? LkGold : LkWhite).WithAlpha((glow ? 0.5f : 0.85f) * (1f - v)), 40, 0f, MathX.Tau, 0.6f, 22f); EfEnd(); }
        }

        /// A sun bursting over the raised blade: a disc and its rays, and the flash rolling out.
        public void LkSun(Vector3 px, float t, float r, bool glow)
        {
            float a = LkAge(t); if (a < 0f || a > 1.1f) return; Vector3 w = LkAt(px); V2 c = new V2(w.x, w.y); float grow = KnUp(a / 0.12f), fade = 1f - Mathf.Clamp01((a - 0.45f) / 0.65f);
            EfBegin(c, w.z);
            if (glow) { EfPuff(c, w.z, 74f * grow * fade, LkGold.WithAlpha(0.7f)); if (a < 0.2f) EfPuff(c, w.z, 170f * (a / 0.2f), LkWarm.WithAlpha(0.75f * (1f - a / 0.2f))); }
            else
            {
                for (int i = 0; i < 16; i++) { float g = i * MathX.Tau / 16f + a * 0.9f, len = (i % 2 == 0 ? 100f : 60f) * grow * fade; Vector3 d = new Vector3(Mathf.Cos(g), 0f, Mathf.Sin(g)), from = w + d * (18f * grow), to = w + d * (18f + len); if (to.z < 4f) to.z = 4f; EfBar(from, to, 7f * fade, 0.3f, LkWarm.WithAlpha(0.9f * fade), LkGold.WithAlpha(0f)); }
                EfBall(c, w.z, 17f * grow * fade, LkGold, 20); EfBall(c, w.z + 1f, 11f * grow * fade, LkWhite, 16);
            }
            EfEnd();
            V2 floor = Lk2(LkAt(Vector3.zero)); float v = a / 0.45f; if (v >= 1f) return; EfBegin(floor, 8f);
            EfWave(floor, r * KnUp(v), (glow ? 34f : 26f) * (1f - v) + 4f, (glow ? LkGold : LkWhite).WithAlpha((glow ? 0.5f : 0.8f) * (1f - v)), 56);
            EfEnd();
        }

        /// The Sunpath on the floor: its bed, its two edges and chevrons running along it.
        public void LkRoad(Vector3 a, Vector3 b, float t, float grow, float wide)
        {
            float age = LkAge(t); if (age < 0f) return; float u = KnUp(Mathf.Clamp01(age / grow)), fade = 1f - Mathf.Clamp01((LkT - 2.15f) / 0.25f);
            V2 p = Lk2(LkAt(a)), q = Lk2(LkAt(Vector3.Lerp(a, b, u))), d = Lk2(b - a).Normalized(), s = d.Orthogonal();
            Line(p, q, wide, LkDeep.WithAlpha(0.3f * fade)); Line(p, q, wide * 0.6f, LkGold.WithAlpha(0.26f * fade));
            Line(p + s * (wide / 2f), q + s * (wide / 2f), 2.4f, LkWarm.WithAlpha(0.95f * fade)); Line(p - s * (wide / 2f), q - s * (wide / 2f), 2.4f, LkWarm.WithAlpha(0.95f * fade));
            float len = (q - p).Length;
            for (float x = Mathf.Repeat(LkReal * 90f, 34f); x < len - 8f; x += 34f) { V2 m = p + d * x; Line(m - d * 7f + s * 11f, m + d * 3f, 3f, LkWhite.WithAlpha(0.55f * fade)); Line(m - d * 7f - s * 11f, m + d * 3f, 3f, LkWhite.WithAlpha(0.55f * fade)); }
        }

        public void LkRoadLight(Vector3 a, Vector3 b, float t, float grow, float wide, bool glow)
        {
            float age = LkAge(t); if (age < 0f) return; float u = KnUp(Mathf.Clamp01(age / grow)), fade = 1f - Mathf.Clamp01((LkT - 2.15f) / 0.25f); Vector3 d = b - a, s = new Vector3(-d.y, d.x, 0f).normalized;
            for (int i = 0; i < 34; i++)
            {
                float x = Mathf.Repeat(i * 0.618f, 1f); if (x > u) continue; float f = Mathf.Repeat(LkReal * 1.3f + i * 0.383f, 1f); Vector3 q = LkAt(a + d * x + s * (wide * 0.5f * EfNoise(i * 3 + 1))); V2 c = new V2(q.x, q.y); EfBegin(c, 8f);
                if (glow) EfPuff(c, 4f + 34f * f, 6f, LkGold.WithAlpha(0.3f * fade * Mathf.Sin(MathX.Pi * f))); else EfBall(c, 4f + 34f * f, 1.7f * (1f - f), LkWarm.WithAlpha(fade * Mathf.Sin(MathX.Pi * f)), 6); EfEnd();
            }
            if (age < grow + 0.05f) { Vector3 q = LkAt(a + d * u); V2 c = new V2(q.x, q.y); EfBegin(c, 12f); EfPuff(c, 12f, 28f, (glow ? LkGold : LkWhite).WithAlpha(0.8f)); EfEnd(); }
        }

        /// An enemy standing on the road: it burns.
        public void LkBurn(LightMock.Foe f, float from, bool glow)
        {
            if (LkT < from || LkT > 2.2f) return; Vector3 w = LkAt(f.At(LkT)); V2 c = new V2(w.x, w.y); EfBegin(c, 16f);
            for (int i = 0; i < 9; i++) { float v = Mathf.Repeat(LkReal * 1.8f + i * 0.37f, 1f); V2 q = c + V2.FromAngle(i * 2.4f) * (9f * (1f - v * 0.5f)); float z = 6f + 44f * v; if (glow) EfPuff(q, z, 8f * (1f - v), LkDeep.WithAlpha(0.4f * (1f - v))); else EfBall(q, z, 3.2f * (1f - v), LkGold.Mix(LkRed, v), 6); }
            EfEnd();
        }

        /// The light the knight leaves running the road.
        public void LkStreak(Func<float, Vector3> at, float from, float to, bool glow)
        {
            float left = Mathf.Clamp01((LkT - from) / 0.08f) * (1f - Mathf.Clamp01((LkT - to) / 0.14f)); if (left <= 0.02f) return;
            for (int k = -1; k <= 1; k++) for (int i = 1; i <= 9; i++)
            {
                float t0 = Mathf.Max(from, LkT - 0.024f * i), t1 = Mathf.Max(from, LkT - 0.024f * (i - 1)); if (t1 <= t0) continue; float fade = (1f - i / 10f) * left; Vector3 o = new Vector3(-8f, 9f * k, 18f + 13f * Mathf.Abs(k)), a = LkAt(at(t0) + o), b = LkAt(at(t1) + o);
                EfBegin(new V2(b.x, b.y), b.z); EfBar(a, b, (glow ? 9f : 3.4f) * fade, (glow ? 9f : 3.4f) * fade, (k == 0 ? LkWarm : LkGold).WithAlpha((glow ? 0.3f : 0.75f) * fade), (k == 0 ? LkWarm : LkGold).WithAlpha((glow ? 0.3f : 0.75f) * fade)); EfEnd();
            }
        }
    }
}
