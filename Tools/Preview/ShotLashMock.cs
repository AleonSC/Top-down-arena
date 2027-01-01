using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// LASHCLIP=<id>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d; lashmock.sh runs it, 1 player): the Blood Lash's rework acted out by the real figure, whip and enemies in the real arena
// (LashMocks below): a move by itself, or a list of them (`chain`, `a-<alt>`, `show-<alt>`); `today` and `today-alt` are the ones in the game, played by the game.
// A mockup: nothing else is played by the game's rules; Docs/BloodLashRework.md says what each move is. It borrows the Lightbringer mockup's stage (ShotLightMock.cs: LightMock).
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
    int from = q.Length > 2 ? int.Parse(q[2]) : today ? 0 : Mathf.RoundToInt(m.Real(LashMocks.From) * 60f), len = q.Length > 3 ? int.Parse(q[3]) : today ? (alt ? 220 : 130) : Mathf.RoundToInt(m.Real(LashMocks.To) * 60f), n = 0;
    var steps = new List<string>(); var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(1275f, 5f, 0f); set("aimLine", false);
    var rattle = typeof(ArenaApp).GetMethod("Rattle", f2); float was = -1f;
    ArenaApp.LkHome = home; ArenaApp.LkNow = today ? null : m; if (today) ArenaApp.LkLifts.Clear(); else ArenaApp.LsStart();
    for (int i = -30; i < len; i++) {
      float real = Mathf.Max(0f, i / 60f), t = m.Script(real); ArenaApp.LkT = t; ArenaApp.LkReal = real; Vector3 eye = today ? Vector3.zero : LashMocks.Eye(t);
      g.State = MatchState.Fighting; me.Hp = me.MaxHp; me.InvulnT = 9f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear();
      foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
      if (today) {
        int at = i; HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(240f, 0f), Fire = !alt ? at >= 8 && at < 118 : at >= 4 && at < 50, WeaponAction = alt && at >= 62 && at < 190 };
        for (int k = 0; k < foes.Count; k++) { var e = foes[k]; e.FireT = 99f; e.Hp = e.MaxHp; }
        Step(host); me.InvulnT = 0f; me.Flash = 0f; me.Aim = 0f; far.Pos = far.Disp = new V2(1500f, 80f); far.FireT = 99f; foreach (var e in foes) e.Disp = e.Pos; me.Pos = me.Disp = home;
      } else {
        me.FireCd = 1f; g.Bullets.Clear(); g.Effects.Clear(); g.Zones.Clear();
        HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(240f, 0f) };
        me.Pos = me.Disp = home + LightMocks.XY(m.Base(t));
        foreach (var e in foes) e.Pos = e.Disp = new V2(1500f, 860f);  // (out of its way while the game plays its frame)
        if (i > 0) { foreach (var v in m.Hits) if (m.Real(v.T) > was && m.Real(v.T) <= real && v.Shake > 0f) rattle.Invoke(app, new object[] { v.Shake, 0.22f }); was = real; }
        Step(host); me.InvulnT = 0f; me.Flash = 0f; me.Aim = 0f; far.Pos = far.Disp = new V2(1500f, 80f); far.FireT = 99f;
        me.Pos = me.Disp = home + LightMocks.XY(m.Base(t)); g.Bullets.Clear(); g.Effects.Clear(); g.Zones.Clear(); me.Chains.Clear(); me.ChainLinks.Clear(); me.ChainT.Clear(); me.LeashOn = false;
        for (int k = 0; k < foes.Count; k++) {
          var e = foes[k]; var f = m.Foes[k]; var at = f.At(t); e.Pos = e.Disp = home + LightMocks.XY(at); e.Hp = e.MaxHp; e.FireT = 99f; e.FrozenT = e.FrostChillT = e.IceT = e.SlowT = 0f; e.StunT = LashMocks.Stunned(k, t) ? 0.2f : 0f; e.Flash = 0f;
          ArenaApp.LkLifts[e.Id] = at.z; e.AirFrom = 0f; e.AirMax = 0.6f; e.AirT = at.z > 3f ? 0.3f : 0f;
          foreach (float b in f.Struck) if (t >= b && real - m.Real(b) < 0.09f) e.Flash = 0.1f;
          int links = LashMocks.Links(k, t); if (links > 0) { me.Chains.Add(e.Id); me.ChainLinks.Add((byte)links); me.ChainT.Add(3f); }
        }
      }
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); set("camZoom", zoom); set("camFocus", home + look + LightMocks.XY(eye) - new V2(lean.X, -lean.Y)); set("trauma", 0f);
      if (i >= from && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(var_("LKLABEL", "0") == "1" ? t.ToString("0.00") : today ? (alt ? "IN THE GAME  Alt: Martyr's Leash" : "IN THE GAME  Fire, held") : LashMocks.Say(t)); }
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
            // ---- The chain: every lash that lands hooks them; Reap spends it ----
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
            { "reap", new Move { Name = "Reap", Len = 1.24f, Do = t => {
                    Func<float, Vector3> mid = x => Crowd(x) + V(0f, 0f, 26f); hooks.Add(new Hook { T0 = t + 0.13f, T1 = t + 0.5f, In = 0.06f, At = mid, Turns = x => 1.2f, R = x => 20f }); taut.Add(new Vector2(t + 0.17f, t + 0.56f)); Shake(t + 0.2f, 5f, 0.05f);
                    for (int i = 0; i < 6; i++) { float g = (-75f + 30f * i) * Mathf.Deg2Rad; int k = new[] { 5, 0, 3, 1, 4, 2 }[i]; Carry(k, t + 0.34f, t + 0.55f, V(Mathf.Cos(g) * (i % 2 == 0 ? 44f : 58f), Mathf.Sin(g) * (i % 2 == 0 ? 44f : 58f)), 30f); Spill(t + 0.34f, k, -1f, 0.8f); }
                    float at = t + 0.64f; spent.Add(at); Ring(at, () => Later(at), 128f); Ring(at + 0.07f, () => Later(at), 84f); Pool(at, () => Later(at), 74f); Thorns(at, Enumerable.Range(0, 14).Select(i => Later(at) + V(Mathf.Cos(i * 0.449f) * 74f, Mathf.Sin(i * 0.449f) * 74f)).ToArray(), 46f, 0.3f, 0f, true);
                    Shake(at, 15f, 0.12f); for (int k = 0; k < 6; k++) { int j = k; float s = at + 0.003f * k; Spill(s, k, 0f, 1.5f); Home(k, s, 26f, 0.42f, 0.35f); Siphon(s + 0.06f, k); } },
                Body = "y .28 0,.4 80,.5 188,.58 300,.65 360,1.24 360|h .09 -7 12 46,.14 26 4 30,.28 27 4 28,.36 15 8 40,.5 2 10 26,.58 20 6 26,.64 13 22 42,.84 14 22 42,1.04 12 16 28,1.24 11 12 21|l .09 4 -12 42,.14 25 -4 29,.28 26 -4 27,.36 15 -4 38,.5 4 -6 24,.58 20 -6 26,.64 13 -22 42,.84 14 -22 42,1.04 10 -15 28,1.24 9 -12 23"
                     + "|b .09 170 40,.14 0 0,.28 0 0,.36 0 30,.5 160 20,.64 62 34,.84 50 10,1.24 30 -20|n .09 -16,.14 28,.28 34,.4 0,.5 34,.58 20,.64 -18,.84 -16,1.24 8|c .09 1,.14 7,.28 10,.5 13,.58 9,.64 0,.84 1,1.24 3|w .09 0,.64 0,.9 0,1.24 14|u .56 0,.61 6,.66 0"
                     + "|R .1 -11 9 0,.3 -13 10 0,.4 4 11 4,.5 10 10 0,.64 -4 11 0,1.0 -4 11 0,1.24 -6 8 0|L .1 15 -7 0,.34 14 -7 0,.5 -10 -9 0,.58 2 -9 4,.64 5 -11 0,1.0 5 -11 0,1.24 7 -7 0|g .5 0,.62 1,.66 0|E .1 0,.13 1,.5 1,.7 1,.8 0",
                Whip = "h .09 150 .05 .1,.14 190 .03 0,.5 190 .03 0,.64 170 .06 0,.84 130 .06 .5,1.24 105 .05 1|e .05 0,.58 0,.61 1,.72 1,.8 0|p .09 1.3,.6 1.3,1.24 1|r .14 0,.2 1,.5 1,.6 0" } },

            // ---- Spare steps ----
            { "spine", new Move { Name = "Spine Splitter", Len = 1.04f, Do = t => {
                    float at = t + 0.415f; var pts = Enumerable.Range(0, 17).Select(i => Later(at) + V(44f + 11.5f * i, (i % 2 == 0 ? 6f : -6f) + 3f * ArenaApp.LsNoise(i * 7))).ToArray(); Shake(at, 11f, 0.09f); Crack(at, 1.3f, new Vector3(226f, 0f, 10f)); Rift(at, 40f, 236f); Thorns(at + 0.02f, pts, 58f, 0.4f, 0.011f, false); Ring(at, () => Later(at) + V(30f, 0f), 50f);
                    foreach (int k in Ordered(at)) { var p = m.Foes[k].At(at); if (Mathf.Abs(p.y) > 46f) continue; float s = at + 0.03f + 0.001f * (p.x - 60f); Strike(k, s, 0.9f, 0.01f, 3f); Blow(k, s, V(10f, Mathf.Sign(p.y + 0.1f) * 14f), 46f, 0.46f, 0.5f); links.Add(V(k, s, 2f)); } },
                Body = "h .12 8 9 18,.2 2 7 46,.27 -6 3 57,.31 8 2 54,.36 25 2 20,.66 24 2 18,.84 14 10 24,1.04 11 12 21|b .12 30 -20,.2 20 60,.27 0 142,.31 0 92,.36 0 -8,.66 0 -8,.84 30 -10,1.04 30 -20|l .12 9 -8 18,.2 3 -2 42,.27 -6 -1 53,.31 8 -1 50,.36 23 -2 16,.66 22 -2 14,.84 12 -12 22,1.04 9 -12 23"
                     + "|u .12 0,.2 20,.28 26,.36 0|n .12 28,.2 0,.28 -28,.36 48,.66 42,1.04 8|c .12 12,.2 1,.3 -1,.36 14,.66 12,1.04 3|w .12 10,.28 0,.66 0,1.04 14|p .28 -12,.36 12,.6 5,.8 0|R .12 -7 8 0,.24 -8 8 9,.36 -12 9 0,.7 -12 9 0,1.04 -6 8 0|L .12 7 -8 0,.24 2 -7 12,.36 15 -9 0,.76 15 -9 0,1.04 7 -7 0|E .28 0,.31 1,.38 1,.44 0",
                Whip = "h .12 110 .05 .6,.2 170 .06 .1,.3 236 .03 0,.66 236 .03 0,.84 150 .06 .6,1.04 105 .05 1|e .26 0,.29 1,.38 1,.46 0|p .2 1.4,.66 1.4,1.04 1|r .28 0,.34 1,.5 0" } },
            { "impaler", new Move { Name = "Impaler", Len = 1.0f, Do = t => {
                    float a = t + 0.17f, b = t + 0.36f; foreach (int k in Ordered(a)) { var p = m.Foes[k].At(a); if (Mathf.Abs(p.y) > 24f) continue; float s = a + 0.0003f * p.x; Strike(k, s, 1.1f, 0.03f, 5f); m.Foes[k].Struck.Add(b); links.Add(V(k, s, 1f)); stun.Add(V(k, s, t + 0.9f)); Spill(s + 0.01f, k, 1f, 1.1f); }
                    Crack(a + 0.03f, 1f, new Vector3(232f, 0f, 30f)); Barbs(b, t + 0.58f, 56f, 226f); Shake(b, 9f, 0.07f); for (int k = 0; k < 6; k++) { var p = m.Foes[k].At(b); if (Mathf.Abs(p.y) > 54f) continue; Strike(k, b + 0.002f * k, 0.9f, 0f, 0f); links.Add(V(k, b, 1f)); }
                    foreach (int k in Ordered(a)) { var p = m.Foes[k].At(a); if (Mathf.Abs(p.y) > 24f) continue; Blow(k, t + 0.6f, V(-44f, 0f), 14f, 0.26f, 0.3f); Spill(t + 0.6f, k, -1f, 1.2f); } },
                Body = "h .11 -11 14 30,.17 27 3 30,.33 26 3 30,.37 27 2 30,.54 27 3 30,.62 4 14 30,.78 6 15 26,1.0 11 12 21|b .11 2 0,.17 0 0,.54 0 0,.62 20 6,1.0 30 -20|l .11 16 -8 30,.17 -8 -15 26,.33 6 -4 30,.37 20 0 30,.54 20 0 30,.62 2 6 30,.78 4 -10 26,1.0 9 -12 23"
                     + "|w .11 50,.17 -34,.34 -28,.54 -24,.62 36,.8 26,1.0 14|n .11 4,.17 34,.54 30,.62 -16,.8 -4,1.0 8|c .11 7,.17 11,.54 10,.62 6,1.0 3|s .11 6,.17 0|R .11 -9 9 0,.17 -16 9 0,.56 -16 9 0,.7 -11 9 0,1.0 -6 8 0|L .11 3 -7 4,.17 19 -7 0,.6 18 -7 0,.8 12 -7 0,1.0 7 -7 0|g .2 0,.33 1,.37 0",
                Whip = "h .08 60 .01 0,.11 42 0 0,.17 230 0 0,.54 230 0 0,.64 130 .06 .3,1.0 105 .05 1|e .1 0,.13 1,.2 1,.24 0|p .08 1.5,.11 1.9,.54 1.9,.66 1.2,1.0 1|r .11 1,.2 .4,.34 1,.5 0" } },
            { "viper", new Move { Name = "Viper", Len = 0.98f, Do = t => {
                    int[] who = { 2, 1, 0, 3, 4, 5 }; float a = t + 0.14f, gap = 0.085f; Func<float, Vector3> at = x => { float u = Mathf.Clamp((x - a) / gap, 0f, who.Length - 1.001f); int i = (int)u; float e = S(u - i, 0.15f, 1f); return Vector3.Lerp(Foe(who[i], x, 26f), Foe(who[i + 1 < who.Length ? i + 1 : i], x, 26f), e) + V(-46f * Mathf.Sin(MathX.Pi * e), 0f, 22f * Mathf.Sin(MathX.Pi * e)); };
                    hooks.Add(new Hook { T0 = a - 0.05f, T1 = a + gap * (who.Length - 1) + 0.03f, In = 0.05f, Out = 0.1f, At = at, Bow = x => 62f * Mathf.Sin((x - a) / gap * MathX.Pi) }); for (int i = 0; i < who.Length; i++) { float s = a + gap * i + (i == 0 ? 0f : 0.0001f); int k = who[i]; Strike(k, s, 0.9f, 0.014f, 3.5f); CrackAt(s, () => Foe(k, s, 28f), 0.8f); Blow(k, s, V(12f, 0f), 9f, 0.24f, 0.3f); links.Add(V(k, s, 1f)); } },
                Body = "h .09 -5 16 34,.14 25 9 29,.2 20 11 33,.225 26 5 29,.28 20 7 34,.31 27 1 29,.37 20 3 34,.395 27 2 29,.45 20 6 34,.48 27 6 29,.53 20 2 34,.565 28 -3 29,.72 20 2 30,.98 11 12 21|b .09 120 30,.14 20 0,.2 30 24,.225 4 0,.28 10 24,.31 -16 0,.37 -10 24,.395 -4 0,.45 0 24,.48 12 0,.53 0 24,.565 -24 0,.72 0 -10,.98 30 -20"
                     + "|l .09 14 -10 28,.14 -5 -16 24,.565 -7 -17 25,.72 0 -16 23,.98 9 -12 23|w .09 42,.14 -10,.2 2,.225 -14,.28 -2,.31 -20,.37 -6,.395 -18,.45 -2,.48 -14,.53 -6,.565 -30,.74 -14,.98 14|n .09 -6,.14 24,.2 16,.225 26,.28 18,.31 28,.37 18,.395 28,.45 18,.48 28,.53 18,.565 34,.74 18,.98 8|c .09 4,.14 7,.565 10,.74 6,.98 3"
                     + "|R .1 -10 9 0,.7 -10 9 0,.98 -6 8 0|L .1 14 -7 0,.7 15 -7 0,.98 7 -7 0", Whip = "h .09 150 .05 .2,.14 180 .04 0,.58 180 .04 0,.74 140 .06 .6,.98 105 .05 1|e .1 0,.13 1,.58 1,.66 0|p .09 1.15,.98 1|r .12 0,.14 1,.56 1,.66 0" } },

            // ---- The Alts, each by itself: strong, and back to the guard after ----
            { "hangman", new Move { Name = "Hangman", Alt = true, Len = 1.86f, Do = t => {
                    const int k = 1; float grab = t + 0.2f, up = t + 0.36f, back = t + 0.64f, up2 = t + 0.78f, slam = t + 1.06f; var p = Foe(k, grab, 0f); Func<float, Vector3> over = g => V(Mathf.Cos(g) * 128f, 8f * Mathf.Cos(g), Mathf.Max(0f, Mathf.Sin(g) * 118f));
                    hooks.Add(new Hook { T0 = t + 0.13f, T1 = t + 1.18f, In = 0.07f, At = x => Foe(k, x, 31f), Turns = x => 2.2f * S(x, t + 0.15f, grab + 0.03f), R = x => 11f }); Strike(k, grab, 1f, 0.05f, 5f); CrackAt(grab, () => Foe(k, grab, 30f), 1f); pans.Add(new Vector4(t + 0.3f, t + 0.66f, -58f, -14f)); pans.Add(new Vector4(t + 0.74f, t + 1.06f, 58f, 14f));
                    Path(k, up, back, x => { float u = (x - up) / (back - up); u = u * u * (1.6f - 0.6f * u); return Vector3.Lerp(p, over(0f), S(u, 0f, 0.2f)) * 0f + over(MathX.Pi * u); }); Path(k, up2, slam, x => { float u = (x - up2) / (slam - up2); u = u * u * (1.7f - 0.7f * u); return over(MathX.Pi * (1f - u)) + V(10f * u, 0f); });
                    Shake(back, 12f, 0.07f); Spill(back, k, -1f, 1.6f); Ring(back, () => V(-128f, -8f) + Later(back), 80f); Pool(back, () => V(-128f, -8f) + Later(back), 50f); stun.Add(V(k, grab, t + 1.9f)); m.Foes[k].Struck.Add(back);
                    Func<Vector3> c = () => Later(slam) + V(138f, 8f); Shake(slam, 20f, 0.16f); Ring(slam, c, 150f); Ring(slam + 0.06f, c, 100f); Pool(slam, c, 92f); Geyser(slam, c, 60f); Thorns(slam + 0.01f, Enumerable.Range(0, 16).Select(i => c() + V(Mathf.Cos(i * 0.393f) * (i % 2 == 0 ? 66f : 82f), Mathf.Sin(i * 0.393f) * (i % 2 == 0 ? 66f : 82f))).ToArray(), 54f, 0.45f, 0f, true);
                    m.Foes[k].Struck.Add(slam); Spill(slam, k, 0f, 2.2f); Throw(slam, c, 130f, 46f, 52f, 0.7f, k); Home(k, t + 1.62f, 0f, 0.3f, 0f); },
                Body = "y .34 0,.5 86,.64 180,.76 180,.92 266,1.06 360,1.86 360|h .09 -6 15 36,.15 27 2 32,.28 26 2 30,.34 27 2 24,.48 3 4 57,.55 8 3 54,.64 25 2 15,.76 24 2 16,.9 2 3 58,.97 8 2 56,1.06 26 1 14,1.36 25 1 14,1.6 14 10 24,1.86 11 12 21"
                     + "|l .09 14 -10 30,.15 -4 -15 26,.26 24 -3 26,.34 24 -3 20,.48 2 -3 52,.55 6 -3 50,.64 22 -4 12,.76 21 -4 13,.9 0 -3 53,.97 6 -3 52,1.06 23 -4 11,1.36 22 -4 12,1.6 11 -12 22,1.86 9 -12 23|b .09 120 30,.15 0 0,1.36 0 -10,1.86 30 -20"
                     + "|n .09 -8,.15 28,.28 34,.34 40,.48 -20,.64 48,.76 44,.9 -26,1.06 54,1.36 46,1.86 8|c .09 4,.15 8,.34 13,.48 0,.64 13,.76 13,.9 -1,1.06 16,1.36 14,1.86 3|w .09 40,.15 -24,.3 0,1.4 0,1.86 14|u .4 0,.5 4,.6 0,.82 0,.93 12,1.06 0"
                     + "|R .1 -10 9 0,.34 -12 9 0,.48 0 12 4,.62 -12 9 0,.78 -12 9 0,.92 -4 9 10,1.06 -14 10 0,1.5 -14 10 0,1.86 -6 8 0|L .1 16 -7 0,.36 15 -7 0,.5 4 -10 0,.64 13 -8 0,.78 13 -8 0,.92 6 -8 12,1.06 16 -9 0,1.5 16 -9 0,1.86 7 -7 0|E .3 0,.36 1,.64 1,.68 0,.8 0,.84 1,1.06 1,1.12 0",
                Whip = "h .09 150 .05 .2,.15 180 .04 0,1.18 180 .04 0,1.4 140 .06 .7,1.86 105 .05 1|e .1 0,.13 1,.24 1,.3 0,.38 0,.42 .8,.64 .8,.7 0,.82 0,.86 1,1.06 1,1.14 0|p .09 1.2,.2 1.7,1.1 1.7,1.86 1|r .14 1,.24 .2,.5 .4,1.06 1,1.3 0" } },
            { "cyclone", new Move { Name = "Red Cyclone", Alt = true, Len = 1.98f, Do = t => {
                    float a = t + 0.2f, b = t + 1.14f, slam = t + 1.39f; Whirl(a, b, slam, 1.9f); Twister(a, slam, 150f); Scrape(a, t + 0.5f); for (int i = 0; i < 4; i++) { float s = a + 0.1f + 0.22f * i; Crack(s, 0.7f); Shake(s, 4f); }
                    Shake(slam, 19f, 0.15f); Ring(slam, () => Later(slam), 182f); Ring(slam + 0.07f, () => Later(slam), 140f); Pool(slam, () => Later(slam) + V(96f, 0f), 104f); Thorns(slam + 0.02f, Enumerable.Range(0, 22).Select(i => Later(slam) + V(Mathf.Cos(i * 0.2856f) * (i % 2 == 0 ? 150f : 134f), Mathf.Sin(i * 0.2856f) * (i % 2 == 0 ? 150f : 134f))).ToArray(), 40f, 0.4f, 0f, true); },
                Body = "h .1 -6 15 30,.2 6 10 54,.28 11 2 57,.36 6 -5 57,.44 1 2 57,.52 7 8 57,.6 11 2 57,.68 6 -5 57,.76 1 2 57,.84 7 8 57,.92 11 2 57,1.0 6 -5 57,1.08 0 3 58,1.24 -6 3 58,1.34 24 2 15,1.62 23 2 15,1.8 13 10 22,1.98 11 12 21"
                     + "|b .1 150 0,.2 90 14,.36 -90 12,.52 -290 12,.68 -500 12,.84 -720 12,1.0 -950 14,1.14 -1130 30,1.24 -1100 110,1.34 -1080 -10,1.62 -1080 -10,1.98 -1050 -20|l .1 12 -10 30,.24 14 -19 34,1.06 14 -19 34,1.22 -2 -4 54,1.34 22 -4 12,1.62 21 -4 12,1.98 9 -12 23"
                     + "|w .1 40,.24 -10,.4 10,.56 -8,.72 10,.88 -8,1.04 8,1.2 0,1.62 0,1.98 14|s .2 8,.36 -8,.52 8,.68 -8,.84 8,1.0 -8,1.14 0|n .1 6,.24 -6,1.06 -10,1.24 -28,1.34 50,1.62 42,1.98 8|c .1 8,.24 4,1.04 5,1.14 9,1.22 0,1.34 16,1.62 13,1.98 3|u 1.1 0,1.2 16,1.26 18,1.34 0"
                     + "|R .14 -9 11 0,1.1 -9 11 0,1.22 -6 8 9,1.34 -14 10 0,1.66 -14 10 0,1.98 -6 8 0|L .14 9 -10 0,1.1 9 -10 0,1.22 4 -8 12,1.34 15 -9 0,1.66 15 -9 0,1.98 7 -7 0|g .3 0,.6 .8,1.2 1,1.34 0",
                Whip = "h .1 120 .05 .3,.24 150 .06 0,.6 176 .07 0,1.1 196 .07 0,1.26 200 .05 0,1.36 190 .03 0,1.62 180 .03 .2,1.98 105 .05 1|e .18 0,.24 1,1.38 1,1.46 0|p .1 1.2,.4 1.4,1.4 1.5,1.98 1|r .2 0,1.0 .5,1.3 1,1.5 0" } },
            { "serpent", new Move { Name = "Blood Serpent", Alt = true, Len = 2.14f, Do = t => {
                    float stab = t + 0.3f, rise = t + 0.54f, bite = t + 1.17f; hooks.Add(new Hook { T0 = stab - 0.04f, T1 = t + 1.5f, In = 0.05f, Out = 0.16f, At = x => Later(x) + V(40f, 4f, 1f) }); pans.Add(new Vector4(t + 0.34f, t + 0.66f, 14f, -40f)); pans.Add(new Vector4(t + 1.1f, t + 1.6f, -14f, 40f)); Shake(stab, 7f, 0.04f); Ring(stab, () => Later(stab) + V(40f, 4f), 38f); Pool(stab, () => Later(stab) + V(40f, 4f), 22f, 1.5f); Burrow(stab + 0.02f, rise, V(40f, 4f), V(128f, 6f));
                    Func<Vector3> c = () => Later(rise) + V(128f, 6f); Pool(rise - 0.08f, c, 62f, 1.5f); Shake(rise, 13f, 0.08f); Geyser(rise, c, 54f); Ring(rise, c, 104f); Throw(rise, c, 92f, 26f, 58f, 0.62f, -1);
                    Snake(rise, bite, t + 1.66f); Func<Vector3> d = () => Later(bite) + V(168f, -6f); Shake(bite, 19f, 0.15f); Ring(bite, d, 150f); Ring(bite + 0.06f, d, 98f); Geyser(bite, d, 74f); Pool(bite, d, 86f); Throw(bite, d, 130f, 40f, 40f, 0.6f, -1); },
                Body = "h .1 4 12 22,.2 -2 5 55,.25 -4 3 57,.3 21 2 14,.46 21 2 12,.6 20 8 30,.78 8 12 52,.98 2 10 56,1.08 6 8 56,1.17 24 6 20,1.42 23 6 18,1.52 4 12 40,1.78 8 14 28,2.14 11 12 21|l .1 8 -10 22,.2 -2 -3 52,.25 -4 -2 54,.3 19 -3 10,.46 18 -4 10,.6 18 -12 32,.78 14 -18 48,.98 10 -20 52,1.17 22 -10 22,1.42 20 -10 20,1.52 8 -16 40,2.14 9 -12 23"
                     + "|b .1 40 0,.2 0 100,.25 0 130,.3 0 -72,.5 0 -60,.8 20 -30,1.4 0 -50,1.56 60 30,2.14 30 -20|n .1 20,.22 -24,.3 46,.48 44,.62 14,.8 -14,1.04 -22,1.17 40,1.42 34,1.54 -10,2.14 8|c .1 9,.22 0,.3 15,.5 14,.64 6,.8 1,1.04 0,1.17 12,1.42 10,1.54 3,2.14 3|w .1 10,.3 0,1.5 0,1.7 20,2.14 14|u .14 0,.24 9,.3 0"
                     + "|R .12 -8 8 0,.24 -6 8 6,.3 -12 9 0,1.5 -12 9 0,2.14 -6 8 0|L .12 8 -7 0,.24 5 -7 7,.3 13 -9 0,1.5 13 -9 0,2.14 7 -7 0|g .1 0,.22 1,.3 0,.5 .3,1.04 1,1.17 0|E .22 0,.25 1,.32 1,.38 0,1.06 0,1.1 1,1.2 1,1.28 0",
                Whip = "h .1 90 .05 .8,.22 80 .06 .2,.3 60 .02 0,1.5 60 .02 0,1.7 140 .07 .3,2.14 105 .05 1|e .2 0,.24 1,.32 1,.4 0|p .1 1.2,.3 1.8,1.5 1.8,2.14 1|r .3 1,1.2 1,1.5 0" } },
            { "thousand", new Move { Name = "Thousand Lashes", Alt = true, Len = 1.94f, Do = t => {
                    for (int i = 0; i < 10; i++) { float s = t + Flurry0 + FlurryGap * i; float side = i % 2 == 0 ? -1f : 1f; int a = new[] { 0, 2, 1, 5, 4, 3, 2, 0, 1, 4 }[i], b = new[] { 1, 4, 3, 0, 1, 5, 1, 3, 4, 5 }[i]; Crack(s, 0.75f); Slit(s, i); foreach (int k in new[] { a, b }) { Strike(k, s + 0.002f * (k + 1), 0.8f, k == a ? 0.006f : 0f, k == a ? 2.5f : 0f); Blow(k, s + 0.002f * (k + 1), V(4f, side * 7f), 6f, 0.2f, 0.2f); } }
                    float at = t + 1.41f; Shake(at, 18f, 0.15f); Crack(at, 2.2f, new Vector3(160f, 0f, 20f)); Cross(at, 1f, 1.5f); Cross(at + 0.012f, -1f, 1.5f); Func<Vector3> c = () => Later(at) + V(132f, 0f); Ring(at, c, 150f); Pool(at, c, 84f); for (int k = 0; k < 6; k++) { int j = k; Thorns(at + 0.03f + 0.012f * k, Enumerable.Range(0, 5).Select(i => Foe(j, at, 0f) + V(Mathf.Cos(i * 1.257f) * 11f, Mathf.Sin(i * 1.257f) * 11f)).ToArray(), 42f, 0.3f, 0f, false); } Throw(at, c, 130f, 40f, 44f, 0.6f, -1); },
                Body = null, Whip = null } },
            { "constrict", new Move { Name = "Constrictor", Alt = true, Len = 2.06f, Do = t => {
                    float cast = t + 0.16f, shut = t + 0.66f, rip = t + 1.36f; var o = V(132f, -4f); Func<float, float> press = x => { float s = 0f; foreach (float b in new[] { 0.82f, 1.0f, 1.18f }) s = Mathf.Max(s, Mathf.Exp(-Mathf.Pow((x - t - b) / 0.045f, 2f))); return s; };
                    hooks.Add(new Hook { T0 = cast - 0.04f, T1 = rip - 0.02f, In = 0.08f, Out = 0.1f, At = x => Later(x) + o + V(-6f * press(x), 0f, 13f), Turns = x => 2.6f * S(x, cast - 0.02f, t + 0.46f), R = x => Mathf.Lerp(92f, 40f, S(x, t + 0.44f, shut)) - 8f * press(x), Rise = 26f });
                    for (int k = 0; k < 6; k++) { float g = k * 1.047f + 0.4f, r = k == 1 ? 4f : 23f; Strike(k, t + 0.3f + 0.02f * k, 0.6f, 0f, 1f); Carry(k, t + 0.46f + 0.01f * k, shut, Later(shut) + o + V(Mathf.Cos(g) * r, Mathf.Sin(g) * r), 4f); stun.Add(V(k, t + 0.3f, rip + 0.5f)); }
                    Shake(shut, 8f, 0.05f); foreach (float b in new[] { 0.82f, 1.0f, 1.18f }) { Shake(t + b, 7f, 0.045f); Ring(t + b, () => Later(t) + o, 74f); for (int k = 0; k < 6; k++) { Strike(k, t + b + 0.002f * k, 0.9f, 0f, 0f); if (k % 2 == 0) Siphon(t + b + 0.02f, k); } }
                    Func<Vector3> c = () => Later(rip) + o; Shake(rip, 20f, 0.16f); Geyser(rip, c, 84f); Ring(rip, c, 156f); Ring(rip + 0.06f, c, 104f); Pool(rip, c, 92f); Shreds(rip, c); for (int k = 0; k < 6; k++) { Spill(rip + 0.003f * k, k, 0f, 1.6f); Home(k, rip + 0.003f * k, 56f, 0.6f, 0.3f); } },
                Body = "h .1 -7 16 32,.16 24 10 36,.24 26 -6 38,.34 24 6 40,.44 26 2 34,.56 10 8 30,.66 2 12 28,.76 12 8 30,.82 -3 13 25,.94 10 8 30,1.0 -4 13 24,1.12 10 8 30,1.18 -6 14 22,1.3 16 8 34,1.36 -8 20 44,1.56 -4 20 42,1.8 8 15 28,2.06 11 12 21"
                     + "|l .1 14 -10 30,.16 -4 -16 26,.44 24 -4 32,.56 24 2 31,.66 14 4 29,.76 24 2 31,.82 9 4 27,.94 22 2 31,1.0 8 4 26,1.12 22 2 31,1.18 6 5 24,1.3 20 0 32,1.36 10 -22 42,1.56 12 -21 40,1.8 9 -14 26,2.06 9 -12 23|b .1 130 20,.16 30 10,.24 -40 14,.34 30 10,.44 0 0,1.3 0 0,1.36 120 30,1.6 90 0,2.06 30 -20"
                     + "|w .1 44,.16 -6,.24 -30,.34 6,.44 -14,.66 20,.82 34,.94 8,1.0 36,1.12 8,1.18 42,1.3 -10,1.36 46,1.6 34,2.06 14|n .1 -4,.16 22,.34 18,.44 26,.66 -14,.76 2,.82 -26,.94 0,1.0 -28,1.12 0,1.18 -32,1.3 20,1.36 -22,1.6 -10,2.06 8|c .1 4,.16 6,.44 9,.66 10,.82 13,.94 9,1.0 13,1.12 9,1.18 14,1.3 9,1.36 4,1.6 3,2.06 3"
                     + "|R .1 -9 9 0,.5 -10 9 0,.66 -15 10 0,1.4 -16 10 0,1.8 -12 9 0,2.06 -6 8 0|L .1 14 -7 0,1.4 15 -8 0,1.8 12 -8 0,2.06 7 -7 0|E 1.3 0,1.34 1,1.46 1,1.54 0",
                Whip = "h .1 150 .05 .2,.16 190 .05 0,1.3 190 .05 0,1.4 190 .06 0,1.6 150 .08 .5,2.06 105 .05 1|e .17 0,.2 1,.46 1,.54 0,1.46 0,1.48 1,1.56 1,1.64 0|p .1 1.2,.4 1.6,1.36 1.7,1.5 1.2,2.06 1|r .16 1,.4 .2,.7 .2,1.18 1,1.36 1,1.6 0" } },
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
            { "chain", "flay undertow crossfang reap" }, { "a-hangman", "hangman" }, { "a-cyclone", "cyclone" }, { "a-serpent", "serpent" }, { "a-thousand", "thousand" }, { "a-constrict", "constrict" },
        };
        /// The chain builder's clips: a move cut out of the list it belongs in, or, for one that isn't in it, out of the moves before it. Every move starts and ends in the guard, so they join in any order.
        static readonly Dictionary<string, string> Cuts = new Dictionary<string, string> {
            { "c-flay", "chain:0" }, { "c-undertow", "chain:1" }, { "c-crossfang", "chain:2" }, { "c-reap", "chain:3" }, { "c-spine", "flay undertow spine:2" }, { "c-impaler", "flay undertow impaler:2" }, { "c-viper", "flay viper:1" },
        };
        public static float From, To;  // the part of the list a clip shows (s)

        static LightMock m; static List<Vector3> home, ends;  // where each enemy walks back to, and where it will be once every blow has run out
        static readonly Dictionary<int, int> walks = new Dictionary<int, int>(); static readonly List<Vector3> stun = new List<Vector3>(), links = new List<Vector3>(); static readonly List<Vector4> pans = new List<Vector4>();
        static readonly List<KeyValuePair<float, string>> said = new List<KeyValuePair<float, string>>(); static readonly List<Vector4> moved = new List<Vector4>();
        static readonly List<Hook> hooks = new List<Hook>(); static readonly List<Vector2> taut = new List<Vector2>(); static readonly List<float> spent = new List<float>();
        static readonly List<Action<ArenaApp, bool>> fx = new List<Action<ArenaApp, bool>>(); static readonly List<Action<ArenaApp>> floor = new List<Action<ArenaApp>>();
        internal static ArenaApp.KtClip Body, Whip; public const float U = 1.04f;  // (px a unit of the figure's)
        static Vector3 V(float x, float y, float z = 0f) => new Vector3(x, y, z);
        static float S(float t, float a, float b) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }
        public static bool Stunned(int k, float t) { foreach (var s in stun) if ((int)s.x == k && t >= s.y && t < s.z) return true; return false; }
        public static string Say(float t) { string s = ""; foreach (var k in said) if (t >= k.Key) s = k.Value; return s; }
        static bool chained;
        /// How many links an enemy has on it then: from every lash, until they're spent.
        public static int Links(int k, float t) { if (!chained) return 0; float since = -1f; foreach (float s in spent) if (t >= s) since = s; float n = 0f; foreach (var l in links) if ((int)l.x == k && l.y > since && l.y <= t) n += l.z; return Mathf.Min(4, (int)n); }
        public static bool Taut(float t) => taut.Any(x => t >= x.x && t < x.y);
        /// The camera keeps up with him, a little late.
        public static Vector3 Eye(float t) { Vector3 e = V(0f, 0f); for (int i = 0; i < 12; i++) e += m.Base(t - 0.02f * i); e = e / 12f; foreach (var p in pans) { float k = S(t, p.x, p.y); e.x += p.z * k; e.y += p.w * k; } return e; }

        public static LightMock Of(string id)
        {
            int only = -1; if (Cuts.TryGetValue(id, out var cut)) { id = cut.Split(':')[0]; only = int.Parse(cut.Split(':')[1]); }
            bool listed = Shows.TryGetValue(id, out var line), show = listed && only < 0; var ids = (listed ? line : id).Split(' '); if (Moves["thousand"].Body == null) Flail(Moves["thousand"]);
            m = new LightMock { Glow = t => 0f }; walks.Clear(); fx.Clear(); floor.Clear(); moved.Clear(); said.Clear(); stun.Clear(); links.Clear(); pans.Clear(); hooks.Clear(); taut.Clear(); spent.Clear(); snakeRise = snakeGone = -9f; chained = !Moves[ids[0]].Alt;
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
        static Vector3 Crowd(float t) { var c = V(0f, 0f); for (int k = 0; k < m.Foes.Count; k++) c += Foe(k, t, 0f) / m.Foes.Count; return c; }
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
        /// Thrown back to where it stood.
        static void Home(int k, float t, float up, float dur, float stunned) { Halt(k, t); Vector3 d = home[k] - ends[k]; m.Foes[k].Blows.Add(new LightMock.Blow { T = t, Dur = dur, Go = d, Up = up }); m.Foes[k].Struck.Add(t); ends[k] = home[k]; if (stunned > 0f) stun.Add(V(k, t, t + dur + stunned)); }
        /// Taken along a path of its own (px, z its height).
        static void Path(int k, float a, float b, Func<float, Vector3> at)
        {
            Halt(k, a); const int N = 30; for (int i = 1; i <= N; i++) { float t0 = Mathf.Lerp(a, b, (i - 1f) / N), t1 = Mathf.Lerp(a, b, i / (float)N); Vector3 q = at(t1), go = q - ends[k]; m.Foes[k].Blows.Add(new LightMock.Blow { T = t0, Dur = t1 - t0, Go = go }); ends[k] = q; }
        }
        /// Dragged to `to`, faster as it goes, `up` off the floor on the way.
        static void Carry(int k, float a, float b, Vector3 to, float up) { Halt(k, a); Vector3 p = m.Foes[k].At(a); ends[k] = p; stun.Add(V(k, a, b + 0.3f)); Path(k, a, b, x => { float u = (x - a) / (b - a), e = u * u * (2f - u); return Vector3.Lerp(p, to, e) + V(0f, 0f, up * Mathf.Sin(MathX.Pi * u)); }); }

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
        /// Red Cyclone: they're swept up, round him and off the floor, and brought down where they stood.
        static void Whirl(float a, float b, float slam, float turns)
        {
            for (int k = 0; k < m.Foes.Count; k++)
            {
                int j = k; float from = a + 0.06f + 0.03f * k; Vector3 p = m.Foes[k].At(from), c = Later(from), d = p - c; float r = d.magnitude, g = Mathf.Atan2(d.y, d.x), end = slam + 0.004f * k; Strike(k, from, 0.8f, 0.006f, 1.5f); stun.Add(V(k, from, slam + 0.7f));
                Path(k, from, end, x => { float u = (x - from) / (end - from), h = g - MathX.Tau * 2f * (u * u * (1.7f - 0.7f * u)), rr = Mathf.Lerp(r, 92f + 9f * j, S(u, 0f, 0.3f) * (1f - S(u, 0.78f, 1f))), z = (34f + 11f * (j % 3)) * S(u, 0f, 0.5f) * (1f - Mathf.Pow(S(u, 0.84f, 1f), 1.5f)) + 30f * Mathf.Exp(-Mathf.Pow((u - 0.84f) / 0.07f, 2f)); return c + V(Mathf.Cos(h) * rr, Mathf.Sin(h) * rr, z); });
                float mid = Mathf.Lerp(from, b, 0.55f); Strike(k, mid, 0.7f, 0f, 1f); Strike(k, end, 1.4f, 0f, 0f); Spill(end, k, 0f, 1.3f); ends[k] = home[k];
            }
        }

        // ---- The blood ----
        static void Crack(float t, float size, Vector3? at = null) { Vector3 p = at.HasValue ? Later(t) + at.Value : Tip(t); fx.Add((app, glow) => app.LsCrack(p, size, t, glow)); }
        static void CrackAt(float t, Func<Vector3> at, float size) { var p = at(); fx.Add((app, glow) => app.LsCrack(p, size, t, glow)); }
        static void Spill(float t, int k, float dir, float size) { var p = Foe(k, t, 24f); fx.Add((app, glow) => app.LsSpill(p, dir, size, t, glow)); }
        static void Ring(float t, Func<Vector3> c, float r) { var p = c(); fx.Add((app, glow) => app.LsRing(p, r, t, glow)); }
        static void Pool(float t, Func<Vector3> c, float r, float life = 1.1f) { var p = c(); floor.Add(app => app.LsPool(p, r, t, life)); }
        static void Geyser(float t, Func<Vector3> c, float r) { var p = c(); fx.Add((app, glow) => app.LsGeyser(p, r, t, glow)); }
        static void Thorns(float t, Vector3[] at, float high, float life, float each, bool outward) { var o = V(0f, 0f); foreach (var p in at) o += p / at.Length; fx.Add((app, glow) => app.LsThorns(at, o, high, t, life, each, outward, glow)); }
        static void Rift(float t, float a, float b) { var p = Later(t); floor.Add(app => app.LsRift(p + V(a, 0f), p + V(b, 0f), t)); }
        static void Cross(float t, float side, float size = 1f) { var p = Later(t) + V(134f, 0f, 30f); fx.Add((app, glow) => app.LsCut(p + V(-26f, -side * 62f * size, 42f), p + V(20f, side * 62f * size, -24f), V(40f * size, 0f, 0f), 15f * size, t, 0.34f, glow)); }
        static void Slit(float t, int i) { float g = new[] { 0.5f, -0.6f, 0.1f, 1f, -1.1f, 0.7f, -0.2f, 1.3f, -0.8f, 0.3f }[i]; var c = Later(t) + V(128f + 14f * (i % 3 - 1), 20f * ArenaApp.LsNoise(i * 11), 28f); var d = V(0f, Mathf.Cos(g), Mathf.Sin(g) * 0.6f) * 62f; if (i % 2 == 1) d = d * -1f; fx.Add((app, glow) => app.LsCut(c - d, c + d, V(26f, 0f, 0f), 9f, t, 0.24f, glow)); }
        static void Siphon(float t, int k) => fx.Add((app, glow) => app.LsSiphon(Foe(k, ArenaApp.LkT, 24f), Later(ArenaApp.LkT) + V(0f, 0f, 30f), t, k, glow));
        static void Scrape(float a, float b) => fx.Add((app, glow) => { if (glow) return; for (int i = 0; i < 14; i++) { float t = Mathf.Lerp(a, b, i / 14f); if (ArenaApp.LkT < t || ArenaApp.LkT > t + 0.6f) continue; var p = Tip(t); p.z = 2f; app.LsDust(p, t, i); } });
        static void Barbs(float a, float b, float x0, float x1) => fx.Add((app, glow) => app.LsBarbs(Later(a) + V(x0, 1f, 31f), Later(a) + V(x1, 1f, 31f), a, b, glow));
        static void Twister(float a, float b, float r) => fx.Add((app, glow) => app.LsTwister(Later(ArenaApp.LkT), r, a, b, glow));
        static void Burrow(float a, float b, Vector3 p, Vector3 q) { floor.Add(app => app.LsBurrow(p, q, a, b)); fx.Add((app, glow) => { if (!glow) app.LsMound(p, q, a, b); }); }
        static void Shreds(float t, Func<Vector3> c) { var p = c(); fx.Add((app, glow) => app.LsShreds(p, t, glow)); }

        static readonly Vector3[] SnakeWay = { V(126f, 10f, -70f), V(127f, 12f, -10f), V(121f, 18f, 38f), V(100f, 12f, 76f), V(96f, -4f, 104f), V(121f, -12f, 118f), V(152f, -10f, 103f), V(168f, -6f, 62f), V(170f, -5f, 14f), V(170f, -4f, -40f), V(170f, -4f, -110f), V(170f, -4f, -190f), V(170f, -4f, -270f), V(170f, -4f, -350f) };
        /// The serpent's way: out of the pool, up and over, and down on them.
        public static Vector3 SnakeAt(float s)
        {
            s = Mathf.Clamp(s, 0f, SnakeWay.Length - 1.001f); int i = (int)s; float u = s - i; Vector3 a = SnakeWay[Mathf.Max(0, i - 1)], b = SnakeWay[i], c = SnakeWay[i + 1], d = SnakeWay[Mathf.Min(SnakeWay.Length - 1, i + 2)];
            return (b * 2f + (c - a) * u + (a * 2f - b * 5f + c * 4f - d) * (u * u) + (b * 3f - a - c * 3f + d) * (u * u * u)) * 0.5f;
        }
        static float snakeRise, snakeBite, snakeGone; public const float SnakeLong = 5.4f;
        static void Snake(float rise, float bite, float gone) { snakeRise = rise; snakeBite = bite; snakeGone = gone; fx.Add((app, glow) => { if (SnakeUp(ArenaApp.LkT, out float head, out float open)) app.LsSnake(SnakeAt, head, SnakeLong, open, glow); }); }
        /// Whether the serpent's out then, how far along its way its head is, and how wide its jaws are.
        public static bool SnakeUp(float t, out float head, out float open)
        {
            float rise = snakeRise, bite = snakeBite, gone = snakeGone; head = open = 0f; if (t < rise - 0.02f || t > gone) return false;
            float up = 1f - Mathf.Pow(1f - Mathf.Clamp01((t - rise + 0.02f) / 0.3f), 2.4f), down = Mathf.Clamp01((t - bite + 0.13f) / 0.13f); head = 0.9f + 4.5f * up + 0.16f * Mathf.Sin((t - rise) * 9f) * up * (1f - down) - 0.35f * S(t, bite - 0.3f, bite - 0.13f) * (1f - down) + 2.95f * down * down + 7.2f * S(t, bite, gone);
            open = 1f - 0.8f * S(t, bite - 0.02f, bite + 0.02f); return true;
        }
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
            if (LashMocks.Taut(LkT)) { v[KtHand + 1] += 0.5f * Mathf.Sin(LkReal * 91f); v[KtLean] += 0.8f * Mathf.Sin(LkReal * 77f); }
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
            wpHot = default(Rgba); LsScales(v, b, u, dir, side); KtArm(1, hr, way, u, dir, side); KtArm(-1, hl, KtWay(20f, 20f), u, dir, side); WpDone(); WpFlush(); return true;
        }

        /// The serpent's body, over LsSnake's: the whip's own joints, grown.
        void LsScales(float[] v, Vector3 b, float u, V2 dir, V2 side)
        {
            if (!LashMocks.SnakeUp(LkT, out float head, out float open)) return; const int N = 40; Vector3 was = LashMocks.SnakeAt(head);
            for (int i = 1; i <= N; i++) { float f = i / (float)N, s = head - LashMocks.SnakeLong * f; if (s < 0f) break; Vector3 p = LashMocks.SnakeAt(s), d = was - p; float len = d.magnitude, fat = (1f - Mathf.Pow(f, 2.2f) * 0.55f) * (i < 4 ? 0.8f + 0.06f * i : 1f); if (p.z > -6f && len > 0.3f) KtPart("LashLink", KsFig(v, p - b, u), KtUnturn(v, d / len), i * 1.25f, Mathf.Max(0.8f, len * 1.25f / (10f * 5.4f * fat * u)), u, dir, side, 5.4f * fat); was = p; }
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
        /// A gout of it: `dir` 1 away from him, -1 toward him, 0 every way.
        public void LsSpill(Vector3 px, float dir, float size, float t, bool glow)
        {
            float a = LkAge(t); if (glow || a < 0f || a > 0.7f) return; Vector3 w = LkAt(px); V2 c = Lk2(w); EfBegin(c, w.z); int s = (int)(t * 877f + px.y);
            for (int i = 0; i < 20; i++) { float g = dir == 0f ? i * 2.4f : (dir < 0f ? MathX.Pi : 0f) + 0.8f * EfNoise(s + i * 7), sp = (60f + 110f * Mathf.Abs(EfNoise(s + i * 3))) * size; LsDrop(w, new Vector3(Mathf.Cos(g) * sp, Mathf.Sin(g) * sp, (110f + 70f * EfNoise(s + i * 5)) * Mathf.Sqrt(size)), a, (3f + 1.8f * EfNoise(s + i * 11)) * Mathf.Sqrt(size), 1f - a / 0.75f); }
            for (int i = 0; i < 5; i++) { float v = a / 0.55f; if (v < 1f) EfPuff(c + V2.FromAngle(i * 1.26f + s) * (22f * size * KnUp(v)), w.z + 10f * v, (7f + 12f * v) * size, LsMist.WithAlpha(0.3f * (1f - v))); }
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
        /// A burst straight up, a crown of ropes falling back from it.
        public void LsGeyser(Vector3 px, float r, float t, bool glow)
        {
            float a = LkAge(t); const float life = 0.62f; if (a < 0f || a > life) return; V2 c = Lk2(LkAt(px)); float u = a / life, thin = Mathf.Pow(1f - u, 1.4f), high = r * 2.3f * KnUp(Mathf.Clamp01(a / 0.16f)) * (1f - 0.5f * u); int s = (int)(t * 709f); Vector3 bot = new Vector3(c.X, c.Y, 1f), top = new Vector3(c.X, c.Y, high); EfBegin(c, 30f);
            if (glow) { EfBar(bot, top, r * 0.9f * thin, r * 0.4f * thin, LsGlow.WithAlpha(0.4f * thin), LsGlow.WithAlpha(0f)); EfPuff(c, 12f, r * 1.1f, LsGlow.WithAlpha(0.55f * thin * thin)); EfEnd(); return; }
            EfBar(bot, top, r * 0.72f * thin, r * 0.3f * thin, LsDeep.WithAlpha(0.95f * thin), LsDeep.WithAlpha(0.1f)); EfBar(bot, top, r * 0.46f * thin, r * 0.16f * thin, LsWet.WithAlpha(thin), LsWet.WithAlpha(0.1f)); EfBar(bot, top * 0.999f, r * 0.14f * thin, r * 0.04f * thin, LsPink.WithAlpha(thin), LsPink.WithAlpha(0f));
            for (int i = 0; i < 12; i++) { float g = i * MathX.Tau / 12f + 0.2f * EfNoise(s + i), out_ = r * (1.5f + 0.5f * EfNoise(s + i * 3)), up = r * (4.6f + 1.4f * EfNoise(s + i * 5)); Func<float, Vector3> at = x => new Vector3(c.X + Mathf.Cos(g) * out_ * x * 1.5f, c.Y + Mathf.Sin(g) * out_ * x * 1.5f, 2f + up * x * (1f - x * 2.1f)); Vector3 was = at(a * 1.15f); if (was.z < 1f) continue; for (int k = 1; k <= 5; k++) { float b = a * 1.15f - 0.022f * k; if (b < 0f) break; Vector3 q = at(b); float w = r * 0.13f * (1f - k / 6f) * (1f - u * 0.6f); EfBar(was, q, w, w * 0.8f, k < 2 ? LsPink : LsWet, k < 2 ? LsWet : LsDeep); was = q; } }
            for (int i = 0; i < 26; i++) { float g = i * 2.4f, sp = r * (1.1f + 1.3f * Mathf.Abs(EfNoise(s + i * 7))); LsDrop(bot + new Vector3(0f, 0f, 8f), new Vector3(Mathf.Cos(g) * sp, Mathf.Sin(g) * sp, 130f + 110f * Mathf.Abs(EfNoise(s + i * 9))), a, 3.4f, 1f - 0.6f * u); }
            for (int i = 0; i < 8; i++) { float v = Mathf.Clamp01(a / 0.6f); if (v < 1f) EfPuff(c + V2.FromAngle(i * 0.785f + s) * (r * 0.9f * KnUp(v)), 14f + 30f * v, r * (0.16f + 0.22f * v), LsMist.WithAlpha(0.34f * (1f - v))); }
            EfEnd();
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
        /// Blood leaving one of them for him.
        public void LsSiphon(Vector3 a, Vector3 b, float t, int seed, bool glow)
        {
            float age = LkAge(t); if (age < 0f || age > 0.62f) return; Vector3 p = LkAt(a), q = LkAt(b), side = new Vector3(-(q - p).y, (q - p).x, 0f).normalized; EfBegin(Lk2((p + q) * 0.5f), 30f);
            for (int i = 0; i < 9; i++) { float u = (age - 0.024f * i) / 0.36f; if (u < 0f || u > 1f) continue; float e = u * u * (3f - 2f * u); Func<float, Vector3> at = x => Vector3.Lerp(p, q, x) + side * (22f * Mathf.Sin(MathX.Pi * x) * (seed % 2 == 0 ? 1f : -1f)) + new Vector3(0f, 0f, 26f * Mathf.Sin(MathX.Pi * x)); Vector3 w = at(e), z = at(Mathf.Max(0f, e - 0.07f)); float s = 4.6f * (1f - i / 12f); if (glow) { if (i % 3 == 0) EfPuff(Lk2(w), w.z, 9f, LsGlow.WithAlpha(0.4f)); } else { EfBar(w, z, s, s * 0.5f, LsWet, LsDeep); if (i == 0) EfBall(Lk2(w), w.z, 3.6f, LsPink, 8); } }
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
        /// Impaler: barbs shot out of the stiff lash all along it, every way, and drawn in again.
        public void LsBarbs(Vector3 a, Vector3 b, float from, float to, bool glow)
        {
            if (LkT < from || LkT > to + 0.05f) return; float up = KnUp((LkT - from) / 0.05f) * (1f - Mathf.Clamp01((LkT - to + 0.06f) / 0.1f)); const int N = 15; for (int i = 0; i < N; i++) { Vector3 o = LkAt(Vector3.Lerp(a, b, i / (N - 1f))); EfBegin(Lk2(o), o.z); if (glow) { if (i % 2 == 0) EfPuff(Lk2(o), o.z, 20f * up, LsGlow.WithAlpha(0.3f)); } else for (int k = 0; k < 4; k++) { float g = k * 1.57f + i * 0.9f, l = (34f + 14f * EfNoise(i * 7 + k)) * up; Vector3 d = new Vector3(0.5f, Mathf.Cos(g), Mathf.Sin(g) * 0.85f).normalized, q = o + d * l; if (q.z < 1f || l < 3f) continue; EfCrystal(o, q, 2.9f, LsDeep, LsWet, 0.3f, 0.9f, 0.95f); } EfEnd(); }
        }
        /// Red Cyclone: ropes of blood climbing round him, wider the higher, and what they carry.
        public void LsTwister(Vector3 px, float r, float from, float to, bool glow)
        {
            float k = Mathf.Clamp01((LkT - from) / 0.4f) * Mathf.Clamp01((to - LkT) / 0.1f); if (k <= 0.01f || LkT < from) return; V2 c = Lk2(LkAt(px)); float spin = -(LkT - from) * (9f + 5f * (LkT - from)); EfBegin(c, 40f);
            for (int s = 0; s < 6; s++) { Vector3 was = Vector3.zero; float off = s * MathX.Tau / 6f, tall = (86f + 22f * EfNoise(s * 5)) * k; for (int i = 0; i <= 22; i++) { float f = i / 22f, rr = r * (0.34f + 0.66f * f) * (1f + 0.05f * Mathf.Sin(f * 11f + s * 2.1f - spin * 0.4f)), g = off + spin - f * 2.9f; Vector3 q = new Vector3(c.X + Mathf.Cos(g) * rr, c.Y + Mathf.Sin(g) * rr, 4f + tall * f * f); float a = Mathf.Sin(MathX.Pi * Mathf.Clamp01(f * 1.05f)) * k, w = (4f + 7f * f) * (s % 2 == 0 ? 1f : 0.6f); if (i > 0) { if (glow) EfBar(was, q, w * 2f, w * 2f, LsGlow.WithAlpha(0.14f * a), LsGlow.WithAlpha(0.14f * a)); else { EfBar(was, q, w, w, LsDeep.WithAlpha(0.62f * a), LsDeep.WithAlpha(0.62f * a)); EfBar(was, q, w * 0.45f, w * 0.45f, LsWet.WithAlpha(0.85f * a), LsWet.WithAlpha(0.85f * a)); } } was = q; } }
            if (!glow) for (int i = 0; i < 44; i++) { float f = Mathf.Repeat(i * 0.383f + LkT * 0.9f, 1f), rr = r * (0.4f + 0.68f * f), g = i * 2.4f + spin * 1.25f; Vector3 q = new Vector3(c.X + Mathf.Cos(g) * rr, c.Y + Mathf.Sin(g) * rr, 5f + 104f * f * f), d = new Vector3(Mathf.Sin(g), -Mathf.Cos(g), 0.3f); EfBar(q, q - d * 9f, 2.8f * k, 0.5f, LsWet, LsDeep); }
            for (int i = 0; i < 12 && !glow; i++) { float g = i * 0.524f + spin * 0.7f; EfPuff(c + V2.FromAngle(g) * (r * 0.72f), 8f, 20f, LsMist.WithAlpha(0.17f * k)); } EfEnd();
        }
        /// The lash under the floor on its way to them.
        public void LsBurrow(Vector3 a, Vector3 b, float from, float to)
        {
            if (LkT < from || LkT > to + 0.8f) return; float u = Mathf.Clamp01((LkT - from) / (to - from)), fade = Mathf.Clamp01((to + 0.8f - LkT) / 0.5f); V2 p = Lk2(LkAt(a)), q = Lk2(LkAt(b)), was = p; V2 d = (q - p).Normalized(), n = new V2(-d.Y, d.X); for (int i = 1; i <= 16; i++) { float f = i / 16f; if (f > u) break; V2 at = p + (q - p) * f + n * (9f * Mathf.Sin(f * 9f)); Line(was, at, 15f, new Rgba(0.1f, 0.005f, 0.02f, 0.85f * fade)); Line(was, at, 8f, new Rgba(0.55f, 0.02f, 0.07f, fade)); Line(was, at, 2.4f, LsPink.WithAlpha(0.7f * fade)); was = at; }
        }
        public void LsMound(Vector3 a, Vector3 b, float from, float to)
        {
            if (LkT < from || LkT > to + 0.3f) return; for (int i = 0; i < 12; i++) { float f = i / 12f, t = Mathf.Lerp(from, to, f); if (LkT < t) break; Vector3 p = Vector3.Lerp(a, b, f); p.z = 2f; LsDust(p, t, i); float age = LkT - t; if (age < 0.22f) { V2 c = Lk2(LkAt(p)); EfBegin(c, 6f); for (int k = 0; k < 3; k++) EfCrystal(new Vector3(c.X, c.Y, -2f), new Vector3(c.X + 7f * EfNoise(i * 3 + k), c.Y + 11f * EfNoise(i * 7 + k), 17f * Mathf.Sin(MathX.Pi * age / 0.22f)), 5f, LsStone, LsDeep, 0.4f, 0.9f, 0.4f); EfEnd(); } }
        }
        /// Constrictor: what's left of the coil, thrown out in pieces.
        public void LsShreds(Vector3 px, float t, bool glow)
        {
            float a = LkAge(t); if (glow || a < 0f || a > 0.6f) return; V2 c = Lk2(LkAt(px)); EfBegin(c, 20f); for (int i = 0; i < 18; i++) { float g = i * MathX.Tau / 18f, r = 40f + 190f * a * (1f - 0.5f * a), z = 16f + (i % 3) * 9f + 110f * a - 330f * a * a; if (z < 1f) continue; Vector3 p = new Vector3(c.X + Mathf.Cos(g) * r, c.Y + Mathf.Sin(g) * r, z), d = new Vector3(-Mathf.Sin(g + a * 9f), Mathf.Cos(g + a * 9f), EfNoise(i) * 0.8f).normalized; EfBar(p - d * 10f, p + d * 10f, 6.5f * (1f - a), 3.5f * (1f - a), LsDeep, LsWet); } EfEnd();
        }

        /// The serpent: the whip's own joints, grown, along `way` from its head (`head`: how far along) back `long_`; jaws `open`; nothing of it under the floor.
        public void LsSnake(Func<float, Vector3> way, float head, float long_, float open, bool glow)
        {
            const int N = 46; Vector3 was = way(head);
            for (int i = 1; i <= N; i++)
            {
                float f = i / (float)N, s = head - long_ * f; if (s < 0f) break; Vector3 p = way(s), d = was - p; float len = d.magnitude; if (p.z > -4f && len > 0.3f)
                {
                    Vector3 w = LkAt(p), x = d / len; float fat = 1f - Mathf.Pow(f, 2.2f) * 0.55f, r = 13.5f * fat * (i < 4 ? 0.82f + 0.06f * i : 1f); V2 c = Lk2(w); float wet = Mathf.Sin(s * 11f) * 0.5f + 0.5f;
                    if (glow) { if (i % 3 == 0) { EfBegin(c, w.z); EfPuff(c, w.z, r * 1.7f, LsGlow.WithAlpha(0.22f)); EfEnd(); } }
                    else if (p.z > 0f)
                    {
                        EfBegin(c, w.z); Vector3 v = LkAt(was); EfBar(v, w, r * 1.75f, r * 1.75f, LsDeep, LsDeep); EfBar(v, w, r * 1.3f, r * 1.3f, LsWet.Mix(LsDeep, 0.45f * wet), LsWet.Mix(LsDeep, 0.45f * wet)); EfEnd();  // (its scales: LsScales)
                    }
                }
                was = p;
            }
            Vector3 o = way(head), go = (way(head + 0.06f) - way(head - 0.06f)).normalized; if (o.z < -6f) return; Vector3 at = LkAt(o), side = Vector3.Cross(Vector3.forward, go); side = side.sqrMagnitude < 0.01f ? new Vector3(0f, 1f, 0f) : side.normalized; Vector3 up = Vector3.Cross(go, side).normalized; if (up.z < 0f || Mathf.Abs(up.z) < 0.2f && up.x > 0f) { up = -up; side = -side; } V2 hc = Lk2(at); EfBegin(hc, at.z);
            if (glow) { EfPuff(hc, at.z, 34f, LsGlow.WithAlpha(0.4f)); for (int e = -1; e <= 1; e += 2) { Vector3 q = at + go * 13f + side * (8f * e) + up * 10f; EfPuff(Lk2(q), q.z, 11f, LsHot.WithAlpha(0.8f)); } EfEnd(); return; }
            // the skull, two jaws full of teeth, a crest of thorns, its eyes
            Func<Vector3, Vector3, float, Rgba, Rgba, bool> horn = (p, q, w, lo, hi) => { p.z = Mathf.Max(0.5f, p.z); q.z = Mathf.Max(0.5f, q.z); return EfCrystal(p, q, w, lo, hi, 0.34f, 0.9f, 0.95f); };
            float gape = 0.16f + 0.62f * open; Vector3 top = (go * Mathf.Cos(gape) + up * Mathf.Sin(gape)).normalized, low = (go * Mathf.Cos(gape * 1.15f) - up * Mathf.Sin(gape * 1.15f)).normalized; Rgba bone = new Rgba(0.96f, 0.88f, 0.76f);
            EfBar(at - go * 6f, at + go * 12f, 34f, 30f, LsDeep, LsDeep); EfBar(at - go * 5f, at + go * 12f, 28f, 25f, LsWet.Mix(LsDeep, 0.25f), LsWet); EfBar(at + go * 6f, at + go * 20f, 16f, 10f, new Rgba(0.1f, 0f, 0.02f), new Rgba(0.1f, 0f, 0.02f));
            horn(at - go * 2f - up * 5f, at + low * 42f - up * 3f, 9.5f, LsDeep, LsWet.Mix(LsDeep, 0.35f)); for (int e = -1; e <= 1; e += 2) for (int i = 0; i < 4; i++) { Vector3 q = at + low * (15f + 7f * i) + side * (e * (8f - 1.4f * i)) - up * 2f; horn(q, q + up * (9f - i) + go * 2f, 1.9f, bone, bone); }
            horn(at - go * 3f + up * 5f, at + top * 48f + up * 2f, 11.5f, LsDeep, LsWet); for (int e = -1; e <= 1; e += 2) for (int i = 0; i < 4; i++) { Vector3 q = at + top * (17f + 8f * i) + side * (e * (9f - 1.6f * i)) + up * 1f; horn(q, q - up * (i == 2 ? 17f : 10f) + go * 2f, i == 2 ? 2.8f : 2f, bone, bone); }
            for (int i = 0; i < 7; i++) { float g = (i - 3) * 0.42f; Vector3 b = at - go * (1f + 2f * Mathf.Abs(i - 3)) + up * (11f * Mathf.Cos(g)) + side * (14f * Mathf.Sin(g)); horn(b, b + (up * Mathf.Cos(g) + side * (1.2f * Mathf.Sin(g)) - go * 1.15f).normalized * (34f - 4f * Mathf.Abs(i - 3)), 4f, LsDeep, LsPink.Mix(LsWet, 0.55f)); }
            for (int e = -1; e <= 1; e += 2) { Vector3 q = at + go * 13f + side * (10f * e) + up * 9f; EfBall(Lk2(q), q.z, 3.6f, LsHot, 9); }
            EfEnd();
        }
    }
}
