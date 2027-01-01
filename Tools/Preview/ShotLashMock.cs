using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// LASHCLIP=<id>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d; lashmock.sh runs it, 1 player): the Blood Lash's rework acted out by the real figure, whip and enemies in the real arena
// (LashMocks below): a move by itself, or a list of them (`chain`, `a-<alt>`, `show-<alt>`); `today` and `today-alt` are the ones in the game, played by the game.
// A mockup: nothing else is played by the game's rules; Docs/BloodLashRework.md says what each move is. It borrows the shared stage (ShotMockKit.cs: LightMock).
// lashmock.sh compiles copies of a few of the game's files that ask this one first, so the game has nothing of it.
static partial class Shot {
  static bool LashClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("LASHCLIP"); if (env == null) return false;
    var inv = System.Globalization.CultureInfo.InvariantCulture; Func<string, string, string> var_ = (k, no) => Environment.GetEnvironmentVariable(k) ?? no;
    var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1;
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    var g = host.Game; g.Bot = false; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    bool today = q[0].StartsWith("today"), alt = q[0] == "today-alt";
    var m = LashMocks.Of(today ? "flay" : q[0]); V2 home = new V2(560f, 520f);
    me.Kit = Kit.Hemomancer; me.Role = Role.Tank; me.Stats = new Stats(); me.Def = Defs.Get(Role.Tank); me.Weapon = Defs.WeaponOf(WeaponId.BloodLash); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f; me.Combo = 0;
    foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    var foes = new List<Enemy>(); Func<EnemyType, V2, Enemy> put = (type, at) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; return e; };
    foreach (var f in m.Foes) foes.Add(put(f.Type, home + LightMocks.XY(f.At(0f))));
    var far = put(EnemyType.Brute, new V2(1500f, 80f));
    float zoom = float.Parse(var_("LKZOOM", "2.75"), inv); V2 look = new V2(92f, -32f);
    int from = q.Length > 2 ? int.Parse(q[2]) : today ? 0 : Mathf.RoundToInt(m.Real(LashMocks.From) * 60f), len = q.Length > 3 ? int.Parse(q[3]) : today ? (alt ? 150 : 276) : Mathf.RoundToInt(m.Real(LashMocks.To) * 60f), n = 0;
    var steps = new List<string>(); var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(1275f, 5f, 0f); set("aimLine", false);
    var rattle = typeof(ArenaApp).GetMethod("Rattle", f2); float was = -1f;
    ArenaApp.LkHome = home; ArenaApp.LkNow = today ? null : m; if (today) ArenaApp.LkLifts.Clear(); else ArenaApp.LsStart();
    for (int i = -30; i < len; i++) {
      float real = Mathf.Max(0f, i / 60f), t = m.Script(real); ArenaApp.LkT = t; ArenaApp.LkReal = real; Vector3 eye = today ? Vector3.zero : LashMocks.Eye(t);
      g.State = MatchState.Fighting; me.Hp = me.MaxHp; me.InvulnT = 9f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear();
      foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
      if (today) {
        int at = i; HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(240f, 0f), Fire = !alt && at >= 8 && at < 262, WeaponAction = alt && at >= 14 && at < 18 };
        for (int k = 0; k < foes.Count; k++) { var e = foes[k]; e.FireT = 99f; e.Hp = e.MaxHp; }
        Step(host); me.InvulnT = 0f; me.Flash = 0f; me.Aim = 0f; far.Pos = far.Disp = new V2(1500f, 80f); far.FireT = 99f; foreach (var e in foes) e.Disp = e.Pos; me.Pos = me.Disp = home;
      } else {
        me.FireCd = 1f; g.Bullets.Clear(); g.Effects.Clear(); g.Zones.Clear();
        HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(240f, 0f) };
        me.Pos = me.Disp = home + LightMocks.XY(m.Base(t));
        foreach (var e in foes) e.Pos = e.Disp = new V2(1500f, 860f);  // (out of its way while the game plays its frame)
        if (i > 0) { foreach (var v in m.Hits) if (m.Real(v.T) > was && m.Real(v.T) <= real && v.Shake > 0f) rattle.Invoke(app, new object[] { v.Shake, 0.22f }); was = real; }
        Step(host); me.InvulnT = 0f; me.Flash = 0f; me.Aim = 0f; far.Pos = far.Disp = new V2(1500f, 80f); far.FireT = 99f;
        me.Pos = me.Disp = home + LightMocks.XY(m.Base(t)); g.Bullets.Clear(); g.Effects.Clear(); g.Zones.Clear(); me.Chains.Clear(); me.ChainLinks.Clear(); me.ChainT.Clear();
        for (int k = 0; k < foes.Count; k++) {
          var e = foes[k]; var f = m.Foes[k]; var at = f.At(t); e.Pos = e.Disp = home + LightMocks.XY(at); e.Hp = e.MaxHp; e.FireT = 99f; e.FrozenT = e.FrostChillT = e.IceT = e.SlowT = 0f; e.StunT = LashMocks.Stunned(k, t) ? 0.2f : 0f; e.Flash = 0f;
          ArenaApp.LkLifts[e.Id] = at.z; e.AirFrom = 0f; e.AirMax = 0.6f; e.AirT = at.z > 3f ? 0.3f : 0f;
          foreach (float b in f.Struck) if (t >= b && real - m.Real(b) < 0.09f) e.Flash = 0.1f;
          int links = LashMocks.Links(k, t); if (links > 0) { me.Chains.Add(e.Id); me.ChainLinks.Add((byte)links); me.ChainT.Add(3f); }
        }
      }
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); set("camZoom", zoom); set("camFocus", home + look + LightMocks.XY(eye) - new V2(lean.X, -lean.Y)); set("trauma", 0f);
      if (i >= from && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(var_("LKLABEL", "0") == "1" ? t.ToString("0.00") : today ? (alt ? "IN THE GAME  Alt: Thousand Lashes" : "IN THE GAME  Fire, held") : LashMocks.Say(t)); }
      else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    public static class LashMocks
    {
        /// A move: its body's keys from its own start (KatanaMoves.cs's letters; no keys at 0: it begins from wherever the last one left it), the whip's (below), s until the next may
        /// take over, whether it's an Alt, and what it does.
        sealed class Move { public string Name, Body, Whip = ""; public float Len; public bool Alt; public Action<float> Do = t => { }; }
        /// The whip's end held on to something: from when to when (s to get there, and to let go), where, how many turns round it and how wide, and how far it bows on the way there.
        sealed class Hook { public float T0, T1, In = 0.06f, Out = 0.1f; public Func<float, Vector3> At; public Func<float, float> R = t => 11f, Turns = t => 0f; public float Rise = 5f; public Func<float, float> Bow = t => 0f; }

        // His guard: the grip low at his right, the lash lying on the floor.
        const string Guard = "h 11 12 21|b 30 -20|g 0|l 9 -12 23|y 0|c 3|n 8|w 14|s 0|u 0|p 0|r 0|R -6 8 0|L 7 -7 0|E 0|e 0";
        // The whip: h how long it is (px), how long its tip lags its grip (s), how slack it is (0 none); p how thick; e how much it leaves in the air; r how hot it is.
        const string WhipGuard = "h 105 .05 1|p 1|e 0|r 0";
        static readonly Vector2[] Near = { new Vector2(112f, -36f), new Vector2(124f, 8f), new Vector2(104f, 50f), new Vector2(160f, -16f), new Vector2(158f, 38f), new Vector2(146f, -66f) };

        static readonly Dictionary<string, Move> Moves = new Dictionary<string, Move> {
            // ---- The chain: every lash that lands hooks them; the Spine Splitter spends them ----
            { "flay", new Move { Name = "Flay", Len = 0.62f, Do = t => { Step(t + 0.12f, 0.12f, 10f); Lash(t + 0.14f, t + 0.32f, 15f, 16f, 7f, 0.2f, 1, true); Crack(t + 0.255f, 1f); Step(t + 0.42f, 0.16f, -10f); },
                Body = "h .1 -7 17 27,.15 8 18 29,.2 26 3 28,.27 15 -16 29,.42 10 -16 27,.62 11 12 21|b .1 158 14,.15 118 8,.2 16 2,.27 -84 2,.34 -122 8,.44 -96 0,.62 30 -20|l .1 15 -9 27,.2 -4 -17 24,.42 -5 -16 23,.62 9 -12 23"
                     + "|w .1 46,.2 -10,.28 -40,.42 -28,.62 14|n .1 -2,.2 27,.3 20,.62 8|c .1 6,.2 9,.42 6,.62 3|s .1 9,.25 -9,.62 0|R .1 -9 9 0,.62 -6 8 0|L .1 4 -7 4,.19 17 -7 0,.44 16 -7 0,.62 7 -7 0|E .14 0,.18 1,.28 1,.34 0",
                Whip = "h .1 150 .045 .2,.15 180 .045 0,.3 186 .04 0,.42 150 .07 .5,.62 105 .05 1|e .13 0,.15 1,.32 1,.38 0|p .1 1.2,.3 1.2,.62 1" } },
            { "undertow", new Move { Name = "Undertow", Len = 0.8f, Do = t => { Lash(t + 0.16f, t + 0.52f, 16f, -20f, 34f, 0.3f, 1, false); Scrape(t + 0.16f, t + 0.52f); },
                Body = "y .12 -46,.19 20,.3 170,.42 318,.5 366,.6 360,.8 360|h .12 8 -15 20,.2 23 4 14,.42 23 10 14,.52 12 18 20,.8 11 12 21|b .12 -116 0,.2 -20 -7,.42 12 -7,.52 72 -2,.64 60 -12,.8 30 -20|l .12 4 -4 22,.2 -8 -15 20,.42 -8 -15 20,.56 2 -16 24,.8 9 -12 23"
                     + "|c .12 8,.2 14,.42 13,.56 6,.8 3|n .12 14,.2 30,.42 24,.56 8|w .12 -36,.2 4,.42 8,.52 28,.8 14|s .2 -8,.42 -6,.56 0|R .14 -8 9 0,.24 -4 13 3,.34 -2 14 0,.5 -13 10 0,.66 -12 9 0,.8 -6 8 0|L .14 9 -8 0,.3 9 -9 0,.38 12 -6 5,.5 12 -9 0,.8 7 -7 0|E .16 0,.2 1,.46 1,.54 0",
                Whip = "h .12 140 .05 .3,.2 176 .05 0,.46 182 .045 0,.62 140 .06 .6,.8 105 .05 1|e .15 0,.18 1,.5 1,.58 0|p .12 1.2,.46 1.2,.8 1" } },
            { "crossfang", new Move { Name = "Crossfang", Len = 0.86f, Do = t => { Fang(t + 0.215f, 46f, -1f, 1); Fang(t + 0.485f, 46f, 1f, 1); Crack(t + 0.215f, 1.1f, new Vector3(168f, 0f, 24f)); Crack(t + 0.485f, 1.35f, new Vector3(168f, 0f, 24f)); Cross(t + 0.215f, -1f); Cross(t + 0.485f, 1f); },
                Body = "h .1 -4 15 50,.16 12 10 52,.21 26 0 32,.26 16 -13 18,.33 3 -16 34,.38 -2 -11 51,.43 12 -7 53,.48 26 3 32,.54 16 16 17,.66 12 17 20,.86 11 12 21|b .1 156 44,.16 58 76,.21 6 2,.26 -58 -34,.33 -150 4,.38 -150 52,.43 -56 76,.48 -4 2,.54 62 -34,.66 70 -20,.86 30 -20"
                     + "|l .1 16 -8 32,.21 -6 -16 24,.33 -4 -14 24,.43 16 -4 34,.5 -8 -15 22,.66 -4 -16 22,.86 9 -12 23|w .1 36,.21 -4,.27 -36,.38 -32,.48 8,.55 38,.86 14|n .1 -14,.21 24,.27 32,.38 -12,.48 26,.55 36,.86 8|c .1 1,.21 7,.27 10,.38 0,.48 8,.55 11,.86 3|u .34 0,.41 8,.48 0"
                     + "|R .1 -8 8 0,.34 -8 8 0,.42 4 8 8,.48 16 8 0,.7 14 8 0,.86 -6 8 0|L .1 6 -7 3,.2 16 -7 0,.36 14 -7 0,.44 2 -8 5,.5 -9 -8 0,.72 -7 -8 0,.86 7 -7 0|E .14 0,.18 1,.26 1,.3 0,.42 0,.45 1,.54 1,.6 0",
                Whip = "h .1 150 .05 .2,.17 190 .05 0,.54 194 .05 0,.68 150 .07 .5,.86 105 .05 1|e .12 0,.15 1,.27 1,.31 0,.39 0,.42 1,.55 1,.62 0|p .1 1.25,.54 1.25,.86 1|r .16 0,.21 1,.27 0,.43 0,.48 1,.55 0" } },

            { "spine", new Move { Name = "Spine Splitter", Len = 1.04f, Do = t => {
                    float at = t + 0.415f; spent.Add(t + 0.58f); var pts = Enumerable.Range(0, 17).Select(i => Later(at) + V(44f + 11.5f * i, (i % 2 == 0 ? 6f : -6f) + 3f * ArenaApp.LsNoise(i * 7))).ToArray(); Shake(at, 11f, 0.09f); Crack(at, 1.3f, new Vector3(226f, 0f, 10f)); Rift(at, 40f, 236f); Thorns(at + 0.02f, pts, 58f, 0.4f, 0.011f, false); Ring(at, () => Later(at) + V(30f, 0f), 50f);
                    foreach (int k in Ordered(at)) { var p = m.Foes[k].At(at); if (Mathf.Abs(p.y) > 46f) continue; float s = at + 0.03f + 0.001f * (p.x - 60f); Strike(k, s, 0.9f, 0.01f, 3f); Blow(k, s, V(10f, Mathf.Sign(p.y + 0.1f) * 14f), 46f, 0.46f, 0.5f); links.Add(V(k, s, 2f)); } },
                Body = "h .12 8 9 18,.2 2 7 46,.27 -6 3 57,.31 8 2 54,.36 25 2 20,.66 24 2 18,.84 14 10 24,1.04 11 12 21|b .12 30 -20,.2 20 60,.27 0 142,.31 0 92,.36 0 -8,.66 0 -8,.84 30 -10,1.04 30 -20|l .12 9 -8 18,.2 3 -2 42,.27 -6 -1 53,.31 8 -1 50,.36 23 -2 16,.66 22 -2 14,.84 12 -12 22,1.04 9 -12 23"
                     + "|u .12 0,.2 20,.28 26,.36 0|n .12 28,.2 0,.28 -28,.36 48,.66 42,1.04 8|c .12 12,.2 1,.3 -1,.36 14,.66 12,1.04 3|w .12 10,.28 0,.66 0,1.04 14|p .28 -12,.36 12,.6 5,.8 0|R .12 -7 8 0,.24 -8 8 9,.36 -12 9 0,.7 -12 9 0,1.04 -6 8 0|L .12 7 -8 0,.24 2 -7 12,.36 15 -9 0,.76 15 -9 0,1.04 7 -7 0|E .28 0,.31 1,.38 1,.44 0",
                Whip = "h .12 110 .05 .6,.2 170 .06 .1,.3 236 .03 0,.66 236 .03 0,.84 150 .06 .6,1.04 105 .05 1|e .26 0,.29 1,.38 1,.46 0|p .2 1.4,.66 1.4,1.04 1|r .28 0,.34 1,.5 0" } },
            { "viper", new Move { Name = "Viper", Len = 0.98f, Do = t => {
                    int[] who = { 2, 1, 0, 3, 4, 5 }; float a = t + 0.14f, gap = 0.085f; Func<float, Vector3> at = x => { float u = Mathf.Clamp((x - a) / gap, 0f, who.Length - 1.001f); int i = (int)u; float e = S(u - i, 0.15f, 1f); return Vector3.Lerp(Foe(who[i], x, 26f), Foe(who[i + 1 < who.Length ? i + 1 : i], x, 26f), e) + V(-46f * Mathf.Sin(MathX.Pi * e), 0f, 22f * Mathf.Sin(MathX.Pi * e)); };
                    hooks.Add(new Hook { T0 = a - 0.05f, T1 = a + gap * (who.Length - 1) + 0.03f, In = 0.05f, Out = 0.1f, At = at, Bow = x => 62f * Mathf.Sin((x - a) / gap * MathX.Pi) }); for (int i = 0; i < who.Length; i++) { float s = a + gap * i + (i == 0 ? 0f : 0.0001f); int k = who[i]; Strike(k, s, 0.9f, 0.014f, 3.5f); CrackAt(s, () => Foe(k, s, 28f), 0.8f); Blow(k, s, V(12f, 0f), 9f, 0.24f, 0.3f); links.Add(V(k, s, 1f)); } },
                Body = "h .09 -5 16 34,.14 25 9 29,.2 20 11 33,.225 26 5 29,.28 20 7 34,.31 27 1 29,.37 20 3 34,.395 27 2 29,.45 20 6 34,.48 27 6 29,.53 20 2 34,.565 28 -3 29,.72 20 2 30,.98 11 12 21|b .09 120 30,.14 20 0,.2 30 24,.225 4 0,.28 10 24,.31 -16 0,.37 -10 24,.395 -4 0,.45 0 24,.48 12 0,.53 0 24,.565 -24 0,.72 0 -10,.98 30 -20"
                     + "|l .09 14 -10 28,.14 -5 -16 24,.565 -7 -17 25,.72 0 -16 23,.98 9 -12 23|w .09 42,.14 -10,.2 2,.225 -14,.28 -2,.31 -20,.37 -6,.395 -18,.45 -2,.48 -14,.53 -6,.565 -30,.74 -14,.98 14|n .09 -6,.14 24,.2 16,.225 26,.28 18,.31 28,.37 18,.395 28,.45 18,.48 28,.53 18,.565 34,.74 18,.98 8|c .09 4,.14 7,.565 10,.74 6,.98 3"
                     + "|R .1 -10 9 0,.7 -10 9 0,.98 -6 8 0|L .1 14 -7 0,.7 15 -7 0,.98 7 -7 0", Whip = "h .09 150 .05 .2,.14 180 .04 0,.58 180 .04 0,.74 140 .06 .6,.98 105 .05 1|e .1 0,.13 1,.58 1,.66 0|p .09 1.15,.98 1|r .12 0,.14 1,.56 1,.66 0" } },

            // ---- The Alt ----
            { "thousand", new Move { Name = "Thousand Lashes", Alt = true, Len = 1.94f, Do = t => {
                    for (int i = 0; i < 10; i++) { float s = t + Flurry0 + FlurryGap * i; float side = i % 2 == 0 ? -1f : 1f; int a = new[] { 0, 2, 1, 5, 4, 3, 2, 0, 1, 4 }[i], b = new[] { 1, 4, 3, 0, 1, 5, 1, 3, 4, 5 }[i]; Crack(s, 0.75f); Slit(s, i); foreach (int k in new[] { a, b }) { Strike(k, s + 0.002f * (k + 1), 0.8f, k == a ? 0.006f : 0f, k == a ? 2.5f : 0f); Blow(k, s + 0.002f * (k + 1), V(4f, side * 7f), 6f, 0.2f, 0.2f); } }
                    float at = t + 1.41f; Shake(at, 18f, 0.15f); Crack(at, 2.2f, new Vector3(160f, 0f, 20f)); Cross(at, 1f, 1.5f); Cross(at + 0.012f, -1f, 1.5f); Func<Vector3> c = () => Later(at) + V(132f, 0f); Ring(at, c, 150f); Pool(at, c, 84f); for (int k = 0; k < 6; k++) { int j = k; Thorns(at + 0.03f + 0.012f * k, Enumerable.Range(0, 5).Select(i => Foe(j, at, 0f) + V(Mathf.Cos(i * 1.257f) * 11f, Mathf.Sin(i * 1.257f) * 11f)).ToArray(), 42f, 0.3f, 0f, false); } Throw(at, c, 130f, 40f, 44f, 0.6f, -1); },
                Body = null, Whip = null } },
        };
        const float Flurry0 = 0.16f, FlurryGap = 0.088f;

        /// Thousand Lashes' ten: right, left, high and low by turns, then both hands over the head.
        static void Flail(Move mv)
        {
            string h = "h .1 -5 16 36", b = "b .1 130 26", w = "w .1 40", n = "n .1 2", l = "l .1 14 -10 28", s = "s .1 0"; Func<float, string> N = x => x.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
            for (int i = 0; i < 10; i++)
            {
                float at = Flurry0 + FlurryGap * i, e = i % 2 == 0 ? 1f : -1f, z = new[] { 34f, 30f, 22f, 40f, 26f, 36f, 20f, 42f, 28f, 32f }[i], up = new[] { 20f, 0f, -16f, 34f, -8f, 24f, -18f, 36f, 4f, 10f }[i];
                h += "," + N(at - 0.022f) + " 17 " + N(13f * e) + " " + N(z + 6f) + "," + N(at) + " 27 0 " + N(z) + "," + N(at + 0.026f) + " 17 " + N(-13f * e) + " " + N(z - 3f); b += "," + N(at - 0.022f) + " " + N(74f * e) + " " + N(up) + "," + N(at) + " 0 0," + N(at + 0.026f) + " " + N(-74f * e) + " " + N(-up * 0.6f);
                w += "," + N(at - 0.022f) + " " + N(24f * e) + "," + N(at + 0.026f) + " " + N(-26f * e); n += "," + N(at - 0.022f) + " " + N(10f + i) + "," + N(at) + " " + N(20f + i); s += "," + N(at) + " " + N(6f * e); l += "," + N(at) + " -5 " + N(-15f + 2f * e) + " " + N(25f + 2f * e);
            }
            mv.Body = h + ",1.12 4 6 48,1.24 -7 3 58,1.3 4 2 56,1.36 25 1 16,1.62 24 1 16,1.78 13 10 22,1.94 11 12 21|" + b + ",1.12 -90 50,1.24 0 140,1.3 0 90,1.36 0 -8,1.62 0 -8,1.94 30 -20|" + w + ",1.16 0,1.62 0,1.94 14|" + n + ",1.12 10,1.24 -30,1.36 52,1.62 44,1.94 8|" + s + ",1.12 0|" + l + ",1.12 4 -4 46,1.24 -6 -2 54,1.3 4 -2 52,1.36 22 -3 12,1.62 21 -3 12,1.94 9 -12 23"
                + "|c .1 5,.16 8,1.04 10,1.14 12,1.24 -1,1.36 15,1.62 13,1.94 3|u 1.14 0,1.22 14,1.29 16,1.36 0|R .12 -12 9 0,1.14 -12 9 0,1.25 -6 8 9,1.36 -14 10 0,1.66 -14 10 0,1.94 -6 8 0|L .12 15 -8 0,1.14 15 -8 0,1.25 4 -8 12,1.36 15 -9 0,1.66 15 -9 0,1.94 7 -7 0|E .14 0,.2 1,1.0 1,1.1 0,1.26 0,1.3 1,1.38 1,1.46 0|g 1.06 0,1.22 1,1.32 0";
            mv.Whip = "h .1 150 .04 .1,.16 178 .03 0,1.04 182 .03 0,1.2 200 .05 0,1.62 205 .03 0,1.78 140 .06 .6,1.94 105 .05 1|e .11 0,.14 1,1.02 1,1.08 0,1.22 0,1.26 1,1.38 1,1.48 0|p .1 1.15,1.04 1.15,1.24 1.5,1.62 1.4,1.94 1|r .14 .3,1.04 .9,1.3 1,1.5 0";
        }

        static readonly Dictionary<string, string> Shows = new Dictionary<string, string> {
            { "chain", "flay viper crossfang undertow spine" }, { "a-thousand", "thousand" },
        };
        /// The chain builder's clips: a move cut out of the list it belongs in, or, for one that isn't in it, out of the moves before it. Every move starts and ends in the guard, so they join in any order.
        static readonly Dictionary<string, string> Cuts = new Dictionary<string, string> {
            { "c-flay", "chain:0" }, { "c-viper", "chain:1" }, { "c-crossfang", "chain:2" }, { "c-undertow", "chain:3" }, { "c-spine", "chain:4" },
        };
        public static float From, To;  // the part of the list a clip shows (s)

        static LightMock m; static List<Vector3> home, ends;  // where each enemy walks back to, and where it will be once every blow has run out
        static readonly Dictionary<int, int> walks = new Dictionary<int, int>(); static readonly List<Vector3> stun = new List<Vector3>(), links = new List<Vector3>();
        static readonly List<KeyValuePair<float, string>> said = new List<KeyValuePair<float, string>>(); static readonly List<Vector4> moved = new List<Vector4>();
        static readonly List<Hook> hooks = new List<Hook>(); static readonly List<float> spent = new List<float>();
        static readonly List<Action<ArenaApp, bool>> fx = new List<Action<ArenaApp, bool>>(); static readonly List<Action<ArenaApp>> floor = new List<Action<ArenaApp>>();
        internal static ArenaApp.KtClip Body, Whip; public const float U = 1.04f;  // (px a unit of the figure's)
        static Vector3 V(float x, float y, float z = 0f) => new Vector3(x, y, z);
        static float S(float t, float a, float b) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }
        public static bool Stunned(int k, float t) { foreach (var s in stun) if ((int)s.x == k && t >= s.y && t < s.z) return true; return false; }
        public static string Say(float t) { string s = ""; foreach (var k in said) if (t >= k.Key) s = k.Value; return s; }
        static bool chained;
        /// How many links an enemy has on it then: from every lash, until they're spent.
        public static int Links(int k, float t) { if (!chained) return 0; float since = -1f; foreach (float s in spent) if (t >= s) since = s; float n = 0f; foreach (var l in links) if ((int)l.x == k && l.y > since && l.y <= t) n += l.z; return Mathf.Min(4, (int)n); }
        /// The camera keeps up with him, a little late.
        public static Vector3 Eye(float t) { Vector3 e = V(0f, 0f); for (int i = 0; i < 12; i++) e += m.Base(t - 0.02f * i); e = e / 12f; return e; }

        public static LightMock Of(string id)
        {
            int only = -1; if (Cuts.TryGetValue(id, out var cut)) { id = cut.Split(':')[0]; only = int.Parse(cut.Split(':')[1]); }
            bool listed = Shows.TryGetValue(id, out var line), show = listed && only < 0; var ids = (listed ? line : id).Split(' '); if (Moves["thousand"].Body == null) Flail(Moves["thousand"]);
            m = new LightMock { Glow = t => 0f }; walks.Clear(); fx.Clear(); floor.Clear(); moved.Clear(); said.Clear(); stun.Clear(); links.Clear(); hooks.Clear(); spent.Clear(); chained = !Moves[ids[0]].Alt;
            foreach (var p in Near) m.Foes.Add(new LightMock.Foe { Stand = V(p.x, p.y) });
            home = m.Foes.Select(f => f.Stand).ToList(); ends = home.ToList();
            float lead = show ? 0.3f : 0f, at = lead, back = show ? 0.3f : 0.14f, tail = show ? 0.35f : 0f; var starts = new List<float>(); var keys = new Dictionary<char, List<float[]>>(); var whip = new Dictionary<char, List<float[]>>();
            foreach (var g in Parse(Guard, true)) keys[g.Key] = new List<float[]> { g.Value[0], Copy(g.Value[0], lead) };
            foreach (var g in Parse(WhipGuard, true)) whip[g.Key] = new List<float[]> { g.Value[0], Copy(g.Value[0], lead) };
            for (int i = 0; i < ids.Length; i++)
            {
                var mv = Moves[ids[i]]; starts.Add(at); Lay(keys, Parse(mv.Body, false), at, Parse(Guard, true)); Lay(whip, Parse(mv.Whip, false), at, Parse(WhipGuard, true)); at += mv.Len;
                if (show) said.Add(new KeyValuePair<float, string>(starts[i], mv.Alt ? "ALT  " + mv.Name.ToUpperInvariant() : mv.Name));
            }
            foreach (bool w in new[] { false, true }) { var rest = Parse(w ? WhipGuard : Guard, true); foreach (var g in rest) g.Value[0] = Copy(g.Value[0], back); Lay(w ? whip : keys, rest, at, rest); }
            m.Len = at + back + tail; From = only < 0 ? 0f : starts[only]; To = only < 0 ? m.Len : only + 1 < ids.Length ? starts[only + 1] : starts[only] + Moves[ids[only]].Len;
            foreach (var k in keys.Values.Concat(whip.Values)) k.Add(Copy(k[k.Count - 1], m.Len + 9f));
            m.Body = Text(keys); Body = new ArenaApp.KtClip(m.Body); Whip = new ArenaApp.KtClip(Text(whip));
            m.Base = t => { float x = 0f; foreach (var s in moved) x += s.z * S(t, s.x, s.x + s.y); return V(x, 0f); };
            for (int i = 0; i < ids.Length; i++) Moves[ids[i]].Do(starts[i]);
            m.Fx = (app, glow) => { app.LsSheet(glow); foreach (var f in fx) f(app, glow); }; m.Floor = app => { foreach (var f in floor) f(app); };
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
                list.RemoveAll(k => k[0] >= at - 1e-4f); var next = mine.TryGetValue(c, out var own) ? own : guard[c].Select(k => Copy(k, 0.14f)).ToList();
                // (a whole turn off: every key before it goes with it, so what trails the grip doesn't see a jump)
                if (c == 'y' || c == 'b') { float turn = 360f * Mathf.Round((now[1] - next[0][1]) / 360f); if (turn != 0f) { foreach (var k in list) k[1] -= turn; now[1] -= turn; } }
                list.Add(Copy(now, at - 0.0002f)); list.Add(Copy(now, at)); foreach (var k in next) list.Add(Copy(k, at + k[0]));
            }
        }

        // ---- The whip ----
        public const int Joints = 84;
        /// Where a place of the figure's (its frame, units) is then, px.
        static Vector3 Out(float t, Vector3 p)
        {
            float y = Body.At(9, t, 0f) * Mathf.Deg2Rad, e = Body.At(10, t, 0f) * Mathf.Deg2Rad, c = Mathf.Cos(y), s = Mathf.Sin(y); p.z -= 20f; var d = V(p.x * c - p.y * s, p.x * s + p.y * c, p.z); c = Mathf.Cos(e); s = Mathf.Sin(e); d = V(d.x * c + d.z * s, d.y, d.z * c - d.x * s);
            return m.Base(t) + V(d.x, d.y, d.z + 20f + Body.At(12, t, 0f)) * U;
        }
        public static Vector3 Hand(float t) => Out(t, V(Body.At(0, t, 0f), Body.At(1, t, 0f), Body.At(2, t, 0f)));
        static Vector3 Way(float t) { float g = (Body.At(3, t, 0f) + Body.At(9, t, 0f)) * Mathf.Deg2Rad, up = (Body.At(4, t, 0f) - Body.At(10, t, 0f)) * Mathf.Deg2Rad; return V(Mathf.Cos(up) * Mathf.Cos(g), Mathf.Cos(up) * Mathf.Sin(g), Mathf.Sin(up)); }
        /// Which way the grip points then, pulled toward what the whip holds.
        public static Vector3 Grip(float t) { var w = Way(t); foreach (var k in hooks) { float g = Hold(k, t); if (g > 0f) w = Vector3.Lerp(w, (k.At(t) - Hand(t)).normalized, g * 0.85f).normalized; } return w; }
        static float Hold(Hook k, float t) => S(t, k.T0, k.T0 + k.In) * (1f - S(t, k.T1, k.T1 + k.Out));

        /// Its line, grip to tip: each joint goes the way the grip did a moment ago, later the further out, sinking where it's slack; or out to what it holds and round it.
        public static void Curve(float t, Vector3[] to)
        {
            float len = Whip.At(0, t, 0f), lag = Whip.At(1, t, 0f), slack = Mathf.Clamp01(Whip.At(2, t, 0f)), ds = len / Joints; Vector3 root = Hand(t) + Grip(t) * (10f * U), p = root;
            for (int i = 0; i <= Joints; i++)
            {
                to[i] = p; float f = (i + 0.5f) / Joints; Vector3 d = Way(t - lag * Mathf.Pow(f, 1.25f) * 1.6f);
                if (slack > 0f) { float g = slack * (55f * Mathf.Sin(f * 8.5f + 0.6f) * f + 7f * Mathf.Sin(t * 2.1f + f * 5f) * f) * Mathf.Deg2Rad, c = Mathf.Cos(g), s = Mathf.Sin(g); d = V(d.x * c - d.y * s, d.x * s + d.y * c, d.z - slack * (0.35f + 3f * f)).normalized; }
                Vector3 q = p + d * ds; if (q.z < 2.4f) { float dz = 2.4f - p.z, flat = Mathf.Sqrt(Mathf.Max(0.05f, ds * ds - dz * dz)), l = Mathf.Sqrt(d.x * d.x + d.y * d.y); q = l < 0.02f ? p + V(flat, 0f, dz) : p + V(d.x / l * flat, d.y / l * flat, dz); }
                p = q;
            }
            foreach (var k in hooks)
            {
                float g = Hold(k, t); if (g <= 0f) continue; Vector3 c = k.At(t), go = c - root; float r = k.R(t), turns = k.Turns(t), a0 = Mathf.Atan2(-go.y, -go.x) + 1.35f, bow = k.Bow(t); Vector3 enter = turns > 0.01f ? c + V(Mathf.Cos(a0) * r, Mathf.Sin(a0) * r, k.Rise * 0.5f) : c;
                float reach = (enter - root).magnitude, round = turns * MathX.Tau * r, whole = reach + round; Vector3 side = V(-go.y, go.x).normalized;
                for (int i = 0; i <= Joints; i++)
                {
                    float s = whole * i / Joints; Vector3 q;
                    if (s <= reach) { float u = s / reach; q = Vector3.Lerp(root, enter, u) + (side * bow + V(0f, 0f, Mathf.Abs(bow) * 0.35f)) * Mathf.Sin(MathX.Pi * u); }
                    else { float u = (s - reach) / Mathf.Max(1f, round), a = a0 - u * turns * MathX.Tau; q = c + V(Mathf.Cos(a) * r, Mathf.Sin(a) * r, k.Rise * (0.5f - u)); }
                    if (q.z < 2.4f && k.At(t).z > 2f) q.z = 2.4f; to[i] = Vector3.Lerp(to[i], q, g);
                }
            }
        }
        static readonly Vector3[] tmp = new Vector3[Joints + 1];
        static Vector3 Tip(float t) { Curve(t, tmp); return tmp[Joints]; }

        // ---- Where things are ----
        static void Step(float t, float dur, float x) => moved.Add(new Vector4(t, dur, x, 0f));
        static Vector3 Later(float t) => m.Base(t);
        static Vector3 Foe(int k, float t, float z) { var p = m.Foes[k].At(t); return V(p.x, p.y, p.z + z); }
        static List<int> Ordered(float t) => Enumerable.Range(0, m.Foes.Count).OrderBy(k => m.Foes[k].At(t).x).ToList();

        // ---- What a move does ----
        static void Shake(float t, float shake, float stop = 0f) => m.Hits.Add(new LightMock.Hit { T = t, At = V(-9000f, 0f), Size = 0.01f, Stop = stop, Shake = shake });
        /// A lash landing on one: it flashes, blood flies, and the blow is felt.
        static void Strike(int k, float t, float size, float stop, float shake) { m.Foes[k].Struck.Add(t); if (shake > 0f || stop > 0f) Shake(t, shake, stop); var p = Foe(k, t, 26f); Vector3 d = p - Later(t); float g = Mathf.Atan2(d.y, d.x); fx.Add((app, glow) => app.LsHit(p, g, size, t, k, glow)); }
        static void Halt(int k, float t)
        {
            if (!walks.TryGetValue(k, out int w)) return; var f = m.Foes[k]; var b = f.Blows[w]; float u = Mathf.Clamp01((t - b.T) / b.Dur), o = 1f - (1f - u) * (1f - u);
            ends[k] -= b.Go * (1f - o); b.Go = b.Go * o; b.Dur = Mathf.Max(0.001f, Mathf.Min(b.Dur, t - b.T)); f.Blows[w] = b; walks.Remove(k);
        }
        static void Walk(int k, float t) { Vector3 d = home[k] - ends[k]; d.z = -ends[k].z; if (d.magnitude < 1f) return; m.Foes[k].Blows.Add(new LightMock.Blow { T = t, Dur = 0.3f + d.magnitude / 130f, Go = d }); walks[k] = m.Foes[k].Blows.Count - 1; ends[k] = home[k]; }
        /// An enemy knocked `go`, `up` off its feet, stunned; then it walks back to where it stood.
        static void Blow(int k, float t, Vector3 go, float up, float dur, float stunned) { Halt(k, t); m.Foes[k].Blows.Add(new LightMock.Blow { T = t, Dur = dur, Go = go, Up = up }); ends[k] += go; if (stunned > 0f) stun.Add(V(k, t + dur * 0.8f, t + dur + stunned)); Walk(k, t + dur + stunned * 0.6f + 0.05f); }

        /// The whip swept from a to b: everyone its outer half touches is struck as it gets to them, thrown `push` away from him (less than 0: to him).
        static void Lash(float a, float b, float wide, float push, float up, float stunned, int hooksOn, bool tips)
        {
            var left = Enumerable.Range(0, m.Foes.Count).ToList(); int n = 0;
            for (float t = a; t < b && left.Count > 0; t += 0.002f)
            {
                Curve(t, tmp);
                foreach (int k in left.ToList())
                {
                    var p = m.Foes[k].At(t); bool hit = false, tip = false; for (int i = Joints * 2 / 5; i <= Joints && !hit; i++) { float dx = tmp[i].x - p.x, dy = tmp[i].y - p.y; if (dx * dx + dy * dy < wide * wide) { hit = true; tip = i > Joints * 4 / 5; } }
                    if (!hit) continue; left.Remove(k); Strike(k, t, tip ? 1.15f : 0.95f, n == 0 ? 0.045f : 0.008f, n == 0 ? 5f : 1.5f); n++; Vector3 o = p - Later(t); o.z = 0f; Blow(k, t, o.normalized * push, up, up > 20f ? 0.44f : 0.28f, stunned); links.Add(V(k, t, hooksOn + (tip && tips ? 1 : 0)));
                }
            }
        }
        /// A crack straight ahead: everyone in front within reach.
        static void Fang(float t, float deg, float side, int add) { int n = 0; foreach (int k in Ordered(t)) { Vector3 d = m.Foes[k].At(t) - Later(t); d.z = 0f; if (Mathf.Abs(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg) > deg) continue; float s = t + 0.0003f * d.magnitude; Strike(k, s, 1f, n == 0 ? 0.06f : 0.006f, n == 0 ? 7f : 1f); Blow(k, s, V(9f, side * 12f), 12f, 0.26f, 0.2f); links.Add(V(k, s, add)); n++; } }
        /// Everyone within `r` of `c` thrown out from it, as the wave gets to them.
        static void Throw(float t, Func<Vector3> c, float r, float push, float up, float stunned, int but)
        {
            Vector3 o = c(); foreach (int k in Ordered(t)) { if (k == but) continue; Vector3 d = m.Foes[k].At(t) - o; d.z = 0f; if (d.magnitude > r + 8f) continue; float at = t + 0.002f + 0.0008f * d.magnitude, near = 1f - 0.4f * d.magnitude / (r + 8f); Strike(k, at, 1.1f, 0f, 1f); Blow(k, at, d.normalized * (push * near), up * near, 0.5f, stunned); }
        }

        // ---- The blood ----
        static void Crack(float t, float size, Vector3? at = null) { Vector3 p = at.HasValue ? Later(t) + at.Value : Tip(t); fx.Add((app, glow) => app.LsCrack(p, size, t, glow)); }
        static void CrackAt(float t, Func<Vector3> at, float size) { var p = at(); fx.Add((app, glow) => app.LsCrack(p, size, t, glow)); }
        static void Ring(float t, Func<Vector3> c, float r) { var p = c(); fx.Add((app, glow) => app.LsRing(p, r, t, glow)); }
        static void Pool(float t, Func<Vector3> c, float r, float life = 1.1f) { var p = c(); floor.Add(app => app.LsPool(p, r, t, life)); }
        static void Thorns(float t, Vector3[] at, float high, float life, float each, bool outward) { var o = V(0f, 0f); foreach (var p in at) o += p / at.Length; fx.Add((app, glow) => app.LsThorns(at, o, high, t, life, each, outward, glow)); }
        static void Rift(float t, float a, float b) { var p = Later(t); floor.Add(app => app.LsRift(p + V(a, 0f), p + V(b, 0f), t)); }
        static void Cross(float t, float side, float size = 1f) { var p = Later(t) + V(134f, 0f, 30f); fx.Add((app, glow) => app.LsCut(p + V(-26f, -side * 62f * size, 42f), p + V(20f, side * 62f * size, -24f), V(40f * size, 0f, 0f), 15f * size, t, 0.34f, glow)); }
        static void Slit(float t, int i) { float g = new[] { 0.5f, -0.6f, 0.1f, 1f, -1.1f, 0.7f, -0.2f, 1.3f, -0.8f, 0.3f }[i]; var c = Later(t) + V(128f + 14f * (i % 3 - 1), 20f * ArenaApp.LsNoise(i * 11), 28f); var d = V(0f, Mathf.Cos(g), Mathf.Sin(g) * 0.6f) * 62f; if (i % 2 == 1) d = d * -1f; fx.Add((app, glow) => app.LsCut(c - d, c + d, V(26f, 0f, 0f), 9f, t, 0.24f, glow)); }
        static void Scrape(float a, float b) => fx.Add((app, glow) => { if (glow) return; for (int i = 0; i < 14; i++) { float t = Mathf.Lerp(a, b, i / 14f); if (ArenaApp.LkT < t || ArenaApp.LkT > t + 0.6f) continue; var p = Tip(t); p.z = 2f; app.LsDust(p, t, i); } });
    }

    public partial class ArenaApp
    {
        static readonly Rgba LsWet = new Rgba(0.82f, 0.05f, 0.11f), LsDeep = new Rgba(0.36f, 0.012f, 0.05f), LsPink = new Rgba(1f, 0.5f, 0.5f), LsHot = new Rgba(1f, 0.84f, 0.8f), LsGlow = new Rgba(1f, 0.1f, 0.14f), LsMist = new Rgba(0.5f, 0.05f, 0.09f), LsStone = new Rgba(0.42f, 0.3f, 0.32f);
        public static float LsNoise(int i) => EfNoise(i);
        public static void LsStart() { MeleeFlowOff = true; }
        static bool LsOn(Player p) => LkNow != null && p != null && p.Weapon != null && p.Weapon.Id == WeaponId.BloodLash;

        /// HmTick, as its pose is made: the mockup's.
        void LsPose(Player p, HmBody b, float[] v)
        {
            if (!LsOn(p)) return; for (int k = 0; k < KtN; k++) v[k] = LashMocks.Body.At(k, LkT, 0f); v[TmCut] = 0f;
            float breath = Mathf.Sin(LkReal * 2.6f) * Mathf.Clamp01(LashMocks.Whip.At(2, LkT, 0f)); v[KtHand + 2] += 0.4f * breath; v[KtLeft + 2] += 0.5f * breath; v[KtCrouch] -= 0.3f * breath; b.Feet = 1f;
        }

        readonly Vector3[] lsPts = new Vector3[LashMocks.Joints + 1], lsOld = new Vector3[LashMocks.Joints + 1], lsWas = new Vector3[LashMocks.Joints + 1];
        /// DrawMeleeHeldIdle: the grip in his hand, the lash joint by joint along its line.
        bool LsHold(Player p)
        {
            if (!LsOn(p)) return false; if (!WpPose(p.Disp, 1f, "LashGrip", p)) return true;
            float u = p.Def.BodyR / 18f * MsHeroU; var v = HmBodyOf(p).K.Now; if (wpBodies.TryGetValue(p.Id, out var figure) && figure.R.sqrMagnitude > 1f) { ksShR = figure.R; ksShL = figure.L; }
            KtAxes(p.Aim, out V2 dir, out V2 side); Vector3 hr = KsHand(v, KtHand), hl = KsHand(v, KtLeft), b = LkNow.Base(LkT), way = KtUnturn(v, LashMocks.Grip(LkT)), off = KsOut(v, hr, u) - (LashMocks.Hand(LkT) - b);
            float heat = Mathf.Clamp01(LashMocks.Whip.At(KtRoll, LkT, 0f)), thick = LashMocks.Whip.At(KtPitch, LkT, 1f); wpHot = default(Rgba);
            KsPart("LashGrip", hr, way, 0f, 1.25f, u, dir, side); LashMocks.Curve(LkT, lsPts); float whole = 0f; for (int i = 1; i <= LashMocks.Joints; i++) whole += (lsPts[i] - lsPts[i - 1]).magnitude;
            int n = Mathf.Clamp(Mathf.RoundToInt(whole / (8.5f * Mathf.Sqrt(thick))), 8, 130), at = 1; float gone = 0f, step = whole / n; Vector3 from = lsPts[0];
            for (int i = 1; i <= n; i++)
            {
                float want = step * i; while (at < LashMocks.Joints && gone + (lsPts[at] - lsPts[at - 1]).magnitude < want) { gone += (lsPts[at] - lsPts[at - 1]).magnitude; at++; }
                Vector3 seg = lsPts[at] - lsPts[at - 1], to = lsPts[at - 1] + seg * Mathf.Clamp01((want - gone) / Mathf.Max(0.01f, seg.magnitude)); float f = i / (float)n, wide = (1.75f - 0.85f * f) * thick;
                Vector3 a = from - b + off * (1f - (i - 1f) / n), d = to - b + off * (1f - f) - a; from = to; float len = d.magnitude; if (len < 0.3f) continue;
                wpHot = heat > 0.02f ? LsGlow.Mix(LsHot, 0.35f + 0.5f * f).WithAlpha(heat * (0.35f + 0.5f * f)) : default(Rgba); Vector3 fig = KsFig(v, a, u), x = KtUnturn(v, d / len);
                if (i < n) KtPart("LashLink", fig, x, i * 1.1f, len / (10f * wide * u), u, dir, side, wide); else KtPart("LashTip", fig, x, 0f, 1f, u, dir, side, 1.5f * thick);
            }
            wpHot = default(Rgba); KtArm(1, hr, way, u, dir, side); KtArm(-1, hl, KtWay(20f, 20f), u, dir, side); WpDone(); WpFlush(); return true;
        }

        /// The sheet of blood its outer part leaves where it has just been: thin, torn, brightest along the tip's way.
        public void LsSheet(bool glow)
        {
            const int old = 11, skip = 3; const float dt = 0.0085f; float lit = 0f; for (int i = 0; i <= old; i++) lit = Mathf.Max(lit, LashMocks.Whip.At(KtCut, LkT - dt * i, 0f)); if (lit < 0.02f) return;
            LashMocks.Curve(LkT, lsWas); var mid = Lk2(LkAt(LkNow.Base(LkT))); EfBegin(mid, 24f); int n = LashMocks.Joints;
            for (int k = 1; k <= old; k++)
            {
                float t = LkT - dt * k, e = LashMocks.Whip.At(KtCut, t, 0f), a0 = 1f - (k - 1f) / old, a1 = 1f - k / (float)old; LashMocks.Curve(t, lsOld);
                if (e > 0.02f) for (int i = n * 3 / 10; i + skip <= n; i += skip)
                {
                    Vector3 p = lsWas[i], q = lsWas[i + skip], r = lsOld[i + skip], s = lsOld[i]; float go = (q - r).magnitude, f = (i + skip) / (float)n, f0 = i / (float)n; if (go < 1.5f || go > 130f) continue;
                    float w = Mathf.Clamp01(go / 9f) * e, tear = 0.72f + 0.28f * Mathf.Sin(i * 1.9f + t * 60f), edge = f * f; Rgba c0 = LsDeep.Mix(LsWet, edge), c1 = glow ? LsGlow : c0.Mix(LsPink, edge * edge * 0.5f); float most = (glow ? 0.2f : 0.74f) * w * tear;
                    Vector3 m = (p + r) * 0.5f; EfSliceAt(Lk2(LkAt(m))); Color A = EfInk((glow ? LsGlow : c0).WithAlpha(most * f0 * f0 * a0)), B = EfInk(c1.WithAlpha(most * edge * a0)), C = EfInk(c1.WithAlpha(most * edge * a1)), D = EfInk((glow ? LsGlow : c0).WithAlpha(most * f0 * f0 * a1)); EfQuadCam(EfCam(LkAt(p)), EfCam(LkAt(q)), EfCam(LkAt(r)), EfCam(LkAt(s)), A, B, C, D);
                }
                if (e > 0.02f) { Vector3 p = LkAt(lsWas[n]), q = LkAt(lsOld[n]); float go = (p - q).magnitude; if (go > 1f && go < 160f) { EfBar(p, q, (glow ? 13f : 4.6f) * a0, (glow ? 13f : 4.6f) * a1, (glow ? LsGlow : LsPink).WithAlpha((glow ? 0.34f : 0.95f) * a0 * e), (glow ? LsGlow : LsPink).WithAlpha((glow ? 0.34f : 0.95f) * a1 * e)); if (!glow) EfBar(p, q, 1.9f * a0, 1.9f * a1, LsHot.WithAlpha(a0 * e), LsHot.WithAlpha(a1 * e)); } }
                Array.Copy(lsOld, lsWas, n + 1);
            }
            EfEnd();
        }

        /// A drop flung from `at`: `s` s later (a streak behind it), or nothing once it has landed.
        void LsDrop(Vector3 at, Vector3 go, float s, float size, float fade)
        {
            Vector3 p = at + go * s + new Vector3(0f, 0f, -330f * s * s), v = go + new Vector3(0f, 0f, -660f * s); if (p.z < 1f) return; float l = Mathf.Min(0.03f * v.magnitude, 15f); Vector3 q = p - v.normalized * l; if (q.z < 0.8f) q.z = 0.8f; EfBar(p, q, size * fade, size * 0.25f * fade, LsWet, LsDeep);
        }
        public void LsHit(Vector3 px, float dir, float size, float t, int seed, bool glow)
        {
            float a = LkAge(t); if (a < 0f || a > 0.5f) return; Vector3 w = LkAt(px); V2 c = Lk2(w); EfBegin(c, w.z); float u = Mathf.Clamp01(a / 0.2f), fade = 1f - u; int s = seed * 37 + (int)(t * 977f);
            if (glow) { if (u < 1f) EfPuff(c, w.z, (16f + 18f * u) * size, LsGlow.WithAlpha(0.6f * fade * fade)); EfEnd(); return; }
            if (u < 1f)
            {
                EfPuff(c, w.z, (11f - 7f * u) * size, LsHot.WithAlpha(0.95f * fade)); Vector3 slash = new Vector3(-Mathf.Sin(dir), Mathf.Cos(dir), EfNoise(s) * 0.9f).normalized; float l = (18f + 26f * KnUp(u)) * size; EfBar(w, w + slash * l, 5f * fade * size, 0.3f, LsHot.WithAlpha(fade), LsPink.WithAlpha(0f)); EfBar(w, w - slash * l, 5f * fade * size, 0.3f, LsHot.WithAlpha(fade), LsPink.WithAlpha(0f));
            }
            for (int i = 0; i < 15; i++) { float g = dir + 0.95f * EfNoise(s + i * 7), sp = (70f + 130f * Mathf.Abs(EfNoise(s + i * 3))) * size; LsDrop(w, new Vector3(Mathf.Cos(g) * sp, Mathf.Sin(g) * sp, 70f + 90f * EfNoise(s + i * 5)), a, (2.3f + 1.6f * EfNoise(s + i * 11)) * size, 1f - a / 0.5f); }
            for (int i = 0; i < 4; i++) { float v = a / 0.45f; if (v < 1f) EfPuff(c + V2.FromAngle(dir + 0.7f * EfNoise(s + i * 13)) * ((8f + 26f * KnUp(v)) * size), w.z + 5f * EfNoise(s + i), (5f + 9f * v) * size, LsMist.WithAlpha(0.34f * (1f - v))); }
            EfEnd();
        }
        /// The tip going faster than sound: a flash, a star, a ring thrown off it on edge, blood off its end.
        public void LsCrack(Vector3 px, float size, float t, bool glow)
        {
            float a = LkAge(t); if (a < 0f || a > 0.36f) return; Vector3 w = LkAt(px); V2 c = Lk2(w); EfBegin(c, w.z); float u = Mathf.Clamp01(a / 0.24f), fade = 1f - u; int s = (int)(t * 613f);
            if (glow) { EfPuff(c, w.z, (20f + 30f * u) * size, LsGlow.Mix(LsHot, 0.4f).WithAlpha(0.75f * fade * fade)); EfEnd(); return; }
            EfPuff(c, w.z, 12f * size * fade, Rgba.White.WithAlpha(fade)); for (int i = 0; i < 9; i++) { float g = i * MathX.Tau / 9f + s, l0 = (4f + 20f * KnUp(u)) * size, l1 = l0 + (14f + 9f * EfNoise(s + i * 3)) * size * fade; Vector3 d = new Vector3(Mathf.Cos(g) * 0.35f, Mathf.Cos(g), Mathf.Sin(g)).normalized; EfBar(w + d * l0, w + d * l1, 3.2f * fade * size, 0.3f, Rgba.White.WithAlpha(fade), LsPink.WithAlpha(0f)); }
            Vector3 was = Vector3.zero; float r = (6f + 40f * KnUp(u)) * size; for (int i = 0; i <= 26; i++) { float g = i * MathX.Tau / 26f; Vector3 q = w + new Vector3(Mathf.Cos(g) * r * 0.3f, Mathf.Cos(g) * r, Mathf.Sin(g) * r * 0.8f); q.z = Mathf.Max(1f, q.z); if (i > 0) { EfBar(was, q, 3.4f * fade * size, 3.4f * fade * size, LsPink.WithAlpha(0.85f * fade), LsPink.WithAlpha(0.85f * fade)); } was = q; }
            for (int i = 0; i < 10; i++) { float g = 1.2f * EfNoise(s + i * 7), sp = 90f + 120f * Mathf.Abs(EfNoise(s + i * 3)); LsDrop(w, new Vector3(Mathf.Cos(g) * sp, Mathf.Sin(g) * sp, 60f + 70f * EfNoise(s + i * 5)) * size, a, 2.5f * size, 1f - a / 0.36f); }
            EfEnd();
        }
        /// A wave of blood running out over the floor, its crest breaking into drops.
        public void LsRing(Vector3 px, float r, float t, bool glow)
        {
            float a = LkAge(t), life = 0.34f + 0.0011f * r; if (a < 0f || a > 0.95f) return; V2 c = Lk2(LkAt(px)); int s = (int)(t * 811f); float u = Mathf.Clamp01(a / life), fade = 1f - u, rr = r * KnUp(u), h = Mathf.Min(1f, 0.45f + r / 150f); EfBegin(c, 6f);
            if (glow) { if (u < 1f) { EfWave(c, rr, 24f * fade * h + 2f, LsGlow.WithAlpha(0.45f * fade), 56); EfPuff(c, 8f, r * 0.42f, LsGlow.WithAlpha(0.45f * fade * fade)); } EfEnd(); return; }
            if (u < 1f)
            {
                EfWave(c, rr * 0.94f, (30f * fade + 4f) * h, LsDeep.WithAlpha(0.95f * fade), 56); EfWave(c, rr, (22f * fade + 3f) * h, LsWet.WithAlpha(0.95f * fade), 56); EfWave(c, rr * 1.01f, (7f * fade + 1f) * h, LsPink.WithAlpha(0.9f * fade), 56);
                int n = Mathf.Clamp((int)(r / 6f), 12, 30); for (int i = 0; i < n; i++) { float g = i * MathX.Tau / n + 0.16f * EfNoise(s + i); V2 d = V2.FromAngle(g), p = c + d * rr, q = c + d * (rr + 9f * h + 8f * u); float z = (16f + 13f * EfNoise(s + i * 3)) * h * (0.35f + Mathf.Sin(MathX.Pi * Mathf.Min(1f, u * 1.3f))); EfBar(new Vector3(p.X, p.Y, 2f), new Vector3(q.X, q.Y, Mathf.Max(3f, z)), 6f * h * fade, 0.8f, LsWet, LsPink); if (i % 2 == 0) EfBall(q + d * (5f * u), Mathf.Max(3f, z + 4f), 2.3f * h * fade, LsWet, 6); }
            }
            for (int i = 0; i < 14; i++) { float g = i * MathX.Tau / 14f + 0.4f * EfNoise(s + i * 5), v = Mathf.Clamp01(a / (0.6f + 0.2f * EfNoise(s + i))); if (v < 1f) EfPuff(c + V2.FromAngle(g) * (r * 0.66f * (0.25f + 0.8f * KnUp(v))), 4f + 15f * v, 6f + 12f * v, (i % 2 == 0 ? LsMist : LsStone).WithAlpha(0.26f * (1f - v))); }
            EfEnd();
        }
        /// Under everyone: a splash of blood lying there, its lobes and a shine, drying away.
        public void LsPool(Vector3 px, float r, float t, float life)
        {
            float a = LkAge(t); if (a < 0f || a > life + 0.4f) return; V2 c = Lk2(LkAt(px)); int s = (int)(t * 811f); float grow = KnUp(a / 0.16f), dry = Mathf.Clamp01(1f - (a - life) / 0.4f);
            for (int pass = 0; pass < 2; pass++) { Rgba col = (pass == 0 ? new Rgba(0.12f, 0.005f, 0.02f) : new Rgba(0.42f, 0.02f, 0.06f)).WithAlpha((pass == 0 ? 0.9f : 0.95f) * dry); float k = pass == 0 ? 1f : 0.88f; Circle(c, r * 0.56f * k * grow, col, 30); for (int i = 0; i < 13; i++) { float g = i * MathX.Tau / 13f + 0.3f * EfNoise(s + i), far = r * (0.52f + 0.4f * Mathf.Abs(EfNoise(s + i * 3))) * grow, w = r * (0.15f + 0.09f * EfNoise(s + i * 5)) * k; V2 d = V2.FromAngle(g); Line(c, c + d * far, w * 1.5f, col); Circle(c + d * far, w, col, 12); if (i % 2 == 0) Circle(c + d * (far * 1.28f), w * 0.4f, col, 8); } }
            Circle(c + new V2(-r * 0.16f, -r * 0.14f), r * 0.2f * grow, new Rgba(0.75f, 0.1f, 0.15f, 0.55f * dry), 18);
        }
        /// Thorns of set blood driven up out of the floor, one after another, leaning out; then they crumble.
        public void LsThorns(Vector3[] at, Vector3 mid, float high, float t, float life, float each, bool outward, bool glow)
        {
            for (int i = 0; i < at.Length; i++)
            {
                float a = LkAge(t + each * i); if (a < 0f || a > life + 0.2f) continue; float up = KnUp(a / 0.07f), gone = Mathf.Clamp01((a - life) / 0.2f), h = high * (0.72f + 0.34f * EfNoise(i * 7 + (int)(t * 99f))) * up * (1f - gone); V2 c = Lk2(LkAt(at[i])); if (h < 2f) continue;
                Vector3 d = at[i] - mid; d.z = 0f; d = outward ? d.normalized * 0.42f : new Vector3(0.24f, 0.22f * EfNoise(i * 5), 0f); EfBegin(c, 10f);
                if (glow) { EfPuff(c, h * 0.35f, h * 0.35f, LsGlow.WithAlpha(0.3f * (1f - gone) * (a < 0.15f ? 1f : 0.45f))); EfEnd(); continue; }
                for (int k = -1; k <= 1; k++) { float s = k == 0 ? 1f : 0.56f; V2 f = c + new V2(-d.y, d.x + (outward ? 0f : 0.3f)) * (k * 11f); EfCrystal(new Vector3(f.X, f.Y, -2f), new Vector3(f.X + d.x * h * s + k * 3f, f.Y + d.y * h * s, h * s), (5.6f * s + 0.5f) * (1f - 0.5f * gone), LsDeep, k == 0 ? LsWet : LsWet.Mix(LsDeep, 0.3f), 0.3f, 0.85f, 0.95f); }
                if (a < 0.4f) for (int k = 0; k < 4; k++) { float g = k * 1.57f + i; LsDrop(new Vector3(c.X, c.Y, 4f), new Vector3(Mathf.Cos(g) * 50f, Mathf.Sin(g) * 50f, 120f + 30f * EfNoise(i + k * 3)), a, 2.3f, 1f - a / 0.4f); }
                EfEnd();
            }
        }
        /// A cut left hanging in the air: a blade of blood from a to b, bowed by `bow`, closing as it fades.
        public void LsCut(Vector3 a, Vector3 b, Vector3 bow, float wide, float t, float life, bool glow)
        {
            float age = LkAge(t); if (age < 0f || age > life) return; float u = age / life, grow = Mathf.Clamp01(age / 0.035f), thin = Mathf.Pow(1f - u, 1.3f); V2 c = Lk2(LkAt((a + b) * 0.5f)); EfBegin(c, 30f); Vector3 was = Vector3.zero; const int n = 18;
            for (int i = 0; i <= n; i++) { float f = i / (float)n; if (f > grow) break; Vector3 q = Vector3.Lerp(a, b, f) + bow * Mathf.Sin(MathX.Pi * f); q.z = Mathf.Max(2f, q.z); q = LkAt(q); float w = wide * Mathf.Sin(MathX.Pi * Mathf.Clamp(f, 0.03f, 0.97f)) * thin; if (i > 0) { if (glow) EfBar(was, q, w * 2.4f, w * 2.4f, LsGlow.WithAlpha(0.3f * thin), LsGlow.WithAlpha(0.3f * thin)); else { EfBar(was, q, w * 1.5f, w * 1.5f, LsDeep.WithAlpha(0.9f * thin), LsDeep.WithAlpha(0.9f * thin)); EfBar(was, q, w, w, LsWet.WithAlpha(thin), LsWet.WithAlpha(thin)); EfBar(was, q, w * 0.34f, w * 0.34f, LsHot.WithAlpha(thin), LsHot.WithAlpha(thin)); } } was = q; }
            EfEnd();
        }
        public void LsDust(Vector3 px, float t, int i)
        {
            float a = LkAge(t); if (a < 0f || a > 0.5f) return; float v = a / 0.5f; V2 c = Lk2(LkAt(px)); EfBegin(c, 4f); EfPuff(c, 4f + 12f * v, 6f + 10f * v, LsStone.WithAlpha(0.3f * (1f - v))); for (int k = 0; k < 4; k++) { float g = i * 1.7f + k * 1.6f; LsDrop(new Vector3(c.X, c.Y, 3f), new Vector3(Mathf.Cos(g) * 55f, Mathf.Sin(g) * 55f, 80f + 30f * EfNoise(i + k * 7)), a, 2.2f, 1f - v); } EfEnd();
        }
        /// Under everyone: the floor split along the lash, blood standing in the crack.
        public void LsRift(Vector3 a, Vector3 b, float t)
        {
            float age = LkAge(t); if (age < 0f || age > 1.2f) return; V2 p = Lk2(LkAt(a)), q = Lk2(LkAt(b)), d = (q - p).Normalized(), n = new V2(-d.Y, d.X), was = p; float cool = Mathf.Clamp01(1f - (age - 0.75f) / 0.45f), grow = Mathf.Clamp01(age / 0.07f); int s = (int)(t * 313f); const int N = 15;
            for (int i = 1; i <= N && i <= N * grow + 0.01f; i++) { V2 at = p + (q - p) * (i / (float)N) + n * (i == N ? 0f : 6f * EfNoise(s + i * 7)); float w = 15f * (1f - 0.7f * i / N); Line(was, at, w + 7f, new Rgba(0.1f, 0.005f, 0.02f, 0.85f * cool)); Line(was, at, w, new Rgba(0.5f, 0.02f, 0.07f, cool)); Line(was, at, w * 0.3f, LsPink.WithAlpha(0.8f * cool * Mathf.Clamp01(1f - age / 0.6f))); if (i % 2 == 0) { V2 e = at + (n * (i % 4 == 0 ? 1f : -1f) + d * 0.6f) * (20f + 6f * EfNoise(s + i)); Line(at, e, 4f, new Rgba(0.1f, 0.005f, 0.02f, 0.85f * cool)); Line(at, e, 1.8f, new Rgba(0.6f, 0.03f, 0.08f, cool)); } was = at; }
        }

    }
}
