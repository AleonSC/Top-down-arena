using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Imp Caller's imps in the 3D view (rules: Core/ImpCaller.cs; Docs/ImpCallerRework.md; its mockup: Tools/Preview/ShotImpMock.cs).
    ///   Thrown, flung   out of your hand in an arc, claws out, fire behind it
    ///   Clinging        on its enemy's back (the next ones on its head, its shoulders, its chest), biting; snapped: it cheers, swells and glows
    ///   Dancing         round you hand in hand, leaning out as they go faster, in a ring of fire
    ///   Going off       (FxKind.ImpBurst) rolling fire with a pair of smoking horns standing up out of it
    /// Where each is drawn is worked out here (IcOf) from what it's doing, which every screen has (Minion.Stacks, LinkTo). BmImp
    /// (AbilityBeasts.cs) poses the ones that wait or come home, BmImpPosed the rest. Your own body: SummonerMoves.cs.
    public partial class ArenaApp
    {
        static readonly Rgba IcHot = new Rgba(1f, 0.85f, 0.45f), IcRed = new Rgba(1f, 0.35f, 0.2f), IcPink = new Rgba(0.95f, 0.3f, 0.5f), IcSoot = new Rgba(0.05f, 0.015f, 0.025f), IcWhite = new Rgba(1f, 0.97f, 0.88f);

        enum IcPose { Own, Cheer, Ride, Hands, Reach }  // Own: BmImp's

        sealed class IcView
        {
            public float Clock, Since, Ring, Off;  // Ring: the dance's own time; Off: how far round from the first dancer
            public int State, Link;
            public V2 At, From;        // its middle: where it's drawn, and where it was when it began what it's doing
            public float Z, FromZ;
            public float Face, Pitch, Roll, Hot, Size = 1f;
            public IcPose Pose;
            public readonly Vector3[] Was = new Vector3[16];  // where it has been, newest last (its fire)
            public readonly float[] WasT = new float[16];
            public int Kept;
        }
        readonly Dictionary<int, IcView> icViews = new Dictionary<int, IcView>();
        IcView icNow;  // the one being drawn, while BmImp and MsMinionFace are asked for it

        const float IcStand = 13f, IcTailT = 0.1f;  // how high BmImp flies its own; s of fire behind one thrown

        /// The places on an enemy's back: behind it, on its head, its shoulders, its chest (ahead, right, up; for one as big as a Grunt).
        static readonly Vector3[] IcSeats = { new Vector3(-9f, 0f, 42f), new Vector3(1f, 0f, 60f), new Vector3(-4f, 10f, 38f), new Vector3(-4f, -10f, 38f), new Vector3(10f, 0f, 40f) };

        static float IcRise(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
        static float IcOut(float t, float a, float b) { float u = 1f - IcRise(t, a, b); return 1f - u * u * u; }
        static float IcRnd(int i) => Hash01(i * 7 + 3);

        /// What it clings to or flies at: where it stands, which way it looks, how big it is next to a Grunt, how high off the floor.
        bool IcPrey(int id, out V2 at, out float face, out float big, out float up)
        {
            at = V2.Zero; face = 0f; big = 1f; up = 0f;
            if (id > 0 && game.Enemies.TryGetValue(id, out var e))
            {
                at = e.Disp; face = e.Facing; big = Mathf.Clamp(Mathf.Pow(e.Radius / 14f, 0.85f), 0.75f, 4f); up = LiftOf(e);
                return true;
            }
            if (id <= Game.StandBase && game.Players.TryGetValue(Game.StandBase - id, out var q))
            {
                at = q.Disp; face = q.Aim;
                return true;
            }
            return false;
        }

        /// Which of its kind it is, by number: among those on the same back, or in the same ring.
        int IcNth(Minion m, out int n)
        {
            int k = 0;
            n = 0;
            foreach (var o in game.Minions.Values)
                if (o.Kind == MinionKind.Imp && o.Owner == m.Owner && (m.Stacks == Game.ImpDancing ? o.Stacks == Game.ImpDancing : (o.Stacks == Game.ImpClinging || o.Stacks == Game.ImpLit) && o.LinkTo == m.LinkTo))
                {
                    n++;
                    if (o.Id < m.Id)
                        k++;
                }
            return k;
        }

        /// How it's drawn now (a second call at the same time changes nothing).
        IcView IcOf(Minion m, float t)
        {
            if (!icViews.TryGetValue(m.Id, out var v) || t < v.Clock || t - v.Clock > 1f)
            {
                if (icViews.Count > 120)
                    icViews.Clear();  // (long gone ones)
                icViews[m.Id] = v = new IcView { State = m.Stacks, Link = m.LinkTo, Since = t - 1f, At = m.Disp, From = m.Disp, Z = IcStand, FromZ = IcStand, Clock = t - 1f / 60f, Ring = m.LinkTo / 1000f };
            }
            float dt = t - v.Clock;
            if (dt <= 0f)
                return v;
            v.Clock = t;
            game.Players.TryGetValue(m.Owner, out var p);
            if (m.Stacks != v.State || m.Stacks == Game.ImpThrown && m.LinkTo != v.Link)
            {
                v.From = v.At; v.FromZ = v.Z;
                if (m.Stacks == Game.ImpThrown && p != null && (v.State == Game.ImpWaiting || v.State == Game.ImpBack))
                {
                    V2 aim = V2.FromAngle(p.Aim);
                    v.From = p.Disp + aim * 20f - aim.Orthogonal() * 6f;  // (out of the left hand)
                    v.FromZ = 46f;
                    v.Kept = 0;
                }
                if (m.Stacks == Game.ImpFlung)
                    v.Kept = 0;  // (no fire left round the ring)
                if (m.Stacks == Game.ImpDancing)
                {
                    v.Ring = m.LinkTo / 1000f;
                    v.Off = 99f;
                }
                v.State = m.Stacks;
                v.Since = t;
            }
            v.Link = m.LinkTo;
            float s = t - v.Since;
            v.Pose = IcPose.Own; v.Pitch = 0.12f; v.Roll = 0f; v.Hot = 0f; v.Size = 1f; v.Face = m.Aim;
            switch (m.Stacks)
            {
                case Game.ImpThrown: case Game.ImpFlung:
                {
                    bool fling = m.Stacks == Game.ImpFlung;
                    if (IcPrey(m.LinkTo, out V2 at, out _, out float big, out float up))
                    {
                        float way = Mathf.Max(20f, at.DistanceTo(v.From)), near = 22f * big, u = Mathf.Clamp01(1f - (at.DistanceTo(m.Disp) - near) / Mathf.Max(1f, way - near));
                        v.At = V2.Lerp(v.From, at, u);
                        v.Z = Mathf.Lerp(v.FromZ, (fling ? 24f : 42f) * Mathf.Min(big, Mathf.Pow(big, 0.6f)) + up, u) + (12f + 0.08f * way) * 4f * u * (1f - u);
                        v.Face = (at - v.From).Angle;
                    }
                    else  // at nothing: down to the floor
                    {
                        v.At = m.Disp;
                        v.Z = Mathf.Lerp(v.FromZ, 12f, Mathf.Clamp01(s / 0.5f)) + 18f * Mathf.Sin(MathX.Pi * Mathf.Clamp01(s / 0.5f));
                    }
                    v.Pose = IcPose.Reach;
                    v.Pitch = fling ? 1.1f : 0.5f; v.Roll = fling ? s * 26f : 0f; v.Hot = fling ? 0.5f : 0.2f;
                    break;
                }
                case Game.ImpClinging: case Game.ImpLit:
                {
                    int k = IcNth(m, out _);
                    var seat = IcSeats[k % IcSeats.Length];
                    float jig = Mathf.Abs(Mathf.Sin(t * 17f + m.Id * 2f)), lit = m.Stacks == Game.ImpLit ? IcRise(s, 0f, 0.3f) : 0f;
                    if (IcPrey(m.LinkTo, out V2 at, out float face, out float big, out float up))
                    {
                        V2 f = V2.FromAngle(face);
                        at += (f * seat.x + f.Orthogonal() * seat.y) * big;
                        float z = seat.z * Mathf.Min(big, Mathf.Pow(big, 0.6f)) + up + 4f * jig + 6f * (k / IcSeats.Length), into = m.Stacks == Game.ImpClinging ? Mathf.Clamp01(s / 0.07f) : 1f;
                        v.At = V2.Lerp(v.From, at, into);
                        v.Z = Mathf.Lerp(v.FromZ, z, into);
                        v.Face = face + (seat.y == 0f ? seat.x > 5f ? MathX.Pi : 0f : seat.y > 0f ? -1.2f : 1.2f);
                    }
                    v.Pose = lit > 0f || k == 1 ? IcPose.Cheer : IcPose.Ride;
                    v.Pitch = 0.2f + 0.3f * jig; v.Roll = 0.25f * Mathf.Sin(t * 11f + m.Id); v.Hot = 0.1f + 0.8f * lit;
                    v.Size = 1f + 0.24f * lit * (0.5f + 0.5f * Mathf.Sin(t * 60f));
                    break;
                }
                case Game.ImpDancing:
                {
                    float host = m.LinkTo / 1000f;
                    v.Ring += dt;
                    v.Ring = Mathf.Abs(v.Ring - host) > 0.15f ? host : v.Ring + (host - v.Ring) * Mathf.Min(1f, dt * 6f);
                    int k = IcNth(m, out int n);
                    float off = k * MathX.Tau / Mathf.Max(1, n);
                    v.Off = v.Off > 90f ? off : v.Off + (off - v.Off) * Mathf.Min(1f, dt * 9f);  // (they make room for one that joins)
                    float a = Game.RingDanceSpin(v.Ring) + v.Off, into = KtSoft(s / Game.RingDanceForm), fast = IcRise(v.Ring, 0.3f, 2f);
                    V2 c = p != null ? p.Disp : m.Disp;
                    v.At = V2.Lerp(v.From, c + V2.FromAngle(a) * Game.RingDanceR, into);
                    v.Z = Mathf.Lerp(v.FromZ, 21f + 7f * Mathf.Abs(Mathf.Sin(t * 9f + k)), into) + 48f * into * (1f - into);
                    v.Face = a + MathX.Pi;
                    v.Pose = into < 1f ? IcPose.Cheer : IcPose.Hands;
                    v.Pitch = 0.1f - 0.55f * fast; v.Hot = 0.35f * fast;
                    break;
                }
                default:  // waiting, or on its way home: a hop down first
                {
                    float down = s < 0.3f ? s / 0.3f : 1f;
                    v.At = V2.Lerp(v.From, m.Disp, down);
                    v.Z = Mathf.Lerp(v.FromZ, IcStand, down) + 14f * 4f * down * (1f - down);
                    if (down < 1f)
                        v.Pose = IcPose.Cheer;
                    break;
                }
            }
            if (v.Kept == v.Was.Length)
            {
                System.Array.Copy(v.Was, 1, v.Was, 0, v.Kept - 1);
                System.Array.Copy(v.WasT, 1, v.WasT, 0, v.Kept - 1);
                v.Kept--;
            }
            v.Was[v.Kept] = new Vector3(v.At.X, v.At.Y, v.Z);
            v.WasT[v.Kept++] = t;
            return v;
        }

        /// Where it was at `t`.
        static Vector3 IcPast(IcView v, float t)
        {
            int i = v.Kept - 1;
            while (i > 0 && v.WasT[i - 1] >= t)
                i--;
            if (i <= 0 || v.WasT[i] <= t)
                return v.Was[i];
            return Vector3.Lerp(v.Was[i - 1], v.Was[i], (t - v.WasT[i - 1]) / Mathf.Max(0.0001f, v.WasT[i] - v.WasT[i - 1]));
        }

        /// An Imp Caller's imp (DrawMinion). False: no model here (top-down).
        bool DrawImp(Minion m, float t)
        {
            var v = IcOf(m, t);
            bool own = v.Pose == IcPose.Own;
            icNow = v;
            bool fig = MsMinion(m, t, 1f, v.Size, Mathf.Max(0f, own ? v.Z - IcStand : v.Z), 0f, v.At - m.Disp);
            icNow = null;
            if (!fig || !Ef3D)
                return fig;
            float s = t - v.Since;
            Vector3 mid = EfV(v.At, v.Z);
            bool flies = m.Stacks == Game.ImpThrown || m.Stacks == Game.ImpFlung;
            if (v.Kept > 1 && (flies || m.Stacks == Game.ImpClinging && s < 0.07f))
            {
                float len = Mathf.Min(IcTailT, t - v.WasT[0]), w = m.Stacks == Game.ImpFlung ? 24f : 15f, a = m.Stacks == Game.ImpFlung ? 1f : 0.75f;
                if (len > 0.01f)
                {
                    EfPuff(v.At, v.Z, w * 1.1f, IcRed.WithAlpha(0.3f * a));
                    EfTrail(u => IcPast(v, t - len * u), 12, w, 0.85f, 0.95f * a, t);
                    EfTrail(u => IcPast(v, t - len * 0.7f * u), 10, w * 0.5f, 1f, a, t);
                }
            }
            else if (m.Stacks == Game.ImpClinging)
            {
                IcPop(mid, 18f, s - 0.07f);
                if (!FxCalm)
                    IcPop(mid + new Vector3(0f, 0f, 3f), 10f, MathX.Fmod(s, Game.ImpBiteEvery));  // (a bite)
            }
            else if (m.Stacks == Game.ImpLit)
                EfPuff(v.At, v.Z, 24f * v.Hot, IcHot.WithAlpha(0.55f * v.Hot));
            else if (m.Stacks == Game.ImpWaiting && mnViews.TryGetValue(unchecked(m.Id + pwSalt), out var born))
                IcSmoke(EfV(v.At, 8f), 14f, t - born.Born, m.Id);  // (just up out of the floor)
            return true;
        }

        /// BmImp for one that's thrown, clings, cheers or dances, by icNow: its middle is where it's drawn.
        void BmImpPosed(Minion m, float t)
        {
            var v = icNow;
            float w = t * 26f + m.Id * 1.9f, beat = Mathf.Sin(w), tail = Mathf.Sin(t * 9f + m.Id);
            bmHot = new Rgba(1f, 0.45f, 0.2f, v.Hot);
            var body = BmBone.Root.Turn(Vector3.zero, v.Pitch, 0f, v.Roll);
            BmHang("body", body);
            for (int s = -1; s <= 1; s += 2)
            {
                AbWing(body, V3(-1.4f, 1.6f, 2.4f), s, 13.5f, 0.42f + 0.62f * beat, 0.35f, 0.5f * Mathf.Cos(w), 0.25f);
                float q = Mathf.Sin(t * 20f + s + m.Id);
                Vector3 hand = v.Pose == IcPose.Cheer ? V3(3.5f, s * 6.8f, 7.5f + 1.6f * q) : v.Pose == IcPose.Ride ? V3(7.6f, s * 3.4f + 0.8f * q, -5f + 1.4f * q)
                    : v.Pose == IcPose.Hands ? V3(0.5f, s * 11f, 0.6f) : V3(9.6f, s * 2.6f, 1.4f);
                BmLimb("armU", "armL", 4.2f, 5.2f, body.At(V3(1.2f, s * 3.2f, 2.2f)), body.At(hand), body.Way(V3(-0.5f, s * 0.9f, -0.4f)), out _, 0.4f);
            }
            abC[0] = body.At(V3(-2f, 0f, -4.4f)); abC[1] = body.At(V3(-5.6f, tail * 1.2f, -6f)); abC[2] = body.At(V3(-9f, tail * 2.6f, -3.8f)); abC[3] = body.At(V3(-11.6f, tail * 3.4f, 0f));
            AbAlong("tail", 4, 14.6f, Vector3.up);
            bmHot = default(Rgba);
        }

        /// The ring of fire under the dancers and the hands they hold (after the minions are drawn).
        void DrawImpRings(float t)
        {
            if (!Ef3D)
                return;
            foreach (var p in game.Players.Values)
            {
                if (!game.RingDancing(p))
                    continue;
                icRing.Clear();
                foreach (var m in game.Minions.Values)
                    if (m.Kind == MinionKind.Imp && m.Owner == p.Id && m.Stacks == Game.ImpDancing)
                        icRing.Add(m);
                icRing.Sort((a, b) => a.Id.CompareTo(b.Id));
                var lead = IcOf(icRing[0], t);
                const float R = Game.RingDanceR;
                float on = KtSoft((t - lead.Since) / Game.RingDanceForm), fast = IcRise(lead.Ring, 0.3f, 2f), spin = Game.RingDanceSpin(lead.Ring);
                V2 h = p.Disp;
                EfBegin(h);
                EfDown();
                FanGradient(h, R * 1.5f, IcRed.WithAlpha(0.1f * on), IcRed.WithAlpha(0f), 40);
                Arc(h, R, 9f, IcRed.WithAlpha(0.35f * on), 56);
                Arc(h, R, 2f, IcHot.WithAlpha(0.6f * on), 56);
                EfUp();
                EfEnd();
                for (int i = 0; i < 10; i++)  // the wall of fire
                    EfWave(h, R + 4f, (6f + 12f * fast) * (0.7f + 0.3f * Mathf.Sin(t * 21f + i * 2f)), (i % 2 == 0 ? IcRed : IcHot).WithAlpha(0.35f * on * (0.3f + 0.7f * fast)), 8, spin + i * MathX.Tau / 10f, MathX.Tau / 10f * 1.05f, 0.1f);
                for (int i = 0; i < 16; i += FxCalm ? 2 : 1)
                    EfFire(h + V2.FromAngle(spin * 0.7f + i * MathX.Tau / 16f) * (R + 2f), 0f, 13f, (13f + 16f * fast) * on * (0.75f + 0.5f * IcRnd(i)), 0.85f * on, t, i);
                for (int i = 0; i < (FxCalm ? 0 : 20); i++)
                {
                    float u = MathX.Fmod(IcRnd(i) + t * 1.8f, 1f);
                    V2 d = V2.FromAngle(spin + i * 0.9f - u * 1.2f), way = d.Orthogonal();
                    MtSpark(EfV(h + d * (R + 14f * u), 8f + 46f * u), new Vector3(way.X, way.Y, 0.3f) * (12f + 10f * fast), 2.6f, fast * (1f - u));
                }
                int n = icRing.Count;
                for (int k = 0; k < n && n > 1; k++)  // hand in hand
                {
                    var a = IcOf(icRing[k], t);
                    var b = IcOf(icRing[(k + 1) % n], t);
                    if (a.Pose != IcPose.Hands || b.Pose != IcPose.Hands)
                        continue;
                    float from = spin + a.Off, span = b.Off - a.Off + (k == n - 1 ? MathX.Tau : 0f);
                    Vector3 q = EfV(a.At, a.Z + 1f);
                    for (int j = 1; j <= 6; j++)
                    {
                        float u = j / 6f;
                        Vector3 to = EfV(h + V2.FromAngle(from + u * span) * R, Mathf.Lerp(a.Z, b.Z, u) + 1f);
                        EfStick(q, to, 2.2f, 2.2f, IcRed.Mix(IcHot, 0.45f).WithAlpha(0.85f), IcRed.Mix(IcHot, 0.45f).WithAlpha(0.85f));
                        q = to;
                    }
                }
            }
        }
        readonly List<Minion> icRing = new List<Minion>();

        // --- Effects ---------------------------------------------------------------------------------------------------------------

        void ImpCallerFxDraws(FxDraw[] d)
        {
            d[(int)FxKind.ImpBurst] = (fx, f, t) => DrawImpBurst(fx.Pos, Mathf.RoundToInt(fx.Pos2.X), fx.Radius, fx.T, (int)(Mathf.Abs(fx.Pos.X + fx.Pos.Y) % 50f));
            d[(int)FxKind.ImpSnap] = (fx, f, t) => DrawImpSnapFx(fx, t);
            d[(int)FxKind.RingDanceEnd] = (fx, f, t) => DrawRingDanceEndFx(fx, f);
        }

        /// `n` imps going off: fire thrown out, a ring, embers, and a pair of smoking horns standing up out of it.
        void DrawImpBurst(V2 c, int n, float R, float age, int seed)
        {
            if (!Ef3D)
            {
                float f = Mathf.Clamp01(age / 0.35f);
                Circle(c, R * f, IcRed.WithAlpha(0.5f * (1f - f)), 28);
                Arc(c, R * f, 3f, IcHot.WithAlpha(1f - f), 36);
                return;
            }
            float z = 20f, e = IcOut(age, 0f, 0.24f), k = IcRise(age, 0f, 0.34f), power = 1f + 0.2f * (n - 1);
            int part = FxCalm ? 2 : 1, fires = n > 2 ? 20 : 12;  // (Reduced effects: half of the pieces)
            EfBegin(c);
            EfDown();
            FanGradient(c, R * 0.85f, IcSoot.WithAlpha(0.6f * (1f - IcRise(age, 0.6f, 1.1f))), IcSoot.WithAlpha(0f), 32);
            if (k < 1f)
            {
                FanGradient(c, R * 1.15f, IcHot.WithAlpha(0.8f * (1f - k)), IcRed.WithAlpha(0f), 36);
                Arc(c, R * e, 6f * (1f - k) + 1f, IcWhite.WithAlpha(1f - k), 52);
            }
            EfUp();
            if (k < 1f)
            {
                EfWave(c, R * e, (12f + 0.3f * R) * (1f - k), IcHot.WithAlpha(0.9f * (1f - k)), 44);
                EfWave(c, R * 0.6f * e, (18f + 0.45f * R) * (1f - k), IcPink.WithAlpha(0.75f * (1f - k)), 36);
            }
            EfEnd();
            for (int i = 0; i < fires; i += part)
            {
                float life = 0.5f + 0.3f * IcRnd(i + seed + 6), u = age / life, go = IcOut(u, 0f, 0.8f);
                if (u > 1f)
                    continue;
                V2 at = c + V2.FromAngle((i + 1.3f * IcRnd(i + seed)) * MathX.Tau / fires) * (R * (0.12f + (0.35f + 0.4f * IcRnd(i + seed + 3)) * go));
                EfBillow(EfV(at, z * (1f - 0.5f * u) + 6f + R * 0.32f * u * (0.4f + IcRnd(i + seed + 1))), R * (0.1f + 0.14f * go * (0.6f + 0.6f * IcRnd(i + seed + 9))), Mathf.Clamp01(1.1f - u * 1.7f), 0.9f * (1f - u * u), age + i, i + seed);
            }
            for (int i = 0; i < 4; i += part)
            {
                float life = 0.6f + 0.06f * i, u = (age - 0.03f * i) / life;
                if (u >= 0f && u <= 1f)
                    EfBillow(EfV(c, z + 8f + R * (0.25f + 0.2f * i) * power * IcOut(u, 0f, 1f)), R * (0.2f + 0.08f * u), Mathf.Clamp01(1.15f - u * 1.7f), 0.9f * (1f - u * u), age + i, i * 2 + seed);
            }
            if (age < 0.13f && !FxCalm)
                EfPuff(c, z + 10f, R * (0.5f + 0.35f * age / 0.13f), IcWhite.WithAlpha(1f - age / 0.13f));
            float h = IcOut(age, 0.02f, 0.22f), ha = 1f - IcRise(age, 0.28f, 0.62f);
            for (int s = -1; s <= 1 && age > 0.02f && ha > 0f; s += 2)  // the horns
            {
                Vector3 w = EfV(c, z + R * 0.3f);
                for (int i = 1; i <= 7; i++)
                {
                    float u = i / 7f;
                    Vector3 q = EfV(c + new V2(s * R * (0.16f + 0.3f * Mathf.Sin(u * 2.5f)) * h, 0f), z + R * (0.3f + 0.85f * u * h));
                    EfStick(w, q, R * 0.15f * (1.12f - u), R * 0.15f * (1.05f - u), IcRed.Mix(IcHot, 0.5f - 0.4f * u).WithAlpha(0.9f * ha), IcRed.Mix(IcHot, 0.4f - 0.4f * u).WithAlpha(0.85f * ha));
                    w = q;
                }
            }
            for (int i = 0; i < fires; i += part)
            {
                float life = 0.3f + 0.5f * IcRnd(i + seed + 95), vz = 70f + 170f * IcRnd(i + seed + 99), sp = R * (0.9f + 1.4f * IcRnd(i + seed + 12)), up = z + 8f + vz * age - 210f * age * age;
                if (age > life || up <= 0f)
                    continue;
                V2 d = V2.FromAngle(IcRnd(i + seed + 90) * MathX.Tau);
                MtSpark(EfV(c + d * (sp * age), up), new Vector3(d.X * sp, d.Y * sp, vz - 420f * age) * 0.045f, 2.6f, 1f - age / life);
            }
        }

        /// The snap: a clap of light at the fingers, and it runs to every imp that's lit.
        void DrawImpSnapFx(Effect fx, float t)
        {
            if (!Ef3D || fx.T > 0.35f || !game.Players.TryGetValue(Mathf.RoundToInt(fx.Pos2.X), out var p))
                return;
            V2 aim = V2.FromAngle(p.Aim);
            Vector3 finger = EfV(p.Disp + aim * 13f - aim.Orthogonal() * 9f, 62f);
            IcPop(finger, 15f, fx.T);
            float u = fx.T / 0.35f;
            foreach (var m in game.Minions.Values)
            {
                if (m.Kind != MinionKind.Imp || m.Owner != p.Id || m.Stacks != Game.ImpLit)
                    continue;
                var v = IcOf(m, t);
                EfBolt(finger, Vector3.Lerp(finger, EfV(v.At, v.Z), IcOut(u, 0f, 0.35f)), 3f * (1f - u), 5f, IcRed.WithAlpha(0.8f * (1f - u)), IcHot.WithAlpha(1f - u), m.Id + (int)(t * 30f));
            }
        }

        void DrawRingDanceEndFx(Effect fx, float f)
        {
            if (Ef3D && f < 1f)
                EfWave(fx.Pos, fx.Radius + 70f * IcOut(f, 0f, 1f), 30f * (1f - f), IcHot.WithAlpha(1f - f), 48);
        }

        /// They go off near you: the floor shakes, harder the more of them (Juice.cs).
        void ImpBurstFeel(Effect fx, Player me)
        {
            if (me != null)
                Shake((0.05f + 0.05f * fx.Pos2.X) * Mathf.Clamp01(1.3f - me.Pos.DistanceTo(fx.Pos) / 600f));
        }

        /// A small clap of light.
        void IcPop(Vector3 p, float r, float age)
        {
            if (age < 0f || age > 0.2f)
                return;
            float k = age / 0.2f;
            EfPuff(new V2(p.x, p.y), p.z, r * 0.9f * (1f - k), IcHot.WithAlpha(0.95f));
            for (int i = 0; i < 9; i++)
            {
                float a = i * MathX.Tau / 9f + p.x, up = IcRnd(i) * 1.6f - 0.5f;
                Vector3 d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), up).normalized;
                EfStick(p + d * (r * (0.5f + 1.2f * k)), p + d * (r * (0.9f + 1.9f * IcOut(k, 0f, 1f))), 3f * (1f - k), 0.4f, IcWhite.WithAlpha(1f - k), IcHot.WithAlpha(1f - k));
            }
        }

        /// Brimstone smoke, as one comes.
        void IcSmoke(Vector3 p, float r, float age, int seed)
        {
            if (age < 0f || age > 0.45f)
                return;
            float u = age / 0.45f;
            for (int i = 0; i < 7; i += FxCalm ? 2 : 1)
            {
                V2 d = V2.FromAngle(i * MathX.Tau / 7f + seed);
                EfBillow(p + new Vector3(d.X, d.Y, 0f) * (r * 0.9f * IcOut(u, 0f, 1f)) + new Vector3(0f, 0f, r * u * (0.5f + IcRnd(i + seed))), r * (0.45f + 0.3f * u), 0.85f - 1.5f * u, 0.8f * (1f - u), age, i + seed);
            }
            if (u < 0.3f)
                EfPuff(new V2(p.x, p.y), p.z, r * 1.4f, IcPink.WithAlpha(0.7f * (1f - u / 0.3f)));
        }
    }
}
