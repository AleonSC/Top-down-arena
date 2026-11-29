using System;
using System.Collections.Generic;
using System.Reflection;
using Arena;
using UnityEngine;

// SHOCKNADE=<s since the throw>: the Scattergun's Shock Grenade (Alt) lobbed by the game's own code (HostDoubleBarrel) from (480, 450)
// to (760, 450), four grunts round the landing; the burst stuns them. Its look: Game/ShockGrenadeLook.cs. Mode hud, ZOOM=2 CAMAT=620,450.
static partial class Shot {
  static void ShockNadeScene() {
    string ts = Environment.GetEnvironmentVariable("SHOCKNADE");
    if (ts == null) return;
    var ci = System.Globalization.CultureInfo.InvariantCulture;
    var flags = BindingFlags.NonPublic | BindingFlags.Instance;
    var gm = host.Game; gm.Bot = false;
    foreach (var e in gm.Enemies.Values) e.Hp = 0f;
    gm.Enemies.Clear(); gm.Bullets.Clear(); gm.Effects.Clear(); gm.Zones.Clear(); gm.Minions.Clear(); gm.Orbs.Clear(); gm.Props.Clear();
    if (gm.Profile != null) foreach (EnemyType et in Enum.GetValues(typeof(EnemyType))) gm.Profile.TagSeen[et.ToString()] = 99;
    me.Kit = Kit.Soldier; me.Role = Role.Tank; me.Def = Defs.Get(Role.Tank); me.Weapon = Defs.Weapon(Role.Tank, Kit.Soldier, 0);
    me.MaxHp = me.Hp = me.Def.Hp; foreach (var sl in me.Slots) sl.Id = AbilityId.None; foreach (var q0 in gm.Players.Values) { q0.AegisT = 0f; q0.UltT = 0f; }
    V2 home = new V2(480f, 450f), aimAt = new V2(760f, 450f);
    foreach (var q in gm.Players.Values) if (q != me) q.Pos = q.Disp = new V2(-400f, -400f);
    var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
    var mobs = new List<Enemy>();
    foreach (var at in new[] { new V2(720f, 400f), new V2(805f, 425f), new V2(745f, 510f), new V2(830f, 490f) }) {
      var e = (Enemy)spawn.Invoke(gm, new object[] { EnemyType.Grunt, at, 0f, 0, false });
      e.SpawnT = 0f; e.Hp = e.MaxHp = 1e5f; e.Pos = e.Disp = at; e.FireT = 99f; mobs.Add(e);
    }
    var draw = typeof(ArenaApp).GetMethod("UpdateJuice", flags);
    var throwIt = typeof(Game).GetMethod("HostDoubleBarrel", flags);
    float secs = float.Parse(ts, ci);
    int frames = 20 + (int)Math.Round(secs * 60f);
    for (int f = 0; f < frames; f++) {
      if (f == 20) { me.ScatShells = 3; me.ScatCd = 0f; throwIt.Invoke(gm, new object[] { me, aimAt }); }
      me.Pos = me.Disp = home; me.Aim = 0f; me.InvulnT = 1f;
      foreach (var e in mobs) { e.FireT = 99f; e.Pos = e.Disp; }
      Time.unscaledDeltaTime = 1f / 60f; Time.unscaledTime += 1f / 60f;
      host.Poll(); gm.FixedStep(1f / 60f, new PlayerInput { AimAt = aimAt }); gm.Update(1f / 60f);
      me.Pos = me.Disp = home; me.Aim = 0f;
      if (f < 20) { me.ScatShells = 3; }
      draw.Invoke(app, null);
    }
    GL.Tris.Clear(); GUI.Log.Clear();
    me.Pos = me.Disp = home; me.Aim = 0f;
    foreach (var e in gm.Enemies.Values) e.Disp = e.Pos;
  }
}
