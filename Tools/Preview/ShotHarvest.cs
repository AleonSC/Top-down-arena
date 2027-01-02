using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// The DPS Hemomancer's Crimson Harvest through the real game (Core/Abilities/Hemomancer/CrimsonHarvest.cs), a frame at a time for harvestclip.sh and harvestmock.sh:
//   HARVESTDOWN=<s>: its owner goes down then. HARVESTCOST=1: how long a frame takes to work out.
//   HARVESTPLAY=<every> (GPU=1 VIEW=3d, 1 player): cast at 0.3 s at a pack of Grunts and three Brutes, held, thrown at 3.9 s. A name ending in -close: the ball near by, till the throw.
static partial class Shot {
  static bool HarvestPlayClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("HARVESTPLAY"); if (env == null) return false;
    int every = int.Parse(env), n = 0; var inv = System.Globalization.CultureInfo.InvariantCulture; Func<string, string, float> num = (k, d) => float.Parse(Environment.GetEnvironmentVariable(k) ?? d, inv);
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false; NetPeer.PeerTimeout = 1e9;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    V2 home = new V2(460f, 500f), aim = new V2(840f, 420f);
    me.Kit = Kit.Hemomancer; me.Role = Role.Dps; me.Def = Defs.Get(Role.Dps); me.Weapon = Defs.WeaponOf(WeaponId.BloodBlast); me.Stats = new Stats(); me.AegisT = 0f; me.MaxHp = me.Hp = me.Def.Hp; me.Pos = me.Disp = home; me.Aim = (aim - home).Angle;
    foreach (var sl in me.Slots) sl.Id = AbilityId.None; var ult = me.Slots[Upgrades.UltSlot]; ult.Id = AbilityId.CrimsonHarvest; ult.Charges = 1; ult.Timer = 0f;
    var foes = new List<Enemy>(); var spots = new List<V2>(); int most = (int)num("HARVESTFOES", "11");
    for (int i = 0; i < most; i++) { float a = i * 2.4f + 0.5f, r = 62f + 52f * Mathf.Sqrt(i); spots.Add(i == most - 1 ? home + new V2(-190f, -120f) : i == most - 2 ? home + new V2(-170f, 110f) : aim + new V2(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.8f)); }
    foreach (var s in spots) { bool big = spots.IndexOf(s) % 5 == 1; var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { big ? EnemyType.Brute : EnemyType.Grunt, s, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = s; e.Hp = e.MaxHp = 1e6f; foes.Add(e); }
    if (g.Profile != null) foreach (EnemyType et in Enum.GetValues(typeof(EnemyType))) g.Profile.TagSeen[et.ToString()] = 99;
    var cast = typeof(Game).GetMethod("HostAbility", inst, null, new[] { typeof(int), typeof(int), typeof(V2), typeof(bool) }, null);
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(-400f, 360f, 0f); if (Environment.GetEnvironmentVariable("REDUCED") != null) set("fxReduced", true);
    bool close = name.EndsWith("-close"); float zoom = num("HARVESTZOOM", close ? "2.25" : "1.35"), from = num("HARVESTFROM", close ? "0.5" : "0.1"), end = num("HARVESTTO", close ? "3.9" : "7.2"), up = 0.3f, go = num("HARVESTGO", "3.9"), down = num("HARVESTDOWN", "99"); bool cost = Environment.GetEnvironmentVariable("HARVESTCOST") != null; var watch = new System.Diagnostics.Stopwatch(); var took = new List<double>(); var steps = new List<string>();
    for (int i = -60; i < end * 60f; i++) {
      float t = i / 60f; const float dt = 1f / 60f; g.State = MatchState.Fighting;
      foreach (int id in new List<int>(g.Enemies.Keys)) if (!foes.Contains(g.Enemies[id])) g.Enemies.Remove(id);
      foreach (var e in foes) { e.FireT = 99f; e.Hp = 1e6f; if (t < go + 0.6f) { e.Pos = spots[foes.IndexOf(e)]; } }
      me.Pos = home; if (t >= down && !me.Downed) { me.Downed = true; } me.Hp = me.MaxHp; me.InvulnT = 0f; g.Orbs.Clear();
      if (i == Mathf.RoundToInt(up * 60f) || i == Mathf.RoundToInt(go * 60f)) cast.Invoke(g, new object[] { me.Id, Upgrades.UltSlot, aim, false });
      if (i == Mathf.RoundToInt(go * 60f) && me.HarvestHold > 0f) typeof(Game).GetMethod("ThrowHarvest", inst).Invoke(g, new object[] { me });
      host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = aim }); g.Update(dt); me.Disp = me.Pos;
      Time.time += dt; Time.unscaledTime += dt; Time.deltaTime = Time.unscaledDeltaTime = dt; Time.frameCount++;
      set("camZoom", zoom); set("camFocus", home + new V2(num("HARVESTX", close ? "45" : "215"), num("HARVESTY", close ? "-112" : "-45"))); set("tdLean", V2.Zero); set("aimLine", false);
      if (t >= from && i % every == 0) { GpuRecord(name + "-" + n++.ToString("000"), true, frame); steps.Add(Environment.GetEnvironmentVariable("HARVESTLABEL") == "1" ? t.ToString("0.00", inv) : ""); } else { Graphics.Card = (m, x, y, z) => { }; watch.Restart(); frame(); took.Add(watch.Elapsed.TotalMilliseconds); if (cost && i % 6 == 0) Console.Error.Write("{0:0.0}s {1:0.0} ms  ", t, took[took.Count - 1]); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}
