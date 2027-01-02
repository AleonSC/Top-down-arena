using System; using System.Collections; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// MOCKUP (preview only): the Blood Ravager's rework (Docs/BloodRavagerRework.md), the whole ultimate in one clip: the cast, a run through a crowd, lashes among them, a run back, the end. ravagermock.sh runs it.
// RMCLIP=<widow|scythes|today>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d; frames from the clip's start). The cast, the run, the trample, the lashes and their hits are the game's own (Core/Abilities/Hemomancer/BloodRavager.cs);
// `widow` and `scythes` change only what is drawn: a spider of blood he rides in to the waist; eight tall scythe limbs out of his back. Their models: Tools/Blender/ravager_looks.py.
static partial class Shot {
  static bool RavMockClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("RMCLIP"); if (env == null) return false;
    var inv = System.Globalization.CultureInfo.InvariantCulture; Func<string, string, string> var_ = (k, no) => Environment.GetEnvironmentVariable(k) ?? no; const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    var models = (IDictionary)typeof(BmModel).GetField("loaded", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
    foreach (var k in new[] { "BloodWidow", "BloodScythes" }) if (File.Exists("ravager/" + k + ".bytes")) models[k] = Activator.CreateInstance(typeof(BmModel), inst, null, new object[] { File.ReadAllBytes("ravager/" + k + ".bytes") }, null);
    var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1, from = q.Length > 2 ? int.Parse(q[2]) : 0, to = q.Length > 3 ? int.Parse(q[3]) : 9999, n = 0; ArenaApp.RmLook = q[0] == "today" ? null : q[0];
    var g = host.Game; g.Bot = false; NetPeer.PeerTimeout = 1e9; foreach (var o in others) o.Game.Bot = false;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    V2 home = new V2(430f, 480f); const float Lead = 0.4f, RunA = 0.8f, RunB = 2.1f, BackA = 4.5f, BackB = 5.6f, Over = 5.75f, End = 7f; float speed = Defs.Get(Role.Dps).Speed * Game.RvSpeed;
    me.Kit = Kit.Hemomancer; me.Role = Role.Dps; me.Stats = new Stats(); me.Def = Defs.Get(Role.Dps); me.Weapon = Defs.WeaponOf(WeaponId.Implosion); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f; foreach (var sl in me.Slots) sl.Id = AbilityId.None; me.Slots[Upgrades.UltSlot].Id = AbilityId.BloodRavager;
    foreach (var p in g.Players.Values) if (p != me) { p.Pos = p.Disp = new V2(1500f, 860f); foreach (var sl in p.Slots) sl.Id = AbilityId.None; }
    Func<float, float> ran = t => speed * (Mathf.Max(0f, Mathf.Min(t, RunB) - RunA) - Mathf.Max(0f, Mathf.Min(t, BackB) - BackA)); Func<float, V2> path = t => { float x = 0f; for (int k = -3; k <= 3; k++) x += ran(t + k * 0.022f) / 7f; return home + new V2(x, 26f * Mathf.Sin(x * 0.009f)); };
    V2 mid = path(3f); var foes = new List<Enemy>(); var spots = new List<V2>();
    foreach (var s in new[] { new V2(620f, 500f), new V2(690f, 462f), new V2(745f, 540f), new V2(820f, 480f), new V2(880f, 530f), mid + new V2(112f, -34f), mid + new V2(122f, 42f), mid + new V2(24f, 108f), mid + new V2(-88f, 78f), mid + new V2(-96f, -62f), mid + new V2(20f, -112f), mid + new V2(186f, 4f) }) {
      bool big = foes.Count == 11; var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { big ? EnemyType.Brute : foes.Count % 4 == 2 ? EnemyType.Runner : EnemyType.Grunt, s, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Speed = 0f; e.Pos = e.Disp = s; e.Hp = e.MaxHp = 1e6f; foes.Add(e); spots.Add(s); }
    var cast = typeof(Game).GetMethod("HostAbility", inst, null, new[] { typeof(int), typeof(int), typeof(V2), typeof(bool) }, null); var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(1275f, 5f, 0f); set("aimLine", false);
    float zoom = float.Parse(var_("RMZOOM", "2.75"), inv), aim = 0f; var steps = new List<string>(); V2 cam = home + new V2(40f, -34f);
    for (int i = -40; i < Math.Min((Lead + End) * 60f, to); i++) {
      float t = i / 60f - Lead; const float dt = 1f / 60f; V2 at = path(t); bool fights = t > RunB - 0.1f && t < BackA; float ang = t < RunB - 0.1f ? 0f : fights ? (t - RunB) * 2.9f : t < Over ? MathX.Pi : MathX.Pi * 0.9f; if (Environment.GetEnvironmentVariable("RMSTILL") == "1") at = home;
      aim += MathX.WrapPi(ang - aim) * 0.2f; V2 look = at + V2.FromAngle(aim) * 200f; bool click = (fights && t > RunB + 0.1f || t > BackA + 0.2f && t < BackB) && i % 8 < 3;
      if (i == (int)(Lead * 60f)) { me.Slots[Upgrades.UltSlot].Charges = 1; me.Slots[Upgrades.UltSlot].Timer = 0f; cast.Invoke(g, new object[] { me.Id, Upgrades.UltSlot, look, false }); me.RvLen = Over; }
      foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id])) g.Enemies.Remove(id);
      for (int k = 0; k < foes.Count; k++) { var e = foes[k]; e.FireT = 99f; e.Hp = e.MaxHp; e.Pos = t < 0f ? spots[k] : V2.Lerp(e.Pos, spots[k], 0.035f); e.Ang = (at - e.Pos).Angle; }
      g.State = MatchState.Fighting; me.Hp = me.MaxHp; me.InvulnT = 0f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Bullets.Clear(); me.Pos = me.Disp = at; me.Aim = aim; me.AimAt = look;
      foreach (var c in others) c.Poll(); host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = look, Fire = click }); g.Update(dt); me.Pos = me.Disp = at; me.Aim = aim; me.Flash = 0f; foreach (var e in foes) e.Disp = e.Pos;
      Time.time += dt; Time.unscaledTime += dt; Time.deltaTime = Time.unscaledDeltaTime = dt; Time.frameCount++;
      cam = V2.Lerp(cam, at + new V2(0f, ArenaApp.RmLook == "scythes" ? -52f : -38f), 0.1f); set("camZoom", zoom); set("camFocus", cam); set("tdLean", V2.Zero);
      if (i >= from && i >= 0 && i % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(var_("RMLABEL", "0") == "1" ? t.ToString("0.00", inv) : ""); } else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames; lashes {1} hits {2} stomps {3}", n, me.RvLashCount, me.RvLashHits, me.RvStomps); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    public partial class ArenaApp
    {
        public static string RmLook;  // null: the game's own look
        const int RmLegs = 8;
        sealed class RmLeg { public V2 Foot, From, To; public float T = 1f, LashAt = -9f; public Vector3 Tip, LashFrom, Hip0; public int Foe, N; public V2 At; public bool Hit = true, Down; public Func<float, Vector3> Way; }
        sealed class RmFx { public string Kind; public Vector3 P; public float Way, T0, R; public int Seed; public Func<float, Vector3> A, B; }
        sealed class RmBody
        {
            public float Born = -9f, Ended = -9f, Clock = -9f, Face, Sway, Bob, Bite = -9f, LashR = -9f, LashL = -9f; public V2 Pos, Vel; public int Turn, Lashes; public bool On, Burst;
            public readonly RmLeg[] Legs = Enumerable.Range(0, RmLegs).Select(i => new RmLeg()).ToArray(); public readonly List<RmFx> Fx = new List<RmFx>(); public readonly Dictionary<int, float> Rammed = new Dictionary<int, float>(); public readonly HashSet<Effect> Seen = new HashSet<Effect>();
        }
        readonly Dictionary<int, RmBody> rmBodies = new Dictionary<int, RmBody>(); static readonly Dictionary<int, float> rmHops = new Dictionary<int, float>();

        static bool RmWidow => RmLook == "widow";
        static readonly float[] RmAng = { -0.5f, 0.5f, -1.15f, 1.15f, -1.85f, 1.85f, -2.55f, 2.55f };
        static float RmReach => RmWidow ? 84f : 80f;
        static float RmSwing => RmWidow ? 0.13f : 0.17f;
        static float RmLashLen => RmWidow ? 0.36f : 0.38f;
        /// When leg `i` comes out, and when it first stands.
        static float RmOut(int i) => RmWidow ? 0.14f + 0.045f * ((i * 3) % 8) : 0.1f;
        static float RmStand(int i) => RmWidow ? RmOut(i) + 0.2f : 0.5f + 0.035f * ((i * 3) % 8);
        const float RmFall = 0.3f;  // (the end: how long it folds before it bursts)

        /// Its clock, its walk, what the game's lashes do to its legs: once a frame.
        RmBody RmOf(Player p)
        {
            if (!rmBodies.TryGetValue(p.Id, out var b)) rmBodies[p.Id] = b = new RmBody();
            float now = KtClock, dt = Mathf.Clamp(now - b.Clock, 0f, 0.05f); if (b.Clock == now) return b;
            b.Clock = now; bool on = Game.RavagerOn(p);
            if (on && !b.On) { b.Born = now - p.RvT; b.Ended = -9f; b.Burst = false; b.Face = p.Aim; b.Pos = p.Disp; b.Vel = V2.Zero; b.Lashes = 0; foreach (var l in b.Legs) { l.T = 1f; l.LashAt = -9f; l.Down = false; l.Hit = true; } RmAdd(b, "cast", new Vector3(p.Disp.X, p.Disp.Y, 0f), 0f, 60f); }
            if (!on && b.On) b.Ended = now;
            b.On = on; if (!on && now - b.Ended > 2f) { b.Fx.Clear(); return b; }
            V2 raw = dt > 0f ? (p.Disp - b.Pos) / dt : V2.Zero; b.Vel += (raw - b.Vel) * Mathf.Min(1f, 14f * dt); b.Pos = p.Disp; float fast = b.Vel.Length, turn = MathX.WrapPi((fast > 60f ? b.Vel.Angle : p.Aim) - b.Face) * Mathf.Min(1f, 7f * dt);
            b.Face += turn; b.Sway = Mathf.Lerp(b.Sway, dt > 0f ? turn / dt : 0f, 0.12f); float age = now - b.Born, end = b.Ended > 0f ? now - b.Ended : -1f;
            // the walk: four legs, then the other four, long strides
            float most0 = 0f, most1 = 0f; bool air = false;
            for (int i = 0; i < RmLegs; i++)
            {
                var l = b.Legs[i]; V2 rest = p.Disp + V2.FromAngle(b.Face + RmAng[i]) * RmReach; if (!l.Down) { l.Foot = rest; continue; }
                if (l.T < 1f)
                {
                    l.T = Mathf.Min(1f, l.T + dt / RmSwing); l.To = rest + b.Vel * (RmSwing * 0.62f); l.Foot = V2.Lerp(l.From, l.To, OrbSoft(l.T, 0f, 1f));
                    if (l.T >= 1f) RmAdd(b, "step", new Vector3(l.Foot.X, l.Foot.Y, 0f), b.Vel.Angle, fast > 120f ? 1f : 0.6f); else air = true;
                }
                float off = (rest - l.Foot).Length; if (RavagerGait.Group(i) == 0) most0 = Mathf.Max(most0, off); else most1 = Mathf.Max(most1, off);
            }
            if (!air && end < 0f)
            {
                int who = most0 >= most1 ? 0 : 1;
                if (Mathf.Max(most0, most1) > Mathf.Max(15f, fast * RmSwing * 0.42f))
                    for (int i = 0; i < RmLegs; i++) if (RavagerGait.Group(i) == who && b.Legs[i].Down) { b.Legs[i].From = b.Legs[i].Foot; b.Legs[i].T = 0f; }
                b.Turn = who;
            }
            b.Bob = Mathf.Lerp(b.Bob, air ? 1f : 0f, 0.3f);
            for (int i = 0; i < RmLegs; i++) if (on && !b.Legs[i].Down && age >= RmStand(i)) { b.Legs[i].Down = true; RmAdd(b, "plant", new Vector3(b.Legs[i].Foot.X, b.Legs[i].Foot.Y, 0f), 0f, 1f); }
            // the game's lashes
            foreach (var fx in game.Effects)
            {
                if (fx.Kind != FxKind.RavagerLash || Mathf.RoundToInt(fx.Radius) != p.Id || !b.Seen.Add(fx)) continue;
                int i = Mathf.RoundToInt(fx.Pos2.X); var l = b.Legs[i]; l.Foe = Mathf.RoundToInt(fx.Pos2.Y); if (!game.Enemies.TryGetValue(l.Foe, out var e)) continue;
                l.LashAt = now - fx.T; l.LashFrom = l.Tip; l.Hit = false; l.At = e.Disp; l.N = b.Lashes++; l.Hip0 = RmHip(p, b, i); if (MathX.WrapPi((e.Disp - p.Disp).Angle - p.Aim) > 0f) b.LashR = now; else b.LashL = now;
                RmWay(l, p); if (!RmWidow && l.N % 2 == 0) { var w = l.Way; var hip = l.Hip0; b.Fx.Add(new RmFx { Kind = "slash", T0 = l.LashAt, A = a => Vector3.Lerp(w(a), hip, 0.42f), B = w, P = new Vector3(e.Disp.X, e.Disp.Y, 20f), Seed = l.N }); } else { var w = l.Way; b.Fx.Add(new RmFx { Kind = "stab", T0 = l.LashAt, B = w, Seed = l.N }); }
            }
            foreach (var l in b.Legs)
            {
                if (game.Enemies.TryGetValue(l.Foe, out var e)) l.At = V2.Lerp(l.At, e.Disp, 0.5f);
                if (l.Hit || now - l.LashAt < Game.RvLashTime * Game.RvLashHitAt) continue;
                l.Hit = true; V2 o = l.At - p.Disp; RmAdd(b, RmWidow ? "pierce" : l.N % 2 == 0 ? "cut" : "nail", new Vector3(l.At.X, l.At.Y, 18f), o.Angle, 1f); rmHops[l.Foe] = now; Rattle(RmWidow ? 2.4f : 1.8f, 0.12f);
            }
            if (on && fast > 200f)
                foreach (var e in game.Enemies.Values)
                {
                    if (e.Disp.DistanceTo(p.Disp) > e.Radius + (RmWidow ? 40f : 30f) || b.Rammed.TryGetValue(e.Id, out float was) && now - was < 0.35f) continue;
                    b.Rammed[e.Id] = now; b.Bite = now; rmHops[e.Id] = now; RmAdd(b, "ram", new Vector3(e.Disp.X, e.Disp.Y, 18f), (e.Disp - p.Disp + b.Vel * 0.12f).Angle, 1f); Rattle(3f, 0.14f);
                }
            if (end >= RmFall && !b.Burst) { b.Burst = true; RmAdd(b, "burst", new Vector3(p.Disp.X, p.Disp.Y, 0f), 0f, 1f); Rattle(9f, 0.25f); }
            for (int i = 0; i < RmLegs; i++)
            {
                var l = b.Legs[i]; V2 far = l.Foot - p.Disp; if (far.Length > RmReach * 1.7f) l.Foot = p.Disp + far.Normalized() * (RmReach * 1.7f);
                Vector3 hip = RmHip(p, b, i), tip = RmTip(p, b, i), d = tip - hip; l.Tip = l.Down && d.magnitude > 172f ? hip + d * (172f / d.magnitude) : tip;
            }
            b.Fx.RemoveAll(f => now - f.T0 > (f.Kind == "burst" || f.Kind == "cast" ? 2f : f.Kind == "step" ? 1.1f : 1.4f));
            return b;
        }

        static void RmAdd(RmBody b, string kind, Vector3 at, float way, float r) => b.Fx.Add(new RmFx { Kind = kind, P = at, Way = way, R = r, T0 = b.Clock, Seed = (int)(Mathf.Abs(at.x * 3f + at.y * 7f + b.Clock * 131f)) % 9973 });

        bool RmHop(Enemy e, out float up)
        {
            up = 0f; if (RmLook == null || !rmHops.TryGetValue(e.Id, out float at)) return false; float u = (KtClock - at) / 0.24f; if (u < 0f || u >= 1f) return false;
            up = (e.Def.Heavy ? 4f : 15f) * Mathf.Sin(MathX.Pi * u); return true;
        }

        // --- Where it all is ------------------------------------------------------------------------------------------------------

        /// How high he is carried.
        float RmAloft(Player p)
        {
            if (RmLook == null) return 0f; var b = RmOf(p); float age = b.Clock - b.Born, end = b.Ended > 0f ? b.Clock - b.Ended : -1f; if (!b.On && (end < 0f || end > 1f)) return 0f;
            float high = RmWidow ? 36f * VbSpring((age - 0.16f) / 0.3f) + 1.2f * Mathf.Sin(b.Clock * 2.4f) - 2f * b.Bob : 9f * OrbSoft(age, 0.08f, 0.2f) + 61f * VbSpring((age - 0.56f) / 0.26f) + 2f * Mathf.Sin(b.Clock * 2.1f) - 4f * b.Bob;
            if (end < 0f) return Mathf.Max(0f, high);
            if (RmWidow) return end < RmFall ? 36f - 21f * OrbSoft(end, 0f, RmFall) : Mathf.Max(0f, 15f + 110f * (end - RmFall) - 620f * (end - RmFall) * (end - RmFall));
            return Mathf.Max(0f, 70f * (1f - OrbSoft(end, 0.02f, RmFall - 0.04f) * 0.72f) * (1f - OrbLin(end, RmFall, RmFall + 0.12f)));
        }

        bool RmRides(Player p) => RmLook != null && RmWidow && Game.RavagerOn(p) && p.RvT > 0.15f;

        BmBone RmTrunk(Player p, RmBody b)
        {
            float age = b.Clock - b.Born, end = b.Ended > 0f ? b.Clock - b.Ended : -1f, fast = Mathf.Clamp01(b.Vel.Length / 430f);
            if (RmWidow)
            {
                float z = Mathf.Lerp(2f, 36f, VbSpring((age - 0.1f) / 0.3f)) - 3f * b.Bob + 1.2f * Mathf.Sin(b.Clock * 2.4f); if (end >= 0f) z = Mathf.Lerp(36f, 17f, OrbSoft(end, 0f, RmFall));
                return BmBone.Root.Turn(Vector3.zero, 0.10f * fast - 0.25f * (1f - OrbSoft(age, 0.1f, 0.5f)), b.Face, Mathf.Clamp(0.05f * b.Sway, -0.2f, 0.2f), new Vector3(0f, 0f, z));
            }
            return BmBone.Root.Turn(Vector3.zero, 0.55f, p.Aim, 0f, new Vector3(-9f * Mathf.Cos(p.Aim), -9f * Mathf.Sin(p.Aim), RmAloft(p) + 35f));
        }

        static readonly Vector2[] RmHips = { new Vector2(17f, 15f), new Vector2(7f, 18f), new Vector2(-4f, 18f), new Vector2(-14f, 15f) };
        Vector3 RmHip(Player p, RmBody b, int i)
        {
            float s = i % 2 == 0 ? -1f : 1f; int k = i / 2; var t = RmTrunk(p, b);
            return new Vector3(p.Disp.X, p.Disp.Y, 0f) + t.At(RmWidow ? V3(RmHips[k].x, s * RmHips[k].y, 0f) : V3(-3f, s * 7f, 11f - 6f * k));
        }

        /// The way a lash's point takes, by the time into it: `l.At` the enemy.
        void RmWay(RmLeg l, Player p)
        {
            Vector3 hip = l.Hip0, was = l.LashFrom, e = new Vector3(l.At.X, l.At.Y, 17f), d = e - hip; d.z = 0f; float far = d.magnitude; d = d.normalized; var side = new Vector3(-d.y, d.x, 0f); float way = l.N % 4 < 2 ? 1f : -1f;
            if (RmWidow)
            {
                Vector3 up = hip + d * (0.35f * far) + Vector3.forward * 62f, hit = e + d * 15f - Vector3.forward * 5f;
                l.Way = a => a < 0.04f ? Vector3.Lerp(was, up, OrbEase(a, 0f, 0.04f)) : a < 0.08f ? Vector3.Lerp(up, hit, Mathf.Pow((a - 0.04f) / 0.04f, 1.6f)) : hit + d * (4f * Mathf.Sin((a - 0.08f) * 70f) * Mathf.Exp(-(a - 0.08f) * 22f)); return;
            }
            if (l.N % 2 == 0)
            {
                Vector3 mid = hip + d * (far * 0.15f); float r = far * 0.97f;
                Func<float, Vector3> arc = g => { var v = mid + (d * Mathf.Cos(g) + side * (way * Mathf.Sin(g))) * r; v.z = 15f + 66f * Mathf.Pow(Mathf.Abs(g) / 1.35f, 1.5f); return v; };
                l.Way = a => a < 0.035f ? Vector3.Lerp(was, arc(-1.35f), OrbEase(a, 0f, 0.035f)) : arc(Mathf.Lerp(-1.35f, 1.25f, OrbSoft(a, 0.02f, 0.145f))); return;
            }
            Vector3 top = e - d * 18f + Vector3.forward * 118f, low = e + d * 8f - Vector3.forward * 16f;
            l.Way = a => a < 0.045f ? Vector3.Lerp(was, top, OrbEase(a, 0f, 0.045f)) : Vector3.Lerp(top, low, Mathf.Pow(OrbLin(a, 0.045f, 0.08f), 1.5f));
        }

        /// Where a leg's point is now.
        Vector3 RmTip(Player p, RmBody b, int i)
        {
            var l = b.Legs[i]; float now = b.Clock, age = now - b.Born, end = b.Ended > 0f ? now - b.Ended : -1f, s = i % 2 == 0 ? -1f : 1f; int k = i / 2; V2 o = V2.FromAngle(b.Face + RmAng[i]); var mid = new Vector3(p.Disp.X, p.Disp.Y, 0f); var outw = new Vector3(o.X, o.Y, 0f);
            float lift = l.T < 1f ? Mathf.Sin(l.T * MathX.Pi) * (RmWidow ? 24f : 34f) : 0f; var foot = new Vector3(l.Foot.X, l.Foot.Y, lift);
            if (!l.Down && end < 0f)
            {
                if (RmWidow)
                {
                    float u = OrbLin(age, RmOut(i), RmStand(i)); Vector3 start = mid + outw * 14f, high = mid + outw * 74f + Vector3.forward * 92f;
                    return u < 0.6f ? Vector3.Lerp(start, high, OrbEase(u, 0f, 0.6f)) : Vector3.Lerp(high, foot, Mathf.Pow((u - 0.6f) / 0.4f, 1.7f));
                }
                Vector3 hip = RmHip(p, b, i); float th = (26f + 31f * k) * Mathf.Deg2Rad, open = VbSpring((age - RmOut(i) - 0.02f * k) / 0.2f), dn = OrbLin(age, RmStand(i) - 0.13f, RmStand(i));
                Vector3 fan = hip + new Vector3(s * Mathf.Sin(th), -0.12f, Mathf.Cos(th)) * (152f - 9f * k) * Mathf.Max(0.1f, open); fan.z = Mathf.Max(6f, fan.z + 3f * Mathf.Sin(now * 22f + i)); return Vector3.Lerp(fan, foot, dn * dn);
            }
            // drawn in close to the next enemy: the front pair stands cocked
            if (end < 0f)
            {
                float a = now - l.LashAt, back = RmWidow ? 0.19f : 0.16f;
                if (a < back) return l.Way(a) + (a > 0.08f ? new Vector3(0f, 0f, 0f) : Vector3.zero);
                if (a < RmLashLen) { float u = OrbSoft(a, back, RmLashLen); return Vector3.Lerp(l.Way(back), foot, u) + Vector3.forward * ((RmWidow ? 34f : 40f) * Mathf.Sin(MathX.Pi * u)); }
                float still = (1f - Mathf.Clamp01(b.Vel.Length / 90f)) * OrbSoft(age, 0.8f, 1f); if (RmWidow && k == 0 && still > 0.01f) return Vector3.Lerp(foot, mid + outw * 72f + Vector3.forward * (62f + 5f * Mathf.Sin(now * 5f + i * 2f)), still);
                return foot;
            }
            float f = OrbSoft(end, 0.02f * k, RmFall - 0.04f);
            return RmWidow ? Vector3.Lerp(l.Foot.IsZero ? foot : foot, mid + outw * 20f + Vector3.forward * 30f, f) : Vector3.Lerp(foot, mid + outw * 12f + Vector3.forward * 3f, f);
        }

        // --- The models -----------------------------------------------------------------------------------------------------------

        static BmBone RmOn(BmBone b, Vector3 at, float pitch, float yaw = 0f, float roll = 0f) { var q = b.Turn(Vector3.zero, pitch, yaw, roll); q.O = b.At(at); return q; }

        bool RmUnder(Player p, float t)
        {
            if (RmLook == null) return false; if (!Ef3D) return true; var b = RmOf(p); float age = b.Clock - b.Born, end = b.Ended > 0f ? b.Clock - b.Ended : -1f;
            if (!b.On && (end < 0f || end > 1.2f)) return true; int mode = pvMode;
            if (MsThingBegin(FormThings + 0x300000 + p.Id, p.Disp, 0f, 1f, Game.RvBloodHi, 240f, (int)(b.Clock * 60f) & 0xfffff))
            {
                if (BmAb(RmWidow ? "BloodWidow" : "BloodScythes")) { if (RmWidow) { if (end < RmFall) RmSpider(p, b, age, end); } else if (end < RmFall) RmBlades(p, b, age, end); else RmShards(p, b, end - RmFall); }
                bmHot = default(Rgba); MsThingEnd();
            }
            FormDone(p.Disp, mode); return true;
        }

        Vector3 RmIn(Player p, Vector3 w) => new Vector3(w.x - p.Disp.X, w.y - p.Disp.Y, w.z);

        void RmSpider(Player p, RmBody b, float age, float end)
        {
            var body = RmTrunk(p, b); float size = Mathf.Lerp(0.25f, 1f, OrbEase(age, 0.08f, 0.34f)), fast = Mathf.Clamp01(b.Vel.Length / 430f), beat = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(b.Clock * (end >= 0f ? 30f : 7.5f))), 3f);
            if (age < 0.06f) return; if (end >= 0f) bmHot = AbWhite.WithAlpha(0.55f * OrbSoft(end, 0.14f, RmFall));
            BmHang("body", body, 0f, size); var cold = bmHot;
            bmHot = end >= 0f ? cold : AbWhite.WithAlpha(0.28f * beat); BmHang("abd", RmOn(body, V3(-19f, 0f, 2f) * size, 0.24f + 0.07f * Mathf.Sin(b.Clock * 3f) + 0.05f * b.Bob - 0.06f * fast, Mathf.Clamp(-0.10f * b.Sway, -0.4f, 0.4f)), 0f, size * (1f + 0.035f * beat + (end >= 0f ? 0.16f * OrbSoft(end, 0.05f, RmFall) : 0f))); bmHot = cold;
            float bite = b.Clock - b.Bite, open = bite < 0.06f ? OrbEase(bite, 0f, 0.06f) : 1f - OrbSoft(bite, 0.06f, 0.13f); if (bite > 0.3f) open = 0.25f + 0.25f * Mathf.Sin(b.Clock * 6f);
            for (int s = -1; s <= 1; s += 2) { var f = RmOn(body, V3(30f, s * 4.6f, -3f) * size, -0.9f * open + 0.15f, s * 0.35f * open); BmHang("fang", s > 0 ? f : f.Mirror(), 0f, size); }
            for (int i = 0; i < RmLegs; i++)
            {
                if (age < RmOut(i)) continue; var l = b.Legs[i]; Vector3 hip = RmIn(p, RmHip(p, b, i)), tip = RmIn(p, l.Tip), o = tip - hip; o.z = 0f; o = o.sqrMagnitude < 1f ? V3(1f, 0f, 0f) : o.normalized;
                float a = b.Clock - l.LashAt, reach = end >= 0f || a > RmLashLen ? 0f : a < 0.08f ? OrbSoft(a, 0.02f, 0.08f) : 1f - OrbSoft(a, 0.2f, RmLashLen), dead = end >= 0f ? OrbSoft(end, 0f, RmFall) : 0f;
                Vector3 stand = (o * 0.30f - Vector3.forward).normalized, along = (tip - hip + Vector3.forward * -14f).normalized, dir = Vector3.Lerp(Vector3.Lerp(stand, along, reach), (o * -0.8f - Vector3.forward * 0.5f).normalized, dead).normalized, ankle = tip - dir * 42f;
                float s = Mathf.Max(1f, (ankle - hip).magnitude / 88f); Vector3 bend = Vector3.forward + o * 0.35f, knee = BmKnee(hip, ankle, 46f * s, 44f * s, bend);
                bmHot = a < 0.14f ? AbWhite.WithAlpha(0.45f * (1f - a / 0.14f)) : cold;
                BmHang("fem", BmBone.Along(hip, knee - hip, bend), 0f, 1f, s); BmHang("tib", BmBone.Along(knee, ankle - knee, bend), 0f, 1f, s); BmHang("tar", BmBone.Along(ankle, tip - ankle, o + Vector3.forward * 0.4f)); bmHot = cold;
            }
        }

        void RmBlades(Player p, RmBody b, float age, float end)
        {
            if (age < 0.07f) return; var back = RmTrunk(p, b); float size = Mathf.Lerp(0.3f, 1f, OrbEase(age, 0.07f, 0.2f)); if (end >= 0f) bmHot = AbWhite.WithAlpha(0.6f * OrbSoft(end, 0.14f, RmFall)); var cold = bmHot; BmHang("back", back, 0f, size);
            for (int i = 0; i < RmLegs; i++)
            {
                if (age < RmOut(i)) continue; var l = b.Legs[i]; Vector3 hip = RmIn(p, RmHip(p, b, i)), tip = RmIn(p, l.Tip), o = tip - hip; o.z = 0f; o = o.sqrMagnitude < 1f ? V3(1f, 0f, 0f) : o.normalized; V2 ow = V2.FromAngle(b.Face + RmAng[i]); var rest = V3(ow.X, ow.Y, 0f);
                float open = l.Down || end >= 0f ? 1f : Mathf.Clamp(VbSpring((age - RmOut(i)) / 0.2f), 0.15f, 1.15f), a = b.Clock - l.LashAt, far = (tip - hip).magnitude, s = Mathf.Max(open, far / 156f); bool fan = !l.Down && end < 0f; float dn = fan ? OrbLin(age, RmStand(i) - 0.13f, RmStand(i)) : 1f;
                Vector3 bend = Vector3.Lerp(Vector3.forward * 1.1f + V3(0f, 0f, 0f) + o * (i % 2 == 0 ? 0.1f : 0.1f), Vector3.forward + rest * (end >= 0f ? 0.25f : 0.9f), dn), elbow = BmKnee(hip, tip, 62f * s, 100f * s, bend);
                bmHot = a < 0.18f ? AbWhite.WithAlpha(0.5f * (1f - a / 0.18f)) : fan ? AbWhite.WithAlpha(0.5f * (1f - OrbSoft(age, 0.15f, 0.45f))) : cold;
                BmHang("upper", BmBone.Along(hip, elbow - hip, bend), 0f, Mathf.Min(1f, s), s / Mathf.Min(1f, s)); BmHang("elbow", BmBone.Along(elbow, (tip - elbow).normalized + (elbow - hip).normalized, bend), 0f, Mathf.Min(1f, s)); BmHang("blade", BmBone.Along(elbow, tip - elbow, bend), 0f, Mathf.Min(1f, s), s / Mathf.Min(1f, s)); bmHot = cold;
            }
        }

        /// The cocoon broken: its blades thrown wide, spinning, sticking in the floor.
        void RmShards(Player p, RmBody b, float t)
        {
            for (int i = 0; i < RmLegs; i++)
            {
                float g = b.Face + RmAng[i] + 0.3f * (VbRand(i) - 0.5f), v = 190f + 90f * VbRand(i + 9), vz = 150f + 70f * VbRand(i + 4), land = (vz + Mathf.Sqrt(vz * vz + 2f * 620f * 40f)) / 620f, q = Mathf.Min(t, land), gone = OrbSoft(t, land + 0.12f, land + 0.45f); if (gone >= 1f) continue;
                V2 d = V2.FromAngle(g); Vector3 o = V3(d.X, d.Y, 0f), at = o * (14f + v * q) + Vector3.forward * Mathf.Max(3f, 40f + vz * q - 310f * q * q); float turn = 0.6f + Mathf.Lerp(0f, MathX.Tau + 0.35f, q / land); Vector3 x = o * Mathf.Sin(turn) * 0.9f - Vector3.forward * Mathf.Cos(turn);
                BmHang("blade", BmBone.Along(at - x * 50f * (1f - gone) + Vector3.forward * (t >= land ? 34f : 20f) * (q / land), x, o), 0f, 0.9f * (1f - 0.6f * gone), 1f - gone);
            }
        }

        // --- His body -------------------------------------------------------------------------------------------------------------

        static readonly KtClip rmRise = new KtClip("h 0 13 9 24,.08 10 5 14,.14 11 6 14,.26 -2 27 48,.5 0 29 49,.8 13 20 30|l 0 13 -9 24,.08 10 -5 14,.14 11 -6 14,.26 -2 -27 48,.5 0 -29 49,.8 13 -20 30|n 0 14,.1 40,.15 42,.27 -22,.5 -18,.8 8|c 0 4,.1 9,.15 9,.27 0,.8 0|w 0 0|s 0 0"),
            rmHang = new KtClip("h 0 13 9 24,.06 9 5 16,.12 2 24 36,.4 -3 30 40,.58 -6 26 26,.9 4 24 15|l 0 13 -9 24,.06 9 -5 16,.12 2 -24 36,.4 -3 -30 40,.58 -6 -26 26,.9 4 -24 15|n 0 14,.07 46,.13 -20,.4 -24,.58 30,.9 30|c 0 4,.07 8,.13 0,.9 0|w 0 0|s 0 0|R 0 -6 7 0,.1 -6 7 0,.14 -5 6 -2,.9 -9 7 2|L 0 7 -6 0,.1 7 -6 0,.14 -2 -5 -3,.9 -14 -4 4"),
            rmDrop = new KtClip("h 0 12 22 30,.2 8 27 40,.34 6 24 46,.46 21 9 8,.7 20 10 9,1.05 13 12 24|l 0 12 -22 30,.2 8 -27 40,.34 6 -24 46,.46 2 -24 30,.7 0 -22 28,1.05 14 -11 25|n 0 10,.2 -14,.34 -10,.46 46,.7 40,1.05 12|c 0 0,.34 0,.46 13,.7 12,1.05 4|w 0 0|s 0 0|R 0 -6 7 0,.4 -10 8 0,.7 -10 8 0,1.05 -6 7 0|L 0 7 -6 0,.4 10 -8 0,.7 10 -8 0,1.05 7 -6 0");

        void RmPose(Player p, HmBody body, float[] v)
        {
            if (RmLook == null) return; var b = RmOf(p); float now = b.Clock, age = now - b.Born, end = b.Ended > 0f ? now - b.Ended : -1f; if (!b.On && (end < 0f || end > 1.05f)) return;
            var c = end >= 0f ? rmDrop : RmWidow ? rmRise : rmHang; float t = end >= 0f ? end : age, on = end >= 0f ? 1f - OrbSoft(end, 0.85f, 1.05f) : 1f, calm = end >= 0f ? 0f : OrbSoft(age, 0.6f, 0.9f), fast = Mathf.Clamp01(b.Vel.Length / 430f);
            for (int k = 0; k < KtN; k++)
            {
                if (c.T[k] == null) continue; float to = c.At(k, t, v[k]); bool r = k >= KtHand && k < KtHand + 3, l = k >= KtLeft && k < KtLeft + 3;
                if (r || l)  // his hands lead the limbs: thrown out on his side as one goes
                {
                    int q = r ? k - KtHand : k - KtLeft; float s = r ? 1f : -1f, a = now - (r ? b.LashR : b.LashL), go = a < 0.05f ? OrbEase(a, 0f, 0.05f) : 1f - OrbSoft(a, 0.1f, 0.3f); var thrust = RmWidow ? V3(25f, s * 8f, 32f) : V3(24f, s * 15f, 20f);
                    to += calm * (q == 2 ? 2.2f * Mathf.Sin(now * 3.1f + s) : q == 1 ? 1.5f * Mathf.Sin(now * 2.3f + s * 2f) : 0f) - (q == 0 ? 10f * fast * calm : 0f); to = Mathf.Lerp(to, q == 0 ? thrust.x : q == 1 ? thrust.y : thrust.z, go * calm);
                }
                if (k == KtTwist) to += calm * (18f * (1f - OrbSoft(now - b.LashL, 0.05f, 0.3f)) - 18f * (1f - OrbSoft(now - b.LashR, 0.05f, 0.3f)));
                if (k == KtLean) to += calm * 12f * fast; v[k] = Mathf.Lerp(v[k], to, on);
            }
            if (!RmWidow || end >= 0f) body.Feet = 1f;
        }

        // --- The blood ------------------------------------------------------------------------------------------------------------

        bool RmFloor(float t)
        {
            if (RmLook == null) return false;
            foreach (var p in game.Players.Values)
            {
                var b = RmOf(p); if (!b.On && b.Ended < 0f) continue; float now = b.Clock, age = now - b.Born, show = b.On ? OrbSoft(age, 0.5f, 0.9f) : 1f - OrbSoft(now - b.Ended, 0f, 0.2f);
                foreach (var f in b.Fx)
                {
                    float a = now - f.T0; var c = new V2(f.P.x, f.P.y);
                    switch (f.Kind)
                    {
                        case "step": ImSplat(c, (RmWidow ? 9f : 7f) * f.R + 3f * OrbEase(a, 0f, 0.1f), 0.75f * (1f - OrbSoft(a, 0.4f, 1.1f)), f.Seed); break;
                        case "plant": BglFrame(c, 0f, a); VbPool(Vector3.zero, 17f, 0.01f, 1.3f); break;
                        case "pierce": case "nail": case "cut": BglFrame(c, f.Way, a); VbPool(BglV(16f, 0f), 26f, 0.02f, 1.3f); break;
                        case "ram": BglFrame(c, f.Way, a); VbPool(BglV(20f, 0f), 22f, 0.02f, 1.1f); break;
                        case "cast": BglFrame(c, 0f, a); VbPool(Vector3.zero, RmWidow ? 78f : 52f, 0.01f, 1.5f); BglWhirl(c, (RmWidow ? 92f : 64f) * OrbEase(a, 0f, 0.2f) * (1f - OrbSoft(a, 0.8f, 1.4f)), a * 2.2f); break;
                        case "burst": BglFrame(c, 0f, a); VbPool(Vector3.zero, RmWidow ? 105f : 84f, 0.01f, 1.7f); break;
                    }
                }
                VbPlain(); EfBegin(p.Disp); EfDown(); Ellipse(p.Disp, RmWidow ? 46f : 26f, RmWidow ? 40f : 20f, new Rgba(0f, 0f, 0f, 0.38f * show)); foreach (var l in b.Legs) if (l.Down) Ellipse(new V2(l.Tip.x, l.Tip.y), 9f - 0.05f * l.Tip.z, 5f - 0.03f * l.Tip.z, new Rgba(0f, 0f, 0f, 0.4f * show));
                if (p.Id == game.MyId && show > 0.01f) RmMarks(p, b, show); EfUp(); EfEnd();
            }
            return true;
        }

        /// How far a lash reaches, and a mark for each of the three that can go at once.
        void RmMarks(Player p, RmBody b, float show)
        {
            float R = Game.RvLashR; Rgba c = Game.RvBloodHi.WithAlpha(0.22f * show);
            if (RmWidow)  // a web of blood
                for (int i = 0; i < 16; i++)
                {
                    V2 d0 = V2.FromAngle(b.Face * 0f + i * MathX.Tau / 16f), d1 = V2.FromAngle((i + 1) * MathX.Tau / 16f), dm = V2.FromAngle((i + 0.5f) * MathX.Tau / 16f); if (i % 2 == 0) Line(p.Disp + d0 * 52f, p.Disp + d0 * R, 1f, c.WithAlpha(0.13f * show));
                    foreach (float k in new[] { 0.62f, 1f }) { V2 a = p.Disp + d0 * (R * k), q = p.Disp + d1 * (R * k), m = p.Disp + dm * (R * k * 0.945f); Rgba h = c.WithAlpha((k < 1f ? 0.18f : 0.42f) * show); Line(a, m, 1.3f, h); Line(m, q, 1.3f, h); }
                }
            else
                for (int i = 0; i < 32; i++) { float g = i * MathX.Tau / 32f + b.Clock * 0.25f; V2 a = p.Disp + V2.FromAngle(g) * R, q = p.Disp + V2.FromAngle(g + 0.14f) * (R - 7f); Line(a, q, 2f, c.WithAlpha(0.45f * show)); }
            int busy = b.Legs.Count(l => b.Clock - l.LashAt < Game.RvLashTime);
            for (int k = 0; k < Game.RvLashMax; k++) { V2 at = p.Disp + V2.FromAngle(p.Aim + (k - 1) * 0.085f) * (R + 2f); Polygon(at, 5f, 4, p.Aim, new Rgba(0.1f, 0f, 0.02f, show)); Polygon(at, 3.6f, 4, p.Aim, (k < busy ? Game.RvBloodHi : new Rgba(0.25f, 0.03f, 0.07f)).WithAlpha(show)); }
        }

        void RmDraw(bool glow)
        {
            if (RmLook == null || !Ef3D) return;
            foreach (var p in game.Players.Values)
            {
                var b = RmOf(p); if (!b.On && b.Ended < 0f) continue; float now = b.Clock, age = now - b.Born; foreach (var f in b.Fx) RmOne(p, b, f, now - f.T0, glow);
                float end = b.Ended > 0f ? now - b.Ended : -1f;
                if (!glow && end < RmFall)
                    foreach (var l in b.Legs)  // what runs off a point that has been in somebody
                    {
                        float a = now - l.LashAt; if (a < 0.19f || a > 0.34f) continue; VbPlain(); float k = 1f - OrbLin(a, 0.19f, 0.34f); Vector3 q = l.Tip, e = new Vector3(l.At.X, l.At.Y, 18f);
                        EfAir(); VbTube(u => Vector3.Lerp(e, q, u) - Vector3.forward * (26f * (1f - k) * Mathf.Sin(MathX.Pi * u)), u => 3.4f * k * (0.35f + 0.65f * Mathf.Abs(2f * u - 1f)), 14, 7, VbDeep, VbMid); EfEnd();
                    }
                if (!RmWidow && age < 0.62f && age > 0.16f && end < 0f) RmWeb(p, b, age, glow);
                if (glow && b.On && RmWidow) { Vector3 h = new Vector3(p.Disp.X, p.Disp.Y, 0f) + RmOn(RmTrunk(p, b), V3(-19f, 0f, 2f), 0.24f).At(V3(-33f, 0f, 30f)); EfBegin(VbXY(h), h.z); EfPuff(VbXY(h), h.z, 30f, VbGlowC.WithAlpha((0.14f + 0.2f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(now * 7.5f)), 3f)) * OrbSoft(age, 0.3f, 0.5f))); EfEnd(); }
            }
            VbPlain();
        }

        /// Blood drawn out between the blades while they are spread.
        void RmWeb(Player p, RmBody b, float age, bool glow)
        {
            VbPlain(); float k = OrbSoft(age, 0.16f, 0.28f) * (1f - OrbSoft(age, 0.44f, 0.6f)); if (k < 0.02f) return;
            for (int s = 0; s < 2; s++)
                for (int j = 0; j < 4; j++)
                {
                    int i0 = j == 0 ? 0 : (j - 1) * 2 + s, i1 = j == 0 ? 1 : j * 2 + s; if (j == 0 && s == 1) continue; Vector3 h0 = RmHip(p, b, i0), h1 = RmHip(p, b, i1), t0 = b.Legs[i0].Tip, t1 = b.Legs[i1].Tip;
                    for (int r = 0; r < 3; r++)
                    {
                        float w = 0.5f + 0.17f * r; Vector3 a = Vector3.Lerp(h0, t0, w), c = Vector3.Lerp(h1, t1, w), m = Vector3.Lerp(h0, h1, 0.5f); EfAir();
                        if (glow) { Vector3 g = Vector3.Lerp((a + c) * 0.5f, m, 0.15f); EfPuff(VbXY(g), g.z, 24f, VbGlowC.WithAlpha(0.13f * k)); } else VbTube(u => { var q = Vector3.Lerp(a, c, u); return Vector3.Lerp(q, m, 0.12f * Mathf.Sin(MathX.Pi * u)) + Vector3.forward * (1.5f * Mathf.Sin(age * 40f + u * 9f + r)); }, u => (3.6f - 0.7f * r) * k * (0.4f + 1.1f * Mathf.Abs(2f * u - 1f)), 12, 6, VbDeep, VbMid);
                        EfEnd();
                    }
                }
        }

        void RmOne(Player p, RmBody b, RmFx f, float a, bool glow)
        {
            var c = new V2(f.P.x, f.P.y);
            switch (f.Kind)
            {
                case "slash":
                    VbPlain(); vbT = a; VbSheet(f.A, f.B, 0.03f, 0.145f, 0.2f, glow); if (!glow && a > 0.08f) { EfAir(); EfEnd(); } break;
                case "stab":
                    VbPlain(); vbT = a; if (!glow && a < 0.26f) BglWake(f.B, Mathf.Min(a, 0.085f + 0.001f * a), 0.03f, 0.05f, (RmWidow ? 5.5f : 4.5f) * (1f - OrbSoft(a, 0.09f, 0.2f))); break;
                case "pierce":  // driven through: it comes out behind them
                    BglFrame(c, f.Way, a); BglFlash(BglV(0f, 0f, 18f), 46f, 0f, glow); VbCrown(BglV(10f, 0f), 24f, 30f, 0f, glow);
                    for (int i = 0; i < 3; i++) BglJet(BglV(10f, (i - 1) * 7f, 8f), BglV(46f + 12f * i, (i - 1) * 20f), 20f + 12f * (i % 2), 8f, 0f, 0.34f, glow);
                    if (!glow) SvSpray(new Vector3(c.X, c.Y, 20f), f.Way, 0.5f, 210f, a, 12, f.Seed, 3f); break;
                case "nail":
                    BglFrame(c, f.Way, a); BglFlash(BglV(0f, 0f, 14f), 44f, 0f, glow); VbCrown(Vector3.zero, 27f, 40f, 0f, glow); if (!glow) SvSpray(new Vector3(c.X, c.Y, 16f), f.Way, 3.1f, 150f, a, 12, f.Seed, 2.8f); break;
                case "cut":
                    BglFrame(c, f.Way, a); BglFlash(BglV(0f, 0f, 20f), 44f, 0f, glow); VbGash(BglV(-4f, -40f, 30f), BglV(-4f, 40f, 12f), 11f, 0f, 0.17f, glow); if (!glow) { SvSpray(new Vector3(c.X, c.Y, 20f), f.Way + 1.3f, 0.45f, 210f, a, 8, f.Seed, 2.8f); SvSpray(new Vector3(c.X, c.Y, 20f), f.Way, 0.9f, 140f, a, 6, f.Seed + 5, 2.4f); } break;
                case "ram":
                    BglFrame(c, f.Way, a); BglFlash(BglV(0f, 0f, 18f), 52f, 0f, glow); VbCrown(BglV(6f, 0f), 30f, 26f, 0f, glow); if (!glow) SvSpray(new Vector3(c.X, c.Y, 18f), f.Way, 0.9f, 230f, a, 12, f.Seed, 3f); break;
                case "step":
                    BglFrame(c, 0f, a); if (RmWidow) { if (a < 0.3f) BglJet(Vector3.zero, BglV(-7f, 0f), 15f * f.R, 6f, 0f, 0.28f, glow); } else if (a < 0.3f) BglJet(Vector3.zero, BglV(-10f, 0f), 24f * f.R, 4.5f, 0f, 0.28f, glow); if (!glow) SvSpray(new Vector3(c.X, c.Y, 2f), f.Way + MathX.Pi, 1f, 90f * f.R, a, 3, f.Seed, 2f); break;
                case "plant":
                    BglFrame(c, 0f, a); VbCrown(Vector3.zero, 20f, 28f, 0f, glow); BglFlash(BglV(0f, 0f, 6f), 30f, 0f, glow); if (!glow) SvSpray(new Vector3(c.X, c.Y, 3f), 0f, 3.1f, 110f, a, 7, f.Seed, 2.4f); break;
                case "cast":
                    BglFrame(c, 0f, a); VbDraw(BglV(0f, 0f, 10f), 110f, Mathf.Clamp01(a / 0.12f), glow);
                    if (RmWidow) { VbCrown(Vector3.zero, 62f, 74f, 0.1f, glow); VbCrown(Vector3.zero, 36f, 104f, 0.15f, glow); BglFlash(BglV(0f, 0f, 20f), 90f, 0.1f, glow); for (int i = 0; i < 8; i++) BglJet(BglRound(i * MathX.Tau / 8f + 0.3f, 40f), BglRound(i * MathX.Tau / 8f + 0.3f, 46f), 50f + 36f * VbRand(i), 9f, 0.1f + 0.02f * (i % 4), 0.5f, glow); }
                    else { BglFlash(BglV(0f, 0f, 46f), 100f, 0.09f, glow); VbCrown(Vector3.zero, 44f, 50f, 0.1f, glow); for (int i = 0; i < 7; i++) BglJet(BglV(-4f, 0f, 30f), BglV((i - 3) * 34f, -12f), 60f + 30f * VbRand(i), 8f, 0.09f + 0.01f * (i % 3), 0.45f, glow); } break;
                case "burst":
                    BglFrame(c, 0f, a); BglFlash(BglV(0f, 0f, 26f), 110f, 0f, glow); VbCrown(Vector3.zero, 82f, 78f, 0f, glow); VbCrown(Vector3.zero, 46f, 112f, 0.03f, glow); for (int i = 0; i < 10; i++) BglJet(BglRound(i * MathX.Tau / 10f, 30f), BglRound(i * MathX.Tau / 10f, 74f), 52f + 44f * VbRand(i + 3), 10f, 0.01f * (i % 3), 0.55f, glow);
                    if (!glow) SvSpray(new Vector3(c.X, c.Y, 34f), 0f, 3.14f, 260f, a, 34, f.Seed, 3.8f); break;
            }
        }
    }
}
