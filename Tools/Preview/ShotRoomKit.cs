using System;
using System.Collections.Generic;
using Arena;

// KITTOAST=<kits>: the "room kit gained" popups (Game/RoomKitLook.cs) for these kits, comma separated: shop or a
// PathId (FrozenLake, BurningGrounds, ...). KITAGE=<s>: seconds since gained (default 1.2). KITHELD=<n>: kits the team held
// before them (default 1). Use with mode hud.
// KITSPENT=<room|auto>[,<s>]: that room (index into Expanded; auto: the first plain one) just took a kit that long ago (default
// 0.3): the flash (RoomKitLook.cs). KITSPENTKIT=shop|<PathId> (default FrozenLake). Use with EXPANDMAP=<n>, mode hud;
// BUILDOPEN-style screens show it on their maps too.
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
  static void KitSpentScene() {
    string ks = Environment.GetEnvironmentVariable("KITSPENT");
    if (ks == null) return;
    var ci = System.Globalization.CultureInfo.InvariantCulture;
    var gm = host.Game;
    var parts = ks.Split(',');
    string kk = Environment.GetEnvironmentVariable("KITSPENTKIT") ?? "FrozenLake";
    var t = kk == "shop" ? new RoomToken { Kind = RoomKind.Shop } : new RoomToken { Kind = RoomKind.Floor, Floor = (PathId)Enum.Parse(typeof(PathId), kk) };
    int room = -1; string why;
    if (parts[0] == "auto") { for (int i = 0; i < gm.Expanded.Count; i++) if (Expansion.CanRetype(gm.Expanded, i, t, out why) && Expansion.HeadOf(gm.Expanded, i) == i && (room < 0 || Expansion.IsGridCore(gm.Expanded[room]))) room = i; }
    else room = int.Parse(parts[0]);
    if (room < 0) { Console.Error.WriteLine("KITSPENT: no plain room"); return; }
    foreach (int i in Expansion.GroupOf(gm.Expanded, room)) gm.Expanded[i] = Expansion.Retype(gm.Expanded[i], t);
    typeof(Game).GetField("expWorld", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(gm, null);
    app.PreviewKitSpent(room, parts.Length > 1 ? float.Parse(parts[1], ci) : 0.3f);
    Console.Error.WriteLine("KITSPENT: room " + room + " mid " + (gm.Expanded[room].X + gm.Expanded[room].W / 2) + "," + (gm.Expanded[room].Y + gm.Expanded[room].H / 2));
  }
}
