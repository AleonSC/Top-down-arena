using System;
using System.Collections.Generic;
using System.Reflection;
using Arena;

// HEMOALT=pool|reel|bond|outpour|snap: the Hemomancer's late Alts (Core/HemomancerAlts.cs, Game/HemomancerAltsLook.cs) played through the
// real game, the Alt pressed through the weapon-action key and the shot taken HEMOALTT s later (defaults below):
//   pool    Gore Mortar: a pool under four grunts erupts (0.2)
//   reel    Leech Tendrils: Fire held 1.6 s on two grunts, then Reel (0.12)
//   bond    Transfusion Darts: Blood Bond on a hurt teammate, darts flying into them (1.2)
//   outpour Sanguine Orb: an 80 reserve poured out on two hurt teammates (0.4)
//   snap    Vein Tether: the beam held 2.2 s on a grunt, then Snap (0.14)
// Use with `ZOOM=1.6 shot.sh x hud 1 6 3` (3 players: the teammates).
static partial class Shot {
  static void HemomancerAltsScene() {
    string which = Environment.GetEnvironmentVariable("HEMOALT");
    if (which == null) return;
    var inv = System.Globalization.CultureInfo.InvariantCulture;
    var gm = host.Game; gm.Bot = false;
    var flags = BindingFlags.NonPublic | BindingFlags.Instance;
    var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
    var addZone = typeof(Game).GetMethod("AddZone", flags);
    typeof(ArenaApp).GetField("juiceGame", flags).SetValue(app, gm);
    foreach (var e in gm.Enemies.Values) e.Hp = 0f;
    gm.Props.Clear(); gm.Layout = LayoutId.Open;
    if (gm.Profile != null) foreach (EnemyType et in Enum.GetValues(typeof(EnemyType))) gm.Profile.TagSeen[et.ToString()] = 99;
    for (int i = 0; i < 3; i++) Step(host);
    gm.Bullets.Clear(); gm.Effects.Clear(); gm.Zones.Clear(); gm.Minions.Clear(); gm.Orbs.Clear();
    bool tank = which == "pool" || which == "reel";
    WeaponId wid = which == "pool" ? WeaponId.GoreMortar : which == "reel" ? WeaponId.LeechTendrils : which == "bond" ? WeaponId.TransfusionDarts
      : which == "outpour" ? WeaponId.SanguineOrb : WeaponId.VeinTether;
    me.Kit = Kit.Hemomancer; me.Role = tank ? Role.Tank : Role.Healer; me.Def = Defs.Get(me.Role);
    me.Weapon = Array.Find(Defs.Weapons, w => w.Id == wid);
    foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    me.MaxHp = me.Hp = 400f;
    V2 home = new V2(640f, 450f), aim = home + new V2(260f, 0f);
    var mates = new List<Player>();
    foreach (var q in gm.Players.Values) if (q != me) { q.Firing = false; q.AegisT = 0f; q.UltT = 0f; mates.Add(q); }
    var mateAt = new List<V2>();
    for (int k = 0; k < mates.Count; k++) mateAt.Add(new V2(150f, 820f) + new V2(60f * k, 0f));
    var mobs = new List<Enemy>();
    var pin = new Dictionary<Enemy, V2>();
    Func<EnemyType, V2, bool, Enemy> make = (type, at, hold) => {
      var e = (Enemy)spawn.Invoke(gm, new object[] { type, at, 0f, 0, false });
      e.SpawnT = 0f; e.Hp = e.MaxHp = 900f; e.Pos = e.Disp = at; e.FireT = 99f; e.Speed = 0f; mobs.Add(e); if (hold) pin[e] = at; return e;
    };
    float pressAt = 0.5f, after = 0.2f;
    bool fire = false;
    float fireFrom = 0f;
    switch (which) {
      case "pool":
        V2 spot = home + new V2(230f, 10f);
        foreach (var o in new[] { new V2(-40f, -30f), new V2(35f, -45f), new V2(50f, 30f), new V2(-25f, 50f) }) make(EnemyType.Grunt, spot + o, true);
        make(EnemyType.Grunt, spot + new V2(10f, -200f), true);
        addZone.Invoke(gm, new object[] { ZoneKind.BloodPool, me, spot, Game.ClotPoolRadius, Game.ClotPoolTime + 3f });
        aim = spot; after = 0.2f;
        break;
      case "reel":
        make(EnemyType.Grunt, home + V2.FromAngle(-0.45f) * 165f, true);
        make(EnemyType.Grunt, home + V2.FromAngle(0.02f) * 150f, true);
        make(EnemyType.Grunt, home + V2.FromAngle(0.42f) * 160f, true);
        pressAt = 1.6f; fire = true; after = 0.12f;
        break;
      case "bond":
        if (mates.Count > 0) { mateAt[0] = home + new V2(250f, -90f); mates[0].Hp = mates[0].MaxHp * 0.45f; }
        if (mates.Count > 1) mateAt[1] = home + new V2(-200f, 170f);
        make(EnemyType.Grunt, home + new V2(420f, 120f), true);
        aim = mateAt[0]; pressAt = 0.3f; fire = true; fireFrom = 0.5f; after = 1.2f;
        break;
      case "outpour":
        if (mates.Count > 0) { mateAt[0] = home + new V2(95f, -60f); mates[0].Hp = mates[0].MaxHp * 0.5f; }
        if (mates.Count > 1) { mateAt[1] = home + new V2(-80f, 85f); mates[1].Hp = mates[1].MaxHp * 0.4f; }
        make(EnemyType.Grunt, home + new V2(330f, -40f), true);
        me.Hp = 260f; after = 0.4f;
        break;
      default:  // snap
        make(EnemyType.Grunt, home + new V2(240f, -20f), true);
        aim = home + new V2(240f, -20f); pressAt = 2.2f; fire = true; after = 0.14f;
        break;
    }
    string ts = Environment.GetEnvironmentVariable("HEMOALTT");
    if (ts != null) after = float.Parse(ts, inv);
    int press = (int)Math.Round(pressAt * 60f), frames = (int)Math.Round((pressAt + after) * 60f);
    for (int f = 0; f <= frames; f++) {
      if (which == "outpour") me.BloodReserve = f <= press ? 80f : me.BloodReserve;
      foreach (var e in mobs) { e.FireT = 99f; if (pin.ContainsKey(e) && !(which == "reel" && f >= press)) e.Pos = pin[e]; }
      me.Pos = home; if (which != "outpour") me.Hp = me.MaxHp;
      for (int k = 0; k < mates.Count; k++) { mates[k].Pos = mateAt[k]; mates[k].Firing = false; mates[k].InvulnT = 1f; }
      bool firing = fire && f >= fireFrom * 60f && !(which == "reel" && f > press);
      host.Poll(); gm.FixedStep(1f / 60f, new PlayerInput { AimAt = aim, Fire = firing, WeaponAction = f == press }); gm.Update(1f / 60f);
      foreach (var q in gm.Players.Values) q.Disp = q.Pos;
      foreach (var e in gm.Enemies.Values) e.Disp = e.Pos;
    }
    me.Aim = (aim - home).Angle; me.AimAt = aim;
    Console.Error.WriteLine("hemoalt {0}: enemies {1} zones {2} fx {3}", which, gm.Enemies.Count, gm.Zones.Count, gm.Effects.Count);
  }
}
