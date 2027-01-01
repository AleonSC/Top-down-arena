using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// FUMACLIP=<id>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d; fumamock.sh runs it, 1 player): the Fuma Shuriken's two-stance rework acted out by the real figure, star and enemies in the real
// arena (FumaMocks below): a move (FumaMocks.Moves) by itself, or a list of them in FumaMocks.Shows played into each other (`show`: the Throw chain, the change, the Orbit chain, the change back).
// A mockup: nothing is played by the game's rules; Docs/FumaRework.md says what each move is. It borrows the Lightbringer mockup's stage (ShotLightMock.cs: LightMock, the hits, the shots).
// The star's whole way is keys too (FumaMocks.StarAt), and who it or its wire passes is hit as it gets to them: what is seen is what cuts.
// fumamock.sh compiles copies of a few of the game's files that ask this one first, so the game has nothing of it.
static partial class Shot {
  static bool FumaClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("FUMACLIP"); if (env == null) return false;
    var inv = System.Globalization.CultureInfo.InvariantCulture; Func<string, string, string> var_ = (k, no) => Environment.GetEnvironmentVariable(k) ?? no;
    var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1;
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    var g = host.Game; g.Bot = false; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    var m = FumaMocks.Of(q[0]); V2 home = new V2(600f, 520f);
    me.Kit = Kit.Ninja; me.Role = Role.Tank; me.Stats = new Stats(); me.Def = Defs.Get(Role.Tank); me.Weapon = Defs.WeaponOf(WeaponId.FumaShuriken); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f; me.FumaStance = 0; me.FumaMinis = 0;
    foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    var foes = new List<Enemy>(); Func<EnemyType, V2, Enemy> put = (type, at) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; return e; };
    foreach (var f in m.Foes) foes.Add(put(f.Type, home + LightMocks.XY(f.At(0f))));
    var far = put(EnemyType.Brute, new V2(1500f, 80f));
    float zoom = float.Parse(var_("LKZOOM", "2.85"), inv); V2 look = new V2(106f, -4f);
    int from = q.Length > 2 ? int.Parse(q[2]) : Mathf.RoundToInt(m.Real(FumaMocks.From) * 60f), len = q.Length > 3 ? int.Parse(q[3]) : Mathf.RoundToInt(m.Real(FumaMocks.To) * 60f), n = 0;
    var steps = new List<string>(); var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(1275f, 5f, 0f); set("aimLine", false);
    var rattle = typeof(ArenaApp).GetMethod("Rattle", f2); float was = -1f;
    ArenaApp.LkHome = home; ArenaApp.LkNow = m; ArenaApp.LkLifts.Clear();
    for (int i = -30; i < len; i++) {
      float real = Mathf.Max(0f, i / 60f), t = m.Script(real); ArenaApp.LkT = t; ArenaApp.LkReal = real;
      g.State = MatchState.Fighting; me.Hp = me.MaxHp; me.InvulnT = 9f; me.FireCd = 1f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Bullets.Clear(); g.Effects.Clear(); g.Zones.Clear();
      foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
      HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(240f, 0f) };
      me.Pos = me.Disp = home + LightMocks.XY(m.Base(t));
      foreach (var e in foes) e.Pos = e.Disp = new V2(1500f, 860f);  // (out of its way while the game plays its frame)
      // the shake through ClipFeel's own path (Rattle), by the numbers the game would use (the hit-stop is Script's)
      if (i > 0) { foreach (var v in m.Hits) if (m.Real(v.T) > was && m.Real(v.T) <= real && v.Shake > 0f) rattle.Invoke(app, new object[] { v.Shake, 0.22f }); was = real; }
      Step(host); me.InvulnT = 0f; me.Flash = 0f; me.Aim = 0f; far.Pos = far.Disp = new V2(1500f, 80f); far.FireT = 99f;
      me.Pos = me.Disp = home + LightMocks.XY(m.Base(t)); g.Bullets.Clear();
      for (int k = 0; k < foes.Count; k++) {
        var e = foes[k]; var f = m.Foes[k]; var at = f.At(t); e.Pos = e.Disp = home + LightMocks.XY(at); e.Hp = e.MaxHp; e.FireT = 99f; e.FrozenT = e.FrostChillT = e.IceT = e.SlowT = 0f; e.StunT = FumaMocks.Stunned(k, t) ? 0.2f : 0f; e.Flash = 0f;
        ArenaApp.LkLifts[e.Id] = at.z; e.AirFrom = 0f; e.AirMax = 0.6f; e.AirT = at.z > 3f ? 0.3f : 0f;
        foreach (float b in f.Struck) if (t >= b && real - m.Real(b) < 0.07f) e.Flash = 0.1f;
      }
      g.Effects.Clear(); g.Zones.Clear();
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); set("camZoom", zoom); set("camFocus", home + look - new V2(lean.X, -lean.Y)); set("trauma", 0f);
      if (i >= from && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(var_("LKLABEL", "0") == "1" ? t.ToString("0.00") : FumaMocks.Say(t)); }
      else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    public static class FumaMocks
    {
        /// A move: its body's keys from its own start (NinjaMoves.cs's letters; no keys at 0: it begins from wherever the last one left it), its star's, s until the next may take over,
        /// the stance it begins in (and ends in, for a change), and what it does.
        /// The star's letters: h where it flies (px from the body: ahead, to its right, up); y c the circle round that (degrees, px); n w its disc tipped (forward, to its right);
        /// p turns a second; e in the hand (1) or not; g come apart into two halves, the other one flying the mirrored way; u its size.
        sealed class Move { public string Name, Body, Star; public float Len; public int In, Out; public Action<float> Do = t => { }; }

        static readonly string[] Guards = {
            "h -13 21 25|b 150 10|l 20 -4 26|g 0|y 0|p 0|r 0|u 0|c 7|n 12|w 44|s -4|R -14 8 0|L 12 -6 0",
            "h 13 13 36|b 20 60|l 9 -7 32|g 1|y 0|p 0|r 0|u 0|c 7|n 5|w 8|s 0|R -12 9 0|L 11 -7 0" };
        static readonly string[] Stars = { "h 0 0 26|y 180|c 0|n 0|w 64|p 0.5|e 1|g 0|u 1", "h 0 0 30|y 180|c 80|n 0|w 0|p 4|e 0|g 0|u 1" };
        static readonly string[] Stances = { "STANCE 1  THROW", "STANCE 2  ORBIT" };
        public const float Ride = 165f;  // px the Star Ride carries you
        static readonly Vector2[][] Stage = {
            new[] { new Vector2(118f, -34f), new Vector2(128f, 32f), new Vector2(168f, -4f), new Vector2(212f, -42f), new Vector2(214f, 40f), new Vector2(262f, 2f) },
            new[] { new Vector2(84f, -8f), new Vector2(64f, 58f), new Vector2(58f, -64f), new Vector2(112f, 34f), new Vector2(-10f, 90f), new Vector2(-14f, -88f) } };

        static readonly Dictionary<string, Move> Moves = new Dictionary<string, Move> {
            // ---- Stance 1, Throw: it leaves the hand, and cuts on the way out and on the way back ----
            { "wind", new Move { Name = "Windmill Throw", Len = 0.62f, Do = t => { Saw(t + 0.16f, t + 0.36f, 44f, 12f, 3f); Saw(t + 0.37f, t + 0.56f, 44f, -10f, 3f); },
                Body = "h .07 -17 20 24,.12 -6 25 26,.17 26 7 28,.25 14 -16 33,.42 15 0 35,.55 27 7 31,.62 -6 22 27|b .07 130 -5,.17 0 0,.25 -70 15,.5 10 10,.62 130 10|l .07 20 -4 27,.17 -8 -20 26,.3 -12 -17 24,.5 10 -12 28,.62 18 -5 26"
                     + "|y .06 24,.17 -14,.28 -24,.5 0|c .07 11,.17 11,.3 8,.5 5,.62 8|n .07 20,.17 34,.3 22,.5 4,.62 13|w .07 52,.17 -36,.3 -30,.5 -6,.62 44|s .07 10,.17 -10,.5 0|R .07 -12 12 0,.17 -15 11 0,.5 -14 9 0|L .07 9 -11 4,.16 16 -11 0,.5 15 -9 0,.62 12 -6 0",
                Star = "h .15 22 14 29,.17 34 15 29,.265 190 42 27,.36 304 2 25,.46 190 -42 27,.56 34 6 31|e .15 1,.18 0,.54 0,.57 1|w .12 8,.5 0,.62 60|n .16 -6,.36 0|p .12 4,.55 4,.62 0.8" } },
            { "rip", new Move { Name = "Floor Ripsaw", Len = 0.66f, Do = t => { Saw(t + 0.19f, t + 0.4f, 44f, 20f, 40f, 0.3f, 1.25f); Saw(t + 0.42f, t + 0.58f, 44f, -8f, 4f); Groove(t + 0.19f, t + 0.39f); },
                Body = "h .07 -9 13 45,.13 2 9 47,.18 25 6 19,.28 20 -8 15,.46 20 6 24,.59 25 9 25,.66 -6 21 25|b .07 120 50,.18 0 -20,.46 0 10,.66 140 10|l .07 21 -6 32,.18 -9 -18 24,.46 6 -14 27,.66 19 -5 26"
                     + "|y .07 0|c .07 3,.13 1,.18 13,.34 12,.5 7,.66 7|n .07 -12,.13 -16,.18 46,.34 38,.5 16,.66 12|w .07 34,.18 -24,.34 -20,.5 4,.66 44|s .1 0|R .07 -11 8 0,.18 -17 9 0,.5 -15 9 0|L .07 9 -7 7,.12 12 -7 7,.18 19 -8 0,.45 18 -8 0,.66 12 -6 0",
                Star = "h .16 26 6 40,.19 42 4 27,.3 190 2 27,.4 312 0 27,.48 232 0 27,.6 32 9 27|e .15 1,.18 0,.585 0,.61 1|w .12 88,.6 88,.66 66|n .1 0|p .14 5,.6 5,.66 0.8" } },
            { "split", new Move { Name = "Split Stars", Len = 0.68f, Do = t => { Saw(t + 0.16f, t + 0.38f, 42f, 10f, 3f, 0f, 1f, true); Saw(t + 0.39f, t + 0.58f, 42f, -12f, 3f, 0f, 1f, true); },
                Body = "h .08 6 -13 30,.13 8 -12 30,.18 20 21 30,.27 4 27 30,.46 12 17 33,.58 23 12 31,.68 -6 22 26|b .08 -60 0,.18 50 0,.46 20 0,.68 140 10|l .08 8 13 30,.13 9 12 30,.18 20 -21 30,.27 4 -27 30,.46 12 -17 33,.58 23 -12 31,.68 18 -5 26"
                     + "|y .06 0|c .08 11,.18 6,.3 5,.5 4,.68 7|n .08 26,.13 28,.18 6,.27 -6,.5 2,.68 12|w .08 0,.5 0,.68 44|s .08 0|u .12 0,.2 5,.28 0|R .08 -12 10 0,.5 -13 10 0|L .08 9 -9 0,.18 13 -9 0,.5 13 -9 0,.68 12 -6 0",
                Star = "h .12 12 3 31,.17 26 17 30,.27 160 64 28,.38 296 0 26,.48 160 -58 28,.58 28 -9 31|e .11 1,.15 0,.585 0,.62 1|g .1 0,.12 1,.59 1,.62 0|w .1 0,.58 0,.68 60|p .1 4,.58 4,.68 0.8" } },
            { "grind", new Move { Name = "Buzzsaw Drop", Len = 1.16f, Do = t => { Slam(t + 0.4f, 190f, 0f, 96f, 8f, 14f); Grind(t + 0.44f, t + 0.84f, 190f, 92f); Burst(t + 0.88f, 190f, 0f, 112f); Saw(t + 0.93f, t + 1.06f, 40f, 0f, 0f); },
                Body = "h .1 -10 17 32,.2 -12 9 50,.27 -10 5 55,.34 25 3 27,.44 20 8 22,.6 21 9 30,.8 24 8 32,.9 -9 19 34,1.0 14 12 38,1.06 24 9 34,1.16 -8 22 26|b .1 130 20,.24 180 60,.34 0 -40,.6 0 20,.9 120 20,1.06 10 10,1.16 140 10"
                     + "|l .1 17 -7 29,.2 4 -12 48,.27 1 -9 52,.34 -6 -19 26,.44 -11 -18 22,.6 9 -8 33,.8 10 -7 33,.9 20 -8 28,1.16 19 -5 26|g .5 0,.56 1,.84 1,.9 0|y .1 0|c .1 13,.2 0,.3 -2,.4 4,.46 14,.58 9,.8 9,.9 11,1.06 5,1.16 7"
                     + "|n .1 22,.2 -12,.27 -24,.34 48,.46 34,.6 14,.8 16,.9 -12,1.06 2,1.16 12|w .1 36,.27 12,.34 -14,.46 0,.6 10,.8 6,.9 44,1.06 10,1.16 44|s .1 0|u .12 0,.24 30,.3 33,.36 22,.45 0|R .12 -12 11 0,.24 -13 9 10,.34 -15 9 8,.45 -15 12 0,1.16 -14 8 0|L .12 11 -9 0,.24 7 -7 15,.34 14 -8 8,.45 15 -10 0,1.16 12 -6 0",
                Star = "h .31 24 4 62,.33 44 2 64,.4 190 0 15,.86 190 0 15,.93 150 -8 52,1.06 32 9 34|e .31 1,.34 0,1.05 0,1.08 1|w .2 0,.86 0,1.06 10,1.16 62|n .28 20,.34 34,.4 0,.86 0,.93 -20,1.06 0|p .26 4,.4 6,.86 6,1.06 4,1.16 0.8|u .36 1,.44 1.2,.86 1.25,1.0 1" } },
            { "pin", new Move { Name = "Pinball", Len = 0.82f, Do = t => { Saw(t + 0.17f, t + 0.58f, 40f, 15f, 5f, 0.25f, 1.15f, false, 0.03f); },
                Body = "h .07 2 -16 28,.12 0 -18 27,.17 24 10 29,.24 16 21 32,.5 15 15 35,.72 26 8 31,.82 -6 22 26|b .07 -100 0,.17 10 0,.24 80 10,.5 20 20,.82 140 10|l .07 8 -14 26,.17 -9 -18 26,.5 9 -12 29,.82 18 -5 26"
                     + "|y .1 0|c .07 9,.17 5,.4 5,.82 7|n .07 20,.17 14,.4 6,.82 12|w .07 -34,.17 34,.3 30,.6 6,.82 44|s .07 -6,.17 6,.4 0|R .07 -10 9 0,.17 -12 9 0|L .07 9 -8 0,.17 14 -8 0,.82 12 -6 0",
                Star = "h .15 26 8 29,.175 40 2 29,.215 112 -32 27,.27 126 30 27,.325 166 -6 27,.38 212 -42 27,.435 214 38 27,.49 260 4 27,.6 150 -20 34,.73 32 8 31|e .15 1,.18 0,.72 0,.75 1|w .12 0,.72 0,.82 62|n .1 0|p .12 5,.72 5,.82 0.8" } },
            { "carve", new Move { Name = "Catch and Carve", Len = 0.64f, Do = t => { Step(t + 0.07f, 0.13f, 74f); Step(t + 0.4f, 0.17f, -74f); Saw(t + 0.1f, t + 0.38f, 52f, 26f, 8f, 0.4f, 1.3f); Dust(t + 0.09f, 74f); },
                Body = "h .07 -12 24 26,.16 21 17 27,.3 22 16 27,.4 16 18 28,.64 -12 21 25|b .07 110 0,.16 30 0,.36 30 0,.64 150 10|l .07 18 -8 28,.16 6 -22 28,.36 4 -22 28,.64 20 -4 26|y .07 40,.16 -40,.3 -300,.38 -372,.46 -360"
                     + "|c .07 12,.16 9,.34 9,.48 6,.64 7|n .07 28,.16 18,.34 16,.48 0,.64 12|w .07 34,.16 -8,.36 -14,.64 44|u .07 0,.14 7,.22 0,.42 0,.5 11,.57 0|R .07 -15 9 3,.16 -10 13 0,.38 -10 13 0,.5 -6 9 8,.58 -14 8 0|L .07 15 -8 7,.16 12 -11 0,.38 12 -11 0,.5 9 -7 9,.58 12 -6 0",
                Star = "e .05 1|w .12 0,.38 0,.56 62|n .1 0|p .08 4,.4 4,.64 0.6|u .1 1.15,.4 1.15,.56 1" } },

            // ---- Stance 2, Orbit: on a wire round you; what the wire crosses is cut too ----
            { "lash", new Move { Name = "Lash", Len = 0.46f, In = 1, Out = 1, Do = t => Saw(t + 0.06f, t + 0.42f, 40f, 16f, 5f, 0f, 1f, false, 0.02f, true),
                Body = "h .09 4 -18 30,.17 20 -14 28,.25 26 9 28,.33 8 23 31,.46 13 13 36|b .09 -100 0,.25 10 0,.33 90 10,.46 20 60|l .1 14 -10 30,.25 -6 -18 28,.46 9 -7 32|g .06 0,.36 0,.46 1|y .08 0|c .09 9,.25 10,.46 7|n .09 14,.25 28,.46 5|w .09 -38,.17 -26,.27 36,.34 40,.46 8|s .25 0|R .1 -13 10 0|L .1 9 -8 3,.2 15 -8 0,.46 11 -7 0",
                Star = "y .0 180,.09 262,.17 318,.28 408,.46 540|c .05 84,.1 120,.17 196,.25 206,.33 138,.46 80|h .24 0 0 27,.46 0 0 30|w .1 -8,.25 0,.46 0|p .1 5,.46 4" } },
            { "back", new Move { Name = "Backlash", Len = 0.48f, In = 1, Out = 1, Do = t => Saw(t + 0.07f, t + 0.44f, 40f, 20f, 7f, 0.25f, 1.1f, false, 0.03f, true),
                Body = "h .1 -4 24 30,.18 18 18 28,.27 25 -8 26,.35 8 -17 30,.48 13 13 36|b .1 120 0,.27 -20 0,.35 -90 10,.48 20 60|l .1 20 -6 28,.27 -8 -17 24,.48 9 -7 32|g .06 0,.38 0,.48 1|y .08 0|c .1 11,.27 12,.48 7|n .1 18,.27 36,.48 5|w .1 48,.18 36,.29 -36,.36 -38,.48 8|s .27 0|R .1 -14 11 0|L .1 10 -8 4,.22 18 -9 0,.48 11 -7 0",
                Star = "y .0 180,.1 92,.18 40,.3 -52,.48 -180|c .05 84,.1 124,.18 206,.27 216,.35 142,.48 80|h .24 0 0 22,.48 0 0 30|w .1 8,.27 0|p .1 5,.48 4" } },
            { "wheel", new Move { Name = "Falling Wheel", Len = 0.62f, In = 1, Out = 1, Do = t => { Slam(t + 0.28f, 118f, 0f, 78f, 26f, 44f, 0.6f); Groove(t + 0.28f, t + 0.4f); },
                Body = "h .09 -12 14 30,.16 -8 9 50,.22 8 5 54,.28 26 3 20,.4 24 4 18,.5 12 10 30,.62 13 13 36|b .16 180 60,.22 0 80,.28 0 -40,.5 20 40,.62 20 60|l .09 -6 -14 30,.16 -4 -9 50,.22 6 -5 54,.28 20 -4 19,.4 20 -4 18,.62 9 -7 32|g .06 0,.5 0,.62 1|y .08 0|c .09 11,.18 -1,.28 14,.4 13,.62 7"
                     + "|n .09 10,.18 -22,.28 54,.4 44,.62 5|w .1 0,.5 0,.62 8|s .1 0|u .1 0,.18 9,.27 0|R .1 -12 10 0,.28 -14 10 0|L .1 9 -8 0,.18 8 -7 9,.28 17 -8 0,.45 16 -8 0,.62 11 -7 0",
                Star = "h .07 6 0 20,.13 34 0 78,.2 100 0 116,.245 162 0 92,.28 206 0 27,.34 222 0 27,.44 120 30 27,.53 30 22 28,.62 0 0 30|y .1 180,.62 180|c .1 80,.62 80|w .08 88,.44 88,.58 0|n .1 0|p .1 5,.62 4|u .2 1.2,.34 1.2,.5 1" } },
            { "cyclone", new Move { Name = "Cyclone", Len = 1.12f, In = 1, Out = 1, Do = t => { Saw(t + 0.14f, t + 0.52f, 40f, 9f, 5f, 0f, 1f, false, 0.02f, true); Saw(t + 0.54f, t + 0.9f, 42f, 46f, 26f, 0.8f, 1.4f, false, 0.05f, true); Wind(t + 0.14f, t + 1.0f); },
                Body = "h .1 -8 -6 24,.2 20 16 34,.84 22 17 36,.96 10 18 44,1.12 13 13 36|b .1 90 0,.2 40 0,.96 40 40,1.12 20 60|l .1 10 9 24,.2 -12 -22 34,.84 -14 -23 36,.96 10 -14 40,1.12 9 -7 32|g .06 0,1.0 0,1.12 1|y .1 -50,.3 200,.5 560,.7 900,.86 1120,.96 1092,1.06 1080"
                     + "|c .1 14,.24 4,.6 2,.86 6,.96 12,1.12 7|n .1 26,.24 4,.6 -6,.86 4,.96 12,1.12 5|w .1 0,.9 0,1.12 8|s .1 0,.3 -10,.84 -10,.96 0|u .1 0,.28 9,.5 15,.72 11,.88 0|R .1 -9 9 0,.28 -4 8 5,.72 -4 8 5,.88 -14 12 0,1.12 -12 9 0|L .1 9 -9 0,.28 9 -4 13,.72 9 -4 13,.88 14 -10 0,1.12 11 -7 0",
                Star = "y .0 180,.14 238,.3 440,.52 790,.7 1060,.88 1290,1.12 1620|c .1 64,.24 92,.5 108,.7 160,.84 180,.96 146,1.12 80|h .3 0 0 24,.62 22 0 28,.84 38 0 30,1.12 0 0 30|w .3 0|n .3 0|p .1 5,1.12 4|u .2 1,.6 1.25,.9 1.25,1.1 1" } },
            { "draw", new Move { Name = "Drawstring", Len = 0.7f, In = 1, Out = 1, Do = t => { Saw(t + 0.1f, t + 0.38f, 40f, 4f, 3f, 0f, 0.9f, false, 0.012f, true); Pull(t + 0.42f, 72f); },
                Body = "h .1 20 20 30,.3 18 23 32,.4 20 18 32,.48 -4 9 27,.58 -4 10 28,.7 13 13 36|b .1 40 0,.48 90 40,.7 20 60|l .1 16 -20 30,.3 16 -23 32,.4 19 -16 32,.48 -3 -9 27,.58 -3 -9 28,.7 9 -7 32|g .06 0,.6 0,.7 1|y .08 0|c .1 5,.36 4,.48 13,.58 12,.7 7|n .1 8,.36 14,.48 -14,.58 -10,.7 5"
                     + "|w .1 0,.7 8|s .1 0|R .1 -12 10 0,.46 -16 11 0|L .1 11 -9 0,.46 12 -10 0,.7 11 -7 0",
                Star = "y .0 180,.1 262,.26 450,.4 610,.5 760,.7 900|c .1 150,.26 172,.38 166,.47 58,.58 58,.7 80|h .3 0 0 26,.7 0 0 30|w .3 0|p .1 5,.7 4" } },
            { "stone", new Move { Name = "Grindstone", Len = 0.86f, In = 1, Out = 1, Do = t => { Saw(t + 0.1f, t + 0.18f, 36f, 4f, 2f); for (int i = 0; i < 5; i++) Saw(t + 0.2f + 0.075f * i, t + 0.21f + 0.075f * i, 46f, 2.5f, 2f, 0.3f, 0.9f, false, 0.012f); Saw(t + 0.62f, t + 0.68f, 60f, 44f, 18f, 0.6f, 1.5f, false, 0.06f); Sparks(t + 0.18f, t + 0.64f); },
                Body = "h .1 -2 16 32,.19 25 5 29,.55 27 5 30,.62 8 10 32,.67 28 3 30,.76 24 6 30,.86 13 13 36|b .1 60 20,.19 0 0,.76 0 0,.86 20 60|l .1 10 -12 30,.19 23 -5 29,.55 25 -5 30,.62 8 -10 32,.67 26 -4 30,.86 9 -7 32|g .06 0,.78 0,.86 1|y .08 0|c .1 8,.19 12,.55 12.5,.62 9,.67 13,.86 7"
                     + "|n .1 2,.19 30,.55 34,.62 10,.67 42,.76 34,.86 5|w .1 20,.19 0,.76 0,.86 8|s .1 0|R .1 -13 9 0,.2 -18 9 0,.76 -18 9 0|L .1 10 -8 4,.19 15 -8 0,.76 17 -8 0,.86 11 -7 0",
                Star = "y .0 180,.09 262,.18 360,.66 360,.72 370,.86 540|c .09 82,.18 86,.55 92,.62 74,.67 128,.73 118,.86 80|h .2 0 0 28,.86 0 0 30|w .1 0,.2 72,.64 72,.72 0|n .1 0|p .2 6,.66 6,.86 4|u .2 1.15,.66 1.25,.8 1" } },

            // ---- The changes: each does its own move and leaves everyone where the next stance wants them ----
            { "reel", new Move { Name = "Reel In", Len = 0.92f, In = 0, Out = 1, Do = t => { Saw(t + 0.2f, t + 0.44f, 44f, 0f, 2f, 0f, 0.8f, false, 0.01f); Haul(t + 0.5f); },
                Body = "h .09 -16 21 25,.14 -4 25 26,.2 26 4 28,.28 12 -17 32,.42 24 2 33,.49 24 4 32,.58 -11 14 29,.7 -8 16 30,.84 10 14 36,.92 13 13 36|b .09 130 -5,.2 0 0,.28 -70 10,.49 10 20,.58 130 30,.92 20 60|l .09 20 -4 27,.2 -8 -20 26,.38 17 -6 32,.49 21 -2 32,.58 -5 -2 28,.7 -3 -4 29,.92 9 -7 32"
                     + "|y .07 20,.2 -16,.36 0,.58 0|c .09 11,.2 10,.38 3,.49 3,.58 14,.7 12,.92 7|n .09 20,.2 32,.38 6,.49 16,.58 -22,.7 -14,.92 5|w .09 50,.2 -36,.38 0,.49 -6,.58 34,.7 26,.92 8|s .2 -6,.4 0|g .78 0,.9 1|R .09 -12 11 0,.2 -15 10 0,.58 -18 11 0,.76 -16 10 0,.92 -12 9 0|L .1 9 -10 4,.19 16 -10 0,.5 14 -9 0,.58 13 -9 0,.92 11 -7 0",
                Star = "h .19 24 6 29,.21 40 -10 29,.31 190 -80 28,.4 318 -40 26,.47 318 44 26,.56 210 78 27,.68 62 66 29,.76 30 42 30,.92 0 0 30|y .05 180|c .68 0,.76 30,.92 80|e .18 1,.21 0|w .14 0,.3 -8,.5 8,.7 0|n .2 0|p .15 5,.92 4" } },
            { "fling", new Move { Name = "Fling Off", Len = 1.0f, In = 1, Out = 0, Do = t => { Saw(t + 0.08f, t + 0.4f, 36f, 3f, 3f, 0f, 0.9f, false, 0.01f, true); Blast(t + 0.45f); Saw(t + 0.47f, t + 0.66f, 46f, 20f, 10f, 0.2f, 1.2f); Saw(t + 0.72f, t + 0.9f, 42f, -8f, 3f); Wind(t + 0.08f, t + 0.44f); },
                Body = "h .1 2 12 27,.3 -2 12 28,.4 -12 16 34,.46 -14 18 36,.58 -6 20 32,.76 16 6 36,.9 26 7 31,1.0 -10 21 26|b .1 60 30,.46 140 30,.76 10 20,1 145 10|l .1 2 -12 27,.3 -2 -12 28,.4 4 -18 36,.46 2 -20 38,.58 12 -14 30,.76 10 -12 30,1 19 -5 26|g .06 0|y .1 60,.3 -240,.4 -345,.46 -372,.6 -366,.74 -360"
                     + "|c .1 13,.3 4,.4 1,.46 3,.58 10,.76 5,1 8|n .1 18,.3 0,.4 -12,.46 -26,.58 10,.76 4,1 12|w .1 0,.4 -10,.46 24,.6 20,.76 0,1 44|s .1 0|u .1 0,.26 9,.4 13,.47 10,.56 0|R .1 -8 9 0,.26 -2 7 5,.38 8 6 14,.44 29 2 24,.5 27 2 20,.58 12 8 0,.74 -4 9 4,.82 -14 9 0|L .1 8 -9 0,.26 4 -5 6,.44 -4 -4 2,.56 -8 -8 0,.76 4 -8 0,.86 13 -8 0,1 12 -6 0",
                Star = "y .0 180,.1 260,.44 720,1.0 720|c .1 66,.38 62,.44 62,.47 62,.66 0|h .2 0 0 27,.44 -6 0 30,.465 6 0 30,.57 200 0 28,.68 330 0 27,.78 210 -22 28,.9 34 8 31|e .89 0,.92 1|w .44 0,.9 0,1 62|n .1 0|p .2 6,.9 5,1 0.8|u .44 1.1,.6 1.25,.85 1" } },
            { "ride", new Move { Name = "Star Ride", Len = 1.12f, In = 0, Out = 1, Do = t => { Step(t + 0.3f, 0.4f, Ride); Plough(t + 0.3f, t + 0.7f); Groove(t + 0.3f, t + 0.68f); Dust(t + 0.3f, Ride); },
                Body = "h .09 -14 18 36,.16 22 10 14,.26 4 24 34,.4 -4 27 32,.64 2 26 34,.76 8 16 52,.9 18 16 28,1.12 13 13 36|b .09 120 30,.16 0 -40,.26 90 20,.76 60 70,1.12 20 60|l .09 18 -8 28,.16 -6 -18 30,.26 12 -24 34,.4 16 -24 28,.64 14 -24 32,.76 4 -18 50,.9 14 -14 26,1.12 9 -7 32|g .96 0,1.1 1"
                     + "|y .2 0,.3 60,.66 64,.76 20,.84 -180,.96 -360|c .09 5,.16 13,.24 4,.34 10,.5 13,.64 9,.7 13,.8 0,.92 13,1.12 7|n .09 0,.16 40,.26 10,.4 16,.64 12,.72 22,.8 4,.92 24,1.12 5|w .09 40,.16 -20,.28 0,.9 0,1.12 8|s .26 0,.4 -12,.62 8,.72 0|r .26 0,.42 -8,.62 6,.72 0"
                     + "|u .17 0,.24 18,.3 11,.68 11,.78 42,.84 40,.93 0|R .16 -14 9 0,.24 -6 9 6,.3 -10 4 0,.7 -10 4 0,.8 -3 7 7,.93 -13 11 0,1.12 -12 9 0|L .1 12 -7 3,.16 16 -8 0,.24 6 -7 9,.3 10 -4 0,.7 10 -4 0,.8 5 -7 9,.93 12 -10 0,1.12 11 -7 0",
                Star = "h .15 24 8 22,.19 30 4 8,.3 0 0 7,.7 0 0 7,.8 40 0 22,.9 30 30 28,1.12 0 0 30|y .05 180|c .8 0,.9 30,1.12 80|e .14 1,.17 0|w .12 0|n .12 0|p .15 6,.7 6,1.12 4|u .2 1.25,.7 1.25,.9 1" } },
            { "flip", new Move { Name = "Moon Flip", Len = 0.96f, In = 1, Out = 0, Do = t => { Step(t + 0.14f, 0.4f, -Ride); Blast(t + 0.3f, 0.2f); Saw(t + 0.62f, t + 0.78f, 44f, 0f, 3f); Dust(t + 0.16f, -60f); },
                Body = "h .12 8 12 20,.2 -6 12 52,.32 2 11 54,.44 12 12 46,.56 20 14 30,.72 22 8 34,.84 26 7 31,.96 -10 21 26|b .12 20 0,.3 20 80,.72 10 10,.96 145 10|l .12 8 -12 20,.2 -6 -12 52,.32 2 -11 54,.44 12 -12 46,.56 14 -16 28,.72 10 -12 30,.96 19 -5 26|g .06 0|y .1 0"
                     + "|p .14 0,.24 -90,.44 -290,.53 -360,.531 0|c .12 14,.2 -2,.34 3,.46 4,.55 14,.7 7,.96 7|n .12 30,.2 -18,.34 -6,.46 20,.55 26,.72 6,.96 12|w .12 0,.72 0,.96 44|s .1 0|u .13 0,.24 30,.34 42,.44 32,.54 0|R .13 -8 8 0,.24 -2 6 2,.38 6 6 8,.54 -12 10 0,.96 -14 8 0|L .13 8 -8 0,.24 4 -6 2,.38 2 -6 8,.54 11 -9 0,.96 12 -6 0",
                Star = "y .0 180,.12 262,.28 420,.44 620,.56 720,.96 720|c .12 84,.28 150,.44 168,.6 120,.82 0|h .14 0 0 28,.34 110 0 24,.54 165 0 26,.66 150 0 28,.83 34 8 31|e .82 0,.85 1|w .1 0,.84 0,.96 62|n .1 0|p .1 6,.84 5,.96 0.8|u .2 1.2,.6 1.2,.84 1" } },
        };

        /// The lists, played into each other.
        static readonly Dictionary<string, string> Shows = new Dictionary<string, string> {
            { "show", "wind rip split grind reel lash back wheel cyclone fling" },
            { "sw-reel", "reel lash fling" }, { "sw-ride", "ride lash flip" }, { "a-pull", "wind reel fling" },
            { "throw", "wind rip split grind" }, { "orbit", "lash back wheel cyclone" },
        };
        /// The chain builder's clips: a move cut out of the list it belongs in, or, for one that isn't in it, out of the moves before it.
        static readonly Dictionary<string, string> Cuts = new Dictionary<string, string> {
            { "c-wind", "throw:0" }, { "c-rip", "throw:1" }, { "c-split", "throw:2" }, { "c-grind", "throw:3" }, { "c-pin", "wind pin:1" }, { "c-carve", "wind carve:1" },
            { "c-lash", "orbit:0" }, { "c-back", "orbit:1" }, { "c-wheel", "orbit:2" }, { "c-cyclone", "orbit:3" }, { "c-draw", "lash draw:1" }, { "c-stone", "lash stone:1" },
        };
        public static float From, To;  // the part of the list a clip shows (s)

        static LightMock m; static List<Vector3> home, ends;  // where each enemy walks back to, and where it will be once every blow has run out
        static readonly Dictionary<int, int> walks = new Dictionary<int, int>(); static readonly List<Vector3> stun = new List<Vector3>();
        static readonly List<KeyValuePair<float, string>> said = new List<KeyValuePair<float, string>>(); static readonly List<Vector4> moved = new List<Vector4>(); static readonly List<Vector2> orbits = new List<Vector2>();
        static readonly List<Action<ArenaApp, bool>> fx = new List<Action<ArenaApp, bool>>(); internal static ArenaApp.KtClip Body, Star;
        static Vector3 V(float x, float y, float z = 0f) => new Vector3(x, y, z);
        static float S(float t, float a, float b) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }
        public static bool Stunned(int k, float t) { foreach (var s in stun) if ((int)s.x == k && t >= s.y && t < s.z) return true; return false; }
        public static string Say(float t) { string s = ""; foreach (var k in said) if (t >= k.Key) s = k.Value; return s; }
        /// How far it is into the Orbit stance: the wire and the gold.
        public static float Orbit(float t) { float o = 0f; foreach (var v in orbits) o = Mathf.Lerp(o, v.y, S(t, v.x, v.x + 0.15f)); return o; }

        // ---- Where the star is (px from where the clip began) ----
        static float K(char c, int i, float t) => Star.At("hhhbbglllyprucnwsRRRLLLeBBE".IndexOf(c) + i, t, 0f);
        public static float Held(float t) => Mathf.Clamp01(K('e', 0, t)); public static float Apart(float t) => Mathf.Clamp01(K('g', 0, t)); public static float Size(float t) => K('u', 0, t); public static float Turn(float t) => K('p', 0, t);
        public static Vector3 Tip(float t) { float a = K('n', 0, t) * Mathf.Deg2Rad, b = K('w', 0, t) * Mathf.Deg2Rad; return V(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Sin(b), Mathf.Cos(a) * Mathf.Cos(b)); }
        public static Vector3 Free(float t, bool mirror = false) { float a = K('y', 0, t) * Mathf.Deg2Rad, r = K('c', 0, t), s = mirror ? -1f : 1f; return m.Base(t) + V(K('h', 0, t) + r * Mathf.Cos(a), s * (K('h', 1, t) + r * Mathf.Sin(a)), K('h', 2, t)); }
        public static Vector3 Hand(float t) { float a = Body.At(9, t, 0f) * Mathf.Deg2Rad, x = Body.At(0, t, 0f) * 1.5f, y = Body.At(1, t, 0f) * 1.5f; return m.Base(t) + V(x * Mathf.Cos(a) - y * Mathf.Sin(a), x * Mathf.Sin(a) + y * Mathf.Cos(a), Body.At(2, t, 0f)); }
        static Vector3 StarAt(float t, bool mirror) => Vector3.Lerp(Free(t, mirror), Hand(t), Held(t));

        public static LightMock Of(string id)
        {
            int only = -1; if (Cuts.TryGetValue(id, out var cut)) { id = cut.Split(':')[0]; only = int.Parse(cut.Split(':')[1]); }
            bool listed = Shows.TryGetValue(id, out var line), show = listed && only < 0; var ids = (listed ? line : id).Split(' '); int st = Moves[ids[0]].In;
            m = new LightMock { Look = new V2(92f, 0f), Glow = t => 0f }; walks.Clear(); fx.Clear(); moved.Clear(); said.Clear(); stun.Clear(); orbits.Clear(); if (st == 1) orbits.Add(new Vector2(-9f, 1f));
            foreach (var p in Stage[st]) m.Foes.Add(new LightMock.Foe { Stand = V(p.x, p.y) });
            home = m.Foes.Select(f => f.Stand).ToList(); ends = home.ToList();
            float lead = show ? 0.35f : 0f, at = lead; var starts = new List<float>(); var body = Begin(Guards[st], lead); var star = Begin(Stars[st], lead);
            if (st == 1) star['y'] = new List<float[]> { new[] { -0.2f, 180f - 480f * (lead + 0.2f) }, new[] { lead, 180f } };  // (circling before it begins)
            for (int i = 0; i < ids.Length; i++)
            {
                var mv = Moves[ids[i]]; starts.Add(at); Lay(body, Parse(mv.Body, false), at, Parse(Guards[mv.In], true)); Lay(star, Parse(mv.Star, false), at, Parse(Stars[mv.In], true), true);
                if (mv.In != mv.Out) orbits.Add(new Vector2(at + (mv.Out == 1 ? 0.4f : 0.35f), mv.Out)); at += mv.Len; st = mv.Out;
                if (show) said.Add(new KeyValuePair<float, string>(starts[i], id == "a-pull" ? (i == 1 ? "ALT  Pull and Blast" : i == 0 ? mv.Name : "ALT  Pull and Blast") : mv.In != mv.Out ? "ALT: STANCE CHANGE  " + mv.Name.ToUpperInvariant() : Stances[mv.In] + "  " + mv.Name));
            }
            float back = show ? 0.3f : 0.14f, tail = show ? 0.4f : 0f; var rest = Parse(Guards[st], true); foreach (var g in rest) g.Value[0] = Copy(g.Value[0], back); Lay(body, rest, at, rest);
            var still = Parse(Stars[st], true); foreach (var g in still) g.Value[0] = Copy(g.Value[0], back); if (st == 1) still['y'] = new List<float[]> { new[] { 0f, 180f }, new[] { back + tail, 180f + 480f * (back + tail) } }; Lay(star, still, at, still, true); m.Len = at + back + tail;
            From = only < 0 ? 0f : starts[only]; To = only < 0 ? m.Len : only + 1 < ids.Length ? starts[only + 1] : at;
            Body = Made(body, m.Len); Star = Made(star, m.Len); m.Body = "";
            m.Base = t => { float x = 0f; foreach (var s in moved) x += s.z * S(t, s.x, s.x + s.y); return V(x, 0f); };
            foreach (var i in Enumerable.Range(0, ids.Length)) foreach (var s in Steps(ids[i])) moved.Add(new Vector4(starts[i] + s.x, s.y, s.z, 0f));
            for (int i = 0; i < ids.Length; i++) Moves[ids[i]].Do(starts[i]);
            m.Fx = (app, glow) => { foreach (var f in fx) f(app, glow); };
            m.Hits.Sort((a, b) => a.T.CompareTo(b.T)); m.Done(); return m;
        }

        // the ground a move covers is known before anything is hit (later moves' blows are worked out from where it stands)
        static List<Vector3> steps; static IEnumerable<Vector3> Steps(string id) { var hold = m; steps = new List<Vector3>(); var list = steps; dry = true; try { Moves[id].Do(0f); } finally { dry = false; steps = null; m = hold; } return list; }
        static bool dry;
        static void Step(float t, float dur, float x) { if (dry) steps.Add(V(t, dur, x)); }

        static Dictionary<char, List<float[]>> Begin(string guard, float lead) { var keys = new Dictionary<char, List<float[]>>(); foreach (var g in Parse(guard, true)) keys[g.Key] = lead > 0f ? new List<float[]> { g.Value[0], Copy(g.Value[0], lead) } : new List<float[]> { g.Value[0] }; return keys; }
        static ArenaApp.KtClip Made(Dictionary<char, List<float[]>> keys, float len) { foreach (var k in keys.Values) k.Add(Copy(k[k.Count - 1], len + 9f)); return new ArenaApp.KtClip(string.Join("|", keys.Select(k => Text(k.Key, k.Value)).ToArray())); }
        static string Text(char c, List<float[]> list) { var inv = System.Globalization.CultureInfo.InvariantCulture; return c + " " + string.Join(",", list.Select(v => string.Join(" ", v.Select(x => x.ToString("0.#####", inv)).ToArray())).ToArray()); }
        static Dictionary<char, List<float[]>> Parse(string s, bool still)
        {
            var o = new Dictionary<char, List<float[]>>(); var inv = System.Globalization.CultureInfo.InvariantCulture;
            foreach (var part in s.Split('|')) { var q = part.Trim(); o[q[0]] = q.Substring(1).Split(',').Select(k => ((still ? "0 " : "") + k.Trim()).Split(' ').Select(x => float.Parse(x, inv)).ToArray()).ToList(); }
            return o;
        }
        static float[] Copy(float[] k, float t) { var c = (float[])k.Clone(); c[0] = t; return c; }

        /// One move's keys from `at`: every channel is held where it has got to, cut off there, and taken on from; one the move has nothing for eases to the guard. Turns go the short way round.
        static void Lay(Dictionary<char, List<float[]>> keys, Dictionary<char, List<float[]>> mine, float at, Dictionary<char, List<float[]>> guard, bool rounds = false)
        {
            foreach (char c in keys.Keys.ToList())
            {
                var list = keys[c]; int wide = list[0].Length - 1; var was = new ArenaApp.KtClip(Text(c, list)); int ch = "hhhbbglllyprucnwsRRRLLLeBBE".IndexOf(c);
                var now = new float[wide + 1]; now[0] = at; for (int i = 0; i < wide; i++) now[i + 1] = was.At(ch + i, at, 0f);
                if (rounds && c == 'y')  // (it only ever goes on: no stop, no turn back)
                {
                    var on = mine.TryGetValue(c, out var of) ? of : guard[c].Select(k => Copy(k, 0.14f)).ToList(); float by = 360f * Mathf.Round((now[1] - on[0][1]) / 360f); list.RemoveAll(k => k[0] >= at - 1e-4f); if (on[0][0] > 0f || Mathf.Abs(now[1] - on[0][1] - by) > 0.5f) list.Add(now);
                    foreach (var k in on) if (at + k[0] > list[list.Count - 1][0] + 1e-4f) list.Add(new[] { at + k[0], k[1] + by }); continue;
                }
                list.RemoveAll(k => k[0] >= at - 1e-4f); if (at > 0f) list.Add(Copy(now, at - 0.0002f));
                var next = mine.TryGetValue(c, out var own) ? own : guard[c].Select(k => Copy(k, 0.14f)).ToList();
                if (c == 'y' || c == 'b') now[1] -= 360f * Mathf.Round((now[1] - next[0][1]) / 360f);
                if (next[0][0] > 0f) list.Add(Copy(now, at)); foreach (var k in next) list.Add(Copy(k.Length == wide + 1 ? k : k.Concat(new float[wide + 1 - k.Length]).ToArray(), at + k[0]));
            }
        }

        // ---- What a move does ----
        static void Hit(int k, float t, float dir, float size, float stop, float shake) { var p = m.Foes[k].At(t); m.Hits.Add(new LightMock.Hit { T = t, At = V(p.x - 5f, p.y, p.z + 26f), Size = size, Dir = dir, Stop = stop, Shake = shake }); }
        static void Felt(float t, float stop, float shake) => m.Hits.Add(new LightMock.Hit { T = t, At = V(-9000f, 0f), Size = 0.01f, Stop = stop, Shake = shake });

        /// An enemy knocked `go`, `up` off its feet, stunned; then it walks back to where it stood (`stays`: this is where it stands now).
        static void Blow(int k, float t, Vector3 go, float up, float dur, float stunned, bool stays = false, bool flash = true)
        {
            var f = m.Foes[k];
            if (walks.TryGetValue(k, out int w))  // (still on its way back: it stops where it has got to)
            {
                var b = f.Blows[w]; float u = Mathf.Clamp01((t - b.T) / b.Dur), o = 1f - (1f - u) * (1f - u); Vector3 rest = b.Go * (1f - o); ends[k] -= rest; go += stays ? rest : Vector3.zero;
                b.Go = b.Go * o; b.Dur = Mathf.Max(0.001f, Mathf.Min(b.Dur, t - b.T)); f.Blows[w] = b; walks.Remove(k);
            }
            f.Blows.Add(new LightMock.Blow { T = t, Dur = dur, Go = go, Up = up }); if (flash) f.Struck.Add(t); ends[k] += go; if (stunned > 0f) stun.Add(V(k, t + dur * 0.8f, t + dur + stunned));
            if (stays) { home[k] = ends[k]; return; }
            Vector3 d = home[k] - ends[k]; if (d.magnitude < 1f) return; f.Blows.Add(new LightMock.Blow { T = t + dur + stunned * 0.5f + 0.03f, Dur = 0.25f + d.magnitude / 130f, Go = d }); walks[k] = f.Blows.Count - 1; ends[k] = home[k];
        }

        /// From `a` to `b`, whoever the star passes within `r` is cut as it gets to them, once: knocked `push` the way it goes (and a little aside), `up` off the floor. `both`: its other half cuts too;
        /// `wire`: so does the wire from the hand to it.
        static void Saw(float a, float b, float r, float push, float up, float stunned = 0f, float size = 1f, bool both = false, float stop = 0.028f, bool wire = false)
        {
            if (dry) return; var left = Enumerable.Range(0, m.Foes.Count).ToList(); int n = 0;
            for (float t = a; t <= b && left.Count > 0; t += 0.002f)
                foreach (int k in left.ToList())
                    for (int half = 0; half < (both ? 2 : 1); half++)
                    {
                        Vector3 p = m.Foes[k].At(t), s = StarAt(t, half == 1), go = s - StarAt(t - 0.004f, half == 1), c = m.Base(t); p.z = s.z = go.z = c.z = 0f; bool near = (p - s).magnitude < r;
                        if (!near && wire) { Vector3 l = s - c; float u = Mathf.Clamp01(Vector3.Dot(p - c, l) / Mathf.Max(1f, l.sqrMagnitude)); near = u > 0.2f && (c + l * u - p).magnitude < 13f; }
                        if (!near) continue;
                        left.Remove(k); if (go.magnitude > 0.01f) go = go.normalized; else go = (p - s).normalized; Vector3 off = (p - c).normalized;
                        Hit(k, t, Mathf.Atan2(go.y, go.x), size, n == 0 ? stop : stop * 0.22f, n == 0 ? 3.5f * size : 1.2f); n++;
                        Vector3 to = wire ? off * push + go * (push * 0.4f) : go * Mathf.Abs(push) + (p - s).normalized * (Mathf.Abs(push) * 0.3f); Blow(k, t, to, up, up > 20f ? 0.5f : 0.26f, stunned); break;
                    }
        }
        /// It comes down at `x`, `y`: everyone within `r` is thrown out from it.
        static void Slam(float t, float x, float y, float r, float push, float up, float stunned = 0.4f)
        {
            if (dry) return; Vector3 c = m.Base(t) + V(x, y); int n = 0; fx.Add((app, glow) => app.FuWave(c, r, t, glow)); var f = m.Floor; m.Floor = app => { f(app); app.FuCracks(c, r * 0.7f, t); };
            foreach (int k in Enumerable.Range(0, m.Foes.Count).OrderBy(k => (m.Foes[k].At(t) - c).magnitude)) { Vector3 d = m.Foes[k].At(t) - c; d.z = 0f; if (d.magnitude > r + 10f) continue; float at = t + 0.0004f * d.magnitude; Hit(k, at, Mathf.Atan2(d.y, d.x), 1.2f, n == 0 ? 0.07f : 0.006f, n == 0 ? 8f : 1f); n++; Blow(k, at, d.normalized * push, up, up > 20f ? 0.5f : 0.3f, stunned); }
            if (n == 0) Felt(t, 0.06f, 7f);
        }
        /// It stays where it came down and turns: everyone within `r` is dragged in to it and cut, again and again.
        static void Grind(float a, float b, float x, float r)
        {
            if (dry) return; Vector3 c = m.Base(a) + V(x, 0f); var caught = new List<int>(); fx.Add((app, glow) => app.FuGrind(c, r, a, b, glow));
            int step = 0; for (float t = a; t < b; t += 0.085f, step++) { int n = 0; for (int k = 0; k < m.Foes.Count; k++) { Vector3 d = m.Foes[k].At(t) - c; d.z = 0f; if (d.magnitude > r + 24f) continue; float at = t + 0.012f * n; if (d.magnitude < 56f && (k + step) % 3 == 0) Hit(k, at, Mathf.Atan2(d.x, -d.y), 0.62f, n == 0 ? 0.008f : 0f, n == 0 ? 2f : 0f); n++; Vector3 side = V(-d.y, d.x).normalized; Blow(k, at, d.normalized * Mathf.Min(0f, 34f - d.magnitude) * 0.5f + side * 11f, 2f, 0.085f, 0f, false, (k + step) % 3 == 0); } }
        }
        /// ... and bursts out of it.
        static void Burst(float t, float x, float y, float r)
        {
            if (dry) return; Vector3 c = m.Base(t) + V(x, y); int n = 0; fx.Add((app, glow) => app.FuWave(c, r, t, glow)); foreach (int k in Enumerable.Range(0, m.Foes.Count)) { Vector3 d = m.Foes[k].At(t) - c; d.z = 0f; if (d.magnitude > r) continue; Hit(k, t + 0.003f * n, Mathf.Atan2(d.y, d.x), 1.35f, n == 0 ? 0.08f : 0.004f, n == 0 ? 9f : 1f); n++; Blow(k, t + 0.003f * n, d.normalized * 54f, 30f, 0.5f, 0.5f); }
        }
        /// The ring drawn shut: everyone is dragged in to `r` from you, and left reeling.
        static void Pull(float t, float r)
        {
            if (dry) return; int n = 0; Felt(t, 0.05f, 6f); foreach (int k in Enumerable.Range(0, m.Foes.Count)) { Vector3 c = m.Base(t), p = m.Foes[k].At(t), d = p - c; d.z = 0f; if (d.magnitude > 200f) continue; Vector3 to = c + d.normalized * (r + 3f * (n % 3)); float at = t + 0.004f * n++; Hit(k, at, Mathf.Atan2(-d.y, -d.x), 0.9f, 0f, 1f); Blow(k, at, to - p, 9f, 0.16f, 0.6f); Vector3 from = p; fx.Add((app, glow) => app.FuDrag(from, to, at, 0.16f, glow)); }
        }
        /// Reeled in: it comes round behind them, and the wire brings them all to you.
        static void Haul(float t)
        {
            if (dry) return; Felt(t, 0.06f, 7f); var spots = Stage[1].Select(p => m.Base(t) + V(p.x, p.y)).ToList(); int n = 0;
            foreach (int k in Enumerable.Range(0, m.Foes.Count).OrderByDescending(k => Mathf.Abs(m.Foes[k].At(t).y)).ThenBy(k => m.Foes[k].At(t).x)) { Vector3 p = m.Foes[k].At(t), to = spots.OrderBy(q => (q - p).magnitude + (q.y * p.y < 0f ? 120f : 0f) - (Mathf.Abs(q.y) > 80f ? 90f : 0f)).First(); spots.Remove(to); float at = t + 0.02f + 0.008f * n++; Hit(k, at, MathX.Pi, 0.8f, 0.003f, 1f); Blow(k, at, to - ends[k], 16f, 0.26f, 0.5f, true); Vector3 from = p; fx.Add((app, glow) => app.FuDrag(from, to, at, 0.26f, glow)); }
        }
        /// Everyone round you thrown out to where the Throw stance wants them: in front, at a distance.
        static void Blast(float t, float after = 0f)
        {
            if (dry) return; Vector3 b = m.Base(t), e = m.Base(t + 9f); float late = 9f; foreach (var s in moved) if (s.x >= t - 0.35f) late = Mathf.Min(late, s.x + s.y); if (late < 9f) e = m.Base(late); var spots = Stage[0].Select(p => e + V(p.x, p.y)).ToList(); int n = 0; fx.Add((app, glow) => app.FuWave(b, 150f, t, glow));
            foreach (int k in Enumerable.Range(0, m.Foes.Count).OrderByDescending(k => m.Foes[k].At(t).x)) { Vector3 p = m.Foes[k].At(t), to = spots.OrderBy(q => (q - p).magnitude + (q.y * p.y < 0f ? 60f : 0f)).First(); spots.Remove(to); float at = t + 0.012f * n; Hit(k, at, Mathf.Atan2(to.y - p.y, to.x - p.x), 1.2f, n == 0 ? 0.08f : 0.005f, n == 0 ? 9f : 1f); n++; Blow(k, at, to - ends[k], 30f, 0.5f, 0.4f, true); }
        }
        /// Ridden through them: whoever it gets to goes off to the side, and ends up in the circle round where you get off.
        static void Plough(float a, float b)
        {
            if (dry) return; Vector3 end = m.Base(b + 0.2f); var spots = Stage[1].Select(p => end + V(p.x, p.y)).ToList(); int n = 0;
            foreach (int k in Enumerable.Range(0, m.Foes.Count).OrderBy(k => m.Foes[k].At(a).x)) { float t = a; Vector3 p = m.Foes[k].At(t); while (t < b && m.Base(t).x + 34f < p.x) t += 0.002f; Vector3 to = spots.OrderBy(q => (q - p).magnitude + (q.y * p.y < 0f ? 70f : 0f)).First(); spots.Remove(to); Hit(k, t + 0.002f * n, p.y >= 0f ? 1f : -1f, 1.15f, n == 0 ? 0.05f : 0.014f, n == 0 ? 6f : 2.5f); n++; Blow(k, t + 0.002f * n, to - ends[k], 26f, 0.45f, 0.5f, true); }
        }

        static void Groove(float a, float b) { if (dry) return; var f = m.Floor; var way = new List<KeyValuePair<float, Vector3>>(); for (float t = a; t <= b; t += 0.01f) way.Add(new KeyValuePair<float, Vector3>(t, StarAt(t, false))); m.Floor = app => { f(app); app.FuGroove(way); }; fx.Add((app, glow) => app.FuSparks(way, glow)); }
        static void Sparks(float a, float b) { if (dry) return; var way = new List<KeyValuePair<float, Vector3>>(); for (float t = a; t <= b; t += 0.012f) way.Add(new KeyValuePair<float, Vector3>(t, StarAt(t, false) + V(14f, 0f))); fx.Add((app, glow) => app.FuSparks(way, glow)); }
        static void Wind(float a, float b) { if (!dry) fx.Add((app, glow) => app.FuWind(a, b, glow)); }
        static void Dust(float t, float far) { if (dry) return; for (int i = 0; i < 9; i++) { float at = t + 0.02f * i, y = i % 2 == 0 ? 9f : -9f; Vector3 p = m.Base(at) + V(-6f, y); fx.Add((app, glow) => app.HqPuff(p, V(-Mathf.Sign(far) * 0.8f, y * 0.06f), at, glow)); } }
        public static Vector3 BaseAt(float t) => m.Base(t);
    }

    public partial class ArenaApp
    {
        static bool FuOn => LkNow != null && FumaMocks.Body != null;
        static readonly Rgba FuViolet = new Rgba(0.62f, 0.5f, 1f), FuGold = new Rgba(1f, 0.74f, 0.36f), FuDust = new Rgba(0.56f, 0.54f, 0.62f), FuStone = new Rgba(0.3f, 0.29f, 0.36f);
        static Rgba FuCol(float t) => FuViolet.Mix(FuGold, FumaMocks.Orbit(t));

        /// NjTick: the whole list as the move it is in.
        void FuBody(Player p, NjBody b, float now)
        {
            if (!FuOn || p.Id != game.MyId) return; b.Kind = 1; b.Clip = FumaMocks.Body; b.At = now - LkT; b.Set = now - 9f; b.Alt = false; b.Run = 0f;
        }

        // --- The star -----------------------------------------------------------------------------------------------------------

        Vector3 fuHand; bool fuHas; float fuSpin, fuWas = -1f;
        struct FuSpot { public Vector3 P, N; public float R, T, Hot; }
        readonly List<FuSpot>[] fuWay = { new List<FuSpot>(), new List<FuSpot>() };
        const float FuLife = 0.17f;

        /// WpFlush: the star in its hand isn't drawn there (DrawFumaWorld has it), only looked at.
        bool FuSee(Player p, WpItem w, Vector3 at)
        {
            if (!FuOn || w.G == null || w.G.Name != "Fuma" || p.Id != game.MyId) return false; fuHand = M3W(at); fuHas = true; return true;
        }

        int fuFrame = -1; readonly Vector3[] fuAt = new Vector3[2], fuUp = new Vector3[2];
        /// Where the star (and its other half) is now, and has been: once a frame, whichever pass is first.
        void FuTick()
        {
            if (fuFrame == Time.frameCount) return; fuFrame = Time.frameCount;
            float t = LkT, e = FumaMocks.Held(t), dt = fuWas < 0f || LkReal < fuWas ? 0f : LkReal - fuWas; fuWas = LkReal; fuSpin += FumaMocks.Turn(t) * dt * MathX.Tau; float apart = FumaMocks.Apart(t);
            for (int half = 0; half < 2; half++)
            {
                var way = fuWay[half]; if (half == 1 && apart <= 0.5f) { while (way.Count > 0 && LkReal - way[0].T > FuLife) way.RemoveAt(0); continue; }
                Vector3 at = Vector3.Lerp(LkAt(FumaMocks.Free(t, half == 1)), fuHas ? fuHand : LkAt(FumaMocks.Hand(t)), e), N = FumaMocks.Tip(t); if (half == 1) N.y = -N.y;
                if (e > 0f) { float a = Mathf.Lerp(0f, FumaMocks.Body.At(KtYaw, t, 0f), e) * Mathf.Deg2Rad; N = new Vector3(N.x * Mathf.Cos(a) - N.y * Mathf.Sin(a), N.x * Mathf.Sin(a) + N.y * Mathf.Cos(a), N.z); }
                fuAt[half] = at; fuUp[half] = N;
                if (way.Count == 0 || LkReal > way[way.Count - 1].T)
                {
                    float v = way.Count == 0 ? 0f : (at - way[way.Count - 1].P).magnitude / Mathf.Max(0.004f, LkReal - way[way.Count - 1].T);
                    way.Add(new FuSpot { P = at, N = N, R = 24f * FuPx * FumaMocks.Size(t), T = LkReal, Hot = Mathf.Clamp01((v - 180f) / 420f) * Mathf.Lerp(1f, 0.8f * Mathf.Clamp01((FumaMocks.Turn(t) - 2f) / 1.5f), e) });
                }
                while (way.Count > 0 && LkReal - way[0].T > FuLife) way.RemoveAt(0);
            }
        }
        const float FuPx = 1.25f;

        void FuWorld() { FuTick(); bool apart = FumaMocks.Apart(LkT) > 0.5f; for (int half = 0; half < (apart ? 2 : 1); half++) FuStar(fuAt[half], fuUp[half], half == 1 ? -fuSpin : fuSpin, FuPx * FumaMocks.Size(LkT), FuHot(LkT), apart ? half + 1 : 0); }
        static float FuHot(float t) { float h = 0f; foreach (var v in LkNow.Hits) { float a = LkAge(v.T); if (a >= 0f && a < 0.12f && v.Size > 0.1f) h = Mathf.Max(h, 1f - a / 0.12f); } return h; }

        static readonly Dictionary<int, BmPart[]> fuHalves = new Dictionary<int, BmPart[]>();
        /// Two of its four blades, by where round the hub each face is.
        static BmPart FuHalf(BmPart p, int half)
        {
            if (!fuHalves.TryGetValue(p.Id, out var two))
            {
                two = new BmPart[2];
                for (int h = 0; h < 2; h++)
                {
                    var q = p.Dyed(c => c); var map = new int[p.T.Length / 3]; var tri = new List<ushort>(); var bias = new List<float>();
                    for (int i = 0; i < map.Length; i++)
                    {
                        Vector3 c = (p.V[p.T[i * 3]] + p.V[p.T[i * 3 + 1]] + p.V[p.T[i * 3 + 2]]) / 3f; float r = Mathf.Sqrt(c.x * c.x + c.y * c.y); int blade = Mathf.FloorToInt(Mathf.Repeat((Mathf.Atan2(c.y, c.x) + 0.72f) / (MathX.Pi / 2f), 4f));
                        bool mine = r < 6.4f || blade % 2 == h; map[i] = mine ? tri.Count / 3 : -1; if (!mine) continue; for (int k = 0; k < 3; k++) tri.Add(p.T[i * 3 + k]); if (p.Bias != null && i < p.Bias.Length) bias.Add(p.Bias[i]);
                    }
                    var edge = new List<ushort>(); for (int i = 0; i + 3 < p.E.Length; i += 4) { int a = p.E[i + 2] == 65535 ? -1 : map[p.E[i + 2]], b = p.E[i + 3] == 65535 ? -1 : map[p.E[i + 3]]; if (a < 0 && b < 0) continue; if (a < 0) { a = b; b = -1; } edge.Add(p.E[i]); edge.Add(p.E[i + 1]); edge.Add((ushort)a); edge.Add(b < 0 ? (ushort)65535 : (ushort)b); }
                    q.T = tri.ToArray(); q.E = edge.ToArray(); if (p.Bias != null) q.Bias = bias.ToArray(); two[h] = q;
                }
                fuHalves[p.Id] = two;
            }
            return two[half];
        }

        /// The game's star at `at`, its disc's `N` any way up, turned `spin`. `half`: 1 or 2, only those blades.
        void FuStar(Vector3 at, Vector3 N, float spin, float px, float hot, int half)
        {
            var g = WpFind("Fuma", Kit.Knight); if (g == null) return; V2 c = new V2(at.x, at.y); WpBegin(c, 0f, MsHeroU, new Rgba(0.9f, 0.93f, 1f), out var keep); mAlpha = 1f;
            N = N.normalized; Vector3 U = Vector3.Cross(Mathf.Abs(N.x) < 0.9f ? new Vector3(1f, 0f, 0f) : new Vector3(0f, 1f, 0f), N).normalized, W = Vector3.Cross(N, U), x = U * Mathf.Cos(spin) + W * Mathf.Sin(spin);
            BmPlace(new Vector3(0f, 0f, at.z / mU), x, N); bmScale = px / mU; bmTint = Rgba.White; bmHot = new Rgba(0f, 0f, 0f, 0f).Mix(FuCol(LkT), 0.3f * hot);
            var part = g.M.Part(g.Name, BmLevel); BmDraw(half == 0 ? part : FuHalf(part, half - 1), 1f, 0f); bmTint = Rgba.White; bmHot = default(Rgba);
            MsEnd(MsHeroIds - 4200000 - half, 0f, 0); WpEnd(keep);
        }

        /// What it leaves in the air: a band as wide as the star, both its rims bright; the blur of its blades; and the wire.
        void FuWake(bool glow)
        {
            if (!FuOn) return; FuTick(); float t = LkT; Rgba col = FuCol(t), rim = col.Mix(Rgba.White, 0.6f);
            foreach (var way in fuWay)
            {
                if (way.Count < 2) continue; var end = way[way.Count - 1]; EfBegin(new V2(end.P.x, end.P.y), end.P.z); const int cut = 6; bool edged = false; Vector3 side = Vector3.zero;
                for (int i = 1; i < way.Count; i++)
                {
                    FuSpot a = way[Mathf.Max(0, i - 2)], b = way[i - 1], c = way[i], d = way[Mathf.Min(way.Count - 1, i + 1)]; if (b.Hot + c.Hot < 0.05f || c.T - b.T > 0.05f) { edged = false; continue; } Vector3 was = b.P;
                    float ea = b.Hot * Mathf.Clamp01(1f - (LkReal - b.T) / FuLife);
                    for (int k = 1; k <= cut; k++)
                    {
                        float u = k / (float)cut, e = Mathf.Lerp(b.Hot, c.Hot, u) * Mathf.Clamp01(1f - (LkReal - Mathf.Lerp(b.T, c.T, u)) / FuLife); Vector3 q = NodCurve(a.P, b.P, c.P, d.P, u), go = q - was; if (go.magnitude < 0.3f) continue; Vector3 N = Vector3.Lerp(b.N, c.N, u), ahead = k < cut ? NodCurve(a.P, b.P, c.P, d.P, u + 1f / cut) - was : d.P - was, s = Vector3.Cross(N, ahead.magnitude > 0.3f ? ahead : go).normalized * Mathf.Lerp(b.R, c.R, u); if (edged && Vector3.Dot(s, side) < 0f) s = -s; if (!edged) side = s; float w0 = 0.35f + 0.6f * ea, w1 = 0.35f + 0.6f * e;
                        EfSliceAt(new V2(q.x, q.y));
                        if (glow) TmStrip(was - side * w0, q - s * w1, q + s * w1, was + side * w0, col.WithAlpha(0.2f * ea), col.WithAlpha(0.2f * e), col.WithAlpha(0.2f * e), col.WithAlpha(0.2f * ea));
                        else
                        {
                            TmStrip(was - side * w0, q - s * w1, q + s * w1, was + side * w0, col.WithAlpha(0.3f * ea), col.WithAlpha(0.3f * e), col.WithAlpha(0.3f * e), col.WithAlpha(0.3f * ea));
                            for (int k2 = -1; k2 <= 1; k2 += 2) TmStrip(was + side * (w0 * k2), q + s * (w1 * k2), q + s * (w1 * 0.8f * k2), was + side * (w0 * 0.8f * k2), rim.WithAlpha(0.95f * ea), rim.WithAlpha(0.95f * e), rim.WithAlpha(0.1f * e), rim.WithAlpha(0.1f * ea));
                        }
                        was = q; ea = e; side = s; edged = true;
                    }
                }
                EfEnd();
            }
            // the blades' blur: a thin ring where their points go round
            for (int half = 0; half < (FumaMocks.Apart(t) > 0.5f ? 2 : 1); half++)
            {
                var way = fuWay[half]; if (way.Count == 0) continue; var s = way[way.Count - 1]; float on = Mathf.Clamp01((FumaMocks.Turn(t) - 1.5f) / 2.5f); if (on <= 0f) continue; Vector3 U = Vector3.Cross(Mathf.Abs(s.N.x) < 0.9f ? new Vector3(1f, 0f, 0f) : new Vector3(0f, 1f, 0f), s.N).normalized, W = Vector3.Cross(s.N, U); EfBegin(new V2(s.P.x, s.P.y), s.P.z);
                for (int i = 0; i < 24; i++) { float a0 = i * MathX.Tau / 24f, a1 = (i + 1) * MathX.Tau / 24f; Vector3 p0 = U * Mathf.Cos(a0) + W * Mathf.Sin(a0), p1 = U * Mathf.Cos(a1) + W * Mathf.Sin(a1); float lit = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(a0 * 2f - fuSpin)); TmStrip(s.P + p0 * (s.R * 0.66f), s.P + p1 * (s.R * 0.66f), s.P + p1 * (s.R * 0.99f), s.P + p0 * (s.R * 0.99f), col.WithAlpha(0f), col.WithAlpha(0f), (glow ? col : rim).WithAlpha((glow ? 0.25f : 0.4f) * on * lit), (glow ? col : rim).WithAlpha((glow ? 0.25f : 0.4f) * on * lit)); }
                EfEnd();
            }
            float orb = FumaMocks.Orbit(t) * (1f - FumaMocks.Held(t)); if (orb > 0.02f && fuHas && fuWay[0].Count > 0)
            {
                Vector3 h = fuHand, e = fuWay[0][fuWay[0].Count - 1].P; EfBegin(new V2((h.x + e.x) * 0.5f, (h.y + e.y) * 0.5f), h.z); Vector3 was = h; const int n = 10; float len = (e - h).magnitude, sag = Mathf.Max(0f, 9f - len * 0.04f);
                for (int i = 1; i <= n; i++) { float u = i / (float)n; Vector3 q = Vector3.Lerp(h, e, u); q.z -= sag * Mathf.Sin(MathX.Pi * u); EfBar(was, q, glow ? 4f : 1.3f, glow ? 4f : 1.3f, rim.WithAlpha((glow ? 0.18f : 0.85f) * orb), rim.WithAlpha((glow ? 0.18f : 0.85f) * orb)); was = q; }
                EfEnd();
            }
        }

        // --- What the moves throw up ----------------------------------------------------------------------------------------------

        /// Struck down, or burst out: a ring, dust, stone.
        public void FuWave(Vector3 px, float r, float t, bool glow)
        {
            float a = LkAge(t); if (a < 0f || a > 0.9f) return; V2 c = Lk2(LkAt(px)); int seed = (int)(t * 811f); float u = Mathf.Clamp01(a / 0.34f), f = 1f - u; Rgba col = FuCol(t); EfBegin(c, 6f);
            if (glow) { if (u < 1f) { EfPuff(c, 8f, r * (0.35f + 0.3f * u), col.WithAlpha(0.5f * f * f)); EfWave(c, r * KnUp(u), 20f * f + 2f, col.WithAlpha(0.35f * f)); } EfEnd(); return; }
            if (u < 1f) { EfWave(c, r * KnUp(u), 17f * f + 2f, col.WithAlpha(0.7f * f)); EfWave(c, r * 0.96f * KnUp(u), 6f * f + 1f, Rgba.White.WithAlpha(0.9f * f)); }
            for (int i = 0; i < 14; i++) { float g = i * MathX.Tau / 14f + 0.4f * EfNoise(seed + i * 5), v = Mathf.Clamp01(a / (0.6f + 0.2f * EfNoise(seed + i))); if (v < 1f) EfPuff(c + V2.FromAngle(g) * (r * (0.3f + 0.7f * KnUp(v))), 4f + 15f * v, 6f + 11f * v, FuDust.WithAlpha(0.3f * (1f - v))); }
            for (int i = 0; i < 12; i++) { float g = i * 2.4f + seed, v = a / (0.5f + 0.15f * EfNoise(seed + i * 3)); if (v >= 1f) continue; float z = 3f + (52f + 30f * EfNoise(seed + i * 7)) * 4f * v * (1f - v); V2 q = c + V2.FromAngle(g) * (r * (0.2f + 0.6f * v)); EfShard(new Vector3(q.X, q.Y, z), 3.8f * (1f - 0.4f * v), a * 9f + i, i % 4 == 0 ? col : FuStone); }
            EfEnd();
        }

        public void FuCracks(Vector3 px, float r, float t)
        {
            float a = LkAge(t); if (a < 0f || a > 1.2f) return; V2 c = Lk2(LkAt(px)); int seed = (int)(t * 531f); float cool = Mathf.Clamp01(1f - (a - 0.6f) / 0.6f), grow = Mathf.Clamp01(a / 0.08f), hot = Mathf.Clamp01(1f - a / 0.6f); Rgba col = FuCol(t);
            for (int i = 0; i < 9; i++) { float g = i * MathX.Tau / 9f + 0.3f * EfNoise(seed + i), len = r * (0.75f + 0.3f * EfNoise(seed + i * 5)) * grow; V2 was = c; for (int k = 1; k <= 3; k++) { V2 n = c + V2.FromAngle(g + 0.2f * EfNoise(seed + i * 9 + k)) * (len * k / 3f); Line(was, n, 4f * (1f - 0.7f * k / 3f), new Rgba(0.03f, 0.03f, 0.05f, 0.85f * cool)); if (hot > 0f) Line(was, n, 1.7f * (1f - 0.7f * k / 3f), col.WithAlpha(hot)); was = n; } }
        }

        /// The floor cut open where it went along it.
        public void FuGroove(List<KeyValuePair<float, Vector3>> way)
        {
            for (int i = 1; i < way.Count; i++)
            {
                float a = LkAge(way[i].Key); if (a < 0f || a > 1.1f) continue; V2 p = Lk2(LkAt(way[i - 1].Value)), q = Lk2(LkAt(way[i].Value)); float cool = Mathf.Clamp01(1f - (a - 0.5f) / 0.6f), hot = Mathf.Clamp01(1f - a / 0.5f);
                Line(p, q, 7f, new Rgba(0.03f, 0.03f, 0.05f, 0.85f * cool)); if (hot > 0f) { Line(p, q, 11f, FuGold.WithAlpha(0.2f * hot)); Line(p, q, 2.6f, FuGold.Mix(Rgba.White, 0.5f * hot).WithAlpha(hot)); }
            }
        }
        /// ... and the sparks it throws behind it.
        public void FuSparks(List<KeyValuePair<float, Vector3>> way, bool glow)
        {
            for (int i = 1; i < way.Count; i++)
            {
                float a = LkAge(way[i].Key); if (a < 0f || a > 0.42f) continue; Vector3 s = LkAt(way[i].Value), go = way[i].Value - way[i - 1].Value; V2 c = new V2(s.x, s.y); float ang = go.magnitude < 0.5f ? 0f : Mathf.Atan2(-go.y, -go.x); EfBegin(c, 8f);
                for (int k = 0; k < 4; k++)
                {
                    int seed = i * 37 + k * 11; float life = 0.22f + 0.16f * Mathf.Abs(EfNoise(seed)), v = a / life; if (v >= 1f) continue; V2 d = V2.FromAngle(ang + 0.9f * EfNoise(seed + 3)); float sp = 90f + 150f * Mathf.Abs(EfNoise(seed + 5)), up = 120f + 110f * Mathf.Abs(EfNoise(seed + 7)), z0 = way[i].Value.z > 30f ? way[i].Value.z : 4f, z = z0 + up * a - 430f * a * a; if (z < 1f) continue;
                    V2 q = c + d * (sp * a), w = q - d * (sp * 0.035f); EfBar(new Vector3(q.X, q.Y, z), new Vector3(w.X, w.Y, Mathf.Max(0.5f, z - (up - 860f * a) * 0.035f)), glow ? 4.4f : 2.2f, 0.3f, FuGold.Mix(Rgba.White, 0.5f * (1f - v)).WithAlpha((glow ? 0.5f : 1f) * (1f - v)), FuGold.WithAlpha(0f));
                }
                if (!glow && i % 3 == 0) EfPuff(c + V2.FromAngle(ang) * (16f * KnUp(a / 0.42f)), 4f + 12f * a / 0.42f, 5f + 11f * a / 0.42f, FuDust.WithAlpha(0.3f * (1f - a / 0.42f)));
                EfEnd();
            }
        }

        /// Turning on the spot: the air drawn in to it, sparks flung off it.
        public void FuGrind(Vector3 px, float r, float t0, float t1, bool glow)
        {
            if (LkT < t0 || LkT > t1 + 0.1f) return; V2 c = Lk2(LkAt(px)); float a = LkAge(t0), on = Mathf.Clamp01(a / 0.08f) * Mathf.Clamp01((t1 + 0.1f - LkT) / 0.1f); Rgba col = FuCol(LkT); EfBegin(c, 8f);
            for (int k = 0; k < 4; k++)  // arms of wind going in
            {
                float a0 = a * 15f + k * MathX.Tau / 4f; Vector3 was = Vector3.zero; const int n = 12; for (int i = 0; i <= n; i++) { float w = i / (float)n; V2 q = c + V2.FromAngle(a0 - 1.9f * w) * (30f + (r - 24f) * w); Vector3 v = new Vector3(q.X, q.Y, 7f + 10f * w); if (i > 0) EfBar(was, v, (glow ? 9f : 4.6f) * (1f - w), (glow ? 9f : 4.6f) * (1f - w), col.WithAlpha((glow ? 0.3f : 0.75f) * on * (1f - w)), col.WithAlpha((glow ? 0.3f : 0.75f) * on * (1f - w))); was = v; }
            }
            for (int i = 0; i < 26; i++) { float f = Mathf.Repeat(a * 3.4f + i * 0.382f, 1f), g = a * 9f + i * 2.4f + Mathf.Floor(a * 3.4f + i * 0.382f) * 1.3f; V2 d = V2.FromAngle(g), q = c + d * (22f + 64f * f); float z = 12f + 46f * f - 52f * f * f; EfBar(new Vector3(q.X, q.Y, z), new Vector3(q.X - d.X * 11f, q.Y - d.Y * 11f, z - 5f * (1f - 2f * f)), glow ? 4.6f : 2.3f, 0.3f, FuGold.Mix(Rgba.White, 0.6f * (1f - f)).WithAlpha((glow ? 0.5f : 1f) * on * (1f - f)), FuGold.WithAlpha(0f)); }
            if (!glow) for (int i = 0; i < 9; i++) { float f = Mathf.Repeat(a * 1.8f + i * 0.383f, 1f); EfPuff(c + V2.FromAngle(i * 1.7f - a * 3f) * (r * (1f - 0.6f * f)), 4f + 8f * f, 8f, FuDust.WithAlpha(0.26f * on * Mathf.Sin(MathX.Pi * f))); }
            EfEnd();
        }

        /// The air it drags round with it.
        public void FuWind(float t0, float t1, bool glow)
        {
            if (LkT < t0 || LkT > t1) return; float u = (LkT - t0) / (t1 - t0), on = Mathf.Clamp01(u * 6f) * Mathf.Clamp01((1f - u) * 4f); V2 c = Lk2(LkAt(FumaMocks.BaseAt(LkT))); Vector3 star = FumaMocks.Free(LkT) - FumaMocks.BaseAt(LkT); float ang = Mathf.Atan2(star.y, star.x), r0 = new V2(star.x, star.y).Length; Rgba col = FuCol(LkT); EfBegin(c, 8f);
            for (int k = 0; k < 3; k++) { float a0 = ang - 0.5f - k * 2.1f, r = r0 * (0.55f + 0.2f * k), z = 7f + 13f * k; const int n = 16; Vector3 was = Vector3.zero; for (int i = 0; i <= n; i++) { float w = i / (float)n; V2 q = c + V2.FromAngle(a0 - 1.8f * w) * r; Vector3 v = new Vector3(q.X, q.Y, z); if (i > 0) { Rgba x = (k == 1 ? Rgba.White.Mix(col, 0.4f) : col).WithAlpha((glow ? 0.22f : 0.55f) * on * (1f - w)); EfBar(was, v, (glow ? 7f : 3.2f) * (1f - w), (glow ? 7f : 3.2f) * (1f - w), x, x); } was = v; } }
            if (!glow) for (int i = 0; i < 12; i++) { float f = Mathf.Repeat(LkReal * 1.9f + i * 0.383f, 1f); EfPuff(c + V2.FromAngle(ang * 0.6f + i * 1.7f) * (r0 * (0.5f + 0.6f * f)), 4f + 14f * f, 5f + 7f * f, FuDust.WithAlpha(0.28f * on * (1f - f))); }
            EfEnd();
        }

        /// Dragged along on the wire.
        public void FuDrag(Vector3 from, Vector3 to, float t, float dur, bool glow)
        {
            float a = LkAge(t); if (a < 0f || a > dur + 0.2f) return; float u = KnUp(Mathf.Clamp01(a / dur)), f = 1f - Mathf.Clamp01((a - dur) / 0.2f); Vector3 p = LkAt(new Vector3(from.x, from.y, 20f)), q = LkAt(Vector3.Lerp(new Vector3(from.x, from.y, 20f), new Vector3(to.x, to.y, 20f), u)); Rgba col = FuCol(LkT); EfBegin(new V2(q.x, q.y), 18f);
            EfBar(p, q, 0.5f, (glow ? 14f : 6f) * f, col.WithAlpha(0f), col.WithAlpha((glow ? 0.35f : 0.65f) * f)); if (!glow) { EfBar(p, q, 0.3f, 2f * f, Rgba.White.WithAlpha(0f), Rgba.White.WithAlpha(0.8f * f)); EfPuff(new V2(q.x, q.y), 4f + 16f * a, 6f + 12f * a, FuDust.WithAlpha(0.3f * f)); } EfEnd();
        }
    }
}
