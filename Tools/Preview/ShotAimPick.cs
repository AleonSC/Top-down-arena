using System;
using System.Collections.Generic;
using System.Reflection;
using Arena;

// AIMPICK=<AbilityId>: the aim pick's ghost (Core/AimPick.cs, Game/AimPickLook.cs): you at (560, 470) with the ability in your
// 1st slot and its ghost up, the cursor at (820, 420) (on a teammate there, beside a few grunts). Use with
// `AIMPICK=BulletRain ZOOM=1.4 shot.sh x hud 1 6 2`; try Airstrike, Aeroaegis, SigilOfRuin, LeapSlam. AIMMASTERED=1: it's mastered.
static partial class Shot {
  static void AimPickScene() {
    string id = Environment.GetEnvironmentVariable("AIMPICK");
    if (id == null) return;
    var gm = host.Game; gm.Bot = false;
    var flags = BindingFlags.NonPublic | BindingFlags.Instance;
    var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
    typeof(ArenaApp).GetField("juiceGame", flags).SetValue(app, gm);
    foreach (var e in gm.Enemies.Values) e.Hp = 0f;
    gm.Props.Clear(); gm.Layout = LayoutId.Open;
    if (gm.Profile != null) foreach (EnemyType et in Enum.GetValues(typeof(EnemyType))) gm.Profile.TagSeen[et.ToString()] = 99;
    for (int i = 0; i < 3; i++) Step(host);
    gm.Bullets.Clear(); gm.Effects.Clear(); gm.Zones.Clear(); gm.Minions.Clear(); gm.Orbs.Clear();
    V2 home = new V2(560f, 470f), cursor = new V2(820f, 420f);
    Player ally = null;
    foreach (var q in gm.Players.Values) if (q != me) { if (ally == null) ally = q; else q.Pos = q.Disp = new V2(150f, 820f); }
    var aid = (AbilityId)Enum.Parse(typeof(AbilityId), id);
    bool foe = Game.AimSpecOf(aid).Shape == Game.AimShape.Foe;
    if (ally != null) ally.Pos = ally.Disp = foe ? new V2(380f, 700f) : cursor + new V2(-6f, 4f);
    V2[] at = { new V2(900f, 360f), new V2(930f, 470f), new V2(1040f, 420f), foe ? cursor + new V2(8f, 6f) : new V2(700f, 250f) };
    foreach (var p in at) {
      var e = (Enemy)spawn.Invoke(gm, new object[] { EnemyType.Grunt, p, 0f, 0, false });
      e.SpawnT = 0f; e.Hp = e.MaxHp = 9999f; e.Pos = e.Disp = p; e.FireT = 99f;
    }
    me.Slots[0].Id = aid; me.Slots[0].Charges = 1; me.Slots[0].Timer = 0f;
    if (Environment.GetEnvironmentVariable("AIMMASTERED") == "1") me.MasteryXp[aid] = 1e6f;
    me.Pos = me.Disp = home; me.AimAt = cursor; me.Aim = (cursor - home).Angle;
    gm.AimPickSlot = 0;
  }
}
