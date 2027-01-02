using UnityEngine;

namespace Arena
{
    /// The one look of an attack's warning on the floor, first the riot Guard's (GuardLook.cs): rounded corners, colour rising toward a lit edge, a bright line at the
    /// front of the fill, arrows running the way it goes. Amber at first, red once its aim is set or it's about to land (`ZnHue`, `ZnLate`). Everything that will hurt you
    /// uses it: enemies, bosses, traps; a zone that isn't a blow (a slick, a pool that heals) keeps its own colour in the same look (`tint`).
    ///   ZnWarnLane     a lane, corners rounded: a charge, a lunge, a wall of shots
    ///   ZnWarnSector   a slice of a circle ahead of someone: a swing, a cone
    ///   ZnWarnDisc     a circle: something landing there (arrows closing in), or bursting out from there (arrows out)
    ///   ZnWarnBand     what lies between two circles: a ring on its way
    ///   ZnWarnLine     a thin lane: one shot, a laser
    ///   ZnWarnPoly     a shape with straight sides: a spike plate, a wax cell
    /// `w`: how far the wind-up has got (0-1), the zone's fill. Their parts, for a warning with a shape of its own: ZnSector, ZnLane lay one out; ZnFill, ZnRim,
    /// ZnBed, ZnCharge, ZnHoop, ZnArrows paint it. See them all: Tools/Preview/fxaudit.py zones.txt.
    public partial class ArenaApp
    {
        /// Red over a wind-up's last part, for a warning whose aim isn't set at a moment of its own.
        const float ZnSet = 0.7f;
        static bool ZnLate(float w) => w >= ZnSet;
        static Rgba ZnHue(bool locked, Rgba? tint = null) => tint ?? (locked ? ZnHot : ZnAmber);

        // --- Whole warnings -------------------------------------------------------------------------------------------------------

        /// From `from`, `len` px along `dir`, `half` wide to each side. `a`: how strong (a faint one fades in).
        void ZnWarnLane(V2 from, V2 dir, float len, float half, float w, bool locked, float t, float a = 1f, Rgba? tint = null)
        {
            if (len < 2f || a <= 0.01f)
                return;
            Rgba col = ZnHue(locked, tint);
            ZnLane(from, dir, 0f, len, half, Mathf.Min(half * 0.9f, 18f));
            ZnCharge(col, w, locked, Mathf.Sin(t * 40f), a, Mathf.Min(0.12f, 26f / len));
            float size = Mathf.Clamp(half * 0.45f, 3.5f, 13f), pad = Mathf.Min(len * 0.2f, size * 2.5f);
            ZnArrows(from, dir, pad, len - pad * 0.7f, Mathf.Clamp((int)(len / (size * 6f)), 1, 9), t * (locked ? 3.2f : 1.3f), size, col.Mix(Rgba.White, 0.3f).WithAlpha((locked ? 0.85f : 0.5f) * a));
        }

        /// `half` radians to each side of `face`, from `r0` to `r1` px out.
        void ZnWarnSector(V2 p, float face, float half, float r0, float r1, float w, bool locked, float t, float a = 1f, Rgba? tint = null)
        {
            if (r1 - r0 < 2f || a <= 0.01f)
                return;
            Rgba col = ZnHue(locked, tint);
            ZnSector(p, face, half, r0, r1, Mathf.Min(16f, half * r1 * 0.45f));
            ZnCharge(col, w, locked, Mathf.Sin(t * 40f), a);
            int n = Mathf.Clamp((int)(half * 2f * r1 / 70f), 1, 5);
            float size = Mathf.Clamp(half * r1 * 0.2f, 4f, 10f);
            for (int i = 0; i < n; i++)
                ZnArrows(p, V2.FromAngle(face + half * 2f * ((i + 0.5f) / n - 0.5f)), Mathf.Lerp(r0, r1, 0.25f), r1 - size, Mathf.Clamp((int)((r1 - r0) / 60f), 1, 4), t * (locked ? 3.2f : 1.4f) + i * 0.37f, size,
                    col.Mix(Rgba.White, 0.3f).WithAlpha((locked ? 0.85f : 0.5f) * a));
        }

        /// A circle filling from its middle. `way`: its arrows run in to the middle (-1: something comes down there), out from it (1: a burst), or there are none (0).
        void ZnWarnDisc(V2 c, float r, float w, bool locked, float t, float a = 1f, int way = -1, Rgba? tint = null)
        {
            if (r < 1f || a <= 0.01f || cullW > 0f && ZnOff(c, r))
                return;
            bool up = pvMode == PvAir && !efFace;  // (in an effect, which the 3D view holds over the floor: the warning lies on it, whole, so its rings are a square each)
            if (up)
                PvFloor();
            ZnDisc(c, r, w, locked, t, a, way, tint);
            if (up)
                EfUp();
        }

        void ZnDisc(V2 c, float r, float w, bool locked, float t, float a, int way, Rgba? tint)
        {
            Rgba col = ZnHue(locked, tint), none = col.WithAlpha(0f), pale = col.Mix(Rgba.White, 0.28f);
            float beat = Mathf.Sin(t * 40f), k = (locked ? 1.3f + 0.2f * beat : 1f) * a, glow = Mathf.Clamp(r * 0.14f, 3f, 16f);
            w = Mathf.Clamp01(w);
            ZnHoop(c, 0f, r, col.WithAlpha(0.05f * k), col.WithAlpha(0.14f * k));
            ZnHoop(c, r - glow, r, none, col.WithAlpha(0.3f * k));
            if (w > 0.02f)
                ZnHoop(c, 0f, r * w, col.WithAlpha(0.06f * a), col.WithAlpha((locked ? 0.46f : 0.34f) * a));
            if (w > 0.04f && w < 0.98f)
                ZnHoop(c, r * w - 1.2f, r * w + 1.2f, pale.WithAlpha(0.85f * a), pale.WithAlpha(0.85f * a));
            float rim = Mathf.Min(locked ? 3f : 2.2f, r * 0.2f);
            Rgba edge = (locked ? pale : col).WithAlpha(0.9f * a);
            ZnHoop(c, r - rim * 0.5f, r + rim * 0.5f, edge, edge);
            if (way == 0 || r < 16f)
                return;
            int n = r < 60f ? 4 : r < 130f ? 6 : 8;
            float size = Mathf.Clamp(r * 0.12f, 3.5f, 10f), run = t * (locked ? 2.6f : 1.1f);
            Rgba ink = col.Mix(Rgba.White, 0.3f).WithAlpha((locked ? 0.85f : 0.5f) * a);
            for (int i = 0; i < n; i++)
            {
                V2 d = V2.FromAngle(MathX.Tau * (i + 0.5f) / n);
                if (way < 0)
                    ZnArrows(c + d * r, d * -1f, glow * 0.6f, r * 0.7f, 1, run, size, ink);
                else
                    ZnArrows(c, d, r * 0.3f, r - glow * 0.4f, 1, run, size, ink);
            }
        }

        /// Where something thrown comes down, `age` seconds after the wind-up began, `all` until it lands.
        void ZnLob(V2 land, float r, float age, float all, float t, float a = 1f)
        {
            float w = Mathf.Clamp01(age / Mathf.Max(0.01f, all));
            ZnWarnDisc(land, r, w, ZnLate(w), t, a);
        }

        /// Between `r0` and `r1` round `c`, over `sweep` from `start`; `w` fills it outward (`inward`: the other way).
        void ZnWarnBand(V2 c, float r0, float r1, float w, bool locked, float t, float a = 1f, float start = 0f, float sweep = MathX.Tau, bool inward = false, Rgba? tint = null)
        {
            r0 = Mathf.Max(0f, r0);
            if (r1 - r0 < 0.5f || a <= 0.01f || cullW > 0f && ZnOff(c, r1))
                return;
            Rgba col = ZnHue(locked, tint), pale = col.Mix(Rgba.White, 0.28f), edge = (locked ? pale : col).WithAlpha(0.9f * a), foot = edge.WithAlpha(0.45f * a);
            float lead = inward ? r0 : r1, back = inward ? r1 : r0, at = Mathf.Lerp(back, lead, Mathf.Clamp01(w)), rim = Mathf.Min(locked ? 3f : 2.2f, (r1 - r0) * 0.4f), k = locked ? 1.3f : 1f;
            Rgba low = col.WithAlpha(0.05f * k * a), high = col.WithAlpha(0.24f * k * a);
            ZnHoop(c, r0, r1, inward ? high : low, inward ? low : high, start, sweep);
            if (Mathf.Abs(at - back) > 0.5f)
            {
                Rgba f0 = col.WithAlpha(0.06f * a), f1 = col.WithAlpha((locked ? 0.46f : 0.34f) * a);
                ZnHoop(c, Mathf.Min(back, at), Mathf.Max(back, at), inward ? f1 : f0, inward ? f0 : f1, start, sweep);
            }
            ZnHoop(c, lead - rim * 0.5f, lead + rim * 0.5f, edge, edge, start, sweep);
            ZnHoop(c, back - rim * 0.3f, back + rim * 0.3f, foot, foot, start, sweep);
        }

        /// From `a` to `b`, `half` px to each side: a shot's way or a laser's. Lit along both sides, filled from `a` by `w`, its front a bright bar.
        void ZnWarnLine(V2 a, V2 b, float half, float w, bool locked, float t, float str = 1f, Rgba? tint = null)
        {
            V2 way = b - a;
            float len = way.Length;
            if (len < 2f || str <= 0.01f)
                return;
            V2 d = way / len, s = d.Orthogonal() * half;
            Rgba col = ZnHue(locked, tint), pale = col.Mix(Rgba.White, 0.28f), edge = (locked ? pale : col).WithAlpha((locked ? 0.9f : 0.7f) * str), foot = edge.WithAlpha(edge.A * 0.35f);
            w = Mathf.Clamp01(w);
            V2 m = a + way * w, lift = d.Orthogonal() * Mathf.Min(1.6f, half * 0.35f);
            ZnQuad(a - s, a + s, b + s, b - s, col.WithAlpha(0.05f * str), col.WithAlpha(0.18f * str));
            if (w > 0.01f)
                ZnQuad(a - s, a + s, m + s, m - s, col.WithAlpha(0.08f * str), col.WithAlpha((locked ? 0.6f : 0.45f) * str));
            ZnQuad(a - s, a - s + lift, b - s + lift, b - s, foot, edge);
            ZnQuad(a + s - lift, a + s, b + s, b + s - lift, foot, edge);
            if (w > 0.03f)
                Line(m - s * 1.25f, m + s * 1.25f, 2f, pale.WithAlpha(0.9f * str));
            if (half >= 6f)
                ZnArrows(a, d, len * 0.06f, len * 0.94f, Mathf.Clamp((int)(len / 90f), 1, 9), t * (locked ? 3.2f : 1.3f), Mathf.Min(half * 0.6f, 9f), col.Mix(Rgba.White, 0.3f).WithAlpha((locked ? 0.85f : 0.5f) * str));
        }

        /// A flat shape with straight sides (its corners in order, no dents), filling from its middle.
        void ZnWarnPoly(V2[] q, float w, bool locked, float t, float a = 1f, Rgba? tint = null)
        {
            V2 mid = V2.Zero;
            foreach (var p in q)
                mid += p / q.Length;
            Rgba col = ZnHue(locked, tint), none = col.WithAlpha(0f), pale = col.Mix(Rgba.White, 0.28f), edge = (locked ? pale : col).WithAlpha(0.9f * a);
            float k = (locked ? 1.3f + 0.2f * Mathf.Sin(t * 40f) : 1f) * a;
            w = Mathf.Clamp01(w);
            for (int i = 0; i < q.Length; i++)
            {
                V2 p = q[i], r = q[(i + 1) % q.Length];
                if (p.DistanceSq(r) < 0.25f)
                    continue;
                V2 ip = V2.Lerp(p, mid, 0.14f), ir = V2.Lerp(r, mid, 0.14f);
                VTri(mid, col.WithAlpha(0.05f * k), p, col.WithAlpha(0.14f * k), r, col.WithAlpha(0.14f * k));
                ZnQuad(ip, ir, r, p, none, col.WithAlpha(0.3f * k));
                if (w > 0.02f)
                {
                    V2 fp = V2.Lerp(mid, p, w), fr = V2.Lerp(mid, r, w);
                    Rgba full = col.WithAlpha((locked ? 0.46f : 0.34f) * a);
                    VTri(mid, col.WithAlpha(0.06f * a), fp, full, fr, full);
                    if (w < 0.98f)
                        Line(fp, fr, 2.4f, pale.WithAlpha(0.85f * a));
                }
                Line(p, r, locked ? 3f : 2.2f, edge);
            }
        }

        /// How far a wind-up has got (0-1), `left` seconds of it to go: timed from when it first showed, so it runs smoothly for a guest too, whose `left` comes in steps.
        /// One wind-up an enemy at a time; the clock starts anew once it hasn't been asked for a moment.
        float ZnClock(Enemy e, float left, float t)
        {
            if (!znClocks.TryGetValue(e.Id, out ZnTime c) || t - c.Seen > 0.12f || t < c.Seen || left > c.Left + 0.1f)
            {
                if (znClocks.Count > 128)
                    znClocks.Clear();  // (the dead leave theirs behind)
                c = new ZnTime { From = t, All = Mathf.Max(0.05f, left) };
            }
            c.Seen = t; c.Left = left;
            znClocks[e.Id] = c;
            return Mathf.Clamp01((t - c.From) / c.All);
        }

        struct ZnTime { public float From, All, Seen, Left; }
        readonly System.Collections.Generic.Dictionary<int, ZnTime> znClocks = new System.Collections.Generic.Dictionary<int, ZnTime>();

        /// A circle that's wholly off the screen.
        bool ZnOff(V2 c, float r)
        {
            Vector3 p = Px(c), q = Px(c + new V2(r, 0f)), u = Px(c + new V2(0f, r));
            float m = 1.6f * Mathf.Max(Mathf.Abs(q.x - p.x) + Mathf.Abs(q.y - p.y), Mathf.Abs(u.x - p.x) + Mathf.Abs(u.y - p.y)) + 8f;
            return p.x < -m || p.y < -m || p.x > cullW + m || p.y > cullH + m;
        }

        /// A hoop from `r0` to `r1` px round `c`, one colour at each edge; flat on the floor (Arc stands thin ones up).
        void ZnHoop(V2 c, float r0, float r1, Rgba c0, Rgba c1, float start = 0f, float sweep = MathX.Tau)
        {
            if (Mathf.Abs(sweep) >= MathX.Tau - 0.001f && PvBand(c, r0, r1, c0, c1))
                return;  // (a whole ring: one square, Views/Projection/CardDiscs.cs)
            int n = SegsFor(c, r1, sweep, Mathf.Max(3, Mathf.CeilToInt(64f * Mathf.Abs(sweep) / MathX.Tau)));
            V2 was = V2.FromAngle(start);
            for (int i = 1; i <= n; i++)
            {
                V2 d = V2.FromAngle(start + sweep * i / n);
                VTri(c + was * r0, c0, c + was * r1, c1, c + d * r1, c1);
                if (r0 > 0f)
                    VTri(c + was * r0, c0, c + d * r1, c1, c + d * r0, c0);
                was = d;
            }
        }

        /// Four corners, the first two one colour and the last two the other.
        void ZnQuad(V2 a, V2 b, V2 c, V2 d, Rgba near, Rgba far)
        {
            VTri(a, near, b, near, c, far);
            VTri(a, near, c, far, d, far);
        }

        // --- The enemies' ---------------------------------------------------------------------------------------------------------

        /// Under everyone: the warnings of the enemies whose faction has no floor pass of its own (drawn with its body, a zone would be cut up by the body's depth).
        void DrawFoeZones(float t)
        {
            foreach (var e in game.Enemies.Values)
                if (!game.IsSpawning(e) && !Game.IsHidden(e) && !Game.DevourUnder(e) && !Game.GutwormUnder(e) && !game.FogHidesEnemy(e) && BossShowOf(e) == null
                    && !(game.DrillTargetOf(e, out int owner) && owner != game.MyId))  // (as DrawArenaContents draws them)
                    DrawFoeZone(e, e.Disp, e.Radius, t);
        }

        void DrawFoeZone(Enemy e, V2 pos, float r, float t)
        {
            if (DrawLungeLane(e, pos, r, t))  // LungeLaneLook.cs
                return;
            if (Game.IsSecurity(e.Type) && e.Type != EnemyType.Second)
            {
                DrawSecurityZone(e, pos, r, t);  // SecurityLook.cs
                return;
            }
            V2 d = V2.FromAngle(e.Facing);
            float w;
            switch (e.Type)
            {
                case EnemyType.Acolyte: DrawSwordsmanZone(e, pos, t); break;  // SwordsmanLook.cs
                case EnemyType.SecurityCamera: DrawCameraCone(e, pos, t); break;  // SecurityCameraLook.cs
                case EnemyType.Warden: DrawWardenZones(e, pos, r, t); break;  // WardenLook.cs
                case EnemyType.HookThrower:  // out to the hook's reach
                    if (e.Phase == 1)
                    {
                        w = ZnClock(e, e.PhaseT, t);
                        ZnWarnLine(pos + d * r, pos + d * Game.HookReach, 6f, w, ZnLate(w), t);
                    }
                    break;
                case EnemyType.FloorMine:  // armed: step in here and it beeps (its blast: DrawFxTarget)
                    if (e.Phase == 1)
                        ZnWarnDisc(pos, Game.FloorMineTrigger, 0f, false, t, 0.5f, 0);
                    break;
                case EnemyType.Rioter:  // a bottle about to fly, and where it breaks
                    if (e.Phase == 1 && Game.BottleRioter(e))
                    {
                        V2 land = pos + d * (Game.BottleSpeed * Game.BottleLife);
                        w = ZnClock(e, Game.BottleWind, t);
                        ZnWarnLine(pos + d * r, land - d * 13f, 4f, w, ZnLate(w), t);
                        ZnWarnDisc(land, 13f, w, ZnLate(w), t);
                    }
                    break;
                case EnemyType.RiotCaptain:
                    if (e.Phase == Game.CapWinding)
                    {
                        w = ZnClock(e, e.PhaseT, t);
                        ZnWarnLane(pos + d * r, d, Game.CaptainDash * Game.CaptainDashTime, r, w, ZnLate(w), t);
                    }
                    break;
                case EnemyType.Gatekeeper:
                    if (e.Phase == 1)
                    {
                        w = ZnClock(e, e.PhaseT, t);
                        ZnWarnLane(pos + d * r, d, Game.GateDash * Game.GateDashTime, r * 0.9f, w, ZnLate(w), t);
                    }
                    break;
                case EnemyType.Lamplighter:  // the next volley: three lines at you, or the cross
                    if (e.Winding)
                    {
                        w = ZnClock(e, Game.LampWind, t);
                        int lanes = e.Phase == 1 ? 4 : Game.LampLines;
                        for (int i = 0; i < lanes; i++)
                        {
                            V2 f = V2.FromAngle(e.Facing + (e.Phase == 1 ? i * MathX.Pi / 2f : (i - (Game.LampLines - 1) / 2f) * Game.LampSpread));
                            ZnWarnLine(pos + f * (r + 6f), pos + f * 420f, 3.5f, w, ZnLate(w), t, 0.8f);
                        }
                    }
                    break;
                case EnemyType.Second:  // its fan of daggers
                    if (e.Winding)
                    {
                        w = ZnClock(e, Game.WindUpOf(e.Type), t);
                        for (int i = 0; i < Game.SecondFan; i++)
                        {
                            V2 f = V2.FromAngle(e.Facing + (i - (Game.SecondFan - 1) / 2f) * Game.SecondSpread);
                            ZnWarnLine(pos + f * (r + 6f), pos + f * 230f, 3f, w, ZnLate(w), t, 0.7f);
                        }
                    }
                    break;
                case EnemyType.WhiteDwarf:  // its pulse, bursting out from it
                    if (e.Phase == 1)
                    {
                        w = Mathf.Clamp01(e.SeenT / Game.WhiteFlash);
                        ZnWarnDisc(pos, Game.WhitePushRange, w, ZnLate(w), t, 1f, 1);
                    }
                    break;
                case EnemyType.Nova:
                    if (e.Phase == 1)
                    {
                        w = Mathf.Clamp01(e.SeenT / Game.NovaFuse);
                        ZnWarnDisc(pos, Game.NovaBlastR, w, ZnLate(w), t, 1f, 1);
                    }
                    break;
                case EnemyType.HiveBomber:  // the way it dives (where it lands: DrawFxTarget)
                    if (e.Phase == 2)
                        ZnWarnLine(pos + d * (r + 4f), pos + d * 130f, 5f, 1f, true, t, 0.6f);
                    break;
            }
        }

        // --- Its parts -------------------------------------------------------------------------------------------------------------

        static readonly Rgba ZnAmber = new Rgba(1f, 0.74f, 0.3f), ZnHot = new Rgba(1f, 0.34f, 0.2f);
        const int ZnMost = 28;
        int znCols = ZnMost;  // how many columns it's drawn in
        readonly V2[] znNear = new V2[ZnMost + 1], znFar = new V2[ZnMost + 1];  // the zone being drawn: its near edge and its far one, from one side (u 0) to the other (1)

        /// How far short of the far edge a zone ends `s` px in from its side, its corner `c` px round.
        static float ZnCorner(float s, float c) => s >= c ? 0f : c - Mathf.Sqrt(Mathf.Max(0f, c * c - (c - s) * (c - s)));

        void ZnSector(V2 p, float face, float half, float r0, float r1, float corner)
        {
            znCols = ZnMost;
            for (int i = 0; i <= znCols; i++)
            {
                float u = ZnAt(i), s = Mathf.Min(u, 1f - u) * 2f * half * r1;
                V2 d = V2.FromAngle(face + (u * 2f - 1f) * half);
                znNear[i] = p + d * r0;
                znFar[i] = p + d * (r1 - ZnCorner(s, corner));
            }
        }

        void ZnLane(V2 p, V2 d, float x0, float x1, float half, float corner)
        {
            V2 side = d.Orthogonal();
            znCols = half < 9f ? 8 : 14;
            for (int i = 0; i <= znCols; i++)
            {
                float u = ZnAt(i), s = Mathf.Min(u, 1f - u) * 2f * half;
                V2 o = p + side * ((u * 2f - 1f) * half);
                znNear[i] = o + d * x0;
                znFar[i] = o + d * (x1 - ZnCorner(s, corner));
            }
        }

        /// The columns' places across a zone: closer together at its sides, where the corners are.
        float ZnAt(float i) => 0.5f - 0.5f * Mathf.Cos(MathX.Pi * i / znCols);
        float ZnCol(float u) => Mathf.Acos(Mathf.Clamp(1f - 2f * u, -1f, 1f)) / MathX.Pi * znCols;

        V2 ZnSpot(float u, float v)
        {
            float x = ZnCol(u);
            int i = Mathf.Clamp((int)x, 0, znCols - 1);
            return V2.Lerp(V2.Lerp(znNear[i], znNear[i + 1], x - i), V2.Lerp(znFar[i], znFar[i + 1], x - i), v);
        }

        /// The part of the zone from `u0` to `u1` across and `v0` to `v1` out, a colour at each corner of it.
        void ZnFill(float u0, float u1, float v0, float v1, Rgba near0, Rgba far0, Rgba near1, Rgba far1)
        {
            if (Mathf.Abs(u1 - u0) < 0.002f || v1 - v0 < 0.002f)
                return;
            float x0 = ZnCol(u0), x1 = ZnCol(u1);
            int n = Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(x1 - x0)));
            V2 a = ZnSpot(u0, v0), b = ZnSpot(u0, v1);
            Rgba ca = near0, cb = far0;
            for (int i = 1; i <= n; i++)
            {
                float u = ZnAt(Mathf.Lerp(x0, x1, i / (float)n)), k = (u - u0) / (u1 - u0);
                V2 c = ZnSpot(u, v0), d = ZnSpot(u, v1);
                Rgba cc = near0.Mix(near1, k).WithAlpha(Mathf.Lerp(near0.A, near1.A, k)), cd = far0.Mix(far1, k).WithAlpha(Mathf.Lerp(far0.A, far1.A, k));
                VTri(a, ca, b, cb, d, cd);
                VTri(a, ca, d, cd, c, cc);
                a = c; b = d; ca = cc; cb = cd;
            }
        }

        void ZnFill(float u0, float u1, float v0, float v1, Rgba near, Rgba far) => ZnFill(u0, u1, v0, v1, near, far, near, far);

        /// Its lit edge: the far side from `u0` to `u1`, and the sides at 0 and 1 rising out of nothing toward it.
        void ZnRim(float width, Rgba col, float u0 = 0f, float u1 = 1f)
        {
            float x0 = ZnCol(u0), x1 = ZnCol(u1), step = (x1 - x0) / Mathf.Max(3, Mathf.CeilToInt((x1 - x0) * 1.3f));
            V2 lo = V2.Zero, hi = V2.Zero;
            SetColor(col);
            for (float x = x0; x < x1 + step * 0.5f; x += step)
            {
                V2 at = ZnSpot(ZnAt(x), 1f), o = (ZnSpot(ZnAt(Mathf.Min(x1, x + step)), 1f) - ZnSpot(ZnAt(Mathf.Max(x0, x - step)), 1f)).Normalized().Orthogonal() * (width * 0.5f);
                if (x > x0)
                    Quad(lo, hi, at + o, at - o);
                lo = at - o; hi = at + o;
            }
            for (int s = 0; s < 2; s++)
                if (s == 0 ? u0 <= 0.001f : u1 >= 0.999f)
                {
                    V2 a = ZnSpot(s, 0f), b = ZnSpot(s, 1f), o = (b - a).Normalized().Orthogonal() * (width * 0.5f);
                    Rgba none = col.WithAlpha(0f);
                    VTri(a - o, none, b - o, col, b + o, col);
                    VTri(a - o, none, b + o, col, a + o, none);
                }
        }

        /// The zone at rest: clear at its foot, tinted toward its far edge and its sides, with a glow just inside the edge.
        void ZnBed(Rgba col, float a, float glow = 0.09f)
        {
            Rgba none = col.WithAlpha(0f);
            ZnFill(0f, 1f, 0f, 1f, none, col.WithAlpha(0.14f * a));
            ZnFill(0f, 1f, 1f - glow, 1f, none, col.WithAlpha(0.3f * a));
            ZnFill(0f, 0.07f, 0f, 1f, none, col.WithAlpha(0.26f * a), none, none);
            ZnFill(1f, 0.93f, 0f, 1f, none, col.WithAlpha(0.26f * a), none, none);
        }

        /// An arrowhead lying on the floor, its tip at `tip`.
        void ZnArrow(V2 tip, V2 d, float size, Rgba col)
        {
            V2 s = d.Orthogonal() * size, back = d * (size * 0.8f), thick = d * (size * 0.55f);
            SetColor(col);
            Quad(tip, tip - thick, tip - thick - back + s, tip - back + s);
            Quad(tip, tip - back - s, tip - thick - back - s, tip - thick);
        }

        /// The zone laid out, filling outward by `w`, its front lit; `locked`: nothing turns it any more.
        void ZnCharge(Rgba col, float w, bool locked, float beat, float a = 1f, float glow = 0.12f)
        {
            Rgba pale = col.Mix(Rgba.White, 0.28f);
            w = Mathf.Clamp01(w);
            ZnBed(col, (locked ? 1.3f + 0.2f * beat : 1f) * a, glow);
            ZnFill(0f, 1f, 0f, w, col.WithAlpha(0.06f * a), col.WithAlpha((locked ? 0.46f : 0.34f) * a));
            if (w > 0.04f && w < 0.98f)
            {
                int step = znCols == ZnMost ? 2 : znCols;  // (a sector's front is an arc, a lane's one straight bar)
                V2 was = ZnSpot(0.03f, w);
                for (int i = step; i <= znCols; i += step)
                {
                    V2 at = ZnSpot(Mathf.Clamp(ZnAt(i), 0.03f, 0.97f), w);
                    Line(was, at, 2.4f, pale.WithAlpha(0.85f * a));
                    was = at;
                }
            }
            ZnRim(locked ? 3f : 2.2f, (locked ? pale : col).WithAlpha(0.9f * a));
        }

        /// Arrowheads running out along `f`, fading in and out at the ends of their way.
        void ZnArrows(V2 p, V2 f, float x0, float x1, int n, float run, float size, Rgba col)
        {
            for (int i = 0; i < n; i++)
            {
                float u = Mathf.Repeat(run / n + i / (float)n, 1f);
                ZnArrow(p + f * Mathf.Lerp(x0, x1, u), f, size, col.WithAlpha(col.A * Mathf.Min(1f, 3.2f * Mathf.Min(u, 1f - u))));
            }
        }
    }
}
