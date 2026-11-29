using System;
using System.Collections.Generic;
using System.Reflection;
using Arena;

// POSSESS=<s since the cast>: Possess, the Healer Arcanist's 1st-ability key 2 (Core/Possess.cs, Game/PossessLook.cs), cast on a
// Grunt and played through the real game with Fire held: your statue on the left, you walking the Grunt to the right and
// shooting at the enemies past it. Use with mode hud.
static partial class Shot {
  static void PossessScene() {
    string ts = Environment.GetEnvironmentVariable("POSSESS");
    if (ts == null) return;
    float T = float.Parse(ts, System.Globalization.CultureInfo.InvariantCulture);
    var gm = host.Game; gm.Bot = false;
    var flags = BindingFlags.NonPublic | BindingFlags.Instance;
    gm.Props.Clear(); gm.Layout = LayoutId.Open;
    gm.Enemies.Clear(); gm.Bullets.Clear(); gm.Effects.Clear(); gm.Zones.Clear(); gm.Minions.Clear(); gm.Orbs.Clear();
    V2 body = new V2(520f, 500f), host0 = new V2(760f, 470f), walkTo = new V2(820f, 420f);
    int n = 0;
    foreach (var q in gm.Players.Values) if (q != me) { q.Pos = q.Disp = n++ == 0 ? new V2(600f, 600f) : new V2(420f, 380f); q.Hp = q.MaxHp * 0.45f; }
    me.Kit = Kit.Arcanist; me.Role = Role.Healer; me.Def = Defs.Get(Role.Healer); me.Slots[0].Id = AbilityId.Possess;
    me.Pos = me.Disp = body; me.Aim = 0f; me.Hp = me.MaxHp * 0.7f;
    var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
    Func<EnemyType, V2, Enemy> add = (t, at) => { var e = (Enemy)spawn.Invoke(gm, new object[] { t, at, 0f, 0, false }); e.SpawnT = 0f; e.Pos = e.Disp = at; return e; };
    var grunt = add(EnemyType.Grunt, host0); grunt.Hp = grunt.MaxHp = 300f;
    var rnd = new Random(7);
    for (int i = 0; i < 5; i++) {
      var e = add(i == 2 ? EnemyType.Brute : EnemyType.Grunt, walkTo + new V2(230f + (float)rnd.NextDouble() * 80f, -160f + i * 75f));
      e.Hp = e.MaxHp = 1e5f; e.FrozenT = 999f;
    }
    var sq = (List<EnemyType>)typeof(Game).GetField("spawnQueue", flags).GetValue(gm);
    sq.Clear(); for (int i = 0; i < 50; i++) sq.Add(EnemyType.Grunt);
    gm.State = MatchState.Fighting;
    var slot = me.Slots[0]; slot.Charges = 1; slot.Timer = 0f;
    var keep = new HashSet<int>(gm.Enemies.Keys);
    typeof(Game).GetMethod("HostAbility", flags, null, new[] { typeof(int), typeof(int), typeof(V2), typeof(bool) }, null).Invoke(gm, new object[] { me.Id, 0, host0, false });
    V2 aim = walkTo + new V2(300f, -20f);
    int frames = (int)Math.Round(T * 60f);
    for (int f = 0; f < frames; f++) {
      foreach (var id in new List<int>(gm.Enemies.Keys)) if (!keep.Contains(id)) gm.Enemies.Remove(id);
      gm.State = MatchState.Fighting;
      float k = Math.Min(1f, f / 60f);
      me.Pos = host0 + (walkTo - host0) * k;
      host.Poll(); gm.FixedStep(1f / 60f, new PlayerInput { AimAt = aim, Fire = true }); gm.Update(1f / 60f);
    }
    foreach (var q in gm.Players.Values) q.Disp = q.Pos;
    foreach (var e in gm.Enemies.Values) e.Disp = e.Pos;
    me.Disp = me.Pos;
    Console.Error.WriteLine("possess: T {0:0.00} enemy {1} attacks {2} healed {3:0.0}", me.PsT, me.PsEnemy, me.PsAttacks, me.PsHealed);
  }
}
