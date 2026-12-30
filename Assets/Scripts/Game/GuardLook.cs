using UnityEngine;

namespace Arena
{
    /// The riot Guard's attacks drawn (Core/GuardSwing.cs, Core/GuardBat.cs; Docs/GuardRework.md): where its stick is, and its warning zones on the floor.
    ///   GuSector, GuLane   lay a zone out: a slice of a circle ahead of it, or a lane, their far corners rounded
    ///   GuFill, GuRim      paint it: colours running across it, its lit edge
    ///   DrawGuardFloor     the zones: as you come near, each swing (filling the way it goes), the smash and a Sergeant's crack, the bat's lane; the cracks a smash leaves
    ///   GuDraw             the blows' light and dust in the air (KtTrails, KatanaMoves.cs)
    /// Its body and moves: Views/Models/GuardModel.cs.
    public partial class ArenaApp
    {
        /// Where the Guard's nightstick points: at its side while it walks (a light bob), drawn back over the wind-up and
        /// swept across in the swing, forehand from its left then backhand from its right (GuardSwing.cs).
        float GuardBatonAngle(Enemy e, float t, out float wind, out float swing)
        {
            wind = Game.BatonWindT(e);
            swing = Game.BatonSwingT(e);
            float side = Game.BatonSide(e), far = Game.BatonHalf + 0.35f, back = far + GuardCock;
            if (swing >= 0f)  // a whip across: fast out of the cocked pose, easing into the follow-through
            {
                float ks = GuardSwingEase(swing);
                return e.Facing + side * (back - ks * (back + far));
            }
            if (e.LarderStage != Game.LarderIdle)  // drawn back over the shoulder, trembling once it's cocked
            {
                float kw = 1f - (1f - wind) * (1f - wind), shake = wind > 0.6f ? 0.07f * Mathf.Sin(t * 70f + e.Id) * (wind - 0.6f) / 0.4f : 0f;
                return e.Facing + side * (0.9f + kw * (back - 0.9f)) + shake;
            }
            // walking: at its side with a bob, cocked for its forehand as you come in range
            float k = GuardReady(e);
            float walk = 0.9f + 0.25f * Mathf.Sin(t * 9f + e.Id), ready = 0.9f + 0.25f * k;
            return e.Facing + walk + (ready - walk) * k;
        }

        /// How far a Guard is past its warning range toward swinging: 0 while every player is more than GuardWarn beyond
        /// its reach, rising to 1 as the nearest one reaches the edge of its arc (drawing; nothing extra is replicated).
        float GuardReady(Enemy e)
        {
            if (e.LarderStage != Game.LarderIdle || game.IsSpawning(e))
                return 0f;
            float best = float.MaxValue;
            foreach (var p in game.Players.Values)
                if (!p.Downed)
                    best = Mathf.Min(best, e.Disp.DistanceTo(p.Disp) - p.Def.HitR);
            return Mathf.Clamp01((Game.BatonReach + GuardWarn - best) / GuardWarn);
        }

        const float GuardWarn = 110f;  // how far beyond its reach the Guard's ready tell starts fading in
        /// The swing's easing, shared by the stick and its crescent on the floor: fast out of the cocked pose, slowing into the follow-through.
        static float GuardSwingEase(float swing) => 1f - (1f - swing) * (1f - swing);

        const float GuardCock = 0.55f;  // how far past its arc's edge the stick is drawn back at the top of the wind-up (rad)
        const float GuardTwist = 0.42f;  // how far the shoulders turn into the wind-up and through the swing (rad)

        /// How far a Guard's shoulders turn from where it faces: into the side it's winding from, then whipped round to
        /// the other side by the swing, settling back as it walks on (drawing only).
        static float GuardBodyTwist(Enemy e, float wind, float swing)
        {
            float side = Game.BatonSide(e);
            if (swing >= 0f)
                return side * GuardTwist * (1f - 2f * Mathf.Min(1f, swing * 1.6f));
            if (e.LarderStage != Game.LarderIdle)
                return side * GuardTwist * (1f - (1f - wind) * (1f - wind));
            return 0f;
        }

        // --- A zone -------------------------------------------------------------------------------------------------------------

        static readonly Rgba GuAmber = new Rgba(1f, 0.74f, 0.3f), GuHot = new Rgba(1f, 0.34f, 0.2f), GuCrack = new Rgba(0.03f, 0.03f, 0.05f);
        const int GuCols = 28;
        readonly V2[] guNear = new V2[GuCols + 1], guFar = new V2[GuCols + 1];  // the zone being drawn: its near edge and its far one, from one side (u 0) to the other (1)

        /// How far short of the far edge a zone ends `s` px in from its side, its corner `c` px round.
        static float GuCorner(float s, float c) => s >= c ? 0f : c - Mathf.Sqrt(Mathf.Max(0f, c * c - (c - s) * (c - s)));

        void GuSector(V2 p, float face, float half, float r0, float r1, float corner)
        {
            for (int i = 0; i <= GuCols; i++)
            {
                float u = GuAt(i), s = Mathf.Min(u, 1f - u) * 2f * half * r1;
                V2 d = V2.FromAngle(face + (u * 2f - 1f) * half);
                guNear[i] = p + d * r0;
                guFar[i] = p + d * (r1 - GuCorner(s, corner));
            }
        }

        void GuLane(V2 p, V2 d, float x0, float x1, float half, float corner)
        {
            V2 side = d.Orthogonal();
            for (int i = 0; i <= GuCols; i++)
            {
                float u = GuAt(i), s = Mathf.Min(u, 1f - u) * 2f * half;
                V2 o = p + side * ((u * 2f - 1f) * half);
                guNear[i] = o + d * x0;
                guFar[i] = o + d * (x1 - GuCorner(s, corner));
            }
        }

        /// The columns' places across a zone: closer together at its sides, where the corners are.
        static float GuAt(float i) => 0.5f - 0.5f * Mathf.Cos(MathX.Pi * i / GuCols);
        static float GuCol(float u) => Mathf.Acos(Mathf.Clamp(1f - 2f * u, -1f, 1f)) / MathX.Pi * GuCols;

        V2 GuSpot(float u, float v)
        {
            float x = GuCol(u);
            int i = Mathf.Clamp((int)x, 0, GuCols - 1);
            return V2.Lerp(V2.Lerp(guNear[i], guNear[i + 1], x - i), V2.Lerp(guFar[i], guFar[i + 1], x - i), v);
        }

        /// The part of the zone from `u0` to `u1` across and `v0` to `v1` out, a colour at each corner of it.
        void GuFill(float u0, float u1, float v0, float v1, Rgba near0, Rgba far0, Rgba near1, Rgba far1)
        {
            if (Mathf.Abs(u1 - u0) < 0.002f || v1 - v0 < 0.002f)
                return;
            float x0 = GuCol(u0), x1 = GuCol(u1);
            int n = Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(x1 - x0)));
            V2 a = GuSpot(u0, v0), b = GuSpot(u0, v1);
            Rgba ca = near0, cb = far0;
            for (int i = 1; i <= n; i++)
            {
                float u = GuAt(Mathf.Lerp(x0, x1, i / (float)n)), k = (u - u0) / (u1 - u0);
                V2 c = GuSpot(u, v0), d = GuSpot(u, v1);
                Rgba cc = near0.Mix(near1, k).WithAlpha(Mathf.Lerp(near0.A, near1.A, k)), cd = far0.Mix(far1, k).WithAlpha(Mathf.Lerp(far0.A, far1.A, k));
                VTri(a, ca, b, cb, d, cd);
                VTri(a, ca, d, cd, c, cc);
                a = c; b = d; ca = cc; cb = cd;
            }
        }

        void GuFill(float u0, float u1, float v0, float v1, Rgba near, Rgba far) => GuFill(u0, u1, v0, v1, near, far, near, far);

        /// Its lit edge: the far side from `u0` to `u1`, and the sides at 0 and 1 rising out of nothing toward it.
        void GuRim(float width, Rgba col, float u0 = 0f, float u1 = 1f)
        {
            float x0 = GuCol(u0), x1 = GuCol(u1), step = (x1 - x0) / Mathf.Max(3, Mathf.CeilToInt((x1 - x0) * 1.3f));
            V2 lo = V2.Zero, hi = V2.Zero;
            SetColor(col);
            for (float x = x0; x < x1 + step * 0.5f; x += step)
            {
                V2 at = GuSpot(GuAt(x), 1f), o = (GuSpot(GuAt(Mathf.Min(x1, x + step)), 1f) - GuSpot(GuAt(Mathf.Max(x0, x - step)), 1f)).Normalized().Orthogonal() * (width * 0.5f);
                if (x > x0)
                    Quad(lo, hi, at + o, at - o);
                lo = at - o; hi = at + o;
            }
            for (int s = 0; s < 2; s++)
                if (s == 0 ? u0 <= 0.001f : u1 >= 0.999f)
                {
                    V2 a = GuSpot(s, 0f), b = GuSpot(s, 1f), o = (b - a).Normalized().Orthogonal() * (width * 0.5f);
                    Rgba none = col.WithAlpha(0f);
                    VTri(a - o, none, b - o, col, b + o, col);
                    VTri(a - o, none, b + o, col, a + o, none);
                }
        }

        /// The zone at rest: clear at its foot, tinted toward its far edge and its sides, with a glow just inside the edge.
        void GuBed(Rgba col, float a, float glow = 0.09f)
        {
            Rgba none = col.WithAlpha(0f);
            GuFill(0f, 1f, 0f, 1f, none, col.WithAlpha(0.14f * a));
            GuFill(0f, 1f, 1f - glow, 1f, none, col.WithAlpha(0.3f * a));
            GuFill(0f, 0.07f, 0f, 1f, none, col.WithAlpha(0.26f * a), none, none);
            GuFill(1f, 0.93f, 0f, 1f, none, col.WithAlpha(0.26f * a), none, none);
        }

        /// An arrowhead lying on the floor, its tip at `tip`.
        void GuArrow(V2 tip, V2 d, float size, Rgba col)
        {
            V2 s = d.Orthogonal() * size, back = d * (size * 0.8f), thick = d * (size * 0.55f);
            SetColor(col);
            Quad(tip, tip - thick, tip - thick - back + s, tip - back + s);
            Quad(tip, tip - back - s, tip - thick - back - s, tip - thick);
        }

        // --- Its attacks --------------------------------------------------------------------------------------------------------

        /// Under everyone: every Guard's zone.
        void DrawGuardFloor(float t)
        {
            foreach (var e in EnemiesOf(EnemyType.Guard))
            {
                if (e.Type != EnemyType.Guard || game.IsSpawning(e))
                    continue;
                switch (e.LarderStage)
                {
                    case Game.LarderIdle: GuReady(e, GuardReady(e), t); break;
                    case Game.SmashWinding: GuSmash(e, t); break;
                    case Game.SmashStuck: GuCracks(e); break;
                    case Game.BatWinding: GuBat(e, t); break;
                    case Game.BatThrough: break;
                    default: GuSwing(e); break;
                }
            }
        }

        float GuFoot(Enemy e) => e.Radius + 3f;  // where a zone begins, just outside its body

        /// Walking at you: its reach faint on the floor, coming up by `k` as you close in, arrows running round it the way its first swing goes.
        /// Someone in reach: brighter, one more step and it swings.
        void GuReady(Enemy e, float k, float t)
        {
            if (k <= 0.01f)
                return;
            float a = k * k * (k >= 1f ? 0.85f + 0.15f * Mathf.Sin(t * 14f + e.Id) : 0.6f);
            GuSector(e.Disp, e.Facing, Game.BatonHalf, GuFoot(e), Game.BatonReach, 16f);
            GuBed(GuAmber, 0.55f * a);
            GuRim(1.8f, GuAmber.WithAlpha(0.8f * a), 0f, 0.14f);  // (only its corners are drawn yet)
            GuRim(1.8f, GuAmber.WithAlpha(0.8f * a), 0.86f, 1f);
            for (int i = 0; i < 3; i++)
            {
                float u = Mathf.Repeat(t * 0.7f + i / 3f, 1f), ang = e.Facing + (0.62f - 1.24f * u) * Game.BatonHalf;
                GuArrow(e.Disp + V2.FromAngle(ang) * (Game.BatonReach * 0.86f), V2.FromAngle(ang - MathX.Pi / 2f), 5.5f, GuAmber.WithAlpha(0.8f * a * Mathf.Sin(u * MathX.Pi)));
            }
        }

        /// A swing: its zone fills the way the stick will go, a bright line at the front of the fill; then a white crescent after the stick.
        void GuSwing(Enemy e)
        {
            V2 pos = e.Disp;
            float half = Game.BatonHalf, R = Game.BatonReach, side = Game.BatonSide(e), raw = Game.BatonSwingT(e);
            GuSector(pos, e.Facing, half, GuFoot(e), R, 16f);
            if (raw < 0f)
            {
                float w = Game.BatonWindT(e), hot = Mathf.Clamp01((w - 0.75f) / 0.25f), from = side > 0f ? 1f : 0f, lead = from + (1f - 2f * from) * w;
                Rgba col = GuAmber.Mix(Rgba.White, 0.45f * hot), none = col.WithAlpha(0f);
                GuBed(GuAmber, 1f);
                GuFill(from, lead, 0f, 1f, none, col.WithAlpha(0.16f), col.WithAlpha(0.05f), col.WithAlpha(0.42f));
                GuFill(from, lead, 0.88f, 1f, none, col.WithAlpha(0.3f), none, col.WithAlpha(0.55f));
                GuRim(2f, GuAmber.WithAlpha(0.6f));
                GuRim(3.4f, col.WithAlpha(0.95f), Mathf.Min(from, lead), Mathf.Max(from, lead));
                if (w < 0.98f)
                    Line(GuSpot(lead, 0.1f), GuSpot(lead, 1f), 2.2f, col.Mix(Rgba.White, 0.4f).WithAlpha(0.75f));
                return;
            }
            float swing = GuardSwingEase(raw), at = e.Facing + side * (half - swing * half * 2f), sweep = Mathf.Min(1.1f, swing * half * 2f);
            float u = side > 0f ? 1f - swing : swing, tail = Mathf.Clamp01(u + side * sweep / (2f * half));
            Rgba clear = Rgba.White.WithAlpha(0f);
            GuBed(GuAmber, 0.8f * (1f - raw));
            GuFill(tail, u, 0f, 1f, clear, clear, Rgba.White.WithAlpha(0.06f), Rgba.White.WithAlpha(0.5f));
            for (int k = 0; k < 3; k++)  // thick at the rim, thinner inside
                Arc(pos, R * (0.9f - 0.22f * k), 5f - k * 1.4f, Rgba.White.WithAlpha(0.9f - 0.2f * k), 12, side > 0f ? at : at - sweep, sweep);
        }

        /// The smash: a narrow zone filling out from its feet, red once it no longer turns after you; a Sergeant's crack beyond it.
        void GuSmash(Enemy e, float t)
        {
            float w = Mathf.Max(0f, Game.SmashWindT(e)), beat = Mathf.Sin(t * 40f);
            bool locked = Game.SmashLocked(e);
            Rgba col = locked ? GuHot : GuAmber;
            V2 f = V2.FromAngle(e.Facing);
            if (Game.IsSergeant(e))
            {
                GuLane(e.Disp, f, Game.SmashReach + 3f, Game.CrackReach, Game.CrackHalfWide, 9f);
                GuBed(col, 0.8f, 0.14f);
                GuRim(1.8f, col.WithAlpha(0.65f));
                GuArrows(e.Disp, f, Game.SmashReach + 14f, Game.CrackReach - 6f, 2, t * 2.4f, 6f, col.WithAlpha(0.75f));
            }
            GuSector(e.Disp, e.Facing, Game.SmashHalf, GuFoot(e), Game.SmashReach, 9f);
            GuCharge(col, w, locked, beat);
            GuArrows(e.Disp, f, 30f, Game.SmashReach - 8f, 2, t * (locked ? 3.6f : 1.6f), 6.5f, col.Mix(Rgba.White, 0.35f).WithAlpha(locked ? 0.9f : 0.55f));
        }

        /// The bat: a lane as far as the Rioter flies, with a ring where it comes down.
        void GuBat(Enemy e, float t)
        {
            float w = Game.BatWindT(e), beat = Mathf.Sin(t * 40f);
            bool locked = Game.BatLocked(e);
            Rgba col = locked ? GuHot : GuAmber;
            V2 f = V2.FromAngle(e.Facing);
            float grow = KnUp(w * 4f), end = Mathf.Lerp(Game.BatHold + 20f, Game.BatLane + 10f, grow);
            GuLane(e.Disp, f, GuFoot(e), end, Game.BatHalfWide, Game.BatHalfWide * 0.9f);
            GuCharge(col, w, locked, beat);
            GuArrows(e.Disp, f, Game.BatHold + 26f, end - 26f, 4, t * (locked ? 3.2f : 1.3f), 8f, col.Mix(Rgba.White, 0.3f).WithAlpha((locked ? 0.85f : 0.5f) * grow));
            Arc(e.Disp + f * (end - Game.BatHalfWide), 9f + (locked ? beat : 0f), 2f, col.WithAlpha(0.8f * grow), 20);
        }

        /// What a smash and a bat share: a zone filling outward as it's drawn back, its front lit.
        void GuCharge(Rgba col, float w, bool locked, float beat)
        {
            Rgba pale = col.Mix(Rgba.White, 0.28f);
            GuBed(col, locked ? 1.3f + 0.2f * beat : 1f, 0.12f);
            GuFill(0f, 1f, 0f, w, col.WithAlpha(0.06f), col.WithAlpha(locked ? 0.46f : 0.34f));
            if (w > 0.04f && w < 0.98f)
                Line(GuSpot(0.03f, w), GuSpot(0.97f, w), 2.4f, pale.WithAlpha(0.85f));
            GuRim(locked ? 3f : 2.2f, (locked ? pale : col).WithAlpha(0.9f));
        }

        /// Arrowheads running out along `f`, fading in and out at the ends of their way.
        void GuArrows(V2 p, V2 f, float x0, float x1, int n, float run, float size, Rgba col)
        {
            for (int i = 0; i < n; i++)
            {
                float u = Mathf.Repeat(run / n + i / (float)n, 1f);
                GuArrow(p + f * Mathf.Lerp(x0, x1, u), f, size, col.WithAlpha(col.A * Mathf.Min(1f, 3.2f * Mathf.Min(u, 1f - u))));
            }
        }

        // --- What the blows leave ------------------------------------------------------------------------------------------------

        const float GuStickAt = 52f;  // px ahead of it: where the stick comes down

        /// The floor cracked where the stick came down, glowing at first; a Sergeant's runs on.
        void GuCracks(Enemy e)
        {
            float a = Game.SmashAge(e), cool = 1f - Mathf.Clamp01((a - 0.45f) / (Game.StuckTime - 0.45f)), ember = Mathf.Clamp01(1f - a / 0.35f);
            V2 f = V2.FromAngle(e.Facing), at = e.Disp + f * GuStickAt;
            int seed = e.Id * 97;
            GuSector(e.Disp, e.Facing, Game.SmashHalf, GuFoot(e), Game.SmashReach, 9f);
            Rgba flash = Rgba.White.WithAlpha(0.6f * Mathf.Clamp01(1f - a / 0.14f));
            GuFill(0f, 1f, 0f, 1f, flash.WithAlpha(0f), flash);
            for (int i = 0; i < 9; i++)
                GuCrackLine(at, e.Facing + i * MathX.Tau / 9f + 0.4f * EfNoise(seed + i), 22f * (0.7f + 0.3f * EfNoise(seed + i * 5)) * KnUp(a / 0.1f), 3, 3f, 0.3f, seed + i * 9, cool, ember);
            for (int i = -1; i <= 1; i++)
                GuCrackLine(at, e.Facing + i * 0.26f, (Game.SmashReach - GuStickAt) * (1f - 0.2f * Mathf.Abs(i)) * KnUp(a / 0.12f), 5, 4.2f, 0.14f, seed + 90 + i * 11, cool, ember);
            if (!Game.IsSergeant(e))
                return;
            float run = Mathf.Clamp01((a - 0.06f) / (Game.CrackDelay - 0.06f)), late = Mathf.Clamp01(1f - (a - Game.CrackDelay) / 0.35f);
            V2 from = e.Disp + f * (Game.SmashReach - 12f), was = from;  // one split across the floor, side to side, a short branch off each turn
            const int Turns = 8;
            for (int k = 1; k <= Turns && k <= run * Turns; k++)
            {
                float n = Mathf.Repeat(Mathf.Sin((seed + k) * 12.9898f) * 43758.5f, 1f), m = Mathf.Repeat(n * 7.13f, 1f);  // (uneven steps and turns)
                V2 to = from + f * ((Game.CrackReach - Game.SmashReach + 8f) * (k - (k < Turns ? 0.55f * m : 0f)) / Turns) + f.Orthogonal() * ((k % 3 == 0 ? -1f : 1f) * (k % 2 == 0 ? 1f : -1f) * (0.5f + 7f * n));
                float w = 5.5f * (1f - 0.7f * k / Turns);
                Line(was, to, w, GuCrack.WithAlpha(0.9f * cool));
                if (late > 0f)
                    Line(was, to, w * 0.45f, GuAmber.WithAlpha(0.9f * late * cool));
                GuCrackLine(to, e.Facing + (k % 2 == 0 ? 0.8f : -0.8f), 13f - k, 2, w * 0.7f, 0.3f, seed + 150 + k * 7, cool, late);
                was = to;
            }
        }

        /// One crack from `at` along `ang`, `len` long: dark, thinner toward its end, lit from inside by `ember`.
        void GuCrackLine(V2 at, float ang, float len, int bits, float width, float stray, int seed, float a, float ember)
        {
            if (len < 1f || a <= 0f)
                return;
            V2 p = at;
            for (int k = 1; k <= bits; k++)
            {
                V2 q = at + V2.FromAngle(ang + stray * EfNoise(seed + k * 3)) * (len * k / bits);
                float w = width * (1f - 0.75f * k / bits);
                Line(p, q, w, GuCrack.WithAlpha(0.88f * a));
                if (ember > 0f)
                    Line(p, q, w * 0.45f, GuAmber.WithAlpha(0.9f * ember * a));
                p = q;
            }
        }

        /// KtTrails: the light of its blows and the dust a smash throws up; `glow`: the additive pass.
        void GuDraw(bool glow)
        {
            foreach (var e in EnemiesOf(EnemyType.Guard))
            {
                if (e.Type != EnemyType.Guard || game.IsSpawning(e))
                    continue;
                V2 f = V2.FromAngle(e.Facing);
                int seed = e.Id * 131;
                float smash = Game.SmashAge(e), bat = Game.BatSwingT(e);
                if (smash >= 0f && smash < 0.6f)
                {
                    GuDust(e.Disp + f * GuStickAt, 28f, smash, seed, glow);
                    if (Game.IsSergeant(e) && smash > Game.CrackDelay)
                        GuDust(e.Disp + f * (Game.CrackReach - 22f), 20f, smash - Game.CrackDelay, seed + 40, glow);
                }
                if (bat >= 0f)
                {
                    V2 c = e.Disp + f * (Game.BatHold + 2f);
                    oaCol = OaGold;
                    EfBegin(c, 24f);
                    OaHit(new Vector3(c.X, c.Y, 24f), e.Facing, 1f, bat * Game.BatFlash, seed, glow);
                    EfEnd();
                }
            }
        }

        /// A ring of dust off the floor, with a flash at its middle.
        void GuDust(V2 at, float r, float a, int seed, bool glow)
        {
            float u = Mathf.Clamp01(a / 0.42f), grow = KnUp(u), fade = 1f - u;
            if (u >= 1f)
                return;
            EfBegin(at, 6f);
            if (glow)
                EfPuff(at, 6f, r * (0.4f + 0.4f * grow), GuAmber.WithAlpha(0.6f * fade * fade));
            else
            {
                EfWave(at, r * (0.3f + grow), 15f * fade + 2f, OaPale.WithAlpha(0.65f * fade));
                for (int i = 0; i < 8; i++)
                    EfPuff(at + V2.FromAngle(i * MathX.Tau / 8f + 0.4f * EfNoise(seed + i)) * (r * (0.4f + 0.9f * grow)), 4f + 7f * grow, 4f + 5f * grow, PmDust.WithAlpha(0.4f * fade));
            }
            EfEnd();
        }
    }
}
