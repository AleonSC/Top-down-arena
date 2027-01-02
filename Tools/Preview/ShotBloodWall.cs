using System;
using System.Reflection;
using Arena;

// BLOODWALL=<s since the cast> (default 2): the tank Hemomancer's Blood Wall through the real game: cast at a pack of Grunts, who walk into it and are thrown off
// while their shots stop in it; a healer stands behind. BWAIM=<rad> (default -1.1): the way it faces. Use with mode hud, 2 players.
static partial class Shot {
  static void BloodWallScene() {
    string val = Environment.GetEnvironmentVariable("BLOODWALL");
    if (val == null) return;
    var gm = host.Game; gm.Bot = false;
    var flags = BindingFlags.NonPublic | BindingFlags.Instance;
    var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
    var shoot = typeof(Game).GetMethod("SpawnBullet", flags);
    var cast = typeof(Game).GetMethod("HostAbility", flags);
    foreach (var e in gm.Enemies.Values) e.Hp = 0f;
    gm.Props.Clear(); gm.Layout = LayoutId.Open;
    if (gm.Profile != null) foreach (EnemyType et in Enum.GetValues(typeof(EnemyType))) gm.Profile.TagSeen[et.ToString()] = 99;
    for (int i = 0; i < 3; i++) Step(host);
    gm.Bullets.Clear(); gm.Effects.Clear(); gm.Zones.Clear(); gm.Minions.Clear(); gm.Orbs.Clear();
    me.Kit = Kit.Hemomancer; me.Role = Role.Tank; me.Def = Defs.Get(Role.Tank); me.Weapon = Defs.Weapon(Role.Tank, Kit.Hemomancer, 0);
    me.MaxHp = me.Def.Hp * Defs.KitHpMult(Kit.Hemomancer); me.Hp = me.MaxHp; me.ShieldHp = 0f;
    me.Slots[0].Id = AbilityId.BloodWall; me.Slots[0].Charges = 1;
    Player healer = null;
    foreach (var q in gm.Players.Values) if (q != me) { healer = q; q.Kit = Kit.Hemomancer; q.Role = Role.Healer; q.Def = Defs.Get(Role.Healer); q.Weapon = Defs.Weapon(Role.Healer, Kit.Hemomancer, 0); }
    var ci = System.Globalization.CultureInfo.InvariantCulture;
    float secs = float.Parse(val, ci), aim = float.Parse(Environment.GetEnvironmentVariable("BWAIM") ?? "-1.1", ci);
    V2 way = V2.FromAngle(aim), across = way.Orthogonal(), at0 = new V2(640f, 460f) - way * 60f;
    me.Pos = me.Disp = at0; me.Aim = aim;
    if (healer != null) healer.Pos = at0 - way * 46f + across * 30f;
    cast.Invoke(gm, new object[] { 1, 0, at0 + way * 200f, false });
    var mobs = new System.Collections.Generic.List<Enemy>();
    for (int i = 0; i < 6; i++) {
      V2 at = at0 + way * (190f + 28f * (i % 3)) + across * (-120f + 48f * i);
      var e = (Enemy)spawn.Invoke(gm, new object[] { EnemyType.Grunt, at, 0f, 0, false });
      e.SpawnT = 0f; e.Hp = e.MaxHp = 9999f; e.Pos = e.Disp = at; e.FireT = 99f; mobs.Add(e);
    }
    var rng = new Random(3);
    for (int f = 0; f < (int)Math.Round(secs * 60f); f++) {
      foreach (var e in mobs) e.FireT = 99f;
      if (f % 7 == 0 && f > 30) {  // the grunts' shots, at the tank
        var src = mobs[rng.Next(mobs.Count)];
        V2 dv = (me.Pos - src.Pos).Normalized();
        shoot.Invoke(gm, new object[] { Defs.SmallShot, src.Pos + dv * 14f, dv * 260f, 0f, 5f, 8f, 0, false, 0f });
      }
      me.InvulnT = 1f;
      host.Poll(); gm.FixedStep(1f / 60f, new PlayerInput { AimAt = me.Pos + way * 200f }); gm.Update(1f / 60f);
    }
    me.Disp = me.Pos;
    foreach (var q in gm.Players.Values) q.Disp = q.Pos;
    foreach (var e in gm.Enemies.Values) e.Disp = e.Pos;
  }
}
