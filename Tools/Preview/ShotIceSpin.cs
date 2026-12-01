using System;
using System.Collections.Generic;
using System.Reflection;
using Arena;

// ICESPIN=<seconds of Alt held>: Ice Shards' Shard Spin (Core/IceShardSpin.cs, Game/IceShardSpinLook.cs) through the real game:
// you at (800, 470) with 8 shards in orbit and grunts crowding in; ICESPIN=0 holds Alt off (the shards at rest, out of reach).
// Use with `ZOOM=2 shot.sh x hud 1 6 1`.
static partial class Shot {
  static void IceSpinScene() {
    string ts = Environment.GetEnvironmentVariable("ICESPIN");
    if (ts == null) return;
    var inv = System.Globalization.CultureInfo.InvariantCulture;
    var gm = host.Game; gm.Bot = false;
    var flags = BindingFlags.NonPublic | BindingFlags.Instance;
    var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
    typeof(ArenaApp).GetField("juiceGame", flags).SetValue(app, gm);
    foreach (var e in gm.Enemies.Values) e.Hp = 0f;
    gm.Props.Clear(); gm.Layout = LayoutId.Open;
    if (gm.Profile != null) foreach (EnemyType et in Enum.GetValues(typeof(EnemyType))) gm.Profile.TagSeen[et.ToString()] = 99;
    for (int i = 0; i < 3; i++) Step(host);
    gm.Bullets.Clear(); gm.Effects.Clear(); gm.Zones.Clear(); gm.Minions.Clear(); gm.Orbs.Clear();
    me.Kit = Kit.Elementalist; me.Role = Role.Dps; me.Def = Defs.Get(Role.Dps); me.Weapon = Defs.Weapon(Role.Dps, Kit.Elementalist, 2);
    V2 home = new V2(800f, 470f);
    foreach (var q in gm.Players.Values) if (q != me) q.Pos = q.Disp = new V2(150f, 820f);
    var mobs = new List<Enemy>();
    var spots = new Dictionary<Enemy, V2>();
    V2[] at = { new V2(858f, 455f), new V2(770f, 520f), new V2(760f, 420f), new V2(1000f, 480f), new V2(640f, 600f) };
    foreach (var a in at) {
      var e = (Enemy)spawn.Invoke(gm, new object[] { EnemyType.Grunt, a, 0f, 0, false });
      e.SpawnT = 0f; e.Hp = e.MaxHp = 4000f; e.Pos = e.Disp = a; e.FireT = 99f; mobs.Add(e); spots[e] = a;
    }
    float held = float.Parse(ts, inv);
    int frames = (int)Math.Round((held + 0.3f) * 60f);
    UnityEngine.Time.deltaTime = 0f;  // (the look snaps straight to spinning or at rest)
    for (int f = 0; f < frames; f++) {
      foreach (var e in mobs) { e.FireT = 99f; e.Pos = e.Disp = spots[e]; }
      me.Pos = me.Disp = home; me.Orbiters = 8;
      bool alt = held > 0f && f >= 18;
      host.Poll(); gm.FixedStep(1f / 60f, new PlayerInput { AimAt = home + new V2(300f, 0f), WeaponAction = alt }); gm.Update(1f / 60f);
      foreach (var q in gm.Players.Values) q.Disp = q.Pos;
      foreach (var e in gm.Enemies.Values) e.Disp = e.Pos;
    }
    float lost = 0f; foreach (var e in mobs) lost += e.MaxHp - e.Hp;
    Console.Error.WriteLine("icespin: spin {0} orbiters {1} damage {2:0}", me.ShardSpin, me.Orbiters, lost);
  }
}
