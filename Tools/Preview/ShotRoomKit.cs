using System;
using System.Collections.Generic;
using Arena;

// KITTOAST=<kits>: the "room kit gained" popups (Game/RoomKitToastLook.cs) for these kits, comma separated: shop or a
// PathId (FrozenLake, BurningGrounds, ...). KITAGE=<s>: seconds since gained (default 1.2). KITHELD=<n>: kits the team held
// before them (default 1). Use with mode hud.
static partial class Shot {
  static void RoomKitScene() {
    string ks = Environment.GetEnvironmentVariable("KITTOAST");
    if (ks == null) return;
    var ci = System.Globalization.CultureInfo.InvariantCulture;
    var gm = host.Game;
    int held = int.Parse(Environment.GetEnvironmentVariable("KITHELD") ?? "1");
    gm.RoomTokens.Clear();
    for (int i = 0; i < held; i++) gm.RoomTokens.Add(new RoomToken { Kind = RoomKind.Floor, Floor = PathId.SwarmFields });
    var add = new List<RoomToken>();
    foreach (var s in ks.Split(','))
      add.Add(s == "shop" ? new RoomToken { Kind = RoomKind.Shop } : new RoomToken { Kind = RoomKind.Floor, Floor = (PathId)Enum.Parse(typeof(PathId), s) });
    gm.RoomTokens.AddRange(add);
    app.PreviewKitToasts(add, float.Parse(Environment.GetEnvironmentVariable("KITAGE") ?? "1.2", ci));
  }
}
