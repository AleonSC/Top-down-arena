using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// WINDCLIP=<id>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d; windmock.sh runs it, 1 player): Wind Clash's two-stance rework acted out by the real figure and enemies in the real arena
// (WindMocks below): a move (WindMocks.Moves) by itself, or a list of them in WindMocks.Shows played into each other (`show`: chain one, the switch, chain two, the switch back).
// `today` and `today-alt` are the combo and the Tempest in the game, played by the game. A mockup: nothing else is played by the game's rules; Docs/WindClashRework.md says what each move is.
// It borrows the Lightbringer mockup's stage (ShotLightMock.cs: LightMock, the hits, the shots) and the Gale Wall mockup's ribbons of wind (ShotGaleMock.cs: GmWind, GmTwister).
// windmock.sh compiles copies of a few of the game's files that ask this one first, so the game has nothing of it.
static partial class Shot {
  static bool WindClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("WINDCLIP"); if (env == null) return false;
    var inv = System.Globalization.CultureInfo.InvariantCulture; Func<string, string, string> var_ = (k, no) => Environment.GetEnvironmentVariable(k) ?? no;
    var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1;
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    var g = host.Game; g.Bot = false; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    bool today = q[0].StartsWith("today"), alt = q[0] == "today-alt"; ArenaApp.WqInk();
    var m = WindMocks.Of(today ? "crescent" : q[0]); V2 home = new V2(600f, 520f);
    me.Kit = Kit.Elementalist; me.Role = Role.Tank; me.Stats = new Stats(); me.Def = Defs.Get(Role.Tank); me.Weapon = Defs.WeaponOf(WeaponId.WindClash); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f; me.Combo = 0;
    foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    var foes = new List<Enemy>(); Func<EnemyType, V2, Enemy> put = (type, at) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; return e; };
    foreach (var f in m.Foes) foes.Add(put(f.Type, home + LightMocks.XY(f.At(0f)) * (alt ? 0.72f : 1f)));
    var far = put(EnemyType.Brute, new V2(1500f, 80f));
    float zoom = float.Parse(var_("LKZOOM", "2.9"), inv); V2 look = new V2(58f, -14f);
    int from = q.Length > 2 ? int.Parse(q[2]) : Mathf.RoundToInt(m.Real(WindMocks.From) * 60f), len = q.Length > 3 ? int.Parse(q[3]) : alt ? 210 : today ? 130 : Mathf.RoundToInt(m.Real(WindMocks.To) * 60f), n = 0;
    var steps = new List<string>(); var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(1275f, 5f, 0f); set("aimLine", false);
    var rattle = typeof(ArenaApp).GetMethod("Rattle", f2); float was = -1f;
    ArenaApp.LkHome = home; ArenaApp.LkNow = today ? null : m; if (today) ArenaApp.LkLifts.Clear();
    for (int i = -30; i < len; i++) {
      float real = Mathf.Max(0f, i / 60f), t = m.Script(real); ArenaApp.LkT = t; ArenaApp.LkReal = real; ArenaApp.WqClock(real);
      if (today) {
        int at = i; g.State = MatchState.Fighting; me.Hp = me.MaxHp; me.InvulnT = 9f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear();
        foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
        HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(240f, 0f), Fire = !alt && at >= 8, WeaponAction = alt && at == 10 };
        foreach (var e in foes) { if (!alt || at < 0 || foes.IndexOf(e) % 3 != 0) e.FireT = 99f; else if (e.FireT > 1.1f) e.FireT = 0.1f + 0.13f * foes.IndexOf(e); e.Hp = e.MaxHp; }
        Step(host); me.InvulnT = 0f; me.Flash = 0f; me.Aim = 0f; far.Pos = far.Disp = new V2(1500f, 80f); far.FireT = 99f; foreach (var e in foes) e.Disp = e.Pos; me.Pos = me.Disp = home;
      } else {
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
          var e = foes[k]; var f = m.Foes[k]; var at = f.At(t); e.Pos = e.Disp = home + LightMocks.XY(at); e.Hp = e.MaxHp; e.FireT = 99f; e.FrozenT = e.FrostChillT = e.IceT = e.SlowT = 0f; e.StunT = WindMocks.Stunned(k, t) ? 0.2f : 0f; e.Flash = 0f;
          ArenaApp.LkLifts[e.Id] = at.z; e.AirFrom = 0f; e.AirMax = 0.6f; e.AirT = at.z > 3f ? 0.3f : 0f;
          foreach (float b in f.Struck) if (t >= b && real - m.Real(b) < 0.09f) e.Flash = 0.1f;
        }
        g.Effects.Clear(); g.Zones.Clear();
        foreach (var w in WindMocks.Waves) {  // today's own waves (WindClashLook.cs)
          float age = t < w.x ? -1f : real - m.Real(w.x), dur = Game.WcDur((int)w.y); if (age < 0f || age >= dur) continue; var b = m.Base(w.x);
          g.Effects.Add(new Effect { Kind = FxKind.WindWave, Pos = home + new V2(b.x, b.y), Pos2 = new V2(0f, me.Id * 4 + (int)w.y), Color = Game.WcColor, Radius = 1f, T = age, Dur = dur });
        }
      }
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); set("camZoom", zoom); var cam = new V2(0f, 0f); if (!today) for (int k = 0; k < 12; k++) { var b = m.Base(t - k * 0.03f); cam += new V2(b.x, b.y) * (1f / 12f); } set("camFocus", home + look + cam - new V2(lean.X, -lean.Y)); set("trauma", 0f);
      if (i >= from && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(var_("LKLABEL", "0") == "1" ? t.ToString("0.00") : today ? "" : WindMocks.Say(t)); }
      else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    public static class WindMocks
    {
        /// A move: its body's keys from its own start (SpellClips.cs's letters, H F Q for both sides; it begins from wherever the last one left it), s until the next may take over,
        /// the stance it begins in (and ends in, for a switch), and what it does.
        sealed class Move { public string Name, Body; public float Len; public int In, Out; public Action<float> Do = t => { }; }

        // The stances. Gust, close range, stands tall and side on, the left palm out ahead, the right at its ribs. Whirl, medium areas round you, sits low and wide, a ball of air turning between its hands.
        static readonly string[] Guards = {
            "h 7 11 27|l 20 -5 35|b -8 40|B 1 1|w 20|y 0|p 0|r 0|u 0|c 3|n 3|s 0|g 2|R -8 8 0|L 9 -6 0|e .25|E .25",
            "h 14 3 37|l 14 -2 19|b -8 40|B 2 0|w -8|y 0|p 0|r 0|u 0|c 9|n 10|s 0|g 2|R 2 11 0|L 1 -11 0|e .5|E .5" };
        static readonly string[] Stances = { "STANCE 1  GUST (close)", "STANCE 2  WHIRL (area)" };
        static readonly Vector2[][] Stage = {
            new[] { new Vector2(56f, -38f), new Vector2(92f, 8f), new Vector2(58f, 36f), new Vector2(104f, -32f), new Vector2(108f, 42f), new Vector2(56f, -2f) },
            new[] { new Vector2(66f, -42f), new Vector2(88f, 4f), new Vector2(20f, 72f), new Vector2(114f, -30f), new Vector2(104f, 38f), new Vector2(8f, -72f) } };

        static readonly Dictionary<string, Move> Moves = new Dictionary<string, Move> {
            // ---- Stance 1, Gust: close range, quick blows at whoever stands before you ----
            { "palms", new Move { Name = "Twin Palms", Len = 0.46f, Do = t => { Step(t + 0.05f, 0.07f, 7f); Step(t + 0.2f, 0.07f, 7f); Ball(t + 0.08f, 7f, 31f, -5f, 105f, 13f, 0.17f, 6f); Ball(t + 0.235f, -5f, 31f, 5f, 105f, 13f, 0.17f, 10f); },
                Body = "h .05 0 12 27,.085 28 3 32,.16 26 3 32,.23 2 12 26,.46 7 11 27|l .05 20 -6 34,.09 2 -12 27,.19 2 -12 27,.24 28 -3 32,.33 27 -3 32,.46 20 -5 35|B .05 1 1,.1 1 3,.18 1 3,.23 3 1,.46 1 1"
                    + "|w .05 34,.09 -36,.17 -32,.24 36,.34 32,.46 20|n .05 -2,.09 22,.17 12,.24 24,.34 18,.46 3|c .05 5,.09 9,.17 6,.24 10,.46 3|s .09 -4,.24 4,.46 0|R .03 -8 8 0,.07 4 9 5,.1 13 8 0,.19 13 8 0,.3 -7 8 0|L .05 8 -6 0,.18 -8 -7 0,.22 4 -8 5,.25 13 -7 0,.46 9 -6 0"
                    + "|e .03 .3,.07 1,.13 1,.2 .2|E .17 .2,.21 1,.3 1,.42 .25" } },
            { "scythe", new Move { Name = "Scythe Kick", Len = 0.54f, Do = t => { Step(t + 0.06f, 0.14f, 8f); Blade(t + 0.17f, 0.28f, 30f, 112f, 62f, -1f, 22f, 0f, 7f); Arc(t + 0.17f, 0.28f, 30f, 112f, 62f, 12f, 8f, 1f); },
                Body = "y .07 54,.13 30,.2 -60,.29 -190,.4 -330,.54 -360|h .07 4 20 30,.17 -6 20 34,.3 -2 22 30,.54 7 11 27|l .07 16 -12 32,.17 4 -22 36,.3 10 -18 32,.54 20 -5 35|F .07 2,.45 2,.54 1"
                    + "|w .07 24,.18 -20,.32 -8,.54 20|n .07 8,.17 -14,.3 4,.54 3|r .07 0,.17 -10,.3 0|s .16 -6,.34 0|c .07 9,.14 2,.3 7,.54 3|u .07 0,.15 7,.25 6,.33 0|R .07 -10 9 0,.12 8 12 14,.17 27 5 23,.23 26 2 20,.3 8 8 8,.37 -6 9 0,.54 -8 8 0|L .1 6 -5 0,.34 -2 -6 0,.54 9 -6 0|Q .05 .3,.12 1,.3 1,.44 .25" } },
            { "updraft", new Move { Name = "Updraft", Len = 0.64f, Do = t => { Step(t + 0.06f, 0.12f, 6f); Geyser(t + 0.19f, 76f, 0f, 62f, 112f); Lift(t + 0.19f, 20f, 122f, 56f); },
                Body = "H .09 14 11 10,.14 20 11 9,.2 22 11 36,.27 12 15 57,.42 10 16 58,.64 10 11 32|l .09 14 -11 10,.14 20 -11 9,.2 22 -11 36,.27 12 -15 57,.42 10 -16 58,.64 20 -5 35|F .1 0,.45 0,.64 1|w .1 0,.45 0,.64 20|n .1 36,.15 34,.25 -12,.42 -12,.64 3|c .1 13,.15 13,.24 0,.42 0,.64 3"
                    + "|g .1 -6,.26 24,.44 20,.64 2|u .16 0,.27 6,.36 5,.44 0|R .1 -2 9 0,.64 -8 8 0|L .1 8 -8 0,.64 9 -6 0|Q .08 .5,.14 1,.4 1,.58 .25" } },
            { "ram", new Move { Name = "Point Blank", Len = 1.0f, Do = t => { Step(t + 0.35f, 0.08f, 14f); Step(t + 0.47f, 0.2f, -14f); Gather(t + 0.05f, t + 0.36f); Ram(t + 0.38f, 150f, 42f); },
                Body = "h .12 2 15 24,.2 -7 17 23,.33 -8 17 23,.39 27 5 32,.62 26 5 32,1 7 11 27|l .12 8 6 30,.2 -4 9 32,.33 -5 9 32,.39 27 -5 32,.62 26 -5 32,1 20 -5 35|F .12 3,.34 3,.38 1,1 1|w .12 34,.2 50,.33 54,.4 -6,.62 -4,1 20|n .12 2,.33 -4,.4 38,.62 32,1 3"
                    + "|c .12 9,.33 12,.4 12,.62 11,1 3|s .2 7,.33 8,.4 0|g .4 6,1 2|R .2 -12 9 0,.34 -14 9 0,.4 -15 9 0,.66 -14 9 0,.84 -8 8 0|L .2 6 -7 0,.33 5 -7 0,.37 12 -7 5,.4 18 -7 0,.66 15 -7 0,.84 9 -6 0|Q .1 .5,.2 1,.56 1,.8 .25" } },
            { "cross", new Move { Name = "Cross Cut", Len = 0.5f, Do = t => { Step(t + 0.08f, 0.08f, 10f); Blade(t + 0.14f, 0.28f, 26f, 112f, 46f, 1f, 30f, 0.5f, 6f); Blade(t + 0.15f, 0.28f, 26f, 112f, 46f, -1f, 30f, -0.5f, 6f); Arc(t + 0.145f, 0.28f, 26f, 112f, 46f, 12f, 8f, 0f); },
                Body = "h .08 12 -14 46,.14 20 14 24,.2 6 27 14,.32 4 26 16,.5 7 11 27|l .08 14 13 46,.14 22 -13 24,.2 8 -27 14,.32 6 -26 16,.5 20 -5 35|F .08 3,.14 2,.34 2,.5 1|w .08 0,.34 0,.5 20|n .08 -8,.16 30,.32 22,.5 3|c .08 2,.16 9,.32 8,.5 3"
                    + "|R .08 -6 8 0,.16 -9 9 0|L .06 7 -6 0,.1 12 -7 5,.15 15 -7 0,.5 9 -6 0|Q .05 .5,.09 1,.28 1,.42 .25" } },
            { "crescent", new Move { Name = "Crescent", Len = 0.34f, Do = t => { Wave(t, 0); Arc(t, Game.WcArcDur, Game.WcArcR0, Game.WcArcR1, 55f, 45f, 2f, 1f); }, Body = ArenaApp.WqGame("WindSwipe", false) } },
            { "flurry", new Move { Name = "Palm Flurry", Len = 0.66f, Do = t => { Step(t + 0.05f, 0.34f, 10f); for (int i = 0; i < 6; i++) Ball(t + 0.07f + 0.06f * i + (i == 5 ? 0.03f : 0f), i % 2 == 0 ? 7f : -7f, 29f + 3f * (i % 3), new[] { -14f, 16f, 2f, -24f, 24f, 0f }[i], 100f, i == 5 ? 14f : 9f, 0.13f, i == 5 ? 12f : 2f); },
                Body = "h .03 2 10 28,.07 28 2 32,.13 4 11 28,.19 28 3 36,.25 4 11 28,.31 28 6 30,.37 0 12 27,.44 2 12 27,.66 7 11 27|l .07 3 -12 28,.13 28 -2 34,.19 4 -12 28,.25 28 -5 32,.31 2 -13 28,.35 -4 -13 28,.4 30 0 33,.5 29 0 33,.66 20 -5 35|B .06 1 3,.1 3 1,.16 1 3,.22 3 1,.28 1 3,.38 3 1,.5 3 1,.66 1 1"
                    + "|w .07 -24,.13 24,.19 -24,.25 26,.31 -26,.4 40,.5 36,.66 20|n .06 20,.34 18,.4 30,.5 26,.66 3|c .06 9,.34 8,.4 11,.5 10,.66 3|R .05 -9 9 0,.66 -8 8 0|L .05 12 -7 0,.36 13 -7 0,.66 9 -6 0|e .03 .6,.07 1,.34 .8,.56 .25|E .08 .6,.13 1,.5 1,.62 .25" } },

            // ---- Stance 2, Whirl: medium areas, mostly all the way round you ----
            { "drag", new Move { Name = "Drag Wind", Len = 0.56f, In = 1, Out = 1, Do = t => { Suck(t + 0.17f, 0.24f, 170f, 180f, 28); Pull(t + 0.17f, 0.24f, 170f, 180f, 34f); },
                Body = "h .09 27 11 33,.15 27 9 33,.24 8 17 28,.31 -8 19 25,.4 -6 18 26,.56 14 3 37|l .09 26 -12 32,.15 27 -10 32,.24 12 -14 30,.31 -4 -17 26,.4 -2 -16 26,.56 14 -2 19|F .1 1,.16 -1,.38 -1,.5 2|w .09 -6,.16 0,.31 10,.56 -8|n .09 30,.15 32,.3 -14,.4 -10,.56 10"
                    + "|c .09 7,.16 9,.3 13,.4 12,.56 9|R .2 0 11 0,.3 -11 11 0,.4 -11 11 0,.54 2 11 0|L .08 12 -9 0,.4 12 -9 0,.54 1 -11 0|Q .08 1,.34 1,.48 .5" } },
            { "wheel", new Move { Name = "Wind Wheel", Len = 0.76f, In = 1, Out = 1, Do = t => { Turn(t + 0.1f, t + 0.62f, 135f); Round(t + 0.15f, 0.2f, 135f, 9f, 3f); Round(t + 0.41f, 0.2f, 135f, 22f, 12f); },
                Body = "y .08 -36,.2 60,.34 280,.48 480,.62 690,.76 720|h .08 10 -6 30,.18 4 30 30,.6 4 30 26,.76 14 3 37|l .08 10 8 24,.18 2 -30 24,.6 2 -30 30,.76 14 -2 19|F .08 3,.18 2,.6 2|w .08 -22,.2 8,.6 8,.76 -8|n .08 16,.2 4,.6 6,.76 10|c .08 13,.2 6,.45 8,.62 12,.76 9|u .14 0,.26 4,.5 4,.6 0"
                    + "|R .1 4 11 0,.2 2 8 4,.4 2 7 4,.6 4 12 0|L .1 -2 -11 0,.2 -4 -8 3,.4 -4 -7 3,.6 -2 -12 0|Q .08 .6,.14 1,.6 1,.72 .5" } },
            { "twister", new Move { Name = "Twister", Len = 1.0f, In = 1, Out = 1, Do = t => { Whirl(t + 0.2f, t + 0.9f, 80f, 112f); },
                Body = "h .07 20 -2 24,.13 16 5 40,.19 27 4 26,.27 24 6 40,.36 12 14 55,.46 6 20 54,.56 14 12 57,.66 7 20 54,.76 14 12 57,.84 20 10 34,1 14 3 37|l .07 16 5 42,.13 20 -3 22,.19 27 -4 24,.27 24 -8 30,.4 20 -14 28,.8 20 -14 26,1 14 -2 19|B .07 3 3,.19 1 1,.36 0 1,.78 0 1,.88 2 0"
                    + "|w .07 -14,.13 14,.19 0,.36 12,.5 4,.64 14,.8 -6,1 -8|n .1 14,.19 26,.36 -2,.76 -2,.86 18,1 10|c .1 12,.19 11,.36 5,.76 5,.86 11,1 9|g .19 0,.38 12,.76 12,.88 0|s .46 4,.56 -3,.66 4,.76 -3,.88 0|R .19 -6 10 0,.8 -6 10 0,.98 2 11 0|L .19 9 -9 0,.8 9 -9 0,.98 1 -11 0|e .05 .7,.14 1,.84 1,.96 .5|E .05 .7,.14 1,.34 .4" } },
            { "down", new Move { Name = "Downburst", Len = 1.12f, In = 1, Out = 1, Do = t => { Jet(t + 0.16f, 0f); Fall(t + 0.56f, 150f); Flat(t + 0.58f, 158f, 30f); },
                Body = "H .1 8 18 8,.16 4 22 10,.27 6 24 44,.42 2 20 60,.5 2 20 60,.57 21 12 8,.78 20 12 8,1.12 14 8 28|h .1 8 18 8,.16 4 22 10,.27 6 24 44,.42 2 20 60,.5 2 20 60,.57 21 12 8,.78 20 12 8,1.12 14 3 37|l .1 8 -18 8,.16 4 -22 10,.27 6 -24 44,.42 2 -20 60,.5 2 -20 60,.57 21 -12 8,.78 20 -12 8,1.12 14 -2 19"
                    + "|F .1 2,.3 0,.5 0,.56 2,.8 2|w .1 0,.9 0|y .16 0,.5 360|n .1 24,.2 -4,.42 -14,.5 -18,.58 44,.78 40,1.12 10|c .1 14,.2 2,.42 2,.5 0,.58 14,.78 13,1.12 9|g .2 14,.5 20,.58 -6,1 2|u .14 0,.24 24,.36 39,.48 40,.565 0|R .14 2 10 0,.28 -4 8 4,.46 2 8 9,.57 8 11 0,.8 8 11 0,1.05 2 11 0|L .14 1 -10 0,.28 3 -8 2,.46 -3 -8 8,.57 -9 -11 0,.8 -9 -11 0,1.05 1 -11 0|Q .08 1,.74 1,1 .5" } },
            { "lap", new Move { Name = "Slipstream Lap", Len = 0.92f, In = 1, Out = 1, Do = t => { Lap(t + 0.12f, t + 0.74f, 86f, 92f); },
                Body = "h .1 -4 16 20,.18 -18 18 30,.66 -18 18 30,.78 18 14 30,.92 14 3 37|l .1 -2 -14 20,.18 -18 -18 32,.66 -18 -18 32,.78 16 -12 24,.92 14 -2 19|F .1 2,.7 2|w .1 0,.74 0,.92 -8|n .1 26,.18 36,.66 34,.76 -6,.92 10|c .1 14,.18 8,.66 8,.77 13,.92 9|g .18 18,.7 14,.8 2"
                    + "|R .12 2 9 0,.18 16 7 2,.24 -12 7 9,.3 16 7 2,.36 -12 7 9,.42 16 7 2,.48 -12 7 9,.54 16 7 2,.6 -12 7 9,.66 16 7 2,.76 4 11 0,.92 2 11 0|L .12 1 -9 0,.18 -12 -7 9,.24 16 -7 2,.3 -12 -7 9,.36 16 -7 2,.42 -12 -7 9,.48 16 -7 2,.54 -12 -7 9,.6 16 -7 2,.66 -12 -7 9,.76 -4 -11 0,.92 1 -11 0|Q .1 1,.72 1,.88 .5" } },
            { "ring", new Move { Name = "Clash Ring", Len = 0.62f, In = 1, Out = 1, Do = t => { Wave(t, 3); Round(t + 0.02f, 0.12f, 112f, 60f, 6f, true); }, Body = ArenaApp.WqGame("WindRing", false) } },

            // ---- The switches: each does its own move and leaves everyone where the next stance wants them ----
            { "undertow", new Move { Name = "Undertow", Len = 0.82f, In = 0, Out = 1, Do = t => { Suck(t + 0.24f, 0.3f, 260f, 180f, 34); Gathered(t + 0.24f, 0.3f, 260f); Shots(t + 0.3f); Turn(t + 0.44f, t + 0.78f, 64f); },
                Body = "h .12 10 30 34,.2 6 34 36,.3 12 18 32,.38 9 -8 32,.5 10 -6 34,.62 14 0 38,.82 14 3 37|l .12 16 -26 36,.2 10 -33 36,.3 14 -16 28,.38 11 10 24,.5 12 8 22,.62 14 2 20,.82 14 -2 19|F .14 1,.24 0,.3 3,.5 3|B .14 1 1,.24 0 0,.32 3 3,.5 3 3,.7 2 0"
                    + "|y .2 0,.3 20,.6 360,.82 360|w .12 20,.2 0,.38 -16,.82 -8|n .12 2,.2 -12,.34 24,.5 16,.82 10|c .2 0,.34 12,.5 13,.82 9|g .2 16,.34 -4,.6 2|u .1 0,.2 3,.28 0|R .2 -4 9 0,.34 2 9 0,.44 6 9 4,.56 2 11 0|L .2 8 -8 0,.34 4 -8 0,.44 -4 -8 4,.56 1 -11 0|Q .1 1,.6 1,.76 .5" } },
            { "clap", new Move { Name = "Thunderclap", Len = 0.86f, In = 1, Out = 0, Do = t => { Step(t + 0.27f, 0.06f, 8f); Step(t + 0.5f, 0.2f, -8f); Suck(t + 0.08f, 0.18f, 190f, 180f, 24); Clap(t + 0.31f, 145f); Shots(t + 0.06f, 0.27f); },
                Body = "h .1 8 26 30,.2 -8 32 38,.27 -8 33 39,.31 25 1.5 34,.5 24 2 34,.62 18 12 32,.86 7 11 27|l .1 8 -26 30,.2 -8 -32 38,.27 -8 -33 39,.31 25 -1.5 34,.5 24 -2 34,.62 22 -9 34,.86 20 -5 35|F .1 1,.27 1,.3 3,.5 3,.66 1|w .1 0,.5 0,.86 20|n .1 2,.2 -16,.27 -20,.32 32,.5 26,.86 3"
                    + "|c .1 6,.2 1,.27 0,.32 11,.5 10,.86 3|g .2 18,.28 20,.32 -2|u .1 0,.22 8,.27 7,.32 0|R .2 -2 10 0,.32 -10 10 0,.5 -10 10 0,.7 -8 8 0|L .1 2 -10 0,.24 8 -9 7,.32 13 -9 0,.5 13 -9 0,.7 9 -6 0|Q .08 1,.5 1,.7 .25" } },
            { "tail", new Move { Name = "Tailwind", Len = 0.84f, In = 0, Out = 1, Do = t => { Step(t + 0.16f, 0.26f, 96f); Jet(t + 0.14f, 1f); Dash(t + 0.16f, t + 0.44f); Through(t + 0.17f, t + 0.38f); Turn(t + 0.4f, t + 0.78f, 72f); },
                Body = "h .12 -6 15 22,.19 10 20 30,.38 6 26 32,.5 -8 22 30,.66 10 10 36,.84 14 3 37|l .12 2 -12 22,.19 -8 -24 32,.38 2 -28 32,.5 16 -14 26,.66 16 -6 20,.84 14 -2 19|F .12 2,.5 2|B .12 2 2,.56 2 2,.8 2 0|y .16 0,.24 60,.42 540,.56 720,.84 720|w .12 24,.24 0,.84 -8|n .12 20,.2 26,.42 6,.84 10"
                    + "|c .12 13,.2 3,.38 4,.48 13,.84 9|u .14 0,.24 15,.34 14,.44 0|R .14 -10 8 0,.22 -12 5 8,.38 4 6 7,.46 4 11 0,.84 2 11 0|L .14 10 -6 0,.22 6 -5 9,.38 -4 -6 7,.46 -3 -11 0,.84 1 -11 0|Q .1 1,.6 1,.78 .5" } },
            { "draft", new Move { Name = "Backdraft", Len = 0.86f, In = 1, Out = 0, Do = t => { Step(t + 0.2f, 0.3f, -64f); Suck(t + 0.24f, 0.26f, 200f, 80f, 26); Drafted(t + 0.24f); Shots(t + 0.3f); },
                Body = "h .1 10 20 16,.16 2 22 18,.23 26 7 32,.44 25 8 33,.6 16 10 30,.86 7 11 27|l .1 10 -20 16,.16 2 -22 18,.23 26 -7 32,.44 25 -8 33,.6 22 -7 34,.86 20 -5 35|F .1 2,.18 3,.23 1|w .1 0,.5 0,.86 20|n .1 22,.16 20,.24 -6,.42 -14,.54 24,.7 12,.86 3"
                    + "|c .1 14,.2 4,.4 2,.52 12,.7 8,.86 3|g .24 6,.5 4|u .17 0,.28 17,.38 16,.5 0|R .16 2 10 0,.26 4 8 9,.4 -6 8 8,.5 -14 9 0,.7 -14 9 0,.86 -8 8 0|L .16 1 -10 0,.26 9 -8 9,.4 6 -8 8,.5 8 -8 0,.86 9 -6 0|Q .08 1,.4 1,.6 .25" } },
        };

        /// The lists, played into each other.
        static readonly Dictionary<string, string> Shows = new Dictionary<string, string> {
            { "show", "palms scythe updraft ram tail drag wheel twister down clap" },
            { "sw-tail", "tail wheel clap" }, { "sw-under", "undertow wheel draft" }, { "a-both", "undertow clap" },
            { "gust", "palms scythe updraft ram" }, { "whirl", "drag wheel twister down" },
        };
        /// The chain builder's clips: a move cut out of the list it belongs in (so the chain as it is plays without a seam), or, for one that isn't in it, out of the moves before it.
        static readonly Dictionary<string, string> Cuts = new Dictionary<string, string> {
            { "c-palms", "gust:0" }, { "c-scythe", "gust:1" }, { "c-updraft", "gust:2" }, { "c-ram", "gust:3" }, { "c-cross", "palms cross:1" }, { "c-flurry", "palms flurry:1" }, { "c-crescent", "palms crescent:1" },
            { "c-drag", "whirl:0" }, { "c-wheel", "whirl:1" }, { "c-twister", "whirl:2" }, { "c-down", "whirl:3" }, { "c-lap", "drag lap:1" }, { "c-ring", "drag ring:1" },
        };
        public static float From, To;  // the part of the list a clip shows (s)
        public static readonly List<Vector2> Waves = new List<Vector2>();  // today's waves: when, which step
        public static readonly List<float> Thrown = new List<float>();     // when what floats over its palm goes with a move
        internal static ArenaApp.KtClip Pose;

        static LightMock m; static List<Vector3> home, ends;  // where each enemy walks back to, and where it will be once every blow has run out
        static readonly Dictionary<int, int> walks = new Dictionary<int, int>(); static readonly List<Vector3> stun = new List<Vector3>(); static readonly Dictionary<int, List<Vector4>> ways = new Dictionary<int, List<Vector4>>();
        static readonly List<KeyValuePair<float, string>> said = new List<KeyValuePair<float, string>>(); static readonly List<Vector4> moved = new List<Vector4>(); static readonly List<Func<float, Vector3>> ran = new List<Func<float, Vector3>>();
        static readonly List<Action<ArenaApp, bool>> fx = new List<Action<ArenaApp, bool>>();
        static Vector3 V(float x, float y, float z = 0f) => new Vector3(x, y, z);
        static Vector3 Flat(Vector3 v) => new Vector3(v.x, v.y, 0f);
        static Vector3 Round(float a) => new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
        static float S(float t, float a, float b) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }
        public static bool Stunned(int k, float t) { foreach (var s in stun) if ((int)s.x == k && t >= s.y && t < s.z) return true; return false; }
        public static string Say(float t) { string s = ""; foreach (var k in said) if (t >= k.Key) s = k.Value; return s; }

        public static LightMock Of(string id)
        {
            int only = -1; if (Cuts.TryGetValue(id, out var cut)) { id = cut.Split(':')[0]; only = int.Parse(cut.Split(':')[1]); }
            bool listed = Shows.TryGetValue(id, out var line), show = listed && only < 0; var ids = (listed ? line : id).Split(' '); int st = Moves[ids[0]].In;
            m = new LightMock { Look = new V2(92f, 0f), Glow = t => 0f }; walks.Clear(); fx.Clear(); moved.Clear(); ran.Clear(); said.Clear(); stun.Clear(); ways.Clear(); Waves.Clear(); Thrown.Clear(); LapFrom = LapTo = 99f;
            foreach (var p in Stage[st]) m.Foes.Add(new LightMock.Foe { Stand = V(p.x, p.y) });
            home = m.Foes.Select(f => f.Stand).ToList(); ends = home.ToList();
            // the body: each move's keys laid after the last one's, from where that one had got to
            float lead = show ? 0.35f : 0f, at = lead; var starts = new List<float>(); var keys = new Dictionary<char, List<float[]>>();
            foreach (var g in Parse(Guards[st], true)) keys[g.Key] = new List<float[]> { g.Value[0], Copy(g.Value[0], lead) };
            for (int i = 0; i < ids.Length; i++)
            {
                var mv = Moves[ids[i]]; starts.Add(at); Thrown.Add(at); Lay(keys, Parse(mv.Body, false), at, Parse(Guards[mv.In], true)); at += mv.Len; st = mv.Out;
                if (show && id[1] != '-') said.Add(new KeyValuePair<float, string>(starts[i], mv.In != mv.Out ? "ALT: STANCE CHANGE  " + mv.Name.ToUpperInvariant() : Stances[mv.In] + "  " + mv.Name));
            }
            float back = show ? 0.3f : 0.14f; var rest = Parse(Guards[st], true); foreach (var g in rest) g.Value[0] = Copy(g.Value[0], back);
            Lay(keys, rest, at, rest); m.Len = at + back + (show ? 0.4f : 0f);
            From = only < 0 ? 0f : starts[only]; To = only < 0 ? m.Len : only + 1 < ids.Length ? starts[only + 1] : m.Len;
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            Pose = new ArenaApp.KtClip(string.Join("|", keys.Select(k => k.Key + " " + string.Join(",", k.Value.Select(v => string.Join(" ", v.Select(x => x.ToString("0.#####", inv)).ToArray())).ToArray())).ToArray()));
            m.Base = t => { Vector3 b = Vector3.zero; foreach (var s in moved) b.x += s.z * S(t, s.x, s.x + s.y); foreach (var r in ran) b += r(t); return b; };
            for (int i = 0; i < ids.Length; i++) Moves[ids[i]].Do(starts[i]);
            foreach (var w in ways)  // (the twister's turns, added to where each stands)
            {
                Vector3 s = m.Foes[w.Key].Stand; var k = new List<string> { "0 " + P(s) }; foreach (var v in w.Value) k.Add(v.x.ToString("0.####", inv) + " " + P(s + V(v.y, v.z, v.w))); m.Foes[w.Key].Way = new ArenaApp.KtClip("h " + string.Join(",", k.ToArray()));
            }
            m.Fx = (app, glow) => { foreach (var f in fx) f(app, glow); };
            m.Hits.Sort((a, b) => a.T.CompareTo(b.T)); m.Done(); return m;
        }
        static string P(Vector3 v) { var inv = System.Globalization.CultureInfo.InvariantCulture; return v.x.ToString("0.###", inv) + " " + v.y.ToString("0.###", inv) + " " + v.z.ToString("0.###", inv); }

        static Dictionary<char, List<float[]>> Parse(string s, bool still)
        {
            var o = new Dictionary<char, List<float[]>>(); var inv = System.Globalization.CultureInfo.InvariantCulture; var all = s.Split('|').Select(x => x.Trim()).ToList();
            foreach (var q in all.OrderBy(x => "HFQ".IndexOf(x[0]) >= 0 ? 0 : 1))  // (a line for both sides, then any of its own over it)
            {
                var part = q.Substring(1).Split(',').Select(k => ((still ? "0 " : "") + k.Trim()).Split(' ').Select(x => float.Parse(x, inv)).ToArray()).ToList();
                if (q[0] == 'H') { o['h'] = part; o['l'] = part.Select(k => new[] { k[0], k[1], -k[2], k[3] }).ToList(); } else if (q[0] == 'F') o['B'] = part.Select(k => new[] { k[0], k[1], k[1] }).ToList(); else if (q[0] == 'Q') { o['e'] = part; o['E'] = part.Select(k => (float[])k.Clone()).ToList(); } else o[q[0]] = part;
            }
            return o;
        }
        static float[] Copy(float[] k, float t) { var c = (float[])k.Clone(); c[0] = t; return c; }

        /// One move's keys from `at`: every channel is held where it has got to, cut off there, and taken on from; one the move has nothing for eases to the guard. Turns go the short way round.
        static void Lay(Dictionary<char, List<float[]>> keys, Dictionary<char, List<float[]>> mine, float at, Dictionary<char, List<float[]>> guard)
        {
            foreach (char c in keys.Keys.ToList())
            {
                var list = keys[c]; int wide = list[0].Length - 1; var inv = System.Globalization.CultureInfo.InvariantCulture;
                var was = new ArenaApp.KtClip(c + " " + string.Join(",", list.Select(v => string.Join(" ", v.Select(x => x.ToString("0.#####", inv)).ToArray())).ToArray())); int ch = "hhhbbglllyprucnwsRRRLLLeBBE".IndexOf(c);
                var now = new float[wide + 1]; now[0] = at; for (int i = 0; i < wide; i++) now[i + 1] = was.At(ch + i, at, 0f);
                list.RemoveAll(k => k[0] >= at - 1e-4f); list.Add(Copy(now, at - 0.0002f));
                var next = mine.TryGetValue(c, out var own) ? own : guard[c].Select(k => Copy(k, 0.14f)).ToList();
                if (c == 'y') now[1] -= 360f * Mathf.Round((now[1] - next[0][1]) / 360f);
                list.Add(Copy(now, at)); foreach (var k in next) if (k[0] > 0.004f) list.Add(Copy(k.Length == wide + 1 ? k : k.Concat(new float[wide + 1 - k.Length]).ToArray(), at + k[0]));
            }
        }

        // ---- What a move does ----
        static void Step(float t, float dur, float x) => moved.Add(new Vector4(t, dur, x, 0f));
        static void Wave(float t, int step) => Waves.Add(new Vector2(t, step));
        static void Hit(int k, float t, float dir, float size, float stop, float shake) { var p = m.Foes[k].At(t); m.Hits.Add(new LightMock.Hit { T = t, At = V(p.x - 5f, p.y, p.z + 26f), Size = size, Dir = dir, Stop = stop, Shake = shake }); }
        static void Thud(float t, float stop, float shake) => m.Hits.Add(new LightMock.Hit { T = t, At = V(-9000f, 0f), Size = 0.01f, Stop = stop, Shake = shake });
        static List<int> Near(float t) { var b = m.Base(t); return Enumerable.Range(0, m.Foes.Count).OrderBy(k => Flat(m.Foes[k].At(t) - b).magnitude).ToList(); }
        static float Off(Vector3 d) => Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;

        /// An enemy knocked `go`, `up` off its feet, stunned; then it walks back to where it stood (`stays`: this is where it stands now).
        static void Blow(int k, float t, Vector3 go, float up, float dur, float stunned, bool stays = false)
        {
            var f = m.Foes[k]; go.z = 0f;
            if (walks.TryGetValue(k, out int w) && f.Blows[w].T + f.Blows[w].Dur > t)  // (still on its way back: it stops where it has got to)
            {
                var b = f.Blows[w]; float u = Mathf.Clamp01((t - b.T) / b.Dur), o = 1f - (1f - u) * (1f - u); Vector3 rest = b.Go * (1f - o); ends[k] -= rest; go += stays ? rest : Vector3.zero;
                b.Go = b.Go * o; b.Dur = Mathf.Max(0.001f, Mathf.Min(b.Dur, t - b.T)); f.Blows[w] = b;
            }
            walks.Remove(k); f.Blows.Add(new LightMock.Blow { T = t, Dur = dur, Go = go, Up = up }); f.Struck.Add(t); ends[k] += go; if (stunned > 0f) stun.Add(V(k, t + dur * 0.8f, t + dur + stunned));
            if (stays) { home[k] = ends[k]; return; }
            Vector3 d = home[k] - ends[k]; if (d.magnitude < 1f) return; f.Blows.Add(new LightMock.Blow { T = t + dur + stunned * 0.6f + 0.05f, Dur = 0.35f + d.magnitude / 90f, Go = d }); walks[k] = f.Blows.Count - 1; ends[k] = home[k];
        }
        /// Everyone to their places for a stance, round where you will stand.
        static void Places(float t, float[] when, int stance, float settled, float up, float dur, float stunned, float size, float stop, float shake, float dir)
        {
            Vector3 b = m.Base(settled); int n = 0; var left = Stage[stance].Select(p => b + V(p.x, p.y)).ToList();
            foreach (int k in Near(t)) { float at = when[k]; if (at < 0f) continue; Vector3 p = Flat(m.Foes[k].At(at)), s = left.OrderBy(q => (q - p).sqrMagnitude - (p.y * q.y > 0f ? 2000f : 0f)).First(); left.Remove(s); Hit(k, at, dir, size, n == 0 ? stop : 0.006f, n == 0 ? shake : 1f); n++; Blow(k, at, s - ends[k], up, dur, stunned, true); }
        }

        // what each of Gust's does
        static void Ball(float t, float y0, float z, float deg, float far, float size, float dur, float push)
        {
            Vector3 b = m.Base(t), a = b + V(26f, y0 * 0.5f, z), d = Round(deg * Mathf.Deg2Rad); fx.Add((app, glow) => app.WqBall(a, d, far - 26f, size, t, dur, glow)); fx.Add((app, glow) => app.WqPuff(a, t, 20f, glow)); int n = 0;
            foreach (int k in Near(t)) for (float s = 0f; s <= dur; s += 0.003f) { Vector3 h = a + d * ((far - 26f) * ArenaApp.WqOut(s / dur)), e = m.Foes[k].At(t + s) - h; e.z = 0f; if (e.magnitude > size + 15f) continue; Hit(k, t + s, deg * Mathf.Deg2Rad, 0.95f, n == 0 ? 0.03f : 0.008f, n == 0 ? 3.5f : 1f); n++; Blow(k, t + s, d * push, 4f, 0.28f, 0f); break; }
        }
        static void Blade(float t, float dur, float r0, float r1, float half, float way, float z, float tilt, float thick) { Vector3 b = m.Base(t); fx.Add((app, glow) => app.WqBlade(b, t, dur, r0, r1, half * Mathf.Deg2Rad, way, z, tilt, thick, glow)); }
        /// A wave running out across the front (half its width in degrees): each struck as it gets there.
        static void Arc(float t, float dur, float r0, float r1, float half, float push, float up, float sideways)
        {
            Vector3 b = m.Base(t); int n = 0; foreach (int k in Near(t)) for (float s = 0f; s <= dur * 0.8f; s += 0.003f) { Vector3 d = Flat(m.Foes[k].At(t + s) - b); if (Mathf.Abs(Off(d)) > half + 6f) break; if (d.magnitude - 12f > r0 + (r1 - r0) * ArenaApp.WqOut(s / dur)) continue; Vector3 o = d.normalized; Hit(k, t + s, Mathf.Atan2(o.y, o.x) - sideways * 0.9f, 1.05f, n == 0 ? 0.045f : 0.01f, n == 0 ? 4.5f : 1.2f); n++; Blow(k, t + s, o * push, up, 0.32f, 0f); break; }
        }
        static void Beam(float t, float dur, float far, float half, float push)
        {
            Vector3 b = m.Base(t); int n = 0; foreach (int k in Near(t)) { Vector3 d = Flat(m.Foes[k].At(t) - b); if (d.x < 0f || d.x > far || Mathf.Abs(d.y) > half) continue; float at = t + 0.03f + dur * (1f - Mathf.Pow(1f - d.x / far, 0.34f)); Hit(k, at, 0f, 1.1f, n == 0 ? 0.04f : 0.01f, n == 0 ? 5f : 1.5f); n++; Blow(k, at, V(push, 0f), 4f, 0.34f, 0f); }
        }
        static void Geyser(float t, float x, float y, float r, float h) { Vector3 b = m.Base(t) + V(x, y); fx.Add((app, glow) => app.WqGeyser(b, t, r, h, glow)); }
        static void Lift(float t, float a, float b, float half)
        {
            Vector3 c = m.Base(t); int n = 0; foreach (int k in Near(t)) { Vector3 d = m.Foes[k].At(t) - c; if (d.x < a || d.x > b || Mathf.Abs(d.y) > half) continue; float at = t + 0.022f * Mathf.Clamp((d.x - 50f) / 28f, 0f, 2f); Hit(k, at, 1.57f, 1.05f, n == 0 ? 0.06f : 0.01f, n == 0 ? 6f : 1.5f); n++; Blow(k, at, V(6f, d.y * 0.1f), 58f, 0.66f, 0.1f); }
        }
        static void Gather(float a, float b) => fx.Add((app, glow) => app.WqGather(t => m.Base(t) + V(Pose.At(0, t, 0f) * 1.35f - 2f, 16f, 29f), a, b, glow));
        /// The Ram: everyone in its way is carried along on its nose, and dropped off it at the end.
        static void Ram(float t, float far, float half)
        {
            const float dur = 0.34f; Vector3 b = m.Base(t), a = b + V(30f, 0f, 30f); fx.Add((app, glow) => app.WqRam(a, far - 30f, half, t, dur, glow)); fx.Add((app, glow) => app.WqPuff(a, t, 44f, glow)); fx.Add((app, glow) => app.WqRing(Flat(b), t, 62f, 20f, glow)); Thud(t, 0.05f, 6f); int n = 0;
            foreach (int k in Near(t)) for (float s = 0f; s <= dur * 0.7f; s += 0.002f)
            {
                Vector3 d = m.Foes[k].At(t + s) - b; float head = 30f + (far - 30f) * ArenaApp.WqOut(s / dur); if (Mathf.Abs(d.y) > half + 24f) break; if (d.x - 16f > head) continue;
                Hit(k, t + s, 0f, 1.35f, n == 0 ? 0.08f : 0.012f, n == 0 ? 9f : 2f); n++; Blow(k, t + s, V(Mathf.Max(34f, 142f + 12f * (k % 3) - d.x), d.y * 0.2f), 22f, 0.45f, 0.7f); break;
            }
        }
        static float Met(float t, float d, float far) => t + 0.004f + 0.5f * (1f - Mathf.Pow(1f - Mathf.Clamp01((d - 26f) / (far - 26f)), 1f / 3f));
        /// The Backdraft: you leap back, and everyone is dragged after you into a knot before you.
        static void Drafted(float t)
        {
            Vector3 b = m.Base(t); fx.Add((app, glow) => app.WqPuff(b + V(28f, 0f, 30f), t, 36f, glow)); var when = new float[m.Foes.Count]; foreach (int k in Near(t)) { float d = Flat(m.Foes[k].At(t) - b).magnitude; when[k] = d > 200f ? -1f : t + 0.02f + 0.0005f * d; }
            Places(t, when, 0, t + 0.4f, 18f, 0.36f, 0.5f, 1.05f, 0.06f, 7f, 3.14f);
        }

        // what each of Whirl's does
        static void Suck(float t, float dur, float r, float half, int n) { fx.Add((app, glow) => app.WqSuck(m.Base, t, dur, r, half * Mathf.Deg2Rad, n, glow)); }
        static void Pull(float t, float dur, float r, float half, float pull)
        {
            Vector3 b = m.Base(t); int n = 0; foreach (int k in Near(t).AsEnumerable().Reverse()) { Vector3 d = Flat(m.Foes[k].At(t) - b); if (d.magnitude > r || Mathf.Abs(Off(d)) > half) continue; float at = t + 0.012f * n; Hit(k, at, Mathf.Atan2(-d.y, -d.x), 0.85f, n == 0 ? 0.04f : 0.008f, n == 0 ? 4f : 1f); n++; Blow(k, at, d.normalized * -Mathf.Min(pull, Mathf.Max(0f, d.magnitude - 40f)), 10f, 0.24f, 0f); }
        }
        static void Turn(float a, float b, float r) => fx.Add((app, glow) => app.WqTurn(m.Base, a, b, r, glow));
        /// Everyone round you, struck as the turn gets to them.
        static void Round(float t, float turn, float r, float push, float up, bool ring = false)
        {
            Vector3 b = m.Base(t); int n = 0; foreach (int k in Near(t)) { Vector3 d = Flat(m.Foes[k].At(t) - b); if (d.magnitude > r) continue; float at = t + (ring ? turn * d.magnitude / r : turn * Mathf.Repeat(Off(d) + 90f, 360f) / 360f); Vector3 o = d.normalized; Hit(k, at, Mathf.Atan2(o.y, o.x) + (ring ? 0f : 1.2f), 0.95f, n == 0 ? 0.035f : 0.008f, n == 0 ? 4f : 1.2f); n++; Blow(k, at, o * push + V(-o.y, o.x) * (ring ? 0f : 12f), up, 0.26f, 0f); }
        }
        /// The Twister stands ahead of you: who is near goes round in it, off their feet, and is let down where it stood.
        static void Whirl(float a, float b, float x, float r)
        {
            Vector3 c = m.Base(a) + V(x, 0f); fx.Add((app, glow) => app.WqTwister(m.Base(a) + V(26f, 0f), c, a, b, glow)); int n = 0;
            foreach (int k in Near(a))
            {
                float at = a + 0.06f + 0.012f * n; Vector3 stand = m.Foes[k].Stand, from = Flat(m.Foes[k].At(at)), d = from - c; if (d.magnitude > r) continue;
                float r0 = d.magnitude, g0 = Mathf.Atan2(d.y, d.x), r1 = 20f + 7f * (n % 3), high = 22f + 13f * n % 46f, turns = 2.1f * MathX.Tau; if (!ways.TryGetValue(k, out var way)) ways[k] = way = new List<Vector4> { new Vector4(at - 0.001f, 0f, 0f, 0f) };
                for (float s = at; s <= b; s += 0.02f) { float u = (s - at) / (b - at), rad = Mathf.Lerp(Mathf.Lerp(r0, r1, S(u, 0f, 0.3f)), r0, S(u, 0.8f, 1f)), g = g0 + turns * (u * (0.55f + 0.45f * u)); g += (Mathf.Round(turns / MathX.Tau) * MathX.Tau - turns) * u; Vector3 p = c + Round(g) * rad - from; way.Add(new Vector4(s, p.x, p.y, high * S(u, 0f, 0.35f) * (1f - S(u, 0.78f, 1f)))); }
                way.Add(new Vector4(b + 0.012f, 0f, 0f, 0f)); for (int i = 0; i < 4; i++) { float h = at + 0.05f + 0.15f * i; m.Foes[k].Struck.Add(h); } n++; stun.Add(V(k, b, b + 0.25f));
            }
            Thud(a + 0.04f, 0.03f, 4f); Thud(b - 0.03f, 0.03f, 4f);
        }
        static void Jet(float t, float way) { Vector3 b = m.Base(t); fx.Add((app, glow) => app.WqJet(b, t, way, glow)); }
        static void Fall(float t, float r) { Vector3 b = m.Base(t); fx.Add((app, glow) => app.WqFall(b, t, r, glow)); fx.Add((app, glow) => app.WqRing(b, t, r, 34f, glow)); Thud(t, 0.1f, 11f); }
        /// Everyone within `r` pressed flat.
        static void Flat(float t, float r, float push)
        {
            Vector3 b = m.Base(t); int n = 0; foreach (int k in Near(t)) { Vector3 d = Flat(m.Foes[k].At(t) - b); if (d.magnitude > r) continue; float at = t + 0.0005f * d.magnitude; Hit(k, at, Mathf.Atan2(d.y, d.x), 1.2f, 0.006f, n++ == 0 ? 3f : 0.6f); Blow(k, at, d.normalized * push, 5f, 0.3f, 0.5f); }
        }
        /// Once round all of them at a run, the wind behind you closing on them; and back where you began.
        static void Lap(float a, float b, float x, float r)
        {
            Vector3 c = V(x, 0f); Func<float, float> g = t => S(t, a, b) * MathX.Tau; ran.Add(t => t <= a || t >= b ? Vector3.zero : V(x - x * Mathf.Cos(g(t)), r * Mathf.Sin(g(t)) * -1f)); fx.Add((app, glow) => app.WqWake(m.Base, a, b, 0.3f, glow));
            Vector3 o = m.Base(a) + c; int n = 0; foreach (int k in Near(a + 0.2f)) { float at = a + 0.24f + 0.05f * n++; Vector3 d = Flat(m.Foes[k].At(at) - o); Hit(k, at, Mathf.Atan2(-d.y, -d.x), 0.9f, 0.012f, 2f); Blow(k, at, d * -0.62f + V(-d.y, d.x).normalized * 12f, 14f, 0.34f, 0.3f); }
            fx.Add((app, glow) => app.WqTurnAt(o, a + 0.2f, b + 0.12f, 62f, glow));
            LapFrom = a; LapTo = b;
        }
        public static float LapFrom = 99f, LapTo = 99f;

        // the switches
        static void Gathered(float t, float dur, float r) { Vector3 b = m.Base(t); var when = new float[m.Foes.Count]; foreach (int k in Near(t)) { float d = Flat(m.Foes[k].At(t) - b).magnitude; when[k] = d > r ? -1f : t + 0.05f * d / r; } Places(t, when, 1, t + dur, 18f, dur, 0.3f, 0.9f, 0.05f, 6f, 3.14f); }
        static void Clap(float t, float far)
        {
            Vector3 b = m.Base(t); fx.Add((app, glow) => app.WqClap(b + V(27f, 0f, 34f), t, far, glow)); Thud(t, 0.1f, 12f); var when = new float[m.Foes.Count]; foreach (int k in Near(t)) when[k] = Met(t, Flat(m.Foes[k].At(t) - b).magnitude, far);
            Places(t, when, 0, t + 0.5f, 30f, 0.5f, 0.7f, 1.25f, 0.02f, 4f, 0f);
        }
        static void Dash(float a, float b) => fx.Add((app, glow) => app.WqWake(m.Base, a, b, 0.24f, glow));
        /// The Tailwind: who you pass is caught up behind you and set down round where you stop.
        static void Through(float a, float b)
        {
            var when = new float[m.Foes.Count]; foreach (int k in Near(a)) { float x = m.Foes[k].At(a).x; when[k] = b; for (float t = a; t < b; t += 0.002f) if (m.Base(t).x + 24f > x) { when[k] = t; break; } } Places(a, when, 1, b + 0.06f, 22f, 0.36f, 0.3f, 1f, 0.04f, 5f, 0f);
        }
        /// Small shots on their way in, swept out of the air.
        static void Shots(float t, float end = 0.34f)
        {
            int i = 0; foreach (float y in new[] { -40f, 28f, -12f, 50f, 8f }) { float to = t + end * (0.55f + 0.1f * i), from = Mathf.Max(0f, to - 0.5f); Vector3 b = m.Base(to) + V(78f + 6f * i, y * 0.7f, 30f); i++; m.Shots.Add(new LightMock.Shot_ { From = from, To = to, A = b + V(470f * (to - from), y * 0.8f), B = b }); }
        }
    }

    public partial class ArenaApp
    {
        public static float WqOut(float u) { u = 1f - Mathf.Clamp01(u); return 1f - u * u * u; }
        static float WqS(float t, float a, float b) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }
        static float WqH(int i) => Mathf.Repeat(Mathf.Sin(i * 12.9898f + 4.1f) * 43758.5453f, 1f);
        public static void WqClock(float t) { gmT = t; gmPh = t * 3f; }
        /// The stage's gold as wind: its hits and caught shots.
        public static void WqInk() { LkGold = WcMid; LkWarm = new Rgba(0.8f, 0.97f, 1f); LkWhite = WcCore; }

        /// One of the game's own moves for it (SpellClips.cs), its left and right swapped for `other`.
        public static string WqGame(string move, bool other)
        {
            string s = CmBoth(CmMoves[(CmMove)System.Enum.Parse(typeof(CmMove), move)]); if (!other) return s; var inv = System.Globalization.CultureInfo.InvariantCulture; var o = new List<string>();
            foreach (var part in s.Split('|')) { char c = part[0], to = c == 'h' ? 'l' : c == 'l' ? 'h' : c == 'R' ? 'L' : c == 'L' ? 'R' : c == 'e' ? 'E' : c == 'E' ? 'e' : c; o.Add(to + " " + string.Join(",", part.Substring(1).Split(',').Select(k => { var n = k.Trim().Split(' '); if ("hlRL".IndexOf(c) >= 0) n[2] = (-float.Parse(n[2], inv)).ToString(inv); else if ("ywsr".IndexOf(c) >= 0) n[1] = (-float.Parse(n[1], inv)).ToString(inv); else if (c == 'B') { var x = n[1]; n[1] = n[2]; n[2] = x; } return string.Join(" ", n); }).ToArray())); }
            return string.Join("|", o.ToArray());
        }

        /// The figure as the mockup has it. False: the game's own.
        bool WqPose(Player p, CmBody b, float[] v, float now)
        {
            if (LkNow == null || WindMocks.Pose == null || p.Weapon.Id != WeaponId.WindClash) return false;
            for (int k = 0; k < KtN; k++) v[k] = WindMocks.Pose.At(k, LkT, v[k]);
            if (LkT > WindMocks.LapFrom && LkT < WindMocks.LapTo) { Vector3 d = LkNow.Base(LkT + 0.01f) - LkNow.Base(LkT - 0.01f); v[KtYaw] += Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg * WqS(LkT, WindMocks.LapFrom, WindMocks.LapFrom + 0.06f) * (1f - WqS(LkT, WindMocks.LapTo - 0.06f, WindMocks.LapTo)); }
            foreach (float t in WindMocks.Thrown) if (LkT >= t && LkT < t + 0.3f) b.Gone = now;
            return true;
        }

        /// How long since `t`: most of a hit-stop holds the wind too, so it meets who it hits.
        static float WqAge(float t) => LkT < t ? -1f : LkT - t + 0.3f * (LkAge(t) - (LkT - t));
        /// How much of a ribbon round a line ahead shows at `g` round it: the far side only just.
        float WqNear(float g) { float b = (Mathf.Cos(g) * pvFwd.y + Mathf.Sin(g) * pvFwd.z); return 0.08f + 0.92f * WqS(-b, -0.35f, 0.5f); }
        /// A bank of wind standing along a circle, low and thin at its ends.
        void WqBank(V2 o, float r, float h, float half, float lean, Rgba low, Rgba high)
        {
            const int N = 34; for (int i = 0; i < N; i++) { float v0 = i / (float)N, v1 = (i + 1f) / N, k0 = Mathf.Pow(Mathf.Sin(MathX.Pi * v0), 0.6f), k1 = Mathf.Pow(Mathf.Sin(MathX.Pi * v1), 0.6f); V2 d0 = V2.FromAngle(half * (2f * v0 - 1f)), d1 = V2.FromAngle(half * (2f * v1 - 1f)); GmQuad(EfV(o + d0 * r, 1f), EfV(o + d1 * r, 1f), EfV(o + d1 * (r + h * k1 * lean), 1f + h * k1), EfV(o + d0 * (r + h * k0 * lean), 1f + h * k0), low.WithAlpha(low.A * k0), low.WithAlpha(low.A * k1), high.WithAlpha(high.A * k1), high.WithAlpha(high.A * k0)); }
        }

        void WqIn(Vector3 px, out Vector3 at) { at = LkAt(px); EfBegin(new V2(at.x, at.y), at.z); }
        static Func<float, Vector3> WqTo(Func<float, Vector3> px) => v => LkAt(px(v));
        void WqDust(Vector3 px, float r, float age, int seed, int n, float a) { V2 c = Lk2(LkAt(px)); for (int i = 0; i < n; i++) { float an = i * MathX.Tau / n + WqH(seed + i), v = Mathf.Clamp01(age / (0.4f + 0.25f * WqH(seed + i * 3))); if (v < 1f) EfPuff(c + V2.FromAngle(an) * (r * (0.35f + 0.7f * WqOut(v))), 3f + 12f * v, 5f + 10f * v, new Rgba(0.66f, 0.76f, 0.78f).WithAlpha(a * (1f - v))); } }

        /// Air leaving the hands.
        public void WqPuff(Vector3 px, float t, float r, bool glow)
        {
            float a = WqAge(t); if (a < 0f || a > 0.22f) return; float u = a / 0.22f; Vector3 at; WqIn(px, out at); V2 c = Lk2(at);
            if (glow) EfPuff(c, at.z, r * (0.5f + 0.7f * u), WcMid.WithAlpha(0.5f * (1f - u)));
            else { Vector3 o = at; for (int i = 0; i < 2; i++) { float rr = r * (0.35f + (0.65f + 0.35f * i) * WqOut(u)); int k = i; GmStreak(v => { float g = v * MathX.Tau * 0.98f + k * 2f; return o + new Vector3(4f * k, Mathf.Cos(g) * rr, Mathf.Sin(g) * rr); }, 24, (4f - i) * (1f - u), 0.5f, v => WcCore.WithAlpha(0.9f * (1f - u))); } }
            EfEnd();
        }

        /// A ball of packed air, its wind wound back round it.
        public void WqBall(Vector3 from, Vector3 dir, float far, float size, float t, float dur, bool glow)
        {
            float age = WqAge(t); if (age < 0f || age > dur + 0.14f) return; float u = Mathf.Clamp01(age / dur), d = far * WqOut(u), al = 1f - Mathf.Clamp01((age - dur * 0.72f) / (dur * 0.28f + 0.14f)), tail = Mathf.Min(d, 74f * (1f - 0.5f * u)); Vector3 head = from + dir * d, side = new Vector3(-dir.y, dir.x, 0f), at; WqIn(head, out at);
            if (glow) { EfPuff(Lk2(at), at.z, size * 2f, WcMid.WithAlpha(0.55f * al)); EfEnd(); return; }
            EfPuff(Lk2(at), at.z, size * 1.15f, WcMid.WithAlpha(0.4f * al)); EfPuff(Lk2(at), at.z, size * 0.6f, WcCore.WithAlpha(0.85f * al));
            for (int i = 0; i < 4; i++) { float off = i * MathX.Tau / 4f + age * 30f; int k = i; GmStreak(WqTo(v => { float q = size * (0.3f + 0.85f * Mathf.Sin(MathX.Pi * Mathf.Clamp01(0.1f + 0.62f * v))), g = off - (1f - v) * 4.2f; return head - dir * (tail * (1f - v) - size * 0.5f * v) + side * (Mathf.Cos(g) * q) + new Vector3(0f, 0f, Mathf.Sin(g) * q); }), 18, 5f, 0.8f, v => WcMid.Mix(WcCore, v * v).WithAlpha(0.95f * al * WqNear(off - (1f - v) * 4.2f))); }
            for (int s = 0; s < 2; s++) { float rr = size * (1.15f + 0.4f * s); int k = s; GmStreak(WqTo(v => { float g = (v - 0.5f) * 2.5f; return head + dir * (Mathf.Cos(g) * rr - k * 9f) + side * (Mathf.Sin(g) * rr * 1.1f); }), 12, 4f - s * 1.4f, 0.5f, v => WcCore.WithAlpha((0.95f - 0.35f * k) * al)); }
            EfEnd();
        }

        /// A blade of wind flying out flat (`tilt`: one end up, the other down), drawn on from one end to the other.
        public void WqBlade(Vector3 c, float t, float dur, float r0, float r1, float half, float way, float z, float tilt, float thick, bool glow)
        {
            float age = WqAge(t); if (age < 0f || age > dur) return; float u = age / dur, r = r0 + (r1 - r0) * WqOut(u), sweep = WqOut(u / 0.34f), al = u < 0.55f ? 1f : 1f - (u - 0.55f) / 0.45f; Vector3 at; WqIn(c + new Vector3(r * 0.6f, 0f, z), out at);
            Func<float, float, float, Vector3> on = (v, back, lift) => { float g = way * half * (1f - 2f * v * sweep), q = Mathf.Max(4f, r - back); return c + new Vector3(Mathf.Cos(g) * q, Mathf.Sin(g) * q, Mathf.Max(3f, z + lift + tilt * Mathf.Sin(g) * q)); };
            if (glow) { for (int i = 0; i < 6; i++) { Vector3 q = LkAt(on((i + 0.5f) / 6f, 2f, 0f)); EfPuff(Lk2(q), q.z, 17f, WcMid.WithAlpha(0.28f * al)); } EfEnd(); return; }
            const int N = 22; for (int i = 0; i < N; i++) { float v0 = i / (float)N, v1 = (i + 1f) / N, w0 = Mathf.Sin(MathX.Pi * v0), w1 = Mathf.Sin(MathX.Pi * v1), deep = 34f * (0.5f + 0.5f * (1f - u)); GmQuad(LkAt(on(v0, 0f, 0f)), LkAt(on(v1, 0f, 0f)), LkAt(on(v1, deep * w1, 2f)), LkAt(on(v0, deep * w0, 2f)), WcMid.WithAlpha(0.6f * al * w0), WcMid.WithAlpha(0.6f * al * w1), WcDeep.WithAlpha(0f), WcDeep.WithAlpha(0f)); }
            GmWind(WqTo(v => on(v, 0f, 0f)), 26, thick, 0.55f, WcMid, al); for (int i = 1; i <= 4; i++) { int k = i; GmStreak(WqTo(v => on(0.06f * k + v * (1f - 0.14f * k), 7f * k + 3f, (k % 2 == 0 ? 4f : -4f))), 20, 3f - 0.4f * k, 0.6f, v => (k % 2 == 0 ? WcCore : WcMid).WithAlpha((0.8f - 0.14f * k) * al)); }
            for (int i = 0; i < 9; i++) { float v = WqH(i + 7), len = 16f + 20f * WqH(i + 31); if (v > sweep) continue; Vector3 p = on(v, 0f, 4f * (WqH(i) - 0.5f)), o = (p - c); o.z = 0f; o = o.normalized; EfStick(LkAt(p - o * len * 0.3f), LkAt(p + o * len * u), 0.3f, 1.8f * al, WcCore.WithAlpha(0f), WcCore.WithAlpha(0.7f * al)); }
            EfEnd();
        }

        /// A spout of air out of the floor.
        public void WqGeyser(Vector3 px, float t, float r, float h, bool glow)
        {
            float age = WqAge(t); if (age < 0f || age > 0.56f) return; float u = age / 0.56f, up = WqOut(age / 0.16f), foot = WqS(u, 0.35f, 1f), al = 1f - WqS(u, 0.45f, 1f); int seed = (int)(t * 977f + px.x); Vector3 at; WqIn(px, out at);
            if (glow) { EfPuff(Lk2(at), 10f, r * 1.1f, WcMid.WithAlpha(0.34f * al)); EfPuff(Lk2(at), h * 0.5f * up, r * 0.9f, WcMid.WithAlpha(0.22f * al)); EfEnd(); return; }
            if (u < 0.5f) { EfWave(Lk2(at), r * (0.5f + 0.9f * WqOut(u * 2f)), 12f * (1f - u * 2f) + 1f, WcCore.WithAlpha(0.7f * (1f - u * 2f)), 24); }
            GmTwister(Lk2(at), h * up * (1f + 0.25f * foot), r * (0.62f + 0.5f * foot) * (0.5f + 0.5f * up), seed % 7, al, 0.8f);
            for (int i = 0; i < 5; i++) { float g = i * 2.4f + seed, q = r * 0.5f * WqH(seed + i * 9), rise = Mathf.Repeat(age * 3.4f + WqH(seed + i * 4), 1f); EfStick(LkAt(px + new Vector3(Mathf.Cos(g) * q, Mathf.Sin(g) * q, h * rise)), LkAt(px + new Vector3(Mathf.Cos(g) * q * 1.3f, Mathf.Sin(g) * q * 1.3f, h * rise + 34f)), 0.4f, 3f, WcMid.WithAlpha(0f), WcCore.WithAlpha(0.8f * al * Mathf.Sin(MathX.Pi * rise))); }
            WqDust(px, r * 1.3f, age, seed, 7, 0.34f); EfEnd();
        }

        /// The air wound up between the hands.
        public void WqGather(Func<float, Vector3> hand, float a, float b, bool glow)
        {
            if (LkT < a || LkT > b) return; float u = (LkT - a) / (b - a), size = 4f + 15f * u; Vector3 c = hand(LkT), at; WqIn(c, out at); if (glow) { EfPuff(Lk2(at), at.z, size * 2f, WcMid.WithAlpha(0.3f + 0.4f * u)); EfEnd(); return; }
            EfPuff(Lk2(at), at.z, size * 0.8f, WcCore.WithAlpha(0.75f));
            for (int i = 0; i < 9; i++) { float ph = Mathf.Repeat(LkT * 4.2f + i / 9f, 1f), g = i * 2.4f + LkT * 16f, tilt = WqH(i) * 2f - 1f; GmWind(WqTo(v => { float q = Mathf.Max(0f, ph - 0.35f * (1f - v)), rr = Mathf.Lerp(size + 46f, size * 0.7f, WqOut(q)), h = g + q * 4f; return c + new Vector3(Mathf.Cos(h) * rr, Mathf.Sin(h) * rr, Mathf.Max(-24f, Mathf.Sin(h + i) * rr * 0.5f * tilt)); }), 12, 3f, 0.75f, WcMid, Mathf.Sin(ph * MathX.Pi) * Mathf.Min(1f, u * 4f)); }
            EfEnd();
        }

        /// The Ram: a blunt head of packed wind as wide as a door, its stream still coming off your palms.
        public void WqRam(Vector3 from, float far, float half, float t, float dur, bool glow)
        {
            float age = WqAge(t); if (age < 0f || age > dur + 0.3f) return; float u = Mathf.Clamp01(age / dur), d = far * WqOut(u), al = 1f - WqS(age, dur * 0.66f, dur + 0.24f), root = d * WqS(age, 0.08f, dur + 0.05f) * 0.9f, grow = 0.5f + 0.5f * WqOut(age / 0.14f), w = half * grow; Vector3 head = from + new Vector3(d, 0f, 0f), at; WqIn(head, out at); float tall = 30f * grow;
            if (glow) { EfPuff(Lk2(at), at.z, w * 1.25f, WcMid.WithAlpha(0.42f * al)); EfPuff(Lk2(LkAt(head - new Vector3(50f, 0f, 0f))), at.z, w * 0.8f, WcMid.WithAlpha(0.22f * al)); EfEnd(); return; }
            Func<float, float, float, Vector3> skin = (x, g, k) => { float nose = Mathf.Clamp01((d + 20f - x) / 46f), body = Mathf.Sqrt(Mathf.Clamp01(1f - (1f - nose) * (1f - nose))), thin = 0.3f + 0.7f * WqS(x, root - 30f, d); return from + new Vector3(x, Mathf.Cos(g) * w * body * thin * k, Mathf.Max(3f - from.z, Mathf.Sin(g) * tall * body * thin * k)); };
            const int S = 18, L = 6; for (int l = 0; l < L; l++) for (int s = 0; s < S; s++) { float x0 = d + 20f - 78f * Mathf.Pow(l / (float)L, 1.5f), x1 = d + 20f - 78f * Mathf.Pow((l + 1f) / L, 1.5f), a0 = s * MathX.Tau / S, a1 = (s + 1) * MathX.Tau / S, near = WqNear((a0 + a1) * 0.5f), c0 = (0.62f - 0.62f * l / L) * al * near, c1 = (0.62f - 0.62f * (l + 1f) / L) * al * near; GmQuad(LkAt(skin(x0, a0, 1f)), LkAt(skin(x0, a1, 1f)), LkAt(skin(x1, a1, 1f)), LkAt(skin(x1, a0, 1f)), WcCore.WithAlpha(c0), WcCore.WithAlpha(c0), WcMid.WithAlpha(c1), WcMid.WithAlpha(c1)); }
            for (int i = 0; i < 9; i++) { float g = i * MathX.Tau / 9f + age * 10f; int q = i; GmStreak(WqTo(v => skin(Mathf.Lerp(Mathf.Max(0f, root - 20f), d + 17f, v), g + v * 1.5f, 1f)), 24, q % 3 == 0 ? 9f : 5.5f, 0.84f, v => (q % 2 == 0 ? WcMid : WcDeep.Mix(WcMid, 0.6f)).Mix(WcCore, v * v * 0.8f).WithAlpha(0.9f * al * WqNear(g + v * 1.5f))); }
            for (int i = 0; i < 3; i++) { float x = d + 14f - 13f * i; int k = i; GmStreak(v => LkAt(skin(x, v * MathX.Tau + 1.5f, 1.04f + 0.08f * k)), 30, 6f - 1.3f * i, 0.5f, v => WcCore.WithAlpha((0.95f - 0.25f * k) * al * WqNear(v * MathX.Tau + 1.5f))); }
            for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 2; i++) { int q = s; float o = 8f + 12f * i; GmStreak(WqTo(v => new Vector3(from.x + d + 16f - 110f * (1f - v), q * (w + o + 26f * (1f - v)), 5f + 9f * (1f - v))), 12, 3.4f - i, 0.8f, v => WcCore.WithAlpha((0.7f - 0.25f * i) * al)); }
            for (int i = 0; i < 9; i++) { float x = d * (0.15f + 0.1f * i), v = age - dur * (1f - Mathf.Pow(1f - 0.15f - 0.1f * i, 0.33f)); if (v > 0f && v < 0.5f) EfPuff(Lk2(LkAt(from + new Vector3(x, (i % 2 == 0 ? 1f : -1f) * (w * 0.6f + 50f * v), 0f))), 4f + 20f * v, 6f + 18f * v, new Rgba(0.66f, 0.76f, 0.78f).WithAlpha(0.34f * (1f - v / 0.5f))); }
            EfEnd();
        }

        /// A ring of wind standing on the floor, running out.
        public void WqRing(Vector3 px, float t, float r, float h, bool glow)
        {
            float age = WqAge(t); if (age < 0f || age > 0.5f) return; float u = age / 0.5f, al = (1f - u) * (1f - u * 0.4f), rr = r * (0.16f + 0.84f * WqOut(u * 1.15f)); Vector3 at; WqIn(px, out at); V2 c = Lk2(at); int seed = (int)(t * 631f);
            if (glow) { EfWave(c, rr, h * 0.8f, WcMid.WithAlpha(0.34f * al)); EfEnd(); return; }
            EfWave(c, rr, h * (1f - 0.5f * u), WcMid.WithAlpha(0.75f * al), 48, 0f, MathX.Tau, 0.55f); EfWave(c, rr * 0.93f, h * 0.5f * (1f - u), WcCore.WithAlpha(0.85f * al), 48, 0f, MathX.Tau, 0.4f);
            for (int i = 0; i < 9; i++) { float g = i * MathX.Tau / 9f + age * 3f, z = 4f + h * 0.7f * WqH(seed + i); GmWind(WqTo(v => px + new Vector3(Mathf.Cos(g + v * 0.9f) * rr * (0.9f + 0.1f * v), Mathf.Sin(g + v * 0.9f) * rr * (0.9f + 0.1f * v), z)), 12, 4f, 0.7f, i % 2 == 0 ? WcMid : WcCore, al); }
            WqDust(px, r * 0.95f, age, seed, 14, 0.4f); EfEnd();
        }

        /// Wind drawn in to you from all across the front (half its width in rad).
        public void WqSuck(Func<float, Vector3> body, float t, float dur, float r, float half, int n, bool glow)
        {
            float age = WqAge(t) + 0.08f; if (age < 0f || LkT < t - 0.08f || age > dur + 0.26f) return; if (LkT < t) age = LkT - t + 0.08f; Vector3 c = body(LkT), at; WqIn(c + new Vector3(20f, 0f, 24f), out at); if (glow) { EfPuff(Lk2(at), 26f, 34f, WcMid.WithAlpha(0.4f * Mathf.Sin(MathX.Pi * Mathf.Clamp01(age / (dur + 0.26f))))); EfEnd(); return; }
            for (int i = 0; i < n; i++)
            {
                float g = (half > 3f ? MathX.Pi * 2f * (i + 0.5f) / n : half * (((i * 0.618f) % 1f) * 2f - 1f)), late = 0.13f * WqH(i + 3), q = (age - late) / (dur + 0.05f); if (q <= 0f || q > 1.2f) continue; float r0 = r * (0.55f + 0.45f * WqH(i + 9)), z = 5f + 34f * WqH(i + 21), bend = half > 3f ? 1.5f : 0.55f * (i % 2 == 0 ? 1f : -1f), al = Mathf.Sin(MathX.Pi * Mathf.Clamp01(q / 1.2f));
                GmWind(WqTo(v => { float s = Mathf.Clamp01(q * 1.05f - 0.34f * (1f - v)); s = s * s * (1.6f - 0.6f * s); float rr = Mathf.Lerp(r0, 16f, s), h = g + bend * s; return c + new Vector3(Mathf.Cos(h) * rr, Mathf.Sin(h) * rr, Mathf.Lerp(z, 28f, s)); }), 16, i % 3 == 0 ? 6f : 3.4f, 0.82f, i % 3 == 0 ? WcMid : i % 3 == 1 ? WcDeep.Mix(WcMid, 0.5f) : WcCore, al);
            }
            for (int k = 0; k < 2; k++) { float q = Mathf.Clamp01((age - 0.07f * k) / (dur + 0.06f)), rr = Mathf.Lerp(r * 0.95f, 24f, q * q), al = Mathf.Sin(MathX.Pi * q); if (half > 3f) EfWave(Lk2(LkAt(c)), rr, 15f, WcCore.WithAlpha(0.45f * al), 40, -half, half * 2f, -0.5f); else WqBank(Lk2(LkAt(c)), rr, 15f, half, -0.5f, WcCore.WithAlpha(0.45f * al), WcCore.WithAlpha(0f)); }
            EfEnd();
        }

        /// Ribbons of wind going round you.
        public void WqTurn(Func<float, Vector3> body, float a, float b, float r, bool glow) { if (LkT < a || LkT > b + 0.14f) return; WqTurnAt(body(LkT), a, b, r, glow); }
        public void WqTurnAt(Vector3 c, float a, float b, float r, bool glow)
        {
            if (LkT < a || LkT > b + 0.14f) return; float age = LkT - a, al = WqS(age, 0f, 0.08f) * (1f - WqS(LkT, b - 0.06f, b + 0.14f)), R = r * (0.35f + 0.65f * WqOut(age / 0.2f)) * (1f + 0.25f * WqS(LkT, b - 0.05f, b + 0.14f)); Vector3 at; WqIn(c, out at); V2 o = Lk2(at);
            if (glow) { EfWave(o, R, 18f, WcMid.WithAlpha(0.3f * al)); EfEnd(); return; }
            EfWave(o, R, 20f, WcMid.WithAlpha(0.5f * al), 44, 0f, MathX.Tau, 0.5f);
            for (int i = 0; i < 15; i++) { int band = i % 3; float rr = R * (0.52f + 0.24f * band + 0.04f * WqH(i)), z = 6f + 15f * band + 9f * WqH(i + 40), g = i * 1.9f + age * (15f - 2.4f * band), len = 1.2f + 0.9f * WqH(i + 11), tilt = 0.1f * (WqH(i + 3) - 0.5f); GmWind(WqTo(v => { float h = g - len * (1f - v); return c + new Vector3(Mathf.Cos(h) * rr, Mathf.Sin(h) * rr, Mathf.Max(3f, z + tilt * rr * Mathf.Cos(h))); }), 16, band == 2 ? 6f : 3.6f, 0.78f, band == 1 ? WcDeep.Mix(WcMid, 0.55f) : band == 2 ? WcMid : WcCore, al * (0.95f - 0.15f * band)); }
            WqDust(c, R, Mathf.Repeat(age, 0.5f), 17 + (int)(age / 0.5f), 7, 0.24f * al); EfEnd();
        }

        /// The Twister: thrown down ahead, it stands and turns.
        public void WqTwister(Vector3 from, Vector3 to, float a, float b, bool glow)
        {
            if (LkT < a || LkT > b + 0.16f) return; float age = LkT - a, go = WqOut(age / 0.14f), up = WqOut((age - 0.02f) / 0.24f), al = 1f - WqS(LkT, b - 0.08f, b + 0.16f); Vector3 c = Vector3.Lerp(from, to, go), at; WqIn(c, out at);
            if (glow) { EfPuff(Lk2(at), 30f, 40f, WcMid.WithAlpha(0.32f * al)); EfPuff(Lk2(at), 70f, 44f, WcMid.WithAlpha(0.22f * al)); EfEnd(); return; }
            float wide = 46f * up * (1f + 0.7f * (1f - al)), tall = 104f * up; GmTwister(Lk2(at), tall, wide, 1, al, 0.55f); EfWave(Lk2(at), 74f * up, 10f, WcCore.WithAlpha(0.4f * al), 40, 0f, MathX.Tau, 0.5f);
            for (int i = 0; i < 7; i++) { float g = i * 0.9f + age * 13f, rr = (40f + 34f * WqH(i)) * up, z = 5f + 20f * WqH(i + 5); GmWind(WqTo(v => { float h = g - 1.5f * (1f - v), q = rr * (1f + 0.25f * (1f - v)); return c + new Vector3(Mathf.Cos(h) * q, Mathf.Sin(h) * q, z); }), 14, 3.6f, 0.8f, i % 2 == 0 ? WcMid : WcCore, 0.85f * al); }
            EfEnd();
        }

        /// Lifted off the floor by it (`way` 1: thrown forward).
        public void WqJet(Vector3 px, float t, float way, bool glow)
        {
            float age = WqAge(t); if (age < 0f || age > 0.42f) return; float u = age / 0.42f, al = 1f - u; Vector3 at; WqIn(px, out at); if (glow) { EfPuff(Lk2(at), 8f, 34f * (0.5f + u), WcMid.WithAlpha(0.45f * al)); EfEnd(); return; }
            EfWave(Lk2(at), 48f * WqOut(u), 14f * al + 1f, WcCore.WithAlpha(0.8f * al)); for (int i = 0; i < 7; i++) { float g = i * MathX.Tau / 7f + age * 12f; GmWind(WqTo(v => { float f = WqOut(u * 1.3f) * (0.3f + 0.7f * v), h = g + f * 3f; return px + new Vector3(Mathf.Cos(h) * 20f - way * 30f * (1f - f), Mathf.Sin(h) * 20f, 2f + 52f * f * (1f - 0.5f * way)); }), 12, 4f, 0.5f, WcMid, al); }
            WqDust(px, 52f, age, (int)(t * 91f), 9, 0.4f); EfEnd();
        }

        /// The sky's own weight of air coming down round you, and off over the floor.
        public void WqFall(Vector3 px, float t, float r, bool glow)
        {
            if (LkT < t - 0.16f) return; float age = LkT < t ? LkT - t : WqAge(t); if (age > 0.45f) return; Vector3 at; WqIn(px, out at); float u = (age + 0.16f) / 0.16f;
            if (glow) { if (age >= 0f) EfPuff(Lk2(at), 8f, r * 0.55f, WcMid.WithAlpha(0.5f * (1f - age / 0.45f))); EfEnd(); return; }
            for (int i = 0; i < 26; i++)
            {
                float g = i * 2.4f, rr = r * 0.82f * Mathf.Sqrt((i + 0.5f) / 26f), late = 0.3f * WqH(i), h0 = 210f; Vector3 f = px + new Vector3(Mathf.Cos(g) * rr, Mathf.Sin(g) * rr, 0f);
                if (age < 0.06f) { float q = Mathf.Clamp01((u - late) / 0.75f); if (q <= 0f) continue; float z = h0 * (1f - q * q); EfStick(LkAt(f + new Vector3(0f, 0f, z + 2f)), LkAt(f + new Vector3(0f, 0f, z + 30f + 62f * q)), i % 3 == 0 ? 5f : 3f, 0.3f, (i % 2 == 0 ? WcCore : WcMid).WithAlpha(0.9f * (age < 0f ? 1f : 1f - age / 0.06f)), WcMid.WithAlpha(0f)); }
                if (age >= 0f) { float q = age / 0.45f, al = 1f - q, d = rr + 60f * WqOut(q); GmStreak(WqTo(v => { float h = g + 0.9f * v + q * 0.6f, x = Mathf.Lerp(rr * 0.7f, d, v); return px + new Vector3(Mathf.Cos(h) * x, Mathf.Sin(h) * x, 3f + 16f * v * v * q); }), 9, 4.2f, 0.75f, v => WcCore.Mix(WcMid, 1f - v).WithAlpha(0.85f * al)); }
            }
            if (age >= 0f) { EfWave(Lk2(at), r * 0.6f * WqOut(age / 0.2f), 26f * (1f - age / 0.45f), WcCore.WithAlpha(0.6f * (1f - age / 0.45f)), 48, 0f, MathX.Tau, 0.8f); }
            EfEnd();
        }

        /// The wind left behind you as you run.
        public void WqWake(Func<float, Vector3> body, float a, float b, float life, bool glow)
        {
            if (LkT < a || LkT > b + life) return; float to = Mathf.Min(LkT, b), from = Mathf.Max(a, LkT - life), al = 1f - WqS(LkT, b, b + life); if (to - from < 0.004f) return; Vector3 c = body(LkT), at; WqIn(c, out at); if (glow) { EfPuff(Lk2(at), 26f, 30f, WcMid.WithAlpha(0.35f * al)); EfEnd(); return; }
            for (int i = 0; i < 9; i++) { float y = (i - 4f) * 5f, z = 8f + 9f * ((i * 4) % 5), cut = 0.5f * WqH(i), w = i % 2 == 0 ? 5f : 3f; GmWind(WqTo(v => { float s = Mathf.Lerp(Mathf.Lerp(from, to, cut), to, v); Vector3 p = body(s), d = body(s + 0.008f) - body(s - 0.008f); d.z = 0f; d = d.sqrMagnitude < 1e-4f ? Vector3.right : d.normalized; float o = y * (1f + 0.9f * (1f - v)) + 3f * Mathf.Sin(v * 9f + i); return p + new Vector3(-d.y * o, d.x * o, z); }), 22, w, 0.85f, i % 3 == 0 ? WcCore : WcMid, al); }
            EfEnd();
        }

        /// A wall of wind shoved out flat across the front.
        public void WqWall(Vector3 c, float t, float far, float half, bool glow)
        {
            float age = WqAge(t); if (age < 0f || age > 0.5f) return; float u = age / 0.5f, r = 26f + (far - 26f) * WqOut(u), al = 1f - WqS(u, 0.45f, 1f), h = 58f * WqOut(u / 0.3f) * (1f - 0.35f * u); Vector3 at; WqIn(c + new Vector3(r * 0.7f, 0f, 20f), out at); V2 o = Lk2(LkAt(c));
            if (glow) { WqBank(o, r, h * 0.8f, half, 0.35f, WcMid.WithAlpha(0.34f * al), WcMid.WithAlpha(0f)); EfEnd(); return; }
            for (int i = 2; i >= 0; i--) { Rgba k = i == 0 ? WcCore : i == 1 ? WcMid : WcDeep; WqBank(o, Mathf.Max(6f, r - 15f * i), h * (1f - 0.22f * i), half * (1f - 0.05f * i), 0.35f, k.WithAlpha((0.6f - 0.14f * i) * al), k.WithAlpha(0f)); }
            for (int i = 0; i < 9; i++) { float z = 4f + h * i / 9f, back = 11f * WqH(i + 2), s = i % 2 == 0 ? 1f : -1f, rr = r + z * 0.35f - back; GmWind(WqTo(v => { float g = s * half * (v * 1.9f - 0.95f) * (0.75f + 0.25f * WqH(i)); return c + new Vector3(Mathf.Cos(g) * rr, Mathf.Sin(g) * rr, 2f + z * Mathf.Sin(MathX.Pi * (0.08f + 0.84f * v))); }), 22, i % 3 == 0 ? 6f : 3.4f, 0.65f, i % 2 == 0 ? WcMid : WcCore, al); }
            for (int i = 0; i < 12; i++) { float g = half * 0.95f * (i / 11f * 2f - 1f), q = Mathf.Max(20f, r - 70f - 30f * WqH(i)); EfStick(LkAt(c + new Vector3(Mathf.Cos(g) * q, Mathf.Sin(g) * q, 8f + 30f * WqH(i + 9))), LkAt(c + new Vector3(Mathf.Cos(g) * (r - 12f), Mathf.Sin(g) * (r - 12f), 8f + 30f * WqH(i + 9))), 0.3f, 2.4f, WcMid.WithAlpha(0f), WcCore.WithAlpha(0.6f * al)); }
            for (int i = 0; i < 9; i++) { float g = half * 0.9f * (i / 8f * 2f - 1f), v = Mathf.Clamp01(age / 0.5f); EfPuff(Lk2(LkAt(c + new Vector3(Mathf.Cos(g) * r * 0.86f, Mathf.Sin(g) * r * 0.86f, 0f))), 4f + 12f * v, 7f + 13f * v, new Rgba(0.66f, 0.76f, 0.78f).WithAlpha(0.3f * (1f - v))); }
            EfEnd();
        }

        /// The Thunderclap: a flat crack of air, a ball of it bursting, a wall out to either side of the hands.
        public void WqClap(Vector3 px, float t, float far, bool glow)
        {
            float age = WqAge(t); if (age < 0f) return; Vector3 foot = new Vector3(px.x - 27f, px.y, 0f); WqWall(foot, t, far, 1.45f, glow); if (age > 0.4f) return; float u = age / 0.4f, al = 1f - u; Vector3 at; WqIn(px, out at);
            if (glow) { EfPuff(Lk2(at), at.z, 24f + 46f * WqOut(u), WcCore.WithAlpha(0.5f * al * al)); EfEnd(); return; }
            if (age < 0.07f) { EfPuff(Lk2(at), at.z, 22f, WcCore.WithAlpha(1f - age / 0.07f)); }
            for (int i = 0; i < 16; i++) { float g = i * MathX.Tau / 16f + 0.2f * WqH(i), l = (i % 2 == 0 ? 92f : 60f) * WqOut(u * 1.4f), s = l * (0.25f + 0.7f * u); Vector3 d = new Vector3(0.35f * Mathf.Cos(g * 2f) + 0.25f, Mathf.Cos(g), Mathf.Sin(g) * 0.75f); EfStick(LkAt(px + d * s), LkAt(px + d * l), 5f * al, 0.3f, WcCore.WithAlpha(0.95f * al), WcMid.WithAlpha(0f)); }
            for (int i = 0; i < 2; i++) { float rr = (40f + 40f * i) * WqOut(u) + 4f; GmStreak(v => { float g = v * MathX.Tau; Vector3 q = px + new Vector3(12f * u, Mathf.Cos(g) * rr, Mathf.Sin(g) * rr * 0.8f); q.z = Mathf.Max(2f, q.z); return LkAt(q); }, 36, 6f * al, 0.5f, v => WcCore.WithAlpha(0.95f * al)); }
            EfEnd();
        }
    }
}
