using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// CALLMOCK=<id>[,<every>] (GPU=1 VIEW=3d; callmock.sh runs it): reworks of the Soldier's nine Calling weapons (the ones upgrade cards give you) acted out by the real figure, allies and enemies in the real
// arena. This file is the stage and the shared effects; the moves are ShotCallMoves.cs. A mockup: nothing is played by the game's rules; Docs/CallingWeaponsRework.md says what each is.
// "<weapon>-today" is the game itself, playing that Calling by its own rules. callmock.sh compiles copies of a few of the game's files that ask this one first, so the game has nothing of it.
static partial class Shot {
  static bool CallClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("CALLMOCK"); if (env == null) return false;
    var inv = System.Globalization.CultureInfo.InvariantCulture; var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1, n = 0; const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    Func<string, float, float> num = (k, d) => { var v = Environment.GetEnvironmentVariable(k); return v == null ? d : float.Parse(v, inv); };
    NetPeer.PeerTimeout = 1e9; bool today = q[0].EndsWith("-today"); string gun = q[0].Substring(0, q[0].IndexOf('-')); var call = CallMoves.Calls[gun]; var def = Array.Find(Upgrades.All, u => u.Calling == call && u.CallingTier == 1);
    var g = host.Game; g.Bot = false; foreach (var o in others) o.Game.Bot = false; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4)); V2 home = new V2(640f, 450f);
    foreach (var pl in g.Players.Values) { pl.Stats = new Stats(); pl.AegisT = 0f; foreach (var sl in pl.Slots) sl.Id = AbilityId.None; }
    me.Kit = Kit.Soldier; me.Role = (Role)def.Role; me.Def = Defs.Get(me.Role); me.Weapon = today ? Defs.Weapon(me.Role, Kit.Soldier, 0) : Defs.WeaponOf(WeaponId.Scattergun); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f;
    var allies = g.Players.Values.Where(p => p != me).ToList(); for (int i = 0; i < allies.Count; i++) { var o = allies[i]; o.Kit = i == 0 ? Kit.Ninja : Kit.Knight; o.Role = i == 0 ? Role.Dps : Role.Tank; o.Def = Defs.Get(o.Role); o.Weapon = Defs.Weapon(o.Role, o.Kit, 0); o.MaxHp = 100f; o.Hp = 100f; }
    if (today) { g.GrantUpgrade(me.Id, Array.IndexOf(Upgrades.All, def)); if (Game.WayOf(call) == Game.CallingWay.SecondSlot) typeof(Game).GetMethod("DoSwap", inst).Invoke(g, new object[] { me }); }
    var m = CallMoves.Of(q[0]); var foes = new List<Enemy>();
    Func<EnemyType, V2, Enemy> put = (type, at) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Speed = 0f; e.Pos = e.Disp = at; e.Hp = e.MaxHp = 1e6f; return e; };
    foreach (var f in m.Foes) foes.Add(put(f.Type, home + CallMoves.XY(f.At(0f)))); var far = put(EnemyType.Brute, new V2(1500f, 80f));
    var steps = new List<string>(); var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(1275f, 5f, 0f); var shotAt = typeof(Game).GetMethod("SpawnBullet", inst);
    if (Environment.GetEnvironmentVariable("CWCLOSE") == "1") { var on = m.Base; m.Look = t => on(t) + new Vector3(8f, -16f, 0f); }
    float zoom = num("CWZOOM", m.Zoom * 1.1f), from = num("CWFROM", 0f); int len = Mathf.RoundToInt(Mathf.Min(num("CWTO", 99f), m.RealLen) * 60f); ArenaApp.XwHome = home; ArenaApp.XwNow = m; ArenaApp.XwAct = !today;
    for (int i = -40; i < len; i++) {
      float real = Mathf.Max(0f, i / 60f), t = m.Script(real); const float dt = 1f / 60f; ArenaApp.XwT = t; ArenaApp.XwReal = real; g.State = MatchState.Fighting; me.Hp = me.MaxHp; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); foreach (var o in allies) o.DashT = 0f;
      ((System.Collections.IDictionary)typeof(ArenaApp).GetField("hurtBars", f2).GetValue(app)).Clear(); foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
      foreach (var c in others) c.Poll(); far.Pos = far.Disp = new V2(1500f, 80f); far.FireT = 99f; foreach (var o in allies) o.InvulnT = 9f; me.InvulnT = today ? 0f : 0.1f;
      if (today) {  // the game, by its own rules: Fire held, a charge let go when it's full, shots for the Flak Mount
        for (int k = 0; k < foes.Count; k++) { var e = foes[k]; e.FireT = 99f; e.Hp = 1e6f; e.Ang = MathX.Pi; if (i < 0) e.Pos = e.Disp = home + CallMoves.XY(m.Foes[k].Stand); }
        for (int k = 0; k < allies.Count; k++) { var o = allies[k]; o.Pos = o.Disp = k < m.Allies.Count ? home + CallMoves.XY(m.Allies[k].At(0f)) : new V2(150f, 820f); o.FireCd = 9f; o.Firing = false; if (k < m.Allies.Count && i < 0) o.Hp = 40f; }
        if (gun == "flak" && i >= 0 && i % 14 == 3) { var f = m.Foes[i / 14 % m.Foes.Count]; V2 a = home + CallMoves.XY(f.Stand); shotAt.Invoke(g, new object[] { Defs.SmallShot, a, (home - a).Normalized() * 150f, 0f, 3f, 5f, 0, false, 0f }); }
        bool charge = me.Weapon.Charge; if (charge && i > 0 && i % 84 == 78) me.BowRelease = 1.1f; me.Pos = home;
        g.FixedStep(dt, new PlayerInput { AimAt = home + new V2(230f, 0f), Fire = i >= 6 && (!charge || i % 84 < 78) }); g.Update(dt); me.Disp = me.Pos;
      } else {
        HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(220f, 0f) }; me.FireCd = 1f; foreach (var e in foes) e.Pos = e.Disp = new V2(1500f, 820f); Step(host); g.Bullets.Clear(); g.Effects.Clear(); g.Zones.Clear(); me.InvulnT = 0f; me.Flash = 0f;
        me.Pos = me.Disp = home + CallMoves.XY(m.Base(t)); me.Aim = 0f;
        for (int k = 0; k < allies.Count; k++) { var o = allies[k]; o.InvulnT = 0f; o.Flash = 0f; bool on = k < m.Allies.Count; o.Pos = o.Disp = on ? home + CallMoves.XY(m.Allies[k].At(t)) : new V2(150f, 820f); o.Hp = on ? Mathf.Max(1f, 100f * m.Allies[k].Health(t)) : 100f; o.Aim = on ? m.Allies[k].Aim : 0f; o.AimAt = o.Pos + V2.FromAngle(o.Aim) * 200f; o.FireCd = 9f; o.Firing = false; }
        for (int k = 0; k < foes.Count; k++) {
          var e = foes[k]; var f = m.Foes[k]; var at = f.At(t); e.Pos = e.Disp = home + CallMoves.XY(at); e.Hp = e.MaxHp; e.FireT = 99f; e.FrozenT = e.FrostChillT = e.IceT = e.SlowT = 0f; e.StunT = f.Stunned(t) ? 0.2f : 0f; e.KnockLeft = V2.Zero; e.Ang = e.Facing = MathX.Pi;
          e.AirFrom = 0f; e.AirMax = 0.96f; if (at.z < 3f) at.z = 0f; e.AirT = at.z <= 0.3f ? 0f : 0.96f * (1f - Mathf.Asin(Mathf.Clamp(at.z / 60.8f, 0f, 1f)) / MathX.Pi); e.Flash = 0f; foreach (var b in f.Blows) if (b.Hurts && t >= b.T && real - m.Real(b.T) < 0.09f) e.Flash = 0.1f;
        }
      }
      foreach (var p in g.Players.Values) p.HealShow = 0f; Time.time += dt; Time.unscaledTime += dt; Time.deltaTime = Time.unscaledDeltaTime = dt; Time.frameCount++;
      V2 shake = V2.Zero; if (!today) foreach (var v in m.Hits) { float a = real - m.Real(v.T); if (a >= 0f && a < 0.24f) shake += V2.FromAngle(a * 95f + v.T * 7f) * (v.Shake * (1f - a / 0.24f)); }
      var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); set("camZoom", zoom); set("camFocus", home + CallMoves.XY(m.Look(t)) - new V2(lean.X, -lean.Y) + shake); set("trauma", 0f); set("aimLine", false);
      if (i >= from * 60f && i >= 0 && i % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(Environment.GetEnvironmentVariable("CWLABEL") == "1" ? t.ToString("0.00") : ""); } else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    /// A weapon's rework acted out. Body: KatanaMoves.cs's pose language (h the gun hand, b its barrel, l the free hand, g how far that is on the gun, R and L the feet, the chest and the whole
    /// body), in the figure's units. Everything else in px from where it began: x ahead, y to its right, z up. T: the move's own time, which the hit-stops hold.
    public sealed class CallMock
    {
        internal ArenaApp.KtClip Body;
        public string Gun = "Scattergun", Mount; public float Tip = 30f, Len = 4f, Zoom = 2.35f;
        public Func<float, Vector3> Look = t => new Vector3(120f, -8f, 0f), Base = t => Vector3.zero, MountWay = t => new Vector3(1f, 0f, 0.1f), MountOff = t => Vector3.zero;
        public Func<float, bool> Hidden = t => false, Bare = t => false;      // (Hidden: the whole figure; Bare: its hands empty)
        public Func<float, float> Lit = t => 0f, Spin = t => 0f, Heat = t => 0f, Slide = t => 0f;  // the gun's own parts: coils, a mount's barrels, how hot, the spike along its rails
        public List<BarMock.Foe> Foes = new List<BarMock.Foe>(); public List<BarMock.Hit> Hits = new List<BarMock.Hit>(); public List<Ally> Allies = new List<Ally>();
        public List<Kick> Kicks = new List<Kick>(); public List<Boom> Booms = new List<Boom>();
        public Action<ArenaApp, float, bool> Fx = (a, t, glow) => { }; public Action<ArenaApp, float> Floor = (a, t) => { };

        public struct Kick { public float T, K; public Rgba Col; public bool Quiet; }           // the gun goes off: how hard
        public struct Boom { public float T, R, Hang; public Vector3 At; public Rgba Col; public bool Fire; }
        public sealed class Ally { public Vector3 Stand; public Func<float, Vector3> Way; public float Hp = 0.35f, Aim; public List<Vector2> Heals = new List<Vector2>(); public Vector3 At(float t) => Way != null ? Way(t) : Stand; public float Health(float t) { float h = Hp; foreach (var x in Heals) h += x.y * Mathf.Clamp01((t - x.x) / 0.14f); return Mathf.Clamp01(h); } }

        /// On the move: how much it walks (0 stands as the clip says, 1 steps with Base), where its own gun points (degrees to its right of ahead), what knocks it about, and its own gun's shots.
        public Func<float, float> March, Aim = t => 0f; public List<Vector3> Jolts = new List<Vector3>(); public List<Volley> Volleys = new List<Volley>();
        public struct Volley { public float T, Far; public Rgba Col; }
        /// Knocked back by something on its shoulder: when, how hard, and which way it turns it.
        public void Jolt(float t, float k, float turn = 1f) { Jolts.Add(new Vector3(t, k, turn)); }

        List<Vector2> stops = new List<Vector2>();
        public float Script(float real) { float t = real; foreach (var h in stops) if (t > h.x) t = Mathf.Max(h.x, t - h.y); return t; }
        public float Real(float t) { float r = t; foreach (var h in stops) if (h.x < t) r += h.y; return r; }
        public void Done() { Hits.Sort((a, b) => a.T.CompareTo(b.T)); stops = Hits.Where(h => h.Stop > 0f).Select(h => new Vector2(h.T, h.Stop)).ToList(); }
        public float RealLen => Real(Len);

        public void Hurt(BarMock.Foe f, float t, Vector3 go, float up, float size = 1f, float stop = 0f, float shake = 1.5f, float dur = 0.45f, float stun = 0.7f, float mark = 24f)
        {
            Vector3 at = f.At(t); f.Blows.Add(new BarMock.Blow { T = t, Dur = dur, Go = go, Up = up, Stun = stun, Hurts = true });
            if (size > 0f) Hits.Add(new BarMock.Hit { T = t, At = at + new Vector3(0f, 0f, mark), Size = size, Dir = Mathf.Atan2(go.y, go.x), Stop = stop, Shake = shake, Gold = true });
        }
        /// A blast: everyone within `r` of `at` thrown out from it.
        public void Blast(float t, Vector3 at, float r, float push, float up, float stop = 0.05f, float shake = 7f, float show = 0f, Rgba? col = null, float hang = 0.8f)
        {
            Booms.Add(new Boom { T = t, At = at, R = show > 0f ? show : r, Hang = hang, Fire = col == null, Col = col ?? new Rgba(1f, 0.5f, 0.16f) }); Hits.Add(new BarMock.Hit { T = t, At = at, Size = 0f, Stop = stop, Shake = shake, Kind = 'n' });
            foreach (var f in Foes) { Vector3 d = f.At(t) - at; if (d.z > 40f) continue; d.z = 0f; float l = Mathf.Max(1f, d.magnitude); if (l > r + 12f) continue; Vector3 e = l < 4f ? new Vector3(1f, 0f, 0f) : d / l; float near = 1f - 0.4f * l / (r + 12f); f.Blows.Add(new BarMock.Blow { T = t + 0.05f * l / r + 0.001f, Dur = 0.55f, Go = e * (push * near), Up = up * near, Stun = 0.8f, Hurts = true }); }
        }
        public void Shoot(float t, float k = 1f, Rgba? col = null, bool quiet = false) { Kicks.Add(new Kick { T = t, K = k, Col = col ?? new Rgba(1f, 0.72f, 0.36f), Quiet = quiet }); Hits.Add(new BarMock.Hit { T = t, Size = 0f, Shake = 3.2f * k, Kind = 'n' }); }
        public void Slam(float t, Vector3 at, float r, float stop = 0.05f, float shake = 8f, bool gold = true) { Hits.Add(new BarMock.Hit { T = t, At = at, Size = r, Stop = stop, Shake = shake, Kind = 's', Gold = gold }); }
        public void Heal(int k, float t, float amount) { Allies[k].Heals.Add(new Vector2(t, amount)); }
    }

    public partial class ArenaApp
    {
        public static CallMock XwNow; public static float XwT, XwReal; public static bool XwAct; public static V2 XwHome; readonly KtBody xwBody = new KtBody();
        public static readonly Rgba XwW = new Rgba(1f, 0.99f, 0.95f), XwInk = new Rgba(0.03f, 0.03f, 0.05f), XwFire = new Rgba(1f, 0.5f, 0.16f), XwAmber = new Rgba(1f, 0.74f, 0.3f), XwCyan = new Rgba(0.35f, 0.95f, 1f), XwGreen = new Rgba(0.4f, 1f, 0.62f), XwBlue = new Rgba(0.45f, 0.68f, 1f), XwRed = new Rgba(1f, 0.3f, 0.3f),
            XwSmokeC = new Rgba(0.62f, 0.62f, 0.66f), XwSteel = new Rgba(0.36f, 0.4f, 0.47f), XwSteelHi = new Rgba(0.66f, 0.71f, 0.79f), XwDark = new Rgba(0.13f, 0.14f, 0.18f);
        static bool XwOn(Player p) => XwNow != null && XwAct && p != null && p.Weapon != null && p.Weapon.Id == WeaponId.Scattergun && p.Kit == Kit.Soldier;

        // ---- the body and what it holds
        static void XwPose(CallMock m, float t, float[] v)
        {
            for (int k = 0; k < KtN; k++) v[k] = m.Body.At(k, t, 0f);
            float calm = Mathf.Sin(XwReal * 2.4f); v[KtHand + 2] += 0.35f * calm; v[KtLeft + 2] += 0.35f * calm; v[KtCrouch] += 0.35f * calm;
            foreach (var s in m.Kicks) { float a = t - s.T; if (a < 0f || a > 0.34f) continue; float q = a < 0.03f ? a / 0.03f : (1f - (a - 0.03f) / 0.31f) * (1f - (a - 0.03f) / 0.31f); q *= s.K; Vector3 w = KtWay(v[KtBlade], v[KtBlade + 1]); v[KtHand] -= w.x * 6f * q; v[KtHand + 1] -= w.y * 6f * q; v[KtHand + 2] += 1.5f * q; v[KtBlade + 1] += 11f * q; v[KtLean] -= 8f * q; v[KtCrouch] += 2.5f * q; v[KtTwist] += 5f * q; }
            float aim = m.Aim(t); v[KtBlade] += aim; v[KtTwist] += 0.45f * aim; foreach (var j in m.Jolts) { float a = t - j.x; if (a < 0f || a > 0.36f) continue; float q = j.y * (a < 0.03f ? a / 0.03f : Mathf.Cos((a - 0.03f) * 14f) * (1f - (a - 0.03f) / 0.33f)); v[KtTwist] += 11f * q * j.z; v[KtLean] -= 7f * q; v[KtCrouch] += 2.6f * Mathf.Abs(q); v[KtSide] += 6f * q * j.z; v[KtHand + 2] += 1.2f * q; }
            if (m.March != null) XwMarch(m, t, v, m.March(t));
        }
        /// Steps that hold the floor: each foot stands where it came down while the body goes on over it, then swings to where the body is about to be. The body dips and rocks with them and leans into the way it goes.
        static void XwMarch(CallMock m, float t, float[] v, float k)
        {
            if (k <= 0f) return; const float d = 0.235f; float s = (t + 10f) / d; int n = (int)s; float u = s - n; Vector3 now = m.Base(t), go = (m.Base(t + 0.02f) - m.Base(t - 0.02f)) / 0.04f; float fast = Mathf.Clamp01(go.magnitude / 70f), e = k * (0.35f + 0.65f * fast);
            for (int f = 0; f < 2; f++)
            {
                Vector3 rest = f == 0 ? new Vector3(-10f, 9f, 0f) : new Vector3(10f, -8f, 0f); Func<int, Vector3> down = i => m.Base((i + 1.5f) * d - 10f); Vector3 p; float up = 0f;
                if (n % 2 == f) { float w = u * u * (3f - 2f * u); p = Vector3.Lerp(down(n - 2), down(n), w); up = (3f + 5f * fast) * Mathf.Sin(MathX.Pi * u); } else p = down(n - 1);
                Vector3 at = Vector3.ClampMagnitude((p - now) / MsHeroU, 15f) + rest; int c = f == 0 ? KtFootR : KtFootL; v[c] = Mathf.Lerp(v[c], at.x, k); v[c + 1] = Mathf.Lerp(v[c + 1], at.y, k); v[c + 2] = Mathf.Lerp(v[c + 2], up, k);
            }
            float dip = (1f - u) * (1f - u), rock = Mathf.Sin(MathX.Pi * s); v[KtCrouch] += e * (3.4f * dip - 0.6f); v[KtSide] += e * 3.5f * rock + k * Mathf.Clamp(go.y * 0.11f, -11f, 11f); v[KtRoll] += k * Mathf.Clamp(go.y * 0.05f, -5f, 5f); v[KtLean] += k * Mathf.Clamp(go.x * 0.1f, -8f, 10f); v[KtTwist] += e * 4f * rock; v[KtHand + 2] += e * (0.9f - 1.8f * dip);
        }
        KtBody XwK(Player p) { var k = xwBody; k.Weapon = p.Weapon.Id; XwPose(XwNow, XwT, k.Now); k.Stepped = true; k.Walks = false; k.Legs = 9f; k.At = KtClock - 1f; k.LegsOn = 1f; k.Clock = KtClock; k.Path.Clear(); return k; }
        static Vector3 XwOut(float[] v, Vector3 fig) { var d = KtTurn(v, fig - new Vector3(0f, 0f, KtHips)); return new Vector3(d.x, d.y, d.z + KtHips + v[KtUp]) * MsHeroU; }
        /// A point of the gun, px from where the move began: `along` its barrel (its own units), at `t`.
        public static Vector3 XwGun(float t, float along, float over = 0f) { var v = new float[KtN]; XwPose(XwNow, t, v); Vector3 way = KtWay(v[KtBlade], v[KtBlade + 1]), up = ZbUp(v[KtBlade], v[KtBlade + 1]); return XwOut(v, KtV(v, KtHand) + way * (along * SdK) + up * (over * SdK)) + XwNow.Base(t); }
        public static Vector3 XwWay(float t) { var v = new float[KtN]; XwPose(XwNow, t, v); return KtTurn(v, KtWay(v[KtBlade], v[KtBlade + 1])).normalized; }
        public static Vector3 XwFist(float t, bool left = true) { var v = new float[KtN]; XwPose(XwNow, t, v); return XwOut(v, KtV(v, left ? KtLeft : KtHand) + new Vector3(2f, 0f, 1f)) + XwNow.Base(t); }
        static Vector3 XwPad(float[] v, CallMock m, float t) => new Vector3(-3.5f + 0.45f * v[KtLean] * 0.5f, 10.5f, 43f - v[KtCrouch]) + m.MountOff(t);
        public static Vector3 XwMount(float t, float along = 0f) { var v = new float[KtN]; XwPose(XwNow, t, v); return XwOut(v, XwPad(v, XwNow, t) + XwNow.MountWay(t).normalized * along) + XwNow.Base(t); }
        /// The shoulder minigun's muzzle (`XwMountDraw`).
        public static Vector3 XwMuz(float t) => XwMount(t, 14f) - new Vector3(0f, 0f, 5f);

        void XwPart(string part, Vector3 at, Vector3 x, Vector3 z, Rgba hot = default(Rgba), float scale = 1f) { var g = WpFind(part, Kit.Soldier); if (g == null) return; BmPlace(at, x, z); bmScale = SdK * scale; bmTint = Rgba.White; bmHot = hot; BmDraw(g.M.Part(part, BmLevel), 1f, 0f); bmHot = default(Rgba); }

        bool XwSoldier(Player p, float r, float t, Rgba col)
        {
            var m = XwNow; if (m.Hidden(XwT)) return true;
            EngFrame(p.Disp, p.Aim, r, t, col.A, 0f); if (!PvModelBegin(mO)) return false;
            float unit = mU; MsBeginHere(unit * M3Scale, MsHeroEdge(p.Def.Color)); HeroLean(p); msCast = true;
            var v = XwK(p).Now; float g = m.Bare(XwT) ? 0f : v[KtGrip]; Vector3 way = KtWay(v[KtBlade], v[KtBlade + 1]), up = ZbUp(v[KtBlade], v[KtBlade + 1]), rh = KtV(v, KtHand), lh = KtV(v, KtLeft); var body = WpBodyOf(p.Id); bool known = body.R.sqrMagnitude > 1f;
            if (known) rh = body.R + Vector3.ClampMagnitude(rh - body.R, 27f); lh = Vector3.Lerp(lh, rh + way * ZbFore + up * 0.5f, g); if (known) lh = body.L + Vector3.ClampMagnitude(lh - body.L, 27f);
            mU = unit * MsHeroU; heroRodR = way; heroRodL = Vector3.Lerp(new Vector3(0.3f, 0f, 0.95f), way, g).normalized; heroTwist = float.NaN; heroBrace = 0f; heroElbowR = Vector3.zero; sdOn = false; sdMoveNow = null;
            MsHero(p, Mathf.Min((int)p.Role, 2), rh, lh, true, true, t); heroRodL = heroRodR = Vector3.right; mU = unit * MsHeroU; msGloss = 0.7f; m3Bias = 0f;
            if (!m.Bare(XwT))
            {
                float lit = m.Lit(XwT); Rgba hot = m.Heat(XwT) > 0.02f && m.Mount == null ? new Rgba(1f, 0.5f, 0.16f, 0.6f * m.Heat(XwT)) : default(Rgba); XwPart(m.Gun, rh, way, up, hot);
                if (m.Gun == "Scattergun") XwPart("ScattergunPump", rh + way * (13.5f * SdK), way, up); if (m.Gun == "FlakCannon") { XwPart("FlakBand", rh + way * (9.4f * SdK), way, up); XwPart("FlakBand", rh + way * (16.4f * SdK), way, up); } if (m.Gun == "BurstSmg") XwPart("SmgBarrels", rh, way, up);
                if (m.Gun == "DefibCannon") for (int i = 0; i < 3; i++) XwPart("DefibCoil", rh + way * ((8f + 5f * i) * SdK), way, up, DefibCyan.Mix(Rgba.White, 0.5f * Mathf.Clamp01(lit * 3f - i - 0.5f)).WithAlpha(0.3f + 0.7f * Mathf.Clamp01(lit * 3f - i)));
                if (m.Gun == "Railspike" && m.Slide(XwT) > -50f) XwPart("RailspikeSpike", rh + way * ((16f + m.Slide(XwT)) * SdK), way, up, lit > 0f ? new Rgba(0.6f, 0.8f, 1f, 0.8f * lit) : default(Rgba));
            }
            if (m.Mount != null) XwMountDraw(m, v);
            msCast = false; MsEnd(MsHeroKey(p.Id, 0), p.Aim, Time.frameCount); PvModelEnd(); return true;
        }

        void XwTube(Vector3 a, Vector3 b, float ra, float rb, Rgba col, int sides = 12, bool lit = true) { Vector3 ax = (b - a).normalized, u = Vector3.Cross(ax, Mathf.Abs(ax.z) < 0.9f ? Vector3.forward : Vector3.right).normalized; MsTube(a, b, ax, u, Vector3.Cross(ax, u), ra, rb, sides, col, lit); }
        /// What stands on its right shoulder, as a real little machine.
        void XwMountDraw(CallMock m, float[] v)
        {
            float t = XwT; Vector3 pad = XwPad(v, m, t) - m.MountOff(t), c = XwPad(v, m, t), w = m.MountWay(t).normalized, s = Vector3.Cross(Vector3.forward, w).normalized, u = Vector3.Cross(w, s).normalized; if (s.sqrMagnitude < 0.5f) { s = Vector3.up; u = Vector3.Cross(w, s).normalized; } float heat = m.Heat(t), spin = m.Spin(t); Rgba st = XwSteel, hi = XwSteelHi, dk = XwDark;
            MsBox(pad - new Vector3(0.5f, 0f, 5.2f), Vector3.right, Vector3.up, Vector3.forward, new Vector3(4.6f, 3.6f, 1.2f), 0.6f, dk); MsBlob(pad - new Vector3(0f, 0f, 3.4f), Vector3.right, Vector3.up, Vector3.forward, 2.8f, 2.8f, 2.2f, hi);
            if ((c - pad).magnitude > 2f) { Vector3 mid = (pad + c) * 0.5f + new Vector3(-6f, 3f, 5f); XwTube(pad, mid, 1.7f, 1.4f, st); MsBlob(mid, Vector3.right, Vector3.up, Vector3.forward, 2.3f, 2.3f, 2.3f, XwAmber); XwTube(mid, c, 1.4f, 1.3f, st); }
            switch (m.Mount)
            {
                case "flak":
                    MsBox(c, w, s, u, new Vector3(4.2f, 3.4f, 2.8f), 0.7f, st); MsBlob(c - w * 2f + s * 4.6f, w, s, u, 2.6f, 2.2f, 2.6f, XwAmber); MsBlob(c - w * 2f - s * 4.6f, w, s, u, 2.6f, 2.2f, 2.6f, XwAmber);
                    for (int k = -1; k <= 1; k += 2) { Vector3 o = c + s * (1.7f * k) + u * 0.6f - w * heat * 2.2f; XwTube(o + w * 3f, o + w * 15f, 1.15f, 1.05f, dk); XwTube(o + w * 13f, o + w * 16f, 1.8f, 1.8f, hi); XwTube(o + w * 6f, o + w * 7.4f, 1.6f, 1.6f, XwAmber); } break;
                case "mitt":
                    MsBlob(c, w, s, u, 3.8f, 3.8f, 3.8f, st); XwTube(c + w * 2f, c + w * 5.5f, 3f, 4.6f, dk);
                    for (int k = 0; k < 4; k++) { float a = k * MathX.Tau / 4f + 0.78f + spin; Vector3 d = s * Mathf.Cos(a) + u * Mathf.Sin(a), j = c + w * 7f + d * (5.4f + 1.5f * heat); XwTube(c + w * 4f + d * 3.6f, j, 1.1f, 0.9f, hi); XwTube(j, j + w * 5f - d * 1.6f, 0.9f, 0.35f, XwRed.Mix(XwBlue, heat)); } MsBlob(c + w * 5.8f, w, s, u, 2.2f, 2.2f, 2.2f, XwBlue.Mix(XwW, heat), false); break;
                case "tether":
                    MsBlob(c, w, s, u, 4f, 3.6f, 3.6f, st); XwTube(c - s * 4.6f, c + s * 4.6f, 3.1f, 3.1f, dk); XwTube(c - s * 2.6f, c + s * 2.6f, 3.7f, 3.7f, XwGreen.Mix(st, 0.35f)); XwTube(c + w * 2f, c + w * 8f, 2f, 1.3f, hi); MsBlob(c + w * 9f, w, s, u, 1.9f, 1.9f, 1.9f, XwGreen.Mix(XwW, 0.4f), false); break;
                case "dock": MsBox(c, w, s, u, new Vector3(4.4f, 3.4f, 1.3f), 0.5f, st); XwTube(c - s * 3.9f, c + s * 3.9f, 1f, 1f, XwGreen, 10, false); break;
                case "mini":
                {
                    const float q = 1.5f; Vector3 b = c + new Vector3(0f, 0f, 6.5f); Rgba hot = new Rgba(0.34f, 0.36f, 0.41f).Mix(new Rgba(1f, 0.33f, 0.1f), Mathf.Clamp01(heat * 1.5f)).Mix(new Rgba(1f, 0.86f, 0.55f), Mathf.Clamp01(heat * 2f - 1f)); XwTube(c, b, 2f, 1.7f, hi); MsBox(b - w * 1.5f, w, s, u, new Vector3(4.6f, 3.3f, 3.1f) * q, 0.7f, st); MsBox(b - w * 2f + s * 7.2f, w, s, u, new Vector3(3f, 1.9f, 2.6f) * q, 0.5f, new Rgba(0.42f, 0.45f, 0.3f));
                    if (m.Slide(t) > -50f) { float o = m.Slide(t); for (int k = 0; k < 6; k++) { float a = k * MathX.Tau / 6f + spin; Vector3 d = s * Mathf.Cos(a) * 2.9f + u * Mathf.Sin(a) * 2.9f; XwTube(b + d + w * (3f + o), b + d + w * (19f + o), 1.1f, 1f, hot, 8, heat < 0.5f); } XwTube(b + w * (9f + o), b + w * (10.6f + o), 4.3f, 4.3f, hi); XwTube(b + w * (16f + o), b + w * (17.6f + o), 4.3f, 4.3f, hi); } break;
                }
            }
        }

        // ---- effects: everything in px from where the move began
        public static Vector3 Xw(Vector3 p) => new Vector3(XwHome.X + p.x, XwHome.Y + p.y, Mathf.Max(0.6f, p.z));
        static V2 Xw2(Vector3 w) => new V2(w.x, w.y);
        public void XwIn(Vector3 p) { Vector3 w = Xw(p); EfBegin(Xw2(w), w.z); }
        public void XwLight(Vector3 p, float r, Rgba c, float a, bool glow) { if (!glow || a <= 0.01f) return; Vector3 w = Xw(p); EfBegin(Xw2(w), w.z); EfPuff(Xw2(w), w.z, r, c.WithAlpha(Mathf.Clamp01(a))); EfEnd(); }
        public void XwPuff(Vector3 p, float r, Rgba c) { Vector3 w = Xw(p); EfBegin(Xw2(w), w.z); EfPuff(Xw2(w), w.z, r, c); EfEnd(); }
        public void XwBar(Vector3 a, Vector3 b, float wa, float wb, Rgba ca, Rgba cb) { EfStick(Xw(a), Xw(b), wa, wb, ca, cb); }
        public void XwBeam(Vector3 a, Vector3 b, float w, Rgba c, float al, bool glow) { if (al <= 0.01f) return; if (glow) RailGlow(Xw(a), Xw(b), w * 3f, c.WithAlpha(0.45f * al)); else { XwBar(a, b, w * 1.7f, w * 1.7f, c.WithAlpha(0.6f * al), c.WithAlpha(0.6f * al)); XwBar(a, b, w * 0.7f, w * 0.7f, XwW.WithAlpha(al), XwW.WithAlpha(al)); } }
        /// Lightning from a to b, another shape every 1/24 s.
        public void XwZap(Vector3 a, Vector3 b, float w, Rgba c, float al, int seed, bool glow, float jag = -1f) { if (al <= 0.02f) return; float len = (b - a).magnitude; if (jag < 0f) jag = Mathf.Clamp(len * 0.11f, 3f, 18f); int s = seed * 131 + Mathf.FloorToInt(XwReal * 24f) * 977; if (glow) { RailGlow(Xw(a), Xw(b), w * 5f, c.WithAlpha(0.35f * al)); return; } EfBolt(Xw(a), Xw(b), w, jag, c.WithAlpha(0.55f * al), XwW.Mix(c, 0.15f).WithAlpha(al), s, Mathf.Clamp((int)(len / 16f), 3, 12)); if (len > 60f) EfBolt(Xw(a), Xw(b), w * 0.45f, jag * 1.7f, c.WithAlpha(0.3f * al), c.WithAlpha(0.8f * al), s + 51, Mathf.Clamp((int)(len / 14f), 3, 12)); }
        /// Something flying along `at` from t0 to t1: what it leaves behind, as smoke that hangs and as a streak.
        public void XwTrail(Func<float, Vector3> at, float t, float t0, float t1, float life, float size, Rgba col, float al = 0.34f) { float d = 1f / 70f; for (int k = Mathf.CeilToInt(Mathf.Max(t0, t - life) / d); k * d <= Mathf.Min(t, t1); k++) { float a = (t - k * d) / life; if (a < 0f || a >= 1f) continue; Vector3 q = at(k * d); XwPuff(q + new Vector3(1.6f * EfNoise(k * 3), 1.6f * EfNoise(k * 5), 8f * a), size * (0.5f + 1.1f * a), col.WithAlpha(al * (1f - a))); } }
        public void XwStreak(Func<float, Vector3> at, float t, float t0, float t1, float back, float w, Rgba col, bool glow, int n = 9) { float e = Mathf.Min(t, t1); if (t < t0 || t - back > t1) return; Vector3 was = at(e); for (int i = 1; i <= n; i++) { float s = e - (back - (t - e)) * i / n; if (s < t0 || back <= t - e) break; Vector3 q = at(s); float k0 = 1f - (i - 1f) / n, k1 = 1f - (float)i / n; if (glow) RailGlow(Xw(was), Xw(q), w * 2.2f * k0, col.WithAlpha(0.35f * k0)); else { XwBar(was, q, w * k0, w * k1, col.WithAlpha(0.85f * k0), col.WithAlpha(0.85f * k1)); XwBar(was, q, w * 0.45f * k0, w * 0.45f * k1, XwW.WithAlpha(k0 * k0), XwW.WithAlpha(k1 * k1)); } was = q; } }
        /// Sparks thrown from a point, `age` after.
        public void XwSparks(Vector3 at, float dir, float wide, int n, float speed, float age, float life, Rgba col, int seed, float up = 90f) { if (age < 0f || age > life) return; float u = age / life; XwIn(at); for (int i = 0; i < n; i++) { float sp = speed * (0.35f + 0.65f * RoH(seed + i * 3)), g = dir + wide * EfNoise(seed + i * 7), vz = up * (0.3f + 0.9f * RoH(seed + i * 5)), z = at.z + vz * age - 260f * age * age; if (z < 1f) continue; V2 d = V2.FromAngle(g); float l = sp * age * (1f - 0.45f * u), b = sp * 0.03f; Vector3 p = at + new Vector3(d.X * l, d.Y * l, 0f); p.z = z; EfBar(Xw(p), Xw(p - new Vector3(d.X * b, d.Y * b, (vz - 520f * age) * 0.03f)), 2.5f * (1f - u), 0.3f, XwW.Mix(col, u).WithAlpha(1f), col.WithAlpha(0f)); } EfEnd(); }
        /// The gun goes off: light (no flash drawn), a front of air, sparks and smoke.
        void XwBlast(Vector3 at, Vector3 way, float K, Rgba col, float a, int seed, bool glow)
        {
            if (a < 0f || a > 0.9f) return; float k = Mathf.Sqrt(K), dir = Mathf.Atan2(way.y, way.x), ce = new Vector2(way.x, way.y).magnitude; Vector3 w = Xw(at); V2 c = Xw2(w); EfBegin(c, Mathf.Max(6f, w.z));
            if (glow) { float u = a / 0.14f; if (u < 1f) EfPuff(c, w.z, 58f * k * (1f - 0.3f * u), col.WithAlpha(0.6f * (1f - u))); EfEnd(); return; }
            float q = a / 0.2f; if (q < 1f && ce > 0.6f) EfWave(c - V2.FromAngle(dir) * 18f, 22f + 70f * k * KnUp(q), 24f * k * (1f - q), XwW.Mix(col, 0.4f).WithAlpha(0.55f * (1f - q)), 22, dir - 0.44f, 0.88f, 0.2f);
            for (int i = 0; i < 9; i++) { float v = Mathf.Clamp01((a - 0.02f) / (0.5f + 0.3f * RoH(seed + i * 5))), g = dir + 0.3f * EfNoise(seed + i * 3), far = (12f + 56f * k * RoH(seed + i * 7)) * KnUp(v); if (v > 0f && v < 1f) EfPuff(c + V2.FromAngle(g) * (far * ce), Mathf.Max(3f, w.z + far * way.z + 16f * v), 5f + 11f * k * v, XwSmokeC.Mix(col, 0.25f * (1f - v)).WithAlpha(0.3f * (1f - v))); }
            EfEnd(); XwSparks(at, dir, 0.4f, 12, 420f * k, a, 0.3f, col, seed, 60f);
        }
        /// A burst of light (a charge, a heal) instead of fire.
        public void XwPop(Vector3 at, float r, float a, Rgba col, int seed, bool glow)
        {
            float life = 0.45f, u = a / life; if (a < 0f || u >= 1f) return; float fade = (1f - u) * (1f - u), grow = KnUp(u); Vector3 w = Xw(at); V2 c = Xw2(w); EfBegin(c, Mathf.Max(5f, w.z));
            if (glow) { EfPuff(c, w.z, r * (0.45f + 0.5f * grow), col.WithAlpha(0.6f * fade)); EfWave(c, r * grow, 22f * fade + 3f, col.WithAlpha(0.35f * fade)); EfEnd(); return; }
            EfWave(c, r * grow, 20f * fade + 3f, col.WithAlpha(0.85f * fade)); EfWave(c, r * 0.95f * grow, 9f * fade + 2f, XwW.WithAlpha(0.9f * fade)); if (a < 0.1f) EfPuff(c, w.z, r * 0.42f * (1f - a / 0.13f), XwW.WithAlpha(1f - a / 0.11f));
            for (int i = 0; i < 18; i++) { float g = i * 2.39996f + seed, e = 0.1f + 0.9f * RoH(seed + i * 13), far = r * (0.2f + 0.85f * grow) * (0.75f + 0.3f * EfNoise(seed + i * 7)); Vector3 d = new Vector3(Mathf.Cos(g) * Mathf.Cos(e), Mathf.Sin(g) * Mathf.Cos(e), 0.75f * Mathf.Sin(e)), p = w + d * far; if (p.z > 1f) EfBar(p, w + d * Mathf.Max(0f, far - r * 0.3f * fade), 2.8f * fade + 0.4f, 0.3f, XwW.WithAlpha(fade), col.WithAlpha(0f)); }
            EfEnd();
        }
        /// A round iron ball, lit, glowing by `hot`, turned `roll` (so you see it roll).
        public void XwBall(Vector3 p, float r, float roll, float hot, bool glow)
        {
            Vector3 w = Xw(p); V2 c = Xw2(w); EfBegin(c, w.z); if (glow) { if (hot > 0.02f) EfPuff(c, w.z, r * 2f, XwFire.WithAlpha(0.5f * hot)); EfEnd(); return; }
            EfBall(c, w.z, r, new Rgba(0.24f, 0.26f, 0.31f).Mix(XwFire, 0.55f * hot), 20);
            for (int i = 0; i < 3; i++) { float a = roll + i * MathX.Tau / 3f; if (Mathf.Sin(a) < -0.1f) continue; Vector3 q = w + new Vector3(Mathf.Cos(a) * r * 0.72f, 0f, Mathf.Sin(a) * r * 0.72f); EfBall(new V2(q.x, q.y + r * 0.35f), q.z, r * 0.2f, new Rgba(0.5f, 0.54f, 0.62f).Mix(XwAmber, hot), 8); } EfEnd();
        }
        /// A slug: a fat steel bullet, its tail hot.
        public void XwSlug(Vector3 p, Vector3 d, float k, Rgba hot, bool glow) { if (glow) { XwLight(p, 20f * k, hot, 0.65f, true); return; } XwBar(p - d * (9f * k), p + d * (4f * k), 8.4f * k, 8.4f * k, XwSteel, XwSteelHi); XwBar(p + d * (4f * k), p + d * (11f * k), 8.2f * k, 1.6f * k, XwSteelHi, XwW); XwBar(p - d * (6f * k), p - d * (3f * k), 9.4f * k, 9.4f * k, hot, hot); XwBar(p - d * (9f * k), p - d * (34f * k), 6f * k, 0.3f, hot, hot.WithAlpha(0f)); }
        public void XwRocket(Vector3 p, Vector3 d, float k, Rgba band, bool glow)
        {
            if (glow) { XwLight(p - d * (9f * k), 15f * k, XwFire, 0.75f, true); return; } Vector3 s = Vector3.Cross(d, Vector3.forward).normalized, u = Vector3.Cross(s, d); float f = 0.8f + 0.2f * Mathf.Sin(XwReal * 90f + p.y);
            for (int i = 0; i < 4; i++) { Vector3 o = i == 0 ? s : i == 1 ? -s : i == 2 ? u : -u; XwBar(p - d * (3f * k), p - d * (8f * k) + o * (4.6f * k), 2.2f * k, 1.6f * k, XwSteel, XwSteel); }
            XwBar(p - d * (8f * k), p + d * (5f * k), 5f * k, 5f * k, new Rgba(0.78f, 0.8f, 0.82f), XwW); XwBar(p + d * (1.5f * k), p + d * (4f * k), 5.6f * k, 5.6f * k, band, band); XwBar(p + d * (5f * k), p + d * (11f * k), 4.9f * k, 0.6f, band, band); XwBar(p - d * (8f * k), p - d * (8f + 17f * f) * k, 4.4f * k, 0.3f, XwAmber, XwFire.WithAlpha(0f)); XwBar(p - d * (8f * k), p - d * (8f + 9f * f) * k, 2.4f * k, 0.3f, XwW, XwAmber.WithAlpha(0f));
        }
        /// A solid box on its own axes, lit, in px.
        public void XwBox(Vector3 c, Vector3 x, Vector3 y, Vector3 h, Rgba col, float shine = 0.35f, float a = 1f)
        {
            x = x.normalized; Vector3 z = Vector3.Cross(x, y).normalized; if (z.z < 0f) z = -z; y = Vector3.Cross(z, x).normalized; Vector3 w = new Vector3(XwHome.X, XwHome.Y, 0f) + c; EfBegin(Xw2(w), Mathf.Max(1f, w.z)); EfSolidAt(Xw2(w)); Vector3[] ax = { x, y, z }; float[] hs = { h.x, h.y, h.z };
            for (int i = 0; i < 3; i++) for (int s = -1; s <= 1; s += 2) { Vector3 n = ax[i] * s, f = w + n * hs[i], p = ax[(i + 1) % 3] * hs[(i + 1) % 3], q = ax[(i + 2) % 3] * hs[(i + 2) % 3]; if (Vector3.Dot(n, f - pvCam) >= 0f) continue; Rgba k = EfShade(col, n.z > 0.5f ? 1.15f : n.y > 0.3f ? 0.72f : 0.88f).WithAlpha(a); EfFacet(f - p - q, f + p - q, f + p + q, w, k, shine); EfFacet(f - p - q, f + p + q, f - p + q, w, k, shine); }
            EfSolidDone(); EfEnd();
        }
        /// A part of the Soldier's guns on its own: `at` px, pointing `way`, turned `roll` about itself.
        public void XwLoose(string part, Vector3 at, Vector3 way, float roll = 0f, float px = 1f, float alpha = 1f, Rgba hot = default(Rgba)) { float flat = Mathf.Max(0.02f, new Vector2(way.x, way.y).magnitude); Vector3 w = Xw(at); wpHot = hot; wpTint = Rgba.White; WpLoose(part, Xw2(w), Mathf.Atan2(way.y, way.x), w.z, alpha, px * M3Scale, roll, way.z / flat); }
        // on the floor (under everyone)
        public void XwDisc(Vector3 p, float r, Rgba c) => Circle(Xw2(Xw(p)), r, c, 32);
        public void XwRing(Vector3 p, float r, float w, Rgba c) => Arc(Xw2(Xw(p)), r, w, c, 44);
        public void XwMark(Vector3 a, Vector3 b, float w, Rgba c) => Line(Xw2(Xw(a)), Xw2(Xw(b)), w, c);
        public void XwGlowFloor(Vector3 p, float r, Rgba c) => FanGradient(Xw2(Xw(p)), r, c, c.WithAlpha(0f), 32);
        public void XwHexTile(Vector3 p, float r, Rgba fill, Rgba edge) { V2 c = Xw2(Xw(p)); FanGradient(c, r, fill.WithAlpha(fill.A * 0.45f), fill, 6); for (int i = 0; i < 6; i++) Line(c + V2.FromAngle(i * MathX.Tau / 6f) * r, c + V2.FromAngle((i + 1) * MathX.Tau / 6f) * r, 1.5f, edge); }
        public void XwHealed(int k, bool glow) { foreach (var h in XwNow.Allies[k].Heals) { float a = XwReal - XwNow.Real(h.x); if (!glow && XwT >= h.x && a < 0.9f) { Vector3 w = Xw(XwNow.Allies[k].At(XwT)); RoHealed(Xw2(w), a, k * 31 + (int)(h.x * 50f)); } if (XwT >= h.x) XwLight(XwNow.Allies[k].At(XwT) + new Vector3(0f, 0f, 24f), 34f, XwGreen, 0.5f * (1f - a / 0.5f), glow); } }

        void XwFloor()
        {
            if (XwNow == null || !XwAct) return; XwNow.Floor(this, XwT);
            foreach (var b in XwNow.Booms) { float a = XwReal - XwNow.Real(b.T); if (XwT < b.T || a > 2.4f) continue; float cool = 1f - RoL(a, 1.4f, 2.4f), hot = 1f - RoL(a, 0.1f, 0.9f); Circle(Xw2(Xw(b.At)), b.R * 0.5f * RoOut(a, 0f, 0.1f), XwInk.WithAlpha(0.4f * cool), 30); if (hot > 0f) FanGradient(Xw2(Xw(b.At)), b.R * 0.8f, b.Col.WithAlpha(0.4f * hot), b.Col.WithAlpha(0f), 30); for (int i = 0; i < 9; i++) { float g = i * 0.7f + 0.4f * EfNoise((int)(b.T * 99f) + i); V2 c = Xw2(Xw(b.At)), d = V2.FromAngle(g); Line(c + d * (b.R * 0.15f), c + d * (b.R * (0.5f + 0.25f * RoH(i + (int)(b.T * 50f)))), 2.6f, XwInk.WithAlpha(0.6f * cool)); if (hot > 0.3f) Line(c + d * (b.R * 0.15f), c + d * (b.R * 0.5f), 1.1f, b.Col.WithAlpha(hot)); } }
        }
        void XwFx(bool glow)
        {
            if (XwNow == null || !XwAct) return; var m = XwNow; m.Fx(this, XwT, glow);
            for (int k = 0; k < m.Allies.Count; k++) XwHealed(k, glow);
            foreach (var s in m.Kicks) if (XwT >= s.T && !s.Quiet && XwReal - m.Real(s.T) < 0.9f) XwBlast(XwGun(s.T, m.Tip), XwWay(s.T), s.K, s.Col, XwReal - m.Real(s.T), (int)(s.T * 771f), glow);
            foreach (var s in m.Volleys) for (int i = -2; i <= 2; i++)
            {
                float a = XwT - s.T, n = CallMoves.EfR(i * 5 + (int)(s.T * 313f)); if (a < 0f) break; Vector3 g = XwGun(s.T, m.Tip), w = XwWay(s.T); w = new Vector3(w.x - w.y * (0.085f * i + 0.02f * n), w.y + w.x * (0.085f * i + 0.02f * n), 0f).normalized; float far = s.Far + 16f * n, tail = Mathf.Max(0f, 760f * a - 34f), head = Mathf.Min(far, 760f * a + 4f);
                if (tail < far) XwTracer(g + w * tail, g + w * head, 2.3f, s.Col, glow); else if (!glow) XwSparks(g + w * far, Mathf.Atan2(-w.y, -w.x), 1.2f, 4, 120f, a - (far + 34f) / 760f, 0.22f, s.Col, i * 7 + (int)(s.T * 99f), 90f);
            }
            foreach (var b in m.Booms) { float a = XwReal - m.Real(b.T); if (XwT < b.T) continue; if (b.Fire) { Vector3 w = Xw(b.At); FkBoom(new Effect { Pos = Xw2(w), T = a, Radius = b.R, Pos2 = new V2(0f, b.Hang > 0.9f ? 99f : 0f) }, glow); XwSparks(b.At + new Vector3(0f, 0f, 8f), 0f, 3.14f, 14, 260f, glow ? -1f : a, 0.5f, XwFire, (int)(b.T * 311f), 170f); } else XwPop(b.At + new Vector3(0f, 0f, 6f), b.R, a, b.Col, (int)(b.T * 311f), glow); }
            foreach (var h in m.Hits)
            {
                float a = XwReal - m.Real(h.T); if (h.Kind == 'n' || XwT < h.T || a > 1.4f) continue; Vector3 at = Xw(h.At); int seed = (int)(h.T * 977f + h.At.y); V2 c = Xw2(at); oaCol = h.Gold ? OaGold : ZbCyan; EfBegin(c, Mathf.Max(6f, at.z));
                switch (h.Kind) { case 'h': OaHit(at, h.Dir, h.Size, a, seed, glow); break; case 'b': OaStop(at, h.Dir, a, seed, glow); break; case 's': ZbSlam(c, h.Size, a, seed, glow); break; default: OaWave(c, h.Size, a, glow); break; } EfEnd();
            }
        }
    }
}
