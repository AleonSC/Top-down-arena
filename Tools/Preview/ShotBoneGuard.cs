using System;
using System.Reflection;
using Arena;

// BONEGUARD=<seconds into the scene>: the melee Bone Guard (Core/BoneGuard.cs, Game/BoneGuardLook.cs), played through the real
// game like Docs/Mockups/bone-guard-melee.html. BGSCENE picks the scene:
//   combo (default): you hold Fire into three grunts: Sweep, Backhand, Crush; the hits mark them and raise skeletons.
//   squad: three Skeleton Guards (raised at 0) go for the marked grunts.
//   fuse: three skeletons, then Alt at 0.3 s fuses them at the cursor into the Bone Colossus, which goes for a marked brute.
//   feed: the Colossus stands with one skeleton beside it; Alt at 0.3 s feeds it in.
//   models: a lineup, still: three skeletons (one slashing) and the Colossus mid-slam beside a marked grunt (ZOOM=3 CAMAT=520,450).
// The player stands at (420, 450) aiming right: crop about (300, 300)-(800, 600), or ZOOM=2.4 CAMAT=520,450 for the models.
static partial class Shot {
  static void BoneGuardScene() {
    string ts = Environment.GetEnvironmentVariable("BONEGUARD");
    if (ts == null) return;
    string scene = Environment.GetEnvironmentVariable("BGSCENE") ?? "combo";
    var gm = host.Game; gm.Bot = false;
    var flags = BindingFlags.NonPublic | BindingFlags.Instance;
    var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
    var raise = typeof(Game).GetMethod("RaiseSkeleton", flags);
    var fuse = typeof(Game).GetMethod("HostBoneFuse", flags);
    foreach (var e in gm.Enemies.Values) e.Hp = 0f;
    gm.Props.Clear(); gm.Layout = LayoutId.Open;
    if (gm.Profile != null) foreach (EnemyType et in Enum.GetValues(typeof(EnemyType))) gm.Profile.TagSeen[et.ToString()] = 99;
    for (int i = 0; i < 3; i++) Step(host);
    gm.Bullets.Clear(); gm.Effects.Clear(); gm.Zones.Clear(); gm.Orbs.Clear(); gm.Minions.Clear();
    me.Kit = Kit.Summoner; me.Role = Role.Tank; me.Def = Defs.Get(Role.Tank); me.Weapon = Defs.Weapon(Role.Tank, Kit.Summoner, 1);
    me.MaxHp = me.Def.Hp * Defs.KitHpMult(Kit.Summoner); me.Hp = me.MaxHp; me.ShieldHp = 0f; me.BoneFuseCd = 0f; me.BoneCharge = 0;
    foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    foreach (var q0 in gm.Players.Values) { q0.AegisT = 0f; q0.UltT = 0f; }
    V2 home = new V2(420f, 450f);
    int ai = 0;
    foreach (var q in gm.Players.Values) if (q != me) { q.Pos = q.Disp = home + new V2(-60f, ai == 0 ? -150f : 150f); ai++; }
    Func<EnemyType, V2, Enemy> Mob = (type, at) => {
      var e = (Enemy)spawn.Invoke(gm, new object[] { type, at, 0f, 0, false });
      e.SpawnT = 0f; e.Spawning = false; e.Hp = e.MaxHp = 5000f; e.Pos = e.Disp = at; e.FireT = 99f; return e;
    };
    bool combo = scene == "combo", feed = scene == "feed", fused = scene == "fuse", models = scene == "models";
    var grunts = models ? new[] { Mob(EnemyType.Grunt, new V2(640f, 450f)) } : combo
      ? new[] { Mob(EnemyType.Grunt, home + new V2(44f, -26f)), Mob(EnemyType.Grunt, home + new V2(52f, 4f)), Mob(EnemyType.Grunt, home + new V2(42f, 32f)) }
      : new[] { Mob(EnemyType.Grunt, new V2(640f, 380f)), Mob(EnemyType.Brute, new V2(660f, 460f)), Mob(EnemyType.Grunt, new V2(630f, 540f)) };
    foreach (var e in grunts) e.BoneMarkT = combo ? 0f : 99f;
    var pinAt = Array.ConvertAll(grunts, e => e.Pos);  // the combo's grunts stand still (the Crush would shove them out of reach)
    me.Pos = me.Disp = home; me.Aim = 0f;
    var lineup = new System.Collections.Generic.List<Minion>();
    V2[] spots = { new V2(470f, 405f), new V2(505f, 450f), new V2(470f, 495f) };
    if (models) {
      for (int k = 0; k < 3; k++) { var m = (Minion)raise.Invoke(gm, new object[] { me, k }); m.SentT = 9f; lineup.Add(m); }
      var big0 = (Minion)raise.Invoke(gm, new object[] { me, 0 }); big0.SentT = 9f;
      fuse.Invoke(gm, new object[] { me, new V2(585f, 450f) });
      foreach (var m in gm.Minions.Values) m.SentT = 9f;
      for (int k = 0; k < 3; k++) { var m = (Minion)raise.Invoke(gm, new object[] { me, k }); m.SentT = 9f; lineup.Add(m); }
      lineup.RemoveRange(0, 3);
      gm.Effects.Clear();
    }
    else if (!combo) {
      int n = feed ? 3 : 3;
      for (int k = 0; k < n; k++) { var m = (Minion)raise.Invoke(gm, new object[] { me, k }); m.SentT = 9f; m.Pos = m.Disp = home + new V2(60f + 30f * k, -50f + 50f * k); }
      if (feed) {
        fuse.Invoke(gm, new object[] { me, home + new V2(150f, 0f) });
        foreach (var m in gm.Minions.Values) { m.SentT = 9f; m.Hp *= 0.75f; }
        me.BoneFuseCd = 0f;
        var s0 = (Minion)raise.Invoke(gm, new object[] { me, 0 }); s0.SentT = 9f; s0.Pos = s0.Disp = home + new V2(20f, -70f);
        gm.Effects.Clear();
      }
    }
    int frames = (int)Math.Round(float.Parse(ts, System.Globalization.CultureInfo.InvariantCulture) * 60f);
    bool alted = false;
    for (int f = 0; f < frames; f++) {
      float t = f / 60f;
      if ((fused || feed) && !alted && t >= 0.3f) { alted = true; fuse.Invoke(gm, new object[] { me, home + new V2(130f, 0f) }); }
      me.Pos = home; me.InvulnT = 1f;
      V2 aim = combo ? home + new V2(60f, 0f) : home + new V2(170f, 0f);
      host.Poll(); gm.FixedStep(1f / 60f, new PlayerInput { AimAt = aim, Fire = combo }); gm.Update(1f / 60f);
      if (models) {
        for (int k = 0; k < lineup.Count; k++) { var m = lineup[k]; m.Pos = m.Disp = spots[k]; m.Aim = 0f; m.Wind = k == 1 ? 0.3f : 0f; m.SlamT = -1f; m.Cd = 9f; }
        foreach (var m in gm.Minions.Values) if (Game.IsColossus(m)) { m.Pos = m.Disp = new V2(585f, 450f); m.Aim = 0f; m.Wind = 0.72f; m.SlamT = -1f; m.Cd = 9f; m.Hp = m.MaxHp * 0.8f; }
        gm.Effects.RemoveAll(x => x.Kind != FxKind.BoneSlam);
      }
      for (int gi = 0; gi < grunts.Length; gi++) { var e = grunts[gi]; e.Hp = e.MaxHp; e.FireT = 99f; if (!combo) e.BoneMarkT = 99f; if (combo || models) { e.Pos = pinAt[gi]; e.KnockLeft = default(V2); } }
    }
    foreach (var e in gm.Enemies.Values) e.Disp = e.Pos;
    foreach (var q in gm.Players.Values) q.Disp = q.Pos;
    foreach (var m in gm.Minions.Values) m.Disp = m.Pos;
    int small = gm.SkeletonsOf(me);
    Console.Error.WriteLine("boneguard: marks {0}", string.Join(" ", Array.ConvertAll(grunts, e => e.BoneMarkT.ToString("0.0") + "/" + e.BoneMarked + "@" + e.Pos.X.ToString("0"))));
    Console.Error.WriteLine("boneguard {0}: step {1}, charge {2}, skeletons {3}, colossus {4}", scene, me.Combo & 7, me.BoneCharge, small,
      string.Join(",", System.Linq.Enumerable.Select(System.Linq.Enumerable.Where(gm.Minions.Values, m => Game.IsColossus(m)), m => m.Hp.ToString("0") + "/" + m.MaxHp.ToString("0") + " x" + m.Scale.ToString("0.00"))));
  }
}
