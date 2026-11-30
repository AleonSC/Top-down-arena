using System;
using System.Reflection;
using Arena;
using UnityEngine;

// FLAMESTREAM=<s> [FTW=fire|water|gale] [FTMODE=stream|ball|tap|sweep]: the Flamethrower (or its variants) as a held stream
// (Core/FlameStream.cs, Game/FlameStreamLook.cs), played through the real game: you at (520, 600), a pack of grunts ahead.
//   stream: Fire held, the cursor sweeping round the cone; ball: Fire held, Alt at 0.5 s, then the ball dragged round the
//   pack; sweep: Fire held, the cursor circling you; tap: short presses, a wave every 0.37 s. Use with mode hud, 1 player.
static partial class Shot {
  static void FlameStreamScene() {
    string ts = Environment.GetEnvironmentVariable("FLAMESTREAM");
    if (ts == null) return;
    var ci = System.Globalization.CultureInfo.InvariantCulture;
    var gm = host.Game; gm.Bot = false; gm.Bullets.Clear(); gm.Effects.Clear(); gm.Enemies.Clear(); gm.Orbs.Clear(); gm.Props.Clear();
    string w = Environment.GetEnvironmentVariable("FTW") ?? "fire", mode = Environment.GetEnvironmentVariable("FTMODE") ?? "stream";
    me.Role = Role.Tank; me.Kit = Kit.Elementalist; me.Def = Defs.Get(Role.Tank);
    me.Weapon = Defs.WeaponOf(w == "water" ? WeaponId.WaterGun : w == "gale" ? WeaponId.GaleGun : WeaponId.Flamethrower);
    me.MaxHp = me.Hp = me.Def.Hp; foreach (var sl in me.Slots) sl.Id = AbilityId.None; me.AegisT = 0f; me.UltT = 0f;
    V2 home = new V2(520f, 600f); me.Pos = me.Disp = home; me.Aim = -MathX.Pi / 2f;
    var spawnAt = typeof(Game).GetMethod("SpawnEnemyAt", BindingFlags.NonPublic | BindingFlags.Instance);
    var foes = new System.Collections.Generic.List<Enemy>();
    foreach (var at in new[] { new V2(-150f, -170f), new V2(-60f, -230f), new V2(40f, -190f), new V2(130f, -250f), new V2(200f, -150f), new V2(-230f, -90f), new V2(0f, -330f) }) {
      var e = (Enemy)spawnAt.Invoke(gm, new object[] { EnemyType.Grunt, home + at, 0f, 0, false }); e.Speed = 0f; e.FireT = 99f; e.SpawnT = 0f; e.MaxHp = e.Hp = 1e6f; e.Disp = e.Pos; foes.Add(e); }
    var keep = new V2[foes.Count];
    for (int i = 0; i < foes.Count; i++) keep[i] = foes[i].Pos;
    var draw = typeof(ArenaApp).GetMethod("DrawWorld", f2);
    bool sweep = mode == "sweep";
    int frames = Math.Max(2, (int)Math.Round(float.Parse(ts, ci) * 60f));
    for (int f = 0; f < frames; f++) {
      float t = f / 60f;
      V2 cursor; bool fire = true, alt = false;
      if (mode == "ball" && t > 0.55f) cursor = home + new V2(Mathf.Cos(t * 2.2f) * 200f, -200f + Mathf.Sin(t * 3.5f) * 90f);
      else if (mode == "tap") { float a = -MathX.Pi / 2f + Mathf.Sin(t * 2.4f) * 0.9f; cursor = home + V2.FromAngle(a) * 220f; fire = (f % 22) < 4; }
      else if (sweep) { float a = -MathX.Pi / 2f + t * 2.6f; cursor = home + V2.FromAngle(a) * 200f; }  // FTMODE=sweep: the cursor round you
      else { float a = -MathX.Pi / 2f + Mathf.Sin(t * 1.3f) * 1.0f, r = 170f + 50f * Mathf.Sin(t * 0.7f); cursor = home + V2.FromAngle(a) * r; }
      if (mode == "ball") alt = f >= 30 && f < 33;
      for (int i = 0; i < foes.Count; i++) { foes[i].Pos = foes[i].Disp = keep[i]; foes[i].FireT = 99f; }
      me.Pos = me.Disp = home; me.Aim = (cursor - home).Angle; me.AimAt = cursor;
      Time.unscaledDeltaTime = 1f / 60f; Time.unscaledTime += 1f / 60f;
      gm.FixedStep(1f / 60f, new PlayerInput { AimAt = cursor, Fire = fire, WeaponAction = alt });
      gm.Update(1f / 60f);
      me.Disp = me.Pos = home; me.Aim = (cursor - home).Angle; me.AimAt = cursor; me.Hp = me.MaxHp;
      for (int i = 0; i < foes.Count; i++) foes[i].Disp = foes[i].Pos = keep[i];
      draw.Invoke(app, null);
    }
    GL.Tris.Clear(); GUI.Log.Clear();
    foreach (var q in gm.Players.Values) q.Disp = q.Pos;
  }
}
