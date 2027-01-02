using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// The reworked Calling weapons through the real game (Core/CallingAlts.cs and a file per weapon; looks Views/Models/CallingMoves.cs), a frame at a time for callclip.sh:
//   CALLPLAY=<siege|slug|flak|defib|nano|tether|spike|pod|mini>-<fire|alt>[,<every>] (GPU=1 VIEW=3d). fire: Fire held at a pack (the slug clicked back as it comes home), you stepping about (flak: shot at from all sides). alt: the Alt into it. A Healer's has a hurt ally by them.
static partial class Shot {
  static bool CallPlayClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("CALLPLAY"); if (env == null) return false;
    var q = env.Split(','); string gun = q[0].Split('-')[0]; bool alt = q[0].EndsWith("-alt"); var call = CallMoves.Calls[gun]; int every = q.Length > 1 ? int.Parse(q[1]) : 1, n = 0; var inv = System.Globalization.CultureInfo.InvariantCulture;
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false; foreach (var o in others) o.Game.Bot = false; NetPeer.PeerTimeout = 1e9;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    V2 home = new V2(560f, 460f), aim = home + (alt ? new V2(238f, -4f) : new V2(220f, 2f));
    foreach (var p in g.Players.Values) { p.Stats = new Stats(); p.AegisT = 0f; foreach (var sl in p.Slots) sl.Id = AbilityId.None; if (p != me) p.Pos = p.Disp = new V2(150f, 820f); }
    me.Kit = Kit.Soldier; me.Role = Game.CallingRole(call); me.Def = Defs.Get(me.Role); me.Weapon = Defs.Weapon(me.Role, Kit.Soldier, 0); me.Taken.Clear(); g.GrantUpgrade(me.Id, Array.FindIndex(Upgrades.All, u => u.Calling == call && u.CallingTier == 1));
    if (Game.WayOf(call) == Game.CallingWay.SecondSlot) typeof(Game).GetMethod("DoSwap", inst).Invoke(g, new object[] { me }); me.MaxHp = me.Hp = me.Def.Hp; me.Pos = me.Disp = home; me.Aim = 0f;
    var foes = new List<Enemy>(); V2 mid = aim - home; var spots = new[] { mid + new V2(-52f, -26f), mid + new V2(6f, 10f), mid + new V2(-26f, 44f), mid + new V2(44f, -36f), mid + new V2(52f, 30f), new V2(34f, 44f), new V2(8f, -50f) };
    if (gun == "slug") spots = alt ? new[] { new V2(112f, 2f), new V2(126f, -40f), new V2(128f, 44f), new V2(172f, -12f), new V2(176f, 34f) } : new[] { new V2(150f, 4f), new V2(226f, -60f), new V2(140f, 84f), new V2(262f, 24f), new V2(296f, -18f), new V2(300f, 44f) };
    bool mount = Game.WayOf(call) == Game.CallingWay.AutoFire; if (gun == "flak") { for (int i = 0; i < 2; i++) foreach (var n2 in new[] { "Quick Traverse" }) g.GrantUpgrade(me.Id, Array.FindIndex(Upgrades.All, u => u.Name == n2)); spots = new[] { new V2(196f, -60f), new V2(226f, -8f), new V2(200f, 52f), new V2(264f, -42f), new V2(266f, 30f), new V2(236f, 84f) }; }
    if (gun == "defib") spots = alt ? new[] { new V2(64f, -38f), new V2(10f, -66f), new V2(-52f, 24f), new V2(98f, 14f), new V2(-36f, -50f) } : new[] { new V2(176f, -5f), new V2(236f, 7f), new V2(300f, -4f) };
    if (gun == "nano") spots = new[] { new V2(138f, -42f), new V2(158f, 34f), new V2(186f, -14f), new V2(196f, 48f) };
    if (gun == "tether") spots = new[] { new V2(96f, -24f), new V2(128f, 14f), new V2(158f, -34f), new V2(170f, 30f), new V2(108f, 52f) };
    if (gun == "pod") spots = new[] { new V2(178f, -62f), new V2(218f, -28f), new V2(190f, 20f), new V2(236f, 52f), new V2(262f, 2f), new V2(170f, 66f) };
    if (gun == "mini") spots = new[] { new V2(168f, -40f), new V2(196f, 26f), new V2(232f, -8f), new V2(-260f, 34f), new V2(-214f, 14f), new V2(-206f, 72f) };
    if (gun == "spike") spots = new[] { new V2(150f, -46f), new V2(212f, 20f), new V2(168f, 44f), new V2(236f, -44f), new V2(120f, 12f), new V2(262f, 46f) };
    bool healer = Game.CallingRole(call) == Role.Healer; Player mate = null; foreach (var p in g.Players.Values) if (healer && p != me && mate == null) mate = p; V2 by = gun == "defib" && alt ? new V2(52f, 44f) : gun == "nano" ? new V2(56f, -64f) : new V2(104f, 3f);
    var spawnShot = typeof(Game).GetMethod("SpawnBullet", inst); int shots = 0;
    foreach (var s in spots) { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Grunt, home + s, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Speed = 0f; e.Pos = e.Disp = home + s; e.Hp = e.MaxHp = 1e6f; foes.Add(e); }
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(-400f, 360f, 0f); float zoom = float.Parse(Environment.GetEnvironmentVariable("CALLZOOM") ?? "2.5", inv), end = gun == "tether" || gun == "spike" && !alt ? 3.6f : gun == "spike" ? 2.2f : gun == "flak" || gun == "defib" && !alt ? 5f : gun == "mini" ? 4f : alt ? 3f : 3.2f; var steps = new List<string>();
    for (int i = gun == "spike" && alt ? -180 : -60; i < end * 60f; i++) {
      float t = i / 60f; const float dt = 1f / 60f; bool fire = !alt && t >= 0.1f && t < end - 1f, press = alt && t >= 0.1f && t < 0.11f; if (fire && g.SlugAway(me)) fire = g.SlugComing(me, 120f);  // (batted)
      foreach (int id in new List<int>(g.Enemies.Keys)) if (!foes.Contains(g.Enemies[id])) g.Enemies.Remove(id);
      for (int k = 0; k < foes.Count; k++) { var e = foes[k]; e.FireT = 99f; e.Hp = 1e6f; e.Ang = MathX.Pi; if (t < 0f) e.Pos = home + spots[k]; } g.State = MatchState.Fighting; me.Hp = me.MaxHp; if (t < 0f) me.Pos = home; if (mate != null) { mate.Pos = mate.Disp = home + by; mate.Hp = Math.Max(mate.Hp, 1f); if (t < 0f) mate.Hp = mate.MaxHp * 0.2f; if (gun == "tether") { float u = Math.Max(0f, Math.Min(1f, (t - 0.15f) / 1.35f)); u = u * u * (3f - 2f * u); mate.Pos = mate.Disp = home + V2.FromAngle(-0.5f + 0.92f * u - 0.42f * Math.Max(0f, Math.Min(1f, (t - 1.55f) / 0.3f))) * 214f; if (t > 1.8f) mate.Hp = mate.MaxHp; } } if (gun == "flak" && t > 0f && t * 3.8f > shots) { var e = foes[shots * 5 % foes.Count]; spawnShot.Invoke(g, new object[] { Defs.SmallShot, e.Pos, (me.Pos - e.Pos).Normalized() * 210f, 0f, 5f, 5f, 0, false, 0f }); shots++; }
      if (gun == "mini" && t > 0f && t < 2.2f) foes[3].Pos = home + V2.Zero + new V2(t < 1.2f ? Math.Max(-260f, Math.Min(-118f, -260f + 260f * (t - 0.65f))) : Math.Min(-44f, -118f + 260f * Math.Max(0f, t - 1.7f)), 34f - 20f * Math.Min(1f, t / 2f));  // (one comes from behind, and too close)
      if (gun == "nano") { fire = t > (alt ? 0f : 0.25f) && t < (alt ? 1.1f : 2f); press = alt && Math.Abs(t - 1.15f) < dt * 0.6f; }
      // the Railspike: one in each of them, then the Magnet (fire: a full charge, and four quick ones)
      if (gun == "spike") { float each = alt ? 0.45f : 0.55f, from = alt ? -2.9f : 1.15f, k = (t - from) / each; int on = Math.Max(0, Math.Min(foes.Count - 1, (int)Math.Floor(k))); bool big = !alt && t < 1.15f; fire = big ? t > 0.05f && t < 1f : k >= 0f && k < (alt ? foes.Count : 4) && k - Math.Floor(k) < 0.45f; press = alt && Math.Abs(t - 0.1f) < dt * 0.6f; aim = alt && t > -0.1f ? home + new V2(200f, 0f) : (big ? foes[3] : foes[on]).Pos; if (alt && t < 0.1f) me.Hp = me.MaxHp; }
      if (gun == "mini") foreach (var p in g.Players.Values) if (p != me) p.Pos = p.Disp = new V2(150f, 1400f);
      if (mount) fire = gun != "tether" && gun != "mini" && t > 0.3f && t < end - 0.4f; V2 walk = alt || t < 0f || t > (mount ? end : 2.6f) ? V2.Zero : new V2(0f, (gun == "defib" ? 0f : 0.55f) * (float)Math.Sin(t * 4.8f));
      foreach (var c in others) c.Poll();  // (drawing is slow: a guest that stays silent is dropped)
      host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = aim, Move = walk, Fire = fire, WeaponAction = press }); g.Update(dt); me.Disp = me.Pos;
      Time.time += dt; Time.unscaledTime += dt; Time.deltaTime = Time.unscaledDeltaTime = dt; Time.frameCount++;
      set("camZoom", zoom); set("camFocus", home + new V2(float.Parse(Environment.GetEnvironmentVariable("CALLX") ?? "150", inv), -40f)); set("tdLean", V2.Zero); set("aimLine", false);
      if (i >= 0 && i % every == 0) { GpuRecord(name + "-" + n++.ToString("000"), true, frame); steps.Add(Environment.GetEnvironmentVariable("CALLLABEL") == "1" ? t.ToString("0.00", inv) : ""); } else { Graphics.Card = (m, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames; moved {1:0} px", n, me.Pos.X - home.X); Environment.Exit(0); return true;
  }
}
