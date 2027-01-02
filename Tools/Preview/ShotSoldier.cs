using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// SDCLIP=<every> (GPU=1 VIEW=3d; soldier.sh runs it and makes the videos): how the Soldier carries itself (Views/Models/SoldierPose3D.cs), a frame after another
// as it goes to the graphics card (<name>-000.gpu, ...) and <name>.steps. One run may film several: SDJOBS="<name>|<Role>/<WeaponId>|<scene>|<camera>;..." ("<sheet>#<nnn>" for a name: one frame of a sheet)
//   scenes: ready, fire, run, movefire, runfire (runs, turns to shoot, runs on), reload, dodge, alt (the Twin Pistols' Downpour), still (one frame, aiming), cast:<AbilityId> (the real cast), castfire:<AbilityId> (shooting meanwhile), castrun:<AbilityId> (running), press:<AbilityId> (the player's own key press, teleports and dives too; the camera stays)
//   bull (Bulldoze's three charges through a crowd, pressed as you would; the camera stays, or follow=1: total=150,side=130,zoom=2.3)
//   cover (Deployable Cover: a row up, then marched on twice, at a crowd that shoots: total=210,side=150,zoom=2.2)
//   camera (may be left out): aim=, zoom=, side=, up=, tilt=, cast= (the frame it casts on: 20), reach= (px ahead it casts at), ally=1 (someone stands there), total= (frames), foes= (px ahead a crowd stands), shots=1 (enemy bullets come in), at=<n> (that frame only).   SDZOOM (6), SDTILT (56: the camera's, degrees; 30 as in the game), SDAIM (0.5: the way it faces, radians, toward the camera), SDUP (px the camera aims above its feet)
static partial class Shot {
  static V2 Ahead(float face, V2 q) { V2 d = V2.FromAngle(face); return d * q.X + new V2(-d.Y, d.X) * q.Y; }
  static bool SoldierClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("SDCLIP"); if (env == null) return false;
    var inv = System.Globalization.CultureInfo.InvariantCulture; int every = int.Parse(env);
    Func<string, float, float> num = (k, d) => float.Parse(Environment.GetEnvironmentVariable(k) ?? d.ToString(inv), inv);
    float zoom = num("SDZOOM", 6f), tilt = num("SDTILT", 56f), face = num("SDAIM", 0.5f), lift = num("SDUP", 26f);
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    var g = host.Game; g.Bot = false; Action<string, object> set = (k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v);
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; Input.mousePosition = new Vector3(1275f, 5f, 0f);
    foreach (var p in g.Players.Values) if (p != me) p.Pos = p.Disp = new V2(150f, 820f);
    foreach (var job in Environment.GetEnvironmentVariable("SDJOBS").Split(';')) {
      var f = job.Split('|'); Func<string, float, float> own = (k, d) => { var kv = (f.Length > 3 ? f[3] : "").Split(',').FirstOrDefault(x => x.StartsWith(k + "=")); return kv == null ? d : float.Parse(kv.Substring(k.Length + 1), inv); };
      zoom = own("zoom", num("SDZOOM", 6f)); tilt = own("tilt", num("SDTILT", 56f)); face = own("aim", num("SDAIM", 0.5f)); lift = own("up", num("SDUP", 26f)); float beside = own("side", num("SDSIDE", 14f)); string file = f[0], scene = f[2]; var who = f[1].Split('/');
      g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Gadgets.Clear(); g.Minions.Clear(); g.Effects.Clear();
      typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
      me.Role = (Role)Enum.Parse(typeof(Role), who[0]); me.Def = Defs.Get(me.Role); me.Weapon = Defs.WeaponOf((WeaponId)Enum.Parse(typeof(WeaponId), who[1])); me.Kit = me.Weapon.Kit;
      V2 home = new V2(620f, 420f); float near = zoom * Defs.Get(Role.Tank).BodyR / me.Def.BodyR; me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = face; me.FireCd = 0f; me.DrawT = 0f; me.DbReload = 0f; me.DbUsed = 0; me.GlReload = 0f; me.TwinReload = 0f; me.TwinShots = 0; me.RevFanReload = 0f; me.InvulnT = 0f;
      me.TauntT = me.BarrierT = me.BarrierHp = me.UltT = me.TankT = me.DomeT = me.JuggT = me.JuggArmor = me.FoamT = me.AdrenalineT = me.OverdriveT = me.DashT = 0f;
      var far = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Brute, new V2(1500f, 80f), 0f, 0, false });
      int total = scene == "still" ? 1 : scene == "ready" ? 240 : scene == "run" ? 100 : scene == "fire" ? 150 : scene == "movefire" ? 120 : scene == "runfire" ? 200 : scene == "reload" ? 200 : scene == "dodge" ? 90 : 110, n = 0, lead = scene == "run" || scene == "movefire" ? 60 : 40;
      total = (int)own("total", num("SDTOTAL", total)); int only = (int)own("at", -1f); if (only >= 0) total = only + 1;
      var crowd = new List<int>(); float[] ways = { -0.56f, 0.6f, -0.41f }; int[] presses = { 12, 46, 84 };  // (bull: where each charge goes, and the frame it's pressed on)
      if (scene == "bull") {
        me.Slots[0].Id = AbilityId.Bulldoze; me.Slots[0].Charges = 1; me.Slots[0].Timer = 0f; V2 at = home;
        for (int k = 0; k < 3; k++) { V2 d = V2.FromAngle(ways[k]), sd = d.Orthogonal(); for (int q = 0; q < 4; q++) { var foe = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { k == 2 && q == 2 ? EnemyType.Brute : EnemyType.Grunt, at + d * (60f + 34f * q) + sd * (q % 2 == 0 ? 14f : -18f - 8f * k), 0f, 0, false }); foe.SpawnT = 0f; foe.Speed = 0f; foe.MaxHp = foe.Hp = 400f; foe.Facing = (home - foe.Pos).Angle; crowd.Add(foe.Id); } at += d * Game.BullMoves[k].Dist; }
      }
      string press = scene.StartsWith("press:") ? scene.Split(':')[1] : null; int pressAt = (int)own("cast", 20f); var spots = new[] { new V2(own("reach", 130f), 0f) };  // (press: where it's aimed, a press each)
      if (press == "RodCage") spots = new[] { new V2(78f, -70f), new V2(84f, 74f), new V2(206f, 6f) };
      if (press != null) { me.Slots[0].Id = (AbilityId)Enum.Parse(typeof(AbilityId), press); me.Slots[0].MaxCharges = spots.Length; me.Slots[0].Charges = spots.Length; me.Slots[0].Timer = 0f; me.MasteryXp.Clear(); }
      int[] marches = { 12, 72, 124 };  // (cover: the frames its key is pressed on)
      if (scene == "cover") {
        me.Slots[0].Id = AbilityId.DeployableCover; me.Slots[0].MaxCharges = 2; me.Slots[0].Charges = 2; me.Slots[0].Timer = 0f; V2 d = V2.FromAngle(face), sd = new V2(-d.Y, d.X);
        foreach (var q in new[] { new V2(96f, -4f), new V2(82f, 52f), new V2(74f, -96f), new V2(170f, 30f), new V2(166f, -50f), new V2(252f, -8f), new V2(246f, 74f), new V2(262f, -70f), new V2(330f, 20f) }) { var foe = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Grunt, home + d * q.X + sd * q.Y, 0f, 0, false }); foe.SpawnT = 0f; foe.Speed = 0f; foe.MaxHp = foe.Hp = 400f; foe.Facing = (home - foe.Pos).Angle; crowd.Add(foe.Id); }
      }
      if (own("foes", 0f) > 0f) { V2 d = V2.FromAngle(face), sd = new V2(-d.Y, d.X); float ahead = own("foes", 0f); foreach (var q in new[] { new V2(0f, -44f), new V2(14f, 6f), new V2(-4f, 52f), new V2(48f, -22f), new V2(56f, 32f), new V2(36f, -74f), new V2(92f, 4f) }) { var foe = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Grunt, home + d * (q.X + ahead) + sd * q.Y, 0f, 0, false }); foe.SpawnT = 0f; foe.Speed = 0f; foe.MaxHp = foe.Hp = 900f; foe.Facing = (home - foe.Pos).Angle; crowd.Add(foe.Id); } }
      var steps = new List<string>(); bool acted = false; string cast = scene.StartsWith("cast") && scene.Contains(":") ? scene.Split(':')[1] : null;
      for (int i = -lead; i < total; i++) {
        g.State = MatchState.Fighting; me.InvulnT = 0f; me.Hp = me.MaxHp; me.Flash = 0f; far.Pos = far.Disp = scene.EndsWith(":PoisonDart") ? home + V2.FromAngle(face) * 330f : new V2(1500f, 80f);  // (the dart goes to it)
        if (own("ally", 0f) > 0f) {
          if (!g.Players.TryGetValue(77, out var ally)) g.Players[77] = ally = new Player { Id = 77, Name = "", Role = Role.Tank, Def = Defs.Get(Role.Tank), Kit = Kit.Soldier, Weapon = Defs.Weapon(Role.Tank, Kit.Soldier, 0), MaxHp = 100f };
          ally.Pos = ally.Disp = home + V2.FromAngle(face) * own("reach", 260f); ally.Hp = 100f; ally.Aim = face + 3f;
        }
        else g.Players.Remove(77);
        far.FireT = 99f; far.Hp = far.MaxHp = 1e6f;
        foreach (var id in g.Enemies.Keys.ToList()) if (crowd.Contains(id)) g.Enemies[id].FireT = 99f; else if (g.Enemies[id] != far) g.Enemies.Remove(id);
        V2 move = V2.Zero; bool fire = false; float aim = face; var id0 = me.Weapon.Id; bool charge = id0 == WeaponId.Railgun;
        if (scene == "run") move = V2.FromAngle(face);
        else if (scene == "movefire") { move = V2.FromAngle(face + (i < 60 ? 0f : 2.4f)); fire = !charge || (i + 600) % 60 < 52; }
        else if (scene == "fire") fire = i >= 10 && i < 118 && (!charge || i % 66 < 60);
        else if (scene == "still") fire = i > -30;
        else if (press == "Overdrive" || press == "Totality" || press == "StunGun") fire = i > pressAt + 24; else if (scene == "alt") fire = i < 14 || i > 90;  // (the Twin Pistols: Downpour in the middle of a turn)
        else if (scene == "reload") { fire = id0 == WeaponId.DoubleBarrel && (i >= -20 && i < -10 || i >= 10 && i < 20); if (i == 12) { if (id0 == WeaponId.GrenadeLauncher) { me.GlUsed = 9; me.GlReload = Game.GlReloadTime; } if (id0 == WeaponId.TwinRifle) me.TwinReload = Game.TwinReloadTime; if (id0 == WeaponId.Revolver) me.RevFanReload = Game.RevFanReload; } }
        else if (scene == "dodge") move = V2.FromAngle(face); else if (scene.StartsWith("castfire")) fire = true; else if (scene.StartsWith("castrun")) move = V2.FromAngle(face);
        else if (scene == "runfire") { bool sh = i >= 70 && i < 130; aim = sh ? face : face; move = V2.FromAngle(i < 70 ? face : i < 130 ? face + 1.6f : face); fire = sh; }
        if (scene == "cover" && i >= 0 && i % 6 == 0) { var from = g.Enemies.Values.Where(e => crowd.Contains(e.Id) && e.AirT <= 0f).OrderBy(e => (e.Id * 7 + i) % 11).FirstOrDefault(); if (from != null) typeof(Game).GetMethod("SpawnBullet", inst).Invoke(g, new object[] { Defs.SmallShot, from.Pos, (home + V2.FromAngle(face + 1.571f) * ((i * 7 / 6 % 5 - 2) * 22f) - from.Pos).Normalized() * 330f, 0f, 6f, 5f, 0, false, 0f }); }
        if (own("shots", 0f) > 0f && i >= 0 && i < pressAt + 40 && i % 3 == 0) typeof(Game).GetMethod("SpawnBullet", inst).Invoke(g, new object[] { Defs.SmallShot, home + Ahead(face, new V2(150f + i * 17 % 90, (i * 31 / 3 % 7 - 3) * 40f)), V2.FromAngle(face + 3.14f + (i * 13 / 3 % 9 - 4) * 0.05f) * 170f, 0f, 6f, 5f, 0, false, 0f });
        if (scene == "bull") aim = ways[i < presses[1] - 3 ? 0 : i < presses[2] - 3 ? 1 : 2];
        if (cast != null && i >= (int)own("cast", 20f) && !acted) { acted = true; var ab = (AbilityId)Enum.Parse(typeof(AbilityId), cast); int slot = Upgrades.Ability(ab).Choice == AbilityDef.Ult ? Upgrades.UltSlot : 1; if (slot == Upgrades.UltSlot) me.UltPick = (byte)Upgrades.Ability(ab).UltKey; me.Slots[slot].Id = ab; typeof(Game).GetMethod("HostAbility", inst).Invoke(g, new object[] { me.Id, slot, me.Pos + V2.FromAngle(face) * own("reach", 260f), true });
        }
        if (scene == "run" && i > total - 100000) { if ((me.Pos - home).Length > 260f) { V2 d = home - me.Pos; me.Pos = me.Pos + d; me.Disp = me.Pos; } }
        HostInput = () => new PlayerInput { AimAt = press != null ? home + Ahead(face, spots[Math.Max(0, Math.Min(spots.Length - 1, (i - pressAt + 11) / 22))]) : me.Pos + V2.FromAngle(aim) * 320f, Move = move, Fire = fire, Ability = (scene == "bull" ? presses : scene == "cover" ? marches : press != null ? spots.Select((q, k) => pressAt + k * 22).ToArray() : new int[0]).Any(x => i >= x && i < x + (press != null ? 1 : 3)), WeaponAction = scene == "alt" && i >= 14 && i < 17, Dodge = scene == "dodge" && (i == 20 || i == 60) };
        Step(host); me.Disp = me.Pos; me.Flash = 0f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear();
        Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
        set("tdLoaded", true); set("tdTiltV", tilt); var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app);
        set("camZoom", near); set("camFocus", ((scene == "bull" || scene == "cover" || press != null) && own("follow", 0f) == 0f ? home : me.Disp) - new V2(lean.X, -lean.Y) + new V2(beside, -lift) * (zoom / near)); set("trauma", 0f);
        if (only >= 0 ? i == only : i >= 0 && i % every == 0) { GpuRecord(file.Contains("#") ? file.Replace('#', '-') : file + "-" + n++.ToString("000"), true, frame); steps.Add(""); }
        else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
        GL.Tris.Clear(); GUI.Log.Clear();
      }
      if (!file.Contains("#")) File.WriteAllLines(file + ".steps", steps); File.WriteAllText(file.Split('#')[0] + ".log", "");
    }
    Environment.Exit(0); return true;
  }
}
