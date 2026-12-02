using System;
using System.Linq;
using System.Reflection;
using Arena;

// MOVESWAP=shield|bubble|maelstrom|dodge|phase|grapple: the move swap cards (Core/MoveSwaps.cs, Game/MoveSwapsLook.cs) played through the real
// game. You stand at (600, 450) in a ring of grunt shots flying in from every side; `shield` and `bubble` hold the Parry
// (the plain shield, or the Bubble card's dome), `dodge` and `phase` press the Dodge at 0.1 s (a plain dodge, or the
// Phase Shift card's ghost); `maelstrom` holds the Parry with the Maelstrom card (shots bending in and circling; MSAT=1 for a full ring; MSLET=<s> lets go, flinging them); `grapple` hooks a grunt 240 px along your aim (the hook flies 0.1-0.27 s, the yank after). MSAT=<s> is when the picture is taken (default 0.45). Use with mode hud, 2 players; ZOOM=2.2 crops round you.
static partial class Shot {
  static void MoveSwapScene() {
    string kind = Environment.GetEnvironmentVariable("MOVESWAP");
    if (kind == null) return;
    var inv = System.Globalization.CultureInfo.InvariantCulture;
    var gm = host.Game; gm.Bot = false;
    var shoot = typeof(Game).GetMethod("SpawnBullet", BindingFlags.NonPublic | BindingFlags.Instance);
    foreach (var e in gm.Enemies.Values) e.Hp = 0f;
    gm.Props.Clear(); gm.Layout = LayoutId.Open;
    for (int i = 0; i < 3; i++) Step(host);
    gm.Bullets.Clear(); gm.Effects.Clear(); gm.Zones.Clear(); gm.Minions.Clear(); gm.Orbs.Clear();
    me.Kit = Kit.Soldier; me.Role = Role.Dps; me.Def = Defs.Get(Role.Dps); me.Weapon = Defs.Weapon(Role.Dps, Kit.Soldier, 0);
    me.MaxHp = me.Def.Hp; me.Taken.Clear(); me.AegisT = 0f; me.BarrierT = 0f; me.ShieldHp = 0f;  // (no shield left over from the starting class)
    foreach (var q in gm.Players.Values) { q.Offer = null; q.Offering = OfferKind.LevelUp; q.PendingCards = q.PendingPicks = 0; }
    if (kind == "bubble") gm.GrantUpgrade(me.Id, Array.FindIndex(Upgrades.All, u => u.Name == "Bubble"));
    if (kind == "maelstrom") gm.GrantUpgrade(me.Id, Array.FindIndex(Upgrades.All, u => u.Name == "Maelstrom"));
    if (kind == "grapple") gm.GrantUpgrade(me.Id, Array.FindIndex(Upgrades.All, u => u.Name == "Grapple"));
    if (kind == "phase") gm.GrantUpgrade(me.Id, Array.FindIndex(Upgrades.All, u => u.Name == "Phase Shift"));
    V2 home = new V2(600f, 450f), aim = home + new V2(200f, -60f);
    me.Pos = me.Disp = home; me.Hp = me.MaxHp; me.ParryDown = 10f;
    foreach (var q in gm.Players.Values) if (q != me) q.Pos = q.Disp = new V2(120f, 800f);
    float at = float.Parse(Environment.GetEnvironmentVariable("MSAT") ?? "0.45", inv);
    var rng = new Random(7);
    Enemy mark = null;
    if (kind == "grapple") {  // a grunt to hook, out along your aim
      var spawn = typeof(Game).GetMethod("SpawnEnemyAt", BindingFlags.NonPublic | BindingFlags.Instance);
      mark = (Enemy)spawn.Invoke(gm, new object[] { EnemyType.Grunt, home + (aim - home).Normalized() * 240f, 0f, 0, false });
      mark.SpawnT = 0f; mark.Hp = mark.MaxHp = 5000f; mark.Speed = 0f;
    }
    bool parry = kind == "shield" || kind == "bubble" || kind == "maelstrom";
    int frames = (int)Math.Round(at * 60f);
    float let = float.Parse(Environment.GetEnvironmentVariable("MSLET") ?? "99", inv);  // MSLET=<s>: let go of the Parry then
    for (int f = 0; f < frames; f++) {
      if (mark != null) mark.FireT = 99f;
      if (mark == null && f % 4 == 0)  // a shot from somewhere on a ring 170 px out, aimed at you
      {
        float a = (float)rng.NextDouble() * MathX.Tau;
        V2 from = home + V2.FromAngle(a) * 170f;
        shoot.Invoke(gm, new object[] { (byte)10, from, (home - from).Normalized() * 380f, 0f, 3f, 1f, 0, false, 0f });
      }
      me.Pos = home; me.Hp = me.MaxHp;
      host.Poll(); gm.FixedStep(1f / 60f, new PlayerInput { AimAt = aim, Parry = parry && f < let * 60f, Dodge = !parry && f == 6, DodgeHeld = false }); gm.Update(1f / 60f);
    }
    foreach (var q in gm.Players.Values) q.Disp = q.Pos;
    foreach (var e in gm.Enemies.Values) e.Disp = e.Pos;
    if (Environment.GetEnvironmentVariable("MSDEBUG") != null) foreach (var b in gm.Bullets.Values) Console.WriteLine("  shot {0} at {1:0} px, speed {2:0}", b.Kind, b.Pos.DistanceTo(me.Pos), b.Vel.Length);
    Console.WriteLine("move swap {0}: parry hp {1:0}, ghost {2:0.00} s, shots {3}, circling {4}, parry {5} {6}", kind, me.ParryHp, me.PhaseShiftT, gm.Bullets.Count, me.MaelstromN, me.ParryActive, me.Stats.Parry);
  }
}
