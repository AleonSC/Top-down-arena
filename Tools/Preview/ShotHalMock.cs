using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// HALCLIP=<id>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d; halmock.sh runs it, 1 player): the Halberd's two-stance rework acted out by the real figure, weapon and enemies in the real
// arena (HalMocks below): a move (HalMocks.Moves) by itself, or a list of them in HalMocks.Shows played into each other (`show`: chain one, the switch, chain two, the switch back).
// A mockup: nothing is played by the game's rules; Docs/HalberdRework.md says what each move is. It borrows the Lightbringer mockup's stage (ShotLightMock.cs: LightMock, the hits, the shots).
// halmock.sh compiles copies of a few of the game's files that ask this one first, so the game has nothing of it.
static partial class Shot {
  static bool HalClip(string name, Action frame) {
    int altIn = 0;
    var env = Environment.GetEnvironmentVariable("HALCLIP"); if (env == null) return false;
    var inv = System.Globalization.CultureInfo.InvariantCulture; Func<string, string, string> var_ = (k, no) => Environment.GetEnvironmentVariable(k) ?? no;
    var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1;
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    var g = host.Game; g.Bot = false; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    bool real_ = q[0] == "game";  // the Halberd as it's built, played by the game itself: Reaper's chain, Hook, Pike's chain, Whirl, and a Sweep after it
    var m = HalMocks.Of(real_ ? "sweep" : q[0]); V2 home = new V2(600f, 520f);
    me.Kit = Kit.Knight; me.Role = Role.Tank; me.Stats = new Stats(); me.Def = Defs.Get(Role.Tank); me.Weapon = Defs.WeaponOf(WeaponId.Halberd); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f; me.Combo = 0;
    foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    var foes = new List<Enemy>(); Func<EnemyType, V2, Enemy> put = (type, at) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; return e; };
    foreach (var f in m.Foes) foes.Add(put(f.Type, home + LightMocks.XY(f.At(0f))));
    var far = put(EnemyType.Brute, new V2(1500f, 80f));
    float zoom = float.Parse(var_("LKZOOM", "2.25"), inv); V2 look = new V2(78f, -12f);
    int from = q.Length > 2 ? int.Parse(q[2]) : Mathf.RoundToInt(m.Real(HalMocks.From) * 60f), len = q.Length > 3 ? int.Parse(q[3]) : real_ ? 480 : Mathf.RoundToInt(m.Real(HalMocks.To) * 60f), n = 0;
    var steps = new List<string>(); var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(1275f, 5f, 0f); set("aimLine", false);
    var rattle = typeof(ArenaApp).GetMethod("Rattle", f2); float was = -1f;
    ArenaApp.LkHome = home; ArenaApp.LkNow = real_ ? null : m; if (real_) ArenaApp.LkLifts.Clear();
    for (int i = -30; i < len; i++) {
      float real = Mathf.Max(0f, i / 60f), t = m.Script(real); ArenaApp.LkT = t; ArenaApp.LkReal = real;
      if (real_) {
        int at = i; g.State = MatchState.Fighting; me.Hp = me.MaxHp; me.InvulnT = 9f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Bullets.Clear();
        foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
        // Fire held, and Alt as each chain ends
        if (i == -30) { altIn = 0; me.Combo = 0; me.HbStance = 0; }
        if (altIn == 0 && (me.Combo & 7) == 4 && me.FireCd <= 0.02f && i > 0) altIn = 1; else if (altIn == 1 && (me.Combo & 7) == 0) altIn = 0;
        bool alt = altIn == 1; HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(240f, 0f), Fire = at >= 20 && !alt, WeaponAction = alt };
        foreach (var e in foes) { e.FireT = 99f; e.Hp = e.MaxHp; }
        Step(host); me.InvulnT = 0f; me.Flash = 0f; me.Aim = 0f; far.Pos = far.Disp = new V2(1500f, 80f); far.FireT = 99f; foreach (var e in foes) e.Disp = e.Pos; me.Disp = me.Pos;
      } else {      g.State = MatchState.Fighting; me.Hp = me.MaxHp; me.InvulnT = 9f; me.FireCd = 1f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Bullets.Clear(); g.Effects.Clear(); g.Zones.Clear();
      foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
      HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(240f, 0f) };
      me.Pos = me.Disp = home + LightMocks.XY(m.Base(t));
      foreach (var e in foes) e.Pos = e.Disp = new V2(1500f, 860f);  // (out of its way while the game plays its frame)
      // the shake through ClipFeel's own path (Rattle), by the numbers the game would use (the hit-stop is Script's)
      if (i > 0) { foreach (var v in m.Hits) if (m.Real(v.T) > was && m.Real(v.T) <= real && v.Shake > 0f) rattle.Invoke(app, new object[] { v.Shake, 0.22f }); was = real; }
      Step(host); me.InvulnT = 0f; me.Flash = 0f; me.Aim = 0f; far.Pos = far.Disp = new V2(1500f, 80f); far.FireT = 99f;
      me.Pos = me.Disp = home + LightMocks.XY(m.Base(t)); g.Bullets.Clear();
      for (int k = 0; k < foes.Count; k++) {
        var e = foes[k]; var f = m.Foes[k]; var at = f.At(t); e.Pos = e.Disp = home + LightMocks.XY(at); e.Hp = e.MaxHp; e.FireT = 99f; e.FrozenT = e.FrostChillT = e.IceT = e.SlowT = 0f; e.StunT = HalMocks.Stunned(k, t) ? 0.2f : 0f; e.Flash = 0f;
        ArenaApp.LkLifts[e.Id] = at.z; e.AirFrom = 0f; e.AirMax = 0.6f; e.AirT = at.z > 3f ? 0.3f : 0f;
        foreach (float b in f.Struck) if (t >= b && real - m.Real(b) < 0.09f) e.Flash = 0.1f;
      }
      g.Effects.Clear(); g.Zones.Clear();
      foreach (var r in HalMocks.Rends) {  // the game's own Ground Rend, a segment at a time
        float age = t < r.T ? -1f : real - m.Real(r.T), dur = r.Delay + Game.RendBurst + Game.RendScar; if (age < 0f || age >= dur) continue;
        g.Effects.Add(new Effect { Kind = FxKind.HalberdRend, Pos = home + r.A, Pos2 = home + r.B, Color = Game.HbSpark, Radius = 77f + r.Delay, T = age, Dur = dur });
      }
      }
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); set("camZoom", zoom); set("camFocus", home + look - new V2(lean.X, -lean.Y)); set("trauma", 0f);
      if (i >= from && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(var_("LKLABEL", "0") == "1" ? t.ToString("0.00") : real_ ? "" : HalMocks.Say(t)); }
      else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    public static class HalMocks
    {
        /// A move: its body's keys from its own start (KnightMoves.cs's letters; no keys at 0: it begins from wherever the last one left it), s until the next may take over,
        /// the stance it begins in (and ends in, for a switch), and what it does.
        internal sealed class Move { public string Name, Body; public float Len, Rest; public int In, Out; public Action<float> Do = t => { }; }
        public struct Rend { public float T, Delay; public V2 A, B; }

        // The stances' guards. The Reaper trails the blade low behind its right; the Pike levels the point, hands far up the pole.
        static readonly string[] Guards = {
            "h -2 13 22|b 112 -5|g 34|y 38|c 6|n 8|w 16|s 2|u 0|p 0|r 0|R -10 10 0|L 11 -7 0|E 180|e 0",
            "h 3 11 25|b -22 0|g 88|y 22|c 7|n 6|w 14|s 0|u 0|p 0|r 0|R -15 8 0|L 14 -4 0|E 270|e 0" };
        static readonly string[] Stances = { "STANCE 1  REAPER", "STANCE 2  PIKE" };
        static readonly Vector2[][] Stage = {
            new[] { new Vector2(104f, -56f), new Vector2(150f, 6f), new Vector2(98f, 54f), new Vector2(176f, -44f), new Vector2(170f, 62f), new Vector2(84f, -4f) },
            new[] { new Vector2(84f, -4f), new Vector2(112f, 7f), new Vector2(140f, -7f), new Vector2(168f, 6f), new Vector2(196f, -4f), new Vector2(224f, 7f) } };

        static readonly Dictionary<string, Move> Moves = new Dictionary<string, Move> {
            // ---- Stance 1, Reaper: the whole pole's length, everyone in front or round you ----
            { "sweep", new Move { Name = "Sweep", Len = 0.42f, Do = t => { Step(t + 0.1f, 0.14f, 7f); Cut(t + 0.09f, t + 0.3f, 205f, 9f, 3f); },
                Body = "y .07 50,.17 6,.27 -32,.36 -42|b .07 118 2,.17 8 -2,.27 -38 2,.36 -50 9|h .07 -6 14 24,.15 15 8 22,.27 15 -6 23,.36 8 -10 25|g .07 34,.15 16,.27 14,.4 26"
                     + "|w .07 30,.17 4,.27 -24,.42 -24|n .07 2,.17 27,.27 26,.42 15|c .07 5,.17 10,.27 9,.42 6|s .07 7,.27 -8,.42 -4|R .07 -11 10 0,.13 2 12 5,.2 13 9 0|L .07 11 -7 0,.2 -9 -9 0|e .08 0,.1 1,.28 1,.34 0" } },
            { "return", new Move { Name = "Return Sweep", Len = 0.42f, Do = t => { Step(t + 0.1f, 0.14f, 6f); Cut(t + 0.09f, t + 0.3f, 205f, 9f, 3f); },
                Body = "E .08 360|y .08 -50,.18 -4,.28 36,.36 46|b .08 -56 12,.18 2 2,.28 42 -1,.38 70 -2|h .08 6 -12 27,.17 15 -2 24,.28 13 10 22,.38 3 13 22|g .08 26,.17 16,.28 14,.4 26"
                     + "|w .08 -32,.18 4,.28 28,.42 28|n .08 8,.18 26,.28 26,.42 16|c .08 7,.18 9,.28 10,.42 8|s .08 -7,.28 9,.42 4|R .1 11 9 0,.22 -8 10 0|L .08 -9 -9 0,.14 2 -12 5,.22 13 -8 0|e .09 0,.11 1,.29 1,.35 0" } },
            { "reap", new Move { Name = "Low Reap", Len = 0.6f, Do = t => { Step(t + 0.12f, 0.2f, 5f); Cut(t + 0.13f, t + 0.48f, 198f, 5f, 24f, 0.9f); Dust(t + 0.16f, t + 0.46f, 178f); },
                Body = "E .09 180|y .09 60,.2 -6,.3 -140,.4 -285,.48 -372,.6 -388|b .09 88 -2,.2 12 -7,.4 2 -8,.48 -18 -4,.6 -46 6|h .09 2 13 18,.2 17 2 13,.4 17 0 13,.6 7 -10 23|g .09 32,.2 12,.42 12,.6 26"
                     + "|w .09 24,.2 0,.4 -8,.6 -24|n .09 14,.2 28,.42 26,.6 14|c .09 12,.2 19,.42 18,.6 7|s .1 6,.4 -6,.6 -3|R .1 -9 10 0,.2 6 20 2,.34 2 21 2,.48 12 9 0|L .1 10 -7 0,.2 -2 -7 0,.48 -8 -9 0|e .12 0,.14 1,.46 1,.52 0" } },
            { "wheel", new Move { Name = "Reaping Wheel", Len = 1.0f, Do = t => { Step(t + 0.18f, 0.4f, 10f); Cut(t + 0.18f, t + 0.45f, 210f, 5f, 4f); Cut(t + 0.47f, t + 0.78f, 210f, 34f, 20f, 0.9f, true); Dust(t + 0.24f, t + 0.74f, 190f); Burst(t + 0.72f, 0f, 0f, 120f, 9f); },
                Body = "E .09 360,.78 360,1 540|y .1 -62,.24 10,.4 250,.56 500,.68 690,.76 742,1 758|b .1 -70 12,.24 -6 4,.4 0 3,.56 0 2,.68 8 -2,.8 58 -5,1 112 -5|h .1 0 -12 27,.24 18 0 29,.56 18 0 27,.68 16 6 18,.8 6 12 19,1 -2 13 22|g .1 30,.24 14,.68 10,.85 24,1 34"
                     + "|w .1 -40,.24 -14,.6 18,.76 30,1 16|n .1 12,.24 16,.56 18,.7 30,.8 24,1 8|c .1 12,.22 4,.5 2,.68 16,.82 14,1 6|u .17 0,.32 10,.54 10,.66 0|s .1 -8,.3 -12,.7 8,1 2|R .1 -8 9 0,.3 -6 12 6,.52 -4 12 6,.67 13 12 0,.85 13 12 0,1 -10 10 0|L .1 8 -8 0,.3 7 -8 5,.52 7 -8 5,.67 -9 -11 0,1 11 -7 0|e .14 0,.18 1,.72 1,.8 0" } },
            { "chop", new Move { Name = "Overhead Chop", Len = 0.62f, Do = t => { Step(t + 0.2f, 0.1f, 8f); Line(t + 0.31f, 250f, 24f, 10f, 4f, 0.8f, 0.07f, 7f); Crack(t + 0.31f, 40f, 236f); Burst(t + 0.31f, 196f, 0f, 62f, 0f); },
                Body = "E .16 270|y .1 24,.18 0,.31 0|b .1 62 46,.18 6 100,.23 0 122,.27 -2 62,.31 -4 -12,.48 -4 -12|h .1 4 11 36,.18 -4 4 52,.23 -3 2 56,.27 16 1 48,.31 26 1 20,.48 25 1 20|g .1 34,.2 28,.31 18,.48 18"
                     + "|w .1 12,.23 4,.31 0,.48 0|n .1 -4,.22 -26,.31 48,.48 42,.62 16|p .1 0,.22 -12,.31 9,.42 5,.58 0|c .1 9,.21 -2,.32 15,.48 13,.62 5|u .12 0,.21 10,.31 0|R .1 -8 9 0,.21 9 8 9,.31 17 8 0,.5 17 8 0|L .1 6 -7 0,.21 -9 -8 5,.31 -13 -9 0,.5 -13 -9 0|e .23 0,.24 1,.31 1,.37 0" } },
            { "hew", new Move { Name = "Rising Hew", Len = 0.56f, Do = t => { Step(t + 0.12f, 0.12f, 10f); Fan(t + 0.19f, 195f, 46f, 12f, 52f, 1f, 0.06f, 6f); Crack(t + 0.12f, 60f, 190f); Burst(t + 0.19f, 120f, 0f, 60f, 0f); },
                Body = "E .1 90|y .08 52,.17 4,.26 -18,.56 -20|b .08 104 -7,.16 8 -11,.2 2 14,.27 -4 72,.36 -6 98,.56 -10 88|h .08 -6 14 17,.16 17 6 15,.21 19 3 32,.28 10 2 47,.56 7 3 44|g .08 32,.17 14,.28 22,.56 28"
                     + "|w .08 30,.17 4,.28 -18,.56 -12|n .08 16,.16 32,.27 -14,.56 -4|p .16 4,.28 -9,.5 0|c .08 13,.16 14,.27 -2,.42 6,.56 4|u .17 0,.28 11,.4 0|R .08 -11 10 0,.16 8 11 4,.24 13 9 3,.4 12 9 0|L .08 11 -7 0,.24 -8 -8 3,.4 -9 -8 0|e .1 0,.12 1,.29 1,.35 0" } },

            // ---- Stance 2, Pike: the pole slid through the hands, all of it down one line ----
            { "thrust", new Move { Name = "Thrust", Len = 0.32f, In = 1, Out = 1, Do = t => { Step(t + 0.07f, 0.06f, 8f); Stab(t + 0.11f, 232f, 0f, 27f); Line(t + 0.11f, 232f, 17f, 7f, 2f, 0f, 0.035f, 4f); },
                Body = "h .07 -8 13 26,.12 27 2 27,.19 26 2 27,.32 5 10 25|g .07 104,.12 28,.19 28,.32 84|y .07 36,.12 -16,.19 -14,.32 18|b .07 -36 1,.12 16 -1,.19 14 -1,.32 -18 0"
                     + "|w .07 30,.12 -20,.19 -18,.32 12|n .07 -2,.12 30,.19 28,.32 8|c .07 9,.12 12,.19 11,.32 7|R .07 -16 8 0,.12 -18 8 0,.32 -14 8 0|L .05 14 -4 0,.09 20 -4 4,.13 25 -3 0,.2 25 -3 0,.32 15 -4 0" } },
            { "second", new Move { Name = "Second Thrust", Len = 0.34f, In = 1, Out = 1, Do = t => { Step(t + 0.08f, 0.06f, 10f); Stab(t + 0.12f, 240f, 0f, 30f); Line(t + 0.12f, 240f, 17f, 9f, 3f, 0f, 0.04f, 4.5f); },
                Body = "h .08 -9 12 18,.13 28 2 31,.2 27 2 31,.34 5 10 26|g .08 104,.13 24,.2 24,.34 84|y .08 40,.13 -24,.2 -22,.34 16|b .08 -40 -4,.13 24 1,.2 22 1,.34 -16 0|E .12 450,.34 450"
                     + "|w .08 34,.13 -26,.2 -24,.34 10|n .08 14,.13 32,.2 28,.34 8|c .08 14,.13 9,.2 9,.34 7|R .07 -14 8 0,.11 6 9 5,.14 22 7 0,.22 22 7 0,.3 2 9 4,.34 -12 8 0|L .08 12 -5 0,.14 -14 -6 0,.24 -14 -6 0,.34 12 -5 0" } },
            { "butt", new Move { Name = "Butt Stroke", Len = 0.5f, In = 1, Out = 1, Do = t => { Step(t + 0.1f, 0.12f, 12f); Near(t + 0.235f, 128f, 30f, 12f, 30f, 1.1f, 0.09f, 7f); },
                Body = "E .14 270|h .08 2 11 22,.16 12 6 26,.24 21 3 36,.3 20 2 40,.38 19 2 40,.5 4 4 48|g .08 88,.16 76,.24 88,.4 88,.5 50|y .08 26,.16 6,.24 -14,.38 -12,.5 0|b .08 -20 22,.16 -4 92,.24 14 172,.3 12 204,.38 12 202,.5 0 128"
                     + "|w .08 20,.24 -18,.38 -14,.5 0|n .08 14,.16 16,.24 4,.3 -8,.38 -6,.5 -16|c .08 13,.16 10,.25 1,.38 3,.5 1|u .17 0,.26 5,.36 0|R .1 -14 8 0,.17 4 10 5,.24 18 7 0,.5 16 7 0|L .1 13 -5 0,.24 -8 -7 0,.5 -9 -7 0|e .14 0,.15 0,.5 0" } },
            { "rend", new Move { Name = "Ground Rend", Len = 1.05f, In = 1, Out = 1, Do = t => { Step(t + 0.16f, 0.12f, 10f); Near(t + 0.29f, 205f, 16f, 6f, 4f, 0.6f, 0.07f, 9f); Burst(t + 0.29f, 190f, 0f, 58f, 0f); RendLine(t + 0.29f, 60f, 372f, 0.16f); },
                Body = "E .12 270|h .1 2 6 46,.19 -5 2 55,.23 -3 2 57,.26 16 1 48,.29 26 1 20,.56 25 1 20,.68 12 5 30,.85 3 11 25|g .1 50,.2 30,.29 20,.56 20,.7 52,.85 88|y .1 12,.18 0,.56 0,.85 22|b .1 -6 78,.19 0 124,.23 0 132,.26 -2 62,.29 -4 -13,.56 -4 -13,.66 -2 18,.85 -22 0"
                     + "|w .18 2,.29 0,.56 0,.85 14|n .1 -6,.22 -28,.29 50,.56 42,.7 10,.85 6|p .08 0,.22 -14,.29 10,.42 5,.56 0|c .09 11,.2 -3,.3 17,.56 14,.7 8,.85 7|u .1 0,.2 14,.29 0|R .1 -10 9 0,.2 9 8 11,.29 18 8 0,.56 18 8 0,.72 2 9 4,.85 -15 8 0|L .1 10 -6 0,.2 -9 -8 7,.29 -14 -9 0,.56 -14 -9 0,.72 4 -7 3,.85 14 -4 0|e .22 0,.23 1,.29 1,.35 0" } },
            { "flurry", new Move { Name = "Flurry", Len = 0.78f, In = 1, Out = 1, Do = t => {
                    for (int i = 0; i < 4; i++) { float at = t + 0.09f + 0.1f * i, y = (i % 2 == 0 ? 1f : -1f) * (i < 2 ? 9f : 5f); Stab(at, 214f, y, 27f); Line(at, 214f, 20f, 2f, 1f, 0f, 0.012f, 2f); }
                    Step(t + 0.54f, 0.05f, 10f); Stab(t + 0.58f, 244f, 0f, 29f); Line(t + 0.58f, 244f, 20f, 26f, 8f, 0.6f, 0.08f, 7f); },
                Body = "h .05 -3 12 27,.09 22 4 28,.14 0 11 27,.19 22 2 26,.24 0 11 27,.29 22 4 29,.34 0 11 27,.39 23 2 26,.5 -11 13 25,.58 28 2 28,.66 27 2 28,.78 4 11 25|g .05 92,.09 40,.14 88,.19 40,.24 88,.29 40,.34 88,.39 38,.5 106,.58 22,.66 22,.78 86"
                     + "|y .05 28,.09 -2,.14 24,.19 -4,.24 24,.29 -2,.34 24,.39 -6,.5 42,.58 -22,.66 -20,.78 20|b .05 -26 1,.09 5 -1,.14 -24 1,.19 1 1,.24 -24 0,.29 4 -2,.34 -24 1,.39 5 1,.5 -42 0,.58 22 -1,.66 20 -1,.78 -20 0"
                     + "|w .05 20,.39 0,.5 34,.58 -24,.66 -22,.78 12|n .05 8,.1 20,.39 20,.5 -4,.58 34,.66 30,.78 8|c .05 9,.39 10,.5 9,.58 13,.78 7|R .05 -16 8 0,.5 -16 8 0,.58 -19 8 0,.78 -14 8 0|L .05 16 -4 0,.48 16 -4 0,.54 21 -4 4,.59 26 -3 0,.66 26 -3 0,.78 14 -4 0" } },
            { "lunge", new Move { Name = "Lunge", Len = 0.95f, In = 1, Out = 1, Do = t => { Step(t + 0.15f, 0.16f, 96f); Step(t + 0.56f, 0.24f, -96f); Run(t + 0.15f, t + 0.31f, 96f, 196f, 24f); Dust2(t + 0.15f, 96f); },
                Body = "h .13 -12 13 21,.2 24 3 26,.5 25 3 26,.62 6 10 25|g .13 108,.2 30,.5 30,.64 88|y .13 44,.2 -16,.5 -14,.64 22|b .13 -44 0,.2 16 -1,.5 14 -1,.64 -22 0"
                     + "|w .13 36,.2 -20,.5 -18,.64 14|n .13 4,.2 42,.34 40,.5 30,.62 -4,.8 2,.95 6|c .13 16,.2 10,.34 14,.5 13,.58 10,.68 2,.8 12,.95 7|u .56 0,.68 9,.8 0|R .13 -17 8 0,.2 -24 8 4,.31 -22 8 0,.5 -20 8 0,.66 -10 9 6,.8 -16 8 0|L .13 14 -5 0,.2 22 -4 6,.31 27 -3 0,.5 26 -3 0,.66 10 -6 6,.8 12 -5 0" } },

            // ---- The switches: each does its own move and leaves everyone where the next stance wants them ----
            { "hook", new Move { Name = "Hook", Len = 0.82f, In = 0, Out = 1, Do = t => { Haul(t + 0.14f, t + 0.37f, t + 0.42f, 245f); },
                Body = "E .3 180,.4 270|y .1 54,.24 12,.34 -22,.4 -24,.5 34,.64 26,.8 22|b .1 112 8,.24 26 5,.34 -26 1,.4 -30 -1,.5 -32 2,.64 -26 0,.8 -22 0|h .1 -6 14 27,.22 18 7 27,.34 21 -3 25,.4 20 -4 22,.5 -9 13 26,.62 -4 12 26,.8 3 11 25|g .1 34,.2 10,.38 8,.5 96,.62 98,.8 88"
                     + "|w .1 32,.24 6,.34 -22,.5 30,.8 14|n .1 2,.24 28,.38 32,.5 -18,.62 -10,.8 6|p .4 4,.5 -7,.66 0|c .1 5,.24 11,.38 14,.5 13,.64 11,.8 7|s .1 7,.34 -8,.5 5,.7 0|R .1 -11 10 0,.18 4 12 5,.24 14 9 0,.42 14 9 0,.47 0 10 5,.53 -19 8 0,.8 -15 8 0|L .1 11 -7 0,.24 -8 -9 0,.42 -8 -9 0,.5 12 -6 0,.8 14 -4 0|e .1 0,.13 1,.36 1,.44 0" } },
            { "whirl", new Move { Name = "Whirl", Len = 0.95f, In = 1, Out = 0, Do = t => { Spread(t + 0.34f, t + 0.76f); Shots(t); Dust(t + 0.4f, t + 0.76f, 186f); Burst(t + 0.72f, 0f, 0f, 110f, 5f); },
                Body = "E .1 360,.76 360,.95 540|y .09 36,.24 190,.38 410,.5 600,.62 720,.74 752,.95 758|b .09 -10 16,.24 0 17,.38 0 9,.5 2 2,.62 12 -2,.76 64 -5,.95 112 -5|h .09 3 7 46,.24 5 2 55,.36 10 0 46,.5 18 0 27,.62 16 5 21,.76 5 12 20,.95 -2 13 22|g .09 94,.3 94,.5 16,.64 12,.78 26,.95 34"
                     + "|w .09 20,.3 0,.62 20,.76 30,.95 16|n .09 2,.24 -4,.5 20,.64 28,.78 22,.95 8|c .09 10,.22 1,.38 4,.55 13,.72 15,.95 6|u .12 0,.24 6,.38 0|R .1 -14 8 0,.24 -3 10 3,.4 -2 12 2,.6 12 11 0,.8 12 11 0,.95 -10 10 0|L .1 12 -6 0,.24 5 -8 2,.4 0 -8 0,.62 -9 -10 0,.95 11 -7 0|e .12 0,.18 1,.72 1,.8 0" } },
            { "vault", new Move { Name = "Vault", Len = 1.0f, In = 0, Out = 1, Do = t => { Step(t + 0.2f, 0.34f, 66f); Burst(t + 0.16f, 46f, 0f, 30f, 0f, 2f); Slam(t + 0.55f, 66f + 100f, 96f); },
                Body = "E .14 270|y .1 20,.2 0,.58 0,.8 0,1 22|b .1 60 50,.17 0 72,.3 0 92,.4 0 70,.48 0 10,.55 0 -24,.74 0 -24,.86 0 8,1 -22 0|h .1 10 9 34,.17 21 2 40,.3 17 1 38,.4 12 1 44,.48 16 1 46,.55 24 1 27,.74 23 1 26,.86 10 7 28,1 3 11 25|g .1 50,.17 42,.3 78,.4 86,.48 82,.55 74,.74 76,1 88"
                     + "|w .1 12,.2 0,.74 0,1 14|n .1 20,.18 22,.3 -18,.42 10,.55 44,.74 38,1 6|p .17 0,.3 -18,.42 6,.55 14,.7 6,.9 0|c .1 14,.18 16,.26 -2,.42 2,.55 18,.74 15,1 7|u .17 0,.24 22,.34 46,.42 48,.49 26,.55 0|R .1 -8 9 0,.17 10 8 3,.28 -8 8 8,.42 8 8 12,.55 18 9 0,.76 18 9 0,1 -15 8 0|L .17 -4 -7 0,.28 -14 -8 10,.42 -6 -8 12,.55 -13 -9 0,.76 -13 -9 0,1 14 -4 0|e .42 0,.44 1,.55 1,.62 0" } },
            { "retreat", new Move { Name = "Retreating Reap", Len = 0.95f, In = 1, Out = 0, Do = t => { Step(t + 0.18f, 0.32f, -84f); Cut(t + 0.17f, t + 0.46f, 225f, 14f, 8f, 0.5f); Dust2(t + 0.2f, -60f); },
                Body = "E .1 360,.7 360,.95 540|y .12 -44,.24 -10,.38 32,.5 40,.95 38|b .12 -52 10,.24 -14 2,.38 34 0,.5 72 -2,.7 108 -5,.95 112 -5|h .12 2 -12 26,.24 17 -2 25,.38 14 10 24,.55 2 13 22,.95 -2 13 22|g .12 60,.22 14,.4 10,.6 28,.95 34"
                     + "|w .12 -36,.24 -6,.38 26,.6 24,.95 16|n .12 14,.24 24,.38 30,.52 26,.7 16,.95 8|c .12 15,.24 4,.38 3,.5 16,.66 14,.95 6|u .17 0,.3 14,.38 14,.5 0|R .12 -12 9 0,.3 -2 11 8,.5 -20 11 0,.7 -18 11 0,.95 -10 10 0|L .12 13 -5 0,.3 14 -7 8,.5 15 -8 0,.95 11 -7 0|e .14 0,.17 1,.46 1,.54 0" } },
        };

        /// The lists, played into each other.
        static readonly Dictionary<string, string> Shows = new Dictionary<string, string> {
            { "show", "sweep return reap wheel hook thrust second butt rend whirl" },
            { "sw-hook", "hook thrust whirl" }, { "sw-vault", "vault thrust retreat" }, { "a-hook", "hook sweep" }, { "a-vault", "vault sweep" },
            { "reaper", "sweep return reap wheel" }, { "pike", "thrust second butt rend" },
        };
        /// The chain builder's clips: a move cut out of the list it belongs in (so the chain as it is plays without a seam), or, for one that isn't in it, out of the moves before it.
        static readonly Dictionary<string, string> Cuts = new Dictionary<string, string> {
            { "c-sweep", "reaper:0" }, { "c-return", "reaper:1" }, { "c-reap", "reaper:2" }, { "c-wheel", "reaper:3" }, { "c-chop", "sweep return chop:2" }, { "c-hew", "sweep return hew:2" },
            { "c-thrust", "pike:0" }, { "c-second", "pike:1" }, { "c-butt", "pike:2" }, { "c-rend", "pike:3" }, { "c-flurry", "thrust second flurry:2" }, { "c-lunge", "thrust second lunge:2" },
        };
        public static float From, To;  // the part of the list a clip shows (s)

        internal static LightMock m; internal static List<Vector3> home, ends;  // where each enemy walks back to, and where it will be once every blow has run out
        static readonly Dictionary<int, int> walks = new Dictionary<int, int>(); static readonly List<Vector3> stun = new List<Vector3>(); public static readonly List<Rend> Rends = new List<Rend>();
        static readonly List<KeyValuePair<float, string>> said = new List<KeyValuePair<float, string>>(); internal static readonly List<Vector4> moved = new List<Vector4>();
        internal static readonly List<Action<ArenaApp, bool>> fx = new List<Action<ArenaApp, bool>>(); internal static ArenaApp.KtClip body;
        internal static float End;  // (180 while the pole's other end is the one that hits)
        internal static Vector3 V(float x, float y, float z = 0f) => new Vector3(x, y, z);
        internal static float S(float t, float a, float b) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }
        public static bool Stunned(int k, float t) { foreach (var s in stun) if ((int)s.x == k && t >= s.y && t < s.z) return true; return false; }
        public static string Say(float t) { string s = ""; foreach (var k in said) if (t >= k.Key) s = k.Value; return s; }

        public static LightMock Of(string id) => Build(id, Moves, Guards, Stances, Stage, Shows, Cuts);

        /// A clip out of a weapon's moves, guards, stances' names, where the enemies stand in each, lists and cuts (the Quarterstaff's too: ShotStaffMock.cs).
        internal static LightMock Build(string id, Dictionary<string, Move> Moves, string[] Guards, string[] Stances, Vector2[][] Stage, Dictionary<string, string> Shows, Dictionary<string, string> Cuts)
        {
            int only = -1; if (Cuts.TryGetValue(id, out var cut)) { id = cut.Split(':')[0]; only = int.Parse(cut.Split(':')[1]); }
            bool listed = Shows.TryGetValue(id, out var line), show = listed && only < 0; var ids = (listed ? line : id).Split(' '); int st = Moves[ids[0]].In;
            m = new LightMock { Look = new V2(92f, 0f), Glow = t => 0f }; walks.Clear(); fx.Clear(); moved.Clear(); said.Clear(); stun.Clear(); Rends.Clear();
            foreach (var p in Stage[st]) m.Foes.Add(new LightMock.Foe { Stand = V(p.x, p.y) });
            home = m.Foes.Select(f => f.Stand).ToList(); ends = home.ToList();
            // the body: each move's keys laid after the last one's, from where that one had got to
            float lead = show ? 0.35f : 0f, at = lead; var starts = new List<float>(); var keys = new Dictionary<char, List<float[]>>();
            foreach (var g in Parse(Guards[st], true)) { keys[g.Key] = new List<float[]> { g.Value[0], Copy(g.Value[0], lead) }; }
            for (int i = 0; i < ids.Length; i++)
            {
                var mv = Moves[ids[i]]; starts.Add(at); Lay(keys, Parse(mv.Body, false), at, mv.Len, Parse(Guards[mv.In], true)); at += mv.Len; st = mv.Out;
                if (show && id[1] != '-') said.Add(new KeyValuePair<float, string>(starts[i], mv.In != mv.Out ? "ALT: STANCE CHANGE  " + mv.Name.ToUpperInvariant() : Stances[mv.In] + "  " + mv.Name));
            }
            float back = show ? 0.3f : 0.14f; var rest = Parse(Guards[st], true); foreach (var g in rest) g.Value[0] = Copy(g.Value[0], back);
            Lay(keys, rest, at, back + (show ? 0.4f : 0f), rest); m.Len = at + back + (show ? 0.4f : 0f);
            From = only < 0 ? 0f : starts[only]; To = only < 0 ? m.Len : only + 1 < ids.Length ? starts[only + 1] : m.Len;
            foreach (var k in keys.Values) k.Add(Copy(k[k.Count - 1], m.Len + 9f));  // (past its last key the game would take it back to its own guard)
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            m.Body = string.Join("|", keys.Select(k => k.Key + " " + string.Join(",", k.Value.Select(v => string.Join(" ", v.Select(x => x.ToString("0.#####", inv)).ToArray())).ToArray())).ToArray());
            body = new ArenaApp.KtClip(m.Body);
            m.Base = t => { float x = 0f, y = 0f; foreach (var s in moved) { x += s.z * S(t, s.x, s.x + s.y); y += s.w * S(t, s.x, s.x + s.y); } return V(x, y); };
            for (int i = 0; i < ids.Length; i++) Moves[ids[i]].Do(starts[i]);
            m.Fx = (app, glow) => { foreach (var f in fx) f(app, glow); };
            m.Hits.Sort((a, b) => a.T.CompareTo(b.T)); m.Done(); return m;
        }

        internal static Dictionary<char, List<float[]>> Parse(string s, bool still)
        {
            var o = new Dictionary<char, List<float[]>>(); var inv = System.Globalization.CultureInfo.InvariantCulture;
            foreach (var part in s.Split('|')) { var q = part.Trim(); o[q[0]] = q.Substring(1).Split(',').Select(k => ((still ? "0 " : "") + k.Trim()).Split(' ').Select(x => float.Parse(x, inv)).ToArray()).ToList(); }
            return o;
        }
        internal static float[] Copy(float[] k, float t) { var c = (float[])k.Clone(); c[0] = t; return c; }

        /// One move's keys from `at`: every channel is held where it has got to, cut off there, and taken on from; one the move has nothing for eases to the guard. Turns go the short way round.
        internal static void Lay(Dictionary<char, List<float[]>> keys, Dictionary<char, List<float[]>> mine, float at, float len, Dictionary<char, List<float[]>> guard)
        {
            foreach (char c in keys.Keys.ToList())
            {
                var list = keys[c]; int wide = list[0].Length - 1; var inv = System.Globalization.CultureInfo.InvariantCulture;
                var was = new ArenaApp.KtClip(c + " " + string.Join(",", list.Select(v => string.Join(" ", v.Select(x => x.ToString("0.#####", inv)).ToArray())).ToArray())); int ch = "hhhbbglllyprucnwsRRRLLLeBBE".IndexOf(c);
                var now = new float[wide + 1]; now[0] = at; for (int i = 0; i < wide; i++) now[i + 1] = was.At(ch + i, at, 0f);
                list.RemoveAll(k => k[0] >= at - 1e-4f); list.Add(Copy(now, at - 0.0002f));
                var next = mine.TryGetValue(c, out var own) ? own : guard[c].Select(k => Copy(k, 0.14f)).ToList();
                if (c == 'y' || c == 'b' || c == 'E') now[1] -= 360f * Mathf.Round((now[1] - next[0][1]) / 360f);
                list.Add(Copy(now, at)); foreach (var k in next) list.Add(Copy(k.Length == wide + 1 ? k : k.Concat(new float[wide + 1 - k.Length]).ToArray(), at + k[0]));
            }
        }

        // ---- What a move does ----
        internal static void Step(float t, float dur, float x) => moved.Add(new Vector4(t, dur, x, 0f));
        internal static float Bearing(float t) => body.At(9, t, 0f) + body.At(3, t, 0f) + End;  // (the way the pole points, from the aim: deg)
        internal static void Hit(int k, float t, float dir, float size, float stop, float shake) { var p = m.Foes[k].At(t); m.Hits.Add(new LightMock.Hit { T = t, At = V(p.x - 5f, p.y, p.z + 26f), Size = size, Dir = dir, Stop = stop, Shake = shake }); }

        /// An enemy knocked `go`, `up` off its feet, stunned; then it walks back to where it stood (`stays`: this is where it stands now).
        internal static void Blow(int k, float t, Vector3 go, float up, float dur, float stunned, bool stays = false)
        {
            var f = m.Foes[k];
            if (walks.TryGetValue(k, out int w))  // (still on its way back: it stops where it has got to)
            {
                var b = f.Blows[w]; float u = Mathf.Clamp01((t - b.T) / b.Dur), o = 1f - (1f - u) * (1f - u); Vector3 rest = b.Go * (1f - o); ends[k] -= rest; go += stays ? rest : Vector3.zero;
                b.Go = b.Go * o; b.Dur = Mathf.Max(0.001f, Mathf.Min(b.Dur, t - b.T)); f.Blows[w] = b; walks.Remove(k);
            }
            f.Blows.Add(new LightMock.Blow { T = t, Dur = dur, Go = go, Up = up }); f.Struck.Add(t); ends[k] += go; if (stunned > 0f) stun.Add(V(k, t + dur * 0.8f, t + dur + stunned));
            if (stays) { home[k] = ends[k]; return; }
            Vector3 d = home[k] - ends[k]; if (d.magnitude < 1f) return; f.Blows.Add(new LightMock.Blow { T = t + dur + stunned * 0.6f + 0.05f, Dur = 0.35f + d.magnitude / 90f, Go = d }); walks[k] = f.Blows.Count - 1; ends[k] = home[k];
        }

        /// The edge swept round: everyone it crosses within `r` is cut as it gets to them.
        internal static void Cut(float a, float b, float r, float push, float up, float stunned = 0f, bool heavy = false)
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
                    Hit(k, t, Mathf.Atan2(side.y, side.x), heavy ? 1.3f : 1f, n == 0 ? (heavy ? 0.07f : 0.04f) : heavy ? 0.016f : 0.01f, n == 0 ? (heavy ? 7f : 4f) : 1.5f); n++;
                    Blow(k, t, o * push + side * (push * 0.35f), up, heavy ? 0.5f : up > 10f ? 0.45f : 0.28f, stunned);
                }
                last = now;
            }
        }
        /// Everyone within `half` px of the line ahead, out to `r`.
        internal static void Line(float t, float r, float half, float push, float up, float stunned, float stop, float shake)
        {
            int n = 0; foreach (int k in Ordered(t)) { Vector3 d = m.Foes[k].At(t) - m.Base(t); if (d.x < 20f || d.x > r || Mathf.Abs(d.y) > half) continue; Hit(k, t + 0.004f * n, 0f, n == 0 ? 1.1f : 0.85f, n == 0 ? stop : 0.004f, n == 0 ? shake : 0.5f); Blow(k, t + 0.004f * n, V(push, 0f), up, up > 10f ? 0.45f : 0.24f, stunned); n++; }
            if (n == 0) m.Hits.Add(new LightMock.Hit { T = t, At = V(-9000f, 0f), Size = 0.01f, Stop = stop * 0.5f, Shake = shake });
        }
        internal static List<int> Ordered(float t) => Enumerable.Range(0, m.Foes.Count).OrderBy(k => m.Foes[k].At(t).x).ToList();
        /// A cone ahead (half its width in degrees): thrown up.
        internal static void Fan(float t, float r, float deg, float push, float up, float stunned, float stop, float shake)
        {
            int n = 0; foreach (int k in Ordered(t)) { Vector3 d = m.Foes[k].At(t) - m.Base(t); d.z = 0f; if (d.magnitude > r || Mathf.Abs(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg) > deg) continue; float at = t + 0.0004f * d.magnitude; Hit(k, at, 0f, 1.1f, n == 0 ? stop : 0.008f, n == 0 ? shake : 1f); Blow(k, at, d.normalized * push, up, 0.62f, stunned); n++; }
        }
        static void Near(float t, float r, float half, float push, float up, float stunned, float stop, float shake) => Line(t, r, half, push, up, stunned, stop, shake);

        static void Stab(float t, float r, float y, float z) => fx.Add((app, glow) => app.HqStab(m.Base(t) + V(70f, y * 0.4f, z), m.Base(t) + V(r, y, z - 2f), t, glow));
        internal static void Burst(float t, float x, float y, float r, float shake, float dust = 1f) { Vector3 c = Later(t) + V(x, y); if (shake > 0f) m.Hits.Add(new LightMock.Hit { T = t, At = V(-9000f, 0f), Size = 0.01f, Stop = 0.03f, Shake = shake }); fx.Add((app, glow) => app.HqBurst(c, r, t, glow)); }
        static Vector3 Later(float t) => m.Base(t);
        internal static void Crack(float t, float a, float b) { Vector3 c = m.Base(t); var f = m.Floor; m.Floor = app => { f(app); app.HqCrack(c + V(a, 0f), c + V(b, 0f), t); }; }
        /// Dust off the floor under the blade's end, all along its path.
        internal static void Dust(float a, float b, float r) { for (float t = a; t < b; t += 0.012f) { float g = Bearing(t) * Mathf.Deg2Rad, at = t; Vector3 p = m.Base(t) + V(Mathf.Cos(g) * r, Mathf.Sin(g) * r); fx.Add((app, glow) => app.HqPuff(p, V(Mathf.Cos(g), Mathf.Sin(g)), at, glow)); } }
        internal static void Dust2(float t, float far) { for (int i = 0; i < 9; i++) { float at = t + 0.02f * i, y = i % 2 == 0 ? 9f : -9f; Vector3 p = m.Base(at) + V(-6f, y); fx.Add((app, glow) => app.HqPuff(p, V(-Mathf.Sign(far) * 0.8f, y * 0.06f), at, glow)); } }

        /// The Ground Rend's crack out along the aim, erupting behind the blow: who stands on it goes up with it.
        static void RendLine(float t, float a, float b, float delay)
        {
            const float seg = Game.RendSeg; float x0 = m.Base(t).x; int i = 0;
            for (float x = a; x < b; x += seg, i++) Rends.Add(new Rend { T = t, Delay = delay + 0.015f * i, A = new V2(x0 + x, 0f), B = new V2(x0 + Mathf.Min(b, x + seg), 0f) });
            int n = 0; foreach (int k in Ordered(t + delay)) { Vector3 d = m.Foes[k].At(t + delay) - V(x0, 0f); if (d.x < a - 10f || d.x > b || Mathf.Abs(d.y) > Game.RendHalfW + 6f) continue; float at = t + delay + 0.015f * (d.x - a) / seg; Hit(k, at, 1.57f, 1.3f, n == 0 ? 0.05f : 0.014f, n == 0 ? 8f : 3f); Blow(k, at, V(12f, d.y >= 0f ? 16f : -16f), 46f, 0.6f, 0.8f); n++; }
        }
        /// The Lunge: the point carried through everyone on the line, who are thrown off it to either side.
        static void Run(float a, float b, float far, float tip, float half)
        {
            int n = 0; foreach (int k in Ordered(a)) { var p = m.Foes[k].At(a); if (Mathf.Abs(p.y) > half) continue; for (float t = a; t <= b; t += 0.002f) if (p.x < m.Base(t).x + tip) { Hit(k, t + 0.002f * n, 0f, 1.2f, n == 0 ? 0.05f : 0.014f, n == 0 ? 6f : 2f); Blow(k, t + 0.002f * n, V(26f, p.y >= 0f ? 44f : -44f), 12f, 0.42f, 0.5f); n++; break; } }
        }
        /// Hook: whoever the beard gets behind is hauled into one line ahead of you.
        static void Haul(float a, float b, float pull, float r)
        {
            var caught = new List<int>(); var when = new Dictionary<int, float>();
            for (float t = a; t <= b; t += 0.002f) { float now = Bearing(t); for (int k = 0; k < m.Foes.Count; k++) { Vector3 d = m.Foes[k].At(t) - m.Base(t); d.z = 0f; if (when.ContainsKey(k) || d.magnitude > r || Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg < now) continue; when[k] = t; caught.Add(k); Hit(k, t, -1.57f, 0.8f, 0.006f, 1.5f); m.Foes[k].Struck.Add(t); } }
            var line = caught.OrderBy(k => m.Foes[k].At(pull).magnitude).ToList(); m.Hits.Add(new LightMock.Hit { T = pull, At = V(-9000f, 0f), Size = 0.01f, Stop = 0.07f, Shake = 7f });
            for (int i = 0; i < line.Count; i++)
            {
                int k = line[i]; var to = Stage[1][i]; Vector3 from = m.Foes[k].At(pull), spot = m.Base(pull) + V(to.x, to.y); float t = pull + 0.006f * i;
                Blow(k, t, spot - ends[k], 15f, 0.2f, 0.5f, true); fx.Add((app, glow) => app.HqDrag(from, spot, t, 0.2f, glow));
            }
            fx.Add((app, glow) => app.HqBurst(V(154f, 0f), 54f, pull + 0.2f, glow));
        }
        /// Whirl: the pole runs out as it goes round and bats everyone back to the blade's edge, all round the front.
        static void Spread(float a, float b)
        {
            var left = Ordered(a); int n = 0; var done = new HashSet<int>();
            var spots = Stage[0].Select(p => V(p.x, p.y)).ToList(); var mine = new Dictionary<int, Vector3>();
            foreach (int k in left) { var p = m.Foes[k].At(a); var s = spots.OrderBy(q => (q - p).sqrMagnitude - (p.y * q.y > 0f ? 2000f : 0f)).First(); spots.Remove(s); mine[k] = s; }
            float last = Bearing(a);
            for (float t = a; t <= b && done.Count < left.Count; t += 0.002f)
            {
                float now = Bearing(t), reach = 0.9f * (196f - body.At(5, t, 0f));
                foreach (int k in left) { if (done.Contains(k)) continue; Vector3 d = m.Foes[k].At(t) - m.Base(t); float off = Mathf.Repeat(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - last + 180f, 360f) - 180f; if (d.magnitude > reach + 46f || off < 0f || off > now - last) continue; done.Add(k); Hit(k, t, 1.57f, 1.15f, n == 0 ? 0.06f : 0.012f, n == 0 ? 6f : 1.5f); n++; Blow(k, t, m.Base(t) + mine[k] - ends[k], 18f, 0.36f, 0.6f, true); }
                last = now;
            }
        }
        /// Small shots on their way in, batted out of the air by the Whirl.
        static void Shots(float t)
        {
            foreach (var s in new[] { new Vector4(-0.34f, 0.2f, -34f, 0f), new Vector4(-0.2f, 0.3f, 30f, 0f), new Vector4(-0.1f, 0.4f, -14f, 0f), new Vector4(0.02f, 0.5f, 22f, 0f) })
            {
                Vector3 b = V(74f, s.z, 30f); float from = Mathf.Max(0f, t + s.x); m.Shots.Add(new LightMock.Shot_ { From = from, To = t + s.y, A = b + V(470f * (t + s.y - from), s.z * 0.6f), B = b }); m.Hits.Add(new LightMock.Hit { T = t + s.y, At = b, Size = 0.5f, Dir = 1.57f, Stop = 0f, Shake = 0f });
            }
        }
        static void Slam(float t, float x, float r)
        {
            int n = 0; Vector3 c = V(x, 0f); fx.Add((app, glow) => app.HqBurst(c, r, t, glow)); var f = m.Floor; m.Floor = app => { f(app); for (int i = 0; i < 6; i++) { float g = i * MathX.Tau / 6f + 0.4f; app.HqCrack(c, c + V(Mathf.Cos(g), Mathf.Sin(g)) * (r * 0.62f), t); } };
            foreach (int k in Ordered(t)) { Vector3 d = m.Foes[k].At(t) - c; d.z = 0f; if (d.magnitude > r + 8f) continue; float at = t + 0.0005f * d.magnitude; Hit(k, at, Mathf.Atan2(d.y, d.x), 1.1f, n == 0 ? 0.09f : 0.006f, n == 0 ? 10f : 1f); n++; Vector3 o = (d + V(70f, 0f)).normalized; Blow(k, at, V(o.x * 44f, (d.y >= 0f ? 1f : -1f) * 10f + o.y * 30f), 24f, 0.5f, 0.8f); }
            if (n == 0) m.Hits.Add(new LightMock.Hit { T = t, At = V(-9000f, 0f), Size = 0.01f, Stop = 0.09f, Shake = 10f });
        }
    }

    public partial class ArenaApp
    {
        static KmSet hqSet; static LightMock hqOf;
        static readonly Rgba HqEmber = new Rgba(1f, 0.67f, 0.36f), HqHot = new Rgba(1f, 0.93f, 0.78f), HqDust = new Rgba(0.69f, 0.59f, 0.47f), HqStone = new Rgba(0.4f, 0.34f, 0.28f);

        /// The Halberd's clips while the mockup plays: its guard and the whole list as one move.
        static KmSet HqSets(Player p)
        {
            if (LkNow == null || p == null || p.Weapon == null || p.Weapon.Id != WeaponId.Halberd) return null;
            if (hqOf != LkNow) { hqOf = LkNow; hqSet = new KmSet("c 0 6|n 0 8|w 0 16|R 0 -10 10|L 0 11 -7", "!" + LkNow.Body) { Slip = 16f, Wide = 62f, Light = new Rgba(1f, 0.86f, 0.66f), Deep = new Rgba(0.86f, 0.36f, 0.12f), Rare = new Rgba(1f, 0.72f, 0.3f) }; }
            return hqSet;
        }

        static bool HqMove(ref KmMove o) { if (LkNow == null) return false; o.Clip = 1; o.T = LkT; o.By = LkNow; o.Into = 0.001f; return true; }

        /// The halberd flat ahead, both hands on it: the clip has the rest.
        bool HqHold(Player p)
        {
            if (LkNow == null || p.Weapon.Id != WeaponId.Halberd) return false;
            if (!WpPose(p.Disp, 1f, "HalberdHead", p)) return true;
            V2 dir = V2.FromAngle(p.Aim), tip = p.Disp + dir * 200f; const float pole = 194f;
            WpAdd("HalberdHead", tip, dir); WpAdd("HalberdShaft", tip - dir * pole, dir, 1f, (pole - 24f) / 166f);
            WpArms(p.Disp + dir * 15f, p.Disp + dir * 41f, dir); WpDone(); return true;
        }

        /// A thrust's point of light, out and gone.
        public void HqStab(Vector3 from, Vector3 to, float t, bool glow)
        {
            float a = LkAge(t); if (a < 0f || a > 0.24f) return; float u = KnUp(Mathf.Clamp01(a / 0.04f)), fade = 1f - Mathf.Clamp01((a - 0.07f) / 0.17f);
            Vector3 p = LkAt(from), q = LkAt(Vector3.Lerp(from, to, u)), d = (q - p).normalized, s = new Vector3(-d.y, d.x, 0f); V2 c = new V2(q.x, q.y); EfBegin(c, q.z);
            if (glow) EfBar(p, q, 6f, 26f * fade, HqEmber.WithAlpha(0f), HqEmber.WithAlpha(0.55f * fade));
            else
            {
                EfBar(p, q, 1f, 15f * fade, HqEmber.WithAlpha(0f), HqEmber.WithAlpha(0.8f * fade)); EfBar(p, q, 0.5f, 6f * fade, HqHot.WithAlpha(0f), Rgba.White.WithAlpha(0.95f * fade)); EfBar(q, q + d * 26f, 15f * fade, 0.3f, HqHot.WithAlpha(fade), HqEmber.WithAlpha(0f));
                for (int i = -1; i <= 1; i += 2) EfBar(q - d * 74f + s * (9f * i), q - d * 8f + s * (13f * i), 0.4f, 3f * fade, HqHot.WithAlpha(0f), HqHot.WithAlpha(0.7f * fade));
            }
            EfEnd();
        }

        /// The floor struck: a low wave, dust and broken stone.
        public void HqBurst(Vector3 px, float r, float t, bool glow)
        {
            float a = LkAge(t); if (a < 0f || a > 0.9f) return; V2 c = Lk2(LkAt(px)); int seed = (int)(t * 811f); float u = Mathf.Clamp01(a / 0.32f), fade = 1f - u; EfBegin(c, 6f);
            if (glow) { if (u < 1f) { EfPuff(c, 8f, r * (0.35f + 0.3f * u), HqEmber.WithAlpha(0.55f * fade * fade)); EfWave(c, r * KnUp(u), 16f * fade + 2f, HqEmber.WithAlpha(0.35f * fade)); } EfEnd(); return; }
            if (u < 1f) { EfWave(c, r * KnUp(u), 13f * fade + 2f, HqDust.WithAlpha(0.75f * fade)); EfWave(c, r * 0.95f * KnUp(u), 5f * fade + 1f, HqHot.WithAlpha(0.9f * fade)); }
            for (int i = 0; i < 14; i++) { float g = i * MathX.Tau / 14f + 0.4f * EfNoise(seed + i * 5), v = Mathf.Clamp01(a / (0.6f + 0.2f * EfNoise(seed + i))); if (v < 1f) EfPuff(c + V2.FromAngle(g) * (r * (0.3f + 0.75f * KnUp(v))), 4f + 15f * v, 6f + 11f * v, HqDust.WithAlpha(0.3f * (1f - v))); }
            for (int i = 0; i < 12; i++) { float g = i * 2.4f + seed, v = a / (0.5f + 0.15f * EfNoise(seed + i * 3)); if (v >= 1f) continue; float z = 3f + (52f + 30f * EfNoise(seed + i * 7)) * 4f * v * (1f - v); EfBall(c + V2.FromAngle(g) * (r * (0.2f + 0.7f * v)), z, 2.6f * (1f - 0.5f * v), i % 4 == 0 ? HqEmber : HqStone, 6); }
            EfEnd();
        }

        public void HqPuff(Vector3 px, Vector3 go, float t, bool glow)
        {
            float a = LkAge(t); if (glow || a < 0f || a > 0.5f) return; float v = a / 0.5f; V2 c = Lk2(LkAt(px + go * (22f * KnUp(v)))); EfBegin(c, 4f);
            EfPuff(c, 3f + 11f * v, 5f + 9f * v, HqDust.WithAlpha(0.28f * (1f - v)));
            if (((int)(t * 1000f) / 12) % 3 == 0 && a < 0.25f) EfBall(Lk2(LkAt(px + go * (46f * v))), 4f + 20f * v * (1f - v) * 4f, 1.7f * (1f - a / 0.25f), HqEmber, 6);
            EfEnd();
        }

        /// A split in the floor, run out from `a` to `b`, glowing and then cooling.
        public void HqCrack(Vector3 a, Vector3 b, float t)
        {
            float age = LkAge(t); if (age < 0f || age > 1.3f) return; V2 p = Lk2(LkAt(a)), q = Lk2(LkAt(b)), d = (q - p).Normalized(), n = new V2(-d.Y, d.X), was = p; float cool = Mathf.Clamp01(1f - (age - 0.7f) / 0.6f), grow = Mathf.Clamp01(age / 0.07f), hot = Mathf.Clamp01(1f - age / 0.55f); int seed = (int)(t * 313f); const int N = 9;
            for (int i = 1; i <= N && i <= N * grow + 0.01f; i++)
            {
                V2 at = p + (q - p) * (i / (float)N) + n * (i == N ? 0f : 5f * EfNoise(seed + i * 7)); float w = 6f * (1f - 0.6f * i / N);
                Line(was, at, w + 6f, HqEmber.WithAlpha(0.25f * hot)); Line(was, at, w, new Rgba(0.06f, 0.045f, 0.035f, 0.85f * cool)); if (hot > 0f) Line(was, at, w * 0.35f, HqHot.WithAlpha(hot));
                if (i % 3 == 1) Line(at, at + (d * 9f + n * (i % 2 == 0 ? 11f : -11f)), 2.4f, new Rgba(0.06f, 0.045f, 0.035f, 0.7f * cool)); was = at;
            }
        }

        /// The floor scuffed where someone is dragged over it, and the line they're dragged along.
        public void HqDrag(Vector3 from, Vector3 to, float t, float dur, bool glow)
        {
            float a = LkAge(t); if (a < 0f || a > dur + 0.3f) return; float u = KnUp(Mathf.Clamp01(a / dur)), fade = 1f - Mathf.Clamp01((a - dur) / 0.3f); Vector3 p = LkAt(new Vector3(from.x, from.y, 16f)), q = LkAt(Vector3.Lerp(new Vector3(from.x, from.y, 16f), new Vector3(to.x, to.y, 16f), u)); V2 c = new V2(q.x, q.y); EfBegin(c, 16f);
            if (glow) EfBar(p, q, 1f, 14f * fade, HqEmber.WithAlpha(0f), HqEmber.WithAlpha(0.4f * fade));
            else { EfBar(p, q, 0.5f, 7f * fade, HqEmber.WithAlpha(0f), HqEmber.WithAlpha(0.75f * fade)); EfBar(p, q, 0.3f, 2.4f * fade, HqHot.WithAlpha(0f), HqHot.WithAlpha(0.9f * fade)); for (int i = 0; i < 4; i++) { float v = (i + 0.5f) / 4f; if (v > u) break; Vector3 w = Vector3.Lerp(p, LkAt(to), v); EfPuff(new V2(w.x, w.y), 4f + 20f * a, 6f + 14f * a, HqDust.WithAlpha(0.3f * fade)); } }
            EfEnd();
        }
    }
}
