using System; using System.Collections.Generic; using System.IO; using System.Reflection; using Arena; using UnityEngine;
// CASTCLIP=<WeaponId>[:tap|:alt|:althold]|a:<AbilityId> (GPU=1 VIEW=3d; cast.sh runs it, a spell a run, and makes the sheets): a caster close up in the 3D view, through the real
// game: Fire held (or tapped, or the Alt) or an ability cast at CASTAT (0.3 s) at three grunts out of the picture. A frame after another (x-000.gpu, ...), and x.steps.
// CASTTO=<s> (1.8), CASTEVERY=<frames> (6), CASTHOLD=<s> how long Fire is held (1.2), CASTZOOM (5), CASTAIM=<rad> (0.6: to the right and toward you), CASTWALK=1 (strafing), REDUCED=1.
// CASTCAM=<px>: the picture's middle that far along the aim (230: on the grunts). An ability that is held (Meteor) is let go of after CASTHOLD.
// CASTFOE=<EnemyType>: those in place of the grunts (round it too: CASTAROUND).
// CASTFREE=1: five grunts, and they walk at it (and are pushed, pulled, thrown) as in the game.
// CASTAROUND=<n>: eight (or n, if more) all round it instead, a Brute among them, walking in. CASTPRESS=<s>: the ability's key again, that long after the cast. CASTWEAPON=<WeaponId>: what an ability's caster holds. CASTKILL=<s>: two of them die, that long after the cast. CASTDOWN=<s>: it goes down.
// CASTSTAT=1: no pictures; how far its hands go from where they were when it was cast, and how much its chest leans, turns and sinks (the figure's units, degrees).
static partial class Shot {
  /// Its lean, turn, sink, turn of the whole body and lift now (SpellMoves.cs); null: it has none.
  static float[] CastPose(ArenaApp app, Player p)
  {
    var of = typeof(ArenaApp).GetField("cmBodies", BindingFlags.NonPublic | BindingFlags.Instance); var all = of == null ? null : (System.Collections.IDictionary)of.GetValue(app); var b = all != null && all.Contains(p.Id) ? all[p.Id] : null; if (b == null) return null;
    var now = (float[])b.GetType().GetField("Now").GetValue(b); return Array.ConvertAll(new[] { "KtLean", "KtTwist", "KtCrouch", "KtYaw", "KtUp" }, k => now[(int)typeof(ArenaApp).GetField(k, BindingFlags.NonPublic | BindingFlags.Static).GetRawConstantValue()]);
  }
  static bool CastClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("CASTCLIP"); if (env == null) return false;
    var ci = System.Globalization.CultureInfo.InvariantCulture; Func<string, float, float> num = (k, d) => { var v = Environment.GetEnvironmentVariable(k); return v == null ? d : float.Parse(v, ci); };
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    V2 home = new V2(700f, 450f); foreach (var p in g.Players.Values) { p.DevGod = p != me || Environment.GetEnvironmentVariable("CASTHURT") != "1"; if (p != me) p.Pos = p.Disp = new V2(150f, 820f); }
    var q = env.Split(':'); bool spell = q[0] == "a"; string how = !spell && q.Length > 1 ? q[1] : ""; var id = spell ? (AbilityId)Enum.Parse(typeof(AbilityId), q[1]) : AbilityId.None; int slot = 0; Kit kit; Role role; WeaponDef w;
    if (spell) { var def = Upgrades.Ability(id); if (def.Choice == AbilityDef.Ult || def.UltKey > 0) slot = Upgrades.UltSlot; kit = def.Kit; role = def.Role; w = Environment.GetEnvironmentVariable("CASTWEAPON") is string cw ? Defs.WeaponOf((WeaponId)Enum.Parse(typeof(WeaponId), cw)) : Defs.Weapon(role, kit, 0); }
    else { w = Defs.WeaponOf((WeaponId)Enum.Parse(typeof(WeaponId), q[0])); kit = w.Kit; role = w.Role; }
    me.Kit = kit; me.Role = role; me.Def = Defs.Get(role); me.Weapon = w; me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    if (spell) { me.Slots[slot].Id = id; me.Slots[slot].Charges = 1; me.Slots[slot].Timer = 0f; }
    float aim = num("CASTAIM", 0.6f), castAt = num("CASTAT", 0.3f), hold = num("CASTHOLD", 1.2f), to = num("CASTTO", 1.8f), zoom = num("CASTZOOM", 5f); int every = (int)num("CASTEVERY", 6f), n = 0; bool gun = !spell && Game.IsFlameStream(w.Id), spears = !spell && w.Id == WeaponId.Stonespear && how.StartsWith("alt");  // (what their Alts need first: a stream that is out, spears to send)
    bool walk = Environment.GetEnvironmentVariable("CASTWALK") != null;
    V2 dir = V2.FromAngle(aim), target = home + dir * 230f; var foes = new List<Enemy>(); var spots = new List<V2>();
    bool free = Environment.GetEnvironmentVariable("CASTFREE") != null;
    foreach (var s in free ? new[] { -40f, 0f, 40f, -75f, 62f } : new[] { -40f, 0f, 40f }) { var at = target + dir.Orthogonal() * s + (free ? dir * (MathX.Fmod(spots.Count * 67f, 190f) - 50f) : V2.Zero); var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { (EnemyType)Enum.Parse(typeof(EnemyType), Environment.GetEnvironmentVariable("CASTFOE") ?? "Grunt"), at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; if (!free) e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; foes.Add(e); spots.Add(at); }
    if (Environment.GetEnvironmentVariable("CASTAROUND") != null) {
      free = true; g.Enemies.Clear(); foes.Clear(); spots.Clear(); var round = new[] { new V2(118f, 26f), new V2(92f, -78f), new V2(-98f, 52f), new V2(186f, -34f), new V2(-122f, -52f), new V2(160f, 92f), new V2(-196f, 8f), new V2(30f, 104f) };
      { var more = new List<V2>(round); int want = (int)num("CASTAROUND", 1f); for (int k = 8; k < want; k++) more.Add(V2.FromAngle(k * 2.4f) * (110f + MathX.Fmod(k * 47f, 220f))); round = more.ToArray(); }
      for (int k = 0; k < round.Length; k++) { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { k == 3 ? EnemyType.Brute : (EnemyType)Enum.Parse(typeof(EnemyType), Environment.GetEnvironmentVariable("CASTFOE") ?? "Grunt"), home + round[k], 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Hp = e.MaxHp = 1e6f; foes.Add(e); spots.Add(home + round[k]); }
    }
    float press = num("CASTPRESS", -1f); int kill = Mathf.RoundToInt((castAt + num("CASTKILL", 999f)) * 60f), down = Mathf.RoundToInt((castAt + num("CASTDOWN", 999f)) * 60f);
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(-400f, 360f, 0f); var steps = new List<string>();
    var cast = typeof(Game).GetMethod("HostAbility", inst, null, new[] { typeof(int), typeof(int), typeof(V2), typeof(bool) }, null); if (Environment.GetEnvironmentVariable("REDUCED") != null) set("fxReduced", true);
    bool stat = Environment.GetEnvironmentVariable("CASTSTAT") != null; Vector3 r0 = Vector3.zero, l0 = Vector3.zero; float farR = 0f, farL = 0f; var most = new float[5]; Func<string, object> get = k => { var fi = typeof(ArenaApp).GetField(k, f2); return fi == null ? null : fi.GetValue(app); };
    Graphics.Card = (m, x, y, z) => { };
    for (int i = spears ? -120 : -40; i < to * 60f; i++) {
      float t = i / 60f; bool on = t >= castAt && t < castAt + hold, tap = MathX.Fmod(t - castAt, 0.3f) < 0.06f, fire = !spell && on && (how == "" || how == "tap" && tap || gun && how == "alt") || spears && t > -1.2f && t < -1.1f, alt = !spell && on && (how == "althold" || how == "alt" && (gun ? t >= castAt + 0.6f && t < castAt + 0.65f : t < castAt + 0.05f));
      foreach (int k in new List<int>(g.Enemies.Keys)) if (!foes.Contains(g.Enemies[k])) g.Enemies.Remove(k);
      for (int k = 0; k < foes.Count; k++) { var e = foes[k]; e.FireT = 99f; e.Hp = 1e6f; if (!free || i < 0) e.Pos = spots[k]; }
      if (i == kill) for (int k = 0; k < 2; k++) { g.Enemies.Remove(foes[0].Id); foes.RemoveAt(0); spots.RemoveAt(0); } if (i == down) me.Downed = true;
      g.State = MatchState.Fighting; if (me.DevGod) me.InvulnT = 0f; if (!walk) me.Pos = home; if (spell && i == Mathf.RoundToInt(castAt * 60f)) cast.Invoke(g, new object[] { me.Id, slot, target, false }); if (spell && press > 0f && i == Mathf.RoundToInt((castAt + press) * 60f)) cast.Invoke(g, new object[] { me.Id, slot, target, false }); if (spell && t > castAt && t >= castAt + hold) g.OnAbilityUp(me.Id);  // (a Meteor is held)
      host.Poll(); g.FixedStep(1f / 60f, new PlayerInput { AimAt = me.Pos + dir * 230f, Fire = fire, WeaponAction = alt, Move = walk ? dir.Orthogonal() * (t < 0.9f ? 1f : -1f) : V2.Zero }); g.Update(1f / 60f); if (!walk) me.Pos = home; me.Disp = me.Pos; me.Flash = 0f;
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      set("camZoom", zoom); set("camFocus", me.Pos + new V2(0f, -12f) + dir * num("CASTCAM", 0f)); set("tdLean", V2.Zero); set("aimLine", false); set("trauma", 0f);
      if (stat) {
        frame(); GL.Tris.Clear(); GUI.Log.Clear(); Vector3 r = (Vector3)get("figR"), l = (Vector3)get("figL"); var bodies = (System.Collections.IDictionary)get("wpBodies");
        if (bodies.Contains(me.Id)) { var b = bodies[me.Id]; var bt = b.GetType(); if (Time.frameCount - (int)bt.GetField("Hands").GetValue(b) <= 1) { r = (Vector3)bt.GetField("HandR").GetValue(b); l = (Vector3)bt.GetField("HandL").GetValue(b); } }
        if (t < castAt) { r0 = r; l0 = l; } else { farR = Mathf.Max(farR, (r - r0).magnitude); farL = Mathf.Max(farL, (l - l0).magnitude); }
        var v = CastPose(app, me); if (v != null && t >= castAt) for (int k = 0; k < 5; k++) most[k] = Mathf.Max(most[k], Mathf.Abs(v[k]));
        continue;
      }
      if (gripTo != null) { if (i >= 0 && i % every == 0) GripFrame(frame, t); else frame(); GL.Tris.Clear(); GUI.Log.Clear(); continue; }  // (ShotGrip.cs)
      if (i == 0) Graphics.Card = null;
      if (i >= 0 && i % every == 0) { GpuRecord(name + "-" + n++.ToString("000"), true, frame); steps.Add(env + " " + t.ToString("0.00", ci)); }
      else { if (i > 0) Graphics.Card = (m, x, y, z) => { }; frame(); if (i > 0) Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    if (gripTo != null) { gripW.Close(); Environment.Exit(0); }
    if (stat) { File.WriteAllText(name + ".stat", string.Format(ci, "{0}\t{1:0}\t{2:0}\t{3:0}\t{4:0}\t{5:0}\t{6:0}\t{7:0}\n", env, farR, farL, most[0], most[1], most[2], most[3], most[4])); Environment.Exit(0); }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}
