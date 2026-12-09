using System;
using Arena;

// DIGI=<0-4> [DIGIT=<s>] [DIGIAIM=<rad>] [DIGIKIT=<Kit>]: the digital character mockups (ShotDigitalMock.cs): the three players as Tank,
// Healer and DPS in a row round (800, 450), nothing else on the field; DIGIT fixes the models' clock (animation frames).
// Use with VIEW=3d ZOOM=4 shot.sh x hud 1 1 3. HOLO=1 (any scene): the Holo models setting on (Game/Views/Models/Holo3D.cs).
static partial class Shot {
  static void DigiScene() {
    if (Environment.GetEnvironmentVariable("HOLO") == "1") { set("holoLoaded", true); set("holoOn", true); }  // HOLO=1: Settings > Holo models on (Holo3D.cs)
    string v = Environment.GetEnvironmentVariable("DIGI");
    if (v == null) return;
    var inv = System.Globalization.CultureInfo.InvariantCulture;
    var gm = host.Game; gm.Bot = false;
    foreach (var e in gm.Enemies.Values) e.Hp = 0f;
    gm.Enemies.Clear(); gm.Bullets.Clear(); gm.Effects.Clear(); gm.Zones.Clear(); gm.Minions.Clear(); gm.Orbs.Clear(); gm.Props.Clear();
    float aim = float.Parse(Environment.GetEnvironmentVariable("DIGIAIM") ?? "0.35", inv);
    string ks = Environment.GetEnvironmentVariable("DIGIKIT");
    Kit kit = ks == null ? Kit.Soldier : (Kit)Enum.Parse(typeof(Kit), ks);
    int i = 0;
    Role[] roles = { Role.Tank, Role.Dps, Role.Healer };
    foreach (var q in gm.Players.Values) {
      Role rl = roles[i % 3];
      q.Kit = kit; q.Role = rl; q.Def = Defs.Get(rl); q.Weapon = Defs.Weapon(rl, Kit.Soldier, 0);  // (a Soldier gun: no other held-weapon look draws over the mockup)
      q.MaxHp = q.Def.Hp; q.Hp = q.MaxHp; q.BarrierT = 0f; q.AegisT = 0f; q.ShieldHp = 0f; q.InvulnT = 0f; q.Flash = 0f; q.UltT = 0f;
      q.Pos = q.Disp = new V2(800f + (i == 0 ? 0f : i == 1 ? 62f : -62f), 450f + (i == 0 ? 0f : -30f));
      q.Aim = aim; q.AimAt = q.Pos + V2.FromAngle(aim) * 600f;
      foreach (var sl in q.Slots) sl.Id = AbilityId.None;
      i++;
    }
    ArenaApp.digiMock = int.Parse(v);
    ArenaApp.digiDraw = ArenaApp.DigiMockDraw;  // (the mockups live here in Tools/Preview, not in the game)
    ArenaApp.digiTime = float.Parse(Environment.GetEnvironmentVariable("DIGIT") ?? "-1", inv);
  }
}
