using System;
using System.Collections.Generic;
using System.Reflection;
using Arena;
using UnityEngine;

// SCATFIRE=<s since the shot>: the Tank Soldier's Scattergun fired once by the game's own code (its look: Game/TankGunLooks.cs):
// you at (520, 450) aiming right at three grunts, the volley 0.1 s into the scene, the frame that long after it.
// TANKGUN=1|2|3: the Flak Cannon, Riot Repeater or Grenade Launcher instead; FIREW=<WeaponId> any weapon. SCATAIM=<deg> aims another way. SCATSHAKE=0|1|2 the Screen shake setting (default 1, Low). SCATHOLD=<s between shots> keeps firing, SCATMOVE=<x>,<y> px/s walks you there while you do. Use with mode hud, ZOOM=2.2 CAMAT=640,450 (VIEW=3d ZOOM=4 CAMAT=590,450: the round leaving the barrel); clip.sh SCATFIRE=0:0.6:0.0333.
static partial class Shot {
  static void ScatFireScene() {
    string ts = Environment.GetEnvironmentVariable("SCATFIRE");
    if (ts == null) return;
    var ci = System.Globalization.CultureInfo.InvariantCulture;
    var flags = BindingFlags.NonPublic | BindingFlags.Instance;
    var gm = host.Game; gm.Bot = false;
    foreach (var e in gm.Enemies.Values) e.Hp = 0f;
    gm.Enemies.Clear(); gm.Bullets.Clear(); gm.Effects.Clear(); gm.Zones.Clear(); gm.Minions.Clear(); gm.Orbs.Clear(); gm.Props.Clear();
    if (gm.Profile != null) foreach (EnemyType et in Enum.GetValues(typeof(EnemyType))) gm.Profile.TagSeen[et.ToString()] = 99;
    me.Kit = Kit.Soldier; me.Role = Role.Tank; me.Def = Defs.Get(Role.Tank); me.Weapon = Defs.Weapon(Role.Tank, Kit.Soldier, int.Parse(Environment.GetEnvironmentVariable("TANKGUN") ?? "0"));
    string wid = Environment.GetEnvironmentVariable("FIREW");  // FIREW=<WeaponId>: any other weapon (e.g. RepulsionCannon)
    if (wid != null) { var wd = Array.Find(Defs.Weapons, x => x.Id.ToString() == wid); me.Weapon = wd; me.Kit = wd.Kit; me.Role = wd.Role; me.Def = Defs.Get(wd.Role); }
    me.MaxHp = me.Hp = me.Def.Hp; foreach (var sl in me.Slots) sl.Id = AbilityId.None; foreach (var q0 in gm.Players.Values) { q0.AegisT = 0f; q0.UltT = 0f; }
    V2 home = new V2(520f, 450f), aimAt = home + new V2(300f, 0f);
    float turn = float.Parse(Environment.GetEnvironmentVariable("SCATAIM") ?? "0", ci) * MathX.Pi / 180f; if (turn != 0f) aimAt = home + V2.FromAngle(turn) * 300f;
    foreach (var q in gm.Players.Values) if (q != me) q.Pos = q.Disp = new V2(-400f, -400f);
    var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
    var mobs = new List<Enemy>();
    foreach (var at in new[] { new V2(690f, 420f), new V2(720f, 485f), new V2(780f, 445f) }) {
      var e = (Enemy)spawn.Invoke(gm, new object[] { EnemyType.Grunt, at, 0f, 0, false });
      e.SpawnT = 0f; e.Hp = e.MaxHp = 1e5f; e.Pos = e.Disp = at; e.FireT = 99f; mobs.Add(e);
    }
    typeof(ArenaApp).GetField("fxShake", flags).SetValue(app, int.Parse(Environment.GetEnvironmentVariable("SCATSHAKE") ?? "1"));
    var draw = typeof(ArenaApp).GetMethod("UpdateJuice", flags);
    var fire = typeof(Game).GetMethod("FireVolley", flags);
    float every = float.Parse(Environment.GetEnvironmentVariable("SCATHOLD") ?? "0", ci), next = every;
    string[] mv = (Environment.GetEnvironmentVariable("SCATMOVE") ?? "0,0").Split(',');
    V2 walk = new V2(float.Parse(mv[0], ci), float.Parse(mv[1], ci));
    int frames = (int)Math.Round((float.Parse(ts, ci) + 0.1f) * 60f);
    for (int f = 0; f < frames + 14; f++) {  // (14 frames first: the juice sees everyone)
      if (f == 20) { fire.Invoke(gm, new object[] { me, turn, 0 }); if (me.Weapon.Id == WeaponId.GrenadeLauncher) { me.GlShot = (byte)(me.GlShot + 1); me.GlUsed++; } }  // (the launcher counts its shots outside FireVolley, GrenadeLauncher.cs)
      if (every > 0f && f > 20 && (f - 20) / 60f >= next) { next += every; fire.Invoke(gm, new object[] { me, turn, 0 }); }
      home += walk * (1f / 60f); aimAt += walk * (1f / 60f);
      me.Pos = me.Disp = home; me.Aim = turn; me.InvulnT = 0f;
      foreach (var e in mobs) { e.FireT = 99f; e.Disp = e.Pos; }
      Time.unscaledDeltaTime = 1f / 60f; Time.unscaledTime += 1f / 60f;
      host.Poll(); gm.FixedStep(1f / 60f, new PlayerInput { AimAt = aimAt }); gm.Update(1f / 60f);
      me.Pos = me.Disp = home; me.Aim = turn;
      if ((f == 19 || f > 19 && (every > 0f || !walk.IsZero))) typeof(ArenaApp).GetMethod("DrawWorld", flags).Invoke(app, null);  // (a whole frame before the shot: a round leaves the gun as it was last drawn, GunMuzzle.cs)
      else draw.Invoke(app, null);
    }
    GL.Tris.Clear(); GUI.Log.Clear();
    me.Pos = me.Disp = home; me.Aim = turn;
    foreach (var e in gm.Enemies.Values) e.Disp = e.Pos;
  }
}
