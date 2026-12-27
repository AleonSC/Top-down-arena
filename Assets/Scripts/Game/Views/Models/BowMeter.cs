using UnityEngine;

namespace Arena
{
    /// The Mender's Bow's own marks in the 3D view (its Top-down ones: BowFocusLook.cs, which calls these first): the rails closing in as you draw and
    /// the Focus meter stand in the air along the arrow's flight, from its head on the string to the height it flies at, over their shadow.
    /// The meter is a real gauge: a dark trough between two gold rails, a post at every tenth, the zone at its far end a gold block that swells
    /// and lights the floor while the marker (an arrowhead, its ghosts behind it) is in it.
    public partial class ArenaApp
    {
        const int IndBowChunks = 10;  // a rail is this many pieces, so each hides behind what stands before it

        /// How high the arrow is `u` of the way along the meter: from the string to its flight.
        float IndBowZ(float u) => indBowZ + (PvShotLift - indBowZ) * Mathf.Clamp01(u);
        float indBowZ = PvShotLift;

        /// The bow's marks start at the height of the arrow's head (true); false in Top-down.
        bool IndBowAt(Player me)
        {
            if (!Ef3D)
                return false;
            V2 tip;
            float z;
            indBowZ = GunTipOf(me, 1, out tip, out z) ? z : PvShotLift;
            return true;
        }

        /// A bar along the meter from u0 to u1, `side` px off its middle, `half` px to each side, from `lo` to `hi` px over the arrow's height, `rim` its top.
        void IndBowBar(V2 a, V2 dir, float u0, float u1, float side, float half, float lo, float hi, Rgba col, Rgba rim)
        {
            if (u1 - u0 < 0.002f || half <= 0.05f)
                return;
            for (int i = Mathf.FloorToInt(u0 * IndBowChunks + 0.001f); i < u1 * IndBowChunks - 0.001f; i++)
            {
                float p = Mathf.Max(u0, i / (float)IndBowChunks), q = Mathf.Min(u1, (i + 1f) / IndBowChunks), zp = IndBowZ(p), zq = IndBowZ(q);
                V2 ln = MeterPt(a, dir, p, side - half), lf = MeterPt(a, dir, q, side - half), rn = MeterPt(a, dir, p, side + half), rf = MeterPt(a, dir, q, side + half);
                V2 m = (ln + rf) * 0.5f;
                EfSolidAt(IndBowPiece(a, dir, i));
                Vector3 mid = EfV(m, (zp + zq + lo + hi) * 0.5f);
                Vector3 a1 = EfV(ln, zp + hi), b1 = EfV(lf, zq + hi), c1 = EfV(rf, zq + hi), d1 = EfV(rn, zp + hi), a0 = EfV(ln, zp + lo), b0 = EfV(lf, zq + lo), c0 = EfV(rf, zq + lo), d0 = EfV(rn, zp + lo);
                Rgba low = EfShade(col, 0.72f);
                EfFace(a0, b0, b1, a1, mid, low, col);
                EfFace(c0, d0, d1, c1, mid, low, col);
                if (p <= u0)
                    EfFace(d0, a0, a1, d1, mid, low, col);
                if (q >= u1)
                    EfFace(b0, c0, c1, b1, mid, low, col);
                EfFace(a1, b1, c1, d1, mid, rim, rim);
                EfSolidDone();
            }
        }

        /// Where piece `i` of the meter sorts: all that's in it as one, in the order it's drawn.
        static V2 IndBowPiece(V2 a, V2 dir, int i) => MeterPt(a, dir, (i + 0.5f) / IndBowChunks, 0f);

        /// A flat arrowhead at `u`, `w` px to each side, pointing out (`way` 1) or back (-1).
        void IndBowHead(V2 a, V2 dir, float u, float w, float way, float lift, Rgba col)
        {
            V2 p = MeterPt(a, dir, u, 0f), side = new V2(-dir.Y, dir.X);
            float z = IndBowZ(u) + lift, tall = 3.4f * w / 8f;
            EfSolidAt(IndBowPiece(a, dir, Mathf.Clamp((int)(u * IndBowChunks), 0, IndBowChunks - 1)));
            Vector3 mid = EfV(p, z), tip = EfV(p + dir * (8.5f * way), z), l = EfV(p + side * w - dir * (3f * way), z), r = EfV(p - side * w - dir * (3f * way), z);
            Vector3 top = mid + new Vector3(0f, 0f, tall), low = mid - new Vector3(0f, 0f, tall);
            Rgba lit = col.Mix(Rgba.White, 0.5f).WithAlpha(col.A);
            EfFacet(tip, l, top, mid, col, col, lit, 0.6f);
            EfFacet(tip, r, top, mid, col, col, lit, 0.6f);
            EfFacet(l, r, top, mid, col, col, lit, 0.6f);
            EfFacet(tip, l, low, mid, EfShade(col, 1.2f), 0.2f);
            EfFacet(tip, r, low, mid, EfShade(col, 1.2f), 0.2f);
            EfFacet(l, r, low, mid, EfShade(col, 1.2f), 0.2f);
            EfSolidDone();
        }

        /// What stands over the floor from u0 to u1 darkens it.
        void IndBowShadow(V2 a, V2 dir, float u0, float u1, float half, float al) => MeterBand(a, dir, u0, u1, half, new Rgba(0f, 0f, 0f, al));

        void IndBowClosing(Player me, V2 a, V2 dir, float c, float t)
        {
            var col = me.Def.Color.Mix(Rgba.White, 0.35f).Mix(BowGold, c * c);
            float cone = 0.2f * (1f - c), len = Mathf.Lerp(AimLenMin, AimLenMax, c), k = len / AimLenMax;
            V2 l = V2.FromAngle(me.Aim - cone), r = V2.FromAngle(me.Aim + cone);
            const int n = 8;
            for (int i = 0; i < n; i++)
            {
                float u0 = i / (float)n, u1 = (i + 1f) / n, fade = 1f - (i + 0.5f) / n, z0 = IndBowZ(u0 * k), z1 = IndBowZ(u1 * k);
                Rgba rail = col.WithAlpha((0.3f + 0.6f * fade) * (0.7f + 0.3f * c)), sheet = col.WithAlpha(0.1f * fade * (0.6f + 0.4f * c));
                for (int side = 0; side < 2; side++)
                {
                    V2 d = side == 0 ? l : r;
                    V2 p = a + d * (len * u0), q = a + d * (len * u1);
                    Line(p, q, 3f, new Rgba(0f, 0f, 0f, 0.16f * fade));
                    EfStick(EfV(p, z0), EfV(q, z1), 2.4f, 2.4f, rail, rail);
                }
                EfSheet(a + l * (len * u0), a + r * (len * u0), z0, z0 + 0.1f, sheet, sheet, dir * (len * (u1 - u0)));  // (the wedge between them, level)
            }
            for (int side = 0; side < 2; side++)
                EfBall(a + (side == 0 ? l : r) * len, IndBowZ(k), 2.2f, col.WithAlpha(0.85f), 6);
            if (c > 0.02f)  // the charge, along the middle
            {
                var white = Rgba.White.WithAlpha(0.6f + 0.3f * c);
                EfStick(EfV(a, indBowZ), EfV(a + dir * (len * c), IndBowZ(k * c)), 1.8f, 1.8f, white, white);
            }
            EfBall(a + dir * (len * c), IndBowZ(k * c), 2.8f + 1.2f * c, Rgba.White.WithAlpha(0.95f), 8);
            for (int i = 0; i < 3; i++)  // heads streaming out along it
            {
                float u = Mathf.Repeat(t * (0.6f + 1.2f * c) + i / 3f, 1f);
                IndBowHead(a, dir, u * k, 4f + 1.5f * c, 1f, 0f, col.WithAlpha(Mathf.Sin(u * MathX.Pi) * (0.35f + 0.5f * c)));
            }
        }

        void IndBowMeter(V2 a, V2 dir, float since, float t)
        {
            float pop = Juicy ? BarEaseBack(since / BarPop) : 1f, half = 4.4f * pop, z = game.BowZone, m = Game.BowMarker(since);
            bool hot = m >= z;
            float flare = hot ? 1f + 0.12f * Mathf.Sin(t * 30f) : 0f;
            IndBowShadow(a, dir, 0f, 1f, half + 3f, 0.3f);
            if (hot)
                IndBowGlow(a, dir, z, 1f, 26f, BowGold.WithAlpha(0.12f + 0.05f * flare));
            var trough = new Rgba(0.05f, 0.065f, 0.09f, 0.92f);
            IndBowBar(a, dir, 0f, 1f, 0f, half + 0.5f, -3.4f, -1.2f, trough, trough);  // its floor
            Rgba edge = BowGold.WithAlpha(0.9f), edgeTop = BowGold.Mix(Rgba.White, 0.4f);
            float near = new V2(-dir.Y, dir.X).Dot(new V2(pvFwd.x, pvFwd.y)) < 0f ? 1f : -1f;  // (the side nearer the camera: its rail is drawn last)
            IndBowBar(a, dir, 0f, 1f, -near * (half + 1f), 0.65f, -2.6f, 0f, edge, edgeTop);  // its rails
            for (int i = 1; i < 10; i++)  // a post every tenth
                if (i / 10f < z)
                    for (int s = -1; s <= 1; s += 2)
                        EfStick(EfV(MeterPt(a, dir, i / 10f, s * (half + 1.1f)), IndBowZ(i / 10f) - 1f), EfV(MeterPt(a, dir, i / 10f, s * (half + 1.1f)), IndBowZ(i / 10f) + (i == 5 ? 3.6f : 2.2f)), 1.5f, 1.3f,
                            edgeTop.WithAlpha(0.7f), Rgba.White.WithAlpha(0.7f));
            IndBowBar(a, dir, 0f, Mathf.Min(m, z), 0f, half * 0.5f, -1.2f, 0.6f, BowGold.Mix(new Rgba(0.75f, 0.35f, 0.05f), 0.25f).WithAlpha(0.8f), BowGold.WithAlpha(0.85f));  // the fill behind the marker
            Rgba zone = hot ? BowGoldHot : BowGold.WithAlpha(0.85f);
            IndBowBar(a, dir, z, 1f, 0f, half + (hot ? 2.2f + flare : 0f), -1.4f, hot ? 4f + flare : 2.2f, hot ? zone : zone.Mix(new Rgba(0.75f, 0.35f, 0.05f), 0.2f), zone.Mix(Rgba.White, hot ? 0.35f : 0.12f));  // the zone
            IndBowBar(a, dir, 0f, hot ? z : 1f, near * (half + 1f), 0.65f, -2.6f, 0f, edge, edgeTop);
            V2 tip = MeterPt(a, dir, 1f, 0f), side = new V2(-dir.Y, dir.X);  // the cap at its end
            float zt = IndBowZ(1f);
            Rgba cap = hot ? Rgba.White : BowGold;
            for (int s = -1; s <= 1; s += 2)
                EfStick(EfV(tip + dir * 9f, zt), EfV(tip - dir * 2f + side * (s * (half + 7f)), zt), 3f, 2f, cap, cap);
            float way = Mathf.Repeat(since / Game.BowFocusPeriod, 1f) < 0.5f ? 1f : -1f;
            for (int g = 3; g >= 0; g--)  // the marker, ghosts of where it just was behind it
                IndBowHead(a, dir, Game.BowMarker(Mathf.Max(0f, since - g * 0.025f)), (half + 5.5f) * (g == 0 ? 1f : 0.8f), way, hot ? 9.5f : 5f, (hot ? Rgba.White : new Rgba(0.9f, 0.95f, 1f)).WithAlpha(g == 0 ? 1f : 0.26f / g));
        }

        /// Light on the floor under a part of the meter, soft at its sides.
        void IndBowGlow(V2 a, V2 dir, float u0, float u1, float half, Rgba col)
        {
            for (int i = 0; i < 4; i++)
                GlowDisc(MeterPt(a, dir, Mathf.Lerp(u0, u1, (i + 0.5f) / 4f), 0f), half * 1.5f, col, col.A);
        }

        void IndBowGone(V2 a, V2 dir)
        {
            float k = Mathf.Clamp01(barFxT / BarFxLife), z = game.BowZone;
            V2 side = new V2(-dir.Y, dir.X);
            if (barFxOk)
            {
                float q = Mathf.Clamp01(barFxT / 0.35f), al = 1f - q;
                if (al > 0.01f)
                {
                    IndBowGlow(a, dir, z, 1f, 40f, BowGold.WithAlpha(0.22f * al));
                    IndBowBar(a, dir, 0f, z, 0f, 4.9f, -3.4f, -1.2f, new Rgba(0.05f, 0.065f, 0.09f, 0.85f * al), new Rgba(1f, 0.85f, 0.4f, 0.5f * al));
                    float swell = 3.4f + 9f * EaseOut3(q);
                    Rgba lit = Rgba.White.Mix(BowGold, q).WithAlpha(al);
                    IndBowBar(a, dir, z - 0.02f * q, 1f + 0.02f * q, 0f, swell, -1.6f - swell * 0.4f, 2f + swell * 0.8f, lit, Rgba.White.WithAlpha(al));
                }
                if (barFxT < 0.4f)
                {
                    V2 mid = MeterPt(a, dir, z + Game.BowFocusZone / 2f, 0f);
                    float f = barFxT / 0.4f, rr = 8f + 46f * EaseOut3(f);
                    for (int i = 0; i < 10; i++)  // splinters of it, thrown all round
                    {
                        float an = i / 10f * MathX.Tau + 0.3f, up = Mathf.Sin(an * 2f + 1f) * 0.6f;
                        V2 d = V2.FromAngle(an);
                        Vector3 c = EfV(mid + d * rr, IndBowZ(1f) + up * rr * 0.6f), along = new Vector3(d.X, d.Y, up * 0.6f) * (7f * (1f - f));
                        EfStick(c - along, c + along, 3.4f * (1f - f), 0.4f, BowGoldHot, Rgba.White);
                    }
                }
                return;
            }
            float al2 = 1f - k;
            V2 at = a + side * (Mathf.Sin(barFxT * 90f) * 3f * (1f - k));
            var red = new Rgba(0.88f, 0.33f, 0.37f);
            IndBowShadow(at, dir, 0f, 1f, 6f, 0.25f * al2);
            IndBowBar(at, dir, 0f, 1f, 0f, 4.9f, -3.4f, -1.2f, new Rgba(0.05f, 0.065f, 0.09f, 0.85f * al2), new Rgba(0.05f, 0.065f, 0.09f, 0.85f * al2));
            for (int s = -1; s <= 1; s += 2)
                IndBowBar(at, dir, 0f, 1f, s * 5.4f, 0.65f, -2.6f, 0f, red.WithAlpha(0.85f * al2), red.Mix(Rgba.White, 0.3f).WithAlpha(al2));
            IndBowBar(at, dir, z, 1f, 0f, 4.2f, -1.4f, 1.6f, new Rgba(0.55f, 0.55f, 0.55f, 0.6f * al2), new Rgba(0.75f, 0.75f, 0.75f, 0.6f * al2));
            IndBowHead(at, dir, barFxM, 9.9f, 1f, 5f, red.WithAlpha(al2));
        }
    }
}
