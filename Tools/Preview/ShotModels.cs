using System; using System.Linq; using System.Collections.Generic; using UnityEngine;
using Arena;

partial class Shot {
  /// Catches an enemy mid-walk the way it faces, `way` units of ground into its stride (ArenaApp.MsStep: the 3D figures, the Thug from above).
  static void Walking(Enemy e, float way, float speed = 200f) {
    var step = Activator.CreateInstance(typeof(ArenaApp).GetNestedType("MsStep", System.Reflection.BindingFlags.NonPublic));
    Action<string, object> set = (n, v) => step.GetType().GetField(n).SetValue(step, v);
    set("Last", e.Disp); set("Speed", speed); set("Way", way); set("Dir", V2.FromAngle(e.Facing)); set("Frame", Time.frameCount);
    ((System.Collections.IDictionary)typeof(ArenaApp).GetField("msSteps", f2).GetValue(app))[e.Id] = step;
  }

  /// MODELSHEET=<enemies|players|minions|props|zones|shots|cards>[:A,B,C]: those (or all of them) in a grid with no walls, for their 3D models
  /// (Game/Views/Models/Relief.cs). MODELPAGE=<n> the n-th page of MODELPER (default 24); MODELGAP=<units> between them;
  /// MODELTURN=<rad> their facing (default toward you); MODELAGE=<0-1> how far through its life a zone is.
  /// shots: every bullet kind halfway through its flight; cards: a chest card of each LootKind, turning.
  /// HEROFIRE=<s> (with MODELSHEET=players): each of them holding Fire that long, for their weapons mid-swing; HEROALT=<s>: Alt pressed then. HEROREST=<s>: that long with nothing held, for what takes a moment to settle.
  /// MODELPOSE=<walk,way<units of ground into its stride>,wind,wind<how far, 0-1>,shot<s since a Grunt fired>,lob<s into its throw>,stomp<s from lifting its foot>,p<phase>,into<s into that phase>,y<rad turned>,l<Larder stage>,t<its time left>,h<health 0-1>,s<SeenT>,v<variant>,<field of a boss's state>=<value>> (a list's: Rings=Warn@0.2/Radius@60/Center@0*0, one more in it),r<radius>, or one's own after its name (Colossus~Stage=LastStand~ChargeLeft=1): the enemies caught walking (step by their place in the sheet), winding up, ...
  /// e.g. MODELSHEET=enemies VIEW=3d NINJA=0 ZOOM=1.6 CAMAT=640,360 shot.sh x hud -50 9 1 (the Devourer's open arena); bosses only when named
  static void HeroFire(Player me) {
    if (Environment.GetEnvironmentVariable("HEROOLD") == "1") ArenaApp.HeroBlender = false;  // HEROOLD=1: the players and their weapons built in code (HeroBlender.cs)
    string rest = Environment.GetEnvironmentVariable("HEROREST"), ts = rest ?? Environment.GetEnvironmentVariable("HEROFIRE"), alt = Environment.GetEnvironmentVariable("HEROALT"); if (ts == null) return;
    var ic = System.Globalization.CultureInfo.InvariantCulture; var g = host.Game; g.Bot = false; int frames = Mathf.RoundToInt(float.Parse(ts, ic) * 60f), altAt = alt == null ? -1 : Mathf.RoundToInt(float.Parse(alt, ic) * 60f);
    var draw = typeof(ArenaApp).GetMethod("DrawWorld", f2); var at = g.Players.Values.Where(q => q.Id >= 700).ToDictionary(q => q, q => q.Pos); var weaponAct = typeof(Game).GetMethods(f2 | System.Reflection.BindingFlags.Public).FirstOrDefault(m => m.Name == "HostWeaponAction");
    typeof(ArenaApp).GetField("juiceGame", f2).SetValue(app, g); var mat = typeof(ArenaApp).GetField("glMaterial", f2); if (mat.GetValue(app) == null) mat.SetValue(app, new Material(null));
    float dt0 = UnityEngine.Time.deltaTime; if (rest != null) UnityEngine.Time.deltaTime = 1f / 60f;
    for (int f = 0; f < frames; f++) {
      foreach (var q in at) { q.Key.InvulnT = rest == null ? 1f : 0f; q.Key.Firing = q.Key.FiringSeen = rest == null; q.Key.AimAt = q.Value + V2.FromAngle(q.Key.Aim) * 120f; if (f == altAt && weaponAct != null) weaponAct.Invoke(g, weaponAct.GetParameters().Length == 2 ? new object[] { q.Key.Id, q.Key.AimAt } : new object[] { q.Key.Id }); }
      host.Poll(); g.FixedStep(1f / 60f, new PlayerInput { AimAt = me.Pos + new V2(0f, 50f) }); g.Update(1f / 60f); UnityEngine.Time.frameCount++; UnityEngine.Time.time += 1f / 60f;
      foreach (var q in at) q.Key.Disp = q.Key.Pos;
      int keep = GL.Tris.Count; draw.Invoke(app, null); GL.Tris.RemoveRange(keep, GL.Tris.Count - keep);
    }
    UnityEngine.Time.deltaTime = dt0;
  }

  static void ModelSheet(Player me) {
    string sculpt = Environment.GetEnvironmentVariable("SCULPT");  // SCULPT=<-1 off, 0 Facet, 1 Smooth, 2 Neon>: the enemies' figures (Views/Models/Sculpt.cs)
    if (sculpt != null) {
      typeof(ArenaApp).GetField("msOn", f2).SetValue(app, sculpt != "-1");
      typeof(ArenaApp).GetField("msFinish", f2).SetValue(app, Math.Max(0, int.Parse(sculpt)));
    }
    if (Environment.GetEnvironmentVariable("BOSSOLD") == "1") ArenaApp.BossBlender = false;  // BOSSOLD=1: the other bosses built in code, not the Blender ones (BossBlender.cs)
    if (Environment.GetEnvironmentVariable("WARDENOLD") == "1") ArenaApp.WardenBlender = false;  // WARDENOLD=1: the Warden built in code, not the Blender one (WardenBlender.cs)
    if (Environment.GetEnvironmentVariable("HIVEOLD") == "1") ArenaApp.HiveBlender = false;  // HIVEOLD=1: the same for the Hive faction (HiveBlender.cs)
    if (Environment.GetEnvironmentVariable("PENUMBRALOLD") == "1") ArenaApp.PenumbralBlender = false;  // PENUMBRALOLD=1: the same for the Eclipse's faction (PenumbralBlender.cs)
    if (Environment.GetEnvironmentVariable("CULTOLD") == "1") ArenaApp.CultBlender = false;  // CULTOLD=1: the same for the Twin Reapers' cult (CultBlender.cs)
    if (Environment.GetEnvironmentVariable("INFALLOLD") == "1") ArenaApp.InfallBlender = false;  // INFALLOLD=1: the same for the Singularity's faction (InfallBlender.cs)
    if (Environment.GetEnvironmentVariable("SNIPER") != null) ArenaApp.SniperModel = "Sniper" + Environment.GetEnvironmentVariable("SNIPER");
    if (Environment.GetEnvironmentVariable("BASICOLD") == "1") ArenaApp.BasicBlender = false;  // BASICOLD=1: the same for the basic enemies, the Grunt so far (BasicBlender.cs)
    if (Environment.GetEnvironmentVariable("SQUALLOLD") == "1") ArenaApp.SquallBlender = false;  // SQUALLOLD=1: the same for the Storm Herald's faction (SquallBlender.cs)
    if (Environment.GetEnvironmentVariable("COURTOLD") == "1") ArenaApp.CourtBlender = false;  // COURTOLD=1: the same for the Duelist's faction (CourtBlender.cs)
    if (Environment.GetEnvironmentVariable("QUARRYOLD") == "1") ArenaApp.QuarryBlender = false;  // QUARRYOLD=1: the same for the Colossus's faction (QuarryBlender.cs)
    if (Environment.GetEnvironmentVariable("LARDEROLD") == "1") ArenaApp.LarderBlender = false;  // LARDEROLD=1: the same for the Devourer's faction (LarderBlender.cs)
    if (Environment.GetEnvironmentVariable("ZOMBIEOLD") == "1") ArenaApp.ZombieBlender = false;  // ZOMBIEOLD=1: the same for the Lich's horde (ZombieBlender.cs)
    if (Environment.GetEnvironmentVariable("ABILITYOLD") == "1") ArenaApp.AbilityBlender = false;  // ABILITYOLD=1: the same for what the abilities call in (AbilityBlender.cs)
    if (Environment.GetEnvironmentVariable("MODELFINE") != null) ArenaApp.BossLevel = int.Parse(Environment.GetEnvironmentVariable("MODELFINE"));  // MODELFINE=<0-2>: the Blender models at that fineness, however big
    if (Environment.GetEnvironmentVariable("PRISONOLD") == "1") ArenaApp.PrisonBlender = false;  // PRISONOLD=1: the same for the officers, Turnkey, Rioter and Shiv (GuardModel.cs)
    string want = Environment.GetEnvironmentVariable("MODELSHEET");
    if (want == null) return;
    var ic = System.Globalization.CultureInfo.InvariantCulture;
    Func<string, float, float> num = (n, d) => { var v = Environment.GetEnvironmentVariable(n); return v == null ? d : float.Parse(v, ic); };
    var g = host.Game; g.Enemies.Clear(); g.Bullets.Clear(); g.Minions.Clear(); g.Zones.Clear(); g.Props.Clear(); g.Effects.Clear();
    var parts = want.Split(':');
    var names = parts.Length > 1 ? parts[1].Split(',').ToList()
      : parts[0] == "players" ? Enum.GetNames(typeof(Kit)).SelectMany(k => new[] { k + "/Tank", k + "/Healer", k + "/Dps" }).ToList()
      : parts[0] == "shots" ? typeof(Defs).GetFields().Where(q => q.IsLiteral && q.FieldType == typeof(byte)).Select(q => q.Name).ToList()
      : parts[0] == "props" ? "Crate,HeavyCrate,Barrel,Chest,OpenChest,Vector,Orb,BloodOrb,MedOrb,Vest,Turret,WallTurret".Split(',').ToList()
      : parts[0] == "cards" ? Enum.GetNames(typeof(LootKind)).Concat(Enum.GetNames(typeof(LootKind))).ToList() : (parts[0] == "enemies" ? Enum.GetNames(typeof(EnemyType)) : parts[0] == "minions" ? Enum.GetNames(typeof(MinionKind)) : Enum.GetNames(typeof(ZoneKind))).Where(n => n != "None" && n != "RoomTurret" && n != "Warden" && (parts[0] != "enemies" || !Defs.Get((EnemyType)Enum.Parse(typeof(EnemyType), n)).IsBoss) && n != "Decoy" && n != "Gatekeeper").ToList();
    int per = (int)num("MODELPER", 24), page = (int)num("MODELPAGE", 0);
    names = names.Skip(per * page).Take(per).ToList();
    float gap = num("MODELGAP", parts[0] == "zones" ? 130f : 74f);
    int cols = Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt(names.Count * 1.6f)));
    int rows = (names.Count + cols - 1) / cols;
    V2 mid = new V2(640f, 360f);
    foreach (var o in g.Players.Values) if (o != me) o.Pos = o.Disp = new V2(-900f, -900f);
    me.Pos = me.Disp = mid + new V2(0f, rows * gap * 0.5f + 60f);
    me.InvulnT = 0f; me.Aim = MathX.Pi * 0.3f;
    var sp = typeof(Game).GetMethod("SpawnEnemyAt", f2);
    var sm = typeof(Game).GetMethod("SpawnMinion", f2); var az = typeof(Game).GetMethod("AddZone", f2);
    for (int i = 0; i < names.Count; i++) {
      var at = mid + new V2((i % cols - (cols - 1) / 2f) * gap, (i / cols - (rows - 1) / 2f) * gap);
      float face = MathX.Pi / 2f + num("MODELTURN", 0f);
      try {
        if (parts[0] == "players") {  // (MODELSHEET=players[:Knight/Tank,Ninja/Dps/2,Ninja/Dps/Katana]: a class, its role and weapon, by number or name, ~y<rad>: turned so far, ~HamStance=1: a field of its own; MODELPOSE=walk)
          var turned = names[i].Split('~'); var kr = turned[0].Split('/'); foreach (var how in turned.Skip(1)) if (how[0] == 'y') face += float.Parse(how.Substring(1), ic); var role = (Role)Enum.Parse(typeof(Role), kr[1]); var kit = (Kit)Enum.Parse(typeof(Kit), kr[0]);
          g.Players[700 + i] = new Player { Id = 700 + i, Name = "", Role = role, Def = Defs.Get(role), Kit = kit, Weapon = kr.Length > 2 && Enum.TryParse(kr[2], out WeaponId held) && !char.IsDigit(kr[2][0]) ? Defs.WeaponOf(held) : Defs.Weapon(role, kit, kr.Length > 2 ? int.Parse(kr[2]) : 0), Pos = at, Disp = at, Aim = face, Hp = 100f, MaxHp = 100f };
          foreach (var how in turned.Skip(1).Where(h => h.Contains('='))) { var kv = how.Split('='); var at1 = typeof(Player).GetField(kv[0]); at1.SetValue(g.Players[700 + i], Convert.ChangeType(kv[1], at1.FieldType, ic)); }
          if (Environment.GetEnvironmentVariable("MODELPOSE") == "walk") {
            var seen = Activator.CreateInstance(typeof(ArenaApp).GetNestedType("WalkSeen", System.Reflection.BindingFlags.NonPublic), true);
            var walk = (WalkMotion)seen.GetType().GetField("Motion").GetValue(seen); var pl = g.Players[700 + i];
            seen.GetType().GetField("Last").SetValue(seen, at); seen.GetType().GetField("Seen").SetValue(seen, true);
            typeof(ArenaApp).GetMethod("WalkStance", f2).Invoke(app, new object[] { pl, walk });
            float unit = pl.Def.BodyR / 18f * 1.04f;
            walk.Reset(face, unit);
            for (int q = 0; q < 200 && !(q > 60 && Math.Abs(walk.Swing) > 0.97f && walk.Swing > 0f == (i % 2 == 0)); q++) walk.Update(V2.FromAngle(face) * (260f / 120f), face, unit, 1f / 120f);
            ((System.Collections.IDictionary)typeof(ArenaApp).GetField("walks", f2).GetValue(app))[700 + i] = seen;
            typeof(ArenaApp).GetField("walkGame", f2).SetValue(app, g);
          }
        } else if (parts[0] == "shots") {
          bool boss = names[i] == "Boss", shaped = names[i] == "Dart" || names[i] == "Crescent";  // (MODELSHEET=shots:Boss,Dart,Crescent: a boss's shot, the shaped ones)
          byte kind = boss || shaped ? Defs.SmallShot : (byte)typeof(Defs).GetField(names[i]).GetValue(null);
          var b = (Bullet)typeof(Game).GetMethod("SpawnBullet", f2).Invoke(g, new object[] { kind, at, V2.FromAngle(-0.5f + num("MODELTURN", 0f)) * 300f, 0f, 1f, 10f, Defs.IsEnemyShot(kind) ? 0 : me.Id, false, 0f });
          b.Pos = at; b.Life0 = 1f; b.Life = 0.5f; b.FromBoss = boss; if (shaped) b.Look = (ShotLook)Enum.Parse(typeof(ShotLook), names[i]);
        } else if (parts[0] == "cards") {
          var u = System.Array.FindIndex(Upgrades.All, q => (int)q.Rarity == i % 4);
          g.Loots[800 + i] = new Loot { Id = 800 + i, Owner = me.Id, Kind = (LootKind)Enum.Parse(typeof(LootKind), names[i]), Upgrade = Mathf.Max(0, u), Pos = at, Age = 3f + i * 0.37f };
        } else if (parts[0] == "enemies") {
          string type = names[i].Split('~')[0];  // (HiveDrone: a Shard with the Hive Queen in the room, far off)
          if (type == "HiveDrone" && g.TheQueen() == null) { var hq = (Enemy)sp.Invoke(g, new object[] { EnemyType.HiveQueen, at, 0f, 0, false }); hq.SpawnT = 0f; hq.Spawning = false; hq.Pos = hq.Disp = new V2(-3000f, -3000f); }
          var e = (Enemy)sp.Invoke(g, new object[] { type == "HiveDrone" ? EnemyType.Shard : Enum.Parse(typeof(EnemyType), type), at, 0f, 0, false });
          e.SpawnT = 0f; e.Spawning = false; e.Disp = e.Pos = at; e.Facing = face;
          if (Game.IsReaper(e.Type)) g.Reapers = null;  // (staged anew below)
          foreach (var pose in (names[i].Contains("~") ? names[i].Substring(names[i].IndexOf('~') + 1).Replace('~', ',') : Environment.GetEnvironmentVariable("MODELPOSE") ?? "").Split(',')) {
            if (pose == "wind") e.Winding = true;
            else if (pose == "guard") g.TheQueen().Phase = 1;  // (HiveDrone~guard: the swarm shielding her)
            else if (pose.StartsWith("wind")) {  // (so far through its wind-up: a shooter's, or a lunger's by its phase)
              float far = float.Parse(pose.Substring(4), ic); var lunge = new object[] { e, 0f, 0f, false }; e.Winding = true;
              bool lunger = (bool)typeof(ArenaApp).GetMethod("LungeInfo", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, lunge);
              ((Dictionary<int, float>)typeof(ArenaApp).GetField(lunger ? "laneSince" : "aimSince", f2).GetValue(app))[e.Id] = g.AnimT - far * (lunger ? (float)lunge[1] : Game.WindUpOf(e.Type));
            }
            else if (pose.StartsWith("shot")) {  // (a Grunt so many seconds after it fired: BasicBlender.cs)
              var gun = typeof(ArenaApp).GetMethod("FoeGunOf", f2).Invoke(app, new object[] { e });
              gun.GetType().GetField("ShotT").SetValue(gun, g.AnimT - float.Parse(pose.Substring(4), ic));
            }
            else if (pose.StartsWith("hold")) {  // (hold<aim>/<wind>: its eased pose caught that far between low and aiming, as CultEase keeps it)
              Walking(e, 0f, 0f); var held = ((System.Collections.IDictionary)typeof(ArenaApp).GetField("msSteps", f2).GetValue(app))[e.Id]; var to = pose.Substring(4).Split('/');
              var places = new Vector3[16]; for (int q = 0; q < to.Length; q++) places[q] = new Vector3(float.Parse(to[q], ic), 0f, 0f);
              held.GetType().GetField("Places").SetValue(held, places); held.GetType().GetField("PoseT").SetValue(held, g.AnimT);
            }
            else if (pose.StartsWith("lob"))  // (a lobber so many seconds into its throw, which it lets go after 1)
              g.Effects.Add(new Effect { Kind = FxKind.GasLob, Pos = at + V2.FromAngle(e.Facing) * 300f, Pos2 = new V2(e.Id, 1f), Radius = 50f, Dur = 2f, T = float.Parse(pose.Substring(3), ic) });
            else if (pose.StartsWith("stomp")) {  // (a Stomper so many seconds from lifting its foot, which lands after Game.StomperWind)
              float s9 = float.Parse(pose.Substring(5), ic); e.Stomp = new StompRing { Center = e.Pos, Radius = e.Radius + 6f + Math.Max(0f, s9 - Game.StomperWind) * Game.RingSpeed, Warn = Game.StomperWind - s9 };
            }
            else if (pose == "walk") Walking(e, 6f + 21f * (i % 2));
            else if (pose.StartsWith("way")) Walking(e, float.Parse(pose.Substring(3), ic));
            else if (pose.StartsWith("into")) {  // (so many seconds into its phase, for the figures that time their moves by it: FigureMesh.cs FigurePhase)
              Walking(e, 0f, 0f); var its = ((System.Collections.IDictionary)typeof(ArenaApp).GetField("msSteps", f2).GetValue(app))[e.Id];
              its.GetType().GetField("Phase").SetValue(its, (int)e.Phase); its.GetType().GetField("PhaseT").SetValue(its, g.AnimT - float.Parse(pose.Substring(4), ic));
            }
            else if (pose.Contains("=")) {  // (a field of the boss's own state)
              bool reaper = Game.IsReaper(e.Type);  // (theirs is the game's: Game.Reapers; a twin's reap: ReapA=Phase@1/T@0.2)
              if (reaper) g.Reapers = g.Reapers ?? new ReaperFight();
              else if (e.Boss == null) {
                string own = e.Type == EnemyType.HiveQueen ? "Queen" : e.Type == EnemyType.StormHerald ? "Herald" : e.Type == EnemyType.Duelist || CourtKin.Is(e.Type) ? "Duel" : e.Type == EnemyType.Singularity ? "Sing" : e.Type == EnemyType.Devourer ? "Devour" : e.Type.ToString();
                typeof(Enemy).GetField("Boss").SetValue(e, Activator.CreateInstance(typeof(Enemy).GetProperty(own).PropertyType));
              }
              object own2 = reaper ? g.Reapers : (object)e.Boss;
              var kv = pose.Split('='); var ff = own2.GetType().GetField(kv[0]);
              Func<Type, string, object> val = (ty, v) => ty.IsEnum ? Enum.Parse(ty, v) : ty == typeof(V2) ? at + new V2(float.Parse(v.Split('*')[0], ic), float.Parse(v.Split('*')[1], ic)) : Convert.ChangeType(v, ty, ic);
              if (ff.FieldType.IsGenericType) {  // (one more in a list of its: Rings=Warn@0.2/Radius@60/Center@0*0, a place as x*y from it)
                var item = Activator.CreateInstance(ff.FieldType.GetGenericArguments()[0]);
                foreach (var f1 in kv[1].Split('/')) { var fv = f1.Split('@'); var fi = item.GetType().GetField(fv[0]); fi.SetValue(item, val(fi.FieldType, fv[1])); }
                ((System.Collections.IList)ff.GetValue(own2)).Add(item);
              }
              else if (ff.FieldType == typeof(ReaperReap)) foreach (var f1 in kv[1].Split('/')) { var fv = f1.Split('@'); var fi = typeof(ReaperReap).GetField(fv[0]); fi.SetValue(ff.GetValue(own2), val(fi.FieldType, fv[1])); }
              else ff.SetValue(own2, val(ff.FieldType, kv[1]));
            }
            else if (pose.StartsWith("r")) e.Radius = float.Parse(pose.Substring(1), ic);
            else if (pose.StartsWith("p")) e.Phase = byte.Parse(pose.Substring(1));
            else if (pose.StartsWith("y")) e.Facing = face + float.Parse(pose.Substring(1), ic);
            else if (pose.StartsWith("l")) e.LarderStage = byte.Parse(pose.Substring(1));
            else if (pose.StartsWith("s")) e.SeenT = float.Parse(pose.Substring(1), ic);
            else if (pose.StartsWith("t")) e.LarderT = float.Parse(pose.Substring(1), ic);
            else if (pose.StartsWith("h")) e.Hp = e.MaxHp * float.Parse(pose.Substring(1), ic);
            else if (pose.StartsWith("v")) e.Variant = (EnemyVariant)byte.Parse(pose.Substring(1));
          }
        } else if (parts[0] == "props") {  // (MODELSHEET=props[:Crate,OpenChest,Vector,MedOrb,WallTurret]; worn: MODELAGE=0.8)
          string n = names[i]; PropKind pk;
          if (Enum.TryParse(n.Replace("Open", ""), out pk)) {
            var p = g.AddProp(pk, at); p.Age = 2f; p.Hp = p.MaxHp * (1f - num("MODELAGE", 0f));
            if (n == "OpenChest") { p.Open = true; p.OpenT = 0.6f; }
          }
          else if (n == "Vector") g.Coins[9000 + i] = new Coin { Id = 9000 + i, Value = 5, Owner = me.Id, Pos = at, Disp = at };
          else if (n.EndsWith("Turret")) { ((System.Collections.Generic.List<RoomTrap>)typeof(Game).GetField("devTraps", f2).GetValue(g)).Add(new RoomTrap { Kind = TrapKind.Turret, Pos = at, Face = n == "Turret" ? V2.Zero : new V2(0f, 1f) }); var dv = typeof(Game).GetField("devTrapVer", f2); dv.SetValue(g, (int)dv.GetValue(g) + 1); }
          else g.Orbs[9000 + i] = new Orb { Id = 9000 + i, Owner = me.Id, Pos = at, Disp = at, Life = 9f, Blood = n == "BloodOrb", Med = n == "MedOrb", Vest = n == "Vest" };
        } else if (parts[0] == "minions") {
          var m = (Minion)sm.Invoke(g, new object[] { Enum.Parse(typeof(MinionKind), names[i].Split('~')[0]), me, at, 20f, false });
          m.Pos = m.Disp = at; m.T = 12f; if (names[i].EndsWith("~dazed")) m.GuardFrac = 0f; if (m.Kind == MinionKind.Thrall) m.Pact = (byte)EnemyType.Grunt;
          if (m.Kind == MinionKind.ClotCrystal) m.Stacks = Game.CryIdle; if (m.Kind == MinionKind.TunnelWorm || m.Kind == MinionKind.Bee) m.Wind = 1f;
          foreach (var set in names[i].Split('~').Skip(1).Where(q => q.Contains('='))) typeof(Minion).GetField(set.Split('=')[0]).SetValue(m, float.Parse(set.Split('=')[1], ic));  // (Wyvern~Wind=2: a field of its own)
        } else {
          var own = names[i].Split('~'); var k = (ZoneKind)Enum.Parse(typeof(ZoneKind), own[0]);  // (Stampede~age=1.2~Radius=80~Marched=60~Aim=0: seconds in, its own fields; bones=<n>)
          var z = (Zone)az.Invoke(g, new object[] { k, me, at, num("MODELRADIUS", gap * 0.4f), 10f });
          z.T = 10f * (1f - num("MODELAGE", 0.4f));
          foreach (var set in own.Skip(1)) {
            var kv = set.Split('='); float v = float.Parse(kv[1], ic);
            if (kv[0] == "age") z.T = z.Duration - v;
            else if (kv[0] == "bones") { z.Bones = new byte[(int)v]; for (int b = 0; b < z.Bones.Length; b++) z.Bones[b] = (byte)(255 - b * 60 % 240); }
            else typeof(Zone).GetField(kv[0]).SetValue(z, v);
          }
        }
      } catch (Exception x) { Console.Error.WriteLine(names[i] + ": " + (x.InnerException ?? x).Message); }
    }
    Console.Error.WriteLine("sheet: " + string.Join(" ", names));
  }
}
