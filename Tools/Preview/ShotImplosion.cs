using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Arena;
using UnityEngine;

// The Implosion through the real game (Core/Implosion.cs, Core/DeadWeight.cs; looks Game/ImplosionLook.cs, Game/DeadWeightLook.cs), a frame at a time for implodeclip.sh:
//   IMPLODEPLAY=<fire|alt>[,<every>] (GPU=1 VIEW=3d). fire: Fire held on one enemy in a pack, a whole chain of Blood Moons and the start of the next.
//   alt: Dead Weight on a pack, somebody walking in as it hangs, then a hook on one of them.
static partial class Shot {
  static bool ImplodePlayClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("IMPLODEPLAY");
    if (env == null) return false;
    var q = env.Split(',');
    bool alt = q[0] == "alt";
    int every = q.Length > 1 ? int.Parse(q[1]) : 1, n = 0;
    var inv = System.Globalization.CultureInfo.InvariantCulture;
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    var g = host.Game;
    g.Bot = false; NetPeer.PeerTimeout = 1e9;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    V2 home = new V2(640f, 460f), at = home + (alt ? new V2(206f, -6f) : new V2(184f, -6f));
    foreach (var p in g.Players.Values) {
      p.Stats = new Stats(); p.AegisT = 0f;
      foreach (var sl in p.Slots) sl.Id = AbilityId.None;
      if (p != me) p.Pos = p.Disp = new V2(150f, 820f);
    }
    me.Kit = Kit.Hemomancer; me.Role = Role.Dps; me.Def = Defs.Get(Role.Dps); me.Weapon = Defs.WeaponOf(WeaponId.Implosion); me.MaxHp = me.Hp = me.Def.Hp; me.Pos = me.Disp = home; me.Aim = 0f;
    var spots = alt ? new[] { new V2(160f, -34f), new V2(206f, 8f), new V2(178f, 46f), new V2(246f, -48f), new V2(258f, 30f), new V2(330f, -10f) }
      : new[] { new V2(184f, -6f), new V2(244f, -48f), new V2(250f, 34f), new V2(140f, 56f), new V2(150f, -74f) };
    var foes = new List<Enemy>();
    foreach (var s in spots) {
      var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Grunt, home + s, 0f, 0, false });
      e.SpawnT = 0f; e.Spawning = false; e.Speed = 0f; e.Pos = e.Disp = home + s; e.Hp = e.MaxHp = 1e6f;
      foes.Add(e);
    }
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v));
    Input.mousePosition = new Vector3(-400f, 360f, 0f);
    float zoom = float.Parse(Environment.GetEnvironmentVariable("IMPLODEZOOM") ?? "2.5", inv), end = alt ? 2.9f : 3.4f;
    var steps = new List<string>();
    for (int i = -60; i < end * 60f; i++) {
      float t = i / 60f;
      const float dt = 1f / 60f;
      bool fire = alt ? t >= 2.1f && t < 2.14f : t >= 0.1f, press = alt && t >= 0.1f && t < 0.14f;
      foreach (int id in new List<int>(g.Enemies.Keys)) if (!foes.Contains(g.Enemies[id])) g.Enemies.Remove(id);
      for (int k = 0; k < foes.Count; k++) {
        var e = foes[k];
        e.FireT = 99f; e.Hp = 1e6f; e.Ang = MathX.Pi;
        if (t < 0f) e.Pos = home + spots[k];
        if (alt && k == 5 && t > 0.1f && t < 0.75f) e.Pos = V2.Lerp(home + spots[k], at + new V2(74f, -8f), Math.Min(1f, (t - 0.1f) / 0.4f));  // (walking in)
      }
      g.State = MatchState.Fighting; me.Pos = home; me.InvulnT = 0f; me.Hp = me.MaxHp;
      V2 aim = alt && t < 2f ? at : foes[alt ? 1 : 0].Pos;
      foreach (var c in others) c.Poll();  // (drawing is slow: a guest that stays silent is dropped)
      host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = aim, Fire = fire, WeaponAction = press }); g.Update(dt); me.Disp = me.Pos = home;
      Time.time += dt; Time.unscaledTime += dt; Time.deltaTime = Time.unscaledDeltaTime = dt; Time.frameCount++;
      set("camZoom", zoom); set("camFocus", home + new V2(128f, -16f)); set("tdLean", V2.Zero); set("aimLine", false);
      if (i >= 0 && i % every == 0) {
        GpuRecord(name + "-" + n++.ToString("000"), true, frame);
        steps.Add(Environment.GetEnvironmentVariable("IMPLODELABEL") == "1" ? t.ToString("0.00", inv) : "");
      } else { Graphics.Card = (m, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps);
    Console.Error.WriteLine("{0} frames; lost {1}", n, string.Join(" ", foes.Select(e => e.AirT.ToString("0.0", inv)).ToArray()));
    Environment.Exit(0);
    return true;
  }
}
