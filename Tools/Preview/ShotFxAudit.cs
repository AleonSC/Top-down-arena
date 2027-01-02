using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// FXAUDIT=<file> (with VIEW=3d, mode hud): the effects of the 3D view, one after another in one run, each in an open arena with grunts round you. A line each:
//   <picture>|fire|<WeaponId>|<seconds>,<seconds>,..[|<zoom>[|<x>,<y>]]     Fire held from 0 (x, y: how far from you the camera looks)
//   <picture>|tap|<WeaponId>|..                                   Fire clicked eight times a second (the Revolver: four shots), one grunt 270 px ahead
//   <picture>|hold|<WeaponId>|..                                  Fire held for a second, then let go (the Revolver: Fan the Hammer), the same grunt
//   <picture>|alt|<WeaponId>|..                                   Alt pressed at 0 (held 0.3 s, then let go)
//   <picture>|cast|<ability's name>|..                            it goes off at 0 (its weapon: the class's first)
//   <picture>|fx|<FxKind>|..                                      that effect alone, from you to 160 px ahead, radius 90, 0.6 s long
//   <picture>|show|<WeaponId>|<times>|<zoom>|<x>,<y>|<field>=<value>;..   nobody acts: you hold it with those fields of Player set (g.<field>: of Game), for its meters,
//                                                                 charges and pips (indicators.txt lists them all)
//   <picture>|foe|<EnemyType>|..|<zoom>|<x>,<y>|<field>=<value>;..   the same with that enemy alone, held 120 px from you: its fields (Boss.<field>: of its fight),
//                                                                 me.<field>, g.<field>; patch=<PatchKind>,<radius>,<age>,<warn>,<life>; lob=<seconds>,<wind-up> (its lob);
//                                                                 cage=<share left>. A place is x:y from you, `me` your id (enemyclocks.txt lists the enemies' and bosses' clocks)
//   <picture>|minion|<MinionKind>|..|<zoom>|<x>,<y>|<field>=<value>;..   the same with that minion of yours, 120 px from you: its fields (Stacks=2: an Assault Bot's Overdrive)
// fire, tap, hold, alt and cast take <field>=<value>;.. of their own in that last place: warm=<seconds> (played on first, so your companions are out and by you: 0 is then),
//   follow=<MinionKind> (the camera looks at the oldest one of yours, x, y from it), weapon=<WeaponId> (what you cast with), foes=0 (nobody round you), warmfire=1 (Fire held through the warm-up), Stats.<field>=<value>, close=<px> (one more grunt that near you), move=Alt|Idle (the Summoner weapon's own clip of that name played at 0), walk=<degrees> (you go that way).
// FXAIM=<degrees>: you aim that way (0 right, 90 down the screen). FXBARE=1: no crosshair and nobody else, for pictures to show.
// A frame each at those times, as it goes to the graphics card, to <picture>-<n>.gpu (fxaudit.py draws them). FXFLAT=<file>: how much of each FxKind's
// drawing lies on the floor, from every frame of the run: kind, frames, share of its light (area x opacity) at z = 0, height of its top.
static partial class Shot {
  sealed class FlatOf { public int Frames; public double Floor, Air; public float Top; }
  static readonly SortedDictionary<string, FlatOf> fxFlat = new SortedDictionary<string, FlatOf>();
  static bool FxAudit(Player me0) {
    string list = Environment.GetEnvironmentVariable("FXAUDIT"); if (list == null) return false;
    var ci = System.Globalization.CultureInfo.InvariantCulture; var gm = host.Game; gm.Bot = false; string flat = Environment.GetEnvironmentVariable("FXFLAT");
    Func<string, FieldInfo> F = n => typeof(ArenaApp).GetField(n, f2 | BindingFlags.Static);
    var spawnAt = typeof(Game).GetMethod("SpawnEnemyAt", f2); var draw = typeof(ArenaApp).GetMethod("DrawWorld", f2); var clearJuice = typeof(ArenaApp).GetMethod("ClearJuice", f2);
    if (flat != null) FxFlatWrap();
    Resources.Shaders = true; Gl.Batched = true; ArenaApp.ViewGpu = true; ArenaApp.ViewPose = true; Graphics.Card = (m, from, n, at) => { };
    Action frame = () => { Gl.Use((Material)F("glMaterial").GetValue(app)); Gl.Begin(); draw.Invoke(app, null); Gl.End(); GL.Tris.Clear(); GUI.Log.Clear(); };
    var home = new V2(640f, 380f); var cursor = home + new V2(190f, -40f); string turn = Environment.GetEnvironmentVariable("FXAIM"); if (turn != null) cursor = home + V2.FromAngle(float.Parse(turn, ci) * MathX.Pi / 180f) * 194f;
    foreach (var line in File.ReadAllLines(list)) {
      if (line.Trim() == "" || line[0] == '#') continue;
      var q = line.Split('|'); var times = q[3].Split(',').Select(s => float.Parse(s, ci)).OrderBy(s => s).ToArray(); float zoom = q.Length > 4 ? float.Parse(q[4], ci) : 2f;
      try {
        gm.Enemies.Clear(); gm.Bullets.Clear(); gm.Effects.Clear(); gm.Zones.Clear(); gm.Hazards.Clear(); gm.Minions.Clear(); gm.Props.Clear(); gm.Layout = LayoutId.Open; gm.RoomsUp = false; gm.LayoutAge = 99f; clearJuice.Invoke(app, null);
        foreach (int id in gm.Players.Keys.ToList()) if (id != me0.Id) gm.Players.Remove(id);
        var me = new Player { Id = me0.Id, Name = me0.Name, Role = Role.Dps, Def = Defs.Get(Role.Dps), Kit = Kit.Soldier, Weapon = Defs.Weapon(Role.Dps, Kit.Soldier, 0) }; gm.Players[me.Id] = me;
        AbilityDef cast = null; int slot = 0; bool tap = q[1] == "tap", hold = q[1] == "hold";
        if (q[1] == "fire" || tap || hold || q[1] == "alt" || q[1] == "show" || q[1] == "foe" || q[1] == "minion") { var w = Defs.WeaponOf(q[1] == "foe" || q[1] == "minion" ? WeaponId.TwinRifle : (WeaponId)Enum.Parse(typeof(WeaponId), q[2])); me.Weapon = w; me.Role = w.Role; me.Kit = w.Kit; }
        else if (q[1] == "cast") { cast = Upgrades.Abilities.First(a => a != null && a.Name == q[2]); slot = cast.Choice == AbilityDef.Ult ? Upgrades.UltSlot : 0; if (cast.Choice != AbilityDef.CardOnly) { me.Kit = cast.Kit; me.Role = cast.Role; me.Weapon = Defs.Weapon(cast.Role, cast.Kit, 0); } }
        var how = new Dictionary<string, string>(); if (q.Length > 6 && !(q[1] == "show" || q[1] == "foe" || q[1] == "minion")) foreach (var h in q[6].Split(';').Where(s => s != "")) how[h.Split('=')[0]] = h.Split('=')[1];
        float warm = how.ContainsKey("warm") ? float.Parse(how["warm"], ci) : 0f; if (how.ContainsKey("weapon")) { me.Weapon = Defs.WeaponOf((WeaponId)Enum.Parse(typeof(WeaponId), how["weapon"])); me.Role = me.Weapon.Role; me.Kit = me.Weapon.Kit; }
        foreach (var h in how) if (h.Key.StartsWith("Stats.")) FxHold(me, h.Key, h.Value, 0);
        me.Def = Defs.Get(me.Role); me.MaxHp = me.Hp = me.Def.Hp * Defs.KitHpMult(me.Kit); me.Pos = me.Disp = home; me.Aim = (cursor - home).Angle; me.AimAt = cursor;
        var ally = new Player { Id = 77, Name = "", Role = Role.Tank, Def = Defs.Get(Role.Tank), Kit = Kit.Knight, Weapon = Defs.Weapon(Role.Tank, Kit.Knight, 0), MaxHp = 100f, Hp = 50f }; ally.Pos = ally.Disp = home + new V2(-110f, 40f); gm.Players[77] = ally;
        var foes = new Dictionary<Enemy, V2>();
        gm.Patches.Clear(); gm.Reapers = null; bool foeOnly = q[1] == "foe";
        if (foeOnly) { var o = new V2(120f, -10f); var e = (Enemy)spawnAt.Invoke(gm, new object[] { (EnemyType)Enum.Parse(typeof(EnemyType), q[2]), home + o, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Disp = e.Pos = home + o; e.Facing = MathX.Pi; foes[e] = home + o;
          if (e.Boss == null) { if (e.Type == EnemyType.Warden) e.Warden = new WardenState(); else if (e.Type == EnemyType.Lich) e.Lich = new LichState(); else if (e.Type == EnemyType.Colossus) e.Colossus = new ColossusState();
            else if (e.Type == EnemyType.HiveQueen) e.Queen = new QueenState(); else if (e.Type == EnemyType.StormHerald) e.Herald = new HeraldState(); else if (e.Type == EnemyType.Eclipse) e.Eclipse = new EclipseState();
            else if (e.Type == EnemyType.Devourer) e.Devour = new DevourState(); }
          if (e.Duel == null && (e.Type == EnemyType.Duelist || e.Type == EnemyType.BladeDancer || e.Type == EnemyType.Gallant || e.Type == EnemyType.Harlequin)) e.Duel = new DuelState { Step = 0 };
          if (e.Type == EnemyType.IronBall) { var w = (Enemy)spawnAt.Invoke(gm, new object[] { EnemyType.Warden, home + new V2(300f, -160f), 0f, 0, false }); w.SpawnT = 0f; w.Spawning = false; w.Warden = w.Warden ?? new WardenState(); foes[w] = w.Pos; } }  // (his ball: drawn with him)
        else foreach (var o in tap || hold ? new[] { V2.FromAngle(me.Aim) * 270f } : new[] { new V2(95f, -35f), new V2(130f, 40f), new V2(190f, -40f), new V2(60f, 95f), new V2(-90f, -60f), new V2(20f, -120f), new V2(240f, 60f) }) {
          var e = (Enemy)spawnAt.Invoke(gm, new object[] { EnemyType.Grunt, home + o, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.MaxHp = e.Hp = 1e6f; e.Speed = 0f; e.FireT = 99f; e.Disp = e.Pos = home + o; foes[e] = home + o; }
        typeof(Game).GetMethod("StaleEnemyIndex", f2).Invoke(gm, null);  // (a line's enemy may take the last one's place: EnemiesOf)
        if (how.ContainsKey("close")) { var at = home + V2.FromAngle(me.Aim) * float.Parse(how["close"], ci); var e = (Enemy)spawnAt.Invoke(gm, new object[] { EnemyType.Grunt, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.MaxHp = e.Hp = 1e6f; e.Speed = 0f; e.FireT = 99f; e.Disp = e.Pos = at; foes[e] = at; }
        if (how.ContainsKey("foes")) { gm.Enemies.Clear(); foes.Clear(); }
        V2 look = q.Length > 5 && q[5] != "" ? new V2(float.Parse(q[5].Split(',')[0], ci), float.Parse(q[5].Split(',')[1], ci)) : new V2(60f, 10f);
        F("camZoom").SetValue(app, zoom); F("camFocus").SetValue(app, home + look); Input.mousePosition = new Vector3(640f, 360f, 0f);
        if (Environment.GetEnvironmentVariable("FXBARE") != null) { F("cursorWantPointer").SetValue(app, true); foreach (int id in gm.Players.Keys.Where(k => k != me.Id).ToList()) gm.Players.Remove(id); }
        Action follow = () => { if (!how.ContainsKey("follow")) return; var kind = (MinionKind)Enum.Parse(typeof(MinionKind), how["follow"]); var one = gm.Minions.Values.Where(k => k.Kind == kind).OrderBy(k => k.Id).FirstOrDefault(); if (one != null) F("camFocus").SetValue(app, one.Disp + look); };
        for (int w = 0; w < warm * 60f; w++) {
          Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.unscaledTime += 1f / 60f; Time.time += 1f / 60f; Time.frameCount++; gm.State = MatchState.Fighting;
          gm.FixedStep(1f / 60f, new PlayerInput { AimAt = cursor, Fire = how.ContainsKey("warmfire") && w < warm * 60f - 50f }); gm.Update(1f / 60f); me.Pos = me.Disp = home; me.Hp = me.MaxHp; me.AimAt = cursor; ally.Hp = 50f; ally.Disp = ally.Pos;
          foreach (var id in gm.Enemies.Keys.ToList()) if (!foes.ContainsKey(gm.Enemies[id])) gm.Enemies.Remove(id);
          foreach (var e in foes.Keys) { e.FireT = 99f; e.Pos = e.Disp = foes[e]; e.Hp = e.MaxHp; } if (w > warm * 60f - 40f) frame(); }
        if (cast != null) { me.Slots[slot].Id = cast.Id; me.Slots[slot].Charges = 1; frame(); typeof(Game).GetMethod("HostAbility", f2).Invoke(gm, new object[] { me.Id, slot, cursor, false }); }
        if (q[1] == "fx") gm.Effects.Add(new Effect { Kind = (FxKind)Enum.Parse(typeof(FxKind), q[2]), Pos = home, Pos2 = home + V2.FromAngle(me.Aim) * 160f, Color = new Rgba(0.5f, 0.8f, 1f), Radius = 90f, Dur = 0.6f });
        if (q[1] == "fx" && q[2] == "PerfectDodge") { var fx = gm.Effects[gm.Effects.Count - 1]; fx.Pos2 = new V2(me.Id, me.Aim); fx.Dur = Game.PerfectDodgeFxTime; fx.Color = me.Def.Color; me.Pos = me.Disp = home + new V2(90f, 30f); }  // (from where you were)
        if (q[1] == "fx" && (q[2] == "CounterHit" || q[2] == "PerfectParry")) {  // (on the grunt nearest you; off your shield)
          var fx = gm.Effects[gm.Effects.Count - 1]; var near = gm.Enemies.Values.OrderBy(k => (k.Pos - me.Pos).Length).First(); bool parry = q[2] == "PerfectParry";
          fx.Pos = parry ? me.Pos + V2.FromAngle(me.Aim) * (me.Def.BodyR + Game.ParryReachOf(me) * 0.55f) : near.Pos; fx.Pos2 = new V2(me.Id, parry ? me.Aim : (near.Pos - me.Pos).Angle);
          fx.Dur = parry ? Game.PerfectFxTime : Game.CounterFxTime; fx.Radius = parry ? Game.ParryArc(me) : near.Radius; fx.Color = me.Def.Color; }
        if (how.ContainsKey("move")) { Func<string, MethodInfo> M = n => typeof(ArenaApp).GetMethod(n, f2 | BindingFlags.Static); var kit = M("SmKitOf").Invoke(null, new object[] { me.Weapon.Id }); var begin = M("SmBegin");
          begin.Invoke(app, new[] { M("SmBodyOf").Invoke(app, new object[] { me }), kit.GetType().GetField(how["move"] + "C").GetValue(kit), Enum.Parse(begin.GetParameters()[2].ParameterType, how["move"]), 0f }); }
        int f = 0, at0 = 0; bool show = q[1] == "show" || foeOnly || q[1] == "minion"; Minion mine = null;
        if (q[1] == "minion") gm.Minions[901] = mine = new Minion { Id = 901, Owner = me.Id, Kind = (MinionKind)Enum.Parse(typeof(MinionKind), q[2]), Pos = home + new V2(120f, -10f), Disp = home + new V2(120f, -10f) };
        var held = show && q.Length > 6 ? q[6].Split(';').Where(s => s != "").Select(s => s.Split('=')).ToArray() : new string[0][];
        if (show) ally.Pos = ally.Disp = home + new V2(-190f, 90f);
        for (; at0 < times.Length; f++) {
          float t = f / 60f; bool shot = t >= times[at0] - 0.001f;
          Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.unscaledTime += 1f / 60f; Time.time += 1f / 60f; Time.frameCount++;
          if (show) { gm.State = MatchState.Fighting; gm.AnimT += 1f / 60f; foreach (var h in held) if (foeOnly) FoeHold(foes.Keys.First(), me, home, h[0], h[1]); else if (mine != null) FxHold(mine, h[0], h[1], 0); else FxHold(h[0].StartsWith("g.") ? (object)gm : me, h[0].StartsWith("g.") ? h[0].Substring(2) : h[0], h[1], foes.Keys.First().Id); }
          else if (f > 0) { gm.State = MatchState.Fighting; gm.FixedStep(1f / 60f, new PlayerInput { AimAt = cursor, Fire = q[1] == "fire" || tap && f % 8 < 4 || hold && t < 1f, WeaponAction = q[1] == "alt" && t < 0.3f, Move = how.ContainsKey("walk") ? V2.FromAngle(float.Parse(how["walk"], ci) * MathX.Pi / 180f) : V2.Zero }); gm.Update(1f / 60f); }
          bool own = (me.Pos - home).Length < 220f; if (!own) me.Pos = home; me.Disp = me.Pos; if (how.ContainsKey("walk")) F("camFocus").SetValue(app, me.Disp + look); me.Hp = me.MaxHp; me.InvulnT = 0f; me.AimAt = cursor; ally.Hp = Math.Max(20f, ally.Hp); ally.Disp = ally.Pos;
          foreach (var id in gm.Enemies.Keys.ToList()) if (!foes.ContainsKey(gm.Enemies[id])) gm.Enemies.Remove(id);
          foreach (var e in foes.Keys) { e.FireT = 99f; if ((e.Pos - foes[e]).Length > 90f) e.Pos = foes[e]; e.Disp = e.Pos; if (!foeOnly) e.Hp = e.MaxHp; }
          follow(); if (shot) { GpuRecord(q[0] + "-" + at0, true, frame); Graphics.Card = (m, from, n, at) => { }; at0++; }
          else frame();
        }
      } catch (Exception ex) { Console.WriteLine("FAILED " + q[0] + " " + q[2] + ": " + (ex.InnerException ?? ex).ToString().Split('\n').Take(4).Aggregate((a, b) => a + " / " + b)); }
    }
    if (flat != null) File.WriteAllLines(flat, fxFlat.Select(k => string.Format(ci, "{0}\t{1}\t{2:0.00}\t{3:0}", k.Key, k.Value.Frames, k.Value.Floor / Math.Max(1e-6, k.Value.Floor + k.Value.Air), k.Value.Top)));
    return true;
  }
  /// One held thing of a `foe` line (above).
  static void FoeHold(Enemy e, Player me, V2 home, string name, string text) {
    var gm = host.Game; var ci = System.Globalization.CultureInfo.InvariantCulture; var v = text.Split(','); Func<int, float> n = i => float.Parse(v[i], ci);
    if (name == "patch") { gm.Patches.Clear(); gm.Patches.Add(1, new PathPatch { Id = 1, Kind = (PatchKind)Enum.Parse(typeof(PatchKind), v[0]), Pos = home + new V2(120f, -10f), R0 = n(1), R1 = n(1), Age = n(2), Warn = n(3), Life = n(4) }); return; }
    if (name == "lob") { gm.Effects.Clear(); gm.Effects.Add(new Effect { Kind = FxKind.GasLob, Pos = home + new V2(20f, 40f), Pos2 = new V2(e.Id, 0.6f), Color = e.Def.Color, Radius = 60f, T = n(0), Dur = n(1) + 0.6f }); return; }
    if (name == "cage") { e.Warden.Cages.Clear(); e.Warden.Cages.Add(new WardenCage { Pos = home, T = Game.CageWarn + 3f, Left = Game.CageHold * n(0), Up = -1f, Prisoner = me.Id }); return; }
    if (name == "hazard") { gm.Hazards.Clear(); gm.Hazards.Add(1, new Hazard { Id = 1, Kind = (byte)n(0), Pos = home + new V2(20f, 0f), Radius = n(1), T = 1f - n(2), Duration = 1f }); return; }
    if (name == "drop") { e.Colossus.Drops.Clear(); e.Colossus.Drops.Add(new ColDrop { Kind = (byte)n(0), From = e.Pos, Pos = home + new V2(20f, 0f), Radius = n(1), T = n(2), Dur = 1f }); return; }
    if (name == "crack") { var k = new ColCrack { From = e.Pos, Ang = MathX.Pi, Max = 320f, Len = 320f * n(0), Seed = 3 }; if (e.Colossus != null) { e.Colossus.Cracks.Clear(); e.Colossus.Cracks.Add(k); } else e.Crack = k; return; }
    if (name == "stomp") { var k = new StompRing { Center = e.Pos, Radius = e.Radius + 6f, Warn = n(0), Gap1 = MathX.Pi, Orbs = e.Colossus != null }; if (e.Colossus != null) { e.Colossus.Rings.Clear(); e.Colossus.Rings.Add(k); } else e.Stomp = k; return; }
    if (name == "drops") { e.Warden.Cages.Clear(); e.Warden.Cages.Add(new WardenCage { Pos = home, T = Game.CageWarn * n(0), Left = Game.CageHold }); return; }
    if (name == "net") { e.Warden.Net = new WardenNet { From = e.Pos, At = home, T = Game.NetFlight * n(0) }; return; }
    if (name == "cell") { e.Queen.Cells.Clear(); int near = Enumerable.Range(0, gm.HiveCells.Length).OrderBy(k => gm.HiveCells[k].DistanceTo(home)).First(); e.Queen.Cells.Add(new QueenCell { Index = (ushort)near, T = Game.CellWarn * n(0) }); return; }
    if (name == "flare") { e.Eclipse.Flares.Clear(); e.Eclipse.Flares.Add(new EclipseFlare { From = e.Pos, Ang = MathX.Pi, T = Game.FlareWarn * n(0) }); return; }
    if (name == "rods") { e.Herald.Rods.Clear(); e.Herald.Arcs.Clear(); e.Herald.Rods.Add(new HeraldRod { Pos = home + new V2(-60f, 60f) }); e.Herald.Rods.Add(new HeraldRod { Pos = home + new V2(100f, 50f) });
      e.Herald.Rods.Add(new HeraldRod { Pos = home + new V2(20f, -60f), Fall = Game.RodFall * (1f - n(0)) }); e.Herald.Arcs.Add(new HeraldArc { A = 0, B = 1, T = 0.6f * n(0), Warn = 0.6f }); return; }
    if (name == "reap") { gm.Reapers = gm.Reapers ?? new ReaperFight(); var k = e.Type == EnemyType.ReaperOfDusk ? gm.Reapers.ReapA : gm.Reapers.ReapB; k.Phase = 1; k.A = MathX.Pi; k.Len = 110f; k.T = Game.ReapMark * n(0); return; }
    if (name == "reapers") { gm.Reapers = gm.Reapers ?? new ReaperFight(); FxHold(gm.Reapers, v[0], v[1], e.Id); return; }
    object on = e; if (name.StartsWith("me.")) { on = me; name = name.Substring(3); } else if (name.StartsWith("g.")) { on = gm; name = name.Substring(2); } else if (name.StartsWith("Boss.")) { on = e.Boss; name = name.Substring(5); }
    if (text.Contains(":")) { var at = text.Split(':'); on.GetType().GetField(name).SetValue(on, home + new V2(float.Parse(at[0], ci), float.Parse(at[1], ci))); return; }
    FxHold(on, name, text == "me" ? me.Id.ToString() : text, e.Id);
  }
  /// A field of `on` (or a property) set from its text; "foe": the first enemy's id.
  static void FxHold(object on, string name, string text, int foe) {
    if (name.StartsWith("Stats.")) { on = ((Player)on).Stats; name = name.Substring(6); }
    var fi = on.GetType().GetField(name, f2 | BindingFlags.Static | BindingFlags.Public) ?? on.GetType().GetField("<" + name + ">k__BackingField", f2); if (fi == null) throw new Exception("no field " + name);
    if (fi.FieldType == typeof(List<int>)) { var l = (List<int>)fi.GetValue(on); l.Clear(); l.AddRange(((Game)host.Game).Enemies.Keys.Take(int.Parse(text))); return; }
    fi.SetValue(on, fi.FieldType == typeof(bool) ? (object)(text == "1") : (fi.FieldType.IsEnum ? Enum.Parse(fi.FieldType, text) : Convert.ChangeType(text == "foe" ? foe.ToString() : text, fi.FieldType, System.Globalization.CultureInfo.InvariantCulture)));
  }
  /// Every effect's look measured as it draws: what it adds to the frame's triangles, on the floor or over it.
  static void FxFlatWrap() {
    var draws = typeof(ArenaApp).GetFields(f2 | BindingFlags.Static).First(k => k.Name == "fxDraws"); var d = (Array)draws.GetValue(app); if (d == null) { d = (Array)typeof(ArenaApp).GetMethod("BuildFxDraws", f2).Invoke(app, null); draws.SetValue(app, d); }
    var V = (PvList<Vector3>)typeof(ArenaApp).GetField("pvV", f2).GetValue(app); var C = (PvList<Color>)typeof(ArenaApp).GetField("pvC", f2).GetValue(app); var T = (PvList<int>)typeof(ArenaApp).GetField("pvT", f2).GetValue(app);
    Func<string, Vector3> vec = n => (Vector3)typeof(ArenaApp).GetField(n, f2).GetValue(app);
    for (int i = 0; i < d.Length; i++) {
      var was = (Delegate)d.GetValue(i); if (was == null) continue; string kind = ((FxKind)i).ToString();
      Action<Effect, float, float> now = (fx, k, t) => {
        int from = T.Count; was.DynamicInvoke(fx, k, t); if (T.Count == from) return;
        FlatOf o; if (!fxFlat.TryGetValue(kind, out o)) fxFlat[kind] = o = new FlatOf(); o.Frames++;
        Vector3 cam = vec("pvCam"), r = vec("pvRight"), u = vec("pvUp"), w = vec("pvFwd");
        for (int j = from; j + 2 < T.Count; j += 3) {
          float hi = 0f; for (int c = 0; c < 3; c++) { var v = V[T[j + c]]; hi = Math.Max(hi, cam.z + v.x * r.z + v.y * u.z + v.z * w.z); }
          double area = Vector3.Cross(V[T[j + 1]] - V[T[j]], V[T[j + 2]] - V[T[j]]).magnitude * 0.5 * (C[T[j]].a + C[T[j + 1]].a + C[T[j + 2]].a) / 3.0;
          if (hi > 1.2f) o.Air += area; else o.Floor += area; o.Top = Math.Max(o.Top, hi);
        }
      };
      d.SetValue(Delegate.CreateDelegate(d.GetType().GetElementType(), now.Target, now.Method), i);
    }
  }
}
