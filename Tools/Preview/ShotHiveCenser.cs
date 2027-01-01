using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// HIVECLIP=<every> (GPU=1 VIEW=3d; hiveclip.sh runs it): the Hive Censer through the real game (Docs/HiveCenserRework.md): Fire held on a teammate under fire, then on a pack, then Hive Call.
static partial class Shot {
  static bool HiveClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("HIVECLIP"); if (env == null) return false;
    int every = int.Parse(env), n = 0; var shots = new[] { 2.95f, 3.4f, 3.85f }; var inv = System.Globalization.CultureInfo.InvariantCulture;
    Func<string, float, float> num = (k, d) => { var v = Environment.GetEnvironmentVariable(k); return v == null ? d : float.Parse(v, inv); };
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false; foreach (var o in others) o.Game.Bot = false; NetPeer.PeerTimeout = 1e9;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    V2 home = new V2(640f, 460f), mateAt = home + new V2(66f, 78f); Player mate = null;
    foreach (var p in g.Players.Values) { p.Stats = new Stats(); p.AegisT = 0f; p.ChitinHp = 0f; foreach (var sl in p.Slots) sl.Id = AbilityId.None; if (p != me) { if (mate == null) { mate = p; p.Role = Role.Tank; p.Kit = Kit.Soldier; p.Def = Defs.Get(Role.Tank); p.Weapon = Defs.Weapon(Role.Tank, Kit.Soldier, 0); p.MaxHp = p.Hp = p.Def.Hp; p.Pos = p.Disp = mateAt; } else p.Pos = p.Disp = new V2(150f, 820f); } }
    me.Kit = Kit.Summoner; me.Role = Role.Healer; me.Def = Defs.Get(Role.Healer); me.Weapon = Defs.WeaponOf(WeaponId.HiveCenser); me.MaxHp = me.Hp = me.Def.Hp; me.Pos = me.Disp = home; me.Aim = 0f;
    var spots = new[] { new V2(150f, -66f), new V2(206f, -30f), new V2(196f, 40f), new V2(262f, 6f) }; var foes = new List<Enemy>();
    foreach (var s in spots) { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Grunt, home + s, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Speed = 0f; e.Pos = e.Disp = home + s; e.Hp = e.MaxHp = 1e6f; foes.Add(e); }
    float callAt = num("HMCALL", 6.7f), end = num("HMTO", 9f), from = num("HMFROM", 0f), zoom = num("HMZOOM", 2.75f); V2 callTo = home + new V2(214f, 4f);
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(-400f, 360f, 0f); var steps = new List<string>();
    for (int i = -40; i < end * 60f; i++) {
      float t = i / 60f; const float dt = 1f / 60f;
      // the cursor: on the teammate while they're alone, over to the pack as it walks in, then the call
      float go = Mathf.Clamp01((t - 3.5f) / 0.35f); go = go * go * (3f - 2f * go); V2 onMate = mateAt + new V2(14f + 12f * Mathf.Sin(t * 5f), -6f + 8f * Mathf.Cos(t * 4f)), onPack = home + new V2(200f + 38f * Mathf.Sin(t * 2.6f), -4f + 42f * Mathf.Cos(t * 2.2f)), cur = t >= callAt - 0.3f ? callTo : onMate + (onPack - onMate) * go;
      float walk = 1f - Mathf.Clamp01((t - 2.9f) / 1.4f); V2 off = new V2(330f * walk, 0f);
      bool fire = t >= 0.15f && t < callAt - 0.25f, call = i >= callAt * 60f && i < callAt * 60f + 2f;
      foreach (int id in new List<int>(g.Enemies.Keys)) if (!foes.Contains(g.Enemies[id])) g.Enemies.Remove(id);
      for (int k = 0; k < foes.Count; k++) { var e = foes[k]; e.FireT = 99f; e.Hp = 1e6f; e.Ang = MathX.Pi; e.Pos = home + spots[k] + off; } g.State = MatchState.Fighting; me.Pos = home; me.InvulnT = 0f; if (mate != null) { mate.Pos = mateAt; mate.InvulnT = 0f; mate.Hp = mate.MaxHp * 0.6f; mate.Aim = -0.1f; mate.Firing = false; mate.FiringSeen = false; }
      foreach (var c in others) c.Poll(); host.Poll(); g.Bullets.Clear(); if (mate != null) { mate.Firing = mate.FiringSeen = false; } if (mate != null) foreach (float h in shots) if (t >= h && t < h + 0.01667f) { mate.ChitinHp = Mathf.Max(0f, mate.ChitinHp - 3f); } g.FixedStep(dt, new PlayerInput { AimAt = cur, Fire = fire, WeaponAction = call }); g.Update(dt);
      me.Disp = me.Pos = home; me.AimAt = cur; me.Aim = (cur - home).Angle; if (mate != null) mate.Disp = mate.Pos = mateAt; for (int k = 0; k < foes.Count; k++) foes[k].Disp = foes[k].Pos = home + spots[k] + off;
      Time.time += dt; Time.unscaledTime += dt; Time.deltaTime = Time.unscaledDeltaTime = dt; Time.frameCount++;
      float wide = Mathf.Clamp01((t - callAt + 0.5f) / 0.7f) * (1f - Mathf.Clamp01((t - callAt - 1.5f) / 0.7f)); wide = wide * wide * (3f - 2f * wide); set("camZoom", zoom - 0.35f * wide); set("camFocus", (Environment.GetEnvironmentVariable("HMBODY") == "1" ? home + new V2(6f, -12f) : home + new V2(num("HMX", 118f), num("HMY", -6f) - 26f * wide))); set("tdLean", V2.Zero); set("aimLine", false);
      if (t >= from - 0.001f && i >= 0 && i % every == 0) { GpuRecord(name + "-" + n++.ToString("000"), true, frame); steps.Add(Environment.GetEnvironmentVariable("HMLABEL") == "1" ? t.ToString("0.00", inv) : ""); } else { Graphics.Card = (m, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}
