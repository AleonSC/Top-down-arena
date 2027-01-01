using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// NINJACLIP=<show>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d; ninja.sh runs it): what a Ninja's body does, played in the real game, each frame as it goes to the
// graphics card (x-0000.gpu, ...) and x.steps. Shows:
//   ride:Shuriken (Alt tapped, a route drawn round behind them, let go and ridden)
//   stand:<Role>[/<WeaponId>]   run:<Role>[/..]   dodge:<Role>[/..]   move:<Role>[/..] (stands, runs, stops)   reel:<AbilityId>/<WeaponId> (runs, attacks, dodges, casts)   fire:<WeaponId>   alt:<WeaponId>   cast:<AbilityId>[/<WeaponId>]
// NJKIT=Knight (or any class): its weapons and casts instead of a Ninja's. NJFOLLOW=1: the camera goes with it. NJSTANCE=1: in its other stance (the Great Star, the Fuma orbit, ...). NJSEAT=mate (with NJPLAYERS=2): as a teammate's screen shows it. NJZOOM (4), NJTILT (the camera's degrees; as in the game), NJAIM=<degrees>, NJAT=<x>,<y> (the picture's middle, px from the player), NJFOES=0 (nobody to hit), NJMOVE=<deg> (running that way through it).
static partial class Shot {
  static bool NinjaClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("NINJACLIP"); if (env == null) return false;
    Func<string, string, string> var_ = (k, no) => Environment.GetEnvironmentVariable(k) ?? no;
    var q = env.Split(','); string show = q[0].Split(':')[0], what = q[0].Split(':')[1]; int every = q.Length > 1 ? int.Parse(q[1]) : 1;
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    var parts = what.Split('/'); AbilityDef cast = null; Role role; WeaponDef w = null; var kit = (Kit)Enum.Parse(typeof(Kit), var_("NJKIT", "Ninja"));
    if (show == "cast" || show == "reel") { cast = Upgrades.Ability((AbilityId)Enum.Parse(typeof(AbilityId), parts[0])); role = cast.Role; }
    else if (show == "fire" || show == "alt" || show == "ride") { w = Defs.WeaponOf((WeaponId)Enum.Parse(typeof(WeaponId), parts[0])); role = w.Role; }
    else role = (Role)Enum.Parse(typeof(Role), parts[0]);
    if (parts.Length > 1) w = Defs.WeaponOf((WeaponId)Enum.Parse(typeof(WeaponId), parts[1]));
    if (w == null) w = Defs.Weapon(role, kit, 0);
    V2 home = new V2(700f, 450f); var others2 = g.Players.Values.Where(p => p != me).ToList(); for (int i = 0; i < others2.Count; i++) others2[i].Pos = others2[i].Disp = cast != null && role == Role.Healer && i == 0 ? home + new V2(130f, -36f) : new V2(150f + 40f * i, 820f);
    var ks = var_("NJKEYS", ""); Func<string, int, bool> keys = null;  // NJKEYS="alt 10-13 110-113;fire 80-83;cast 12-16 130-134;move 90-150": when the keys are down, in frames
    if (ks != "") keys = (k, i) => ks.Split(';').Any(l => l.StartsWith(k + " ") && l.Split(' ').Skip(1).Any(r => i >= int.Parse(r.Split('-')[0]) && i < int.Parse(r.Split('-')[1])));
    var there = others2.Select(p => p.Pos).ToList();
    me.Kit = kit; me.Role = role; foreach (var pl in g.Players.Values) pl.Stats = new Stats(); me.Def = Defs.Get(role); me.Weapon = w; me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = F(var_("NJAIM", "0")) * Mathf.Deg2Rad; me.FireCd = 0f; float turn = me.Aim;
    foreach (var sl in me.Slots) sl.Id = AbilityId.None; int slot = cast != null && cast.Choice == AbilityDef.Ult ? Upgrades.UltSlot : 0;
    if (cast != null) { me.Slots[slot].Id = cast.Id; me.Slots[slot].Charges = 1; me.Slots[slot].Timer = 0f; }
    var foes = new Dictionary<Enemy, V2>(); Action<V2, EnemyType> put = (at, type) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; foes[e] = at; };
    bool hits = var_("NJFOES", show == "fire" || show == "alt" || show == "ride" || show == "cast" || show == "reel" ? "1" : "0") == "1"; float dist = F(var_("NJDIST", w.Melee ? "70" : "150")); if (cast != null) dist = show == "reel" ? w.Melee ? 230f : 330f : 130f;
    var spots = var_("NJSPOTS", "");  // NJSPOTS="90,0;166,-22": grunts there (px from you) instead of the three
    if (spots != "") foreach (var sp in spots.Split(';')) put(home + new V2(F(sp.Split(',')[0]), F(sp.Split(',')[1])).Rotated(turn), (EnemyType)Enum.Parse(typeof(EnemyType), var_("NJFOE", "Grunt")));  // (NJFOE=Warden: that one instead of a grunt)
    else if (hits) foreach (float y in new[] { -38f, 0f, 38f }) put(home + new V2(dist + (y == 0f ? 12f : 0f), y).Rotated(turn), EnemyType.Grunt);
    put(new V2(1500f, 80f), EnemyType.Brute);
    float zoom = F(var_("NJZOOM", "4")), tilt = F(var_("NJTILT", "0")); int len = q.Length > 3 ? int.Parse(q[3]) : show == "cast" ? 120 : show == "move" ? 150 : show == "reel" ? 270 : show == "stand" ? 90 : show == "run" ? 120 : show == "dodge" ? 120 : 170, from = q.Length > 2 ? int.Parse(q[2]) : 0;
    var atq = var_("NJAT", hits ? "30,-14" : "0,-14").Split(','); V2 at0 = new V2(F(atq[0]), F(atq[1])); var steps = new List<string>(); int n = 0; V2 cam = home; Input.mousePosition = new Vector3(1275f, 5f, 0f); bool pressed = false; string mv = var_("NJMOVE", "");
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v));
    var seat = var_("NJSEAT", "") == "mate" ? others[0] : host; var seen = seat.Game.Players[me.Id];  // whose screen it is, and the Ninja there
    if (seat != host) { var c = seat.Game; c.Bot = false; c.RoomsUp = false; c.Layout = LayoutId.Open; c.LayoutAge = 5f; seen.Kit = me.Kit; seen.Role = me.Role; seen.Def = me.Def; seen.Weapon = me.Weapon; seen.Stats = new Stats(); foreach (var sl in seen.Slots) sl.Id = AbilityId.None; if (cast != null) seen.Slots[slot].Id = cast.Id; set("session", seat); set("game", c); }
    var feel = var_("NJFEEL", "") == "1" ? new List<string>() : null;  // NJFEEL=1: x.feel, a line a frame: the hit-stop left (s) and how far the picture is shaken (world px at drawScale 1)
    for (int i = -40; i < len; i++) {
      g.State = MatchState.Fighting; me.InvulnT = Math.Min(me.InvulnT, 0.2f); me.Hp = show == "cast" ? me.MaxHp * 0.6f : me.MaxHp; me.Flash = 0f;
      foreach (var id in g.Enemies.Keys.ToList()) if (!foes.ContainsKey(g.Enemies[id])) g.Enemies.Remove(id);
      foreach (var e in foes.Keys) { e.FrostChillT = e.FrozenT = e.IceT = e.IceSlowT = e.WetT = e.WetLeft = e.SlowT = e.SlowT2 = 0f; e.FireT = 99f; e.Hp = e.MaxHp; if (i < 0 || var_("NJFREE", "0") != "1") e.Pos += (foes[e] - e.Pos) * 0.06f; }  // (NJFREE=1: they stay where they're knocked)
      if (var_("NJFOEWALK", "") != "") { var wq = var_("NJFOEWALK", "").Split('-', '/'); if (i >= int.Parse(wq[0]) && i < int.Parse(wq[1])) foreach (var e in foes.Keys) e.Pos += (me.Pos - e.Pos).Normalized() * F(wq[2]); }  // NJFOEWALK="60-110/2.5" (with NJFREE=1): they walk at you between those frames, that many px each
      if (var_("NJLUNGE", "") != "" && i == int.Parse(var_("NJLUNGE", ""))) foreach (var e in foes.Keys) if (e.Duel != null) { var dl = e.Duel; dl.TransT = dl.SaluteT = dl.StaggerT = dl.Ring = 0f; dl.Turn = DuelTurn.Rest; dl.TurnT = 0f; dl.TurnLen = 20f; dl.Blades.Clear(); dl.Dash = DuelDash.Lunge; dl.DashWarn = 0.01f; dl.DashFrom = e.Pos; dl.DashAng = e.Facing = (me.Pos - e.Pos).Angle; dl.DashLen = 520f; dl.DashDone = 0f; }  // NJLUNGE=70 (with NJFOE=Duelist NJFREE=1): he lunges at you at that frame
      if (show == "ride" && i == 0) { foreach (var e in foes.Keys) e.Pos = foes[e]; }
      if (cast != null) for (int k = 0; k < others2.Count; k++) { if (cast.Id != AbilityId.Substitution || i < 12) others2[k].Pos = others2[k].Disp = there[k]; others2[k].Hp = others2[k].MaxHp * 0.5f; }
      V2 move = V2.Zero; bool fire = false, alt = false, dodge = false, ab = false;
      if (show == "run") move = i < 0 ? V2.Zero : new V2(1f, 0f).Rotated(turn);
      if (show == "move") move = i >= 40 && i < 110 ? new V2(1f, 0f).Rotated(turn) : V2.Zero;
      if (show == "dodge") { dodge = i == 10 || i == 66; if (i >= 6 && i < 27) move = V2.FromAngle(F(var_("NJMOVE", "0")) * Mathf.Deg2Rad); if (i >= 62 && i < 83) move = V2.FromAngle((F(var_("NJMOVE", "0")) + 180f) * Mathf.Deg2Rad); }
      else if (mv != "" && (!ks.Contains("move ") || keys("move", i))) move = V2.FromAngle(F(mv) * Mathf.Deg2Rad);
      if (show == "fire") fire = i >= 0 && i < len - 30; if (show == "alt") alt = i >= 4 && i < 60; if (keys != null) { alt = keys("alt", i); fire = keys("fire", i); } if (var_("NJSTANCE", "") == "1" && (i < 0 || keys == null)) alt = i >= -30 && i < -27; if (cast != null) ab = show == "reel" ? i >= 186 && i < 190 : i >= 12 && i < 16; if (cast != null && keys != null && ks.Contains("cast ")) ab = keys("cast", i);
      if (cast != null && cast.Id == AbilityId.SpiritAvatar) fire = i >= 84; if (cast != null && cast.Id == AbilityId.AstralProjection) fire = i >= 60 && i < 130;
      if (show == "reel") { move = i >= 18 && i < 60 ? V2.FromAngle(turn) : i >= 118 && i < 136 ? V2.FromAngle(turn + 2.6f) : i >= 226 ? V2.FromAngle(turn + 3f) : V2.Zero; fire = i >= 30 && i < 118 || i >= 136 && i < 176; dodge = i == 120; }
      if (cast != null && cast.Id == AbilityId.GuardiansOath) { ab = false; if (i == 12 && there.Count > 0) typeof(Game).GetMethod("HostAbility", inst).Invoke(g, new object[] { me.Id, slot, there[0], false }); }  /* (past its pick; NJPLAYERS=2: whom it goes to) */ if (cast != null && cast.Id == AbilityId.Excalibur && keys == null) fire = i >= 100;
      if (show == "alt" && w.Id == WeaponId.TwinRifle && i == 0) me.TwinBlasts = 1;  // (a Blowback loaded)
      if (show == "alt" && w.Id == WeaponId.DragonFangKunai && i == 20) { me.KunaiMark = home + V2.FromAngle(turn) * 88f; me.KunaiMarkT = 3f; }  // (somewhere to blink to)
      foreach (var r in var_("NJSHOTS", "").Split(' ').Where(x => x != "")) { var sq = r.Split('-', '/'); if (i < int.Parse(sq[0]) || i >= int.Parse(sq[1]) || (i - int.Parse(sq[0])) % int.Parse(sq[2]) != 0) continue; V2 sh = home + V2.FromAngle(turn + ((i * 7919) % 100 - 50) * 0.011f) * 230f; typeof(Game).GetMethod("SpawnBullet", inst).Invoke(g, new object[] { Defs.SmallShot, sh, (me.Pos - sh).Normalized() * 380f, 0f, 3f, 5f, -1, false, 0f }); }  // NJSHOTS="10-70/5": shots at it from ahead, between those frames, one every so many
      V2 aimAt = me.Pos + V2.FromAngle(turn) * (cast != null ? 140f : 220f); if (cast != null && role == Role.Healer && cast.Choice != AbilityDef.Ult && others2.Count > 0) aimAt = there[0];
      if (show == "ride") { alt = i >= 4 && i < 7; fire = i >= 30 && i < 66; if (i >= 30) { var c = new ArenaApp.KtClip("h 0 40 30 0,.25 120 34 0,.5 205 20 0,.7 240 -24 0,.85 190 -50 0,1 110 -44 0"); float u = Mathf.Clamp01((i - 30) / 34f); aimAt = home + new V2(c.At(0, u, 0f), c.At(1, u, 0f)).Rotated(turn); } }
      HostInput = () => new PlayerInput { AimAt = aimAt, Move = move, Fire = fire, WeaponAction = alt, Dodge = dodge, DodgeHeld = dodge, Ability = ab && slot == 0, Ultimate = ab && slot != 0 };
      Step(host); me.Disp = me.Pos; if (seat != host) { Step(seat); seat.Game.Orbs.Clear(); seat.Game.Coins.Clear(); } g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); pressed |= ab;
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      if (show == "run" || show == "move" || show == "dodge" || mv != "") cam = seen.Disp; else if (show == "reel" || var_("NJFOLLOW", "") == "1" || cast != null && (cast.Id == AbilityId.ShadowStep || cast.Id == AbilityId.Substitution)) cam += (seen.Disp - cam) * (show == "reel" ? 0.12f : 0.3f);
      var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); if (tilt > 0f) { set("tdLoaded", true); set("tdTiltV", tilt); }
      set("camZoom", zoom); set("camFocus", cam - new V2(lean.X, -lean.Y) + at0); if (var_("NJSTILL", "") == "1") { set("trauma", 0f); set("fxShake", 0); }  // (else as the game shakes it)
      if (i >= from && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(var_("NJLABEL", what)); }
      else { Graphics.Card = (m, x, y, z) => { }; frame(); Graphics.Card = null; }
      if (feel != null && i >= 0) { Func<string, float> got = k => (float)typeof(ArenaApp).GetField(k, f2).GetValue(app); feel.Add(string.Format("{0} {1:0.000} {2:0.00} {3:0.00}", i, Mathf.Max(0f, got("holdT")), got("pvShakeX") / zoom, got("pvShakeY") / zoom)); }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    if (feel != null) File.WriteAllLines(name + ".feel", feel); File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}
