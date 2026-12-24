using System;
using System.Collections.Generic;
using System.Reflection;
using Arena;

// HAMSLAM=<s since you let go>: the Warhammer's slam played through the real game: you charge, let go and slam into a knot of grunts
// and a Thug (HAMHOLD=<s held>, default 1.05: full charge; 0.1: a tap). HAMLOOK=0..3: MOCKUP looks (Game/HammerSlamMock.cs: Faultline,
// Grid Break, Shockfront, Knight's Seal); left out: today's. HAMCROWD=1: a crowd of 26. Negative HAMSLAM: still charging. With clip.sh
// (live, no VAR) it plays on: HAMSLAM=-1.35 FRAMES=200 CLIPSTEP=1 ZOOM=2.4 CAMAT=690,455 Tools/Preview/clip.sh ham hud 1 6 1
static partial class Shot {
  static void HammerSlamScene() {
    string ts = Environment.GetEnvironmentVariable("HAMSLAM");
    if (ts == null) return;
    var inv = System.Globalization.CultureInfo.InvariantCulture;
    string look = Environment.GetEnvironmentVariable("HAMLOOK");
    ArenaApp.hammerMock = look == null ? -1 : int.Parse(look);
    float hold = float.Parse(Environment.GetEnvironmentVariable("HAMHOLD") ?? "1.05", inv), T = float.Parse(ts, inv);
    bool crowd = Environment.GetEnvironmentVariable("HAMCROWD") == "1";
    var gm = host.Game; gm.Bot = false;
    var flags = BindingFlags.NonPublic | BindingFlags.Instance;
    gm.Props.Clear(); gm.Layout = LayoutId.Open;
    gm.Enemies.Clear(); gm.Bullets.Clear(); gm.Effects.Clear(); gm.Zones.Clear(); gm.Minions.Clear(); gm.Orbs.Clear();
    if (gm.Profile != null) foreach (EnemyType et in Enum.GetValues(typeof(EnemyType))) gm.Profile.TagSeen[et.ToString()] = 99;
    V2 mid = new V2(600f, 425f), aimAt = mid + new V2(200f, 0f), hit = mid + new V2(100f, 0f);
    foreach (var q in gm.Players.Values) { q.DevGod = true; if (q != me) q.Pos = q.Disp = new V2(-600f, -600f); }
    me.Kit = Kit.Knight; me.Role = Role.Tank; me.Def = Defs.Get(Role.Tank); me.Weapon = Defs.WeaponOf(WeaponId.Warhammer);
    me.MaxHp = me.Def.Hp * Defs.KitHpMult(Kit.Knight); me.Hp = me.MaxHp;
    me.Pos = me.Disp = mid; me.Aim = 0f; me.DrawT = 0f; me.Flash = 0f; me.HamStance = 0;
    var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
    var spots = new Dictionary<Enemy, V2>();
    Action<EnemyType, V2, float> add = (type, at, hp) => {
      var e = (Enemy)spawn.Invoke(gm, new object[] { type, at, 0f, 0, false });
      e.SpawnT = 0f; e.Pos = e.Disp = at; e.Hp = e.MaxHp = hp; e.FireT = 99f; spots[e] = at;
    };
    add(EnemyType.Thug, hit + new V2(44f, -34f), 420f);
    add(EnemyType.Grunt, hit + new V2(-14f, -52f), 60f);
    add(EnemyType.Grunt, hit + new V2(30f, 40f), 160f);
    add(EnemyType.Grunt, hit + new V2(-34f, 42f), 160f);
    add(EnemyType.Grunt, hit + new V2(128f, 26f), 160f);
    if (crowd) {
      var rnd = new Random(7);
      for (int n = 0, tries = 0; n < 21 && tries < 900; tries++) {
        float a = (float)rnd.NextDouble() * MathX.Tau, d = 60f + (float)rnd.NextDouble() * 230f;
        V2 at = mid + new V2(90f, 0f) + new V2((float)Math.Cos(a) * d * 1.3f, (float)Math.Sin(a) * d * 0.8f);
        bool free = at.DistanceTo(mid) > 55f;
        foreach (var s in spots.Values) free &= s.DistanceTo(at) > 34f;
        if (free) { add(n % 9 == 4 ? EnemyType.Thug : EnemyType.Grunt, at, n % 9 == 4 ? 420f : 160f); n++; }
      }
    }
    var sq = (List<EnemyType>)typeof(Game).GetField("spawnQueue", flags).GetValue(gm);
    sq.Clear();
    gm.State = MatchState.Fighting;
    var keep = new HashSet<int>(gm.Enemies.Keys);
    int step = 0, press = 12, release = press + (int)Math.Round(hold * 60f);
    HostInput = () => {
      foreach (var id in new List<int>(gm.Enemies.Keys)) if (!keep.Contains(id)) gm.Enemies.Remove(id);
      sq.Clear(); gm.State = MatchState.Fighting; me.Pos = mid; gm.Bullets.Clear();
      if (step < release) foreach (var kv in spots) { kv.Key.Pos = kv.Value; }  // they stand still until it lands
      foreach (var kv in spots) kv.Key.FireT = 99f;
      step++;
      return new PlayerInput { AimAt = aimAt, Fire = step > press && step <= release };
    };
    int frames = Math.Max(1, release + (int)Math.Round(T * 60f));
    for (int f = 0; f < frames; f++) { host.Poll(); gm.FixedStep(1f / 60f, HostInput()); gm.Update(1f / 60f); }
    foreach (var q in gm.Players.Values) q.Disp = q.Pos;
    foreach (var e in gm.Enemies.Values) e.Disp = e.Pos;
    Console.Error.WriteLine("hammerslam: look {0} enemies {1} effects {2} drawT {3:0.00}", ArenaApp.hammerMock, gm.Enemies.Count, gm.Effects.Count, me.DrawT);
  }
}
