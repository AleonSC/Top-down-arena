using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Arena;

// DEVPATHS=<hub plan> [DEVPATHST=<s>]: F1 PATHS (Core/DevPaths.cs, Game/DevPathsLook.cs), each enemy's steering route, on a retired
// hub plan with walls (Bunker, Cross, Funnels, ...): Rioters and Guards round the arena chase you, played DEVPATHST s (default 1).
static partial class Shot {
  static void DevPathsScene() {
    string plan = Environment.GetEnvironmentVariable("DEVPATHS");
    if (plan == null) return;
    var inv = System.Globalization.CultureInfo.InvariantCulture;
    float T = float.Parse(Environment.GetEnvironmentVariable("DEVPATHST") ?? "1", inv);
    var gm = host.Game; gm.Bot = false;
    var flags = BindingFlags.NonPublic | BindingFlags.Instance;
    gm.Props.Clear();
    gm.RoomsUp = false; gm.DevSetLayout(RetiredHub(plan)); gm.LayoutAge = 99f;
    gm.Enemies.Clear(); gm.Bullets.Clear(); gm.Effects.Clear(); gm.Zones.Clear(); gm.Minions.Clear(); gm.Orbs.Clear();
    if (gm.Profile != null) foreach (EnemyType et in Enum.GetValues(typeof(EnemyType))) gm.Profile.TagSeen[et.ToString()] = 99;
    var d = Layouts.Get(gm.Layout);
    Func<V2, float, bool> free = (q, pad) => d.Solids.All(s => !Layouts.Inside(s, q, pad));
    V2 mid = new V2(Game.Width / 2f, Game.Height / 2f);
    var rnd = new Random(5);
    while (!free(mid, 30f)) mid += new V2((float)rnd.NextDouble() * 80f - 40f, (float)rnd.NextDouble() * 80f - 40f);
    foreach (var q in gm.Players.Values) { if (q != me) q.Pos = q.Disp = new V2(-600f, -600f); q.DevGod = true; }
    me.Pos = me.Disp = mid;
    var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
    for (int i = 0, tries = 0; i < 22 && tries < 5000; tries++) {
      var at = new V2(60f + (float)rnd.NextDouble() * (Game.Width - 120f), 60f + (float)rnd.NextDouble() * (Game.Height - 120f));
      if (!free(at, 24f) || at.CloserThan(mid, 260f)) continue;
      var e = (Enemy)spawn.Invoke(gm, new object[] { i % 3 == 2 ? EnemyType.Guard : EnemyType.Rioter, at, 0f, 0, false });
      e.SpawnT = 0f; e.Pos = e.Disp = at; e.Hp = e.MaxHp = 9999f;
      i++;
    }
    var sq = (List<EnemyType>)typeof(Game).GetField("spawnQueue", flags).GetValue(gm);
    sq.Clear();
    gm.State = MatchState.Fighting;
    gm.DevPaths = true;
    HostInput = () => { sq.Clear(); gm.State = MatchState.Fighting; me.Pos = mid; return new PlayerInput { AimAt = mid + new V2(200f, 0f) }; };
    int frames = (int)Math.Round(T * 60f);
    for (int f = 0; f < frames; f++) { host.Poll(); gm.FixedStep(1f / 60f, HostInput()); gm.Update(1f / 60f); }
    foreach (var q in gm.Players.Values) q.Disp = q.Pos;
    foreach (var e in gm.Enemies.Values) e.Disp = e.Pos;
  }
}
