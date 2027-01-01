using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using System.Text; using Arena; using UnityEngine;
// HEALMOCK=<id>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d; healmock.sh runs it, 3 players): a rework of one of the Healer Soldier's four abilities acted out by the real figure, allies and enemies in the
// real arena (Docs/HealerSoldierRework.md says what each is). The moves: ShotHealMend.cs, ShotHealRush.cs, ShotHealKit.cs, ShotHealDecoy.cs, ShotHealSimple.cs. A mockup: no rules are played, nothing is dealt or healed. healmock.sh
// (The cards' abilities, ShotCard*.cs, play on the same stage.) It compiles copies of a few of the game's files that ask this one first, so the game has nothing of it. The stage's people and blows are ShotMockKit.cs's LightMock.
static partial class Shot {
  static bool HealClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("HEALMOCK"); if (env == null) return false;
    var inv = System.Globalization.CultureInfo.InvariantCulture; Func<string, string, string> var_ = (k, no) => Environment.GetEnvironmentVariable(k) ?? no;
    var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1; NetPeer.PeerTimeout = 1e9;  // (drawing is slower than real time: the quiet allies would be dropped)
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    var g = host.Game; g.Bot = false; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    var hm = HealMocks.Of(q[0]); var m = hm.M; V2 home = new V2(640f, 450f);
    me.Kit = Kit.Soldier; me.Role = hm.Caster; foreach (var pl in g.Players.Values) { pl.Stats = new Stats(); pl.AegisT = 0f; foreach (var sl in pl.Slots) sl.Id = AbilityId.None; }
    me.Def = Defs.Get(hm.Caster); me.Weapon = Defs.WeaponOf(WeaponId.Revolver); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f;
    var allies = g.Players.Values.Where(p => p != me).OrderBy(p => p.Id).Take(2).ToList(); var roles = new[] { Role.Tank, Role.Dps };
    for (int i = 0; i < allies.Count; i++) { var a = allies[i]; a.Kit = Kit.Soldier; a.Role = roles[i]; a.Def = Defs.Get(a.Role); a.Weapon = Defs.Weapon(a.Role, Kit.Soldier, 0); a.MaxHp = a.Hp = 200f; a.Aim = 0f; }
    ArenaApp.HqWho.Clear(); ArenaApp.HqWho[me.Id] = 0; for (int i = 0; i < allies.Count; i++) ArenaApp.HqWho[allies[i].Id] = i + 1;
    var foes = new List<Enemy>(); Func<EnemyType, V2, Enemy> put = (type, at) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; return e; };
    foreach (var f in m.Foes) foes.Add(put(f.Type, home + LightMocks.XY(f.At(0f)))); var far = put(EnemyType.Brute, new V2(1500f, 80f));
    float zoom = float.Parse(var_("HQZOOM", m.Zoom.ToString(inv)), inv); int len = q.Length > 3 ? int.Parse(q[3]) : Mathf.RoundToInt(m.RealLen * 60f), from = q.Length > 2 ? int.Parse(q[2]) : 0, n = 0;
    var steps = new List<string>(); var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(1275f, 5f, 0f); set("aimLine", false);
    var rattle = typeof(ArenaApp).GetMethod("Rattle", f2); float was = -1f; ArenaApp.LkHome = home; ArenaApp.LkNow = m; ArenaApp.HqNow = hm;
    for (int i = -30; i < len; i++) {
      float real = Mathf.Max(0f, i / 60f), t = m.Script(real); ArenaApp.LkT = t; ArenaApp.LkReal = real;
      g.State = MatchState.Fighting; me.Hp = me.MaxHp; me.FireCd = 1f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Bullets.Clear(); g.Effects.Clear(); g.Zones.Clear(); ((System.Collections.IDictionary)typeof(ArenaApp).GetField("hurtBars", f2).GetValue(app)).Clear();
      foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
      HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(240f, 0f) }; me.Pos = me.Disp = home + LightMocks.XY(m.Base(t));
      foreach (var o in g.Players.Values) { o.InvulnT = 9f; o.ShieldHp = 0f; } foreach (var e in foes) e.Pos = e.Disp = new V2(1500f, 820f);  // (out of its way while the game plays its frame)
      if (i > 0) { foreach (var v in m.Hits) if (m.Real(v.T) > was && m.Real(v.T) <= real && v.Shake > 0f) rattle.Invoke(app, new object[] { v.Shake, 0.22f }); was = real; }
      Step(host); g.Bullets.Clear(); g.Effects.Clear(); g.Orbs.Clear(); me.InvulnT = 0f; me.Flash = 0f; me.Pos = me.Disp = home + LightMocks.XY(m.Base(t)); me.Aim = hm.Aim(t); far.Pos = far.Disp = new V2(1500f, 80f); far.FireT = 99f;
      ArenaApp.LkBarsOf.Clear();
      for (int k = 0; k < allies.Count; k++) {
        var a = allies[k]; a.InvulnT = 0f; a.Flash = 0f; a.DashT = 0f; a.FireCd = 9f; a.Firing = false; a.Hp = a.MaxHp; if (k >= m.Allies.Count) { a.Pos = a.Disp = new V2(150f, 820f); continue; }
        var w = m.Allies[k]; a.Pos = a.Disp = home + LightMocks.XY(w.At(t)); a.Aim = hm.MateAim(k, t); a.AimAt = a.Pos + V2.FromAngle(a.Aim) * 200f; if (w.Hp >= 0f) ArenaApp.LkBarsOf.Add(new KeyValuePair<V2, float>(a.Pos, w.Health(t)));
      }
      for (int k = 0; k < foes.Count; k++) {
        var e = foes[k]; var f = m.Foes[k]; var at = f.At(t); e.Pos = e.Disp = home + LightMocks.XY(at); e.Hp = e.MaxHp; e.FireT = 99f; e.FrozenT = e.FrostChillT = e.IceT = e.SlowT = 0f; e.StunT = f.Stunned(t) ? 0.2f : 0f; e.Flash = 0f; e.Ang = e.Facing = hm.FoeAim(k, t);
        ArenaApp.LkLifts[e.Id] = at.z; e.AirFrom = 0f; e.AirMax = 0.6f; e.AirT = at.z > 3f ? 0.3f : 0f; foreach (float b in f.Struck) if (t >= b && real - m.Real(b) < 0.09f) e.Flash = 0.1f;
      }
      if (hm.Each != null) hm.Each(g, t);
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      typeof(ArenaApp).GetMethod("ClearAirTrails", f2).Invoke(app, null);  // (they move by a script here: the streaks would lie on the floor)
      var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); set("camZoom", zoom); set("camFocus", home + m.Look + LightMocks.XY(m.Eye(t)) - new V2(lean.X, -lean.Y)); set("trauma", 0f);
      if (i >= from && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(var_("HQLABEL", "0") == "1" ? t.ToString("0.00", inv) : m.Say(t)); }
      else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    /// One option: the stage (ShotMockKit.cs's LightMock: px from where it began, x ahead, y to its right, z up) and what the figures do (KatanaMoves.cs's clip language, in the figure's units).
    public sealed class HealMock
    {
        public readonly LightMock M = new LightMock();
        internal ArenaApp.KtClip Me; internal readonly ArenaApp.KtClip[] Mates = new ArenaApp.KtClip[2];
        public Role Caster = Role.Healer; public Func<float, float> Aim = t => 0f; public Func<int, float, float> MateAim = (k, t) => 0f, FoeAim = (k, t) => MathX.Pi;
        public Func<float, bool> Gun = t => false, Gone = t => false; public Func<int, float, bool> MateGun = (k, t) => true;  // (Gone: it isn't drawn)
        public Rgba Hue = ArenaApp.HqRed, Hue2 = ArenaApp.HqHot; public Func<int, float, float> Red = (k, t) => 0f;  // how much adrenaline is in them: 0 it, 1 and 2 its allies
        internal Action<ArenaApp, float[], Vector3, Vector3> Held = (a, v, r, l) => { };  // what's in its hands, in the figure's units
        public Action<ArenaApp> Solids = a => { };
        public struct Shot_ { public int Who, Foe; public float T; } public readonly List<Shot_> Fires = new List<Shot_>();  // allies' (1, 2) and its own (0) shots at an enemy
        public bool OwnShots;  // the clip draws its own shots: the stage only gives the kick
        public void Fire(int who, int foe, float from, float to, float every) { for (float t = from; t <= to; t += every) Fires.Add(new Shot_ { Who = who, Foe = foe, T = t }); } public Action<Game, float> Each;
    }

    public static partial class HealMocks
    {
        // At rest: both hands loose; an ally at the ready, and one lying down
        internal const string H0 = "9 12 21", L0 = "11 -10 23", R0 = "-7 7 0", F0 = "7 -7 0", B0 = "-14 -14";
        internal const string Ready = "h 0 9 9 24|b 0 -4 -2|g 0 1|l 0 20 -4 26|n 0 6|c 0 3|w 0 14|R 0 -8 8 0|L 0 8 -7 0";
        internal const string Lying = "h {0} 2 23 27|l {0} -3 -23 25|p {0} -88|u {0} -13.5|n {0} -4|c {0} 0|w {0} 0|g {0} 0|b {0} 40 0|R {0} 1 7 0|L {0} -1 -6 1";

        internal static Vector3 V(float x, float y, float z = 0f) => new Vector3(x, y, z);
        internal static float S(float t, float a, float b) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }
        internal static float L(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
        internal static float Out(float t, float a, float b) { float u = 1f - L(t, a, b); return 1f - u * u * u; }
        internal static float In(float t, float a, float b) { float u = L(t, a, b); return u * u * u; }
        internal static bool On(float t, float a, float b) => t >= a && t < b;
        internal static float Rnd(int i) => 0.5f + 0.5f * ArenaApp.HqNoise(i);
        internal static ArenaApp.KtClip C(string s) => new ArenaApp.KtClip(s);
        /// A beat: the picture holds for `stop` and shakes; nothing is drawn by it.
        internal static void Beat(HealMock h, float t, float stop, float shake) => h.M.Hits.Add(new LightMock.Hit { T = t, Stop = stop, Shake = shake, At = V(5000f, 5000f) });
        internal static void Hit(HealMock h, float t, Vector3 at, float size = 1f, float dir = 0f, float stop = 0f, float shake = 2f) => h.M.Hits.Add(new LightMock.Hit { T = t, At = at, Size = size, Dir = dir, Stop = stop, Shake = shake });
        internal static LightMock.Foe Foe(HealMock h, float x, float y, string way = null) { var f = new LightMock.Foe { Stand = V(x, y), Way = way == null ? null : C("h " + way) }; h.M.Foes.Add(f); return f; }
        internal static LightMock.Ally Mate(HealMock h, float x, float y, float hp, string clip = null) { var a = new LightMock.Ally { Stand = V(x, y), Hp = hp }; h.Mates[h.M.Allies.Count] = C(clip ?? Ready); h.M.Allies.Add(a); return a; }
        internal static void Heal(LightMock.Ally a, float t, float amount) => a.Heals.Add(new LightMock.Heal { T = t, Amount = amount });
        internal static void Shoot(HealMock h, float t, Vector3 a, Vector3 b, float speed = 330f) => h.M.Shots.Add(new LightMock.Shot_ { From = t, To = t + (b - a).magnitude / speed, A = a, B = b });
        /// Feet (and pumping arms) running from t0 to t1, a stride every `beat` s.
        internal static string Run(float t0, float t1, float beat = 0.26f, bool arms = true)
        {
            var inv = System.Globalization.CultureInfo.InvariantCulture; var s = new[] { new StringBuilder("|R "), new StringBuilder("|L "), new StringBuilder("|h "), new StringBuilder("|l ") }; int n = 0;
            for (float t = t0; t <= t1 + 0.001f; t += beat / 4f, n++) for (int k = 0; k < 2; k++)
            {
                int f = (n + 2 * k) & 3; string x = f == 0 ? "13 {0} 0" : f == 1 ? "-1 {0} 0" : f == 2 ? "-15 {0} 5" : "1 {0} 11"; if (n > 0) { s[k].Append(','); if (arms) s[2 + k].Append(','); }
                s[k].Append(t.ToString("0.000", inv)).Append(' ').Append(string.Format(x, k == 0 ? 4 : -4));
                if (arms) s[2 + k].Append(t.ToString("0.000", inv)).Append(' ').Append(f == 0 ? "-5 " : f == 2 ? "15 " : "5 ").Append(k == 0 ? "12 " : "-12 ").Append(f == 2 ? "31" : f == 0 ? "20" : "23");
            }
            return s[0].ToString() + s[1] + (arms ? s[2].ToString() + s[3] : "");
        }

        public static HealMock Of(string id) { var h = Card(id) ?? Boost(id) ?? Flock(id) ?? Mend(id) ?? Rush(id) ?? Kit_(id) ?? Decoy(id); if (h == null) throw new Exception("no such move: " + id); h.M.Done(); var fx = h.M.Fx; h.M.Fx = (app, glow) => { fx(app, glow); app.HqFires(glow); }; return h; }
    }

    public partial class ArenaApp
    {
        public static HealMock HqNow; public static readonly Dictionary<int, int> HqWho = new Dictionary<int, int>(); readonly KtBody[] hqBody = { new KtBody(), new KtBody(), new KtBody() }; static int hqPose;
        public static readonly Rgba HqGreen = new Rgba(0.35f, 1f, 0.55f), HqMint = new Rgba(0.8f, 1f, 0.88f), HqRed = new Rgba(1f, 0.16f, 0.2f), HqHot = new Rgba(1f, 0.55f, 0.42f), HqWhite = new Rgba(0.95f, 0.96f, 0.95f), HqCross = new Rgba(0.86f, 0.13f, 0.15f), HqSteel = new Rgba(0.6f, 0.66f, 0.7f), HqIron = new Rgba(0.2f, 0.22f, 0.25f),
            HqVolt = new Rgba(0.45f, 0.95f, 1f), HqYellow = new Rgba(1f, 0.82f, 0.2f), HqDust = new Rgba(0.6f, 0.6f, 0.62f), HqGold = new Rgba(1f, 0.62f, 0.1f), HqPale = new Rgba(1f, 0.9f, 0.5f), HqCloth = new Rgba(0.96f, 0.94f, 0.87f);
        public static float HqNoise(int i) => EfNoise(i);
        static bool HqIs(Player p) => HqNow != null && p != null && HqWho.ContainsKey(p.Id);
        static Vector3 HqP(float x, float y, float z = 0f) => LkAt(new Vector3(x, y, z));
        static V2 Hq2(Vector3 w) => new V2(w.x, w.y);

        static void HqFill(KtClip c, float t, int who, float[] v)
        {
            for (int k = 0; k < KtN; k++) v[k] = c.At(k, t, 0f); float calm = Mathf.Sin(LkReal * 2.4f + who); v[KtHand + 2] += 0.35f * calm; v[KtLeft + 2] += 0.35f * calm; v[KtCrouch] += 0.35f * calm;
            foreach (var f in HqNow.Fires) if (f.Who == who && t >= f.T && t < f.T + 0.16f) { float k = Mathf.Exp(-(t - f.T) * 26f); v[KtHand] -= 4.5f * k; v[KtBlade + 1] += 13f * k; v[KtLean] -= 4f * k; }
        }
        KtBody HqK(Player p)
        {
            int who = HqWho[p.Id]; var k = hqBody[who]; k.Weapon = p.Weapon.Id; HqFill(who == 0 ? HqNow.Me : (HqNow.Mates[who - 1] ?? HqNow.Me), LkT, who, k.Now);
            k.Stepped = true; k.Walks = false; k.Legs = 9f; k.At = KtClock - 1f; k.LegsOn = 1f; k.Clock = KtClock; k.Path.Clear(); return k;
        }
        /// A hand of it at `t` (s 1 the right, -1 the left), in px from where it all began.
        public static Vector3 HqHand(int s, float t, float ahead = 3f) => HqOut(0, HqNow.Me, HqNow.Aim(t), HqNow.M.Base(t), t, s, ahead);
        public static Vector3 HqMateHand(int k, int s, float t, float ahead = 3f) => HqOut(k + 1, HqNow.Mates[k], HqNow.MateAim(k, t), HqNow.M.Allies[k].At(t), t, s, ahead);
        static readonly Vector3[] hqSh = new Vector3[6]; static readonly float[] hqSize = { MsHeroU, MsHeroU, MsHeroU };
        static Vector3 HqOut(int who, KtClip c, float aim, Vector3 at, float t, int s, float ahead)
        {
            var v = new float[KtN]; for (int k = 0; k < KtN; k++) v[k] = c.At(k, t, 0f); Vector3 f = KtV(v, s > 0 ? KtHand : KtLeft), sh = hqSh[who * 2 + (s > 0 ? 0 : 1)]; if (sh.sqrMagnitude > 1f) f = sh + Vector3.ClampMagnitude(f - sh, 27f); f += new Vector3(ahead, 0f, 1f); Vector3 d = KtTurn(v, f - new Vector3(0f, 0f, KtHips)); d = new Vector3(d.x, d.y, d.z + KtHips + v[KtUp]) * hqSize[who];
            float cs = Mathf.Cos(aim), sn = Mathf.Sin(aim); return at + new Vector3(d.x * cs - d.y * sn, d.x * sn + d.y * cs, d.z);
        }

        void HqPart(string part, Vector3 at, Vector3 x, Vector3 z) { var g = WpFind(part, Kit.Soldier); if (g == null) return; BmPlace(at, x, z); bmScale = SdK; bmTint = Rgba.White; bmHot = default(Rgba); BmDraw(g.M.Part(part, BmLevel), 1f, 0f); }

        /// The figure as the clip has it. `ghost` > 0: an after-image of it, `ago` s behind, red.
        bool HqSoldier(Player p, float r, float t, Rgba col) => HqFigure(p, r, t, col.A, 0f, 0);
        bool HqFigure(Player p, float r, float t, float alpha, float ago, int ghost)
        {
            int who = HqWho[p.Id]; if (who == 0 && HqNow.Gone(LkT)) return true; if (who > HqNow.M.Allies.Count) return true;
            float lt = LkT, lr = LkReal; V2 disp = p.Disp; float aim = p.Aim; if (ghost > 0) { LkT = lt - ago; LkReal = lr; p.Disp = LkHome + LightMocks.XY(who == 0 ? HqNow.M.Base(LkT) : HqNow.M.Allies[who - 1].At(LkT)); p.Aim = who == 0 ? HqNow.Aim(LkT) : HqNow.MateAim(who - 1, LkT); }
            EngFrame(p.Disp, p.Aim, r, t, alpha, 0f); bool ok = PvModelBegin(mO);
            if (ok)
            {
                float unit = mU; hqSize[who] = unit * MsHeroU; if (LkReal == 0f && ghost == 0) Console.Error.WriteLine("figure {0}: {1} px a unit", who, hqSize[who]); MsBeginHere(unit * M3Scale, MsHeroEdge(p.Def.Color)); HeroLean(p); msCast = true; var v = HqK(p).Now; int role = Mathf.Min((int)p.Role, 2); float g = v[KtGrip];
                float red = ghost > 0 ? 0.85f : 0.3f * HqNow.Red(who, LkT); if (red > 0.01f) { mTintCol = HqNow.Hue; mTintA = red; }
                Vector3 way = KtWay(v[KtBlade], v[KtBlade + 1]), rh = KtV(v, KtHand), lh = KtV(v, KtLeft); float bu = v[KtBlade + 1] * Mathf.Deg2Rad, br = v[KtBlade] * Mathf.Deg2Rad; Vector3 up = new Vector3(-Mathf.Sin(bu) * Mathf.Cos(br), -Mathf.Sin(bu) * Mathf.Sin(br), Mathf.Cos(bu));
                var body = WpBodyOf(p.Id); bool known = body.R.sqrMagnitude > 1f; if (known && ghost == 0) { hqSh[who * 2] = body.R; hqSh[who * 2 + 1] = body.L; } if (known) rh = body.R + Vector3.ClampMagnitude(rh - body.R, 27f); float fore = (who == 1 ? 12.5f : 11f) * SdK; lh = Vector3.Lerp(lh, rh + way * fore + up * 0.5f, g); if (known) lh = body.L + Vector3.ClampMagnitude(lh - body.L, 27f);
                bool gun = ghost == 0 && (who == 0 ? HqNow.Gun(LkT) : HqNow.MateGun(who - 1, LkT));
                mU = unit * MsHeroU; heroRodR = gun ? way : Vector3.right; heroRodL = Vector3.Lerp(new Vector3(0.3f, 0f, 0.95f), way, g).normalized; heroTwist = float.NaN; heroBrace = 0f; heroElbowR = Vector3.zero; sdOn = false; sdMoveNow = null;
                MsHero(p, role, rh, lh, true, true, t); heroRodL = heroRodR = Vector3.right; mU = unit * MsHeroU; msGloss = 0.7f; m3Bias = 0f;
                if (gun) { if (who == 0 && HqNow.Caster == Role.Healer) { HqPart("Revolver", rh, way, up); HqPart("RevolverCylinder", rh + (way * 4.3f + up * 1.6f) * SdK, way, up); } else if (who == 1) { HqPart("Scattergun", rh, way, up); HqPart("ScattergunPump", rh + way * (13.5f * SdK), way, up); } else { HqPart("BurstSmg", rh, way, up); HqPart("SmgBarrels", rh + (way * 14.8f + up * 2.2f) * SdK, way, up); } }
                if (who == 0 && ghost == 0) HqNow.Held(this, v, rh, lh);
                msCast = false; mTintA = 0f; MsEnd(MsHeroKey(p.Id, 0) - 400000 * ghost, p.Aim, Time.frameCount); PvModelEnd();
            }
            LkT = lt; LkReal = lr; p.Disp = disp; p.Aim = aim; return ok;
        }
        /// After-images of figure `who` (0 it, 1 and 2 its allies), as it was `gap` s apart.
        public void HqGhosts(int who, int n, float gap, float alpha)
        {
            Player p = null; foreach (var q in game.Players.Values) if (HqWho.TryGetValue(q.Id, out int w) && w == who) p = q; if (p == null) return;
            for (int i = n; i >= 1; i--) if (LkT - gap * i > 0f) HqFigure(p, p.Def.BodyR, LkReal, alpha * (1f - (i - 1f) / n), gap * i, i);
        }

        void HqSolids() { if (HqNow != null) HqNow.Solids(this); }

        // --- Pieces: solids ---------------------------------------------------------------------------------------------------------

        /// A thing at `at` (px from where it began), turned to `face`, built by `build` round its own place.
        public void HqThing(int id, Vector3 at, float face, float size, float tall, Action build, float alpha = 1f, float white = 0f, Rgba? edge = null)
        {
            if (!MsThingBegin(950000 + id, LkHome + LightMocks.XY(at), face, size, edge ?? HqGreen, tall, ++hqPose, alpha, white, at.z)) return; msGloss = 0.5f; build(); bmTint = Rgba.White; bmHot = default(Rgba); MsThingEnd();
        }
        /// A plus sign on a face: `n` its way out, `u` its up.
        void HqPlus(Vector3 c, Vector3 n, Vector3 u, float s, Rgba col) { Vector3 r = Vector3.Cross(u, n).normalized; MsBox(c, n, r, u, new Vector3(0.5f, s * 0.34f, s), 0.2f, col); MsBox(c, n, r, u, new Vector3(0.5f, s, s * 0.34f), 0.2f, col); }
        /// One smooth skin along a way (0-1), `rad` its half width there, closed at both ends.
        void HqTube(Func<float, Vector3> way, Func<float, float> rad, Rgba col, int rings = 9, int sides = 9)
        {
            int n = MsN(sides), k = 0; Vector3 was = (way(0.02f) - way(0f)).normalized, u = Vector3.Cross(was, Mathf.Abs(was.z) > 0.9f ? Vector3.right : Vector3.forward).normalized; MsRing(ref k, n, way(0f) - was * (rad(0f) * 0.6f), u, Vector3.Cross(was, u), 0.01f, -was, 1f);
            for (int i = 0; i < rings; i++) { float q = i / (rings - 1f); Vector3 ax = (way(Mathf.Min(1f, q + 0.02f)) - way(Mathf.Max(0f, q - 0.02f))).normalized; u = (u - ax * Vector3.Dot(u, ax)).normalized; MsRing(ref k, n, way(q), u, Vector3.Cross(ax, u), Mathf.Max(0.02f, rad(q)), ax, 0f); }
            MsSkin(k, n, col, way(0.5f));
        }
        /// The first-aid case of the game's own medkit, turned over.
        public void HqKit(int id, Vector3 at, float face, float size, float pitch, float yaw, float roll, float white = 0f) => HqThing(id, at, face, size, 16f, () => { if (BmAb("Gadgets")) BmHang("medkit", BmBone.Root.Turn(Vector3.zero, pitch, yaw, roll)); }, 1f, white);
        /// The blow-up soldier, facing the camera: s its size, sx and sy how far it's stretched, sway its head.
        public void HqDummy(int id, Vector3 at, float s, float sx, float sy, float sway, float white = 0f, Rgba? tint = null, float face = float.NaN)
        {
            V2 o = LkHome + LightMocks.XY(at); float cam = new V2(pvCam.x - o.X, pvCam.y - o.Y).Angle; HqThing(id, at, float.IsNaN(face) ? cam : face, s, 50f * Mathf.Max(sx, sy), () => { if (!BmAb("DecoyDummy")) return; if (tint.HasValue) bmTint = tint.Value; AbDecoy(sx, sy, sway); }, 1f, white, DecoyVinyl.Mix(Rgba.White, 0.3f));
        }

        // --- Pieces: light ----------------------------------------------------------------------------------------------------------

        static readonly Rgba HqInk = new Rgba(0.03f, 0.04f, 0.05f);
        /// The floor struck, in `col`: cracks lit from under, waves standing on it, slabs and dust.
        public void HqSlam(Vector3 px, float r, float a, Rgba col, int seed, bool glow, bool rocks = true)
        {
            if (a < 0f || a > 1.3f) return; V2 at = Hq2(LkAt(px)); float u = Mathf.Clamp01(a / 0.38f), grow = KnUp(u), fade = 1f - u, cool = Mathf.Clamp01(1f - (a - 0.5f) / 0.8f); EfBegin(at, 6f);
            if (glow) { if (u < 1f) { EfPuff(at, 8f, r * (0.3f + 0.3f * grow), col.WithAlpha(0.65f * fade * fade)); EfWave(at, r * grow, 26f * fade + 4f, col.WithAlpha(0.45f * fade)); } EfEnd(); return; }
            EfDown(); if (rocks) Circle(at, r * 0.2f * KnUp(a / 0.08f), HqInk.WithAlpha(0.4f * cool), 26);
            if (rocks) for (int i = 0; i < 10; i++)
            {
                V2 q = at; float g = i * MathX.Tau / 10f + 0.3f * EfNoise(seed + i), len = r * (0.5f + 0.18f * EfNoise(seed + i * 5)) * KnUp(a / 0.1f);
                for (int k = 1; k <= 4; k++) { V2 w = at + V2.FromAngle(g + 0.2f * EfNoise(seed + i * 9 + k)) * (len * k / 4f); Line(q, w, 4.4f * (1f - 0.2f * k), HqInk.WithAlpha(0.8f * cool)); if (a < 0.6f) Line(q, w, 2f * (1f - 0.2f * k), col.Mix(Rgba.White, 0.3f).WithAlpha(1f - a / 0.6f)); q = w; }
            }
            EfUp(); if (u < 1f) { EfWave(at, r * grow, 30f * fade + 5f, col.WithAlpha(0.85f * fade)); EfWave(at, r * grow * 0.96f, 13f * fade + 3f, Rgba.White.Mix(col, 0.25f).WithAlpha(fade)); EfWave(at, r * 0.62f * grow, 17f * fade + 2f, col.WithAlpha(0.5f * fade)); }
            for (int i = 0; i < 12; i++) { float g = i * MathX.Tau / 12f + 0.4f * EfNoise(seed + i * 5), v = a / 0.8f; if (v < 1f) EfPuff(at + V2.FromAngle(g) * (r * (0.25f + 0.6f * KnUp(v))), 5f + 14f * v, Mathf.Min(r, 110f) * (0.1f + 0.11f * v), HqDust.WithAlpha(0.3f * (1f - v))); }
            if (rocks) for (int i = 0; i < 12; i++) { float g = i * MathX.Tau / 12f + 0.4f * EfNoise(seed + i * 7), sp = 0.75f + 0.35f * EfNoise(seed + i * 11), z = (160f * a - 340f * a * a) * (0.8f + 0.35f * EfNoise(seed + i * 17)); if (z < 0f || a > 0.6f) continue; EfUp(z + 3f); EfRock(at + V2.FromAngle(g) * (Mathf.Min(r, 90f) * (0.2f + 1.3f * a) * sp), 2.6f + 1.8f * sp, seed + i, new Rgba(0.09f, 0.1f, 0.14f), new Rgba(0.27f, 0.29f, 0.36f), new Rgba(0.56f, 0.6f, 0.7f), col.WithAlpha(0.6f), 1f); }
            EfEnd();
        }
        /// Sparks thrown out of `at`, falling.
        public void HqSparks(Vector3 px, float a, float life, int n, float speed, float up, Rgba col, int seed, float dir = 0f, float wide = MathX.Pi, float w = 2.4f)
        {
            if (a < 0f || a >= life) return; V2 c = Hq2(LkAt(px)); EfBegin(c, Mathf.Max(4f, px.z));
            for (int i = 0; i < n; i++)
            {
                float g = dir + wide * EfNoise(seed + i * 3), sp = speed * (0.55f + 0.45f * EfNoise(seed + i * 5)), vz = up * (0.7f + 0.5f * EfNoise(seed + i * 7)); Func<float, Vector3> at = q => new Vector3(c.X + Mathf.Cos(g) * sp * q, c.Y + Mathf.Sin(g) * sp * q, px.z + vz * q - 380f * q * q);
                Vector3 p = at(a), q0 = at(Mathf.Max(0f, a - 0.045f)); if (p.z < 0.6f) continue; q0.z = Mathf.Max(0.6f, q0.z); float u = a / life; EfStick(p, q0, w * (1f - u * 0.7f), 0.3f, Rgba.White.Mix(col, Mathf.Clamp01(u * 3f)).WithAlpha(1f - u * u), col.WithAlpha(0f));
            }
            EfEnd();
        }
        /// Scraps of paper: flung out, then fluttering down; `rain` of them come from above.
        public void HqConfetti(Vector3 px, float a, float reach, float high, int n, int seed, float life = 1.5f, Rgba[] cols = null)
        {
            if (a < 0f || a >= life) return; cols = cols ?? DecoyConfetti; V2 c = Hq2(LkAt(px)); EfAir(30f); float o = 1f - Mathf.Exp(-5.5f * a);
            for (int i = 0; i < n; i++)
            {
                float g = EfNoise(seed + i * 3) * MathX.Pi, r = reach * (0.55f + 0.5f * EfNoise(seed + i * 5)) * o, top = high * (0.6f + 0.5f * EfNoise(seed + i * 7)), z = px.z + top * o - 62f * a * a * (0.8f + 0.3f * EfNoise(seed + i * 9)); V2 p = c + V2.FromAngle(g) * r + new V2(Mathf.Sin(a * 8f + i) * 5f, Mathf.Cos(a * 7f + i * 2f) * 4f);
                float al = 1f - Mathf.Clamp01((a - life * 0.65f) / (life * 0.35f)), s = 3.4f + 1.2f * EfNoise(seed + i * 11), h = a * (9f + 4f * EfNoise(seed + i * 13)) + i; Vector3 m = new Vector3(p.X, p.Y, Mathf.Max(1.2f, z)), d = z < 2f ? new Vector3(Mathf.Cos(i), Mathf.Sin(i), 0f) : new Vector3(Mathf.Cos(h), Mathf.Sin(h * 0.8f), Mathf.Sin(h * 1.3f)).normalized;
                Rgba k = cols[i % cols.Length].WithAlpha(al); EfStick(m - d * s, m + d * s, 3.4f, 3.4f, k, EfShade(k, 0.75f));
            }
            EfEnd();
        }
        /// Lightning from a to b, jumping about.
        public void HqZap(Vector3 a, Vector3 b, float w, float k, Rgba col, int seed, bool glow, float jag = 9f)
        {
            if (k <= 0.02f) return; Vector3 A = LkAt(a), B = LkAt(b); int s = seed * 31 + (int)(LkReal * 30f); EfBegin(Hq2((A + B) * 0.5f), Mathf.Max(6f, (a.z + b.z) * 0.5f));
            if (glow) for (int i = 0; i <= 4; i++) { Vector3 p = Vector3.Lerp(A, B, i / 4f); EfPuff(Hq2(p), p.z, 15f * w * 0.3f + 7f, col.WithAlpha(0.35f * k)); } else { EfBolt(A, B, w, jag, col.WithAlpha(0.75f * k), Rgba.White.WithAlpha(k), s, Mathf.Clamp((int)((B - A).magnitude / 8f), 6, 16)); EfBolt(A, B, w * 0.5f, jag * 1.7f, col.WithAlpha(0.5f * k), col.Mix(Rgba.White, 0.6f).WithAlpha(0.8f * k), s + 7, Mathf.Clamp((int)((B - A).magnitude / 7f), 6, 16)); }
            EfEnd();
        }
        /// A healed ally: a shaft of light, a ring climbing them, crosses rising.
        public void HqHealed(Vector3 px, float a, int seed, bool glow, float k = 1f)
        {
            if (a < 0f || a > 0.9f) return; V2 at = Hq2(LkAt(px)); float f = 1f - a / 0.9f; if (glow) { EfBegin(at, 24f); EfPuff(at, 26f, 32f * k, HqGreen.WithAlpha(0.4f * f * f)); EfEnd(); return; }
            RoHealed(at, a, seed); RoShaft(at, 40f * k * (0.6f + 0.4f * f), 100f * k, HqGreen.WithAlpha(0.42f * f * f)); if (a < 0.3f) { float u = a / 0.3f; EfWave(at, 16f + 34f * k * KnUp(u), 16f * (1f - u) + 2f, HqMint.WithAlpha(0.8f * (1f - u))); }
        }
        /// Adrenaline in somebody: a red heartbeat at their feet, heat coming off them, a heart beating over them.
        public void HqRush(Vector3 px, float on, int seed, bool glow, bool heart = true)
        {
            if (on <= 0.02f) return; V2 at = Hq2(LkAt(px)); float t = LkReal + seed * 0.21f, z0 = Mathf.Max(0f, px.z); EfBegin(at, 24f + z0); float beat = Mathf.Repeat(t, 0.42f) / 0.42f;
            if (glow) { EfPuff(at, 24f + z0, 25f + 7f * (1f - beat), HqRed.WithAlpha(0.33f * on)); EfEnd(); return; }
            EfWave(at, 13f + 27f * KnUp(beat), 13f * (1f - beat) + 2f, HqRed.WithAlpha(0.85f * (1f - beat) * on), 28);
            for (int i = 0; i < 12; i++) { float u = Mathf.Repeat(t * 1.9f + EfNoise(seed + i * 3) * 0.5f + i / 12f, 1f), g = i * 2.4f + t * 1.4f, r = 14f - 5f * u; Vector3 p = new Vector3(at.X + Mathf.Cos(g) * r, at.Y + Mathf.Sin(g) * r, z0 + 6f + 48f * u); EfStick(p, p + new Vector3(0f, 0f, 9f * (1f - u) + 2f), 2.6f * (1f - u), 0.3f, HqHot.Mix(HqRed, u).WithAlpha(on * (1f - u)), HqRed.WithAlpha(0f)); }
            if (heart) HqHeart(new Vector3(at.X, at.Y, z0 + 76f), 5.6f * (1f + 0.35f * Mathf.Max(0f, 1f - beat * 3f)), HqRed.WithAlpha(on)); EfEnd();
        }
        /// A heart facing the camera, in arena px.
        void HqHeart(Vector3 c, float s, Rgba col)
        {
            EfSolidAt(Hq2(c)); Vector3 m = EfCam(c); Color mid = EfInk(col.Mix(Rgba.White, 0.35f)), rim = EfInk(col); const int n = 26; Vector3 was = Vector3.zero;
            for (int i = 0; i <= n; i++) { float a = MathX.Tau * i / n, x = Mathf.Pow(Mathf.Sin(a), 3f), y = (13f * Mathf.Cos(a) - 5f * Mathf.Cos(2f * a) - 2f * Mathf.Cos(3f * a) - Mathf.Cos(4f * a)) / 16f; Vector3 q = m + new Vector3(x * s * 1.1f, y * s * 1.1f, 0f); if (i > 0) EfTriCam(m, was, q, mid, rim, rim); was = q; } EfSolidDone();
        }
        /// A plus sign of light facing the camera.
        void HqMark(Vector3 c, float s, Rgba col) { Vector3 r = RoFace(0f), u = RoFace(MathX.Pi / 2f); EfStick(c - r * s, c + r * s, s * 0.62f, s * 0.62f, col, col); EfStick(c - u * s, c + u * s, s * 0.62f, s * 0.62f, col, col); }
        /// A bullet of an ally's on its way, from a to b, fired at t0.
        public void HqTracer(Vector3 a, Vector3 b, float t0, Rgba col, bool glow, float speed = 1100f)
        {
            float t = LkT - t0, len = (b - a).magnitude, go = speed * t; if (t < 0f || go > len + 40f) return; Vector3 d = (b - a) / len, H = LkAt(a + d * Mathf.Min(go, len)), T = LkAt(a + d * Mathf.Max(0f, Mathf.Min(go, len) - 46f)); EfBegin(Hq2(H), H.z);
            if (glow) { EfPuff(Hq2(H), H.z, 9f, col.WithAlpha(0.5f)); if (t < 0.04f) EfPuff(Hq2(LkAt(a)), a.z, 15f, col.WithAlpha(0.7f)); } else { EfStick(H, T, 4.4f, 0.4f, col, col.WithAlpha(0f)); EfStick(H, Vector3.Lerp(H, T, 0.5f), 2.2f, 0.3f, Rgba.White, Rgba.White.WithAlpha(0f)); if (t < 0.04f) EfBall(Hq2(LkAt(a)), a.z, 5f, Rgba.White.Mix(col, 0.3f), 8); }
            EfEnd();
        }
        internal void HqFires(bool glow)
        {
            foreach (var f in HqNow.Fires) { if (HqNow.OwnShots || LkT < f.T || LkT > f.T + 0.4f) continue; Vector3 a = f.Who == 0 ? HqHand(1, f.T, 15f) : HqMateHand(f.Who - 1, 1, f.T, 24f), b = HqNow.M.Foes[f.Foe].At(f.T) + new Vector3(0f, 0f, 18f); HqTracer(a, b, f.T, HqNow.Red(f.Who, f.T) > 0.4f ? HqNow.Hue.Mix(Rgba.White, 0.12f) : f.Who == 0 && HqNow.Caster == Role.Healer ? HqGreen : f.Who == 1 ? new Rgba(0.45f, 0.72f, 1f) : new Rgba(1f, 0.66f, 0.3f), glow); float h = LkT - f.T - (b - a).magnitude / 1100f; if (h >= 0f && h < 0.16f) HqFlash(b, h, 9f, Vector3.right, HqYellow, glow); }
        }
        /// An orb of health: out of a burst at `from`, then home to somebody at `to`, from t0 to t1. A heart of light in a green shell.
        public void HqOrb(Vector3 from, Func<float, Vector3> to, float t0, float t1, int seed, bool glow, Rgba? col = null)
        {
            float t = LkT; if (t < t0 || t > t1 + 0.25f) return; Rgba c = col ?? HqGreen; float g = MathX.Tau * HealMocks.Rnd(seed * 7), far = 26f + 30f * HealMocks.Rnd(seed * 3); Vector3 mid = from + new Vector3(Mathf.Cos(g) * far, Mathf.Sin(g) * far, 46f + 24f * HealMocks.Rnd(seed * 5));
            Func<float, Vector3> way = q => { float u = Mathf.Clamp01((q - t0) / (t1 - t0)); u = u < 0.45f ? 0.5f * (1f - (1f - u / 0.45f) * (1f - u / 0.45f)) : 0.5f + 0.5f * ((u - 0.45f) / 0.55f) * ((u - 0.45f) / 0.55f); Vector3 e = to(q) + new Vector3(0f, 0f, 24f); return u < 0.5f ? Vector3.Lerp(from, mid, u * 2f) : Vector3.Lerp(mid, e, u * 2f - 1f); };
            if (t > t1) { float a = (t - t1) / 0.25f; Vector3 p = LkAt(to(t) + new Vector3(0f, 0f, 24f)); EfBegin(Hq2(p), p.z); EfPuff(Hq2(p), p.z, 14f + 12f * a, c.WithAlpha((glow ? 0.6f : 0.35f) * (1f - a))); EfEnd(); return; }
            Vector3 h = LkAt(way(t)); EfBegin(Hq2(h), h.z); if (glow) EfPuff(Hq2(h), h.z, 13f, c.WithAlpha(0.55f)); else { Vector3 q = h; for (int i = 1; i <= 7; i++) { Vector3 w = LkAt(way(Mathf.Max(t0, t - i * 0.016f))); EfStick(q, w, 5f * (1f - i / 8f), 5f * (1f - (i + 1) / 8f), c.WithAlpha(0.7f * (1f - i / 8f)), c.WithAlpha(0.7f * (1f - (i + 1) / 8f))); q = w; } EfBall(Hq2(h), h.z, 5.2f, c.Mix(Rgba.White, 0.15f), 10); HqMark(h + new Vector3(0f, 5f, 4f), 2.7f, Rgba.White); } EfEnd();
        }
        /// A capsule, half `col` and half white, `way` its length (arena directions).
        public void HqPill(int id, Vector3 at, Vector3 way, float s, Rgba col, float white = 0f) => HqThing(id, at, 0f, s, 22f, () => { Vector3 w = way.normalized; MsLimb(-w * 5.5f, w * 0.2f, 5.2f, 5.2f, HqWhite, 14); MsLimb(-w * 0.2f, w * 5.5f, 5.3f, 5.3f, col, 14); MsLimb(-w * 0.5f, w * 0.5f, 5.55f, 5.55f, EfShade(col, 0.6f), 14); }, 1f, white, col);
        /// A ring standing in the air across `way` (arena directions), for a clap or a muzzle.
        void HqHoop(Vector3 c, Vector3 way, float r, float w, Rgba col, int n = 30)
        {
            way = (way.normalized + new Vector3(0f, 0.55f, 0.62f)).normalized;  // (turned some to the camera: edge on, it would be a bar)
            Vector3 s = Vector3.Cross(way, Mathf.Abs(way.z) > 0.9f ? Vector3.right : Vector3.forward).normalized, u = Vector3.Cross(s, way); Vector3 p = c + s * r;
            for (int i = 1; i <= n; i++) { float a = MathX.Tau * i / n; Vector3 q = c + s * (Mathf.Cos(a) * r) + u * (Mathf.Sin(a) * r); if (q.z > 0.5f && p.z > 0.5f) EfStick(p, q, w, w, col, col); p = q; }
        }
    }
}
