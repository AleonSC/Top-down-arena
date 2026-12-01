using System;
using System.Collections.Generic;
using System.Reflection;
using Arena;

// NEALT=gale|bulldoze|triage|overdrive [NEALTT=<s after the press>]: the late Alts of the Spirit Fan and the robot weapons
// (Core/NinjaEngineerAlts.cs, Game/NinjaEngineerAltsLook.cs) played through the real game, the Alt pressed 0.3 s in:
//   gale: you a Healer Ninja at (520, 450), enemy shots coming in and grunts in front, a hurt friend at (650, 540) (default 0.2 s);
//   bulldoze: you a Tank Engineer, the Tank Bot charging from (470, 450) through a line of grunts to (880, 450) (0.25 s: mid-charge;
//     0.5 s: the stop and the taunt);
//   triage: you a Healer Engineer, the Medic Bot dashing to a hurt friend at (820, 540) (0.3 s: the heal);
//   overdrive: you a DPS Engineer, the Assault Bot glowing hot on a pack (1 s).
// Use with `ZOOM=1.4 CAMAT=660,460 shot.sh x hud 1 6 2`.
static partial class Shot {
  static void NinjaEngineerAltsScene() {
    string mode = Environment.GetEnvironmentVariable("NEALT");
    if (mode == null) return;
    var inv = System.Globalization.CultureInfo.InvariantCulture;
    float after = float.Parse(Environment.GetEnvironmentVariable("NEALTT") ?? (mode == "gale" ? "0.2" : mode == "bulldoze" ? "0.25" : mode == "triage" ? "0.3" : "1"), inv);
    var gm = host.Game; gm.Bot = false;
    var bf = BindingFlags.NonPublic | BindingFlags.Instance;
    var spawn = typeof(Game).GetMethod("SpawnEnemyAt", bf);
    var shoot = typeof(Game).GetMethod("SpawnBullet", bf);
    var spawnM = typeof(Game).GetMethod("SpawnMinion", bf);
    foreach (var e in gm.Enemies.Values) e.Hp = 0f;
    gm.Props.Clear(); gm.Layout = LayoutId.Open;
    if (gm.Profile != null) foreach (EnemyType et in Enum.GetValues(typeof(EnemyType))) gm.Profile.TagSeen[et.ToString()] = 99;
    for (int i = 0; i < 3; i++) Step(host);
    gm.Bullets.Clear(); gm.Effects.Clear(); gm.Zones.Clear(); gm.Minions.Clear(); gm.Orbs.Clear();
    Player friend = null;
    foreach (var q in gm.Players.Values) if (q != me) friend = q;
    bool gale = mode == "gale";
    Role role = gale ? Role.Healer : mode == "bulldoze" ? Role.Tank : mode == "triage" ? Role.Healer : Role.Dps;
    me.Role = role; me.Def = Defs.Get(role); me.Kit = gale ? Kit.Ninja : Kit.Engineer;
    me.Weapon = gale ? Defs.WeaponOf(WeaponId.SpiritFan) : Defs.Weapon(role, Kit.Engineer, 0);
    me.MaxHp = me.Hp = me.Def.Hp; foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    foreach (var q in gm.Players.Values) { q.AegisT = 0f; q.BarrierT = 0f; q.UltT = 0f; }
    V2 mine = gale ? new V2(520f, 450f) : new V2(370f, 470f);
    V2 cursor = gale ? new V2(800f, 450f) : mode == "bulldoze" ? new V2(880f, 450f) : new V2(760f, 450f);
    V2 friendAt = gale ? new V2(650f, 540f) : mode == "triage" ? new V2(820f, 540f) : new V2(200f, 760f);
    var home = new Dictionary<int, V2>();
    Func<EnemyType, V2, Enemy> put = (t, at) => {
      var e = (Enemy)spawn.Invoke(gm, new object[] { t, at, 0f, 0, false });
      e.SpawnT = 0f; e.Hp = e.MaxHp = 5000f; e.Pos = e.Disp = at; e.FireT = 99f; e.Speed = 0f; e.Facing = (mine - at).Angle; home[e.Id] = at; return e; };
    Minion bot = null;
    if (gale) {
      foreach (var at in new[] { new V2(690f, 380f), new V2(720f, 470f), new V2(820f, 400f), new V2(800f, 560f), new V2(940f, 470f) }) put(EnemyType.Grunt, at);
      put(EnemyType.Brute, new V2(660f, 300f));
    } else {
      var kind = Game.BotFor(me.Weapon.Id);
      V2 botAt = mode == "bulldoze" ? new V2(470f, 450f) : mode == "triage" ? new V2(520f, 400f) : new V2(560f, 450f);
      bot = (Minion)spawnM.Invoke(gm, new object[] { kind, me, botAt, -1f, true });
      bot.MaxHp = bot.Hp = Game.BotMaxHp(3, kind); bot.SentT = Game.BotBuild + 1f; bot.Aim = 0f; bot.Disp = bot.Pos;
      if (mode == "bulldoze")
        foreach (var at in new[] { new V2(600f, 462f), new V2(700f, 438f), new V2(790f, 455f), new V2(930f, 380f), new V2(950f, 530f), new V2(1010f, 450f) }) put(EnemyType.Grunt, at);
      else if (mode == "triage")
        foreach (var at in new[] { new V2(640f, 300f), new V2(720f, 330f) }) put(EnemyType.Grunt, at);
      else {
        put(EnemyType.Brute, new V2(770f, 440f));
        foreach (var at in new[] { new V2(720f, 360f), new V2(740f, 540f), new V2(840f, 500f) }) put(EnemyType.Grunt, at);
      }
    }
    int pressF = 18, endF = pressF + Math.Max(1, (int)Math.Round(after * 60f));
    for (int f = 0; f <= endF; f++) {
      me.Pos = mine; me.Aim = (cursor - mine).Angle; me.AimAt = cursor;
      if (friend != null) { friend.Pos = friendAt; friend.Aim = MathX.Pi; friend.Firing = false; }
      foreach (var e in gm.Enemies.Values) { if (home.ContainsKey(e.Id) && e.KnockLeft.IsZero) e.FireT = 99f; }
      if (gale && f == pressF - 6) {  // shots coming in, just before the gust
        foreach (var at in new[] { new V2(650f, 420f), new V2(700f, 500f), new V2(610f, 350f), new V2(720f, 400f), new V2(600f, 560f), new V2(680f, 600f) })
          shoot.Invoke(gm, new object[] { Defs.SmallShot, at, (mine - at).Normalized() * 240f, 0f, 3f, 10f, 0, false, 0f });
        shoot.Invoke(gm, new object[] { Defs.SmallShot, new V2(360f, 470f), new V2(240f, 0f), 0f, 3f, 10f, 0, false, 0f });
      }
      if (f == pressF) {
        if (friend != null) friend.Hp = friend.MaxHp * (mode == "triage" ? 0.3f : 0.55f);
        if (mode == "triage") me.Hp = me.MaxHp * 0.8f;
      }
      host.Poll();
      gm.FixedStep(1f / 60f, new PlayerInput { AimAt = cursor, WeaponAction = f == pressF });
      gm.Update(1f / 60f);
      me.Pos = me.Disp = mine;
      foreach (var q in gm.Players.Values) q.Disp = q.Pos;
      foreach (var e in gm.Enemies.Values) e.Disp = e.Pos;
      foreach (var m in gm.Minions.Values) m.Disp = m.Pos;
    }
    if (friend != null) friend.Pos = friend.Disp = friendAt;
    Console.Error.WriteLine("nealt: " + mode + " " + after + " s after the press");
  }
}
