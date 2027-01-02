using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// The Flamethrower's new looks, acted out (Docs/FlamethrowerRework.md, flamemock.sh): FLCLIP=<drake|sun|today>[-water|-gale]:<show|stream|ball|tap|hold>,<every>[,<from>,<to>]. The game plays the weapon itself
// (Core/Weapons/Elementalist/FlameStream.cs: its reach, hits, waves, ball and burst); `drake` and `sun` draw what it does their own way, `today` is the game's look (Game/FlameStreamLook.cs).
static partial class Shot {
  static bool FlameClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("FLCLIP"); if (env == null) return false;
    var inv = System.Globalization.CultureInfo.InvariantCulture; var q = env.Split(','); var who = q[0].Split(':'); string look = who[0].Split('-')[0], of = who[0].Contains("-") ? who[0].Split('-')[1] : "", clip = who.Length > 1 ? who[1] : "show"; int every = q.Length > 1 ? int.Parse(q[1]) : 2, n = 0;
    float ends = clip == "show" ? 8.2f : clip == "stream" ? 3.4f : clip == "ball" ? 3.6f : clip == "tap" ? 2.2f : 2.6f, from = q.Length > 2 ? float.Parse(q[2], inv) : 0f, to = q.Length > 3 ? float.Parse(q[3], inv) : ends;
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false; foreach (var o in others) o.Game.Bot = false; NetPeer.PeerTimeout = 1e9;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    V2 home = new V2(560f, 440f); foreach (var p in g.Players.Values) { p.DevGod = true; p.Stats = new Stats(); p.AegisT = 0f; foreach (var sl in p.Slots) sl.Id = AbilityId.None; if (p != me) p.Pos = p.Disp = new V2(150f, 820f); }
    me.Kit = Kit.Elementalist; me.Role = Role.Tank; me.Def = Defs.Get(Role.Tank); me.Weapon = Defs.WeaponOf(of == "water" ? WeaponId.WaterGun : of == "gale" ? WeaponId.GaleGun : WeaponId.Flamethrower); me.MaxHp = me.Hp = me.Def.Hp; me.Pos = me.Disp = home; me.Aim = 0f;
    var foes = new List<Enemy>(); Action<V2, EnemyType> add = (s, kind) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { kind, home + s, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = home + s; e.Hp = e.MaxHp = clip == "stream" || clip == "ball" ? 400f : 70f; foes.Add(e); };
    var first = clip == "hold" ? new V2[0] : clip == "tap" ? new[] { new V2(190f, -26f), new V2(214f, 6f), new V2(186f, 38f), new V2(250f, 30f) } : new[] { new V2(188f, -84f), new V2(236f, -58f), new V2(196f, -22f), new V2(258f, 2f), new V2(192f, 44f), new V2(244f, 74f) };
    for (int k = 0; k < first.Length; k++) add(first[k], EnemyType.Grunt);
    var far = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Brute, new V2(1500f, 80f), 0f, 0, false }); far.Hp = far.MaxHp = 1e6f;
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(-400f, 360f, 0f); Func<string, float, float> F = (k, no) => { var v = Environment.GetEnvironmentVariable(k); return v == null ? no : float.Parse(v, inv); };
    Func<float, V2> Ball = u => home + V2.Lerp(new V2(192f + 62f * Mathf.Sin(u * 4f), -58f * Mathf.Sin(u * 4.4f + 0.3f)), new V2(184f, 34f), Mathf.Clamp01((u - 1f) * 2f));  // (round the pack, its end in the middle)
    ArenaApp.FmUse(look == "today" ? null : look, of == "water" ? 1 : of == "gale" ? 2 : 0); var steps = new List<string>(); const float dt = 1f / 60f; V2 cam = home + new V2(92f, 0f), cursor = home + new V2(200f, 0f); float zoom = F("FLZOOM", clip == "show" ? 3f : clip == "hold" ? 6.4f : 3.7f); bool more = false;
    for (int i = -50; i < to * 60f; i++) {
      float t = i * dt; g.State = MatchState.Fighting; bool fire = false, alt = false; V2 move = V2.Zero; float a = 0f, r = 210f;
      if (clip == "show") {
        float hold = 4.9f; fire = t >= 0.5f && t < hold || t > 6.55f && MathX.Fmod(t - 6.55f, 0.36f) < 0.08f && t < 7.7f; alt = t >= 3f && t < 3.05f;
        if (t < 3f) { a = t < 0.5f ? -0.46f : -0.46f + 0.86f * (0.5f - 0.5f * Mathf.Cos((t - 0.5f) * 2.55f)); r = 205f + 22f * Mathf.Sin(t * 2f); } else if (t < hold) { float u = t - 3f; cursor = Ball(u); r = 0f; } else a = t < 6.9f ? -0.16f : t < 7.25f ? 0.14f : -0.02f;
        move = t > 0.9f && t < 1.7f ? new V2(0f, 0.5f) : t > 1.9f && t < 2.7f ? new V2(0f, -0.5f) : V2.Zero;
        if (t > 5.5f && !more) { more = true; foreach (var s in new[] { new V2(236f, -52f), new V2(256f, -14f), new V2(226f, 20f), new V2(262f, 48f) }) add(s, EnemyType.Grunt); }
      }
      else if (clip == "stream") { fire = t >= 0.3f && t < 3f; a = -0.42f + 0.84f * (0.5f - 0.5f * Mathf.Cos(Mathf.Max(0f, t - 0.3f) * 2.5f)); r = 212f; }
      else if (clip == "ball") { fire = t >= 0.1f && t < 2.7f; alt = t >= 0.6f && t < 0.65f; if (t > 0.6f) { float u = t - 0.6f; cursor = Ball(u); r = 0f; } }
      else if (clip == "tap") { fire = t > 0.3f && MathX.Fmod(t - 0.3f, 0.42f) < 0.08f && t < 1.6f; a = -0.05f; }
      else { a = 0.95f; fire = t > 1.1f && t < 2f; r = 190f; }
      if (r > 0f) cursor = V2.Lerp(cursor, me.Pos + V2.FromAngle(a) * r, 0.3f);
      foreach (int id in new List<int>(g.Enemies.Keys)) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
      foreach (var e in foes) { if (of == "gale") { V2 back = home + first[Math.Min(foes.IndexOf(e), first.Length - 1)] - e.Pos; if (clip != "show" && back.Length > 2f) { e.Pos += back.Normalized() * (90f * dt); e.Disp = e.Pos; } }  /* (walking back in against the wind) */ e.FireT = 99f; e.Speed = 0f; if (clip == "show" && i >= 0 && (e.Pos - home).Length > 130f) { e.Pos += (home - e.Pos).Normalized() * ((of == "gale" ? 70f : 16f) * dt); e.Disp = e.Pos; } e.Ang = (me.Pos - e.Pos).Angle; } far.FireT = 99f; far.Pos = far.Disp = new V2(1500f, 80f);
      if (me.FtBallOn && fire) { float u = t - (clip == "show" ? 3f : 0.6f); me.FtBallDurF = u < 1.6f ? 100f - 55f * u : 0.1f; }  // (so it's seen for a while: a pack wears it out in a second)
      host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = cursor, Move = move, Fire = fire, WeaponAction = alt }); g.Update(dt); me.Disp = me.Pos; me.Flash = 0f; me.InvulnT = 0f; me.Xp = 0f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear();
      Time.time += dt; Time.unscaledTime += dt; Time.deltaTime = Time.unscaledDeltaTime = dt; Time.frameCount++;
      set("camZoom", zoom); set("camFocus", clip == "hold" ? home + new V2(18f, -6f) : clip == "show" ? home + new V2(118f, 0f) : home + new V2(112f, 0f)); set("tdLean", V2.Zero); set("aimLine", false);
      if (t >= from - 0.001f && i >= 0 && i % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(Environment.GetEnvironmentVariable("FLLABEL") == "1" ? who[0] + " " + t.ToString("0.00", inv) : ""); } else { Graphics.Card = (m, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames, {1} foes left", n, foes.Count(e => g.Enemies.ContainsKey(e.Id))); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    public partial class ArenaApp
    {
        // --- What the two looks share ------------------------------------------------------------------------------------------------------

        static string fmLook;
        static int fmEl;  // the element: 0 fire, 1 water (the Water Gun), 2 wind (the Gale Gun)
        static readonly string[] FmGuns = { "DrakeGun", "TideGun", "GustGun" }, FmJaws = { "DrakeJaw", "TideJaw", "GustJaw" }, FmHeads = { "EmberDrake", "TideHead", "GustHead" }, FmHeadJaws = { "EmberJaw", "TideHeadJaw", "GustHeadJaw" }, FmRingOf = { "SunRing", "MoonRing", "WindRing" };
        static CmEl FmCm => fmEl == 1 ? CmEl.Water : fmEl == 2 ? CmEl.Wind : CmEl.Fire;
        static WeaponId FmId => fmEl == 1 ? WeaponId.WaterGun : fmEl == 2 ? WeaponId.GaleGun : WeaponId.Flamethrower;
        static float FmHalf(float s) => Game.FtHalfW(FmId, s);
        static Rgba FmEdge => fmEl == 1 ? new Rgba(0.45f, 0.9f, 1f) : fmEl == 2 ? new Rgba(0.75f, 1f, 0.88f) : FmSun ? new Rgba(1f, 0.8f, 0.4f) : new Rgba(1f, 0.62f, 0.2f);
        static bool FmOn => fmLook != null;
        static bool FmSun => fmLook == "sun";
        const byte FmTongue = 0, FmCloud = 1, FmEmber = 2, FmSmoke = 3, FmBurn = 4;
        struct FmBit { public byte K; public Vector3 P, V; public float Life, Max, R, L, Seed, Heat; }
        FmBit[] fmBits = new FmBit[900];
        int fmN;
        sealed class FmBang { public V2 At; public float T, Way, R; }  // (`Way`: a side, a little toward you, so the drake is seen from the front)
        readonly List<FmBang> fmBangs = new List<FmBang>();
        readonly HashSet<Effect> fmSeen = new HashSet<Effect>();
        readonly List<Vector3> fmPath = new List<Vector3>();  // where the ball has been, newest first
        float fmLast = -1f, fmOpen, fmRing, fmBall, fmWay, fmTap = 9f, fmFire, fmTurn;
        int fmShot;
        Vector3 fmTip;  // the mouth's end, arena px
        bool fmTipped;

        internal static void FmUse(string look, int el)
        {
            fmLook = look; fmEl = el;
            if (!FmOn)
                return;
            WpFind("DrakeGun", Kit.Elementalist, "WeaponsFlameMock"); foreach (var s in new[] { "DrakeJaw", "DrakeLit", "EmberDrake", "EmberJaw", "SunRing", "SunLit", "TideGun", "TideJaw", "TideHead", "TideHeadJaw", "MoonRing", "GustGun", "GustJaw", "GustHead", "GustHeadJaw", "WindRing" }) WpFind(s, Kit.Elementalist, "WeaponsFlameMock");
            if (!FmSun)
            {
                CmHolds[CmHold.Gather] = new CmSpell(FmCm, "n 0 20|c 0 7|w 0 -6|g 0 2|R 0 -9 9|L 0 10 -7");
                return;
            }
            CmCarries[FmId] = new CmCarry(CmGrip.Palm, FmCm, "h 0 15 9 24|l 0 10 -12 22|B 0 0 .3|w 0 -6|n 0 4|c 0 2");
            CmMoves[CmMove.GunKick] = "h 0 8 16 32,.03 6 16 32,.08 27 4 31,.16 25 1 30,.32 15 8 25|l 0 13 -8 28,.08 -2 -19 24,.32 9 -12 22|B 0 1 2,.2 1 2,.32 0 .3|w 0 22,.08 -30,.32 -8|n 0 -2,.08 24,.32 6|c 0 3,.08 8,.32 3|R 0 -3 7,.08 10 7|L 0 4 -6,.08 -8 -7|e 0 1,.18 1,.32 0|E 0 .4,.1 0";
            FmPose(false);
        }

        static void FmPose(bool ball) => CmHolds[CmHold.Gather] = ball ? new CmSpell(FmCm, "h 0 21 8 42|l 0 6 -21 24|B 0 1 2|w 0 -16|n 0 5|c 0 4|g 0 8|R 0 -5 8|L 0 7 -7|e 0 .9|E 0 .4")
            : new CmSpell(FmCm, "H 0 21 7.5 30|F 0 1|n 0 20|c 0 8|g 0 2|R 0 -9 8|L 0 10 -7|Q 0 .7");
        static bool FmSwap(CmBody b) => FmSun && (b.Left = !b.Left);

        static readonly Rgba[][] FmInks =
        {
            new[] { new Rgba(0.02f, 0.14f, 0.36f), new Rgba(0.04f, 0.36f, 0.68f), new Rgba(0.12f, 0.66f, 0.88f), new Rgba(0.6f, 0.93f, 1f), new Rgba(0.97f, 1f, 1f) },  // the sea drake
            new[] { new Rgba(0.16f, 0.12f, 0.5f), new Rgba(0.18f, 0.38f, 0.88f), new Rgba(0.36f, 0.7f, 1f), new Rgba(0.76f, 0.92f, 1f), new Rgba(1f, 1f, 1f) },  // the moon
            new[] { new Rgba(0.08f, 0.36f, 0.3f), new Rgba(0.24f, 0.62f, 0.5f), new Rgba(0.52f, 0.86f, 0.72f), new Rgba(0.84f, 0.99f, 0.9f), new Rgba(1f, 1f, 1f) },  // the wind drake
            new[] { new Rgba(0.34f, 0.36f, 0.68f), new Rgba(0.44f, 0.68f, 0.86f), new Rgba(0.62f, 0.9f, 0.9f), new Rgba(0.9f, 1f, 0.97f), new Rgba(1f, 1f, 1f) },  // the sky
        };

        /// How hot it's drawn `u` across (-1 to 1) and `s` along: fire cools to its edges and tips; water and wind are brightest there (foam, the cutting edge).
        static float FmAcross(float heat, float u, float s, float cool) => fmEl == 0 ? heat * (1f - cool * s) * (1f - 0.43f * u * u) : heat * (0.62f + 0.3f * s + 0.34f * u * u);

        static Rgba FmHeat(float h, float a)
        {
            h = Mathf.Clamp01(h);
            if (fmEl > 0)
            {
                int k = (fmEl - 1) * 2 + (FmSun ? 1 : 0);
                float q = h * 3.999f;
                int i = (int)q;
                return FmInks[k][i].Mix(FmInks[k][i + 1], q - i).WithAlpha(a);
            }
            if (!FmSun)
                return FlHeat(h, a);
            Rgba vio = new Rgba(0.46f, 0.1f, 0.62f), ros = new Rgba(0.97f, 0.2f, 0.36f), org = new Rgba(1f, 0.52f, 0.14f), gold = new Rgba(1f, 0.85f, 0.34f);
            return (h < 0.28f ? vio.Mix(ros, h / 0.28f) : h < 0.52f ? ros.Mix(org, (h - 0.28f) / 0.24f) : h < 0.78f ? org.Mix(gold, (h - 0.52f) / 0.26f) : gold.Mix(new Rgba(1f, 0.99f, 0.9f), (h - 0.78f) / 0.22f)).WithAlpha(a);
        }

        /// All round, facing you: 0 to the right, up at a quarter.
        Vector3 FmRound(float a)
        {
            float h = Mathf.Max(0.05f, new Vector2(pvFwd.x, pvFwd.y).magnitude);
            return new Vector3(-pvFwd.y / h, pvFwd.x / h, 0f) * Mathf.Cos(a) + new Vector3(pvFwd.x / h * -pvFwd.z, pvFwd.y / h * -pvFwd.z, h) * Mathf.Sin(a);
        }

        static float FmS(float x, float a, float b) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3f - 2f * x); }
        static Vector3 Fm3(V2 p, float z = 0f) => new Vector3(p.X, p.Y, z);

        void FmAdd(byte k, Vector3 p, Vector3 v, float life, float r, float len = 0f, float heat = 1f)
        {
            if (fmN >= fmBits.Length)
            {
                System.Array.Copy(fmBits, 100, fmBits, 0, fmN - 100);
                fmN -= 100;
            }
            fmBits[fmN++] = new FmBit { K = k, P = p, V = v, Life = life, Max = life, R = r, L = len, Seed = FtRnd(0f, 50f), Heat = heat };
        }

        /// Fire along a path, `half` wide each side, `heat` hot down its middle, `a` opaque (all by how far along); sorted `behind` px further off.
        void FmBand(System.Func<float, Vector3> at, int n, System.Func<float, float> half, System.Func<float, float> heat, System.Func<float, float> a, float behind = 0f)
        {
            Vector3 was = Vector3.zero, mid = at(0.5f);
            EfSolidAt(new V2(mid.x, mid.y) + new V2(pvFwd.x, pvFwd.y) * behind);
            for (int j = 0; j <= n; j++)
            {
                float s = (float)j / n, w = half(s), h = heat(s), o = a(s);
                Vector3 m = EfCam(at(s)), nx = EfCam(at(Mathf.Min(1f, s + 0.5f / n))), run = j == n ? m - was : nx - m;
                Vector3 side = new Vector3(-run.y, run.x, 0f) / Mathf.Max(1e-3f, new Vector2(run.x, run.y).magnitude);
                for (int i = 0; i < 6; i++)
                {
                    float u = FlAcross[i];
                    flRow[i] = m + side * (w * u);
                    flInk[i] = EfInk(FmHeat(FmAcross(h, u, 0f, 0f) * (fmEl == 0 ? 1f : 1.25f), i == 0 || i == 5 ? 0f : o));
                }
                if (j > 0)
                    for (int i = 0; i < 5; i++)
                        EfQuadCam(flPrev[i], flRow[i], flRow[i + 1], flPrev[i + 1], flWas[i], flInk[i], flInk[i + 1], flWas[i + 1]);
                System.Array.Copy(flRow, flPrev, 6);
                System.Array.Copy(flInk, flWas, 6);
                was = m;
            }
            EfSolidDone();
        }

        /// A tongue of flame from `p` running `way` (arena): EfTongue in this look's fire.
        void FmLick(Vector3 p, Vector3 way, float width, float bend, float heat, float a, float t, float seed, int n = 7)
        {
            Vector3 lo = EfCam(p), run = EfCam(p + way) - lo;
            float len = new Vector2(run.x, run.y).magnitude;
            if (len < 1f || a <= 0.01f || width < 0.4f)
                return;
            if (fmEl == 2)
                a *= 0.72f;
            EfSolidAt(new V2(p.x, p.y));
            Vector3 side = new Vector3(-run.y, run.x, 0f) / len;
            for (int j = 0; j <= n; j++)
            {
                float s = (float)j / n, curl = s * (0.15f * Mathf.Sin(t * 10f + seed * 3.7f - s * 4.2f) + 0.06f * Mathf.Sin(t * 19f + seed * 7.1f - s * 9f)) + bend * s * s;
                float w = width * 0.5f * (s < 0.3f ? 0.3f + 0.7f * Mathf.Sin(s / 0.3f * MathX.Pi * 0.5f) : Mathf.Pow(Mathf.Max(0f, 1f - (s - 0.3f) / 0.7f), 0.85f)) * (1f + 0.13f * Mathf.Sin(t * 15f + seed * 5.3f - s * 11f));
                Vector3 m = lo + run * s + side * (curl * len);
                float gone = a * Mathf.Clamp01((1f - s) * 2.2f);
                for (int i = 0; i < 6; i++)
                {
                    float u = FlAcross[i];
                    flRow[i] = m + side * (w * u);
                    flInk[i] = EfInk(FmHeat(FmAcross(heat, u, s, 0.62f), i == 0 || i == 5 ? 0f : gone));
                }
                if (j > 0)
                    for (int i = 0; i < 5; i++)
                        EfQuadCam(flPrev[i], flRow[i], flRow[i + 1], flPrev[i + 1], flWas[i], flInk[i], flInk[i + 1], flWas[i + 1]);
                System.Array.Copy(flRow, flPrev, 6);
                System.Array.Copy(flInk, flWas, 6);
            }
            EfSolidDone();
        }

        /// A round of fire facing you, white at its heart.
        void FmDisc(Vector3 p, float r, float core, float rim, float a, float t, float seed, float lump = 0.07f)
        {
            if (fmEl == 1)  // a drop is darkest in the middle, its rim lit
            {
                float was = core;
                core = rim * 0.55f; rim = was * 0.84f;
            }
            else if (fmEl == 2)
                a *= 0.5f;
            EfSolidAt(new V2(p.x, p.y));
            Vector3 m = EfCam(p), pi = m, po = m, pe = m;
            const int segs = 28;
            Color c0 = EfInk(FmHeat(core, a)), c1 = EfInk(FmHeat(Mathf.Lerp(core, rim, 0.4f), a)), c2 = EfInk(FmHeat(rim, a)), c3 = EfInk(FmHeat(rim * 0.7f, 0f));
            for (int i = 0; i <= segs; i++)
            {
                float g = MathX.Tau * (i % segs) / segs, w = r * (1f + lump * (Mathf.Sin(g * 3f + seed + t * 6f) + 0.6f * Mathf.Sin(g * 5f - seed - t * 9f)));
                Vector3 d = new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0f), ni = m + d * (w * 0.6f), no = m + d * w, ne = m + d * (w * 1.16f);
                if (i > 0)
                {
                    EfTriCam(m, pi, ni, c0, c1, c1); EfQuadCam(pi, po, no, ni, c1, c2, c2, c1); EfQuadCam(po, pe, ne, no, c2, c3, c3, c2);
                }
                pi = ni; po = no; pe = ne;
            }
            EfSolidDone();
            if (fmEl == 1 && r > 4f)  // and it glints
                EfStick(p + FmRound(2.5f) * (r * 0.66f), p + FmRound(1.9f) * (r * 0.72f), r * 0.13f, r * 0.05f, new Rgba(1f, 1f, 1f, 0.95f * a), new Rgba(1f, 1f, 1f, 0.6f * a));
        }

        // --- In its hands ------------------------------------------------------------------------------------------------------------------

        /// WpHeldParts: what it holds.
        bool FmHeld(Player p, float t)
        {
            if (!FmOn)
                return false;
            if (FmSun)
            {
                WpNothing();  // (the ring is drawn in the air: FmRings)
                return true;
            }
            float kick = fmTap < 0.3f ? 3.4f * Mathf.Exp(-14f * fmTap) : 0f, hot = Mathf.Clamp01(0.35f + 0.12f * Mathf.Sin(t * 5f) + 0.65f * fmFire - (p.FtCool > 0f ? 0.3f : 0f));
            WpPut(FmGuns[fmEl], -kick);
            WpPut(FmJaws[fmEl], 19.4f - kick, 0f, 3.7f, 0f, 1f, 1f, 0f, -0.06f - 0.62f * fmOpen);
            wpHot = new Rgba(0.45f, 0.07f, 0.02f).Mix(new Rgba(1f, 0.5f, 0.1f), Mathf.Clamp01(hot * 2f)).Mix(new Rgba(1f, 0.93f, 0.66f), Mathf.Clamp01(hot * 2f - 1f));
            if (fmEl > 0)
                wpHot = FmHeat(0.35f + 0.6f * hot, 1f);
            WpPut("DrakeLit", -kick);
            FtMarkNozzle(p, 34f, 0f);
            return true;
        }

        /// WpFlush: a held part as it's drawn: where the drake's mouth is.
        void FmSee(WpItem w, Vector3 at, Vector3 x, float scale)
        {
            if (!FmOn || w.G == null || w.G.Name != FmGuns[fmEl])
                return;
            fmTip = M3W(at + x * (33f * scale) + new Vector3(0f, 0f, 3.4f * scale));
            fmTipped = true;
        }

        /// The sunspiral's ring: over its palm, and opened in front of both as it pours through it.
        static bool FmApart => FmSun;  // (the ring isn't a part of its holder's drawing)

        void FmRings(Player p, float t)
        {
            var b = CmOf(p);
            V2 f = V2.FromAngle(p.Aim);
            KtAxes(p.Aim, out V2 dir, out V2 right);
            Vector3 hr = Fm3(p.Disp + f * 16f, 26f), hl = hr;
            if (b != null)
            {
                hr = KtAt(b.Now, p.Disp, dir, right, HammerUnit(p), KtV(b.Now, KtHand)); hl = KtAt(b.Now, p.Disp, dir, right, HammerUnit(p), KtV(b.Now, KtLeft));
            }
            float k = fmRing, bob = 1.2f * Mathf.Sin(t * 2.6f), gone = p.FtBallOn ? 0f : p.FtCool > 0f ? FmS(1f - p.FtCool / Game.FtRelight, 0.3f, 1f) : 1f;
            Vector3 rest = hr + Fm3(f * 7f, 10f + bob), ahead = (hr + hl) * 0.5f + Fm3(f * 11f, 2f), o = Vector3.Lerp(rest, ahead, k);
            fmTip = o + Fm3(f * 2f); fmTipped = true;
            if (gone < 0.03f)
                return;
            float px = Mathf.Lerp(0.66f, 1.35f, k) * gone * (1f + 0.25f * Mathf.Exp(-9f * fmTap) * (fmTap < 1f ? 1f : 0f)), steep = Mathf.Lerp(2.4f, 0.02f, k * (2f - k));
            FmDisc(o, (3.9f + 2.6f * k + 0.4f * Mathf.Sin(t * 19f)) * gone, 1f, 0.7f, 1f, t, 1f, 0.1f);
            for (int i = 0; i < 7; i++)
            {
                float a = i * MathX.Tau / 7f + t * 1.7f;
                Vector3 d = FmRound(a);
                FmLick(o + d * (4f * gone), (d + new Vector3(0f, 0f, 0.7f * (1f - k))) * ((7f + 3f * Mathf.Sin(t * 13f + i * 2f)) * gone * (1f - 0.5f * k)), 4.6f, 0.2f, 0.8f, 0.9f, t, i, 5);
            }
            Rgba lit = fmEl > 0 ? FmHeat(0.7f + 0.3f * k, 1f) : new Rgba(1f, 0.62f, 0.2f).Mix(new Rgba(1f, 0.97f, 0.8f), Mathf.Clamp01(0.3f + k));
            WpLoose(FmRingOf[fmEl], new V2(o.x, o.y), p.Aim, o.z, 1f, px, fmTurn, steep, "SunLit", 0f, FmEdge, lit);
            if (k > 0.15f)  // a second one, further out and turning back
                WpLoose(FmRingOf[fmEl], new V2(o.x, o.y) + f * (13f * k), p.Aim, o.z - 0.6f, 1f, px * 0.66f * k, -fmTurn * 1.4f, 0f, "SunLit", 0f, FmEdge, lit);
        }

        // --- Every frame -------------------------------------------------------------------------------------------------------------------

        Vector3 FmAt(FtView v, float s)
        {
            float q = Mathf.Clamp01(s) * Game.FtSegs;
            int i = Mathf.Min(Game.FtSegs - 1, (int)q);
            V2 p = v.Chain[i] + (v.Chain[i + 1] - v.Chain[i]) * (q - i);
            float low = fmEl == 1 ? 15f - 10f * s * s : 15f;  // (the jet comes down where it lands)
            Vector3 o = Fm3(p, low);
            return o + (fmTip - Fm3(v.Chain[0], 15f)) * ((1f - s) * (1f - s));
        }

        bool FmDraw(float t)
        {
            if (!FmOn)
                return false;
            var p = game.Me;
            FtView v;
            if (p == null || !FtShows(p) || !ftViews.TryGetValue(p.Id, out v))
                return true;
            float dt = fmLast < 0f ? 0f : Mathf.Clamp(t - fmLast, 0f, 0.05f);
            fmLast = t;
            if (!fmTipped)
                fmTip = Fm3(Game.FtMuzzle(p, p.Disp, p.Aim), 24f);
            if (dt > 0f)
                FmTick(p, v, t, dt);
            FmFloor(t);
            if (FmSun)
                FmRings(p, t);
            else
                FmPilot(p, t);
            FmBits(t, true);
            if (v.On && v.Len > 12f)
            {
                if (FmSun)
                    FmSpiral(v, t);
                else if (fmEl == 1)
                    FmJet(v, t);
                else if (fmEl == 2)
                    FmGale(v, t);
                else
                    FmBreath(v, t);
            }
            foreach (var b in game.Bullets.Values)
                if (Game.IsFtWave(b.Kind))
                {
                    if (FmSun)
                        FmHoop(b, t);
                    else if (fmEl > 0)
                        FmCrest(b, t);
                    else
                        FmGout(b, t);
                }
            if (p.FtBallOn)
            {
                if (FmSun)
                    FmSol(p, t);
                else
                    FmDrake(p, t);
                float f = Mathf.Clamp01(p.FtBall / Game.FtBallDur);
                IndRing(p.FtBallDisp, Game.FtBallR(p) + 10f, 4f, new Rgba(0f, 0f, 0f, 0.5f), 3f, f > 0.35f ? Rgba.Gold : new Rgba(0.9f, 0.28f, 0.3f), f, 32);
            }
            FmBits(t, false);
            foreach (var g in fmBangs)
            {
                if (FmSun)
                    FmNova(g, t);
                else
                    FmPyre(g, t);
            }
            if (p.FtCool > 0f)
                IndClock(p.Disp, p.Def.BodyR + 6f, 3f, Rgba.Gold.WithAlpha(0.8f), 1f - p.FtCool / Game.FtRelight, 24);
            return true;
        }

        void FmTick(Player p, FtView v, float t, float dt)
        {
            float k = dt * 60f;
            fmTap += dt; fmBall = p.FtBallOn ? fmBall + dt : 0f;
            foreach (var b in game.Bullets.Values)
                if (Game.IsFtWave(b.Kind) && b.Id > fmShot)
                {
                    fmShot = b.Id; fmTap = 0f;
                    V2 f = V2.FromAngle(p.Aim);
                    for (int i = 0; i < 8; i++)
                        FmAdd(FmTongue, fmTip, Fm3(f * FtRnd(120f, 300f) + f.Orthogonal() * FtRnd(-110f, 110f), FtRnd(-30f, 110f)), FtRnd(0.12f, 0.24f), FtRnd(7f, 12f), FtRnd(18f, 30f), 0.95f);
                }
            float want = p.FtOn || fmTap < 0.16f ? 1f : p.FtBallOn ? 0.5f : 0.1f;
            fmOpen += (want - fmOpen) * (1f - Mathf.Exp(-dt * (want > fmOpen ? 30f : 11f)));
            fmFire += ((p.FtOn || p.FtBallOn || fmTap < 0.16f ? 1f : 0f) - fmFire) * (1f - Mathf.Exp(-dt * 9f));
            fmRing += ((p.FtOn || fmTap < 0.22f ? 1f : 0f) - fmRing) * (1f - Mathf.Exp(-dt * 15f));
            fmTurn += dt * (1.1f + 8f * fmFire);
            if (FmSun)
                FmPose(p.FtBallOn);
            if (v.On && v.Len > 12f)
                FmPour(p, v, k);
            foreach (var b in game.Bullets.Values)
                if (Game.IsFtWave(b.Kind))
                    for (int i = 0; i < Mathf.RoundToInt(2f * k); i++)
                    {
                        V2 d = b.Vel.Normalized(), n = d.Orthogonal();
                        Vector3 at = Fm3(b.Pos + n * (FtRnd(-0.9f, 0.9f) * b.Radius), FmSun ? FtRnd(6f, 2f * b.Radius) : FtRnd(8f, 24f));
                        if (i % 2 == 0) FmAdd(FmTongue, at, Fm3(d * FtRnd(60f, 160f), FtRnd(20f, 70f)), FtRnd(0.16f, 0.3f), FtRnd(7f, 12f), FtRnd(14f, 26f), 0.72f);
                        else FmAdd(FmEmber, at, Fm3(d * FtRnd(40f, 200f) + n * FtRnd(-60f, 60f), FtRnd(20f, 120f)), FtRnd(0.3f, 0.7f), FtRnd(1.2f, 2.2f));
                    }
            if (p.FtBallOn)
            {
                Vector3 at = Fm3(p.FtBallDisp, 30f + 4f * Mathf.Sin(t * 5f));
                if (fmPath.Count == 0)
                    fmWay = (p.FtBallDisp - p.Disp).Angle;
                fmPath.Insert(0, at);
                if (fmPath.Count > 26)
                    fmPath.RemoveAt(26);
                V2 d = fmPath.Count > 4 ? new V2(at.x - fmPath[4].x, at.y - fmPath[4].y) : V2.Zero;
                if (d.Length > 5f)
                    fmWay += MathX.WrapPi(d.Angle - fmWay) * (1f - Mathf.Exp(-dt * 11f));
                for (int i = 0; i < Mathf.RoundToInt(2f * k); i++)
                {
                    Vector3 o = FmRound(FtRnd(0f, 6.28f));
                    FmAdd(FmEmber, at + o * FtRnd(10f, 26f), o * FtRnd(30f, 110f) + new Vector3(0f, 0f, FtRnd(0f, 60f)), FtRnd(0.4f, 0.9f), FtRnd(1.2f, 2.4f));
                }
                if (!FmSun && FtRnd(0f, 1f) < 0.35f * k)
                    FmAdd(FmSmoke, at + new Vector3(0f, 0f, 14f), new Vector3(FtRnd(-14f, 14f), FtRnd(-14f, 14f), FtRnd(36f, 60f)), FtRnd(0.6f, 1f), FtRnd(8f, 13f));
                if (!FmSun && FtRnd(0f, 1f) < 0.22f * k)
                    FmAdd(FmBurn, Fm3(p.FtBallDisp + new V2(FtRnd(-14f, 14f), FtRnd(-14f, 14f))), Vector3.zero, FtRnd(0.5f, 0.8f), FtRnd(9f, 14f), FtRnd(13f, 22f));
            }
            else
                fmPath.Clear();
            foreach (var fx in FxOf(FxKind.FtBurst))
                if (fx.Kind == FxKind.FtBurst && fmSeen.Add(fx))
                    FmBurst(fx.Pos, fx.Radius);
            foreach (var g in fmBangs)
                g.T += dt;
            fmBangs.RemoveAll(g => g.T > 1.3f);
            int j = 0;
            for (int i = 0; i < fmN; i++)
            {
                var q = fmBits[i];
                q.Life -= dt;
                if (q.Life <= 0f)
                    continue;
                q.P += q.V * dt;
                if (fmEl == 1 && q.K != FmSmoke && q.K != FmBurn)  // water falls, and is gone where it lands
                {
                    q.V *= Mathf.Exp(-dt * 1.2f); q.V.z -= 420f * dt;
                    if (q.P.z < 1f) { if (FtRnd(0f, 1f) < 0.25f) { q.K = FmBurn; q.P.z = 0f; q.V = Vector3.zero; q.Life = q.Max = 0.3f; q.R = FtRnd(3f, 6f); } else continue; }
                }
                else if (fmEl == 2 && q.K != FmSmoke && q.K != FmBurn)  // wind turns as it goes
                    q.V = new Vector3(q.V.x - q.V.y * 5f * dt * (q.Seed < 25f ? 1f : -1f), q.V.y + q.V.x * 5f * dt * (q.Seed < 25f ? 1f : -1f), q.V.z * Mathf.Exp(-dt * 4f)) * Mathf.Exp(-dt * 1.4f);
                else if (q.K == FmTongue) { q.V *= Mathf.Exp(-dt * 2.6f); q.V.z += 130f * dt; }
                else if (q.K == FmCloud) { q.V *= Mathf.Exp(-dt * 3.2f); q.V.z += 110f * dt; }
                else if (q.K == FmEmber) { q.V *= Mathf.Exp(-dt * 1.6f); q.V += new Vector3(Mathf.Sin(t * 9f + q.Seed) * 160f, Mathf.Cos(t * 7f + q.Seed * 2f) * 160f, FmSun ? 30f : -40f) * dt; if (q.P.z < 1f) q.P.z = 1f; }
                else if (q.K == FmSmoke) q.V *= Mathf.Exp(-dt * 1.2f);
                fmBits[j++] = q;
            }
            fmN = j;
        }

        /// What the stream throws off as it runs.
        void FmPour(Player p, FtView v, float k)
        {
            if (fmEl > 0)
            {
                FmSpray(p, v, k);
                return;
            }
            int n = Mathf.RoundToInt((FmSun ? 2f : 4f) * k);
            for (int i = 0; i < n; i++)
            {
                float s = Mathf.Pow(FtRnd(0.03f, 1f), 0.7f);
                Vector3 at = FmAt(v, s), d = (FmAt(v, Mathf.Min(1f, s + 0.06f)) - FmAt(v, s - 0.06f)).normalized, n2 = new Vector3(-d.y, d.x, 0f);
                float side = FtRnd(-1f, 1f), w = Game.FtHalfW(WeaponId.Flamethrower, s);
                if (FmSun)
                    FmAdd(FmEmber, at + n2 * (side * w), d * FtRnd(120f, 260f) + n2 * (side * 70f) + new Vector3(0f, 0f, FtRnd(10f, 90f)), FtRnd(0.3f, 0.7f), FtRnd(1.1f, 2.1f));
                else
                    FmAdd(FmTongue, at + n2 * (side * w * 0.6f) + new Vector3(0f, 0f, FtRnd(-3f, 6f)), d * FtRnd(190f, 330f) * (1f - 0.35f * s) + n2 * (side * 95f * s) + new Vector3(0f, 0f, FtRnd(-10f, 60f)), FtRnd(0.2f, 0.36f), (7f + 15f * s) * FtRnd(0.7f, 1.15f), (20f + 24f * s) * FtRnd(0.8f, 1.2f), 0.95f - 0.25f * s);
            }
            Vector3 tip = FmAt(v, 1f), way = (tip - FmAt(v, 0.85f)).normalized, across = new Vector3(-way.y, way.x, 0f);
            if (!FmSun)
            {
                for (int i = 0; i < Mathf.RoundToInt(1.6f * k); i++)
                {
                    float s = FtRnd(0.55f, 1f);
                    FmAdd(FmCloud, FmAt(v, s) + across * FtRnd(-9f, 9f), way * FtRnd(60f, 190f) + across * FtRnd(-60f, 60f) + new Vector3(0f, 0f, FtRnd(20f, 70f)), FtRnd(0.26f, 0.44f), FtRnd(8f, 13f) * (0.45f + 0.6f * s) * Mathf.Min(1f, v.Len / 150f));
                }
                if (v.Len > 120f && FtRnd(0f, 1f) < 0.3f * k)
                    FmAdd(FmSmoke, tip + across * FtRnd(-12f, 12f) + new Vector3(0f, 0f, 20f), way * FtRnd(10f, 60f) + new Vector3(0f, 0f, FtRnd(45f, 85f)), FtRnd(0.7f, 1.2f), FtRnd(11f, 17f));
                if (FtRnd(0f, 1f) < 0.3f * k)
                {
                    Vector3 g = FmAt(v, FtRnd(0.45f, 1f));
                    FmAdd(FmBurn, new Vector3(g.x + FtRnd(-9f, 9f), g.y + FtRnd(-9f, 9f), 0f), Vector3.zero, FtRnd(0.45f, 0.85f), FtRnd(8f, 14f), FtRnd(12f, 22f));
                }
                if (FtRnd(0f, 1f) < 0.7f * k)
                    FmAdd(FmEmber, FmAt(v, FtRnd(0.2f, 1f)), way * FtRnd(60f, 260f) + across * FtRnd(-90f, 90f) + new Vector3(0f, 0f, FtRnd(30f, 150f)), FtRnd(0.4f, 1f), FtRnd(1.2f, 2.4f));
            }
            foreach (var e in game.Enemies.Values)  // parted round whoever it hits
            {
                float s = Game.FtTouch(v.Chain, WeaponId.Flamethrower, e.Disp, e.Radius);
                if (s < 0f || FtRnd(0f, 1f) > 0.55f * k)
                    continue;
                float sd = FtRnd(0f, 1f) < 0.5f ? -1f : 1f;
                FmAdd(FmTongue, Fm3(e.Disp, FtRnd(10f, 30f)) + across * (sd * e.Radius * 0.6f) - way * (e.Radius * 0.5f), across * (sd * FtRnd(70f, 150f)) + way * FtRnd(20f, 90f) + new Vector3(0f, 0f, FtRnd(30f, 120f)), FtRnd(0.18f, 0.32f), FtRnd(8f, 13f), FtRnd(20f, 32f), 0.85f);
            }
        }

        void FmFloor(float t)
        {
            foreach (var g in fmBangs)
            {
                EfDown();
                FanGradient(g.At, 88f, (fmEl == 0 ? new Rgba(0.05f, 0.02f, 0.02f) : FmHeat(0.3f, 1f)).WithAlpha((fmEl == 0 ? 0.62f : fmEl == 1 ? 0.5f : 0.16f) * (1f - FmS(g.T, 0.7f, 1.3f)) * FmS(g.T, 0.03f, 0.12f)), (fmEl == 0 ? new Rgba(0.05f, 0.02f, 0.02f) : FmHeat(0.3f, 1f)).WithAlpha(0f), 32);
                EfUp();
            }
            for (int i = 0; i < fmN; i++)
                if (fmBits[i].K == FmBurn)
                {
                    var q = fmBits[i];
                    float f = q.Life / q.Max;
                    if (fmEl > 0)  // a ring on the wet floor; a cut in the dust
                    {
                        EfDown();
                        if (fmEl == 1) FanGradient(new V2(q.P.x, q.P.y), q.R * 1.5f, FmHeat(0.3f, 0.4f * f), FmHeat(0.3f, 0f), 14);
                        Arc(new V2(q.P.x, q.P.y), q.R * (1.7f - f), 1.5f * f, FmHeat(0.85f, 0.7f * f), 18, q.Seed, fmEl == 1 ? MathX.Tau : 1.6f);
                        EfUp();
                        continue;
                    }
                    EfDown();
                    FanGradient(new V2(q.P.x, q.P.y), q.R * 1.3f, new Rgba(0.06f, 0.03f, 0.02f, 0.5f * Mathf.Min(1f, 2f * f)), new Rgba(0.06f, 0.03f, 0.02f, 0f), 12);
                    EfUp();
                    EfFire(new V2(q.P.x, q.P.y), 0f, q.R * Mathf.Min(1f, 2f * f), q.L * f * Mathf.Min(1f, 5f * (1f - f) + 0.3f), Mathf.Min(1f, 2f * f), t, q.Seed);
                }
        }

        /// The loose flames: the dark and far ones under the stream, the bright over it.
        void FmBits(float t, bool under)
        {
            for (int i = 0; i < fmN; i++)
            {
                var q = fmBits[i];
                float f = q.Life / q.Max, u = 1f - f;
                if (under != (q.K == FmSmoke || q.K == FmCloud))
                    continue;
                if (q.K == FmTongue)
                {
                    Vector3 d = q.V.sqrMagnitude < 1f ? Vector3.forward : q.V.normalized;
                    FmLick(q.P, d * (q.L * (0.55f + 0.6f * u)), q.R * (0.6f + 0.6f * u) * Mathf.Min(1f, 2.5f * f), 0.12f * Mathf.Sin(q.Seed * 5f), q.Heat * (0.35f + 0.65f * f), 0.92f * Mathf.Min(1f, 2.2f * f), t, q.Seed, 6);
                }
                else if (q.K == FmCloud && fmEl == 1)
                    FmDisc(q.P, q.R * (0.35f + 0.25f * u), 1f, 0.9f, 0.85f * Mathf.Min(1f, 2.4f * f), t, q.Seed, 0.12f);
                else if (q.K == FmCloud && fmEl == 2)
                    EfPuff(new V2(q.P.x, q.P.y), q.P.z, q.R * (1f + 1.4f * u), FmHeat(0.7f, 0.16f * f));
                else if (q.K == FmCloud)
                    EfBillow(q.P, q.R * (0.7f + 0.8f * u), 0.2f + 0.72f * f, 0.9f * Mathf.Min(1f, 2.4f * f), t, q.Seed);
                else if (q.K == FmSmoke)
                    EfPuff(new V2(q.P.x, q.P.y), q.P.z, q.R * (0.8f + 1.4f * u), (fmEl == 0 ? new Rgba(0.13f, 0.11f, 0.11f) : FmHeat(0.8f, 1f)).WithAlpha((fmEl == 0 ? 0.2f : 0.13f) * f * Mathf.Min(1f, 6f * u)));
                else if (q.K == FmEmber)
                    EfStick(q.P - q.V * 0.02f, q.P, 0.3f, q.R, FmHeat(0.45f, 0.2f * f), FmHeat(0.6f + 0.4f * f, Mathf.Min(1f, 2f * f)));
            }
        }

        // --- The Forge Drake ---------------------------------------------------------------------------------------------------------------

        /// What licks at its mouth while it waits.
        void FmPilot(Player p, float t)
        {
            if (!fmTipped || p.FtOn)
                return;
            V2 f = V2.FromAngle(p.Aim);
            float a = p.FtCool > 0f ? 0.25f : 1f;
            if (fmEl == 1)
            {
                FmDisc(fmTip - Fm3(f * 4f, 2f), (2.6f + 0.5f * Mathf.Sin(t * 7f)) * a, 1f, 0.8f, 0.95f, t, 1f, 0.1f);
                if (FtRnd(0f, 1f) < 0.12f * a) FmAdd(FmCloud, fmTip - Fm3(f * 3f, 4f), Fm3(f * 8f), 0.5f, 3.4f);
                return;
            }
            if (fmEl == 2)
            {
                for (int i = 0; i < 3; i++)
                {
                    float g = t * 7f + i * MathX.Tau / 3f;
                    Vector3 o = fmTip - Fm3(f * 3f, 2f);
                    FmBand(u => o + FmRound(g + u * 1.7f) * ((3f + 3.5f * u) * a), 8, u => 1.3f * Mathf.Sin(u * MathX.Pi), u => 0.9f, u => 0.9f);
                }
                return;
            }
            for (int i = 0; i < 3; i++)
                FmLick(fmTip - Fm3(f * (7f - 3f * i), 1.4f), Fm3(f * (5f + 2f * i), (11f + 4f * Mathf.Sin(t * 11f + i * 2f)) * a), 4.6f - 0.8f * i, 0.1f * (i - 1), 0.85f, 0.9f * a, t, i * 3f, 5);
            if (p.FtCool > 0f && FtRnd(0f, 1f) < 0.3f)
                FmAdd(FmSmoke, fmTip, Fm3(f * 14f, FtRnd(26f, 40f)), 0.7f, 4f);
        }

        void FmBreath(FtView v, float t)
        {
            System.Func<float, Vector3> at = s => FmAt(v, s);
            System.Func<float, float> gust = s => 1f + 0.16f * Mathf.Sin(t * 27f - s * 15f) + 0.1f * Mathf.Sin(t * 41f - s * 27f);
            FmBand(at, 20, s => (4f + 18f * Mathf.Pow(s, 0.8f)) * gust(s) * (1f - 0.35f * FmS(s, 0.8f, 1f)), s => 0.56f - 0.16f * s, s => 0.72f * (1f - FmS(s, 0.72f, 1f)));
            for (int j = 0; j < 7; j++)  // sheets of it torn off along both sides
            {
                float u = MathX.Fmod(j / 7f + t * 1.9f, 1f), sd = j % 2 == 0 ? 1f : -1f, s = 0.06f + 0.8f * u;
                Vector3 o = FmAt(v, s), d = (FmAt(v, s + 0.05f) - o).normalized, n = new Vector3(-d.y, d.x, 0f) * sd;
                FmLick(o + n * (3f + 10f * s), d * (34f + 30f * s) + n * (10f + 20f * s) + new Vector3(0f, 0f, 6f + 16f * s), 9f + 13f * s, -sd * 0.22f, 0.74f, 0.9f * Mathf.Min(1f, 5f * (1f - u)), t, j * 2.3f, 8);
            }
            FmBand(at, 18, s => (2.8f + 9f * s) * gust(s + 0.3f), s => 0.84f - 0.14f * s, s => 0.9f * (1f - FmS(s, 0.55f, 0.95f)));
            FmBand(at, 14, s => (2f + 3.4f * s) * gust(s + 0.6f), s => 1f, s => 1f - FmS(s, 0.3f, 0.75f));
            FmDisc(fmTip, 5f + 0.8f * Mathf.Sin(t * 33f), 1f, 0.8f, 0.95f, t, 3f, 0.14f);
        }

        /// A tap: a gob of it spat out, rolling over itself.
        void FmGout(Bullet b, float t)
        {
            float age = Game.FtWaveAge(b), r = b.Radius, a = 1f - FmS(age, 0.72f, 1f);
            V2 d = b.Vel.IsZero ? V2.FromAngle(0f) : b.Vel.Normalized(), n = d.Orthogonal();
            float z = Mathf.Lerp(24f, 15f, Mathf.Min(1f, age * 3f));
            for (int j = 0; j < 7; j++)  // the flames it trails, the longest in the middle last
            {
                int m = j < 6 ? (j % 2 == 0 ? 3 - j / 2 : -3 + j / 2) : 0;
                float u = m / 3f;
                FmLick(Fm3(b.Pos + n * (u * r * 0.95f) + d * (r * 0.5f * (1f - u * u)), z + 3f * Mathf.Sin(t * 9f + j)), Fm3(d * (-(34f + 26f * (1f - Mathf.Abs(u))) * (0.6f + 0.5f * age)) + n * (u * 8f), 12f + 16f * age), 11f + 9f * age, 0.12f * u, 0.72f, 0.92f * a, t, b.Id + j * 1.7f, 8);
            }
            for (int j = 0; j < 5; j++)  // its rolling front, bowed
            {
                float u = (j - 2) / 2f;
                EfBillow(Fm3(b.Pos + n * (u * r * 0.85f) + d * (r * 0.35f * (1f - u * u)), z + 2f * Mathf.Sin(t * 11f + j * 2f)), (r * 0.3f + 4f) * (1f - 0.3f * u * u), 0.95f - 0.25f * age - 0.12f * u * u, a, t * 2.4f, b.Id + j * 3f);
            }
            for (int j = 0; j < 7; j++)  // and the crest it throws ahead
            {
                float u = (j - 3) / 3f, w = Mathf.Sin(t * 17f + j * 2.6f);
                FmLick(Fm3(b.Pos + n * (u * r * 0.9f) + d * (r * 0.3f * (1f - u * u)), z - 2f), Fm3(d * (20f + 6f * w + 10f * age) + n * (u * 15f), 9f + 6f * w), 10f + 7f * age, 0.3f * u, 0.95f - 0.15f * age, 0.95f * a, t, b.Id + j * 2.1f, 7);
            }
        }

        Vector3 FmTrailAt(float s)
        {
            float q = Mathf.Clamp01(s) * (fmPath.Count - 1);
            int i = Mathf.Min(fmPath.Count - 2, (int)q);
            return i < 0 ? fmPath[0] : Vector3.Lerp(fmPath[i], fmPath[i + 1], q - i);
        }

        /// The ball: a drake's head of fire on the hunt, its body burning out behind it.
        void FmDrake(Player p, float t)
        {
            if (fmPath.Count < 2)
                return;
            float grow = FmS(fmBall, 0f, 0.28f), px = 1.72f * (0.35f + 0.65f * grow) * (1f + 0.25f * Mathf.Sin(Mathf.Min(1f, fmBall / 0.4f) * 3.14f));
            V2 f = V2.FromAngle(fmWay), n = f.Orthogonal(), o = p.FtBallDisp;
            float dim = fmEl > 0 ? 0.42f : 1f;  // (water and wind darker behind it, so it stands out)
            float z = fmPath[0].z, chomp = 0.5f + 0.5f * Mathf.Sin(t * 15f);
            System.Func<float, Vector3> body = s => { Vector3 q = FmTrailAt(s), sway = Fm3(n * (7f * s * Mathf.Sin(t * 13f - s * 7f)), 5f * s * Mathf.Sin(t * 10f - s * 6f)); return q - Fm3(f * (20f * (1f - s))) + sway; };
            FmBand(body, 18, s => 24f * grow * (0.45f + 0.55f * FmS(s, 0f, 0.2f)) * Mathf.Pow(1f - s, 0.6f) * (1f + 0.12f * Mathf.Sin(t * 24f - s * 16f)), s => dim * (0.58f - 0.2f * s), s => 0.85f * Mathf.Min(1f, 2f * (1f - s)), 60f);
            for (int i = 0; i < 9; i++)  // flames standing off its back
            {
                float s = (i + 1) / 10f;
                Vector3 q = body(s), back = (body(Mathf.Min(1f, s + 0.08f)) - q); back = back.sqrMagnitude < 0.5f ? Fm3(f * -1f) : back.normalized;
                FmLick(q + new Vector3(0f, 0f, 7f * (1f - s)), back * (20f * (1f - 0.5f * s)) + Fm3(n * ((i % 2 == 0 ? 14f : -14f) * (1f - s)), 24f * (1f - 0.55f * s)), 14f * (1f - 0.6f * s), 0.1f, 0.74f * dim, 0.9f * grow, t, i * 1.9f, 7);
            }
            FmBand(body, 16, s => 12f * grow * (0.4f + 0.6f * FmS(s, 0f, 0.2f)) * Mathf.Pow(1f - s, 0.7f), s => dim * (0.96f - 0.3f * s), s => 0.95f * Mathf.Min(1f, 1.6f * (1f - s)), 50f);
            for (int i = 0; i < 8; i++)  // its mane
            {
                float a = -1.9f + 3.8f * i / 7f;
                Vector3 r = Fm3(n * Mathf.Sin(a), Mathf.Cos(a));
                FmLick(Fm3(o - f * 9f * px, z + 5f) + r * (6f * px), Fm3(f * -(24f + 7f * Mathf.Sin(t * 12f + i * 2f))) + r * 17f, 13f * grow, 0.1f * Mathf.Sin(a), 0.8f * dim, 0.95f, t, i * 2.7f, 7);
            }
            if (fmEl == 2)
                FmTwister(o, 32f * grow, 46f, t, 0.75f);
            float nod = 0.1f * Mathf.Sin(t * 7f);
            V2 back0 = o - f * (7f * px);
            wpHot = default(Rgba);
            WpLoose(FmHeadJaws[fmEl], back0 + f * (1.8f * px), fmWay, z - 1.5f * px, 1f, px, 0f, nod - 0.25f - 0.5f * chomp, null, 0f, FmEdge);
            WpLoose(FmHeads[fmEl], back0, fmWay, z, 1f, px, 0.12f * Mathf.Sin(t * 6f), nod + 0.16f * chomp, null, 0f, FmEdge);
            FmLick(Fm3(back0 + f * (6f * px), z - 0.5f * px), Fm3(f * (20f + 10f * chomp), 2f), 9f * px * 0.6f, 0f, 1f, 0.9f * chomp * grow, t, 4f, 6);
        }

        void FmBurst(V2 at, float r)
        {
            fmBangs.Add(new FmBang { At = at, R = r > 1f ? r : 90f, Way = Mathf.Cos(fmWay) >= 0f ? 0.5f : MathX.Pi - 0.5f });
            for (int i = 0; i < (FmSun ? 44 : 34); i++)
            {
                V2 d = V2.FromAngle(FtRnd(0f, 6.28f));
                FmAdd(FmEmber, Fm3(at + d * 10f, FtRnd(10f, 40f)), Fm3(d * FtRnd(60f, 330f), FtRnd(20f, 220f)), FtRnd(0.5f, 1.2f), FtRnd(1.4f, 2.9f));
            }
            if (FmSun)
                return;
            for (int i = 0; i < 14; i++)
            {
                V2 d = V2.FromAngle(i * 2.4f);
                FmAdd(FmCloud, Fm3(at + d * FtRnd(4f, 30f), FtRnd(12f, 34f)), Fm3(d * FtRnd(40f, 190f), FtRnd(50f, 170f)), FtRnd(0.3f, 0.55f), FtRnd(11f, 17f));
                if (i % 2 == 0) FmAdd(FmSmoke, Fm3(at + d * FtRnd(4f, 30f), FtRnd(20f, 44f)), Fm3(d * FtRnd(10f, 50f), FtRnd(50f, 90f)), FtRnd(0.8f, 1.3f), FtRnd(16f, 24f));
                if (i % 2 == 1) FmAdd(FmBurn, Fm3(at + d * FtRnd(16f, 72f)), Vector3.zero, FtRnd(0.6f, 1.1f), FtRnd(10f, 16f), FtRnd(18f, 30f));
            }
        }

        /// The drake's end: it rears up out of the blast with its wings thrown open.
        void FmPyre(FmBang g, float t)
        {
            float u = g.T, e = 1f - Mathf.Exp(-u * 11f), a = 1f - FmS(u, 0.3f, 0.62f);
            if (u < 0.08f)
                FmDisc(Fm3(g.At, 26f), 26f + 420f * u, 1f, 0.85f, 1f - u / 0.1f, t, 2f);
            if (fmEl == 2 && a > 0f)
                FmTwister(g.At, g.R * e, 60f, t, a);
            if (a <= 0f)
                return;
            EfWave(g.At, g.R * e, 24f * a, fmEl == 0 ? new Rgba(1f, 0.62f, 0.2f, 0.8f * a) : FmHeat(0.72f, 0.8f * a), 44);
            for (int i = 0; i < 20; i++)
            {
                V2 d = V2.FromAngle(i * MathX.Tau / 20f + 0.1f);
                FmLick(Fm3(g.At + d * ((g.R - 10f) * e), 2f), Fm3(d * 20f, (34f + 9f * Mathf.Sin(i * 4f)) * a), 19f * a + 2f, 0.12f * Mathf.Sin(i * 3f), 0.72f, a, t, i * 1.3f, 7);
            }
            V2 f = V2.FromAngle(g.Way), side = new V2(1f, 0f);  // (its wings open across the screen)
            float up = FmS(u, 0.02f, 0.2f), fold = 1f - FmS(u, 0.28f, 0.6f);
            for (int s = -1; s <= 1; s += 2)
                for (int i = 6; i >= 0; i--)
                {
                    float k = i / 6f, an = Mathf.Lerp(0.12f, 1.25f, 1f - k) + 0.25f * (1f - up), len = (74f - 26f * k * k + 22f * (1f - k)) * up;
                    Vector3 root = Fm3(g.At + side * (s * (5f + 14f * k)), 24f + 26f * up), w = new Vector3(side.X * s * Mathf.Cos(an), 0f, Mathf.Sin(an)) * len;
                    FmLick(root, w, (17f - 4f * k) * fold + 1f, -s * 0.28f, (0.88f - 0.1f * k) * (fmEl > 0 ? 0.5f : 1f), fold, t, i + 9f * s, 9);
                }
            float px = (1.9f + 0.9f * up) * (0.4f + 0.6f * fold), z = 26f + 46f * up;
            if (fold > 0.25f)
            {
                V2 at = g.At - f * (12f * px);
                for (int i = 0; i < 5; i++)
                    FmLick(Fm3(g.At + side * ((i - 2) * 5f), 16f), new Vector3((i - 2) * 2f, 0f, z - 6f), 17f, 0.05f * (i - 2), fmEl > 0 ? 0.35f : 0.8f, fold, t, i * 3f, 8);
                WpLoose(FmHeadJaws[fmEl], at + f * (1.8f * px), g.Way, z - 1.5f * px, Mathf.Min(1f, fold * 1.6f), px, 0f, -0.55f, null, 0f, FmEdge);
                WpLoose(FmHeads[fmEl], at, g.Way, z, Mathf.Min(1f, fold * 1.6f), px, 0f, 0.5f, null, 0f, FmEdge);
            }
        }

        // --- The Water Gun's and the Gale Gun's --------------------------------------------------------------------------------------------

        /// What the jet and the gale throw off as they run.
        void FmSpray(Player p, FtView v, float k)
        {
            Vector3 tip = FmAt(v, 1f), way = (tip - FmAt(v, 0.85f)).normalized, across = new Vector3(-way.y, way.x, 0f);
            for (int i = 0; i < Mathf.RoundToInt((fmEl == 1 ? 4f : 3f) * k); i++)
            {
                float s = FtRnd(0.05f, 1f), side = FtRnd(-1f, 1f);
                Vector3 at = FmAt(v, s) + across * (side * FmHalf(s));
                if (fmEl == 1)
                    FmAdd(FmEmber, at, way * FtRnd(120f, 300f) + across * (side * 60f) + new Vector3(0f, 0f, FtRnd(20f, 110f)), FtRnd(0.25f, 0.5f), FtRnd(1f, 2.1f));
                else if (i == 0)
                    FmAdd(FmTongue, at + new Vector3(0f, 0f, FtRnd(-4f, 8f)), way * FtRnd(220f, 380f) + across * (side * 150f * s), FtRnd(0.16f, 0.3f), 4f + 6f * s, 26f + 24f * s, 0.85f);
                else
                    FmAdd(FmEmber, at, way * FtRnd(200f, 420f) + across * (side * 120f * s), FtRnd(0.2f, 0.4f), FtRnd(0.8f, 1.7f));
            }
            if (fmEl == 1 && v.Len > Game.FtDetachMin)
                for (int i = 0; i < Mathf.RoundToInt(3f * k); i++)
                {
                    Vector3 d = Fm3(V2.FromAngle(FtRnd(0f, 6.28f)));
                    FmAdd(i == 0 ? FmCloud : FmEmber, tip + d * FtRnd(2f, 10f), d * FtRnd(40f, 130f) + new Vector3(0f, 0f, FtRnd(60f, 190f)), FtRnd(0.3f, 0.6f), i == 0 ? FtRnd(5f, 9f) : FtRnd(1.3f, 2.5f));
                }
            if (FtRnd(0f, 1f) < 0.3f * k)
                FmAdd(FmSmoke, tip + across * (FtRnd(-1f, 1f) * FmHalf(1f)) + new Vector3(0f, 0f, 8f), way * FtRnd(20f, 70f) + new Vector3(0f, 0f, FtRnd(10f, 30f)), FtRnd(0.4f, 0.8f), FtRnd(9f, 15f));
            if (fmEl == 2 && FtRnd(0f, 1f) < 0.35f * k)
            {
                float s = FtRnd(0.3f, 1f);
                Vector3 g = FmAt(v, s) + across * (FtRnd(-1f, 1f) * FmHalf(s));
                FmAdd(FmBurn, new Vector3(g.x, g.y, 0f), Vector3.zero, FtRnd(0.3f, 0.5f), FtRnd(8f, 14f));
            }
            foreach (var e in game.Enemies.Values)
            {
                if (Game.FtTouch(v.Chain, FmId, e.Disp, e.Radius) < 0f || FtRnd(0f, 1f) > 0.55f * k)
                    continue;
                float sd = FtRnd(0f, 1f) < 0.5f ? -1f : 1f;
                FmAdd(FmTongue, Fm3(e.Disp, FtRnd(10f, 30f)) + across * (sd * e.Radius * 0.6f) - way * (e.Radius * 0.5f), across * (sd * FtRnd(80f, 170f)) + way * FtRnd(20f, 90f) + new Vector3(0f, 0f, FtRnd(40f, 130f)), FtRnd(0.18f, 0.32f), FtRnd(6f, 10f), FtRnd(18f, 28f), 0.85f);
            }
        }

        /// Where the jet lands: a crown of water standing up off the floor, as wide as its splash.
        void FmSplash(Vector3 tip, float t)
        {
            V2 o = new V2(tip.x, tip.y);
            const float r = Game.FtSplashR;
            EfDown();
            FanGradient(o, r * 1.15f, FmHeat(0.45f, 0.75f), FmHeat(0.25f, 0f), 28);
            for (int i = 0; i < 3; i++)
            {
                float u = MathX.Fmod(t * 2.4f + i / 3f, 1f);
                Arc(o, r * (0.25f + 0.85f * u), 2.6f * (1f - u) + 0.4f, FmHeat(0.9f, 0.9f * (1f - u)), 30, 0f, MathX.Tau);
            }
            EfUp();
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < 12; i++)
                {
                    float a = (i + 0.5f * pass) * MathX.Tau / 12f + pass * 0.3f, h = 0.75f + 0.35f * Mathf.Sin(t * 21f + i * 2.4f + pass);
                    V2 d = V2.FromAngle(a);
                    FmLick(Fm3(o + d * (r * (pass == 0 ? 0.5f : 0.22f)), 1f), Fm3(d * (r * (pass == 0 ? 0.62f : 0.34f) * h), (pass == 0 ? 19f : 30f) * h), pass == 0 ? 10f : 8f, 0f, pass == 0 ? 0.6f : 0.8f, 0.9f, t, i * 1.9f + pass * 20f, 6);
                }
            FmDisc(Fm3(o, 9f), 8f + 1.2f * Mathf.Sin(t * 27f), 1f, 1f, 0.95f, t, 2f, 0.16f);
        }

        /// The sea drake's breath: a thick rope of water, foam winding round it, sheets of spray tearing off.
        void FmJet(FtView v, float t)
        {
            System.Func<float, Vector3> at = s => FmAt(v, s);
            System.Func<float, float> gust = s => 1f + 0.09f * Mathf.Sin(t * 29f - s * 21f) + 0.05f * Mathf.Sin(t * 47f - s * 37f);
            FmBand(at, 24, s => (FmHalf(s) * 1.35f + 2f) * gust(s), s => 0.3f, s => 0.9f);
            for (int j = 0; j < 6; j++)
            {
                float u = MathX.Fmod(j / 6f + t * 2.3f, 1f), sd = j % 2 == 0 ? 1f : -1f, s = 0.05f + 0.8f * u;
                Vector3 o = FmAt(v, s), d = (FmAt(v, s + 0.05f) - o).normalized, n = new Vector3(-d.y, d.x, 0f) * sd;
                FmLick(o + n * (FmHalf(s) * 0.8f), d * 34f + n * 13f + new Vector3(0f, 0f, 7f), 7f, -sd * 0.2f, 0.66f, 0.9f * Mathf.Min(1f, 5f * (1f - u)), t, j * 2.3f, 7);
            }
            FmBand(at, 22, s => FmHalf(s) * 0.85f * gust(s + 0.3f), s => 0.5f, s => 0.95f);
            for (int j = 0; j < 3; j++)  // foam, turning round it
            {
                float ph = j * MathX.Tau / 3f;
                FmBand(s => { Vector3 o = FmAt(v, s), d = (FmAt(v, Mathf.Min(1f, s + 0.04f)) - FmAt(v, Mathf.Max(0f, s - 0.04f))).normalized; float a = s * v.Len / 17f - t * 22f + ph; return o + new Vector3(-d.y, d.x, 0f) * (Mathf.Cos(a) * FmHalf(s) * 0.95f) + new Vector3(0f, 0f, Mathf.Sin(a) * FmHalf(s) * 0.5f); }, 46, s => 1.9f - 0.7f * s, s => 0.9f, s => 0.85f);
            }
            FmBand(at, 18, s => (2.4f - 1f * s) * gust(s + 0.6f), s => 1f, s => 0.95f);
            FmDisc(fmTip, 5.4f + 0.7f * Mathf.Sin(t * 33f), 1f, 0.95f, 0.95f, t, 3f, 0.14f);
            FmSplash(FmAt(v, 1f), t);
        }

        /// Crescents of wind, cutting their way out along the stream.
        void FmCuts(FtView v, float t, int count)
        {
            for (int j = 0; j < count; j++)
            {
                float u = MathX.Fmod((float)j / count + t * 2.1f, 1f), s0 = 0.12f + 0.84f * u, a = Mathf.Min(1f, 6f * u) * Mathf.Min(1f, 3.2f * (1f - u)), w = FmHalf(s0) * 0.96f;
                Vector3 o = FmAt(v, s0), d = (FmAt(v, Mathf.Min(1f, s0 + 0.05f)) - FmAt(v, s0 - 0.05f)).normalized, n = new Vector3(-d.y, d.x, 0f);
                for (int k = 0; k < 2; k++)
                {
                    float back = k * 7f, thick = (k == 0 ? 3.6f : 2f) * (0.6f + 0.7f * s0);
                    FmBand(q => { float x = 2f * q - 1f; return o + n * (x * w) + d * (w * 0.42f * (1f - x * x) - back) + new Vector3(0f, 0f, 5f * (1f - x * x)); }, 18, q => thick * Mathf.Sin(q * MathX.Pi), q => k == 0 ? 1f : 0.55f, q => a * (k == 0 ? 0.95f : 0.6f));
                }
            }
        }

        /// The wind drake's breath: a wide fan of streaming wind, crescents cutting out through it.
        void FmGale(FtView v, float t)
        {
            FmBand(s => FmAt(v, s), 18, s => FmHalf(s) * 1.05f, s => 0.3f, s => 0.16f * (1f - FmS(s, 0.7f, 1f)));
            const int lines = 11;
            for (int j = 0; j < lines; j++)
            {
                float x = 2f * j / (lines - 1) - 1f, ph = j * 2.4f;
                FmBand(s => { Vector3 o = FmAt(v, s), d = (FmAt(v, Mathf.Min(1f, s + 0.05f)) - FmAt(v, Mathf.Max(0f, s - 0.05f))).normalized; return o + new Vector3(-d.y, d.x, 0f) * ((x * 0.93f + 0.07f * Mathf.Sin(s * 7f - t * 13f + ph)) * FmHalf(s)) + new Vector3(0f, 0f, 6f * s * Mathf.Sin(s * 5f - t * 9f + ph)); },
                    22, s => (1.3f + 5f * s) * (0.5f + 0.5f * Mathf.Sin(s * 9f - t * 21f + ph * 1.7f)) + 0.5f, s => 0.62f + 0.2f * (1f - s), s => 0.66f * (1f - FmS(s, 0.72f, 1f)) * (0.55f + 0.45f * Mathf.Sin(s * 9f - t * 21f + ph * 1.7f)));
            }
            FmCuts(v, t, 4);
            FmBand(s => FmAt(v, s * 0.35f), 8, s => 4f * (1f - s) + 1f, s => 1f, s => 0.8f * (1f - s));
        }

        /// A tap of the sea drake's: a breaking wave; of the wind drake's: three claws of wind abreast.
        void FmCrest(Bullet b, float t)
        {
            float age = Game.FtWaveAge(b), r = b.Radius, a = 1f - FmS(age, 0.76f, 1f);
            V2 d = b.Vel.IsZero ? V2.FromAngle(0f) : b.Vel.Normalized(), n = d.Orthogonal();
            if (fmEl == 2)
            {
                for (int k = 2; k >= 0; k--)
                {
                    float back = 15f * k, w = r * (1f - 0.12f * k), z = 24f - 5f * k;
                    FmBand(q => { float x = 2f * q - 1f; return Fm3(b.Pos + n * (x * w) + d * (w * 0.45f * (1f - x * x) - back), z + 4f * (1f - x * x)); }, 22, q => (7.5f - 1.6f * k) * Mathf.Sin(q * MathX.Pi), q => 1f - 0.2f * k, q => a * (0.95f - 0.2f * k));
                }
                for (int i = 0; i < 8; i++)
                {
                    float x = (i - 3.5f) / 3.5f;
                    FmLick(Fm3(b.Pos + n * (x * r * 0.9f) + d * (r * 0.38f * (1f - x * x) - 6f), 20f), Fm3(d * -(30f + 12f * Mathf.Sin(t * 13f + i * 2f)) + n * (x * 10f), 0f), 6f, 0.2f * x, 0.7f, 0.8f * a, t, b.Id + i * 1.7f, 6);
                }
                return;
            }
            float wide = r * 1.15f + 4f;
            for (int i = 0; i < 7; i++)  // the water it draws along
            {
                float x = (i - 3f) / 3f;
                FmLick(Fm3(b.Pos + n * (x * wide * 0.85f), 5f), Fm3(d * -(30f + 8f * Mathf.Sin(t * 11f + i * 2f)) * (1f - 0.35f * x * x), 2f), 11f, 0.1f * x, 0.45f, 0.85f * a, t, b.Id + i * 2f, 6);
            }
            for (int k = 0; k < 3; k++)  // its face, its shoulder, its white lip curling over
            {
                float up = k == 0 ? 6f : k == 1 ? 15f : 23f, on = k == 0 ? 0f : k == 1 ? 3f : 9f;
                FmBand(q => { float x = 2f * q - 1f, m = 1f - x * x; return Fm3(b.Pos + n * (x * wide) + d * (wide * 0.5f * m + on * m), 3f + up * (0.35f + 0.65f * m) + 1.5f * Mathf.Sin(t * 15f + x * 7f)); }, 18, q => (k == 2 ? 4.4f : 8f) * (0.25f + 0.75f * Mathf.Sin(q * MathX.Pi)), q => k == 0 ? 0.28f : k == 1 ? 0.52f : 0.98f, q => a);
            }
            for (int i = 0; i < 7; i++)
            {
                float x = (i - 3f) / 3f, m = 1f - x * x;
                FmLick(Fm3(b.Pos + n * (x * wide * 0.95f) + d * (wide * 0.5f * m + 8f * m), 7f + 16f * m), Fm3(d * (13f + 4f * Mathf.Sin(t * 19f + i * 2.6f)) + n * (x * 8f), -5f + 9f * Mathf.Sin(t * 12f + i)), 6f, 0.2f * x, 0.9f, a, t, b.Id + i * 1.3f, 5);
            }
        }

        /// A whirlwind standing on the floor.
        void FmTwister(V2 o, float r, float tall, float t, float a)
        {
            EfDown();
            for (int i = 0; i < 3; i++)
                Arc(o, r * (0.5f + 0.25f * i), 1.8f, FmHeat(0.8f, 0.55f * a), 24, -t * (9f - 2f * i) + i * 2f, 3.6f);
            EfUp();
            for (int j = 0; j < 5; j++)
            {
                float ph = j * MathX.Tau / 5f;
                FmBand(s => Fm3(o + V2.FromAngle(ph + s * 5.2f - t * 11f) * (r * (0.34f + 0.66f * s * s + 0.05f * Mathf.Sin(t * 8f + s * 6f))), 2f + tall * s), 20, s => (1.6f + 3.4f * s) * Mathf.Sin(Mathf.Clamp01(s * 1.1f) * 2.9f), s => 0.75f + 0.25f * s, s => a * 0.85f * Mathf.Min(1f, 4f * (1f - s)));
            }
        }

        // --- The Sunspiral -----------------------------------------------------------------------------------------------------------------

        void FmSpiral(FtView v, float t)
        {
            int strands = fmEl == 2 ? 4 : 3;
            const int n = 44;
            float flat = fmEl == 2 ? 0.24f : 0.85f, pitch = fmEl == 2 ? 44f : 21f;
            V2 eye = new V2(pvFwd.x, pvFwd.y);
            System.Func<int, float, float> turn = (j, s) => j * MathX.Tau / strands + s * v.Len / pitch - t * 19f;
            System.Func<float, float> wide = s => (fmEl == 1 ? FmHalf(s) * 1.25f + 2.5f * (1f - FmS(s, 0f, 0.1f)) : fmEl == 2 ? FmHalf(s) * 0.92f : 2.5f + 15.5f * Mathf.Pow(s, 0.75f)) * (1f + 0.07f * Mathf.Sin(t * 17f - s * 9f));
            System.Func<int, float, Vector3> at = (j, s) =>
            {
                Vector3 o = FmAt(v, s), d = (FmAt(v, Mathf.Min(1f, s + 0.04f)) - FmAt(v, Mathf.Max(0f, s - 0.04f))).normalized;
                float a = turn(j, s), r = wide(s);
                return o + new Vector3(-d.y, d.x, 0f) * (Mathf.Cos(a) * r) + new Vector3(0f, 0f, Mathf.Sin(a) * r * flat);
            };
            FmBand(s => FmAt(v, s), 18, s => wide(s) * 1.2f, s => 0.4f, s => (fmEl == 2 ? 0.1f : 0.24f) * (1f - FmS(s, 0.8f, 1f)) * FmS(s, 0f, 0.12f));
            for (int pass = 0; pass < 2; pass++)  // the far side of the twist, its heart, the near side
            {
                if (pass == 1)
                {
                    FmBand(s => FmAt(v, s), 18, s => (fmEl == 1 ? 5.2f - 2f * s : 4.6f + 2f * s) + 0.7f * Mathf.Sin(t * 31f - s * 19f), s => 0.8f, s => (fmEl == 2 ? 0.35f : 0.8f) * (1f - FmS(s, 0.82f, 1f)));
                    FmBand(s => FmAt(v, s), 14, s => 2.1f + 0.8f * s, s => 1f, s => 1f - FmS(s, 0.85f, 1f));
                }
                for (int j = 0; j < strands; j++)
                    for (int i = 0; i < n; i++)
                    {
                        float s0 = (float)i / n, s1 = (i + (fmEl == 2 ? 1f : 1.6f)) / n, a = turn(j, s0 + 0.4f / n);
                        Vector3 c = FmAt(v, s0), dd = (FmAt(v, Mathf.Min(1f, s0 + 0.04f)) - FmAt(v, Mathf.Max(0f, s0 - 0.04f))).normalized;
                        float deep = (-dd.y * pvFwd.x + dd.x * pvFwd.y) * Mathf.Cos(a) + pvFwd.z * Mathf.Sin(a);
                        if (deep > 0f != (pass == 0))
                            continue;
                        float w = (fmEl == 1 ? 4.6f - 2f * s0 : fmEl == 2 ? 2.4f + 5f * s0 : 3f + 7.5f * s0) * (0.8f + 0.2f * Mathf.Abs(deep)), h = (pass == 0 ? 0.42f : 0.8f) - 0.2f * s0, o = (pass == 0 ? 0.75f : 0.98f) * (1f - FmS(s0, 0.9f, 1f));
                        FmBand(u => at(j, Mathf.Min(1f, Mathf.Lerp(s0, s1, u))), 2, u => w, u => h, u => o);
                        if (pass == 1 && i % 5 == 2)  // flames thrown off it by the spin
                        {
                            Vector3 q = at(j, s0), out_ = (q - c).normalized;
                            FmLick(q, dd * (16f + 16f * s0) + out_ * (11f + 10f * s0), 6f + 6f * s0, 0.2f, 0.68f, 0.85f * o, t, i + j * 7f, 5);
                        }
                    }
            }
            Vector3 tip = FmAt(v, 1f);
            if (fmEl == 1)
            {
                FmSplash(tip, t);
                return;
            }
            if (fmEl == 2)
            {
                FmCuts(v, t, 3);
                return;
            }
            for (int i = 0; i < 11; i++)  // it opens like a flower where it ends
            {
                float a = i * MathX.Tau / 11f - t * 7f;
                Vector3 d = FmRound(a), sd = FmRound(a - 1.3f);
                FmLick(tip + d * 3f, d * (19f + 5f * Mathf.Sin(t * 14f + i * 2f)) + sd * 15f, 11f, -0.35f, 0.76f, 0.92f, t, i * 1.3f, 7);
            }
            FmDisc(tip, 8f + Mathf.Sin(t * 23f), 1f, 0.72f, 0.95f, t, 5f, 0.1f);
        }

        /// A tap: a hoop of fire rolled out of the palm, widening as it goes.
        void FmHoop(Bullet b, float t)
        {
            float age = Game.FtWaveAge(b), r = b.Radius, a = 1f - FmS(age, 0.74f, 1f);
            V2 d = b.Vel.IsZero ? V2.FromAngle(0f) : b.Vel.Normalized(), n = d.Orthogonal();
            Vector3 o = Fm3(b.Pos, Mathf.Lerp(28f, Mathf.Max(18f, r * 0.9f), Mathf.Min(1f, age * 2.4f)));
            float tall = Mathf.Min(1f, 34f / r);
            o.z = Mathf.Lerp(28f, Mathf.Max(16f, r * 0.9f * tall), Mathf.Min(1f, age * 2.4f));
            System.Func<float, Vector3> round = g => Fm3(n * (0.94f * Mathf.Cos(g)) + d * (0.42f * Mathf.Cos(g)), 0.96f * tall * Mathf.Sin(g));
            const int m = 15;
            for (int i = 0; i < m; i++)
            {
                float g = i * MathX.Tau / m + t * 9f;
                FmLick(o + round(g) * r, Fm3(d * -(20f + 13f * age)) + round(g + 1.4f) * 15f, 9f + 5f * age, 0.2f, 0.7f, 0.92f * a, t, i * 2.1f + b.Id, 6);
            }
            for (int k = 0; k < 2; k++)
            {
                float w = k == 0 ? 3.4f + 2.6f * age : 1.5f + age, h = k == 0 ? 0.76f : 1f;
                FmBand(u => o + round(u * MathX.Tau + t * 6f) * (r * (1f + 0.04f * Mathf.Sin(u * 18.85f + t * 12f))), 30, u => w, u => h, u => a);
            }
            for (int i = 0; i < 4; i++)  // spokes of light, turning
            {
                float g = i * MathX.Pi / 2f - t * 7f;
                EfStick(o + round(g) * (r * 0.9f), o + round(g + 0.5f) * (r * 0.3f), 1.8f, 0.2f, FmHeat(0.9f, 0.8f * a), FmHeat(0.6f, 0f));
            }
        }

        /// A golden hoop round the sun, its far half or its near one.
        void FmOrbit(Vector3 o, float r, float yaw, float tip, float spin, bool far, float a)
        {
            Vector3 x = new Vector3(Mathf.Cos(yaw), Mathf.Sin(yaw), 0f), y = new Vector3(-Mathf.Sin(yaw) * Mathf.Cos(tip), Mathf.Cos(yaw) * Mathf.Cos(tip), Mathf.Sin(tip));
            const int m = 44;
            Rgba gold = fmEl == 1 ? new Rgba(0.86f, 0.91f, 1f, a) : fmEl == 2 ? new Rgba(0.5f, 0.86f, 0.72f, a) : new Rgba(0.96f, 0.74f, 0.27f, a), dark = fmEl == 1 ? new Rgba(0.4f, 0.47f, 0.64f, a) : fmEl == 2 ? new Rgba(0.2f, 0.45f, 0.38f, a) : new Rgba(0.6f, 0.34f, 0.12f, a);
            for (int i = 0; i < m; i++)
            {
                float g0 = i * MathX.Tau / m, g1 = (i + 1.08f) * MathX.Tau / m;
                Vector3 p0 = x * Mathf.Cos(g0) + y * Mathf.Sin(g0), p1 = x * Mathf.Cos(g1) + y * Mathf.Sin(g1);
                if (Vector3.Dot(p0 + p1, pvFwd) > 0f != far)
                    continue;
                EfStick(o + p0 * r, o + p1 * r, 2.9f, 2.9f, far ? dark : gold, far ? dark : gold);
                if (MathX.Fmod(i + spin * 7f, 5.5f) < 1f)  // its points
                    EfStick(o + p0 * r, o + p0 * (r + 8f), 3f, 0.3f, far ? dark : gold, FmHeat(0.95f, a));
            }
        }

        /// The ball: a small sun in two golden hoops.
        void FmSol(Player p, float t)
        {
            float grow = FmS(fmBall, 0f, 0.3f), r = 21f * grow * (1f + 0.3f * Mathf.Sin(Mathf.Min(1f, fmBall / 0.42f) * 3.14f));
            Vector3 o = fmPath.Count > 0 ? fmPath[0] : Fm3(p.FtBallDisp, 30f);
            if (fmPath.Count > 2)
                FmBand(FmTrailAt, 14, s => r * 0.95f * Mathf.Pow(1f - s, 0.8f), s => 0.55f - 0.4f * s, s => 0.6f * (1f - s) * FmS(s, 0.02f, 0.2f), 70f);
            for (int k = 0; k < 2; k++)
                FmOrbit(o, (k == 0 ? 33f : 39f) * (1.5f - 0.5f * grow), t * (k == 0 ? 1.9f : -1.4f) + k, k == 0 ? 0.55f : -0.8f, t * (k == 0 ? 1f : -1f), true, grow);
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < 15; i++)  // its crown, turning
                {
                    float a = i * MathX.Tau / 15f + t * (pass == 0 ? 0.9f : -1.4f) + pass * 0.2f, l = (pass == 0 ? 19f : 11f) * (0.8f + 0.35f * Mathf.Sin(t * 9f + i * 2.4f + pass));
                    Vector3 d = FmRound(a), sd = FmRound(a + (pass == 0 ? -1.2f : 1.2f));
                    FmLick(o + d * (r * 0.78f), d * (l * grow) + sd * (8f * grow), (pass == 0 ? 13f : 9f) * grow, pass == 0 ? 0.3f : -0.3f, pass == 0 ? 0.55f : 0.84f, 0.95f, t, i * 1.7f + pass * 30f, 7);
                }
            if (fmEl == 2)
                FmTwister(p.FtBallDisp, 32f * grow, 52f, t, 0.9f);
            FmDisc(o, r, 0.97f, 0.6f, 1f, t, 2f, 0.02f);
            for (int i = 0; i < 6; i++)  // the churn of its face
            {
                float h = (i - 2.5f) / 3f, half = Mathf.Sqrt(1f - h * h) * 0.86f, go = MathX.Fmod(t * (0.5f + 0.13f * i) + i * 0.37f, 1f), c0 = -1f + 2f * go;
                FmBand(s => { float x = Mathf.Clamp(c0 + (s - 0.5f) * 0.9f, -1f, 1f) * half; return o + FmRound(0f) * (x * r) + FmRound(MathX.Pi / 2f) * ((h + 0.07f * Mathf.Sin(x * 9f + i * 2f + t * 4f)) * r); }, 9, s => r * 0.1f * Mathf.Sin(s * MathX.Pi), s => i % 2 == 0 ? 0.62f : 0.99f, s => 0.75f * Mathf.Sin(go * MathX.Pi));
            }
            for (int i = 0; i < 4; i++)  // loops of fire leaping off its face and back
            {
                float u = MathX.Fmod(t * 1.1f + i * 0.25f, 1f), a = i * 1.9f + Mathf.Floor(t * 1.1f + i * 0.25f) * 2.3f, h = Mathf.Sin(u * MathX.Pi);
                FmBand(s => { Vector3 q = FmRound(a + (s - 0.5f) * 0.9f); return o + q * (r * (0.92f + 0.62f * h * Mathf.Sin(s * MathX.Pi))); }, 10, s => 2.1f * h, s => 0.86f, s => 0.95f * h);
            }
            for (int k = 0; k < 2; k++)
                FmOrbit(o, (k == 0 ? 33f : 39f) * (1.5f - 0.5f * grow), t * (k == 0 ? 1.9f : -1.4f) + k, k == 0 ? 0.55f : -0.8f, t * (k == 0 ? 1f : -1f), false, grow);
        }

        /// The sun's end: drawn in to a point, then a flare with rays all round it.
        void FmNova(FmBang g, float t)
        {
            float u = g.T;
            Vector3 o = Fm3(g.At, 30f);
            if (u < 0.07f)
            {
                FmDisc(o, 26f * (1f - u / 0.09f), 1f, 0.9f, 1f, t, 2f);
                return;
            }
            u -= 0.07f;
            float e = 1f - Mathf.Exp(-u * 10f), a = 1f - FmS(u, 0.22f, 0.6f);
            if (a <= 0f)
                return;
            EfWave(g.At, g.R * e, 30f * a, fmEl == 0 ? new Rgba(1f, 0.8f, 0.36f, 0.9f * a) : FmHeat(0.85f, 0.9f * a), 48); EfWave(g.At, g.R * 0.69f * e, 18f * a, fmEl == 0 ? new Rgba(0.97f, 0.3f, 0.4f, 0.7f * a) : FmHeat(0.4f, 0.7f * a), 40);
            for (int i = 0; i < 22; i++)  // fire laid over in a turning ring
            {
                V2 d = V2.FromAngle(i * MathX.Tau / 22f + 2.2f * e), s = d.Orthogonal();
                FmLick(Fm3(g.At + d * ((g.R - 12f) * e), 3f), Fm3(d * 14f + s * 24f, 22f * a), 17f * a + 2f, 0.25f, 0.7f, a, t, i * 1.3f, 7);
            }
            for (int i = 0; i < 24; i++)
            {
                float l = (i % 2 == 0 ? 108f : 70f) * e;
                Vector3 d = FmRound(i * MathX.Tau / 24f + 0.35f * e);
                Vector3 at = o + d * (l * 0.55f * e * (1f - a) + 8f);
                EfStick(at, o + d * l, (i % 2 == 0 ? 8f : 5f) * a, 0.3f, FmHeat(1f, 0.95f * a), FmHeat(0.62f, 0.1f * a));
            }
            FmDisc(o, (14f + 12f * e) * Mathf.Max(0.1f, a), 1f, 0.75f, a, t, 2f, 0.03f);
            V2 c = g.At;
            WpLoose(FmRingOf[fmEl], c, 0f, 8f + 10f * e, Mathf.Clamp01(a * 1.5f), 1.5f + 5.4f * e, 3f * e, 8f, "SunLit", 0f, FmEdge, FmHeat(0.95f, 1f));
        }

        // --- Light -------------------------------------------------------------------------------------------------------------------------

        static Rgba FmGlowInk => fmEl == 1 ? new Rgba(0.16f, 0.6f, 1f) : fmEl == 2 ? new Rgba(0.45f, 0.95f, 0.75f) : FmSun ? new Rgba(1f, 0.55f, 0.25f) : new Rgba(1f, 0.42f, 0.1f);

        bool FmGlow()
        {
            if (!FmOn)
                return false;
            var p = game.Me;
            FtView v;
            if (p == null || !ftViews.TryGetValue(p.Id, out v))
                return true;
            var ink = FmGlowInk;
            if (v.On && v.Len > 12f)
                for (int i = 0; i <= 5; i++)
                {
                    Vector3 q = FmAt(v, i / 5f);
                    EfPuff(new V2(q.x, q.y), q.z, 15f + 21f * i / 5f, ink.WithAlpha(0.2f));
                }
            if (fmTipped)
                EfPuff(new V2(fmTip.x, fmTip.y), fmTip.z, 10f + 12f * fmFire, ink.WithAlpha((0.2f + 0.25f * fmFire) * (p.FtCool > 0f || FmSun && p.FtBallOn ? 0.2f : 1f)));
            if (p.FtBallOn)
                EfPuff(p.FtBallDisp, 30f, 62f, ink.WithAlpha(0.34f));
            foreach (var b in game.Bullets.Values)
                if (Game.IsFtWave(b.Kind))
                    EfPuff(b.Pos, 18f, Mathf.Min(64f, b.Radius * 1.7f + 8f), ink.WithAlpha(0.28f * (1f - FmS(Game.FtWaveAge(b), 0.7f, 1f))));
            foreach (var g in fmBangs)
                if (g.T < 0.5f)
                    EfPuff(g.At, 34f, 70f + 60f * g.T, ink.WithAlpha(0.6f * (1f - g.T * 2f)));
            return true;
        }

        void FmLights(float t)
        {
            float ink0 = 1f;
            if (!FmOn || game.Me == null)
                return;
            var p = game.Me;
            FtView v;
            if (!ftViews.TryGetValue(p.Id, out v))
                return;
            if (fmEl > 0)
                ink0 = 0.55f;
            float flick = ink0 * 0.9f + (fmEl == 0 ? 0.1f : 0.02f) * Mathf.Sin(t * 27f) * Mathf.Sin(t * 17f);
            var ink = fmEl == 1 ? new Rgba(0.35f, 0.75f, 1f) : fmEl == 2 ? new Rgba(0.62f, 1f, 0.84f) : FmSun ? new Rgba(1f, 0.66f, 0.34f) : new Rgba(1f, 0.55f, 0.2f);
            if (v.On && v.Len > 30f)
                for (int i = 0; i < 3; i++)
                {
                    Vector3 q = FmAt(v, 0.15f + 0.4f * i);
                    AddLight(new V2(q.x, q.y), 120f + 30f * i, (0.3f + 0.08f * i) * flick, ink);
                }
            else if (!p.FtBallOn && p.FtCool <= 0f)
                AddLight(new V2(fmTip.x, fmTip.y), 70f, 0.16f * flick, ink);
            if (p.FtBallOn)
                AddLight(p.FtBallDisp, 190f, 0.5f * flick, ink);
            foreach (var g in fmBangs)
                if (g.T < 0.6f)
                    AddLight(g.At, 280f, 0.85f * (1f - g.T / 0.6f), ink);
        }
    }
}
