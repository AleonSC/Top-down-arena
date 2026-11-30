using System; using UnityEngine;
using Arena;

// PROPSHEET=1: every prop and pickup in a row in front of you (Game/Views/Models/PropModels.cs): a crate, a heavy crate (worn
// to a quarter), a barrel, a health barrel, a pot, a chest closed and one open; below them gold coins, vector pickups and orbs
// (green, blood, big). Use with VIEW=3d ZOOM=3 or FPV=0, e.g. PROPSHEET=1 VIEW=3d ZOOM=3 shot.sh x hud 3 1 1.
static partial class Shot {
  static void PropsScene() {
    if (Environment.GetEnvironmentVariable("PROPSHEET") == null) return;
    var gm = host.Game; gm.Bot = false;
    gm.Enemies.Clear(); gm.Props.Clear(); gm.Bullets.Clear(); gm.Effects.Clear(); gm.Zones.Clear(); gm.Minions.Clear();
    gm.Orbs.Clear(); gm.Coins.Clear();
    V2 home = new V2(800f, 640f);
    foreach (var q in gm.Players.Values) if (q != me) q.Pos = q.Disp = new V2(200f, 800f);
    me.Pos = me.Disp = home; me.Aim = -MathX.Pi / 2f;
    var kinds = new[] { PropKind.Crate, PropKind.HeavyCrate, PropKind.Barrel, PropKind.HealthBarrel, PropKind.Pot, PropKind.Chest, PropKind.Chest };
    for (int i = 0; i < kinds.Length; i++) {
      var p = new Prop { Id = 9100 + i, Kind = kinds[i], Pos = new V2(520f + i * 80f, 470f), Age = 5f };
      p.Hp = p.MaxHp = 4f;
      if (kinds[i] == PropKind.HeavyCrate) p.Hp = 1f;
      if (i == 6) p.Open = true;
      gm.Props[p.Id] = p;
    }
    int id = 9200;
    foreach (var v in new[] { 1, 5 }) { gm.Coins[id] = new Coin { Id = id, Value = v, Pos = new V2(600f + (id - 9200) * 50f, 560f) }; gm.Coins[id].Disp = gm.Coins[id].Pos; id++; }
    foreach (var v in new[] { 2, 12 }) { gm.Coins[id] = new Coin { Id = id, Value = v, Vec = true, Pos = new V2(600f + (id - 9200) * 50f, 560f) }; gm.Coins[id].Disp = gm.Coins[id].Pos; id++; }
    gm.Orbs[id] = new Orb { Id = id, Pos = new V2(820f, 560f), Life = 20f }; id++;
    gm.Orbs[id] = new Orb { Id = id, Pos = new V2(870f, 560f), Life = 20f, Blood = true }; id++;
    gm.Orbs[id] = new Orb { Id = id, Pos = new V2(920f, 560f), Life = 20f, Big = true }; id++;
    foreach (var o in gm.Orbs.Values) o.Disp = o.Pos;
  }
}
