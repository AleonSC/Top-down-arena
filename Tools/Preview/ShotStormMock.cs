using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// STORMCLIP=<id>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d; stormmock.sh runs it, 1 player): the Storm Hammer's rework acted out by the real figure, hammer and enemies in the real
// arena (StormMocks below): a move (StormMocks.Moves) by itself, or a list of them in StormMocks.Shows played into each other (`show-<alt>`: the chain, then that Alt).
// A mockup: nothing is played by the game's rules; Docs/StormHammerRework.md says what each move is. It borrows the Lightbringer mockup's stage (ShotLightMock.cs: LightMock, the hits).
// stormmock.sh compiles copies of a few of the game's files that ask this one first, so the game has nothing of it.
static partial class Shot {
  static bool StormClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("STORMCLIP"); if (env == null) return false;
    var inv = System.Globalization.CultureInfo.InvariantCulture; Func<string, string, string> var_ = (k, no) => Environment.GetEnvironmentVariable(k) ?? no;
    var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1;
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    var g = host.Game; g.Bot = false; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    bool today = q[0] == "today";  // the throw and the Alt in the game now, played by the game
    var m = StormMocks.Of(today ? "hurl" : q[0]); V2 home = new V2(560f, 520f);
    me.Kit = Kit.Elementalist; me.Role = Role.Tank; me.Stats = new Stats(); me.Def = Defs.Get(Role.Tank); me.Weapon = Defs.WeaponOf(WeaponId.StormHammer); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f; me.Combo = 0;
    foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    var foes = new List<Enemy>(); Func<EnemyType, V2, Enemy> put = (type, at) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; return e; };
    foreach (var f in m.Foes) foes.Add(put(f.Type, home + LightMocks.XY(f.At(0f))));
    var far = put(EnemyType.Brute, new V2(1500f, 80f));
    float zoom = float.Parse(var_("LKZOOM", "2.9"), inv); V2 look = new V2(112f, -16f);
    int from = q.Length > 2 ? int.Parse(q[2]) : Mathf.RoundToInt(m.Real(StormMocks.From) * 60f), len = q.Length > 3 ? int.Parse(q[3]) : today ? 440 : Mathf.RoundToInt(m.Real(StormMocks.To) * 60f), n = 0;
    var steps = new List<string>(); var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(1275f, 5f, 0f); set("aimLine", false);
    var rattle = typeof(ArenaApp).GetMethod("Rattle", f2); float was = -1f;
    ArenaApp.LkHome = home; ArenaApp.LkNow = today ? null : m; if (today) ArenaApp.LkLifts.Clear(); ArenaApp.StPaint();
    for (int i = -30; i < len; i++) {
      float real = Mathf.Max(0f, i / 60f), t = m.Script(real); ArenaApp.LkT = t; ArenaApp.LkReal = real; float eye = today ? 0f : StormMocks.Eye(t);
      if (today) {
        int at = i; g.State = MatchState.Fighting; me.Hp = me.MaxHp; me.InvulnT = 9f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear();
        foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
        HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(240f, 0f), Fire = at >= 8 && at < 250, WeaponAction = at >= 300 && at < 304 };
        for (int k = 0; k < foes.Count; k++) { var e = foes[k]; e.FireT = 99f; e.Hp = e.MaxHp; V2 back = home + LightMocks.XY(m.Foes[k].Stand) - e.Pos; if (e.StunT <= 0f && e.AirT <= 0f && back.Length > 2f) e.Pos += back.Normalized() * 1.6f; }
        Step(host); me.InvulnT = 0f; me.Flash = 0f; me.Aim = 0f; far.Pos = far.Disp = new V2(1500f, 80f); far.FireT = 99f; foreach (var e in foes) e.Disp = e.Pos; me.Pos = me.Disp = home;
      } else {
        g.State = MatchState.Fighting; me.Hp = me.MaxHp; me.InvulnT = 9f; me.FireCd = 1f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Bullets.Clear(); g.Effects.Clear(); g.Zones.Clear();
        foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
        HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(240f, 0f) };
        me.Pos = me.Disp = home + LightMocks.XY(m.Base(t));
        foreach (var e in foes) e.Pos = e.Disp = new V2(1500f, 860f);  // (out of its way while the game plays its frame)
        if (i > 0) { foreach (var v in m.Hits) if (m.Real(v.T) > was && m.Real(v.T) <= real && v.Shake > 0f) rattle.Invoke(app, new object[] { v.Shake, 0.22f }); was = real; }
        Step(host); me.InvulnT = 0f; me.Flash = 0f; me.Aim = 0f; far.Pos = far.Disp = new V2(1500f, 80f); far.FireT = 99f;
        me.Pos = me.Disp = home + LightMocks.XY(m.Base(t)); g.Bullets.Clear(); g.Effects.Clear(); g.Zones.Clear();
        for (int k = 0; k < foes.Count; k++) {
          var e = foes[k]; var f = m.Foes[k]; var at = f.At(t); e.Pos = e.Disp = home + LightMocks.XY(at); e.Hp = e.MaxHp; e.FireT = 99f; e.FrozenT = e.FrostChillT = e.IceT = e.SlowT = 0f; e.StunT = StormMocks.Stunned(k, t) ? 0.2f : 0f; e.Flash = 0f;
          ArenaApp.LkLifts[e.Id] = at.z; e.AirFrom = 0f; e.AirMax = 0.6f; e.AirT = at.z > 3f ? 0.3f : 0f;
          foreach (float b in f.Struck) if (t >= b && real - m.Real(b) < 0.09f) e.Flash = 0.1f;
        }
      }
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); set("camZoom", zoom); set("camFocus", home + look + new V2(eye, 0f) - new V2(lean.X, -lean.Y)); set("trauma", 0f);
      if (i >= from && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(var_("LKLABEL", "0") == "1" ? t.ToString("0.00") : today ? (i < 300 ? "IN THE GAME  Fire, held" : "IN THE GAME  Alt: Charged Slam") : StormMocks.Say(t)); }
      else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    public static class StormMocks
    {
        /// A move: its body's keys from its own start (KnightMoves.cs's letters; no keys at 0: it begins from wherever the last one left it), s until the next may take over,
        /// whether it's an Alt, and what it does.
        sealed class Move { public string Name, Body; public float Len; public bool Alt; public Action<float> Do = t => { }; }
        /// The hammer out of his hands: where its middle is, and how it turns (0 end over end along the way it goes, 1 flat, 2 its head kept outward from the hand).
        sealed class Flight { public float T0, T1, Turns, From, To; public int Spin; public Func<float, Vector3> At; public bool Echo; public float Size = 1.9f; public Func<float, float> Grow; }
        struct Arc { public float T, Life, Wide; public Func<Vector3> A, B; }

        // His guard: the hammer on his right shoulder, the left hand out at them.
        const string Guard = "h 3 13 32|b 158 38|g 0|l 8 -2 4|y 22|c 4|n 4|w 16|s 0|u 0|p 0|r 0|R -9 9 0|L 10 -6 0|E 90|e 0";
        public const float Gap = 124f;  // px: how much further off than arm's length they stand
        static readonly Vector2[] Near = { new Vector2(80f, -36f), new Vector2(92f, 6f), new Vector2(76f, 46f), new Vector2(122f, -14f), new Vector2(124f, 34f), new Vector2(112f, -62f) };

        static readonly Dictionary<string, Move> Moves = new Dictionary<string, Move> {
            // ---- The chain: thrown, and it always comes back ----
            { "hurl", new Move { Name = "Hurl", Len = 0.74f, Do = t => {
                    Fly(t + 0.2f, t + 0.37f, 0, 2f, 50f, 20f, Hand(t + 0.2f), (a) => Foe(1, a, 26f)); Smash(1, t + 0.37f, 34f, 10f, 0.5f, 1.25f, 0.07f, 6f); Sky(t + 0.375f, () => Foe(1, t + 0.37f, 0f), 46f);
                    Fork(t + 0.41f, 1, 3); Fork(t + 0.43f, 1, 0); Fork(t + 0.45f, 1, 2);
                    Back(t + 0.37f, t + 0.66f, 1, 0, 2f, 78f); },
                Body = "h .1 -3 13 41,.15 2 11 50,.2 19 5 42,.28 17 -3 24,.46 14 6 34,.66 9 12 38,.74 3 13 32|b .1 172 30,.15 172 82,.2 0 50,.28 -18 -40,.5 10 60,.66 12 76,.74 158 38|l .1 12 2 8,.2 -4 -2 0,.3 -10 -4 -2,.56 4 0 2,.74 8 -2 4"
                     + "|w .1 40,.15 24,.2 -24,.3 -34,.5 -10,.74 16|y .1 34,.2 -8,.3 -18,.5 0,.74 22|n .1 -14,.15 -8,.2 24,.3 32,.5 8,.74 4|c .1 7,.2 8,.3 10,.5 4,.74 4|u .1 0,.16 4,.22 0|R .1 -11 9 0,.18 4 9 6,.24 14 8 0,.5 12 8 0,.62 0 9 4,.74 -9 9 0|L .1 12 -6 0,.24 -8 -8 0,.5 -6 -8 0,.64 4 -7 3,.74 10 -6 0|e .1 0,.14 1,.2 1,.22 0" } },
            { "crescent", new Move { Name = "Crescent", Len = 0.98f, Do = t => {
                    var hand = Hand(t + 0.19f); var home = Later(t + 0.84f) + V(16f, -30f, 34f); float a = t + 0.19f, b = t + 0.84f;
                    Free(a, b, 1, 4f, 30f, 0f, x => { float u = (x - a) / (b - a), g = -1.0f + 0f; Vector3 c = V(150f, 0f, 28f); float k = MathX.Pi * (0.5f - 1f * u) * 1.3f; var p = Later(x) + V(40f + 200f * Mathf.Sin(MathX.Pi * Mathf.Pow(u, 0.86f)), 66f * Mathf.Cos(MathX.Pi * u) , 28f); float s = S(u, 0f, 0.16f), e = S(u, 0.86f, 1f); return Vector3.Lerp(Vector3.Lerp(hand, p, s), home, e); });
                    Mow(a, b, 30f, 10f, 5f, 0.25f); },
                Body = "h .09 -2 16 26,.14 8 16 25,.19 22 4 26,.27 16 -14 30,.5 12 -10 30,.7 12 -12 32,.84 13 -14 32,.9 6 -15 34,.98 4 -14 34|b .09 138 4,.14 92 2,.19 26 2,.27 -70 10,.7 -50 30,.84 -20 20,.9 -112 26,.98 -132 30|E .1 0,.98 0|l .09 10 0 4,.19 -2 -4 0,.3 -12 -2 2,.7 -8 0 4,.98 -10 4 -2"
                     + "|w .09 42,.14 24,.19 -6,.27 -36,.5 -22,.84 -26,.98 -40|y .09 44,.19 -6,.27 -36,.6 -16,.84 -18,.98 -36|n .09 8,.19 18,.27 16,.6 4,.98 8|c .09 9,.19 9,.3 7,.6 3,.98 6|s .09 10,.2 -8,.5 -2,.98 -4|R .09 -11 10 0,.17 6 11 4,.24 12 8 0,.98 12 8 0|L .09 11 -7 0,.24 -8 -9 0,.98 -9 -8 0|e .1 0,.12 1,.2 1,.24 0" } },
            { "ricochet", new Move { Name = "Ricochet", Len = 1.14f, Do = t => {
                    int[] who = { 0, 3, 4, 2, 1 }; float at = t + 0.34f; Fly(t + 0.2f, at, 1, 1f, -24f, 0f, Hand(t + 0.2f), a => Foe(who[0], a, 26f));
                    for (int i = 0; i < who.Length; i++) { Smash(who[i], at, 12f, 5f, 0.2f, 0.85f, 0.024f, 3f); Strike(at, who[i], 24f); if (i + 1 == who.Length) break; int p = who[i], n = who[i + 1]; float from = at, to = at + 0.085f; Bolt(to - 0.03f, 0.3f, 3.2f, () => Foe(p, from, 24f), () => Foe(n, to, 24f)); Fly(from, to, 1, 1f, 0f, 0f, Foe(p, from, 26f), a => Foe(n, a, 26f)); at = to; }
                    Back(at, t + 0.99f, who[4], 0, 1f, 110f); },
                Body = "h .09 2 -15 32,.14 10 -14 30,.2 22 4 27,.27 15 17 30,.5 12 12 34,.8 12 8 42,.99 8 11 44,1.06 1 13 38,1.14 3 13 32|b .09 -140 20,.14 -100 8,.2 -14 2,.27 66 12,.6 50 50,.99 20 76,1.06 150 60,1.14 158 38|E .2 0,.9 90|l .09 -8 6 0,.2 -6 -2 0,.3 -12 -4 0,.7 6 0 4,1.14 8 -2 4"
                     + "|w .09 -44,.14 -26,.2 8,.27 34,.6 10,.99 8,1.14 16|y .09 -44,.2 10,.27 34,.6 8,.99 4,1.14 22|n .09 10,.2 20,.3 14,.6 2,.99 -8,1.06 2,1.14 4|c .09 9,.2 9,.3 7,.6 3,.99 2,1.06 7,1.14 4|s .09 -9,.2 8,.5 0|R .09 11 8 0,.24 -8 10 0,.9 -8 10 0,1.14 -9 9 0|L .09 -9 -8 0,.16 6 -8 4,.24 13 -7 0,.9 13 -7 0,1.14 10 -6 0|e .1 0,.13 1,.21 1,.25 0" } },
            { "skyfall", new Move { Name = "Skyfall", Len = 1.6f, Do = t => {
                    var c = V(Gap + 102f, -6f); var hand = Hand(t + 0.24f); float a = t + 0.24f, land = t + 0.86f, pull = t + 1.16f;
                    Free(a, a + 0.24f, 0, 2f, 80f, 0f, x => { float u = (x - a) / 0.24f; return hand + V(20f * u, 0f, 520f * u); }); gone.Add(new Vector2(a + 0.24f, land - 0.1f));
                    Free(land - 0.1f, land, 3, 0f, 0f, 0f, x => { float u = (x - land + 0.1f) / 0.1f; return Later(t) + c + V(0f, 0f, 54f + 480f * (1f - u)); }, 2.6f);
                    Free(land, pull, 3, 0f, 0f, 0f, x => Later(t) + c + V(0f, 0f, 54f), 2.6f);
                    Cloud(t + 0.4f, t + 1.1f, () => Later(t) + c, 96f); Mark(t + 0.42f, land, () => Later(t) + c, 104f); Column(land, () => Later(t) + c, 62f); Wave(land, () => Later(t) + c, 118f); Crater(land, () => Later(t) + c, 84f);
                    Blast(land, () => Later(t) + c, 112f, 26f, 46f, 0.9f, 0.13f, 14f); Bolt(pull - 0.1f, 0.22f, 2.6f, () => Later(t) + c + V(0f, 0f, 50f), () => HandNow());
                    Free(pull, t + 1.44f, 0, 2f, 90f, 80f, x => { float u = S(x, pull, t + 1.44f); return Vector3.Lerp(Later(t) + c + V(0f, 0f, 54f), Hand(t + 1.44f), u) + V(0f, 0f, 34f * Mathf.Sin(MathX.Pi * u)); }); },
                Body = "h .12 4 12 14,.18 15 8 20,.24 15 7 46,.34 9 9 54,.74 8 9 55,.86 19 7 24,1.0 18 7 26,1.1 20 6 34,1.18 6 13 34,1.3 10 11 40,1.44 8 12 42,1.52 0 13 38,1.6 3 13 32|b .12 120 -34,.18 30 -10,.24 0 84,.34 0 88,1.44 10 78,1.52 150 60,1.6 158 38|l .12 6 2 -4,.24 -4 -2 -2,.4 4 -2 2,.74 2 -2 2,.86 -12 -4 -2,1.1 0 0 2,1.6 8 -2 4"
                     + "|w .12 28,.24 -6,.4 0,.74 6,.86 -22,1.1 -20,1.2 22,1.6 16|y .12 26,.24 0,.74 6,.86 -18,1.1 -16,1.22 22,1.6 22|n .12 26,.24 -8,.34 -18,.74 -20,.86 32,1.02 26,1.12 20,1.22 -10,1.44 -4,1.6 4|c .12 15,.24 2,.34 0,.74 0,.86 13,1.06 10,1.2 6,1.6 4|u .14 0,.24 9,.34 0,.72 0,.79 5,.86 0|R .12 -9 10 0,.24 6 8 4,.34 6 8 0,.76 4 8 3,.86 14 8 0,1.1 14 8 0,1.3 -8 9 0,1.6 -9 9 0|L .12 10 -7 0,.24 -2 -6 3,.34 -5 -7 0,.86 -11 -8 0,1.1 -11 -8 0,1.26 6 -7 3,1.36 10 -6 0|e .12 0,.15 1,.24 1,.27 0" } },
            { "tether", new Move { Name = "Storm Tether", Len = 1.3f, Do = t => {
                    float a = t + 0.16f, b = t + 1.02f; Func<float, float> ang = x => (110f - 1080f * (0.25f * ((x - a) / (b - a)) + 0.75f * S(x, a - 0.25f, b + 0.35f))) * Mathf.Deg2Rad, rad = x => 46f + 178f * S(x, a, a + 0.42f) * (1f - S(x, b - 0.2f, b)); 
                    Free(a, b, 2, 0f, 0f, 0f, x => Later(x) + V(Mathf.Cos(ang(x)) * rad(x), Mathf.Sin(ang(x)) * rad(x), 30f)); Rope(a, b); Mow(a, b, 34f, 22f, 9f, 0.4f); Ground(a, b); },
                Body = "h .1 -2 15 26,.16 10 14 30,.28 8 6 54,.5 8 8 54,.72 8 6 54,.94 9 8 52,1.02 14 8 42,1.14 1 13 36,1.3 3 13 32|b .1 138 0,.16 100 6,.24 0 40,.94 0 40,1.02 20 50,1.14 150 50,1.3 158 38|l .1 10 0 4,.3 -4 -8 0,.9 -4 -8 0,1.3 8 -2 4"
                     + "|w .1 36,.22 -20,.4 20,.56 -16,.72 18,.9 -14,1.3 16|y .1 36,.24 0,1.0 0,1.3 22|n .1 8,.3 -4,.9 -2,1.3 4|c .1 9,.3 7,.9 7,1.3 4|s .24 7,.4 -7,.56 7,.72 -7,.9 6,1.1 0|R .1 -11 10 0,.3 -4 12 0,.9 -4 12 0,1.3 -9 9 0|L .1 11 -7 0,.3 6 -11 0,.9 6 -11 0,1.3 10 -6 0|e .1 0,.12 1,.18 0" } },

            // ---- The Alts, each by itself: strong, and back to the shoulder after ----
            { "slam", new Move { Name = "Charged Slam", Alt = true, Len = 1.62f, Do = t => {
                    float at = t + 0.78f; Func<Vector3> c = () => Later(at) + V(86f, 2f); Step(t + 0.54f, 0.24f, 18f); Cloud(t + 0.06f, t + 1.0f, () => Later(t) + V(10f, 0f), 120f);
                    for (int i = 0; i < 3; i++) { float s = t + 0.28f + 0.12f * i; Sky(s, () => Head(s), 22f + 8f * i); Wave(s, () => Later(s), 46f + 12f * i); Shake(s, 3f + 2f * i); }
                    Wave(at, c, 290f); Wave(at + 0.07f, c, 200f); Crater(at, c, 120f); Column(at + 0.01f, c, 48f); Blast(at, c, 280f, 74f, 56f, 1.3f, 0.18f, 18f);
                    for (int i = 0; i < 6; i++) { int k = i; float s = at + 0.12f + 0.045f * i; Sky(s, () => Foe(k, s, 0f), 34f); Strike(s, k, 30f); m.Foes[k].Struck.Add(s); Shake(s, 3f); } },
                Body = "E .16 90|g .1 0,.2 1,1.24 1,1.4 0|h .12 2 12 38,.22 4 5 54,.56 2 5 55,.64 -3 2 55,.72 16 1 50,.78 25 1 17,1.16 24 1 17,1.3 12 8 26,1.48 1 13 32,1.62 3 13 32|b .12 60 62,.22 10 94,.56 0 92,.64 0 130,.72 0 70,.78 0 -24,1.16 0 -24,1.3 50 10,1.48 150 36,1.62 158 38|l .12 6 -2 6,.22 0 0 0,1.24 0 0 0,1.44 6 -4 0,1.62 8 -2 4"
                     + "|y .12 14,.22 0,1.16 0,1.48 22|w .12 10,.22 2,.78 0,1.16 0,1.48 16|n .12 4,.22 -12,.56 -16,.64 -30,.78 50,1.16 42,1.36 14,1.62 4|p .53 0,.64 -14,.78 12,.96 6,1.26 0|c .12 8,.22 1,.5 5,.56 11,.62 0,.78 18,1.16 15,1.48 4|u .52 0,.61 28,.69 30,.78 0|R .14 -4 9 0,.5 -4 9 0,.62 4 8 9,.78 17 9 0,1.16 17 9 0,1.36 2 10 4,1.48 -9 9 0|L .14 8 -7 0,.5 8 -7 0,.62 -6 -8 10,.78 -12 -9 0,1.16 -12 -9 0,1.4 0 -8 3,1.52 10 -6 0|e .66 0,.68 1,.78 1,.86 0" } },
            { "god", new Move { Name = "Godhammer", Alt = true, Len = 1.72f, Do = t => {
                    float at = t + 0.84f, gone_ = t + 1.24f; var c = V(Gap + 102f, -6f); Func<Vector3> o = () => Later(t) + c; const float big = 4.5f, rest = 90f;
                    Cloud(t + 0.1f, t + 1.3f, o, 170f); Mark(t + 0.2f, at, o, 150f); for (int i = 0; i < 2; i++) { float s = t + 0.26f + 0.16f * i; Sky(s, () => Head(s), 20f); Shake(s, 3f); }
                    flights.Add(new Flight { T0 = t + 0.36f, T1 = gone_ + 0.12f, Spin = 3, Echo = true, Size = big, Grow = x => 1f - S(x, gone_, gone_ + 0.12f), At = x => o() + V(0f, 0f, x < at - 0.12f ? Mathf.Lerp(620f, 400f, S(x, t + 0.36f, t + 0.66f)) : rest + (400f - rest) * (1f - Mathf.Pow(Mathf.Clamp01((x - at + 0.12f) / 0.12f), 2f))) });
                    Column(at, o, 96f); Wave(at, o, 210f); Wave(at + 0.06f, o, 150f); Crater(at, o, 150f); Blast(at, o, 170f, 104f, 60f, 1.5f, 0.1f, 20f, 0.32f); Shake(t + 0.85f, 10f);
                    for (int i = 0; i < 6; i++) { int k = i; float s = at + 0.14f + 0.04f * i; Strike(s, k, 28f); Bolt(s, 0.24f, 2.6f, () => o() + V(0f, 0f, 40f), () => Foe(k, ArenaApp.LkT, 24f)); } Wave(gone_, o, 110f); },
                Body = "E .14 90|g .5 0,.6 1,1.28 1,1.44 0|h .12 6 11 44,.2 8 9 55,.56 8 8 57,.68 -3 3 55,.78 16 1 50,.84 25 1 17,1.2 24 1 17,1.36 12 8 26,1.56 1 13 32,1.72 3 13 32|b .12 90 70,.2 20 88,.56 0 90,.68 0 128,.78 0 66,.84 0 -24,1.2 0 -24,1.36 50 10,1.56 150 36,1.72 158 38|l .12 6 -6 8,.22 12 -8 14,.5 12 -8 16,.62 0 0 0,1.28 0 0 0,1.5 6 -4 0,1.72 8 -2 4"
                     + "|y .12 6,.56 0,1.2 0,1.56 22|w .12 2,.56 -4,.84 0,1.2 0,1.56 16|n .12 -6,.24 -18,.56 -20,.68 -28,.84 50,1.2 42,1.44 12,1.72 4|p .66 -12,.84 10,1.04 4,1.3 0|c .12 7,.24 -1,.54 0,.64 6,.72 0,.84 18,1.2 15,1.56 4|u .64 0,.72 10,.77 10,.84 0|R .12 4 9 0,.6 4 9 0,.72 8 8 5,.84 17 9 0,1.2 17 9 0,1.42 2 10 4,1.56 -9 9 0|L .12 2 -8 0,.66 2 -8 0,.84 -12 -9 0,1.2 -12 -9 0,1.46 0 -8 3,1.6 10 -6 0|e .74 0,.76 1,.84 1,.9 0" } },
            { "bolt", new Move { Name = "Skybolt", Alt = true, Len = 1.44f, Do = t => {
                    float a = t + 0.3f, b = t + 0.58f; Step(a + 0.02f, 0.05f, Gap); Func<Vector3> c = () => Later(b) + V(70f, 0f); Cloud(t + 0.02f, t + 0.9f, () => Later(t) + V(Gap * 0.6f, 0f), 140f);
                    Column(a, () => Later(t), 46f); Column(a + 0.07f, () => Later(t) + V(Gap, 0f), 58f); Shake(a, 8f); Wave(a + 0.07f, () => Later(b), 90f); Wave(b, c, 220f); Wave(b + 0.07f, c, 150f); Crater(b, c, 110f); Column(b, c, 50f); Blast(b, c, 200f, 66f, 50f, 1.2f, 0.17f, 17f);
                    for (int i = 0; i < 6; i++) { int k = i; float s = b + 0.12f + 0.04f * i; Sky(s, () => Foe(k, s, 0f), 30f); Strike(s, k, 28f); m.Foes[k].Struck.Add(s); Shake(s, 2.5f); } },
                Body = "E .5 90|h .12 9 10 46,.2 8 9 54,.36 8 5 56,.46 -3 2 55,.53 16 1 49,.58 25 1 17,.96 24 1 18,1.12 10 9 26,1.3 1 13 32,1.44 3 13 32|b .12 100 74,.2 20 88,.36 0 92,.46 0 126,.53 0 66,.58 0 -24,.96 0 -24,1.12 60 10,1.3 150 36,1.44 158 38|g .34 0,.42 1,1.04 1,1.2 0|l .12 -2 -8 -4,.3 -4 -10 -6,.42 0 0 0,1.04 0 0 0,1.26 6 -4 0,1.44 8 -2 4"
                     + "|w .12 4,.58 0,.96 0,1.3 16|y .12 6,.58 0,.96 0,1.3 22|n .12 -8,.3 -18,.46 -26,.58 48,.96 42,1.2 12,1.44 4|p .46 -12,.58 10,.8 0|c .12 3,.3 -1,.46 0,.58 17,.96 14,1.3 4|u .2 0,.3 6,.36 38,.48 36,.58 0|R .12 4 9 0,.3 2 8 0,.4 4 8 8,.58 16 9 0,.96 16 9 0,1.18 2 10 4,1.3 -9 9 0|L .12 2 -8 0,.3 0 -8 0,.4 -6 -8 10,.58 -12 -9 0,.96 -12 -9 0,1.22 0 -8 3,1.36 10 -6 0|e .48 0,.5 1,.58 1,.64 0" } },
            { "storm", new Move { Name = "Whirlstorm", Alt = true, Len = 1.6f, Do = t => {
                    float a = t + 0.92f; Drag(t + 0.16f, t + 0.88f, t + 0.94f, 2f, 40f); Cloud(t + 0.1f, t + 1.5f, () => Later(t) + V(60f, 0f), 150f); var hand = Hand(a); Func<Vector3> c = () => Later(t) + V(292f, -4f);
                    for (int i = 0; i < 4; i++) { float s = t + 0.24f + 0.16f * i; Wave(s, () => Later(s), 120f); } Ground(t + 0.18f, t + 0.88f);
                    Free(a, a + 0.24f, 1, 1.5f, 0f, 0f, x => Vector3.Lerp(hand, c() + V(0f, 0f, 28f), (x - a) / 0.24f)); float b = a + 0.24f; Shake(a, 10f, 0.06f); Column(b, c, 64f); Wave(b, c, 170f); Crater(b, c, 90f); Shake(b, 14f, 0.1f);
                    for (int i = 0; i < 6; i++) { int k = i; float s = b + 0.02f + 0.02f * i; Strike(s, k, 30f); m.Foes[k].Struck.Add(s); Bolt(s, 0.26f, 2.6f, () => c() + V(0f, 0f, 30f), () => Foe(k, ArenaApp.LkT, 24f)); }
                    Free(b, t + 1.46f, 0, 2f, 20f, 80f, x => { float u = S(x, b, t + 1.46f); return Vector3.Lerp(c() + V(0f, 0f, 28f), Hand(t + 1.46f), u) + V(0f, 0f, 46f * Mathf.Sin(MathX.Pi * u)); }); },
                Body = "E .12 0|g .1 0,.2 1,.94 1,1.04 0|l .1 4 0 2,.2 0 0 0,.94 0 0 0,1.08 -6 -6 4,1.6 8 -2 4|h .1 -4 14 28,.2 20 4 26,.5 22 0 26,.82 23 0 28,.92 23 -2 36,1.02 14 -12 42,1.22 12 4 36,1.46 9 12 40,1.52 1 13 38,1.6 3 13 32|b .1 128 10,.2 20 2,.5 2 0,.82 2 4,.92 0 22,1.02 -50 40,1.26 10 60,1.46 12 76,1.52 150 54,1.6 158 38"
                     + "|y .1 60,.2 20,.36 -180,.5 -430,.66 -740,.82 -1010,.92 -1082,1.04 -1122,1.26 -1076,1.6 -1058|w .1 28,.24 -8,.82 -12,.94 -24,1.06 -32,1.26 0,1.6 16|n .1 4,.24 -6,.82 -14,.94 18,1.06 22,1.26 6,1.6 4|p .2 -6,.8 -12,.92 4,1.14 0|c .1 9,.22 8,.78 9,.92 8,1.08 9,1.6 4"
                     + "|R .1 -11 10 0,.3 -4 12 2,.8 -4 12 2,.94 13 9 0,1.28 11 9 0,1.6 -9 9 0|L .1 11 -7 0,.3 7 -10 2,.8 7 -10 2,.94 -8 -9 0,1.38 -6 -8 0,1.6 10 -6 0|e .14 0,.17 1,.92 1,1.0 0" } },
        };

        /// The lists, played into each other.
        static readonly Dictionary<string, string> Shows = new Dictionary<string, string> {
            { "show-slam", "hurl crescent ricochet skyfall slam" }, { "show-god", "hurl crescent ricochet skyfall god" }, { "show-bolt", "hurl crescent ricochet skyfall bolt" }, { "show-storm", "hurl crescent ricochet skyfall storm" },
            { "a-slam", "slam" }, { "a-god", "god" }, { "a-bolt", "bolt" }, { "a-storm", "storm" }, { "chain", "hurl crescent ricochet skyfall" },
        };
        /// The chain builder's clips: a move cut out of the list it belongs in (so the chain as it is plays without a seam), or, for one that isn't in it, out of the moves before it.
        static readonly Dictionary<string, string> Cuts = new Dictionary<string, string> {
            { "c-hurl", "chain:0" }, { "c-crescent", "chain:1" }, { "c-ricochet", "chain:2" }, { "c-skyfall", "chain:3" }, { "c-tether", "hurl crescent tether:2" },
        };
        public static float From, To;  // the part of the list a clip shows (s)

        static LightMock m; static List<Vector3> home, ends;  // where each enemy walks back to, and where it will be once every blow has run out
        static readonly Dictionary<int, int> walks = new Dictionary<int, int>(); static readonly List<Vector3> stun = new List<Vector3>();
        static readonly List<KeyValuePair<float, string>> said = new List<KeyValuePair<float, string>>(); static readonly List<Vector4> moved = new List<Vector4>();
        static readonly List<Flight> flights = new List<Flight>(); static readonly List<Action<ArenaApp, bool>> fx = new List<Action<ArenaApp, bool>>(); static readonly List<Action<ArenaApp>> floor = new List<Action<ArenaApp>>();
        static ArenaApp.KtClip body; const float U = 1.04f; public const float Held = 1.7f, Grip = 14f;  // (px a unit of the figure's; the hammer in hand, px a unit of its own; how far its middle is ahead of the right hand)
        static Vector3 V(float x, float y, float z = 0f) => new Vector3(x, y, z);
        static float S(float t, float a, float b) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }
        public static bool Stunned(int k, float t) { foreach (var s in stun) if ((int)s.x == k && t >= s.y && t < s.z) return true; return false; }
        public static string Say(float t) { string s = ""; foreach (var k in said) if (t >= k.Key) s = k.Value; return s; }
        public static bool Bare(float t) { foreach (var f in flights) if (!f.Echo && t >= f.T0 && t < f.T1 + 0.0005f) return true; return gone.Any(g => t >= g.x && t < g.y); }
        static readonly List<Vector2> gone = new List<Vector2>();
        /// The camera keeps up with him, a little late.
        public static float Eye(float t) { float e = 0f; for (int i = 0; i < 12; i++) e += m.Base(t - 0.02f * i).x; return e / 12f; }

        public static LightMock Of(string id)
        {
            int only = -1; if (Cuts.TryGetValue(id, out var cut)) { id = cut.Split(':')[0]; only = int.Parse(cut.Split(':')[1]); }
            bool listed = Shows.TryGetValue(id, out var line), show = listed && only < 0; var ids = (listed ? line : id).Split(' ');
            m = new LightMock { Glow = t => 0f }; walks.Clear(); fx.Clear(); floor.Clear(); moved.Clear(); said.Clear(); stun.Clear(); flights.Clear(); gone.Clear();
            foreach (var p in Near) m.Foes.Add(new LightMock.Foe { Stand = V(p.x + Gap, p.y) });
            home = m.Foes.Select(f => f.Stand).ToList(); ends = home.ToList();
            // the body: each move's keys laid after the last one's, from where that one had got to
            float lead = show ? 0.35f : 0f, at = lead; var starts = new List<float>(); var keys = new Dictionary<char, List<float[]>>();
            foreach (var g in Parse(Guard, true)) { keys[g.Key] = new List<float[]> { g.Value[0], Copy(g.Value[0], lead) }; }
            for (int i = 0; i < ids.Length; i++)
            {
                var mv = Moves[ids[i]]; starts.Add(at); Lay(keys, Parse(mv.Body, false), at, mv.Len, Parse(Guard, true)); at += mv.Len;
                if (show) said.Add(new KeyValuePair<float, string>(starts[i], mv.Alt ? "ALT  " + mv.Name.ToUpperInvariant() : mv.Name));
            }
            float back = show ? 0.3f : 0.14f; var rest = Parse(Guard, true); foreach (var g in rest) g.Value[0] = Copy(g.Value[0], back);
            Lay(keys, rest, at, back + (show ? 0.4f : 0f), rest); m.Len = at + back + (show ? 0.4f : 0f);
            From = only < 0 ? 0f : starts[only]; To = only < 0 ? m.Len : only + 1 < ids.Length ? starts[only + 1] : m.Len;
            foreach (var k in keys.Values) k.Add(Copy(k[k.Count - 1], m.Len + 9f));  // (past its last key the game would take it back to its own guard)
            keys['B'] = keys['y'].Select(k => new[] { k[0], k[1], 0f }).ToList();     // (the left hand goes round with the body)
            m.Body = Text(keys); body = new ArenaApp.KtClip(m.Body);
            m.Base = t => { float x = 0f; foreach (var s in moved) x += s.z * S(t, s.x, s.x + s.y); return V(x, 0f); };
            for (int i = 0; i < ids.Length; i++) Moves[ids[i]].Do(starts[i]);
            m.Fx = (app, glow) => { foreach (var f in flights) if (ArenaApp.LkT >= f.T0 && ArenaApp.LkT < f.T1) Draw(app, f, glow); foreach (var f in fx) f(app, glow); };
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
        static void Lay(Dictionary<char, List<float[]>> keys, Dictionary<char, List<float[]>> mine, float at, float len, Dictionary<char, List<float[]>> guard)
        {
            foreach (char c in keys.Keys.ToList())
            {
                var list = keys[c]; int wide = list[0].Length - 1; var was = new ArenaApp.KtClip(Text(new Dictionary<char, List<float[]>> { { c, list } })); int ch = "hhhbbglllyprucnwsRRRLLLeBBE".IndexOf(c);
                var now = new float[wide + 1]; now[0] = at; for (int i = 0; i < wide; i++) now[i + 1] = was.At(ch + i, at, 0f);
                list.RemoveAll(k => k[0] >= at - 1e-4f); list.Add(Copy(now, at - 0.0002f));
                var next = mine.TryGetValue(c, out var own) ? own : guard[c].Select(k => Copy(k, 0.14f)).ToList();
                if (c == 'y' || c == 'b' || c == 'E') now[1] -= 360f * Mathf.Round((now[1] - next[0][1]) / 360f);
                list.Add(Copy(now, at)); foreach (var k in next) list.Add(Copy(k, at + k[0]));
            }
        }

        // ---- Where things are ----
        static void Step(float t, float dur, float x) => moved.Add(new Vector4(t, dur, x, 0f));
        static Vector3 Later(float t) => m.Base(t);
        static float Bearing(float t) => body.At(9, t, 0f) + body.At(3, t, 0f);  // (the way the hammer points, from the aim: deg)
        static Vector3 Along(float t, float far)
        {
            float y = body.At(9, t, 0f) * Mathf.Deg2Rad, g = Bearing(t) * Mathf.Deg2Rad, up = body.At(4, t, 0f) * Mathf.Deg2Rad, hx = body.At(0, t, 0f) * U, hy = body.At(1, t, 0f) * U, c = Mathf.Cos(up) * far;
            return m.Base(t) + V(hx * Mathf.Cos(y) - hy * Mathf.Sin(y) + c * Mathf.Cos(g), hx * Mathf.Sin(y) + hy * Mathf.Cos(y) + c * Mathf.Sin(g), (body.At(2, t, 0f) + body.At(12, t, 0f)) * U + Mathf.Sin(up) * far);
        }
        /// The middle of the hammer as he holds it; its head; the hand alone.
        static Vector3 Hand(float t) => Along(t, Grip * Held); static Vector3 Head(float t) => Along(t, (Grip + 16f) * Held); static Vector3 HandNow() => Along(ArenaApp.LkT, 0f);
        static Vector3 Foe(int k, float t, float z) { var p = m.Foes[k].At(t); return V(p.x, p.y, p.z + z); }
        static List<int> Ordered(float t) => Enumerable.Range(0, m.Foes.Count).OrderBy(k => m.Foes[k].At(t).x).ToList();

        // ---- The hammer in the air ----
        static void Free(float a, float b, int spin, float turns, float from, float to, Func<float, Vector3> at, float size = 1.9f) => flights.Add(new Flight { T0 = a, T1 = b, Spin = spin, Turns = turns, From = from, To = to, At = at, Size = size });
        static void Fly(float a, float b, int spin, float turns, float from, float to, Vector3 p, Func<float, Vector3> q) { var end = q(b); Free(a, b, spin, turns, from, to, t => Vector3.Lerp(p, end, (t - a) / (b - a))); }
        /// Back to his hand from an enemy, over `high`.
        static void Back(float a, float b, int k, int spin, float turns, float high) { var p = Foe(k, a, 26f); var q = Hand(b); Free(a, b, spin, -turns, 20f, body.At(4, b, 0f), t => { float u = S(t, a - 0.05f, b + 0.1f); float w = (t - a) / (b - a); u = Mathf.Lerp(w * w, w, 0.45f); return Vector3.Lerp(p, q, u) + V(0f, 0f, high * 0.6f * Mathf.Sin(MathX.Pi * u)); }); }
        static void Pose(Flight f, float t, out Vector3 at, out Vector3 x, out Vector3 y)
        {
            float u = (t - f.T0) / (f.T1 - f.T0); at = f.At(t); Vector3 go = f.At(Mathf.Min(f.T1, t + 0.004f)) - f.At(Mathf.Max(f.T0, t - 0.004f)); go.z = 0f; go = go.magnitude < 0.01f ? V(1f, 0f) : go.normalized; if (go.x < 0f && f.Spin == 0) go = -go;
            float g = (Mathf.Lerp(f.From, f.To, u) - 360f * f.Turns * u) * Mathf.Deg2Rad, c = Mathf.Cos(g), s = Mathf.Sin(g); Vector3 side = V(-go.y, go.x);
            if (f.Spin == 1) { x = V(c, s, 0.06f).normalized; y = V(-s, c); return; }
            if (f.Spin == 2) { Vector3 d = at - Later(t); d.z = 0f; x = (d.normalized + V(0f, 0f, 0.05f)).normalized; y = Vector3.Cross(Vector3.forward, x).normalized; return; }
            if (f.Spin == 3) { x = V(0.1f, 0.04f, -1f).normalized; y = V(0f, 1f); return; }  // (head down)
            x = (go * c + V(0f, 0f, s) + side * 0.12f).normalized; y = Vector3.Cross(x, side).normalized;
        }
        static void Draw(ArenaApp app, Flight f, bool glow)
        {
            float t = ArenaApp.LkT; Pose(f, t, out var at, out var x, out var y); app.StFlying(at, x, y, f.Size * (f.Grow == null ? 1f : Mathf.Max(0.01f, f.Grow(t))), glow);
            Vector3 was = at; for (int i = 1; i <= 9; i++) { float s = t - 0.011f * i; if (s < f.T0) break; var p = f.At(s); app.StTrail(was, p, 1f - i / 10f, i, glow); was = p; }
            if (f.Spin == 1 || f.Spin == 0) for (int e = -1; e <= 1; e += 2) { Vector3 w = at + x * (15f * f.Size); for (int i = 1; i <= 6; i++) { float s = t - 0.007f * i; if (s < f.T0) break; Pose(f, s, out var a2, out var x2, out _); var p = a2 + x2 * (15f * f.Size); app.StRim(w, p, 1f - i / 7f, glow); w = p; } }
        }
        /// Everyone the flying hammer passes within `r`, once (and again on its way back).
        static void Mow(float a, float b, float r, float push, float up, float stunned)
        {
            var last = new Dictionary<int, float>(); int n = 0;
            for (float t = a; t < b; t += 0.002f) { Vector3 p = Vector3.zero, q = Vector3.zero; foreach (var f in flights) if (t >= f.T0 && t < f.T1) { p = f.At(t); q = f.At(Mathf.Max(f.T0, t - 0.004f)); }
                for (int k = 0; k < m.Foes.Count; k++) { if (last.TryGetValue(k, out float l) && t - l < 0.2f) continue; Vector3 d = m.Foes[k].At(t) - p; d.z = 0f; if (d.magnitude > r) continue; last[k] = t; Vector3 go = p - q; go.z = 0f; go = go.normalized; Hit(k, t, Mathf.Atan2(go.y, go.x), 0.95f, n == 0 ? 0.025f : 0.012f, n == 0 ? 3.5f : 2f); Blow(k, t, go * push, up, 0.3f, stunned); Strike(t, k, 22f); n++; } }
        }
        static void Rope(float a, float b) => fx.Add((app, glow) => { if (ArenaApp.LkT < a || ArenaApp.LkT >= b) return; foreach (var f in flights) if (ArenaApp.LkT >= f.T0 && ArenaApp.LkT < f.T1) app.StBolt(HandNow(), f.At(ArenaApp.LkT), 2.4f, 7f, 1f, (int)(ArenaApp.LkReal * 30f) * 31, glow); });

        // ---- What a move does ----
        static void Hit(int k, float t, float dir, float size, float stop, float shake) { var p = m.Foes[k].At(t); m.Hits.Add(new LightMock.Hit { T = t, At = V(p.x - 5f, p.y, p.z + 26f), Size = size, Dir = dir, Stop = stop, Shake = shake }); }
        static void Shake(float t, float shake, float stop = 0f) => m.Hits.Add(new LightMock.Hit { T = t, At = V(-9000f, 0f), Size = 0.01f, Stop = stop, Shake = shake });
        static void Smash(int k, float t, float push, float up, float stunned, float size, float stop, float shake) { Hit(k, t, 0f, size, stop, shake); Blow(k, t, V(push, 0f), up, 0.34f, stunned); }

        /// An enemy knocked `go`, `up` off its feet, stunned; then it walks back to where it stood (`stays`: this is where it stands now).
        static void Blow(int k, float t, Vector3 go, float up, float dur, float stunned, bool stays = false)
        {
            var f = m.Foes[k];
            if (walks.TryGetValue(k, out int w))  // (still on its way back: it stops where it has got to)
            {
                var b = f.Blows[w]; float u = Mathf.Clamp01((t - b.T) / b.Dur), o = 1f - (1f - u) * (1f - u); Vector3 rest = b.Go * (1f - o); ends[k] -= rest; go += stays ? rest : Vector3.zero;
                b.Go = b.Go * o; b.Dur = Mathf.Max(0.001f, Mathf.Min(b.Dur, t - b.T)); f.Blows[w] = b; walks.Remove(k);
            }
            f.Blows.Add(new LightMock.Blow { T = t, Dur = dur, Go = go, Up = up }); f.Struck.Add(t); ends[k] += go; if (stunned > 0f) stun.Add(V(k, t + dur * 0.8f, t + dur + stunned));
            fx.Add((app, glow) => app.StCharged(() => Foe(k, ArenaApp.LkT, 0f), t, k, glow));
            if (stays) { home[k] = ends[k]; return; }
            Vector3 d = home[k] - ends[k]; if (d.magnitude < 1f) return; f.Blows.Add(new LightMock.Blow { T = t + dur + stunned * 0.6f + 0.05f, Dur = 0.35f + d.magnitude / 90f, Go = d }); walks[k] = f.Blows.Count - 1; ends[k] = home[k];
        }

        /// The head swung round: everyone it crosses within `r` is struck as it gets to them.
        static void Cut(float a, float b, float r, float push, float up, float stunned = 0f, bool heavy = false)
        {
            var left = Enumerable.Range(0, m.Foes.Count).ToList(); int n = 0; float last = Bearing(a);
            for (float t = a; t <= b; t += 0.002f)
            {
                float now = Bearing(t), turn = now - last; if (Mathf.Abs(turn) < 0.01f) { last = now; continue; }
                foreach (int k in left.ToList())
                {
                    Vector3 d = m.Foes[k].At(t) - m.Base(t); if (d.x * d.x + d.y * d.y > r * r) continue; float off = Mathf.Repeat(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - last + 180f, 360f) - 180f;
                    if (Mathf.Abs(turn) > 90f || off * turn < 0f || Mathf.Abs(off) > Mathf.Abs(turn)) continue;
                    left.Remove(k); d.z = 0f; Vector3 o = d.normalized, side = V(-o.y, o.x) * Mathf.Sign(turn);
                    Hit(k, t, Mathf.Atan2(side.y, side.x), heavy ? 1.3f : 1.05f, n == 0 ? (heavy ? 0.08f : 0.05f) : heavy ? 0.016f : 0.01f, n == 0 ? (heavy ? 7f : 4.5f) : 1.5f); n++;
                    Blow(k, t, o * push + side * (push * 0.4f), up, heavy ? 0.5f : 0.28f, stunned);
                }
                last = now;
            }
        }
        /// A cone ahead (half its width in degrees): thrown up.
        static void Fan(float t, float r, float deg, float push, float up, float stunned, float stop, float shake)
        {
            int n = 0; foreach (int k in Ordered(t)) { Vector3 d = m.Foes[k].At(t) - m.Base(t); d.z = 0f; if (d.magnitude > r || Mathf.Abs(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg) > deg) continue; float at = t + 0.0004f * d.magnitude; Hit(k, at, 0f, 1.1f, n == 0 ? stop : 0.008f, n == 0 ? shake : 1f); Blow(k, at, d.normalized * push, up, 0.62f, stunned); n++; }
        }
        /// Everyone within `r` of `c` thrown out from it, as the wave gets to them.
        static void Blast(float t, Func<Vector3> c, float r, float push, float up, float stunned, float stop, float shake, float dur = 0f)
        {
            Shake(t, shake, stop); Vector3 o = c(); foreach (int k in Ordered(t)) { Vector3 d = m.Foes[k].At(t) - o; d.z = 0f; if (d.magnitude > r + 8f) continue; float at = t + 0.002f + 0.0009f * d.magnitude; Vector3 w = (d + V(24f, 0f)).normalized; Hit(k, at, Mathf.Atan2(w.y, w.x), 1f, 0.004f, 1f); Blow(k, at, w * (push * (1f - 0.4f * d.magnitude / (r + 8f))), up * (1f - 0.45f * d.magnitude / (r + 8f)), dur > 0f ? dur : up > 20f ? 0.5f : 0.26f, stunned); }
        }
        /// Whirlstorm: they're dragged round with him, and go with the hammer when he lets go.
        static void Drag(float a, float b, float go, float turns, float past)
        {
            for (int k = 0; k < m.Foes.Count; k++)
            {
                var f = m.Foes[k]; float from = a + 0.05f + 0.02f * k; Vector3 p = f.At(from), c = m.Base(from), d = p - c; d.z = 0f; float r = d.magnitude, g = Mathf.Atan2(d.y, d.x); Vector3 was = p; const int N = 36;
                for (int i = 1; i <= N; i++) { float t0 = Mathf.Lerp(from, b, (i - 1f) / N), t1 = Mathf.Lerp(from, b, i / (float)N), u = i / (float)N, h = g - MathX.Tau * turns * Mathf.Pow(u, 1.6f), rr = Mathf.Lerp(r, 84f + 5f * k, S(u, 0f, 0.42f)); Vector3 q = c + V(Mathf.Cos(h) * rr, Mathf.Sin(h) * rr); f.Blows.Add(new LightMock.Blow { T = t0, Dur = t1 - t0, Go = q - was, Up = 5f }); ends[k] += q - was; was = q; }
                Hit(k, from, -1.57f, 0.7f, 0.006f, 1.5f); f.Struck.Add(from); walks.Remove(k); int j = k; fx.Add((app, glow) => app.StCharged(() => Foe(j, ArenaApp.LkT, 0f), from, j, glow)); fx.Add((app, glow) => { if (ArenaApp.LkT > from && ArenaApp.LkT < b && j % 2 == 0) app.StBolt(Head(ArenaApp.LkT), Foe(j, ArenaApp.LkT, 24f), 1.8f, 7f, 0.8f, (int)(ArenaApp.LkReal * 26f) * 17 + j, glow); });
                Vector3 to = c + V(Near[k].x + Gap + past, Near[k].y); Hit(k, go + 0.004f * k, 0f, 0.9f, k == 0 ? 0.07f : 0.004f, 1.5f); Blow(k, go + 0.004f * k, to - ends[k], 30f, 0.5f, 0.6f, true);
            }
        }

        // ---- The storm ----
        static void Bolt(float t, float life, float wide, Func<Vector3> a, Func<Vector3> b) => fx.Add((app, glow) => { float age = ArenaApp.StAge(t); if (age < 0f || age > life) return; app.StBolt(a(), b(), wide, 9f, 1f - age / life, (int)(t * 977f) + (int)(age * 24f) * 53, glow); });
        static void Fork(float t, int a, int b) { Bolt(t, 0.24f, 2.4f, () => Foe(a, ArenaApp.LkT, 26f), () => Foe(b, ArenaApp.LkT, 24f)); m.Foes[b].Struck.Add(t); fx.Add((app, glow) => app.StCharged(() => Foe(b, ArenaApp.LkT, 0f), t, b, glow)); }
        static void Strike(float t, int k, float r) { var p = Foe(k, t, 24f); fx.Add((app, glow) => app.StFlash(p, r, t, glow)); }
        static void Sky(float t, Func<Vector3> c, float r) => fx.Add((app, glow) => app.StSky(c(), r, t, glow));
        static void Column(float t, Func<Vector3> c, float r) => fx.Add((app, glow) => app.StColumn(c(), r, t, glow));
        static void Wave(float t, Func<Vector3> c, float r) => fx.Add((app, glow) => app.StWave(c(), r, t, glow));
        static void Cloud(float a, float b, Func<Vector3> c, float r) => fx.Add((app, glow) => app.StCloud(c(), r, a, b, glow));
        static void Mark(float a, float b, Func<Vector3> c, float r) => fx.Add((app, glow) => app.StMark(c(), r, a, b, glow));
        static void Crater(float t, Func<Vector3> c, float r) => floor.Add(app => app.StCrater(c(), r, t));
        /// Sparks and dust under the head, all along its path; a furrow of light ahead (Ground2).
        static void Ground(float a, float b) => fx.Add((app, glow) => { for (int i = 0; i < 14; i++) { float t = a + (b - a) * i / 14f; Vector3 p; if (Bare(t)) { var f = flights.First(q => t >= q.T0 - 0.01f); foreach (var q in flights) if (t >= q.T0 && t < q.T1) f = q; p = f.At(Mathf.Clamp(t, f.T0, f.T1)); } else p = Head(t); p.z = 2f; app.StPuff(p, t, i, glow); } });
        static void Ground2(float t, float a, float b) => floor.Add(app => app.StCrack(Later(t) + V(a, 0f), Later(t) + V(b, 0f), t));
        static void Wake(float a, float b) => fx.Add((app, glow) => { for (int i = 0; i < 12; i++) { float t = Mathf.Lerp(a, b, i / 12f); app.StPuff(Later(t) + V(0f, i % 2 == 0 ? 9f : -9f, 20f), t, i, glow); } if (ArenaApp.LkT < a || ArenaApp.LkT > b + 0.1f) return; float now = ArenaApp.LkT; for (int k = -1; k <= 1; k++) for (int i = 1; i <= 7; i++) { float t0 = Mathf.Max(a, now - 0.02f * i), t1 = Mathf.Max(a, now - 0.02f * (i - 1)); if (t1 > t0) app.StRim(Later(t0) + V(-4f, 11f * k, 34f), Later(t1) + V(-4f, 11f * k, 34f), 1f - i / 8f, glow); } });
        static void Skid(float t) => fx.Add((app, glow) => { for (int i = 0; i < 9; i++) app.StPuff(Later(t - 0.1f + 0.02f * i) + V(8f, i % 2 == 0 ? 9f : -9f, 2f), t - 0.02f + 0.015f * i, i, glow); });
    }

    public partial class ArenaApp
    {
        static KmSet stSet; static LightMock stOf;
        static readonly Rgba StDust = new Rgba(0.46f, 0.52f, 0.64f), StStone = new Rgba(0.3f, 0.34f, 0.42f), StCore = new Rgba(0.95f, 0.98f, 1f);
        public static void StPaint() { LkGold = HammerBlue; LkWarm = HammerHot; LkDeep = new Rgba(0.22f, 0.42f, 0.95f); }  // (the borrowed stage's gold is a storm's blue here)
        public static float StAge(float t) => LkAge(t);
        static bool StOn(Player p) => LkNow != null && p != null && p.Weapon != null && p.Weapon.Id == WeaponId.StormHammer;

        /// The Storm Hammer's clips while the mockup plays: its guard and the whole list as one move.
        static KmSet StSets(Player p)
        {
            if (!StOn(p)) return null;
            if (stOf != LkNow) { stOf = LkNow; stSet = new KmSet("c 0 4|n 0 6|w 0 16|R 0 -9 9|L 0 10 -6", "!" + LkNow.Body) { OneHand = true, Slip = 4f, Wide = 46f, Light = new Rgba(0.72f, 0.88f, 1f), Deep = new Rgba(0.16f, 0.36f, 0.95f), Rare = HammerHot }; }
            return stSet;
        }
        static bool StMove(Player p, ref KmMove o) { if (!StOn(p)) return false; o.Clip = 1; o.T = LkT; o.By = LkNow; o.Into = 0.001f; return true; }

        /// The hammer flat ahead, a hand on it and one by its side: the clip has the rest. Only the hands while it's in the air.
        bool StHold(Player p)
        {
            if (!StOn(p)) return false;
            if (!WpPose(p.Disp, 1f, "StormHammer", p)) return true;
            V2 dir = V2.FromAngle(p.Aim), side = new V2(-dir.Y, dir.X), hR = p.Disp + dir * 14f + side * 6f, hL = p.Disp + dir * 9f - side * 10f; bool bare = StormMocks.Bare(LkT); const float k = StormMocks.Held;
            WpAdd("StormHammer", hR + dir * (StormMocks.Grip * k), dir, bare ? 0.001f : k); wpHot = HammerBlue.Mix(Rgba.White, 0.5f + 0.25f * Mathf.Sin(LkReal * 40f)).WithAlpha(1f); WpAdd("StormRunes", hR + dir * (StormMocks.Grip * k), dir, bare ? 0.001f : k); wpHot = default(Rgba);
            WpArm(1, hR, dir); WpArm(-1, hL, dir); WpDone(); return true;
        }

        /// The hammer by itself: its middle at `at` (px from where the clip began), its haft along `x`, the face that strikes along `y`.
        public void StFlying(Vector3 at, Vector3 x, Vector3 y, float size, bool glow)
        {
            Vector3 w = LkAt(at); V2 c = Lk2(w), flat = new V2(x.x, x.y);
            if (!glow) { wpHot = default(Rgba); WpLoose("StormHammer", c, flat.Angle, w.z, 1f, size, HammerRoll(new HammerHold { X = x, Y = y }), x.z / Mathf.Max(0.01f, flat.Length), "StormRunes", 0f, null, HammerBlue.Mix(Rgba.White, 0.55f + 0.25f * Mathf.Sin(LkReal * 40f)).WithAlpha(1f)); }
            if (at.z > 220f) return; Vector3 h = w + x * (16f * size); EfBegin(Lk2(h), h.z);
            if (glow) EfPuff(Lk2(h), h.z, 15f * size, HammerBlue.WithAlpha(0.3f));
            else { int f = (int)(LkReal * 26f); for (int i = 0; i < 4; i++) { Vector3 d = new Vector3(EfNoise(f * 7 + i), EfNoise(f * 11 + i), EfNoise(f * 13 + i)).normalized; EfBolt(h + d * (7f * size), h + d * (17f * size), 1.1f, 4f, HammerBlue.WithAlpha(0.35f), StCore, f * 31 + i, 3); } }
            EfEnd();
        }
        /// The storm it drags: cloud and a thread of light.
        public void StTrail(Vector3 a, Vector3 b, float k, int i, bool glow)
        {
            Vector3 p = LkAt(a), q = LkAt(b); if (q.z > 260f) return; EfBegin(Lk2(q), q.z);
            if (glow) EfBar(p, q, 17f * k, 15f * k, HammerBlue.WithAlpha(0.3f * k), HammerBlue.WithAlpha(0.26f * k));
            else { EfBar(p, q, 9f * k, 8f * k, LkDeep.WithAlpha(0.5f * k), LkDeep.WithAlpha(0.4f * k)); EfBar(p, q, 3f * k, 2.6f * k, HammerHot.WithAlpha(0.9f * k), HammerHot.WithAlpha(0.8f * k)); if (i % 2 == 0) EfPuff(Lk2(q), q.z, 7f + 1.6f * i, new Rgba(0.27f, 0.35f, 0.59f, 0.26f * k)); }
            EfEnd();
        }
        public void StRim(Vector3 a, Vector3 b, float k, bool glow)
        {
            Vector3 p = LkAt(a), q = LkAt(b); EfBegin(Lk2(q), q.z); EfBar(p, q, (glow ? 9f : 4f) * k, (glow ? 9f : 4f) * k, (glow ? HammerBlue : HammerHot).WithAlpha((glow ? 0.25f : 0.6f) * k), (glow ? HammerBlue : HammerHot).WithAlpha((glow ? 0.25f : 0.6f) * k)); EfEnd();
        }
        public void StBolt(Vector3 a, Vector3 b, float wide, float jag, float k, int seed, bool glow)
        {
            Vector3 p = LkAt(a), q = LkAt(b); int n = Mathf.Clamp(Mathf.RoundToInt((q - p).magnitude / 13f), 3, 16); EfBegin(new V2((p.x + q.x) * 0.5f, (p.y + q.y) * 0.5f), 24f);
            EfBolt(p, q, (glow ? wide * 2f : wide) * k, jag, HammerBlue.WithAlpha((glow ? 0.2f : 0.4f) * k), (glow ? HammerBlue.WithAlpha(0.35f * k) : StCore.WithAlpha(k)), seed, n); EfEnd();
        }
        /// An enemy left charged: threads jumping over it.
        public void StCharged(Func<Vector3> at, float t, int k, bool glow)
        {
            float a = LkAge(t); if (glow || a < 0f || a > 0.55f) return; int f = (int)(a * 22f); if (f % 3 == 2) return; Vector3 w = LkAt(at()); EfBegin(Lk2(w), w.z + 20f); float fade = 1f - a / 0.55f;
            for (int i = 0; i < 2; i++) { float g = EfNoise(f * 17 + i * 5 + k) * 3.1f, h = g + 1.3f; EfBolt(w + new Vector3(Mathf.Cos(g) * 13f, Mathf.Sin(g) * 13f, 10f + 10f * i), w + new Vector3(Mathf.Cos(h) * 13f, Mathf.Sin(h) * 13f, 30f + 8f * i), 1.1f, 5f, HammerBlue.WithAlpha(0.35f * fade), StCore.WithAlpha(fade), f * 37 + i + k * 3, 4); }
            EfEnd();
        }
        /// A crack of light where it lands on one of them.
        public void StFlash(Vector3 px, float r, float t, bool glow)
        {
            float a = LkAge(t); if (a < 0f || a > 0.26f) return; float u = a / 0.26f, fade = 1f - u; Vector3 w = LkAt(px); V2 c = Lk2(w); EfBegin(c, w.z); int f = (int)(a * 30f);
            if (glow) EfPuff(c, w.z, r * (0.7f + 0.5f * u), HammerBlue.WithAlpha(0.5f * fade)); else for (int i = 0; i < 5; i++) { float g = i * MathX.Tau / 5f + t * 91f; Vector3 d = new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0.5f * EfNoise(i * 3 + f)); EfBolt(w + d * (r * 0.2f), w + d * (r * (0.6f + 0.8f * u)), 1.9f * fade, 5f, HammerBlue.WithAlpha(0.4f * fade), StCore.WithAlpha(fade), f * 29 + i, 4); }
            EfEnd();
        }
        /// A bolt out of the sky.
        public void StSky(Vector3 px, float r, float t, bool glow)
        {
            float a = LkAge(t); if (a < 0f || a > 0.34f) return; float fade = 1f - a / 0.34f; Vector3 w = LkAt(px); V2 c = Lk2(w); int f = (int)(a * 20f); EfBegin(c, w.z + 30f);
            Vector3 top = w + new Vector3(26f, -18f, 430f);
            if (glow) { EfBolt(top, w, 9f * fade, 16f, HammerBlue.WithAlpha(0.2f * fade), HammerBlue.WithAlpha(0.3f * fade), (int)(t * 311f) + f, 14); if (r > 0f) EfPuff(c, w.z + 6f, r * 1.1f, HammerBlue.WithAlpha(0.45f * fade)); EfEnd(); return; }
            EfBolt(top, w, 4.2f * fade, 16f, HammerBlue.WithAlpha(0.45f * fade), StCore.WithAlpha(fade), (int)(t * 311f) + f, 14); EfBolt(top + new Vector3(30f, 20f, 0f), w, 1.8f * fade, 20f, HammerBlue.WithAlpha(0.3f * fade), StCore.WithAlpha(0.8f * fade), (int)(t * 173f) + f, 14);
            if (r > 0f) { float u = KnUp(Mathf.Clamp01(a / 0.26f)); EfWave(c, r * u, 10f * fade + 1f, HammerBlue.WithAlpha(0.9f * fade)); EfWave(c, r * 0.9f * u, 4f * fade + 1f, StCore.WithAlpha(0.9f * fade)); }
            EfEnd();
        }
        /// A column of it, thick enough to stand in.
        public void StColumn(Vector3 px, float r, float t, bool glow)
        {
            float a = LkAge(t); const float life = 0.42f; if (a < 0f || a > life) return; float u = a / life, thin = (1f - u) * (1f - u); V2 c = Lk2(LkAt(px)); int f = (int)(a * 24f); Vector3 bot = new Vector3(c.X, c.Y, 2f), top = new Vector3(c.X, c.Y, 460f); EfBegin(c, 40f);
            if (glow) { EfBar(bot, top, r * 1.5f * thin, r * thin, HammerBlue.WithAlpha(0.3f * thin), HammerBlue.WithAlpha(0f)); EfPuff(c, 10f, r * 1.2f, HammerBlue.WithAlpha(0.5f * thin)); EfEnd(); return; }
            EfBar(bot, top, r * 1.15f * thin, r * 0.8f * thin, LkDeep.WithAlpha(0.45f * thin), LkDeep.WithAlpha(0f)); EfBar(bot, top, r * 0.5f * thin, r * 0.3f * thin, HammerHot.WithAlpha(0.8f * thin), HammerHot.WithAlpha(0f)); EfBar(bot, top, r * 0.2f * thin, r * 0.14f * thin, Rgba.White.WithAlpha(thin), Rgba.White.WithAlpha(0.2f * thin));
            for (int i = 0; i < 4; i++) { float g = i * MathX.Pi / 2f + f; Vector3 o = new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0f) * (r * 0.6f); EfBolt(top + o, bot + o * 1.3f, 2.2f * (1f - u), 14f, HammerBlue.WithAlpha(0.4f * (1f - u)), StCore.WithAlpha(1f - u), f * 41 + i, 12); }
            EfEnd();
        }
        /// The shockwave: a low wall of light running out, threads crawling on it, dust and stone behind.
        public void StWave(Vector3 px, float r, float t, bool glow)
        {
            float a = LkAge(t), life = 0.34f + 0.0009f * r; if (a < 0f || a > 0.95f) return; V2 c = Lk2(LkAt(px)); int seed = (int)(t * 811f); float u = Mathf.Clamp01(a / life), fade = 1f - u, rr = r * KnUp(u); EfBegin(c, 6f);
            if (glow) { if (u < 1f) { EfWave(c, rr, 20f * fade + 2f, HammerBlue.WithAlpha(0.4f * fade), 56); EfPuff(c, 8f, r * 0.45f, HammerBlue.WithAlpha(0.45f * fade * fade)); } EfEnd(); return; }
            if (u < 1f)
            {
                EfWave(c, rr, 20f * fade + 3f, HammerBlue.WithAlpha(0.8f * fade), 56); EfWave(c, rr * 0.965f, 8f * fade + 1f, StCore.WithAlpha(0.95f * fade), 56); EfWave(c, rr * 0.6f, 8f * fade + 1f, LkDeep.WithAlpha(0.6f * fade), 44);
                int f = (int)(a * 28f), n = Mathf.Clamp((int)(r / 9f), 8, 26); for (int i = 0; i < n; i++) { float g = i * MathX.Tau / n + 0.3f * EfNoise(seed + f * 7 + i), h = g + 0.16f; V2 p = c + V2.FromAngle(g) * (rr * 0.98f), q = c + V2.FromAngle(h) * (rr * (i % 2 == 0 ? 1.1f : 0.84f)); EfBolt(new Vector3(p.X, p.Y, 5f), new Vector3(q.X, q.Y, 4f + 14f * fade), 1.5f * fade, 5f, HammerBlue.WithAlpha(0.35f * fade), StCore.WithAlpha(fade), seed + f * 3 + i, 4); }
            }
            for (int i = 0; i < 16; i++) { float g = i * MathX.Tau / 16f + 0.4f * EfNoise(seed + i * 5), v = Mathf.Clamp01(a / (0.6f + 0.2f * EfNoise(seed + i))); if (v < 1f) EfPuff(c + V2.FromAngle(g) * (r * 0.62f * (0.3f + 0.75f * KnUp(v))), 4f + 15f * v, 6f + 11f * v, StDust.WithAlpha(0.26f * (1f - v))); }
            for (int i = 0; i < 14; i++) { float g = i * 2.4f + seed, v = a / (0.5f + 0.15f * EfNoise(seed + i * 3)); if (v >= 1f) continue; float z = 3f + (56f + 30f * EfNoise(seed + i * 7)) * 4f * v * (1f - v); EfBall(c + V2.FromAngle(g) * (Mathf.Min(r, 130f) * (0.2f + 0.7f * v)), z, 2.8f * (1f - 0.5f * v), i % 4 == 0 ? HammerHot : StStone, 6); }
            EfEnd();
        }
        /// The clouds over where it will come down, flickering.
        public void StCloud(Vector3 px, float r, float from, float to, bool glow)
        {
            if (LkT < from || LkT > to || glow) return; float k = Mathf.Clamp01((LkT - from) / 0.2f) * Mathf.Clamp01((to - LkT) / 0.25f); V2 c = Lk2(LkAt(px)); int f = (int)(LkReal * 18f); bool lit = EfNoise(f * 7) > 0.2f; EfBegin(c, 190f);
            for (int i = 0; i < 11; i++) { float g = i * 2.4f + LkReal * 0.6f, d = r * (0.2f + 0.07f * i); EfPuff(c + V2.FromAngle(g) * d, 186f + 7f * EfNoise(i * 3), r * 0.4f, (lit && i % 3 == f % 3 ? new Rgba(0.5f, 0.65f, 0.95f) : new Rgba(0.2f, 0.25f, 0.38f)).WithAlpha(0.3f * k)); }
            if (lit) { float g = f * 1.7f; EfBolt(new Vector3(c.X + Mathf.Cos(g) * r * 0.7f, c.Y + Mathf.Sin(g) * r * 0.7f, 184f), new Vector3(c.X - Mathf.Cos(g) * r * 0.5f, c.Y - Mathf.Sin(g) * r * 0.5f, 180f), 1.6f * k, 12f, HammerBlue.WithAlpha(0.35f * k), StCore.WithAlpha(k), f * 13, 9); }
            EfEnd();
        }
        public void StMark(Vector3 px, float r, float from, float to, bool glow)
        {
            if (glow || LkT < from || LkT >= to) return; float u = (LkT - from) / (to - from); V2 c = Lk2(LkAt(px)); EfBegin(c, 3f); EfWave(c, r, 2.5f, HammerBlue.WithAlpha(0.35f + 0.4f * u), 56); EfWave(c, r * (1f - 0.85f * u), 4f, HammerHot.WithAlpha(0.3f + 0.5f * u), 48); EfEnd();
        }
        /// Under everyone: the floor scorched and split, its cracks alight and cooling.
        public void StCrater(Vector3 px, float r, float t)
        {
            float a = LkAge(t); if (a < 0f || a > 1.5f) return; V2 c = Lk2(LkAt(px)); int seed = (int)(t * 811f); float cool = Mathf.Clamp01(1f - (a - 0.9f) / 0.6f), grow = Mathf.Clamp01(a / 0.08f), hot = Mathf.Clamp01(1f - a / 0.8f); Circle(c, r * 0.36f * grow, new Rgba(0.03f, 0.04f, 0.08f, 0.6f * cool), 24);
            for (int i = 0; i < 9; i++)
            {
                float g = i * MathX.Tau / 9f + 0.3f * EfNoise(seed + i), len = r * (0.78f + 0.3f * EfNoise(seed + i * 5)) * grow; V2 was = c;
                for (int k = 1; k <= 4; k++) { V2 n = c + V2.FromAngle(g + 0.2f * EfNoise(seed + i * 9 + k)) * (len * k / 4f); float w = 1f - 0.7f * k / 4f; Line(was, n, 9f * w, HammerBlue.WithAlpha(0.2f * hot)); Line(was, n, 4.4f * w, new Rgba(0.03f, 0.04f, 0.07f, 0.85f * cool)); if (hot > 0f) Line(was, n, 1.8f * w, HammerHot.WithAlpha(hot)); was = n; }
            }
        }
        public void StCrack(Vector3 a, Vector3 b, float t)
        {
            float age = LkAge(t); if (age < 0f || age > 1f) return; V2 p = Lk2(LkAt(a)), q = Lk2(LkAt(b)), d = (q - p).Normalized(), n = new V2(-d.Y, d.X), was = p; float cool = Mathf.Clamp01(1f - (age - 0.5f) / 0.5f), grow = Mathf.Clamp01(age / 0.06f), hot = Mathf.Clamp01(1f - age / 0.5f); int seed = (int)(t * 313f); const int N = 8;
            for (int i = 1; i <= N && i <= N * grow + 0.01f; i++) { V2 at = p + (q - p) * (i / (float)N) + n * (i == N ? 0f : 5f * EfNoise(seed + i * 7)); float w = 6f * (1f - 0.6f * i / N); Line(was, at, w + 6f, HammerBlue.WithAlpha(0.25f * hot)); Line(was, at, w, new Rgba(0.03f, 0.04f, 0.07f, 0.85f * cool)); if (hot > 0f) Line(was, at, w * 0.35f, HammerHot.WithAlpha(hot)); was = at; }
        }
        public void StPuff(Vector3 px, float t, int i, bool glow)
        {
            float a = LkAge(t); if (glow || a < 0f || a > 0.45f) return; float v = a / 0.45f; V2 c = Lk2(LkAt(px)); EfBegin(c, px.z + 4f); EfPuff(c, px.z + 3f + 11f * v, 5f + 9f * v, StDust.WithAlpha(0.26f * (1f - v))); if (i % 2 == 0 && a < 0.2f) { Vector3 w = LkAt(px); EfBolt(w, w + new Vector3(18f * EfNoise(i * 7), 18f * EfNoise(i * 5), 16f), 1.2f, 4f, HammerBlue.WithAlpha(0.3f), StCore, i * 31 + (int)(a * 30f), 3); } EfEnd();
        }
    }
}
