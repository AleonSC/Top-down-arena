using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Arena;
using UnityEngine;

// DPSCLIP=PoisonDart|Airstrike|Claymore|TacticalVest|RocketDrop: the DPS Soldier's ability played through the real game with its 3D look, a .gpu file a frame for gpu.py: you and a crowd of grunts.
// The darted one dies 1.5 s in (and one it passed to 1.1 s later); the grunts walk into the Claymore; you pick up one of the vest's gadgets, or walk to the rocket pod (landing 1.1 s after the cast), take its launcher and fire. strike.sh runs it and makes the sheet or the video.
// SCAT the cast (0.3 s), SCFROM and SCTO (each ability's own) the part kept, SCEVERY (frames), SCZOOM, SCX and SCY (px the camera is off you), REDUCED=1 and SCPLAIN=1 (Visual effects off).
static partial class Shot {
  static bool DpsSoldierClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("DPSCLIP"); if (env == null) return false;
    var ci = System.Globalization.CultureInfo.InvariantCulture; Func<string, float, float> num = (k, d) => { var v = Environment.GetEnvironmentVariable(k); return v == null ? d : float.Parse(v, ci); };
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.Gadgets.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    V2 home = new V2(700f, 450f); var id = (AbilityId)Enum.Parse(typeof(AbilityId), env); bool dart = id == AbilityId.PoisonDart, air = id == AbilityId.Airstrike, clay = id == AbilityId.Claymore, vest = id == AbilityId.TacticalVest, rocket = id == AbilityId.RocketDrop;
    foreach (var p in g.Players.Values) if (p != me) { p.Pos = p.Disp = new V2(150f, 820f); p.DevGod = true; }
    me.Kit = Kit.Soldier; me.Role = Role.Dps; me.Def = Defs.Get(Role.Dps); me.Weapon = Defs.Weapon(Role.Dps, Kit.Soldier, 3); me.MaxHp = me.Hp = 110f; me.Pos = me.Disp = home; foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    int slot = rocket ? Upgrades.UltSlot : 0; me.Slots[slot].Id = id; me.Slots[slot].Charges = 2; me.Slots[slot].Timer = 0f;
    float castAt = num("SCAT", 0.3f), from = num("SCFROM", 0.2f), to = num("SCTO", dart ? 4f : air ? 6.2f : clay ? 2.9f : rocket ? 6.4f : 3.2f); int every = (int)num("SCEVERY", 6f), n = 0;
    V2 cursor = home + (dart ? new V2(150f, -30f) : air ? new V2(170f, -20f) : clay ? new V2(90f, -14f) : rocket ? new V2(110f, -20f) : new V2(160f, -20f));
    var spots = dart ? new[] { new V2(150f, -30f), new V2(215f, 45f), new V2(235f, -95f), new V2(95f, -130f), new V2(300f, -10f) } : air ? new[] { new V2(170f, -150f), new V2(185f, -20f), new V2(150f, 90f), new V2(250f, 30f), new V2(110f, -210f), new V2(200f, 190f), new V2(300f, -110f) }
      : clay ? new[] { new V2(300f, -60f), new V2(318f, 4f), new V2(345f, -95f), new V2(360f, -30f) } : rocket ? new[] { new V2(150f, 20f), new V2(95f, -75f), new V2(400f, -90f), new V2(450f, 30f), new V2(510f, -60f), new V2(380f, 70f), new V2(560f, 60f) } : new[] { new V2(330f, -120f), new V2(350f, 60f) };
    var foes = new List<Enemy>();
    foreach (var o in spots) { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Grunt, home + o, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Hp = e.MaxHp = 1e5f; foes.Add(e); }
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(-400f, 360f, 0f); var steps = new List<string>();
    var cast = typeof(Game).GetMethod("HostAbility", inst, null, new[] { typeof(int), typeof(int), typeof(V2), typeof(bool) }, null); if (Environment.GetEnvironmentVariable("REDUCED") != null) set("fxReduced", true); if (Environment.GetEnvironmentVariable("SCPLAIN") != null) set("fxOn", false);
    Graphics.Card = (m, x, y, z) => { }; Gadget grab = null;
    for (int i = -40; i < to * 60f; i++) {
      float t = i / 60f, a = t - castAt;
      foreach (int k in new List<int>(g.Enemies.Keys)) if (!foes.Contains(g.Enemies[k])) g.Enemies.Remove(k);
      for (int k = 0; k < foes.Count; k++) { var e = foes[k]; bool dies = dart && (k == 0 && a > 1.5f || k == 1 && a > 2.6f); if (!dies && g.Enemies.ContainsKey(e.Id)) e.Hp = 1e5f; else if (e.Hp > 1f) e.Hp = 1f; e.FireT = 99f; e.Speed = clay && a > 0.5f ? 130f : 0f; }
      foreach (var p in g.Players.Values) if (p != me) { p.Pos = p.Disp = new V2(-3000f, 820f); p.FireCd = 9f; foreach (var sl in p.Slots) sl.Timer = 99f; }
      g.State = MatchState.Fighting; me.InvulnT = 0f; me.DevGod = true; if (i == Mathf.RoundToInt(castAt * 60f)) cast.Invoke(g, new object[] { me.Id, slot, cursor, false });
      if (vest && a > 1.3f && grab == null) foreach (var q in g.Gadgets.Values) if (grab == null || q.Pos.X > grab.Pos.X) grab = q;
      if (vest && grab != null && g.Gadgets.ContainsKey(grab.Id) && grab.Pos.CloserThan(me.Pos, 24f)) typeof(Game).GetMethod("HostFloorGadget", inst).Invoke(g, new object[] { me, grab.Id, false });  // (E)
      V2 walk = vest && grab != null && g.Gadgets.ContainsKey(grab.Id) ? (grab.Pos - me.Pos).Normalized() : V2.Zero; bool armed = Game.RocketOn(me); if (rocket && !armed && a > 1.6f) walk = (cursor - me.Pos).Normalized(); V2 aim = rocket && armed ? home + new V2(460f, -30f + 60f * Mathf.Sin(t * 1.3f)) : cursor;
      if (walk.LengthSq < 0.1f && !vest && !rocket) me.Pos = home;
      host.Poll(); g.FixedStep(1f / 60f, new PlayerInput { AimAt = aim, Move = walk, Fire = armed }); g.Update(1f / 60f); if (!vest && !rocket) me.Pos = home; if (rocket) me.Aim = (aim - me.Pos).Angle; me.Disp = me.Pos; me.Flash = 0f;
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      set("camZoom", num("SCZOOM", dart ? 2f : air ? 1.35f : clay ? 2f : rocket ? 1.35f : 2.4f)); set("camFocus", home + new V2(num("SCX", dart ? 120f : air ? 130f : clay ? 130f : rocket ? 240f : 10f), num("SCY", dart || clay ? -25f : 0f))); set("tdLean", V2.Zero); set("aimLine", false); set("trauma", 0f);
      bool keep = t >= from && (i - Mathf.RoundToInt(from * 60f)) % every == 0;
      if (keep) { Graphics.Card = null; GpuRecord(name + "-" + n++.ToString("000"), true, frame); steps.Add(env + " " + a.ToString("0.00", ci)); Graphics.Card = (m, x, y, z) => { }; }
      else frame();
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}
