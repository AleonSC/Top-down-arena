using System;
using System.Collections.Generic;
using Arena;

// SWING=<s into the scene>: the Grapple card's swing played through the real game (Core/Grapple.cs, Game/GrappleLook.cs) on
// Pillar Ring: hook the top-left pillar's corner, hold the key and a move key along the swing, let go heading right over the
// top and glide. A fading streak shows the last 0.35 s and dots the whole path. SWINGREL=<s>: let go then instead (-1: as soon as you head right).
//   CAMAT=..,.. ZOOM=.. Tools/Preview/clip.sh swing hud 1 6 1 SWING=0:2.2:0.05
static partial class Shot {
  static void GrappleSwingScene() {
    string sw = Environment.GetEnvironmentVariable("SWING");
    if (sw == null || melee != null || Environment.GetEnvironmentVariable("SWINGW") != null) return;  // (with a weapon named it's that weapon's swing: ShotScenes.cs)
    var ci = System.Globalization.CultureInfo.InvariantCulture;
    float at = float.Parse(sw, ci), rel = float.Parse(Environment.GetEnvironmentVariable("SWINGREL") ?? "1.0", ci);
    var gm = host.Game; gm.Bot = false;
    foreach (var e in gm.Enemies.Values) e.Hp = 0f;
    gm.RoomsUp = false; gm.DevSetLayout(RetiredHub("Pillar Ring")); gm.LayoutAge = 99f;
    for (int i = 0; i < 3; i++) Step(host);
    gm.Bullets.Clear(); gm.Effects.Clear(); gm.Zones.Clear(); gm.Minions.Clear(); gm.Orbs.Clear(); gm.Props.Clear();
    foreach (var q in gm.Players.Values) { q.Offer = null; q.Offering = OfferKind.LevelUp; q.PendingCards = q.PendingPicks = 0; if (q != me) q.Pos = q.Disp = new V2(-500f, -500f); }
    gm.GrantUpgrade(me.Id, Array.FindIndex(Upgrades.All, u => u.Name == "Grapple"));
    // The ring's top-left pillar: the hook bites its top-left corner and you swing over the top of the ring.
    Solid pil = default(Solid); float best = 1e9f;
    foreach (var s in Layouts.Get(RetiredHub("Pillar Ring")).Solids)
      if (!s.Edge && s.Pos.DistanceTo(new V2(700f, 200f)) < best) { best = s.Pos.DistanceTo(new V2(700f, 200f)); pil = s; }
    V2 anchor = pil.Pos + new V2(-pil.HW, -pil.HH);
    // The run, through the real game (Core/Grapple.cs): you stand 250 px left of and 150 px below the corner, aim at it and hold
    // Dodge, holding a move key along the swing (up at first); you let go at 1 s, heading right over the top.
    V2 p = anchor + new V2(-250f, 150f);
    me.Pos = me.Disp = p; me.Hp = me.MaxHp;
    var trail = new List<V2>();
    const float Dt = 1f / 60f;
    int frames = (int)Math.Round(at * 60f);
    bool letGo = rel >= 0f;
    float letAt = rel;
    V2 vel = V2.Zero;
    for (int f = 0; f < frames; f++) {
      float t = f * Dt;
      trail.Add(me.Pos);
      if (!letGo && gm.SwingOn && vel.X > 0f && vel.Y > 0.02f * vel.Length) { letGo = true; letAt = t; }
      bool hold = !letGo || t < letAt;
      V2 move = vel.Length > 30f ? vel.Normalized() : new V2(0f, -1f);
      var input = new PlayerInput { AimAt = anchor + new V2(8f, 8f), Dodge = f == 0, DodgeHeld = hold, Move = hold ? move : V2.Zero };
      V2 was = me.Pos;
      me.Hp = me.MaxHp;
      foreach (var e in gm.Enemies.Values) e.Pos = new V2(-900f, -900f);
      gm.Bullets.Clear();
      host.Poll(); gm.FixedStep(Dt, input); gm.Update(Dt);
      vel = (me.Pos - was) / Dt;
    }
    trail.Add(me.Pos);
    me.Disp = me.Pos;
    rel = letAt;
    var ink = Game.GrappleInk;
    // The path: a fading streak over the last 0.35 s, and a faint dotted line for the whole run.
    for (int i = 1; i < trail.Count; i++) {
      float age = (trail.Count - 1 - i) * Dt;
      if (age < 0.35f) gm.Effects.Add(new Effect { Kind = FxKind.LootStreak, Pos = trail[i - 1], Pos2 = trail[i], Color = ink, Radius = 5f, T = age, Dur = 0.4f });
      else if (i % 4 == 0) gm.Effects.Add(new Effect { Kind = FxKind.LootStreak, Pos = trail[i - 1], Pos2 = trail[i], Color = ink.WithAlpha(0.5f), Radius = 2f, T = 0.33f, Dur = 0.4f });
    }
    Console.Error.WriteLine("swing t={0:0.00} let go {1:0.00}: at ({2:0},{3:0}) speed {4:0}, swinging {5}, gliding {6}", at, rel, me.Pos.X, me.Pos.Y, vel.Length, gm.SwingOn, gm.Gliding);
  }
}
