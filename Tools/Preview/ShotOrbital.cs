using System;
using System.Collections.Generic;
using System.Reflection;
using Arena;
using UnityEngine;

// ORBITAL=<seconds since the cast>: the DPS Soldier's Orbital Laser (Core/OrbitalLaser.cs, Game/OrbitalLaserLook.cs) played
// through the real game: you at (430, 620) as a DPS Soldier, a pack of grunts and a Heavy round (1000, 420), the strike called
// on them 0.3 s into the scene. ORBCAP=1 calls it mastered (wider, the beam ploughing on); FXOFF=1 the plain look. Use with mode hud.
// ORBROOM=1: the run's own walls and crates kept, instead of an open floor.
// ORBCLIP=<s>,<s>,...|<from>:<to>:<frames a second> (with ORBITAL=0 GPU=1 VIEW=3d; orbital.sh runs it): the strike played from its cast, a frame at each
// of those times as it goes to the graphics card (x-000.gpu, ...), and x.steps. ORBAT=<x>,<y>: where. REDUCED=1: Reduced effects.
static partial class Shot {
  static List<Enemy> orbMobs; static V2 orbHome, orbTarget;
  static bool OrbitalClip(string name, Action frame) {
    string env = Environment.GetEnvironmentVariable("ORBCLIP"); if (env == null || orbMobs == null) return false;
    var ci = System.Globalization.CultureInfo.InvariantCulture; var times = new List<float>(); var gm = host.Game;
    if (env.Contains(":")) { var q = env.Split(':'); for (float t = float.Parse(q[0], ci); t < float.Parse(q[1], ci); t += 1f / float.Parse(q[2], ci)) times.Add(t); }
    else foreach (var q in env.Split(',')) times.Add(float.Parse(q, ci));
    typeof(Game).GetMethod("HostAbility", f2, null, new[] { typeof(int), typeof(int), typeof(V2), typeof(bool) }, null).Invoke(gm, new object[] { me.Id, Upgrades.UltSlot, orbTarget, false });
    var steps = new List<string>(); int n = 0;
    for (int i = 0; n < times.Count; i++) {
      OrbitalStep(gm); gm.State = MatchState.Fighting;
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      typeof(ArenaApp).GetField("trauma", f2).SetValue(app, 0f); typeof(ArenaApp).GetField("holdT", f2).SetValue(app, 0f); if (Environment.GetEnvironmentVariable("REDUCED") != null) typeof(ArenaApp).GetField("fxReduced", f2).SetValue(app, true);
      if ((i + 1) / 60f >= times[n] - 0.001f) { GpuRecord(name + "-" + n.ToString("000"), true, frame); steps.Add(times[n++].ToString("0.00", ci) + " s"); while (n < times.Count && times[n] <= (i + 1) / 60f) n++; }
      else { Graphics.Card = (m, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    System.IO.File.WriteAllLines(name + ".steps", steps); return true;
  }
  static void OrbitalStep(Game gm) {
    foreach (var e in orbMobs) if (e.Hp > 0f) { e.FireT = 99f; if (!e.Pos.CloserThan(orbHome, 120f)) e.Pos += (orbHome - e.Pos).Normalized() * (e.Def.Heavy ? 14f : 24f) / 60f; e.Disp = e.Pos; }
    me.Pos = me.Disp = orbHome; me.InvulnT = 0.01f; me.Aim = (float)Math.Atan2(orbTarget.Y - orbHome.Y, orbTarget.X - orbHome.X);
    host.Poll(); gm.FixedStep(1f / 60f, new PlayerInput { AimAt = orbTarget }); gm.Update(1f / 60f);
    foreach (var q in gm.Players.Values) q.Disp = q.Pos;
    foreach (var e in gm.Enemies.Values) e.Disp = e.Pos;
  }
  static void OrbitalScene() {
    string ts = Environment.GetEnvironmentVariable("ORBITAL");
    if (ts == null) return;
    var gm = host.Game; gm.Bot = false;
    var flags = BindingFlags.NonPublic | BindingFlags.Instance;
    var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
    var cast = typeof(Game).GetMethod("HostAbility", flags, null, new[] { typeof(int), typeof(int), typeof(V2), typeof(bool) }, null);
    foreach (var e in gm.Enemies.Values) e.Hp = 0f;
    if (Environment.GetEnvironmentVariable("ORBROOM") == null) { gm.Props.Clear(); gm.Layout = LayoutId.Open; }
    if (gm.Profile != null) foreach (EnemyType et in Enum.GetValues(typeof(EnemyType))) gm.Profile.TagSeen[et.ToString()] = 99;
    for (int i = 0; i < 3; i++) Step(host);
    gm.Bullets.Clear(); gm.Effects.Clear(); gm.Zones.Clear(); gm.Minions.Clear(); gm.Orbs.Clear();
    me.Kit = Kit.Soldier; me.Role = Role.Dps; me.Def = Defs.Get(Role.Dps); me.Weapon = Defs.Weapon(Role.Dps, Kit.Soldier, 0);
    V2 home = new V2(430f, 620f), target = new V2(1000f, 420f);
    string to = Environment.GetEnvironmentVariable("ORBAT"); if (to != null) { var q = to.Split(','); target = new V2(float.Parse(q[0]), float.Parse(q[1])); home = target + new V2(-330f, 200f); }
    foreach (var q in gm.Players.Values) if (q != me) q.Pos = q.Disp = new V2(150f, 820f);
    EnemyType heavy = EnemyType.Grunt;
    foreach (EnemyType et in Enum.GetValues(typeof(EnemyType))) { if ((int)et >= Defs.Enemies.Length) continue; var d = Defs.Get(et); if (d != null && d.Heavy && !d.IsBoss) { heavy = et; break; } }
    var rng = new System.Random(7);
    var mobs = new List<Enemy>();
    for (int i = 0; i < 26; i++) {
      float a = (float)rng.NextDouble() * MathX.Tau, d = i < 18 ? 40f + (float)rng.NextDouble() * 230f : 330f + (float)rng.NextDouble() * 200f;
      V2 at = target + new V2((float)Math.Cos(a) * d * 1.15f, (float)Math.Sin(a) * d * 0.85f);
      var e = (Enemy)spawn.Invoke(gm, new object[] { i == 3 ? heavy : EnemyType.Grunt, at, 0f, 0, false });
      e.SpawnT = 0f; e.Hp = e.MaxHp = i == 3 ? 400f : 80f; e.Pos = e.Disp = at; e.FireT = 99f; mobs.Add(e);
    }
    orbMobs = mobs; orbHome = home; orbTarget = target;
    me.Slots[Upgrades.UltSlot].Id = AbilityId.OrbitalLaser; me.Slots[Upgrades.UltSlot].Charges = 1; me.Slots[Upgrades.UltSlot].Timer = 0f;
    if (Environment.GetEnvironmentVariable("ORBCAP") != null) me.MasteryXp[AbilityId.OrbitalLaser] = 99999f;
    int frames = (int)Math.Round((float.Parse(ts, System.Globalization.CultureInfo.InvariantCulture) + 0.3f) * 60f);
    for (int f = 0; f < frames; f++) {
      if (f == 18) cast.Invoke(gm, new object[] { me.Id, Upgrades.UltSlot, target, false });
      OrbitalStep(gm);
    }
    int alive = 0; foreach (var e in mobs) if (e.Hp > 0f && gm.Enemies.ContainsKey(e.Id)) alive++;
    Console.Error.WriteLine("orbital: {0} of {1} enemies left, ult cooldown {2:0.0}", alive, mobs.Count, me.Slots[Upgrades.UltSlot].Timer);
  }
}
