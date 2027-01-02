using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using System.Text; using Arena; using UnityEngine;
// MOCKUP (preview only): the Blood Totem's rework acted out (Docs/BloodTotemRework.md), on the Blood Blast mockup's stage (ShotBlastMock.cs: the body, the blood). totemmock.sh runs it.
// `idol`: a horned idol of bone that hooks them on chains of spine and hauls; `hands`: a giant hand of blood with a heart in its grip, and a hand for every leg. The idol's model: Tools/Blender/totem_looks.py; the hand's is the game's.
// `today` (TOTEMCLIP): the one in the game, cast by the game's rules among the same enemies; TOTEMENDS=1: four of them, so the 4th bursts the 1st, then the rest run out.
static partial class Shot {
  static bool TotemClip(string name, Action frame) {
    var models = (System.Collections.IDictionary)typeof(BmModel).GetField("loaded", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null); var made = typeof(BmModel);
    foreach (var k in new[] { "TotemIdol" }) if (File.Exists("totem/" + k + ".bytes")) models[k] = Activator.CreateInstance(made, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance, null, new object[] { File.ReadAllBytes("totem/" + k + ".bytes") }, null);
    var env = Environment.GetEnvironmentVariable("TOTEMCLIP"); if (env == null) return false;
    var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1, n = 0; const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    var g = host.Game; g.Bot = false; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    V2 home = new V2(560f, 520f); me.Kit = Kit.Hemomancer; me.Role = Role.Tank; me.Stats = new Stats(); me.Def = Defs.Get(Role.Tank); me.Weapon = Defs.WeaponOf(WeaponId.BloodBlast); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f; foreach (var sl in me.Slots) sl.Id = AbilityId.None; me.Slots[0].Id = AbilityId.BloodTotem;
    var foes = new List<Enemy>(); foreach (var p in BlastMocks.TotemFoes) { var at = home + new V2(p.x, p.y); var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { p.z > 0f ? EnemyType.Brute : EnemyType.Guard, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; foes.Add(e); }
    var far = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Brute, new V2(1500f, 80f), 0f, 0, false }); far.Hp = far.MaxHp = 1e6f;
    var cast = typeof(Game).GetMethod("HostAbility", inst, null, new[] { typeof(int), typeof(int), typeof(V2), typeof(bool) }, null); var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(1275f, 5f, 0f); set("aimLine", false); ArenaApp.LkNow = null; ArenaApp.LkLifts.Clear();
    for (int i = -30; i < 282; i++) {
      g.State = MatchState.Fighting; me.Hp = me.MaxHp; me.InvulnT = 9f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
      HostInput = () => new PlayerInput { AimAt = home + new V2(BlastMocks.TotemSpot.x, 0f) }; bool ends = Environment.GetEnvironmentVariable("TOTEMENDS") != null; int nth = Array.IndexOf(new[] { 12, 30, 48, 90 }, i); if (nth == 0 || nth > 0 && ends) { me.Slots[0].Timer = 0f; me.Slots[0].Charges = 1; cast.Invoke(g, new object[] { me.Id, 0, home + new[] { new V2(BlastMocks.TotemSpot.x, 0f), new V2(300f, -130f), new V2(20f, -130f), new V2(20f, 110f) }[nth], false }); }
      if (ends && i == 150) foreach (var z in g.Zones.Values) z.T = Math.Min(z.T, 1.1f);  // (and the three that stand run out)
      if (i >= 0) foreach (var e in foes) { V2 d = home - e.Pos; if (d.Length > 46f) e.Pos += d.Normalized() * (BlastMocks.TotemWalk / 60f * (e.SlowT > 0f ? 0.4f : 1f)); } var keep = foes.Select(e => e.Pos).ToList();
      Step(host); for (int k = 0; k < foes.Count; k++) { foes[k].Pos = foes[k].Disp = keep[k]; foes[k].FireT = 99f; foes[k].Hp = foes[k].MaxHp; } me.InvulnT = 0f; me.Flash = 0f; me.Aim = 0f; me.Pos = me.Disp = home; far.Pos = far.Disp = new V2(1500f, 80f); far.FireT = 99f;
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++; var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); set("camZoom", BlastMocks.TotemZoom); set("camFocus", home + BlastMocks.TotemLook - new V2(lean.X, -lean.Y)); set("trauma", 0f);
      if (i >= 0 && i % every == 0) GpuRecord(name + "-" + n++.ToString("0000"), true, frame); else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; } GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", Enumerable.Repeat("", n)); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    public static partial class BlastMocks
    {
        // Where everyone is (x, y; z 1: a heavy), walking at him; the spot the totem goes up on.
        public static readonly Vector3[] TotemFoes = { new Vector3(250f, -92f, 0f), new Vector3(290f, 8f, 0f), new Vector3(244f, 88f, 0f), new Vector3(340f, -58f, 0f), new Vector3(344f, 70f, 0f), new Vector3(300f, -140f, 0f), new Vector3(400f, 4f, 1f) };
        public static readonly Vector3 TotemSpot = new Vector3(150f, 0f, 0f); public const float TotemWalk = 62f, TotemZoom = 2.45f, TotemReach = 180f; public static readonly V2 TotemLook = new V2(148f, -42f);
        static bool totem; internal static Action<ArenaApp, float> TotemSolids;

        static void TotemMoves() { Moves["totem-idol"] = Idol(); Moves["totem-hands"] = Hands(); }
        /// Sets the stage for one of these; false: it's one of the Blood Blast's.
        static bool TotemAt(string id)
        {
            TotemSolids = null; if (!id.StartsWith("totem-")) return false;
            Zoom = TotemZoom; Look = TotemLook; held = 0; bool hooks = id == "totem-idol"; float first = hooks ? 1.02f : 1.1f;
            for (int k = 0; k < TotemFoes.Length; k++)
            {   // the walk: slowed once held, and (the idol) hauled a step at each beat
                Vector3 p = new Vector3(TotemFoes[k].x, TotemFoes[k].y, 0f); bool heavy = TotemFoes[k].z > 0f; var s = new StringBuilder("h 0 " + F(p.x) + " " + F(p.y) + " 0"); float got = 99f; var inv = System.Globalization.CultureInfo.InvariantCulture;
                for (int i = 1; i <= 360; i++)
                {
                    float t = i / 60f; Vector3 c = TotemSpot - p; if (got > 90f && t > first + 0.0006f * c.magnitude && c.magnitude < TotemReach + 10f) got = t; bool on = t > got;
                    Vector3 d = -p; d.z = 0f; p += d.normalized * (TotemWalk / 60f * (on ? 0.4f : 1f) * (heavy ? 0.8f : 1f));
                    if (hooks && on && !heavy) foreach (float b in IdolBeats) if (t > b && t <= b + 0.2f) { c = TotemSpot - p; if (c.magnitude > 66f) p += c.normalized * (30f / 12f * 1.6f * (1f - (t - b) / 0.25f)); }
                    c = p - TotemSpot; if (on && c.magnitude < 62f) p = TotemSpot + c.normalized * 62f;   // (they can't get past it)
                    if (on) { float a = (k * 1.7f) + t * 31f; s.Append("," + F(t) + " " + F(p.x + 0.9f * Mathf.Sin(a)) + " " + F(p.y + 0.9f * Mathf.Cos(a * 0.83f)) + " 0"); } else if (i % 6 == 0) s.Append("," + F(t) + " " + F(p.x) + " " + F(p.y) + " 0");
                }
                caught[k] = got; m.Foes.Add(new LightMock.Foe { Type = heavy ? EnemyType.Brute : EnemyType.Guard, Stand = new Vector3(TotemFoes[k].x, TotemFoes[k].y, 0f), Way = new ArenaApp.KtClip(s.ToString()) });
            }
            return true;
        }
        static string F(float x) => x.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
        static readonly float[] caught = new float[16]; static readonly float[] IdolBeats = { 1.72f, 2.62f, 3.52f }, HandBeats = { 1.1f, 2.0f, 2.9f, 3.8f };
        /// How hard it pulls or squeezes now: 1 as a beat lands, gone in `life`.
        static float Beat(float[] beats, float t, float life = 0.45f) { float k = 0f; foreach (float b in beats) if (t >= b && t < b + life) k = Mathf.Max(k, (1f - (t - b) / life) * (1f - (t - b) / life)); return k; }
        static float Wind(float[] beats, float t, float lead = 0.3f) { foreach (float b in beats) if (t < b && t > b - lead) return S(t, b - lead, b - 0.04f); return 0f; }

        // ---- Gorehook: he plunges both hands into the floor, and heaves the idol up out of it ----
        static Move Idol() => new Move { Name = "Gorehook", Alt = true, Len = 4.7f, Do = t0 => {
                const float dip = 0.34f, up = 0.74f, roar = 0.98f; Vector3 T = TotemSpot; Pay(dip); Shake(dip, 6f, 0.05f); Crown(dip, V(24f, 0f), 15f, 28f); Creep(dip, 0.66f, V(26f, 0f), T); Pool(dip - 0.02f, 1.15f, V(24f, 0f), 22f); Pool(0.6f, 9f, T, 52f);
                Fissure(up, T, T + V(58f, -44f)); Fissure(up, T, T + V(-62f, 34f)); Fissure(up, T, T + V(30f, 56f)); Shake(up, 13f, 0.08f); Crown(up, T, 46f, 62f); Spray(up, T + V(0f, 0f, 10f), 80, 170f, 300f); Ripple(up, T, 120f); Flash(up, T + V(0f, 0f, 26f), 64f);
                floor.Add(app => app.TmEdge(T, TotemReach, up + 0.12f, ArenaApp.LkT, Beat(IdolBeats, ArenaApp.LkT)));
                Shake(roar, 7f, 0.03f); Ripple(roar, T + V(0f, 0f, 60f), 90f); Spray(roar, T + V(14f, 16f, 90f), 24, 150f, 60f);
                TotemSolids = (app, t) => { if (t < up - 0.06f) return; float u = Spring((t - up + 0.06f) / 0.24f), pull = Beat(IdolBeats, t), wind = Wind(IdolBeats, t), open = Mathf.Max(S(t, roar - 0.14f, roar) * (1f - 0.72f * S(t, roar + 0.34f, roar + 0.6f)), 0.28f + 0.72f * wind) * (1f - 0.9f * pull); app.TmIdol(T, 0.85f, u, 0.20f * wind - 0.30f * pull - 0.16f * S(t, roar - 0.16f, roar) * (1f - S(t, roar + 0.3f, roar + 0.55f)), open, pull, t);
                    for (int k = 0; k < m.Foes.Count; k++) if (caught[k] < 90f) app.TmLinks(k, IdolWay(k, t), Reach(k, t), t); };
                for (int k = 0; k < m.Foes.Count; k++)
                {
                    int i = k; float at = caught[k]; if (at > 90f) continue; fx.Add((app, glow) => { float t = ArenaApp.LkT; if (t < at - 0.14f) return; app.TmCord(IdolWay(i, t), Reach(i, t), t, i, Beat(IdolBeats, t), glow); if (t > at) app.TmCoil(Foe(i, t, 0f), S(t, at, at + 0.22f), t, i, Beat(IdolBeats, t), glow); });
                    Hit(k, at, Mathf.PI, 1f, k < 2 ? 0.02f : 0f, 2.5f); m.Foes[k].Struck.Add(at); Spurt(at, Foe(k, at, 24f), V(1f, 0f, 0.6f), 14, 200f);
                    foreach (float b in IdolBeats) if (b > at) { var d = (T - Foe(k, b, 0f)).normalized; m.Foes[k].Struck.Add(b); Spurt(b, Foe(k, b, 24f), d + V(0f, 0f, 0.7f), 12, 190f); for (int j = 0; j < 7; j++) { float x = b + 0.02f * j; Drop(x, Foe(k, x, 5f) - d * 8f, d * -40f + V(20f * N(j, k), 20f * N(j, k + 9), 90f), 1.4f); } }
                }
                foreach (float b in IdolBeats) { Shake(b, 8f, 0.05f); Ripple(b, T, 76f); Flash(b, T + V(8f, 10f, 48f), 40f); Spray(b, T + V(10f, 12f, 50f), 20, 90f, 90f); } },
            Body = "h .1 8 15 34,.22 4 12 50,.34 20 7 5,.52 20 7 4,.66 15 12 22,.8 6 17 50,.92 6 18 52,1.02 20 12 36,1.3 20 12 33,1.5 22 9 30,1.64 24 6 31,1.76 2 15 22,2.1 6 16 24,2.5 13 12 23|l .1 8 -15 34,.22 4 -12 50,.34 20 -7 5,.52 20 -7 4,.66 15 -12 22,.8 6 -17 50,.92 6 -18 52,1.02 20 -12 36,1.3 20 -12 33,1.5 22 -9 30,1.64 24 -6 31,1.76 2 -15 22,2.1 6 -16 24,2.5 14 -11 25|b .22 0 80,.34 0 -60,.52 0 -60,.8 20 80,1.02 0 10,1.64 0 0,1.76 30 20,2.5 0 10|B .22 0 80,.34 0 -60,.52 0 -60,.8 -20 80,1.02 0 10,1.64 0 0,1.76 -30 20,2.5 0 10"
                 + "|n .1 0,.22 -14,.34 52,.52 54,.66 24,.8 -20,.94 -20,1.02 22,1.3 18,1.64 26,1.76 -18,2.1 -8,2.5 12|c .1 3,.22 0,.34 13,.52 13.5,.66 8,.8 1,1.02 7,1.64 7,1.76 10,2.1 7,2.5 4|u .1 0,.2 7,.34 0|w .34 0,2.5 8|R .2 -6 8 2,.34 -11 9 0,1.64 -11 9 0,1.76 -13 9 0,2.5 -6 7 0|L .2 8 -8 4,.34 13 -8 0,1.64 13 -8 0,1.76 11 -8 0,2.5 7 -6 0|g .02 .3,.2 1,.36 0,.7 .6,.9 1,1.04 .4,1.6 .4,1.9 .6,2.3 0|e .24 0,.28 1,.38 1,.5 0,.68 0,.72 1,.84 1,.95 0|E .24 0,.28 1,.38 1,.5 0,.68 0,.72 1,.84 1,.95 0" };
        static float Reach(int k, float t) => Mathf.Clamp01((t - caught[k] + 0.14f) / 0.14f);
        /// The way of its chain: out from between the ribs, sagging, straight as it's hauled.
        static Func<float, Vector3> IdolWay(int k, float t)
        {
            Vector3 b = Foe(k, Mathf.Max(t, caught[k]), 25f), w = (b - TotemSpot); w.z = 0f; w = w.normalized; Vector3 a = TotemSpot + w * 13f + V(0f, 0f, 58f - 5f * (k % 3)); float taut = Mathf.Max(Beat(IdolBeats, t, 0.5f), Mathf.Max(Wind(IdolBeats, t) * 0.7f, 1f - S(t, caught[k] + 0.05f, caught[k] + 0.4f))), sag = Mathf.Min(24f, 0.2f * (b - a).magnitude) * (1f - taut), sway = 5f * (1f - taut) * Mathf.Sin(t * 3f + k);
            return u => Vector3.Lerp(a, b, u) + new Vector3(-w.y, w.x, 0f) * (sway * Mathf.Sin(MathX.Pi * u)) - V(0f, 0f, sag * 4f * u * (1f - u));
        }

        // ---- Heartgrip: he drives a fist into the floor; a giant hand comes up with a heart in it, and closes as his own does ----
        static Move Hands() => new Move { Name = "Heartgrip", Alt = true, Len = 4.9f, Do = t0 => {
                const float dip = 0.36f, up = 0.7f; Vector3 T = TotemSpot; Pay(dip); Shake(dip, 7f, 0.06f); Crown(dip, V(23f, 3f), 15f, 30f); Pool(dip - 0.02f, 1.0f, V(23f, 3f), 20f); Creep(dip, 0.62f, V(25f, 0f), T); Pool(0.56f, 9f, T, 58f); Shake(up, 12f, 0.07f); Crown(up, T, 50f, 58f); Spray(up, T + V(0f, 0f, 12f), 70, 170f, 290f); Ripple(up, T, 110f); Flash(up, T + V(0f, 0f, 24f), 56f);
                floor.Add(app => { float t = ArenaApp.LkT; app.TmEdge(T, TotemReach, 1.1f, t, Beat(HandBeats, t)); for (int k = 0; k < m.Foes.Count; k++) { float s = S(t, caught[k] - 0.1f, caught[k] + 0.16f); if (s <= 0f) continue; Vector3 p = Foe(k, t, 0f); app.TmVein(T, p, S(t, 1.1f, caught[k]), t, k, Beat(HandBeats, t)); app.TmPuddle(p, (heavy_(k) ? 34f : 26f) * s, t, k); } for (int i = 0; i < Loose; i++) { float s = LooseUp(i, t); if (s > 0f) app.TmPuddle(LooseAt(i), 11f * s, t, i + 20); } });
                TotemSolids = (app, t) => { if (t < up - 0.06f) return; float u = Spring((t - up + 0.06f) / 0.28f), sq = Beat(HandBeats, t, 0.5f), shut = Mathf.Max(S(t, 0.98f, 1.1f), 0f) * (0.50f - 0.14f * Wind(HandBeats, t)) + 0.26f * sq; app.TmHand(T, u, shut, sq, t);
                    for (int k = 0; k < m.Foes.Count; k++) { float s = Spring((t - caught[k] + 0.08f) / 0.2f); if (caught[k] > 90f || s <= 0f) continue; Vector3 p = Foe(k, t, 0f); int n = heavy_(k) ? 3 : 2; for (int j = 0; j < n; j++) app.TmGrab(k * 8 + j, p, MathX.Tau * (j + 0.4f) / n + k, heavy_(k) ? 26f : 19f, heavy_(k) ? 20f : 11f + 6f * (j % 2), s, Beat(HandBeats, t, 0.6f) > 0.06f || t > caught[k] + 0.1f, heavy_(k) ? 1.15f : 0.85f, t); }
                    for (int i = 0; i < Loose; i++) { float s = LooseUp(i, t); if (s > 0f) app.TmLoose(200 + i, LooseAt(i), s, t, i, sq); } };
                fx.Add((app, glow) => { float t = ArenaApp.LkT; if (t < up) return; if (glow) { app.BzFlash(T + V(0f, 20f, 112f), 20f + 20f * Beat(HandBeats, t), t, true); app.TmGlow(T + V(0f, 20f, 112f), 24f + 26f * Beat(HandBeats, t), 0.16f + 0.34f * Beat(HandBeats, t)); } });
                foreach (float b in HandBeats) { Shake(b, b < 1.5f ? 10f : 7f, 0.05f); Ripple(b, T, 90f); Spray(b, T + V(0f, 22f, 112f), 46, 130f, 120f); for (int i = 0; i < 26; i++) { float x = b + 0.35f * R(i, 3); Drop(x, T + V(9f * N(i, 1), 20f + 6f * N(i, 2), 98f), V(12f * N(i, 4), 12f * N(i, 5), -20f), 1.6f + 2f * R(i, 6)); } Flash(b, T + V(0f, 20f, 112f), 46f); for (int k = 0; k < m.Foes.Count; k++) { if (caught[k] > b) continue; m.Foes[k].Struck.Add(b + 0.05f); Spurt(b + 0.05f, Foe(k, b, 14f), V(0f, 0f, 1f), 12, 170f); } }
                for (int k = 0; k < m.Foes.Count; k++) if (caught[k] < 90f) { Hit(k, caught[k], 0f, 0.9f, 0f, 2f, 12f); Crown(caught[k] - 0.06f, Foe(k, caught[k], 0f), 15f, 26f); Spurt(caught[k], Foe(k, caught[k], 6f), V(0f, 0f, 1f), 10, 190f); } },
            Body = "h .1 6 16 40,.22 0 14 53,.36 21 5 4,.6 21 5 3,.72 19 6 14,.86 15 9 38,.96 16 9 46,1.1 17 8 44,1.5 17 8 42,1.88 16 9 46,2.0 17 8 41,2.3 16 10 36,2.7 13 12 23|l .1 13 -12 28,.22 17 -12 30,.36 7 -15 24,.6 9 -14 20,.86 4 -14 20,1.1 3 -15 21,2.0 3 -15 21,2.7 14 -11 25|b .22 0 90,.36 0 -80,.6 0 -80,.86 0 80,2.3 0 70,2.7 0 10"
                 + "|n .1 -4,.22 -12,.36 54,.6 54,.72 36,.86 2,.98 -10,1.1 6,1.5 0,1.88 -8,2.0 6,2.7 12|c .1 2,.22 0,.36 13.5,.6 13.5,.72 9,.86 3,1.1 5,2.0 5,2.7 4|u .1 0,.2 6,.36 0|w .1 24,.22 32,.36 -18,.6 -16,.86 -6,1.1 -12,2.0 -12,2.7 8|s .22 6,.36 -6,.86 0|R .22 -8 8 0,.36 -11 9 0,.8 -9 9 0,2.7 -6 7 0|L .22 8 -8 5,.36 14 -8 0,.8 12 -8 0,2.7 7 -6 0|g .02 .3,.24 1,.4 1,.7 1,.95 .2,1.1 1,1.6 .5,2.0 1,2.3 0|e .24 0,.28 1,.38 1,.5 0,.72 0,.78 1,.9 1,1 0" };
        static bool heavy_(int k) => TotemFoes[k].z > 0f; const int Loose = 15;
        static Vector3 LooseAt(int i) { float g = i * 2.4f + 0.4f, r = 66f + 96f * R(i, 71); return TotemSpot + V(Mathf.Cos(g) * r, Mathf.Sin(g) * r); }
        static float LooseUp(int i, float t) { float a = 1.14f + 0.0012f * (LooseAt(i) - TotemSpot).magnitude; return t < a ? 0f : Spring((t - a) / 0.24f) * (1f - 0.35f * (0.5f + 0.5f * Mathf.Sin(t * 1.1f + i * 1.9f))); }
    }

    public partial class ArenaApp
    {
        void TmSolids() { if (LkNow != null && BlastMocks.TotemSolids != null) BlastMocks.TotemSolids(this, LkT); }
        static BmBone TmAt(Vector3 o, BmBone like) => new BmBone { O = o, X = like.X, Y = like.Y, Z = like.Z };

        /// The idol: `up` how far it's out of the floor, `rear` its lean (under 0: back), `open` its jaw.
        public void TmIdol(Vector3 at, float face, float up, float rear, float open, float beat, float t) => HqThing(1, at, face, 1f, 130f, () =>
        {
            if (!BmAb("TotemIdol")) return; float w = 0.5f + 0.5f * up; AbPut("roots", Vector3.zero, Vector3.right * up, Vector3.up * up, Vector3.forward * up); var on = BmBone.Root.Turn(Vector3.zero, rear + 0.015f * Mathf.Sin(t * 1.6f), 0.03f * Mathf.Sin(t * 1.1f), 0f);
            AbPut("body", on.O, on.X * w, on.Y * w, on.Z * up); bmHot = BzPale.WithAlpha(0.55f * beat); float thud = 1f + 0.16f * Mathf.Exp(-9f * Mathf.Repeat(t * 1.1f, 1f)) + 0.28f * beat; BmHang("heart", TmAt(on.At(new Vector3(7f * w, 0f, 52f * up)), on), 1f, up * thud); bmHot = default(Rgba);
            var head = TmAt(on.At(new Vector3(4f, 0f, 97f * up)), on).Turn(Vector3.zero, -0.12f + 0.7f * rear + 0.03f * Mathf.Sin(t * 1.9f), 0.10f * Mathf.Sin(t * 0.9f)); BmHang("skull", head, 0f, up); BmHang("jaw", head.Turn(new Vector3(0f, 0f, -1f), 0.10f + 0.62f * open), 0f, up);
        }, 1f, 0f, BzHot);

        /// The bones of a chain and the hook at its end, along `way`, out as far as `far` (0 to 1).
        public void TmLinks(int k, Func<float, Vector3> way, float far, float t)
        {
            if (far <= 0.02f) return; Vector3 a = way(0f), b = way(far), mid = (a + b) * 0.5f; mid.z = 0f; float len = (b - a).magnitude; int n = Mathf.Max(1, (int)(len / 14f));
            HqThing(10 + k, mid, 0f, 1f, len * 0.5f + 20f, () =>
            {
                if (!BmAb("TotemIdol")) return; for (int i = 0; i < n; i++) { float u = far * (i + 0.2f) / n; Vector3 p = way(u), d = (way(Mathf.Min(1f, u + 0.04f)) - way(Mathf.Max(0f, u - 0.04f))).normalized; BmHang("link", BmBone.Along(p - mid, d, new Vector3(0f, Mathf.Sin(i * 1.3f), Mathf.Cos(i * 1.3f))), 0f, 0.8f); }
                Vector3 e = (way(far) - way(far - 0.05f)).normalized; BmHang("hook", BmBone.Along(b - e * 8f - mid, e, Vector3.forward), 0f, 1.1f);
            }, 1f, 0f, BzHot);
        }
        /// The blood that runs through them, gulp by gulp back to the idol.
        internal void TmCord(Func<float, Vector3> way, float far, float t, int seed, float pull, bool glow)
        {
            if (glow) { BzPuff(way(0.5f * far), 12f, BzGlowC.WithAlpha(0.10f + 0.3f * pull)); return; } BzTube(u => way(u * far), u => { float s = Mathf.Repeat(u * 2f + t * 1.9f + seed * 0.37f, 1f); return 1.5f + (1.6f + 2.2f * pull) * Mathf.Exp(-70f * (s - 0.5f) * (s - 0.5f)); }, 26, 6, BzDeep, BzMid.Mix(BzHot, 0.5f * pull));
        }
        /// Wound round whoever it has: two loops, tighter at a pull.
        internal void TmCoil(Vector3 p, float k, float t, int seed, float pull, bool glow)
        {
            if (glow) { BzPuff(p + new Vector3(0f, 0f, 22f), 15f, BzGlowC.WithAlpha(0.08f + 0.25f * pull)); return; } float r = 12.5f - 2f * pull; BzTube(u => { float g = seed + u * 2.3f * MathX.Tau * k; return p + new Vector3(Mathf.Cos(g) * r, Mathf.Sin(g) * r, 12f + 19f * u + 1.5f * Mathf.Sin(g * 3f + t * 4f)); }, u => 1.9f * k * (1f - 0.5f * u), 40, 6, BzDeep, BzMid.Mix(BzHot, 0.4f * pull));
        }
        internal void TmGlow(Vector3 p, float r, float a) => BzPuff(p, r, BzGlowC.WithAlpha(a));

        /// How far it reaches, on the floor: a wet line that rolls out from it, drops standing along it, brighter at a beat.
        internal void TmEdge(Vector3 c, float far, float from, float t, float beat)
        {
            if (t < from) return; float k = KnUp(Mathf.Clamp01((t - from) / 0.35f)), r = far * k; V2 o = Lk2(BzW(c)), was = default(V2); const int N = 110; Rgba lo = BzFloorC.Mix(BzMid, 0.3f + 0.5f * beat);
            for (int pass = 0; pass < 2; pass++) for (int i = 0; i <= N; i++) { float g = MathX.Tau * i / N, w = 1f + 0.5f * Mathf.Sin(g * 9f + 1f) + 0.4f * Mathf.Sin(g * 23f - t * 1.4f); V2 q = o + V2.FromAngle(g) * (r + 2.4f * Mathf.Sin(g * 13f) + 1.5f * Mathf.Sin(g * 31f)); if (i > 0) Line(was, q, pass == 0 ? 3.4f + 2.2f * w : 1.1f + 0.5f * w, pass == 0 ? lo.WithAlpha(0.85f) : BzHot.WithAlpha(0.45f + 0.5f * beat)); was = q; }
            if (beat > 0.02f) Circle(o, far * (1.02f - 0.5f * beat), BzMid.WithAlpha(0.10f * beat), 60);
        }
        internal void TmPuddle(Vector3 c, float r, float t, int seed)
        {
            if (r < 1f) return; V2 o = Lk2(BzW(c)); for (int ring = 0; ring < 2; ring++) { Rgba col = ring == 0 ? BzFloorC.Mix(BzBlack, 0.45f) : BzFloorC.Mix(BzMid, 0.2f); float e = ring == 0 ? 1.1f : 0.94f; Circle(o, r * 0.8f * e, col, 22); for (int i = 0; i < 7; i++) { float g = MathX.Tau * i / 7f + seed; Circle(o + V2.FromAngle(g) * (r * (0.66f + 0.08f * Mathf.Sin(t * 3f + i * 2f))), r * (0.24f + 0.12f * BzRand(seed * 9 + i)) * e, col, 11); } }
        }
        /// A vein over the floor from the totem to `q`, its beat running along it.
        internal void TmVein(Vector3 p, Vector3 q, float u, float t, int seed, float beat)
        {
            if (u <= 0.02f) return; V2 a = Lk2(BzW(p)), b = Lk2(BzW(q)), d = b - a, n = new V2(-d.Y, d.X).Normalized(); for (int pass = 0; pass < 2; pass++) { V2 was = a; for (int i = 1; i <= 26; i++) { float f = i / 26f; if (f > u) break; V2 at = a + d * f + n * ((9f * Mathf.Sin(f * 8f + seed * 2f) + 4f * Mathf.Sin(f * 19f + seed)) * Mathf.Sin(MathX.Pi * f)); float s = Mathf.Repeat(f * 1.5f - t * 1.5f + seed * 0.3f, 1f), w = (5.4f - 2f * f) * (1f + 0.9f * Mathf.Exp(-60f * (s - 0.5f) * (s - 0.5f))); Line(was, at, pass == 0 ? w + 2.4f : w * 0.42f, pass == 0 ? BzFloorC.Mix(BzMid, 0.25f) : BzHot.WithAlpha(0.55f + 0.4f * beat)); was = at; } }
        }

        /// The giant hand, facing the camera: `shut` how far its fingers close on the heart, `sq` the squeeze.
        public void TmHand(Vector3 at, float up, float shut, float sq, float t) => HqThing(2, at, MathX.Pi * 0.5f - 0.15f, 1.35f, 170f, () =>
        {
            if (!BmAb("BloodTotem")) return; float w = 0.55f + 0.45f * up, sway = 0.03f * Mathf.Sin(t * 1.3f); AbPut("roots", Vector3.zero, Vector3.right * up, Vector3.up * up, Vector3.forward * up); var on = BmBone.Root.Turn(Vector3.zero, sway - 0.05f * sq, 0f, 0.6f * sway); AbPut("arm", on.O, on.X * w, on.Y * w, on.Z * up);
            var palm = BmBone.Along(on.At(new Vector3(0f, 0f, 60f * up)), on.X * (-0.22f + 0.10f * sq) + on.Z, on.X); BmHang("palm", palm, 0f, up); bmHot = BzPale.WithAlpha(0.22f + 0.5f * sq); float thud = 1.45f + 0.14f * Mathf.Exp(-9f * Mathf.Repeat(t * 1.1f, 1f)) - 0.34f * sq; var h = TmAt(palm.At(new Vector3(24f, 0f, 19f) * up), new BmBone { X = on.X, Y = on.Y, Z = on.Z }); BmHang("heart", h, 1f, up * thud); bmHot = default(Rgba);
            for (int i = 0; i < 5; i++)
            {
                bool thumb = i == 4; float y = thumb ? -13f : -10.5f + 7f * i, s = thumb ? 0.95f : new[] { 0.92f, 1.05f, 1.02f, 0.84f }[i], wag = 0.06f * Mathf.Sin(t * 2.3f + i * 1.3f) * (1f - shut), spread = (thumb ? 0f : (i - 1.5f) * 0.20f) * (1f - 0.8f * shut); var b = TmAt(palm.At(new Vector3(thumb ? 7f : 19f, y, thumb ? 5f : 0f) * up), palm);
                Vector3 x = thumb ? b.X * 0.55f + b.Y * Mathf.Lerp(-0.85f, -0.05f, shut) + b.Z * Mathf.Lerp(0.35f, 0.85f, shut) : b.X * Mathf.Cos(spread) + b.Y * Mathf.Sin(spread), z = thumb ? b.Y * 1f + b.Z * 0.2f : b.Z; b = BmBone.Along(b.O, x, z); float c = thumb ? 0.15f : 0.12f + 0.62f * shut;
                for (int j = 0; j < 3; j++) { float bend = -(j == 0 ? c : thumb ? 0.25f + 0.55f * shut : 0.22f + (j == 1 ? 0.86f : 0.66f) * shut) - wag; b = b.Turn(Vector3.zero, bend); BmHang("seg" + j, b, 0f, s * up); b.O = b.At(new Vector3((j == 0 ? 16f : 13f) * s * up, 0f, 0f)); }
            }
        }, 1f, 0f, BzHot);

        /// A hand out of the floor with hold of somebody at `p`, from the side `g`, `high` up them.
        public void TmGrab(int id, Vector3 p, float g, float r, float high, float up, bool shut, float size, float t) => HqThing(20 + id, p, g, 1f, 44f, () =>
        {
            if (!BmAb("BloodTotem")) return; float pull = 1.5f * Mathf.Sin(t * 9f + id); Vector3 wrist = new Vector3(r * 0.78f, 0f, (high - 6f + pull) * up), way = new Vector3(-0.55f, 0f, 0.84f); TmArm(new Vector3(r + 5f, 0f, -3f), wrist, size * (0.4f + 0.6f * up)); BmHang(shut ? "clench" : "grab", BmBone.Along(wrist, way, new Vector3(0.84f, 0f, 0.55f)), 0f, size * up * 0.92f);
        }, 1f, 0f, BzHot);
        /// One with nobody yet: swaying, clawing at the air.
        public void TmLoose(int id, Vector3 p, float up, float t, int i, float sq) => HqThing(20 + id, p, i * 1.7f, 1f, 44f, () =>
        {
            if (!BmAb("BloodTotem")) return; float a = 0.35f * Mathf.Sin(t * 2.1f + i), b = 0.3f * Mathf.Cos(t * 1.7f + i * 2f); Vector3 wrist = new Vector3(9f * a, 9f * b, 15f * up), way = new Vector3(a, b, 1f); TmArm(new Vector3(0f, 0f, -3f), wrist, 0.85f * (0.4f + 0.6f * up)); BmHang(sq > 0.25f ? "clench" : "grab", BmBone.Along(wrist, way, new Vector3(1f, 0f, -a)), 0f, 0.8f * up);
        }, 1f, 0f, BzHot);
        void TmArm(Vector3 a, Vector3 b, float k) { Vector3 m = (a + b) * 0.5f + new Vector3(3f, 0f, 0f); MsLimb(a, m, 5.0f * k, 4.0f * k, new Rgba(0.5f, 0.02f, 0.07f), 10); MsLimb(m, b, 4.0f * k, 3.2f * k, new Rgba(0.62f, 0.04f, 0.1f), 10); }
    }
}
