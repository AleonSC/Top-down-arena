using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using Arena; using UnityEngine;
// Sacrificial Ritual's new look, acted out (Docs/SacrificialRitualRework.md, sacmock.sh): SACCLIP=<fiend|today>[,<every>[,<from>,<to>]]. The game plays the ultimate itself
// (Core/Abilities/Hemomancer/SacrificialRitual.cs), its spirit's ten seconds cut to four; the mockup that wasn't picked draws what it does its own way, `today` is the game's look (Views/Models/CrimsonReaper.cs).
static partial class Shot {
  static bool SacClip(string name, Action frame) {
    var env = Environment.GetEnvironmentVariable("SACCLIP"); if (env == null) return false;
    var inv = System.Globalization.CultureInfo.InvariantCulture; var q = env.Split(','); string look = q[0]; int every = q.Length > 1 ? int.Parse(q[1]) : 2, n = 0; float from = q.Length > 2 ? float.Parse(q[2], inv) : 0f, to = q.Length > 3 ? float.Parse(q[3], inv) : 8f;
    const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance; var g = host.Game; g.Bot = false; foreach (var o in others) o.Game.Bot = false; NetPeer.PeerTimeout = 1e9;
    g.Enemies.Clear(); g.Bullets.Clear(); g.Zones.Clear(); g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); g.Patches.Clear(); g.Props.Clear(); g.Minions.Clear(); g.Effects.Clear(); g.RoomsUp = false; g.Layout = LayoutId.Open; g.LayoutAge = 5f;
    V2 home = new V2(560f, 440f);
    foreach (var p in g.Players.Values) { p.Stats = new Stats(); p.AegisT = 0f; foreach (var sl in p.Slots) sl.Id = AbilityId.None; if (p != me) p.Pos = p.Disp = new V2(150f, 820f); }
    me.Kit = Kit.Hemomancer; me.Role = Role.Tank; me.Def = Defs.Get(Role.Tank); me.Weapon = Defs.WeaponOf((WeaponId)Enum.Parse(typeof(WeaponId), Environment.GetEnvironmentVariable("SACWEAPON") ?? "BloodBlast")); me.MaxHp = me.Def.Hp; me.Hp = me.MaxHp * 0.6f; me.Pos = me.Disp = home; me.Aim = 0f; me.Slots[Upgrades.UltSlot].Id = AbilityId.SacrificialRitual;
    var spots = new[] { new V2(128f, -92f), new V2(160f, -64f), new V2(118f, -56f), new V2(222f, 52f), new V2(252f, 84f), new V2(214f, 96f), new V2(62f, 158f), new V2(98f, 176f), new V2(30f, 184f), new V2(-132f, 92f), new V2(-166f, 62f), new V2(-128f, 46f) };
    var foes = new List<Enemy>(); foreach (var s in spots) { var e = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Grunt, home + s, 0f, 0, false }); e.SpawnT = 0f; e.Spawning = false; e.Speed = 0f; e.Pos = e.Disp = home + s; e.Hp = e.MaxHp = 60f; foes.Add(e); }
    var far = (Enemy)typeof(Game).GetMethod("SpawnEnemyAt", inst).Invoke(g, new object[] { EnemyType.Brute, new V2(1500f, 80f), 0f, 0, false }); far.Hp = far.MaxHp = 1e6f;
    var set = new Action<string, object>((k, v) => typeof(ArenaApp).GetField(k, f2).SetValue(app, v)); Input.mousePosition = new Vector3(-400f, 360f, 0f); Func<string, string, float> F = (k, no) => float.Parse(Environment.GetEnvironmentVariable(k) ?? no, inv);
    var cast = typeof(Game).GetMethod("HostAbility", inst, null, new[] { typeof(int), typeof(int), typeof(V2), typeof(bool) }, null); var steps = new List<string>(); V2 cam = home + new V2(20f, 16f), vel = V2.Zero; bool on = false, spirit = false; const float dt = 1f / 60f;
    var S = ArenaApp.Sac = new SacPlay { Look = look == "today" ? null : look }; var seen = new HashSet<Effect>();
    for (int i = -40; i < Math.Min(to, 6.6f) * 60f; i++) {
      float t = i * dt; g.State = MatchState.Fighting; S.Now = t;
      foreach (int id in new List<int>(g.Enemies.Keys)) if (!foes.Contains(g.Enemies[id]) && g.Enemies[id] != far) g.Enemies.Remove(id);
      var left = foes.Where(e => g.Enemies.ContainsKey(e.Id) && e.Hp > 0f).ToList();
      foreach (var e in left) { e.FireT = 99f; e.Ang = (me.Pos - e.Pos).Angle; if (spirit && e.Pos.DistanceTo(me.Pos) > 50f) e.Pos += (me.Pos - e.Pos).Normalized() * (16f * dt); } far.FireT = 99f; far.Pos = far.Disp = new V2(1500f, 80f);
      var near = left.OrderBy(e => e.Pos.DistanceTo(me.Pos)).FirstOrDefault(); V2 aim = near != null ? near.Pos : me.Pos , move = V2.Zero; bool fire = false;
      if (spirit) { V2 d = aim - me.Pos; move = d.Length > (near != null ? 52f : 12f) ? d.Normalized() : V2.Zero; fire = near != null && d.Length < 74f && me.SacAge > 1.4f; if (near == null) { V2 rest = home + new V2(128f, 62f) - me.Pos; move = rest.Length > 10f ? rest.Normalized() : V2.Zero; aim = me.Pos + new V2(-14f, 80f); } } else aim = home + new V2(120f, 12f);
      if (i == 12) { me.Slots[Upgrades.UltSlot].Charges = 1; cast.Invoke(g, new object[] { me.Id, Upgrades.UltSlot, me.Pos, false }); }
      foreach (var c in others) c.Poll(); V2 was = me.Pos; host.Poll(); g.FixedStep(dt, new PlayerInput { AimAt = aim, Move = move, Fire = fire }); g.Update(dt); me.Disp = me.Pos; foreach (var e in left) e.Disp = e.Pos;
      g.Orbs.Clear(); g.Coins.Clear(); g.Loots.Clear(); me.InvulnT = 0f;
      bool nowOn = Game.SacOn(me), nowSp = Game.SacSpirit(me);
      if (nowOn && !on) { S.Cast = t; S.Body = me.Pos; S.Face = me.Aim; } if (nowSp && !spirit) { S.Dead = t; me.SacT = 3.9f; S.Body = me.SacBody; } if (spirit && !nowSp) { S.Back = t; S.Last = was; S.LastAim = S.Aim; }
      on = nowOn; spirit = nowSp;
      foreach (var fx in g.Effects.ToList()) {
        if (fx.Kind == FxKind.SacScythe && seen.Add(fx)) S.Swings.Add(new SacSwing { At = t - fx.T, Pos = fx.Pos, Ang = fx.Pos2.X });
        if (fx.Kind == FxKind.Drain && seen.Add(fx)) S.Kills.Add(new SacKill { At = t - fx.T, Pos = fx.Pos });
        if (S.Look != null && (fx.Kind == FxKind.Drain || fx.Kind == FxKind.Ring && (Math.Abs(fx.Radius - 80f) < 1f || Math.Abs(fx.Radius - 90f) < 1f))) g.Effects.Remove(fx);
      }
      if (spirit) { vel = V2.Lerp(vel, (me.Pos - was) * 60f, 0.14f); S.Vel = vel; S.Pos = me.Pos; S.Aim += MathX.WrapPi(me.Aim - S.Aim) * (S.Swings.Count > 0 && t - S.Swings[S.Swings.Count - 1].At < 0.3f ? 0.35f : 0.16f); S.Left = me.SacT / 3.9f; }
      Time.time += dt; Time.unscaledTime += dt; Time.deltaTime = Time.unscaledDeltaTime = dt; Time.frameCount++;
      set("camZoom", F("SACZOOM", "3")); cam = V2.Lerp(cam, home + new V2(20f, 16f) + (spirit ? (me.Pos - home) * F("SACFOLLOW", "0.62") : V2.Zero), 0.06f); set("camFocus", cam); set("tdLean", V2.Zero); set("aimLine", false); if (Environment.GetEnvironmentVariable("SACFX") == "0") set("fxOn", false);
      if (t >= from - 0.001f && i >= 0 && i % every == 0) { GpuRecord(name + "-" + n++.ToString("0000"), true, frame); steps.Add(Environment.GetEnvironmentVariable("SACLABEL") == "1" ? t.ToString("0.00", inv) : ""); } else { Graphics.Card = (m, x, y, z) => { }; frame(); Graphics.Card = null; }
      GL.Tris.Clear(); GUI.Log.Clear();
    }
    File.WriteAllLines(name + ".steps", steps); Console.Error.WriteLine("{0} frames, {1} kills, cast {2:0.00} dead {3:0.00} back {4:0.00}", n, S.Kills.Count, S.Cast, S.Dead, S.Back); Environment.Exit(0); return true;
  }
}

namespace Arena
{
    public class SacSwing { public float At, Ang; public V2 Pos; }
    public class SacKill { public float At; public V2 Pos; }
    /// What the game did, as the mockups draw it: when it was cast, when he died, when he came back; the swings and the kills.
    public class SacPlay
    {
        public string Look; public float Now, Cast = 99f, Dead = 99f, Back = 99f, Aim, Left = 1f, Face, LastAim; public V2 Body, Pos, Last, Vel;
        public readonly List<SacSwing> Swings = new List<SacSwing>(); public readonly List<SacKill> Kills = new List<SacKill>();
    }

    public partial class ArenaApp
    {
        internal static SacPlay Sac;
        static bool RqOn => Sac != null && Sac.Look != null;
        static float RqRite => Sac.Now - Sac.Cast;
        static float RqOut => Sac.Now - Sac.Dead;
        static float RqHome => Sac.Now - Sac.Back;
        const float RqDive = 0.2f, RqFly = 0.5f, RqRing = 58f;  // s the spirit takes back into the body; s a kill's blood takes to it; px: where the candles stand
        static readonly Rgba RqHot = new Rgba(1f, 0.45f, 0.3f), RqGold = new Rgba(1f, 0.78f, 0.42f), RqDark = new Rgba(0.07f, 0f, 0.014f);

        static float RqUp(float u) => KnUp(Mathf.Clamp01(u));
        static Vector3 Rq3(V2 p, float z) => new Vector3(p.X, p.Y, z);
        static V2 RqSpot(int i, float r, float turn = 0f) => Sac.Body + V2.FromAngle(-MathX.Pi / 2f + i * MathX.Tau / 10f + turn) * r;
        /// How long kill `i`'s blood has been home (under 0: not there yet).
        static float RqFed(int i) => i < Sac.Kills.Count ? Sac.Now - Sac.Kills[i].At - RqFly : -9f;
        static float RqFull() { float k = 0f; for (int i = 0; i < 10; i++) k += VbS(RqFed(i), 0f, 0.25f); return k / 10f; }
        static float RqFeed() { float a = 9f; for (int i = 0; i < Sac.Kills.Count; i++) if (RqFed(i) >= 0f) a = Mathf.Min(a, RqFed(i)); return a; }

        // --- His body: the rite, what's left behind, the coming back --------------------------------------------------------------------

        static readonly KtClip rqRiteB = new KtClip("h 0 12 6 30,.14 16 20 46,.26 20 22 54,.35 9 2 33,.44 8 3 32,.54 21 9 38,.7 13 8 62,1 11 7 63|l 0 11 -6 28,.14 12 -12 22,.3 9 -17 16,.44 9 -17 18,.54 0 -20 22,.7 -3 -21 16,1 2 -20 11|n 0 8,.14 -6,.26 -14,.35 30,.44 32,.54 -14,.7 -18,1 -8"
                + "|c 0 3,.24 9,1 11|w 0 0,.26 24,.35 -18,.44 -22,.54 16,.7 4|R .14 -12 8 0|L .14 9 -8 0|g 0 0,.3 .5,.38 1|e .3 0,.34 1,.72 1,.85 0|B .2 0 0,.4 0 -30,.58 0 30,1 0 26"),
            rqHangB = new KtClip("h 0 11 7 63,.16 7 20 40,.42 9 12 9|l 0 2 -20 11,.42 9 -12 9|n 0 -8,.14 -16,.42 42|c 0 11,.42 13|R 0 -12 8 0|L 0 9 -8 0|g 0 .6,.3 0|B 0 0 26,.42 0 -34"),
            rqBackB = new KtClip("h 0 9 12 9,.17 9 12 9,.24 -6 28 30,.34 -7 30 40,.56 -2 28 44,.85 12 6 30|l 0 9 -12 9,.17 9 -12 9,.24 -6 -28 30,.34 -7 -30 40,.56 -2 -28 44,.85 11 -6 28|n 0 42,.17 42,.24 -24,.36 -30,.56 -14,.85 8|c 0 13,.17 13,.3 4,.5 0,.85 3|u .17 0,.32 13,.5 11,.68 0"
                + "|R 0 -12 8 0,.2 -12 8 0,.34 -3 5 0|L 0 9 -8 0,.2 9 -8 0,.34 1 -5 0|g 0 0,.2 1,.6 1,.8 .4|B 0 0 -34,.17 0 -34,.25 0 34,.6 0 20,.8 0 0|e .2 1,.5 1,.65 0|E .2 1,.5 1,.65 0");

        /// HmTick, last: his body is the rite's (the hands, the lean, off the floor), over whatever his weapon would have.
        void RqPose(Player p, HmBody b, float[] v)
        {
            b.K.Heads = false;
            if (!RqOn || p.Id != game.MyId || RqRite < 0f || RqHome > 1.1f)
                return;
            KtClip c; float t;
            if (RqHome >= 0f) { c = rqBackB; t = RqHome; }
            else if (RqOut >= 0f) { c = rqHangB; t = RqOut; }
            else { c = rqRiteB; t = RqRite; }
            float over = RqHome >= 0f ? VbS(t, 0.85f, 1.1f) : 0f, into = RqHome < 0f && RqOut < 0f ? VbS(t, 0f, 0.07f) : 1f;
            for (int k = 0; k < KtN; k++) { float at = c.At(k, t, k == KtHand + 3 ? 0f : k >= KtFootR && k < KtCut ? v[k] : 0f); v[k] = Mathf.Lerp(Mathf.Lerp(v[k], at, into), v[k], over); }
            if (RqOut >= 0f && RqHome < 0f)  // (it hangs there, hardly moving)
            {
                float s = Mathf.Sin(Sac.Now * 1.7f); v[KtSide] += 2.2f * s; v[KtHand] += 1.2f * s; v[KtLeft] += 1.2f * s;
                float j = Mathf.Exp(-RqFeed() * 7f); v[KtLean] -= 11f * j;
            }
            b.K.Heads = over <= 0f; b.K.At = Sac.Now > 0f ? KtClock - 0.45f : b.K.At;
        }

        /// The body where it was left: the player's own model, its blood gone out of it.
        void RqLeft(Player p, float t)
        {
            int mode = pvMode; PvStand(Sac.Body, p.Def.BodyR); V2 was = p.Disp; float aim = p.Aim; p.Disp = Sac.Body; p.Aim = Sac.Face; drawingStatue = true;
            float k = RqFull(); mTintCol = new Rgba(0.42f, 0.34f, 0.35f).Mix(new Rgba(0.5f, 0.03f, 0.06f), k); mTintA = 0.5f * VbS(RqOut, 0f, 0.35f) * (1f - 0.55f * k);
            DrawPlayerModel(p, p.Def.BodyR, t, p.Def.Color); drawingStatue = false; mTintA = 0f; p.Disp = was; p.Aim = aim; pvMode = mode;
        }

        // --- Hooks -----------------------------------------------------------------------------------------------------------------------

        bool RqSpirit(Player p, float t) { if (!RqOn) return false; return true; }  // (drawn in RqSolids, over the arena's contents)

        void RqSolids(float t)
        {
            if (!RqOn || RqRite < 0f) return;
            var p = game.Me;
            if (RqOut >= 0f && RqHome < 0f) RqLeft(p, t);
            RqHeart(t);
            if (RqOut < 0f) return;
            V2 at = Sac.Pos; float aim = Sac.Aim, size = Mathf.Lerp(0.35f, 1f, VbSpring(RqOut / 0.34f)), low = 0f, a = 1f;
            if (RqHome >= 0f)
            {
                float u = RqHome / RqDive; if (u >= 1f) return; u = u * u; at = V2.Lerp(Sac.Last, Sac.Body, u); aim = (Sac.Body - Sac.Last).Length > 8f ? (Sac.Body - Sac.Last).Angle : Sac.LastAim; size = 1f - 0.55f * u; low = 18f * u;
            }
            RqFiend(at, aim, size, low, a, t);
        }

        void RqSwing(out int no, out float s, out int side) { no = Sac.Swings.Count - 1; s = no < 0 ? 9f : Sac.Now - Sac.Swings[no].At; side = (no & 1) == 0 ? 1 : -1; }
        /// How far round the aim a swing is, `s` s into it, to `side` first: all of the 150 degrees in a sixth of a second, a little more after it.
        static float RqRound(float s, int side) { float u = Mathf.Clamp01(s / 0.17f); u = 1f - (1f - u) * (1f - u) * (1f - 0.35f * u); return side * Mathf.Lerp(1.45f, -1.35f, u) - side * 0.28f * VbS(s, 0.14f, 0.34f); }

        // --- B: the Heartless ------------------------------------------------------------------------------------------------------------

        const float RqV = 1.6f;

        /// Where his heart is, and how big: torn out, held up, hung over him; home again at the end.
        Vector3 RqHeartAt(out float big)
        {
            float t = RqRite; big = 0f; var b = Sac.Body; V2 f = V2.FromAngle(Sac.Face);
            if (t < 0.4f) return Rq3(b, 30f);
            Vector3 over = Rq3(b + f * 2f, 74f + 2.5f * Mathf.Sin(Sac.Now * 2.2f)), hand = HmHand(game.Me, HmBodyOf(game.Me), 1, 3f) + new Vector3(0f, 0f, 2f);
            big = 7.5f * VbS(t, 0.4f, 0.5f) + 3f * VbS(t, 0.8f, 1f) + 6.5f * RqFull();
            if (RqOut < 0f) return hand;
            if (RqHome < 0f) return Vector3.Lerp(Rq3(b + V2.FromAngle(Sac.Face + 0.55f) * 15f, 70f), over, VbS(RqOut, 0f, 0.3f));
            float u = VbS(RqHome, RqDive * 0.9f, RqDive + 0.08f); big *= 1f - 0.75f * u; if (RqHome > RqDive + 0.08f) big = 0f; return Vector3.Lerp(over, Rq3(b + f * 6f, 34f), u);
        }

        static float RqBeat() { float u = Mathf.Repeat(Sac.Now * (1.5f + 0.6f * RqFull()), 1f); return Mathf.Exp(-9f * u) + 0.6f * Mathf.Exp(-11f * Mathf.Repeat(u - 0.22f, 1f)) + 1.2f * Mathf.Exp(-7f * RqFeed()); }

        void RqHeart(float t)
        {
            Vector3 h = RqHeartAt(out float big); if (big < 0.5f) return; float beat = RqBeat();
            MsHeartForm(77, VbXY(h), big * (1f + 0.09f * beat), h.z - big * 0.9f, new Rgba(0.82f, 0.05f, 0.10f).Mix(new Rgba(1f, 0.32f, 0.26f), 0.65f * RqFull()), 0.3f + 0.4f * beat, t, 1f);
        }

        void RqFiend(V2 at, float aim, float size, float low, float alpha, float t)
        {
            float u = RqV * size; int mode = pvMode; PvFloor(); RqSwing(out int no, out float s, out int side);
            if (MsThingBegin(FormThings + 0x310000, at, aim, u, VbHot, 84f, (int)(t * 60f) & 0xfffff, alpha, 0.7f * Mathf.Clamp01(1f - RqOut / 0.14f), low))
            {
                if (BmAb("RiteFiend"))
                {
                    V2 f = V2.FromAngle(aim); var vel = V3(Sac.Vel.Dot(f), Sac.Vel.Dot(new V2(-f.Y, f.X)), 0f) / 260f; float dive = RqHome >= 0f ? 1f : 0f;
                    float w = (1f - VbS(s, 0.3f, 0.6f)) * (1f - dive), phi = RqRound(s, side), fw = t * 8.5f, flap = Mathf.Sin(fw), born = 1f - VbS(RqOut, 0.1f, 0.5f);
                    bmRoot = BmBone.Root.Turn(V3(0f, 0f, 22f), 0.34f * vel.x + 1.0f * dive, 0f, -0.25f * vel.y, V3(0f, 0f, 9f - 2.2f * flap + 7f * born));
                    var body = bmRoot.Turn(V3(0f, 0f, 24f), 0.06f + 0.24f * w - 0.35f * born, 0.62f * phi * w, 0.10f * side * w); BmHang("body", body);
                    BmHang("head", body.Turn(V3(4f, 0f, 40f), -0.20f * vel.x - 0.16f * w + 0.3f * born - 0.5f * dive, -0.5f * phi * w + 0.10f * Mathf.Sin(t * 1.7f), 0.06f * Mathf.Sin(t * 2.3f)), 0.4f);
                    for (int k = -1; k <= 1; k += 2)
                    {
                        Vector3 sh = body.At(V3(1f, k * 12f, 37.6f)), rest = V3(14f + 1.5f * flap, k * 19f, 24f - 1.5f * flap), to; bool rakes = k == side;
                        if (rakes) { var d = V3(Mathf.Cos(phi), Mathf.Sin(phi), 0f); to = Vector3.Lerp(rest, V3(1f, 0f, 27f + 15f * side * phi / 1.45f * 0.5f + 4f) + d * 29f, w); }  // (from high on its own side, down and across)
                        else to = Vector3.Lerp(rest, V3(-9f, k * 27f, 33f), w);
                        to = Vector3.Lerp(to, V3(4f, k * 30f, 50f), born); if (dive > 0f) to = V3(8f, k * 7f, 15f); to = bmRoot.At(to);
                        AbReach("upper", "fore", 15f, 16f, sh, to, body.Way(V3(-0.6f, k * 0.7f, 0.5f)), k > 0, 1.25f, out BmBone end); bmHot = RqHot.WithAlpha(rakes ? 0.5f * w * Mathf.Clamp01(1f - s / 0.25f) : 0f); BmHang("claw", end, 0.3f, 1.12f); bmHot = default(Rgba);
                        float push = w * VbS(0.3f - s, 0f, 0.3f), up = Mathf.Lerp(0.30f + 0.55f * flap, 0.72f, push), sweep = Mathf.Lerp(0.30f + 0.10f * Mathf.Cos(fw) + 0.25f * vel.x, 0.10f, push), lag = -0.32f * Mathf.Cos(fw) * (1f - push), fold = 0.10f + 0.28f * Mathf.Max(0f, Mathf.Cos(fw));
                        up = Mathf.Lerp(up, 1.15f, born); fold = Mathf.Lerp(fold, 1.2f, born); if (dive > 0f) { up = 0.25f; sweep = 1.25f; fold = 0.25f; lag = 0f; }
                        AbWing(body, V3(-3.5f, 5f, 39f), k, 46f, up, sweep, lag, fold, -0.5f);
                    }
                }
                MsThingEnd();
            }
            FormDone(at, mode);
        }

        // --- On the floor ----------------------------------------------------------------------------------------------------------------

        void RqFloor()
        {
            if (!RqOn || RqRite < 0f) return;
            float gone = VbS(RqHome, 0.45f, 1.1f), a = 1f - gone; V2 o = Sac.Body; VbPlain(); vbT = RqRite; if (a <= 0f) return;
            if (RqOut >= 0f && RqHome < 0f) RqCord(o, Sac.Pos, a);
            RqSigilB(o, a);
            RqScratches();
            VbPlain();
        }

        /// A line cut in the floor: dark, its edges wet, hot down its middle while it's fresh.
        void RqCut(V2 p, V2 q, float w, float hot, float a) { Line(p, q, w * 2.1f, RqDark.WithAlpha(0.85f * a)); Line(p, q, w, VbMid.Mix(VbDeep, 0.25f).Mix(RqHot, hot).WithAlpha(a)); if (hot > 0.25f) Line(p, q, w * 0.35f, VbPale.WithAlpha(hot * a)); }
        void RqCutRing(V2 o, float r, float w, float k, float hot, float a, float start = -MathX.Pi / 2f) { int n = 64; for (int i = 0; i < n * k; i++) { float g = start + MathX.Tau * i / n, h = start + MathX.Tau * Mathf.Min(i + 1, n * k) / n; RqCut(o + V2.FromAngle(g) * r, o + V2.FromAngle(h) * r, w, Mathf.Clamp01(hot + 0.9f * Mathf.Clamp01(1f - (n * k - i) / 9f) * (k < 1f ? 1f : 0f)), a); } }

        /// The time left: a ring of fire that burns back from its end.
        void RqTime(V2 o, float r, float k, float a)
        {
            float left = k * (RqOut >= 0f ? Sac.Left : 1f); if (RqHome >= 0f || left <= 0f) return; int n = 72; Rgba c = left < 0.3f && RqOut > 0f ? RqGold : VbHot;
            RqCutRing(o, r, 1.1f, k, 0f, 0.8f * a); for (int i = 0; i < n * left; i++) { float g = -MathX.Pi / 2f + MathX.Tau * i / n, h = -MathX.Pi / 2f + MathX.Tau * Mathf.Min(i + 1, n * left) / n; Line(o + V2.FromAngle(g) * r, o + V2.FromAngle(h) * r, 3.4f, c.WithAlpha(0.95f * a)); Line(o + V2.FromAngle(g) * r, o + V2.FromAngle(h) * r, 1.3f, VbPale.WithAlpha(0.8f * a)); }
            V2 e = o + V2.FromAngle(-MathX.Pi / 2f + MathX.Tau * left) * r; GlowDisc(e, 17f, RqGold, 0.9f * a); Circle(e, 3.2f, VbPale.WithAlpha(a), 12);
        }

        static V2 RqRootAt(int i, float u) { float g = -MathX.Pi / 2f + (i + 0.5f * (1f - u) * (i % 2 == 0 ? 1f : -1f)) * MathX.Tau / 10f + 0.16f * Mathf.Sin(u * 7f + i * 2f); return Sac.Body + V2.FromAngle(g) * Mathf.Lerp(10f, 64f, u); }

        /// Ten veins grown out of him over the floor, one lit for each kill; they beat with the heart.
        void RqSigilB(V2 o, float a)
        {
            float t = RqRite, grow = RqUp((t - 0.3f) / 0.6f), beat = RqBeat(); GlowDisc(o, 105f, VbGlowC, (0.16f + 0.16f * beat) * a * Mathf.Clamp01(t / 0.3f)); VbPool(Rq3(o, 0f), 40f, 0.34f, 99f);
            for (int i = 0; i < 10; i++)
            {
                float fed = VbS(RqFed(i), 0f, 0.25f), fresh = Mathf.Exp(-4f * Mathf.Max(0f, RqFed(i))) * fed; int n = 10; if (grow <= 0f) break;
                for (int k = 0; k < n * grow; k++)
                {
                    float u0 = k / (float)n, u1 = Mathf.Min(grow, (k + 1f) / n), run = Mathf.Exp(-30f * Mathf.Pow(Mathf.Repeat(u0 - 1f + Sac.Now * 1.4f, 1f) - 0.5f, 2f)), w = (5.4f - 3.2f * u0) * (1f + 0.35f * fed + 0.5f * fresh); V2 p = RqRootAt(i, u0), q = RqRootAt(i, u1);
                    RqCut(p, q, w, Mathf.Clamp01(fed * (0.45f + 0.4f * run) + fresh + 0.18f * beat), a);
                    if (k == 4 || k == 7) { V2 d = (q - p).Normalized(); float s = (i + k) % 2 == 0 ? 1f : -1f; V2 x = new V2(-d.Y, d.X) * s; RqCut(q, q + d * 7f + x * 6f, w * 0.55f, 0.6f * fed, a); RqCut(q + d * 7f + x * 6f, q + d * 15f + x * 8f, w * 0.35f, 0.6f * fed, a); }
                }
                if (grow >= 1f) { V2 e = RqRootAt(i, 1f); Circle(e, 4.6f + 1.6f * fed, RqDark.WithAlpha(a), 14); Circle(e, 3.2f + 1.8f * fed, VbMid.Mix(VbDeep, 0.6f).Mix(RqGold, fed).WithAlpha(a), 14); if (fed > 0f) GlowDisc(e, 22f, RqGold, 0.55f * fed * a); }
            }
            RqTime(o, 80f, Mathf.Clamp01((t - 0.55f) / 0.4f), a);
        }

        /// The thread of blood from the body to its spirit.
        void RqCord(V2 from, V2 to, float a)
        {
            V2 d = to - from; float l = d.Length; if (l < 40f) return; V2 x = new V2(-d.Y, d.X) / l, was = from; int n = 26;
            for (int i = 1; i <= n; i++) { float u = i / (float)n, run = Mathf.Repeat(u * 3f + Sac.Now * 1.8f, 1f); V2 p = from + d * u + x * (Mathf.Sin(u * 11f - Sac.Now * 3f) * 7f * Mathf.Sin(MathX.Pi * u)); Line(was, p, 2.6f, RqDark.WithAlpha(0.5f * a)); Line(was, p, 1.1f + 1.6f * run * run, VbMid.Mix(VbHot, run * run).WithAlpha(0.75f * a)); was = p; }
        }

        /// What its claws leave in the floor.
        void RqScratches()
        {
            for (int k = 0; k < Sac.Swings.Count; k++)
            {
                var w = Sac.Swings[k]; float s = Sac.Now - w.At; if (s > 0.9f) continue; int side = (k & 1) == 0 ? 1 : -1; float a = 1f - VbS(s, 0.35f, 0.9f), a0 = RqRound(0.03f, side), a1 = RqRound(Mathf.Min(s, 0.16f), side);
                for (int j = 0; j < 3; j++) { V2 was = V2.Zero; for (int i = 0; i <= 12; i++) { float u = i / 12f, g = w.Ang + Mathf.Lerp(a0, a1, u); V2 p = w.Pos + V2.FromAngle(g) * (44f + 11f * j - 5f * Mathf.Abs(u - 0.5f)); if (i > 0) RqCut(was, p, 2.6f * Mathf.Sin(MathX.Pi * Mathf.Clamp01(u)), Mathf.Clamp01(1f - s / 0.4f), a); was = p; } }
            }
        }

        // --- In the air ------------------------------------------------------------------------------------------------------------------

        /// KtTrails: the world's pass (what covers), then the glow's (what shines).
        void RqDraw(bool glow)
        {
            if (!RqOn || RqRite < 0f) return;
            VbPlain(); float t = RqRite; V2 o = Sac.Body; vbT = t;
            RqAirB(o, t, glow);
            VbPlain();
            for (int i = 0; i < Sac.Swings.Count; i++) RqSlash(i, glow);
            for (int i = 0; i < Sac.Kills.Count; i++) RqKill(i, glow);
            if (RqHome >= 0f && RqHome < RqDive + 0.14f)  // the spirit, streaking home
            {
                float u = Mathf.Clamp01(RqHome / RqDive), b = u * u, c = Mathf.Max(0f, b - 0.55f) + (RqHome > RqDive ? (RqHome - RqDive) / 0.14f * (1f - Mathf.Max(0f, b - 0.55f)) : 0f); Vector3 p = Rq3(Sac.Last, 46f), q = Rq3(o, 42f), m = (p + q) * 0.5f + new Vector3(0f, 0f, 16f); EfAir();
                Func<float, Vector3> way = z => Vector3.Lerp(Vector3.Lerp(p, m, z), Vector3.Lerp(m, q, z), z);
                if (glow) for (int i = 0; i < 6; i++) VbPuff(way(Mathf.Lerp(c, b, i / 5f)), 26f, VbGlowC.WithAlpha(0.35f));
                else for (int j = 0; j < 3; j++) { int k = j; VbTube(z => way(Mathf.Lerp(c, b, z)) + new Vector3(0f, Mathf.Sin(z * 9f + k * 2.1f), Mathf.Cos(z * 9f + k * 2.1f)) * (11f * (1f - z)), z => (k == 0 ? 11f : 5f) * Mathf.Pow(z, 0.8f) + 0.3f, 18, 8, VbDeep, VbMid.Mix(VbHot, 0.3f)); }
                EfEnd();
            }
            VbPlain();
        }

        /// A swing: a torn sheet of blood behind the four claws, one over the other.
        void RqSlash(int k, bool glow)
        {
            var w = Sac.Swings[k]; float s = Sac.Now - w.At; if (s > 0.5f || RqHome >= 0f) return; int side = (k & 1) == 0 ? 1 : -1; bool last = k == Sac.Swings.Count - 1;
            vbT = s; V2 c = w.Pos + Sac.Vel * (last ? Mathf.Min(s, 0.17f) * 0.6f : 0f);
            Func<float, float, float, Vector3> at = (q, r, z) => { float g = w.Ang + RqRound(q, side); return Rq3(c + V2.FromAngle(g) * r, z); };
            for (int j = 0; j < 4; j++) { float r = 46f + 8f * j, z = 62f - 9f * j, lag = 0.007f * Mathf.Abs(j - 1.5f); VbSheet(q => at(q - lag, r - 5f, z - 26f * Mathf.Clamp01(q / 0.17f) + 5f), q => at(q - lag, r + 4f, z - 26f * Mathf.Clamp01(q / 0.17f)), 0.01f, 0.18f, 0.2f, glow); }
            if (!glow && s > 0.05f) { EfAir(); float a1 = w.Ang + RqRound(0.15f, side); for (int i = 0; i < 12; i++) { float born = 0.03f + 0.012f * i, age = s - born; if (age < 0f || age > 0.34f) continue; float g = w.Ang + RqRound(born, side); V2 d = V2.FromAngle(g), x = new V2(-d.Y, d.X) * -side; V2 p = c + d * (62f + 70f * age * VbRand(i)) + x * (210f * age * (0.5f + 0.5f * VbRand(i + 9))); VbBall(Rq3(p, 46f + 40f * age * VbRand(i + 3) - 210f * age * age), 1.4f + 2f * VbRand(i + 30), VbMid); } EfEnd(); }
        }

        /// A kill: it bursts, and all its blood runs to the body: into its candle, or along an artery into the heart.
        void RqKill(int i, bool glow)
        {
            var k = Sac.Kills[i]; float s = Sac.Now - k.At; if (s > 1.1f || i >= 10 && s > 0.6f) return; vbT = s; Vector3 a = Rq3(k.Pos, 24f);
            VbFlash(a, 34f, 0f, glow); if (!glow) ImHit(a, 15f, s, i * 7 + 3); 
            int n = Mathf.Min(i, 9); float lift = 46f + 22f * VbRand(i + 5); Vector3 b = RqHeartAt(out _), m = (a + b) * 0.5f + new Vector3(0f, 0f, lift); V2 x = (VbXY(b) - k.Pos); x = x.Length < 1f ? V2.Zero : new V2(-x.Y, x.X).Normalized(); m += Rq3(x * (40f * (VbRand(i + 2) - 0.5f)), 0f);
            Func<float, Vector3> way = u => Vector3.Lerp(Vector3.Lerp(a, m, u), Vector3.Lerp(m, b, u), u) + Rq3(x * (4f * Mathf.Sin(u * 14f - s * 16f) * Mathf.Sin(MathX.Pi * u)), 0f);
            float h = VbS(s, 0.02f, RqFly), l = VbS(s, RqFly * 0.8f, RqFly + 0.22f); if (h - l > 0.01f)
            {
                EfAir(); if (glow) { for (int j = 0; j < 7; j++) VbPuff(way(Mathf.Lerp(l, h, j / 6f)), 10f + (j == 6 ? 12f : 0f), (j == 6 ? RqGold : VbGlowC).WithAlpha(0.30f)); }
                else
                {
                    VbTube(u => way(Mathf.Lerp(l, h, u)), u => 0.5f + (2.4f + 2.6f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(u * 9.4f - s * 30f)), 3f)) * (1f - 0.3f * Mathf.Sin(u * 20f)), 22, 8, VbDeep, VbMid); VbBall(way(h), 6f, VbHot); VbBall(way(h) + new Vector3(0f, 0f, 2f), 3f, VbPale);
                    for (int j = 0; j < 9; j++) { float u = Mathf.Lerp(l, h, VbRand(j + i)); VbBall(way(u) + new Vector3(VbRand(j) - 0.5f, VbRand(j + 20) - 0.5f, VbRand(j + 40) - 0.5f) * 20f, 1.2f + 1.8f * VbRand(j + 60), VbMid); }
                }
                EfEnd();
            }
            if (i < 10 && s > RqFly) { vbT = s; VbFlash(b, 34f, RqFly, glow); }
        }

        /// Spirit and body, one again: the thorns burst, the blood goes up in a crown and comes down.
        void RqReturn(V2 o, float s, bool glow)
        {
            if (s < 0f || s > 1f) return; vbT = s; float big = 0.75f + 0.45f * RqFull(); VbFlash(Rq3(o, 46f), 92f * big, 0f, glow); VbRipple(Rq3(o, 0f), 150f * big, 0.01f, glow); VbCrown(Rq3(o, 0f), 50f * big, 44f * big, 0f, glow); VbPlain(); 
            for (int i = 0; i < 10; i++) BglJet(Rq3(o + V2.FromAngle(i * MathX.Tau / 10f) * 42f, 0f), Rq3(V2.FromAngle(i * MathX.Tau / 10f) * 46f, 0f), (46f + 44f * VbRand(i)) * big, 6f, 0.008f * i, 0.45f, glow);
            if (glow) return; SvSpray(Rq3(o, 40f), 0f, 6.3f, 230f, s, 30, 9, 3.2f);
        }

        void RqAirB(V2 o, float t, bool glow)
        {
            float home = RqHome; Vector3 h = RqHeartAt(out float big); var me = game.Me; float beat = RqBeat();
            if (t < 0.3f) { EfAir(); VbDraw(Rq3(o, 30f), 90f, Mathf.Clamp01(t / 0.3f), glow); EfEnd(); }
            vbT = t; VbFlash(Rq3(o + V2.FromAngle(Sac.Face) * 10f, 36f), 40f, 0.45f, glow); if (!glow && t > 0.45f && t < 1.4f) SvSpray(Rq3(o + V2.FromAngle(Sac.Face) * 9f, 38f), Sac.Face, 1.3f, 190f, t - 0.45f, 18, 7, 2.6f);
            if (big > 0.5f)
            {
                EfAir(); Vector3 chest = Rq3(o + V2.FromAngle(Sac.Face) * (RqOut > 0.3f ? 12f : 6f), RqOut > 0.3f ? 26f : 32f); float full = RqFull();
                if (glow) { EfPuff(VbXY(h), h.z, big * (2.6f + 0.5f * beat), VbGlowC.Mix(RqGold, 0.6f * full).WithAlpha(0.4f + 0.25f * full)); }
                else
                {
                    for (int j = 0; j < 3; j++) { int q = j; float away = 1f - VbS(home, 0f, 0.1f); if (away > 0.05f) VbTube(u => Vector3.Lerp(chest, h - new Vector3(0f, 0f, big * 0.3f), u) + Rq3(V2.FromAngle(q * 2.1f + u * 5f + Sac.Now * 0.8f) * (6.5f * Mathf.Sin(MathX.Pi * u)), 0f), u => (1.5f + 1.5f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(u * 7f + Sac.Now * 9f + q)), 4f)) * away, 15, 6, VbDeep, VbMid.Mix(VbHot, 0.25f * full)); }  // (still tied to him)
                    if (RqOut > 0f) for (int j = 0; j < 4; j++) { int q = j; float grow = RqUp((RqOut - 0.03f * j) / 0.35f) * (1f - VbS(home, 0.1f, 0.24f)); if (grow < 0.05f) continue; V2 foot = o + V2.FromAngle(Sac.Face + 0.8f + q * MathX.Tau / 4f) * 32f; Vector3 top = h + Rq3(V2.FromAngle(Sac.Face + 0.8f + q * MathX.Tau / 4f) * (big * 0.55f), -big * 0.2f); VbTube(u => { float v = u * grow; Vector3 p = Vector3.Lerp(Rq3(foot, 0f), top, v); return p + Rq3((foot - o).Normalized() * (15f * Mathf.Sin(MathX.Pi * v) + 2f * Mathf.Sin(v * 13f + q)), 0f); }, u => (3.4f - 2.2f * u) * (1f + 0.3f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(u * 8f - Sac.Now * 7f + q)), 4f)), 18, 7, VbDeep, VbMid.Mix(VbHot, 0.2f * full)); }  // (rooted: a cage of veins that holds it over him)
                }
                EfEnd();
            }
            if (RqOut >= -0.16f && RqOut < 0.6f)  // the blood that goes up out of him and opens into wings
            {
                EfAir(); float u0 = RqOut + 0.16f, hi = 120f * RqUp(u0 / 0.2f), thin = 1f - VbS(RqOut, 0.1f, 0.45f); if (!glow) for (int j = 0; j < 5; j++) { int q = j; VbTube(u => Rq3(o + V2.FromAngle(q * 1.26f + u * 3.4f - u0 * 11f) * (20f - 9f * u), hi * u), u => (8f - 5f * u) * thin + 0.1f, 20, 8, VbDeep, VbMid); } else for (int j = 0; j < 5; j++) VbPuff(Rq3(o, hi * j / 5f), 24f * thin, VbGlowC.WithAlpha(0.3f)); EfEnd();
            }
            if (RqOut >= 0f) { vbT = RqOut; VbFlash(Rq3(o, 74f), 76f, 0f, glow); VbRipple(Rq3(o, 0f), 120f, 0f, glow); VbCrown(Rq3(o, 0f), 40f, 36f, 0f, glow); VbPlain(); }
            if (home >= RqDive)
            {
                RqReturn(o, home - RqDive - 0.06f, glow); float s = home - RqDive - 0.06f, open = VbSpring(s / 0.2f), fall = VbS(s, 0.34f, 0.7f); if (s > 0f && fall < 1f)  // its wings, on his own back a moment, then only blood
                {
                    EfAir(); V2 f = V2.FromAngle(me.Aim), x = new V2(-f.Y, f.X); for (int w = -1; w <= 1; w += 2) for (int j = 0; j < 5; j++)
                    {
                        int q = j; float g = 1.15f - 0.42f * q, l = (78f - 7f * q) * open; V2 sd = x * w; Vector3 root = Rq3(o - f * 7f + sd * 5f, 46f), d = Rq3(sd * Mathf.Cos(g) - f * (0.35f + 0.1f * q), Mathf.Sin(g));
                        Func<float, Vector3> way = u => root + d * (l * u) + new Vector3(0f, 0f, 12f * Mathf.Sin(MathX.Pi * u) - 70f * fall * u * u); if (glow) VbPuff(way(0.6f), 18f * (1f - fall), VbGlowC.WithAlpha(0.22f)); else { VbTube(way, u => (4.6f * (1f - 0.85f * u)) * (1f - fall) + 0.1f, 14, 6, VbDeep, VbMid); for (int i = 1; i < 5; i++) VbTube(u => way(i / 5f) + new Vector3(0f, 0f, -16f * u * (1f + fall)) - Rq3(f * (6f * u), 0f), u => 2.6f * (1f - u) * (1f - fall) + 0.1f, 4, 5, VbDeep, VbMid); }
                    }
                    EfEnd();
                }
            }
        }
    }
}
