using System.Linq;
using System;
using System.Collections.Generic;
using System.Reflection;
using Arena;

// Boss arenas (Docs/BossArenas.md, Core/BossArenas.cs):
// The Cell Editor's BOSS ARENAS tab: CEDTAB=4 [ARENAID=<0-10>] [ARENADEMO=1: grown on every side, a demo plan of every piece kind]
// [CORETOOL=<n>] shot.sh x celled.
// In game: BOSSARENA=<0-10> [ARENADEMO=1] shot.sh x hud: that arena up round you (its crates down), the camera following you in it;
// ARENAAT=x,y puts you there (default: the hub's middle), ZOOM=<z> to see more.
// ARENABOSS=<phase>: the arena's boss in that phase (ArenaBossScene: Warden 2 riot doors, Queen 1 honeycomb, Eclipse 2 Umbra).
static partial class Shot {
  const BindingFlags ArenaFlags = BindingFlags.NonPublic | BindingFlags.Instance;

  static int[] AP(params int[] v) => v;

  /// The demo arena: 400 px out on the left, 200 right, 200 up, 300 down; walls, pillars, crates, pits, traps, sleepers, loot, a chest.
  static BossArena DemoArena(int index) {
    var a = BossArenaEdits.CopyOf(BossArenas.All[index]);
    a.Left = 400; a.Right = 200; a.Top = 200; a.Bottom = 300;
    a.Pieces = new[] {
      AP(0, -600, -200, 400, 100), AP(0, -600, -100, 100, 300), AP(0, 3000, 2100, 400, 100), AP(0, 3300, 1800, 100, 300),
      AP(0, 1000, 300, 100, 400), AP(0, 2100, 1100, 100, 400),
      AP(1, 850, 1350, 50), AP(1, 2350, 450, 50), AP(1, -250, 450, 50),
      AP(2, 1250, 450), AP(2, 1350, 450), AP(2, 1250, 550), AP(3, 1950, 1350), AP(3, 2050, 1350),
      AP(7, -500, 800, 300, 200), AP(8, 3350, 650, 100),
      AP(9, 1, 1400, 1500, 200, 100, 0), AP(9, 1, 1600, 1500, 200, 100, 1), AP(9, 2, 200, 300, 200, 300, 0), AP(9, 3, 2800, 100, 2800, 500, 0, 1, 200),
      AP(9, 0, 3150, 1250, 0, 0, 0),
      AP(4, -550, 1650), AP(5, 3350, 2250), AP(6, 250, 2150, (int)ChestKind.Upgrade + 1),
    };
    if (Environment.GetEnvironmentVariable("ARENAFLOOR") == "1")  // moving floors (CORETOOL=13: FLOOR): a pit with a sliding platform and a crumbling floor, a retracting floor in the left pit
      a.Pieces = a.Pieces.Concat(new[] {
        AP(7, 1450, 200, 600, 450),
        AP(11, (int)FloorKind.Crumbling, 1850, 450, 150, 150, 0, 1000, 1000, 1, 0, 0, 0, 0),
        AP(11, (int)FloorKind.Retracting, -450, 850, 100, 100, 0, 900, 1100, 1, 0, 2, 50, 0),
        AP(11, (int)FloorKind.Platform, 1675, 220, 150, 150, 0, 900, 1100, 1, 0, 1, 200, 0),
      }).ToArray();
    return a;
  }

  static void BossArenaEditorScene() {
    var ai = Environment.GetEnvironmentVariable("ARENAID");
    int index = int.Parse(ai ?? "0");
    if (ai != null) typeof(ArenaApp).GetField("arenaIndex", ArenaFlags).SetValue(app, index);
    if (Environment.GetEnvironmentVariable("ARENADEMO") == "1") {
      var work = (BossArena[])typeof(ArenaApp).GetField("arenaWork", ArenaFlags).GetValue(app);
      work[index] = DemoArena(index);
      if (Environment.GetEnvironmentVariable("ARENAFLOOR") == "1") {
        typeof(ArenaApp).GetField("coreShiftSel", ArenaFlags).SetValue(app, work[index].Pieces.Length - 1);  // (the platform's panel)
        ArenaApp.ShiftEdClockPin = 1.5f;
      }
    }
    if (Environment.GetEnvironmentVariable("ARENASHIFT") == "1") {  // shifting walls in the arena, the last one's motion panel up (CORETOOL=12: SHIFT WALL)
      var work = (BossArena[])typeof(ArenaApp).GetField("arenaWork", ArenaFlags).GetValue(app);
      var a = work[index] ?? (work[index] = BossArenaEdits.CopyOf(BossArenas.All[index]));
      var list = new System.Collections.Generic.List<int[]>(a.Pieces) {
        new[] { CoreLayouts.Shifter, 700, 500, 300, 100, 0, 900, 1100, 1, 0, 0, 0, 90 },
        new[] { CoreLayouts.Shifter, 2300, 1300, 200, 200, 1, 1000, 1000, 1, 0, 0, 0, 0, (int)ShiftShape.Diamond, 300, 300 },
        new[] { CoreLayouts.Shifter, 2500, 300, 100, 400, 0, 800, 1200, 1, 0, 1, 300, 0 },
      };
      a.Pieces = list.ToArray();
      typeof(ArenaApp).GetField("coreShiftSel", ArenaFlags).SetValue(app, list.Count - 1);
      ArenaApp.ShiftEdClockPin = float.Parse(Environment.GetEnvironmentVariable("CEDSHIFTAT") ?? "1.5", System.Globalization.CultureInfo.InvariantCulture);  // (the editors' clock: the walls mid-move)
    }
  }

  static void BossArenaScene() {
    var ai = Environment.GetEnvironmentVariable("BOSSARENA");
    if (ai == null) return;
    int index = int.Parse(ai);
    var gm = host.Game;
    if (Environment.GetEnvironmentVariable("ARENADEMO") == "1")
      BossArenaEdits.Set(index, DemoArena(index));
    gm.BossArenaUp = true;
    typeof(Game).GetField("arenaIdx", ArenaFlags).SetValue(gm, index);
    gm.LayoutAge = 5f;
    gm.Props.Clear();
    typeof(Game).GetMethod("BossArenaProps", ArenaFlags).Invoke(gm, null);
    var at = Environment.GetEnvironmentVariable("ARENAAT");
    V2 spot = new V2(Game.Width / 2f, Game.Height / 2f + 200f);
    if (at != null) { var xy = at.Split(','); spot = new V2(float.Parse(xy[0]), float.Parse(xy[1])); }
    int k = 0;
    foreach (var p in gm.Players.Values) { p.Pos = p.Disp = spot + new V2(k * 60f, 0f); k++; }
    // The camera following you in it (CameraZoom.cs); ARENAZOOM=<z> (under 1 to see it whole), CAMAT=x,y to look elsewhere.
    var ci = System.Globalization.CultureInfo.InvariantCulture;
    float z = float.Parse(Environment.GetEnvironmentVariable("ARENAZOOM") ?? "1", ci);
    V2 focus = spot;
    var camAt = Environment.GetEnvironmentVariable("CAMAT");
    if (camAt != null && camAt.Contains(",")) { var cp = camAt.Split(','); focus = new V2(float.Parse(cp[0], ci), float.Parse(cp[1], ci)); }
    typeof(ArenaApp).GetField("camZoom", ArenaFlags).SetValue(app, z);
    typeof(ArenaApp).GetField("camFollow", ArenaFlags).SetValue(app, true);
    typeof(ArenaApp).GetField("camFocus", ArenaFlags).SetValue(app, focus);
    ArenaBossScene(gm, index);
  }

  /// ARENABOSS=<phase>: the arena's own boss in that phase (its number in the boss's stage list), for the looks that cover the arena's box:
  /// the Warden's riot (2: the doors open on its walls, rioters coming in), the Hive Queen's Honeycomb (1: the wax floor, cells marked),
  /// the Eclipse's Umbra (2: the dark and its sunspots).
  static void ArenaBossScene(Game gm, int index) {
    var ph = Environment.GetEnvironmentVariable("ARENABOSS");
    if (ph == null) return;
    var type = BossArenas.All[index].Boss;
    gm.Enemies.Clear(); gm.Bullets.Clear(); gm.Bot = false;
    var spawn = typeof(Game).GetMethod("SpawnEnemyAt", ArenaFlags);
    var boss = (Enemy)spawn.Invoke(gm, new object[] { type, new V2(Game.Width / 2f, 330f), 0f, 0, false });
    string name = type == EnemyType.HiveQueen ? "Queen" : type.ToString();
    var enter = typeof(Game).GetMethod("Enter" + name + "Stage", ArenaFlags);
    if (enter != null) {
      if (type == EnemyType.Warden) boss.Warden = new WardenState();
      if (type == EnemyType.HiveQueen) boss.Queen = new QueenState();
      if (type == EnemyType.Eclipse) boss.Eclipse = new EclipseState();
      enter.Invoke(gm, new object[] { boss, Enum.ToObject(enter.GetParameters()[1].ParameterType, int.Parse(ph)) });
    }
    if (type == EnemyType.Warden && boss.Warden.Stage >= WardenStage.Riot)
      typeof(Game).GetMethod("OpenRiotDoors", ArenaFlags).Invoke(gm, new object[] { boss.Warden, 6 });
    if (type == EnemyType.HiveQueen) {
      typeof(Game).GetMethod("MarkHiveCells", ArenaFlags).Invoke(gm, new object[] { boss.Queen });
      foreach (var c in boss.Queen.Cells) c.T = 0.6f;
    }
    foreach (var e in gm.Enemies.Values) { e.SpawnT = 0f; e.Disp = e.Pos; }
  }
}
