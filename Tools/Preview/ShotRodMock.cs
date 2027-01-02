using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// Lightning Rod's two new looks (Docs/LightningRodRework.md, rodmock.sh): RODCLIP=<cloud|drums|today>[,<every>[,<from>,<to>]]. The game plays the ultimate itself (Core/Abilities/Elementalist/LightningRod.cs)
// with enemies shooting at you; the look is all that's new: `cloud` and `drums` draw it their own way, `today` is the game's.
static partial class Shot {
  static bool RodMockClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("RODCLIP"); if (env == null) return false;
    var inv = System.Globalization.CultureInfo.InvariantCulture; var q = env.Split(','); string look = q[0]; int every = q.Length > 1 ? int.Parse(q[1]) : 2, n = 0; float from = q.Length > 2 ? float.Parse(q[2], inv) : 0f, to = q.Length > 3 ? float.Parse(q[3], inv) : 7.6f;
    Func<string, string, float> F = (k, no) => float.Parse(Environment.GetEnvironmentVariable(k) ?? no, inv);
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false; NetPeer.PeerTimeout = 1e9;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    V2 home = new V2(700f, 470f); ArenaApp.ThrLook = look == "today" ? null : look; ArenaApp.ThrCasts();
    me.Kit = Kit.Elementalist; me.Role = Role.Tank; me.Def = Defs.Get(Role.Tank); me.Weapon = Defs.Weapon(Role.Tank, Kit.Elementalist, 0); me.Stats = new Stats(); me.AegisT = 0f; me.MaxHp = me.Hp = me.Def.Hp; me.Pos = me.Disp = home;
    foreach (var sl in me.Slots) sl.Id = AbilityId.None; var ult = me.Slots[Upgrades.UltSlot]; ult.Id = AbilityId.LightningRod; ult.Charges = 1; ult.Timer = 0f;
    var spots = new[] { new V2(168f, 34f), new V2(118f, 118f), new V2(-20f, 138f), new V2(-150f, 84f), new V2(-196f, -16f), new V2(-128f, -112f), new V2(206f, -70f), new V2(240f, 92f) };
    var foes = new List<Enemy>();
    foreach (var s in spots) { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Grunt, home + s, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Speed = 0f; e.Hp = e.MaxHp = 420f; e.FireT = 99f; foes.Add(e); }
    { var b = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Brute, home + new V2(-300f, 120f), 0f, 0, false }); b.SpawnT = 0f; b.Spawning = false; b.Hp = b.MaxHp = 900f; foes.Add(b); }
    if (g.Profile != null) foreach (EnemyType et in Enum.GetValues(typeof(EnemyType))) g.Profile.TagSeen[et.ToString()] = 99;
    var cast = typeof(Game).GetMethod("HostAbility", inst, null, new[] { typeof(int), typeof(int), typeof(V2), typeof(bool) }, null); var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(-400f, 360f, 0f); var steps = new List<string>(); int turn = 0, bolts = 0; float next = 1.25f; var seen = new HashSet<Effect>();
    for (int i = -60; i < to * 60f; i++) {
      float t = i / 60f; const float dt = 1f / 60f; g.State = MatchState.Fighting;
      foreach (int id in new List<int>(g.Enemies.Keys)) if (!foes.Contains(g.Enemies[id])) g.Enemies.Remove(id);
      var left = foes.Where(e => g.Enemies.ContainsKey(e.Id) && e.Type == EnemyType.Grunt).ToList(); foreach (var e in left) { e.Pos = home + spots[foes.IndexOf(e)]; if (t < 0f) e.FireT = 99f; }
      if (t >= next && t < 6f && left.Count > 0) { next += F("RODSHOTS", "0.3"); var e = left[(turn++ * 3) % left.Count]; e.FireT = 0.45f; }
      { var b = foes[foes.Count - 1]; V2 o = b.Pos - home; if (o.Length < 74f) b.Pos = home + o.Normalized() * 74f; }
      me.Pos = home; me.Hp = me.MaxHp; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); if (!(me.RodT > 0f)) me.InvulnT = 0.1f;
      if (i == 18) { cast.Invoke(g, new object[] { me.Id, Upgrades.UltSlot, home, false }); }
      float aim = 0.5f + 0.5f * Mathf.Sin(t * 0.9f);
      host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = home + V2.FromAngle(aim) * 220f }); g.Update(dt); me.Disp = me.Pos;
      if (look != "today") foreach (var fx in g.Effects.ToList()) if (fx.Kind == FxKind.Ring && Math.Abs(fx.Radius - 110f) < 1f) g.Effects.Remove(fx);
      foreach (var fx in g.Effects) if (fx.Kind == FxKind.RodBolt && seen.Add(fx)) bolts++;
      Time.time += dt; Time.unscaledTime += dt; Time.deltaTime = Time.unscaledDeltaTime = dt; Time.frameCount++;
      set("camZoom", F("RODZOOM", "2.25")); set("camFocus", home + new V2(F("RODX", "6"), F("RODY", "-44"))); set("tdLean", V2.Zero); set("aimLine", false); if (Environment.GetEnvironmentVariable("REDUCED") != null) set("fxReduced", true);
      if (t >= from - 0.001f && i >= 0 && i % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(Environment.GetEnvironmentVariable("RODLABEL") == "1" ? t.ToString("0.00", inv) : ""); } else { Graphics.Card = (m, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames, {1} bolts, {2} enemies left", n, bolts, foes.Count(e => g.Enemies.ContainsKey(e.Id))); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    /// The two looks. Both are told by the same things the game sends every screen: Player.RodT, and FxKind.RodBolt and RodArc (where a bolt fell, where it went on to).
    ///   cloud   copper rods break out of the floor and circle you; a thundercloud turns over them. A shot that hits you runs up the nearest rod into the cloud, and the cloud strikes back.
    ///   drums   the thunder god rises behind you inside his ring of drums. Every shot that hits you is a drum beaten, and its bolt leaps off the skin at whoever fired.
    public partial class ArenaApp
    {
        public static string ThrLook;
        static bool ThrOn => ThrLook != null;
        static bool ThrDrums => ThrLook == "drums";

        sealed class ThrHit { public float At; public V2 To, Dir; public float R; public int Way, Seed; public Effect Fx; public readonly List<V2> On = new List<V2>(); }
        sealed class ThrCast { public float On = -99f, Off = 99f, Face; public V2 From; public int Beats; public readonly List<ThrHit> Hits = new List<ThrHit>(); public readonly float[] Beat = new float[8], Arm = { -9f, -9f }; public readonly int[] ArmTo = { 1, 1 }; public float Grown; }
        readonly ThrCast thr = new ThrCast();
        readonly HashSet<Effect> thrSeen = new HashSet<Effect>();

        static readonly Rgba ThrGold = new Rgba(1f, 0.76f, 0.26f), ThrAmber = new Rgba(1f, 0.46f, 0.10f), ThrCream = new Rgba(1f, 0.97f, 0.84f), ThrSlate = new Rgba(0.10f, 0.12f, 0.20f), ThrPaler = new Rgba(0.55f, 0.66f, 0.88f), ThrDusk = new Rgba(0.15f, 0.12f, 0.30f), ThrDuskHi = new Rgba(0.46f, 0.40f, 0.78f);
        const float ThrLag = 0.05f, ThrTip = 87f, ThrCloudZ = 158f, ThrUnit = 1.32f;

        internal static void ThrCasts()
        {
            if (ThrLook == "cloud")  // both fists driven at the floor, then the rods hauled up out of it, to the sky
                CmCasts[AbilityId.LightningRod] = new CmSpell(CmEl.Spark, "H 0 14 8 20,.09 18 9 4,.17 18 9 4,.3 9 20 50,.42 5 21 57,1.05 5 21 56|F 0 2,.17 2,.3 0|c 0 4,.09 11.5,.17 11.5,.32 -2,1.05 0|n 0 14,.09 44,.17 43,.32 -15,1.05 -9|g .1 -10,.32 32,1.05 24|R .09 9 9|L .09 -8 -9|Q 0 .4,.14 1,1 1,1.25 0");
            if (ThrLook == "drums")  // the arms thrown wide, two claps over the head
                CmCasts[AbilityId.LightningRod] = new CmSpell(CmEl.Spark, "H 0 10 14 24,.1 2 30 40,.18 9 5 52,.28 2 28 50,.37 9 4 56,.56 4 24 56,1.05 3 26 54|F 0 1,.18 3,.28 1,.37 3,.56 0|c 0 4,.1 7,.18 2,.28 6,.37 -1,1.05 1|n 0 10,.1 -12,.18 8,.28 -12,.37 4,.56 -14,1.05 -9|g .1 6,.37 20,1.05 26|R .1 6 9|L .1 -5 -9|Q 0 .4,.1 1,1 1,1.25 0");
        }

        // --- What goes on --------------------------------------------------------------------------------------------------------------

        float ThrT => KtClock;
        float ThrAge => ThrT - thr.On;
        /// How much of it is there: 1 while the charge is up, then out over `over` s.
        float ThrStay(float over) => 1f - ZpL(ThrT, thr.Off, thr.Off + over);

        void ThrTick()
        {
            var p = game.Me;
            if (p == null) return;
            bool on = p.RodT > 0f;
            if (on && (thr.Off < 90f || thr.On < 0f))
            {
                thr.On = ThrT; thr.Off = 99f + ThrT; thr.From = p.Disp; thr.Hits.Clear(); thr.Beats = 0; thr.Face = ThrFront(p.Aim); thr.Grown = 0f; for (int i = 0; i < 8; i++) thr.Beat[i] = -9f; thr.Arm[0] = thr.Arm[1] = -9f; thrOn = true;
            }
            if (!on && thrOn) { thr.Off = ThrT; thrOn = false; }
            if (on) thr.Face += (ThrFront(p.Aim) - thr.Face) * (1f - Mathf.Exp(-3f * Time.deltaTime));
            foreach (var fx in FxOf(FxKind.RodBolt))
                if (fx.T < 0.2f && thrSeen.Add(fx))
                {
                    V2 d = fx.Pos - p.Disp; var h = new ThrHit { At = ThrT - fx.T, To = fx.Pos, Dir = d.Length > 1f ? d.Normalized() : V2.FromAngle(p.Aim), R = Mathf.Max(10f, fx.Radius), Seed = thr.Beats * 37 + 11, Fx = fx };
                    if (ThrDrums) { h.Way = ThrPick(h.Dir); thr.Beat[h.Way] = h.At; int arm = h.Way < 4 ? 0 : 1; if (ThrT - thr.Arm[arm] > 0.12f) { thr.Arm[arm] = h.At; thr.ArmTo[arm] = h.Way; } }
                    else { float best = -9f; for (int k = 0; k < 3; k++) { float c = V2.FromAngle(ThrRodAng(k)).Dot(h.Dir); if (c > best) { best = c; h.Way = k; } } }
                    thr.Beats++; thr.Hits.Add(h); OrbBlow(0f, 2.4f);
                }
            foreach (var fx in FxOf(FxKind.RodArc))
                if (fx.T < 0.2f && thrSeen.Add(fx))
                    for (int i = thr.Hits.Count - 1; i >= 0; i--) if (thr.Hits[i].To.CloserThan(fx.Pos, 2f)) { thr.Hits[i].On.Add(fx.Pos2); break; }
            thr.Hits.RemoveAll(h => ThrT - h.At > 2.4f);
            thr.Grown += (Mathf.Clamp01(thr.Beats / 16f) - thr.Grown) * (1f - Mathf.Exp(-4f * Time.deltaTime));
            float was = ThrAge - Time.deltaTime; float boom = ThrDrums ? 0.42f : 0.32f; if (on && was < boom && ThrAge >= boom) OrbBlow(0.05f, 12f);
        }
        bool thrOn;
        /// He faces the screen, turned some way towards your aim, so his drums are never seen edge on.
        static float ThrFront(float aim) => 1.5708f - 0.55f * Mathf.Cos(aim);

        /// The drum on the shooter's side that has rested longest (0-3 his left, 4-7 his right; 0 and 4 the highest).
        int ThrPick(V2 dir)
        {
            float side = V2.FromAngle(thr.Face).Orthogonal().Dot(dir); int from = side >= 0f ? 0 : 4, best = from;
            for (int i = from; i < from + 3; i++) if (thr.Beat[i] < thr.Beat[best]) best = i;
            return best;
        }

        // --- Lightning of a colour of its own ------------------------------------------------------------------------------------------

        static Rgba ThrWide => ThrDrums ? ThrAmber : ZpBlue; static Rgba ThrMid => ThrDrums ? ThrGold : ZpCyan; static Rgba ThrCore => ThrDrums ? ThrCream : ZpWhite;
        readonly Vector3[][] thrPath = { new Vector3[20], new Vector3[20] };

        void ThrBolt(Vector3 a, Vector3 b, float w, float al, uint seed, float disp = -1f, int forks = 1, float bow = 0f, float thin = 0.8f, int deep = 0)
        {
            float len = (b - a).magnitude; if (al <= 0.02f || len < 2f) return; if (disp < 0f) disp = Mathf.Min(30f, len * 0.14f);
            var p = thrPath[deep]; int n = Shk3Path(a, b, disp, bow, seed, len > 90f ? 4 : len > 24f ? 3 : 2); System.Array.Copy(shk3, p, n);
            for (int i = 0; i < n - 1; i++)
            {
                float u = w * Mathf.Lerp(1f, thin, i / (n - 1f)), v = w * Mathf.Lerp(1f, thin, (i + 1f) / (n - 1)); Vector3 lap = (p[i + 1] - p[i]).normalized * (u * 0.55f), a0 = p[i] - lap, b0 = p[i + 1] + lap;  // (lapped, so no joint shows)
                if (zpG) { RailGlow(p[i], p[i + 1], u * 5f, ThrWide.WithAlpha(0.42f * al)); EfStick(a0, b0, u * 2.3f, v * 2.3f, ThrMid.WithAlpha(0.5f * al), ThrMid.WithAlpha(0.5f * al)); continue; }
                EfStick(a0, b0, u * 2.1f, v * 2.1f, ThrMid.WithAlpha(0.65f * al), ThrMid.WithAlpha(0.65f * al)); EfStick(a0, b0, u, v, ThrCore.WithAlpha(al), ThrCore.WithAlpha(al));
                if (w > 5f) EfBall(ZpXY(p[i + 1]), p[i + 1].z, v * 0.5f, ThrCore.WithAlpha(al), 10);
            }
            if (deep > 0) return; Vector3 way = (b - a) / len;
            for (int k = 0; k < forks; k++) { Vector3 q = p[1 + (int)(Rand01(ref seed) * (n - 2))], off = new Vector3(Rand01(ref seed) * 2f - 1f, Rand01(ref seed) * 2f - 1f, Rand01(ref seed) * 1.6f - 0.9f); ThrBolt(q, q + (way * 0.7f + off).normalized * (Mathf.Min(80f, len * 0.42f) * (0.4f + 0.6f * Rand01(ref seed))), w * 0.45f, al * 0.9f, unchecked(seed * 31u + 7u), -1f, 0, 0f, 0.1f, 1); }
        }

        void ThrGlow(Vector3 p, float r, Rgba c, float a) { if (zpG && a > 0.01f) EfPuff(ZpXY(p), p.z, r, c.WithAlpha(Mathf.Clamp01(a))); }

        /// Where a bolt lands: a flash, a wave, arcs run out over the floor, sparks; and the one it struck lit up inside it.
        void ThrLand(V2 at, float R, float a, int seed, float body)
        {
            const float Life = 0.42f; if (a < 0f || a > Life) return; float k = a / Life, f = 1f - k, e = ZpOut(k, 0f, 0.8f); Vector3 c = Zp3(at, 20f); EfBegin(at, 8f);
            ThrGlow(c, R * 1.3f, ThrWide, 0.42f * f * f); ThrGlow(c, R * 0.7f, ThrMid, 0.4f * f * f);
            EfWave(at, R * 1.1f * e, 22f * f + 1f, (zpG ? ThrWide : ThrMid).WithAlpha(0.7f * f), 36); if (!zpG) EfWave(at, R * 1.04f * e, 8f * f + 0.6f, ThrCore.WithAlpha(0.95f * f), 36);
            if (!zpG && a < 0.1f) EfBall(at, 20f, body * 1.35f * (1f - a / 0.13f), ThrCore, 16);
            for (int i = 0; i < 6; i++) { V2 d = V2.FromAngle(i * MathX.Tau / 6f + 0.7f * EfNoise(seed + i)); float r0 = R * (0.15f + 0.6f * e), r1 = r0 + R * 0.5f * f; ThrBolt(Zp3(at + d * r0, 3f + 10f * f), Zp3(at + d * r1, 2f), 1.9f * f, f, ZpSeed(seed + i), -1f, 0, 4f); }
            for (int i = 0; i < 4; i++) { float an = i * 1.57f + a * 24f; ThrBolt(Zp3(at + V2.FromAngle(an) * body, 4f + 9f * i), Zp3(at + V2.FromAngle(an + 2f) * body * 1.1f, 16f + 9f * i), 1.7f * f, f, ZpSeed(seed + i + 20), 6f, 0); }
            if (!zpG) for (int i = 0; i < 16; i++)
            {
                V2 d = V2.FromAngle(i * 2.4f + seed); float v = R * (1.2f + 2.4f * ZpH(seed + i + 11)), up = 120f + 220f * ZpH(seed + i + 23); if (6f + up * a - 420f * a * a < 0f) continue;
                EfStick(ZpThrown(at, d, R, v, up, a), ZpThrown(at, d, R, v, up, Mathf.Max(0f, a - 0.05f)), 2.8f, 0.3f, ThrCore, ThrMid.WithAlpha(0.3f));
            }
            EfEnd();
        }

        /// A shot taken: it bursts on you and its light runs to `to`.
        void ThrTaken(V2 me, ThrHit h, float a, Vector3 to)
        {
            if (a > 0.22f) return; float f = 1f - a / 0.22f; Vector3 c = Zp3(me + h.Dir * 15f, 26f); EfBegin(me, 24f);
            ThrGlow(c, 20f * f, ThrMid, 0.45f * f); if (!zpG) { if (a < 0.06f) EfBall(ZpXY(c), c.z, 4.5f * (1f - a / 0.08f), ThrCore, 12); for (int i = 0; i < 7; i++) { float an = i * 0.9f + h.Seed; var w = new Vector3(Mathf.Cos(an), -0.6f * Mathf.Sin(an), 0.8f * Mathf.Sin(an)); EfStick(c + w * (6f + 18f * (1f - f)), c + w * (12f + 24f * (1f - f)), 2.6f * f, 0.3f, ThrCore, ThrMid.WithAlpha(0.2f)); } }
            ZpHoop(c, 8f + 22f * (1f - f), h.Dir.Angle + 1.57f, 1.45f, 2.4f * f, ThrMid.WithAlpha(f), 18);
            if (a < 0.16f) ThrBolt(c, to, 4.2f * (1f - a / 0.18f), 1f, ZpSeed(h.Seed, 30f), 9f, 1, 0f, 1f); EfEnd();
        }

        /// The bolt itself, from `from` onto the shooter, then on to the ones near it.
        void ThrStrike(ThrHit h, float a, Vector3 from, float bow)
        {
            a -= ThrLag; if (a < 0f) return; Vector3 to = Zp3(h.To, 14f);
            if (a < 0.3f)
            {
                float f = 1f - a / 0.3f, flick = 0.78f + 0.22f * EfNoise((int)(a * 60f) + h.Seed); EfBegin(h.To, 40f);
                ThrBolt(from, to, 7.5f * f * flick, 1f, ZpSeed(h.Seed + 3, 24f), 20f, 3, bow, 1f); ThrBolt(from, to, 3f * f, f, ZpSeed(h.Seed + 5, 30f), 40f, 2, bow * 0.7f, 1f); EfEnd();
            }
            ThrLand(h.To, 44f + h.R, a, h.Seed, h.R);
            for (int i = 0; i < h.On.Count; i++)
            {
                float b = a - 0.07f - 0.03f * i; if (b < 0f || b > 0.3f) continue; float f = 1f - b / 0.3f; EfBegin(h.On[i], 30f); ThrBolt(Zp3(h.To, 24f), Zp3(h.On[i], 22f), 4f * f, f, ZpSeed(h.Seed + 50 + i, 26f), -1f, 2, 16f, 0.9f); EfEnd(); ThrLand(h.On[i], 32f, b, h.Seed + 60 + i, 11f);
            }
        }

        // --- Hooks ---------------------------------------------------------------------------------------------------------------------

        void ThrFloor()
        {
            if (!ThrOn || !fxOn || !In3D) return; ThrTick(); var p = game.Me; float stay = ThrStay(0.5f), age = ThrAge; if (thr.On < 0f || ThrT - thr.Off > 2f) return; V2 c = p.Disp;
            Rgba lit = ThrDrums ? ThrGold : ZpCyan; float beat = 0f; foreach (var h in thr.Hits) beat = Mathf.Max(beat, 1f - (ThrT - h.At) / 0.25f);
            ZpLit(c, 150f + 40f * beat, ThrDrums ? ThrAmber : ZpBlue, (0.26f + 0.3f * beat) * ZpS(age, 0.1f, 0.5f) * stay); ZpLit(c, 70f, lit, (0.3f + 0.3f * beat) * ZpS(age, 0.1f, 0.5f) * stay);
            ThrBurn(thr.From, 86f, age - (ThrDrums ? 0.42f : 0.32f), 7, 10);
            foreach (var h in thr.Hits) { ThrBurn(h.To, 30f + h.R * 0.5f, ThrT - h.At - ThrLag, h.Seed, 6); for (int i = 0; i < h.On.Count; i++) ThrBurn(h.On[i], 20f, (ThrT - h.At - 0.14f) * 1.3f, h.Seed + 9 + i, 4); ZpLit(h.To, 130f, lit, 0.6f * (1f - ZpL(ThrT - h.At, 0.05f, 0.35f)) * (ThrT - h.At > ThrLag ? 1f : 0f)); }
            if (ThrDrums) { float b = ThrT - thr.Arm[0] < ThrT - thr.Arm[1] ? ThrT - thr.Arm[0] : ThrT - thr.Arm[1]; for (int i = 0; i < 2; i++) { float u = (b - i * 0.07f) / 0.5f; if (u > 0f && u < 1f) Arc(c, 30f + 110f * ZpOut(u, 0f, 1f), 3.5f * (1f - u), ThrGold.WithAlpha(0.6f * (1f - u) * stay), 56); } }
            else for (int k = 0; k < 3; k++) { V2 r = c + V2.FromAngle(ThrRodAng(k)) * ThrRodR; float up = ThrRodUp(k); if (up > -60f) Circle(r, 7f * stay, new Rgba(0f, 0f, 0.02f, 0.35f * stay), 16); }
        }

        void ThrBurn(V2 at, float R, float age, int seed, int arms)
        {
            if (!ThrDrums) { ZpBurn(at, R, age, seed, arms); return; } float a = 1f - ZpL(age, 1.3f, 2.2f); if (age < 0f || a <= 0f) return; float grow = ZpOut(age, 0f, 0.13f), hot = 1f - ZpL(age, 0.1f, 0.75f);
            Circle(at, R * 0.5f * grow, ZpInk.WithAlpha(0.35f * a), 30); if (hot > 0f) FanGradient(at, R * 1.15f * grow, ThrGold.WithAlpha(0.42f * hot), ThrAmber.WithAlpha(0f), 36);
            for (int i = 0; i < arms; i++) { float ang = i * MathX.Tau / arms + 0.5f * EfNoise(seed + i); V2 q = at; for (int k = 0; k < 4; k++) { ang += 0.5f * EfNoise(seed + i * 9 + k); V2 n = q + V2.FromAngle(ang) * (R * (0.72f + 0.28f * ZpH(seed + i)) * grow / 4f); float w = (1.6f + R / 46f) * (1f - 0.2f * k); Line(q, n, w * 1.7f, ZpInk.WithAlpha(0.62f * a)); if (hot > 0.02f) { Line(q, n, w * 1.25f, ThrAmber.Mix(ThrGold, hot).WithAlpha(0.9f * hot)); Line(q, n, w * 0.6f, ThrCream.WithAlpha(hot)); } q = n; } }
        }

        void ThrSolids(float t)
        {
            if (!ThrOn || !fxOn || !In3D || thr.On < 0f || ThrT - thr.Off > 1.2f) return; if (ThrDrums) ThrGod(t); else for (int k = 0; k < 3; k++) ThrRod(k, t);
        }

        void ThrDraw(bool glow)
        {
            if (!ThrOn || !fxOn || !In3D || thr.On < 0f || ThrT - thr.Off > 2f) return; zpG = glow; var p = game.Me; float age = ThrAge; V2 me = p.Disp;
            if (ThrDrums) ThrDrumLight(me, age); else ThrCloud(me, age);
            foreach (var h in thr.Hits) { float a = ThrT - h.At; Vector3 via = ThrDrums ? ThrDrumAt(h.Way) : ThrRodTip(h.Way); ThrTaken(me, h, a, ThrDrums ? via : Zp3(ZpXY(via), 20f)); if (!ThrDrums) ThrUpRod(h, a); ThrStrike(h, a, ThrDrums ? via : ThrCloudFoot(me, h.Dir), ThrDrums ? 34f : 0f); }
            float on = ZpS(age, 0.3f, 0.5f) * ThrStay(0.3f); if (on > 0f) { EfBegin(me, 24f); for (int i = 0; i < 4; i++) { uint s = ZpSeed(i + 410, 18f); float an = Rand01(ref s) * MathX.Tau, z = 8f + 36f * Rand01(ref s); ThrBolt(Zp3(me + V2.FromAngle(an) * 9f, z), Zp3(me + V2.FromAngle(an + 0.9f) * (17f + 9f * Rand01(ref s)), z + 14f * Rand01(ref s) - 6f), 1.3f, on, s, 5f, 0, 0f, 0.2f); } EfEnd(); }
        }

        // --- A: the thundercloud -------------------------------------------------------------------------------------------------------

        const float ThrRodR = 42f;
        float ThrRodAng(int k) => 0.5f + k * MathX.Tau / 3f + 0.75f * Mathf.Max(0f, ThrAge - 0.3f);
        float ThrRodUp(int k)
        {
            float a = ThrAge - 0.15f - 0.035f * k, z = a <= 0f ? -99f : Mathf.Lerp(-96f, 5f, VbSpring(a / 0.17f)); z += 1.6f * Mathf.Sin(ThrT * 2.3f + k * 2f) * ZpL(a, 0.3f, 0.6f); float o = ThrT - thr.Off - 0.06f * k; if (o > 0f) z = Mathf.Lerp(z + 9f * Mathf.Sin(Mathf.Min(1f, o / 0.16f) * MathX.Pi), -99f, Mathf.Pow(ZpL(o, 0.12f, 0.4f), 2f)); return z;
        }
        float ThrRodHot(int k) { float hot = 1f - ZpL(ThrAge, 0.34f, 0.75f); foreach (var h in thr.Hits) if (h.Way == k) hot = Mathf.Max(hot, 1f - ZpL(ThrT - h.At, 0.02f, 0.3f)); return hot; }
        Vector3 ThrRodTip(int k) { V2 d = V2.FromAngle(ThrRodAng(k)); return Zp3(game.Me.Disp + d * (ThrRodR + 9f), ThrRodUp(k) + ThrTip * 0.94f); }

        void ThrRod(int k, float t)
        {
            float up = ThrRodUp(k); if (up < -94f) return; float ang = ThrRodAng(k), hot = ThrRodHot(k); V2 at = game.Me.Disp + V2.FromAngle(ang) * ThrRodR; int mode = pvMode; PvFloor();
            if (MsThingBegin(FormThings + 0x320000 + k, at, ang, 1.12f, ZpCyan, 98f, (int)(ThrT * 60f) & 0xfffff, 1f, 0.35f * hot, up))
            {
                if (BmAb("ThunderRod")) { var b = BmBone.Root.Turn(Vector3.zero, 0.13f, 0f, 0.05f * Mathf.Sin(ThrT * 1.7f + k)); bmHot = ZpCyan.WithAlpha(0.55f * hot); BmHang("rod", b); bmHot = default(Rgba); var o = b; o.O = b.At(V3(0f, 0f, 64.5f)); BmHang("orb", o, 0f, 0.8f + 0.9f * hot + 0.1f * Mathf.Sin(ThrT * 21f + k)); }
                MsThingEnd();
            }
            FormDone(at, mode);
        }

        /// The light climbing the rod in coils, out of its crown and into the cloud.
        void ThrUpRod(ThrHit h, float a)
        {
            if (a > 0.26f) return; Vector3 tip = ThrRodTip(h.Way); V2 d = V2.FromAngle(ThrRodAng(h.Way)), foot = game.Me.Disp + d * ThrRodR; float f = 1f - a / 0.26f; EfBegin(foot, 40f);
            for (int i = 0; i < 4; i++) { float u = Mathf.Repeat(a * 9f + i * 0.25f, 1f); ZpHoop(Vector3.Lerp(Zp3(foot, 12f), tip, u), 7f + 3f * u, a * 30f, 0.15f, 2f * f, (zpG ? ZpBlue : ZpCyan).WithAlpha(f), 14); }
            ThrGlow(tip, 24f * f + 6f, ZpCyan, 0.9f * f); ThrBolt(tip, ThrCloudFoot(game.Me.Disp, h.Dir * 0.5f), 5.5f * f, 1f, ZpSeed(h.Seed + 1, 30f), 8f, 2, 0f, 1f); EfEnd();
        }

        Vector3 ThrCloudAt(V2 me) => Zp3(me + new V2(0f, -4f), ThrCloudZ + 4f * Mathf.Sin(ThrT * 1.3f) + 300f * Mathf.Pow(ZpL(ThrT, thr.Off + 0.2f, thr.Off + 1.6f), 2f) * 0.2f);
        Vector3 ThrCloudFoot(V2 me, V2 dir) { Vector3 c = ThrCloudAt(me); return c + new Vector3(dir.X, dir.Y, 0f) * 58f - new Vector3(0f, 0f, 12f); }

        void ThrCloud(V2 me, float age)
        {
            EfBegin(me, 30f);
            if (age < 0.3f)  // what's in the floor runs in to you
                for (int i = 0; i < 9; i++) { float u = Mathf.Repeat(ZpH(i) + age * 3.4f, 1f); V2 d = V2.FromAngle(i * MathX.Tau / 9f + 0.5f * u); float r1 = 110f * (1f - u) + 14f; ThrBolt(Zp3(me + d * (r1 + 44f * (1f - u) + 8f), 2f), Zp3(me + d * r1, 3f), 2f, ZpL(age, 0f, 0.08f) * Mathf.Sin(MathX.Pi * u), ZpSeed(i, 20f), 9f, 1, 5f); }
            EfEnd();
            ZpPillar(me, age - 0.3f, 0.34f, 15f, 3, 520f); ZpBurst(me, 96f, age - 0.3f, 5, 0.5f);
            if (!zpG) for (int k = 0; k < 3; k++)  // the floor each rod broke through, and goes back into
            {
                V2 d = V2.FromAngle(0.5f + k * MathX.Tau / 3f), at = thr.From + d * ThrRodR; ThrGrit(at, age - 0.16f - 0.035f * k, 30 + k); ThrGrit(me + V2.FromAngle(ThrRodAng(k)) * ThrRodR, ThrT - thr.Off - 0.3f - 0.06f * k, 40 + k);
            }
            float grow = ZpOut(age, 0.34f, 0.95f), out_ = ZpL(ThrT, thr.Off + 0.15f, thr.Off + 1.3f), al = grow * (1f - out_); if (al <= 0.01f) return;
            Vector3 c = ThrCloudAt(me); float R = (60f + 16f * thr.Grown) * grow * (1f + 0.9f * out_), turn = 0.85f * ThrT; var flare = new float[3];
            EfBegin(me + new V2(0f, 0f), c.z);
            if (zpG)
            {
                ThrGlow(c - new Vector3(0f, 0f, 16f), R * 1.5f, ZpBlue, 0.20f * al * (1f + 0.4f * EfNoise((int)(ThrT * 14f)))); ThrGlow(c, R * 0.7f, ZpCyan, 0.16f * al);
                foreach (var h in thr.Hits) { float f = 1f - ZpL(ThrT - h.At, 0.03f, 0.34f); if (f > 0f) { ThrGlow(c + new Vector3(h.Dir.X, h.Dir.Y, 0f) * (R * 0.75f), 38f, ZpCyan, 0.34f * f); ThrGlow(c, R * 1.4f, ZpBlue, 0.2f * f); } }
            }
            else
            {
                for (int ring = 0; ring < 4; ring++)  // wisps drawn out round it, its skirt, its rim, its crown
                {
                    int n = ring == 0 ? 28 : ring == 1 ? 15 : ring == 2 ? 18 : 10; float rr = ring == 0 ? 1.45f : ring == 1 ? 0.80f : ring == 2 ? 1.05f : 0.62f, z = ring == 0 ? -2f : ring == 1 ? -11f : ring == 2 ? 2f : 15f, size = ring == 0 ? 15f : ring == 1 ? 18f : ring == 2 ? 21f : 16f;
                    for (int i = 0; i < n; i++)
                    {
                        float s = ZpH(i * 3 + ring * 41), arm = ring == 0 ? (i % 7) / 7f : 0f, an = ring == 0 ? (i / 7) * MathX.Tau / 4f - arm * 1.5f + turn * 1.15f : i * MathX.Tau / n + turn * (1.1f - 0.12f * ring) + 0.3f * s; V2 d = V2.FromAngle(an);
                        float far = R * (rr + (ring == 0 ? 0.75f * arm - 0.3f : 0.14f * (s - 0.5f))), sz = size * (0.8f + 0.45f * s) * (ring == 0 ? 1.15f - 0.75f * arm : 1f + 0.18f * thr.Grown) * (0.5f + 0.5f * grow); float lit = 0f; foreach (var h in thr.Hits) lit = Mathf.Max(lit, (1f - ZpL(ThrT - h.At, 0.04f, 0.32f)) * Mathf.Clamp01(0.35f + 0.75f * d.Dot(h.Dir)));
                        lit = Mathf.Max(lit, 1f - ZpL(age, 0.34f, 0.7f)); float own = EfNoise((int)(ThrT * 9f) * 7 + i * 3 + ring * 11); if (own > 0.86f) lit = Mathf.Max(lit, 0.5f);
                        Rgba col = ThrSlate.Mix(ThrPaler, (ring == 3 ? 0.30f : ring == 2 ? 0.16f : ring == 0 ? 0.24f : 0.02f) + 0.08f * s).Mix(ZpWhite.Mix(ZpCyan, 0.35f), 0.72f * lit);
                        V2 pq = ZpXY(c) + d * far; float pz = c.z + z + 3f * Mathf.Sin(ThrT * 1.9f + i), pa = (ring == 0 ? 0.5f : 0.7f) * al; sz *= 1f - 0.3f * out_;
                        EfPuff(pq, pz, sz, col.WithAlpha(pa)); EfPuff(pq + new V2(-0.22f, -0.1f) * sz, pz + 0.42f * sz, sz * 0.62f, col.Mix(ThrPaler, 0.34f).WithAlpha(pa * 0.62f)); EfPuff(pq + new V2(-0.3f, -0.12f) * sz, pz + 0.62f * sz, sz * 0.34f, col.Mix(ZpWhite, 0.30f).WithAlpha(pa * 0.45f));  // (lit from above)
                    }
                }
            }
            for (int i = 0; i < 4; i++) { uint s = ZpSeed(600 + i, 11f); if (Rand01(ref s) > 0.6f) continue; float an = Rand01(ref s) * MathX.Tau, r = R * (0.5f + 0.6f * Rand01(ref s)); ThrBolt(c + new Vector3(Mathf.Cos(an) * r, Mathf.Sin(an) * r, 12f), c + new Vector3(Mathf.Cos(an + 0.9f) * r * 1.1f, Mathf.Sin(an + 0.9f) * r * 1.1f, 8f * Rand01(ref s)), 1.9f, al, s, 9f, 1, 0f, 0.3f); }
            for (int k = 0; k < 3; k++) { uint s = ZpSeed(620 + k, 16f); if (ThrT < thr.Off && Rand01(ref s) < 0.62f) { Vector3 tip = ThrRodTip(k); V2 d = V2.FromAngle(ThrRodAng(k)); ThrBolt(tip, c + new Vector3(d.X, d.Y, 0f) * R * 0.6f - new Vector3(0f, 0f, 14f), 1.7f, 0.9f * al, s, 9f, 1, 0f, 0.8f); } uint q = ZpSeed(640 + k, 14f); if (ThrT < thr.Off && Rand01(ref q) < 0.5f) ThrBolt(ThrRodTip(k), ThrRodTip((k + 1) % 3), 1.3f, 0.8f * al, q, 13f, 0, 8f); }
            EfEnd();
        }

        void ThrGrit(V2 at, float a, int seed)
        {
            if (a < 0f || a > 0.7f) return; EfBegin(at, 4f); float f = 1f - a / 0.7f;
            for (int i = 0; i < 5; i++) EfPuff(at + V2.FromAngle(i * 1.26f + seed) * (6f + 20f * ZpOut(a, 0f, 0.5f)), 5f + 14f * (1f - f), 7f + 9f * (1f - f), ZpDust.WithAlpha(0.4f * f));
            for (int i = 0; i < 9; i++) { V2 d = V2.FromAngle(i * 2.4f + seed); float v = 30f + 50f * ZpH(seed + i), up = 90f + 130f * ZpH(seed + i + 7), z = up * a - 400f * a * a; if (z < 0f) continue; EfShard(Zp3(at + d * (4f + v * a), z), 3f + 2.5f * ZpH(seed + i + 3), a * 9f + i, new Rgba(0.34f, 0.37f, 0.45f)); } EfEnd();
        }

        // --- B: the thunder god --------------------------------------------------------------------------------------------------------

        const float ThrWaist = 50f;
        float ThrGodUp => ZpOut(ThrAge, 0.24f, 0.6f);
        float ThrGodA => ThrGodUp * ThrStay(0.5f);
        V2 ThrGodAt => game.Me.Disp - V2.FromAngle(thr.Face) * 24f + new V2(0f, -6f);
        float ThrGodZ => Mathf.Lerp(-16f, ThrWaist, VbSpring(ZpL(ThrAge, 0.24f, 0.62f) * 1.6f)) + 2.4f * Mathf.Sin(ThrT * 2.1f) - 26f * ZpS(ThrT, thr.Off, thr.Off + 0.5f);
        static Vector3 ThrDrumOn(int i) { float a = (i < 4 ? 1f : -1f) * (0.393f + 0.785f * (i % 4)); return V3(-9f, 43f * Mathf.Sin(a), 32f + 43f * Mathf.Cos(a)); }
        float ThrDrumSize(int i) { float born = ThrAge - 0.5f - 0.05f * (i < 4 ? i : 7 - i + 4); return Mathf.Max(0f, VbSpring(born / 0.14f)) * (1f - ZpS(ThrT, thr.Off + 0.03f * i, thr.Off + 0.3f + 0.03f * i)); }
        float ThrDrumLit(int i) { float l = 1f - ZpL(ThrAge, 0.55f + 0.05f * i, 0.95f + 0.05f * i); if (ThrAge < 0.5f) l = 0f; return Mathf.Max(l, 1f - ZpL(ThrT - thr.Beat[i], 0.05f, 0.42f)) * (ThrT - thr.Beat[i] < 0.03f ? 0f : 1f); }
        /// A place of his in the arena.
        Vector3 ThrOut(Vector3 v) { V2 f = V2.FromAngle(thr.Face), s = f.Orthogonal(), g = ThrGodAt; v *= ThrUnit; return new Vector3(g.X + f.X * v.x + s.X * v.y * ThrSide, g.Y + f.Y * v.x + s.Y * v.y * ThrSide, Mathf.Max(1f, ThrGodZ + v.z)); }
        const float ThrSide = 1f;
        Vector3 ThrDrumAt(int i) => ThrOut(ThrDrumOn(i) + V3(6f, 0f, 0f));

        void ThrGod(float t)
        {
            float a = ThrGodA; if (a < 0.03f) return; int mode = pvMode; PvFloor(); float white = Mathf.Max(0.8f * (1f - ZpL(ThrAge, 0.28f, 0.6f)), 0.7f * ZpL(ThrT, thr.Off + 0.05f, thr.Off + 0.4f));
            if (MsThingBegin(FormThings + 0x330000, ThrGodAt, thr.Face, ThrUnit * (0.55f + 0.45f * ThrGodUp), ThrGold, 150f, (int)(ThrT * 60f) & 0xfffff, 0.96f * a, white, ThrGodZ))
            {
                if (BmAb("Raijin"))
                {
                    float born = 1f - ZpS(ThrAge, 0.55f, 0.95f), roar = ZpS(ThrAge, 0.5f, 0.62f) * (1f - ZpS(ThrAge, 0.95f, 1.25f)), end = thr.Off > 90f + thr.On ? ZpS(ThrAge, Game.RodTime - 0.5f, Game.RodTime - 0.4f) : 1f;
                    float sl = ThrT - thr.Arm[0], sr = ThrT - thr.Arm[1], kl = ThrBlow(sl), kr = ThrBlow(sr), sway = Mathf.Sin(ThrT * 2.1f);
                    var ring = BmBone.Root.Turn(V3(-9f, 0f, 32f), 0f, 0f, 0.04f * Mathf.Sin(ThrT * 1.1f)); BmHang("ring", ring, 0f, 1f);
                    for (int i = 0; i < 8; i++)
                    {
                        float k = ThrDrumSize(i), lit = ThrDrumLit(i), d = ThrT - thr.Beat[i]; if (k < 0.05f) continue; Vector3 at = ring.At(ThrDrumOn(i)); float hit = d < 0.4f ? Mathf.Exp(-d * 11f) * Mathf.Cos(d * 48f) : 0f; var b = BmBone.Along(at + V3(-4f * hit, 0f, 0f), V3(1f, 0f, 0f), at - V3(-9f, 0f, 32f));
                        bmHot = ThrGold.WithAlpha(0.45f * lit); BmHang("drum", b, 0f, k * (1f + 0.12f * hit), 1f); bmHot = default(Rgba); if (lit > 0.05f) BmHang("mark", b, 0f, k * (1f + 0.1f * lit));
                    }
                    BmHang("scarf", BmBone.Root.Turn(V3(-8f, 0f, 30f), 0.06f * Mathf.Sin(ThrT * 2.7f), 0.05f * Mathf.Sin(ThrT * 1.9f), 0.05f * Mathf.Sin(ThrT * 2.3f)));
                    var body = BmBone.Root.Turn(V3(0f, 0f, 4f), 0.10f + 0.03f * sway + 0.10f * (kl + kr) - 0.30f * roar, 0.30f * (kl - kr) * -1f, 0.07f * (kr - kl)); BmHang("body", body);
                    BmHang("head", body.Turn(V3(0f, 0f, 41f), 0.10f - 0.26f * roar + 0.14f * (kl + kr), 0.22f * (kl - kr), 0.05f * sway));
                    for (int k = -1; k <= 1; k += 2)
                    {
                        int arm = k > 0 ? 0 : 1; float s = ThrT - thr.Arm[arm], w = ThrAim(s); Vector3 sh = body.At(V3(-0.5f, k * 18.4f, 33.5f)); bool roll = end > 0.01f && thr.Off > ThrT; int to_ = roll ? (arm == 0 ? 0 : 4) + (int)(ThrT * 11f + arm) % 3 : thr.ArmTo[arm] % 4 + (arm == 0 ? 0 : 4); if (!roll && s > 1.5f) to_ = arm == 0 ? 1 : 5;
                        Vector3 skin = ring.At(ThrDrumOn(to_)) + V3(5.5f, 0f, 0f), ready = V3(17f + 1.5f * sway, k * (33f + 1f * sway), 50f + 2f * Mathf.Sin(ThrT * 2.1f + k)), up = V3(-0.35f, k * 0.30f, 0.9f).normalized;
                        Vector3 off = V3(0.72f, k * 0.42f, ThrDrumOn(to_).z > 20f ? -0.35f : 0.3f).normalized, hit = skin + off * 17.5f; if (roll) w = 0.5f + 0.5f * Mathf.Cos(ThrT * 69f + (k > 0 ? 0f : MathX.Pi));
                        Vector3 hand = Vector3.Lerp(ready, hit, w), dir = Vector3.Lerp(up, -off, w).normalized; if (born > 0f) { Vector3 wide = V3(4f, k * 46f, 58f); hand = Vector3.Lerp(hand, wide, born); dir = Vector3.Lerp(dir, V3(0f, k * 0.5f, 0.85f), born).normalized; }
                        AbReach("upper", "fore", 19f, 19.5f, sh, hand, body.Way(V3(-0.35f, k * 0.75f, -0.55f)), k > 0, 1.2f, out BmBone fe); BmHang("stick", BmBone.Along(fe.At(V3(19.8f, 0f, 0f)), dir, V3(0f, 0f, 1f)));
                    }
                }
                MsThingEnd();
            }
            FormDone(ThrGodAt, mode);
        }
        /// How far down the stick is, `s` s after its beat began: there in 0.05 s, a bounce, and up again.
        static float ThrAim(float s) => s < 0f || s > 0.4f ? 0f : s < ThrLag ? ZpS(s, 0f, ThrLag) : s < 0.1f ? 1f : 1f - ZpS(s, 0.1f, 0.34f);
        static float ThrBlow(float s) => s < 0f || s > 0.5f ? 0f : ZpL(s, 0f, ThrLag) * (1f - ZpS(s, 0.09f, 0.45f));

        void ThrDrumLight(V2 me, float age)
        {
            if (age < 0.3f) { EfBegin(me, 30f); for (int i = 0; i < 9; i++) { float u = Mathf.Repeat(ZpH(i) + age * 3.4f, 1f); V2 d = V2.FromAngle(i * MathX.Tau / 9f + 0.5f * u); float r1 = 110f * (1f - u) + 14f; ThrBolt(Zp3(me + d * (r1 + 44f * (1f - u) + 8f), 2f), Zp3(me + d * r1, 3f), 2f, ZpL(age, 0f, 0.08f) * Mathf.Sin(MathX.Pi * u), ZpSeed(i, 20f), 9f, 1, 5f); } EfEnd(); }
            float pil = age - 0.22f; if (pil > 0f && pil < 0.36f) { float f = 1f - pil / 0.36f; EfBegin(me); ThrGlow(Zp3(me, 20f), 90f * f, ThrAmber, 0.8f * f); if (zpG) { ZpShaft(me, 90f * f, 520f, ThrAmber.WithAlpha(0.42f * f), 0.9f); ZpShaft(me, 40f * f, 520f, ThrGold.WithAlpha(0.4f * f), 1f); } ThrBolt(Zp3(me + new V2(8f, -26f), 520f), Zp3(me, 2f), 15f * f, 1f, ZpSeed(3, 30f), 16f, 3, 0f, 1f); ThrBolt(Zp3(me + new V2(-20f, -26f), 520f), Zp3(me, 2f), 6f * f, f, ZpSeed(9, 30f), 40f, 3, 0f, 1f); EfEnd(); ThrLand(me, 104f, pil, 5, 16f); } else if (pil >= 0.36f) ThrLand(me, 104f, pil, 5, 16f);
            float a = ThrGodA, out_ = ZpL(ThrT, thr.Off + 0.1f, thr.Off + 1.1f), smoke = ZpS(age, 0.22f, 0.5f) * (1f - out_); V2 g = ThrGodAt; float gz = Mathf.Max(8f, ThrGodZ);
            EfBegin(g, 30f);
            if (!zpG) for (int i = 0; i < 34; i++)  // the storm he stands in: two arms of cloud wound from the floor round you up to his belt
            {
                float u = Mathf.Repeat(i / 34f + ThrT * 0.16f, 1f), an = u * 7.5f + (i & 1) * MathX.Pi + ThrT * 1.2f, r = Mathf.Lerp(34f, 13f, Mathf.Sqrt(u)) + 70f * out_; V2 at = V2.Lerp(V2.Lerp(me, g, 0.75f), g, u) + V2.FromAngle(an) * r; float lit = 0f; foreach (var h in thr.Hits) lit = Mathf.Max(lit, 1f - ZpL(ThrT - h.At, 0.05f, 0.3f));
                EfPuff(at, 5f + (gz + 2f) * u + 20f * out_, (8f + 6f * ZpH(i)) * (1f + 0.5f * out_), ThrDusk.Mix(ThrDuskHi, 0.25f + 0.4f * ZpH(i + 9)).Mix(ThrGold, 0.35f * lit).WithAlpha(0.5f * smoke * Mathf.Sin(MathX.Pi * Mathf.Min(1f, 0.12f + u * 0.95f))));
            }
            else { ThrGlow(ThrOut(V3(-9f, 0f, 32f)), 92f, ThrAmber, 0.16f * a); ThrGlow(Zp3(g, gz), 34f, ThrGold, 0.25f * a); ThrGlow(ThrOut(V3(8f, 0f, 51f)), 11f, ThrGold, 0.5f * a); }
            if (a > 0.3f) for (int i = 0; i < 8; i++)
            {
                if (ThrDrumSize(i) < 0.5f) continue; Vector3 at = ThrDrumAt(i); float d = ThrT - thr.Beat[i] - ThrLag + 0.01f, lit = ThrDrumLit(i); ThrGlow(at, 16f + 26f * lit, ThrGold, 0.12f + 0.7f * lit);
                if (d >= 0f && d < 0.4f) for (int k = 0; k < 3; k++) { float u = (d - 0.05f * k) / 0.3f; if (u <= 0f || u >= 1f) continue; ThrDisc(at, (9f + 30f * ZpOut(u, 0f, 1f)) * ThrUnit, 4f * u * 6f, 3.2f * (1f - u), (k == 0 && !zpG ? ThrCream : ThrGold).WithAlpha(1f - u)); }  // (the skin's rings)
                uint s = ZpSeed(700 + i, 9f); if (Rand01(ref s) < 0.45f) ThrBolt(at, ThrDrumAt(i % 4 == 3 ? i == 3 ? 7 : 3 : i + 1), 1.4f, 0.85f * a, s, 9f, 0, 0f, 0.9f);
            }
            if (!zpG && a > 0.2f) for (int i = 0; i < 9; i++) { float u = Mathf.Repeat(ZpH(i + 30) + ThrT * 0.9f, 1f); Vector3 v = V3(-2f, 16f * (ZpH(i + 40) - 0.5f), 58f + 34f * u); EfStick(ThrOut(v), ThrOut(v + V3(0f, 0f, 4f)), 2f * (1f - u), 0.3f, ThrCream.WithAlpha(a * (1f - u)), ThrGold.WithAlpha(0.4f * a * (1f - u))); }
            EfEnd();
        }

        /// A ring off a drum's skin, in the skin's own plane, `on` px ahead of it.
        void ThrDisc(Vector3 at, float r, float on, float w, Rgba col)
        {
            V2 f = V2.FromAngle(thr.Face), s = f.Orthogonal(); Vector3 was = default(Vector3); at += new Vector3(f.X, f.Y, 0f) * on;
            for (int i = 0; i <= 24; i++) { float a = i * MathX.Tau / 24f; Vector3 q = at + new Vector3(s.X, s.Y, 0f) * (Mathf.Cos(a) * r) + new Vector3(0f, 0f, Mathf.Sin(a) * r); q.z = Mathf.Max(1f, q.z); if (i > 0) EfStick(was, q, w, w, col, col); was = q; }
        }
    }
}
