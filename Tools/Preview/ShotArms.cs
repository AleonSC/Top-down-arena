using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// ARMCHECK=<WeaponId>[+<WeaponId>...] (GPU=1 VIEW=3d; arms.sh runs it): each weapon played in the real game (standing, Fire held, its Alt, its Alt tapped and then Fire held: the other stance, walking), every arm measured against the
// body it belongs to (Game/Views/Models/HeroArms.cs). A line a weapon and part: the deepest any arm was inside (model units; an arm is 3 thick), how many frames it was more than
// 1.5 in, the worst frame, the furthest an elbow jumped in one frame past what its hand did, and for melee how many frames the line through what a hand holds (12 back, 24 on) was in the body.
// ARMSHOW=<from>,<to>,<every>: those frames of the (one) weapon as they go to the graphics card. ARMPART=<rest|fire|alt|both|walk>: only that part. ARMZOOM (3).
// ARMCAST=<AbilityId>: that ability's own move instead, cast with the weapon in hand.
static partial class Shot {
  /// In the hips' own frame: ahead, to its right, up.
  static string ArmV(ArenaApp.WpBody b, Vector3 p) { p -= b.Hips.O; return string.Format("({0:0.0} {1:0.0} {2:0.0})", Vector3.Dot(p, b.Hips.X), Vector3.Dot(p, b.Hips.Y), Vector3.Dot(p, b.Hips.Z)); }

  static bool ArmCheck(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("ARMCHECK"); if (env == null) return false;
    var show = (Environment.GetEnvironmentVariable("ARMSHOW") ?? "").Split(','); int from = show.Length > 2 ? int.Parse(show[0]) : -1, to = from < 0 ? -1 : int.Parse(show[1]), every = from < 0 ? 1 : int.Parse(show[2]), n = 0;
    float zoom = float.Parse(Environment.GetEnvironmentVariable("ARMZOOM") ?? "3", System.Globalization.CultureInfo.InvariantCulture); var only = Environment.GetEnvironmentVariable("ARMPART");
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false; var spawn = typeof(Game).GetMethod("SpawnEnemyAt", inst);
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(640f, 360f, 0f); V2 home = new V2(700f, 450f); bool log = Environment.GetEnvironmentVariable("ARMLOG") != null;
    var cast = (AbilityId)Enum.Parse(typeof(AbilityId), Environment.GetEnvironmentVariable("ARMCAST") ?? "None", true);
    foreach (var id in env.Split('+')) foreach (var part in cast != AbilityId.None ? new[] { "cast" } : new[] { "rest", "fire", "alt", "both", "walk" }) {
      if (only != null && only != part) continue;
      var w = Defs.WeaponOf((WeaponId)Enum.Parse(typeof(WeaponId), id, true)); int frames = part == "rest" ? 60 : part == "walk" || part == "cast" ? 120 : 300;
      g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
      g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
      foreach (var p in g.Players.Values) if (p != me) p.Pos = p.Disp = new V2(-4000f, 820f);
      me.Kit = w.Kit; me.Role = w.Role; me.Def = Defs.Get(w.Role); me.Weapon = w; me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f; me.Combo = 0; me.FireCd = 0f; me.VgChain = VowguardMotion.DefaultPack; foreach (var fi in typeof(Player).GetFields(inst)) if (fi.Name.EndsWith("Stance") && fi.FieldType == typeof(byte)) fi.SetValue(me, (byte)0);
      var foes = new Dictionary<Enemy, V2>();
      foreach (var at in new[] { new V2(75f, -34f), new V2(80f, 30f), new V2(130f, 0f) }) { var e = (Enemy)spawn.Invoke(g, new object[] { EnemyType.Grunt, home + at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = home + at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; foes[e] = home + at; }
      float worst = 0f, jump = 0f; float held = 0f; int deep = 0, cut = 0, seen = 0, worstAt = -1, jumpAt = -1, i = 0; string where = ""; var was = new Vector3[2]; var hand = new Vector3[2]; var last = new[] { -9, -9 }; bool bad = false;
      ArenaApp.BmArmed = (s, b, sh, elbow, wrist, at, rod) => {
        if (i < 0 || b.At.DistanceTo(me.Disp) > 30f) return;
        seen++; int a = s > 0 ? 1 : 0; float most = 0f; string bit = "";
        for (int k = 2; k <= 20; k++) {  // (the shoulder's own end is in the body)
          float u = k / 10f, r = u < 1f ? 2.6f * (u - 0.2f) / 0.8f : 2.4f; Vector3 way; float d = ArenaApp.HaInside(b, u < 1f ? Vector3.Lerp(sh, elbow, u) : Vector3.Lerp(elbow, wrist, u - 1f), r, out way) - (u < 1f ? 1.5f * (1f - u) : 0f);
          if (d > most) { most = d; bit = (s > 0 ? "right " : "left ") + (u < 0.9f ? "upper arm" : u < 1.2f ? "elbow" : u < 1.8f ? "forearm" : "wrist"); }
        }
        if (w.Melee) { float cut1 = 0f; int kAt = 0; for (int k = -12; k <= 24; k += 2) { Vector3 way; float d = ArenaApp.HaInside(b, at + rod * k, 0.6f, out way); if (d > cut1) { cut1 = d; kAt = k; } } held = Math.Max(held, cut1);
          if (log && cut1 > 1.5f) Console.WriteLine("  {0} {1} weapon {2:0.0} {3} along from the {4} hand {5} way {6}", part, i, cut1, kAt, s > 0 ? "right" : "left", ArmV(b, at + rod * kAt), ArmV(b, b.Hips.O + rod * 10f)); }
        if (most > 1.5f) bad = true;
        if (most > worst) { worst = most; worstAt = i; where = bit; }
        if (log) Console.WriteLine("  {0} {1} {2} {3:0.0} {4} sh {5} el {6} wr {7}", part, i, a, most, bit, ArmV(b, sh), ArmV(b, elbow), ArmV(b, wrist));
        if (last[a] == i - 1) { float j = (elbow - was[a]).magnitude - (wrist - hand[a]).magnitude; if (j > jump) { jump = j; jumpAt = i; } }
        was[a] = elbow; hand[a] = wrist; last[a] = i;
      };
      for (i = -40; i < frames; i++) {
        int t = i; bool fire = (part == "fire" && t >= 0 || part == "both" && t >= 50) && t < 270 && (w.Melee || t % 40 < 32), alt = part == "alt" && (t % 100 >= 5 && t % 100 < 30) || part == "both" && t >= 5 && t < 9;
        g.State = MatchState.Fighting; me.InvulnT = 0f; me.Hp = me.MaxHp;
        HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(110f, 0f), Fire = fire, WeaponAction = alt, Move = part == "walk" && t >= 0 ? V2.FromAngle(t / 30 * 1.57f) : V2.Zero };
        if (part == "cast" && t == 0) g.Effects.Add(new Effect { Kind = FxKind.Callout, Pos = me.Pos, Pos2 = new V2(me.Id, (float)cast), Color = new Rgba(1f, 1f, 1f), Dur = Game.CalloutTime });
        Step(host); if (part != "walk") me.Pos += (home - me.Pos) * 0.04f; me.Disp = me.Pos; me.Flash = 0f;
        foreach (var k in g.Enemies.Keys.ToList()) if (!foes.ContainsKey(g.Enemies[k])) g.Enemies.Remove(k);
        foreach (var e in foes.Keys) { e.Hp = e.MaxHp; e.FireT = 99f; e.Pos += (foes[e] - e.Pos) * 0.06f; } g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear();
        Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
        set("camZoom", zoom); set("camFocus", me.Disp + new V2(0f, -26f)); set("trauma", 0f); bad = false; held = 0f;
        if (i >= from && i < to && (i - from) % every == 0) GpuRecord(name + "-" + n++.ToString("000"), true, frame); else { Graphics.Card = (m, x, y, z) => { }; frame(); Graphics.Card = null; }
        GL.Tris.Clear(); GUI.Log.Clear(); if (bad) deep++; if (i >= 0 && held > 1.5f) cut++;
      }
      Console.WriteLine("{0,-18} {1,-5} in {2,5:0.0} at {3,3} {4,-16} deep {5,3}/{6,-3} jump {7,5:0.0} at {8,3} weapon {9,3} arms {10}", w.Id, part, worst, worstAt, where, deep, frames, jump, jumpAt, cut, seen); Console.Out.Flush();
    }
    ArenaApp.BmArmed = null; Environment.Exit(0); return true;
  }
}
