using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// RAPCLIP=<id>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d; rapmock.sh runs it, 1 player): the Rapier's two-stance rework acted out by the real figure, rapier and enemies in the real arena
// (RapMocks below): a move (RapMocks.Moves) by itself, or a list of them in RapMocks.Shows played into each other (`loop`: Point's chain, the switch, Edge's chain, the switch back).
// `game`: the Rapier as it's built, played by the game: Point's chain, Passata, Edge's chain, Riposte (shots come in at it). Nothing else here is played by the game's rules; Docs/RapierRework.md says what each move is.
// It borrows the Lightbringer mockup's stage (ShotLightMock.cs: LightMock, the hits, the shots). rapmock.sh compiles copies of a few of the game's files that ask this one first.
static partial class Shot {
  static bool RapClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("RAPCLIP"); if (env == null) return false;
    var inv = CultureInfo.InvariantCulture; Func<string, string, string> var_ = (k, no) => Environment.GetEnvironmentVariable(k) ?? no;
    var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1;
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    var g = host.Game; g.Bot = false; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    int altIn = 0; bool today = q[0] == "game"; var m = today ? null : RapMocks.Of(q[0]); V2 home = new V2(560f, 330f);
    me.Kit = Kit.Knight; me.Role = Role.Dps; me.Stats = new Stats(); me.Def = Defs.Get(Role.Dps); me.Weapon = Defs.WeaponOf(WeaponId.Rapier); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f; me.Combo = 0;
    foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    var foes = new List<Enemy>(); Func<EnemyType, V2, Enemy> put = (type, at) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; return e; };
    if (today) foreach (var at in RapMocks.Stage[0]) foes.Add(put(EnemyType.Grunt, home + new V2(at.x, at.y))); else foreach (var f in m.Foes) foes.Add(put(f.Type, home + LightMocks.XY(f.At(0f))));
    V2 away = new V2(1560f, 60f); var far = put(EnemyType.Brute, away);  // (the fight goes on)
    float zoom = float.Parse(var_("LKZOOM", "4.6"), inv); V2 look = new V2(52f, -16f);
    int from = q.Length > 2 ? int.Parse(q[2]) : today ? 0 : Mathf.RoundToInt(m.Real(RapMocks.From) * 60f), len = q.Length > 3 ? int.Parse(q[3]) : today ? 560 : Mathf.RoundToInt(m.Real(RapMocks.To) * 60f), n = 0;
    var steps = new List<string>(); var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(1275f, 5f, 0f); set("aimLine", false);
    var rattle = typeof(ArenaApp).GetMethod("Rattle", f2); float was = -1f, eye = 0f;
    ArenaApp.LkHome = home; ArenaApp.LkNow = m;
    for (int i = -30; i < len; i++) {
      float real = Mathf.Max(0f, i / 60f), t = today ? real : m.Script(real); ArenaApp.LkT = t; ArenaApp.LkReal = real; int at = i;
      g.State = MatchState.Fighting; me.Hp = me.MaxHp; me.InvulnT = 9f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); if (!today) { me.FireCd = 1f; g.Effects.Clear(); g.Zones.Clear(); g.Bullets.Clear(); }
      foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
      if (today) {
        // Fire held, and Alt as each chain ends
        if (i == -30) { altIn = 0; me.Combo = 0; me.RapierStance = 0; }
        if (altIn == 0 && (me.Combo & 7) == 4 && me.FireCd <= 0.02f && i > 0) altIn = 1; else if (altIn == 1 && (me.Combo & 7) == 0) altIn = 0;
        bool alt = altIn == 1; HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(240f, 0f), Fire = at >= 20 && !alt, WeaponAction = alt };
        if (Environment.GetEnvironmentVariable("SLOW") != "0") { me.RapierTempoF = me.RapierTempo = 4; }  // (the chain at its own pace, near enough)
        if (me.RapierMove == (byte)RpMove.Riposte && me.FireCd > 0.75f && at % 6 == 0) typeof(Game).GetMethod("SpawnBullet", inst).Invoke(g, new object[] { Defs.SmallShot, me.Pos + new V2(230f, (at / 6 * 37) % 60 - 30f), new V2(-420f, 0f), 0f, 2f, 6f, foes[1].Id, false, 0f });
        foreach (var e in foes) { e.FireT = 99f; e.Hp = e.MaxHp; }
      } else {
        me.Pos = me.Disp = home + LightMocks.XY(m.Base(t)); foreach (var e in foes) e.Pos = e.Disp = away;  // (out of its way while the game plays its frame)
        if (i > 0) { foreach (var v in m.Hits) if (m.Real(v.T) > was && m.Real(v.T) <= real && v.Shake > 0f) rattle.Invoke(app, new object[] { v.Shake, 0.22f }); was = real; }
      }
      Step(host); me.InvulnT = 0f; me.Flash = 0f; me.Aim = 0f; far.Pos = far.Disp = away; far.FireT = 99f;
      if (today) { foreach (var e in foes) { int k = foes.IndexOf(e); V2 want = me.Pos + (me.RapierStance == 0 ? new V2(RapMocks.Stage[0][k].x, RapMocks.Stage[0][k].y) : V2.FromAngle(-0.35f + k * 2f * MathX.Pi / foes.Count) * (k % 2 == 0 ? 105f : 90f)), go = want - e.Pos; if (e.AirT <= 0f && i > 0 && me.RapierMove != (byte)RpMove.Passata) e.Pos += go.Length > 3f ? go.Normalized() * 3f : go; e.Disp = e.Pos; } me.Disp = me.Pos; eye = i <= 0 ? me.Pos.X : eye + (me.Pos.X - eye) * 0.08f; }  // (they keep up with it: in front on Point, all round on Edge)
      else {
        me.Pos = me.Disp = home + LightMocks.XY(m.Base(t)); g.Bullets.Clear(); ArenaApp.RqTint(RapMocks.Side(t) == 1);
        for (int k = 0; k < foes.Count; k++) {
          var e = foes[k]; var f = m.Foes[k]; var p = f.At(t); e.Pos = e.Disp = home + LightMocks.XY(p); e.Hp = e.MaxHp; e.FireT = 99f; e.FrozenT = e.FrostChillT = e.IceT = e.SlowT = 0f; e.StunT = RapMocks.Stunned(k, t) ? 0.2f : 0f; e.Flash = 0f;
          ArenaApp.LkLifts[e.Id] = p.z; e.AirFrom = 0f; e.AirMax = 0.6f; e.AirT = p.z > 3f ? 0.3f : 0f;
          foreach (float b in f.Struck) if (t >= b && real - m.Real(b) < 0.09f) e.Flash = 0.1f;
        }
        me.RapierTempo = RapMocks.Tempo(t); me.RapierTempoF = me.RapierTempo; me.RapierHitAgo = 0f; me.RapierGraceLeft = 255;  // (Tempo goes on counting through both stances)
        g.Effects.Clear(); g.Zones.Clear();
      }
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); set("camZoom", zoom); set("camFocus", home + look + new V2(today ? 40f + eye - home.X : RapMocks.Eye(t), 0f) - new V2(lean.X, -lean.Y)); set("trauma", 0f);
      if (i >= from && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(var_("LKLABEL", "0") == "1" ? t.ToString("0.00") : today ? "" : RapMocks.Say(t)); }
      else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    public static class RapMocks
    {
        /// A move: its body's keys from its own start (KnightMoves.cs's letters, every one of them the body's own frame; g how long the blade is, 1 its whole length; no keys at 0: it begins
        /// from wherever the last one left it), s until the next may take over, the stance it begins in and the one it ends in, and what it does.
        sealed class Move { public string Name, Body; public float Len; public int In, Out; public Action<float> Do = t => { }; }

        // The stances' guards. Point: side on, the blade level at them, the free hand up behind. Edge: open to them, the blade high behind its shoulder, the free hand out in front.
        static readonly string[] Guards = {
            "h 15 6 27|b 0 3|g 0.5|l -18 -13 43|B 200 60|y 0|p 0|r 0|u 0|c 5|n 3|w -38|s 0|R 12 4 0|L -12 -5 0|E 0|e 0",
            "h 3 17 43|b 128 38|g 0.8|l 17 -11 31|B 0 10|y 0|p 0|r 0|u 0|c 2|n -2|w 22|s 0|R -11 7 0|L 11 -5 0|E 0|e 0" };
        static readonly string[] Stances = { "STANCE 1  POINT", "STANCE 2  EDGE" };
        public static readonly Vector2[][] Stage = {
            new[] { new Vector2(88f, 0f), new Vector2(122f, -5f), new Vector2(156f, 6f), new Vector2(128f, 52f), new Vector2(134f, -54f), new Vector2(188f, -8f) },
            new[] { new Vector2(80f, 6f), new Vector2(66f, -58f), new Vector2(58f, 64f), new Vector2(114f, 40f), new Vector2(112f, -32f), new Vector2(-22f, 84f) } };

        /// The blade's point drawn round in a circle: keys for b.
        static string Ring(float a, float b, float turns, float wide, float high, float up, float from = 0f)
        {
            int n = Mathf.RoundToInt(Mathf.Abs(turns) * 10f); var s = new List<string>();
            for (int i = 0; i <= n; i++) { float u = i / (float)n, g = from + turns * u * MathX.Tau; s.Add(string.Format(CultureInfo.InvariantCulture, "{0:0.###} {1:0.#} {2:0.#}", a + (b - a) * u, wide * Mathf.Sin(g), up + high * Mathf.Cos(g))); }
            return string.Join(",", s.ToArray());
        }

        static readonly Dictionary<string, Move> Moves = new Dictionary<string, Move> {
            // ---- Stance 1, Point: one foe, down one line ----
            { "thrust", new Move { Name = "Thrust", Len = 0.36f, Do = t => { Step(t + 0.07f, 0.05f, 8f); Stab(t + 0.11f, 146f, 0f, 29f); Line(t + 0.11f, 138f, 17f, 6f, 2f, 0f, 0.035f, 3.5f, 1); },
                Body = "h .07 7 10 27,.12 26 3 30,.2 25 3 30,.36 15 6 27|b .07 4 1,.12 0 -1,.2 0 -1,.36 0 3|g .06 .62,.115 1.06,.2 1.06,.34 .5|l .07 -10 -13 44,.12 -23 -12 30,.2 -22 -12 30,.36 -18 -13 43|B .12 185 0,.2 185 0,.36 200 60"
                     + "|c .07 6,.12 11,.2 10,.36 5|n .07 -4,.12 26,.2 23,.36 3|w .07 -20,.12 -58,.2 -56,.36 -38|R .07 13 4 4,.12 25 3 0,.22 25 3 0,.36 12 4 0|L .12 -17 -6 0,.22 -17 -6 0,.36 -12 -5 0" } },
            { "double", new Move { Name = "High and Low", Len = 0.48f, Do = t => { Step(t + 0.05f, 0.18f, 8f); Stab(t + 0.1f, 140f, 0f, 38f); Line(t + 0.1f, 138f, 17f, 3f, 1f, 0f, 0.025f, 2.5f, 1); Stab(t + 0.225f, 146f, 0f, 17f); Line(t + 0.225f, 142f, 17f, 8f, 3f, 0f, 0.04f, 4f, 1); },
                Body = "h .05 6 10 32,.1 25 3 37,.155 6 9 27,.225 26 4 20,.31 25 4 20,.48 15 6 27|b .05 2 5,.1 0 3,.155 3 -2,.225 0 -4,.31 0 -4,.48 0 3|g .05 .62,.1 1.03,.155 .66,.225 1.07,.31 1.07,.46 .5|l .1 -22 -13 37,.225 -23 -12 24,.31 -22 -12 24,.48 -18 -13 43|B .1 190 20,.225 180 -10,.31 180 -10,.48 200 60"
                     + "|c .05 4,.1 3,.155 9,.225 15,.31 15,.48 5|n .05 -2,.1 18,.155 8,.225 34,.31 31,.48 3|w .05 -20,.1 -54,.155 -28,.225 -60,.31 -58,.48 -38|R .05 13 4 3,.1 18 4 0,.17 19 4 3,.225 28 4 0,.32 28 4 0,.48 12 4 0|L .1 -13 -5 0,.225 -19 -6 0,.32 -19 -6 0,.48 -12 -5 0" } },
            { "envelop", new Move { Name = "Envelop", Len = 0.58f, Do = t => { Step(t + 0.05f, 0.1f, 6f); Coil(t + 0.06f, t + 0.34f, 84f); Line(t + 0.2f, 100f, 17f, 0f, 0f, 0f, 0.012f, 1.5f, 1); Line(t + 0.385f, 104f, 17f, 16f, 26f, 1f, 0.07f, 6f, 1); Fan_(t + 0.385f, 92f); },
                Body = "h .06 20 6 28,.33 23 4 27,.36 24 4 21,.41 20 3 37,.5 19 3 38,.58 15 6 30|b .05 0 6," + Ring(0.07f, 0.33f, 2.2f, 15f, 13f, 2f) + ",.36 4 -13,.41 -4 44,.5 -5 50,.58 0 14|g .06 .86,.33 .92,.42 .92,.58 .5|l .1 -20 -13 40,.36 -22 -12 32,.42 -16 -15 46,.58 -18 -13 43"
                     + "|c .08 8,.34 11,.41 4,.5 4,.58 5|n .08 10,.34 18,.41 -4,.5 -4,.58 3|w .08 -46,.34 -52,.41 -40,.58 -38|u .36 0,.42 3,.49 0|R .08 18 4 0,.36 19 4 0,.58 12 4 0|L .08 -12 -5 0,.36 -14 -6 0,.58 -12 -5 0|e .345 0,.36 1,.42 1,.47 0" } },
            { "heart", new Move { Name = "Heartseeker", Len = 1.06f, Do = t => { Glint(t + 0.16f, t + 0.36f, V(70f, 9f, 27f)); Step(t + 0.355f, 0.055f, 60f); Step(t + 0.66f, 0.2f, -40f); Dash(t + 0.355f, t + 0.41f); Pierce(t + 0.4f, 196f); Line(t + 0.4f, 182f, 19f, 26f, 7f, 0.5f, 0.12f, 9f, 1, true); },
                Body = "h .16 -7 13 35,.34 -10 13 36,.385 27 2 33,.56 26 2 33,.72 22 4 30,.9 15 6 27|b .16 2 0,.34 0 0,.385 0 -1,.62 0 -1,.9 0 3|g .16 .95,.34 .95,.385 1.3,.6 1.3,.84 .5|l .16 18 -6 35,.34 20 -5 35,.395 -25 -10 32,.6 -24 -10 32,.9 -18 -13 43|B .16 0 0,.34 0 0,.395 180 0,.6 180 0,.9 200 60"
                     + "|c .16 12,.34 16,.385 9,.42 15,.6 14,.9 5|n .16 -6,.34 -10,.385 48,.42 45,.6 39,.9 3|w .16 16,.34 20,.385 -64,.6 -62,.9 -38|u .345 0,.375 5,.415 0|R .16 9 5 0,.34 8 5 0,.37 20 4 6,.415 31 3 0,.62 31 3 0,.74 20 4 4,.9 12 4 0|L .16 -17 -6 0,.36 -19 -6 0,.415 -26 -6 0,.62 -26 -6 0,.76 -18 -6 3,.9 -12 -5 0" } },
            { "flurry", new Move { Name = "Hundred Points", Len = 0.62f, Do = t => { Step(t + 0.05f, 0.3f, 8f); for (int i = 0; i < 6; i++) { float at = t + 0.07f + 0.068f * i, y = new[] { 7f, -8f, 3f, -4f, 9f, 0f }[i], z = new[] { 36f, 27f, 19f, 38f, 24f, 29f }[i]; Stab(at, i == 5 ? 150f : 134f, y, z); Line(at, 138f, 17f, i == 5 ? 12f : 1f, i == 5 ? 4f : 0f, 0f, i == 5 ? 0.05f : 0.008f, i == 5 ? 5f : 1.5f, 1); } },
                Body = "h .04 8 9 30,.07 24 4 35,.104 11 8 29,.138 24 2 28,.172 11 8 26,.206 24 4 21,.24 11 8 30,.274 24 2 37,.308 11 8 27,.342 24 5 24,.376 6 10 28,.41 27 3 30,.49 26 3 30,.62 15 6 27|b .07 5 2,.138 -5 0,.206 2 -4,.274 -3 4,.342 6 -2,.376 2 0,.41 0 -1,.49 0 -1,.62 0 3"
                     + "|g .04 .62,.07 1,.104 .66,.138 1,.172 .66,.206 1,.24 .66,.274 1,.308 .66,.342 1,.376 .62,.41 1.08,.49 1.08,.6 .5|l .07 -21 -13 38,.376 -16 -14 42,.41 -23 -12 29,.49 -22 -12 29,.62 -18 -13 43|c .07 9,.376 9,.41 13,.49 12,.62 5|n .07 15,.376 10,.41 29,.49 26,.62 3"
                     + "|w .07 -50,.104 -38,.138 -50,.172 -38,.206 -50,.24 -38,.274 -50,.308 -38,.342 -50,.376 -28,.41 -60,.49 -58,.62 -38|R .07 20 4 0,.376 20 4 2,.41 27 3 0,.5 27 3 0,.62 12 4 0|L .07 -14 -6 0,.41 -18 -6 0,.5 -18 -6 0,.62 -12 -5 0" } },
            { "over", new Move { Name = "Over the Top", Len = 0.7f, Do = t => { Step(t + 0.1f, 0.2f, 26f); Step(t + 0.44f, 0.2f, -20f); Line(t + 0.3f, 112f, 20f, 4f, 2f, 1f, 0.08f, 7f, 1, true); Burst(t + 0.3f, 62f, 46f); },
                Body = "h .1 8 9 36,.2 6 7 54,.25 14 4 52,.3 25 3 31,.44 24 3 30,.7 15 6 27|b .1 0 30,.2 0 -16,.25 0 -34,.3 0 -25,.44 0 -24,.7 0 3|g .1 .7,.25 .8,.3 .98,.44 .98,.64 .5|l .1 -6 -14 30,.2 -16 -18 48,.3 -20 -14 42,.44 -20 -14 42,.7 -18 -13 43|c .08 13,.14 0,.24 0,.3 15,.44 13,.7 5|n .08 12,.2 -8,.3 36,.44 32,.7 3|w .1 -24,.2 -20,.3 -54,.44 -52,.7 -38"
                     + "|u .09 0,.2 27,.25 23,.3 0|R .09 12 4 0,.2 14 5 14,.3 22 4 0,.46 22 4 0,.7 12 4 0|L .09 -12 -5 0,.2 -8 -5 16,.3 -14 -6 0,.46 -14 -6 0,.7 -12 -5 0|e .2 0,.22 .9,.3 .9,.35 0" } },

            // ---- Stance 2, Edge: everyone round it, on the move ----
            { "cut", new Move { Name = "Crossing Cut", Len = 0.4f, In = 1, Out = 1, Do = t => { Step(t + 0.09f, 0.12f, 10f); Cut(t + 0.08f, t + 0.27f, 128f, 9f, 3f); },
                Body = "h .08 4 18 42,.15 23 8 31,.21 21 -9 23,.28 12 -16 22,.4 8 -16 25|b .08 126 32,.15 34 6,.21 -44 -8,.28 -76 -10,.4 -84 6|g .08 .86,.14 1.06,.25 1.06,.4 .86|l .08 19 -11 32,.2 -6 -17 29,.28 -10 -17 30,.4 -8 -17 32|B .2 190 0,.4 200 20"
                     + "|y .08 22,.16 0,.25 -22,.4 -24|w .08 32,.15 0,.24 -32,.4 -28|n .08 -2,.16 20,.27 18,.4 8|c .08 3,.16 8,.27 8,.4 5|s .08 5,.24 -7,.4 -2|R .08 -11 7 0,.13 4 8 5,.19 16 6 0|L .1 11 -5 0,.22 -11 -7 0|e .08 0,.1 1,.23 1,.3 0" } },
            { "moulinet", new Move { Name = "Moulinet", Len = 0.62f, In = 1, Out = 1, Do = t => { Step(t + 0.09f, 0.1f, 6f); Step(t + 0.37f, 0.1f, 8f); Cut(t + 0.07f, t + 0.25f, 126f, 6f, 3f); Cut(t + 0.36f, t + 0.52f, 130f, 6f, 16f, 0.3f); },
                Body = "h .07 8 -17 27,.15 24 0 28,.22 15 17 29,.29 3 12 49,.36 6 -9 49,.43 25 1 27,.5 15 18 27,.62 3 17 42|b .07 -98 10,.15 0 2,.22 84 6,.29 182 36,.36 288 22,.43 366 -4,.5 446 2,.62 488 38|g .07 .9,.14 1.06,.25 1,.36 .96,.42 1.08,.52 1.06,.62 .8"
                     + "|l .07 4 -16 30,.15 -10 -16 30,.25 14 -10 34,.36 16 -10 34,.43 -10 -16 30,.52 -10 -17 32,.62 17 -11 31|B .15 190 0,.28 0 10,.36 0 10,.43 190 0,.52 200 10,.62 360 10|y .07 -28,.15 0,.23 18,.36 -20,.43 0,.51 24,.62 0|w .07 -34,.15 0,.23 30,.36 -26,.43 0,.51 34,.62 22"
                     + "|n .07 6,.15 18,.24 8,.33 -6,.43 24,.52 18,.62 -2|c .07 6,.15 8,.28 3,.36 3,.43 10,.52 8,.62 2|s .07 -6,.23 6,.36 -5,.51 7,.62 0|u .27 0,.33 4,.41 0|R .15 15 6 0,.3 10 6 3,.43 -10 8 0|L .1 -11 -7 0,.3 2 -7 4,.43 17 -6 0,.54 16 -6 0,.62 11 -5 0|e .07 0,.09 1,.22 1,.27 .25,.35 .25,.38 1,.49 1,.55 0" } },
            { "pirouette", new Move { Name = "Pirouette", Len = 0.78f, In = 1, Out = 1, Do = t => { Step(t + 0.16f, 0.42f, 26f); Cut(t + 0.15f, t + 0.35f, 130f, 4f, 3f); Cut(t + 0.36f, t + 0.6f, 134f, 16f, 14f, 0.5f, true); Petals(t + 0.18f, t + 0.58f, 96f); },
                Body = "h .1 2 18 32,.18 8 24 32,.5 8 24 32,.62 14 17 27,.78 3 17 43|b .1 112 8,.18 70 3,.5 68 1,.62 62 -4,.78 128 38|g .1 .9,.18 1.1,.56 1.1,.78 .8|l .1 14 -12 30,.19 7 -7 53,.5 6 -7 54,.62 -6 -19 36,.78 17 -11 31|B .1 0 0,.19 20 80,.5 20 80,.62 -70 20,.78 0 10"
                     + "|y .1 34,.18 -60,.27 -230,.36 -400,.45 -560,.54 -680,.62 -724,.78 -720|w .1 34,.2 14,.5 12,.62 -6,.78 22|n .1 10,.2 -3,.5 -3,.62 14,.78 -2|c .1 10,.19 -3,.5 -3,.62 12,.78 2|u .14 0,.2 4,.48 4,.57 0|s .2 2,.5 2,.78 0|R .1 -9 9 0,.19 5 4 15,.5 5 5 15,.6 16 11 0,.7 8 9 2,.78 -11 7 0"
                     + "|L .1 9 -5 0,.19 1 -2 0,.5 1 -2 0,.6 -9 -7 0,.7 2 -6 2,.78 11 -5 0|e .12 0,.16 1,.55 1,.63 0" } },
            { "flourish", new Move { Name = "Flourish", Len = 1.2f, In = 1, Out = 1, Do = t => { for (int i = 0; i < 4; i++) Wave(t + 0.1f + 0.105f * i, (i % 2 == 0 ? -1f : 1f) * 0.16f, 46f, 250f, 7f, 2f, i % 2 == 0 ? 0.35f : -0.35f); Step(t + 0.58f, 0.08f, 16f); Wave(t + 0.655f, 0f, 84f, 300f, 34f, 20f, 0f, true); Burst(t + 0.655f, 50f, 50f); },
                Body = "h .06 10 16 36,.1 24 2 31,.145 16 -13 26,.205 24 0 30,.25 17 14 34,.31 24 2 31,.355 16 -13 27,.415 24 0 28,.46 16 15 31,.55 -2 16 48,.6 -2 16 49,.655 24 4 30,.71 18 -14 20,.84 6 24 30,1.04 6 25 31,1.2 3 17 43"
                     + "|b .06 78 28,.1 0 4,.145 -66 -8,.205 0 4,.25 66 18,.31 0 4,.355 -66 -6,.415 0 2,.46 66 10,.55 138 50,.6 140 50,.655 0 0,.71 -84 -14,.84 74 -12,1.04 78 -14,1.2 128 38|g .06 .86,.5 .92,.6 1,.65 1.15,.73 1.1,.86 .8,1.2 .8"
                     + "|l .06 10 -14 30,.1 -10 -15 30,.5 -12 -14 32,.58 18 -8 36,.67 -18 -13 32,.84 4 -6 27,1.04 5 -5 27,1.2 17 -11 31|B .1 190 0,.5 180 10,.58 0 10,.67 190 0,.84 60 -10,1.04 60 -10,1.2 0 10|y .06 16,.145 -14,.25 14,.355 -14,.46 16,.58 34,.66 0,.72 -24,.84 0,1.2 0"
                     + "|w .06 26,.145 -24,.25 24,.355 -24,.46 26,.58 38,.66 0,.72 -36,.84 6,1.04 6,1.2 22|n .1 12,.46 14,.58 -10,.66 30,.73 28,.86 30,1.04 34,1.2 -2|c .1 6,.46 7,.56 3,.66 12,.74 11,.86 5,1.04 7,1.2 2|u .55 0,.6 5,.655 0|s .145 -4,.25 4,.355 -4,.46 4,.58 6,.72 -6,.86 0"
                     + "|R .56 -10 7 0,.61 6 8 6,.66 20 6 0,.76 20 6 0,.9 -10 6 0|L .56 11 -5 0,.66 -14 -7 0,.78 -14 -7 0,.92 13 -4 0|e .06 0,.08 .9,.45 .9,.5 .2,.61 .2,.63 1,.7 1,.77 0" } },
            { "hem", new Move { Name = "Hem Cut", Len = 0.62f, In = 1, Out = 1, Do = t => { Step(t + 0.1f, 0.2f, 14f); Cut(t + 0.12f, t + 0.42f, 132f, 5f, 17f, 0.8f); Dust(t + 0.16f, t + 0.4f, 92f); },
                Body = "h .09 4 -18 24,.18 22 -4 13,.28 22 4 11,.38 17 16 12,.46 12 19 17,.62 3 17 43|b .09 -96 2,.18 -20 -4,.28 10 -4,.38 50 -3,.46 76 4,.62 128 38|g .09 .9,.16 1.1,.4 1.1,.62 .8|l .12 -4 -18 20,.28 -12 -16 14,.42 2 -19 20,.62 17 -11 31|B .2 200 -30,.42 270 -20,.62 360 10"
                     + "|y .09 -34,.18 30,.28 200,.38 330,.46 362,.62 360|w .09 -34,.2 -10,.38 16,.62 22|n .09 12,.18 30,.38 30,.5 14,.62 -2|c .09 12,.18 20,.38 20,.5 9,.62 2|s .2 -5,.38 5,.62 0|R .12 12 7 0,.2 8 22 2,.34 6 23 2,.46 -6 10 0,.62 -11 7 0|L .12 -8 -7 0,.2 -2 -5 0,.36 -2 -5 0,.5 9 -6 0|e .1 0,.13 1,.4 1,.47 0" } },
            { "rose", new Move { Name = "Rose", Len = 1.2f, In = 1, Out = 1, Do = t => { Step(t + 0.16f, 0.4f, 16f); Rose(t + 0.2f, t + 0.6f, 118f); Cut(t + 0.2f, t + 0.44f, 128f, 3f, 20f); Ring_(t + 0.6f, 148f, 40f, 24f); },
                Body = "h .12 4 17 22,.2 12 22 34,.46 12 21 36,.53 6 4 54,.6 21 2 20,.78 20 2 20,1.2 3 17 43|b .12 120 -12,.2 74 10,.46 72 14,.53 0 76,.6 0 -24,.78 0 -24,1.2 128 38|g .12 .86,.2 1.1,.48 1.1,.6 .9,.8 .9,1.2 .8|l .12 10 -14 18,.2 -2 -24 38,.46 -2 -24 40,.53 2 -12 52,.6 -14 -20 40,.78 -14 -20 40,1.2 17 -11 31"
                     + "|B .2 270 20,.46 270 20,.6 230 40,.8 230 40,1.2 360 10|y .12 40,.2 -40,.29 -240,.38 -440,.47 -640,.55 -720,1.2 -720|w .12 36,.2 10,.46 10,.6 -10,.78 -10,1.2 22|n .12 18,.2 -4,.46 -6,.6 34,.78 30,1.2 -2|c .12 15,.2 -2,.5 -2,.6 19,.78 17,1 6,1.2 2|u .13 0,.22 20,.36 34,.46 32,.54 16,.6 0"
                     + "|R .13 -9 9 0,.22 4 4 10,.46 4 6 14,.6 15 9 0,.8 15 9 0,1.1 -11 7 0|L .13 9 -6 0,.22 -4 -3 4,.46 -3 -3 8,.6 -13 -9 0,.8 -13 -9 0,1.1 11 -5 0|e .15 0,.19 1,.58 1,.64 0" } },

            // ---- The stance changes: a tap of Alt, each a move of its own ----
            { "passata", new Move { Name = "Passata", Len = 0.94f, In = 0, Out = 1, Do = t => { Step(t + 0.14f, 0.2f, 118f); Dash(t + 0.14f, t + 0.36f); Slip(t + 0.15f, t + 0.34f, t + 0.56f, 84f); Petals(t + 0.52f, t + 0.62f, 50f); },
                Body = "h .11 8 14 20,.18 10 23 26,.34 10 23 26,.42 16 16 24,.5 17 13 25,.56 15 14 31,.64 5 18 44,.94 3 17 43|b .11 60 -6,.18 84 0,.34 84 -2,.42 64 -12,.5 40 -12,.56 58 20,.64 122 52,.94 128 38|g .11 .8,.17 1.1,.38 1.1,.5 .95,.94 .8|l .11 8 -12 26,.18 -4 -19 30,.34 -4 -19 30,.46 -12 -18 30,.56 -12 -18 32,.7 17 -11 32|B .18 250 0,.46 220 0,.56 220 0,.72 360 10"
                     + "|y .11 26,.15 0,.22 -150,.3 -320,.36 -380,.42 -370,.56 -360,.94 -360|w .11 18,.18 14,.36 0,.46 -20,.56 0,.7 24,.94 22|n .11 24,.16 30,.34 24,.42 20,.52 16,.64 -4,.94 -2|c .11 17,.16 11,.34 12,.42 17,.52 16,.64 3,.94 2|u .15 0,.24 4,.34 0"
                     + "|R .11 14 6 0,.17 10 7 4,.3 6 9 4,.37 18 8 0,.56 18 8 0,.7 -4 8 4,.82 -11 7 0|L .11 -14 -6 0,.2 -12 -7 5,.3 -4 -7 2,.37 -15 -8 0,.58 -15 -8 0,.76 9 -6 2,.84 11 -5 0|e .13 0,.155 1,.35 1,.43 0,.54 0,.57 .9,.62 .9,.68 0" } },
            { "kick", new Move { Name = "Kick-Off", Len = 1.04f, In = 0, Out = 1, Do = t => { Step(t + 0.06f, 0.05f, 26f); Stab(t + 0.1f, 132f, 0f, 29f); Line(t + 0.1f, 104f, 17f, 2f, 0f, 0f, 0.05f, 4f, 1); Boot(t + 0.3f); Step(t + 0.31f, 0.36f, -46f); Rehome(t + 0.6f, 1); Burst(t + 0.67f, 0f, 40f); Wave(t + 0.79f, 0f, 84f, 200f, 8f, 6f, 0f); },
                Body = "h .06 8 10 28,.105 26 3 30,.2 24 4 30,.28 14 9 32,.36 10 14 34,.55 10 15 34,.67 6 17 36,.74 4 18 42,.79 24 3 30,.84 17 -14 22,.9 16 2 30,1.04 3 17 43|b .06 3 1,.105 0 -1,.2 0 -1,.28 24 10,.36 60 16,.55 70 16,.67 110 24,.74 124 36,.79 0 2,.84 -84 -10,.92 20 30,1.04 128 38|g .06 .66,.1 1.05,.2 1.05,.3 .7,.7 .8,.78 1.1,.86 1.05,1.04 .8"
                     + "|l .105 -22 -12 30,.2 -14 -14 32,.3 2 -18 38,.55 2 -18 38,.67 12 -16 26,.74 18 -11 33,.8 -12 -16 30,.88 -8 -17 32,1.04 17 -11 31|B .105 185 0,.3 300 20,.67 340 0,.8 200 0,1.04 360 10|p .28 0,.33 -40,.42 -150,.52 -270,.61 -350,.66 -360,1.04 -360"
                     + "|c .06 6,.105 11,.2 9,.26 4,.34 -2,.42 6,.56 6,.67 15,.74 7,.8 10,.88 7,1.04 2|n .06 -2,.105 24,.2 16,.28 -12,.36 -6,.56 10,.67 24,.74 -2,.8 22,.88 16,1.04 -2|w .06 -24,.105 -56,.2 -50,.3 -10,.5 10,.74 32,.8 0,.86 -30,1.04 22|u .24 0,.3 8,.4 26,.5 30,.58 20,.67 0"
                     + "|R .06 13 4 3,.105 24 3 0,.19 22 3 0,.25 16 4 12,.3 30 3 22,.35 22 4 14,.46 8 5 10,.58 4 6 4,.67 -9 9 0|L .2 -8 -5 0,.28 -4 -5 0,.36 0 -5 6,.46 6 -5 10,.58 6 -6 4,.67 10 -8 0,1.04 11 -5 0|e .74 0,.76 1,.83 1,.89 0" } },
            { "riposte", new Move { Name = "Riposte", Len = 1.16f, In = 1, Out = 0, Do = t => { Shots(t); Wheel(t + 0.1f, t + 0.47f); Glint(t + 0.5f, t + 0.6f, V(70f, 9f, 27f)); Step(t + 0.6f, 0.06f, 50f); Dash(t + 0.6f, t + 0.66f); Rehome(t + 0.64f, 0); Pierce(t + 0.645f, 186f); Line(t + 0.645f, 176f, 22f, 64f, 12f, 0.3f, 0.1f, 8f, 1, true); },
                Body = "h .08 17 8 30,.14 20 5 29,.46 20 5 29,.54 -5 13 34,.59 -8 13 35,.63 27 2 32,.8 26 2 32,.98 20 4 29,1.16 15 6 27|b .07 30 50," + Ring(0.1f, 0.47f, 3f, 64f, 58f, 8f, 0.2f) + ",.54 2 0,.59 0 0,.63 0 -1,.85 0 -1,1.16 0 3|g .08 .8,.14 .78,.46 .78,.54 .95,.59 .95,.63 1.28,.82 1.28,1.02 .5"
                     + "|l .1 -16 -14 38,.46 -16 -14 40,.54 18 -6 35,.59 20 -5 35,.64 -25 -10 32,.82 -24 -10 32,1.02 -18 -13 43|B .1 200 40,.46 200 40,.54 360 0,.59 360 0,.64 540 0,.82 540 0,1.02 560 60|y .1 -6,.46 -6,.6 0|w .1 -30,.46 -32,.54 14,.59 18,.63 -62,.82 -60,1.02 -38"
                     + "|n .1 -4,.46 -2,.54 -6,.59 -8,.63 46,.68 43,.82 38,1.04 3|c .1 7,.46 8,.54 13,.59 16,.63 9,.67 15,.82 14,1.04 5|u .595 0,.62 5,.66 0|R .1 10 5 0,.5 9 5 0,.59 8 5 0,.62 20 4 6,.66 31 3 0,.86 31 3 0,1 18 4 4,1.12 12 4 0|L .1 -13 -6 0,.5 -15 -6 0,.6 -18 -6 0,.66 -26 -6 0,.86 -26 -6 0,1.02 -14 -5 3,1.12 -12 -5 0|e 0 0" } },
            { "fleche", new Move { Name = "Fleche", Len = 1f, In = 1, Out = 0, Do = t => { Step(t + 0.14f, 0.4f, 100f); Dash(t + 0.2f, t + 0.46f); Rehome(t + 0.4f, 0); Run(t + 0.22f, t + 0.52f, 104f, 26f); Burst(t + 0.5f, 6f, 40f); },
                Body = "h .1 0 15 34,.18 10 10 34,.24 27 2 34,.48 26 2 33,.6 23 4 30,.78 15 6 27|b .1 40 20,.18 6 2,.24 0 -1,.48 0 -2,.6 0 0,.78 0 3|g .1 .8,.24 1.2,.52 1.2,.72 .5|l .1 16 -10 34,.24 -24 -10 36,.48 -24 -10 34,.6 -16 -18 36,.78 -18 -13 43|B .24 180 10,.48 180 10,.78 200 60|w .1 20,.24 -62,.48 -60,.62 -44,.78 -38"
                     + "|n .1 16,.18 34,.25 58,.42 60,.5 34,.62 14,.78 3|c .1 14,.18 8,.25 0,.42 0,.5 15,.62 12,.78 5|u .17 0,.25 11,.36 15,.44 9,.5 0|R .1 -8 7 0,.18 12 6 8,.26 8 5 12,.4 -6 5 10,.5 16 5 0,.66 15 5 0,.8 12 4 0|L .12 12 -5 0,.22 -12 -5 2,.32 -22 -5 10,.42 -16 -6 12,.5 -18 -7 0,.66 -14 -6 3,.8 -12 -5 0" } },
        };

        /// The lists, played into each other.
        static readonly Dictionary<string, string> Shows = new Dictionary<string, string> {
            { "loop", "thrust double envelop heart passata cut moulinet pirouette flourish riposte" }, { "point", "thrust double envelop heart" }, { "edge", "cut moulinet pirouette flourish" },
            { "other", "thrust flurry over heart kick cut hem pirouette rose fleche" },
        };
        /// The chain builder's clips: a move cut out of the list it belongs in, so the chain as it is plays without a seam; one that takes another's place, out of that list with it in it.
        static readonly Dictionary<string, string> Places = new Dictionary<string, string> { { "flurry", "double" }, { "over", "envelop" }, { "hem", "moulinet" }, { "rose", "flourish" }, { "kick", "passata" }, { "fleche", "riposte" } };
        public static float From, To;  // the part of the list a clip shows (s)

        static LightMock m; static List<Vector3> home, ends;  // where each enemy walks back to, and where it will be once every blow has run out
        static readonly Dictionary<int, int> walks = new Dictionary<int, int>(); static readonly List<Vector3> stun = new List<Vector3>();
        static readonly List<KeyValuePair<float, string>> said = new List<KeyValuePair<float, string>>(); static readonly List<Vector4> moved = new List<Vector4>(); static readonly List<Vector2> sides = new List<Vector2>();
        static readonly List<Action<ArenaApp, bool>> fx = new List<Action<ArenaApp, bool>>(); static readonly List<float> beats = new List<float>(); static ArenaApp.KtClip body; static bool changing;
        static Vector3 V(float x, float y, float z = 0f) => new Vector3(x, y, z);
        static float S(float t, float a, float b) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }
        public static bool Stunned(int k, float t) { foreach (var s in stun) if ((int)s.x == k && t >= s.y && t < s.z) return true; return false; }
        public static string Say(float t) { string s = ""; foreach (var k in said) if (t >= k.Key) s = k.Value; return s; }
        public static int Side(float t) { int s = 0; foreach (var k in sides) if (t >= k.x) s = (int)k.y; return s; }
        public static int Tempo(float t) { int n = 5; foreach (float b in beats) if (t >= b) n++; return Mathf.Min(n, Game.RapierTempoMax); }
        public static float Blade(float t) => body.At(5, t, 1f);
        public static float Eye(float t) { float x = 0f; for (int i = -8; i <= 8; i++) x += m.Base(Mathf.Clamp(t + i * 0.04f, 0f, 99f)).x / 17f; return x; }

        public static LightMock Of(string id)
        {
            string only = null; if (id.StartsWith("c-")) { only = id.Substring(2); id = "loop"; }
            bool show = Shows.TryGetValue(id, out var line); if (only != null && Places.TryGetValue(only, out var place)) line = line.Replace(place, only);
            var ids = (show ? line : id).Split(' '); int st = Moves[ids[0]].In, cut = only == null ? -1 : Array.IndexOf(ids, only);
            m = new LightMock { Glow = t => 0f }; walks.Clear(); fx.Clear(); moved.Clear(); said.Clear(); stun.Clear(); sides.Clear(); beats.Clear(); sides.Add(new Vector2(-9f, st));
            foreach (var p in Stage[st]) m.Foes.Add(new LightMock.Foe { Stand = V(p.x, p.y) });
            home = m.Foes.Select(f => f.Stand).ToList(); ends = home.ToList();
            // the body: each move's keys laid after the last one's, from where that one had got to
            float lead = show && only == null ? 0.35f : 0f, at = lead; var starts = new List<float>(); var keys = new Dictionary<char, List<float[]>>();
            foreach (var g in Parse(Guards[st], true)) { keys[g.Key] = new List<float[]> { g.Value[0], Copy(g.Value[0], lead) }; }
            for (int i = 0; i < ids.Length; i++)
            {
                var mv = Moves[ids[i]]; starts.Add(at); Lay(keys, Parse(mv.Body, false), at, mv.Len, Parse(Guards[mv.In], true)); if (mv.In != mv.Out) sides.Add(new Vector2(at + (mv.Out == 1 ? 0.12f : mv.Name == "Riposte" ? 0.5f : 0.1f), mv.Out)); at += mv.Len; st = mv.Out;
                if (show && only == null) said.Add(new KeyValuePair<float, string>(starts[i], mv.In != mv.Out ? "TAP ALT  " + mv.Name : Stances[mv.In] + "  " + mv.Name));
            }
            float back = show ? 0.3f : 0.14f; var rest = Parse(Guards[st], true); foreach (var g in rest) g.Value[0] = Copy(g.Value[0], back);
            Lay(keys, rest, at, back + (show ? 0.4f : 0f), rest); m.Len = at + back + (show ? 0.4f : 0f);
            From = cut < 0 ? 0f : starts[cut]; To = cut < 0 ? m.Len : cut + 1 < ids.Length ? starts[cut + 1] : at;
            foreach (var k in keys.Values) k.Add(Copy(k[k.Count - 1], m.Len + 9f));  // (past its last key the game would take it back to its own guard)
            m.Body = Write(keys); body = new ArenaApp.KtClip(m.Body);
            m.Base = t => { float x = 0f; foreach (var s in moved) x += s.z * S(t, s.x, s.x + s.y); return V(x, 0f); };
            for (int i = 0; i < ids.Length; i++) { var mv = Moves[ids[i]]; changing = mv.In != mv.Out; mv.Do(starts[i]); Settle(starts[i] + mv.Len); }
            m.Fx = (app, glow) => { foreach (var f in fx) f(app, glow); };
            m.Hits.Sort((a, b) => a.T.CompareTo(b.T)); m.Done(); return m;
        }

        static string Num(float[] v) => string.Join(" ", v.Select(x => x.ToString("0.#####", CultureInfo.InvariantCulture)).ToArray());
        static string Write(Dictionary<char, List<float[]>> keys) => string.Join("|", keys.Select(k => k.Key + " " + string.Join(",", k.Value.Select(Num).ToArray())).ToArray());
        static Dictionary<char, List<float[]>> Parse(string s, bool still)
        {
            var o = new Dictionary<char, List<float[]>>();
            foreach (var part in s.Split('|')) { var q = part.Trim(); o[q[0]] = q.Substring(1).Split(',').Select(k => ((still ? "0 " : "") + k.Trim()).Split(' ').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray()).ToList(); }
            return o;
        }
        static float[] Copy(float[] k, float t) { var c = (float[])k.Clone(); c[0] = t; return c; }

        /// One move's keys from `at`: every channel is held where it has got to, cut off there, and taken on from; one the move has nothing for eases to the guard. Turns go the short way round.
        static void Lay(Dictionary<char, List<float[]>> keys, Dictionary<char, List<float[]>> mine, float at, float len, Dictionary<char, List<float[]>> guard)
        {
            foreach (char c in keys.Keys.ToList())
            {
                var list = keys[c]; int wide = list[0].Length - 1; var was = new ArenaApp.KtClip(c + " " + string.Join(",", list.Select(Num).ToArray())); int ch = "hhhbbglllyprucnwsRRRLLLeBBE".IndexOf(c);
                var now = new float[wide + 1]; now[0] = at; for (int i = 0; i < wide; i++) now[i + 1] = was.At(ch + i, at, 0f);
                list.RemoveAll(k => k[0] >= at - 1e-4f); list.Add(Copy(now, at - 0.0002f));
                var next = mine.TryGetValue(c, out var own) ? own : guard[c].Select(k => Copy(k, 0.14f)).ToList();
                if ("ybpBE".IndexOf(c) >= 0) now[1] -= 360f * Mathf.Round((now[1] - next[0][1]) / 360f);
                list.Add(Copy(now, at)); foreach (var k in next) list.Add(Copy(k.Length == wide + 1 ? k : k.Concat(new float[wide + 1 - k.Length]).ToArray(), at + k[0]));
            }
        }

        // ---- What a move does ----
        /// It goes `x` ahead; where the enemies come back to goes with it (a stance change says itself where that is: Rehome).
        static void Step(float t, float dur, float x) { moved.Add(new Vector4(t, dur, x, 0f)); if (!changing) for (int k = 0; k < home.Count; k++) home[k] += V(x, 0f); }
        static float Bearing(float t) => body.At(9, t, 0f) + body.At(3, t, 0f);  // (the way the blade points, from the aim: deg)
        static void Hit(int k, float t, float dir, float size, float stop, float shake) { var p = m.Foes[k].At(t); m.Hits.Add(new LightMock.Hit { T = t, At = V(p.x - 5f, p.y, p.z + 26f), Size = size, Dir = dir, Stop = stop, Shake = shake }); }
        static void Jolt(float t, float stop, float shake) => m.Hits.Add(new LightMock.Hit { T = t, At = V(-9000f, 0f), Size = 0.01f, Stop = stop, Shake = shake });

        /// An enemy knocked `go`, `up` off its feet, stunned; then it walks back to where it stands now (home).
        static void Blow(int k, float t, Vector3 go, float up, float dur, float stunned)
        {
            var f = m.Foes[k]; Halt(k, t);
            f.Blows.Add(new LightMock.Blow { T = t, Dur = dur, Go = go, Up = up }); f.Struck.Add(t); ends[k] += go; if (stunned > 0f) stun.Add(V(k, t + dur * 0.8f, t + dur + stunned));
            Walk(k, t + dur + stunned * 0.6f + 0.05f);
        }
        static void Halt(int k, float t)  // (still on its way back: it stops where it has got to)
        {
            if (!walks.TryGetValue(k, out int w)) return;
            var f = m.Foes[k]; var b = f.Blows[w]; float u = Mathf.Clamp01((t - b.T) / b.Dur), o = 1f - (1f - u) * (1f - u); ends[k] -= b.Go * (1f - o);
            b.Go = b.Go * o; b.Dur = Mathf.Max(0.001f, Mathf.Min(b.Dur, t - b.T)); f.Blows[w] = b; walks.Remove(k);
        }
        static void Walk(int k, float t) { Vector3 d = home[k] - ends[k]; if (d.magnitude < 1f) return; var f = m.Foes[k]; f.Blows.Add(new LightMock.Blow { T = t, Dur = 0.3f + d.magnitude / 190f, Go = d }); walks[k] = f.Blows.Count - 1; ends[k] = home[k]; }
        /// At the end of a move: whoever it left alone keeps up with it too.
        static void Settle(float t) { for (int k = 0; k < home.Count; k++) if ((home[k] - ends[k]).magnitude > 6f && !walks.ContainsKey(k)) Walk(k, t); }
        /// The stance has changed: each goes to the nearest place of the next one's stage round where it stands at `t`.
        static void Rehome(float t, int stage)
        {
            var spots = Stage[stage].Select(p => m.Base(t + 0.3f) + V(p.x, p.y)).ToList();
            foreach (int k in Ordered(t)) { var p = m.Foes[k].At(t); var s = spots.OrderBy(q => (q - p).sqrMagnitude).First(); spots.Remove(s); home[k] = s; }
            for (int k = 0; k < home.Count; k++) { Halt(k, t); Walk(k, t); }
        }
        static List<int> Ordered(float t) => Enumerable.Range(0, m.Foes.Count).OrderBy(k => m.Foes[k].At(t).x).ToList();

        /// The edge swept round: everyone it crosses within `r` is cut as it gets to them.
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
                    left.Remove(k); d.z = 0f; Vector3 o = d.normalized, side = V(-o.y, o.x) * Mathf.Sign(turn); if (n == 0) beats.Add(t);
                    Hit(k, t, Mathf.Atan2(side.y, side.x), heavy ? 1.15f : 0.9f, n == 0 ? (heavy ? 0.06f : 0.035f) : 0.01f, n == 0 ? (heavy ? 6f : 3.5f) : 1.2f); n++;
                    Blow(k, t, o * push + side * (push * 0.35f), up, heavy ? 0.5f : up > 10f ? 0.45f : 0.28f, stunned);
                }
                last = now;
            }
        }
        /// Everyone within `half` px of the line ahead, out to `r` (`most`: no more than so many at full; the rest behind them lightly).
        static void Line(float t, float r, float half, float push, float up, float stunned, float stop, float shake, int most, bool through = false)
        {
            int n = 0; foreach (int k in Ordered(t)) { Vector3 d = m.Foes[k].At(t) - m.Base(t); if (d.x < 10f || d.x > r || Mathf.Abs(d.y) > half || n >= most && !through) continue; float at = t + 0.006f * n; if (n == 0) beats.Add(t); Hit(k, at, 0f, n == 0 ? 1.15f : 0.8f, n == 0 ? stop : 0.006f, n == 0 ? shake : 0.5f); Blow(k, at, V(push, through ? (d.y >= 0f ? 1f : -1f) * push * 0.35f : 0f), up, up > 10f ? 0.5f : 0.24f, stunned); n++; }
            if (n == 0) Jolt(t, stop * 0.5f, shake);
        }
        static void Stab(float t, float r, float y, float z) { int s = Side(t); fx.Add((app, glow) => app.RqStab(m.Base(t) + V(44f, y * 0.4f, z), m.Base(t) + V(r, y, z - 1f), t, 1f, glow)); }
        static void Pierce(float t, float r) => fx.Add((app, glow) => { app.RqStab(m.Base(t) + V(14f, 0f, 26f), m.Base(t) + V(r, 0f, 26f), t, 2.1f, glow); app.RqBloom(m.Base(t) + V(r - 52f, 0f, 27f), t, glow); });
        static void Burst(float t, float x, float r) => fx.Add((app, glow) => app.RqBurst(m.Base(t) + V(x, 0f), r, t, glow));
        static void Glint(float a, float b, Vector3 at) => fx.Add((app, glow) => app.RqGlint(m.Base(a) + at, a, b, glow));
        static void Dash(float a, float b) { fx.Add((app, glow) => app.RqDash(x => m.Base(x), a, b, glow)); for (int i = 0; i < 6; i++) { float at = a + (b - a) * i / 6f, y = i % 2 == 0 ? 8f : -8f; fx.Add((app, glow) => app.RqPuff(m.Base(at) + V(-6f, y), V(-0.8f, y * 0.05f), at, glow)); } }
        static void Dust(float a, float b, float r) { for (float t = a; t < b; t += 0.014f) { float g = Bearing(t) * Mathf.Deg2Rad, at = t; Vector3 p = m.Base(t) + V(Mathf.Cos(g) * r, Mathf.Sin(g) * r); fx.Add((app, glow) => app.RqPuff(p, V(Mathf.Cos(g), Mathf.Sin(g)), at, glow)); } }
        static void Coil(float a, float b, float x) => fx.Add((app, glow) => app.RqCoil(m.Base(a) + V(x, 0f, 27f), a, b, glow));
        static void Fan_(float t, float x) => fx.Add((app, glow) => app.RqFlick(m.Base(t) + V(x, 0f, 20f), t, glow));
        static void Petals(float a, float b, float r) { for (float t = a; t < b; t += 0.02f) { float g = Bearing(t) * Mathf.Deg2Rad, at = t; Vector3 p = m.Base(t) + V(Mathf.Cos(g) * r, Mathf.Sin(g) * r, 30f), v = V(-Mathf.Sin(g), Mathf.Cos(g)) * -1f; fx.Add((app, glow) => app.RqPetal(p, v, at, glow)); } }

        /// A crescent thrown down the aim, cutting who it passes.
        static void Wave(float t, float lean, float wide, float far, float push, float up, float tilt, bool heavy = false)
        {
            const float speed = 760f; Vector3 o = m.Base(t) + V(34f, 0f, 27f), d = V(Mathf.Cos(lean), Mathf.Sin(lean)); fx.Add((app, glow) => app.RqWave(o, d, wide, far, speed, tilt, t, glow)); int n = 0;
            for (float u = 0f; u < far / speed; u += 0.004f) foreach (int k in Ordered(t + u)) { if (Waved.Contains(k + 100 * (int)(t * 1000f))) continue; Vector3 p = m.Foes[k].At(t + u) - o; p.z = 0f; float x = Vector3.Dot(p, d), y = Mathf.Abs(d.x * p.y - d.y * p.x); if (x > speed * u + 4f || x < -30f || y > wide * 0.5f + 12f) continue; Waved.Add(k + 100 * (int)(t * 1000f)); if (n == 0) beats.Add(t + u); Hit(k, t + u, 1.57f, heavy ? 1.2f : 0.75f, n == 0 ? (heavy ? 0.06f : 0.014f) : 0.004f, n == 0 ? (heavy ? 7f : 2f) : 0.5f); Blow(k, t + u, d * push, up, heavy ? 0.5f : 0.22f, heavy ? 0.5f : 0f); n++; }
        }
        static readonly HashSet<int> Waved = new HashSet<int>();

        /// Passata: through them on the turn, each marked as the blade goes by; the cuts land together when it straightens up.
        static void Slip(float a, float b, float lands, float r)
        {
            var cut = new List<int>(); for (float t = a; t <= b; t += 0.004f) foreach (int k in Ordered(t)) { Vector3 d = m.Foes[k].At(t) - m.Base(t); d.z = 0f; if (cut.Contains(k) || d.magnitude > r) continue; cut.Add(k); var at = m.Foes[k].At(t); float g = Mathf.Atan2(d.y, d.x) + 1.1f, from = t; m.Foes[k].Struck.Add(t); fx.Add((app, glow) => app.RqMark(at + V(0f, 0f, 27f), g, from, lands, glow)); }
            Jolt(lands - 0.004f, 0.05f, 8f); var spots = Stage[1].Select(p => m.Base(lands) + V(p.x, p.y)).ToList(); beats.Add(lands);
            foreach (int k in Ordered(lands)) { var p = m.Foes[k].At(lands); var s = spots.OrderBy(q => (q - p).sqrMagnitude).First(); spots.Remove(s); home[k] = s; }
            for (int i = 0; i < cut.Count; i++) { int k = cut[i]; float t = lands + 0.012f * i; Vector3 d = m.Foes[k].At(t) - m.Base(t); d.z = 0f; Vector3 o = d.normalized; Hit(k, t, Mathf.Atan2(o.y, o.x), 1.15f, i == 0 ? 0.05f : 0.008f, 1f); Blow(k, t, o * 30f, 12f, 0.4f, 0.3f); }
            for (int k = 0; k < home.Count; k++) if (!cut.Contains(k)) { Halt(k, lands); Walk(k, lands); }
        }
        /// Kick-Off: the one on the point booted back into the others.
        static void Boot(float t)
        {
            var o = Ordered(t); int first = o.First(k => (m.Foes[k].At(t) - m.Base(t)).x > 10f); var at = m.Foes[first].At(t); Hit(first, t, 0f, 1.3f, 0.07f, 8f); beats.Add(t); Blow(first, t, V(64f, 0f), 12f, 0.3f, 0f); fx.Add((app, glow) => app.RqFlick(at + V(0f, 0f, 20f), t, glow)); int n = 0;
            foreach (int k in o) { if (k == first) continue; var p = m.Foes[k].At(t); if (p.x < at.x || p.x > at.x + 92f || Mathf.Abs(p.y - at.y) > 26f) continue; float when = t + 0.05f + 0.1f * (p.x - at.x) / 74f; Hit(k, when, 0f, 0.8f, 0.01f, 2f); Blow(k, when, V(30f, p.y >= 0f ? 26f : -26f), 9f, 0.3f, 0f); n++; }
        }
        /// Fleche: the point carried through everyone on the line, who are thrown off it to either side.
        static void Run(float a, float b, float tip, float half)
        {
            int n = 0; foreach (int k in Ordered(a)) { for (float t = a; t <= b; t += 0.002f) { var p = m.Foes[k].At(t); if (Mathf.Abs(p.y) > half) break; if (p.x < m.Base(t).x + tip && p.x > m.Base(t).x - 10f) { if (n == 0) beats.Add(t); Hit(k, t, 0f, 1.15f, n == 0 ? 0.06f : 0.014f, n == 0 ? 7f : 2f); Blow(k, t, V(44f, p.y >= 2f ? 60f : -60f), 12f, 0.42f, 0.3f); n++; break; } } }
            fx.Add((app, glow) => app.RqComet(t => m.Base(t) + V(104f, 0f, 30f), a, b, glow));
        }
        /// Rose: the whole ring struck as it lands.
        static void Ring_(float t, float r, float push, float up)
        {
            int n = 0; fx.Add((app, glow) => app.RqBurst(m.Base(t), r, t, glow)); foreach (int k in Ordered(t).OrderBy(k => (m.Foes[k].At(t) - m.Base(t)).magnitude)) { Vector3 d = m.Foes[k].At(t) - m.Base(t); d.z = 0f; if (d.magnitude > r) continue; float at = t + 0.0006f * d.magnitude; if (n == 0) beats.Add(t); Hit(k, at, Mathf.Atan2(d.y, d.x), 1.1f, n == 0 ? 0.09f : 0.006f, n == 0 ? 8f : 1f); Blow(k, at, d.normalized * push, up, 0.55f, 0.6f); n++; }
        }
        static void Rose(float a, float b, float r) => fx.Add((app, glow) => app.RqRose(t => m.Base(t), a, b, r, glow));
        /// The Riposte's guard: the blade going round in front of it, shots stopped on it and sent back.
        static void Wheel(float a, float b) => fx.Add((app, glow) => app.RqWheel(m.Base(a) + V(40f, 0f, 28f), a, b, glow));
        static void Shots(float t)
        {
            foreach (var s in new[] { new Vector4(-0.3f, 0.17f, -16f, 0f), new Vector4(-0.2f, 0.25f, 13f, 0f), new Vector4(-0.1f, 0.33f, -6f, 0f), new Vector4(0f, 0.41f, 18f, 0f) })
            {
                Vector3 b = m.Base(t) + V(48f, s.z, 29f); float from = Mathf.Max(0f, t + s.x), to = t + s.y; m.Shots.Add(new LightMock.Shot_ { From = from, To = to, A = b + V(470f * (to - from), s.z * 0.8f), B = b }); m.Hits.Add(new LightMock.Hit { T = to, At = b, Size = 0.5f, Dir = 1.57f, Stop = 0f, Shake = 1f });
                fx.Add((app, glow) => app.RqReturn(b, V(1f, s.z * 0.012f), to, glow));
            }
        }
    }

    public partial class ArenaApp
    {
        static KmSet rqSet; static LightMock rqOf; static Rgba rqCol; static bool rqEdge;
        static readonly Rgba RqViolet = new Rgba(0.72f, 0.6f, 1f), RqRed = new Rgba(1f, 0.42f, 0.56f), RqPale = new Rgba(0.95f, 0.92f, 1f), RqBlush = new Rgba(1f, 0.9f, 0.92f), RqDust = new Rgba(0.62f, 0.58f, 0.62f);
        static Rgba RqHot => rqEdge ? RqBlush : RqPale;
        public static void RqTint(bool edge) { rqEdge = edge; rqCol = edge ? RqRed : RqViolet; LkGold = rqCol; LkWarm = RqHot; }

        /// The Rapier's clips while the mockup plays: its guard and the whole list as one move.
        static KmSet RqSets(Player p)
        {
            if (LkNow == null || p == null || p.Weapon == null || p.Weapon.Id != WeaponId.Rapier) return null;
            if (rqOf != LkNow) { rqOf = LkNow; rqSet = new KmSet("c 0 5|n 0 3|w 0 -38|l 0 -18 -13 43|B 0 200 60|R 0 12 4|L 0 -12 -5", "!" + LkNow.Body) { OneHand = true, Slip = 2f, Wide = 46f, Light = RqPale, Deep = new Rgba(0.45f, 0.35f, 0.85f), Rare = new Rgba(1f, 0.62f, 0.72f) }; }
            return rqSet;
        }
        static bool RqMove(ref KmMove o) { if (LkNow == null) return false; o.Clip = 1; o.T = LkT; o.By = LkNow; o.Into = 0.001f; return true; }

        /// The free hand where the clip has it, in the body's own frame (KmLeft carries it round from the look's place for it).
        bool RqLeft(float[] v, int l)
        {
            if (LkNow == null || l < 0) return false;
            var w = wpItems[l]; w.At = KtV(v, KtLeft); w.X = KtWay(v[TmBlade], v[TmBlade + 1]); wpItems[l] = w; return true;
        }

        /// The rapier flat ahead and the two hands: the clip has the rest, and how long the blade is.
        bool RqHold(Player p)
        {
            if (LkNow == null || p.Weapon.Id != WeaponId.Rapier) return false;
            if (!WpPose(p.Disp, 1f, "Rapier", p)) return true;
            V2 dir = V2.FromAngle(p.Aim), side = new V2(-dir.Y, dir.X), h = p.Disp + dir * 12f;
            WpAdd("Rapier", h, dir); WpAdd("RapierBlade", h + dir * 8f, dir, 1f, RapMocks.Blade(LkT)); WpArm(1, h, dir); WpArm(-1, p.Disp - dir * 10f - side * 9f, side * -1f); WpDone(); return true;
        }

        static float RqOut(float u) => 1f - (1f - u) * (1f - u) * (1f - u);

        /// A thrust's needle of light, and the ring it leaves in the air.
        public void RqStab(Vector3 from, Vector3 to, float t, float big, bool glow)
        {
            float life = 0.2f + 0.1f * big, a = LkAge(t); if (a < 0f || a > life) return; float u = RqOut(Mathf.Clamp01(a / 0.035f)), fade = 1f - Mathf.Clamp01((a - 0.05f) / (life - 0.05f));
            Vector3 q = LkAt(Vector3.Lerp(from, to, u)), p = LkAt(Vector3.Lerp(from, to, 0.55f * (1f - fade))), d = (q - p).normalized; V2 c = new V2(q.x, q.y); EfBegin(c, q.z);
            if (glow) { EfBar(p, q, 3f, 15f * big * fade, rqCol.WithAlpha(0f), rqCol.WithAlpha(0.6f * fade)); EfPuff(c, q.z, 11f * big * fade, rqCol.WithAlpha(0.5f * fade)); }
            else { EfBar(p, q, 0.6f, 8f * big * fade, rqCol.WithAlpha(0f), rqCol.WithAlpha(0.75f * fade)); EfBar(p, q, 0.3f, 3f * big * fade, RqHot.WithAlpha(0f), Rgba.White.WithAlpha(0.95f * fade)); EfBar(q, q + d * (18f * big), 7f * big * fade, 0.2f, Rgba.White.WithAlpha(fade), rqCol.WithAlpha(0f)); }
            float g = Mathf.Clamp01(a / (life * 0.8f)); for (int i = 0; i < (big > 1.5f ? 3 : 1); i++) RqHoop(LkAt(Vector3.Lerp(from, to, 0.86f - 0.24f * i)), d, (5f + 11f * RqOut(g)) * (big > 1.5f ? 1.5f - 0.3f * i : 1f), (glow ? 4f : 1.5f) * (1f - g), (glow ? rqCol : RqHot).WithAlpha((glow ? 0.45f : 0.8f) * (1f - g)));
            EfEnd();
        }
        /// A ring standing across `d`.
        void RqHoop(Vector3 c, Vector3 d, float r, float w, Rgba col)
        {
            if (w < 0.05f) return; Vector3 s = (new Vector3(-d.y, d.x, 0f).normalized + d * 0.5f).normalized, up = (Vector3.forward - d * 0.25f).normalized, was = c + s * r; const int N = 18;
            for (int i = 1; i <= N; i++) { float g = i * MathX.Tau / N; Vector3 at = c + s * (r * Mathf.Cos(g)) + up * (r * Mathf.Sin(g)); EfBar(was, at, w, w, col, col); was = at; }
        }
        /// The star where the big thrust goes home: a flower of thin rays.
        public void RqBloom(Vector3 px, float t, bool glow)
        {
            float a = LkAge(t); if (a < 0f || a > 0.5f) return; float u = a / 0.5f, grow = RqOut(Mathf.Clamp01(a / 0.1f)), fade = 1f - u; Vector3 w = LkAt(px); V2 c = new V2(w.x, w.y); EfBegin(c, w.z);
            if (glow) EfPuff(c, w.z, 44f * grow * fade, rqCol.WithAlpha(0.55f * fade));
            for (int i = 0; i < 12; i++) { float g = i * MathX.Tau / 12f + 0.13f, r = (i % 3 == 0 ? 64f : 36f) * grow; Vector3 d = new Vector3(0.45f * Mathf.Abs(Mathf.Cos(g)) , Mathf.Cos(g), Mathf.Sin(g)); EfBar(w + d * (6f + 26f * u), w + d * r, (glow ? 9f : 3.4f) * fade, 0.2f, (glow ? rqCol : Rgba.White).WithAlpha((glow ? 0.5f : 0.95f) * fade), rqCol.WithAlpha(0f)); }
            if (!glow) for (int i = 0; i < 14; i++) { float g = i * 2.4f, v = Mathf.Clamp01(a / (0.3f + 0.2f * EfNoise(i * 7 + 3))); if (v >= 1f) continue; Vector3 q = w + new Vector3(20f + 74f * RqOut(v), Mathf.Cos(g) * 34f * RqOut(v), Mathf.Sin(g) * 20f * RqOut(v)); EfBall(new V2(q.x, q.y), Mathf.Max(2f, q.z), 2.1f * (1f - v), RqHot, 6); }
            EfEnd();
        }
        /// The glint running to the point before it's let go.
        public void RqGlint(Vector3 px, float from, float to, bool glow)
        {
            if (LkT < from || LkT >= to) return; float u = (LkT - from) / (to - from), k = Mathf.Sin(MathX.Pi * Mathf.Min(1f, u * 1.05f)); Vector3 w = LkAt(px + new Vector3(-34f * (1f - u), 0f, 0f)); V2 c = new V2(w.x, w.y); EfBegin(c, w.z);
            if (glow) EfPuff(c, w.z, 20f * k, rqCol.WithAlpha(0.7f * k));
            for (int i = 0; i < 4; i++) { float g = i * MathX.Pi / 2f + 0.3f * u; Vector3 d = new Vector3(0f, Mathf.Cos(g), Mathf.Sin(g)); EfBar(w, w + d * ((i % 2 == 0 ? 24f : 17f) * k), (glow ? 6f : 2.6f) * k, 0.1f, (glow ? rqCol : Rgba.White).WithAlpha(0.95f), rqCol.WithAlpha(0f)); } EfEnd();
        }
        /// Lines of light along the way it went.
        public void RqDash(Func<float, Vector3> at, float a, float b, bool glow)
        {
            float age = LkAge(b), fade = LkT < a ? 0f : LkT < b ? 1f : 1f - age / 0.26f; if (fade <= 0f) return; Vector3 p = at(a), q = at(Mathf.Min(LkT, b)); if ((q - p).sqrMagnitude < 9f) return; p = Vector3.Lerp(p, q, 1f - fade);
            for (int i = 0; i < 6; i++) { float y = -11f + 4.4f * i, z = 12f + 30f * Mathf.Abs(EfNoise(i * 13 + 5)); Vector3 f = LkAt(p + new Vector3(-10f + 16f * EfNoise(i * 7), y, z)), g = LkAt(q + new Vector3(-8f, y * 0.8f, z)); EfBegin(new V2(g.x, g.y), g.z); EfBar(f, g, 0.3f, (glow ? 7f : 2.2f) * fade, rqCol.WithAlpha(0f), (glow ? rqCol : RqHot).WithAlpha((glow ? 0.35f : 0.75f) * fade)); EfEnd(); }
        }
        /// The floor struck: a low wave, dust, a few sparks.
        public void RqBurst(Vector3 px, float r, float t, bool glow)
        {
            float a = LkAge(t); if (a < 0f || a > 0.7f) return; V2 c = Lk2(LkAt(px)); int seed = (int)(t * 811f); float u = Mathf.Clamp01(a / 0.34f), fade = 1f - u; EfBegin(c, 6f);
            if (glow) { if (u < 1f) { EfPuff(c, 8f, Mathf.Min(70f, r) * (0.4f + 0.3f * u), rqCol.WithAlpha(0.45f * fade * fade)); EfWave(c, r * RqOut(u), 15f * fade + 2f, rqCol.WithAlpha(0.35f * fade)); } EfEnd(); return; }
            if (u < 1f) { EfWave(c, r * RqOut(u), 12f * fade + 2f, rqCol.WithAlpha(0.7f * fade)); EfWave(c, r * 0.96f * RqOut(u), 4.5f * fade + 1f, Rgba.White.WithAlpha(0.9f * fade)); }
            for (int i = 0; i < 12; i++) { float g = i * MathX.Tau / 12f + 0.4f * EfNoise(seed + i * 5), v = Mathf.Clamp01(a / (0.5f + 0.2f * EfNoise(seed + i))); if (v < 1f) EfPuff(c + V2.FromAngle(g) * (Mathf.Min(70f, r) * (0.3f + 0.75f * RqOut(v))), 4f + 11f * v, 5f + 9f * v, RqDust.WithAlpha(0.26f * (1f - v))); }
            EfEnd();
        }
        public void RqPuff(Vector3 px, Vector3 go, float t, bool glow) { float a = LkAge(t); if (glow || a < 0f || a > 0.45f) return; float v = a / 0.45f; V2 c = Lk2(LkAt(px + go * (20f * RqOut(v)))); EfBegin(c, 4f); EfPuff(c, 3f + 9f * v, 4f + 8f * v, RqDust.WithAlpha(0.26f * (1f - v))); EfEnd(); }

        /// Envelop: the point's spiral round the blade it is taking hold of.
        public void RqCoil(Vector3 px, float a, float b, bool glow)
        {
            if (LkT < a) return; float fade = LkT < b ? 1f : 1f - LkAge(b) / 0.14f; if (fade <= 0f) return; float u = Mathf.Clamp01((LkT - a) / (b - a)); Vector3 w = LkAt(px); EfBegin(new V2(w.x, w.y), w.z); Vector3 was = Vector3.zero; bool on = false; const int N = 40;
            for (int i = 0; i <= N; i++) { float v = u - 0.55f * (1f - i / (float)N); if (v < 0f) continue; float g = 2.2f * v * MathX.Tau, r = 20f - 8f * v; Vector3 at = w + new Vector3(-12f + 20f * v + 0.7f * Mathf.Sin(g) * r, 0.7f * Mathf.Sin(g) * r, Mathf.Cos(g) * r); float k = i / (float)N * fade; if (on) EfBar(was, at, (glow ? 8f : 2.6f) * k, (glow ? 8f : 2.6f) * k, (glow ? rqCol : RqHot).WithAlpha((glow ? 0.4f : 0.9f) * k), (glow ? rqCol : RqHot).WithAlpha((glow ? 0.4f : 0.9f) * k)); was = at; on = true; }
            EfEnd();
        }
        /// ...and the flick that throws it up.
        public void RqFlick(Vector3 px, float t, bool glow)
        {
            float a = LkAge(t); if (a < 0f || a > 0.26f) return; float u = a / 0.26f, fade = 1f - u; Vector3 w = LkAt(px); EfBegin(new V2(w.x, w.y), w.z); if (glow) EfPuff(new V2(w.x, w.y), w.z + 8f, 26f * fade, rqCol.WithAlpha(0.5f * fade));
            for (int i = 0; i < 7; i++) { float g = -0.9f + 0.3f * i; Vector3 d = new Vector3(0.25f, Mathf.Sin(g), Mathf.Cos(g)); EfBar(w + d * (8f + 30f * RqOut(u)), w + d * (22f + (i % 2 == 0 ? 44f : 28f) * RqOut(u)), (glow ? 6f : 2.4f) * fade, 0.2f, (glow ? rqCol : Rgba.White).WithAlpha(0.9f * fade), rqCol.WithAlpha(0f)); } EfEnd();
        }
        /// A petal of light shed off the edge, turning as it falls.
        public void RqPetal(Vector3 px, Vector3 go, float t, bool glow)
        {
            float a = LkAge(t); if (a < 0f || a > 0.7f) return; int seed = (int)(t * 977f); float u = a / 0.7f, fade = 1f - u * u; Vector3 w = LkAt(px + go * (34f * RqOut(u)) + new Vector3(8f * Mathf.Sin(seed + 7f * u), 8f * Mathf.Cos(seed * 1.3f + 6f * u), -24f * u * u + 6f * EfNoise(seed))); V2 c = new V2(w.x, w.y); EfBegin(c, w.z);
            if (glow) EfPuff(c, w.z, 5f * fade, rqCol.WithAlpha(0.3f * fade)); else { float g = seed + 9f * u; Vector3 d = new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0.6f * Mathf.Sin(g * 1.7f)) * 4.2f; EfBar(w - d, w, 0.3f, 3.4f * fade, rqCol.WithAlpha(fade), rqCol.WithAlpha(fade)); EfBar(w, w + d, 3.4f * fade, 0.3f, rqCol.WithAlpha(fade), RqBlush.WithAlpha(fade)); } EfEnd();
        }
        /// A crescent flying off the blade: thick in the middle, its horns trailing, tipped by `tilt`.
        public void RqWave(Vector3 o, Vector3 d, float wide, float far, float speed, float tilt, float t, bool glow)
        {
            float a = LkAge(t), life = far / speed; if (a < 0f || a > life + 0.1f) return; float x = Mathf.Min(far, speed * a), grow = 0.55f + 0.45f * Mathf.Clamp01(a / 0.1f), fade = Mathf.Min(1f, a / 0.02f) * (1f - Mathf.Clamp01((a - life * 0.55f) / (life * 0.45f + 0.1f))); if (fade <= 0f) return;
            Vector3 c = LkAt(o + d * x), s = new Vector3(-d.y, d.x, 0f) * Mathf.Cos(tilt) + Vector3.forward * Mathf.Sin(tilt); EfBegin(new V2(c.x, c.y), c.z); const int N = 18;
            for (int layer = 0; layer < (glow ? 1 : 2); layer++)
            {
                Vector3 inWas = c, outWas = c; Rgba edge = (glow || layer == 0 ? rqCol : Rgba.White).WithAlpha((glow ? 0.4f : layer == 0 ? 0.8f : 0.95f) * fade), tail = edge.WithAlpha(layer == 0 || glow ? 0.05f * fade : edge.A);
                for (int i = 0; i <= N; i++) { float v = -1f + 2f * i / N, k = 1f - v * v; Vector3 front = c + s * (wide * grow * 0.5f * v) - d * (wide * 0.4f * v * v + (layer == 1 ? 1.5f : 0f)), back = front - d * ((glow ? 26f : layer == 0 ? 20f : 4f) * k * (0.45f + wide / 130f)); if (i > 0) TmStrip(inWas, back, front, outWas, tail, tail, edge, edge); inWas = back; outWas = front; }
            }
            EfEnd();
        }
        /// A cut waiting to open: a thin line on whoever it passed, flaring as it lands.
        public void RqMark(Vector3 px, float g, float from, float lands, bool glow)
        {
            if (LkT < from) return; float a = LkAge(lands), held = LkT < lands ? 1f : 0f, fade = held > 0f ? 0.75f : 1f - a / 0.2f; if (fade <= 0f) return; float len = held > 0f ? 17f : 17f + 46f * RqOut(Mathf.Clamp01(a / 0.08f)), w = held > 0f ? 1.5f : 5f * fade; Vector3 c = LkAt(px), d = new Vector3(Mathf.Cos(g) * 0.8f, Mathf.Sin(g) * 0.8f, 0.55f); EfBegin(new V2(c.x, c.y), c.z);
            for (int s = -1; s <= 1; s += 2) EfBar(c, c + d * (len * s), glow ? w * 3f : w, 0.1f, (glow ? rqCol : Rgba.White).WithAlpha((glow ? 0.5f : 1f) * fade), (glow ? rqCol : RqBlush).WithAlpha(0f)); EfEnd();
        }
        /// The Fleche's light, ahead of its point and streaming back off it.
        public void RqComet(Func<float, Vector3> at, float a, float b, bool glow)
        {
            float fade = Mathf.Clamp01((LkT - a) / 0.05f) * (LkT < b ? 1f : 1f - LkAge(b) / 0.16f); if (LkT < a || fade <= 0f) return; Vector3 q = LkAt(at(Mathf.Min(LkT, b))), d = new Vector3(1f, 0f, 0f); EfBegin(new V2(q.x, q.y), q.z);
            for (int i = 0; i < 8; i++) { float g = i * MathX.Tau / 8f + LkReal * 9f; Vector3 s = new Vector3(0f, Mathf.Cos(g), Mathf.Sin(g)); EfBar(q + d * 8f, q + s * 15f - d * 46f, (glow ? 7f : 3f) * fade, 0.2f, (glow ? rqCol : Rgba.White).WithAlpha((glow ? 0.35f : 0.85f) * fade), rqCol.WithAlpha(0f)); } if (glow) EfPuff(new V2(q.x, q.y), q.z, 20f * fade, rqCol.WithAlpha(0.6f * fade)); EfEnd();
        }
        /// The Rose: five petals the blade draws round it, opening out as it lands.
        public void RqRose(Func<float, Vector3> at, float a, float b, float r, bool glow)
        {
            if (LkT < a) return; float fade = LkT < b + 0.02f ? 1f : 1f - LkAge(b + 0.02f) / 0.4f; if (fade <= 0f) return; float u = Mathf.Clamp01((LkT - a) / (b - a)), open = LkT < b ? 1f : 1f + 0.22f * RqOut(1f - fade); Vector3 w = LkAt(at(Mathf.Min(LkT, b))); w.z = 16f; EfBegin(new V2(w.x, w.y), w.z); const int P = 5, N = 40; Rgba col = (glow ? rqCol : RqBlush).WithAlpha((glow ? 0.35f : 0.9f) * fade), faint = rqCol.WithAlpha((glow ? 0f : 0.10f) * fade);
            for (int k = 0; k < P; k++)
            {
                float g0 = k * MathX.Tau / P + 0.3f, lit = Mathf.Clamp01(u * (P + 0.5f) - k); if (lit <= 0f) continue;
                Func<float, Vector3> leaf = v => { float g = g0 + 0.62f * Mathf.Sin(v * MathX.Tau), rr = r * open * Mathf.Sin(v * MathX.Pi); return w + new Vector3(Mathf.Cos(g) * rr, Mathf.Sin(g) * rr, 10f * Mathf.Sin(v * MathX.Pi)); };
                Vector3 inWas = w, outWas = w;
                for (int i = 0; i <= N * lit + 0.01f; i++)
                {
                    float v = i / (float)N, wd = (glow ? 11f : 3.6f) * 0.5f * Mathf.Sin(v * MathX.Pi * 0.9f + 0.2f) * fade; Vector3 q = leaf(v), d = leaf(Mathf.Min(1f, v + 0.01f)) - leaf(Mathf.Max(0f, v - 0.01f)), n = new Vector3(-d.y, d.x, 0f).normalized * wd;
                    if (i > 0) { TmStrip(inWas, q - n, q + n, outWas, col, col, col, col); if (!glow) TmStrip(w, w, q, (inWas + outWas) * 0.5f, faint.WithAlpha(0f), faint.WithAlpha(0f), faint, faint); }
                    inWas = q - n; outWas = q + n;
                }
            }
            EfEnd();
        }
        /// The Riposte's guard: a disc of light where the blade goes round.
        public void RqWheel(Vector3 px, float a, float b, bool glow)
        {
            if (LkT < a) return; float fade = Mathf.Clamp01((LkT - a) / 0.05f) * (LkT < b ? 1f : 1f - LkAge(b) / 0.12f); if (fade <= 0f) return; Vector3 w = LkAt(px); EfBegin(new V2(w.x, w.y), w.z); float g0 = (LkT - a) / (b - a) * 3f * MathX.Tau;
            for (int k = 0; k < 3; k++) { float r = 15f + 9f * k; Vector3 was = Vector3.zero; for (int i = 0; i <= 14; i++) { float g = g0 - 0.15f * i - k * 0.5f, f = (1f - i / 14f) * fade; Vector3 q = w + new Vector3(0.8f * Mathf.Sin(g) * r, 0.6f * Mathf.Sin(g) * r, Mathf.Cos(g) * r); if (i > 0) EfBar(was, q, (glow ? 9f : 3f) * f, (glow ? 9f : 3f) * f, (glow || k < 2 ? rqCol : Rgba.White).WithAlpha((glow ? 0.35f : 0.85f) * f), (glow || k < 2 ? rqCol : Rgba.White).WithAlpha((glow ? 0.35f : 0.85f) * f)); was = q; } } EfEnd();
        }
        /// A shot sent back the way it came, its own colour now.
        public void RqReturn(Vector3 px, Vector3 d, float t, bool glow)
        {
            float a = LkAge(t); if (a < 0f || a > 0.34f) return; Vector3 q = LkAt(px + d * (560f * a)), p = LkAt(px + d * Mathf.Max(0f, 560f * a - 44f)); V2 c = new V2(q.x, q.y); float fade = 1f - Mathf.Clamp01((a - 0.24f) / 0.1f); EfBegin(c, q.z);
            if (glow) EfPuff(c, q.z, 13f, RqViolet.WithAlpha(0.55f * fade)); else { EfBar(q, p, 5f, 0.4f, RqViolet.WithAlpha(0.9f * fade), RqViolet.WithAlpha(0f)); EfBall(c, q.z, 4.6f * fade, RqPale, 10); } EfEnd();
        }
    }
}
