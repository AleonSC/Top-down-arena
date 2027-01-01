using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// STAFFCLIP=<id>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d; staffmock.sh runs it, 3 players): the Quarterstaff's rework acted out by the real figure, staff, allies and enemies in the
// real arena (StaffMocks below): a move by itself, or a list of them in StaffMocks.Shows played into each other (`chain`: the chain as proposed). `today` and
// `today-alt`: the chain and the Lighthouse in the game, played by the game. A mockup: nothing else is played by the game's rules; Docs/QuarterstaffRework.md says what each move is.
// It borrows the Halberd mockup's way of laying moves after each other (HalMocks.Build) and the Lightbringer mockup's stage and light (ShotLightMock.cs).
// staffmock.sh compiles copies of a few of the game's files that ask this one first, so the game has nothing of it.
static partial class Shot {
  static bool StaffClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("STAFFCLIP"); if (env == null) return false; var inv = CultureInfo.InvariantCulture; Func<string, string, string> var_ = (k, no) => Environment.GetEnvironmentVariable(k) ?? no;
    var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1; NetPeer.PeerTimeout = 1e9;  // (drawing is slower than real time: the quiet allies would be dropped)
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    var g = host.Game; g.Bot = false; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    bool today = q[0].StartsWith("today"), alt = q[0] == "today-alt"; var m = StaffMocks.Of(today ? "sweep" : q[0]); V2 home = new V2(600f, 520f);
    foreach (var pl in g.Players.Values) { pl.Stats = new Stats(); foreach (var sl in pl.Slots) sl.Id = AbilityId.None; }
    me.Kit = Kit.Knight; me.Role = Role.Healer; me.Def = Defs.Get(Role.Healer); me.Weapon = Defs.WeaponOf(WeaponId.Quarterstaff); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f; me.Combo = 0;
    var allies = g.Players.Values.Where(p => p != me).OrderBy(p => p.Id).Take(2).ToList(); foreach (var a in allies) { a.Kit = Kit.Soldier; a.Role = Role.Tank; a.Def = Defs.Get(a.Role); a.Weapon = Defs.Weapon(a.Role, a.Kit, 0); a.MaxHp = 200f; a.Aim = 0f; }
    Func<EnemyType, V2, Enemy> put = (type, at) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; return e; };
    var foes = m.Foes.Select(f => put(f.Type, home + LightMocks.XY(f.At(0f)))).ToList(); var far = put(EnemyType.Brute, new V2(1500f, 80f));
    float zoom = float.Parse(var_("LKZOOM", "2.9"), inv); V2 look = new V2(64f, -34f); int n = 0;
    int from = q.Length > 2 ? int.Parse(q[2]) : today ? 0 : Mathf.RoundToInt(m.Real(HalMocks.From) * 60f), len = q.Length > 3 ? int.Parse(q[3]) : alt ? 170 : today ? 128 : Mathf.RoundToInt(m.Real(HalMocks.To) * 60f);
    var steps = new List<string>(); var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(1275f, 5f, 0f); set("aimLine", false);
    var rattle = typeof(ArenaApp).GetMethod("Rattle", f2); float was = -1f; ArenaApp.LkHome = home; ArenaApp.LkNow = today ? null : m; if (today) ArenaApp.LkLifts.Clear();
    for (int i = -200; i < len; i++) {
      float real = Mathf.Max(0f, i / 60f), t = m.Script(real); ArenaApp.LkT = t; ArenaApp.LkReal = real;
      g.State = MatchState.Fighting; me.Hp = me.MaxHp; me.InvulnT = 9f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Bullets.Clear(); foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
      for (int k = 0; k < allies.Count; k++) { var a = allies[k]; a.Pos = a.Disp = home + LightMocks.XY(m.Allies[k].Stand); a.Hp = a.MaxHp; a.FireCd = 9f; a.InvulnT = 0f; }
      if (today) {
        bool fire = !alt && i >= 8, press = alt && i == 8; if (i < 8) me.Radiance = (byte)(alt ? 100 : 40); HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(240f, alt && i > 30 ? 90f * Mathf.Sin((i - 30) * 0.035f) : 0f), Fire = fire, WeaponAction = press };
        foreach (var e in foes) { e.FireT = 99f; e.Hp = e.MaxHp; } Step(host); me.Pos = me.Disp = home; me.InvulnT = 0f; me.Flash = 0f; foreach (var e in foes) e.Disp = e.Pos;
      } else {
        me.FireCd = 1f; g.Effects.Clear(); g.Zones.Clear(); HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(240f, 0f) }; foreach (var e in foes) e.Pos = e.Disp = new V2(1500f, 860f);  // (out of its way while the game plays its frame)
        // the shake through ClipFeel's own path (Rattle), by the numbers the game would use (the hit-stop is Script's)
        if (i > 0) { foreach (var v in m.Hits.Select(h => new Vector2(h.T, h.Shake)).Concat(m.Slams.Select(h => new Vector2(h.T, h.Shake)))) if (m.Real(v.x) > was && m.Real(v.x) <= real && v.y > 0f) rattle.Invoke(app, new object[] { v.y, 0.22f }); was = real; }
        Step(host); me.InvulnT = 0f; me.Flash = 0f; me.Aim = 0f; me.Radiance = StaffMocks.Radiance(t); me.Pos = me.Disp = home + LightMocks.XY(m.Base(t)); g.Bullets.Clear(); g.Effects.Clear(); g.Zones.Clear();
        for (int k = 0; k < foes.Count; k++) {
          var e = foes[k]; var f = m.Foes[k]; var at = f.At(t); e.Pos = e.Disp = home + LightMocks.XY(at); e.Hp = e.MaxHp; e.FireT = 99f; e.FrozenT = e.FrostChillT = e.IceT = e.SlowT = 0f; e.StunT = HalMocks.Stunned(k, t) ? 0.2f : 0f; e.Flash = 0f;
          ArenaApp.LkLifts[e.Id] = at.z; e.AirFrom = 0f; e.AirMax = 0.6f; e.AirT = at.z > 3f ? 0.3f : 0f; foreach (float b in f.Struck) if (t >= b && real - m.Real(b) < 0.09f) e.Flash = 0.1f;
        }
        for (int k = 0; k < allies.Count; k++) foreach (var h in m.Allies[k].Heals) { float age = t < h.T ? -1f : real - m.Real(h.T); if (age >= 0f && age < 0.85f) g.Effects.Add(new Effect { Kind = FxKind.LightMark, Pos = allies[k].Pos, Pos2 = new V2(1f, 0f), Color = Game.LightGold.WithAlpha(h.Big ? 1f : 0.5f), Radius = allies[k].Id, T = age, Dur = 0.85f }); }
      }
      far.Pos = far.Disp = new V2(1500f, 80f); far.FireT = 99f; foreach (var a in allies) { a.Aim = 0f; a.Flash = 0f; a.Disp = a.Pos; }
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); set("camZoom", zoom); set("camFocus", home + look - new V2(lean.X, -lean.Y)); set("trauma", 0f);
      if (i >= from && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(var_("LKLABEL", "0") == "1" ? HalMocks.Say(t).Split(' ').Last() + " " + (t - HalMocks.From).ToString("0.00") : today ? "" : ""); }
      else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    using static HalMocks;
    public static class StaffMocks
    {
        // The guard (HalMocks: b is from the body, the way the lantern points, past 90 up it points back over the shoulder; g: how much of the staff is behind the hands, the iron foot's end).
        static readonly string[] Guards = { "h 8 5 27|b 8 12|g 44|y 14|c 3|n 6|w 12|s 0|u 0|p 0|r 0|R -9 9 0|L 9 -7 0|E 0|e 0" };
        static readonly Vector2[] Crowd = { new Vector2(84f, -46f), new Vector2(112f, 5f), new Vector2(80f, 50f), new Vector2(140f, -36f), new Vector2(136f, 44f), new Vector2(66f, -3f), new Vector2(204f, -20f), new Vector2(212f, 30f) };
        static readonly Vector2[] Friends = { new Vector2(-92f, -74f), new Vector2(-84f, 72f) };

        static readonly Dictionary<string, Move> Moves = new Dictionary<string, Move> {
            // ---- The chain: every step that hits sends a little light to the allies ----
            { "sweep", new Move { Name = "Sweep", Len = 0.42f, Do = t => { Step(t + 0.1f, 0.14f, 6f); Cut(t + 0.09f, t + 0.3f, 158f, 12f, 3f); Mend(t + 0.2f, 1); Bat(t + 0.17f, 40f); },
                Body = "y .07 50,.17 6,.27 -32,.36 -42|b .07 118 6,.17 8 0,.27 -38 0,.36 -50 8|h .07 -4 12 27,.15 15 8 25,.27 15 -6 25,.36 8 -10 27|g .07 46,.15 34,.27 32,.4 40"
                     + "|w .07 30,.17 4,.27 -24,.42 -24|n .07 2,.17 24,.27 22,.42 12|c .07 4,.17 8,.27 7,.42 5|s .07 7,.27 -8,.42 -4|R .07 -11 10 0,.13 2 12 5,.2 13 9 0|L .07 11 -7 0,.2 -9 -9 0|e .08 0,.1 1,.28 1,.34 0" } },
            { "return", new Move { Name = "Return Sweep", Len = 0.42f, Do = t => { Step(t + 0.1f, 0.14f, 6f); Cut(t + 0.09f, t + 0.3f, 162f, 14f, 3f); Mend(t + 0.2f, 1); Bat(t + 0.2f, -30f); },
                Body = "y .08 -50,.18 -4,.28 36,.36 46|b .08 -56 10,.18 2 0,.28 42 0,.38 66 2|h .08 6 -12 28,.17 15 -2 25,.28 13 10 25,.38 3 13 26|g .08 42,.17 33,.28 31,.4 40"
                     + "|w .08 -32,.18 4,.28 28,.42 28|n .08 8,.18 24,.28 22,.42 14|c .08 6,.18 8,.28 8,.42 6|s .08 -7,.28 9,.42 4|R .1 11 9 0,.22 -8 10 0|L .08 -9 -9 0,.14 2 -12 5,.22 13 -8 0|e .09 0,.11 1,.29 1,.35 0" } },
            { "halo", new Move { Name = "Halo", Len = 0.82f, Do = t => { Step(t + 0.14f, 0.2f, 4f); Cut(t + 0.13f, t + 0.5f, 166f, 22f, 12f, 0.5f, true); Circle(t + 0.14f, t + 0.5f, 132f); Mend(t + 0.54f, 2); },
                Body = "y .08 62,.16 90,.28 240,.38 330,.5 402,.64 420,.82 400|b .08 76 -2,.16 56 -10,.28 20 -11,.38 4 -11,.5 -10 -9,.64 -12 14,.82 -18 34|h .08 2 13 24,.18 17 4 24,.4 17 0 24,.52 15 -2 27,.66 10 0 36,.82 8 2 40|g .08 42,.18 32,.5 32,.66 44,.82 50"
                     + "|w .08 34,.18 10,.4 -6,.54 -16,.82 0|n .08 12,.2 28,.42 26,.56 8,.82 -2|c .08 9,.2 15,.42 14,.58 5,.82 2|s .1 6,.3 -6,.5 -4,.82 0|R .1 -9 10 0,.22 4 18 3,.36 2 18 3,.5 11 9 0|L .1 10 -7 0,.22 0 -8 0,.5 -9 -9 0|e .11 0,.14 1,.5 1,.56 0" } },
            { "slam", new Move { Name = "Lantern Slam", Len = 0.8f, Do = t => { Step(t + 0.3f, 0.15f, 8f); Tell(t + 0.05f, t + 0.448f, 106f, 100f); Ring(t + 0.448f, 106f, 100f, 46f, 30f, 0.6f, 11f); Mend(t + 0.5f, 3); },
                Body = "h .14 6 9 42,.28 -5 6 55,.4 -6 5 58,.425 12 5 50,.448 28 7 21,.64 27 7 20,.8 16 6 25|b .14 34 52,.28 4 108,.4 -2 124,.425 -3 58,.448 -6 -12,.64 -6 -12,.8 0 2|g .14 74,.28 60,.4 52,.448 70,.64 70,.8 50"
                     + "|y .14 16,.28 0,.8 4|w .28 4,.448 0,.64 0,.8 8|u .2 0,.33 15,.405 14,.448 0|p .16 0,.39 -14,.448 11,.62 6,.76 0|c .16 9,.28 -2,.39 0,.45 15,.64 13,.8 5|n .16 12,.39 -26,.448 48,.64 42,.8 14"
                     + "|R .2 -6 8 0,.36 5 8 16,.448 16 9 0,.66 16 9 0,.8 0 9 0|L .2 4 -7 0,.36 -7 -7 9,.448 -13 -9 0,.66 -13 -9 0,.8 0 -8 0|e .39 0,.402 1,.45 1,.52 0" } },
            { "cast", new Move { Name = "Ember Cast", Len = 0.62f, Do = t => { Step(t + 0.2f, 0.12f, 6f); Lob(t + 0.27f, t + 0.52f, 208f, 62f); Mend(t + 0.56f, 1); },
                Body = "h .1 2 8 38,.19 -4 5 50,.26 16 2 42,.32 21 1 31,.46 19 2 30,.62 10 5 28|b .1 20 70,.19 4 138,.26 0 34,.32 -2 4,.46 -2 8,.62 6 12|g .1 46,.26 40,.32 36,.46 38,.62 44|y .1 24,.19 20,.28 -14,.46 -12,.62 12"
                     + "|w .1 20,.19 22,.28 -16,.46 -12,.62 10|n .1 0,.19 -18,.28 26,.46 18,.62 6|c .1 4,.19 0,.29 9,.46 7,.62 3|R .12 -9 9 0,.19 0 10 6,.28 15 8 0,.46 15 8 0,.58 -6 9 0|L .12 9 -7 0,.28 -11 -8 0,.46 -11 -8 0,.62 8 -7 0|e .19 0,.21 1,.31 1,.37 0" } },
            { "lift", new Move { Name = "Rising Lamp", Len = 0.58f, Do = t => { Step(t + 0.12f, 0.12f, 8f); Fan(t + 0.19f, 158f, 44f, 12f, 52f, 0.7f, 0.06f, 6f); Flare(t + 0.27f, 30f); Mend(t + 0.3f, 2); },
                Body = "y .08 52,.17 4,.26 -18,.58 -14|b .08 104 -5,.16 8 -8,.2 2 14,.27 -4 72,.36 -6 96,.58 -6 70|h .08 -4 13 21,.16 17 6 19,.21 19 3 34,.28 10 2 48,.44 8 3 46,.58 8 4 36|g .08 46,.17 30,.28 34,.58 44"
                     + "|w .08 30,.17 4,.28 -18,.58 -6|n .08 16,.16 32,.27 -14,.58 0|p .16 4,.28 -9,.5 0|c .08 13,.16 14,.27 -2,.42 5,.58 3|u .17 0,.28 11,.4 0|R .08 -11 10 0,.16 8 11 4,.24 13 9 3,.4 12 9 0|L .08 11 -7 0,.24 -8 -8 3,.4 -9 -8 0|e .1 0,.12 1,.29 1,.35 0" } },

            { "onetwo", new Move { Name = "One-Two", Len = 0.46f, Do = t => {
                    Step(t + 0.08f, 0.1f, 5f); Step(t + 0.26f, 0.1f, 5f); Foot(t + 0.04f, t + 0.215f); Mend(t + 0.32f, 1);
                    Other(() => Cut(t + 0.07f, t + 0.18f, 132f, 5f, 2f)); Cut(t + 0.25f, t + 0.37f, 156f, 16f, 6f, 0.3f); },
                Body = "h .07 12 5 29,.12 18 3 28,.18 15 -3 28,.23 13 -4 28,.3 18 -1 28,.37 15 4 28,.46 9 5 27|g .07 84,.18 96,.24 70,.3 42,.37 40,.46 44"
                     + "|y .06 12,.18 -28,.23 -30,.37 22,.46 24|b .06 -78 4,.12 -142 4,.18 -174 5,.23 -172 6,.3 -88 4,.37 -4 2,.46 10 6"
                     + "|w .06 18,.18 -32,.23 -32,.37 30,.46 24|n .06 10,.18 22,.37 22,.46 12|c .06 7,.18 9,.37 9,.46 5|s .18 -5,.37 5,.46 0"
                     + "|R .05 -11 9 0,.11 6 10 6,.18 15 8 0,.28 12 8 0,.37 -8 9 0|L .05 15 -7 0,.18 -8 -8 0,.23 -8 -8 0,.3 4 -9 6,.37 13 -7 0"
                     + "|e .05 0,.065 1,.17 1,.205 0,.235 0,.25 1,.36 1,.41 0" } },
            { "kick", new Move { Name = "Vaulting Kick", Len = 1.05f, Do = t => { Step(t + 0.2f, 0.24f, 34f); Step(t + 0.66f, 0.3f, -34f); Burst(t + 0.16f, 24f, 0f, 26f, 2f); Line(t + 0.43f, 118f, 62f, 74f, 20f, 0.9f, 0.1f, 11f); Burst(t + 0.62f, 0f, 0f, 44f, 3f); Boot(t + 0.43f); },
                Body = "h .09 12 5 44,.16 23 2 38,.28 22 1 42,.43 18 1 44,.52 17 1 44,.64 14 2 36,.8 11 4 32,1.05 8 5 27|g .09 60,.16 40,.28 62,.43 82,.52 82,.64 52,1.05 44|y .09 8,.16 0,.43 0,.64 0,1.05 14"
                     + "|b .09 4 60,.16 0 98,.28 0 104,.43 0 52,.52 0 50,.64 0 90,.8 2 48,1.05 8 12|p .16 4,.26 0,.43 -40,.52 -42,.62 0|u .17 0,.28 24,.43 26,.52 22,.62 0"
                     + "|w .16 0,.64 0,1.05 12|n .09 4,.16 20,.28 -4,.4 -6,.43 -12,.52 -10,.64 30,.84 12,1.05 6|c .09 5,.16 13,.28 2,.43 2,.52 2,.64 14,.84 7,1.05 3"
                     + "|R .09 2 8 0,.18 2 8 0,.3 4 7 8,.37 8 7 14,.43 30 6 19,.52 29 6 17,.63 8 8 0,.8 -2 9 4,1.05 -9 9 0|L .09 4 -7 0,.16 -2 -7 0,.3 0 -7 10,.37 8 -7 14,.43 30 -5 17,.52 28 -5 15,.63 -8 -8 0,.9 6 -7 4,1.05 9 -7 0|e 1 0" } },
            { "trip", new Move { Name = "Ankle Sweep", Len = 0.62f, Do = t => { Step(t + 0.1f, 0.16f, 5f); Foot(t + 0.08f, t + 0.5f); Other(() => { Cut(t + 0.11f, t + 0.37f, 146f, 5f, 22f, 0.9f); Dust(t + 0.14f, t + 0.36f, 124f); }); },
                Body = "h .09 4 8 22,.2 19 2 20,.37 14 -6 20,.62 8 5 27|g .09 92,.2 110,.37 108,.48 70,.62 44|y .09 34,.2 4,.37 -40,.62 14|b .09 -126 8,.2 -184 8,.37 -214 8,.48 -272 6,.62 -352 12"
                     + "|w .09 26,.2 0,.37 -28,.62 12|n .09 16,.2 30,.37 28,.62 6|c .09 14,.2 19,.37 18,.62 3|s .1 6,.37 -6,.62 0|R .09 -6 11 0,.2 6 20 2,.37 10 20 0,.5 0 14 4,.62 -9 9 0|L .09 10 -7 0,.2 -2 -7 0,.37 -8 -8 0,.5 4 -8 4,.62 9 -7 0|e .1 0,.12 1,.36 1,.42 0" } },
            // ---- The Alts: each hurts them and heals the allies ----
            { "stamp", new Move { Name = "Beacon Stamp", Len = 0.86f, Do = t => { Burst(t + 0.27f, 20f, 0f, 30f, 0f); Ring(t + 0.27f, 20f, 142f, 72f, 16f, 0.6f, 11f); Flare(t + 0.27f, 44f); Mend(t + 0.33f, 4); },
                Body = "h .08 8 4 34,.17 15 2 58,.22 18 1 56,.27 22 1 36,.52 21 1 36,.68 14 4 32,.86 8 5 27|g .08 50,.17 46,.27 37,.52 37,.86 44|y .08 8,.2 0,.52 0,.86 14|b .08 4 50,.17 0 96,.27 0 92,.52 0 91,.68 4 42,.86 8 12"
                     + "|w .08 6,.27 0,.52 0,.86 12|n .08 6,.19 -14,.27 22,.52 14,.86 6|c .08 7,.19 -2,.27 12,.52 9,.86 3|u .1 0,.2 7,.27 0|R .1 -4 9 0,.19 2 9 4,.27 -5 12 0,.56 -5 12 0,.86 -9 9 0|L .1 6 -7 0,.27 -4 -12 0,.56 -4 -12 0,.7 6 -8 3,.86 9 -7 0|e 1 0" } },
            { "throw", new Move { Name = "Shepherd's Round", Len = 1.3f, Do = t => { Step(t + 0.14f, 0.12f, 8f); Step(t + 1.02f, 0.2f, -8f); Hurl(t + 0.24f, t + 1.04f); },
                Body = "y .1 52,.18 40,.25 -26,.4 -30,.7 20,.95 46,1.04 30,1.3 14|b .1 116 4,.18 90 2,.25 -20 0,.4 -20 0,.66 30 8,.95 60 6,1.04 50 4,1.3 8 12|h .1 -4 13 30,.18 4 10 29,.25 24 -2 29,.38 22 -5 28,.6 14 4 32,.95 12 12 31,1.04 8 12 28,1.3 8 5 27|g .1 60,.25 60,.5 60,1.3 44"
                     + "|w .1 32,.18 26,.25 -28,.4 -28,.7 16,.95 28,1.04 34,1.3 12|n .1 0,.25 30,.4 24,.66 4,.95 8,1.04 2,1.3 6|c .1 7,.25 11,.4 8,.66 3,.95 7,1.04 9,1.3 3|R .12 -11 10 0,.19 4 11 6,.26 16 8 0,.5 14 8 0,.62 2 9 5,.72 -9 9 0|L .12 10 -7 0,.26 -12 -9 0,.72 -8 -8 0,.84 4 -8 5,.94 9 -7 0|e .14 0,.17 1,.24 1,.27 0" } },
            { "left", new Move { Name = "Left Light", Len = 1.1f, Do = t => { Step(t + 0.14f, 0.28f, -88f); Step(t + 0.66f, 0.4f, 88f); dark.Add(new Vector2(t + 0.14f, t + 0.86f)); Burst(t + 0.14f, 0f, 0f, 26f, 0f); Ember(t + 0.14f, t + 0.5f, 34f); Ring(t + 0.5f, 34f, 116f, 54f, 26f, 0.8f, 10f, true); Mend(t + 0.56f, 4); },
                Body = "h .08 11 3 38,.14 22 2 36,.24 14 2 40,.42 8 5 28,.64 8 5 26,1.1 8 5 27|g .08 50,.14 46,.24 50,.42 46,1.1 44|y .08 6,.14 0,.42 20,.66 22,1.1 14|b .08 4 52,.14 0 94,.24 0 76,.42 8 20,.66 10 16,1.1 8 12"
                     + "|w .14 0,.42 16,1.1 12|n .08 10,.14 24,.26 18,.42 30,.62 18,.8 22,1.1 6|c .08 6,.14 11,.26 2,.42 14,.64 9,.8 5,1.1 3|u .15 0,.28 20,.42 0|p .15 0,.28 8,.42 0|R .14 6 8 0,.28 -2 9 10,.42 -14 10 0,.66 -14 10 0,.76 2 9 6,.86 12 8 0,1.1 -9 9 0|L .14 4 -7 0,.28 2 -8 12,.42 10 -7 0,.84 -8 -7 0,.95 4 -8 5,1.1 9 -7 0|e 1 0" } },

            { "search", new Move { Name = "Searchlight", Len = 2.3f, Do = t => { moved.Add(new Vector4(t + 0.25f, 0.85f, 0f, -38f)); moved.Add(new Vector4(t + 1.1f, 0.95f, 0f, 38f)); Beam(t + 0.2f, t + 2f, 320f, 0.16f, u => Turn(t + 0.2f + u), u => Lamp(t + 0.2f + u)); Mend(t + 0.8f, 1); Mend(t + 1.5f, 1); },
                Body = "h .16 9 8 31,.24 10 8 28,2.05 10 8 28,2.3 8 5 27|g .2 94,2.05 94,2.3 44|b .2 4 4,2.05 4 4,2.3 8 12|y .2 -4,.5 -10,.8 14,1.1 24,1.4 2,1.7 -18,2 4,2.3 14|w .2 6,2.3 12|n .2 12,2.05 12,2.3 6|c .2 7,2.05 7,2.3 3"
                     + "|R .25 -9 10 0,.4 -8 4 5,.55 -9 8 0,.8 -9 12 0,.95 -8 6 5,1.1 -9 9 0,1.3 -9 14 5,1.5 -9 9 0,1.7 -9 5 0,1.85 -9 13 5,2 -9 9 0|L .25 10 -7 0,.5 9 -4 0,.65 9 -12 5,.8 10 -7 0,1.1 10 -5 0,1.4 9 -12 0,1.55 9 -3 5,1.7 10 -7 0,2 10 -7 0|e 2 0" } },
            { "gather", new Move { Name = "Gathering Light", Len = 2.05f, Do = t => Gather(t + 0.3f, t + 1.5f, 215f),
                Body = "h .14 4 6 24,.27 14 2 48,1.42 14 2 49,1.52 18 2 40,1.7 14 4 30,2.05 8 5 27|b .14 10 -6,.27 0 82,1.42 0 86,1.52 0 40,1.7 4 10,2.05 8 12|g .14 46,.27 46,1.52 44,2.05 44|y .14 20,.27 0,1.7 0,2.05 14|w .14 16,.27 0,1.7 0,2.05 12"
                     + "|n .14 18,.27 -12,.7 -8,1.42 -16,1.54 22,1.75 12,2.05 6|c .14 9,.27 1,1.42 0,1.54 11,1.75 8,2.05 3|R .18 -6 9 0,.27 -5 12 0,1.46 -5 12 0,1.54 10 9 0,1.75 10 9 0,1.95 -9 9 0|L .18 2 -8 0,.27 2 -12 0,1.46 2 -12 0,1.54 -9 -8 0,1.75 -9 -8 0,2.05 9 -7 0|e 2 0" } },
            { "wisp", new Move { Name = "Will-o'-Wisp", Len = 2.35f, Do = t => Wisp(t), Body = "h .14 4 6 24,.26 12 3 46,.42 12 3 46,.6 8 5 27,1.9 8 5 27,2.02 10 4 34,2.15 9 5 28,2.35 8 5 27|b .14 10 -6,.26 0 66,.42 0 66,.6 8 12,1.9 8 12,2.02 4 30,2.15 8 8,2.35 8 12|g .14 46,.26 42,.6 44,2.35 44"
                     + "|y .14 24,.26 -8,.42 -8,.6 14,2.35 14|n .14 18,.26 -8,.42 -6,.6 6,2.02 2,2.35 6|c .14 9,.26 0,.6 3,2.02 2,2.1 5,2.35 3|u .2 0,.28 4,.36 0|e 2 0" } },
        };

        /// The chain as proposed, and the Alts.
        static readonly Dictionary<string, string> Shows = new Dictionary<string, string> {
            { "chain", "sweep return halo slam" }, { "a-search", "search" }, { "a-wisp", "wisp" }, { "a-gather", "gather" }, { "a-stamp", "stamp" }, { "a-left", "left" }, { "a-throw", "throw" },
        };
        /// The chain builder's clips (HalMocks.Cuts).
        static readonly Dictionary<string, string> Cuts = new Dictionary<string, string> {
            { "c-sweep", "chain:0" }, { "c-return", "chain:1" }, { "c-halo", "chain:2" }, { "c-slam", "chain:3" }, { "c-cast", "sweep return cast:2" }, { "c-lift", "sweep return lift:2" }, { "c-onetwo", "sweep return onetwo:2" }, { "c-trip", "sweep return trip:2" }, { "c-kick", "sweep return kick:2" },
        };

        static readonly List<Vector2> feet = new List<Vector2>(), dark = new List<Vector2>(), bare = new List<Vector2>(); static float full;
        static bool In(List<Vector2> w, float t) { foreach (var v in w) if (t >= v.x && t < v.y) return true; return false; }
        /// Whether the iron foot is the end that strikes now; the lantern is out; its hands are empty.
        public static bool FootNow(float t) => In(feet, t); public static bool Dark(float t) => In(dark, t); public static bool Bare(float t) => In(bare, t);
        public static byte Radiance(float t) => (byte)(full < 0f ? 40 : t < full ? 100 : 0);

        public static LightMock Of(string id)
        {
            feet.Clear(); dark.Clear(); bare.Clear(); full = 0.45f; if (id[0] != 'a') full = -1f; End = 0f;
            var ids = Shows.TryGetValue(id, out var line) ? line : Cuts.TryGetValue(id, out var cut) ? cut : id; if (!Moves.ContainsKey(ids.Split(' ', ':')[0]) && !Shows.ContainsKey(ids.Split(' ', ':')[0])) throw new Exception("no such clip: " + id);
            friends = Friends.Select(p => new LightMock.Ally { Stand = V(p.x, p.y) }).ToList();
            var made = Build(id, Moves, Guards, new[] { "" }, new[] { Crowd }, Shows, Cuts); made.Allies.AddRange(friends); return made;
        }
        static List<LightMock.Ally> friends;

        // ---- What a move does (the rest: HalMocks) ----
        static void Foot(float a, float b) => feet.Add(new Vector2(a, b));
        static void Other(Action what) { End = 180f; what(); End = 0f; }
        /// Where the lantern is: from the body's keys, out of its turn (not its tip).
        static Vector3 Lamp(float t)
        {
            float y = body.At(9, t, 0f), b = y + body.At(3, t, 0f), e = body.At(4, t, 0f) * Mathf.Deg2Rad, x = body.At(0, t, 0f), s = body.At(1, t, 0f), far = 152f - body.At(5, t, 44f), c = Mathf.Cos(y * Mathf.Deg2Rad), n = Mathf.Sin(y * Mathf.Deg2Rad);
            return m.Base(t) + V(x * c - s * n + Mathf.Cos(b * Mathf.Deg2Rad) * Mathf.Cos(e) * far, x * n + s * c + Mathf.Sin(b * Mathf.Deg2Rad) * Mathf.Cos(e) * far, body.At(2, t, 0f) + body.At(12, t, 0f) + Mathf.Sin(e) * far) * 1.04f - V(0f, 0f, 1f);
        }
        static float Turn(float t) => (body.At(9, t, 0f) + body.At(3, t, 0f)) * Mathf.Deg2Rad;

        /// A mote of light from the lantern to each ally: a small heal (1 to 2), a big one (3 up).
        static void Mend(float t, int size)
        {
            Vector3 from = Lamp(t); for (int i = 0; i < 2; i++)
            {
                var a = friends[i]; float at = t + 0.03f * i, dur = 0.34f; a.Heals.Add(new LightMock.Heal { T = at + dur, Amount = 0.05f * size, Big = size > 2 });
                for (int k = 0; k < Mathf.Min(size, 3); k++) { float s = at + 0.035f * k; fx.Add((app, glow) => app.LkSpark(from, a.Stand, s, dur, size > 2 ? 1.3f : 1f, glow)); }
            }
        }
        static void Flare(float t, float r) => fx.Add((app, glow) => app.QsFlare(Lamp, t, r, glow));
        static void Boot(float t) => fx.Add((app, glow) => app.QsFlareAt(m.Base(t) + V(58f, 0f, 40f), t, 30f, false, glow));
        static void Tell(float a, float b, float x, float r) { Vector3 c = m.Base(b) + V(x, 0f); fx.Add((app, glow) => app.LkTelegraph(c, r, a, b, glow)); }

        /// A ring of light struck out of the floor: everyone in it thrown out from its middle (`still`: where it is now, not where the knight will be).
        static void Ring(float t, float x, float r, float push, float up, float stunned, float shake, bool still = false)
        {
            Vector3 c = (still ? m.Base(t - 0.37f) : m.Base(t)) + V(x, 0f); m.Slams.Add(new LightMock.Slam { T = t, At = c, R = r, Shake = shake, Stop = 0.09f });
            foreach (int k in Ordered(t)) { Vector3 d = m.Foes[k].At(t) - c; d.z = 0f; float l = d.magnitude; if (l > r + 10f) continue; float at = t + 0.002f + 0.0006f * l, near = 1f - 0.45f * l / r; Hit(k, at, Mathf.Atan2(d.y, d.x), 1f, 0.005f, 1f); Blow(k, at, (d / Mathf.Max(1f, l)) * (push * near), up * near, 0.48f, stunned); }
        }
        /// The Halo: a line of light drawn on the floor by the lantern, which flares once it meets itself.
        static void Circle(float a, float b, float r)
        {
            float g0 = Bearing(a); var f = m.Floor; m.Floor = app => { f(app); app.QsCircle(m.Base(b), r, a, b, g0, Bearing); }; fx.Add((app, glow) => app.QsHalo(m.Base(b), r, b, glow));
        }
        /// A shot on its way in at `y`, batted back where it came from.
        static void Bat(float t, float y)
        {
            Vector3 b = m.Base(t) + V(116f, y, 30f), a = b + V(330f, y * 0.7f); float from = Mathf.Max(0f, t - 0.42f); a = b + (a - b) * ((t - from) / 0.42f);
            m.Shots.Add(new LightMock.Shot_ { From = from, To = t, A = a, B = b }); m.Hits.Add(new LightMock.Hit { T = t, At = b, Size = 0.5f, Dir = 0f, Stop = 0f, Shake = 0f }); fx.Add((app, glow) => app.QsOrb(b, b + V(340f, -y * 0.9f), t, t + 0.3f, 0f, 4.5f, glow));
        }
        /// The Ember Cast: a ball of its light flicked off the lantern; it bursts where it comes down.
        static void Lob(float a, float b, float x, float r)
        {
            Vector3 from = Lamp(a), to = m.Base(b) + V(x, 4f, 6f); Tell(a, b, x, r); fx.Add((app, glow) => app.QsOrb(from, to, a, b, 46f, 8f, glow)); Ring(b, x, r, 30f, 20f, 0.5f, 7f);
        }
        /// The flame left hanging where the knight was.
        static void Ember(float a, float b, float x) { Vector3 c = m.Base(a) + V(x, 0f, 42f), from = Lamp(a); fx.Add((app, glow) => app.QsEmber(from, c, a, b, glow)); }
        static void Poke(float t, float r, float z) => fx.Add((app, glow) => app.HqStab(m.Base(t) + V(62f, 2f, z), m.Base(t) + V(r, 0f, z - 2f), t, glow));

        /// The staff thrown, turning flat: out through them, round behind by both allies, and back to the hand. It hits who it gets to once, and heals the allies it passes.
        static void Hurl(float a, float b)
        {
            bare.Add(new Vector2(a, b)); Vector3 o = m.Base(a); var way = new[] { V(30f, 0f), V(112f, 52f), V(206f, 16f), V(150f, -44f), V(40f, -84f), V(-92f, -74f), V(-128f, 0f), V(-84f, 72f), V(8f, 34f) }; int n = way.Length - 1;
            Func<float, Vector3> at = t => { float u = Mathf.Clamp01((t - a) / (b - a)) * n; int i = Mathf.Min((int)u, n - 1); u -= i; Vector3 p = way[i], q = way[i + 1], p0 = way[Mathf.Max(0, i - 1)], q1 = way[Mathf.Min(n, i + 2)]; return o + 0.5f * (2f * p + (q - p0) * u + (2f * p0 - 5f * p + 4f * q - q1) * (u * u) + (3f * p - p0 - 3f * q + q1) * (u * u * u)) + V(0f, 0f, 30f); };
            Func<float, float> turn = t => -20f - 1780f * Mathf.Clamp01((t - a) / (b - a)); fx.Add((app, glow) => app.QsThrown(at, turn, a, b, glow));
            Func<Func<float, Vector3>, float> near = who => { float best = 1e9f, when = -1f; for (float t = a; t < b; t += 0.004f) { Vector3 d = who(t) - at(t); d.z = 0f; if (d.magnitude < best) { best = d.magnitude; when = t; } } return best < 70f ? when : -1f; };
            foreach (int k in Enumerable.Range(0, m.Foes.Count)) { float when = near(m.Foes[k].At); if (when < 0f) continue; Vector3 go = (at(when + 0.01f) - at(when - 0.01f)).normalized; Hit(k, when, Mathf.Atan2(go.y, go.x), 1.1f, 0.01f, 2.5f); Blow(k, when, go * 14f, 10f, 0.3f, 0.5f); }
            foreach (var f in friends) { float when = near(t => f.Stand); if (when > 0f) { f.Heals.Add(new LightMock.Heal { T = when, Amount = 0.2f, Big = true }); var c = f.Stand; fx.Add((app, glow) => app.QsFlareAt(c + V(0f, 0f, 40f), when, 34f, true, glow)); } }
        }
        /// The Gathering Light: a thread to everyone near, their light drawn up into the lantern and out to the allies; then all that's left of it let go at once.
        static void Gather(float a, float b, float r)
        {
            var near = Ordered(a).Where(k => { Vector3 d = m.Foes[k].Stand - m.Base(a); return d.magnitude < r; }).ToList(); int n = 0;
            foreach (int k in near) { var f = m.Foes[k]; float s = a + 0.03f * n++; fx.Add((app, glow) => app.QsThread(t => f.At(t) + V(0f, 0f, 26f), Lamp, s, b, 1, glow)); for (float t = s + 0.12f; t < b; t += 0.2f) { f.Struck.Add(t); f.Blows.Add(new LightMock.Blow { T = t, Dur = 0.16f, Go = V(-1.2f, 0f), Up = 2f }); ends[k] += V(-1.2f, 0f); } }
            foreach (var who in friends) { var c = who.Stand + V(0f, 0f, 40f); fx.Add((app, glow) => app.QsThread(Lamp, t => c, a + 0.2f, b, 2, glow)); for (float t = a + 0.35f; t < b; t += 0.3f) who.Heals.Add(new LightMock.Heal { T = t, Amount = 0.05f }); }
            fx.Add((app, glow) => app.QsSwell(Lamp, a, b, glow)); Flare(b, 60f); m.Hits.Add(new LightMock.Hit { T = b, At = V(-9000f, 0f), Size = 0.01f, Stop = 0.07f, Shake = 8f });
            n = 0; foreach (int k in near) { float t = b + 0.004f * n++; Vector3 d = m.Foes[k].At(b) - m.Base(b); d.z = 0f; Hit(k, t, Mathf.Atan2(d.y, d.x), 1.2f, 0.004f, 0.5f); Blow(k, t, d.normalized * 30f, 16f, 0.42f, 0.5f); }
            Mend(b + 0.03f, 4);
        }
        /// A beam of the lantern's light from `a` to `b` s, `half` rad to a side, along `aim` and out of `lamp` (s since it lit): whoever stands in it burns.
        static void Beam(float a, float b, float far, float half, Func<float, float> aim, Func<float, Vector3> lamp)
        {
            fx.Add((app, glow) => app.QsBeam(lamp(LkT() - a), aim(LkT() - a), far, half, a, b, glow));
            for (float t = a + 0.08f; t < b; t += 0.2f) foreach (int k in Enumerable.Range(0, m.Foes.Count))
            {
                Vector3 d = m.Foes[k].At(t) - m.Base(t); d.z = 0f; float off = Mathf.Atan2(d.y, d.x) - aim(t - a); if (Mathf.Abs(off) > half + 9f / d.magnitude || d.magnitude > far || d.magnitude < V(lamp(t - a).x - m.Base(t).x, lamp(t - a).y - m.Base(t).y).magnitude - 14f) continue;
                m.Foes[k].Struck.Add(t); Vector3 o = d.normalized; m.Foes[k].Blows.Add(new LightMock.Blow { T = t, Dur = 0.2f, Go = o * 2.5f, Up = 1f }); ends[k] += o * 2.5f; float s = t; var f = m.Foes[k]; fx.Add((app, glow) => app.QsBurn(f, s, glow));
            }
        }
        static float LkT() => ArenaApp.LkT;

        /// The Wisp: the flame let out of the lantern, from one enemy to the next, on to the allies and home.
        static void Wisp(float t)
        {
            dark.Add(new Vector2(t + 0.3f, t + 2f)); var pts = new List<KeyValuePair<float, Func<Vector3>>>(); Action<float, Func<Vector3>> go = (at, p) => pts.Add(new KeyValuePair<float, Func<Vector3>>(t + at, p)); Vector3 up = Lamp(t + 0.3f), back = Lamp(t + 2f);
            go(0.3f, () => up); go(0.42f, () => up + V(4f, 0f, 16f)); float s = 0.62f; foreach (int k in new[] { 1, 3, 6, 7, 4 }) { float at = t + s; Vector3 p = m.Foes[k].At(at) + V(0f, 0f, 30f); go(s, () => p); Hit(k, at, 1.57f, 1.1f, 0.02f, 3f); Blow(k, at, V(4f, 0f), 9f, 0.3f, 0.5f); s += 0.17f; }
            for (int i = 1; i >= 0; i--) { var a = friends[i]; a.Heals.Add(new LightMock.Heal { T = t + s + 0.06f, Amount = 0.2f, Big = true }); go(s + 0.06f, () => a.Stand + V(0f, 0f, 46f)); s += 0.2f; }
            go(2f, () => back); fx.Add((app, glow) => app.QsWisp(pts, glow));
        }
    }

    public partial class ArenaApp
    {
        static KmSet qsSet; static LightMock qsOf; static readonly object qsLamp = new object(), qsFoot = new object();
        static readonly Rgba QsSteel = new Rgba(0.78f, 0.9f, 1f);
        static bool QsOn(Player p) => LkNow != null && p != null && p.Weapon != null && p.Weapon.Id == WeaponId.Quarterstaff;
        static bool QsFootNow => LkNow != null && StaffMocks.FootNow(LkT);
        /// Off the floor with the knight, the staff still reaches down to it.
        static float QsUp(float[] v) => LkNow == null ? 0f : v[KtUp];

        /// The Quarterstaff's clips while the mockup plays: the whole list as one move. Gold behind the lantern, steel behind the iron foot.
        static KmSet QsSets(Player p)
        {
            if (!QsOn(p)) return null;
            if (qsOf != LkNow) { qsOf = LkNow; qsSet = new KmSet("c 0 3|n 0 6|w 0 12|R 0 -9 9|L 0 9 -7", "!" + LkNow.Body) { Slip = 16f, Wide = 46f, Light = LkWarm, Deep = LkDeep, Rare = QsSteel }; }
            return qsSet;
        }
        static bool QsMove(ref KmMove o) { if (LkNow == null) return false; o.Clip = 1; o.T = LkT; o.By = QsFootNow ? qsFoot : qsLamp; o.Rare = QsFootNow; o.Into = 0.001f; return true; }

        /// The staff flat ahead, both hands on it: the clip has the rest.
        bool QsHold(Player p)
        {
            if (!QsOn(p) || p.Downed) return false; if (!WpPose(p.Disp, 1f, "Quarterstaff", p)) return true;
            V2 dir = V2.FromAngle(p.Aim), foot = p.Disp - dir * 50f, top = foot + dir * StaffLength; float no = StaffMocks.Bare(LkT) ? 0.001f : 1f; bool lit = !StaffMocks.Dark(LkT); int from = wpItems.Count;
            WpAdd("Quarterstaff", foot, dir); wpHot = (lit ? StaffCold.Mix(StaffHot, 0.7f) : StaffCold.Darkened(0.5f)).WithAlpha(1f); WpAdd("StaffLantern", top, dir, 1.05f); if (lit) WpAdd("StaffFlame", top, dir, 1.15f); wpHot = default(Rgba);
            if (no < 1f) for (int i = from; i < wpItems.Count; i++) { var it = wpItems[i]; it.Px = no; wpItems[i] = it; }
            WpArms(p.Disp + dir * 14f, p.Disp + dir * 42f, dir); WpDone(); return true;
        }

        // ---- Light ----
        void QsGlare(Vector3 w, float r, float k, bool gold, bool glow)
        {
            V2 c = new V2(w.x, w.y); Rgba a = gold ? LkGold : QsSteel; EfBegin(c, w.z);
            if (glow) EfPuff(c, w.z, r * 1.5f * k, a.WithAlpha(0.6f * k));
            else for (int i = 0; i < 6; i++) { float g = i * MathX.Pi / 3f + 0.3f, l = r * (i % 2 == 0 ? 1f : 0.6f) * (1.25f - 0.25f * k); Vector3 d = new Vector3(Mathf.Cos(g), 0f, Mathf.Sin(g)); EfBar(w + d * (l * 0.15f), w + d * l, 5f * k, 0.3f, LkWhite.WithAlpha(0.9f * k), a.WithAlpha(0f)); }
            EfEnd();
        }
        public void QsFlare(Func<float, Vector3> at, float t, float r, bool glow) { float a = LkAge(t); if (a >= 0f && a < 0.28f) QsGlare(LkAt(at(LkT)), r, 1f - a / 0.28f, true, glow); }
        public void QsFlareAt(Vector3 at, float t, float r, bool gold, bool glow) { float a = LkAge(t); if (a >= 0f && a < 0.24f) QsGlare(LkAt(at), r, 1f - a / 0.24f, gold, glow); }

        void QsBall(Vector3 w, float r, bool glow)
        {
            V2 c = new V2(w.x, w.y); EfBegin(c, w.z); if (glow) EfPuff(c, w.z, r * 3.6f, LkGold.WithAlpha(0.6f)); else { EfBall(c, w.z, r, LkGold, 14); EfBall(c, w.z + 0.8f, r * 0.62f, LkWhite, 12); } EfEnd();
        }
        void QsTail(Func<float, Vector3> at, float u, float step, int n, float r, bool glow)
        {
            Vector3 was = LkAt(at(u)); EfBegin(new V2(was.x, was.y), was.z);
            for (int i = 1; i <= n; i++) { float v = u - step * i; if (v < 0f) break; Vector3 q = LkAt(at(v)); float k = 1f - i / (n + 1f); EfBar(was, q, r * (glow ? 3.2f : 1.5f) * k, r * (glow ? 2.8f : 1.3f) * k, LkGold.WithAlpha((glow ? 0.3f : 0.75f) * k), LkGold.WithAlpha((glow ? 0.25f : 0.6f) * k)); was = q; }
            EfEnd();
        }
        /// A ball of light from one place to another, over an arc `high` px up.
        public void QsOrb(Vector3 from, Vector3 to, float a, float b, float high, float r, bool glow)
        {
            float u = (LkT - a) / (b - a); if (u < 0f || u >= 1f) return; Func<float, Vector3> at = v => Vector3.Lerp(from, to, v) + new Vector3(0f, 0f, high * Mathf.Sin(MathX.Pi * v)); QsTail(at, u, 0.05f, 7, r, glow); QsBall(LkAt(at(u)), r, glow);
        }
        public void QsEmber(Vector3 from, Vector3 to, float a, float b, bool glow)
        {
            if (LkT < a || LkT >= b) return; float u = (LkT - a) / (b - a), s = Mathf.Clamp01(u * 3f), r = 7f + 9f * u * u + 1.5f * Mathf.Sin(LkReal * (30f + 40f * u)); Vector3 w = LkAt(Vector3.Lerp(from, to, s * s * (3f - 2f * s))); QsBall(w, r, glow); V2 c = new V2(w.x, w.y); EfBegin(c, 4f);
            if (!glow) { EfWave(c, 112f * (1f - 0.75f * u), 5f, LkGold.WithAlpha(0.3f + 0.5f * u)); for (int i = 0; i < 8; i++) { float v = Mathf.Repeat(LkReal * 1.7f + i * 0.37f, 1f), g = i * 2.4f; EfBall(c + V2.FromAngle(g) * (46f * (1f - v)), w.z * v + 6f, 2f * v, LkWarm.WithAlpha(v), 6); } } EfEnd();
        }
        public void QsWisp(List<KeyValuePair<float, Func<Vector3>>> pts, bool glow)
        {
            float a = pts[0].Key, b = pts[pts.Count - 1].Key; if (LkT < a || LkT >= b) return;
            Func<float, Vector3> at = t => { int i = 0; while (i + 2 < pts.Count && t >= pts[i + 1].Key) i++; float u = Mathf.Clamp01((t - pts[i].Key) / (pts[i + 1].Key - pts[i].Key)); Vector3 p = pts[i].Value(), q = pts[i + 1].Value(), d = q - p; return Vector3.Lerp(p, q, u * u * (3f - 2f * u)) + new Vector3(-d.y, d.x, 0f) * (0.2f * (i % 2 == 0 ? 1f : -1f) * Mathf.Sin(MathX.Pi * u)) + new Vector3(0f, 0f, 14f * Mathf.Sin(MathX.Pi * u)); };
            QsTail(s => at(a + s), LkT - a, 0.016f, 14, 6f, glow); QsBall(LkAt(at(LkT)), 7.5f + Mathf.Sin(LkReal * 30f), glow);
        }
        /// A thread of light from one to the other, slack and swaying, beads of it running along (`to` the end).
        public void QsThread(Func<float, Vector3> from, Func<float, Vector3> to, float a, float b, float size, bool glow)
        {
            float age = LkT - a; if (age < 0f || LkT >= b + 0.12f) return; float grow = KnUp(Mathf.Clamp01(age / 0.14f)), fade = 1f - Mathf.Clamp01((LkT - b) / 0.12f); Vector3 p = from(LkT), q = to(LkT), d = q - p, s = new Vector3(-d.y, d.x, 0f).normalized; const int N = 16;
            Func<float, Vector3> at = u => LkAt(Vector3.Lerp(p, q, u) + (new Vector3(0f, 0f, -14f) + s * (9f * Mathf.Sin(LkReal * 9f + p.y + u * 5f))) * Mathf.Sin(MathX.Pi * u)); Vector3 was = at(0f); EfBegin(Lk2(was), was.z);
            for (int i = 1; i <= N * grow; i++) { Vector3 w = at(i / (float)N); if (glow) EfBar(was, w, 9f * size, 9f * size, LkGold.WithAlpha(0.22f * fade), LkGold.WithAlpha(0.22f * fade)); else { EfBar(was, w, 3.4f * size, 3.4f * size, LkGold.WithAlpha(0.6f * fade), LkGold.WithAlpha(0.6f * fade)); EfBar(was, w, 1.2f * size, 1.2f * size, LkWhite.WithAlpha(0.9f * fade), LkWhite.WithAlpha(0.9f * fade)); } was = w; }
            if (!glow) for (int i = 0; i < 3; i++) { float u = Mathf.Repeat(LkReal * 2.2f + i / 3f + p.y * 0.013f, 1f); if (u > grow) continue; Vector3 w = at(u); EfBall(Lk2(w), w.z, 2.4f + 1.1f * size, LkWarm.WithAlpha(fade), 8); } EfEnd();
        }
        /// The lantern filling up.
        public void QsSwell(Func<float, Vector3> at, float a, float b, bool glow) { if (LkT < a || LkT >= b) return; float u = (LkT - a) / (b - a); QsBall(LkAt(at(LkT)), 8f + 10f * u + 1.2f * Mathf.Sin(LkReal * 40f), glow); QsGlare(LkAt(at(LkT)), 22f + 30f * u, 0.5f + 0.4f * u, true, glow); }

        /// The staff in the air, its lantern's light drawn round after it.
        public void QsThrown(Func<float, Vector3> at, Func<float, float> turn, float a, float b, bool glow)
        {
            if (LkT < a || LkT >= b) return; Func<float, float, Vector3> end = (t, r) => { float g = turn(t) * Mathf.Deg2Rad; return at(t) + new Vector3(Mathf.Cos(g) * r, Mathf.Sin(g) * r, 0f); };
            if (!glow)
            {
                float g = turn(LkT) * Mathf.Deg2Rad; Vector3 c = LkAt(at(LkT)); V2 d = V2.FromAngle(g), mid = new V2(c.x, c.y), foot = mid - d * (StaffLength / 2f), top = foot + d * StaffLength;
                WpLoose("Quarterstaff", foot, g, c.z); wpHot = StaffCold.Mix(StaffHot, 0.7f).WithAlpha(1f); WpLoose("StaffLantern", top, g, c.z, 1f, 1.05f, 0f, 0f, "StaffFlame", 0f, null, StaffHot.WithAlpha(1f)); wpHot = default(Rgba);
            }
            for (int s = 0; s < 2; s++)
            {
                Vector3 was = LkAt(end(LkT, s == 0 ? 78f : -84f)); EfBegin(new V2(was.x, was.y), was.z);
                for (int i = 1; i <= 16; i++) { float t = LkT - 0.006f * i; if (t < a) break; float k = 1f - i / 17f; Vector3 q = LkAt(end(t, s == 0 ? 78f : -84f)); Rgba col = s == 0 ? LkGold : QsSteel; EfBar(was, q, (glow ? 15f : 7f) * k, (glow ? 15f : 7f) * k, col.WithAlpha((glow ? 0.25f : 0.7f) * k), col.WithAlpha((glow ? 0.25f : 0.65f) * k)); was = q; }
                EfEnd();
            }
        }
        /// The Halo's line on the floor, as far round as the lantern has been.
        public void QsCircle(Vector3 px, float r, float a, float b, float g0, Func<float, float> bearing)
        {
            if (LkT < a || LkAge(b) > 0.55f) return; V2 c = Lk2(LkAt(px)); float to = bearing(Mathf.Min(LkT, b)), fade = LkT < b ? 1f : 1f - Mathf.Clamp01(LkAge(b) / 0.55f), turn = Mathf.Clamp(to - g0, 0f, 360f); int n = Mathf.Max(1, Mathf.CeilToInt(turn / 7f)); V2 was = c + V2.FromAngle(g0 * Mathf.Deg2Rad) * r;
            for (int i = 1; i <= n; i++) { V2 q = c + V2.FromAngle((g0 + turn * i / n) * Mathf.Deg2Rad) * r; Line(was, q, 13f, LkDeep.WithAlpha(0.35f * fade)); Line(was, q, 6f, LkGold.WithAlpha(0.85f * fade)); Line(was, q, 2.4f, LkWhite.WithAlpha(0.95f * fade)); was = q; }
            if (LkT >= b) GradDisc(c, r, LkGold.WithAlpha(0.1f * fade), LkGold.WithAlpha(0.34f * fade), 40);
        }
        public void QsHalo(Vector3 px, float r, float t, bool glow)
        {
            float a = LkAge(t); if (a < 0f || a > 0.5f) return; V2 c = Lk2(LkAt(px)); float u = a / 0.5f, k = 1f - u; EfBegin(c, 10f); EfWave(c, r, (glow ? 30f : 14f) * k, LkGold.WithAlpha((glow ? 0.5f : 0.7f) * k));
            if (!glow) for (int i = 0; i < 40; i++) { float g = i * MathX.Tau / 40f, z = (34f + 20f * EfNoise(i * 7)) * KnUp(u); Vector3 p = new Vector3(c.X + Mathf.Cos(g) * r, c.Y + Mathf.Sin(g) * r, 2f); EfBar(p, p + new Vector3(0f, 0f, z), 5f * k, 0.4f, LkGold.WithAlpha(0.75f * k), LkWarm.WithAlpha(0f)); }
            EfEnd();
        }
        /// The beam: out of the lantern and down onto the floor ahead.
        public void QsBeam(Vector3 lamp, float aim, float far, float half, float a, float b, bool glow)
        {
            if (LkT < a || LkT >= b + 0.15f) return; float k = Mathf.Clamp01((LkT - a) / 0.1f) * (1f - Mathf.Clamp01((LkT - b) / 0.15f)), flick = 0.93f + 0.07f * Mathf.Sin(LkReal * 47f) * Mathf.Sin(LkReal * 19f); Vector3 o = LkNow.Base(LkT), p = LkAt(lamp);
            Vector3 d = new Vector3(Mathf.Cos(aim), Mathf.Sin(aim), 0f), q = LkAt(o + d * far + new Vector3(0f, 0f, 14f)); V2 c = Lk2(p), s = new V2(-d.y, d.x); EfBegin(c, p.z); float wide = 2f * far * Mathf.Tan(half);
            for (int i = 0; i < 3; i++) { float w = i == 0 ? 1.35f : i == 1 ? 0.9f : 0.34f, v = (i == 0 ? 0.16f : i == 1 ? 0.3f : 0.6f) * k * flick * (glow ? 0.8f : 1f); EfBar(p, q, 12f * w, wide * w, (i == 2 ? LkWhite : LkWarm).WithAlpha(v), LkGold.WithAlpha(v * 0.12f)); }
            if (!glow) for (int i = 0; i < 26; i++) { float f = Mathf.Repeat(LkReal * (0.5f + 0.3f * Mathf.Abs(EfNoise(i * 3))) + i * 0.381f, 1f); Vector3 w = Vector3.Lerp(p, q, f); float side = EfNoise(i * 11) * wide * 0.42f * f; EfBall(new V2(w.x + s.X * side, w.y + s.Y * side), w.z + 5f, 1.8f, LkWarm.WithAlpha(0.8f * k * Mathf.Sin(MathX.Pi * f)), 6); }
            EfEnd(); QsGlare(p, 34f * (0.9f + 0.1f * flick), 0.85f * k, true, glow);
        }
        public void QsBurn(LightMock.Foe f, float t, bool glow)
        {
            float a = LkAge(t); if (a < 0f || a > 0.32f) return; Vector3 w = LkAt(f.At(LkT)); V2 c = new V2(w.x, w.y); EfBegin(c, 16f);
            for (int i = 0; i < 6; i++) { float v = a / 0.32f; V2 q = c + V2.FromAngle(i * 2.4f + t * 31f) * (9f * (1f - v * 0.5f)); float z = 8f + 40f * v + 6f * i * 0.5f; if (glow) EfPuff(q, z, 9f * (1f - v), LkDeep.WithAlpha(0.45f * (1f - v))); else EfBall(q, z, 3.2f * (1f - v), LkGold.Mix(LkRed, v), 6); } EfEnd();
        }
    }
}
