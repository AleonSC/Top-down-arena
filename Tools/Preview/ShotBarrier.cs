using System;
using System.Collections.Generic;
using System.Reflection;
using Arena;

// BARRIERPUSH=<seconds since the cast>: the Tank Soldier's Barrier (Core/Barrier.cs, Game/BarrierLook.cs) through the real game:
// you as a Tank Soldier at (640, 400) cast it 0.3 s in with runners inside and round it; they walk at you and bounce off
// (FxKind.BarrierPush). Use with mode hud, e.g. BARRIERPUSH=1.2 ZOOM=1.6 CAMAT=640,400 shot.sh x hud.
static partial class Shot {
  static void BarrierPushScene() {
    string ss = Environment.GetEnvironmentVariable("BARRIERPUSH");
    if (ss == null) return;
    var gm = host.Game; gm.Bot = false;
    var flags = BindingFlags.NonPublic | BindingFlags.Instance;
    var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
    var cast = typeof(Game).GetMethod("HostAbility", flags, null, new[] { typeof(int), typeof(int), typeof(V2), typeof(bool) }, null);
    gm.Props.Clear(); gm.Layout = LayoutId.Open;
    if (gm.Profile != null) foreach (EnemyType et in Enum.GetValues(typeof(EnemyType))) gm.Profile.TagSeen[et.ToString()] = 99;
    for (int i = 0; i < 3; i++) Step(host);
    gm.Bullets.Clear(); gm.Effects.Clear(); gm.Zones.Clear(); gm.Minions.Clear(); gm.Orbs.Clear(); gm.Enemies.Clear(); me.LevelFlash = 0f;
    me.Kit = Kit.Soldier; me.Role = Role.Tank; me.Def = Defs.Get(Role.Tank); me.Weapon = Defs.Weapon(Role.Tank, Kit.Soldier, 0);
    V2 c = new V2(640f, 400f);
    foreach (var q in gm.Players.Values) if (q != me) { q.Pos = q.Disp = new V2(60f, 60f); q.InvulnT = 99f; }
    var rng = new Random(3);
    var mobs = new List<Enemy>();
    for (int i = 0; i < 12; i++) {
      bool inside = i < 3;
      float a = i / 12f * MathX.Tau + (float)rng.NextDouble() * 0.3f, d = inside ? 40f + (float)rng.NextDouble() * 40f : 150f + (float)rng.NextDouble() * 120f;
      V2 at = c + V2.FromAngle(a) * d;
      var e = (Enemy)spawn.Invoke(gm, new object[] { EnemyType.Runner, at, 0f, 0, false });
      e.SpawnT = 0f; e.Hp = e.MaxHp = 1000f; e.Speed = 90f; e.Pos = e.Disp = at; e.FireT = 99f; mobs.Add(e);
    }
    me.Slots[0].Id = AbilityId.Barrier; me.Slots[0].Charges = 1; me.Slots[0].Timer = 0f;
    int frames = (int)Math.Round((float.Parse(ss, System.Globalization.CultureInfo.InvariantCulture) + 0.3f) * 60f);
    UnityEngine.Time.deltaTime = 1f / 60f;
    for (int f = 0; f < frames; f++) {
      if (f == 18) cast.Invoke(gm, new object[] { me.Id, 0, c + new V2(100f, 0f), false });
      foreach (var e in mobs) e.FireT = 99f;
      foreach (var id in new List<int>(gm.Enemies.Keys)) if (!mobs.Contains(gm.Enemies[id])) gm.Enemies.Remove(id);  // (no wave spawns)
      me.LevelFlash = 0f;
      me.Pos = me.Disp = c; me.InvulnT = 1f; me.Hp = me.MaxHp;
      host.Poll(); gm.FixedStep(1f / 60f, new PlayerInput { AimAt = c + new V2(100f, 0f) }); gm.Update(1f / 60f);
      me.Pos = me.Disp = c;
      foreach (var q in gm.Players.Values) q.Disp = q.Pos;
      foreach (var e in gm.Enemies.Values) e.Disp = e.Pos;
    }
    int pushes = 0; foreach (var fx in gm.Effects) if (fx.Kind == FxKind.BarrierPush) pushes++;
    Console.Error.WriteLine("barrierpush: barrier {0:0.0}s, {1} pushes showing", me.BarrierT, pushes);
  }
}
