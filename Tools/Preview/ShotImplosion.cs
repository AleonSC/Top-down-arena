using System;
using System.Collections.Generic;
using System.Reflection;
using Arena;

// IMPLOSION=<s>: the reworked Implosion's look (Game/ImplosionLook.cs, a proposal: no gameplay behind it yet) played that long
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
    float zoom = Environment.GetEnvironmentVariable("ZOOM") != null ? float.Parse(Environment.GetEnvironmentVariable("ZOOM"), ci) : 1f;
    float[] clicks = { 0f, 0.45f, 0.9f, 1.35f };
    const float alt = 1.6f, boom = 2.45f;
    var draw = typeof(ArenaApp).GetMethod("DrawWorld", f2);
    float end = float.Parse(ts, ci);
    int frames = Math.Max(1, (int)Math.Round(end * 60f));
    for (int f = 0; f <= frames; f++) {
      float tt = f / 60f;
      // Collapse on the target
      int stage = 0; float since = 9f;
      for (int i = 0; i < clicks.Length; i++) if (tt >= clicks[i]) { stage = i + 1; since = tt - clicks[i]; }
      app.collapseSeen.Clear(); app.implosionsSeen.Clear(); app.hemorrhagesSeen.Clear();
      if (tt < boom && stage > 0) app.collapseSeen[target.Id] = new ArenaApp.CollapseSeen { Stage = stage, Since = since };
      if (tt >= alt && tt < alt + ArenaApp.HemoTotal)
        app.hemorrhagesSeen.Add(new ArenaApp.HemorrhageSeen { EnemyId = target.Id, At = target.Pos, BodyR = target.Def.Radius, Age = tt - alt, Seed = 0.4f, Spikes = 16 });
      if (tt >= boom && tt < boom + ArenaApp.ImplodeTotal)
        app.implosionsSeen.Add(new ArenaApp.ImplosionSeen { At = spots[target], R = 140f, Age = tt - boom });
      // the others pulled in while it falls, thrown back by the blast
      foreach (var e in foes) {
        if (e == target) continue;
        V2 home0 = spots[e], to = spots[target] - home0; float d = to.Length;
        float pull = tt < boom ? 0f : tt < boom + ArenaApp.ImplodeCollapse ? (tt - boom) / ArenaApp.ImplodeCollapse : Math.Max(0f, 1f - (tt - boom - ArenaApp.ImplodeCollapse) / 0.12f) - Math.Min(1f, (tt - boom - ArenaApp.ImplodeCollapse) / 0.12f) * 0.3f;
        float reach = d < 200f ? Math.Min(60f, d - 40f) : 0f;
        e.Pos = e.Disp = home0 + to / d * (reach * pull);
      }
      target.Pos = target.Disp = spots[target];
      // a hit flash on each blow (the white flash the game gives a hurt enemy)
      foreach (var c in clicks) if (tt >= c && tt < c + 2f / 60f) target.Flash = 1f;
      if (tt >= boom + ArenaApp.ImplodeCollapse && tt < boom + ArenaApp.ImplodeCollapse + 2f / 60f) foreach (var e in foes) e.Flash = 1f;
      foreach (var e in foes) e.FireT = 99f;
      UnityEngine.Time.unscaledDeltaTime = 1f / 60f; UnityEngine.Time.unscaledTime += 1f / 60f;
      gm.FixedStep(1f / 60f, new PlayerInput { AimAt = target.Pos });
      gm.Update(1f / 60f);
      me.Pos = me.Disp = home; me.Aim = (target.Pos - home).Angle; me.AimAt = target.Pos;
      foreach (var e in foes) { if (e != target) continue; e.Disp = e.Pos; }
      if (zoom > 1f) typeof(ArenaApp).GetField("camZoom", f2).SetValue(app, zoom);
      if (f < frames) draw.Invoke(app, null);
    }
    UnityEngine.GL.Tris.Clear(); UnityEngine.GUI.Log.Clear();
  }
}
