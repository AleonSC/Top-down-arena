using System;
using System.Reflection;
using Arena;

// SEALT=<smgauto|smgburst|nova|rod>[,<s after the press>]: the Soldier and Elementalist late Alts (Core/SoldierElementAlts.cs,
// Game/SmgModeLook.cs, Game/ChainRodLook.cs, Game/Views/Models/OrbMoves.cs) played through the real game: you at (520, 450) facing five grunts on the right.
//   smgauto  the Burst SMG firing at the pack that long (default 0.5) in automatic; smgburst: in burst mode, switched just before
//   nova     the Radiant Orb played on the grunts with a hurt ally beside them, then the Supernova (default 1 after: going off)
//   rod      Chain Light's Storm Rod planted in the pack, cast at the grunts nearest you (default 1.6 after the plant)
// Use with mode hud, 2 players, e.g. ZOOM=1.5 CAMAT=660,450 SEALT=rod Tools/Preview/shot.sh rod hud 3 1 2.
static partial class Shot {
  static void SoldierElementAltsScene() {
    string arg = Environment.GetEnvironmentVariable("SEALT");
    if (arg == null) return;
    var inv = System.Globalization.CultureInfo.InvariantCulture;
    var parts = arg.Split(',');
    string which = parts[0];
    var gm = host.Game; gm.Bot = false;
    var flags = BindingFlags.NonPublic | BindingFlags.Instance;
    var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
    var dash = typeof(Game).GetMethod("HostWeaponDash", flags);
    foreach (var e in gm.Enemies.Values) e.Hp = 0f;
    gm.Props.Clear(); gm.Layout = LayoutId.Open;
    if (gm.Profile != null) foreach (EnemyType et in Enum.GetValues(typeof(EnemyType))) gm.Profile.TagSeen[et.ToString()] = 99;
    for (int i = 0; i < 3; i++) Step(host);
    gm.Bullets.Clear(); gm.Effects.Clear(); gm.Zones.Clear(); gm.Minions.Clear(); gm.Orbs.Clear();
    bool smg = which == "smgauto" || which == "smgburst";
    me.Role = Role.Healer; me.Kit = smg ? Kit.Soldier : Kit.Elementalist; me.Def = Defs.Get(me.Role);
    me.Weapon = smg ? Defs.Weapon(Role.Healer, Kit.Soldier, 3) : Defs.Weapon(Role.Healer, Kit.Elementalist, which == "rod" ? 1 : 0);
    me.MaxHp = me.Def.Hp; me.Hp = me.MaxHp; me.AegisT = 0f;
    V2 home = new V2(520f, 450f), pack = new V2(800f, 470f);
    var spots = new[] { new V2(760f, 400f), new V2(820f, 470f), new V2(790f, 530f), new V2(860f, 410f), new V2(740f, 480f) };
    if (which == "rod") spots = new[] { new V2(730f, 390f), new V2(880f, 380f), new V2(700f, 520f), new V2(900f, 520f), new V2(810f, 600f) };
    if (which == "nova") spots = new[] { new V2(770f, 420f), new V2(825f, 455f), new V2(780f, 495f), new V2(990f, 300f), new V2(1000f, 620f) };
    var mobs = new Enemy[spots.Length];
    for (int i = 0; i < spots.Length; i++) {
      var e = (Enemy)spawn.Invoke(gm, new object[] { EnemyType.Grunt, spots[i], 0f, 0, false });
      e.SpawnT = 0f; e.Hp = e.MaxHp = 5000f; e.Pos = e.Disp = spots[i]; e.FireT = 99f; mobs[i] = e;
    }
    Player ally = null;
    foreach (var q in gm.Players.Values) if (q != me) { ally = q; q.Pos = q.Disp = which == "nova" ? new V2(745f, 545f) : new V2(150f, 900f); q.Hp = q.MaxHp * 0.45f; }
    float after = parts.Length > 1 ? float.Parse(parts[1], inv) : smg ? 0.5f : which == "nova" ? 1f : 1.6f;
    int pressAt = which == "nova" ? 50 : 20;
    int frames = pressAt + (int)Math.Round(after * 60f);
    V2 cursor = which == "nova" ? pack + new V2(-10f, 25f) : which == "rod" ? pack : pack;
    for (int f = 0; f <= frames; f++) {
      bool fire = smg && f > pressAt || which == "nova" && f < pressAt || which == "rod" && f > pressAt;
      V2 aim = which == "rod" && f > pressAt ? new V2(720f, 470f) : cursor;
      if (f == pressAt && which != "smgauto") dash.Invoke(gm, new object[] { me.Id, (int)(which == "nova" ? WeaponAlt.Supernova : which == "rod" ? WeaponAlt.StormRod : WeaponAlt.SmgMode), cursor });
      for (int i = 0; i < mobs.Length; i++) { mobs[i].Pos = spots[i]; mobs[i].FireT = 99f; mobs[i].Hp = Math.Max(mobs[i].Hp, 100f); }
      me.Pos = home; me.InvulnT = 1f; me.AegisT = 0f;
      if (ally != null && which == "nova") ally.Pos = new V2(745f, 545f);
      host.Poll(); gm.FixedStep(1f / 60f, new PlayerInput { AimAt = aim, Fire = fire }); gm.Update(1f / 60f);
    }
    foreach (var e in gm.Enemies.Values) e.Disp = e.Pos;
    foreach (var q in gm.Players.Values) q.Disp = q.Pos;
    me.Aim = ((which == "rod" ? new V2(720f, 470f) : cursor) - home).Angle;
    foreach (var bl in new System.Collections.Generic.List<Bullet>(gm.Bullets.Values)) if (bl.Owner != me.Id) gm.Bullets.Remove(bl.Id);
    Console.WriteLine("sealt " + which + ": effects " + gm.Effects.Count + ", burst " + me.SmgBurst + " " + me.SmgShot + ", rod " + me.ChainRodT.ToString("0.0") + ", bullets " + gm.Bullets.Count);
  }
}
