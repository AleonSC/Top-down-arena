using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// GUARDFIGHT=<string|sergeant|bat|bats>[,<every>] (GPU=1 VIEW=3d; guardfight.sh runs it): the riot Guard fighting you by the game's own rules (Core/GuardSwing.cs, Core/GuardBat.cs), drawn by the
// game: its string or its bat, a Sergeant's with 'sergeant' and 'bats'. Only you follow a script: you stand and take the first round, and step out of the last blow of the next.
static partial class Shot {
  static bool GuardFight(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("GUARDFIGHT"); if (env == null) return false;
    var inv = System.Globalization.CultureInfo.InvariantCulture; Func<string, float, float> num = (k, no) => float.Parse(Environment.GetEnvironmentVariable(k) ?? no.ToString(inv), inv); const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1; bool bat = q[0].StartsWith("bat"), sarge = q[0] == "sergeant" || q[0] == "bats"; NetPeer.PeerTimeout = 1e9;
    var g = host.Game; g.Bot = false; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    foreach (var pl in g.Players.Values) { pl.Stats = new Stats(); pl.AegisT = 0f; foreach (var sl in pl.Slots) sl.Id = AbilityId.None; if (pl != me) pl.Pos = pl.Disp = new V2(150f, 820f); }
    me.Kit = Kit.Soldier; me.Role = Role.Dps; me.Def = Defs.Get(me.Role); me.Weapon = Defs.WeaponOf(WeaponId.TwinPistols); me.MaxHp = me.Hp = 1e5f;
    V2 home = new V2(640f, 450f), you = home + new V2(bat ? 70f : 20f, 0f); me.Pos = me.Disp = you;
    var foes = new List<Enemy>(); var put = new Func<EnemyType, V2, Enemy>((type, at) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Hp = e.MaxHp = 1e6f; e.Variant = EnemyVariant.None; e.Radius = Defs.Get(type).Radius; foes.Add(e); return e; });
    var guard = put(EnemyType.Guard, home + new V2(bat ? -120f : -110f, 0f)); if (sarge) { guard.Variant = EnemyVariant.Sergeant; guard.Radius *= Game.SergeantSize; } guard.BatCd = bat ? 0.35f : 99f; guard.Facing = 0f;
    if (bat) foreach (var o in new[] { new V2(-30f, -44f), new V2(8f, 48f), new V2(-52f, 8f) }.Take(sarge ? 3 : 2)) put(EnemyType.Rioter, guard.Pos + o).Phase = 2;
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(1275f, 5f, 0f); typeof(ArenaApp).GetMethod("ClearJuice", f2).Invoke(app, null);
    float zoom = num("GFZOOM", bat ? 4.1f : 5f); int n = 0, len = (int)(num("GFLEN", bat ? sarge ? 4f : 5f : sarge ? 5.6f : 5.8f) * 60f), rounds = 0; byte was = 0; V2 cam = home; var steps = new List<string>(); float side = 0f;
    for (int i = -20; i < len; i++) {
      if (i > 0 && bat && !sarge && rounds == 1 && guard.BatCd > 1.2f) guard.BatCd = 1.2f;  // (the clip needn't wait for the next)
      if (guard.LarderStage != was && (guard.LarderStage == Game.SmashStuck || guard.LarderStage == Game.BatThrough)) rounds++;
      was = guard.LarderStage; bool dodge = rounds >= 1 && (Game.SmashLocked(guard) || Game.BatLocked(guard));
      if (dodge && side < 62f) { side += 300f / 60f; you += new V2(0f, -300f / 60f); }
      if (rounds == 1 && !bat && guard.LarderStage == Game.LarderIdle && you.X < guard.Pos.X + 70f) you += new V2(1.2f, 0f);
      g.State = MatchState.Fighting; g.StateTimer = 9f; me.Hp = me.MaxHp; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id])) g.Enemies.Remove(id);
      V2 aimAt = guard.Pos; bool fire = Game.GuardStuck(guard) && rounds >= 2; me.FireCd = fire ? me.FireCd : 1f; HostInput = () => new PlayerInput { AimAt = aimAt, Fire = fire };
      if (i < 0) { guard.LarderCd = 0.2f; foreach (var e in foes) { e.Pos = e.Disp; } }
      me.Pos = me.Disp = you; me.InvulnT = 0f; V2 hold = you; Step(host);
      you = me.Pos.DistanceTo(hold) < 20f ? me.Pos : hold; me.Disp = me.Pos = you; me.Aim = (aimAt - you).Angle;
      foreach (var e in foes) { e.Disp = e.Pos; e.FireT = 99f; }
      cam += ((guard.Pos + you) * 0.5f - cam) * 0.06f; Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      set("camZoom", zoom); set("camFocus", cam + new V2(0f, -14f)); set("tdLean", V2.Zero); set("aimLine", false); set("trauma", 0f);
      if (i >= 0 && i % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(Environment.GetEnvironmentVariable("GKLABEL") == "1" ? (i / 60f).ToString("0.00", inv) + " " + guard.LarderStage : ""); }
      else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames, {1} rounds", n, rounds); Environment.Exit(0); return true;
  }
}
