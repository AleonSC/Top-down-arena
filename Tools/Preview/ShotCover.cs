using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Arena;

// COVER=<seconds into the scene>: the Tank Soldier's Deployable Cover (Core/DeployableCover.cs, Game/DeployableCoverLook.cs, Views/Models/RampartMoves.cs) played
// through the real game: you at (520, 540) facing the grunts on the right, which fire small shots at you from 0.4 s; the key at 0.5 s (a row comes up),
// 1.5 s and 2.5 s (it marches on). COVERWEAR=1 wears its plates from whole to nearly gone once they're up. COVERBREAK=<s> breaks the one left of the middle at
// that time. COVERWALL=1 in a hall of walls, you up against one (COVERAT=<x>,<y>,<aim in degrees> for another spot). VIEW=3d GPU=1, mode hud, 1 player; CAMAT=640,540.
static partial class Shot {
  static void CoverScene() {
    string ts = Environment.GetEnvironmentVariable("COVER");
    if (ts == null) return;
    var gm = host.Game; gm.Bot = false;
    var flags = BindingFlags.NonPublic | BindingFlags.Instance;
    var inv = System.Globalization.CultureInfo.InvariantCulture;
    var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
    var shoot = typeof(Game).GetMethod("SpawnBullet", flags);
    foreach (var e in gm.Enemies.Values) e.Hp = 0f;
    bool wall = Environment.GetEnvironmentVariable("COVERWALL") != null;
    gm.Props.Clear();
    if (wall) { foreach (var raw in System.IO.File.ReadAllLines("../../../Retired/HubLayouts.txt")) HubLayoutEdits.AddRetired(raw); gm.DevSetLayout(Layouts.IdOf(Environment.GetEnvironmentVariable("COVERLAYOUT") ?? "Twin Lanes")); } else gm.Layout = LayoutId.Open;
    gm.LayoutAge = 5f;
    if (gm.Profile != null) foreach (EnemyType et in Enum.GetValues(typeof(EnemyType))) gm.Profile.TagSeen[et.ToString()] = 99;
    for (int i = 0; i < 3; i++) Step(host);
    gm.Props.Clear(); gm.Bullets.Clear(); gm.Effects.Clear(); gm.Zones.Clear(); gm.Minions.Clear(); gm.Orbs.Clear();
    me.Kit = Kit.Soldier; me.Role = Role.Tank; me.Def = Defs.Get(Role.Tank); me.Weapon = Defs.Weapon(Role.Tank, Kit.Soldier, 0);
    me.MaxHp = me.Def.Hp; me.Hp = me.MaxHp; me.ShieldHp = 0f;
    var spot = (Environment.GetEnvironmentVariable("COVERAT") ?? "520,540,0").Split(',').Select(v => float.Parse(v, inv)).ToArray();
    V2 home = new V2(spot[0], spot[1]), ahead = V2.FromAngle(spot[2] * MathX.Pi / 180f), side = new V2(-ahead.Y, ahead.X), cursor = home + ahead * 360f;
    foreach (var q in gm.Players.Values) if (q != me) q.Pos = q.Disp = new V2(150f, 900f);
    var mobs = new List<Enemy>();
    foreach (var at in new[] { new V2(95f, 10f), new V2(80f, -75f), new V2(175f, 45f), new V2(290f, -40f), new V2(330f, 60f), new V2(360f, -110f), new V2(400f, 10f) }) {
      V2 to = home + ahead * at.X + side * at.Y;
      if (gm.NearSolid(to, 20f)) continue;
      var e = (Enemy)spawn.Invoke(gm, new object[] { EnemyType.Grunt, to, 0f, 0, false });
      e.SpawnT = 0f; e.Hp = e.MaxHp = 5000f; e.Pos = e.Disp = to; e.FireT = 99f; e.Speed = 0f; mobs.Add(e);
    }
    me.Slots[0].Id = AbilityId.DeployableCover; me.Slots[0].MaxCharges = 2; me.Slots[0].Charges = 2; me.Slots[0].Timer = 0f;
    int frames = (int)Math.Round(float.Parse(ts, inv) * 60f);
    string bs = Environment.GetEnvironmentVariable("COVERBREAK");
    int breakAt = bs != null ? (int)Math.Round(float.Parse(bs, inv) * 60f) : -1;
    bool wear = Environment.GetEnvironmentVariable("COVERWEAR") != null;
    var rng = new Random(5);
    for (int f = 0; f < frames; f++) {
      var row = gm.Zones.Values.FirstOrDefault(z => z.Kind == ZoneKind.Cover);
      if (wear && row != null && f == 60) for (int i = 0; i < Game.CoverPlates; i++) { row.BoneHp[i] = row.BoneMax * (1f - 0.15f * i); row.Bones[i] = (byte)(255f * (1f - 0.15f * i)); }
      if (row != null && f == breakAt) { row.BoneHp[2] = 0.01f; V2 at = Game.CoverPlate(row.Pos, row.Aim, 2, out float face); shoot.Invoke(gm, new object[] { Defs.SmallShot, at + V2.FromAngle(face) * 20f, V2.FromAngle(face) * -400f, 0f, 6f, 5f, 0, false, 0f }); }
      if (f >= 24 && f % 6 == 0 && mobs.Count > 0) {
        var e = mobs[rng.Next(mobs.Count)]; V2 to = home + side * ((float)(rng.NextDouble() * 2 - 1) * 60f);
        shoot.Invoke(gm, new object[] { Defs.SmallShot, e.Pos, (to - e.Pos).Normalized() * 260f, 0f, 6f, 5f, 0, false, 0f });
      }
      foreach (var e in mobs) e.FireT = 99f;
      me.Pos = home; me.InvulnT = 1f; me.Aim = ahead.Angle;
      HostInput = () => new PlayerInput { AimAt = cursor, Ability = f == 30 || f == 90 || f == 150 };
      Step(host);
    }
    HostInput = () => new PlayerInput { AimAt = cursor };
    foreach (var e in gm.Enemies.Values) e.Disp = e.Pos;
    foreach (var q in gm.Players.Values) q.Disp = q.Pos;
    Console.WriteLine("cover: " + string.Join("; ", gm.Zones.Values.Where(z => z.Kind == ZoneKind.Cover).Select(z => string.Join(" ", z.Bones))));
  }
}
