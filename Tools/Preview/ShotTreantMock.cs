using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// TREANTCLIP=<id>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d; treantmock.sh runs it, 3 players): a move of the Treant Rod's rework acted out by the real figures, rod, Treant, allies and enemies
// in the real arena (TreantMocks below); `today` and `today-alt` are the ones in the game, played by the game. A mockup: nothing else is played by the game's rules, no damage or healing is
// dealt; Docs/TreantRodRework.md says what each is. It borrows the Lightbringer mockup's stage (ShotLightMock.cs: foes, allies, hits, the clock). treantmock.sh compiles copies of a few of
// the game's files that ask this one first, so the game has nothing of it.
static partial class Shot {
  static bool TreantClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("TREANTCLIP"); if (env == null) return false;
    var inv = CultureInfo.InvariantCulture; var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1; NetPeer.PeerTimeout = 1e9;  // (drawing is slower than real time)
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    var g = host.Game; g.Bot = false; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    bool today = q[0].StartsWith("today"), alt = q[0] == "today-alt"; var w = today ? null : TreantMocks.Of(q[0]); var m = w == null ? null : w.M; V2 home = new V2(620f, 520f);
    me.Kit = Kit.Summoner; me.Role = Role.Healer; foreach (var pl in g.Players.Values) pl.Stats = new Stats(); me.Def = Defs.Get(Role.Healer); me.Weapon = Defs.WeaponOf(WeaponId.TreantRod); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f;
    foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    var allies = g.Players.Values.Where(p => p != me).OrderBy(p => p.Id).Take(2).ToList();
    foreach (var a in allies) { a.Kit = Kit.Soldier; a.Role = Role.Tank; a.Def = Defs.Get(a.Role); a.Weapon = Defs.Weapon(a.Role, a.Kit, 0); a.MaxHp = a.Hp = 200f; a.Aim = 0f; foreach (var sl in a.Slots) sl.Id = AbilityId.None; }
    var spots = TreantMocks.Friends.Select(LightMocks.XY).ToArray(); var hp0 = new[] { 0.4f, 0.5f };
    var foes = new List<Enemy>(); Func<EnemyType, V2, Enemy> put = (type, at) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; return e; };
    if (today) foreach (var at in TreantMocks.Crowd) foes.Add(put(EnemyType.Grunt, home + LightMocks.XY(at))); else foreach (var f in m.Foes) foes.Add(put(f.Type, home + LightMocks.XY(f.At(0f))));
    V2 away = new V2(1560f, 860f); var far = put(EnemyType.Brute, away);  // (the fight goes on)
    float zoom = float.Parse(Environment.GetEnvironmentVariable("LKZOOM") ?? (m == null ? "3.3" : m.Zoom.ToString(inv)), inv); V2 look = m == null ? TreantMocks.Look : m.Look;
    int len = q.Length > 3 ? int.Parse(q[3]) : today ? (alt ? 130 : 108) : Mathf.RoundToInt(m.RealLen * 60f), from = q.Length > 2 ? int.Parse(q[2]) : 0, n = 0, warm = today ? 90 : 40;
    var steps = new List<string>(); var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(1275f, 5f, 0f); set("aimLine", false);
    var rattle = typeof(ArenaApp).GetMethod("Rattle", f2); var replant = typeof(Game).GetMethod("HostReplant", inst); float was = -1f; bool label = Environment.GetEnvironmentVariable("LKLABEL") == "1";
    ArenaApp.LkHome = home; ArenaApp.TrNow = w;
    for (int i = -warm; i < len; i++) {
      float real = Mathf.Max(0f, i / 60f), t = today ? real : m.Script(real); ArenaApp.LkT = t; ArenaApp.LkReal = real;
      g.State = MatchState.Fighting; me.Hp = me.MaxHp; me.InvulnT = 9f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); if (!today) { me.FireCd = 1f; g.Bullets.Clear(); g.Effects.Clear(); g.Zones.Clear(); }
      foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
      bool fire = today && !alt && i >= 6; HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(240f, 0f), Fire = fire };
      me.Pos = me.Disp = home + (today ? V2.Zero : LightMocks.XY(m.Base(t)));
      for (int k = 0; k < allies.Count; k++) { var a = allies[k]; a.Pos = a.Disp = home + (today ? spots[k] : LightMocks.XY(m.Allies[k].At(t))); if (!today) a.Hp = a.MaxHp * w.Health(k, t); else if (i <= 0) a.Hp = a.MaxHp * hp0[k]; a.FireCd = 9f; a.InvulnT = 0f; }
      var tree = g.Minions.Values.FirstOrDefault(x => x.Kind == MinionKind.Treant && x.Owner == me.Id);
      if (tree != null && (!today || i < 0)) tree.Pos = tree.Disp = home + LightMocks.XY(today ? TreantMocks.Spot : w.Tree(t).At);
      if (alt && i == 14) { me.ReplantReadyAt = 0f; replant.Invoke(g, new object[] { me, home + new V2(165f, 0f) }); }
      if (!today) {
        foreach (var e in foes) e.Pos = e.Disp = away;  // (out of its way while the game plays its frame)
        if (i > 0) { foreach (var v in m.Hits) if (m.Real(v.T) > was && m.Real(v.T) <= real && v.Shake > 0f) rattle.Invoke(app, new object[] { v.Shake, 0.22f }); foreach (var v in m.Slams) if (m.Real(v.T) > was && m.Real(v.T) <= real && v.Shake > 0f) rattle.Invoke(app, new object[] { v.Shake, 0.22f }); was = real; }
      } else foreach (var e in foes) { e.FireT = 99f; e.Hp = e.MaxHp; }
      Step(host); me.InvulnT = 0f; me.Flash = 0f; me.Aim = 0f; far.Pos = far.Disp = away; far.FireT = 99f;
      for (int k = 0; k < allies.Count; k++) { var a = allies[k]; a.Aim = 0f; a.Flash = 0f; a.Disp = a.Pos = home + (today ? spots[k] : LightMocks.XY(m.Allies[k].At(t))); if (!today) a.Hp = a.MaxHp * w.Health(k, t); }
      if (today) { foreach (var e in foes) e.Disp = e.Pos; me.Disp = me.Pos = home; if (tree != null) tree.Disp = tree.Pos; }
      else {
        me.Pos = me.Disp = home + LightMocks.XY(m.Base(t)); g.Bullets.Clear();
        if (tree != null) { tree.Pos = tree.Disp = home + LightMocks.XY(w.Tree(t).At); tree.SeedCd = 9f; }
        for (int k = 0; k < foes.Count; k++) {
          var e = foes[k]; var f = m.Foes[k]; var at = w.FoeAt(f, t); e.Pos = e.Disp = home + LightMocks.XY(at); e.Hp = e.MaxHp; e.FireT = 99f; e.FrozenT = e.FrostChillT = e.IceT = e.SlowT = 0f; e.StunT = f.Stunned(t) && !w.Back(t) ? 0.2f : 0f; e.Flash = 0f;
          ArenaApp.LkLifts[e.Id] = at.z; e.AirFrom = 0f; e.AirMax = 0.6f; e.AirT = at.z > 3f ? 0.3f : 0f;
          foreach (float b in f.Struck) if (t >= b && real - m.Real(b) < 0.09f) e.Flash = 0.1f;
        }
        g.Effects.Clear(); g.Zones.Clear();
      }
      ArenaApp.LkBarsOf.Clear(); foreach (var a in allies) ArenaApp.LkBarsOf.Add(new KeyValuePair<V2, float>(a.Pos, a.Hp / a.MaxHp));
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); set("camZoom", zoom); set("camFocus", home + look - new V2(lean.X, -lean.Y)); set("trauma", 0f);
      if (i >= from && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(label ? t.ToString("0.00") : ""); }
      else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    /// A move of the mockup: the Lightbringer mockup's stage (foes, allies, hits; px from where you stand: x ahead, y to your right, z up), your body's clip (SummonerMoves.cs's words) and
    /// the Treant's own doings. `Loop`: a step of the chain, so everyone is back where they began by its end.
    public sealed class TreantMock
    {
        public readonly LightMock M = new LightMock(); internal ArenaApp.KtClip Body; public bool Loop, Tether = true;
        public Func<float, Pose> Tree = t => new Pose(); public Action<ArenaApp> Roots = a => { }, Floor = a => { }; public Action<ArenaApp, bool> Fx = (a, glow) => { };
        public struct Pose { Vector3? at; float? face; public Vector3 At { get { return at ?? TreantMocks.Spot; } set { at = value; } } public float Face { get { return face ?? MathX.Pi / 2f; } set { face = value; } } public float Raise, Slam, Lean, Up, Walk, WR, WL, Glow; public Vector3 HR, HL; }
        float Home(float t) { if (!Loop) return 0f; float u = Mathf.Clamp01((t - (M.Len - 0.42f)) / 0.4f); return u * u * (3f - 2f * u); }
        public bool Back(float t) => Loop && t > M.Len - 0.42f;
        public Vector3 FoeAt(LightMock.Foe f, float t) { Vector3 p = f.At(t); float k = Home(t); return k <= 0f ? p : Vector3.Lerp(p, f.At(0f), k); }
        public float Health(int i, float t) { var a = M.Allies[i]; return Mathf.Lerp(a.Health(t), a.Hp, Loop ? Mathf.Clamp01((t - (M.Len - 0.12f)) / 0.12f) : 0f); }
    }

    public static class TreantMocks
    {
        static Vector3 V(float x, float y, float z = 0f) => new Vector3(x, y, z);
        static float S(float t, float a, float b) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }
        static float L(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
        static float Out(float t, float a, float b) { float u = 1f - L(t, a, b); return 1f - u * u * u; }
        static float Hump(float t, float a, float b, float c, float d) => S(t, a, b) * (1f - S(t, c, d));
        static Vector3 Dir(float a, float r, float z = 0f) => new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);

        public static readonly Vector3 Spot = V(34f, -84f);                                                      // the Treant
        public static readonly Vector3[] Friends = { V(62f, 32f), V(-36f, 56f) };                                  // the allies
        public static readonly Vector3[] Crowd = { V(118f, -12f), V(150f, 14f), V(190f, -10f), V(228f, 8f), V(126f, 48f), V(138f, -52f) };
        public static readonly V2 Look = new V2(108f, -22f);

        const string Guard = "h 0 14 12 24|b 0 2 74|l 0 6 -13 21|c 0 1.5|n 0 6|w 0 8|R 0 -3 6|L 0 4 -6";

        public static TreantMock Of(string id) { var w = Make(id); w.M.Hits.Sort((a, b) => a.T.CompareTo(b.T)); w.M.Slams.Sort((a, b) => a.T.CompareTo(b.T)); w.M.Done(); return w; }

        static TreantMock New(float len, string body, bool loop, bool crowd = true)
        {
            var w = new TreantMock { Loop = loop, Body = new ArenaApp.KtClip(body) }; var m = w.M; m.Len = len; m.Zoom = 3.3f; m.Look = Look;
            if (crowd) foreach (var c in Crowd) m.Foes.Add(new LightMock.Foe { Stand = c });
            m.Allies.Add(new LightMock.Ally { Stand = Friends[0], Hp = 0.4f }); m.Allies.Add(new LightMock.Ally { Stand = Friends[1], Hp = 0.5f }); return w;
        }
        static void Heal(TreantMock w, int i, float t, float amount, bool big = false) => w.M.Allies[i].Heals.Add(new LightMock.Heal { T = t, Amount = amount, Big = big });
        static void Hit(TreantMock w, LightMock.Foe f, float t, Vector3 go, float up, float size = 1f, float stop = 0.014f, float shake = 2f, float dur = 0.32f, float stun = 0f)
        {
            var p = f.At(t); w.M.Knock(f, t, go, up, dur, stun); w.M.Hits.Add(new LightMock.Hit { T = t, At = V(p.x, p.y, 24f), Size = size, Dir = Mathf.Atan2(go.y, go.x), Stop = stop, Shake = shake });
        }
        static void Slam(TreantMock w, float t, Vector3 at, float r, float shake, float stop) => w.M.Slams.Add(new LightMock.Slam { T = t, At = at, R = r, Shake = shake, Stop = stop });
        static void Ring(TreantMock w, float t, Vector3 at, float r, float push, float up, float stun)
        {
            foreach (var f in w.M.Foes) { var p = f.At(t); Vector3 d = V(p.x - at.x, p.y - at.y); float l = Mathf.Max(1f, d.magnitude); if (l > r + 10f || p.z > 12f) continue; float near = 1f - 0.4f * l / r; Hit(w, f, t + 0.05f * l / r + 0.002f, d / l * (push * near), up * near, 1f, 0.005f, 1.5f, 0.5f, stun); }
        }

        /// The whip crack every lash starts with, over by `rest`.
        static string Crack(float rest) => "h 0 14 12 24,.1 4 15 45,.16 21 7 38,.2 25 4 25,.36 24 4 24,.52 12 11 32,R 14 12 24|b 0 2 74,.1 8 126,.16 0 34,.2 -6 -10,.36 -6 -8,.52 6 70,R 2 74|l 0 6 -13 21,.1 18 -9 32,.2 -5 -15 26,.36 -5 -16 27,.6 10 -12 24,R 6 -13 21"
            .Replace("R", rest.ToString(CultureInfo.InvariantCulture)) + ("|c 0 1.5,.1 0,.2 8,.36 7,.6 1.5|n 0 6,.1 -10,.2 34,.36 28,.6 2,X 6|w 0 8,.1 30,.2 -28,.36 -24,.6 12,X 8|R 0 -3 6,.1 -7 7,.2 13 6,.36 12 6,.6 -3 6|L 0 4 -6,.1 7 -7,.2 -9 -7,.36 -9 -7,.6 4 -6|e 0 0,.1 .9,.2 1,.4 .5,.56 0")
            .Replace("X", rest.ToString(CultureInfo.InvariantCulture));
        /// The rod up in both hands and driven into the floor at `hit`, let go of by `rest`.
        static string Drive(float up, float hit, float rest)
        {
            Func<float, string> n = x => x.ToString("0.###", CultureInfo.InvariantCulture); string u = n(up), h = n(hit), r = n(rest), q = n(rest - 0.22f);
            return "h 0 14 12 24,U 10 6 50,H 21 2 20,Q 21 2 20,R 14 12 24|b 0 2 74,U 0 88,H 0 82,Q 0 82,R 2 74|g 0 0,.08 1,Q 1,R 0|l 0 6 -13 21,U 10 -6 44,H 18 -5 20,Q 18 -5 20,R 6 -13 21|u 0 0,U 7,H 0|c 0 1.5,U -2,H 13,Q 11,R 1.5|n 0 6,U -14,H 32,Q 26,R 6|w 0 8,U 0,H 0,Q 0,R 8|B 0 0 0,U 0 16,H 0 -6,R 0 0"
                .Replace("U", u).Replace("H", h).Replace("Q", q).Replace("R", r) + "|R 0 -3 6," + u + " -4 7," + h + " -9 9," + q + " -9 9," + r + " -3 6|L 0 4 -6," + u + " 5 -7," + h + " 11 -8," + q + " 11 -8," + r + " 4 -6|e 0 0," + u + " .8," + h + " 1," + q + " .6," + r + " 0";
        }

        static TreantMock Make(string id)
        {
            TreantMock w; LightMock m;
            switch (id)
            {
                // ---- Fire: Root Lash. Today's, as a root that stands up off the floor: it snakes out, cracks at its end, and is drawn home ----
                case "lash":
                    {
                        w = New(1.02f, Crack(0.8f), true); m = w.M;
                        Func<float, float> ext = t => Out(t, 0.14f, 0.25f) * (1f - S(t, 0.4f, 0.66f));
                        for (int i = 0; i < 4; i++) { float at = 0.17f + 0.085f * (m.Foes[i].Stand.x / 250f); Hit(w, m.Foes[i], at, V(12f, (i % 2 == 0 ? -5f : 5f)), 4f, i == 3 ? 1.25f : 0.9f); }
                        Heal(w, 0, 0.2f, 0.14f);
                        w.Tree = t => new TreantMock.Pose { Raise = Hump(t, 0.04f, 0.13f, 0.15f, 0.22f), Slam = Hump(t, 0.15f, 0.23f, 0.38f, 0.65f) };
                        w.Roots = a => { float t = ArenaApp.LkT, e = ext(t), wild = 1f - S(t, 0.2f, 0.42f); if (e > 0.02f) a.TrRoot(1, s => V(14f + 236f * e * s, Mathf.Sin(s * 9f - t * 26f) * (4f + 9f * wild) * Mathf.Sin(MathX.Pi * Mathf.Min(1f, s * 1.1f)), 5f + 15f * Mathf.Sin(MathX.Pi * s) + 9f * wild * Mathf.Sin(s * 7f - t * 22f) * s), 7f, 0.25f, true, 24); a.TrKnot(2, V(12f, 0f), e); };
                        w.Floor = a => a.TrScar(V(14f, 0f), V(240f, 0f), 0.2f, 15f, 0.5f);
                        w.Fx = (a, glow) => { a.TrBurst(V(248f, 0f, 20f), 0.25f, 1.1f, 11, glow); a.TrBurst(V(16f, 0f, 4f), 0.14f, 0.8f, 5, glow); };
                        return w;
                    }

                // ---- Fire: Bramble Sweep. The same root dragged across everything in front, from your right to your left ----
                case "sweep":
                    {
                        w = New(1.12f, "h 0 14 12 24,.14 5 19 26,.2 12 18 24,.28 22 2 24,.36 13 -14 24,.48 9 -15 25,.72 12 4 27,.9 14 12 24|b 0 2 74,.14 96 14,.2 70 4,.28 0 0,.36 -76 0,.48 -96 8,.72 -20 50,.9 2 74|l 0 6 -13 21,.14 16 2 27,.28 4 -14 25,.48 -4 -14 23,.9 6 -13 21"
                            + "|c 0 1.5,.14 7,.28 9,.48 7,.9 1.5|n 0 6,.14 4,.28 24,.48 18,.9 6|w 0 8,.14 46,.28 0,.38 -42,.5 -42,.9 8|s .12 5,.34 -6,.7 0|R 0 -3 6,.14 -8 9,.3 11 8,.52 10 8,.9 -3 6|L 0 4 -6,.14 9 -7,.3 -8 -8,.52 -8 -8,.9 4 -6|e 0 0,.1 .8,.18 1,.4 1,.56 0", true); m = w.M;
                        const float reach = 176f; Func<float, float> ang = t => Mathf.Lerp(1.25f, -1.05f, S(t, 0.19f, 0.43f)), ext = t => Out(t, 0.1f, 0.21f) * (1f - S(t, 0.46f, 0.68f));
                        Func<Vector3, float> when = p => { float a = Mathf.Atan2(p.y, p.x), r = p.magnitude; for (float t = 0.19f; t < 0.46f; t += 0.002f) if (ang(t - 0.05f * r / reach) <= a) return t; return 0.45f; };
                        foreach (var f in m.Foes) if (f.Stand.magnitude < reach + 8f) { var o = f.Stand.normalized; Hit(w, f, when(f.Stand), V(o.y * 30f + o.x * 14f, -o.x * 30f + o.y * 14f), 8f, 1f); }
                        Heal(w, 0, when(Friends[0]), 0.14f);
                        w.Tree = t => new TreantMock.Pose { Lean = 0.1f * Hump(t, 0.16f, 0.3f, 0.45f, 0.7f) };
                        w.Roots = a => { float t = ArenaApp.LkT, e = ext(t); if (e > 0.02f) a.TrRoot(1, s => Dir(ang(t - 0.05f * s * s), 13f + (reach - 13f) * e * s, 6f + 11f * Mathf.Sin(MathX.Pi * 0.75f * s) + 2f * Mathf.Sin(s * 9f - t * 20f)), 8f, 0.3f, true, 18); a.TrKnot(2, V(12f, 0f), e); };
                        w.Floor = a => a.TrFan(ang, 0.19f, 0.43f, 40f, reach);
                        w.Fx = (a, glow) => { a.TrSwathe(ang, reach, 0.19f, 0.46f, glow); a.TrBurst(Dir(-0.9f, 165f, 14f), 0.43f, 1f, 21, glow); };
                        return w;
                    }

                // ---- Fire: Rising Roots, the finisher. The rod driven down; roots burst up one after another along the line, and each breaks into flower ----
                case "rise":
                    {
                        w = New(1.7f, Drive(0.26f, 0.36f, 1.2f), true); m = w.M; Slam(w, 0.36f, V(21f, 0f), 34f, 7f, 0.06f);
                        var at = new Vector3[6]; var when = new float[6]; for (int i = 0; i < 6; i++) { at[i] = V(56f + 40f * i, i % 2 == 0 ? -9f : 9f); when[i] = 0.4f + 0.055f * i; }
                        foreach (var f in m.Foes) { int b = 0; for (int i = 1; i < 6; i++) if ((at[i] - f.Stand).magnitude < (at[b] - f.Stand).magnitude) b = i; if ((at[b] - f.Stand).magnitude < 44f) Hit(w, f, when[b] + 0.012f, V(10f, f.Stand.y * 0.35f), 44f, 1.25f, 0.02f, 4f, 0.6f, 0.2f); }
                        Heal(w, 0, 0.72f, 0.22f, true); Heal(w, 1, 0.76f, 0.22f, true);
                        w.Tree = t => new TreantMock.Pose { Raise = Hump(t, 0.1f, 0.28f, 0.3f, 0.36f), Slam = Hump(t, 0.31f, 0.38f, 0.8f, 1.15f) };
                        w.Roots = a => { float t = ArenaApp.LkT; for (int i = 0; i < 6; i++) { float g = Out(t, when[i], when[i] + 0.11f) * (1f - S(t, 1.0f + 0.03f * i, 1.24f + 0.03f * i)); a.TrThorn(10 + 4 * i, at[i], 50f + 5f * i, i % 2 == 0 ? 0.7f : -0.5f, 8f + 0.6f * i, g, i); a.TrFlower(40 + i, at[i] + V((i % 2 == 0 ? 13f : 15f) * g, (i % 2 == 0 ? 11f : -8f) * g, (50f + 5f * i) * g), Out(t, when[i] + 0.2f, when[i] + 0.4f) * g, 1f); } };
                        w.Floor = a => { a.TrScar(V(24f, 0f), V(262f, 0f), 0.37f, 20f, 1.1f); for (int i = 0; i < 6; i++) a.TrHole(at[i], when[i], 17f, 1.25f); };
                        w.Fx = (a, glow) => { a.TrWave(V(21f, 0f), 0.36f, 46f, glow); for (int i = 0; i < 6; i++) { a.TrBurst(at[i] + V(0f, 0f, 6f), when[i], 1.15f, 31 + i, glow); a.TrPollen(at[i] + V(0f, 0f, 54f), when[i] + 0.3f, 24f, 51 + i, glow); } };
                        return w;
                    }

                // ---- Fire: Forked Root. The lash splits into three on its way ----
                case "fork":
                    {
                        w = New(1.06f, Crack(0.82f), true); m = w.M; const float trunk = 84f;
                        Func<float, float> ext = t => Out(t, 0.14f, 0.28f) * (1f - S(t, 0.44f, 0.72f)); var fan = new[] { -0.46f, 0f, 0.46f };
                        foreach (var f in m.Foes) { var d = f.Stand - V(trunk, 0f); float a = Mathf.Atan2(d.y, d.x); if (d.x > 0f && d.magnitude < 150f) Hit(w, f, 0.19f + 0.08f * f.Stand.magnitude / 230f, V(12f, d.y * 0.2f), 5f, 1f); }
                        Heal(w, 0, 0.2f, 0.14f);
                        w.Tree = t => new TreantMock.Pose { Raise = Hump(t, 0.04f, 0.13f, 0.15f, 0.22f), Slam = Hump(t, 0.15f, 0.23f, 0.38f, 0.65f) };
                        w.Roots = a =>
                        {
                            float t = ArenaApp.LkT, e = ext(t), k = Mathf.Clamp01(e / 0.4f), o = Mathf.Clamp01((e - 0.4f) / 0.6f), wild = 1f - S(t, 0.24f, 0.45f); if (e < 0.02f) return;
                            Func<float, Vector3> stem = s => V(14f + (trunk - 14f) * k * s, 3f * Mathf.Sin(s * 5f - t * 18f) * s * (1f - s) * 4f * wild, 6f + 12f * s); a.TrRoot(1, stem, 8.5f, 0.75f, false, 8); a.TrKnot(2, V(12f, 0f), e); Vector3 j = stem(1f); if (o <= 0.02f) return;
                            for (int i = 0; i < 3; i++) { int n = i; Vector3 d = Dir(fan[i], 1f), side = V(-d.y, d.x); float far = (n == 1 ? 158f : 140f) * o; a.TrRoot(3 + 2 * i, s => j + d * (far * s) + side * (Mathf.Sin(s * 8f - t * 24f + n) * 9f * s * (1f - s) * 2f * (0.4f + wild)) + V(0f, 0f, 8f * Mathf.Sin(MathX.Pi * s) - 12f * s), 5.4f, 0.25f, true, 14); }
                        };
                        w.Floor = a => { a.TrScar(V(14f, 0f), V(trunk, 0f), 0.18f, 15f, 0.5f); foreach (float g in fan) a.TrScar(V(trunk, 0f), V(trunk, 0f) + Dir(g, 140f), 0.24f, 12f, 0.5f); };
                        w.Fx = (a, glow) => { a.TrBurst(V(trunk, 0f, 18f), 0.2f, 0.9f, 5, glow); for (int i = 0; i < 3; i++) a.TrBurst(V(trunk, 0f, 14f) + Dir(fan[i], i == 1 ? 158f : 140f), 0.28f, 0.8f, 61 + i, glow); };
                        return w;
                    }

                // ---- Fire: Snare and Smash. The root coils round the farthest enemy and hauls it to the Treant, which flattens it ----
                case "reel":
                    {
                        w = New(1.72f, "h 0 14 12 24,.1 4 15 45,.16 21 7 38,.2 25 4 25,.34 24 4 24,.5 2 17 34,.62 -2 18 36,.84 2 17 30,1.1 14 12 24|b 0 2 74,.1 8 126,.16 0 34,.2 -6 -10,.34 -6 -4,.5 14 80,.62 20 104,.84 14 90,1.1 2 74|l 0 6 -13 21,.1 18 -9 32,.2 -5 -15 26,.34 18 -4 26,.5 6 8 31,.62 2 10 33,.84 6 0 28,1.1 6 -13 21"
                            + "|c 0 1.5,.1 0,.2 8,.34 7,.5 9,.62 8,1.1 1.5|n 0 6,.1 -10,.2 34,.34 26,.5 -14,.62 -20,.84 -6,1.1 6|w 0 8,.1 30,.2 -28,.34 -10,.5 34,.62 40,1.1 8|R 0 -3 6,.1 -7 7,.2 13 6,.34 12 6,.5 -11 9,.84 -10 9,1.1 -3 6|L 0 4 -6,.1 7 -7,.2 -9 -7,.34 -9 -7,.5 11 -6,.84 11 -6,1.1 4 -6|e 0 0,.1 .9,.2 1,.62 1,.8 0", true); m = w.M;
                        var c = m.Foes[3]; var drop = V(84f, -58f); Vector3 from = c.Stand;
                        c.Way = new ArenaApp.KtClip("h 0 228 8 0,.28 228 8 0,.38 224 6 6,.5 176 -18 46,.6 116 -46 40,.68 88 -56 4,.72 84 -58 0,2 84 -58 0");
                        c.Struck.Add(0.27f); m.Hits.Add(new LightMock.Hit { T = 0.27f, At = V(226f, 6f, 24f), Size = 0.9f, Stop = 0.03f, Shake = 2f }); c.StunFrom = 0.3f; c.StunTo = 1.2f;
                        const float blow = 0.84f; Slam(w, blow, drop, 62f, 11f, 0.11f); Hit(w, c, blow + 0.002f, V(34f, 10f), 12f, 1.6f, 0.03f, 5f, 0.4f, 0.4f);
                        foreach (var f in m.Foes) if (f != c && (f.Stand - drop).magnitude < 66f) Hit(w, f, blow + 0.03f, (f.Stand - drop).normalized * 24f, 12f, 0.9f, 0.01f, 1.5f, 0.4f, 0.3f);
                        Heal(w, 0, 0.19f, 0.14f);
                        float look = Mathf.Atan2(drop.y - Spot.y, drop.x - Spot.x);
                        w.Tree = t => { float turn = Hump(t, 0.3f, 0.5f, 1.1f, 1.4f); return new TreantMock.Pose { Face = Mathf.Lerp(MathX.Pi / 2f, look, turn), Raise = Hump(t, 0.42f, 0.62f, 0.77f, 0.84f), Slam = Hump(t, 0.78f, blow, 1.0f, 1.3f), Lean = 0.16f * Hump(t, 0.78f, blow, 1f, 1.3f) - 0.1f * Hump(t, 0.45f, 0.65f, 0.75f, 0.84f) }; };
                        w.Roots = a =>
                        {
                            float t = ArenaApp.LkT; if (t < 0.14f || t > 1.0f) return; float e = Out(t, 0.14f, 0.26f) * (1f - S(t, 0.72f, 0.98f)), wild = 1f - S(t, 0.22f, 0.34f); Vector3 p = t < 0.72f ? c.At(t) : drop, hand = V(14f, 0f, 5f); if (e < 0.03f) return;
                            Vector3 to = Vector3.Lerp(hand, p + V(-9f, 0f, 20f), e), d = to - hand, side = V(-d.y, d.x).normalized; a.TrRoot(1, s => hand + d * s + side * (Mathf.Sin(s * 9f - t * 24f) * 10f * wild * Mathf.Sin(MathX.Pi * s)) + V(0f, 0f, 14f * Mathf.Sin(MathX.Pi * s) * (1f - 0.7f * S(t, 0.34f, 0.44f))), 6.5f, 0.45f, t < 0.26f, 22); a.TrKnot(2, V(12f, 0f), e);
                            float coil = S(t, 0.25f, 0.33f) * (1f - S(t, 0.72f, 0.8f)); if (coil > 0.05f) a.TrRoot(5, s => p + Dir(3.3f + s * coil * 13f, 15f, 12f + 20f * s), 3.4f, 0.6f, false, 24);
                        };
                        w.Floor = a => { a.TrScar(V(14f, 0f), V(222f, 6f), 0.2f, 13f, 0.5f); a.TrHole(drop, blow, 40f, 0.7f); };
                        w.Fx = (a, glow) => { a.TrBurst(V(226f, 6f, 22f), 0.27f, 0.9f, 71, glow); a.TrWave(drop, blow, 66f, glow); a.TrBurst(drop + V(0f, 0f, 6f), blow, 1.6f, 73, glow); };
                        return w;
                    }

                // ---- Fire: Treant's Fist, a finisher. The Treant punches down into the floor, and its fist comes up under them ----
                case "fist":
                    {
                        w = New(1.9f, Drive(0.3f, 0.42f, 1.35f), true); m = w.M; Vector3 at = V(158f, 2f); const float up = 0.6f; Slam(w, 0.42f, V(21f, 0f), 30f, 5f, 0.04f); Slam(w, up, at, 74f, 13f, 0.13f);
                        foreach (var f in m.Foes) { var d = f.Stand - at; if (d.magnitude > 80f) continue; float near = 1f - d.magnitude / 110f; Hit(w, f, up + 0.01f + 0.02f * (1f - near), d.normalized * (26f + 14f * near), 26f + 50f * near, 1.4f, 0.012f, 4f, 0.72f, 0.3f); }
                        w.Tree = t => { float turn = Hump(t, 0.1f, 0.3f, 1.2f, 1.5f); return new TreantMock.Pose { Face = Mathf.Lerp(MathX.Pi / 2f, 0.6f, turn), Raise = Hump(t, 0.12f, 0.32f, 0.38f, 0.44f), Slam = Hump(t, 0.38f, 0.46f, 1.05f, 1.4f), Lean = 0.2f * Hump(t, 0.38f, 0.46f, 1.05f, 1.4f), WR = Hump(t, 0.38f, 0.46f, 1.05f, 1.4f), HR = V(24f, 10f, -16f) }; };
                        w.Roots = a => { float t = ArenaApp.LkT, g = Out(t, up - 0.02f, up + 0.1f) * (1f - S(t, 1.08f, 1.36f)); a.TrFist(1, at, g, 1f); };
                        w.Floor = a => { a.TrMole(Spot + V(24f, 16f), at, 0.45f, up, 1.2f); a.TrWarn(at, 74f, 0.42f, up); a.TrHole(at, up, 34f, 1.35f); };
                        w.Fx = (a, glow) => { a.TrWave(V(21f, 0f), 0.42f, 34f, glow); a.TrWave(at, up, 84f, glow); a.TrBurst(at + V(0f, 0f, 10f), up, 2.1f, 81, glow); };
                        return w;
                    }

                // ---- Alt: Uproot. The Treant tears itself out and fights on its feet; tapped again it leaps and plants itself among them ----
                case "uproot":
                    {
                        w = New(3.5f, "h 0 14 12 24,.1 8 10 46,.2 20 3 20,.32 20 3 20,.46 9 14 46,.62 16 13 30,.9 14 12 24,2 14 12 24,2.16 6 14 48,2.34 23 4 34,2.5 24 4 24,2.75 23 5 25,3.05 14 12 24|b 0 2 74,.1 0 86,.2 0 82,.32 0 82,.46 6 96,.62 4 50,.9 2 74,2 2 74,2.16 6 122,2.34 0 40,2.5 -4 -8,2.75 -4 -4,3.05 2 74"
                            + "|g 0 0,.08 1,.32 1,.42 0|l 0 6 -13 21,.1 10 -7 42,.2 18 -5 20,.32 18 -5 20,.5 18 -12 44,.7 20 -10 34,.95 6 -13 21,2 6 -13 21,2.16 18 -10 34,2.4 -5 -15 26,2.75 -4 -15 26,3.05 6 -13 21|c 0 1.5,.1 -2,.2 13,.32 11,.48 0,.9 1.5,2 1.5,2.16 0,2.48 8,2.75 7,3.05 1.5"
                            + "|n 0 6,.1 -10,.2 30,.32 24,.48 -10,.9 6,2 6,2.16 -10,2.48 30,2.75 24,3.05 6|w 0 8,.2 0,.48 20,.9 8,2 8,2.16 28,2.48 -26,2.75 -22,3.05 8|R 0 -3 6,.2 -8 8,.9 -3 6,2.16 -7 7,2.48 13 6,2.75 12 6,3.05 -3 6|L 0 4 -6,.2 9 -8,.9 4 -6,2.16 7 -7,2.48 -9 -7,2.75 -9 -7,3.05 4 -6"
                            + "|e .08 0,.18 1,.4 .5,.6 0,2.04 0,2.14 1,2.5 1,2.8 0|E .4 0,.5 1,.7 0", false); m = w.M; w.Tether = false; m.Look = new V2(108f, -30f);
                        Vector3 mid = V(98f, -34f), land = V(168f, 2f); const float one = 1.24f, two = 1.62f, plant = 2.5f;
                        m.Foes[5].Stand = V(146f, -62f);
                        Hit(w, m.Foes[0], one, V(40f, 6f), 14f, 1.5f, 0.06f, 6f, 0.4f); Hit(w, m.Foes[5], one + 0.02f, V(30f, -14f), 12f, 1.2f, 0.02f, 3f, 0.4f);
                        Hit(w, m.Foes[0], two, V(38f, 24f), 18f, 1.5f, 0.06f, 6f, 0.45f); Hit(w, m.Foes[1], two + 0.02f, V(34f, 20f), 14f, 1.3f, 0.02f, 3f, 0.45f);
                        Slam(w, 0.36f, Spot, 40f, 5f, 0.03f); Slam(w, plant, land, 110f, 14f, 0.14f); Ring(w, plant, land, 112f, 18f, 20f, 9f);
                        Heal(w, 0, plant + 0.1f, 0.2f, true); Heal(w, 1, plant + 0.14f, 0.2f, true);
                        w.Tree = t =>
                        {
                            float go = S(t, 0.62f, 1.16f), on = S(t, 1.3f, 1.56f), fly = L(t, 2.16f, plant), off = S(t, 0.3f, 0.5f) * (1f - S(t, plant - 0.04f, plant));
                            Vector3 p = Vector3.Lerp(Vector3.Lerp(Spot, mid, go), V(114f, -22f), on); p = Vector3.Lerp(p, land, fly); p.z = 12f * Mathf.Sin(MathX.Pi * L(t, 0.34f, 0.6f)) + 88f * 4f * fly * (1f - fly) * 0.9f;
                            float r = Hump(t, one - 0.18f, one - 0.06f, one - 0.03f, one) , rp = Hump(t, one - 0.04f, one, one + 0.1f, one + 0.3f), l = Hump(t, two - 0.22f, two - 0.08f, two - 0.04f, two), lp = Hump(t, two - 0.04f, two, two + 0.1f, two + 0.3f);
                            Vector3 hr = Vector3.Lerp(V(-6f, 26f, 38f), V(36f, 4f, 30f), rp), hl = Vector3.Lerp(V(-6f, -26f, 38f), V(36f, -2f, 30f), lp);
                            return new TreantMock.Pose { At = p, Face = Mathf.Lerp(MathX.Pi / 2f, 0.1f, S(t, 0.4f, 0.66f)) + 0.35f * (rp - lp) + (1f - S(t, 3f, 3.4f) < 1f ? (MathX.Pi / 2f - 0.1f) * S(t, 2.95f, 3.4f) : 0f), Up = off, Walk = t > 0.6f && t < 1.2f || t > 1.28f && t < 1.58f ? t * 15f : 0f,
                                Raise = Mathf.Max(Hump(t, 0.2f, 0.34f, 0.5f, 0.66f), Hump(t, 2.06f, 2.24f, plant - 0.1f, plant)), Slam = Hump(t, plant - 0.08f, plant, 2.8f, 3.1f), HR = hr, HL = hl, WR = Mathf.Max(r, rp), WL = Mathf.Max(l, lp), Lean = 0.14f * (go > 0f && go < 1f ? 1f : 0f) + 0.18f * (rp + lp) - 0.14f * (r + l) };
                        };
                        w.Roots = a =>
                        {
                            float t = ArenaApp.LkT; float back = S(t, plant + 0.1f, plant + 0.4f); Vector3 b = w.Tree(t).At;
                            a.TrPunch(70, V(b.x + 8f, b.y - 10f, 34f), V(142f, -42f, 24f), Out(t, one - 0.08f, one) * (1f - S(t, one + 0.1f, one + 0.28f))); a.TrPunch(72, V(b.x + 8f, b.y + 12f, 34f), V(178f, 10f, 24f), Out(t, two - 0.08f, two) * (1f - S(t, two + 0.1f, two + 0.28f))); if (t < 0.34f) a.TrTether(200, V(0f, 0f), Spot, 1f - S(t, 0.2f, 0.34f)); else if (back > 0f) a.TrTether(200, V(0f, 0f), land, back);
                            for (int i = 0; i < 9; i++) { float an = i * MathX.Tau / 9f + 0.2f, g = Out(t, plant + 0.02f, plant + 0.18f); if (g > 0.01f) { a.TrRoot(10 + 3 * i, s => land + Dir(an + 0.22f * s * s, 20f + 88f * g * s, 3f + 9f * Mathf.Abs(Mathf.Sin(s * 7f + i)) * (1f - s)), 6f, 0.25f, true, 9); } }
                            foreach (var f in m.Foes) { var p = f.At(t); float g = S(t, plant + 0.2f, plant + 0.34f); if (g > 0.02f && f.StunTo > 6f) { int k = m.Foes.IndexOf(f); a.TrRoot(50 + 3 * k, s => V(p.x, p.y) + Dir(k + s * g * 10f, 15f, 3f + 17f * s), 3.2f, 0.5f, false, 18); } }
                        };
                        w.Floor = a => { a.TrHole(Spot, 0.36f, 30f, 3.4f); a.TrWarn(land, 110f, 2.14f, plant); a.TrHole(land, plant, 44f, 4f); };
                        w.Fx = (a, glow) => { a.TrBurst(Spot + V(0f, 0f, 6f), 0.36f, 1.7f, 91, glow); for (int i = 0; i < 6; i++) { float s = 0.7f + 0.11f * i; var p = w.Tree(s).At; a.TrBurst(V(p.x, p.y + (i % 2 == 0 ? 9f : -9f), 2f), s, 0.5f, 101 + i, glow); } a.TrWave(land, plant, 116f, glow); a.TrBurst(land + V(0f, 0f, 6f), plant, 2.2f, 95, glow); };
                        return w;
                    }

                // ---- Alt: Root Swing. The root takes hold of the Treant and flings you to it, feet first ----
                case "swing":
                    {
                        w = New(2.1f, "h 0 14 12 24,.1 4 15 45,.16 21 7 38,.2 25 4 27,.34 24 4 30,.42 22 6 38,.62 24 4 36,.78 14 14 44,.9 8 16 30,1.1 10 15 26,1.45 14 12 24|b 0 2 74,.1 8 126,.16 0 34,.2 -6 -4,.34 -6 4,.42 0 10,.62 0 -10,.78 20 60,.9 60 20,1.1 50 30,1.45 2 74|l 0 6 -13 21,.1 18 -9 32,.2 -5 -15 26,.34 18 -4 28,.42 20 1 36,.62 20 0 34,.78 6 -18 40,.9 -2 -18 30,1.45 6 -13 21"
                            + "|g .3 0,.36 1,.66 1,.76 0|u .36 0,.5 34,.66 44,.8 18,.88 0|c 0 1.5,.1 0,.2 8,.34 13,.44 2,.66 5,.88 14,1.1 10,1.45 1.5|n 0 6,.1 -10,.2 34,.34 24,.5 30,.68 -24,.84 -20,.9 12,1.1 14,1.45 6|w 0 8,.1 30,.2 -28,.5 0,.9 20,1.45 8"
                            + "|R 0 -3 6,.1 -7 7,.2 13 6,.34 12 6,.5 -14 5 6,.7 16 5 12,.88 12 9 0,1.1 10 9,1.45 -3 6|L 0 4 -6,.1 7 -7,.2 -9 -7,.34 -9 -7,.5 -10 -5 8,.7 17 -5 10,.88 -9 -9 0,1.1 -9 -9,1.45 4 -6|e 0 0,.1 .9,.2 1,.8 .8,.9 1,1.2 0", false); m = w.M; m.Look = new V2(112f, -24f);
                        Vector3 tree = V(222f, -34f), land = V(176f, 4f); const float down = 0.88f; m.Base = t => { float u = L(t, 0.38f, down); u = u * u * (3f - 2f * u) * 0.5f + u * 0.5f; return V(land.x * u, land.y * u + 16f * Mathf.Sin(MathX.Pi * u)); };
                        m.Allies[0].Stand = V(92f, -6f); m.Allies[1].Stand = V(60f, 62f); var st = new[] { V(140f, 26f), V(196f, 30f), V(166f, -40f), V(214f, 18f), V(236f, 40f), V(150f, -12f) }; for (int i = 0; i < 6; i++) m.Foes[i].Stand = st[i];
                        Slam(w, down, land, 92f, 12f, 0.11f); Ring(w, down, land, 92f, 44f, 26f, 0.7f); Heal(w, 0, 0.21f, 0.14f); Heal(w, 0, 1.0f, 0.2f, true); Heal(w, 1, 1.05f, 0.2f, true);
                        w.Tree = t => new TreantMock.Pose { At = tree, Face = Mathf.Lerp(MathX.Pi / 2f, MathX.Pi * 0.9f, Hump(t, 0.1f, 0.3f, 1.2f, 1.5f)), WR = Hump(t, 0.16f, 0.28f, 0.7f, 0.9f), WL = Hump(t, 0.16f, 0.28f, 0.7f, 0.9f), HR = Vector3.Lerp(V(26f, 8f, 38f), V(6f, 20f, 48f), S(t, 0.34f, 0.5f)), HL = Vector3.Lerp(V(26f, -8f, 38f), V(6f, -20f, 48f), S(t, 0.34f, 0.5f)), Lean = -0.16f * Hump(t, 0.34f, 0.5f, 0.7f, 0.95f), Slam = Hump(t, 0.8f, 0.88f, 1.05f, 1.3f) };
                        w.Roots = a =>
                        {
                            float t = ArenaApp.LkT; Vector3 b = m.Base(t), hand = b + V(16f, 2f, 28f + w.Body.At(12, t, 0f)); float e = Out(t, 0.14f, 0.26f), gone = S(t, 0.72f, 0.9f), wild = 1f - S(t, 0.24f, 0.36f); float back = S(t, 1f, 1.3f); if (back > 0f) a.TrTether(200, V(land.x, land.y), tree, back);
                            if (t < 0.14f) a.TrTether(200, V(0f, 0f), tree, 1f); if (t < 0.14f || gone > 0.95f) return; Vector3 to = Vector3.Lerp(hand, tree + V(-15f, 6f, 30f), e), d = to - hand, side = V(-d.y, d.x).normalized;
                            a.TrRoot(1, s => hand + d * (s * (1f - gone) + gone) + side * (Mathf.Sin(s * 9f - t * 24f) * 11f * wild * Mathf.Sin(MathX.Pi * s)) + V(0f, 0f, 8f * wild * Mathf.Sin(MathX.Pi * s)), 5.6f, 0.6f, t < 0.26f, 24);
                            float coil = S(t, 0.25f, 0.34f) * (1f - gone); if (coil > 0.05f) a.TrRoot(5, s => tree + Dir(2.8f + s * coil * 12f, 17f, 24f + 14f * s), 3.6f, 0.7f, false, 22);
                        };
                        w.Floor = a => { a.TrWarn(land, 92f, 0.4f, down); a.TrHole(land, down, 34f, 1.1f); };
                        w.Fx = (a, glow) => { a.TrStreak(t => m.Base(t) + V(0f, 0f, 20f + w.Body.At(12, t, 0f)), 0.38f, 0.92f, glow); a.TrWave(land, down, 98f, glow); a.TrBurst(land + V(0f, 0f, 4f), down, 1.8f, 111, glow); };
                        return w;
                    }

                // ---- Alt: Windfall. The Treant ripens three fruits and lobs them: one to each ally, one at the enemy ----
                case "fruit":
                    {
                        w = New(2.5f, "h 0 14 12 24,.14 12 12 20,.3 11 10 52,.62 11 10 54,.74 22 6 38,.84 24 5 28,1.1 22 6 28,1.45 14 12 24|b 0 2 74,.14 2 70,.3 0 92,.62 0 96,.74 0 30,.84 -6 0,1.1 -4 6,1.45 2 74|l 0 6 -13 21,.3 12 -14 44,.62 12 -15 46,.84 -4 -15 26,1.1 -3 -15 26,1.45 6 -13 21"
                            + "|c 0 1.5,.14 7,.3 -2,.62 -2,.84 7,1.1 5,1.45 1.5|n 0 6,.14 14,.3 -10,.62 -14,.84 28,1.1 20,1.45 6|w 0 8,.3 0,.62 12,.84 -24,1.1 -18,1.45 8|u .14 0,.3 4,.62 4,.76 0|B .2 0 0,.32 0 20,.62 0 20,.8 0 0|R 0 -3 6,.62 -5 7,.84 12 6,1.1 11 6,1.45 -3 6|L 0 4 -6,.62 6 -7,.84 -9 -7,1.1 -9 -7,1.45 4 -6|e .1 0,.3 1,.9 1,1.2 0|E .1 0,.3 .8,.7 0", false); m = w.M;
                        var goal = new[] { Friends[0], Friends[1], V(182f, 2f) }; var left = new[] { 0.74f, 0.82f, 0.94f }; var lands = new[] { 1.2f, 1.34f, 1.48f }; var hang = new[] { V(-15f, 14f, 50f), V(2f, 20f, 48f), V(16f, 13f, 50f) };
                        Heal(w, 0, lands[0], 0.45f, true); Heal(w, 1, lands[1], 0.45f, true); Slam(w, lands[2], goal[2], 72f, 9f, 0.08f); Ring(w, lands[2], goal[2], 72f, 30f, 22f, 0.5f);
                        w.Tree = t => { float sw = 0f; foreach (float l in left) sw = Mathf.Max(sw, Hump(t, l - 0.1f, l, l + 0.02f, l + 0.1f)); return new TreantMock.Pose { Raise = Hump(t, 0.16f, 0.34f, 0.95f, 1.2f), Lean = 0.2f * sw - 0.06f * Hump(t, 0.2f, 0.4f, 0.64f, 0.7f) + 0.03f * Mathf.Sin(t * 40f) * Hump(t, 0.3f, 0.4f, 0.6f, 0.7f), Glow = Hump(t, 0.2f, 0.5f, 0.9f, 1.2f) }; };
                        Func<int, float, Vector3> at = (i, t) => { float u = L(t, left[i], lands[i]); Vector3 from = Spot + hang[i], to = goal[i] + V(0f, 0f, i < 2 ? 34f : 6f), p = Vector3.Lerp(from, to, u); p.z += (i < 2 ? 62f : 84f) * 4f * u * (1f - u) * 0.7f; return p; };
                        w.Roots = a => { float t = ArenaApp.LkT; for (int i = 0; i < 3; i++) { float g = Out(t, 0.3f + 0.05f * i, 0.62f + 0.05f * i); if (g > 0.02f && t < lands[i]) a.TrFruit(1 + i, at(i, t), (i < 2 ? 8f : 10f) * g, i == 2, t * (t > left[i] ? 9f : 0f)); } for (int i = 0; i < 2; i++) { float g = Out(t, lands[i] + 0.02f, lands[i] + 0.3f) * (1f - S(t, 2.2f, 2.45f)); for (int k = 0; k < 5; k++) a.TrFlower(20 + 6 * i + k, goal[i] + Dir(k * 1.257f + i, 24f, 3f), g, 0.6f); } };
                        w.Floor = a => { a.TrWarn(goal[2], 72f, left[2], lands[2]); a.TrHole(goal[2], lands[2], 30f, 0.9f); };
                        w.Fx = (a, glow) => { for (int i = 0; i < 3; i++) { int n = i; a.TrTrail(t => at(n, t), left[i], lands[i], i == 2, glow); } for (int i = 0; i < 2; i++) { a.TrJuice(goal[i] + V(0f, 0f, 34f), lands[i], false, 121 + i, glow); a.TrWave(goal[i], lands[i], 34f, glow); } a.TrJuice(goal[2] + V(0f, 0f, 8f), lands[2], true, 125, glow); a.TrWave(goal[2], lands[2], 76f, glow); a.TrBurst(goal[2], lands[2], 1f, 127, glow); a.TrPollen(Spot + V(0f, 0f, 60f), 0.35f, 30f, 131, glow); };
                        return w;
                    }
            }
            throw new Exception("no such move: " + id);
        }
    }

    public partial class ArenaApp
    {
        public static TreantMock TrNow;
        static bool TrOn => TrNow != null;
        static readonly Rgba TrGreen = new Rgba(0.56f, 0.98f, 0.5f), TrLeaf = new Rgba(0.36f, 0.72f, 0.32f), TrPetal = new Rgba(1f, 0.62f, 0.78f), TrSun = new Rgba(1f, 0.86f, 0.4f), TrDirt = new Rgba(0.36f, 0.26f, 0.17f), TrDust = new Rgba(0.6f, 0.52f, 0.42f);
        static float TrAge(float t) => LkT < t ? -1f : LkReal - TrNow.M.Real(t);

        // --- You and the Treant --------------------------------------------------------------------------------------------------

        bool TrPose(Player p, float[] v)
        {
            if (!TrOn || p.Weapon.Id != WeaponId.TreantRod) return false;
            for (int k = 0; k < KtN; k++) v[k] = TrNow.Body.At(k, LkT, v[k]);
            return true;
        }
        void TrStep(Player p, SmBody b, float now) { b.Clip = TrNow.Body; b.Move = SmMove.Alt; b.At = now - LkT; b.Pace = 1f; b.ActedAt = now; }

        static void TrArms(ref float raise, ref float slam, ref float come) { if (!TrOn) return; var q = TrNow.Tree(LkT); raise = q.Raise; slam = q.Slam; come = 0f; }
        static float TrLean => TrOn ? TrNow.Tree(LkT).Lean : 0f;
        static Vector3 TrHand(int s, Vector3 hand) { if (!TrOn) return hand; var q = TrNow.Tree(LkT); return s > 0 ? Vector3.Lerp(hand, q.HR, q.WR) : Vector3.Lerp(hand, q.HL, q.WL); }
        static BmBone TrFoot(int k, BmBone root)
        {
            if (!TrOn) return root; var q = TrNow.Tree(LkT); if (q.Up <= 0f) return root;
            float step = q.Walk > 0f ? Mathf.Sin(q.Walk + k * MathX.Pi * 0.9f) : 0f; root.O += new Vector3(0f, 0f, 5f * Mathf.Max(0f, step) * q.Up);
            return root.Turn(Vector3.zero, (0.55f - 0.3f * Mathf.Max(0f, step)) * q.Up, 0.25f * step * q.Up);
        }
        static void TrCome(Minion m, ref float size, ref float z) { if (TrOn && m.Kind == MinionKind.Treant) { var q = TrNow.Tree(LkT); size = 1f; z = q.At.z + 9f * q.Up + (q.Walk > 0f ? 2.5f * Mathf.Abs(Mathf.Sin(q.Walk)) : 0f); } }

        // --- Wood ------------------------------------------------------------------------------------------------------------------

        static Vector3 Own(Vector3 v) => new Vector3(v.x, -v.y, v.z);  // (a figure's y is up the screen)

        bool TrFigure(int id, Vector3 px, Rgba edge, float tall, Action build, float face = 0f)
        {
            Vector3 w = LkAt(px); V2 at = new V2(w.x, w.y); if (!PvModelBegin(at)) return false;
            MsBegin(at, face, 1f, edge, tall); msGloss = 0.05f; build(); MsEnd(910000 + id, face, 0); m3Bias = 0f; PvModelEnd(); return true;
        }

        /// A root along `path` (0-1): bark that thins to `thin` of `thick`, a light ridge, knots, thorns all round and, if `bud`, a leaf at its point. Built in pieces, so each stands at its own depth.
        public void TrRoot(int id, Func<float, Vector3> path, float thick0, float thin, bool bud, int n)
        {
            const int piece = 6; float thick = thick0 * 1.55f; var p = new Vector3[n + 1]; for (int i = 0; i <= n; i++) { p[i] = path((float)i / n); }
            Func<int, float> wide = i => { float s = (float)i / n; return 0.5f * thick * Mathf.Lerp(1f, thin, s) * (i % 4 == 2 ? 1.22f : 1f) * (1f + 0.07f * EfNoise(id * 31 + i * 7)); };
            for (int c = 0; c < n; c += piece)
            {
                int a = c, b = Mathf.Min(n, c + piece); Vector3 o = p[(a + b) / 2]; o.z = 0f;
                TrFigure(id * 20 + c / piece, o, RootBarkHi, 30f, () =>
                {
                    for (int i = a; i < b; i++)
                    {
                        Vector3 q = Own(p[i] - o), r = Own(p[i + 1] - o); q.z = Mathf.Max(q.z, wide(i) * 0.3f); r.z = Mathf.Max(r.z, wide(i + 1) * 0.3f); float ra = wide(i), rb = wide(i + 1); if ((r - q).magnitude < 0.05f) continue;
                        m3Bias = 0f; MsLimb(q, r, ra, rb, i % 4 == 2 ? RootBark.Mix(RootKnot, 0.35f) : RootBark, 8);
                        Vector3 d = (r - q).normalized, side = Vector3.Cross(Vector3.forward, d).normalized, up = Vector3.Cross(d, side);
                        m3Bias = 1f; MsLimb(q + up * (ra * 0.72f) + side * (ra * 0.3f), r + up * (rb * 0.72f) + side * (rb * 0.3f), ra * 0.34f, rb * 0.34f, RootBarkHi, 5);
                        if (i % 2 == 1) { float g = i * 2.1f + id; Vector3 w = side * Mathf.Cos(g) + up * Mathf.Abs(Mathf.Sin(g)); m3Bias = 1f; MsSpike(q + w * (ra * 0.7f), q + w * (ra + 3.2f + thick * 0.35f) + d * (thick * 0.4f), Mathf.Max(0.9f, ra * 0.42f), RootThorn, 5); }
                        if (i % 5 == 3) { Vector3 w = (side * (i % 2 == 0 ? 1f : -1f) + up * 0.7f).normalized; m3Bias = 1f; MsBlob(q + w * (ra + 2.6f), d, w, Vector3.Cross(d, w), 2.1f, 3.8f, 0.8f, TrLeaf); }
                    }
                    if (bud && b == n) { Vector3 e = Own(p[n] - o), d = Own(p[n] - p[n - 1]).normalized; if (d.sqrMagnitude < 0.5f) d = Vector3.right; Vector3 side = Vector3.Cross(Vector3.forward, d).normalized; m3Bias = 2f; MsSpike(e, e + d * (thick * 1.7f), thick * 0.36f, RootThorn, 6); for (int s = -1; s <= 1; s += 2) MsBlob(e + side * (s * thick * 0.55f) - d * 1f, (d + side * (s * 0.7f)).normalized, Vector3.Cross(Vector3.forward, (d + side * (s * 0.7f)).normalized), Vector3.forward, thick * 0.85f, thick * 0.36f, 0.9f, TrLeaf.Mix(TrGreen, 0.3f)); }
                });
            }
        }

        /// What a lash grows from: three rootlets curling round your feet.
        public void TrKnot(int id, Vector3 at, float k)
        {
            if (k < 0.05f) return; Vector3 o = TrNow.M.Base(LkT);
            for (int i = 0; i < 3; i++) { float a = i * 2.1f + 0.5f; TrRoot(150 + i, s => o + new Vector3(Mathf.Cos(a + s * k * 1.9f), Mathf.Sin(a + s * k * 1.9f), 0f) * (17f + 5f * s) + new Vector3(0f, 0f, 2f + 5f * Mathf.Sin(MathX.Pi * s) * k), 4.6f, 0.3f, false, 6); }
        }

        /// The root between you and your Treant, half in the floor.
        public void TrTether(int id, Vector3 a, Vector3 b, float k)
        {
            Vector3 d = b - a, side = new Vector3(-d.y, d.x, 0f).normalized; d.z = 0f; float len = d.magnitude; if (len < 40f || k < 0.03f) return; d /= len;
            TrRoot(id, s => a + d * (18f + (len - 40f) * s * k) + side * (Mathf.Sin(s * 11f) * 5f * Mathf.Sin(MathX.Pi * s)) + new Vector3(0f, 0f, 0.5f + 3.4f * Mathf.Abs(Mathf.Sin(s * 8f + 0.4f))), 5.2f, 0.8f, false, 12);
        }

        /// A thorn as tall as a man, bursting out of the floor with two small ones at its foot.
        public void TrThorn(int id, Vector3 at, float high, float bend, float thick, float k, int seed)
        {
            if (k < 0.03f) return; float h = high * k;
            TrRoot(id, s => at + new Vector3((seed % 2 == 0 ? 13f : 15f) * s * s * k, 16f * bend * s * s * k, -2f + h * s), thick * 1.9f, 0.12f, false, 6);
            for (int i = 0; i < 2; i++) { float a = seed * 1.7f + i * 2.6f + 1f; TrRoot(id + 1 + i, s => at + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * (7f + 15f * s) * k + new Vector3(0f, 0f, -1f + 22f * k * s), thick, 0.14f, false, 4); }
        }

        /// A flower opening to `k`.
        public void TrFlower(int id, Vector3 at, float k, float size)
        {
            if (k < 0.04f) return; Vector3 o = at; o.z = 0f; float z = at.z, r = 7.5f * size * k;
            TrFigure(5000 + id, o, TrPetal.Mix(Rgba.White, 0.4f), 24f, () =>
            {
                for (int i = 0; i < 6; i++) { float a = i * MathX.Tau / 6f + id; Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0.5f - 0.3f * k).normalized, s = new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f); MsBlob(new Vector3(0f, 0f, z + 1f) + d * r, d, s, Vector3.Cross(d, s), r * 0.95f, r * 0.55f, r * 0.2f, i % 2 == 0 ? TrPetal : TrPetal.Mix(Rgba.White, 0.35f)); }
                m3Bias = 2f; MsGlow(0f, 0f, z + 2.5f * size, r * 0.45f, r * 0.45f, r * 0.4f, TrSun);
            });
        }

        /// The Treant's fist, up out of the floor.
        public void TrFist(int id, Vector3 at, float k, float size)
        {
            Rgba bark = RootBark.Darkened(0.16f), light = RootBark.Mix(RootBarkHi, 0.3f);
            if (k < 0.03f) return; float z = Mathf.Lerp(-46f, 30f, k) * size;
            TrFigure(6000 + id, at, RootBarkHi, 90f, () =>
            {
                m3Rise = 0f; MsO(0f, 0f, 20f, 20f); MsO(0f, 9f, 14f, 15f); MsO(1f, Mathf.Max(10f, z * 0.72f), 12f, 13f); MsO(1f, Mathf.Max(11f, z + 2f), 14f, 16f); MsLathe(bark, 16, 0, 0.1f);
                for (int i = 0; i < 6; i++) { float a = i * 1.05f; m3Bias = 1f; MsLimb(new Vector3(Mathf.Cos(a) * 15f, Mathf.Sin(a) * 16f, 4f), new Vector3(Mathf.Cos(a + 0.3f) * 12.6f, Mathf.Sin(a + 0.3f) * 13.6f, Mathf.Max(5f, z)), 2f, 1.4f, i % 2 == 0 ? RootBarkHi : RootKnot, 5); }
                if (z < 4f) return; m3Bias = 1f; MsBlob(2f, 0f, z + 14f, 17f, 20f, 16f, bark);
                for (int i = 0; i < 4; i++) { float y = -14.4f + 9.6f * i; m3Bias = 2f; Vector3 a = new Vector3(2f, y, z + 29f), b = new Vector3(19f, y * 1.02f, z + 25f), c = new Vector3(21f, y * 0.98f, z + 10f); MsLimb(a, b, 5.6f, 5.4f, light, 8); MsLimb(b, c, 5.4f, 4.6f, bark, 8); m3Bias = 3f; MsBlob(13f, y, z + 32.5f, 4.6f, 3.9f, 3.2f, RootBarkHi); MsSpike(new Vector3(17f, y, z + 29f), new Vector3(27f, y * 1.1f, z + 37f), 2.8f, RootThorn, 5); }
                m3Bias = 4f; MsLimb(new Vector3(8f, 20f, z + 12f), new Vector3(24f, 9f, z + 15f), 5.6f, 4.8f, light, 8);
                for (int i = 0; i < 5; i++) { float a = i * 1.257f + 0.6f; MsBlob(new Vector3(Mathf.Cos(a) * 16f, Mathf.Sin(a) * 18f, z + 2f), Vector3.right, Vector3.up, Vector3.forward, 5.4f, 5.4f, 3.4f, i % 2 == 0 ? TrLeaf : TrLeaf.Mix(TrGreen, 0.35f)); }
                for (int i = 0; i < 5; i++) { float y = -14f + 7f * i; m3Bias = 2f; MsLimb(new Vector3(-13f + 0.05f * y * y * 0.3f, y, z + 4f), new Vector3(-9f, y * 0.9f, z + 24f), 1.9f, 1.3f, i % 2 == 0 ? RootKnot : RootBarkHi, 5); }
            }, 0.95f);
        }

        /// A punch: the Treant's arm shot out, a knuckled fist of wood at its end.
        public void TrPunch(int id, Vector3 from, Vector3 to, float k)
        {
            if (k < 0.06f) return; Vector3 d = (to - from) * k, e = from + d, o = e; o.z = 0f; float face = Mathf.Atan2(d.y, d.x); TrRoot(id, s => from + d * s + new Vector3(0f, 0f, 7f * Mathf.Sin(MathX.Pi * s)), 6.6f, 1.15f, false, 6);
            TrFigure(8000 + id, o, RootBarkHi, 40f, () =>
            {
                MsBlob(0f, 0f, e.z, 11f, 13f, 11f, RootBark);
                for (int i = 0; i < 4; i++) { float y = -9.3f + 6.2f * i; m3Bias = 1f; MsLimb(new Vector3(2f, y, e.z + 9f), new Vector3(11f, y, e.z + 6.5f), 3.6f, 3.4f, RootBarkHi, 7); MsLimb(new Vector3(11f, y, e.z + 6.5f), new Vector3(11.5f, y, e.z - 4f), 3.4f, 3f, RootBark, 7); m3Bias = 2f; MsSpike(new Vector3(12f, y, e.z + 7f), new Vector3(20f, y * 1.1f, e.z + 10f), 2f, RootThorn, 5); }
            }, face);
        }

        public void TrFruit(int id, Vector3 at, float r, bool war, float turn)
        {
            Vector3 o = at; o.z = 0f; Rgba c = war ? new Rgba(0.82f, 0.34f, 0.75f) : new Rgba(1f, 0.6f, 0.22f);
            TrFigure(7000 + id, o, c.Mix(Rgba.White, 0.5f), 24f, () => { msGloss = 0.6f; Vector3 up = new Vector3(Mathf.Sin(turn), 0f, Mathf.Cos(turn)), x = new Vector3(Mathf.Cos(turn), 0f, -Mathf.Sin(turn)), m = new Vector3(0f, 0f, at.z); MsBlob(m, x, Vector3.up, up, r, r, r * 0.92f, c); m3Bias = 1f; MsLimb(m + up * (r * 0.8f), m + up * (r * 1.5f), r * 0.14f, r * 0.1f, RootKnot, 5); MsBlob(m + up * (r * 1.2f) + x * (r * 0.6f), x, Vector3.up, up, r * 0.65f, r * 0.32f, r * 0.12f, TrLeaf.Mix(TrGreen, 0.4f)); if (war) for (int i = 0; i < 8; i++) { Vector3 d = new Vector3(Mathf.Cos(i * 2.4f), Mathf.Sin(i * 2.4f), EfNoise(i * 3)).normalized; MsSpike(m + d * (r * 0.8f), m + d * (r * 1.5f), r * 0.2f, RootThorn, 5); } });
        }

        /// With the Treant, each frame: the tether and the move's roots.
        void TrRoots() { if (!TrOn) return; if (TrNow.Tether && TrNow.M.Base(1f).x < 1f) TrTether(200, Vector3.zero, TrNow.Tree(LkT).At, 1f); TrNow.Roots(this); }

        // --- The floor ---------------------------------------------------------------------------------------------------------------

        void TrFloor() { if (TrOn) TrNow.Floor(this); }

        /// Earth turned up along a line.
        public void TrScar(Vector3 a, Vector3 b, float t, float wide, float stay)
        {
            float age = TrAge(t); if (age < 0f) return; float fade = 1f - Mathf.Clamp01((age - stay) / 0.35f), grow = KnUp(age / 0.1f); if (fade <= 0f) return; V2 p = Lk2(LkAt(a)), q = Lk2(LkAt(Vector3.Lerp(a, b, grow))), d = (q - p).Normalized(), s = d.Orthogonal(); float len = (q - p).Length;
            Line(p, q, wide * 1.5f, TrGreen.WithAlpha(0.13f * fade)); V2 was = p; for (int i = 1; i <= 14; i++) { V2 n = p + d * (len * i / 14f) + s * (EfNoise(i * 7 + (int)wide) * wide * 0.2f); Line(was, n, wide * (0.34f + 0.1f * EfNoise(i * 3)), TrDirt.WithAlpha(0.75f * fade)); Line(was, n, wide * 0.14f, new Rgba(0.08f, 0.05f, 0.03f, 0.7f * fade)); was = n; }
        }

        /// The floor broken open round a spot.
        public void TrHole(Vector3 at, float t, float r, float stay)
        {
            float age = TrAge(t); if (age < 0f) return; float fade = 1f - Mathf.Clamp01((age - stay) / 0.4f), g = KnUp(age / 0.08f); if (fade <= 0f) return; V2 c = Lk2(LkAt(at)); int seed = (int)(t * 977f + at.x);
            for (int i = 0; i < 9; i++) { float a = i * MathX.Tau / 9f + 0.3f * EfNoise(seed + i); V2 was = c; for (int k = 1; k <= 3; k++) { V2 n = c + V2.FromAngle(a + 0.2f * EfNoise(seed + i * 9 + k)) * (r * 1.35f * g * (0.8f + 0.25f * EfNoise(seed + i * 5)) * k / 3f); Line(was, n, r * 0.12f * (1.2f - 0.3f * k), new Rgba(0.05f, 0.04f, 0.03f, 0.75f * fade)); was = n; } }
            Circle(c, r * 0.72f * g, TrDirt.WithAlpha(0.8f * fade), 18); Circle(c, r * 0.46f * g, new Rgba(0.09f, 0.06f, 0.04f, 0.85f * fade), 16);
        }

        public void TrWarn(Vector3 at, float r, float from, float to)
        {
            if (LkT < from || LkT >= to) return; float u = (LkT - from) / (to - from); V2 c = Lk2(LkAt(at)); Circle(c, r, TrGreen.WithAlpha(0.07f + 0.07f * u), 40); Arc(c, r, 2.6f, TrGreen.WithAlpha(0.5f + 0.4f * u), 48); Arc(c, r * u, 2f, TrGreen.WithAlpha(0.45f), 40);
        }

        /// Something running under the floor.
        public void TrMole(Vector3 a, Vector3 b, float from, float to, float until)
        {
            if (LkT < from) return; float u = Mathf.Clamp01((LkT - from) / (to - from)), fade = 1f - Mathf.Clamp01((LkT - until) / 0.3f); if (fade <= 0f) return; V2 p = Lk2(LkAt(a)), d = Lk2(b - a), s = d.Normalized().Orthogonal();
            for (int i = 0; i <= 16; i++) { float k = i / 16f; if (k > u) break; V2 c = p + d * k + s * (4f * Mathf.Sin(k * 12f)); Circle(c, 8f + 2f * EfNoise(i), TrDirt.WithAlpha(0.85f * fade), 9); Circle(c - new V2(1f, 2f), 4f, TrDust.WithAlpha(0.6f * fade), 7); }
        }

        /// Where the sweep has been.
        public void TrFan(Func<float, float> ang, float from, float to, float r0, float r1)
        {
            if (LkT < from) return; float fade = 1f - Mathf.Clamp01((LkT - to) / 0.45f); if (fade <= 0f) return; V2 c = Lk2(LkAt(Vector3.zero)); float a = ang(from), b = ang(Mathf.Min(LkT, to)); for (int i = 0; i < 4; i++) Arc(c, Mathf.Lerp(r0, r1, (i + 0.5f) / 4f), i == 3 ? 5f : 3f, (i == 3 ? TrGreen : TrDirt).WithAlpha((i == 3 ? 0.3f : 0.4f) * fade), 30, b, a - b);
        }

        // --- The air -----------------------------------------------------------------------------------------------------------------

        void TrFx(bool glow)
        {
            if (!TrOn) return; TrNow.Fx(this, glow);
            foreach (var h in TrNow.M.Hits) { float a = TrAge(h.T); if (a < 0f || a > 0.6f) continue; Vector3 at = LkAt(h.At); oaCol = TrSun.Mix(TrGreen, 0.45f); EfBegin(new V2(at.x, at.y), at.z); OaHit(at, h.Dir, h.Size, a, (int)(h.T * 977f + h.At.y), glow); EfEnd(); if (!glow) TrLeaves(h.At, a, 4, 0.7f, (int)(h.T * 611f + h.At.x)); }
            for (int i = 0; i < TrNow.M.Allies.Count; i++) foreach (var h in TrNow.M.Allies[i].Heals) TrMend(TrNow.M.Allies[i].At(LkT), TrAge(h.T), h.Big, glow);
        }

        /// An ally mended: green light round them, leaves and crosses rising.
        void TrMend(Vector3 px, float a, bool big, bool glow)
        {
            float life = big ? 0.95f : 0.7f; if (a < 0f || a > life) return; float u = a / life, k = big ? 1.3f : 1f; V2 c = Lk2(LkAt(px)); EfBegin(c, 10f);
            if (glow) { EfPuff(c, 26f, 30f * k, TrGreen.WithAlpha(0.5f * (1f - u))); EfWave(c, 16f + 14f * k * KnUp(u), 16f * (1f - u), TrGreen.WithAlpha(0.5f * (1f - u))); EfEnd(); return; }
            EfWave(c, 16f + 14f * k * KnUp(u), 12f * (1f - u) + 1f, TrGreen.WithAlpha(0.85f * (1f - u)));
            for (int i = 0; i < (big ? 7 : 4); i++) { float v = Mathf.Clamp01(a / (life * (0.7f + 0.3f * Mathf.Abs(EfNoise(i * 3))))), g = i * 2.4f + 0.6f, f = Mathf.Sin(MathX.Pi * v); if (v >= 1f) continue; Vector3 p = new Vector3(c.X + Mathf.Cos(g) * 17f, c.Y + Mathf.Sin(g) * 17f, 12f + 56f * v); float r = 4.6f * k; Rgba ink = TrGreen.Mix(Rgba.White, 0.25f).WithAlpha(f); EfBar(p - new Vector3(r, 0f, 0f), p + new Vector3(r, 0f, 0f), 2.9f, 2.9f, ink, ink); EfBar(p - new Vector3(0f, 0f, r), p + new Vector3(0f, 0f, r), 2.9f, 2.9f, ink, ink); }
            EfEnd();
        }

        /// Leaves thrown out of a spot, fluttering down.
        void TrLeaves(Vector3 px, float a, int n, float k, int seed)
        {
            if (a < 0f || a > 1.1f) return; Vector3 o = LkAt(px); EfBegin(new V2(o.x, o.y), o.z);
            for (int i = 0; i < n; i++)
            {
                float life = 0.7f + 0.35f * Mathf.Abs(EfNoise(seed + i)), v = a / life; if (v >= 1f) continue; float g = i * 2.4f + EfNoise(seed + i * 3), far = k * (26f + 30f * Mathf.Abs(EfNoise(seed + i * 5))) * KnUp(v), z = Mathf.Max(1.5f, o.z + k * 60f * v - 92f * v * v), turn = a * 9f + i;
                Vector3 p = new Vector3(o.x + Mathf.Cos(g) * far + 4f * Mathf.Sin(turn), o.y + Mathf.Sin(g) * far, z), d = new Vector3(Mathf.Cos(turn), 0.3f, Mathf.Sin(turn * 0.8f)).normalized * 4.2f; Rgba c = (i % 3 == 0 ? TrGreen : TrLeaf).WithAlpha(Mathf.Clamp01(3f * (1f - v)));
                EfBar(p - d, p, 0.6f, 4f, c, c); EfBar(p, p + d, 4f, 0.4f, c, c);
            }
            EfEnd();
        }

        /// The floor bursting: clods, dust and leaves.
        public void TrBurst(Vector3 px, float t, float k, int seed, bool glow)
        {
            float a = TrAge(t); if (a < 0f || a > 1.1f) return; Vector3 o = LkAt(px); V2 c = new V2(o.x, o.y); EfBegin(c, o.z);
            if (glow) { if (a < 0.2f) EfPuff(c, o.z + 6f, 22f * k, TrGreen.WithAlpha(0.45f * (1f - a / 0.2f))); EfEnd(); return; }
            for (int i = 0; i < 7; i++) { float v = a / (0.5f + 0.2f * Mathf.Abs(EfNoise(seed + i))), g = i * 0.9f + seed; if (v < 1f) EfPuff(c + V2.FromAngle(g) * (k * 24f * KnUp(v)), 4f + 16f * v * k, k * (7f + 9f * v), TrDust.WithAlpha(0.3f * (1f - v))); }
            for (int i = 0; i < (int)(8f * k); i++) { float v = a / (0.45f + 0.2f * Mathf.Abs(EfNoise(seed + i * 11))), g = i * 2.4f + seed; if (v >= 1f) continue; float far = k * (16f + 24f * Mathf.Abs(EfNoise(seed + i * 5))) * v, z = Mathf.Max(1f, o.z + k * 110f * v * (1f - v)); EfBall(c + V2.FromAngle(g) * far, z, (1.6f + 1.5f * Mathf.Abs(EfNoise(seed + i))) * (1f - 0.5f * v), i % 2 == 0 ? TrDirt : RootBark, 6); }
            EfEnd(); TrLeaves(px, a, (int)(6f * k), k, seed);
        }

        /// A ring rolling out from a blow.
        public void TrWave(Vector3 px, float t, float r, bool glow)
        {
            float a = TrAge(t), u = a / 0.42f; if (a < 0f || u >= 1f) return; V2 c = Lk2(LkAt(px)); float f = 1f - u; EfBegin(c, 6f);
            if (glow) { EfWave(c, r * KnUp(u), 20f * f + 2f, TrGreen.WithAlpha(0.45f * f)); EfPuff(c, 8f, r * 0.6f, TrGreen.WithAlpha(0.35f * f * f)); } else { EfWave(c, r * KnUp(u), 15f * f + 2f, TrGreen.WithAlpha(0.8f * f)); EfWave(c, r * 0.96f * KnUp(u), 7f * f + 1f, Rgba.White.WithAlpha(0.75f * f)); } EfEnd();
        }

        /// Gold dust drifting off a flower.
        public void TrPollen(Vector3 px, float t, float r, int seed, bool glow)
        {
            float a = TrAge(t); if (a < 0f || a > 1f) return; Vector3 o = LkAt(px); V2 c = new V2(o.x, o.y); EfBegin(c, o.z); if (glow) EfPuff(c, o.z, r * 0.8f, TrSun.WithAlpha(0.35f * Mathf.Sin(MathX.Pi * a)));
            else for (int i = 0; i < 9; i++) { float v = Mathf.Repeat(a * 1.1f + i * 0.21f, 1f), g = i * 2.4f + a * 1.5f + seed; EfBall(c + V2.FromAngle(g) * (r * (0.3f + 0.7f * v)), o.z + 8f * Mathf.Sin(g) - 16f * v, 1.5f, TrSun.Mix(Rgba.White, 0.3f).WithAlpha(Mathf.Sin(MathX.Pi * v) * Mathf.Sin(MathX.Pi * a)), 6); } EfEnd();
        }

        /// The air the sweep cuts.
        public void TrSwathe(Func<float, float> ang, float r, float from, float to, bool glow)
        {
            if (LkT < from || LkT > to + 0.12f) return; V2 c = Lk2(LkAt(Vector3.zero)); float end = Mathf.Min(LkT, to), fade = 1f - Mathf.Clamp01((LkT - to) / 0.12f); EfBegin(c, 16f); Vector3 was = Vector3.zero;
            for (int i = 0; i <= 12; i++) { float t = end - 0.009f * i; if (t < from) break; float g = ang(t - 0.05f), k = 1f - i / 12f; Vector3 p = new Vector3(c.X + Mathf.Cos(g) * r, c.Y + Mathf.Sin(g) * r, 14f); if (i > 0) { Rgba ink = (glow ? TrGreen : TrGreen.Mix(Rgba.White, 0.4f)).WithAlpha((glow ? 0.3f : 0.6f) * k * fade); EfBar(was, p, (glow ? 18f : 7f) * k, (glow ? 18f : 7f) * k, ink, ink); } was = p; } EfEnd();
        }

        public void TrStreak(Func<float, Vector3> at, float from, float to, bool glow) => TrTail(at, from, to, glow, TrGreen, 8f);
        public void TrTrail(Func<float, Vector3> at, float from, float to, bool war, bool glow) => TrTail(at, from, to, glow, war ? new Rgba(0.85f, 0.45f, 0.9f) : TrSun, 9f);
        void TrTail(Func<float, Vector3> at, float from, float to, bool glow, Rgba col, float wide)
        {
            if (LkT < from || LkT > to + 0.15f) return; float fade = 1f - Mathf.Clamp01((LkT - to) / 0.15f), end = Mathf.Min(LkT, to); Vector3 was = LkAt(at(end)); EfBegin(new V2(was.x, was.y), was.z);
            for (int i = 1; i <= 12; i++) { float t = end - 0.016f * i; if (t < from) break; Vector3 p = LkAt(at(t)); float k = (1f - i / 13f) * fade; Rgba c = col.WithAlpha((glow ? 0.3f : 0.6f) * k); EfBar(was, p, wide * (glow ? 1.8f : 1f) * k, wide * (glow ? 1.8f : 1f) * k, c, c); was = p; } EfEnd();
        }

        /// A fruit bursting.
        public void TrJuice(Vector3 px, float t, bool war, int seed, bool glow)
        {
            float a = TrAge(t); if (a < 0f || a > 0.7f) return; Vector3 o = LkAt(px); V2 c = new V2(o.x, o.y); Rgba col = war ? new Rgba(0.85f, 0.4f, 0.85f) : new Rgba(1f, 0.68f, 0.26f); EfBegin(c, o.z); if (glow) { EfPuff(c, o.z, (war ? 50f : 30f) * KnUp(a / 0.2f), col.WithAlpha(0.6f * (1f - a / 0.7f))); EfEnd(); return; }
            for (int i = 0; i < 18; i++) { float v = a / (0.4f + 0.25f * Mathf.Abs(EfNoise(seed + i))), g = i * 2.4f; if (v >= 1f) continue; float far = (war ? 62f : 32f) * KnUp(v) * (0.5f + 0.5f * Mathf.Abs(EfNoise(seed + i * 3))); EfBall(c + V2.FromAngle(g) * far, Mathf.Max(1f, o.z + 50f * v - 90f * v * v), 3.4f * (1f - v), i % 3 == 0 ? col.Mix(Rgba.White, 0.45f) : col, 7); } EfEnd();
        }
    }
}
