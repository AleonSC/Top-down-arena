using UnityEngine;

namespace Arena
{
    /// The Tank Soldier's Barrier in the 3D view (Docs/BarrierRework.md, "Payback"), as its picked clip had it: eight steel plates slam
    /// down round you (BpPlate), light between them (BpField). What they stop heats them, blue, gold, then white, and they rattle
    /// with it (Player.BarrierHeat). Then they blow outward, tumbling, over a struck floor (FxKind.BarrierBlast; BpBlast): the figure does
    /// nothing for it, so you walk and shoot on. The state behind it (the cast, the hits, the plates a boss knocks off) is
    /// BarrierLook.cs's (BulwarkUpdate), which has the flat look too.
    public partial class ArenaApp
    {
        const float BpFist = 0.15f;                      // the fist meets the floor (SdMoves)
        const float BpW = 62f, BpH = 42f, BpFly = 210f, BpFlyTime = 0.42f;
        static readonly Rgba BpCyan = new Rgba(0.36f, 0.82f, 1f), BpGold = new Rgba(1f, 0.74f, 0.22f), BpHot = new Rgba(1f, 0.95f, 0.78f), BpPale = new Rgba(0.84f, 0.88f, 0.94f),
            BpSteel = new Rgba(0.3f, 0.52f, 0.82f), BpDark = new Rgba(0.1f, 0.17f, 0.3f), BpRim = new Rgba(0.76f, 0.88f, 1f);
        static readonly float[] BpX = { -1f, -0.56f, 0.56f, 1f }, BpY = { 0.6f, 1f, 1f, 0.6f };  // its outline: the corners cut

        /// Its middle, the way it faces, its up; `Sag`: how far its ends bend back.
        struct BpPlateAt { public Vector3 C, N, U; public float W, H, A, Heat, Flash, Sag; }

        /// The light in the plates at a heat: blue, gold, white (blue to gold by way of a pale one: mixed straight, it goes green).
        static Rgba BpLamp(float heat) => heat < 0.25f ? BpCyan.Mix(BpPale, Mathf.Clamp01(heat / 0.25f)) : heat < 0.6f ? BpPale.Mix(BpGold, (heat - 0.25f) / 0.35f) : BpGold.Mix(BpHot, Mathf.Clamp01((heat - 0.6f) / 0.4f));

        /// KtTrails: every Barrier up and going off; `glow`: the additive pass.
        void BpDraw(bool glow)
        {
            if (!fxOn)
                return;
            foreach (var p in game.Players.Values)
            {
                BulwarkState st;
                if (bulwark.TryGetValue(p.Id, out st))
                    BpStanding(p, st, glow);
            }
            foreach (var fx in FxOf(FxKind.BarrierBlast))
                BpBlast(fx, glow);
        }

        /// The blast of the Barrier `p` cast `age` s ago, or null.
        Effect BpBlastOf(Player p, float age)
        {
            foreach (var fx in FxOf(FxKind.BarrierBlast))
                if ((int)fx.Pos2.X == p.Id && fx.T < age)
                    return fx;
            return null;
        }

        void BpStanding(Player p, BulwarkState st, bool glow)
        {
            float t = game.AnimT, age = t - st.Cast, gone = 0f;
            bool up = p.BarrierT > 0f;
            if (age < 0f || !up && (st.End < 0f || t - st.End > 0.4f) || BpBlastOf(p, age) != null)
                return;
            if (!up)  // (its blast is a moment behind on a guest's screen: it stands till then. Downed, it just goes)
                gone = Mathf.Clamp01((t - st.End - (p.Downed ? 0f : 0.15f)) / 0.25f);
            V2 o = p.Disp;
            float R = p.BarrierRadius, k = R / Game.BarrierRadius, heat = st.Heat, on = Mathf.Clamp01((age - BpFist) / 0.2f) * (1f - gone);
            bool last = up && p.BarrierT < 0.8f;  // about to go off by itself
            float beat = last ? 0.5f + 0.5f * Mathf.Sin(t * 34f) : 0f, shiver = heat * 0.7f + (last ? 0.9f : 0f);
            if (age > BpFist)
                BpSlam(o, 74f, age - BpFist, p.Id * 31, BpCyan, glow);
            BpField(o, R, heat, on, glow);
            for (int i = 0; i < BulwarkPlates; i++)
            {
                float g = BulwarkCenter(i), off = 0f, lost = st.LostAt[i] == float.PositiveInfinity ? 0f : (t - st.LostAt[i]) / 0.6f;
                if (lost >= 1f)
                    continue;
                float fall = Mathf.Clamp01((age - 0.05f - 0.022f * i) / 0.16f), land = age - 0.21f - 0.022f * i, flash = land > 0f ? Mathf.Max(0f, 1f - land / 0.16f) : 0f;
                if (lost <= 0f)
                    BpFelt(st, i, t, o, ref off, ref flash);
                off += 46f * gone + 90f * BulwarkEase(lost);
                var a = BpOnRing(o, g, R + off, k);
                a.C += new Vector3(shiver * Mathf.Sin(t * 97f + i * 2f), shiver * Mathf.Sin(t * 113f + i * 3f), 92f * (1f - fall * fall));
                BpTurn(ref a, lost * (i % 2 == 0 ? 4f : -4f));
                a.A = Mathf.Clamp01(fall * 5f) * (1f - gone) * (1f - lost * lost);
                a.Heat = heat;
                a.Flash = Mathf.Max(flash, 0.55f * beat);
                BpPlate(a, glow);
            }
            if (up && heat >= 1f)
                BpCharge(o, R, 0.7f, t, glow);  // full: it draws the light in
            oaCol = BpLamp(heat);
            foreach (var h in st.Hits)
            {
                float a = t - h.At;
                if (a < 0f || a > 0.5f)
                    continue;
                V2 at = o + V2.FromAngle(h.Ang) * R;
                EfBegin(at, 24f);
                OaStop(new Vector3(at.X, at.Y, 24f), h.Ang, a, (int)(h.At * 977f), glow);
                EfEnd();
            }
        }

        /// What plate `i` feels: a shot stopped there knocks it in, an enemy bouncing off it shoves it out.
        void BpFelt(BulwarkState st, int i, float t, V2 o, ref float off, ref float flash)
        {
            foreach (var fx in FxOf(FxKind.BarrierPush))
            {
                float u = fx.T / 0.35f;
                if (u >= 1f || fx.Pos2.DistanceTo(o) > 60f || BulwarkNearest(st, (fx.Pos - fx.Pos2).Angle, t) != i)
                    continue;
                off += 10f * Mathf.Sin(MathX.Pi * u);
                flash = Mathf.Max(flash, (1f - u) * (1f - u));
            }
            foreach (var h in st.Hits)
            {
                float u = (t - h.At) / 0.35f;
                if (u < 0f || u >= 1f || BulwarkNearest(st, h.Ang, h.At) != i)
                    continue;
                off -= 8f * (1f - u) * (1f - u);
                flash = Mathf.Max(flash, (1f - u) * (1f - u));
            }
        }

        /// FxKind.BarrierBlast: the plates thrown out, the floor struck under you, a wave as far as it reaches.
        void BpBlast(Effect fx, bool glow)
        {
            float t = fx.T, heat = Mathf.Clamp01(fx.Pos2.Y), warm = 0.4f + 0.6f * heat, go = Mathf.Clamp01(t / BpFlyTime), r0 = fx.Radius - Game.BarrierBlastPast, k = r0 / Game.BarrierRadius;
            V2 o = fx.Pos;
            Rgba col = BpLamp(warm);
            BpSlam(o, (80f + 38f * heat) * k, t, 7, col, glow);
            oaCol = col;
            EfBegin(o, 6f);
            OaWave(o, fx.Radius + 10f, t, glow);
            EfEnd();
            BulwarkState st;
            bulwark.TryGetValue((int)fx.Pos2.X, out st);
            for (int i = 0; i < BulwarkPlates && go < 1f; i++)
            {
                if (st != null && st.LostAt[i] < game.AnimT - t)
                    continue;  // (knocked off before)
                var a = BpOnRing(o, BulwarkCenter(i), r0 + BpFly * BulwarkEase(go), k);
                BpTurn(ref a, go * (i % 2 == 0 ? 5f : -5f));
                a.C += new Vector3(0f, 0f, 26f * Mathf.Sin(MathX.Pi * go));
                a.A = 1f - go * go;
                a.Heat = warm;
                a.Flash = 0.8f * (1f - go);
                BpPlate(a, glow);
            }
            oaCol = BpLamp(Mathf.Max(0.6f, warm));
            foreach (var h in bpStruck)
            {
                float a = t - h.Lag;
                if (h.Owner != (int)fx.Pos2.X || a < 0f || a > 0.6f)
                    continue;
                EfBegin(h.At, 22f);
                OaHit(new Vector3(h.At.X, h.At.Y, 22f), h.Dir, 0.8f + 0.5f * heat, a, (int)(h.At.X * 7f + h.At.Y), glow);
                EfEnd();
            }
        }

        struct BpStruck { public int Owner; public V2 At; public float Dir, Lag; }
        readonly System.Collections.Generic.List<BpStruck> bpStruck = new System.Collections.Generic.List<BpStruck>();  // who the last blasts caught, as this screen saw them

        /// Juice's new-effects pass (ClipEffect): one went off. Who it catches flashes as the wave gets there.
        void BpWentOff(Effect fx)
        {
            int owner = (int)fx.Pos2.X;
            bpStruck.RemoveAll(h => h.Owner == owner);
            foreach (var e in game.Enemies.Values)
            {
                V2 to = e.Disp - fx.Pos;
                float d = to.Length;
                if (d < fx.Radius + e.Radius && bpStruck.Count < 40)
                    bpStruck.Add(new BpStruck { Owner = owner, At = e.Disp - to.Normalized() * 8f, Dir = to.Angle, Lag = 0.12f * d / fx.Radius });
            }
        }

        /// A plate standing on the ring round `o` at angle `g`.
        static BpPlateAt BpOnRing(V2 o, float g, float r, float k)
        {
            Vector3 d = new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0f), up = new Vector3(0f, 0f, 1f);
            float w = BpW * k, h = BpH * Mathf.Min(1.3f, k);
            const float tip = 0.12f;
            return new BpPlateAt { C = new Vector3(o.X, o.Y, 0f) + d * r + up * (4f + h * 0.5f), N = (d + up * tip).normalized, U = (up - d * tip).normalized, W = w, H = h, A = 1f, Sag = Mathf.Min(9f * k, w * w / (8f * Mathf.Max(20f, r))) };
        }

        /// Tumbled over its long edge.
        static void BpTurn(ref BpPlateAt p, float turn)
        {
            if (turn == 0f)
                return;
            Vector3 n = p.N, u = p.U;
            p.N = n * Mathf.Cos(turn) + u * Mathf.Sin(turn);
            p.U = u * Mathf.Cos(turn) - n * Mathf.Sin(turn);
        }

        /// Steel, its corners cut and its ends bent back, a dark panel in each face with two lit chevrons.
        void BpPlate(BpPlateAt p, bool glow)
        {
            if (p.A <= 0.02f)
                return;
            Vector3 c = p.C, side = Vector3.Cross(p.U, p.N).normalized;
            V2 at = new V2(c.x, c.y);
            Rgba lamp = BpLamp(p.Heat);
            float hw = p.W * 0.5f, hh = p.H * 0.5f, z0 = Mathf.Max(3f, c.z);
            const float th = 1.9f;
            if (glow)
            {
                EfBegin(at, z0);
                EfPuff(at, z0, Mathf.Max(hw, hh) * (0.75f + 0.5f * p.Flash), lamp.WithAlpha((0.16f + 0.24f * p.Heat + 0.45f * p.Flash) * p.A));
                EfEnd();
                return;
            }
            float f = Vector3.Dot(p.N, c - pvCam) < 0f ? 1f : -1f;  // the face you see
            Rgba steel = BpSteel.Mix(lamp, 0.35f * p.Heat).Mix(Rgba.White, 0.75f * p.Flash).WithAlpha(p.A), dark = BpDark.Mix(lamp, 0.3f * p.Heat).Mix(Rgba.White, 0.55f * p.Flash).WithAlpha(p.A),
                rim = BpRim.Mix(lamp, 0.6f * p.Heat).WithAlpha(p.A), edge = EfShade(steel, 0.8f).WithAlpha(p.A);
            EfBegin(at, z0);
            EfSolidAt(at);
            Vector3 mid = c - p.N * (p.Sag * 0.4f), behind = c - p.N * (f * 60f);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 3; i++)
                    BpQuad(BpOn(p, side, BpX[i], s * BpY[i], -th), BpOn(p, side, BpX[i + 1], s * BpY[i + 1], -th), BpOn(p, side, BpX[i + 1], s * BpY[i + 1], th), BpOn(p, side, BpX[i], s * BpY[i], th), mid, edge, edge, 0.3f);
                BpQuad(BpOn(p, side, s, -0.6f, -th), BpOn(p, side, s, 0.6f, -th), BpOn(p, side, s, 0.6f, th), BpOn(p, side, s, -0.6f, th), mid, edge, edge, 0.3f);
            }
            for (int pass = 0; pass < 2; pass++)  // the face, then the panel in it
            {
                float k = pass == 0 ? 1f : 0.76f, n = f * (th + 0.5f * pass);
                Rgba hi = pass == 0 ? steel : dark, lo = EfShade(hi, pass == 0 ? 0.78f : 0.7f).WithAlpha(p.A);
                for (int i = 0; i < 3; i++)
                    BpQuad(BpOn(p, side, BpX[i] * k, -BpY[i] * k, n), BpOn(p, side, BpX[i + 1] * k, -BpY[i + 1] * k, n), BpOn(p, side, BpX[i + 1] * k, BpY[i + 1] * k, n), BpOn(p, side, BpX[i] * k, BpY[i] * k, n), behind, lo, hi, 0.45f);
            }
            EfSolidDone();
            float z = f * (th + 0.9f), zr = z * 0.6f, wide = Mathf.Clamp(p.W / 62f, 0.35f, 1.4f);
            Rgba light = lamp.Mix(Rgba.White, 0.25f + 0.6f * p.Flash).WithAlpha(p.A), dim = rim.WithAlpha(0.6f * p.A);
            for (int i = 0; i < 3; i++)
            {
                EfBar(BpOn(p, side, BpX[i], BpY[i], zr), BpOn(p, side, BpX[i + 1], BpY[i + 1], zr), 1.7f * wide, 1.7f * wide, rim, rim);
                EfBar(BpOn(p, side, BpX[i], -BpY[i], zr), BpOn(p, side, BpX[i + 1], -BpY[i + 1], zr), 1.1f * wide, 1.1f * wide, dim, dim);
            }
            for (int s = -1; s <= 1; s += 2)
                EfBar(BpOn(p, side, s, -0.6f, zr), BpOn(p, side, s, 0.6f, zr), 1.5f * wide, 1.5f * wide, rim, rim);
            for (int k = 0; k < 2; k++)
            {
                float y = 0.24f - 0.42f * k;
                Vector3 tip = BpOn(p, side, 0f, y + 0.12f, z);
                EfBar(BpOn(p, side, -0.44f, y - 0.26f, z), tip, 3.4f * wide, 3.4f * wide, light, light);
                EfBar(tip, BpOn(p, side, 0.44f, y - 0.26f, z), 3.4f * wide, 3.4f * wide, light, light);
            }
            EfEnd();
        }

        /// A point of a plate: `x`, `y` across and up it (-1 to 1), `n` out of its face.
        static Vector3 BpOn(BpPlateAt p, Vector3 side, float x, float y, float n)
        {
            Vector3 q = p.C + side * (x * p.W * 0.5f) + p.U * (y * p.H * 0.5f) + p.N * (n - p.Sag * x * x);
            q.z = Mathf.Max(0.6f, q.z);
            return q;
        }

        void BpQuad(Vector3 a, Vector3 b, Vector3 d, Vector3 e, Vector3 from, Rgba lo, Rgba hi, float gloss)
        {
            EfFacet(a, b, d, from, lo, lo, hi, gloss);
            EfFacet(a, d, e, from, lo, hi, hi, gloss);
        }

        /// The light between the plates: a ring on the floor, a low wall of it, a thin dome.
        void BpField(V2 c, float r, float heat, float on, bool glow)
        {
            if (on <= 0f)
                return;
            Rgba col = BpLamp(heat);
            if (glow)
            {
                EfWave(c, r, 26f, col.WithAlpha((0.1f + 0.3f * heat) * on), 40);
                return;
            }
            EfBegin(c);
            EfDown();
            FanGradient(c, r, col.WithAlpha(0.02f * on), col.WithAlpha((0.14f + 0.16f * heat) * on), 48);
            Arc(c, r, 2.2f, col.WithAlpha(0.75f * on), 56);
            EfUp();
            EfEnd();
            EfWave(c, r - 1f, 40f, col.WithAlpha((0.2f + 0.2f * heat) * on), 48, 0f, MathX.Tau, -0.1f);
            EfDome(c, r, r * 0.72f, col.WithAlpha((0.1f + 0.1f * heat) * on));
        }

        /// As hot as it gets: light running in to you.
        void BpCharge(V2 c, float r, float on, float t, bool glow)
        {
            EfBegin(c, 26f);
            if (glow)
                EfPuff(c, 28f, 46f * on, BpGold.WithAlpha(0.35f * on));
            else
                for (int i = 0; i < 16; i++)
                {
                    float u = Mathf.Repeat(EfNoise(i * 5) + t * 2.6f, 1f), l0 = r * (1f - 0.75f * u), l1 = l0 + 15f * on, z = 26f + 22f * EfNoise(i * 7) * (1f - u);
                    V2 d = V2.FromAngle(EfNoise(i * 11) * MathX.Pi + u);
                    EfBar(new Vector3(c.X + d.X * l0, c.Y + d.Y * l0, z), new Vector3(c.X + d.X * l1, c.Y + d.Y * l1, z), 2.6f * on, 0.4f, BpHot.WithAlpha(u * (1f - u) * 3f * on), BpGold.WithAlpha(0f));
                }
            EfEnd();
        }

        /// The floor struck: cracks lit from under, a wave standing on it, slabs and dust.
        void BpSlam(V2 at, float r, float a, int seed, Rgba col, bool glow)
        {
            float u = Mathf.Clamp01(a / 0.36f), grow = KnUp(u), fade = 1f - u, cool = Mathf.Clamp01(1f - (a - 0.5f) / 0.8f);
            if (cool <= 0f)
                return;
            EfBegin(at, 6f);
            if (glow)
            {
                if (u < 1f)
                {
                    EfPuff(at, 6f, r * (0.35f + 0.4f * grow), col.WithAlpha(0.7f * fade * fade));
                    EfWave(at, r * grow, 24f * fade + 4f, col.WithAlpha(0.45f * fade));
                }
                EfEnd();
                return;
            }
            EfDown();
            Circle(at, r * 0.4f * KnUp(a / 0.08f), BkInk.WithAlpha(0.55f * cool), 28);
            for (int i = 0; i < 9; i++)
                BpCrack(at, i * MathX.Tau / 9f + 0.3f * EfNoise(seed + i), r * (0.75f + 0.25f * EfNoise(seed + i * 5)) * KnUp(a / 0.1f), seed + i * 9, a, cool, col);
            EfUp();
            if (u < 1f)
            {
                EfWave(at, r * grow, 26f * fade + 5f, col.WithAlpha(0.9f * fade));
                EfWave(at, r * grow * 0.97f, 11f * fade + 3f, OaPale.WithAlpha(fade));
            }
            float v = a / 0.75f;
            for (int i = 0; i < 10 && v < 1f; i++)
            {
                float g = i * MathX.Tau / 10f + 0.4f * EfNoise(seed + i * 5);
                EfPuff(at + V2.FromAngle(g) * (r * (0.35f + 0.6f * KnUp(v))), 5f + 13f * v, r * (0.12f + 0.13f * v), new Rgba(0.55f, 0.57f, 0.64f, 0.28f * (1f - v)));
            }
            for (int i = 0; i < 12 && a < 0.7f; i++)
            {
                float g = i * MathX.Tau / 12f + 0.4f * EfNoise(seed + i * 7), sp = 0.75f + 0.35f * EfNoise(seed + i * 11), z = (150f * a - 330f * a * a) * (0.8f + 0.35f * EfNoise(seed + i * 17)) * Mathf.Min(1.3f, r / 80f);
                if (z < 0f)
                    continue;
                EfUp(z + 3f);
                EfRock(at + V2.FromAngle(g) * (r * (0.2f + 1.3f * a) * sp), 2.6f + 1.8f * sp, seed + i, new Rgba(0.09f, 0.1f, 0.14f), new Rgba(0.27f, 0.29f, 0.36f), new Rgba(0.56f, 0.6f, 0.7f), col.WithAlpha(0.6f), 1f);
            }
            EfEnd();
        }

        void BpCrack(V2 at, float g, float len, int seed, float a, float cool, Rgba col)
        {
            V2 was = at;
            for (int k = 1; k <= 4; k++)
            {
                V2 q = at + V2.FromAngle(g + 0.16f * EfNoise(seed + k)) * (len * k / 4f);
                float w = 4.4f * (1f - 0.2f * k);
                Line(was, q, w, BkInk.WithAlpha(0.85f * cool));
                if (a < 0.5f)
                    Line(was, q, w * 0.4f, col.WithAlpha(1f - a / 0.5f));
                was = q;
            }
        }
    }
}
