using System;
using System.Collections.Generic;
using System.Reflection;
using Arena;

// IMPLOSION=<s>: the Implosion (Core/Implosion.cs, Game/ImplosionLook.cs) played through the real game that long
// into a loop on one Grunt with six around it: clicks at 0, 0.45, 0.9 and 1.35 s build Collapse (stages 1-4), the Alt,
// Hemorrhage, at 1.6 s (16 thorns: 8 + 2 a stage), the 5th click at 2.45 s implodes it (falling in to 2.9 s, then the blast to
// 3.5 s, pulling the others in and throwing them back). Try 0.12, 0.5, 1.0, 1.42, 1.75, 2.7, 2.88, 2.95, 3.1, 3.4. ZOOM=<z> zooms in (1.6 fits it all).
static partial class Shot {
  static void ImplosionScene() {
    string ts = Environment.GetEnvironmentVariable("IMPLOSION");
    if (ts == null) return;
    var ci = System.Globalization.CultureInfo.InvariantCulture;
    var gm = host.Game; gm.Bot = false; gm.Bullets.Clear(); gm.Effects.Clear(); gm.Enemies.Clear();
    gm.Props.Clear(); gm.Layout = LayoutId.Open;
    if (gm.Profile != null) foreach (EnemyType et in Enum.GetValues(typeof(EnemyType))) gm.Profile.TagSeen[et.ToString()] = 99;  // (no first-meeting tags)
    me.Role = Role.Dps; me.Kit = Kit.Hemomancer; me.Def = Defs.Get(Role.Dps); me.Weapon = Defs.Weapon(Role.Dps, Kit.Hemomancer, 1); me.MaxHp = me.Hp = me.Def.Hp;
    foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    foreach (var q0 in gm.Players.Values) { q0.AegisT = 0f; q0.UltT = 0f; }
    V2 home = new V2(420f, 520f); me.Pos = me.Disp = home;
    var spawnAt = typeof(Game).GetMethod("SpawnEnemyAt", BindingFlags.NonPublic | BindingFlags.Instance);
    var foes = new List<Enemy>(); var spots = new Dictionary<Enemy, V2>();
    V2 centre = home + new V2(190f, -50f);  // (the camera follows you: keep it all in view)
    foreach (var at0 in new[] { V2.Zero, new V2(-105f, -60f), new V2(70f, -105f), new V2(105f, 60f), new V2(-30f, 105f), new V2(150f, -20f), new V2(-10f, -150f) }) {
      var e = (Enemy)spawnAt.Invoke(gm, new object[] { EnemyType.Grunt, centre + at0, 0f, 0, false });
      e.Speed = 0f; e.FireT = 99f; e.SpawnT = 0f; e.MaxHp = e.Hp = 1e6f; e.Disp = e.Pos; foes.Add(e); spots[e] = e.Pos; }
    var target = foes[0];
    me.HemoCharges = Game.HemoMax; me.ClTarget = 0; me.ClStage = 0; me.FireCd = 0f;
    float zoom = Environment.GetEnvironmentVariable("ZOOM") != null ? float.Parse(Environment.GetEnvironmentVariable("ZOOM"), ci) : 1f;
    float[] clicks = { 0f, 0.45f, 0.9f, 1.35f, 2.45f };
    const float alt = 1.6f;
    var draw = typeof(ArenaApp).GetMethod("DrawWorld", f2);
    int frames = Math.Max(1, (int)Math.Round(float.Parse(ts, ci) * 60f));
    Func<float, float, bool> At = (tt, c) => tt >= c && tt < c + 2f / 60f;
    for (int f = 0; f <= frames; f++) {
      float tt = f / 60f;
      bool fire = false;
      foreach (var c in clicks) fire |= At(tt, c);
      foreach (var e in foes) { e.FireT = 99f; e.Disp = e.Pos; }
      UnityEngine.Time.unscaledDeltaTime = 1f / 60f; UnityEngine.Time.unscaledTime += 1f / 60f;
      gm.FixedStep(1f / 60f, new PlayerInput { AimAt = target.Pos, Fire = fire, WeaponAction = At(tt, alt) });
      gm.Update(1f / 60f);
      me.Pos = me.Disp = home; me.Aim = (target.Pos - home).Angle; me.AimAt = target.Pos; me.Hp = me.MaxHp;
      foreach (var e in foes) e.Disp = e.Pos;
      if (zoom > 1f) typeof(ArenaApp).GetField("camZoom", f2).SetValue(app, zoom);
      if (f < frames) draw.Invoke(app, null);
    }
    Console.Error.WriteLine("implosion: stage {0} charges {1} effects {2}", me.ClStage, me.HemoCharges, gm.Effects.Count);
    UnityEngine.GL.Tris.Clear(); UnityEngine.GUI.Log.Clear();
  }
}
