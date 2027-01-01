using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// NODCLIP=<move>[+<move>...][,<every>[,<tail>]] (GPU=1 VIEW=3d; nodmock.sh runs it): the Nodachi's rework (Docs/NodachiRework.md) played in the real game, move after move: today's moves, the
// new ones and the stance switches' own (NodMocks below). Each is a NodachiMotion.Step put in the combo and pressed, so the hits, shoves, stuns, hit-stop and shake are the game's; its body, wake
// and effects are here. A mockup: nodmock.sh compiles copies of a few game files that ask this one first, so the game has nothing of it. `wait:<s>` in the list holds the pose.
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
    var due = new List<int>();
    for (int i = -40; i < 3000; i++) {
      float now = i / 60f; if (now >= end - 0.001f) break;
      g.State = MatchState.Fighting; me.InvulnT = 9f; me.Hp = me.MaxHp; me.Flash = 0f; me.FireCd = 1f; g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear();
      foreach (var id in g.Enemies.Keys.ToList()) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
      for (int k = 0; k < foes.Count; k++) { var e = foes[k]; e.FireT = 99f; e.Hp = e.MaxHp; V2 d = me.Pos + spots[k] - e.Pos; float l = d.Length; if (i < 0) e.Pos = me.Pos + spots[k]; else if (e.AirT <= 0f && l > 1f) e.Pos += d * Math.Min(0.07f, 3.4f / l); }  // (they close in again)
      HostInput = () => new PlayerInput { AimAt = me.Pos + new V2(240f, 0f) };
      if (i >= 0 && now >= next - 0.001f) {
        if (at >= list.Length) { if (end > 1e8f) end = now + tail; }
        else if (list[at].StartsWith("wait:")) next = now + float.Parse(list[at++].Substring(5), inv);
        else {
          var m = NodMocks.Of(list[at++]); say = m.Say; bool last = at >= list.Length || list[at].StartsWith("wait:");
          if (m.Plain) { me.NodSwitchCd = 0f; swap.Invoke(g, new object[] { me }); next = now + m.Step.Dur; }
          else {
            (m.Stance == 0 ? NodachiMotion.Storm : NodachiMotion.Guard)[m.Slot] = m.Step; if (m.Body != null) ArenaApp.NodBody(m.Stance * 5 + m.Slot, m.Body); ArenaApp.NodAltMoves(false);
            me.NodStance = (byte)m.Stance; if (m.Stance == 0) me.NodStorm = (byte)m.Slot; else me.NodGuard = (byte)m.Slot;
            pending.RemoveAll(s => s.Owner == me.Id && s.Nod && s.Delay > 0f); int had = pending.Count;
            fire.Invoke(g, new object[] { me, 0f, 1f, 0 }); foreach (var s in pending.Skip(had)) m.Hit?.Invoke(s);
            ArenaApp.NodPressed.Add(new ArenaApp.NodPress { M = m, At = (float)clock.GetValue(app) + 1f / 60f, O = me.Pos });
            foreach (float s in m.Shots) due.Add(i + Mathf.RoundToInt(s * 60f)); next = now + (last ? m.Step.Dur : m.Step.Next);
          }
        }
      }
      foreach (int s in due) if (s == i) { V2 from = me.Pos + new V2(new[] { 172f, 186f, 198f, 180f, 205f }[shot % 5], new[] { -34f, 16f, -6f, 38f, -24f }[shot++ % 5]), d = me.Pos - from; typeof(Game).GetMethod("SpawnBullet", inst).Invoke(g, new object[] { Defs.SmallShot, from, d.Normalized() * 320f, 0f, 3f, 5f, -1, false, 0f }); }
      Step(host); me.InvulnT = 0f; me.Flash = 0f; me.Hp = me.MaxHp; me.Disp = me.Pos; me.Aim = 0f; far.Pos = far.Disp = new V2(1500f, 80f); far.FireT = 99f; foreach (var e in foes) e.Disp = e.Pos;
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
        public static bool On;
        const NodachiMotion.Kind Arc = NodachiMotion.Kind.Arc, Jab = NodachiMotion.Kind.Jab, Hop = NodachiMotion.Kind.Hop, Walk = NodachiMotion.Kind.Walk;
        static NodachiMotion.Seg G(NodachiMotion.Kind k, float t0, float t1, float a0, float a1, float reach, float half, float mult, float stun = 0f, float knock = 0f) => new NodachiMotion.Seg { K = k, T0 = t0, T1 = t1, A0 = a0, A1 = a1, Reach = reach, Half = half, Mult = mult, Stun = stun, Knock = knock };
        /// "time angle out ahead length ease" (degrees off the aim; ease 0 smooth, 1 out, 2 in), one after another: the blade seen from above; the body's B and E tip and lift it.
        static NodachiMotion.Key[] Keys(string s) => s.Split(',').Select(k => { var v = k.Trim().Split(' ').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            return new NodachiMotion.Key { T = v[0], P = new NodachiMotion.Pose { Th = v[1] * MathX.Pi / 180f, Ext = v[2], Fwd = v[3], Len = v[4] }, E = (byte)v[5] }; }).ToArray();
        static NodMove New(string id, string say, int from, int stance, int slot, float dur, float next, string keys, string body, params NodachiMotion.Seg[] segs) =>
            new NodMove { Id = id, Say = say, From = from, Stance = stance, Slot = slot, Body = body, Step = new NodachiMotion.Step { Name = say, Dur = dur, Next = next, Segs = segs, Keys = Keys(keys) } };
        static readonly NodachiMotion.Step[] storm = NodachiMotion.Storm.ToArray(), guard = NodachiMotion.Guard.ToArray();
        static NodMove Today(int stance, int i) { var s = (stance == 0 ? storm : guard)[i]; return new NodMove { Id = "t" + stance + i, Say = s.Name, From = stance, Stance = stance, Slot = i, Step = s, Body = ArenaApp.NodBodyToday(stance == 0 ? i : 5) }; }

        public static NodMove Of(string id)
        {
            if (id.Length == 3 && id[0] == 't') return Today(id[1] - '0', id[2] - '0');
            NodMove m;
            switch (id)
            {
                // --- Arashi ---------------------------------------------------------------------------------------------------------
                case "drag":  // the point dragged round on the floor, then ripped up across: they fly
                    m = New(id, "Hikizuri", 0, 0, 0, 0.76f, 0.5f, ".16 158 4 -4 1 0,.24 128 4 0 1 2,.40 -72 20 4 1 1,.50 -84 16 2 1 0",
                        "B 0 0 18,.16 4 26,.24 4 30,.33 -12 34,.42 -22 30,.56 -16 14,.76 0 0|E 0 -3,.16 -7,.24 -6,.33 0,.42 7,.76 0|c 0 8,.16 12.5,.24 11,.36 3,.5 4,.76 7|n 0 20,.16 34,.24 26,.38 -4,.76 13|w 0 36,.16 54,.28 10,.4 -46,.5 -44,.76 30|s 0 6,.16 12,.4 -12,.76 0"
                        + "|u .26 0,.36 5,.44 0|R 0 -12 12 0,.2 -12 12 0,.3 2 12 6,.38 15 11 0,.52 15 11 0,.64 0 11 4,.76 -13 9|L 0 9 -12,.3 4 -12 0,.52 4 -12 0,.76 12 -7", G(Arc, 0.24f, 0.40f, 110f, -72f, 165f, 0f, 1.2f));
                    m.Hit = s => s.Launch = 0.5f; break;
                case "kesa":  // from over the left shoulder down to the right hip, a long step under it
                    m = New(id, "Kesagiri", 0, 0, 1, 0.74f, 0.48f, ".15 -112 -4 -2 1 0,.22 -96 0 0 1 2,.36 92 22 6 1 1,.46 104 16 4 1 0",
                        "B 0 -14 30,.14 -26 44,.22 -20 46,.34 14 40,.46 16 30,.74 0 0|E 0 8,.14 14,.22 12,.34 -5,.46 -6,.74 0|c 0 4,.14 0,.34 12,.5 11,.74 7|n 0 0,.14 -18,.34 40,.5 32,.74 13|w 0 -34,.14 -50,.22 -30,.34 42,.5 44,.74 36|u .1 0,.2 6,.3 0"
                        + "|R 0 14 11,.16 10 11 0,.34 -14 13 0,.74 -13 9|L 0 2 -12,.14 2 -11 7,.22 10 -11 8,.3 19 -12 0,.5 19 -12 0,.74 12 -7", G(Arc, 0.22f, 0.36f, -84f, 92f, 170f, 0f, 1.3f));
                    break;
                case "gale":  // the blade held out and the whole body thrown round it, twice, walking in
                    m = New(id, "Tatsumaki", 0, 0, 4, 0.98f, 0.82f, ".16 96 6 0 1 0,.24 84 16 2 1 0,.74 84 20 2 1 0,.84 110 10 0 1 0",
                        "y .12 0,.2 -30,.46 -380,.74 -720|B 0 6 8,.2 0 16,.46 0 -14,.74 0 16,.98 0 0|E 0 -3,.2 -4,.46 5,.74 -2,.98 0|c 0 10,.14 12,.26 5,.46 1,.62 6,.76 11,.98 7|n 0 22,.2 20,.5 6,.76 22,.98 13|w 0 40,.14 48,.22 10,.74 -10,.98 30|s .14 0,.24 -14,.66 -14,.8 0"
                        + "|u .2 0,.34 9,.44 11,.58 7,.72 0|R 0 -12 12,.2 -6 13 0,.34 -3 11 9,.6 -3 11 7,.74 -12 13 0,.98 -13 9|L 0 9 -12,.24 4 -12 0,.36 3 -7 3,.6 3 -7 2,.72 12 -12 0,.98 12 -7", G(Walk, 0.1f, 0.74f, 0f, 0f, 110f, 0f, 0f), G(Arc, 0.22f, 0.46f, 80f, -280f, 180f, 0f, 0.8f), G(Arc, 0.46f, 0.72f, 80f, -280f, 180f, 0f, 0.8f));
                    m.Air = (a, o, t, glow) => a.NodGale(o, t, glow); break;
                case "split":  // up off the floor with it back over the head, and all of it down the middle: the floor opens
                    m = New(id, "Kabuto-wari", 0, 0, 0, 1.3f, 1.06f, ".18 40 0 -4 1 0,.34 4 -6 -2 1 0,.50 0 -4 2 1 0,.60 0 22 12 1 2,.92 0 20 10 1 0",
                        "B 0 0 0,.18 -50 10,.34 -138 0,.5 -158 0,.56 -70 0,.6 11 0,.92 12 0,1.3 0 0|E 0 0,.18 4,.34 12,.5 15,.6 -4,.92 -5,1.3 0|c 0 9,.16 13,.28 0,.5 -3,.6 14,.9 12.5,1.3 7|n 0 20,.16 30,.34 -22,.5 -34,.6 58,.9 50,1.3 13|w 0 30,.34 0,.9 0,1.3 38|s 0 0"
                        + "|u .18 0,.34 26,.44 30,.52 24,.6 0|R 0 -10 12,.18 -10 12 0,.34 -14 9 8,.5 -15 9 12,.6 -15 13 0,.92 -15 13 0,1.3 -13 9|L 0 10 -12,.18 9 -12 0,.34 6 -8 14,.5 8 -8 14,.6 17 -13 0,.92 17 -13 0,1.3 12 -7", G(Walk, 0.12f, 0.6f, 0f, 0f, 90f, 0f, 0f), G(Jab, 0.57f, 0.64f, 0f, 0f, 270f, 32f, 3.2f));
                    m.LitFrom = 0.5f; m.LitTo = 0.66f; m.Step.Finisher = true; m.Hit = s => { s.Stun = 0.8f; s.StarStun = true; s.Knock = 20f; s.Heavy = true; }; m.Floor = (a, o, t) => a.NodCrack(o + new V2(90f, 0f), t - 0.6f); m.Air = (a, o, t, glow) => a.NodSplit(o + new V2(90f, 0f), t - 0.6f, glow); break;
                // --- Mamori ---------------------------------------------------------------------------------------------------------
                case "flick":  // a short turn of the wrists, low left to high right: small shots go back where they came from
                    m = New(id, "Suriage", 1, 1, 1, 0.54f, 0.38f, ".09 -78 -4 -2 1 0,.13 -74 0 0 1 2,.27 66 14 6 1 1,.36 58 8 4 1 0",
                        "B 0 0 -6,.09 4 -14,.13 2 -16,.27 -16 -22,.36 -14 -12,.54 0 0|E 0 6,.09 3,.27 9,.36 10,.54 8|c 0 7,.09 11,.25 4,.34 5,.54 7|n 0 4,.09 16,.25 -4,.54 6|w 0 10,.09 -42,.27 42,.36 38,.54 38|R 0 -13 9,.54 -14 8|L 0 11 -7,.1 12 -8 3,.2 17 -9 0,.38 17 -9 0,.54 13 -6", G(Arc, 0.13f, 0.27f, -74f, 66f, 145f, 0f, 0.7f));
                    m.Hit = s => s.Deflect = true; m.Shots = new[] { 0f, 0.01f, 0.03f, 0.05f }; m.Air = (a, o, t, glow) => a.NodFan(o, t - 0.14f, glow); break;
                case "flash":  // drawn back to the hip and held: one cut, too quick to see; they come apart a moment later
                    m = New(id, "Issen", 1, 1, 2, 1.14f, 0.94f, ".16 172 -8 -8 1 0,.42 176 -12 -10 1 0,.49 -28 26 16 1 1,.78 -34 24 14 1 0",
                        "B 0 0 0,.16 6 -6,.42 8 -6,.49 -2 6,.78 -4 6,1.14 0 0|E 0 6,.16 -3,.42 -5,.49 1,.78 2,1.14 8|c 0 7,.16 11,.42 13,.49 11.5,.78 11,1.14 8|n 0 6,.16 22,.42 30,.49 36,.78 30,1.14 6|w 0 30,.16 56,.42 62,.49 -44,.78 -42,1.14 40|s 0 0"
                        + "|R 0 -13 9,.16 -13 10 0,.42 -14 11 0,.49 18 11 0,.8 18 11 0,.96 2 10 4,1.14 -15 7|L 0 11 -7,.42 11 -9 0,.49 -12 -10 0,.8 -12 -10 0,1.0 4 -8 3,1.14 14 -5", G(Walk, 0.40f, 0.49f, 0f, 0f, 30f, 0f, 0f), G(Jab, 0.645f, 0.655f, 0f, 0f, 330f, 34f, 2.8f));
                    m.LitFrom = 0.42f; m.LitTo = 0.53f; m.Step.Finisher = true; m.Air = (a, o, t, glow) => a.NodFlash(o + new V2(30f, 0f), t, glow); break;
                // --- The switch: into Mamori, and back to Arashi ----------------------------------------------------------------------
                case "ebb-in":  // a wide cut on the way back out, down behind the point
                    m = New(id, "Ebb", 0, 1, 4, 0.62f, 0.42f, ".06 112 0 0 1 0,.22 -70 18 0 1 1,.30 -64 10 0 1 0,.42 10 -2 4 1 0",
                        "B 0 0 10,.06 0 16,.22 -6 -12,.42 -4 0,.62 0 0|E 0 0,.06 2,.22 6,.42 9,.62 8|c 0 6,.05 9,.12 1,.26 12,.36 11,.62 8|n 0 10,.06 20,.16 -10,.28 20,.62 6|w 0 40,.06 46,.22 -40,.34 10,.62 40|u .03 0,.13 12,.24 0|R 0 -12 10 0,.12 -8 10 8,.24 -20 11 0,.62 -15 7|L 0 9 -10 0,.14 12 -8 8,.26 16 -9 0,.62 14 -5", G(Hop, 0f, 0.24f, 0f, 0f, -110f, 0f, 0f), G(Arc, 0.06f, 0.22f, 100f, -70f, 160f, 0f, 1f, 0f, 30f));
                    m.Floor = (a, o, t) => a.NodSkid(o + new V2(-52f, 0f), o + new V2(-110f, 0f), t - 0.16f); m.Air = (a, o, t, glow) => a.NodDust(o + new V2(-110f, 0f), t - 0.22f, 1f, glow); break;
                case "ebb-out":  // through them, low, and up across on the far side
                    m = New(id, "Surge", 1, 0, 4, 0.72f, 0.5f, ".09 150 -4 -4 1 0,.18 134 4 2 1 2,.34 -78 20 4 1 1,.44 -88 14 2 1 0",
                        "B 0 0 14,.09 2 20,.18 2 26,.34 -16 28,.48 -12 12,.72 0 0|E 0 0,.09 -5,.18 -4,.34 7,.72 0|c 0 8,.08 12,.2 9,.34 5,.5 7,.72 7|n 0 18,.08 42,.2 38,.34 4,.72 13|w 0 40,.1 56,.34 -46,.48 -40,.72 36|u .05 0,.12 5,.22 0|R 0 -14 10,.1 -18 9 4,.22 14 11 0,.46 15 11 0,.72 -13 9|L 0 12 -8,.1 16 -9 3,.24 -12 -11 0,.46 -12 -11 0,.72 12 -7", G(Hop, 0f, 0.24f, 0f, 0f, 150f, 0f, 0f), G(Arc, 0.18f, 0.34f, 110f, -78f, 165f, 0f, 1.1f));
                    m.Hit = s => s.Launch = 0.4f; m.Floor = (a, o, t) => a.NodSkid(o, o + new V2(140f, 0f), t - 0.04f); m.Air = (a, o, t, glow) => a.NodRush(o, t, glow); break;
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
        static NjMove[] nodToday; static NjMove nodGo, nodEnd;
        static void NodKeep() { if (nodToday != null) return; nodToday = NjFire[WeaponId.Nodachi]; var all = new NjMove[10]; for (int i = 0; i < 10; i++) all[i] = nodToday[Mathf.Min(i, 5)]; NjFire[WeaponId.Nodachi] = all; nodGo = NjAlts[WeaponId.Nodachi].Go; nodEnd = NjAlts[WeaponId.Nodachi].End; }
        public static string NodBodyToday(int i) => "=" + i;
        public static void NodBody(int slot, string s) { NodKeep(); NjFire[WeaponId.Nodachi][slot] = s[0] == '=' ? nodToday[s[1] - '0'] : (NjMove)s; }
        public static void NodAltMoves(bool on) { NodKeep(); var a = NjAlts[WeaponId.Nodachi]; a.Go = on ? nodGo : null; a.End = on ? nodEnd : null; }

        // --- The wake: the blade's own path through the air (WeaponBlender.cs's copy tells where it was drawn) ------------------------------
        struct NodAt { public Vector3 In, Tip; public float T, E; public int Stance; public float Reach; }
        readonly List<NodAt> nodPath = new List<NodAt>();
        const float NodLife = 0.2f;

        void NodMockSee(Player p, WpItem w, Vector3 at, Vector3 x)
        {
            if (!NodMocks.On || w.G == null || w.G.Name != "NodachiBlade" || p.Id != game.MyId) return;
            float now = KtClock, u = w.Px / mU; Vector3 tip = M3W(at + x * (99f * w.Sx * u)), root = M3W(at + x * (22f * w.Sx * u));
            if (nodPath.Count > 0 && nodPath[nodPath.Count - 1].T >= now) return;
            float e = 0f; if (nodPath.Count > 0) { var l = nodPath[nodPath.Count - 1]; V2 moved = new V2(tip.x - l.Tip.x, tip.y - l.Tip.y); float v = Mathf.Sqrt(moved.LengthSq + (tip.z - l.Tip.z) * (tip.z - l.Tip.z)) / Mathf.Max(0.004f, now - l.T); e = Mathf.Clamp01((v - 650f) / 900f); }
            float reach = 0f; if (NodPressed.Count > 0) { var n = NodPressed[NodPressed.Count - 1]; float t = now - n.At, from = n.M.LitFrom, to = n.M.LitTo; if (from < 0f) { from = 9f; to = 0f; foreach (var g in n.M.Step.Segs) if (g.K != NodachiMotion.Kind.Hop && g.K != NodachiMotion.Kind.Walk) { from = Mathf.Min(from, g.T0 - 0.03f); to = Mathf.Max(to, g.T1 + 0.05f); } } if (t < from || t > to) e *= 0.16f;
                if (now - n.At < n.M.Step.Dur) foreach (var g in n.M.Step.Segs) if (g.K == NodachiMotion.Kind.Arc && g.T1 - g.T0 > 0.05f) reach = Mathf.Max(reach, g.Reach); }
            nodPath.Add(new NodAt { In = root, Tip = tip, T = now, E = e, Stance = NodPressed.Count > 0 ? NodPressed[NodPressed.Count - 1].M.Stance : p.NodStance, Reach = reach });
            while (nodPath.Count > 0 && now - nodPath[0].T > NodLife) nodPath.RemoveAt(0);
        }

        static Vector3 NodCurve(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float u) { float u2 = u * u, u3 = u2 * u; return (b * 2f + (c - a) * u + (a * 2f - b * 5f + c * 4f - d) * u2 + (b * 3f - a - c * 3f + d) * u3) * 0.5f; }

        void NodWake(bool glow)
        {
            if (nodPath.Count < 2) return; var me = game.Players[game.MyId]; EfBegin(me.Disp); const int cut = 5;
            for (int i = 1; i < nodPath.Count; i++)
            {
                NodAt a = nodPath[Mathf.Max(0, i - 2)], b = nodPath[i - 1], c = nodPath[i], d = nodPath[Mathf.Min(nodPath.Count - 1, i + 1)]; if (b.E + c.E < 0.02f) continue;
                Rgba edge = c.Stance == 0 ? new Rgba(1f, 0.95f, 0.92f) : new Rgba(0.92f, 1f, 0.97f), body = c.Stance == 0 ? Game.NodVermilion : Game.NodJade, deep = body.Darkened(0.45f); Vector3 p0 = b.In, p1 = b.Tip; float ea = b.E * Mathf.Clamp01(1f - (KtClock - b.T) / NodLife);
                for (int k = 1; k <= cut; k++)
                {
                    float u = k / (float)cut, e = Mathf.Lerp(b.E, c.E, u) * Mathf.Clamp01(1f - (KtClock - Mathf.Lerp(b.T, c.T, u)) / NodLife); Vector3 q0 = NodCurve(a.In, b.In, c.In, d.In, u), q1 = NodCurve(a.Tip, b.Tip, c.Tip, d.Tip, u);
                    EfSliceAt(new V2((p1.x + q1.x) * 0.5f, (p1.y + q1.y) * 0.5f)); Func<Vector3, Vector3, float, float, Vector3> at = (x, y, v, left) => Vector3.Lerp(x, y, 1f - (1f - v) * left);
                    Vector3 pi = at(p0, p1, 0.12f, ea), qi = at(q0, q1, 0.12f, e), pm = at(p0, p1, 0.62f, ea), qm = at(q0, q1, 0.62f, e), pe = at(p0, p1, 0.9f, ea), qe = at(q0, q1, 0.9f, e);
                    if (glow) TmStrip(pm, qm, q1, p1, body.WithAlpha(0f), body.WithAlpha(0f), body.WithAlpha(0.55f * e), body.WithAlpha(0.55f * ea));
                    else
                    {
                        TmStrip(pi, qi, qm, pm, deep.WithAlpha(0f), deep.WithAlpha(0f), body.WithAlpha(0.42f * e), body.WithAlpha(0.42f * ea)); TmStrip(pm, qm, q1, p1, body.WithAlpha(0.42f * ea), body.WithAlpha(0.42f * e), body.Mix(edge, 0.45f).WithAlpha(0.85f * e), body.Mix(edge, 0.45f).WithAlpha(0.85f * ea));
                        TmStrip(pe, qe, q1, p1, edge.WithAlpha(0.2f * ea), edge.WithAlpha(0.2f * e), edge.WithAlpha(0.98f * e), edge.WithAlpha(0.98f * ea));
                        float far = Mathf.Max(0f, c.Reach - 128f); if (far > 4f) { Vector3 pw = (p1 - p0).normalized * far, qw = (q1 - q0).normalized * far; TmStrip(p1, q1, q1 + qw, p1 + pw, body.WithAlpha(0.3f * ea), body.WithAlpha(0.3f * e), body.WithAlpha(0f), body.WithAlpha(0f)); }
                    }
                    p0 = q0; p1 = q1; ea = e;
                }
            }
            // the point on the floor: sparks
            for (int i = 1; i < nodPath.Count; i++)
            {
                var b = nodPath[i - 1]; var c = nodPath[i]; float age = KtClock - c.T; V2 go = new V2(c.Tip.x - b.Tip.x, c.Tip.y - b.Tip.y); if (c.Tip.z > 9f || go.Length < 4f) continue; int seed = (int)(c.T * 977f);
                for (int k = 0; k < 4; k++) { float v = age / (0.1f + 0.1f * Mathf.Abs(EfNoise(seed + k))); if (v >= 1f) continue; V2 dir = V2.FromAngle(go.Angle + 0.7f * EfNoise(seed + k * 3)); Vector3 s = new Vector3(c.Tip.x + dir.X * 46f * v, c.Tip.y + dir.Y * 46f * v, 2f + 46f * v * (1.1f - v) * (1f + EfNoise(seed + k * 7))); Vector3 w = s - new Vector3(dir.X * 9f, dir.Y * 9f, 5f * (1f - 2f * v)); EfBar(s, w, glow ? 3.4f : 1.7f, 0.3f, new Rgba(1f, 0.82f, 0.45f, 1f - v), new Rgba(1f, 0.5f, 0.25f, 0f)); }
            }
            EfEnd();
        }

        void NodMockFx(bool glow)
        {
            if (!NodMocks.On) return; NodWake(glow); float now = KtClock;
            foreach (var n in NodPressed)
            {
                float t = now - n.At; if (t < 0f || t > n.M.Step.Dur + 0.9f) continue; n.M.Air?.Invoke(this, n.O, t, glow);
                foreach (var g in n.M.Step.Segs)  // a thrust: a lance of light down its line
                {
                    if (g.K != NodachiMotion.Kind.Jab || n.M.Body[0] != '=') continue; float a = t - NodachiMotion.HitAt(g) + 0.02f; if (a < 0f || a > 0.16f) continue; float u = a / 0.16f; var me = game.Players[game.MyId]; V2 d = V2.FromAngle(g.A0 * MathX.Pi / 180f), c0 = me.Disp + d * 50f, c1 = me.Disp + d * (g.Reach + 14f * u);
                    EfBegin(c0, 25f); Vector3 p = new Vector3(c0.X, c0.Y, 25f), q = new Vector3(c1.X, c1.Y, 25f); NodLens(p, q, (glow ? 15f : 8f) * (1f - u), Game.NodJade.WithAlpha((glow ? 0.5f : 0.75f) * (1f - u))); if (!glow) NodLens(p, q, 3.2f * (1f - u), Rgba.White.WithAlpha(0.95f * (1f - u))); EfEnd();
                }
            }
        }

        void NodMockFloor() { if (!NodMocks.On) return; foreach (var n in NodPressed) { float t = KtClock - n.At; if (t >= 0f && t < n.M.Step.Dur + 1.1f) n.M.Floor?.Invoke(this, n.O, t); } }

        // --- What the moves throw up (from a place on the floor, seconds since; `glow`: the additive pass) ------------------------------------
        static float NodOut(float u) { u = 1f - Mathf.Clamp01(u); return 1f - u * u * u; }
        static Vector3 Nv(V2 p, float z) => new Vector3(p.X, p.Y, z);
        static readonly Rgba NodStone = new Rgba(0.3f, 0.31f, 0.36f), NodStoneDark = new Rgba(0.13f, 0.13f, 0.17f), NodStoneLite = new Rgba(0.6f, 0.62f, 0.7f), NodDirt = new Rgba(0.5f, 0.52f, 0.6f);

        /// A stroke thick in its middle, gone at both ends.
        void NodLens(Vector3 a, Vector3 b, float w, Rgba col) { const int n = 10; for (int i = 0; i < n; i++) { float u = i / (float)n, v = (i + 1) / (float)n; EfBar(Vector3.Lerp(a, b, u), Vector3.Lerp(a, b, v), w * Mathf.Sin(MathX.Pi * (0.06f + 0.94f * u)), w * Mathf.Sin(MathX.Pi * Mathf.Min(1f, 0.06f + 0.94f * v)), col, col); } }

        public void NodDust(V2 c, float a, float k, bool glow)
        {
            if (a < 0f || a > 0.5f || glow) return; EfBegin(c, 5f); for (int i = 0; i < 10; i++) { float v = a / (0.36f + 0.1f * EfNoise(i)); if (v >= 1f) continue; V2 q = c + V2.FromAngle(i * MathX.Tau / 10f + 0.3f * EfNoise(i * 5)) * (k * (10f + 34f * NodOut(v))); EfPuff(q, 4f + 9f * v, k * (5f + 8f * v), NodDirt.WithAlpha(0.34f * (1f - v))); } EfEnd();
        }

        public void NodGale(V2 o, float t, bool glow)
        {
            if (t < 0.2f || t > 0.95f) return; var me = game.Players[game.MyId]; float u = (t - 0.2f) / 0.75f, on = Mathf.Clamp01(u * 5f) * Mathf.Clamp01((1f - u) * 2.4f); V2 c = me.Disp; EfBegin(c, 8f);
            for (int k = 0; k < 3; k++)  // the wind it drags round with it
            {
                float a0 = -t * (15f - k * 2f) + k * 2.1f, r = 62f + 34f * k, z = 8f + 15f * k; const int n = 16; Vector3 was = Vector3.zero;
                for (int i = 0; i <= n; i++) { float w = i / (float)n; Vector3 q = Nv(c + V2.FromAngle(a0 + 2.1f * w) * (r + 7f * w), z + 7f * w); if (i > 0) EfBar(was, q, (glow ? 7f : 3.6f) * (1f - w), (glow ? 7f : 3.6f) * (1f - w - 1f / n), (k == 1 ? Game.NodVermilion : Game.NodSteel).WithAlpha((glow ? 0.25f : 0.6f) * on * (1f - w)), (k == 1 ? Game.NodVermilion : Game.NodSteel).WithAlpha((glow ? 0.25f : 0.6f) * on * (1f - w))); was = q; }
            }
            if (!glow) for (int i = 0; i < 12; i++) { float f = Mathf.Repeat(t * 1.9f + i * 0.383f, 1f), a = -t * 9f + i * 1.7f; EfPuff(c + V2.FromAngle(a) * (44f + 74f * f), 4f + 16f * f, 5f + 7f * f, NodDirt.WithAlpha(0.3f * on * (1f - f))); }
            EfEnd();
        }

        /// Kabuto-wari's crack: down the line from where it lands.
        public void NodCrack(V2 o, float a)
        {
            if (a < 0f || a > 1.3f) return; float grow = NodOut(a / 0.16f), cool = Mathf.Clamp01((1.3f - a) / 0.5f), hot = Mathf.Clamp01(1f - a / 0.7f); V2 was = o + new V2(38f, 0f); const int n = 11;
            for (int i = 1; i <= n; i++)
            {
                float u = i / (float)n; if (u > grow + 0.02f) break; V2 p = o + new V2(38f + 232f * u, 9f * EfNoise(i * 7 + 2) * (i % 2 == 0 ? 1f : -1f)); float w = 13f * (1.1f - u); Line(was, p, w, new Rgba(0.02f, 0.02f, 0.03f, 0.92f * cool)); if (hot > 0f) Line(was, p, w * 0.42f, Game.NodVermilion.WithAlpha(0.95f * hot));
                if (i % 2 == 0) for (int s = -1; s <= 1; s += 2) { V2 b = p + new V2(13f + 7f * EfNoise(i), s * (22f + 9f * EfNoise(i * 3))) * (1.15f - 0.5f * u); Line(p, b, 4f * (1.1f - u), new Rgba(0.02f, 0.02f, 0.03f, 0.85f * cool)); if (hot > 0.2f) Line(p, b, 1.5f * (1.1f - u), Game.NodVermilion.WithAlpha(0.8f * hot)); }
                was = p;
            }
        }

        /// ... and the slabs standing up along it, the light in it.
        public void NodSplit(V2 o, float a, bool glow)
        {
            if (a < 0f || a > 1.1f) return;
            if (a < 0.2f) { V2 c = o + new V2(112f, 0f); EfBegin(c, 8f); EfPuff(c, 10f, 54f * (1f - a / 0.24f), (glow ? Game.NodVermilion : Rgba.White).WithAlpha(0.8f * (1f - a / 0.2f))); EfEnd(); }
            for (int i = 0; i < 20; i++)
            {
                int k = i / 2, s = i % 2 == 0 ? 1 : -1; float x = 52f + 23f * k, b = a - 0.014f * k; if (b < 0f) continue; float up = NodOut(b / 0.1f) * (1f - Mathf.Clamp01((b - 0.45f) / 0.45f)); if (up <= 0.01f) continue; float h = (30f + 13f * EfNoise(i * 3)) * (1.15f - 0.05f * k) * up; V2 f = o + new V2(x + 4f * EfNoise(i), s * (9f + 4f * EfNoise(i * 7))); EfBegin(f, 4f);
                if (glow) EfPuff(f, 6f, 15f, Game.NodVermilion.WithAlpha(0.3f * Mathf.Clamp01(1f - b / 0.5f))); else EfCrystal(Nv(f, -3f), Nv(f + new V2(7f + 5f * EfNoise(i * 5), s * (11f + 6f * EfNoise(i * 11))) * up, h), 8.5f - 0.35f * k, NodStoneDark.Mix(Game.NodVermilion, 0.4f * Mathf.Clamp01(1f - b / 0.5f)), NodStone.Mix(NodStoneLite, 0.3f), 0.55f, 0.9f, 0.25f, 5); EfEnd();
            }
            if (!glow) for (int i = 0; i < 26; i++) { float v = a / (0.5f + 0.2f * EfNoise(i)); if (v >= 1f) continue; V2 f = o + new V2(50f + 210f * Mathf.Repeat(i * 0.618f, 1f) + 20f * v, EfNoise(i * 3) * (12f + 52f * v)); float z = 4f + (70f + 30f * EfNoise(i * 9)) * v - 84f * v * v; EfBegin(f, z); if (i % 3 == 0) EfPuff(f, 8f + 12f * v, 8f + 12f * v, NodDirt.WithAlpha(0.3f * (1f - v))); else if (z > 0f) EfShard(Nv(f, z), 3.4f + EfNoise(i * 5), a * 9f + i, NodStone.WithAlpha(1f)); EfEnd(); }
        }

        /// Suriage: a fan of light where the shots turn.
        public void NodFan(V2 o, float a, bool glow)
        {
            if (a < 0f || a > 0.26f) return; float u = a / 0.26f; EfBegin(o, 26f);
            for (int i = 0; i < 9; i++) { float g = -0.72f + 0.18f * i, k = Mathf.Sin(MathX.Pi * (i + 0.5f) / 9f), r = 92f + 34f * NodOut(u); V2 d = V2.FromAngle(g); NodLens(Nv(o + d * r, 26f), Nv(o + d * (r + (16f + 22f * k) * (1f - 0.4f * u)), 26f), (glow ? 6f : 3f) * (1f - u), (glow ? Game.NodJade : Game.NodJade.Mix(Rgba.White, 0.5f)).WithAlpha(1f - u)); }
            EfEnd();
        }

        /// Issen: the held breath, the line, and the line opening.
        public void NodFlash(V2 o, float t, bool glow)
        {
            V2 c = o + new V2(165f, 0f);
            if (t > 0.1f && t < 0.45f) { float u = (t - 0.1f) / 0.35f; V2 hip = game.Players[game.MyId].Disp; EfBegin(hip, 20f); for (int i = 0; i < 12; i++) { float f = Mathf.Repeat(u * 1.6f + i * 0.382f, 1f); V2 d = V2.FromAngle(i * 2.4f); Vector3 q = Nv(hip + d * (74f * (1f - f)), 22f + 20f * EfNoise(i) * (1f - f)), w = Nv(hip + d * (74f * (1f - f) + 13f), 22f + 20f * EfNoise(i) * (1f - f)); EfBar(q, w, glow ? 4f : 2f, 0.3f, Game.NodJade.WithAlpha(f * u), Game.NodJade.WithAlpha(0f)); } EfEnd(); }
            float a = t - 0.455f; if (a < 0f || a > 0.75f) return; Vector3 p = Nv(o + new V2(18f, 0f), 24f), e = Nv(o + new V2(345f, 0f), 24f); float open = a < 0.19f ? 0f : Mathf.Clamp01((a - 0.19f) / 0.5f), thin = a < 0.19f ? 1f : 1f - open; EfBegin(c, 24f);
            float w0 = a < 0.05f ? 16f - 200f * a : a < 0.19f ? 4.5f : 24f * (1f - open) * (1f - open); NodLens(p, e, (glow ? 2.6f : 1.5f) * w0, Game.NodJade.WithAlpha((glow ? 0.45f : 0.7f) * thin)); if (!glow) NodLens(p, e, w0 * 0.7f, Rgba.White.WithAlpha(thin));
            if (a >= 0.19f) for (int i = 0; i < 30; i++) { float v = open * (1.2f + 0.5f * EfNoise(i)); if (v >= 1f) continue; V2 f = o + new V2(30f + 300f * Mathf.Repeat(i * 0.618f, 1f) + 26f * v, EfNoise(i * 3) * 46f * NodOut(v)); float z = 24f + 30f * EfNoise(i * 7) * v - 10f * v * v; if (glow) EfPuff(f, z, 6f * (1f - v), Game.NodJade.WithAlpha(0.5f * (1f - v))); else EfShard(Nv(f, Mathf.Max(1f, z)), 4.6f * (1f - 0.6f * v), v * 7f + i, Game.NodJade.Mix(Rgba.White, 0.35f).WithAlpha(1f - v)); }
            EfEnd();
        }

        public void NodSkid(V2 a, V2 b, float t) { if (t < 0f || t > 0.8f) return; float f = 1f - t / 0.8f, g = NodOut(t / 0.12f); for (int s = -1; s <= 1; s += 2) { V2 o = new V2(0f, 8f * s); Line(a + o, V2.Lerp(a, b, g) + o, 4f * f + 0.5f, new Rgba(0.03f, 0.03f, 0.05f, 0.5f * f)); } }

        /// Surge: the air it goes through.
        public void NodRush(V2 o, float t, bool glow)
        {
            if (t < 0f || t > 0.42f) return; float go = NodOut(t / 0.24f), fade = 1f - Mathf.Clamp01((t - 0.14f) / 0.28f); EfBegin(o + new V2(75f, 0f), 20f);
            for (int i = 0; i < 9; i++) { float y = 26f * EfNoise(i * 3 + 1), z = 10f + 34f * Mathf.Repeat(i * 0.41f, 1f), x1 = 150f * go - 8f - 20f * Mathf.Repeat(i * 0.618f, 1f), x0 = x1 - (60f + 40f * Mathf.Repeat(i * 0.77f, 1f)) * go; EfBar(Nv(o + new V2(x1, y), z), Nv(o + new V2(x0, y), z), glow ? 5f : 2.6f, 0.3f, (i % 3 == 0 ? Game.NodVermilion : Game.NodSteel).WithAlpha((glow ? 0.35f : 0.8f) * fade), Game.NodSteel.WithAlpha(0f)); }
            EfEnd(); NodDust(o, t, 0.9f, glow);
        }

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
