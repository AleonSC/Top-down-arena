using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// NODCLIP=<move>[+<move>...][,<every>[,<tail>]] (GPU=1 VIEW=3d; nodmock.sh runs it): the Nodachi played in the real game, move after move: the game's own steps (t00-t03, t10-t13, surge, ebb), and the two
// stance changes that weren't picked (NodMocks below; Docs/NodachiRework.md). Each is pressed as a player would, so the hits, shoves, stuns, hit-stop and shake are the game's; an unpicked one's step,
// body and effects are here. nodmock.sh compiles copies of a few game files that ask this one first, so the game has nothing of it. `wait:<s>` in the list holds the pose.
static partial class Shot {
  static bool NodMockClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("NODCLIP"); if (env == null) return false;
    var inv = System.Globalization.CultureInfo.InvariantCulture; Func<string, string, string> var_ = (k, no) => Environment.GetEnvironmentVariable(k) ?? no;
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1; float tail = q.Length > 2 ? float.Parse(q[2], inv) : 0f; var list = q[0].Split('+');
    bool alone = list.Length == 1; V2 home = new V2(700f, 450f);
    foreach (var o in g.Players.Values.Where(p => p != me)) o.Pos = o.Disp = new V2(150f, 820f);
    me.Kit = Kit.Ninja; me.Role = Role.Tank; foreach (var pl in g.Players.Values) pl.Stats = new Stats(); me.Def = Defs.Get(Role.Tank); me.Weapon = Defs.WeaponOf(WeaponId.Nodachi); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f; foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    var first = NodMocks.Of(list.First(x => !x.StartsWith("wait:"))); me.NodStance = (byte)first.From; me.NodStorm = me.NodGuard = 0;
    var spots = new[] { new V2(92f, -4f), new V2(128f, -48f), new V2(118f, 46f), new V2(62f, -88f), new V2(176f, 6f), new V2(-72f, 58f) }; var foes = new List<Enemy>();
    foreach (var s in spots) { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Grunt, home + s, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = home + s; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; foes.Add(e); }
    var far = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Brute, new V2(1500f, 80f), 0f, 0, false }); far.Hp = far.MaxHp = 1e6f;
    var fire = typeof(Game).GetMethod("FireNodachi", inst); var pending = (List<Swing>)typeof(Game).GetField("pendingSwings", inst).GetValue(g); var fireShot = typeof(Game).GetMethod("EnemyShot", inst); var swap = typeof(Game).GetMethod("HostNodSwitch", inst);
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); float zoom = float.Parse(var_("NODZOOM", "3.3"), inv); Input.mousePosition = new Vector3(1275f, 5f, 0f); set("aimLine", false);
    var steps = new List<string>(); int n = 0, at = 0, shot = 0; float next = 0f, end = 1e9f; string say = ""; NodMocks.On = true; ArenaApp.NodPressed.Clear(); V2 cam = home; var clock = typeof(ArenaApp).GetProperty("KtClock", f2);
    var due = new List<int>(); float turn = float.Parse(var_("NODAIM", "0"), inv) * MathX.Pi / 180f; V2 ahead = V2.FromAngle(turn); Func<V2, V2> T = v => new V2(ahead.X * v.X - ahead.Y * v.Y, ahead.Y * v.X + ahead.X * v.Y); for (int k = 0; k < spots.Length; k++) spots[k] = T(spots[k]); me.Aim = turn;
    for (int i = -40; i < 3000; i++) {
      float now = i / 60f; if (now >= end - 0.001f) break;
      g.State = MatchState.Fighting; me.InvulnT = 9f; me.Hp = me.MaxHp; me.Flash = 0f; me.FireCd = 1f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear();
      foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
      for (int k = 0; k < foes.Count; k++) { var e = foes[k]; e.FireT = 99f; e.Hp = e.MaxHp; V2 d = me.Pos + spots[k] - e.Pos; float l = d.Length; if (i < 0) e.Pos = me.Pos + spots[k]; else if (e.AirT <= 0f && l > 1f) e.Pos += d * Math.Min(0.07f, 3.4f / l); }  // (they close in again)
      HostInput = () => new PlayerInput { AimAt = me.Pos + ahead * 240f };
      if (i >= 0 && now >= next - 0.001f) {
        if (at >= list.Length) { if (end > 1e8f) end = now + tail; }
        else if (list[at].StartsWith("wait:")) next = now + float.Parse(list[at++].Substring(5), inv);
        else {
          var m = NodMocks.Of(list[at++]); say = m.Say; bool last = at >= list.Length || list[at].StartsWith("wait:");
          if (m.Plain || m.Slot == 4) {
            NodMocks.Now = m.Plain || m.Body == null ? null : m; if (NodMocks.Now != null) { NodachiMotion.Change[m.Stance] = m.Step; ArenaApp.NodBody(m.Stance * 5 + 4, m.Body); }
            me.NodStance = (byte)m.From; me.NodSwitchCd = 0f; me.NodEbbCd = me.NodSurgeCd = m.Plain ? 9f : 0f; swap.Invoke(g, new object[] { me }); if (m.Hit != null) foreach (var s in pending.Where(x => x.Owner == me.Id && x.Nod)) m.Hit(s);
            if (NodMocks.Now != null) ArenaApp.NodPressed.Add(new ArenaApp.NodPress { M = m, At = (float)clock.GetValue(app) + 1f / 60f, O = me.Pos });
            next = now + (m.Plain || last ? m.Step.Dur : m.Step.Next);
          }
          else {
            me.NodStance = (byte)m.Stance; if (m.Stance == 0) me.NodStorm = (byte)m.Slot; else me.NodGuard = (byte)m.Slot;
            fire.Invoke(g, new object[] { me, turn, 1f, int.Parse(var_("NODEXTRA", "0")) }); next = now + (last ? m.Step.Dur : m.Step.Next);
          }
          foreach (float s in m.Shots) due.Add(i + Mathf.RoundToInt(s * 60f));
        }
      }
      foreach (int s in due) if (s == i) { V2 from = me.Pos + T(new V2(new[] { 172f, 186f, 198f, 180f, 205f }[shot % 5], new[] { -34f, 16f, -6f, 38f, -24f }[shot++ % 5])), d = me.Pos - from; typeof(Game).GetMethod("SpawnBullet", inst).Invoke(g, new object[] { Defs.SmallShot, from, d.Normalized() * 320f, 0f, 3f, 5f, -1, false, 0f }); }
      Step(host); me.InvulnT = 0f; me.Flash = 0f; me.Hp = me.MaxHp; me.Disp = me.Pos; me.Aim = turn; far.Pos = far.Disp = new V2(1500f, 80f); far.FireT = 99f; foreach (var e in foes) e.Disp = e.Pos;
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      cam += (me.Disp - cam) * 0.14f; if (i < 0) cam = me.Disp; var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); set("camZoom", zoom); set("camFocus", cam + new V2(44f, -12f) - new V2(lean.X, -lean.Y)); set("trauma", 0f);
      if (i >= 0 && i % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(var_("NODSAY", "0") == "1" ? say : ""); }
      else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    public sealed class NodMove
    {
        public string Id, Say, Body; public int From, Stance, Slot; public NodachiMotion.Step Step; public bool Plain; public float LitFrom = -1f, LitTo; public float[] Shots = new float[0]; public Action<Swing> Hit;
        public Action<ArenaApp, V2, float, bool> Air; public Action<ArenaApp, V2, float> Floor;  // (from where it was pressed, seconds since)
    }

    public static class NodMocks
    {
        public static bool On; public static NodMove Now;  // the unpicked change last played (null: the game's own)
        const NodachiMotion.Kind Arc = NodachiMotion.Kind.Arc, Jab = NodachiMotion.Kind.Jab, Hop = NodachiMotion.Kind.Hop, Walk = NodachiMotion.Kind.Walk;
        static NodachiMotion.Seg G(NodachiMotion.Kind k, float t0, float t1, float a0, float a1, float reach, float half, float mult, float stun = 0f, float knock = 0f) => new NodachiMotion.Seg { K = k, T0 = t0, T1 = t1, A0 = a0, A1 = a1, Reach = reach, Half = half, Mult = mult, Stun = stun, Knock = knock };
        /// "time angle out ahead length ease" (degrees off the aim; ease 0 smooth, 1 out, 2 in), one after another: the blade seen from above; the body's B and E tip and lift it.
        static NodachiMotion.Key[] Keys(string s) => s.Split(',').Select(k => { var v = k.Trim().Split(' ').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            return new NodachiMotion.Key { T = v[0], P = new NodachiMotion.Pose { Th = v[1] * MathX.Pi / 180f, Ext = v[2], Fwd = v[3], Len = v[4] }, E = (byte)v[5] }; }).ToArray();
        static NodMove New(string id, string say, int from, int stance, int slot, float dur, float next, string keys, string body, params NodachiMotion.Seg[] segs) =>
            new NodMove { Id = id, Say = say, From = from, Stance = stance, Slot = slot, Body = body, Step = new NodachiMotion.Step { Name = say, Dur = dur, Next = next, Segs = segs, Keys = Keys(keys) } };
        static readonly NodachiMotion.Step[] change = NodachiMotion.Change.ToArray();
        static NodMove Today(int stance, int i, int from) { var s = i == 4 ? change[stance] : (stance == 0 ? NodachiMotion.Storm : NodachiMotion.Guard)[i]; return new NodMove { Say = s.Name, From = from, Stance = stance, Slot = i, Step = s, Shots = s.Bats ? new[] { 0f, 0.01f, 0.03f, 0.05f } : new float[0] }; }
        /// The unpicked change's effects stand in for the game's (the copy of NodachiFxLook.cs asks).
        public static bool Hides(Effect fx) => Now != null && NodachiMotion.IsChange(Mathf.RoundToInt(fx.Radius) % 100);
        public static bool Lit(int code, ref float from, ref float to) { if (Now == null || Now.LitFrom < 0f || !NodachiMotion.IsChange(code)) return false; from = Now.LitFrom; to = Now.LitTo; return true; }

        public static NodMove Of(string id)
        {
            if (id.Length == 3 && id[0] == 't') return Today(id[1] - '0', id[2] - '0', id[1] - '0');
            if (id == "surge" || id == "ebb") return Today(id == "ebb" ? 1 : 0, 4, id == "ebb" ? 0 : 1);
            NodMove m;
            switch (id)
            {
                // --- Arashi ---------------------------------------------------------------------------------------------------------
                case "root-in":  // driven into the floor: a ring goes out that stops shots and shoves
                    m = New(id, "Root", 0, 1, 4, 0.78f, 0.56f, ".12 20 0 0 1 0,.20 0 0 6 1 0,.27 0 -6 8 .46 2,.50 0 -6 8 .46 0",
                        "B 0 -20 0,.12 -84 0,.2 -100 0,.27 82 0,.5 82 0,.64 20 0,.78 0 0|E 0 6,.12 16,.2 20,.27 6,.5 6,.78 9|c 0 4,.14 -2,.2 -3,.27 13,.5 12.5,.78 8|n 0 0,.18 -18,.27 38,.5 34,.78 6|w 0 20,.2 0,.5 0,.78 40|u .08 0,.18 8,.27 0|R 0 -12 10 0,.27 -12 13 0,.55 -12 13 0,.78 -15 7|L 0 11 -9 0,.27 11 -13 0,.55 11 -13 0,.78 14 -5", G(Arc, 0.27f, 0.29f, 180f, -180f, 130f, 0f, 0.7f, 0f, 70f));
                    m.LitFrom = 0.2f; m.LitTo = 0.3f; m.Shots = new[] { 0f, 0.05f, 0.1f }; m.Floor = (a, o, t) => a.NodSeal(o + new V2(20f, 0f), t - 0.27f); m.Air = (a, o, t, glow) => a.NodRoot(o + new V2(20f, 0f), t - 0.27f, glow); break;
                case "root-out":  // torn out of it and all the way round: stone and foes go up
                    m = New(id, "Uproot", 1, 0, 4, 0.94f, 0.66f, ".10 0 -6 8 .46 0,.20 20 -4 4 .46 0,.28 70 16 2 1 1,.56 76 20 2 1 0,.66 100 10 0 1 0",
                        "y .2 0,.56 -360|B 0 30 0,.1 82 0,.2 80 0,.28 -4 22,.42 -6 10,.56 -14 20,.94 0 0|E 0 8,.1 6,.2 3,.28 -2,.56 8,.94 0|c 0 9,.1 12,.2 14,.3 6,.44 0,.6 9,.94 7|n 0 20,.1 34,.2 40,.32 -6,.6 12,.94 13|w 0 0,.2 -6,.28 20,.56 -20,.94 36|u .24 0,.4 10,.56 0|R 0 -12 11 0,.24 -12 13 0,.4 -4 11 7,.56 -12 13 0,.94 -13 9|L 0 11 -11 0,.24 11 -13 0,.4 4 -7 4,.56 11 -12 0,.94 12 -7", G(Arc, 0.24f, 0.56f, 40f, -320f, 190f, 0f, 1.2f));
                    m.Hit = s => s.Launch = 0.55f; m.Floor = (a, o, t) => a.NodHole(o + new V2(20f, 0f), t - 0.22f); m.Air = (a, o, t, glow) => a.NodUproot(o + new V2(20f, 0f), t - 0.22f, glow); break;
                case "iai-in":  // slid home at the left hip: a click, and everyone near is cut
                    m = New(id, "Noto", 0, 1, 4, 0.86f, 0.64f, ".10 -40 0 4 1 0,.20 -150 -6 4 1 0,.34 -168 -30 2 1 0,.56 -168 -34 2 1 0",
                        "B 0 0 0,.1 -16 0,.2 0 0,.34 6 0,.56 6 0,.86 0 0|E 0 0,.1 6,.2 2,.34 -4,.56 -4,.86 8|c 0 7,.1 3,.34 9,.38 10.5,.56 10,.86 8|n 0 10,.1 0,.34 14,.38 18,.56 14,.86 6|w 0 20,.1 -10,.34 -44,.56 -46,.86 40|R 0 -12 10 0,.2 -4 10 3,.34 12 9 0,.6 12 9 0,.86 -15 7|L 0 10 -9 0,.34 -12 -10 0,.6 -12 -10 0,.86 14 -5", G(Arc, 0.44f, 0.46f, 180f, -180f, 180f, 0f, 0.9f));
                    m.LitFrom = 0.03f; m.LitTo = 0.3f; m.Air = (a, o, t, glow) => a.NodClick(o, t - 0.35f, glow); break;
                case "iai-out":  // out of it again in one pull, and the cut flies on
                    m = New(id, "Iai", 1, 0, 4, 0.84f, 0.58f, ".09 -160 -28 2 1 0,.16 -164 -30 2 1 0,.25 74 24 8 1 1,.42 88 20 6 1 0",
                        "B 0 0 0,.16 4 0,.25 -4 -8,.42 -4 -6,.84 0 0|E 0 6,.09 -4,.16 -5,.25 3,.42 3,.84 0|c 0 8,.16 12.5,.25 10,.44 10,.84 7|n 0 6,.16 30,.25 22,.44 18,.84 13|w 0 10,.09 -44,.16 -56,.25 46,.44 48,.84 36|R 0 -14 8 0,.16 -12 10 0,.25 17 10 0,.48 17 10 0,.84 -13 9|L 0 12 -6 0,.16 -4 -10 2,.25 -13 -11 0,.48 -13 -11 0,.84 12 -7",
                        G(Arc, 0.16f, 0.25f, -120f, 74f, 150f, 0f, 1f), G(Jab, 0.34f, 0.40f, 0f, 0f, 330f, 55f, 0.8f));
                    m.Air = (a, o, t, glow) => a.NodWave(o, t - 0.19f, glow); break;
                case "plain-in": return new NodMove { Id = id, Say = "", From = 0, Stance = 1, Plain = true, Step = new NodachiMotion.Step { Dur = 0.5f, Next = 0.5f } };
                case "plain-out": return new NodMove { Id = id, Say = "", From = 1, Stance = 0, Plain = true, Step = new NodachiMotion.Step { Dur = 0.55f, Next = 0.55f } };
                default: throw new Exception("no Nodachi move " + id);
            }
            return m;
        }
    }

    public partial class ArenaApp
    {
        public class NodPress { public NodMove M; public float At; public V2 O; }
        public static readonly List<NodPress> NodPressed = new List<NodPress>();
        public static void NodBody(int slot, string s) { NjFire[WeaponId.Nodachi][slot] = (NjMove)s; }

        void NodMockFx(bool glow) { float now = KtClock; foreach (var n in NodPressed) { float t = now - n.At; if (t >= 0f && t <= n.M.Step.Dur + 0.9f) n.M.Air?.Invoke(this, n.O, t, glow); } }
        void NodMockFloor() { foreach (var n in NodPressed) { float t = KtClock - n.At; if (t >= 0f && t < n.M.Step.Dur + 1.1f) n.M.Floor?.Invoke(this, n.O, t); } }

        // --- What the unpicked moves throw up (from a place on the floor, seconds since; `glow`: the additive pass; the helpers are NodachiFxLook.cs's) ---
        /// Root: the seal on the floor under it, and the ring going out.
        public void NodSeal(V2 c, float a)
        {
            if (a < 0f || a > 0.7f) return; float g = NodOut(a / 0.12f), f = 1f - Mathf.Clamp01((a - 0.25f) / 0.45f); Arc(c, 34f * g, 2.2f, Game.NodJade.WithAlpha(0.9f * f), 32); Arc(c, 58f * g, 1.2f, Game.NodJade.WithAlpha(0.6f * f), 40); for (int i = 0; i < 8; i++) { V2 d = V2.FromAngle(i * MathX.Tau / 8f + 0.2f), e = V2.FromAngle(i * MathX.Tau / 8f + 0.2f + 0.16f * EfNoise(i)); Line(c + d * 8f, c + d * (40f * g), 3.2f, new Rgba(0.02f, 0.03f, 0.03f, 0.85f * f)); Line(c + d * 8f, c + d * (40f * g), 1.3f, Game.NodJade.WithAlpha(f)); Line(c + d * (40f * g), c + e * (70f * g), 1.6f, new Rgba(0.02f, 0.03f, 0.03f, 0.8f * f)); }
        }
        public void NodRoot(V2 c, float a, bool glow)
        {
            if (a < 0f || a > 0.6f) return; float u = Mathf.Clamp01(a / 0.4f), f = 1f - u; EfBegin(c, 8f);
            EfWave(c, 130f * NodOut(u), (glow ? 44f : 34f) * (0.3f + 0.7f * f), Game.NodJade.WithAlpha((glow ? 0.4f : 0.75f) * f)); if (!glow) EfWave(c, 127f * NodOut(u), 13f * f + 2f, Rgba.White.WithAlpha(0.9f * f));
            if (a < 0.12f) EfPuff(c, 10f, 34f * (1f - a / 0.16f), (glow ? Game.NodJade : Rgba.White).WithAlpha(0.85f * (1f - a / 0.12f)));
            if (!glow) for (int i = 0; i < 14; i++) { float v = a / (0.42f + 0.14f * EfNoise(i)); if (v >= 1f) continue; V2 q = c + V2.FromAngle(i * 2.4f) * (10f + 52f * NodOut(v)); EfShard(Nv(q, Mathf.Max(1f, 4f + 60f * v - 66f * v * v)), 3.6f, a * 8f + i, NodStone); } EfEnd();
        }

        public void NodHole(V2 c, float a) { if (a < 0f || a > 0.9f) return; float f = 1f - a / 0.9f, g = NodOut(a / 0.1f); for (int i = 0; i < 9; i++) { V2 d = V2.FromAngle(i * MathX.Tau / 9f + 0.3f * EfNoise(i)); Line(c, c + d * (g * (34f + 16f * EfNoise(i * 3))), 5f, new Rgba(0.02f, 0.02f, 0.03f, 0.9f * f)); Line(c, c + d * (g * (26f + 12f * EfNoise(i * 3))), 1.8f, Game.NodVermilion.WithAlpha(f)); } Circle(c, 11f * g, new Rgba(0.02f, 0.02f, 0.03f, 0.95f * f), 14); }
        public void NodUproot(V2 c, float a, bool glow)
        {
            if (a < 0f || a > 0.75f) return; EfBegin(c, 8f); if (a < 0.3f) { float u = a / 0.3f; EfPillar(c, 26f * (1f - u), 130f * NodOut(u), Game.NodVermilion.WithAlpha((glow ? 0.5f : 0.6f) * (1f - u))); EfWave(c, 180f * NodOut(u), 14f * (1f - u), Game.NodVermilion.WithAlpha((glow ? 0.3f : 0.55f) * (1f - u))); }
            if (!glow) for (int i = 0; i < 18; i++) { float v = a / (0.6f + 0.14f * EfNoise(i)); if (v >= 1f) continue; V2 q = c + V2.FromAngle(i * 2.4f - 2f * v) * (8f + (48f + 30f * EfNoise(i * 5)) * v); float z = Mathf.Max(0.5f, 3f + (150f + 50f * EfNoise(i * 3)) * v * (1f - v)); EfLevel(z); EfRock(q, (i % 3 == 0 ? 7.5f : 4.2f), i * 1.7f, NodStoneDark, NodStone, NodStoneLite, Game.NodVermilion.WithAlpha(0.7f * (1f - v)), 1f); }
            EfEnd(); NodDust(c, a, 1.2f, glow);
        }

        /// Noto: the click, then a cut across everyone near.
        public void NodClick(V2 o, float a, bool glow)
        {
            if (a >= 0f && a < 0.16f) { float u = a / 0.16f; Vector3 h = Nv(o + new V2(4f, -13f), 27f); EfBegin(o, 27f); float r = 34f * (1f - u); NodLens(h - new Vector3(r, 0f, 0f), h + new Vector3(r, 0f, 0f), glow ? 8f : 4f, (glow ? Game.NodJade : Rgba.White).WithAlpha(1f - u)); NodLens(h - new Vector3(0f, 0f, r), h + new Vector3(0f, 0f, r), glow ? 8f : 4f, (glow ? Game.NodJade : Rgba.White).WithAlpha(1f - u)); EfEnd(); }
            float b = a - 0.05f; if (b >= 0f && b < 0.4f) { float u = b / 0.4f; EfBegin(o, 6f); EfWave(o, 60f + 120f * NodOut(u), 7f * (1f - u) + 1f, Game.NodJade.WithAlpha((glow ? 0.3f : 0.5f) * (1f - u))); EfEnd(); }
            int k = 0;
            foreach (var e in game.Enemies.Values)
            {
                k++; if (e.Disp.DistanceTo(o) > 200f) continue; float c = a - 0.03f - 0.012f * k; if (c < 0f || c > 0.36f) continue; float u = c / 0.36f, w = c < 0.06f ? 3.2f : 10f * (1f - u) * (1f - u), g = NodOut(c / 0.05f); EfBegin(e.Disp, 26f);
                for (int s = 0; s < 2; s++) { float side = s == 0 ? 1f : -1f; Vector3 m = Nv(e.Disp, 22f), d = new Vector3(EfAcross(new Vector3(0f, 0f, 1f)).x * 0f + 34f, 10f * side, 26f * side) * (g * (s == 0 ? 1f : 0.8f)); NodLens(m - d, m + d, (glow ? 2.2f : 1.4f) * w, Game.NodJade.WithAlpha((glow ? 0.5f : 0.8f) * (1f - u))); if (!glow) NodLens(m - d, m + d, w * 0.6f, Rgba.White.WithAlpha(1f - u)); }
                EfEnd();
            }
        }

        /// Iai: the cut goes on without the blade.
        public void NodWave(V2 o, float a, bool glow)
        {
            if (a < 0f || a > 0.5f) return; float u = a / 0.5f, d = 90f + 250f * (1f - (1f - u) * (1f - u)), f = Mathf.Clamp01((1f - u) * 2.6f); EfBegin(o + new V2(d, 0f), 24f); const int n = 26; const float half = 0.62f;
            for (int i = 0; i < n; i++)
            {
                float v0 = -1f + 2f * i / n, v1 = -1f + 2f * (i + 1f) / n; Func<float, float, Vector3> at = (v, k) => { float w = 1f - v * v; return Nv(o + V2.FromAngle(v * half * (1f - 0.28f * u)) * (d - 40f * w * k - 14f * v * v), 24f + 11f * v - 4f * k * w); };
                EfSliceAt(new V2(at(v0, 0f).x, at(v0, 0f).y)); Rgba c = Game.NodVermilion, e = Rgba.White;
                if (glow) TmStrip(at(v0, 1.3f), at(v1, 1.3f), at(v1, -0.15f), at(v0, -0.15f), c.WithAlpha(0f), c.WithAlpha(0f), c.WithAlpha(0.6f * f), c.WithAlpha(0.6f * f));
                else { TmStrip(at(v0, 1f), at(v1, 1f), at(v1, 0f), at(v0, 0f), c.WithAlpha(0.05f * f), c.WithAlpha(0.05f * f), c.WithAlpha(0.9f * f), c.WithAlpha(0.9f * f)); TmStrip(at(v0, 0.3f), at(v1, 0.3f), at(v1, 0f), at(v0, 0f), c.WithAlpha(0.3f * f), c.WithAlpha(0.3f * f), e.WithAlpha(f), e.WithAlpha(f)); }
            }
            EfEnd();
        }
    }
}
