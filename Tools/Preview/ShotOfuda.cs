using System;
using System.Reflection;
using Arena;

// OFUDA=<s>: the Healer Ninja's Ofuda (Core/Ofuda.cs, Core/ToriiGate.cs, Game/Views/Models/SerpentMoves.cs) through the real game, that long in: you at
// (520, 470), Alt pressed at 0.1 s (a Torii Gate ahead), then Fire held from 0.5 s (the Paper Serpent, through the gate) at a grunt and from 1.8 s at a hurt teammate,
// grunts ahead firing small shots. Use with mode hud, 3 players and ZOOM=1.6.
static partial class Shot {
  static void OfudaScene() {
    string ts = Environment.GetEnvironmentVariable("OFUDA");
    if (ts == null) return;
    float secs = float.Parse(ts, System.Globalization.CultureInfo.InvariantCulture);
    var gm = host.Game; gm.Bot = false;
    var flags = BindingFlags.NonPublic | BindingFlags.Instance;
    var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
    foreach (var e in gm.Enemies.Values) e.Hp = 0f;
    gm.Props.Clear(); gm.Layout = LayoutId.Open;
    for (int i = 0; i < 3; i++) Step(host);
    gm.Bullets.Clear(); gm.Effects.Clear(); gm.Zones.Clear(); gm.Minions.Clear(); gm.Orbs.Clear();
    me.Kit = Kit.Ninja; me.Role = Role.Healer; me.Def = Defs.Get(Role.Healer); me.Weapon = Defs.Weapon(Role.Healer, Kit.Ninja, 2);
    foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    V2 home = new V2(520f, 470f);
    var mates = new System.Collections.Generic.List<Player>();
    foreach (var q in gm.Players.Values) if (q != me) mates.Add(q);
    var mateAt = new[] { new V2(290f, -95f), new V2(-60f, 150f) };
    var spots = new[] { new V2(250f, 60f), new V2(300f, 120f), new V2(210f, 150f), new V2(360f, 30f) };
    var foes = new System.Collections.Generic.List<Enemy>();
    foreach (var at in spots) {
      var en = (Enemy)spawn.Invoke(gm, new object[] { EnemyType.Grunt, home + at, 0f, 0, false });
      en.Hp = en.MaxHp = 1e6f; en.SpawnT = 0f; en.FireT = 0.3f + 0.2f * foes.Count; en.Speed = 0f; foes.Add(en);
    }
    int frames = Math.Max(2, (int)Math.Round(secs * 60f));
    var tick = typeof(ArenaApp).GetMethod("SerpentTick", flags);
    for (int f = 0; f < frames; f++) {
      for (int k = 0; k < foes.Count; k++) foes[k].Pos = foes[k].Disp = home + spots[k];
      for (int i = 0; i < mates.Count && i < 2; i++) { mates[i].Pos = mates[i].Disp = home + mateAt[i]; mates[i].Firing = false; if (f == 0) mates[i].Hp = mates[i].MaxHp * 0.45f; }
      me.Pos = me.Disp = home; me.InvulnT = 1f;
      V2 aim = f < 30 ? home + new V2(110f, 20f) : f < 108 ? foes[0].Pos : home + mateAt[0];
      host.Poll(); gm.FixedStep(1f / 60f, new PlayerInput { AimAt = aim, Fire = f >= 30, WeaponAction = f >= 6 && f < 9 }); gm.Update(1f / 60f);
      foreach (var q in gm.Players.Values) q.Disp = q.Pos;
      UnityEngine.Time.deltaTime = 1f / 60f; tick.Invoke(app, null);
    }
    Console.Error.WriteLine("ofuda: {0} charms out, {1} gates", me.Serpent.Charms, System.Linq.Enumerable.Count(gm.Zones.Values, z => z.Kind == ZoneKind.ToriiGate));
  }
}
