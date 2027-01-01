using UnityEngine;

namespace Arena
{
    /// The Blood Lash in the 3D view (its rules: Core/BloodLash.cs; its poses in time: Core/BloodLashMotion.cs; what was picked: Docs/BloodLashRework.md).
    ///   - The body: BloodLashMotion's poses are HmClips (HemoClips.cs). They have none at 0, so each is laid on from the pose it starts in (BlLay).
    ///   - The whip: every joint goes the way the grip did a moment ago, later the further out (BlCurve), so it follows from the hand's real path at any frame rate: the
    ///     grip is kept every BlStep s of the move's own time. Slack, it sinks to the floor; in Viper its end is held to whoever it bites (FxKind.LashMark).
    ///   - BlHold (DrawMeleeHeldIdle): the grip in its hand and the lash joint by joint. BlSheet: the blood it leaves where it has just been.
    ///   - BlEvents: what a move does by itself (a crack, a ripple down the floor), as its time comes: marks, drawn by BloodLashFxLook.cs.
    public partial class ArenaApp
    {
        const int BlJoints = 84, BlKept = 48, BlLines = 12;
        const float BlStep = 0.0085f, BlGrip = 10f;  // s of a move's time between the grips kept; the grip's length, units

        struct BlHandWas { public Vector3 At; public float Round, Up; }  // the hand (px, z up) and which way the grip points (degrees, in the arena)

        /// One player's whip.
        sealed class BlWhip
        {
            public float Seen = -99f;              // the clock as last seen
            public double Clock;                   // ... and the moves' own time, run on: as fast as the move plays
            public long Kept = -1;                 // how many steps of it are in Was
            public readonly BlHandWas[] Was = new BlHandWas[BlKept];
            public BlHandWas Now;
            public readonly Vector3[] Line = new Vector3[BlJoints + 1];
            public readonly Vector3[][] Lines = new Vector3[BlLines][];  // the last of them, and how much each leaves in the air
            public readonly float[] Left = new float[BlLines];
            public readonly float[] V = new float[KtN];   // the whip's own channels now (BloodLashMotion.Move.Whip)
            public readonly float[] Pose = new float[KtN];  // its owner's pose as last seen
            public KtClip Lay;
            public BloodLashMotion.Move Move;
            public Effect Step;                    // ... as it came in
            public float T, Pace = 1f, Far = 1f;   // how far into the move, how fast it plays, its reach against the weapon's own
            public Vector3 Base; public float Aim;  // where its owner stood, and faced
            public int Bites;                      // Viper: how many, and who each is for
            public readonly int[] Who = new int[BloodLashMotion.Bites];
            public readonly Vector3[] At = new Vector3[BloodLashMotion.Bites];
        }

        static KtClip blRest, blWhipRest;
        static KtClip BlRest => blRest ?? (blRest = new KtClip(BloodLashMotion.Guard));
        static KtClip BlWhipRest => blWhipRest ?? (blWhipRest = new KtClip(BloodLashMotion.WhipGuard));
        static readonly KtClip[] blWhips = new KtClip[1 + BloodLashMotion.Count];
        static KtClip BlWhipOf(BloodLashMotion.Move m) => blWhips[(int)m.Id] ?? (blWhips[(int)m.Id] = new KtClip(m.Whip));

        static bool BlIsMove(HmMove m) => m >= HmMove.LashFlay && m <= HmMove.LashThousand;

        /// `c` from the pose `now`: what it has no poses for eases to the guard's. Turns go the short way round.
        static KtClip BlLay(KtClip c, KtClip guard, float[] now)
        {
            var o = new KtClip("") { End = c.End };
            for (int k = 0; k < KtN; k++)
            {
                float first = c.T[k] != null ? c.V[k][0] : guard.At(k, 0f, 0f), from = now[k];
                if (k == KtYaw || k == KtBlade)
                    from -= 360f * Mathf.Round((from - first) / 360f);
                o.T[k] = new System.Collections.Generic.List<float> { 0f };
                o.V[k] = new System.Collections.Generic.List<float> { from };
                if (c.T[k] == null)
                {
                    o.T[k].Add(0.14f);
                    o.V[k].Add(first);
                    continue;
                }
                for (int i = 0; i < c.T[k].Count; i++)
                    if (c.T[k][i] > 0.001f)
                    {
                        o.T[k].Add(c.T[k][i]);
                        o.V[k].Add(c.V[k][i]);
                    }
            }
            return o;
        }

        // --- What starts a move (HmSee) ---

        void BlSee(Effect fx)
        {
            if (fx.Kind == FxKind.LashMark)
            {
                var q = BlbOwner((int)fx.Pos2.X);
                int i = (int)fx.Pos2.Y;
                if (q == null || !HmHas(q) || i < 0 || i >= BloodLashMotion.Bites)
                    return;
                var w = HmBodyOf(q).Whip;
                w.Who[i] = Mathf.RoundToInt(fx.Radius);
                w.At[i] = new Vector3(fx.Pos.X, fx.Pos.Y, 26f);
                w.Bites = Mathf.Max(w.Bites, i + 1);
                return;
            }
            int code = Mathf.RoundToInt(fx.Radius);
            var p = BlbOwner(code / 10);
            var m = BloodLashMotion.Of(code % 10);
            if (p == null || m == null || !HmHas(p))
                return;
            float pace = m.Len / Mathf.Max(0.08f, fx.Dur - Game.LashFxTail);
            HmPlay(p, HmMove.LashFlay + (code % 10 - 1), fx.T, pace);
            var whip = HmBodyOf(p).Whip;
            whip.Lay = BlLay(BlWhipOf(m), BlWhipRest, whip.V);
            whip.Move = m;
            whip.Step = fx;
            whip.T = fx.T * pace;
            whip.Pace = pace;
            whip.Far = (fx.Pos2 - fx.Pos).Length / m.Reach;
            whip.Bites = 0;
        }

        /// The parry took the move back.
        void BlDrop(HmBody b)
        {
            if (BlIsMove(b.Move))
            {
                System.Array.Copy(b.K.Now, b.K.From, KtN);
                b.Move = HmMove.None;
                b.Began = KtClock;
            }
            b.Whip.Move = null;
        }

        // --- Where it is ---

        static BlHandWas BlHandOf(float[] v, V2 at, float aim, float u)
        {
            Vector3 h = KtAt(v, at, aim, u, KtV(v, KtHand));
            return new BlHandWas { At = h, Round = v[KtBlade] + v[KtYaw] + aim * Mathf.Rad2Deg, Up = v[KtBlade + 1] - v[KtPitch] };
        }

        readonly float[] blV = new float[KtN], blWas = new float[KtN];

        /// HmTick, once its pose is made (`first`: nothing to go on from).
        void BlTick(Player p, HmBody b, bool first, float u)
        {
            var w = b.Whip;
            float now = KtClock, dt = now - w.Seen;
            var v = b.K.Now;
            V2 at = p.Disp;
            if (first || w.Kept < 0 || dt < 0f || dt > 0.3f || (w.Base - new Vector3(at.X, at.Y, 0f)).magnitude > 160f)
            {
                w.Now = BlHandOf(v, at, p.Aim, u);
                for (int i = 0; i < BlKept; i++)
                    w.Was[i] = w.Now;
                w.Kept = BlKept;
                w.Clock = (double)BlKept * BlStep;
                w.Move = null;
                for (int k = 0; k < KtN; k++)
                    w.V[k] = BlWhipRest.At(k, 0f, 0f);
                System.Array.Clear(w.Left, 0, BlLines);
                dt = 0f;
                System.Array.Copy(v, blWas, KtN);
            }
            else
                System.Array.Copy(w.Pose, blWas, KtN);
            w.Seen = now;
            float pace = w.Move != null ? w.Pace : 1f, ran = dt <= 0f ? 0f : w.Move != null ? Mathf.Clamp(w.Step.T * pace - w.T, 0f, 0.3f) : dt, t0 = w.T, aim0 = dt > 0f ? w.Aim : p.Aim;
            V2 at0 = new V2(w.Base.x, w.Base.y);
            if (dt <= 0f)
                at0 = at;
            double end = w.Clock + ran;  // (by the effect's own age: the host's blows don't wait for a held picture)
            if (w.Move != null)
                w.T += ran;
            bool posed = w.Move != null && b.Lay != null && BlIsMove(b.Move) && (int)(b.Move - HmMove.LashFlay) + 1 == (int)w.Move.Id;
            for (double c = (w.Kept + 1) * (double)BlStep; c <= end && ran > 0f; c += BlStep)
            {
                float back = (float)(end - c), f = 1f - back / ran, t = w.T - back;
                BlWhipAt(w, t, BlStep);
                // (between two frames: the move's own poses, or halfway from one to the other)
                bool own = posed && t > 0.05f && t < b.Lay.End;
                for (int k = 0; k < KtN; k++)
                    blV[k] = own ? b.Lay.At(k, t, 0f) : blWas[k] + (v[k] - blWas[k]) * f;
                if (!own)
                {
                    blV[KtYaw] = blWas[KtYaw] + BlShort(v[KtYaw] - blWas[KtYaw]) * f;
                    blV[KtBlade] = blWas[KtBlade] + BlShort(v[KtBlade] - blWas[KtBlade]) * f;
                }
                w.Now = BlHandOf(blV, V2.Lerp(at0, at, f), aim0 + MathX.WrapPi(p.Aim - aim0) * f, u);
                BlWrap(w);
                w.Kept++;
                w.Was[w.Kept % BlKept] = w.Now;
                w.Clock = c;
                int line = (int)(w.Kept % BlLines);
                w.Left[line] = w.V[KtCut];
                if (w.Left[line] > 0.02f)
                    BlCurve(w, t, w.Lines[line] ?? (w.Lines[line] = new Vector3[BlJoints + 1]));
            }
            w.Clock = end;
            w.Base = new Vector3(at.X, at.Y, 0f);
            w.Aim = p.Aim;
            BlWhipAt(w, w.T, Mathf.Min(dt, BlStep));
            w.Now = BlHandOf(v, at, p.Aim, u);
            BlWrap(w);
            for (int i = 0; i < w.Bites; i++)
                if (game.Enemies.TryGetValue(w.Who[i], out var e) && e.Hp > 0f)
                    w.At[i] = new Vector3(e.Disp.X, e.Disp.Y, 26f);
            BlCurve(w, w.T, w.Line);
            System.Array.Copy(v, w.Pose, KtN);
            if (w.Move == null)
                return;
            BlEvents(p, w, t0, w.T);
            if (w.T > w.Move.Len + 0.3f)
                w.Move = null;
        }

        static float BlShort(float deg) => deg - 360f * Mathf.Round(deg / 360f);

        /// The newest grip's turn, on from the one before it: never the long way round.
        static void BlWrap(BlWhip w)
        {
            float was = w.Was[w.Kept % BlKept].Round;
            w.Now.Round = was + BlShort(w.Now.Round - was);
        }

        /// The whip's own channels at `t` of its move; with none, easing to rest.
        static void BlWhipAt(BlWhip w, float t, float dt)
        {
            for (int k = 0; k < KtN; k++)
                if (BlWhipRest.T[k] != null)
                    w.V[k] = w.Move != null ? w.Lay.At(k, t, 0f) : w.V[k] + (BlWhipRest.At(k, 0f, 0f) - w.V[k]) * (1f - Mathf.Exp(-10f * dt));
            if (w.Move == null)
                w.V[KtCut] = 0f;
        }

        /// The grip's way at `back` s of the move's time ago.
        static Vector3 BlWay(BlWhip w, double at)
        {
            double f = at / BlStep;
            long i = (long)System.Math.Floor(f);
            if (i < w.Kept - BlKept + 2)
                return KtWay(w.Was[(w.Kept + 1) % BlKept].Round, w.Was[(w.Kept + 1) % BlKept].Up);
            BlHandWas a, b;
            float u;
            if (i >= w.Kept)
            {
                a = w.Was[w.Kept % BlKept]; b = w.Now;
                double whole = w.Clock - w.Kept * (double)BlStep;
                u = whole > 1e-6 ? Mathf.Clamp01((float)((at - w.Kept * (double)BlStep) / whole)) : 1f;
            }
            else
            {
                a = w.Was[i % BlKept]; b = w.Was[(i + 1) % BlKept];
                u = (float)(f - i);
            }
            return KtWay(a.Round + (b.Round - a.Round) * u, a.Up + (b.Up - a.Up) * u);
        }

        /// Viper: how far the tip is held to whoever it's biting, and where that is.
        static float BlHeldAt(BlWhip w, float t, out Vector3 at, out float bow)
        {
            at = Vector3.zero;
            bow = 0f;
            if (w.Move == null || w.Move.Id != LashMove.Viper || w.Bites == 0)
                return 0f;
            float a = BloodLashMotion.BiteAt, gap = BloodLashMotion.BiteEvery, last = a + gap * (w.Bites - 1) + 0.03f;
            float held = KtSoft((t - a + 0.05f) / 0.05f) * (1f - KtSoft((t - last) / 0.1f));
            if (held <= 0f)
                return 0f;
            float x = Mathf.Clamp((t - a) / gap, 0f, Mathf.Max(0f, w.Bites - 1.001f));
            int i = (int)x, j = Mathf.Min(i + 1, w.Bites - 1);
            float e = KtSoft((x - i - 0.15f) / 0.85f), arc = i == j ? 0f : Mathf.Sin(MathX.Pi * e);
            Vector3 home = new Vector3(w.Base.x, w.Base.y, 30f), to = Vector3.Lerp(w.At[i], w.At[j], e), back = home - to;
            at = to + back.normalized * (Mathf.Min(w.Who[i] == w.Who[j] ? 74f : 46f, back.magnitude * 0.5f) * arc) + new Vector3(0f, 0f, 22f * arc);  // (drawn back between two bites)
            bow = 62f * Mathf.Sin((t - a) / gap * MathX.Pi);
            return held;
        }

        /// Its line now (t: into its move), grip to tip.
        void BlCurve(BlWhip w, float t, Vector3[] to)
        {
            float u = MsHeroU, len = w.V[KtHand] * (w.Move != null ? w.Far : 1f), lag = w.V[KtHand + 1], slack = Mathf.Clamp01(w.V[KtHand + 2]), ds = len / BlJoints;
            double now = w.Kept * (double)BlStep > w.Clock ? w.Kept * (double)BlStep : w.Clock;
            float held = BlHeldAt(w, t, out Vector3 bite, out float bow);
            Vector3 grip = KtWay(w.Now.Round, w.Now.Up);
            if (held > 0f)
                grip = Vector3.Lerp(grip, (bite - w.Now.At).normalized, held * 0.85f).normalized;
            Vector3 root = w.Now.At + grip * (BlGrip * u), p = root;
            float clock = (float)(w.Clock % 628.0);
            for (int i = 0; i <= BlJoints; i++)
            {
                to[i] = p;
                float f = (i + 0.5f) / BlJoints;
                Vector3 d = BlWay(w, now - lag * Mathf.Pow(f, 1.25f) * 1.6f);
                if (slack > 0f)
                {
                    float g = slack * (55f * Mathf.Sin(f * 8.5f + 0.6f) * f + 7f * Mathf.Sin(clock * 2.1f + f * 5f) * f) * Mathf.Deg2Rad, c = Mathf.Cos(g), s = Mathf.Sin(g);
                    d = new Vector3(d.x * c - d.y * s, d.x * s + d.y * c, d.z - slack * (0.35f + 3f * f)).normalized;
                }
                Vector3 q = p + d * ds;
                if (q.z < 2.4f)  // along the floor
                {
                    float dz = 2.4f - p.z, flat = Mathf.Sqrt(Mathf.Max(0.05f, ds * ds - dz * dz)), l = Mathf.Sqrt(d.x * d.x + d.y * d.y);
                    q = l < 0.02f ? p + new Vector3(flat, 0f, dz) : p + new Vector3(d.x / l * flat, d.y / l * flat, dz);
                }
                p = q;
            }
            if (held <= 0f)
                return;
            Vector3 go = bite - root, side = new Vector3(-go.y, go.x, 0f).normalized;
            for (int i = 0; i <= BlJoints; i++)
            {
                float f = i / (float)BlJoints;
                Vector3 q = Vector3.Lerp(root, bite, f) + (side * bow + new Vector3(0f, 0f, Mathf.Abs(bow) * 0.35f)) * Mathf.Sin(MathX.Pi * f);
                q.z = Mathf.Max(2.4f, q.z);
                to[i] = Vector3.Lerp(to[i], q, held);
            }
        }

        // --- Drawn ---

        /// DrawMeleeHeldIdle: the grip in its hand, the lash joint by joint along its line. False: this figure doesn't move that way.
        bool BlHold(Player p)
        {
            if (!HmOn(p))
                return false;
            if (!WpPose(p.Disp, 1f, "LashGrip", p))
                return false;
            var b = HmBodyOf(p);
            var w = b.Whip;
            var v = b.K.Now;
            float u = p.Def.BodyR / 18f * MsHeroU;
            if (wpBodies.TryGetValue(p.Id, out var figure) && figure.R.sqrMagnitude > 1f)
            {
                ksShR = figure.R; ksShL = figure.L;
            }
            KtAxes(p.Aim, out V2 dir, out V2 side);
            Vector3 o = new Vector3(p.Disp.X, p.Disp.Y, 0f);
            System.Func<Vector3, Vector3> local = d => new Vector3(d.x * dir.X + d.y * dir.Y, d.x * side.X + d.y * side.Y, d.z);
            Vector3 hr = KsHand(v, KtHand), hl = KsHand(v, KtLeft), root = local(w.Line[0] - o), hand = local(w.Now.At - o), off = KsOut(v, hr, u) - hand;  // (the arm is only so long)
            Vector3 way = KtUnturn(v, (root - hand).normalized);
            float heat = Mathf.Clamp01(w.V[KtRoll]), thick = w.V[KtPitch], whole = 0f;
            wpHot = default(Rgba);
            KsPart("LashGrip", hr, way, 0f, 1.25f, u, dir, side);
            for (int i = 1; i <= BlJoints; i++)
                whole += (w.Line[i] - w.Line[i - 1]).magnitude;
            int n = Mathf.Clamp(Mathf.RoundToInt(whole / (8.5f * Mathf.Sqrt(thick))), 8, 130), at = 1;
            float gone = 0f, step = whole / n;
            Vector3 from = w.Line[0];
            for (int i = 1; i <= n; i++)
            {
                float want = step * i;
                while (at < BlJoints && gone + (w.Line[at] - w.Line[at - 1]).magnitude < want)
                {
                    gone += (w.Line[at] - w.Line[at - 1]).magnitude;
                    at++;
                }
                Vector3 seg = w.Line[at] - w.Line[at - 1], to = w.Line[at - 1] + seg * Mathf.Clamp01((want - gone) / Mathf.Max(0.01f, seg.magnitude));
                float f = i / (float)n, wide = (1.75f - 0.85f * f) * thick;
                Vector3 a = local(from - o) + off * (1f - (i - 1f) / n), d = local(to - o) + off * (1f - f) - a;
                from = to;
                float len = d.magnitude;
                if (len < 0.3f)
                    continue;
                wpHot = heat > 0.02f ? BlGlow.Mix(BlWhite, 0.35f + 0.5f * f).WithAlpha(heat * (0.35f + 0.5f * f)) : default(Rgba);
                Vector3 fig = KsFig(v, a, u), x = KtUnturn(v, d / len);
                if (i < n)
                    KtPart("LashLink", fig, x, i * 1.1f, len / (10f * wide * u), u, dir, side, wide);
                else
                    KtPart("LashTip", fig, x, 0f, 1f, u, dir, side, 1.5f * thick);
            }
            wpHot = default(Rgba);
            KtArm(1, hr, way, u, dir, side);
            KtArm(-1, hl, KtWay(20f, 20f), u, dir, side);
            WpDone();
            return true;
        }

        /// The sheet of blood its outer part leaves where it has just been: thin, torn, brightest along the tip's way.
        void BlSheet(BlWhip w, bool glow)
        {
            const int old = BlLines - 1, skip = 3, n = BlJoints;
            float lit = w.V[KtCut];
            for (int i = 0; i < old; i++)
                lit = Mathf.Max(lit, w.Left[i]);
            if (lit < 0.02f)
                return;
            EfBegin(new V2(w.Base.x, w.Base.y), 24f);
            var was = w.Line;
            float atNow = (float)(w.Clock / BlStep - w.Kept);  // (how far on from the newest kept it is)
            for (int k = 0; k < old; k++)
            {
                int line = (int)((w.Kept - k) % BlLines);
                float e = w.Left[line], a0 = Mathf.Clamp01(1f - (k == 0 ? 0f : k - 1f + atNow) / old), a1 = Mathf.Clamp01(1f - (k + atNow) / old);
                if (e <= 0.02f || w.Lines[line] == null)
                {
                    if (w.Lines[line] != null)
                        was = null;
                    continue;
                }
                var then = w.Lines[line];
                if (was == null)
                {
                    was = then;
                    continue;
                }
                float torn = (w.Kept - k) * BlStep * 60f % MathX.Tau;
                for (int i = n * 3 / 10; i + skip <= n; i += skip)
                {
                    Vector3 p = was[i], q = was[i + skip], r = then[i + skip], s = then[i];
                    float go = (q - r).magnitude, f = (i + skip) / (float)n, f0 = i / (float)n;
                    if (go < 1.5f || go > 130f)
                        continue;
                    float much = Mathf.Clamp01(go / 9f) * e, tear = 0.72f + 0.28f * Mathf.Sin(i * 1.9f + torn), edge = f * f, most = (glow ? 0.2f : 0.74f) * much * tear;
                    Rgba c0 = glow ? BlGlow : BlDeep.Mix(BlWet, edge), c1 = glow ? BlGlow : c0.Mix(BlPink, edge * edge * 0.5f);
                    Vector3 mid = (p + r) * 0.5f;
                    EfSliceAt(new V2(mid.x, mid.y));
                    EfQuadCam(EfCam(p), EfCam(q), EfCam(r), EfCam(s), EfInk(c0.WithAlpha(most * f0 * f0 * a0)), EfInk(c1.WithAlpha(most * edge * a0)), EfInk(c1.WithAlpha(most * edge * a1)), EfInk(c0.WithAlpha(most * f0 * f0 * a1)));
                }
                Vector3 tip = was[n], tail = then[n];
                float far = (tip - tail).magnitude;
                if (far > 1f && far < 160f)
                {
                    Rgba c = glow ? BlGlow : BlPink;
                    float wide = glow ? 13f : 4.6f, a = glow ? 0.34f : 0.95f;
                    EfBar(tip, tail, wide * a0, wide * a1, c.WithAlpha(a * a0 * e), c.WithAlpha(a * a1 * e));
                    if (!glow)
                        EfBar(tip, tail, 1.9f * a0, 1.9f * a1, BlWhite.WithAlpha(a0 * e), BlWhite.WithAlpha(a1 * e));
                }
                was = then;
            }
            EfEnd();
        }

        // --- What a move does by itself ---

        /// `p`'s whip went from `t0` to `t1` of its move.
        void BlEvents(Player p, BlWhip w, float t0, float t1)
        {
            System.Func<float, bool> due = t => t > t0 && t <= t1;
            V2.Axes(p.Aim, out V2 dir, out V2 side);
            float far = w.Far;
            System.Func<float, float, float, Vector3> at = (x, y, z) => new Vector3(p.Disp.X + (dir.X * x + side.X * y) * far, p.Disp.Y + (dir.Y * x + side.Y * y) * far, z);
            Vector3 tip = w.Line[BlJoints];
            bool mine = p.Id == game.MyId;
            switch (w.Move.Id)
            {
                case LashMove.Flay:
                    if (due(0.255f)) BlCrackAt(tip, 1f);
                    break;
                case LashMove.Undertow:
                    for (int i = 0; i < 14; i++)
                        if (due(0.16f + 0.36f * i / 14f))
                            BlMarkAt(BlMarkKind.Dust, new Vector3(tip.x, tip.y, 2f), 1f, 0.5f);
                    break;
                case LashMove.Viper:
                    for (int i = 0; i < BloodLashMotion.Bites; i++)
                        if (due(BloodLashMotion.BiteAt + BloodLashMotion.BiteEvery * i))
                            BlCrackAt(i < w.Bites ? w.At[i] + new Vector3(0f, 0f, 2f) : tip, 0.8f);
                    break;
                case LashMove.Crossfang:
                    for (int i = 0; i < 2; i++)
                        if (due(w.Move.Cracks[i]))
                        {
                            BlCrackAt(at(168f, 0f, 24f), i == 0 ? 1.1f : 1.35f);
                            BlCross(at, i == 0 ? -1f : 1f, 1f);
                            if (mine) ClipBlow(0f, 2.5f);
                        }
                    break;
                case LashMove.SpineSplitter:
                    if (due(w.Move.Cracks[0]))
                    {
                        BlCrackAt(at(226f, 0f, 10f), 1.3f);
                        BlMarkAt(BlMarkKind.Rift, at(40f, 0f, 0f), 1f, 1.2f).B = at(236f, 0f, 0f);
                        BlMarkAt(BlMarkKind.Ring, at(30f, 0f, 2f), 50f, 0.95f);
                        var pts = new Vector3[17];
                        for (int i = 0; i < pts.Length; i++)
                            pts[i] = at(44f + 11.5f * i, (i % 2 == 0 ? 6f : -6f) + 3f * EfNoise(i * 7), 0f);
                        BlThornsAt(pts, 58f, 0.4f, 0.011f, dir);
                        if (mine) ClipBlow(0.02f, 6f);
                    }
                    break;
                case LashMove.ThousandLashes:
                    for (int i = 0; i < BloodLashMotion.Lashes; i++)
                        if (due(BloodLashMotion.LashesAt + BloodLashMotion.LashesEvery * i))
                        {
                            BlCrackAt(tip, 0.75f);
                            BlSlit(at, i);
                        }
                    if (due(BloodLashMotion.FinaleAt))
                    {
                        BlCrackAt(at(160f, 0f, 20f), 2.2f);
                        BlCross(at, 1f, 1.5f);
                        BlCross(at, -1f, 1.5f);
                        BlMarkAt(BlMarkKind.Ring, at(BloodLashMotion.FinaleAhead, 0f, 2f), 140f * far, 0.95f);
                        BlMarkAt(BlMarkKind.Pool, at(BloodLashMotion.FinaleAhead, 0f, 0f), 84f * far, 1.5f);
                        if (mine) ClipBlow(0.05f, 11f);
                    }
                    break;
            }
        }

        /// FxKind.LashHit, your own (ClipFeel.cs): the first a lash strikes harder than the rest.
        void BlBlow(int code)
        {
            bool first = code < Game.LashHitMore;
            switch (code % Game.LashHitMore)
            {
                case (int)LashMove.Viper: ClipBlow(0.014f, 3.5f); break;
                case (int)LashMove.Crossfang: ClipBlow(first ? 0.05f : 0.006f, first ? 6f : 1f); break;
                case (int)LashMove.SpineSplitter: ClipBlow(first ? 0.08f : 0.01f, first ? 10f : 2f); break;
                case (int)LashMove.ThousandLashes: ClipBlow(first ? 0.006f : 0f, first ? 2.5f : 0f); break;
                case Game.LashHitFinale: ClipBlow(first ? 0.13f : 0.01f, first ? 16f : 3f); break;
                default: ClipBlow(first ? 0.045f : 0.008f, first ? 5f : 1.5f); break;
            }
        }
    }
}
