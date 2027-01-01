using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// CENCLIP=<id>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d; cenmock.sh runs it, 3 players): the Censer's rework (one chain, and an Alt that heals and hurts) acted out by the real figure, censer, allies and enemies in the
// real arena (CenMocks below): a move (CenMocks.Moves) by itself, or a list of them in CenMocks.Shows played into each other. `game` is the Censer as it's built, played by the game itself: the chain, then Lifeline to an ally, then one with nobody there.
// A mockup: nothing else is played by the game's rules; Docs/CenserRework.md says what each move is. It borrows the Lightbringer mockup's stage (ShotLightMock.cs: LightMock, the hits, the
// allies' bars) and the Halberd's dust and cracks (ShotHalMock.cs). cenmock.sh compiles copies of a few of the game's files that ask this one first, so the game has nothing of it.
static partial class Shot {
  static bool CenClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("CENCLIP"); if (env == null) return false;
    var inv = System.Globalization.CultureInfo.InvariantCulture; Func<string, string, string> var_ = (k, no) => Environment.GetEnvironmentVariable(k) ?? no;
    var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1; NetPeer.PeerTimeout = 1e9;  // (drawing is slower than real time: the quiet allies would be dropped)
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    var g = host.Game; g.Bot = false; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    bool game_ = q[0] == "game";  var m = CenMocks.Of(game_ ? "sweep" : q[0]); V2 home = new V2(600f, 520f);
    foreach (var pl in g.Players.Values) pl.Stats = new Stats();
    me.Kit = Kit.Knight; me.Role = Role.Healer; me.Def = Defs.Get(Role.Healer); me.Weapon = Defs.WeaponOf(WeaponId.Censer); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f; me.Combo = 0; me.Embers = 0;
    foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    var allies = g.Players.Values.Where(p => p != me).OrderBy(p => p.Id).Take(2).ToList();
    foreach (var a in allies) { a.Kit = Kit.Soldier; a.Role = Role.Healer; a.Def = Defs.Get(a.Role); a.Weapon = Defs.Weapon(a.Role, a.Kit, 0); a.MaxHp = a.Hp = 200f; a.Aim = 0f; foreach (var sl in a.Slots) sl.Id = AbilityId.None; }
    var foes = new List<Enemy>(); Func<EnemyType, V2, Enemy> put = (type, at) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; return e; };
    foreach (var f in m.Foes) foes.Add(put(f.Type, home + LightMocks.XY(f.At(0f))));
    var far = put(EnemyType.Brute, new V2(1500f, 80f));
    float zoom = float.Parse(var_("LKZOOM", CenMocks.Zoom.ToString(inv)), inv);
    int from = q.Length > 2 ? int.Parse(q[2]) : game_ ? 0 : Mathf.RoundToInt(m.Real(CenMocks.From) * 60f), len = q.Length > 3 ? int.Parse(q[3]) : game_ ? 372 : Mathf.RoundToInt(m.Real(CenMocks.To) * 60f), n = 0;
    var steps = new List<string>(); var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(1275f, 5f, 0f); set("aimLine", false);
    var rattle = typeof(ArenaApp).GetMethod("Rattle", f2); float was = -1f; var stood = new V2[2]; var lines = (System.Collections.IList)typeof(Game).GetField("lifelines", inst).GetValue(g); Func<object, string, object> of = (o, k) => o.GetType().GetField(k).GetValue(o);
    ArenaApp.LkHome = home; ArenaApp.LkNow = game_ ? null : m; if (game_) { ArenaApp.LkLifts.Clear(); ArenaApp.LkBarsOf.Add(new KeyValuePair<V2, float>(new V2(-9000f, -9000f), 1f)); }  // (the healer's own rings left out, as in the mockup's clips)
    for (int i = -30; i < len; i++) {
      float real = Mathf.Max(0f, i / 60f), t = m.Script(real); ArenaApp.LkT = t; ArenaApp.LkReal = real; int at_ = i;
      g.State = MatchState.Fighting; me.Hp = me.MaxHp; me.InvulnT = 9f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Bullets.Clear();
      foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
      if (game_) {
        // Fire held for the chain; Alt at an ally in the crowd; Alt again with nobody there. The crowd walks back in between.
        bool fire = at_ >= 14 && at_ < 150, alt = at_ >= 184 && at_ < 187 || at_ >= 286 && at_ < 289; if (at_ == 183 || at_ == 285) { me.CenserCd = 0f; typeof(Game).GetField("censerLocalCd", inst).SetValue(g, 0f); me.Embers = 3; }
        HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(190f, 0f), Fire = fire, WeaponAction = alt };
        foreach (var e in foes) { e.FireT = 99f; e.Hp = e.MaxHp; }
        if (at_ >= 156 && at_ < 184 || at_ >= 262 && at_ < 285) { for (int k = 0; k < foes.Count; k++) foes[k].Pos += (home + LightMocks.XY(m.Foes[k].Stand) - foes[k].Pos) * 0.18f; me.Pos += (home - me.Pos) * 0.1f; }
        for (int k = 0; k < allies.Count; k++) { var a = allies[k]; if (i == -30) { stood[k] = home + LightMocks.XY(m.Allies[k].Stand); a.Hp = a.MaxHp * m.Allies[k].Hp; } a.Pos = stood[k]; if (k == 0 && at_ >= 156 && at_ < 184) a.Pos += (home + new V2(170f, 2f) - a.Pos) * 0.18f; stood[k] = a.Pos; a.FireCd = 9f; a.Disp = a.Pos; }
        foreach (var r in lines) if ((int)of(r, "Ally") == allies[0].Id && (int)of(r, "Stage") >= 2 && (float)of(r, "T") < 0.8f) stood[0] = allies[0].Pos = (V2)of(r, "At");  // (their own game would carry them; it isn't running here)
        Step(host); me.Disp = me.Pos; foreach (var e in foes) e.Disp = e.Pos; foreach (var a in allies) { a.Aim = 0f; a.Flash = 0f; a.Pos = a.Disp = stood[allies.IndexOf(a)]; }
      } else {
        me.FireCd = 1f; g.Effects.Clear(); g.Zones.Clear(); HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(240f, 0f) };
        me.Pos = me.Disp = home + LightMocks.XY(m.Base(t)); foreach (var e in foes) e.Pos = e.Disp = new V2(1500f, 860f);  // (out of its way while the game plays its frame)
        for (int k = 0; k < allies.Count; k++) { var a = allies[k]; var w = m.Allies[k]; a.Pos = a.Disp = home + LightMocks.XY(w.At(t)); a.FireCd = 9f; a.InvulnT = 0f; }
        if (i > 0) { foreach (var v in m.Hits) if (m.Real(v.T) > was && m.Real(v.T) <= real && v.Shake > 0f) rattle.Invoke(app, new object[] { v.Shake, 0.22f }); was = real; }
        Step(host); me.Pos = me.Disp = home + LightMocks.XY(m.Base(t)); g.Bullets.Clear();
        for (int k = 0; k < allies.Count; k++) { var a = allies[k]; var w = m.Allies[k]; a.Aim = 0f; a.Flash = 0f; a.Hp = a.MaxHp * w.Health(t); a.Pos = a.Disp = home + LightMocks.XY(w.At(t)); }
        for (int k = 0; k < foes.Count; k++) {
          var e = foes[k]; var f = m.Foes[k]; var at = f.At(t); e.Pos = e.Disp = home + LightMocks.XY(at); e.Hp = e.MaxHp; e.FireT = 99f; e.FrozenT = e.FrostChillT = e.IceT = e.SlowT = 0f; e.StunT = CenMocks.Stunned(k, t) ? 0.2f : 0f; e.Flash = 0f;
          ArenaApp.LkLifts[e.Id] = at.z; e.AirFrom = 0f; e.AirMax = 0.6f; e.AirT = at.z > 3f ? 0.3f : 0f;
          foreach (float b in f.Struck) if (t >= b && real - m.Real(b) < 0.09f) e.Flash = 0.1f;
        }
        g.Effects.Clear(); g.Zones.Clear();
      }
      me.InvulnT = 0f; me.Flash = 0f; me.Aim = 0f; far.Pos = far.Disp = new V2(1500f, 80f); far.FireT = 99f;
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      V2 look = CenMocks.Look + LightMocks.XY(game_ ? Vector3.zero : m.Base(t)) * CenMocks.Follow; var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); set("camZoom", zoom); set("camFocus", home + look - new V2(lean.X, -lean.Y)); set("trauma", 0f);
      if (i >= from && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(var_("LKLABEL", "0") == "1" ? t.ToString("0.00") : game_ ? (i < 170 ? "FIRE" : i < 272 ? "ALT  Lifeline" : "ALT  Lifeline, nobody there") : CenMocks.Say(t)); }
      else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    public static class CenMocks
    {
        /// A move. Body: the figure's keys from its own start (KnightMoves.cs's letters; `l` is the left hand itself: ahead, right, up over the hands' height). Head: where the censer is:
        /// <time> <degrees off the aim, right is +> <px from the knight> <px off the floor>. The way the haft points and the wake follow from the head. Free: the head is off its chain.
        sealed class Move { public string Name, Body, Head; public float Len; public bool Free; public Action<float> Do = t => { }; }
        struct Pin { public float From, To, In, Out; public Func<float, Vector3> At; }

        // The guard: upright, the chain short, the other hand raised in blessing.
        const string Guard = "h 13 11 34|l 15 -9 13|g 0|y 0|c 1.5|n 2|w 8|s 0|u 0|p 0|r 0|R -5 8 0|L 7 -6 0", GuardHead = "62 34 14";
        static readonly Vector2[] Stage = { new Vector2(66f, -42f), new Vector2(88f, 2f), new Vector2(62f, 44f), new Vector2(112f, -36f), new Vector2(110f, 40f), new Vector2(54f, 2f) };

        static readonly Dictionary<string, Move> Moves = new Dictionary<string, Move> {
            // ---- The chain: every step hurts and heals. First the ones on a short chain, in smoke ----
            { "sweep", new Move { Name = "Sweep", Len = 0.42f, Do = t => { Step(t + 0.1f, 0.14f, 5f); Cut(t + 0.11f, t + 0.3f, 104f, 9f, 3f); Mend(t + 0.2f, 140f, 0.05f); Smoke(t + 0.3f, () => Flat(Head(t + 0.3f)), 40f, 1.1f); },
                Head = ".1 128 52 46,.16 66 84 30,.2 4 90 25,.25 -72 88 23,.33 -112 62 28,.42 -118 50 22",
                Body = "h .1 2 17 35,.16 16 11 31,.2 20 2 28,.25 14 -9 26,.42 8 -11 28|l .1 8 -12 4,.2 -4 -15 -2,.42 -2 -14 2|y .1 44,.17 6,.25 -40,.42 -46|w .1 34,.25 -28,.42 -28|c .1 0,.17 5,.25 8,.42 5|n .1 -6,.18 16,.25 20,.42 10|s .1 8,.25 -9,.42 -4|R .1 -6 9 4,.19 13 8 0|L .1 9 -7 0,.19 -8 -8 0" } },
            { "return", new Move { Name = "Return Sweep", Len = 0.42f, Do = t => { Step(t + 0.1f, 0.14f, 5f); Cut(t + 0.11f, t + 0.3f, 104f, 9f, 3f); Mend(t + 0.2f, 140f, 0.05f); Smoke(t + 0.3f, () => Flat(Head(t + 0.3f)), 40f, 1.1f); },
                Head = ".1 -128 54 20,.16 -66 84 22,.2 -4 90 26,.25 72 88 34,.33 114 62 44,.42 122 50 34",
                Body = "h .1 4 -13 27,.16 16 -4 28,.2 20 5 31,.25 15 13 35,.42 5 17 36|l .1 2 -13 2,.2 10 -13 4,.42 15 -9 8|y .1 -52,.17 -6,.25 40,.42 46|w .1 -34,.25 30,.42 28|c .1 9,.17 6,.25 1,.42 3|n .1 20,.25 2,.42 2|s .1 -8,.25 9,.42 5|R .1 12 8 0,.22 -8 9 0|L .1 -7 -8 4,.19 14 -7 0" } },
            { "rise", new Move { Name = "Rising Swing", Len = 0.52f, Do = t => { Step(t + 0.13f, 0.1f, 8f); Fan(t + 0.2f, 112f, 62f, 12f, 48f, 0.8f, 0.05f, 5f); Mend(t + 0.22f, 140f, 0.06f); SmokeLine(t + 0.2f, 40f, 118f); },
                Head = ".1 168 58 22,.15 92 44 13,.2 8 84 16,.25 2 90 44,.31 -6 66 84,.4 -40 34 98,.52 -110 32 96",
                Body = "h .1 -9 15 27,.15 4 15 20,.2 17 8 22,.25 20 4 36,.31 13 3 50,.4 6 3 56,.52 3 2 56|l .1 14 -8 6,.2 2 -14 -2,.31 12 -8 12,.52 12 -8 14|y .1 50,.15 36,.2 4,.28 -18,.52 -10|w .1 30,.2 2,.31 -16,.52 -6|c .1 9,.18 12,.28 -1,.4 -2,.52 1|n .1 18,.19 24,.3 -14,.52 -6|p .17 3,.3 -8,.52 0|u .17 0,.28 5,.4 0|R .1 -10 9 0,.2 10 9 3,.28 12 9 0|L .1 9 -7 0,.24 -7 -7 0" } },
            { "bened", new Move { Name = "Benediction", Len = 1.0f, Do = t => { Cut(t + 0.34f, t + 0.62f, 136f, 30f, 12f, 0.5f, true); Mend(t + 0.62f, 170f, 0.16f, true); Toll(t + 0.62f, 170f, 2); Smoke(t + 0.6f, () => Flat(m.Base(t + 0.6f)), 78f, 1.5f); },
                Head = ".08 -170 46 84,.2 -310 60 88,.34 -500 74 76,.44 -640 112 44,.54 -770 120 24,.62 -850 112 18,.74 -930 66 16,.86 -996 44 15,1 -1018 34 14",
                Body = "h .1 2 2 57,.3 3 2 57,.4 12 4 44,.5 18 3 31,.62 16 4 26,.8 14 9 28,1 13 11 34|l .1 8 -8 16,.34 12 -9 10,.62 14 -13 14,.8 15 -11 15,1 15 -9 13|y .1 10,.34 -20,.44 -160,.54 -300,.64 -378,.8 -364,1 -360|w .1 12,.34 24,.6 -14,1 8|u .22 0,.34 9,.44 7,.54 0|c .1 4,.2 8,.34 -2,.5 2,.64 14,.8 12,1 1.5|n .1 -6,.34 -10,.62 22,.8 16,1 2"
                     + "|R .1 -4 8 0,.34 2 6 6,.5 6 8 5,.6 12 9 0,.82 12 9 0,1 -5 8 0|L .1 6 -7 0,.34 -2 -6 8,.5 -6 -6 5,.6 -13 -7 0,.82 -13 -7 0,1 7 -6 0" } },
            { "toll", new Move { Name = "Toll", Len = 0.66f, Do = t => { Ring(t + 0.24f, 0f, 112f, 18f, 7f, 1.0f, 0.08f, 7f); Toll(t + 0.24f, 118f, 2); Toll(t + 0.44f, 140f, 1); Mend(t + 0.24f, 140f, 0.07f); Mend(t + 0.44f, 140f, 0.05f); Smoke(t + 0.26f, () => Flat(Head(t + 0.25f)), 54f, 1.1f); },
                Head = ".1 20 40 74,.17 4 34 88,.24 0 36 13,.33 0 36 30,.43 0 36 13,.5 0 36 18,.66 40 36 20",
                Body = "h .1 9 7 54,.17 9 4 59,.24 15 3 37,.33 13 3 44,.43 15 3 36,.5 15 4 38,.66 14 9 36|g .05 0,.14 1,.5 1,.6 0|y .1 14,.2 0|w .1 12,.2 0|c .1 2,.17 -2,.25 12,.33 7,.43 11,.66 2|n .1 -6,.17 -14,.25 20,.33 10,.43 17,.66 3|u .1 0,.17 5,.24 0|R .17 -6 8 0,.25 8 10 0,.5 8 10 0,.66 -5 8 0|L .17 7 -6 0,.25 -6 -9 0,.5 -6 -9 0,.66 7 -6 0" } },
            { "wreath", new Move { Name = "Wreath", Len = 0.86f, Do = t => { Step(t + 0.16f, 0.5f, 20f); Shots(t + 0.06f); Cut(t + 0.16f, t + 0.4f, 100f, 6f, 2f); Cut(t + 0.42f, t + 0.66f, 104f, 10f, 4f); Mend(t + 0.3f, 140f, 0.05f); Mend(t + 0.58f, 140f, 0.05f); Crown(t + 0.16f, t + 0.78f); },
                Head = ".12 80 52 60,.26 -100 78 62,.4 -350 82 60,.54 -600 84 58,.66 -800 80 56,.76 -940 56 44,.86 -1016 38 22",
                Body = "h .12 6 8 54,.24 5 2 58,.66 5 2 58,.76 10 6 48,.86 13 10 36|l .12 15 -8 8,.66 17 -7 10|y .12 20,.3 -14,.44 14,.58 -12,.72 10,.86 0|w .12 14,.3 -8,.44 10,.58 -8,.86 8|c .12 5,.3 2,.5 3,.7 2|n .12 6,.5 4|R .16 -5 8 0,.3 8 8 4,.36 11 8 0,.5 0 8 0,.66 -5 8 0|L .16 7 -6 0,.36 -3 -7 0,.5 10 -7 4,.56 13 -7 0,.8 7 -6 0" } },

            // ---- The chain let out and the coals alight: what it crosses burns ----
            { "lash", new Move { Name = "Fire Lash", Len = 0.46f, Do = t => { Lit(t, t + 0.46f); Step(t + 0.11f, 0.08f, 8f); Mend(t + 0.2f, 140f, 0.05f); Line(t + 0.17f, 236f, 24f, 14f, 4f, 0.2f, 0.05f, 5f); Flames(t + 0.17f, 0.95f, 9, i => m.Base(t + 0.17f) + V(70f + i * 20f, i % 2 == 0 ? 5f : -5f), 0.006f); },
                Head = ".08 172 66 38,.12 84 62 40,.15 14 120 34,.18 0 232 22,.23 0 236 18,.32 14 120 14,.39 96 66 14,.46 146 62 13",
                Body = "h .08 -12 14 36,.13 8 12 36,.18 25 4 31,.23 25 4 30,.34 8 12 24,.46 -4 16 27|l .08 20 -6 6,.18 -8 -14 -4,.3 -2 -15 -2,.46 17 -9 1|y .08 52,.13 20,.18 -26,.24 -26,.46 14|w .08 34,.18 -24,.24 -22,.46 20|c .08 7,.18 12,.24 11,.46 7|n .08 2,.18 32,.24 30,.46 14|R .08 -13 10 0,.18 -18 9 0,.3 -18 9 0,.46 -11 10 0|L .08 12 -8 3,.16 20 -7 0,.3 19 -7 0,.46 12 -8 0" } },
            { "cross", new Move { Name = "Crossing Lash", Len = 0.5f, Do = t => { Lit(t, t + 0.5f); Mend(t + 0.24f, 140f, 0.06f); Cut(t + 0.1f, t + 0.32f, 212f, 12f, 6f); Flames(t + 0.15f, 0.9f, 15, i => { float g = (64f - 9.6f * i) * Mathf.Deg2Rad; return m.Base(t + 0.2f) + V(Mathf.Cos(g) * 182f, Mathf.Sin(g) * 182f); }, 0.008f); },
                Head = ".08 158 88 26,.14 96 156 24,.19 30 186 20,.24 -36 190 17,.29 -92 176 15,.37 -142 110 14,.5 -166 68 13",
                Body = "h .08 -11 15 32,.14 6 18 30,.19 20 11 27,.24 21 -5 25,.3 8 -14 24,.5 -6 -13 25|l .08 18 -8 4,.2 -4 -15 0,.5 6 -13 2|y .08 60,.16 30,.24 -30,.3 -58,.5 -58|w .08 36,.24 -28,.5 -34|c .08 9,.19 11,.3 13,.5 9|n .08 10,.2 26,.3 26,.5 18|s .08 8,.28 -10,.5 -4|R .08 -12 10 0,.18 2 13 5,.26 15 10 0,.5 13 10 0|L .08 12 -8 0,.26 -12 -10 0,.5 -11 -9 0" } },
            { "gather", new Move { Name = "Gather", Len = 0.62f, Do = t => { Lit(t, t + 0.62f); Mend(t + 0.36f, 140f, 0.05f); Gather(t + 0.15f, t + 0.3f, t + 0.34f); },
                Head = ".08 -128 90 26,.15 -44 206 24,.22 -6 226 20,.3 38 204 17,.37 20 130 15,.46 10 70 16,.54 70 58 15,.62 146 62 13",
                Body = "h .08 -4 -16 31,.15 14 -11 31,.22 22 2 28,.3 21 10 26,.38 0 12 27,.48 -12 13 30,.62 -4 16 27|g .28 0,.35 1,.5 1,.58 0|l .08 12 -10 4,.2 0 -14 0,.32 14 2 4,.5 4 8 4,.62 17 -9 1|y .08 -60,.16 -24,.3 30,.4 36,.5 44,.62 14|w .08 -34,.3 24,.48 34,.62 20|c .08 8,.22 9,.32 12,.44 15,.62 7|n .08 16,.22 28,.31 30,.42 -12,.5 -14,.62 14|p .33 0,.44 -8,.58 0|R .08 12 10 0,.2 -2 12 4,.28 -14 11 0,.62 -11 10 0|L .08 -10 -9 0,.18 4 -11 4,.26 15 -8 0,.62 12 -8 0" } },
            { "star", new Move { Name = "Falling Star", Len = 1.1f, Do = t => { Lit(t, t + 1.1f); Tithe(t + 0.56f, 0.06f); Blaze(t + 0.48f, 98f, 96f, 40f, 46f, 0.9f, 0.1f, 11f); },
                Head = ".1 92 72 34,.2 -90 66 76,.3 -290 64 112,.38 -372 72 150,.44 -364 96 112,.48 -360 98 13,.76 -360 98 13,.88 -310 84 14,1.1 -214 62 13",
                Body = "h .1 0 15 40,.2 2 4 57,.38 -3 3 59,.44 14 3 50,.48 24 3 26,.76 23 4 26,.9 8 13 26,1.1 -4 16 27|g .12 0,.24 1,.76 1,.88 0|y .1 46,.2 0,.38 16,.48 -6,.76 -4,1.1 14|w .1 30,.3 0,.38 12,.48 0,.76 0,1.1 20|u .22 0,.38 30,.43 24,.48 0|p .22 0,.38 -14,.48 12,.62 5,.8 0|c .1 9,.22 13,.34 -3,.48 17,.76 14,1.1 7|n .1 10,.22 16,.38 -26,.48 50,.76 42,.92 16,1.1 14"
                     + "|R .22 -9 10 0,.36 6 8 9,.48 17 9 0,.76 17 9 0,.94 2 10 4,1.1 -11 10 0|L .22 8 -8 0,.36 -8 -7 7,.48 -14 -9 0,.76 -14 -9 0,.96 4 -8 3,1.1 12 -8 0" } },
            { "wheel", new Move { Name = "Wheel of Fire", Len = 1.0f, Do = t => { Lit(t, t + 1.0f); Mend(t + 0.5f, 170f, 0.14f, true); Cut(t + 0.12f, t + 0.38f, 140f, 4f, 3f); Cut(t + 0.4f, t + 0.68f, 212f, 30f, 16f, 0.6f, true); Flames(t + 0.42f, 0.8f, 26, i => { float g = -i * MathX.Tau / 26f; return m.Base(t + 0.5f) + V(Mathf.Cos(g) * 180f, Mathf.Sin(g) * 180f); }, 0.01f); },
                Head = ".1 110 96 26,.24 -80 124 28,.38 -260 130 26,.5 -430 184 22,.62 -610 190 18,.72 -740 160 16,.84 -850 96 14,1 -934 62 13",
                Body = "h .1 0 17 34,.24 18 4 34,.6 20 4 28,.74 12 12 26,1 -4 16 27|l .1 14 -10 4,.24 -8 -15 2,.66 -10 -15 0,1 17 -9 1|y .1 50,.24 -90,.38 -262,.5 -430,.62 -610,.72 -700,.86 -722,1 -706|w .1 30,.3 -12,.64 -14,.84 20,1 20|c .1 9,.26 4,.5 6,.68 15,.84 12,1 7|n .1 8,.3 14,.6 20,.7 28,1 14|u .16 0,.3 7,.5 6,.62 0|R .1 -11 10 0,.3 -4 11 6,.5 -2 12 6,.66 13 12 0,.84 10 12 0,1 -11 10 0|L .1 11 -8 0,.3 6 -8 5,.5 6 -8 5,.66 -10 -10 0,1 12 -8 0" } },
            { "scatter", new Move { Name = "Coal Scatter", Len = 0.66f, Do = t => { Lit(t, t + 0.66f); Coals(t + 0.21f); Mend(t + 0.42f, 140f, 0.05f); },
                Head = ".09 168 62 44,.14 96 48 66,.18 24 62 78,.215 2 96 58,.26 0 84 50,.34 6 66 26,.48 90 58 14,.66 146 62 13",
                Body = "h .09 -12 14 40,.14 -2 12 54,.18 10 8 56,.215 23 4 42,.28 20 4 38,.4 10 11 28,.66 -4 16 27|l .09 18 -8 6,.2 -8 -13 -4,.66 17 -9 1|y .09 44,.15 26,.215 -18,.3 -14,.66 14|w .09 30,.215 -18,.3 -14,.66 20|c .09 6,.15 1,.22 12,.34 10,.66 7|n .09 -6,.15 -16,.22 32,.32 26,.66 14|u .1 0,.16 5,.21 0|R .09 -12 10 0,.16 2 9 6,.22 16 8 0,.44 14 8 0,.66 -11 10 0|L .09 12 -8 0,.22 -12 -9 0,.44 -10 -9 0,.66 12 -8 0" } },

            // ---- Alts: each one hurts and heals ----
            { "offering", new Move { Name = "Burnt Offering", Len = 1.75f, Do = t => { Heat(t + 0.46f, 1f); Draw(t + 0.1f, t + 0.46f); Scorch(t + 0.47f, () => m.Base(t + 0.47f), 138f); Around(t + 0.47f, 138f, 26f, 18f, 0.2f); Burn(t + 0.5f, 0.8f);
                    Heat(t + 1.14f, 0f); Tithe(t + 1.14f, 0.09f); Ring(t + 1.13f, 0f, 150f, 14f, 6f, 0.5f, 0.08f, 8f); Roll(t + 1.13f, 156f, 2.0f); Toll(t + 1.13f, 156f, 2); },
                Head = ".1 30 46 62,.2 -130 54 86,.32 -370 56 92,.42 -600 54 92,.48 -740 96 64,.58 -900 132 34,.7 -1060 124 30,.84 -1230 78 62,.95 -1400 54 92,1.05 -1446 42 104,1.13 -1440 34 13,1.42 -1440 34 13,1.56 -1410 36 24,1.75 -1378 34 14",
                Body = "h .1 8 8 52,.2 4 2 58,.42 4 2 59,.5 14 6 46,.6 18 6 36,.72 12 10 38,.84 5 5 54,.95 2 4 59,1.05 2 4 60,1.13 15 3 26,1.42 15 3 26,1.6 14 8 36,1.75 13 11 34|l .1 12 -9 14,.3 10 -9 20,.44 6 -10 16,.5 2 -18 4,.66 4 -16 0,.84 8 -10 12,1.45 10 -10 2,1.75 15 -9 13|g .8 0,.92 1,1.4 1,1.52 0"
                     + "|y .1 12,.3 -10,.44 0,.54 -50,.7 -20,.9 8,1.05 0|w .1 14,.3 -8,.5 -14,.8 10,1.05 0,1.42 0,1.75 8|c .1 4,.3 -1,.42 -2,.5 9,.74 8,.9 4,1.02 -2,1.13 18,1.42 16,1.6 4,1.75 1.5|n .1 2,.3 -8,.43 -16,.5 14,.8 2,1.03 -18,1.13 34,1.42 28,1.6 4,1.75 2|u .3 0,.42 9,.49 0,.92 0,1.04 13,1.13 0"
                     + "|R .1 -5 8 0,.42 -3 7 0,.5 -11 11 0,.94 -8 9 0,1.04 -2 8 6,1.13 -12 10 0,1.44 -12 10 0,1.65 -5 8 0|L .1 7 -6 0,.42 4 -6 3,.5 12 -9 0,.94 8 -8 0,1.04 4 -8 6,1.13 12 -9 0,1.44 12 -9 0,1.65 7 -6 0" } },
            { "answer", new Move { Name = "Answer the Call", Len = 1.2f, Do = t => {
                    Vector3 ally = m.Allies[0].Stand, at = ally + V(-14f, 10f); Pins.Add(new Pin { From = t + 0.27f, To = t + 0.62f, In = 0.085f, Out = 0.16f, At = x => at + V(0f, 0f, 13f) }); Heat(t + 0.24f, 1f); Heat(t + 0.6f, 0f); Step(t + 0.37f, 0.22f, ally.x - 40f);
                    BlazeAt(t + 0.27f, ally, 92f, 34f, 24f, 0.5f, 0.06f, 8f); MendAt(t + 0.3f, ally, 60f, 0.25f, true); Burn(t + 0.3f, 0.9f); Roll(t + 0.6f, 104f, 1.7f, () => ally); MendAt(t + 0.62f, ally, 104f, 0.35f, true); Quake(t + 0.6f, 0.05f, 7f); },
                Head = ".09 158 48 52,.14 84 44 74,.185 10 66 62,.27 0 176 13,.6 0 34 13,.74 30 40 20,1.2 62 34 14",
                Body = "h .09 -11 13 42,.14 -3 11 54,.2 16 7 48,.27 25 4 38,.37 24 4 36,.45 18 5 30,.6 18 8 26,.8 14 10 32,1.2 13 11 34|g .28 0,.36 1,.54 1,.62 0|l .09 16 -8 8,.2 2 -13 0,.34 20 0 6,.6 8 -13 6,1.2 15 -9 13|y .09 50,.15 30,.22 -26,.36 -20,.5 10,.62 0|w .09 34,.22 -22,.4 0,1.2 8|c .09 4,.22 9,.35 13,.44 4,.6 17,.8 11,1.2 1.5|n .09 -12,.22 36,.36 30,.46 40,.6 26,1.2 2|u .36 0,.47 20,.59 0|p .38 0,.47 14,.6 -4,.75 0"
                     + "|R .09 -11 9 0,.2 5 8 5,.27 18 8 0,.38 18 8 0,.48 -14 8 6,.6 -12 10 0,1 -5 8 0|L .09 10 -7 0,.27 -12 -8 0,.38 -12 -8 0,.48 12 -6 9,.6 12 -9 0,1 7 -6 0" } },
            { "lifeline", new Move { Name = "Lifeline", Len = 1.25f, Do = t => { Lifeline(t + 0.26f, t + 0.4f, t + 0.72f); },
                Head = ".09 158 48 52,.14 84 44 74,.185 10 66 62,.26 -2 196 30,.72 -50 60 30,.86 -20 50 30,1.25 62 34 14",
                Body = "h .09 -11 13 42,.14 -3 11 54,.2 16 7 48,.26 25 4 38,.38 25 4 36,.5 2 9 36,.66 -12 12 38,.9 8 11 34,1.25 13 11 34|g .28 0,.36 1,.66 1,.8 0|l .09 16 -8 8,.2 2 -13 0,.34 20 0 6,.8 16 -13 12,1.25 15 -9 13|y .09 50,.15 30,.22 -26,.38 -20,.5 24,.68 40,.9 0|w .09 34,.22 -22,.4 -14,.6 34,.9 8|c .09 4,.22 9,.38 11,.52 15,.7 12,1 2|n .09 -12,.22 34,.38 30,.52 -16,.68 -18,.9 6,1.25 2|p .4 0,.55 -8,.75 0|R .09 -11 9 0,.2 5 8 5,.26 18 8 0,.38 18 8 0,.48 -2 10 5,.56 -13 11 0,1 -5 8 0|L .09 10 -7 0,.26 -10 -8 0,.38 -10 -8 0,.52 13 -8 0,1 7 -6 0" } },
            { "halo", new Move { Name = "Halo", Len = 2.6f, Free = true, Do = t => { Step(t + 0.6f, 1.3f, 46f); for (int i = 0; i < 4; i++) { float a = t + 0.24f + 0.5f * i; Cut(a, a + 0.49f, 112f, i == 3 ? 26f : 8f, i == 3 ? 12f : 3f, i == 3 ? 0.5f : 0f); Mend(a + 0.3f, 130f, 0.06f); } Orbit(t + 0.2f, t + 2.3f, 84f); },
                Head = ".1 120 50 52,.2 40 78 40,.7 -320 86 30,1.2 -680 86 30,1.7 -1040 86 30,2.2 -1400 88 30,2.38 -1480 56 44,2.6 -1378 34 14",
                Body = "h .1 4 14 46,.2 14 4 56,.32 8 4 58,2.2 9 4 57,2.4 15 9 44,2.6 13 11 34|l .1 10 -10 8,.2 10 -14 14,.5 12 -13 18,2.2 12 -13 18,2.6 15 -9 13|y .1 30,.22 -14,.4 0|w .1 24,.22 -14,.4 4|c .1 6,.22 -1,.4 1,2.6 1.5|n .1 8,.22 -8,.4 2|u .12 0,.22 6,.32 0|R .6 -5 8 0,.8 8 8 4,.95 12 8 0,1.3 -4 8 0,1.45 8 8 4,1.6 11 8 0,1.95 -5 8 0|L .6 7 -6 0,.95 -4 -7 0,1.12 8 -7 4,1.26 12 -7 0,1.6 -3 -7 0,1.78 6 -7 4,1.95 7 -6 0" } },
            { "great", new Move { Name = "The Great Censer", Len = 2.5f, Do = t => { Great(t + 0.34f); },
                Head = ".14 60 34 30,.3 40 32 44,.44 30 34 16,2.1 40 34 15,2.5 62 34 14",
                Body = "h .14 9 7 54,.3 9 5 60,.44 14 5 38,1.05 14 5 40,1.25 11 4 50,1.45 14 5 38,2.1 14 7 36,2.5 13 11 34|g .05 0,.16 1,1.9 1,2.1 0|y .2 0|w .2 0,2.2 8|c .14 2,.3 -2,.46 14,1.05 11,1.25 4,1.45 13,2.1 8,2.5 1.5|n .14 -6,.3 -16,.46 24,1.05 18,1.25 -4,1.45 20,2.1 10,2.5 2|u .18 0,.3 6,.43 0|R .3 -6 8 0,.45 8 10 0,2 8 10 0,2.4 -5 8 0|L .3 7 -6 0,.45 -7 -9 0,2 -7 -9 0,2.4 7 -6 0" } },
        };

        /// The lists, played into each other.
        static readonly Dictionary<string, string> Shows = new Dictionary<string, string> {
            { "chain", "sweep return rise bened" }, { "a-offering", "offering" }, { "a-answer", "answer" }, { "a-lifeline", "lifeline" }, { "a-halo", "halo" }, { "a-great", "great" },
        };
        /// The chain builder's clips: a move cut out of the list it belongs in (so the chain as it is plays without a seam), or, for one that isn't in it, out of the moves before it.
        static readonly Dictionary<string, string> Cuts = new Dictionary<string, string> {
            { "c-sweep", "chain:0" }, { "c-return", "chain:1" }, { "c-rise", "chain:2" }, { "c-bened", "chain:3" }, { "c-toll", "sweep return toll:2" }, { "c-wreath", "sweep return wreath:2" }, { "c-lash", "sweep return lash:2" },
            { "c-cross", "sweep return cross:2" }, { "c-gather", "sweep return gather:2" }, { "c-wheel", "sweep return wheel:2" }, { "c-scatter", "sweep return scatter:2" }, { "c-star", "sweep return star:2" },
        };
        public static float From, To, Zoom = 3.1f, Follow;  // the part of the list a clip shows (s); the camera
        public static V2 Look = new V2(84f, -14f);
        public const float U = 14f / 18f * 1.04f;  // (a Healer's figure: px a unit)

        struct Move4 { public float T, Dur; public Vector3 Go; }
        static LightMock m; static List<Vector3> home, ends;  // where each enemy walks back to, and where it will be once every blow has run out
        static readonly Dictionary<int, int> walks = new Dictionary<int, int>(); static readonly List<Vector3> stun = new List<Vector3>(); static readonly List<Pin> Pins = new List<Pin>();
        static readonly List<KeyValuePair<float, string>> said = new List<KeyValuePair<float, string>>(); static readonly List<Move4> moved = new List<Move4>(); static readonly List<Vector2> heats = new List<Vector2>(), free = new List<Vector2>();
        static readonly List<Action<ArenaApp, bool>> fx = new List<Action<ArenaApp, bool>>(); static ArenaApp.KtClip body, head;
        static Vector3 V(float x, float y, float z = 0f) => new Vector3(x, y, z);
        static Vector3 Flat(Vector3 v) => new Vector3(v.x, v.y, 0f);
        static float S(float t, float a, float b) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }
        public static bool Stunned(int k, float t) { foreach (var s in stun) if ((int)s.x == k && t >= s.y && t < s.z) return true; return false; }
        public static string Say(float t) { string s = ""; foreach (var k in said) if (t >= k.Key) s = k.Value; return s; }
        /// How much of a fire it is (0 smoke, 1 coals), and whether the head is off its chain.
        public static float Hot(float t) { float v = heats[0].y; foreach (var h in heats) v = Mathf.Lerp(v, h.y, Mathf.Clamp01((t - h.x) / 0.07f)); return v; }
        public static bool Loose(float t) { foreach (var f in free) if (t >= f.x && t < f.y) return true; return false; }

        /// Where the head is, from where the knight began.
        public static Vector3 Head(float t)
        {
            float a = head.At(3, t, 0f) * Mathf.Deg2Rad, r = head.At(5, t, 0f); Vector3 p = m.Base(t) + V(Mathf.Cos(a) * r, Mathf.Sin(a) * r, head.At(4, t, 0f));
            foreach (var n in Pins) { float k = S(t, n.From - n.In, n.From) * (1f - S(t, n.To, n.To + n.Out)); if (k > 0f) p = Vector3.Lerp(p, n.At(t), k); }
            p.z = Mathf.Max(12.5f, p.z); return p;
        }

        public static LightMock Of(string id)
        {
            int only = -1; if (Cuts.TryGetValue(id, out var cut)) { id = cut.Split(':')[0]; only = int.Parse(cut.Split(':')[1]); }
            bool listed = Shows.TryGetValue(id, out var line), show = listed && only < 0; var ids = (listed ? line : id).Split(' '); 
            m = new LightMock { Glow = t => 0f }; walks.Clear(); fx.Clear(); moved.Clear(); said.Clear(); stun.Clear(); Pins.Clear(); free.Clear(); heats.Clear(); heats.Add(new Vector2(-9f, 0f)); Zoom = 3.1f; Look = new V2(80f, -20f);
            foreach (var p in Stage) m.Foes.Add(new LightMock.Foe { Stand = V(p.x, p.y) });
            m.Allies.Add(new LightMock.Ally { Stand = V(-34f, -70f), Hp = 0.3f }); m.Allies.Add(new LightMock.Ally { Stand = V(-44f, 62f), Hp = 0.42f });
            if (ids.Contains("lifeline")) { m.Allies[0].Hp = 0.15f; m.Allies[0].Stand = V(170f, 2f); }
            if (ids.Contains("answer")) { m.Allies[0].Hp = 0.15f; m.Allies[0].Stand = V(184f, 2f); var ring = new[] { V(150f, -42f), V(148f, 40f), V(204f, -46f), V(212f, 40f), V(228f, -4f), V(112f, 6f) }; for (int i = 0; i < 6; i++) m.Foes[i].Stand = ring[i]; }
            if (id == "a-halo") { Zoom = 3.7f; Look = new V2(54f, -18f); } if (id == "a-lifeline") { Zoom = 3.4f; Look = new V2(68f, -20f); }
            if (id == "a-great" || id == "great") { Zoom = 2.5f; Look = new V2(70f, -54f); }
            home = m.Foes.Select(f => f.Stand).ToList(); ends = home.ToList();
            // the body and the head: each move's keys laid after the last one's, from where that one had got to
            float lead = show ? 0.35f : 0f, at = lead; var starts = new List<float>(); var keys = new Dictionary<char, List<float[]>>(); var ball = new Dictionary<char, List<float[]>>();
            foreach (var g in Parse(Guard, true)) keys[g.Key] = new List<float[]> { g.Value[0], Copy(g.Value[0], lead) };
            foreach (var g in Ball(GuardHead, true)) ball[g.Key] = new List<float[]> { g.Value[0], Copy(g.Value[0], lead) };
            for (int i = 0; i < ids.Length; i++)
            {
                var mv = Moves[ids[i]]; starts.Add(at); Lay(keys, Parse(mv.Body, false), at, Parse(Guard, true)); Lay(ball, Ball(mv.Head, false), at, null); if (mv.Free) free.Add(new Vector2(at + 0.2f, at + 2.34f)); at += mv.Len;
                if (show) said.Add(new KeyValuePair<float, string>(starts[i], (id[1] == '-' ? "ALT  " : (i + 1) + "  ") + mv.Name));
            }
            float back = show ? 0.3f : 0.14f, tail = show ? 0.45f : 0f; var rest = Parse(Guard, true); foreach (var g in rest) g.Value[0] = Copy(g.Value[0], back); Lay(keys, rest, at, rest);
            var calm = Ball(GuardHead, true); foreach (var g in calm) g.Value[0] = Copy(g.Value[0], back); Lay(ball, calm, at, null); m.Len = at + back + tail;
            From = only < 0 ? 0f : starts[only]; To = only < 0 ? m.Len : only + 1 < ids.Length ? starts[only + 1] : m.Len;
            foreach (var k in keys.Values.Concat(ball.Values)) k.Add(Copy(k[k.Count - 1], m.Len + 9f));  // (past its last key the game would take it back to its own guard)
            head = new ArenaApp.KtClip(Text(ball));
            m.Base = t => { Vector3 p = Vector3.zero; foreach (var s in moved) p += s.Go * S(t, s.T, s.T + s.Dur); return p; };
            fx.Add((app, glow) => app.CqHead(glow));
            body = new ArenaApp.KtClip(Text(keys)); for (int i = 0; i < ids.Length; i++) Moves[ids[i]].Do(starts[i]);
            // what follows from the head: the way the haft points, and when its wake shows; the left hand turns with the body (B)
            var b = new List<float[]>(); var e = new List<float[]>(); float was = 0f;
            for (float t = 0f; t <= m.Len + 0.02f; t += 1f / 90f)
            {
                float yaw = body.At(9, t, 0f) * Mathf.Deg2Rad; Vector3 d = Head(t + 0.012f) - m.Base(t), h = V(body.At(0, t, 0f), body.At(1, t, 0f), body.At(2, t, 0f) + body.At(12, t, 0f)) * U; d = V(d.x * Mathf.Cos(yaw) + d.y * Mathf.Sin(yaw), d.y * Mathf.Cos(yaw) - d.x * Mathf.Sin(yaw), d.z + 10f) - h;
                float round = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, up = Mathf.Clamp(Mathf.Atan2(d.z, Mathf.Sqrt(d.x * d.x + d.y * d.y)) * Mathf.Rad2Deg, -62f, 74f); if (Loose(t)) { round = 20f; up = 55f; }
                round -= 360f * Mathf.Round((round - was) / 360f); was = round; b.Add(new[] { t, round, up }); float v = (Head(t) - Head(t - 0.01f) - m.Base(t) + m.Base(t - 0.01f)).magnitude / 0.01f; e.Add(new[] { t, Mathf.Clamp01((v - 750f) / 600f) });
            }
            keys['b'] = b; keys['e'] = e; keys['B'] = keys['y'].Select(k => new[] { k[0], k[1], 0f }).ToList();
            m.Body = Text(keys); body = new ArenaApp.KtClip(m.Body); m.Fx = (app, glow) => { foreach (var f in fx) f(app, glow); };
            m.Hits.Sort((x, y) => x.T.CompareTo(y.T)); m.Done(); return m;
        }

        static readonly System.Globalization.CultureInfo inv = System.Globalization.CultureInfo.InvariantCulture;
        static string Text(Dictionary<char, List<float[]>> keys) => string.Join("|", keys.Select(k => k.Key + " " + string.Join(",", k.Value.Select(v => string.Join(" ", v.Select(x => x.ToString("0.#####", inv)).ToArray())).ToArray())).ToArray());
        static Dictionary<char, List<float[]>> Parse(string s, bool still)
        {
            var o = new Dictionary<char, List<float[]>>();
            foreach (var part in s.Split('|')) { var q = part.Trim(); o[q[0]] = q.Substring(1).Split(',').Select(k => ((still ? "0 " : "") + k.Trim()).Split(' ').Select(x => float.Parse(x, inv)).ToArray()).ToList(); }
            return o;
        }
        /// The head's keys in a clip's own letters: b its bearing and height, g how far out.
        static Dictionary<char, List<float[]>> Ball(string s, bool still)
        {
            var k = s.Split(',').Select(x => ((still ? "0 " : "") + x.Trim()).Split(' ').Select(y => float.Parse(y, inv)).ToArray()).ToList();
            return new Dictionary<char, List<float[]>> { { 'b', k.Select(v => new[] { v[0], v[1], v[3] }).ToList() }, { 'g', k.Select(v => new[] { v[0], v[2] }).ToList() } };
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
                if (c == 'y' || c == 'b') now[1] -= 360f * Mathf.Round((now[1] - next[0][1]) / 360f);
                list.Add(Copy(now, at)); foreach (var k in next) list.Add(Copy(k.Length == wide + 1 ? k : k.Concat(new float[wide + 1 - k.Length]).ToArray(), at + k[0]));
            }
        }

        // ---- What a move does ----
        static void Step(float t, float dur, float x) => moved.Add(new Move4 { T = t, Dur = dur, Go = V(x, 0f) });
        /// The coals alight for a step of the chain.
        static void Lit(float a, float b) { Heat(a + 0.04f, 1f); Heat(b - 0.06f, 0f); }
        static void Burn(float t, float life) { foreach (var f in m.Foes) { var who = f; if ((Flat(who.At(t)) - Flat(m.Base(t + 0.4f))).magnitude < 190f) fx.Add((app, glow) => app.CqBurning(who, t, life, glow)); } }
        /// Every enemy it struck pays for a heal: motes off each of them to the allies near you.
        static void Tithe(float t, float each)
        {
            foreach (var a in m.Allies) { var who = a; a.Heals.Add(new LightMock.Heal { T = t + 0.3f, Amount = each * 6f, Big = true, Mark = false }); for (int k = 0; k < m.Foes.Count; k++) { int f = k; fx.Add((app, glow) => app.CqMotes(m.Foes[f].At(t) + V(0f, 0f, 24f), who, t + 0.02f * f, 2, f * 5, glow)); } }
        }
        static void Around(float t, float r, float push, float up, float stunned) { foreach (int k in Ordered(t)) { Vector3 d = m.Foes[k].At(t) - m.Base(t); d.z = 0f; if (d.magnitude > r) continue; float at = t + 0.0005f * d.magnitude; Hit(k, at, Mathf.Atan2(d.y, d.x), 1.1f, 0.004f, 0f); Blow(k, at, d.normalized * push, up, 0.4f, stunned); } }
        static void Heat(float t, float to) => heats.Add(new Vector2(t, to));
        static float Bearing(float t) => head.At(3, t, 0f);
        static void Hit(int k, float t, float dir, float size, float stop, float shake) { var p = m.Foes[k].At(t); m.Hits.Add(new LightMock.Hit { T = t, At = V(p.x - 5f, p.y, p.z + 24f), Size = size, Dir = dir, Stop = stop, Shake = shake }); if (Hot(t) > 0.5f) fx.Add((app, glow) => app.CqBurning(m.Foes[k], t, 0.9f, glow)); }
        static void Quake(float t, float stop, float shake) => m.Hits.Add(new LightMock.Hit { T = t, At = V(-9000f, 0f), Size = 0.01f, Stop = stop, Shake = shake });

        /// An enemy knocked `go`, `up` off its feet, stunned; then it walks back to where it stood (`stays`: this is where it stands now).
        static void Blow(int k, float t, Vector3 go, float up, float dur, float stunned, bool stays = false, bool struck = true)
        {
            var f = m.Foes[k];
            if (walks.TryGetValue(k, out int w))  // (still on its way back: it stops where it has got to)
            {
                var b = f.Blows[w]; float u = Mathf.Clamp01((t - b.T) / b.Dur), o = 1f - (1f - u) * (1f - u); Vector3 left = b.Go * (1f - o); ends[k] -= left; go += stays ? left : Vector3.zero;
                b.Go = b.Go * o; b.Dur = Mathf.Max(0.001f, Mathf.Min(b.Dur, t - b.T)); f.Blows[w] = b; walks.Remove(k);
            }
            f.Blows.Add(new LightMock.Blow { T = t, Dur = dur, Go = go, Up = up }); if (struck) f.Struck.Add(t); ends[k] += go; if (stunned > 0f) stun.Add(V(k, t + dur * 0.8f, t + dur + stunned));
            if (stays) { home[k] = ends[k]; return; }
            Vector3 d = home[k] - ends[k]; if (d.magnitude < 1f) return; f.Blows.Add(new LightMock.Blow { T = t + dur + stunned * 0.6f + 0.05f, Dur = 0.35f + d.magnitude / 90f, Go = d }); walks[k] = f.Blows.Count - 1; ends[k] = home[k];
        }
        static List<int> Ordered(float t) => Enumerable.Range(0, m.Foes.Count).OrderBy(k => (m.Foes[k].At(t) - m.Base(t)).magnitude).ToList();

        /// The head swept round: everyone it crosses within `r` is struck as it gets to them.
        static void Cut(float a, float b, float r, float push, float up, float stunned = 0f, bool heavy = false)
        {
            var left = Ordered(a); int n = 0; float last = Bearing(a);
            for (float t = a; t <= b; t += 0.002f)
            {
                float now = Bearing(t), turn = now - last; if (Mathf.Abs(turn) < 0.01f) { last = now; continue; }
                foreach (int k in left.ToList())
                {
                    Vector3 d = m.Foes[k].At(t) - m.Base(t); if (d.x * d.x + d.y * d.y > r * r) continue; float off = Mathf.Repeat(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - last + 180f, 360f) - 180f;
                    if (Mathf.Abs(turn) > 90f || off * turn < 0f || Mathf.Abs(off) > Mathf.Abs(turn)) continue;
                    left.Remove(k); d.z = 0f; Vector3 o = d.normalized, side = V(-o.y, o.x) * Mathf.Sign(turn);
                    Hit(k, t, Mathf.Atan2(side.y, side.x), heavy ? 1.3f : 1f, n == 0 ? (heavy ? 0.06f : 0.035f) : heavy ? 0.014f : 0.008f, n == 0 ? (heavy ? 7f : 4f) : 1.5f); n++;
                    Blow(k, t, o * push + side * (push * 0.35f), up, heavy ? 0.5f : up > 10f ? 0.45f : 0.28f, stunned);
                }
                last = now;
            }
        }
        static void Line(float t, float r, float half, float push, float up, float stunned, float stop, float shake)
        {
            int n = 0; foreach (int k in Ordered(t)) { Vector3 d = m.Foes[k].At(t) - m.Base(t); if (d.x < 20f || d.x > r || Mathf.Abs(d.y) > half) continue; Hit(k, t + 0.004f * n, 0f, 1.1f, n == 0 ? stop : 0.004f, n == 0 ? shake : 0.5f); Blow(k, t + 0.004f * n, V(push, 0f), up, 0.26f, stunned); n++; }
        }
        static void Fan(float t, float r, float deg, float push, float up, float stunned, float stop, float shake)
        {
            int n = 0; foreach (int k in Ordered(t)) { Vector3 d = m.Foes[k].At(t) - m.Base(t); d.z = 0f; if (d.magnitude > r || Mathf.Abs(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg) > deg) continue; float at = t + 0.0004f * d.magnitude; Hit(k, at, 0f, 1.1f, n == 0 ? stop : 0.008f, n == 0 ? shake : 1f); Blow(k, at, d.normalized * push, up, 0.6f, stunned); n++; }
        }
        static void Ring(float t, float x, float r, float push, float up, float stunned, float stop, float shake)
        {
            int n = 0; Vector3 c = Flat(m.Base(t)) + V(x, 0f); Quake(t, stop, shake); foreach (int k in Ordered(t)) { Vector3 d = m.Foes[k].At(t) - c; d.z = 0f; if (d.magnitude > r + 8f) continue; float at = t + 0.0005f * d.magnitude; Hit(k, at, Mathf.Atan2(d.y, d.x), 0.9f, 0.004f, 0f); Blow(k, at, d.normalized * push, up, 0.34f, stunned); n++; }
            fx.Add((app, glow) => app.HqBurst(c + V(x == 0f ? 30f : 0f, 0f), 44f, t, glow));
        }

        /// Allies within `r` are mended: motes off the head to each, a ring of green going out.
        static void Mend(float t, float r, float amount, bool big = false) => MendAt(t, Flat(m.Base(t)), r, amount, big);
        static void MendAt(float t, Vector3 c, float r, float amount, bool big)
        {
            foreach (var a in m.Allies) { if ((Flat(a.At(t)) - c).magnitude > r) continue; var who = a; int seed = m.Allies.IndexOf(a) * 7; a.Heals.Add(new LightMock.Heal { T = t + 0.3f, Amount = amount, Big = big, Mark = false }); fx.Add((app, glow) => app.CqMotes(Head(t), who, t, big ? 6 : 3, seed, glow)); }
            fx.Add((app, glow) => app.CqMendRing(c, r, t, big, glow));
        }
        static void Smoke(float t, Func<Vector3> at, float r, float life) { Vector3 c = at(); fx.Add((app, glow) => app.CqCloud(c, r, t, life, 0.18f, glow)); }
        static void SmokeLine(float t, float a, float b) { for (int i = 0; i < 4; i++) { Vector3 c = Flat(m.Base(t)) + V(a + (b - a) * i / 3f, i % 2 == 0 ? 6f : -6f); float at = t + 0.02f * i; fx.Add((app, glow) => app.CqCloud(c, 26f, at, 1.0f, 0.14f, glow)); } }
        static void Roll(float t, float r, float life, Func<Vector3> at = null) { Vector3 c = at != null ? at() : Flat(m.Base(t)); fx.Add((app, glow) => app.CqCloud(c, r, t, life, 0.5f, glow)); fx.Add((app, glow) => app.CqRollOut(c, r, t, glow)); }
        static void Toll(float t, float r, int rings) { Vector3 c = Flat(m.Base(t)); fx.Add((app, glow) => app.LkToll(c, t, r, rings, glow)); }
        static void Crown(float a, float b) => fx.Add((app, glow) => app.CqCrown(a, b, glow));
        static void Flames(float t, float life, int n, Func<int, Vector3> at, float each) { for (int i = 0; i < n; i++) { Vector3 p = at(i); int s = i; fx.Add((app, glow) => app.CqFlame(p, t + each * s, life * (0.7f + 0.3f * ((s * 7) % 5) / 4f), 1f, s, glow)); } }
        static void Scorch(float t, Func<Vector3> at, float r) { Vector3 c = Flat(at()); fx.Add((app, glow) => app.CqBlast(c, r, t, glow)); Quake(t, 0.05f, 8f); var f = m.Floor; m.Floor = app => { f(app); for (int i = 0; i < 7; i++) { float g = i * MathX.Tau / 7f + 0.4f; app.HqCrack(c, c + V(Mathf.Cos(g), Mathf.Sin(g)) * (r * 0.6f), t); } }; }
        static void Blaze(float t, float x, float r, float push, float up, float stunned, float stop, float shake) => BlazeAt(t, Flat(m.Base(t)) + V(x, 0f), r, push, up, stunned, stop, shake);
        static void BlazeAt(float t, Vector3 c, float r, float push, float up, float stunned, float stop, float shake)
        {
            Scorch(t, () => c, r); Quake(t, stop, shake); foreach (int k in Ordered(t)) { Vector3 d = m.Foes[k].At(t) - c; d.z = 0f; if (d.magnitude > r + 8f) continue; float at = t + 0.0005f * d.magnitude; Hit(k, at, Mathf.Atan2(d.y, d.x), 1.2f, 0.005f, 0f); Vector3 o = (d + V(60f, 0f)).normalized; Blow(k, at, o * push, up, 0.55f, stunned); }
            for (int i = 0; i < 7; i++) { float g = i * 2.4f; Vector3 p = c + V(Mathf.Cos(g), Mathf.Sin(g)) * (r * (0.25f + 0.09f * i)); int s = i; fx.Add((app, glow) => app.CqFlame(p, t + 0.05f, 1.0f, 1.25f, s + 40, glow)); }
        }
        /// The air drawn in to the coals, sparks running to the head.
        static void Draw(float a, float b) => fx.Add((app, glow) => app.CqDraw(a, b, glow));
        /// The chain laid behind them and hauled in: everyone it's round comes with it, into one heap ahead.
        static void Gather(float a, float b, float pull)
        {
            var when = new Dictionary<int, float>(); for (float t = a; t <= b; t += 0.002f) foreach (int k in Ordered(t)) { Vector3 d = m.Foes[k].At(t) - m.Base(t); if (when.ContainsKey(k) || Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg > Bearing(t)) continue; when[k] = t; Hit(k, t, 1.57f, 0.8f, 0.006f, 1.5f); m.Foes[k].Struck.Add(t); }
            Quake(pull, 0.05f, 6f); int n = 0; var heap = new[] { V(100f, -6f), V(122f, 14f), V(126f, -20f), V(144f, 2f), V(148f, 26f), V(152f, -32f) };
            foreach (int k in when.Keys.OrderBy(k => m.Foes[k].At(pull).magnitude)) { float t = pull + 0.006f * n; Vector3 from = m.Foes[k].At(t), to = m.Base(t) + heap[n++]; Blow(k, t, to - ends[k], 12f, 0.2f, 0.5f, false); fx.Add((app, glow) => app.HqDrag(from, to, t, 0.2f, glow)); }
        }
        static void Shots(float t)
        {
            foreach (var s in new[] { new Vector4(0f, 0.16f, -34f, 0f), new Vector4(0.04f, 0.26f, 32f, 0f), new Vector4(0.1f, 0.38f, -12f, 0f), new Vector4(0.16f, 0.5f, 24f, 0f) })
            { Vector3 b = V(84f, s.z, 30f); float from = Mathf.Max(0f, t + s.x - 0.3f); m.Shots.Add(new LightMock.Shot_ { From = from, To = t + s.y, A = b + V(420f * (t + s.y - from), s.z * 0.6f), B = b }); m.Hits.Add(new LightMock.Hit { T = t + s.y, At = b, Size = 0.5f, Dir = 1.57f, Stop = 0f, Shake = 0f }); }
        }
        /// Five coals thrown out of the open lid, each a small fire where it lands.
        static void Coals(float t)
        {
            Quake(t, 0.03f, 4f); Vector3 from = Head(t); var hit = new HashSet<int>();
            foreach (var p in new[] { V(72f, -42f), V(78f, 44f), V(96f, 2f), V(128f, -34f), V(132f, 38f) })
            {
                Vector3 to = Flat(m.Base(t)) + p; float land = t + 0.1f + p.x * 0.0011f; int s = (int)(p.x + 200f + p.y); fx.Add((app, glow) => app.CqCoal(from, to, t, land, glow)); fx.Add((app, glow) => app.CqFlame(to, land, 0.9f, 1.3f, s, glow)); fx.Add((app, glow) => app.HqBurst(to, 34f, land, glow));
                foreach (int k in Ordered(land)) { Vector3 d = m.Foes[k].At(land) - to; d.z = 0f; if (hit.Contains(k) || d.magnitude > 40f) continue; hit.Add(k); Hit(k, land, 1.57f, 0.9f, 0.008f, 2f); Blow(k, land, V(10f, 0f), 12f, 0.34f, 0.3f); }
            }
        }
        /// The chain round an ally: hauled out through the crowd to your side.
        static void Lifeline(float land, float pull, float home_)
        {
            var a = m.Allies[0]; Vector3 from = a.Stand, to = V(26f, -46f); a.Moves = t => { float u = S(t, pull, home_); Vector3 p = Vector3.Lerp(from, to, u); return p; };
            Pins.Add(new Pin { From = land, To = home_ + 0.04f, In = 0.085f, Out = 0.2f, At = t => a.At(t) + V(-8f, 6f, 26f) }); MendAt(land, from, 30f, 0.15f, false); MendAt(home_, to, 90f, 0.4f, true); Smoke(home_, () => to, 60f, 1.3f); Ring(home_ + 0.03f, 0f, 116f, 22f, 10f, 0.6f, 0.06f, 8f); Toll(home_ + 0.03f, 116f, 1);
            fx.Add((app, glow) => app.CqBubble(a, land, home_ + 0.5f, glow)); int n = 0;
            foreach (int k in Ordered(pull).AsEnumerable().Reverse()) { var p = m.Foes[k].At(pull); for (float t = pull; t <= home_; t += 0.002f) { Vector3 q = a.At(t), d = p - q; d.z = 0f; if (d.magnitude > 34f) continue; float side = p.y >= q.y ? 1f : -1f; Hit(k, t, side * 1.57f, 1.1f, n == 0 ? 0.04f : 0.008f, n == 0 ? 5f : 2f); Blow(k, t, V(-10f, side * 42f), 14f, 0.42f, 0.5f); n++; break; } }
        }
        static void Orbit(float a, float b, float r) => fx.Add((app, glow) => app.CqOrbit(a, b, r, glow));
        /// A censer as big as a door, on a chain from the roof: through them, and back.
        public const float GreatL = 384f; public static float GreatT = -1f;
        public static Vector3 GreatAt(float t) { float u = t - GreatT, g = -1.1f * Mathf.Cos(u * MathX.Pi / 0.72f) * (u < 1.44f ? 1f : 1f); return V(84f + GreatL * Mathf.Sin(g), 0f, 428f - GreatL * Mathf.Cos(g)); }
        static void Great(float t)
        {
            GreatT = t; for (int pass = 0; pass < 2; pass++)
            {
                float a = t + 0.72f * pass, b = a + 0.72f; int n = 0; var done = new HashSet<int>();
                for (float x = a; x < b; x += 0.002f) foreach (int k in Ordered(x)) { if (done.Contains(k)) continue; Vector3 p = m.Foes[k].At(x), q = GreatAt(x); if (Mathf.Abs(p.y) > 62f || Mathf.Abs(p.x - q.x) > 24f || q.z > 90f) continue; done.Add(k); float way = pass == 0 ? 1f : -1f; Hit(k, x, pass == 0 ? 0f : 3.14f, 1.3f, n == 0 ? 0.06f : 0.01f, n == 0 ? 9f : 3f); Blow(k, x, V(way * 46f, (p.y >= 0f ? 1f : -1f) * 22f), 34f, 0.6f, 0.5f); n++; }
                for (int i = 0; i < 6; i++) { float at = a + 0.36f + 0.02f * (i - 2.5f); Vector3 c = V(-20f + i * 42f, pass == 0 ? 8f : -8f); fx.Add((app, glow) => app.CqCloud(c, 42f, at, 1.5f, 0.2f, glow)); }
                MendAt(a + 0.36f, V(0f, 0f), 170f, 0.2f, true); Toll(a + 0.36f, 150f, 1);
            }
        }
    }

    public partial class ArenaApp
    {
        static KmSet cqSet; static LightMock cqOf; static Vector3 cqTip; static int cqTipAt = -1;
        static readonly Rgba CqCream = new Rgba(0.95f, 0.91f, 0.82f), CqGreen = new Rgba(0.55f, 0.97f, 0.66f), CqFire = new Rgba(1f, 0.52f, 0.14f), CqWarm = new Rgba(1f, 0.84f, 0.46f);
        static bool CqNow(Player p) => LkNow != null && p != null && p.Weapon != null && p.Weapon.Id == WeaponId.Censer;

        /// The Censer's clips while the mockup plays: its guard and the whole list as one move.
        static KmSet CqSets(Player p)
        {
            if (!CqNow(p)) return null;
            if (cqOf != LkNow) { cqOf = LkNow; cqSet = new KmSet("c 0 2|n 0 4|w 0 12|R 0 -5 8|L 0 7 -6", "!" + LkNow.Body) { OneHand = true, Slip = 2f, Wide = 22f, Light = new Rgba(1f, 0.93f, 0.72f), Deep = new Rgba(0.62f, 0.5f, 0.3f), Rare = new Rgba(1f, 0.55f, 0.16f) }; }
            return cqSet;
        }
        static bool CqMove(ref KmMove o) { if (LkNow == null) return false; o.Clip = 1; o.T = LkT; o.By = LkNow; o.Into = 0.001f; return true; }

        /// Its haft in the right hand: the clip has the rest, CqChain what hangs from it.
        bool CqHold(Player p)
        {
            if (!CqNow(p)) return false; if (!WpPose(p.Disp, 1f, "CenserHaft", p)) return true;
            V2 dir = V2.FromAngle(p.Aim), side = new V2(-dir.Y, dir.X), hR = p.Disp + dir * 14f + side * 9f; WpAdd("CenserHaft", hR, dir); WpArm(1, hR, dir); WpArm(-1, p.Disp, dir); WpDone(); return true;
        }

        /// KmSample: the haft's end is where the chain begins, and the wake is the head's.
        void CqSample(Player p, KmBody b, ref Vector3 tip, ref Vector3 mid)
        {
            if (!CqNow(p)) return; cqTip = tip; cqTipAt = Time.frameCount; b.Rare = CenMocks.Hot(LkT) > 0.5f;
            Vector3 h = LkAt(CenMocks.Head(LkT)), d = cqTip - h; tip = h; mid = h + d.normalized * Mathf.Min(d.magnitude * 0.8f, 30f);
        }

        /// After its body: the chain from the haft's end, bowed back by its own speed and sagging when it's slack, and the head hanging from it.
        void CqChain(Player p)
        {
            if (!CqNow(p) || cqTipAt < Time.frameCount - 2) return;
            Vector3 o = new Vector3(p.Disp.X, p.Disp.Y, 0f), h = LkAt(CenMocks.Head(LkT)), v = (CenMocks.Head(LkT) - CenMocks.Head(LkT - 0.016f)) / 0.016f; float hot = CenMocks.Hot(LkT), fast = Mathf.Clamp01(v.magnitude / 900f); bool loose = CenMocks.Loose(LkT);
            Vector3 pull = (cqTip - h).normalized, up = Vector3.Lerp(new Vector3(0f, 0f, 1f), pull, loose ? 0f : 0.25f + 0.75f * fast).normalized, end = h + up * 14f;
            WpBegin(p.Disp, 0f, MsHeroU, LkGold, out var keep); mAlpha = 1f;
            if (!loose) CqLinks(cqTip, end, v, fast, o, 1f);
            CqCenser(h, up, o, 1f, hot, LkReal * (0.8f + 5f * fast));
            MsEnd(MsHeroIds - 4700000, 0f, 0); WpEnd(keep); wpTint = Rgba.White; wpHot = default(Rgba);
            if (CenMocks.GreatT >= 0f && LkT > CenMocks.GreatT - 0.05f && LkT < CenMocks.GreatT + 1.5f)
            {
                Vector3 q = LkAt(CenMocks.GreatAt(LkT)), top = LkAt(new Vector3(84f, 0f, 428f)), u = (top - q).normalized; WpBegin(new V2(q.x, q.y), 0f, MsHeroU, LkGold, out keep); o = new Vector3(q.x, q.y, 0f); mAlpha = 1f;
                CqLinks(q + u * 560f, q + u * 42f, Vector3.zero, 1f, o, 2.6f); CqCenser(q, u, o, 3f, 0.35f, 0.4f); MsEnd(MsHeroIds - 4700001, 0f, 0); WpEnd(keep); wpTint = Rgba.White; wpHot = default(Rgba);
            }
        }
        void CqLinks(Vector3 a, Vector3 b, Vector3 v, float fast, Vector3 o, float size)
        {
            Vector3 d = b - a; float len = Mathf.Max(1f, d.magnitude); Vector3 w = d / len, across = v - w * Vector3.Dot(v, w), bow = across * (-len * 0.00011f); if (bow.magnitude > len * 0.24f) bow = bow.normalized * (len * 0.24f); bow.z -= (1f - fast) * (4f + len * 0.1f);
            Func<float, Vector3> at = x => { Vector3 q = a + d * x + bow * (4f * x * (1f - x)); if (q.z < 1.5f) q.z = 1.5f; return q; }; int n = Mathf.Clamp(Mathf.RoundToInt(len * 1.04f / (4.6f * size)), 2, 70); var g = WpFind("ChainLink", Kit.Knight);
            for (int i = 0; i < n; i++) { Vector3 p = at((float)i / n), q = at((i + 1f) / n), x = q - p; WpDraw(new WpItem { G = g, Roll = i % 2 * 1.57f, Px = size * 1.15f, Sx = Mathf.Clamp(x.magnitude / (4f * size), 0.6f, 1.8f), Tint = Rgba.White, Hot = CqWarm.WithAlpha(0.15f) }, ((p + q) * 0.5f - o) / mU, x.normalized, size * 1.15f / mU); }
        }
        void CqCenser(Vector3 at, Vector3 up, Vector3 o, float size, float hot, float spin)
        {
            Vector3 x = Vector3.Cross(up, new Vector3(Mathf.Cos(spin), Mathf.Sin(spin), 0.01f)).normalized, y = KmAcross(x), z = Vector3.Cross(x, y); var it = new WpItem { G = WpFind("Censer", Kit.Knight), Sx = 1f, Tint = Rgba.White, Hot = CqWarm.Mix(CqFire, hot).WithAlpha(0.22f + 0.5f * hot) };
            it.Roll = Mathf.Atan2(-Vector3.Dot(up, y), Vector3.Dot(up, z)); WpDraw(it, (at - o) / mU, x, size / mU);
        }

        /// What comes off the head: smoke in Incense, flames in Ember.
        public void CqHead(bool glow)
        {
            Vector3 h = CenMocks.Head(LkT), w = LkAt(h); V2 c = Lk2(w); float hot = CenMocks.Hot(LkT), fast = Mathf.Clamp01((h - CenMocks.Head(LkT - 0.016f)).magnitude / 14f);
            if (glow) { EfBegin(c, w.z); EfPuff(c, w.z + 3f, 15f + 15f * hot + 4f * Mathf.Sin(LkReal * 17f) * hot, CqWarm.Mix(CqFire, hot).WithAlpha(0.3f + 0.35f * hot)); EfEnd(); return; }
            for (int i = 26; i >= 1; i--)  // (smoke: where it was, risen and spread)
            {
                float a = 0.028f * i, t = LkT - a; if (t < 0f) continue; float k = 1f - Mathf.Clamp01(CenMocks.Hot(t)) * 0.8f, u = a / 0.73f; Vector3 q = LkAt(CenMocks.Head(t) + new Vector3(3f * EfNoise(i * 3 + 1), 3f * EfNoise(i * 5), 6f + 26f * u)); V2 v = Lk2(q); EfBegin(v, q.z); EfPuff(v, q.z, 4f + 11f * u, CqCream.WithAlpha(0.24f * k * (1f - u))); EfEnd();
            }
            if (hot < 0.05f) return; EfBegin(c, w.z);
            if (fast > 0.2f) EfTrail(u => LkAt(CenMocks.Head(LkT - 0.1f * u)), 12, 20f, 0.85f, 0.9f * hot * fast, LkReal);
            EfFire(c, w.z + 2f, 15f, 24f + 8f * (1f - fast), hot * (1f - 0.5f * fast), LkReal, 3f); EfEnd();
        }

        /// A bank of incense: it swells to `r` in `grow` s, drifts up and thins.
        public void CqCloud(Vector3 px, float r, float t, float life, float grow, bool glow)
        {
            float a = LkAge(t); if (a < 0f || a > life || glow) return; float u = KnUp(a / grow), fade = Mathf.Clamp01(a / 0.06f) * (1f - KtSoft((a - life * 0.45f) / (life * 0.55f))); V2 c = Lk2(LkAt(px)); int seed = (int)(t * 313f) + (int)px.x, n = r > 70f ? 26 : 9; EfBegin(c, 8f);
            EfWave(c, r * u, 5f, CqGreen.WithAlpha(0.3f * fade));
            for (int i = 0; i < n; i++) { float g = i * 2.4f + seed, d = Mathf.Sqrt((i + 0.5f) / n) * r * 0.86f * u; V2 q = c + V2.FromAngle(g + 0.25f * Mathf.Sin(LkReal * 0.9f + i)) * d; EfPuff(q, 7f + 9f * (0.5f + 0.5f * EfNoise(seed + i)) + 12f * a, (r > 70f ? 20f : r * 0.42f) * (0.75f + 0.25f * u) + 5f * a, CqCream.Mix(CqGreen, 0.16f).WithAlpha(0.2f * fade)); }
            EfEnd();
        }
        /// Its front edge, rolling out over the floor.
        public void CqRollOut(Vector3 px, float r, float t, bool glow)
        {
            float a = LkAge(t); if (a < 0f || a > 0.6f) return; float u = KnUp(a / 0.5f), fade = 1f - a / 0.6f; V2 c = Lk2(LkAt(px)); EfBegin(c, 8f); if (glow) { EfWave(c, r * u, 18f * fade, CqGreen.WithAlpha(0.35f * fade)); EfEnd(); return; }
            EfWave(c, r * u, 22f * fade + 3f, CqCream.WithAlpha(0.6f * fade)); for (int i = 0; i < 20; i++) { V2 q = c + V2.FromAngle(i * MathX.Tau / 20f) * (r * u * 0.96f); EfPuff(q, 9f, 14f, CqCream.WithAlpha(0.42f * fade)); } EfEnd();
        }
        public void CqMendRing(Vector3 px, float r, float t, bool big, bool glow)
        {
            float a = LkAge(t); if (a < 0f || a > 0.5f) return; float u = KnUp(a / 0.34f), fade = 1f - a / 0.5f; V2 c = Lk2(LkAt(px)); EfBegin(c, 4f); EfWave(c, r * u, (big ? 15f : 8f) * fade + 1f, CqGreen.WithAlpha((glow ? 0.25f : big ? 0.6f : 0.4f) * fade), 56); EfEnd();
        }
        /// Motes of green light off the head to an ally, who lights up as they arrive.
        public void CqMotes(Vector3 from, LightMock.Ally ally, float t, int n, int seed, bool glow)
        {
            for (int i = 0; i < n; i++)
            {
                float t0 = t + 0.025f * i, dur = 0.3f + 0.03f * i, u = (LkT - t0) / dur; if (u < 0f || u >= 1f) continue; Vector3 to = ally.At(LkT) + new Vector3(0f, 0f, 26f); float side = EfNoise(seed + i * 11);
                Func<float, Vector3> at = v => { float e = v * v * (3f - 2f * v); Vector3 d = to - from, q = from + d * e + new Vector3(-d.y, d.x, 0f).normalized * (34f * side * Mathf.Sin(MathX.Pi * v)); q.z += 30f * Mathf.Sin(MathX.Pi * v); return LkAt(q); };
                Vector3 h = at(u); V2 c = Lk2(h); EfBegin(c, h.z); if (glow) EfPuff(c, h.z, 9f, CqGreen.WithAlpha(0.5f)); else { Vector3 was = h; for (int j = 1; j <= 6; j++) { float v = u - 0.03f * j; if (v < 0f) break; Vector3 q = at(v); EfBar(was, q, 3f * (1f - j / 7f), 2.4f * (1f - j / 7f), CqGreen.WithAlpha(0.8f * (1f - j / 7f)), CqGreen.WithAlpha(0.6f * (1f - j / 7f))); was = q; } EfBall(c, h.z, 2.6f, Rgba.White.Mix(CqGreen, 0.3f), 8); } EfEnd();
            }
            float b = LkAge(t + 0.3f); if (b < 0f || b > 0.5f) return; Vector3 w = LkAt(ally.At(LkT)); V2 f = Lk2(w); float k = 1f - b / 0.5f; EfBegin(f, 12f); if (glow) EfPuff(f, 24f, 24f, CqGreen.WithAlpha(0.4f * k)); else { EfWave(f, 17f + 8f * (1f - k), 10f * k, CqGreen.WithAlpha(0.7f * k)); for (int i = 0; i < n + 2; i++) { V2 q = f + V2.FromAngle(i * 2.4f) * 12f; float z = 8f + 46f * (1f - k) + 5f * i; EfBar(new Vector3(q.X - 3.4f, q.Y, z), new Vector3(q.X + 3.4f, q.Y, z), 2.2f, 2.2f, CqGreen.WithAlpha(k), CqGreen.WithAlpha(k)); EfBar(new Vector3(q.X, q.Y, z - 3.4f), new Vector3(q.X, q.Y, z + 3.4f), 2.2f, 2.2f, CqGreen.WithAlpha(k), CqGreen.WithAlpha(k)); } } EfEnd();
        }
        /// The Wreath: a ring of smoke standing round your head's height while it turns.
        public void CqCrown(float from, float to, bool glow)
        {
            if (LkT < from || LkT > to + 0.3f || glow) return; float k = Mathf.Clamp01((LkT - from) / 0.15f) * (1f - Mathf.Clamp01((LkT - to) / 0.3f)); V2 c = Lk2(LkAt(LkNow.Base(LkT))); EfBegin(c, 50f); for (int i = 0; i < 22; i++) { V2 q = c + V2.FromAngle(i * MathX.Tau / 22f - LkReal * 5f) * (78f + 4f * EfNoise(i)); EfPuff(q, 52f + 5f * EfNoise(i * 3), 13f, CqCream.WithAlpha(0.3f * k)); } EfEnd();
        }
        public void CqFlame(Vector3 px, float t, float life, float size, int seed, bool glow)
        {
            float a = LkAge(t); if (a < 0f || a > life) return; float k = Mathf.Clamp01(a / 0.07f) * (1f - KtSoft((a - life * 0.5f) / (life * 0.5f))); V2 c = Lk2(LkAt(px)); EfBegin(c, 6f); if (glow) EfPuff(c, 9f, 17f * size, CqFire.WithAlpha(0.3f * k)); else EfFire(c, 1f, 14f * size, (22f + 8f * EfNoise(seed)) * size * (0.4f + 0.6f * k), k, LkReal, seed); EfEnd();
        }
        public void CqBurning(LightMock.Foe f, float t, float life, bool glow)
        {
            float a = LkAge(t); if (a < 0f || a > life) return; float k = Mathf.Clamp01(a / 0.05f) * (1f - KtSoft((a - life * 0.5f) / (life * 0.5f))); Vector3 w = LkAt(f.At(LkT)); V2 c = Lk2(w); EfBegin(c, w.z + 14f); if (glow) EfPuff(c, w.z + 20f, 22f, CqFire.WithAlpha(0.35f * k)); else EfFire(c, w.z + 12f, 20f, 36f * (0.5f + 0.5f * k), 0.85f * k, LkReal, t * 50f); EfEnd();
        }
        /// A ring of fire thrown out over the floor.
        public void CqBlast(Vector3 px, float r, float t, bool glow)
        {
            float a = LkAge(t); if (a < 0f || a > 0.9f) return; V2 c = Lk2(LkAt(px)); float u = KnUp(a / 0.3f), fade = 1f - Mathf.Clamp01(a / 0.42f); int seed = (int)(t * 97f); EfBegin(c, 8f);
            if (glow) { EfPuff(c, 12f, r * (0.5f + 0.3f * u), CqFire.WithAlpha(0.75f * fade * fade)); EfWave(c, r * u, 24f * fade + 2f, CqFire.WithAlpha(0.5f * fade)); EfEnd(); return; }
            EfWave(c, r * u, 26f * fade + 2f, CqFire.WithAlpha(0.8f * fade), 56); EfWave(c, r * 0.95f * u, 11f * fade + 1f, CqWarm.Mix(Rgba.White, 0.4f).WithAlpha(0.95f * fade), 56);
            for (int i = 0; i < 9; i++) { float v = Mathf.Clamp01(a / (0.55f + 0.1f * EfNoise(seed + i))); if (v < 1f) { V2 q = c + V2.FromAngle(i * MathX.Tau / 9f + seed) * (r * (0.12f + 0.5f * KnUp(v))); EfBillow(EfV(q, 10f + 34f * v), r * 0.15f + 11f * v, 1f - 1.35f * v, 0.75f * (1f - v), LkReal, i); } }
            if (a < 0.45f) for (int i = 0; i < 18; i++) EfFire(c + V2.FromAngle(i * MathX.Tau / 18f) * (r * u * 0.97f), 1f, 15f, 30f * fade + 5f, fade, LkReal, i);
            for (int i = 0; i < 18; i++) { float v = a / (0.6f + 0.2f * EfNoise(seed + i * 3)); if (v >= 1f) continue; V2 q = c + V2.FromAngle(i * 2.4f + seed) * (r * (0.2f + 0.95f * KnUp(v))); EfBall(q, 4f + 60f * v * (1.2f - v), 2f * (1f - v), CqWarm, 6); } EfEnd();
        }
        public void CqDraw(float from, float to, bool glow)
        {
            if (LkT < from || LkT > to) return; Vector3 h = LkAt(CenMocks.Head(LkT)); float k = (LkT - from) / (to - from); for (int i = 0; i < 20; i++)
            {
                float f = Mathf.Repeat(LkReal * 3.2f + i * 0.383f, 1f), r = 120f * (1f - f); Vector3 o = LkAt(LkNow.Base(LkT)), q = new Vector3(o.x + Mathf.Cos(i * 2.4f + f * 2.2f) * r, o.y + Mathf.Sin(i * 2.4f + f * 2.2f) * r, 4f), b = Vector3.Lerp(q, h, f * f); V2 c = Lk2(b); EfBegin(c, b.z); if (glow) EfPuff(c, b.z, 7f, CqFire.WithAlpha(0.4f * k)); else { Vector3 d = (h - b).normalized * (12f * k); EfBar(b, b - d, 2.6f * k, 0.3f, CqWarm.WithAlpha(k), CqFire.WithAlpha(0f)); } EfEnd();
            }
        }
        public void CqCoal(Vector3 from, Vector3 to, float t, float land, bool glow)
        {
            if (LkT < t || LkT >= land) return; Func<float, Vector3> at = u => LkAt(Vector3.Lerp(from, to, u) + new Vector3(0f, 0f, 34f * Mathf.Sin(MathX.Pi * u))); float v = (LkT - t) / (land - t); Vector3 p = at(v), w = at(Mathf.Max(0f, v - 0.2f)) - p; V2 c = Lk2(p); EfBegin(c, p.z); if (glow) EfPuff(c, p.z, 14f, CqFire.WithAlpha(0.5f)); else EfFireball(p, 6f, w, 0.6f, LkReal, to.x); EfEnd();
        }
        /// The ally in the chain: a shell of light about them while they're hauled.
        public void CqBubble(LightMock.Ally a, float from, float to, bool glow)
        {
            if (LkT < from || LkT > to) return; float k = Mathf.Clamp01((LkT - from) / 0.08f) * Mathf.Clamp01((to - LkT) / 0.2f); Vector3 w = LkAt(a.At(LkT)); V2 c = Lk2(w); EfBegin(c, 20f); if (glow) EfPuff(c, 22f, 30f, CqGreen.WithAlpha(0.35f * k)); else { EfDome(c, 27f, 50f, CqGreen.WithAlpha(0.42f * k)); EfWave(c, 27f, 6f, CqGreen.WithAlpha(0.8f * k)); } EfEnd();
        }
        public void CqOrbit(float from, float to, float r, bool glow)
        {
            if (LkT < from || LkT > to) return; float k = Mathf.Clamp01((LkT - from) / 0.2f) * Mathf.Clamp01((to - LkT) / 0.2f); V2 c = Lk2(LkAt(LkNow.Base(LkT))); EfBegin(c, 26f); EfHoop(c, 30f, r, glow ? 9f : 2.4f, CqWarm.WithAlpha((glow ? 0.25f : 0.7f) * k), 48); EfEnd(); EfBegin(c, 3f); EfWave(c, r + 8f, 4f, CqGreen.WithAlpha((glow ? 0.15f : 0.4f) * k), 48); EfEnd();
        }
    }
}
