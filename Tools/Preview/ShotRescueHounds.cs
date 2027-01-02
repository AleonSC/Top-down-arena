using System;
using System.Collections.Generic;
using System.Reflection;
using Arena;

// RHOUNDS=<seconds since the cast> [RHCAP=1]: the Healer Soldier's Rescue Hounds (Core/Abilities/Soldier/RescueHounds.cs,
// Game/Views/Models/RescueHoundsLook.cs) played through the real game: you at (700, 470), the whistle 0.3 s into the scene, grunts and a
// brute ahead and behind, and with 3 players a hurt teammate below you and a downed one above. Try 0.5 (the whistle), 1.4 (the leaps), 2, 3
// (the hauling), 6, 13.2 (the howl). RHCAP=1 mastered. REDUCED=1: Visual effects reduced. RHAT=pack: looks at them instead of you. Use with `GPU=1 VIEW=3d ZOOM=2 shot.sh x hud 3 6 1`.
// RHFILM=<every>,<from>,<to> (frames since the cast) films it instead: `cd Tools/Preview/out; RHFILM=3,0,920 GPU=1 VIEW=3d NINJA=0 NOHUD=1 NOOFFER=1
// mono <the exe shot.sh built> rh 3 0.5 3 hud; CLIPFPS=20 python3 ../katana.py 1120x620 rh` makes rh.mp4 and a sheet, rh.png.
static partial class Shot {
  static void RescueHoundsScene(string film = null, Action frame = null) {
    string ss = film ?? Environment.GetEnvironmentVariable("RHOUNDS");
    if (ss == null) return;
    var inv = System.Globalization.CultureInfo.InvariantCulture;
    var gm = host.Game; gm.Bot = false;
    var flags = BindingFlags.NonPublic | BindingFlags.Instance;
    var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
    var cast = typeof(Game).GetMethod("HostAbility", flags, null, new[] { typeof(int), typeof(int), typeof(V2), typeof(bool) }, null);
    gm.Enemies.Clear(); gm.Props.Clear(); gm.Layout = LayoutId.Open;
    if (gm.Profile != null) foreach (EnemyType et in Enum.GetValues(typeof(EnemyType))) gm.Profile.TagSeen[et.ToString()] = 99;
    for (int i = 0; i < 3; i++) Step(host);
    gm.Bullets.Clear(); gm.Effects.Clear(); gm.Zones.Clear(); gm.Minions.Clear(); gm.Orbs.Clear(); gm.Enemies.Clear();
    me.Kit = Kit.Soldier; me.Role = Role.Healer; me.Def = Defs.Get(Role.Healer); me.Weapon = Defs.Weapon(Role.Healer, Kit.Soldier, 1);
    V2 mine = new V2(700f, 470f);
    var post = new Dictionary<Player, V2>();
    foreach (var q in gm.Players.Values) if (q != me) {
      bool first = post.Count == 0;
      q.Kit = first ? Kit.Engineer : Kit.Ninja; q.Role = Role.Dps; q.Def = Defs.Get(Role.Dps); q.Weapon = Defs.Weapon(Role.Dps, q.Kit, 1);
      q.Hp = first ? q.MaxHp * 0.25f : 0f; q.Downed = !first; post[q] = q.Pos = q.Disp = mine + (first ? new V2(-30f, 118f) : new V2(96f, -150f));
    }
    var mobs = new List<Enemy>();
    Action<EnemyType, float, float, float> put = (type, x, y, hp) => {
      var e = (Enemy)spawn.Invoke(gm, new object[] { type, mine + new V2(x, y), 0f, 0, false });
      e.SpawnT = 0f; e.Spawning = false; e.Hp = e.MaxHp = hp; e.Disp = e.Pos; mobs.Add(e);
    };
    foreach (var v in new[] { new V2(168f, -30f), new V2(150f, 62f), new V2(215f, 18f), new V2(222f, 112f), new V2(252f, -72f), new V2(-150f, -84f), new V2(292f, 40f), new V2(-190f, 60f), new V2(120f, 168f) }) put(EnemyType.Grunt, v.X, v.Y, 75f);
    put(EnemyType.Brute, 285f, -8f, 420f);
    me.UltPick = 3; me.Slots[Upgrades.UltSlot].Id = AbilityId.RescueHounds; me.Slots[Upgrades.UltSlot].Charges = 1; me.Slots[Upgrades.UltSlot].Timer = 0f;
    if (Environment.GetEnvironmentVariable("RHCAP") != null) me.MasteryXp[AbilityId.RescueHounds] = 99999f;
    var q3 = film == null ? null : ss.Split(',');
    int every = q3 == null ? 0 : int.Parse(q3[0]), from = q3 == null ? 0 : int.Parse(q3[1]), frames = q3 == null ? (int)Math.Round((float.Parse(ss, inv) + 0.3f) * 60f) : int.Parse(q3[2]) + 18, n = 0;
    V2 aim = mine + new V2(230f, 10f);
    UnityEngine.Time.deltaTime = 1f / 60f;
    for (int f = 0; f < frames; f++) {
      if (f == 18) cast.Invoke(gm, new object[] { me.Id, Upgrades.UltSlot, mine, false });
      foreach (var id in new List<int>(gm.Enemies.Keys)) if (!mobs.Contains(gm.Enemies[id])) gm.Enemies.Remove(id);
      foreach (var q in post.Keys) { if (!q.Downed && q.Hp > q.MaxHp * 0.3f) q.Hp = Math.Max(q.Hp, q.MaxHp * 0.7f); }
      gm.State = MatchState.Fighting; gm.Orbs.Clear(); gm.Coins.Clear(); me.Hp = me.MaxHp; me.Pos = mine; me.Aim = (aim - mine).Angle; me.AimAt = aim;
      float haul = 0f; Minion dog = null;
      foreach (var m in gm.Minions.Values) if (m.Kind == MinionKind.RescueHound && m.Stacks == Game.HoundHauls) { dog = m; haul = m.Wind; }
      host.Poll(); gm.FixedStep(1f / 60f, new PlayerInput { AimAt = aim });
      foreach (var q in new List<Player>(post.Keys)) {  // (nobody plays them: they stay put, or go where the dog drags them)
        if (dog != null && dog.LinkTo == q.Id && haul > 0.32f && haul < Game.RhRaiseAt && dog.Pos.DistanceTo(post[q]) > Game.RhCollar) post[q] = dog.Pos + (post[q] - dog.Pos).Normalized() * Game.RhCollar;
        q.Pos = q.Disp = post[q]; q.InvulnT = 0.2f; q.Firing = false;
      }
      gm.Update(1f / 60f);
      me.Pos = me.Disp = mine; foreach (var q in post.Keys) q.Disp = q.Pos;
      foreach (var e in gm.Enemies.Values) e.Disp = e.Pos;
      UnityEngine.Time.time += 1f / 60f; UnityEngine.Time.unscaledTime += 1f / 60f; UnityEngine.Time.unscaledDeltaTime = 1f / 60f; UnityEngine.Time.frameCount++;
      if (q3 != null) {
        int at = f - 18; bool take = at >= from && (at - from) % every == 0;
        UnityEngine.Input.mousePosition = new UnityEngine.Vector3(-400f, 360f, 0f);
        foreach (var k in new[] { "tdLean", "aimLine", "trauma" }) typeof(ArenaApp).GetField(k, f2).SetValue(app, k == "tdLean" ? V2.Zero : k == "trauma" ? (object)0f : false);
        typeof(ArenaApp).GetField("camFocus", f2).SetValue(app, mine + (Environment.GetEnvironmentVariable("RHAT") == "pack" && gm.Enemies.Count > 0 ? new V2(150f, -60f) : new V2(30f, -14f))); typeof(ArenaApp).GetField("camZoom", f2).SetValue(app, float.Parse(Environment.GetEnvironmentVariable("ZOOM") ?? "2.4", inv));
        if (take) GpuRecord("rh-" + n++.ToString("0000"), true, frame); else { UnityEngine.Graphics.Card = (m, x, y, z) => { }; frame(); UnityEngine.Graphics.Card = null; }
        UnityEngine.GL.Tris.Clear(); UnityEngine.GUI.Log.Clear();
      }
    }
    if (q3 != null) { System.IO.File.WriteAllLines("rh.steps", new string[n]); Console.Error.WriteLine(n + " frames"); Environment.Exit(0); }
  }
}
