using System.Collections.Generic;
using System;
using System.Linq;
using System.Reflection;
using Arena;

// ARCANIST=tank|healer|dps|shards|rift|grimoire (mode hud; ZOOM=1.6 for a closer look): the Arcanist's kit (Core/Arcanist.cs, Game/ArcanistLook.cs) drawn by
// the game's own paths.
//   shards: three Orbit Shards Arcanists: one circling with a shard flung at a grunt, a time-lapse of a second one's curved way home and two cut shots shattering; one in Shard Guard holding five caught shots
//     (Refract), one mid Prism Lance (its shards in a spear, Wind 0.8).
//   grasp: Kinetic Grasp's knot of four grunts in front of you (GRASP=aim the pick ring at the cursor before a cast (no ZOOM), hold with shots striking its shell, pull mid-drag with the
//     tethers bright, burst the thrown knot landing among six grunts; ZOOM=2.4).
//   tank: Orbit Shards round you (one flung at a grunt), Kinetic Grasp holding a knot of four grunts, a Grand Sigil with enemy shots frozen on its rim
//         and grunts in it with rune binds rising, circling and bound.
//   healer: a Sanctum Sigil with four of its six runes left (the Glyph Stylus: glyphs / glyphsmend).
//   glyphs / glyphsmend: the Glyph Stylus (GlyphStylus.cs): the Harm set in the ring (two waiting, one flying, two stuck to a Brute with an
//     arc between them, so the pips show), a Mend glyph working on an ally, the Mend set stowed and re-inscribing; glyphsmend: the Mend
//     set out instead (three waiting, a socket, one on the ally) and the Harm set stowed.
//   rift: the Rift Orb (RiftOrb.cs): a well with three grunts pulled in, one nearly out of time, one orb in flight, a collapse bursting.
//   grimoire: the Grimoire (Grimoire.cs): the book open at the Chain arc mid page-flip (GRHELD=1: held at the Nova), a Bolt through a
//     grunt, a Chain arc across three grunts and a Nova ring.
//   dps: Dancing Blades (one dancing on a Brute, DANCE=<s> into its Crossing Cuts, default 0.4; one flying, one waiting), Runic Array's rift open
//     with blades curving in, a Telekinetic Crush grip open (three grunts lifted, three caught shots, the meter at 62%).
//   ruin: Sigil of Ruin on a Brute (3.2 s left, 86 stored) and on a grunt about to burst, a burst going off; Phase Step's rune just
//     left with its streak to you, and an older one about to blow.
static partial class Shot {
  static void ArcanistScene() {
    string mode = Environment.GetEnvironmentVariable("ARCANIST");
    if (mode == null) return;
    var gm = host.Game; gm.Bot = false;
    var bf = BindingFlags.NonPublic | BindingFlags.Instance;
    var spawn = typeof(Game).GetMethod("SpawnEnemyAt", bf);
    var spawnM = typeof(Game).GetMethod("SpawnMinion", bf);
    var addZ = typeof(Game).GetMethod("AddZone", bf);
    var spawnB = typeof(Game).GetMethod("SpawnBullet", bf);
    foreach (var e in gm.Enemies.Values) e.Hp = 0f;
    gm.Enemies.Clear(); gm.Bullets.Clear(); gm.Effects.Clear(); gm.Zones.Clear(); gm.Minions.Clear(); gm.Orbs.Clear();
    if (gm.Profile != null) foreach (EnemyType et2 in Enum.GetValues(typeof(EnemyType))) gm.Profile.TagSeen[et2.ToString()] = 99;
    foreach (var bp in gm.Players.Values) { bp.AegisT = 0f; bp.BarrierT = 0f; }
    foreach (var q in gm.Players.Values) if (q != me) q.Pos = q.Disp = new V2(-400f, -400f);
    bool shardsMode = mode == "shards", graspMode = mode == "grasp";
    if (shardsMode || graspMode) mode = "tank";
    bool ruinMode = mode == "ruin";
    if (ruinMode) mode = "dps";
    string glyphMode = mode == "glyphs" || mode == "glyphsmend" ? mode : null;
    if (glyphMode != null) mode = "healer";
    me.Role = mode == "tank" ? Role.Tank : mode == "healer" ? Role.Healer : Role.Dps; me.Def = Defs.Get(me.Role);
    me.Kit = Kit.Arcanist; me.Weapon = Defs.Weapon(me.Role, Kit.Arcanist, 0);
    me.MaxHp = me.Def.Hp * Defs.KitHpMult(Kit.Arcanist); me.Hp = me.MaxHp;
    me.Slots[0].Id = Upgrades.FirstAbility(me.Role, Kit.Arcanist, 0); me.Slots[Upgrades.UltSlot].Id = Upgrades.Ultimate(me.Role, Kit.Arcanist);
    me.Pos = me.Disp = new V2(700f, 470f);
    Func<EnemyType, V2, float, Enemy> put = (t, p, face) => {
      var e = (Enemy)spawn.Invoke(gm, new object[] { t, p, 0f, 0, false });
      e.SpawnT = 0f; e.Pos = e.Disp = p; e.Facing = face; e.FireT = 99f; return e;
    };
    Func<MinionKind, V2, Minion> companion = (k, p) => { var m = (Minion)spawnM.Invoke(gm, new object[] { k, me, p, -1f, true }); m.Pos = m.Disp = p; return m; };
    Func<ZoneKind, V2, float, float, float, Zone> zone = (k, p, r, dur, left) => { var z = (Zone)addZ.Invoke(gm, new object[] { k, me, p, r, dur }); z.T = left; return z; };
    Func<byte, V2, V2, int, Bullet> shot = (k, p, v, owner) => { var b = (Bullet)spawnB.Invoke(gm, new object[] { k, p, v, 0f, 3f, 10f, owner, false, 0f }); b.Pos = p; return b; };
    if (ruinMode) {  // Sigil of Ruin and Phase Step (SigilOfRuin.cs, PhaseStep.cs; their looks in Game/SigilOfRuinLook.cs, PhaseStepLook.cs)
      me.Slots[0].Id = AbilityId.SigilOfRuin; me.Slots[1].Id = AbilityId.PhaseStep; me.Slots[1].MaxCharges = 2; me.Slots[1].Charges = 1; me.Slots[1].Timer = 3f;
      me.Pos = me.Disp = new V2(640f, 520f); me.Aim = -0.5f;
      var brute = put(EnemyType.Brute, me.Pos + new V2(220f, -150f), MathX.Pi); brute.StunT = 0f;
      brute.RuinT = 3.2f; brute.RuinStored = 86f; brute.RuinShare = Game.RuinShare; brute.RuinBy = me.Id;
      put(EnemyType.Grunt, brute.Pos + new V2(70f, 40f), MathX.Pi); put(EnemyType.Grunt, brute.Pos + new V2(-60f, 60f), MathX.Pi);
      var g2 = put(EnemyType.Grunt, me.Pos + new V2(-330f, -230f), 0f); g2.RuinT = 0.6f; g2.RuinStored = 24f;
      gm.Effects.Add(new Effect { Kind = FxKind.RuinBurst, Pos = me.Pos + new V2(400f, 60f), Color = Game.RuinGold, Radius = Game.RuinSplash + 14f, Dur = 0.55f, T = 0.55f * 0.25f });
      put(EnemyType.Grunt, me.Pos + new V2(380f, 40f), MathX.Pi);
      V2 left = me.Pos + new V2(-Game.PhaseRange, 0f);
      gm.Effects.Add(new Effect { Kind = FxKind.PhaseRune, Pos = left, Pos2 = me.Pos, Color = Game.PhaseViolet, Radius = Game.PhaseBlast, Dur = Game.PhaseDelay, T = Game.PhaseDelay * 0.2f });
      for (int i = 0; i < 2; i++) put(EnemyType.Grunt, left + new V2(-40f + i * 60f, 45f - i * 80f), 0f);
      V2 old = me.Pos + new V2(-150f, 170f);
      gm.Effects.Add(new Effect { Kind = FxKind.PhaseRune, Pos = old, Pos2 = old + new V2(220f, 0f), Color = Game.PhaseViolet, Radius = Game.PhaseBlast, Dur = Game.PhaseDelay, T = Game.PhaseDelay * 0.85f });
      Console.Error.WriteLine("ruin");
    } else if (graspMode) {
      string phase = Environment.GetEnvironmentVariable("GRASP") ?? "hold";
      me.Pos = me.Disp = new V2(560f, 500f); me.Aim = -0.35f;
      var held = new List<Enemy>();
      for (int i = 0; i < 4; i++) held.Add(put(EnemyType.Grunt, me.Pos, MathX.Pi));
      float maxR = held.Max(e => e.Radius), knotR = Game.KnotRadius(held.Count, maxR);
      V2 knotAt = Game.GraspHoldPoint(me, knotR);
      for (int i = 0; i < held.Count; i++) {
        V2 slot = Game.KnotSlot(knotAt, i, held.Count, 0.4f, Game.KnotSpread(held.Count, maxR));
        if (phase == "pull") slot = knotAt + (slot - knotAt) + V2.FromAngle(me.Aim + (i - 1.5f) * 0.25f) * (110f + i * 30f);
        held[i].Pos = held[i].Disp = slot; held[i].StunT = 1f; me.KgHeld.Add(held[i].Id);
      }
      var s1 = put(EnemyType.Grunt, knotAt + new V2(230f, -110f), MathX.Pi);
      var s2 = put(EnemyType.Grunt, knotAt + new V2(260f, 40f), MathX.Pi);
      if (phase == "hold") {
        shot(Defs.SmallShot, V2.Lerp(s1.Pos, knotAt, 0.5f), (knotAt - s1.Pos).Normalized() * 300f, -1);
        shot(Defs.SmallShot, V2.Lerp(s2.Pos, knotAt, 0.7f), (knotAt - s2.Pos).Normalized() * 300f, -1);
        gm.Effects.Add(new Effect { Kind = FxKind.Spark, Pos = knotAt + (s1.Pos - knotAt).Normalized() * knotR, Color = Kits.Get(MinionKind.OrbitShard).Color, Radius = 14f, Dur = 0.2f, T = 0.08f });
      }
      if (phase == "burst") {
        me.KgHeld.Clear();
        V2 at = me.Pos + new V2(190f, 40f);
        for (int i = 0; i < 6; i++) { var e = put(EnemyType.Grunt, at + V2.FromAngle(i * 1.05f) * (28f + i * 6f), MathX.Pi); e.StunT = 1f; }
        foreach (var e in held) e.Pos = e.Disp = new V2(-500f, -500f);
        gm.Effects.Add(new Effect { Kind = FxKind.GraspBurst, Pos = at, Color = Kits.Get(MinionKind.OrbitShard).Color, Radius = Game.GraspBurst, Dur = Game.GraspBurstFx, T = Game.GraspBurstFx * 0.22f });
      }
      if (phase == "aim") {  // ready, nothing held: the pick ring at the cursor over the grunts, two outside it
        me.KgHeld.Clear(); me.Slots[0].Charges = 1; me.Slots[0].Timer = 0f;
        V2 cur = me.Pos + new V2(240f, -70f);
        for (int i = 0; i < held.Count; i++) { held[i].Pos = held[i].Disp = cur + V2.FromAngle(i * 1.6f) * (i == 0 ? 0f : 26f + i * 6f); held[i].StunT = 0f; }
        put(EnemyType.Grunt, cur + new V2(95f, 10f), MathX.Pi); put(EnemyType.Grunt, cur + new V2(-30f, -100f), MathX.Pi);
        float ws = 1280f / Game.Width;
        UnityEngine.Input.mousePosition = new UnityEngine.Vector3(cur.X * ws, 720f - cur.Y * ws, 0f);
        me.Aim = (cur - me.Pos).Angle;
      }
      Console.Error.WriteLine("grasp: " + phase);
    } else if (shardsMode) {
      Func<Player, V2, float, List<Minion>> ring = (q, at, aimA) => {
        q.Role = Role.Tank; q.Def = Defs.Get(Role.Tank); q.Kit = Kit.Arcanist; q.Weapon = Defs.Weapon(Role.Tank, Kit.Arcanist, 0);
        q.Pos = q.Disp = at; q.Aim = aimA; q.Hp = q.MaxHp;
        var list = new List<Minion>();
        for (int i = 0; i < 4; i++) {
          float a = 0.5f + MathX.Tau * i / 4f;
          var m = (Minion)spawnM.Invoke(gm, new object[] { MinionKind.OrbitShard, q, at + V2.FromAngle(a) * Game.OsOrbit, -1f, true });
          m.Pos = m.Disp = at + V2.FromAngle(a) * Game.OsOrbit; m.Aim = a + MathX.Pi / 2f; list.Add(m);
        }
        return list;
      };
      me.Pos = me.Disp = new V2(640f, 470f);
      var g1 = put(EnemyType.Grunt, me.Pos + new V2(-170f, -90f), 0f);
      var mine = ring(me, me.Pos, (g1.Pos - me.Pos).Angle);
      mine[0].Sent = true; mine[0].Wind = 0.5f; mine[0].Pos = mine[0].Disp = me.Pos + (g1.Pos - me.Pos) * 0.62f; mine[0].Aim = (g1.Pos - me.Pos).Angle;
      shot(Defs.SmallShot, me.Pos + new V2(-40f, 70f), new V2(150f, -100f), 0);
      // a second shard on its curved way home, and two shots just cut (their splinters 0.1 s on)
      V2 turnAt = me.Pos + new V2(-230f, -130f), home = me.Pos + V2.FromAngle(mine[1].Aim - MathX.Pi / 2f) * Game.OsOrbit;
      mine[1].Sent = true; mine[1].Wind = 0.5f; mine[1].Pos = mine[1].Disp = Game.ShardHomeAt(turnAt, home, 70f, 0.75f);
      mine[1].Aim = (Game.ShardHomeAt(turnAt, home, 70f, 0.77f) - mine[1].Disp).Angle;
      var af = BindingFlags.NonPublic | BindingFlags.Instance;
      var seenT = typeof(ArenaApp).GetNestedType("ShotSeen", BindingFlags.NonPublic);
      var shatter = typeof(ArenaApp).GetMethod("ShardShatter", af);
      var partsF = typeof(ArenaApp).GetField("parts", af); var partNF = typeof(ArenaApp).GetField("partN", af);
      for (int k = 1; k <= 4; k++) {  // a time-lapse of the way home: where that shard was a moment before, every 0.1 of the trip
        float u = 0.75f - k * 0.15f;
        var ghost = (Minion)spawnM.Invoke(gm, new object[] { MinionKind.OrbitShard, me, Game.ShardHomeAt(turnAt, home, 70f, u), -1f, true });
        ghost.Pos = ghost.Disp = Game.ShardHomeAt(turnAt, home, 70f, u); ghost.Sent = true; ghost.Wind = 0.5f;
        ghost.Aim = (Game.ShardHomeAt(turnAt, home, 70f, u + 0.02f) - ghost.Disp).Angle;
      }
      var jg = typeof(ArenaApp).GetField("juiceGame", af); var appGame = typeof(ArenaApp).GetField("game", af);
      if (jg != null && appGame != null) jg.SetValue(app, appGame.GetValue(app));
      if (seenT != null && shatter != null) {
        int from = (int)partNF.GetValue(app);
        foreach (var m in new[] { mine[2], mine[3] }) {
          var ss = Activator.CreateInstance(seenT, true);
          seenT.GetField("Pos").SetValue(ss, m.Pos + new V2(4f, 3f)); seenT.GetField("Vel").SetValue(ss, (m.Pos - me.Pos).Normalized() * -170f);
          seenT.GetField("Radius").SetValue(ss, 4f); seenT.GetField("Kind").SetValue(ss, Defs.SmallShot);
          shatter.Invoke(app, new object[] { ss });
        }
        var arr = (Array)partsF.GetValue(app); int to = (int)partNF.GetValue(app);
        for (int i = from; i < to; i++) {
          object o = arr.GetValue(i); var pt = o.GetType();
          var pos = (V2)pt.GetField("Pos").GetValue(o); var vel = (V2)pt.GetField("Vel").GetValue(o);
          pt.GetField("Pos").SetValue(o, pos + vel * 0.1f); pt.GetField("Life").SetValue(o, (float)pt.GetField("Life").GetValue(o) - 0.1f);
          pt.GetField("Rot").SetValue(o, (float)pt.GetField("Rot").GetValue(o) + (float)pt.GetField("Spin").GetValue(o) * 0.1f);
          arr.SetValue(o, i);
        }
      }
      var others = gm.Players.Values.Where(q => q != me).ToList();
      if (others.Count > 0) {
        var gq = others[0];
        ring(gq, me.Pos + new V2(230f, 10f), MathX.Pi);
        gq.ShardGuard = true;
        var caught = typeof(Player).GetField("ShardCaught");
        if (caught != null) caught.SetValue(gq, 5);
        foreach (var m in gm.Minions.Values.Where(m => m.Owner == gq.Id)) { float a = (m.Pos - gq.Pos).Angle; m.Pos = m.Disp = gq.Pos + V2.FromAngle(a) * Game.OsGuardOrbit; }
        for (int k = 0; k < 4; k++) shot(Defs.SmallShot, gq.Pos + V2.FromAngle(-2.2f + k * 0.35f) * (110f + k * 25f), V2.FromAngle(-2.2f + k * 0.35f + MathX.Pi) * 170f, 0);
        put(EnemyType.Sniper, gq.Pos + new V2(150f, -120f), MathX.Pi * 0.8f);
      }
      if (others.Count > 1) {
        var lq = others[1];
        var lg = put(EnemyType.Brute, me.Pos, 0f);
        var ls = ring(lq, me.Pos + new V2(-160f, -190f), 0f);
        V2 dir = new V2(1f, 0f);
        for (int i = 0; i < ls.Count; i++) { ls[i].Sent = true; ls[i].Wind = 0.8f; ls[i].Aim = 0f; ls[i].Pos = ls[i].Disp = lq.Pos + dir * (36f + 170f + (ls.Count - 1 - i) * 16f); }
        lg.Pos = lg.Disp = lq.Pos + dir * 300f;
        Console.Error.WriteLine("shards: 3 players");
      }
    } else if (mode == "rift") {
      me.Weapon = Defs.Weapon(Role.Dps, Kit.Arcanist, 1); me.Aim = -0.2f;
      var w1 = zone(ZoneKind.RiftOrb, new V2(930f, 390f), Game.RiftR, Game.RiftTime, Game.RiftTime * 0.62f);  // a well with three grunts pulled in
      w1.Landed = true; w1.Aim = 3f;
      put(EnemyType.Grunt, w1.Pos + new V2(-24f, 10f), 0f); put(EnemyType.Grunt, w1.Pos + new V2(18f, -20f), MathX.Pi); put(EnemyType.Grunt, w1.Pos + new V2(14f, 26f), 2f);
      put(EnemyType.Brute, w1.Pos + new V2(78f, 40f), MathX.Pi);
      var w2 = zone(ZoneKind.RiftOrb, new V2(820f, 640f), Game.RiftR, Game.RiftTime, Game.RiftTime * 0.15f);  // nearly out of time, one grunt
      w2.Landed = true; w2.Aim = 1f;
      put(EnemyType.Grunt, w2.Pos + new V2(20f, -6f), MathX.Pi);
      var fly = zone(ZoneKind.RiftOrb, me.Pos + new V2(130f, -60f), Game.RiftFlyR, Game.RiftTime, Game.RiftTime);  // one in flight
      fly.Origin = new V2(1100f, 250f);
      gm.Effects.Add(new Effect { Kind = FxKind.RiftCollapse, Pos = new V2(470f, 300f), Pos2 = new V2(3f, 1f), Color = Kits.Get(ZoneKind.RiftOrb).Color, Radius = Game.RiftBurst, Dur = 0.55f, T = 0.55f * 0.45f });
      put(EnemyType.Grunt, new V2(430f, 280f), 0.5f); put(EnemyType.Grunt, new V2(505f, 330f), 2.5f);
    } else if (mode == "grimoire") {
      me.Weapon = Defs.Weapon(Role.Dps, Kit.Arcanist, 2); me.Aim = 0f;
      var book = companion(MinionKind.Grimoire, me.Pos + V2.FromAngle(me.Aim + MathX.Pi * 0.6f) * Game.GrHover);
      book.Stacks = Game.GrArc; book.Wind = 0.45f;
      string held = Environment.GetEnvironmentVariable("GRHELD");
      if (held == "1") { book.Stacks = Game.GrNova | Game.GrHeldBit; book.Wind = 0f; }
      shot(Defs.GrimoireBolt, me.Pos + new V2(150f, -10f), new V2(820f, -40f), me.Id);  // the Bolt, through a grunt
      put(EnemyType.Grunt, me.Pos + new V2(240f, -14f), MathX.Pi);
      var c1 = put(EnemyType.Grunt, new V2(980f, 300f), MathX.Pi); var c2 = put(EnemyType.Grunt, new V2(1060f, 360f), MathX.Pi); var c3 = put(EnemyType.Grunt, new V2(1090f, 250f), MathX.Pi);
      gm.Effects.Add(new Effect { Kind = FxKind.GrimoireArc, Pos = book.Pos, Pos2 = c1.Pos, Color = Kits.Get(MinionKind.Grimoire).Color, Radius = 0f, Dur = 0.3f, T = 0.06f });
      gm.Effects.Add(new Effect { Kind = FxKind.GrimoireArc, Pos = c1.Pos, Pos2 = c2.Pos, Color = Kits.Get(MinionKind.Grimoire).Color, Radius = 1f, Dur = 0.3f, T = 0.08f });
      gm.Effects.Add(new Effect { Kind = FxKind.GrimoireArc, Pos = c2.Pos, Pos2 = c3.Pos, Color = Kits.Get(MinionKind.Grimoire).Color, Radius = 2f, Dur = 0.3f, T = 0.1f });
      V2 nova = new V2(520f, 640f);  // a Nova a moment before, round where you stood
      gm.Effects.Add(new Effect { Kind = FxKind.GrimoireNova, Pos = nova, Color = Kits.Get(MinionKind.Grimoire).Color, Radius = Game.GrNovaR, Dur = 0.4f, T = 0.4f * 0.45f });
      put(EnemyType.Grunt, nova + new V2(70f, -20f), MathX.Pi); put(EnemyType.Grunt, nova + new V2(-60f, 40f), 0f);
    } else if (mode == "tank") {
      me.Aim = 0f;
      var held = new List<Enemy> { put(EnemyType.Grunt, me.Pos, MathX.Pi), put(EnemyType.Grunt, me.Pos, MathX.Pi), put(EnemyType.Grunt, me.Pos, MathX.Pi), put(EnemyType.Grunt, me.Pos, MathX.Pi) };
      float maxR = held.Max(e => e.Radius), knotR = Game.KnotRadius(held.Count, maxR);
      V2 knotAt = Game.GraspHoldPoint(me, knotR);
      for (int i = 0; i < held.Count; i++) { held[i].Pos = held[i].Disp = Game.KnotSlot(knotAt, i, held.Count, 0.4f, Game.KnotSpread(held.Count, maxR)); held[i].StunT = 1f; me.KgHeld.Add(held[i].Id); }
      var grunt = put(EnemyType.Grunt, new V2(980f, 330f), MathX.Pi);
      for (int i = 0; i < 4; i++) {
        float a = 0.9f + MathX.Tau * i / 4f;
        var m = companion(MinionKind.OrbitShard, me.Pos + V2.FromAngle(a) * Game.OsOrbit);
        m.Aim = a + MathX.Pi / 2f;
        if (i == 0) { m.Sent = true; m.Pos = m.Disp = me.Pos + (grunt.Pos - me.Pos) * 0.6f; m.Aim = (grunt.Pos - me.Pos).Angle; m.Wind = 0.5f; }
      }
      var sig = zone(ZoneKind.GrandSigil, me.Pos, Game.SigilRadius, 8f, 5f);
      for (int k = 0; k < 11; k++) {
        float a = -2.4f + k * 0.42f;
        shot(Defs.SmallShot, sig.Pos + V2.FromAngle(a) * (Game.SigilRadius - 10f), V2.FromAngle(a + MathX.Pi) * 200f, 0);
      }
      put(EnemyType.Grunt, me.Pos + new V2(-120f, 90f), 0f).SigilT = Game.SigilSnap + 0.9f;  // rune binds at each step: bound,
      put(EnemyType.Grunt, me.Pos + new V2(110f, 110f), 2.4f).SigilT = Game.SigilRise + 0.45f;  // circling,
      put(EnemyType.Grunt, me.Pos + new V2(-40f, -150f), 1.4f).SigilT = 0.24f;  // rising
      put(EnemyType.Sniper, new V2(420f, 200f), 0.6f);
      put(EnemyType.Sniper, new V2(1000f, 650f), MathX.Pi * 1.2f);
    } else if (glyphMode != null) {
      bool mendOut = glyphMode == "glyphsmend";
      foreach (var q in gm.Players.Values) { q.ShieldHp = 0f; q.ShieldT = 0f; q.GadgetOn = false; }
      var ally = gm.Players.Values.FirstOrDefault(q => q != me);
      if (ally != null) { ally.Pos = ally.Disp = me.Pos + new V2(-150f, 70f); ally.Hp = ally.MaxHp * 0.45f; }
      var brute = put(EnemyType.Brute, me.Pos + new V2(190f, -60f), MathX.Pi);
      brute.Hp = brute.MaxHp * 0.7f;
      put(EnemyType.Grunt, me.Pos + new V2(230f, 120f), MathX.Pi * 1.1f);
      put(EnemyType.Sniper, new V2(460f, 230f), 0.7f);
      me.Aim = (brute.Pos - me.Pos).Angle;
      int ring = 0;
      Action<bool, byte, float, int, V2> glyph = (mend, state, wind, link, at) => {
        var m = companion(MinionKind.Glyph, at);
        m.Stacks = state | (mend ? Game.GlyMendBit : 0) | (mendOut ? Game.GlyModeBit : 0);
        m.Wind = wind; m.LinkTo = link; m.Duration = state == Game.GlyStuck ? 0.6f : 0f; m.Aim = (at - me.Pos).Angle;
      };
      Func<int, V2> slot = i => { float a = 0.4f + MathX.Tau * i / Game.GlyphSet; return me.Pos + new V2((float)Math.Cos(a), (float)Math.Sin(a) * 0.82f) * Game.GlyphOrbit; };
      Func<V2, float, float, V2> rim = (c, r, a) => c + V2.FromAngle(a) * (r + 6f);
      // the set in the ring
      bool o = mendOut;
      if (!o) {
        glyph(false, Game.GlyRing, 1f, 0, slot(ring++));
        glyph(false, Game.GlyRing, 1f, 0, slot(ring++));
        glyph(false, Game.GlyFly, 1f, brute.Id, me.Pos + (brute.Pos - me.Pos) * 0.55f + new V2(0f, -26f));
        glyph(false, Game.GlyStuck, 1f, brute.Id, rim(brute.Pos, brute.Radius, 2.2f));
        glyph(false, Game.GlyStuck, 1f, brute.Id, rim(brute.Pos, brute.Radius, 4.1f));
        glyph(true, Game.GlyStuck, 1f, ally != null ? ally.Id : 0, ally != null ? rim(ally.Pos, ally.Def.BodyR, 0.6f) : me.Pos);
        glyph(true, Game.GlyStowed, 1f, 0, me.Pos); glyph(true, Game.GlyStowed, 1f, 0, me.Pos);
        glyph(true, Game.GlyStowed, 0.45f, 0, me.Pos); glyph(true, Game.GlyStowed, 0f, 0, me.Pos);
      } else {
        for (int i = 0; i < 3; i++) glyph(true, Game.GlyRing, 1f, 0, slot(ring++));
        glyph(true, Game.GlyEmpty, 0f, 0, slot(ring++));
        glyph(true, Game.GlyStuck, 1f, ally != null ? ally.Id : 0, ally != null ? rim(ally.Pos, ally.Def.BodyR, 0.6f) : me.Pos);
        glyph(false, Game.GlyStuck, 1f, brute.Id, rim(brute.Pos, brute.Radius, 2.2f));
        glyph(false, Game.GlyStowed, 1f, 0, me.Pos); glyph(false, Game.GlyStowed, 1f, 0, me.Pos);
        glyph(false, Game.GlyStowed, 0.6f, 0, me.Pos); glyph(false, Game.GlyStowed, 0f, 0, me.Pos);
      }
      me.AimAt = o && ally != null ? ally.Pos : brute.Pos;
    } else if (mode == "healer") {
      var ally = gm.Players.Values.FirstOrDefault(q => q != me);
      if (ally != null) { ally.Pos = ally.Disp = me.Pos + new V2(150f, -30f); ally.Hp = ally.MaxHp * 0.55f; }
      me.Aim = (new V2(1000f, 400f) - me.Pos).Angle;
      var z = zone(ZoneKind.SanctumSigil, me.Pos, Game.SanctumRadius, 8f, 5.5f);
      z.Aim = 1 | 2 | 8 | 32;
      put(EnemyType.Grunt, new V2(1010f, 390f), MathX.Pi);
      put(EnemyType.Grunt, Game.SanctumRune(z, 2) + new V2(30f, -18f), MathX.Pi * 1.3f);
      put(EnemyType.Sniper, new V2(460f, 230f), 0.7f);
    } else {
      var brute = put(EnemyType.Brute, new V2(960f, 400f), MathX.Pi);
      brute.Hp = brute.MaxHp * 0.6f;
      me.Aim = (brute.Pos - me.Pos).Angle;
      var dance = companion(MinionKind.DancingBlade, brute.Pos); dance.Sent = true; dance.Wind = 1f; dance.Aim = me.Aim;  // came in on your aim
      float danceAt; if (float.TryParse(Environment.GetEnvironmentVariable("DANCE") ?? "0.4", System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out danceAt)) ArenaApp.BladeDancePreview = danceAt;
      var fly = companion(MinionKind.DancingBlade, me.Pos + (brute.Pos - me.Pos) * 0.45f); fly.Sent = true; fly.Wind = 0.5f; fly.Aim = me.Aim;
      var wait = companion(MinionKind.DancingBlade, me.Pos + V2.FromAngle(me.Aim + MathX.Pi) * Game.BladeHover); wait.Aim = me.Aim;
      me.ArrayT = 4f;
      me.AimAt = brute.Pos; ArenaApp.ArrayOpenPreview = 1f;
      for (int k = 0; k < 4; k++) {  // rift blades curving in on the Brute
        V2 from = Game.ArrayRift(me.Pos, me.Aim), to = brute.Pos - from;
        V2 side = new V2(-to.Y, to.X).Normalized() * ((k % 2) * 2f - 1f) * (60f - k * 12f);
        V2 at = from + to * (0.25f + k * 0.18f) + side, dir = (brute.Pos - at).Normalized() - side.Normalized() * 0.4f;
        shot(Defs.SpectralBlade, at, dir.Normalized() * 700f, me.Id);
      }
      var crush = zone(ZoneKind.TelekineticCrush, new V2(545f, 335f), Game.CrushGripR, Game.CrushZoneLife, Game.CrushZoneLife);  // the grip, open
      crush.Aim = 3f;  // three caught shots orbiting inside
      me.CrushOn = true; me.CrushMeter = 0.62f; me.CrushZone = crush.Id;
      put(EnemyType.Grunt, crush.Pos + new V2(-22f, 8f), 0f).StunT = 0.3f;
      put(EnemyType.Grunt, crush.Pos + new V2(20f, -16f), 0f).StunT = 0.3f;
      put(EnemyType.Grunt, crush.Pos + new V2(6f, 26f), 0f).StunT = 0.3f;
      put(EnemyType.Sniper, new V2(1050f, 640f), MathX.Pi * 1.2f);
    }
    Console.Error.WriteLine("arcanist: " + mode);
  }
}
