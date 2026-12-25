using System;
using System.Reflection;
using Arena;

partial class Shot {
  /// MOCKFIGHT=1: three players against the Warden's faction in the core, standing still (his arena's look: VIEW=3d ZOOM=1.5 CAMAT=800,440). =hive: the Hive Queen's; =queen: herself; =cult: the Twin Reapers'; =twins: the two of them; =court: the Duelist's; =duel: himself with his decoys; =horde: the Lich's; =lich: himself; =penumbral: the Eclipse's; =eclipse: itself; =infall: the Singularity's; =hole: itself with its wells; =quarry: the Colossus's; =colossus: itself, in Crumbling (MOCKSTAGE=0-3 another phase); =larder: the Devourer's; =devourer: itself; =squall: the Storm Herald's; =herald: himself.
  static void ArenaMockScene(Player me) {
    string who = Environment.GetEnvironmentVariable("MOCKFIGHT");
    if (who == null) return;
    ArenaApp.ArByHand = true;  // (the arena rendered in, not a new run's hologram: ArenaCrash.cs)
    var clock = Environment.GetEnvironmentVariable("MOCKTIME");  // MOCKTIME=<seconds>: how far what moves by itself in his arena is (rain, waves, lightning)
    if (clock != null) UnityEngine.Time.time = float.Parse(clock, System.Globalization.CultureInfo.InvariantCulture);
    var g = host.Game; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Minions.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Hazards.Clear();
    var spawn = typeof(Game).GetMethod("SpawnEnemyAt", f2);
    var foe = new V2(1000f, 440f);
    if (Environment.GetEnvironmentVariable("MOCKHEAVY") != null) {  // every other crate a heavy one
      var crates = new System.Collections.Generic.List<Prop>(g.Props.Values);
      for (int i = 0; i < crates.Count; i += 2) if (crates[i].Kind == PropKind.Crate) { g.Props.Remove(crates[i].Id); g.AddProp(PropKind.HeavyCrate, crates[i].Pos).Age = 5f; }
    }
    int n = 0;
    foreach (var p in g.Players.Values) {
      var at = p == me ? new V2(655f, 505f) : n++ == 0 ? new V2(748f, 432f) : new V2(545f, 440f);
      p.Kit = p == me ? Kit.Soldier : n == 1 ? Kit.Knight : Kit.Elementalist;
      p.Role = p == me ? Role.Dps : n == 1 ? Role.Tank : Role.Healer;
      p.Def = Defs.Get(p.Role); p.Weapon = Defs.Weapon(p.Role, p.Kit, 0); p.Hp = p.MaxHp;
      p.Pos = p.Disp = at; p.Aim = (float)Math.Atan2(foe.Y - at.Y, foe.X - at.X);
    }
    Action<EnemyType, float, float> put = (type, x, y) => {
      var at = new V2(x, y);
      var e = (Enemy)spawn.Invoke(g, new object[] { type, at, 0f, 0, false });
      e.SpawnT = 0f; e.Spawning = false; e.Disp = e.Pos = at;
      var to = x < 820f ? me.Pos : new V2(748f, 432f);
      e.Facing = (float)Math.Atan2(to.Y - y, to.X - x);
    };
    Action<byte, float, float, float, float> strike = (kind, x, y, r, done) => {  // (a ring that lightning is about to land in, `done` of it filled)
      int id = 9000 + g.Hazards.Count;
      g.Hazards[id] = new Hazard { Id = id, Kind = kind, Pos = new V2(x, y), Radius = r, Duration = 1.1f, T = 1.1f * (1f - done) };
    };
    if (who == "queen") {
      put(EnemyType.HiveQueen, 985f, 440f);
      put(EnemyType.HiveEgg, 800f, 560f); put(EnemyType.HiveEgg, 1175f, 500f); put(EnemyType.HiveEgg, 1105f, 345f); put(EnemyType.HiveEgg, 800f, 240f);
      put(EnemyType.Shard, 830f, 360f); put(EnemyType.Shard, 875f, 500f); put(EnemyType.Shard, 1180f, 420f); put(EnemyType.HiveBomber, 725f, 540f); put(EnemyType.HiveBomber, 905f, 335f);
    } else if (who == "hive") {
      put(EnemyType.CombShield, 905f, 432f); put(EnemyType.Bumble, 985f, 520f); put(EnemyType.Soldier, 935f, 352f); put(EnemyType.Soldier, 1040f, 400f);
      put(EnemyType.Worker, 862f, 545f); put(EnemyType.Worker, 1090f, 555f); put(EnemyType.Worker, 1005f, 335f); put(EnemyType.Worker, 1060f, 505f);
      put(EnemyType.Hornet, 800f, 352f); put(EnemyType.Hornet, 700f, 372f);
      put(EnemyType.HoneyLobber, 1180f, 372f); put(EnemyType.Stinger, 1140f, 460f); put(EnemyType.Needler, 1230f, 540f); put(EnemyType.Shard, 800f, 268f);
      put(EnemyType.HiveEgg, 772f, 205f); put(EnemyType.HiveEgg, 830f, 216f);
      put(EnemyType.Soldier, 320f, 650f); put(EnemyType.Worker, 420f, 690f);
    } else if (who == "colossus") {
      put(EnemyType.Colossus, 1010f, 430f);
      foreach (var e in g.Enemies.Values) if (e.Type == EnemyType.Colossus) {
        var stage = (ColStage)int.Parse(Environment.GetEnvironmentVariable("MOCKSTAGE") ?? "1");
        e.Colossus = new ColossusState { Stage = stage, TurnT = 999f }; e.Hp = e.MaxHp * new[] { 0.9f, 0.5f, 0.2f, 0.05f }[(int)stage]; e.Radius = Game.ColRadius(e);
      }
      put(EnemyType.Rubble, 800f, 300f); put(EnemyType.Rubble, 842f, 566f); put(EnemyType.Rubble, 1215f, 560f);
    } else if (who == "quarry") {
      put(EnemyType.SlabBearer, 905f, 432f); put(EnemyType.Stomper, 1000f, 525f); put(EnemyType.Quarryman, 935f, 345f); put(EnemyType.Quarryman, 1045f, 405f);
      put(EnemyType.Rubble, 862f, 548f); put(EnemyType.Rubble, 1095f, 560f); put(EnemyType.Rubble, 1010f, 320f); put(EnemyType.Rubble, 800f, 262f);
      put(EnemyType.Driller, 795f, 352f); put(EnemyType.Driller, 700f, 372f);
      put(EnemyType.RockHurler, 1190f, 368f); put(EnemyType.CinderPriest, 1140f, 460f); put(EnemyType.Geomancer, 1230f, 540f);
      put(EnemyType.Quarryman, 320f, 650f); put(EnemyType.Rubble, 420f, 690f);
    } else if (who == "twins") {
      put(EnemyType.ReaperOfDusk, 925f, 385f); put(EnemyType.ReaperOfDawn, 1105f, 500f);
      put(EnemyType.Wisp, 830f, 330f); put(EnemyType.Wisp, 862f, 548f); put(EnemyType.Wisp, 1210f, 380f); put(EnemyType.Acolyte, 800f, 262f); put(EnemyType.Acolyte, 1235f, 535f);
    } else if (who == "cult") {
      put(EnemyType.ScytheWraith, 905f, 432f); put(EnemyType.Gravedigger, 985f, 520f); put(EnemyType.Acolyte, 935f, 345f); put(EnemyType.Acolyte, 862f, 545f);
      put(EnemyType.Acolyte, 1090f, 560f); put(EnemyType.Wisp, 800f, 352f); put(EnemyType.Wisp, 700f, 372f); put(EnemyType.Wisp, 830f, 300f);
      put(EnemyType.BoundWraith, 1000f, 400f); put(EnemyType.Mourner, 1140f, 460f); put(EnemyType.Lamplighter, 1230f, 540f); put(EnemyType.Lamplighter, 1190f, 365f);
      foreach (var e in g.Enemies.Values) if (e.Type == EnemyType.BoundWraith) e.Disp = e.Pos = e.Id < e.LinkId ? new V2(1000f, 385f) : new V2(1072f, 505f);
      put(EnemyType.Shade, 800f, 235f); put(EnemyType.Gravedigger, 320f, 650f); put(EnemyType.Acolyte, 420f, 690f);
    } else if (who == "herald") {
      put(EnemyType.StormHerald, 985f, 430f);
      foreach (var e in g.Enemies.Values) if (e.Type == EnemyType.StormHerald) e.Herald = new HeraldState { Turn = HeraldTurn.Strikes, TurnT = 2.15f };
      put(EnemyType.BallLightning, 835f, 325f); put(EnemyType.BallLightning, 1165f, 470f); put(EnemyType.DustDevil, 862f, 552f); put(EnemyType.DustDevil, 1205f, 372f);
      foreach (var p in g.Players.Values) strike(Game.HazardLightning, p.Pos.X, p.Pos.Y, Game.StrikeRadius, 0.55f);
      strike(Game.HazardLightning, 1090f, 330f, Game.StrikeRadius, 0.55f); strike(Game.HazardLightning, 880f, 600f, Game.StrikeRadius, 0.55f);
    } else if (who == "squall") {
      put(EnemyType.Grounder, 905f, 432f); put(EnemyType.Thunderhead, 1000f, 525f); put(EnemyType.SquallGunner, 935f, 345f); put(EnemyType.SquallGunner, 1200f, 365f);
      put(EnemyType.DustDevil, 862f, 560f); put(EnemyType.DustDevil, 1095f, 505f); put(EnemyType.DustDevil, 800f, 352f); put(EnemyType.DustDevil, 700f, 372f);
      put(EnemyType.Stormcaller, 1060f, 405f); put(EnemyType.Stormcaller, 1235f, 535f); put(EnemyType.Lineman, 1140f, 460f);
      put(EnemyType.BallLightning, 832f, 292f); put(EnemyType.Pylon, 1000f, 300f); put(EnemyType.SquallGunner, 320f, 650f); put(EnemyType.DustDevil, 420f, 690f);
      foreach (var e in g.Enemies.Values) if (e.Type == EnemyType.Pylon) e.Disp = e.Pos = e.Id < e.LinkId ? new V2(1010f, 300f) : new V2(800f, 225f);
      strike(Game.HazardCaller, me.Pos.X, me.Pos.Y, Game.CallerRadius, 0.55f);
      for (int k = 0; k < 3; k++) strike(Game.HazardDownburst, 1000f - 80f - 55f * k, 525f - 8f * k, 30f, 0.75f - 0.2f * k);
    } else if (who == "hole") {
      put(EnemyType.Singularity, 985f, 440f);
      put(EnemyType.GravityWell, 1235f, 535f); put(EnemyType.GravityWell, 800f, 240f);
      put(EnemyType.Debris, 830f, 350f); put(EnemyType.Debris, 868f, 520f); put(EnemyType.Debris, 1150f, 385f); put(EnemyType.Debris, 800f, 590f); put(EnemyType.VoidAcolyte, 1175f, 470f); put(EnemyType.Orbiter, 1090f, 555f);
    } else if (who == "infall") {
      put(EnemyType.Lens, 905f, 432f); put(EnemyType.Collapsar, 1000f, 515f); put(EnemyType.VoidAcolyte, 935f, 345f); put(EnemyType.VoidAcolyte, 1055f, 400f); put(EnemyType.VoidAcolyte, 1110f, 555f);
      put(EnemyType.Debris, 862f, 545f); put(EnemyType.Debris, 800f, 340f); put(EnemyType.Debris, 700f, 372f); put(EnemyType.Debris, 845f, 300f); put(EnemyType.Debris, 1010f, 335f);
      put(EnemyType.Orbiter, 1180f, 372f); put(EnemyType.Pulsar, 1140f, 460f); put(EnemyType.Graviton, 1230f, 540f); put(EnemyType.SmallWell, 640f, 405f); put(EnemyType.WhiteDwarf, 800f, 235f);
      put(EnemyType.Collapsar, 320f, 650f); put(EnemyType.Debris, 420f, 690f);
    } else if (who == "lich") {
      put(EnemyType.Lich, 985f, 425f); put(EnemyType.Phylactery, 1172f, 342f);
      put(EnemyType.Shambler, 838f, 352f); put(EnemyType.Shambler, 880f, 548f); put(EnemyType.Shambler, 1195f, 520f); put(EnemyType.Shambler, 800f, 250f); put(EnemyType.Runner, 700f, 372f);
    } else if (who == "horde") {
      put(EnemyType.Bloater, 905f, 432f); put(EnemyType.Shambler, 985f, 520f); put(EnemyType.Shambler, 935f, 345f); put(EnemyType.Shambler, 1040f, 400f); put(EnemyType.Shambler, 862f, 545f);
      put(EnemyType.Shambler, 1090f, 560f); put(EnemyType.Runner, 800f, 352f); put(EnemyType.Runner, 700f, 372f); put(EnemyType.Crawler, 836f, 478f);
      put(EnemyType.Mender, 1062f, 480f); put(EnemyType.Spitter, 1140f, 460f); put(EnemyType.GraveCaller, 1230f, 540f); put(EnemyType.Shrieker, 1190f, 365f);
      put(EnemyType.Shambler, 800f, 240f); put(EnemyType.Shambler, 320f, 650f); put(EnemyType.Runner, 420f, 690f);
    } else if (who == "duel") {
      put(EnemyType.Duelist, 965f, 440f); put(EnemyType.Decoy, 1150f, 505f); put(EnemyType.Decoy, 1080f, 330f); put(EnemyType.Decoy, 880f, 560f);
      put(EnemyType.Fencer, 800f, 262f); put(EnemyType.Fencer, 1235f, 400f); put(EnemyType.Fencer, 700f, 350f);
      typeof(ArenaApp).GetMethod("DrawWorld", f2).Invoke(app, null);  // (a new game's first frame forgets whom it has seen)
      foreach (var e in g.Enemies.Values) if (e.Type == EnemyType.Decoy) SeenDecoy(e.Id, -9f, 99f, -1f, e.Pos, e.Facing, e.Radius);  // (their entrance over: solid)
    } else if (who == "court") {
      put(EnemyType.Parrier, 905f, 432f); put(EnemyType.Harlequin, 985f, 520f); put(EnemyType.BladeDancer, 935f, 345f); put(EnemyType.BladeDancer, 1040f, 400f);
      put(EnemyType.Fencer, 862f, 545f); put(EnemyType.Fencer, 1090f, 555f); put(EnemyType.Fencer, 1005f, 335f); put(EnemyType.Fencer, 800f, 352f); put(EnemyType.Fencer, 700f, 372f);
      put(EnemyType.Marshal, 1180f, 372f); put(EnemyType.Second, 1140f, 460f); put(EnemyType.Gallant, 1230f, 540f); put(EnemyType.Mummer, 800f, 250f);
      put(EnemyType.BladeDancer, 320f, 650f); put(EnemyType.Fencer, 420f, 690f);
    } else if (who == "eclipse") {
      put(EnemyType.Eclipse, 985f, 430f);
      foreach (var e in g.Enemies.Values) if (e.Type == EnemyType.Eclipse) { e.Hp = e.MaxHp * 0.35f; e.Eclipse = new EclipseState { Step = 0, Stage = EclipseStage.Echoes, Turn = EclipseTurn.Rest }; }
      put(EnemyType.CoronaPriest, 800f, 262f); put(EnemyType.CoronaPriest, 1235f, 535f); put(EnemyType.Ember, 830f, 345f); put(EnemyType.Ember, 862f, 548f); put(EnemyType.Ember, 1190f, 372f);
    } else if (who == "penumbral") {
      put(EnemyType.Moonward, 905f, 432f); put(EnemyType.Gnomon, 985f, 520f); put(EnemyType.CoronaPriest, 935f, 345f); put(EnemyType.CoronaPriest, 1090f, 560f);
      put(EnemyType.Sickle, 1040f, 400f); put(EnemyType.Sickle, 862f, 545f); put(EnemyType.Ember, 800f, 352f); put(EnemyType.Ember, 700f, 372f); put(EnemyType.Ember, 830f, 300f);
      put(EnemyType.Heliograph, 1140f, 460f); put(EnemyType.DuskLobber, 1190f, 365f); put(EnemyType.Nova, 1230f, 540f);
      put(EnemyType.CoronaPriest, 800f, 235f); put(EnemyType.Gnomon, 320f, 650f); put(EnemyType.Sickle, 420f, 690f);
    } else if (who == "devourer") {
      put(EnemyType.Devourer, 985f, 440f);
      put(EnemyType.Morsel, 838f, 352f); put(EnemyType.Morsel, 868f, 552f); put(EnemyType.Morsel, 1150f, 545f); put(EnemyType.Morsel, 1140f, 345f);
      put(EnemyType.Gnawling, 800f, 268f); put(EnemyType.Gnawling, 1225f, 430f);
    } else if (who == "larder") {
      put(EnemyType.CarcassBearer, 905f, 432f); put(EnemyType.Gulper, 985f, 520f); put(EnemyType.Butcher, 935f, 345f); put(EnemyType.Butcher, 1040f, 400f);
      put(EnemyType.Gnawling, 862f, 548f); put(EnemyType.Gnawling, 1090f, 558f); put(EnemyType.Gnawling, 1005f, 335f); put(EnemyType.Gnawling, 800f, 352f); put(EnemyType.Gnawling, 700f, 372f);
      put(EnemyType.BileSpitter, 1185f, 372f); put(EnemyType.MawPriest, 1140f, 460f); put(EnemyType.HookThrower, 1230f, 540f); put(EnemyType.Gutworm, 800f, 235f);
      put(EnemyType.Butcher, 320f, 650f); put(EnemyType.Gnawling, 420f, 690f);
    } else {
      put(EnemyType.RiotShield, 905f, 432f); put(EnemyType.Thug, 985f, 520f); put(EnemyType.Guard, 935f, 352f); put(EnemyType.Guard, 1040f, 400f);
      put(EnemyType.Rioter, 862f, 545f); put(EnemyType.Rioter, 1090f, 555f); put(EnemyType.Rioter, 1005f, 335f);
      put(EnemyType.Shiv, 800f, 352f); put(EnemyType.Shiv, 700f, 372f);
      put(EnemyType.GasGrenadier, 1180f, 372f); put(EnemyType.TaserGuard, 1140f, 460f); put(EnemyType.SecurityGuard, 1230f, 540f); put(EnemyType.Turnkey, 800f, 250f);
      put(EnemyType.Guard, 320f, 650f); put(EnemyType.Rioter, 420f, 690f);
    }
    int next = 9500;  // (theirs from the front, the players' own back at them)
    Action<byte, int, V2, V2, float, int> volley = (kind, owner, from, to, r, count) => {
      var d = to - from; float len = d.Length; d = d / len;
      for (int k = 0; k < count; k++) {
        float at = 34f + (len - 60f) * (k + 0.35f) / count;
        g.Bullets[next] = new Bullet { Id = next, Kind = kind, Owner = owner, Pos = from + d * at, Vel = d * (owner > 0 ? 760f : 300f), Radius = r, Dmg = 8f, Life = 1f, Life0 = 1.5f }; next++;
      }
    };
    bool bees = who == "hive" || who == "queen", cult = who == "cult" || who == "twins" || who == "larder" || who == "devourer" || who == "squall" || who == "herald", court = who == "court" || who == "duel", suns = who == "penumbral" || who == "eclipse", stone = who == "quarry" || who == "colossus", dead = who == "horde" || who == "lich", hole = who == "infall" || who == "hole";
    byte gun = bees || cult || court || suns || stone || dead || hole ? Defs.DpsShot : Defs.FastShot;
    byte first = dead ? Defs.PierceShot : who == "queen" ? Defs.HoneyShot : bees ? Defs.StingBolt : cult || suns || hole ? Defs.SmallShot : who == "court" ? Defs.ThrownDagger : court ? Defs.PierceShot : who == "quarry" ? Defs.MagmaBolt : stone ? Defs.BigShot : Defs.FastShot;
    byte second = who == "queen" ? Defs.HoneyShot : who == "devourer" ? Defs.BileShot : who == "hole" ? Defs.BigShot : bees ? Defs.TracerRound : cult || stone || dead || who == "court" ? Defs.SmallShot : court ? Defs.HollowShot : suns ? Defs.CrescentShot : Defs.FastShot;
    volley(gun, me.Id, me.Pos, new V2(985f, 520f), 4f, 5);
    volley(first, 0, new V2(1140f, 460f), new V2(748f, 432f), first == Defs.MagmaBolt ? 8f : first == Defs.BigShot ? 10f : 6f, 3);
    volley(second, 0, new V2(1230f, 540f), me.Pos, 6f, 4);
    volley(Defs.FastShot, 0, new V2(238f, 342f), new V2(545f, 440f), 6f, 2);
    volley(Defs.FastShot, 0, new V2(1362f, 558f), new V2(1000f, 470f), 6f, 1);
  }
}
