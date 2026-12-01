using System;
using System.Collections.Generic;
using Arena;

// SWING=<s into the scene> (mockup, not in the game yet): the reworked Grapple, a swing. Hold Dodge: the hook flies
// (420 px range) and bites a pillar; while held the rope is a max length (you keep your speed sideways and lose only
// the part pulling away), it reels in slowly so you whip round faster, and holding a move key pumps the swing. Let go
// and you fly off with all of it, gliding to a stop. SWINGREL=<s>: when you let go (default: heading right, over the top). Uses PillarRing.
//   CAMAT=..,.. ZOOM=.. Tools/Preview/clip.sh swing hud 1 6 1 SWING=0:2.2:0.05
static partial class Shot {
  static void GrappleSwingScene() {
    string sw = Environment.GetEnvironmentVariable("SWING");
    if (sw == null) return;
    var ci = System.Globalization.CultureInfo.InvariantCulture;
    float at = float.Parse(sw, ci), rel = float.Parse(Environment.GetEnvironmentVariable("SWINGREL") ?? "-1", ci);
    var gm = host.Game; gm.Bot = false;
    foreach (var e in gm.Enemies.Values) e.Hp = 0f;
    gm.RoomsUp = false; gm.DevSetLayout(LayoutId.PillarRing); gm.LayoutAge = 99f;
    for (int i = 0; i < 3; i++) Step(host);
    gm.Bullets.Clear(); gm.Effects.Clear(); gm.Zones.Clear(); gm.Minions.Clear(); gm.Orbs.Clear(); gm.Props.Clear();
    foreach (var q in gm.Players.Values) if (q != me) q.Pos = q.Disp = new V2(-500f, -500f);
    // The ring's top-left pillar: the hook bites its top-left corner and you swing over the top of the ring.
    Solid pil = default(Solid); float best = 1e9f;
    foreach (var s in Layouts.Get(LayoutId.PillarRing).Solids)
      if (!s.Edge && s.Pos.DistanceTo(new V2(700f, 200f)) < best) { best = s.Pos.DistanceTo(new V2(700f, 200f)); pil = s; }
    V2 anchor = pil.Pos + new V2(-pil.HW, -pil.HH);
    // The run: you start 330 px down-left of the pillar, running up, and fire at 0.
    const float Range = 420f, HookSpeed = 1400f, Reel = 220f, MinRope = 105f, Pump = 750f, MaxSpeed = 1100f, Glide = 0.9f, Kick = 1.25f;
    V2 p = anchor + new V2(-250f, 150f), v = new V2(60f, -280f);
    float flight = p.DistanceTo(anchor) / HookSpeed, rope = -1f;
    V2 hookFrom = p;
    var trail = new List<V2>();
    const float Dt = 1f / 60f;
    int frames = (int)Math.Round(at * 60f);
    for (int f = 0; f <= frames; f++) {
      float t = f * Dt;
      trail.Add(p);
      if (f == frames) break;
      if (rel < 0f && rope > 0f && v.X > 0f && v.Y > 0.02f * v.Length) rel = t;  // auto: let go heading right, over the top
      bool held = rel < 0f || t < rel;
      if (held && t >= flight) {
        if (rope < 0f) rope = p.DistanceTo(anchor);             // bite: the rope's length is where you are now
        rope = Math.Max(MinRope, rope - Reel * Dt);              // reel in slowly
        V2 r = p - anchor; float d = r.Length; V2 n = r / d;
        V2 tan = new V2(-n.Y, n.X); if (tan.Dot(v) < 0f) tan = -tan;
        v += tan * Pump * Dt;                                     // a move key along the swing pumps it
        p += v * Dt;
        r = p - anchor; d = r.Length; n = r / d;
        if (d > rope) { p = anchor + n * rope; float out_ = v.Dot(n); if (out_ > 0f) v -= n * out_; }  // taut: lose only the pull away
      } else {
        if (!held && f == (int)Math.Round(rel * 60f)) v *= Kick;  // letting go: a small kick
        if (!held) v *= (float)Math.Exp(-Glide * Dt);              // glide to a stop
        p += v * Dt;
      }
      if (v.Length > MaxSpeed) v = v.Normalized() * MaxSpeed;
    }
    bool holding = rel < 0f || at < rel;
    me.Pos = me.Disp = p; me.Hp = me.MaxHp; me.Aim = (anchor - p).Angle;
    if (holding) me.InvulnT = 0.3f;
    // The rope: flying out, taut on the pillar while held, snapping back after.
    var ink = Game.GrappleInk;
    if (holding)
      gm.Effects.Add(new Effect { Kind = FxKind.GrappleHook, Pos = hookFrom, Pos2 = anchor, Color = ink, Radius = me.Id * 10 + Game.GrappleWall, T = at, Dur = 9f });
    else if (at < rel + Game.GrappleBack) {
      V2 from = anchor - (anchor - hookFrom).Normalized() * (Game.GrappleSpeed * flight);
      gm.Effects.Add(new Effect { Kind = FxKind.GrappleHook, Pos = hookFrom, Pos2 = anchor, Color = ink, Radius = me.Id * 10 + Game.GrappleMiss, T = flight + (at - rel), Dur = 9f });
    }
    // The path: a fading streak over the last 0.35 s, and a faint dotted line for the whole run.
    for (int i = 1; i < trail.Count; i++) {
      float age = (trail.Count - 1 - i) * Dt;
      if (age < 0.35f) gm.Effects.Add(new Effect { Kind = FxKind.LootStreak, Pos = trail[i - 1], Pos2 = trail[i], Color = ink, Radius = 5f, T = age, Dur = 0.4f });
      else if (i % 4 == 0) gm.Effects.Add(new Effect { Kind = FxKind.LootStreak, Pos = trail[i - 1], Pos2 = trail[i], Color = ink.WithAlpha(0.5f), Radius = 2f, T = 0.33f, Dur = 0.4f });
    }
    Console.Error.WriteLine("swing t={0:0.00} rel={8:0.00}: at ({1:0},{2:0}) speed {3:0} rope {4:0} pillar ({5:0},{6:0}) hw{7:0}", at, p.X, p.Y, v.Length, rope, pil.Pos.X, pil.Pos.Y, pil.HW, rel);
  }
}
