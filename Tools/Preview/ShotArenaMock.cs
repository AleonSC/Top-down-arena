using System;
using System.Reflection;
using Arena;

partial class Shot {
  /// MOCKFIGHT=1: three players against the Warden's faction in the core, standing still (his arena's look: VIEW=3d ZOOM=1.5 CAMAT=800,440).
  static void ArenaMockScene(Player me) {
    if (Environment.GetEnvironmentVariable("MOCKFIGHT") == null) return;
    var g = host.Game; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Minions.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear();
    var spawn = typeof(Game).GetMethod("SpawnEnemyAt", f2);
    var foe = new V2(1000f, 440f);
    int n = 0;
    foreach (var p in g.Players.Values) {
      var at = p == me ? new V2(655f, 505f) : n++ == 0 ? new V2(748f, 432f) : new V2(545f, 440f);
      p.Kit = p == me ? Kit.Soldier : n == 1 ? Kit.Knight : Kit.Elementalist;
      p.Role = p == me ? Role.Dps : n == 1 ? Role.Tank : Role.Healer;
      p.Def = Defs.Get(p.Role); p.Weapon = Defs.Weapon(p.Role, p.Kit, 0); p.Hp = p.MaxHp;
      p.Pos = p.Disp = at; p.Aim = (float)Math.Atan2(foe.Y - at.Y, foe.X - at.X);
    }
    Action<EnemyType, float, float> put = (type, x, y) => {
      var at = new V2(x, y);
      var e = (Enemy)spawn.Invoke(g, new object[] { type, at, 0f, 0, false });
      e.SpawnT = 0f; e.Spawning = false; e.Disp = e.Pos = at;
      var to = x < 820f ? me.Pos : new V2(748f, 432f);
      e.Facing = (float)Math.Atan2(to.Y - y, to.X - x);
    };
    put(EnemyType.RiotShield, 905f, 432f); put(EnemyType.Thug, 985f, 520f); put(EnemyType.Guard, 935f, 352f); put(EnemyType.Guard, 1040f, 400f);
    put(EnemyType.Rioter, 862f, 545f); put(EnemyType.Rioter, 1090f, 555f); put(EnemyType.Rioter, 1005f, 335f);
    put(EnemyType.Shiv, 800f, 352f); put(EnemyType.Shiv, 700f, 372f);
    put(EnemyType.GasGrenadier, 1180f, 372f); put(EnemyType.TaserGuard, 1140f, 460f); put(EnemyType.SecurityGuard, 1230f, 540f); put(EnemyType.Turnkey, 800f, 250f);
    put(EnemyType.Guard, 320f, 650f); put(EnemyType.Rioter, 420f, 690f);
    int next = 9500;  // (theirs from the front, the players' own back at them)
    Action<byte, int, V2, V2, float, int> volley = (kind, owner, from, to, r, count) => {
      var d = to - from; float len = d.Length; d = d / len;
      for (int k = 0; k < count; k++) {
        float at = 34f + (len - 60f) * (k + 0.35f) / count;
        g.Bullets[next] = new Bullet { Id = next, Kind = kind, Owner = owner, Pos = from + d * at, Vel = d * (owner > 0 ? 760f : 300f), Radius = r, Dmg = 8f, Life = 1f, Life0 = 1.5f }; next++;
      }
    };
    volley(Defs.FastShot, me.Id, me.Pos, new V2(985f, 520f), 4f, 5);
    volley(Defs.FastShot, 0, new V2(1140f, 460f), new V2(748f, 432f), 6f, 3);
    volley(Defs.FastShot, 0, new V2(1230f, 540f), me.Pos, 6f, 4);
    volley(Defs.FastShot, 0, new V2(238f, 342f), new V2(545f, 440f), 6f, 2);
    volley(Defs.FastShot, 0, new V2(1362f, 558f), new V2(1000f, 470f), 6f, 1);
  }
}
