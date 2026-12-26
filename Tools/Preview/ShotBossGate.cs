using System;
using Arena;

// GATE=<fill 0-1>: the boss gate (Core/BossGate.cs, Game/BossGateLook.cs) in the hub in the break after wave 10, the
// arena empty. GATEIN=<n>: that many players standing in it (default 1). GATEAGE=<s>: seconds since it opened (default 5).
// GATEGO=<0-1>: how far it has gone off since it took them. VIEW=top: from above. REDUCED=1: Reduced effects.
// GATELOOK=old|0|2|3|4: another look in its place (ShotGateMock.cs; all but old in the 3D view only). ShotGateClip.cs: a clip of it.
// GATEBOSS=<EnemyType>: a Quick Play whose boss after wave 10 is that one (the gate's tint). Use with mode hud and 3 players;
// GATEIN=0 ZOOM=2: the gate off screen, its arrow at the edge. HUD: the wave box's gate bar; WCMIN=1 for the top-left chip.
static partial class Shot {
  static void BossGateScene() {
    if (Environment.GetEnvironmentVariable("SKIPBOSS") != null) app.gateAgeOverride = 5f;  // (Shot.cs: the gate opened by itself; no sounds in a preview)
    string gs = Environment.GetEnvironmentVariable("GATE");
    if (gs == null) return;
    var ci = System.Globalization.CultureInfo.InvariantCulture;
    var gm = host.Game; gm.Bot = false;
    foreach (var e in gm.Enemies.Values) e.Hp = 0f;
    for (int i = 0; i < 3; i++) Step(host);
    gm.Enemies.Clear(); gm.Bullets.Clear(); gm.Effects.Clear(); gm.Zones.Clear(); gm.Props.Clear(); gm.Orbs.Clear(); gm.Minions.Clear();
    gm.Layout = LayoutId.Open; gm.State = MatchState.Intermission; gm.StateTimer = 20f;
    string gb = Environment.GetEnvironmentVariable("GATEBOSS"), look = Environment.GetEnvironmentVariable("GATELOOK");
    if (look != null) gb = gb ?? "Warden";
    if (gb != null) { var bt = (EnemyType)Enum.Parse(typeof(EnemyType), gb); gm.Quick = true; gm.QuickOrder = new[] { bt, EnemyType.Warden, bt, EnemyType.Warden }; gm.Wave = 10; ArenaApp.gateBoss = bt; }
    if (look != null && look != "1") { ArenaApp.gateMock = look == "old" ? -1 : int.Parse(look); ArenaApp.gateDraw = (a, c, open, fill, go, inside, alive, t) => a.GateMockDraw(c, open, fill, go, inside, alive, t); }
    V2 at = new V2(Game.Width / 2f, Game.Height / 2f);
    gm.GateUp = true; gm.GatePos = at; gm.GateFill = float.Parse(gs, ci);
    app.gateAgeOverride = float.Parse(Environment.GetEnvironmentVariable("GATEAGE") ?? "5", ci);
    if (Environment.GetEnvironmentVariable("REDUCED") != null) typeof(ArenaApp).GetField("fxReduced", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static).SetValue(app, true);
    app.gateGoOverride = float.Parse(Environment.GetEnvironmentVariable("GATEGO") ?? "0", ci);
    int inn = int.Parse(Environment.GetEnvironmentVariable("GATEIN") ?? "1");
    int k = 0;
    foreach (var p in gm.Players.Values) {
      p.Pos = p.Disp = k < inn ? at + new V2(-36f + 72f * k, 46f) : at + new V2(-420f + 280f * (k - inn), 330f);
      p.Aim = (at - p.Pos).Angle; k++;
      p.InvulnT = 0f;  // (or they blink)
    }
  }
}
