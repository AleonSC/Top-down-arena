using System.Collections.Generic;
using Arena;
using UnityEngine;

namespace Arena
{
    /// A parry shield of its own for each class, in the 3D view (Core/Parry.cs; the looks: ParryShieldLooks.cs). Everything here is read from what
    /// every screen already has (the shield up or broken, its strength, the sparks of its blocks, FxKind.PerfectParry), so nothing is sent for it.
    /// The player holds one still pose behind it for as long as it's up, and the shield stays where it is: a shot only lights the place it lands on.
    /// Every shield is its own gauge. The plain one (DrawParryShield, WorldRenderer.cs) is for the flat view and for effects off.
    public partial class ArenaApp
    {
        const float CshDownTime = 0.16f;      // s: a lowered shield's way out
        const float CshBurst = 0.35f;         // s: perfect parries this close together are one, with one flourish

        struct CshHit
        {
            public Effect Fx;                 // what it was read from
            public float At, Ang;
            public bool Perfect, Lead;        // Lead: the first of the shots that landed together
            public int N;
        }

        sealed class CshState
        {
            public bool Up, Broken;
            public float Clock = -9f, UpAt = -9f, DownAt = -9f, BreakAt = -9f;
            public float PerfectAt = -9f, PerfectAng, PerfectLo, PerfectHi;  // the last burst sent back: its first shot's angle, and how far the others lay to each side
            public float BlockAt = -9f, Hp = 1f, HpWas = 1f;                 // HpWas: before its last block
            public float Hold;                                               // how far into its pose the body is
            public int Count;
            public readonly List<CshHit> Hits = new List<CshHit>();
        }
        readonly Dictionary<int, CshState> cshStates = new Dictionary<int, CshState>();

        /// A shield this frame: where it stands, how whole it is, and how long since it went up, went down, broke or sent shots back (99: not now).
        struct CshAt
        {
            public V2 C;
            public float Now, Aim, Half, R, Hp, HpWas, Up, Down, Broke, Perfect, PerfectAng, White;
            public Rgba Spark;
            public List<CshHit> Hits;
        }

        static readonly Rgba CshIce = new Rgba(0.42f, 0.82f, 1f), CshDeep = new Rgba(0.1f, 0.34f, 0.72f), CshHot = new Rgba(0.86f, 0.97f, 1f), CshWarn = new Rgba(1f, 0.36f, 0.32f);
        static readonly Vector3 CshUp = new Vector3(0f, 0f, 1f);

        /// `p` has a class shield: not with a swap card in place of the parry (MoveSwapsLook.cs), nor with Visual effects off.
        bool CshHas(Player p) => In3D && fxOn && p != null && game != null && p.Stats.Parry == ParryKind.Shield;

        // --- What has happened to it --------------------------------------------------------------------------------------------

        CshState CshOf(Player p)
        {
            int key = unchecked(p.Id + pwSalt);
            if (!cshStates.TryGetValue(key, out var s))
                cshStates[key] = s = new CshState();
            float now = KtClock;
            if (s.Clock == now)
                return s;
            if (now < s.Clock || now - s.Clock > 0.5f)  // (not seen for a while: from the start)
            {
                s.Up = s.Broken = false;
                s.UpAt = s.DownAt = s.BreakAt = s.PerfectAt = s.BlockAt = now - 99f;
                s.Hold = 0f;
                s.Hits.Clear();
                s.Clock = now;
            }
            float dt = Mathf.Clamp(now - s.Clock, 0f, 0.05f), hp = Mathf.Clamp01(p.ParryHp / Game.ParryMax(p));
            s.Clock = now;
            bool up = p.ParryActive, broken = p.ParryBroken > 0f;
            if (up && !s.Up)
                s.UpAt = now;
            if (!up && s.Up)
                s.DownAt = now;
            if (broken && !s.Broken)
                s.BreakAt = now - Mathf.Max(0f, Game.ParryBreakTime - p.ParryBroken);
            s.Up = up; s.Broken = broken;
            for (int i = s.Hits.Count - 1; i >= 0; i--)
                if (now - s.Hits[i].At > 0.6f)
                    s.Hits.RemoveAt(i);
            if (up || now - s.DownAt < 0.2f)
                CshWatch(p, s, now);
            s.Hp = hp;
            s.Hold = Mathf.MoveTowards(s.Hold, up ? 1f : 0f, dt / (up ? 0.1f : 0.18f));
            return s;
        }

        /// New shots on it: the sparks of its blocks (Game.ParryHit's own colour and size) and its perfect parries.
        void CshWatch(Player p, CshState s, float now)
        {
            float reach = p.Def.BodyR + Game.ParryReachOf(p) + 40f, half = Game.ParryArc(p) + 0.25f;
            foreach (var fx in FxOf(FxKind.Spark))
            {
                if (fx.T > 0.12f || Mathf.Abs(fx.Radius - 9f) > 0.2f || Mathf.Abs(fx.Color.R - 0.55f) > 0.02f || Mathf.Abs(fx.Color.G - 0.9f) > 0.02f || CshSeen(s, fx))
                    continue;
                V2 d = fx.Pos - p.Disp;
                if (d.LengthSq > reach * reach || !MathX.AngleWithin(d.Angle, p.Aim, half))
                    continue;
                bool lead = now - s.BlockAt > 0.07f;
                if (lead)
                {
                    s.BlockAt = now;
                    s.HpWas = s.Hp;
                }
                s.Hits.Add(new CshHit { Fx = fx, At = now, Ang = d.Angle, Lead = lead, N = s.Count++ });
            }
            foreach (var fx in FxOf(FxKind.PerfectParry))
            {
                if (fx.T > 0.2f || (int)fx.Pos2.X != p.Id || CshSeen(s, fx))
                    continue;
                float ang = (fx.Pos - p.Disp).Angle;
                bool lead = now - s.PerfectAt > CshBurst;
                if (lead)
                {
                    s.PerfectAt = now; s.PerfectAng = ang;
                    s.PerfectLo = s.PerfectHi = 0f;
                }
                float off = MathX.WrapPi(ang - s.PerfectAng);
                s.PerfectLo = Mathf.Min(s.PerfectLo, off);
                s.PerfectHi = Mathf.Max(s.PerfectHi, off);
                s.Hits.Add(new CshHit { Fx = fx, At = now, Ang = ang, Perfect = true, Lead = lead, N = s.Count++ });
            }
        }

        static bool CshSeen(CshState s, Effect fx)
        {
            foreach (var h in s.Hits)
                if (ReferenceEquals(h.Fx, fx))
                    return true;
            return false;
        }

        // --- Drawing it ---------------------------------------------------------------------------------------------------------

        /// `p`'s shield: up, on its way down, or broken. False: nothing to draw.
        bool DrawClassShield(Player p)
        {
            if (!Ef3D || !CshHas(p) || p.Downed)
                return false;
            var st = CshOf(p);
            float now = st.Clock, down = st.Up ? 99f : now - st.DownAt;
            bool broken = st.Broken && !st.Up;
            if (!broken && down < 99f && down > CshDownTime)
                return false;
            var s = new CshAt
            {
                C = p.Disp, Now = now, Aim = p.Aim, Half = Game.ParryArc(p), R = p.Def.BodyR + Game.ParryReachOf(p), Hp = st.Hp, HpWas = st.HpWas,
                Up = now - st.UpAt, Down = down, Broke = broken ? now - st.BreakAt : 99f,
                Perfect = now - st.PerfectAt, PerfectAng = st.PerfectAng + (st.PerfectLo + st.PerfectHi) * 0.5f, Hits = st.Hits,
            };
            s.White = s.Perfect < 0.22f ? 1f - s.Perfect / 0.22f : 0f;
            switch (p.Kit)
            {
                case Kit.Soldier: s.Spark = CshAmber; DrawBreachShield(s); break;
                case Kit.Elementalist: s.Spark = CshFrost; DrawPrismWall(s); break;
                case Kit.Summoner: s.Spark = CshSpirit; DrawSpiritMaw(s); break;
                case Kit.Knight: s.Spark = CshGold; DrawOathshield(s); break;
                case Kit.Hemomancer: s.Spark = new Rgba(1f, 0.25f, 0.28f); DrawBloodVeil(s); break;
                case Kit.Engineer: s.Spark = CshIce; DrawHexWard(s); break;
                case Kit.Ninja: s.Spark = CshSealRed; DrawPaperSeals(s); break;
                default: s.Spark = CshRune; DrawRuneCircle(s); break;
            }
            if (!broken)
                CshHits(s);
            return true;
        }

        /// A class shield that breaks has its own pieces: the plain ones (FxKind.Shatter) aren't drawn for it.
        bool CshBroke(Effect fx)
        {
            if (fx.Radius > 3f)  // (a Bubble's, all the way round)
                return false;
            foreach (var p in game.Players.Values)
                if (p.ParryBroken > 0f && CshHas(p) && p.Pos.CloserThan(fx.Pos, 180f))
                    return true;
            return false;
        }

        /// What every shield shares: sparks where a shot lands; one glint for a perfect parry, small ones for the rest of its burst.
        void CshHits(in CshAt s)
        {
            foreach (var h in s.Hits)
            {
                float g = s.Now - h.At;
                if (!h.Perfect)
                    CshSparks(CshOn(s.C, h.Ang, s.R + 5f, 24f), h.Ang, g, h.Lead ? 7 : 4, 40f, s.Spark, h.N * 11);
                else if (s.Perfect < 0.4f && Mathf.Abs(MathX.WrapPi(h.Ang - s.PerfectAng)) > 0.12f)
                {
                    Vector3 q = CshOn(s.C, h.Ang, s.R + 6f, 27f);
                    CshGlint(q, h.Ang, g, 12f);
                    CshSparks(q, h.Ang, g, 5, 60f, CshIce, h.N * 11);
                }
            }
            if (s.Perfect < 0.4f)
            {
                Vector3 q = CshOn(s.C, s.PerfectAng, s.R + 7f, 26f);
                CshGlint(q, s.PerfectAng, s.Perfect, 22f);
                CshSparks(q, s.PerfectAng, s.Perfect, 12, 90f, s.Spark, 5);
            }
        }

        /// A glint: a four-pointed star standing across the shot's way, and a smaller one turned between its points.
        void CshGlint(Vector3 at, float ang, float age, float size)
        {
            if (age < 0f || age > 0.2f)
                return;
            float k = age / 0.32f, f = 1f - age / 0.2f, l = size * (0.7f + 0.6f * CshOut(k * 2f)) * (1f - k), w = 4.6f * Mathf.Min(1f, size / 22f) * f;
            Vector3 side = CshSide(ang);
            for (int i = 0; i < 4; i++)
            {
                float s = i < 2 ? 1f : -1f, q = i % 2 == 0 ? 1f : -1f;
                EfStick(at, at + (i % 2 == 0 ? side : CshUp) * (s * l * 1.5f), w, 0.2f, Rgba.White, CshHot.WithAlpha(0.2f));
                EfStick(at, at + (side * s + CshUp * (s * q)) * (l * 0.45f), w * 0.6f, 0.2f, Rgba.White, CshHot.WithAlpha(0.1f));
            }
            if (size > 15f)
                EfBall(CshXY(at), at.z, 5f * f, Rgba.White);
        }

        /// Sparks off a block, thrown along the shield's face, falling.
        void CshSparks(Vector3 at, float ang, float age, int n, float far, Rgba col, int seed)
        {
            const float life = 0.34f;
            if (age < 0f || age > life)
                return;
            float f = 1f - age / life;
            for (int i = 0; i < n; i++)
            {
                float a = ang + (i % 2 == 0 ? 1f : -1f) * (0.75f + 0.75f * CshHash(seed + i)), v = far * (0.4f + 0.9f * CshHash(seed + i + 30)), up = 20f + 90f * CshHash(seed + i + 60);
                EfStick(CshThrown(at, a, v, up, age, life), CshThrown(at, a, v, up, Mathf.Max(0f, age - 0.045f), life), 2.6f * f + 0.3f, 0.3f,
                    i % 3 == 0 ? Rgba.White : col.Mix(Rgba.White, 0.3f), col.WithAlpha(0.1f));
            }
        }

        static Vector3 CshThrown(Vector3 at, float a, float far, float up, float t, float life)
        {
            float d = far * CshOut(t / life);
            return new Vector3(at.x + Mathf.Cos(a) * d, at.y + Mathf.Sin(a) * d, Mathf.Max(0.6f, at.z + up * t - 380f * t * t));
        }

        // --- What the looks are made of -----------------------------------------------------------------------------------------

        static float CshHash(int i) => Hash01(i * 7.3f + 1.7f);
        static float CshOut(float x) => EaseOut3(Mathf.Clamp01(x));

        /// In, a little past, and back.
        static float CshBackIn(float x)
        {
            x = Mathf.Clamp01(x) - 1f;
            return 1f + 2.7f * x * x * x + 1.7f * x * x;
        }

        static Vector3 CshOn(V2 c, float a, float r, float z) => new Vector3(c.X + Mathf.Cos(a) * r, c.Y + Mathf.Sin(a) * r, Mathf.Max(0.5f, z));
        static V2 CshXY(Vector3 v) => new V2(v.x, v.y);
        static Vector3 CshAhead(float a, float z = 0f) => new Vector3(Mathf.Cos(a), Mathf.Sin(a), z);
        static Vector3 CshSide(float a) => new Vector3(-Mathf.Sin(a), Mathf.Cos(a), 0f);
        static Rgba CshBright(Rgba c, float k) => new Rgba(c.R * k, c.G * k, c.B * k, c.A);  // (over 1: its lit side doesn't go dull)

        void CshTri(Vector3 a, Vector3 b, Vector3 c, Rgba ca, Rgba cb, Rgba cc) => EfTriCam(EfCam(a), EfCam(b), EfCam(c), EfInk(ca), EfInk(cb), EfInk(cc));

        /// a and b along its foot, c and d along its top.
        void CshQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Rgba low, Rgba high)
        {
            CshTri(a, b, c, low, low, high);
            CshTri(a, c, d, low, high, high);
        }

        /// How bright the shots landing round this angle make it, 0 to 1.
        static float CshHeat(in CshAt s, float ang, float near)
        {
            float hot = 0f;
            foreach (var h in s.Hits)
            {
                float g = s.Now - h.At, d = MathX.WrapPi(h.Ang - ang) / near;
                if (!h.Perfect && g >= 0f && g < 0.24f)
                    hot = Mathf.Max(hot, Mathf.Exp(-d * d) * (1f - g / 0.24f));
            }
            return Mathf.Max(0.75f * hot, s.White);
        }

        /// How far up it is, 0 to 1 and a little past: `late` s behind the rest.
        static float CshGrow(in CshAt s, float late, float time = 0.13f) => s.Down < 90f ? CshLeave(s) : CshBackIn((s.Up - late) / time);
        static float CshLeave(in CshAt s) => 1f - CshOut(s.Down / 0.14f);

        /// Is piece i of n still whole? They're spent from the ends in, the middle one last.
        static bool CshWhole(int i, int n, float hp)
        {
            int mid = System.Math.Abs(i * 2 - (n - 1)) - (i * 2 < n - 1 ? 1 : 0);
            return mid < Mathf.CeilToInt(hp * n) || mid <= 0 && hp > 0f;
        }

        /// Nearly broken: it blinks red, as the plain gauge does.
        static Rgba CshWorn(in CshAt s, Rgba c) => s.Hp > 0.35f || MathX.Fmod(s.Now, 0.2f) > 0.1f ? c : CshWarn;

        /// The shield's own shove after a perfect parry: out and back.
        static float CshPunch(in CshAt s, float time) => s.Perfect < time ? Mathf.Sin(CshOut(s.Perfect / time) * MathX.Pi) : 0f;

        /// A ring of light off its face, after the shots it sent back.
        void CshRing(in CshAt s, float far, float tall, Rgba col, float time = 0.34f)
        {
            float g = s.Perfect / time;
            if (g < 1f)
                EfWave(s.C, s.R + far * CshOut(g), tall * (1f - g), col.WithAlpha(0.75f * (1f - g)), 34, s.Aim - s.Half * 1.15f, s.Half * 2.3f);
        }

        /// A torn-off plate in the air, tumbling and falling, `g` 0 to 1 through its flight.
        void CshPiece(in CshAt s, float ang, float z, float w, float h, Rgba face, Rgba rim, int seed, float g)
        {
            if (g >= 1f)
                return;
            float t = s.Broke, a = ang + (CshHash(seed) - 0.5f) * 0.5f * g, r = s.R + (22f + 40f * CshHash(seed + 1)) * CshOut(g);
            float up = Mathf.Max(2f, z + 70f * CshHash(seed + 2) * t - 210f * t * t), turn = t * (4f + 7f * CshHash(seed + 3)) * (CshHash(seed + 4) > 0.5f ? 1f : -1f);
            Vector3 m = CshOn(s.C, a, r, up), x = CshSide(a) * Mathf.Cos(turn) + CshAhead(a) * (Mathf.Sin(turn) * 0.6f) + CshUp * (Mathf.Sin(turn) * 0.8f);
            Vector3 y = Vector3.Cross(x, CshAhead(a + 0.4f * turn, 0.2f)).normalized * (h * (1f - 0.35f * g));
            x = x.normalized * (w * (1f - 0.35f * g));
            float al = 1f - g * g;
            Vector3 p0 = m - x - y, p1 = m + x - y, p2 = m + x + y, p3 = m - x + y;
            EfSolidAt(CshXY(m));
            CshQuad(p0, p1, p2, p3, face.WithAlpha(face.A * al), face.Mix(Rgba.White, 0.2f).WithAlpha(face.A * al));
            EfSolidDone();
            Rgba e = rim.WithAlpha(rim.A * al);
            EfStick(p0, p1, 1.4f, 1.4f, e, e);
            EfStick(p1, p2, 1.4f, 1.4f, e, e);
            EfStick(p2, p3, 1.4f, 1.4f, e, e);
            EfStick(p3, p0, 1.4f, 1.4f, e, e);
        }

        /// Broken: a thin rail on the floor that fills until it's back.
        void CshRail(in CshAt s, Rgba col)
        {
            if (s.Broke < 0.45f)
                return;
            float back = Mathf.Clamp01(s.Broke / Game.ParryBreakTime);
            IndBand(s.C, s.R + 1f, 2f, s.Aim - s.Half, s.Half * 2f, 1.5f, 3f, CshWarn.WithAlpha(0.2f), CshWarn.WithAlpha(0.3f));
            IndBand(s.C, s.R + 1f, 2f, s.Aim - s.Half * back, s.Half * 2f * back, 1.5f, 5f, CshWarn.Mix(col, back).WithAlpha(0.7f), CshHot.WithAlpha(0.6f));
        }

        // --- The body: one pose a class, held still for as long as the shield is up ------------------------------------------------

        struct CshPose
        {
            public float X, Y, Z, Twist, Lean, Crouch;  // the left hand (KtLeft's frame), the chest (degrees), the hips down
        }

        static CshPose CshPoseOf(Kit kit)
        {
            switch (kit)
            {
                case Kit.Soldier: return new CshPose { X = 19f, Y = -5f, Z = 30f, Twist = 22f, Lean = 15f, Crouch = 7f };      // shoulder in behind the plates
                case Kit.Elementalist: return new CshPose { X = 22f, Y = -4f, Z = 37f, Twist = 26f, Lean = 2f, Crouch = 3f };   // an open palm holding it up
                case Kit.Summoner: return new CshPose { X = 21f, Y = -9f, Z = 41f, Twist = 10f, Lean = 12f, Crouch = 5f };     // a hand on the beast's brow
                case Kit.Knight: return new CshPose { X = 20f, Y = -2f, Z = 27f, Twist = 34f, Lean = 17f, Crouch = 8f };       // the shoulder driven in
                case Kit.Hemomancer: return new CshPose { X = 17f, Y = -11f, Z = 43f, Twist = 6f, Lean = -7f, Crouch = 1f };   // up, the hand it hangs from
                case Kit.Engineer: return new CshPose { X = 22f, Y = -5f, Z = 30f, Twist = 18f, Lean = 11f, Crouch = 5f };     // a fist at the projector
                case Kit.Ninja: return new CshPose { X = 15f, Y = -1f, Z = 23f, Twist = 40f, Lean = 7f, Crouch = 9f };         // low and side on, the hand sign that holds them
                default: return new CshPose { X = 23f, Y = -2f, Z = 32f, Twist = 30f, Lean = -2f, Crouch = 1f };                // an arm out at the circle's middle
            }
        }

        /// How far into its pose `p` is, 0 to 1.
        float CshHold(Player p) => PwLone || drawingStatue || !CshHas(p) ? 0f : GlSmooth(CshOf(p).Hold);

        /// Its hand is wanted elsewhere: it comes back into its pose from there.
        void CshLetGo(Player p)
        {
            if (CshHold(p) > 0f)
                CshOf(p).Hold = 0f;
        }

        /// The classes that share their gestures (CgOf, SharedCasts.cs): the pose, with no ability's gesture on. False: not behind a shield.
        bool CshBody(Player p, float[] now)
        {
            float k = CshHold(p);
            if (k <= 0f)
                return false;
            var q = CshPoseOf(p.Kit);
            System.Array.Clear(now, 0, KtN);
            now[KtLeft] = q.X; now[KtLeft + 1] = q.Y; now[KtLeft + 2] = q.Z;
            now[KtGrip] = k;
            now[KtTwist] = q.Twist * k; now[KtLean] = q.Lean * k; now[KtCrouch] = q.Crouch * k;
            return true;
        }

        /// The Summoner (SummonerMoves.cs): from the pose `v` has into this one.
        void CshSummonerBody(Player p, float[] v)
        {
            float k = CshHold(p);
            if (k <= 0f)
                return;
            var q = CshPoseOf(p.Kit);
            v[KtLeft] = Mathf.Lerp(v[KtLeft], q.X, k);
            v[KtLeft + 1] = Mathf.Lerp(v[KtLeft + 1], q.Y, k);
            v[KtLeft + 2] = Mathf.Lerp(v[KtLeft + 2], q.Z, k);
            v[KtGrip] = Mathf.Lerp(v[KtGrip], 0f, k);
            v[KtTwist] = Mathf.Lerp(v[KtTwist], q.Twist, k);
            v[KtLean] = Mathf.Lerp(v[KtLean], q.Lean, k);
            v[KtCrouch] = Mathf.Lerp(v[KtCrouch], q.Crouch, k);
        }

        const float CshSdHeld = 0.6f, CshSdTime = 0.8f;  // the Soldier's move: held until, over at
        static SdMove cshSoldierMove;                    // (made when first asked for: it's built from SoldierCasts.cs's own)

        static SdKey CshSdKey(float at, float on)
        {
            var q = CshPoseOf(Kit.Soldier);
            return on > 0f ? Sk(at, q.Twist * Mathf.Deg2Rad, q.Lean * Mathf.Deg2Rad, q.Crouch, 0f, q.X, q.Y, q.Z, -1f, 0f) : Sk(at, 0f, 0f, 0f, 0f, 12f, -6f, 24f, -1f, 0f);
        }

        /// The Soldier (SoldierPose3D.cs): a move that stays at its held key while the shield is up, unless it's throwing or calling something in.
        void CshSoldierBody(Player p, SdBody b)
        {
            if (PwLone || drawingStatue || !CshHas(p))
                return;
            if (cshSoldierMove == null)
                cshSoldierMove = new SdMove { Keys = new[] { CshSdKey(0f, 0f), CshSdKey(0.11f, 1f), CshSdKey(CshSdHeld, 1f), CshSdKey(CshSdTime, 0f) } };
            if (b.Move != cshSoldierMove && SdActOf(b) >= 0f)
                return;
            var s = CshOf(p);
            float since = s.Clock - (s.Up ? s.UpAt : s.DownAt);
            if (!s.Up && (since > CshSdTime - CshSdHeld || b.Move != cshSoldierMove))
                return;
            b.Move = cshSoldierMove; b.Call = false;
            b.ActAt = s.Clock - (s.Up ? Mathf.Min(0.4f, since) : CshSdHeld + since);
        }
    }
}
