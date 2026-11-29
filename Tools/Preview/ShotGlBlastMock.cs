using System;
using System.Collections.Generic;
using System.Reflection;
using Arena;
using UnityEngine;

// GLBOOM=<s since the blast> [GLMOCK=-1|0|1|2]: a Grenade Launcher HE blast (Game/GrenadeLauncherMock.cs): you at (420, 450) as a Tank Soldier
// with the Grenade Launcher aiming right, four grunts round (700, 450), the game's own blast effect there 0.2 s into the scene, the frame
// that long after it. GLMOCK: -1 the current blast, 0 CONCUSSION, 1 FRAG, 2 INFERNO. Use with mode hud, ZOOM=2.2 CAMAT=620,450.
static partial class Shot {
  static void GlBoomScene() {
    string ts = Environment.GetEnvironmentVariable("GLBOOM");
    if (ts == null) return;
    var ci = System.Globalization.CultureInfo.InvariantCulture;
    var flags = BindingFlags.NonPublic | BindingFlags.Instance;
    var gm = host.Game; gm.Bot = false;
    foreach (var e in gm.Enemies.Values) e.Hp = 0f;
    gm.Enemies.Clear(); gm.Bullets.Clear(); gm.Effects.Clear(); gm.Zones.Clear(); gm.Minions.Clear(); gm.Orbs.Clear(); gm.Props.Clear();
    if (gm.Profile != null) foreach (EnemyType et in Enum.GetValues(typeof(EnemyType))) gm.Profile.TagSeen[et.ToString()] = 99;
    var wd = Array.Find(Defs.Weapons, x => x.Id == WeaponId.GrenadeLauncher);
    me.Kit = wd.Kit; me.Role = wd.Role; me.Def = Defs.Get(wd.Role); me.Weapon = wd;
    me.MaxHp = me.Hp = me.Def.Hp; foreach (var sl in me.Slots) sl.Id = AbilityId.None; foreach (var q0 in gm.Players.Values) { q0.AegisT = 0f; q0.UltT = 0f; }
    V2 home = new V2(420f, 450f), at = new V2(700f, 450f);
    foreach (var q in gm.Players.Values) if (q != me) q.Pos = q.Disp = new V2(-400f, -400f);
    var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
    var mobs = new List<Enemy>(); var spots = new List<V2>();
    foreach (var p in new[] { new V2(670f, 410f), new V2(745f, 440f), new V2(690f, 500f), new V2(800f, 520f) }) {
      var e = (Enemy)spawn.Invoke(gm, new object[] { EnemyType.Grunt, p, 0f, 0, false });
      e.SpawnT = 0f; e.Hp = e.MaxHp = 1e5f; e.Pos = e.Disp = p; e.FireT = 99f; mobs.Add(e); spots.Add(p);
    }
    ArenaApp.glBlastMock = int.Parse(Environment.GetEnvironmentVariable("GLMOCK") ?? "-1");
    var juice = typeof(ArenaApp).GetMethod("UpdateJuice", flags);
    int frames = (int)Math.Round((float.Parse(ts, ci) + 0.2f) * 60f);
    Effect fx = null;
    for (int f = 0; f < frames + 14; f++) {
      if (f == 26) { fx = new Effect { Kind = FxKind.Boom, Pos = at, Color = Game.GlBoomColor, Radius = 72f, Dur = 0.6f, T = 0f }; gm.Effects.Add(fx); }
      me.Pos = me.Disp = home; me.Aim = 0f; me.InvulnT = 1f;
      for (int i = 0; i < mobs.Count; i++) { mobs[i].FireT = 99f; mobs[i].Pos = mobs[i].Disp = spots[i]; }
      Time.unscaledDeltaTime = 1f / 60f; Time.unscaledTime += 1f / 60f;
      host.Poll(); gm.FixedStep(1f / 60f, new PlayerInput { AimAt = at }); gm.Update(1f / 60f);
      if (fx != null && !gm.Effects.Contains(fx) && fx.T < fx.Dur) gm.Effects.Add(fx);
      me.Pos = me.Disp = home; me.Aim = 0f;
      for (int i = 0; i < mobs.Count; i++) mobs[i].Pos = mobs[i].Disp = spots[i];
      juice.Invoke(app, null);
    }
    me.Pos = me.Disp = home; me.Aim = 0f;
    foreach (var e in gm.Enemies.Values) e.Disp = e.Pos;
  }
}
