using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// THUGMOCK=<id>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d; thugmock.sh runs it): reworks of the Warden's Thug acted out by the real figures in the real arena (ThugMocks below).
// A mockup: nothing is played by the game's rules; Docs/ThugRework.md says what each is. thugmock.sh compiles copies of a few of the game's files that ask this one first, so the
// game itself has nothing of it. "today" is the Thug as the game has it: its own floor marks and clips.
static partial class Shot {
  static bool ThugClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("THUGMOCK"); if (env == null) return false;
    var inv = System.Globalization.CultureInfo.InvariantCulture; const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1; NetPeer.PeerTimeout = 1e9;
    var g = host.Game; g.Bot = false; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; var m = ThugMocks.Of(q[0]); V2 home = new V2(640f, 450f); ArenaApp.tmHome = home;
    g.Layout = m.Walls.Count == 0 ? LayoutId.Open : Layouts.Add("Wall", "", EdgeGates.Open, m.Walls.Select(w => { w.Pos += home; return w; }).ToList(), new List<LayoutCrate>()); g.LayoutAge = 5f;
    typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    me.Kit = Kit.Soldier; foreach (var pl in g.Players.Values) { pl.Stats = new Stats(); pl.AegisT = 0f; foreach (var sl in pl.Slots) sl.Id = AbilityId.None; if (pl != me) pl.Pos = pl.Disp = new V2(150f, 820f); }
    me.Role = Role.Dps; me.Def = Defs.Get(me.Role); me.Weapon = Defs.Weapon(me.Role, Kit.Soldier, 0); me.MaxHp = me.Hp = 500f;
    Func<EnemyType, Enemy> put = type => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, home, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Speed = 0f; e.Hp = e.MaxHp = 1000f; e.Traits = 0; e.Variant = default(EnemyVariant); return e; };
    foreach (var a in m.Cast) a.E = put(a.Type); var far = put(EnemyType.Brute);
    float zoom = float.Parse(Environment.GetEnvironmentVariable("TMZOOM") ?? m.Zoom.ToString(inv), inv); int len = q.Length > 3 ? int.Parse(q[3]) : Mathf.RoundToInt(m.Len * 60f), from = q.Length > 2 ? int.Parse(q[2]) : 0, n = 0;
    var steps = new List<string>(); var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(1275f, 5f, 0f); ArenaApp.tmNow = m; ArenaApp.tmYou = me;
    for (int i = -40; i < len; i++) {
      float t = Mathf.Max(0f, i / 60f); ArenaApp.tmT = t; g.State = MatchState.Fighting; me.Hp = me.MaxHp; me.FireCd = 1f;
      foreach (var id in g.Enemies.Keys.ToList()) if (m.Cast.All(a => a.E != g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
      V2 you = home + m.You.At(t), aim = home + m.Cast[0].At(t); HostInput = () => new PlayerInput { AimAt = aim }; me.InvulnT = 9f; me.Pos = me.Disp = you;
      foreach (var a in m.Cast) a.E.Pos = a.E.Disp = new V2(1500f, 820f);  // (out of its way while the game plays its frame)
      Step(host); g.Bullets.Clear(); g.Effects.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); me.InvulnT = 0f; me.Pos = me.Disp = you; me.Aim = (aim - you).Angle; me.Flash = m.Hurts.Any(h => t >= h && t < h + 0.12f) ? 0.1f : 0f; far.Pos = far.Disp = new V2(1500f, 80f); far.FireT = 99f;
      foreach (var a in m.Cast) {
        var e = a.E; e.Pos = e.Disp = home + a.At(t); e.Facing = a.Face(t); e.Ang = e.Facing; e.Hp = e.MaxHp * (1f - a.Rage(t)); e.FireT = 99f; e.Phase = 0; e.LarderStage = 0; e.StunT = 0f; e.DazeT = a.Dazed(t) ? 1f : 0f;
        e.Flash = m.Shots.Where((s, x) => x % 3 == 0).Any(s => s.On == a && t >= s.T + 0.05f && t < s.T + 0.085f) ? 0.05f : 0f; a.Game?.Invoke(e, t);
      }
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      V2 shake = V2.Zero; foreach (var v in m.Shakes) { float a = t - v.x; if (a >= 0f && a < 0.25f) shake += V2.FromAngle(a * 95f + v.x * 7f) * (v.y * (1f - a / 0.25f)); }
      var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); set("camZoom", zoom); set("camFocus", home + m.Look - new V2(lean.X, -lean.Y) + shake); set("trauma", 0f);
      if (i >= from && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(Environment.GetEnvironmentVariable("TMTIME") == "1" ? t.ToString("0.00") : m.Says.Where(s => t >= s.Key).Select(s => s.Value).LastOrDefault() ?? ""); }
      else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    /// Where someone walks: "t x y, ..." in px from the scene's middle (x right, y down), corners rounded off by `Soft` s.
    public sealed class TmPath
    {
        readonly float[][] k; public float Soft = 0.07f;
        public TmPath(string s) { k = s.Split(',').Select(p => p.Trim().Split(' ').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray()).ToArray(); }
        V2 Raw(float t) { int i = 0; while (i + 1 < k.Length && t >= k[i + 1][0]) i++; if (t <= k[0][0] || i + 1 == k.Length) return new V2(k[i][1], k[i][2]); float u = (t - k[i][0]) / (k[i + 1][0] - k[i][0]); return new V2(Mathf.Lerp(k[i][1], k[i + 1][1], u), Mathf.Lerp(k[i][2], k[i + 1][2], u)); }
        public V2 At(float t) { V2 a = V2.Zero; for (int j = -3; j <= 3; j++) a += Raw(t + j * Soft / 3f); return a * (1f / 7f); }
    }

    public sealed class TmActor
    {
        public EnemyType Type; public TmPath Path; public Func<float, V2> Move; public V2 At(float t) => Move != null ? Move(t) : Path.At(t); public Enemy E; public Func<float, float> Face = t => 0f, Rage = t => 0f, Up = t => 0f, Tip = t => 0f, Plates = t => 0f, HotL = t => 0f, HotR = t => 0f; public Func<float, bool> Dazed = t => false;
        public Action<Enemy, float> Game;  // today's: its real state, drawn by the game's own code
        public List<Key> Keys = new List<Key>(); public Func<float, bool> Kicks = t => false; public Func<float, V2> Spin = t => V2.Zero;
        public struct Key { public float T, Dur, Rate, To; public string Clip; public bool Loop; }
        /// From `t` on it plays `clip`: once in `dur` s (up to `to` of it), or round and round every `dur`. "" its own idle and walk.
        public TmActor Do(float t, string clip, float dur = 1f, bool loop = false, float rate = 16f, float to = 1f) { Keys.Add(new Key { T = t, Clip = clip, Dur = dur, Loop = loop, Rate = rate, To = to }); return this; }
        public Key? Now(float t) { Key? r = null; foreach (var k in Keys) if (t >= k.T) r = k; return r; }
    }

    public sealed class TmShot { public float T; public TmActor On; }

    public sealed class ThugMock
    {
        public float Len, Zoom = 2.4f; public V2 Look; public TmPath You; public List<TmActor> Cast = new List<TmActor>(); public List<Solid> Walls = new List<Solid>(); public List<Vector2> Shakes = new List<Vector2>(); public List<float> Hurts = new List<float>();
        public List<TmShot> Shots = new List<TmShot>(); public SortedDictionary<float, string> Says = new SortedDictionary<float, string>(); public Action<ArenaApp, float> Floor; public Action<ArenaApp, float, bool> Fx = (a, t, glow) => { };
        public void Shoot(TmActor on, float a, float b, float every = 0.11f) { for (float t = a; t < b; t += every) Shots.Add(new TmShot { T = t, On = on }); }
    }

    public static class ThugMocks
    {
        static float L(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
        static float S(float t, float a, float b) { float u = L(t, a, b); return u * u * (3f - 2f * u); }
        static bool On(float t, float a, float b) => t >= a && t < b;
        static float Hump(float t, float a, float b, float c) => t < b ? L(t, a, b) : 1f - L(t, b, c);
        static float To(V2 a, V2 b) => (b - a).Angle;
        static float Turn(float a, float b, float u) => a + MathX.WrapPi(b - a) * u;
        /// It looks at `at` but for the times it is locked: "from, to" pairs.
        static Func<float, float> Watch(TmPath own, TmPath at, params float[] locked) => t => { for (int i = 0; i < locked.Length; i += 2) { if (t >= locked[i] && t < locked[i + 1]) return To(own.At(locked[i]), at.At(locked[i])); if (t >= locked[i + 1] && t < locked[i + 1] + 0.3f) return Turn(To(own.At(locked[i]), at.At(locked[i])), To(own.At(t), at.At(t)), S(t, locked[i + 1], locked[i + 1] + 0.3f)); } return To(own.At(t), at.At(t)); };
        static TmActor Thug(string path) => new TmActor { Type = EnemyType.Thug, Path = new TmPath(path) }.Do(-9f, "");
        static TmActor Rioter(string path) => new TmActor { Type = EnemyType.Rioter, Path = new TmPath(path) }.Do(-9f, "");

        public static ThugMock Of(string id) { switch (id) { case "today": return Today(); case "throw": return Throw(); case "combo": return Combo(); case "rush": return Rush(); case "break": return Break(); } throw new Exception("no such mockup: " + id); }

        // --- as the game has it: 1.85 s of aiming and locking, the rush; then a walk and a punch ---
        static ThugMock Today()
        {
            var m = new ThugMock { Len = 7f, Zoom = 2.35f, Look = new V2(0f, 22f), You = new TmPath("0 70 -10, 2.1 70 -10, 2.4 78 62, 3.2 78 62, 6.0 78 62, 6.3 60 104, 7 60 104") };
            var a = Thug("0 -215 -20, 0.4 -190 -18, 2.25 -190 -18, 2.875 208 -6, 3.4 208 -6, 5.05 124 38, 7 124 38"); a.Path.Soft = 0.03f; m.Cast.Add(a);
            var f = Watch(a.Path, m.You, 1.9f, 3.3f, 5.05f, 5.9f); a.Face = f;
            a.Game = (e, t) => {
                if (On(t, 0.4f, 1.9f)) { e.LarderStage = Game.ThugAiming; e.LarderT = 2.25f - t; } else if (On(t, 1.9f, 2.25f)) { e.LarderStage = Game.ThugLocked; e.LarderT = 2.25f - t; } else if (On(t, 2.25f, 2.875f)) { e.LarderStage = Game.ThugRushStage; e.LarderT = 2.875f - t; }
                else if (On(t, 5.2f, 5.8f)) { e.LarderStage = Game.LarderWinding; e.LarderT = 5.8f - t; } else if (On(t, 5.8f, 5.94f)) { e.LarderStage = Game.LarderActing; e.LarderT = 5.94f - t; }
            };
            m.Hurts.Add(5.8f); m.Shakes.Add(new Vector2(5.8f, 3f)); m.Says[0f] = "Aims for 1.5 s"; m.Says[1.9f] = "Locks, then rushes"; m.Says[3f] = "Walks for 15 s"; m.Says[5.2f] = "One punch"; m.Floor = null; return m;
        }

        // --- a Rioter over its head, thrown at you; then you hit it while it holds one ---
        static ThugMock Throw()
        {
            var m = new ThugMock { Len = 7.6f, Zoom = 3f, Look = new V2(-8f, -14f), You = new TmPath("0 104 24, 2.0 104 24, 2.45 124 -52, 3.4 124 -52, 4.2 96 -20, 7.6 96 -20") };
            var a = Thug("0 -150 -18, 0.6 -116 -14, 3.1 -116 -14, 3.7 -96 -10, 7.6 -96 -10"); m.Cast.Add(a); V2 spot = new V2(104f, 24f);
            a.Face = t => t < 0.35f ? To(a.Path.At(t), m.You.At(t)) : t < 1.35f ? Turn(To(a.Path.At(0.35f), m.You.At(0f)), To(new V2(-116f, -14f), spot), S(t, 1.0f, 1.35f)) : t < 2.7f ? To(new V2(-116f, -14f), spot) : To(a.Path.At(t), m.You.At(t));
            a.Do(0.6f, "Heft", 0.85f).Do(1.45f, "Aloft", 0.6f, true).Do(1.75f, "Toss", 0.9f, false, 40f).Do(2.65f, "").Do(3.8f, "Heft", 0.85f).Do(4.65f, "Aloft", 0.6f, true).Do(5.3f, "Crash", 0.7f, false, 40f).Do(6.0f, "Daze", 1.5f, true, 10f); a.Dazed = t => t >= 5.5f; a.Rage = t => 0.35f * S(t, 4.4f, 5.4f);
            // the thrown one: caught by the scruff, lifted, over in 0.55 s
            const float go = 2.2f, land = 2.78f; Func<float, V2> hand = t => new V2(-116f, -14f) + V2.FromAngle(a.Face(t)) * Mathf.Lerp(24f, 1f, S(t, 1.05f, 1.42f));
            var b = Rioter("0 -178 36, 0.5 -106 0, 1.02 -94 -10, 1.1 -94 -10"); b.Path.Soft = 0.05f; m.Cast.Add(b); b.Face = t => t < 1f ? To(new V2(-178f, 36f), new V2(-100f, 0f)) : t < 3.9f ? a.Face(Mathf.Min(t, 2.6f)) : To(b.At(t), m.You.At(t));
            Func<float, V2> at = t => t < 1f ? new TmPath("0 -178 36, 0.7 -96 -8, 1.02 -94 -10").At(t) : t < 1.75f ? hand(t) : t < go ? new V2(-116f, -14f) + V2.FromAngle(a.Face(t)) * (t < 2.05f ? -13f * S(t, 1.75f, 2.05f) : Mathf.Lerp(-13f, 26f, L(t, 2.05f, go))) : t < land ? V2.Lerp(new V2(-116f, -14f) + V2.FromAngle(a.Face(go)) * 26f, spot, L(t, go, land)) : t < 4.1f ? V2.Lerp(spot, spot + new V2(30f, 6f), S(t, land, 3.2f)) : new TmPath("4.1 134 30, 4.9 118 -2, 7.6 118 -2").At(t);
            b.Move = at;
            b.Up = t => t < 1.02f ? 0f : t < 1.75f ? 52f * S(t, 1.05f, 1.45f) : t < 2.05f ? 52f - 4f * S(t, 1.75f, 2.05f) : t < go ? 48f : t < land ? 48f * (1f - L(t, go, land)) + 150f * L(t, go, land) * (1f - L(t, go, land)) : 0f; b.Tip = t => t < 1.02f ? 0f : t < 3.4f ? S(t, 1.02f, 1.4f) : 1f - S(t, 3.4f, 3.95f); b.Kicks = t => On(t, 1.1f, land); b.Spin = t => new V2(On(t, go, land) ? 9f * (t - go) : t >= land ? 9f * (land - go) * (1f - S(t, land, land + 0.35f)) + MathX.Tau * S(t, land, land + 0.35f) : 0f, 0f);
            // the second: dropped on its head
            var c = Rioter("0 -205 -50, 7 0 0"); m.Cast.Add(c); V2 th2 = new V2(-96f, -10f); c.Move = t => t < 4.2f ? new TmPath("0 -205 -50, 2.6 -170 -42, 3.6 -84 -22, 4.25 -73 -16").At(t) : t < 5.35f ? th2 + V2.FromAngle(a.Face(4f)) * Mathf.Lerp(24f, 1f, S(t, 4.25f, 4.62f)) : th2 + new V2(Mathf.Lerp(1f, 34f, S(t, 5.4f, 5.8f)), Mathf.Lerp(0f, 26f, S(t, 5.4f, 5.8f)));
            c.Face = t => t < 4.2f ? To(c.Move(t), th2) : a.Face(4f); c.Up = t => t < 4.22f ? 0f : t < 5.3f ? 52f * S(t, 4.25f, 4.65f) : t < 5.45f ? Mathf.Lerp(52f, 42f, L(t, 5.3f, 5.45f)) : 42f * (1f - L(t, 5.45f, 5.72f) * L(t, 5.45f, 5.72f)); c.Tip = t => S(t, 4.22f, 4.6f); c.Kicks = t => On(t, 4.3f, 5.7f); c.Dazed = t => t >= 5.8f;
            m.Shoot(a, 4.35f, 5.25f, 0.13f); m.Shoot(a, 6.1f, 7.5f, 0.13f); m.Shakes.Add(new Vector2(land, 5f)); m.Shakes.Add(new Vector2(5.42f, 4f)); m.Says[0f] = "Grabs the nearest Rioter"; m.Says[1.45f] = "Ring where he lands"; m.Says[2.75f] = "He gets up and fights on"; m.Says[3.8f] = "Hit the Thug while it holds one..."; m.Says[5.3f] = "...and it drops him: both dazed 2 s";
            m.Floor = (app, t) => { if (On(t, 1.1f, land + 0.15f)) app.TmRing(spot, 58f, L(t, 1.1f, land), t >= land ? 1f - (t - land) / 0.15f : -1f); };
            m.Fx = (app, t, glow) => { app.TmSlam(spot, 58f, t - land, 11, glow, false); app.TmSlam(th2, 30f, t - 5.42f, 5, glow, false); if (On(t, go, land + 0.05f)) for (int i = 1; i <= 6; i++) { float s = Mathf.Max(go, t - i * 0.03f); app.TmPuff(at(s), b.Up(s) + 8f, 13f - i * 1.3f, 0.32f - i * 0.045f, glow); } };
            return m;
        }

        // --- left hook, right hook, both fists into the floor; then it's spent ---
        const float HL = 1.17f, HR = 1.87f, SL = 2.95f;
        static ThugMock Combo()
        {
            var m = new ThugMock { Len = 6.6f, Zoom = 3.7f, Look = new V2(8f, 0f), You = new TmPath("0 -32 6, 0.75 -30 6, 1.12 26 34, 1.45 28 30, 1.8 76 -30, 2.2 78 -26, 2.75 124 34, 3.5 118 34, 3.9 92 26, 5.3 92 26, 5.9 112 28, 6.6 122 28") };
            var a = Thug("0 -150 -14, 0.62 -92 -6, 0.95 -90 -6, 1.2 -58 4, 1.62 -54 5, 1.9 -16 2, 2.35 -12 2, 2.7 -10 2, 2.98 12 6, 5.3 12 6, 6.6 72 18"); a.Path.Soft = 0.05f; m.Cast.Add(a); a.Face = Watch(a.Path, m.You, 0.85f, 1.3f, 1.55f, 2.05f, 2.5f, 5.2f);
            a.Do(0.68f, "HookL", 0.7f, false, 30f).Do(1.38f, "HookR", 0.7f, false, 26f).Do(2.13f, "Slam", 1.1f, false, 26f).Do(3.55f, "Winded", 1.25f, true, 7f).Do(5.3f, ""); a.Rage = t => 0.45f * S(t, 3.7f, 5.2f); a.HotL = t => Hump(t, 0.7f, HL, HL + 0.2f) + Hump(t, 2.15f, SL, SL + 0.25f); a.HotR = t => Hump(t, 1.4f, HR, HR + 0.2f) + Hump(t, 2.15f, SL, SL + 0.25f);
            m.Shoot(a, 3.75f, 5.25f); m.Shakes.Add(new Vector2(HL, 2f)); m.Shakes.Add(new Vector2(HR, 2f)); m.Shakes.Add(new Vector2(SL, 7f)); m.Says[0f] = "Left hook..."; m.Says[1.35f] = "...right hook..."; m.Says[2.15f] = "...both fists down"; m.Says[3.5f] = "Winded 1.8 s: +50% damage"; m.Says[5.3f] = "";
            V2 slam = new V2(36f, 11f);
            m.Floor = (app, t) => {
                if (On(t, 0.7f, HL + 0.16f)) app.TmWedge(a.Path.At(t), a.Face(Mathf.Max(0.85f, t)), 78f, 1.05f, L(t, 0.7f, HL), (t - HL) / 0.16f);
                if (On(t, 1.4f, HR + 0.16f)) app.TmWedge(a.Path.At(t), a.Face(Mathf.Max(1.55f, t)), 78f, 1.05f, L(t, 1.4f, HR), (t - HR) / 0.16f);
                if (On(t, 2.15f, SL + 0.16f)) app.TmRing(slam, 92f, L(t, 2.15f, SL), t < SL ? -1f : 1f - (t - SL) / 0.16f);
            };
            m.Fx = (app, t, glow) => { app.TmSwing(a.Path.At(HL), a.Face(HL), t - HL, 1f, glow); app.TmSwing(a.Path.At(HR), a.Face(HR), t - HR, -1f, glow); app.TmSlam(slam, 92f, t - SL, 3, glow, true); if (On(t, 3.6f, 5.3f) && !glow) app.TmSweat(a.Path.At(t) + new V2(14f, 4f), t); };
            return m;
        }

        // --- a rush after another, through its own; into a wall it's dazed ---
        static ThugMock Rush()
        {
            var m = new ThugMock { Len = 7f, Zoom = 2.4f, Look = new V2(-6f, 22f), You = new TmPath("0 10 -14, 1.15 10 -14, 1.45 22 56, 2.72 22 56, 3.02 62 -20, 3.9 62 -20, 4.3 30 40, 7 30 40") };
            m.Walls.Add(new Solid { Pos = new V2(-112f, 124f), HW = 25f, HH = 50f });
            var a = Thug("0 -205 -30, 0.5 -178 -28, 1.3 -178 -28, 1.9 158 -4, 2.12 176 -2, 2.95 176 -2, 3.41 -66 88, 3.6 -52 83, 7 -52 83"); a.Path.Soft = 0.03f; m.Cast.Add(a); a.Face = Watch(a.Path, m.You, 1.0f, 2.1f, 2.65f, 7f);
            a.Do(0.5f, "Brace", 0.25f).Do(1.3f, "Rush", 0.3f, true, 40f).Do(1.92f, "Brace", 0.01f, false, 12f).Do(2.35f, "Brace", 0.01f).Do(2.95f, "Rush", 0.3f, true, 40f).Do(3.41f, "Crash", 0.75f, false, 60f).Do(4.16f, "Daze", 1.5f, true, 9f); a.Plates = t => On(t, 0.5f, 3.43f) ? 1f : 0f; a.Dazed = t => t >= 3.7f; a.Rage = t => 0.5f * S(t, 4.4f, 6.6f);
            var b = Rioter("0 -62 -52, 1.0 -34 -22, 7 0 0"); m.Cast.Add(b); float hit = 1.56f; b.Move = t => t < hit ? new TmPath("0 -96 -74, 1.2 -36 -26, 1.56 -26 -20").At(t) : V2.Lerp(new V2(-26f, -20f), new V2(70f, -92f), 1f - Mathf.Pow(1f - L(t, hit, hit + 0.8f), 2f)); b.Face = t => t < hit ? To(new V2(-96f, -74f), new V2(-20f, -16f)) : 0.6f; b.Up = t => 90f * L(t, hit, hit + 0.62f) * (1f - L(t, hit, hit + 0.62f)); b.Tip = t => S(t, hit, hit + 0.15f); b.Kicks = t => On(t, hit, hit + 0.62f); b.Spin = t => new V2(8f * Mathf.Min(0.62f, Mathf.Max(0f, t - hit)), 0f); b.Dazed = t => t > hit + 0.7f;
            m.Shoot(a, 4.45f, 6.7f); m.Shakes.Add(new Vector2(hit, 3f)); m.Shakes.Add(new Vector2(3.41f, 9f)); m.Says[0f] = "Locks in 0.8 s, not 1.85"; m.Says[1.3f] = "Bowls over its own"; m.Says[2.1f] = "Missed? It turns and goes again"; m.Says[3.41f] = "Into a wall: plates gone, dazed 2.5 s, +50% damage";
            V2 wall = new V2(-88f, 96f);
            m.Floor = (app, t) => { if (On(t, 0.5f, 1.3f)) app.TmLane(a.Path.At(t), a.Face(t), 400f, L(t, 0.5f, 1.3f), t >= 1f, t); if (On(t, 2.2f, 2.95f)) app.TmLane(a.Path.At(t), a.Face(t), 278f, L(t, 2.2f, 2.95f), t >= 2.65f, t); };
            m.Fx = (app, t, glow) => { if (On(t, 1.3f, 2.15f) || On(t, 2.95f, 3.45f)) app.TmRun(a.Path.At(t), a.Face(t), t, glow); app.TmSlam(new V2(172f, -2f), 34f, t - 1.95f, 9, glow, false); app.TmHit(new V2(-26f, -20f), 24f, t - hit, 0f, glow); app.TmCrash(wall, a.Face(3f) + MathX.Pi, t - 3.41f, glow); };
            return m;
        }

        // --- at half health: the roar; then fast hooks, no armour ---
        static ThugMock Break()
        {
            var m = new ThugMock { Len = 7f, Zoom = 3.1f, Look = new V2(0f, -14f), You = new TmPath("0 24 8, 1.92 24 8, 2.2 92 26, 2.75 96 28, 3.2 128 16, 3.36 132 8, 3.66 150 -44, 3.78 146 -52, 4.1 74 -98, 4.5 30 -88, 5.1 -4 -56, 7 -4 -56") };
            var a = Thug("0 -106 -14, 1.25 -56 -8, 2.65 -56 -8, 3.22 50 12, 3.4 54 10, 3.68 80 -4, 3.82 82 -8, 4.12 90 -28, 4.4 88 -34, 5.15 62 -42, 7 62 -42"); a.Path.Soft = 0.08f; m.Cast.Add(a); a.Face = Watch(a.Path, m.You, 1.3f, 2.5f); a.Rage = t => 0.5f * L(t, 0.1f, 1.2f) + 0.3f * S(t, 4.6f, 6f);
            a.Do(1.25f, "Roar", 1.4f, false, 24f).Do(2.62f, "Stalk", 0.42f, true, 18f).Do(2.95f, "HookL", 0.46f, false, 36f).Do(3.38f, "HookR", 0.46f, false, 36f).Do(3.8f, "HookL", 0.46f, false, 36f).Do(4.3f, "Stalk", 0.5f, true, 14f).Do(5.2f, "Winded", 1.1f, true, 8f); a.HotL = t => Hump(t, 2.95f, 3.27f, 3.4f) + Hump(t, 3.8f, 4.12f, 4.25f); a.HotR = t => Hump(t, 3.38f, 3.7f, 3.85f); a.Plates = t => t < 1.9f ? 1f : 0f;
            for (int i = 0; i < 2; i++) { float s = i == 0 ? -1f : 1f; var b = Rioter("0 0 0"); int k = i; m.Cast.Add(b); var p = new TmPath(k == 0 ? "0 -150 -72, 1.9 -98 -66, 2.4 -90 -62, 3.6 -10 -52, 4.6 -30 -40, 5.2 -32 -62, 7 -32 -62" : "0 -160 58, 1.9 -108 56, 2.4 -100 54, 3.6 30 50, 4.6 -4 10, 5.2 -8 -26, 7 -8 -26"); b.Move = p.At; b.Face = t => To(p.At(t), m.You.At(t)); }
            m.Shoot(a, 0.1f, 1.2f, 0.1f); m.Shoot(a, 5.3f, 6.9f, 0.12f); m.Shakes.Add(new Vector2(1.92f, 6f)); m.Shakes.Add(new Vector2(3.27f, 2f)); m.Shakes.Add(new Vector2(3.7f, 2f)); m.Shakes.Add(new Vector2(4.12f, 2f)); m.Says[0f] = "Armoured and slow, until half health"; m.Says[1.25f] = "Roars: shoves you, plates burst off"; m.Says[2.6f] = "Fast hooks; prisoners near it run 40% faster"; m.Says[5.2f] = "Out of breath after three";
            float[] T = { 3.27f, 3.7f, 4.12f }; V2 own = new V2(-56f, -8f);
            m.Floor = (app, t) => { for (int i = 0; i < 3; i++) if (On(t, T[i] - 0.32f, T[i] + 0.12f)) app.TmWedge(a.Path.At(t), a.Face(t), 66f, 0.85f, L(t, T[i] - 0.32f, T[i]), (t - T[i]) / 0.12f); if (On(t, 1.3f, 1.98f)) app.TmRing(own, 120f, L(t, 1.3f, 1.92f), t < 1.92f ? -1f : 1f - (t - 1.92f) / 0.06f); if (t >= 2f && t < 5.2f) foreach (var b in m.Cast.Skip(1)) app.TmFired(b.Move(t), t); };
            m.Fx = (app, t, glow) => { for (int i = 0; i < 3; i++) app.TmSwing(a.Path.At(T[i]), a.Face(T[i]), t - T[i], i == 1 ? -1f : 1f, glow); app.TmRoar(own, 120f, t - 1.92f, glow); app.TmPlates(own, t - 1.92f, glow); };
            return m;
        }
    }

    public partial class ArenaApp
    {
        public static ThugMock tmNow; public static float tmT; public static V2 tmHome; public static Player tmYou;
        static readonly Rgba TmDust = new Rgba(0.62f, 0.58f, 0.52f), TmHot = new Rgba(1f, 0.86f, 0.6f), TmRed = new Rgba(1f, 0.3f, 0.2f);
        static TmActor TmOf(Enemy e) => tmNow?.Cast.FirstOrDefault(a => a.E == e && a.Game == null);

        // --- the figures (called from copies of ThugModel.cs and RioterModel.cs: thugmock.sh) ---
        void TmLook(Enemy e, ref float wind, ref float jab, ref float brace) { var a = TmOf(e); if (a == null) return; wind = Mathf.Clamp01(a.HotL(tmT)); jab = -1f; brace = a.Plates(tmT); }
        void TmPose(FigureMesh m, Enemy e, ref float rate)
        {
            var a = TmOf(e); if (a == null) return; var k = a.Now(tmT);
            if (a.Kicks(tmT)) { FigurePose(m, "Run", tmT * 2.6f + e.Id * 0.3f); rate = 20f; }
            if (k == null || k.Value.Clip == "") { rate = a.Kicks(tmT) ? 20f : 12f; return; }
            var c = k.Value; float u = (tmT - c.T) / c.Dur; FigurePose(m, c.Clip, c.Loop ? u : Mathf.Min(u, c.To)); rate = c.Rate;
        }
        float TmHotR(Enemy e, float was) { var a = TmOf(e); return a == null ? was : Mathf.Clamp01(a.HotR(tmT)); }
        static float[] TmMul(float[] a, float[] b) => new[] { a[3] * b[0] + a[0] * b[3] + a[1] * b[2] - a[2] * b[1], a[3] * b[1] - a[0] * b[2] + a[1] * b[3] + a[2] * b[0], a[3] * b[2] + a[0] * b[1] - a[1] * b[0] + a[2] * b[3], a[3] * b[3] - a[0] * b[0] - a[1] * b[1] - a[2] * b[2] };
        static Vector3 TmSpin(float[] q, Vector3 v) { var r = TmMul(TmMul(q, new[] { v.x, v.y, v.z, 0f }), new[] { -q[0], -q[1], -q[2], q[3] }); return new Vector3(r[0], r[1], r[2]); }
        /// Off its feet: lying head first (Tip), tumbling (Spin), `Up` px off the floor.
        void TmTip(FigureMesh m, Enemy e)
        {
            var a = TmOf(e); if (a == null) return; float tip = a.Tip(tmT), up = a.Up(tmT); if (tip <= 0f && up <= 0f) return;
            float ga = a.Spin(tmT).X * 0.5f, gb = MathX.Pi * 0.25f * tip; var r = TmMul(new[] { 0f, Mathf.Sin(ga), 0f, Mathf.Cos(ga) }, new[] { 0f, Mathf.Sin(gb), 0f, Mathf.Cos(gb) });
            for (int b = 0; b < m.Bones; b++) {
                int o = b * 4, s = b * 3; var q = TmMul(r, new[] { fgRot[o], fgRot[o + 1], fgRot[o + 2], fgRot[o + 3] }); for (int i = 0; i < 4; i++) fgRot[o + i] = q[i];
                if (b > 0) { var v = TmSpin(r, new Vector3(fgSlide[s], fgSlide[s + 1], fgSlide[s + 2])); fgSlide[s] = v.x; fgSlide[s + 1] = v.y; fgSlide[s + 2] = v.z; }
            }
            Vector3 mid = TmSpin(r, new Vector3(0f, 0f, 9f)) * tip; fgSlide[0] -= mid.x; fgSlide[1] -= mid.y; fgSlide[2] += up / mU - mid.z - 11f * tip;
        }

        // --- the floor's marks, as the game's own ---
        bool TmFloor(float t) { if (tmNow?.Floor == null) return false; tmNow.Floor(this, tmT); return true; }
        public void TmWedge(V2 at, float face, float R, float half, float w, float flash)
        {
            at += tmHome; if (flash >= 0f) { Wedge(at, R, face, half, Rgba.White.WithAlpha(0.4f * (1f - flash)), 20); Arc(at, R, 4f, Rgba.White.WithAlpha(0.9f * (1f - flash)), 20, face - half, half * 2f); return; }
            Wedge(at, R, face, half, PunchTell.WithAlpha(0.12f), 20); Wedge(at, R * (0.25f + 0.75f * w), face, half, PunchTell.WithAlpha(0.18f + 0.14f * w), 20); Arc(at, R, 2.4f, PunchTell.WithAlpha(0.6f + 0.35f * w), 20, face - half, half * 2f);
            for (int k = -1; k <= 1; k += 2) Cap(at + V2.FromAngle(face + k * half) * 19f, at + V2.FromAngle(face + k * half) * R, 1.6f, PunchTell.WithAlpha(0.55f));
        }
        public void TmRing(V2 at, float R, float w, float flash)
        {
            at += tmHome; if (flash >= 0f) { Circle(at, R, Rgba.White.WithAlpha(0.35f * flash), 44); return; }
            Circle(at, R, PunchTell.WithAlpha(0.1f), 44); Circle(at, R * w, PunchTell.WithAlpha(0.16f + 0.14f * w), 44); Arc(at, R, 2.6f, PunchTell.WithAlpha(0.6f + 0.35f * w), 48);
        }
        public void TmLane(V2 at, float face, float len, float b, bool locked, float t)
        {
            at += tmHome; V2.Axes(face, out V2 f, out V2 side); float half = 17f, flick = 0.5f + 0.5f * Mathf.Sin(t * (locked ? 34f : 12f)); Rgba col = locked ? ChargeLockCol : ChargeGhost; V2 tip = at + f * len;
            Line(at, tip, half * 2f, col.WithAlpha(locked ? 0.2f + 0.08f * flick : 0.08f)); Line(at, at + f * (len * b), half * 2f, col.WithAlpha(0.18f));
            for (int k = -1; k <= 1; k += 2) if (locked) Line(at + side * (k * half), tip + side * (k * half), 2.2f, col.WithAlpha(0.85f)); else DashedLine(at + side * (k * half), tip + side * (k * half), 1.6f, col.WithAlpha(0.3f + 0.4f * b));
            if (locked) for (int k = 0; k < 4; k++) { V2 c = at + f * (len * ((k + (t * 3f) % 1f) / 4f)); Line(c - side * 11f - f * 9f, c, 3f, col.WithAlpha(0.7f)); Line(c + side * 11f - f * 9f, c, 3f, col.WithAlpha(0.7f)); }
        }
        public void TmFired(V2 at, float t) { at += tmHome; float p = 0.5f + 0.5f * Mathf.Sin(t * 14f); Circle(at, 19f, TmRed.WithAlpha(0.16f + 0.1f * p), 24); Arc(at, 19f, 2f, TmRed.WithAlpha(0.7f), 24); }

        // --- what stands over it ---
        static Vector3 Tm3(V2 p, float z) => new Vector3(p.X, p.Y, Mathf.Max(0.5f, z));
        void TmFx(bool glow)
        {
            if (tmNow == null) return; float t = tmT; tmNow.Fx(this, t, glow);
            foreach (var s in tmNow.Shots) { float a = t - s.T; if (a < 0f || a > 0.08f) continue; V2 y = tmYou.Disp, e = s.On.E.Disp, d = (e - y).Normalized(), m0 = y + d * 24f + new V2(-d.Y, d.X) * 6f; float far = Mathf.Max(1f, e.DistanceTo(m0) - 12f), u = a / 0.08f; V2 h = m0 + d * (far * Mathf.Min(1f, u + 0.35f)), b = m0 + d * (far * u);
                EfBegin(m0, 22f); if (glow) EfPuff(m0, 22f, 12f * (1f - u), TmHot.WithAlpha(0.6f)); else { EfStick(Tm3(b, 23f), Tm3(h, 25f), 0.8f, 2.6f, TmHot.WithAlpha(0.3f), new Rgba(1f, 0.95f, 0.8f)); if (a < 0.03f) EfBall(m0, 23f, 4f, Rgba.White); } EfEnd(); }
        }
        public void TmPuff(V2 at, float z, float r, float a, bool glow) { if (glow || r <= 0f || a <= 0f) return; at += tmHome; EfBegin(at, z); EfPuff(at, z, r, TmDust.WithAlpha(a)); EfEnd(); }
        /// A fist swung round: a sheet of air behind it. `way` 1: from its left.
        public void TmSwing(V2 at, float face, float a, float way, bool glow)
        {
            a += 0.07f; if (a < 0f || a > 0.3f) return; at += tmHome; float u = KnUp(a / 0.14f), fade = 1f - Mathf.Clamp01((a - 0.1f) / 0.2f), half = 1.05f, from = face - way * -half, sweep = -way * 2f * half * u; EfBegin(at, 26f);
            for (int i = 0; i < 4; i++) { float r = 34f + i * 8f, k = fade * (0.35f + 0.2f * i); if (glow) { if (i == 3) EfHoop(at, 26f, r, 10f * fade, PunchTell.WithAlpha(0.4f * k), 24, from + sweep * 0.3f, sweep * 0.7f); } else EfHoop(at, 24f + i, r, (3f + 2.4f * i) * fade, (i == 3 ? TmHot : PunchTell).WithAlpha(0.75f * k), 24, from + sweep * 0.3f, sweep * 0.7f); } EfEnd();
        }
        public void TmHit(V2 at, float z, float a, float dir, bool glow)
        {
            if (a < 0f || a > 0.22f) return; at += tmHome; float u = a / 0.22f, f = 1f - u; EfBegin(at, z); if (glow) EfPuff(at, z, 30f * f, TmHot.WithAlpha(0.6f * f)); else for (int i = 0; i < 9; i++) { V2 d = V2.FromAngle(i * MathX.Tau / 9f + dir); EfStick(Tm3(at + d * (8f + 26f * KnUp(u)), z + 6f * (i % 3 - 1)), Tm3(at + d * (14f + 38f * KnUp(u)), z + 12f * (i % 3 - 1)), 3.6f * f, 0.4f, Rgba.White, TmHot.WithAlpha(0.3f)); } EfEnd();
        }
        /// The floor struck: cracks, a wave, dust; `big`: slabs up too.
        public void TmSlam(V2 at, float R, float a, int seed, bool glow, bool big)
        {
            if (a < 0f || a > 1.7f) return; at += tmHome; float w = Mathf.Clamp01(1f - a / 0.4f), grow = KnUp(a / 0.32f), fade = Mathf.Clamp01((1.7f - a) / 0.7f); EfBegin(at, 6f);
            if (glow) { if (w > 0f) { EfWave(at, R * grow, 22f * w, PunchTell.WithAlpha(0.4f * w)); EfPuff(at, 8f, R * 0.5f, PunchTell.WithAlpha(0.45f * w * w)); } EfEnd(); return; }
            EfDown(); int n = big ? 11 : 7; Circle(at, R * 0.3f * KnUp(a / 0.08f), new Rgba(0.05f, 0.05f, 0.07f, 0.45f * fade), 26);
            for (int i = 0; i < n; i++) { float g = i * MathX.Tau / n + 0.3f * EfNoise(seed + i); V2 p = at; for (int k = 1; k <= 4; k++) { V2 q = at + V2.FromAngle(g + 0.2f * EfNoise(seed + i * 9 + k)) * (R * (0.75f + 0.2f * EfNoise(seed + i * 5)) * KnUp(a / 0.1f) * k / 4f); Line(p, q, (big ? 4.6f : 3f) * (1f - 0.2f * k), new Rgba(0.04f, 0.04f, 0.06f, 0.85f * fade)); if (a < 0.5f) Line(p, q, 1.6f, PunchTell.WithAlpha(1f - a / 0.5f)); p = q; } } EfUp();
            if (w > 0f) { EfWave(at, R * (0.25f + 0.75f * grow), (big ? 30f : 18f) * w, TmHot.WithAlpha(0.75f * w), 48); EfHoop(at, 3f, R * grow, 4f * w, Rgba.White.WithAlpha(w), 48); }
            float s = Mathf.Clamp01(a / 0.85f); if (s < 1f) for (int i = 0; i < n + 3; i++) { V2 q = at + V2.FromAngle(i * MathX.Tau / (n + 3) + 0.4f * EfNoise(seed + i * 3)) * (R * (0.35f + 0.65f * KnUp(s))); EfPuff(q, 6f + 14f * s, (big ? 13f : 8f) * (1f + s), TmDust.WithAlpha(0.4f * (1f - s))); }
            if (big) for (int i = 0; i < 12; i++) { V2 d = V2.FromAngle(i * 2.4f + seed); float v = R * (0.7f + 0.5f * EfNoise(seed + i)), z = 4f + (120f + 50f * EfNoise(i * 7)) * a - 330f * a * a; if (z < 0f) continue; EfBall(at + d * (R * 0.2f + v * a), z, 4.4f + 1.6f * EfNoise(i * 3), new Rgba(0.34f, 0.35f, 0.42f), 5); }
            EfEnd();
        }
        public void TmSweat(V2 at, float t) { at += tmHome; EfBegin(at, 34f); for (int i = 0; i < 4; i++) { float u = Mathf.Repeat(t * 1.4f + i * 0.25f, 1f); V2 d = V2.FromAngle(i * 1.7f + Mathf.Floor(t * 1.4f + i * 0.25f)); EfBall(at + d * (16f * u), 40f + 14f * u - 40f * u * u, 2f * (1f - 0.5f * u), new Rgba(0.6f, 0.85f, 1f), 6); } float b = Mathf.Repeat(t / 1.25f, 1f); if (b < 0.5f) EfPuff(at + new V2(16f + 24f * b, 4f), 26f, 5f + 12f * b, Rgba.White.WithAlpha(0.3f * (1f - 2f * b))); EfEnd(); }
        /// The rush: the dust off its feet, streaks past it.
        public void TmRun(V2 at, float face, float t, bool glow)
        {
            if (glow) return; at += tmHome; V2.Axes(face, out V2 f, out V2 side); EfBegin(at, 20f);
            for (int i = 0; i < 8; i++) { float u = Mathf.Repeat(t * 5f + i / 8f, 1f); EfPuff(at - f * (18f + 90f * u) + side * (12f * EfNoise(i * 5)), 5f + 12f * u, 9f + 10f * u, TmDust.WithAlpha(0.42f * (1f - u))); }
            for (int i = 0; i < 7; i++) { float u = Mathf.Repeat(t * 6f + i * 0.37f, 1f); V2 p = at + side * ((i - 3f) * 7f) + f * (18f - 70f * u); EfStick(Tm3(p, 12f + 6f * (i % 4)), Tm3(p - f * 46f, 12f + 6f * (i % 4)), 2.2f, 0.3f, Rgba.White.WithAlpha(0.5f * (1f - u)), Rgba.White.WithAlpha(0f)); } EfEnd();
        }
        public void TmCrash(V2 at, float way, float a, bool glow) { if (a < 0f) return; TmSlam(at, 52f, a, 21, glow, true); TmHit(at, 30f, a, way, glow); TmPlates(at + V2.FromAngle(way) * 14f, a, glow, way); }
        /// Its shoulder plates knocked off.
        public void TmPlates(V2 at, float a, bool glow, float way = 0f)
        {
            if (glow || a < 0f || a > 3f) return; at += tmHome; float fade = Mathf.Clamp01((3f - a) / 0.4f);
            for (int i = 0; i < 6; i++) { V2 d = V2.FromAngle(way + (i - 2.5f) * (way == 0f ? 1.05f : 0.42f)); float land = 0.62f + 0.05f * i, u = Mathf.Min(a, land) / land; V2 p = at + d * ((46f + 9f * (i % 3)) * KnUp(u)); float z = 3f + (1f - u) * 34f + 90f * u * (1f - u), s = 8.5f - 1.6f * (i % 3), g = way + i * 1.3f + 9f * u; V2.Axes(g, out V2 f, out V2 n); float tilt = (1f - u) * 0.9f; Vector3 c = Tm3(p, z), x = new Vector3(f.X, f.Y, tilt) * s, y = new Vector3(n.X, n.Y, -tilt * 0.6f) * (s * 0.7f); EfBegin(p, z); EfStick(c - x, c + x, y.magnitude * 1.7f, y.magnitude * 1.2f, MsSteel.Mix(MsBoot, 0.45f).WithAlpha(fade), ThugPlate.Mix(MsBoot, 0.25f).WithAlpha(fade)); EfStick(c - x * 0.8f, c + x * 0.8f, 2f, 2f, Rgba.White.WithAlpha(0.3f * fade), Rgba.White.WithAlpha(0.15f * fade)); EfEnd(); }
        }
        public void TmRoar(V2 at, float R, float a, bool glow)
        {
            if (a < 0f || a > 0.75f) return; at += tmHome; EfBegin(at, 30f); for (int i = 0; i < 4; i++) { float u = Mathf.Clamp01((a - 0.09f * i) / 0.42f); if (u <= 0f || u >= 1f) continue; float f = 1f - u, r = R * KnUp(u); if (glow) EfWave(at, r, 26f * f, TmRed.WithAlpha(0.35f * f)); else { EfWave(at, r, 34f * f, TmRed.Mix(TmHot, 0.35f).WithAlpha(0.6f * f), 48); EfHoop(at, 30f, r * 0.9f, 3.4f * f, TmHot.WithAlpha(0.8f * f), 48); } }
            if (!glow) for (int i = 0; i < 12; i++) { float u = a / 0.75f; EfPuff(at + V2.FromAngle(i * MathX.Tau / 12f) * (R * KnUp(u)), 6f + 8f * u, 10f + 8f * u, TmDust.WithAlpha(0.35f * (1f - u))); } EfEnd();
        }
    }
}
