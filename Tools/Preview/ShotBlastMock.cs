using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// BLASTCLIP=<id>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d; blastmock.sh runs it, 1 player): the Blood Blast's rework acted out by the real figure and enemies in the real arena
// (BlastMocks below): a move (BlastMocks.Moves) by itself, or a list of them in BlastMocks.Shows played into each other (`show-<alt>`: the chain, then that Alt).
// A mockup: nothing but `today` is played by the game's rules; Docs/BloodBlastRework.md says what each move is. It borrows the shared stage (ShotMockKit.cs: LightMock, the hits).
// blastmock.sh compiles copies of a few of the game's files that ask this one first, so the game has nothing of it. The blood itself: ShotBlastBlood.cs.
static partial class Shot {
  static bool BlastClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("BLASTCLIP"); if (env == null) return false;
    var inv = System.Globalization.CultureInfo.InvariantCulture; Func<string, string, string> var_ = (k, no) => Environment.GetEnvironmentVariable(k) ?? no;
    var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1;
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    var g = host.Game; g.Bot = false; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    bool today = q[0] == "today";  // the chain and the Alt in the game now, played by the game
    var m = BlastMocks.Of(today ? "scythe" : q[0]); V2 home = new V2(560f, 520f);
    me.Kit = Kit.Hemomancer; me.Role = Role.Tank; me.Stats = new Stats(); me.Def = Defs.Get(Role.Tank); me.Weapon = Defs.WeaponOf(WeaponId.BloodBlast); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = 0f; me.Combo = 0;
    foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    var foes = new List<Enemy>(); Func<EnemyType, V2, Enemy> put = (type, at) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; return e; };
    foreach (var f in m.Foes) foes.Add(put(f.Type, home + LightMocks.XY(f.At(0f))));
    var far = put(EnemyType.Brute, new V2(1500f, 80f));
    float zoom = float.Parse(var_("LKZOOM", BlastMocks.Zoom.ToString(inv)), inv), turn = LightMocks.Turn; V2 look = BlastMocks.Look;
    int from = q.Length > 2 ? int.Parse(q[2]) : Mathf.RoundToInt(m.Real(BlastMocks.From) * 60f), len = q.Length > 3 ? int.Parse(q[3]) : today ? 490 : Mathf.RoundToInt(m.Real(BlastMocks.To) * 60f), n = 0;
    var steps = new List<string>(); var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(1275f, 5f, 0f); set("aimLine", false);
    var rattle = typeof(ArenaApp).GetMethod("Rattle", f2); float was = -1f;
    ArenaApp.LkHome = home; ArenaApp.LkNow = today ? null : m; if (today) ArenaApp.LkLifts.Clear(); ArenaApp.BzPaint();
    for (int i = -30; i < len; i++) {
      float real = Mathf.Max(0f, i / 60f), t = m.Script(real); ArenaApp.LkT = t; ArenaApp.LkReal = real; float eye = today ? 0f : BlastMocks.Eye(t);
      if (today) {
        int at = i; g.State = MatchState.Fighting; me.Hp = me.MaxHp; me.InvulnT = 9f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear();
        foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
        HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(240f, 0f), Fire = at >= 8 && at < 300, WeaponAction = at >= 344 && at < 348 };
        for (int k = 0; k < foes.Count; k++) { var e = foes[k]; e.FireT = 99f; e.Hp = e.MaxHp; V2 back = home + LightMocks.XY(m.Foes[k].Stand) - e.Pos; if (e.StunT <= 0f && e.AirT <= 0f && back.Length > 2f) e.Pos += back.Normalized() * 1.6f; }
        Step(host); me.InvulnT = 0f; me.Flash = 0f; me.Aim = 0f; far.Pos = far.Disp = new V2(1500f, 80f); far.FireT = 99f; foreach (var e in foes) e.Disp = e.Pos; if (at < 340) me.Pos = home; me.Disp = me.Pos;
      } else {
        g.State = MatchState.Fighting; me.Hp = me.MaxHp; me.InvulnT = 9f; me.FireCd = 1f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Bullets.Clear(); g.Effects.Clear(); g.Zones.Clear();
        foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
        HostInput = () => new PlayerInput { AimAt = me.Pos + V2.FromAngle(turn) * 240f };
        me.Pos = me.Disp = home + LightMocks.XY(m.Base(t));
        foreach (var e in foes) e.Pos = e.Disp = new V2(1500f, 860f);  // (out of its way while the game plays its frame)
        if (i > 0) { foreach (var v in m.Hits) if (m.Real(v.T) > was && m.Real(v.T) <= real && v.Shake > 0f) rattle.Invoke(app, new object[] { v.Shake, 0.22f }); was = real; }
        Step(host); me.InvulnT = 0f; me.Flash = 0f; me.Aim = turn; far.Pos = far.Disp = new V2(1500f, 80f); far.FireT = 99f;
        me.Pos = me.Disp = home + LightMocks.XY(m.Base(t)); g.Bullets.Clear(); g.Effects.Clear(); g.Zones.Clear();
        for (int k = 0; k < foes.Count; k++) {
          var e = foes[k]; var f = m.Foes[k]; var at = f.At(t); e.Pos = e.Disp = home + LightMocks.XY(at); e.Hp = e.MaxHp; e.FireT = 99f; e.FrozenT = e.FrostChillT = e.IceT = e.SlowT = 0f; e.StunT = BlastMocks.Stunned(k, t) ? 0.2f : 0f; e.Flash = 0f;
          ArenaApp.LkLifts[e.Id] = at.z; e.AirFrom = 0f; e.AirMax = 0.6f; e.AirT = at.z > 3f ? 0.3f : 0f; e.BlastOwner = me.Id; e.BlastStacks = (byte)BlastMocks.Stacks(k, t); if (turn != 0f) e.Ang = e.Facing = (me.Pos - e.Pos).Angle;
          foreach (float b in f.Struck) if (t >= b && real - m.Real(b) < 0.09f) e.Flash = 0.1f;
        }
      }
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); set("camZoom", zoom); set("camFocus", home + look + new V2(eye, 0f) - new V2(lean.X, -lean.Y)); set("trauma", 0f);
      if (i >= from && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(var_("LKLABEL", "0") == "1" ? t.ToString("0.00") : today ? (i < 340 ? "IN THE GAME  Fire, held" : "IN THE GAME  Alt: Crimson Tide") : BlastMocks.Say(t)); }
      else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    public static partial class BlastMocks  // (ShotTotemMock.cs adds the Blood Totem's, ShotWallMock.cs the Blood Wall's)
    {
        /// A move: its body's keys from its own start (KatanaMoves.cs's letters; no keys at 0: it begins from wherever the last one left it), s until the next may take over,
        /// whether it's an Alt, and what it does.
        sealed class Move { public string Name, Body; public float Len; public bool Alt; public Action<float> Do = t => { }; }

        // Its guard: bare hands, ready to cut (HmGuardClaws).
        const string Guard = "h 13 12 23|b 0 10|B 0 10|g 0|l 14 -11 25|y 0|c 4|n 12|w 8|s 0|u 0|p 0|r 0|R -6 7 0|L 7 -6 0|e 0|E 0";
        static readonly Vector2[] Near = { new Vector2(92f, -36f), new Vector2(104f, 4f), new Vector2(90f, 42f), new Vector2(134f, -18f), new Vector2(138f, 28f), new Vector2(126f, -58f), new Vector2(166f, 4f) };
        static readonly Vector3 Crowd = new Vector3(120f, -4f, 0f);

        static readonly Dictionary<string, Move> Moves = new Dictionary<string, Move> {
            // ---- The chain: every step forges another weapon out of its blood ----
            { "scythe", new Move { Name = "Reaper's Hook", Len = 0.8f, Do = t => {
                    float a = t + 0.25f, b = t + 0.4f; Fx(t + 0.04f, t + 0.6f, (app, glow, x) => app.BzScythe(Hand(x, 1), Way(x, 1), S(x, t + 0.04f, t + 0.19f) * (1f - S(x, t + 0.46f, t + 0.6f)), glow));
                    Trail(a, b + 0.02f, 1, 34f, 84f, 0.15f); Fling(a, b, 1, 82f, 34, 150f); Melt(t + 0.5f, x => Hand(x, 1) + Way(x, 1) * 44f, 26);
                    Cut(a, b, 1, 152f, -34f, 7f, 0.1f); },
                Body = "h .1 2 17 27,.19 -5 18 31,.25 4 19 29,.31 23 3 26,.37 14 -16 26,.44 5 -19 28,.58 7 -17 27,.8 13 12 23|b .1 70 22,.19 104 20,.25 92 6,.31 4 0,.37 -78 0,.44 -116 8,.58 -112 12,.8 0 10|l .1 8 9 25,.19 4 11 28,.25 10 12 27,.31 15 -7 27,.37 5 -17 25,.44 -3 -17 26,.58 2 -15 25,.8 14 -11 25"
                     + "|y .1 22,.19 44,.25 38,.31 0,.37 -36,.44 -52,.58 -44,.8 0|w .1 26,.19 34,.25 26,.31 0,.37 -24,.44 -32,.8 8|n .1 2,.19 -4,.31 26,.4 22,.58 12,.8 12|c .1 6,.19 4,.31 9.5,.44 8,.8 4|s .19 8,.31 -4,.44 -9,.8 0|R .1 -9 10 0,.19 -11 10 0,.28 6 10 4,.36 14 8 0,.58 13 8 0,.8 -6 7 0|L .1 9 -7 0,.25 9 -7 0,.36 -9 -9 0,.62 -9 -8 0,.8 7 -6 0"
                     + "|g .02 .4,.16 1,.24 0|e .24 0,.27 1,.42 1,.5 0|E .24 0,.27 .6,.42 .6,.5 0" } },

            { "talons", new Move { Name = "Red Talons", Len = 0.8f, Do = t => {
                    Fx(t + 0.02f, t + 0.56f, (app, glow, x) => { float k = S(x, t + 0.02f, t + 0.12f) * (1f - S(x, t + 0.47f, t + 0.56f)); app.BzTalons(Hand(x, 1), Way(x, 1), 1, k, glow); app.BzTalons(Hand(x, -1), Way(x, -1), -1, k, glow); });
                    float one = t + 0.19f, two = t + 0.36f, pop = t + 0.56f; Vector3 c = V(112f, -2f, 32f);
                    Rake(one, pop, c + V(-40f, 50f, 2f), c + V(34f, -50f, 4f)); Rake(two, pop, c + V(-34f, -52f, 30f), c + V(40f, 44f, -22f));
                    Fling(t + 0.16f, t + 0.23f, 1, 40f, 16, 190f); Fling(t + 0.33f, t + 0.4f, -1, 40f, 16, 190f);
                    foreach (int k in Ordered(one)) if (Dist(k, one) < 158f) { float d = 0.0005f * Dist(k, one); Hit(k, one + d, -0.9f, 0.9f, k == 0 ? 0.035f : 0.006f, k == 0 ? 3.5f : 1f); Blow(k, one + d, V(7f, -9f), 3f, 0.16f, 0f); }
                    foreach (int k in Ordered(two)) if (Dist(k, two) < 158f) { float d = 0.0005f * Dist(k, two); Hit(k, two + d, 0.9f, 0.9f, k == 0 ? 0.035f : 0.006f, k == 0 ? 3.5f : 1f); Blow(k, two + d, V(7f, 9f), 3f, 0.16f, 0f); }
                    Flash(pop, c, 52f); Blast(pop, V(96f, -2f), 96f, 26f, 15f, 0.1f, 0.07f, 7f); Spray(pop, c, 46, 150f, 120f); },
                Body = "h .08 4 17 44,.13 2 17 46,.17 17 11 42,.22 24 -4 22,.29 13 -14 18,.36 4 -2 26,.46 0 14 27,.56 7 20 34,.68 9 17 29,.8 13 12 23|l .1 12 -9 27,.22 0 -15 27,.29 4 -18 44,.33 15 -12 43,.39 24 4 22,.46 13 14 18,.56 7 -20 34,.68 9 -17 30,.8 14 -11 25|b .08 30 60,.13 20 70,.17 0 30,.22 -30 -30,.29 -60 -40,.46 30 10,.56 50 30,.8 0 10|B .22 -30 50,.29 -20 70,.33 0 30,.39 30 -30,.46 60 -40,.56 -50 30,.8 0 10"
                     + "|y .13 18,.22 -14,.29 -22,.39 14,.46 20,.56 0,.8 0|w .13 34,.22 -26,.29 -34,.39 28,.46 32,.56 0,.8 8|n .13 -6,.22 32,.29 8,.39 34,.46 28,.56 -14,.68 -8,.8 12|c .13 2,.22 9,.29 4,.39 9.5,.48 8,.56 3,.8 4|u .1 0,.15 4,.21 0,.3 0,.34 4,.39 0|s .13 8,.22 -6,.29 -8,.39 6,.56 0|R .12 -9 9 3,.21 14 8 0,.33 14 8 0,.39 -8 9 0,.8 -6 7 0|L .12 8 -7 0,.21 -7 -8 0,.31 2 -8 5,.39 15 -8 0,.62 15 -8 0,.8 7 -6 0"
                     + "|g .0 .5,.1 0,.44 0,.53 .9,.57 0|e .14 0,.16 1,.25 1,.3 0,.54 0,.56 1,.62 0|E .31 0,.33 1,.42 1,.46 0,.54 0,.56 1,.62 0" } },

            { "saws", new Move { Name = "Bonesaws", Len = 1f, Do = t => {
                    float go = t + 0.32f, end = t + 0.86f; const float r = 31f;
                    Func<float, int, Vector3> at = (x, s) => { float u = Mathf.Clamp01((x - go) / (end - go)), e = u < 0.18f ? u * 1.5f : 0.27f + (u - 0.18f) * 0.73f / 0.82f; var held = (Hand(x, 1) + Hand(x, -1)) * 0.5f + V(8f, s * 9f, 6f); var roll = V(44f + 168f * e, s * 40f * Mathf.Cos(MathX.Pi * (1.5f * e + 0.5f)) * (u > 0.02f ? -1f : 0f), r * 0.86f); return Vector3.Lerp(held, roll, S(x, go - 0.02f, go + 0.07f)); };
                    for (int s = -1; s <= 1; s += 2) { int k = s; Fx(t + 0.06f, end + 0.02f, (app, glow, x) => { var p = at(x, k); var v = at(x + 0.01f, k) - at(x - 0.01f, k); v.z = 0f; if (x < go + 0.03f) v = V(1f, 0f); app.BzSaw(p, Vector3.Lerp(V(1f, 0f), v.normalized, S(x, go, go + 0.1f)).normalized, r * S(x, t + 0.06f, t + 0.26f) * 1.0f, x * 26f, x > go, glow); });
                        Groove(go + 0.07f, end, x => at(x, k), 1.1f);
                        for (int i = 0; i < 52; i++) { float x = Mathf.Lerp(go + 0.05f, end, i / 52f); var p = at(x, k); var v = (at(x + 0.01f, k) - at(x - 0.01f, k)) / 0.02f; v.z = 0f; p.z = 5f; var b = -v.normalized; Drop(x, p, b * (70f + 130f * R(i, 1)) + V(40f * N(i, 2), 46f * N(i, 3), 110f + 130f * R(i, 4)), 1.3f + 2.2f * R(i, 5)); }
                        for (int f = 0; f < m.Foes.Count; f++) { float last = -9f; int got = 0; for (float x = go; x < end - 0.01f && got < 4; x += 0.005f) { if (x - last < 0.075f) continue; var d = Foe(f, x, 0f) - at(x, k); d.z = 0f; if (d.magnitude > r + 9f) continue; last = x; got++; Hit(f, x, 0.6f * k, got == 1 ? 0.95f : 0.6f, got == 1 ? 0.016f : 0f, got == 1 ? 2.2f : 0.8f, 22f); Blow(f, x, V(5f, d.y > 0f ? 2f : -2f), 4f, 0.1f, 0.1f); Spurt(x, Foe(f, x, 22f), V(-0.3f, 0f, 1f), 5, 150f); } } }
                    var c = V(214f, 0f, 24f); Flash(end, c, 50f); Crown(end, V(214f, 0f), 30f, 46f); Spray(end, c, 54, 190f, 170f); Shake(end, 7f, 0.05f); Blast(end, V(206f, 0f), 62f, 20f, 16f, 0.4f, 0f, 0f); },
                Body = "h .1 5 14 18,.2 1 17 17,.27 2 17 18,.34 25 7 22,.44 26 6 24,.62 22 10 26,.8 18 13 28,1 13 12 23|l .1 9 6 18,.2 6 8 17,.27 7 8 18,.34 25 -6 22,.44 26 -6 24,.62 22 -11 26,.8 18 -14 28,1 14 -11 25|b .2 30 0,.34 0 0,1 0 10|B .2 30 0,.34 0 0,1 0 10|y .2 34,.27 36,.34 -6,.5 0|w .2 40,.27 42,.34 -8,.5 0,1 8"
                     + "|n .1 18,.27 22,.34 38,.46 32,.7 12,1 12|c .1 8,.27 10,.34 8,.5 8,1 4|s .2 8,.34 0|R .1 -8 9 0,.27 -12 10 0,.34 -12 9 0,1 -6 7 0|L .1 8 -7 0,.24 8 -7 4,.34 17 -7 0,.66 17 -7 0,1 7 -6 0|g .03 .3,.2 1,.32 .8,.35 0|e .28 0,.3 1,.42 1,.5 0|E .28 0,.3 1,.42 1,.5 0" } },

            { "thorns", new Move { Name = "Briar Patch", Len = 1.06f, Do = t => {
                    float at = t + 0.34f; Shake(at, 6f, 0.05f); Crown(at, V(26f, 0f), 16f, 26f); var felt = new HashSet<int>();
                    for (int i = 0; i < 7; i++) { int n = i < 1 ? 2 : i < 3 ? 4 : 5; float s = at + 0.02f + 0.034f * i, x0 = 52f + 24f * i, wide = 16f + 9.5f * i, high = 36f + 9f * i; Shake(s, 1.5f + 0.5f * i);
                        for (int j = 0; j < n; j++) { int sd = i * 11 + j; float y = -3f + (n == 1 ? 0f : Mathf.Lerp(-wide, wide, j / (n - 1f))) + 5f * N(sd, 1), h = high * (0.8f + 0.35f * R(sd, 2)); var foot = V(x0 + 9f * N(sd, 3), y); var tip = foot + V(20f + 9f * N(sd, 4), 0.28f * y + 8f * N(sd, 5), h); float born = s + 0.02f * R(sd, 6), die = t + 0.8f + 0.02f * i + 0.03f * R(sd, 7);
                            Fx(born, die + 0.1f, (app, glow, x) => app.BzThorn(foot, tip, 3.6f + 0.055f * h, Spring((x - born) / 0.13f) * (1f - S(x, die, die + 0.1f)), glow)); Stain(born, foot, 11f); Spurt(born, foot + V(0f, 0f, 4f), V(0.3f, 0f, 1f), 5, 150f); for (int k = 0; k < 7; k++) { float u = (k + 1f) / 8f; Drop(die, Vector3.Lerp(foot, tip, u), V(50f * N(sd, k), 50f * N(sd, k + 9), 40f * R(sd, k + 20)), 1.6f + 2f * R(sd, k + 30)); } }
                        foreach (int k in Ordered(s)) { var p = Foe(k, s, 0f); if (felt.Contains(k) || p.x > x0 + 16f || Mathf.Abs(p.y) > wide + 26f) continue; felt.Add(k); Hit(k, s + 0.02f, 0f, 1.1f, 0.02f, 3f); Blow(k, s + 0.02f, V(14f, 0.1f * p.y), 46f, 0.62f, 0.3f); Spurt(s + 0.03f, p + V(0f, 0f, 26f), V(0f, 0f, 1f), 10, 190f); } } },
                Body = "h .1 8 10 40,.19 2 7 52,.27 1 7 54,.31 15 6 38,.34 20 5 10,.56 20 5 9,.72 15 11 28,.84 15 15 32,1.06 13 12 23|l .1 8 -8 40,.19 2 -6 52,.27 1 -6 54,.31 15 -6 38,.34 20 -6 10,.56 20 -6 9,.72 15 -12 28,.84 15 -15 32,1.06 14 -11 25|n .1 -4,.27 -24,.34 48,.56 46,.72 4,.84 -4,1.06 12|c .1 7,.19 0,.27 -1,.34 11,.56 10.5,.74 3,1.06 4|u .14 0,.21 9,.28 10,.34 0|w .1 0,.84 0,1.06 8|y .1 0"
                     + "|R .1 -6 8 0,.24 -5 8 6,.34 -11 9 0,.64 -11 9 0,1.06 -6 7 0|L .1 7 -7 0,.24 8 -8 9,.34 14 -8 0,.64 14 -8 0,1.06 7 -6 0|g .03 .2,.25 1,.34 .8,.37 0,.62 0,.74 .7,.84 0|e .27 0,.29 1,.36 1,.42 0|E .27 0,.29 1,.36 1,.42 0" } },

            { "moon", new Move { Name = "Blood Moon", Len = 1.56f, Do = t => {
                    float at = t + 0.86f; Func<float, float> k_ = x => S(x, t + 0.12f, t + 0.42f) * (1f - S(x, t + 1.2f, t + 1.36f)); Fx(t + 0.12f, t + 1.36f, (app, glow, x) => app.BzMoonBlade(Hand(x, 1), Way(x, 1), k_(x), glow));
                    Trail(t + 0.48f, at + 0.01f, 1, 22f, 122f, 0.17f); Fling(t + 0.5f, at, 1, 112f, 60, 110f); Melt(t + 1.22f, x => Hand(x, 1) + Way(x, 1) * 62f, 40);
                    Orbit(t + 0.06f, t + 0.44f, x => Hand(x, 1) + Way(x, 1) * 40f, 58f);
                    Shake(at, 16f, 0.13f); Flash(at, V(112f, 0f, 14f), 90f); Ripple(at, V(112f, 0f), 138f); Ripple(at + 0.06f, V(112f, 0f), 96f); Fissure(at, V(34f, 0f), V(232f, 0f));
                    for (int i = 0; i < 10; i++) { float x = 52f + 19f * i, s = at + 0.012f * i; for (int e = -1; e <= 1; e += 2) Geyser(s, V(x, e * 3f), V(6f, e * (26f + 10f * R(i, e + 2)), 0f), 54f + 46f * R(i, e + 5) * Mathf.Sin(0.4f + 0.28f * i), 6.5f + 3f * R(i, e + 8)); }
                    Crown(at + 0.01f, V(118f, 0f), 54f, 66f); Spray(at, V(118f, 0f, 8f), 90, 200f, 290f); Pool(at, t + 1.9f, V(122f, 0f), 62f);
                    foreach (int k in Ordered(at)) { var p = Foe(k, at, 0f); float d = 0.0008f * p.x; Hit(k, at + d, p.y > 0f ? 1.2f : -1.2f, 1.3f, 0.004f, 1f); Blow(k, at + d, V(20f, (p.y >= 0f ? 1f : -1f) * 44f), 50f, 0.56f, 0.6f); } },
                Body = "h .12 2 14 20,.24 -3 13 24,.38 -4 8 46,.5 2 4 56,.62 6 3 56,.76 14 2 50,.86 23 2 16,1.16 22 2 16,1.34 15 9 24,1.56 13 12 23|l .12 8 4 22,.24 3 6 27,.38 1 2 46,.5 4 -3 55,.62 8 -3 55,.76 14 -3 50,.86 22 -3 15,1.16 21 -3 15,1.34 15 -9 25,1.56 14 -11 25|b .12 150 -16,.24 158 -10,.38 170 40,.5 180 60,.62 90 90,.76 0 62,.86 0 -6,1.16 0 -5,1.56 0 10"
                     + "|y .24 20,.44 0|w .12 30,.24 38,.5 0,1.2 0,1.56 8|n .12 20,.24 24,.38 -6,.5 -22,.62 -6,.76 10,.86 46,1.16 42,1.36 12|c .12 9,.3 11,.42 2,.52 0,.62 6,.76 4,.86 14,1.16 13,1.36 5,1.56 4|u .32 0,.46 34,.58 54,.68 56,.78 36,.86 0|p .44 0,.54 60,.66 200,.78 322,.86 360,1.56 360"
                     + "|R .12 -10 9 0,.32 -11 9 0,.46 -6 8 4,.6 4 8 9,.76 2 8 5,.86 15 9 0,1.2 15 9 0,1.56 -6 7 0|L .12 9 -7 0,.32 9 -7 0,.46 8 -8 9,.6 8 -8 11,.76 -4 -8 5,.86 -12 -9 0,1.24 -12 -9 0,1.56 7 -6 0|g .02 .3,.3 1,.44 0|e .44 0,.48 .8,.88 .8,.96 0|E .44 0,.48 .8,.88 .8,.96 0" } },

            { "cyclone", new Move { Name = "Red Cyclone", Len = 1.14f, Do = t => {
                    float a = t + 0.16f, b = t + 0.84f; Func<float, float> k = x => S(x, t + 0.05f, t + 0.18f) * (1f - S(x, b + 0.06f, b + 0.18f)); Fx(t + 0.05f, b + 0.18f, (app, glow, x) => { app.BzSabre(Hand(x, 1), Way(x, 1), -1f, 76f * k(x), glow); app.BzSabre(Hand(x, -1), Way(x, -1), -1f, 76f * k(x), glow); app.BzTwister(Later(x), x - a, S(x, a, a + 0.3f) * (1f - S(x, b - 0.04f, b + 0.16f)), glow); });
                    Trail(a, b, 1, 24f, 80f, 0.13f); Trail(a, b, -1, 24f, 80f, 0.13f); Fling(a, b, 1, 74f, 46, 130f); Fling(a, b, -1, 74f, 46, 130f); Pool(a, t + 1.3f, V(0f, 0f), 50f);
                    Drag(t + 0.24f, b, b + 0.02f, 1.25f); Shake(b, 9f, 0.07f); Ripple(b, V(0f, 0f), 128f); Spray(b, V(0f, 0f, 20f), 60, 260f, 130f); for (int i = 0; i < 4; i++) Shake(t + 0.28f + 0.13f * i, 2.5f); },
                Body = "h .08 8 -12 26,.16 6 20 28,.3 4 24 30,.78 4 24 32,.9 8 22 24,1.14 13 12 23|l .08 8 12 26,.16 6 -20 28,.3 4 -24 30,.78 4 -24 32,.9 8 -22 24,1.14 14 -11 25|b .08 -30 0,.16 84 4,.3 92 4,.78 92 10,.9 74 -6,1.14 0 10|B .08 30 0,.16 -84 4,.3 -92 4,.78 -92 10,.9 -74 -6,1.14 0 10"
                     + "|y .08 50,.16 20,.3 -210,.44 -520,.58 -860,.72 -1180,.84 -1420,.94 -1440,1.14 -1440|w .08 20,.3 0,.9 0,1.14 8|n .08 24,.3 2,.78 0,.9 26,1.14 12|c .08 9,.2 4,.7 3,.9 11,1.14 4|u .1 0,.24 8,.5 15,.72 14,.86 0|R .08 -6 8 0,.24 -2 8 3,.72 -2 8 4,.86 -11 10 0,1.14 -6 7 0|L .08 7 -7 0,.24 6 -5 9,.72 6 -5 9,.86 12 -9 0,1.14 7 -6 0|g .02 .6,.14 0|e .14 0,.16 1,.86 1,.96 0|E .14 0,.16 1,.86 1,.96 0" } },

            { "volley", new Move { Name = "Spear Gallery", Len = 1.04f, Do = t => {
                    for (int i = 0; i < 7; i++) { int k = new[] { 0, 2, 1, 5, 3, 4, 6 }[i]; float born = t + 0.05f + 0.03f * i, go = t + 0.42f + 0.046f * i, hit = go + 0.1f, die = t + 0.9f + 0.012f * i; float g = (i - 3f) * 0.42f; var rest = V(2f - 5f * Mathf.Abs(i - 3f), 66f * Mathf.Sin(g), 26f + 66f * Mathf.Cos(g)); 
                        Func<float, Vector3> mark = x => Foe(k, x, 20f); 
                        Fx(born, die + 0.08f, (app, glow, x) => { Vector3 to = mark(Mathf.Min(x, go)), d = (to - rest).normalized, p; if (x < go) p = rest - d * (10f * S(x, go - 0.1f, go - 0.01f)); else if (x < hit) p = Vector3.Lerp(rest, mark(hit) - d * 12f, (x - go) / 0.1f); else p = mark(x) - d * 12f + V(0f, 0f, 0f); if (x >= hit) d = (V(1f, 0.1f * N(k, 1), -0.55f)).normalized; app.BzSpear(p, d, 66f * S(x, born, born + 0.12f) * (1f - S(x, die, die + 0.08f)), x >= go && x < hit, glow); });
                        Hit(k, hit, 0f, 1.05f, 0.012f, 2.8f); Blow(k, hit, V(13f, 0f), 6f, 0.2f, 0f); Spurt(hit, Foe(k, hit, 24f), V(1f, 0f, 0.5f), 12, 210f); float d2 = die; Hit(k, d2, 0f, 0.9f, 0.004f, 1.5f); Blow(k, d2, V(8f, 3f * N(k, 3)), 14f, 0.32f, 0.3f); Spurt(d2, Foe(k, d2, 24f), V(0f, 0f, 1f), 12, 190f); }
                    Flash(t + 0.9f, V(122f, 0f, 24f), 70f); Shake(t + 0.9f, 6f, 0.05f); },
                Body = "l .1 12 -9 32,.24 8 -14 50,.38 2 -15 53,.44 18 -9 42,.5 26 -4 30,.74 25 -5 30,.88 14 -7 27,1.04 14 -11 25|h .1 6 15 24,.38 9 16 28,.46 0 17 26,.74 2 17 26,.86 20 9 30,.9 13 10 25,1.04 13 12 23|B .24 0 70,.38 0 90,.46 0 10,1.04 0 10|b .74 0 20,.88 0 60,1.04 0 10|y .24 -8,.38 -16,.48 12,.74 12,1.04 0|w .24 -24,.38 -32,.48 24,.74 22,.9 4,1.04 8"
                     + "|n .1 6,.24 -10,.38 -18,.48 28,.74 24,.9 10,1.04 12|c .1 6,.24 2,.38 1,.48 8,.74 7,1.04 4|R .12 -8 9 0,.4 -8 9 0,.5 -12 9 0,1.04 -6 7 0|L .24 8 -7 0,.38 6 -7 5,.48 16 -8 0,.78 16 -8 0,1.04 7 -6 0|g .02 .5,.3 1,.42 0,.74 0,.86 .8,.9 0|e .4 0|E .4 0,.42 1,.54 1,.62 0" } },

            // ---- The Alts, each by itself: paid for in health, and they drink it back ----
            { "wyrm", new Move { Name = "Crimson Wyrm", Alt = true, Len = 2.1f, Do = t => {
                    float up = t + 0.3f, bite = t + 1.2f; Pay(t + 0.28f); Pool(t + 0.2f, t + 1.75f, V(-52f, -30f), 42f); Pool(bite, t + 2.5f, V(128f, 2f), 66f); Shake(up, 7f, 0.05f); Crown(up, V(-52f, -30f), 34f, 52f); Spray(up, V(-52f, -30f, 6f), 44, 120f, 260f);
                    var path = new Curve(V(-54f, -30f, -260f), V(-54f, -30f, -60f), V(-58f, -32f, 40f), V(-60f, -34f, 100f), V(-34f, -28f, 150f), V(10f, -18f, 160f), V(60f, -10f, 136f), V(102f, -2f, 78f), V(126f, 1f, 6f), V(136f, 3f, -70f), V(140f, 4f, -260f), V(140f, 4f, -560f));
                    Func<float, float> head = x => { float top = 470f, x0 = 190f; if (x < t + 0.98f) return x0 + (top - x0) * S(x, up, t + 0.82f) - 26f * S(x, t + 0.84f, t + 0.98f); float u = (x - t - 0.98f) / 0.22f; return u < 1f ? top - 26f + 176f * u * u : top + 150f + (x - bite) * 760f; };
                    Fx(up, t + 1.85f, (app, glow, x) => app.BzWyrm(path, head(x), 330f, 15.5f, S(x, t + 0.6f, t + 0.84f) * (1f - S(x, bite - 0.02f, bite + 0.03f)) + 0.12f, x, glow));
                    for (int i = 0; i < 60; i++) { float x = Mathf.Lerp(up + 0.1f, bite, i / 60f), at = head(x) - 300f * R(i, 1); var p = path.At(at); if (p.z > 8f) Drop(x, p, V(20f * N(i, 2), 20f * N(i, 3), -10f), 1.5f + 2f * R(i, 4)); }
                    Shake(bite, 18f, 0.13f); Flash(bite, V(126f, 1f, 16f), 96f); Crown(bite, V(126f, 1f), 62f, 84f); Ripple(bite, V(126f, 1f), 150f); Ripple(bite + 0.07f, V(126f, 1f), 104f); Spray(bite, V(126f, 1f, 8f), 110, 210f, 320f);
                    Blast(bite, V(126f, 1f), 120f, 44f, 62f, 0.7f, 0f, 0f, 0.66f); float gone = t + 1.64f; Crown(gone, V(138f, 4f), 30f, 40f); Shake(gone, 5f); Home(bite + 0.16f, 0.04f); },
                Body = "h .12 11 8 40,.2 8 7 48,.28 20 6 10,.44 20 7 9,.62 10 16 34,.8 3 17 52,1.0 -2 15 55,1.1 20 7 44,1.18 27 3 30,1.44 26 4 29,1.66 15 14 32,1.84 14 15 33,2.1 13 12 23|l .12 11 -8 40,.2 8 -7 48,.28 20 -7 10,.44 20 -8 9,.62 12 -13 24,.8 8 -16 28,1.0 11 -14 31,1.14 0 -16 26,1.44 0 -16 25,1.66 15 -14 32,1.84 14 -15 33,2.1 14 -11 25"
                     + "|b .2 0 60,.28 0 -40,.62 0 50,1.0 0 90,1.14 0 0,1.44 0 0,2.1 0 10|n .2 -10,.28 46,.44 44,.64 0,.84 -14,1.0 -20,1.16 32,1.44 26,1.66 -6,1.84 -8,2.1 12|c .12 4,.2 1,.28 12,.44 11,.64 4,1.0 1,1.16 8,1.44 7,1.7 2,2.1 4|u .14 0,.2 5,.27 0|w .44 0,.8 30,1.0 38,1.16 -22,1.44 -18,1.66 0,2.1 8|y .6 0,1.0 14,1.16 -8,1.6 0"
                     + "|R .12 -6 8 0,.28 -10 9 0,.6 -10 9 0,1.04 -10 9 0,1.16 -13 9 0,1.6 -13 9 0,1.8 -6 7 0|L .12 8 -7 0,.28 12 -8 0,.6 12 -8 0,1.0 8 -7 3,1.14 18 -7 0,1.6 18 -7 0,1.8 7 -6 0|g .03 0,.2 1,.28 .6,.44 .6,.9 1,1.1 .2,1.4 0,1.6 1,1.86 .6,2.1 0|e .2 0,.22 1,.32 1,.4 0,1.02 0,1.05 1,1.2 1,1.3 0|E .2 0,.22 1,.32 1,.4 0" } },

            { "letting", new Move { Name = "Heartrend", Alt = true, Len = 2f, Do = t => {
                    float a = t + 0.3f, b = t + 1.0f, pop = t + 1.08f; Pay(t + 0.2f); Func<float, Vector3> heart = x => Later(x) + V(32f - 14f * S(x, b - 0.03f, b + 0.05f), 0f, 98f - 58f * S(x, b - 0.03f, b + 0.05f)); for (int k = 0; k < m.Foes.Count; k++) Lift(k, a + 0.02f * k, pop + 0.03f * k, 20f);
                    for (int k = 0; k < m.Foes.Count; k++) { int i = k; float s = a + 0.02f * k; Fx(s, b, (app, glow, x) => app.BzVein(Foe(i, x, 24f), heart(x), S(x, s, s + 0.16f), S(x, b - 0.12f, b), x - t, i, glow)); Hit(k, s, 3.1f, 0.7f, 0f, 1.2f); for (int j = 0; j < 4; j++) m.Foes[k].Struck.Add(s + 0.12f + 0.15f * j); spent[k] = b - 0.05f; }
                    Func<float, float> beat = x => { float u = Mathf.Repeat((x - t - 0.34f) / 0.24f, 1f); return 1f + 0.22f * Mathf.Exp(-7f * u) * Mathf.Sin(9f * u + 0.6f); }; Fx(t + 0.28f, b + 0.06f, (app, glow, x) => app.BzHeart(heart(x), 29f * S(x, t + 0.28f, t + 0.86f) * beat(x) * (1f - 0.62f * S(x, b - 0.02f, b + 0.06f)), x - t, glow)); for (int i = 0; i < 3; i++) { float s = t + 0.35f + 0.24f * i; Shake(s, 3f + i); Ripple(s, V(0f, 0f), 46f + 16f * i); }
                    Shake(pop, 15f, 0.14f); Flash(b + 0.05f, V(18f, 0f, 38f), 54f); Spray(b + 0.05f, V(18f, 0f, 38f), 40, 180f, 60f);
                    for (int k = 0; k < m.Foes.Count; k++) { int i = k; float s = pop + 0.03f * k, die = s + 0.34f; Hit(k, s, 0f, 1.3f, 0.01f, 3f, 30f); Fx(s, die + 0.1f, (app, glow, x) => app.BzBurstThorns(Foe(i, x, 24f), 46f * Spring((x - s) / 0.12f) * (1f - S(x, die, die + 0.1f)), i, glow)); Flash(s, Foe(k, s, 24f), 30f); Spurt(s, Foe(k, s, 24f), V(0f, 0f, 1f), 22, 230f); Blow(k, s, V(16f + 6f * N(k, 1), 12f * N(k, 2)), 30f, 0.5f, 0.6f); Spurt(die, Foe(k, die, 24f), V(0f, 0f, 1f), 12, 150f); }
                    Home(t + 1.3f, 0.06f); },
                Body = "h .12 18 6 30,.2 25 8 30,.34 20 18 34,.6 12 21 46,.86 10 19 50,.96 11 17 51,1.02 14 2 38,1.06 13 1.5 32,1.24 13 2 31,1.42 12 18 34,1.7 11 20 35,2 13 12 23|l .12 18 -6 30,.2 25 -8 30,.34 20 -18 34,.6 12 -21 46,.86 10 -19 50,.96 11 -17 51,1.02 14 -2 38,1.06 13 -1.5 32,1.24 13 -2 31,1.42 12 -18 34,1.7 11 -20 35,2 14 -11 25"
                     + "|b .2 0 0,.5 30 50,.96 20 70,1.04 0 60,2 0 10|B .2 0 0,.5 -30 50,.96 -20 70,1.04 0 60,2 0 10|w .1 0,1.7 0,2 8|n .12 20,.2 26,.36 4,.6 -14,.96 -20,1.04 34,1.24 32,1.44 -16,1.7 -14,2 12|c .12 6,.2 7,.4 5,.6 3,.96 1,1.04 10,1.24 9.5,1.44 1,1.7 1.5,2 4|u .4 0,.6 5,.96 9,1.03 0,1.34 0,1.46 4,1.66 3,1.76 0|R .14 -8 9 0,.5 -7 10 0,.6 -6 9 3,.96 -6 9 4,1.04 -9 10 0,2 -6 7 0|L .14 11 -7 0,.5 9 -9 0,.6 7 -9 4,.96 7 -9 5,1.04 11 -9 0,2 7 -6 0"
                     + "|g .05 0,.3 .8,.8 1,1.0 1,1.2 1,1.42 0|e .16 0,.19 1,.34 1,.44 0,.96 0,.98 1,1.1 1,1.2 0|E .16 0,.19 1,.34 1,.44 0,.96 0,.98 1,1.1 1,1.2 0" } },

            { "maw", new Move { Name = "The Red Maw", Alt = true, Len = 2.05f, Do = t => {
                    float dip = t + 0.3f, one = t + 1.0f, two = t + 1.28f, end = t + 1.6f; var c = Crowd + V(4f, 2f); Pay(dip); Shake(dip, 5f, 0.04f); Crown(dip, V(24f, 4f), 12f, 24f); Creep(dip, t + 0.5f, V(26f, 4f), c - V(80f, 0f)); Pool(t + 0.42f, end + 0.5f, c, 98f);
                    Func<float, float> shut = x => x < two - 0.1f ? Mathf.Pow(Mathf.Clamp01((x - one + 0.1f) / 0.1f), 2.2f) * (1f - 0.55f * S(x, one + 0.06f, two - 0.1f)) : 0.45f + 0.55f * Mathf.Pow(Mathf.Clamp01((x - two + 0.1f) / 0.1f), 2.2f);
                    Fx(t + 0.46f, end + 0.16f, (app, glow, x) => app.BzMaw(c, 94f, 104f, u => Spring((x - t - 0.52f - 0.12f * u) / 0.2f) * (1f - S(x, end, end + 0.16f)), shut(x), x, glow)); Shake(t + 0.6f, 6f);
                    for (int i = 0; i < 40; i++) { float g = i * 2.4f; Drop(t + 0.56f + 0.1f * R(i, 1), c + V(Mathf.Cos(g) * 94f, Mathf.Sin(g) * 94f, 6f), V(40f * Mathf.Cos(g), 40f * Mathf.Sin(g), 130f + 120f * R(i, 2)), 1.6f + 2f * R(i, 3)); }
                    for (int k = 0; k < m.Foes.Count; k++) { var d = c - Foe(k, t + 0.56f, 0f); d.z = 0f; Blow(k, t + 0.56f + 0.02f * k, d * 0.52f, 5f, 0.38f, 0.1f, true); }
                    foreach (float at in new[] { one, two }) { bool big = at == two; Shake(at, big ? 18f : 11f, big ? 0.13f : 0.08f); Flash(at, c + V(0f, 0f, 30f), big ? 84f : 60f); Spray(at, c + V(0f, 0f, 34f), big ? 90 : 50, big ? 210f : 130f, big ? 250f : 180f); foreach (int k in Ordered(at)) Hit(k, at + 0.003f * k, 0f, big ? 1.3f : 1f, 0.003f, 1f, 30f); if (!big) foreach (int k in Ordered(at)) m.Foes[k].Struck.Add(at); }
                    Crown(two, c, 58f, 70f); Ripple(two, c, 150f); for (int k = 0; k < m.Foes.Count; k++) { float g = k * 2.4f; home[k] = ends[k]; Blow(k, end - 0.06f + 0.01f * k, V(44f * Mathf.Cos(g), 44f * Mathf.Sin(g)), 46f, 0.56f, 0.6f, true); } for (int i = 0; i < 70; i++) { float g = i * 2.4f; Drop(end + 0.04f * R(i, 5), c + V(Mathf.Cos(g) * 60f * R(i, 1), Mathf.Sin(g) * 60f * R(i, 1), 14f + 60f * R(i, 2)), V(70f * Mathf.Cos(g), 70f * Mathf.Sin(g), 70f * R(i, 3)), 1.8f + 2.4f * R(i, 4)); }
                    Home(two + 0.14f, 0.035f); },
                Body = "h .1 7 14 42,.19 2 14 51,.25 11 10 40,.3 20 7 6,.46 20 7 5,.58 15 11 22,.78 12 17 40,.9 11 18 44,.97 18 10 38,1.0 21 7 34,1.1 20 8 34,1.18 14 15 42,1.25 19 9 38,1.28 23 5 31,1.5 22 6 30,1.66 13 15 32,1.82 13 16 33,2.05 13 12 23|l .12 14 -12 28,.3 4 -15 22,.5 6 -14 20,.78 12 -17 40,.9 11 -18 44,.97 18 -10 38,1.0 21 -7 30,1.1 20 -8 30,1.18 14 -15 42,1.25 19 -9 34,1.28 23 -5 27,1.5 22 -6 27,1.66 13 -15 32,1.82 13 -16 33,2.05 14 -11 25"
                     + "|b .19 0 90,.3 0 -70,.5 0 -60,.8 20 60,1.0 0 0,1.18 20 50,1.28 0 0,1.6 0 20|B .8 -20 60,1.0 0 0,1.18 -20 50,1.28 0 0,1.6 0 10|n .12 -4,.19 -10,.3 52,.48 52,.62 16,.78 -8,.9 -14,1.0 26,1.1 22,1.18 0,1.28 38,1.5 34,1.68 -8,1.82 -8,2.05 12|c .12 2,.19 0,.3 13,.48 12.5,.7 5,.9 2,1.0 8,1.18 4,1.28 10,1.5 9.5,1.7 2,2.05 4|w .12 18,.3 -18,.5 -14,.7 0,1.8 0,2.05 8|s .12 4,.3 -6,.6 0"
                     + "|R .12 -7 8 0,.3 -12 9 0,.7 -11 9 0,1.8 -9 9 0,2.05 -6 7 0|L .12 8 -7 4,.3 15 -8 0,.7 14 -8 0,1.8 12 -8 0,2.05 7 -6 0|g .03 .2,.24 1,.44 1,.56 .3,.9 1,1.28 .7,1.4 .2,1.56 1,1.84 .5,2.05 0|e .2 0,.22 1,.34 1,.4 0,.92 0,.94 1,1.04 1,1.1 0,1.2 0,1.22 1,1.33 1,1.4 0|E .92 0,.94 1,1.04 1,1.1 0,1.2 0,1.22 1,1.33 1,1.4 0" } },

            { "tide", new Move { Name = "Crimson Tide, ridden", Alt = true, Len = 1.95f, Do = t => {
                    float a = t + 0.36f, crash = t + 1.16f; const float far = 196f; Pay(t + 0.3f); Func<float, float> go = x => far * Mathf.Pow(Mathf.Clamp01((x - a) / (crash - a)), 1.35f); moved.Add(new Vector4(a, crash, far, 1.35f));
                    Func<float, float> high = x => 74f * S(x, t + 0.28f, t + 0.62f) * (1f - Mathf.Pow(Mathf.Clamp01((x - crash + 0.1f) / 0.2f), 2f)); Pool(t + 0.1f, t + 0.7f, V(-4f, 0f), 54f);
                    Fx(t + 0.28f, crash + 0.12f, (app, glow, x) => app.BzTide(V(go(x) + 20f, 0f), high(x), 112f * S(x, t + 0.24f, t + 0.56f), S(x, t + 0.5f, t + 0.8f) + 0.5f * S(x, crash - 0.1f, crash + 0.08f), x, glow)); Shake(t + 0.4f, 5f);
                    for (int i = 0; i < 130; i++) { float x = Mathf.Lerp(t + 0.46f, crash, i / 130f), u = N(i, 1); Drop(x, V(go(x) + 34f - 26f * u * u, 104f * u, high(x) * Mathf.Sqrt(1f - 0.9f * u * u)), V(150f + 90f * R(i, 2), 40f * u, 10f + 70f * R(i, 3)), 1.4f + 2.4f * R(i, 4)); }
                    for (int k = 0; k < m.Foes.Count; k++) { var p = m.Foes[k].Stand; float x = a; while (x < crash - 0.02f && go(x) + 40f - 0.002f * p.y * p.y < p.x) x += 0.004f; float end = far + 52f + 18f * N(k, 5); Hit(k, x, 0f, 1.1f, 0.012f, 3f); Spurt(x, p + V(0f, 0f, 24f), V(1f, 0f, 0.8f), 12, 210f); Carry(k, x, crash, go, p.x - go(x), 24f + 6f * ((k * 3) % 7)); Hit(k, crash + 0.004f * k, 0f, 1.2f, 0.002f, 1f); ends[k] = Foe(k, crash, 0f); home[k] = ends[k]; Blow(k, crash + 0.004f * k, V(38f + 14f * R(k, 6), 20f * N(k, 7)), 48f, 0.58f, 0.6f, true); }
                    var c = V(far + 58f, 0f); Shake(crash, 17f, 0.11f); Flash(crash, c + V(0f, 0f, 18f), 92f); for (int i = -2; i <= 2; i++) Crown(crash + 0.02f * Mathf.Abs(i), c + V(-5f * i * i, 40f * i), 30f, 66f - 9f * Mathf.Abs(i)); Ripple(crash, c, 150f); Spray(crash, c + V(0f, 0f, 10f), 110, 230f, 270f); Pool(crash, t + 2.5f, c, 74f); Home(crash + 0.2f, 0.035f); },
                Body = "h .1 9 15 18,.2 4 18 12,.28 6 18 12,.4 15 17 42,.5 10 20 46,.64 4 24 36,.84 5 24 34,1.02 2 20 46,1.12 20 9 44,1.18 24 7 20,1.4 22 8 18,1.58 13 16 32,1.72 13 16 33,1.95 13 12 23|l .1 11 -14 18,.2 7 -17 12,.28 8 -17 12,.4 16 -16 42,.5 17 -16 42,.64 20 -14 32,.84 19 -15 34,1.02 6 -18 46,1.12 20 -9 44,1.18 24 -8 20,1.4 22 -9 18,1.58 13 -16 32,1.72 13 -16 33,1.95 14 -11 25"
                     + "|n .1 18,.24 34,.4 -12,.52 -6,.64 14,.84 12,1.02 -12,1.18 42,1.4 38,1.6 -8,1.74 -8,1.95 12|c .1 6,.26 12,.4 1,.54 6,.68 9,.84 8,1.02 4,1.18 12,1.4 11,1.6 2,1.95 4|y .4 0,.6 34,.84 36,1.04 16,1.16 0|w .2 0,.44 0,.62 22,.9 22,1.16 0,1.7 0,1.95 8|s .5 0,.66 -7,.78 6,.9 -6,1.02 0|u .3 0,.46 40,.62 62,.8 65,.96 63,1.06 66,1.17 0"
                     + "|R .1 -6 8 0,.26 -7 9 0,.5 -11 6 0,1.02 -11 6 0,1.1 -6 8 5,1.18 -11 9 0,1.6 -11 9 0,1.95 -6 7 0|L .1 8 -7 0,.26 9 -8 0,.5 12 -4 0,1.02 12 -4 0,1.1 9 -7 6,1.18 14 -8 0,1.6 14 -8 0,1.95 7 -6 0|g .02 .3,.24 1,.38 0,1.4 0,1.56 1,1.8 .4,1.95 0|e .28 0,.31 1,.46 1,.56 .5,1.04 .5,1.1 1,1.22 1,1.3 0|E .28 0,.31 1,.46 1,.56 .5,1.04 .5,1.1 1,1.22 1,1.3 0" } },
        };

        /// The lists, played into each other.
        const string Chain = "scythe talons saws thorns moon";
        static readonly Dictionary<string, string> Shows = new Dictionary<string, string> {
            { "chain", Chain }, { "show-wyrm", Chain + " wyrm" }, { "a-wyrm", "wyrm" }, { "a-letting", "letting" }, { "a-maw", "maw" }, { "a-tide", "tide" },
        };
        /// The chain builder's clips: a move cut out of the list it belongs in (so the chain as it is plays without a seam), or, for one that isn't in it, out of the moves before it.
        static readonly Dictionary<string, string> Cuts = new Dictionary<string, string> {
            { "c-scythe", Chain + " scythe:5" }, { "c-talons", Chain + ":1" }, { "c-saws", Chain + ":2" }, { "c-thorns", Chain + ":3" }, { "c-moon", Chain + ":4" }, { "c-cyclone", "scythe talons cyclone:2" }, { "c-volley", "scythe talons volley:2" },
        };
        public static float From, To, Zoom; public static V2 Look;  // the part of the list a clip shows (s), and its camera

        static LightMock m; static List<Vector3> home, ends;  // where each enemy walks back to, and where it will be once every blow has run out
        static readonly Dictionary<int, int> walks = new Dictionary<int, int>(); static readonly List<Vector3> stun = new List<Vector3>(); static readonly List<Vector2> landed = new List<Vector2>(); static readonly Dictionary<int, float> spent = new Dictionary<int, float>();
        static readonly List<KeyValuePair<float, string>> said = new List<KeyValuePair<float, string>>(); static readonly List<Vector4> moved = new List<Vector4>(); static readonly List<Vector2> health = new List<Vector2>(); static int held;
        static readonly List<Action<ArenaApp, bool>> fx = new List<Action<ArenaApp, bool>>(); static readonly List<Action<ArenaApp>> floor = new List<Action<ArenaApp>>(); static readonly List<BzDrop> drops = new List<BzDrop>();
        static readonly List<Rise> rises = new List<Rise>(); struct Rise { public int K; public float A, B, Up; }
        static ArenaApp.KtClip body;
        static Vector3 V(float x, float y, float z = 0f) => new Vector3(x, y, z);
        static float S(float t, float a, float b) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }
        static float R(int a, int b) => ArenaApp.BzRand(a * 131 + b * 17 + 5); static float N(int a, int b) => 2f * R(a, b) - 1f;
        /// Up fast, a little too far, and back.
        static float Spring(float u) => u <= 0f ? 0f : u < 1f ? 1.14f * (1f - (1f - u) * (1f - u) * (1f - u)) : 1f + 0.14f * Mathf.Exp(-4f * (u - 1f)) * Mathf.Cos(5f * (u - 1f));
        public static bool Stunned(int k, float t) { foreach (var s in stun) if ((int)s.x == k && t >= s.y && t < s.z) return true; return false; }
        public static string Say(float t) { string s = ""; foreach (var k in said) if (t >= k.Key) s = k.Value; return s; }
        /// How many drops circle an enemy: one a move that has hit it.
        public static int Stacks(int k, float t) { if (wall || totem) return 0; if (spent.TryGetValue(k, out float gone) && t >= gone) return 0; int n = held; float last = -9f; foreach (var l in landed.Where(l => (int)l.x == k).OrderBy(l => l.y)) if (l.y <= t && l.y - last > 0.3f) { n++; last = l.y; } return Mathf.Min(10, n); }
        /// The camera keeps up with him, a little late.
        public static float Eye(float t) { if (wall) return 0f; float e = 0f; for (int i = 0; i < 14; i++) e += m.Base(t - 0.025f * i).x; return 0.62f * e / 14f; }

        public static LightMock Of(string id)
        {
            WallMoves(); TotemMoves(); wall = id.StartsWith("w-"); int only = -1; if (Cuts.TryGetValue(id, out var cut)) { id = cut.Split(':')[0]; only = int.Parse(cut.Split(':')[1]); }
            bool listed = Shows.TryGetValue(id, out var line), show = listed && only < 0; var ids = (listed ? line : id).Split(' '); bool alt = Moves[ids[ids.Length - 1]].Alt; Zoom = alt ? 2.6f : 2.95f; Look = alt ? new V2(74f, -66f) : new V2(76f, -38f); held = alt && ids.Length == 1 ? 4 : 1; LightMocks.Turn = wall ? WallTurn : 0f; if (wall) { Zoom = WallZoom; Look = WallLook; }
            m = new LightMock { Glow = t => 0f }; walks.Clear(); fx.Clear(); floor.Clear(); moved.Clear(); said.Clear(); stun.Clear(); landed.Clear(); spent.Clear(); drops.Clear(); health.Clear(); rises.Clear();
            totem = TotemAt(id); foreach (var p in totem ? new Vector2[0] : wall ? WallFoes : Near) m.Foes.Add(new LightMock.Foe { Type = EnemyType.Guard, Stand = V(p.x, p.y) });
            home = m.Foes.Select(f => f.Stand).ToList(); ends = home.ToList();
            // the body: each move's keys laid after the last one's, from where that one had got to
            float lead = show ? 0.3f : 0f, at = lead; var starts = new List<float>(); var keys = new Dictionary<char, List<float[]>>();
            foreach (var g in Parse(Guard, true)) { keys[g.Key] = new List<float[]> { g.Value[0], Copy(g.Value[0], lead) }; }
            for (int i = 0; i < ids.Length; i++)
            {
                var mv = Moves[ids[i]]; starts.Add(at); Lay(keys, Parse(mv.Body, false), at, Parse(Guard, true)); at += mv.Len;
                if (show) said.Add(new KeyValuePair<float, string>(starts[i], mv.Alt ? "ALT  " + mv.Name.ToUpperInvariant() : mv.Name));
            }
            float back = show ? 0.3f : 0.14f; var rest = Parse(Guard, true); foreach (var g in rest) g.Value[0] = Copy(g.Value[0], back);
            Lay(keys, rest, at, rest); m.Len = at + back + (show ? 0.3f : 0f);
            From = only < 0 ? 0f : starts[only]; To = only < 0 ? m.Len : only + 1 < ids.Length ? starts[only + 1] : only == ids.Length - 1 ? at : m.Len;
            foreach (var k in keys.Values) k.Add(Copy(k[k.Count - 1], m.Len + 9f));
            m.Body = Text(keys); body = new ArenaApp.KtClip(m.Body); ArenaApp.BzBody = body;
            m.Base = t => { float x = 0f; foreach (var s in moved) x += s.z * Mathf.Pow(Mathf.Clamp01((t - s.x) / (s.y - s.x)), s.w); return V(x, 0f); };
            for (int i = 0; i < ids.Length; i++) { int from = drops.Count; Moves[ids[i]].Do(starts[i]); }
            var fell = drops.ToArray();
            m.Fx = (app, glow) => { foreach (var f in fx) f(app, glow); app.BzDrops(fell, glow); if (health.Count > 0 && !glow) app.BzLife(Later(ArenaApp.LkT) + V(0f, 0f, 70f + body.At(12, ArenaApp.LkT, 0f)), Life(ArenaApp.LkT)); };
            m.Floor = app => { foreach (var f in floor) f(app); app.BzStains(fell); };
            m.Hits.Sort((a, b) => a.T.CompareTo(b.T)); m.Done(); return m;
        }
        static float Life(float t) { float h = 0.56f; foreach (var x in health) h += x.y * S(t, x.x, x.x + 0.12f); return Mathf.Clamp01(h); }

        static string Text(Dictionary<char, List<float[]>> keys) { var inv = System.Globalization.CultureInfo.InvariantCulture; return string.Join("|", keys.Select(k => k.Key + " " + string.Join(",", k.Value.Select(v => string.Join(" ", v.Select(x => x.ToString("0.#####", inv)).ToArray())).ToArray())).ToArray()); }
        static Dictionary<char, List<float[]>> Parse(string s, bool still)
        {
            var o = new Dictionary<char, List<float[]>>(); var inv = System.Globalization.CultureInfo.InvariantCulture;
            foreach (var part in s.Split('|')) { var q = part.Trim(); o[q[0]] = q.Substring(1).Split(',').Select(k => ((still ? "0 " : "") + k.Trim()).Split(' ').Select(x => float.Parse(x, inv)).ToArray()).ToList(); }
            return o;
        }
        static float[] Copy(float[] k, float t) { var c = (float[])k.Clone(); c[0] = t; return c; }

        /// One move's keys from `at`: every channel is held where it has got to, cut off there, and taken on from; one the move has nothing for eases to the guard. Turns go the short way round.
        static void Lay(Dictionary<char, List<float[]>> keys, Dictionary<char, List<float[]>> mine, float at, Dictionary<char, List<float[]>> guard)
        {
            foreach (char c in keys.Keys.ToList())
            {
                var list = keys[c]; int wide = list[0].Length - 1; var was = new ArenaApp.KtClip(Text(new Dictionary<char, List<float[]>> { { c, list } })); int ch = "hhhbbglllyprucnwsRRRLLLeBBE".IndexOf(c);
                var now = new float[wide + 1]; now[0] = at; for (int i = 0; i < wide; i++) now[i + 1] = was.At(ch + i, at, 0f);
                list.RemoveAll(k => k[0] >= at - 1e-4f); list.Add(Copy(now, at - 0.0002f));
                var next = mine.TryGetValue(c, out var own) ? own : guard[c].Select(k => Copy(k, 0.14f)).ToList();
                if (c == 'y' || c == 'b' || c == 'B' || c == 'p') now[1] -= 360f * Mathf.Round((now[1] - next[0][1]) / 360f);
                list.Add(Copy(now, at)); foreach (var k in next) if (k[0] > 0.001f) list.Add(Copy(k, at + k[0]));
            }
        }

        // ---- Where things are ----
        static Vector3 Later(float t) => m.Base(t);
        static Vector3 Hand(float t, int s) => ArenaApp.BzHand(body, t, s, m.Base(t)); static Vector3 Way(float t, int s) => ArenaApp.BzWay(body, t, s);
        static Vector3 Foe(int k, float t, float z) { var p = m.Foes[k].At(t); return V(p.x, p.y, p.z + z); }
        static float Dist(int k, float t) { var d = Foe(k, t, 0f) - Later(t); d.z = 0f; return d.magnitude; }
        static List<int> Ordered(float t) => Enumerable.Range(0, m.Foes.Count).OrderBy(k => m.Foes[k].At(t).x).ToList();

        // ---- What a move does ----
        static void Hit(int k, float t, float dir, float size, float stop, float shake, float z = 26f) { var p = m.Foes[k].At(t); landed.Add(new Vector2(k, t)); m.Hits.Add(new LightMock.Hit { T = t, At = V(p.x - 5f, p.y, p.z + z), Size = size, Dir = dir, Stop = stop, Shake = shake }); }
        static void Shake(float t, float shake, float stop = 0f) => m.Hits.Add(new LightMock.Hit { T = t, At = V(-9000f, 0f), Size = 0.01f, Stop = stop, Shake = shake });

        /// An enemy knocked `go`, `up` off its feet, stunned; then it walks back to where it stood (`stays`: this is where it stands now).
        static void Blow(int k, float t, Vector3 go, float up, float dur, float stunned, bool stays = false)
        {
            var f = m.Foes[k];
            if (walks.TryGetValue(k, out int w))  // (still on its way back: it stops where it has got to)
            {
                var b = f.Blows[w]; float u = Mathf.Clamp01((t - b.T) / b.Dur), o = 1f - (1f - u) * (1f - u); Vector3 rest = b.Go * (1f - o); ends[k] -= rest; go += stays ? rest : Vector3.zero;
                b.Go = b.Go * o; b.Dur = Mathf.Max(0.001f, Mathf.Min(b.Dur, t - b.T)); f.Blows[w] = b; walks.Remove(k);
            }
            f.Blows.Add(new LightMock.Blow { T = t, Dur = dur, Go = go, Up = up }); f.Struck.Add(t); ends[k] += go; if (stunned > 0.15f) stun.Add(V(k, t + dur * 0.8f, t + dur + stunned));
            if (stays) { home[k] = ends[k]; return; }
            Vector3 d = home[k] - ends[k]; if (d.magnitude < 1f) return; f.Blows.Add(new LightMock.Blow { T = t + dur + stunned * 0.6f + 0.05f, Dur = 0.3f + d.magnitude / 110f, Go = d }); walks[k] = f.Blows.Count - 1; ends[k] = home[k];
        }
        /// Held off the floor from `a` to `b`, trembling (a run of little blows).
        static void Lift(int k, float a, float b, float up) { var f = m.Foes[k]; f.Blows.Add(new LightMock.Blow { T = a, Dur = 2f * (b - a), Up = up, Go = Vector3.zero }); for (float t = a; t < b - 0.05f; t += 0.05f) f.Blows.Add(new LightMock.Blow { T = t, Dur = 0.05f, Go = V(((int)((t - a) / 0.05f + 0.5f)) % 2 == 0 ? 2.4f : -2.4f, 0f) }); stun.Add(V(k, a, b)); }
        /// Swept along by the wave: as far ahead of `go` as it was caught (`off`, easing to its face), until `b`.
        static void Carry(int k, float a, float b, Func<float, float> go, float off, float face)
        {
            var f = m.Foes[k]; const int N_ = 16; float was = go(a) + off; f.Struck.Add(a); for (int i = 1; i <= N_; i++) { float t0 = Mathf.Lerp(a, b, (i - 1f) / N_), t1 = Mathf.Lerp(a, b, i / (float)N_), x = go(t1) + Mathf.Lerp(off, face + 8f * N(k, 9), S(i / (float)N_, 0f, 1f)); f.Blows.Add(new LightMock.Blow { T = t0, Dur = t1 - t0, Go = V(x - was, 0f), Up = 0f }); was = x; }
            f.Blows.Add(new LightMock.Blow { T = a, Dur = 2f * (b - a), Up = 30f + 10f * R(k, 4) }); stun.Add(V(k, a, b));
        }

        /// The weapon in hand `s` swung round: everyone it crosses within `r` is struck as it gets to them; `push` under 0: hauled in.
        static void Cut(float a, float b, int s, float r, float push, float up, float stunned)
        {
            var left = Enumerable.Range(0, m.Foes.Count).ToList(); int n = 0; Func<float, float> bearing = x => { var w = Way(x, s); return Mathf.Atan2(w.y, w.x) * Mathf.Rad2Deg; }; float last = bearing(a);
            for (float t = a; t <= b; t += 0.002f)
            {
                float now = bearing(t), turn = Mathf.Repeat(now - last + 180f, 360f) - 180f; if (Mathf.Abs(turn) < 0.01f) { last = now; continue; }
                foreach (int k in left.ToList())
                {
                    Vector3 d = m.Foes[k].At(t) - m.Base(t); d.z = 0f; if (d.magnitude > r) continue; float off = Mathf.Repeat(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - last + 180f, 360f) - 180f; if (off * turn < 0f || Mathf.Abs(off) > Mathf.Abs(turn)) continue;
                    left.Remove(k); Vector3 o = d.normalized, side = V(-o.y, o.x) * Mathf.Sign(turn); Hit(k, t, Mathf.Atan2(side.y, side.x), 1.1f, n == 0 ? 0.05f : 0.01f, n == 0 ? 4.5f : 1.5f); n++; Blow(k, t, o * push + side * 15f, up, 0.3f, stunned); Spurt(t, Foe(k, t, 26f), side + V(0f, 0f, 0.5f), 12, 220f);
                }
                last = now;
            }
        }
        /// Everyone within `r` of `o` thrown out from it, as the wave gets to them.
        static void Blast(float t, Vector3 o, float r, float push, float up, float stunned, float stop, float shake, float dur = 0f)
        {
            if (shake > 0f) Shake(t, shake, stop); foreach (int k in Ordered(t)) { Vector3 d = m.Foes[k].At(t) - o; d.z = 0f; if (d.magnitude > r + 8f) continue; float at = t + 0.002f + 0.0007f * d.magnitude; Vector3 w = (d + V(18f, 0f)).normalized; Hit(k, at, Mathf.Atan2(w.y, w.x), 1.1f, 0.004f, 1f); Blow(k, at, w * (push * (1f - 0.3f * d.magnitude / (r + 8f))), up * (1f - 0.35f * d.magnitude / (r + 8f)), dur > 0f ? dur : up > 20f ? 0.5f : 0.3f, stunned); Spurt(at, Foe(k, at, 24f), w + V(0f, 0f, 0.7f), 9, 200f); }
        }
        /// The cyclone: they're dragged round with it, and thrown out as it stops.
        static void Drag(float a, float b, float go, float turns)
        {
            for (int k = 0; k < m.Foes.Count; k++)
            {
                var f = m.Foes[k]; float from = a + 0.02f * k; Vector3 p = f.At(from), c = m.Base(from), d = p - c; d.z = 0f; float r = d.magnitude, g = Mathf.Atan2(d.y, d.x); Vector3 was = p; const int N_ = 30;
                for (int i = 1; i <= N_; i++) { float t0 = Mathf.Lerp(from, b, (i - 1f) / N_), t1 = Mathf.Lerp(from, b, i / (float)N_), u = i / (float)N_, h = g - MathX.Tau * turns * Mathf.Pow(u, 1.4f), rr = Mathf.Lerp(r, 82f + 5f * k, S(u, 0f, 0.5f)); Vector3 q = c + V(Mathf.Cos(h) * rr, Mathf.Sin(h) * rr); f.Blows.Add(new LightMock.Blow { T = t0, Dur = t1 - t0, Go = q - was }); ends[k] += q - was; was = q; }
                f.Blows.Add(new LightMock.Blow { T = from, Dur = (b - from) * 1.6f, Up = 26f + 5f * (k % 3) }); for (int i = 0; i < 4; i++) { float s = from + 0.13f * i; if (s < b - 0.03f) { Hit(k, s, -1.57f, i == 0 ? 0.9f : 0.6f, i == 0 ? 0.006f : 0f, 1.2f); f.Struck.Add(s); Spurt(s, Foe(k, s, 24f), V(0f, 0f, 1f), 5, 150f); } } walks.Remove(k); stun.Add(V(k, from, b));
                Hit(k, go + 0.003f * k, 0f, 1f, 0.003f, 1f); var to = home[k] + V(22f, 0f) - ends[k]; Blow(k, go + 0.003f * k, to, 34f, 0.42f, 0.2f);
            }
        }

        // ---- The blood ----
        static void Fx(float a, float b, Action<ArenaApp, bool, float> draw) => fx.Add((app, glow) => { float t = ArenaApp.LkT; if (t >= a && t < b) draw(app, glow, t); });
        static void Drop(float t, Vector3 p, Vector3 v, float size) => drops.Add(new BzDrop(t, p, v, size));
        /// Out of something struck, the way `dir`; out of a spot, all round and up.
        static void Spurt(float t, Vector3 p, Vector3 dir, int n, float speed) { dir = dir.normalized; int sd = (int)(t * 977f) + (int)(p.x * 3f) + (int)(p.y * 7f); for (int i = 0; i < n; i++) Drop(t, p + V(3f * N(sd + i, 1), 3f * N(sd + i, 2), 3f * N(sd + i, 3)), (dir + V(0.55f * N(sd + i, 4), 0.55f * N(sd + i, 5), 0.45f * N(sd + i, 6))) * (speed * (0.35f + 0.65f * R(sd + i, 7))), 1.1f + 2.3f * R(sd + i, 8) * R(sd + i, 9)); }
        static void Spray(float t, Vector3 p, int n, float wide, float up) { int sd = (int)(t * 733f); for (int i = 0; i < n; i++) { float g = i * 2.4f + N(sd + i, 1), v = wide * (0.25f + 0.75f * R(sd + i, 2)); Drop(t, p + V(8f * N(sd + i, 3), 8f * N(sd + i, 4)), V(Mathf.Cos(g) * v, Mathf.Sin(g) * v, up * (0.3f + 0.7f * R(sd + i, 5))), 1.3f + 3.4f * R(sd + i, 6) * R(sd + i, 7)); } }
        static void Trail(float a, float b, int s, float near, float far, float life) => fx.Add((app, glow) => app.BzSheet(x => Hand(x, s) + Way(x, s) * near, x => Hand(x, s) + Way(x, s) * far, a, b, life, glow));
        static void Fling(float a, float b, int s, float far, int n, float speed) { for (int i = 0; i < n; i++) { float t = Mathf.Lerp(a, b, (i + R(i, 11)) / n); Vector3 p = Hand(t, s) + Way(t, s) * (far * (0.55f + 0.45f * R(i, 12))), v = (Hand(t + 0.006f, s) + Way(t + 0.006f, s) * far - Hand(t - 0.006f, s) - Way(t - 0.006f, s) * far).normalized; Drop(t, p, v * (speed * (0.4f + 0.8f * R(i, 13))) + V(30f * N(i, 14), 30f * N(i, 15), 50f * R(i, 16)), 1.2f + 2.4f * R(i, 17) * R(i, 18)); } }
        static void Melt(float t, Func<float, Vector3> at, int n) { for (int i = 0; i < n; i++) { float x = t + 0.1f * R(i, 21); Vector3 p = at(x) + V(16f * N(i, 22), 16f * N(i, 23), 7f * N(i, 24)); p.z = Mathf.Max(3f, p.z); Drop(x, p, V(26f * N(i, 25), 26f * N(i, 26), -30f - 70f * R(i, 27)), 0.9f + 2f * R(i, 28) * R(i, 29)); } }
        /// Three gashes hung in the air from `p` to `q`, until they burst.
        static void Rake(float t, float pop, Vector3 p, Vector3 q) { for (int i = -1; i <= 1; i++) { int k = i; var o = V(19f * i, 0f, 9f * i); float s = t - 0.02f + 0.012f * (i + 1); fx.Add((app, glow) => app.BzGash(p + o, q + o, 12f - 2f * Mathf.Abs(k), s, pop, glow)); for (int j = 0; j < 8; j++) { var at = Vector3.Lerp(p + o, q + o, (j + 0.5f) / 8f); Drop(s + 0.006f * j, at, (q - p).normalized * 130f * R(j, 31 + i) + V(0f, 0f, 30f), 1.2f + 1.8f * R(j, 35 + i)); Drop(pop, at, V(210f * N(j, 41 + i), 210f * N(j, 45 + i), 170f * R(j, 49 + i)), 0.9f + 2f * R(j, 53 + i) * R(j, 57 + i)); } } }
        static void Flash(float t, Vector3 p, float r) => fx.Add((app, glow) => app.BzFlash(p, r, t, glow));
        static void Crown(float t, Vector3 c, float r, float h) => fx.Add((app, glow) => app.BzCrown(c, r, h, t, glow));
        static void Ripple(float t, Vector3 c, float r) => fx.Add((app, glow) => app.BzRipple(c, r, t, glow));
        static void Geyser(float t, Vector3 p, Vector3 lean, float h, float w) => fx.Add((app, glow) => app.BzGeyser(p, lean, h, w, t, 0.5f, glow));
        static void Orbit(float a, float b, Func<float, Vector3> c, float r) => fx.Add((app, glow) => { if (ArenaApp.LkT >= a && ArenaApp.LkT < b) app.BzDraw(c(ArenaApp.LkT), r, (ArenaApp.LkT - a) / (b - a), glow); });
        static void Pool(float a, float b, Vector3 c, float r) => floor.Add(app => app.BzPool(c, r, a, b));
        static void Stain(float t, Vector3 c, float r) => floor.Add(app => app.BzPool(c, r, t, t + 0.9f));
        static void Fissure(float t, Vector3 a, Vector3 b) => floor.Add(app => app.BzFissure(a, b, t));
        static void Groove(float a, float b, Func<float, Vector3> at, float wide) => floor.Add(app => app.BzGroove(at, a, b, wide));
        /// A vein of it running over the floor.
        static void Creep(float a, float b, Vector3 p, Vector3 q) => floor.Add(app => app.BzCreep(p, q, a, b));
        static void Pay(float t) { health.Add(new Vector2(t, -0.12f)); Spurt(t, Hand(t, 1), V(0f, 0f, 1f), 8, 90f); }
        /// Blood out of each of them flies back to him and heals.
        static void Home(float t, float each) { for (int k = 0; k < m.Foes.Count; k++) { int i = k; float s = t + 0.045f * k, e = s + 0.36f; fx.Add((app, glow) => app.BzHome(Foe(i, s, 24f), x => Later(x) + V(0f, 0f, 30f + body.At(12, x, 0f)), s, e, i, glow)); health.Add(new Vector2(e, each)); } }
    }
}
