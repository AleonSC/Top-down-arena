using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Blood Brawler's look, the Puppet Fists (Core/BloodBrawler.cs; mockup Docs/Mockups/puppet-fists.html).
    ///   - Two phantom blood fists on strings from the held hand (DrawBsFists, every frame for each player holding it): they
    ///     hover by you, fly out to hover by the marked enemy while the string is going, and play each move's keyframes
    ///     (BfPose, from the newest FxKind.BsBlow: the move's step and age) relative to it, blending out of wherever they were
    ///     so one move flows into the next. They leave a streak when they move fast, rise off their shadows for the Uppercut
    ///     and Double Rise, and plunge into it for the Heart Rip. The strings sag when slack and pull taut at range, with
    ///     beads of blood running out to the fists; the mark is three bone ticks circling the enemy.
    ///   - Grip & Pound (`Player.GripT`, `GripSrc`, `GripBound`, `GripN`): the fists hold the gripped enemy by its sides and
    ///     punch in from each side with each press (codes 21/22); a ring round it empties as the stun runs out, threads tie
    ///     the others to it; then the fists wind back and drive it all away (code 31).
    ///   - Each hit (DrawBsBlowFx, from the fx's age): a white flash, sparks and blood thrown out the far side; your own hits
    ///     shake the screen a little and the big ones hold the picture for a moment. Enemies thrown up ride above their
    ///     shadows (BsLiftOf, read by DrawEnemy).
    public partial class ArenaApp
    {
        static readonly Rgba BsDark = Hx(0x5a0610), BsRedC = Hx(0xe0283e), BsBright = Hx(0xff5a6a), BsHot = Hx(0xffd8dc);
        static readonly Rgba BsBoneC = Hx(0xefe4cc), BsClot = Hx(0x62d0bf);
        const float BsLiftPx = 38f, BfRise = 16f;  // how high a lifted enemy rides; how high a fist rises per unit of scale above 1

        // ---- the move keyframes: (time as a share of the move, x toward the target, y across, scale, ease) -------------------

        struct BfKey
        {
            public float T, X, Y, S;
            public int E;  // 0 in-out, 1 out, 2 in
            public BfKey(float t, float x, float y, float s = 1f, int e = 0) { T = t; X = x; Y = y; S = s; E = e; }
        }

        static readonly V2 BfOL = new V2(-62f, -30f), BfOR = new V2(-62f, 30f);  // the fists' rest by the target (its near side)
        static BfKey K(float t, V2 p, float s = 1f, int e = 0) => new BfKey(t, p.X, p.Y, s, e);
        static BfKey K(float t, float x, float y, float s = 1f, int e = 0) => new BfKey(t, x, y, s, e);

        // [step][0 left, 1 right]: null leaves that fist at rest. Flurry and Grab & Reel are worked out in BfPose.
        static readonly BfKey[][][] BfKeys =
        {
            null,
            new[] { new[] { K(0f, BfOL), K(0.35f, -18f, -6f, 1f, 1), K(1f, BfOL, 1f, 2) }, null },                                       // Left Jab
            new[] { null, new[] { K(0f, BfOR), K(0.25f, -84f, 38f, 1f, 1), K(0.45f, -18f, 4f, 1f, 2), K(1f, BfOR) } },                    // Right Cross
            new[] { null, new[] { K(0f, BfOR), K(0.3f, -38f, 24f, 0.75f, 1), K(0.45f, -12f, 2f, 1.9f, 2), K(1f, BfOR) } },               // Uppercut
            new[] { new[] { K(0f, BfOL), K(0.2f, -36f, -24f, 0.75f, 1), K(0.35f, -12f, -4f, 1.9f, 2), K(0.8f, BfOL) },                    // Double Rise
                    new[] { K(0f, BfOR), K(0.42f, -36f, 24f, 0.75f, 1), K(0.6f, -12f, 4f, 2.1f, 2), K(1f, BfOR) } },
            null,                                                                                                                         // Flurry
            null,                                                                                                                         // Grab & Reel
            new[] { new[] { K(0f, BfOL), K(0.35f, -4f, -6f, 0.7f, 2), K(0.68f, -4f, -6f, 0.7f), K(0.82f, -92f, -26f, 1.1f, 1), K(1f, BfOL) },  // Heart Rip
                    new[] { K(0f, BfOR), K(0.35f, -4f, 6f, 0.7f, 2), K(0.68f, -4f, 6f, 0.7f), K(0.82f, -92f, 26f, 1.1f, 1), K(1f, BfOR) } },
        };

        static float BfEase(int e, float x) => e == 1 ? 1f - (1f - x) * (1f - x) : e == 2 ? x * x : x < 0.5f ? 2f * x * x : 1f - 2f * (1f - x) * (1f - x);
        static float BfSeg(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));
        static float BfPoke(float t, float hit) => t < hit ? 1f - (1f - t / hit) * (1f - t / hit) : 1f - BfSeg(t, hit, 1f) * BfSeg(t, hit, 1f);

        static void BfPath(BfKey[] keys, float t, out V2 p, out float s)
        {
            if (t <= keys[0].T)
            {
                p = new V2(keys[0].X, keys[0].Y);
                s = keys[0].S;
                return;
            }
            for (int i = 1; i < keys.Length; i++)
                if (t <= keys[i].T)
                {
                    var a = keys[i - 1];
                    var b = keys[i];
                    float f = BfEase(b.E, BfSeg(t, a.T, b.T));
                    p = new V2(a.X + (b.X - a.X) * f, a.Y + (b.Y - a.Y) * f);
                    s = a.S + (b.S - a.S) * f;
                    return;
                }
            var k = keys[keys.Length - 1];
            p = new V2(k.X, k.Y);
            s = k.S;
        }

        /// Both fists for move `step` at `u` (a share of the move), in the target's frame (x toward it, y across).
        static void BfPose(int step, float u, out V2 l, out float sl, out V2 r, out float sr)
        {
            l = BfOL; r = BfOR; sl = sr = 1f;
            if (step == 5)  // Flurry: six jabs, left and right in turn
            {
                int i = Mathf.Min(5, (int)(u * 6f));
                float f = BfPoke(u * 6f - i, 0.45f);
                float y = i == 0 ? -6f : i == 1 ? 5f : i == 2 ? -2f : i == 3 ? 8f : i == 4 ? -9f : 2f;
                if (i % 2 == 0)
                    l = V2.Lerp(BfOL, new V2(-17f, y), f);
                else
                    r = V2.Lerp(BfOR, new V2(-17f, y), f);
                return;
            }
            if (step == 6)  // Grab & Reel: they close on it and hold it while it's dragged in
            {
                float g = u < 0.3f ? BfEase(1, u / 0.3f) : u < 0.8f ? 1f : 1f - BfEase(0, BfSeg(u, 0.8f, 1f));
                l = V2.Lerp(BfOL, new V2(-15f, -18f), g);
                r = V2.Lerp(BfOR, new V2(-15f, 18f), g);
                return;
            }
            var keys = step >= 1 && step < BfKeys.Length ? BfKeys[step] : null;
            if (keys == null)
                return;
            if (keys[0] != null)
                BfPath(keys[0], u, out l, out sl);
            if (keys[1] != null)
                BfPath(keys[1], u, out r, out sr);
            if (step == 7 && u > 0.35f && u < 0.68f)  // Heart Rip: they shake inside it
            {
                float j = Mathf.Sin(u * 120f) * 2f;
                l.Y += j;
                r.Y -= j;
            }
        }

        // ---- per player: where the fists are drawn, and the hits already felt -----------------------------------------------

        class BfFists
        {
            public V2 L, R, StartL, StartR;
            public float SL = 1f, SR = 1f, StartSL = 1f, StartSR = 1f, At = -1f;
            public float Up;  // the 3D view: how high what they're on is off the floor
            public Effect Move;
            public readonly V2[] TrailL = new V2[4], TrailR = new V2[4];
        }

        readonly Dictionary<int, BfFists> bfFists = new Dictionary<int, BfFists>();
        readonly HashSet<Effect> bfLive = new HashSet<Effect>();
        readonly Dictionary<Effect, float> bfSeen = new Dictionary<Effect, float>();  // each blow's age last frame (the hits it crossed since)

        static V2 BsHand(Player p) => p.Disp + V2.FromAngle(p.Aim) * 14f;

        static V2 BsBez(V2 a, V2 c, V2 b, float u)
        {
            float v = 1f - u;
            return a * (v * v) + c * (2f * v * u) + b * (u * u);
        }

        /// How much faster than its listed time a blow plays (Fire Rate shortens the move and its fx alike).
        static float BfSpeed(Effect fx, int step) => Mathf.Max(0.1f, Game.BsFxDur(step) / Mathf.Max(0.01f, fx.Dur));

        static int BfCode(Effect fx) => (int)(fx.Radius + 0.5f);

        /// The newest blow `p` sent with one of codes [lo, hi] (null: none playing).
        Effect BfLatest(Player p, int lo, int hi)
        {
            Effect best = null;
            foreach (var fx in FxOf(FxKind.BsBlow))
            {
                if (fx.Kind != FxKind.BsBlow || (int)fx.Pos2.Y != p.Id)
                    continue;
                int c = BfCode(fx);
                if (c >= lo && c <= hi && (best == null || fx.T < best.T))
                    best = fx;
            }
            return best;
        }

        /// Where an enemy is drawn (lifted by the Uppercut or the Double Rise: from above, further up the screen; the 3D view lifts it off the floor, PvAloft).
        V2 BsBody(Enemy e) => Pv3D ? e.Disp : e.Disp - new V2(0f, BsLiftOf(e));

        readonly Dictionary<int, float> bsLift = new Dictionary<int, float>();
        float bsLiftAt = -1f;
        Game bsLiftGame;

        /// How high (px) enemy `e` rides above its shadow: the Uppercut and the Double Rise throw it up and let it drop.
        float BsLiftOf(Enemy e)
        {
            if (bsLiftGame != game || bsLiftAt != game.AnimT)
            {
                bsLiftGame = game;
                bsLiftAt = game.AnimT;
                bsLift.Clear();
                foreach (var fx in FxOf(FxKind.BsBlow))
                {
                    if (fx.Kind != FxKind.BsBlow)
                        continue;
                    int code = BfCode(fx), step = code % 10;
                    if (code > 20 || step != 3 && step != 4)
                        continue;
                    float air = step == 3 ? Game.BfUpAir : Game.BfRiseAir;
                    float a = fx.T * BfSpeed(fx, step) - Game.BsHitDelay(step);
                    if (a <= 0f || a >= air)
                        continue;
                    float h = BsLiftPx * (step == 4 ? 1.2f : 1f) * Mathf.Sin(MathX.Pi * a / air) * (code >= 10 ? 0.7f : 1f);
                    int id = (int)fx.Pos2.X;
                    if (!bsLift.TryGetValue(id, out var was) || was < h)
                        bsLift[id] = h;
                }
            }
            return bsLift.Count > 0 && bsLift.TryGetValue(e.Id, out var lift) ? lift : 0f;
        }

        /// Called each frame for each player holding the Blood Brawler: the fists, their strings, the mark and the grip.
        void DrawBsFists(Player p, float t)
        {
            if (p.Downed || p.Weapon.Id != WeaponId.BloodBrawler)
            {
                bfFists.Remove(p.Id);
                return;
            }
            if (!bfFists.TryGetValue(p.Id, out var st))
                bfFists[p.Id] = st = new BfFists();
            float dt = st.At < 0f ? 1f : Mathf.Clamp(t - st.At, 0f, 0.1f);
            bool first = st.At < 0f;
            st.At = t;
            V2 hand = BsHand(p), aim = V2.FromAngle(p.Aim);
            bool mine = p.Id == game.MyId;
            FeelBsHits(p, dt, mine);

            Enemy mark = null, held = null;
            if (p.BsTarget != 0 && p.BsT > 0f && game.Enemies.TryGetValue(p.BsTarget, out var m0) && m0.Hp > 0f)
                mark = m0;
            if (p.GripT > 0f && game.Enemies.TryGetValue(p.GripSrc, out var h0) && h0.Hp > 0f)
                held = h0;

            // what the fists want to do this frame
            V2 wl, wr;
            float wsl = 1f, wsr = 1f, rate = 14f;
            bool direct = false;
            float bob = Mathf.Sin(t * 3f + p.Id) * 2.5f;
            var push = BfLatest(p, Game.BfCodePush, Game.BfCodePush);
            var move = held == null ? BfLatest(p, 1, Game.BfSteps) : null;
            Enemy moveOn = null;
            int step = move != null ? BfCode(move) : 0;
            float u = 0f;
            if (move != null)
            {
                u = move.T * BfSpeed(move, step) / Game.BsStepTime(step);
                if (u >= 1f || !game.Enemies.TryGetValue((int)move.Pos2.X, out moveOn) || moveOn.Hp <= 0f)
                    move = null;
            }
            if (held != null)
            {
                V2 c = BsBody(held), d = (c - hand).Normalized(), n = d.Orthogonal();
                float r = held.Radius;
                var pl = BfLatest(p, Game.BfCodePunchL, Game.BfCodePunchL);
                var pr = BfLatest(p, Game.BfCodePunchR, Game.BfCodePunchR);
                float fl = pl != null && pl.T < 0.13f ? BfPoke(pl.T / 0.13f, 0.35f) : 0f;
                float fr = pr != null && pr.T < 0.13f ? BfPoke(pr.T / 0.13f, 0.35f) : 0f;
                wl = c - d * 2f - n * Mathf.Lerp(r + 22f, r * 0.45f, fl);
                wr = c - d * 2f + n * Mathf.Lerp(r + 22f, r * 0.45f, fr);
                wsl = 1f + 0.15f * fl;
                wsr = 1f + 0.15f * fr;
                rate = 40f;
                direct = fl > 0f || fr > 0f;
            }
            else if (push != null && push.T < Game.BfPushFx && game.Enemies.TryGetValue((int)push.Pos2.X, out var pe))
            {
                V2 c = pe.Disp, d = (c - hand).Normalized(), n = d.Orthogonal();
                float k = push.T / Game.BfPushFx;
                if (k < 0.42f)  // wind back to you...
                {
                    wl = hand + d * 22f - n * 30f;
                    wr = hand + d * 22f + n * 30f;
                    rate = 30f;
                }
                else  // ...and drive it away
                {
                    float f = BfEase(2, BfSeg(k, 0.42f, 0.52f));
                    wl = V2.Lerp(hand + d * 22f - n * 30f, c - d * (pe.Radius + 4f) - n * 10f, f);
                    wr = V2.Lerp(hand + d * 22f + n * 30f, c - d * (pe.Radius + 4f) + n * 10f, f);
                    wsl = wsr = 1f + 0.3f * f;
                    direct = k < 0.6f;
                    rate = 20f;
                }
            }
            else if (move != null)
            {
                V2 c = BsBody(moveOn), d = (c - hand).Normalized(), n = d.Orthogonal();
                BfPose(step, u, out var kl, out var ksl, out var kr, out var ksr);
                wl = c + d * kl.X + n * kl.Y;
                wr = c + d * kr.X + n * kr.Y;
                wsl = ksl;
                wsr = ksr;
                if (move != st.Move)  // a new move: blend out of wherever the fists are now
                {
                    st.Move = move;
                    BfPose(step, 0f, out var zl, out var zsl, out var zr, out var zsr);
                    st.StartL = st.L - (c + d * zl.X + n * zl.Y);
                    st.StartR = st.R - (c + d * zr.X + n * zr.Y);
                    st.StartSL = st.SL - zsl;
                    st.StartSR = st.SR - zsr;
                }
                float blendEnd = Mathf.Max(0.12f, Game.BfMoves[step].HitAt[0] * 0.9f);
                float b = 1f - BfEase(1, Mathf.Clamp01(u / blendEnd));
                wl += st.StartL * b;
                wr += st.StartR * b;
                wsl += st.StartSL * b;
                wsr += st.StartSR * b;
                direct = true;
            }
            else if (mark != null)  // the string's going: they hover by the mark
            {
                V2 c = BsBody(mark), d = (c - hand).Normalized(), n = d.Orthogonal();
                wl = c + d * BfOL.X + n * (BfOL.Y + bob);
                wr = c + d * BfOR.X + n * (BfOR.Y - bob);
                rate = 12f;
            }
            else  // at rest by you
            {
                V2 n = aim.Orthogonal();
                wl = hand + aim * 22f - n * (24f + bob);
                wr = hand + aim * 22f + n * (24f - bob);
                rate = 9f;
            }
            if (direct || first)
            {
                st.L = wl;
                st.R = wr;
                st.SL = wsl;
                st.SR = wsr;
            }
            else
            {
                float f = 1f - Mathf.Exp(-rate * dt);
                st.L = V2.Lerp(st.L, wl, f);
                st.R = V2.Lerp(st.R, wr, f);
                st.SL += (wsl - st.SL) * f;
                st.SR += (wsr - st.SR) * f;
            }
            float up = Pv3D && (held ?? (move != null ? moveOn : mark)) is Enemy on ? BsLiftOf(on) : 0f;
            st.Up = direct || first ? up : st.Up + (up - st.Up) * (1f - Mathf.Exp(-rate * dt));
            if (move == null)
                st.Move = null;
            for (int i = st.TrailL.Length - 1; dt > 0f && i > 0; i--)  // (a second draw this frame leaves the streak alone)
            {
                st.TrailL[i] = st.TrailL[i - 1];
                st.TrailR[i] = st.TrailR[i - 1];
            }
            st.TrailL[0] = st.L;
            st.TrailR[0] = st.R;
            if (first)
                for (int i = 1; i < st.TrailL.Length; i++)
                {
                    st.TrailL[i] = st.L;
                    st.TrailR[i] = st.R;
                }

            // the grip: the stun running out round the held one, threads to the others
            if (held != null)
            {
                V2 c = BsBody(held);
                float left = Mathf.Clamp01(p.GripT / Game.GripStun);
                Arc(c, held.Radius + 16f, 3f, BsClot.WithAlpha(0.25f), 36);
                Arc(c, held.Radius + 16f, 3f, BsClot.WithAlpha(0.9f), 36, -MathX.Pi / 2f, MathX.Tau * left);
                for (int i = 0; i < Mathf.Min(p.GripN, 40); i++)  // a bead round it for each punch
                {
                    V2 bp = c + V2.FromAngle(-MathX.Pi / 2f + i * MathX.Tau / 40f) * (held.Radius + 23f);
                    Circle(bp, 1.6f, BsBright.WithAlpha(0.9f), 6);
                }
                foreach (int id in p.GripBound)
                    if (game.Enemies.TryGetValue(id, out var o) && o.Hp > 0f)
                    {
                        V2 op = BsBody(o), dd = op - c;
                        int nseg = Mathf.Max(4, (int)(dd.Length / 10f));
                        for (int i = 0; i < nseg; i += 2)
                            Line(c + dd * ((float)i / nseg), c + dd * ((float)(i + 1) / nseg), 1.6f, BsRedC.WithAlpha(0.75f));
                        Arc(op, o.Radius + 6f, 1.6f, BsClot.WithAlpha(0.7f), 24, t * 1.5f + id, MathX.Tau * 0.75f);
                    }
            }
            else if (mark != null)  // the mark: three bone ticks circling it
            {
                V2 to = BsBody(mark);
                float alpha = Mathf.Clamp01(p.BsT / 0.4f), R = mark.Radius + 9f;
                for (int i = 0; i < 3; i++)
                {
                    float a = t * 1.8f + i * MathX.Tau / 3f;
                    Arc(to, R, 2f, BsBoneC.WithAlpha(0.9f * alpha), 8, a, 0.6f);
                    V2 dir = V2.FromAngle(a + 0.3f), tip = to + dir * (R + 7f), bb = to + dir * (R + 1.5f);
                    SetColor(BsBoneC.WithAlpha(alpha));
                    Tri(tip, bb + dir.Orthogonal() * 2.6f, bb - dir.Orthogonal() * 2.6f);
                }
            }

            // the strings, then the fists
            V2 side = aim.Orthogonal();
            BfString(hand - side * 3f, st.L, st.SL, st.Up, t, 0);
            BfString(hand + side * 3f, st.R, st.SR, st.Up, t, 1);
            Circle(hand, 4f + 1.2f * Mathf.Sin(t * 8f), BsBright.WithAlpha(0.45f), 10);
            V2 face = held != null ? BsBody(held) : move != null ? BsBody(moveOn) : mark != null ? BsBody(mark) : hand + aim * 200f;
            var rim = BloodRim(p.Id);
            BfDrawFist(st.L, st.SL, st.Up, st.TrailL, face, rim);
            BfDrawFist(st.R, st.SR, st.Up, st.TrailR, face, rim);
            EfLevel(EfHand);
        }

        /// A string from the hand to a fist: it sags when slack and pulls taut at range, with beads of blood running out along it.
        /// The fist is `s` big (BfDrawFist), what it's on `high` off the floor.
        void BfString(V2 from, V2 to, float s, float high, float t, int k)
        {
            if (!Ef3D)
                to -= new V2(0f, (s - 1f) * BfRise);
            V2 dd = to - from;
            float L = dd.Length;
            if (L < 4f)
                return;
            float sag = 3f + 20f * (1f - Mathf.Min(1f, L / 260f));
            V2 c = (from + to) * 0.5f + new V2(0f, Ef3D ? 0f : sag);
            EfSlope(from, EfHand, to, BfFistZ(s, high));
            int segs = Mathf.Clamp((int)(L / 12f), 6, 30);
            V2 prev = from;
            for (int i = 1; i <= segs; i++)
            {
                V2 pt = BsBez(from, c, to, (float)i / segs);
                Line(prev, pt, 4.5f, BsRedC.WithAlpha(0.14f));
                prev = pt;
            }
            prev = from;
            for (int i = 1; i <= segs; i++)
            {
                V2 pt = BsBez(from, c, to, (float)i / segs);
                Line(prev, pt, 1.3f, BsBright.WithAlpha(0.8f));
                prev = pt;
            }
            for (int i = 0; i < 3; i++)
            {
                float u = MathX.Fmod(t * 1.3f + i / 3f + k * 0.17f, 1f);
                Circle(BsBez(from, c, to, u), 1.8f, BsBright.WithAlpha(0.9f * Mathf.Sin(u * MathX.Pi)), 8);
            }
        }

        /// The 3D view: how high a fist `s` big is.
        static float BfFistZ(float s, float high) => EfHand + (s - 1f) * BfRise * 1.6f + high;

        /// A fist at `at` (on the ground: it's drawn BfRise px higher per unit of scale above 1), knuckles toward `face`, its streak behind it.
        void BfDrawFist(V2 at, float s, float high, V2[] trail, V2 face, Rgba rim)
        {
            float lift = (s - 1f) * BfRise, sz = 0.8f + 0.2f * s;
            V2 toward = face - at;
            wpTint = Rgba.White.Mix(rim, 0.15f);
            if (WpLoose("PhantomFist", at, toward.IsZero ? 0f : toward.Angle, BfFistZ(s, high), 1f, 1.05f * sz))
            {
                EfLevel(BfFistZ(s, high));
                if ((trail[0] - trail[trail.Length - 1]).Length > 6f)  // the streak
                    for (int i = 1; i < trail.Length; i++)
                        Line(trail[i - 1], trail[i], 13f * sz * (1f - i * 0.2f), rim.WithAlpha(0.3f * (1f - i * 0.25f)));
                return;  // (the 3D view: Views/Models/WeaponBlender.cs)
            }
            wpTint = Rgba.White;
            V2 up = new V2(0f, lift);
            Ellipse(at + new V2(0f, 3f), 10f * Mathf.Max(0.55f, 1f - lift * 0.02f), 4.5f * Mathf.Max(0.55f, 1f - lift * 0.02f), 0f, new Rgba(0f, 0f, 0f, 0.4f), 14);
            V2 body = at - up;
            float speed = (trail[0] - trail[trail.Length - 1]).Length;
            if (speed > 6f)  // the streak
            {
                V2 prev = body;
                for (int i = 1; i < trail.Length; i++)
                {
                    V2 pt = trail[i] - up;
                    Line(prev, pt, 13f * sz * (1f - i * 0.2f), rim.WithAlpha(Mathf.Min(0.35f, speed / 120f) * (1f - i * 0.25f)));
                    prev = pt;
                }
            }
            V2 dir = (face - body).Normalized();
            if (dir.IsZero)
                dir = new V2(1f, 0f);
            Circle(body, 15f * sz, rim.WithAlpha(0.16f), 14);
            BsFist(body + dir * (6f * sz), dir, 1.05f * sz, 1f, rim);
        }

        /// The phantom fist: knuckles along +dir at `at`, scale `s`, edged in its owner's `rim` (HemomancerLook.cs BloodRim).
        void BsFist(V2 at, V2 dir, float s, float a, Rgba rim)
        {
            V2 n = dir.Orthogonal();
            Quad(at - dir * (18f * s) - n * (8.6f * s), at + dir * (4f * s) - n * (11.3f * s), at + dir * (4f * s) + n * (11.3f * s), at - dir * (18f * s) + n * (8.6f * s), rim.WithAlpha(0.9f * a));
            float ang = Mathf.Atan2(dir.Y, dir.X);
            Quad(at - dir * (16f * s) - n * (7f * s), at + dir * (3f * s) - n * (9.5f * s), at + dir * (3f * s) + n * (9.5f * s), at - dir * (16f * s) + n * (7f * s), BsDark.WithAlpha(0.95f * a));
            Quad(at - dir * (14f * s) - n * (6f * s), at + dir * (2f * s) - n * (8.5f * s), at + dir * (2f * s) + n * (8.5f * s), at - dir * (14f * s) + n * (6f * s), BsRedC.WithAlpha(0.95f * a));
            Quad(at - dir * (8f * s) - n * (7f * s), at + dir * (2f * s) - n * (8.5f * s), at + dir * (2f * s) - n * (2f * s), at - dir * (8f * s) - n * (2f * s), BsBright.WithAlpha(0.55f * a));
            Ellipse(at - dir * (9f * s) + n * (9f * s), 5f * s, 3f * s, ang, BsDark.WithAlpha(0.95f * a), 10);  // the thumb
            for (int i = 0; i < 4; i++)
            {
                V2 k = at + dir * (5f * s) + n * ((-7.5f + 5f * i) * s);
                Ellipse(k, 5f * s, 3.4f * s, ang, BsDark.WithAlpha(0.9f * a), 10);
                Ellipse(k, 4f * s, 2.6f * s, ang, BsBoneC.WithAlpha(0.95f * a), 10);
            }
        }

        static float BsHash(float x)
        {
            float f = MathX.Fmod(Mathf.Sin(x * 12.9898f) * 43758.547f, 1f);
            return f < 0f ? f + 1f : f;
        }

        /// The hits `p`'s blows crossed since last frame: sparks, and for your own a little shake (a big hit holds the picture).
        void FeelBsHits(Player p, float dt, bool mine)
        {
            foreach (var fx in FxOf(FxKind.BsBlow))
            {
                if (fx.Kind != FxKind.BsBlow || (int)fx.Pos2.Y != p.Id)
                    continue;
                bfLive.Add(fx);
                float was = bfSeen.TryGetValue(fx, out var w) ? w : -1f;
                bfSeen[fx] = fx.T;
                if (was < 0f && fx.T > dt + 0.05f)
                    continue;  // (one that was already playing when we first saw it)
                int code = BfCode(fx), step = code % 10;
                V2 at = game.Enemies.TryGetValue((int)fx.Pos2.X, out var e) ? BsBody(e) : fx.Pos;
                float big = 0f;
                int n = 0;
                if (code >= 1 && code <= 17)
                {
                    float sp = BfSpeed(fx, step);
                    var m = Game.BfMoves[step];
                    for (int i = 0; i < m.HitAt.Length; i++)
                    {
                        float h = m.HitAt[i] * m.Dur / sp;
                        if (was < h && fx.T >= h)
                        {
                            n++;
                            big = Mathf.Max(big, step == 7 ? 0.5f : step == 3 || step == 4 ? 0.4f : step == 5 ? 0.12f : 0.25f);
                        }
                    }
                    if (code >= 10)
                        big *= 0.5f;
                }
                else if (code == Game.BfCodePunchL || code == Game.BfCodePunchR)
                {
                    if (was < Game.BfPunchHit && fx.T >= Game.BfPunchHit)
                    {
                        n = 1;
                        big = 0.18f;
                    }
                }
                else if (code == Game.BfCodePush)
                {
                    float h = Game.BfPushFx * 0.42f;
                    if (was < h && fx.T >= h)
                    {
                        n = 1;
                        big = 0.8f;
                    }
                }
                else if (code == Game.BfCodeGrab && was < 0.02f && fx.T >= 0.02f)
                {
                    n = 1;
                    big = 0.3f;
                }
                if (n == 0)
                    continue;
                if (Juicy)
                {
                    Sparks(at, BsHot, 6 + (int)(10f * big), 260f + 300f * big, 0.3f, 2.5f);
                    Sparks(at, BsRedC, 8 + (int)(14f * big), 200f + 200f * big, 0.45f, 3f);
                }
                if (mine)
                {
                    Shake(0.06f + 0.3f * big);
                    if (big >= 0.4f)
                        Hold(0.035f + 0.04f * big);
                }
            }
            if (bfSeen.Count > bfLive.Count + 64 || bfSeen.Count > 512)  // (forget the blows that are over)
            {
                var gone = new List<Effect>();
                foreach (var k in bfSeen.Keys)
                    if (!bfLive.Contains(k))
                        gone.Add(k);
                foreach (var k in gone)
                    bfSeen.Remove(k);
            }
            bfLive.Clear();
        }

        /// FxKind.BsBlow: a move's impacts, a punch, the grab or the shove on one enemy, from its age.
        void DrawBsBlowFx(Effect fx)
        {
            int code = BfCode(fx), step = code % 10;
            bool echo = code >= 10 && code < 20;
            float s = echo ? 0.7f : 1f, al = echo ? 0.7f : 1f;
            float r = 14f;
            V2 at = fx.Pos;
            if (game.Enemies.TryGetValue((int)fx.Pos2.X, out var e))
            {
                r = e.Radius;
                at = BsBody(e);
                if (BsLiftOf(e) > 0f)
                    EfUp(EfHand + BsLiftOf(e));  // (the 3D view: up where it is)
            }
            V2 from = game.Players.TryGetValue((int)fx.Pos2.Y, out var p) ? BsHand(p) : at - new V2(200f, 0f);
            V2 dir = (at - from).Normalized();
            if (dir.IsZero)
                dir = new V2(1f, 0f);
            V2 n = dir.Orthogonal();
            float seed = fx.Pos.X * 0.37f + fx.Pos.Y * 0.71f + code;
            if (code == Game.BfCodeGrab)  // the grab: the threads snap taut and chevrons run back to you
            {
                float k = Mathf.Clamp01(fx.T / Game.BfGrabFx);
                Line(from, at, 3.5f * (1f - k) + 1f, BsHot.WithAlpha(0.7f * (1f - k)));
                for (int i = 0; i < 4; i++)
                {
                    float u = MathX.Fmod(k * 2.2f + i / 4f, 1f);
                    V2 c = V2.Lerp(at, from, u * 0.8f);
                    Line(c - dir * 6f + n * 6f, c - dir * 12f, 2f, BsBright.WithAlpha(1f - k));
                    Line(c - dir * 6f - n * 6f, c - dir * 12f, 2f, BsBright.WithAlpha(1f - k));
                }
                Arc(at, r + 18f - 10f * k, 2.5f, BsClot.WithAlpha(1f - k), 24);
                return;
            }
            if (code == Game.BfCodePush)  // the shove: a shock ring and a crown of blood
            {
                float h = Game.BfPushFx * 0.42f, a = fx.T - h;
                if (a < 0f)
                    return;
                float k = Mathf.Clamp01(a / (Game.BfPushFx - h));
                if (a < 0.06f)
                    Circle(at, r + 14f, BsHot.WithAlpha(0.85f * (1f - a / 0.06f)), 20);
                Circle(at, r + 50f * BsEase(k), BsDark.WithAlpha(0.45f * (1f - k)), 28);
                Arc(at, r + 56f * BsEase(k), 5f * (1f - k) + 1f, BsBright.WithAlpha(1f - k), 32);
                for (int i = 0; i < 12; i++)
                {
                    float ang = Mathf.Atan2(dir.Y, dir.X) + (BsHash(seed + i) - 0.5f) * 1.6f;
                    V2 dp = at + V2.FromAngle(ang) * (r + 70f * BsHash(seed + i * 2.1f) * BsEase(k));
                    Circle(dp, 2.6f * (1f - 0.6f * k), BsRedC.WithAlpha(1f - k), 8);
                }
                return;
            }
            if (code == Game.BfCodePunchL || code == Game.BfCodePunchR)
            {
                float a = fx.T - Game.BfPunchHit;
                if (a < 0f || a > 0.25f)
                    return;
                V2 sideDir = n * (code == Game.BfCodePunchL ? -1f : 1f);
                BfImpact(at - sideDir * (r * 0.5f), -sideDir, a / 0.25f, seed, 0.8f, 1f);
                return;
            }
            if (step < 1 || step > Game.BfSteps)
                return;
            float speed = BfSpeed(fx, step);
            var m = Game.BfMoves[step];
            for (int i = 0; i < m.HitAt.Length; i++)
            {
                float a = fx.T - m.HitAt[i] * m.Dur / speed;
                if (a < 0f || a > 0.28f)
                    continue;
                float k = a / 0.28f;
                float size = step == 7 ? 1.3f : step == 5 ? 0.7f : step == 3 || step == 4 ? 1.1f : 1f;
                BfImpact(at - dir * (r * 0.4f), dir, k, seed + i * 3.3f, size * s, al);
                if (step == 2 || step == 6)  // the Cross's shove / the Reel's drag: a ring squeezed on its near side
                    Arc(at, r + 6f + 18f * BsEase(k) * s, 3f * (1f - k) + 0.5f, BsHot.WithAlpha(al * (1f - k)), 16, Mathf.Atan2(dir.Y, dir.X) + (step == 6 ? MathX.Pi : 0f) - 1.1f, 2.2f);
                if (step == 7 && i == 1)  // the Heart Rip: blood torn out back toward you
                    for (int j = 0; j < 7; j++)
                    {
                        float v = Mathf.Clamp01(k * 1.4f - j * 0.08f);
                        if (v <= 0f || v >= 1f)
                            continue;
                        float hop = Mathf.Sin(v * MathX.Pi) * 22f;
                        V2 dp = V2.Lerp(at, from, v) - new V2(0f, Ef3D ? 0f : hop);
                        EfUp(EfHand + hop);
                        Circle(dp, 3f, BsRedC.WithAlpha(al), 8);
                    }
            }
        }

        static float BsEase(float k) => 1f - (1f - k) * (1f - k) * (1f - k);

        /// One impact at `at`, struck along `dir`: a white flash, sparks, and blood thrown out the far side.
        void BfImpact(V2 at, V2 dir, float k, float seed, float size, float al)
        {
            if (k < 0.25f)
                Circle(at, (5f + 14f * k / 0.25f) * size, BsHot.WithAlpha(al * (1f - k / 0.25f)), 14);
            for (int i = 0; i < 7; i++)
            {
                V2 d = V2.FromAngle(i * 0.9f + seed * 13f);
                float l1 = (5f + 16f * BsEase(k)) * size, l2 = l1 + 8f * (1f - k) * size;
                Line(at + d * l1, at + d * l2, 2f * (1f - k) + 0.5f, BsHot.WithAlpha(al * (1f - k)));
            }
            float ang = Mathf.Atan2(dir.Y, dir.X);
            for (int i = 0; i < 8; i++)
            {
                float sp = (BsHash(seed + i) - 0.5f) * 1.3f, dist = (10f + 40f * BsHash(seed + i * 3.1f)) * BsEase(k) * size;
                Circle(at + V2.FromAngle(ang + sp) * dist, (1.5f + 1.8f * BsHash(seed + i * 7f)) * (1f - 0.5f * k), BsRedC.WithAlpha(al * (1f - k)), 8);
            }
        }

        // ---- The held hand: open, a cut across the palm, blood running down the fingers and dripping off them ----------------

        static readonly Rgba BsSkin = Hx(0x7a3a36), BsSkinDark = Hx(0x2a080b), BsCut = Hx(0x1e0306);
        float bsCurl, bsSpread = 1f;  // the hand's pose for DrawBsHand: fingers curled into a fist (0-1), and how wide they spread

        /// The model's right hand with the Blood Brawler (CharacterModels.cs): it works the strings, jerking with each move,
        /// clenched into a fist through a grip, and flung open for the shove.
        void BsHandPose(Player p, ref float rhx, ref float rhy)
        {
            bsCurl = 0f;
            bsSpread = 1f;
            if (p.Downed)
                return;
            if (p.GripT > 0f)
            {
                bsCurl = 0.85f;
                var pn = BfLatest(p, Game.BfCodePunchL, Game.BfCodePunchR);
                if (pn != null && pn.T < 0.13f)
                    rhx += 4f * Mathf.Sin(MathX.Pi * pn.T / 0.13f);
                return;
            }
            var push = BfLatest(p, Game.BfCodePush, Game.BfCodePush);
            if (push != null && push.T < Game.BfPushFx)
            {
                float k = push.T / Game.BfPushFx;
                if (k < 0.42f)
                {
                    rhx -= 6f * (k / 0.42f);
                    bsCurl = 1f;
                }
                else
                {
                    float f = 1f - BfSeg(k, 0.42f, 1f);
                    rhx += 8f * f;
                    bsSpread = 1f + 0.6f * f;
                }
                return;
            }
            var last = BfLatest(p, 1, Game.BfSteps);
            if (last == null)
                return;
            int step = BfCode(last);
            float u = last.T * BfSpeed(last, step) / Game.BsStepTime(step);
            if (u >= 1f)
                return;
            float j = Mathf.Sin(MathX.Pi * u);
            rhx += (step == 6 || step == 7 && u > 0.6f ? -6f : 6f) * j;
            if (step == 3 || step == 4)
                rhy -= 3f * j;
            bsCurl = 0.5f * j;
        }

        /// One finger from (bx, by) at angle `ang`, `len` long; returns its tip.
        V2 BsFinger(float bx, float by, float ang, float len, float w)
        {
            float tx = bx + Mathf.Cos(ang) * len, ty = by + Mathf.Sin(ang) * len;
            MLine(bx, by, tx, ty, w + 0.8f, BsSkinDark);
            MLine(bx, by, tx, ty, w, BsSkin);
            MLine(bx + (tx - bx) * 0.45f, by + (ty - by) * 0.45f, tx, ty, w * 0.85f, BsRedC.WithAlpha(0.85f));  // blood run down to the fingertips
            return new V2(tx, ty);
        }

        /// The held hand in the model's frame (wrist at the origin, +x along the aim).
        void DrawBsHand(float t)
        {
            float curl = bsCurl, spread = bsSpread;
            MCirc(7f, 0f, 11f, BsRedC.WithAlpha(0.12f + 0.06f * Mathf.Sin(t * 4f)), 14);  // a faint red haze round it
            MCirc(3.6f, 0f, 5f, BsSkinDark, 12);  // the palm
            MCirc(3.6f, 0f, 4.3f, BsSkin, 12);
            var bases = new V2[4];
            var tips = new V2[4];
            for (int i = 0; i < 4; i++)  // four fingers, splayed forward; they shorten as the hand closes
            {
                float by = -2.7f + 1.8f * i, ang = (-0.45f + 0.3f * i) * spread;
                float len = (i == 1 || i == 2 ? 8.2f : 6.8f) * (1f - 0.68f * curl);
                bases[i] = new V2(6.4f, by);
                tips[i] = BsFinger(6.4f, by, ang, len, 1.7f);
            }
            BsFinger(2.4f, -3.8f, -1.15f * spread, 5.2f * (1f - 0.5f * curl), 1.9f);  // the thumb
            MLine(1.8f, -2.4f, 5.6f, 2.3f, 1.8f, BsCut);  // the cut across the palm
            MLine(2.2f, -1.8f, 5.2f, 1.7f, 0.8f, BsBright);
            MCirc(4.4f, 0.9f, 2f, BsRedC, 8);  // blood pooling in it
            for (int i = 0; i < 4; i++)
            {
                float u = MathX.Fmod(t * 1.1f + i * 0.31f, 1f);  // a bead running down the finger
                V2 b = V2.Lerp(bases[i], tips[i], u);
                MCirc(b.X, b.Y, 1f, BsBright, 6);
                float d = MathX.Fmod(t * 0.85f + i * 0.27f, 1f);  // a drop falling off its tip
                V2 dir = (tips[i] - bases[i]).Normalized();
                V2 f = tips[i] + dir * (2f + 7f * d);
                MCirc(f.X, f.Y, 1.7f * (1f - 0.5f * d), BsRedC.WithAlpha(1f - d), 6);
            }
        }
    }
}
