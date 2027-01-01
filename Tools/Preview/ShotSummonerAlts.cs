using System;
using System.Collections.Generic;
using System.Reflection;
using Arena;
using UnityEngine;

// SUMALT=<alt>,<seconds since the press>: one of the Summoner's late Alts (Core/SummonerAlts.cs, Game/SummonerAltsLook.cs) played
// through the real game: you stand at (520, 470) with a knot of still grunts ahead (and one to the side), your companions are let
// out first, then Alt is pressed with the cursor on the knot. <alt>: rally (Golem Staff; try 0.25 in the air, 0.6 the slam),
// bloom (Sprite Staff, the grunts seeded first; 0.3), uproot (Treant Rod: loose; 0.4), nova (Wisp Lantern; 0.35), ring (Imp Caller,
// the knot round you instead, Alt held; 1.5). Use with `ZOOM=1.5 CAMAT=700,450 shot.sh x hud 1 6 1`.
static partial class Shot {
  static void SummonerAltsScene() {
    string ts = Environment.GetEnvironmentVariable("SUMALT");
    if (ts == null) return;
    var inv = System.Globalization.CultureInfo.InvariantCulture;
    string[] parts = ts.Split(',');
    string alt = parts[0];
    float T = parts.Length > 1 ? float.Parse(parts[1], inv) : 0.3f;
    var gm = host.Game; gm.Bot = false;
    var flags = BindingFlags.NonPublic | BindingFlags.Instance;
    var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
    foreach (var e in gm.Enemies.Values) e.Hp = 0f;
    gm.Props.Clear(); gm.Layout = LayoutId.Open;
    if (gm.Profile != null) foreach (EnemyType et in Enum.GetValues(typeof(EnemyType))) gm.Profile.TagSeen[et.ToString()] = 99;
    for (int i = 0; i < 3; i++) Step(host);
    gm.Bullets.Clear(); gm.Effects.Clear(); gm.Zones.Clear(); gm.Minions.Clear(); gm.Orbs.Clear(); gm.Coins.Clear();
    Role role = alt == "rally" ? Role.Tank : alt == "bloom" || alt == "uproot" ? Role.Healer : Role.Dps;
    int key = alt == "rally" || alt == "bloom" ? 0 : alt == "uproot" || alt == "nova" ? 1 : 2;
    me.Kit = Kit.Summoner; me.Role = role; me.Def = Defs.Get(role); me.Weapon = Defs.Weapon(role, Kit.Summoner, key); me.MaxHp = me.Hp = me.Def.Hp;
    foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    foreach (var q in gm.Players.Values) { q.AegisT = 0f; q.UltT = 0f; q.DevGod = true; if (q != me) q.Pos = q.Disp = new V2(260f, 300f); }
    V2 home = new V2(520f, 470f), knot = home + new V2(alt == "uproot" ? 290f : 270f, -20f);
    var spots = alt == "ring"
      ? new[] { new V2(85f, -20f), new V2(60f, 70f), new V2(-75f, 50f), new V2(-30f, -90f), new V2(95f, 55f), new V2(230f, -60f) }
      : alt == "nova"
      ? new[] { new V2(300f, -40f), new V2(-260f, 200f), new V2(330f, 90f) }
      : new[] { knot - home + new V2(-30f, -40f), knot - home + new V2(40f, 25f), knot - home + new V2(-10f, 60f), knot - home + new V2(75f, -35f), knot - home + new V2(0f, 125f), knot - home + new V2(-150f, 160f) };
    var mobs = new List<Enemy>();
    foreach (var at0 in spots) {
      var e = (Enemy)spawn.Invoke(gm, new object[] { EnemyType.Grunt, home + at0, 0f, 0, false });
      e.SpawnT = 0f; e.Hp = e.MaxHp = 1e5f; e.Pos = e.Disp = home + at0; e.FireT = 99f; e.Speed = 0f; mobs.Add(e);
    }
    var sq = (List<EnemyType>)typeof(Game).GetField("spawnQueue", flags).GetValue(gm);
    gm.State = MatchState.Fighting;
    float warm = alt == "ring" ? 6f : alt == "rally" ? 2.2f : 1.2f;  // the imps all waiting; the Golem stood up
    int pressAt = (int)Math.Round(warm * 60f), frames = pressAt + (int)Math.Round(T * 60f);
    Time.unscaledDeltaTime = 1f / 60f;
    V2 aimAt = alt == "ring" ? home + new V2(200f, 0f) : knot;
    for (int f = 0; f < frames; f++) {
      sq.Clear();
      if (f == pressAt - 1 && alt == "bloom")
        foreach (var e in mobs) if (e.Pos.CloserThan(knot, 120f)) { e.SeededBy = me.Id; e.SeededT = Game.SeedTime; }
      if (f == pressAt + 1 && alt == "nova")  // a grunt on each wisp's line, to show the pass-through hits
        foreach (var m in new List<Minion>(gm.Minions.Values)) if (m.Owner == me.Id && m.Sent) {
          V2 at = home + (m.Goal - home).Normalized() * 210f;
          var e = (Enemy)spawn.Invoke(gm, new object[] { EnemyType.Grunt, at, 0f, 0, false });
          e.SpawnT = 0f; e.Hp = e.MaxHp = 1e5f; e.Pos = e.Disp = at; e.FireT = 99f; e.Speed = 0f; mobs.Add(e);
        }
      foreach (var e in mobs) { e.FireT = 99f; e.Hp = e.MaxHp; }
      me.Pos = me.Disp = home; me.Hp = me.MaxHp; me.Aim = (aimAt - home).Angle; me.AimAt = aimAt;
      Time.unscaledTime += 1f / 60f; Time.time = f / 60f;
      host.Poll(); gm.FixedStep(1f / 60f, new PlayerInput { AimAt = aimAt, WeaponAction = f >= pressAt && (alt == "ring" || f < pressAt + 2) }); gm.Update(1f / 60f);
      foreach (var q in gm.Players.Values) q.Disp = q.Pos;
      foreach (var e in gm.Enemies.Values) e.Disp = e.Pos;
      foreach (var m in gm.Minions.Values) m.Disp = m.Pos;
    }
    int n = 0; foreach (var m in gm.Minions.Values) if (m.Owner == me.Id) n++;
    Console.Error.WriteLine("sumalt {0}: {1:0.00} s after the press, minions {2}, effects {3}", alt, T, n, gm.Effects.Count);
  }
}
