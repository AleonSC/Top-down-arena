using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// TWINCLIP=<every> (GPU=1 VIEW=3d; twin.sh runs it and makes the videos): the Twin Blades' rework mockup (Views/Models/TwinMoves.cs, Docs/TwinBlades3D.md): each
// move by itself on three grunts (<name>-m01-000.gpu, ...; .cut: the frame the next move may start on), then Twin Fang following the cursor through them at each spin (<name>-f0-..: today's; f1, f2 faster), and now: today's chain.
// TWINONLY=m01,f1: only those. TWINZOOM (4.2).
static partial class Shot {
  class TwinHit { public float T, Reach, Arc, Half, Dmg, Launch, Pull; public bool Heavy, Ring; public int Waves; }
  class TwinMove { public string Name; public float Next, Fwd, F0, F1, End; public TwinHit[] Hits; }
  static TwinHit TH(float t, float dmg, float reach = 92f, float arc = 150f, float half = 0f, float launch = 0f, float pull = 0f, bool heavy = false, int waves = 0, bool ring = false) =>
    new TwinHit { T = t, Dmg = dmg, Reach = reach, Arc = arc, Half = half, Launch = launch, Pull = pull, Heavy = heavy, Waves = waves, Ring = ring };
  static TwinMove[] TwinMoves() => new[] {
    new TwinMove { Name = "Cross Draw", Next = .2f, Fwd = 14f, F0 = .04f, F1 = .13f, End = .38f, Hits = new[] { TH(.095f, 10f), TH(.12f, 10f) } },
    new TwinMove { Name = "Rise and Fall", Next = .36f, Fwd = 24f, F0 = .03f, F1 = .27f, End = .5f, Hits = new[] { TH(.09f, 16f), TH(.24f, 16f) } },
    new TwinMove { Name = "Low Reaper", Next = .36f, Fwd = 16f, F0 = .06f, F1 = .3f, End = .56f, Hits = new[] { TH(.22f, 22f, 96f, 360f, launch: .4f) } },
    new TwinMove { Name = "Needle Rush", Next = .32f, Fwd = 96f, F0 = .08f, F1 = .22f, End = .5f, Hits = new[] { TH(.11f, 14f, 130f, 0f, 26f), TH(.24f, 14f, 80f, 360f) } },
    new TwinMove { Name = "Scissor", Next = .28f, Fwd = 10f, F0 = .1f, F1 = .18f, End = .48f, Hits = new[] { TH(.15f, 26f, 110f, 170f, pull: 26f) } },
    new TwinMove { Name = "Butterfly", Next = .48f, Fwd = 40f, F0 = .08f, F1 = .44f, End = .64f, Hits = new[] { TH(.19f, 14f, 96f, 360f), TH(.35f, 14f, 96f, 360f) } },
    new TwinMove { Name = "Saw Wheel", Next = .48f, Fwd = 120f, F0 = .09f, F1 = .42f, End = .72f, Hits = new[] { TH(.16f, 10f, 92f, 0f, 34f), TH(.25f, 10f, 70f, 0f, 44f), TH(.4f, 10f, 80f, 140f) } },
    new TwinMove { Name = "Rising Spiral", Next = .46f, Fwd = 22f, F0 = .06f, F1 = .3f, End = .66f, Hits = new[] { TH(.17f, 14f, 92f, 360f, launch: .7f), TH(.32f, 14f, 92f, 360f) } },
    new TwinMove { Name = "Crescent Shear", Next = .52f, Fwd = 18f, F0 = .19f, F1 = .28f, End = .62f, Hits = new[] { TH(.25f, 44f, 100f, 200f, heavy: true, waves: 1) } },
    new TwinMove { Name = "Moonfall", Next = .68f, Fwd = 62f, F0 = .1f, F1 = .48f, End = .9f, Hits = new[] { TH(.5f, 60f, 100f, 360f, launch: .5f, heavy: true, ring: true) } },
    new TwinMove { Name = "Thousand Cuts", Next = .88f, Fwd = 14f, F0 = .06f, F1 = .7f, End = 1.08f, Hits = Enumerable.Range(0, 8).Select(i => TH(.085f + i * .065f, 8f)).Concat(new[] { TH(.7f, 24f, 96f, 180f, heavy: true) }).ToArray() },
    new TwinMove { Name = "Tempest", Next = .78f, Fwd = 44f, F0 = .12f, F1 = .66f, End = 1.02f, Hits = Enumerable.Range(0, 6).Select(i => TH(.17f + i * .085f, 9f, 110f, 360f, pull: 14f)).Concat(new[] { TH(.68f, 20f, 110f, 360f, heavy: true) }).ToArray() },
  };
  static bool TwinClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("TWINCLIP"); if (env == null) return false;
    int every = int.Parse(env); var only = Environment.GetEnvironmentVariable("TWINONLY")?.Split(',');
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance, stat = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
    float zoom = float.Parse(Environment.GetEnvironmentVariable("TWINZOOM") ?? "4.2", System.Globalization.CultureInfo.InvariantCulture);
    var g = host.Game; g.Bot = false; var w = Defs.WeaponOf(WeaponId.TwinBlades); V2 home = new V2(700f, 450f), mid = home + new V2(64f, 0f);
    Action<string, object> set = (k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v), sset = (k, v) => typeof(ArenaApp).GetField(k, stat).SetValue(null, v);
    Func<float> clock = () => (float)typeof(ArenaApp).GetField("juiceClock", f2).GetValue(app);
    var twinSwing = typeof(Game).GetMethod("TwinSwing", inst); var moves = TwinMoves();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; Input.mousePosition = new Vector3(640f, 360f, 0f);
    foreach (var p in g.Players.Values) if (p != me) p.Pos = p.Disp = new V2(150f, 820f);
    Action<int, string> play = (index, tag) => {  // index: a move, or -1 - n: Twin Fang at spin n
      if (only != null && !only.Contains(tag)) return;
      g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
      typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
      me.Kit = w.Kit; me.Role = w.Role; me.Def = Defs.Get(w.Role); me.Weapon = w; me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f; me.FireCd = 0f; me.Combo = 0; me.FangCd = 0f;
      typeof(Game).GetField("fangLocalCd", inst).SetValue(g, 0f);
      var foes = new Dictionary<Enemy, V2>(); bool fang = index < 0 && index > -9, today = index == -9; int spin = -1 - index;
      Action<V2, EnemyType> put = (at, type) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; foes[e] = at; };
      foreach (var at in fang ? new[] { new V2(130f, -34f), new V2(165f, 30f), new V2(100f, 40f) } : new[] { new V2(60f, -40f), new V2(76f, 0f), new V2(60f, 40f) }) put(home + at, EnemyType.Grunt);
      put(new V2(1500f, 80f), EnemyType.Brute);  // (the wave goes on)
      sset("tmMove", 0); sset("tmAt", -99f); sset("TmSpin", fang ? new[] { 1f, 1.5f, 2f }[spin] : 1f); Game.FangRehit = fang ? new[] { .2f, .2f / 1.5f, .1f }[spin] : .2f;
      if (today || fang && spin == 0) sset("tmMove", -1);  // (as it is today)
      var m = index < 0 ? null : moves[index]; int next = 0, n = 0, cut = 0, total = fang ? 204 : today ? 126 : 9 + (int)Math.Ceiling((m.End + .3f) * 60f); float went = 0f; bool thrown = false; var steps = new List<string>(); V2 aimAt = home + new V2(130f, 0f);
      sset("tmReach", m == null ? 0f : m.Hits.Any(h => h.Half > 0f || h.Ring) ? 0f : m.Hits.Max(h => h.Reach));
      for (int i = -24; i < total; i++) {
        g.State = MatchState.Fighting; me.InvulnT = 0f; me.Hp = me.MaxHp; me.Flash = 0f;
        foreach (var id in g.Enemies.Keys.ToList()) if (!foes.ContainsKey(g.Enemies[id])) g.Enemies.Remove(id);
        foreach (var e in foes.Keys) { e.FireT = 99f; e.Hp = e.MaxHp; if (!Game.Airborne(e)) e.Pos += (foes[e] - e.Pos) * 0.04f; }
        if (fang) { float a = Math.Max(0, i - 20) / 60f * 2.6f; aimAt = home + new V2(132f + 34f * (float)Math.Cos(a), 40f * (float)Math.Sin(a)); if (i == 8) thrown = true; else thrown = false; }
        else if (today) { }
        else if (i == 8) { sset("tmMove", index + 1); sset("tmAt", clock()); }
        else if (i > 8) {
          float s = clock() - (float)typeof(ArenaApp).GetField("tmAt", stat).GetValue(null), k = Mathf.Clamp01((s - m.F0) / (m.F1 - m.F0)); k = k * k * (3f - 2f * k); me.Pos += new V2(m.Fwd * k - went, 0f); went = m.Fwd * k; if (cut == 0 && s >= m.Next) cut = i;
          for (; next < m.Hits.Length && s >= m.Hits[next].T - .004f; next++) {
            var h = m.Hits[next]; var sw = (Swing)twinSwing.Invoke(g, new object[] { me, 0f, h.Reach, h.Arc, h.Dmg, 0f, Sfx.None, h.Heavy ? 5 : 4 }); sw.HalfWidth = h.Half; sw.Launch = h.Launch; sw.Heavy = h.Heavy; sw.Waves = h.Waves; sw.WaveDmg = 30f;
            if (h.Pull > 0f) { sw.NoKnock = true; foreach (var e in foes.Keys) { V2 to = me.Pos + new V2(44f, 0f) - e.Pos; if (to.Length < 160f && to.Length > 1f) e.Pos += to.Normalized() * Math.Min(h.Pull, to.Length * .6f); } }
            if (h.Ring) typeof(Game).GetMethod("AddFx", inst, null, new[] { typeof(FxKind), typeof(V2), typeof(Rgba), typeof(float), typeof(float) }, null).Invoke(g, new object[] { FxKind.Ring, me.Pos + new V2(14f, 0f), Game.TwinMoon, h.Reach, .35f });
          }
        }
        HostInput = () => new PlayerInput { AimAt = fang ? aimAt : me.Pos + new V2(220f, 0f), WeaponAction = thrown, Fire = today && i >= 8 && i < 96 };
        Step(host); me.Disp = me.Pos; me.Flash = 0f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear();
        Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
        set("camZoom", fang ? zoom * .72f : zoom); set("camFocus", home + new V2(fang ? 80f : today ? 70f : 46f + went * .5f, -4f)); set("trauma", 0f);
        if (i >= 0 && i % every == 0) { GpuRecord(name + "-" + tag + "-" + n++.ToString("000"), true, frame); steps.Add(""); }
        else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
        GL.Tris.Clear(); GUI.Log.Clear();
      }
      File.WriteAllLines(name + "-" + tag + ".steps", steps); File.WriteAllText(name + "-" + tag + ".log", ""); if (m != null) File.WriteAllText(name + "-" + tag + ".cut", tag + " " + cut + " " + n);
    };
    for (int i = 0; i < moves.Length; i++) play(i, "m" + (i + 1).ToString("00"));
    for (int i = 0; i < 3; i++) play(-1 - i, "f" + i);
    play(-9, "now");
    Environment.Exit(0); return true;
  }
}
