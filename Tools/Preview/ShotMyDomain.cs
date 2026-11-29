using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Arena;

// DOMAIN=<s since the cast> [DOMAINCAP=1]: My Domain, the Tank Arcanist's second ultimate (Core/MyDomain.cs, Game/MyDomainLook.cs), cast
// and played through the real game: you in the middle of a ring of grunts and two Thugs, all shooting, some outside the circle. The match runs
// 1.5 s first (shots in flight), then you cast; you keep flinging Orbit Shards at the held enemies, so their stored hits build up. A negative
// DOMAIN poses before the cast (to -1.5). With clip.sh (live, no VAR) the scene keeps playing: you keep firing and cast when the clock comes round,
// e.g. DOMAIN=-0.5 FRAMES=170 CLIPSTEP=3 ZOOM=1.05 CAMAT=640,500 Tools/Preview/clip.sh domain hud 1 6 1
static partial class Shot {
  static void MyDomainScene() {
    string ts = Environment.GetEnvironmentVariable("DOMAIN");
    if (ts == null) return;
    var inv = System.Globalization.CultureInfo.InvariantCulture;
    float T = Math.Max(-1.5f, float.Parse(ts, inv));
    var gm = host.Game; gm.Bot = false;
    var flags = BindingFlags.NonPublic | BindingFlags.Instance;
    gm.Props.Clear(); gm.Layout = LayoutId.Open;
    gm.Enemies.Clear(); gm.Bullets.Clear(); gm.Effects.Clear(); gm.Zones.Clear(); gm.Minions.Clear(); gm.Orbs.Clear();
    if (gm.Profile != null) foreach (EnemyType et in Enum.GetValues(typeof(EnemyType))) gm.Profile.TagSeen[et.ToString()] = 99;
    V2 mid = new V2(640f, 500f);
    foreach (var q in gm.Players.Values) if (q != me) q.Pos = q.Disp = new V2(-600f, -600f);
    me.Kit = Kit.Arcanist; me.Role = Role.Tank; me.Def = Defs.Get(Role.Tank); me.Weapon = Defs.Weapon(Role.Tank, Kit.Arcanist, 0);
    me.MaxHp = me.Def.Hp * Defs.KitHpMult(Kit.Arcanist); me.Hp = me.MaxHp;
    me.Slots[0].Id = Upgrades.FirstAbility(Role.Tank, Kit.Arcanist, 0); me.Slots[Upgrades.UltSlot].Id = AbilityId.MyDomain;
    me.Pos = me.Disp = mid; me.Aim = 0f;
    foreach (var q in gm.Players.Values) q.DevGod = true;
    if (Environment.GetEnvironmentVariable("DOMAINCAP") == "1") me.MasteryXp[AbilityId.MyDomain] = 99999f;
    var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
    var rnd = new Random(11);
    for (int i = 0; i < 18; i++) {
      float a = i * MathX.Tau / 18f + (float)rnd.NextDouble() * 0.25f, d = i % 3 == 0 ? 360f + (float)rnd.NextDouble() * 70f : 130f + (float)rnd.NextDouble() * 150f;
      V2 at = mid + new V2((float)Math.Cos(a) * d, (float)Math.Sin(a) * d * 0.78f);
      var type = i == 4 || i == 13 ? EnemyType.Thug : EnemyType.Grunt;
      var e = (Enemy)spawn.Invoke(gm, new object[] { type, at, 0f, 0, false });
      e.SpawnT = 0f; e.Pos = e.Disp = at; e.Hp = e.MaxHp = type == EnemyType.Thug ? 420f : 150f; e.FireT = (float)rnd.NextDouble() * 1.2f;
    }
    var sq = (List<EnemyType>)typeof(Game).GetField("spawnQueue", flags).GetValue(gm);
    sq.Clear();
    gm.State = MatchState.Fighting;
    var slot = me.Slots[Upgrades.UltSlot]; slot.Charges = 1; slot.Timer = 0f;
    var keep = new HashSet<int>(gm.Enemies.Keys);
    var cast = typeof(Game).GetMethod("HostAbility", flags, null, new[] { typeof(int), typeof(int), typeof(V2), typeof(bool) }, null);
    int step = 0, castAt = 90, target = 0;
    HostInput = () => {
      foreach (var id in new List<int>(gm.Enemies.Keys)) if (!keep.Contains(id)) gm.Enemies.Remove(id);
      sq.Clear(); gm.State = MatchState.Fighting; me.Pos = mid;
      if (step == castAt) cast.Invoke(gm, new object[] { me.Id, Upgrades.UltSlot, mid, false });
      step++;
      var held = gm.Enemies.Values.Where(e => e.Hp > 0f && e.Pos.DistanceTo(mid) < 330f).OrderBy(e => Math.Atan2(e.Pos.Y - mid.Y, e.Pos.X - mid.X)).ToList();
      if (held.Count == 0) return new PlayerInput { AimAt = mid + new V2(200f, 0f) };
      if (step % 20 == 0) target++;
      return new PlayerInput { AimAt = held[target % held.Count].Pos, Fire = step > 20 };
    };
    int frames = (int)Math.Round((T + 1.5f) * 60f);
    for (int f = 0; f < frames; f++) { host.Poll(); gm.FixedStep(1f / 60f, HostInput()); gm.Update(1f / 60f); }
    foreach (var q in gm.Players.Values) q.Disp = q.Pos;
    foreach (var e in gm.Enemies.Values) e.Disp = e.Pos;
    Zone dz = gm.Zones.Values.FirstOrDefault(z => z.Kind == ZoneKind.MyDomain);
    Console.Error.WriteLine("domain: zone {0} age {1:0.00} bullets {2} stored {3:0}", dz != null, dz != null ? Game.MdAge(dz) : -1f, gm.Bullets.Count, gm.Enemies.Values.Sum(e => e.DomainStored));
  }
}
