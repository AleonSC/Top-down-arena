using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// VOWCLIP=<id>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d; vowmock.sh runs it, 3 players): a move of the Vowguard's rework acted out by the real figure, sword, shield, allies and
// enemies in the real arena (VowMocks below): the stance switches (plant vault cash), new chain moves (rising flurry sunfall mirror halo) and the first round's (rebound thorn seal oathbond
// intercede rampart), some cut down into moves; `today` and `today-alt` are the one in the game, played by the game. A mockup: nothing else is played by the game's rules, no damage
// or healing is dealt; Docs/VowguardRework.md says what each is. It borrows the Lightbringer mockup's stage (ShotLightMock.cs: LightMock, the hits, slams, shots and bars).
// vowmock.sh compiles copies of a few of the game's files that ask this one first, so the game has nothing of it.
static partial class Shot {
  static readonly Kit[] VmKits = { Kit.Elementalist, Kit.Ninja };

  // the chain builder's clips, all from one camera: "mv-<VgMove>" a move in the game played by the game, "c-sw-in"/"c-sw-out" its plain Alt switch,
  // and "c-<name>" a mockup's own seconds a to b, drawn in a stance (-1: a switch, which names its own)
  struct Cut { public string Id; public float A, B; public int Stance; public Cut(string id, float a, float b, int stance) { Id = id; A = a; B = b; Stance = stance; } }
  static readonly Dictionary<string, Cut> ChainCuts = new Dictionary<string, Cut> {
    { "c-rising", new Cut("rising", 0.12f, 0.9f, 0) }, { "c-flurry", new Cut("flurry", 0.1f, 1.0f, 0) }, { "c-toss", new Cut("rebound", 0.8f, 2.4f, 0) },
    { "c-sunfall", new Cut("sunfall", 0.15f, 1.35f, 0) }, { "c-lance", new Cut("thorn", 1.5f, 2.45f, 0) }, { "c-seal", new Cut("seal", 0.05f, 1.9f, 0) },
    { "c-guard", new Cut("thorn", 0f, 1.0f, 1) }, { "c-mirror", new Cut("mirror", 0.2f, 1.65f, 1) }, { "c-bond", new Cut("oathbond", 0f, 1.2f, 1) },
    { "c-intercede", new Cut("intercede", 0.15f, 1.75f, 1) }, { "c-halo", new Cut("halo", 0.25f, 1.6f, 1) }, { "c-rampart", new Cut("rampart", 0.2f, 1.5f, 1) },
    { "c-plant-in", new Cut("plant", 0.45f, 1.45f, -1) }, { "c-plant-out", new Cut("plant", 2.12f, 3.05f, -1) },
    { "c-vault-in", new Cut("vault", 0.45f, 1.4f, -1) }, { "c-vault-out", new Cut("vault", 2.04f, 2.95f, -1) },
    { "c-cash-in", new Cut("cash", 0.95f, 1.65f, -1) }, { "c-cash-out", new Cut("cash", 2.75f, 3.5f, -1) },
  };

  static bool VowClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("VOWCLIP"); if (env == null) return false;
    var inv = System.Globalization.CultureInfo.InvariantCulture; Func<string, string, string> var_ = (k, no) => Environment.GetEnvironmentVariable(k) ?? no;
    var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1; NetPeer.PeerTimeout = 1e9;  // (drawing is slower than real time: the quiet allies would be dropped)
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    var g = host.Game; g.Bot = false; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    bool today = q[0].StartsWith("today"), alt = q[0] == "today-alt";
    var mv = q[0].StartsWith("mv-") ? VowguardMotion.Of((VgMove)Enum.Parse(typeof(VgMove), q[0].Substring(3))) : null;
    bool plain = q[0] == "c-sw-in" || q[0] == "c-sw-out", chain = mv != null || q[0].StartsWith("c-"), game = today || mv != null || plain;
    var cut = chain && !game ? ChainCuts[q[0]] : new Cut(q[0], 0f, 0f, -1);
    VowMocks.StageOn = chain; VowMocks.StageOut = cut.A > 1.5f;
    var m = game ? null : VowMocks.Of(cut.Id); V2 home = new V2(620f, 520f);
    if (chain && !game && cut.Stance >= 0) { int st = cut.Stance; VowMocks.StanceAt = t => st; }
    if (cut.Id == "halo") { m.Allies[0].Stand = new Vector3(-46f, -58f, 0f); m.Allies[1].Stand = new Vector3(-40f, 60f, 0f); }
    me.Kit = Kit.Knight; me.Role = Role.Healer; foreach (var pl in g.Players.Values) pl.Stats = new Stats(); me.Def = Defs.Get(Role.Healer); me.Weapon = Defs.WeaponOf(WeaponId.Vowguard); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f; me.Combo = 0;
    me.VgStance = 0; me.VgAtV = me.VgAtS = 0; me.VgFaith = 0; me.VgT = 99f; me.VgChain = VowguardMotion.DefaultPack;
    foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    var allies = g.Players.Values.Where(p => p != me).OrderBy(p => p.Id).Take(2).ToList();
    for (int i = 0; i < allies.Count; i++) {
      var a = allies[i]; a.Kit = VmKits[i]; a.Role = Role.Dps; a.Def = Defs.Get(a.Role); a.Weapon = Defs.Weapon(a.Role, a.Kit, 0); a.MaxHp = 200f; a.Hp = 200f; a.Aim = 0f;
      foreach (var sl in a.Slots) sl.Id = AbilityId.None;
    }
    var spots = today ? new[] { new V2(182f, -30f), new V2(-52f, 66f) } : game ? new[] { new V2(-46f, -58f), new V2(-40f, 60f) } : null;
    var hp0 = game ? new[] { 0.35f, 0.55f } : null;
    if (mv != null) {  // the move alone in its stance's chain; an ally ahead where the move looks for one
      me.VgStance = (byte)mv.Stance; me.VgChain = VowguardMotion.Pack(mv.Stance == 0 ? new[] { mv.Id } : VowguardMotion.Presets[0][0], mv.Stance == 1 ? new[] { mv.Id } : VowguardMotion.Presets[0][1]);
      if (mv.Id == VgMove.CoverAlly) spots[0] = new V2(120f, -62f);
      if (mv.Id == VgMove.JudgmentCleave) spots[0] = new V2(160f, -66f);
    }
    if (plain) me.VgStance = (byte)(q[0] == "c-sw-in" ? 0 : 1);
    var foes = new List<Enemy>(); Func<EnemyType, V2, Enemy> put = (type, at) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; return e; };
    if (game) foreach (var at in chain ? new[] { new V2(66f, -10f), new V2(72f, 20f), new V2(116f, -6f), new V2(152f, 18f), new V2(190f, -12f) } : alt ? new[] { new V2(92f, -12f), new V2(150f, -26f), new V2(204f, 30f), new V2(62f, 40f) } : new[] { new V2(58f, -26f), new V2(70f, 12f), new V2(56f, 46f), new V2(98f, -46f), new V2(108f, 40f) }) foes.Add(put(EnemyType.Grunt, home + at));
    else foreach (var f in m.Foes) foes.Add(put(f.Type, home + LightMocks.XY(f.At(0f))));
    var far = put(EnemyType.Brute, new V2(1500f, 80f));
    float zoom = float.Parse(var_("LKZOOM", chain ? "3.0" : today ? "3.6" : m.Zoom.ToString(inv)), inv); V2 look = chain ? new V2(72f, -8f) : today ? new V2(70f, -12f) : m.Look;
    int len = q.Length > 3 ? int.Parse(q[3]) : today ? (alt ? 170 : 150) : game ? 0 : Mathf.RoundToInt(m.RealLen * 60f), from = q.Length > 2 ? int.Parse(q[2]) : 0, n = 0;
    const int Press = 18;  // (a game move's key, in frames: the shots that will meet its shield are fired before it)
    var shots = new int[0];
    if (chain && !game) { from = Mathf.RoundToInt(m.Real(cut.A) * 60f); len = Mathf.RoundToInt(m.Real(cut.B) * 60f); }
    else if (mv != null) {
      float tail = mv.Id == VgMove.AegisDome ? 0.8f : mv.Fin ? 0.45f : 0.22f; from = Press - 5; len = Press + Mathf.RoundToInt((mv.Dur + tail) * 60f);
      shots = mv.Id == VgMove.RaiseGuard ? new[] { Press - 15, Press - 6, Press + 2 } : mv.Id == VgMove.BulwarkAbsorb ? new[] { Press - 12, Press - 2, Press + 8, Press + 18 }
        : mv.Id == VgMove.DeflectSweep ? new[] { Press - 8, Press - 5 } : mv.Id == VgMove.AegisDome ? new[] { Press + 30, Press + 42, Press + 56 } : mv.Id == VgMove.GuardedJab || mv.Id == VgMove.RimBash ? new[] { Press - 9 } : shots;
    } else if (plain) { from = Press - 5; len = Press + 34; }
    int count0 = me.VgCount, shot = 0;
    var fireShot = typeof(Game).GetMethod("EnemyShot", inst);
    var steps = new List<string>(); var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(1275f, 5f, 0f); set("aimLine", false);
    var rattle = typeof(ArenaApp).GetMethod("Rattle", f2); float was = -1f;
    var swap = typeof(Game).GetMethod("HostVgSwitch", inst);
    ArenaApp.LkHome = home; ArenaApp.LkNow = m;
    for (int i = -30; i < len; i++) {
      float real = Mathf.Max(0f, i / 60f), t = game ? real : m.Script(real); ArenaApp.LkT = t; ArenaApp.LkReal = real;
      g.State = MatchState.Fighting; me.Hp = me.MaxHp; me.InvulnT = 9f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); if (!game) { me.FireCd = 1f; g.Bullets.Clear(); g.Effects.Clear(); g.Zones.Clear(); }
      foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
      if (chain && game) g.Zones.Clear();  // (no healing footprints in the builder's clips)
      bool fire = mv != null ? i >= Press && me.VgCount == count0 : today && i >= (alt ? 30 : 12);
      HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(240f, 0f), Fire = fire };
      foreach (int at in shots) if (at == i) { var e = foes[2 + shot++ % 3]; V2 d = me.Pos - e.Pos; fireShot.Invoke(g, new object[] { e, Mathf.Atan2(d.Y, d.X), 330f, Defs.SmallShot, 0f }); }
      if (!game) me.Pos = me.Disp = home + LightMocks.XY(m.Base(t));
      for (int k = 0; k < allies.Count; k++) {
        var a = allies[k];
        if (game) { a.Pos = a.Disp = home + spots[k]; a.Hp = i == -30 ? a.MaxHp * hp0[k] : Mathf.Max(a.Hp, a.MaxHp * hp0[k]); a.FireCd = 9f; }  // (heals show; nobody is downed)
        else { var w = m.Allies[k]; a.Pos = a.Disp = home + LightMocks.XY(w.At(t)); a.Hp = a.MaxHp * w.Health(t); a.FireCd = 9f; }
        a.InvulnT = 0f;
      }
      if (alt && i == 18 || plain && i == Press) { me.VgSwitchCd = 0f; swap.Invoke(g, new object[] { me }); }
      if (!game) {
        me.InvulnT = 9f; foreach (var e in foes) e.Pos = e.Disp = new V2(1500f, 860f);  // (out of its way while the game plays its frame)
        // the shake through ClipFeel.cs, by the numbers the game would use (the hit-stop is Script's)
        if (i > 0) { foreach (var v in m.Hits) if (m.Real(v.T) > was && m.Real(v.T) <= real && v.Shake > 0f) rattle.Invoke(app, new object[] { v.Shake, 0.22f }); foreach (var v in m.Slams) if (m.Real(v.T) > was && m.Real(v.T) <= real && v.Shake > 0f) rattle.Invoke(app, new object[] { v.Shake, 0.22f }); was = real; }
      } else foreach (var e in foes) { e.FireT = 99f; e.Hp = e.MaxHp; }
      Step(host); me.InvulnT = 0f; me.Flash = 0f; me.Aim = 0f; far.Pos = far.Disp = new V2(1500f, 80f); far.FireT = 99f;
      for (int k = 0; k < allies.Count; k++) { var a = allies[k]; a.Aim = 0f; a.Flash = 0f; a.Disp = a.Pos = home + (game ? spots[k] : LightMocks.XY(m.Allies[k].At(t))); }
      if (game) { foreach (var e in foes) e.Disp = e.Pos; me.Disp = me.Pos; }
      else {
        me.Pos = me.Disp = home + LightMocks.XY(m.Base(t)); g.Bullets.Clear();
        for (int k = 0; k < foes.Count; k++) {
          var e = foes[k]; var f = m.Foes[k]; var at = f.At(t); e.Pos = e.Disp = home + LightMocks.XY(at); e.Hp = e.MaxHp; e.FireT = 99f; e.FrozenT = e.FrostChillT = e.IceT = e.SlowT = 0f; e.StunT = f.Stunned(t) ? 0.2f : 0f; e.Flash = 0f;
          ArenaApp.LkLifts[e.Id] = at.z; e.AirFrom = 0f; e.AirMax = 0.6f; e.AirT = at.z > 3f ? 0.3f : 0f;
          foreach (float b in f.Struck) if (t >= b && real - m.Real(b) < 0.09f) e.Flash = 0.1f;
        }
        g.Effects.Clear(); g.Zones.Clear();  // (no healing footprints under the walkers)
        for (int k = 0; k < allies.Count; k++) {
          var a = allies[k]; var w = m.Allies[k]; a.MercyT = t >= w.WardFrom && t < w.WardTo ? Game.MercyTime - (t - w.WardFrom) : 0f;
          foreach (var h in w.Heals) { float age = t < h.T ? -1f : real - m.Real(h.T); if (age >= 0f && age < 0.85f && h.Mark) g.Effects.Add(new Effect { Kind = FxKind.LightMark, Pos = a.Pos, Pos2 = new V2(1f, 0f), Color = Game.LightGold.WithAlpha(h.Big ? 1f : 0.5f), Radius = a.Id, T = age, Dur = 0.85f }); }
        }
      }
      ArenaApp.LkBarsOf.Clear(); foreach (var a in allies) if (!a.Downed) ArenaApp.LkBarsOf.Add(new KeyValuePair<V2, float>(a.Pos, a.Hp / a.MaxHp));
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); set("camZoom", zoom); set("camFocus", home + look - new V2(lean.X, -lean.Y)); set("trauma", 0f);
      if (i >= from && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(var_("LKLABEL", "0") == "1" ? t.ToString("0.00") : today || chain ? "" : VowMocks.StanceAt(t) == 0 ? "VALOR" : VowMocks.StanceAt(t) == 1 ? "SANCTUARY" : ""); }
      else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    public static class VowMocks
    {
        static Vector3 V(float x, float y, float z = 0f) => new Vector3(x, y, z);
        static float S(float t, float a, float b) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }
        static LightMock.Hit H(float t, float x, float y, float size = 1f, float dir = 0f, float stop = 0.03f, float shake = 2.5f, float z = 24f) => new LightMock.Hit { T = t, At = V(x, y, z), Size = size, Dir = dir, Stop = stop, Shake = shake };
        static void Stand(LightMock m, params float[] xy) { for (int i = 0; i < xy.Length; i += 2) m.Foes.Add(new LightMock.Foe { Stand = V(xy[i], xy[i + 1]) }); }
        static LightMock.Ally Ally(LightMock m, float x, float y, float hp) { var a = new LightMock.Ally { Stand = V(x, y), Hp = hp }; m.Allies.Add(a); return a; }
        static void Heal(LightMock.Ally a, float t, float amount, bool big = false, bool mark = true) => a.Heals.Add(new LightMock.Heal { T = t, Amount = amount, Big = big, Mark = mark });

        /// The shield's place: x ahead, y right of the knight (px), z over the hand's height, which way its face looks (deg, + right) and its size.
        public struct Sh { public float X, Y, Z, Face, S; }
        static List<float[]> shKeys; public static Func<float, bool> ShAway = t => false;
        public static bool StageOn, StageOut;  // the chain builder's shared stage; its second half (a switch back to Valor)
        public static Func<float, int> StanceAt = t => -1;  // 0 Valor, 1 Sanctuary (a switch), -1 not told
        static void Shield(string keys) => shKeys = keys.Split(',').Select(k => k.Trim().Split(' ').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray()).ToList();
        public static Sh ShieldAt(float t)
        {
            var a = shKeys[0]; var b = a;
            foreach (var k in shKeys) { if (k[0] <= t) a = k; if (k[0] > t) { b = k; break; } b = k; }
            float u = b[0] > a[0] ? S(t, a[0], b[0]) : 1f;
            Func<int, float> L = i => Mathf.Lerp(a[i], b[i], u);
            return new Sh { X = L(1), Y = L(2), Z = L(3), Face = L(4), S = L(5) };
        }

        public static LightMock Of(string id)
        {
            Shield("0 7 -12 0 -60 1"); ShAway = t => false; StanceAt = t => -1;
            var m = Make(id); if (m.Allies.Count == 0) { Ally(m, -46f, -58f, 0.8f); Ally(m, -40f, 62f, 0.9f); }  // (the stage always has its two)
            m.Hits.Sort((a, b) => a.T.CompareTo(b.T)); m.Slams.Sort((a, b) => a.T.CompareTo(b.T)); m.Done(); return m;
        }

        static void Cuts(LightMock m, float at, params int[] who)
        {
            int n = 0;
            foreach (int k in who)
            {
                var f = m.Foes[k]; Vector3 p = f.At(at + n * 0.02f), o = V(p.x, p.y).normalized; m.Knock(f, at + n * 0.02f, o * 8f, 2f, 0.3f, 0f);
                m.Hits.Add(H(at + n * 0.02f, p.x - 6f * o.x, p.y - 6f * o.y, 0.9f, Mathf.Atan2(o.y, o.x) + 1.4f, 0.018f, 2.2f)); n++;
            }
        }

        static LightMock Make(string id)
        {
            LightMock m;
            switch (id)
            {
                // ---- Fire: Rebound. Cut, backhand, then the shield hurled: it ricochets through them and lands on a hurt ally, warding them, and flies home ----
                case "rebound":
                    {
                        m = new LightMock { Len = 2.5f, Look = new V2(58f, -28f), Zoom = 3.5f };
                        m.Body = "h 0 11 9 24,.1 4 16 28,.16 2 17 30,.24 22 -2 24,.3 16 -13 22,.38 14 -14 22,.46 8 -15 28,.54 22 4 24,.62 14 17 22,.72 10 18 24,.84 6 16 22,.94 16 10 24,1.1 12 10 26,1.3 -2 2 56,1.42 -2 0 58,1.5 22 0 16,1.75 22 0 16,2.1 11 9 24,2.5 11 9 24"
                            + "|b 0 24 26,.1 110 14,.16 128 10,.24 0 -4,.3 -86 -4,.38 -96 4,.46 -124 14,.54 -8 -2,.62 84 -2,.72 96 4,.84 80 20,.94 30 20,1.1 14 30,1.3 0 100,1.42 0 105,1.5 0 -14,1.75 0 -10,2.1 24 26"
                            + "|y 0 0,.1 36,.16 42,.24 -6,.3 -36,.38 -40,.46 -48,.54 -4,.62 34,.72 30,.84 -44,.94 34,1.1 18,1.3 0,2.1 0"
                            + "|w 0 12,.1 34,.24 -10,.3 -30,.46 -36,.6 32,.72 30,.84 -34,.94 36,1.1 20,1.3 10,2.1 12|c 0 2,.16 8,.3 4,.46 6,.6 4,.84 10,.94 6,1.1 4,1.3 1,1.5 12,1.75 10,2.1 2"
                            + "|n 0 6,.24 26,.3 22,.46 4,.54 26,.62 18,.84 4,.94 28,1.1 18,1.3 -16,1.5 34,1.75 26,2.1 6|g 1.05 0,1.2 1,1.8 1,1.95 0"
                            + "|e .17 0,.19 1,.3 1,.36 0,.47 0,.49 1,.6 1,.66 0,1.44 0,1.46 1,1.6 1,1.68 0"
                            + "|R 0 -6 8,.1 -8 10,.24 10 8 4,.3 12 9 0,.84 -4 11,.94 14 9 0,1.5 14 9,2.1 -6 8|L 0 7 -6,.24 8 -7,.46 -8 -9,.54 10 -8 4,.62 12 -8 0,.84 -6 -12,.94 -10 -10,1.5 -4 -8,2.1 7 -6";
                        m.Base = t => V(6f * S(t, 0.16f, 0.28f) + 6f * S(t, 0.46f, 0.58f) + 6f * S(t, 0.9f, 1.0f) + 8f * S(t, 1.42f, 1.55f), 0f);
                        Shield("0 7 -12 0 -60 1,.1 4 -16 2 -70 1,.24 -2 -14 0 -90 1,.3 4 -12 0 -60 1,.46 10 -9 0 -40 1,.54 6 -14 0 -80 1,.66 4 -15 0 -70 1,.76 -4 -18 4 -110 1.05,.86 -10 -18 8 -130 1.1,.94 22 -8 8 -10 1.15,1.98 18 -9 4 -20 1.15,2.15 12 -11 2 -40 1.05,2.5 7 -12 0 -60 1");
                        ShAway = t => t >= 0.94f && t < 1.98f;
                        Stand(m, 60f, -24f, 64f, 24f, 100f, -30f, 132f, 34f, 176f, -40f);
                        var a = Ally(m, 62f, -96f, 0.3f); var b = Ally(m, -40f, 62f, 0.7f);
                        Cuts(m, 0.21f, 0, 1); Cuts(m, 0.52f, 1, 0);
                        var path = new[] { new Vector4(26f, -10f, 34f, 0.95f), new Vector4(96f, -28f, 30f, 1.08f), new Vector4(130f, 30f, 30f, 1.22f), new Vector4(170f, -36f, 30f, 1.37f), new Vector4(62f, -96f, 34f, 1.60f), new Vector4(30f, -12f, 28f, 1.98f) };
                        for (int i = 2; i <= 4; i++) { var f = m.Foes[i]; var p = f.At(path[i - 1].w); m.Knock(f, path[i - 1].w, V(p.x, p.y).normalized * 18f, 9f, 0.35f, 0.5f); m.Hits.Add(H(path[i - 1].w, p.x, p.y, 1.25f, i * 2f, 0.05f, 4.5f, 30f)); }
                        Cuts(m, 1.5f, 0, 1); m.Slams.Add(new LightMock.Slam { T = 1.5f, At = V(58f, 0f), R = 44f, Shake = 7f, Stop = 0.07f });
                        Heal(a, 1.61f, 0.4f, true); a.WardFrom = 1.61f; a.WardTo = 4f;
                        m.Hits.Add(H(1.98f, 30f, -13f, 0.55f, 3.14f, 0.04f, 3f, 28f));
                        m.Glow = t => 0.25f + 0.5f * S(t, 1.2f, 1.45f) * (1f - S(t, 1.7f, 2f));
                        m.Fx = (app, glow) =>
                        {
                            app.VmThrown(path, 0.95f, 1.98f, glow);
                            for (int i = 1; i <= 4; i++) app.VmRing(V(path[i].x, path[i].y, path[i].z), path[i].w, i == 4 ? 40f : 26f, i == 4 ? Game.VgJade : Game.VgGold, glow);
                            app.VmBubble(a.Stand, 1.6f, 4f, glow);
                        };
                        return m;
                    }

                // ---- Fire: Shield and Thorn. The shield stays up and the blade darts over its rim; each shot the shield stops fills it; the fifth looses the Vow Lance ----
                case "thorn":
                    {
                        m = new LightMock { Len = 2.7f, Look = new V2(112f, -14f), Zoom = 3.15f };
                        m.Body = "h 0 8 10 30,.14 2 12 30,.2 32 6 30,.34 6 10 30,.44 2 12 30,.5 32 5 30,.64 6 10 30,.74 2 12 30,.8 33 5 30,.96 8 10 30,1.3 8 10 30,1.5 -4 11 32,1.62 -10 11 32,1.72 40 5 32,2.2 39 5 32,2.5 11 9 28,2.7 11 9 28"
                            + "|b 0 8 8,.14 6 4,.2 0 0,.34 4 4,.44 6 4,.5 0 0,.64 4 4,.74 6 4,.8 0 0,1.3 6 12,1.5 4 6,1.72 0 0,2.2 0 0,2.5 14 18"
                            + "|y 0 -8,.2 8,.34 -8,.5 8,.64 -8,.8 8,1.3 -12,1.5 -36,1.62 -40,1.72 22,2.2 18,2.5 0"
                            + "|w 0 -8,.2 12,.34 -8,.5 12,.64 -8,.8 12,1.5 -22,1.72 22,2.2 18,2.5 8|c 0 8,.2 10,.34 8,.8 9,1.3 10,1.5 14,1.72 12,2.2 11,2.5 4"
                            + "|n 0 14,.2 22,.34 12,.5 22,.64 12,.8 22,1.3 12,1.5 4,1.72 32,2.2 28,2.5 8|e .16 0,.18 1,.26 0,.46 0,.48 1,.56 0,.76 0,.78 1,.86 0,1.68 0,1.7 1,1.95 1,2.05 0"
                            + "|R 0 -8 8,.8 -8 8,1.5 -14 9 0,1.72 -18 9 0,2.2 -16 9,2.5 -6 8|L 0 10 -7,.2 14 -7,.34 10 -7,.5 14 -7,.64 10 -7,.8 14 -7,1.5 10 -7,1.72 20 -7 0,2.2 20 -7,2.5 8 -6";
                        m.Base = t => V(3f * S(t, 0.17f, 0.24f) + 3f * S(t, 0.47f, 0.54f) + 3f * S(t, 0.77f, 0.84f) + 10f * S(t, 1.68f, 1.78f), 0f);
                        Shield("0 22 -6 4 -8 1.15,.3 24 -5 4 -2 1.2,.34 21 -5 4 -2 1.2,.54 24 -5 4 0 1.2,.56 21 -5 4 0 1.2,.8 24 -5 4 0 1.2,1.04 21 -5 4 0 1.25,1.26 21 -5 4 0 1.3,1.5 24 -5 4 0 1.35,1.62 18 -18 4 -45 1.15,2.2 18 -18 4 -45 1.15,2.5 9 -13 0 -55 1.05");
                        Stand(m, 76f, -10f, 86f, 26f, 126f, -4f, 168f, 8f, 206f, -8f, 270f, -84f, 278f, 70f, 214f, 94f);
                        var a = Ally(m, 244f, 0f, 0.3f); var b = Ally(m, -40f, -56f, 0.8f);
                        foreach (float t0 in new[] { 0.21f, 0.51f, 0.81f }) { var f = m.Foes[0]; var p = f.At(t0); m.Knock(f, t0, V(8f, 0f, 0f), 3f, 0.25f, 0f); m.Hits.Add(H(t0, p.x - 7f, p.y, 0.85f, 0f, 0.02f, 2f, 30f)); }
                        var shots = new[] { new Vector4(0.02f, 0.32f, 5f, -12f), new Vector4(0.24f, 0.54f, 6f, 3f), new Vector4(0.46f, 0.78f, 7f, 12f), new Vector4(0.70f, 1.02f, 5f, -4f), new Vector4(0.92f, 1.26f, 6f, -10f) };
                        foreach (var s in shots) { var from = m.Foes[(int)s.z].At(0f) + V(-8f, 0f, 26f); m.Shots.Add(new LightMock.Shot_ { From = s.x, To = s.y, A = from, B = V(36f, s.w, 30f) }); m.Hits.Add(H(s.y, 34f, s.w, 0.55f, 3.14f, 0.02f, 1.6f, 30f)); }
                        for (int k = 0; k <= 4; k++) { var f = m.Foes[k]; var p = f.At(1.72f); float tk = 1.72f + 0.012f * k; m.Knock(f, tk, V(34f, (p.y >= 0f ? 1f : -1f) * 26f, 0f), 18f, 0.45f, 0.9f); m.Hits.Add(H(tk, p.x, p.y, 1.3f, 0f, k == 0 ? 0.13f : 0.004f, k == 0 ? 14f : 3f, 30f)); }
                        Heal(a, 1.76f, 0.45f, true); a.WardFrom = 1.76f; a.WardTo = 4f;
                        m.Glow = t => Mathf.Clamp01(0.2f + 0.15f * shots.Count(s => t >= s.y)) * (t < 1.72f ? 1f : 1f - S(t, 2f, 2.3f));
                        m.Fx = (app, glow) =>
                        {
                            app.VmPips(m.Base(Now), t => t >= 1.72f ? 0 : shots.Count(s => t >= s.y), 1.72f, glow);
                            foreach (var s in shots) app.VmRing(V(34f, s.w, 30f), s.y, 20f, Game.VgGold, glow);
                            app.VmLance(V(46f, 4f, 32f), V(348f, 2f, 32f), 1.72f, glow);
                        };
                        return m;
                    }

                // ---- Fire: Threefold Vow. Three cuts, each leaving a side of a seal on the floor; the third closes it and the seal goes off ----
                case "seal":
                    {
                        m = new LightMock { Len = 2.7f, Look = new V2(90f, -8f), Zoom = 3.4f };
                        m.Body = "h 0 11 9 24,.1 4 16 28,.16 2 17 30,.24 22 -2 24,.3 16 -13 22,.4 14 -14 22,.5 8 -15 28,.6 24 4 24,.72 16 16 22,.86 4 8 44,1 -2 2 58,1.06 -4 1 58,1.14 24 0 16,1.6 24 0 16,2 11 9 24,2.5 11 9 24"
                            + "|b 0 24 26,.1 110 14,.16 128 10,.24 0 -4,.3 -86 -4,.4 -96 4,.5 -124 14,.6 -8 -2,.72 80 -2,.86 40 60,1 0 120,1.06 0 130,1.14 0 -20,1.6 0 -16,2 24 26"
                            + "|y 0 0,.1 36,.16 42,.24 -6,.3 -36,.4 -40,.5 -48,.6 -4,.72 34,.86 8,1.14 0,2 0"
                            + "|w 0 12,.1 34,.24 -10,.3 -30,.5 -36,.66 32,.86 10,1.14 0,1.6 4,2 12|c 0 2,.16 8,.3 4,.5 6,.66 4,.86 0,1.06 -2,1.14 14,1.6 12,2 2"
                            + "|n 0 6,.24 26,.3 22,.5 4,.6 26,.72 18,.86 -6,1.06 -20,1.14 38,1.6 32,2 6|u .9 0,1 12,1.08 12,1.14 0|g .8 0,.9 1,1.6 1,1.8 0"
                            + "|e .17 0,.19 1,.3 1,.36 0,.52 0,.54 1,.66 1,.72 0,1.08 0,1.1 1,1.2 1,1.28 0"
                            + "|R 0 -6 8,.1 -8 10,.24 10 8 4,.3 12 9 0,1.14 14 9 0,1.6 14 9,2 -6 8|L 0 7 -6,.24 8 -7,.5 -8 -9,.6 10 -8 4,.72 12 -8 0,1.14 -10 -9,2 7 -6";
                        m.Base = t => V(6f * S(t, 0.18f, 0.28f) + 6f * S(t, 0.5f, 0.6f) + 8f * S(t, 1.06f, 1.16f), 0f);
                        Shield("0 7 -12 0 -60 1,.24 0 -14 0 -90 1,.54 8 -10 0 -40 1,.9 8 -16 10 -60 1.1,1.14 22 -8 0 -20 1.15,1.6 22 -8 0 -20 1.15,2 7 -12 0 -60 1");
                        Stand(m, 96f, -24f, 118f, 18f, 148f, -36f, 144f, 44f, 62f, 72f);
                        var a = Ally(m, 126f, -6f, 0.25f); var b = Ally(m, -34f, -70f, 0.7f);
                        Vector3 p0 = V(34f, 0f), p1 = V(176f, -76f), p2 = V(176f, 76f), mid = V(130f, 0f);
                        Cuts(m, 0.22f, 0, 2); Cuts(m, 0.58f, 2, 1, 3); Cuts(m, 1.12f, 0, 1);
                        m.Slams.Add(new LightMock.Slam { T = 1.2f, At = mid, R = 82f, Shake = 13f, Stop = 0.14f }); m.Throw(1.2f, mid, 70f, 16f, 26f, 0.55f, 0.8f);
                        for (int k = 0; k < 4; k++) { var p = m.Foes[k].At(1.2f); m.Hits.Add(H(1.215f, p.x, p.y, 1.2f, k * 1.7f, 0.004f, 1.5f, 30f)); }
                        Heal(a, 1.22f, 0.4f, true); for (int i = 0; i < 3; i++) Heal(a, 1.6f + 0.34f * i, 0.08f, false, i == 1);
                        m.Glow = t => 0.25f + 0.7f * S(t, 0.86f, 1.06f) * (1f - S(t, 1.5f, 1.9f));
                        m.Floor = app => app.VmSealFloor(p0, p1, p2, 0.2f, 0.54f, 1.04f, 1.2f);
                        m.Fx = (app, glow) =>
                        {
                            app.VmSealLight(p0, p1, p2, 0.2f, 0.54f, 1.04f, 1.2f, glow);
                            foreach (var v in new[] { p0, p1, p2 }) app.LkShaft(v, 15f, 1.2f, 0.75f, glow);
                            app.LkShaft(mid, 46f, 1.22f, 0.6f, glow);
                        };
                        return m;
                    }

                // ---- Alt: Oathbond. A vow to an ally: your hits heal them, their shots come to your shield, and a second press leaps you to them ----
                case "oathbond":
                    {
                        m = new LightMock { Len = 3.0f, Look = new V2(88f, -42f), Zoom = 3.1f };
                        m.Body = "h 0 11 9 24,.14 8 6 44,.28 6 6 56,.4 18 2 44,.52 16 4 40,.62 6 16 30,.72 22 -2 24,.84 14 -12 22,.96 8 -15 28,1.08 22 4 24,1.2 10 16 22,1.5 11 9 26,1.72 10 12 24,1.86 -2 14 30,2.02 -4 12 44,2.16 14 10 24,2.5 14 10 24,2.8 11 9 24"
                            + "|b 0 24 26,.14 30 60,.28 0 86,.4 -24 20,.52 -24 16,.62 100 12,.72 0 -4,.84 -86 -4,.96 -124 14,1.08 -8 -2,1.2 90 4,1.5 24 20,1.72 60 10,1.86 100 20,2.02 40 30,2.16 10 -6,2.5 10 -4,2.8 24 26"
                            + "|y 0 0,.4 -18,.62 36,.72 -6,.84 -34,.96 -44,1.08 -4,1.2 30,1.5 0,1.86 30,2.02 20,2.16 -8,2.8 0"
                            + "|w 0 12,.4 -10,.62 32,.84 -30,1.08 -8,1.2 30,1.5 12,1.86 34,2.16 -10,2.8 12|c 0 2,.62 8,.96 6,1.2 4,1.72 6,1.82 16,2 2,2.16 14,2.5 10,2.8 2"
                            + "|n 0 6,.28 -8,.4 4,.72 26,.96 4,1.08 26,1.72 14,1.86 30,2.02 10,2.16 34,2.8 6|u 1.84 0,1.98 34,2.1 10,2.16 0"
                            + "|e .68 0,.7 1,.82 1,.9 0,1.02 0,1.04 1,1.14 1,1.2 0"
                            + "|R 0 -6 8,.72 10 8 4,.84 12 9 0,1.72 -6 9,1.86 -16 8,1.98 -10 10 8,2.16 10 10 0,2.8 -6 8|L 0 7 -6,.72 8 -7,1.08 10 -8 4,1.72 12 -8,1.86 -12 -9,1.98 8 -8 10,2.16 -12 -8 0,2.8 7 -6";
                        Vector3 to = V(138f, -66f);
                        m.Base = t => { float run = 6f * S(t, 0.66f, 0.76f) + 6f * S(t, 1.0f, 1.1f), u = S(t, 1.86f, 2.14f); return Vector3.Lerp(V(run, 0f), to, u); };
                        Shield("0 7 -12 0 -60 1,.28 8 -14 16 -70 1,.4 16 -10 10 -30 1.1,.72 0 -15 0 -90 1,1.08 10 -10 0 -40 1,1.72 12 -16 6 -50 1.1,1.86 18 -10 8 -20 1.2,2.02 24 -4 10 0 1.35,2.16 26 -2 2 0 1.45,2.5 26 -2 2 0 1.45,2.8 7 -12 0 -60 1");
                        var a = Ally(m, 160f, -82f, 0.55f); var b = Ally(m, -30f, 66f, 0.8f);
                        Stand(m, 60f, -14f, 64f, 28f, 262f, -128f);
                        var r1 = new LightMock.Foe { Way = new ArenaApp.KtClip("h 0 262 -56 0,1 262 -56 0,1.86 192 -74 0,3 192 -74 0") }; var r2 = new LightMock.Foe { Way = new ArenaApp.KtClip("h 0 232 -152 0,1 232 -152 0,1.86 174 -112 0,3 174 -112 0") }; m.Foes.Add(r1); m.Foes.Add(r2);
                        Cuts(m, 0.74f, 0, 1); Cuts(m, 1.07f, 1, 0);
                        Heal(a, 1.2f, 0.08f); Heal(a, 1.52f, 0.08f);
                        var shots = new[] { new Vector2(0.5f, 0.92f), new Vector2(0.8f, 1.22f), new Vector2(1.1f, 1.52f) };
                        Vector3 gun = m.Foes[2].At(0f) + V(-10f, 4f, 30f), mine = a.Stand + V(0f, 0f, 30f), hit = mine + (gun - mine).normalized * 30f;
                        foreach (var s in shots) { m.Shots.Add(new LightMock.Shot_ { From = s.x, To = s.y, A = gun, B = hit }); m.Hits.Add(new LightMock.Hit { T = s.y, At = hit, Size = 0.6f, Dir = 0.5f, Stop = 0.02f, Shake = 1.2f }); }
                        m.Slams.Add(new LightMock.Slam { T = 2.15f, At = V(150f, -70f), R = 74f, Shake = 11f, Stop = 0.11f });
                        foreach (var f in new[] { r1, r2 }) { var p = f.At(2.15f); Vector3 o = V(p.x - 150f, p.y + 70f).normalized; m.Knock(f, 2.16f, o * 56f, 24f, 0.55f, 0.8f); m.Hits.Add(H(2.17f, p.x, p.y, 1.2f, Mathf.Atan2(o.y, o.x), 0.02f, 4f, 30f)); }
                        Heal(a, 2.18f, 0.25f, true); a.WardFrom = 2.18f; a.WardTo = 4f;
                        m.Glow = t => 0.25f + 0.6f * S(t, 0.14f, 0.28f) * (1f - S(t, 0.5f, 0.7f)) + 0.6f * S(t, 1.8f, 2.0f) * (1f - S(t, 2.4f, 2.8f));
                        m.Fx = (app, glow) =>
                        {
                            Vector3 me = m.Base(Now);
                            app.VmTether(me + V(-2f, -6f, 34f), a.Stand + V(0f, 0f, 30f), 0.34f, 0.12f, 2.12f, glow);
                            app.VmGlyph(a.Stand, 0.46f, 4f, glow);
                            app.VmRing(a.Stand + V(0f, 0f, 2f), 0.46f, 40f, Game.VgGold, glow);
                            foreach (var s in shots) app.LkSpark(hit, m.Base(s.y) + V(14f, -10f, 0f), s.y + 0.02f, 0.3f, 0.9f, glow);
                            foreach (var v in new[] { new Vector3(0.75f, 0f, 0f), new Vector3(0.77f, 1f, 0f), new Vector3(1.08f, 1f, 0f), new Vector3(1.1f, 0f, 0f) }) app.LkSpark(m.Foes[(int)v.y].At(v.x) + V(0f, 0f, 24f), a.Stand, v.x, 0.44f, 0.9f, glow);
                            app.LkStreak(t => m.Base(t), 1.86f, 2.16f, glow);
                            app.VmBubble(a.Stand, 2.18f, 4f, glow);
                        };
                        return m;
                    }

                // ---- Alt: Intercede. Trade places with an ally in a flash: you arrive with the shield up, they land safe behind it ----
                case "intercede":
                    {
                        m = new LightMock { Len = 2.8f, Look = new V2(84f, -18f), Zoom = 3.3f };
                        m.Body = "h 0 11 9 24,.2 6 6 40,.34 2 4 58,.5 2 4 58,.54 4 10 30,.62 10 14 28,1.2 8 14 28,1.34 4 17 30,1.48 22 -4 24,1.62 16 -14 22,1.8 8 -14 28,1.94 22 4 24,2.1 14 16 22,2.4 11 9 24,2.8 11 9 24"
                            + "|b 0 24 26,.2 20 60,.34 0 100,.5 0 100,.54 80 20,.62 90 14,1.2 90 14,1.34 120 14,1.48 0 -4,1.62 -86 -4,1.8 -120 12,1.94 -8 -2,2.1 90 4,2.4 24 26"
                            + "|y 0 0,.54 -6,1.2 -6,1.34 40,1.48 -6,1.62 -36,1.8 -44,1.94 -4,2.1 30,2.4 0|w 0 12,.54 -6,1.34 36,1.62 -30,1.94 -8,2.1 30,2.4 12"
                            + "|c 0 2,.34 -2,.5 2,.54 16,.62 12,1.2 12,1.48 8,2.4 2|n 0 6,.34 -14,.54 22,.62 20,1.2 18,1.34 4,1.48 26,1.94 24,2.4 6"
                            + "|e 1.42 0,1.44 1,1.6 1,1.7 0,1.86 0,1.88 1,2 1,2.08 0|u .46 0,.52 18,.6 0"
                            + "|R 0 -6 8,.54 -14 10,1.2 -14 10,1.48 10 8 4,2.4 -6 8|L 0 7 -6,.54 12 -8,1.2 12 -8,1.34 14 -8,1.8 10 -8,2.4 7 -6";
                        Vector3 spot = V(150f, -30f);
                        m.Base = t => t < 0.48f ? V(0f, 0f) : spot;
                        Shield("0 7 -12 0 -60 1,.34 4 -8 40 -30 1.1,.48 6 -8 30 -20 1.2,.54 24 -2 4 0 1.4,1.2 24 -2 4 0 1.4,1.3 32 0 4 0 1.5,1.48 6 -14 0 -70 1,1.8 6 -14 0 -70 1,2.4 7 -12 0 -60 1");
                        var a = Ally(m, 150f, -30f, 0.3f); var b = Ally(m, -30f, -74f, 0.75f);
                        a.Moves = t => t < 0.48f ? spot : Vector3.Lerp(V(0f, 0f), V(-34f, 26f), S(t, 0.9f, 1.8f));
                        Stand(m, 188f, -52f, 196f, -6f, 168f, 20f, 268f, -68f, 262f, 30f);
                        Heal(a, 0.34f, -0.1f, false, false); a.WardFrom = 0.52f; a.WardTo = 4f; Heal(a, 0.6f, 0.2f, true);
                        var gun1 = m.Foes[3].At(0f) + V(-10f, 0f, 30f); var gun2 = m.Foes[4].At(0f) + V(-10f, 0f, 30f);
                        m.Shots.Add(new LightMock.Shot_ { From = 0.02f, To = 0.34f, A = gun1, B = spot + V(6f, -4f, 30f) }); m.Hits.Add(new LightMock.Hit { T = 0.34f, At = spot + V(6f, -4f, 30f), Size = 0.8f, Dir = 3.14f, Stop = 0.03f, Shake = 2.5f });
                        var sh = new[] { new Vector3(0.4f, 0.7f, 0f), new Vector3(0.56f, 0.86f, 1f), new Vector3(0.76f, 1.06f, 0f), new Vector3(0.92f, 1.2f, 1f) };
                        foreach (var s in sh) { Vector3 g0 = s.z < 0.5f ? gun1 : gun2, mine = spot + V(0f, 0f, 30f), at = mine + (g0 - mine).normalized * 32f; m.Shots.Add(new LightMock.Shot_ { From = s.x, To = s.y, A = g0, B = at }); m.Hits.Add(new LightMock.Hit { T = s.y, At = at, Size = 0.65f, Dir = 3.14f, Stop = 0.02f, Shake = 1.5f }); }
                        m.Slams.Add(new LightMock.Slam { T = 1.3f, At = spot + V(16f, 0f), R = 70f, Shake = 10f, Stop = 0.1f });
                        for (int k = 0; k < 3; k++) { var f = m.Foes[k]; var p = f.At(1.3f); Vector3 o = V(p.x - spot.x, p.y - spot.y).normalized; m.Knock(f, 1.3f, o * 30f, 12f, 0.4f, 0.6f); m.Hits.Add(H(1.31f, p.x, p.y, 1.1f, Mathf.Atan2(o.y, o.x), 0.006f, 2f, 30f)); }
                        m.Hits.Add(H(1.48f, 196f, -52f, 0.9f, 1.2f, 0.02f, 2.2f, 30f)); m.Hits.Add(H(1.94f, 204f, 2f, 0.9f, -1.2f, 0.02f, 2.2f, 30f));
                        foreach (var p in new[] { new Vector2(1.48f, 0f), new Vector2(1.94f, 1f) }) m.Foes[(int)p.y].Struck.Add(p.x);
                        m.Glow = t => 0.25f + 0.75f * S(t, 0.2f, 0.4f) * (1f - S(t, 0.7f, 1f));
                        m.Fx = (app, glow) =>
                        {
                            app.LkShaft(V(0f, 0f), 26f, 0.44f, 0.55f, glow); app.LkShaft(spot, 26f, 0.44f, 0.55f, glow);
                            app.VmSwap(V(0f, 0f, 26f), spot + V(0f, 0f, 26f), 0.44f, 0.64f, glow);
                            app.VmBubble(a.Moves(Now), 0.52f, 4f, glow);
                            app.LkStreak(t => a.Moves(t), 0.9f, 1.8f, glow);
                            app.VmGuardArc(spot, 0f, 0.54f, 1.3f, glow);
                        };
                        return m;
                    }

                // ---- Alt: Rampart. The shield slammed into the floor as a wall of light; you fight on with the sword in both hands, and a second press bursts it ----
                case "rampart":
                    {
                        m = new LightMock { Len = 3.2f, Look = new V2(70f, -4f), Zoom = 3.0f };
                        m.Body = "h 0 11 9 24,.2 8 12 36,.4 4 14 46,.55 6 14 30,.62 10 12 26,.8 8 14 30,1.2 -2 2 54,1.3 -4 1 56,1.38 22 -6 20,1.6 16 -12 24,1.78 -2 2 54,1.9 22 8 20,2.1 12 10 24,2.3 4 6 34,2.45 8 10 28,2.8 11 9 24,3.2 11 9 24"
                            + "|b 0 24 26,.2 40 40,.4 60 40,.55 90 10,.8 80 16,1.2 0 90,1.3 -20 96,1.38 -30 -14,1.6 -60 -6,1.78 10 96,1.9 30 -14,2.1 40 10,2.45 24 30,3.2 24 26"
                            + "|y 0 0,.4 -20,.55 16,.8 0,1.2 -24,1.38 -40,1.6 -30,1.78 24,1.9 40,2.1 20,2.3 0|w 0 12,.4 -20,.55 24,.8 10,1.38 -30,1.9 36,2.3 12"
                            + "|c 0 2,.4 0,.55 16,.8 8,1.38 12,1.9 12,2.3 2,3.2 2|n 0 6,.4 -14,.55 34,.8 14,1.2 -12,1.38 30,1.78 -10,1.9 30,2.3 6"
                            + "|u .3 0,.45 14,.55 0|g .55 0,.7 1,2.1 1,2.3 0|e 1.34 0,1.36 1,1.5 0,1.86 0,1.88 1,2 0"
                            + "|R 0 -6 8,.55 14 9 0,.9 6 9,1.38 14 9,2.3 -6 8|L 0 7 -6,.55 -12 -9 0,.9 -6 -8,1.9 -8 -9,2.3 7 -6";
                        m.Base = t => V(8f * S(t, 0.45f, 0.58f), 0f);
                        Shield("0 7 -12 0 -60 1,.2 6 -12 26 -30 1.2,.4 10 -8 46 -10 1.35,.55 76 -4 0 0 1.5,2.5 22 -10 4 -10 1.2,2.8 10 -12 0 -50 1.05,3.2 7 -12 0 -60 1");
                        ShAway = t => t >= 0.55f && t < 2.5f;
                        Stand(m, 152f, -26f, 160f, 30f, 186f, 4f);
                        var f1 = new LightMock.Foe { Way = new ArenaApp.KtClip("h 0 92 -130 0,.4 92 -130 0,.85 22 -108 0,1.3 36 -58 0,3.4 36 -58 0") }; var f2 = new LightMock.Foe { Way = new ArenaApp.KtClip("h 0 86 130 0,.9 86 130 0,1.35 24 108 0,1.75 36 60 0,3.4 36 60 0") }; m.Foes.Add(f1); m.Foes.Add(f2);
                        for (int k = 0; k < 3; k++) m.Foes[k].Type = EnemyType.Grunt;
                        var a = Ally(m, -30f, -46f, 0.3f); var b = Ally(m, -22f, 48f, 0.45f);
                        for (int i = 0; i < 4; i++) { Heal(a, 0.8f + 0.4f * i, 0.09f, false, true); Heal(b, 1.0f + 0.4f * i, 0.09f, false, true); }
                        var shots = new[] { new Vector4(0.5f, 0.86f, 0f, -24f), new Vector4(0.72f, 1.1f, 1f, 34f), new Vector4(0.95f, 1.32f, 2f, 6f), new Vector4(1.18f, 1.56f, 0f, -48f), new Vector4(1.4f, 1.78f, 1f, 52f), new Vector4(1.62f, 2.0f, 2f, -8f) };
                        foreach (var s in shots) { var from = m.Foes[(int)s.z].At(0f) + V(-10f, 0f, 30f); float th = Mathf.Asin(s.w / WallR); var at = V(WallR * Mathf.Cos(th) + 4f, s.w, 30f); m.Shots.Add(new LightMock.Shot_ { From = s.x, To = s.y, A = from, B = at }); m.Hits.Add(new LightMock.Hit { T = s.y, At = at, Size = 0.6f, Dir = 3.14f, Stop = 0.012f, Shake = 1.4f }); }
                        m.Slams.Add(new LightMock.Slam { T = 0.56f, At = V(WallR, 0f), R = 52f, Shake = 10f, Stop = 0.1f });
                        Cuts(m, 1.37f, 3); m.Knock(f1, 1.37f, V(10f, -40f), 12f, 0.4f, 0.6f); Cuts(m, 1.89f, 4); m.Knock(f2, 1.89f, V(10f, 40f), 12f, 0.4f, 0.6f);
                        for (int k = 0; k < 3; k++) { var f = m.Foes[k]; var p = f.At(2.28f); m.Knock(f, 2.3f + 0.02f * k, V(44f, (p.y - 0f) * 0.5f, 0f), 16f, 0.45f, 0.7f); m.Hits.Add(H(2.31f + 0.02f * k, p.x, p.y, 1.1f, 0f, 0.008f, 3f, 30f)); }
                        m.Slams.Add(new LightMock.Slam { T = 2.26f, At = V(WallR, 0f), R = 90f, Shake = 9f, Stop = 0.07f });
                        m.Hits.Add(H(2.5f, 30f, -10f, 0.55f, 3.14f, 0.04f, 3f, 28f));
                        m.Glow = t => 0.25f + 0.5f * S(t, 1.1f, 1.3f) * (1f - S(t, 2f, 2.4f));
                        m.Fx = (app, glow) =>
                        {
                            float now = Now;
                            if (now >= 0.55f && now < 2.28f) app.VmPlanted(V(WallR, 0f), now - 0.55f, glow);
                            app.VmWall(WallR, 1.3f, 0.56f, 2.28f, shots.Where(s => now >= s.y && now - s.y < 0.3f).Select(s => new Vector2(s.w, now - s.y)).ToList(), glow);
                            app.VmShards(V(WallR, 0f, 20f), 2.26f, glow);
                            app.VmThrown(new[] { new Vector4(WallR, 0f, 24f, 2.3f), new Vector4(20f, -10f, 28f, 2.5f) }, 2.3f, 2.5f, glow);
                        };
                        return m;
                    }

                // ---- Switch: Slam and Snap. To Sanctuary the shield slams down (shots pop, foes are shoved); back to Valor it is flung out and snaps home ----
                case "plant":
                    {
                        m = new LightMock { Len = 3.4f, Look = new V2(80f, -6f), Zoom = 3.25f };
                        m.Body = "h 0 11 9 24,.1 4 16 28,.16 2 17 30,.24 22 -2 24,.3 16 -13 22,.45 11 9 24,.62 6 14 30,.78 6 14 34,.9 10 14 22,1.2 8 12 28,1.36 32 6 30,1.48 8 12 28,2.1 8 12 28,2.26 -4 14 30,2.4 4 16 26,2.9 8 16 28,3.3 11 9 24"
                            + "|b 0 24 26,.1 110 14,.16 128 10,.24 0 -4,.3 -86 -4,.45 24 26,.62 40 40,.9 70 10,1.2 10 6,1.36 0 0,1.48 10 6,2.26 60 30,2.4 80 20,2.9 40 30,3.3 24 26"
                            + "|y 0 0,.1 36,.16 42,.24 -6,.3 -36,.45 0,1.2 -8,1.36 6,2.1 -8,2.26 40,2.4 -30,2.9 -8,3.3 0"
                            + "|w 0 12,.1 34,.24 -10,.3 -30,.45 12,2.26 34,2.4 -24,2.9 -6,3.3 12|c 0 2,.62 -2,.78 0,.9 18,1.2 10,2.26 6,2.4 12,2.9 4,3.3 2"
                            + "|n 0 6,.24 26,.45 8,.62 -10,.78 -14,.9 30,1.2 14,2.26 -8,2.4 30,2.9 8,3.3 6|e .17 0,.19 1,.3 1,.36 0,1.34 0,1.36 1,1.46 0"
                            + "|R 0 -6 8,.24 10 8 4,.3 12 9 0,.9 14 10 0,2.26 -4 10,2.4 14 9 0,3.3 -6 8|L 0 7 -6,.24 8 -7,.9 -10 -9,2.4 -10 -8,3.3 7 -6";
                        m.Base = t => V(6f * S(t, 0.18f, 0.28f) + 4f * S(t, 0.86f, 0.92f) + 4f * S(t, 2.36f, 2.44f), 0f);
                        Shield("0 7 -12 0 -60 1,.1 4 -16 2 -70 1,.3 4 -12 0 -60 1,.5 10 -10 6 -30 1.1,.78 14 -4 36 0 1.35,.9 24 0 -6 0 1.5,1.2 24 -4 4 0 1.35,2.1 24 -4 4 0 1.35,2.26 8 -16 6 -60 1.1,2.38 30 -6 6 0 1.2,2.9 26 -8 4 -10 1.2,3.1 8 -14 0 -60 1,3.4 7 -12 0 -60 1");
                        ShAway = t => t >= 2.4f && t < 2.9f;
                        StanceAt = t => t >= 0.6f && t < 2.2f ? 1 : 0;
                        Stand(m, 66f, -18f, 70f, 22f, 124f, -34f, 152f, 28f, 190f, -4f);
                        var a = Ally(m, -30f, -60f, 0.6f); var b = Ally(m, -36f, 60f, 0.8f);
                        Cuts(m, 0.22f, 0, 1);
                        foreach (int k in new[] { 3, 4 }) { var from = m.Foes[k].At(0f) + V(-8f, 0f, 30f); var at = V(72f, k == 3 ? 20f : -12f, 30f); m.Shots.Add(new LightMock.Shot_ { From = 0.5f, To = 0.92f, A = from, B = at }); m.Hits.Add(new LightMock.Hit { T = 0.92f, At = at, Size = 0.8f, Dir = 3.14f, Stop = 0f, Shake = 1f }); }
                        m.Slams.Add(new LightMock.Slam { T = 0.9f, At = V(30f, 0f), R = 92f, Shake = 12f, Stop = 0.1f });
                        for (int k = 0; k < 4; k++) { var f = m.Foes[k]; var p = f.At(0.91f); var o = V(p.x - 30f, p.y).normalized; m.Knock(f, 0.91f + 0.004f * k, o * (k < 2 ? 46f : 18f), 12f, 0.4f, 0.5f); m.Hits.Add(H(0.915f + 0.004f * k, p.x, p.y, 1f, Mathf.Atan2(o.y, o.x), 0.003f, 2f, 30f)); }
                        foreach (var s in new[] { new Vector3(1.0f, 1.3f, 3f), new Vector3(1.32f, 1.62f, 4f), new Vector3(1.62f, 1.94f, 2f) }) { var from = m.Foes[(int)s.z].At(s.x) + V(-8f, 0f, 30f); var at = V(36f, from.y > 0f ? 6f : -8f, 30f); m.Shots.Add(new LightMock.Shot_ { From = s.x, To = s.y, A = from, B = at }); m.Hits.Add(new LightMock.Hit { T = s.y, At = at, Size = 0.6f, Dir = 3.14f, Stop = 0.012f, Shake = 1.4f }); }
                        { var p = m.Foes[0].At(1.36f); m.Knock(m.Foes[0], 1.36f, V(10f, 0f), 3f, 0.25f, 0f); m.Hits.Add(H(1.36f, p.x - 7f, p.y, 0.85f, 0f, 0.02f, 2f, 30f)); }
                        var path = new[] { new Vector4(32f, -6f, 30f, 2.4f), new Vector4(200f, -8f, 30f, 2.63f), new Vector4(26f, -8f, 30f, 2.9f) };
                        for (int k = 0; k < 5; k++) { var f = m.Foes[k]; var p = f.At(2.4f); float hit = 2.41f + 0.21f * Mathf.Clamp01((p.x - 30f) / 170f); m.Knock(f, hit, V(16f, (p.y >= -6f ? 1f : -1f) * 24f, 0f), 14f, 0.4f, 0.5f); m.Hits.Add(H(hit + 0.002f, p.x, p.y, 1.1f, 0f, 0.008f, 3f, 30f)); }
                        m.Hits.Add(H(2.9f, 30f, -10f, 0.55f, 3.14f, 0.04f, 3f, 28f));
                        m.Glow = t => 0.25f + 0.6f * S(t, 0.6f, 0.9f) * (1f - S(t, 1.1f, 1.3f)) + 0.5f * S(t, 2.2f, 2.4f) * (1f - S(t, 2.8f, 3f));
                        m.Floor = app => app.VmStanceRing(m.Base(Now));
                        m.Fx = (app, glow) =>
                        {
                            app.VmRing(m.Base(Now) + V(0f, 0f, 36f), 0.6f, 34f, Game.VgJade, glow);
                            app.VmRing(m.Base(Now) + V(0f, 0f, 36f), 2.2f, 34f, Game.VgGold, glow);
                            app.VmWave(V(30f, 0f, 2f), 0.9f, 110f, Game.VgJade, glow);
                            app.VmThrown(path, 2.4f, 2.9f, glow);
                        };
                        return m;
                    }

                // ---- Switch: Vault. To Sanctuary you leap to the hurt ally, shield first; back to Valor you leap at your aim, sword first ----
                case "vault":
                    {
                        m = new LightMock { Len = 3.3f, Look = new V2(96f, -72f), Zoom = 2.75f };
                        m.Body = "h 0 11 9 24,.1 4 16 28,.16 2 17 30,.24 22 -2 24,.3 16 -13 22,.5 11 9 24,.66 0 14 30,.88 8 14 30,1.06 10 12 26,2.0 8 12 28,2.16 -4 6 40,2.32 2 4 50,2.5 22 0 16,2.76 22 0 16,3.0 11 9 24"
                            + "|b 0 24 26,.1 110 14,.16 128 10,.24 0 -4,.3 -86 -4,.5 24 26,.66 80 30,1.06 70 20,2.0 20 40,2.16 0 100,2.32 0 110,2.5 0 -14,2.76 0 -10,3.0 24 26"
                            + "|y 0 0,.1 36,.16 42,.24 -6,.3 -36,.5 -50,.9 -58,1.06 -32,2.0 -32,2.16 30,2.5 0,3.3 0"
                            + "|w 0 12,.1 34,.24 -10,.3 -30,.5 0,2.16 20,2.5 -20,3.0 10"
                            + "|c 0 2,.66 16,.88 4,1.06 18,1.4 8,2.1 16,2.32 0,2.5 20,2.9 6|n 0 6,.24 26,.66 20,.88 28,1.06 10,2.16 -10,2.5 38,3.0 6"
                            + "|u .64 0,.86 42,1.06 0,2.14 0,2.32 48,2.5 0|e .17 0,.19 1,.3 1,.36 0,2.28 0,2.3 1,2.7 1,2.8 0"
                            + "|R 0 -6 8,.3 12 9 0,.66 -6 9,.88 10 8 10,1.06 14 9 0,2.16 -6 9,2.32 6 8 12,2.5 14 9 0,3.0 -6 8|L 0 7 -6,.66 12 -8,.88 -4 -8 10,1.06 -10 -8 0,2.32 -8 -8 10,2.5 -10 -10 0,3.0 7 -6";
                        Vector3 cover = StageOn ? V(134f, -62f) : V(92f, -130f), dive = V(172f, -2f), off = StageOn && StageOut ? V(6f, 0f) : cover;  // (on the shared stage the ally is nearer, and the way back starts at home)
                        m.Base = t => t < 2.14f ? Vector3.Lerp(V(6f * S(t, 0.18f, 0.28f), 0f), cover, S(t, 0.66f, 1.04f)) : Vector3.Lerp(off, dive, S(t, 2.18f, 2.48f));
                        Shield("0 7 -12 0 -60 1,.1 4 -16 2 -70 1,.3 4 -12 0 -60 1,.6 -2 -18 6 -70 1.1,.74 11 -21 8 -60 1.35,.9 11 -21 6 -60 1.35,1.1 20 -14 4 -32 1.35,2.0 20 -14 4 -32 1.35,2.16 6 -16 10 -60 1.1,2.5 14 -14 0 -50 1.05,3.3 7 -12 0 -60 1");
                        StanceAt = t => t >= 0.56f && t < 2.1f ? 1 : 0;
                        Stand(m, 64f, -16f, 70f, 22f, cover.x + 66f, cover.y - 46f, 214f, -28f, 226f, 18f, 196f, 46f);
                        var a = Ally(m, cover.x - 30f, cover.y - 6f, 0.34f); var b = Ally(m, -40f, 60f, 0.8f);
                        Cuts(m, 0.22f, 0, 1);
                        Vector3 gun = m.Foes[2].At(0f) + V(-10f, 4f, 30f);
                        m.Shots.Add(new LightMock.Shot_ { From = 0.1f, To = 0.66f, A = gun, B = a.Stand + V(12f, -4f, 30f) }); m.Hits.Add(new LightMock.Hit { T = 0.66f, At = a.Stand + V(12f, -4f, 30f), Size = 0.6f, Dir = 0.5f, Stop = 0f, Shake = 1f }); Heal(a, 0.66f, -0.1f, false, false);
                        foreach (var s in new[] { new Vector2(0.86f, 1.24f), new Vector2(1.2f, 1.56f), new Vector2(1.55f, 1.9f) }) { var at = cover + V(28f, -20f, 30f); m.Shots.Add(new LightMock.Shot_ { From = s.x, To = s.y, A = gun, B = at }); m.Hits.Add(new LightMock.Hit { T = s.y, At = at, Size = 0.6f, Dir = 0.5f, Stop = 0.012f, Shake = 1.4f }); }
                        m.Slams.Add(new LightMock.Slam { T = 1.05f, At = cover, R = 44f, Shake = 8f, Stop = 0.08f });
                        Heal(a, 1.06f, 0.42f, true); a.WardFrom = 1.06f; a.WardTo = 4f;
                        m.Slams.Add(new LightMock.Slam { T = 2.5f, At = V(196f, 4f), R = 80f, Shake = 13f, Stop = 0.12f });
                        m.Throw(2.5f, V(196f, 4f), 72f, 44f, 24f, 0.55f, 0.6f);
                        for (int k = 3; k < 6; k++) { var p = m.Foes[k].At(2.49f); m.Hits.Add(H(2.515f, p.x, p.y, 1.15f, k * 1.7f, 0.004f, 2f, 30f)); }
                        m.Glow = t => 0.25f + 0.5f * S(t, 0.6f, 0.8f) * (1f - S(t, 1.1f, 1.3f)) + 0.7f * S(t, 2.16f, 2.32f) * (1f - S(t, 2.7f, 3f));
                        m.Floor = app => app.VmStanceRing(m.Base(Now));
                        m.Fx = (app, glow) =>
                        {
                            app.VmRing(m.Base(Now) + V(0f, 0f, 36f), 0.56f, 34f, Game.VgJade, glow);
                            app.VmRing(m.Base(Now) + V(0f, 0f, 36f), 2.1f, 34f, Game.VgGold, glow);
                            app.LkStreak(t => m.Base(t), 0.66f, 1.04f, glow); app.LkStreak(t => m.Base(t), 2.18f, 2.48f, glow);
                            app.VmWave(cover + V(0f, 0f, 2f), 1.05f, 56f, Game.VgJade, glow);
                            app.VmWave(V(196f, 4f, 2f), 2.5f, 96f, Game.VgGold, glow);
                            app.LkShaft(V(196f, 4f), 26f, 2.5f, 0.5f, glow);
                            app.VmBubble(a.Stand, 1.06f, 4f, glow);
                        };
                        return m;
                    }

                // ---- Switch: Cash In. Each switch spends Faith: to Sanctuary a wave that heals and wards, to Valor a beam from the sword ----
                case "cash":
                    {
                        m = new LightMock { Len = 3.6f, Look = new V2(86f, -4f), Zoom = 3.0f };
                        m.Body = "h 0 11 9 24,.1 4 16 28,.16 2 17 30,.24 22 -2 24,.3 16 -13 22,.38 14 -14 22,.46 8 -15 28,.54 22 4 24,.62 14 17 22,.72 4 8 44,.82 -2 2 58,.9 22 0 18,1.02 10 10 30,1.12 4 10 50,1.34 8 12 28,2.7 8 12 28,2.86 -4 12 30,2.96 -8 10 34,3.04 40 5 32,3.36 39 5 32,3.6 11 9 24"
                            + "|b 0 24 26,.1 110 14,.16 128 10,.24 0 -4,.3 -86 -4,.38 -96 4,.46 -124 14,.54 -8 -2,.62 84 -2,.72 40 60,.82 0 105,.9 0 -14,1.02 0 0,1.12 0 90,1.34 30 20,2.7 30 20,2.96 4 6,3.04 0 0,3.36 0 0,3.6 24 26"
                            + "|y 0 0,.1 36,.16 42,.24 -6,.3 -36,.38 -40,.46 -48,.54 -4,.62 34,.72 10,.9 0,2.7 0,2.86 -36,2.96 -40,3.04 22,3.36 18,3.6 0"
                            + "|w 0 12,.1 34,.24 -10,.3 -30,.46 -36,.6 32,.72 10,.9 8,1.34 10,2.96 -22,3.04 22,3.6 10|c 0 2,.16 8,.3 4,.46 6,.6 4,.82 0,.9 16,1.12 0,1.34 10,2.7 10,3.04 12,3.6 2"
                            + "|n 0 6,.24 26,.3 22,.46 4,.54 26,.62 18,.82 -8,.9 36,1.12 -10,1.34 12,2.96 4,3.04 32,3.36 28,3.6 6|e .17 0,.19 1,.3 1,.36 0,.47 0,.49 1,.6 1,.66 0,.84 0,.86 1,.98 0,3.02 0,3.04 1,3.36 1,3.46 0"
                            + "|R 0 -6 8,.24 10 8 4,.3 12 9 0,.9 14 9 0,2.86 -14 9,3.04 -18 9 0,3.6 -6 8|L 0 7 -6,.24 8 -7,.46 -8 -9,.54 10 -8 4,.9 -10 -9,2.96 10 -7,3.04 20 -7 0,3.6 7 -6";
                        m.Base = t => V(6f * S(t, 0.16f, 0.28f) + 6f * S(t, 0.46f, 0.58f) + 8f * S(t, 0.84f, 0.92f) + 8f * S(t, 3.02f, 3.1f), 0f);
                        Shield("0 7 -12 0 -60 1,.1 4 -16 2 -70 1,.24 -2 -14 0 -90 1,.3 4 -12 0 -60 1,.46 10 -9 0 -40 1,.54 6 -14 0 -80 1,.9 16 -10 4 -30 1.1,1.1 12 -6 30 0 1.3,1.34 24 -5 4 0 1.3,2.7 24 -5 4 0 1.35,2.9 18 -18 4 -45 1.15,3.36 18 -18 4 -45 1.15,3.6 7 -12 0 -60 1");
                        StanceAt = t => t >= 1.06f && t < 2.86f ? 1 : 0;
                        Stand(m, 66f, -18f, 70f, 22f, 168f, -24f, 186f, 14f, 222f, -6f);
                        var a = Ally(m, -46f, -68f, 0.3f); var b = Ally(m, -36f, 66f, 0.4f);
                        Cuts(m, 0.22f, 0, 1); Cuts(m, 0.55f, 1, 0); Cuts(m, 0.9f, 0, 1);
                        var shots = new[] { new Vector2(1.5f, 2f), new Vector2(1.72f, 3f), new Vector2(1.94f, 4f), new Vector2(2.16f, 2f), new Vector2(2.38f, 3f), new Vector2(2.6f, 4f) };
                        foreach (var s in shots) { var from = m.Foes[(int)s.y].At(0f) + V(-8f, 0f, 30f); var at = V(38f, from.y > 0f ? 7f : -9f, 30f); m.Shots.Add(new LightMock.Shot_ { From = s.x - 0.32f, To = s.x, A = from, B = at }); m.Hits.Add(new LightMock.Hit { T = s.x, At = at, Size = 0.6f, Dir = 3.14f, Stop = 0.012f, Shake = 1.4f }); }
                        Func<float, int> faith = t => t < 1.1f ? (t >= 0.9f ? 6 : t >= 0.55f ? 4 : t >= 0.22f ? 2 : 0) : t < 3.04f ? shots.Count(s => t >= s.x) : 0;
                        Heal(a, 1.3f, 0.45f, true); Heal(b, 1.3f, 0.42f, true); a.WardFrom = b.WardFrom = 1.3f; a.WardTo = b.WardTo = 4f;
                        for (int k = 0; k < 5; k++) { var f = m.Foes[k]; var p = f.At(3.04f); float tk = 3.05f + 0.012f * k; m.Knock(f, tk, V(34f, (p.y >= 0f ? 1f : -1f) * 26f, 0f), 18f, 0.45f, 0.9f); m.Hits.Add(H(tk, p.x, p.y, 1.3f, 0f, k == 0 ? 0.12f : 0.004f, k == 0 ? 13f : 3f, 30f)); }
                        m.Glow = t => 0.25f + 0.7f * S(t, 1.0f, 1.12f) * (1f - S(t, 1.3f, 1.5f)) + 0.7f * S(t, 2.7f, 3.02f) * (1f - S(t, 3.3f, 3.5f));
                        m.Floor = app => app.VmStanceRing(m.Base(Now));
                        m.Fx = (app, glow) =>
                        {
                            app.VmRing(m.Base(Now) + V(0f, 0f, 36f), 1.06f, 34f, Game.VgJade, glow);
                            app.VmRing(m.Base(Now) + V(0f, 0f, 36f), 2.86f, 34f, Game.VgGold, glow);
                            app.VmPips(m.Base(Now), faith, 1.1f, glow, 6);
                            app.VmWave(m.Base(1.12f) + V(0f, 0f, 2f), 1.12f, 130f, Game.VgJade, glow);
                            foreach (var p in new[] { a.Stand, b.Stand }) app.LkSpark(m.Base(1.1f) + V(0f, 0f, 80f), p, 1.1f, 0.2f, 1.2f, glow);
                            app.VmBubble(a.Stand, 1.3f, 4f, glow); app.VmBubble(b.Stand, 1.3f, 4f, glow);
                            app.VmLance(V(46f, 4f, 32f), V(330f, 2f, 32f), 3.04f, glow);
                        };
                        return m;
                    }

                // ---- Valor link: Rising Cut. From the floor up: what it hits goes into the air ----
                case "rising":
                    {
                        m = new LightMock { Len = 1.45f, Look = new V2(58f, -4f), Zoom = 3.8f };
                        m.Body = "h 0 11 9 24,.2 -6 16 10,.3 -8 17 8,.42 24 4 30,.52 16 -4 56,.62 6 -8 60,.95 6 -8 58,1.25 11 9 24"
                            + "|b 0 24 26,.2 130 -30,.3 140 -34,.42 0 30,.52 -30 80,.62 -50 100,.95 -50 98,1.25 24 26"
                            + "|y 0 0,.3 40,.42 -6,.52 -24,.62 -30,.95 -28,1.25 0|w 0 12,.3 30,.42 -10,.62 -26,1.25 12"
                            + "|c 0 2,.3 18,.42 4,.62 -4,.95 0,1.25 2|n 0 6,.3 22,.42 14,.62 -8,.95 -6,1.25 6|e .3 0,.34 1,.62 1,.74 0"
                            + "|R 0 -6 8,.3 -8 10,.42 12 9 0,1.25 -6 8|L 0 7 -6,.3 8 -7,.42 -8 -8,1.25 7 -6";
                        m.Base = t => V(9f * S(t, 0.3f, 0.42f), 0f);
                        Shield("0 7 -12 0 -60 1,.3 6 -16 4 -70 1.05,.42 4 -18 0 -90 1,.62 6 -16 0 -80 1,1.45 7 -12 0 -60 1");
                        Stand(m, 60f, -14f, 68f, 20f, 124f, -36f, 130f, 30f);
                        for (int k = 0; k < 2; k++) { var f = m.Foes[k]; var p = f.At(0.4f); float tk = 0.4f + 0.02f * k; m.Knock(f, tk, V(12f, p.y * 0.2f, 0f), 54f, 0.75f, 0.2f); m.Hits.Add(H(tk, p.x - 6f, p.y, 1.25f, -1.4f, 0.05f, 5f, 34f)); }
                        m.Fx = (app, glow) => { app.VmWave(V(52f, 0f, 2f), 0.4f, 44f, Game.VgGold, glow); };
                        return m;
                    }

                // ---- Valor link: Triple Thrust. Three fast points, the last one a long one ----
                case "flurry":
                    {
                        m = new LightMock { Len = 1.4f, Look = new V2(76f, 4f), Zoom = 3.6f };
                        m.Body = "h 0 11 9 24,.16 -4 11 30,.26 34 5 30,.36 0 12 30,.46 34 3 32,.54 -6 13 32,.68 44 4 28,.92 40 4 28,1.2 11 9 24"
                            + "|b 0 24 26,.16 6 4,.26 0 0,.36 6 4,.46 -2 0,.54 6 4,.68 0 -4,.92 0 -4,1.2 24 26"
                            + "|y 0 0,.16 -20,.26 14,.36 -18,.46 14,.54 -30,.68 24,.92 20,1.2 0|w 0 12,.16 -14,.26 14,.36 -14,.46 14,.54 -22,.68 22,1.2 12"
                            + "|c 0 2,.16 8,.26 10,.54 6,.68 16,.92 14,1.2 2|n 0 6,.16 10,.26 24,.36 14,.46 24,.54 8,.68 38,.92 32,1.2 6"
                            + "|e .22 0,.24 1,.3 0,.42 0,.44 1,.5 0,.64 0,.66 1,.82 0"
                            + "|R 0 -6 8,.26 8 9 4,.46 12 9 0,.68 20 9 0,1.2 -6 8|L 0 7 -6,.68 -14 -8,1.2 7 -6";
                        m.Base = t => V(4f * S(t, 0.2f, 0.26f) + 4f * S(t, 0.4f, 0.46f) + 12f * S(t, 0.6f, 0.68f), 0f);
                        Shield("0 7 -12 0 -60 1,.16 16 -12 4 -30 1.15,.92 18 -12 4 -30 1.15,1.4 7 -12 0 -60 1");
                        Stand(m, 72f, 2f, 108f, -6f, 144f, 6f, 92f, 48f);
                        float[] at = { 0.26f, 0.46f, 0.68f };
                        for (int i = 0; i < 3; i++) for (int k = 0; k <= i; k++) { var f = m.Foes[k]; var p = f.At(at[i]); float tk = at[i] + 0.008f * k; m.Knock(f, tk, V(i == 2 ? 24f : 5f, 0f, 0f), i == 2 ? 10f : 2f, i == 2 ? 0.35f : 0.16f, i == 2 ? 0.5f : 0f); m.Hits.Add(H(tk, p.x - 7f, p.y, i == 2 ? 1.2f : 0.8f, 0f, k == 0 ? (i == 2 ? 0.07f : 0.025f) : 0.002f, k == 0 ? (i == 2 ? 6f : 2f) : 1f, 30f)); }
                        m.Fx = (app, glow) => { app.VmStab(V(30f, 4f, 30f), V(92f, 3f, 30f), 0.26f, glow); app.VmStab(V(34f, 3f, 32f), V(126f, -3f, 32f), 0.46f, glow); app.VmStab(V(38f, 4f, 29f), V(184f, 5f, 29f), 0.68f, glow); };
                        return m;
                    }

                // ---- Valor finisher: Sunfall. A leap, and the sword driven down where you land ----
                case "sunfall":
                    {
                        m = new LightMock { Len = 1.95f, Look = new V2(96f, -8f), Zoom = 3.25f };
                        m.Body = "h 0 11 9 24,.2 0 14 20,.42 2 6 49,.66 0 4 51,.8 26 0 10,1.25 26 0 10,1.65 11 9 24"
                            + "|b 0 24 26,.2 60 -10,.42 0 100,.66 0 120,.8 0 -40,1.25 0 -36,1.65 24 26"
                            + "|y 0 0,.2 20,.66 10,.8 0|w 0 12,.2 20,.66 10,.8 -6,1.65 12|c 0 2,.2 22,.42 -4,.66 0,.8 26,1.25 20,1.65 2"
                            + "|n 0 6,.2 20,.42 4,.66 -14,.8 44,1.25 36,1.65 6|u .22 0,.5 58,.64 56,.8 0|e .4 0,.46 1,1.05 1,1.35 0"
                            + "|R 0 -6 8,.2 -8 10,.42 4 9 16,.66 10 9 16,.8 14 10 0,1.65 -6 8|L 0 7 -6,.2 10 -8,.42 -4 -8 14,.66 -8 -8 16,.8 -12 -10 0,1.65 7 -6";
                        m.Base = t => V(92f * S(t, 0.28f, 0.8f), 0f);
                        Shield("0 7 -12 0 -60 1,.2 6 -14 0 -60 1.05,.42 2 -18 30 -60 1.1,.66 4 -18 40 -50 1.1,.8 10 -18 4 -40 1.05,1.25 10 -18 4 -40 1.05,1.95 7 -12 0 -60 1");
                        Stand(m, 122f, -12f, 146f, 30f, 154f, -38f, 96f, 44f, 190f, 8f);
                        m.Slams.Add(new LightMock.Slam { T = 0.82f, At = V(130f, 0f), R = 96f, Shake = 15f, Stop = 0.14f });
                        m.Throw(0.82f, V(130f, 0f), 90f, 36f, 32f, 0.55f, 0.8f);
                        for (int k = 0; k < 5; k++) { var p = m.Foes[k].At(0.81f); m.Hits.Add(H(0.835f, p.x, p.y, 1.2f, k * 1.7f, 0.003f, 1.5f, 30f)); }
                        m.Glow = t => 0.25f + 0.75f * S(t, 0.4f, 0.66f) * (1f - S(t, 1.1f, 1.5f));
                        m.Fx = (app, glow) => { app.LkShaft(V(126f, 0f), 30f, 0.82f, 0.65f, glow); app.VmWave(V(126f, 0f, 2f), 0.82f, 108f, Game.VgGold, glow); app.LkStreak(t => m.Base(t), 0.3f, 0.8f, glow); };
                        return m;
                    }

                // ---- Sanctuary link: Mirror. The shield catches the shots, then throws them back ----
                case "mirror":
                    {
                        m = new LightMock { Len = 1.9f, Look = new V2(84f, 2f), Zoom = 3.4f };
                        m.Body = "h 0 11 9 24,.2 8 14 28,.95 8 14 28,1.08 -2 16 30,1.2 6 14 30,1.9 11 9 24"
                            + "|b 0 24 26,.2 70 20,.95 70 20,1.2 40 30,1.9 24 26|y 0 0,.2 -4,.95 -10,1.08 22,1.5 14,1.9 0"
                            + "|c 0 2,.2 12,.95 14,1.08 8,1.9 2|n 0 6,.2 14,.95 10,1.08 30,1.5 20,1.9 6|R 0 -6 8,.2 -10 10,1.08 14 9 0,1.9 -6 8|L 0 7 -6,.2 12 -8,1.9 7 -6";
                        m.Base = t => V(8f * S(t, 1.02f, 1.12f), 0f);
                        Shield("0 7 -12 0 -60 1,.2 26 -3 6 0 1.5,.95 26 -3 6 0 1.55,1.02 18 -3 6 0 1.5,1.1 40 -2 6 0 1.65,1.5 30 -4 4 -10 1.3,1.9 7 -12 0 -60 1");
                        Stand(m, 156f, -46f, 182f, 0f, 156f, 48f);
                        float[] got = { 0.45f, 0.62f, 0.8f }; float[] on = { -8f, 2f, 8f };
                        for (int k = 0; k < 3; k++)
                        {
                            var from = m.Foes[k].At(0f) + V(-8f, 0f, 30f); var at = V(36f, on[k], 30f);
                            m.Shots.Add(new LightMock.Shot_ { From = got[k] - 0.34f, To = got[k], A = from, B = at }); m.Hits.Add(new LightMock.Hit { T = got[k], At = at, Size = 0.75f, Dir = 3.14f, Stop = 0.02f, Shake = 2f });
                            var p = m.Foes[k].At(1.28f); m.Knock(m.Foes[k], 1.28f + 0.01f * k, V(30f, p.y * 0.3f, 0f), 14f, 0.4f, 0.6f); m.Hits.Add(H(1.285f + 0.01f * k, p.x - 6f, p.y, 1.2f, 0f, 0.02f, 3f, 30f));
                        }
                        m.Glow = t => 0.25f + 0.25f * got.Count(g => t >= g) * (t < 1.1f ? 1f : 1f - S(t, 1.1f, 1.4f));
                        m.Fx = (app, glow) =>
                        {
                            for (int k = 0; k < 3; k++) { app.VmRing(V(38f, on[k], 30f), got[k], 18f, Game.VgJade, glow); app.LkSpark(V(48f, on[k], 30f), V(150f + (k == 1 ? 26f : 0f), (k - 1) * 46f, 30f), 1.1f + 0.01f * k, 0.18f, 1.6f, glow); }
                            app.VmRing(V(46f, 0f, 30f), 1.1f, 34f, Game.VgJade, glow);
                        };
                        return m;
                    }

                // ---- Sanctuary finisher: Halo. A ring of light raised overhead, then let fall: allies inside are warded, foes pushed out ----
                case "halo":
                    {
                        m = new LightMock { Len = 2.0f, Look = new V2(6f, 2f), Zoom = 3.0f };
                        m.Body = "h 0 11 9 24,.25 6 12 30,.5 4 6 49,.8 4 4 50,.94 18 8 20,1.35 16 8 22,1.7 11 9 24"
                            + "|b 0 24 26,.25 30 40,.5 0 90,.8 0 94,.94 40 -30,1.35 40 -28,1.9 24 26"
                            + "|c 0 2,.25 10,.8 -4,.94 20,1.35 16,1.9 2|n 0 6,.5 -8,.8 -14,.94 24,1.35 18,1.9 6|e .4 0,.5 1,1.25 1,1.45 0"
                            + "|R 0 -6 8,.94 12 11 0,1.9 -6 8|L 0 7 -6,.94 -10 -11 0,1.9 7 -6";
                        Shield("0 7 -12 0 -60 1,.5 4 -14 34 -60 1.2,.8 4 -14 40 -60 1.25,.94 18 -10 0 -20 1.2,1.35 16 -10 0 -20 1.2,2.0 7 -12 0 -60 1");
                        Stand(m, 62f, -10f, 70f, 36f, -8f, -84f);
                        var a = Ally(m, -84f, -56f, 0.3f); var b = Ally(m, 34f, 100f, 0.4f);
                        m.Slams.Add(new LightMock.Slam { T = 0.95f, At = V(0f, 0f), R = 56f, Shake = 9f, Stop = 0.1f });
                        m.Throw(0.95f, V(0f, 0f), 100f, 52f, 14f, 0.5f, 0.4f);
                        Heal(a, 1.14f, 0.45f, true); Heal(b, 1.14f, 0.4f, true); a.WardFrom = b.WardFrom = 1.14f; a.WardTo = b.WardTo = 4f;
                        m.Glow = t => 0.25f + 0.7f * S(t, 0.4f, 0.7f) * (1f - S(t, 1.3f, 1.7f));
                        m.Fx = (app, glow) =>
                        {
                            app.VmHalo(V(0f, 0f), 0.5f, 0.95f, glow);
                            app.VmBubble(a.Stand, 1.14f, 4f, glow); app.VmBubble(b.Stand, 1.14f, 4f, glow);
                        };
                        return m;
                    }
            }
            throw new Exception("no such move: " + id);
        }

        static float Now => ArenaApp.LkT;
        const float WallR = 84f;  // the Rampart: a crescent this far ahead
    }

    public partial class ArenaApp
    {
        static KmSet vmSet; static LightMock vmOf;

        /// The Vowguard's clips while one of these plays: the guard, and the move (its `B` turns the shield back with the body, so it stays where the mock puts it).
        static KmSet VmSets(Player p)
        {
            if (LkNow == null || p == null || p.Weapon == null || p.Weapon.Id != WeaponId.Vowguard) return null;
            if (vmOf != LkNow)
            {
                vmOf = LkNow; var yaw = LkNow.Body.Split('|').FirstOrDefault(x => x.StartsWith("y ")); string back = yaw == null ? "" : "|B " + string.Join(",", yaw.Substring(2).Split(',').Select(k => k.Trim() + " 0").ToArray());
                vmSet = new KmSet("c 0 2|n 0 6|w 0 12|b 0 24 26|R 0 -6 8|L 0 7 -6", "!" + LkNow.Body + back) { Shield = "VowShield", OneHand = true, Slip = 2f, Wide = 40f, Light = new Rgba(1f, 0.93f, 0.72f), Deep = new Rgba(0.8f, 0.52f, 0.14f), Rare = LkGold };
            }
            return vmSet;
        }

        static bool VmMove(ref KmMove o) { if (LkNow == null) return false; o.Clip = 1; o.T = LkT; o.By = LkNow; o.Into = 0.001f; return true; }

        /// The sword ahead (the clip has the rest) and the shield where the mock says; nothing in the left hand while the shield is away.
        bool VmHold(Player p)
        {
            if (LkNow == null || p.Weapon.Id != WeaponId.Vowguard) return false;
            V2 dir = V2.FromAngle(p.Aim), side = new V2(-dir.Y, dir.X), hR = p.Disp + dir * 14f + side * 6f;
            var s = VowMocks.ShieldAt(LkT); V2 face = V2.FromAngle(p.Aim + s.Face * MathX.Pi / 180f), hL = p.Disp + dir * s.X + side * s.Y;
            if (!WpPose(p.Disp, 1f, "VowSword", p)) return true;
            bool jade = VowMocks.StanceAt(LkT) == 1; float hr = jade ? 0.45f : 1f, hg = jade ? 1f : 0.82f, hb = jade ? 0.75f : 0.4f;
            Rgba hot = new Rgba(hr, hg, hb, LkNow.Glow(LkT));
            wpHot = hot; WpAdd("VowSword", hR, dir); wpHot = default(Rgba);
            bool away = VowMocks.ShAway(LkT);
            wpZ = s.Z; wpHot = new Rgba(hr, hg, hb, 0.35f + 0.5f * LkNow.Glow(LkT));
            if (!away) WpAdd("VowShield", hL, face, 0.85f + 0.15f * s.S);
            wpHot = default(Rgba);
            wpZ = 0f; WpArm(1, hR, dir); wpZ = s.Z; WpArm(-1, hL, face.Orthogonal()); wpZ = 0f; WpDone(); return true;  // (the sword hand stays at its own height, whatever the shield's)
        }

        // --- What a move has of its own ------------------------------------------------------------------------------------------

        /// Where a thrown shield is: along its points (x, y, height, time), bowing a little to one side between them.
        static Vector3 VmPath(Vector4[] pts, float t)
        {
            if (t <= pts[0].w) return new Vector3(pts[0].x, pts[0].y, pts[0].z);
            for (int i = 1; i < pts.Length; i++)
                if (t <= pts[i].w)
                {
                    float u = (t - pts[i - 1].w) / (pts[i].w - pts[i - 1].w), e = u * u * (3f - 2f * u) * 0.5f + u * 0.5f;
                    Vector3 a = new Vector3(pts[i - 1].x, pts[i - 1].y, pts[i - 1].z), b = new Vector3(pts[i].x, pts[i].y, pts[i].z), d = b - a, s = new Vector3(-d.y, d.x, 0f).normalized;
                    return a + d * e + s * (Mathf.Sin(MathX.Pi * u) * (i % 2 == 0 ? 14f : -14f)) + new Vector3(0f, 0f, Mathf.Sin(MathX.Pi * u) * 14f);
                }
            var l = pts[pts.Length - 1]; return new Vector3(l.x, l.y, l.z);
        }

        /// The shield flying: spinning flat, a ribbon of light behind it.
        public void VmThrown(Vector4[] pts, float from, float to, bool glow)
        {
            if (LkT < from || LkT >= to) return;
            Vector3 head = LkAt(VmPath(pts, LkT)); V2 c = new V2(head.x, head.y);
            if (!glow)
            {
                wpHot = new Rgba(1f, 0.86f, 0.46f, 0.85f);
                WpLoose("VowShield", c, LkReal * 24f, head.z, 1f, 1.2f, 0f, 3.2f);
                wpHot = default(Rgba);
            }
            EfBegin(c, head.z);
            if (glow) EfPuff(c, head.z, 24f, LkGold.WithAlpha(0.65f));
            Vector3 was = head;
            for (int i = 1; i <= 14; i++)
            {
                float t = LkT - 0.011f * i; if (t < from) break; Vector3 q = LkAt(VmPath(pts, t)); float k = 1f - i / 15f;
                EfBar(was, q, (glow ? 16f : 7f) * k, (glow ? 14f : 6f) * k, (glow ? LkGold : LkWarm).WithAlpha((glow ? 0.28f : 0.8f) * k), (glow ? LkGold : LkWarm).WithAlpha((glow ? 0.24f : 0.7f) * k)); was = q;
            }
            EfEnd();
        }

        /// A ring of light going out from a point, a few px up.
        public void VmRing(Vector3 px, float t, float r, Rgba col, bool glow)
        {
            float a = LkAge(t); if (a < 0f || a > 0.34f) return; Vector3 w = LkAt(px); V2 c = new V2(w.x, w.y); float u = a / 0.34f;
            EfBegin(c, w.z);
            if (glow) { EfPuff(c, w.z, r * 1.2f, col.WithAlpha(0.5f * (1f - u))); }
            else
            {
                EfWave(c, r * (0.3f + 0.9f * KnUp(u)), 9f * (1f - u) + 1f, col.WithAlpha(0.9f * (1f - u)), 32, 0f, MathX.Tau, 0.6f, w.z);
                EfWave(c, r * (0.2f + 0.7f * KnUp(u)), 4f * (1f - u) + 1f, LkWhite.WithAlpha(0.9f * (1f - u)), 32, 0f, MathX.Tau, 0.6f, w.z);
                for (int i = 0; i < 8; i++) { float g = i * MathX.Tau / 8f + t * 9f, k = r * (0.35f + 0.9f * KnUp(u)); EfBar(new Vector3(c.X + Mathf.Cos(g) * k * 0.55f, c.Y + Mathf.Sin(g) * k * 0.55f, w.z), new Vector3(c.X + Mathf.Cos(g) * k, c.Y + Mathf.Sin(g) * k, w.z), 3.4f * (1f - u), 0.3f, LkWarm, col.WithAlpha(0f)); }
            }
            EfEnd();
        }

        /// A warded ally: a low dome of light over them.
        public void VmBubble(Vector3 px, float from, float to, bool glow)
        {
            float a = LkAge(from); if (a < 0f || LkT >= to) return; float k = Mathf.Clamp01(a / 0.14f); Vector3 w = LkAt(px); V2 c = new V2(w.x, w.y);
            EfBegin(c, 30f);
            if (glow) { EfPuff(c, 26f, 36f * k, LkGold.WithAlpha(0.16f * k)); EfEnd(); return; }
            float r = 25f * KnUp(k);
            EfWave(c, r, 3f, LkGold.WithAlpha(0.7f * k), 40);
            for (int i = 0; i < 6; i++)
            {
                float g = i * MathX.Pi / 6f + LkReal * 0.7f; Vector3 was = Vector3.zero;
                for (int j = 0; j <= 16; j++)
                {
                    float e = j / 16f * MathX.Pi, x = Mathf.Cos(e) * r, z = Mathf.Sin(e) * 52f * k;
                    Vector3 q = new Vector3(c.X + Mathf.Cos(g) * x, c.Y + Mathf.Sin(g) * x, z + 2f);
                    if (j > 0) EfBar(was, q, 1f, 1f, LkWarm.WithAlpha(0.4f * k), LkWarm.WithAlpha(0.4f * k));
                    was = q;
                }
            }
            EfEnd();
        }

        /// The vow: a cord of light from the knight to the ally, beads running along it.
        public void VmTether(Vector3 from, Vector3 to, float t, float grow, float end, bool glow)
        {
            float a = LkAge(t); if (a < 0f || LkT >= end) return; float u = Mathf.Clamp01(a / grow), fade = 1f - Mathf.Clamp01((LkT - (end - 0.12f)) / 0.12f);
            Func<float, Vector3> at = v => { Vector3 d = to - from, s = new Vector3(-d.y, d.x, 0f).normalized; return LkAt(from + d * v + new Vector3(0f, 0f, 20f * Mathf.Sin(MathX.Pi * v)) + s * (2.4f * Mathf.Sin(v * 17f - LkReal * 9f) * Mathf.Sin(MathX.Pi * v))); };
            const int n = 28;
            for (int i = 0; i < n * u; i++)
            {
                Vector3 p = at(i / (float)n), q = at(Mathf.Min(u, (i + 1) / (float)n)); EfBegin(new V2(q.x, q.y), q.z);
                EfBar(p, q, glow ? 9f : 3f, glow ? 9f : 3f, (glow ? LkGold : LkWarm).WithAlpha((glow ? 0.28f : 0.95f) * fade), (glow ? LkGold : LkWarm).WithAlpha((glow ? 0.28f : 0.95f) * fade)); EfEnd();
            }
            for (int i = 0; i < 4 && u >= 1f; i++) { Vector3 q = at(Mathf.Repeat(LkReal * 1.1f + i * 0.25f, 1f)); V2 c = new V2(q.x, q.y); EfBegin(c, q.z); if (glow) EfPuff(c, q.z, 9f, LkGold.WithAlpha(0.55f * fade)); else EfBall(c, q.z, 3.4f, LkWhite.WithAlpha(fade), 8); EfEnd(); }
        }

        /// The bonded ally's mark: a little shield of light over their head and a ring under them.
        public void VmGlyph(Vector3 px, float from, float to, bool glow)
        {
            float a = LkAge(from); if (a < 0f || LkT >= to) return; float k = Mathf.Clamp01(a / 0.16f); Vector3 w = LkAt(px); V2 c = new V2(w.x, w.y);
            EfBegin(c, 4f); EfWave(c, 27f + 2f * Mathf.Sin(LkReal * 5f), glow ? 12f : 4f, LkGold.WithAlpha((glow ? 0.25f : 0.75f) * k), 40); EfEnd();
            float z = 86f + 3f * Mathf.Sin(LkReal * 3.6f); EfBegin(c, z);
            if (glow) { EfPuff(c, z, 20f, LkGold.WithAlpha(0.45f * k)); EfEnd(); return; }
            var pts = new[] { new Vector2(-9f, 9f), new Vector2(9f, 9f), new Vector2(9f, -1f), new Vector2(0f, -12f), new Vector2(-9f, -1f) };
            for (int i = 0; i < pts.Length; i++) { Vector2 p = pts[i] * k, q = pts[(i + 1) % pts.Length] * k; EfBar(new Vector3(c.X + p.x, c.Y, z + p.y), new Vector3(c.X + q.x, c.Y, z + q.y), 3f, 3f, LkGold, LkGold); }
            EfBar(new Vector3(c.X, c.Y, z + 5f * k), new Vector3(c.X, c.Y, z - 6f * k), 2.4f, 2.4f, LkWhite, LkWhite);
            EfBar(new Vector3(c.X - 5f * k, c.Y, z + 2f * k), new Vector3(c.X + 5f * k, c.Y, z + 2f * k), 2.4f, 2.4f, LkWhite, LkWhite);
            EfEnd();
        }

        /// Charges over the knight's head: diamonds, one lighting at a time.
        public void VmPips(Vector3 at, Func<float, int> count, float spent, bool glow, int max = 5)
        {
            Vector3 w = LkAt(at); V2 c = new V2(w.x, w.y); int lit = count(LkT); bool full = lit >= max;
            for (int i = 0; i < max; i++)
            {
                float x = c.X + (i - (max - 1) * 0.5f) * 11f, z = 88f + (full ? 3f * Mathf.Sin(LkReal * 14f + i) : 0f); V2 q = new V2(x, c.Y); EfBegin(q, z);
                bool on = i < lit;
                if (glow) { if (on) EfPuff(q, z, full ? 12f : 8f, LkGold.WithAlpha(0.55f)); EfEnd(); continue; }
                float s = on ? 4.8f : 3.4f; Rgba col = on ? (full ? LkWhite : LkGold) : new Rgba(0.3f, 0.3f, 0.34f, 0.85f);
                Vector3 up = new Vector3(x, c.Y, z + s), dn = new Vector3(x, c.Y, z - s);
                EfBar(dn, new Vector3(x, c.Y, z), 0.4f, s * 2f, col, col); EfBar(new Vector3(x, c.Y, z), up, s * 2f, 0.4f, col, col);
                EfEnd();
            }
        }

        /// The Vow Lance: a spear of light down the line, its head racing out and a wake of rings.
        public void VmLance(Vector3 from, Vector3 to, float t, bool glow)
        {
            float a = LkAge(t); if (a < 0f || a > 0.75f) return; float u = KnUp(Mathf.Clamp01(a / 0.07f)), fade = 1f - Mathf.Clamp01((a - 0.3f) / 0.45f), pulse = 1f + 0.5f * (1f - Mathf.Clamp01(a / 0.14f));
            Vector3 p = LkAt(from), q = LkAt(Vector3.Lerp(from, to, u)), d = (LkAt(to) - p).normalized, s = new Vector3(-d.y, d.x, 0f).normalized;
            for (int seg = 0; seg < 10; seg++)
            {
                Vector3 a0 = Vector3.Lerp(p, q, seg / 10f), a1 = Vector3.Lerp(p, q, (seg + 1) / 10f); float taper = Mathf.Lerp(0.55f, 1f, seg / 9f); V2 c = new V2(a1.x, a1.y); EfBegin(c, a1.z);
                if (glow) EfBar(a0, a1, 40f * taper * fade * pulse, 40f * taper * fade * pulse, LkGold.WithAlpha(0.3f * fade), LkGold.WithAlpha(0.3f * fade));
                else
                {
                    EfBar(a0, a1, 24f * taper * fade * pulse, 24f * taper * fade * pulse, LkGold.WithAlpha(0.5f * fade), LkGold.WithAlpha(0.5f * fade));
                    EfBar(a0, a1, 12f * taper * fade, 12f * taper * fade, LkWarm.WithAlpha(0.85f * fade), LkWarm.WithAlpha(0.85f * fade));
                    EfBar(a0, a1, 4.6f * fade, 4.6f * fade, LkWhite.WithAlpha(fade), LkWhite.WithAlpha(fade));
                }
                EfEnd();
            }
            V2 hc = new V2(q.x, q.y); EfBegin(hc, q.z);
            if (glow) EfPuff(hc, q.z, 44f * fade, LkWarm.WithAlpha(0.8f * fade));
            else { EfBar(q - d * 6f, q + d * 26f, 26f * fade, 0.3f, LkWhite.WithAlpha(fade), LkGold.WithAlpha(0f)); for (int side = -1; side <= 1; side += 2) EfBar(q - d * 16f + s * (16f * side), q + d * 6f, 5f * fade, 0.3f, LkWarm.WithAlpha(fade), LkWarm.WithAlpha(fade * 0.3f)); }
            EfEnd();
            if (glow) return;
            for (int k = 0; k < 4; k++)
            {
                float v = (a - 0.03f - 0.035f * k) / 0.35f; if (v < 0f || v >= 1f) continue; Vector3 m = Vector3.Lerp(p, LkAt(to), 0.18f + 0.22f * k); V2 c = new V2(m.x, m.y); EfBegin(c, m.z);
                float rr = 9f + 24f * KnUp(v); Vector3 was = Vector3.zero;
                for (int j = 0; j <= 20; j++) { float g = j * MathX.Tau / 20f; Vector3 n = m + s * (Mathf.Cos(g) * rr) + new Vector3(0f, 0f, Mathf.Sin(g) * rr); if (j > 0) EfBar(was, n, 2.6f * (1f - v), 2.6f * (1f - v), LkWarm.WithAlpha(1f - v), LkWarm.WithAlpha(1f - v)); was = n; }
                EfEnd();
            }
        }

        static float VmSide(float t, float at) => Mathf.Clamp01((t - at) / 0.1f);

        /// The seal on the floor: each side drawn as its cut lands, the whole lit once closed.
        public void VmSealFloor(Vector3 p0, Vector3 p1, Vector3 p2, float c1, float c2, float c3, float close)
        {
            V2 a = Lk2(LkAt(p0)), b = Lk2(LkAt(p1)), c = Lk2(LkAt(p2));
            float fade = 1f - Mathf.Clamp01((LkT - 2.2f) / 0.4f); if (fade <= 0f) return;
            float shut = LkAge(close);
            if (shut >= 0f)
            {
                float k = Mathf.Clamp01(shut / 0.08f), flash = 1f - Mathf.Clamp01(shut / 0.4f);
                VTri(a, LkGold.WithAlpha((0.22f + 0.45f * flash) * k * fade), b, LkGold.WithAlpha((0.22f + 0.45f * flash) * k * fade), c, LkGold.WithAlpha((0.22f + 0.45f * flash) * k * fade));
                V2 mid = (a + b + c) * (1f / 3f);
                for (int i = 0; i < 3; i++) EfWave(mid, 20f + 16f * i, 2.4f, LkWarm.WithAlpha(0.55f * k * fade), 48);
                for (int i = 0; i < 12; i++) { float g = i * MathX.Tau / 12f + LkReal * 0.8f; Line(mid + V2.FromAngle(g) * 24f, mid + V2.FromAngle(g) * 46f, 2f, LkWarm.WithAlpha(0.5f * k * fade)); }
            }
            foreach (var side in new[] { new[] { p0, p1, new Vector3(c1, 0f, 0f) }, new[] { p1, p2, new Vector3(c2, 0f, 0f) }, new[] { p2, p0, new Vector3(c3, 0f, 0f) } })
            {
                float u = VmSide(LkT, side[2].x); if (u <= 0f) continue; V2 s = Lk2(LkAt(side[0])), e = s + (Lk2(LkAt(side[1])) - s) * u;
                Line(s, e, 11f, LkDeep.WithAlpha(0.35f * fade)); Line(s, e, 5f, LkGold.WithAlpha(0.9f * fade)); Line(s, e, 1.8f, LkWhite.WithAlpha(fade));
            }
        }

        public void VmSealLight(Vector3 p0, Vector3 p1, Vector3 p2, float c1, float c2, float c3, float close, bool glow)
        {
            float fade = 1f - Mathf.Clamp01((LkT - 2.2f) / 0.4f); if (fade <= 0f) return;
            var sides = new[] { new[] { p0, p1, new Vector3(c1, 0f, 0f) }, new[] { p1, p2, new Vector3(c2, 0f, 0f) }, new[] { p2, p0, new Vector3(c3, 0f, 0f) } };
            foreach (var side in sides)
            {
                float u = VmSide(LkT, side[2].x); if (u <= 0f) continue; Vector3 s = side[0], e = Vector3.Lerp(side[0], side[1], u);
                Vector3 h = LkAt(e + new Vector3(0f, 0f, 4f)); V2 c = new V2(h.x, h.y);
                if (u < 1f) { EfBegin(c, 8f); EfPuff(c, 8f, 24f, (glow ? LkGold : LkWhite).WithAlpha(0.9f)); EfEnd(); }
                // a low curtain of light standing on the line once it closes
                float shut = LkAge(close); if (shut < 0f) continue; float rise = KnUp(Mathf.Clamp01(shut / 0.16f)), thin = 1f - Mathf.Clamp01((shut - 0.3f) / 0.7f);
                if (thin <= 0f) continue;
                for (int i = 0; i <= 14; i++) { Vector3 q = LkAt(Vector3.Lerp(side[0], side[1], i / 14f)); V2 qc = new V2(q.x, q.y); EfBegin(qc, 20f); EfBar(new Vector3(q.x, q.y, 1f), new Vector3(q.x, q.y, 1f + (44f + 12f * EfNoise(i * 7)) * rise * thin), glow ? 14f : 7f, 0.5f, LkGold.WithAlpha((glow ? 0.16f : 0.55f) * thin), LkGold.WithAlpha(0f)); EfEnd(); }
            }
        }

        /// The guard standing open ahead of the knight: a lattice in an arc.
        public void VmGuardArc(Vector3 px, float ang, float from, float to, bool glow)
        {
            if (LkT < from || LkT >= to) return; float k = Mathf.Clamp01((LkT - from) / 0.1f) * Mathf.Clamp01((to - LkT) / 0.1f); Vector3 w = LkAt(px); V2 c = new V2(w.x, w.y); EfBegin(c, 26f);
            for (int layer = 0; layer < 3; layer++)
            {
                float r = 36f + 6f * layer, z = 30f; Vector3 was = Vector3.zero;
                for (int j = 0; j <= 16; j++) { float g = ang - 0.9f + 1.8f * j / 16f; Vector3 q = new Vector3(c.X + Mathf.Cos(g) * r, c.Y + Mathf.Sin(g) * r, z + 14f * (layer - 1)); if (j > 0) EfBar(was, q, glow ? 9f : 1.6f, glow ? 9f : 1.6f, LkGold.WithAlpha((glow ? 0.2f : 0.55f) * k), LkGold.WithAlpha((glow ? 0.2f : 0.55f) * k)); was = q; }
            }
            EfEnd();
        }

        /// Two streaks crossing: the knight goes over, the ally comes back under.
        public void VmSwap(Vector3 a, Vector3 b, float from, float to, bool glow)
        {
            float k = LkAge(from); if (k < 0f || LkT >= to + 0.16f) return; float fade = 1f - Mathf.Clamp01((LkT - to) / 0.16f), u = Mathf.Clamp01((LkT - from) / 0.1f);
            for (int side = -1; side <= 1; side += 2)
            {
                Func<float, Vector3> at = v => { Vector3 s = side > 0 ? a : b, e = side > 0 ? b : a, d = e - s, o = new Vector3(-d.y, d.x, 0f).normalized; return LkAt(s + d * v + o * (26f * Mathf.Sin(MathX.Pi * v)) + new Vector3(0f, 0f, 24f * Mathf.Sin(MathX.Pi * v))); };
                Vector3 was = at(0f);
                for (int i = 1; i <= 20; i++)
                {
                    float v = i / 20f; if (v > u) break; Vector3 q = at(v); V2 c = new V2(q.x, q.y); EfBegin(c, q.z); float w = 0.3f + 0.7f * v;
                    EfBar(was, q, (glow ? 20f : 8f) * w * fade, (glow ? 20f : 8f) * w * fade, (glow ? LkGold : side > 0 ? LkWhite : LkWarm).WithAlpha((glow ? 0.3f : 0.85f) * fade), (glow ? LkGold : side > 0 ? LkWhite : LkWarm).WithAlpha((glow ? 0.3f : 0.85f) * fade)); EfEnd(); was = q;
                }
            }
        }

        /// The stance's ring under the knight: gold in Valor, jade in Sanctuary (drawn on the floor).
        public void VmStanceRing(Vector3 px)
        {
            int st = VowMocks.StanceAt(LkT); if (st < 0) return; Rgba col = st == 1 ? Game.VgJade : Game.VgGold; V2 c = Lk2(LkAt(px)); const int n = 44;
            for (int i = 0; i < n; i++) { V2 p = c + V2.FromAngle(i * MathX.Tau / n) * 30f, q = c + V2.FromAngle((i + 1) * MathX.Tau / n) * 30f; Line(p, q, 10f, col.WithAlpha(0.25f)); Line(p, q, 3.4f, col.WithAlpha(0.95f)); }
        }

        /// A wave of light running out over the floor.
        public void VmWave(Vector3 px, float t, float r, Rgba col, bool glow)
        {
            float a = LkAge(t); if (a < 0f || a > 0.55f) return; float u = a / 0.55f, rr = r * KnUp(u); Vector3 w = LkAt(px); V2 c = new V2(w.x, w.y);
            EfBegin(c, 8f);
            if (glow) EfWave(c, rr, 28f * (1f - u), col.WithAlpha(0.45f * (1f - u)), 56, 0f, MathX.Tau, 0.2f);
            else
            {
                EfWave(c, rr, 22f * (1f - u) + 2f, col.WithAlpha(0.9f * (1f - u)), 56, 0f, MathX.Tau, 0.4f);
                EfWave(c, rr * 0.95f, 8f * (1f - u) + 1f, LkWhite.WithAlpha(0.85f * (1f - u)), 56, 0f, MathX.Tau, 0.2f);
            }
            EfEnd();
        }

        /// A thrust's point of light, out and gone.
        public void VmStab(Vector3 from, Vector3 to, float t, bool glow)
        {
            float a = LkAge(t); if (a < 0f || a > 0.18f) return; float u = KnUp(Mathf.Clamp01(a / 0.04f)), fade = 1f - Mathf.Clamp01((a - 0.07f) / 0.11f);
            Vector3 p = LkAt(from), q = LkAt(Vector3.Lerp(from, to, u)); V2 c = new V2(q.x, q.y); EfBegin(c, q.z);
            if (glow) EfBar(p, q, 4f, 18f * fade, LkGold.WithAlpha(0f), LkGold.WithAlpha(0.55f * fade));
            else { EfBar(p, q, 1f, 10f * fade, LkGold.WithAlpha(0f), LkWarm.WithAlpha(0.95f * fade)); EfBar(q, q + (q - p).normalized * 16f, 10f * fade, 0.3f, LkWhite.WithAlpha(fade), LkGold.WithAlpha(0f)); }
            EfEnd();
        }

        /// The Halo: a ring of light gathering overhead from `charge`, falling and widening from `drop`.
        public void VmHalo(Vector3 px, float charge, float drop, bool glow)
        {
            float a = LkAge(charge); if (a < 0f || LkT > drop + 0.65f) return; Vector3 w = LkAt(px); V2 c = new V2(w.x, w.y); float d = LkAge(drop), r, z, k;
            if (d < 0f) { float u = Mathf.Clamp01(a / 0.3f); r = 12f + 22f * KnUp(u); z = 96f; k = u; }
            else { float u = Mathf.Clamp01(d / 0.42f); r = 34f + 126f * KnUp(u); z = 96f * Mathf.Max(0f, 1f - u * 2f) + 4f; k = 1f - Mathf.Clamp01((d - 0.35f) / 0.3f); }
            const int n = 48;
            for (int i = 0; i < n; i++)
            {
                float g = i * MathX.Tau / n + LkReal * 1.5f, g2 = (i + 1) * MathX.Tau / n + LkReal * 1.5f;
                Vector3 p = new Vector3(c.X + Mathf.Cos(g) * r, c.Y + Mathf.Sin(g) * r, z), q = new Vector3(c.X + Mathf.Cos(g2) * r, c.Y + Mathf.Sin(g2) * r, z); V2 m = new V2(p.x, p.y); EfBegin(m, z);
                if (glow) EfBar(p, q, 15f, 15f, LkGold.WithAlpha(0.3f * k), LkGold.WithAlpha(0.3f * k));
                else
                {
                    EfBar(p, q, 5f, 5f, LkGold.WithAlpha(0.95f * k), LkGold.WithAlpha(0.95f * k));
                    if (i % 4 == 0) EfBar(p, p + new Vector3(0f, 0f, 11f), 2.6f, 0.3f, LkWhite.WithAlpha(k), LkWarm.WithAlpha(0f));
                }
                EfEnd();
            }
            if (d >= 0f) VmWave(px + new Vector3(0f, 0f, 2f), drop, 170f, Game.VgJade, glow);
        }

        /// The planted shield: big, upright, facing ahead, set into the floor, shaking as it lands.
        public void VmPlanted(Vector3 px, float age, bool glow)
        {
            Vector3 w = LkAt(px); V2 c = new V2(w.x, w.y); float land = Mathf.Clamp01(age / 0.1f), bounce = 1f + 0.18f * Mathf.Sin(age * 40f) * Mathf.Exp(-age * 14f);
            if (!glow) { wpHot = new Rgba(1f, 0.82f, 0.4f, 0.5f); WpLoose("VowShield", c, 0.85f, 17f + 26f * (1f - land), 1f, 2.5f * bounce); wpHot = default(Rgba); }
            EfBegin(c, 20f); if (glow) EfPuff(c, 24f, 26f, LkGold.WithAlpha(0.35f)); EfEnd();
        }

        /// The wall of light the planted shield throws up: a crescent `r` ahead, `half` radians each side, shivering where a shot lands (`hit`: its y and age).
        public void VmWall(float r, float half, float from, float to, List<Vector2> hit, bool glow)
        {
            float a = LkAge(from); if (a < 0f || LkT >= to) return; float rise = KnUp(Mathf.Clamp01(a / 0.18f));
            const int n = 34;
            Func<int, Vector3> foot = i => { float g = -half + 2f * half * i / n; return LkAt(new Vector3(r * Mathf.Cos(g), r * Mathf.Sin(g), 1f)); };
            Func<int, float> high = i => { float e = Mathf.Abs(2f * i / n - 1f); return 66f * rise * (1f - 0.35f * e * e); };
            for (int i = 0; i <= n; i++)
            {
                float y = r * Mathf.Sin(-half + 2f * half * i / n), near = 0f; foreach (var h in hit) near = Mathf.Max(near, Mathf.Clamp01(1f - Mathf.Abs(y - h.x) / 24f) * (1f - h.y / 0.3f));
                Vector3 b = foot(i), top = new Vector3(b.x, b.y, high(i)); V2 c = new V2(b.x, b.y); EfBegin(c, 30f);
                if (glow) EfBar(b, top, 12f, 7f, LkGold.WithAlpha(0.07f + 0.3f * near), LkGold.WithAlpha(0.02f));
                else
                {
                    EfBar(b, top, 7f, 7f, LkGold.WithAlpha(0.13f + 0.35f * near), LkWarm.WithAlpha(0.24f + 0.4f * near));
                    if (i % 4 == 1) EfBar(b, top, 1.8f, 1.4f, LkWarm.WithAlpha(0.8f), LkWhite.WithAlpha(0.8f));
                    if (i < n)
                    {
                        Vector3 b2 = foot(i + 1);
                        foreach (float f in new[] { 0.36f, 1f })
                        {
                            EfBar(new Vector3(b.x, b.y, high(i) * f), new Vector3(b2.x, b2.y, high(i + 1) * f), f == 1f ? 3.6f : 1.4f, f == 1f ? 3.6f : 1.4f, (f == 1f ? LkWhite : LkWarm).WithAlpha(f == 1f ? 0.95f : 0.6f), (f == 1f ? LkWhite : LkWarm).WithAlpha(f == 1f ? 0.95f : 0.6f));
                        }
                    }
                }
                EfEnd();
                if (!glow && i < n) { V2 p = Lk2(foot(i)), q = Lk2(foot(i + 1)); Line(p, q, 9f, LkDeep.WithAlpha(0.3f * rise)); Line(p, q, 3f, LkGold.WithAlpha(0.95f * rise)); }
            }
        }

        /// The wall bursting forward: shards of light.
        public void VmShards(Vector3 px, float t, bool glow)
        {
            float a = LkAge(t); if (a < 0f || a > 0.55f) return; float u = a / 0.55f;
            for (int i = 0; i < 22; i++)
            {
                float y = EfNoise(i * 13 + 3) * 76f, speed = 130f + 110f * Mathf.Abs(EfNoise(i * 5 + 1)), x = speed * KnUp(u) * 0.62f, z = 24f * Mathf.Abs(EfNoise(i * 7)) + 8f + 30f * Mathf.Sin(MathX.Pi * u) * Mathf.Abs(EfNoise(i * 11));
                Vector3 at = LkAt(px + new Vector3(x, y * (1f + 0.3f * u), z - px.z)), back = at - new Vector3(16f * (1f - u), y * 0.02f * (1f - u), 0f); V2 c = new V2(at.x, at.y); EfBegin(c, at.z);
                if (glow) EfPuff(c, at.z, 9f * (1f - u), LkGold.WithAlpha(0.5f * (1f - u)));
                else EfBar(back, at, 0.4f, 6.4f * (1f - u), LkGold.WithAlpha(0f), (i % 3 == 0 ? LkWhite : LkWarm).WithAlpha(1f - u));
                EfEnd();
            }
        }
    }
}
