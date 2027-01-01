using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// EMBOLUSCLIP=<id>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d; embolusmock.sh runs it, 1 player): the Embolus Spears' rework acted out by the real figure, spears and enemies in the real
// arena (EmbolusMocks below): a move (EmbolusMocks.Moves) by itself, or a list of them in EmbolusMocks.Shows played into each other. `today` is the weapon as it is, played by the game.
// A mockup: nothing else is played by the game's rules; Docs/EmbolusSpearsRework.md says what each move is. It borrows the Lightbringer mockup's stage (ShotLightMock.cs: LightMock) and the Blood Brawler's blood (ShotBrawlerMock.cs).
// embolusmock.sh compiles copies of a few of the game's files that ask this one first, so the game has nothing of it.
static partial class Shot {
  static bool EmbolusClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("EMBOLUSCLIP"); if (env == null) return false;
    var inv = System.Globalization.CultureInfo.InvariantCulture; Func<string, string, string> var_ = (k, no) => Environment.GetEnvironmentVariable(k) ?? no;
    var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1;
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    var g = host.Game; g.Bot = false; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    bool today = q[0] == "today"; var m = EmbolusMocks.Of(today ? "cross" : q[0]);
    V2 home = today ? new V2(g.ArenaMax.X - 318f, 520f) : new V2(560f, 520f);  // (today: in reach of a wall for them to stick in)
    me.Kit = Kit.Hemomancer; me.Role = Role.Dps; me.Stats = new Stats(); me.Def = Defs.Get(Role.Dps); me.Weapon = Defs.WeaponOf(WeaponId.EmbolusSpears); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f; me.Combo = 0;
    foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    var foes = new List<Enemy>(); Func<EnemyType, V2, Enemy> put = (type, at) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; return e; };
    foreach (var f in m.Foes) foes.Add(put(f.Type, home + LightMocks.XY(f.At(0f))));
    V2 away = today ? new V2(120f, 80f) : new V2(1500f, 80f); var far = put(EnemyType.Brute, away);
    float zoom = float.Parse(var_("LKZOOM", "3"), inv); V2 look = new V2(128f, -20f);
    int from = q.Length > 2 ? int.Parse(q[2]) : today ? 0 : Mathf.RoundToInt(m.Real(EmbolusMocks.From) * 60f), len = q.Length > 3 ? int.Parse(q[3]) : today ? 250 : Mathf.RoundToInt(m.Real(EmbolusMocks.To) * 60f), n = 0;
    var steps = new List<string>(); var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(1275f, 5f, 0f); set("aimLine", false);
    var rattle = typeof(ArenaApp).GetMethod("Rattle", f2); float was = -1f;
    ArenaApp.LkHome = home; ArenaApp.LkNow = today ? null : m; if (today) ArenaApp.LkLifts.Clear(); ArenaApp.EmPaint();
    for (int i = -30; i < len; i++) {
      float real = Mathf.Max(0f, i / 60f), t = m.Script(real); ArenaApp.LkT = t; ArenaApp.LkReal = real; float eye = today ? 0f : EmbolusMocks.Eye(t);
      g.State = MatchState.Fighting; me.Hp = me.MaxHp; me.InvulnT = 9f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear();
      foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
      if (today) {
        int at = i; bool fire = at >= 6 && at < 9 || at >= 24 && at < 27 || at >= 72 && at < 75 || at >= 126 && at < 129 || at >= 144 && at < 147;
        HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(240f, 0f), Fire = fire, WeaponAction = at >= 190 && at < 193 };
        foreach (var e in foes) { e.FireT = 99f; e.Hp = e.MaxHp; }
        Step(host); me.InvulnT = 0f; me.Flash = 0f; me.Aim = 0f; far.Pos = far.Disp = away; far.FireT = 99f; foreach (var e in foes) e.Disp = e.Pos; me.Pos = me.Disp = home;
      } else {
        me.FireCd = 1f; g.Bullets.Clear(); g.Effects.Clear(); g.Zones.Clear(); HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(240f, 0f) };
        me.Pos = me.Disp = home + LightMocks.XY(m.Base(t));
        foreach (var e in foes) e.Pos = e.Disp = new V2(1500f, 860f);  // (out of its way while the game plays its frame)
        if (i > 0) { foreach (var v in m.Hits) if (m.Real(v.T) > was && m.Real(v.T) <= real && v.Shake > 0f) rattle.Invoke(app, new object[] { v.Shake, 0.22f }); was = real; }
        Step(host); me.InvulnT = 0f; me.Flash = 0f; me.Aim = 0f; far.Pos = far.Disp = away; far.FireT = 99f;
        me.Pos = me.Disp = home + LightMocks.XY(m.Base(t)); g.Bullets.Clear(); g.Effects.Clear(); g.Zones.Clear();
        for (int k = 0; k < foes.Count; k++) {
          var e = foes[k]; var f = m.Foes[k]; var at = EmbolusMocks.At(k, t); e.Pos = e.Disp = home + LightMocks.XY(at); e.Hp = e.MaxHp; e.FireT = 99f; e.FrozenT = e.FrostChillT = e.IceT = e.SlowT = 0f; e.StunT = EmbolusMocks.Stunned(k, t) ? 0.2f : 0f; e.Flash = 0f;
          ArenaApp.LkLifts[e.Id] = at.z; e.AirFrom = 0f; e.AirMax = 0.6f; e.AirT = at.z > 3f ? 0.3f : 0f;
          foreach (float b in f.Struck) if (t >= b && real - m.Real(b) < 0.07f) e.Flash = 0.1f;
        }
      }
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); set("camZoom", zoom); set("camFocus", home + look + new V2(eye, 0f) - new V2(lean.X, -lean.Y)); set("trauma", 0f);
      if (i >= from && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(var_("LKLABEL", "0") == "1" ? t.ToString("0.00") : today ? (i < 180 ? "IN THE GAME  Fire" : "IN THE GAME  Alt: Burst") : EmbolusMocks.Say(t)); }
      else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    public static class EmbolusMocks
    {
        /// A move: its body's keys from its own start (HemoClips.cs's letters; none at 0: it begins from wherever the last one left it), s until the next may take over, and what it does.
        sealed class Move { public string Name, Body; public float Len; public bool Alt; public Action<float> Do = t => { }; }
        /// A spear out of his hands: its middle, the way it points, px a unit of its own, turns a second about itself, whose hand its cord runs to (-1 left, 1 right, 0 none).
        sealed class Spear { public float T0, T1, Size = Thrown, Roll = 2.5f, Wake = 1f, Alpha = 1f; public int Cord; public Func<float, Vector3> At, Way; public Func<float, float> Grow, Hot, Taut; }
        struct Empty { public int Side; public float From, To, Grow; }

        // His guard: one spear up by the ear, the other ahead.
        const string Guard = "h 6 14 31|b 0 6|B 0 6|l 13 -12 25|c 3|n 8|w 14|s 0|u 0|p 0|r 0|y 0|g 0|R -6 7 0|L 7 -6 0|e 0|E 0";
        public const float Gap = 124f, Thrown = 1.27f; const float U = 12f / 18f * 1.04f;  // (px: how much further off than arm's length they stand; a thrown spear's size; a unit of the figure's)
        static readonly Vector2[] Near = { new Vector2(80f, -36f), new Vector2(92f, 6f), new Vector2(76f, 46f), new Vector2(122f, -14f), new Vector2(124f, 34f), new Vector2(112f, -62f) };
        static readonly Vector3 Mid = new Vector3(224f, -4f, 0f);  // the middle of them

        static readonly Dictionary<string, Move> Moves = new Dictionary<string, Move> {
            // ---- The chain ----
            { "cross", new Move { Name = "Crosscast", Len = 1.0f, Do = t => {
                    Cast(-1, t + 0.15f, t + 0.3f, t + 0.66f, t + 0.84f, V(292f, 52f, 9f)); Cast(1, t + 0.31f, t + 0.46f, t + 0.66f, t + 0.86f, V(294f, -68f, 9f)); },
                Body = "h .08 7 16 34,.16 0 18 41,.27 1 17 43,.31 24 6 35,.36 28 0 29,.42 20 -8 20,.54 22 12 29,.63 27 11 32,.74 5 18 32,.86 2 17 32,1 6 14 31|b .1 0 10,.27 0 14,.31 0 2,.36 -8 -10,.42 -30 -30,.54 0 0,.74 12 16,1 0 6"
                     + "|l .05 0 -18 41,.11 1 -17 43,.15 24 -6 35,.2 28 0 29,.28 14 -12 22,.4 -2 -15 24,.54 23 -11 30,.63 27 -10 32,.74 5 -18 32,.86 2 -17 32,1 13 -12 25|B .05 0 10,.11 0 14,.15 0 2,.2 8 -10,.28 30 -30,.54 0 0,.74 -12 16,1 0 6"
                     + "|w .1 -42,.15 10,.2 38,.27 46,.31 -10,.36 -42,.46 -24,.6 0,.74 0,.86 4,1 14|n .1 -12,.15 22,.2 32,.27 8,.31 28,.36 40,.48 20,.63 28,.74 -18,.86 -10,1 8|c .1 3,.15 5,.2 8,.27 5,.33 8,.5 5,.63 7,.74 9,.88 5,1 3|s .1 -8,.2 8,.28 8,.36 -8,.5 0"
                     + "|R .08 -8 8 3,.16 15 7 0,.28 15 7 0,.34 4 8 5,.42 -9 8 0,.74 -13 9 0,1 -6 7 0|L .16 -8 -8 0,.26 2 -7 5,.32 16 -7 0,.63 16 -7 0,.74 13 -7 0,1 7 -6 0|g .5 0,.6 .8,.74 0|E .09 0,.12 1,.24 1,.3 0,.62 0,.66 1,.76 1,.82 0|e .24 0,.28 1,.4 1,.46 0,.62 0,.66 1,.76 1,.82 0" } },
            { "drill", new Move { Name = "Vein Drill", Len = 1.2f, Do = t => {
                    float a = t + 0.26f, on = t + 0.38f, off = t + 0.86f; Func<float, Vector3> mid = x => Later(x) + V(x < on ? Mathf.Lerp(34f, 196f, (x - a) / (on - a)) : 196f + 56f * (x - on) / (off - on), 0f, 27f);
                    for (int i = 0; i < 2; i++) { float ph = i * MathX.Pi; Func<float, float> g = x => x * 34f + ph, r = x => 4f + 9f * S(x, a, on + 0.1f); Empties(i == 0 ? -1 : 1, a, off + 0.02f, 0.2f);
                        spears.Add(new Spear { T0 = a, T1 = off, Roll = 9f, Cord = i == 0 ? -1 : 1, Size = 1.5f, Wake = 1.3f, At = x => mid(x) + V(0f, Mathf.Cos(g(x)) * r(x), Mathf.Sin(g(x)) * r(x)), Way = x => V(1f, 0.34f * Mathf.Sin(g(x)), -0.34f * Mathf.Cos(g(x))).normalized, Taut = x => 1f }); }
                    fx.Add((app, glow) => app.EmDrill(mid, a, on, off, glow));
                    for (int k = 0; k < 6; k++) { int j = k; float s = on + 0.03f + 0.012f * k; var p = m.Foes[k].At(s); Blow(k, s, V(mid(off).x - 6f + 9f * (k % 3 - 1) - p.x, (k % 2 == 0 ? -1f : 1f) * (9f + 4f * (k / 2)) - p.y + 4f) * 0.82f, 5f, off - s - 0.02f, 0.1f, true); }
                    for (int i = 0; i < 9; i++) { float s = on + 0.05f * i; int k = new[] { 1, 0, 3, 2, 1, 4, 3, 5, 1 }[i]; Pierce(k, s, V(1f, 0.5f * Mathf.Sin(i * 2f), 0.3f), 0.72f, i == 0 ? 0.05f : 0.008f, i == 0 ? 5f : 2f); m.Foes[k].Struck.Add(s); }
                    Burst(off, () => mid(off), 112f, 1f); Blast(off, () => mid(off) - V(14f, 0f), 120f, 52f, 30f, 0.5f, 0.1f, 12f); },
                Body = "h .09 2 9 24,.17 0 8 25,.22 12 4 27,.26 28 3 30,.34 29 3 31,.82 29 3 31,.88 20 15 36,.98 10 20 33,1.08 8 18 30,1.2 6 14 31|b .09 -24 4,.17 -20 0,.26 0 0,.82 0 0,.98 14 20,1.2 0 6|l .09 9 -8 25,.17 6 -8 26,.22 16 -5 27,.26 28 -3 30,.34 29 -3 31,.82 29 -3 31,.88 20 -15 36,.98 10 -20 33,1.08 10 -16 28,1.2 13 -12 25|B .09 14 2,.17 10 0,.26 0 0,.82 0 0,.98 -14 20,1.2 0 6"
                     + "|w .09 44,.17 50,.26 -6,.82 -4,.98 0,1.2 14|n .09 10,.17 4,.26 38,.34 34,.5 38,.66 33,.82 38,.88 -14,.98 -8,1.2 8|c .09 8,.17 9,.26 8,.82 9,.9 2,1.2 3|s .17 -6,.3 0,.4 2,.5 -2,.6 2,.7 -2,.8 2,.9 0|R .1 -11 9 0,.2 -12 9 0,.3 -13 9 0,.84 -15 9 0,1.2 -6 7 0|L .1 2 -7 4,.17 6 -7 5,.25 17 -7 0,.84 16 -7 0,1 12 -7 0,1.2 7 -6 0"
                     + "|g .06 0,.18 1,.3 .6,.82 1,.88 0|e .18 0,.22 1,.34 1,.4 0,.84 0,.88 1,1 1,1.06 0|E .18 0,.22 1,.34 1,.4 0,.84 0,.88 1,1 1,1.06 0" } },
            { "root", new Move { Name = "Bloodroot", Len = 1.16f, Do = t => {
                    float a = t + 0.34f, down = t + 0.84f; Shake(a, 7f, 0.06f); var from = V(16f, 0f);
                    fx.Add((app, glow) => app.EmSplash(Later(a) + from, a, 1f, glow));
                    for (int k = 0; k < 6; k++)
                    {
                        int j = k; float at = a + 0.05f + (m.Foes[k].At(a) - Later(a) - from).magnitude / 1150f; Blow(k, at, V(0f, 0f), 0f, down - at, 0.35f, true); var p = m.Foes[k].At(at); var foot = V(p.x, p.y); floor.Add(app => app.EmVein(Later(a) + from, foot, a, at, down + 0.3f, j * 31));
                        Skewer(k, at, down, 27f + 5f * (k % 3), 34f, 0.3f); Cluster(foot, at, down, 62f + 6f * (k % 3), k);
                        Pierce(k, at + 0.01f, V(0.2f, 0f, 1f), 1f, k == 1 ? 0.05f : 0.01f, k == 1 ? 6f : 2f);
                    }
                    Shake(down, 5f, 0.03f); },
                Body = "h .1 4 12 36,.2 9 8 50,.28 10 8 50,.34 20 6 15,.56 19 6 14,.66 17 7 17,.76 10 15 40,.84 4 18 44,.96 6 16 34,1.16 6 14 31|b .1 0 20,.2 0 -50,.28 0 -62,.34 0 -76,.56 0 -76,.66 0 -76,.76 0 -20,.84 10 30,1 0 10,1.16 0 6|l .1 6 -12 36,.2 9 -8 50,.28 10 -8 50,.34 20 -6 15,.56 19 -6 14,.66 17 -7 17,.76 10 -15 40,.84 4 -18 44,.96 9 -15 30,1.16 13 -12 25|B .1 0 20,.2 0 -50,.28 0 -62,.34 0 -76,.66 0 -76,.76 0 -20,.84 -10 30,1 0 10,1.16 0 6"
                     + "|w .1 4,.2 0,.84 0,1.16 14|n .1 20,.2 -18,.28 -20,.34 44,.56 48,.66 42,.76 -10,.84 -18,1 0,1.16 8|c .1 10,.2 0,.28 0,.34 12,.56 13,.66 12,.76 1,.9 2,1.16 3|u .1 0,.2 15,.27 15,.34 0|R .1 -7 8 0,.2 -9 8 6,.34 -12 9 0,.7 -12 9 0,.84 -8 8 0,1.16 -6 7 0|L .1 7 -7 0,.2 8 -8 6,.34 11 -9 0,.7 11 -9 0,1.16 7 -6 0"
                     + "|g .34 0,.44 1,.62 1,.76 .4,.86 0|e .24 0,.28 1,.38 1,.44 0,.66 0,.7 1,.86 1,.94 0|E .24 0,.28 1,.38 1,.44 0,.66 0,.7 1,.86 1,.94 0" } },
            { "rain", new Move { Name = "Clot Rain", Len = 1.66f, Do = t => {
                    float a = t + 0.28f, off = t + 1.26f; for (int s = -1; s <= 1; s += 2) { int side = s; float up = a + (s > 0 ? 0f : 0.03f); Empties(s, up, t + 1.34f, 0.24f); var hand = Hand(s, up); spears.Add(new Spear { T0 = up, T1 = up + 0.26f, At = x => hand + V(90f * (x - up) / 0.26f, side * 12f * (x - up) / 0.26f, 560f * (x - up) / 0.26f), Roll = 6f, Wake = 1.6f }); }
                    fx.Add((app, glow) => app.EmSplash(Later(t) + V(0f, 0f), t + 0.24f, 0.7f, glow));
                    for (int i = 0; i < 16; i++)
                    {
                        float at = t + 0.66f + 0.024f * i; int k = i % 8 < 6 && i < 12 ? (i * 5) % 6 : -1; Vector3 c; if (i < 6) c = m.Foes[(i * 5) % 6].At(at); else { float g = i * 2.4f, r = 26f + 7.5f * (i - 5); c = Mid + V(Mathf.Cos(g) * r, Mathf.Sin(g) * r * 0.86f); } c.z = 0f;
                        var way = V(0.34f, 0.05f * EfN(i), -1f).normalized; var stick = c - way * 21f; int seed = i; spears.Add(new Spear { T0 = at - 0.1f, T1 = at, Size = 1.55f, Wake = 1.5f, Roll = 5f, At = x => stick - way * (420f * (at - x) / 0.1f), Way = x => way });
                        spears.Add(new Spear { T0 = at, T1 = off, Size = 1.55f, Wake = 0f, Roll = 0f, At = x => stick, Way = x => (way + V(0.16f * Mathf.Sin((x - at) * 75f) * Mathf.Exp(-(x - at) * 13f), 0f)).normalized, Hot = x => S(x, off - 0.3f, off) });
                        floor.Add(app => app.EmMark(c, t + 0.34f + 0.01f * seed, at)); fx.Add((app, glow) => app.EmSplash(c, at, 0.55f, glow)); floor.Add(app => app.EmPool(c, 15f, at, t + 1.9f, seed)); Shake(at, 2.6f, i == 0 ? 0.03f : 0f);
                        if (i < 6) { int f = (i * 5) % 6; Pierce(f, at, V(0.3f, 0f, -1f), 1f, 0.012f, 3f); Blow(f, at, V(5f, 0f), 2f, 0.16f, off - at - 0.1f, true); }
                        Burst(off + 0.012f * (i % 5), () => stick, i < 6 ? 46f : 34f, 0.55f);
                    }
                    Burst(off + 0.01f, () => Mid + V(0f, 0f, 16f), 128f, 1.25f); Crater(off, () => Mid, 92f); Blast(off, () => Mid, 126f, 46f, 46f, 0.9f, 0.14f, 16f, 0.56f); },
                Body = "h .1 8 14 16,.17 10 13 15,.25 8 10 54,.3 6 9 55,.5 8 14 42,.6 12 17 40,.7 9 17 49,.78 20 12 24,1.1 20 13 22,1.2 14 20 34,1.26 17 4 28,1.36 17 4 28,1.5 8 16 32,1.66 6 14 31|b .1 0 -20,.17 0 10,.25 0 84,1.3 0 20,1.66 0 6|l .1 8 -14 16,.17 10 -13 15,.25 8 -10 54,.3 6 -9 55,.5 8 -14 42,.6 12 -17 40,.7 9 -17 49,.78 20 -12 24,1.1 20 -13 22,1.2 14 -20 34,1.26 17 -4 28,1.36 17 -4 28,1.5 12 -15 28,1.66 13 -12 25|B .1 0 -20,.17 0 10,.25 0 84,1.3 0 20,1.66 0 6"
                     + "|w .1 0,1.4 0,1.66 14|n .1 32,.17 34,.25 -22,.36 -26,.5 6,.7 -16,.78 32,1.1 30,1.2 -6,1.26 30,1.36 30,1.66 8|c .1 12,.17 13,.25 -1,.36 1,.5 9,.7 1,.78 9,1.1 8,1.26 9,1.66 3|u .18 0,.28 24,.36 27,.5 0|R .1 -7 8 0,.28 -9 7 5,.5 -9 9 0,1.4 -10 9 0,1.66 -6 7 0|L .1 7 -7 0,.28 4 -7 9,.5 9 -8 0,1.4 10 -8 0,1.66 7 -6 0"
                     + "|g .04 0,.16 1,.28 0,.56 0,.7 1,.8 .5,1.2 1,1.28 0|e .18 0,.2 1,.34 1,.42 0,.7 0,.74 1,.84 1,.92 0,1.2 0,1.23 1,1.3 1,1.36 0|E .18 0,.2 1,.34 1,.42 0,.7 0,.74 1,.84 1,.92 0,1.2 0,1.23 1,1.3 1,1.36 0" } },
            { "wheel", new Move { Name = "Pinwheel", Len = 1.32f, Do = t => {
                    float a = t + 0.14f, b = t + 1.06f; Step(t + 0.1f, 0.34f, 74f); Step(t + 0.86f, 0.34f, -74f); Func<float, float> turn = x => (-60f + 980f * (0.3f * (x - a) / (b - a) + 0.7f * S(x, a - 0.2f, b + 0.25f))) * Mathf.Deg2Rad, rad = x => 24f + 128f * S(x, a, a + 0.3f) * (1f - S(x, b - 0.24f, b));
                    for (int s = -1; s <= 1; s += 2) { int side = s; float ph = s > 0 ? 0f : MathX.Pi; Empties(s, a, b, 0f); spears.Add(new Spear { T0 = a, T1 = b, Cord = s, Size = 1.75f, Wake = 1.7f, Roll = 2f, Taut = x => 1f, At = x => Later(x) + V(Mathf.Cos(turn(x) + ph) * rad(x), Mathf.Sin(turn(x) + ph) * rad(x), 24f), Way = x => V(0.55f * Mathf.Cos(turn(x) + ph) - 0.84f * Mathf.Sin(turn(x) + ph), 0.55f * Mathf.Sin(turn(x) + ph) + 0.84f * Mathf.Cos(turn(x) + ph), 0.02f).normalized }); }
                    fx.Add((app, glow) => app.EmWheel(x => Later(x) + V(0f, 0f, 24f), turn, rad, a, b, glow)); Mow(a, b, 30f, 15f, 8f, 0.25f, 0.24f); },
                Body = "h .1 -2 16 26,.18 10 20 32,.5 9 22 34,.9 9 22 34,1.04 12 16 32,1.14 2 18 30,1.32 6 14 31|b .1 90 0,.18 0 0,1.1 0 0,1.32 0 6|l .1 4 -18 26,.18 10 -20 32,.5 9 -22 34,.9 9 -22 34,1.04 12 -16 32,1.14 8 -16 28,1.32 13 -12 25|B .1 -90 0,.18 0 0,1.32 0 6|y .1 -50,.2 30,.5 300,.8 640,.96 780,1.08 720,1.32 720"
                     + "|w .1 30,.2 -10,1 0,1.32 14|n .1 14,.24 4,.6 -2,1 8,1.14 20,1.32 8|c .1 9,.26 5,.6 3,1 7,1.14 8,1.32 3|u .14 0,.3 5,.8 6,1 0|R .1 -11 9 0,.3 -4 8 1,.9 -4 8 1,1.06 -11 9 0,1.32 -6 7 0|L .1 9 -8 0,.3 4 -7 4,.9 4 -7 4,1.06 11 -8 0,1.32 7 -6 0|g .1 0,.2 .7,.9 .7,1.06 0|e .08 0,.14 1,1 1,1.1 0|E .08 0,.14 1,1 1,1.1 0" } },
            { "line", new Move { Name = "Bloodline", Len = 1.3f, Do = t => {
                    float a = t + 0.15f, hit = t + 0.25f, go = t + 0.36f, on = t + 0.5f, off = t + 0.84f; Step(go, on - go, 172f); Step(t + 0.6f, 0.36f, -172f); var hand = Hand(1, a); var end = Foe(1, hit, 25f);
                    Empties(1, a, off + 0.04f, 0.2f); Func<float, Vector3> stuck = x => Vector3.Lerp(hand, Foe(1, x, 25f), Mathf.Clamp01((x - a) / (hit - a))); spears.Add(new Spear { T0 = a, T1 = off, Cord = 1, Wake = 1.2f, At = stuck, Way = x => V(1f, -0.06f, x < hit ? 0f : -0.12f).normalized, Taut = x => 1f, Hot = x => S(x, on, off) });
                    Pierce(1, hit, V(1f, 0f), 1f, 0.04f, 4f); Blow(1, hit, V(9f, 0f), 2f, 0.2f, 0.4f, true);
                    fx.Add((app, glow) => app.EmRush(x => Later(x), go, on, glow));
                    Empties(-1, on + 0.07f, off + 0.04f, 0.2f); spears.Add(new Spear { T0 = on + 0.07f, T1 = off, Wake = 0f, Roll = 0f, At = x => Foe(1, x, 27f) + V(-4f, -7f), Way = x => V(0.94f, 0.26f, -0.18f).normalized, Hot = x => S(x, on, off) });
                    Pierce(1, on, V(1f, 0.1f), 1.7f, 0.1f, 9f); Blow(1, on, V(26f, 0f), 12f, 0.32f, 0.3f, true); foreach (int k in new[] { 0, 2, 3, 4 }) { int j = k; var d = (m.Foes[k].At(on) - Foe(1, on, 0f)); d.z = 0f; Pierce(k, on + 0.02f, d.normalized, 0.8f, 0.004f, 1f); Blow(k, on + 0.02f, d.normalized * 20f, 10f, 0.3f, 0.2f, true); }
                    fx.Add((app, glow) => app.EmSplash(Later(t + 0.94f), t + 0.95f, 0.7f, glow));
                    Burst(off, () => Foe(1, off, 24f), 104f, 1.1f); Crater(off, () => Foe(1, off, 0f), 62f); Blast(off, () => Foe(1, off, 0f), 104f, 46f, 34f, 0.5f, 0.11f, 12f); },
                Body = "h .06 3 18 41,.11 2 18 43,.15 23 7 36,.2 28 2 29,.3 25 8 29,.36 27 9 30,.48 6 17 30,.6 2 16 28,.74 10 9 24,.9 12 16 28,1.02 10 18 32,1.3 6 14 31|b .11 0 12,.15 0 2,.3 0 0,.48 20 10,1.02 0 14,1.3 0 6|l .06 16 -10 31,.15 4 -16 26,.3 -4 -16 27,.4 -2 -15 29,.47 22 -5 31,.5 29 -2 29,.58 28 -3 29,.66 12 -14 30,.76 10 -9 24,.9 12 -16 28,1.02 12 -17 28,1.3 13 -12 25|B .11 0 4,.3 8 8,.47 0 0,.58 0 -4,1.02 0 10,1.3 0 6"
                     + "|w .1 44,.15 -10,.22 -34,.36 -38,.47 20,.5 40,.58 40,.7 0,1.02 4,1.3 14|n .1 -12,.15 24,.22 34,.34 30,.42 46,.5 36,.58 34,.68 0,.9 26,1.02 18,1.3 8|c .1 3,.2 8,.34 9,.42 1,.5 6,.58 8,.7 6,.94 11,1.1 7,1.3 3|u .34 0,.42 11,.5 5,.57 6,.72 44,.82 36,.95 0|p .58 0,.68 -110,.8 -270,.9 -350,.95 -360,1.3 -360"
                     + "|R .1 -9 8 0,.3 -11 8 0,.42 -14 7 5,.5 -11 8 0,.57 -9 8 0,.7 4 7 6,.95 -11 9 0,1.3 -6 7 0|L .1 9 -6 0,.17 17 -7 0,.3 16 -7 0,.42 10 -6 9,.5 18 -6 8,.57 17 -6 8,.7 5 -7 6,.95 10 -8 0,1.3 7 -6 0|g .22 0,.34 .8,.46 0|e .1 0,.13 1,.24 1,.3 0,.36 .8,.5 .8,.6 0|E .38 0,.42 1,.58 1,.9 1,.96 0" } },

            // ---- The Alts, each by itself ----
            { "impaler", new Move { Name = "Impaler", Alt = true, Len = 2.0f, Do = t => {
                    float a = t + 0.3f, up = t + 0.78f, off = t + 1.44f; Shake(a, 8f, 0.07f); fx.Add((app, glow) => app.EmSplash(Later(a) + V(15f, 0f), a, 1.1f, glow));
                    for (int i = -1; i <= 1; i++) { int j = i; floor.Add(app => app.EmVein(Later(a) + V(15f, 4f * j), Mid + V(-30f, 30f * j), a, a + 0.15f, t + 2.1f, j * 17 + 90)); } floor.Add(app => app.EmPool(Mid, 124f, a + 0.13f, t + 2.2f, 5)); fx.Add((app, glow) => app.EmSimmer(Mid, 112f, a + 0.16f, up, glow));
                    for (int i = 0; i < 3; i++) Shake(t + 0.46f + 0.1f * i, 2f + i);
                    Spike(Mid + V(4f, 4f), V(0.05f, 0f, 1f), 148f, 11f, up, off, 1); for (int i = 0; i < 9; i++) { float g = i * MathX.Tau / 9f + 0.2f, r = 34f + 6f * EfN(i); Spike(Mid + V(Mathf.Cos(g) * r, Mathf.Sin(g) * r), V(Mathf.Cos(g) * 0.16f, Mathf.Sin(g) * 0.16f, 1f), 92f + 18f * EfN(i + 4), 7.5f, up + 0.03f + 0.004f * i, off + 0.01f * (i % 4), 10 + i); }
                    for (int i = 0; i < 16; i++) { float g = i * MathX.Tau / 16f, r = 82f + 12f * EfN(i + 30); Spike(Mid + V(Mathf.Cos(g) * r, Mathf.Sin(g) * r), V(Mathf.Cos(g) * 0.42f, Mathf.Sin(g) * 0.42f, 1f), 58f + 16f * EfN(i + 50), 6f, up + 0.07f + 0.005f * (i % 5), off + 0.02f + 0.01f * (i % 5), 30 + i); }
                    for (int k = 0; k < 6; k++) { int j = k; var p = m.Foes[k].At(up); float at = up + 0.02f + 0.008f * k; Skewer(k, at, off, 56f + 9f * (k * 2 % 5), 30f, 0.9f); Spike(V(p.x, p.y), V(0.04f * EfN(k), 0.05f * EfN(k + 3), 1f), 100f + 9f * (k * 2 % 5), 8f, at - 0.01f, off, 60 + k); Pierce(k, at + 0.02f, V(0.1f, 0f, 1f), 1.35f, 0.006f, 2f); m.Foes[k].Struck.Add(t + 1.1f); m.Foes[k].Struck.Add(off); Burst(off + 0.01f * k, () => Foe(j, off, 20f), 44f, 0.6f); }
                    Shake(up + 0.01f, 16f, 0.12f); Crater(up, () => Mid, 84f); Shake(off, 15f, 0.12f); Burst(off, () => Mid + V(0f, 0f, 44f), 146f, 1.3f); },
                Body = "h .1 5 12 40,.2 8 7 51,.25 8 7 52,.3 20 6 14,.66 20 6 13,.72 19 7 13,.79 13 12 46,.86 11 13 52,1.28 11 13 53,1.36 12 20 44,1.44 15 3 30,1.56 15 3 29,1.76 8 15 31,2 6 14 31|b .1 0 30,.2 0 -56,.3 0 -78,.72 0 -78,.79 0 30,.86 0 72,1.28 0 76,1.36 20 50,1.44 -50 40,1.56 -50 38,1.76 0 10,2 0 6|l .1 7 -12 40,.2 8 -7 51,.25 8 -7 52,.3 20 -6 14,.66 20 -6 13,.72 19 -7 13,.79 13 -12 46,.86 11 -13 52,1.28 11 -13 53,1.36 12 -20 44,1.44 15 -3 30,1.56 15 -3 29,1.76 12 -14 27,2 13 -12 25|B .1 0 30,.2 0 -56,.3 0 -78,.72 0 -78,.79 0 30,.86 0 72,1.28 0 76,1.36 -20 50,1.44 50 40,1.56 50 38,1.76 0 10,2 0 6"
                     + "|w .1 0,1.6 0,2 14|n .1 10,.2 -20,.3 46,.5 50,.72 52,.79 0,.86 -22,1.28 -20,1.36 -24,1.44 26,1.56 28,2 8|c .1 8,.2 0,.3 13,.5 13,.72 14,.79 4,.86 0,1.28 1,1.44 9,1.56 9,2 3|u .12 0,.2 14,.24 14,.3 0,.76 0,.85 5,.94 0|s .5 0,.55 2,.6 -2,.65 2,.7 0|R .1 -7 8 0,.3 -11 10 0,.72 -11 10 0,.86 -9 9 0,1.6 -9 9 0,2 -6 7 0|L .1 7 -7 0,.3 11 -10 0,.72 11 -10 0,.86 9 -9 0,1.6 9 -9 0,2 7 -6 0"
                     + "|g .3 0,.44 1,.72 1,.86 .5,1.28 1,1.44 0|e .2 0,.24 1,.34 1,.4 0,.72 0,.75 1,.9 1,1 0,1.36 0,1.39 1,1.48 1,1.56 0|E .2 0,.24 1,.34 1,.4 0,.72 0,.75 1,.9 1,1 0,1.36 0,1.39 1,1.48 1,1.56 0" } },
            { "great", new Move { Name = "Great Embolus", Alt = true, Len = 2.1f, Do = t => {
                    float a = t + 0.14f, made = t + 0.3f, go = t + 0.94f, hit = t + 1.03f, stop = t + 1.2f, off = t + 1.5f; var way = V(1f, 0f, -0.16f).normalized; Func<float, Vector3> over = x => Later(x) + V(4f - 26f * S(x, t + 0.74f, t + 0.88f), 0f, 66f + Lift(x) * U);
                    for (int s = -1; s <= 1; s += 2) { int side = s; var hand = Hand(s, a); Empties(s, a, t + 1.66f, 0.26f); spears.Add(new Spear { T0 = a, T1 = made, Roll = 8f, At = x => { float u = (x - a) / (made - a); return Vector3.Lerp(hand, over(x), u) + V(0f, side * 26f * Mathf.Sin(MathX.Pi * u), 14f * Mathf.Sin(MathX.Pi * u)); }, Way = x => V(1f, -side * 0.5f * (1f - S(x, a, made)), 0.1f).normalized }); }
                    Func<float, Vector3> mid = x => { if (x < go) return over(x); var o = over(go); var e = V(206f, -4f, 30f); return x < hit ? Vector3.Lerp(o, e, (x - go) / (hit - go)) : e + V(34f * (1f - Mathf.Pow(1f - Mathf.Clamp01((x - hit) / (stop - hit)), 2f)), 0f, -5f * S(x, hit, stop)); };
                    for (int part = 0; part < 2; part++) spears.Add(new Spear { T0 = part == 0 ? made : go, T1 = part == 0 ? go : off, Roll = part == 0 ? 1.6f : 0f, Wake = part == 0 ? 0f : 1.7f, At = mid, Way = x => x < go ? V(1f, 0f, 0.05f).normalized : way, Grow = x => Thrown + 3.1f * S(x, made - 0.04f, t + 0.8f) * (1f + 0.04f * Mathf.Sin(x * 40f)), Hot = x => 0.35f * S(x, made, t + 0.8f) + 0.65f * S(x, stop, off) });
                    fx.Add((app, glow) => app.EmGather(over, 78f, t + 0.1f, go - 0.06f, glow)); Shake(made, 3f); Shake(t + 0.56f, 4f); Shake(t + 0.74f, 5f); Shake(go, 8f, 0.03f);
                    fx.Add((app, glow) => app.EmSplash(Later(go) - V(8f, 0f), go, 0.9f, glow)); floor.Add(app => app.EmTrench(V(120f, -2f), V(282f, -4f), go + 0.04f, stop, t + 2.3f));
                    for (int k = 0; k < 6; k++) { var p = m.Foes[k].At(hit); float at = hit + 0.0011f * (p.x - 198f); bool on = k == 1 || k == 3; var w = on ? V(252f + 10f * (k - 1) - p.x, -4f - p.y) : V(20f, p.y > 0f ? 30f : -30f); Pierce(k, at, V(1f, on ? 0f : Mathf.Sign(p.y) * 0.5f, 0.1f), on ? 1.6f : 1f, k == 1 ? 0.11f : 0.012f, k == 1 ? 12f : 3f); Blow(k, at, w, on ? 4f : 24f, on ? stop - at : 0.34f, 0.5f, true); int me = k; if (on) extra.Add((j, x) => j == me && x > at && x < off ? V(0f, 0f, 8f * S(x, at, at + 0.06f)) : Vector3.zero); }
                    Veins(t, stop, off); Crater(off, () => V(250f, -4f), 118f); Burst(off, () => V(250f, -4f, 26f), 168f, 1.6f); for (int i = 0; i < 12; i++) { float g = i * MathX.Tau / 12f + 0.2f, r = 40f + 10f * EfN(i); Spike(V(250f + Mathf.Cos(g) * r, -4f + Mathf.Sin(g) * r), V(Mathf.Cos(g) * 0.8f, Mathf.Sin(g) * 0.8f, 1f), 58f + 14f * EfN(i + 9), 6.5f, off + 0.006f * (i % 4), off + 0.34f + 0.012f * (i % 5), 200 + i); }
                    Blast(off, () => V(244f, -4f), 166f, 56f, 52f, 1f, 0.16f, 20f, 0.6f); },
                Body = "h .08 8 16 24,.14 10 12 50,.22 8 12 55,.3 6 8 54,.72 4 7 52,.86 -5 8 54,.94 20 5 42,1.0 27 3 24,1.14 24 4 16,1.3 20 8 18,1.44 18 14 32,1.56 12 18 36,1.8 7 16 32,2.1 6 14 31|b .08 0 40,.3 0 8,.94 0 0,1.56 0 20,2.1 0 6|l .08 8 -16 24,.14 10 -12 50,.22 8 -12 55,.3 6 -8 54,.72 4 -7 52,.86 -5 -8 54,.94 20 -5 42,1.0 27 -3 24,1.14 24 -4 16,1.3 20 -8 18,1.44 18 -14 32,1.56 12 -18 36,1.8 11 -14 28,2.1 13 -12 25|B .08 0 40,.3 0 8,.94 0 0,1.56 0 20,2.1 0 6"
                     + "|w .1 0,1.7 0,2.1 14|n .08 16,.16 -12,.3 -8,.5 -2,.72 2,.86 -32,.94 22,1.0 44,1.14 46,1.3 36,1.46 4,1.56 -12,1.8 0,2.1 8|c .08 8,.16 1,.3 3,.5 7,.7 10,.8 11,.88 1,.96 4,1.02 12,1.2 12,1.46 6,1.56 2,2.1 3|u .8 0,.9 20,.95 16,1.02 0|s .34 0,.4 1.5,.46 -1.5,.52 1.5,.58 -1.5,.64 1.5,.72 0|R .1 -8 9 0,.3 -9 9 0,.8 -10 9 0,.9 -14 8 4,1.02 -12 9 0,1.7 -12 9 0,2.1 -6 7 0|L .1 8 -8 0,.3 9 -8 0,.8 9 -8 0,.9 8 -7 9,1.02 18 -8 0,1.7 16 -8 0,2.1 7 -6 0"
                     + "|g .2 0,.34 1,.84 1,.94 0|e .08 0,.1 1,.2 1,.26 0,.86 0,.9 1,1.04 1,1.12 0|E .08 0,.1 1,.2 1,.26 0,.86 0,.9 1,1.04 1,1.12 0" } },
            { "maiden", new Move { Name = "Iron Maiden", Alt = true, Len = 1.95f, Do = t => {
                    float a = t + 0.2f, shut = t + 0.92f, on = t + 1.0f, off = t + 1.4f; const int N = 14;
                    for (int s = -1; s <= 1; s += 2) { int side = s; var hand = Hand(s, a); Empties(s, a, off + 0.06f, 0.24f); var to = Mid + V(-20f, side * 112f, 78f); spears.Add(new Spear { T0 = a, T1 = a + 0.2f, Roll = 5f, Wake = 1.5f, At = x => { float u = (x - a) / 0.2f; return Vector3.Lerp(hand, to, u) + V(0f, side * 20f * Mathf.Sin(MathX.Pi * u), 26f * Mathf.Sin(MathX.Pi * u)); } }); fx.Add((app, glow) => app.EmSplash(to, a + 0.2f, 0.6f, glow)); }
                    Func<float, float> turn = x => 0.9f * S(x, a + 0.1f, shut) + 0.2f * (x - a), rad = x => x < shut ? 116f + 12f * S(x, shut - 0.14f, shut) - 14f * S(x, a + 0.1f, a + 0.5f) : x < off ? Mathf.Lerp(114f, 27f, Mathf.Pow(Mathf.Clamp01((x - shut) / (on - shut)), 1.6f)) : 27f + 150f * (1f - Mathf.Pow(1f - Mathf.Clamp01((x - off) / 0.26f), 2f));
                    for (int i = 0; i < N; i++)
                    {
                        float born = a + 0.17f + 0.02f * (i % 7), ph = (i % 7) * MathX.Pi / 7f * (i < 7 ? 1f : -1f) + (i < 7 ? 0.22f : -0.22f) - MathX.Pi / 2f + (i < 7 ? 0f : 0f), high = i % 2 == 0 ? 62f : 40f; Func<float, float> g = x => ph + turn(x); Func<float, float> z = x => x < off ? Mathf.Lerp(high, 30f, S(x, shut, on)) : 30f + 34f * (x - off) / 0.26f;
                        spears.Add(new Spear { T0 = born, T1 = off + 0.26f, Size = 1.75f, Wake = 1.2f, Roll = 1.5f, Grow = x => 1.75f * S(x, born - 0.03f, born + 0.12f) * (1f - 0.8f * S(x, off + 0.08f, off + 0.26f)), Hot = x => 0.9f * S(x, shut - 0.2f, shut) * (1f - S(x, on, on + 0.2f)), At = x => Mid + V(Mathf.Cos(g(x)) * rad(x), Mathf.Sin(g(x)) * rad(x), z(x)), Way = x => x < off ? V(-Mathf.Cos(g(x)), -Mathf.Sin(g(x)), -0.28f * (1f - S(x, shut, on))).normalized : V(Mathf.Cos(g(x) - 9f * (x - off)), Mathf.Sin(g(x) - 9f * (x - off)), 0.4f).normalized });
                    }
                    fx.Add((app, glow) => app.EmRing(Mid, x => rad(x) + 20f, turn, N, a + 0.2f, shut + 0.05f, glow)); floor.Add(app => app.EmPool(Mid, 62f, on, t + 2.2f, 9));
                    for (int k = 0; k < 6; k++) { var p = m.Foes[k].At(shut); float h = k * MathX.Tau / 6f, s = shut + 0.045f + 0.004f * k; Blow(k, s, Mid + V(Mathf.Cos(h) * 15f, Mathf.Sin(h) * 14f) - V(p.x, p.y), 4f, 0.06f, 0.4f, true); var d = V(Mid.x - p.x, Mid.y - p.y).normalized; Pierce(k, on + 0.003f * k, d, 1.15f, k == 0 ? 0.15f : 0.004f, k == 0 ? 14f : 2f); m.Foes[k].Struck.Add(on); m.Foes[k].Struck.Add(t + 1.16f); Lifts(k, on, off, 7f); }
                    Burst(on, () => Mid + V(0f, 0f, 26f), 70f, 0.9f); Crater(off, () => Mid, 88f); Burst(off, () => Mid + V(0f, 0f, 24f), 150f, 1.5f); Blast(off, () => Mid, 140f, 56f, 46f, 0.9f, 0.14f, 17f, 0.58f); },
                Body = "h .09 2 17 22,.15 4 17 24,.2 20 14 44,.28 17 20 47,.44 12 24 42,.78 10 25 43,.88 3 25 44,.95 20 3 32,1.0 21 2 31,1.26 20 3 30,1.34 17 5 29,1.42 12 23 38,1.56 9 22 36,1.95 6 14 31|b .15 0 10,.2 20 40,1.42 0 20,1.95 0 6|l .09 6 -17 22,.15 4 -17 24,.2 20 -14 44,.28 17 -20 47,.44 12 -24 42,.78 10 -25 43,.88 3 -25 44,.95 20 -3 32,1.0 21 -2 31,1.26 20 -3 30,1.34 17 -5 29,1.42 12 -23 38,1.56 11 -19 32,1.95 13 -12 25|B .15 0 10,.2 -20 40,1.42 0 20,1.95 0 6"
                     + "|w .1 0,1.6 0,1.95 14|n .09 18,.15 20,.2 -8,.3 -14,.78 -10,.88 -20,.95 26,1.0 30,1.26 28,1.34 34,1.42 -18,1.56 -12,1.95 8|c .09 8,.15 9,.2 1,.44 3,.78 4,.88 1,.95 8,1.26 9,1.34 11,1.42 1,1.95 3|u .16 0,.24 9,.34 0,.86 0,.9 6,.95 0,1.36 0,1.44 6,1.54 0|R .1 -7 8 0,.2 -9 9 0,.9 -9 9 0,.96 -13 9 0,1.5 -13 9 0,1.95 -6 7 0|L .1 7 -7 0,.2 8 -8 0,.88 8 -8 5,.95 17 -8 0,1.5 16 -8 0,1.95 7 -6 0"
                     + "|g .26 0,.5 1,.9 1,.98 .7,1.34 1,1.44 0|e .14 0,.17 1,.3 1,.36 0,.88 0,.91 1,1 1,1.06 0,1.36 0,1.39 1,1.5 1,1.58 0|E .14 0,.17 1,.3 1,.36 0,.88 0,.91 1,1 1,1.06 0,1.36 0,1.39 1,1.5 1,1.58 0" } },
            { "tourniquet", new Move { Name = "Tourniquet", Alt = true, Len = 1.95f, Do = t => {
                    float a = t + 0.18f, ring = t + 0.32f, done = t + 0.84f, tight = t + 1.02f, hauled = t + 1.28f, off = t + 1.42f; Func<float, Vector3> c = x => Mid + V(-88f * S(x, t + 1.08f, hauled), 2f * S(x, t + 1.08f, hauled)); Func<float, float> rad = x => Mathf.Lerp(104f, 72f, S(x, ring, done)) + (20f - 72f) * S(x, done + 0.04f, tight); 
                    Func<int, float, float> ang = (s, x) => s * (-2.3f + 9.6f * Mathf.Clamp01((x - ring) / (done - ring))); Func<int, float, float> zed = (s, x) => 26f + s * 9f - s * 16f * Mathf.Clamp01((x - ring) / (done - ring));
                    for (int s = -1; s <= 1; s += 2)
                    {
                        int side = s; var hand = Hand(s, a); Empties(s, a, t + 1.6f, 0f); Func<float, Vector3> round = x => c(x) + V(Mathf.Cos(ang(side, x)) * rad(x), Mathf.Sin(ang(side, x)) * rad(x), zed(side, x)); var first = round(ring);
                        Func<float, Vector3> at = x => x < ring ? Vector3.Lerp(hand, first, (x - a) / (ring - a)) : x < off ? round(Mathf.Min(x, done)) - c(Mathf.Min(x, done)) * 0f + (x > done ? round(x) - round(done) : Vector3.zero) : Vector3.Lerp(round(off), Hand(side, t + 1.6f), (x - off) / (t + 1.6f - off)) + V(0f, 0f, 24f * Mathf.Sin(MathX.Pi * (x - off) / (t + 1.6f - off)));
                        spears.Add(new Spear { T0 = a, T1 = t + 1.6f, Size = 1.6f, Roll = 3f, Wake = 1.3f, At = at, Way = x => { if (x >= off) return (at(x) - Hand(side, t + 1.6f)).normalized; if (x < ring) return (first - hand).normalized; float g = ang(side, x) + side * (MathX.Pi / 2f + 0.25f * S(x, done, tight)); return V(Mathf.Cos(g), Mathf.Sin(g), x > done ? -0.3f : 0f).normalized; } });
                        fx.Add((app, glow) => app.EmLoops(side, c, rad, ang, zed, ring, done, a, off, hand, glow));
                    }
                    for (int k = 0; k < 6; k++)
                    {
                        var p = m.Foes[k].At(done); float h = k * MathX.Tau / 6f; var to = Mid + V(Mathf.Cos(h) * 12f, Mathf.Sin(h) * 11f); Blow(k, done + 0.07f + 0.004f * k, to - V(p.x, p.y), 3f, tight - done - 0.07f, 0.5f, true); Blow(k, t + 1.08f, V(-88f, 2f), 20f, hauled - t - 1.08f, 0.1f, true);
                        for (int i = 0; i < 2; i++) { float s = ring + 0.1f + 0.19f * i + 0.022f * k; Pierce(k, s, V(Mathf.Cos(h), Mathf.Sin(h), 0.2f), 0.5f, 0f, 1f); m.Foes[k].Struck.Add(s); } Pierce(k, tight, V(Mathf.Cos(h), Mathf.Sin(h), 0.4f), 0.85f, k == 0 ? 0.1f : 0.002f, k == 0 ? 9f : 1f); m.Foes[k].Struck.Add(tight);
                    }
                    Shake(hauled, 5f); Crater(off, () => c(off), 78f); Burst(off, () => c(off) + V(0f, 0f, 24f), 136f, 1.45f); Blast(off, () => c(off) - V(16f, 0f), 132f, 74f, 44f, 0.9f, 0.14f, 17f, 0.56f); },
                Body = "h .08 2 18 30,.13 1 17 33,.18 23 15 32,.26 22 18 30,.4 20 15 32,.56 21 19 30,.7 20 14 33,.84 24 10 31,.94 22 12 30,1.02 10 15 30,1.08 22 9 31,1.28 2 14 26,1.38 6 16 32,1.42 15 2 30,1.5 14 8 34,1.58 20 10 32,1.66 8 17 32,1.95 6 14 31|b .13 20 6,.18 30 0,.84 0 0,1.5 0 10,1.58 0 0,1.95 0 6|l .08 2 -18 30,.13 1 -17 33,.18 23 -15 32,.26 22 -18 30,.4 20 -15 32,.56 21 -19 30,.7 20 -14 33,.84 24 -10 31,.94 22 -12 30,1.02 10 -15 30,1.08 22 -9 31,1.28 2 -14 26,1.38 6 -16 32,1.42 15 -2 30,1.5 14 -8 34,1.58 20 -10 32,1.66 10 -16 30,1.95 13 -12 25|B .13 -20 6,.18 -30 0,.84 0 0,1.5 0 10,1.58 0 0,1.95 0 6"
                     + "|w .1 0,1.02 0,1.28 10,1.42 0,1.95 14|n .1 -6,.18 28,.3 14,.56 10,.84 22,.94 24,1.02 -18,1.08 24,1.2 -18,1.28 -28,1.38 -16,1.42 28,1.56 14,1.66 -6,1.95 8|c .1 4,.18 7,.56 5,.84 7,1.02 8,1.28 11,1.42 8,1.66 5,1.95 3|s .3 0,.44 5,.6 -5,.76 4,.9 0|R .1 -8 8 0,.18 -10 9 0,.9 -10 9 0,1.04 -14 9 0,1.28 -15 9 0,1.6 -12 9 0,1.95 -6 7 0|L .1 2 -7 4,.17 14 -8 0,1.0 15 -8 0,1.28 14 -8 0,1.6 12 -7 0,1.95 7 -6 0"
                     + "|g .2 0,.34 .8,1.3 1,1.44 0|e .12 0,.15 1,.26 1,.32 0,.94 0,.97 1,1.06 0,1.1 1,1.28 1,1.34 0,1.38 1,1.48 1,1.54 0|E .12 0,.15 1,.26 1,.32 0,.94 0,.97 1,1.06 0,1.1 1,1.28 1,1.34 0,1.38 1,1.48 1,1.54 0" } },
            { "descent", new Move { Name = "Crimson Descent", Alt = true, Len = 1.95f, Do = t => {
                    float a = t + 0.28f, land = t + 0.92f, off = t + 1.44f; Step(t + 0.5f, 0.3f, 206f); Func<Vector3> c = () => V(206f, -4f);
                    fx.Add((app, glow) => app.EmSimmer(Later(t), 34f, t + 0.06f, a, glow)); fx.Add((app, glow) => app.EmJet(x => Later(x) + V(0f, 0f, Lift(x) * U), a, t + 0.56f, glow)); fx.Add((app, glow) => app.EmSplash(Later(a), a, 1.3f, glow)); Shake(a, 8f); floor.Add(app => app.EmPool(Later(a), 30f, t + 0.08f, t + 1.3f, 3));
                    floor.Add(app => app.EmPool(c(), 74f, t + 0.56f, t + 2.1f, 7)); fx.Add((app, glow) => app.EmComet(x => Later(x) + V(0f, 0f, Lift(x) * U), t + 0.8f, land, glow));
                    Crater(land, c, 118f); Burst(land, () => c() + V(0f, 0f, 18f), 120f, 1.3f); Shake(land, 20f, 0.16f);
                    for (int i = 0; i < 9; i++) { float g = i * MathX.Tau / 9f + 0.3f; Spike(c() + V(Mathf.Cos(g) * 42f, Mathf.Sin(g) * 42f), V(Mathf.Cos(g) * 0.75f, Mathf.Sin(g) * 0.75f, 1f), 62f + 8f * EfN(i), 7f, land + 0.02f, off, 300 + i); } for (int i = 0; i < 15; i++) { float g = i * MathX.Tau / 15f; Spike(c() + V(Mathf.Cos(g) * 88f, Mathf.Sin(g) * 88f), V(Mathf.Cos(g) * 0.95f, Mathf.Sin(g) * 0.95f, 1f), 54f + 12f * EfN(i + 20), 6f, land + 0.07f, off + 0.03f, 320 + i); }
                    for (int k = 0; k < 6; k++) { int j = k; var p = m.Foes[k].At(land); var d = V(p.x - 206f, p.y + 4f); float r = d.magnitude; d = r < 14f ? V(1f, 0.2f).normalized : d.normalized; float at = land + 0.02f + 0.0006f * r; Blow(k, at, d * Mathf.Max(8f, 74f - r), 20f, 0.14f, 0.3f, true); Skewer(k, at + 0.06f, off, 40f + 6f * (k % 3), 26f, 0.8f); Pierce(k, at, d + V(0f, 0f, 0.8f), 1.3f, 0.005f, 2f); m.Foes[k].Struck.Add(off); Burst(off + 0.01f * k, () => Foe(j, off, 20f), 48f, 0.65f); }
                    Burst(off, () => c() + V(0f, 0f, 30f), 128f, 1.2f); Blast(off, c, 170f, 78f, 26f, 0.8f, 0.1f, 14f, 0.6f); },
                Body = "h .12 8 15 14,.22 8 15 12,.3 4 8 54,.5 3 9 55,.6 6 12 52,.76 4 9 55,.86 12 6 42,.92 18 7 15,1.28 18 7 14,1.36 14 12 24,1.44 8 22 40,1.56 7 20 38,1.95 6 14 31|b .12 20 -20,.22 30 -10,.3 0 84,.5 0 86,.66 0 -40,.76 0 -74,.92 0 -78,1.28 0 -78,1.36 0 -40,1.44 20 30,1.95 0 6|l .12 8 -15 14,.22 8 -15 12,.3 4 -8 54,.5 3 -9 55,.6 6 -12 52,.76 4 -9 55,.86 12 -6 42,.92 18 -7 15,1.28 18 -7 14,1.36 14 -12 24,1.44 8 -22 40,1.56 9 -18 34,1.95 13 -12 25|B .12 -20 -20,.22 -30 -10,.3 0 84,.5 0 86,.66 0 -40,.76 0 -74,.92 0 -78,1.28 0 -78,1.36 0 -40,1.44 -20 30,1.95 0 6"
                     + "|w .1 0,1.5 0,1.95 14|n .12 34,.22 40,.3 -10,.5 -6,.66 10,.78 -18,.86 20,.92 46,1.28 46,1.36 30,1.44 -18,1.56 -12,1.95 8|c .12 12,.22 14,.3 -1,.5 0,.78 4,.92 14,1.28 14,1.36 11,1.44 1,1.95 3|u .26 0,.34 60,.44 190,.54 300,.66 330,.78 300,.86 130,.92 0|p .5 0,.72 -340,.82 -360,1.95 -360|R .1 -8 9 0,.28 -7 8 0,.4 -4 6 0,.8 -6 7 6,.92 -12 10 0,1.5 -12 10 0,1.95 -6 7 0|L .1 8 -8 0,.28 7 -7 0,.4 2 -5 0,.8 8 -7 8,.92 13 -9 0,1.5 12 -9 0,1.95 7 -6 0"
                     + "|g .04 0,.2 1,.34 0,.94 0,1.1 1,1.34 1,1.44 0|e .24 0,.28 1,.5 1,.7 .6,.94 1,1 0,1.34 0,1.38 1,1.52 1,1.6 0|E .24 0,.28 1,.5 1,.7 .6,.94 1,1 0,1.34 0,1.38 1,1.52 1,1.6 0" } },
        };

        /// The lists, played into each other.
        static readonly Dictionary<string, string> Shows = new Dictionary<string, string> {
            { "chain", "cross drill root rain" }, { "a-impaler", "impaler" }, { "a-great", "great" }, { "a-maiden", "maiden" }, { "a-tourniquet", "tourniquet" }, { "a-descent", "descent" },
        };
        /// The chain builder's clips: a move cut out of the list it belongs in (so the chain as proposed plays without a seam).
        static readonly Dictionary<string, string> Cuts = new Dictionary<string, string> {
            { "c-cross", "chain:0" }, { "c-drill", "chain:1" }, { "c-root", "chain:2" }, { "c-rain", "chain:3" }, { "c-wheel", "cross wheel:1" }, { "c-line", "cross line:1" },
        };
        public static float From, To;  // the part of the list a clip shows (s)

        static LightMock m; static List<Vector3> home, ends;  // where each enemy walks back to, and where it will be once every blow has run out
        static readonly Dictionary<int, int> walks = new Dictionary<int, int>(); static readonly List<Vector3> stun = new List<Vector3>();
        static readonly List<KeyValuePair<float, string>> said = new List<KeyValuePair<float, string>>(); static readonly List<Vector4> moved = new List<Vector4>(); static readonly List<Empty> empties = new List<Empty>();
        static readonly List<Spear> spears = new List<Spear>(); static readonly List<Func<int, float, Vector3>> extra = new List<Func<int, float, Vector3>>();
        static readonly List<Action<ArenaApp, bool>> fx = new List<Action<ArenaApp, bool>>(); static readonly List<Action<ArenaApp>> floor = new List<Action<ArenaApp>>();
        static ArenaApp.KtClip body;
        static Vector3 V(float x, float y, float z = 0f) => new Vector3(x, y, z);
        static float S(float t, float a, float b) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }
        static float EfN(int i) { uint h = (uint)(i * 7919 + 13) * 2654435761u; h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; return (h & 0xffff) / 32767.5f - 1f; }
        public static bool Stunned(int k, float t) { foreach (var s in stun) if ((int)s.x == k && t >= s.y && t < s.z) return true; return false; }
        public static string Say(float t) { string s = ""; foreach (var k in said) if (t >= k.Key) s = k.Value; return s; }
        /// How much of a hand's spear is in it: 0 while it's out, rising as a new one hardens.
        public static float Held(int side, float t) { foreach (var e in empties) if (e.Side == side && t >= e.From) { if (t < e.To) return 0f; if (t < e.To + e.Grow) return S(t, e.To, e.To + e.Grow); } return 1f; }
        public static void Pose(float[] v, float t) { for (int k = 0; k < v.Length; k++) v[k] = body.At(k, t, 0f); }
        public static Vector3 At(int k, float t) { var p = m.Foes[k].At(t); foreach (var e in extra) p += e(k, t); return p; }
        /// The camera keeps up with him, a little late.
        public static float Eye(float t) { float e = 0f; for (int i = 0; i < 16; i++) e += m.Base(t - 0.025f * i).x; return Mathf.Min(110f, e / 16f * 0.55f); }

        public static LightMock Of(string id)
        {
            int only = -1; if (Cuts.TryGetValue(id, out var cut)) { id = cut.Split(':')[0]; only = int.Parse(cut.Split(':')[1]); }
            bool listed = Shows.TryGetValue(id, out var line), show = listed && only < 0; var ids = (listed ? line : id).Split(' ');
            m = new LightMock { Glow = t => 0f }; walks.Clear(); fx.Clear(); floor.Clear(); moved.Clear(); said.Clear(); stun.Clear(); spears.Clear(); empties.Clear(); extra.Clear();
            foreach (var p in Near) m.Foes.Add(new LightMock.Foe { Stand = V(p.x + Gap, p.y) });
            home = m.Foes.Select(f => f.Stand).ToList(); ends = home.ToList();
            // the body: each move's keys laid after the last one's, from where that one had got to
            float lead = show ? 0.3f : 0f, at = lead; var starts = new List<float>(); var keys = new Dictionary<char, List<float[]>>();
            foreach (var g in Parse(Guard, true)) keys[g.Key] = new List<float[]> { g.Value[0], Copy(g.Value[0], lead) };
            for (int i = 0; i < ids.Length; i++)
            {
                var mv = Moves[ids[i]]; starts.Add(at); Lay(keys, Parse(mv.Body, false), at, Parse(Guard, true)); at += mv.Len;
                if (show) said.Add(new KeyValuePair<float, string>(starts[i], mv.Alt ? "ALT  " + mv.Name.ToUpperInvariant() : mv.Name));
            }
            float back = show ? 0.3f : 0.14f; var rest = Parse(Guard, true); foreach (var g in rest) g.Value[0] = Copy(g.Value[0], back);
            Lay(keys, rest, at, rest); m.Len = at + back + (show ? 0.35f : 0f);
            From = only < 0 ? 0f : starts[only]; To = only < 0 ? m.Len : only + 1 < ids.Length ? starts[only + 1] : at;
            foreach (var k in keys.Values) k.Add(Copy(k[k.Count - 1], m.Len + 9f));
            m.Body = Text(keys); body = new ArenaApp.KtClip(m.Body);
            m.Base = t => { float x = 0f; foreach (var s in moved) x += s.z * S(t, s.x, s.x + s.y); return V(x, 0f); };
            for (int i = 0; i < ids.Length; i++) Moves[ids[i]].Do(starts[i]);
            m.Fx = (app, glow) => { foreach (var s in spears) if (ArenaApp.LkT >= s.T0 && ArenaApp.LkT < s.T1) Draw(app, s, glow); foreach (var f in fx) f(app, glow); };
            m.Floor = app => { foreach (var f in floor) f(app); };
            m.Hits.Sort((a, b) => a.T.CompareTo(b.T)); m.Done(); return m;
        }

        static string Text(Dictionary<char, List<float[]>> keys) { var inv = System.Globalization.CultureInfo.InvariantCulture; return string.Join("|", keys.Select(k => k.Key + " " + string.Join(",", k.Value.Select(v => string.Join(" ", v.Select(x => x.ToString("0.#####", inv)).ToArray())).ToArray())).ToArray()); }
        static Dictionary<char, List<float[]>> Parse(string s, bool still)
        {
            var o = new Dictionary<char, List<float[]>>(); var inv = System.Globalization.CultureInfo.InvariantCulture;
            foreach (var part in s.Split('|')) { var q = part.Trim(); o[q[0]] = q.Substring(1).Split(',').Select(k => ((still ? "0 " : "") + k.Trim()).Split(' ').Select(x => float.Parse(x, inv)).ToArray()).ToList(); }
            return o;
        }
        static float[] Copy(float[] k, float t) { var c = (float[])k.Clone(); c[0] = t; return c; }

        /// One move's keys from `at`: every channel is held where it has got to, cut off there, and taken on from; one the move has nothing for eases to the guard. Turns go the short way round.
        static void Lay(Dictionary<char, List<float[]>> keys, Dictionary<char, List<float[]>> mine, float at, Dictionary<char, List<float[]>> guard)
        {
            foreach (char c in keys.Keys.ToList())
            {
                var list = keys[c]; int wide = list[0].Length - 1; var was = new ArenaApp.KtClip(Text(new Dictionary<char, List<float[]>> { { c, list } })); int ch = "hhhbbglllyprucnwsRRRLLLeBBE".IndexOf(c);
                var now = new float[wide + 1]; now[0] = at; for (int i = 0; i < wide; i++) now[i + 1] = was.At(ch + i, at, 0f);
                list.RemoveAll(k => k[0] >= at - 1e-4f); list.Add(Copy(now, at - 0.0002f));
                var next = mine.TryGetValue(c, out var own) ? own : guard[c].Select(k => Copy(k, 0.14f)).ToList();
                if (c == 'y' || c == 'p' || c == 'b' || c == 'B') now[1] -= 360f * Mathf.Round((now[1] - next[0][1]) / 360f);
                list.Add(Copy(now, at)); foreach (var k in next) list.Add(Copy(k, at + k[0]));
            }
        }

        // ---- Where things are ----
        static void Step(float t, float dur, float x) => moved.Add(new Vector4(t, dur, x, 0f));
        static Vector3 Later(float t) => m.Base(t);
        static float Lift(float t) => body.At(12, t, 0f);
        /// Px from where the clip began: a hand (side 1 right, -1 left), `ahead` units on along the spear in it (14: its middle).
        static Vector3 Hand(int side, float t, float ahead = 14f) { var v = new float[27]; Pose(v, t); return Later(t) + ArenaApp.EmReach(v, side, ahead, U); }
        static Vector3 Foe(int k, float t, float z) { var p = At(k, t); return V(p.x, p.y, p.z + z); }

        // ---- The spears in the air ----
        static void Empties(int side, float from, float to, float grow) => empties.Add(new Empty { Side = side, From = from, To = to, Grow = grow });
        /// Thrown through them into the floor beyond, and torn back out of it by its cord.
        static void Cast(int side, float a, float hit, float pull, float home_, Vector3 to)
        {
            var hand = Hand(side, a); var back = Hand(side, home_); var d = to - hand; Empties(side, a, home_, 0f); var flat = V(d.x, d.y).normalized; var down = (flat + V(0f, 0f, -0.42f)).normalized;
            Func<float, Vector3> at = x => { if (x < hit) { float u = (x - a) / (hit - a); return Vector3.Lerp(hand, to + V(0f, 0f, 8f), u) + V(0f, side * 16f * Mathf.Sin(MathX.Pi * u), 10f * Mathf.Sin(MathX.Pi * u)); } if (x < pull) return to + V(0f, 0f, 8f); float w = Mathf.Clamp01((x - pull) / (home_ - pull)); w = w * (0.45f + 0.55f * w); return Vector3.Lerp(to + V(0f, 0f, 8f), back, w) + V(0f, -side * 14f * Mathf.Sin(MathX.Pi * w), 12f * Mathf.Sin(MathX.Pi * w)); };
            spears.Add(new Spear { T0 = a, T1 = home_, Cord = side, Wake = 1.25f, Size = 1.5f, At = at, Roll = 4f, Taut = x => x < hit ? 0.9f : x < pull ? 0.35f + 0.65f * S(x, pull - 0.1f, pull) : 1f,
                Way = x => { if (x < hit) { var w = at(Mathf.Min(hit, x + 0.006f)) - at(Mathf.Max(a, x - 0.006f)); return Vector3.Lerp(w.normalized, down, S(x, hit - 0.03f, hit)).normalized; } if (x < pull) return (down + V(0f, 0.2f * Mathf.Sin((x - hit) * 70f) * Mathf.Exp(-(x - hit) * 11f), 0.16f * Mathf.Sin((x - hit) * 70f) * Mathf.Exp(-(x - hit) * 11f))).normalized; return Vector3.Lerp(down, (at(Mathf.Max(pull, x - 0.006f)) - at(Mathf.Min(home_, x + 0.006f))).normalized, S(x, pull, pull + 0.05f)).normalized; } });
            fx.Add((app, glow) => app.EmSplash(to, hit, 0.8f, glow)); floor.Add(app => app.EmPool(to, 20f, hit, pull + 0.7f, side + 40)); Shake(hit, 4f); fx.Add((app, glow) => app.EmSplash(to, pull, 0.7f, glow));
            Through(at, a, hit, 21f, flat, 13f, 5f, 0.16f); Through(at, pull, home_, 24f, flat * -1f, 26f, 9f, 0.2f);
        }
        static void Through(Func<float, Vector3> at, float a, float b, float r, Vector3 way, float push, float up, float stunned)
        {
            var left = Enumerable.Range(0, m.Foes.Count).ToList(); int n = 0;
            for (float t = a; t < b; t += 0.002f) foreach (int k in left.ToList()) { Vector3 d = m.Foes[k].At(t) - at(t); d.z = 0f; if (d.magnitude > r) continue; left.Remove(k); Pierce(k, t, way, 1f, n == 0 ? 0.035f : 0.014f, n == 0 ? 4f : 2.5f); Blow(k, t, way * push, up, 0.24f, stunned); n++; }
        }
        static void Draw(ArenaApp app, Spear s, bool glow)
        {
            float t = ArenaApp.LkT, size = s.Grow == null ? s.Size : s.Grow(t); if (size < 0.05f) return; Vector3 at = s.At(t), way = s.Way != null ? s.Way(t) : (s.At(Mathf.Min(s.T1, t + 0.004f)) - s.At(Mathf.Max(s.T0, t - 0.004f))).normalized;
            app.EmSpear(at, way, size, s.Alpha, s.Roll * MathX.Tau * t, s.Hot == null ? 0f : s.Hot(t), glow);
            if (s.Wake > 0f) { var path = new List<Vector3> { at - way * (4f * size) }; for (int i = 1; i <= 9; i++) { float x = t - 0.011f * i; if (x < s.T0) break; path.Add(s.At(x)); } app.EmWake(path, Mathf.Min(size, 1.9f) * s.Wake, t, glow); }
            if (s.Cord != 0) app.EmCord(Hand(s.Cord, t, 2f), at - way * (20f * size), s.Taut == null ? 0.8f : s.Taut(t), glow);
        }
        /// Everyone a flying spear passes within `r`, and again after `again` s.
        static void Mow(float a, float b, float r, float push, float up, float stunned, float again)
        {
            var last = new Dictionary<int, float>(); int n = 0; var mine = spears.Where(s => s.T0 >= a - 0.01f).ToList();
            for (float t = a; t < b; t += 0.002f) foreach (var s in mine) { if (t < s.T0 || t >= s.T1) continue; Vector3 p = s.At(t), q = s.At(Mathf.Max(s.T0, t - 0.004f)); for (int k = 0; k < m.Foes.Count; k++) { if (last.TryGetValue(k, out float l) && t - l < again) continue; Vector3 d = m.Foes[k].At(t) - p; d.z = 0f; if (d.magnitude > r) continue; last[k] = t; Vector3 go = p - q; go.z = 0f; go = go.normalized; Pierce(k, t, go, 0.95f, n == 0 ? 0.03f : 0.01f, n == 0 ? 4f : 2f); Blow(k, t, go * push, up, 0.24f, stunned); n++; } }
        }

        // ---- What a move does to them ----
        static void Shake(float t, float shake, float stop = 0f) => m.Hits.Add(new LightMock.Hit { T = t, At = V(-9000f, 0f), Size = 0.01f, Stop = stop, Shake = shake });
        static void Pierce(int k, float t, Vector3 way, float size, float stop, float shake) { Shake(t, shake, stop); fx.Add((app, glow) => app.EmPierce(() => Foe(k, t, 24f), way.normalized, t, size, k * 7 + (int)(t * 91f), glow)); }
        static void Burst(float t, Func<Vector3> c, float r, float k) => fx.Add((app, glow) => app.EmBurst(c, r, t, k, (int)(t * 311f), glow));
        static void Crater(float t, Func<Vector3> c, float r) => fx.Add((app, glow) => { if (!glow) app.EmCrater(c(), r, t); });
        static void Spike(Vector3 foot, Vector3 way, float len, float half, float up, float down, int seed) { way = way.normalized; fx.Add((app, glow) => app.EmSpike(foot, way, len, half, up, down, seed, glow)); }
        static void Cluster(Vector3 foot, float up, float down, float len, int seed)
        {
            Spike(foot, V(0.05f, 0.04f * EfN(seed), 1f), len, 7f, up, down, seed); for (int i = 0; i < 4; i++) { float g = i * MathX.Tau / 4f + seed; Spike(foot + V(Mathf.Cos(g) * 10f, Mathf.Sin(g) * 10f), V(Mathf.Cos(g) * 0.55f, Mathf.Sin(g) * 0.55f, 1f), len * (0.5f + 0.12f * EfN(seed + i)), 4.6f, up + 0.015f + 0.008f * i, down + 0.01f * i, seed * 7 + i); }
            fx.Add((app, glow) => app.EmSplash(foot, up, 0.6f, glow)); floor.Add(app => app.EmPool(foot, 22f, up, down + 0.5f, seed));
        }
        /// Up off its feet on a spike from `a` to `b`, sinking a little, trembling; then it drops, stunned.
        static void Skewer(int k, float a, float b, float high, float drop, float stunned)
        {
            extra.Add((j, t) => j != k || t < a ? Vector3.zero : t < b ? V(0.9f * Mathf.Sin(t * 83f + k), 0f, high * (1f - Mathf.Pow(1f - Mathf.Clamp01((t - a) / 0.1f), 3f)) * (1f + 0.1f * Mathf.Sin(MathX.Pi * Mathf.Clamp01((t - a) / 0.22f))) - 5f * Mathf.Clamp01((t - a - 0.2f) / 0.6f)) : V(0f, 0f, Mathf.Max(0f, (high - 5f) + 60f * (t - b) - 620f * (t - b) * (t - b))));
            m.Foes[k].Struck.Add(a); float land = b + 0.05f + Mathf.Sqrt(high / 620f) + 0.04f; stun.Add(V(k, land, land + stunned));
        }
        static void Lifts(int k, float a, float b, float high) => extra.Add((j, t) => j != k || t < a || t > b ? Vector3.zero : V(0.9f * Mathf.Sin(t * 79f + k * 2f), 0f, high * S(t, a, a + 0.05f)));

        /// An enemy knocked `go`, `up` off its feet, stunned; then it walks back to where it stood (`stays`: this is where it stays for now).
        static void Blow(int k, float t, Vector3 go, float up, float dur, float stunned, bool stays = false)
        {
            var f = m.Foes[k]; go.z = 0f;
            if (walks.TryGetValue(k, out int w))  // (still on its way back: it stops where it has got to)
            {
                var b = f.Blows[w]; if (t > b.T) { float u = Mathf.Clamp01((t - b.T) / b.Dur), o = 1f - (1f - u) * (1f - u); ends[k] -= b.Go * (1f - o); b.Go = b.Go * o; b.Dur = Mathf.Max(0.001f, Mathf.Min(b.Dur, t - b.T)); f.Blows[w] = b; } else { ends[k] -= b.Go; b.Go = Vector3.zero; f.Blows[w] = b; } walks.Remove(k);
            }
            f.Blows.Add(new LightMock.Blow { T = t, Dur = Mathf.Max(0.01f, dur), Go = go, Up = up }); f.Struck.Add(t); ends[k] += go; if (stunned > 0f) stun.Add(V(k, t + dur * 0.8f, t + dur + stunned));
            Vector3 d = home[k] - ends[k]; if (d.magnitude < 1f) return; f.Blows.Add(new LightMock.Blow { T = t + dur + stunned * 0.6f + (stays ? 0.5f : 0.05f), Dur = 0.3f + d.magnitude / 120f, Go = d }); walks[k] = f.Blows.Count - 1; ends[k] = home[k];
        }
        /// Everyone within `r` of `c` thrown out from it, as the wave gets to them.
        static void Blast(float t, Func<Vector3> c, float r, float push, float up, float stunned, float stop, float shake, float dur = 0.46f)
        {
            Shake(t, shake, stop); Vector3 o = c(); foreach (int k in Enumerable.Range(0, m.Foes.Count)) { Vector3 d = m.Foes[k].At(t) - o; d.z = 0f; if (d.magnitude > r + 8f) continue; float at = t + 0.002f + 0.0009f * d.magnitude, near = 1f - 0.4f * d.magnitude / (r + 8f); Vector3 w = d.magnitude < 34f ? V(Mathf.Cos(k * MathX.Tau / 6f + 0.45f), Mathf.Sin(k * MathX.Tau / 6f + 0.45f)) : (d + V(8f, 0f)).normalized; Pierce(k, at, w + V(0f, 0f, 0.5f), 0.9f, 0.003f, 1f); Blow(k, at, w * (push * near), up * near, dur, stunned); }
        }
        /// The Great Embolus stuck in them: light running along it, faster and faster, until it goes.
        static void Veins(float t, float a, float b) => fx.Add((app, glow) => app.EmFuse(V(236f, -4f, 26f), a, b, glow));
    }

    public partial class ArenaApp
    {
        static readonly Rgba EmDark = new Rgba(0.2f, 0.008f, 0.035f), EmDeep = new Rgba(0.42f, 0.02f, 0.07f), EmRed = new Rgba(0.8f, 0.05f, 0.12f), EmWet = new Rgba(1f, 0.24f, 0.3f), EmPale = new Rgba(1f, 0.74f, 0.74f), EmGlow = new Rgba(1f, 0.1f, 0.16f);
        public static void EmPaint() { LkGold = EmRed; LkWarm = EmWet; LkDeep = EmDeep; }
        static bool EmOn(Player p) => LkNow != null && p != null && p.Weapon != null && p.Weapon.Id == WeaponId.EmbolusSpears;
        static void EmPose(float[] v) => EmbolusMocks.Pose(v, LkT);
        static float EmGrow(int i) => EmbolusMocks.Held(i == 0 ? -1 : 1, LkT);
        public static Vector3 EmReach(float[] v, int side, float ahead, float u) { var h = KtV(v, side > 0 ? KtHand : KtLeft) + KtWay(v[side > 0 ? KtBlade : TmBlade], v[side > 0 ? KtBlade + 1 : TmBlade + 1]) * ahead; return KtAt(v, V2.Zero, 0f, u, h); }
        static Vector3 EmLift(Vector3 w, float z) => new Vector3(w.x, w.y, Mathf.Max(0.5f, z));

        /// A spear by itself: its middle at `at` (px from where the clip began), pointing along `way`; `hot` 0-1: about to burst.
        public void EmSpear(Vector3 at, Vector3 way, float size, float alpha, float roll, float hot, bool glow)
        {
            Vector3 w = LkAt(at); if (at.z > 330f) return; Vector3 foot = w - way * (22f * size), tip = w + way * (22f * size);
            if (glow) { EfBegin(Lk2(w), w.z); for (int i = 0; i < 5; i++) { Vector3 q = Vector3.Lerp(foot, tip, 0.1f + 0.2f * i); EfPuff(Lk2(q), Mathf.Max(1f, q.z), (9f + i) * size, EmGlow.WithAlpha(0.07f + 0.02f * i + 0.2f * hot)); } EfEnd(); return; }
            Vector3 o = w - way * (14.3f * size); float flat = Mathf.Sqrt(way.x * way.x + way.y * way.y); wpTint = Rgba.White; if (hot > 0.01f) wpHot = EmWet.Mix(EmPale, 0.5f + 0.5f * Mathf.Sin(LkReal * 50f)).WithAlpha(Mathf.Clamp01(hot));
            WpLoose("Embolus", Lk2(o), flat < 0.001f ? 0f : Mathf.Atan2(way.y, way.x), o.z, alpha, size, roll, way.z / Mathf.Max(0.02f, flat), null, 0f, new Rgba(1f, 0.5f, 0.55f)); wpHot = default(Rgba);
        }
        /// The blood it drags: a dark core torn to nothing, two threads wound round it, drops shaken off.
        public void EmWake(List<Vector3> path, float s, float t, bool glow)
        {
            if (path.Count < 3) return; Vector3 a = path[0]; if (a.z > 330f) return; float len = 0f; for (int i = 1; i < path.Count; i++) len += (path[i] - path[i - 1]).magnitude; float k = Mathf.Clamp01((len - 12f) / 50f); if (k < 0.03f) return; int n = path.Count - 1; EfBegin(Lk2(LkAt(a)), a.z);
            for (int i = 1; i <= n; i++) { Vector3 p = LkAt(path[i - 1]), q = LkAt(path[i]); float u0 = (i - 1f) / n, u1 = i / (float)n; if (glow) { EfPuff(Lk2(q), Mathf.Max(1f, q.z), 15f * s * (1f - 0.7f * u1), EmGlow.WithAlpha(0.14f * k * (1f - u1))); continue; } EfBar(p, q, 9f * s * (1f - u0), 9f * s * (1f - u1), EmRed.WithAlpha(0.85f * k * (1f - u0 * u0)), EmDeep.WithAlpha(0.8f * k * (1f - u1))); EfBar(p, q, 2.6f * s * (1f - u0), 2.6f * s * (1f - u1), EmPale.WithAlpha(0.8f * k * (1f - u0)), EmWet.WithAlpha(0.5f * k * (1f - u1))); }
            if (!glow)
                for (int j = 0; j < 2; j++) { Vector3 was = Vector3.zero; const int N = 30; for (int i = 0; i <= N; i++) { float u = i / (float)N * n; int c = Mathf.Min(n - 1, (int)u); Vector3 p = Vector3.Lerp(path[c], path[c + 1], u - c), d = (path[c] - path[c + 1]).normalized, x = Vector3.Cross(d, Vector3.forward).normalized, y = Vector3.Cross(x, d); float g = u * 1.5f - t * 46f + j * MathX.Pi, r = (2.5f + 1.3f * u) * s; Vector3 q = LkAt(p + x * (Mathf.Cos(g) * r) + y * (Mathf.Sin(g) * r)); float w = 3f * s * (1f - i / (float)N); if (i > 0) EfBar(was, q, w + 0.3f, w, (j == 0 ? EmWet : EmRed).WithAlpha(0.95f * k), (j == 0 ? EmRed : EmDeep).WithAlpha(0.9f * k)); was = q; } }
            if (!glow) for (int i = 1; i <= n; i++) { Vector3 p = LkAt(path[i] + new Vector3(0f, 0f, -0.8f * i * i * 0.3f) + new Vector3(EfNoise(i * 7 + (int)(t * 90f)), EfNoise(i * 11 + (int)(t * 90f)), EfNoise(i * 5)) * (5f * s)); EfBall(Lk2(p), p.z, 1.5f * s * (1f - 0.5f * i / n), i % 3 == 0 ? EmWet : EmRed, 6); }
            EfEnd();
        }
        /// Two veins wound round each other from his hand to it, a beat of blood running out along them.
        public void EmCord(Vector3 a, Vector3 b, float taut, bool glow)
        {
            Vector3 p = LkAt(a), q = LkAt(b); EfBegin(new V2((p.x + q.x) * 0.5f, (p.y + q.y) * 0.5f), 24f); if (glow) EfBar(p, q, 5f, 5f, EmGlow.WithAlpha(0.2f), EmGlow.WithAlpha(0.2f)); else BwCord(p, q, LkReal, MathX.Fmod(LkReal * 3.2f, 1f), taut, 0.95f); EfEnd();
        }
        /// Where one goes through: the Blood Brawler's blow, smaller, and the hole's other side running.
        public void EmPierce(Func<Vector3> at, Vector3 way, float t, float size, int seed, bool glow)
        {
            float a = LkAge(t); if (a < 0f || a > 0.5f) return; Vector3 p = LkAt(at()); EfBegin(Lk2(p), p.z); if (glow) { float f = Mathf.Clamp01(1f - a / 0.2f); EfPuff(Lk2(p), p.z, 24f * size, EmGlow.WithAlpha(0.5f * f * f)); EfEnd(); return; }
            BwImpact(p, way, a, size * 0.92f, seed); for (int i = 0; i < 7; i++) { float g = i * 2.4f + seed, v = 50f + 70f * Mathf.Abs(EfNoise(seed + i)); Vector3 d = way * v * 1.2f + new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0f) * (v * 0.5f), q = p + d * a + new Vector3(0f, 0f, (70f + 50f * EfNoise(seed + i * 3)) * a - 340f * a * a); if (q.z > 1f) EfBall(Lk2(q), q.z, 2f * size * (1f - a / 0.5f), i % 3 == 0 ? EmWet : EmRed, 6); } EfEnd();
        }
        /// The floor struck: a crown of blood thrown up round it, drops and dust.
        public void EmSplash(Vector3 px, float t, float k, bool glow)
        {
            float a = LkAge(t); if (a < 0f || a > 0.6f) return; Vector3 w = LkAt(px); V2 c = Lk2(w); float z0 = px.z > 12f ? px.z : 0f, u = Mathf.Clamp01(a / 0.3f), f = 1f - u, e = KnUp(u); EfBegin(c, z0 + 6f); int seed = (int)(t * 517f) + (int)px.y;
            if (glow) { EfPuff(c, z0 + 8f, 34f * k, EmGlow.WithAlpha(0.45f * f * f)); EfEnd(); return; }
            if (z0 == 0f) { EfWave(c, (9f + 32f * e) * k, 20f * k * f + 1f, EmRed.WithAlpha(0.95f * f), 36); EfWave(c, (5f + 20f * e) * k, 30f * k * f + 1f, EmWet.WithAlpha(0.6f * f), 30, 0f, MathX.Tau, 0.15f); }
            for (int i = 0; i < 12; i++) { float g = i * MathX.Tau / 12f + 0.4f * EfNoise(seed + i), v = (46f + 40f * Mathf.Abs(EfNoise(seed + i * 3))) * k, up = (110f + 80f * EfNoise(seed + i * 5)) * Mathf.Sqrt(k); Func<float, Vector3> way = x => new Vector3(c.X + Mathf.Cos(g) * (6f * k + v * x), c.Y + Mathf.Sin(g) * (6f * k + v * x), z0 + 3f + up * x - 420f * x * x); Vector3 p = way(a); if (p.z < 1f) continue; EfBar(p, EmLift(way(Mathf.Max(0f, a - 0.045f)), way(Mathf.Max(0f, a - 0.045f)).z), 4.4f * k * (1f - a / 0.6f) + 0.5f, 0.6f, i % 3 == 0 ? EmWet : EmRed, EmDeep); }
            if (z0 == 0f) for (int i = 0; i < 6; i++) { float v = a / 0.55f; if (v >= 1f) break; EfPuff(c + V2.FromAngle(i * 1.05f + seed) * ((12f + 26f * KnUp(v)) * k), 4f + 9f * v, (6f + 9f * v) * k, BwDust.WithAlpha(0.3f * (1f - v))); }
            EfEnd();
        }
        /// It goes off: thorns of clot shot out of a hot heart, blood in sheets, two waves along the floor.
        public void EmBurst(Func<Vector3> at, float r, float t, float k, int seed, bool glow)
        {
            float a = LkAge(t); if (a < 0f || a > 0.9f) return; Vector3 w = LkAt(at()); V2 c = Lk2(w); float u = Mathf.Clamp01(a / 0.42f), e = KnUp(u), f = 1f - u; EfBegin(c, w.z);
            if (glow) { EfPuff(c, w.z, r * (0.55f + 0.3f * e), EmGlow.WithAlpha(0.6f * f * f)); if (r > 60f) EfWave(c, r * e, 18f * f + 2f, EmGlow.WithAlpha(0.35f * f), 48); EfEnd(); return; }
            bool big = r > 60f; if (a < 0.07f) { float q = 1f - a / 0.07f; EfBall(c, w.z, r * 0.2f * (0.6f + 0.4f * q), EmPale, 14); EfPuff(c, w.z, r * 0.42f, EmPale.WithAlpha(0.8f * q)); }
            int n = big ? 22 : 9; for (int i = 0; i < n; i++)
            {
                float g = i * 2.4f + seed, h = big ? -0.1f + 1.05f * (i + 0.5f) / n : 0.2f + 0.7f * (i + 0.5f) / n, fl = Mathf.Sqrt(Mathf.Max(0f, 1f - h * h)), l = r * (0.62f + 0.34f * Mathf.Abs(EfNoise(seed + i * 3))); Vector3 d = new Vector3(Mathf.Cos(g) * fl, Mathf.Sin(g) * fl, h);
                float s = Mathf.Clamp01((a - 0.1f) / 0.34f); if (s >= 1f) continue; Vector3 foot = w + d * (l * (0.1f + 0.75f * s * s)), tip = w + d * (l * (0.25f + 0.75f * e)); if (tip.z < 1f) tip.z = 1f; if (foot.z < 1f) foot.z = 1f; EfCrystal(foot, tip, (big ? 5.2f : 3.4f) * (0.6f + 0.5f * k) * (1f - s), EmDeep, EmRed.Mix(EmWet, 0.35f + 0.4f * f), 0.34f, 0.5f, 0.9f, 4);
            }
            if (big) { EfWave(c, r * (0.3f + 0.75f * e), r * 0.24f * f + 1f, EmRed.WithAlpha(0.9f * f), 48); EfWave(c, r * (0.2f + 0.6f * e), r * 0.34f * f + 1f, EmWet.WithAlpha(0.5f * f), 44, 0f, MathX.Tau, 0.2f); }
            int drops = big ? 30 : 9; for (int i = 0; i < drops; i++) { float g = i * 2.4f + seed * 0.3f, v = r * (0.7f + 1.3f * Mathf.Abs(EfNoise(seed + i * 5))), up = 60f + 190f * Mathf.Abs(EfNoise(seed + i * 9)); Func<float, Vector3> way = x => new Vector3(c.X + Mathf.Cos(g) * v * x, c.Y + Mathf.Sin(g) * v * x, w.z + up * x - 430f * x * x); Vector3 p = way(a); if (p.z < 1f) continue; var q = way(Mathf.Max(0f, a - 0.05f)); EfBar(p, EmLift(q, q.z), (big ? 5f : 3f) * (1f - a / 0.9f) + 0.4f, 0.5f, i % 4 == 0 ? EmWet : EmRed, EmDeep.WithAlpha(0.7f)); }
            for (int i = 0; i < (big ? 9 : 3); i++) { float v = a / 0.8f; if (v >= 1f) break; EfPuff(c + V2.FromAngle(i * 0.7f + seed) * (r * (0.2f + 0.5f * KnUp(v))), w.z * (1f - 0.4f * v) + 14f * v, r * (0.13f + 0.12f * v), (i % 2 == 0 ? EmDeep : BwDust).WithAlpha(0.34f * (1f - v))); }
            EfEnd();
        }
        public void EmCrater(Vector3 px, float r, float t) { float a = LkAge(t); if (a < 0f || a > 1.6f) return; V2 c = Lk2(LkAt(px)); EfBegin(c, 6f); BwCrater(c, r, a, (int)(t * 97f)); EfEnd(); }

        /// A spike of clot out of the floor: up in a blink, past its height and back, a wet light running up it; then it cracks to pieces.
        public void EmSpike(Vector3 px, Vector3 way, float len, float half, float up, float down, int seed, bool glow)
        {
            float a = LkAge(up), b = LkAge(down); if (a < 0f || b > 0.7f) return; Vector3 foot = LkAt(px); foot.z = 0.5f; V2 c = Lk2(foot);
            if (b < 0f)
            {
                float u = Mathf.Clamp01(a / 0.08f), g = KnUp(u) * (1f + 0.13f * Mathf.Sin(MathX.Pi * Mathf.Clamp01(a / 0.2f))), near = Mathf.Clamp01((LkT - (down - 0.22f)) / 0.22f); way = (way + new Vector3(EfNoise(seed), EfNoise(seed + 1), 0f) * (0.012f * near * Mathf.Sin(LkReal * 90f + seed))).normalized; Vector3 tip = foot + way * (len * g); EfBegin(c, 10f);
                if (glow) { EfBar(foot, tip, half * 3f, half, EmGlow.WithAlpha(0.3f + 0.4f * near), EmGlow.WithAlpha(0.16f + 0.5f * near)); EfEnd(); return; }
                EfCrystal(foot, tip, half * (0.5f + 0.5f * u), EmDark.Mix(EmRed, 0.25f * near), EmRed.Mix(EmWet, 0.12f + 0.5f * near), 0.22f, 1.05f, 0.95f, 6);
                Vector3 side = Vector3.Cross(way, new Vector3(0.3f, 0.95f, 0f)).normalized; for (int i = 0; i < 3; i++) { float h = 0.24f + 0.2f * i; Vector3 o = foot + way * (len * g * h), d = (side * (i % 2 == 0 ? 1f : -1f) + new Vector3(0f, 0.3f * EfNoise(seed + i), 0f) + way * 0.9f).normalized; EfCrystal(o, o + d * (half * 2.4f * u * (1f - 0.2f * i)), half * 0.34f, EmDeep, EmRed, 0.25f, 1f, 0.8f, 4); }  // (its barbs)
                float run = MathX.Fmod(LkReal * 1.9f + EfNoise(seed), 1f); Vector3 q = foot + way * (len * g * run * 0.8f); EfBar(q, q + way * (len * 0.14f), half * 0.5f * (1f - run), 0.4f, EmPale.WithAlpha(0.75f), EmWet.WithAlpha(0.2f)); if (a < 0.3f) EfWave(c, half * (1.2f + 2.4f * KnUp(a / 0.3f)), 12f * (1f - a / 0.3f), EmRed.WithAlpha(0.9f * (1f - a / 0.3f)), 16); EfEnd(); return;
            }
            if (glow) return; EfBegin(c, 10f); for (int i = 0; i < 6; i++) { float h = (i + 0.5f) / 6f, g = seed + i * 2.1f; Vector3 p = foot + way * (len * h) + new Vector3(Mathf.Cos(g) * 64f * b, Mathf.Sin(g) * 64f * b, (60f + 60f * h) * b - 420f * b * b); if (p.z < 1f) continue; EfShard(p, half * (1.5f - 0.9f * h) * (1f - b / 0.7f), g + b * 11f, i % 2 == 0 ? EmRed : EmDeep, 0.5f); } EfEnd();
        }

        // ---- On the floor, under everyone ----
        /// A pool of blood spreading, its edge lobed, light on it; then it dries away.
        public void EmPool(Vector3 px, float r, float from, float to, int seed)
        {
            float a = LkAge(from); if (a < 0f || LkT > to) return; float e = KnUp(Mathf.Clamp01(a / (0.12f + r * 0.0022f))), k = Mathf.Clamp01((to - LkT) / 0.4f); V2 c = Lk2(LkAt(px)); 
            int n = r > 60f ? 22 : 12; float rim = r > 60f ? 0.17f : 0.26f;
            for (int pass = 0; pass < 2; pass++) { var col = (pass == 0 ? EmDark : EmDeep).WithAlpha((pass == 0 ? 0.95f : 1f) * k); for (int i = 0; i < n; i++) { float g = i * MathX.Tau / n + 0.5f / n * EfNoise(seed + i), l = r * rim * (1f + 0.45f * EfNoise(seed + i * 7)) * e; Circle(c + V2.FromAngle(g) * (r * (0.7f + 0.09f * EfNoise(seed + i * 3)) * e), l + (pass == 0 ? 2.5f : 0f), col, 16); } Circle(c, r * (pass == 0 ? 0.8f : 0.78f) * e, col, 40); }
            for (int i = 0; i < 4; i++) { float q = MathX.Fmod(LkReal * 0.9f + i * 0.25f, 1f); Arc(c, r * 0.9f * q * e, 1.6f, EmWet.WithAlpha(0.4f * k * (1f - q)), 36); } for (int i = 0; i < 5; i++) { V2 o = c + V2.FromAngle(i * 2.4f + seed) * (r * 0.5f * e); Line(o - new V2(r * 0.07f, r * 0.05f), o + new V2(r * 0.07f, -r * 0.05f), Mathf.Max(1f, r * 0.03f), EmPale.WithAlpha(0.3f * k)); }
        }
        /// A vein racing along under the floor, splitting it: its head hot, its walls dark.
        public void EmVein(Vector3 from, Vector3 to, float a, float b, float end, int seed)
        {
            if (LkT < a || LkT > end) return; float grow = Mathf.Clamp01((LkT - a) / Mathf.Max(0.01f, b - a)), k = Mathf.Clamp01((end - LkT) / 0.35f), hot = Mathf.Clamp01(1f - (LkT - b) / 0.35f); V2 p = Lk2(LkAt(from)), q = Lk2(LkAt(to)), d = (q - p).Normalized(), n = new V2(-d.Y, d.X); const int N = 14; 
            Func<int, V2> at = i => p + (q - p) * (i / (float)N) + n * (i == 0 || i == N ? 0f : 7f * EfNoise(seed + i * 7)); for (int pass = 0; pass < 3; pass++) for (int i = 1; i <= N; i++) { if ((i - 1f) / N >= grow) break; V2 s = at(i - 1), e = V2.Lerp(s, at(i), Mathf.Clamp01(grow * N - (i - 1))); float w = 1f + 0.3f * EfNoise(seed + i * 3); if (pass == 0) Line(s, e, 9f * w, EmDark.WithAlpha(0.9f * k)); else if (pass == 1) Line(s, e, 5f * w, EmRed.WithAlpha(0.9f * k)); else Line(s, e, 1.8f * w, EmPale.WithAlpha((0.25f + 0.75f * hot) * k)); if (pass == 1 && i % 3 == 0) { V2 t = s + (d * 0.6f + n * (i % 2 == 0 ? 1f : -1f)) * 13f; Line(s, t, 4f, EmDark.WithAlpha(0.8f * k)); Line(s, t, 1.8f, EmRed.WithAlpha(0.8f * k)); } }
            if (grow < 1f) { V2 h = V2.Lerp(p, q, grow); Circle(h, 9f, EmRed, 16); Circle(h, 5f, EmPale, 12); }
        }
        /// Where a spear is about to come down: blood welling up, a ring closing on it.
        public void EmMark(Vector3 px, float a, float b) { if (LkT < a || LkT >= b) return; float u = (LkT - a) / (b - a), k = Mathf.Clamp01(u * 5f); V2 c = Lk2(LkAt(px)); Circle(c, 3f + 9f * u, EmDark.WithAlpha(0.8f * k), 18); Circle(c, 1.5f + 6f * u, EmRed.WithAlpha(0.9f * k), 16); Arc(c, 30f - 20f * u, 2.4f, EmWet.WithAlpha(0.85f * k), 28); for (int i = 0; i < 4; i++) { V2 d = V2.FromAngle(i * MathX.Pi / 2f + u * 2.5f); Line(c + d * (34f - 20f * u), c + d * (25f - 17f * u), 2.6f, EmWet.WithAlpha(k)); } }
        public void EmTrench(Vector3 from, Vector3 to, float a, float b, float end)
        {
            if (LkT < a || LkT > end) return; float g = KnUp(Mathf.Clamp01((LkT - a) / (b - a))), k = Mathf.Clamp01((end - LkT) / 0.4f); V2 p = Lk2(LkAt(from)), q = V2.Lerp(p, Lk2(LkAt(to)), g); const int N = 12; for (int pass = 0; pass < 3; pass++) for (int i = 1; i <= N; i++) { V2 s = V2.Lerp(p, q, (i - 1f) / N), e = V2.Lerp(p, q, i / (float)N); float w = (0.3f + 0.7f * i / N) * (1f + 0.25f * EfNoise(i * 5)); Line(s, e, (pass == 0 ? 30f : pass == 1 ? 20f : 6f) * w, (pass == 0 ? EmDark : pass == 1 ? EmDeep : EmWet).WithAlpha((pass == 2 ? 0.7f : 0.9f) * k)); }
        }

        // ---- What only one move has ----
        /// Vein Drill: a screw of blood round the pair, its mouth behind, grinding.
        public void EmDrill(Func<float, Vector3> mid, float a, float on, float off, bool glow)
        {
            if (LkT < a || LkT >= off) return; Vector3 c = LkAt(mid(LkT)); float k = Mathf.Clamp01((LkT - a) / 0.14f), wide = (LkT < on ? 20f : 20f + 14f * Mathf.Clamp01((LkT - on) / 0.3f)) * k, len = LkT < on ? 92f : 78f; EfBegin(Lk2(c), c.z);
            if (glow) { EfBar(c + new Vector3(34f, 0f, 0f), c - new Vector3(len * 0.6f, 0f, 0f), 12f, wide * 2.6f, EmGlow.WithAlpha(0.45f), EmGlow.WithAlpha(0.08f)); EfEnd(); return; }
            for (int j = 0; j < 6; j++) { Vector3 was = Vector3.zero; for (int i = 0; i <= 22; i++) { float u = i / 22f, r = 2f + wide * Mathf.Pow(u, 0.8f), g = j * MathX.Tau / 6f + u * 7.5f - LkReal * 44f; Vector3 p = c + new Vector3(36f - len * u, Mathf.Cos(g) * r, Mathf.Sin(g) * r); p.z = Mathf.Max(1f, p.z); float w = 1f - u; if (i > 0) { EfBar(was, p, (j % 2 == 0 ? 6f : 3.4f) * (0.5f + 0.8f * u) * Mathf.Min(1f, w * 3f), (j % 2 == 0 ? 6f : 3.4f) * (0.5f + 0.8f * u) * Mathf.Min(1f, w * 3f), (j % 2 == 0 ? EmRed : EmWet).WithAlpha(0.3f + 0.65f * w), (j % 2 == 0 ? EmDeep : EmRed).WithAlpha(0.3f + 0.65f * w)); } was = p; } }
            if (LkT > on) for (int i = 0; i < 16; i++) { float life = MathX.Fmod(LkReal * 3.3f + i * 0.0625f, 1f), g = i * 2.4f + Mathf.Floor(LkReal * 3.3f + i * 0.0625f); Vector3 p = c + new Vector3(18f - 70f * life, Mathf.Cos(g) * (8f + 66f * life), Mathf.Sin(g) * (8f + 50f * life) + 12f * life); if (p.z > 1f) EfBar(p, p - new Vector3(-9f, Mathf.Cos(g) * 9f, Mathf.Sin(g) * 9f), 3.6f * (1f - life), 0.5f, i % 3 == 0 ? EmPale : EmWet, EmRed.WithAlpha(0.6f)); }
            EfEnd();
        }
        /// Pinwheel: the sheet of blood each spear cuts out of the air, and the floor it scores.
        public void EmWheel(Func<float, Vector3> c, Func<float, float> turn, Func<float, float> rad, float a, float b, bool glow)
        {
            if (LkT < a || LkT > b + 0.05f) return; float t = Mathf.Min(LkT, b), r = rad(t) + 20f, back = turn(Mathf.Max(a, t - 0.13f)), now = turn(t); Vector3 w = LkAt(c(t)); V2 o = Lk2(w); EfBegin(o, w.z); float k = Mathf.Clamp01((r - 40f) / 60f); for (int s = 0; s < 2; s++) { float ph = s * MathX.Pi; EfSweep(o, r * 0.52f, r, back + ph, now + ph, w.z - 4f, w.z, (glow ? EmGlow : EmDeep).WithAlpha((glow ? 0.14f : 0.5f) * k), (glow ? EmGlow : EmWet).WithAlpha((glow ? 0.3f : 0.95f) * k), 8f); if (!glow) EfSweep(o, r * 0.84f, r + 5f, back + ph + (now - back) * 0.35f, now + ph, w.z + 5f, w.z + 7f, EmRed.WithAlpha(0.7f * k), EmPale.WithAlpha(0.9f * k), 4f); }
            if (!glow) for (int i = 0; i < 10; i++) { float q = MathX.Fmod(LkReal * 2.5f + i * 0.1f, 1f), g = now - q * 0.9f + (i % 2) * MathX.Pi; EfPuff(o + V2.FromAngle(g) * (r * (0.95f + 0.1f * q)), 4f + 8f * q, 5f + 7f * q, BwDust.WithAlpha(0.24f * (1f - q) * k)); } EfEnd();
        }
        /// Bloodline: his rush along the cord.
        public void EmRush(Func<float, Vector3> at, float a, float b, bool glow)
        {
            if (LkT < a || LkT > b + 0.16f) return; float fade = Mathf.Clamp01((b + 0.16f - LkT) / 0.16f), t = Mathf.Min(LkT, b); Vector3 h = LkAt(at(t)); EfBegin(Lk2(h), 20f); for (int j = 0; j < 9; j++) { float y = 10f * EfNoise(j * 5), z = 8f + 3.6f * j; Vector3 was = h + new Vector3(4f, y * 0.5f, 20f); for (int i = 1; i <= 7; i++) { Vector3 p = LkAt(at(Mathf.Max(a, t - 0.016f * i))) + new Vector3(0f, (7f + i) * Mathf.Cos(j * 0.7f + i * 0.75f - LkReal * 26f), 21f + (7f + i) * Mathf.Sin(j * 0.7f + i * 0.75f - LkReal * 26f)); float w = (j % 3 == 0 ? 6f : 3.2f) * (1f - i / 8f) * fade; EfBar(was, p, w, w * 0.85f, (glow ? EmGlow : j % 3 == 1 ? EmWet : EmRed).WithAlpha((glow ? 0.25f : 0.9f) * (1f - i / 9f) * fade), (glow ? EmGlow : EmDeep).WithAlpha((glow ? 0.15f : 0.8f) * (1f - i / 8f) * fade)); was = p; } } EfEnd();
        }
        /// The pool stirring before they come: bubbles, small teeth pushing up and sinking back.
        public void EmSimmer(Vector3 px, float r, float a, float b, bool glow)
        {
            if (LkT < a || LkT >= b) return; float u = (LkT - a) / (b - a); V2 c = Lk2(LkAt(px)); EfBegin(c, 4f); if (glow) { EfPuff(c, 6f, r * 0.7f, EmGlow.WithAlpha(0.16f + 0.3f * u)); EfEnd(); return; }
            for (int i = 0; i < 26; i++) { float q = MathX.Fmod(LkReal * (1.8f + 0.6f * EfNoise(i)) + i * 0.37f, 1f), g = i * 2.4f, d = r * Mathf.Sqrt((i + 0.5f) / 26f) * KnUp(Mathf.Clamp01(u * 3f)); V2 p = c + V2.FromAngle(g) * d; if (i % 2 == 0) { float h = (8f + 13f * u) * Mathf.Sin(MathX.Pi * q); EfCrystal(new Vector3(p.X, p.Y, 0.5f), new Vector3(p.X + 2f * EfNoise(i), p.Y, h + 1f), 2.6f, EmDeep, EmWet, 0.3f, 1f, 0.8f, 4); } else EfBall(p, 2f + 22f * q * u, (2.8f - 1.8f * q), i % 3 == 0 ? EmWet : EmRed, 7); }
            for (int i = 0; i < 2; i++) { float q = MathX.Fmod(LkReal * 2.2f + i * 0.5f, 1f); EfWave(c, r * (1.05f - 0.8f * q), 9f * q * u + 1f, EmWet.WithAlpha(0.5f * q), 44); } EfEnd();
        }
        /// Blood drawn in from all round to what he's making, in winding streams.
        public void EmGather(Func<float, Vector3> at, float r, float a, float b, bool glow)
        {
            if (LkT < a || LkT > b + 0.1f) return; float k = Mathf.Clamp01((LkT - a) / 0.2f) * Mathf.Clamp01((b + 0.1f - LkT) / 0.1f), u = Mathf.Clamp01((LkT - a) / (b - a)); Vector3 c = LkAt(at(LkT)); EfBegin(Lk2(c), c.z); if (glow) { EfPuff(Lk2(c), c.z, 26f + 34f * u, EmGlow.WithAlpha(0.34f * k)); EfEnd(); return; }
            for (int i = 0; i < 20; i++) { float q = MathX.Fmod(LkReal * 1.5f + i * 0.05f, 1f), on = 76f * u * EfNoise(i * 3); Func<float, Vector3> way = x => { float s = 1f - x, g = i * 2.4f + x * 3.6f, d = r * (0.35f + s) * s; return new Vector3(c.x + on * x + Mathf.Cos(g) * d, c.y + Mathf.Sin(g) * d, Mathf.Max(1f, c.z * (1f - s * s) + 4f + 10f * Mathf.Sin(MathX.Pi * x))); }; Vector3 was = way(q); for (int j = 1; j <= 4; j++) { Vector3 p = way(Mathf.Max(0f, q - 0.035f * j)); EfBar(was, p, 4.2f * k * (1f - 0.22f * (j - 1)), 4.2f * k * (1f - 0.22f * j), (i % 3 == 0 ? EmWet : EmRed).WithAlpha(k), EmDeep.WithAlpha(0.8f * k)); was = p; } }
            for (int i = 0; i < 2; i++) { float q = MathX.Fmod(LkReal * 1.8f + i * 0.5f, 1f); BwHoop(c, new Vector3(1f, 0f, 0.05f), 60f * (1f - q) + 8f, 3.4f * q, EmWet.WithAlpha(0.8f * q * k)); } EfEnd();
        }
        /// Iron Maiden: the vein that strings the ring together, its beat getting quicker.
        public void EmRing(Vector3 px, Func<float, float> rad, Func<float, float> turn, int n, float a, float b, bool glow)
        {
            if (LkT < a || LkT > b) return; float k = Mathf.Clamp01((LkT - a) / 0.25f) * Mathf.Clamp01((b - LkT) / 0.06f), r = rad(LkT); V2 c = Lk2(LkAt(px)); EfBegin(c, 50f); const int N = 56; for (int s = 0; s < 2; s++) { Vector3 was = Vector3.zero; for (int i = 0; i <= N * Mathf.Clamp01((LkT - a) / 0.25f); i++) { float g = -MathX.Pi / 2f + (i - N / 2f) * MathX.Tau / N + turn(LkT), w = g * 7f + s * MathX.Pi - LkReal * 9f; Vector3 p = new Vector3(c.X + Mathf.Cos(g) * (r + 4f * Mathf.Cos(w)), c.Y + Mathf.Sin(g) * (r + 4f * Mathf.Cos(w)), 51f + 6f * Mathf.Sin(w)); float beat = 0.5f + 0.5f * Mathf.Sin(g * 3f - LkReal * 16f); if (i > 0) EfBar(was, p, glow ? 7f : 3f + 1.6f * beat, glow ? 7f : 3f + 1.6f * beat, (glow ? EmGlow : s == 0 ? EmRed.Mix(EmPale, 0.5f * beat) : EmDeep).WithAlpha(glow ? 0.16f : 1f), (glow ? EmGlow : s == 0 ? EmRed.Mix(EmPale, 0.5f * beat) : EmDeep).WithAlpha(glow ? 0.16f : 1f)); was = p; } }
            EfWave(c, r + 4f, 9f, (glow ? EmGlow : EmWet).WithAlpha(0.35f * k), 48); EfEnd();
        }
        /// Tourniquet: the cords wound round them, and from there to his hands.
        public void EmLoops(int side, Func<float, Vector3> c, Func<float, float> rad, Func<int, float, float> ang, Func<int, float, float> zed, float ring, float done, float a, float off, Vector3 hand, bool glow)
        {
            if (LkT < a || LkT >= off) return; EmbolusHand(side, out Vector3 from); if (LkT < ring) { float u = (LkT - a) / (ring - a); Vector3 f = c(ring) + new Vector3(Mathf.Cos(ang(side, ring)) * rad(ring), Mathf.Sin(ang(side, ring)) * rad(ring), zed(side, ring)); EmCord(from, Vector3.Lerp(hand, f, u), 0.9f, glow); return; }
            float end = Mathf.Min(LkT, done), r = rad(LkT), tight = Mathf.Clamp01((LkT - done) / 0.16f); Vector3 o = c(LkT); int n = Mathf.Max(2, (int)(Mathf.Abs(ang(side, end) - ang(side, ring)) * 9f)); var first = Vector3.zero; EfBegin(Lk2(LkAt(o)), 26f);
            for (int s = 0; s < 2; s++) { Vector3 was = Vector3.zero; for (int i = 0; i <= n; i++) { float x = Mathf.Lerp(ring, end, i / (float)n), g = ang(side, x), w = g * 9f + s * MathX.Pi - LkReal * 8f, rr = Mathf.Lerp(rad(x), r, LkT > done ? 1f : 0.55f) + 2f * Mathf.Cos(w), beat = Mathf.Exp(-12f * Mathf.Abs(MathX.Fmod(i / (float)n * 2f - LkReal * 2.6f + 40f, 1f) - 0.5f)); Vector3 p = LkAt(o + new Vector3(Mathf.Cos(g) * rr, Mathf.Sin(g) * rr, zed(side, x) + 2f * Mathf.Sin(w))); if (i == 0) first = o + new Vector3(Mathf.Cos(g) * rr, Mathf.Sin(g) * rr, zed(side, x)); else { float wide = glow ? 8f : 3.4f + 2.6f * beat + 1.4f * tight; var col = glow ? EmGlow.WithAlpha(0.14f + 0.16f * tight) : s == 0 ? EmRed.Mix(EmPale, 0.7f * beat) : EmDeep; EfBar(was, p, wide, wide, col, col); } was = p; } }
            EfEnd(); EmCord(from, first, 0.75f + 0.25f * tight, glow);
        }
        static void EmbolusHand(int side, out Vector3 at) { var v = new float[27]; EmPose(v); at = LkNow.Base(LkT) + EmReach(v, side, 2f, 12f / 18f * MsHeroU); }
        /// Great Embolus: light running along it, quicker and quicker.
        public void EmFuse(Vector3 px, float a, float b, bool glow)
        {
            if (LkT < a || LkT >= b) return; float u = (LkT - a) / (b - a); Vector3 c = LkAt(px); EfBegin(Lk2(c), c.z); if (glow) { EfPuff(Lk2(c), c.z, 40f + 40f * u, EmGlow.WithAlpha(0.2f + 0.5f * u * Mathf.Abs(Mathf.Sin(u * u * 24f)))); EfEnd(); return; }
            for (int i = 0; i < 14; i++) { float g = i * 2.4f + Mathf.Floor(LkReal * 14f) * 1.7f, l = (14f + 34f * u) * Mathf.Abs(EfNoise(i + (int)(LkReal * 14f) * 5)); Vector3 o = c + new Vector3(-80f + 12f * i, 0f, 13f - 1.9f * i), d = new Vector3(0.3f * EfNoise(i), Mathf.Cos(g), Mathf.Abs(Mathf.Sin(g))); if (o.z < 2f) o.z = 2f; EfCrystal(o, o + d * (8f + l), 2.8f, EmDeep, EmWet, 0.3f, 1f, 0.9f, 4); }
            for (int i = 0; i < 2; i++) { float q = MathX.Fmod(u * (2f + 2f * u) + i * 0.5f, 1f); EfWave(new V2(c.x + 10f, c.y), 120f * (1f - q), 12f * q, EmWet.WithAlpha(0.7f * q), 48); } EfEnd();
        }
        /// Crimson Descent: the jet he rides up on, and the comet he comes down as.
        public void EmJet(Func<float, Vector3> at, float a, float b, bool glow)
        {
            float age = LkAge(a); if (age < 0f || LkT > b + 0.25f) return; float fade = Mathf.Clamp01((b + 0.25f - LkT) / 0.25f); Vector3 top = LkAt(at(Mathf.Min(LkT, b))), bot = LkAt(at(a)); bot.z = 1f; top.x = bot.x + (top.x - bot.x) * 0.3f; float h = Mathf.Min(300f, top.z); EfBegin(Lk2(bot), 30f); if (glow) { EfBar(bot, EmLift(top, h), 46f * fade, 18f * fade, EmGlow.WithAlpha(0.4f * fade), EmGlow.WithAlpha(0.1f * fade)); EfEnd(); return; }
            for (int j = 0; j < 7; j++) { Vector3 was = Vector3.zero; for (int i = 0; i <= 18; i++) { float u = i / 18f, g = j * MathX.Tau / 7f + u * 6f - LkReal * 20f, r = (15f * (1f - u) * (1f - u) + 6f + 3f * Mathf.Sin(u * 20f - LkReal * 40f)) * fade; Vector3 p = new Vector3(bot.x + (top.x - bot.x) * u + Mathf.Cos(g) * r, bot.y + Mathf.Sin(g) * r, 1f + h * u); float w = (j % 2 == 0 ? 8f : 5f) * (1f - 0.55f * u) * fade; if (i > 0) EfBar(was, p, w, w * 0.94f, j % 3 == 0 ? EmWet : EmRed, j % 2 == 0 ? EmDeep : EmRed); was = p; } } EfEnd();
        }
        public void EmComet(Func<float, Vector3> at, float a, float b, bool glow)
        {
            if (LkT < a || LkT > b + 0.1f) return; float t = Mathf.Min(LkT, b), fade = Mathf.Clamp01((b + 0.1f - LkT) / 0.1f); Vector3 h = LkAt(at(t)); EfBegin(Lk2(h), Mathf.Min(h.z, 120f)); for (int j = 0; j < 10; j++) { float g = j * MathX.Tau / 10f + LkReal * 18f, r = 9f + 4f * (j % 3); Vector3 p = h + new Vector3(Mathf.Cos(g) * r, Mathf.Sin(g) * r, 4f), q = h + new Vector3(-26f + Mathf.Cos(g + 1f) * r * 2.4f, Mathf.Sin(g + 1f) * r * 2.4f, 120f + 50f * EfNoise(j)); EfBar(p, q, (glow ? 16f : 8f) * fade, 1f, (glow ? EmGlow : j % 3 == 0 ? EmPale : j % 2 == 0 ? EmWet : EmRed).WithAlpha((glow ? 0.25f : 1f) * fade), (glow ? EmGlow : EmDeep).WithAlpha(0f)); } EfEnd();
        }
    }
}
