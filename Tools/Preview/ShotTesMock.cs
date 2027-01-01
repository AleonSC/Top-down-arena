using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// TESCLIP=<move>[+<move>...][,<every>[,<tail>]] (GPU=1 VIEW=3d; tesmock.sh runs it, 2 players): the Twin Tessen (Docs/TessenRework.md) in the real arena: its own moves played by the
// game (t1-t5 the Paper Crane, dance its Alt), and the mockups that weren't picked, acted out by the real figure and fans (TesMocks below; wave and moon: ShotTesPaper.cs). `wait:<s>` in the list stands.
// The game has nothing of those: tesmock.sh compiles copies of a few of its files that draw what they throw up.
static partial class Shot {
  static bool TesMockClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("TESCLIP"); if (env == null) return false;
    var inv = System.Globalization.CultureInfo.InvariantCulture; Func<string, string, string> var_ = (k, no) => Environment.GetEnvironmentVariable(k) ?? no;
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1; float tail = q.Length > 2 ? float.Parse(q[2], inv) : 0f; var list = q[0].Split('+'); V2 home = new V2(700f, 450f); float aim = float.Parse(var_("TESAIM", "0"), inv) * MathX.Pi / 180f;
    foreach (var pl in g.Players.Values) { pl.Stats = new Stats(); foreach (var sl in pl.Slots) sl.Id = AbilityId.None; }
    me.Kit = Kit.Ninja; me.Role = Role.Healer; me.Def = Defs.Get(Role.Healer); me.Weapon = Defs.WeaponOf(WeaponId.TwinTessen); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = aim; me.Combo = 0;
    var mate = g.Players.Values.FirstOrDefault(p => p != me); V2 mateAt = home + new V2(-88f, -46f);  // (a hurt teammate behind, for the healing petals)
    var spots = new[] { new V2(92f, -4f), new V2(128f, -48f), new V2(118f, 46f), new V2(62f, -88f), new V2(176f, 6f), new V2(206f, -58f) }; var foes = new List<Enemy>(); for (int i = 0; i < spots.Length; i++) spots[i] = V2.FromAngle(aim + spots[i].Angle) * spots[i].Length;
    Func<EnemyType, V2, Enemy> put = (type, at) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; return e; };
    foreach (var s in spots) foes.Add(put(EnemyType.Grunt, home + s)); var far = put(EnemyType.Brute, new V2(1500f, 80f));
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); float zoom = float.Parse(var_("TESZOOM", "3"), inv); var see = var_("TESLOOK", "50,-10").Split(','); V2 look = new V2(float.Parse(see[0], inv), float.Parse(see[1], inv)); Input.mousePosition = new Vector3(1275f, 5f, 0f); set("aimLine", false);
    var rattle = typeof(ArenaApp).GetMethod("Rattle", f2); var clock = typeof(ArenaApp).GetProperty("KtClock", f2);
    var steps = new List<string>(); int n = 0, at_ = 0; float next = 0f, end = 1e9f, pressed = 0f; string say = ""; TesMove now_ = null; V2 o = home, cam = home; ArenaApp.TesOn = true; bool still = var_("TESCAM", "") == "still";
    for (int i = -40; i < 3000; i++) {
      float now = i / 60f; if (now >= end - 0.001f) break;
      g.State = MatchState.Fighting; me.InvulnT = 9f; me.Hp = me.MaxHp; me.Flash = 0f; me.TtBreezeF = 0f; me.TtBreeze = 0; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Bullets.Clear();
      foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
      bool busy = now_ != null && now_.Hold && now - pressed < now_.Dur + 0.5f;
      for (int k = 0; k < foes.Count; k++) { var e = foes[k]; e.FireT = 99f; e.Hp = e.MaxHp; V2 d = o + spots[k] - e.Pos; float l = d.Length; if (i < 0) e.Pos = home + spots[k]; else if (!busy && e.AirT <= 0f && e.StunT <= 0f && l > 1f) e.Pos += d * Math.Min(0.07f, 3.4f / l); }  // (they close in again)
      HostInput = () => new PlayerInput { AimAt = me.Pos + V2.FromAngle(aim) * 240f };
      if (i >= 0 && now >= next - 0.001f) {
        if (at_ >= list.Length) { if (end > 1e8f) end = now + tail; }
        else if (list[at_].StartsWith("wait:")) next = now + float.Parse(list[at_++].Substring(5), inv);
        else {
          var m = now_ = TesMocks.Of(list[at_++]); say = m.Say; pressed = now; o = me.Pos; m.Done = 0; next = now + m.Next;
          if (m.Today > 5) g.TesDance(me); else if (m.Today > 0) g.TesToday(me, m.Today); else ArenaApp.TesPress(app, me, m, (float)clock.GetValue(app) + 1f / 60f, o);
        }
      }
      if (now_ != null) {
        float t = now - pressed;
        if (now_.Path != null) me.Pos = o + now_.PathAt(t);
        while (now_.Done < now_.Hits.Count && t >= now_.Hits[now_.Done].T - 0.001f) { var h = now_.Hits[now_.Done++]; int got = g.TesHit(me, h, now_.Path != null ? me.Pos : o, foes); if (got > 0 && h.Shake > 0f) rattle.Invoke(app, new object[] { h.Shake, 0.2f }); if (h.Petals > 0) g.TesPetalsTo(me, mate, h.Petals); }
        now_.Tick?.Invoke(g, me, o, t, foes);
      }
      if (mate != null) { mate.Pos = mate.Disp = mateAt + (cam - home) * 0f; mate.MaxHp = 300f; mate.Hp = 150f; mate.InvulnT = 9f; mate.Aim = 0f; mate.FireCd = 1f; }
      Step(host); me.InvulnT = 0f; me.Flash = 0f; me.Hp = me.MaxHp; if (now_ != null && now_.Path != null && now - pressed < now_.Dur + 0.3f) me.Pos = o + now_.PathAt(now - pressed); me.Disp = me.Pos; me.Aim = aim; far.Pos = far.Disp = new V2(1500f, 80f); far.FireT = 99f; foreach (var e in foes) e.Disp = e.Pos;
      if (mate != null) { mate.Pos = mate.Disp = mateAt; mate.InvulnT = 0f; mate.Flash = 0f; mate.Aim = 0f; }
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      cam += (me.Disp - cam) * 0.1f; if (i < 0 || still) cam = home; var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); set("camZoom", zoom); set("camFocus", cam + look - new V2(lean.X, -lean.Y)); set("trauma", 0f);
      if (i >= 0 && i % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(var_("TESSAY", "0") == "1" ? say + " " + (now - pressed).ToString("0.00") : ""); }
      else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    /// A hit: what stands within Reach of At (from where the move began; Here: from where it is now), Half either side of ahead.
    public sealed class TesHitAt { public float T, Reach, Half = MathX.Pi, Dmg, Knock, Launch, Stun, Shake, Line; public V2 At; public int Petals; }

    public sealed class TesMove
    {
        public string Id, Say, Body, R, L, Path; public int Today, Done; public float Dur, Next, LitFrom = 9f, LitTo, Reach, HideFrom = 9f, HideTo; public bool Hold; public float Big = 1f; public Rgba Wake = Game.TtPetal;
        public List<TesHitAt> Hits = new List<TesHitAt>(); public Action<ArenaApp, V2, float, bool> Air; public Action<ArenaApp, V2, float> Floor; public Action<ArenaApp, V2, float> Thrown; public Action<Game, Player, V2, float, List<Enemy>> Tick;
        float[][] path; public V2 PathAt(float t) { path = path ?? TesMocks.Keys(Path); var v = TesMocks.At(path, t); return new V2(v[0], v[1]); }
        public TessenPoses.Move Poses() => new TessenPoses.Move { Step = TessenPoses.Dance + 1, Dur = Dur, Next = Next, First = TesMocks.Keys(R)[0][0], LitFrom = LitFrom, LitTo = LitTo, Reach = Reach, Big = Big, Right = new KeyTrack(R), Left = L == "=" ? null : new KeyTrack(L), Body = Body };
    }

    public static partial class TesMocks
    {
        public static float[][] Keys(string s) => s.Split(',').Select(k => k.Trim().Split(' ').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray()).ToArray();
        /// Through its poses without swinging past any of them.
        public static float[] At(float[][] k, float t)
        {
            int w = k[0].Length - 1, n = k.Length; var v = new float[w]; if (t <= k[0][0] || n == 1) { Array.Copy(k[0], 1, v, 0, w); return v; } if (t >= k[n - 1][0]) { Array.Copy(k[n - 1], 1, v, 0, w); return v; }
            int i = 0; while (t > k[i + 1][0]) i++; float h = k[i + 1][0] - k[i][0], u = (t - k[i][0]) / h;
            for (int c = 1; c <= w; c++) { float m0 = Slope(k, i, c) * h, m1 = Slope(k, i + 1, c) * h, a = k[i][c], b = k[i + 1][c]; v[c - 1] = a * (1f + 2f * u) * (1f - u) * (1f - u) + m0 * u * (1f - u) * (1f - u) + b * u * u * (3f - 2f * u) + m1 * u * u * (u - 1f); }
            return v;
        }
        static float Slope(float[][] k, int i, int c) { if (i == 0 || i == k.Length - 1) return 0f; float a = (k[i][c] - k[i - 1][c]) / (k[i][0] - k[i - 1][0]), b = (k[i + 1][c] - k[i][c]) / (k[i + 1][0] - k[i][0]); return a * b <= 0f ? 0f : 2f * a * b / (a + b); }
        static string F(FormattableString s) => s.ToString(System.Globalization.CultureInfo.InvariantCulture);

        static TesMove New(string id, string say, float dur, float next, string path, string r, string l, string body) => new TesMove { Id = id, Say = say, Dur = dur, Next = next, Path = path, R = r, L = l, Body = body };
        static void Hit(TesMove m, float t, float dmg, float reach, float halfDeg = 180f, float knock = 0f, float launch = 0f, float stun = 0f, float shake = 0f, float x = 0f, int petals = 0, float line = 0f) => m.Hits.Add(new TesHitAt { T = t, Dmg = dmg, Reach = reach, Half = halfDeg * MathX.Pi / 180f, Knock = knock, Launch = launch, Stun = stun, Shake = shake, At = new V2(x, 0f), Petals = petals, Line = line });

        public const float CycFrom = 0.5f, CycTo = 1.55f;
        public static V2 CycAt(float t) => new V2(44f + 176f * TessenPoses.Soft((t - CycFrom) / 0.85f) + 18f * Mathf.Clamp01((t - CycFrom) / 1.05f), 12f * Mathf.Sin(5f * (t - CycFrom)));
        public const float FanFrom = 0.24f, FanTo = 1.06f;
        public static V2 FanAt(int s, float u) => new V2(18f + 300f * Mathf.Pow(Mathf.Sin(MathX.Pi * Mathf.Clamp01(u)), 0.9f), s * (20f * Mathf.Cos(MathX.Tau * u) + 84f * Mathf.Sin(MathX.Tau * u)));
        public const float DiveUp = 0.17f, DiveAt = 0.8f, DiveX = 134f;

        /// A fan's poses: "time, its hand (ahead, right, up), the way it points (round, up), its roll, how open". L "=": the right's, mirrored. Body: NinjaMoves.cs's language.
        public static TesMove Of(string id)
        {
            TesMove m;
            if (id == "dance") return new TesMove { Id = id, Say = "Swallow Dance", Today = 6, Dur = TessenMotion.DanceDur(4), Next = TessenMotion.DanceNext(4), Hold = true };
            if (id.Length == 2 && id[0] == 't') { int i = id[1] - '0'; var own = TessenMotion.Of(i); return new TesMove { Id = id, Say = own.Name, Today = i, Dur = own.Dur, Next = own.Next, Hold = i == 2 || i == 5 }; }
            switch (id)
            {
                // --- The dance ------------------------------------------------------------------------------------------------------
                case "snap":  // both fans slapped shut, and the iron ends driven in
                    m = New(id, "Iron Snap", 0.34f, 0.34f, null, ".06 -2 17 33 60 20 70 1.05,.1 0 9 31 18 5 80 .1,.13 -1 9 30 6 0 90 .08,.18 25 5 30 -3 -2 90 .08,.25 24 5 30 -2 -2 90 .08,.34 12 11 27 40 0 30 .2", "=",
                        "c 0 1,.1 2,.18 9,.25 9,.38 1|n 0 0,.1 -14,.18 32,.25 28,.38 5|w 0 0|s 0 0|u 0 0|R 0 -5 4 0,.1 -7 5 0,.18 -15 6 0,.26 -15 6 0,.38 0 1.5 0|L 0 5 -4 5,.1 6 -5 11,.18 14 -5 0,.26 14 -5 0,.38 5 -4 10.5");
                    Hit(m, 0.17f, 18f, 130f, line: 34f, stun: 0.6f, shake: 0.14f); m.Air = (a, o, t, glow) => a.TesSnap(o, t, glow); return m;
                case "scoop":  // from the floor up with both: the wind under them
                    m = New(id, "Updraft", 0.44f, 0.44f, null, ".07 -12 18 20 140 -25 0 1,.13 -2 20 9 70 -42 0 1.05,.19 19 12 13 14 -24 0 1.1,.25 20 10 42 8 50 0 1.1,.33 6 14 54 16 84 0 1,.44 9 14 34 50 20 0 .3", "=",
                        "c 0 2,.08 10,.14 13,.2 7,.27 -1,.34 -1,.48 0|n 0 6,.08 26,.14 34,.2 16,.27 -18,.34 -14,.48 3|w 0 0|s 0 0|u .19 0,.28 9,.36 6,.44 0|R 0 -4 4 0,.13 -9 9 0,.2 -6 7 0,.28 -3 4 3,.44 0 1.5 0|L 0 5 -4 4,.13 9 -9 0,.2 9 -7 0,.28 5 -4 9,.44 5 -4 10.5");
                    m.LitFrom = 0.1f; m.LitTo = 0.31f; m.Reach = 46f; m.Wake = Game.TtWind; Hit(m, 0.2f, 14f, 120f, 50f, launch: 0.5f, shake: 0.1f); m.Floor = (a, o, t) => a.TesRing(o + new V2(84f, 0f), t - 0.18f, 46f, Game.TtWind, 0.4f); m.Air = (a, o, t, glow) => a.TesDraft(o + new V2(84f, 0f), t - 0.18f, glow); return m;
                case "storm":  // cut after cut on the walk, then both flung open
                {
                    string r = "", l = ""; for (int i = 0; i < 7; i++) { float a = 0.03f + 0.085f * i; bool rt = i % 2 == 0; string up = F($"{a + 0.03f:0.000} 4 20 42 70 30 -35 1,"), dn = F($"{a + 0.085f:0.000} 20 -6 20 -52 -16 -35 1,"); string up2 = F($"{a + 0.03f:0.000} 4 -20 42 -70 30 35 1,"), dn2 = F($"{a + 0.085f:0.000} 20 6 20 52 -16 35 1,"); if (rt) r += up + dn; else l += up2 + dn2; }
                    r += ".75 2 -9 34 -96 8 0 1.1,.83 23 15 32 34 6 0 1.2,.93 23 16 32 38 6 0 1.15,1.1 9 12 26 55 0 0 .25"; l += ".75 2 9 34 96 8 0 1.1,.83 23 -15 32 -34 6 0 1.2,.93 23 -16 32 -38 6 0 1.15,1.1 9 -12 26 -55 0 0 .25";
                    m = New(id, "Petal Storm", 1.1f, 1.02f, ".04 0 0,.62 30 0,.84 30 0,1.06 0 0", r, l, "c 0 4,.6 5,.74 10,.83 6,.95 6,1.1 0|n 0 16,.6 20,.74 10,.83 24,.95 18,1.1 3|w .06 24,.145 -24,.23 24,.315 -24,.4 24,.485 -24,.57 24,.74 0,1.1 10|s 0 0|u .76 0,.8 3,.84 0"
                        + "|R .04 -8 5 0,.14 8 5 4,.23 2 5 0,.32 -6 5 2,.42 8 5 4,.52 0 5 0,.62 -9 6 0,.83 -14 8 0,.95 -14 8 0,1.1 0 1.5 0|L .04 8 -5 0,.14 -6 -5 1,.23 4 -5 5,.32 9 -5 0,.42 0 -5 0,.52 8 -5 5,.62 12 -6 0,.83 13 -8 0,.95 13 -8 0,1.1 5 -4 10.5");
                    m.LitFrom = 0.02f; m.LitTo = 0.9f; m.Reach = 34f; for (int i = 0; i < 7; i++) Hit(m, 0.08f + 0.085f * i, 5f, 112f, 50f, shake: 0.05f); Hit(m, 0.8f, 20f, 170f, 55f, knock: 130f, shake: 0.24f, petals: 6);
                    m.Air = (a, o, t, glow) => { a.TesCuts(t, glow); a.TesFlecks(t, 0.05f, 0.7f, glow); a.TesBlast(o + new V2(30f, 0f), t - 0.79f, 180f, 0.95f, glow); }; return m;
                }
                // --- The Alts ------------------------------------------------------------------------------------------------------
                case "cyclone":  // spun up and let go: it walks off through them, and they go up with it
                    m = New(id, "Petal Cyclone", 1.05f, 1f, null, ".08 -6 22 22 120 -10 15 1.1,.2 4 27 20 82 -4 15 1.1,.44 4 27 40 82 18 15 1.1,.54 24 9 34 12 6 0 1.2,.8 23 10 33 16 6 0 1.15,1.05 9 12 26 55 0 0 .25", "=",
                        "y 0 0,.08 -40,.3 340,.5 720|c 0 4,.08 11,.2 3,.44 0,.54 9,.8 8,1.05 0|n 0 6,.08 20,.2 0,.44 -4,.54 30,.8 24,1.05 3|w 0 0|s 0 0|u .1 0,.28 9,.42 10,.52 0|R 0 -4 4 0,.08 -8 8 0,.2 -2 2 2,.44 -2 2 2,.54 -15 7 0,.8 -15 7 0,1.05 0 1.5 0|L 0 5 -4 6,.08 9 -7 0,.2 5 -6 12,.44 5 -6 12,.54 14 -6 0,.8 14 -6 0,1.05 5 -4 10.5");
                    m.Hold = true; m.LitFrom = 0.06f; m.LitTo = 0.62f; m.Reach = 30f; m.Wake = Game.TtWind; for (int i = 0; i < 6; i++) Hit(m, 0.68f + 0.14f * i, 5f, 0f); Hit(m, CycTo, 20f, 120f, shake: 0.22f, x: 238f, petals: 8);
                    m.Tick = (g, me, o, t, foes) => g.TesCyclone(me, o, t, foes); m.Air = (a, o, t, glow) => a.TesCyclone(o, t, glow); m.Floor = (a, o, t) => a.TesCycloneFloor(o, t); return m;
                case "swallows":  // both thrown: out wide, across each other, and back into the hands
                    m = New(id, "Twin Swallows", 1.3f, 1.25f, null, ".15 12 -11 33 -105 6 10 1.1,.24 20 22 32 40 4 10 1.1,1.05 17 20 34 30 6 10 1.1,1.14 2 25 31 92 2 10 1,1.3 9 12 26 55 0 0 .25", "=",
                        "c 0 2,.14 7,.24 9,.5 5,.95 4,1.06 7,1.3 0|n 0 4,.14 20,.24 34,.5 14,.95 10,1.06 4,1.3 3|w 0 0,.14 -12,.24 12,.5 0|s 0 0|u 0 0|R 0 -4 4 0,.14 -9 5 0,.24 -15 7 0,.95 -12 7 0,1.06 -12 7 0,1.3 0 1.5 0|L 0 5 -4 6,.14 8 -5 2,.24 14 -6 0,.95 12 -6 0,1.06 10 -6 0,1.3 5 -4 10.5");
                    m.Hold = true; m.LitFrom = 0.16f; m.LitTo = 0.26f; m.HideFrom = FanFrom; m.HideTo = FanTo; m.Hits.Add(new TesHitAt { T = 1.06f, Petals = 6 }); m.Tick = (g, me, o, t, foes) => g.TesSwallows(me, o, t, foes); m.Air = (a, o, t, glow) => a.TesSwallows(o, t, glow); m.Thrown = (a, o, t) => a.TesThrown(o, t); return m;
                case "crane":  // up on one beat of both fans, a wing each, and down on the far side
                    m = New(id, "Crane Dive", 1.3f, 1.25f, ".16 0 0,.36 18 0,.64 42 0,.8 134 0,.9 134 0", ".11 2 19 52 62 58 0 1.15,.2 0 25 14 84 -36 0 1.2,.33 -2 26 46 92 34 0 1.15,.45 0 27 24 88 -12 0 1.15,.62 -10 22 48 118 42 0 1.15,.73 14 14 48 30 42 0 1.15,.81 23 10 13 14 -24 0 1.2,1.02 22 11 13 18 -20 0 1.15,1.3 9 12 26 55 0 0 .25", "=",
                        "c 0 2,.11 12,.2 0,.36 -2,.7 0,.8 14,1.02 12.5,1.3 0|n 0 4,.11 24,.2 -6,.36 -12,.62 4,.72 42,.8 44,1.02 38,1.3 3|w 0 0|s 0 0|u .15 0,.34 54,.5 60,.63 62,.8 0|R 0 -4 4 0,.11 -8 7 0,.22 -7 4 -2,.4 -13 3 4,.66 -16 3 8,.79 -15 9 0,1.04 -15 9 0,1.3 0 1.5 0|L 0 5 -4 5,.11 8 -7 0,.22 3 -4 4,.4 6 -4 12,.66 2 -4 10,.79 13 -10 0,1.04 13 -10 0,1.3 5 -4 10.5");
                    m.Hold = true; m.LitFrom = 0.1f; m.LitTo = 0.9f; m.Reach = 20f; Hit(m, 0.18f, 10f, 100f, knock: 46f, shake: 0.1f); Hit(m, DiveAt, 34f, 130f, knock: 50f, launch: 0.45f, shake: 0.34f, petals: 8);
                    m.Floor = (a, o, t) => { a.TesRing(o, t - 0.17f, 96f, Game.TtWind, 0.45f); a.TesCrest(o + new V2(DiveX + 14f, 0f), t - DiveAt); }; m.Air = (a, o, t, glow) => a.TesDive(o, t, glow); return m;
                default: return Paper(id) ?? throw new Exception("no Twin Tessen move " + id);
            }
        }
    }

    public partial class Game
    {
        public void TesToday(Player p, int step) { p.Combo = p.Combo & ~7 | (step - 1); p.ComboT = 1f; p.FireCd = 0f; FireTessen(p, p.Aim, 1f, 0); }
        public void TesDance(Player p) { p.TtDanceCd = 0f; p.TtDanceN = 0; HostTessenDash(p, WeaponAlt.SwallowDance); }
        public void TesPetalsTo(Player p, Player to, int n) { if (to != null) BroadcastFx(FxKind.TessenPetals, p.Pos, new V2(to.Id, n), TtPetal, p.Id, TtPetalFlight + 0.15f, Sfx.None); }
        void TesHurt(Player p, Enemy e, float dmg, V2 dir, TesHitAt h) { WeaponHurt(e, dmg, p.Id); if (h == null) return; if (h.Knock > 0f) KnockEnemy(e, dir * h.Knock); if (h.Launch > 0f) Launch(e, h.Launch); if (h.Stun > 0f) Stun(e, h.Stun); }
        public int TesHit(Player p, TesHitAt h, V2 o, List<Enemy> foes)
        {
            int n = 0; V2 c = o + h.At;
            foreach (var e in foes)
            {
                V2 d = e.Pos - c; float l = d.Length, r = e.Def.Radius; bool on = h.Line > 0f ? d.X > -r && d.X < h.Reach + r && Math.Abs(d.Y) < h.Line + r : h.Reach > 0f ? l < h.Reach + r && (h.Half > 3.1f || Math.Abs(d.Angle) < h.Half + 0.15f) : e.LiftZ > 8f;
                if (h.Dmg <= 0f || !on) continue; n++; TesHurt(p, e, h.Dmg, l > 1f ? d / l : new V2(1f, 0f), h);
            }
            return n;
        }

        readonly Dictionary<int, float> tesAng = new Dictionary<int, float>();
        /// What it reaches is drawn in, carried up and round, and dropped in a ring where it ends.
        public void TesCyclone(Player p, V2 o, float t, List<Enemy> foes)
        {
            if (t < 0.02f) tesAng.Clear(); if (t < TesMocks.CycFrom || t > TesMocks.CycTo + 0.02f) return; V2 c = o + TesMocks.CycAt(t); bool over = t >= TesMocks.CycTo - 0.01f;
            foreach (var e in foes)
            {
                V2 d = e.Pos - c; float l = d.Length; bool up = tesAng.TryGetValue(e.Id, out float took); if (!up && l > 116f) continue; if (!up && l > 60f) { e.Pos -= d / l * Math.Min(8f, l - 54f); continue; } if (!up) tesAng[e.Id] = took = t;
                if (over) { if (e.LiftZ > 0f) { e.AirFrom = e.LiftZ; e.AirMax = e.AirT = 0.45f; e.LiftZ = 0f; KnockEnemy(e, (l > 1f ? d / l : new V2(1f, 0f)) * 60f); } continue; }
                float s = t - took; V2 to = c + V2.FromAngle(-8.5f * t + 1.05f * foes.IndexOf(e)) * (34f + 9f * (foes.IndexOf(e) % 3)); e.Pos += (to - e.Pos) * (0.1f + 0.4f * TessenPoses.Soft(s / 0.3f)); e.LiftZ = (36f + 15f * foes.IndexOf(e)) * TessenPoses.Soft(s / 0.35f) + 5f * Mathf.Sin(6f * s + e.Id);
            }
        }

        readonly Dictionary<int, float> tesCut = new Dictionary<int, float>();
        public void TesSwallows(Player p, V2 o, float t, List<Enemy> foes)
        {
            if (t < 0.02f) tesCut.Clear(); if (t < TesMocks.FanFrom || t > TesMocks.FanTo) return; float u = (t - TesMocks.FanFrom) / (TesMocks.FanTo - TesMocks.FanFrom);
            foreach (var e in foes) for (int s = -1; s <= 1; s += 2) { V2 c = o + TesMocks.FanAt(s, u); int k = e.Id * 2 + (s > 0 ? 1 : 0); if (e.Pos.DistanceTo(c) > 34f + e.Def.Radius || tesCut.TryGetValue(k, out float was) && t - was < 0.25f) continue; tesCut[k] = t; V2 way = (TesMocks.FanAt(s, u + 0.02f) - TesMocks.FanAt(s, u)).Normalized(); TesHurt(p, e, 12f, way, null); KnockEnemy(e, way * 9f); }
        }
    }

    public partial class ArenaApp
    {
        public static bool TesOn; public sealed class TesWas { public TesMove M; public float At; public V2 O; } static readonly List<TesWas> tesAll = new List<TesWas>();
        /// Its poses and its body are played as any press is (TwinTessenLook.cs).
        public static void TesPress(ArenaApp a, Player p, TesMove m, float at, V2 o) { tesAll.Add(new TesWas { M = m, At = at, O = o }); TtBegins(a.TtSeen(p), new TtPress { M = m.Poses(), At = at, O = o, Aim = 0f }); }
        /// TtFans: they're thrown.
        bool TesGone(Player p) { if (!TesOn || p.Id != game.MyId) return false; foreach (var w in tesAll) { float t = KtClock - w.At; if (t >= w.M.HideFrom && t < w.M.HideTo) return true; } return false; }

        void TesFx(bool glow) { if (!TesOn) return; foreach (var w in tesAll) { float t = KtClock - w.At; if (t >= 0f && t < w.M.Dur + 1.4f) w.M.Air?.Invoke(this, w.O, t, glow); } }
        void TesFloor() { if (!TesOn) return; foreach (var w in tesAll) { float t = KtClock - w.At; if (t >= 0f && t < w.M.Dur + 1.4f) w.M.Floor?.Invoke(this, w.O, t); } }
        void TesLoose(Player p) { if (!TesOn || p.Id != game.MyId) return; foreach (var w in tesAll) { float t = KtClock - w.At; if (t >= 0f && t < w.M.Dur) w.M.Thrown?.Invoke(this, w.O, t); } }

        // --- What the moves throw up (from a place on the floor, seconds since; `glow`: the additive pass) ------------------------------------
        public void TesRing(V2 c, float a, float r, Rgba col, float life) => TtRing(c, a, r, col, life);
        public void TesCrest(V2 c, float a)  // a crane's spread tail left in the floor
        {
            if (a < 0f || a > 1.1f) return; float g = Game.TtEase(a / 0.14f), f = 1f - Mathf.Clamp01((a - 0.3f) / 0.8f); for (int i = 0; i < 18; i++) { float w = i * MathX.Tau / 18f, l = (i % 2 == 0 ? 112f : 84f) * g; V2 d = V2.FromAngle(w); V2 n = d.Orthogonal(), x0 = c + d * (18f * g), x1 = c + d * (18f + (l - 18f) * 0.55f), x2 = c + d * (18f + (l - 18f) * 0.84f), x3 = c + d * l; SetColor((i % 2 == 0 ? Game.TtPetal : Game.TtPaper).WithAlpha(0.42f * f)); Tri(x0, x1 + n * 6f, x1 - n * 6f); Tri(x1 - n * 6f, x1 + n * 6f, x2 + n * 7f); Tri(x1 - n * 6f, x2 + n * 7f, x2 - n * 7f); Tri(x2 - n * 7f, x2 + n * 7f, x3); Line(c + d * 18f, c + d * (l - 6f), 1.4f, new Rgba(0.1f, 0.1f, 0.16f, 0.6f * f)); } Arc(c, 24f * g, 2.5f, Game.TtSun.WithAlpha(0.9f * f), 28); TtRing(c, a, 134f, Game.TtPaper, 0.4f);
        }

        public void TesSnap(V2 o, float t, bool glow)
        {
            float a = t - 0.095f; if (a >= 0f && a < 0.1f) { float u = a / 0.1f; V2 c = o + new V2(13f, 0f); EfBegin(c, 31f); EfPuff(c, 31f, 13f * (1f - u), (glow ? Game.TtGold : Rgba.White).WithAlpha(0.8f * (1f - u))); EfEnd(); }
            a = t - 0.155f; if (a < 0f || a > 0.2f) return; float w = 1f - a / 0.2f; EfBegin(o + new V2(80f, 0f), 29f);
            for (int s = -1; s <= 1; s += 2) { Vector3 p = TtUp(o + new V2(34f, s * 6f), 29f), e = TtUp(o + new V2(132f + 10f * (1f - w), s * 3f), 28f); TtLens(p, e, (glow ? 15f : 7f) * w, Game.TtWind.WithAlpha((glow ? 0.4f : 0.8f) * w)); if (!glow) TtLens(p, e, 3f * w, Rgba.White.WithAlpha(w)); }
            float h = Game.TtEase(a / 0.12f); EfHoop(o + new V2(126f, 0f), 27f, 20f * h, 3f * w, Rgba.White.WithAlpha(0.7f * w), 20);
            if (!glow) for (int i = 0; i < 10; i++) { V2 d = V2.FromAngle(i * MathX.Tau / 10f + 0.3f); Vector3 k = TtUp(o + new V2(124f, 0f) + d * (8f + 26f * h), 27f + 10f * EfNoise(i) * h); EfBar(k, k + TtUp(d * (9f * w), 0f), 2f, 0.3f, Game.TtGold.WithAlpha(w), Game.TtGold.WithAlpha(0f)); } EfEnd();
        }

        public void TesDraft(V2 c, float a, bool glow)
        {
            if (a < 0f || a > 0.6f) return; float u = a / 0.6f, f = 1f - u; EfBegin(c, 20f);
            for (int k = 0; k < 7; k++) { float v = Mathf.Clamp01(u * 1.5f - k * 0.07f); if (v <= 0f || v >= 1f) continue; float r = 50f - 4f * k + 12f * v, z0 = 120f * Game.TtEase(v), ang = k * 2.2f + 8f * a; const int n = 12; Vector3 was = Vector3.zero; for (int i = 0; i <= n; i++) { float w = i / (float)n; Vector3 q = TtUp(c + V2.FromAngle(ang + 2.4f * w) * r, z0 * (0.55f + 0.45f * w)); if (i > 0) EfBar(was, q, (glow ? 8f : 4f) * w, (glow ? 8f : 4f) * w, (k % 2 == 0 ? Game.TtWind : Game.TtPaper).WithAlpha((glow ? 0.22f : 0.7f) * (1f - v) * w), (k % 2 == 0 ? Game.TtWind : Game.TtPaper).WithAlpha((glow ? 0.22f : 0.7f) * (1f - v) * w)); was = q; } }
            EfEnd(); if (!glow) { TtPuffs(c, a, 1.1f, 62f); TtBurst(c, a, 16, 46f, 74f, 0.5f, 5); }
        }

        /// Petal Storm's cuts: a crescent for each, down from one side and then the other.
        public void TesCuts(float t, bool glow)
        {
            var me = game.Players[game.MyId];
            for (int k = 0; k < 7; k++)
            {
                float a = t - 0.045f - 0.085f * k; if (a < 0f || a > 0.17f) continue; float s = k % 2 == 0 ? 1f : -1f, head = Game.TtEase(a / 0.07f), f = 1f - TessenPoses.Soft(a / 0.17f), lift = k % 3 * 5f; const int n = 14; V2 c = me.Disp + new V2(6f, 0f); EfBegin(c + new V2(60f, 0f), 28f); Vector3 p0 = Vector3.zero, p1 = Vector3.zero, p2 = Vector3.zero;
                for (int i = 0; i <= n; i++) { float w = i / (float)n * head, g = s * (1.05f - 2.1f * w), thin = Mathf.Sin(MathX.Pi * (i / (float)n)); V2 d = V2.FromAngle(g); float z = 50f - 38f * w + lift; Vector3 q0 = TtUp(c + d * (88f - 30f * thin), z + 3f), q1 = TtUp(c + d * 88f, z), q2 = TtUp(c + d * (88f - 6f * thin), z); if (i > 0) { EfSliceAt(c + d * 70f); Rgba b = k % 2 == 0 ? Game.TtPetal : Game.TtWind.Mix(Game.TtPaper, 0.5f); float al = (glow ? 0.35f : 0.7f) * f; TmStrip(p0, q0, q1, p1, b.WithAlpha(0f), b.WithAlpha(0f), b.WithAlpha(al), b.WithAlpha(al)); if (!glow) TmStrip(p2, q2, q1, p1, Rgba.White.WithAlpha(0.3f * f), Rgba.White.WithAlpha(0.3f * f), Rgba.White.WithAlpha(f), Rgba.White.WithAlpha(f)); } p0 = q0; p1 = q1; p2 = q2; } EfEnd();
            }
        }

        public void TesFlecks(float t, float from, float to, bool glow) { if (glow || t < from || t > to + 0.35f) return; var me = game.Players[game.MyId]; EfBegin(me.Disp + new V2(70f, 0f), 24f); for (int i = 0; i < 26; i++) { float b = from + (to - from) * i / 26f, v = (t - b) / 0.38f; if (v <= 0f || v >= 1f) continue; V2 q = me.Disp + V2.FromAngle(0.75f * EfNoise(i * 3)) * (38f + 84f * Game.TtEase(v)); TtLeaf(TtUp(q, 26f + 20f * EfNoise(i * 7) + 8f * v), i + 9f * t, 4.4f, TtPink(i).WithAlpha(1f - v)); } EfEnd(); }

        /// A front of petals blown out ahead, `half` either side.
        public void TesBlast(V2 o, float a, float reach, float half, bool glow)
        {
            if (a < 0f || a > 0.55f) return; float u = a / 0.55f, f = 1f - u, r = 30f + (reach - 30f) * Game.TtEase(u * 1.3f); EfBegin(o + new V2(r * 0.7f, 0f), 16f); EfWave(o, r, (glow ? 50f : 42f) * f + 6f, Game.TtPetal.WithAlpha((glow ? 0.35f : 0.7f) * f), 30, -half, 2f * half, 0.6f); if (!glow) EfWave(o, r - 5f, 14f * f + 3f, Rgba.White.WithAlpha(0.9f * f), 30, -half, 2f * half, 0.4f);
            if (!glow) for (int i = 0; i < 34; i++) { float g = half * EfNoise(i * 3), d = r * (0.45f + 0.55f * Mathf.Abs(EfNoise(i * 5 + 1))); TtLeaf(TtUp(o + V2.FromAngle(g) * d, 12f + 26f * Mathf.Abs(EfNoise(i * 7)) + 14f * u), i + 8f * a, 5f, TtPink(i).WithAlpha(Mathf.Clamp01(f * 1.6f))); }
            for (int i = 0; i < 12; i++) { V2 d = V2.FromAngle(-half + 2f * half * (i + 0.5f) / 12f); EfBar(TtUp(o + d * r, 20f), TtUp(o + d * (r - 46f * f), 20f), glow ? 5f : 2.4f, 0.3f, Game.TtWind.WithAlpha((glow ? 0.3f : 0.7f) * f), Game.TtWind.WithAlpha(0f)); } EfEnd();
        }

        public void TesCycloneFloor(V2 o, float t) { if (t < TesMocks.CycFrom) return; float on = Mathf.Clamp01((t - TesMocks.CycFrom) / 0.2f) * (1f - Mathf.Clamp01((t - TesMocks.CycTo) / 0.25f)); V2 c = o + TesMocks.CycAt(Mathf.Min(t, TesMocks.CycTo)); if (on > 0f) { for (int k = 0; k < 3; k++) Arc(c, 30f + 24f * k, 3.5f - k, (k == 1 ? Game.TtPaper : Game.TtWind).WithAlpha((0.7f - 0.18f * k) * on), 24, -t * (13f - 2f * k) + k * 2f, 3.6f); Circle(c, 30f * on, new Rgba(0.02f, 0.04f, 0.06f, 0.35f * on), 24); } TtRing(c, t - TesMocks.CycTo, 130f, Game.TtWind, 0.45f); }
        /// The whirlwind: bands of wind round a waist that sways, petals and dust carried up it.
        public void TesCyclone(V2 o, float t, bool glow)
        {
            var me = game.Players[game.MyId]; float spin = t < 0.55f ? Mathf.Clamp01((t - 0.06f) / 0.2f) * Mathf.Clamp01((0.58f - t) / 0.08f) : 0f;
            if (spin > 0f) { EfBegin(me.Disp, 20f); for (int k = 0; k < 4; k++) EfHoop(me.Disp, 8f + 13f * k, 46f + 5f * k, glow ? 9f : 4.5f, (k % 2 == 0 ? Game.TtWind : Game.TtPaper).WithAlpha((glow ? 0.2f : 0.55f) * spin), 24, t * 20f + k * 1.7f, 2.6f); EfEnd(); }
            float a = t - TesMocks.CycFrom; if (a < 0f) return; float end = t - TesMocks.CycTo, on = TessenPoses.Soft(a / 0.22f) * (1f - Mathf.Clamp01(end / 0.16f)), grow = Game.TtEase(a / 0.35f), puff = end > 0f ? 1f + 1.1f * Game.TtEase(end / 0.16f) : 1f; V2 c = o + TesMocks.CycAt(Mathf.Min(t, TesMocks.CycTo));
            if (on > 0.01f)
            {
                EfBegin(c, 50f); const int bands = 15, n = 18; const float tall = 132f;
                if (!glow) for (int k = 0; k < 9; k++) { float h = k / 9f, h1 = (k + 1f) / 9f; Func<float, float> wide = x => (17f + 45f * x * x + 9f * x) * puff * (0.5f + 0.5f * grow) * 0.94f; Vector3 b0 = Vector3.zero, b1 = Vector3.zero; for (int i = 0; i <= 20; i++) { V2 d = V2.FromAngle(i * MathX.Tau / 20f); Func<float, V2> mid = x => c + new V2(8f * Mathf.Sin(3f * x + 6f * t), 6f * Mathf.Cos(3f * x + 5f * t)) * x; Vector3 q0 = TtUp(mid(h) + d * wide(h), tall * h * grow), q1 = TtUp(mid(h1) + d * wide(h1), tall * h1 * grow); if (i > 0) { float al = (0.15f + 0.07f * Mathf.Sin(i * 1.26f + t * 16f + k)) * on; Rgba w0 = Game.TtWind.Mix(Rgba.White, 0.35f); TmStrip(b0, q0, q1, b1, w0.WithAlpha(al * (1f - 0.7f * h)), w0.WithAlpha(al * (1f - 0.7f * h)), w0.WithAlpha(al * (1f - 0.7f * h1)), w0.WithAlpha(al * (1f - 0.7f * h1))); } b0 = q0; b1 = q1; } }
                for (int k = 0; k < bands; k++)
                {
                    float h = (k + 0.5f) / bands, a0 = -t * (19f - 7f * h) + k * 2.3f, sweep = 3.5f; Rgba col = k % 3 == 0 ? Game.TtPetal : k % 3 == 1 ? Game.TtWind : Game.TtPaper; Vector3 p0 = Vector3.zero, p1 = Vector3.zero;
                    for (int i = 0; i <= n; i++)
                    {
                        float w = i / (float)n, hh = h + 0.1f * w, r = (17f + 45f * hh * hh + 9f * hh) * puff * (0.5f + 0.5f * grow), fade = Mathf.Sin(MathX.Pi * Mathf.Clamp01(w * 0.96f + 0.02f)); V2 m = c + new V2(8f * Mathf.Sin(3f * hh + 6f * t), 6f * Mathf.Cos(3f * hh + 5f * t)) * hh, d = V2.FromAngle(a0 + sweep * w); float z = tall * hh * grow; Vector3 q0 = TtUp(m + d * r, z), q1 = TtUp(m + d * (r + 3f), z + (glow ? 15f : 10f) * (0.5f + 0.7f * hh));
                        if (i > 0) { EfSliceAt(m + d * r); float al = (glow ? 0.16f : 0.5f) * on * fade; TmStrip(p0, q0, q1, p1, col.WithAlpha(al), col.WithAlpha(al), col.WithAlpha(0.1f * al), col.WithAlpha(0.1f * al)); if (!glow) EfBar(p0, q0, 1.5f, 1.5f, col.Mix(Rgba.White, 0.6f).WithAlpha(1.5f * al), col.Mix(Rgba.White, 0.6f).WithAlpha(1.5f * al)); }
                        p0 = q0; p1 = q1;
                    }
                }
                if (!glow)
                {
                    for (int i = 0; i < 38; i++) { float h = Mathf.Repeat(t * (0.7f + 0.3f * Mathf.Abs(EfNoise(i))) + i * 0.618f, 1f), r = (24f + 52f * h * h + 10f * h + 8f * EfNoise(i * 3)) * puff; TtLeaf(TtUp(c + V2.FromAngle(-t * (13f - 5f * h) + i * 2.4f) * r, tall * h * grow + 4f), i + 9f * t, 5f, TtPink(i).WithAlpha(on * Mathf.Clamp01((1f - h) * 4f))); }
                    for (int i = 0; i < 14; i++) { float f = Mathf.Repeat(t * 1.8f + i * 0.383f, 1f); EfPuff(c + V2.FromAngle(-t * 10f + i * 1.7f) * (74f - 50f * f), 3f + 16f * f, 6f + 6f * (1f - f), new Rgba(0.62f, 0.66f, 0.72f, 0.28f * on * f)); }
                }
                EfEnd();
            }
            if (end >= 0f) { float u = end / 0.4f; if (u < 1f) { EfBegin(c, 10f); EfWave(c, 130f * Game.TtEase(u), (glow ? 44f : 34f) * (1f - u), Game.TtWind.WithAlpha((glow ? 0.35f : 0.7f) * (1f - u))); if (!glow) EfWave(c, 126f * Game.TtEase(u), 12f * (1f - u), Rgba.White.WithAlpha(0.9f * (1f - u))); EfEnd(); } if (!glow) TtBurst(c, end, 40, 130f, 92f, 0.75f, 3); }
        }

        /// The thrown fans, flat and spinning; they turn into the hands at the end.
        public void TesThrown(V2 o, float t)
        {
            if (t < TesMocks.FanFrom || t >= TesMocks.FanTo) return; float u = (t - TesMocks.FanFrom) / (TesMocks.FanTo - TesMocks.FanFrom);
            for (int s = -1; s <= 1; s += 2) { V2 at = o + TesMocks.FanAt(s, u); float a0 = s * t * 30f; for (int i = 0; i < 9; i++) WpLoose("TessenLeaf", at, a0 + (i - 4f) * 0.34f, 29f + 0.1f * i, 1f, 1.5f); WpLoose("TessenGuard", at, a0 - 1.5f, 29f, 1f, 1.5f); WpLoose("TessenGuard", at, a0 + 1.5f, 30f, 1f, 1.5f); }
        }
        public void TesSwallows(V2 o, float t, bool glow)
        {
            float a = t - TesMocks.FanFrom, len = TesMocks.FanTo - TesMocks.FanFrom; if (a < 0f || a > len + 0.3f) return; float u = a / len;
            for (int s = -1; s <= 1; s += 2)
            {
                EfBegin(o + TesMocks.FanAt(s, Mathf.Min(u, 1f)), 29f); const int n = 20; Vector3 p0 = Vector3.zero, p1 = Vector3.zero; Rgba col = s > 0 ? Game.TtPetal : Game.TtWind;
                for (int i = 0; i <= n; i++) { float v = u - 0.3f * i / n, k = v < 0f || v > 1f ? 0f : 1f - i / (float)n; float vv = Mathf.Clamp01(v); V2 c = TesMocks.FanAt(s, vv), w = (TesMocks.FanAt(s, vv + 0.01f) - TesMocks.FanAt(s, vv - 0.01f)).Normalized().Orthogonal() * (17f * k); Vector3 q0 = TtUp(o + c - w, 28f), q1 = TtUp(o + c + w, 30f); if (i > 0) { EfSliceAt(o + c); float al = (glow ? 0.25f : 0.5f) * k; TmStrip(p0, q0, q1, p1, col.WithAlpha(al), col.WithAlpha(al), Game.TtPaper.WithAlpha(1.4f * al), Game.TtPaper.WithAlpha(1.4f * al)); } p0 = q0; p1 = q1; }
                if (u < 1f) { V2 m = o + TesMocks.FanAt(s, u); EfHoop(m, 29f, 30f, glow ? 8f : 3f, (glow ? col : Rgba.White).WithAlpha(glow ? 0.3f : 0.8f), 26, -s * t * 30f, 4.4f); }
                if (!glow) for (int i = 0; i < 16; i++) { float b = i / 16f, v = (u - b) * len / 0.45f; if (v <= 0f || v >= 1f) continue; TtLeaf(TtUp(o + TesMocks.FanAt(s, b) + V2.FromAngle(i * 2.4f) * (18f * v), 28f + 8f * EfNoise(i * 3) - 16f * v * v), i + 7f * t, 4.4f, TtPink(i).WithAlpha(1f - v)); }
                EfEnd();
            }
        }

        public void TesDive(V2 o, float t, bool glow)
        {
            float a = t - 0.17f; if (a >= 0f && a < 0.4f) { float u = a / 0.4f; EfBegin(o, 6f); EfWave(o, 96f * Game.TtEase(u), (glow ? 34f : 26f) * (1f - u), Game.TtWind.WithAlpha((glow ? 0.3f : 0.65f) * (1f - u))); EfEnd(); if (!glow) TtPuffs(o, a, 1.2f, 84f); }
            if (t > 0.62f && t < 0.95f) { float go = Mathf.Clamp01((t - 0.64f) / 0.16f), f = 1f - Mathf.Clamp01((t - 0.8f) / 0.15f); V2 x0 = o + new V2(42f, 0f); EfBegin(o + new V2(110f, 0f), 50f); for (int i = 0; i < 11; i++) { float y = 22f * EfNoise(i * 3 + 1), z = 14f * EfNoise(i * 5); Func<float, Vector3> at = k => TtUp(x0 + new V2(92f * k, y * (1f - 0.5f * k)), (82f + z) * (1f - k) + 14f); float k1 = go - 0.05f * Mathf.Abs(EfNoise(i)), k0 = Mathf.Max(0f, k1 - 0.55f); if (k1 > 0f) EfBar(at(k1), at(k0), glow ? 6f : 3f, 0.3f, (i % 2 == 0 ? Game.TtPaper : Game.TtPetal).WithAlpha((glow ? 0.3f : 0.85f) * f), Game.TtPetal.WithAlpha(0f)); } EfEnd(); }
            float b = t - TesMocks.DiveAt; if (b < 0f || b > 1f) return; V2 c = o + new V2(TesMocks.DiveX + 14f, 0f); float w = Mathf.Clamp01(b / 0.4f);
            if (w < 1f) { EfBegin(c, 8f); EfWave(c, 134f * Game.TtEase(w), (glow ? 56f : 44f) * (1f - w), Game.TtPetal.WithAlpha((glow ? 0.35f : 0.75f) * (1f - w))); if (!glow) EfWave(c, 130f * Game.TtEase(w), 16f * (1f - w), Rgba.White.WithAlpha(0.95f * (1f - w))); if (b < 0.13f) EfPuff(c, 12f, 46f * (1f - b / 0.16f), (glow ? Game.TtPetal : Rgba.White).WithAlpha(0.8f * (1f - b / 0.13f))); EfEnd(); }
            if (!glow) { TtPuffs(c, b, 1.4f, 104f); TtBurst(c, b, 42, 120f, 64f, 0.8f, 9); }
        }
    }
}
