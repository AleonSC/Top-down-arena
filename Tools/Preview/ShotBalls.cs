using System;
using System.Collections.Generic;
using System.Reflection;
using Arena;

// BALLS=<s> [BALLKIND=Fireball|Waterball|Earthball] [BALLHOLD=<s>]: the Fireball and its variants (Core/BallCharge.cs,
// Game/BallChargeLook.cs), played through the real game: a ring of grunts round you (a heavy among them); you tap out a spray
// of small balls, hold one to full and let it go, then Alt mid-charge for the Swirl. BALLHOLD=<s>: the last that many
// seconds you hold Fire, so the shot catches a ball growing in your hand.
static partial class Shot {
  static void BallsScene() {
    string ts = Environment.GetEnvironmentVariable("BALLS");
    if (ts == null) return;
    var inv = System.Globalization.CultureInfo.InvariantCulture;
    float T = float.Parse(ts, inv), hold = float.Parse(Environment.GetEnvironmentVariable("BALLHOLD") ?? "0", inv);
    var gm = host.Game; gm.Bot = false;
    var flags = BindingFlags.NonPublic | BindingFlags.Instance;
    gm.Props.Clear(); gm.Layout = LayoutId.Open;
    gm.Enemies.Clear(); gm.Bullets.Clear(); gm.Effects.Clear(); gm.Zones.Clear(); gm.Minions.Clear(); gm.Orbs.Clear();
    V2 mid = new V2(560f, 520f);
    var kind = (WeaponId)Enum.Parse(typeof(WeaponId), Environment.GetEnvironmentVariable("BALLKIND") ?? "Fireball");
    me.Kit = Kit.Elementalist; me.Role = Role.Dps; me.Def = Defs.Get(Role.Dps); me.Weapon = Defs.WeaponOf(kind);
    me.Pos = me.Disp = mid; me.Aim = 0f;
    foreach (var q in gm.Players.Values) { q.DevGod = true; if (q != me) q.Pos = q.Disp = mid + new V2(-260f, 200f); }
    var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
    var rnd = new Random(7);
    for (int i = 0; i < 12; i++) {
      float a = i * MathX.Tau / 12f + 0.2f, d = i % 3 == 0 ? 95f : 230f + (float)rnd.NextDouble() * 90f;
      V2 at = mid + V2.FromAngle(a) * d;
      var e = (Enemy)spawn.Invoke(gm, new object[] { i == 5 ? EnemyType.Thug : EnemyType.Grunt, at, 0f, 0, false });
      e.SpawnT = 0f; e.Pos = e.Disp = at; e.Hp = e.MaxHp = 1e5f;
    }
    var sq = (List<EnemyType>)typeof(Game).GetField("spawnQueue", flags).GetValue(gm);
    sq.Clear(); for (int i = 0; i < 50; i++) sq.Add(EnemyType.Grunt);
    gm.State = MatchState.Fighting;
    var keep = new HashSet<int>(gm.Enemies.Keys);
    int frames = (int)Math.Round(T * 60f);
    for (int f = 0; f < frames; f++) {
      float t = f / 60f;
      foreach (var id in new List<int>(gm.Enemies.Keys)) if (!keep.Contains(id)) gm.Enemies.Remove(id);
      foreach (var e in gm.Enemies.Values) { e.Hp = 1e5f; }
      gm.State = MatchState.Fighting; me.Pos = mid;
      float aimA = t < 1.2f ? -0.5f + t * 0.8f : t < 3f ? 0.35f : 2.6f;
      bool fire = t < 1.1f ? (int)(t / 0.1f) % 2 == 0 : t >= 1.3f && t < 2.75f || t >= 3.1f && t < 3.55f || hold > 0f && t >= T - hold;
      bool alt = t >= 3.5f && t < 3.55f;
      host.Poll(); gm.FixedStep(1f / 60f, new PlayerInput { AimAt = mid + V2.FromAngle(aimA) * 300f, Fire = fire, WeaponAction = alt }); gm.Update(1f / 60f);
    }
    foreach (var q in gm.Players.Values) q.Disp = q.Pos;
    foreach (var e in gm.Enemies.Values) e.Disp = e.Pos;
    int balls = 0; foreach (var b in gm.Bullets.Values) if (Game.IsBallShot(b.Kind)) balls++;
    Console.Error.WriteLine("balls: {0} in flight, zones {1}, draw {2:0.00}", balls, gm.Zones.Count, me.DrawT);
  }
}
