using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The DPS Hemomancer's Needle Swarm (Core/NeedleSwarm.cs; the looks picked from Docs/NeedleSwarmRework.md): every needle is flown on each screen from what
    /// the host sends (Player.NsCount, FlockT, NsFlock, FxKind.NeedleSwarm). Each frame a move only says where each needle should be (NsSpot), and springs
    /// take it there, so one shape pours into the next: the ring round you, the flock after your cursor (Murmuration), the cage and its two blows (Iron Maiden).
    /// The body's moves are HemoClips.cs's (HmHold.Swarm, HmMove.IronMaiden), the sounds SpellWeaponSoundBank.cs's. From above it's drawn flat.
    public partial class ArenaApp
    {
        static readonly Rgba NsRed = new Rgba(0.84f, 0.05f, 0.14f), NsHot = new Rgba(1f, 0.3f, 0.36f), NsPale = new Rgba(1f, 0.82f, 0.82f), NsDark = new Rgba(0.34f, 0.01f, 0.05f), NsBlack = new Rgba(0.1f, 0f, 0.015f);

        struct NsNeedle { public Vector3 P, V, D, Was; public float S, Hot, A, Born; public bool On; }

        /// Where a needle should be: P, pointing along D as far as Aim says (else the way it flies), K how hard it's drawn there, Hold how nailed to it; S its size, Hot how lit.
        struct NsTo
        {
            public Vector3 P, D;
            public float K, Aim, Hold, S, Hot;
            public NsTo(Vector3 p, Vector3 d, float k, float aim, float hold, float s, float hot) { P = p; D = d; K = k; Aim = aim; Hold = hold; S = s; Hot = hot; }

            public static NsTo Mix(NsTo a, NsTo b, float u) => u <= 0f ? a : u >= 1f ? b : new NsTo(Vector3.Lerp(a.P, b.P, u), Vector3.Lerp(a.D, b.D, u),
                Mathf.Lerp(a.K, b.K, u), Mathf.Lerp(a.Aim, b.Aim, u), Mathf.Lerp(a.Hold, b.Hold, u), Mathf.Lerp(a.S, b.S, u), Mathf.Lerp(a.Hot, b.Hot, u));
        }

        struct NsPast { public Vector3 At; public float T; }

        sealed class NsSwarm
        {
            public NsNeedle[] N = new NsNeedle[0];
            public int Up, Next;                              // how many are flying; where to look for a free place
            public float Fill, Over, FallAt = -1f;            // siphoned in; too many since; when it fell apart
            public bool Out;
            public float OutAt = -9f, HomeAt = -9f, FlockT;   // the flock: when it left, when it was called home, its own clock
            public Vector3 Lead;
            public readonly List<NsPast> Path = new List<NsPast>();  // where its head has been
            public Effect Cage;
        }
        readonly Dictionary<int, NsSwarm> nsSwarms = new Dictionary<int, NsSwarm>();
        readonly List<int> nsGone = new List<int>();
        Game nsGame;
        float nsClock = -1f;

        const float NsTail = 0.21f, NsFallTime = 0.8f;  // s the flock's last needle is behind its head; s a dropped swarm lies there

        static float NsRnd(int i) => Hash01(i * 7 + 3);
        static Vector3 NsDir(float az, float el) => new Vector3(Mathf.Cos(az) * Mathf.Cos(el), Mathf.Sin(az) * Mathf.Cos(el), Mathf.Sin(el));
        static bool NsAway(int i) => i % 4 != 3;  // (Game.FlockShare of them fly out)

        // --- Flown ----------------------------------------------------------------------------------------------------------------

        /// Once a frame (Juice.cs), before the bodies.
        void SwarmTick()
        {
            if (nsGame != game)
            {
                nsGame = game;
                nsSwarms.Clear();
                nsClock = -1f;
            }
            float now = juiceClock, dt = nsClock < 0f ? 0f : Mathf.Clamp(now - nsClock, 0f, 0.05f);
            nsClock = now;
            foreach (var p in game.Players.Values)
                if (p.Weapon != null && p.Weapon.Id == WeaponId.NeedleSwarm && !p.Downed && p.NsCount > 0 && !nsSwarms.ContainsKey(p.Id))
                    nsSwarms[p.Id] = new NsSwarm();
            nsGone.Clear();
            foreach (var kv in nsSwarms)
                if (!game.Players.TryGetValue(kv.Key, out var p) || !NsFollow(p, kv.Value, now, dt))
                    nsGone.Add(kv.Key);
            foreach (int id in nsGone)
                nsSwarms.Remove(id);
        }

        /// False once there's nothing left of it.
        bool NsFollow(Player p, NsSwarm s, float now, float dt)
        {
            bool has = p.Weapon != null && p.Weapon.Id == WeaponId.NeedleSwarm && !p.Downed;
            if (!has)
            {
                if (s.FallAt < 0f)
                    s.FallAt = now;
                NsFall(s, now - s.FallAt, dt);
                return now - s.FallAt < NsFallTime;
            }
            bool first = s.N.Length == 0 || s.FallAt >= 0f;
            if (s.FallAt >= 0f)
            {
                s.N = new NsNeedle[0];
                s.Up = 0;
                s.FallAt = -1f;
            }
            int most = Mathf.Max(game.NsMax(p), p.NsCount);
            if (s.N.Length < most)
                System.Array.Resize(ref s.N, most);

            s.Cage = null;
            foreach (var fx in FxOf(FxKind.NeedleSwarm))
                if (fx.Kind == FxKind.NeedleSwarm && (int)fx.Pos2.X == p.Id && (int)fx.Pos2.Y == Game.NsFxMaiden)
                    s.Cage = fx;
            NsLead(p, s, now, dt, first);

            // as many as the host says: siphoned in one after the other, out of you
            s.Fill = s.Up < p.NsCount ? s.Fill + 48f * dt : 0f;
            while (s.Up < p.NsCount && (first || s.Fill >= 1f))
            {
                s.Fill -= 1f;
                NsAdd(p, s, now, first);
            }
            s.Over = s.Up > p.NsCount ? s.Over + dt : 0f;
            if (s.Over > 0.15f)
                for (int i = s.N.Length - 1; i >= 0 && s.Up > p.NsCount; i--)
                    if (s.N[i].On)
                    {
                        s.N[i].On = false;
                        s.Up--;
                    }
            if (dt <= 0f && !first)
                return true;

            int sub = Mathf.Max(1, Mathf.CeilToInt(dt * 240f));
            float h = dt / sub, turn = 1f - Mathf.Exp(-26f * dt);
            for (int i = 0; i < s.N.Length; i++)
            {
                if (!s.N[i].On)
                    continue;
                var n = s.N[i];
                var to = NsSpot(p, s, i, now);
                float age = now - n.Born, k = to.K * Mathf.Clamp01(0.2f + 1.6f * age), c = 2f * Mathf.Sqrt(k) * 0.82f;
                if (first)
                {
                    n.P = to.P;
                    n.D = to.D.normalized;
                    n.Was = to.P;
                }
                for (int q = 0; q < sub; q++)
                {
                    n.V += ((to.P - n.P) * k - n.V * c) * h;
                    n.P += n.V * h;
                }
                if (to.Hold > 0f && dt > 0f)
                {
                    n.P = Vector3.Lerp(n.P, to.P, to.Hold);
                    n.V = Vector3.Lerp(n.V, HmCap((to.P - n.Was) / dt, 2600f), to.Hold);
                }
                float v = n.V.magnitude;
                Vector3 want = to.D.normalized * to.Aim + (v > 15f ? n.V / v : n.D) * (1f - to.Aim);
                if (want.sqrMagnitude > 1e-4f)
                    n.D = Vector3.Lerp(n.D, want.normalized, to.Hold > 0.5f ? 1f : turn).normalized;
                if (n.D.sqrMagnitude < 0.5f)
                    n.D = want.sqrMagnitude > 1e-4f ? want.normalized : new Vector3(1f, 0f, 0f);
                n.S = to.S;
                n.Hot = Mathf.Clamp01(Mathf.Max(to.Hot, 1f - age / 0.35f));
                n.A = Mathf.Min(1f, age * 9f);
                n.Was = to.P;
                n.P.z = Mathf.Max(0.6f, n.P.z);
                s.N[i] = n;
            }
            return true;
        }

        void NsAdd(Player p, NsSwarm s, float now, bool first)
        {
            for (int k = 0; k < s.N.Length; k++)
            {
                int i = (s.Next + k) % s.N.Length;
                if (s.N[i].On)
                    continue;
                s.Next = i + 1;
                s.Up++;
                Vector3 way = i % 3 == 0 ? OrbFace(i * 2.4f) : NsDir(i * 2.4f, 0.5f);
                s.N[i] = new NsNeedle { On = true, Born = first ? now - 9f : now, P = Orb3(p.Disp, 24f) + way * 3f, D = way, V = way * 120f, Was = Orb3(p.Disp, 24f) };
                return;
            }
        }

        /// Put away, or you're down: they drop where they are.
        static void NsFall(NsSwarm s, float age, float dt)
        {
            for (int i = 0; i < s.N.Length; i++)
            {
                var n = s.N[i];
                if (!n.On)
                    continue;
                if (n.P.z > 0.7f)
                {
                    n.V = n.V * (1f - Mathf.Min(1f, 2f * dt)) + new Vector3(0f, 0f, -520f * dt);
                    n.P += n.V * dt;
                }
                if (n.P.z <= 0.7f)
                {
                    n.P.z = 0.7f;
                    n.D.z *= 0.2f;
                }
                n.A = 1f - OrbLin(age, 0.35f, NsFallTime);
                n.Hot = 0f;
                s.N[i] = n;
            }
        }

        /// The flock's head: where the host has it, low as it goes through them and high as it turns.
        void NsLead(Player p, NsSwarm s, float now, float dt, bool first)
        {
            bool out_ = p.FlockT > 0f && s.Cage == null;
            Vector3 home = Orb3(p.Disp, 26f);
            if (first)
                s.Lead = home;
            if (out_ != s.Out)
            {
                s.Out = out_;
                if (out_)
                {
                    s.OutAt = now;
                    s.FlockT = p.FlockT;
                    s.Lead = home;
                    s.Path.Clear();
                }
                else
                    s.HomeAt = now;
            }
            if (out_)
            {
                s.FlockT = Mathf.Abs(s.FlockT + dt - p.FlockT) > 0.1f ? p.FlockT : s.FlockT + dt;  // (a guest hears of it only now and then)
                float up = Mathf.Sin(MathX.Tau * s.FlockT / Game.FlockLap);
                s.Lead = Vector3.Lerp(s.Lead, Orb3(p.NsFlock, 20f + 44f * up * up), 1f - Mathf.Exp(-55f * dt));
            }
            else
                s.Lead = Vector3.Lerp(s.Lead, home, 1f - Mathf.Exp(-7f * dt));
            s.Path.Add(new NsPast { At = s.Lead, T = now });
            while (s.Path.Count > 2 && now - s.Path[1].T > NsTail + 0.05f)
                s.Path.RemoveAt(0);
        }

        static Vector3 NsLeadAt(NsSwarm s, float t)
        {
            var q = s.Path;
            for (int i = q.Count - 1; i > 0; i--)
                if (q[i - 1].T <= t)
                    return Vector3.Lerp(q[i - 1].At, q[i].At, OrbLin(t, q[i - 1].T, Mathf.Max(q[i - 1].T + 1e-4f, q[i].T)));
            return q.Count > 0 ? q[0].At : s.Lead;
        }

        NsTo NsSpot(Player p, NsSwarm s, int i, float now)
        {
            var ring = NsRing(p, i, now);
            if (NsAway(i))
            {
                float when = NsRnd(i + 3), on = s.Out ? OrbSoft(now - s.OutAt, 0.05f * when, 0.07f + 0.12f * when) : s.HomeAt > s.OutAt ? 1f - OrbSoft(now - s.HomeAt, 0.15f * when, 0.24f + 0.2f * when) : 0f;
                if (on > 0f)
                    ring = NsTo.Mix(ring, NsFlocking(s, i, now), on);
            }
            return s.Cage != null ? NsCaged(ring, s.Cage, i, s.N.Length) : ring;
        }

        /// Round you: each in a lane of its own, rising and falling.
        static NsTo NsRing(Player p, int i, float t)
        {
            float r = 24f + 50f * (NsRnd(i) + NsRnd(i + 211) + NsRnd(i + 431)) / 3f, w = 2.4f * Mathf.Sqrt(48f / r) * (0.88f + 0.24f * NsRnd(i + 617)), a = NsRnd(i + 809) * MathX.Tau + t * w;
            V2 d = V2.FromAngle(a) * (r + 5f * Mathf.Sin(t * 1.7f + i));
            return new NsTo(Orb3(p.Disp + d, 20f + 12f * (NsRnd(i + 1013) - 0.5f) + 7f * Mathf.Sin(a + t * 0.8f + i * 0.01f)), new Vector3(-d.Y, d.X, 0f), 62f, 0.2f, 0f, 1.2f, 0f);
        }

        /// Murmuration: streaming after the head, each winding round the way it went, packed tighter the faster it goes.
        static NsTo NsFlocking(NsSwarm s, int i, float t)
        {
            float lag = NsTail * Mathf.Pow(NsRnd(i + 3), 1.3f), at = t - lag;
            Vector3 c = NsLeadAt(s, at), v = NsLeadAt(s, at + 0.02f) - NsLeadAt(s, at - 0.02f);
            float sp = v.magnitude / 0.04f, tight = Mathf.Lerp(1.5f, 0.72f, OrbLin(sp, 120f, 620f)), body = Mathf.Sin(MathX.Pi * Mathf.Clamp01(0.16f + lag / NsTail * 0.8f));
            Vector3 f = sp > 1f ? v.normalized : new Vector3(1f, 0f, 0f), side = new Vector3(-f.y, f.x, 0f).normalized, up = Vector3.Cross(f, side);
            float a = i * 2.4f + t * (5f + 3f * NsRnd(i + 40)), r = (7f + 24f * Mathf.Sqrt(NsRnd(i + 50))) * tight * (0.45f + 0.7f * body);
            Vector3 q = c + side * (Mathf.Cos(a) * r) + up * (Mathf.Sin(a) * r * 0.7f);
            q.z = Mathf.Max(5f, q.z);
            return new NsTo(q, f, 620f, 0.65f, 0.42f, 1.5f, 0.15f + 0.5f * OrbLin(sp, 300f, 800f));
        }

        static float NsCageR(float t) => Mathf.Lerp(1f, 0.75f, OrbSoft(t, Game.MaidenGrip, 0.94f));  // of its radius: it closes in on them

        /// The Iron Maiden: a cage of them, every point inward; through whoever is in it, held there, and back through.
        static NsTo NsCaged(NsTo ring, Effect fx, int i, int of)
        {
            const float Shut = Game.MaidenShut, Back = Game.MaidenBack;
            float t = fx.T, big = fx.Radius / Game.MaidenRadius, lay = i % 2 == 0 ? 1f : -1f, el = Mathf.Asin(0.06f + 0.92f * ((i + 0.5f) / of));
            Vector3 dir = NsDir(i * 2.39996f + lay * t * 1.1f, el), c = Orb3(fx.Pos, 10f), up = new Vector3(0f, 0f, 1f);
            float R = fx.Radius * NsCageR(t) + (i % 2 == 0 ? 0f : 13f) + 1.6f * Mathf.Sin(t * 60f + i) * OrbSoft(t, 0.6f, 0.95f);
            if (t < Shut - 0.02f)
            {
                float on = OrbSoft(t, 0.12f + 0.2f * NsRnd(i + 6), 0.36f + 0.2f * NsRnd(i + 6));
                return NsTo.Mix(ring, new NsTo(c + dir * R + up * (22f * Mathf.Sin(MathX.Pi * on)), dir * -1f, 360f, OrbSoft(t, 0.3f, 0.5f), 0.9f * OrbSoft(t, 0.44f, 0.6f), 1.75f, 0.1f + 0.75f * OrbSoft(t, 0.6f, 0.98f)), on);
            }
            Vector3 far = new Vector3(-dir.x, -dir.y, dir.z * 0.75f + 0.08f), a = c + dir * R, b = c + far * (74f * big), heart = c + up * 16f;
            if (t < Back - 0.03f)  // in, out of the other side, and turned round there
            {
                float k = OrbLin(t, Shut - 0.02f, Shut + 0.05f);
                Vector3 q = k < 0.5f ? Vector3.Lerp(a, heart, k * 2f) : Vector3.Lerp(heart, b, k * 2f - 1f);
                return new NsTo(q + far * (4f * OrbSoft(t, 1.1f, 1.3f)), k < 1f ? b - a : Vector3.Lerp(far, far * -1f, OrbSoft(t, 1.16f, 1.28f)) + new Vector3(0.001f, 0f, 0f), 900f, 1f, 1f, 1.75f, 1f - 0.6f * OrbLin(t, Shut, 1.15f) + 0.5f * OrbSoft(t, 1.2f, 1.36f));
            }
            if (t < Back + 0.12f)
            {
                float k = OrbLin(t, Back - 0.03f, Back + 0.04f);
                Vector3 from = b + far * 4f, to = c + dir * (92f * big);
                return new NsTo(k < 0.5f ? Vector3.Lerp(from, heart, k * 2f) : Vector3.Lerp(heart, to, k * 2f - 1f) + dir * (150f * Mathf.Max(0f, t - Back - 0.04f)), k < 0.5f ? heart - from : dir, 900f, 1f, 1f, 1.75f, 1f);
            }
            ring.K = Mathf.Min(ring.K, 46f);
            return NsTo.Mix(new NsTo(c + dir * (110f * big), dir, 40f, 0.5f, 0f, 1.5f, 0.5f), ring, OrbSoft(t, Back + 0.14f + 0.2f * NsRnd(i + 2), Back + 0.5f + 0.2f * NsRnd(i + 2)));
        }

        // --- How your own feels -----------------------------------------------------------------------------------------------------

        /// Juice's new-effects pass (EffectFeel): a broken needle leaves its ring, and your own blows are felt.
        void SwarmFeel(Effect fx, Player me)
        {
            if (fx.Kind != FxKind.NeedleSwarm)
                return;
            int id = (int)fx.Pos2.X, what = (int)fx.Pos2.Y;
            if (what == Game.NsFxBreak && nsSwarms.TryGetValue(id, out var s))
            {
                int best = -1;
                float near = float.MaxValue;
                for (int i = 0; i < s.N.Length; i++)
                {
                    float d = s.N[i].On ? OrbXY(s.N[i].P).DistanceSq(fx.Pos) : float.MaxValue;
                    if (d < near)
                    {
                        near = d;
                        best = i;
                    }
                }
                if (best >= 0)
                {
                    s.N[best].On = false;
                    s.Up--;
                    s.Fill = 0f;
                }
            }
            if (me == null || id != me.Id)
                return;
            if (what == Game.NsFxCut)
                NdBlow(0.02f, 2.5f);  // (one however many it goes through)
            else if (what == Game.NsFxShut)
                ClipBlow(0.09f, 10f);
            else if (what == Game.NsFxBack)
                ClipBlow(0.06f, 8f);
        }

        // --- Drawn ------------------------------------------------------------------------------------------------------------------

        /// DrawArenaOver: every swarm, and what it does.
        void DrawSwarms(float t)
        {
            foreach (var kv in nsSwarms)
            {
                if (!game.Players.TryGetValue(kv.Key, out var p) || p.VanishT > 0f || LaunchHides(p))
                    continue;
                var s = kv.Value;
                if (!Ef3D)
                {
                    NsFlat(s);
                    continue;
                }
                float round = 0f;
                foreach (var n in s.N)
                    if (n.On && OrbXY(n.P).CloserThan(p.Disp, 84f))
                        round += n.A;
                NdGlow(p.Disp, 92f, NsRed.WithAlpha(0.3f * Mathf.Min(1f, round / Game.NsBase)));
                if (fxOn && s.Path.Count > 2)
                    NsStream(p, s);
                if (s.Cage != null)
                    NsCageFx(p, s);
                foreach (var n in s.N)
                    if (n.On)
                        NsNeedleAt(n.P, n.D, n.S, n.A, n.Hot, n.V.magnitude);
            }
            foreach (var fx in FxOf(FxKind.NeedleSwarm))
            {
                if (fx.Kind != FxKind.NeedleSwarm)
                    continue;
                int what = (int)fx.Pos2.Y;
                if (what == Game.NsFxBreak)
                {
                    if (Ef3D)
                        NdPop(Orb3(fx.Pos, 24f), 7f, fx.T, new Rgba(1f, 0.85f, 0.55f));
                }
                else if ((what == Game.NsFxCut || what == Game.NsFxPierce) && Ef3D && fxOn)
                {
                    V2 way = V2.FromAngle(fx.Radius);
                    EfBegin(fx.Pos);
                    BxImpact(Orb3(fx.Pos, 20f), new Vector3(way.X, way.Y, what == Game.NsFxCut ? 0.15f : 0.5f), fx.T, what == Game.NsFxCut ? 0.85f : 1.4f, (int)(fx.Pos.X * 3f + fx.Pos.Y) & 63);  // (BloodBoxer3D.cs)
                    EfEnd();
                }
            }
        }

        /// A needle: a dark shank, a bright shaft to a pale point, a streak of light behind it when it's fast.
        void NsNeedleAt(Vector3 p, Vector3 d, float s, float a, float hot, float speed)
        {
            if (a <= 0.02f || s < 0.1f)
                return;
            Vector3 tail = p - d * (9f * s), neck = p - d * (1.5f * s), tip = p + d * (6f * s);
            Rgba body = NsRed.Mix(NsHot, 0.15f + 0.7f * hot), dark = NsDark.Mix(NsRed, 0.35f + 0.5f * hot);
            if (speed > 220f)
                EfStick(tail - d * Mathf.Min(46f, (speed - 180f) * 0.03f), tail + d * (3f * s), 0.3f, 2.5f * s, NsRed.WithAlpha(0f), NsHot.WithAlpha(0.5f * a));
            if (hot > 0.1f)
                EfStick(tail, tip, 1.6f * s, 4.4f * s, NsRed.WithAlpha(0f), NsHot.WithAlpha((0.1f + 0.3f * hot) * a));
            EfStick(tail, neck, 0.7f * s, 2.3f * s, dark.WithAlpha(a), body.WithAlpha(a));
            EfStick(neck, tip, 2.3f * s, 0.35f * s, body.WithAlpha(a), NsPale.WithAlpha(a));
            if (s > 1.3f)
                EfStick(Vector3.Lerp(tail, neck, 0.5f), Vector3.Lerp(neck, tip, 0.4f), 0.3f * s, 0.75f * s, NsHot.WithAlpha(0.5f * a), NsPale.WithAlpha(a));
        }

        /// The flock's blood: a dark stream through it, its shadow on the floor, and the hand that leads it lit.
        void NsStream(Player p, NsSwarm s)
        {
            float on = s.Out ? OrbSoft(juiceClock - s.OutAt, 0.05f, 0.2f) : 1f - OrbSoft(juiceClock - s.HomeAt, 0f, 0.2f);
            if (on <= 0f)
                return;
            NdGlow(OrbXY(s.Lead), 40f, NsBlack.WithAlpha(0.5f * on));
            Vector3 q = s.Lead;
            for (int i = 1; i <= 20; i++)
            {
                float u = i / 20f, w = 30f * Mathf.Sin(MathX.Pi * Mathf.Min(1f, 0.15f + u * 0.85f));
                Vector3 b = NsLeadAt(s, juiceClock - NsTail * u);
                if ((b - q).sqrMagnitude < 1f)
                    continue;
                Rgba thin = NsRed.WithAlpha(0.2f * on * (1f - 0.6f * u)), deep = NsDark.WithAlpha(0.5f * on * (1f - u));
                EfStick(q, b, w, w, thin, thin);
                EfStick(q, b, w * 0.4f, w * 0.4f, deep, deep);
                q = b;
            }
            V2 hand = HmFrom(p, 1, p.Disp + V2.FromAngle(p.Aim) * 14f, out float z);
            EfPuff(hand, z, 8f, NsHot.WithAlpha(0.6f * on));
        }

        /// The cage: its floor, its skin and hoops, the threads from both hands, and the two blows.
        void NsCageFx(Player p, NsSwarm s)
        {
            const float Shut = Game.MaidenShut, Back = Game.MaidenBack;
            var fx = s.Cage;
            V2 c = fx.Pos;
            float t = fx.T, r = fx.Radius * (NsCageR(t) + 0.02f), big = fx.Radius / Game.MaidenRadius, on = OrbSoft(t, 0.3f, 0.55f) * (1f - OrbLin(t, Shut, Shut + 0.1f)), near = OrbSoft(t, 0.6f, 0.98f);
            float mark = OrbSoft(t, 0f, 0.12f) * (1f - OrbLin(t, Shut, Shut + 0.1f));
            if (mark > 0f)
            {
                EfBegin(c);
                EfDown();
                FanGradient(c, r, NsBlack.WithAlpha(0.62f * on), NsDark.WithAlpha(0.35f * on), 44);
                Arc(c, r, 3.4f, NsHot.WithAlpha(0.35f * mark + 0.6f * on), 60);
                EfUp();
                if (on > 0f)
                    EfDome(c, r, r * 0.95f, NsRed.WithAlpha((0.08f + 0.1f * near) * on));
                EfEnd();
            }
            if (!fxOn)
                return;
            for (int k = 0; k < 4 && on > 0f; k++)
                OrbHoop(Orb3(c, 12f + r * 0.24f * k), r * Mathf.Sqrt(1f - 0.055f * k * k), 0f, 0f, 1.6f + 1.2f * near, NsRed.Mix(NsHot, near).WithAlpha(0.65f * on), 46);
            float pull = OrbSoft(t, 0.4f, 0.6f) * (1f - OrbLin(t, Back, Back + 0.12f));
            if (pull > 0f && !p.Downed)
            {
                float face = (p.Disp - c).Angle;
                for (int h = 0; h < 2; h++)
                {
                    V2 at = HmFrom(p, h == 0 ? 1 : -1, p.Disp + V2.FromAngle(p.Aim) * 14f, out float z);
                    for (int k = 0; k < 3; k++)
                        NsVein(Orb3(at, z), Orb3(c + V2.FromAngle(face + (h == 0 ? 1f : -1f) * (0.17f + 0.35f * k)) * (t < Shut ? r : 60f * big), 16f + 10f * k), 1.1f, 0.6f * pull, 12f * (1f - near), t, k * 3 + h);
                    EfPuff(at, z, 6f + 6f * near, NsHot.WithAlpha(0.7f * pull));
                }
            }
            for (int b = 0; b < 2; b++)
            {
                float g = t - (b == 0 ? Shut : Back);
                if (g < 0f || g > 1.2f)
                    continue;
                if (g < 0.16f)
                {
                    float f = 1f - g / 0.16f;
                    Vector3 h = Orb3(c, 24f);
                    for (int i = 0; i < 26; i++)
                    {
                        Vector3 d = NsDir(i * 2.4f, Mathf.Asin((i + 0.5f) / 26f));
                        EfStick(h - d * 20f, h + d * (100f * big * (0.6f + 0.5f * NsRnd(i))), 5f * f, 0.3f, NsPale.WithAlpha(f), NsHot.WithAlpha(0.3f * f));
                    }
                    EfPuff(c, 26f, 54f * big * f, NsPale.WithAlpha(0.9f * f));
                }
                if (b == 0)
                {
                    EfBegin(c);
                    BxCrater(c, 78f * big, g, 5);  // (BloodBoxer3D.cs)
                    EfEnd();
                }
                else
                {
                    NdBurst(c, fx.Radius, g, 17, NsPale, NsRed, 120f);  // (NeedleMoves.cs)
                    NsSpout(c, 90f * big, 82f, g, 54, 13);
                }
            }
            if (t > Shut + 0.05f && t < Back)  // whoever is held up in it, strung to the needles
            {
                float a = 0.75f * OrbLin(t, Shut + 0.05f, Shut + 0.15f);
                int held = 0;
                foreach (var e in game.Enemies.Values)
                {
                    if (e.Hp <= 0f || !e.Disp.CloserThan(c, fx.Radius) || held++ >= 8)
                        continue;
                    for (int i = 0; i < 3; i++)
                    {
                        var n = s.N[(e.Id * 37 + i * 61) % s.N.Length];
                        if (n.On)
                            NsVein(Orb3(e.Disp, 20f + LiftOf(e)), n.P - n.D * 10f, 1.2f, a, 5f, t, held * 7 + i);
                    }
                }
            }
        }

        /// A living thread of blood from `a` to `b`, hanging by `sag`.
        void NsVein(Vector3 a, Vector3 b, float w, float al, float sag, float t, int seed)
        {
            Vector3 q = a;
            const int n = 12;
            for (int i = 1; i <= n; i++)
            {
                float u = i / (float)n, s = Mathf.Sin(MathX.Pi * u);
                Vector3 p = Vector3.Lerp(a, b, u) + new Vector3(0f, 2.4f * Mathf.Sin(u * 11f - t * 14f + seed) * s, -sag * s + 1.6f * Mathf.Sin(u * 9f + t * 11f + seed) * s);
                p.z = Mathf.Max(1f, p.z);
                EfStick(q, p, w * 2.3f, w * 2.3f, NsRed.WithAlpha(0.35f * al), NsRed.WithAlpha(0.35f * al));
                EfStick(q, p, w, w, NsHot.WithAlpha(al), NsHot.WithAlpha(al));
                q = p;
            }
        }

        /// Drops thrown up out of `at`.
        void NsSpout(V2 at, float R, float h, float age, int n, int seed)
        {
            if (age < 0f || age > 0.9f)
                return;
            float was = Mathf.Max(0f, age - 0.05f);
            for (int i = 0; i < n; i++)
            {
                V2 d = V2.FromAngle(NsRnd(i + seed) * MathX.Tau);
                float v = R * (0.3f + 1.1f * NsRnd(i + seed + 19)) * 1.5f, up = h * (2.2f + 2.6f * NsRnd(i + seed + 41)), z = 4f + up * age - h * 5.4f * age * age;
                if (z < 0f)
                    continue;
                EfStick(Orb3(at + d * (4f + v * was), 4f + up * was - h * 5.4f * was * was), Orb3(at + d * (4f + v * age), z), 0.5f, 2.8f * (1f + 1.4f * NsRnd(i + seed + 3)), NsDark.WithAlpha(0.5f), NsRed.Mix(NsHot, 0.4f * NsRnd(i)));
            }
        }

        /// From above: each needle a line, and the cage's ring.
        void NsFlat(NsSwarm s)
        {
            if (s.Cage != null && s.Cage.T < Game.MaidenBack)
                Arc(s.Cage.Pos, s.Cage.Radius * NsCageR(s.Cage.T), 2.5f, NsHot.WithAlpha(0.8f), 48);
            foreach (var n in s.N)
            {
                if (!n.On || n.A <= 0.02f)
                    continue;
                V2 at = OrbXY(n.P), d = OrbXY(n.D);
                Line(at - d * 9f, at + d * 2f, 2f, NsRed.WithAlpha(0.95f * n.A));
                Line(at - d, at + d * 3.5f, 1.5f, NsPale.WithAlpha(0.9f * n.A));
            }
        }
    }
}
