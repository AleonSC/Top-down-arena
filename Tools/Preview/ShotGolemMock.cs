using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// GOLEMMOCK=<id>[,<every>] (GPU=1 VIEW=3d; golemmock.sh runs it): the Blood Golem's two reworks acted out by their own Blender models (Tools/Blender/golem_mock.py) in the real arena, Docs/BloodGolemRework.md.
// Ids: giant brute. A mockup: no rules are played. golemmock.sh compiles copies of a few of the game's files that ask GqBody, GqFx, GqFloor and GqSolids first, so the game has nothing of it.
static partial class Shot {
  static bool GolemMockClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("GOLEMMOCK"); if (env == null) return false; var inv = System.Globalization.CultureInfo.InvariantCulture;
    var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1, n = 0; NetPeer.PeerTimeout = 1e9; const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; Func<string, string, float> F = (k, no) => float.Parse(Environment.GetEnvironmentVariable(k) ?? no, inv);
    var g = host.Game; g.Bot = false; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    V2 home = new V2(560f, 470f); foreach (var p in g.Players.Values) { p.Stats = new Stats(); p.AegisT = 0f; foreach (var sl in p.Slots) sl.Id = AbilityId.None; if (p != me) p.Pos = p.Disp = new V2(150f, 820f); }
    me.Kit = Kit.Hemomancer; me.Role = Role.Tank; me.Def = Defs.Get(Role.Tank); me.Weapon = Defs.WeaponOf(WeaponId.BloodBlast); me.MaxHp = me.Hp = me.Def.Hp; me.Pos = me.Disp = home; me.Aim = 0f; me.Slots[Upgrades.UltSlot].Id = AbilityId.BloodGolem;
    var m = ArenaApp.GqStage(q[0]); m.Done(); ArenaApp.LkNow = m; ArenaApp.LkHome = home; ArenaApp.gqId = q[0]; var foes = new List<Enemy>();
    foreach (var f in m.Foes) { V2 at = ArenaApp.GqXY(f.At(0f)); var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { f.Type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; foes.Add(e); }
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); var rattle = typeof(ArenaApp).GetMethod("Rattle", f2); Input.mousePosition = new Vector3(-400f, 360f, 0f); var steps = new List<string>(); float was = -1f, from = F("GMFROM", "0"), to = F("GMTO", "99");
    for (int i = -30; i < Mathf.Min(m.RealLen, to) * 60f; i++) {
      const float dt = 1f / 60f; float real = Mathf.Max(0f, i * dt), t = m.Script(real); ArenaApp.LkT = t; ArenaApp.LkReal = real; g.State = MatchState.Fighting; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Bullets.Clear(); g.Effects.Clear(); g.Zones.Clear();
      foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id])) g.Enemies.Remove(id); foreach (var e in foes) { e.Pos = e.Disp = new V2(1500f, 820f); e.FireT = 99f; } me.GolT = 0f; me.GolAge = 0f; me.InvulnT = 9f; me.Hp = me.MaxHp;
      if (i > 0) { foreach (var v in m.Hits) if (m.Real(v.T) > was && m.Real(v.T) <= real && v.Shake > 0f) rattle.Invoke(app, new object[] { v.Shake, 0.24f }); was = real; }
      HostInput = () => new PlayerInput { AimAt = me.Pos + V2.FromAngle(ArenaApp.GqTurn) * 240f }; Step(host); g.Bullets.Clear(); g.Effects.Clear(); g.Orbs.Clear(); foreach (var o in others) o.Poll(); me.InvulnT = 0f; me.Flash = 0f; me.Pos = me.Disp = ArenaApp.GqXY(m.Base(t)); me.Aim = ArenaApp.GqTurn;
      bool up = ArenaApp.GqUp(t); me.GolT = up ? 5f : 0f; me.GolAge = up ? 5f : 0f; me.GolCoats = 12f; me.GolPunch = 0f;
      for (int k = 0; k < foes.Count; k++) { var e = foes[k]; var f = m.Foes[k]; var at = f.At(t); e.Pos = e.Disp = ArenaApp.GqXY(at); e.Hp = e.MaxHp; e.FireT = 99f; e.StunT = f.Stunned(t) ? 0.2f : 0f; e.Flash = 0f; e.Ang = e.Facing = MathX.Pi + ArenaApp.GqTurn; ArenaApp.LkLifts[e.Id] = at.z; e.AirFrom = 0f; e.AirMax = 0.6f; e.AirT = at.z > 3f ? 0.3f : 0f; foreach (float b in f.Struck) if (t >= b && real - m.Real(b) < 0.09f) e.Flash = 0.1f; }
      Time.time += dt; Time.unscaledTime += dt; Time.deltaTime = Time.unscaledDeltaTime = dt; Time.frameCount++; typeof(ArenaApp).GetMethod("ClearAirTrails", f2).Invoke(app, null);
      set("camZoom", F("GMZOOM", m.Zoom.ToString(inv))); set("camFocus", ArenaApp.GqXY(new Vector3(m.Look.X, F("GMLOOK", m.Look.Y.ToString(inv)), 0f))); set("tdLean", V2.Zero); set("aimLine", false);
      if (real >= from - 0.001f && i >= 0 && i % every == 0) { GpuRecord(name + "-" + n++.ToString("000"), true, frame); steps.Add(Environment.GetEnvironmentVariable("GMLABEL") == "1" ? t.ToString("0.00", inv) : m.Say(t)); } else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}

namespace Arena {
  public partial class ArenaApp {
    public static string gqId; static bool GqLive => gqId != null; static bool GqG => gqId == "giant"; static float GqU => GqG ? 2.5f : 2.35f;  // (px a unit of the model)
    public const float GqTurn = 0.4f;  // (the whole stage turned some to the camera)
    public static V2 GqXY(Vector3 v) => LkHome + V2.FromAngle(GqTurn) * v.x + V2.FromAngle(GqTurn).Orthogonal() * v.y;
    static Vector3 GqAt(Vector3 v) { V2 p = GqXY(v); return new Vector3(p.X, p.Y, Mathf.Max(0.5f, v.z)); }
    const float GqRise = 1.15f, GqH1 = 2.36f, GqH2 = 3.02f, GqH3 = 3.86f, GqThrow = 5.05f, GqLand = 5.5f, GqEnd = 6.75f; const float GqFar = 285f;
    public static bool GqUp(float t) => t >= GqRise && t < GqEnd + (GqG ? 0.16f : 0f);

    // ---- what its body does: KatanaMoves.cs's clip letters, in the model's units. h its right hand, l its left, n bent over, w turned to its right, s tipped over, u off the floor, R and L its feet; b the cleaver's way (round, up), E rolled about itself
    static readonly Dictionary<string, KtClip> gqClips = new Dictionary<string, KtClip> {
      ["giant"] = new KtClip("h 1.1 14 30 8,1.45 10 36 24,1.62 2 42 46,1.85 2 42 48,2.0 16 30 20,2.2 -20 37 44,2.28 -16 40 42,2.36 30 14 24,2.44 26 -22 20,2.62 14 -18 20,2.9 10 32 26,3.1 4 36 24,3.35 14 30 22,3.62 -4 14 74,3.72 -6 13 75,3.86 38 11 6,4.1 36 12 6,4.4 16 31 20,4.72 -20 32 44,4.94 -24 30 52,5.05 30 20 40,5.14 40 12 26,5.4 24 24 20,5.9 15 31 20,6.3 6 40 40,6.6 2 42 52,6.8 2 42 50"
        + "|l 1.1 14 -30 8,1.45 10 -36 24,1.62 2 -42 46,1.85 2 -42 48,2.0 16 -30 20,2.3 14 -32 22,2.44 2 -36 26,2.7 -16 -38 40,2.92 -18 -39 42,3.02 30 -14 26,3.1 28 20 22,3.24 20 18 20,3.35 14 -12 34,3.62 -4 -14 74,3.72 -6 -13 75,3.86 38 -11 6,4.1 36 -12 6,4.4 16 -31 20,4.72 22 -26 30,4.94 24 -24 32,5.05 2 -36 22,5.4 14 -32 20,5.9 15 -31 20,6.3 6 -40 40,6.6 2 -42 52,6.8 2 -42 50"
        + "|n 1.1 40,1.45 20,1.62 -16,1.85 -15,2.0 4,2.24 -6,2.36 16,2.5 12,2.8 0,2.94 -6,3.02 16,3.16 12,3.35 0,3.62 -20,3.72 -22,3.86 38,4.1 34,4.4 4,4.74 -8,4.94 -12,5.05 24,5.2 24,5.5 4,6.3 -6,6.6 -18"
        + "|w 2.0 0,2.22 44,2.28 44,2.36 -12,2.46 -44,2.6 -36,2.9 -46,3.02 12,3.12 44,3.24 34,3.5 0,4.5 0,4.74 40,4.94 46,5.05 -18,5.18 -34,5.6 0|s 2.0 0,2.24 8,2.38 -8,2.7 0,2.92 -8,3.04 8,3.3 0|u 1.1 -66,1.4 -18,1.6 4,1.75 0,3.55 0,3.7 5,3.86 -4,4.3 0,6.5 0,6.62 6,6.75 2,6.9 -66"),
      ["brute"] = new KtClip("h 1.1 20 8 12,1.3 18 14 12,1.6 -2 34 42,1.85 -2 34 42,2.02 12 26 20,2.2 -16 27 32,2.28 -14 29 31,2.36 24 14 24,2.43 24 -14 22,2.6 14 -14 20,2.85 -2 22 20,3.05 -6 25 24,3.25 10 22 24,3.46 2 9 60,3.74 0 7 62,3.86 24 3 24,4.15 24 3 20,4.45 12 24 20,4.72 -16 20 48,4.92 -18 18 52,5.05 26 8 40,5.16 28 0 26,5.45 12 24 22,5.9 13 25 21,6.3 6 30 30,6.6 -2 34 44,6.8 -2 34 44"
        + "|l 1.1 20 -8 12,1.3 18 -14 12,1.6 -2 -34 42,1.85 -2 -34 42,2.02 13 -24 18,2.28 16 -20 26,2.45 -4 -26 22,2.8 -14 -23 8,2.9 -12 -22 7,3.02 24 -10 36,3.12 20 -8 56,3.3 14 -12 48,3.46 6 -7 60,3.74 4 -5 62,3.86 23 -4 27,4.15 23 -4 23,4.45 13 -24 18,4.75 22 -18 30,5.05 -2 -26 20,5.45 13 -24 18,6.3 6 -30 30,6.6 -2 -34 44,6.8 -2 -34 44"
        + "|n 1.1 62,1.3 56,1.6 -14,1.85 -14,2.02 10,2.26 2,2.36 24,2.5 20,2.84 34,2.9 34,3.04 -4,3.14 -12,3.4 20,3.56 -18,3.74 -22,3.86 46,4.15 42,4.45 10,4.74 -8,4.94 -12,5.05 30,5.2 28,5.5 10,6.3 24,6.5 34,6.62 -18"
        + "|w 2.0 0,2.2 46,2.28 46,2.36 -8,2.45 -48,2.6 -38,2.86 -34,2.92 -34,3.04 26,3.16 34,3.4 0,4.5 0,4.74 40,4.94 44,5.05 -22,5.18 -34,5.6 0|s 2.0 0,2.24 6,2.4 -8,2.8 -10,3.06 10,3.4 0"
        + "|u 1.1 -9,1.3 -9,1.6 1,1.85 0,2.78 0,2.88 -5,3.06 3,3.25 0,3.4 -6,3.6 24,3.74 26,3.86 -5,4.15 -4,4.45 0,6.3 -2,6.5 -5,6.62 2"
        + "|b 1.1 -60 -20,1.6 30 50,1.85 30 50,2.02 20 -14,2.2 128 22,2.28 128 16,2.36 20 2,2.43 -72 -4,2.6 -80 -10,2.9 40 -30,3.25 24 10,3.46 10 120,3.74 8 128,3.86 0 -74,4.15 0 -74,4.45 20 -14,4.72 160 60,4.94 168 74,5.05 10 20,5.4 20 -10,5.9 20 -14,6.3 30 20,6.6 30 60|E 2.02 0,2.2 84,2.5 84,2.9 0"
        + "|R 1.1 2 9 0,1.6 -3 12 0,2.2 -8 12 0,2.32 2 12 4,2.4 11 11 0,2.9 9 12 0,3.02 -7 12 0,3.5 -5 10 0,3.7 -10 9 6,3.86 8 13 0,4.4 -4 11 0,4.74 -9 12 0,5.05 -8 12 3,5.2 -3 11 0|L 1.1 2 -9 0,1.6 -3 -12 0,2.3 5 -11 0,2.4 -7 -12 0,2.88 -9 -12 0,2.98 4 -11 5,3.06 12 -10 0,3.5 4 -10 0,3.7 -12 -9 4,3.86 -7 -13 0,4.4 3 -11 0,4.9 5 -11 0,5.05 13 -10 0,5.3 4 -11 0") };
    static float GqC(int k, float t) => gqClips[gqId].At(k, t, 0f);
    /// Its chest: turned about its waist.
    BmBone GqChest(float t) { float b = 0.5f * Mathf.Sin(LkReal * 2.6f); return BmBone.Root.Turn(V3(0f, 0f, GqG ? 12f : 17f), GqC(KtLean, t) * MathX.Pi / 180f, GqC(KtTwist, t) * MathX.Pi / 180f, GqC(KtSide, t) * MathX.Pi / 180f, V3(0f, 0f, (GqG ? Mathf.Max(0f, GqC(KtUp, t)) : GqC(KtUp, t)) + b)); }
    Vector3 GqHandM(int s, float t) { int k = s > 0 ? KtHand : KtLeft; return new Vector3(GqC(k, t), GqC(k + 1, t), GqC(k + 2, t) + (GqG ? 0f : GqC(KtUp, t))); }
    /// Which way the cleaver points, and the way its edge looks.
    static Vector3 GqWay(float t) { float a = GqC(KtBlade, t) * MathX.Pi / 180f, e = GqC(KtBlade + 1, t) * MathX.Pi / 180f; return new Vector3(Mathf.Cos(a) * Mathf.Cos(e), Mathf.Sin(a) * Mathf.Cos(e), Mathf.Sin(e)); }
    static Vector3 GqEdge(float t) { Vector3 w = GqWay(t), d = GqOn(GqWay(t + 0.02f) - GqWay(t - 0.02f), w), r = GqOn(new Vector3(0f, 0f, -1f), w).normalized; float q = Mathf.Clamp01(GqC(TmCut, t) / 84f); return Vector3.Lerp(r, d.sqrMagnitude > 1e-5f ? d.normalized : r, q).normalized; }
    Vector3 GqPx(Vector3 m, float t) { Vector3 b = LkNow.Base(t); return new Vector3(b.x + m.x * GqU, b.y + m.y * GqU, Mathf.Max(0.5f, m.z * GqU)); }

    static Vector3 GqOn(Vector3 v, Vector3 n) { n = n.normalized; return v - n * Vector3.Dot(v, n); }
    static int GqCoats(float t) => t < 4.52f ? 12 : t < 4.66f ? 11 : t < GqThrow ? 10 : 9;
    static readonly Vector3[] gqPlateAt = { new Vector3(0f, 21f, 41f), new Vector3(0f, -21f, 41f), new Vector3(-4f, 12f, 43.5f), new Vector3(-4f, -12f, 43.5f), new Vector3(-10f, 6.5f, 38f), new Vector3(-10f, -6.5f, 38f), new Vector3(-9f, 5.5f, 27f), new Vector3(-9f, -5.5f, 27f), new Vector3(11f, 8.5f, 39f), new Vector3(11f, -8.5f, 39f), new Vector3(5f, 12f, 27f), new Vector3(5f, -12f, 27f) },
        gqPlateUp = { new Vector3(0f, 0.7f, 0.8f), new Vector3(0f, -0.7f, 0.8f), new Vector3(-0.2f, 0.25f, 1f), new Vector3(-0.2f, -0.25f, 1f), new Vector3(-1f, 0.3f, 0.5f), new Vector3(-1f, -0.3f, 0.5f), new Vector3(-1f, 0.3f, 0f), new Vector3(-1f, -0.3f, 0f), new Vector3(0.9f, 0.4f, 0.5f), new Vector3(0.9f, -0.4f, 0.5f), new Vector3(0.45f, 1f, 0f), new Vector3(0.45f, -1f, 0f) };
    static readonly float[] gqPlateK = { 1.25f, 1.25f, 1.1f, 1.1f, 1f, 1f, 0.9f, 0.9f, 1.05f, 1.05f, 0.85f, 0.85f }; static readonly int[] gqFall = { 11, 8, 10 };
    static bool GqPlateOn(int i, int coats) { for (int k = 0; k < 12 - coats && k < gqFall.Length; k++) if (gqFall[k] == i) return false; return true; }

    /// The figure, in place of the game's.
    void GqBody(Player p, float alpha) {
      float t = LkT, born = Mathf.Clamp01((t - GqRise) / 0.5f), white = 0.45f * Mathf.Clamp01(1f - (t - GqRise) / 0.2f) + (GqG ? 0f : 0.75f * RoS(t, GqEnd - 0.34f, GqEnd)); foreach (float s in new[] { 4.52f, 4.66f }) white = Mathf.Max(white, 0.3f * (1f - RoL(t, s, s + 0.12f)) * (t >= s ? 1f : 0f)); int mode = pvMode; V2 at = p.Disp; float sunk = GqG ? Mathf.Min(0f, GqC(KtUp, t)) * GqU : 0f;
      if (!MsThingBegin(FormThings + 1, at, GqTurn, GqU, GolLit, 64f, (int)(LkReal * 60f), alpha, white, sunk)) { FormDone(at, mode); return; }
      if (BmAb(GqG ? "GolemGiant" : "GolemBrute")) { if (GqG) GqGiantBody(t); else GqBruteBody(t); } MsThingEnd(); FormDone(at, mode);
    }
    float GqBeat() => 1f + 0.2f * Mathf.Max(0f, Mathf.Sin(LkReal * 9f));
    void GqGiantBody(float t) {
      var body = GqChest(t); float lean = GqC(KtLean, t) * MathX.Pi / 180f, twist = GqC(KtTwist, t) * MathX.Pi / 180f, beat = GqBeat(), sway = 0.05f * Mathf.Sin(LkReal * 3.1f); var hips = BmBone.Root;
      BmHang("body", body); BmHang("head", body.Turn(V3(1f, 0f, 43f), -0.7f * lean, -0.55f * twist, sway), 0.5f);
      for (int s = -1; s <= 1; s += 2) {
        Vector3 from = body.At(V3(-0.5f, s * 21f, 35.5f)), hand = GqHandM(s, t); bool gone = s > 0 && t >= GqThrow; float back = gone ? VbSpring(RoL(t, GqLand - 0.05f, GqLand + 0.42f)) : 1f;
        if (gone && back < 0.99f) { Vector3 d = hand - from; hand = from + d * Mathf.Lerp(0.45f, 1f, back); }  // (the stump, and the arm pouring back out of it)
        if (!gone || back > 0.05f) { AbReach("upper", "fore", 17f, 17f, from, hand - (hand - from).normalized * 3f, V3(-0.7f, s, 0.1f), s > 0, 1.55f, out BmBone end); BmHang("fist", end, 0f, 1.12f * Mathf.Clamp(back, 0.05f, 1.2f)); float dr = Mathf.Repeat(LkReal * 0.9f + s * 0.3f, 1f); BmHang("drop", BmAt(V3(hand.x - 3f, hand.y, Mathf.Max(1f, hand.z - 11f - dr * 12f))), 0f, 1.2f - 0.9f * dr); }
      }
      bmHot = AbWhite.WithAlpha(0.6f * (beat - 1f) / 0.2f); BmHang("heart", new BmBone { O = body.At(V3(12.6f, 0f, 30.5f)), X = body.X, Y = body.Y, Z = body.Z }, 1f, beat); bmHot = default(Rgba);
    }
    void GqBruteBody(float t) {
      var body = GqChest(t); float lean = GqC(KtLean, t) * MathX.Pi / 180f, twist = GqC(KtTwist, t) * MathX.Pi / 180f, beat = GqBeat(), up = GqC(KtUp, t); int coats = GqCoats(t); bmHot = GqHotC.WithAlpha(0.85f * RoS(t, GqEnd - 0.5f, GqEnd));
      BmHang("body", body); BmHang("head", body.Turn(V3(4f, 0f, 39f), -0.75f * lean, -0.6f * twist, 0.03f * Mathf.Sin(LkReal * 1.7f)), 0.5f);
      for (int i = 0; i < 12; i++) if (GqPlateOn(i, coats)) { Vector3 o = body.At(gqPlateAt[i]), z = body.Way(gqPlateUp[i]).normalized; var f = BmBone.Along(o, GqOn(body.X + body.Z * 0.01f, z), z); BmHang("plate", f, 0.2f, gqPlateK[i]); }
      for (int s = -1; s <= 1; s += 2) {
        int fk = s > 0 ? KtFootR : KtFootL; Vector3 foot = V3(GqC(fk, t), GqC(fk + 1, t), GqC(fk + 2, t) + Mathf.Max(0f, up) * 0.95f), hip = V3(-1f, s * 7.5f, 17f + up); BmLimb("thigh", "shin", 11f, 11f, hip, foot + V3(0f, 0f, 4f), V3(1f, s * 0.35f, 0.1f), out _); BmHang("foot", BmBone.Root.Turn(Vector3.zero, up > 4f ? 0.6f : 0f, s * 0.25f, 0f, foot));
        Vector3 from = body.At(V3(0f, s * 18.5f, 35.5f)), hand = GqHandM(s, t); Vector3 got = AbReach("upper", "fore", 15f, 15f, from, hand, V3(-0.7f, s, 0.1f), s > 0, 1.35f, out BmBone end);
        if (s < 0) { BmHang("maul", end); continue; }
        float back = t < GqThrow ? RoOut(t, 1.5f, 1.85f) : VbSpring(RoL(t, GqLand + 0.1f, GqLand + 0.5f)); if (back < 0.04f) continue; Vector3 w = GqWay(t), e = GqEdge(t); BmHang("cleaver", BmBone.Along(got, w, -e), 0f, Mathf.Lerp(0.35f, 1f, back), 1f);
      }
      bmHot = AbWhite.WithAlpha(0.6f * (beat - 1f) / 0.2f); BmHang("heart", new BmBone { O = body.At(V3(11.4f, 0f, 31f)), X = body.X, Y = body.Y, Z = body.Z }, 1f, beat * (1f + 0.6f * RoS(t, GqEnd - 0.5f, GqEnd))); bmHot = default(Rgba);
    }
    static readonly Rgba GqHotC = new Rgba(1f, 0.75f, 0.66f);

    /// What it throws, and what comes off it: models of their own.
    void GqSolids() {
      if (!GqLive) return; float t = LkT; string model = GqG ? "GolemGiant" : "GolemBrute"; Vector3 a, b; GqFlight(out a, out b);
      if (t >= GqThrow && t < GqLand) {
        float u = RoL(t, GqThrow, GqLand); Vector3 q = GqFly(u), d = (GqFly(Mathf.Min(1f, u + 0.03f)) - GqFly(Mathf.Max(0f, u - 0.03f))).normalized;
        if (GqG) GqThing(20, q, model, () => { var f = BmBone.Along(Vector3.zero, d, Vector3.forward).Turn(Vector3.zero, 0f, 0f, u * 9f); BmHang("fist", f, 0f, 1.5f); BmHang("fore", BmBone.Along(f.At(V3(-15f, 0f, 0f)), f.X, f.Z), 0f, 1f); });
        else GqThing(20, q, model, () => { float g = -u * 15f; Vector3 x = new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0.1f).normalized; var f = BmBone.Along(x * -24f, x, Vector3.Cross(Vector3.forward, x) * -1f); BmHang("cleaver", f); });
      }
      if (!GqG && t >= GqLand && t < GqLand + 1.05f) { float k = 1f - RoS(t, GqLand + 0.8f, GqLand + 1.05f); GqThing(20, new Vector3(b.x, b.y, 44f * k + 2f), model, () => { Vector3 x = new Vector3(0.28f, 0.1f, -1f).normalized; BmHang("cleaver", BmBone.Along(x * -24f + new Vector3(0.3f * Mathf.Sin(t * 70f) * (1f - RoL(t, GqLand, GqLand + 0.3f)), 0f, 0f), x, new Vector3(-1f, 0f, -0.2f))); }); }
      if (!GqG) {
        for (int k = 0; k < 2; k++) { float s = k == 0 ? 4.52f : 4.66f, age = t - s; if (age >= 0f && age < 0.9f) GqFlung(40 + k, "plate", GqPx(gqPlateAt[gqFall[k]], t), new Vector3(60f + 30f * k, k == 0 ? -95f : 70f, 120f), age, 1f, k); }
        float q = t - GqEnd; if (q >= 0f && q < 1f) for (int i = 0; i < 30; i++) { float g = i * 2.399f, v = 120f + 190f * VbRand(i + 3); bool big = i % 3 == 0; GqFlung(60 + i, big ? "plate" : "shard", GqPx(new Vector3(8f * Mathf.Cos(g), 12f * Mathf.Sin(g), 14f + 30f * VbRand(i + 9)), GqEnd), new Vector3(Mathf.Cos(g) * v, Mathf.Sin(g) * v, 70f + 190f * VbRand(i + 21)), q, big ? 1f : 1.2f + 0.7f * VbRand(i), i); }
        float c = t - GqRise; if (c >= 0f && c < 0.8f) for (int i = 0; i < 16; i++) { float g = i * 2.399f + 1f, v = 110f + 130f * VbRand(i + 53); GqFlung(100 + i, "shard", new Vector3(14f * Mathf.Cos(g), 14f * Mathf.Sin(g), 16f + 40f * VbRand(i + 59)), new Vector3(Mathf.Cos(g) * v, Mathf.Sin(g) * v, 60f + 150f * VbRand(i + 61)), c, 1.1f + 0.7f * VbRand(i), i); }
        if (t > 0.3f && t < GqRise) { float k = RoS(t, 0.3f, 0.95f), sh = RoS(t, 0.9f, GqRise); GqThing(21, new Vector3(1.6f * sh * Mathf.Sin(t * 90f), 0f, 0.5f), model, () => { for (int i = 0; i < 26; i++) { float z = -0.92f + 1.84f * (i + 0.5f) / 26f, g = i * 2.399f + 0.5f * LkReal * (1f - k), r = Mathf.Sqrt(1f - z * z), on = RoS(k, 0.55f * (z + 1f) * 0.5f, 0.55f * (z + 1f) * 0.5f + 0.4f); if (on < 0.04f) continue; Vector3 n = new Vector3(r * Mathf.Cos(g), r * Mathf.Sin(g), z), o = new Vector3(n.x * 13.5f, n.y * 13.5f, 15.5f + n.z * 16f) + n * (9f * (1f - on)); BmHang("plate", BmBone.Along(o, GqOn(Vector3.forward, n), n), 0f, 0.95f * on); } }, sh * 0.6f); }
      }
    }
    void GqThing(int id, Vector3 px, string model, Action hang, float white = 0f) { Vector3 w = GqAt(px); int mode = pvMode; PvFloor(); if (MsThingBegin(FormThings + 200 + id, new V2(w.x, w.y), GqTurn, GqU, GolLit, 60f, (int)(LkReal * 60f), 1f, white, px.z)) { if (BmAb(model)) hang(); MsThingEnd(); } pvMode = mode; }
    void GqFlung(int id, string part, Vector3 from, Vector3 go, float age, float size, int seed) { const float G = 520f; float z = from.z + go.z * age - 0.5f * G * age * age, land = (go.z + Mathf.Sqrt(go.z * go.z + 2f * G * from.z)) / G, u = Mathf.Min(age, land); if (z < 3f) z = 3f; float sink = 1f - RoS(age, 0.68f, 0.95f); if (sink < 0.05f) return; Vector3 p = new Vector3(from.x + go.x * u, from.y + go.y * u, z); GqThing(id, p, "GolemBrute", () => BmHang(part, BmBone.Root.Turn(Vector3.zero, u * (9f + seed % 5), u * (5f + seed % 3), u * 7f), 0f, size * sink)); }

    // ---- where and when
    static void GqFlight(out Vector3 a, out Vector3 b) { a = new Vector3(96f, 30f, 92f); b = new Vector3(GqFar, -34f, 6f); }
    static Vector3 GqFly(float u) { Vector3 a, b; GqFlight(out a, out b); return Vector3.Lerp(a, b, u) + new Vector3(0f, 0f, (GqG ? 80f : 26f) * Mathf.Sin(MathX.Pi * u)); }
    public static LightMock GqStage(string id) {
      var m = new LightMock { Len = 7.9f, Zoom = 2.2f, Look = new V2(112f, 30f) }; bool g = id == "giant"; var at = new[] { new Vector3(118f, -66f, 0f), new Vector3(140f, 8f, 0f), new Vector3(104f, 74f, 0f), new Vector3(186f, -34f, 0f), new Vector3(176f, 62f, 0f), new Vector3(292f, -58f, 0f), new Vector3(300f, 4f, 0f), new Vector3(252f, -16f, 0f) };
      foreach (var v in at) m.Foes.Add(new LightMock.Foe { Stand = v }); Action<float, float, float> beat = (t, stop, shake) => m.Hits.Add(new LightMock.Hit { T = t, Stop = stop, Shake = shake }); Action<int, float, float, float, float> hit = (k, t, x, y, up) => m.Knock(m.Foes[k], t, new Vector3(x, y, 0f), up, 0.4f, 0.1f);
      beat(GqRise, 0.03f, 7f); beat(GqH1, 0.06f, 5f); beat(GqH2, 0.06f, 5f); beat(GqH3, 0.1f, 13f); beat(GqThrow, 0f, 3f); beat(GqLand, 0.07f, 8f); beat(4.52f, 0f, 2f); beat(4.66f, 0f, 2f); beat(GqEnd, 0.08f, 14f);
      m.Throw(GqRise, Vector3.zero, 150f, 26f, 8f, 0.4f, 0f);
      if (g) { hit(2, GqH1 - 0.02f, 8f, -22f, 10f); hit(1, GqH1 + 0.02f, 18f, -16f, 14f); hit(0, GqH1 + 0.06f, 10f, -14f, 10f); hit(0, GqH2 - 0.02f, 10f, 20f, 12f); hit(1, GqH2 + 0.02f, 10f, 18f, 12f); hit(2, GqH2 + 0.06f, 6f, 14f, 10f); for (int k = 0; k < 5; k++) m.Knock(m.Foes[k], GqH3 + 0.02f + 0.05f * k, new Vector3(88f - 8f * k, (k % 2 == 0 ? -10f : 12f), 0f), 40f, 0.62f, 0.7f); }
      else { hit(2, GqH1 - 0.03f, 10f, -20f, 8f); hit(1, GqH1 + 0.01f, 18f, -12f, 12f); hit(0, GqH1 + 0.05f, 10f, -12f, 8f); hit(0, GqH2 + 0.02f, 14f, 8f, 66f); hit(1, GqH2, 18f, 0f, 74f); hit(3, GqH2 + 0.08f, 16f, 2f, 54f); m.Throw(GqH3, new Vector3(64f, 4f, 0f), 150f, 52f, 46f, 0.6f, 0.7f); }
      m.Throw(GqLand, new Vector3(GqFar, -34f, 0f), 90f, 40f, 34f, 0.5f, 0.5f); m.Throw(GqEnd, new Vector3(20f, 0f, 0f), 240f, 46f, 30f, 0.55f, 0.6f);
      if (g) m.Base = t => new Vector3(20f * RoS(t, 2.05f, 2.4f) + 10f * RoS(t, 2.9f, 3.1f) - 30f * RoS(t, 5.5f, 6.4f), 0f, 0f); else m.Base = t => new Vector3(18f * RoS(t, 2.1f, 2.4f) + 14f * RoS(t, 2.9f, 3.05f) + 16f * RoS(t, 3.5f, 3.86f) - 48f * RoS(t, 5.5f, 6.4f), 0f, 0f);
      m.Say = t => t < GqRise ? "Gather" : t < 2.0f ? "It stands up" : t < 2.72f ? "Fire 1" : t < 3.3f ? "Fire 2" : t < 4.42f ? "Fire 3" : t < 4.7f ? "Hit: a coat falls" : t < 5.95f ? "Alt" : t < 6.3f ? "" : "Time's up"; return m;
    }

    void GqFrame(float t) { V2 c = GqXY(LkNow.Base(t)); vbIn = new VbFrame { O = c, F = V2.FromAngle(GqTurn), S = V2.FromAngle(GqTurn).Orthogonal() }; vbFar = 1f; vbT = t; }
    void GqStageFrame() { vbIn = new VbFrame { O = LkHome, F = V2.FromAngle(GqTurn), S = V2.FromAngle(GqTurn).Orthogonal() }; vbFar = 1f; vbT = LkT; }
    /// Under everyone: the pools.
    void GqFloor() {
      if (!GqLive) return; float t = LkT; GqStageFrame(); Vector3 a, b, c = LkNow.Base(t); GqFlight(out a, out b);
      if (GqG) { if (t < GqEnd + 0.1f) { VbPool(c, 84f + 3f * Mathf.Sin(t * 2f), 0.1f, GqEnd + 0.5f); } GqSwirl(c, 92f * RoOut(t, 0.1f, 1f), t, 1f - RoL(t, GqEnd, GqEnd + 0.2f)); for (int i = 0; i < 4; i++) VbPool(new Vector3(96f + 46f * i, 12f * Mathf.Sin(i * 2.1f), 0f), 46f - 5f * i, GqH3 + 0.05f + 0.07f * i, 5.9f + 0.1f * i); VbPool(Vector3.zero, 190f, GqEnd + 0.1f, 8.4f); }
      else { VbPool(c * 0f, 62f, 0.15f, 2.4f); VbPool(Vector3.zero, 96f, GqEnd, 8.4f); VbPool(new Vector3(104f, 4f, 0f), 60f, GqH3, 5.7f); }
      VbPool(b, 78f, GqLand, 7.6f);
    }
    /// The pool turning: bright lines wound in to it.
    void GqSwirl(Vector3 c, float R, float t, float al) { if (al <= 0f || R < 4f) return; V2 o = GqXY(c); for (int i = 0; i < 9; i++) { V2 was = o; for (int k = 0; k <= 9; k++) { float u = k / 9f, g = i * MathX.Tau / 9f + 2.2f * u - LkReal * 1.9f, r = R * (0.98f - 0.66f * u); V2 q = o + new V2(Mathf.Cos(g), Mathf.Sin(g)) * r; if (k > 0) Line(was, q, 0.8f + 3f * Mathf.Sin(MathX.Pi * u), (i % 3 == 0 ? VbHot : VbMid).WithAlpha(0.6f * al * Mathf.Sin(MathX.Pi * Mathf.Clamp01(u + 0.05f)))); was = q; } } }

    void GqFx(bool glow) {
      if (!GqLive) return; float t = LkT; GqStageFrame(); Vector3 a, b, c = LkNow.Base(t); GqFlight(out a, out b); V2 o = GqXY(c);
      // every drop in reach comes off them
      if (!glow) for (int k = 0; k < LkNow.Foes.Count; k++) { float s = 0.06f + 0.06f * k, e = s + 0.62f; if (t < s || t > e + 0.15f) continue; Vector3 f = GqAt(LkNow.Foes[k].At(t) + new Vector3(0f, 0f, 24f)); ImStream(f, GqAt(new Vector3(0f, 0f, GqG ? 6f : 20f + 4f * (k % 4))), t, k * 31 + 5, 6.5f, RoOut(t, s, s + 0.26f), 1f - RoL(t, e - 0.08f, e + 0.15f), 30f); }
      if (t < GqRise) VbDraw(new Vector3(0f, 0f, GqG ? 8f : 28f), 120f, RoL(t, 0.05f, GqRise), glow);
      if (GqG) GqGiantFx(t, c, o, b, glow); else GqBruteFx(t, c, o, b, glow); GqStageFrame();
      // shots it takes, each a coat gone
      for (int k = 0; k < 2; k++) { float s = k == 0 ? 4.52f : 4.66f; Vector3 to = new Vector3(c.x + 26f, k == 0 ? -24f : 20f, 78f - 14f * k), from = new Vector3(330f, k == 0 ? -150f : 130f, 30f); if (t > s - 0.5f && t < s) { Vector3 q = GqAt(Vector3.Lerp(to, from, (s - t) / 0.5f)), d = (to - from).normalized; EfBegin(Lk2(q), q.z); if (!glow) { EfStick(q - d * 18f, q, 0.4f, 6f, MmShotC.WithAlpha(0f), MmShotC.WithAlpha(0.7f)); RoDisc(q, 6f, new Rgba(1f, 0.95f, 0.95f), MmShotC.Mix(Rgba.White, 0.25f), MmShotC); } else EfPuff(Lk2(q), q.z, 14f, MmShotC.WithAlpha(0.45f)); EfEnd(); } if (t >= s) { VbFlash(to, 26f, s, glow); if (GqG && !glow) GqSpray(GqAt(to), k == 0 ? -0.7f : 0.7f, 1.3f, 120f, t - s, 16, 40 + k, 3.4f); } }
    }
    void GqSwing(int s, float a, float b, float near, float far, bool glow) { Func<float, Vector3> h = q => { Vector3 e = GqHandM(s, q), sh = new Vector3(0f, s * 20f, 34f); return GqPx(sh + (e - sh) * near, q); }, f = q => { Vector3 e = GqHandM(s, q), sh = new Vector3(0f, s * 20f, 34f); return GqPx(sh + (e - sh) * far, q); }; VbSheet(h, f, a, b, 0.24f, glow); }

    void GqGiantFx(float t, Vector3 c, V2 o, Vector3 b, bool glow) {
      // out of the pool
      VbCrown(Vector3.zero, 74f, 92f, GqRise - 0.03f, glow); VbCrown(Vector3.zero, 44f, 130f, GqRise + 0.03f, glow); VbFlash(new Vector3(0f, 0f, 20f), 80f, GqRise, glow); for (int i = 0; i < 9; i++) { float g = i * MathX.Tau / 9f; EfAir(); VbGeyser(new Vector3(Mathf.Cos(g) * 52f, Mathf.Sin(g) * 52f, 0f), new Vector3(Mathf.Cos(g) * 40f, Mathf.Sin(g) * 40f, 0f), 70f + 40f * VbRand(i), 9f, GqRise + 0.02f * (i % 4), 0.5f, glow); EfEnd(); }
      // the drops round its pool's rim: its coats
      if (t > GqRise && t < GqEnd) { int n = GqCoats(t); for (int i = 0; i < n; i++) { float g = -MathX.Pi / 2f + i * MathX.Tau / 12f + 0.35f * LkReal, bob = 9f + 3f * Mathf.Sin(LkReal * 3f + i); Vector3 q = GqAt(c + new Vector3(Mathf.Cos(g) * 92f, Mathf.Sin(g) * 92f, bob)); float k = RoOut(t, GqRise + 0.3f + 0.03f * i, GqRise + 0.6f + 0.03f * i); EfBegin(Lk2(q), q.z); if (glow) EfPuff(Lk2(q), q.z, 13f * k, VbGlowC.WithAlpha(0.35f)); else { EfBall(Lk2(q), q.z, 5.6f * k, VbMid, 12); EfStick(q + new Vector3(0f, 0f, 3f), q + new Vector3(0f, 0f, 12f * k), 6.4f * k, 0.3f, VbMid, VbMid); EfBall(Lk2(q) + new V2(-1.2f, -1f), q.z + 2.4f, 1.7f * k, VbPale, 8); } EfEnd(); } }
      // a hook and a backhand, each throwing what the fist drags with it
      GqSwing(1, GqH1 - 0.1f, GqH1 + 0.1f, 0.55f, 1.55f, glow); GqSwing(-1, GqH2 - 0.1f, GqH2 + 0.1f, 0.55f, 1.55f, glow);
      for (int h = 0; h < 2; h++) { float s = h == 0 ? GqH1 : GqH2, w = h == 0 ? -1f : 1f; for (int i = 0; i < 7; i++) { float g = w * (-0.85f + 0.28f * i), r = 128f; Vector3 q = c + new Vector3(Mathf.Cos(g) * r, Mathf.Sin(g) * r, 0f); EfAir(); VbGeyser(q, new Vector3(Mathf.Cos(g) * 30f, Mathf.Sin(g) * 30f + w * 26f, 0f), 46f + 26f * VbRand(i + h * 9), 8f, s - 0.05f + 0.022f * i, 0.42f, glow); EfEnd(); } VbFlash(c + new Vector3(96f, 0f, 34f), 44f, s, glow); if (!glow) GqSpray(GqAt(c + new Vector3(90f, 0f, 40f)), w * 0.8f, 1.1f, 230f, t - s, 22, 60 + h, 3.6f); }
      // both fists down, and the pool goes out as a wave
      if (t > 3.5f && t < GqH3) { GqSwing(1, GqH3 - 0.13f, GqH3, 0.5f, 1.2f, glow); GqSwing(-1, GqH3 - 0.13f, GqH3, 0.5f, 1.2f, glow); }
      Vector3 sl = new Vector3(126f, 0f, 0f); VbFlash(sl + new Vector3(0f, 0f, 10f), 90f, GqH3, glow); VbCrown(sl, 62f, 84f, GqH3, glow); if (!glow) { ImHit(GqAt(sl + new Vector3(0f, 0f, 14f)), 60f, t - GqH3, 7); GqSpray(GqAt(sl), 0f, 2.4f, 260f, t - GqH3, 30, 77, 4.2f); }
      float v = RoL(t, GqH3 + 0.02f, GqH3 + 0.78f); if (v > 0f && v < 1f) VbTide(new Vector3(sl.x + 20f + 176f * (1f - (1f - v) * (1f - v)), 0f, 0f), 98f * RoOut(v, 0f, 0.2f) * (1f - RoS(v, 0.62f, 1f)), 128f * RoOut(v, 0f, 0.3f), 0.25f + 0.9f * v, t, glow);
      VbCrown(new Vector3(sl.x + 200f, -50f, 0f), 30f, 40f, GqH3 + 0.56f, glow); VbCrown(new Vector3(sl.x + 206f, 44f, 0f), 30f, 40f, GqH3 + 0.6f, glow);
      // its own fist, thrown
      if (t > GqThrow && t < GqLand + 0.1f && !glow) SvTrail(q => GqAt(GqFly(RoL(q, GqThrow, GqLand))), t, GqThrow, 15f, 1f); if (!glow && t > GqThrow) GqSpray(GqAt(GqPx(GqHandM(1, GqThrow), GqThrow)), 0.2f, 1.6f, 150f, t - GqThrow, 18, 91, 3.6f);
      if (!glow) SvBurst(GqXY(b), 84f, t - GqLand, 15, 1.2f); VbCrown(b, 54f, 96f, GqLand, glow); VbFlash(b + new Vector3(0f, 0f, 14f), 70f, GqLand, glow);
      // it lets go of itself
      if (!glow) ImBlast(LkHome, 185f, t - GqEnd - 0.1f, 33, 92f, 1.1f); VbCrown(Vector3.zero, 96f, 130f, GqEnd + 0.06f, glow); VbCrown(Vector3.zero, 160f, 70f, GqEnd + 0.14f, glow); VbFlash(new Vector3(0f, 0f, 40f), 130f, GqEnd + 0.08f, glow);
    }

    void GqBruteFx(float t, Vector3 c, V2 o, Vector3 b, bool glow) {
      VbFlash(new Vector3(0f, 0f, 34f), 92f, GqRise, glow); VbCrown(Vector3.zero, 60f, 54f, GqRise, glow); if (!glow) GqWave(LkHome, t - GqRise, 150f, 30f);
      // the cleaver
      Func<float, float, Vector3> tip = (q, l) => GqPx(GqHandM(1, q) + GqWay(q) * l, q); foreach (var w in new[] { new Vector2(GqH1 - 0.11f, GqH1 + 0.11f), new Vector2(GqH3 - 0.13f, GqH3) }) VbSheet(q => tip(q, 10f), q => tip(q, 54f), w.x, w.y, 0.24f, glow);
      for (int i = 0; i < 3; i++) VbGash(c + new Vector3(104f + 16f * i, 88f - 10f * i, 30f + 12f * i), c + new Vector3(104f + 16f * i, -88f + 10f * i, 44f + 6f * i), 9f - 2f * i, GqH1 + 0.02f * i, GqH1 + 0.24f + 0.05f * i, glow); if (!glow) GqSpray(GqAt(c + new Vector3(104f, 0f, 38f)), -1.1f, 1.2f, 230f, t - GqH1, 22, 61, 3.6f);
      // the maul from under them, and thorns where it went through the floor
      GqSwing(-1, GqH2 - 0.1f, GqH2 + 0.12f, 0.6f, 1.45f, glow); VbFlash(c + new Vector3(84f, -10f, 50f), 56f, GqH2, glow);
      for (int i = 0; i < 6; i++) { float s = GqH2 - 0.04f + 0.035f * i, k = VbSpring(RoL(t, s, s + 0.09f)) * (1f - RoS(t, s + 0.34f, s + 0.56f)); if (t < s) continue; float y = (i % 2 == 0 ? -1f : 1f) * 12f - 8f; Vector3 f = new Vector3(c.x * 0f + 84f + 21f * i, y, 0f); EfAir(); VbThorn(f, f + new Vector3(16f, y * 0.5f, 46f + 9f * i), 8.5f + 0.7f * i, k, glow); EfEnd(); }
      // down with all of it: the floor answers in rings of thorns
      Vector3 sl = new Vector3(c.x + 58f, 4f, 0f); if (t >= GqH3) { sl = new Vector3(106f, 4f, 0f); VbFlash(sl + new Vector3(0f, 0f, 12f), 100f, GqH3, glow); VbCrown(sl, 46f, 60f, GqH3, glow); if (!glow) { GqWave(GqXY(sl), t - GqH3, 150f, 34f); GqSpray(GqAt(sl), 0f, MathX.Pi, 260f, t - GqH3, 30, 79, 4f); } }
      for (int ring = 0; ring < 3; ring++) { int n = 7 + 4 * ring; float r = 42f + 36f * ring; for (int i = 0; i < n; i++) { float g = (i + 0.5f * (ring & 1)) * MathX.Tau / n + 0.2f * VbRand(i + ring * 20), s = GqH3 + 0.02f + 0.06f * ring + 0.03f * VbRand(i + 7), k = VbSpring(RoL(t, s, s + 0.1f)) * (1f - RoS(t, s + 0.5f, s + 0.78f)); if (t < s || k < 0.03f) continue; Vector3 d = new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0f), f = sl + d * (r * (0.9f + 0.2f * VbRand(i + 31))); float h = (40f + 16f * ring) * (0.8f + 0.4f * VbRand(i + 41)); EfAir(); VbThorn(f, f + d * (h * 0.5f) + new Vector3(0f, 0f, h), 7f + 1.4f * ring, k, glow); EfEnd(); } }
      // the cleaver, thrown
      if (t > GqThrow && t < GqLand + 0.12f) { Func<float, int, float, Vector3> e = (q, s, l) => { float u = RoL(q, GqThrow, GqLand), g = -u * 15f; return GqFly(u) + new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0f) * (s * l); }; VbSheet(q => e(q, 1, 20f), q => e(q, 1, 66f), GqThrow, GqLand, 0.15f, glow); VbSheet(q => e(q, -1, 20f), q => e(q, -1, 58f), GqThrow, GqLand, 0.15f, glow); }
      VbFlash(b + new Vector3(0f, 0f, 14f), 74f, GqLand, glow); VbCrown(b, 46f, 64f, GqLand, glow); if (!glow) { GqWave(GqXY(b), t - GqLand, 92f, 26f); GqSpray(GqAt(b), 0f, MathX.Pi, 200f, t - GqLand, 24, 95, 3.6f); }
      for (int i = 0; i < 9; i++) { float g = i * MathX.Tau / 9f + 0.3f, s = GqLand + 0.03f + 0.02f * (i % 3), k = VbSpring(RoL(t, s, s + 0.1f)) * (1f - RoS(t, GqLand + 0.78f, GqLand + 1.05f)); if (t < s || k < 0.03f) continue; Vector3 d = new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0f), f = b + d * (40f + 18f * (i % 2)); f.z = 0f; float h = 36f + 20f * (i % 2); EfAir(); VbThorn(f, f + d * (h * 0.55f) + new Vector3(0f, 0f, h), 7.5f, k, glow); EfEnd(); }
      // light through the cracks, and it bursts
      if (t > GqEnd - 0.5f && t < GqEnd) { float k = RoS(t, GqEnd - 0.5f, GqEnd); Vector3 h = GqAt(c + new Vector3(10f, 0f, 62f)); EfBegin(Lk2(h), h.z); for (int i = 0; i < 14; i++) { float g = i * 2.4f + 0.6f * LkReal, l = (60f + 90f * VbRand(i)) * k; Vector3 d = RoFace(g); EfStick(h + d * 18f, h + d * l, 7f * k, 0.4f, (glow ? VbGlowC : VbPale).WithAlpha(0.7f * k), VbHot.WithAlpha(0f)); } if (glow) EfPuff(Lk2(h), h.z, 90f * k, VbGlowC.WithAlpha(0.6f * k)); EfEnd(); }
      VbFlash(new Vector3(0f, 0f, 44f), 150f, GqEnd, glow); VbCrown(Vector3.zero, 70f, 70f, GqEnd, glow); if (!glow) { GqWave(LkHome, t - GqEnd, 185f, 46f); GqSpray(GqAt(new Vector3(0f, 0f, 40f)), 0f, MathX.Pi, 300f, t - GqEnd, 40, 99, 4f); }
    }
    void GqSpray(Vector3 from, float way, float spread, float speed, float age, int n, int seed, float size) => SvSpray(from, way + GqTurn, spread, speed, age, n, seed, size);
    /// A wave of it standing round `c`, rolling out to `r`.
    void GqWave(V2 c, float a, float r, float tall) { const float life = 0.42f; if (a < 0f || a >= life) return; float u = a / life, f = 1f - u, q = 8f + (r - 8f) * KnUp(u); EfBegin(c, 6f); EfWave(c, q, tall * f + 3f, VbMid.WithAlpha(0.85f * f), 52); EfWave(c, q * 0.97f, tall * 0.45f * f + 2f, VbPale.WithAlpha(f), 52); EfEnd(); }
  }
}
