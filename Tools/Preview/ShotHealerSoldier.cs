using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Arena;
using UnityEngine;

// HEALERCLIP=MendPulse|PillMortar|Adrenaline|DecoyDummy: the Healer Soldier's ability played through the real game with its 3D look (Game/Views/Models/HealerSoldierMoves.cs),
// a .gpu file a frame for gpu.py: you at the middle, two hurt teammates, five grunts coming for you. medic.sh runs it and makes the sheet or the video.
// HCAT the cast (0.3 s), HCFROM and HCTO (0.2, 2.6 s) the part kept, HCEVERY (frames), HCZOOM, HCX and HCY (px the camera is off you), HCMORE=<grunts more>, HCSOLO=1 no teammates,
// HCWALK=<s> you walk off then, HCFIRE=<s> you shoot from then.
static partial class Shot {
  static bool MedicClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("HEALERCLIP"); if (env == null) return false;
    var ci = System.Globalization.CultureInfo.InvariantCulture; Func<string, float, float> num = (k, d) => { var v = Environment.GetEnvironmentVariable(k); return v == null ? d : float.Parse(v, ci); };
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    V2 home = new V2(700f, 450f); var id = (AbilityId)Enum.Parse(typeof(AbilityId), env); bool solo = num("HCSOLO", 0f) > 0f; var pals = new List<Player>();
    var at = new[] { home + new V2(-95f, 62f), home + new V2(60f, 120f) };
    foreach (var p in g.Players.Values) { p.DevGod = false; if (p == me) continue; p.Pos = p.Disp = solo ? new V2(150f, 820f) : at[pals.Count % 2]; p.Aim = -0.4f; var r = pals.Count == 0 ? Role.Dps : Role.Tank; p.Role = r; p.Kit = r == Role.Dps ? Kit.Ninja : Kit.Knight; p.Def = Defs.Get(r); p.Weapon = Defs.Weapon(r, p.Kit, 0); p.MaxHp = 200f; if (!solo) pals.Add(p); }
    me.Kit = Kit.Soldier; me.Role = Role.Healer; me.Def = Defs.Get(Role.Healer); me.Weapon = Defs.Weapon(Role.Healer, Kit.Soldier, 0); me.MaxHp = 200f; me.Hp = 120f; me.Pos = me.Disp = home; foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    me.Slots[0].Id = id; me.Slots[0].Charges = 1; me.Slots[0].Timer = 0f;
    float castAt = num("HCAT", 0.3f), from = num("HCFROM", 0.2f), to = num("HCTO", 2.6f), walk = num("HCWALK", 99f), fires = num("HCFIRE", 99f); int every = (int)num("HCEVERY", 6f), n = 0;
    var foes = new List<Enemy>(); var rng = new System.Random(3); int count = 5 + (int)num("HCMORE", 0f);
    var spots = new[] { new V2(150f, -60f), new V2(165f, 30f), new V2(70f, -130f), new V2(-120f, -95f), new V2(210f, -20f) };
    for (int i = 0; i < count; i++) { V2 o = i < spots.Length ? spots[i] : V2.FromAngle((float)rng.NextDouble() * 6.28f) * (130f + 80f * (float)rng.NextDouble()); var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Grunt, home + o, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Hp = e.MaxHp = 1e5f; foes.Add(e); }
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(-400f, 360f, 0f); var steps = new List<string>(); V2 cursor = home + new V2(200f, -30f);
    var cast = typeof(Game).GetMethod("HostAbility", inst, null, new[] { typeof(int), typeof(int), typeof(V2), typeof(bool) }, null); if (Environment.GetEnvironmentVariable("REDUCED") != null) set("fxReduced", true); if (Environment.GetEnvironmentVariable("HCPLAIN") != null) set("fxOn", false);
    Graphics.Card = (m, x, y, z) => { };
    for (int i = -40; i < to * 60f; i++) {
      float t = i / 60f;
      foreach (int k in new List<int>(g.Enemies.Keys)) if (!foes.Contains(g.Enemies[k])) g.Enemies.Remove(k);
      foreach (var e in foes) { e.Hp = 1e5f; if (i < 0) { e.FireT = 1.2f; e.Speed = 0f; } else if (id != AbilityId.DecoyDummy) { e.Speed = 0f; e.FireT = 99f; } else e.Speed = 55f; }
      for (int k = 0; k < pals.Count; k++) { var p = pals[k]; p.FireCd = 9f; p.InvulnT = 0f; p.DevGod = true; if (i < castAt * 60f) p.Hp = p.MaxHp * 0.4f; p.Pos = at[k] + (k == 0 ? new V2(0f, 0f) : V2.FromAngle(t * 1.6f) * 55f); p.Disp = p.Pos; }
      g.State = MatchState.Fighting; me.InvulnT = 0f; me.DevGod = true; if (i == Mathf.RoundToInt(castAt * 60f)) cast.Invoke(g, new object[] { me.Id, 0, cursor, false });
      bool go = t >= walk; if (!go) me.Pos = home;
      host.Poll(); g.FixedStep(1f / 60f, new PlayerInput { AimAt = cursor, Fire = t >= fires, Move = go ? new V2(-0.7f, 0.7f) : V2.Zero }); g.Update(1f / 60f); if (!go) me.Pos = home; me.Disp = me.Pos; me.Flash = 0f;
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      set("camZoom", num("HCZOOM", 2.2f)); set("camFocus", home + new V2(num("HCX", 20f), num("HCY", 0f))); set("tdLean", V2.Zero); set("aimLine", false); set("trauma", 0f);
      bool keep = t >= from && (i - Mathf.RoundToInt(from * 60f)) % every == 0;
      if (keep) { Graphics.Card = null; GpuRecord(name + "-" + n++.ToString("000"), true, frame); steps.Add(env + " " + (t - castAt).ToString("0.00", ci)); Graphics.Card = (m, x, y, z) => { }; }
      else { Graphics.Card = (m, x, y, z) => { }; frame(); }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}
