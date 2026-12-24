using System;
using UnityEngine;

namespace Arena
{
    /// MOCKUP (Tools/Preview only, HAMLOOK=<0-3>, ShotHammerSlam.cs): four looks for the Warhammer's slam to pick from, drawn with the
    /// game's own primitives in place of the Quake look (MeleeLooks.cs: DrawHammerSlamE, DrawHammerFloor and HammerAt ask hammerMock).
    /// Timing, the circle and the damage are today's; every look also gets the same heavier swing: a filled smear behind the head, a
    /// bevelled head, and a squash as it lands.
    ///   0 Faultline: the floor breaks into slabs that heave up round a crater, warm light through the gaps, rocks and soft dust.
    ///   1 Grid Break: the arena's own floor tiles pop up in a wave, lit in your colour; the smashed middle re-forms after.
    ///   2 Shockfront: one hard black-and-white impact frame, two crescent shock rings and speed wedges, a clean dent.
    ///   3 Knight's Seal: a gold crest stamped into the floor exactly the size of the hit, burning away round its edge.
    public partial class ArenaApp
    {
        internal static int hammerMock = -1;  // Tools/Preview only

        // Today your own slam's hit pause starts as you let go, on the raised hammer, and the 0.08 s swing plays unseen under it. In
        // the mock the pause and the kick wait for the hammer to land, so the swing shows and the impact is the frame that holds.
        Effect hmSwing, hmHeld;
        bool HmSwinging => hmSwing != null && hmSwing.T < HammerSwingTime;

        static float HmHoldTime(float power) => 0.045f + 0.04f * power;

        void HmLand()
        {
            if (hmSwing == null || hmSwing.T < HammerSwingTime)
                return;
            float power = Mathf.Clamp01((hmSwing.Color.A - 0.2f) / 0.8f);
            hmHeld = hmSwing;
            hmSwing = null;
            holdGap = 0f;
            Hold(HmHoldTime(power));
            Shake(0.14f + 0.34f * power);
        }

        /// The impact's own clock: it waits out your pause, so nothing plays unseen under it.
        float HmClock(Effect fx, float after, float power)
        {
            float h = HmHoldTime(power);
            return fx != hmHeld || after < 0.017f ? after : Mathf.Max(0.017f, after - h);
        }

        float hmPunch;  // the head's squash as it lands (0-1), set by HmSlam for HmHead

        static readonly Rgba HmWarm = new Rgba(1f, 0.72f, 0.36f), HmGold = new Rgba(1f, 0.8f, 0.36f), HmInk = new Rgba(0.03f, 0.035f, 0.055f);

        Rgba HmTrim(Rgba role) => hammerMock == 1 ? role : hammerMock == 3 ? HmGold : hammerMock == 2 ? new Rgba(1f, 0.93f, 0.78f) : new Rgba(0.78f, 0.62f, 0.3f);

        static float HmHash(int seed, int k) => Hash01(seed, k);

        static float HmPop(float t, float rate) => t <= 0f ? 0f : 1f - Mathf.Exp(-t * rate) * Mathf.Cos(t * rate * 0.55f);  // up past 1, then settling on it

        // --- The hammer ---------------------------------------------------------------------------------------------

        /// The head: a bevelled block with flared striking faces, a collar and a trim in the look's colour.
        void HmHead(V2 head, V2 dir, V2 side, float sc, float twist, float alpha, Rgba role)
        {
            float px = 1f + 0.32f * hmPunch, py = 1f - 0.16f * hmPunch;
            V2 X = dir * (sc * 1.02f * px), Y = side * (sc * 1.02f * twist * py);
            float lit = dir.X * -0.4f + dir.Y * -0.9f > 0f ? 1f : -1f;
            bool dark = hammerMock == 1;
            Rgba ink = HmInk.WithAlpha(alpha);
            Rgba low = (dark ? new Rgba(0.13f, 0.16f, 0.23f) : hammerMock == 0 ? new Rgba(0.3f, 0.29f, 0.28f) : new Rgba(0.36f, 0.4f, 0.48f)).WithAlpha(alpha);
            Rgba mid = (dark ? new Rgba(0.2f, 0.25f, 0.35f) : hammerMock == 0 ? new Rgba(0.45f, 0.43f, 0.41f) : new Rgba(0.56f, 0.61f, 0.7f)).WithAlpha(alpha);
            Rgba top = (dark ? new Rgba(0.32f, 0.39f, 0.52f) : hammerMock == 0 ? new Rgba(0.68f, 0.65f, 0.6f) : new Rgba(0.86f, 0.9f, 0.96f)).WithAlpha(alpha);
            Rgba trim = HmTrim(role).WithAlpha(alpha);
            HmBox(head, X, Y, 11f, 14.5f, ink);
            for (int s = -1; s <= 1; s += 2)
                HmTrap(head, X, Y, 10f, 11f * s, 14f, 21f * s, ink);
            HmBox(head, X, Y, 9.2f, 13f, mid);
            HmQuad(head, X, Y, lit * 9.2f, -13f, lit * 3.2f, -13f, lit * 3.2f, 13f, lit * 9.2f, 13f, top);
            HmQuad(head, X, Y, -lit * 9.2f, -13f, -lit * 4.4f, -13f, -lit * 4.4f, 13f, -lit * 9.2f, 13f, low);
            for (int s = -1; s <= 1; s += 2)  // the flared faces
            {
                HmTrap(head, X, Y, 8.8f, 11.4f * s, 12.4f, 17f * s, mid);
                HmQuad(head, X, Y, lit * 8.8f, 11.4f * s, lit * 3f, 11.4f * s, lit * 4f, 17f * s, lit * 12.4f, 17f * s, top);
                HmTrap(head, X, Y, 12.4f, 17f * s, 12.4f, 19.6f * s, trim);
            }
            HmQuad(head, X, Y, -9.2f, -3.4f, 9.2f, -3.4f, 9.2f, 3.4f, -9.2f, 3.4f, ink);  // the collar
            HmQuad(head, X, Y, -9.2f, -2.2f, 9.2f, -2.2f, 9.2f, 2.2f, -9.2f, 2.2f, trim);
            if (hammerMock == 3)  // a cross on it
            {
                HmQuad(head, X, Y, -6f, -1.6f, 6f, -1.6f, 6f, 1.6f, -6f, 1.6f, Rgba.White.WithAlpha(alpha));
                HmQuad(head, X, Y, -1.6f, -7.5f, 1.6f, -7.5f, 1.6f, 7.5f, -1.6f, 7.5f, trim);
            }
            else if (hammerMock == 1)  // lit seams
                for (int s = -1; s <= 1; s += 2)
                    HmQuad(head, X, Y, -9.2f, 8f * s, 9.2f, 8f * s, 9.2f, 9.4f * s, -9.2f, 9.4f * s, role.Mix(Rgba.White, 0.35f).WithAlpha(alpha));
            else
                for (int s = -1; s <= 1; s += 2)
                    Circle(head + Y * (7.6f * s), 1.5f * sc, ink, 8);
        }

        void HmQuad(V2 o, V2 X, V2 Y, float ax, float ay, float bx, float by, float cx, float cy, float dx, float dy, Rgba c)
        {
            SetColor(c);
            Quad(o + X * ax + Y * ay, o + X * bx + Y * by, o + X * cx + Y * cy, o + X * dx + Y * dy);
        }

        void HmBox(V2 o, V2 X, V2 Y, float hx, float hy, Rgba c) => HmQuad(o, X, Y, -hx, -hy, hx, -hy, hx, hy, -hx, hy, c);

        void HmTrap(V2 o, V2 X, V2 Y, float hx0, float y0, float hx1, float y1, Rgba c) => HmQuad(o, X, Y, -hx0, y0, hx0, y0, hx1, y1, -hx1, y1, c);

        /// The whole slam: the swing, then the impact's light (`light`) or what flies over the enemies and the hammer itself.
        void HmSlam(Effect fx, MeleeSeen seen, V2 o, float aim, float d, float R, float power01, float T, int seed, bool light, V2 c)
        {
            bool aftershock = d > Game.HammerCentre(seen.BaseReach) + 1f;
            float power = Mathf.Clamp01((power01 - 0.2f) / 0.8f), pw = 0.45f + 0.55f * power, after = aftershock ? T : T - HammerSwingTime;
            Rgba arm = ArmColor(seen.Owner), role = arm.A > 0f ? arm : new Rgba(0.42f, 0.64f, 1f);
            hmPunch = 0f;
            if (after < 0f)
            {
                float f = T / HammerSwingTime;
                HmSmear(o, aim, d, f, light, role);
                if (!light)
                    HammerPose(o, aim, d, f, 1f, false, 0f, true, arm);
                return;
            }
            float real = after;
            after = HmClock(fx, after, power);
            if (light)
            {
                if (after < 0.07f && !aftershock)
                    HmSmear(o, aim, d, 1f, true, role, 1f - after / 0.07f);
                HmLight(c, R, pw, power, after, seed, aim, role);
                HammerStunStars(c, R, power, after);
                return;
            }
            if (after < 0.05f && !aftershock)
                HmSmear(o, aim, d, 1f, false, role, 1f - after / 0.05f);
            if (hammerMock == 2)
            {
                // The impact frame: white spikes round a black star, then the reverse, then gone.
                if (after < 0.045f)
                {
                    HmStar(c, R * 0.44f, R * 1.35f * pw, 13, aim, seed, Rgba.White);
                    HmStar(c, R * 0.24f, R * 0.78f * pw, 13, aim, seed, HmInk);
                }
                else if (after < 0.08f)
                {
                    HmStar(c, R * 0.34f, R * 1.15f * pw, 13, aim + 0.24f, seed + 5, HmInk.WithAlpha(0.9f));
                    HmStar(c, R * 0.16f, R * 0.7f * pw, 13, aim + 0.24f, seed + 5, Rgba.White);
                }
            }
            Player owner;
            bool charging = game.Players.TryGetValue(seen.Owner, out owner) && owner.DrawT > 0f;
            if (!aftershock && !charging && real < HammerReturn)
            {
                // Driven in, a small rebound, then drawn back up and settled into the held pose, as today.
                float s = real < 0.26f ? 2f - 0.025f * Mathf.Sin(Mathf.Clamp01((real - 0.06f) / 0.14f) * MathX.Pi)
                    : real < 0.6f ? Mathf.Lerp(2f, 1f, HamEio((real - 0.26f) / 0.34f)) : Mathf.Lerp(1f, 0.3f, EaseOut3((real - 0.6f) / (HammerReturn - 0.6f)));
                if (owner != null)
                {
                    hammerS[owner.Id] = s;
                    hammerSAt[owner.Id] = Time.time;
                }
                hmPunch = Mathf.Clamp01(1f - after / 0.11f);
                HammerPose(o, aim, d, HammerF(s), 1f, false, 0f, true, arm);
                hmPunch = 0f;
            }
            HmOver(c, R, pw, power, after, seed, aim, role);
        }

        /// A filled crescent behind the head, thin at its tail and as wide as the head at its front.
        void HmSmear(V2 o, float aim, float d, float f, bool light, Rgba role, float fade = 1f)
        {
            const int n = 18;
            float t0 = Mathf.Max(0f, f - 0.62f);
            Rgba col = hammerMock == 1 ? role.Mix(Rgba.White, 0.35f) : hammerMock == 3 ? HmGold : hammerMock == 2 ? Rgba.White : HammerDust;
            V2 pa = V2.Zero, pb = V2.Zero, pm = V2.Zero;
            for (int i = 0; i <= n; i++)
            {
                float k = (float)i / n, fi = t0 + (f - t0) * k, a, h, r;
                HammerArc(aim, d, fi, out a, out h, out r);
                V2 dir = V2.FromAngle(a), m = o + dir * r + new V2(0f, -26f * h);
                float w = 17f * (1f + 0.55f * h) * k;
                V2 x = m + dir * w, y = m - dir * (w * 0.75f);
                if (i > 0)
                {
                    float k0 = (float)(i - 1) / n, a0 = (light ? 0.5f : 0.4f) * k0 * k0 * fade, a1 = (light ? 0.5f : 0.4f) * k * k * fade;
                    VTri(pa, col.WithAlpha(a0 * (light ? 0.4f : 1f)), x, col.WithAlpha(a1 * (light ? 0.4f : 1f)), m, col.WithAlpha(a1));
                    VTri(pa, col.WithAlpha(a0 * (light ? 0.4f : 1f)), m, col.WithAlpha(a1), pm, col.WithAlpha(a0));
                    VTri(pm, col.WithAlpha(a0), m, col.WithAlpha(a1), y, col.WithAlpha(0f));
                    VTri(pm, col.WithAlpha(a0), y, col.WithAlpha(0f), pb, col.WithAlpha(0f));
                    if (light)
                        Line(pa, x, 2.2f, Rgba.White.WithAlpha(0.8f * k * k * fade));  // the hard outer edge
                }
                pa = x; pb = y; pm = m;
            }
        }

        // --- Shared pieces ------------------------------------------------------------------------------------------

        /// A jagged crack that tapers to a point, with a lit lower lip.
        void HmCrack(V2 from, float ang, float len, float width, int seed, Rgba col, Rgba lip)
        {
            const int steps = 5;
            V2 prev = from;
            float a = ang;
            for (int i = 1; i <= steps; i++)
            {
                a = ang + (HmHash(seed, i) - 0.5f) * 0.9f;
                V2 next = prev + V2.FromAngle(a) * (len / steps);
                V2 n = V2.FromAngle(a).Orthogonal();
                float w0 = width * (1f - (float)(i - 1) / steps) * 0.5f, w1 = width * (1f - (float)i / steps) * 0.5f;
                if (lip.A > 0f)
                    Line(prev + new V2(1.2f, 1.6f), next + new V2(1.2f, 1.6f), 1f, lip);
                SetColor(col);
                Quad(prev + n * w0, next + n * w1, next - n * w1, prev - n * w0);
                prev = next;
            }
        }

        /// A soft round puff: thick in the middle, nothing at its rim.
        void HmPuff(V2 at, float r, Rgba col, float a)
        {
            if (a > 0.01f)
                FanGradient(at, r, col.WithAlpha(a), col.WithAlpha(0f), 12);
        }

        /// Dust thrown out low along the floor in a ring, each puff trailing two smaller ones.
        void HmDust(V2 c, float R, float pw, float after, int seed, Rgba col, int count, float life, float strength)
        {
            for (int i = 0; i < count; i++)
            {
                float k = (after - 0.03f * HmHash(seed, i + 90)) / (life * (0.75f + 0.5f * HmHash(seed, i + 60)));
                if (k <= 0f || k >= 1f)
                    continue;
                float an = (i + HmHash(seed, i)) / count * MathX.Tau, e = EaseOut3(k);
                for (int j = 0; j < 3; j++)
                {
                    float rr = R * (0.5f + (0.72f - 0.2f * j) * e * (0.75f + 0.4f * HmHash(seed, i + 30)));
                    V2 at = c + new V2(Mathf.Cos(an + 0.09f * j) * rr, Mathf.Sin(an + 0.09f * j) * rr * 0.92f - k * (12f + 6f * j));
                    HmPuff(at, (10f + 24f * e) * (1f - 0.22f * j) * (0.6f + 0.4f * pw), col, strength * (1f - k) * (1f - k * 0.4f) * (0.5f + 0.5f * pw));
                }
            }
        }

        /// Rocks thrown up over the enemies: tumbling five-sided chunks with a lit half and a shadow on the floor.
        void HmRocks(V2 c, float R, float pw, float after, int seed, int count, Rgba lit, Rgba dark, bool cubes)
        {
            for (int i = 0; i < count; i++)
            {
                float age = after - 0.015f * HmHash(seed, i + 120), up = (150f + 170f * HmHash(seed, i + 140)) * pw, g = 620f, land = 2f * up / g;
                if (age < 0.017f || age > land + 0.45f)
                    continue;
                float fl = Mathf.Min(age, land), z = Mathf.Max(0f, up * fl - 0.5f * g * fl * fl), an = (i + HmHash(seed, i + 160)) / count * MathX.Tau;
                float v = R * (0.9f + 1.5f * HmHash(seed, i + 180)) * (0.7f + 0.3f * pw), al = 1f - Mathf.Clamp01((age - land - 0.15f) / 0.3f);
                V2 at = c + new V2(Mathf.Cos(an), Mathf.Sin(an) * 0.85f) * (R * 0.3f + v * fl);
                float s = (3f + 5f * HmHash(seed, i + 200) * HmHash(seed, i + 210)) * (1f + z / 160f), rot = an * 3f + fl * (6f + 8f * HmHash(seed, i + 220));
                Circle(at + new V2(0f, 3f), s * (1f - 0.35f * Mathf.Clamp01(z / 60f)), new Rgba(0f, 0f, 0f, 0.38f * al), 8);
                V2 p = at + new V2(0f, -z);
                int sides = cubes ? 4 : 5;
                V2 prev = p + V2.FromAngle(rot) * s;
                for (int j = 1; j <= sides; j++)
                {
                    float w = cubes ? 1f : 0.75f + 0.45f * HmHash(seed, i * 7 + j % sides);
                    V2 d = V2.FromAngle(rot + MathX.Tau * j / sides), next = p + d * (j == sides ? s : s * w), md = (prev + next) * 0.5f - p;
                    float l = Mathf.Clamp01(0.5f - (md.Y * 0.9f + md.X * 0.4f) / (s * 1.6f));
                    SetColor(dark.Mix(lit, l).WithAlpha(al));
                    Tri(p, prev, next);
                    prev = next;
                }
            }
        }

        /// A star of uneven spikes round `c` (the impact frame's flash).
        void HmStar(V2 c, float r0, float r1, int spikes, float rot, int seed, Rgba col)
        {
            SetColor(col);
            for (int i = 0; i < spikes; i++)
            {
                float a = rot + (i + 0.35f * (HmHash(seed, i + 300) - 0.5f)) * MathX.Tau / spikes, len = r1 * (0.62f + 0.55f * HmHash(seed, i + 320));
                V2 l = c + V2.FromAngle(rot + (i - 0.5f) * MathX.Tau / spikes) * r0, rr = c + V2.FromAngle(rot + (i + 0.5f) * MathX.Tau / spikes) * r0;
                Tri(l, c + V2.FromAngle(a) * len, rr);
                Tri(c, l, rr);
            }
        }

        /// A shock ring: clear inside, brightest at a hard front edge. `bias` makes it thicker along `aim`.
        void HmWave(V2 c, float r, float w, Rgba col, float a, float aim, float bias, int segs = 44)
        {
            if (a <= 0.01f)
                return;
            V2 d0 = V2.FromAngle(aim);
            float w0 = w * (1f + bias), a0 = a;
            for (int i = 1; i <= segs; i++)
            {
                float t = MathX.Tau * i / segs, q = 0.5f + 0.5f * Mathf.Cos(t);
                V2 d1 = V2.FromAngle(aim + t);
                float w1 = w * (1f - bias * 0.75f + bias * 1.75f * q), a1 = a * (1f - bias * 0.6f * (1f - q));
                VTri(c + d0 * Mathf.Max(0f, r - w0), col.WithAlpha(0f), c + d0 * r, col.WithAlpha(a0), c + d1 * r, col.WithAlpha(a1));
                VTri(c + d0 * Mathf.Max(0f, r - w0), col.WithAlpha(0f), c + d1 * r, col.WithAlpha(a1), c + d1 * Mathf.Max(0f, r - w1), col.WithAlpha(0f));
                d0 = d1; w0 = w1; a0 = a1;
            }
        }

        // --- The floor, under the enemies ---------------------------------------------------------------------------

        void HmFloor(Effect fx, V2 c, float R, float power, float after, int seed, float aim, int ownerId)
        {
            after = HmClock(fx, after, power);
            float pw = 0.45f + 0.55f * power;
            Rgba arm = ArmColor(ownerId), role = arm.A > 0f ? arm : new Rgba(0.42f, 0.64f, 1f);
            if (hammerMock == 0) HmFaultFloor(c, R, pw, after, seed);
            else if (hammerMock == 1) HmGridFloor(c, R, pw, after, seed, role);
            else if (hammerMock == 2) HmShockFloor(c, R, pw, after, seed, aim);
            else HmSealFloor(c, R, pw, after, seed, aim);
        }

        void HmFaultFloor(V2 c, float R, float pw, float after, int seed)
        {
            float stay = 1f - Mathf.Clamp01((after - 1.25f) / 0.9f), open = EaseOut3(Mathf.Clamp01(after / 0.09f));
            if (stay > 0f)
            {
                FanGradient(c, R * 1.18f, new Rgba(0f, 0f, 0f, 0.62f * stay), new Rgba(0f, 0f, 0f, 0f), 32);
                int cracks = 7 + Mathf.RoundToInt(5f * pw);
                for (int i = 0; i < cracks; i++)
                {
                    float a = (i + 0.7f * HmHash(seed, i)) / cracks * MathX.Tau, len = R * (0.3f + 0.42f * HmHash(seed, i + 15)) * pw * open;
                    HmCrack(c + V2.FromAngle(a) * (R * 0.72f), a, len, 6.5f * pw, seed + i * 31, new Rgba(0.015f, 0.015f, 0.025f, 0.95f * stay), new Rgba(0.62f, 0.62f, 0.68f, 0.28f * stay));
                }
                Circle(c, R * 0.86f * open, new Rgba(0.02f, 0.02f, 0.03f, 0.92f * stay), 32);  // what the slabs stand over
                float heat = Mathf.Clamp01(1f - after / 0.75f);
                if (heat > 0f)
                    FanGradient(c, R * 0.9f * open, Rgba.White.Mix(HmWarm, Mathf.Clamp01(after / 0.12f)).WithAlpha(0.95f * heat), HmWarm.WithAlpha(0.15f * heat), 32);
                // Two rings of slabs: the inner ones driven down, the outer ones thrown up on their outside edge.
                int nOut = 11, nIn = 7;
                for (int ring = 1; ring >= 0; ring--)
                {
                    int n = ring == 1 ? nOut : nIn;
                    float r0 = ring == 1 ? 0.5f : 0.13f, r1 = ring == 1 ? 0.9f : 0.46f;
                    for (int i = 0; i < n; i++)
                    {
                        // (drawn from the top of the circle down, so nearer slabs cover farther ones)
                        int q = i % 2 == 0 ? i / 2 : n - 1 - i / 2;
                        float a0 = -MathX.Pi / 2f + (q + 0.5f * (HmHash(seed + ring, q) - 0.5f)) * MathX.Tau / n, a1 = -MathX.Pi / 2f + (q + 1f + 0.5f * (HmHash(seed + ring, (q + 1) % n) - 0.5f)) * MathX.Tau / n;
                        float am = (a0 + a1) * 0.5f, gap = 0.035f + 0.02f * ring, jag = 0.9f + 0.2f * HmHash(seed, q + 40 + ring * 20);
                        float rise = HmPop(after - 0.02f - 0.05f * HmHash(seed, q + 55), 26f) * (0.65f + 0.5f * HmHash(seed, q + 70)) * pw;
                        rise *= 1f - 0.75f * Mathf.Clamp01((after - 0.35f) / 1.2f);
                        V2 om = V2.FromAngle(am);
                        V2 lift = ring == 1 ? om * (7f * rise) + new V2(0f, -17f * rise) : new V2(0f, 3f * rise);
                        V2 i0 = c + V2.FromAngle(a0 + gap * 1.6f) * (R * r0), i1 = c + V2.FromAngle(a1 - gap * 1.6f) * (R * r0);
                        V2 g0 = c + V2.FromAngle(a0 + gap) * (R * r1 * jag), gm = c + om * (R * r1 * (jag + 0.07f)), g1 = c + V2.FromAngle(a1 - gap) * (R * r1 * (1.8f - jag));
                        V2 o0 = g0 + lift, omid = gm + lift, o1 = g1 + lift;
                        if (ring == 1)
                        {
                            SetColor(new Rgba(0f, 0f, 0f, 0.4f * stay));  // its shadow
                            Quad(g0 + om * (5f * rise) + new V2(0f, 5f), gm + om * (5f * rise) + new V2(0f, 6f), g1 + om * (5f * rise) + new V2(0f, 5f), i1);
                            SetColor(new Rgba(0.1f, 0.1f, 0.13f, stay));  // the broken outside edge
                            Quad(g0, gm, omid, o0);
                            Quad(gm, g1, o1, omid);
                        }
                        float l = Mathf.Clamp01(0.45f + 0.5f * (om.X * 0.45f + om.Y * 0.85f));  // tipped toward the middle: the near ones catch the light
                        Rgba face = new Rgba(0.15f, 0.16f, 0.21f).Mix(new Rgba(0.52f, 0.52f, 0.57f), l * (ring == 1 ? 1f : 0.55f)).WithAlpha(stay), inner = face.Mix(HmWarm, 0.45f * heat);
                        VTri(i0, inner, o0, face, omid, face);
                        VTri(i0, inner, omid, face, i1, inner);
                        VTri(i1, inner, omid, face, o1, face);
                        if (ring == 1)
                        {
                            Rgba edge = new Rgba(0.84f, 0.82f, 0.8f, (0.35f + 0.5f * l) * stay);
                            Line(o0, omid, 1.6f, edge);
                            Line(omid, o1, 1.6f, edge);
                        }
                        V2 mid = (i0 + i1 + omid) / 3f;  // a hairline across every third slab
                        if (q % 3 == 1) Line(mid + om.Orthogonal() * (R * 0.07f), mid + om * (R * 0.16f), 1.2f, new Rgba(0.04f, 0.04f, 0.06f, 0.6f * stay));
                    }
                }
            }
            HmDust(c, R, pw, after, seed, new Rgba(0.66f, 0.63f, 0.6f), 12, 0.95f, 0.26f);
        }

        void HmGridFloor(V2 c, float R, float pw, float after, int seed, Rgba role)
        {
            const float S = 25f;  // half a floor square, on the world's own grid
            float end = 1f - Mathf.Clamp01((after - 1.75f) / 0.4f);
            Rgba neon = role.Mix(Rgba.White, 0.25f);
            FanGradient(c, R * 1.1f, new Rgba(0f, 0f, 0f, 0.45f * end), new Rgba(0f, 0f, 0f, 0f), 28);
            // The hit's light running out along the grid lines, past the circle and gone.
            float front = R * (0.4f + 1.9f * EaseOut3(Mathf.Clamp01(after / 0.42f)));
            float run = 1f - Mathf.Clamp01(after / 0.42f);
            int x0 = Mathf.FloorToInt((c.X - R * 2.4f) / S), x1 = Mathf.CeilToInt((c.X + R * 2.4f) / S), y0 = Mathf.FloorToInt((c.Y - R * 2.4f) / S), y1 = Mathf.CeilToInt((c.Y + R * 2.4f) / S);
            if (run > 0f)
                for (int ix = x0; ix <= x1; ix++)
                    for (int iy = y0; iy <= y1; iy++)
                    {
                        V2 p = new V2(ix * S, iy * S);
                        float k = 1f - Mathf.Abs((p + new V2(S / 2f, S / 2f)).DistanceTo(c) - front) / 34f;
                        if (k <= 0f)
                            continue;
                        Rgba lc = neon.WithAlpha(0.85f * k * run * pw);
                        if (iy % 2 == 0) Line(p, p + new V2(S, 0f), 2f, lc);
                        if (ix % 2 == 0) Line(p, p + new V2(0f, S), 2f, lc);
                    }
            for (int iy = y0; iy <= y1; iy++)
                for (int ix = x0; ix <= x1; ix++)
                {
                    V2 m = new V2((ix + 0.5f) * S, (iy + 0.5f) * S);
                    float dist = m.DistanceTo(c), q = dist / R;
                    if (q > 1.02f)
                        continue;
                    int id = seed + ix * 131 + iy * 717;
                    float age = after - 0.11f * q;
                    if (age < 0f)
                        continue;
                    bool smashed = q < 0.3f + 0.28f * pw * HmHash(id, 1);
                    float hi = (30f * (1f - 0.55f * q) + 8f * HmHash(id, 2)) * pw, air = 0.3f + 0.12f * (1f - q);
                    float z = age < air ? hi * Mathf.Sin(age / air * MathX.Pi) : age < air + 0.14f ? hi * 0.2f * Mathf.Sin((age - air) / 0.14f * MathX.Pi) : 0f;
                    float turn = (HmHash(id, 3) - 0.5f) * 1.1f * Mathf.Clamp01(z / 20f), glow = Mathf.Clamp01(1f - (age - air) / 1.1f), blink = age > air + 0.5f && HmHash(id, (int)(after * 22f)) < 0.3f ? 0.35f : 1f;
                    float hs = S / 2f - 0.8f;
                    // the hole it left, lit from below
                    Rgba hole = new Rgba(0.01f, 0.015f, 0.03f, 0.96f * end);
                    SetColor(hole);
                    Quad(m + new V2(-hs, -hs), m + new V2(hs, -hs), m + new V2(hs, hs), m + new V2(-hs, hs));
                    float lit = Mathf.Clamp01(1f - age / 0.55f);
                    if (lit > 0f)
                        FanGradient(m, hs, neon.Mix(Rgba.White, lit).WithAlpha(0.9f * lit), role.WithAlpha(0.25f * lit), 4, MathX.Pi / 4f);
                    if (smashed)
                    {
                        // broken to pieces: it re-forms from scan lines before the light goes out
                        float back = Mathf.Clamp01((after - 0.95f - 0.35f * HmHash(id, 4)) / 0.35f);
                        if (back <= 0f)
                        {
                            for (int j = 0; j < 3; j++)
                                Line(m + new V2(-hs, -hs + 5f + 7f * j), m + new V2(hs, -hs + 5f + 7f * j), 1f, role.WithAlpha(0.28f * end));
                            continue;
                        }
                        float yb = Mathf.Lerp(hs, -hs, back);
                        SetColor(new Rgba(0.1f, 0.14f, 0.23f, end));
                        Quad(m + new V2(-hs, yb), m + new V2(hs, yb), m + new V2(hs, hs), m + new V2(-hs, hs));
                        if (back < 1f)
                            Line(m + new V2(-hs, yb), m + new V2(hs, yb), 2f, Rgba.White.WithAlpha(0.9f));
                        HmFrame(m, V2.FromAngle(0f) * hs, V2.FromAngle(MathX.Pi / 2f) * hs, 1.2f, neon.WithAlpha(0.6f * end * back));
                        continue;
                    }
                    float grow = 1f + z / 130f;
                    V2 X = V2.FromAngle(turn) * (hs * grow), Y = V2.FromAngle(turn + MathX.Pi / 2f) * (hs * grow * (1f - 0.25f * Mathf.Abs(turn))), t = m + new V2(0f, -z);
                    if (z > 1f)
                    {
                        V2 th = new V2(0f, 6f);  // its thickness, below the face
                        SetColor(role.Darkened(0.62f).WithAlpha(end));
                        Quad(t - X + Y, t + X + Y, t + X + Y + th, t - X + Y + th);
                        if (turn > 0f) Quad(t - X - Y, t - X + Y, t - X + Y + th, t - X - Y + th);
                        else Quad(t + X - Y, t + X + Y, t + X + Y + th, t + X - Y + th);
                    }
                    float hot = Mathf.Clamp01(1f - age / 0.13f);
                    SetColor(new Rgba(0.09f, 0.125f, 0.21f).Mix(new Rgba(0.2f, 0.29f, 0.48f), Mathf.Clamp01(z / 22f)).Mix(neon, 0.4f * hot).WithAlpha(end));
                    Quad(t - X - Y, t + X - Y, t + X + Y, t - X + Y);
                    HmFrame(t, X, Y, 1.2f + 1.2f * Mathf.Clamp01(z / 14f), neon.Mix(Rgba.White, hot).WithAlpha((0.15f + 0.85f * glow) * blink * end));
                }
        }

        void HmFrame(V2 c, V2 X, V2 Y, float w, Rgba col)
        {
            Line(c - X - Y, c + X - Y, w, col);
            Line(c + X - Y, c + X + Y, w, col);
            Line(c + X + Y, c - X + Y, w, col);
            Line(c - X + Y, c - X - Y, w, col);
        }

        void HmShockFloor(V2 c, float R, float pw, float after, int seed, float aim)
        {
            float stay = 1f - Mathf.Clamp01((after - 0.7f) / 0.8f), open = EaseOut3(Mathf.Clamp01(after / 0.08f));
            if (stay > 0f)
            {
                // A pressed dent: dark on the lit side, a bright lip on the far one, and gouges driven outward.
                FanGradient(c, R * 0.98f, new Rgba(0f, 0f, 0f, 0.7f * stay * pw), new Rgba(0f, 0f, 0f, 0f), 36);
                Circle(c, R * 0.36f * open, new Rgba(0.02f, 0.022f, 0.035f, 0.85f * stay), 28);
                Arc(c, R * 0.36f * open, 2.4f, new Rgba(0.85f, 0.87f, 0.95f, 0.6f * stay), 24, 0.1f, 2.4f);
                Arc(c, R * 0.36f * open, 2.4f, new Rgba(0f, 0f, 0f, 0.6f * stay), 24, MathX.Pi + 0.1f, 2.4f);
                int n = 16;
                for (int i = 0; i < n; i++)
                {
                    float a = aim + (i + 0.6f * (HmHash(seed, i) - 0.5f)) / n * MathX.Tau, l = (0.55f + 0.4f * HmHash(seed, i + 20)) * open;
                    V2 d = V2.FromAngle(a), s = d.Orthogonal();
                    V2 b = c + d * (R * 0.4f), tip = c + d * (R * (0.4f + l * 0.58f));
                    float w = (2f + 3.6f * HmHash(seed, i + 40)) * pw;
                    SetColor(new Rgba(0.75f, 0.78f, 0.88f, 0.3f * stay));
                    Tri(b + s * w + new V2(1f, 1.4f), tip + new V2(1f, 1.4f), b - s * w + new V2(1f, 1.4f));
                    SetColor(new Rgba(0.015f, 0.018f, 0.03f, 0.95f * stay));
                    Tri(b + s * w, tip, b - s * w);
                }
            }
            HmDust(c, R, pw, after, seed, new Rgba(0.72f, 0.74f, 0.8f), 9, 0.6f, 0.2f);
        }

        void HmSealFloor(V2 c, float R, float pw, float after, int seed, float aim)
        {
            float stay = 1f - Mathf.Clamp01((after - 1.9f) / 0.25f);
            if (stay <= 0f)
                return;
            // White, then gold, then a deep ember as it cools; from 0.9 s it burns away round its edge from behind you.
            Rgba col = Rgba.White.Mix(HmGold, Mathf.Clamp01(after / 0.16f)).Mix(new Rgba(0.95f, 0.5f, 0.14f), Mathf.Clamp01((after - 0.5f) / 1.1f));
            float gone = Mathf.Clamp01((after - 0.9f) / 0.95f), a = (0.5f + 0.5f * pw) * Mathf.Lerp(1f, 0.6f, Mathf.Clamp01((after - 0.25f) / 0.6f)), stamp = 1f + 0.1f * (1f - Mathf.Clamp01(after / 0.07f));
            FanGradient(c, R * 1.12f, new Rgba(0f, 0f, 0f, 0.6f * (1f - gone)), new Rgba(0f, 0f, 0f, 0f), 36);
            for (int i = 0; i < 7; i++)
            {
                float ca = (i + HmHash(seed, i)) / 7f * MathX.Tau;
                HmCrack(c + V2.FromAngle(ca) * (R * 0.95f), ca, R * 0.4f * HmHash(seed, i + 9) * pw + 8f, 4.5f * pw, seed + i * 13, new Rgba(0.015f, 0.015f, 0.025f, 0.9f * (1f - gone)), new Rgba(0f, 0f, 0f, 0f));
            }
            const int N = 60;
            float rs = R * stamp;
            for (int i = 0; i < N; i++)
            {
                float t = (float)i / N, cut = Mathf.Abs(t - 0.5f) * 2f, left = Mathf.Clamp01((cut - (1f - 1.12f * (1f - gone))) * -9f + 1f);  // 1 kept, 0 burnt
                left = gone <= 0f ? 1f : Mathf.Clamp01((1.12f * (1f - gone) - (1f - cut)) * 9f);
                if (left <= 0f)
                    continue;
                float a0 = aim + t * MathX.Tau, a1 = aim + (t + 1f / N) * MathX.Tau;
                Rgba lc = col.Mix(Rgba.White, gone > 0f ? 1f - left : 0f).WithAlpha(a * Mathf.Min(1f, left * 2f));
                HmArcPiece(c, rs * 0.965f, rs, a0, a1, lc);
                HmArcPiece(c, rs * 0.76f, rs * 0.78f, a0, a1, lc.ScaleAlphaHm(0.8f));
                HmArcPiece(c, rs * 0.79f, rs * 0.955f, a0, a1, col.WithAlpha(0.13f * left * a));
                if (i % 5 == 2)  // lozenges between the rings
                {
                    V2 d = V2.FromAngle((a0 + a1) * 0.5f), s = d.Orthogonal(), m = c + d * (rs * 0.872f);
                    SetColor(lc);
                    Quad(m - d * 5f, m + s * 3f, m + d * 5f, m - s * 3f);
                }
            }
            // The crest: a cross with flared arms, turned to your aim, each arm bevelled down its middle.
            float cb = Mathf.Clamp01(1f - (gone - 0.35f) / 0.5f), ca2 = a * cb;
            if (ca2 > 0f)
            {
                for (int k = 0; k < 4; k++)
                {
                    V2 d = V2.FromAngle(aim + k * MathX.Pi / 2f), s = d.Orthogonal();
                    float L = rs * (k == 2 ? 0.72f : 0.66f);
                    V2 n0 = c + s * (rs * 0.07f) + d * (rs * 0.07f), n1 = c - s * (rs * 0.07f) + d * (rs * 0.07f), e0 = c + d * L + s * (rs * 0.24f), e1 = c + d * L - s * (rs * 0.24f), mid = c + d * (L * 0.86f);
                    Rgba hi = col.WithAlpha(0.95f * ca2), lo = col.Darkened(0.42f).WithAlpha(0.95f * ca2);
                    bool lit = s.X * -0.4f + s.Y * -0.9f > 0f;
                    SetColor(lit ? hi : lo); Quad(c, n0, e0, mid);
                    SetColor(lit ? lo : hi); Quad(c, mid, e1, n1);
                    V2 d2 = V2.FromAngle(aim + MathX.Pi / 4f + k * MathX.Pi / 2f);  // a ray between the arms
                    SetColor(col.WithAlpha(0.75f * ca2));
                    Tri(c + d2 * (rs * 0.2f) + d2.Orthogonal() * 2.4f, c + d2 * (rs * 0.62f), c + d2 * (rs * 0.2f) - d2.Orthogonal() * 2.4f);
                }
                Circle(c, rs * 0.15f, HmInk.WithAlpha(ca2), 20);
                Circle(c, rs * 0.115f, col.WithAlpha(ca2), 20);
            }
        }

        void HmArcPiece(V2 c, float r0, float r1, float a0, float a1, Rgba col)
        {
            V2 d0 = V2.FromAngle(a0), d1 = V2.FromAngle(a1);
            SetColor(col);
            Quad(c + d0 * r0, c + d0 * r1, c + d1 * r1, c + d1 * r0);
        }

        // --- Over the enemies ---------------------------------------------------------------------------------------

        void HmOver(V2 c, float R, float pw, float power, float after, int seed, float aim, Rgba role)
        {
            if (hammerMock == 0)
                HmRocks(c, R, pw, after, seed, 9 + Mathf.RoundToInt(9f * power), new Rgba(0.74f, 0.71f, 0.67f), new Rgba(0.2f, 0.2f, 0.23f), false);
            else if (hammerMock == 1)
                HmRocks(c, R, pw, after, seed, 8 + Mathf.RoundToInt(10f * power), role.Mix(Rgba.White, 0.7f), role.Darkened(0.5f), true);
            else if (hammerMock == 2)
                HmRocks(c, R, pw, after, seed, 4 + Mathf.RoundToInt(4f * power), new Rgba(0.92f, 0.93f, 1f), new Rgba(0.3f, 0.32f, 0.4f), false);
        }

        // --- Light (the additive glow pass) -------------------------------------------------------------------------

        void HmLight(V2 c, float R, float pw, float power, float after, int seed, float aim, Rgba role)
        {
            float k = Mathf.Clamp01(after / 0.26f), fl = 1f - Mathf.Clamp01(after / 0.09f);
            if (hammerMock == 0)
            {
                GlowDisc(c, R * 1.7f, HmWarm, 0.75f * fl * pw);
                HmWave(c, R * (0.45f + 0.85f * EaseOut3(k)), R * 0.26f * (1f - 0.6f * k), new Rgba(1f, 0.9f, 0.76f), 0.8f * (1f - k) * pw, aim, 0f);
                if (fl > 0f)
                    HmStar(c, R * 0.2f, R * 0.95f * pw, 9, aim, seed, new Rgba(1f, 0.92f, 0.78f, 0.85f * fl));
                HmMark(c, R, after, HammerFlash);
            }
            else if (hammerMock == 1)
            {
                GlowDisc(c, R * 1.8f, role, 0.85f * fl * pw);
                GlowDisc(c, R * 1.3f, role, 0.2f * Mathf.Clamp01(1f - after / 0.9f) * pw);
                HmWave(c, R * (0.45f + 0.85f * EaseOut3(k)), R * 0.2f * (1f - 0.5f * k), role.Mix(Rgba.White, 0.3f), 0.7f * (1f - k) * pw, aim, 0f);
                // Light standing up out of the smashed middle.
                float up = 1f - Mathf.Clamp01(after / 0.4f);
                if (up > 0f)
                    for (int i = 0; i < 7; i++)
                    {
                        float an = HmHash(seed, i + 400) * MathX.Tau, rr = R * 0.42f * HmHash(seed, i + 410), h = (50f + 70f * HmHash(seed, i + 420)) * pw * EaseOut3(Mathf.Clamp01(after / 0.08f));
                        HmBeam(c + V2.FromAngle(an) * rr, 6f + 6f * HmHash(seed, i + 430), h, role.Mix(Rgba.White, 0.4f), 0.5f * up);
                    }
                HmMark(c, R, after, role);
            }
            else if (hammerMock == 2)
            {
                GlowDisc(c, R * 1.9f, new Rgba(0.85f, 0.9f, 1f), 0.7f * fl * pw);
                float k1 = Mathf.Clamp01(after / 0.24f), k2 = Mathf.Clamp01((after - 0.06f) / 0.28f);
                HmWave(c, R * (0.5f + 0.85f * EaseOut3(k1)), R * 0.3f * (1f - 0.65f * k1), Rgba.White, (1f - k1 * k1) * pw, aim, 0.75f, 56);
                if (after > 0.06f)
                    HmWave(c, R * (0.45f + 0.7f * EaseOut3(k2)), R * 0.09f, HmGold, 0.8f * (1f - k2) * pw, aim + MathX.Pi, 0.5f, 56);
                // Speed wedges racing out ahead of the ring.
                float sp = Mathf.Clamp01(after / 0.2f);
                if (sp < 1f)
                    for (int i = 0; i < 18; i++)
                    {
                        float an = aim + (i + 0.7f * HmHash(seed, i + 500)) / 18f * MathX.Tau, l = R * (0.35f + 0.55f * HmHash(seed, i + 510)) * (1f - 0.6f * sp), r1 = R * (0.55f + (0.75f + 0.35f * HmHash(seed, i + 520)) * EaseOut3(sp));
                        V2 d = V2.FromAngle(an), s = d.Orthogonal() * (2.6f * (1f - sp) + 0.6f);
                        VTri(c + d * r1 + s, Rgba.White.WithAlpha(0.9f * (1f - sp)), c + d * r1 - s, Rgba.White.WithAlpha(0.9f * (1f - sp)), c + d * (r1 - l), HmGold.WithAlpha(0f));
                    }
                HmMark(c, R, after, HammerFlash);
            }
            else
            {
                GlowDisc(c, R * 1.8f, HmGold, 0.8f * fl * pw);
                GlowDisc(c, R * 1.25f, HmGold, 0.26f * Mathf.Clamp01(1f - after / 1.1f) * pw);
                HmWave(c, R * (0.6f + 0.65f * EaseOut3(k)), R * 0.2f * (1f - 0.5f * k), HmGold, 0.75f * (1f - k) * pw, aim, 0f);
                float up = 1f - Mathf.Clamp01(after / 0.42f), out1 = EaseOut3(Mathf.Clamp01(after / 0.06f));
                if (up > 0f && power > 0.5f)  // a charged slam: a pillar of light off the crest
                {
                    float w = (power - 0.5f) * 2f;
                    HmBeam(c, R * 0.6f * (0.55f + 0.45f * up), 210f * out1 * w, HmGold, 0.5f * up);
                    HmBeam(c, R * 0.2f * up, 230f * out1 * w, Rgba.White, 0.75f * up);
                }
                for (int i = 0; i < 16; i++)  // motes drifting up off it
                {
                    float m = (after - 0.05f - 0.5f * HmHash(seed, i + 600)) / (0.7f + 0.5f * HmHash(seed, i + 610));
                    if (m <= 0f || m >= 1f)
                        continue;
                    float an = HmHash(seed, i + 620) * MathX.Tau, rr = R * Mathf.Sqrt(HmHash(seed, i + 630)) * 0.95f;
                    V2 p = c + V2.FromAngle(an) * rr + new V2(Mathf.Sin(m * 5f + i) * 4f, -62f * m);
                    Square(p, 3.2f * (1f - 0.5f * m), HmGold.Mix(Rgba.White, 0.4f).WithAlpha(0.9f * Mathf.Sin(m * MathX.Pi) * pw));
                }
            }
        }

        /// The circle's true edge, marked for a moment (today's turning ticks do this job).
        void HmMark(V2 c, float R, float after, Rgba col)
        {
            float a = 1f - Mathf.Clamp01((after - 0.1f) / 0.6f);
            if (a > 0f)
                Arc(c, R, 1.8f, col.WithAlpha(0.42f * a), 48);
        }

        /// A beam standing up from the floor: bright at its foot, gone at its top, soft at its sides.
        void HmBeam(V2 at, float half, float h, Rgba col, float a)
        {
            V2 up = new V2(0f, -h), s = new V2(half, 0f);
            Rgba on = col.WithAlpha(a), no = col.WithAlpha(0f);
            VTri(at - s, no, at, on, at + up, no);
            VTri(at - s, no, at + up, no, at - s + up, no);
            VTri(at + s, no, at, on, at + up, no);
        }
    }

    static class HmColor
    {
        public static Rgba ScaleAlphaHm(this Rgba c, float k) => new Rgba(c.R, c.G, c.B, c.A * k);
    }
}
