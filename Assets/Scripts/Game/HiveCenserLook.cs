using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Hive Censer's look (Core/HiveCenser.cs): Golden Swarm, today's glowing gold specks stood up in 3D (Docs/HiveCenserRework.md).
    /// Drawing only: every screen flies its own insects from what the host sends (the swarms, each pourer's pour point, Hive Call), so
    /// they match the swarms the host hurts and shells with. One speck stands for HvPer insects.
    ///   - the pour: specks and gold dust stream out of the swung censer to the cursor, go on with the flick of it, and after a moment
    ///     join their owner's nearest swarm;
    ///   - a swarm (HvCloud): three tilted rings of specks on its way; on a body, a whirl from the feet to over the head, its light and
    ///     streaks circling on the floor, small bites flashing on an enemy; a faint dashed ring (Game.ChitinR) where chitin builds;
    ///   - a speck (HvBug): a hot head on a curved tail, in the glow pass (additive); plain ones with Visual effects off;
    ///   - chitin (Player.ChitinHp): twelve gold plates standing round the body, light running round them, a flash where a hit lands;
    ///   - Hive Call (FxKind.HiveCall, HvCall): its owner's specks spiral in, climb into one small sun, which drops HvLand s after the
    ///     press and bursts in a ring of gold. Only for show: the swarms go where the host has them, and the specks are back on them.
    /// The body's moves (the pour's wide eights, the leap and throw) are SummonerMoves.cs's. The view from above (retired) shows plain
    /// specks, flat plates and a ring.
    public partial class ArenaApp
    {
        static readonly Rgba HvSun = new Rgba(1f, 0.76f, 0.24f), HvPale = new Rgba(1f, 0.95f, 0.74f), HvEdge = new Rgba(1f, 0.82f, 0.36f);
        static readonly Rgba HvHot = new Rgba(1f, 0.84f, 0.42f), HvDeep = new Rgba(0.85f, 0.36f, 0.02f), HvGlowMid = new Rgba(1f, 0.66f, 0.1f), HvFace = new Rgba(0.86f, 0.52f, 0.08f);
        static readonly Rgba HvSlowInk = new Rgba(0.4f, 0.64f, 1f);
        const int HvMost = 1300, HvTail = 8;      // specks on this screen; points kept of where each was
        const float HvLand = 0.82f, HvShown = 2f; // s from Hive Call to the sun's landing; to the last of it
        const float HvFly = 0.34f, HvAloft = 24f; // s from the censer to the cursor; how high the pour ends

        float HvPer => fxReduced ? 3f : 1.5f;  // the host's insects a speck stands for

        sealed class HvBug
        {
            public int Owner, Swarm, Seed;  // Swarm: the swarm's id, 0 while on its own
            public Vector3 P, V, Way, From;
            public float Age, Fly, Settle, Dying, Size;  // Fly: 0-1 on the way from the censer, -1 after; Dying: s, -1 while it lives
            public readonly Vector3[] Was = new Vector3[HvTail];
            public int Kept;
        }

        /// One of the host's swarms, as it's drawn.
        sealed class HvCloud
        {
            public HiveSwarm S;
            public Vector3 C;
            public int On, Target;
            public bool Foe, Ally;
            public float WrapT, Fill, R = 18f;  // s on what it wraps; how full it is (0-1); that body's radius
        }

        sealed class HvStream { public float On, Owed; public V2 Was, Flick; }
        sealed class HvCall { public Effect Fx; public int Owner; public V2 At; public float T; }
        sealed class HvShell { public float Was, Struck = -9f; public V2 From = new V2(1f, 0f); }

        readonly List<HvBug> hvBugs = new List<HvBug>();
        readonly Stack<HvBug> hvFree = new Stack<HvBug>();
        readonly Dictionary<int, HvCloud> hvClouds = new Dictionary<int, HvCloud>();
        readonly Dictionary<int, HvStream> hvStreams = new Dictionary<int, HvStream>();  // by player
        readonly Dictionary<int, HvShell> hvShells = new Dictionary<int, HvShell>();     // by player
        readonly List<HvCall> hvCalls = new List<HvCall>();
        readonly List<int> hvGone = new List<int>();
        readonly Dictionary<int, int> hvLoose = new Dictionary<int, int>();  // by player: specks not on a swarm
        readonly System.Random hvRng = new System.Random(4242);
        Game hvGame;
        float hvLastT = -1f, hvClock, hvStep;
        int hvSeed;

        float HvRnd(float a, float b) => a + (float)hvRng.NextDouble() * (b - a);
        static Vector3 HvWay(float a, float z = 0f) => new Vector3(Mathf.Cos(a), Mathf.Sin(a), z);
        static float HvBack(float u) { u = Mathf.Clamp01(u) - 1f; return 1f + u * u * (2.9f * u + 1.9f); }
        static float HvTallOf(float r) => 30f + 1.33f * r;  // how high a whirl stands on a body

        /// The censer's head, where it hangs off the staff.
        Vector3 HvHead(Player p)
        {
            if (!SmHas(p))
                return Orb3(p.Disp + V2.FromAngle(p.Aim) * 20f, 30f);
            var v = SmBodyOf(p).K.Now;
            Vector3 at = KtV(v, KtHand) + KtWay(v[KtBlade], v[KtBlade + 1]) * 17f;
            at.z -= 9f;
            return KtAt(v, p.Disp, p.Aim, HeroUnit(p), at);
        }

        HvCall HvCallOf(int owner)
        {
            for (int i = hvCalls.Count - 1; i >= 0; i--)
                if (hvCalls[i].Owner == owner)
                    return hvCalls[i];
            return null;
        }

        HvBug HvNew(int owner, Vector3 at)
        {
            var b = hvFree.Count > 0 ? hvFree.Pop() : new HvBug();
            b.Owner = owner; b.Swarm = 0; b.Seed = hvSeed = (hvSeed + 1) % 100000;
            b.P = b.From = at; b.V = Vector3.zero; b.Way = new Vector3(1f, 0f, 0f);
            b.Age = 0f; b.Fly = -1f; b.Dying = -1f; b.Kept = 0;
            b.Settle = HvRnd(0.2f, 0.45f); b.Size = HvRnd(0.85f, 1.2f);
            hvBugs.Add(b);
            return b;
        }

        void HvDropAt(int i)  // (the last one takes its place)
        {
            hvFree.Push(hvBugs[i]);
            hvBugs[i] = hvBugs[hvBugs.Count - 1];
            hvBugs.RemoveAt(hvBugs.Count - 1);
        }

        // ---- where they fly

        /// Once a frame (DrawHiveFloor): the pour, the calls, and every speck to where its swarm's shape wants it.
        void UpdateHiveLook()
        {
            if (hvGame != game)
            {
                foreach (var b in hvBugs)
                    hvFree.Push(b);
                hvBugs.Clear(); hvClouds.Clear(); hvStreams.Clear(); hvShells.Clear(); hvCalls.Clear();
                hvGame = game;
                hvLastT = game.AnimT;
            }
            float dt = Mathf.Clamp(game.AnimT - hvLastT, 0f, 0.05f);
            hvLastT = game.AnimT;
            if (dt <= 0f)
                return;
            hvClock += dt;
            HvSeeCalls(dt);
            HvSeeClouds(dt);
            foreach (var p in game.Players.Values)
                HvPourOut(p, dt);
            hvStep += dt;
            bool keep = hvStep >= 1f / 60f;  // (the tails are as long at any frame rate)
            if (keep)
                hvStep = Mathf.Min(hvStep - 1f / 60f, 1f / 60f);
            hvLoose.Clear();
            for (int i = 0; i < hvBugs.Count; i++)
                if (!HvMove(hvBugs[i], dt, keep))
                    HvDropAt(i--);
            // As many on each as the host counts: the extra go, the missing (a screen that joined late) come.
            foreach (var w in hvClouds.Values)
            {
                int want = Mathf.RoundToInt(w.S.N / HvPer), more = w.On - want;
                if (more > 4)
                {
                    foreach (var b in hvBugs)
                        if (b.Swarm == w.S.Id && b.Dying < 0f)
                        {
                            b.Dying = 0f;
                            if (--more <= 0)
                                break;
                        }
                    continue;
                }
                hvLoose.TryGetValue(w.S.Owner, out int loose);
                for (int k = w.On + loose + 8; k < want && hvBugs.Count < HvMost; k++)
                {
                    var b = HvNew(w.S.Owner, w.C + HvWay(HvRnd(0f, MathX.Tau)) * HvRnd(0f, w.S.WrapR) + new Vector3(0f, 0f, HvRnd(2f, 30f)));
                    b.Swarm = w.S.Id;
                }
            }
        }

        void HvSeeCalls(float dt)
        {
            for (int i = hvCalls.Count - 1; i >= 0; i--)
            {
                var c = hvCalls[i];
                float was = c.T;
                c.T += dt;
                var me = game.Me;
                if (was < HvLand && c.T >= HvLand && me != null)
                    Shake(0.2f * Mathf.Clamp01(1.3f - me.Pos.DistanceTo(c.At) / 600f));
                if (c.T > HvShown && !game.Effects.Contains(c.Fx))
                    hvCalls.RemoveAt(i);
            }
            foreach (var fx in game.Effects)
            {
                if (fx.Kind != FxKind.HiveCall)
                    continue;
                bool seen = false;
                foreach (var c in hvCalls)
                    seen |= c.Fx == fx;
                if (!seen)
                    hvCalls.Add(new HvCall { Fx = fx, Owner = Mathf.RoundToInt(fx.Pos2.X), At = fx.Pos, T = Mathf.Min(fx.T, 0.2f) });
            }
        }

        void HvSeeClouds(float dt)
        {
            foreach (var w in hvClouds.Values)
                w.S = null;
            foreach (var s in game.Swarms)
            {
                if (!hvClouds.TryGetValue(s.Id, out var w))
                    hvClouds[s.Id] = w = new HvCloud { C = Orb3(s.Disp, HvAloft) };
                w.S = s;
                w.On = 0;
                w.Foe = w.Ally = false;
                V2 at = s.Disp;
                if (s.Wrapping && s.Kind == Game.HiveFoe && game.Enemies.TryGetValue(s.TargetId, out var e))
                {
                    w.Foe = true; at = e.Disp; w.R = e.Radius;
                }
                else if (s.Wrapping && s.Kind == Game.HiveAlly && game.Players.TryGetValue(s.TargetId, out var q))
                {
                    w.Ally = true; at = q.Disp; w.R = q.Def.BodyR;
                }
                bool on = w.Foe || w.Ally;
                if (on && w.Target != s.TargetId)
                {
                    w.Target = s.TargetId;
                    w.WrapT = 0f;
                }
                w.WrapT = on ? w.WrapT + dt : Mathf.Max(0f, w.WrapT - 3f * dt);
                w.Fill = Mathf.Lerp(w.Fill, Mathf.Clamp01(s.N / Game.HiveFull), 1f - Mathf.Exp(-4f * dt));
                w.C = Vector3.Lerp(w.C, Orb3(at, on ? 0f : HvAloft + 2f), 1f - Mathf.Exp(-(on ? 12f : 20f) * dt));
            }
            hvGone.Clear();
            foreach (var kv in hvClouds)
                if (kv.Value.S == null)
                    hvGone.Add(kv.Key);
            foreach (int id in hvGone)
                hvClouds.Remove(id);
        }

        /// Specks out of a pourer's censer, carried on by the flick of their cursor.
        void HvPourOut(Player p, float dt)
        {
            bool pour = p.HiveOn && !p.Downed && p.Weapon.Id == WeaponId.HiveCenser;
            if (!hvStreams.TryGetValue(p.Id, out var s))
            {
                if (!pour)
                    return;
                hvStreams[p.Id] = s = new HvStream { Was = p.HivePourDisp };
            }
            s.On = Mathf.MoveTowards(s.On, pour ? 1f : 0f, dt * 7f);
            V2 at = p.HivePourDisp;
            if (pour)
            {
                V2 flick = (at - s.Was) * (1f / dt);
                float fast = flick.Length;
                if (fast > 260f)
                    flick = flick * (260f / fast);
                s.Flick = s.On < 0.3f ? V2.Zero : s.Flick * 0.7f + flick * 0.3f;
                s.Owed = Mathf.Min(s.Owed + game.HivePourOf(p) / HvPer * dt, 12f);
                Vector3 head = HvHead(p);
                while (s.Owed >= 1f)
                {
                    s.Owed -= 1f;
                    if (hvBugs.Count < HvMost)
                        HvNew(p.Id, head).Fly = 0f;
                }
            }
            s.Was = at;
        }

        /// One speck, one frame. False: it's done.
        bool HvMove(HvBug b, float dt, bool keep)
        {
            float t = hvClock;
            b.Age += dt;
            if (b.Dying >= 0f && (b.Dying += dt) > 0.5f || b.Age > Game.HiveLife + 0.6f)
                return false;
            if (keep)
            {
                for (int q = HvTail - 1; q > 0; q--)
                    b.Was[q] = b.Was[q - 1];
                b.Was[0] = b.P;
                b.Kept = Mathf.Min(b.Kept + 1, HvTail);
            }
            HvCloud w = null;
            if (b.Swarm != 0 && !hvClouds.TryGetValue(b.Swarm, out w))
                b.Swarm = 0;  // (its swarm is gone)
            var call = HvCallOf(b.Owner);
            float ct = call != null ? call.T : 99f;
            if (b.Fly >= 0f)  // on its way out of the censer
            {
                b.Fly += dt / HvFly;
                Vector3 was = b.P;
                hvStreams.TryGetValue(b.Owner, out var s);
                V2 to = s != null ? s.Was : OrbXY(b.From);
                b.P = HvPath(b.From, Orb3(to, HvAloft), Mathf.Min(1f, b.Fly), b.Seed, t);
                b.V = (b.P - was) / dt;
                if (b.Fly >= 1f)
                {
                    b.Fly = -1f;
                    b.Age = 0.05f;
                    V2 flick = s != null ? s.Flick : V2.Zero;
                    b.V = new Vector3(flick.X, flick.Y, 0f) * HvRnd(0.15f, 0.4f) + HvWay(HvRnd(0f, MathX.Tau)) * HvRnd(14f, 80f) + new Vector3(0f, 0f, HvRnd(-10f, 40f));
                }
            }
            else if (ct > 0.02f && ct < HvLand + 0.1f)  // Hive Call has them all
            {
                float k;
                Vector3 to = HvRise(b, call, out k);
                HvPull(b, to, k * (0.3f + 3.2f * OrbLin(ct, 0f, 0.3f)), dt);
                if (ct > HvLand - 0.02f)  // thrown out flat, all round
                    b.V = HvWay(OrbRnd(b.Seed) * MathX.Tau) * HvRnd(560f, 760f) + new Vector3(0f, 0f, HvRnd(-240f, 60f));
            }
            else if (w == null)
            {
                b.V = b.V * Mathf.Exp(-Game.HiveDrag * dt) + new Vector3(Mathf.Sin(b.Seed + t * 9f), Mathf.Cos(b.Seed * 1.7f + t * 8f), 0.6f * Mathf.Sin(b.Seed * 2.3f + t * 7f)) * (90f * dt);
                b.P += b.V * dt;
                if (b.Age > b.Settle && b.Dying < 0f)
                {
                    float near = b.Age > b.Settle + 1f ? 1e9f : Game.HiveJoinR;
                    foreach (var x in hvClouds.Values)
                    {
                        float d = x.S.Owner != b.Owner ? 1e9f : OrbXY(x.C).DistanceTo(OrbXY(b.P));
                        if (d < near) { near = d; b.Swarm = x.S.Id; }
                    }
                    if (b.Swarm == 0 && b.Age > b.Settle + 1.6f)
                        b.Dying = 0f;  // (no swarm came of it on this screen)
                }
            }
            else
            {
                float k = w.Foe || w.Ally ? 130f : 100f;
                if (ct > HvLand && ct < HvLand + 0.9f)  // back from the burst
                    k *= OrbSoft(ct, HvLand + 0.05f, HvLand + 0.9f);
                HvPull(b, HvSpot(w, b, t), k, dt);
            }
            if (b.Dying < 0f)
            {
                if (w != null)
                    w.On++;
                else
                {
                    hvLoose.TryGetValue(b.Owner, out int n);
                    hvLoose[b.Owner] = n + 1;
                }
            }
            b.P.z = Mathf.Max(1f, b.P.z);
            if (b.V.sqrMagnitude > 60f)
                b.Way = Vector3.Lerp(b.Way, b.V.normalized, 1f - Mathf.Exp(-18f * dt)).normalized;
            return true;
        }

        /// A spring to `to`, a little loose, in small steps so a stiff one holds at a low frame rate.
        static void HvPull(HvBug b, Vector3 to, float k, float dt)
        {
            const int steps = 4;
            float c = 1.5f * Mathf.Sqrt(Mathf.Max(1f, k)), d = dt / steps;
            for (int q = 0; q < steps; q++)
            {
                b.V += ((to - b.P) * k - b.V * c) * d;
                b.P += b.V * d;
            }
        }

        /// The way from the censer to the cursor: one high curve, each speck turning round it on its own.
        static Vector3 HvPath(Vector3 a, Vector3 b, float u, int seed, float t)
        {
            Vector3 d = b - a, f = new Vector3(d.x, d.y, 0f).normalized, s = new Vector3(-f.y, f.x, 0f);
            float len = d.magnitude, turn = OrbRnd(seed) * MathX.Tau + u * 6f - t * 4f, v = 1f - u;
            Vector3 p = a + f * (len * 0.32f), q = b - f * (len * 0.3f);
            p.z += 24f; q.z += 30f;
            float r = (3f + 12f * u) * Mathf.Sqrt(OrbRnd(seed + 9)) + 2f;
            Vector3 at = a * (v * v * v) + p * (3f * v * v * u) + q * (3f * v * u * u) + b * (u * u * u);
            at += s * (r * Mathf.Cos(turn) + 5f * Mathf.Sin(MathX.Pi * u) * Mathf.Sin(u * 7f - t * 9f));
            at.z += r * 0.8f * Mathf.Sin(turn);
            return at;
        }

        /// Where a speck of a swarm belongs: on one of three tilted rings on its way, in a whirl from the feet to over the head on a body.
        static Vector3 HvSpot(HvCloud w, HvBug b, float t)
        {
            float a = OrbRnd(b.Seed) * MathX.Tau, h2 = OrbRnd(b.Seed + 91), h3 = OrbRnd(b.Seed + 211), way = b.Seed % 9 == 0 ? -1f : 1f;
            if (!w.Foe && !w.Ally)
            {
                int ring = b.Seed % 3;
                float R = (w.S.WrapR * 0.8f + 4f) * (0.5f + 0.55f * Mathf.Sqrt(h2)), an = a + t * way * (3.4f + 1.4f * h3);
                float tip = ring == 0 ? 0.12f : ring == 1 ? 0.62f : -0.5f, turn = ring * 2.1f + t * 0.7f;
                Vector3 y = new Vector3(-Mathf.Sin(turn) * Mathf.Cos(tip), Mathf.Cos(turn) * Mathf.Cos(tip), Mathf.Sin(tip));
                return w.C + HvWay(turn) * (Mathf.Cos(an) * R) + y * (Mathf.Sin(an) * R) + new Vector3(0f, 0f, 4f * (h3 - 0.5f) + 1.5f * Mathf.Sin(t * 13f + a));
            }
            float z = Mathf.Pow(h2, 1.15f), r = (w.R + 7f + 15f * h3 * h3 + 9f * (1f - z) * (1f - z)) * (w.Ally ? 1.25f : 1f), at = a + t * way * (4.2f + 2.6f * z) + z * 4f;
            return new Vector3(w.C.x, w.C.y, 3f + HvTallOf(w.R) * z + 2.5f * Mathf.Sin(t * 6f + a)) + HvWay(at) * (r + 2f * Mathf.Sin(t * 12.5f + h3 * 9f));
        }

        /// Where a speck flies while Hive Call has it: in on a wide flat spiral, up a column, into the small sun, and down with it.
        static Vector3 HvRise(HvBug b, HvCall c, out float k)
        {
            float ct = c.T, a = OrbRnd(b.Seed) * MathX.Tau, h2 = OrbRnd(b.Seed + 91), h3 = OrbRnd(b.Seed + 211);
            float u = OrbSoft(ct, 0.05f, 0.5f), q = OrbSoft(ct, 0.42f, 0.72f);
            float R = Mathf.Lerp(Mathf.Lerp(95f + 30f * h3, 20f + 24f * h3, u), 4f + 11f * h3, q);
            float z = Mathf.Lerp(Mathf.Lerp(8f, 12f + 95f * h2, u), 96f + 22f * (h2 - 0.5f), q);
            z = Mathf.Lerp(z, 20f, HvFall(ct));
            k = 190f + 700f * OrbSoft(ct, 0.5f, 0.68f);
            return new Vector3(c.At.X, c.At.Y, z) + HvWay(a + ct * (7f + 9f * ct)) * R;
        }

        static float HvFall(float ct) { float u = OrbLin(ct, 0.72f, HvLand); return u * u; }

        /// How much of it there is: in at its birth, out with its age or its swarm.
        static float HvAlpha(HvBug b) =>
            Mathf.Min(1f, b.Age * 8f + (b.Fly >= 0f ? 0.3f : 0f)) * Mathf.Clamp01((Game.HiveLife + 0.5f - b.Age) / 0.9f) * (b.Dying >= 0f ? 1f - b.Dying / 0.5f : 1f);

        // ---- the floor: the refill rings, each swarm's light, your reach (and the specks' update)

        void DrawHiveFloor(float t)
        {
            UpdateHiveLook();
            foreach (var w in hvClouds.Values)
            {
                V2 at = OrbXY(w.C);
                EfBegin(at);
                EfDown();
                for (int i = 0; i < 24; i++)
                    Arc(at, Game.ChitinR, 1.2f, HvSun.WithAlpha(0.06f + 0.08f * w.Fill), 2, MathX.Tau * i / 24f + hvClock * 0.15f, MathX.Tau / 24f * 0.55f);
                if (Ef3D)
                    HvPool(at, w, hvClock);
                EfUp();
                EfEnd();
            }
            var me = game.Me;
            if (me != null && !me.Downed && me.Weapon.Id == WeaponId.HiveCenser)
            {
                const int dashes = 64;
                for (int i = 0; i < dashes; i++)
                    Arc(me.Disp, Game.HiveReach, 1f, Game.HiveGold.WithAlpha(0.08f), 2, MathX.Tau * i / dashes, MathX.Tau / dashes / 3f);
            }
        }

        /// The light a swarm throws on the floor, and the streaks that circle in it.
        void HvPool(V2 at, HvCloud w, float t)
        {
            float f = 0.35f + 0.65f * w.Fill, on = 0.5f + 0.5f * OrbSoft(w.WrapT, 0f, 0.4f), R = Mathf.Max(30f, w.S.WrapR) * 1.25f;
            FanGradient(at, 34f, new Rgba(0f, 0f, 0f, 0.34f * (0.4f + 0.6f * w.Fill)), new Rgba(0f, 0f, 0f, 0f), 24);
            FanGradient(at, R * 1.5f, HvSun.WithAlpha(0.42f * f), HvSun.WithAlpha(0f), 36);
            const int n = 14;
            for (int i = 0; i < 6; i++)
            {
                float r = R * (0.52f + 0.11f * i), a = i * 2.4f + t * (5.5f - 0.45f * i), sw = 1.5f + 0.6f * OrbRnd(i + w.S.Id);
                V2 was = at + V2.FromAngle(a) * r;
                for (int k = 1; k <= n; k++)
                {
                    V2 now = at + V2.FromAngle(a + sw * k / n) * r;
                    Line(was, now, 0.5f + 1.7f * k / n, HvSun.WithAlpha(0.85f * k / n * f * on));
                    was = now;
                }
            }
        }

        // ---- over the enemies

        void DrawHiveOver(float t)
        {
            if (!Ef3D)
            {
                foreach (var b in hvBugs)
                    FillRect(b.P.x - 0.9f, b.P.y - 0.9f, 1.8f, 1.8f, HvSun.WithAlpha(0.9f * HvAlpha(b)));
                return;
            }
            foreach (var p in game.Players.Values)
                if (hvStreams.TryGetValue(p.Id, out var s) && s.On > 0.01f)
                    HvDrawStream(p, s, hvClock);
            foreach (var w in hvClouds.Values)
                if (w.Foe)
                    HvBites(w, hvClock);
            if (!fxOn)
                HvSpecks();
            foreach (var c in hvCalls)
                if (c.T < HvShown)
                    HvDrawCall(c, hvClock);
        }

        /// The dusty light the specks ride from the censer to the cursor.
        void HvDrawStream(Player p, HvStream s, float t)
        {
            Vector3 a = HvHead(p), b = Orb3(s.Was, HvAloft);
            for (int i = 0; i < 13; i++)
            {
                float u = (i + MathX.Fmod(t * 2.4f, 1f)) / 13f;
                Vector3 at = (HvPath(a, b, u, 0, t) + HvPath(a, b, u, 1, t)) * 0.5f;
                EfPuff(OrbXY(at), at.z, 8f + 9f * u, HvSun.WithAlpha(0.13f * s.On * Mathf.Min(1f, 5f * u) * (1f - 0.5f * u)));
            }
            EfPuff(OrbXY(a), a.z, 11f, HvSun.WithAlpha(0.55f * s.On));
        }

        /// Small flashes on an enemy, where they bite.
        void HvBites(HvCloud w, float t)
        {
            var call = HvCallOf(w.S.Owner);
            float on = w.Fill * OrbSoft(w.WrapT, 0f, 0.25f) * (call != null && call.T < 1.6f ? 1f - OrbSoft(call.T, 0.05f, 0.35f) : 1f);
            if (on <= 0.01f)
                return;
            for (int i = 0; i < 5; i++)
            {
                float beat = t * 3.1f + OrbRnd(i * 7 + w.S.Id), q = beat - Mathf.Floor(beat);
                int n = Mathf.FloorToInt(beat) % 9973;
                if (q > 0.4f)
                    continue;
                Vector3 at = new Vector3(w.C.x, w.C.y, 8f + 0.7f * HvTallOf(w.R) * OrbRnd(n * 5 + i)) + HvWay(OrbRnd(n * 13 + i) * MathX.Tau) * (w.R * 0.9f);
                EfPuff(OrbXY(at), at.z, 9f * (1f - q), HvPale.WithAlpha(0.8f * on * (1f - q / 0.4f)));
            }
        }

        // ---- the glow pass

        void DrawHiveGlow()
        {
            if (!Ef3D)
                return;
            HvSpecks();
            foreach (var p in game.Players.Values)  // dust on the pour, finer than the insects
            {
                if (!hvStreams.TryGetValue(p.Id, out var s) || s.On <= 0.01f)
                    continue;
                float t = hvClock;
                Vector3 a = HvHead(p), b = Orb3(s.Was, HvAloft);
                for (int i = 0; i < (fxReduced ? 30 : 70); i++)
                {
                    float u = MathX.Fmod(OrbRnd(i + 300) + t * (1.5f + OrbRnd(i + 9)), 1f);
                    Vector3 now = HvPath(a, b, u, i * 5 + 900, t), was = HvPath(a, b, Mathf.Max(0f, u - 0.035f), i * 5 + 900, t - 0.01f);
                    EfStick(was, now, 0.2f, 1.1f, HvSun.WithAlpha(0f), HvPale.WithAlpha(0.6f * s.On * (1f - 0.5f * u)));
                }
                for (int i = 0; i < 2; i++)
                {
                    float u = MathX.Fmod(t * 2f + i * 0.5f, 1f);
                    EfPuff(s.Was, HvAloft, 10f + 26f * u, HvSun.WithAlpha(0.2f * (1f - u) * s.On));
                }
            }
        }

        /// The specks: each a hot head on a curved tail. The tail is one strip, and a speck one group, so a full screen of them stays cheap.
        void HvSpecks()
        {
            float t = hvClock;
            int most = hvBugs.Count > 900 ? 4 : hvBugs.Count > 600 ? 5 : 6;
            foreach (var b in hvBugs)
            {
                float a = HvAlpha(b);
                if (a <= 0.03f || b.Kept < 2 || PvOffScreen(b.P.x - 30f, b.P.y - 30f, 0f, b.P.x + 30f, b.P.y + 30f, b.P.z + 10f, 0.05f))
                    continue;
                var call = HvCallOf(b.Owner);
                bool rush = call != null && call.T < HvLand + 0.5f;
                float h = OrbRnd(b.Seed + 17), blink = 0.72f + 0.28f * Mathf.Sin(t * 24f + b.Seed * 2f), size = (1.5f + 1.3f * h * h) * b.Size;
                a *= 0.5f + 0.4f * h;
                if (rush)  // (so many in one place: each gives less)
                    a *= 1f - 0.5f * OrbSoft(call.T, 0.15f, 0.5f) * (1f - OrbSoft(call.T, HvLand, HvLand + 0.12f));
                Rgba col = h > 0.88f ? new Rgba(1f, 0.86f, 0.45f) : HvGlowMid.Mix(HvDeep, 0.7f * (1f - h));
                EfSolidAt(OrbXY(b.P));
                int n = Mathf.Min(b.Kept, rush ? most + 2 : most);
                Vector3 from = b.P, p = EfCam(from), side = Vector3.zero;
                Color ink = EfInk(col.WithAlpha(0.62f * a));
                for (int i = 0; i < n; i++)
                {
                    Vector3 q = EfCam(b.Was[i]), d = p - q;
                    if (d.sqrMagnitude > 2500f)
                        break;
                    float l = Mathf.Sqrt(d.x * d.x + d.y * d.y), u = 1f - (i + 1f) / n;
                    if (l > 0.02f)
                        side = new Vector3(-d.y / l, d.x / l, 0f);
                    Color next = EfInk(col.WithAlpha(0.62f * a * u * u));
                    Vector3 hp = side * (0.5f * (size * 0.85f * (u + 1f / n) + 0.15f)), hq = side * (0.5f * (size * 0.85f * u + 0.15f));
                    EfQuadCam(p + hp, q + hq, q - hq, p - hp, ink, next, next, ink);
                    p = q;
                    ink = next;
                }
                Vector3 way = b.Way * size, half = EfAcross(way) * (size * 0.525f), mid = EfCam(b.P);
                Color hot = EfInk(HvHot.WithAlpha(0.85f * a * blink)), low = EfInk(col.WithAlpha(0.3f * a)), tip = EfInk(HvPale.WithAlpha(a * blink));
                EfTriCam(EfCam(b.P - way), mid + half, mid - half, low, hot, hot);
                EfTriCam(EfCam(b.P + way * 0.9f), mid + half, mid - half, tip, hot, hot);
                EfSolidDone();
                if (b.Seed % 6 == 0)
                    EfPuff(OrbXY(b.P), b.P.z, 5.5f * b.Size, new Rgba(1f, 0.6f, 0.1f, 0.3f * a * blink));
            }
        }

        // ---- chitin, round each player

        void DrawChitin(Player p, float t)
        {
            if (!hvShells.TryGetValue(p.Id, out var shell))
            {
                if (p.ChitinHp <= 0f)
                    return;
                hvShells[p.Id] = shell = new HvShell();
            }
            if (shell.Was - p.ChitinHp > 1.5f && !p.Downed)  // a hit, not the wear
            {
                shell.Struck = hvClock;
                shell.From = HvFacing(p);
            }
            shell.Was = p.ChitinHp;
            float f = p.ChitinHp / Game.ChitinMax;
            if (f <= 0.01f || p.Downed || LaunchHides(p))
                return;
            t = hvClock;
            V2 c = p.Disp;
            float R = p.Def.BodyR;
            if (Ef3D)
            {
                EfEnd();
                EfBegin(c);
                EfDown();
                FanGradient(c, R + 24f, HvSun.WithAlpha(0.16f + 0.3f * f), HvSun.WithAlpha(0f), 32);
                EfUp();
                EfEnd();
                HvPlates(c, R + 10f, f, t, t - shell.Struck);
                HvStruck(new Vector3(c.X + shell.From.X * (R + 12f), c.Y + shell.From.Y * (R + 12f), 22f), shell.From, t - shell.Struck);
                EfBegin(c, 2f);
                EfDown();
            }
            else
                for (int k = 0; k < Mathf.CeilToInt(f * 12f); k++)
                    Arc(c, R + 7f, 3.2f, Game.ChitinGold.WithAlpha(0.35f + 0.55f * f), 6, k / 12f * MathX.Tau + t * 0.4f, MathX.Tau / 12f * 0.78f);
            const float bw = 34f;
            V2 bar = c + new V2(-bw / 2f, R + 15f);
            FillRect(bar.X, bar.Y, bw, 3.4f, new Rgba(0f, 0f, 0f, 0.7f));
            FillRect(bar.X, bar.Y, bw * f, 3.4f, Game.HiveGold);
            if (Ef3D)
            {
                EfUp();
                EfEnd();
                EfZone(p.Disp);  // (as WorldRenderer.cs has it)
            }
        }

        /// The way a hit most likely came from: the nearest enemy, or ahead.
        V2 HvFacing(Player p)
        {
            V2 way = V2.FromAngle(p.Aim);
            float near = 700f;
            foreach (var e in game.Enemies.Values)
            {
                float d = e.Disp.DistanceTo(p.Disp);
                if (d < near && d > 1f)
                {
                    near = d;
                    way = (e.Disp - p.Disp) * (1f / d);
                }
            }
            return way;
        }

        /// Twelve plates of gold standing round a body, as many as there is chitin for, lit edges, light and specks running round them.
        void HvPlates(V2 c, float R, float f, float t, float struck)
        {
            const float tall = 25f;
            float full = f * 12f, hit = Mathf.Clamp01(1f - struck / 0.25f);
            for (int k = 0; k < 12; k++)
            {
                float on = HvBack(OrbLin(full, k, k + 0.9f));
                if (on <= 0.01f)
                    continue;
                float a0 = k * MathX.Tau / 12f + t * 0.4f, sw = MathX.Tau / 12f * 0.8f * Mathf.Min(1f, on), top = 1f + tall * on, band = 1f + 0.62f * tall * on;
                float run = Mathf.Pow(Mathf.Max(0f, Mathf.Cos((a0 - t * 2.6f) * 0.5f)), 24f), pop = k < 11 ? 1f - OrbSoft(full, k + 0.9f, k + 1.8f) : 0f;
                Rgba face = HvFace.Mix(new Rgba(1f, 0.85f, 0.45f), Mathf.Min(1f, 0.15f * (k % 2) + 0.7f * run + 0.9f * hit + 0.5f * pop));
                Rgba edge = HvEdge.Mix(Rgba.White, 0.8f * Mathf.Max(run, hit)), soft = edge.WithAlpha(0.6f);
                EfPlate(c, R, 2f, a0, sw, 1f, top, face.WithAlpha(0.8f + 0.2f * hit), new Rgba(1f, 0.84f, 0.4f), 3);
                for (int j = 0; j < 3; j++)
                {
                    float e0 = a0 + sw * j / 3f, e1 = a0 + sw * (j + 1) / 3f;
                    EfStick(HvEdgeAt(c, R + 1.4f, e0, top), HvEdgeAt(c, R + 1.4f, e1, top), 2.2f, 2.2f, edge, edge);
                    EfStick(HvEdgeAt(c, R + 2.4f, e0, band), HvEdgeAt(c, R + 2.4f, e1, band), 1f, 1f, soft, soft);
                }
                EfStick(HvEdgeAt(c, R + 1.4f, a0, 1f), HvEdgeAt(c, R + 1.4f, a0, top), 1.3f, 1.3f, edge.WithAlpha(0.8f), edge);
                EfStick(HvEdgeAt(c, R + 1.4f, a0 + sw, 1f), HvEdgeAt(c, R + 1.4f, a0 + sw, top), 1.3f, 1.3f, edge.WithAlpha(0.8f), edge);
                EfPuff(c + V2.FromAngle(a0 + sw * 0.5f) * (R + 2f), top, 8f, HvSun.WithAlpha(0.25f + 0.5f * Mathf.Max(run, pop)));
            }
            for (int k = 0; k < 18f * f; k++)  // crawling on the shell
            {
                float way = k % 2 == 1 ? 1f : -1f, an = k * 2.39f + t * (way > 0f ? 1.9f : -1.4f), z = 4f + 30f * OrbRnd(k) + 3f * Mathf.Sin(t * 3f + k);
                EfStick(HvEdgeAt(c, R + 4f, an - 0.35f * way, z), HvEdgeAt(c, R + 4f, an, z), 0.3f, 1.9f, HvSun.WithAlpha(0f), HvPale);
            }
        }

        static Vector3 HvEdgeAt(V2 c, float r, float a, float z) => new Vector3(c.X + Mathf.Cos(a) * r, c.Y + Mathf.Sin(a) * r, z);

        /// A hit the shell took.
        void HvStruck(Vector3 at, V2 way, float age)
        {
            if (age >= 0.4f)
                return;
            NdPop(at, 17f, age * 0.6f, HvSun);
            HvSpray(at, new Vector3(way.X * 0.8f, way.Y * 0.8f, 0.4f), 1.2f, age, 0.4f, 12, 120f, 300f, 2.8f, HvSun.Mix(Rgba.White, 0.4f), HvSun, 31);
        }

        /// Sparks thrown from `at`: a cone `open` wide round `way`, falling.
        void HvSpray(Vector3 at, Vector3 way, float open, float age, float life, int n, float speed, float fall, float wide, Rgba hot, Rgba cold, int seed)
        {
            if (age < 0f || age > life)
                return;
            for (int i = 0; i < n; i++)
            {
                float h = OrbRnd(seed + i * 3), l = life * (0.55f + 0.45f * OrbRnd(seed + i * 5));
                if (age > l)
                    continue;
                Vector3 d = (way + HvWay(i * 2.4f + seed) * (open * (0.3f + h)) + new Vector3(0f, 0f, 0.5f * open * OrbRnd(seed + i * 7))).normalized * (speed * (0.4f + 0.7f * OrbRnd(seed + i * 11)));
                float left = 1f - age / l;
                EfStick(HvThrown(at, d, fall, life, Mathf.Max(0f, age - 0.04f)), HvThrown(at, d, fall, life, age), 0.3f, wide * (0.5f + 0.6f * h) * (0.35f + 0.65f * left),
                    cold.WithAlpha(0f), hot.Mix(cold, 1f - left).WithAlpha(Mathf.Min(1f, 2f * left)));
            }
        }

        static Vector3 HvThrown(Vector3 at, Vector3 d, float fall, float life, float t)
        {
            Vector3 p = at + d * (t * (1f - 0.25f * t / life));
            p.z = Mathf.Max(0.8f, p.z - 0.5f * fall * t * t);
            return p;
        }

        // ---- Hive Call

        /// In the view from above: a ring easing out at the spot (WorldEffects). In the 3D view HvDrawCall has it, which goes on after the effect.
        void DrawHiveCallFx(Effect fx)
        {
            float k = Mathf.Clamp01(fx.T / Mathf.Max(0.05f, fx.Dur));
            if (!Ef3D && k < 1f)
                Arc(fx.Pos, fx.Radius * (0.2f + k), 1.5f, Game.HiveGold.WithAlpha(1f - k), 40);
        }

        void HvDrawCall(HvCall c, float t)
        {
            V2 at = c.At;
            float ct = c.T, h = ct - HvLand, grow = OrbSoft(ct, 0.05f, 0.5f);
            if (h < 0f)  // the mark, drawing in
            {
                float k = OrbSoft(ct, 0f, 0.3f), r = 74f - 20f * OrbLin(ct, 0f, HvLand);
                EfBegin(at);
                EfDown();
                FanGradient(at, 62f, new Rgba(0f, 0f, 0f, 0.5f * OrbSoft(ct, 0.2f, HvLand)), new Rgba(0f, 0f, 0f, 0f), 34);
                Arc(at, r, 2.2f, HvSun.WithAlpha(0.85f * k), 48);
                for (int i = 0; i < 6; i++)
                {
                    V2 d = V2.FromAngle(i * MathX.Tau / 6f + ct * 2f);
                    Line(at + d * (r + 6f), at + d * (r - 6f), 3f, HvSun.WithAlpha(k));
                }
                EfUp();
                EfEnd();
            }
            if (h < 0.05f)
            {
                EfBegin(at);
                EfDown();
                FanGradient(at, 130f, HvSun.WithAlpha(0.4f * grow), HvSun.WithAlpha(0f), 40);
                for (int arm = 0; arm < 5; arm++)  // light drawn in over the floor
                    for (int i = 1; i < 9; i++)
                    {
                        float v = i / 9f, r = 112f * (1f - v) + 8f, a = arm * MathX.Tau / 5f + v * 2.6f + ct * 8f;
                        Line(at + V2.FromAngle(a) * r, at + V2.FromAngle(a + 2.6f / 9f) * (r - 112f / 9f), 1f + 3.4f * v, HvSun.Mix(HvPale, v).WithAlpha(0.8f * grow * v));
                    }
                EfUp();
                EfEnd();
                HvDrawSun(at, ct, t);
            }
            HvBurstRing(at, h, 126f, Rgba.White);
            HvBurstRing(at, h - 0.1f, 96f, HvPale);
            if (h < 0f || h > 1.1f)
                return;
            float fade = 1f - OrbSoft(h, 0.35f, 1.1f), e = OrbEase(h, 0f, 0.4f);
            EfBegin(at);
            EfDown();
            FanGradient(at, 126f, HvSun.WithAlpha(0.75f * fade), HvSun.WithAlpha(0f), 44);
            for (int i = 0; i < 24; i++)
            {
                V2 d = V2.FromAngle(i * MathX.Tau / 24f + 0.13f * (i % 2));
                float l = (i % 2 == 0 ? 120f : 82f) * e;
                Line(at + d * (l * 0.25f), at + d * l, 3.6f * fade, HvPale.Mix(HvSun, 0.4f).WithAlpha(0.85f * fade));
            }
            Arc(at, 60f + 50f * e, 1.8f, HvPale.WithAlpha(0.8f * fade), 52);
            EfUp();
            EfEnd();
            HvSpray(Orb3(at, 16f), new Vector3(0f, 0f, 1f), 1.5f, h, 1.05f, fxReduced ? 40 : 90, 340f, 470f, 3f, Rgba.White.Mix(HvPale, 0.5f), HvSun, 21);
            for (int i = 0; i < 40; i++)  // gold dust coming down after
            {
                float l = OrbLin(h, 0.15f + 0.3f * OrbRnd(i), 1.1f);
                Vector3 p = new Vector3(at.X, at.Y, 90f * (1f - l) * OrbRnd(i + 3) + 2f) + HvWay(i * 2.4f + l) * (25f + 90f * OrbRnd(i + 8));
                EfStick(p + new Vector3(0f, 0f, 5f), p, 0.2f, 1.6f, HvSun.WithAlpha(0f), HvPale.WithAlpha(fade * Mathf.Max(0f, Mathf.Sin(t * 14f + i))));
            }
        }

        /// The small sun they make: lit over the spot, then dropped on it.
        void HvDrawSun(V2 at, float ct, float t)
        {
            float q = OrbSoft(ct, 0.42f, 0.72f), z = 96f - 76f * HvFall(ct), r = 15f * q;
            if (r < 0.5f)
                return;
            Vector3 s = new Vector3(at.X, at.Y, z);
            EfPuff(at, z, r * 3f, HvSun.WithAlpha(0.45f * q));
            EfPuff(at, z, r * 1.7f, HvHot.WithAlpha(0.6f * q));
            for (int i = 0; i < 14; i++)
            {
                Vector3 d = OrbFace(i * MathX.Tau / 14f + t * 2.5f);
                EfStick(s + d * (r * 0.8f), s + d * (r * (1.5f + 0.9f * Mathf.Abs(Mathf.Sin(t * 19f + i * 2f)))), 3.4f * q, 0.2f, HvPale, HvSun.WithAlpha(0f));
            }
            EfBall(at, z, r, new Rgba(1f, 0.88f, 0.5f), 18);
            if (ct > 0.72f)
                EfStick(s + new Vector3(0f, 0f, 62f), s, 2f, r * 1.7f, HvSun.WithAlpha(0f), HvPale.WithAlpha(0.8f));
        }

        void HvBurstRing(V2 at, float h, float R, Rgba hot)
        {
            if (h < 0f || h > 0.6f)
                return;
            float e = OrbEase(h, 0f, 0.42f), f = 1f - OrbLin(h, 0f, 0.5f);
            EfWave(at, R * e, 34f * f + 3f, HvSun.WithAlpha(0.8f * f), 52);
            EfWave(at, R * 0.7f * e, 48f * f, hot.WithAlpha(0.6f * f), 44);
            EfBegin(at);
            EfDown();
            Arc(at, R * e, 7f * f + 1f, hot.WithAlpha(f), 56);
            EfUp();
            EfEnd();
            if (h < 0.1f)
                EfPuff(at, 16f, 62f * (1f - 4f * h), hot.WithAlpha(0.95f * (1f - h / 0.1f)));
        }

        // ---- HUD: "SLOWED" under each wrapped enemy

        void DrawHiveHud()
        {
            foreach (var s in game.Swarms)
            {
                Enemy e;
                if (!s.Wrapping || s.Kind != Game.HiveFoe || !game.Enemies.TryGetValue(s.TargetId, out e))
                    continue;
                V2 at = ToUi(e.Disp + new V2(0f, e.Radius + 10f));
                var r = new Rect(at.X - 60f, at.Y - 8f, 120f, 16f);
                Ui.Label(r, "SLOWED", 11, HvSlowInk.ToColor().WithAlpha(0.9f), TextAnchor.MiddleCenter, true);
            }
        }
    }
}
