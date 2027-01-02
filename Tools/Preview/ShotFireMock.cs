using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// MOCKUP (preview only): Flame Wall's rework (Docs/FlameWallRework.md), cast by the real figure at real enemies who walk and shoot. firemock.sh runs it: FWCLIP=<look>,<every>[,<from>,<to>].
// `curtain` Firebreak: the floor torn open across the aim and a tall curtain of fire out of it; `serpent` Fire Serpent: a serpent of magma coiled round the spot; `today` the one in the game.
// The curtain's rules are acted here (what it stops, who it burns); the serpent's are the zone's own, its bites acted. The serpent's model: Tools/Blender/flamewall_looks.py.
static partial class Shot {
  static bool FireWallClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("FWCLIP"); if (env == null) return false;
    var inv = System.Globalization.CultureInfo.InvariantCulture; Func<string, float, float> num = (k, d) => { var v = Environment.GetEnvironmentVariable(k); return v == null ? d : float.Parse(v, inv); };
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance, stat = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
    var q = env.Split(','); string look = q[0]; int every = q.Length > 1 ? int.Parse(q[1]) : 2, from = q.Length > 2 ? int.Parse(q[2]) : 0, len = q.Length > 3 ? int.Parse(q[3]) : 400, n = 0;
    if (File.Exists("fire/FireSerpent.bytes")) ((System.Collections.IDictionary)typeof(BmModel).GetField("loaded", stat).GetValue(null))["FireSerpent"] = Activator.CreateInstance(typeof(BmModel), inst, null, new object[] { File.ReadAllBytes("fire/FireSerpent.bytes") }, null);
    var g = host.Game; g.Bot = false; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    V2 home = new V2(600f, 520f); float aim = num("FWAIM", -0.72f); V2 dir = V2.FromAngle(aim), side = dir.Orthogonal(), spot = home + dir * (look == "curtain" ? 150f : 190f);
    foreach (var p in g.Players.Values) { p.DevGod = true; if (p != me) p.Pos = p.Disp = new V2(150f, 820f); }
    me.Kit = Kit.Elementalist; me.Role = Role.Tank; me.Stats = new Stats(); me.Def = Defs.Get(Role.Tank); me.Weapon = Defs.Weapon(Role.Tank, Kit.Elementalist, 0); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = aim; me.MasteryXp.Clear();
    foreach (var s in me.Slots) s.Id = AbilityId.None; me.Slots[0].Id = AbilityId.FlameWall; me.Slots[0].Charges = 1; me.Slots[0].Timer = 0f;
    Func<EnemyType, V2, float, Enemy> put = (type, at, hp) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, home + dir * at.X + side * at.Y, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Hp = e.MaxHp = hp; e.Disp = e.Pos; return e; };
    var walkers = new List<Enemy> { put(EnemyType.Grunt, new V2(330f, -70f), 75f), put(EnemyType.Grunt, new V2(370f, 30f), 75f), put(EnemyType.Grunt, new V2(440f, 84f), 75f), put(EnemyType.Grunt, new V2(470f, -30f), 75f), put(EnemyType.Brute, new V2(430f, -112f), 420f), put(EnemyType.Grunt, new V2(560f, 50f), 75f), put(EnemyType.Grunt, new V2(590f, -84f), 75f) };
    var guns = new List<Enemy> { put(EnemyType.Spitter, new V2(345f, -150f), 1e6f), put(EnemyType.Spitter, new V2(385f, 130f), 1e6f), put(EnemyType.Spitter, new V2(420f, -8f), 1e6f) }; var posts = guns.Select(e => e.Pos).ToList();
    var all = walkers.Concat(guns).ToList();
    if (look != "today") { ArenaApp.FwLook = look; ArenaApp.FwFrom = home; ArenaApp.FwWay = aim; ArenaApp.FwBody(look); }
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(-400f, 360f, 0f); set("aimLine", false); var steps = new List<string>();
    var cast = typeof(Game).GetMethod("HostAbility", inst, null, new[] { typeof(int), typeof(int), typeof(V2), typeof(bool) }, null); var shoot = typeof(Game).GetMethod("SpawnBullet", inst); var knock = typeof(Game).GetMethod("KnockEnemy", inst);
    const int At = 20; Zone wall = null; var flying = new Dictionary<int, V2>(); var crossed = new HashSet<Enemy>(); float biteNext = 1.25f; Enemy prey = null; float zoom = num("FWZOOM", 2.25f), shake = 0f; var rng = new System.Random(7); Graphics.Card = (m, x, y, z) => { };
    for (int i = -40; i < len; i++) {
      float age = (i - At) / 60f; g.State = MatchState.Fighting; me.Hp = me.MaxHp; me.Pos = home; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear();
      foreach (int k in g.Enemies.Keys.ToList()) if (!all.Contains(g.Enemies[k])) g.Enemies.Remove(k);
      foreach (var e in all) e.FireT = 99f; for (int k = 0; k < guns.Count; k++) { guns[k].Pos = posts[k]; guns[k].Speed = 0f; guns[k].Hp = guns[k].MaxHp; } if (i < 0) foreach (var e in walkers) e.Pos = e.Disp;
      if (i == At) { cast.Invoke(g, new object[] { me.Id, 0, spot, false }); wall = g.Zones.Values.First(z => z.Kind == ZoneKind.FlameWall); if (look != "today") { g.Effects.RemoveAll(f => f.Kind == FxKind.Ring); wall.Duration += ArenaApp.FwAfter; wall.T += ArenaApp.FwAfter; if (look == "curtain") { wall.BlockHp = 0f; wall.Radius = 1f; wall.DmgMult = 0f; } } }
      if (age > -0.25f && age < 4.7f && i % 11 == 0) { int k = (i / 11 % 3 + 3) % 3; V2 a = guns[k].Pos; shoot.Invoke(g, new object[] { (byte)10, a, (home + side * ((float)rng.NextDouble() * 60f - 30f) - a).Normalized() * 270f, 0f, 9f, 8f, -1, false, 0f }); }
      flying.Clear(); foreach (var b in g.Bullets.Values) flying[b.Id] = b.Pos;
      host.Poll(); g.FixedStep(1f / 60f, new PlayerInput { AimAt = home + dir * 230f }); g.Update(1f / 60f); me.Pos = me.Disp = home; me.Flash = 0f; me.Aim = aim;
      if (look == "curtain" && age > 0.38f && age < 5f) {
        foreach (var b in g.Bullets.Values.Where(b => Defs.IsEnemyShot(b.Kind)).ToList()) if (ArenaApp.FwOnCurtain(b.Pos, 9f, out float u)) { g.Bullets.Remove(b.Id); ArenaApp.FwHits.Add(new ArenaApp.FwHit { T = age, U = u, P = b.Pos }); }
        foreach (var e in walkers) if (e.Hp > 0f && ArenaApp.FwOnCurtain(e.Pos, 12f, out float u) && crossed.Add(e)) { e.Hp = Math.Max(1f, e.Hp - 45f); e.Flash = 0.1f; e.BurnT = 3f; e.BurnDps = 15f; e.BurnBy = me.Id; ArenaApp.FwHits.Add(new ArenaApp.FwHit { T = age, U = u, P = e.Pos, Foe = true }); }
      }
      if (look == "serpent" && age > 0.3f && age < 5f) {
        foreach (var b in flying) if (!g.Bullets.ContainsKey(b.Key) && Mathf.Abs(b.Value.DistanceTo(spot) - 90f) < 26f) ArenaApp.FwHits.Add(new ArenaApp.FwHit { T = age, P = b.Value });
        if (age > biteNext && age < 4f) { V2 h = ArenaApp.FwHeadAt(spot, 90f, age + 0.12f); prey = walkers.Where(e => e.Hp > 0f && g.Enemies.ContainsKey(e.Id) && e.Pos.DistanceTo(h) < 118f).OrderBy(e => e.Pos.DistanceTo(h)).FirstOrDefault(); if (prey != null) { ArenaApp.FwBites.Add(new ArenaApp.FwHit { T = age, P = prey.Pos }); biteNext = age + 0.75f; } }
        var bite = ArenaApp.FwBites.LastOrDefault(); if (prey != null && bite != null) { if (age < bite.T + 0.16f) bite.P = prey.Pos; else { V2 o = (prey.Pos - spot).Normalized(); prey.Hp -= 40f; prey.Flash = 0.12f; prey.BurnT = 2f; prey.BurnDps = 12f; prey.BurnBy = me.Id; knock.Invoke(g, new object[] { prey, o * (prey.Type == EnemyType.Brute ? 8f : 60f) }); shake = 3f; prey = null; } }
      }
      if (look != "today" && wall != null && age >= 5f) wall.BlockHp = 0f;
      if (look != "today") foreach (float s in ArenaApp.FwThumps(look)) if (age >= s && age < s + 1f / 60f) shake = 9f;
      shake *= 0.87f; Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      set("camZoom", zoom); set("camFocus", home + dir * num("FWCAM", 128f) + new V2(0f, num("FWCAMY", -14f)) + new V2(Mathf.Sin(i * 2.1f), Mathf.Cos(i * 2.9f)) * (shake * 0.5f)); set("tdLean", V2.Zero); set("trauma", 0f);
      if (i == from) Graphics.Card = null;
      if (i >= from && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(Environment.GetEnvironmentVariable("FWLABEL") == "1" ? age.ToString("0.00", inv) : ""); }
      else { if (i > from) Graphics.Card = (m, x, y, z) => { }; frame(); if (i > from) Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    public partial class ArenaApp
    {
        public sealed class FwHit { public float T, U; public V2 P; public bool Foe; }
        public static string FwLook; public static V2 FwFrom; public static float FwWay;                  // which, where its caster stands and the way it faces
        public static readonly List<FwHit> FwHits = new List<FwHit>(), FwBites = new List<FwHit>();          // shots stopped and enemies come through; the serpent's bites
        public const float FwLive = 5f, FwAfter = 1.1f;                                                     // s it stands, s it takes to go out

        /// The body: a cast of its own in place of today's (SpellClips.cs's letters; the gun stays in the right hand).
        public static void FwBody(string look)
        {
            CmCasts[AbilityId.FlameWall] = new CmSpell(CmEl.Fire, look == "curtain"
                // wound up low on its left, the palm dragged right across the floor, and the whole wall heaved up with it
                ? "l 0 14 -14 20,.1 -2 -27 13,.16 4 -25 6,.34 25 -4 5,.42 22 2 8,.58 13 -9 56,.68 9 -12 62,1.05 9 -12 60,1.4 14 -14 24|h 0 8 14 22,.16 8 13 24,.34 -5 21 21,.58 -6 23 27,1.05 -5 22 26,1.4 8 14 22|B 0 0 2,.1 0 2,.34 0 2,.46 0 0,1.05 0 0,1.4 0 2"
                + "|w 0 -10,.12 -46,.18 -44,.34 32,.44 30,.58 -6,1.05 -8,1.4 -4|n 0 8,.12 26,.34 42,.44 38,.58 -14,1.05 -11,1.4 5|c 0 3,.12 10,.34 12.5,.44 11,.58 -1,1.05 0,1.4 2|g 0 0,.3 -8,.58 20,1.05 16,1.4 0|s .12 -8,.34 7,.58 0|u .46 0,.56 7,.68 0"
                + "|R 0 -5 7,.12 -8 8,.34 -13 9,.58 -8 8,1.4 -5 7|L 0 6 -6,.12 8 -8,.34 13 -7,.58 7 -7,1.4 6 -6|E 0 .4,.06 1,1.1 1,1.4 0"
                // the fist thrown up, driven into the floor, then the hand winding the serpent up out of it and shut round it
                : "l 0 14 -14 20,.1 2 -14 56,.17 4 -13 58,.27 20 -5 3,.48 20 -5 4,.66 20 -15 30,.8 22 -4 42,.92 18 -18 50,1.04 20 -5 56,1.16 15 -16 60,1.28 17 -9 58,1.6 16 -11 52,1.9 14 -14 24|h 0 8 14 22,.15 0 20 30,.27 -5 21 20,.7 -3 21 23,1.6 2 18 23,1.9 8 14 22"
                + "|B 0 0 2,.1 0 -1,.48 0 -1,.62 0 0,1.16 0 0,1.26 0 -1,1.9 0 2|w 0 -8,.14 -22,.27 24,.48 22,.72 4,.92 -12,1.1 6,1.28 -6,1.9 -4|n 0 8,.14 -14,.27 46,.48 43,.72 8,1.1 -6,1.28 6,1.9 5|c 0 3,.07 9,.15 0,.27 13,.48 12.5,.72 4,1.1 1,1.28 4,1.9 2"
                + "|g 0 0,.14 18,.27 -10,.8 10,1.2 16,1.9 0|u .06 0,.16 13,.27 0|R 0 -5 7,.14 -7 7,.27 -11 9,.6 -9 8,1.9 -5 7|L 0 6 -6,.14 5 -7,.27 9 -9,.6 9 -7,1.9 6 -6|E 0 .4,.06 1,1.5 1,1.9 0");
        }
        public static float[] FwThumps(string look) => look == "curtain" ? new[] { 0.16f, 0.46f } : new[] { 0.27f, FwLive - 0.3f };

        /// FwLook's drawing in place of the ring (WorldEnemies.cs, firemock.sh's copy). False: today's.
        bool FwDraw(Zone z, float t)
        {
            if (FwLook == null) return false;
            float age = z.Duration - z.T; if (FwLook == "curtain") FwCurtain(age, t); else FwSerpent(z, age, t); return true;
        }
        /// Its light on the arena (LightingLook.cs, the same).
        bool FwLight(Zone z, float t)
        {
            if (FwLook == null || z.Kind != ZoneKind.FlameWall) return false;
            float age = z.Duration - z.T, on = Mathf.Clamp01((age - 0.3f) / 0.25f) * Mathf.Clamp01((FwLive + 0.4f - age) / 0.6f), flick = 0.88f + 0.08f * Mathf.Sin(t * 17f) + 0.04f * Mathf.Sin(t * 31f);
            if (FwLook == "curtain") for (int i = 0; i < 3; i++) AddLight(FwAt(0.18f + 0.32f * i), 165f, FireLightA * 0.72f * flick * on, FireLight); else AddLight(z.Pos, 225f, FireLightA * flick * on, FireLight);
            return true;
        }

        static float FwS(float a, float b, float x) { float u = Mathf.Clamp01((x - a) / (b - a)); return u * u * (3f - 2f * u); }
        static float FwNoise(float x, float y)
        {
            int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y); float u = x - i, v = y - j; u = u * u * (3f - 2f * u); v = v * v * (3f - 2f * v);
            return Mathf.Lerp(Mathf.Lerp(Hash01(i, j), Hash01(i + 1, j), u), Mathf.Lerp(Hash01(i, j + 1), Hash01(i + 1, j + 1), u), v);
        }

        // ---- Firebreak: a curtain of fire across the aim ---------------------------------------------------------------------------------------

        const float FwBow = 300f, FwOpen = 1.03f, FwHigh = 112f, FwWide = FwBow * FwOpen;  // (its bow round the caster, how much of that circle, how tall, how long)
        static V2 FwMid => FwFrom + V2.FromAngle(FwWay) * (150f - FwBow);
        static V2 FwAt(float u) => FwMid + V2.FromAngle(FwWay + (u - 0.5f) * FwOpen) * FwBow;
        static V2 FwOut(float u) => V2.FromAngle(FwWay + (u - 0.5f) * FwOpen);
        /// Is that place on it, within `near`? `u`: how far along.
        public static bool FwOnCurtain(V2 p, float near, out float u)
        {
            V2 d = p - FwMid; float a = d.Angle - FwWay; while (a > MathX.Pi) a -= MathX.Tau; while (a < -MathX.Pi) a += MathX.Tau;
            u = a / FwOpen + 0.5f; return u > 0f && u < 1f && Mathf.Abs(d.Length - FwBow) < near;
        }
        /// When the hand has torn the floor open that far along.
        static float FwTorn(float u) => 0.15f + 0.2f * u;
        /// How tall it stands at `u` (1: all of it): up with the heave, over and back; going out from its ends in.
        static float FwTall(float u, float age)
        {
            float q = (age - 0.43f - 0.1f * u) / 0.2f; if (q <= 0f) return 0.13f * FwS(0f, 0.08f, age - FwTorn(u));
            float up = q < 1f ? 1.28f * (1f - (1f - q) * (1f - q)) : 1f + 0.28f * Mathf.Exp(-3.4f * (q - 1f)) * Mathf.Cos(3.1f * (q - 1f)), end = 0.5f + 0.5f * FwS(0f, 0.11f, Mathf.Min(u, 1f - u));
            return Mathf.Max(0.13f, up) * end * (1f - FwS(FwLive - 0.35f + 1.1f * Mathf.Min(u, 1f - u), FwLive + 0.2f + 1.1f * Mathf.Min(u, 1f - u), age));
        }

        void FwCurtain(float age, float t)
        {
            const int N = 62, M = 15; float cool = FwS(FwLive, FwLive + FwAfter, age); V2 mid = FwAt(0.5f);
            // the floor: scorched, its glow, the tear
            EfBegin(mid); EfDown();
            for (int i = 0; i < 16; i++) { float u = (i + 0.5f) / 16f, on = FwS(0f, 0.1f, age - FwTorn(u)); if (on <= 0f) continue; FanGradient(FwAt(u), 62f, new Rgba(0.05f, 0.03f, 0.025f, 0.34f * on * (1f - 0.75f * cool)), new Rgba(0.05f, 0.03f, 0.025f, 0f), 22); }
            for (int i = 0; i < 11; i++) { float u = (i + 0.5f) / 11f, on = FwS(0f, 0.1f, age - FwTorn(u)) * (0.45f + 0.55f * FwTall(u, age)) * (1f - cool); if (on > 0.01f) FanGradient(FwAt(u), 120f, new Rgba(1f, 0.4f, 0.08f, 0.17f * on), new Rgba(1f, 0.35f, 0.05f, 0f), 26); }
            for (int k = 0; k < 4; k++)
            {
                float w = k == 0 ? 17f : k == 1 ? 11f : k == 2 ? 6.5f : 3f; Rgba c = k == 0 ? new Rgba(0.04f, 0.02f, 0.02f, 0.95f) : FlHeat((k == 1 ? 0.42f : k == 2 ? 0.7f : 0.98f) * (1f - 0.85f * cool), k == 3 ? 1f - cool : 1f - 0.6f * cool); V2 was = V2.Zero;
                for (int i = 0; i <= 40; i++) { float u = i / 40f, on = FwS(0f, 0.07f, age - FwTorn(u)), thin = Mathf.Sqrt(Mathf.Clamp01(7f * Mathf.Min(u, 1f - u))); V2 p = FwAt(u) + FwOut(u) * (4.5f * EfNoise(i * 3 + 1)); if (i > 0 && on > 0f) Line(was, p, w * on * thin * (0.8f + 0.35f * Hash01(i, 5)), c); was = p; }
            }
            for (int i = 0; i < 26; i++)  // cracks running off it
            {
                float u = (i + 0.3f + 0.5f * Hash01(i, 1)) / 26f, on = FwS(0.02f, 0.2f, age - FwTorn(u)); if (on <= 0f) continue; V2 p = FwAt(u), o = (FwOut(u) * (i % 2 == 0 ? 1f : -1f) + FwOut(u).Orthogonal() * (0.9f * EfNoise(i * 7))).Normalized(); float l = (15f + 24f * Hash01(i, 2)) * on;
                for (int k = 1; k <= 3; k++) { V2 n = p + (o + o.Orthogonal() * (0.5f * EfNoise(i * 11 + k))) * (l / 3f); Line(p, n, 4.2f - k, new Rgba(0.04f, 0.02f, 0.02f, 0.9f)); Line(p, n, (4.2f - k) * 0.5f, FlHeat(0.75f - 0.13f * k, 1f - cool)); p = n; }
            }
            EfUp(); EfEnd();
            for (int i = 0; i < 34; i++)  // broken floor pushed up along both lips
            {
                float u = (i + 0.6f * Hash01(i, 3)) / 34f, on = FwS(0f, 0.1f, age - FwTorn(u)) * (1f - FwS(FwLive + 0.6f, FwLive + FwAfter, age)), s = (4.5f + 6f * Hash01(i, 4)) * on; if (s < 0.5f) continue;
                V2 o = FwOut(u) * (i % 2 == 0 ? 1f : -1f), p = FwAt(u) + o * (8f + 3f * Hash01(i, 6)); Rgba lit = MtDark.Mix(MtFire, 0.75f * (1f - cool));
                EfCrystal(EfV(p - o * (s * 0.5f), 0f), EfV(p + o * (s * 1.1f), s * (1.2f + 0.9f * Hash01(i, 7))), s * 1.1f, lit, MtCrust.Mix(MtLite, 0.5f * Hash01(i, 8)), 0.5f, 0.95f, 0.1f, 5);
            }
            // the sheets of fire: the far one, the near one, and a low hot one at the foot
            EfBegin(mid);
            for (int layer = 0; layer < 3; layer++)
            {
                float off = layer == 0 ? 8f : layer == 1 ? -5f : -9f, high = FwHigh * (layer == 0 ? 1.12f : layer == 1 ? 0.94f : 0.42f); var was = new Vector3[M + 1]; var ink = new Color[M + 1];
                for (int i = 0; i <= N; i++)
                {
                    float u = i / (float)N, x = u * FwWide, tall = FwTall(u, age), flare = 0f, hot = 0f;
                    foreach (var h in FwHits) { float a = age - h.T; if (a < 0f || a > 0.7f) continue; float dx = (u - h.U) * FwWide / (h.Foe ? 30f : 21f), k = Mathf.Exp(-dx * dx) * (a < 0.08f ? a / 0.08f : 1f - (a - 0.08f) / 0.62f); flare += (h.Foe ? 0.36f : 0.5f) * k; hot += 0.45f * k; }
                    float H = high * tall * (1f + Mathf.Min(0.75f, flare)) * (0.86f + 0.3f * FwNoise(x / 34f + layer * 9f, t * 1.7f)); V2 foot = FwAt(u) + FwOut(u) * off; EfSliceAt(foot); var row = new Vector3[M + 1]; var now = new Color[M + 1];
                    for (int j = 0; j <= M; j++)
                    {
                        float v = j / (float)M, zz = v * H, n = 0.62f * FwNoise(x / 19f + layer * 17f, zz / 30f - t * 3.4f) + 0.38f * FwNoise(x / 9f - layer * 5f, zz / 15f - t * 6.1f), side = (FwNoise(x / 40f, zz / 42f - t * 2.3f) - 0.5f) * 30f * v;
                        float heat = (layer == 2 ? 1.12f : layer == 1 ? 1.02f : 0.86f) - 0.86f * v + (n - 0.5f) * (0.75f + 0.95f * v) + hot * (1f - v), a = FwS(0.13f, 0.36f, heat) * (1f - FwS(0.9f, 1f, v)) * (layer == 0 ? 0.95f : layer == 1 ? 0.8f : 0.85f) * FwS(0f, 0.02f, Mathf.Min(u, 1f - u));
                        row[j] = EfCam(EfV(foot + FwOut(u).Orthogonal() * side + FwOut(u) * (7f * (n - 0.5f) * v), zz)); now[j] = EfInk(FlHeat(heat * (layer == 0 ? 0.78f : 0.97f), a * Mathf.Clamp01(H / 6f)));
                    }
                    if (i > 0) for (int j = 0; j < M; j++) EfQuadCam(was[j], row[j], row[j + 1], was[j + 1], ink[j], now[j], now[j + 1], ink[j + 1]);
                    was = row; ink = now;
                }
            }
            EfEnd();
            for (int i = 0; i < 17; i++)  // tongues leaping off the top of it
            {
                float u = (i + 0.5f) / 17f, rate = 1.25f + 0.5f * Hash01(i, 9), k = t * rate + Hash01(i, 10), f = k - Mathf.Floor(k), tall = FwTall(u, age); if (tall < 0.35f) continue; int s = i * 31 + (int)Mathf.Floor(k); u = Mathf.Clamp01(u + 0.05f * EfNoise(s)); V2 p = FwAt(u);
                Vector3 lo = EfV(p, FwHigh * tall * (0.42f + 0.55f * f)), hi = lo + new Vector3(10f * EfNoise(s + 3), 0f, (30f + 26f * Hash01(s, 2)) * (1f - 0.5f * f)); EfSolidAt(p); EfTongue(EfCam(lo), EfCam(hi) - EfCam(lo), (13f + 9f * Hash01(s, 4)) * (1f - 0.55f * f), 0.3f * EfNoise(s + 5), 0.8f - 0.35f * f, Mathf.Min(1f, 4f * f) * (1f - f * f), t, i); EfSolidDone();
            }
            for (int i = 0; i < 9; i++) { float k = t * 0.62f + Hash01(i, 11), f = k - Mathf.Floor(k), u = (i + 0.5f) / 9f, tall = FwTall(u, age); if (tall > 0.3f) EfPuff(FwAt(u) + new V2(9f * Mathf.Sin(k * 3f), 0f), FwHigh * tall * (0.95f + 0.55f * f), 11f + 17f * f, new Rgba(0.1f, 0.075f, 0.07f, 0.3f * Mathf.Min(1f, 3f * f) * (1f - f))); }
            for (int i = 0; i < 58; i++)  // embers
            {
                float k = t * (0.7f + 0.5f * Hash01(i, 12)) + Hash01(i, 13), f = k - Mathf.Floor(k), u = Hash01(i, 14 + (int)k), tall = FwTall(u, age); if (tall < 0.3f) continue; V2 p = FwAt(u) + FwOut(u) * (26f * EfNoise(i * 5 + (int)k) * (0.3f + f)) + FwOut(u).Orthogonal() * (11f * Mathf.Sin(k * 7f)); float z = 12f + 150f * f * (0.6f + 0.6f * Hash01(i, 15));
                EfStick(EfV(p, z), EfV(p + new V2(2f * Mathf.Cos(k * 7f), 0f), z + 5f), 0.8f, 2f * (1f - f), MtFire.WithAlpha(0.9f * (1f - f)), MtGold.Mix(MtWhite, 0.5f).WithAlpha(1f - f * f));
            }
            if (age > 0.1f && age < 0.42f)  // the tear running with its hand
            {
                float u = Mathf.Clamp01((age - 0.15f) / 0.2f); V2 p = FwAt(u); EfPuff(p, 8f, 26f, MtFire.WithAlpha(0.5f)); EfPuff(p, 8f, 12f, MtWhite.WithAlpha(0.9f));
                for (int i = 0; i < 16; i++) { float a = Hash01(i, 21 + (int)(age * 60f)); V2 d = (FwOut(u).Orthogonal() * -1f + V2.FromAngle(a * 6.3f) * 0.8f).Normalized(); float l = 10f + 30f * Hash01(i, 22 + (int)(age * 60f)); MtSpark(EfV(p + d * l, 6f + l * 0.7f), new Vector3(d.X * 9f, d.Y * 9f, 6f), 2.4f, 0.9f); }
            }
            float rise = age - 0.46f; if (rise > 0f && rise < 0.55f)  // the blast of it coming up
            {
                float k = rise / 0.55f; EfBegin(mid); for (int s = 0; s < 2; s++) { float r = FwBow + (s == 0 ? 1f : -1f) * 70f * (1f - (1f - k) * (1f - k)); EfWave(FwMid, r, 26f * (1f - k), MtGold.WithAlpha(0.6f * (1f - k)), 36, FwWay - FwOpen / 2f, FwOpen, s == 0 ? 0.4f : -0.4f); } EfEnd();
                for (int i = 0; i < 20; i++) { float u = (i + 0.5f) / 20f; V2 p = FwAt(u) + FwOut(u) * ((i % 2 == 0 ? 1f : -1f) * (12f + 42f * k)); EfBillow(EfV(p, 8f + 20f * k), 9f + 15f * k, 0.95f - 1.15f * k, 0.75f * (1f - k), t, i); }
                for (int i = 0; i < 20; i++) { float u = Hash01(i, 31), vz = 190f + 190f * Hash01(i, 32), z = vz * rise - 340f * rise * rise, go = 110f * EfNoise(i * 13); if (z < 0f) continue; MtSpark(EfV(FwAt(u) + FwOut(u) * (go * rise), z), new Vector3(0f, 0f, (vz - 680f * rise) * 0.05f), 3.4f, 1f - k); }
            }
            foreach (var h in FwHits) FwBurst(h, FwOut(h.U), age, t);
        }

        /// A shot burnt up in the fire, or an enemy come through it.
        void FwBurst(FwHit h, V2 o, float age, float t)
        {
            float a = age - h.T; if (a < 0f || a > 0.5f) return; int s = (int)(h.T * 977f); float k = a / 0.5f, big = h.Foe ? 1.6f : 1f, z = 22f; V2 to = h.Foe ? o * -1f : o;
            if (a < 0.14f) { float f = 1f - a / 0.14f; EfPuff(h.P, z, 24f * big, MtWhite.WithAlpha(0.95f * f)); EfPuff(h.P, z, 42f * big, MtGold.WithAlpha(0.5f * f)); }
            for (int i = 0; i < (h.Foe ? 7 : 4); i++) { V2 d = (to + to.Orthogonal() * (0.8f * EfNoise(s + i))).Normalized(); EfBillow(EfV(h.P + d * (38f * big * (1f - (1f - k) * (1f - k)) * (0.5f + 0.5f * Hash01(s, i))), z + 16f * k), (7f + 9f * k) * big, 1.05f - 1.3f * k, 0.9f * (1f - k), t, s + i); }
            for (int i = 0; i < 12; i++) { V2 d = (to + to.Orthogonal() * (1.5f * EfNoise(s + i * 3))).Normalized(); float v = (90f + 150f * Hash01(s + i, 2)) * big, vz = 50f + 130f * Hash01(s + i, 3), zz = z + vz * a - 260f * a * a; if (zz > 0f) MtSpark(EfV(h.P + d * (v * a), zz), new Vector3(d.X * v, d.Y * v, vz - 520f * a) * 0.045f, 2.6f, 1f - k); }
        }

        // ---- The Fire Serpent ------------------------------------------------------------------------------------------------------------------

        const float SvLong = 1330f, SvOut = 0.28f, SvGlide = 165f, SvDive = 210f;  // (its length; when its head breaks out; px a second it glides; its way back down)
        const int SvN = 122;
        static float SvHole => FwWay + MathX.Pi + 0.75f;  // (where on the ring it comes up)
        /// How far its head has gone, from the hole.
        static float SvGone(float age)
        {
            float a = age - SvOut; if (a <= 0f) return 0f; float u = Mathf.Min(1f, a / 1.15f), d = (SvLong - 120f) * (1f - Mathf.Pow(1f - u, 1.6f)) + SvGlide * a, e = age - SvTurn;
            return e <= 0f ? d : d + (SvLong + SvDive + 60f) * Mathf.Pow(Mathf.Clamp01(e / 0.9f), 1.5f);
        }
        const float SvTurn = FwLive - 0.6f;  // (when it starts to go)
        public static V2 FwHeadAt(V2 c, float R, float age) => c + V2.FromAngle(SvHole + SvGone(age) / R) * R;

        void FwSerpent(Zone z, float age, float t)
        {
            V2 c = z.Pos, hole = c + V2.FromAngle(SvHole) * z.Radius; float R = z.Radius, gone = SvGone(age), end = SvGone(SvTurn), live = FwS(0.3f, 0.9f, age) * (1f - FwS(FwLive, FwLive + FwAfter, age)), cool = FwS(FwLive, FwLive + FwAfter, age);
            // the floor inside its coils: burnt, cracked, glowing
            EfBegin(c); EfDown(); float spread = FwS(0.3f, 1.1f, age);
            FanGradient(c, (R + 34f) * spread, new Rgba(0.06f, 0.03f, 0.03f, 0.8f * (1f - 0.8f * cool) * spread), new Rgba(0.05f, 0.03f, 0.03f, 0f), 44); FanGradient(c, (R + 62f) * spread, new Rgba(1f, 0.36f, 0.06f, 0.34f * live), new Rgba(1f, 0.3f, 0.05f, 0f), 44);
            for (int i = 0; i < 15; i++)
            {
                float g = i * 2.4f, on = FwS(0.3f + 0.03f * i, 0.75f + 0.03f * i, age); if (on <= 0f) continue; V2 p = c + V2.FromAngle(g) * (8f + 10f * Hash01(i, 41)); float beat = 0.72f + 0.28f * Mathf.Sin(t * 5f + i);
                for (int k = 1; k <= 5; k++) { V2 nx = p + V2.FromAngle(g + 0.75f * EfNoise(i * 17 + k)) * (R * 0.19f * on); Line(p, nx, 7.5f - 1.1f * k, FlHeat(0.34f * beat, 0.9f * (1f - cool))); Line(p, nx, 3.6f - 0.55f * k, FlHeat(0.9f * beat, 1f - cool)); p = nx; }
            }
            FanGradient(hole, 30f, new Rgba(0.02f, 0.01f, 0.01f, 0.95f * FwS(0.24f, 0.3f, age)), new Rgba(0.1f, 0.03f, 0.02f, 0f), 24); FanGradient(hole, 15f, FlHeat(0.9f, 0.9f * live), FlHeat(0.5f, 0f), 20); EfUp(); EfEnd();
            if (age > SvOut - 0.02f) MtHit(hole, 62f, age - SvOut + 0.02f, 5, 0.75f);
            for (int i = 0; i < 8; i++) { float on = FwS(SvOut, SvOut + 0.1f, age) * (1f - cool), s = (7f + 5f * Hash01(i, 42)) * on; if (s < 0.5f) continue; V2 o = V2.FromAngle(i * MathX.Tau / 8f), p = hole + o * 20f; EfCrystal(EfV(p - o * 3f, 0f), EfV(p + o * (s * 0.8f), s * 1.5f), s * 0.95f, MtDark.Mix(MtFire, 0.8f), MtCrust, 0.5f, 0.95f, 0.1f, 5); }
            for (int i = 0; i < 10; i++) { float g = i * 2.4f, r = R * (0.16f + 0.065f * i), h = (16f + 15f * Hash01(i, 43)) * live; if (h > 3f) EfFire(c + V2.FromAngle(g) * r, 0f, 13f, h * (0.8f + 0.3f * Mathf.Sin(t * 6f + i)), 0.92f, t, i); }
            // where it lies
            var at = new Vector3[SvN]; var wide = new float[SvN]; int n = 0; float bite = 0f, jaw = 0.25f + 0.12f * Mathf.Sin(t * 4f); V2 toward = V2.Zero; foreach (var b in FwBites) { float a = age - b.T; if (a < 0f || a > 0.5f) continue; bite = a < 0.15f ? FwS(0f, 0.15f, a) : 1f - FwS(0.2f, 0.5f, a); toward = b.P; jaw = a < 0.13f ? 0.25f + 1f * FwS(0f, 0.1f, a) : a < 0.3f ? 0.05f : 0.25f; }
            float roar = FwS(0.9f, 1.05f, age) * (1f - FwS(1.45f, 1.7f, age)); jaw = Mathf.Max(jaw, 0.95f * roar); if (age < 0.9f) jaw = 0.8f;
            bool head = false; V2 h0 = c + V2.FromAngle(SvHole + gone / R) * R;
            for (int i = 0; i < SvN; i++)
            {
                float s = SvLong * i / (SvN - 1f), d = gone - s; if (d < -24f) break; float q = d - end; if (q > SvDive) continue;
                float ang = SvHole + d / R, r = R + 3f * Mathf.Sin(s * 0.045f - t * 3f), high = 13f + 50f * (1f - s / SvLong), rear = Mathf.Pow(Mathf.Clamp01(1f - s / 130f), 1.6f) * FwS(0.5f, 1f, age); high += rear * (34f + 12f * roar + 4f * Mathf.Sin(t * 3f)) + 2.5f * Mathf.Sin(s * 0.03f + t * 4f); r += rear * 12f;
                if (d < 90f) high = Mathf.Lerp(-22f, high, FwS(-24f, 90f, d));
                if (q > 0f) { float k = q / SvDive; r = Mathf.Lerp(r, 16f, FwS(0f, 0.85f, k)); ang += 0.5f * k; high = Mathf.Lerp(high, 78f, FwS(0f, 0.45f, k)) - 110f * FwS(0.45f, 1f, k); }
                V2 p = c + V2.FromAngle(ang) * r; if (bite > 0f) { float w = Mathf.Pow(Mathf.Clamp01(1f - s / 175f), 1.5f) * bite; V2 reach = toward - h0; reach = reach * Mathf.Max(0f, 1f - 26f / Mathf.Max(1f, reach.Length)); p += reach * w; high = Mathf.Lerp(high, 27f, w); }
                if (n == 0) head = i == 0; at[n] = new Vector3(p.X, p.Y, high); wide[n] = (12.2f - 2.2f * Mathf.Clamp01(1f - s / 70f)) * Mathf.Lerp(1f, 0.16f, Mathf.Pow(Mathf.Clamp01((s / SvLong - 0.72f) / 0.28f), 1.3f)) * (1f + 0.05f * Mathf.Sin(s * 0.05f - t * 9f)); n++;
            }
            if (n >= 5)
            {
                SvBody(z, at, wide, n, head, jaw, t, age);
                for (int i = head ? 3 : 1; i < n - 1; i += 2)  // the fire off its back
                {
                    if (at[i].z < 4f) continue; Vector3 run = (at[i] - at[i + 1]).normalized; float w = wide[i], f = 0.75f + 0.4f * Mathf.Sin(t * 11f + i * 1.9f), up = (i < 14 ? 34f : 23f) * f * (w / 12f); foreach (var hh in FwHits) { float a = age - hh.T; if (a >= 0f && a < 0.45f) { float near = (new V2(at[i].x, at[i].y) - hh.P).Length; up *= 1f + 1.5f * Mathf.Exp(-near * near / 900f) * (1f - a / 0.45f); } }
                    Vector3 root = at[i] + new Vector3(0f, 0f, w * 0.75f), tip = root + new Vector3(0f, 0f, up) - run * (up * 0.75f); V2 foot = new V2(at[i].x, at[i].y); EfSolidAt(foot); Vector3 a0 = EfCam(root), way = EfCam(tip) - a0; EfTongue(a0, way, w * 1.5f, 0.12f * Mathf.Sin(i), 0.72f, 0.85f, t, i, 7, true); EfTongue(a0, way * 0.6f, w * 0.8f, 0f, 1f, 0.9f, t, i + 0.5f, 6, true); EfSolidDone();
                }
                if (head)
                {
                    Vector3 f = (at[0] - at[3]).normalized, m = at[0] - f * 6f; for (int i = 0; i < 9; i++) { float s = (i - 4) / 4f; Vector3 sd = Vector3.Cross(Vector3.forward, f).normalized, root = m + sd * (s * 15f) + new Vector3(0f, 0f, 12f * (1f - s * s)), tip = root - f * (34f + 9f * Mathf.Sin(t * 12f + i)) + sd * (s * 20f) + new Vector3(0f, 0f, 28f * (1f - 0.6f * s * s)); EfSolidAt(new V2(root.x, root.y)); Vector3 a0 = EfCam(root); EfTongue(a0, EfCam(tip) - a0, 15f, -0.15f * s, 0.85f, 0.9f, t, i + 40f, 8); EfSolidDone(); }  // its mane
                    Vector3 nose = at[0] + f * 50f + new Vector3(0f, 0f, 2f); if (roar > 0.1f) for (int i = 0; i < 12; i++) { float k = t * 2.6f + i / 12f, u = k - Mathf.Floor(k); EfBillow(nose + f * (78f * u) + new Vector3(5f * EfNoise(i * 3), 5f * EfNoise(i * 5), 8f * u), 5f + 15f * u, 1.1f - 1.1f * u, roar * (1f - u), t, i); }  // its roar
                }
            }
            for (int i = 0; i < 50; i++) { float k = t * (0.7f + 0.5f * Hash01(i, 12)) + Hash01(i, 13), f = k - Mathf.Floor(k); if (live < 0.1f) break; V2 p = c + V2.FromAngle(Hash01(i, 14 + (int)k) * MathX.Tau) * (R * (0.3f + 0.85f * Hash01(i, 16))) + new V2(9f * Mathf.Sin(k * 7f), 0f); float zz = 8f + 140f * f; EfStick(EfV(p, zz), EfV(p + new V2(2f, 0f), zz + 5f), 0.8f, 2f * (1f - f), MtFire.WithAlpha(0.9f * (1f - f) * live), MtGold.Mix(MtWhite, 0.5f).WithAlpha((1f - f * f) * live)); }
            foreach (var h in FwHits) FwBurst(h, (h.P - c).Normalized(), age, t);
            foreach (var b in FwBites) { float a = age - b.T - 0.15f; if (a >= 0f && a < 0.5f) FwBurst(new FwHit { T = b.T + 0.15f, P = b.P, Foe = true }, (c - b.P).Normalized(), age, t); }
            if (age > FwLive - 0.33f) MtHit(c, 84f, age - FwLive + 0.33f, 11, 1f);  // it's gone back down
        }

        Vector3[] svAt; float[] svWide; int svN; float svFrom, svStep; Func<Vector3, float, Vector3> svWarp;
        void SvBody(Zone z, Vector3[] at, float[] wide, int n, bool head, float jaw, float t, float age)
        {
            V2 c = z.Pos; if (!MsThingBegin(SpiritThings + 900000, c, 0f, 1f, MtFire, 190f, FormPose(t), 1f, 0f, -0.001f)) return;  // (under the floor: cut off there)
            if (!BmAb("FireSerpent")) { MsThingEnd(); return; }
            bmLv = 0; svAt = new Vector3[n]; for (int i = 0; i < n; i++) svAt[i] = AbHere(new V2(at[i].x, at[i].y), at[i].z); svWide = wide; svN = n; if (svWarp == null) svWarp = SvCurve;
            int parts = Mathf.Max(1, Mathf.RoundToInt((n - 1f) / 3f)); svStep = (n - 1f) / parts; var seg = bmM.Part("seg", 0);
            for (int k = 0; k < parts; k++) { svFrom = k * svStep; BmPlace(Vector3.zero, Vector3.right, Vector3.forward); bmWarp = svWarp; bmWarpWay = abWay ?? (abWay = AbCurveWay); BmDraw(seg); bmWarp = null; bmWarpWay = null; }
            if (head)
            {
                Vector3 f = svAt[0] - svAt[3]; f.z *= 0.35f; float S = 1.28f; var neck = BmBone.Along(svAt[0], f, Vector3.forward); var hd = neck.Turn(Vector3.zero, 0.16f - 0.3f * jaw + 0.05f * Mathf.Sin(t * 3f), 0.1f * Mathf.Sin(t * 2.3f), 0.08f * Mathf.Sin(t * 2.9f));
                BmHang("head", hd, 0f, S); BmHang("jaw", hd.Turn(new Vector3(-4f, 0f, -3f) * S, 0.04f + 0.66f * jaw), 0f, S);
            }
            MsThingEnd();
        }
        Vector3 SvCurve(Vector3 p, float w)
        {
            float s = svFrom + p.x / 36f * svStep, k = Mathf.Clamp(s, 0f, svN - 1.001f); int i = (int)k; float u = k - i; Vector3 a = svAt[i], b = svAt[i + 1], x = (Vector3.Lerp(b, svAt[Mathf.Min(i + 2, svN - 1)], u) - Vector3.Lerp(svAt[Mathf.Max(0, i - 1)], a, u)).normalized;
            abWx = x; abWy = Vector3.Cross(Vector3.forward, x).normalized; abWz = Vector3.Cross(x, abWy); float r = Mathf.Lerp(svWide[i], svWide[i + 1], u) * 0.1f; return Vector3.Lerp(a, b, u) + x * ((s - k) * 9f) + abWy * (p.y * r) + abWz * (p.z * r);
        }
    }
}
