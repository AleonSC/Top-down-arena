using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The weapons' own marks as solid things in the 3D view (Docs/Views.md, "Meters, charges and marks"): the aim line, a charge filling round you, a
    /// meter behind you, pips, and where a hit will land. A look calls one of these where it would draw a flat arc, diamond or ring; in Top-down
    /// that flat shape is what they draw. Built from the solids of EffectSolids.cs, each sorted by its own depth, so a ring runs behind you and in front.
    ///   IndRing    a track round you and how much of it is full: a low band standing round your feet
    ///   IndRim     a plain rim, or a dash of one: a low band
    ///   ArcStands  (3D only) the same for any thin ring `Arc` draws on the floor: no call needed
    ///   IndGauge   a meter behind you: a curved trough with its fill, a notch post, a light under it
    ///   IndGem     a pip: a cut stone hanging over its shadow (IndOver: in a row over a head)
    ///   IndWall    (3D only) the edge of an area: a low wall of light on the look's own ring
    ///   IndCone    (3D only) the two sides and the far edge of a cone
    ///   IndHold    brackets turning round a target, at chest height
    ///   IndLob     (3D only) beads up and down the way something thrown will fly
    ///   IndAim     the aim line from the gun's end to what is under the pointer, over its shadow
    /// See them all: Tools/Preview/fxaudit.py indicators.txt, enemyclocks.txt, rings.txt.
    public partial class ArenaApp
    {
        const float IndGemZ = 13f;    // px: how high a pip hangs
        const float IndChest = 17f;   // brackets round a target
        const float IndGaugeSweep = 1.9f;  // a meter's arc behind you

        struct IndKept  // a ring or a pip asked for while a body is being raised (Relief.cs): drawn once it's done
        {
            public bool Gem;
            public V2 C;
            public float R, W, Fw, K, Start, Sweep, Z;
            public Rgba Track, Fill;
        }
        readonly List<IndKept> indKept = new List<IndKept>();
        Game indGame;     // (whose, and when: a menu's preview draws its own)
        int indFrame;

        void IndKeep(IndKept q)
        {
            if (indGame != game || indFrame != Time.frameCount)
                indKept.Clear();
            indGame = game;
            indFrame = Time.frameCount;
            indKept.Add(q);
        }

        /// The ones kept, now nothing is being raised (DrawPlayerOverlays, WorldRenderer.cs).
        void IndFlush()
        {
            if (indKept.Count == 0)
                return;
            if (Ef3D && indGame == game && indFrame == Time.frameCount)
                foreach (var q in indKept)
                    if (q.Gem)
                        IndStone(q.C, q.Z, q.R, q.Fill);
                    else
                        IndBands(q.C, q.R, q.W, q.Track, q.Fw, q.Fill, q.K, q.Start, q.Sweep, q.Z);
            indKept.Clear();
        }

        struct IndRimKept { public V2 C; public float R, W, H, Start, Sweep; public Rgba Col; }  // the same for a rim on the floor round it
        readonly List<IndRimKept> indRims = new List<IndRimKept>();

        /// ...drawn as soon as that body is (PvReliefEnd).
        void IndRimsFlush()
        {
            foreach (var q in indRims)
                IndRim(q.C, q.R, q.W, q.Col, 0, q.H, q.Start, q.Sweep);
            indRims.Clear();
        }

        // --- Round you ------------------------------------------------------------------------------------------------------

        /// A ring round `c` filling clockwise from the top: `track` its whole way, `fill` the first `k` of it (`fillWidth` px wide: a full one swells), `z` px up in the 3D view.
        void IndRing(V2 c, float r, float width, Rgba track, float fillWidth, Rgba fill, float k, int segs, float start = -MathX.Pi / 2f, float sweep = MathX.Tau, float z = 0f)
        {
            if (!Ef3D)
            {
                if (track.A > 0f)
                    Arc(c, r, width, track, segs, sweep == MathX.Tau ? 0f : start, sweep);
                Arc(c, r, fillWidth, fill, segs, start, sweep * k);
                return;
            }
            if (rlOn)
                IndKeep(new IndKept { C = c, R = r, W = width, Fw = fillWidth, K = k, Start = start, Sweep = sweep, Z = z, Track = track, Fill = fill });
            else
                IndBands(c, r, width, track, fillWidth, fill, k, start, sweep, z);
        }

        /// The time an ability, a zone or a summon has `left` (0-1) of its own: `IndRing` without a track of its own (glass, in the 3D view).
        void IndClock(V2 c, float r, float width, Rgba col, float left, int segs, float start = -MathX.Pi / 2f) =>
            IndRing(c, r, width, default, width, col, left, segs, start);

        /// A plain rim, or a dash of one: an arc on the floor in Top-down, a low band `h` px high in the 3D view.
        void IndRim(V2 c, float r, float width, Rgba col, int segs, float h, float start = 0f, float sweep = MathX.Tau)
        {
            if (Ef3D && rlOn)
                indRims.Add(new IndRimKept { C = c, R = r, W = width, H = h, Start = start, Sweep = sweep, Col = col });  // (till the body being raised is done: IndRimsFlush)
            else if (Ef3D)
                IndLow(c, r, width, start, Mathf.Min(sweep, MathX.Tau), 1.5f, 1.5f + h, col, col.Mix(Rgba.White, 0.35f).WithAlpha(col.A));
            else
                Arc(c, r, width, col, segs, start, sweep);
        }

        float arcLow = 1f;  // how much of their height rings keep: less round a crowd's enemies, down to none (CrowdTol, WorldRenderer.cs): a rim is some 250 corners, a flat ring 6
        bool arcFlat;  // what's drawn now keeps its rings flat on the floor (a sign painted on it)

        /// The 3D view: a thin ring (or a dash of one) that's drawn on the floor or flat on top of something stands there as a low rim. False: it stays flat, as a wide or
        /// a faint one does (a glow), a small one (a dot) or one within `arcFlat`. Its height runs down to nothing toward each of those, so one that fades or shrinks never jumps.
        bool ArcStands(V2 c, float r, float width, Rgba col, float start, float sweep)
        {
            if (arcFlat || pvMode != 0 && pvMode != 3)
                return false;
            float h = (2.5f + 1.6f * width) * Mathf.Clamp01((r - 10f) / 14f) * Mathf.Clamp01((8f - width) / 3f) * Mathf.Clamp01((col.A - 0.12f) / 0.38f) * arcLow;
            if (h < 0.5f)
                return false;
            if (sweep < 0f) { start += sweep; sweep = -sweep; }
            float z = (pvMode == 0 ? pvFloorZ : pvLift > 1f ? pvLift + pvAloft : pvLift) + 0.5f;
            IndLow(pvMode == 3 ? c + pvTopShift : c, r, width, start, Mathf.Min(sweep, MathX.Tau), z, z + h, col, col.Mix(Rgba.White, 0.25f).WithAlpha(col.A));
            return true;
        }

        /// A timer along an arc `span` wide round `middle` (an angle), shrinking toward it as its time runs out.
        void IndSpan(V2 c, float r, float width, Rgba track, float fillWidth, Rgba fill, float left, int segs, float middle, float span)
        {
            if (!Ef3D)
            {
                Arc(c, r, width, track, segs, middle - span / 2f, span);
                Arc(c, r, fillWidth, fill, segs, middle - span * left / 2f, span * left);
                return;
            }
            var glass = track.Mix(fill, 0.35f).WithAlpha(0.3f * fill.A);
            IndBand(c, r, fillWidth * 0.8f, middle - span / 2f, span, 1.5f, 3.5f, glass, glass.Mix(Rgba.White, 0.4f).WithAlpha(glass.A));
            IndBand(c, r, fillWidth, middle - span * left / 2f, span * left, 1.5f, 6.5f, fill, fill.Mix(Rgba.White, 0.55f).WithAlpha(fill.A));
        }

        void IndBands(V2 c, float r, float width, Rgba track, float fillWidth, Rgba fill, float k, float start, float sweep, float z)
        {
            k = Mathf.Clamp01(k);
            var glass = track.Mix(fill, 0.35f).WithAlpha(Mathf.Min(0.5f, 0.12f + track.A));
            float full = sweep * k, top = 4f + fillWidth * 1.35f;
            if (k < 0.995f)  // (only what's left of it: the fill stands where the rest was)
                IndBand(c, r, width * 0.8f, start + full, sweep - full, z + 1.5f, z + 4.5f, glass, glass.Mix(Rgba.White, 0.4f).WithAlpha(glass.A));
            if (k <= 0.004f)
                return;
            if (pvMode == 0)  // its light on the floor
                Arc(c, r, width * 2.6f, fill.WithAlpha(fill.A * 0.22f), 36, start, full);
            IndBand(c, r, fillWidth, start, full, z + 1.5f, z + top, fill, fill.Mix(Rgba.White, 0.55f).WithAlpha(fill.A));
            if (k < 0.995f)
                EfBall(c + V2.FromAngle(start + full) * r, z + top * 0.62f, fillWidth * 0.75f + 1f, fill.Mix(Rgba.White, 0.6f).WithAlpha(Mathf.Max(fill.A, 0.85f)), 8);
        }

        /// A band standing along a circle, `w` px deep, from z0 to z1.
        void IndBand(V2 c, float r, float w, float start, float sweep, float z0, float z1, Rgba col, Rgba rim)
        {
            if (sweep > 0.02f)
                EfPlate(c, r - w * 0.5f, w, start, sweep, z0, z1, col, rim, Mathf.Clamp(Mathf.CeilToInt(r * sweep / 7f), 1, 40));
        }

        /// `IndBand` for a plain rim: a thin one is drawn cheaper (EfRim, EffectSolids.cs).
        void IndLow(V2 c, float r, float w, float start, float sweep, float z0, float z1, Rgba col, Rgba rim)
        {
            if (w > 3f)
                IndBand(c, r, w, start, sweep, z0, z1, col, rim);
            else if (sweep > 0.02f)
                EfRim(c, r - w * 0.5f, w, start, sweep, z0, z1, col, rim, Mathf.Clamp(Mathf.CeilToInt(r * sweep / 8f), 1, 40));
        }

        /// A meter behind `p`, filling from their right round to their left: `track` empty, `fill` the first `k` of it, a post at `notch` (where it starts to
        /// count), `glow` round the first `glowK` while it's in use, a mark at each of `marks` parts.
        void IndGauge(Player p, float k, Rgba track, Rgba fill, float glowK, Rgba glow, float notch, Rgba notchCol, int marks = 0)
        {
            const float sweep = IndGaugeSweep;
            float r = p.Def.BodyR + 13f, start = p.Aim + MathX.Pi - sweep / 2f, at = start + sweep * notch;
            if (!Ef3D)
            {
                Arc(p.Disp, r, 5f, track, 20, start, sweep);
                if (k > 0f)
                {
                    if (glowK > 0f)
                        Arc(p.Disp, r, 9f, glow, 20, start, sweep * glowK);
                    Arc(p.Disp, r, 5f, fill, 20, start, sweep * k);
                }
                for (int i = 1; i < marks; i++)
                {
                    V2 m = V2.FromAngle(start + sweep * i / marks);
                    Line(p.Disp + m * (r - 3f), p.Disp + m * (r + 3f), 1f, Rgba.White.WithAlpha(0.35f));
                }
                Line(p.Disp + V2.FromAngle(at) * (r - 4f), p.Disp + V2.FromAngle(at) * (r + 4f), 1.4f, notchCol);
                return;
            }
            r += 1f;
            Arc(p.Disp, r + 1f, 9f, new Rgba(0f, 0f, 0f, 0.28f), 20, start - 0.05f, sweep + 0.1f);  // its shadow
            if (glowK > 0f)
                Arc(p.Disp, r + 1f, 15f, glow.WithAlpha(Mathf.Min(1f, glow.A * 1.5f)), 20, start, sweep * glowK);
            var edge = track.Mix(Rgba.White, 0.25f).WithAlpha(0.55f);
            IndBand(p.Disp, r, 6.4f, start - 0.03f, sweep + 0.06f, 2f, 4.5f, new Rgba(0.06f, 0.075f, 0.1f, 0.85f), edge);  // the trough
            float top = 10.5f + (glowK > 0f ? 1.5f : 0f);
            if (k > 0f)
            {
                IndBand(p.Disp, r, 4f, start, sweep * k, 4.5f, top, fill, fill.Mix(Rgba.White, 0.5f).WithAlpha(fill.A));
                if (k < 0.995f)
                    EfBall(p.Disp + V2.FromAngle(start + sweep * k) * r, top - 2.5f, 3f, fill.Mix(Rgba.White, 0.6f), 8);
            }
            for (int i = 1; i < marks; i++)
                IndPost(p.Disp, r, start + sweep * i / marks, 1.2f, 6.5f, new Rgba(0.85f, 0.9f, 0.95f, 0.6f));
            IndPost(p.Disp, r, at, 1.8f, 12.5f, notchCol.WithAlpha(0.95f));
        }

        /// A strip standing behind you in `n` blocks, the first `spent` of them gone (one: the whole strip).
        void IndStrip(V2 c, float r, float start, float sweep, int n, int spent, float pop, Rgba on, Rgba heat)
        {
            float step = sweep / n;
            for (int i = 0; i < n; i++)
            {
                bool left = i >= spent;
                Rgba col = n == 1 ? heat.Mix(on, pop).WithAlpha(0.9f) : left ? on.Mix(heat, 0.35f * (1f - pop)) : heat.WithAlpha(0.3f);
                float gap = n == 1 ? 0f : 0.16f;
                IndBand(c, r, (left ? 4.5f : 3f) + 2f * pop, start + step * (i + gap), step * (1f - 2f * gap), 2f, left ? 8.5f + 4f * pop : 4f, col, col.Mix(Rgba.White, 0.5f).WithAlpha(col.A));
            }
        }

        /// A post on a meter behind you, across it.
        void IndPost(V2 c, float r, float a, float thick, float z1, Rgba col)
        {
            V2 d = V2.FromAngle(a);
            EfSlab(c + d * (r - 4.2f), c + d * (r + 4.2f), thick, 2f, z1, col, col.Mix(Rgba.White, 0.4f).WithAlpha(col.A));
        }

        /// A pip `r` across: a diamond on the floor in Top-down, a stone `z` off it in the 3D view, clear while it isn't lit.
        void IndGem(V2 c, float r, Rgba col, float z = IndGemZ)
        {
            if (!Ef3D)
                Polygon(c, r, 4, 0f, col);
            else if (rlOn)
                IndKeep(new IndKept { Gem = true, C = c, Z = z, R = r, Fill = col });
            else
                IndStone(c, z, r, col);
        }

        /// A pip in a row over `p`'s head, its Top-down place `at` (a dark diamond round it there): the same row in the 3D view, over its health bar.
        void IndOver(Player p, V2 at, float r, Rgba rim, float rimR, Rgba col)
        {
            if (!Ef3D)
            {
                Polygon(at, rimR, 4, 0f, rim);
                Polygon(at, r, 4, 0f, col);
                return;
            }
            V2 off = at - p.Disp;
            float up = (OverheadClear(p) + 25f) / pvUp.z + (-off.Y - p.Def.BodyR - 16f);
            IndGem(p.Disp + new V2(pvRight.x, pvRight.y) * (off.X * 1.12f), r, col, up);
        }

        /// A stone cut to a point at both ends, turning slowly.
        void IndStone(V2 c, float z, float r, Rgba col)
        {
            bool lit = col.A > 0.3f;
            float t = game != null ? game.AnimT : 0f, s = r * (lit ? 1.2f : 0.95f), half = s * 0.82f, tall = s * 1.3f, turn = t * (lit ? 1.1f : 0f) + c.X * 0.05f;
            if (lit)
                z += Mathf.Sin(t * 2.6f + c.X * 0.09f + c.Y * 0.07f) * 0.8f;
            else
                col = col.WithAlpha(Mathf.Min(0.4f, col.A * 2.2f));
            if (pvMode == 0 && z < 24f)
                Circle(c, s * 0.75f, new Rgba(0f, 0f, 0f, lit ? 0.3f : 0.15f), 8);
            EfSolidAt(c);
            Vector3 m = EfV(c, z), up = m + new Vector3(0f, 0f, tall), dn = m - new Vector3(0f, 0f, tall);
            for (int i = 0; i < 4; i++)
            {
                float a = turn + MathX.Tau * i / 4f, b = turn + MathX.Tau * (i + 1) / 4f;
                Vector3 u = m + new Vector3(Mathf.Cos(a) * half, Mathf.Sin(a) * half, 0f), v = m + new Vector3(Mathf.Cos(b) * half, Mathf.Sin(b) * half, 0f);
                EfFacet(u, v, up, m, col, col, col.Mix(Rgba.White, 0.45f).WithAlpha(col.A), 0.7f);
                EfFacet(u, v, dn, m, EfShade(col, 1.15f), 0.3f);
            }
            EfSolidDone();
        }

        /// A round of ammunition stood on its end over `c`: brass under a `col` tip, only its glass while it isn't loaded. False in Top-down.
        bool IndRound(V2 c, Rgba col, bool loaded, float s = 1f)
        {
            if (!Ef3D)
                return false;
            Circle(c, 3f * s, new Rgba(0f, 0f, 0f, loaded ? 0.3f : 0.15f), 8);
            Rgba brass = loaded ? BrassCol.Mix(col, 0.3f) : new Rgba(0.8f, 0.88f, 1f, 0.22f), tip = loaded ? col.Mix(Rgba.White, 0.15f) : brass;
            float z = 6f, w = 4.4f * s;
            EfStick(EfV(c, z), EfV(c, z + 1.4f * s), w * 1.2f, w * 1.2f, brass, brass);
            EfStick(EfV(c, z + 1.4f * s), EfV(c, z + 8f * s), w, w, brass, brass);
            EfStick(EfV(c, z + 8f * s), EfV(c, z + 12f * s), w * 0.92f, w * 0.35f, tip, tip);
            return true;
        }

        /// A 40 mm round stood on its end over `c` (the Twin Rifle's): olive with a lit nose, clear while its tube is empty; a ring round it `k` of the way
        /// (loading, or whole: the next to fire). False in Top-down.
        bool IndNade(V2 c, bool on, float k, float pulse)
        {
            if (!Ef3D)
                return false;
            Circle(c, 5f, new Rgba(0f, 0f, 0f, on ? 0.3f : 0.15f), 8);
            if (on)
                Circle(c, 9f, TubeLit.WithAlpha(0.12f + 0.1f * pulse), 12);
            Rgba clear = new Rgba(0.8f, 0.88f, 1f, 0.2f), body = on ? TubeOlive.Mix(TubeLit, 0.2f) : clear, band = on ? BrassCol : clear, nose = on ? TubeLit : clear;
            EfStick(EfV(c, 5f), EfV(c, 7f), 8.4f, 8.4f, band, band);
            EfStick(EfV(c, 7f), EfV(c, 13f), 7.6f, 7.6f, body, body);
            EfStick(EfV(c, 13f), EfV(c, 17.5f), 7f, 2.6f, nose, nose);
            if (k > 0f)
                IndRing(c, 8.5f, 1.8f, TubeLit.WithAlpha(0.12f), 1.8f, TubeLit.WithAlpha(0.75f), k, 16);
            return true;
        }

        /// One of the Scattergun's Tesla canisters stood on its end over `c`, `drop` px over its place, its prongs up. False in Top-down.
        bool IndCanister(V2 c, float s, float drop, bool on, float k)
        {
            if (!Ef3D)
                return false;
            Circle(c, 5.5f * s, new Rgba(0f, 0f, 0f, on ? 0.3f : 0.15f), 8);
            Rgba clear = new Rgba(0.8f, 0.88f, 1f, 0.2f), body = on ? GrenadeBody.Mix(Rgba.White, 0.12f) : clear, cap = on ? ShockBlue : clear, prong = on ? new Rgba(0.75f, 0.78f, 0.82f) : clear;
            float z = 4f + drop, w = 8f * s;
            EfStick(EfV(c, z), EfV(c, z + 4.5f * s), w, w, body, body);
            EfStick(EfV(c, z + 4.5f * s), EfV(c, z + 7.5f * s), w * 1.15f, w * 1.15f, cap, cap);
            EfStick(EfV(c, z + 7.5f * s), EfV(c, z + 12f * s), w, w * 0.85f, body, body);
            V2 x = new V2(pvRight.x, pvRight.y) * (2.4f * s);
            for (int i = -1; i <= 1; i += 2)
                EfStick(EfV(c + x * i, z + 12f * s), EfV(c + x * (i * 1.7f), z + 16f * s), 1.7f * s, 1.3f * s, prong, on ? ShockBlue.Mix(Rgba.White, 0.4f) : clear);
            if (k > 0f)
                IndRing(c, 10f, 1.8f, ShockBlue.WithAlpha(0.12f), 1.8f, ShockBlue.WithAlpha(0.8f), Mathf.Clamp01(k), 16);
            return true;
        }

        /// The Grenade Launcher's drum lying behind you: `n` chambers, the first `left` of them loaded.
        void IndDrum(V2 c, int n, int left, bool used, Rgba rim, Rgba tip)
        {
            Circle(c, 12f, new Rgba(0f, 0f, 0f, 0.3f), 18);
            var steel = new Rgba(0.13f, 0.15f, 0.13f);
            EfPlate(c, 0.5f, 9f, 0f, MathX.Tau, 1f, 6f, steel, steel.Mix(Rgba.White, 0.1f), 14);
            EfPlate(c, 9.5f, 1.6f, 0f, MathX.Tau, 1f, 6f, rim.WithAlpha(used ? 0.95f : 0.45f), rim.Mix(Rgba.White, used ? 0.5f : 0.2f).WithAlpha(used ? 1f : 0.45f), 18);
            for (int i = 0; i < n; i++)
            {
                V2 at = c + V2.FromAngle(-MathX.Pi / 2f + MathX.Tau * i / n) * 6f;
                float w = n > 6 ? 4f : 5.2f;
                if (i < left)
                    EfStick(EfV(at, 5f), EfV(at, 11f), w, w * 0.6f, tip, tip.Mix(Rgba.White, 0.3f));
                else
                    EfStick(EfV(at, 5.6f), EfV(at, 6.4f), w, w, new Rgba(0.03f, 0.03f, 0.03f), new Rgba(0.03f, 0.03f, 0.03f));
            }
        }

        /// A smoke canister stood behind you, `k` of the way back while it's away.
        void IndCan(V2 c, bool on, float k, Rgba body, Rgba ring)
        {
            Circle(c, 4.5f, new Rgba(0f, 0f, 0f, on ? 0.3f : 0.15f), 8);
            Rgba col = on ? body : new Rgba(0.8f, 0.88f, 1f, 0.2f), cap = on ? new Rgba(0.75f, 0.78f, 0.8f) : col;
            EfStick(EfV(c, 2f), EfV(c, 10f), 7f, 7f, col, col);
            EfStick(EfV(c, 10f), EfV(c, 12.5f), 4f, 3.4f, cap, cap);
            if (k > 0f)
                IndRing(c, 7f, 1.6f, ring.WithAlpha(0.14f), 1.6f, ring.WithAlpha(0.85f), Mathf.Clamp01(k), 16);
        }

        /// A wolf's paw print in the air over `c`: the pad and three toes.
        void IndPaw(V2 c, V2 back, V2 side, float s, Rgba col, bool on)
        {
            if (!on)
                col = col.WithAlpha(0.32f);
            Circle(c, 4f * s, new Rgba(0f, 0f, 0f, on ? 0.28f : 0.14f), 8);
            float z = on ? 9f : 6f;
            EfBall(c + back * (1.2f * s), z, 2.9f * s, col, 10);
            for (int k = -1; k <= 1; k++)
                EfBall(c - back * (2.7f * s) + side * (k * 2.4f * s), z + 0.8f, 1.4f * s, col, 6);
        }

        /// A skull in the air over `c`, looking at the camera.
        void IndSkull(V2 c, float s, Rgba col, bool on, Rgba socket)
        {
            if (!on)
                col = col.WithAlpha(0.32f);
            Circle(c, 4f * s, new Rgba(0f, 0f, 0f, on ? 0.28f : 0.14f), 8);
            float z = on ? 10f : 7f;
            EfBall(c, z, 3.7f * s, col, 10);
            Vector3 m = EfV(c, z), x = pvRight * s, y = pvUp * s, near = pvFwd * (-3f * s);
            EfStick(m - x * 1.8f - y * 3.4f, m + x * 1.8f - y * 3.4f, 2.6f * s, 2.6f * s, col, col);  // the jaw
            if (on)
                for (int k = -1; k <= 1; k += 2)
                    EfStick(m + near + x * (k * 1.4f - 0.3f) - y * 0.3f, m + near + x * (k * 1.4f + 0.3f) - y * 0.3f, 1.9f * s, 1.9f * s, socket, socket);
        }

        // --- Where it will hit ------------------------------------------------------------------------------------------------

        /// The edge of an area as a low wall of light standing on it, `h` px high (3D only: the look draws its ring on the floor as ever).
        void IndWall(V2 c, float r, float h, Rgba col, float start = 0f, float sweep = MathX.Tau)
        {
            if (Ef3D)
                EfWave(c, r, h, col, 48, start, sweep, 0.12f);
        }

        /// The two long sides of a lane from `a` to `b`, `half` px to each side, standing (3D only).
        void IndLane(V2 a, V2 b, float half, float h, Rgba col)
        {
            V2 way = b - a;
            float len = way.Length;
            if (!Ef3D || len < 1f)
                return;
            V2 side = (way / len).Orthogonal() * half;
            int n = Mathf.Clamp((int)(len / 80f), 1, 40);
            var gone = col.WithAlpha(0f);
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < n; i++)
                    EfSheet(a + side * s + way * ((float)i / n), a + side * s + way * ((i + 1f) / n), 0f, h, col, gone);
        }

        /// The sides and the far edge of a cone from `o`, standing (3D only).
        void IndCone(V2 o, float aim, float half, float from, float reach, float h, Rgba col)
        {
            if (!Ef3D)
                return;
            const int n = 8;
            var gone = col.WithAlpha(0f);
            for (int s = -1; s <= 1; s += 2)
            {
                V2 d = V2.FromAngle(aim + s * half);
                for (int i = 0; i < n; i++)
                    EfSheet(o + d * Mathf.Lerp(from, reach, (float)i / n), o + d * Mathf.Lerp(from, reach, (i + 1f) / n), 0f, h, col, gone);
            }
            IndWall(o, reach, h, col, aim - half, 2f * half);
        }

        /// `n` brackets round a target, `span` of the circle each, from angle `turn`: at its chest in the 3D view.
        void IndHold(V2 c, float r, float width, Rgba col, int segs, float turn, int n, float span)
        {
            for (int i = 0; i < n; i++)
            {
                float a = turn + i * MathX.Tau / n;
                if (!Ef3D)
                    Arc(c, r, width, col, segs, a, span);
                else
                {
                    Arc(c, r, width * 2f, new Rgba(0f, 0f, 0f, 0.22f * col.A), 6, a, span);
                    EfPlate(c, r - width * 0.5f, width, a, span, IndChest - 3.5f, IndChest + 3.5f, col, col.Mix(Rgba.White, 0.5f).WithAlpha(col.A), 3);
                }
            }
        }

        /// The way a beam will go, `half` px to each side, from `z` over `a` to the height shots fly at over `b`: its two edges and a sheet between
        /// them, its shadow under it, a ball where it `bounced`. False in Top-down.
        bool IndBeam(V2 a, V2 b, float half, float z, Rgba col, float al, bool bounced)
        {
            if (!Ef3D)
                return false;
            V2 d = b - a;
            float len = d.Length;
            V2 side = d.Orthogonal() / len * half;
            int n = Mathf.Clamp(Mathf.CeilToInt(len / 60f), 1, 20);
            Rgba edge = col.WithAlpha(Mathf.Min(1f, al * 3.2f)), sheet = col.WithAlpha(al);
            if (z <= 0f)
                z = PvShotLift;
            for (int i = 0; i < n; i++)
            {
                V2 p = a + d * (i / (float)n), q = a + d * ((i + 1f) / n);
                float zp = Mathf.Lerp(z, PvShotLift, Mathf.Clamp01(i / (float)n * 2f)), zq = Mathf.Lerp(z, PvShotLift, Mathf.Clamp01((i + 1f) / n * 2f));
                Line(p, q, half * 2f, new Rgba(0f, 0f, 0f, 0.16f));
                EfSolidAt((p + q) * 0.5f);
                Color ink = EfInk(sheet);
                EfQuadCam(EfCam(EfV(p + side, zp)), EfCam(EfV(q + side, zq)), EfCam(EfV(q - side, zq)), EfCam(EfV(p - side, zp)), ink, ink, ink, ink);
                EfSolidDone();
                EfStick(EfV(p + side, zp), EfV(q + side, zq), 1.5f, 1.5f, edge, edge);
                EfStick(EfV(p - side, zp), EfV(q - side, zq), 1.5f, 1.5f, edge, edge);
            }
            if (bounced)
                EfBall(a, PvShotLift, 4f, col.WithAlpha(0.8f), 8);
            return true;
        }

        /// The way of something thrown from `z0` over `a` down to `b`, `rise` px higher in its middle: `n` beads, the `i`th `r0` to `r1` px, over their
        /// shadows (3D only).
        void IndLob(V2 a, float z0, V2 b, float rise, int n, float r0, float r1, Rgba col, float slide = 0f)
        {
            if (!Ef3D)
                return;
            for (int i = 0; i < n; i++)
            {
                float k = (i + 0.5f + slide) / n;
                if (k >= 1f)
                    continue;
                V2 at = V2.Lerp(a, b, k);
                float r = Mathf.Lerp(r0, r1, k);
                Circle(at, r * 0.8f, new Rgba(0f, 0f, 0f, 0.22f), 6);
                EfBall(at, Mathf.Max(r, EfArcUp(k, z0, rise)), r, col.WithAlpha(col.A * (0.6f + 0.4f * k)), 8);
            }
        }

        // --- The aim line -----------------------------------------------------------------------------------------------------

        /// The Pixel Beam's squares as cubes along the line (inside its effect, IndAim). False in Top-down and in the menus.
        bool IndPixels(V2 from, V2 dir, float reach, float t, Rgba c, bool capped)
        {
            if (!Ef3D || !efIn)
                return false;
            for (float d = 0f; d < reach; d += 8f)
            {
                bool on = ((int)System.Math.Floor((d - t * 60f) / 8f) % 3 + 3) % 3 != 0;
                IndCube(EfV(from + dir * d), dir, on ? 4f : 2.4f, c.WithAlpha(on ? 0.9f * AimFade(d, reach, 0.5f) + 0.1f : 0.2f));
            }
            if (capped)
                for (int k = -1; k <= 1; k++)
                    IndCube(EfV(from + dir * reach + dir.Orthogonal() * (k * 4.4f)), dir, 4f, c.WithAlpha(0.95f));
            return true;
        }

        void IndCube(Vector3 at, V2 dir, float s, Rgba col)
        {
            V2 p = new V2(at.x, at.y);
            EfSlab(p - dir * (s * 0.5f), p + dir * (s * 0.5f), s, at.z - s * 0.5f, at.z + s * 0.5f, col, default(Rgba));
        }

        /// The Helix as two strands winding round the line, a rung between them every so often. False in Top-down and in the menus.
        bool IndTwist(V2 from, V2 dir, V2 side, float reach, float t, Rgba c1, Rgba c2, bool capped)
        {
            if (!Ef3D || !efIn)
                return false;
            Vector3 a0 = Vector3.zero, b0 = Vector3.zero;
            int i = 0;
            for (float d = 0f; d <= reach; d += 4f, i++)
            {
                float ph = d / 56f * MathX.Tau - t * 5f, r = 5f * Mathf.Min(1f, d / 24f), f = AimFade(d, reach, 0.5f);
                Vector3 m = EfV(from + dir * d), o = new Vector3(side.X, side.Y, 0f) * (Mathf.Sin(ph) * r) + new Vector3(0f, 0f, Mathf.Cos(ph) * r);
                if (i > 0)
                {
                    EfStick(a0, m + o, 2f, 2f, c1.WithAlpha(0.8f * f), c1.WithAlpha(0.8f * f));
                    EfStick(b0, m - o, 2f, 2f, c2.WithAlpha(0.8f * f), c2.WithAlpha(0.8f * f));
                }
                if (i % 4 == 3)
                    EfStick(m + o, m - o, 1f, 1f, c1.WithAlpha(0.25f * f), c2.WithAlpha(0.25f * f));
                a0 = m + o;
                b0 = m - o;
            }
            if (capped)
                EfBall(from + dir * reach, EfV(from + dir * reach).z, 3.4f, c2.WithAlpha(0.9f), 8);
            return true;
        }

        /// How high over the floor point `at` the pointer is on the screen: 0 on the floor, on an enemy's body where you point at it.
        float IndPointerZ(V2 at)
        {
            if (!pvCamReady)
                return 0f;
            V2 m = MouseScreen;
            Vector3 d = pvRight * ((m.X - pvCx) / pvFocal) + pvUp * ((m.Y - pvCy) / pvFocal) + pvFwd;
            float along = d.x * pvFwd.x + d.y * pvFwd.y;
            if (along < 1e-4f)
                return 0f;
            return Mathf.Clamp(pvCam.z + d.z * (((at.X - pvCam.x) * pvFwd.x + (at.Y - pvCam.y) * pvFwd.y) / along), 0f, 40f);
        }

        /// Your aim line in the 3D view: from the gun's end straight to what is under the pointer, `reach` px of the way there (short of it, it stops in
        /// the air), and its shadow on the floor under it. False in Top-down.
        bool IndAim(Player me, int look, V2 cursor, V2 from, V2 dir, float reach, float toCursor, bool capped, float t)
        {
            if (!Ef3D)
                return false;
            if (!GunTipOf(me, 1, out V2 a, out float z0) || TwoGuns(me.Weapon.Id))  // (two guns: from between them)
            {
                if (z0 <= 0f)
                    z0 = PvShotLift;
                a = from;
            }
            V2 end = from + dir * toCursor;  // (where you aim, as far as the pointer: turning, the gun lags behind it)
            float z1 = end.CloserThan(cursor, 14f) ? IndPointerZ(cursor) : 0f;
            V2 way = end - a;
            float len = way.Length;
            if (toCursor < 4f || len < 12f)
                return true;
            float part = Mathf.Clamp01(reach / Mathf.Max(1f, toCursor));
            V2 b = a + way * part, d = way / len;
            z1 = Mathf.Lerp(z0, z1, part);
            len *= part;
            for (int i = 0; i < 6; i++)  // its shadow, gone at the far end
                Line(V2.Lerp(a, b, i / 6f), V2.Lerp(a, b, (i + 1f) / 6f), 3.5f, new Rgba(0f, 0f, 0f, 0.2f * (1f - i / 6f)));
            EfBegin(a, z0);
            EfSlope(a, z0, b, z1);
            DrawAimLook(look, a, d, len, t, me.Def.Color, capped);
            EfLevel(z1);
            EfEnd();
            return true;
        }
    }
}
