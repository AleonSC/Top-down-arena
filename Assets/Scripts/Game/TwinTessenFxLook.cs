using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Twin Tessen in the 3D view (Docs/TessenRework.md; the poses: TwinTessenPose.cs; what is pressed when: TwinTessenLook.cs):
    ///   - both fans, leaf by leaf, turned any way the hands turn (TtFans, from WeaponBlender.cs), and the wake each leaves;
    ///   - what each move leaves in the arena (TtDraw, both passes, from KtTrails; TtFloor, under everyone), by the move and its age: the Great
    ///     Unfurl's giant folding fan, the Silk Whirl's two silks, the Lotus, the Thousand Cranes, the Great Crane, and the Swallow Dance's way.
    /// A move's own frame (TtFrame) has +x the way it was pressed and +y to the right of it; its lengths grow with the player's reach.
    /// Nothing starts that the parry cut off (TtPress.Stop): what had begun comes apart in petals.
    public partial class ArenaApp
    {
        static readonly Rgba TtRose = new Rgba(0.9f, 0.33f, 0.47f), TtDark = new Rgba(0.13f, 0.13f, 0.2f), TtSea = new Rgba(0.1f, 0.24f, 0.44f), TtFoam = new Rgba(0.97f, 0.98f, 1f), TtMist = new Rgba(0.62f, 0.66f, 0.72f);

        // --- The fans in the hands -----------------------------------------------------------------------------------------------

        struct TtAir { public Vector3 In, Tip; public float T, E, Reach; }
        const float TtWakeLife = 0.19f;

        /// A fan's hand and the way it points, in the figure's frame: its move's, and standing it goes up and down with the body's own stance `b`.
        void TtHand(TtView v, int i, float[] b, out Vector3 at, out Vector3 x)
        {
            var f = v.Fans[i];
            at = new Vector3(f[0], f[1], f[2]);
            x = KtWay(f[3], f[4]);
            float t = v.Now == null ? 99f : KtClock - v.Now.At, still = v.Now == null ? 1f : Mathf.Max(1f - TessenPoses.Soft(t / 0.06f), TessenPoses.Soft((t - v.Now.M.Dur) / TessenPoses.Back));
            if (still <= 0f || b == null)
                return;
            Vector3 a1 = at, x1 = x;
            NjTip(b, ref a1, ref x1);
            at = Vector3.Lerp(at, a1, still);
            x = Vector3.Lerp(x, x1, still).normalized;
        }

        /// NjHands: both hands where the fans are.
        void TtHands(Player p, float[] body)
        {
            var v = TtSeen(p);
            TtHand(v, 0, body, out figR, out heroRodR);
            TtHand(v, 1, body, out figL, out heroRodL);
        }

        /// WpFlush: each fan, its nine leaves sliding open over each other between the two guards.
        void TtFans(Player p)
        {
            if (!TtHeld(p) || !NjOn(p) || !wpBodies.TryGetValue(p.Id, out var body))
                return;
            var leaf = WpFind("TessenLeaf", p.Kit);
            var guard = WpFind("TessenGuard", p.Kit);
            var b = NjOf(p);
            var k = b.K.Now;
            if (leaf == null || guard == null || k[KtCut] > 0.5f)  // (up the sleeves while both hands make a sign)
                return;
            var v = TtSeen(p);
            float now = KtClock, t = v.Now == null ? 99f : now - v.Now.At, big = v.Now == null ? 1f : 1f + (v.Now.M.Big - 1f) * Mathf.Clamp01(t / 0.08f) * (1f - TessenPoses.Soft((t - v.Now.M.Dur) / TessenPoses.Back));
            mAlpha = body.Alpha;
            for (int i = 0; i < 2; i++)
            {
                TtHand(v, i, k, out var at, out var x);
                at = Vector3.Lerp(at, KtV(k, i == 0 ? KtHand : KtLeft), i == 0 ? b.HandR : b.HandL);
                Vector3 sh = i == 0 ? body.R : body.L, d = at - sh;
                if (d.magnitude > 27.5f)
                    at = sh + d.normalized * 27.5f;
                float roll = v.Fans[i][5] * Mathf.Deg2Rad, half = Mathf.Clamp(v.Fans[i][6], 0.06f, 1.25f) * 75f * Mathf.Deg2Rad, px = 1.05f * big;
                Vector3 y = Vector3.Cross(Vector3.forward, x).normalized, z = Vector3.Cross(x, y), side = y * Mathf.Cos(roll) + z * Mathf.Sin(roll), up = Vector3.Cross(x, side).normalized;
                if (up.z < 0f && Mathf.Abs(roll) < 1.55f)
                    up = -up;
                for (int j = 0; j < 9; j++)
                {
                    float a = Mathf.Lerp(-half, half, (j + 0.5f) / 9f);
                    TtPart(leaf, at + up * (0.14f * j), x * Mathf.Cos(a) + side * Mathf.Sin(a), up, px);
                }
                TtPart(guard, at, x * Mathf.Cos(half) - side * Mathf.Sin(half), up, px);
                TtPart(guard, at + up, x * Mathf.Cos(half) + side * Mathf.Sin(half), up, px);
                if (!PwLone && game != null)
                    TtSee(v, i, M3W(at + x * 5f), M3W(at + x * (17f * px)), t);
            }
            bmTint = Rgba.White;
            bmHot = default(Rgba);
        }

        void TtPart(WpGroup g, Vector3 at, Vector3 x, Vector3 up, float px)
        {
            BmPlace(at, x.normalized, up);
            bmScale = px;
            bmTint = Rgba.White;
            bmHot = default(Rgba);
            BmDraw(g.M.Part(g.Name, BmLevel), 1f, 0f);
        }

        /// The fan has just been drawn from `root` to `tip`: one more point of its wake.
        void TtSee(TtView v, int i, Vector3 root, Vector3 tip, float t)
        {
            var path = v.Path[i];
            float now = KtClock, e = 0f;
            if (path.Count > 0 && path[path.Count - 1].T >= now)
                return;
            if (path.Count > 0)
            {
                var l = path[path.Count - 1];
                if (now - l.T > 0.15f || (tip - l.Tip).magnitude > 260f)  // (moved by something else, or not drawn for a while)
                    path.Clear();
                else if (v.Now != null && t >= v.Now.M.LitFrom && t <= Mathf.Min(v.Now.M.LitTo, v.Now.Stop))
                    e = Mathf.Clamp01(((tip - l.Tip).magnitude / Mathf.Max(0.004f, now - l.T) - 420f) / 700f);
            }
            path.Add(new TtAir { In = root, Tip = tip, T = now, E = e, Reach = v.Now == null ? 0f : v.Now.M.Reach });
            while (now - path[0].T > TtWakeLife)
                path.RemoveAt(0);
        }

        void TtWake(Player p, List<TtAir> path, bool glow)
        {
            bool any = false;
            foreach (var q in path)
                any |= q.E > 0.01f && KtClock - q.T < TtWakeLife;
            if (!any)
                return;
            EfBegin(p.Disp);
            Rgba body = Game.TtPetal, edge = Game.TtPaper.Mix(Rgba.White, 0.5f), rim = body.Mix(edge, 0.35f);
            for (int i = 1; i < path.Count; i++)
            {
                TtAir a = path[Mathf.Max(0, i - 2)], b = path[i - 1], c = path[i], d = path[Mathf.Min(path.Count - 1, i + 1)];
                if (b.E + c.E < 0.02f)
                    continue;
                Vector3 p0 = b.In, p1 = b.Tip;
                float ea = b.E * Mathf.Clamp01(1f - (KtClock - b.T) / TtWakeLife);
                for (int k = 1; k <= 4; k++)
                {
                    float u = k / 4f, e = Mathf.Lerp(b.E, c.E, u) * Mathf.Clamp01(1f - (KtClock - Mathf.Lerp(b.T, c.T, u)) / TtWakeLife);
                    Vector3 q0 = NodCurve(a.In, b.In, c.In, d.In, u), q1 = NodCurve(a.Tip, b.Tip, c.Tip, d.Tip, u);
                    EfSliceAt(new V2((p1.x + q1.x) * 0.5f, (p1.y + q1.y) * 0.5f));
                    if (glow)
                        TmStrip(Vector3.Lerp(p0, p1, 0.55f), Vector3.Lerp(q0, q1, 0.55f), q1, p1, body.WithAlpha(0f), body.WithAlpha(0f), body.WithAlpha(0.4f * e), body.WithAlpha(0.4f * ea));
                    else
                    {
                        TmStrip(p0, q0, q1, p1, body.WithAlpha(0f), body.WithAlpha(0f), rim.WithAlpha(0.75f * e), rim.WithAlpha(0.75f * ea));
                        TmStrip(Vector3.Lerp(p0, p1, 0.86f), Vector3.Lerp(q0, q1, 0.86f), q1, p1, edge.WithAlpha(0.15f * ea), edge.WithAlpha(0.15f * e), edge.WithAlpha(0.95f * e), edge.WithAlpha(0.95f * ea));
                        if (c.Reach > 1f)  // the air past the rim
                            TmStrip(p1, q1, q1 + (q1 - q0).normalized * c.Reach, p1 + (p1 - p0).normalized * c.Reach, body.WithAlpha(0.34f * ea), body.WithAlpha(0.34f * e), body.WithAlpha(0f), body.WithAlpha(0f));
                    }
                    p0 = q0; p1 = q1; ea = e;
                }
            }
            EfEnd();
        }

        // --- What the moves leave in the arena -----------------------------------------------------------------------------------

        V2 ttO, ttF, ttS;     // the move being drawn: where it is, its +x, its +y
        float ttAim, ttK = 1f;  // its aim; how much farther than stock it reaches

        void TtFrame(TtPress b)
        {
            ttO = b.O; ttAim = b.Aim; ttK = b.Route == null ? b.Far : 1f;
            ttF = V2.FromAngle(b.Aim);
            ttS = new V2(-ttF.Y, ttF.X);
        }

        V2 TtOn(float x, float y) => ttO + ttF * (x * ttK) + ttS * (y * ttK);
        static Vector3 TtUp(V2 p, float z) => new Vector3(p.X, p.Y, z);
        /// A direction or a length of the move's own frame, in the arena's.
        Vector3 TtWay(float x, float y, float z) => new Vector3(ttF.X * x + ttS.X * y, ttF.Y * x + ttS.Y * y, z);
        int TtMany(int n) => fxReduced ? (n + 2) / 3 : n;

        /// The Twin Tessens' wakes and what their moves leave in the air, from KtTrails: `glow` the additive pass, else the world's.
        void TtDraw(bool glow)
        {
            foreach (var p in game.Players.Values)
            {
                if (!ttViews.TryGetValue(p.Id, out var v))
                    continue;
                if (TtHeld(p) && !p.Downed)
                    foreach (var path in v.Path)
                        TtWake(p, path, glow);
                foreach (var b in v.Presses)
                {
                    float t = KtClock - b.At;
                    if (TtBroken(b, t, glow))
                        continue;
                    TtFrame(b);
                    switch (b.M.Step)
                    {
                        case TessenMotion.Unfurl: TtUnfurl(t, glow); break;
                        case TessenMotion.Whirl: TtRibbons(t, glow); break;
                        case TessenMotion.Lotus: TtLotus(TtOn(TessenMotion.LoX, 0f), b.Wide, t - TessenMotion.LoAt, glow); break;
                        case TessenMotion.Cranes: TtCranes(p, b, t, glow); break;
                        case TessenMotion.Great: TtGreat(t, glow); break;
                        case TessenPoses.Dance: TtDanced(b, t, glow); break;
                    }
                }
            }
        }

        /// Under everyone (DrawArenaContents).
        void TtFloor()
        {
            if (!Ef3D || !fxOn)
                return;
            foreach (var p in game.Players.Values)
            {
                if (!ttViews.TryGetValue(p.Id, out var v))
                    continue;
                foreach (var b in v.Presses)
                {
                    float t = KtClock - b.At;
                    if (TtCutOff(b, t))
                        continue;
                    TtFrame(b);
                    switch (b.M.Step)
                    {
                        case TessenMotion.Unfurl: TtRing(ttO, t - 0.2f, 172f * ttK, Game.TtPaper, 0.4f); break;
                        case TessenMotion.Whirl:
                            TtSwirl(t);
                            TtRing(ttO, t - 0.74f, 176f * ttK, Game.TtPetal, 0.4f);
                            break;
                        case TessenMotion.Lotus: TtPond(TtOn(TessenMotion.LoX, 0f), TessenMotion.LoReach * b.Wide, t - TessenMotion.LoAt); break;
                        case TessenMotion.Great: TtFurrow(t); break;
                        case TessenPoses.Dance: TtDancedFloor(b, t); break;
                    }
                }
            }
        }

        /// The parry (or what knocked it out of its dance) took this back: it ends where it had got to.
        static bool TtCutOff(TtPress b, float t) => t > b.Stop && (b.Route != null || b.M.Step == TessenMotion.Whirl || b.Stop < TessenMotion.Of(b.M.Step).Cut);

        bool TtBroken(TtPress b, float t, bool glow)
        {
            if (!TtCutOff(b, t))
                return false;
            if (!glow && b.Stop > 0.1f && b.M.Step != TessenMotion.Lotus)
                TtBurst(b.O, t - b.Stop, 18, 70f, 40f, 0.45f, 13);
            return true;
        }

        // the small things: a lens of light, petals, dust, a ring on the floor

        void TtLens(Vector3 a, Vector3 b, float w, Rgba col)
        {
            const int n = 9;
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)n, v = (i + 1) / (float)n;
                EfBar(Vector3.Lerp(a, b, u), Vector3.Lerp(a, b, v), w * Mathf.Sin(MathX.Pi * (0.06f + 0.94f * u)), w * Mathf.Sin(MathX.Pi * Mathf.Min(1f, 0.06f + 0.94f * v)), col, col);
            }
        }

        /// One petal turning in the air.
        void TtLeaf(Vector3 at, float rot, float size, Rgba col)
        {
            size *= 1.25f;
            V2 d = V2.FromAngle(rot);
            Vector3 x = new Vector3(d.X, d.Y, Mathf.Sin(rot * 1.7f) * 0.7f).normalized * size, y = new Vector3(-d.Y, d.X, Mathf.Cos(rot * 1.3f) * 0.8f).normalized * (size * 0.4f);
            EfSliceAt(new V2(at.x, at.y));
            TmStrip(at - x, at + y, at + x * 0.85f, at - y, col.Mix(Rgba.White, 0.35f), col, col.Mix(Game.TtSun, 0.18f), col);
        }

        static Rgba TtPink(int i) => i % 4 == 0 ? Game.TtPaper : i % 7 == 0 ? Game.TtSun.Mix(Game.TtPetal, 0.4f) : Game.TtPetal;

        /// Petals flung up and out of a place, drifting down.
        void TtBurst(V2 c, float a, int n, float r, float high, float life, int seed)
        {
            if (a < 0f || a > life * 1.3f)
                return;
            EfBegin(c, 14f);
            n = TtMany(n);
            for (int i = 0; i < n; i++)
            {
                int k = seed + i * 3;
                float v = a / (life * (0.85f + 0.3f * Mathf.Abs(EfNoise(k))));
                if (v >= 1f)
                    continue;
                V2 q = c + V2.FromAngle(i * 2.4f + 0.8f * v) * (r * (0.55f + 0.5f * Mathf.Abs(EfNoise(k + 1))) * Game.TtEase(v * 1.2f));
                float z = 10f + high * (0.7f + 0.5f * Mathf.Abs(EfNoise(k + 2))) * 3.2f * v * (1f - v) + 6f * (1f - v);
                TtLeaf(TtUp(q, z), i + a * (7f + i % 5), 4.6f, TtPink(i).WithAlpha(Mathf.Clamp01((1f - v) * 2.5f)));
            }
            EfEnd();
        }

        void TtPuffs(V2 c, float a, float k, float r)
        {
            if (a < 0f || a > 0.5f)
                return;
            EfBegin(c, 5f);
            int n = TtMany(12);
            for (int i = 0; i < n; i++)
            {
                float v = a / (0.38f + 0.1f * EfNoise(i));
                if (v < 1f)
                    EfPuff(c + V2.FromAngle(i * MathX.Tau / n + 0.3f * EfNoise(i * 5)) * (r * (0.25f + 0.75f * Game.TtEase(v))), 4f + 9f * v, k * (6f + 9f * v), TtMist.WithAlpha(0.3f * (1f - v)));
            }
            EfEnd();
        }

        void TtRing(V2 c, float a, float r, Rgba col, float life)
        {
            if (a < 0f || a > life)
                return;
            float u = a / life, f = 1f - u;
            Arc(c, r * Game.TtEase(u), 5f * f + 1f, col.WithAlpha(0.8f * f), 40);
            Arc(c, r * 0.7f * Game.TtEase(u), 2f, Rgba.White.WithAlpha(0.45f * f), 32);
        }

        /// A wave of petal-coloured air running out from `c`, white along its front.
        void TtFront(V2 c, float a, float life, float r, float high, Rgba col, bool glow)
        {
            if (a < 0f || a >= life)
                return;
            float u = a / life, f = 1f - u;
            EfBegin(c, 8f);
            EfWave(c, r * Game.TtEase(u), high * (glow ? 1.3f : 1f) * f, col.WithAlpha((glow ? 0.35f : 0.72f) * f));
            if (!glow)
                EfWave(c, (r - 4f) * Game.TtEase(u), high * 0.33f * f, Rgba.White.WithAlpha(0.92f * f));
            EfEnd();
        }

        // paper: some of the light goes through it, so it's lit by how far it's turned to it, either side

        Rgba TtLit(Vector3 n, Rgba col)
        {
            float w = Vector3.Dot(n, EfToLight), k = 0.6f + 0.5f * (w > 0f ? w : -0.45f * w);
            return new Rgba(Mathf.Min(1f, col.R * k), Mathf.Min(1f, col.G * k), Mathf.Min(1f, col.B * k), col.A);
        }

        Vector3 TtFace(Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            return Vector3.Dot(n, pvCam - a) < 0f ? -n : n;
        }

        void TtSheet(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Rgba ab, Rgba cd)
        {
            Vector3 n = TtFace(a, b, (c + d) * 0.5f), m = (a + b + c + d) * 0.25f;
            EfSliceAt(new V2(m.x, m.y));
            Rgba p = TtLit(n, ab), q = TtLit(n, cd);
            TmStrip(a, b, c, d, p, p, q, q);
        }

        void TtFold(Vector3 a, Vector3 b, Vector3 c, Rgba col) => TtSheet(a, b, c, c, col, col);

        static readonly float[] ttFar = new float[64];
        static readonly int[] ttOrder = new int[64];

        /// ttOrder: the first n by ttFar (how far from the eye each is), the farthest first.
        static void TtSort(int n)
        {
            for (int i = 0; i < n; i++)
            {
                ttOrder[i] = i;
                ttFar[i] = -ttFar[i];
            }
            Array.Sort(ttFar, ttOrder, 0, n);
        }

        // the leaf being drawn: its root, its two edges, and its fold: one edge up, one down, more the farther out
        static Vector3 ttLeafC, ttLeafR0, ttLeafR1, ttLeafH;
        static Vector3 TtEdge0(float r) => ttLeafC + (ttLeafR0 - ttLeafH) * r;
        static Vector3 TtEdge1(float r) => ttLeafC + (ttLeafR1 + ttLeafH) * r;

        static readonly float[] TtFanAt = { 0.34f, 0.5f, 0.68f, 0.86f, 1f }, TtWingAt = { 0.1f, 0.5f, 0.68f, 0.86f, 1f };
        static readonly Rgba[] TtFanCol = { TtRose, TtRose.Mix(Game.TtPetal, 0.6f), Game.TtPetal.Mix(Game.TtPaper, 0.35f), Game.TtPaper, TtFoam },
            TtWingCol = { Game.TtPetal, Game.TtPaper, TtFoam, TtFoam, TtDark.Mix(TtFoam, 0.25f) };

        /// A giant fan: its leaves folded, a red sun painted on them, lacquered sticks, a gold rim. From `from` to `to` (radians from X to S);
        /// `loose`: seconds since its leaves let go (less than 0: they haven't); `wing`: a crane's, in ink and feathers.
        void TtFan(Vector3 at, Vector3 X, Vector3 S, float R, float from, float to, float al, bool glow, float loose, bool wing)
        {
            if (to - from < 0.02f || al < 0.02f)
                return;
            Vector3 up = Vector3.Cross(X, S).normalized;
            if (up.z < 0f)
                up = -up;
            int n = Mathf.Clamp(Mathf.CeilToInt((to - from) / 0.165f), 1, 40);
            float mid = (from + to) * 0.5f;
            for (int i = 0; i < n; i++)
            {
                float g = Mathf.Lerp(from, to, (i + 0.5f) / n);
                Vector3 w = X * Mathf.Cos(g) + S * Mathf.Sin(g);
                ttFar[i] = w.x * pvFwd.x + w.y * pvFwd.y;
            }
            TtSort(n);
            var rs = wing ? TtWingAt : TtFanAt;
            var cs = wing ? TtWingCol : TtFanCol;
            for (int o = 0; o < n; o++)
            {
                int i = ttOrder[o];
                float a0 = Mathf.Lerp(from, to, i / (float)n), a1 = Mathf.Lerp(from, to, (i + 1f) / n), am = (a0 + a1) * 0.5f, a = al, odd = i % 2 == 0 ? 1f : -1f;
                Vector3 w0 = X * Mathf.Cos(a0) + S * Mathf.Sin(a0), w1 = X * Mathf.Cos(a1) + S * Mathf.Sin(a1), wm = X * Mathf.Cos(am) + S * Mathf.Sin(am), off = Vector3.zero;
                float b = loose - 0.007f * i;
                if (loose >= 0f && b > 0f)  // this leaf has let go: out and up, turning over
                {
                    float v = b / 0.3f;
                    if (v >= 1f)
                        continue;
                    a *= 1f - v * v;
                    off = wm * (R * 0.55f * Game.TtEase(v)) + Vector3.forward * (34f * v - 20f * v * v);
                    float q = 5f * v * odd, half = (a1 - a0) * 0.5f;
                    Vector3 s2 = Vector3.Cross(up, wm) * Mathf.Cos(q) + up * Mathf.Sin(q);
                    w0 = wm * Mathf.Cos(half) - s2 * Mathf.Sin(half);
                    w1 = wm * Mathf.Cos(half) + s2 * Mathf.Sin(half);
                }
                float len = wing ? R * (1f - 0.5f * Mathf.Pow((i + 0.5f) / n, 1.3f)) : R;
                ttLeafC = at + off; ttLeafR0 = w0 * len; ttLeafR1 = w1 * len; ttLeafH = up * (R * 0.03f * odd);
                Vector3 mm = ttLeafC + wm * (len * 0.6f);
                EfSliceAt(new V2(mm.x, mm.y));
                if (glow)
                {
                    Rgba g = (wing ? Game.TtPaper : Game.TtPetal).WithAlpha(0.3f * a);
                    EfBar(TtEdge0(1f), TtEdge1(1f), R * 0.06f, R * 0.06f, g, g);
                    continue;
                }
                if (!wing)
                    EfBar(TtEdge0(0.03f), TtEdge0(0.42f), R * 0.012f, R * 0.02f, TtDark.WithAlpha(a), TtRose.Mix(TtDark, 0.45f).WithAlpha(a));
                Vector3 f = TtFace(TtEdge0(0.5f), TtEdge1(0.5f), TtEdge1(1f));
                for (int k = 0; k < 4; k++)
                {
                    Rgba p = TtLit(f, cs[k]).WithAlpha(a), q = TtLit(f, cs[k + 1]).WithAlpha(a);
                    TmStrip(TtEdge0(rs[k]), TtEdge1(rs[k]), TtEdge1(rs[k + 1]), TtEdge0(rs[k + 1]), p, p, q, q);
                }
                if (wing)
                    TtFold(TtEdge0(1f), TtEdge1(1f), TtEdge1(1.16f), TtDark.WithAlpha(a));
                else
                    TtSunOn(a0 - mid, a1 - mid, TtLit(f, Game.TtSun).WithAlpha(a));
                EfBar(TtEdge0(0.34f), TtEdge0(1f), 0.8f, 1.2f, TtDark.WithAlpha(0.3f * a), TtDark.WithAlpha(0.3f * a));
                if (!wing)
                    EfBar(TtEdge0(1f), TtEdge1(1f), R * 0.017f, R * 0.017f, Game.TtGold.WithAlpha(a), Game.TtGold.WithAlpha(a));
            }
            if (loose < 0f && !glow && !wing)
                for (int s = 0; s < 2; s++)  // the guards
                {
                    float g = s == 0 ? from : to;
                    EfBar(at, at + (X * Mathf.Cos(g) + S * Mathf.Sin(g)) * R, R * 0.035f, R * 0.045f, TtDark.Mix(Game.TtWind, 0.25f).WithAlpha(al), Game.TtWind.Mix(Rgba.White, 0.3f).WithAlpha(al));
                }
        }

        /// A leaf's slice of the red sun painted across the whole fan (`d0`, `d1`: its edges, radians off the middle).
        void TtSunOn(float d0, float d1, Rgba red)
        {
            const float sr = 0.185f, sc = 0.68f;
            const int m = 5;
            for (int k = 0; k < m; k++)
            {
                float u0 = k / (float)m, u1 = (k + 1f) / m, e0 = Mathf.Lerp(d0, d1, u0) * sc, e1 = Mathf.Lerp(d0, d1, u1) * sc;
                if (Mathf.Abs(e0) >= sr && Mathf.Abs(e1) >= sr)
                    continue;
                float g0 = Mathf.Sqrt(Mathf.Max(0f, sr * sr - e0 * e0)), g1 = Mathf.Sqrt(Mathf.Max(0f, sr * sr - e1 * e1));
                Vector3 v0 = Vector3.Lerp(ttLeafR0, ttLeafR1, u0) + ttLeafH * (2f * u0 - 1f), v1 = Vector3.Lerp(ttLeafR0, ttLeafR1, u1) + ttLeafH * (2f * u1 - 1f);
                TmStrip(ttLeafC + v0 * (sc - g0), ttLeafC + v1 * (sc - g1), ttLeafC + v1 * (sc + g1), ttLeafC + v0 * (sc + g0), red, red, red, red);
            }
        }

        // the folded thing being drawn: where it is, and its three ways, as long as it is big
        static Vector3 ttFoldO, ttFoldX, ttFoldY, ttFoldZ;
        static Vector3 TtAt(float x, float y, float z) => ttFoldO + ttFoldX * x + ttFoldY * y + ttFoldZ * z;

        /// A folded paper crane, `s` a wing long, heading `d`, its wings `flap` up (radians).
        void TtCrane(Vector3 at, Vector3 d, float s, float flap, Rgba tint)
        {
            d = d.normalized;
            Vector3 y = Vector3.Cross(Vector3.forward, d).normalized, z = Vector3.Cross(d, y);
            if (z.z < 0f)
                z = -z;
            ttFoldO = at; ttFoldX = d * s; ttFoldY = y * s; ttFoldZ = z * s;
            Rgba pale = tint.Mix(Rgba.White, 0.55f), deep = tint.Mix(TtDark, 0.12f);
            bool near = y.x * pvFwd.x + y.y * pvFwd.y < 0f;
            float c1 = Mathf.Cos(flap), n1 = Mathf.Sin(flap), c2 = Mathf.Cos(flap * 0.55f), n2 = Mathf.Sin(flap * 0.55f);
            for (int k = 0; k < 2; k++)
            {
                float g = k == 0 == near ? -1f : 1f;
                if (k == 1)  // (its body, tail, neck and red beak between the far wing and the near one)
                    for (int j = -1; j <= 1; j += 2)
                    {
                        TtFold(TtAt(-0.12f, 0.13f * j, 0.02f), TtAt(-0.16f, 0f, 0.14f), TtAt(-0.95f, 0f, 0.34f), j < 0 ? pale : deep);
                        TtFold(TtAt(0.1f, 0.13f * j, 0.02f), TtAt(0.14f, 0f, 0.14f), TtAt(0.84f, 0f, 0.42f), j < 0 ? pale : deep);
                        TtFold(TtAt(0.78f, 0.05f * j, 0.36f), TtAt(0.76f, 0f, 0.46f), TtAt(1.12f, 0f, 0.3f), Game.TtSun);
                    }
                Vector3 rf = TtAt(0.24f, 0.03f * g, 0.08f), rb = TtAt(-0.24f, 0.03f * g, 0.08f), mf = TtAt(0.26f, 0.5f * c2 * g, 0.1f + 0.5f * n2), mb = TtAt(-0.26f, 0.5f * c2 * g, 0.1f + 0.5f * n2), tip = TtAt(-0.12f, c1 * g, 0.1f + n1);
                Vector3 rm = (rf + rb) * 0.5f, mm = (mf + mb) * 0.5f + z * (0.05f * s);
                TtSheet(rb, rm, mm, mb, deep, tint);
                TtSheet(rm, rf, mf, mm, pale, pale);
                TtFold(mb, mm, tip, tint);
                TtFold(mm, mf, tip, pale);
            }
        }

        // --- The moves -----------------------------------------------------------------------------------------------------------

        void TtUnfurl(float t, bool glow)
        {
            float a = t - TessenMotion.UnFrom;
            if (a < 0f || t > 1.3f)
                return;
            V2 c = TtOn(4f, 0f);
            const float half = 1.5f;
            float open = Game.TtEase(a / (TessenMotion.UnTo - TessenMotion.UnFrom)), loose = t - TessenMotion.UnBreak;
            EfBegin(c, 22f);
            TtFan(TtUp(c, 20f), TtWay(0.985f, 0f, 0.17f), TtWay(0f, 1f, 0f), 164f * ttK, -half, -half + 2f * half * open, 0.74f * Mathf.Clamp01(a / 0.05f), glow, loose, false);
            if (loose < 0f)  // streaks behind its leading edge
            {
                float g = -half + 2f * half * open, f = 1f - open * 0.6f;
                for (int i = 0; i < 9; i++)
                {
                    float w = g - 0.1f * i, v = g - 0.1f * (i + 1);
                    if (v < -half - 0.4f)
                        break;
                    for (int k = 0; k < 3; k++)
                    {
                        float r = (120f + 24f * k) * ttK, z = 32f + 0.17f * r;
                        EfBar(TtUp(c + V2.FromAngle(ttAim + w) * r, z), TtUp(c + V2.FromAngle(ttAim + v) * r, z), (glow ? 9f : 3.5f) * (1f - i / 9f), (glow ? 9f : 3.5f) * (1f - (i + 1) / 9f),
                            (k == 1 ? Game.TtWind : Rgba.White).WithAlpha((glow ? 0.3f : 0.8f) * f * (1f - i / 9f)), Game.TtWind.WithAlpha(0f));
                    }
                }
            }
            EfEnd();
            if (glow)
                return;
            TtPuffs(TtOn(74f, 0f), a - 0.05f, 1.1f, 110f);
            for (int i = 0; i < 4; i++)
                TtBurst(c + V2.FromAngle(ttAim - 1.1f + 0.73f * i) * (110f * ttK), loose - 0.04f * i, 12, 62f, 40f, 0.55f, i * 41);
        }

        static float TtWhirlYaw(float t) => t < 0.2f ? 2.1f * TessenPoses.Soft((t - 0.06f) / 0.14f) : 2.1f + 15f * Mathf.Min((t - 0.2f) / 0.46f, 1.28f);

        // the silk being drawn: where it starts, how long it is, how far out it gets, how high it starts, its wave
        float ttSilkA, ttSilkL, ttSilkR, ttSilkZ, ttSilkW;
        Vector3 TtSilkAt(float u) =>
            TtUp(ttO + V2.FromAngle(ttSilkA - ttSilkL * u) * (27f + (ttSilkR - 27f) * Mathf.Pow(u, 0.62f)), Mathf.Lerp(ttSilkZ, 24f + 15f * Mathf.Sin(10f * u + ttSilkW), Mathf.Pow(u, 0.6f)));

        /// One silk: a strip turning on itself, from the fan in the hand out and round.
        void TtSilk(float head, float length, float big, float rise, float t, int which, float al, bool glow)
        {
            Rgba col = which == 0 ? TtRose.Mix(Game.TtPetal, 0.45f) : Game.TtWind.Mix(TtSea, 0.22f), edge = which == 0 ? Game.TtGold : Rgba.White;
            ttSilkA = head + MathX.Pi * (which + 0.5f); ttSilkL = length; ttSilkR = big; ttSilkZ = 34f + rise; ttSilkW = which * 2f - 15f * t;
            int n = fxReduced ? 30 : 60;
            Vector3 p = TtSilkAt(0f), pw = Vector3.zero;
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n, g = 0.5f + 0.75f * Mathf.Sin(9f * t + 8f * u), wide = 4f + 10f * Mathf.Sin(MathX.Pi * Mathf.Min(1f, u * 1.15f + 0.05f));
                Vector3 q = TtSilkAt(u), d = (TtSilkAt(Mathf.Min(1f, u + 0.01f)) - TtSilkAt(Mathf.Max(0f, u - 0.01f))).normalized, s = Vector3.Cross(d, Vector3.forward).normalized, w = (Vector3.forward * Mathf.Cos(g) + s * Mathf.Sin(g)) * wide;
                if (i > 0)
                {
                    float f = al * Mathf.Min(1f, 7f * (1f - u));
                    EfSliceAt(new V2((p.x + q.x) * 0.5f, (p.y + q.y) * 0.5f));
                    if (glow)
                    {
                        Rgba c = col.WithAlpha(0.16f * f);
                        TmStrip(p - pw, q - w, q + w, p + pw, c, c, c, c);
                    }
                    else
                    {
                        Vector3 nn = TtFace(p - pw, q - w, q + w);
                        Rgba c0 = TtLit(nn, col).WithAlpha(f), c1 = TtLit(nn, col.Mix(Rgba.White, 0.5f)).WithAlpha(f);
                        TmStrip(p - pw, q - w, q + w, p + pw, c0, c0, c1, c1);
                        EfBar(p + pw, q + w, 2.2f, 2.2f, edge.WithAlpha(f), edge.WithAlpha(f));
                        EfBar(p - pw, q - w, 1.6f, 1.6f, edge.WithAlpha(0.8f * f), edge.WithAlpha(0.8f * f));
                    }
                }
                p = q; pw = w;
            }
        }

        void TtRibbons(float t, bool glow)
        {
            if (t < 0.12f || t > 1.35f)
                return;
            float crack = t - 0.72f, big = (30f + 128f * Game.TtEase((t - 0.12f) / 0.42f) + (crack > 0f ? 40f * Game.TtEase(crack / 0.12f) : 0f)) * ttK, al = crack > 0f ? 1f - Mathf.Clamp01(crack / 0.26f) : Mathf.Clamp01((t - 0.12f) / 0.06f);
            float head = ttAim + TtWhirlYaw(t);
            if (al > 0f)
            {
                EfBegin(ttO, 30f);
                float length = 7.4f * TessenPoses.Soft((t - 0.1f) / 0.3f) + 0.4f, rise = 50f * Mathf.Sin(MathX.Pi * Mathf.Clamp01((t - 0.08f) / 0.66f));
                for (int s = 0; s < 2; s++)
                    TtSilk(head, length, big, rise, t, s, al, glow);
                EfEnd();
            }
            TtFront(ttO, crack, 0.35f, 178f * ttK, 36f, Game.TtPetal, glow);
            if (glow)
                return;
            if (t < 0.9f)  // petals going round with them
            {
                EfBegin(ttO, 24f);
                for (int i = 0, n = TtMany(46); i < n; i++)
                {
                    float v = Mathf.Repeat(t * 1.5f + i * 0.618f, 1f), r = (0.35f + 0.75f * Mathf.Abs(EfNoise(i * 3))) * big;
                    TtLeaf(TtUp(ttO + V2.FromAngle(head * 0.55f + i * 2.4f) * r, 8f + 72f * v), i + 9f * t, 4.8f, TtPink(i).WithAlpha(al * Mathf.Sin(MathX.Pi * v)));
                }
                EfEnd();
            }
            TtBurst(ttO, crack, 44, 170f * ttK, 46f, 0.55f, 5);
            TtPuffs(ttO, t - 0.1f, 1f, 50f);
            TtPuffs(ttO, crack, 1.2f, 110f * ttK);
        }

        void TtSwirl(float t)
        {
            float on = Mathf.Clamp01((t - 0.15f) / 0.15f) * (1f - Mathf.Clamp01((t - 0.7f) / 0.2f));
            if (on <= 0f)
                return;
            for (int k = 0; k < 8; k++)
                Arc(ttO, (62f + 15f * k) * ttK, 3f, (k % 2 == 0 ? Game.TtPetal : Game.TtWind).WithAlpha(0.42f * on), 24, ttAim + TtWhirlYaw(t) * (1f - 0.05f * k) + k * 2.1f, 1.3f);
        }

        /// One lotus petal from `at`, the way `d`, tipped `lean` out of upright: two halves folded at the middle.
        void TtLotusPetal(Vector3 at, V2 d, float lean, float L, float W, float al, bool glow, Rgba root, Rgba tip)
        {
            Vector3 D = new Vector3(d.X, d.Y, 0f), S = new Vector3(-d.Y, d.X, 0f), p = at, pu = Vector3.zero;
            float pw = 0f;
            const int n = 7;
            for (int i = 1; i <= n; i++)
            {
                float u = i / (float)n, g = lean * (1.25f - 0.75f * u), w = W * 0.5f * Mathf.Pow(Mathf.Sin(MathX.Pi * Mathf.Pow(Mathf.Min(1f, u * 0.97f + 0.03f), 1.15f)), 0.8f);
                Vector3 q = p + (D * Mathf.Sin(g) + Vector3.forward * Mathf.Cos(g)) * (L / n), cup = (Vector3.forward * Mathf.Sin(g) - D * Mathf.Cos(g)) * (w * 0.5f);
                Rgba c0 = root.Mix(tip, Mathf.Pow((i - 1f) / n, 1.4f)).WithAlpha(al), c1 = root.Mix(tip, Mathf.Pow(u, 1.4f)).WithAlpha(al);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 e0 = p + S * (pw * s) + pu, e1 = q + S * (w * s) + cup;
                    if (!glow)
                    {
                        TtSheet(p, e0, e1, q, c0, c1);
                        EfBar(e0, e1, 1.5f, 1.5f, Rgba.White.WithAlpha(0.75f * al), Rgba.White.WithAlpha(0.75f * al));
                    }
                    else if (i > 2)
                        EfBar(e0, e1, 5f, 5f, tip.WithAlpha(0.22f * al), tip.WithAlpha(0.22f * al));
                }
                if (!glow)
                    EfBar(p, q, 1f, 1f, TtRose.WithAlpha(0.4f * al), TtRose.WithAlpha(0.4f * al));
                p = q; pw = w; pu = cup;
            }
        }

        // the lotus's rings of petals, the outermost first: how many, how far out they stand, how tall, how wide, how far they lean
        static readonly int[] TtLoMany = { 10, 8, 5 };
        static readonly float[] TtLoOut = { 26f, 17f, 8f }, TtLoTall = { 98f, 84f, 62f }, TtLoWide = { 52f, 42f, 30f }, TtLoLean = { 1.24f, 0.78f, 0.36f };

        void TtLotus(V2 c, float wide, float a, bool glow)
        {
            if (a < 0f || a > 0.95f)
                return;
            float gone = Mathf.Clamp01((a - 0.4f) / 0.3f), al = 1f - gone;
            if (al > 0.01f)
            {
                int n = 0;
                for (int k = 0; k < 3; k++)
                    for (int i = 0; i < TtLoMany[k]; i++)
                    {
                        V2 d = V2.FromAngle(ttAim + MathX.Tau * (i + 0.5f * (k % 2)) / TtLoMany[k] + 0.2f) * (TtLoOut[k] + 24f * TtLoLean[k]);
                        ttFar[n++] = d.X * pvFwd.x + d.Y * pvFwd.y;
                    }
                TtSort(n);
                EfBegin(c, 20f);
                for (int o = 0; o < n; o++)
                {
                    int i = ttOrder[o], k = 0;
                    while (i >= TtLoMany[k])
                        i -= TtLoMany[k++];
                    float b = a - 0.035f * (2 - k), g = Game.TtEase(b / 0.14f) * wide, op = Game.TtEase(b / 0.26f), bounce = 1f + 0.12f * Mathf.Sin(Mathf.Clamp01(b / 0.34f) * MathX.Pi);
                    if (b <= 0f)
                        continue;
                    V2 d = V2.FromAngle(ttAim + MathX.Tau * (i + 0.5f * (k % 2)) / TtLoMany[k] + 0.2f);
                    TtLotusPetal(TtUp(c + d * ((TtLoOut[k] * op + 40f * gone) * wide), 2f + 16f * gone), d, 0.06f + TtLoLean[k] * op * bounce + 0.35f * gone, TtLoTall[k] * g, TtLoWide[k] * g, 0.96f * al, glow,
                        k == 2 ? Game.TtPaper : TtFoam, k == 0 ? TtRose.Mix(Game.TtPetal, 0.35f) : Game.TtPetal);
                }
                EfPuff(c, 22f, 30f * (1f - 0.5f * gone), (glow ? Game.TtGold : Game.TtGold.Mix(Rgba.White, 0.5f)).WithAlpha((glow ? 0.5f : 0.35f) * al));
                if (!glow)
                    for (int i = 0; i < 16; i++)  // its heart
                    {
                        V2 d = V2.FromAngle(i * 2.4f);
                        EfBar(TtUp(c + d * 4f, 10f), TtUp(c + d * (9f + 6f * Mathf.Abs(EfNoise(i * 3))), (32f + 9f * EfNoise(i)) * Game.TtEase(a / 0.2f)), 1.5f, 3.5f, Game.TtGold.WithAlpha(al), Game.TtGold.Mix(Rgba.White, 0.4f).WithAlpha(al));
                    }
                EfEnd();
            }
            TtFront(c, a, 0.4f, 136f * wide, 30f, Game.TtPetal, glow);
            if (glow)
                return;
            TtPuffs(c, a, 1.3f, 108f * wide);
            TtBurst(c, a - 0.03f, 30, 120f * wide, 96f, 0.7f, 7);
            TtBurst(c, a - 0.42f, 34, 120f * wide, 40f, 0.5f, 77);
        }

        void TtPond(V2 c, float r, float a)
        {
            if (a < 0f || a > 0.95f)
                return;
            float f = 1f - Mathf.Clamp01((a - 0.4f) / 0.4f), g = Game.TtEase(a / 0.2f);
            Circle(c, r * g, new Rgba(0.05f, 0.09f, 0.14f, 0.5f * f), 40);
            for (int k = 0; k < 4; k++)
            {
                float v = Mathf.Repeat(a * 1.6f + k * 0.25f, 1f);
                Arc(c, r * (0.25f + 0.85f * v * g), 2.5f, Game.TtWind.WithAlpha(0.6f * f * (1f - v)), 36);
            }
            Arc(c, r * g, 3f, Game.TtGold.WithAlpha(0.7f * f), 40);
        }

        static Vector3 TtBezier(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float u)
        {
            float v = 1f - u;
            return a * (v * v * v) + b * (3f * v * v * u) + c * (3f * v * u * u) + d * (u * u * u);
        }

        struct TtFlight { public int I; public Vector3 A, B, C, M; public float U, Since, Hit; }
        readonly List<TtFlight> ttFlock = new List<TtFlight>();

        /// The Thousand Cranes, each an effect of its own (FxKind.TessenCrane): folded out of the fans, out to either side and up, and down on whoever it's bound for.
        void TtCranes(Player p, TtPress b, float t, bool glow)
        {
            if (t < 0.1f || t > 1.8f)
                return;
            if (b.Mark == null)
                b.Mark = new V2[32];
            ttFlock.Clear();
            foreach (var fx in FxOf(FxKind.TessenCrane))
            {
                int i = Mathf.RoundToInt(fx.Pos2.Y);
                if (fx.Kind != FxKind.TessenCrane || Mathf.RoundToInt(fx.Radius) != p.Id || Mathf.Abs(fx.T - t) > 0.1f || i < 0 || i >= b.Mark.Length)
                    continue;
                float from = 0.13f + 0.016f * Mathf.Min(i, 9), to = fx.Dur - Game.TtCraneTail, u = Mathf.Clamp01((t - from) / (to - from)), s = i % 2 == 0 ? 1f : -1f, w = Mathf.Abs(EfNoise(i * 7 + 2));
                if (t < to && game.Enemies.TryGetValue(Mathf.RoundToInt(fx.Pos2.X), out var e))
                    b.Mark[i] = e.Disp;
                else if (b.Mark[i].LengthSq < 1f)
                    b.Mark[i] = fx.Pos;
                Vector3 m = TtUp(b.Mark[i], 26f);
                var k = new TtFlight { I = i, M = m, Since = t - from, Hit = t - to, U = u * 0.55f + 0.45f * u * u, A = TtUp(ttO, 46f) + TtWay(4f, s * 22f, 0f), B = TtUp(ttO + V2.FromAngle(ttAim + s * (2.5f - 0.23f * (i % 10))) * (128f + 44f * w), 84f + 34f * w) };
                k.C = m + TtWay(-40f + 30f * w, s * 92f, 84f);
                ttFlock.Add(k);
            }
            if (ttFlock.Count == 0)
                return;
            EfBegin(ttO + ttF * 60f, 50f);
            int n = Mathf.Min(ttFlock.Count, ttFar.Length);
            for (int i = 0; i < n; i++)
            {
                var k = ttFlock[i];
                Vector3 q = TtBezier(k.A, k.B, k.C, k.M, k.U);
                ttFar[i] = q.x * pvFwd.x + q.y * pvFwd.y;
            }
            TtSort(n);
            for (int o = 0; o < n; o++)
            {
                var k = ttFlock[ttOrder[o]];
                if (k.Since < 0f)
                    continue;
                Rgba col = k.I % 3 == 0 ? Game.TtPetal : k.I % 3 == 1 ? Game.TtPaper : Game.TtWind.Mix(Rgba.White, 0.3f);
                float fade = k.Hit < 0f ? 1f : 1f - k.Hit / 0.18f;
                Vector3 was = TtBezier(k.A, k.B, k.C, k.M, k.U);
                for (int j = 1; j <= 12 && fade > 0f; j++)  // the air behind it
                {
                    float v = k.U - 0.026f * j, f = (1f - j / 12f) * fade;
                    if (v < 0f)
                        break;
                    Vector3 q = TtBezier(k.A, k.B, k.C, k.M, v);
                    EfBar(was, q, (glow ? 10f : 5f) * f, (glow ? 9f : 4f) * f, (glow ? col : Rgba.White).WithAlpha((glow ? 0.3f : 0.75f) * f), col.WithAlpha((glow ? 0.25f : 0.6f) * f));
                    was = q;
                }
                if (k.Hit < 0f && !glow)
                {
                    Vector3 d = TtBezier(k.A, k.B, k.C, k.M, Mathf.Min(1f, k.U + 0.03f)) - TtBezier(k.A, k.B, k.C, k.M, Mathf.Max(0f, k.U - 0.03f));
                    d.z *= 0.6f;
                    TtCrane(TtBezier(k.A, k.B, k.C, k.M, k.U), d, 35f * Game.TtEase(k.Since / 0.12f), 0.2f + 0.5f * Mathf.Sin(t * 24f + k.I), col);
                }
                else if (k.Hit >= 0f && k.Hit < 0.2f)  // it's down: a red cross
                {
                    float h = Game.TtEase(k.Hit / 0.12f), f = 1f - k.Hit / 0.2f;
                    for (int j = -1; j <= 1; j += 2)
                    {
                        Vector3 e = TtWay(30f * h, 14f * j * h, 26f * j * h);
                        TtLens(k.M - e, k.M + e, (glow ? 15f : 7f) * f, Game.TtSun.Mix(Game.TtPetal, 0.3f).WithAlpha((glow ? 0.45f : 0.9f) * f));
                        if (!glow)
                            TtLens(k.M - e, k.M + e, 3.4f * f, Rgba.White.WithAlpha(f));
                    }
                    EfHoop(new V2(k.M.x, k.M.y), 26f, 30f * h, 3.5f * f, Rgba.White.WithAlpha(0.8f * f), 22);
                }
            }
            EfEnd();
            if (glow)
                return;
            foreach (var k in ttFlock)
                TtBurst(new V2(k.M.x, k.M.y), k.Hit, 9, 44f, 44f, 0.5f, k.I * 29);
            TtBurst(ttO, t - 0.14f, 20, 60f, 60f, 0.5f, 3);
        }

        /// The great crane in its own frame: how far ahead it is, and how high.
        Vector3 TtCraneAt(float t)
        {
            float u = Mathf.Clamp01((t - TessenMotion.GcGo) / (TessenMotion.GcTo - TessenMotion.GcGo)), up = 76f * TessenPoses.Soft((t - 0.14f) / 0.36f);
            return new Vector3(TessenMotion.GcAhead(t) * ttK, 0f, t < TessenMotion.GcGo ? 34f + up * 0.9f : Mathf.Lerp(102f, 46f, TessenPoses.Soft(u * 1.7f)) + 90f * Mathf.Max(0f, u - 0.62f));
        }

        void TtGreat(float t, bool glow)
        {
            float a = t - 0.18f;
            if (a < 0f || t > 2.4f)
                return;
            float gone = Mathf.Clamp01((t - TessenMotion.GcTo + 0.06f) / 0.3f), al = TessenPoses.Soft(a / 0.14f) * (1f - gone);
            bool go = t > TessenMotion.GcGo;
            if (al > 0.01f)
            {
                Vector3 l = TtCraneAt(t), at = TtUp(ttO, 0f) + TtWay(l.x, 0f, l.z), d = go ? TtCraneAt(t + 0.02f) - l : new Vector3(1f, 0f, 0.12f);
                d = TtWay(d.x, 0f, d.z * 0.6f).normalized;
                EfBegin(new V2(at.x, at.y), at.z);
                TtGreatCrane(at, d, t, (0.35f + 0.65f * Game.TtEase(a / 0.3f)) * (0.6f + 0.4f * ttK), al, glow);
                if (go)
                    for (int i = 0; i < 16; i++)  // the air it tears along
                    {
                        float len = 40f + 50f * Mathf.Abs(EfNoise(i * 5));
                        Vector3 q = at + TtWay(-30f - 20f * Mathf.Abs(EfNoise(i * 7)), 118f * EfNoise(i * 3), 12f * EfNoise(i));
                        EfBar(q, q - d * len, glow ? 7f : 3f, 0.3f, (i % 2 == 0 ? Game.TtPetal : Rgba.White).WithAlpha((glow ? 0.25f : 0.75f) * (1f - gone)), Game.TtWind.WithAlpha(0f));
                    }
                EfEnd();
            }
            float beat = t - TessenMotion.GcBeat;
            TtFront(ttO, beat, 0.45f, 136f * ttK, 36f, Game.TtWind, glow);
            if (glow)
                return;
            TtPuffs(ttO, beat, 1.5f, 120f);
            for (int i = 0; i < 5; i++)  // what it throws up as it passes
            {
                float x = 50f + 46f * i, w = t - TessenMotion.GcGo - (TessenMotion.GcTo - TessenMotion.GcGo) * Mathf.Sqrt((x + 20f) / 300f);
                TtBurst(TtOn(x, 0f), w, 18, 96f, 62f, 0.75f, i * 53);
                TtPuffs(TtOn(x, 0f), w, 1.1f, 90f);
            }
            float fall = t - TessenMotion.GcTo + 0.1f;
            if (fall <= 0f || fall >= 1.1f)
                return;
            EfBegin(TtOn(150f, 0f), 50f);
            for (int i = 0, n = TtMany(26); i < n; i++)  // its feathers, coming down
            {
                float v = fall / (0.8f + 0.3f * Mathf.Abs(EfNoise(i))), r = i + 2.5f * Mathf.Sin(4f * fall + i);
                if (v >= 1f)
                    continue;
                Vector3 m = TtUp(TtOn(150f + 130f * EfNoise(i * 3) + 12f * Mathf.Sin(5f * fall + i), 100f * EfNoise(i * 5)), 110f * (1f - v) + 8f), w = new Vector3(Mathf.Cos(r), Mathf.Sin(r), 0.35f * Mathf.Sin(3f * fall + i)) * 11f;
                TtLens(m - w, m + w, 6f, (i % 4 == 0 ? TtDark : TtFoam).WithAlpha(Mathf.Clamp01((1f - v) * 3f) * Mathf.Clamp01(fall / 0.15f)));
            }
            EfEnd();
        }

        /// The great crane itself, `big` its size, heading `d`: two fans for its wings, ink at the tips, its crown red.
        void TtGreatCrane(Vector3 at, Vector3 d, float t, float big, float al, bool glow)
        {
            Vector3 y = Vector3.Cross(Vector3.forward, d).normalized, z = Vector3.Cross(d, y);
            ttFoldO = at; ttFoldX = d * big; ttFoldY = y * big; ttFoldZ = z * big;
            float R = 142f * big * 1.12f, spread = 0.35f + 0.65f * Game.TtEase((t - 0.22f) / 0.26f);
            float flap = t < 0.56f ? Mathf.Lerp(-0.3f, 0.95f, TessenPoses.Soft((t - 0.2f) / 0.34f)) : t < 0.7f ? Mathf.Lerp(0.95f, -0.42f, Game.TtEase((t - 0.56f) / 0.12f))
                : t < 0.95f ? Mathf.Lerp(-0.42f, 0.22f, TessenPoses.Soft((t - 0.72f) / 0.2f)) : Mathf.Lerp(0.22f, -0.3f, TessenPoses.Soft((t - 0.95f) / 0.16f));
            bool near = y.x * pvFwd.x + y.y * pvFwd.y < 0f;
            for (int k = 0; k < 2; k++)
            {
                float g = k == 0 == near ? -1f : 1f;
                if (k == 1 && !glow)
                {
                    for (int i = -2; i <= 2; i++)
                        TtFold(TtAt(-30f, 3f * i, 2f), TtAt(-30f, 3f * i + 7f, 2f), TtAt(-104f, 15f * i + 3f, 6f - 3f * Mathf.Abs(i)), (i % 2 == 0 ? TtDark : TtFoam).WithAlpha(al));  // its tail
                    for (int j = -1; j <= 1; j += 2)
                    {
                        Rgba lit = (j < 0 ? TtFoam : Game.TtPaper).WithAlpha(al), ink = TtDark.Mix(Game.TtWind, j < 0 ? 0.3f : 0.12f).WithAlpha(al), red = Game.TtSun.WithAlpha(al);
                        TtSheet(TtAt(-46f, 0f, 6f), TtAt(-4f, 19f * j, 5f), TtAt(40f, 9f * j, 10f), TtAt(8f, 0f, 24f), lit, lit);  // its back
                        TtFold(TtAt(8f, 0f, 24f), TtAt(40f, 9f * j, 10f), TtAt(46f, 0f, 22f), lit);
                        TtSheet(TtAt(36f, 0f, 25f), TtAt(38f, 9f * j, 14f), TtAt(70f, 7f * j, 24f), TtAt(70f, 0f, 34f), lit, ink);  // its neck
                        TtSheet(TtAt(70f, 0f, 34f), TtAt(70f, 7f * j, 24f), TtAt(104f, 6f * j, 38f), TtAt(102f, 0f, 47f), ink, ink);
                        TtSheet(TtAt(102f, 0f, 48f), TtAt(102f, 8f * j, 38f), TtAt(122f, 6f * j, 38f), TtAt(122f, 0f, 46f), lit, lit);  // its head, crown and beak
                        TtSheet(TtAt(104f, 0f, 53f), TtAt(103f, 7f * j, 46f), TtAt(119f, 5f * j, 45f), TtAt(119f, 0f, 49f), red, red);
                        TtFold(TtAt(121f, 0f, 46f), TtAt(121f, 5f * j, 38f), TtAt(156f, 0f, 34f), Game.TtGold.WithAlpha(al));
                    }
                }
                TtFan(TtAt(8f, 6f * g, 8f), y * (g * Mathf.Cos(flap)) + z * Mathf.Sin(flap), -d, R, -0.5f * spread, 1.42f * spread, al * 0.96f, glow, -1f, true);
            }
        }

        void TtFurrow(float t)
        {
            TtRing(ttO, t - TessenMotion.GcBeat, 130f * ttK, Game.TtWind, 0.4f);
            float a = t - TessenMotion.GcGo;
            if (a < 0f || a > 1.1f)
                return;
            float x = Mathf.Min(TessenMotion.GcAhead(t), TessenMotion.GcFar), f = 1f - Mathf.Clamp01((a - 0.4f) / 0.7f);
            for (int i = -3; i <= 3; i++)
            {
                float w = 1f - Mathf.Abs(i) / 4f;
                Line(TtOn(20f, 9f * i), TtOn(20f + (x - 20f) * (0.75f + 0.25f * w), 22.5f * i), 2f + 4f * w, (i % 2 == 0 ? Game.TtPetal : Game.TtPaper).WithAlpha(0.5f * f));
            }
        }

        // --- Swallow Dance: the way it went hangs in the air; as the fans shut it bursts, and everyone near is cut ------------------

        void TtDancedFloor(TtPress b, float t)
        {
            float shut = TessenMotion.DanceShut(b.N), f = t < shut ? 1f : 1f - (t - shut) / 0.3f;
            for (int i = 0; i <= b.N && f > 0f; i++)
            {
                float a = t - TessenMotion.DanceFrom - TessenMotion.DanceEach * i;
                if (a < 0f)
                    break;
                V2 p = b.Route[i], q = V2.Lerp(p, b.Route[i == b.N ? 0 : i + 1], Mathf.Clamp01(a / TessenMotion.DanceDash));
                Line(p, q, 7f, Game.TtPetal.WithAlpha(0.2f * f));
                Line(p, q, 2f, Game.TtPaper.WithAlpha(0.6f * f));
            }
            TtRing(b.Route[0], t - shut, b.Far, Game.TtPaper, 0.35f);
        }

        void TtDanced(TtPress b, float t, bool glow)
        {
            float shut = t - TessenMotion.DanceShut(b.N);
            for (int i = 0; i <= b.N; i++)
            {
                float a = t - TessenMotion.DanceFrom - TessenMotion.DanceEach * i;
                if (a < 0f)
                    break;
                V2 p = b.Route[i], e = b.Route[i == b.N ? 0 : i + 1], q = V2.Lerp(p, e, TessenPoses.Soft(a / TessenMotion.DanceDash));
                float f = shut < 0f ? 0.45f + 0.55f * Mathf.Clamp01(1f - (a - 0.1f) / 0.25f) : Mathf.Clamp01(1f - shut / 0.16f), wide = shut < 0f ? 1f : 1f + 3f * Mathf.Clamp01(1f - Mathf.Abs(shut - 0.03f) / 0.05f);
                if (f > 0f)
                {
                    EfBegin(V2.Lerp(p, q, 0.5f), 28f);
                    V2 w = (e - p).Normalized().Orthogonal() * 7f;
                    for (int s = 0; s < 2; s++)
                        TtLens(TtUp(p + w * (1f - 2f * s), 24f + 11f * s), TtUp(q + w * (1f - 2f * s), 26f + 11f * s), (glow ? 9f : 4.2f) * f * wide, (s == 0 ? Game.TtPetal : Game.TtPaper).WithAlpha((glow ? 0.35f : 0.85f) * f));
                    EfEnd();
                }
                float c = a - TessenMotion.DanceDash * 0.8f;
                if (i == b.N || c < 0f || c >= 0.3f)
                    continue;
                float u = Mathf.Clamp01(c / 0.24f), k = 1f - u;  // the cut at the end of each dash: round it
                EfBegin(e, 26f);
                EfHoop(e, 26f, 30f + 40f * Game.TtEase(u), (glow ? 12f : 7f) * k, Game.TtPetal.WithAlpha((glow ? 0.3f : 0.75f) * k), 30, i * 1.3f - 5f * u, 4.6f);
                if (!glow)
                    EfHoop(e, 27f, 34f + 40f * Game.TtEase(u), 2.6f * k, Rgba.White.WithAlpha(k), 30, i * 1.3f - 5f * u, 4.2f);
                EfEnd();
                if (!glow)
                    TtBurst(e, c, 7, 56f, 16f, 0.34f, i * 31);
            }
            if (shut < 0f || shut > 0.7f)
                return;
            int n = 0;
            foreach (var e in game.Enemies.Values)
            {
                if (e.Disp.FartherThan(b.Route[0], b.Far + e.Radius))
                    continue;
                float a = shut - 0.012f * Mathf.Min(++n, 16), k = 1f - Mathf.Clamp01(a / 0.26f), g = Game.TtEase(a / 0.06f);
                if (a < 0f)
                    continue;
                if (k > 0f)
                {
                    EfBegin(e.Disp, 28f);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Vector3 m = TtUp(e.Disp, 26f), d = TtWay(32f, 12f * s, 24f * s) * g;
                        TtLens(m - d, m + d, (glow ? 16f : 8f) * k, Game.TtSun.WithAlpha((glow ? 0.45f : 0.85f) * k));
                        if (!glow)
                            TtLens(m - d, m + d, 4f * k, Rgba.White.WithAlpha(k));
                    }
                    EfEnd();
                }
                if (!glow && n <= 14)
                    TtBurst(e.Disp, a, 11, 50f, 44f, 0.55f, n * 17);
            }
        }
    }
}
