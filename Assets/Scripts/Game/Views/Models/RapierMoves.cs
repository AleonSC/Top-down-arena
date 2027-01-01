using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Rapier's moves on the figure (Docs/RapierRework.md), and the light they leave. Each move's poses are Core/RapierMotion.cs's, the ones the host times the
    /// hits from, laid on from wherever the last move left off (KnightMoves.cs KmLay). The rapier itself: Game/RapierLook.cs.
    ///   - RpDraw (KtTrails): what RpSee lists for each move (stabs, the coil and flick of Envelop, glints, petals, ...), the Flourish's crescents, the Passata's
    ///     marks, and a mark on each enemy struck. What belongs to a place stays where the knight stood when it happened (RpTrace).
    ///   - RpBlow: your own hits' hit-stop and shake, as RapierMotion says (ClipFeel.cs).
    public partial class ArenaApp
    {
        static readonly Rgba RpPale = new Rgba(0.95f, 0.92f, 1f), RpBlush = new Rgba(1f, 0.9f, 0.92f), RpDust = new Rgba(0.62f, 0.58f, 0.62f);
        Rgba rpCol, rpHot;  // the light of what is being drawn, and the white of it

        void RpTint(Rgba col)
        {
            rpCol = col; rpHot = SameRgb(col, Game.RapierRose) ? RpBlush : RpPale;
        }

        static KmSet RpSet()
        {
            var clips = new string[RapierMotion.Guards.Length + RapierMotion.Count];
            RapierMotion.Guards.CopyTo(clips, 0);
            for (int i = 1; i <= RapierMotion.Count; i++)
                clips[RapierMotion.Guards.Length - 1 + i] = RapierMotion.Of(i).Body;
            return new KmSet(clips) { Guards = RapierMotion.Guards.Length, Laid = true, OneHand = true, HandOwn = true, Slip = 2f, Wide = 46f, Light = new Rgba(0.95f, 0.92f, 1f), Deep = new Rgba(0.45f, 0.35f, 0.85f), Rare = new Rgba(1f, 0.62f, 0.72f) };
        }

        void KmRapier(Player p, ref KmMove o)
        {
            o.Clip = o.Guard = p.RapierStance == 1 ? 1 : 0;
            var fx = RpPlaying(p, out var m);
            if (fx == null)
                return;
            o.Guard = m.To; o.Clip = 1 + (int)m.Id; o.T = RpShown(fx, m); o.By = fx; o.Rare = m.To == 1;
        }

        // --- What each move shows ------------------------------------------------------------------------------------------------

        enum RpShow { Stab, Pierce, Burst, Flick, Coil, Glint, Wheel, Dash, Petals }

        /// One thing a move shows: from when to when (s of the move), and where (px ahead of the knight, to its right and up; R how far or how wide).
        sealed class RpLook { public RpShow Kind; public float From, To, X, Y, Z, R; }

        static RpLook RpGlintLook(float from, float to) => new RpLook { Kind = RpShow.Glint, From = from, To = to, X = 70f, Y = 9f, Z = 27f };
        static RpLook RpStabLook(float at, float r, float z) => new RpLook { Kind = RpShow.Stab, From = at, X = 44f, Z = z, R = r };

        static readonly RpLook[][] RpSee = RpSees();
        static RpLook[][] RpSees()
        {
            var o = new RpLook[RapierMotion.Count + 1][];
            for (int i = 0; i < o.Length; i++)
                o[i] = new RpLook[0];
            o[(int)RpMove.Thrust] = new[] { RpStabLook(0.11f, 146f, 29f) };
            o[(int)RpMove.HighLow] = new[] { RpStabLook(0.1f, 140f, 38f), RpStabLook(0.225f, 146f, 17f) };
            o[(int)RpMove.Envelop] = new[] { new RpLook { Kind = RpShow.Coil, From = 0.06f, To = 0.34f, X = 84f, Z = 27f }, new RpLook { Kind = RpShow.Flick, From = 0.385f, X = 92f, Z = 20f } };
            o[(int)RpMove.Heartseeker] = new[] { RpGlintLook(0.16f, 0.36f), new RpLook { Kind = RpShow.Dash, From = 0.355f, To = 0.41f }, new RpLook { Kind = RpShow.Pierce, From = 0.4f, X = 14f, Z = 26f, R = 196f } };
            o[(int)RpMove.Pirouette] = new[] { new RpLook { Kind = RpShow.Petals, From = 0.18f, To = 0.58f, R = 96f } };
            o[(int)RpMove.Flourish] = new[] { new RpLook { Kind = RpShow.Burst, From = 0.655f, X = 50f, R = 50f } };
            o[(int)RpMove.Passata] = new[] { new RpLook { Kind = RpShow.Dash, From = 0.14f, To = 0.36f }, new RpLook { Kind = RpShow.Petals, From = 0.52f, To = 0.62f, R = 50f } };
            o[(int)RpMove.Riposte] = new[] { new RpLook { Kind = RpShow.Wheel, From = RapierMotion.WheelFrom, To = RapierMotion.WheelTo, X = 40f, Z = 28f }, RpGlintLook(0.5f, 0.6f),
                new RpLook { Kind = RpShow.Dash, From = 0.6f, To = 0.66f }, new RpLook { Kind = RpShow.Pierce, From = 0.645f, X = 14f, Z = 26f, R = 186f } };
            return o;
        }

        /// Where the knight stood and faced for one of them, and when it began and ended (the effect's age; -1 not yet).
        struct RpSpot { public V2 At, Dir, To; public float T, End; }
        struct RpBit { public Vector3 At, Go; public float T; public bool Petal; }

        sealed class RpTrace
        {
            public float Shown = -1f;  // how far into the move it has got
            public RpSpot[] Spots;
            public readonly List<RpBit> Bits = new List<RpBit>();  // petals, and dust off a lunge
        }

        readonly Dictionary<Effect, RpTrace> rpTraces = new Dictionary<Effect, RpTrace>();
        readonly List<Effect> rpGone = new List<Effect>();

        static Vector3 RpGo(V2 dir, float ahead, float right, float up) => new Vector3(dir.X * ahead - dir.Y * right, dir.Y * ahead + dir.X * right, up);
        static Vector3 RpAt(V2 at, V2 dir, float ahead, float right, float up) => new Vector3(at.X, at.Y, 0f) + RpGo(dir, ahead, right, Mathf.Max(0.5f, up));

        /// What a move has shown since the last frame: each thing once, from where the knight is now.
        void RpStep(Effect fx, RapierMotion.Move m, Player p, RpTrace f, RpLook[] sees)
        {
            const float every = 0.02f;
            float was = f.Shown, s = f.Shown = RpShown(fx, m), far = (fx.Pos2 - fx.Pos).Length / Game.RapierBaseReach;
            V2 dir = V2.FromAngle(p.Aim);
            for (int i = 0; i < sees.Length; i++)
            {
                var l = sees[i];
                if (s < l.From || f.Spots[i].End >= 0f)
                    continue;
                if (f.Spots[i].T < 0f)
                    f.Spots[i] = new RpSpot { At = p.Disp, Dir = dir, T = fx.T, End = -1f };
                f.Spots[i].To = p.Disp;
                if (l.Kind == RpShow.Coil || l.Kind == RpShow.Glint || l.Kind == RpShow.Wheel)  // (on the blade: it goes with it)
                {
                    f.Spots[i].At = p.Disp; f.Spots[i].Dir = dir;
                }
                if (s >= l.To)
                    f.Spots[i].End = fx.T;
                if (l.Kind == RpShow.Petals)
                    for (int n = Mathf.Max(0, Mathf.CeilToInt((Mathf.Max(was, l.From) - l.From) / every)); l.From + n * every < Mathf.Min(s, l.To); n++)
                    {
                        V2 go = V2.FromAngle(p.Aim + m.Bearing(l.From + n * every));
                        f.Bits.Add(new RpBit { At = RpAt(p.Disp, go, l.R * far, 0f, 30f), Go = RpGo(go, 0f, -1f, 0f), T = fx.T, Petal = true });
                    }
                if (l.Kind == RpShow.Dash)
                    for (int n = 0; n < 6; n++)
                    {
                        float at = l.From + (l.To - l.From) * n / 6f, y = n % 2 == 0 ? 8f : -8f;
                        if (was < at && s >= at)
                            f.Bits.Add(new RpBit { At = RpAt(p.Disp, dir, -6f, y, 0f), Go = RpGo(dir, -0.8f, y * 0.05f, 0f), T = fx.T });
                    }
            }
        }

        /// KtTrails: the Rapier's effects; `glow`: the additive pass.
        void RpDraw(bool glow)
        {
            foreach (var fx in FxOf(FxKind.RapierStep))
            {
                var m = fx.Kind == FxKind.RapierStep ? RapierMotion.Of(HbMoveOf(fx)) : null;
                if (m == null || fx.T >= fx.Dur)
                    continue;
                var sees = RpSee[(int)m.Id];
                if (!rpTraces.TryGetValue(fx, out var f))
                {
                    rpTraces[fx] = f = new RpTrace { Spots = new RpSpot[sees.Length] };
                    for (int i = 0; i < sees.Length; i++)
                        f.Spots[i].T = f.Spots[i].End = -1f;
                }
                if (!glow && game.Players.TryGetValue(HbOwnerOf(fx), out var p) && RpPlaying(p, out _) == fx)
                    RpStep(fx, m, p, f, sees);
                if (!fxOn)
                    continue;
                RpTint(RpColor(m, f.Shown));
                float far = (fx.Pos2 - fx.Pos).Length / Game.RapierBaseReach;
                for (int i = 0; i < sees.Length; i++)
                    if (f.Spots[i].T >= 0f)
                        RpDrawLook(sees[i], f.Spots[i], f.Shown, fx.T, far, glow);
                for (int i = 0; i < f.Bits.Count; i++)
                    if (f.Bits[i].Petal)
                        RpPetal(f.Bits[i], fx.T - f.Bits[i].T, i * 19 + 7, glow);
                    else if (!glow)
                        RpPuff(f.Bits[i], fx.T - f.Bits[i].T);
            }
            if (fxOn)
            {
                RpTint(Game.RapierRose);
                foreach (var fx in FxOf(FxKind.RapierWave))
                    if (fx.Kind == FxKind.RapierWave && fx.T < fx.Dur)
                        RpWave(fx, glow);
                foreach (var fx in FxOf(FxKind.RapierMark))
                    if (fx.Kind == FxKind.RapierMark && fx.T < fx.Dur)
                        RpMark(EfV(RpMarked(fx), 27f), fx.Pos2.X, fx.T - fx.Pos2.Y, glow);
                foreach (var fx in FxOf(FxKind.RapierHit))
                {
                    if (fx.Kind != FxKind.RapierHit || fx.T >= fx.Dur || !RpHitOf(fx, out var h, out bool first))
                        continue;
                    bool heavy = h.Up >= 14f && h.Kind != RpHit.Line;
                    float size = h.Kind == RpHit.Line ? (first ? 1.15f : 0.8f) : h.Kind == RpHit.Marks ? 1.15f : h.Kind == RpHit.Wave ? (heavy ? 1.2f : 0.75f) : heavy ? 1.15f : 0.9f;
                    oaCol = fx.Color;
                    EfBegin(fx.Pos, 26f);
                    OaHit(EfV(fx.Pos, 26f), fx.Radius + (h.Kind == RpHit.Wave ? MathX.Pi / 2f : 0f), size, fx.T, (int)Mathf.Abs(fx.Pos.X * 7f + fx.Pos.Y * 13f) % 9973, glow);
                    EfEnd();
                }
            }
            if (!glow || rpTraces.Count == 0)
                return;
            rpGone.Clear();
            foreach (var f in rpTraces)
                if (f.Key.T >= f.Key.Dur || !game.Effects.Contains(f.Key))
                    rpGone.Add(f.Key);
            foreach (var fx in rpGone)
                rpTraces.Remove(fx);
        }

        /// A RapierHit's blow; `first`: the first it struck.
        static bool RpHitOf(Effect fx, out RapierMotion.Hit hit, out bool first)
        {
            int code = Mathf.RoundToInt(fx.Pos2.Y), at = code % Game.RapierHitMore;
            var m = RapierMotion.Of(at / 10);
            first = code < Game.RapierHitMore;
            hit = m != null && at % 10 < m.Hits.Length ? m.Hits[at % 10] : null;
            return hit != null;
        }

        /// `s`: how far into the move; `age`: of its effect.
        void RpDrawLook(RpLook l, RpSpot k, float s, float age, float far, bool glow)
        {
            float a = age - k.T, past = k.End < 0f ? -1f : age - k.End, u = l.To > l.From ? Mathf.Clamp01((s - l.From) / (l.To - l.From)) : 1f;
            switch (l.Kind)
            {
                case RpShow.Stab: RpStab(k, l.X, l.Z, l.R * far, l.Z - 1f, a, 1f, glow); break;
                case RpShow.Pierce:
                    RpStab(k, l.X, l.Z, l.R * far, l.Z, a, 2.1f, glow);
                    RpBloom(k, l.R * far - 52f, l.Z + 1f, a, glow);
                    break;
                case RpShow.Burst: RpBurst(k.At + k.Dir * l.X, l.R, a, (int)Mathf.Abs(k.At.X * 7f + k.At.Y * 13f) % 997, glow); break;
                case RpShow.Flick: RpFlick(k, l.X, l.Z, a, glow); break;
                case RpShow.Coil: RpCoil(k, l.X, l.Z, u, past, glow); break;
                case RpShow.Glint:
                    if (past < 0f)
                        RpGlint(k, l, u, glow);
                    break;
                case RpShow.Wheel: RpWheel(k, l, u, a, past, glow); break;
                case RpShow.Dash: RpDash(k, past, glow); break;
            }
        }

        // --- The light -----------------------------------------------------------------------------------------------------------

        /// A stab's needle of light, and the ring it leaves in the air.
        void RpStab(RpSpot k, float x0, float z0, float x1, float z1, float a, float big, bool glow)
        {
            float life = 0.2f + 0.1f * big;
            if (a < 0f || a > life)
                return;
            Vector3 from = RpAt(k.At, k.Dir, x0, 0f, z0), to = RpAt(k.At, k.Dir, x1, 0f, z1);
            float u = KnUp(a / 0.035f), fade = 1f - Mathf.Clamp01((a - 0.05f) / (life - 0.05f));
            Vector3 q = Vector3.Lerp(from, to, u), p = Vector3.Lerp(from, to, Mathf.Min(u, 0.55f * (1f - fade))), d = (to - from).normalized;
            V2 c = new V2(q.x, q.y);
            EfBegin(c, q.z);
            if (glow)
            {
                EfBar(p, q, 3f, 15f * big * fade, rpCol.WithAlpha(0f), rpCol.WithAlpha(0.6f * fade));
                EfPuff(c, q.z, 11f * big * fade, rpCol.WithAlpha(0.5f * fade));
            }
            else
            {
                EfBar(p, q, 0.6f, 8f * big * fade, rpCol.WithAlpha(0f), rpCol.WithAlpha(0.75f * fade));
                EfBar(p, q, 0.3f, 3f * big * fade, rpHot.WithAlpha(0f), Rgba.White.WithAlpha(0.95f * fade));
                EfBar(q, q + d * (18f * big), 7f * big * fade, 0.2f, Rgba.White.WithAlpha(fade), rpCol.WithAlpha(0f));
            }
            bool pierce = big > 1.5f;
            float g = Mathf.Clamp01(a / (life * 0.8f));
            for (int i = 0; i < (pierce ? 3 : 1); i++)
                RpHoop(Vector3.Lerp(from, to, 0.86f - 0.24f * i), d, (5f + 11f * KnUp(g)) * (pierce ? 1.5f - 0.3f * i : 1f), (glow ? 4f : 1.5f) * (1f - g), (glow ? rpCol : rpHot).WithAlpha((glow ? 0.45f : 0.8f) * (1f - g)));
            EfEnd();
        }

        /// A ring standing across `d`.
        void RpHoop(Vector3 c, Vector3 d, float r, float w, Rgba col)
        {
            if (w < 0.05f)
                return;
            const int n = 18;
            Vector3 s = (new Vector3(-d.y, d.x, 0f).normalized + d * 0.5f).normalized, up = (Vector3.forward - d * 0.25f).normalized, was = c + s * r;
            for (int i = 1; i <= n; i++)
            {
                float g = i * MathX.Tau / n;
                Vector3 at = c + s * (r * Mathf.Cos(g)) + up * (r * Mathf.Sin(g));
                EfBar(was, at, w, w, col, col);
                was = at;
            }
        }

        /// The star where a big thrust goes home: a flower of thin rays.
        void RpBloom(RpSpot k, float x, float z, float a, bool glow)
        {
            if (a < 0f || a > 0.5f)
                return;
            float u = a / 0.5f, grow = KnUp(a / 0.1f), fade = 1f - u;
            Vector3 w = RpAt(k.At, k.Dir, x, 0f, z);
            V2 c = new V2(w.x, w.y);
            EfBegin(c, w.z);
            if (glow)
                EfPuff(c, w.z, 44f * grow * fade, rpCol.WithAlpha(0.55f * fade));
            for (int i = 0; i < 12; i++)
            {
                float g = i * MathX.Tau / 12f + 0.13f, r = (i % 3 == 0 ? 64f : 36f) * grow;
                Vector3 d = RpGo(k.Dir, 0.45f * Mathf.Abs(Mathf.Cos(g)), Mathf.Cos(g), Mathf.Sin(g));
                EfBar(w + d * (6f + 26f * u), w + d * r, (glow ? 9f : 3.4f) * fade, 0.2f, (glow ? rpCol : Rgba.White).WithAlpha((glow ? 0.5f : 0.95f) * fade), rpCol.WithAlpha(0f));
            }
            for (int i = 0; i < 14 && !glow; i++)
            {
                float g = i * 2.4f, v = Mathf.Clamp01(a / (0.3f + 0.2f * EfNoise(i * 7 + 3)));
                if (v >= 1f)
                    continue;
                float o = KnUp(v);
                Vector3 q = w + RpGo(k.Dir, 20f + 74f * o, Mathf.Cos(g) * 34f * o, Mathf.Sin(g) * 20f * o);
                EfBall(new V2(q.x, q.y), Mathf.Max(2f, q.z), 2.1f * (1f - v), rpHot, 6);
            }
            EfEnd();
        }

        /// The glint running to the point before it's let go.
        void RpGlint(RpSpot at, RpLook l, float u, bool glow)
        {
            float k = Mathf.Sin(MathX.Pi * Mathf.Min(1f, u * 1.05f));
            Vector3 w = RpAt(at.At, at.Dir, l.X - 34f * (1f - u), l.Y, l.Z);
            V2 c = new V2(w.x, w.y);
            EfBegin(c, w.z);
            if (glow)
                EfPuff(c, w.z, 20f * k, rpCol.WithAlpha(0.7f * k));
            for (int i = 0; i < 4; i++)
            {
                float g = i * MathX.Pi / 2f + 0.3f * u;
                Vector3 d = RpGo(at.Dir, 0f, Mathf.Cos(g), Mathf.Sin(g));
                EfBar(w, w + d * ((i % 2 == 0 ? 24f : 17f) * k), (glow ? 6f : 2.6f) * k, 0.1f, (glow ? rpCol : Rgba.White).WithAlpha(0.95f), rpCol.WithAlpha(0f));
            }
            EfEnd();
        }

        /// Lines of light along the way it went; `past`: s since it stopped (less than 0: still going).
        void RpDash(RpSpot k, float past, bool glow)
        {
            float fade = past < 0f ? 1f : 1f - past / 0.26f;
            V2 way = k.To - k.At;
            if (fade <= 0f || way.Length < 3f)
                return;
            V2 d = way.Normalized(), p = k.At + way * (1f - fade);
            for (int i = 0; i < 6; i++)
            {
                float y = -11f + 4.4f * i, z = 12f + 30f * Mathf.Abs(EfNoise(i * 13 + 5));
                Vector3 f = RpAt(p, d, -10f + 16f * EfNoise(i * 7), y, z), g = RpAt(k.To, d, -8f, y * 0.8f, z);
                EfBegin(new V2(g.x, g.y), g.z);
                EfBar(f, g, 0.3f, (glow ? 7f : 2.2f) * fade, rpCol.WithAlpha(0f), (glow ? rpCol : rpHot).WithAlpha((glow ? 0.35f : 0.75f) * fade));
                EfEnd();
            }
        }

        /// The floor struck: a low wave and dust.
        void RpBurst(V2 c, float r, float a, int seed, bool glow)
        {
            if (a < 0f || a > 0.7f)
                return;
            float u = Mathf.Clamp01(a / 0.34f), fade = 1f - u, near = Mathf.Min(70f, r);
            EfBegin(c, 6f);
            if (glow)
            {
                if (u < 1f)
                {
                    EfPuff(c, 8f, near * (0.4f + 0.3f * u), rpCol.WithAlpha(0.45f * fade * fade));
                    EfWave(c, r * KnUp(u), 15f * fade + 2f, rpCol.WithAlpha(0.35f * fade));
                }
                EfEnd();
                return;
            }
            if (u < 1f)
            {
                EfWave(c, r * KnUp(u), 12f * fade + 2f, rpCol.WithAlpha(0.7f * fade));
                EfWave(c, r * 0.96f * KnUp(u), 4.5f * fade + 1f, Rgba.White.WithAlpha(0.9f * fade));
            }
            for (int i = 0; i < 12; i++)
            {
                float g = i * MathX.Tau / 12f + 0.4f * EfNoise(seed + i * 5), v = Mathf.Clamp01(a / (0.5f + 0.2f * EfNoise(seed + i)));
                if (v < 1f)
                    EfPuff(c + V2.FromAngle(g) * (near * (0.3f + 0.75f * KnUp(v))), 4f + 11f * v, 5f + 9f * v, RpDust.WithAlpha(0.26f * (1f - v)));
            }
            EfEnd();
        }

        /// Dust off a lunge.
        void RpPuff(RpBit b, float a)
        {
            if (a < 0f || a > 0.45f)
                return;
            float v = a / 0.45f;
            Vector3 q = b.At + b.Go * (20f * KnUp(v));
            V2 c = new V2(q.x, q.y);
            EfBegin(c, 4f);
            EfPuff(c, 3f + 9f * v, 4f + 8f * v, RpDust.WithAlpha(0.26f * (1f - v)));
            EfEnd();
        }

        /// Envelop: the point's spiral round the blade it is taking hold of.
        void RpCoil(RpSpot k, float x, float z, float u, float past, bool glow)
        {
            float fade = past < 0f ? 1f : 1f - past / 0.14f;
            if (fade <= 0f)
                return;
            const int n = 40;
            Vector3 w = RpAt(k.At, k.Dir, x, 0f, z), was = Vector3.zero;
            bool on = false;
            Rgba col = glow ? rpCol : rpHot;
            EfBegin(new V2(w.x, w.y), w.z);
            for (int i = 0; i <= n; i++)
            {
                float v = u - 0.55f * (1f - i / (float)n);
                if (v < 0f)
                    continue;
                float g = 2.2f * v * MathX.Tau, r = 20f - 8f * v, s = i / (float)n * fade, wide = (glow ? 8f : 2.6f) * s;
                Vector3 at = w + RpGo(k.Dir, -12f + 20f * v + 0.7f * Mathf.Sin(g) * r, 0.7f * Mathf.Sin(g) * r, Mathf.Cos(g) * r);
                if (on)
                    EfBar(was, at, wide, wide, col.WithAlpha((glow ? 0.4f : 0.9f) * s), col.WithAlpha((glow ? 0.4f : 0.9f) * s));
                was = at;
                on = true;
            }
            EfEnd();
        }

        /// ...and the flick that throws it up.
        void RpFlick(RpSpot k, float x, float z, float a, bool glow)
        {
            if (a < 0f || a > 0.26f)
                return;
            float u = a / 0.26f, fade = 1f - u;
            Vector3 w = RpAt(k.At, k.Dir, x, 0f, z);
            V2 c = new V2(w.x, w.y);
            EfBegin(c, w.z);
            if (glow)
                EfPuff(c, w.z + 8f, 26f * fade, rpCol.WithAlpha(0.5f * fade));
            for (int i = 0; i < 7; i++)
            {
                float g = -0.9f + 0.3f * i;
                Vector3 d = RpGo(k.Dir, 0.25f, Mathf.Sin(g), Mathf.Cos(g));
                EfBar(w + d * (8f + 30f * KnUp(u)), w + d * (22f + (i % 2 == 0 ? 44f : 28f) * KnUp(u)), (glow ? 6f : 2.4f) * fade, 0.2f, (glow ? rpCol : Rgba.White).WithAlpha(0.9f * fade), rpCol.WithAlpha(0f));
            }
            EfEnd();
        }

        /// A petal of light shed off the edge, turning as it falls.
        void RpPetal(RpBit b, float a, int seed, bool glow)
        {
            if (a < 0f || a > 0.7f)
                return;
            float u = a / 0.7f, fade = 1f - u * u;
            Vector3 w = b.At + b.Go * (34f * KnUp(u)) + new Vector3(8f * Mathf.Sin(seed + 7f * u), 8f * Mathf.Cos(seed * 1.3f + 6f * u), -24f * u * u + 6f * EfNoise(seed));
            V2 c = new V2(w.x, w.y);
            EfBegin(c, w.z);
            if (glow)
                EfPuff(c, w.z, 5f * fade, rpCol.WithAlpha(0.3f * fade));
            else
            {
                float g = seed + 9f * u;
                Vector3 d = new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0.6f * Mathf.Sin(g * 1.7f)) * 4.2f;
                EfBar(w - d, w, 0.3f, 3.4f * fade, rpCol.WithAlpha(fade), rpCol.WithAlpha(fade));
                EfBar(w, w + d, 3.4f * fade, 0.3f, rpCol.WithAlpha(fade), RpBlush.WithAlpha(fade));
            }
            EfEnd();
        }

        /// A crescent flying off the blade (FxKind.RapierWave): thick in the middle, its horns trailing, tipped over by its Tilt.
        void RpWave(Effect fx, bool glow)
        {
            var h = RpCrescent(fx);
            if (h == null)
                return;
            float far = (fx.Pos2 - fx.Pos).Length, life = far / RapierMotion.WaveSpeed, a = fx.T, wide = h.Half * 2f, x = Mathf.Min(far, RapierMotion.WaveSpeed * a), grow = 0.55f + 0.45f * Mathf.Clamp01(a / 0.1f);
            float fade = Mathf.Min(1f, a / 0.02f) * (1f - Mathf.Clamp01((a - life * 0.55f) / (life * 0.45f + 0.1f)));
            if (fade <= 0f)
                return;
            const int n = 18;
            V2 dir = (fx.Pos2 - fx.Pos).Normalized();
            Vector3 d = RpGo(dir, 1f, 0f, 0f), c = RpAt(fx.Pos, dir, x, 0f, 27f), s = RpGo(dir, 0f, Mathf.Cos(h.Tilt), Mathf.Sin(h.Tilt));
            EfBegin(new V2(c.x, c.y), c.z);
            for (int layer = 0; layer < (glow ? 1 : 2); layer++)
            {
                Vector3 inWas = c, outWas = c;
                bool soft = glow || layer == 0;
                Rgba edge = (soft ? rpCol : Rgba.White).WithAlpha((glow ? 0.4f : layer == 0 ? 0.8f : 0.95f) * fade), tail = edge.WithAlpha(soft ? 0.05f * fade : edge.A);
                for (int i = 0; i <= n; i++)
                {
                    float v = -1f + 2f * i / n, k = 1f - v * v;
                    Vector3 front = c + s * (wide * grow * 0.5f * v) - d * (wide * 0.4f * v * v + (layer == 1 ? 1.5f : 0f)), back = front - d * ((glow ? 26f : layer == 0 ? 20f : 4f) * k * (0.45f + wide / 130f));
                    if (i > 0)
                        TmStrip(inWas, back, front, outWas, tail, tail, edge, edge);
                    inWas = back;
                    outWas = front;
                }
            }
            EfEnd();
        }

        /// A cut waiting to open (FxKind.RapierMark): a thin line on whoever it passed, flaring as it lands (`a`: s since; less than 0: not yet).
        void RpMark(Vector3 c, float way, float a, bool glow)
        {
            bool held = a < 0f;
            float fade = held ? 0.75f : 1f - a / 0.2f;
            if (fade <= 0f)
                return;
            float len = held ? 17f : 17f + 46f * KnUp(a / 0.08f), w = held ? 1.5f : 5f * fade;
            Vector3 d = new Vector3(Mathf.Cos(way) * 0.8f, Mathf.Sin(way) * 0.8f, 0.55f);
            EfBegin(new V2(c.x, c.y), c.z);
            for (int s = -1; s <= 1; s += 2)
                EfBar(c, c + d * (len * s), glow ? w * 3f : w, 0.1f, (glow ? rpCol : Rgba.White).WithAlpha((glow ? 0.5f : 1f) * fade), (glow ? rpCol : RpBlush).WithAlpha(0f));
            EfEnd();
        }

        /// The Riposte's guard: a disc of light where the blade goes round.
        void RpWheel(RpSpot at, RpLook l, float u, float a, float past, bool glow)
        {
            float fade = Mathf.Clamp01(a / 0.05f) * (past < 0f ? 1f : 1f - past / 0.12f), g0 = u * 3f * MathX.Tau;
            if (fade <= 0f)
                return;
            Vector3 w = RpAt(at.At, at.Dir, l.X, l.Y, l.Z);
            EfBegin(new V2(w.x, w.y), w.z);
            for (int k = 0; k < 3; k++)
            {
                float r = 15f + 9f * k;
                Rgba col = glow || k < 2 ? rpCol : Rgba.White;
                Vector3 was = Vector3.zero;
                for (int i = 0; i <= 14; i++)
                {
                    float g = g0 - 0.15f * i - k * 0.5f, f = (1f - i / 14f) * fade, wide = (glow ? 9f : 3f) * f;
                    Vector3 q = w + RpGo(at.Dir, 0.8f * Mathf.Sin(g) * r, 0.6f * Mathf.Sin(g) * r, Mathf.Cos(g) * r);
                    if (i > 0)
                        EfBar(was, q, wide, wide, col.WithAlpha((glow ? 0.35f : 0.85f) * f), col.WithAlpha((glow ? 0.35f : 0.85f) * f));
                    was = q;
                }
            }
            EfEnd();
        }

        // --- The feel --------------------------------------------------------------------------------------------------------------

        /// FxKind.RapierHit, your own: an enemy struck, the first of a blow harder than the rest.
        void RpBlow(Effect fx)
        {
            if (!RpHitOf(fx, out var h, out bool first))
                return;
            if (first)
                ClipBlow(h.Stop, h.Shake);
            else
                ClipBlow(h.Kind == RpHit.Cut ? 0.01f : 0.006f, h.Kind == RpHit.Cut ? 1.2f : 0.5f);
        }
    }
}
