using System;
using System.Collections.Generic;
using System.Reflection;
using Arena;

// CARDROOM=<named room card>[:<state>] (foundry, serverroom, bunker, infirmary, mint, academy, treasury, lootroom, minibossroom, relicroom, shrineroom;
// Core/RoomCards.cs, Game/BuffRoomLook.cs, Views/Models/RoomMachines.cs), with EXPANDMAP=0 GRIDCORE=1 (mode hud or arena): that room built on the
// lattice and everyone in it. State: <left>/<most> = its guards still to beat (default 9/15), on = running, on@<s> = turned on that long ago.
// ROOMSON=foundry,foundry,mint: more buff rooms, on, elsewhere on the map (the HUD's row, the stacks; also with EXPANDVOTE=0 GRID=1). CARDDX/CARDDY
// move you from the room's middle. NOGUARDS=1: no enemies standing in it.
static partial class Shot {
  static readonly BindingFlags BuffFlags = BindingFlags.NonPublic | BindingFlags.Instance;

  /// Builds `card`'s room at its nth spot (false: it isn't a named room).
  static bool BuffRoomScene(Game g, string spec) {
    var sp = spec.Split(':');
    PieceCard card;
    if (!Enum.TryParse(sp[0], true, out card) || !RoomCards.Is(card)) return false;
    string state = sp.Length > 1 ? sp[1] : "9/15";
    int at = PutRoom(g, card, int.Parse(Environment.GetEnvironmentVariable("CARDSPOT") ?? "0"));
    if (at < 0) { Console.Error.WriteLine("CARDROOM: no spot fits"); return true; }
    var r = g.Expanded[at];
    V2 mid = new V2(r.X + r.W / 2f, r.Y + r.H / 2f);
    g.RoomsUp = true;
    if (Expansion.Guarded(r)) {
      if (state.StartsWith("on")) {
        typeof(Game).GetMethod("TurnRoomOn", BuffFlags).Invoke(g, new object[] { at });
        float ago = state.IndexOf('@') > 0 ? float.Parse(state.Substring(3), System.Globalization.CultureInfo.InvariantCulture) : 30f;
        r = g.Expanded[at];
        g.BuffOnAt[Game.RoomKey(r)] = g.AnimT - ago;
        g.BuffOnLastAt = g.AnimT - ago;
      } else {
        var lm = Array.ConvertAll(state.Split('/'), int.Parse);
        r.Guards = (byte)lm[0]; g.Expanded[at] = r;
        ((Dictionary<long, int>)typeof(ArenaApp).GetField("roomGuardsMost", BuffFlags).GetValue(app))[Game.RoomKey(r)] = lm.Length > 1 ? lm[1] : lm[0];
        if (Environment.GetEnvironmentVariable("NOGUARDS") == null) {
          var spawn = typeof(Game).GetMethod("SpawnEnemyAt", BuffFlags);
          for (int k = 0; k < Math.Min(lm[0], 9); k++) {
            float a = k * 6.2832f / 9f + 0.4f;
            var ps = spawn.GetParameters(); var args = new object[ps.Length];
            for (int q = 0; q < ps.Length; q++) args[q] = q == 0 ? (object)(k % 3 == 0 ? EnemyType.Brute : EnemyType.Grunt) : q == 1 ? (object)(mid + new V2((float)Math.Cos(a) * 280f, (float)Math.Sin(a) * 250f)) : ps[q].HasDefaultValue ? ps[q].DefaultValue : ps[q].ParameterType.IsValueType ? Activator.CreateInstance(ps[q].ParameterType) : null;
            spawn.Invoke(g, args);
          }
        }
      }
    }
    PutRoomsOn(g);
    typeof(Game).GetField("expWorld", BuffFlags).SetValue(g, null);
    float dx = float.Parse(Environment.GetEnvironmentVariable("CARDDX") ?? "0"), dy = float.Parse(Environment.GetEnvironmentVariable("CARDDY") ?? "150");
    int n = 0;
    foreach (var pl in g.Players.Values) { pl.Pos = pl.Disp = mid + new V2(dx + 60f * n++, dy); }
    return true;
  }

  /// ROOMSON=...: buff rooms that are on, at the first spots they fit.
  static void PutRoomsOn(Game g) {
    var more = Environment.GetEnvironmentVariable("ROOMSON");
    if (more == null) return;
    float lastAt = g.BuffOnLastAt; var last = g.BuffOnLast;
    int k = 0;
    foreach (var one in more.Split(',')) {
      int i = PutRoom(g, (PieceCard)Enum.Parse(typeof(PieceCard), one, true), ++k * 3);
      if (i >= 0 && Expansion.Guarded(g.Expanded[i])) { typeof(Game).GetMethod("TurnRoomOn", BuffFlags).Invoke(g, new object[] { i }); g.BuffOnAt[Game.RoomKey(g.Expanded[i])] = -99f; }
    }
    g.BuffOnLastAt = lastAt < 0f ? -99f : lastAt; g.BuffOnLast = last;
  }

  static int PutRoom(Game g, PieceCard card, int nth) {
    var spots = Expansion.PlacementsForCard(g.Expanded, g.Nodes, card);
    if (spots.Count == 0) return -1;
    var made = spots[nth % spots.Count].Rooms; var d = RoomCards.Of(card);
    int at = g.Expanded.Count;
    foreach (var m in made) {
      var q = m; q.Owner = 1;
      if (d != null) q = (ExpansionRoom)typeof(Game).GetMethod("AsNamed", BuffFlags).Invoke(g, new object[] { q, d });
      else q.Kind = Expansion.CardRoomKind(card);
      g.Expanded.Add(q);
    }
    typeof(Game).GetField("expWorld", BuffFlags).SetValue(g, null);
    if (d != null && d.Kind == RoomKind.Node) typeof(Game).GetMethod("AddNodeOf", BuffFlags).Invoke(g, new object[] { g.Expanded[at], d.Node });
    return at;
  }
}
