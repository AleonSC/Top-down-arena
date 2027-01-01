using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// OFUDACLIP=<id>[,<every>[,<from>,<to>]] (GPU=1 VIEW=3d; ofudamock.sh runs it, 3 players): the Ofuda's rework acted out by the real Ninja, charms, allies and enemies in the real arena
// (OfudaMocks below); `today` and `today-alt` are what was built (the Paper Serpent, the Torii Gate), played by the game on the same stages. A mockup: nothing else is played by the game's rules; Docs/OfudaRework.md says what each is.
// It borrows the Lightbringer mockup's stage (ShotLightMock.cs: LightMock, the hits, the shots). ofudamock.sh compiles copies of a few of the game's files that ask this one first, so the game has nothing of it.
static partial class Shot {
  static bool OfudaClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("OFUDACLIP"); if (env == null) return false;
    var inv = System.Globalization.CultureInfo.InvariantCulture; Func<string, string, string> var_ = (k, no) => Environment.GetEnvironmentVariable(k) ?? no;
    var q = env.Split(','); int every = q.Length > 1 ? int.Parse(q[1]) : 1; NetPeer.PeerTimeout = 1e9;  // (drawing is slower than real time: the quiet allies would be dropped)
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    var g = host.Game; g.Bot = false; g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear();
    g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f; typeof(Game).GetField("rng", inst).SetValue(g, new System.Random(4));
    bool today = q[0].StartsWith("today"), alt = q[0] == "today-alt";
    var m = OfudaMocks.Of(alt ? "gate" : today ? "serpent" : q[0]); V2 home = new V2(600f, 520f); float aim = today && !alt ? 0f : OfudaMocks.Aim;
    me.Kit = Kit.Ninja; me.Role = Role.Healer; foreach (var pl in g.Players.Values) pl.Stats = new Stats(); me.Def = Defs.Get(Role.Healer); me.Weapon = Defs.WeaponOf(WeaponId.Ofuda); me.MaxHp = me.Hp = 500f; me.Pos = me.Disp = home; me.Aim = aim; me.Combo = 0;
    foreach (var sl in me.Slots) sl.Id = AbilityId.None;
    var allies = g.Players.Values.Where(p => p != me).OrderBy(p => p.Id).Take(2).ToList(); 
    for (int i = 0; i < allies.Count; i++) { var a = allies[i]; a.Kit = Kit.Soldier; a.Role = Role.Tank; a.Def = Defs.Get(a.Role); a.Weapon = Defs.Weapon(a.Role, a.Kit, 0); a.MaxHp = a.Hp = 200f; a.Aim = aim; foreach (var sl in a.Slots) sl.Id = AbilityId.None; }
    var foes = new List<Enemy>(); Func<EnemyType, V2, Enemy> put = (type, at) => { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { type, at, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Pos = e.Disp = at; e.Speed = 0f; e.Hp = e.MaxHp = 1e6f; return e; };
    foreach (var f in m.Foes) foes.Add(put(f.Type, home + LightMocks.XY(f.At(0f))));
    var far = put(EnemyType.Brute, new V2(1500f, 80f));
    float zoom = float.Parse(var_("LKZOOM", m.Zoom.ToString(inv)), inv); V2 look = m.Look;
    int len = q.Length > 3 ? int.Parse(q[3]) : today ? alt ? 240 : 200 : Mathf.RoundToInt(m.RealLen * 60f), from = q.Length > 2 ? int.Parse(q[2]) : 0, n = 0;
    var steps = new List<string>(); var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(1275f, 5f, 0f); set("aimLine", false);
    var rattle = typeof(ArenaApp).GetMethod("Rattle", f2); float was = -1f;
    ArenaApp.LkHome = home; ArenaApp.LkNow = today ? null : m; ArenaApp.LkLifts.Clear();
    for (int i = -40; i < len; i++) {
      float real = Mathf.Max(0f, i / 60f), t = today ? real : m.Script(real); ArenaApp.LkT = t; ArenaApp.LkReal = real;
      g.State = MatchState.Fighting; me.Hp = me.MaxHp; me.InvulnT = 9f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); if (!today) { me.FireCd = 1f; g.Bullets.Clear(); g.Effects.Clear(); g.Zones.Clear(); }
      foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
      bool fire = today && (alt ? i >= 100 && i < 225 : i >= 6 && i < 175), press = alt && i >= 6 && i < 9;
      V2 at0 = me.Pos + V2.FromAngle(aim) * 240f, cursor = !today ? at0 : home + (alt ? i < 95 ? V2.FromAngle(aim) * 104f : LightMocks.XY(m.Foes[0].Stand) : i < 70 ? LightMocks.XY(m.Foes[0].Stand) : i < 120 ? LightMocks.XY(m.Allies[0].Stand) : LightMocks.XY(m.Foes[m.Foes.Count - 1].Stand));
      if (alt && i > 45 && i % 9 == 0 && i < 190) typeof(Game).GetMethod("SpawnBullet", inst).Invoke(g, new object[] { Defs.SmallShot, home + V2.FromAngle(aim) * 330f + V2.FromAngle(aim).Orthogonal() * (-50f + i * 37 % 100), V2.FromAngle(aim) * -260f, 0f, 4f, 1f, 0, false, 0f });
      HostInput = () => new PlayerInput { AimAt = cursor, Fire = fire, WeaponAction = press };
      me.Pos = me.Disp = home + (today ? V2.Zero : LightMocks.XY(m.Base(t)));
      for (int k = 0; k < allies.Count; k++) { var a = allies[k]; var w = m.Allies[k]; a.Pos = a.Disp = home + LightMocks.XY(today && !alt ? w.Stand : w.At(t)); if (!today || i <= 0) a.Hp = a.MaxHp * (today ? w.Hp : w.Health(t)); a.DashT = 0f; a.FireCd = 9f; a.InvulnT = 0f; }
      if (!today) {
        foreach (var e in foes) e.Pos = e.Disp = new V2(1500f, 860f);  // (out of its way while the game plays its frame)
        if (i > 0) { foreach (var v in m.Hits) if (m.Real(v.T) > was && m.Real(v.T) <= real && v.Shake > 0f) rattle.Invoke(app, new object[] { v.Shake, 0.22f }); foreach (var v in m.Slams) if (m.Real(v.T) > was && m.Real(v.T) <= real && v.Shake > 0f) rattle.Invoke(app, new object[] { v.Shake, 0.22f }); was = real; }
      } else for (int k = 0; k < foes.Count; k++) { var e = foes[k]; e.FireT = 99f; e.Hp = e.MaxHp; e.Pos += (home + LightMocks.XY(m.Foes[k].Stand) - e.Pos) * 0.08f; }
      Step(host); me.InvulnT = 0f; me.Flash = 0f; me.Aim = aim; far.Pos = far.Disp = new V2(1500f, 80f); far.FireT = 99f;
      for (int k = 0; k < allies.Count; k++) { var a = allies[k]; a.Aim = aim; a.Flash = a.DashT = a.ShieldT = a.ShieldHp = 0f; a.Disp = a.Pos = home + LightMocks.XY(today && !alt ? m.Allies[k].Stand : m.Allies[k].At(t)); }
      if (today) { foreach (var e in foes) e.Disp = e.Pos; me.Disp = me.Pos; }
      else {
        me.Pos = me.Disp = home + LightMocks.XY(m.Base(t)); g.Bullets.Clear(); g.Effects.Clear(); g.Zones.Clear();
        for (int k = 0; k < foes.Count; k++) {
          var e = foes[k]; var f = m.Foes[k]; var at = f.At(t); e.Pos = e.Disp = home + LightMocks.XY(at); e.Hp = e.MaxHp; e.FireT = 99f; e.FrozenT = e.FrostChillT = e.IceT = e.SlowT = 0f; e.StunT = f.Stunned(t) ? 0.2f : 0f; e.Flash = 0f;
          ArenaApp.LkLifts[e.Id] = at.z; e.AirFrom = 0f; e.AirMax = 0.6f; e.AirT = at.z > 3f ? 0.3f : 0f;
          foreach (float b in f.Struck) if (t >= b && real - m.Real(b) < 0.09f) e.Flash = 0.1f;
        }
      }
      ArenaApp.LkBarsOf.Clear(); if (today) ArenaApp.LkBarsOf.Add(new KeyValuePair<V2, float>(new V2(1500f, 80f), 1f));  // (the game draws their health itself; this one only says a clip is on)
      Time.time += 1f / 60f; Time.unscaledTime += 1f / 60f; Time.deltaTime = Time.unscaledDeltaTime = 1f / 60f; Time.frameCount++;
      var lean = (V2)typeof(ArenaApp).GetField("tdLean", f2).GetValue(app); set("camZoom", zoom); set("camFocus", home + look - new V2(lean.X, -lean.Y)); set("trauma", 0f);
      if (i >= from && (i - from) % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(var_("LKLABEL", "0") == "1" ? t.ToString("0.00") : ""); }
      else { Graphics.Card = (a, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames", n); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    /// The moves (LightMock: px from where it stands, x right, y down the screen, z up). Body: NinjaMoves.cs's letters.
    public static class OfudaMocks
    {
        public static float Aim;                                     // the way it faces (rad)
        public static Func<float, int> Hand = t => 3;                // how many charms its right hand fans out
        static Vector3 V(float x, float y, float z = 0f) => new Vector3(x, y, z);
        static float S(float t, float a, float b) { float u = Mathf.Clamp01((t - a) / (b - a)); return u * u * (3f - 2f * u); }
        static LightMock.Hit H(float t, Vector3 at, float size, float dir = 0f, float stop = 0.016f, float shake = 2f) => new LightMock.Hit { T = t, At = at, Size = size, Dir = dir, Stop = stop, Shake = shake };
        static void Stand(LightMock m, params float[] xy) { for (int i = 0; i < xy.Length; i += 2) m.Foes.Add(new LightMock.Foe { Stand = V(xy[i], xy[i + 1]) }); }
        static LightMock.Ally Ally(LightMock m, float x, float y, float hp) { var a = new LightMock.Ally { Stand = V(x, y), Hp = hp }; m.Allies.Add(a); return a; }
        static void Heal(LightMock.Ally a, float t, float amount, bool big = false) => a.Heals.Add(new LightMock.Heal { T = t, Amount = amount, Big = big });
        public static LightMock Of(string id) { var m = Make(id); m.Hits.Sort((a, b) => a.T.CompareTo(b.T)); m.Slams.Sort((a, b) => a.T.CompareTo(b.T)); m.Done(); return m; }

        /// Pieces of body one after another, each from its own time on (what's left of the one before it is cut off).
        static string Seq(params object[] q)
        {
            var keys = new Dictionary<char, List<KeyValuePair<float, string>>>(); var inv = System.Globalization.CultureInfo.InvariantCulture;
            for (int i = 0; i < q.Length; i += 2)
            {
                float t0 = Convert.ToSingle(q[i]); foreach (var l in keys.Values) l.RemoveAll(k => k.Key >= t0 - 0.001f);
                foreach (var part in ((string)q[i + 1]).Split('|'))
                {
                    if (!keys.TryGetValue(part[0], out var l)) keys[part[0]] = l = new List<KeyValuePair<float, string>>();
                    foreach (var key in part.Substring(1).Split(',')) { var k = key.Trim(); int sp = k.IndexOf(' '); l.Add(new KeyValuePair<float, string>(t0 + float.Parse(k.Substring(0, sp), inv), k.Substring(sp + 1))); }
                }
            }
            return string.Join("|", keys.Select(k => k.Key + " " + string.Join(",", k.Value.Select(x => x.Key.ToString("0.###", inv) + " " + x.Value))));
        }

        // pieces of body: a flick off the right hand, off the left (both let go at 0.13), both hands swept together (0.13), two fingers up, and back to the crane
        const string Right = "h 0 10 0 37,.08 8 2 39,.13 28 2 30,.2 27 3 28|b 0 90 70,.08 90 80,.13 0 10|l .08 9 -6 35,.13 -8 -18 24,.2 -9 -18 24|c .08 1,.13 7,.2 7|n .08 -6,.13 26,.2 24|w .08 16,.13 -28,.2 -26|g .02 0|s 0 0|u 0 0,.1 3,.13 0"
            + "|R .08 -4 4 0,.13 -12 6 0|L .08 7 -5 9,.13 14 -6 0";
        const string Left = "l 0 8 -6 36,.07 2 -12 42,.13 28 -3 31,.2 27 -4 29|h .07 12 8 34,.13 -6 18 26,.2 -7 18 25|b .07 20 30,.13 120 0|c .07 3,.13 8,.2 8|n .07 -4,.13 24,.2 22|w .07 -18,.13 28,.2 26|g 0 0|s 0 0|R .13 -12 7 0|L .13 14 -7 0";
        const string Both = "h 0 0 24 38,.08 -6 25 42,.13 25 5 32,.24 24 6 31|b 0 90 30,.13 0 10|l 0 0 -24 38,.08 -6 -25 42,.13 24 -5 32,.24 23 -6 31|g 0 0|s 0 0|y 0 0|c .08 -1,.13 5,.24 5|n .08 -14,.13 24,.24 20|w 0 0|u .04 0,.1 7,.14 0|R .09 -5 3 6,.14 11 4 0|L .09 -6 -3 9,.14 -11 -5 0";
        const string Sign = "g 0 0,.05 1|l 0 12 -6 30,.1 13 -2 39|h .1 -6 19 24|b .1 120 -10|c .1 8|n .1 10|w .1 22|s 0 0|y .1 0|R .1 -13 9 0|L .1 13 -7 0";
        const string Cut = "g 0 1,.3 1,.36 0|l 0 10 -4 48,.04 10 -4 51,.1 22 -10 20,.34 19 -11 19|h .1 -9 20 24|c .04 4,.1 12,.34 11|n .04 -4,.1 32,.34 28|w .04 30,.1 -16,.34 -12|R .1 -15 9 0|L .1 14 -7 0";
        const string Home = "h 0 20 10 28,.22 13 14 31|b .22 -10 20|l .22 -4 -22 38|g 0 0|c .22 0|n .22 4|w .22 10|y .22 0|s .22 0|u .1 0|R .22 0 1.5 0|L .12 9 -5 5,.22 5 -4 10";

        static LightMock Make(string id)
        {
            LightMock m; Aim = 0f; Hand = t => 3;
            switch (id)
            {
                // ---- Fire: Triple Seal. Quick flicks; the charms stay where they land. Three on one enemy join and burst; on an ally they cling and heal ----
                case "cling":
                    {
                        m = new LightMock { Len = 2.75f, Look = new V2(112f, -6f), Zoom = 2.95f };
                        Stand(m, 172f, -4f, 214f, -38f, 216f, 24f, 168f, 50f, 262f, -6f);
                        var a = Ally(m, 92f, -84f, 0.3f); var b = Ally(m, 72f, 82f, 0.45f);
                        m.Body = Seq(0.05f, Right, 0.33f, Left, 0.61f, Right, 0.9f, Sign, 1.1f, Cut, 1.5f, Both, 1.95f, Home); Hand = t => t > 1.63f && t < 1.9f ? 0 : 3;
                        var foe = m.Foes[0]; var on = new[] { 0.36f, 0.64f, 0.92f };
                        foreach (float t in on) { foe.Blows.Add(new LightMock.Blow { T = t, Dur = 0.16f, Go = V(3f, 0f) }); foe.Struck.Add(t); m.Hits.Add(H(t, V(160f, -4f, 28f), 0.6f, 0f, 0.012f, 1.5f)); }
                        m.Slams.Add(new LightMock.Slam { T = 1.2f, At = V(181f, -4f), R = 84f, Shake = 10f, Stop = 0.1f }); m.Throw(1.2f, V(176f, -4f), 84f, 34f, 20f, 0.5f);
                        foreach (var f in m.Foes) { var p = f.At(1.2f); if (V(p.x - 181f, p.y + 4f).magnitude < 90f) m.Hits.Add(H(1.215f, V(p.x, p.y, 28f), 0.95f, 0f, 0.004f, 1f)); }
                        Heal(a, 1.5f, 0.1f); Heal(b, 1.5f, 0.1f); for (int i = 0; i < 3; i++) { Heal(a, 2.0f + 0.24f * i, 0.07f); Heal(b, 2.0f + 0.24f * i, 0.07f); }
                        m.Fx = (app, glow) =>
                        {
                            app.OmTint(ArenaApp.OmRed);
                            Vector3 c = foe.At(ArenaApp.LkT) + V(0f, 0f, 30f);
                            app.OmFly(V(28f, 2f, 32f), V(158f, -4f, 30f), 0.18f, on[0], 0f, 0f, ArenaApp.OmRed, glow); app.OmFly(V(28f, -3f, 32f), V(158f, -4f, 30f), 0.46f, on[1], -10f, 0f, ArenaApp.OmRed, glow); app.OmFly(V(28f, 2f, 32f), V(158f, -4f, 30f), 0.74f, on[2], 10f, 0f, ArenaApp.OmRed, glow);
                            app.OmTriad(c, on, 1.2f, glow);
                            app.OmWisp(V(181f, -4f, 30f), a.Stand, 1.24f, 0.28f, glow); app.OmWisp(V(181f, -4f, 30f), b.Stand, 1.24f, 0.28f, glow);
                            app.OmFly(V(26f, -5f, 32f), a.Stand + V(0f, 0f, 34f), 1.63f, 1.95f, 26f, 0f, ArenaApp.OmGreen, glow); app.OmFly(V(26f, 5f, 32f), b.Stand + V(0f, 0f, 34f), 1.63f, 1.95f, -26f, 0f, ArenaApp.OmGreen, glow);
                            app.OmClung(a.Stand, 1.95f, 2.75f, glow); app.OmClung(b.Stand, 1.95f, 2.75f, glow);
                            app.OmHeals(m, glow);
                        };
                        return m;
                    }

                // ---- Fire: Paper Serpent. Held: the charms pour out of both hands in one long ribbon that winds after the cursor, through enemies and round allies ----
                case "serpent":
                    {
                        m = new LightMock { Len = 2.75f, Look = new V2(112f, -16f), Zoom = 2.95f };
                        Stand(m, 104f, 26f, 142f, -24f, 186f, 30f, 232f, 4f, 206f, -52f);
                        var a = Ally(m, 130f, -92f, 0.3f); var b = Ally(m, 66f, 86f, 0.5f);
                        m.Body = Seq(0f, "h 0 2 20 34,.14 -8 16 40,.24 26 6 30,.5 25 -8 36,.8 24 14 27,1.1 23 -10 38,1.4 20 -18 40,1.7 24 -4 28,2.0 24 14 32,2.3 20 16 26|b 0 60 40,.24 0 10,.5 -30 20,.8 30 0,1.1 -30 20,1.4 -50 20,1.7 0 -10,2 30 10,2.3 50 0"
                            + "|l 0 2 -18 30,.14 -10 -14 34,.24 14 -6 27,.37 4 -12 24,.5 15 -12 32,.65 4 -10 24,.8 14 0 24,.95 4 -12 24,1.1 14 -14 32,1.25 4 -12 24,1.4 12 -20 34,1.55 4 -12 26,1.7 14 -8 25,1.85 4 -12 24,2 14 2 28,2.3 10 4 24"
                            + "|c 0 3,.14 0,.24 8,.8 9,1.1 6,1.4 5,1.7 9,2.3 7|n 0 2,.14 -12,.24 20,1.1 10,1.4 6,1.7 20,2.3 12|w 0 10,.14 34,.24 -16,.5 -28,.8 14,1.1 -26,1.4 -38,1.7 0,2 24,2.3 30|s 0 0,.5 -8,.8 7,1.1 -8,1.4 -10,1.7 0,2 8|g 0 0|u 0 0"
                            + "|R 0 -4 6 0,.14 -8 8 0,.24 -13 9 0,2.3 -13 9 0|L 0 8 -6 4,.24 13 -7 0,2.3 13 -7 0", 2.2f, Home);
                        Hand = t => t > 0.2f && t < 2.2f ? 1 : 3;
                        var way = new ArenaApp.OmPath(V(28f, 0f, 30f), V(66f, 30f, 30f), V(104f, 20f, 26f), V(142f, -24f, 32f), V(186f, 24f, 26f), V(226f, 20f, 30f), V(234f, -20f, 34f), V(204f, -54f, 30f), V(164f, -78f, 30f), V(134f, -66f, 26f), V(104f, -80f, 26f), V(106f, -106f, 28f), V(132f, -116f, 31f), V(156f, -102f, 34f), V(150f, -72f, 37f), V(122f, -66f, 40f), V(104f, -86f, 44f), V(112f, -110f, 48f), V(138f, -114f, 52f), V(154f, -94f, 56f), V(142f, -72f, 60f));
                        Func<float, float> head = t => way.Length * Mathf.Pow(Mathf.Clamp01((t - 0.24f) / 1.85f), 0.9f);
                        for (int k = 0; k < m.Foes.Count; k++)
                        {
                            var f = m.Foes[k]; float s = way.Near(f.Stand), t0 = 0.24f; while (head(t0) < s && t0 < 2f) t0 += 0.01f;
                            for (int i = 0; i < 5; i++) { float t = t0 + 0.13f * i; f.Blows.Add(new LightMock.Blow { T = t, Dur = 0.14f, Go = V((i % 2 == 0 ? 3f : -2f), (i % 2 == 0 ? 2f : -1f)), Up = 2f }); f.Struck.Add(t); m.Hits.Add(H(t, f.Stand + V(-4f, 4f, 28f), i == 0 ? 0.75f : 0.4f, 1.2f * i, i == 0 ? 0.014f : 0f, i == 0 ? 2f : 0f)); }
                        }
                        for (int i = 0; i < 8; i++) Heal(a, 1.3f + 0.15f * i, 0.07f);
                        Hand = t => t > 0.2f && t < 2.2f ? 1 : 3;
                        m.Fx = (app, glow) => { app.OmTint(ArenaApp.OmRed); app.OmSerpent(way, head, 34, 13.5f, 2.12f, a.Stand, glow); app.OmHeals(m, glow); };
                        return m;
                    }

                // ---- Fire: Spirit Rope. Each charm stops in the air where you aim it and is tied to the last; the third closes the rope into a field ----
                case "rope":
                    {
                        m = new LightMock { Len = 3.0f, Look = new V2(112f, -6f), Zoom = 2.95f };
                        Stand(m, 140f, -30f, 150f, 22f, 180f, -8f, 122f, 2f, 262f, 40f);
                        var a = Ally(m, 94f, -30f, 0.3f); var b = Ally(m, 20f, 84f, 0.5f);
                        Vector3[] post = { V(74f, -84f), V(222f, -12f), V(88f, 74f) }; float[] land = { 0.38f, 0.82f, 1.22f }, go = { 0.2f, 0.62f, 1.04f };
                        m.Body = Seq(0f, "y 0 0,.1 -44,.34 -44", 0.07f, Right, 0.42f, "y 0 -44,.12 -4,.34 -4", 0.49f, Left, 0.84f, "y 0 -4,.12 40,.3 40", 0.91f, Right, 1.24f, "g 0 0,.06 2|h 0 20 8 34,.08 11 1 35|l 0 10 -10 34,.08 11 -1 35|b .08 90 80|c .08 8|n .08 14|w .08 0|y .1 0|R .08 -11 9 0|L .08 11 -8 0", 2.5f, Home);
                        Hand = t => t > 1.22f && t < 2.5f ? 0 : 3;
                        b.Moves = t => V(20f + 92f * S(t, 1.5f, 2.3f), 84f - 52f * S(t, 1.5f, 2.3f));
                        m.Slams.Add(new LightMock.Slam { T = 1.34f, At = V(128f, -8f), R = 60f, Shake = 6f, Stop = 0.05f });
                        for (int i = 0; i < 3; i++) { float t = 1.34f + 0.5f * i; for (int k = 0; k < 4; k++) { var f = m.Foes[k]; f.Blows.Add(new LightMock.Blow { T = t, Dur = 0.22f, Go = V(i % 2 == 0 ? 3f : -3f, 0f), Up = 7f }); f.Struck.Add(t); m.Hits.Add(H(t + 0.002f * k, f.Stand + V(0f, 0f, 28f), 0.65f, 0.8f * k, 0.004f, i == 0 ? 0f : 1f)); } Heal(a, t + 0.03f, 0.14f, i == 0); if (i > 0) Heal(b, t + 0.03f, 0.14f); }
                        for (int k = 0; k < 4; k++) { m.Foes[k].StunFrom = 1.36f; m.Foes[k].StunTo = 1.36f; }
                        for (int i = 0; i < 3; i++) { float t = 1.3f + 0.42f * i; Vector3 f = m.Foes[4].Stand + V(-8f, -6f, 26f), to = V(188f, 6f + 6f * i, 26f); m.Shots.Add(new LightMock.Shot_ { From = t, To = t + 0.3f, A = f, B = to }); }
                        m.Floor = app => app.OmField(post, land, 1.34f, 2.7f, 0.5f);
                        m.Fx = (app, glow) =>
                        {
                            app.OmTint(ArenaApp.OmGold);
                            for (int i = 0; i < 3; i++) { Vector3 to = post[i] + V(0f, 0f, 46f), from = to.normalized * 28f; from.z = 32f; app.OmFly(from, to, go[i], land[i], 0f, 10f, ArenaApp.OmGold, glow); app.OmPost(post[i], land[i], 2.7f, glow); }
                            for (int i = 0; i < 3; i++) { float t = i == 2 ? land[2] + 0.06f : land[i + 1]; app.OmRope(post[i], post[(i + 1) % 3], t, 2.7f, glow); }
                            app.OmHeals(m, glow);
                        };
                        return m;
                    }

                // ---- Alt: Torii Gate. A charm slapped on the floor; a red gate stands up ahead: enemy shots burn on it, your side's come out stronger, allies who pass are healed ----
                case "gate":
                    {
                        Aim = -1.05f; m = new LightMock { Len = 3.1f, Look = new V2(50f, -66f), Zoom = 2.75f };
                        V2 d = V2.FromAngle(Aim), side = d.Orthogonal(); Func<float, float, float, Vector3> at = (ahead, right, z) => V(d.X * ahead - side.X * -right, d.Y * ahead - side.Y * -right, z);
                        Vector3 gate = at(104f, 0f, 0f);
                        foreach (var x in new[] { new[] { 232f, -52f }, new[] { 244f, 4f }, new[] { 226f, 56f } }) { var p = at(x[0], x[1], 0f); Stand(m, p.x, p.y); }
                        var a = Ally(m, 0f, 0f, 0.7f); a.Stand = at(28f, 52f, 0f); var b = Ally(m, 0f, 0f, 0.35f); Vector3 b0 = at(-10f, -46f, 0f), b1 = at(74f, -14f, 0f), b2 = at(150f, -16f, 0f); b.Stand = b0;
                        b.Moves = t => t < 1.55f ? Vector3.Lerp(b0, b1, S(t, 0.95f, 1.55f)) : Vector3.Lerp(b1, b2, Mathf.Clamp01((t - 1.55f) / 0.42f));
                        m.Body = Seq(0f, "h 0 4 16 44,.12 0 12 54,.2 -2 10 55,.3 22 4 5,.62 21 5 5|b 0 90 60,.2 120 70,.3 0 -30|l 0 10 -8 34,.2 14 -10 30,.3 6 -18 20|c 0 2,.2 -2,.3 15,.62 14|n 0 0,.2 -16,.3 50,.62 46|w .2 20,.3 -14|u .08 0,.2 9,.3 0|g 0 0|R .2 -4 4 6,.3 -15 9 0|L .2 6 -5 8,.3 12 -8 0",
                            0.66f, "h 0 21 5 5,.18 24 8 44,1.6 24 8 42|b .18 0 60|l .18 -6 -18 30|c .18 4,1.6 5|n .18 -2|w .18 -18|R .18 -11 8 0|L .18 12 -7 0", 2.5f, Home); Hand = t => t > 0.3f && t < 2.55f ? 0 : t < 0.3f ? 1 : 3;
                        m.Slams.Add(new LightMock.Slam { T = 0.5f, At = gate, R = 62f, Shake = 9f, Stop = 0.07f });
                        for (int i = 0; i < 6; i++) { var f = m.Foes[i % 3].Stand; float t = 0.62f + 0.3f * i; var to = at(108f, (i % 3 - 1) * 34f, 30f); m.Shots.Add(new LightMock.Shot_ { From = t, To = t + 0.34f, A = f + V(0f, 0f, 26f) + (to - f).normalized * 10f, B = to }); }
                        var bolts = new List<Vector4>();  // (from across, to across, when, whom)
                        for (int i = 0; i < 6; i++) bolts.Add(new Vector4(52f, 34f, 1.0f + 0.22f * i, 2));
                        for (int i = 0; i < 6; i++) { float t = bolts[i].z + 0.42f; var f = m.Foes[2]; f.Struck.Add(t); f.Blows.Add(new LightMock.Blow { T = t, Dur = 0.15f, Go = new Vector3(d.X, d.Y, 0f) * 5f, Up = 3f }); m.Hits.Add(H(t, f.Stand + V(0f, 0f, 28f), 0.7f, Aim, 0.006f, 1.5f)); }
                        Heal(b, 1.72f, 0.4f, true); Heal(a, 2.1f, 0.0f);
                        m.Floor = app => app.OmGateFloor(gate, Aim, 0.5f, 2.75f);
                        m.Fx = (app, glow) =>
                        {
                            app.OmTint(ArenaApp.OmRed);
                            app.OmSkim(at(24f, 2f, 3f), gate, 0.31f, 0.5f, glow); app.OmGate(gate, Aim, 0.5f, 2.75f, 1.7f, glow);
                            foreach (var s in bolts) app.OmBolt(at(44f, s.x, 26f), at(104f, s.x * 0.86f, 26f), m.Foes[(int)s.w].Stand + V(0f, 0f, 26f), s.z, 0.42f, glow);
                            app.OmHeals(m, glow);
                        };
                        return m;
                    }

                // ---- Alt: Paper Guardian. A flurry of sheets folds itself into a paper giant beside an ally: it takes the shots, then comes apart in a blast ----
                case "doll":
                    {
                        m = new LightMock { Len = 3.1f, Look = new V2(112f, -22f), Zoom = 2.85f };
                        Stand(m, 262f, -66f, 282f, -10f, 262f, 46f, 200f, 52f);
                        var a = Ally(m, 104f, 20f, 0.25f); var b = Ally(m, 40f, 84f, 0.6f); Vector3 spot = V(166f, 4f);
                        m.Body = Seq(0f, "h 0 6 18 26,.12 -4 24 18,.24 20 12 56,.7 18 14 58,.82 16 10 50|b 0 90 0,.24 20 80|l 0 6 -18 26,.12 -4 -24 18,.24 20 -12 56,.7 18 -14 58,.82 16 -10 50|c 0 2,.12 12,.24 -1,.7 0|n 0 6,.12 30,.24 -14,.7 -12|w 0 0|y 0 0|g 0 0|u .16 0,.28 10,.46 7,.66 0|R .12 -9 9 0,.28 -4 6 4,.66 -8 8 0|L .12 10 -8 0,.28 5 -6 12,.66 9 -7 0",
                            0.86f, Sign, 2.06f, "g 0 1,.08 2|h 0 2 22 36,.1 11 1 36|l 0 8 -18 38,.1 11 -1 36|b .1 90 80|c .1 9|n .1 20|w .1 0|R .1 -12 9 0|L .1 13 -8 0", 2.6f, Home); Hand = t => t > 0.14f && t < 2.6f ? 0 : 3;
                        for (int i = 0; i < 7; i++) { var f = m.Foes[i % 3].Stand; float t = 0.95f + 0.15f * i; Vector3 to = V(182f, -8f + 10f * (i % 3), 34f + 9f * (i % 2)); m.Shots.Add(new LightMock.Shot_ { From = t, To = t + 0.24f, A = f + V(-8f, 0f, 24f), B = to }); }
                        var rush = m.Foes[3]; rush.Way = new ArenaApp.KtClip("h 0 232 96 0,1.1 232 96 0,1.5 206 30 0,3.1 206 30 0");
                        m.Knock(rush, 1.62f, V(42f, 30f), 18f, 0.42f, 0.5f); m.Hits.Add(H(1.62f, V(208f, 26f, 28f), 1.1f, 0.6f, 0.05f, 4f));
                        for (int i = 0; i < 3; i++) Heal(a, 1.0f + 0.35f * i, 0.07f);
                        m.Slams.Add(new LightMock.Slam { T = 2.2f, At = spot, R = 92f, Shake = 11f, Stop = 0.1f }); m.Throw(2.2f, spot, 100f, 34f, 20f, 0.45f, 0.3f); Heal(a, 2.28f, 0.34f, true); Heal(b, 2.3f, 0.2f, true);
                        m.Floor = app => app.OmSeal(spot, 46f, 0.3f, 2.2f, ArenaApp.OmGold, 4);
                        m.Fx = (app, glow) => { app.OmTint(ArenaApp.OmGold); app.OmDoll(spot, 0.16f, 0.86f, 1.5f, 2.2f, m.Shots.Select(s => s.To).ToArray(), glow); app.OmScraps(spot + V(0f, 0f, 44f), 2.2f, 96f, 34, glow); app.OmHeals(m, glow); };
                        return m;
                    }

                // ---- Alt: Five-Point Seal. Five charms thrown in one fan land in a ring and draw a star; two fingers come down and it goes off ----
                case "seal":
                    {
                        m = new LightMock { Len = 2.75f, Look = new V2(112f, -6f), Zoom = 2.95f }; Vector3 c = V(166f, 0f); const float R = 92f;
                        Stand(m, 130f, -28f, 172f, -44f, 206f, -10f, 184f, 34f, 140f, 30f, 272f, 54f);
                        var a = Ally(m, 166f, 0f, 0.3f); var b = Ally(m, 48f, 84f, 0.6f);
                        m.Body = Seq(0.03f, "h 0 4 -14 34,.09 2 -18 36,.16 22 20 32,.34 20 22 31|b 0 -90 30,.09 -110 30,.16 40 5|l 0 4 14 32,.09 2 17 33,.16 21 -20 32,.34 19 -22 31|g 0 0|c .09 3,.16 8,.34 7|n .09 10,.16 16|w 0 0|s 0 0|u .08 0,.13 6,.17 0|R .09 -2 6 4,.17 -14 9 0|L .09 6 -6 4,.17 14 -9 0", 0.44f, Sign, 0.86f, Cut, 1.35f, Home);
                        Hand = t => t > 0.18f && t < 1.35f ? 0 : 5;
                        for (int k = 0; k < 5; k++) { var f = m.Foes[k]; f.Struck.Add(0.98f); f.Blows.Add(new LightMock.Blow { T = 0.98f, Dur = 0.5f, Up = 26f }); f.StunFrom = 1.3f; f.StunTo = 2.6f; m.Hits.Add(H(0.982f + 0.002f * k, f.Stand + V(0f, 0f, 28f), 1f, 1.3f * k, 0.002f, 1f)); }
                        m.Slams.Add(new LightMock.Slam { T = 0.98f, At = c, R = R, Shake = 11f, Stop = 0.12f }); Heal(a, 1.04f, 0.5f, true);
                        m.Floor = app => app.OmStar(c, R, 0.46f, 0.98f, 2.3f);
                        m.Fx = (app, glow) =>
                        {
                            app.OmTint(ArenaApp.OmRed);
                            for (int i = 0; i < 5; i++) { float g = -MathX.Pi / 2f + i * MathX.Tau / 5f, sp = (i - 2) * 0.2f; var p = c + V(Mathf.Cos(g) * R, Mathf.Sin(g) * R, 0f); app.OmFly(V(24f, sp * 50f, 32f), p + V(0f, 0f, 14f), 0.19f, 0.42f + 0.02f * i, (p.y >= 0f ? -1f : 1f) * 24f, 16f, ArenaApp.OmRed, glow); app.OmPin(p, 0.42f + 0.02f * i, 0.98f, 2.3f, glow); }
                            app.OmPillar(c, R, 0.98f, glow); app.OmHeals(m, glow);
                        };
                        return m;
                    }
            }
            throw new Exception("no such move: " + id);
        }
    }

    public partial class ArenaApp
    {
        public static Rgba OmRed = new Rgba(1f, 0.36f, 0.28f), OmGreen = new Rgba(0.44f, 0.96f, 0.63f), OmGold = new Rgba(1f, 0.8f, 0.38f);
        static readonly Rgba OmInk = new Rgba(0.12f, 0.08f, 0.1f), OmCream = new Rgba(1f, 0.95f, 0.82f), OmLacquer = new Rgba(0.86f, 0.16f, 0.12f);
        static KtClip omClip; static LightMock omOf;

        // --- What the copied files ask -------------------------------------------------------------------------------------------

        /// NjTick: the move, from its first frame on.
        static KtClip OmBody(Player p, NjBody b)
        {
            if (LkNow == null || p.Weapon.Id != WeaponId.Ofuda) return null;
            if (omOf != LkNow) { omOf = LkNow; omClip = new KtClip(LkNow.Body); }
            return LkReal > 0f && b.Clip != omClip ? omClip : null;
        }
        /// NjActed: the move's own clock (it stands still in a hit-stop).
        static float OmClock(NjBody b, float t) => LkNow != null && b.Clip == omClip && omClip != null ? LkT : t;
        /// WpHeldParts: the charms in its right hand, fanned.
        bool OmHeld(float t)
        {
            if (LkNow == null) return false;
            int n = OfudaMocks.Hand(LkT); if (n == 0) { WpNothing(); return true; }
            for (int i = 0; i < n; i++) { float k = i - (n - 1) * 0.5f; WpPut("Ofuda", 1f, k * 0.6f, 1f + 0.5f * i, k * 0.34f + 0.05f * Mathf.Sin(t * 3f + i), n == 1 ? 1.15f : 0.95f); }
            return true;
        }

        // --- Pieces ----------------------------------------------------------------------------------------------------------------

        /// The colour of the mockup stage's own blows and waves.
        public void OmTint(Rgba c) { LkGold = c; LkWarm = c.Mix(Rgba.White, 0.55f); LkWhite = c.Mix(Rgba.White, 0.9f); }

        /// A charm, its middle at `p` (px from the start): pointing `ang` round and `slope` up, rolled about that.
        void OmPaper(Vector3 p, float ang, float size, float roll = 0f, float slope = 0f, Rgba? light = null, float lit = 0f, float alpha = 1f)
        {
            if (p.z < 1f) p.z = 1f; float c = 1f / Mathf.Sqrt(1f + slope * slope), s = slope * c; Vector3 w = LkAt(p); V2 at = Lk2(w) - V2.FromAngle(ang) * (6.5f * size * c);
            Rgba l = light ?? OmRed; wpTint = Rgba.White; if (lit > 0.01f) wpHot = l.WithAlpha(lit);
            WpLoose("Ofuda", at, ang, w.z - 6.5f * size * s, alpha, size, roll, slope, null, 0f, l);
            wpTint = Rgba.White; wpHot = default(Rgba);
        }
        /// One hanging upright, its face to the camera; `tip` leans it that way (rad).
        void OmHang(Vector3 p, float size, float tip = 0f, float sway = 0f, Rgba? light = null, float lit = 0f, float alpha = 1f) => OmPaper(p, MathX.Pi / 2f + tip, size, sway, -3.2f, light, lit, alpha);

        /// A charm on its way: curving `bend` px aside and `rise` up, with a streak behind it.
        public void OmFly(Vector3 a, Vector3 b, float t0, float t1, float bend, float rise, Rgba col, bool glow)
        {
            float u = (LkT - t0) / (t1 - t0); if (u < 0f || u >= 1f) return; Vector3 d = b - a, across = new Vector3(-d.y, d.x, 0f).normalized;
            Func<float, Vector3> at = v => { v = Mathf.Clamp01(v); Vector3 q = Vector3.Lerp(a, b, v) + across * (-bend * Mathf.Sin(MathX.Pi * v)); q.z += rise * Mathf.Sin(MathX.Pi * v); return q; };
            Vector3 p = at(u), w = at(u + 0.02f) - at(u - 0.02f); float flat = Mathf.Max(0.01f, Mathf.Sqrt(w.x * w.x + w.y * w.y)), ang = Mathf.Atan2(w.y, w.x);
            Vector3 h = LkAt(p); EfBegin(Lk2(h), h.z);
            if (glow) EfPuff(Lk2(h), h.z, 15f, col.WithAlpha(0.5f));
            else { Vector3 was = h; for (int i = 1; i <= 7; i++) { float v = u - 0.055f * i; if (v < 0f) break; Vector3 q = LkAt(at(v)); float k = 1f - i / 8f; EfBar(was, q, 7f * k, 6f * k, col.WithAlpha(0.6f * k), col.WithAlpha(0.45f * k)); was = q; } }
            EfEnd(); if (!glow) OmPaper(p, ang, 1.3f, 0.5f * Mathf.Sin(LkReal * 34f), w.z / flat, col, 0.25f);
        }

        /// A cross of light, `s` px to its arms' ends.
        void OmCross(Vector3 w, float s, Rgba col) { EfBar(w - new Vector3(s, 0f, 0f), w + new Vector3(s, 0f, 0f), s * 0.62f, s * 0.62f, col, col); EfBar(w - new Vector3(0f, 0f, s * 1.15f), w + new Vector3(0f, 0f, s * 1.15f), s * 0.62f, s * 0.62f, col, col); }

        /// Every heal: a green ring off the floor and crosses rising round whoever got it.
        public void OmHeals(LightMock m, bool glow)
        {
            foreach (var a in m.Allies) foreach (var h in a.Heals)
            {
                float age = LkAge(h.T); if (h.Amount <= 0f || age < 0f || age > 0.75f) continue; V2 c = Lk2(LkAt(a.At(LkT))); float u = age / 0.75f, k = h.Big ? 1.5f : 1f; EfBegin(c, 20f);
                if (glow) { EfPuff(c, 26f, 26f * k, OmGreen.WithAlpha(0.4f * (1f - u) * (1f - u))); EfEnd(); continue; }
                EfWave(c, (16f + 18f * KnUp(u)) * k, 9f * (1f - u) * k + 1f, OmGreen.WithAlpha(0.75f * (1f - u)));
                for (int i = 0; i < (h.Big ? 7 : 3); i++) { float g = i * 2.4f + h.T * 31f, r = 15f + 5f * EfNoise(i + (int)(h.T * 91f)), v = Mathf.Clamp01(u * 1.25f - 0.05f * i); if (v <= 0f || v >= 1f) continue; OmCross(new Vector3(c.X + Mathf.Cos(g) * r, c.Y + Mathf.Sin(g) * r, 22f + 46f * KnUp(v)), 3.4f * (1f - v * v) * (h.Big ? 1.2f : 1f), OmGreen.Mix(Rgba.White, 0.25f).WithAlpha(1f - v * v)); }
                EfEnd();
            }
        }

        /// A green light from the burst to an ally.
        public void OmWisp(Vector3 a, Vector3 b, float t, float dur, bool glow)
        {
            float u = (LkT - t) / dur; if (u < 0f || u > 1.25f) return; b.z = 30f; Func<float, Vector3> at = v => { Vector3 q = Vector3.Lerp(a, b, v * v * (3f - 2f * v)); q.z += 40f * Mathf.Sin(MathX.Pi * v); return LkAt(q); };
            Vector3 h = at(Mathf.Min(1f, u)); EfBegin(Lk2(h), h.z); if (glow) { if (u < 1f) EfPuff(Lk2(h), h.z, 15f, OmGreen.WithAlpha(0.7f)); EfEnd(); return; }
            for (int i = 0; i < 10; i++) { float v = u - 0.035f * i, w = v - 0.035f; if (w < 0f || w > 1f) continue; float k = 1f - i / 10f; EfBar(at(Mathf.Min(1f, v)), at(w), 6f * k, 5f * k, OmGreen.WithAlpha(0.9f * k), OmGreen.WithAlpha(0.7f * k)); }
            if (u < 1f) EfBall(Lk2(h), h.z, 4.6f, OmGreen.Mix(Rgba.White, 0.5f), 10); EfEnd();
        }

        /// A bright thread between two places in the air, sagging by `sag`.
        void OmThread(Vector3 a, Vector3 b, float sag, float wide, Rgba col, float al, bool glow, int n = 8)
        {
            Vector3 was = LkAt(a); EfBegin(Lk2(LkAt(Vector3.Lerp(a, b, 0.5f))), a.z);
            for (int i = 1; i <= n; i++) { float v = i / (float)n; Vector3 q = Vector3.Lerp(a, b, v); q.z -= sag * 4f * v * (1f - v); q = LkAt(q); if (glow) EfBar(was, q, wide * 4.5f, wide * 4.5f, col.WithAlpha(0.3f * al), col.WithAlpha(0.3f * al)); else { EfBar(was, q, wide * 1.7f, wide * 1.7f, col.WithAlpha(0.55f * al), col.WithAlpha(0.55f * al)); EfBar(was, q, wide * 0.7f, wide * 0.7f, col.Mix(Rgba.White, 0.75f).WithAlpha(al), col.Mix(Rgba.White, 0.75f).WithAlpha(al)); } was = q; }
            EfEnd();
        }

        static Rgba[] OmStrip = { new Rgba(1f, 0.95f, 0.82f), new Rgba(0.98f, 0.88f, 0.72f) };
        /// Scraps of paper flung out of a burst, turning as they fall.
        public void OmScraps(Vector3 at, float t, float r, int n, bool glow)
        {
            float a = LkAge(t); if (a < 0f || a > 0.9f || glow) return; Vector3 o = LkAt(at); EfBegin(Lk2(o), o.z); int seed = (int)(t * 613f);
            for (int i = 0; i < n; i++)
            {
                float g = i * 2.4f + EfNoise(seed + i), v = a / (0.65f + 0.25f * Mathf.Abs(EfNoise(seed + i * 3))); if (v >= 1f) continue; float rr = r * (0.35f + 0.65f * Mathf.Abs(EfNoise(seed + i * 7))) * KnUp(v), z = o.z * (1f - v * v) + 46f * Mathf.Sin(MathX.Pi * v) * Mathf.Abs(EfNoise(seed + i * 11)) + 2f, sp = a * 14f + i;
                Vector3 p = new Vector3(o.x + Mathf.Cos(g) * rr, o.y + Mathf.Sin(g) * rr, z), d = new Vector3(Mathf.Cos(sp), Mathf.Sin(sp * 0.7f), 0.6f * Mathf.Sin(sp * 1.3f)) * 3.6f; float al = 1f - v * v; Rgba c = OmStrip[i % 2].WithAlpha(al); EfBar(p - d, p + d, 5f * Mathf.Abs(Mathf.Sin(sp * 1.1f)) + 1f, 5f * Mathf.Abs(Mathf.Sin(sp * 1.1f)) + 1f, c, c);
            }
            EfEnd();
        }

        // --- Triple Seal ------------------------------------------------------------------------------------------------------------

        /// The charms on an enemy: each joins the circle as it lands, a thread between them; the third closes the triangle, which pulls in and bursts.
        public void OmTriad(Vector3 c, float[] on, float burst, bool glow)
        {
            OmScraps(c, burst, 92f, 26, glow); int n = on.Count(t => LkT >= t); if (n == 0 || LkT >= burst) return;
            float shut = Mathf.Clamp01((LkT - on[2]) / 0.1f), pull = Mathf.Clamp01((LkT - on[2] - 0.12f) / (burst - on[2] - 0.12f)), r = 25f + 7f * shut - 18f * pull * pull, spin = LkReal * 2.2f + 9f * shut * Mathf.Max(0f, LkT - on[2]); var p = new Vector3[n];
            for (int i = 0; i < n; i++) { float g = spin + i * MathX.Tau / 3f, e = KnUp(Mathf.Clamp01((LkT - on[i]) / 0.1f)); p[i] = c + new Vector3(Mathf.Cos(g) * r, Mathf.Sin(g) * r, 8f) * e; if (!glow) { float f = Mathf.Cos(g); OmPaper(p[i], g + MathX.Pi / 2f, 1.35f, 1.15f, 0f, OmRed, 0.2f + 0.6f * shut); } }
            for (int i = 0; i < n; i++) if (n > 1 && (n == 3 || i == 0)) OmThread(p[i], p[(i + 1) % n], 0f, 2.2f + 2f * shut, n == 3 ? OmGold : OmRed, 0.95f, glow, 3);
            if (glow) { Vector3 w = LkAt(c); EfBegin(Lk2(w), w.z); EfPuff(Lk2(w), w.z, 18f + 10f * n + 14f * pull, OmRed.WithAlpha(0.12f * n + 0.3f * pull)); EfEnd(); }
        }

        /// Charms clung to an ally: circling slowly at the chest, green.
        public void OmClung(Vector3 at, float from, float to, bool glow)
        {
            if (LkT < from) return; float a = LkAge(from), k = Mathf.Clamp01(a / 0.12f); V2 c = Lk2(LkAt(at)); float g = 0.9f + LkReal * 2.4f;
            if (glow) { EfBegin(c, 34f); EfPuff(c, 34f, 24f, OmGreen.WithAlpha(0.28f * k)); EfEnd(); return; }
            OmPaper(at + new Vector3(Mathf.Cos(g) * 19f, Mathf.Sin(g) * 19f, 38f + 2f * Mathf.Sin(LkReal * 5f)), g + MathX.Pi / 2f, 1.25f, 1.15f, 0f, OmGreen, 0.45f * k);
        }

        // --- Paper Serpent ------------------------------------------------------------------------------------------------------------

        /// A smooth way through points, by the px gone along it.
        public sealed class OmPath
        {
            readonly List<Vector3> p = new List<Vector3>(); readonly List<float> s = new List<float>(); public float Length => s[s.Count - 1];
            public OmPath(params Vector3[] k)
            {
                for (int i = 0; i + 1 < k.Length; i++) for (int j = 0; j < 12; j++) { float u = j / 12f; Vector3 a = k[Math.Max(0, i - 1)], b = k[i], c = k[i + 1], d = k[Math.Min(k.Length - 1, i + 2)]; Add((b * 2f + (c - a) * u + (a * 2f - b * 5f + c * 4f - d) * (u * u) + (b * 3f - a - c * 3f + d) * (u * u * u)) * 0.5f); }
                Add(k[k.Length - 1]);
            }
            void Add(Vector3 v) { s.Add(p.Count == 0 ? 0f : s[s.Count - 1] + (v - p[p.Count - 1]).magnitude); p.Add(v); }
            public Vector3 At(float d) { if (d <= 0f) return p[0]; for (int i = 1; i < p.Count; i++) if (d <= s[i]) return Vector3.Lerp(p[i - 1], p[i], (d - s[i - 1]) / Mathf.Max(0.001f, s[i] - s[i - 1])); return p[p.Count - 1]; }
            public float Near(Vector3 v) { int b = 0; float best = 1e9f; for (int i = 0; i < p.Count; i++) { Vector3 d = p[i] - v; d.z = 0f; if (d.magnitude < best - 0.5f) { best = d.magnitude; b = i; } } return s[b]; }
        }

        /// The ribbon: `n` charms nose to tail after its head, a red cord through them; from `end` they let go of each other and flutter down.
        public void OmSerpent(OmPath way, Func<float, float> head, int n, float gap, float end, Vector3 ally, bool glow)
        {
            float h = head(LkT); if (h <= 0f) return; float off = Mathf.Max(0f, LkT - end), cut = Mathf.Clamp01(off / 0.45f); if (cut >= 1f) return;
            Func<float, Vector3> at = d => { Vector3 q = way.At(d); float wave = Mathf.Sin(d * 0.05f - LkReal * 11f) * 4f * Mathf.Clamp01(d / 40f); q.z += wave; return q; };
            Vector3 was = LkAt(at(h)); int shown = 0;
            for (int i = 0; i < n; i++)
            {
                float d = h - i * gap; if (d < 0f) break; shown++; Vector3 p = at(d), w = at(d + 2f) - at(d - 2f); float flat = Mathf.Max(0.01f, Mathf.Sqrt(w.x * w.x + w.y * w.y)), ang = Mathf.Atan2(w.y, w.x), fall = cut * (0.6f + 0.4f * Mathf.Abs(EfNoise(i)));
                Vector3 to = p - ally; to.z = 0f; bool heals = to.magnitude < 40f; Rgba col = heals ? OmGreen : OmRed; p.z = Mathf.Max(2f, p.z * (1f - fall)); p.x += 14f * cut * EfNoise(i * 3); p.y += 14f * cut * EfNoise(i * 5);
                float size = i == 0 ? 2.1f : Mathf.Lerp(1.5f, 0.95f, i / (float)n); Vector3 o = LkAt(p);
                if (glow) { if (i % 2 == 0) { EfBegin(Lk2(o), o.z); EfPuff(Lk2(o), o.z, i == 0 ? 26f : 15f, col.WithAlpha((i == 0 ? 0.55f : 0.26f) * (1f - cut))); EfEnd(); } }
                else
                {
                    if (i > 0 && cut < 0.3f) { EfBegin(Lk2(o), o.z); EfBar(was, o, 3f, 3f, col.WithAlpha(0.9f), col.WithAlpha(0.9f)); EfEnd(); }
                    OmPaper(p, ang, size, 0.55f * Mathf.Sin(d * 0.045f - LkReal * 9f) + 0.35f + cut * 4f * EfNoise(i), w.z / flat, col, i == 0 ? 0.35f : 0.12f, 1f - cut);
                    if (i == 0 && cut < 0.2f)  // its horns and whiskers: strips of paper
                    {
                        Vector3 f = w / Mathf.Max(0.01f, w.magnitude), side = new Vector3(-f.y, f.x, 0f); EfBegin(Lk2(o), o.z + 4f);
                        for (int s = -1; s <= 1; s += 2) { Vector3 q = p + f * 9f + side * (5f * s), e = q + side * (13f * s) - f * (16f + 4f * Mathf.Sin(LkReal * 20f + s)) + new Vector3(0f, 0f, 9f), k = p + f * 2f + side * (4f * s), x = k - f * 15f + side * (6f * s) + new Vector3(0f, 0f, 15f); EfBar(LkAt(q), LkAt(e), 2.6f, 0.5f, OmRed, OmRed.WithAlpha(0.6f)); EfBar(LkAt(k), LkAt(x), 4f, 0.8f, OmGold, OmGold); }
                        EfEnd();
                    }
                }
                was = o;
            }
            Vector3 foot = at(Mathf.Max(0f, h - (shown - 1) * gap)); if (!glow && h - (shown - 1) * gap < gap && cut <= 0f) OmThread(new Vector3(26f, 2f, 30f), foot, 0f, 1.6f, OmRed, 0.8f, false, 2);
        }

        // --- Spirit Rope ------------------------------------------------------------------------------------------------------------

        static float OmFade(float from, float to) => LkT < from ? 0f : Mathf.Clamp01(LkAge(from) / 0.08f) * (1f - Mathf.Clamp01((LkT - to) / 0.25f));

        /// A charm standing in the air where it stopped, its light down to the floor.
        public void OmPost(Vector3 at, float from, float to, bool glow)
        {
            float k = OmFade(from, to); if (k <= 0.01f) return; float a = LkAge(from), pop = 1f + 0.5f * Mathf.Exp(-a * 9f) * Mathf.Cos(a * 30f); V2 c = Lk2(LkAt(at));
            if (glow) { EfBegin(c, 46f); EfPuff(c, 48f, 24f, OmGold.WithAlpha(0.45f * k)); EfEnd(); return; }
            EfBegin(c, 20f); EfBar(new Vector3(c.X, c.Y, 1f), new Vector3(c.X, c.Y, 38f), 3.5f, 2f, OmGold.WithAlpha(0.75f * k), OmGold.WithAlpha(0.3f * k)); if (a < 0.35f) EfWave(c, 30f * KnUp(a / 0.35f), 8f * (1f - a / 0.35f), OmGold.WithAlpha(0.8f)); EfWave(c, 10f, 4f, OmGold.WithAlpha(0.55f * k)); EfEnd();
            OmHang(at + new Vector3(0f, 0f, 50f + 1.5f * Mathf.Sin(LkReal * 3f + at.x)), 1.9f * pop, 0.12f * Mathf.Sin(LkReal * 2f + at.y), 0f, OmGold, 0.3f, k);
        }

        /// The sacred rope between two posts: a thick twist of straw and red, paper strips hung from it.
        public void OmRope(Vector3 a, Vector3 b, float from, float to, bool glow)
        {
            float k = OmFade(from, to); if (k <= 0.01f) return; float reach = KnUp(Mathf.Clamp01(LkAge(from) / 0.12f)), pulse = 0f; for (int i = 0; i < 3; i++) { float q = LkAge(1.34f + 0.5f * i); if (q >= 0f) pulse = Mathf.Max(pulse, Mathf.Exp(-q * 7f)); }
            Vector3 p = a + new Vector3(0f, 0f, 42f), e = b + new Vector3(0f, 0f, 42f); const int N = 22; Func<float, Vector3> at = v => { Vector3 q = Vector3.Lerp(p, e, v); q.z -= 12f * 4f * v * (1f - v) + (1f - reach) * 10f * Mathf.Sin(v * 9f); return q; };
            Vector3 mid = LkAt(at(0.5f)); EfBegin(Lk2(mid), 36f); Vector3 was = LkAt(at(0f));
            for (int i = 1; i <= N; i++) { float v = reach * i / N; Vector3 q = LkAt(at(v)); if (glow) EfBar(was, q, 13f + 8f * pulse, 13f + 8f * pulse, OmGold.WithAlpha((0.16f + 0.2f * pulse) * k), OmGold.WithAlpha((0.16f + 0.2f * pulse) * k)); else { Rgba c = (i % 2 == 0 ? new Rgba(0.93f, 0.8f, 0.5f) : OmLacquer).Mix(Rgba.White, 0.3f * pulse).WithAlpha(k); EfBar(was, q, 6.6f, 6.6f, c, c); } was = q; }
            EfEnd(); if (glow || reach < 1f) return;
            int m = Mathf.Max(2, Mathf.RoundToInt((b - a).magnitude / 34f)); for (int i = 1; i < m; i++) { float v = i / (float)m; OmHang(at(v) + new Vector3(0f, 1f, -11f), 1.05f, 0.22f * Mathf.Sin(LkReal * 4f + i * 1.7f), 0f, OmGold, 0.1f + 0.5f * pulse, k); }
        }

        /// Inside the closed rope: a triangle of light on the floor that beats.
        public void OmField(Vector3[] p, float[] land, float from, float to, float beat)
        {
            float k = OmFade(from, to); if (k <= 0.01f) return; var c = new V2[3]; V2 mid = V2.Zero; for (int i = 0; i < 3; i++) { c[i] = Lk2(LkAt(p[i])); mid += c[i] * (1f / 3f); }
            float a = LkAge(from), b = Mathf.Exp(-Mathf.Repeat(a, beat + 0.03f) * 5f); Rgba f = OmGold.Mix(OmGreen, 0.35f).WithAlpha((0.13f + 0.22f * b) * k); SetColor(f); Quad(c[0], c[1], c[2], c[0]);
            for (int j = 0; j < 3; j++) { float s = j == 0 ? 1f : Mathf.Repeat(a / (beat + 0.03f) + j * 0.5f, 1f); for (int i = 0; i < 3; i++) Line(mid + (c[i] - mid) * s, mid + (c[(i + 1) % 3] - mid) * s, j == 0 ? 3f : 2f, OmGold.WithAlpha((j == 0 ? 0.8f : 0.6f * s * (1f - s) * 4f * 0.7f) * k)); }
            OmSealAt(mid, 26f, LkReal * 0.5f, 0.5f * k, OmGold, 4);
        }

        // --- Marks on the floor --------------------------------------------------------------------------------------------------------

        void OmSealAt(V2 c, float r, float turn, float a, Rgba col, int n)
        {
            Arc(c, r, 2.4f, col.WithAlpha(a), 40); Arc(c, r * 0.8f, 1.3f, col.WithAlpha(a * 0.8f), 36);
            for (int i = 0; i < n * 3; i++) { float g = turn + i * MathX.Tau / (n * 3); V2 u = V2.FromAngle(g), v = u.Orthogonal(); V2 q = c + u * (r * 0.9f); float w = r * 0.045f; if (i % 3 == 0) { Line(q - v * w * 2f, q + v * w * 2f, 1.6f, col.WithAlpha(a)); Line(q - u * w * 1.4f, q + u * w * 1.4f, 1.6f, col.WithAlpha(a)); } else Line(q - v * w, q + v * w, 1.6f, col.WithAlpha(a)); }
            for (int i = 0; i < n; i++) Line(c + V2.FromAngle(-turn + i * MathX.Tau / n) * r * 0.78f, c + V2.FromAngle(-turn + (i + 1) * MathX.Tau / n) * r * 0.78f, 1.7f, col.WithAlpha(a));
        }
        public void OmSeal(Vector3 at, float r, float from, float to, Rgba col, int n) { float k = OmFade(from, to); if (k > 0.01f) OmSealAt(Lk2(LkAt(at)), r * (0.6f + 0.4f * KnUp(Mathf.Clamp01(LkAge(from) / 0.3f))), LkReal * 0.7f, 0.75f * k, col, n); }

        // --- Torii Gate ------------------------------------------------------------------------------------------------------------------

        /// The charm sliding over the floor to where the gate will stand.
        public void OmSkim(Vector3 a, Vector3 b, float t0, float t1, bool glow)
        {
            float u = (LkT - t0) / (t1 - t0); if (u < 0f || u >= 1f) return; Vector3 p = Vector3.Lerp(a, b, u), o = LkAt(p), w = LkAt(a); EfBegin(Lk2(o), 4f); if (glow) EfPuff(Lk2(o), 5f, 18f, OmRed.WithAlpha(0.6f)); else EfBar(new Vector3(w.x, w.y, 2f), new Vector3(o.x, o.y, 2f), 1f, 8f, OmRed.WithAlpha(0f), OmRed.WithAlpha(0.85f)); EfEnd();
            if (!glow) OmPaper(new Vector3(p.x, p.y, 4f), Mathf.Atan2(b.y - a.y, b.x - a.x), 1.6f, 0f, 0f, OmRed, 0.5f);
        }

        const float OmGateW = 60f, OmGateH = 104f;
        public void OmGateFloor(Vector3 at, float aim, float from, float to)
        {
            float k = OmFade(from, to); if (k <= 0.01f) return; V2 c = Lk2(LkAt(at)), d = V2.FromAngle(aim), s = d.Orthogonal(); OmSealAt(c, 40f, LkReal * 0.4f, 0.55f * k, OmRed, 4);
            for (int i = 0; i < 4; i++) { float u = Mathf.Repeat(LkReal * 0.9f + i * 0.25f, 1f); V2 q = c + d * (12f + 74f * u); float al = Mathf.Sin(MathX.Pi * u) * 0.5f * k; for (int m = -1; m <= 1; m += 2) Line(q, q + s * (26f * m) - d * 14f, 3f, OmGold.WithAlpha(al)); }  // (this way out)
        }

        /// The gate: two lacquered posts, the beam through them and the roof beam with its ends turned up; a rope and charms under it, a veil of light in it.
        public void OmGate(Vector3 at, float aim, float from, float to, float passed, bool glow)
        {
            float k = OmFade(from, to); if (k <= 0.01f) return; float a = LkAge(from), up = 1f - Mathf.Exp(-a * 11f) * Mathf.Cos(a * 17f), dz = -OmGateH * (1f - up) - OmGateH * 1.05f * Mathf.Clamp01((LkT - to) / 0.25f), q = LkAge(passed), flash = q < 0f ? 0f : Mathf.Exp(-q * 5f);
            V2 d = V2.FromAngle(aim), s = d.Orthogonal(); Func<float, float, float, Vector3> P = (x, y, z) => LkAt(new Vector3(at.x + s.X * x + d.X * y, at.y + s.Y * x + d.Y * y, 0f)) + new Vector3(0f, 0f, Mathf.Max(0.5f, z + dz) - 0.5f);
            Action<Vector3, Vector3, float, float, Rgba> beam = (u, v, wa, wb, c) => { if ((v - u).magnitude < 0.5f || dz < 0f && u.z < 0.6f && v.z < 0.6f) return; int n = Mathf.Max(1, (int)((v - u).magnitude / 16f)); for (int i = 0; i < n; i++) { Vector3 x = Vector3.Lerp(u, v, i / (float)n), y = Vector3.Lerp(u, v, (i + 1f) / n); float w0 = Mathf.Lerp(wa, wb, i / (float)n), w1 = Mathf.Lerp(wa, wb, (i + 1f) / n); EfBar(x, y, w0 + 2.4f, w1 + 2.4f, OmInk.WithAlpha(k), OmInk.WithAlpha(k)); } for (int i = 0; i < n; i++) EfBar(Vector3.Lerp(u, v, i / (float)n), Vector3.Lerp(u, v, (i + 1f) / n), wa, wb, c.WithAlpha(k), c.WithAlpha(k)); };
            V2 mid = Lk2(LkAt(at)); EfBegin(mid, 40f);
            float top = Mathf.Max(1f, OmGateH * 0.72f + dz);
            if (glow)
            {
                EfPuff(mid, 44f, 62f, OmRed.WithAlpha(0.16f * k + 0.35f * flash)); EfBar(P(-OmGateW, 0f, 6f), P(-OmGateW, 0f, OmGateH * 0.9f), 24f, 24f, OmRed.WithAlpha(0.14f), OmRed.WithAlpha(0.14f)); EfBar(P(OmGateW, 0f, 6f), P(OmGateW, 0f, OmGateH * 0.9f), 24f, 24f, OmRed.WithAlpha(0.14f), OmRed.WithAlpha(0.14f)); EfEnd(); return;
            }
            for (int i = 0; i < 12; i++) { float x0 = -OmGateW + i * OmGateW / 6f, x1 = x0 + OmGateW / 6f, al = (0.15f + 0.07f * Mathf.Sin(LkReal * 6f + i * 1.3f) + 0.35f * flash) * k; Rgba c = OmGold.Mix(OmRed, 0.35f); GmQuad(P(x0, 0f, 1f), P(x1, 0f, 1f), P(x1, 0f, OmGateH * 0.72f), P(x0, 0f, OmGateH * 0.72f), c.WithAlpha(al * 1.5f), c.WithAlpha(al * 1.5f), c.WithAlpha(al * 0.5f), c.WithAlpha(al * 0.5f)); }
            Rgba red = OmLacquer.Mix(Rgba.White, 0.5f * flash + 0.6f * Mathf.Exp(-a * 8f));
            for (int m = -1; m <= 1; m += 2) { beam(P(m * (OmGateW + 3f), 0f, 0f), P(m * OmGateW * 0.97f, 0f, OmGateH * 0.93f), 12f, 10f, red); beam(P(m * (OmGateW + 3f), 0f, 0f), P(m * (OmGateW + 3f), 0f, 11f), 15f, 14f, new Rgba(0.2f, 0.17f, 0.2f)); }
            beam(P(-OmGateW - 13f, 0f, OmGateH * 0.72f), P(OmGateW + 13f, 0f, OmGateH * 0.72f), 9f, 9f, red); beam(P(0f, 0f, OmGateH * 0.74f), P(0f, 0f, OmGateH * 0.92f), 10f, 10f, OmGold);
            const int N = 10; for (int pass = 0; pass < 2; pass++) for (int i = 0; i < N; i++) { float x0 = -1f + 2f * i / N, x1 = -1f + 2f * (i + 1) / N, z = OmGateH * (pass == 0 ? 0.95f : 1.03f); Func<float, float> lift = x => z + 9f * x * x; beam(P(x0 * (OmGateW + 27f), 0f, lift(x0)), P(x1 * (OmGateW + 27f), 0f, lift(x1)), pass == 0 ? 11f : 7f, pass == 0 ? 11f : 7f, pass == 0 ? red : new Rgba(0.24f, 0.2f, 0.24f)); }
            EfEnd();
            for (int i = 0; i < 5; i++) { float x = (i - 2) * 22f, z = OmGateH * 0.72f - 15f - (i % 2 == 0 ? 3f : 0f) + dz; if (z > 8f) OmHang(new Vector3(at.x + s.X * x, at.y + s.Y * x + 3f, z), 1.35f, 0.16f * Mathf.Sin(LkReal * 4f + i) + 0.5f * flash * Mathf.Sin(LkReal * 30f + i), 0f, OmRed, 0.15f + 0.5f * flash, k); }
        }

        /// An ally's shot: through the gate it turns gold and grows.
        public void OmBolt(Vector3 a, Vector3 gate, Vector3 b, float t, float dur, bool glow)
        {
            float u = (LkT - t) / dur; if (u < 0f || u >= 1f) return; float la = (gate - a).magnitude, lb = (b - gate).magnitude, g = la / (la + lb); Func<float, Vector3> at = v => v < g ? Vector3.Lerp(a, gate, v / g) : Vector3.Lerp(gate, b, (v - g) / (1f - g)); bool thru = u > g; Rgba c = thru ? OmGold : new Rgba(0.45f, 0.8f, 1f); float k = thru ? 2.5f : 1.3f;
            Vector3 p = LkAt(at(u)), w = LkAt(at(Mathf.Max(0f, u - (thru ? 0.26f : 0.14f)))); EfBegin(Lk2(p), p.z); if (glow) EfPuff(Lk2(p), p.z, 12f * k, c.WithAlpha(0.6f)); else { EfBar(p, w, 5f * k, 0.5f, c, c.WithAlpha(0f)); EfBall(Lk2(p), p.z, 3.6f * k, c.Mix(Rgba.White, 0.5f), 10); } EfEnd();
        }

        // --- Paper Guardian ------------------------------------------------------------------------------------------------------------

        // each sheet: where it goes on the giant (x right, z up), how big, turned (0 upright), and which arm it's on
        static readonly float[][] OmBodyOf = {
            new[] { -20f, 13f, 1.55f, 0.22f, 0f }, new[] { -7f, 12f, 1.55f, 0.07f, 0f }, new[] { 7f, 12f, 1.55f, -0.07f, 0f }, new[] { 20f, 13f, 1.55f, -0.22f, 0f },
            new[] { -15f, 30f, 1.55f, 0.12f, 0f }, new[] { 0f, 29f, 1.6f, 0f, 0f }, new[] { 15f, 30f, 1.55f, -0.12f, 0f }, new[] { -11f, 46f, 1.55f, 0.06f, 0f }, new[] { 11f, 46f, 1.55f, -0.06f, 0f }, new[] { 0f, 48f, 1.7f, 0f, 0f }, new[] { -11f, 60f, 1.4f, 0.3f, 0f }, new[] { 11f, 60f, 1.4f, -0.3f, 0f },
            new[] { -24f, 62f, 1.5f, 1.57f, -1f }, new[] { -40f, 61f, 1.5f, 1.57f, -1f }, new[] { -36f, 49f, 1.4f, 0.1f, -1f }, new[] { -47f, 48f, 1.4f, 0.1f, -1f }, new[] { -56f, 61f, 1.3f, 1.57f, -1f },
            new[] { 24f, 62f, 1.5f, 1.57f, 1f }, new[] { 40f, 61f, 1.5f, 1.57f, 1f }, new[] { 36f, 49f, 1.4f, -0.1f, 1f }, new[] { 47f, 48f, 1.4f, -0.1f, 1f }, new[] { 56f, 61f, 1.3f, 1.57f, 1f }, new[] { 0f, 84f, 2.35f, 0f, 0f } };

        /// The giant: its sheets stream from the Ninja's sleeves, each to its own place; it flinches at each shot it takes, swats once, and is gone at `end`.
        public void OmDoll(Vector3 at, float from, float made, float swat, float end, float[] took, bool glow)
        {
            if (LkT < from || LkT >= end) return; float pull = Mathf.Clamp01((LkT - end + 0.16f) / 0.16f), hurt = 0f; foreach (float h in took) { float q = LkAge(h); if (q >= 0f) hurt = Mathf.Max(hurt, Mathf.Exp(-q * 12f)); }
            float whole = Mathf.Clamp01((LkT - made + 0.1f) / 0.1f), bob = 2.5f * Mathf.Sin(LkReal * 3f) * whole, sw = Mathf.Clamp01((LkT - swat) / 0.13f) * (1f - Mathf.Clamp01((LkT - swat - 0.2f) / 0.25f)), wind = Mathf.Clamp01((LkT - swat + 0.25f) / 0.2f) * (1f - Mathf.Clamp01((LkT - swat) / 0.08f)); const float big = 1.3f;
            if (glow) { V2 o = Lk2(LkAt(at)); EfBegin(o, 44f); EfPuff(o, 46f, 46f + 20f * pull, OmGold.WithAlpha((0.2f + 0.25f * hurt + 0.5f * pull) * whole)); EfEnd(); }
            for (int i = 0; i < OmBodyOf.Length; i++)
            {
                var b = OmBodyOf[i]; float t0 = from + (made - 0.34f - from) * i / OmBodyOf.Length, u = (LkT - t0) / 0.34f; if (u <= 0f) continue; u = Mathf.Min(1f, u); float e = u * u * (3f - 2f * u), x = b[0], z = b[1], tip = b[3];
                if (b[4] != 0f) { float lift = (b[4] > 0f ? -0.9f * sw + 0.9f * wind : 0f) + 0.16f * Mathf.Sin(LkReal * 2.6f + b[4]) + 0.25f, px = 14f * b[4], pz = 61f, c = Mathf.Cos(lift), s = Mathf.Sin(lift), dx = Mathf.Abs(x - px), dz = z - pz; x = px + b[4] * (dx * c - dz * s); z = pz + dx * s + dz * c; tip += -lift * b[4]; }
                Vector3 to = at + new Vector3(x * big * (1f - 0.55f * pull) - 7f * hurt, 0.25f * i * 0.3f + (b[4] > 0f ? 16f * sw * Mathf.Abs(x) / 56f : 0f), (z * big + bob) * (1f - 0.3f * pull) + 10f * pull), a = new Vector3(20f, i % 2 == 0 ? 12f : -12f, 54f), p = Vector3.Lerp(a, to, e); p.z += 46f * Mathf.Sin(MathX.Pi * e) * (0.5f + 0.5f * Mathf.Abs(EfNoise(i))); p.y += 26f * Mathf.Sin(MathX.Pi * e) * EfNoise(i * 3 + 1);
                if (glow) { if (u < 1f) { Vector3 o = LkAt(p); EfBegin(Lk2(o), o.z); EfPuff(Lk2(o), o.z, 12f, OmGold.WithAlpha(0.35f)); EfEnd(); } continue; }
                OmSheet(p, b[2] * big, tip + (1f - e) * (6f + 5f * EfNoise(i)), (1f - e) * 5f * EfNoise(i * 7), 0.05f + 0.5f * hurt + 0.9f * pull);
            }
        }
        /// A sheet facing the camera, `tip` rad from upright.
        void OmSheet(Vector3 p, float size, float tip, float flutter, float lit)
        {
            float side = Mathf.Sin(tip), up = Mathf.Cos(tip); if (up < 0f) { side = -side; up = -up; } float flat = Mathf.Max(0.25f, Mathf.Sqrt(side * side + 0.06f)), ang = Mathf.Atan2(-0.25f, side);
            OmPaper(p, ang, size, flutter + (Mathf.Abs(side) > 0.7f ? 1.2f * Mathf.Sign(side) : 0f), up / flat, OmGold, lit);
        }

        // --- Five-Point Seal ------------------------------------------------------------------------------------------------------------

        /// A charm on the floor at a point of the star; when it goes off it stands up in its own flame.
        public void OmPin(Vector3 p, float from, float burst, float to, bool glow)
        {
            float k = OmFade(from, burst + 0.5f); if (k <= 0.01f) return; float b = LkAge(burst), up = b < 0f ? 0f : Mathf.Sin(MathX.Pi * Mathf.Clamp01(b / 0.5f)); V2 c = Lk2(LkAt(p));
            if (glow) { EfBegin(c, 14f); EfPuff(c, 12f + 30f * up, 20f + 16f * up, OmRed.WithAlpha(0.45f * k)); EfEnd(); return; }
            OmHang(p + new Vector3(0f, 0f, 12f + 30f * up + 1.5f * Mathf.Sin(LkReal * 6f + p.x)), 1.7f, 0.1f * Mathf.Sin(LkReal * 5f + p.y), 0f, OmRed, 0.25f + 0.7f * up, k);
        }

        /// The star on the floor: its lines run from point to point, then the whole of it burns.
        public void OmStar(Vector3 at, float r, float from, float burst, float to)
        {
            float k = OmFade(from, to - 0.25f); if (k <= 0.01f) return; V2 c = Lk2(LkAt(at)); float draw = Mathf.Clamp01((LkT - from - 0.06f) / 0.34f) * 5f, b = LkAge(burst), hot = b < 0f ? 0f : Mathf.Exp(-b * 2.2f), w = 2.6f + 4f * hot; Rgba col = OmRed.Mix(OmGold, 0.25f + 0.6f * hot);
            SetColor(OmRed.WithAlpha((0.06f + 0.26f * hot) * k)); for (int i = 0; i < 40; i++) { V2 u = c + V2.FromAngle(i * MathX.Tau / 40f) * r, v = c + V2.FromAngle((i + 1) * MathX.Tau / 40f) * r; Tri(c, u, v); }
            Func<int, V2> pt = i => c + V2.FromAngle(-MathX.Pi / 2f + i * MathX.Tau / 5f) * r; for (int i = 0; i < 5; i++) { float u = Mathf.Clamp01(draw - i); if (u <= 0f) break; V2 x = pt(i * 2 % 5), y = pt((i * 2 + 2) % 5); Line(x, x + (y - x) * u, w * 2.4f, col.WithAlpha(0.25f * k)); Line(x, x + (y - x) * u, w, col.Mix(Rgba.White, 0.3f).WithAlpha(k)); }
            Arc(c, r, w * 0.9f, col.WithAlpha(0.9f * k), 56, -MathX.Pi / 2f, MathX.Tau * Mathf.Clamp01(draw / 5f)); Arc(c, r * 1.1f, 1.4f, col.WithAlpha(0.6f * k), 56, -MathX.Pi / 2f, -MathX.Tau * Mathf.Clamp01(draw / 5f)); if (draw >= 5f) OmSealAt(c, r * 0.36f, -LkReal * 0.8f, 0.7f * k, col, 5);
        }

        /// The light standing up off the star as it goes off.
        public void OmPillar(Vector3 at, float r, float t, bool glow)
        {
            float a = LkAge(t); if (a < 0f || a > 0.7f) return; float u = a / 0.7f, f = (1f - u) * (1f - u); V2 c = Lk2(LkAt(at)); EfBegin(c, 30f); float high = 120f * KnUp(Mathf.Clamp01(a / 0.16f));
            if (glow) { EfPuff(c, 30f, r * 0.9f, OmRed.WithAlpha(0.35f * f)); EfWave(c, r * 0.98f, high, OmRed.WithAlpha(0.35f * f), 56, 0f, MathX.Tau, 0.02f); EfEnd(); return; }
            EfWave(c, r, high, OmRed.WithAlpha(0.6f * f), 56, 0f, MathX.Tau, 0.02f); EfWave(c, r, high * 0.45f, OmGold.WithAlpha(0.8f * f), 56, 0f, MathX.Tau, 0.02f);
            for (int i = 0; i < 26; i++) { float g = i * 2.4f, rr = r * Mathf.Sqrt((i + 0.5f) / 26f), v = Mathf.Clamp01(a / (0.4f + 0.3f * Mathf.Abs(EfNoise(i)))); if (v >= 1f) continue; V2 q = c + V2.FromAngle(g) * rr; float z = 8f + 120f * KnUp(v); EfBar(new Vector3(q.X, q.Y, z), new Vector3(q.X, q.Y, z + 20f * (1f - v)), 3f * (1f - v), 0.6f, OmGold.Mix(Rgba.White, 0.4f).WithAlpha(1f - v), OmRed.WithAlpha(0f)); }
            EfEnd();
        }
    }
}
