using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// THUGCLIP=<toss|rush>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d; thugclip.sh runs it): the Warden's Thug fighting for real, by the game's own rules (Core/ThugPunch.cs, Core/ThugToss.cs):
// only you and who starts where are set here. toss: a Rioter thrown at you, then one it drops as it's hit. rush: through a Rioter, a miss, again, into a wall.
static partial class Shot {
  static bool ThugRealClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("THUGCLIP"); if (env == null) return false;
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; const float tick = 1f / 60f;
    var q = env.Split(','); bool toss = q[0] == "toss"; int every = q.Length > 1 ? int.Parse(q[1]) : 1, from = q.Length > 2 ? int.Parse(q[2]) : 0, len = q.Length > 3 ? int.Parse(q[3]) : toss ? 450 : 400; NetPeer.PeerTimeout = 1e9;
    var g = host.Game; g.Bot = false; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false;
    V2 home = new V2(640f, 450f), you = home + (toss ? new V2(104f, 24f) : new V2(10f, -14f)), look = home + (toss ? new V2(-8f, -14f) : new V2(-6f, 22f));
    g.Layout = toss ? LayoutId.Open : Layouts.Add("Wall", "", EdgeGates.Open, new List<Solid> { new Solid { Pos = home + new V2(-112f, 124f), HW = 25f, HH = 50f } }, new List<LayoutCrate>()); g.LayoutAge = 5f;
    typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4)); var spawn = typeof(Game).GetMethod("SpawnEnemyAt", inst); var hurt = typeof(Game).GetMethod("HurtEnemy", inst, null, new[] { typeof(Enemy), typeof(float), typeof(int) }, null);
    me.Kit = Kit.Soldier; foreach (var pl in g.Players.Values) { pl.Stats = new Stats(); foreach (var sl in pl.Slots) sl.Id = AbilityId.None; if (pl != me) { pl.Pos = pl.Disp = new V2(150f, 820f); pl.Downed = true; } }
    me.Role = Role.Dps; me.Def = Defs.Get(me.Role); me.Weapon = Defs.Weapon(me.Role, Kit.Soldier, 0); me.MaxHp = me.Hp = 500f; var mine = new List<Enemy>();
    Func<EnemyType, V2, Enemy> put = (type, at) => { var e = (Enemy)spawn.Invoke(g, new object[] { type, home + at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Hp = e.MaxHp = 500f; e.Traits = 0; e.Variant = EnemyVariant.None; e.Pos = e.Disp = home + at; e.Facing = (you - e.Pos).Angle; if (type == EnemyType.Rioter) e.Phase = 2; mine.Add(e); return e; };
    var thug = put(EnemyType.Thug, toss ? new V2(-150f, -18f) : new V2(-205f, -30f)); var one = put(EnemyType.Rioter, toss ? new V2(-215f, 20f) : new V2(-40f, -30f)); Enemy two = null; V2 want = you; int rushes = 0; byte last = 0; bool struck = false; var log = new List<string>();
    if (toss) thug.TossCd = 0.4f; else { thug.TossCd = 99f; thug.ChargeCd = 0.4f; one.CageT = 0f; }
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(1275f, 5f, 0f); int n = 0; var steps = new List<string>();
    for (int i = -30; i < len; i++) {
      g.State = MatchState.Fighting; g.StateTimer = 9f; me.InvulnT = 0f; me.Hp = me.MaxHp; me.FireCd = 1f; HostInput = () => new PlayerInput { AimAt = thug.Pos };
      foreach (var e in g.Enemies.Values.ToList()) if (!mine.Contains(e)) g.Enemies.Remove(e.Id); g.Bullets.Clear();
      if (i < 0) { thug.LarderStage = 0; thug.TossCd = thug.ChargeCd = 0.4f; if (!toss) thug.TossCd = 99f; else thug.ChargeCd = 99f; thug.Pos = home + (toss ? new V2(-150f, -18f) : new V2(-205f, -30f)); one.Pos = home + (toss ? new V2(-215f, 20f) : new V2(-40f, -30f)); }
      if (toss) { thug.ChargeCd = 99f; if (i >= 225) one.Pos = one.Disp = new V2(1500f, 820f);
        if (i >= 0 && thug.LarderStage == Game.ThugTossing && last != Game.ThugTossing) want = home + new V2(120f, -56f);
        if (i == 225) { two = put(EnemyType.Rioter, thug.Pos - home + new V2(-88f, -34f)); thug.TossCd = 0f; want = home + new V2(170f, -20f); }
        if (two != null && !struck && thug.LarderStage == Game.ThugAloft) { struck = true; hurt.Invoke(g, new object[] { thug, thug.MaxHp * 0.12f, me.Id }); }
      } else {
        if (!Game.Airborne(one) && rushes == 0) one.Pos = home + new V2(-40f, -30f); if (rushes > 0) one.FrozenT = one.StunT = 0.2f; thug.TossCd = 99f;
        if (thug.LarderStage == Game.ThugLocked && last == Game.ThugAiming) want = rushes == 0 ? home + new V2(22f, 56f) : home + new V2(66f, -40f);
        if (thug.LarderStage != Game.ThugRushStage && last == Game.ThugRushStage) { rushes++; if (rushes == 1) want = home + new V2(20f, 62f); }
      }
      if (thug.LarderStage != last) log.Add(string.Format("{0:0.00}s stage {1}", i * tick, thug.LarderStage)); last = thug.LarderStage;
      you += (want - you).LimitLength(210f * tick); me.Pos = me.Disp = you; Step(host); me.Pos = me.Disp = you; me.Aim = (thug.Pos - you).Angle;
      Time.time += tick; Time.unscaledTime += tick; Time.deltaTime = Time.unscaledDeltaTime = tick; Time.frameCount++;
      var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); set("camZoom", toss ? 3f : 2.4f); set("camFocus", look - new V2(lean.X, -lean.Y));
      if (i >= from && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(Environment.GetEnvironmentVariable("TMTIME") == "1" ? (i * tick).ToString("0.00") : ""); }
      else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine(string.Join(", ", log)); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}
