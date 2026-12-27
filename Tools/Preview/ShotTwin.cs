using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// TWINCLIP=<every> (GPU=1 VIEW=3d; twin.sh runs it and makes the videos): the Twin Blades (Views/Models/TwinMoves.cs) played through the real game on three grunts:
// <name>-chain-000.gpu, ...: the Crescent Waltz with the button held; <name>-fang-..: Twin Fang following the cursor through them; <name>-parry-..: the chain cut short by a parry.
// TWINONLY=chain,fang: only those. TWINZOOM (4.2).
static partial class Shot {
  static bool TwinClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("TWINCLIP"); if (env == null) return false;
    int every = int.Parse(env); var only = Environment.GetEnvironmentVariable("TWINONLY")?.Split(',');
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    float zoom = float.Parse(Environment.GetEnvironmentVariable("TWINZOOM") ?? "4.2", System.Globalization.CultureInfo.InvariantCulture);
    var g = host.Game; g.Bot = false; var w = Defs.WeaponOf(WeaponId.TwinBlades); V2 home = new V2(700f, 450f);
    Action<string, object> set = (k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v);
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; Input.mousePosition = new Vector3(640f, 360f, 0f);
    foreach (var p in g.Players.Values) if (p != me) p.Pos = p.Disp = new V2(150f, 820f);
    foreach (var tag in new[] { "chain", "fang", "parry" }) {
      if (only != null && !only.Contains(tag)) continue;
      bool fang = tag == "fang", parry = tag == "parry";
      g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
      typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
      me.Kit = w.Kit; me.Role = w.Role; me.Def = Defs.Get(w.Role); me.Weapon = w; me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f; me.FireCd = 0f; me.Combo = 0; me.FangCd = 0f;
      typeof(Game).GetField("fangLocalCd", inst).SetValue(g, 0f);
      var foes = new Dictionary<Enemy, V2>();
      Action<V2, EnemyType> put = (at, type) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; foes[e] = at - home; };
      foreach (var at in fang ? new[] { new V2(130f, -34f), new V2(165f, 30f), new V2(100f, 40f) } : new[] { new V2(60f, -40f), new V2(76f, 0f), new V2(60f, 40f) }) put(home + at, EnemyType.Grunt);
      put(new V2(1500f, 80f), EnemyType.Brute);  // (the wave goes on)
      var far = foes.Keys.Last();
      int n = 0, total = fang ? 204 : parry ? 60 : 168; var steps = new List<string>(); V2 aimAt = home + new V2(130f, 0f);
      for (int i = -24; i < total; i++) {
        g.State = MatchState.Fighting; me.InvulnT = 0f; me.Hp = me.MaxHp; me.Flash = 0f;
        foreach (var id in g.Enemies.Keys.ToList()) if (!foes.ContainsKey(g.Enemies[id])) g.Enemies.Remove(id);
        foreach (var e in foes.Keys) { e.FireT = 99f; e.Hp = e.MaxHp; if (!Game.Airborne(e) && e != far) e.Pos += ((fang ? home : me.Pos) + foes[e] - e.Pos) * 0.06f; }  // (they keep up with you)
        if (fang) { float a = Math.Max(0, i - 20) / 60f * 2.6f; aimAt = home + new V2(132f + 34f * (float)Math.Cos(a), 40f * (float)Math.Sin(a)); }
        int now = i;
        HostInput = () => new PlayerInput { AimAt = fang ? aimAt : me.Pos + new V2(220f, 0f), WeaponAction = fang && now == 8, Fire = !fang && now >= 8 && now < (parry ? 40 : 126), Parry = parry && now >= 40 && now < 43 };
        Step(host); me.Disp = me.Pos; me.Flash = 0f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear();
        Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
        set("camZoom", fang ? zoom * .72f : zoom); set("camFocus", fang ? home + new V2(80f, -4f) : me.Pos + new V2(30f, -4f)); set("trauma", 0f);
        if (i >= 0 && i % every == 0) { GpuRecord(name + "-" + tag + "-" + n++.ToString("000"), true, frame); steps.Add(""); }
        else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
        GL.Tris.Clear(); GUI.Log.Clear();
      }
      File.WriteAllLines(name + "-" + tag + ".steps", steps); File.WriteAllText(name + "-" + tag + ".log", "");
    }
    Environment.Exit(0); return true;
  }
}
