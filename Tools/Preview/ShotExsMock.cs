using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// XSCLIP=<id>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d; exsmock.sh runs it, 1 player): Exsanguinate's rework acted out by the real figure and enemies in the real arena (XsMock below):
// `whirlpool` and `gallows`; `today` is the one in the game, played by the game. A mockup: nothing else goes by the game's rules (Docs/ExsanguinateRework.md).
// exsmock.sh compiles copies of a few of the game's files that ask this one first, so the game has nothing of it.
static partial class Shot {
  static bool ExsClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("XSCLIP"); if (env == null) return false;
    var inv = System.Globalization.CultureInfo.InvariantCulture; Func<string, string, string> var_ = (k, no) => Environment.GetEnvironmentVariable(k) ?? no;
    var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1;
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    var g = host.Game; g.Bot = false; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    bool today = q[0] == "today"; var m = XsMock.Of(today ? "whirlpool" : q[0]); V2 home = new V2(640f, 440f); const float Lead = 0.25f;  // (s he stands there first)
    me.Kit = Kit.Hemomancer; me.Role = Role.Tank; me.Stats = new Stats(); me.Def = Defs.Get(Role.Tank); me.Weapon = Defs.WeaponOf(WeaponId.BloodBlast); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f;
    foreach (var sl in me.Slots) sl.Id = AbilityId.None; if (today) { me.Slots[0].Id = AbilityId.Exsanguinate; me.Slots[0].MaxCharges = me.Slots[0].Charges = 1; me.Slots[0].Timer = 0f; me.MasteryXp.Clear(); }
    Func<EnemyType, V2, Enemy> put = (type, at) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; return e; };
    if (today && Environment.GetEnvironmentVariable("XSFOES") is string few) m.Foes.RemoveAll(f => m.Foes.IndexOf(f) < m.Foes.Count - int.Parse(few));  // (the last of them only: 1 is the heavy one, 0 nobody)
    var foes = m.Foes.Select(f => put(f.Type, home + f.Stand)).ToList(); var far = put(EnemyType.Brute, new V2(1500f, 80f));
    int from = q.Length > 2 ? int.Parse(q[2]) : 0, len = q.Length > 3 ? int.Parse(q[3]) : Mathf.RoundToInt((Lead + m.Real(m.Len)) * 60f), n = 0; float zoom = float.Parse(var_("XSZOOM", "2.05"), inv);
    var steps = new List<string>(); var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(1275f, 5f, 0f); set("aimLine", false);
    var rattle = typeof(ArenaApp).GetMethod("Rattle", f2); float was = -1f; ArenaApp.LkHome = home; ArenaApp.XsNow = today ? null : m; ArenaApp.LkLifts.Clear();
    for (int i = -30; i < len; i++) {
      float real = Mathf.Max(0f, i / 60f - Lead), t = m.Script(real); ArenaApp.LkT = t; ArenaApp.LkReal = real;
      g.State = MatchState.Fighting; me.Hp = me.MaxHp; me.InvulnT = 9f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear();
      foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
      int at = i; HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(240f, 0f), Ability = today && at >= 15 && at < 18 };
      foreach (var e in foes) { e.FireT = 99f; e.Hp = e.MaxHp; } far.FireT = 99f;
      if (!today) { me.FireCd = 1f; g.Bullets.Clear(); g.Effects.Clear(); g.Zones.Clear(); foreach (var e in foes) e.Pos = e.Disp = new V2(1500f, 860f); if (i > 0) { foreach (var v in m.Hits) if (m.Real(v.T) > was && m.Real(v.T) <= real && real > 0f) rattle.Invoke(app, new object[] { v.Shake, 0.22f }); was = real; } }
      Step(host); me.InvulnT = 0f; me.Flash = 0f; me.Aim = 0f; far.Pos = far.Disp = new V2(1500f, 80f); me.Pos = me.Disp = home;
      if (today) foreach (var e in foes) e.Disp = e.Pos;
      else {
        g.Bullets.Clear(); g.Effects.Clear(); g.Zones.Clear();
        for (int k = 0; k < foes.Count; k++) {
          var e = foes[k]; var f = m.Foes[k]; var s = m.At(k, t); e.Pos = e.Disp = home + s.At; e.Hp = e.MaxHp; e.FireT = 99f; e.FrozenT = e.FrostChillT = e.IceT = e.SlowT = 0f; e.StunT = s.Stunned ? 0.2f : 0f; e.Flash = 0f; e.AirT = 0f;
          ArenaApp.LkLifts[e.Id] = s.Z; ArenaApp.XsTips[e.Id] = s; foreach (float b in f.Struck) if (t >= b && real - m.Real(b) < 0.09f) e.Flash = 0.1f;
        }
      }
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); set("camZoom", zoom); set("camFocus", home + new V2(0f, -16f) - new V2(lean.X, -lean.Y)); set("trauma", 0f);
      if (i >= from && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(var_("XSLABEL", "0") == "1" ? t.ToString("0.00") : ""); }
      else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    /// One option: his body's keys (KatanaMoves.cs's letters, from 0), where every enemy is, and what is drawn. Times in s, the rest in px from him.
    public sealed class XsMock
    {
        public struct State { public V2 At, Way; public float Z, Turn; public bool Stunned; }  // (Turn: tipped toward Way, radians; its feet stay where it is)
        public sealed class Foe { public EnemyType Type; public V2 Stand; public float R, A, EndA, EndR; public bool Heavy; public List<float> Struck = new List<float>(); }
        public string Id; public float Len; internal ArenaApp.KtClip Body; public List<Foe> Foes = new List<Foe>(); public List<LightMock.Hit> Hits = new List<LightMock.Hit>();
        readonly LightMock clock = new LightMock();
        public float Script(float real) => clock.Script(real); public float Real(float t) => clock.Real(t);
        public const float Reach = 220f;
        const string Guard0 = "h 0 13 12 23|l 0 14 -11 25|b 0 0 10|B 0 0 10|y 0 0|c 0 4|n 0 12|w 0 8|s 0 0|u 0 0|p 0 0|r 0 0|R 0 -6 7 0|L 0 7 -6 0|e 0 0|E 0 0|g 0 0";

        // ---- The Red Whirlpool: he spins, blood floods out and turns with him, and it carries them round and in ----
        public const float WOut = 0.14f, WIn = 1f, WBurst = 1.16f;
        const string Whirl = "h 0 13 12 23,.1 5 9 15,.2 3 27 36,.5 1 29 38,.88 3 28 42,1 12 3 31,1.12 11 1 30,1.18 -5 23 46,1.45 -3 23 43,1.8 13 12 23|l 0 14 -11 25,.1 7 -8 14,.2 3 -27 30,.5 1 -29 30,.88 3 -28 34,1 12 -4 29,1.12 11 -2 28,1.18 -5 -23 46,1.45 -3 -23 43,1.8 14 -11 25"
            + "|n 0 12,.1 30,.2 -4,.5 -8,.88 -6,1 24,1.12 30,1.18 -26,1.45 -20,1.8 12|c 0 4,.1 11,.2 4,.88 2,1 8,1.12 10,1.18 1,1.45 2,1.8 4|u 0 0,.12 0,.3 15,.86 24,1.02 6,1.1 0|y 0 0,.1 -40,.2 20,.4 230,.7 560,.96 715,1.04 720,1.8 720|w 0 8,.1 -24,.2 14,1 0,1.8 8|s 0 0,.3 7,.86 7,1 0"
            + "|R 0 -6 7 0,.14 -6 8 0,.3 -4 4 2,.86 -4 4 2,1.1 -9 9 0,1.5 -9 9 0,1.8 -6 7 0|L 0 7 -6 0,.14 7 -7 0,.3 2 -4 -3,.86 2 -4 -3,1.1 10 -8 0,1.5 10 -8 0,1.8 7 -6 0|e 0 0,.14 0,.2 1,.98 1,1.06 0|E 0 0,.14 0,.2 1,.98 1,1.06 0|g 0 0,.9 0,1.08 1,1.17 0|b 0 0 10|B 0 0 10";
        static float Lin(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a)); static float Soft(float t, float a, float b) { float u = Lin(t, a, b); return u * u * (3f - 2f * u); } static float Ease(float t, float a, float b) { float u = 1f - Lin(t, a, b); return 1f - u * u * u; }
        public static float WHit(Foe f) => WOut + 0.2f * f.R / Reach;
        /// How far round the water has turned by then.
        public static float WTurn(float t) => 9.5f * Mathf.Pow(Mathf.Max(0f, t - WOut), 1.35f);
        State Whirled(Foe f, float t)
        {
            float hit = WHit(f), u = Lin(t, hit, WIn), sway = ArenaApp.XsNoise(f.Type.GetHashCode() + (int)(f.A * 50f));
            if (f.Heavy) { float k = Soft(t, hit, hit + 0.12f) * (1f - Soft(t, WIn, WIn + 0.2f)); V2 o = f.Stand.Normalized(); return new State { At = f.Stand + o * (2f * k * Mathf.Sin(t * 50f)), Way = o * -1f, Turn = 0.3f * k }; }
            if (u <= 0f) return new State { At = f.Stand, Way = new V2(1f, 0f) };
            float a = f.A + (f.EndA - f.A) * Mathf.Pow(u, 1.45f), r = Mathf.Lerp(f.R, f.EndR, Mathf.Pow(u, 1.9f)), pop = Lin(t, WBurst, WBurst + 0.34f), dip = Soft(t, hit, hit + 0.16f) * (1f - Soft(t, WIn + 0.02f, WIn + 0.16f));
            V2 rad = V2.FromAngle(a), tan = V2.FromAngle(a + MathX.Pi / 2f); r += 10f * (1f - (1f - pop) * (1f - pop)) * (pop > 0f ? 1f : 0f);
            return new State { At = rad * r, Way = (rad * 0.75f - tan * 0.65f).Normalized(), Turn = dip * (1.05f + 0.3f * Mathf.Sin(t * 13f + f.A * 3f)) + 0.35f * Mathf.Sin(MathX.Pi * pop), Z = dip * (7f + 5f * Mathf.Sin(t * 17f + f.A * 5f)) + 26f * Mathf.Sin(MathX.Pi * pop), Stunned = t > WIn };
        }

        // ---- The Gallows: limbs of blood out of his back string them up by the ankles over his head, and wring them out on him ----
        public const float GOut = 0.3f, GHeave = 0.48f, GUp = 0.78f, GDrop = 1.2f, GLand = 1.29f, GHigh = 112f;
        const string Gallow = "h 0 13 12 23,.12 12 2 15,.24 13 3 16,.33 -7 21 46,.42 -6 18 54,.47 2 12 58,.6 18 11 16,.68 17 12 14,.84 5 25 38,1.04 3 27 42,1.14 3 15 60,1.2 6 9 62,1.29 22 8 9,1.6 21 8 10,1.95 13 12 23|l 0 14 -11 25,.12 13 -2 13,.24 14 -2 14,.33 -7 -21 46,.42 -6 -18 54,.47 2 -12 58,.6 18 -11 16,.68 17 -12 14,.84 5 -25 38,1.04 3 -27 42,1.14 3 -15 60,1.2 6 -9 62,1.29 22 -8 9,1.6 21 -8 10,1.95 14 -11 25"
            + "|n 0 12,.12 34,.24 40,.33 -18,.46 -24,.6 40,.68 42,.84 -18,1.04 -28,1.2 -24,1.29 50,1.6 44,1.95 12|c 0 4,.12 9,.24 12,.33 1,.46 0,.6 11,.68 12,.84 3,1.04 2,1.2 0,1.29 14,1.6 13,1.95 4|w 0 8,.12 0,1.6 0,1.95 8|u 0 0,1.1 0,1.18 12,1.28 0|y 0 0|s 0 0"
            + "|R 0 -6 7 0,.14 -8 9 0,1.1 -8 9 0,1.18 -6 8 6,1.28 -12 9 0,1.6 -12 9 0,1.95 -6 7 0|L 0 7 -6 0,.14 8 -8 0,1.1 8 -8 0,1.18 6 -8 6,1.28 14 -8 0,1.6 14 -8 0,1.95 7 -6 0|e 0 0,.29 0,.32 1,.4 0,.48 0,.52 1,.62 0,1.2 0,1.23 1,1.32 0|E 0 0,.29 0,.32 1,.4 0,.48 0,.52 1,.62 0,1.2 0,1.23 1,1.32 0|g 0 0,.24 1,.32 0,.9 0,1.14 1,1.26 0|b 0 0 10|B 0 0 10";
        public static float GHit(Foe f) => GOut + 0.13f * f.R / Reach;
        public V2 Hang(Foe f) => V2.FromAngle(f.EndA) * f.EndR;
        State Hung(Foe f, float t)
        {
            float hit = GHit(f); V2 o = f.Stand.Normalized(), e = V2.FromAngle(f.EndA);
            if (f.Heavy) { float k = Soft(t, hit, GHeave + 0.08f) * (1f - Soft(t, GDrop, GDrop + 0.15f)); return new State { At = f.Stand + o * (1.6f * k * Mathf.Sin(t * 55f)), Way = o * -1f, Turn = 0.36f * k }; }
            float late = 0.05f * ((f.A * 7.3f) % 1f + 1f) * 0.5f, u = Lin(t, GHeave + late * 0.6f, GUp + late), up = 1f - (1f - u) * (1f - u), fall = Lin(t, GDrop, GLand), rise = Soft(t, 1.72f, 1.95f);
            V2 at = V2.Lerp(f.Stand, Hang(f), u * u * (3f - 2f * u)); float z = GHigh * up + 34f * Mathf.Sin(MathX.Pi * u), sway = Soft(t, GUp, GUp + 0.1f) * (1f - fall);
            float turn = t < GHeave ? 0.35f * Soft(t, hit, hit + 0.08f) : Mathf.Lerp(0.35f, MathX.Pi, Soft(t, GHeave, GUp + late)) + sway * 0.2f * Mathf.Sin(t * 15f + f.A * 4f);
            if (fall > 0f) { z = GHigh * (1f - fall * fall); turn = Mathf.Lerp(MathX.Pi, 1.5f, Soft(t, GDrop, GLand)); at = e * (f.EndR - 28f * fall); }
            float hop = Lin(t, GLand, GLand + 0.26f); if (hop > 0f) { z = 15f * Mathf.Sin(MathX.Pi * hop); turn = 1.5f * (1f - rise); }
            return new State { At = at, Z = z, Way = u > 0.5f ? e : o, Turn = turn, Stunned = t > GLand };
        }

        public State At(int k, float t) => Id == "whirlpool" ? Whirled(Foes[k], t) : Hung(Foes[k], t);

        public static XsMock Of(string id)
        {
            bool whirl = id == "whirlpool"; var m = new XsMock { Id = id, Len = whirl ? 2.15f : 2.3f }; m.Body = new ArenaApp.KtClip(whirl ? Whirl : Gallow);
            Action<EnemyType, float, float, bool> foe = (type, deg, r, heavy) => m.Foes.Add(new Foe { Type = type, A = deg * Mathf.Deg2Rad, R = r, Stand = V2.FromAngle(deg * Mathf.Deg2Rad) * r, Heavy = heavy });
            foe(EnemyType.Grunt, 8f, 150f, false); foe(EnemyType.Runner, 40f, 190f, false); foe(EnemyType.Grunt, 76f, 128f, false); foe(EnemyType.Spitter, 118f, 180f, false); foe(EnemyType.Grunt, 158f, 140f, false);
            foe(EnemyType.Grunt, 196f, 196f, false); foe(EnemyType.Runner, 236f, 132f, false); foe(EnemyType.Spitter, 276f, 186f, false); foe(EnemyType.Grunt, 318f, 145f, false); foe(EnemyType.RiotCaptain, 343f, 205f, true);
            int n = m.Foes.Count(f => !f.Heavy), i = 0; foreach (var f in m.Foes) { if (f.Heavy) continue; f.EndA = (i * 360f / n + 12f) * Mathf.Deg2Rad; while (f.EndA < f.A - 0.4f) f.EndA += MathX.Tau; if (whirl) f.EndA += MathX.Tau; f.EndR = whirl ? 47f : 84f + 10f * (i % 2); i++; }
            Action<float, float, float> hit = (t, shake, stop) => m.Hits.Add(new LightMock.Hit { T = t, Shake = shake, Stop = stop });
            if (whirl) { hit(WOut, 5f, 0.02f); hit(WIn, 4f, 0.03f); hit(WBurst, 13f, 0.08f); foreach (var f in m.Foes) { f.Struck.Add(WHit(f)); f.Struck.Add(WBurst); } }
            else { hit(GOut, 4f, 0f); hit(GHeave - 0.06f, 5f, 0.04f); hit(GLand, 14f, 0.09f); foreach (var f in m.Foes) { f.Struck.Add(GHit(f)); f.Struck.Add(0.95f); f.Struck.Add(GLand); } }
            clockOf(m); return m;
        }
        static void clockOf(XsMock m) { m.clock.Hits.AddRange(m.Hits); m.clock.Done(); }
    }

    public partial class ArenaApp
    {
        public static XsMock XsNow; public static readonly Dictionary<int, XsMock.State> XsTips = new Dictionary<int, XsMock.State>();
        internal static float XsNoise(int i) => EfNoise(i);
        static float XsAge(float t) => LkT < t ? -1f : LkReal - XsNow.Real(t);
        /// HmTick, as its pose is made.
        void XsPose(Player p, HmBody b, float[] v) { if (XsNow == null || p != game.Me) return; for (int k = 0; k < KtN; k++) v[k] = XsNow.Body.At(k, LkT, 0f); b.Feet = 1f; }
        /// EnemyLean: an enemy on its side, or upside down.
        bool XsLean(Enemy e)
        {
            if (XsNow == null || !XsTips.TryGetValue(e.Id, out var s)) return false; if (Mathf.Abs(s.Turn) < 0.01f) return true;
            float c = Mathf.Cos(s.Turn), k = Mathf.Sin(s.Turn); V2 w = s.Way; Vector3 along = new Vector3(w.X * c, w.Y * c, -k), across = new Vector3(-w.Y, w.X, 0f);
            M3Lean(along * w.X - across * w.Y, along * w.Y + across * w.X, new Vector3(w.X * k, w.Y * k, c)); return true;
        }

        /// DrawArenaOver.
        void XsDraw()
        {
            if (XsNow == null || LkReal <= 0f) return;
            if (XsNow.Id == "whirlpool") XsWhirl(LkT); else XsGallows(LkT);
        }

        /// The water: a real surface, its rim swollen, its arms turning, lit as the leeches' hides are.
        void XsWater(V2 c, float R, float t, float a, float high)
        {
            if (R < 6f || a <= 0.01f) return; const int rings = 18, segs = 84; float w = XsMock.WTurn(t);
            Func<float, float, float> edge = (an, r) => r * (1f + 0.03f * Mathf.Sin(an * 5f - w * 3f) + 0.03f * Mathf.Sin(an * 11f - w * 5f + 1f) + 0.022f * Mathf.Sin(an * 23f - w * 9f));
            Func<float, float, float> z = (f, an) => high * ((8f + 3.5f * Mathf.Sin(7f * an - w * 2f)) * Mathf.Exp(-Mathf.Pow((f - 0.9f) / 0.07f, 2f)) + (0.25f + 0.75f * f) * (4.2f + 4.2f * Mathf.Sin(3f * (an - w) + 7f * Mathf.Log(f + 0.06f, 2.718f))) + 1.6f * Mathf.Sin(8f * (an - w * 1.3f) + 11f * f)) * Mathf.Clamp01((1f - f) / 0.07f);
            EfBegin(c); EfDown(); var ring = new Vector3[2, segs + 1]; var ink = new Color[2, segs + 1];
            for (int i = 0; i <= rings; i++)
            {
                float f = i / (float)rings;
                for (int k = 0; k <= segs; k++)
                {
                    float an = k * MathX.Tau / segs, r = edge(an, R * f), h = z(f, an); V2 d = V2.FromAngle(an); var p = new Vector3(c.X + d.X * r, c.Y + d.Y * r, 1f + h);
                    float dr = (z(Mathf.Min(1f, f + 0.03f), an) - z(Mathf.Max(0f, f - 0.03f), an)) / (0.06f * R), da = (z(f, an + 0.05f) - z(f, an - 0.05f)) / (0.1f * Mathf.Max(14f, r)); var nrm = new Vector3(-d.X * dr * 1.7f + d.Y * da * 1.7f, -d.Y * dr * 1.7f - d.X * da * 1.7f, 1f).normalized;
                    ring[1, k] = EfCam(p); float deep = Mathf.Clamp01(h / (11f * Mathf.Max(0.3f, high))); ink[1, k] = LtSkin(p, nrm, 0.1f + 0.34f * deep * deep, 0.12f + 0.6f * deep, 0.05f, a * Mathf.Clamp01((1.02f - f) / 0.06f));
                }
                if (i > 0) for (int k = 0; k < segs; k++) EfQuadCam(ring[0, k], ring[0, k + 1], ring[1, k + 1], ring[1, k], ink[0, k], ink[0, k + 1], ink[1, k + 1], ink[1, k]);
                for (int k = 0; k <= segs; k++) { ring[0, k] = ring[1, k]; ink[0, k] = ink[1, k]; }
            }
            EfUp(); EfEnd();
            for (int i = 0; i < 46; i++)  // froth, carried round with it
            {
                float f0 = MathX.Fmod(OrbRnd(i) - t * (0.5f + 0.4f * OrbRnd(i + 90)), 1f); if (f0 < 0f) f0 += 1f; float f = 0.12f + 0.84f * f0, an = OrbRnd(i + 40) * MathX.Tau + w * (0.8f + 0.5f * (1f - f)); Vector3 was = Vector3.zero;
                for (int k = 0; k <= 4; k++) { float ak = an - 0.07f * k * (1.4f - f), fk = f + 0.008f * k; V2 q = c + V2.FromAngle(ak) * (R * fk); var n = Orb3(q, 3f + z(fk, ak)); if (k > 0) EfStick(was, n, 2.6f * (1f - (k - 1) / 4f), 2.6f * (1f - k / 4f), LtPale.WithAlpha(0.75f * a * (1f - (k - 1) / 4f)), LtRose.WithAlpha(0.75f * a * (1f - k / 4f))); was = n; }
            }
        }

        void XsWhirl(float t)
        {
            V2 c = game.Me.Disp; float R = 226f * OrbEase(t, XsMock.WOut, 0.42f) * (1f - OrbSoft(t, 0.94f, XsMock.WBurst)) , a = OrbLin(t, XsMock.WOut, 0.2f); var body = XsNow.Body; float y0 = HeroAloft(game.Me);
            XsWater(c, R, t, a, 1f); Vector3 chest = Orb3(c, 30f + y0);
            float first = XsAge(XsMock.WOut); if (first >= 0f && first < 0.4f) { float u = first / 0.4f; EfWave(c, 232f * OrbEase(u, 0f, 1f), 30f * (1f - u) + 4f, LtHot.WithAlpha(0.8f * (1f - u)), 56); LtSpray(Orb3(c, 8f), new Vector3(0f, 0f, 0.4f), first, 40, 420f, 5, 1f, 2.6f); }
            for (int k = 0; k < XsNow.Foes.Count; k++)
            {
                var f = XsNow.Foes[k]; var s = XsNow.At(k, t); float hit = XsMock.WHit(f), on = OrbEase(t, hit, hit + 0.16f), off = OrbLin(t, XsMock.WIn, XsMock.WBurst); V2 at = c + s.At; float body2 = f.Heavy ? 30f : 14f, r = s.At.Length, an = s.At.Angle; Vector3 heart = Orb3(at + s.Way * (s.Turn * 9f), s.Z + 22f);
                LtPop(heart, 15f, XsAge(hit), k); if (on <= 0f) continue;
                if (t < XsMock.WIn + 0.1f) for (int i = 0; i < 7; i++) { float g = i * MathX.Tau / 7f + t * 4f, h = (9f + 7f * OrbRnd(i + k * 7)) * (1f - OrbLin(t, XsMock.WIn - 0.05f, XsMock.WIn + 0.1f)); V2 d = V2.FromAngle(g); EfStick(Orb3(at + d * (body2 * 0.95f), 3f), Orb3(at + d * (body2 * 1.25f), 3f + h), 5f, 0.6f, LtWet, LtRose.WithAlpha(0.7f)); }  // (the water breaking on it)
                if (off < 1f)  // its blood, torn out of it and wound in to him the way the water goes
                {
                    float lead = 0.5f + 1.5f * r / 220f, wob = k * 1.7f; Func<float, Vector3> way = u => { float v = u * on, rr = Mathf.Lerp(r, 7f, v), aa = an + lead * v; V2 q = c + V2.FromAngle(aa) * rr; Vector3 p = Orb3(q, Mathf.Lerp(heart.z, chest.z, v) + 15f * Mathf.Sin(MathX.Pi * v) + 3f * Mathf.Sin(v * 14f - t * 20f + wob)); return Vector3.Lerp(heart, p, Mathf.Clamp01(v * 5f)); };
                    LtTube(way, u => (f.Heavy ? 4.6f : 3.5f) * (1f - 0.35f * u) * (1f + 0.75f * (LtGulp(u, MathX.Fmod(t * 2.4f + wob, 1f), 0.1f) + LtGulp(u, MathX.Fmod(t * 2.4f + wob + 0.5f, 1f), 0.1f))) * (1f - off), 26, 1f, 0.35f, 0f, 8);
                }
            }
            float up = OrbSoft(t, 0.86f, 1f), gone = OrbLin(t, 1.06f, XsMock.WBurst);  // the whole of it stands up round him and goes into his chest
            if (up > 0f && gone < 1f) for (int i = 0; i < 5; i++)
            {
                int j = i; float b0 = gone * 0.95f; Func<float, Vector3> way = u => { float v = Mathf.Lerp(b0, up, u), rr = Mathf.Lerp(74f, 3f, Mathf.Pow(v, 0.8f)), aa = j * MathX.Tau / 5f + XsMock.WTurn(t) * 1.5f + v * 4.6f; V2 q = c + V2.FromAngle(aa) * rr; return Orb3(q, 2f + 128f * Mathf.Sin(MathX.Pi * Mathf.Pow(v, 0.9f) * 0.92f) * (1f - 0.1f * v) + 4f * v); };
                LtTube(way, u => Mathf.Lerp(9.5f, 4.5f, u) * (1f - 0.6f * gone), 34, 1f, 0.4f, 0f, 10);
            }
            if (t > 0.9f) LtGlow(c, 90f, LtHot.WithAlpha(0.5f * OrbLin(t, 0.9f, 1.1f) * (1f - OrbLin(t, XsMock.WBurst, 1.5f))));
            XsBurst(c, XsAge(XsMock.WBurst), 96f, t);
        }

        /// The drain landing: a crown of blood, and his health back.
        void XsBurst(V2 c, float age, float r, float t) { if (age < 0f) return; LtSlam(c, r, age, 21, t, 1.2f); LtPop(Orb3(c, 34f), 40f, age, 4); OrbMended(c, age, 3); OrbMended(c, age - 0.12f, 11); }

        void XsGallows(float t)
        {
            V2 c = game.Me.Disp; Vector3 back = Orb3(c - new V2(7f, 0f), 30f); float fall = OrbLin(t, XsMock.GDrop, XsMock.GLand), gone = OrbSoft(t, XsMock.GLand, 1.52f), wring = OrbSoft(t, 0.84f, 0.92f) * (1f - OrbLin(t, 1.1f, XsMock.GDrop)), pool = OrbEase(t, 0.84f, 1.15f);
            if (pool > 0f) LtPuddle(c, 88f * pool * (1f - 0.4f * OrbSoft(t, 1.3f, 1.8f)), t, 1f - OrbSoft(t, 1.5f, 1.95f), 3);
            LtPop(back + new Vector3(0f, 0f, 8f), 34f, XsAge(XsMock.GOut), 2); if (t > 0.08f && t < XsMock.GOut) LtGlow(c, 54f, LtHot.WithAlpha(0.5f * OrbLin(t, 0.08f, 0.28f)));
            for (int k = 0; k < XsNow.Foes.Count; k++)
            {
                var f = XsNow.Foes[k]; var s = XsNow.At(k, t); float hit = XsMock.GHit(f), reach = OrbEase(t, XsMock.GOut, hit); if (reach <= 0f) continue; V2 at = c + s.At, o = f.Stand.Normalized(), e = f.Heavy ? o : V2.Lerp(o, V2.FromAngle(f.EndA), OrbSoft(t, XsMock.GHeave, XsMock.GUp)); float big = f.Heavy ? 1.5f : 1f, rise = f.Heavy ? 0f : OrbSoft(t, XsMock.GHeave, XsMock.GUp);
                LtPop(Orb3(at, 12f), 17f, XsAge(hit), k);
                Vector3 hold = Orb3(at, s.Z + (f.Heavy ? 26f : 4f)), tip = Vector3.Lerp(back, hold, reach); float far = (tip - back).magnitude, peak = Mathf.Lerp(0.3f * far + 12f, 96f, rise) * (1f - 0.55f * fall), sqz = f.Heavy ? OrbSoft(t, XsMock.GHeave, XsMock.GHeave + 0.1f) : 0f;
                Vector3 down = Vector3.Lerp(new Vector3(e.X * 0.45f * far, e.Y * 0.45f * far, -0.15f * far), new Vector3(e.X * 40f, e.Y * 40f, -44f), rise); if (f.Heavy) { peak *= 1f - 0.6f * sqz; down.z = 0f; }
                if (gone < 1f)
                {
                    float flow = t * 2.6f + k * 0.37f, wet = Mathf.Max(wring, f.Heavy ? sqz * (1f - fall) : 0f);
                    LtTube(LtBez(back, new Vector3(e.X * (14f + 0.15f * far), e.Y * (14f + 0.15f * far), peak), tip, down, 5f * (1f - 0.7f * rise), t * 12f + k * 2f), u => Mathf.Lerp(6.4f, 3.1f, u) * big * (1f + 0.8f * wet * (LtGulp(u, 1f - MathX.Fmod(flow, 1f), 0.09f) + LtGulp(u, 1f - MathX.Fmod(flow + 0.5f, 1f), 0.09f))) * (1f - gone), (int)Mathf.Clamp(far / 4.5f, 16f, 44f), 1f, 0.25f * wet, 0.8f);
                    if (reach < 1f) LtMaw(tip, tip - back, 9f, 0.9f, 1f);
                    float wound = OrbSoft(t, hit, hit + 0.08f); if (wound > 0.05f && t < XsMock.GLand)  // round its ankles (the heavy one: its chest)
                    {
                        float R = f.Heavy ? 33f : 7.5f, z0 = f.Heavy ? 18f : 2f; V2 axis = s.Way * Mathf.Sin(s.Turn); float ca = Mathf.Cos(s.Turn);
                        LtTube(u => { float g = u * 2f * MathX.Tau * wound + e.Angle, h = z0 + 9f * u; return new Vector3(at.X + Mathf.Cos(g) * R + axis.X * h, at.Y + Mathf.Sin(g) * R + axis.Y * h, s.Z + h * ca); }, u => 2.6f * big * (1f - 0.4f * u), 24, 1f, 0.2f, 0.7f, 8);
                    }
                }
                if (!f.Heavy && wring > 0f)  // wrung out: it runs down out of them onto him and the floor
                {
                    Vector3 head = new Vector3(at.X + s.Way.X * Mathf.Sin(s.Turn) * 40f, at.Y + s.Way.Y * Mathf.Sin(s.Turn) * 40f, s.Z + Mathf.Cos(s.Turn) * 40f);
                    for (int i = 0; i < 2; i++) { int j = i; V2 to = c + V2.FromAngle(f.EndA) * (i == 0 ? 9f : 50f); float zt = i == 0 ? 46f : 2f; LtTube(u => new Vector3(Mathf.Lerp(head.x, to.X, u), Mathf.Lerp(head.y, to.Y, u), Mathf.Lerp(head.z, zt, u * u) + (j == 0 ? 15f * Mathf.Sin(MathX.Pi * u) : 0f)), u => (i == 0 ? 2.5f : 1.9f) * wring * (1f + 0.35f * Mathf.Sin(u * 20f - t * 46f)), 12, 0.95f, 0.45f, 0f, 6); }
                    for (int i = 0; i < 5; i++) { float v = MathX.Fmod(t * 3.1f + OrbRnd(i + k * 11), 1f); V2 q = OrbXY(head) + V2.FromAngle(OrbRnd(i + k * 5) * MathX.Tau) * (11f * OrbRnd(i + k * 3)); float z = head.z * (1f - v * v); EfStick(Orb3(q, z), Orb3(q, z + 11f), 2.6f, 0.4f, LtWet.WithAlpha(wring), LtWet.WithAlpha(0f)); }
                }
                if (t >= XsMock.GLand && !f.Heavy) { float age = XsAge(XsMock.GLand); LtPop(Orb3(at, 8f), 20f, age, k + 30); }
            }
            if (wring > 0f) { LtGlow(c, 80f, LtHot.WithAlpha(0.45f * wring)); OrbMended(c, XsAge(0.9f), 3); }
            XsBurst(c, XsAge(XsMock.GLand), 112f, t);
        }
    }
}
