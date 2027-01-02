using System; using System.Collections; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// MOCKUP: the Tank Elementalist's Frost Nova as an ice armour (Docs/FrostNovaRework.md), two looks, acted out in the 3D view; icemock.sh runs it, a look a run.
//   IACLIP=<plate|hide>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d, 3 players). Shot at, hit from up close, then it bursts. Not in the game: the models are Tools/Blender/ice_armour_looks.py's.
static partial class Shot {
  static bool IceMockClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("IACLIP"); if (env == null) return false;
    var inv = System.Globalization.CultureInfo.InvariantCulture; Func<string, string, string> var_ = (k, no) => Environment.GetEnvironmentVariable(k) ?? no; const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    var models = (IDictionary)typeof(BmModel).GetField("loaded", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
    foreach (var k in new[] { "IcePlate", "IceHide" }) models[k] = Activator.CreateInstance(typeof(BmModel), inst, null, new object[] { File.ReadAllBytes("ice/" + k + ".bytes") }, null);
    var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1, from = q.Length > 2 ? int.Parse(q[2]) : 0, to = q.Length > 3 ? int.Parse(q[3]) : 9999, n = 0; ArenaApp.IaLook = q[0]; ArenaApp.IaSetCast();
    var g = host.Game; g.Bot = false; NetPeer.PeerTimeout = 1e9; foreach (var o in others) o.Game.Bot = false;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    V2 home = new V2(660f, 470f); const float Lead = 0.3f, End = ArenaApp.IaOver + 1.15f;
    foreach (var p in g.Players.Values) { p.Pos = p.Disp = new V2(1500f, 860f); foreach (var sl in p.Slots) sl.Id = AbilityId.None; }
    me.Kit = Kit.Elementalist; me.Role = Role.Tank; me.Stats = new Stats(); me.Stats.NovaRangeMult = 0f; me.Def = Defs.Get(Role.Tank); me.Weapon = Defs.Weapon(Role.Tank, Kit.Elementalist, 0); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Slots[0].Id = AbilityId.FrostNova; me.DevGod = true;
    float aim = float.Parse(var_("IAAIM", "0.75"), inv), zoom = float.Parse(var_("IAZOOM", "4.3"), inv); Func<float, V2> path = t => home + new V2(46f * ArenaApp.IaSs(0.95f, 1.75f, t) - 30f * ArenaApp.IaSs(2.75f, 3.35f, t), 8f * ArenaApp.IaSs(0.95f, 1.75f, t));
    var foes = new List<Enemy>(); Func<EnemyType, V2, Enemy> spawn = (k, s) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { k, s, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Speed = 0f; e.Pos = e.Disp = s; e.Hp = e.MaxHp = 1e6f; foes.Add(e); return e; };
    foreach (var s in ArenaApp.IaStrikes) spawn(s.Big ? EnemyType.Brute : EnemyType.Grunt, home + V2.FromAngle(s.Dir) * (s.Big ? 210f : 190f)); foreach (var s in ArenaApp.IaGuns) spawn(EnemyType.Sniper, home + V2.FromAngle(s) * 205f);
    var cast = typeof(Game).GetMethod("HostAbility", inst, null, new[] { typeof(int), typeof(int), typeof(V2), typeof(bool) }, null); var chill = typeof(Game).GetMethod("Chill", inst);
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(1275f, 5f, 0f); set("aimLine", false); var steps = new List<string>(); int shot = 0; V2 cam = home;
    for (int i = -40; i < Math.Min((Lead + End) * 60f, to); i++) {
      float t = i / 60f - Lead; const float dt = 1f / 60f; V2 at = path(t), look = at + V2.FromAngle(aim) * 200f;
      if (i == (int)(Lead * 60f)) { me.Slots[0].Charges = 1; me.Slots[0].Timer = 0f; cast.Invoke(g, new object[] { me.Id, 0, look, false }); }
      foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id])) g.Enemies.Remove(id);
      for (int k = 0; k < foes.Count; k++) {
        var e = foes[k]; e.FireT = 99f; e.Hp = e.MaxHp; if (k >= ArenaApp.IaStrikes.Length) { e.Pos = home + V2.FromAngle(ArenaApp.IaGuns[k - ArenaApp.IaStrikes.Length]) * 205f; e.Ang = (at - e.Pos).Angle; continue; }
        var s = ArenaApp.IaStrikes[k]; float far = s.Big ? 210f : 190f, near = s.Big ? 44f : 33f, d = Mathf.Lerp(far, near, ArenaApp.IaSs(s.T - 1.15f, s.T - 0.05f, t)) + (s.Big ? 14f : 26f) * ArenaApp.IaSs(s.T, s.T + 0.18f, t) + 58f * ArenaApp.IaSs(ArenaApp.IaOver, ArenaApp.IaOver + 0.3f, t);
        e.Pos = at + V2.FromAngle(s.Dir) * d; e.Ang = s.Dir + MathX.Pi; if (i == Mathf.RoundToInt((s.T + Lead) * 60f)) chill.Invoke(g, new object[] { e, 1, 3f, 0.45f, false, 0f }); if (i == Mathf.RoundToInt((ArenaApp.IaOver + 0.06f + Lead) * 60f)) chill.Invoke(g, new object[] { e, 1, 3f, 0.45f, false, 0f });
      }
      foreach (var s in ArenaApp.IaShots) if (i == Mathf.RoundToInt((s.T - 0.5f + Lead) * 60f)) { float a = s.Dir; V2 end = path(s.T); g.Bullets[900001 + shot] = new Bullet { Id = 900001 + shot++, Kind = Defs.SmallShot, Pos = end + V2.FromAngle(a) * 192f, Vel = V2.FromAngle(a) * -345f, Life = 2f, Radius = 6f, Dmg = 5f }; }
      foreach (var b in g.Bullets.Values.ToList()) if (b.Pos.DistanceTo(at) < 24f) g.Bullets.Remove(b.Id);
      g.State = MatchState.Fighting; me.Hp = me.MaxHp; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); me.Pos = me.Disp = at; me.Aim = aim; me.AimAt = look; ArenaApp.IaT = t; ArenaApp.IaMe = me.Id;
      foreach (var c in others) c.Poll(); host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = look }); g.Update(dt); me.Pos = me.Disp = at; me.Aim = aim; me.Flash = 0f; foreach (var e in foes) e.Disp = e.Pos; g.Effects.RemoveAll(x => x.Kind == FxKind.Ring);
      Time.time += dt; Time.unscaledTime += dt; Time.deltaTime = Time.unscaledDeltaTime = dt; Time.frameCount++;
      cam = V2.Lerp(cam, at, 0.08f); set("camZoom", zoom); set("camFocus", cam + new V2(0f, -16f)); set("tdLean", V2.Zero);
      if (i >= from && i >= 0 && i % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(var_("IALABEL", "0") == "1" ? t.ToString("0.00", inv) : ""); } else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    public partial class ArenaApp
    {
        public struct IaHit { public float T, Dir; public bool Big; }
        public const float IaOver = 4.15f;  // (6 s in the game)
        public static readonly IaHit[] IaShots = { new IaHit { T = 1.15f, Dir = -0.5f }, new IaHit { T = 1.45f, Dir = 2.7f }, new IaHit { T = 1.7f, Dir = -0.45f }, new IaHit { T = 2.55f, Dir = 2.75f }, new IaHit { T = 3.1f, Dir = -0.55f }, new IaHit { T = 3.4f, Dir = 2.65f } };
        public static readonly IaHit[] IaStrikes = { new IaHit { T = 2.0f, Dir = 0.25f }, new IaHit { T = 2.3f, Dir = 1.75f }, new IaHit { T = 2.85f, Dir = 3.3f, Big = true }, new IaHit { T = 3.55f, Dir = -1.1f } };
        public static readonly float[] IaGuns = { -0.5f, 2.7f };
        public static string IaLook; public static float IaT = -9f; public static int IaMe;
        static bool IaPlate => IaLook == "plate";
        static bool IaOn(Player p) => IaLook != null && p.Id == IaMe && IaT >= 0f && IaT < IaOver + 1.1f;
        public static float IaSs(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3f - 2f * x); }
        static float IaBack(float u) { u = Mathf.Clamp01(u) - 1f; return 1f + 2.4f * u * u * u + 1.4f * u * u; }  // (past its size, and back)
        static readonly Rgba IaIce = new Rgba(0.55f, 0.84f, 0.98f), IaDeep = new Rgba(0.26f, 0.6f, 0.92f), IaPale = new Rgba(0.9f, 0.98f, 1f), IaLit = new Rgba(0.55f, 0.86f, 1f);

        public static void IaSetCast() => CmCasts[AbilityId.FrostNova] = IaPlate
            // drawn up off the floor with both hands, then fists out as the plates lock on
            ? new CmSpell(CmEl.Ice, "H 0 12 9 24,.1 16 14 7,.2 15 14 9,.44 9 19 40,.58 13 23 26,.72 12 24 24,.95 11 17 24|F 0 0,.16 0,.44 0,.56 -1,.95 -1|c 0 3,.1 10,.2 10,.44 -1,.58 5,.95 2|n 0 12,.1 34,.2 32,.44 -10,.58 10,.95 3|g .1 -12,.44 18,.6 0|R .1 6 9|L .1 -6 -9|Q 0 .4,.1 1,.56 1,.8 0")
            // drawn in tight, and thrown open as it breaks out of him
            : new CmSpell(CmEl.Ice, "H 0 12 6 28,.1 14 4 25,.28 14 4 24,.38 4 31 40,.62 5 30 34,.9 10 18 25|F 0 3,.28 3,.38 -1|c 0 3,.1 10,.28 11.5,.38 -1,.62 2,.9 2|n 0 10,.1 34,.28 42,.38 -16,.62 -8,.9 3|g .1 -18,.28 -24,.38 26,.9 4|R .34 -6 9|L .34 6 -9|Q 0 .5,.1 1,.7 1,1 0");

        // --- What he wears --------------------------------------------------------------------------------------------------

        sealed class IaPiece { public string Part; public int On; public float Born, Lost = IaOver; public Vector3 Mid, From; public bool Mirror; public V2 LostO; public bool Out, Landed; public Vector3 World; }
        // (On: 0 chest, 1 hips, 2 head, 3 the right forearm, 4 the left; Lost: when it breaks off)
        static readonly IaPiece[] iaPlates = {
            new IaPiece { Part = "tass0", On = 1, Born = 0.14f, Mid = new Vector3(15.0f, 0.0f, 12f) }, new IaPiece { Part = "tass1", On = 1, Born = 0.17f, Mid = new Vector3(7.5f, 13.0f, 12f) }, new IaPiece { Part = "tass5", On = 1, Born = 0.17f, Mid = new Vector3(7.5f, -13.0f, 12f), Lost = 3.1f },
            new IaPiece { Part = "tass2", On = 1, Born = 0.2f, Mid = new Vector3(-7.5f, 13.0f, 12f) }, new IaPiece { Part = "tass4", On = 1, Born = 0.2f, Mid = new Vector3(-7.5f, -13.0f, 12f) }, new IaPiece { Part = "tass3", On = 1, Born = 0.23f, Mid = new Vector3(-15.0f, 0.0f, 12f) },
            new IaPiece { Part = "back", On = 0, Born = 0.3f, Mid = new Vector3(-12f, 0f, 26f) }, new IaPiece { Part = "breast", On = 0, Born = 0.34f, Mid = new Vector3(12f, 0f, 26f) }, new IaPiece { Part = "vam", On = 3, Born = 0.42f, Mid = new Vector3(19f, 0f, 0f) }, new IaPiece { Part = "vam", On = 4, Born = 0.42f, Mid = new Vector3(19f, 0f, 0f), Lost = 3.55f },
            new IaPiece { Part = "pad", On = 0, Born = 0.48f, Mid = new Vector3(0f, 17f, 34f), Lost = 2.0f }, new IaPiece { Part = "pad", On = 0, Born = 0.48f, Mid = new Vector3(0f, 17f, 34f), Mirror = true, Lost = 2.85f }, new IaPiece { Part = "crown", On = 2, Born = 0.58f, Mid = new Vector3(0f, 0f, 44f) } };
        static readonly IaPiece[] iaCrust = {
            new IaPiece { Part = "skirt", On = 1, Born = 0.12f, Mid = new Vector3(0f, 0f, 6f) }, new IaPiece { Part = "crust", On = 0, Born = 0.24f, Mid = new Vector3(0f, 0f, 24f) }, new IaPiece { Part = "hump", On = 0, Born = 0.3f, Mid = new Vector3(-5f, 0f, 29f) },
            new IaPiece { Part = "claw", On = 3, Born = 0.34f, Mid = new Vector3(18f, 0f, 0f) }, new IaPiece { Part = "claw", On = 4, Born = 0.34f, Mid = new Vector3(18f, 0f, 0f) }, new IaPiece { Part = "mask", On = 2, Born = 0.36f, Mid = new Vector3(0f, 0f, 41f) } };
        sealed class IaQuill { public int On; public Vector3 At, Way; public float Long, Fat, Born, Lost = 99f, Fly; public bool Out; public Vector3 P, D; public int Seed; }
        static IaQuill[] iaQuills;

        /// Where each quill stands: a mane down his back, a fan off each shoulder, a ring about his hips, some on his forearms.
        static IaQuill[] IaQuillsOf()
        {
            var all = new List<IaQuill>(); Action<int, Vector3, Vector3, float, float> put = (on, at, way, len, fat) => { int s = all.Count; all.Add(new IaQuill { On = on, At = at, Way = (way + new Vector3(0.12f * EfNoise(s * 3), 0.12f * EfNoise(s * 5), 0.1f * EfNoise(s * 7))).normalized, Long = len * (0.9f + 0.2f * Mathf.Abs(EfNoise(s * 11))), Fat = fat, Born = 0.34f + 0.012f * (s * 7 % 13) + (on == 1 ? -0.1f : 0f), Seed = s }); };
            for (int row = 0; row < 4; row++) for (int i = -2; i <= 2; i++) { if (row == 3 && Mathf.Abs(i) == 2) continue; float y = i * (row == 0 ? 5f : 4.4f) + (row % 2) * 2f; put(0, new Vector3(-9f - 3.5f * Mathf.Cos(y * 0.1f), y, 37f - 6.2f * row), new Vector3(-0.85f - 0.1f * row, y * 0.055f, 0.95f - 0.28f * row), 21f - 2.4f * row - 1.6f * Mathf.Abs(i), 1.25f); }
            for (int s = -1; s <= 1; s += 2) for (int i = 0; i < 6; i++) { float a = -0.9f + 0.42f * i; put(0, new Vector3(6f * Mathf.Sin(a) - 1f, s * (17f + 2.5f * Mathf.Cos(a)), 37f - 1.5f * (i % 2)), new Vector3(0.9f * Mathf.Sin(a) - 0.1f, s * (0.75f + 0.25f * (i % 2)), 0.9f - 0.35f * (i % 2)), (s > 0 ? 17f : 14f) + 3f * (i % 2), 1.2f); }
            for (int i = 0; i < 12; i++) { float a = MathX.Tau * i / 12f + 0.2f; put(1, new Vector3(15f * Mathf.Cos(a), 15.6f * Mathf.Sin(a), 7f + 4f * (i % 2)), new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0.38f + 0.3f * (i % 2)), 10f + 2f * (i % 3), 1.05f); }
            for (int k = 3; k <= 4; k++) for (int i = 0; i < 4; i++) put(k, new Vector3(14f + 2.6f * i, i % 2 == 0 ? 2.5f : -2.5f, 5f), new Vector3(-0.55f, i % 2 == 0 ? 0.4f : -0.4f, 1f), 10.5f - 1f * i, 0.95f);
            var q = all.ToArray();
            foreach (var h in IaStrikes) { float best = h.Big ? 11 : 7; var near = q.Where(x => x.Lost > 90f && x.On < 3).OrderBy(x => Mathf.Abs(MathX.WrapPi(new V2(x.Way.x, x.Way.y).Angle + IaAim - h.Dir)) + 0.15f * (x.Seed % 3)).Take((int)best).ToList(); int j = 0; foreach (var x in near) { x.Lost = h.T + 0.006f * j++; x.Fly = h.Dir; } }
            return q;
        }
        const float IaAim = 0.75f;
        BmBone iaArmR, iaArmL;
        readonly Dictionary<string, Vector3> iaAt = new Dictionary<string, Vector3>();

        static Vector3 IaDir(Vector3 v) => v.sqrMagnitude < 0.01f ? Vector3.forward : v.normalized;

        /// The forearm's frame as the arm is drawn: bent at its elbow (BmHeroArm).
        void IaArm(int s)
        {
            if (IaLook == null) return;
            var b = new BmBone { O = bmO, X = bmX, Y = bmY, Z = bmZ }.Turn(new Vector3(bmBendX, 0f, bmBendZ), bmBend);
            if (s > 0) iaArmR = b; else iaArmL = b;
        }

        /// What hangs about his hips, as his robe hangs (right after it's drawn: BmRobe).
        void IaSkirt(Player p)
        {
            if (!IaOn(p)) return;
            var was = bmM; int lv = bmLv; bmM = BmModel.Get(IaPlate ? "IcePlate" : "IceHide"); bmLv = 0; bmTint = Rgba.White;
            foreach (var q in IaPlate ? iaPlates : iaCrust)
                if (q.On == 1 && IaT - q.Born > 0.17f && IaT < q.Lost) { BmPlace(Vector3.zero, Vector3.right, Vector3.forward); bmWarp = robeWarp; BmDraw(bmM.Part(q.Part, 0), 1f, 0.3f); bmWarp = null; }
            bmM = was; bmLv = lv;
        }

        /// What he wears of it, in his own frame; after his body (HeroBlender.cs). Broken off, a piece flies from where it was.
        void IaWear(Player p, BmBone hips, BmBone chest, BmBone head)
        {
            if (!IaOn(p)) return;
            var was = bmM; var tint = bmTint; var hot = bmHot; bmM = BmModel.Get(IaPlate ? "IcePlate" : "IceHide"); bmTint = Rgba.White; bmHot = default(Rgba); int lv = bmLv; bmLv = 0;
            var on = new[] { chest, hips, head, iaArmR, iaArmL }; float t = IaT;
            foreach (var q in IaPlate ? iaPlates : iaCrust)
            {
                float since = t - q.Born, gone = t - q.Lost; if (since < 0f) continue;
                if (!IaPlate && gone >= 0f) continue;  // (the crust goes to splinters)
                var b = on[q.On]; if (q.Mirror) b = b.Mirror();
                Vector3 mid = b.At(q.Mid), out_ = IaDir(new Vector3(mid.x, mid.y, 4f)); iaAt[q.Part + Array.IndexOf(IaPlate ? iaPlates : iaCrust, q)] = MsW(mid); q.World = MsW(mid);
                if (q.On == 1 && since > 0.17f && gone < 0f) continue;  // (on his robe: IaSkirt)
                float size = 1f;
                if (gone >= 0f)
                {
                    if (gone > 0.75f) continue; if (!q.Out) { q.Out = true; q.LostO = mO; }
                    bool last = q.Lost == IaOver; V2 back = (q.LostO - mO) / mU; float far = (last ? 62f : 44f) * (1f - Mathf.Pow(1f - Mathf.Clamp01(gone / 0.7f), 1.8f)), up = (last ? 52f : 58f) * gone - 150f * gone * gone;
                    Vector3 by = out_ * far + new Vector3(back.Dot(mDir), back.Dot(mSide), up); float floor = mid.z + by.z; if (floor < 2.5f) by.z += 2.5f - floor; float spin = Mathf.Min(gone, 0.5f);
                    var turned = b.Turn(q.Mid, 5f * spin, 3.4f * spin * (q.Mirror ? -1f : 1f), 2.6f * spin); b = turned; b.O += by; size = 1f - IaSs(0.5f, 0.75f, gone);
                }
                else if (IaPlate)
                {
                    float u = Mathf.Clamp01(since / 0.17f), far = 1f - u * u; Vector3 from = new Vector3(out_.x * 26f, out_.y * 26f, q.On == 2 ? 30f : -mid.z * 0.8f);  // (out of the floor, and home with a knock)
                    b = b.Turn(q.Mid, -1.5f * far, 0f, 0.8f * far); b.O += from * far; size = 0.45f + 0.55f * u; if (since > 0.17f) size = 1f + 0.10f * Mathf.Exp(-(since - 0.17f) * 16f);
                }
                else size = IaBack(since / 0.16f);
                if (size < 0.03f) continue; b.O += (b.At(q.Mid) - b.O) * (1f - size); BmHang(q.Part, b, 0.4f, size);
            }
            if (!IaPlate)
                foreach (var q in iaQuills ?? (iaQuills = IaQuillsOf()))
                {
                    float since = t - q.Born, lost = Mathf.Min(q.Lost, IaOver); if (since < 0f || t >= lost) continue;
                    var b = on[q.On]; Vector3 at = b.At(q.At), way = b.Way(q.Way).normalized; float grow = IaBack(since / 0.13f), near = 0f; foreach (var h in IaShots) near = Mathf.Max(near, Mathf.Exp(-Mathf.Abs(t - h.T - 0.05f) * 14f)); way = (way + new Vector3(0f, 0f, 0.10f * near * Mathf.Sin(t * 70f + q.Seed))).normalized;
                    q.P = MsW(at); q.D = MsTurn(way); BmHang("quill", BmBone.Along(at, way, Mathf.Abs(way.z) > 0.9f ? Vector3.right : Vector3.forward), 0.2f, q.Fat * Mathf.Max(0.05f, grow), q.Long / 10f / q.Fat);
                }
            bmM = was; bmTint = tint; bmHot = hot; bmLv = lv;
        }

        // --- What it throws off -----------------------------------------------------------------------------------------------

        sealed class IaBit { public float T0, Life, Size, Spin; public Vector3 P, V; public Rgba C; public bool Puff; }
        readonly List<IaBit> iaBits = new List<IaBit>(); float iaWas = -9f; int iaSeed; readonly List<KeyValuePair<float, V2>> iaMarks = new List<KeyValuePair<float, V2>>();
        float IaR() => Hash01(++iaSeed * 3 + 11);

        void IaBurst(Vector3 at, V2 way, float wide, int n, float fast, float size, int puffs)
        {
            for (int i = 0; i < n; i++) { float a = way.Angle + (IaR() - 0.5f) * wide, v = fast * (0.35f + 0.75f * IaR()); iaBits.Add(new IaBit { T0 = IaT, Life = 0.4f + 0.45f * IaR(), Size = size * (0.5f + 0.8f * IaR()), Spin = IaR() * 6f, P = at + new Vector3((IaR() - 0.5f) * 8f, (IaR() - 0.5f) * 8f, (IaR() - 0.5f) * 10f), V = new Vector3(Mathf.Cos(a) * v, Mathf.Sin(a) * v, 20f + 90f * IaR()), C = i % 3 == 0 ? IaPale : i % 3 == 1 ? IaIce : IaDeep.Mix(IaIce, 0.5f) }); }
            for (int i = 0; i < puffs; i++) { float a = way.Angle + (IaR() - 0.5f) * wide; iaBits.Add(new IaBit { T0 = IaT, Life = 0.5f + 0.4f * IaR(), Size = 7f + 7f * IaR(), P = at, V = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0.2f) * (fast * 0.3f * (0.4f + IaR())), C = IaPale, Puff = true }); }
        }

        bool IaPast(float t) => iaWas < t && IaT >= t;

        void IaFx(bool glow)
        {
            if (IaLook == null || !game.Players.TryGetValue(IaMe, out var p) || IaT < 0f) return;
            float t = IaT; V2 c = p.Disp; Vector3 body = new Vector3(c.X, c.Y, 24f);
            if (!glow && t != iaWas)
            {
                if (IaPast(0.1f)) IaBurst(new Vector3(c.X, c.Y, 4f), new V2(1f, 0f), 6.3f, 10, 90f, 3f, 8);
                if (IaPlate) { foreach (var q in iaPlates) { if (IaPast(q.Born + 0.17f)) IaBurst(q.World, (new V2(q.World.x, q.World.y) - c).Normalized(), 2.4f, 4, 90f, 2.2f, 1); if (IaPast(q.Lost)) { IaBurst(q.World, (new V2(q.World.x, q.World.y) - c).Normalized(), 2f, q.Lost == IaOver ? 7 : 16, 190f, 4f, 2); } } }
                else if (IaPast(0.34f)) { IaBurst(body, new V2(1f, 0f), 6.3f, 30, 190f, 3.4f, 9); Rattle(3f, 0.14f); }
                foreach (var h in IaShots) if (IaPast(h.T)) { V2 d = V2.FromAngle(h.Dir); IaBurst(body + new Vector3(d.X * 16f, d.Y * 16f, 4f), d, 1.9f, 9, 150f, 3f, 1); }
                foreach (var h in IaStrikes) if (IaPast(h.T)) { V2 d = V2.FromAngle(h.Dir); IaBurst(body + new Vector3(d.X * 18f, d.Y * 18f, 0f), d, 1.8f, h.Big ? 22 : 13, 170f, 3.6f, 4); Rattle(h.Big ? 4f : 2f, 0.12f); iaMarks.Add(new KeyValuePair<float, V2>(t, c + d * 40f)); }
                if (IaPast(IaOver)) { IaBurst(body, new V2(1f, 0f), 6.3f, IaPlate ? 46 : 60, 290f, 4.6f, 14); Rattle(7f, 0.22f); foreach (var q in iaQuills ?? new IaQuill[0]) if (q.Lost > 90f) { q.Lost = IaOver; q.Fly = new V2(q.P.x - c.X, q.P.y - c.Y).Angle; } }
                iaBits.RemoveAll(b => t - b.T0 > b.Life); iaWas = t;
            }
            EfBegin(c, 20f);
            float ground = IaSs(0f, 0.25f, t) * (1f - IaSs(IaOver + 0.2f, IaOver + 1f, t));
            if (!glow)
            {
                EfDown();  // frost creeping out over the floor, and with him as he goes
                for (int k = 0; k < 3; k++) Circle(c, (34f - 8f * k) * EaseOut3(Mathf.Clamp01(t / 0.3f)), IaLit.WithAlpha(0.07f * ground), 40);
                for (int i = 0; i < 9; i++) { float a = i * MathX.Tau / 9f + 0.2f, len = (30f + 9f * Hash01(i * 7)) * EaseOut3(Mathf.Clamp01(t / 0.3f)); V2 d = V2.FromAngle(a); Line(c + d * 13f, c + d * len, 1.4f, IaPale.WithAlpha(0.5f * ground)); for (int j = 1; j <= 2; j++) { V2 o = c + d * (len * (0.45f + 0.25f * j)); for (int s = -1; s <= 1; s += 2) Line(o, o + V2.FromAngle(a + s * 0.9f) * (len * 0.2f), 1.1f, IaPale.WithAlpha(0.4f * ground)); } }
                EfUp();
            }
            if (t < 0.55f && IaPlate && !glow)  // ice breaking out of the floor round him, what the plates are torn from
                for (int i = 0; i < 9; i++) { float a = i * MathX.Tau / 9f, u = Mathf.Sin(MathX.Pi * Mathf.Clamp01((t - 0.02f - 0.008f * i) / 0.42f)); EfIceSpike(c + V2.FromAngle(a) * 27f, 24f * u, a, 1f, i + 3, IaDeep, IaIce); }
            if (glow)
            {
                float flash = IaPlate ? Mathf.Max(0f, 1f - Mathf.Abs(t - 0.66f) / 0.14f) : Mathf.Max(0f, 1f - Mathf.Abs(t - 0.38f) / 0.12f), over = t >= IaOver ? Mathf.Max(0f, 1f - (t - IaOver) / 0.18f) : 0f;
                if (flash + over > 0f) GlowDisc(c, 46f + 50f * over, IaLit, 0.5f * flash + 0.8f * over);
                foreach (var h in IaShots) IaFlash(h, body, 12f, t); foreach (var h in IaStrikes) IaFlash(h, body, h.Big ? 24f : 17f, t);
            }
            else if (t >= IaOver && t < IaOver + 0.5f) { float u = (t - IaOver) / 0.5f; EfWave(c, 20f + 92f * EaseOut3(u), 20f * (1f - u), IaPale.WithAlpha(0.6f * (1f - u)), 40); }
            EfEnd();
            if (glow) return;
            if (t < IaOver && t > 0.6f)  // cold coming off him
                for (int i = 0; i < 7; i++) { float k = t * 0.9f + i / 7f, u = k - Mathf.Floor(k); int s = i * 31 + (int)k * 17; float a = Hash01(s) * MathX.Tau; V2 o = c + V2.FromAngle(a) * (14f + 16f * u); EfBegin(o, 10f); EfPuff(o, 12f + 14f * Hash01(s + 1) - 9f * u, 6f + 5f * u, IaPale.WithAlpha(0.15f * Mathf.Sin(MathX.Pi * u))); EfEnd(); }
            foreach (var b in iaBits)
            {
                float a = t - b.T0, u = a / b.Life; if (u >= 1f) continue; Vector3 at = b.P + b.V * (b.Puff ? 0.5f * (1f - Mathf.Exp(-3f * a)) : a); EfBegin(new V2(at.x, at.y), at.z);
                if (b.Puff) EfPuff(new V2(at.x, at.y), Mathf.Max(6f, at.z), b.Size * (0.7f + 0.9f * u), b.C.WithAlpha(0.28f * (1f - u)));
                else { at.z = Mathf.Max(1.5f, at.z - 260f * a * a); EfShard(at, b.Size * (1f - 0.5f * u * u), b.Spin + a * 14f * (at.z > 2f ? 1f : 0f), b.C.WithAlpha(1f - u * u)); } EfEnd();
            }
            if (!IaPlate)
                foreach (var q in iaQuills ?? new IaQuill[0])  // loosed: straight out, into whatever is there, or the floor
                {
                    float a = t - q.Lost; if (a < 0f || a > 0.75f || q.P.sqrMagnitude < 1f) continue; bool last = q.Lost >= IaOver; float reach = last ? 74f + 40f * Hash01(q.Seed) : 19f + 9f * Hash01(q.Seed), fast = last ? 430f : 300f, d = Mathf.Min(reach, a * fast), stuck = a * fast > reach ? a - reach / fast : 0f;
                    V2 f = V2.FromAngle(q.Fly + (last ? 0.3f : 0.55f) * EfNoise(q.Seed * 13)); float end = last ? 1f : 13f + 14f * Hash01(q.Seed * 3), z = Mathf.Lerp(q.P.z, end, d / reach), L = q.Long * 0.95f; var way = new Vector3(f.X, f.Y, (end - q.P.z) / reach).normalized; Vector3 tip = new Vector3(q.P.x + f.X * d, q.P.y + f.Y * d, z); float fade = 1f - IaSs(0.25f, 0.5f, stuck);
                    EfBegin(new V2(tip.x, tip.y), z); EfCrystal(tip - way * (L * 0.72f), tip + way * (L * 0.28f), 1.9f * q.Fat, IaIce.WithAlpha(fade), IaPale.WithAlpha(fade), 0.5f, 0.6f); EfEnd();
                }
        }

        void IaFlash(IaHit h, Vector3 body, float r, float t)
        {
            float a = t - h.T; if (a < 0f || a > 0.12f) return; V2 d = V2.FromAngle(h.Dir); GlowDisc(new V2(body.x, body.y) + d * 18f, r * (1f + 3f * a), IaPale, 0.9f * (1f - a / 0.12f));
        }
    }
}
