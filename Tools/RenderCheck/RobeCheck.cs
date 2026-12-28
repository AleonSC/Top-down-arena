using System; using System.Linq; using System.Reflection; using System.Collections.Generic; using Arena; using UnityEngine;
// Whether the robed players' legs stay in their robes in the 3D view (RobeLegs.cs): every robed class and role runs, strafes, backs off, turns and dodges,
// and each corner of its shins and shoes is looked for outside the cloth. Part of juice.sh; `juice.sh robes` runs it alone, a line a figure.
static class RobeCheck {
  const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;
  static readonly string[] Moves = { "standing", "running", "strafing", "backing off", "slantwise", "stopping", "turning", "circling", "dashing" };

  /// The worst figure's share of leg corners outside its robe (over all it does), and the furthest one is out (or over the hem, if that's less), in units (it stands 50 tall).
  public static void Run(bool all, out float share, out float far, out string who) {
    share = far = 0f; who = "";
    foreach (Kit kit in Enum.GetValues(typeof(Kit))) foreach (Role role in new[] { Role.Tank, Role.Healer, Role.Dps }) {
      var app = new ArenaApp(); var s = new Session { StartWave = 1 }; s.HostOffline(role, kit, 0, 0); var g = s.Game; g.HostStart(); var p = g.Players.Values.First();
      Action<string, object> set = (f, v) => typeof(ArenaApp).GetField(f, F).SetValue(app, v); Func<string, object> get = f => typeof(ArenaApp).GetField(f, F).GetValue(app);
      set("session", s); set("game", g); set("viewLoaded", true); set("viewWant", ViewMode.ThreeD); set("viewNow", ViewMode.ThreeD);
      var model = BmModel.Get("Hero" + kit); int r = (int)role; if (!model.Has("skirt" + r)) continue;
      var out_ = One(app, set, get, p, model, r);
      float worst = 0f, most = 0f; int bad = 0, n = 0; var line = new List<string>();
      for (int m = 0; m < Moves.Length; m++) { bad += out_[m].Bad; n += out_[m].All; most = Math.Max(most, out_[m].Far); if (out_[m].Bad > 0) line.Add(Moves[m] + " " + (100f * out_[m].Bad / out_[m].All).ToString("0.0") + "% to " + out_[m].Far.ToString("0.0")); }
      worst = (float)bad / n;
      if (all) Console.WriteLine("  {0,-13} {1,-7} {2,5:0.0}% of its legs' corners out, to {3:0.0} units{4}", kit, role, 100f * worst, most, line.Count > 0 ? "  (" + string.Join(", ", line) + ")" : "");
      if (worst > share) { share = worst; who = kit + " " + role; }
      far = Math.Max(far, most);
    }
  }

  struct Tally { public int Bad, All; public float Far; }

  static Tally[] One(ArenaApp app, Action<string, object> set, Func<string, object> get, Player p, BmModel model, int role) {
    var t = typeof(ArenaApp); MethodInfo walk = t.GetMethod("TickWalks", F), begin = t.GetMethod("MsBegin", F), hero = t.GetMethod("BmHero", F);
    float unit = (float)t.GetMethod("HeroUnit", F).Invoke(null, new object[] { p }), dt = 1f / 60f; var tally = new Tally[Moves.Length];
    t.GetField("BossLevel", F).SetValue(null, 1);
    p.Disp = p.Pos = new V2(700f, 450f); p.Aim = 0f; Time.deltaTime = dt; Time.time = 0f; float speed = p.Def.Speed;
    for (int i = 0; i < 9 * 48; i++) {
      int m = i / 48; float k = (i % 48) / 48f; V2 way = V2.Zero; float go = speed;
      if (m == 1) way = V2.FromAngle(p.Aim); else if (m == 2) way = V2.FromAngle(p.Aim + 1.571f); else if (m == 3) way = V2.FromAngle(p.Aim + 3.1416f); else if (m == 4) way = V2.FromAngle(p.Aim - 0.8f);
      else if (m == 6) p.Aim = 4.4f * k; else if (m == 7) { p.Aim += 0.045f; way = V2.FromAngle(p.Aim); } else if (m == 8) { way = V2.FromAngle(p.Aim); go = 800f; }
      p.Disp += way * (go * dt); p.Pos = p.Disp; Time.time += dt; Time.frameCount++;
      walk.Invoke(app, null);
      if (i % 3 != 0) continue;
      begin.Invoke(app, new object[] { p.Disp, p.Aim, unit, Rgba.White, 50f }); set("bmVn", 0); set("bmTn", 0);
      hero.Invoke(app, new object[] { p, role, new Vector3(16f, 9f, 25f), new Vector3(12f, -8f, 24f), true, true, Time.time });
      Look(get, p, model, role, unit, ref tally[m]);
    }
    t.GetField("BossLevel", F).SetValue(null, -1); return tally;
  }

  static void Look(Func<string, object> get, Player p, BmModel model, int role, float unit, ref Tally tally) {
    var v = (Vector3[])get("bmV"); V2 ahead = V2.FromAngle(p.Aim), side = new V2(-ahead.Y, ahead.X); int at = 0;
    Func<string, Vector3[]> next = name => { var part = model.Part(name, 1); var a = new Vector3[part.V.Length]; for (int i = 0; i < a.Length; i++) { var q = v[at + i]; var d = new V2(q.x, q.y) - p.Disp; a[i] = new Vector3(d.Dot(ahead) / unit, d.Dot(side) / unit, q.z / unit); } at += a.Length; return a; };
    var legs = new List<Vector3>(); for (int s = 0; s < 2; s++) { legs.AddRange(next("shin")); legs.AddRange(next("foot")); }  // (in the order BmHero draws them)
    next("body"); foreach (var n in new[] { "gear", "trim" }) if (model.Has(n + role)) next(n + role);
    var robe = next("skirt" + role); var tri = model.Part("skirt" + role, 1).T;
    Vector3 mid = Vector3.zero; foreach (var q in robe) mid += q; mid /= robe.Length;
    // out from the robe's middle, level: a corner in it has cloth ahead of it; one with none, and none under it, is through it (with some under it: a shoe below the hem)
    const int Bins = 48; var bins = new List<int>[Bins];
    for (int b = 0; b < Bins; b++) bins[b] = new List<int>();
    Func<Vector3, float> turn = q => { float a = Mathf.Atan2(q.y - mid.y, q.x - mid.x) / 6.28319f; return (a < 0f ? a + 1f : a) * Bins; };
    for (int i = 0; i < tri.Length; i += 3) {
      float a = turn(robe[tri[i]]), b = turn(robe[tri[i + 1]]), c = turn(robe[tri[i + 2]]); b += Mathf.Round((a - b) / Bins) * Bins; c += Mathf.Round((a - c) / Bins) * Bins;
      for (int k = Mathf.FloorToInt(Math.Min(a, Math.Min(b, c))); k <= Mathf.FloorToInt(Math.Max(a, Math.Max(b, c))); k++) bins[(k % Bins + Bins) % Bins].Add(i);
    }
    foreach (var q in legs) {
      tally.All++;
      Vector3 d = new Vector3(q.x - mid.x, q.y - mid.y, 0f); float r = d.magnitude; if (r < 1f) continue;
      d /= r; bool cloth = false; float near = 0f, hem = 99f;
      foreach (int i in bins[Mathf.FloorToInt(turn(q)) % Bins]) {
        // the triangle cut by the upright plane through the middle and the corner: how far out it is at the corner's height, and its lowest there
        for (int e = 0; e < 3; e++) {
          Vector3 a = robe[tri[i + e]], b = robe[tri[i + (e + 1) % 3]]; float sa = (a.x - mid.x) * d.y - (a.y - mid.y) * d.x, sb = (b.x - mid.x) * d.y - (b.y - mid.y) * d.x;
          if (sa > 0f != sb > 0f) { var c = Vector3.Lerp(a, b, sa / (sa - sb)); if ((c.x - mid.x) * d.x + (c.y - mid.y) * d.y > 0f) hem = Math.Min(hem, c.z); }
        }
        float hit = Hit(q - d * r, d, robe[tri[i]], robe[tri[i + 1]], robe[tri[i + 2]]);
        if (hit > r) cloth = true; else near = Math.Max(near, hit);
      }
      if (cloth || q.z < hem + 0.2f || near <= 0f) continue;
      if (r - near < 0.15f) continue;
      tally.Bad++; tally.Far = Math.Max(tally.Far, Math.Min(r - near, q.z - hem));
    }
  }

  /// How far along `d` from `o` that triangle is; below 0: missed.
  static float Hit(Vector3 o, Vector3 d, Vector3 a, Vector3 b, Vector3 c) {
    Vector3 e = b - a, f = c - a, h = Vector3.Cross(d, f); float det = Vector3.Dot(e, h); if (Math.Abs(det) < 1e-7f) return -1f;
    Vector3 s = o - a; float u = Vector3.Dot(s, h) / det; if (u < 0f || u > 1f) return -1f;
    Vector3 q = Vector3.Cross(s, e); float w = Vector3.Dot(d, q) / det; return w < 0f || u + w > 1f ? -1f : Vector3.Dot(f, q) / det;
  }
}
